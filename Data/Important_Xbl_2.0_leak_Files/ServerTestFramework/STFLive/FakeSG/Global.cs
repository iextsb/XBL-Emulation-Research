using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;

using xonline.common.protocol;

using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;
using xonline.common.service;

namespace ServerTestFramework.LiveService.FakeSG
{
    public class GlobalFakeSG
    {
        public static GlobalFakeSG Singleton = new GlobalFakeSG();

        public ushort _FakeSGRemotingPort = 9900;
        public volatile IFakeSGClient _FakeSG;
        private static object _FakeSGInitLock=new object();

        public static ushort FakeSGRemotingPort
        {
            get { return Singleton._FakeSGRemotingPort; }
            set { Singleton._FakeSGRemotingPort = value; }
        }

        public static IFakeSGClient FakeSG
        {
            get
            {
                //lazy init it if someone is looking for it
                if (Singleton._FakeSG == null)
                {
                    lock (_FakeSGInitLock)
                    {
                        if (Singleton._FakeSG == null)
                        {
                            FakeSGClient fakeSGClient = new FakeSGClient("FakeSGClient");
                            if(!fakeSGClient.ConnectToService())
                            {
                                Global.RO.Fatal("Failed to connect to FakeSG Service");
                                throw new System.Exception("Failed to connect to FakeSG Service");
                            }
                            Singleton._FakeSG = fakeSGClient;
                        }
                    }
                }
                //
                return Singleton._FakeSG;
            }
            set { Singleton._FakeSG = value; }
        }

        public static bool IsFakeSGNull()
        {
            return Singleton._FakeSG == null;
        }
    }
}

