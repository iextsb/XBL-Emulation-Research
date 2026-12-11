using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeOfferPurchase : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsCountryId = true)]
        public byte CountryID;
        public ushort LanguageID;
        [XRLPayloadFld(IsTier=true)]
        public byte Tier;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;

        [WireInfo(MinSchemaVersion = "2.0")]
        public uint OfferIDLength;

        [WireInfo(SizeParam = "OfferIDLength", MinSchemaVersion = "2.0")]
        public ulong[] OfferIDs;

        [WireInfo(MaxSchemaVersion = "1.0")]        
        public ulong OfferID;

        public uint PaymentType;
        public ushort PaymentInstrumentIDLength;
        [WireInfo(SizeParam="PaymentInstrumentIDLength")]
        public string PaymentInstrumentID;

        public ushort BillingTokenLength;
        [WireInfo(SizeParam="BillingTokenLength")]
        public string BillingToken;

        [WireInfo(MinSchemaVersion = "4.0")]
        public ushort EncryptedPasswordLength;
        [WireInfo(SizeParam = "EncryptedPasswordLength", MinSchemaVersion = "4.0")]
        public string EncryptedPassword;

        public XRLXeOfferPurchase()
        {
            SetDefaults();
        }

        public XRLXeOfferPurchase(uint schemaVersion, bool useHttpAuth)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;
        }

        public void SetDefaults()
        {
            // default values:
            this.CountryID = 103;
            this.LanguageID = 1;
            this.Tier = 3;
            this.MachinePuid = MachineEditor.CreateNew().Id;;
            this.PaymentType = (uint)PaymentTypeEnum.Points;
            this.PaymentInstrumentID = "";
            this.BillingToken = "";
        }

        public void CopyMembers(XRLXeOfferPurchase old)
        {
            this.UserPuid = old.UserPuid;
            this.CountryID = old.CountryID;
            this.LanguageID = old.LanguageID;
            this.Tier = old.Tier;
            this.MachinePuid = old.MachinePuid;
            this.OfferID = old.OfferID;
            this.PaymentType = old.PaymentType;
            this.PaymentInstrumentIDLength = old.PaymentInstrumentIDLength;
            this.PaymentInstrumentID = old.PaymentInstrumentID;
            this.BillingTokenLength = old.BillingTokenLength;
            this.BillingToken = old.BillingToken;

            this.OfferIDLength = old.OfferIDLength;
            if (old.OfferIDs != null)
                this.OfferIDs = (ulong[])old.OfferIDs.Clone();
            else
                this.OfferIDs = null;

            this.SchemaVersion = old.SchemaVersion;
            this.UseHttpAuth = old.UseHttpAuth;
            this.CustomHeader = old.CustomHeader;
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeOfferPurchase.ashx";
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
            // hack to make existing version 1 tests work with version 2
            if (SchemaVersion > WireData.MakeSchemaVersion(1, 0) && (OfferIDs == null || OfferIDs.GetLength(0) == 0) && OfferID > 0)
            {
                OfferIDs = new ulong[] { OfferID };
                OfferIDLength = 1;
                OfferID = 0;
            }

            // to support schema version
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