using System;
using System.Net;
using System.Collections;
using System.Collections.Generic;
using Microsoft.Data.Caching;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.common.service;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.XConnSrv.FakeMC
{
    public abstract class PresenceCacheBase
    {
        public abstract byte[] Get(string key);
        public abstract void Set(string key, byte[] data);
    }
    public class FakeMemCache : PresenceCacheBase
    {

        #region Events

        public enum FMC_DataChanges
        {
            FMC_Add,
            FMC_Delete,
            FMC_Update
        }

        public class DataChangeEventArgs : EventArgs
        {
            public DataChangeEventArgs(FMC_DataChanges changeType, string key, byte[] data)
            {
                _changeType = changeType;
                _key = key;
                _data = data;
            }
            public FMC_DataChanges ChangeType
            {
                get
                {
                    return _changeType;
                }
            }

            public string Key
            {
                get
                {
                    return _key;
                }
            }

            public byte[] Data
            {
                get
                {
                    return _data;
                }
            }

            private readonly FMC_DataChanges _changeType;
            private readonly string _key;
            private readonly byte[] _data;
        }

        public event DataChangeEventHandler DataChanged;
        public delegate void DataChangeEventHandler(object oSender, DataChangeEventArgs oArgs);
        #endregion


        public Dictionary<string, byte[]> _cache = new Dictionary<string, byte[]>();

        /// <summary>
        /// Default Constructor
        /// </summary>
        public FakeMemCache()
        {
        }

        /// <summary>
        /// Used to get the data associated with a given key
        /// </summary>
        /// <param name="key">key for desired data</param>
        /// <returns>byte[] of data, null if invalid key</returns>
        public override byte[] Get(string key)
        {
            byte[] data = null;
            try
            {
                data = _cache[key];
            }
            catch (Exception)
            {
                //if (key == null)
                //    throw new ArgumentNullException("Null keys are not allowed.", e);
                //else
                //    throw new KeyNotFoundException("Key " + key + " not found in Dictionary.", e);
            }

            return data;
        }

        /// <summary>
        /// Sets the data for the given key. A new entry will be created if the key doesn't exist.
        /// </summary>
        /// <param name="key">key for data</param>
        /// <param name="data">data to be set</param>
        public override void Set(string key, byte[] data)
        {
            if (key != null)
            {
                DataChangeEventArgs args = null;
                if (data == null)
                {
                    args = new DataChangeEventArgs(FMC_DataChanges.FMC_Delete, key, data);
                    _cache.Remove(key);
                }
                else if (_cache.ContainsKey(key))
                {
                    args = new DataChangeEventArgs(FMC_DataChanges.FMC_Update, key, data);
                    _cache[key] = data;
                }
                else
                {
                    args = new DataChangeEventArgs(FMC_DataChanges.FMC_Add, key, data);
                    _cache[key] = data;
                }

                if (DataChanged != null)
                {
                    DataChanged(this, args);
                }
            }
        }
    }

    public class VelocityCache : PresenceCacheBase
    {
        private DataCache VelCache;
        public VelocityCache()
        {
            //This will send the velocity traces to xonline.
            DataCacheLogSink consoleBasedSink = new DataCacheLogSink(DataCacheSinkType.CONSOLE, System.Diagnostics.TraceLevel.Warning);
            List<DataCacheLogSink> sinkList = new List<DataCacheLogSink>(1);
            sinkList.Add(consoleBasedSink);
            DataCacheFactory.CreateLogSinks(sinkList);

            //Get XNotiCache details from npdb
            IPEndPoint[] tmp = Global.XEnv.GetInterface(Interface.XNotiCache);
            DataCacheServerEndpoint[] rgEndpoints = new DataCacheServerEndpoint[tmp.Length];
            for (int iServer = 0; iServer < tmp.Length; iServer++)
            {
                rgEndpoints[iServer] = new DataCacheServerEndpoint(tmp[iServer].Address.ToString(), tmp[iServer].Port, "DistributedCacheService");
            }

            //Create CacheFactory and Create Cache.
            DataCacheFactory s_CacheFactory = new DataCacheFactory(rgEndpoints, true, false);
            VelCache = s_CacheFactory.GetCache(Interface.XNotiCache);
        }

        public VelocityCache(string velocityServer, int cachePort, string cacheName)
        {
            //Non npdb cache creation
            DataCacheServerEndpoint spEnd = new DataCacheServerEndpoint(velocityServer, cachePort, "DistributedCacheService");//should we hardcode this DistributedCacheService????
            DataCacheFactory factory = new DataCacheFactory(new DataCacheServerEndpoint[] { spEnd }, true, false);
            VelCache = factory.GetCache(cacheName);
        }

        public override byte[] Get(string key)
        {
            byte[] data = null;
            try
            {
                DataCacheItem i = VelCache.GetCacheItem(key);
                data = (byte[]) i.Value;
            }
            catch (Exception e)
            {
                throw new KeyNotFoundException("Key " + key + " not found in Velocity.", e);
            }

            return data;
        }

        public override void Set(string key, byte[] data)
        {
            if (key != null)
            {
                if (data == null)
                {
                    //remove
                    VelCache.Remove(key);
                }
                else if (VelCache.GetCacheItem(key) != null)
                {
                    //update
                    VelCache.Put(key, data);
                }
                else
                {
                    //add
                    VelCache.Add(key, data);
                }
            }
        }
    }

    public class AccelerationCache : PresenceCacheBase
    {
        private Acceleration aCache;
        public AccelerationCache()
        {
            System.Reflection.Assembly ass ;
            unsafe
	        {
                ass = System.Reflection.Assembly.GetAssembly(typeof(xonline.common.service.Acceleration));
	        }
            xonline.common.mgmt.XomPerformanceCounterCategory.InitPerfCtrs(ass);
            aCache = new Acceleration(Interface.NotificationCache);
        }

        public override byte[] Get(string key)
        {
            System.Text.ASCIIEncoding  encoding = new System.Text.ASCIIEncoding();
            byte[] keyBytes = encoding.GetBytes(key);
            byte[] result;

            uint hr = aCache.Query(keyBytes, out result);
            
            if (! HResult.Succeeded(hr))
            {
               throw new HResultException(hr, "Query returned hr = 0x" + hr.ToString("X"));
            }

            return result;
        }

        public override void Set(string key, byte[] data)
        {
            if (key != null)
            {
                System.Text.ASCIIEncoding  encoding = new System.Text.ASCIIEncoding();
                byte[] keyBytes = encoding.GetBytes(key);

                if (data == null)
                {
                    //remove
                    aCache.Remove(keyBytes);
                }
                else
                {
                    //add/edit
                    aCache.SetData(keyBytes, data, 0, 0);
                }
            }
        }
    }
}
