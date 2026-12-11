/*
 * Copyright (c) 2003 Microsoft Corporation
 * 
 * Storage 
 * 
 * StorageConstants.cs
 * 
 * Protocol stuff
 * 
 * */


namespace xonline.common.protocol 
{
    // Protocol Constants
    public class ProtocolConstants
    {
        public const int    sizeSignature           = 100;
        public const int    sizeHash                = 20;
        public const int    maxSizeAttributes       = 256;
        public const int    maxSizeName             = 255;
        public const int    maxSizeDomain           = 63;
        public const ushort accessTokenVersion      = 1;
        public const int    sizeAccessTokenBase     = 48 + sizeSignature;
        public const int    maxAccessTokenSize      = sizeAccessTokenBase + maxSizeName;
        public const int    syncDomainReservedSize  = 64;
        public const int    maxStorageOperations    = 100;
        
        // Temporary constants. Have to transform them into configurable 
        // settings at some point.
        public const int        maxFileSize     = 10*1024*1024;
        public const string     wstStoreApp     = "StoreDb";

        public const string     AvatarDomainName = "avatar";

    }



    // Storage Operations
    public enum Operation
    {
        Undefined               = 0,
        FileWrite               = 1,
        FileRead                = 2,
        FileRemove              = 3,
        FileEnumerate           = 4,
        FileEnumeratedRead      = 5,
        ReadTitleFiles          = 6
    }

    public enum Allowed: uint
    {
        None                    = 0,
        All                     = 1,
        Owner                   = 2,
        Team                    = 4,
        UserToken               = 8,
        ServiceToken            = 16,
        ServiceAddr             = 32
    }


    // Each of these enumerations is represented by a uint and each should
    // always have an Invalid member that is defined as 1 greater than the
    // the last legal value.  This allows validation to easily be done and
    // not require changes when new legal values are added.

    // Identity Types
    public enum IdType: uint
    {
        Undefined       = 0,
        UserId          = 1,
        GroupId         = 2,
        TournamentId    = 3,
        TitleId         = 4,
        Invalid         = 5
    }

    // Storage Content Types
    public enum ContentType: uint
    {
        ContentPackage          = 0,
        ContentBlob             = 1,
        Invalid                 = 2 
    }

    // Storage Compression Types
    public enum CompressionType: uint
    {
        Uncompressed            = 0,
        NoCompression           = 1,
        LZX                     = 2,
        Invalid                 = 3
    }

    // Storage Flag Types
    public enum FlagType: uint
    {
        TeamTicket              = 1
    }    
}
