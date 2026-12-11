using System;
using System.IO;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Matchmaking
{
    /// <summary>
    /// counterPart for XMATCH_DELETE_SESSION
    /// </summary>
    public class XRL2DeleteSession : XRLPayload
    {
        public	uint	dwMessageLength;
        [XRLPayloadFld(ArraySize=8)]
        public	byte[]	SessionID;
        public	uint	dwTitleID;

        public override void WriteStream(BinaryWriter binaryWriter)
        {
            binaryWriter.Write(dwMessageLength);
            if (SessionID != null)
            {
                binaryWriter.Write(SessionID);
            }
            binaryWriter.Write(dwTitleID);
        }

        protected override string GetServiceName()
        {
            return "/xmatch/xmatchhostDelete2.ashx";
        }

        /// <summary>
        /// delete session with specified sessionID
        /// </summary>
        /// <param name="sessID"></param>
        public XRL2DeleteSession(byte[] sessID, uint TitleID)
        {
            this.dwMessageLength = Constants.SIZEDELETESESSION;
            this.dwTitleID = TitleID;
            this.SessionID = (byte[])sessID.Clone();
            this.ServiceId = XOService.Matchmaking;
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd));
        }

        /// <summary>
        /// send deleteSession request to matchmaking front door
        /// </summary>
        /// <param name="sServer">matchmaking front door</param>
        /// <returns></returns>
        public void BeginExecute(IPEndPoint sServer, AsyncCallback callback)
        {
            MatchUtil.SetSGInfo(this, CSGInfo.ClientType.Xenon, dwTitleID, null);
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );
            
            BeginInternalExecute(sServer, reqStream, callback);
        }
        
        public bool EndExecute(IAsyncResult ar) {
            bool bRet = EndInternalExecute(ar);
            bool uRet = false;

            if( bRet )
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
