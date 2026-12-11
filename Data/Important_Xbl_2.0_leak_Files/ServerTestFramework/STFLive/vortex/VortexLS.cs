using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Net;
using System.Threading;
using System.Globalization;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;

using xonline.common.config;


namespace ServerTestFramework.LiveService.Vortex
{
    /// <summary>
    /// Some predefined fields we want to fill out.
    /// </summary>
    public enum LS2Fields
    {        
        Area = 1,
        EventType = 9999, //Not really. These are strings. Map them later.
        PageName = 10000
    }    

    public class VortexLS2 : VortexHTTPString
    {
        public VortexLS2(string url)
            : base(url)
        {
        }

        public string GetLS2FieldName(LS2Fields field)
        {
            string result;
            switch (field)
            {
                case LS2Fields.PageName:
                   result = "pageName";
                   break;
                case LS2Fields.EventType:
                   result = "events";
                   break;
                default:
                   return (String.Format("v{0}", (int)field));
            }
            return result;
        }

        public bool  CompareExpectedVsReceived(string generatedPayload, string serverPayload)
        {   
            return serverPayload == generatedPayload;
        }
        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)generatedPayload, (string)serverPayload);
        }

        /// <summary>
        /// Generates the query string.
        /// </summary>
        /// <returns></returns>
        public override string BuildQueryString()
        {
            if (!String.IsNullOrEmpty(CustomQS))
                return CustomQS;
            
            StringBuilder queryString = new StringBuilder("?");

            foreach (string index in parameters.Keys)
            {
                if (!filteredParams.ContainsKey(index) || filteredParams[index] == false)
                    queryString.AppendFormat("&{0}={1}", index, HttpUtility.UrlEncode(parameters[index]));
            }

            if (queryString.Length != 1)
                queryString.Remove(1, 1); //Remove the first & at index 1        

            return queryString.ToString();
        }
        
        /// <summary>
        /// Lots of playing with strings here. First we grab the query string, turn the &s into |s, then we turn the vXX format stuff into a dictionary.
        /// With that we create our ordered string.
        /// </summary>
        /// <returns></returns>
        public override string GenerateExpectedResult()
        {
            Uri url = new Uri(GetRequestURL());
            string eventID = String.Empty;
            string rawPayload;            
            DateTime Timestamp = DateTime.UtcNow;            

            if (!String.IsNullOrEmpty(url.Query) && url.Query.Length > 1)
                rawPayload = url.Query.Substring(1).Replace('&', '|'); // trim off leading "?" and replace "&" with "|"            
            else
                rawPayload = "";                        
            
            NameValueCollection fields = new NameValueCollection();            
            List<string> sortedKeys = new List<string>();

            string[] fieldArr = rawPayload.Split('|');

            foreach (string s in fieldArr)
            {
                string[] kvp = s.Split('=');
                string key = HttpUtility.UrlDecode(kvp[0]);
                string value;

                if (kvp.Length == 1)
                {
                    value = key;
                    key = null;                    
                }
                else
                    value = HttpUtility.UrlDecode(kvp[1]);

                fields.Add(key, value);

                if (!sortedKeys.Contains(key))
                    sortedKeys.Add(key);
            }
	    
            StringBuilder payloadBuf = new StringBuilder(String.Empty);                        

            foreach (string key in sortedKeys)
            {
                if (key != "v1")
                {
                    if (fields[key] != null)
                        payloadBuf.AppendFormat("{0}={1}|", key, fields[key]);                    
                    else
                        payloadBuf.AppendFormat("{0}={1}|", key, string.Empty);
                }
            }

            if ( (sortedKeys.Count > 0) && payloadBuf.Length != 0)
                payloadBuf.Remove(payloadBuf.Length - 1, 1);

            rawPayload = payloadBuf.ToString();

            if (sortedKeys.Contains("v1"))
                eventID = fields["v1"];
            
             if (string.IsNullOrEmpty(eventID) && string.IsNullOrEmpty(rawPayload))
                 return string.Empty;
             else if (String.IsNullOrEmpty(rawPayload))
                 return String.Format("LS-{0}", eventID);
             else if (string.IsNullOrEmpty(eventID))
                 return String.Format("LS-{0}", rawPayload);
             else                 
                return String.Format("LS-{0}|{1}", eventID, rawPayload);            
        }
        
        /// <summary>
        /// Adds or updates a parameter using the LS2Fields enum to identify the field
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(LS2Fields type, string value)
        {
            AddUpdateParameter(GetLS2FieldName(type), value, false);
        }

        /// <summary>
        /// Adds or updates a parameter using the LS2Fields enum to identify the field
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(LS2Fields type, string value, bool filtered)
        {
            AddUpdateParameter(GetLS2FieldName(type), value, filtered);
        }

        public new void AddUpdateParameter(int type, string value)
        {
            base.AddUpdateParameter(String.Format("v{0}", type), value);
        }
        
        public new void AddUpdateParameter(int type, string value, bool filtered)            
        {
            base.AddUpdateParameter(String.Format("v{0}", type), value, filtered);
        }

        /// <summary>
        /// Generates parameters. They will follow the format vXX=valueXX.
        /// </summary>
        /// <param name="additionalParameters"></param>
        public new void GenerateParameters(int additionalParameters)
        {
            base.GenerateParameters(additionalParameters);
            lock (parameters)
            {
                Dictionary<string, string> oldPs = parameters;
                parameters = new Dictionary<string, string>();
                foreach (string p in oldPs.Keys)
                {
                    int num;
                    if (Int32.TryParse(p, out num))
                    {
                        string pMod = "v"+num.ToString();
                        AddUpdateParameter(pMod, oldPs[p]);
                    }
                    else
                        AddUpdateParameter(p, oldPs[p]);                    
                }                
            }
        }
    }

    /// <summary>
    /// Logstring format. 2 bytes for length, null character separated strings.
    /// </summary>
    public class VortexLS : VortexHTTPString
    {        
        public VortexLS(string url)
            : base(url)
        {
            UseXRL = true;        
            this.method = "POST";
        }

        public void SetReqTime()
        {
            reqTime = DateTime.Now;
        }

        public bool CompareExpectedVsReceived(string generatedPayload, string serverPayload)
        {
            return serverPayload == generatedPayload;
        }

        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)generatedPayload, (string)serverPayload);
        }

        public override string GenerateExpectedResult()
        {   
            String newLog = BuildContent();
            
            string id = "logstring.ashx";
            int idx = newLog.IndexOf("|"); //Index of the first pipe
            
            if (newLog.Length > 2)
            {
                if (idx != -1)
                    id = newLog.Substring(2, idx - 2); //Skip the first two bytes, grab the first field.
                else
                    id = newLog.Substring(2, newLog.Length - 2); //Skip the first two bytes, grab the first field.
            }            

            //return String.Format("{0}|{1}", id, String.IsNullOrEmpty(newLog) ? newLog : newLog.Substring(2));
            //For CAKE. May be temporary
            return String.Format("LS-{0}", String.IsNullOrEmpty(newLog) ? newLog : newLog.Substring(2));
        }        

        public override string BuildContent()
        {
            if (CustomContent != null) //Only null, to be able to test empty content
                return CustomContent;

            StringBuilder contentBuf = new StringBuilder(String.Empty);

            //Find the max
            int max = 0;
            foreach (string indexStr in parameters.Keys)
            {
                
                int index;
                if (int.TryParse(indexStr, out index))
                {
                    if (max < index)
                        max = index;
                }
            }

            for (int k = 0; k <= max; k++)
            {
                if (parameters.ContainsKey(k.ToString()))
                    contentBuf.AppendFormat("{0}|", parameters[k.ToString()]);
            }            
            
		    if (contentBuf.Length != 0)
                contentBuf.Remove(contentBuf.Length - 1, 1);

            Byte[] bytes = BitConverter.GetBytes((ushort)contentBuf.Length);
            contentBuf.Insert(0, (char)bytes[0]);
            contentBuf.Insert(0, (char)bytes[1]);

            return contentBuf.ToString();
        }

        protected override void SendXRLRequest()
        {
            XRLLogStringVortex vrtxReq = new XRLLogStringVortex();
            vrtxReq.logLine = BuildContent();
            vrtxReq.logLine = (vrtxReq.logLine.Length > 2) ? vrtxReq.logLine.Substring(2) : String.Empty;

            vrtxReq.logLinesLength = (ushort)vrtxReq.logLine.Length;

            if (!vrtxReq.Execute(Global.XEnv.GetVirtualInterface(VortexUtil.vortex_VirtualInterface)))
                throw new UnexpectedTestResultException("XRLLogString simple logline failed: " + vrtxReq.GetDumpString());
            if (vrtxReq.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLLogString simple logline returned XErr=0x{0:x}", vrtxReq.XErr));
        }
    }

    /// <summary>
    /// Represents a UDP log passing through vortex. Not in use right now.
    /// </summary>
    public class VortexLS_UDP : VortexStringInputBase
    {
        protected string customMessage = null;
        protected string reqUrl;
        protected string virtualInterface;

        bool useDirect = false;
        IVxTransport transport;

        #region Public properties
        /// <summary>
        /// The content of the UDP message.
        /// </summary>
        public string CustomMessage
        {
            get { return customMessage; }
            set { customMessage = value; }
        }

        public bool UseDirect
        {
            get { return useDirect; }
            set
            {
                if (value)
                    transport = new DirectUdpTransport(virtualInterface);
                else
                    transport = new SgUdpTransport(virtualInterface);

                useDirect = value;
            }
        }

        #endregion Public properties

        /// <summary>
        /// Initializes a UDP object. 
        /// </summary>
        /// <param name="url"></param>
        /// <param name="category"></param>
        /// <param name="timeStamp"></param>
        public VortexLS_UDP(string virtualInterface)
        {
            this.virtualInterface = virtualInterface;
            if (this.virtualInterface == null)
            {
                throw new ArgumentNullException("virtualInterface", "VirtualInterface not specified!");
            }

            if (useDirect)
                transport = new DirectUdpTransport(virtualInterface);
            else
                transport = new SgUdpTransport(virtualInterface);
        }       
        

        public override void AfterValidationFailure()
        {
            VortexLS_UDP flusher = new VortexLS_UDP(virtualInterface);
            flusher.useDirect = true;
            flusher.AddUpdateParameter(1, "flush");
            flusher.SendRequest(false); //VERY IMPORTANT TO SAY FALSE THANKS.
        }

        public void SetReqTime()
        {
            reqTime = DateTime.Now;
        }

        public bool CompareExpectedVsReceived(string generatedPayload, string serverPayload)
        {
            //For now the times won't match exactly so let's forget about that particular comparison. We can add a +-X minutes match later                        
            serverPayload = serverPayload.Substring(serverPayload.IndexOf("|") + 1);

            return serverPayload == generatedPayload;        
        }
        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)generatedPayload, (string)serverPayload);
        }


        public override string GenerateExpectedResult()
        {
            String newLog = BuildMessage();

            string id = "udp";
            int idx = newLog.IndexOf("|"); //Index of the first pipe

            if (newLog.Length > 2)
            {
                if (idx != -1)
                    id = newLog.Substring(0, idx); //Skip the first two bytes, grab the first field.
                else
                    id = newLog.Substring(0, newLog.Length); //Skip the first two bytes, grab the first field.
            }

            return String.Format("{0}|{1}", id, newLog);
        }

        public string BuildMessage()
        {
            if (CustomMessage != null) //Only null, to be able to test empty content
                return CustomMessage;

            StringBuilder contentBuf = new StringBuilder(String.Empty);

            //Find the max
            int max = 0;
            foreach (string indexStr in parameters.Keys)
            {

                int index;
                if (int.TryParse(indexStr, out index))
                {
                    if (max < index)
                        max = index;
                }
            }

            for (int k = 0; k <= max; k++)
            {
                if (filteredParams.ContainsKey(k.ToString()) && !filteredParams[k.ToString()])
                    contentBuf.AppendFormat("{0}|", parameters[k.ToString()]);
            }

            if (contentBuf.Length != 0)
                contentBuf.Remove(contentBuf.Length - 1, 1);

            return contentBuf.ToString();
        }
    }
   
    public class VortexLSBatch
    {
        List<VortexLS> batchedReqs;
        string url;

        public VortexLSBatch(string url)
        {
            this.url = url;
            batchedReqs = new List<VortexLS>();
        }
        
        public void AddVortexReq(VortexLS vLs)
        {
            batchedReqs.Add(vLs);
        }

        public void RemoveVortexReq(VortexLS vLs)
        {
            batchedReqs.Remove(vLs);
        }

        public void Clear()
        {
            batchedReqs.Clear();
        }

        /// <summary>
        /// Uses the VortexLS methods to generate a batched request. Individually validates each logline.
        /// </summary>
        public void SendBatchedReq()
        {
            SendBatchedReq(true);
        }
        
        /// <summary>
        /// Uses the VortexLS methods to generate a batched request. Individually validates each logline.
        /// </summary>
        public void SendBatchedReq(bool validate)
        {
            if (validate)
                VortexLS.ReqRefCount++;            
            try
            {
                VortexLS baseReq = new VortexLS(url);                
                StringBuilder contentBuf = new StringBuilder(String.Empty);                
                
                foreach (VortexLS vReq in batchedReqs)
                {
                    contentBuf.AppendFormat("{0}\n", vReq.BuildContent().Substring(2));
                    vReq.SetReqTime();
                }
                contentBuf.Remove(contentBuf.Length - 1, 1);

                ushort len = (ushort)(contentBuf.Length); //@@@Test with mismatched lengths.
                contentBuf.Insert(0, System.Text.Encoding.UTF8.GetString(BitConverter.GetBytes(len)));

                baseReq.CustomContent = contentBuf.ToString();                

                baseReq.SendRequest(false);                

                if (validate)
                {
                    //Validate every logline went through... wait for it... in reverse!!!!!!!!!!!!!!!!! 
                    batchedReqs.Reverse();
                    foreach (VortexLS vReq in batchedReqs)
                    {                           
                        vReq.Validate();
                    }
                }
            }            
            finally
            {
                if (validate)
                    VortexLS.ReqRefCount--;
            }
        }
    }

       
}