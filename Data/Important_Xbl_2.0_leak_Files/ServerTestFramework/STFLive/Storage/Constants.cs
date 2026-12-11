using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace ServerTestFramework.LiveService.Storage
{
	/// <summary>
	/// All constants that will be used by storage service
	/// part of it are copied from StorageConstants.cs
	/// </summary>
	public class Constants
	{	
		/* the following constants are copied from StorageConstants.cs */
		public const ushort    sizeSignature        = 100;
		public const int    sizeHash                = 20;
		public const int	maxSizeAttributes		= 256;
		public const int    maxSizeName             = 255;
		public const int	maxSizeDomain			= 63;
		public const ushort accessTokenVersion      = 1;
		public const int    sizeAccessTokenBase     = 48 + sizeSignature;
		public const int    maxAccessTokenSize      = sizeAccessTokenBase + maxSizeName;
		public const int	syncDomainReservedSize  = 64;
		public const int	maxStorageOperations	= 100;

		// SyncDomain debug flag bit settings
		// * DeleteList  = 0x01
		//   If the DeleteList bit is set, a list of files to be deleted is
		//   returned at the end of the response.
		//
		// * NoDelete    = 0x02
		//   If the NoDelete bit is set, the actual deletion of the files is 
		//   not performed.  A list of the files that would have been deleted 
		//   is still returned if the DeleteList bit is set.
		// 
		// * NoDelay     = 0x04
		//   If the NoDelay bit is set, attachments which aren't part of the
		//   canonical list are deleted immediately instead of waiting until
		//   they are at least 24 hours old.
		//
		// * NoSkewCheck = 0x08
		//   If the NoSkewCheck bit is set, the request timestamp isn't
		//   required to be within 5 minutes of the current server time.
		public const uint syncDomainDeleteList  = 0x01;
		public const uint syncDomainNoDelete    = 0x02;
		public const uint syncDomainNoDelay     = 0x04;
		public const uint syncDomainNoSkewCheck = 0x08;

		// Temporary constants. Have to transform them into configurable 
		// settings at some point.
		public const int        maxFileSize     = 11*1024*1024;
		public const string     wstStoreApp     = "StoreDb";

		// Identity Types
		public enum IdType
		{
			Undefined       = 0,
			UserId          = 1,
			GroupId         = 2,
			TournamentId    = 3,
			TitleId			= 4,
			Invalid			= 5
		}
    
		// Storage Operations
		public enum Operation
		{
			Undefined               = 0,
			FileWrite               = 1,
			FileRead                = 2,
			FileRemove              = 3,
			FileEnumerate			= 4,
            ReadAchievements = 5
		}

		/// <summary>
		///  Storage Domain Ids: this part got from npdb t_storage_domains table
		/// </summary>
		public enum StorageDomain
		{
			Stats                   = 0,
			Title					= 1,
			tuser					= 2,
			tteam					= 3,
			msg						= 4,
			xestats					= 5,
			global					= 6
		}

		// Storage Content Types
		public enum ContentType
		{
			Unknown                 = 0,
			ContentPackage          = 1,
			Invalid					= 2
		}

		// Storage Compression Types
		public enum CompressionType
		{
			Uncompressed            = 0,
			NoCompression           = 1,
			LZX                     = 2,
			Invalid					= 3
		}
	}
}