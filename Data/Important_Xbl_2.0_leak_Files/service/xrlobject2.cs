using System;
using System.Web;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Collections.Specialized;
using System.Diagnostics;

using xonline.common.mgmt;

namespace xonline.common.service
{
    [ComVisible(false)]
    public class XRLObject2 : WireData
    {
        public virtual string ContentType
        {
            get { return null; }
        }

        //-----------------------------------------------------
        // ReadFromRequest
        //
        public virtual void ReadFromRequest(HttpRequest req)
        {
            Type t = this.GetType();

            BinaryReader reader = new BinaryReader(req.InputStream);

            Debug.Assert(req.ContentEncoding is UTF8Encoding, "Unexpected encoding type!");

            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "XRLObject2.ReadFromRequest: Reading " + t.ToString() + " from post buffer..." );

            // Allow the base WireData class to read
            ReadStream(reader);

            // failures here can be ignored, this is just for logging purposes
            try
            {
                if (HttpContext.Current != null && HttpContext.Current.Items["XRLRequest"] == null)
                {
                    HttpContext.Current.Items["XRLRequest"] = this;
                }
            }
            catch (Exception e)
            {
                Xom.Trace(XomAreaName.xrltrace, LogLevel.L_WARNING, "Error setting HttpContext.Current.Items[\"XRLRequest\"]: " + e.ToString());
            }
        }

        public virtual void ReadFromRequest(BinaryReader reader, UTF8Encoding enc, long len, NameValueCollection queryString)
        {
            Type t = this.GetType();

            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "XRLObject2.ReadFromRequest: Reading " + t.ToString() + " from post buffer..." );

            // QueryString reading no longer supported
            if (len == 0 && queryString != null && queryString.Count != 0)
            {
                throw new Exception("XRLObject.ReadFromRequest: Post buffer empty!Read from QueryString no longer supported by XRLObject2");
            }

            // Allow the base WireData class to read
            ReadStream(reader);
        }

        //-----------------------------------------------------
        // WriteToResponse
        //
        //      this overrideable implementation uses reflection
        //      to find any instance fields, and writes
        //      most common types to the response stream in the
        //      order of declaration.
        //
        //      - strings are sent in UTF8.
        //      - DateTime is sent as a SYSTEMTIME struct as
        //      defined by windows.h(?)
        //
        public virtual void WriteToResponse(HttpResponse resp)
        {
            BinaryWriter writer = new BinaryWriter(resp.OutputStream);
            Debug.Assert(resp.ContentEncoding is UTF8Encoding, "Unexpected encoding type!");
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "XRLObject.WriteToResponse: Writing " + GetType().ToString() + " to response...");
            WriteStream(writer);
        }


        public void WriteToResponse(BinaryWriter writer, UTF8Encoding enc)
        {
            // Allow the base WireData class to write
            Xom.Trace(XomAreaName.xrltrace, LogLevel.L_LOW, "XRLObject.WriteToResponse: Writing " + GetType().ToString() + " to response...");
            WriteStream(writer);
        }

        public virtual string Xrl
        {
            get
            {
                return String.Empty;
            }
        }

        public string GetXRL()
        {
            return Xrl;
        }

        public virtual byte[] GetBytes()
        {
            return (byte[])this;
        }

        public virtual void SetBytes(byte[] buf)
        {
            ReadBytes(buf);
        }

    }
}
