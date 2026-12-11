// -------------------------------------------------------------------------------------
//
// Copyright (c) 2006 Microsoft Corporation
//
// wmdrm.c
//
// Stuff to create a WMDRM (Janus) device certificate for a Xbox 360 console. Depends on 
// wmdrm.dll
// 
// -------------------------------------------------------------------------------------

using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.ConstrainedExecution;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Permissions;

using STF.common.diagnostics;

namespace STF.common.wmdrm
{
    [SuppressUnmanagedCodeSecurity, HostProtection(SecurityAction.LinkDemand, MayLeakOnAbort = true)]
    internal sealed class SafeLibraryHandle : Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid
    {
        // Methods
        internal SafeLibraryHandle() : base(true)
        {
        }

        [ReliabilityContract(Consistency.WillNotCorruptState, Cer.Success), DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern bool FreeLibrary(IntPtr hModule);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern SafeLibraryHandle LoadLibraryEx(string libFilename, IntPtr reserved, int flags);

        protected override bool ReleaseHandle()
        {
            return FreeLibrary(base.handle);
        }
    }


    public class Wmdrm    
    {
        const UInt32 DeviceUniqueIdMaxLen     = 256;
        const UInt32 DevicePublicKeyLen       = 40;
        const UInt32 DevicePrivateKeyLen      = 20;
        const UInt32 GroupCertPrivateKeyLen   = 20;
        const UInt32 FallbackSigningKeyLen    = 20;
        const UInt32 DeviceCertificateMaxLen  = 10 * 1024;
        const UInt32 GroupCertTemplateMaxLen  = ((DeviceCertificateMaxLen*6)/10);

        public class WmdrmException : Exception
        {
            public WmdrmException(string message, UInt32 hr) :
                base(string.Format("{0}. hr=0x{1}", message, hr.ToString("X")))
                { _hr = hr; }

            public UInt32 Hr { get { return _hr; } }

            protected UInt32 _hr;
        }

        static object wmdrmLock = new object();
        static SafeLibraryHandle wmdrmLibrary = null;

        public static void Load()
        {
            if (wmdrmLibrary == null)
            {
                lock (wmdrmLock)
                {
                    if (wmdrmLibrary == null)
                    {
                        string path = Path.Combine(AppDomain.CurrentDomain.RelativeSearchPath, "wmdrm.dll");
                        wmdrmLibrary = SafeLibraryHandle.LoadLibraryEx(path, IntPtr.Zero, 0);
                        Debug.Assert(wmdrmLibrary != null && wmdrmLibrary.IsInvalid == false);
                    }
                }
            }
        }
        
        // CreateDeviceCertificate
        //
        // Creates the device certificate for a Xbox 360 console.
        //
        //   * deviceUniqueId - Xbox 360 console id as a string
        //   * devicePublicKey - device Public key that was sent by the 360.
        //   * deviceCertificate (OUT) - receives the device certificate that was just 
        //   created
        public static void CreateDeviceCertificate(
            byte[] certTemplate,
            byte[] groupPrivateKey,
            byte[] fallbackSigningKey,
            string deviceUniqueId,
            byte[] devicePublicKey,
            out byte[] deviceCertificate)
        {
            // Allocate a buffer to accomodate the largest certificate possible

            byte[] buffer = new byte[DeviceCertificateMaxLen];

            UInt32 bufferlen = (UInt32) buffer.Length;

            // make sure wmdrm.dll is loaded
            Load();

            UInt32 hr = Dll_ServerCreateDeviceCertificate(
                deviceUniqueId,
                (UInt32) deviceUniqueId.Length,
                devicePublicKey,
                (UInt32) devicePublicKey.Length,
                certTemplate,
                (UInt32) certTemplate.Length,
                groupPrivateKey,
                (UInt32) groupPrivateKey.Length,
                fallbackSigningKey,
                (UInt32) fallbackSigningKey.Length,
                buffer,
                ref bufferlen);

            if(hr != 0)
            {
                throw new WmdrmException(
                    "Dll_ServerCreateDeviceCertificate failed", hr);
            }

            // Copy certificate to output buffer

            deviceCertificate = new byte[bufferlen];
            Buffer.BlockCopy(buffer, 0, deviceCertificate, 0, deviceCertificate.Length);
        }

        // CreateDeviceKeyPair
        //
        // Creates a device key pair for test purposes.
        //
        //   * publiKey - receives the newly created public key
        //   * privateKey - receives the newly create private key
        //
        public static void CreateDeviceKeyPair(
            out byte[] publicKey,
            out byte[] privateKey )
        {
            publicKey  = new byte[DevicePublicKeyLen];
            privateKey = new byte[DevicePrivateKeyLen];

            UInt32 publicKeyLen  = (UInt32) publicKey.Length;
            UInt32 privateKeyLen = (UInt32) privateKey.Length;

            // make sure wmdrm.dll is loaded
            Load();

            UInt32 hr = Dll_ServerCreateDeviceKeyPair(
                publicKey,
                ref publicKeyLen,
                privateKey,
                ref privateKeyLen);

            if(hr != 0)
            {
                throw new WmdrmException(
                    "Dll_ServerCreateDeviceKeyPair failed", hr);
            }

            Assert.AreEqual(publicKeyLen,  publicKey.Length);
            Assert.AreEqual(privateKeyLen, privateKey.Length);
        }


        // -----------------------------------------------------------------------------
        // Wmdrm.dll imports
        // -----------------------------------------------------------------------------

        [DllImport(
            "wmdrm.dll",
            EntryPoint="ServerCreateDeviceCertificate",
            ExactSpelling=true,
            CharSet=CharSet.Unicode,
            CallingConvention=CallingConvention.StdCall)]
            protected static extern UInt32 Dll_ServerCreateDeviceCertificate(
                string      pwszDeviceUniqueId,
                UInt32      cchDeviceUniqueId,
                byte[]      pbDevicePublicKey,
                UInt32      cbDevicePublicKey,
                byte[]      pbGroupCertTemplate,
                UInt32      cbGroupCertTemplate,
                byte[]      pbGroupCertPrivateKey,
                UInt32      cbGroupCertPrivateKey,
                byte[]      pbFallbackSigningKey,
                UInt32      cbFallbackSigningKey,
                byte[]      pbDeviceCertificate,        // OUT
                ref UInt32  cbDeviceCertificate         // IN OUT
                );
        
        [DllImport(
            "wmdrm.dll",
            EntryPoint="ServerCreateDeviceKeyPair",
            ExactSpelling=true,
            CharSet=CharSet.Unicode,
            CallingConvention=CallingConvention.StdCall)]
            protected static extern UInt32 Dll_ServerCreateDeviceKeyPair(
                byte[]      pbPublicKey,                // OUT
                ref UInt32  pcbPublicKey,               // IN OUT
                byte[]      pbPrivateKey,               // OUT
                ref UInt32  pcbPrivateKey               // IN OUT
                );
    }

    class WmdrmGroupCertificate
    {
        public byte[] Certificate = null;
        public byte[] PrivateKey  = null;
    }
}
