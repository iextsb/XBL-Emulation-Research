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
    public class XRLXeSubscriptionEnumerate : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;       
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        public byte UserTier;
        public byte CountryID;
        public ushort LanguageID;
        public ushort GameRating;
        public uint OfferType; // live, game, 24-hour, add-on
        public uint PaymentType; // credit card, token, points, etc
        public uint TitleID;
        public uint TitleCategories;
        public ushort RequestFlags; // queryfornew, queryforequivalent etc...
        public int StartingIndex;
        public int MaxResults;

        public bool QueryForNew
        {
            get
            {
                return IsFlagSet((ushort)QueryFlagsEnum.QueryForNew, RequestFlags);
            }
            set
            {
                SetFlag((ushort)QueryFlagsEnum.QueryForNew, value, ref RequestFlags);
            }
        }

        public bool QueryForRenewals
        {
            get
            {
                return IsFlagSet((ushort)QueryFlagsEnum.QueryForRenewals, RequestFlags);
            }
            set
            {
                SetFlag((ushort)QueryFlagsEnum.QueryForRenewals, value, ref RequestFlags);
            }
        }

        public bool QueryForCurrent
        {
            get
            {
                return IsFlagSet((ushort)QueryFlagsEnum.QueryForCurrent, RequestFlags);
            }
            set
            {
                SetFlag((ushort)QueryFlagsEnum.QueryForCurrent, value, ref RequestFlags);
            }
        }

        public bool QueryForExpired
        {
            get
            {
                return IsFlagSet((ushort)QueryFlagsEnum.QueryForExpired, RequestFlags);
            }
            set
            {
                SetFlag((ushort)QueryFlagsEnum.QueryForExpired, value, ref RequestFlags);
            }
        }

        public bool QueryForSuspended
        {
            get
            {
                return IsFlagSet((ushort)QueryFlagsEnum.QueryForSuspended, RequestFlags);
            }
            set
            {
                SetFlag((ushort)QueryFlagsEnum.QueryForSuspended, value, ref RequestFlags);
            }
        }

        public XRLXeSubscriptionEnumerate()
        {
            // some default data to help out the users
            this.MachinePuid = XbosUser.DefaultMachinePuid;
            this.UserTier = 3;    // Silver
            this.CountryID = 103; // US
            this.LanguageID = 1;  // English
            this.GameRating = 1;  // ESRB Early Childhood
            this.OfferType = (uint)OfferingTypeEnum.Subscription; 
            this.PaymentType = (uint)PaymentTypeEnum.Token;
            this.TitleCategories = 0xffffffff;
            this.TitleID = XOn.XENON_DASH_TITLE_ID;
            this.RequestFlags = (ushort)QueryFlagsEnum.QueryForCurrent;
            this.StartingIndex = 0;
            this.MaxResults = 30;
        }


        protected override string GetServiceName()
        {
            return "/xbos/XeSubscriptionEnumerate.ashx";
        }

        public bool Execute(out XRLXeSubscriptionEnumerateResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_base_subscription), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeSubscriptionEnumerateResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeSubscriptionEnumerateResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeSubscriptionEnumerateResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeSubscriptionEnumerateResponse : XRLPayload
    {
        public ushort OffersReturned;
        [WireInfo(SizeParam="OffersReturned")]
        public BasicSubscriptionInfo [] Subscriptions;
        public int OffersTotal;
    }
}