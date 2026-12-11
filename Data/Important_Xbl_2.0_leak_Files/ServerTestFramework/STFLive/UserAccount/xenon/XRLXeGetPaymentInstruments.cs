using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetPaymentInstruments : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsMPuid = true)]
        public ulong MachinePuid;
        public ushort MaxResults;
        [WireInfo(MinSchemaVersion = "5.4")]
        public bool IncludePayPalPayin;
        [WireInfo(MinSchemaVersion = "5.4")]
        public bool IncludeExpiredCreditCards = true;

        private string m_scs_fault_injection = null;

        public string ScsFaultInjection
        {
            get { return m_scs_fault_injection; }
            set { m_scs_fault_injection = value; }
        }

        public XRLXeGetPaymentInstruments()
        {
            MachinePuid = 0xfa00000012341234;
            MaxResults = 10;
            IncludeExpiredCreditCards = true; // default to pre-Geneva behavior
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeGetPaymentInstruments.ashx";
        }

        public bool Execute(out XRLXeGetPaymentInstrumentsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetPaymentInstrumentsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetPaymentInstrumentsResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            if (m_scs_fault_injection != null)
            {
                base.CustomHeader += "InjectedScsError: " + m_scs_fault_injection + "\r\n";
            }
            
            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeGetPaymentInstrumentsResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetPaymentInstrumentsResponse : XRLPayload
    {
        public ushort PaymentInstrumentCount;
        [WireInfo(SizeParam="PaymentInstrumentCount")]
        public PaymentInstrumentInfoEx[] PaymentInstrumentInfo;
    }

}
