using System;
using System.Net;
using System.Xml.Serialization;
using ServerTestFramework.LiveService.FakeAAInfoNameSpace;
using xonline.common.protocol;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Signature
{
    /// <summary>
    /// Defines a license availability that comes back from the service
    /// call to CheckLicensesAvailability
    /// </summary>
    /// <remarks>
    /// Oddly, this is defined directly in XSig, and not in the common protocol code
    /// which means that we would require a reference to XSig to allow the tests to 
    /// run properly.  I'd rather not do that, so I've copied the definition here.
    /// It can be removed if/when the definition moves to common code.
    /// </remarks>
    public class Availability
    {
        public MediaInstanceIdOfferIdPair idPair;

        public HResult hr;

        [XmlIgnoreAttribute]
        public MediaInstanceIdOfferIdPair IdPair { get { return idPair; } set { idPair = value; } }
        [XmlIgnoreAttribute]
        public HResult Hr { get { return hr; } set { hr = value; } }
    }

    public partial class XSigWebClient : System.Web.Services.Protocols.HttpPostClientProtocol
    {
        public ulong PassportPuid { get; set; }
        public ulong UserPuid { get; set; }
        public String IPAddress { get; set; }

        protected override WebRequest GetWebRequest(Uri uri)
        {
            WebRequest req = base.GetWebRequest(uri);

            if (PassportPuid != 0)
            {
                FakeAAInfo aaInfo = new FakeAAInfo(PassportPuid);
                if (IPAddress != null)
                {
                    aaInfo.IpAddressInternet = IPAddress;
                }
                aaInfo.LiveXuid = UserPuid;
                req.Headers[XHttpHdr.AUTHZ] = aaInfo.ConvertToHttpHeaderValue();
            }

            return req;
        }
    }
}