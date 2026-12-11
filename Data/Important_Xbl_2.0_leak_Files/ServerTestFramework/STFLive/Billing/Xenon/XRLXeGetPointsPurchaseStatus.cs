using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public enum DMPPurchaseType
    {
        XboxLiveOffers          = 1,    // defines a purchase transaction consisting only of Xbox Live offers
        MusicNetMTVContent      = 2,    // defines a purchase transaction consisting only of MusicNet tracks/albums
        SyncCastWMISContent     = 3     // defines a purchase transaction consisting only of SyncCast videos
    }

    public enum DMPOrderIDType
    {
        DMPTrackingGuid         = 1,    // represents the guid that is created for all dmp transactions
        MTVExternalOrderID      = 2     // represents the ID that MTV generates when making a call into wcmusic.OrderItems
    }

    public class PointsPurchaseQuery : XRLPayload
    {
        public ushort PurchaseType; // DMPPurchaseType
        public ushort OrderIDType; // DMPOrderIDType
       
        public ushort OrderIDLength;
        [WireInfo(SizeParam="OrderIDLength")]
        public string OrderID;

        public PointsPurchaseQuery()
        {
            // by default it is used by MTV
            PurchaseType = (ushort)DMPPurchaseType.MusicNetMTVContent;
            OrderIDType = (ushort)DMPOrderIDType.MTVExternalOrderID;
            OrderID = "";
        }
    }

    public class XRLXeGetPointsPurchaseStatusRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;

        public ushort QueryCount;
        [WireInfo(SizeParam="QueryCount")]
        public PointsPurchaseQuery [] Queries;

        public XRLXeGetPointsPurchaseStatusRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeGetPointsPurchaseStatus.ashx";
        }

        public bool Execute(out XRLXeGetPointsPurchaseStatusResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetPointsPurchaseStatusResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetPointsPurchaseStatusResponse Response)
        {
            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXeGetPointsPurchaseStatusResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class PointsPurchaseStatus : XRLPayload
    {
        public ushort OrderIDLength;
        [WireInfo(SizeParam="OrderIDLength")]
        public string OrderID;

        public int Status; // DMPTransacionStatus
    }

    public class XRLXeGetPointsPurchaseStatusResponse : XRLPayload
    {
        public ushort StatusCount;
        [WireInfo(SizeParam="StatusCount")]
        public PointsPurchaseStatus [] Statuses;
    }
}