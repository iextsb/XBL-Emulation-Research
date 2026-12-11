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
    public class XRLXeAssetEnumerate : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserPuid;
        public ulong MachinePuid;
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId;
        [WireInfo(MinSchemaVersion = "6.9")]
        public bool signAssets;

        public uint Flags;      // unused
        public ushort StartingIndex;
        public ushort MaxResults;        

        public XRLXeAssetEnumerate()
        {
            // setup some default values
            this.MachinePuid = XbosUser.DefaultMachinePuid;
            this.TitleId = XOn.DASH_TITLE_ID;
            this.Flags = 0;
            this.StartingIndex = 0;
            this.MaxResults = 30;
            this.signAssets = true;
        }

        public void CopyMembers(XRLXeAssetEnumerate old)
        {
            this.UserPuid = old.UserPuid;
            this.MachinePuid = old.MachinePuid;
            this.TitleId = old.TitleId;
            this.Flags = old.Flags;
            this.StartingIndex = old.StartingIndex;
            this.MaxResults = old.MaxResults;
            this.signAssets = old.signAssets;

            // custom schema data
            this.SchemaVersion = old.SchemaVersion;
            this.CustomHeader = old.CustomHeader;
        }

        protected override string GetServiceName()
        {
            return "/xbos/AssetEnumerate.ashx";
        }

        public bool Execute(out XRLXeAssetEnumerateResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeAssetEnumerateResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeAssetEnumerateResponse Response)
        {
            // allows custom schema to be sent
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeAssetEnumerateResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    // Signable asset structure. 
    public class AssetPackage : WireData
    {
        public DateTime dtAssets;

        public uint cAssets;
        public uint cTotalAssets;

        [WireInfo(SizeParam = "cAssets")]
        public Asset[] Assets;
    }

    public class XRLXeAssetEnumerateResponse : XRLPayload
    {
        public const int ASSET_SIGNATURE_SIZE = 256;

        [WireInfo(ArraySize = ASSET_SIGNATURE_SIZE)]
        public byte[] Signature;

        public AssetPackage Package;
    }
}