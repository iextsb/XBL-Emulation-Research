using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace ServerTestFramework.LiveService.Storage
{
	/// <summary>
	/// basic fields of accessToken that will be shared by all sorts of requests
	/// </summary>
	public class AccessToken : WireData
	{
		public ushort operation;
		public ushort version = accessTokenVersion;
		public uint   serviceId;
		public uint   flags;
	//since we do ManualSlotSetup, we won't use attributes:[XRLPayloadFld(IsUPuid = true)]
		public ulong  userPuid;
	//same as above:[XRLPayloadFld(IsMPuid = true)]
		public ulong  xboxPuid;
		public ushort pathNameLen;
		public string pathName;

		public const ushort baseTokenSize = 32;
		public const ushort accessTokenVersion = 1;

		public virtual bool Validate()
		{
			//TODO: put real logic here
			return true;
		}
	}

	/// <summary>
	/// additional fields for readFile request
	/// </summary>
	public class ReadFileToken : WireData
	{	
		public long tokenExpirationDate;

		public ushort signatureLen;
		public byte[] signature;
	}

	/// <summary>
	/// additional fields for writeFile request
	/// </summary>
	public class WriteFileToken : WireData
	{
		public long tokenExpirationDate;
		public long fileExpirationDate;
		public uint maxFileSize;

		public ushort signatureLen;
		public byte[] signature;
	}
    
	/// <summary>
	/// addtional fields for removeFile requests
	/// </summary>
	public class RemoveFileToken : WireData
	{
		public long tokenExpirationDate;		
	
		public ushort signatureLen;
		public byte[] signature;
	}
	/// <summary>
	/// additional fields for EnumFiles request
	/// </summary>
	public class EnumFilesToken : WireData
	{	
		public long tokenExpirationDate;

		public ushort signatureLen;
		public byte[] signature;
	}


	/// <summary>
	/// AccessToken that is used for WriteFile request
	/// the fields of this class should be in sync with accessToken.cs in
	/// \\depot\xonline\private\common\mc\storage\accessToken.cs
	/// </summary>
	public class MyWriteFileToken : WireData
	{
		public AccessToken		baseAT = new AccessToken();
		public WriteFileToken	writeAT = new WriteFileToken();
	}
	
	/// <summary>
	/// AccessToken that is used for ReadFile request
	/// the fields of this class should be in sync with accessToken.cs in
	/// \\depot\xonline\private\common\mc\storage\accessToken.cs
	/// </summary>
	public class MyReadFileToken : WireData
	{
		public AccessToken		baseAT = new AccessToken();
		public ReadFileToken	readAT = new ReadFileToken();
	}

	/// <summary>
	/// AccessToken that is used for RemoveFile request
	/// the fields of this class should be in sync with accessToken.cs in
	/// \\depot\xonline\private\common\mc\storage\accessToken.cs
	/// </summary
	public class MyRemoveFileToken : WireData
	{
		public AccessToken		baseAT = new AccessToken();
		public RemoveFileToken	removeAT = new RemoveFileToken();
	}

	/// <summary>
	/// AccessToken that is used for EnumFiles request
	/// the fields of this class should be in sync with accessToken.cs in
	/// \\depot\xonline\private\common\mc\storage\accessToken.cs
	/// </summary
	public class MyEnumFilesToken : WireData
	{
		public AccessToken		baseAT = new AccessToken();
		public EnumFilesToken	enumFilesAT = new EnumFilesToken();
	}
}

