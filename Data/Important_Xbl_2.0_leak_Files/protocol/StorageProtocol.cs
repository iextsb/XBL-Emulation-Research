/*
 * Copyright (c) 2003 Microsoft Corporation
 *
 * Storage
 *
 * Protocol.cs
 *
 * Protocol stuff
 *
 * */

using System;
using System.Collections.Specialized;
using System.IO;
using System.Text;

using xonline.common.service;

namespace xonline.common.protocol
{
    public interface IStorageRequest
    {
        uint  Flags {get;}
        uint  TitleId {get;}
        uint  TitleVersion {get;}
        byte  UserCountryId { get; }
        ulong UserPuid {get;}
        ulong XboxPuid {get;}
        AccessToken Token { get; }
        TeamTickets Tickets { get; }
    }


    public interface IStorageRequestLight
    {
        uint TitleId { get;}
        uint TitleVersion { get;}
    }


    // ReqHdrWriteFile
    // Header of the WriteFile request
    public class ReqHdrWriteFile : IStorageRequest
    {
        public uint         _titleId;
        public uint         _titleVersion;
        public byte         _userCountryId;
        public byte         _compressionType;
        public uint         _contentType;
        public byte[]       _blobHash;
        public byte[]       _blobSignature;
        public uint         _blobSizeUncompressed;
        public ushort       _attributesSize;
        public uint         _blobSize;

        public byte[]       _attributes;
        public WriteFileToken _accessToken;
        public TeamTickets  _teamTickets;

        public string GetXRL()
        {
            return "/stfd/writefile.ashx";
        }

        // ReadFrom
        // Parse message from stream
        public void ReadFrom(BinaryReader r)
        {
            _accessToken              = new WriteFileToken(r);
            _titleId                  = r.ReadUInt32();
            _titleVersion             = r.ReadUInt32();
            _userCountryId            = r.ReadByte();
            _compressionType          = r.ReadByte();
            _contentType              = r.ReadUInt32();
            _blobHash                 = r.ReadBytes(ProtocolConstants.sizeHash);
            _blobSignature            = r.ReadBytes(ProtocolConstants.sizeSignature);
            _blobSizeUncompressed     = r.ReadUInt32();
            _attributesSize           = r.ReadUInt16();
            _blobSize                 = r.ReadUInt32();


            _attributes = ( 0 == _attributesSize ) ? null : r.ReadBytes(_attributesSize);

            // read team tickets if flags indicate they are present
            if ( (_accessToken._flags & (uint)FlagType.TeamTicket) == (uint)FlagType.TeamTicket )
            {
                _teamTickets = new TeamTickets(r);
            }
        }

        // WriteTo
        // Write message to stream
        public void WriteTo(BinaryWriter w)
        {
            _attributesSize = (_attributes == null) ? (ushort) 0 : (ushort) _attributes.Length;

            _accessToken.WriteTo(w);

            w.Write(_titleId);
            w.Write(_titleVersion);
            w.Write(_userCountryId);
            w.Write(_compressionType);
            w.Write(_contentType);
            w.Write(_blobHash);
            w.Write(_blobSignature);
            w.Write(_blobSizeUncompressed);
            w.Write(_attributesSize);
            w.Write(_blobSize);

            if ( _attributes != null )
            {
                w.Write(_attributes);
            }

            if ( _teamTickets != null )
            {
                _teamTickets.WriteStream(w);
            }
        }

        public void Validate()
        {
            _accessToken.Validate();

            if ( _contentType >= (uint) ContentType.Invalid )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_174,
                    "Validate: invalid content type: " + _contentType);
            }

            if ( _compressionType >= (uint) CompressionType.Invalid )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_175,
                    "Validate: invalid compression type: " + _compressionType);
            }

            if ( _attributes != null && _attributes.Length > ProtocolConstants.maxSizeAttributes )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_176,
                    "Validate: attributes size too large: " + _attributes.Length);
            }
        }

        public uint Size()
        {
            return
                ( _accessToken == null ? 0 : (uint) _accessToken.Size() ) +
                ( _attributes == null ? 0 : (uint) _attributes.Length ) +
                144;
        }

        // ToString
        // Dump message contents
        public override string ToString()
        {
            return
                " _titleId:0x"+_titleId.ToString("X")+
                " _titleVersion:"+_titleVersion+
                " _userCountryId:"+_userCountryId+
                " _compressionType:"+_compressionType+
                " _contentType:"+_contentType+
                " _blobHash:"+(_blobHash!=null ? "(binary)" : "null")+
                " _blobSignature:"+(_blobSignature!=null ? "(binary)" : "null")+
                " _blobSizeUncompressed:"+_blobSizeUncompressed+
                " _attributesSize:"+_attributesSize+
                " _blobSize:"+_blobSize+
                " _attributes:"+(_attributes!=null ? "(binary)" : "null")+
                " _accessToken:"+(_accessToken!=null ? "(" + _accessToken.ToString()+ ")" : "null")+
                " _teamTickets:"+(_teamTickets!=null ? _teamTickets.ToString() : "null");
        }

        // Implement StorageRequest properties
        public uint Flags
        {
            get { return _accessToken._flags; }
        }
        public uint TitleId
        {
            get { return _titleId; }
        }
        public uint TitleVersion
        {
            get { return _titleVersion; }
        }
        public byte UserCountryId
        {
            get { return _userCountryId; }
        }
        public ulong UserPuid
        {
            get { return _accessToken._userPuid; }
        }
        public ulong XboxPuid
        {
            get { return _accessToken._xboxPuid; }
        }
        public AccessToken Token
        {
            get { return _accessToken; }
        }
        public TeamTickets Tickets
        {
            get { return _teamTickets; }
        }
    }

    // ReqReadFile
    // ReadFile request
    public class ReqReadFile : IStorageRequest
    {
        public uint         _titleId;
        public uint         _titleVersion;
        public byte         _userCountryId;
        public uint         _rangeStart;
        public uint         _rangeEnd;
        public long         _ifModifiedSinceDate;

        public ReadFileToken  _accessToken;
        public TeamTickets  _teamTickets;

        public string GetXRL()
        {
            return "/stfd/readfile.ashx";
        }

        public void ReadFrom(BinaryReader r)
        {
            _accessToken = new ReadFileToken(r);
            _titleId         = r.ReadUInt32();
            _titleVersion    = r.ReadUInt32();
            _userCountryId   = r.ReadByte();
            _rangeStart      = r.ReadUInt32();
            _rangeEnd        = r.ReadUInt32();
            _ifModifiedSinceDate = r.ReadInt64();

            // read team tickets if flags indicate they are present
            if ( (_accessToken._flags & (uint)FlagType.TeamTicket) == (uint)FlagType.TeamTicket )
            {
                _teamTickets = new TeamTickets(r);
            }
        }

        public void WriteTo(BinaryWriter w)
        {
            _accessToken.WriteTo(w);
            w.Write(_titleId);
            w.Write(_titleVersion);
            w.Write(_userCountryId);
            w.Write(_rangeStart);
            w.Write(_rangeEnd);
            w.Write(_ifModifiedSinceDate);

            if ( _teamTickets != null )
            {
                _teamTickets.WriteStream(w);
            }
        }

 
        public void Validate()
        {
            _accessToken.Validate();
        }

        // ToString
        // Dump message contents
        public override string ToString()
        {
            return
                _accessToken.ToString()+
                " _titleId:0x"+_titleId.ToString("X")+
                " _titleVersion:0x"+_titleVersion.ToString("X")+
                " _userCountryId:"+_userCountryId+
                " _rangeStart:"+_rangeStart+
                " _rangeEnd:"+_rangeEnd+
                " _ifModifiedSinceDate:"+_ifModifiedSinceDate+
                " _teamTickets:"+(_teamTickets!=null ? _teamTickets.ToString() : "null");
        }

        // Implement StorageRequest properties
        public uint Flags
        {
            get { return _accessToken._flags; }
        }
        public uint TitleId
        {
            get { return _titleId; }
        }
        public uint TitleVersion
        {
            get { return _titleVersion; }
        }
        public byte UserCountryId
        {
            get { return _userCountryId; }
        }
        public ulong UserPuid
        {
            get { return _accessToken._userPuid; }
        }
        public ulong XboxPuid
        {
            get { return _accessToken._xboxPuid; }
        }
        public AccessToken Token
        {
            get { return _accessToken; }
        }
        public TeamTickets Tickets
        {
            get { return _teamTickets; }
        }
    }

    // EnumeratedReadFilerequest fields
    public class EnumeratedReadFileParameters
    {
        public const string IfModifiedSince     = "_ifModifiedSinceDate";

        public const string TitleId             = "_titleId";

        public const string TitleVersion        = "_titleVersion";

        public const string PathName            = "_pathName";

        public const string PathNameSize        = "_pathNameSize";

        public const string SendXRLResponse     = "_sendXRLResponse";

    }


    // This class represents all of the data of a EnumeratedReadFile 
    public class EnumeratedReadFileInfo
    {
        public ushort _pathNameSize;
        public string _pathName;
        //public long _creationDate = new long();
        public long _modifiedDate = new long();


        public EnumeratedReadFileInfo()
        {
        }

        public EnumeratedReadFileInfo(string path, DateTime modifiedDate)
        {
            _pathName = path;
            _pathNameSize = (ushort) path.Length;
            _modifiedDate = modifiedDate.ToFileTimeUtc();
        }

        public void ReadFrom(byte[] values)
        {
            using (MemoryStream stream = new MemoryStream(values))
            {
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    _pathNameSize = reader.ReadUInt16();                    
                    if (_pathNameSize > 0)
                    {
                        //_pathName = Encoding.ASCII.GetString(reader.ReadBytes(_pathNameSize));
                        _pathName = reader.ReadString(); 
                    }
                    _modifiedDate = reader.ReadInt64();
                    //_creationDate = reader.ReadInt64();
                }
            }
        }

        public void WriteTo(byte[] values)
        {
            using (MemoryStream stream = new MemoryStream(values))
            {
                using (BinaryWriter w = new BinaryWriter(stream))
                {
                    w.Write(_pathNameSize);
                    if (_pathNameSize > 0)
                        w.Write(_pathName);
                    w.Write(_modifiedDate);
                    //w.Write(_creationDate);
                }
            }
        }

        public int Size()
        {
                        
            if (_pathNameSize == 0)
                return (int) (sizeof(ushort) + sizeof(long) );
            else
                return (int) (sizeof(ushort) + sizeof(long) + (_pathName.Length * sizeof(char)));
        }


        // ToString
        public override string ToString()
        {
            return (
                " _path :" + _pathName 
                //+ " _creationDate:" + _creationDate
                + " _modifiedDate:" + _modifiedDate );
        }

    }


    // ReqEnumeratedReadFile
    // EnumeratedReadFile request
    public class ReqEnumeratedReadFile : IStorageRequestLight
    {
        public long _ifModifiedSinceDate;
        public uint _titleId;
        public uint _titleVersion;
        public ushort _pathNameSize;
        public string _pathName;

        //public uint _rangeStart;
        //public uint _rangeEnd;
        //public ReadFileToken _accessToken;

        public string GetXRL()
        {
            return "/stfd/enumeratedreadfile.ashx";
        }

        public void ReadFrom(BinaryReader r)
        {
            _titleId = r.ReadUInt32();
            _titleVersion = r.ReadUInt32();
            _pathNameSize = r.ReadUInt16();
            if (_pathNameSize > 0)
            {
                _pathName = r.ReadString();
            }
            _ifModifiedSinceDate = r.ReadInt64();

            //_accessToken = new ReadFileToken(r);
            //_rangeStart = r.ReadUInt32();
            //_rangeEnd = r.ReadUInt32();           
                     
        }

        public void WriteTo(BinaryWriter w)
        {
            w.Write(_titleId);
            w.Write(_titleVersion);
            w.Write(_pathNameSize);
            w.Write(_pathName);
            w.Write(_ifModifiedSinceDate);
        }

        public ReqEnumeratedReadFile()
        {

        }

        public ReqEnumeratedReadFile(NameValueCollection parameters)
        {


            string[] values = new string[] { };
            string key = "";

            //PathName parameter
            key = EnumeratedReadFileParameters.PathName;
            values = parameters.GetValues(key);
            if ((values == null ) || (values.Length !=1 ))
            {
                throw new ApplicationException(" PathName parameter required ");
            }
            else if (values.Length == 1)
            {
                _pathName = parameters[key];
            }


            //PathNameSize
            _pathNameSize = Convert.ToUInt16(_pathName.Length);


            //IfModifiedSince parameter
            key = EnumeratedReadFileParameters.IfModifiedSince;
            values = parameters.GetValues(key);
            if ((values == null) ||  (values.Length == 0))
            {
                _ifModifiedSinceDate = 0;
            }
            else if (values.Length == 1)
            {
                _ifModifiedSinceDate = Convert.ToDateTime(parameters[key]).ToFileTime();
            }
            else
            {
                throw new ApplicationException(" Only one IfModifiedSinceDate parameter expected");
            }


            //TitleId parameter
            key = EnumeratedReadFileParameters.TitleId;
            values = parameters.GetValues(key);
            if ((values == null) || (values.Length == 0))
            {
                _titleId = 0;
            }
            else if (values.Length == 1)
            {
                _titleId = Convert.ToUInt32(parameters[key]);
            }

            else
            {
                throw new ApplicationException(" Only one TitleId parameter expected");
            }


            //TitleVersion parameter
            key = EnumeratedReadFileParameters.TitleVersion;
            values = parameters.GetValues(key);
            if ((values == null) || (values.Length == 0))
            {
                _titleVersion = 0;
            }
            else if (values.Length == 1)
            {
                _titleVersion = Convert.ToUInt32(parameters[key]);
            }
            else
            {
                throw new ApplicationException(" Only one TitleVersion parameter expected");
            }
        }


        public void Validate()
        {
            //_accessToken.Validate();
            if (_pathNameSize == 0 || _pathNameSize > ProtocolConstants.maxSizeName)
            {
                //XommTrace(atTrace, L_ERROR, "Validate: invalid pathNameSize: " + _pathNameSize);
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_148,
                    "Validate: invalid pathNameSize: " + _pathNameSize);
            }
            if (_pathNameSize != _pathName.Length)
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_149,
                    "Validate: pathNameSize mismatch.");
            }

        }

        // ToString
        // Dump message contents
        public override string ToString()
        {
            return
                " _titleId:0x" + _titleId.ToString("X") +
                " _titleVersion:0x" + _titleVersion.ToString("X") +
                " _pathNameSize:" + _pathNameSize +
                " _pathName:" + _pathName +
                " _ifModifiedSinceDate:" + _ifModifiedSinceDate
                ;
        }

        // Implement StorageRequest properties
        public uint TitleId
        {
            get { return _titleId; }
        }
        public uint TitleVersion
        {
            get { return _titleVersion; }
        }
    }

    // RepReadFile
    // ReadFile reply header
    public class RepHdrReadFile
    {
        public uint         _titleId           = 0;
        public uint         _titleVersion      = 0;
        public ulong        _userPuid          = 0;
        public byte         _userCountryId     = 0;
        public ulong        _xboxPuid          = 0;
        public byte         _compressionType   = 0;
        public uint         _contentType       = 0;
        public byte[]       _blobSignature     = new byte[ProtocolConstants.sizeSignature];
        public uint         _blobSizeUncompressed = 0;
        public long         _creationDate      = 0;
        public long         _modifiedDate      = 0;
        public ushort       _attributesSize    = 0;
        public uint         _blobSize          = 0;
        public byte[]       _attributes        = null;

        public void ReadFrom(BinaryReader r)
        {
            _titleId           = r.ReadUInt32();
            _titleVersion      = r.ReadUInt32();
            _userPuid          = r.ReadUInt64();
            _userCountryId     = r.ReadByte();
            _xboxPuid          = r.ReadUInt64();
            _compressionType   = r.ReadByte();
            _contentType       = r.ReadUInt32();
            _blobSignature     = r.ReadBytes(ProtocolConstants.sizeSignature);
            _blobSizeUncompressed  = r.ReadUInt32();
            _creationDate      = r.ReadInt64();
            _attributesSize    = r.ReadUInt16();
            _blobSize          = r.ReadUInt32();

            if ( _attributesSize > 0 )
            {
                _attributes = r.ReadBytes(_attributesSize);
            }
        }

        public void WriteTo(BinaryWriter w)
        {
            _attributesSize = (_attributes == null) ? (ushort) 0 : (ushort) _attributes.Length;

            w.Write(_titleId);
            w.Write(_titleVersion);
            w.Write(_userPuid);
            w.Write(_userCountryId);
            w.Write(_xboxPuid);
            w.Write(_compressionType);
            w.Write(_contentType);
            w.Write(_blobSignature);
            w.Write(_blobSizeUncompressed);
            w.Write(_creationDate);
            w.Write(_attributesSize);
            w.Write(_blobSize);

            if ( _attributes != null )
            {
                w.Write(_attributes);
            }
        }

        // ToString
        // Dump message contents
        public override string ToString()
        {
            return
                " _titleId:0x"+_titleId.ToString("X")+
                " _titleVersion:"+_titleVersion+
                " _userPuid:0x"+_userPuid.ToString("X")+
                " _userCountryId:"+_userCountryId+
                " _xboxPuid:0x"+_xboxPuid.ToString("X")+
                " _compressionType:"+_compressionType+
                " _contentType:"+_contentType+
                " _blobSignature:"+_blobSignature+
                " _blobSizeUncompressed:"+_blobSizeUncompressed+
                " _creationDate:"+_creationDate+
                " _modifiedDate:"+_modifiedDate+
                " _attributesSize:"+_attributesSize+
                " _blobSize:"+_blobSize+
                " _attributes:"+(_attributes!=null ? "(binary)" : "null");
        }
    }


    // RepEnumeratedReadFile
    // EnumeratedReadFile reply header
    public class RepHdrEnumeratedReadFile
    {
        public string _path;
        public long _creationDate;
        public long _modifiedDate;

        public void ReadFrom(BinaryReader r)
        {
            _creationDate = r.ReadInt64();
        }

        public void WriteTo(BinaryWriter w)
        {
            w.Write(_creationDate);
        }

        // ToString
        // Dump message contents
        public override string ToString()
        {
            return (
                " _path :" + _path+
                " _modifiedDate:" + _modifiedDate +
                " _creationDate:" + _creationDate );
        }
    }


    public class ReqRemoveFile : IStorageRequest
    {
        public uint _titleId;
        public uint _titleVersion;
        public RemoveFileToken _accessToken;
        public TeamTickets _teamTickets;

        public string GetXRL()
        {
            return "/stfd/removefile.ashx";
        }

        public void ReadFrom(BinaryReader r)
        {
            _accessToken     = new RemoveFileToken(r);
            _titleId         = r.ReadUInt32();
            _titleVersion    = r.ReadUInt32();

            // read team tickets if flags indicate they are present
            if ( (_accessToken._flags & (uint)FlagType.TeamTicket) == (uint)FlagType.TeamTicket )
            {
                _teamTickets = new TeamTickets(r);
            }
        }

        public void WriteTo(BinaryWriter w)
        {
            _accessToken.WriteTo(w);
            w.Write(_titleId);
            w.Write(_titleVersion);

            if ( _teamTickets != null )
            {
                _teamTickets.WriteStream(w);
            }
        }

        public void Validate()
        {
            _accessToken.Validate();
        }

        public override string ToString()
        {
            return
                _accessToken.ToString()+
                " _titleId:0x"+_titleId.ToString("X")+
                " _titleVersion:0x"+_titleVersion.ToString("X")+
                " _teamTickets:"+(_teamTickets!=null ? _teamTickets.ToString() : "null");
        }

        // Implement StorageRequest properties
        public uint Flags
        {
            get { return _accessToken._flags; }
        }
        public uint TitleId
        {
            get { return _titleId; }
        }
        public uint TitleVersion
        {
            get { return _titleVersion; }
        }
        public byte UserCountryId
        {
            get { return 0; }
        }
        public ulong UserPuid
        {
            get { return _accessToken._userPuid; }
        }
        public ulong XboxPuid
        {
            get { return _accessToken._xboxPuid; }
        }
        public AccessToken Token
        {
            get { return _accessToken; }
        }
        public TeamTickets Tickets
        {
            get { return _teamTickets; }
        }
    }

    public class ReadFileHashRequest : XRLObject2
    {
        [WireInfoAttribute(Min=1, Max=ProtocolConstants.maxSizeName)]
        public ushort pathNameLen;

        [WireInfoAttribute(SizeParam="pathNameLen")]
        public string pathName;

        public override string Xrl
        {
            get { return "/stfd/readfilehash.ashx"; }
        }

        public override string ToString()
        {
            return
                " pathNameLen:"+pathName.Length+
                " pathName:"+pathName;
        }
    }

    public class ReadFileHashResponse : XRLObject2
    {
        [WireInfoAttribute(ArraySize=(int)ProtocolConstants.sizeHash)]
        public byte[] hash;

        public override string ToString()
        {
            return
                " hash:"+(hash == null ? "" : ByteConvert.ToString(hash));
        }
    }

    public class GetQuotaRequest : XRLObject2
    {
        public uint  _domainId;
        public uint  _titleId;
        public uint  _keyType;
        public ulong _keyValue;

        public override string Xrl
        {
            get { return "/stfd/getquota.ashx"; }
        }

        public override int Size()
        {
            return 20;
        }
    }

    public class GetQuotaResponse : XRLObject2
    {
        public ulong _maxFileSize;
        public ulong _totalBytesMax;
        public ulong _totalBytesUsed;
        public uint  _totalFilesMax;
        public uint  _totalFilesUsed;

        public override int Size()
        {
            return 24;
        }
    }

    public class ReportBrokenLinkRequest : XRLObject2
    {
        public uint statusData;

        [WireInfoAttribute(Min=1, Max=XOn.MAX_STORAGE_PATHNAME_LENGTH*XOn.UTF8_MULT)]
        public ushort pathnameLen;

        [WireInfoAttribute(SizeParam="pathnameLen", Min=1, Max=XOn.MAX_STORAGE_PATHNAME_LENGTH)]
        public string pathname;

        public override string Xrl
        {
            get { return "/stfd/reportbrokenlink.ashx"; }
        }
    }

    public class ResolveNameRequest : XRLObject2
    {
        [WireInfoAttribute(Min=1, Max=XOn.MAX_STORAGE_PATHNAME_LENGTH*XOn.UTF8_MULT)]
        public ushort pathnameLen;

        [WireInfoAttribute(SizeParam="pathnameLen", Min=1, Max=XOn.MAX_STORAGE_PATHNAME_LENGTH)]
        public string pathname;

        public override string Xrl
        {
            get { return "/stfd/reportbrokenlink.ashx"; }
        }
    }

    public class ResolveNameResponse : XRLObject2
    {
        public uint primaryIP;
        public ushort primaryPort;
        public uint alternateIP;
        public ushort alternatePort;
        public DateTime expiration;
        public ushort ruleLen;

        [WireInfoAttribute(SizeParam="ruleLen")]
        public string rule;
    }

    // ReqEnumerateFiles
    // EnumerateFile request
    public class ReqEnumerateFiles : IStorageRequest
    {
        public uint         _titleId;
        public uint         _titleVersion;
        public byte         _userCountryId;
        public uint         _resultsStart;
        public uint         _resultsEnd;
        public long         _ifModifiedSinceDate;

        public ReadFileToken  _accessToken;
        public TeamTickets  _teamTickets;

        public string GetXRL()
        {
            return "/stfd/enumeratefiles.ashx";
        }

        public void ReadFrom(BinaryReader r)
        {
            _accessToken = new ReadFileToken(r);
            _titleId         = r.ReadUInt32();
            _titleVersion    = r.ReadUInt32();
            _userCountryId   = r.ReadByte();
            _resultsStart    = r.ReadUInt32();
            _resultsEnd      = r.ReadUInt32();
            _ifModifiedSinceDate = r.ReadInt64();

            // read team tickets if flags indicate they are present
            if ( (_accessToken._flags & (uint)FlagType.TeamTicket) == (uint)FlagType.TeamTicket )
            {
                _teamTickets = new TeamTickets(r);
            }
        }

        public void WriteTo(BinaryWriter w)
        {
            _accessToken.WriteTo(w);
            w.Write(_titleId);
            w.Write(_titleVersion);
            w.Write(_userCountryId);
            w.Write(_resultsStart);
            w.Write(_resultsEnd);
            w.Write(_ifModifiedSinceDate);

            if ( _teamTickets != null )
            {
                _teamTickets.WriteStream(w);
            }
        }

        public void Validate()
        {
            _accessToken.Validate();
        }

        // ToString
        // Dump message contents
        public override string ToString()
        {
            return
                _accessToken.ToString()+
                " _titleId:0x"+_titleId.ToString("X")+
                " _titleVersion:0x"+_titleVersion.ToString("X")+
                " _userCountryId:"+_userCountryId+
                " _resultsStart:"+_resultsStart+
                " _resultsEnd:"+_resultsEnd+
                " _ifModifiedSinceDate:"+_ifModifiedSinceDate+
                " _teamTickets:"+(_teamTickets!=null ? _teamTickets.ToString() : "null");
        }

        // Implement StorageRequest properties
        public uint Flags
        {
            get { return _accessToken._flags; }
        }
        public uint TitleId
        {
            get { return _titleId; }
        }
        public uint TitleVersion
        {
            get { return _titleVersion; }
        }
        public byte UserCountryId
        {
            get { return _userCountryId; }
        }
        public ulong UserPuid
        {
            get { return _accessToken._userPuid; }
        }
        public ulong XboxPuid
        {
            get { return _accessToken._xboxPuid; }
        }
        public AccessToken Token
        {
            get { return _accessToken; }
        }
        public TeamTickets Tickets
        {
            get { return _teamTickets; }
        }
    }

    // RepEnumerateFiles
    // ReadFile reply header
    public class RepEnumerateFiles
    {
        public uint         _titleId           = 0;
        public uint         _titleVersion      = 0;
        public ulong        _userPuid          = 0;
        public byte         _userCountryId     = 0;
        public ulong        _xboxPuid          = 0;
        public uint         _contentType       = 0;
        public uint         _blobSize          = 0;
        public uint         _blobSizeUncompressed = 0;
        public long         _creationDate      = 0;
        public long         _modifiedDate      = 0;
        public ushort       _pathNameSize      = 0;
        public ushort       _attributesSize    = 0;
        public string       _pathName          = null;
        public byte[]       _attributes        = null;

        public void ReadFrom(BinaryReader r)
        {
            _titleId           = r.ReadUInt32();
            _titleVersion      = r.ReadUInt32();
            _userPuid          = r.ReadUInt64();
            _userCountryId     = r.ReadByte();
            _xboxPuid          = r.ReadUInt64();
            _contentType       = r.ReadUInt32();
            _blobSize          = r.ReadUInt32();
            _blobSizeUncompressed  = r.ReadUInt32();
            _creationDate      = r.ReadInt64();
            _modifiedDate      = r.ReadInt64();
            _attributesSize    = r.ReadUInt16();
            _pathNameSize      = r.ReadUInt16();

            if ( _attributesSize > 0 )
            {
                _attributes = r.ReadBytes(_attributesSize);
            }
            if ( _pathNameSize > 0 )
            {
                _pathName = Encoding.UTF8.GetString(r.ReadBytes(_pathNameSize));
            }
        }

        public void WriteTo(BinaryWriter w)
        {
            _attributesSize = (_attributes == null) ? (ushort) 0 : (ushort) _attributes.Length;

            byte[] encName = null;
            if ( _pathName != null )
            {
                encName = Encoding.UTF8.GetBytes(_pathName);
                _pathNameSize = (ushort) encName.Length;
            }
            else
            {
                _pathNameSize = 0;
            }

            w.Write(_titleId);
            w.Write(_titleVersion);
            w.Write(_userPuid);
            w.Write(_userCountryId);
            w.Write(_xboxPuid);
            w.Write(_contentType);
            w.Write(_blobSize);
            w.Write(_blobSizeUncompressed);
            w.Write(_creationDate);
            w.Write(_modifiedDate);
            w.Write(_attributesSize);
            w.Write(_pathNameSize);

            if ( _attributes != null )
            {
                w.Write(_attributes);
            }
            if ( _pathName != null && _pathNameSize > 0 )
            {
                w.Write(encName);
            }
        }

        // ToString
        // Dump message contents
        public override string ToString()
        {
            return
                " _titleId:0x"+_titleId.ToString("X")+
                " _titleVersion:"+_titleVersion+
                " _userPuid:0x"+_userPuid.ToString("X")+
                " _userCountryId:"+_userCountryId+
                " _xboxPuid:0x"+_xboxPuid.ToString("X")+
                " _contentType:"+_contentType+
                " _blobSize:"+_blobSize+
                " _blobSizeUncompressed:"+_blobSizeUncompressed+
                " _creationDate:"+_creationDate+
                " _modifiedDate:"+_modifiedDate+
                " _attributesSize:"+_attributesSize+
                " _attributes:"+(_attributes!=null ? "(binary)" : "null")+
                " _pathNameSize:"+_pathNameSize+
                " _pathName:"+_pathName;
        }
    }

    public class Translator
    {
        public static ReqReadFile TranslateRequest(ReqEnumeratedReadFile reqEnum)
        {
            ReqReadFile reqReadFile = new ReqReadFile();

            reqReadFile._accessToken = null;
            reqReadFile._ifModifiedSinceDate = reqEnum._ifModifiedSinceDate;
            reqReadFile._titleId = reqEnum._titleId;
            reqReadFile._titleVersion= reqEnum._titleVersion;

            reqReadFile._rangeEnd = reqReadFile._rangeStart = 0;

            return reqReadFile;
        }

        

        
    }
}

