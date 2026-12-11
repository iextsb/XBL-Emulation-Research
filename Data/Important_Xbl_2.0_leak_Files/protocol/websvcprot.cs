/*==========================================================================
 *
 *  WebSvcProt.cs -- This module defines the wire protocol for Web Service Methods
 *
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Web;
using System.Xml;

using xonline.common.service;


namespace xonline.common.protocol
{
    public class WebServiceNameValuePair : WireData
    {
        public string name;
        public string value;

        public WebServiceNameValuePair(string name, string value)
        {
            this.name = name;
            this.value = value;
        }

        internal WebServiceNameValuePair(string pair)
        {
            string[] vals = pair.Split('=');

            name = HttpUtility.UrlDecode(vals[0]);
            value = HttpUtility.UrlDecode(vals[1]);
        }

        public override void WriteStream(BinaryWriter bw)
        {
            if (!String.IsNullOrEmpty(name))
            {
                bw.Write(Encoding.UTF8.GetBytes(HttpUtility.UrlEncode(name)));
                bw.Write((byte)61); // converted '=' character
                if (!String.IsNullOrEmpty(value))
                {
                    bw.Write(Encoding.UTF8.GetBytes(HttpUtility.UrlEncode(value)));
                }
            }
        }

        public override WireData ReadStream(BinaryReader br)
        {
            throw new NotImplementedException();
        }

        public override string ToString()
        {
            return String.Concat("[", name, "], [", value, "]");
        }
    }

    public class LivecacheWebSvcRequest : XRLObject2
    {
        protected List<WebServiceNameValuePair> pairs = new List<WebServiceNameValuePair>();

        public override void WriteStream(BinaryWriter bw)
        {
            if (pairs != null)
            {
                for (int i = 0; i < pairs.Count - 1; i++)
                {
                    pairs[i].WriteStream(bw);
                    bw.Write((byte)38); // converted '&' character
                }

                // Write the last remaining entry without the extra '&' character
                pairs[pairs.Count-1].WriteStream(bw);
            }
        }

        public override WireData ReadStream(BinaryReader br)
        {
            byte[] buf = null;

            buf = br.ReadBytes(1024);
            while (buf != null && buf.Length>0 )
            {
                string s = Encoding.UTF8.GetString(buf);
                string[] nv = s.Split('&');

                for (int i = 0; i < nv.Length - 1; i ++)
                {
                    pairs.Add(new WebServiceNameValuePair(nv[i]));
                }

                byte[] buf2 = br.ReadBytes(1024);
                if (buf2.Length > 0)
                {
                    int offset = s.LastIndexOf('&') + 1;
                    // -1 works, because that mean the entire buffer needs to be copied over
                    byte[] bufNew = new byte[buf2.Length + buf.Length - offset];

                    Array.ConstrainedCopy(buf, offset, bufNew, 0, buf.Length - offset);
                    Array.ConstrainedCopy(buf2, 0, bufNew, buf.Length - offset, buf2.Length);
                    buf = bufNew;
                }
                else
                {
                    // This is the complete last entry, just add it to the list
                    pairs.Add(new WebServiceNameValuePair(nv[nv.Length - 1]));
                    buf = null;
                }
            }

            return this;
        }

        public List<WebServiceNameValuePair> NameValuePairs
        {
            get { return pairs; }
        }

        public override string ContentType
        {
            get { return "application/x-www-form-urlencoded"; }
        }
    }

    public class LiveCacheWebSvcResponse : XRLObject2
    {
        public string response;

        public override WireData ReadStream(BinaryReader br)
        {
            return ReadStream(br.BaseStream);
        }

        public override WireData ReadStream(Stream s)
        {
            XmlTextReader reader = new XmlTextReader(s);

            reader.MoveToContent();
            response = reader.ReadOuterXml();

            return this;
        }

        public override void WriteStream(BinaryWriter bw)
        {
            throw new NotImplementedException();
        }
    }

    public class LiveCacheWebHeaderCollection : LivecacheWebSvcRequest
    {
        /// <summary>
        /// Returns UT8 encoded string representation of the class
        /// </summary>
        /// <returns>UTF8 encoded string.</returns>
        public string GetEncodedString()
        {
            string returnString = Encoding.UTF8.GetString(base.ToArray());

            return returnString;
        }

        /// <summary>
        /// Constructs the object from the string.
        /// </summary>
        /// <param name="value">UTF8 encoded string value</param>
        /// <returns></returns>
        public WireData LoadFromString(string value)
        {
            byte[] byteArray = Encoding.UTF8.GetBytes(value);

            MemoryStream stream = new MemoryStream(byteArray);

            return base.ReadStream(new BinaryReader(stream));

        }
    }
}