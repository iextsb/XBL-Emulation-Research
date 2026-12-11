using System;
using System.Collections.Generic;

using xonline.common.service;
using xonline.server.xmachine.fd.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

namespace XMachineTests
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    public class Stress: TestNode
    {
        public class Xbox360MachineInfo
        {
            public ulong MachineId;
            public string ConsoleId;
            public byte []SecondaryIdentifier;
        };

        public static TimedQueue<Xbox360MachineInfo> xbox360MachineCache;

        public static Xbox360MachineInfo GetCachedOrCreateXbox360()
        {
            Xbox360MachineInfo minfo=xbox360MachineCache.PopFront();
            if (minfo==null)
            {
                MachineEditor medit=MachineEditor.CreateNew(MachineType.Xbox360);

                minfo=new Xbox360MachineInfo();
                minfo.MachineId=medit.Id;
                minfo.ConsoleId=medit.ConsoleId;
                minfo.SecondaryIdentifier=medit.CertHash;
                return minfo;
            }

            return minfo;
        }

        // -

        public class PCMachineInfo
        {
            public ulong MachineId;
            public byte []VoucherHash;
            public ulong PcId;
        };

        public static TimedQueue<PCMachineInfo> pcMachineCache;

        public static PCMachineInfo GetCachedOrCreatePC()
        {
            PCMachineInfo minfo=pcMachineCache.PopFront();
            if (minfo==null)
            {
                string voucher=TokendbWS.CreatePanoramaVoucher(-1);
                ulong pcId=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong();
                MachineEditor medit=MachineEditor.CreateOrUseExistingPCName(voucher, pcId, pcId);

                minfo=new PCMachineInfo();
                minfo.MachineId=medit.Id;
                minfo.VoucherHash=TokendbWS.GetHashForPanoramaVoucher(voucher);
                minfo.PcId=pcId;
                return minfo;
            }

            return minfo;
        }

        // -

        public class PhoneMachineInfo
        {
            public ulong MachineId;
        };

        public static TimedQueue<PhoneMachineInfo> phoneMachineCache;

        public static PhoneMachineInfo GetCachedOrCreatePhone()
        {
            PhoneMachineInfo minfo=phoneMachineCache.PopFront();
            if (minfo==null)
            {
                MachineEditor medit=MachineEditor.CreateNew(MachineType.Phone);

                minfo=new PhoneMachineInfo();
                minfo.MachineId=medit.Id;
                return minfo;
            }

            return minfo;
        }

        // -

        public class UserInfo
        {
            public ulong UserId;
            public string Gamertag;
        };

        public static TimedQueue<UserInfo> userCache;

        public static UserInfo GetCachedOrCreateUser()
        {
            UserInfo uinfo=userCache.PopFront();
            if (uinfo==null)
            {
                UserEditor uedit=UserEditor.CreateNew();

                uinfo=new UserInfo();
                uinfo.UserId=uedit.Puid;
                uinfo.Gamertag=uedit.Gamertag;

                //let's make all users be seen on one machine in the past
                Xbox360MachineInfo mach=GetCachedOrCreateXbox360();
                UserMachineHistoryEditor hist=UserMachineHistoryEditor.CreateOrUseExisting(uinfo.UserId, mach.MachineId);
                hist.FirstSeen=DateTime.UtcNow;
                hist.LastSeen=DateTime.UtcNow;
                xbox360MachineCache.PushBack(mach);

                return uinfo;
            }

            return uinfo;
        }

        // -

        public static ulong RandomPuid()
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong();
        }

        // -----

        public override void PreRun()
        {
            if (xbox360MachineCache==null)
            {
                xbox360MachineCache=new TimedQueue<Xbox360MachineInfo>();
                xbox360MachineCache.MinimumReuseTime=new TimeSpan(0,0,0,1,0); //a machine may not be used more than once every 1 second.  This is arbitrary just to cause us to use a larger pool of machines so that there are fewer cache hits.
            }

            if (pcMachineCache==null)
            {
                pcMachineCache=new TimedQueue<PCMachineInfo>();
                pcMachineCache.MinimumReuseTime=new TimeSpan(0,0,0,0,250); //a machine may not be used more than once every 250ms.  This is arbitrary just to cause us to use a larger pool of machines so that there are fewer cache hits.
            }

            if (phoneMachineCache==null)
            {
                phoneMachineCache=new TimedQueue<PhoneMachineInfo>();
                phoneMachineCache.MinimumReuseTime=new TimeSpan(0,0,0,0,500); //a machine may not be used more than once every 500ms.  This is arbitrary just to cause us to use a larger pool of machines so that there are fewer cache hits.
            }

            if (userCache==null)
            {
                userCache=new TimedQueue<UserInfo>();
                userCache.MinimumReuseTime=new TimeSpan(0,0,0,1,0); //a user may not be used more than once every 1 second.  This is arbitrary just to cause us to use a larger pool of users so that there are fewer cache hits.
            }
        }

        // -----

        [StressTest, Description("Spits out the status of the caches.")]
        public void PrintStatus()
        {
            Global.RO.Debug("xbox360MachineCache.Count: "+xbox360MachineCache.Count);
            Global.RO.Debug("pcMachineCache.Count: "+pcMachineCache.Count);
            Global.RO.Debug("phoneMachineCache.Count: "+phoneMachineCache.Count);
            Global.RO.Debug("userCache.Count: "+userCache.Count);
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void BanConsoleIds(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            string []cids=new string[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                cids[i]=machines[i].ConsoleId;
            }

            //call the api and verify return
            uint banReason=unchecked((uint)(0x80000000+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%10));
            ConsoleIdResult []ret=new XMachineSoapClient().BanConsoleIds(cids, banReason, System.DateTime.UtcNow);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (ConsoleIdResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Banning console ID "+r.ConsoleId+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void BanMachinePuids_Xbox360(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                puids[i]=machines[i].MachineId;
            }

            //call the api and verify return
            uint banReason=unchecked((uint)(0x80000000+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%10));
            MachinePuidResult []ret=new XMachineSoapClient().BanMachinePuids(puids, banReason, System.DateTime.UtcNow, System.DateTime.MaxValue);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (MachinePuidResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Banning machine ID "+r.MachinePuid+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void BanMachinePuids_PC(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            PCMachineInfo []machines=new PCMachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreatePC();
                puids[i]=machines[i].MachineId;
            }

            //call the api and verify return
            MachinePuidResult []ret=new XMachineSoapClient().BanMachinePuids(puids, 0x8015190D, System.DateTime.UtcNow, System.DateTime.MaxValue);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (MachinePuidResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Banning machine ID "+r.MachinePuid+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                pcMachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void BanMachinePuids_Phone(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            PhoneMachineInfo []machines=new PhoneMachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreatePhone();
                puids[i]=machines[i].MachineId;
            }

            //call the api and verify return
            uint banReason=unchecked((uint)(0x80000000+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%10));
            MachinePuidResult []ret=new XMachineSoapClient().BanMachinePuids(puids, banReason, System.DateTime.UtcNow, System.DateTime.MaxValue);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (MachinePuidResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Banning machine ID "+r.MachinePuid+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                phoneMachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void BanPcTokens(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            PCMachineInfo []machines=new PCMachineInfo[machineCount];
            byte [][]voucherHashes=new byte[machineCount][];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreatePC();
                voucherHashes[i]=machines[i].VoucherHash;
            }

            //call the api and verify return
            PcTokenBanResult []ret=new XMachineSoapClient().BanPcTokens(voucherHashes);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (PcTokenBanResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Banning voucher hash "+r.VoucherHash+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                pcMachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void LookupConsoleBansByConsoleIds(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            string []cids=new string[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                cids[i]=machines[i].ConsoleId;
            }

            //call the api.  we don't track what's banned and what's not at the moment so no real verification we can do
            ConsoleBanInfo []ret=new XMachineSoapClient().LookupConsoleBansByConsoleIds(cids);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void LookupConsoleBansByMachinePuids(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                puids[i]=machines[i].MachineId;
            }

            //call the api.  we don't track what's banned and what's not at the moment so no real verification we can do
            ConsoleBanInfo []ret=new XMachineSoapClient().LookupConsoleBansByMachinePuids(puids);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void LookupConsoleIdsByMachinePuids(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                puids[i]=machines[i].MachineId;
            }

            //call the api and verify return
            MachinePuidInfo []ret=new XMachineSoapClient().LookupConsoleIdsByMachinePuids(puids);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        public void LookupMachinePuidByConsoleIdAndXuid()
        {
            //grab machine and user from the cache or create them if the cache ran out
            Xbox360MachineInfo machine=GetCachedOrCreateXbox360();
            UserInfo user=GetCachedOrCreateUser();

            //call the api and verify return
            ConsoleIdInfo []ret=new XMachineSoapClient().LookupMachinePuidByConsoleIdAndXuid(machine.ConsoleId, user.UserId);
            ValueCheck.Test("Returned array length", 1, ret.Length);
            ValueCheck.Test("Machine Puid", machine.MachineId, ret[0].MachinePuid);

            //return the machine and user to the cache if it had no problems
            xbox360MachineCache.PushBack(machine);
            userCache.PushBack(user);
        }

        [StressTest]
        public void LookupMachinePuidsByConsoleIdAndSCode()
        {
            //grab machine from the cache or create them if the cache ran out
            Xbox360MachineInfo machine=GetCachedOrCreateXbox360();
            byte []sCode=XMachineTests.LookupMachinePuidsByConsoleIdAndSCode.GetTruncatedSecondaryIDSilent(machine.SecondaryIdentifier);

            //call the api and verify return
            ConsoleIdInfo []ret=new XMachineSoapClient().LookupMachinePuidsByConsoleIdAndSCode(machine.ConsoleId, sCode);
            ValueCheck.Test("Returned array length", 1, ret.Length);
            ValueCheck.Test("Machine Puid", machine.MachineId, ret[0].MachinePuid);

            //return the machine to the cache if it had no problems
            xbox360MachineCache.PushBack(machine);
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void LookupMachineBansByConsoleIds(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            string []cids=new string[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                cids[i]=machines[i].ConsoleId;
            }

            //call the api.  we don't track what's banned and what's not at the moment so no real verification we can do
            MachineBanInfo []ret=new XMachineSoapClient().LookupMachineBansByConsoleIds(cids);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void LookupMachinePuidsByPcTokens(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            PCMachineInfo []machines=new PCMachineInfo[machineCount];
            byte [][]voucherHashes=new byte[machineCount][];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreatePC();
                voucherHashes[i]=machines[i].VoucherHash;
            }

            //call the api and verify return
            PcTokenInfo []ret=new XMachineSoapClient().LookupMachinePuidsByPcTokens(voucherHashes);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                pcMachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void LookupPcTokensByMachinePuids(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            PCMachineInfo []machines=new PCMachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreatePC();
                puids[i]=machines[i].MachineId;
            }

            //call the api and verify return
            PcTokenInfo []ret=new XMachineSoapClient().LookupPcTokensByMachinePuids(puids);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                pcMachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void LookupMachineBansByMachinePuids(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                puids[i]=machines[i].MachineId;
            }

            //call the api.  we don't track what's banned and what's not at the moment so no real verification we can do
            MachineBanInfo []ret=new XMachineSoapClient().LookupMachineBansByMachinePuids(puids);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void LookupMachinePuidsByConsoleIds(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            string []cids=new string[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                cids[i]=machines[i].ConsoleId;
            }

            //call the api and verify return
            ConsoleIdInfo []ret=new XMachineSoapClient().LookupMachinePuidsByConsoleIds(cids);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void ResetMachinePasswordByConsoleIds(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            string []cids=new string[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                cids[i]=machines[i].ConsoleId;
            }

            //call the api and verify return
            ConsoleIdResult []ret=new XMachineSoapClient().ResetMachinePasswordByConsoleIds(cids);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        public void TestConnection()
        {
            string s="Hello World of Stress.";
            string ret=new XMachineSoapClient().TestConnection(s);
            ValueCheck.Test("TestConnection return", s, ret);
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void UnbanConsoleIds(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            string []cids=new string[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                cids[i]=machines[i].ConsoleId;
            }

            //call the api and verify return
            uint banReason=unchecked((uint)(0x80000000+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%10));
            ConsoleIdResult []ret=new XMachineSoapClient().UnbanConsoleIds(cids, banReason);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (ConsoleIdResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Unbanning console ID "+r.ConsoleId+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void UnbanMachinePuids_Xbox360(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                puids[i]=machines[i].MachineId;
            }

            //call the api and verify return
            uint banReason=unchecked((uint)(0x80000000+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%10));
            MachinePuidResult []ret=new XMachineSoapClient().UnbanMachinePuids(puids, banReason);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (MachinePuidResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Unbanning machine ID "+r.MachinePuid+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void UnbanMachinePuids_PC(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            PCMachineInfo []machines=new PCMachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreatePC();
                puids[i]=machines[i].MachineId;
            }

            //call the api and verify return
            MachinePuidResult []ret=new XMachineSoapClient().UnbanMachinePuids(puids, 0x8015190D);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (MachinePuidResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Unbanning machine ID "+r.MachinePuid+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                pcMachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void UnbanMachinePuids_Phone(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            PhoneMachineInfo []machines=new PhoneMachineInfo[machineCount];
            ulong []puids=new ulong[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreatePhone();
                puids[i]=machines[i].MachineId;
            }

            //call the api and verify return
            uint banReason=unchecked((uint)(0x80000000+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%10));
            MachinePuidResult []ret=new XMachineSoapClient().UnbanMachinePuids(puids, banReason);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (MachinePuidResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Unbanning machine ID "+r.MachinePuid+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                phoneMachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void UnbanPcTokens(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            PCMachineInfo []machines=new PCMachineInfo[machineCount];
            byte [][]voucherHashes=new byte[machineCount][];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreatePC();
                voucherHashes[i]=machines[i].VoucherHash;
            }

            //call the api and verify return
            PcTokenBanResult []ret=new XMachineSoapClient().UnbanPcTokens(voucherHashes);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (PcTokenBanResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Unbanning voucher hash "+r.VoucherHash+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                pcMachineCache.PushBack(machines[i]);
            }
        }

        [StressTest]
        [CompoundCase("{0}", 1)]
        [CompoundCase("{0}", 100)]
        public void VerifyXbox360ConsoleIds(TestNode self)
        {
            int machineCount=(int)self.MyValues[0];

            //grab machines from the cache or create them if the cache ran out
            Xbox360MachineInfo []machines=new Xbox360MachineInfo[machineCount];
            string []cids=new string[machineCount];
            for (int i=0; i<machineCount; ++i)
            {
                machines[i]=GetCachedOrCreateXbox360();
                cids[i]=machines[i].ConsoleId;
            }

            //call the api and verify return
            ConsoleIdResult []ret=new XMachineSoapClient().VerifyXbox360ConsoleIds(cids);
            ValueCheck.Test("Returned array length", machineCount, ret.Length);

            foreach (ConsoleIdResult r in ret)
            {
                if (r.Result!=0)
                {
                    throw new UnexpectedTestResultException("Verifying console ID "+r.ConsoleId+" failed with reason "+r.Result);
                }
            }

            //return the machines to the cache if it had no problems
            for (int i=0; i<machineCount; ++i)
            {
                xbox360MachineCache.PushBack(machines[i]);
            }
        }

        /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

        public class TestNodeWithPrivateXbox360MachineCache: TestNode
        {
            private TimedQueue<Xbox360MachineInfo> machineCache;

            protected Xbox360MachineInfo GetCachedMachine()
            {
                Xbox360MachineInfo minfo=machineCache.PopFront();
                if (minfo==null)
                {
                    minfo=GenerateNewMachine();
                }

                return minfo;
            }

            protected virtual Xbox360MachineInfo GenerateNewMachine()
            {
                MachineEditor medit=MachineEditor.CreateNew(MachineType.Xbox360);
                Xbox360MachineInfo minfo=new Xbox360MachineInfo();
                minfo.MachineId=medit.Id;
                minfo.ConsoleId=medit.ConsoleId;
                minfo.SecondaryIdentifier=medit.CertHash;
                return minfo;
            }

            protected void ReturnToCache(Xbox360MachineInfo minfo)
            {
                machineCache.PushBack(minfo);
            }

            public TestNodeWithPrivateXbox360MachineCache()
            {
                machineCache=new TimedQueue<Xbox360MachineInfo>();
                machineCache.MinimumReuseTime=new TimeSpan(0,0,0,0,100); //a machine may not be used more than once every 100ms.  This is arbitrary just to cause us to use a larger pool of machines so that there are fewer cache hits.
            }
        }

        [StressTest]
        public class LogGamertagHistory: TestNodeWithPrivateXbox360MachineCache
        {
            public override void Run()
            {
                Xbox360MachineInfo mach=GetCachedMachine();

                GamertagHistoryDetails ghd=new GamertagHistoryDetails
                {
                    UserPuid=RandomPuid(),
                    MachinePuid=mach.MachineId,
                    IpAddress="255.254.253.252",
                    Timestamp=System.DateTime.UtcNow,
                    HResult=0,
                    Reason=1,
                    OldGamertag="OldStress",
                    NewGamertag="NewStress",
                };

                new XMachineSoapClient().LogGamertagHistory(ghd);

                //return to cache only if it had no problems
                ReturnToCache(mach);
            }
        }

        [StressTest]
        public class LogPassportHistory: TestNodeWithPrivateXbox360MachineCache
        {
            public override void Run()
            {
                Xbox360MachineInfo mach=GetCachedMachine();

                PassportHistoryDetails phd=new PassportHistoryDetails
                {
                    UserPuid=RandomPuid(),
                    MachinePuid=mach.MachineId,
                    IpAddress="254.253.252.251",
                    Timestamp=System.DateTime.UtcNow,
                    HResult=0,
                    Reason=1,
                    OldPassportPuid=RandomPuid(),
                    NewPassportPuid=RandomPuid()
                };

                new XMachineSoapClient().LogPassportHistory(phd);

                //return to cache only if it had no problems
                ReturnToCache(mach);
            }
        }

        [StressTest]
        public class LogRecoveryHistory: TestNodeWithPrivateXbox360MachineCache
        {
            public override void Run()
            {
                Xbox360MachineInfo mach=GetCachedMachine();

                RecoveryHistoryDetails rhd=new RecoveryHistoryDetails
                {
                    UserPuid=RandomPuid(),
                    MachinePuid=mach.MachineId,
                    IpAddress="253.252.251.250",
                    Timestamp=System.DateTime.UtcNow,
                    HResult=0,
                    Reason=1,
                    PassportPuid=RandomPuid()
                };

                new XMachineSoapClient().LogRecoveryHistory(rhd);

                //return to cache only if it had no problems
                ReturnToCache(mach);
            }
        }

        [StressTest]
        public class LookupGamertagHistoryByMachinePuid: TestNodeWithPrivateXbox360MachineCache
        {
            protected override Xbox360MachineInfo GenerateNewMachine()
            {
                Xbox360MachineInfo mach=base.GenerateNewMachine();

                bool useSecMHDB=!xonline.common.config.Config.GetBoolSetting("xmachine_doubleWriteHistory");
                MachineGamertagHistoryEditor histEdit=MachineGamertagHistoryEditor.FromMachinePuid(mach.MachineId, useSecMHDB);
                histEdit.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(0, 0, 0), 0, "OldyStressA", "NewyStressB", 1, useSecMHDB));
                histEdit.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0, "OldyStressC", "NewyStressD", 1, useSecMHDB));
                histEdit.SetHistory(new MachineGamertagHistoryEditor.MachineGamertagHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(2, 0, 0), 0, "OldyStressE", "NewyStressF", 1, useSecMHDB));

                return mach;
            }

            public override void Run()
            {
                Xbox360MachineInfo mach=GetCachedMachine();

                GamertagHistory ret=new XMachineSoapClient().LookupGamertagHistoryByMachinePuid(mach.MachineId, null, null, true);
                ValueCheck.Test("Result was returned", true, ret!=null);
                ValueCheck.Test("Number of details returned", 3, ret.Details.Length);

                //return to cache only if it had no problems
                ReturnToCache(mach);
            }
        }

        [StressTest]
        public class LookupPassportHistoryByMachinePuid: TestNodeWithPrivateXbox360MachineCache
        {
            protected override Xbox360MachineInfo GenerateNewMachine()
            {
                Xbox360MachineInfo mach=base.GenerateNewMachine();

                bool useSecMHDB=!xonline.common.config.Config.GetBoolSetting("xmachine_doubleWriteHistory");
                MachinePassportHistoryEditor histEdit=MachinePassportHistoryEditor.FromMachinePuid(mach.MachineId, useSecMHDB);
                histEdit.SetHistory(new MachinePassportHistoryEditor.MachinePassportHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(0, 0, 0), 0, RandomPuid(), RandomPuid(), 1, useSecMHDB));
                histEdit.SetHistory(new MachinePassportHistoryEditor.MachinePassportHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0, RandomPuid(), RandomPuid(), 1, useSecMHDB));
                histEdit.SetHistory(new MachinePassportHistoryEditor.MachinePassportHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(2, 0, 0), 0, RandomPuid(), RandomPuid(), 1, useSecMHDB));

                return mach;
            }

            public override void Run()
            {
                Xbox360MachineInfo mach=GetCachedMachine();

                PassportHistory ret=new XMachineSoapClient().LookupPassportHistoryByMachinePuid(mach.MachineId, null, null, true);
                ValueCheck.Test("Result was returned", true, ret!=null);
                ValueCheck.Test("Number of details returned", 3, ret.Details.Length);

                //return to cache only if it had no problems
                ReturnToCache(mach);
            }
        }

        [StressTest]
        public class LookupRecoveryHistoryByMachinePuid: TestNodeWithPrivateXbox360MachineCache
        {
            protected override Xbox360MachineInfo GenerateNewMachine()
            {
                Xbox360MachineInfo mach=base.GenerateNewMachine();

                bool useSecMHDB=!xonline.common.config.Config.GetBoolSetting("xmachine_doubleWriteHistory");
                MachineRecoveryHistoryEditor histEdit=MachineRecoveryHistoryEditor.FromMachinePuid(mach.MachineId, useSecMHDB);
                histEdit.SetHistory(new MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(0, 0, 0), 0, RandomPuid(), 1, useSecMHDB));
                histEdit.SetHistory(new MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0, RandomPuid(), 1, useSecMHDB));
                histEdit.SetHistory(new MachineRecoveryHistoryEditor.MachineRecoveryHistoryEntry(RandomPuid(), mach.MachineId, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(2, 0, 0), 0, RandomPuid(), 1, useSecMHDB));

                return mach;
            }

            public override void Run()
            {
                Xbox360MachineInfo mach=GetCachedMachine();

                RecoveryHistory ret=new XMachineSoapClient().LookupRecoveryHistoryByMachinePuid(mach.MachineId, null, null, true);
                ValueCheck.Test("Result was returned", true, ret!=null);
                ValueCheck.Test("Number of details returned", 3, ret.Details.Length);

                //return to cache only if it had no problems
                ReturnToCache(mach);
            }
        }

        [StressTest]
        public class LookupUserHistoryByMachinePuid: TestNodeWithPrivateXbox360MachineCache
        {
            protected override Xbox360MachineInfo GenerateNewMachine()
            {
                Xbox360MachineInfo mach=base.GenerateNewMachine();

                UserEditor userA=UserEditor.CreateNew();
                UserEditor userB=UserEditor.CreateNew();
                UserEditor userC=UserEditor.CreateNew();

                XMachineTests.LookupUserHistoryByMachinePuid.GenerateHistoryLog(mach.MachineId, userA.Puid, "64.64.64.64", 0, "Sam's Stress Machine",    -1, null, null, null, null, null);
                XMachineTests.LookupUserHistoryByMachinePuid.GenerateHistoryLog(mach.MachineId, userB.Puid, "64.64.64.64", 6, "Ellen's Stress Machine",  0,  null, null, null, null, null);
                XMachineTests.LookupUserHistoryByMachinePuid.GenerateHistoryLog(mach.MachineId, userC.Puid, "64.64.64.64", 9, "Xanadu's Stress Machine", 1,  null, null, null, null, null);

                return mach;
            }

            public override void Run()
            {
                Xbox360MachineInfo mach=GetCachedMachine();

                UserMachineHistoryDetails []ret=new XMachineSoapClient().LookupUserHistoryByMachinePuid(mach.MachineId, null);
                ValueCheck.Test("Result was returned", true, ret!=null);
                ValueCheck.Test("Number of details returned", 3, ret.Length);

                //return to cache only if it had no problems
                ReturnToCache(mach);
            }
        }

    }; //class Stress
}
