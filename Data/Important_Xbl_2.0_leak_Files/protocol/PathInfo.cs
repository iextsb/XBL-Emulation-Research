using System;
using System.Text.RegularExpressions;

using xonline.common.service;
using xonline.common.mgmt;


// trace area for PathInfo code
[assembly: XomAreaDefinition(XomAreaName.pathTrace)]

namespace xonline.common.protocol 
{
    public class PathInfo
    {
        public string _ipAddress;
        public string _domainQualifiers;
        public StorageDomain _domain;
        public IdType _keyType;
        public ulong  _keyValue;
        public string _pathName;
        public string _unparsedPathName;
        public string _partitionInfo;
        
        // Parse
        // Parse pathname info into its distinct components
        public static PathInfo Parse(string name)
        {
            // don't bother with null or empty strings
            if ( name == null || name == "" )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_163,
                    "PathInfo.Parse: null or empty pathName");
            }
            
            Match pathMatch = _filePathRegex.Match(name);
            
            if ( pathMatch.Success )
            {
                string value;

                PathInfo pi = new PathInfo();

                pi._ipAddress = pathMatch.Groups["ipaddr"].Value.ToLower();
                Xom.Trace(XomAreaName.pathTrace, LogLevel.L_LOW, "PathInfo._ipAddress: " + pi._ipAddress);

                value = pathMatch.Groups["domain"].Value.ToLower();
                try
                {
                    pi._domain = StorageDomainList.GetDomain(value);
                }
                catch (Exception e)
                {
                    XRLException se = e as XRLException;
                    if ( se == null )
                    {
                        se = new XRLException(
                            HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_164,
                            "Parse: invalid domain; found: " + value,
                            e);
                    }
                    if ( se != e )
                    {
                        throw se;
                    }
                    else
                    {
                        throw;
                    }
                }
                Xom.Trace(XomAreaName.pathTrace, LogLevel.L_LOW, "PathInfo._domain: " + pi._domain._name);

                pi._domainQualifiers = pathMatch.Groups["qualifiers"].Value.ToLower();
                Xom.Trace(XomAreaName.pathTrace, LogLevel.L_LOW, "PathInfo._domainQualifiers: " + pi._domainQualifiers);

                value = pathMatch.Groups["keytype"].Value.ToLower();
                pi._keyType = GetKeyType(value);

                Xom.Trace(XomAreaName.pathTrace, LogLevel.L_LOW, String.Format("PathInfo._keyType: {0} ({1})", value, pi._keyType));
                
                if ( pi._keyType == IdType.Undefined )  
                {
                    throw new XRLException(
                        HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_165, 
                            "PathInfo.Parse: key type: " + value + 
                            " is not a valid identifier type.");
                }
                

                try
                {
                    pi._keyValue = Convert.ToUInt64(pathMatch.Groups["keyval"].Value.ToLower(), 16);
                    Xom.Trace(XomAreaName.pathTrace, LogLevel.L_LOW, "PathInfo._keyValue: " + pi._keyValue);
                }
                catch (Exception e)
                {
                    throw new XRLException(
                        HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_166, 
                            "PathInfo.Parse: key value: " + pathMatch.Groups["keyval"].Value.ToLower() + 
                            " is not a valid hex key value (caught exception: " + e + 
                            ").");
                }

                pi._pathName = pathMatch.Groups["path"].Value;
                Xom.Trace(XomAreaName.pathTrace, LogLevel.L_LOW, "PathInfo._pathName: " + pi._pathName);
                
                pi._unparsedPathName = name;

                // expose just the partition portion of the path component
                pi._partitionInfo =
                    "/" + pi._ipAddress +
                    "/" + pi._domain._name + pi._domainQualifiers +
                    "/" + pathMatch.Groups["keytype"].Value.ToLower() + ":" + pathMatch.Groups["keyval"].Value.ToLower();

                return pi;
            }
            else
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_167,
                    "PathInfo.Parse: malformed pathName: " + name);
            }
        }

        private static IdType GetKeyType(string value)
        {
            IdType id;
            switch ( value )
            {
                case "u":
                    id = IdType.UserId;
                    break;
                case "t":
                    id = IdType.TitleId;
                    break;
                default:
                    id = IdType.Undefined;
                    break;
            }

            return id;
        }

        public void Validate()
        {
            Validate(true);
        }
    
        public void Validate(bool checkPathRegex)
        {
            if ( ( _domain._name.Length + _domainQualifiers.Length ) > ProtocolConstants.maxSizeDomain )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_168,
                    "Validate: domain component too large: " + _domain._name + _domainQualifiers);
            }
            
            if ( _keyType >= IdType.Invalid )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_169,
                    "Validate: invalid key type: " + _keyType);
            }
            
            if ( _pathName == null || _pathName.Length == 0 )
            {
                throw new XRLException(
                    HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_170,
                    "Validate: invalid empty pathName: " + _pathName);
            }

            // the following checks are applied the to last portion of the path, since
            // the xbox client code will use that in a Win32 CreateFile call

            int lastSlash = _pathName.LastIndexOf('/');
            string fileNameLower = _pathName.Substring(lastSlash + 1).ToLower();

            // these characters are not allowed anywhere in a filename
            char [] invalidCharacters = { '<', '>', ':', '"', '\\', '|' };
            if ( fileNameLower.LastIndexOfAny(invalidCharacters) != -1)
                throw new XRLException(HResult.XONLINE_E_STORAGE_INVALID_STORAGE_PATH, XEvent.Id.COMMON_CODE_171,
                    "Validate: invalid character in pathName: " + _pathName);

            // these are device names and cannot be used as a filename
            string [] invalidFileNames = {
                "con", "prn", "aux", "clock$", "nul", "com1", "com2", "com3", "com4", "com5", "com6", 
                "com7", "com8", "com9", "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9"
            };
            for (int i = 0; i < invalidFileNames.Length; i++)
            {
                if ( string.CompareOrdinal(fileNameLower, invalidFileNames[i]) == 0)
                    throw new XRLException(HResult.XONLINE_E_STORAGE_INVALID_STORAGE_PATH, XEvent.Id.COMMON_CODE_172,
                        "Validate: invalid pathName, contains a reserved file name: " + _pathName);
            }
            
            if ( checkPathRegex && _domain.Policy.PathValidationRegex != null )
            {
                Match m = _domain.Policy.PathValidationRegex.Match( _pathName );
                if ( !m.Success )
                {
                    throw new XRLException(
                        HResult.XONLINE_E_STORAGE_INVALID_REQUEST, XEvent.Id.COMMON_CODE_173,
                        "Validate: invalid nonconforming pathName: " + _pathName);
                }
            }
        }
    
        public void Validate(IStorageRequest req, bool checkPathRegex)
        {
            Validate(checkPathRegex);
        }

        public void Validate(IStorageRequest req)
        {
            Validate(true);
        }

        public string IpAddress
        {
            get { return _ipAddress; }
        }
    
        public string DomainQualifiers
        {
            get { return _domainQualifiers; }
        }
    
        public StorageDomain Domain
        {
            get { return _domain; }
        }

        public IdType KeyType
        {
            get { return _keyType; }
        }
    
        public ulong KeyValue
        {
            get { return _keyValue; }
        }
    
        public string PathName
        {
            get { return _pathName; }
        }

        public string UnparsedPathName
        {
            get { return _unparsedPathName; }
        }

        public string PartitionInfo
        {
            get { return _partitionInfo; }
        }
    
        // regular expression to parse filepaths
        // [^\p{Cc}] means any character not in the Unicode Control category
        //    so embedded nul characters and other control characters are not
        //    allowed
        private const string filePathRegexSpec =
                @"^/(?<ipaddr>\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3})?" // optional IP address
            +   @"/(?<domain>\w+)"                                  // storage domain
            +   @"(?<qualifiers>(?:\.\w+)*)"                        // optional domain qualifiers
            +   @"/(?:"
            +        @"(?<keytype>[u]):(?<keyval>[0-9a-z]{1,16})|"  // key type and key value
            +        @"(?<keytype>[t]):(?<keyval>[0-9a-f]{1,8})"    // key type and key value
            +   @")"
            +   @"(?<path>/[^\p{Cc}]+)$";                           // pathname (with leading /)
            
        private static Regex _filePathRegex = new Regex(filePathRegexSpec, RegexOptions.IgnoreCase|RegexOptions.Compiled);
    }
}
