using System;
using System.IO;
using System.Net;
using System.Net.Sockets;

using xonline.common.config;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.XCacheProxy)]

namespace xonline.common.service
{
	
    internal class XCacheConnection
    {
        protected Socket _sock = null;
        
        const int XCACHE_BUFFER_SIZE = 10000; //equals to xcache buffer size, any request/response should fit into that buffer

        protected DateTime _dtConnect;
        protected DateTime _dtExpire;

        [ThreadStatic]
        static protected Random _rand = null;
        
        public bool IsValidConnection()
        {
            return (_sock != null && _sock.Connected);
        }

        public bool IsExpired()
        {
            // re-query the config setting in case it has changed since we calculated the expire time.  use the maximum possible time in this case.
            DateTime dtExpire = _dtConnect.AddSeconds(1.5 * Config.GetDoubleSetting(Setting.xcache_connectionTimeoutSeconds));
            return ((_dtExpire.CompareTo(DateTime.Now) < 0) || (dtExpire.CompareTo(DateTime.Now) < 0));
        }

        public void Send ()
        {
            // do nothing
        }
        
        public bool Write (byte[] msg)
        {
            if ( IsValidConnection() )
            {
                _sock.Send(msg);
                return true;
            }
            
            Close();    

            throw new ApplicationException("XCacheConnection.Write(): connection not valid.");
        }
         
        public int ReceiveTimeoutMilliseconds
        {
            get
            {
                const int DefaultXCacheConnectionReceiveTimeoutMilliseconds = 10000; // 10 seconds
                int timeoutMs = 0;

                try
                {
                    timeoutMs = Config.GetIntSetting(Setting.xcache_connection_receive_timeout_milliseconds);
                }
                catch(Exception e) // log exception, use the default timeout instead
                {
                    Xom.NtEvent(XEvent.Id.XCACHECONNECTION_NO_RECEIVETIMEOUT_SETTING, e, "Cannot obtain xcache_connection_receive_timeout_milliseconds config setting, reverting to {0} ms default value instead.", DefaultXCacheConnectionReceiveTimeoutMilliseconds);
                    timeoutMs = DefaultXCacheConnectionReceiveTimeoutMilliseconds;
                }
                
                return timeoutMs;
            }
        }

        public int SendTimeoutMilliseconds
        {
            get
            {
                const int DefaultXCacheConnectionSendTimeoutMilliseconds = 10000; // 10 seconds
                int timeoutMs = 0;

                try
                {
                    timeoutMs = Config.GetIntSetting(Setting.xcache_connection_send_timeout_milliseconds);
                }
                catch(Exception e) // log exception, use the default timeout instead
                {
                    Xom.NtEvent(XEvent.Id.XCACHECONNECTION_NO_SENDTIMEOUT_SETTING, e, "Cannot obtain xcache_connection_send_timeout_milliseconds config setting, reverting to {0} ms default value instead.", DefaultXCacheConnectionSendTimeoutMilliseconds);
                    timeoutMs = DefaultXCacheConnectionSendTimeoutMilliseconds;
                }
                
                return timeoutMs;
            }
        }

        public void Init()
        {
            if (IsValidConnection())
            {
                return;
            }
            try
            {
                if (_rand == null)
                {
                    _rand = new Random();
                }
                
                _sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                IVirtualInterfaceInfo ivii = Config.GetVirtualInterface(VirtualInterface.xcache);
               
                _sock.Connect(ivii.IPAddressString, ivii.PortEnd);

                _sock.ReceiveTimeout = ReceiveTimeoutMilliseconds;
                _sock.SendTimeout = SendTimeoutMilliseconds;

                _dtConnect = DateTime.Now;

                // set the expiry time to be a random value in a window centered around the config setting time.  this prevents all connections from
                // timing out at the same time.
                _dtExpire = _dtConnect.AddSeconds((0.5 + _rand.NextDouble()) * Config.GetDoubleSetting(Setting.xcache_connectionTimeoutSeconds));
            }
            catch (Exception e)
            {
                Close();
                Xom.NtEvent(XEvent.Id.XCACHE_CLIENT_BROKEN_PIPE_2, e, "Cannot establish connection with Xcache server.");
            }
        }

        public byte[] Read()
        {
            if( IsValidConnection() )
            {
                // 4 bytes for size
                // NOTE: this only works because the first 4 bytes of XCacheResponseMsg is the total size of the message.
                byte[] headerBuf = new byte[4];

                int cTotalBytes = 0;
                while (cTotalBytes < 4)
                {
                    int cBytes = _sock.Receive(headerBuf, cTotalBytes, 4 - cTotalBytes, SocketFlags.None);
                    if (cBytes == 0)
                    {
                        throw new ApplicationException( "XCacheConnection.Read(): Received 0 bytes");
                    }
                    else
                    {
                        cTotalBytes += cBytes;
                    }
                }

                int dataSize = headerBuf[0]+ (headerBuf[1]<<8) + (headerBuf[2]<<16) + (headerBuf[3]<<24);
                
                // make a new buffer for header + data
                byte[] buf = new byte[dataSize];

                // copy the header
                for (int iHeader = 0; iHeader < 4; iHeader++)
                {
                    buf[iHeader] = headerBuf[iHeader];
                }
                
                while (cTotalBytes < dataSize)
                {
                    int cBytes = _sock.Receive(buf, cTotalBytes, dataSize - cTotalBytes, SocketFlags.None);
                    if (cBytes == 0)
                    {
                        throw new ApplicationException( "XCacheConnection.Read(): Received 0 bytes");
                    }
                    else
                    {
                        cTotalBytes += cBytes;
                    }
                }

                return buf;
            }

            Close();

            throw new ApplicationException("XCacheConnection.Read(): connection not valid.");
        }
       
        
        public void Close()
        {
            if (_sock != null)
            {
                try
                {
                    _sock.Shutdown(SocketShutdown.Both);
                    _sock.Close();
                }
                catch (SocketException)
                {
                    // eat any exception here.  we're closing anyway.
                }
                
                _sock = null;
            }
        }
    };

    internal class XCacheConnectionsPool
    {
 
        public static XCacheConnectionsPool Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (typeof(XCacheConnectionsPool))
                    {
                        if (instance == null)
                            instance = new XCacheConnectionsPool();
                    }                            
                }
                return instance;
            }
        }

        
        public void Shutdown()
        {
            // we should have _maxInst connections to close.
            for (int i =0 ; i< _maxInst; i++)
            {
                XCacheConnection xcc = null;
                do
                {
                    xcc = (XCacheConnection)_pool.Obtain();
                    if (xcc == null)
                    {
                        // wait for the connection to find its way back to the pool.
                        System.Threading.Thread.Sleep(100);
                    }
                }
                while (xcc == null);
                
                xcc.Close();
                xcc = null;
            }

            _pool = null;
        }
        
        public void ReleaseConnection(XCacheConnection xcc)
        {
            if (xcc.IsExpired())
            {
                xcc.Close();
            }
            _pool.Insert(xcc);
        }

        public XCacheConnection GetConnection()
        {
            XCacheConnection xcc = (XCacheConnection)_pool.Obtain();
            if (xcc != null)
            {
                if (xcc.IsExpired())
                {
                    xcc.Close();
                }
                xcc.Init();
            }
            
            return xcc;
        }

        private XCacheConnectionsPool()
        {
            Init();
        }
        private void Init()
        {
            _maxInst = Config.GetIntSetting(Setting.xcache_maxPipeConnections);            
            _pool = new FastPool(_maxInst * 2, false);

            for (int i =0 ; i< _maxInst; i++)
            {
                _pool.Insert(new XCacheConnection());
            }
        }        
        
        private static volatile XCacheConnectionsPool instance = null;
        private FastPool _pool = null;
        private int _maxInst;

    };
    
    public enum CacheType { StatChunk, FriendsPresence, UserSettings }

    public struct PUIDAndOwner
    {
        public PUIDAndOwner(ulong PUID, bool owner)
        {
            if (owner)
            {
                // Encode the fact that this is the owner in the high PUID bit
                _PUID = PUID | 0x8000000000000000;
            }
            else
            {
                _PUID = PUID;
            }
        }
        
        public bool Owner
        {
            get { return (_PUID & 0x8000000000000000) != 0; }
            set
            {
                if (value)
                {
                    _PUID = _PUID | 0x8000000000000000;
                }
                else
                {
                    _PUID = _PUID & 0x7fffffffffffffff;
                }
            }
        }
    
        public ulong PUID
        {
            get { return _PUID & 0x7fffffffffffffff; }
        }
    
        public ulong _PUID;
    }

    public static class XCache
    {    
        
        public const int _gamerTagLen = (int)XOn.XONLINE_GAMERTAG_SIZE;
        public const int _maxRecordsPerRequest = 1000;
        public const int _credentialTypePassport = 1;

        public static readonly string InvalidGamertag = "??????";

        private static XCacheResponseMsg SendXCacheRequest (XCacheRequestMsg request)
        {
            XCacheResponseMsg response;
            byte [] res = null;

            XCacheConnection pp = XCacheConnectionsPool.Instance.GetConnection();
            if ( null == pp )
            {
                throw new Exception( "XCacheProxy: Cannot perform an XCache lookup. No connections currently available. ");
            }

            try
            {
                bool fRetry = true;
                while (true)
                {    
                    try
                    {
                        MemoryStream ms = new MemoryStream();
                        request.WriteStream(ms);
                        
                        pp.Write(ms.ToArray());
                        pp.Send();
                        res = pp.Read();
                        ms.Flush();
                        ms.Position = 0;

                        response = new XCacheResponseMsg();
                        response.ReadBytes(res);

                        return response;
                    }
                    catch (Exception e)
                    {
                        pp.Close();

                        if (fRetry)
                        {
                            fRetry = false;
                            pp.Init();
                            continue;
                        }

                        Xom.NtEvent(XEvent.Id.XCACHE_SERVER_BUSY, e, "Exception occured");
                        throw;
                    }
                }
            }
            finally
            {
                XCacheConnectionsPool.Instance.ReleaseConnection(pp);
            }
        }

        public static bool IsInvalidGamertag(string gamertag)
        {
            return String.IsNullOrEmpty(gamertag) || InvalidGamertag.Equals(gamertag);
        }

        public static XCacheUserResponseData LookupUserByXUID(ulong xuid)
        {
            return LookupUsersByXUID(new ulong []{xuid})[0];
        }

        public static XCacheUserResponseData LookupUserByPassport(ulong passport)
        {
            return LookupUsersByPassport(new ulong []{passport})[0];
        }

        public static XCacheUserResponseData LookupUserByGamertag(string gamertag)
        {
            return LookupUsersByGamertag(new string []{gamertag})[0];
        }

        public static XCacheUserResponseData[] LookupUsersByXUID(ulong[] xuids)
        {
            XCacheRequestMsg request = new XCacheRequestMsg();
            XCacheXUIDLookupRequest lookup = new XCacheXUIDLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgqwXUIDs = xuids;

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheUserLookupResponse userResponse = (XCacheUserLookupResponse)response.rgResponses[0];

            foreach(XCacheUserResponseData xcurd in userResponse.rgUsers)
            {
                if(xcurd.szGamertag == null || xcurd.szGamertag.Length == 0)
                    xcurd.szGamertag = InvalidGamertag;
            }

            return userResponse.rgUsers;
        }

        public static XCacheUserResponseData[] LookupUsersByPassport(ulong[] passports)
        {
            XCacheRequestMsg request = new XCacheRequestMsg();
            XCachePassportLookupRequest lookup = new XCachePassportLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgqwPassportPUIDs = passports;

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheUserLookupResponse userResponse = (XCacheUserLookupResponse)response.rgResponses[0];

            foreach(XCacheUserResponseData xcurd in userResponse.rgUsers)
            {
                if(xcurd.szGamertag == null || xcurd.szGamertag.Length == 0)
                    xcurd.szGamertag = InvalidGamertag;
            }

            return userResponse.rgUsers;
        }

        public static XCacheUserResponseData[] LookupUsersByGamertag(string[] gamertags)
        {
            for (int i = 0; i < gamertags.Length; i++ )
            {                
                if ( gamertags[i].Length >= _gamerTagLen)
                {
                    throw new ArgumentException("GamerTag passed " + gamertags[i] + " ( index = " + i +") is too long");
                }
            }

            XCacheRequestMsg request = new XCacheRequestMsg();
            XCacheGamertagLookupRequest lookup = new XCacheGamertagLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgszGamertags = gamertags;

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheUserLookupResponse userResponse = (XCacheUserLookupResponse)response.rgResponses[0];

            foreach(XCacheUserResponseData xcurd in userResponse.rgUsers)
            {
                if(xcurd.szGamertag == null || xcurd.szGamertag.Length == 0)
                    xcurd.szGamertag = InvalidGamertag;
            }

            return userResponse.rgUsers;
        }

        public static ulong LookupPUID(string gamerTag)
        {
            if ( gamerTag == null || gamerTag.Length == 0 )
            {
                return 0;
            }
            
            string[] gamerTags = new string[1];
            gamerTags[0] = String.Copy( gamerTag );
            return (LookupPUIDs(gamerTags))[0];
        }
            
        public static ulong LookupPUID(ulong passportPuid)
        {
            if ( passportPuid == 0 )
            {
                return 0;
            }
            
            ulong[] passportPuids = new ulong[1];
            passportPuids[0] = passportPuid;
            return (LookupPUIDs(passportPuids))[0];
        }
            
        public static string LookupGamerTag(ulong puid)
        {
            if ( puid == 0 )
            {
                return InvalidGamertag;
            }

            ulong [] puids = new ulong[1];
            puids[0] = puid;
            return (LookupGamerTags( puids ))[0];
        }

        public static ulong ConvertWebIDToPassportPUID(byte[] webID)
        {
            return ((ulong)webID[0] |
                ((ulong)webID[1] << 8) |
                ((ulong)webID[2] << 16) |
                ((ulong)webID[3] << 24) |
                ((ulong)webID[4] << 32) |
                ((ulong)webID[5] << 40) |
                ((ulong)webID[6] << 48) |
                ((ulong)webID[7] << 56));
        }

        public static PUIDAndOwner[] LookupWebID(byte[] webID, uint credType, out uint[] rgdwUserFlags)
        {
            PUIDAndOwner[] puids = LookupWebID(webID, credType);
            
            rgdwUserFlags = new uint[puids.Length];
            for (int iPuid = 0; iPuid < puids.Length; iPuid++)
            {
                rgdwUserFlags[iPuid] = 0;
                XUIDAndTrust.SetUserFlagCountry(ref rgdwUserFlags[iPuid], XOn.XONLINE_COUNTRY_UNITED_STATES);
                XUIDAndTrust.SetUserFlagLanguage(ref rgdwUserFlags[iPuid], XOn.XC_LANGUAGE_ENGLISH);
                XUIDAndTrust.SetUserFlagTier(ref rgdwUserFlags[iPuid], XOn.XONLINE_TIER_GOLD);
            }

            return puids;
        }
        
        public static PUIDAndOwner[] LookupWebID(byte[] webID, uint credType)
        {
            XCacheRequestMsg request = new XCacheRequestMsg();
            XCachePassportLookupRequest lookup = new XCachePassportLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgqwPassportPUIDs = new ulong[] {ConvertWebIDToPassportPUID(webID)};

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheUserLookupResponse userResponse = (XCacheUserLookupResponse)response.rgResponses[0];

            if (userResponse.rgUsers[0].qwUserID != 0)
            {
                PUIDAndOwner[] puids = new PUIDAndOwner[1];
                puids[0]._PUID = userResponse.rgUsers[0].qwUserID;
                puids[0].Owner = true;
                                
                Xom.Trace(XomAreaName.XCacheProxy, LogLevel.L_LOW, "LookupWebID for WebId = " + ByteConvert.ToReverseString(webID) + " Result = " + puids[0]._PUID);
                return puids;
            }
            
            return new PUIDAndOwner[0];
      }

        public static PUIDAndOwner LookupWebID(byte[] webID, string GamerTag, uint credType)
        {
            PUIDAndOwner puid = new PUIDAndOwner(0, false);
            if (GamerTag.Length >= _gamerTagLen)
            {
                throw new ArgumentException("GamerTag passed " + GamerTag + " is too long");
            }

            XCacheRequestMsg request = new XCacheRequestMsg();
            XCacheGamertagLookupRequest gamertagLookup = new XCacheGamertagLookupRequest();
            XCachePassportLookupRequest passportLookup = new XCachePassportLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{gamertagLookup, passportLookup};
            gamertagLookup.rgszGamertags = new string[]{GamerTag};
            passportLookup.rgqwPassportPUIDs = new ulong[]{ConvertWebIDToPassportPUID(webID)};

            XCacheResponseMsg response = SendXCacheRequest(request);

            // responses come back in the order they were sent.  see XCacheRequestMsg.WriteStream() .
            XCacheUserLookupResponse gamertagResponse = (XCacheUserLookupResponse)response.rgResponses[0];
            XCacheUserLookupResponse passportResponse = (XCacheUserLookupResponse)response.rgResponses[1];
            if (gamertagResponse.rgUsers[0].qwUserID == passportResponse.rgUsers[0].qwUserID)
            {
                puid._PUID = gamertagResponse.rgUsers[0].qwUserID;
                puid.Owner = true;
            }

            Xom.Trace(XomAreaName.XCacheProxy, LogLevel.L_LOW, "LookupWebID for WebId = " + (ByteConvert.ToReverseString(webID)) + " gamerTag = [" + GamerTag + "] Result = [" + puid._PUID + "]");

            return puid;
        }
         
        public static ulong[] LookupPUIDs(string[] gamerTags)
        {
            ulong[] puids = null;
            if ( gamerTags == null || gamerTags.Length == 0 )
            {
                throw new ArgumentException("gamerTags == null or gamerTags.Length == 0");
            }

            if ( gamerTags.Length > _maxRecordsPerRequest )
            {
                Xom.NtEvent(XEvent.Id.XCACHE_INVALID_MESSAGE_1, "Number of input parameters " + gamerTags.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
                throw new ArgumentException("Number of input parameters " + gamerTags.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
            }
            
            for (int i = 0; i < gamerTags.Length; i++ )
            {                
                if ( gamerTags[i].Length >= _gamerTagLen)
                {
                    throw new ArgumentException("GamerTag passed " + gamerTags[i] + " ( index = " + i +") is too long");
                }
            }

            XCacheRequestMsg request = new XCacheRequestMsg();
            XCacheGamertagLookupRequest lookup = new XCacheGamertagLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgszGamertags = gamerTags;

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheUserLookupResponse userResponse = (XCacheUserLookupResponse)response.rgResponses[0];

            puids = new ulong[userResponse.cdwResponses];
            for (int iResult = 0; iResult < userResponse.cdwResponses; iResult++)
            {
                puids[iResult] = userResponse.rgUsers[iResult].qwUserID;
                Xom.Trace(XomAreaName.XCacheProxy, LogLevel.L_LOW, "LookupPUIDs " + iResult + ": " + gamerTags[iResult] + " - " + puids[iResult]);
            }
            
            return puids;
        }
     
        public static ulong[] LookupPUIDs(ulong[] passportPuids)
        {
            ulong[] puids = null;

            if ( passportPuids == null || passportPuids.Length == 0 )
            {
                throw new ArgumentException("passportPuids == null or passportPuids.Length == 0");
            }

            if ( passportPuids.Length > _maxRecordsPerRequest )
            {
                Xom.NtEvent(XEvent.Id.XCACHE_INVALID_MESSAGE_7, "Number of input parameters " + passportPuids.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
                throw new ArgumentException("Number of input parameters " + passportPuids.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
            }

            XCacheRequestMsg request = new XCacheRequestMsg();
            XCachePassportLookupRequest lookup = new XCachePassportLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgqwPassportPUIDs = passportPuids;

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheUserLookupResponse userResponse = (XCacheUserLookupResponse)response.rgResponses[0];

            puids = new ulong[userResponse.cdwResponses];
            for (int iResult = 0; iResult < userResponse.cdwResponses; iResult++)
            {
                puids[iResult] = userResponse.rgUsers[iResult].qwUserID;
                Xom.Trace(XomAreaName.XCacheProxy, LogLevel.L_LOW, "LookupPUIDs " + iResult + ": " + passportPuids[iResult] + " - " + puids[iResult]);
            }
            
            return puids;
        }
     
        public static string[] LookupGamerTags(ulong[] puids)
        {
            string[] gamerTags = null;
            if ( puids == null || puids.Length == 0 )
            {
                throw new ArgumentException("puids == null or puids.Length == 0");
            }

            if ( puids.Length > _maxRecordsPerRequest )
            {
                Xom.NtEvent(XEvent.Id.XCACHE_INVALID_MESSAGE_3, "Number of input parameters " + puids.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
                throw new ArgumentException("Number of input parameters " + puids.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
            }

            gamerTags = new string[puids.Length];
            for ( int i = 0; i < puids.Length; i++ )
            {
                gamerTags[i] = InvalidGamertag;
            }

            XCacheRequestMsg request = new XCacheRequestMsg();
            XCacheXUIDLookupRequest lookup = new XCacheXUIDLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgqwXUIDs = puids;

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheUserLookupResponse userResponse = (XCacheUserLookupResponse)response.rgResponses[0];

            for (int iResult = 0; iResult < userResponse.cdwResponses; iResult++)
            {
                if (userResponse.rgUsers[iResult].szGamertag != null && userResponse.rgUsers[iResult].szGamertag.Length > 0)
                {
                    gamerTags[iResult] =  userResponse.rgUsers[iResult].szGamertag;
                }
                Xom.Trace(XomAreaName.XCacheProxy, LogLevel.L_LOW, "LookupGamerTags " + iResult + ": " + puids[iResult] + " - " + gamerTags[iResult]);
            }
            
            return gamerTags;
        }
     
        public static ulong LookupTeamPUID( uint titleId, string teamName )
        {
            if ( teamName == null || teamName.Length == 0 )
            {
                return 0;
            }
            string[] teamNames = new string[1];
            teamNames[0] = String.Copy( teamName );
            return (LookupTeamPUIDs( titleId, teamNames ))[0];
        }
            
            
        public static string LookupTeamName(uint titleId, ulong puid)
        {
            if ( puid == 0 )
            {
                return "";
            }
            ulong[] puids = new ulong[1];
            puids[0] = puid;
            return (LookupTeamNames(titleId, puids)[0]);
        }

        public static ulong[] LookupTeamPUIDs(uint titleId, string[] teamNames)
        {
            ulong[] puids = null;
            if ( teamNames == null || teamNames.Length == 0 )
            {
                throw new ArgumentException("teamNames == null or teamNames.Length == 0");
            }

            if ( teamNames.Length > _maxRecordsPerRequest )
            {
                Xom.NtEvent(XEvent.Id.XCACHE_INVALID_MESSAGE_4, "Number of input parameters " + teamNames.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
                throw new ArgumentException("Number of input parameters " + teamNames.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
            }
            
            for (int i = 0; i < teamNames.Length; i++ )
            {                
                if ( teamNames[i].Length >= _gamerTagLen)
                {
                    throw new ArgumentException("team name passed " + teamNames[i] + " ( index = " + i +") is too long");
                }
            }

            XCacheRequestMsg request = new XCacheRequestMsg();
            XCacheTeamNameLookupRequest lookup = new XCacheTeamNameLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgTeams = new XCacheTeamNameLookupKey[teamNames.Length];
            for (int iTeam = 0; iTeam < teamNames.Length; iTeam++)
            {
                lookup.rgTeams[iTeam] = new XCacheTeamNameLookupKey();
                lookup.rgTeams[iTeam].dwTitleID = titleId;
                lookup.rgTeams[iTeam].wszTeamName = teamNames[iTeam];
            }

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheTeamLookupResponse teamResponse = (XCacheTeamLookupResponse)response.rgResponses[0];

            puids = new ulong[teamResponse.cdwResponses];
            for (int iResult = 0; iResult < puids.Length; iResult++)
            {
                puids[iResult] = teamResponse.rgTeams[iResult].qwTeamID;
                Xom.Trace(XomAreaName.XCacheProxy, LogLevel.L_LOW, "LookupTeamPUIDs " + iResult + ": " + teamNames[iResult] + " - " + puids[iResult]);
            }
            
            return puids;
        }


        public static string[] LookupTeamNames(uint titleId, ulong[] puids)
        {
            string[] teamNames = null;
            if ( puids == null || puids.Length == 0 )
            {
                throw new ArgumentException("puids == null or puids.Length == 0");
            }

            if ( puids.Length > _maxRecordsPerRequest )
            {
                Xom.NtEvent(XEvent.Id.XCACHE_INVALID_MESSAGE_6, "Number of input parameters " + puids.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
                throw new ArgumentException("Number of input parameters " + puids.Length + " exceeds maximum allowed (" +  _maxRecordsPerRequest + ")");
            }

            teamNames = new string[puids.Length];

            XCacheRequestMsg request = new XCacheRequestMsg();
            XCacheTeamIDLookupRequest lookup = new XCacheTeamIDLookupRequest();
            request.rgRequests = new XCacheLookupRequestHeader[]{lookup};
            lookup.rgTeams = new XCacheTeamIDLookupKey[puids.Length];
            for (int iTeam = 0; iTeam < puids.Length; iTeam++)
            {
                lookup.rgTeams[iTeam] = new XCacheTeamIDLookupKey();
                lookup.rgTeams[iTeam].dwTitleID = titleId;
                lookup.rgTeams[iTeam].qwTeamID = puids[iTeam];
                teamNames[iTeam] = String.Copy("");
            }

            XCacheResponseMsg response = SendXCacheRequest(request);
            XCacheTeamLookupResponse teamResponse = (XCacheTeamLookupResponse)response.rgResponses[0];

            for (int iResult = 0; iResult < teamResponse.cdwResponses; iResult++)
            {
                if (teamResponse.rgTeams[iResult].wszTeamName != null && teamResponse.rgTeams[iResult].wszTeamName.Length > 0)
                {
                    teamNames[iResult] =  teamResponse.rgTeams[iResult].wszTeamName;
                }
                Xom.Trace(XomAreaName.XCacheProxy, LogLevel.L_LOW, "LookupTeamName " + iResult + ":titleId = " + titleId + "teamPUID = " + puids[iResult] + " teamName = " + teamNames[iResult]);
            }

            return teamNames;
        }
    
    };

}
