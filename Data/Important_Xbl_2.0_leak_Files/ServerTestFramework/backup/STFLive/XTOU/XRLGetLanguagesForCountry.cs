using System.Net;               // IPEndPoint
using System.IO;                // MemoryStream
using xonline.common.config;    // VirtualInterface

namespace ServerTestFramework.LiveService.XTOU
{
    public class XRLGetLanguagesForCountry : XRLPayload
    {
        public byte countryId;

        public XRLGetLanguagesForCountry()
        {
        }

        protected override string GetServiceName()
        {
            return "/xtou/GetLanguagesForCountry.ashx";
        }

        public bool Execute(out XRLGetLanguagesForCountryResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xtou), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLGetLanguagesForCountryResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLGetLanguagesForCountryResponse Response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLGetLanguagesForCountryResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XtouLanguageDefinition : XRLPayload
    {
        public int languageId;

        public ushort languageNameLength = 0;

        [WireInfo(SizeParam = "languageNameLength")]
        public string languageName;
    }

    public class XRLGetLanguagesForCountryResponse : XRLPayload
    {
        public ushort count;
        [WireInfo(SizeParam = "count")]
        public XtouLanguageDefinition[] languageDefinitions;
    }
}
