using System;
using System.Text;
using System.Globalization;
using System.IO;
using System.Net;
using ServerTestFramework.LiveService.Signature;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using xonline.common.config;
using xonline.common.service;
using xonline.common.protocol;
using System.Security.Cryptography;

namespace ServerTestFramework.LiveService.Storage
{
    /// <summary>
    /// This class is for delete a file from storage database
    /// </summary>
    public class XRLRemoveFile : XRLPayload
    {
        public MyRemoveFileToken    accessToken;
        public uint         uiTitleId;
        public uint         uiTitleVersion;

        protected override string GetServiceName()
        {
            return "/stfd/RemoveFile.ashx";
        }
        protected IPEndPoint stfd = new IPEndPoint(Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage).Address,
                                                    Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage).Port);

        /// <summary>
        /// Set or get Storage Front door
        /// </summary>
        public IPEndPoint Server
        {
            get {return stfd;}
            set {stfd = value;}
        }
        private void SetConstructor(string pathName, uint TitleID)
        {
            uint    randomTitleVersion = (uint)RandomEx.GlobalRandGen.Next();

            ulong randomUserPUID = (RandomEx.GlobalRandGen.NextUlong() & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_UserPuidMask;
            ulong randomXBoxPUID = (RandomEx.GlobalRandGen.NextUlong() & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_XenonMachinePuidMask;

            accessToken     = new MyRemoveFileToken();
            accessToken.baseAT.flags = 0;
            accessToken.baseAT.operation = (ushort)Constants.Operation.FileRemove;
            accessToken.baseAT.pathName = pathName;
            if(pathName != null)
                accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
            else
                accessToken.baseAT.pathNameLen = 0;

            accessToken.baseAT.serviceId = (uint)XOService.Stats;
            accessToken.baseAT.userPuid = randomUserPUID;
            accessToken.baseAT.version = Constants.accessTokenVersion;
            accessToken.baseAT.xboxPuid = randomXBoxPUID;
            accessToken.removeAT.tokenExpirationDate = (long)System.DateTime.UtcNow.AddHours(1).ToFileTimeUtc();

            //need to resign the access Token
            byte[] signDataWithExtra = (byte[])accessToken;
            int sizeDataToSign = accessToken.baseAT.Size() + 8;//20 is tokenExp
            byte[] signData = new byte[sizeDataToSign];
            Array.Copy(signDataWithExtra, 0, signData, 0, sizeDataToSign);
            XSigSignature signature = new XSigSignature();
            signature.Initialize();
            signature._serviceId = (uint)XOService.Stats;

            SHA1 sha1 = new SHA1CryptoServiceProvider();
            signature.ComputeSignature(sha1.ComputeHash(signData));
            
            accessToken.removeAT.signature = (byte[])signature;
            accessToken.removeAT.signatureLen = Constants.sizeSignature;

            this.uiTitleId = TitleID;
            this.uiTitleVersion = randomTitleVersion;

            // we use setup SG slot manually, we won't use XRLPayld attribute at all
            this.ManualSlotSetup = true;
            this.Slot.machinePuid = accessToken.baseAT.xboxPuid;
            this.Slot.userPuid0 = accessToken.baseAT.userPuid;
            this.Slot.titleId = this.uiTitleId;
            this.Slot.titleVersion = this.uiTitleVersion;
            this.Slot.ClearServices();
            this.Slot.AddService(XOService.Storage);

            this.ServiceId=XOService.Storage;
        }
        /// <summary>
        /// XRLRemoveFile constructor that takes two parameters
        /// </summary>
        /// <param name="pathName">pathName of the file that need to be removed</param>
        /// <param name="TitleID">titleID of the file that need to be removed</param>
        public XRLRemoveFile(string pathName, uint TitleID, string permissionType)
        {
            SetConstructor(pathName, TitleID);
            int startPos = 0;
            string            subStr = "";
            StringBuilder    temp = new StringBuilder();
            if(pathName != null)
            {
                startPos = pathName.IndexOf("t:");
                if(startPos != -1)
                {
                    subStr = pathName.Substring(startPos + 2);
                    temp = new StringBuilder();
                    for (int i = 0; i < subStr.IndexOf(@"/"); i++)
                        temp.Append(subStr[i]);
                    this.uiTitleId = (uint)(Int32.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier));
                    this.Slot.titleId = this.uiTitleId;
                }
            }
            ulong    requestId = 0;
            uint    ip = 0;
            byte [] addr;
            HTTPAuthData    authData;
            switch(permissionType)
            {
                case "All":
                    this.accessToken.removeAT.signature = null;
                    this.accessToken.removeAT.signatureLen = 0;
                    break;
                case "Owner":
                    this.accessToken.removeAT.signature = null;
                    this.accessToken.removeAT.signatureLen = 0;
                    this.accessToken.baseAT.serviceId = 0;
                    // owner means the userPUID in the pathName should be the same as AccessToken
                    if(pathName != null)
                    {
                        startPos = pathName.IndexOf("u:");
                        if(startPos != -1)
                        {
                            subStr = pathName.Substring(startPos+2);
                            temp = new StringBuilder();
                            for (int i = 0; i < subStr.IndexOf(@"/"); i++)
                                temp.Append(subStr[i]);
                            long userID = Int64.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier);
                            this.accessToken.baseAT.userPuid= (ulong)userID;
                            this.Slot.userPuid0 = (ulong)userID;
                        }
                    }
                    break;
                case "ServiceAddr":
                    // this is a dataCenter RemoveFile request, needs to use HTTPAuthData header
                    requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
					addr = Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Address.GetAddressBytes();
					for(int i = 0; i < addr.Length; i++)
                        ip = (ip << 8) + addr[i];
                    authData = new HTTPAuthData((ushort) Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Port,
                        ip,requestId,0,this.uiTitleId,(uint)XOService.Storage,0);
                    authData.dwTitleVersion = this.uiTitleVersion;
                    this.CustomHeader = HTTPAuthData.HTTP_HEADER_AUTH_DATA + ":" +
                        authData.GetBase64EncodedString() + "\r\n";

                    this.accessToken.removeAT.signature = null;
                    this.accessToken.removeAT.signatureLen = 0;
                    //for game clips and GlobalTitleStorage, request comes from tool
					if(pathName != null)
					{
						if(pathName.IndexOf("title") != -1)
						{
							this.accessToken.baseAT.serviceId = (uint)XOService.Storage;
						}
						else if(pathName.StartsWith("//msg"))
						{
							this.accessToken.baseAT.serviceId = 0;
						}
					}
                    this.accessToken.baseAT.userPuid = 0;
                    this.accessToken.baseAT.xboxPuid = 0;
                    break;
                case "Team":
                    // find titleID and teamPUID and userPUID from pathName
                    ulong    []teamPUIDList = new ulong[1];
                    if(pathName != null)
                    {
                        startPos = pathName.IndexOf("u:");
                        if(startPos != -1)
                        {
                            subStr = pathName.Substring(startPos);
                            int teamPUIDEndPos = subStr.IndexOf(@"/")-1;
                            int teamPUIDLen = teamPUIDEndPos - 2+1;
                            teamPUIDList[0] = (ulong)Int64.Parse(subStr.Substring(2,teamPUIDLen),NumberStyles.AllowHexSpecifier);
                            int titleIDStartPos = subStr.IndexOf(@"/") + 1;
                            string tIDStr = subStr.Substring(titleIDStartPos);
                            int len = tIDStr.IndexOf(@"/");
                            uint tiID = (uint)Int32.Parse(tIDStr.Substring(0,len),NumberStyles.AllowHexSpecifier);
                            this.uiTitleId = this.Slot.titleId = tiID;
                        }
                        // team tickets is requred
                        this.accessToken.baseAT.flags = 1;
                        this.accessToken.removeAT.signature = null;
                        this.accessToken.removeAT.signatureLen = 0;
                        // append team tickets at the end of request
                        byte []key    = new byte[16];
                        new Random().NextBytes(key);
                        ulong    userPUID = this.accessToken.baseAT.userPuid;
                        this.Slot.SetKey(key);
                    }
                    break;
                default:
                    break;
            }
        }
        /// <summary>
        /// If this is a dataCenter RemoveFile request,then we need append HTTPAuthData header
        /// </summary>
        /// <param name="endPoint"></param>
        /// <param name="reqStream"></param>
        /// <returns></returns>
        public override byte[] GenerateHttpHeader(IPEndPoint endPoint, MemoryStream reqStream)
        {
            if(this.CustomHeader == String.Empty)
                return base.GenerateHttpHeader(endPoint, reqStream);
            else    // there is HTTPAuthData Header
            {
                endPoint.Port = (ushort)Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Port;
                return base.GenerateHttpHeader(endPoint, reqStream);
            }
        }
        /// <summary>
        /// Send XRLRemoveFile http request to stfd
        /// </summary>
        /// <param name="sServer">storage front door</param>
        /// <returns></returns>
        public override bool Execute()
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(this.Server,reqStream);

            if( bRet )
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                    uRet = true;
            }
            return uRet;
        }
    }
}