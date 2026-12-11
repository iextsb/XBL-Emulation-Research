using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeContentUpdateAccessTimes : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsTitleId=true)]
        public uint TitleID;
        public uint TitleCategories;

        public XRLXeContentUpdateAccessTimes()
        {
            TitleID = XOn.XENON_DASH_TITLE_ID;
            TitleCategories = 0xffffffff;   // all title categories
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeContentUpdateAccessTimes.ashx";
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering));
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

            if(bRet)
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
