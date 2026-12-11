using System;
using System.IO;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Matchmaking
{
    /// <summary>
    /// counterPart for XMATCH_DEAD_XBOX
    /// </summary>
    public class XRLDeadXBox : XRLPayload
    {
        public ushort		wType;
        public ushort		cbEnt;
        public SGADDR		sgaddr;
        public uint		dwTitleID;

        protected override string GetServiceName()
        {
            return "/xmatch/deadxbox.ashx";
        }

        /// <summary>
        /// create a deadxbox request with random values
        /// </summary>
        public XRLDeadXBox()
        {
            this.wType = Constants.SGMSG_TYPE_NOTIFY_CLI_DEL;
            this.cbEnt = (ushort) Constants.SIZEDEADXBOX;
            this.sgaddr = new SGADDR();
            this.dwTitleID = Constants.TITLE_ID;
            this.ServiceId = XOService.Matchmaking;
        }
        public XRLDeadXBox(uint titleID)
        {
            this.wType = Constants.SGMSG_TYPE_NOTIFY_CLI_DEL;
            this.cbEnt = (ushort) Constants.SIZEDEADXBOX;
            this.sgaddr = new SGADDR();
            this.dwTitleID = titleID;
            this.ServiceId = XOService.Matchmaking;
        }
        /// <summary>
        /// send individual deadxbox request to matchmaking front door
        /// </summary>
        /// <param name="sServer">matchmaking front door</param>
        /// <returns></returns>
        public override bool Execute(IPEndPoint sServer)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(sServer,reqStream);

            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    uRet = true;
                }
            }
            return uRet;
        }

        /// <summary>
        /// send individual deadxbox request to matchmaking front door asynchronously
        /// </summary>
        /// <param name="sServer">matchmaking front door</param>
        /// <returns></returns>
        public void BeginExecute(IPEndPoint sServer, AsyncCallback callback)
        {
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
