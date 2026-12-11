using System;
using System.IO;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;

using xonline.common.config;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.AccelerationProxy)]
    
namespace xonline.common.service
{
    public class Acceleration
    {
        protected static uint m_dwMaxKeyLength;

        internal AccelerationConnectionCluster _cluster;
        public string InterfaceName
        {
            get
            {
                return _cluster.InterfaceName;
            }
        }

        public delegate void AccelerationNotificationHandler(byte[][] keys);
        public delegate void AccelerationNotificationFailureHandler();
        
        static Acceleration()
        {
            // config setting change handler.
            Config.SettingChange += new SettingChangeEventHandler(Acceleration.ChangeSetting);
            m_dwMaxKeyLength = Config.GetUIntSetting(Setting.acceleration_max_key_length);
        }

        public Acceleration(string iface)
        {
            _cluster = AccelerationConnectionCluster.BuildCluster(iface);
        }

        public void RegisterNotificationHandler(AccelerationNotificationHandler notificationCallback)
        {
            _cluster.RegisterNotificationHandler(notificationCallback);
        }

        public void RegisterNotificationFailureHandler(AccelerationNotificationFailureHandler failureCallback)
        {
            _cluster.RegisterNotificationFailureHandler(failureCallback);
        }

        public void UnregisterHandlers()
        {
            _cluster.UnregisterHandlers();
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

        public bool ValidateKey(byte[] key)
        {
            /* TODO: add this to enforce that users call Init() before anything else.
            if (!m_fInitialized)
            {
                Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_NOT_INITIALIZED, "AccelerationProxy accessed without being initialized.  Did you forget to call Acceleration.Init() in your startup code?");
                return false;
            }
            */
            
            if ((key == null) ||
                (key.Length == 0) ||
                (key.Length > m_dwMaxKeyLength))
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

            return sum % _cluster.GetNumBuckets();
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
                        AccelerationEmptyResponse response = new AccelerationEmptyResponse();
                        response.ReadBytes(rgbStream);

                        // return the hr from the server.
                        return response.hr;
                    }
                    catch (Exception)
                    {
                        // couldnt get anything more.  we can eat this exception.
                    }
                }

                Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_REQUEST_FAILED, xrle, "Acceleration caught an XRLException (via GetExtendedError)");

                // return exception failure.
                return xrle.HResult;
            }
            else
            {
                Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_REQUEST_FAILED, e, "Acceleration caught an exception (via GetExtendedError)");
                
                // generic send failure.
                return HResult.E_ABORT;
            }
        }
        
        public uint Query(byte[] key, out byte[] value)
        {
            uint validSeconds;
            uint version;
            return Query(key, out value, out validSeconds, out version);
        }

        public uint Query(byte[] key, out byte[] value, out uint validSeconds)
        {
            uint version;
            return Query(key, out value, out validSeconds, out version);
        }

        public uint Query(byte[] key, out byte[] value, out uint validSeconds, out uint version)
        {
            uint[] rgValidSeconds;
            uint[] rgVersions;
            byte[][] values;
            uint[] retVals;

            retVals = Query(new byte[][]{key}, out values, out rgValidSeconds, out rgVersions);

            value = values[0];
            validSeconds = rgValidSeconds[0];
            version = rgVersions[0];
            return retVals[0];
         }

        public uint[] Query(byte[][] keys, out byte[][] values, out uint[] validSeconds)
        {
            uint[] rgVersions;
            return Query(keys, out values, out validSeconds, out rgVersions);
        }
        
        public uint[] Query(byte[][] keys, out byte[][] values, out uint[] validSeconds, out uint[] versions)
        {
            values = null;
            validSeconds = null;
            versions = null;
            
            if ((keys == null) || (keys.Length == 0))
            {
                return null;
            }

            uint[] retVals = new uint[keys.Length];
            validSeconds = new uint[keys.Length];
            versions = new uint[keys.Length];
            values = new byte[keys.Length][];

            // If the client has requested that all acceleration queries fail,
            // then don't even bother with the real query.
            if (XbancMiss.HandleBehaviorInjectionQuery(retVals))
            {
                return retVals;
            }

            AccelerationContext context = new AccelerationContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                // assume failure for each key until proven otherwise.
                retVals[iKey] = HResult.E_ABORT;
                
                if (!ValidateKey(keys[iKey]))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                    continue;
                }
                
                AccelerationQueryRequest request = new AccelerationQueryRequest();
                request.rgbKey = keys[iKey];
                context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
            }

            _cluster.SendContext(context);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (context._wtObjects[iKey] == null)
                {
                    // we never sent this key to acceleration.  it likely has a prior success/error code from above.
                    continue;
                }
                else if (context._wtObjects[iKey]._response == null)
                {
                    // we got nothing back from acceleration.
                    retVals[iKey] = HResult.E_ABORT;
                }
                else
                {
                    try
                    {
                        // parse the response.
                        AccelerationQueryResponse response = new AccelerationQueryResponse();
                        response.ReadBytes(context._wtObjects[iKey]._response);

                        values[iKey] = response.rgbValue;
                        validSeconds[iKey] = response.dwValidSeconds;
                        versions[iKey] = response.dwVersion;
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
            if (keys == null)
            {
                return null;
            }
            
            // Insert is now identical to SetData with version = 0.
            uint[] versions = new uint[keys.Length];
            return SetData(keys, values, absoluteExpiries, slidingExpiries, versions);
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

            AccelerationContext context = new AccelerationContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (!ValidateKey(keys[iKey]))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                }
                else
                {
                    AccelerationRemoveRequest request = new AccelerationRemoveRequest();
                    request.rgbKey = keys[iKey];
                    request.fMatchExact = true;
                    context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
                }
            }

            _cluster.SendContext(context);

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
                        AccelerationRemoveResponse response = new AccelerationRemoveResponse();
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
            uint cServers = _cluster.GetNumServers();
            AccelerationRemoveRequest[] requests = new AccelerationRemoveRequest[cServers];            
            for (uint iServer = 0; iServer < cServers; iServer++)
            {
                requests[iServer] = new AccelerationRemoveRequest();
                requests[iServer].rgbKey = key;
                requests[iServer].fMatchExact = false;
            }

            try
            {
                // we treat these sends as fire and forget.
                _cluster.SendToAllServers(requests);
                return HResult.S_OK;
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_REMOVE_FAILED, e, "Acceleration.Remove() caught exception");

                return HResult.E_ABORT;
            }
        }


        // old (protocol version 1 style) SetData API assumes always overwrite.  we translate that to pass
        // AccelerationDefs.ACCELERATION_SET_DATA_VERSION_OVERWRITE as the version.
        public uint SetData(byte[] key, byte[] value)
        {
            uint[] retVals = SetData(new byte[][]{key}, new byte[][]{value}, new uint[]{0}, new uint[]{0}, new uint[]{AccelerationDefs.ACCELERATION_SET_DATA_VERSION_OVERWRITE});
            return retVals[0];
        }
        public uint SetData(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds)
        {
            uint[] retVals = SetData(new byte[][]{key}, new byte[][]{value}, new uint[]{absoluteSeconds}, new uint[]{slidingSeconds}, new uint[]{AccelerationDefs.ACCELERATION_SET_DATA_VERSION_OVERWRITE});
            return retVals[0];
        }
        public uint[] SetData(byte[][] keys, byte[][] values, uint[] absoluteExpiries, uint[] slidingExpiries)
        {
            if (keys == null)
            {
                return null;
            }
            
            uint[] versions = new uint[keys.Length];
            for (int iKey = 0; iKey < keys.Length; iKey++)
            {
                versions[iKey] = AccelerationDefs.ACCELERATION_SET_DATA_VERSION_OVERWRITE;
            }
            return SetData(keys, values, absoluteExpiries, slidingExpiries, versions);
        }

        // new (protocol version 2) SetData API requires a version to write.  E_ACCESSDENIED is returned if any existing value
        // does not match the specified version.  a successful write will internally increment the version.
        public uint SetData(byte[] key, byte[] value, ref uint version)
        {
            uint[] versions = new uint[]{version};
            uint[] retVals = SetData(new byte[][]{key}, new byte[][]{value}, new uint[]{0}, new uint[]{0}, versions);
            version = versions[0];
            return retVals[0];
        }

        public uint SetData(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds, ref uint version)
        {
            uint[] versions = new uint[]{version};
            uint[] retVals = SetData(new byte[][]{key}, new byte[][]{value}, new uint[]{absoluteSeconds}, new uint[]{slidingSeconds}, versions);
            version = versions[0];
            return retVals[0];
        }

        public uint[] SetData(byte[][] keys, byte[][] values, uint[] absoluteExpiries, uint[] slidingExpiries, uint[] versions)
        {
            if ((keys == null) || (values == null) || (absoluteExpiries == null) || (slidingExpiries == null) || (versions == null) ||
                (keys.Length == 0) || (values.Length != keys.Length) || (absoluteExpiries.Length != keys.Length) ||(slidingExpiries.Length != keys.Length) || (versions.Length != keys.Length))
            {
                return null;
            }

            uint[] retVals = new uint[keys.Length];

            AccelerationContext context = new AccelerationContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (!ValidateKey(keys[iKey]) || !ValidateValue(values[iKey]))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                }
                else
                {
                    AccelerationSetDataRequest request = new AccelerationSetDataRequest();
                    request.rgbKey = keys[iKey];
                    request.rgbValue = values[iKey];
                    request.dwAbsoluteSeconds = absoluteExpiries[iKey];
                    request.dwSlidingSeconds = slidingExpiries[iKey];
                    request.dwVersion = versions[iKey];
                    context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
                }
            }

            _cluster.SendContext(context);
            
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
                        AccelerationSetDataResponse response = new AccelerationSetDataResponse();
                        response.ReadBytes(context._wtObjects[iKey]._response);

                        retVals[iKey] = response.hr;
                        versions[iKey] = response.dwVersion;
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
            return Increment(key, amount, AccelerationDefs.ACCELERATION_INCREMENT_HALFLIFE_INFINITE, 0, 0, out result);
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
                halfLives[iKey] = AccelerationDefs.ACCELERATION_INCREMENT_HALFLIFE_INFINITE;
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

            AccelerationContext context = new AccelerationContext(keys.Length);

            for (uint iKey = 0; iKey < keys.Length; iKey++)
            {
                if (!ValidateKey(keys[iKey]) || (halfLives[iKey] == 0))
                {
                    retVals[iKey] = HResult.E_INVALIDARG;
                }
                else
                {
                    AccelerationIncrementRequest request = new AccelerationIncrementRequest();
                    request.rgbKey = keys[iKey];
                    request.qwIncrementAmount = amounts[iKey];
                    request.dwHalfLifeSeconds = halfLives[iKey];
                    request.dwAbsoluteSeconds = absoluteExpiries[iKey];
                    request.dwSlidingSeconds = slidingExpiries[iKey];
                    context.AddRequest(iKey, HashKeyToBucket(keys[iKey]), request);
                }
            }

            _cluster.SendContext(context);
            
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
                        AccelerationIncrementResponse response = new AccelerationIncrementResponse();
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
            uint cServers = _cluster.GetNumServers();
            AccelerationRemoveRequest[] requests = new AccelerationRemoveRequest[cServers];            
            for (uint iServer = 0; iServer < cServers; iServer++)
            {
                requests[iServer] = new AccelerationRemoveRequest();
                requests[iServer].rgbKey = System.Text.Encoding.ASCII.GetBytes("Health");
                requests[iServer].fMatchExact = true;
            }

            uint[] hrs = _cluster.SendToAllServers(requests, true);

            return hrs;
        }

        public static void ChangeSetting(object sender, SettingChangeEventArgs e)
        {
        }

    }

    internal class AccelerationContext
    {
        public AccelerationWaitTableObject[] _wtObjects;
        public int _keysRemaining;
        public ManualResetEvent _event = null;

        public AccelerationContext(int numRequests)
        {
            _keysRemaining = 0;
            _wtObjects = new AccelerationWaitTableObject[numRequests];
            _event = new ManualResetEvent(false);
        }

        public void AddRequest(uint keyIndex, uint bucket, AccelerationMessageHeader request)
        {
            _wtObjects[keyIndex] = new AccelerationWaitTableObject(this, keyIndex, bucket, request);
            _keysRemaining++;
        }
    }

    internal class AccelerationWaitTableObject
    {
        public AccelerationContext _context;
        public AccelerationMessageHeader _request;
        public byte[] _response;
        public uint _keyIndex;
        public uint _seqnum;
        public uint _bucket;

        public XomRequestTimeElapsed _waitTime;

        public AccelerationWaitTableObject(AccelerationContext context, uint keyIndex, uint bucket, AccelerationMessageHeader request)
        {
            _context = context;
            _keyIndex = keyIndex;
            _bucket = bucket;
            _request = request;
            _seqnum = 0;
        }
    }

    // singleton class for each cluster
    internal class AccelerationConnectionCluster
    {
        internal const int LOCK_TIMEOUT = 30000;
        internal const int REPLY_TIMEOUT = 3000;

        private static Hashtable _htClusters = null;

        private string _iface = null;
        public string InterfaceName
        {
            get
            {
                return _iface;
            }
        }

        // an array of InhConnection objects, use
        // GetInhConnection to access it.
        private ReaderWriterLock _rwlConnections = null;
        private int[] _bucketMap = null;
        private AccelerationConnection[] _connections = null;

        // fast fail
        internal FastFailHelper _fastFailHelper = null;
        internal string _timeoutSetting = null;

        // notification callbacks
        internal Acceleration.AccelerationNotificationHandler _notificationCallback = null;
        internal Acceleration.AccelerationNotificationFailureHandler _failureCallback = null;

        static AccelerationConnectionCluster()
        {
            // setup config change handlers.
            Config.InterfaceBucketChange += new InterfaceBucketChangeEventHandler(AccelerationConnectionCluster.ChangeBucketMap);
            Config.ServerListChange += new ServerListChangeEventHandler(AccelerationConnectionCluster.ChangeServerList);

            _htClusters = new Hashtable();
        }

        internal AccelerationConnectionCluster(string iface)
        {
            _iface = iface;

            // create a fast fail helper.
            _fastFailHelper = GetFastFailHelper(iface);
            _timeoutSetting = GetTimeoutSetting(iface);

            // create reader/writer lock for static connection management.
            _rwlConnections = new ReaderWriterLock();

            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                LockCookie lc = _rwlConnections.UpgradeToWriterLock(LOCK_TIMEOUT);
                try
                {
                    // first get the servers.
                    string[] serverList = Config.GetServerListByInterface(iface);
                    _connections = new AccelerationConnection[serverList.Length];

                    for (int iServer = 0; iServer < _connections.Length; iServer++)
                    {
                        IInterfaceInfo ifaceinfo = Config.GetInterface(serverList[iServer], iface);

                        // create the new InhConnection object
                        Xom.Trace(XomAreaName.AccelerationProxy, 
                            LogLevel.L_NORMAL,
                            "AccelerationConnection.InitConnections: creating new InhConnection to Inh server "
                            + iServer.ToString()
                            + ", IP address "
                            + ifaceinfo.IPAddressString);
                        
                        _connections[iServer] = new AccelerationConnection(ifaceinfo, serverList[iServer], this);
                    }
                    
                    // now we have to make the bucket map. 
                    uint numBuckets = Config.GetBucketCount(iface);
                    _bucketMap = new int[numBuckets];
                   
                    for (int iBucket = 0; iBucket < numBuckets; iBucket++)
                    {
                        _bucketMap[iBucket] = -1;
                        
                        IBucketServer b = Config.GetBucketServer(iface, (uint)iBucket);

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
                            Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_BUCKET_MAP_FAILED, "Could not map bucket " + iBucket.ToString() + "to server " + b.CurrentServerName);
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

        public static AccelerationConnectionCluster FindCluster(string iface)
        {
            lock (_htClusters.SyncRoot)
            {
                return (AccelerationConnectionCluster)_htClusters[iface];
            }
        }

        public static AccelerationConnectionCluster BuildCluster(string iface)
        {
            lock (_htClusters.SyncRoot)
            {
                AccelerationConnectionCluster cluster = FindCluster(iface);
                if (cluster == null)
                {
                    cluster = new AccelerationConnectionCluster(iface);
                    _htClusters[iface] = cluster;
                }

                return cluster;
            }
        }

        public static void ChangeBucketMap(object sender, InterfaceBucketChangeEventArgs e)
        {
            AccelerationConnectionCluster cluster = FindCluster(e.Interface);
            if (cluster == null)
            {
                // we're only concerned with acceleration's buckets.
                return;
            }
            
            if (0 == String.Compare(e.ValueNew.CurrentServerName, e.ValueOld.CurrentServerName, StringComparison.OrdinalIgnoreCase))
            {
                // no change that we care about.
                return;
            }
            
            bool fChanged = false;

            cluster._rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                LockCookie lc = cluster._rwlConnections.UpgradeToWriterLock(LOCK_TIMEOUT);
                try
                {            
                    for (int iServer = 0; iServer < cluster._connections.Length; iServer++)
                    {
                        if (0 == String.Compare(e.ValueNew.CurrentServerName, cluster._connections[iServer].GetServerName(), StringComparison.OrdinalIgnoreCase))
                        {
                            cluster._bucketMap[e.Bucket] = iServer;
                            fChanged = true;
                            break;
                        }
                    }
                }
                finally
                {
                    cluster._rwlConnections.DowngradeFromWriterLock(ref lc);
                }
            }
            finally
            {
                cluster._rwlConnections.ReleaseReaderLock();
            }

            if (!fChanged)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.ACCELERATION_PROXY_BUCKET_CHANGE_FAILED, "AccelerationConnection::ChangeBucketMap() could not find a connection to server " + e.ValueNew.CurrentServerName);
            }
        }

        public static void ChangeServerList(object sender, ServerListChangeEventArgs e)
        {
            AccelerationConnectionCluster cluster = FindCluster(e.Interface);
            if (cluster == null)
            {
                // we're only concerned with acceleration's servers.
                return;
            }

            cluster._rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                // build a translation map for the indices.
                int[] iIndexMap = new int[cluster._connections.Length];

                for (int iOldServer = 0; iOldServer < cluster._connections.Length; iOldServer++)
                {
                    iIndexMap[iOldServer] = -1;
                    for (int iNewServer = 0; iNewServer < e.ValueNew.Length; iNewServer++)
                    {
                        if (0 == String.Compare(cluster._connections[iOldServer].GetServerName(), e.ValueNew[iNewServer], StringComparison.OrdinalIgnoreCase))
                        {
                            iIndexMap[iOldServer] = iNewServer;
                        }
                    }
                }

                LockCookie lc = cluster._rwlConnections.UpgradeToWriterLock(LOCK_TIMEOUT);
                try
                {
                    // make a new connection list and copy over any old connections that still remain.
                    AccelerationConnection[] newConnections = new AccelerationConnection[e.ValueNew.Length];
                    for (int iOldServer = 0; iOldServer < cluster._connections.Length; iOldServer++)
                    {
                        if (iIndexMap[iOldServer] == -1)
                        {
                            // not in the map -- we dont need this one anymore.
                            cluster._connections[iOldServer].Shutdown(false);
                        }
                        else
                        {
                            newConnections[iIndexMap[iOldServer]] = cluster._connections[iOldServer];
                        }                

                        cluster._connections[iOldServer] = null;
                    }

                    // make new connections
                    for (int iNewServer = 0; iNewServer < newConnections.Length; iNewServer++)
                    {
                        if (newConnections[iNewServer] == null)
                        {
                            IInterfaceInfo ifaceinfo = Config.GetInterface(e.ValueNew[iNewServer], cluster._iface);

                            // create the new InhConnection object
                            Xom.Trace(XomAreaName.AccelerationProxy,
                                LogLevel.L_NORMAL,
                                "AccelerationConnection.ChangeServerList: creating new InhConnection to Inh server "
                                + iNewServer.ToString()
                                + ", IP address "
                                + ifaceinfo.IPAddressString);
                            
                            newConnections[iNewServer] = new AccelerationConnection(ifaceinfo, e.ValueNew[iNewServer], cluster);
                        }
                    }

                    // switch to the new connection list
                    cluster._connections = newConnections;

                    // rearrange the bucket map
                    for (int iBucket = 0; iBucket < cluster._bucketMap.Length; iBucket++)
                    {
                        cluster._bucketMap[iBucket] = iIndexMap[cluster._bucketMap[iBucket]];
                        if (cluster._bucketMap[iBucket] == -1)
                        {
                            Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_SERVER_CHANGE_FAILED, "Could not map bucket " + iBucket.ToString() + "to server.  Check config for consistency.");
                        }
                    }
                }
                finally
                {
                    cluster._rwlConnections.DowngradeFromWriterLock(ref lc);
                }
            }
            finally
            {
                cluster._rwlConnections.ReleaseReaderLock();
            }
        }

        public uint GetNumBuckets()
        {
            uint cBuckets = 0;
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            cBuckets = (uint)_bucketMap.Length;
            _rwlConnections.ReleaseReaderLock();
            return cBuckets;
        }

        public uint GetNumServers()
        {
            uint cServers = 0;
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            cServers = (uint)_connections.Length;
            _rwlConnections.ReleaseReaderLock();
            return cServers;
        }

        public AccelerationConnection GetInhConnection(uint bucketNum)
        {
            AccelerationConnection xbcRet = null;
            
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

        public void RegisterNotificationHandler(Acceleration.AccelerationNotificationHandler notificationCallback)
        {
            _notificationCallback += notificationCallback;
        }

        public void RegisterNotificationFailureHandler(Acceleration.AccelerationNotificationFailureHandler failureCallback)
        {
            _failureCallback += failureCallback;
        }

        public void UnregisterHandlers()
        {
            _notificationCallback = null;
            _failureCallback = null;
        }

        public void ShutdownAll()
        {
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                LockCookie lc = _rwlConnections.UpgradeToWriterLock(LOCK_TIMEOUT);
                try
                {
                    Xom.Trace(XomAreaName.AccelerationProxy, LogLevel.L_NORMAL, "AccelerationConnection.ShutdownAll: called");
                    foreach (AccelerationConnection inhConnection in _connections)
                    {
                        inhConnection.Shutdown(true);
                    }
                    Xom.Trace(XomAreaName.AccelerationProxy, LogLevel.L_NORMAL, "AccelerationConnection.ShutdownAll: complete");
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

        public void SendToAllServers(AccelerationMessageHeader[] requests)
        {
            SendToAllServers(requests, false);
        }
        
        public uint[] SendToAllServers(AccelerationMessageHeader[] requests, bool fWait)
        {
            int timeout = REPLY_TIMEOUT;
            uint[] retVals = null;
            
            _rwlConnections.AcquireReaderLock(LOCK_TIMEOUT);
            try
            {
                // need a copy per server.
                if (requests.Length != _connections.Length)
                {
                    throw new ApplicationException( "AccelerationConnection.SendToAllServers(): incorrect number of servers specified.  This should only happen during an Acceleration INH server list change.");
                }
                
                AccelerationContext context = new AccelerationContext(_connections.Length);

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
                            retVals[iResponse] = HResult.E_ABORT;
                        }
                        else
                        {
                            try
                            {
                                // parse the response.
                                AccelerationEmptyResponse response = new AccelerationEmptyResponse();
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

        public void SendContext(AccelerationContext context)
        {
            int timeout = REPLY_TIMEOUT;
            try
            {
                timeout = Config.GetIntSetting(_timeoutSetting);
                if (timeout == 0)
                {
                    // this means acceleration is disabled.  dont bother trying to send anything.
                    return;
                }
            }
            catch (Exception)
            {
                // eat this is if the setting doesnt exist.
            }
            
            for (uint iKey = 0; iKey < context._wtObjects.Length; iKey++)
            {
                if (context._wtObjects[iKey] != null)
                {
                    AccelerationConnection xbc = GetInhConnection(context._wtObjects[iKey]._bucket);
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
                        AccelerationConnection xbc = GetInhConnection(context._wtObjects[iKey]._bucket);
                        xbc.TimeoutWaitTableObject(context._wtObjects[iKey]);
                    }
                }
            }
        }



        internal static string GetTimeoutSetting(string iface)
        {
            switch (iface.ToLower())
            {
                case "notificationcache":
                    return Setting.NotificationCache_replyTimeout;
                    
                case "presencecache":
                    return Setting.PresenceCache_replyTimeout;
                    
                case "profilecache":
                    return Setting.ProfileCache_replyTimeout;
                    
                case "acceleration":
                    return Setting.acceleration_replyTimeout;
            }

            throw new ApplicationException("Unknown acceleration cluster interface: " + iface);
        }

        internal static FastFailHelper GetFastFailHelper(string iface)
        {
            switch (iface.ToLower())
            {
                case "notificationcache":
                    return new FastFailHelper(
                        Setting.NotificationCache_fastFailTimeoutThresholdCount, 
                        Setting.NotificationCache_fastFailTimeoutTimespanSeconds, 
                        Setting.NotificationCache_fastFailBlockIntervalSeconds);
                    
                case "presencecache":
                    return new FastFailHelper(
                        Setting.PresenceCache_fastFailTimeoutThresholdCount, 
                        Setting.PresenceCache_fastFailTimeoutTimespanSeconds, 
                        Setting.PresenceCache_fastFailBlockIntervalSeconds);
                    
                case "profilecache":
                    return new FastFailHelper(
                        Setting.ProfileCache_fastFailTimeoutThresholdCount, 
                        Setting.ProfileCache_fastFailTimeoutTimespanSeconds, 
                        Setting.ProfileCache_fastFailBlockIntervalSeconds);
                    
                case "acceleration":
                    return new FastFailHelper(
                        Setting.acceleration_fastFailTimeoutThresholdCount, 
                        Setting.acceleration_fastFailTimeoutTimespanSeconds, 
                        Setting.acceleration_fastFailBlockIntervalSeconds);
            }

            throw new ApplicationException("Unknown acceleration cluster interface: " + iface);
        }
    }

    internal class AccelerationConnection
    {
        internal const int SEND_QUEUE_TIMEOUT = 1000;

        private Socket _socket;
        private IInterfaceInfo _interfaceInfo;
        private string _serverName;
        private int _seqNum = 1;

        private AccelerationConnectionCluster _cluster;

        // asynch send stuff
        private bool _shutdown;
        private LockFreeQueue<AccelerationWaitTableObject> _sendQueue;
        private AutoResetEvent _sendQueueEvent;
        private Hashtable _waitTable;
        private XboxLiveThread _sendThread;
        private XboxLiveThread _receiveThread;

        // perf counter instance specific to this connection
        private AccelerationConnectionCounters _instanceCounters;

        private XboxLiveThread _notificationThread;
        private uint _lastChangeID = 0;
        
        public string GetServerName()
        {
            return _serverName;
        }

        public AccelerationConnection(IInterfaceInfo interfaceInfo, string serverName, AccelerationConnectionCluster cluster)
        {
            _cluster = cluster;
            
            // This contains the IP:port info we need to connect to the
            // INH server.
            _interfaceInfo = interfaceInfo;

            // we use the server name to match connections to buckets.
            _serverName = serverName;

            // Get a perf counter instance for this particular connection
            string instanceString = Config.ComponentName + " -> " + _interfaceInfo.Interface + " : " + _interfaceInfo.IPAddressString;
            _instanceCounters = AccelerationConnectionCounters.Total[instanceString];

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
            _sendQueue = new LockFreeQueue<AccelerationWaitTableObject>(false);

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

            // setup the notification poll thread.
            _notificationThread = new XboxLiveThread(new ThreadStart(this.PollForNotifications));
            _notificationThread.IsBackground = true;
            _notificationThread.Start();

            Xom.Trace(XomAreaName.AccelerationProxy,
                LogLevel.L_NORMAL,
                "AccelerationConnection.ctor: AccelerationConnection creation successful for "
                + _interfaceInfo.IPAddressString);
        }

        public void Shutdown()
        {
            Shutdown(true);
        }
        public void Shutdown(bool fWait)
        {
            Xom.Trace(XomAreaName.AccelerationProxy, LogLevel.L_NORMAL,
                "Acceleration.Shutdown: Shutdown called for InhConnection to "
                + _interfaceInfo.IPAddressString);

            // set the shutdown flag, which will tell the send and receive
            // threads to begin shutting down
            _shutdown = true;

            if (fWait)
            {
                // wait for the send and receive threads to shutdown
                _sendThread.Join();
                _receiveThread.Join();
                _notificationThread.Join();
            }

            Xom.Trace(XomAreaName.AccelerationProxy, LogLevel.L_LOW,
                "Acceleration.Shutdown: InhConnection successfully shutdown for  "
                + _interfaceInfo.IPAddressString);
        }

        public bool IsValidConnection()
        {
            return (_socket != null && _socket.Connected);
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
                AccelerationConnectionCounters.Total.ConnectionAttempts.Increment();
                
                // create a new socket
                Xom.Trace(XomAreaName.AccelerationProxy, LogLevel.L_NORMAL,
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
                Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_CONNECT_FAILED, "Could not establish socket to " + _serverName + ".  The server is probably not running yet.\r\n" + se.ToString());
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
                        int maxSize = (int)AccelerationDefs.ACCELERATION_MAX_PACKET_SIZE;
                        
                        if (cbStart > 0)
                        {
                            // this isnt the first packet.  make a continuation header to send first.
                            AccelerationMessageHeader header = new AccelerationMessageHeader(ACCELERATION_MSG_TYPES.XBMSG_CONTINUATION_REQ);

                            // the header contribuites to the packet size.
                            maxSize -= header.Size();
                            
                            header.dwMsgLen = (cbLeft > maxSize) ? AccelerationDefs.ACCELERATION_MAX_PACKET_SIZE : (uint)(cbLeft + header.Size());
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
                    Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_SEND_FAILED, se, "Unexpected exception caught." + (fRetry ? " Will attempt 1 retry." : ""));
                    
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
                    return ReceiveAccelerationMessage(_socket);
                }
                catch(Exception e)
                {
                    Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_RECEIVE_FAILED, e, "Unexpected exception caught");
                }
            }
            
            Disconnect();
            return null;
        }

        protected uint GetNextSequenceNumber()
        {
            return (uint)Interlocked.Increment(ref _seqNum);
        }

        public bool SendToServer(AccelerationWaitTableObject wto)
        {
            // check fast fail first.
            if (_cluster._fastFailHelper.InFastFailState(_interfaceInfo.IPAddressString))
            {
                return false;
            }
            
            _instanceCounters.RequestRate.Increment();
            AccelerationConnectionCounters.Total.RequestRate.Increment();
            wto._waitTime = new XomRequestTimeElapsed();

            wto._seqnum = GetNextSequenceNumber();
            wto._request.dwSeqNum = wto._seqnum;
            _sendQueue.Enqueue(wto);
            _sendQueueEvent.Set();

            _instanceCounters.EnqueueRate.Increment();
            _instanceCounters.QueueSize.Increment();
            AccelerationConnectionCounters.Total.EnqueueRate.Increment();
            AccelerationConnectionCounters.Total.QueueSize.Increment();

            return true;
        }

        public void TimeoutWaitTableObject(AccelerationWaitTableObject wto)
        {
            // timed out waiting for a response.  remove it from the wait table.
            AccelerationWaitTableObject wtoRemoved;
            lock (_waitTable.SyncRoot)
            {
                wtoRemoved = (AccelerationWaitTableObject)_waitTable[wto._seqnum];
                _waitTable.Remove(wto._seqnum);
            }
            if (wtoRemoved != null)
            {
                _instanceCounters.WaitTableSize.Decrement();
                AccelerationConnectionCounters.Total.WaitTableSize.Decrement();
                _instanceCounters.ConcurrentRequests.Decrement();
                AccelerationConnectionCounters.Total.ConcurrentRequests.Decrement();
            }

            // report failure to fail fast.
            _cluster._fastFailHelper.ReportFailure(_interfaceInfo.IPAddressString, "Timed out.");

            _instanceCounters.RequestTimeAvg.IncrementBy(wto._waitTime.TimeElapsed);
            _instanceCounters.RequestTimeAvgBase.Increment();
            AccelerationConnectionCounters.Total.RequestTimeAvg.IncrementBy(wto._waitTime.TimeElapsed);
            AccelerationConnectionCounters.Total.RequestTimeAvgBase.Increment();
        }            

        public void DrainSendQueue()
        {
            // loop until queue is empty
            while (true)
            {
                AccelerationWaitTableObject wto = (AccelerationWaitTableObject)_sendQueue.Dequeue();
                if (wto != null)
                {
                    bool fSent = false;
                    // queue is syncronized
                    try
                    {                        
                        // update the queue wait perf counters
                        long elapsed = wto._waitTime.TimeElapsed;
                        AccelerationConnectionCounters.Total.QueueWaitTimeAvg.IncrementBy(elapsed);
                        AccelerationConnectionCounters.Total.QueueWaitTimeAvgBase.Increment();
                        _instanceCounters.QueueWaitTimeAvg.IncrementBy(elapsed);
                        _instanceCounters.QueueWaitTimeAvgBase.Increment();

                        AccelerationConnectionCounters.Total.QueueSize.Decrement();
                        _instanceCounters.QueueSize.Decrement();

                        _instanceCounters.ConcurrentRequests.Increment();
                        AccelerationConnectionCounters.Total.ConcurrentRequests.Increment();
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
                        AccelerationConnectionCounters.Total.WaitTableSize.Increment();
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
                            AccelerationConnectionCounters.Total.ConcurrentRequests.Decrement();
                            
                            // removes the item from the wait table, regardless of if it's there or not.
                            AccelerationWaitTableObject wtoRemoved;
                            lock (_waitTable.SyncRoot)
                            {
                                wtoRemoved = (AccelerationWaitTableObject)_waitTable[wto._seqnum];
                                _waitTable.Remove(wto._seqnum);
                            }
                            if (wtoRemoved != null)
                            {
                                _instanceCounters.WaitTableSize.Decrement();
                                AccelerationConnectionCounters.Total.WaitTableSize.Decrement();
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
                            Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_SEND_FAILED, e, 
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
                AccelerationMessageHeader response = new AccelerationMessageHeader();
                response.ReadBytes(rgbResp);

                // find the matching Context in the wait table.
                AccelerationWaitTableObject wto;
                lock (_waitTable.SyncRoot)
                {
                    wto = (AccelerationWaitTableObject)_waitTable[response.dwSeqNum];
                    _waitTable.Remove(response.dwSeqNum);
                }

                if (wto == null)
                {
                    // this is expected for contexts that werent waiting (e.g. multi-server remove requests).  do nothing.
                }
                else
                {
                    _instanceCounters.ConcurrentRequests.Decrement();
                    AccelerationConnectionCounters.Total.ConcurrentRequests.Decrement();

                    wto._response = rgbResp;

                    // Update perf counters
                    long elapsed = wto._waitTime.TimeElapsed;
                    AccelerationConnectionCounters.Total.WaitTableSize.Decrement();
                    AccelerationConnectionCounters.Total.WaitTableWaitTimeAvg.IncrementBy(elapsed);
                    AccelerationConnectionCounters.Total.WaitTableWaitTimeAvgBase.Increment();
                    _instanceCounters.WaitTableSize.Decrement();
                    _instanceCounters.WaitTableWaitTimeAvg.IncrementBy(elapsed);
                    _instanceCounters.WaitTableWaitTimeAvgBase.Increment();
                    
                    _cluster._fastFailHelper.ReportSuccess(_interfaceInfo.IPAddressString);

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
                        Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_RECEIVE_FAILED, e,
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

        public void PollForNotifications()
        {
            // dedicated socket for changelist requests.  this avoids having the changelist request block behind other
            // pending requests.  this is important because we expect notifications to result in reciprocal calls to query
            // the data for changed keys.  we dont want to wait for all of those queries to complete before learning
            // of any further changes.
            Socket sock = null;
            
            while (!_shutdown)
            {
                try
                {
                    Thread.Sleep(Config.GetIntSetting(Setting.acceleration_notificationPollInterval));
                    
                    if ((_cluster._notificationCallback == null) && (_cluster._failureCallback == null))
                    {
                        // nobody's listening.
                        goto lDone;
                    }

                    if (sock == null)
                    {
                        sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                        // connect to the specified INH server
                        IPEndPoint ipEndPoint = new IPEndPoint(_interfaceInfo.IPAddress, _interfaceInfo.Port);
                        sock.Connect(ipEndPoint);

                        sock.ReceiveTimeout = 2 * Config.GetIntSetting(Setting.acceleration_notificationPollInterval);
                    }
                    
                    int timeout = AccelerationConnectionCluster.REPLY_TIMEOUT;
                    try
                    {
                        timeout = Config.GetIntSetting(_cluster._timeoutSetting);
                        if (timeout == 0)
                        {
                            // this means acceleration is disabled.  dont bother trying to send anything.
                            goto lDone;
                        }
                    }
                    catch (Exception)
                    {
                        // eat this is if the setting doesnt exist.
                    }
                    
                    uint hr = HResult.E_ABORT;
                        
                    AccelerationChangelistRequest request = new AccelerationChangelistRequest();
                    request.dwChangeID = _lastChangeID;

                    // send the changelist request
                    sock.Send((byte[])request);
                    byte[] rgbResponse = ReceiveAccelerationMessage(sock);

                    // here we should have a changelist response.
                    AccelerationChangelistResponse response = new AccelerationChangelistResponse();
                    try
                    {
                        // parse the response.
                        response.ReadBytes(rgbResponse);
                        hr = response.hr;
                    }
                    catch (Exception e)
                    {
                        hr = Acceleration.GetExtendedError(e, rgbResponse);
                    }

                    if (HResult.Failed(hr))
                    {
                        // arrgh?
                        goto lDone;
                    }

                    if (hr == HResult.S_FALSE)
                    {
                        // we dropped some notifications.  fire the failure callback.
                        if (_cluster._failureCallback != null)
                        {
                            try
                            {
                                _cluster._failureCallback();
                            }
                            catch (Exception e)
                            {
                                Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_CALLBACK_EXCEPTION, e,
                                    "PollForNotifications() caught exception in failure callback"
                                );
                            }
                        }
                    }

                    // update the change id.
                    _lastChangeID = response.dwNewChangeID;

                    if (response.dwNumChanges == 0)
                    {
                        // no changes.
                        goto lDone;
                    }

                    // build the key list.
                    byte[][] rgKeys = new byte[response.dwNumChanges][];
                    for (int iKey = 0; iKey < rgKeys.Length; iKey++)
                    {
                        rgKeys[iKey] = response.rgChanges[iKey].rgbKey;
                    }

                    // call the notification callback
                    if (_cluster._notificationCallback != null)
                    {
                        try
                        {
                            _cluster._notificationCallback(rgKeys);
                        }
                        catch (Exception e)
                        {
                            Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_CALLBACK_EXCEPTION, e, "PollForNotifications() caught exception in notification callback");
                        }
                    }
                    
                lDone:

                    continue;
                }
                catch (Exception e)
                {
                    // reconnect after any socket error.
                    if ((e is SocketException) || (sock == null) || !sock.Connected)
                    {
                        sock = null;
                    }

                    // we don't want an exception to cause this thread to
                    // terminate, so we catch it, log it, and move along
                    try
                    {
                        Xom.NtEvent(XEvent.Id.ACCELERATION_PROXY_RECEIVE_FAILED, e,
                            "Unexpected Exception thrown in PollForNotifications for InhConnection to {0}.",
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


        public byte[] ReceiveAccelerationMessage(Socket sock)
        {
            // buffer to receive header.
            byte[] headerBuf = new byte[AccelerationDefs.ACCELERATION_MESSAGE_HEADER_SIZE];

            int cTotalBytes = 0;
            while (cTotalBytes < headerBuf.Length)
            {
                int cBytes = sock.Receive(headerBuf, cTotalBytes, headerBuf.Length - cTotalBytes, SocketFlags.None);
                if (cBytes == 0)
                {
                    throw new ApplicationException( "AccelerationConnection.ReceiveAccelerationMessage(): Received 0 bytes");
                }
                else
                {
                    cTotalBytes += cBytes;
                }
            }

            AccelerationMessageHeader msgHeader = new AccelerationMessageHeader();
            msgHeader.ReadBytes(headerBuf);

            // basic checks on header
            if (msgHeader.dwProtocolVersion != AccelerationDefs.ACCELERATION_PROTOCOL_VERSION_CURRENT)
            {
                throw new ApplicationException( "AccelerationConnection.ReceiveAccelerationMessage(): Protocol Mismatch.  protocol received = " + msgHeader.dwProtocolVersion);
            }
            if ((msgHeader.dwMsgType < (uint)ACCELERATION_MSG_TYPES.XBMSG_MIN_RESP) ||
                (msgHeader.dwMsgType > (uint)ACCELERATION_MSG_TYPES.XBMSG_MAX_RESP))
            {
                throw new ApplicationException( "AccelerationConnection.ReceiveAccelerationMessage(): Unknown response type: " + msgHeader.dwMsgType);
            }
            
            // make a new buffer for header + data
            byte[] buf = new byte[msgHeader.dwMsgLen];

            // copy the header
            System.Buffer.BlockCopy(headerBuf, 0, buf, 0, headerBuf.Length);
            
            while (cTotalBytes < buf.Length)
            {
                int cBytes = sock.Receive(buf, cTotalBytes, buf.Length - cTotalBytes, SocketFlags.None);
                if (cBytes == 0)
                {
                    throw new ApplicationException( "AccelerationConnection.ReceiveAccelerationMessage(): Received 0 bytes");
                }
                else
                {
                    cTotalBytes += cBytes;
                }
            }

            return buf;
        }

    }
    
    [XomPerformanceCounterCategoryAttr( "Acceleration Proxy", "XBox Live Acceleration Service Proxy: Connections to Acceleration INH Servers", true )]
    public class AccelerationConnectionCounters : XomPerformanceCounterCategory
    {
        public virtual AccelerationConnectionCounters this[string instanceName]
        {
            get
            {
                return (AccelerationConnectionCounters) GetInstance(instanceName);
            }
        }

        static public AccelerationConnectionCounters Total = new AccelerationConnectionCounters();

        public AccelerationConnectionCounters() : base()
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

