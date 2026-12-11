using System;
using System.Net;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using xonline.common.config;
using xonline.common.service;
using ServerTestFramework.Utilities;
namespace ServerTestFramework.LiveService.Storage
{
	/// <summary>
	/// This class is for emerate files
	/// </summary>
	public class XRLEnumFiles : XRLPayload
	{
		public MyEnumFilesToken  accessToken;
		public uint         uiTitleId;
		public uint         uiTitleVersion;
		public byte         bUserCountryId;
		public uint         uiRangeStart;
		public uint         uiRangeEnd;
		public long         lIfModifiedSinceDate;      

		protected override string GetServiceName()
		{
			return "/stfd/enumerateFiles.ashx";
		}

		/// <summary>
		/// XRLEnumFiles constructor that takes five parameters
		/// </summary>
		/// <param name="pathName">pathName of the files that will be enumerated</param>
		/// <param name="titleID">titleID of the files that will be enumerated; it should be the same as the one in the pathname</param>
		/// <param name="rangeStart">zero-based index of the starting file</param>
		/// <param name="rangeEnd">zero-based index of the ending file</param>
		/// <param name="lModifiedSince">return files that modified after this time</param>
		public XRLEnumFiles(string pathName,uint titleID,uint rangeStart, uint rangeEnd, long lModifiedSince)
		{
			uint randomTitleVersion = (uint)RandomEx.GlobalRandGen.Next();
            uint randomUserCountryId = (byte)RandomEx.GlobalRandGen.Next(2 ^ 8 - 1);

            ulong randomUserPUID = (RandomEx.GlobalRandGen.NextUlong() & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_UserPuidMask;
            ulong randomXBoxPUID = (RandomEx.GlobalRandGen.NextUlong() & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_XenonMachinePuidMask;

			ulong	randomPartitionKeyValue = (ulong)((new Random((int)randomUserCountryId).NextDouble()) * 0xffffffffffffffff);		

			this.accessToken	 = new MyEnumFilesToken();
			this.accessToken.baseAT.flags = 0; 
			this.accessToken.baseAT.operation = (ushort)Constants.Operation.FileEnumerate;
			this.accessToken.baseAT.pathName = pathName;
			this.accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
			this.accessToken.baseAT.userPuid = randomUserPUID;
			this.accessToken.baseAT.version = Constants.accessTokenVersion;
			this.accessToken.baseAT.xboxPuid = randomXBoxPUID;
			this.accessToken.enumFilesAT.tokenExpirationDate = (long)System.DateTime.UtcNow.AddYears(1).ToFileTimeUtc();
			this.accessToken.enumFilesAT.signatureLen = 0;
			this.accessToken.enumFilesAT.signature = null;
			this.accessToken.baseAT.pathName = pathName;
			this.accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
			if(pathName.StartsWith("//title"))
				this.accessToken.baseAT.serviceId = 0;
			else if (pathName.StartsWith("//tuser"))
				this.accessToken.baseAT.serviceId = 0;


			this.uiTitleId = titleID;
			this.uiTitleVersion = randomTitleVersion;
			this.bUserCountryId = (byte)randomUserCountryId;

			this.uiRangeStart = rangeStart;
			this.uiRangeEnd = rangeEnd;
			this.lIfModifiedSinceDate = lModifiedSince;

			this.ServiceId = XOService.Storage;	
		
			if(pathName.StartsWith("//global") == false)
			{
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
			
			// serviceAddr is the perssion type for crossTitle enum
			else	//bug 25899:Expose enumerate privileges on the global storage domain
			{
				uint    ip = 0;
				byte [] addr;
				HTTPAuthData    authData;
				ulong	requestId = 0;
				// this is a dataCenter request, needs to use HTTPAuthData header
				requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
				addr = Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Address.GetAddressBytes();
				for(int i = 0; i < addr.Length; i++)
					ip = (ip << 8) + addr[i];
				authData = new HTTPAuthData((ushort) Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Port,
					ip,requestId,0,this.uiTitleId,(uint)XOService.Storage,0);
				authData.dwTitleVersion = this.uiTitleVersion;
				this.CustomHeader = HTTPAuthData.HTTP_HEADER_AUTH_DATA + ":" +
					authData.GetBase64EncodedString() + "\r\n";
				this.accessToken.baseAT.userPuid = 0;
				this.accessToken.baseAT.xboxPuid = 0;
				this.bUserCountryId = 0;
			}

		}
		/// <summary>
		/// If this is a dataCenter EnumFile request,then we need append HTTPAuthData header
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
				endPoint.Port = (ushort) Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage_int).Port;
				return base.GenerateHttpHeader(endPoint, reqStream);
			}
		}
		/// <summary>
		/// send XRLEnumFiles http request to storage front door and get the response back
		/// </summary>
		/// <param name="sServer">Storage front door</param>
		/// <param name="Response">XRLEnumFiles response</param>
		/// <returns></returns>
		public bool Execute(IPEndPoint sServer, out XRLEnumFilesResponse Response)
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
					Response = new XRLEnumFilesResponse();
					MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
					Response.ReadStream(respBuff);
					uRet = true;
				}
			}
			return uRet;
		}
	}

	/// <summary>
	/// This class is for each file returned in the enumFile response
	/// </summary>
	public class XRLSingleEnumFileResult : WireData
	{
		public uint         uiTitleId;
		public uint         uiTitleVersion;
		public ulong        ulUserPuid;
		public byte         bUserCountryId;
		public ulong        ulXboxPuid;
		public uint         uiContentType;
		public uint         blobDataLen;
		public uint         uiBlobSizeUncompressed;
		public long         lCreationDate;
		public long         lModifiedDate;
		public ushort       attributesLen;
		public ushort		pathNameLen;
		public byte[]       attributes;
		public string		pathName;

		/// <summary>
		/// Compare each single enumFile response with the writeFile request;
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
			if(other.uiContentType != uiContentType)
			{
				Global.RO.Warn("ContentType in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
			if(other.blobDataLen != uiBlobSizeUncompressed)
			{
				Global.RO.Warn("UncompressedFileSize in the ReadFileResponse does not match the one in WriteFile Requests");
				return false;
			}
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
			return true;
		}
	}
	/// <summary>
	/// enumFiles response
	/// </summary>
	public class XRLEnumFilesResponse : XRLPayload
	{
		public uint			numFilesTotal;	// total number of files matching the request
		public uint			resultsLen;		// actual number of files returned in the response
		public XRLSingleEnumFileResult[]	results;
	}
}
