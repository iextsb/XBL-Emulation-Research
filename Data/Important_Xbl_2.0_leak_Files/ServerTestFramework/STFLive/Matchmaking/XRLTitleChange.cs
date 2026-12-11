using System;
using System.IO;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Matchmaking
{
    /// <summary>
    /// Xenon: 1st new API for Xenon
    /// </summary>
    public class XRLTitleChange : XRLPayload
    {
        public ushort		wType;
        public ushort		cbEnt;
        public SGADDR		sgaddr;
        public uint			dwOldTitleID;
        public uint			dwNewTitleID;	// is the newTItleID being used somewhere???

        protected override string GetServiceName()
        {
            return "/xmatch/titlechange.ashx";
        }

        public XRLTitleChange()
        {
            this.wType = Constants.SGMSG_TYPE_NOTIFY_CLI_TCHG;
            this.cbEnt = (ushort) Constants.SIZETITLECHANGE;
            this.sgaddr = new SGADDR();
            this.dwOldTitleID = Constants.TITLE_ID;
            this.dwNewTitleID = this.dwOldTitleID + 1;	
            this.ServiceId = XOService.Matchmaking;
        }
        public XRLTitleChange(uint dwTitle)
        {
            this.wType = Constants.SGMSG_TYPE_NOTIFY_CLI_TCHG;
            this.cbEnt = (ushort) Constants.SIZETITLECHANGE;
            this.sgaddr = new SGADDR();
            this.dwOldTitleID = dwTitle;
            this.dwNewTitleID = dwTitle + 1;	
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
        /// send individual deadxbox request to matchmaking front door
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
