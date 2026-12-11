using System;
using System.Net;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using System.Globalization;
using ServerTestFramework.LiveService.Presence;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Storage
{
    /// <summary>
    /// This class is for get quota data from storage database
    /// </summary>
    public class XRLGetQuota : XRLPayload
    {
        public uint  domainId;
        public uint  titleId;
        public uint  keyType;
        public ulong keyValue;

        protected override string GetServiceName()
        {
            return "/stfd/getquota.ashx";
        }
        protected IPEndPoint stfd = Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int);
        public IPEndPoint Server
        {
            get {return stfd;}
            set {stfd = value;}
        }

        /// <summary>
        /// default constructor for XRLGetQuota
        /// normally will be used for negative test cases
        /// </summary>
        public XRLGetQuota(uint domain, uint title, uint keyT, ulong keyVal)
        {
            // all GetQuota request are datacenter requests
			// since we use configdb, it is taken care of by VirtualInterface.stfd_storage_int
			// this.stfd.EPDefault.Port = Global.Env.XStoreServer.EPBack[0].Port;

            domainId = domain;
            titleId = title;
            keyType = keyT;
            keyValue = keyVal;

            this.ServiceId = XOService.Storage;
        }
        /// <summary>
        /// send GetQuota request to stfd:11140 since it's a datacenter request
        /// </summary>
        /// <param name="Response"></param>
        /// <returns></returns>

        public bool Execute(out XRLGetQuotaResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(this.Server,reqStream);

            Response = null;
            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLGetQuotaResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);
                    uRet = true;
                }
            }
            return uRet;
        }
    }
    /// <summary>
    /// This class is for XRLGetQuotaResponse
    /// </summary>
    public class XRLGetQuotaResponse : XRLPayload
    {
        public ulong maxFileSize;
        public ulong totalBytesMax;
        public ulong totalBytesUsed;
        public uint  totalFilesMax;
        public uint  totalFilesUsed;
    }
}
