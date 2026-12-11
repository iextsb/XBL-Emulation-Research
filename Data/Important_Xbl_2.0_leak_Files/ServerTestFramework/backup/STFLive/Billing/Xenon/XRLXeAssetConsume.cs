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
    public class XRLXeAssetConsume : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        public ulong MachinePuid;
        [XRLPayloadFld(IsTitleId=true)]
        public uint TitleId;

        [WireInfo(MinSchemaVersion = "6.9")]
        public Guid trackingGuid;

        public uint cAssets;
        [WireInfo(SizeParam="cAssets")]
        public Asset[] Assets;

        public XRLXeAssetConsume()
        {
            // setup some default values
            this.MachinePuid = XbosUser.DefaultMachinePuid;
            this.TitleId = XOn.DASH_TITLE_ID;
        }

        public XRLXeAssetConsume(uint titleId, ulong userPuid, Asset[] assets) : this()
        {
            this.TitleId = titleId;
            this.UserPuid = userPuid;
            this.Assets = assets;
        }

        public XRLXeAssetConsume(uint titleId, ulong userPuid, Asset[] assets, Guid trackingGuid)
            : this()
        {
            this.TitleId = titleId;
            this.UserPuid = userPuid;
            this.Assets = assets;
            this.trackingGuid = trackingGuid;
            this.SchemaVersion = WireData.MakeSchemaVersion(6, 9);
        }

        public void CopyMembers(XRLXeAssetConsume old)
        {
            this.UserPuid = old.UserPuid;
            this.MachinePuid = old.MachinePuid;
            this.TitleId = old.TitleId;
            this.cAssets = old.cAssets;
            this.trackingGuid = old.trackingGuid;

            if (old.Assets != null)
                this.Assets = (Asset[])old.Assets.Clone();
            else
                this.Assets = old.Assets;

            // custom schema data
            this.SchemaVersion = old.SchemaVersion;
            this.CustomHeader = old.CustomHeader;
        }

        protected override string GetServiceName()
        {
            return "/xbos/AssetConsume.ashx";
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
            // allows custom schema to be sent
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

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