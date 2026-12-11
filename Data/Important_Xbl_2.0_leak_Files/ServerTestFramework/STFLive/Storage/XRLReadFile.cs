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
	/// This class is for download a file from storage database
	/// </summary>
	public class XRLReadFile : XRLPayload
	{
		public MyReadFileToken  accessToken;
		public uint         uiTitleId;
		public uint         uiTitleVersion;
		public byte         bUserCountryId;
		public uint         uiRangeStart;
		public uint         uiRangeEnd;
		public long         lIfModifiedSinceDate;      

		protected override string GetServiceName()
		{
			return "/stfd/readfile.ashx";
		}

		private void setConstructor()
		{
			uint	randomTitleId = (uint)new Random().Next();
			uint	randomTitleVersion = (uint)new Random().Next();
			uint	randomUserCountryId = (byte)new Random().Next(2^8 - 1);
			ulong	randomUserPUID = ((ulong)((new Random().NextDouble()) * 0xffffffffffffffff) & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_UserPuidMask;
            ulong randomXBoxPUID = ((ulong)((new Random().NextDouble()) * 0xffffffffffffffff) & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_XenonMachinePuidMask;
			ulong	randomPartitionKeyValue = (ulong)((new Random((int)randomUserCountryId).NextDouble()) * 0xffffffffffffffff);
			
			ServiceId=XOService.Storage;

			string pathName = "//stats."+randomTitleId.ToString("x")
				+ "/u:" + randomPartitionKeyValue.ToString("x") + "/"
				+ randomTitleId.ToString("x")
				+ Guid.NewGuid().ToString();
			
			accessToken	 = new MyReadFileToken();
			accessToken.baseAT.flags = 0; 
			accessToken.baseAT.operation = (ushort)Constants.Operation.FileRead;
			accessToken.baseAT.pathName = pathName;
			accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
			accessToken.baseAT.serviceId = (uint)XOService.Stats;
			accessToken.baseAT.userPuid = randomUserPUID;
			accessToken.baseAT.version = Constants.accessTokenVersion;
			accessToken.baseAT.xboxPuid = randomXBoxPUID;
			accessToken.readAT.tokenExpirationDate = (long)System.DateTime.UtcNow.AddYears(1).ToFileTimeUtc();
			accessToken.readAT.signatureLen = 0;
			accessToken.readAT.signature = null;
			
			this.uiTitleId = randomTitleId;
			this.uiTitleVersion = randomTitleVersion;
			this.bUserCountryId = (byte)randomUserCountryId;

			// TODO: for stats w/attachments, the following three fields are all 0s
			this.uiRangeStart = 0;
			this.uiRangeEnd = 0;
			this.lIfModifiedSinceDate = 0;

			this.ServiceId = XOService.Storage;

			// set up SGAuth field
			this.ManualSlotSetup = true;
			this.Slot.machinePuid = accessToken.baseAT.xboxPuid;
			this.Slot.userPuid0 = accessToken.baseAT.userPuid;
			this.Slot.titleId = this.uiTitleId;
			this.Slot.titleVersion = this.uiTitleVersion;
			this.Slot.userFlag0 = (uint)this.bUserCountryId <<8;
			this.Slot.ClearServices();
			this.Slot.AddService(XOService.Storage);
		}
		/// <summary>
		/// default constructor for XRLReadFile
		/// normally will be used for negative test cases
		/// </summary>
		public XRLReadFile()
		{
			setConstructor();
		}
		/// <summary>
		/// XRLReadFile constructor that takes one parameter
		/// </summary>
		/// <param name="pathName">pathName of the file that will be downloaded</param>
		public XRLReadFile(string pathName)
		{
			setConstructor();
			this.accessToken.baseAT.pathName = pathName;
			this.accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
			if(pathName.IndexOf("tteam") != -1)
				// this is a team request; permission type is "Team";
				// need to do something (Wave 3)
			{
				// find titleID and teamPUID and userPUID from pathName
				ulong	[]teamPUIDList = new ulong[1];
				int startPos = pathName.IndexOf("u:");
				if(startPos != -1)
				{
					string subStr = pathName.Substring(startPos);
					int teamPUIDEndPos = subStr.IndexOf(@"/")-1;
					int teamPUIDLen = teamPUIDEndPos - 2+1;
                    teamPUIDList[0] = (ulong)Int64.Parse(StorUtil.LettersAndDigitsFromString(
                        subStr.Substring(2,teamPUIDLen)),NumberStyles.AllowHexSpecifier);
					int titleIDStartPos = subStr.IndexOf(@"/") + 1;
					string tIDStr = subStr.Substring(titleIDStartPos);
					int len = tIDStr.IndexOf(@"/");
					uint tiID = (uint)Int32.Parse(tIDStr.Substring(0,len),NumberStyles.AllowHexSpecifier);
					this.uiTitleId = this.Slot.titleId = tiID;
				}
				// team tickets is requred
				this.accessToken.baseAT.flags = 1;
				// append team tickets at the end of request
				byte []key	= new byte[16];
				new Random().NextBytes(key);
				ulong	userPUID = this.accessToken.baseAT.userPuid;
				this.Slot.SetKey(key);
			}
			// else this is a ReadFile requests that permission is "All", do nothing
		}

        /// <summary>
        /// Send XRLReadFile requests to the xstorage front door
        /// </summary>
        /// <returns></returns>
        public bool Execute(out XRLReadFileResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage), out Response);
        }

		/// <summary>
		/// send XRLReadFile http request to storage front door and get the response back
		/// </summary>
		/// <param name="sServer">Storage front door</param>
		/// <param name="Response">XRLReadFile response</param>
		/// <returns></returns>
		public bool Execute(IPEndPoint sServer, out XRLReadFileResponse Response)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(sServer,reqStream);
			
			Response = null;
			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					Response = new XRLReadFileResponse();
					MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
					Response.ReadStream(respBuff);
					uRet = true;
				}
			}
			return uRet;
		}
		/// <summary>
		/// During stress, I found out it spend lots of time in deserializing when reading response
		/// since stress doesn't care the response, we will just ignore it for stress tests.
		/// </summary>
		/// <param name="sServer"></param>
		/// <param name="Response"></param>
		/// <returns></returns>
		public bool Execute(bool stress, IPEndPoint sServer, out XRLReadFileResponse Response)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(sServer,reqStream);
			
			Response = null;
			if( bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					if(!stress)
					{
						Response = new XRLReadFileResponse();
						MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
						Response.ReadStream(respBuff);
						uRet = true;
					}
					else
					{
						uRet = true;
					}
				}
			}
			return uRet;
		}
	}
	/// <summary>
	/// This class is for XRLReadFileResponse
	/// </summary>
	public class XRLReadFileResponse : XRLPayload
	{
		public uint         uiTitleId;
		public uint         uiTitleVersion;
		public ulong        ulUserPuid;
		public byte         bUserCountryId;
		public ulong        ulXboxPuid;
		public byte         bCompressionType;
		public uint         uiContentType;
		[XRLPayloadFld(ArraySize=Constants.sizeSignature)]
		public byte[]       blobSignature;
		public uint         uiBlobSizeUncompressed;
		public long         lCreationDate;
		public ushort       attributesLen;
		public uint         blobDataLen;
		public byte[]       attributes;
		public byte[]		blobData;

		/// <summary>
		/// Compare the readFile response with the writeFile request;
		/// This method can be used to check if all columns are set up correctly
		/// in the database for upload file request
		/// </summary>
		/// <param name="other">requests that upload the file</param>
		/// <returns></returns>
		public bool Compare(XRLWriteFile	other)
		{
			if(other.uiTitleId != uiTitleId)
			{
				Global.RO.Warn("TitleID in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			if(other.uiTitleVersion != uiTitleVersion)
			{
				Global.RO.Warn("TitleVersion in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			if(other.accessToken.baseAT.userPuid != ulUserPuid)
			{
				Global.RO.Warn("OwerPUID in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			if(other.bUserCountryId != bUserCountryId)
			{
				Global.RO.Warn("OwerCountryID in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			if(other.accessToken.baseAT.xboxPuid != ulXboxPuid)
			{
				Global.RO.Warn("OwnerXBoxPUID in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
//			if(other.bCompressionType != bCompressionType)
//			{
//				Global.RO.Warn("CompressionType in the ReadFileResponse does not match the one in WriteFile Requests");
//				return false;
//			}
			// TODO: 27731
			if(other.uiContentType != uiContentType)
			{
				Global.RO.Warn("ContentType in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			for(int i = 0; i < Constants.sizeSignature; i++)
				if(other.blobSignature[i] != blobSignature[i])
				{
					Global.RO.Warn("blobSignature in the ReadFileResponse does not match the one in WriteFile Requests");
					return false;
				}
			if(other.blobDataLen != uiBlobSizeUncompressed)
			{
				Global.RO.Warn("UncompressedFileSize in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			//TODO:???? lCreationDate
			if(other.attributesLen != attributesLen)
			{
				Global.RO.Warn("AttributesLen in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			if(other.uiBlobSizeCompressed != blobDataLen)
			{
				Global.RO.Warn("CompressedFileSize in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			if(other.attributes != null)
			{
				if(attributes != null)
				{
					for(int i = 0; i < other.attributesLen; i++)
						if(other.attributes[i] != attributes[i])
						{
							Global.RO.Warn("Attributes in the ReadFileResponse does not match the one in WriteFile Requests");
							return false;
						}
				}
				else
				{
					Global.RO.Warn("No Attributes returned in the ReadFileResponse");
					return false;
				}
			}
			// TODO: for April release, since no compression is done we can compare the compressed
			// data returned in ReadFile response with the noncompressed data that passed in the writeFile request
			if(other.blobData != null)
			{
				if(blobData != null)
				{
					for(int i = 0; i < other.blobDataLen; i++)
						if(other.blobData[i] != blobData[i])
						{
							Global.RO.Warn("BlobData in the ReadFileResponse does not match the one in WriteFile Requests");
							return false;
						}
				}
				else 
				{
					Global.RO.Warn("No BlobData returned in the ReadFileResponse");
					return false;
				}
			}
			return true;
		}
	}
}
