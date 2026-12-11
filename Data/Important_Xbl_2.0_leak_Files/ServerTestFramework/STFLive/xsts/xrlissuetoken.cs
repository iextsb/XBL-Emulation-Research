using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

using ServerTestFramework;
using ServerTestFramework.LiveService;

using xonline.common.config;
using xonline.common.core.etx;
using xonline.common.utilities;

namespace ServerTestFramework.LiveService.XSTS
{
    /// <summary>
    /// Summary description for XRLLogString.
    /// </summary>
    public class XSTSIssueXRL : XRLPayload
    {
        [WireInfo(Serialize = false)]
        private static String requestBase;

        [WireInfo(Serialize = false)] //Hide me!
        public string RPUrl;
        
        [WireInfo(Serialize = false)] //Hide me!
        public ushort rstLength;
        
        [XRLPayloadFld(SizeParam = "rstLength")]
        public string rst;

        public RSTGenerator RstGen { get; set; }

        static XSTSIssueXRL()
        {
            requestBase = File.ReadAllText(@"SuitesData\XSTS\issuerequestbase.xml");
        }

        public XSTSIssueXRL()
        {
            RstGen = new RSTGenerator();
            ServiceId = XOService.XSts;
            this.Slot.AddService(XOService.XSts);
        }

        protected override string GetServiceName()
        {
            return @"/xsts/xsts.svc/IWSTrust13";
        }
        
        override public bool Execute()
        {                        
            return Execute(RstGen.BuildRST());
        }
        
        public bool Execute(String rstBase)
        {
            rst = String.Format(requestBase, Guid.NewGuid(), GetServiceName(), rstBase);
            this.rstLength = (UInt16)rst.Length;

            if (RPUrl != null)
               RstGen.AppliesTo = new System.ServiceModel.EndpointAddress(RPUrl);

            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xsts));
        }

        protected override void ReadResponse(MemoryStream responseStream)
        {
            // override this so base class doesn't throw exception
            // this is really handled by Execute
        }
        
        public override byte[] GenerateHttpHeader(IPEndPoint endPoint, MemoryStream reqStream)
        {
            StringBuilder header = new StringBuilder();
            
            header.AppendFormat("POST {0} HTTP/1.0\r\n", GetServiceName());
            header.Append("Relja: true\r\n");  // This header was requested by SLamb to differentiate tools/tests and real clients
            header.AppendFormat("Host: {0}\r\n", endPoint);            
            header.Append("Content-Type: application/soap+xml\r\n");
            header.AppendFormat("User-Agent: {0}/0.10.4715\r\n", ((int)ServiceId).ToString("x"));
            header.Append(CustomHeader);
            header.AppendFormat("Content-Length: {0}\r\n\r\n", reqStream.Length);

            return Encoding.ASCII.GetBytes(header.ToString());            
        }
    }    
}


