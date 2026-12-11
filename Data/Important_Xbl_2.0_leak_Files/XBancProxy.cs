using System;
using System.IO;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;

using xonline.common.config;
using xonline.common.mgmt;


[assembly: XomAreaDefinition(XomAreaName.XBancProxy)]
    
namespace xonline.common.service
{
    public class XBanc
    {
        protected bool m_fUseLocalCache = false;
        protected static bool m_fInitialized = false;
        protected static volatile CacheTable<ByteArray, XBancLocalCacheValue> m_cache = new CacheTable<ByteArray, XBancLocalCacheValue>("XBanc Proxy - " + Config.ComponentName, Config.GetUIntSetting(Setting.xbanc_localCacheMaxSize));
        protected static CacheTableCounters m_CacheTableCounters = null;
        
        static XBanc()
        {
            // config setting change handler.
            Config.SettingChange += new SettingChangeEventHandler(XBanc.ChangeSetting);
            m_CacheTableCounters = CacheTableCounters.GetCounter("XBanc Proxy - " + Config.ComponentName);
        }

        public XBanc() : this(false)
        {
        }

        public XBanc(bool fUseLocalCache)
        {
            m_fUseLocalCache = fUseLocalCache;
        }

        public static void Init()
        {
            // this forces XBancConnection to run its static constructor.
            uint iStartup = XBancConnection.GetNumBuckets();
            m_fInitialized = true;
        }
                
        public static bool CompareByteArrays(byte[] array1, byte[] array2)
        {
            if (array1 == null) return (array2 == null);
            if (array2 == null) return false;
            if (array1.Length != array2.Length) return false;
            for (int i = 0; i < array1.Length; i++)
            {
                if (array1[i] != array2[i]) return false;
            }
            return true;
        }

        public bool IsLocalCachingEnabled()
        {
            return (m_fUseLocalCache && (m_cache.MaxSize > 0));
        }
        
        public bool ValidateKey(byte[] key)
        {
            /* TODO: add this to enforce that users call Init() before anything else.
            if (!m_fInitialized)
            {
                Xom.NtEvent(XEvent.Id.XBANC_PROXY_NOT_INITIALIZED, "XBancProxy accessed without being initialized.  Did you forget to call XBanc.Init() in your startup code?");
                return false;
            }
            */
            
            if ((key == null) ||
                (key.Length == 0) ||
                (key.Length > Config.GetUIntSetting(Setting.xbanc_max_key_length)))
            {
                return false;
            }

            return true;
        }

        public bool ValidateValue(byte[] value)
        {
            if ((value == null) ||
                (value.Length == 0))
            {
                return false;
            }

            return true;
        }
        
        protected uint HashKeyToBucket(byte[] key)
        {
            uint sum = 0;
            for (int i = 0; i < key.Length; i++)
            {
                sum += (uint)key[i];
            }

            return sum % XBancConnection.GetNumBuckets();
        }

        public static uint GetExtendedError(Exception e, byte[] rgbStream)
        {
            if (e is XRLException)
            {
                XRLException xrle = (XRLException)e;
                
                // check for a failure code from the inh server.
                if ((xrle.HResult == HResult.XONLINE_E_END_OF_STREAM) &&
                    (rgbStream != null))
                {
                    try
                    {
                        XBancEmptyResponse response = new XBancEmptyResponse();
                        response.ReadBytes(rgbStream);

                        // return the hr from the server.
                        return response.hr;
                    }
                    catch (Exception)
                    {
                        // couldnt get anything more.  we can eat this exception.
                    }
                }

                Xom.NtEvent(XEvent.Id.XBANC_CODE_21, xrle, "XBanc.Query() caught exception");

                // return exception failure.
                return xrle.HResult;
            }
            else
            {
                Xom.NtEvent(XEvent.Id.XBANC_CODE_21, e, "XBanc.Query() caught exception");
                
                // generic send failure.
                return HResult.E_ABORT;
            }
        }
        
        public uint Query(byte[] key, out byte[] value)
        {
            uint validSeconds;
            return Query(key, out value, out validSeconds);
        }

        public uint Query(byte[] key, out byte[] value, out uint validSeconds)
        {
            uint[] rgValidSeconds;
            byte[][] values;
            uint[] retVals;

            retVals = Query(new byte[][]{key}, out values, out rgValidSeconds);

            value = values[0];
            validSeconds = rgValidSeconds[0];
            return retVals[0];
         }

        public uint[] Query(byte[][] keys, out byte[][] values, out uint[] validSeconds)
        {
            values = null;
            validSeconds = null;
            
            if ((keys == null) || (keys.Length == 0))
            {
                return null;
            }

            uint[] retVals = new uint[keys.Length];
            validSeconds = new uint[keys.Length];
            values = new byte[keys.Length][];

            ByteArray[] baKeys = null;
            XBancLocalCacheValue[] expiredItems = null;
            if (IsLocalCachingEnabled())
            {
                baKeys = new ByteArray[keys.Length];
                expiredItems = new XBancLocalCacheValue[keys.Length];
            }

            // If the client has requested that all xbanc queries fail,
            // then don't even bother with the real query.
            if (XbancMiss.HandleBehaviorInjectionQuery(retVals))
            {
                return retVals;
            }

            XBancContext context = new XBancContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                // assume failure for each key until proven otherwise.
                // default is failfast, as any other failure is explicitly set
                retVals[iKey] = HResult.XONLINE_E_RESOURCE_UNAVAILABLE;
                
                if (!ValidateKey(keys[iKey]))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                    continue;
                }

                // check the local cache
                if (IsLocalCachingEnabled())
                {
                    XBancLocalCacheValue localValue = null;
                    bool fCacheHit = true;
                    try
                    {
                        baKeys[iKey] = new ByteArray(keys[iKey]); 
                        localValue = m_cache[baKeys[iKey]];
                    }
                    catch (Exception)
                    {
                        // eat any exception.
                        fCacheHit = false;
                    }
                    
                    if ((localValue != null) && (!localValue.IsExpired()))
                    {
                        retVals[iKey] = HResult.S_OK;
                        values[iKey] = localValue.GetValue();
                        validSeconds[iKey] = (uint)localValue.GetRemainingSeconds();

                        // skip server trip for this key.
                        continue;
                    }
                    else if (fCacheHit)
                    {
                        // what we got was actually expired.  Lets call it a miss instead.
                        m_CacheTableCounters.UnMarkCacheHit();
                        m_CacheTableCounters.MarkCacheMiss();

                        // save the container for reuse.
                        expiredItems[iKey] = localValue;
                    }
                }
                
                XBancQueryRequest request = new XBancQueryRequest();
                request.rgbKey = keys[iKey];
                context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
            }

            XBancConnection.SendContext(context);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (context._wtObjects[iKey] == null)
                {
                    // we never sent this key to xbanc.  it likely has a prior success/error code from above.
                    continue;
                }
                else if (context._wtObjects[iKey]._response == null)
                {
                    // we got nothing back from xbanc.
                    retVals[iKey] = HResult.E_ABORT;
                }
                else
                {
                    try
                    {
                        // parse the response.
                        XBancQueryResponse response = new XBancQueryResponse();
                        response.ReadBytes(context._wtObjects[iKey]._response);

                        values[iKey] = response.rgbValue;
                        validSeconds[iKey] = response.dwValidSeconds;
                        retVals[iKey] = response.hr;

                        // populate local cache.
                        // only populate if a real value was returned.
                        if (IsLocalCachingEnabled() && (response.hr == HResult.S_OK))
                        {
                            try
                            {
                                // try to reuse any old key or data container.
                                XBancLocalCacheValue newValue = expiredItems[iKey];
                                if (newValue == null)
                                {
                                    newValue = new XBancLocalCacheValue(baKeys[iKey], response.rgbValue);
                                }
                                else
                                {
                                    newValue.Init(response.rgbValue);
                                }
                                
                                m_cache[newValue.GetKey()] = newValue;
                            }
                            catch (Exception)
                            {
                                // eat any exception.
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        retVals[iKey] = GetExtendedError(e, context._wtObjects[iKey]._response);
                    }
                }
            }
            
            return retVals;
        }

        public uint Insert(byte[] key, byte[] value)
        {
            uint[] retVals = Insert(new byte[][]{key}, new byte[][]{value}, new uint[]{0}, new uint[]{0});
            return retVals[0];
        }

        public uint Insert(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds)
        {
            uint[] retVals = Insert(new byte[][]{key}, new byte[][]{value}, new uint[]{absoluteSeconds}, new uint[]{slidingSeconds});
            return retVals[0];
        }

        public uint[] Insert(byte[][] keys, byte[][] values, uint[] absoluteExpiries, uint[] slidingExpiries)
        {
            if ((keys == null) || (values == null) || (absoluteExpiries == null) || (slidingExpiries == null) ||
                (keys.Length == 0) || (values.Length != keys.Length) || (absoluteExpiries.Length != keys.Length) ||(slidingExpiries.Length != keys.Length))
            {
                return null;
            }

            uint[] retVals = new uint[keys.Length];

            // If the client has requested that all Xbanc queries for this request
            // are missed, we also short-circuit inserts because we don't want the
            // caller to be confused.
            if (XbancMiss.ForceMissOn)
            {
                return retVals;
            }

            XBancContext context = new XBancContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (!ValidateKey(keys[iKey]) || !ValidateValue(values[iKey]))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                }
                else
                {
                    XBancInsertRequest request = new XBancInsertRequest();
                    request.rgbKey = keys[iKey];
                    request.rgbValue = values[iKey];
                    request.dwAbsoluteSeconds = absoluteExpiries[iKey];
                    request.dwSlidingSeconds = slidingExpiries[iKey];
                    context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
                }
            }

            XBancConnection.SendContext(context);
            
            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if ((context._wtObjects[iKey] == null) ||
                    (context._wtObjects[iKey]._response == null))
                {
                    // prior error?
                    if (retVals[iKey] == 0)
                    {
                        // If the key is null, request never got sent, an indicator of fastfail
                        retVals[iKey] = (context._wtObjects[iKey] == null) ? HResult.XONLINE_E_RESOURCE_UNAVAILABLE : HResult.E_ABORT;
                    }
                }
                else
                {
                    try
                    {
                        // parse the response.
                        XBancInsertResponse response = new XBancInsertResponse();
                        response.ReadBytes(context._wtObjects[iKey]._response);

                        retVals[iKey] = response.hr;
                    }
                    catch (Exception e)
                    {
                        retVals[iKey] = GetExtendedError(e, context._wtObjects[iKey]._response);
                    }
                }
            }
            
            return retVals;
        }

        public uint Remove(byte[] key)
        {
            uint[] retVals = Remove(new byte[][]{key});
            return retVals[0];
        }

        public uint[] Remove(byte[][] keys)
        {
            if ((keys == null) || (keys.Length == 0))
            {
                return null;
            }

            uint[] retVals = new uint[keys.Length];

            XBancContext context = new XBancContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (!ValidateKey(keys[iKey]))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                }
                else
                {
                    XBancRemoveRequest request = new XBancRemoveRequest();
                    request.rgbKey = keys[iKey];
                    request.fMatchExact = true;
                    context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
                }
            }

            XBancConnection.SendContext(context);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if ((context._wtObjects[iKey] == null) ||
                    (context._wtObjects[iKey]._response == null))
                {
                    // prior error?
                    if (retVals[iKey] == 0)
                    {
                        // If the key is null, request never got sent, an indicator of fastfail
                        retVals[iKey] = (context._wtObjects[iKey] == null) ? HResult.XONLINE_E_RESOURCE_UNAVAILABLE : HResult.E_ABORT;
                    }
                }
                else
                {
                    try
                    {
                        // parse the response.
                        XBancRemoveResponse response = new XBancRemoveResponse();
                        response.ReadBytes(context._wtObjects[iKey]._response);

                        retVals[iKey] = response.hr;
                    }
                    catch (Exception e)
                    {
                        retVals[iKey] = GetExtendedError(e, context._wtObjects[iKey]._response);
                    }
                }
            }
            
            return retVals;
        }

        public uint Remove(byte[] key, bool matchExact)
        {
            if (matchExact == true)
            {
                return Remove(key);
            }
            
            if (!ValidateKey(key))
            {
                return HResult.E_INVALIDARG;
            }
            
            // make a request copy for each server.
            uint cServers = XBancConnection.GetNumServers();
            XBancRemoveRequest[] requests = new XBancRemoveRequest[cServers];            
            for (uint iServer = 0; iServer < cServers; iServer++)
            {
                requests[iServer] = new XBancRemoveRequest();
                requests[iServer].rgbKey = key;
                requests[iServer].fMatchExact = false;
            }

            try
            {
                // we treat these sends as fire and forget.
                XBancConnection.SendToAllServers(requests);
                return HResult.S_OK;
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.XBANC_CODE_21, e, "XBanc.Remove() caught exception");

                return HResult.E_ABORT;
            }
        }

        public uint SetData(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds)
        {
            uint[] retVals = SetData(new byte[][]{key}, new byte[][]{value}, new uint[]{absoluteSeconds}, new uint[]{slidingSeconds});
            return retVals[0];
        }

        public uint[] SetData(byte[][] keys, byte[][] values, uint[] absoluteExpiries, uint[] slidingExpiries)
        {
            if ((keys == null) || (values == null) || (absoluteExpiries == null) || (slidingExpiries == null) ||
                (keys.Length == 0) || (values.Length != keys.Length) || (absoluteExpiries.Length != keys.Length) ||(slidingExpiries.Length != keys.Length))
            {
                return null;
            }

            uint[] retVals = new uint[keys.Length];

            XBancContext context = new XBancContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (!ValidateKey(keys[iKey]) || !ValidateValue(values[iKey]))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                }
                else
                {
                    XBancSetDataRequest request = new XBancSetDataRequest();
                    request.rgbKey = keys[iKey];
                    request.rgbValue = values[iKey];
                    request.dwAbsoluteSeconds = absoluteExpiries[iKey];
                    request.dwSlidingSeconds = slidingExpiries[iKey];
                    context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
                }
            }

            XBancConnection.SendContext(context);
            
            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if ((context._wtObjects[iKey] == null) ||
                    (context._wtObjects[iKey]._response == null))
                {
                    // prior error?
                    if (retVals[iKey] == 0)
                    {
                        retVals[iKey] = HResult.E_ABORT;
                    }
                }
                else
                {
                    try
                    {
                        // parse the response.
                        XBancSetDataResponse response = new XBancSetDataResponse();
                        response.ReadBytes(context._wtObjects[iKey]._response);

                        retVals[iKey] = response.hr;
                    }
                    catch (Exception e)
                    {
                        retVals[iKey] = GetExtendedError(e, context._wtObjects[iKey]._response);
                    }
                }
            }
            
            return retVals;
        }

        public uint Increment(byte[] key, ulong amount, out ulong result)
        {
            return Increment(key, amount, XBancDefs.XBANC_INCREMENT_HALFLIFE_INFINITE, 0, 0, out result);
        }

        public uint Increment(byte[] key, ulong amount, uint halfLifeSeconds, out ulong result)
        {
            return Increment(key, amount, halfLifeSeconds, 0, 0, out result);
        }

        public uint Increment(byte[] key, ulong amount, uint halfLifeSeconds, uint absoluteSeconds, uint slidingSeconds, out ulong result)
        {
            ulong[] results;
            uint[] retVals = Increment(new byte[][]{key}, new ulong[]{amount}, new uint[]{halfLifeSeconds}, new uint[]{absoluteSeconds}, new uint[]{slidingSeconds}, out results);
            
            result = results[0];
            return retVals[0];
        }

        public uint[] Increment(byte[][] keys, ulong[] amounts, out ulong[] results)
        {
            uint[] halfLives = new uint[keys.Length];
            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                halfLives[iKey] = XBancDefs.XBANC_INCREMENT_HALFLIFE_INFINITE;
            }
            return Increment(keys, amounts, halfLives, new uint[keys.Length], new uint[keys.Length], out results);
        }
        
        public uint[] Increment(byte[][] keys, ulong[] amounts, uint[] halfLives, uint[] absoluteExpiries, uint[] slidingExpiries, out ulong[] results)
        {
            results = null;
            
            if ((keys == null) || (amounts == null) || (halfLives == null) || (absoluteExpiries == null) || (slidingExpiries == null) ||
                (keys.Length == 0) || (amounts.Length != keys.Length) || (halfLives.Length != keys.Length) || (absoluteExpiries.Length != keys.Length) ||(slidingExpiries.Length != keys.Length))
            {
                return null;
            }

            uint[] retVals = new uint[keys.Length];
            results = new ulong[keys.Length];

            XBancContext context = new XBancContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (!ValidateKey(keys[iKey]) || (halfLives[iKey] == 0))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                }
                else
                {
                    XBancIncrementRequest request = new XBancIncrementRequest();
                    request.rgbKey = keys[iKey];
                    request.qwIncrementAmount = amounts[iKey];
                    request.dwHalfLifeSeconds = halfLives[iKey];
                    request.dwAbsoluteSeconds = absoluteExpiries[iKey];
                    request.dwSlidingSeconds = slidingExpiries[iKey];
                    context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
                }
            }

            XBancConnection.SendContext(context);
            
            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if ((context._wtObjects[iKey] == null) ||
                    (context._wtObjects[iKey]._response == null))
                {
                    // prior error?
                    if (retVals[iKey] == 0)
                    {
                        // If the key is null, request never got sent, an indicator of fastfail
                        retVals[iKey] = (context._wtObjects[iKey] == null) ? HResult.XONLINE_E_RESOURCE_UNAVAILABLE : HResult.E_ABORT;
                    }
                }
                else
                {
                    try
                    {
                        // parse the response.
                        XBancIncrementResponse response = new XBancIncrementResponse();
                        response.ReadBytes(context._wtObjects[iKey]._response);

                        results[iKey] = response.qwResult;
                        retVals[iKey] = response.hr;
                    }
                    catch (Exception e)
                    {
                        retVals[iKey] = GetExtendedError(e, context._wtObjects[iKey]._response);
                    }
                }
            }
            
            return retVals;
        }

        public uint[] Health()
        {            
            // make a request copy for each server.
            uint cServers = XBancConnection.GetNumServers();
            XBancRemoveRequest[] requests = new XBancRemoveRequest[cServers];            
            for (uint iServer = 0; iServer < cServers; iServer++)
            {
                requests[iServer] = new XBancRemoveRequest();
                requests[iServer].rgbKey = System.Text.Encoding.ASCII.GetBytes("Health");
                requests[iServer].fMatchExact = true;
            }

            uint[] hrs = XBancConnection.SendToAllServers(requests, true);

            return hrs;
        }

        public static void ChangeSetting(object sender, SettingChangeEventArgs e)
        {
            if (e.Setting == Setting.xbanc_localCacheMaxSize)
            {
                uint size = UInt32.Parse(e.ValueNew);
                if (size == 0)
                {
                    // dont bother deleting everything from the old cache.  just create a new empty one.
                    m_cache = new CacheTable<ByteArray, XBancLocalCacheValue>("XBanc Proxy - " + Config.ComponentName, 0);
                }
                else
                {
                    m_cache.MaxSize = UInt32.Parse(e.ValueNew);
                }
            }
        }

    }

    public class XBancLocalCacheValue : IMeasurable
    {
        protected ByteArray _baKey;
        protected byte[] _value;
        protected long _expireTime;

        uint IMeasurable.GetSize()
        {
            return (uint)((_value == null) ? 0 : _value.Length) + (uint)((_baKey == null) ? 0 : (_baKey.Bytes == null) ? 8 : _baKey.Bytes.Length) + 16;
        }

        public XBancLocalCacheValue(ByteArray baKey, byte[] value)
        {
            _baKey = baKey;
            Init(value);
        }
        
        public void Init(byte[] value)
        {
            _value = value;
            _expireTime = (Config.GetLongSetting(Setting.xbanc_localCacheItemDuration) * 10 * 1000 * 1000) + DateTime.Now.Ticks;
        }

        public ByteArray GetKey()
        {
            return _baKey;
        }
        
        public byte[] GetValue()
        {
            return _value;
        }
        
        public long GetRemainingSeconds()
        {
            // only valid if IsExpired() is false.
            return (_expireTime - DateTime.Now.Ticks) / (10 * 1000 * 1000);
        }

        public bool IsExpired()
        {
            return (_expireTime <= DateTime.Now.Ticks);
        }
    }

    internal class XBancContext
    {
        public XBancWaitTableObject[] _wtObjects;
        public int _keysRemaining;
        public ManualResetEvent _event = null;

        public XBancContext(int numRequests)
        {
            _keysRemaining = 0;
            _wtObjects = new XBancWaitTableObject[numRequests];
            _event = new ManualResetEvent(false);
        }

        public void AddRequest(uint keyIndex, uint bucket, XBancMessageHeader request)
        {
            _wtObjects[keyIndex] = new XBancWaitTableObject(this, keyIndex, bucket, request);
            _keysRemaining++;
        }
    }

    internal class XBancWaitTableObject
    {
        public XBancContext _context;
        public XBancMessageHeader _request;
        public byte[] _response;
        public uint _keyIndex;
        public uint _seqnum;
        public uint _bucket;

        public XomRequestTimeElapsed _waitTime;

        public XBancWaitTableObject(XBancContext context, uint keyIndex, uint bucket, XBancMessageHeader request)
        {
            _context = context;
            _keyIndex = keyIndex;
            _bucket = bucket;
            _request = request;
            _seqnum = 0;
        }
    }

    internal class XBancConnection
    {
        private const int LOCK_TIMEOUT = 30000;
        private const int SEND_QUEUE_TIMEOUT = 1000;
        private const int REPLY_TIMEOUT = 3000;

        // an array of InhConnection objects, use
        // GetInhConnection to access it.
        private static ReaderWriterLock _rwlConnections = null;
        private static int[] _bucketMap = null;
        private static XBancConnection[] _connections = null;

        private static volatile bool _fInitialized = false;
        private static object _lockInit = new object();

        // fast fail
        private static FastFailHelper _fastFailHelper = null;

        private Socket _socket;
        private IInterfaceInfo _interfaceInfo;
        private string _serverName;
        private int _seqNum = 1;

        // asynch send stuff
        private bool _shutdown;
        private FastQueue _sendQueue;
        private AutoResetEvent _sendQueueEvent;
        private Hashtable _waitTable;
        private XboxLiveThread _sendThread;
        private XboxLiveThread _receiveThread;

        // perf counter instance specific to this connection
        private XBancConnectionCounters _instanceCounters;
        
        // Create the _connections
        static XBancConnection()
        {
            // setup config change handlers.
            Config.InterfaceBucketChange += new InterfaceBucketChangeEventHandler(XBancConnection.ChangeBucketMap);
            Config.ServerListChange += new ServerListChangeEventHandler(XBancConnection.ChangeServerList);

            // create a fast fail helper.
            _fastFailHelper = new FastFailHelper(
                Setting.xbanc_fastFailTimeoutThresholdCount, 
                Setting.xbanc_fastFailTimeoutTimespanSeconds, 
                Setting.xbanc_fastFailBlockIntervalSeconds);

            // create reader/writer lock for static connection management.
            _rwlConnections = new ReaderWriterLock();
        }

        //////////////////////////////////////////////////////////
        // Initialize
        //
        // Public static methods of this class MUST call this method (Initialize) to guarantee
        // all static members are properly initialized before doing any work
        // NOTE: This Initializes _connections and _bucketMap which are only used by public static members of this class
        private static void Initialize()
        {
            if ( !_fInitialized )
            {
                lock ( _lockInit )
                {
                    if ( !_fInitialized )
                    {
                        _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
                        try
                        {
                            LockCookie lc = _rwlConnections.UpgradeToWriterLock(LOCK_TIMEOUT);
                            try
                            {
                                // first get the servers.
                                string[] serverList = Config.GetServerListByInterface(Interface.xbanc);
                                _connections = new XBancConnection[serverList.Length];

                                for (int iServer = 0; iServer < _connections.Length; iServer++)
                                {
                                    IInterfaceInfo iface = Config.GetInterface(serverList[iServer], Interface.xbanc);

                                    // create the new InhConnection object
                                    Xom.Trace(
                                        "XBancProxy",
                                        LogLevel.L_NORMAL,
                                        "XBancConnection.InitConnections: creating new InhConnection to Inh server "
                                        + iServer.ToString()
                                        + ", IP address "
                                        +iface.IPAddressString);
                                    
                                    _connections[iServer] = new XBancConnection(iface, serverList[iServer]);
                                }
                                
                                // now we have to make the bucket map. 
                                uint numBuckets = Config.GetBucketCount(Interface.xbanc);
                                _bucketMap = new int[numBuckets];
                               
                                for (int iBucket = 0; iBucket < numBuckets; iBucket++)
                                {
                                    _bucketMap[iBucket] = -1;
                                    
                                    IBucketServer b = Config.GetBucketServer(Interface.xbanc, (uint)iBucket);

                                    // find this bucket's server in the list of servers
                                    for (int iServer = 0; iServer < serverList.Length; iServer++)
                                    {
                                        if (0 == String.Compare(b.CurrentServerName, serverList[iServer], StringComparison.OrdinalIgnoreCase))
                                        {
                                            // found it.
                                            _bucketMap[iBucket] = iServer;
                                            break;
                                        }
                                    }

                                    if (_bucketMap[iBucket] == -1)
                                    {
                                        Xom.NtEvent(XEvent.Id.XBANC_CODE_15, "Could not map bucket " + iBucket.ToString() + "to server " + b.CurrentServerName);
                                    }
                                }
                            }
                            finally
                            {
                                _rwlConnections.DowngradeFromWriterLock(ref lc);
                            }
                        }
                        finally
                        {
                            _rwlConnections.ReleaseReaderLock();
                        }
                        
                        _fInitialized = true;
                    }
                }
            }
        }
        
        public static void ChangeBucketMap(object sender, InterfaceBucketChangeEventArgs e)
        {
            if (e.Interface != Interface.xbanc)
            {
                // we're only concerned with xbanc's buckets.
                return;
            }
            
            if (0 == String.Compare(e.ValueNew.CurrentServerName, e.ValueOld.CurrentServerName, StringComparison.OrdinalIgnoreCase))
            {
                // no change that we care about.
                return;
            }
            
            bool fChanged = false;

            // Ensure static initialization complete, see Initialize
            Initialize();
            
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                LockCookie lc = _rwlConnections.UpgradeToWriterLock(LOCK_TIMEOUT);
                try
                {            
                    for (int iServer = 0; iServer < _connections.Length; iServer++)
                    {
                        if (0 == String.Compare(e.ValueNew.CurrentServerName, _connections[iServer].GetServerName(), StringComparison.OrdinalIgnoreCase))
                        {
                            _bucketMap[e.Bucket] = iServer;
                            fChanged = true;
                            break;
                        }
                    }
                }
                finally
                {
                    _rwlConnections.DowngradeFromWriterLock(ref lc);
                }
            }
            finally
            {
                _rwlConnections.ReleaseReaderLock();
            }

            if (!fChanged)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.XBANC_CODE_16, "XBancConnection::ChangeBucketMap() could not find a connection to server " + e.ValueNew.CurrentServerName);
            }
        }

        public static void ChangeServerList(object sender, ServerListChangeEventArgs e)
        {
            if (e.Interface != Interface.xbanc)
            {
                // we're only concerned with xbanc's servers.
                return;
            }

            // Ensure static initialization complete, see Initialize
            Initialize();
            
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                // build a translation map for the indices.
                int[] iIndexMap = new int[_connections.Length];

                for (int iOldServer = 0; iOldServer < _connections.Length; iOldServer++)
                {
                    iIndexMap[iOldServer] = -1;
                    for (int iNewServer = 0; iNewServer < e.ValueNew.Length; iNewServer++)
                    {
                        if (0 == String.Compare(_connections[iOldServer].GetServerName(), e.ValueNew[iNewServer], StringComparison.OrdinalIgnoreCase))
                        {
                            iIndexMap[iOldServer] = iNewServer;
                        }
                    }
                }

                LockCookie lc = _rwlConnections.UpgradeToWriterLock(LOCK_TIMEOUT);
                try
                {
                    // make a new connection list and copy over any old connections that still remain.
                    XBancConnection[] newConnections = new XBancConnection[e.ValueNew.Length];
                    for (int iOldServer = 0; iOldServer < _connections.Length; iOldServer++)
                    {
                        if (iIndexMap[iOldServer] == -1)
                        {
                            // not in the map -- we dont need this one anymore.
                            _connections[iOldServer].Shutdown(false);
                        }
                        else
                        {
                            newConnections[iIndexMap[iOldServer]] = _connections[iOldServer];
                        }                

                        _connections[iOldServer] = null;
                    }

                    // make new connections
                    for (int iNewServer = 0; iNewServer < newConnections.Length; iNewServer++)
                    {
                        if (newConnections[iNewServer] == null)
                        {
                            IInterfaceInfo iface = Config.GetInterface(e.ValueNew[iNewServer], Interface.xbanc);

                            // create the new InhConnection object
                            Xom.Trace(
                                "XBancProxy",
                                LogLevel.L_NORMAL,
                                "XBancConnection.ChangeServerList: creating new InhConnection to Inh server "
                                + iNewServer.ToString()
                                + ", IP address "
                                +iface.IPAddressString);
                            
                            newConnections[iNewServer] = new XBancConnection(iface, e.ValueNew[iNewServer]);
                        }
                    }

                    // switch to the new connection list
                    _connections = newConnections;

                    // rearrange the bucket map
                    for (int iBucket = 0; iBucket < _bucketMap.Length; iBucket++)
                    {
                        _bucketMap[iBucket] = iIndexMap[_bucketMap[iBucket]];
                        if (_bucketMap[iBucket] == -1)
                        {
                            Xom.NtEvent(XEvent.Id.XBANC_CODE_17, "Could not map bucket " + iBucket.ToString() + "to server.  Check config for consistency.");
                        }
                    }
                }
                finally
                {
                    _rwlConnections.DowngradeFromWriterLock(ref lc);
                }
            }
            finally
            {
                _rwlConnections.ReleaseReaderLock();
            }
        }

        public static uint GetNumBuckets()
        {
            // Ensure static initialization complete, see Initialize
            Initialize();
            
            uint cBuckets = 0;
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            cBuckets = (uint)_bucketMap.Length;
            _rwlConnections.ReleaseReaderLock();
            return cBuckets;
        }

        public static uint GetNumServers()
        {
            // Ensure static initialization complete, see Initialize
            Initialize();
            
            uint cServers = 0;
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            cServers = (uint)_connections.Length;
            _rwlConnections.ReleaseReaderLock();
            return cServers;
        }

        public string GetServerName()
        {
            return _serverName;
        }

        public static XBancConnection GetInhConnection(uint bucketNum)
        {
            XBancConnection xbcRet = null;
            
            // Ensure static initialization complete, see Initialize
            Initialize();
            
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                int iServer = _bucketMap[bucketNum];
                if (iServer != -1)
                {
                    xbcRet = _connections[iServer];
                }
            }
            finally
            {
                _rwlConnections.ReleaseReaderLock();
            }

            return xbcRet;
        }

        public static void ShutdownAll()
        {
            // Ensure static initialization complete, see Initialize
            Initialize();
            
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                LockCookie lc = _rwlConnections.UpgradeToWriterLock(LOCK_TIMEOUT);
                try
                {
                    Xom.Trace(XomAreaName.XBancProxy, LogLevel.L_NORMAL, "XBancConnection.ShutdownAll: called");
                    foreach (XBancConnection inhConnection in _connections)
                    {
                        inhConnection.Shutdown(true);
                    }
                    Xom.Trace(XomAreaName.XBancProxy, LogLevel.L_NORMAL, "XBancConnection.ShutdownAll: complete");
                }
                finally
                {
                    _rwlConnections.DowngradeFromWriterLock(ref lc);
                }
            }
            finally
            {
                _rwlConnections.ReleaseReaderLock();
            }
        }

        public XBancConnection(IInterfaceInfo interfaceInfo, string serverName)
        {
            // This contains the IP:port info we need to connect to the
            // INH server.
            _interfaceInfo = interfaceInfo;

            // we use the server name to match connections to buckets.
            _serverName = serverName;

            // Get a perf counter instance for this particular connection
            _instanceCounters = XBancConnectionCounters.Total[Config.ComponentName + " - " + _interfaceInfo.IPAddressString];

            // We call Connect() here to create the initial socket and connect
            // it to the INH server. That way, if there are any fundamental
            // communications problems, this thread will see the SocketException
            // right away, and won't have to wait until a Send attempt fails.
            try
            {
                Connect();
            }
            catch (SocketException)
            {
                // dont puke here if the server isnt up yet.
            }

            _shutdown = false;

            // This is a queue of requests to be sent to the INH server.
            _sendQueue = new FastQueue(10000, false);

            // When a new item is put into the queue, this event is signaled,
            // which will wake up the SendThread if it has gone to sleep
            _sendQueueEvent = new AutoResetEvent(false);

            // This is a table of requests which have been sent to the INH
            // server, and are waiting on a response from the INH server
            // It is syncronized because it is shared between the SendThread,
            // the ReceiveThread, and the calling thread (via the Timeout method)
            _waitTable = Hashtable.Synchronized(new Hashtable());

            // Start the send thread
            _sendThread = new XboxLiveThread(new ThreadStart(this.SendThread));
            _sendThread.IsBackground = true;
            _sendThread.Start();

            // Start the receive thread
            _receiveThread = new XboxLiveThread(new ThreadStart(this.ReceiveThread));
            _receiveThread.IsBackground = true;
            _receiveThread.Start();

            Xom.Trace(
                "XBancProxy",
                LogLevel.L_NORMAL,
                "XBancConnection.ctor: XBancConnection creation successful for "
                + _interfaceInfo.IPAddressString);
        }

        public void Shutdown()
        {
            Shutdown(true);
        }
        public void Shutdown(bool fWait)
        {
            Xom.Trace(XomAreaName.XBancProxy, LogLevel.L_NORMAL,
                "XBanc.Shutdown: Shutdown called for InhConnection to "
                + _interfaceInfo.IPAddressString);

            // set the shutdown flag, which will tell the send and receive
            // threads to begin shutting down
            _shutdown = true;

            if (fWait)
            {
                // wait for the send and receive threads to shutdown
                _sendThread.Join();
                _receiveThread.Join();
            }

            Xom.Trace(XomAreaName.XBancProxy, LogLevel.L_LOW,
                "XBanc.Shutdown: InhConnection successfully shutdown for  "
                + _interfaceInfo.IPAddressString);
        }

        public bool IsValidConnection()
        {
            return (_socket != null && _socket.Connected);
        }

        public bool IsInFastFail()
        {
            return _fastFailHelper.InFastFailState(_interfaceInfo.IPAddressString);
        }

        // Gets the current socket connection, verifying the health of the socket
        // and (re)connecting it if required
        public void Connect()
        {
            if (IsValidConnection())
            {
                return;
            }
            
            try
            {
                _instanceCounters.ConnectionAttempts.Increment();
                XBancConnectionCounters.Total.ConnectionAttempts.Increment();
                
                // create a new socket
                Xom.Trace(XomAreaName.XBancProxy, LogLevel.L_NORMAL,
                    "XPNFD.InhConnection.GetSocket: creating new socket connection to "
                    + _interfaceInfo.IPAddressString);
                
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream,
                    ProtocolType.Tcp);

                // connect to the specified INH server
                IPEndPoint ipEndPoint =
                    new IPEndPoint(_interfaceInfo.IPAddress, _interfaceInfo.Port);
                _socket.Connect(ipEndPoint);
            }
            catch (SocketException se)
            {
                Disconnect();
                Xom.NtEvent(XEvent.Id.XBANC_CODE_18, se, "Could not establish socket to " + _serverName + ".  The server is probably not running yet.");
            }
        }
        
        public void Disconnect()
        {
            lock (this)
            {
                if (_socket != null)
                {
                    try
                    {
                        _socket.Shutdown(SocketShutdown.Both);
                        _socket.Close();
                    }
                    catch (SocketException)
                    {
                        // eat any exception here.  we're closing anyway.
                    }
                    
                    _socket = null;
                }
            }
        }

        public bool Send(byte[] msg, uint seqNum)
        {
            bool fRetry = true;
            
            while ( IsValidConnection() )
            {
                try
                {
                    // break up msg into packets small enough to be received by the server.
                    int cbStart = 0;
                    int cbLeft = msg.Length;
                    while (cbLeft > 0)
                    {
                        int maxSize = (int)XBancDefs.XBANC_MAX_PACKET_SIZE;
                        
                        if (cbStart > 0)
                        {
                            // this isnt the first packet.  make a continuation header to send first.
                            XBancMessageHeader header = new XBancMessageHeader(XBANC_MSG_TYPES.XBMSG_CONTINUATION_REQ);

                            // the header contribuites to the packet size.
                            maxSize -= header.Size();
                            
                            header.dwMsgLen = (cbLeft > maxSize) ? XBancDefs.XBANC_MAX_PACKET_SIZE : (uint)(cbLeft + header.Size());
                            header.dwSeqNum = seqNum;

                            // cant use header.WriteStream() here because it overwrites dwMsgLen.
                            MemoryStream stream = new MemoryStream();
                            BinaryWriter writer = new BinaryWriter(stream);
                            writer.Write(header.dwProtocolVersion);
                            writer.Write(header.dwMsgType);
                            writer.Write(header.dwMsgLen);
                            writer.Write(header.dwSeqNum);

                            // send the header
                            _socket.Send(stream.ToArray());
                        }
                        
                        int cbSent = _socket.Send(
                            msg, 
                            cbStart, 
                            (cbLeft > maxSize) ? maxSize : cbLeft,
                            SocketFlags.None);

                        cbStart += cbSent;
                        cbLeft -= cbSent;
                    }
                    
                    return true;
                }
                catch (SocketException se)
                {
                    Xom.NtEvent(XEvent.Id.XBANC_CODE_19, se, "Unexpected exception caught " + (fRetry ? " Will attempt 1 retry." : ""));
                    
                    if (fRetry)
                    {
                        fRetry = false;
                        Disconnect();
                        Connect();
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            
            Disconnect();
            return false;
        }

        public byte[] Recv()
        {
            if( IsValidConnection() )
            {
                try
                {
                    // buffer to receive header.
                    byte[] headerBuf = new byte[XBancDefs.XBANC_MESSAGE_HEADER_SIZE];

                    int cTotalBytes = 0;
                    while (cTotalBytes < headerBuf.Length)
                    {
                        int cBytes = _socket.Receive(headerBuf, cTotalBytes, headerBuf.Length - cTotalBytes, SocketFlags.None);
                        if (cBytes == 0)
                        {
                            throw new ApplicationException( "XBancConnection.Read(): Received 0 bytes");
                        }
                        else
                        {
                            cTotalBytes += cBytes;
                        }
                    }

                    XBancMessageHeader msgHeader = new XBancMessageHeader();
                    msgHeader.ReadBytes(headerBuf);
                    
                    // make a new buffer for header + data
                    byte[] buf = new byte[msgHeader.dwMsgLen];

                    // copy the header
                    for (int iHeader = 0; iHeader < headerBuf.Length; iHeader++)
                    {
                        buf[iHeader] = headerBuf[iHeader];
                    }
                    
                    while (cTotalBytes < buf.Length)
                    {
                        int cBytes = _socket.Receive(buf, cTotalBytes, buf.Length - cTotalBytes, SocketFlags.None);
                        if (cBytes == 0)
                        {
                            throw new ApplicationException( "XBancConnection.Read(): Received 0 bytes");
                        }
                        else
                        {
                            cTotalBytes += cBytes;
                        }
                    }

                    return buf;
                }
                catch(Exception e)
                {
                    Xom.NtEvent(XEvent.Id.XBANC_CODE_20, e, "Unexpected exception caught");
                }
            }
            
            Disconnect();
            return null;
        }

        protected uint GetNextSequenceNumber()
        {
            return (uint)Interlocked.Increment(ref _seqNum);
        }

        public static void SendToAllServers(XBancMessageHeader[] requests)
        {
            SendToAllServers(requests, false);
        }
        
        public static uint[] SendToAllServers(XBancMessageHeader[] requests, bool fWait)
        {
            int timeout = REPLY_TIMEOUT;
            uint[] retVals = null;
            
            // Ensure static initialization complete, see Initialize
            Initialize();
            
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                // need a copy per server.
                if (requests.Length != _connections.Length)
                {
                    throw new ApplicationException( "XBancConnection.SendToAllServers(): incorrect number of servers specified.  This should only happen during an XBanc INH server list change.");
                }
                
                XBancContext context = new XBancContext(_connections.Length);

                // add all requests before sending any.
                for (uint iServer = 0; iServer < _connections.Length; iServer++)
                {
                    context.AddRequest(iServer, 0, requests[iServer]);
                }

                // now send the requests.
                for(uint iServer = 0; iServer < _connections.Length; iServer++)
                {
                    if (!(_connections[iServer].SendToServer(context._wtObjects[iServer])))
                    {
                        // failed to send this object.
                        Interlocked.Decrement(ref context._keysRemaining);
                        context._wtObjects[iServer] = null;
                    }
                }

                if (fWait)
                {
                    if ((context._keysRemaining > 0) && !(context._event.WaitOne(timeout, false)))
                    {
                        // timed out.  find all the missing replies and remove from waittables.
                        for (uint iServer = 0; iServer < context._wtObjects.Length; iServer++)
                        {
                            if ((context._wtObjects[iServer] != null) && (context._wtObjects[iServer]._response == null))
                            {
                                _connections[iServer].TimeoutWaitTableObject(context._wtObjects[iServer]);
                            }
                        }
                    }

                    retVals = new uint[_connections.Length];
                    for (uint iResponse = 0; iResponse < _connections.Length; iResponse++)
                    {
                        if ((context._wtObjects[iResponse] == null) || 
                            (context._wtObjects[iResponse]._response == null))
                        {
                            // If the key is null, request never got sent, an indicator of fastfail
                            retVals[iResponse] = (context._wtObjects[iResponse] == null) ? HResult.XONLINE_E_RESOURCE_UNAVAILABLE : HResult.E_ABORT;
                        }
                        else
                        {
                            try
                            {
                                // parse the response.
                                XBancEmptyResponse response = new XBancEmptyResponse();
                                response.ReadBytes(context._wtObjects[iResponse]._response);

                                retVals[iResponse] = response.hr;
                            }
                            catch (Exception)
                            {
                                retVals[iResponse] = HResult.E_ABORT;
                            }                            
                        }
                    }
                }
            }
            finally
            {
                _rwlConnections.ReleaseReaderLock();
            }

            return retVals;
        }

        public static void SendContext(XBancContext context)
        {
            int timeout = REPLY_TIMEOUT;
            try
            {
                timeout = Config.GetIntSetting(Setting.xbanc_replyTimeout);
                if (timeout == 0)
                {
                    // this means xbanc is disabled.  dont bother trying to send anything.
                    return;
                }
            }
            catch (Exception)
            {
                // eat this is if the setting doesnt exist.
            }
            
            // Ensure static initialization complete, see Initialize
            Initialize();
            
            for (uint iKey = 0; iKey < context._wtObjects.Length; iKey++)
            {
                if (context._wtObjects[iKey] != null)
                {
                    XBancConnection xbc = GetInhConnection(context._wtObjects[iKey]._bucket);
                    if (!(xbc.SendToServer(context._wtObjects[iKey])))
                    {
                        // failed to send this object.
                        Interlocked.Decrement(ref context._keysRemaining);
                        context._wtObjects[iKey] = null;
                    }
                }
            }

            if ((context._keysRemaining > 0) && !(context._event.WaitOne(timeout, false)))
            {
                // timed out.  find all the missing replies and remove from waittables.
                for (uint iKey = 0; iKey < context._wtObjects.Length; iKey++)
                {
                    if ((context._wtObjects[iKey] != null) && (context._wtObjects[iKey]._response == null))
                    {
                        XBancConnection xbc = GetInhConnection(context._wtObjects[iKey]._bucket);
                        xbc.TimeoutWaitTableObject(context._wtObjects[iKey]);
                    }
                }
            }
        }

        public bool SendToServer(XBancWaitTableObject wto)
        {
            // check fast fail first.
            if (IsInFastFail())
            {
                return false;
            }
            
            _instanceCounters.RequestRate.Increment();
            XBancConnectionCounters.Total.RequestRate.Increment();
            wto._waitTime = new XomRequestTimeElapsed();

            wto._seqnum = GetNextSequenceNumber();
            wto._request.dwSeqNum = wto._seqnum;
            _sendQueue.Enqueue(wto);
            _sendQueueEvent.Set();

            _instanceCounters.EnqueueRate.Increment();
            _instanceCounters.QueueSize.Increment();
            XBancConnectionCounters.Total.EnqueueRate.Increment();
            XBancConnectionCounters.Total.QueueSize.Increment();

            return true;
        }

        public void TimeoutWaitTableObject(XBancWaitTableObject wto)
        {
            // timed out waiting for a response.  remove it from the wait table.
            XBancWaitTableObject wtoRemoved;
            lock (_waitTable.SyncRoot)
            {
                wtoRemoved = (XBancWaitTableObject)_waitTable[wto._seqnum];
                _waitTable.Remove(wto._seqnum);
            }
            if (wtoRemoved != null)
            {
                _instanceCounters.WaitTableSize.Decrement();
                XBancConnectionCounters.Total.WaitTableSize.Decrement();
                _instanceCounters.ConcurrentRequests.Decrement();
                XBancConnectionCounters.Total.ConcurrentRequests.Decrement();
            }

            // report failure to fail fast.
            _fastFailHelper.ReportFailure(_interfaceInfo.IPAddressString, "Timed out.");

            _instanceCounters.RequestTimeAvg.IncrementBy(wto._waitTime.TimeElapsed);
            _instanceCounters.RequestTimeAvgBase.Increment();
            XBancConnectionCounters.Total.RequestTimeAvg.IncrementBy(wto._waitTime.TimeElapsed);
            XBancConnectionCounters.Total.RequestTimeAvgBase.Increment();
        }            

        public void DrainSendQueue()
        {
            // loop until queue is empty
            while (true)
            {
                XBancWaitTableObject wto = (XBancWaitTableObject)_sendQueue.Dequeue();
                if (wto != null)
                {
                    bool fSent = false;
                    // queue is syncronized
                    try
                    {                        
                        // update the queue wait perf counters
                        long elapsed = wto._waitTime.TimeElapsed;
                        XBancConnectionCounters.Total.QueueWaitTimeAvg.IncrementBy(elapsed);
                        XBancConnectionCounters.Total.QueueWaitTimeAvgBase.Increment();
                        _instanceCounters.QueueWaitTimeAvg.IncrementBy(elapsed);
                        _instanceCounters.QueueWaitTimeAvgBase.Increment();

                        XBancConnectionCounters.Total.QueueSize.Decrement();
                        _instanceCounters.QueueSize.Decrement();

                        _instanceCounters.ConcurrentRequests.Increment();
                        XBancConnectionCounters.Total.ConcurrentRequests.Increment();
                        // if we are supposed to wait for a response from the
                        // INH server, then put this context into the wait
                        // table.
                        // We want to so this *before* we actually send,
                        // because the INH server could respond before we've 
                        // finished adding the context to the wait table.

                        // store the current time in the context
                        wto._waitTime = new XomRequestTimeElapsed();

                        _waitTable.Add(wto._seqnum, wto);

                        // update perf counters
                        XBancConnectionCounters.Total.WaitTableSize.Increment();
                        _instanceCounters.WaitTableSize.Increment();

                        // now do the send
                        Connect();
                        fSent = Send((byte[])(wto._request), wto._seqnum);
                    }
                    finally
                    {
                        if (!fSent)
                        {
                            _instanceCounters.ConcurrentRequests.Decrement();
                            XBancConnectionCounters.Total.ConcurrentRequests.Decrement();
                            
                            // removes the item from the wait table, regardless of if it's there or not.
                            XBancWaitTableObject wtoRemoved;
                            lock (_waitTable.SyncRoot)
                            {
                                wtoRemoved = (XBancWaitTableObject)_waitTable[wto._seqnum];
                                _waitTable.Remove(wto._seqnum);
                            }
                            if (wtoRemoved != null)
                            {
                                _instanceCounters.WaitTableSize.Decrement();
                                XBancConnectionCounters.Total.WaitTableSize.Decrement();
                            }

                            if (0 == Interlocked.Decrement(ref wto._context._keysRemaining))
                            {
                                wto._context._event.Set();
                            }
                        }
                    }
                }
                else
                {
                    // queue is empty, break out of the loop and go back to sleep.
                    break;
                }
            }
        }

        public void SendThread()
        {
            try
            {
                // keep processing work items on the queue until we break out of
                // this loop because the _shutdown flag is set
                while (!_shutdown)
                {
                    try
                    {
                        // Wait for an item to be put on the queue
                        if (_sendQueueEvent.WaitOne(SEND_QUEUE_TIMEOUT, false))
                        {
                            // we have work to do
                            DrainSendQueue();
                        }
                    }
                    catch (Exception e)
                    {
                        try
                        {
                            // we don't want an exception to cause this thread to
                            // terminate, so we catch it, log it, and move along
                            Xom.NtEvent(XEvent.Id.XBANC_CODE_19, e,
                                "Unexpected Exception thrown in SendThread for connection to INH at {0}",
                                _interfaceInfo.IPAddressString
                            );
                        }
                        catch (Exception)
                        {
                            // eat anything else that could possibly go wrong.
                        }
                    }
                }
            }
            finally
            {
                try
                {
                    // kill the socket. If we don't do this, the receive
                    // thread will never exit.
                    Disconnect();
                }
                catch (Exception)
                {
                    // eat anything else that could possibly go wrong.
                }
            }            
        }

        public void ReceiveMessage()
        {
            try
            {
                // read a response.
                byte[] rgbResp = Recv();
                if (rgbResp == null)
                {
                    return;
                }

                // get the sequence number
                XBancMessageHeader response = new XBancMessageHeader();
                response.ReadBytes(rgbResp);

                // find the matching Context in the wait table.
                XBancWaitTableObject wto;
                lock (_waitTable.SyncRoot)
                {
                    wto = (XBancWaitTableObject)_waitTable[response.dwSeqNum];
                    _waitTable.Remove(response.dwSeqNum);
                }

                if (wto == null)
                {
                    // this is expected for contexts that werent waiting (e.g. multi-server remove requests).  do nothing.
                }
                else
                {
                    _instanceCounters.ConcurrentRequests.Decrement();
                    XBancConnectionCounters.Total.ConcurrentRequests.Decrement();

                    wto._response = rgbResp;

                    // Update perf counters
                    long elapsed = wto._waitTime.TimeElapsed;
                    XBancConnectionCounters.Total.WaitTableSize.Decrement();
                    XBancConnectionCounters.Total.WaitTableWaitTimeAvg.IncrementBy(elapsed);
                    XBancConnectionCounters.Total.WaitTableWaitTimeAvgBase.Increment();
                    _instanceCounters.WaitTableSize.Decrement();
                    _instanceCounters.WaitTableWaitTimeAvg.IncrementBy(elapsed);
                    _instanceCounters.WaitTableWaitTimeAvgBase.Increment();
                    
                    _fastFailHelper.ReportSuccess(_interfaceInfo.IPAddressString);

                    if (0 == Interlocked.Decrement(ref wto._context._keysRemaining))
                    {
                        wto._context._event.Set();
                    }
                }
            }
            catch (Exception)
            {
                // Any exceptions at all leave the stream in a bad state. We could be half way
                // through a message, or the socket could have failed, or ?
                // In any of these situations, we invalidate the socket, so we will 
                // reconnect. If there are messages already in the receive buffer,
                // they are going to be lost.
                // Any affected contexts will eventually be timed out and removed from the wait
                // table. Since we didn't successfully receive a complete message
                // we don't really trust the sequence number enough to associate this
                // exception with any particular context, so we don't do anything
                // with the exception except log it.
                // However, during a shutdown, the send thread kills the socket for us,
                // so if we are shutting down, we just eat the exception and move merrily
                // along
                if (!_shutdown)
                {
                    Disconnect();
                    throw;
                }
            }
        }

        public void ReceiveThread()
        {
            // keep receiving messages from the INH server until we break out of
            // this loop because the _shutdown flag is set
            while (!_shutdown)
            {
                try
                {
                    // dont try to receive if the socket is dead.
                    if (IsValidConnection())
                    {
                        ReceiveMessage();
                    }
                    else
                    {
                        Thread.Sleep(1000);
                    }
                }
                catch (Exception e)
                {
                    // we don't want an exception to cause this thread to
                    // terminate, so we catch it, log it, and move along
                    try
                    {
                        Xom.NtEvent(XEvent.Id.XBANC_CODE_20, e,
                            "Unexpected Exception thrown in ReceiveThread for InhConnection to {0}",
                            _interfaceInfo.IPAddressString
                        );
                    }
                    catch (Exception)
                    {
                        // eat anything else that could possibly go wrong.
                    }
                }
            }
        }

    }
    
    [XomPerformanceCounterCategoryAttr( "XBanc Proxy", "XBox Live XBanc Service Proxy: Connections to XBanc INH Servers", true )]
    public class XBancConnectionCounters : XomPerformanceCounterCategory
    {
        public virtual XBancConnectionCounters this[string instanceName]
        {
            get
            {
                return (XBancConnectionCounters) GetInstance(instanceName);
            }
        }

        static public XBancConnectionCounters Total = new XBancConnectionCounters();

        public XBancConnectionCounters() : base()
        {
            RequestRate.RawValue = 0;
            RequestTimeAvg.RawValue = 0;
            RequestTimeAvgBase.RawValue = 0;
            ConnectionAttempts.RawValue = 0;
            ConcurrentRequests.RawValue = 0;
            EnqueueRate.RawValue = 0;
            QueueSize.RawValue = 0;
            QueueWaitTimeAvg.RawValue = 0;
            QueueWaitTimeAvgBase.RawValue = 0;
            WaitTableSize.RawValue = 0;
            WaitTableWaitTimeAvg.RawValue = 0;
            WaitTableWaitTimeAvgBase.RawValue = 0;
        }

        [XomPerformanceCounterAttr(
            "Request Rate", 
            "Number of requests per second.", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RequestRate;

        [XomPerformanceCounterAttr(
            "Request Time Average", 
            "Average time taken per request.", 
             PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter RequestTimeAvg;
        
        [XomPerformanceCounterAttr(
            "Request Time Average Base", 
            "Base for average time taken per request.", 
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter RequestTimeAvgBase;

        [XomPerformanceCounterAttr(
            "Connection attempts", 
            "Total number of attempts to connect this socket.", 
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter ConnectionAttempts;

        [XomPerformanceCounterAttr(
            "Concurrent requests", 
            "Total number of requests waiting for a response.", 
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter ConcurrentRequests;

        [XomPerformanceCounterAttr(
            "Enqueue Rate", 
            "Number of requests per second added to send queue waiting to be sent to the INH server", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter EnqueueRate;

        [XomPerformanceCounterAttr(
            "Queue Size", 
            "Total number of requests in the send queue waiting to be sent to the INH server", 
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter QueueSize;

        [XomPerformanceCounterAttr(
            "Queue Wait Time Average", 
            "Average time a request is in the send queue waiting to be sent to the INH server", 
             PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter QueueWaitTimeAvg;
        
        [XomPerformanceCounterAttr(
            "Queue Wait Time Average Base", 
            "Base for average time a request is in the send queue waiting to be sent to the INH server", 
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter QueueWaitTimeAvgBase;

        [XomPerformanceCounterAttr(
            "Wait Table Size", 
            "Total number of requests waiting in the wait table for a response from the INH server", 
             PerformanceCounterType.NumberOfItems32)]
        public PerformanceCounter WaitTableSize;

        [XomPerformanceCounterAttr(
            "Wait Table Wait Time Average", 
            "Average time a request is waiting in the wait table waiting for a response from the INH server", 
             PerformanceCounterType.AverageTimer32)]
        public PerformanceCounter WaitTableWaitTimeAvg;
        
        [XomPerformanceCounterAttr(
            "Wait Table Wait Time Average Base", 
            "Base for average time a request is waiting in the wait table waiting for a response from the INH server", 
             PerformanceCounterType.AverageBase)]
        public PerformanceCounter WaitTableWaitTimeAvgBase;

    }

}

