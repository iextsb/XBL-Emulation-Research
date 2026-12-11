using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeABCHGetContactlistGamertags : XRLPayload
    {    
        static ushort QueryAtSignupForUsersInABCHandXBL         = 0x0001;
        static ushort QueryAtLoginForUsersInABCHandXBL          = 0x0002;

        public ulong userPuid;
        public ushort requestFlags; 

        public bool queryAtSignupForUsersInABCHandXBL
        {
            get
            {
                return IsFlagSet(QueryAtSignupForUsersInABCHandXBL, requestFlags);
            }
            set
            {
                SetFlag(QueryAtSignupForUsersInABCHandXBL, value, ref requestFlags);
            }
        }

        public bool queryAtLoginForUsersInABCHandXBL
        {
            get
            {
                return IsFlagSet(QueryAtLoginForUsersInABCHandXBL, requestFlags);
            }
            set
            {
                SetFlag(QueryAtLoginForUsersInABCHandXBL, value, ref requestFlags);
            }
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeABCHGetContactlistGamertags.ashx";
        }

        public bool Execute(out XRLXeABCHGetContactlistGamertagsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeABCHGetContactlistGamertagsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeABCHGetContactlistGamertagsResponse Response)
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
                    Response = new XRLXeABCHGetContactlistGamertagsResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeABCHGetContactlistGamertagsResponse : XRLPayload
    {
        public ushort ABCHGetContactlistItemCount;
        [WireInfo(SizeParam="ABCHGetContactlistItemCount")]
        public XRLABCHGetContactlistItem [] items;
    }

    public class XRLABCHGetContactlistItem : XRLPayload
    {
        static ushort UserInABCH            = 0x0001;
        static ushort UserInXBL             = 0x0002;

        public ulong puid;
        public ushort gamertagLength = 0;
        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;
        public ushort pmnLength = 0;
        [WireInfo(SizeParam="pmnLength")]
        public string pmn;
        public ushort displayNameLength = 0;
        [WireInfo(SizeParam="displayNameLength")]
        public string displayName;
        public ushort responseFlags; 

        public bool userInABCH
        {
            get
            {
                return IsFlagSet(UserInABCH, responseFlags);
            }
            set
            {
                SetFlag(UserInABCH, value, ref responseFlags);
            }
        }

        public bool userInXBL
        {
            get
            {
                return IsFlagSet(UserInXBL, responseFlags);
            }
            set
            {
                SetFlag(UserInXBL, value, ref responseFlags);
            }
        }
    }

}
