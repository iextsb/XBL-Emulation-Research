using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserAccount;




namespace ServerTestFramework.LiveService.TestFD
{
    public class XRLMakeFriendsRequest : XRLPayload
    {
        [WireInfo(Min = 0)]
        public ulong xuid;

        [WireInfo(Min = 0)]
        public uint numberOfFriends;

        [WireInfo(Min = 0)]
        public ushort gamertagPrefixLength;

        [WireInfo(SizeParam = "gamertagPrefixLength")]
        public string gamertagPrefix;

        //
        // Helpers for client & widget code
        //

        public XRLMakeFriendsRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/MakeFriends.ashx";
        }

        public bool Execute(out XRLMakeFriendsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLMakeFriendsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLMakeFriendsResponse Response)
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
                    Response = new XRLMakeFriendsResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLMakeFriendsResponse : XRLPayload
    {
        [WireInfo(Min = 0)]
        public uint returnValue;
    }

    public class XRLUpdateFriendsPresenceRequest : XRLPayload
    {
        [WireInfo(Min = 0)]
        public ulong xuid;

        [WireInfo(Min = 0)]
        public uint percentageOfFriendsOnline;

        [WireInfo(Min = 0)]
        public uint numberOfUniqueTitles;

        //
        // Helpers for client & widget code
        //

        public XRLUpdateFriendsPresenceRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/UpdateFriendsPresence.ashx";
        }

        public bool Execute(out XRLUpdateFriendsPresenceResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLUpdateFriendsPresenceResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLUpdateFriendsPresenceResponse Response)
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
                    Response = new XRLUpdateFriendsPresenceResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLUpdateFriendsPresenceResponse : XRLPayload
    {
        [WireInfo(Min = 0)]
        public uint returnValue;
    }

    public class XRLSetPresenceForUsersRequest : XRLPayload
    {
        [WireInfo(Max = 100)]
        public ushort xuidsLen;

        [WireInfo(SizeParam = "xuidsLen")]
        public ulong[] xuids;

        public uint titleId;

        public uint stateFlags;

        [WireInfo(Max = 58)]
        public uint richPresenceStringLength;

        [WireInfo(SizeParam = "richPresenceStringLength")]
        public string richPresenceString;

        public XRLSetPresenceForUsersRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/SetPresenceForUsers.ashx";
        }

        public bool Execute(out XRLSetPresenceForUsersResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLSetPresenceForUsersResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLSetPresenceForUsersResponse Response)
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
                    Response = new XRLSetPresenceForUsersResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLSetPresenceForUsersResponse : XRLPayload
    {
        [WireInfo(Min = 0)]
        public uint returnValue;
    }
}