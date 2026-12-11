using System;
using System.Net;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using System.Data.SqlClient;
using System.Text;
using System.Globalization;
using Microsoft.Webstore.WstClient;
using ServerTestFramework;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Signature;
using ServerTestFramework.Utilities;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.webstore;

namespace ServerTestFramework.LiveService.Storage
{
    /// <summary>
    /// This class is used to upload a file to storage database
    /// </summary>
    public class XRLWriteFile : XRLPayload
    {
        public MyWriteFileToken  accessToken;

        //    [XRLPayloadFld(IsTitleId=true)]
        public uint         uiTitleId;
        //    [XRLPayloadFld(IsTitleVersion=true)]
        public uint         uiTitleVersion;
        public byte         bUserCountryId;
        public byte         bCompressionType;
        public uint         uiContentType;
        [XRLPayloadFld(ArraySize=Constants.sizeHash)]
        public byte[]       blobHash;
        [XRLPayloadFld(ArraySize=Constants.sizeSignature)]
        public byte[]       blobSignature;
        public uint         blobDataLen;
        public ushort        attributesLen;
        public uint         uiBlobSizeCompressed;
        public byte[]        attributes;
        public byte[]        blobData;

        protected IPEndPoint stfd = new IPEndPoint(Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage).Address,
													Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage).Port);

        [WireInfo(Serialize=false)]
        private static RandomEx RandGen = new RandomEx();

        /// <summary>
        /// Set or get Storage Front door
        /// </summary>
        public IPEndPoint Server
        {
            get {return stfd;}
            set {stfd = value;}
        }
        
        //        protected override XOService[] GetServices()
        //        {
        //            return new XOService[1] {XOService.Storage};
        //        }
        protected override string GetServiceName()
        {
            return "/stfd/writefile.ashx";
        }

        private void setConstructor(uint uiFileSize, string pathName, bool stress)
        {
            uint titleVersion = (uint)RandGen.Next();
            setConstructor(uiFileSize, pathName, stress, titleVersion);
        }

        private void setConstructor(uint uiFileSize, string pathName, bool stress, uint titleVersion)
        {
            uint titleID = 0;
            setConstructor(uiFileSize, pathName, stress, titleVersion, ref titleID);
        }

        private void setConstructor(uint uiFileSize, string pathName, bool stress, uint titleVersion,
            ref uint TitleId)
        {
            ulong randomUserPUID = ((ulong)((RandGen.NextDouble()) * 0xffffffffffffffff) & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_UserPuidMask;
            uint    randomUserCountryId = (byte)RandGen.Next(255);
            ulong randomXBoxPUID = ((ulong)((RandGen.NextDouble()) * 0xffffffffffffffff) & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_XenonMachinePuidMask;

            if (TitleId == 0)
            {
                // extract titleID from pathName
                int startPos = pathName.IndexOf("t:");
                if (startPos == -1)    // pathName doesn't have title ID
                    TitleId = (uint)RandGen.Next();
                else
                {
                    string subStr = pathName.Substring(startPos + 2);
                    StringBuilder temp = new StringBuilder();
                    for (int i = 0; i < subStr.IndexOf(@"/"); i++)
                        temp.Append(subStr[i]);
                    TitleId = (uint)Int32.Parse(temp.ToString(), NumberStyles.AllowHexSpecifier);
                }
            }

            accessToken     = new MyWriteFileToken();
            accessToken.baseAT.flags = 0;
            accessToken.baseAT.operation = (ushort)Constants.Operation.FileWrite;
            accessToken.baseAT.pathName = pathName;
            accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
            accessToken.baseAT.serviceId = (uint)XOService.Stats;
            accessToken.baseAT.userPuid = randomUserPUID;
            accessToken.baseAT.version = Constants.accessTokenVersion;
            accessToken.baseAT.xboxPuid = randomXBoxPUID;
            accessToken.writeAT.fileExpirationDate = (long)System.DateTime.UtcNow.AddHours(96).ToFileTimeUtc();
            accessToken.writeAT.tokenExpirationDate = (long)System.DateTime.UtcNow.AddHours(96).ToFileTimeUtc();
            accessToken.writeAT.maxFileSize = Constants.maxFileSize;
            accessToken.writeAT.signature = new Byte[Constants.sizeSignature];
            accessToken.writeAT.signatureLen = Constants.sizeSignature;

            //call XSig to get AccessToken signed
            byte[] signDataWithExtra = (byte[])accessToken;
            int sizeDataToSign = accessToken.baseAT.Size() + 20;//20 is fileExp/tokenExp/maxFilesize
            byte[] signData = new byte[sizeDataToSign];
            Array.Copy(signDataWithExtra, 0, signData, 0, sizeDataToSign);
            XSigSignature signature = new XSigSignature();
            signature.Initialize();
            signature._serviceId = (uint)XOService.Stats;

            SHA1 sha1 = new SHA1CryptoServiceProvider();
            signature.ComputeSignature(sha1.ComputeHash(signData));
            accessToken.writeAT.signature = (byte [])signature;


            byte [] blob = new byte[uiFileSize];
            if(stress == false)
                RandGen.NextBytes(blob);
            //            int randomNumber = 0;
            //            for (int i = 0; i < blob.Length; i++)
            //            {
            //                randomNumber = new Random(unchecked((int)System.DateTime.Now.Ticks)).Next();
            //                blob[i] = (byte)(randomNumber%256);
            //            }
            this.blobData = blob;
            this.uiTitleId = TitleId;
            this.uiTitleVersion = titleVersion;
            this.bUserCountryId = (byte)randomUserCountryId;
            this.bCompressionType = (byte)Constants.CompressionType.Uncompressed;
            this.uiContentType = (uint)Constants.ContentType.ContentPackage;
            this.blobHash = new SHA1CryptoServiceProvider().ComputeHash(blob);
            //TODO:the blobSignature computed from blobHash;should be signed by XSig
            this.blobSignature = new byte [Constants.sizeSignature];
            for(int i = 0; i < Constants.sizeSignature; i++)
                this.blobSignature[i] = 8;

            this.uiBlobSizeCompressed = (uint)blob.Length;
            this.blobDataLen = (uint)blob.Length;
            this.attributes = null;
            this.attributesLen = 0;

            // we use setup SG slot manually, we won't use XRLPayld attribute at all
            this.ManualSlotSetup = true;
            this.Slot.machinePuid = accessToken.baseAT.xboxPuid;
            this.Slot.userPuid0 = accessToken.baseAT.userPuid;
            this.Slot.titleId = this.uiTitleId;
            this.Slot.titleVersion = this.uiTitleVersion;
            this.Slot.userFlag0 = (uint)this.bUserCountryId <<8;
            this.Slot.ClearServices();
            this.Slot.AddService(XOService.Storage);
            //    this.Slot.services = GetServices();

            this.ServiceId = XOService.Storage;
        }
        /// <summary>
        /// default constructor for XRLWriteFile
        /// </summary>
        public XRLWriteFile()
        {
            uint    randomTitleId = (uint)RandGen.Next();
            ulong    randomPartitionKeyValue = (ulong)((RandGen.NextDouble()) * 0xffffffffffffffff);
            string pathName = "//stats."+randomTitleId.ToString("x")
                + "/u:" + randomPartitionKeyValue.ToString("x") + "/" + randomTitleId.ToString("x")
                + "/" + Guid.NewGuid().ToString();

            setConstructor(102400, pathName, false);
        }
        /// <summary>
        /// XRLWriteFile constructor that takes four parameters
        /// Can be used together with stats API to upload a file
        /// </summary>
        /// <param name="titleID">titleID of the upload file</param>
        /// <param name="uiFileSize">filesize of the upload file in byte</param>
        /// <param name="pathName">stats generated pathName of the upload file</param>
        /// <param name="UserPuid">userPUID that upload the file</param>
        public XRLWriteFile(uint titleID,uint uiFileSize, string pathName, ulong UserPuid)
        {
            setConstructor(uiFileSize, pathName, false);
            this.accessToken.baseAT.pathName = pathName;
            this.accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
            this.accessToken.baseAT.userPuid = UserPuid;
            this.Slot.userPuid0 = UserPuid;
            this.uiTitleId = titleID;
            this.Slot.titleId = this.uiTitleId;

            //need to resign the access Token
            byte[] signDataWithExtra = (byte[])accessToken;
            int sizeDataToSign = accessToken.baseAT.Size() + 20;//20 is fileExp/tokenExp/maxFilesize
            byte[] signData = new byte[sizeDataToSign];
            Array.Copy(signDataWithExtra, 0, signData, 0, sizeDataToSign);
            XSigSignature signature = new XSigSignature();
            signature.Initialize();
            signature._serviceId = (uint)XOService.Stats;

            SHA1 sha1 = new SHA1CryptoServiceProvider();
            signature.ComputeSignature(sha1.ComputeHash(signData));
            this.accessToken.writeAT.signature = (byte [])signature;
        }
        /********************************************************************
         * The followings are for Tsunami feature
         ********************************************************************/
        /// <summary>
        /// Tsunami testing: different domain has different permission type
        /// </summary>
        /// <param name="permissionType">None/All/Owner/Team/UserToken/ServiceToken/ServiceAddr</param>
        public XRLWriteFile(string permissionType, string pathName)
            : this(permissionType, pathName, 1024, false) {}

        public XRLWriteFile(string permissionType, string pathName, uint uiFileSize, bool stress)
            : this(permissionType, pathName, uiFileSize, stress, (uint)RandGen.Next()) {}

        public XRLWriteFile(string permissionType, string pathName, uint uiFileSize, bool stress, uint titleVersion)
            : this (permissionType, pathName, uiFileSize, stress, titleVersion, 0) {}

        public XRLWriteFile(string permissionType, string pathName, uint uiFileSize, bool stress, uint titleVersion, 
            uint TitleID)
        {
            uint _titleID = TitleID;
            setConstructor(uiFileSize, pathName, stress, titleVersion, ref _titleID);
            this.Slot.titleId = this.uiTitleId = _titleID;
            int startPos;
            string subStr = "";
            StringBuilder temp;

            switch(permissionType)
            {
                case "All":
                    this.accessToken.writeAT.signature = null;
                    this.accessToken.writeAT.signatureLen = 0;
                    // if this is for messaging, then //msg.<countryid>/u:....
                    startPos = pathName.IndexOf("msg");
                    if(startPos != -1)
                    {
                        subStr = pathName.Substring(startPos + 4);
                        temp = new StringBuilder();
                        for (int i = 0; i < subStr.IndexOf(@"/"); i++)
                            temp.Append(subStr[i]);
                        this.bUserCountryId = Byte.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier);
                        this.Slot.userFlag0 = (uint)this.bUserCountryId <<8;
                    }
                    break;
                case "ServiceToken":
                    // gameClips use ServiceToken
                    startPos = pathName.IndexOf("stats");
                    if(startPos != -1)
                    {
                        // find titleID from pathName //stats.123/u:89898/123/dkfjkdjfkd
                        string temp2 = pathName.Substring(8,pathName.IndexOf(@"/u:")-8);
                        this.uiTitleId = this.Slot.titleId = (uint)Int32.Parse(temp2,NumberStyles.AllowHexSpecifier);
                    }
                    break;
                case "Owner":
                    this.accessToken.writeAT.signature = null;
                    this.accessToken.writeAT.signatureLen = 0;
                    this.accessToken.baseAT.serviceId = 0;
                    // owner means the userPUID in the pathName should be the same as AccessToken
                    startPos = pathName.IndexOf("u:");
                    if(startPos != -1)
                    {
                        subStr = pathName.Substring(startPos+2);
                        temp = new StringBuilder();
                        for (int i = 0; i < subStr.IndexOf(@"/"); i++)
                            temp.Append(subStr[i]);
                        if(temp.ToString().Length != 0)
                        {
                            long userID = Int64.Parse(StorUtil.LettersAndDigitsFromString(temp.ToString()),
                                NumberStyles.AllowHexSpecifier);
                            this.accessToken.baseAT.userPuid = (ulong)userID;
                            this.Slot.userPuid0 = (ulong)userID;
                        }
                    }
                    // find titleID from pathName
                    if((subStr.Length !=1) && (subStr.Length != 0))
                    {
                        int        titleIDStartPos = subStr.IndexOf(@"/") + 1;
                        string    tIDStr = subStr.Substring(titleIDStartPos);
                        int        len = tIDStr.IndexOf(@"/");
                        if(len > 0)
                        {
                            string tempid = "";
                            foreach (char c in tIDStr.Substring(0, len))
                            {
                                if (Char.IsLetterOrDigit(c))
                                {
                                    tempid += c;
                                }
                            }
                            uint    tID = (uint)Int32.Parse(tempid, NumberStyles.AllowHexSpecifier);
                            this.uiTitleId = this.Slot.titleId = tID;
                        }
                    }
                    break;
                case "ServiceAddr":
                    // this is a dataCenter WriteFile request, needs to use HTTPAuthData header
                    ulong    requestId = (ulong)RandGen.NextDouble() * 0xffffffffffffffff;
                    uint    titleID = this.uiTitleId;
                    byte [] addr = Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Address.GetAddressBytes();
                    uint ip = StorUtil.ByteArrayToUInt(addr);
                    HTTPAuthData authData = new HTTPAuthData((ushort) Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Port,
                        ip,requestId,0,titleID,(uint)XOService.Storage,0);

                    authData.dwTitleVersion = this.uiTitleVersion;
                    // other authData info: userPUID,xboxPUID,bCountryID is already 0 by default,
                    // so no need to specify here.
                    this.CustomHeader = HTTPAuthData.HTTP_HEADER_AUTH_DATA + ":" +
                        authData.GetBase64EncodedString() + "\r\n";

                    this.accessToken.writeAT.signature = null;
                    this.accessToken.writeAT.signatureLen = 0;
                    //Tsunami: game clips removeFile and GlobalTitleStorage write/remove
                    //will come from internal tools:33842
                    this.accessToken.baseAT.serviceId = (uint)XOService.Storage;
                    this.accessToken.baseAT.userPuid = 0;
                    this.accessToken.baseAT.xboxPuid = 0;
                    this.bUserCountryId = 0;
                    break;
                case "Team":
                    // find titleID and teamPUID from pathName
                    ulong    []teamPUIDList = new ulong[1];
                    startPos = pathName.IndexOf("u:");
                    ulong    userpuid = 0;
                    if(startPos != -1)
                    {
                        subStr = pathName.Substring(startPos);
                        int teamPUIDEndPos = subStr.IndexOf(@"/")-1;
                        int teamPUIDLen = teamPUIDEndPos - 2+1;
                        teamPUIDList[0] = (ulong)Int64.Parse(StorUtil.LettersAndDigitsFromString(
                            subStr.Substring(2,teamPUIDLen)),NumberStyles.AllowHexSpecifier);
                        int titleIDStartPos = subStr.IndexOf(@"/") + 1;
                        string tIDStr = subStr.Substring(titleIDStartPos);
                        int len = tIDStr.IndexOf(@"/");
                        uint tiID = (uint)Int32.Parse(tIDStr.Substring(0,len),NumberStyles.AllowHexSpecifier);
                        this.uiTitleId = this.Slot.titleId = tiID;
                        // get userpuid
                        int useridstartpos = tIDStr.IndexOf(@"/")+1;
                        string useridstr = tIDStr.Substring(useridstartpos);
                        int useridlen = useridstr.IndexOf(@"/");
                        userpuid = (ulong)Int64.Parse(StorUtil.LettersAndDigitsFromString(
                            useridstr.Substring(0,useridlen)),NumberStyles.AllowHexSpecifier);
                    }
                    // team tickets is requred
                    this.accessToken.baseAT.flags = 1;
                    this.accessToken.writeAT.signature = null;
                    this.accessToken.writeAT.signatureLen = 0;
                    // append team tickets at the end of request
                    byte []key    = new byte[16];
                    RandGen.NextBytes(key);
                    this.Slot.userPuid0 = this.accessToken.baseAT.userPuid = userpuid;
                    this.Slot.SetKey(key);
                    break;
                default:
                    break;
            }
        }
        /// <summary>
        /// connect to STDB to check columns that cannot be checked by ReadFileResponse
        /// </summary>
        /// <returns></returns>
        public bool Verify()
        {
            int         r_domainId = -1, r_keyType = -1;
            long        r_keyValue = -1;    //or ULONG????
            string      r_vcName = "", fileName = "";
            long        r_ExpirationDate = 0, r_CreateDate = 0;
            byte[]      r_ClientbinHash = new byte[Constants.sizeHash];    //blobdata hash; 20byte
            long        keyValue = 0;

            // 1. we need to use userPUID in the sql statement; thus we have the signed/unsigned headache
            // 2. we need to use the userPUID in pathName in the where clause
            // except for GlobalStorage, other types of storage uses userPUID as partition key
            int            startPos = this.accessToken.baseAT.pathName.IndexOf("u:");
            if(startPos != -1)
            {
                string        subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                StringBuilder    temp = new StringBuilder();
                for (int i = 0; i < subStr.IndexOf(@"/"); i++)
                    temp.Append(subStr[i]);
                keyValue = Int64.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier);
                startPos = subStr.IndexOf(@"/");
                fileName    = subStr.Substring(startPos);
            }

            // identify which storage domain for this request
            uint    domainID = 0, keyType = 0;
            string pathName = this.accessToken.baseAT.pathName;
            if(pathName.StartsWith(@"//stats"))
            {
                domainID = (uint)Constants.StorageDomain.Stats;
                keyType = (uint)Constants.IdType.UserId;
            }
			else if(pathName.StartsWith(@"//xestats"))
			{
				domainID = (uint)Constants.StorageDomain.xestats;
				keyType = (uint)Constants.IdType.UserId;
			}
			else if(pathName.StartsWith(@"//global"))
			{
				// CrossTitle storage is partitioned based on TitleID:
				// //global/t:ffed0001/ach/1/1
				startPos = this.accessToken.baseAT.pathName.IndexOf("t:");
				if(startPos != -1)
				{
                    string subStr = this.accessToken.baseAT.pathName.Substring(startPos + 2);
                    keyValue = Int64.Parse(subStr.Substring(0, subStr.IndexOf('/')), NumberStyles.AllowHexSpecifier);
                    fileName = subStr.Substring(subStr.IndexOf('/'));
					/*string        subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
					StringBuilder    temp = new StringBuilder();
					for (int i = 0; i < subStr.IndexOf(@"/"); i++)
						temp.Append(subStr[i]);
					keyValue = Int64.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier);
					startPos = subStr.IndexOf(@"/");
					fileName    = subStr.Substring(startPos);*/
				}
				domainID = (uint)Constants.StorageDomain.global;
				keyType = (uint)Constants.IdType.TitleId;
			}
			else if(pathName.StartsWith(@"//title"))
			{
				// GlobalTitle Storage request is partitioned based on titleID
                startPos = this.accessToken.baseAT.pathName.IndexOf("t:");
				if(startPos != -1)
				{
					string subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                    keyValue = Int64.Parse(subStr.Substring(0, subStr.IndexOf('/')), NumberStyles.AllowHexSpecifier);
                    fileName = subStr.Substring(subStr.LastIndexOf('/'));
                    /*  // ugh...
					StringBuilder    temp = new StringBuilder();
					for (int i = 0; i < subStr.IndexOf(@"/"); i++)
						temp.Append(subStr[i]);
					keyValue = Int64.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier);
					startPos = this.accessToken.baseAT.pathName.LastIndexOf("/");
					fileName    = this.accessToken.baseAT.pathName.Substring(startPos);
                     */
				}
				domainID = (uint)Constants.StorageDomain.Title;
				keyType = (uint)Constants.IdType.TitleId;
			}
			else if(pathName.StartsWith(@"//tuser"))
			{
				domainID = (uint)Constants.StorageDomain.tuser;
				keyType = (uint)Constants.IdType.UserId;
			}
			else if(pathName.StartsWith(@"//msg"))
			{
				domainID = (uint)Constants.StorageDomain.msg;
				keyType = (uint)Constants.IdType.UserId;
			}
			else if(pathName.StartsWith(@"//tteam"))
			{
				domainID = (uint)Constants.StorageDomain.tteam;
				keyType = (uint)Constants.IdType.UserId;
			}
			else
			{
				Global.RO.Warn("Nonexistent db"+pathName);
				return false;
			}

            bool        found = false;
			/*  // removed since we are using webstore 
            string	it;
			if(pathName.StartsWith(@"//msg"))
				it = Interface.msgdb;
			else
				it = Interface.storedb;
            */

            // Change to use WebStore instead of relying on the interface since storedb isn't used
            // Get the webstore app...
            Database.Npdb npdb = new ServerTestFramework.Database.Npdb();
            npdb.ConnectToServer();
            string query = "SELECT vc_webstore_app FROM t_storage_domains WHERE i_domain_id=" + domainID.ToString() + " AND vc_environment ='"+ Config.Environment + "'";
            Global.RO.Debug("Executing query against NPDB to get storage webstore app:" + query);
            object webstoreApp = npdb.ExecuteScalar(query);
            if (webstoreApp == null)
            {
                query = "SELECT vc_webstore_app FROM t_storage_domains WHERE i_domain_id=" + domainID.ToString() + " AND vc_environment ='ALL'";
                Global.RO.Debug("Executing query against NPDB to get storage webstore app:" + query);
                webstoreApp = npdb.ExecuteScalar(query);
            }
            Global.RO.Debug("Result Application: " + webstoreApp.ToString());
            npdb.Close();

            // set the new query...
            query = @"SELECT f.i_domain_id, f.i_key_type, f.bi_key_value,
                                f.vc_name, f.dt_expires, f.dt_created, f.bin_client_hash
                                FROM t_files f INNER JOIN t_blobs b ON f.uid_blob=b.uid_blob
                                WHERE f.bi_key_value=" + keyValue +
                                @" AND f.vc_name='" + fileName + @"'";

            // Query webstore for the rows and populate data
            using (WSClient ws = new WSClient(webstoreApp.ToString(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.SetHashVal(keyValue);
                ws.CommandSql = query;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        {
                            found = true;
                            r_domainId = r.GetInt32(0);
                            r_keyType = r.GetInt32(1);
                            r_keyValue = r.GetInt64(2);
                            r_vcName = r.GetString(3);
                            r_ExpirationDate = r.GetDateTime(4).ToFileTimeUtc();
                            r_CreateDate = r.GetDateTime(5).ToFileTimeUtc();
                            r.GetBytes(6, 0, r_ClientbinHash, 0, Constants.sizeHash);
                        }
                    }
                    r.Close();
                }
            }
           
            /*  // Removed for the WS lookup above
            foreach (IPEndPoint server in Global.XEnv.GetInterface(it))
            {
                found = false;
                // connect to the db
                string myConnStr = "Data Source=" +server.Address.ToString()+ @";Database=" + dbName +
                    @";Trusted_Connection=true";
                SqlConnection    mySqlConn;
                mySqlConn =  new SqlConnection(myConnStr);

                // get the row according to vc_name,domain_id, key_type and key_value
                string    myQuery = @"SELECT f.i_domain_id, f.i_key_type, f.bi_key_value,
                                f.vc_name, f.dt_expires, f.dt_created, f.bin_client_hash
                                FROM t_files f INNER JOIN t_blobs b ON f.uid_blob=b.uid_blob
                                WHERE f.bi_key_value=" + keyValue +
                    @" AND f.vc_name='" +fileName + @"'";

                SqlCommand        myCommand = new SqlCommand(myQuery, mySqlConn);
                myCommand.Connection.Open();
                SqlDataReader    myReader = myCommand.ExecuteReader();
                while (myReader.Read())
                {
                    found = true;
                    r_domainId = myReader.GetInt32(0);
                    r_keyType = myReader.GetInt32(1);
                    r_keyValue = myReader.GetInt64(2);
                    r_vcName = myReader.GetString(3);
                    r_ExpirationDate = myReader.GetDateTime(4).ToFileTimeUtc();
                    r_CreateDate = myReader.GetDateTime(5).ToFileTimeUtc();
                    myReader.GetBytes(6,0,r_ClientbinHash,0,Constants.sizeHash);
                }
                myReader.Close();
                myCommand.Connection.Close();
                if(found)
                    break;
            }
            */
            if(found)
            {
                // check if they are the values that passed in
                if(r_domainId != domainID || r_keyType != keyType)
                    return false;
                if(r_keyValue != keyValue)
                {
                    Global.RO.Warn("The bi_key_value in t_files is not set correctly!");
                    return false;
                }
                if(r_vcName != fileName)
                {
                    Global.RO.Warn("The vc_name in t_files is not set correctly!");
                    return false;
                }
                for(int i = 0; i < Constants.sizeHash; i++)
                    if(r_ClientbinHash[i] != this.blobHash[i])
                    {
                        Global.RO.Warn("The bin_client_Hash in t_files is not set correctly!");
                        return false;
                    }
                // time difference that within second is tolerable
                long    expDate = this.accessToken.writeAT.fileExpirationDate;
                // 0 is a special case
                // If the fileExpirationDate is 0 it will default to the value above
                // UNLESS there is an override in i_default_expiry_in_days in npdb.dbo.t_storage_domains for the current environment
                if (expDate == 0)
                {
                    npdb.ConnectToServer();
                    query = "SELECT i_default_expiry_in_days FROM t_storage_domains WHERE i_domain_id=" + domainID.ToString() + " AND vc_environment ='" + Config.Environment + "'";
                    Global.RO.Debug("Executing query against NPDB to get i_default_expiry_in_days:" + query);
                    object defaultExpirationInDays = npdb.ExecuteScalar(query);
                    if (defaultExpirationInDays == null)
                    {
                        query = "SELECT i_default_expiry_in_days FROM t_storage_domains WHERE i_domain_id=" + domainID.ToString() + " AND vc_environment ='ALL'";
                        Global.RO.Debug("Executing query against NPDB to get i_default_expiry_in_days:" + query);
                        defaultExpirationInDays = npdb.ExecuteScalar(query);
                    }
                    Global.RO.Debug("i_default_expiry_in_days: " + defaultExpirationInDays.ToString());
                    npdb.Close();

                    long defautlExpiry = 0;
                    if (long.TryParse(defaultExpirationInDays.ToString(), out defautlExpiry) == true)
                    {
                        expDate = System.DateTime.UtcNow.AddDays(defautlExpiry).ToFileTimeUtc();
                        //Global.RO.Debug("expDate: " + expDate.ToString());
                    }
                    else
                    {
                        if (defaultExpirationInDays.ToString().ToUpper() != "NULL")
                        {
                            Global.RO.Warn("Could not parse i_default_expiry_in_days as a long");
                        }
                        // if i_default_expiry_in_days = NULL then it defaults to Dec31,9999 in the p_file_put sproc
                        expDate = 2650466880000000000;    //Dec31,9999
                    }
                }

                Global.RO.Debug("expDate: " + System.DateTime.FromFileTimeUtc(expDate).ToString());
                Global.RO.Debug("r_ExpirationDate: " + System.DateTime.FromFileTimeUtc(r_ExpirationDate).ToString());
                if (((r_ExpirationDate > expDate) && ((r_ExpirationDate - expDate)/10000000>300))
                    ||((r_ExpirationDate < expDate) && ((expDate-r_ExpirationDate)/10000000>300)))
                {
                    Global.RO.Warn("The fileExpirationDate in t_files is not set correctly!");
                    return false;
                }
                // time difference is within 5 minute(300s) is tolerable
                long    createDate = DateTime.UtcNow.ToFileTimeUtc();
                if(((r_CreateDate > createDate) && ((r_CreateDate-createDate)/10000000>300))
                    ||((r_CreateDate < createDate) && ((createDate-r_CreateDate)/10000000>300)))
                {
                    Global.RO.Warn("The fileCreateDate in t_files is not set correctly!");
                    return false;
                }
                return true;
            }
            else
            {
                Global.RO.Warn("Couldn't find the file: keyvalue "+keyValue+"fileName "+fileName);
                return false;
            }
        }
        //    private bool getRowValues(XRLWriteFile req, out int refCount, out string uidBlob, out long readCount)
        private bool getRowValues(XRLWriteFile req, out int refCount, out string uidBlob)
        {
            refCount = 0;
            uidBlob = "";
            //readCount = 0;

            // extract the <path-part> from pathName
            uint domainID = 0;
            string fileName = "";
            long        keyValue    = 0;
            int startPos = req.accessToken.baseAT.pathName.IndexOf("u:");
            if(startPos != -1)
            {
                string        subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                StringBuilder    temp = new StringBuilder();
                for (int i = 0; i < subStr.IndexOf(@"/"); i++)
                    temp.Append(subStr[i]);
                keyValue = Int64.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier);
            }

            // identify which storage domain for this request
            string pathName = req.accessToken.baseAT.pathName.ToLower();
            if(pathName.StartsWith(@"//stats"))
            {
                domainID = (uint)Constants.StorageDomain.Stats;
                startPos = req.accessToken.baseAT.pathName.IndexOf("u:");
                string    subStr = "";
                if(startPos != -1)
                {
                    subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                    fileName = subStr.Substring(subStr.IndexOf(@"/"));
                }
            }
            else if(pathName.StartsWith(@"//xestats"))
            {
                domainID = (uint)Constants.StorageDomain.xestats;
                startPos = req.accessToken.baseAT.pathName.IndexOf("u:");
                string    subStr = "";
                if(startPos != -1)
                {
                    subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                    fileName = subStr.Substring(subStr.IndexOf(@"/"));
                }
            }
			else if(pathName.StartsWith(@"//global"))
			{
                domainID = (uint)Constants.StorageDomain.global;
                startPos = req.accessToken.baseAT.pathName.IndexOf("t:");
				string    subStr = "";
				if(startPos != -1)
				{
					subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
					StringBuilder    temp = new StringBuilder();
					for (int i = 0; i < subStr.IndexOf(@"/"); i++)
						temp.Append(subStr[i]);
					keyValue = Int64.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier);
					fileName = subStr.Substring(subStr.IndexOf(@"/"));
				}
			}
            else if(pathName.StartsWith(@"//title"))
            {
                domainID = (uint)Constants.StorageDomain.Title;
                startPos = req.accessToken.baseAT.pathName.IndexOf("t:");
                string    subStr = "";
                if(startPos != -1)
                {
                    subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                    StringBuilder    temp = new StringBuilder();
                    for (int i = 0; i < subStr.IndexOf(@"/"); i++)
                        temp.Append(subStr[i]);
                    keyValue = Int64.Parse(temp.ToString(),NumberStyles.AllowHexSpecifier);
                    fileName = subStr.Substring(subStr.IndexOf(@"/"));
                }
            }
            else if(pathName.StartsWith(@"//tuser"))
            {
                domainID = (uint)Constants.StorageDomain.tuser;
                startPos = req.accessToken.baseAT.pathName.IndexOf("u:");
                string    subStr = "";
                if(startPos != -1)
                {
                    subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                    fileName = subStr.Substring(subStr.IndexOf(@"/"));
                }
            }
            else if(pathName.StartsWith(@"//msg"))
            {
                domainID = (uint)Constants.StorageDomain.msg;
                startPos = req.accessToken.baseAT.pathName.IndexOf("u:");
                string    subStr = "";
                if(startPos != -1)
                {
                    subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                    fileName = subStr.Substring(subStr.IndexOf(@"/"));
                }
            }
            else if(pathName.StartsWith(@"//tteam"))
            {
                domainID = (uint)Constants.StorageDomain.tteam;
                startPos = req.accessToken.baseAT.pathName.IndexOf("u:");
                string    subStr = "";
                if(startPos != -1)
                {
                    subStr = this.accessToken.baseAT.pathName.Substring(startPos+2);
                    fileName = subStr.Substring(subStr.IndexOf(@"/"));
                }
            }
            else
            {
                Global.RO.Warn("Nonexistent db"+pathName);
                return false;
            }

            bool        found = false;

            // Change to use WebStore instead of relying on the interface since storedb isn't used
            // Get the webstore app...
            Database.Npdb npdb = new ServerTestFramework.Database.Npdb();
            npdb.ConnectToServer();
            string query = "SELECT vc_webstore_app FROM t_storage_domains WHERE i_domain_id=" + domainID.ToString() + " AND vc_environment ='"+ Config.Environment + "'";
            Global.RO.Debug("Executing query against NPDB to get storage webstore app:" + query);
            object webstoreApp = npdb.ExecuteScalar(query);
            if (webstoreApp == null)
            {
                query = "SELECT vc_webstore_app FROM t_storage_domains WHERE i_domain_id=" + domainID.ToString() + " AND vc_environment ='ALL'";
                Global.RO.Debug("Executing query against NPDB to get storage webstore app:" + query);
                webstoreApp = npdb.ExecuteScalar(query);
            }
            Global.RO.Debug("Result Application: " + webstoreApp.ToString());
            npdb.Close();

            // set the new query...
            query = @"SELECT cast (f.uid_blob as nvarchar(255)), b.i_ref_count
                            FROM t_files f INNER JOIN t_blobs b ON f.uid_blob=b.uid_blob
                            WHERE f.bi_key_value=" + keyValue +
                @" AND f.vc_name='" + fileName + @"'";

            // Query webstore for the rows and populate data
            using (WSClient ws = new WSClient(webstoreApp.ToString(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.SetHashVal(keyValue);
                ws.CommandSql = query;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        {
                            found = true;
                            uidBlob = r.GetString(0);
                            refCount = r.GetInt32(1);
                        }
                    }
                    r.Close();
                }
            }
           
            /*  // Removed for the WS lookup above
            foreach (IPEndPoint server in Global.XEnv.GetInterface(it))
			{
				found = false;
				// connect to the db
				string myConnStr = "Data Source=" +server.Address.ToString()+ @";Database="+dbName+
					@";Trusted_Connection=true";
				SqlConnection    mySqlConn =  new SqlConnection(myConnStr);

				// bug 30215: removed bi_read_count that causes timeout
				//                string    myQuery = @"SELECT cast (f.uid_blob as nvarchar(255)), b.i_ref_count, f.bi_read_count
				//                                FROM t_files f INNER JOIN t_blobs b ON f.uid_blob=b.uid_blob
				//                                WHERE f.bi_key_value=" + keyValue +
				//                @" AND f.vc_name='" +fileName + @"'";
				string    myQuery = @"SELECT cast (f.uid_blob as nvarchar(255)), b.i_ref_count
                            FROM t_files f INNER JOIN t_blobs b ON f.uid_blob=b.uid_blob
                            WHERE f.bi_key_value=" + keyValue +
					@" AND f.vc_name='" +fileName + @"'";


				SqlCommand        myCommand = new SqlCommand(myQuery, mySqlConn);
				myCommand.Connection.Open();
				SqlDataReader    myReader = myCommand.ExecuteReader();
				while (myReader.Read())
				{
					found = true;
					uidBlob = myReader.GetString(0);
					refCount = myReader.GetInt32(1);
					//    readCount = myReader.GetInt64(2);
				}
				myReader.Close();
				myCommand.Connection.Close();
				if(found)
					break;
			}
            */

            if(found)
				return true;
			else
			{
				Global.RO.Warn("No query results returned");
				return false;
			}
        }

        // for Other stats w/attachments testing
        public bool CheckRefCount(XRLWriteFile    req2, int expectedCount, bool fCheckUid)
        {
            bool        fRet = false;
            int            refCount1 = 0, refCount2 = 0;
            //            long        readCount = 0;
            string        uidBlob1, uidBlob2;

            // get the row for req1 and req2
            if(getRowValues(this, out refCount1, out uidBlob1) && getRowValues(req2, out refCount2, out uidBlob2))
            {
                if(fCheckUid)
                {
                    if(!uidBlob1.Equals(uidBlob2))
                    {
                        Global.RO.Warn("the two rows found donot have same uidBlob");
                        return fRet;
                    }
                }
                if((refCount1 == expectedCount) && (refCount2 == expectedCount))
                    fRet = true;
                else
                    Global.RO.Warn("ref_count in t_blobs is wrong:" + refCount1.ToString() +"and"+refCount2.ToString());
            }
            else
                Global.RO.Warn("No row found for req1 or req2");
            return fRet;
        }
        // bi_read_count in t_files
        //        public bool CheckReadCount(XRLWriteFile    req2, long expectedCount)
        //        {
        //            bool        fRet = false;
        //            int            refCount = 0;
        //            long        readCount = 0;
        //            string        uidBlob;
        //
        //            if(getRowValues(this, out refCount, out uidBlob, out readCount))
        //            {
        //                if(readCount == expectedCount)
        //                    fRet = true;
        //                else
        //                    Global.RO.Warn("bi_read_count in t_files is wrong:"+readCount.ToString());
        //            }
        //            return fRet;
        //        }

        /// <summary>
        /// If this is a dataCenter WriteFile request,then we need append HTTPAuthData header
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
                endPoint.Port = Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Port;
                return base.GenerateHttpHeader(endPoint, reqStream);
            }
        }
        /// <summary>
        /// send XRLWriteFile requests to the xstorage front door
        /// </summary>
        /// <param name="sServer"></param>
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
                {
                    uRet = true;
                }
            }
            return uRet;
        }
    }
}
