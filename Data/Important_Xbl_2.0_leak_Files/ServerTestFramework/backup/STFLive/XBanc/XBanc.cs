using System;
using System.Reflection;
using System.Net;
using System.Collections;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Permissions;

using ServerTestFramework.Utilities;

using xonline.common.protocol;
using xonline.common.service;

namespace ServerTestFramework.LiveService
{
    public interface IXBanc
    {
        bool ValidateKey(byte[] key);
        bool ValidateValue(byte[] value);
        uint Query(byte[] key, out byte[] value);
        uint Insert(byte[] key, byte[] value);
        uint Insert(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds);
        uint Remove(byte[] key);
        uint Remove(byte[] key, bool matchExact);
        uint SetData(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds);
        void Dispose();
    }

    public class XBancWrapper : IXBanc
    {
        private XBanc xb = null;

        public bool ValidateKey(byte[] key)
        {
            return xb.ValidateKey(key);
        }

        public bool ValidateValue(byte[] value)
        {
            return xb.ValidateValue(value);
        }

        public uint Query(byte[] key, out byte[] value)
        {
            return xb.Query(key, out value);
        }

        public uint Insert(byte[] key, byte[] value)
        {
            return xb.Insert(key, value, 0, 0);
        }

        public uint Insert(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds)
        {
            return xb.Insert(key, value, absoluteSeconds, slidingSeconds);
        }

        public uint Remove(byte[] key)
        {
            return xb.Remove(key, true);
        }

        public uint Remove(byte[] key, bool matchExact)
        {
            return xb.Remove(key, matchExact);
        }

        public uint SetData(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds)
        {
            return xb.SetData(key, value, absoluteSeconds, slidingSeconds);
        }

        public void Dispose()
        {

        }

        public XBancWrapper()
        {
            xb = new XBanc();
        }
    }

    public class XBancRemoteConnection : MarshalByRefObject, IXBanc
    {
        private XBanc xb = null;

        // prevent lifetime services from destroying our instance...
        [SecurityPermission(SecurityAction.LinkDemand, Flags = SecurityPermissionFlag.Infrastructure)]
        public override object InitializeLifetimeService()
        {
            return null;
        }

        public bool ValidateKey(byte[] key)
        {
            return xb.ValidateKey(key);
        }

        public bool ValidateValue(byte[] value)
        {
            return xb.ValidateValue(value);
        }

        public uint Query(byte[] key, out byte[] value)
        {
            return xb.Query(key, out value);    
        }

        public uint Insert(byte[] key, byte[] value)
        {
            return xb.Insert(key, value, 0, 0);
        }

        public uint Insert(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds)
        {
            return xb.Insert(key, value, absoluteSeconds, slidingSeconds);          
        }

        public uint Remove(byte[] key)
        {
            return xb.Remove(key, true);
        }

        public uint Remove(byte[] key, bool matchExact)
        {
            return xb.Remove(key, matchExact);          
        }

        public uint SetData(byte[] key, byte[] value, uint absoluteSeconds, uint slidingSeconds)
        {
            return xb.SetData(key, value, absoluteSeconds, slidingSeconds);           
        }

        public void Dispose()
        {
            XBancConnectionManager.ReturnXBancConnection(this);
        }

        public XBancRemoteConnection()
        {
            xb = new XBanc();
        }
    }

    public enum XBancConnectionType : uint
    {
        XBANC_CONNECTION_LOCAL = 0,
        XBANC_CONNECTION_REMOTE = 1
    }

    public class XBancConnectionManager
    {
        public static IXBanc GetXBancConnection(XBancConnectionType connectionType)
        {
            if (connectionType == XBancConnectionType.XBANC_CONNECTION_LOCAL)
            {
                return new XBancWrapper();
            }
            else
            {
                if (_poolXBancConnections == null)
                {
                    lock (typeof(XBancConnectionManager))
                    {
                        if (_poolXBancConnections == null)
                        {
                            CreatePool(100);
                        }
                    }
                }
                return (IXBanc)_poolXBancConnections.Obtain();
            }
        }

        public static void ReturnXBancConnection(IXBanc connection)
        {
               _poolXBancConnections.Insert(connection);
               
        }

        private static void CreatePool( int poolSize )
        {
            _poolXBancConnections = new FastPool(poolSize * 2, poolSize /* queueSize for object contention */ );


            for (int iConns = 0; iConns < poolSize; iConns++)
            {
               string dllPath = AppDomain.CurrentDomain.BaseDirectory.Remove(AppDomain.CurrentDomain.BaseDirectory.LastIndexOf("\\")) + "\\Suites\\";

               AppDomainSetup setup = new AppDomainSetup();
               setup.ApplicationBase = AppDomain.CurrentDomain.BaseDirectory;
               setup.ApplicationName = "XBancRemote";
               setup.PrivateBinPath = AppDomain.CurrentDomain.BaseDirectory + ";" + dllPath + ";" + AppDomain.CurrentDomain.SetupInformation.PrivateBinPath;
               setup.DisallowPublisherPolicy = true;

                    AppDomain domain = AppDomain.CreateDomain("XBancRemote", null, setup);
                // get an instance of the cross domain test suite loader
                XBancRemoteConnection remoteConnection = (XBancRemoteConnection)domain.CreateInstanceFromAndUnwrap(typeof(XBancRemoteConnection).Module.Name,
                        typeof(XBancRemoteConnection).FullName);

                // insert initialized XBanc Connections Objects into the pool.
                _poolXBancConnections.Insert(remoteConnection);
            }
        }

        private static FastPool _poolXBancConnections = null;
    }
}
