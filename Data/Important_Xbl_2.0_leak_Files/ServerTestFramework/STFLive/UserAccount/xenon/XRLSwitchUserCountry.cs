using System;
using System.IO;
using System.Net;

using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLSwitchUserCountry : XRLPayload
    {
        public Guid TrackingGuid;

        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;

        public AddressInfoData AddressInfo;

        public byte CountryId;

        public int CultureId;

        [WireInfo(Serialize=false)]
        public bool V2;

        public XRLSwitchUserCountry()
        {
            TrackingGuid = Guid.NewGuid();

            // need to use HTTP auth for web-only requests
            UseHttpAuth = true;

            // need to be the web_title_id to use this API
            Slot.titleId = XOn.WEB_TITLE_ID;
        }

        public XRLSwitchUserCountry(ulong userPuid, byte newCountryId, ushort newLanguageId)
            : this(userPuid, newCountryId, newLanguageId, false)
        {
        }

        public XRLSwitchUserCountry(ulong userPuid, byte newCountryId, ushort newLanguageId, bool V2)
            : this()
        {
            AddressInfoData newAddress = new AddressInfoData();
            newAddress.SetDefaultAddress((XeUser.Country)newCountryId);

            this.UserPuid = userPuid;
            this.AddressInfo = newAddress;
            this.CountryId = newCountryId;
            this.CultureId = CountryLanguage.GetCultureId(newCountryId, newLanguageId);
            this.V2 = V2;
        }

        protected override string GetServiceName()
        {
            if ( V2 )
            {
                return "/xuacs/SwitchUserCountryV2.ashx";
            }
            else
            {
                return "/xuacs/SwitchUserCountry.ashx";
            }
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int));
        }

        public override bool Execute(LiveServer sServer)
        {
            return Execute(sServer.EPDefault);
        }

        public override bool Execute(IPEndPoint endPoint)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            if (bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    uRet = true;
                }
            }

            return uRet;
        }
    }
}
