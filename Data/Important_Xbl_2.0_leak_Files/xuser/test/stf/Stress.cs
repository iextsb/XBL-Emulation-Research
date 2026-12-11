using System;
using System.Collections.Generic;
using XUserTests;
using xonline.common.service;
using System.Net;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;
using xonline.xuser.soap;

namespace XUserTests
{
    [TestGroup, Owner("WisgT"), TestCasePriority(1)]
    public class Stress : TestNode
    {
        public static ulong RandomPuid()
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong();
        }

        [TestGroup]
        class Others: TestNode //temporarily partitioned off so that the annoyingly long prerun isn't forced onto the tests that don't need it
        {
            public class MachineData
            {
                public ulong MachinePuid;
                public string FriendlyName;
                public DateTime? LastSignin;
                public DateTime? LastSignout;
                public UserMachineHistoryEditor ume;
            }
            //-
            public class UserMachineInfo
            {
                public ulong UserPuid;
                public string Gamertag;

                public List<MachineData> machineData;
                public byte[] XenonKey;
                public byte[] XenonEncKey;
                public byte[] XenonIv;
                public UserMachineInfo()
                {
                    machineData = new List<MachineData>();
                }
            };

            public static TimedQueue<UserMachineInfo> userMachineCache;
            public static Random _ran = new Random();
            public static UserMachineInfo GetCachedOrCreateNew()
            {
                UserMachineInfo umi = userMachineCache.PopFront();
                if (umi == null)
                {
                    //Random ran = new Random();
                    umi = new UserMachineInfo();
                    UserMachineHistoryEditor[] umes = XUserTestUtil.CreateUserMachineHistorys(0, (ulong)_ran.Next(1, 10), true);
                    UserEditor ue = UserEditor.FromPuid(umes[0].UserPuid);
                    umi.Gamertag = ue.Gamertag;
                    umi.UserPuid = ue.Puid;
                    umi.XenonKey = ue.XenonKey;
                    umi.XenonEncKey = ue.XenonEncKey;
                    umi.XenonIv = ue.XenonIv;
                    Global.RO.Debug("User:  {0} (0x{1:X}) History count: {2}", ue.Gamertag, ue.Puid, umes.Length);
                    foreach (UserMachineHistoryEditor ume in umes)
                    {
                        MachineData md = new MachineData();
                        md.MachinePuid = ume.MachinePuid;
                        md.FriendlyName = ume.FriendlyName;
                        md.LastSignin = ume.LastSignin;
                        md.LastSignout = ume.LastSignout;
                        md.ume = ume;
                        umi.machineData.Add(md);
                    }

                }
                else
                {
                    // this is to prevent in the ume from pulling data from the server inside the stress test
                    //foreach (MachineData md in umi.machineData)
                    //{
                    //    md.FriendlyName = md.ume.FriendlyName;
                    //    md.LastSignin = md.ume.LastSignin;
                    //    md.LastSignout = md.ume.LastSignout;
                    //}

                }
                return umi;
            }

            // -


            public override void PreRun()
            {


                if (userMachineCache == null)
                {
                    if (!ServerTestFramework.LiveService.XSTS.XstsUtil.IsMasterKeyInstalled())
                    {
                        ServerTestFramework.LiveService.XSTS.XstsUtil.InstallMasterKey();
                    }
                    userMachineCache = new TimedQueue<UserMachineInfo>();
                    userMachineCache.MinimumReuseTime = new TimeSpan(0, 0, 0, 1, 0); //a user machine history may not be used more than once every 1 second.  This is arbitrary just to cause us to use a larger pool of machines so that there are fewer cache hits.
                }
                //
                // pre-populate user machines into the queue before any tests start
                //
                List<UserMachineInfo> umis = new List<UserMachineInfo>();
                for (int i = 0; i < 500 - userMachineCache.Count; i++)
                {
                    umis.Add(GetCachedOrCreateNew());
                }

                foreach (UserMachineInfo umi in umis)
                {
                    userMachineCache.PushBack(umi);
                }
            }

            // -----

            [StressTest, Description("Spits out the status of the cache.")]
            public void PrintStatus()
            {
                Global.RO.Debug("userCache.Count: {0}", userMachineCache.Count);
            }

            [StressTest]
            [CompoundCase("{0}", 1)]
            [CompoundCase("{0}", 5)]
            public void MachineGetMultiple(TestNode self)
            {
                int umiCount = (int)self.MyValues[0];

                //grab user machines from the cache or create them if the cache ran out
                UserMachineInfo[] umis = new UserMachineInfo[umiCount];
                XUserTestSoapClient client = XUserTestUtil.GetUserClient();

                for (int i = 0; i < umiCount; ++i)
                {
                    umis[i] = GetCachedOrCreateNew();
                    xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umis[i].UserPuid, null, null, null);
                    ValueCheck.Test("Returned array length", machines.Length, umis[i].machineData.Count);
                    ValueCheck.Test("User Puid", machines[0].UserPuid, umis[i].UserPuid);
                }

                //return the machines to the cache if it had no problems
                for (int i = 0; i < umiCount; ++i)
                {
                    userMachineCache.PushBack(umis[i]);
                }
            }

            [StressTest]
            public void MachineGetByMachinePuid()
            {
                //grab user machine history from the cache or create them if the cache ran out
                UserMachineInfo umi = GetCachedOrCreateNew();
                XUserTestSoapClient client = XUserTestUtil.GetUserClient();
                Random rand = new Random();
                int index = rand.Next(0, umi.machineData.Count);
                xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umi.UserPuid, umi.machineData[index].MachinePuid, null, null);
                //
                // Do basic verification
                //
                ValueCheck.Test("Returned array length", 1, machines.Length);
                ValueCheck.Test("User Puid", machines[0].UserPuid, umi.UserPuid);
                ValueCheck.Test("Machine Puid", machines[0].MachinePuid, umi.machineData[index].MachinePuid);

                //return the user machine history to the cache if it had no problems
                userMachineCache.PushBack(umi);
            }

            [StressTest]
            public void MachineGetByFriendlyName()
            {
                //grab user machine history from the cache or create them if the cache ran out
                UserMachineInfo umi = GetCachedOrCreateNew();
                XUserTestSoapClient client = XUserTestUtil.GetUserClient();
                Random rand = new Random();
                int index = rand.Next(0, umi.machineData.Count);
                xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umi.UserPuid, null, umi.machineData[index].FriendlyName, null);
                //
                // Do basic verification
                //
                ValueCheck.Test("Returned array length", 1, machines.Length);
                ValueCheck.Test("User Puid", machines[0].UserPuid, umi.UserPuid);
                ValueCheck.Test("Machine Puid", machines[0].MachinePuid, umi.machineData[index].MachinePuid);

                //return the user machine history to the cache if it had no problems
                userMachineCache.PushBack(umi);
            }

            [StressTest]
            public void MachineGetByDate()
            {
                //grab user machine history from the cache or create them if the cache ran out
                UserMachineInfo umi = GetCachedOrCreateNew();
                XUserTestSoapClient client = XUserTestUtil.GetUserClient();
                Random rand = new Random();
                int index = rand.Next(0, umi.machineData.Count);
                xonline.xuser.soap.UserMachine[] machines = client.MachineGet(umi.UserPuid, null, null, umi.machineData[index].LastSignin);
                //
                // Do basic verification
                //

                ValueCheck.Test("User Puid", machines[0].UserPuid, umi.UserPuid);

                //return the user machine history to the cache if it had no problems
                userMachineCache.PushBack(umi);
            }

            [StressTest]
            public void MachineFriendlyNameSet()
            {
                //grab user machine history from the cache or create them if the cache ran out
                UserMachineInfo umi = GetCachedOrCreateNew();
                XUserTestSoapClient client = XUserTestUtil.GetUserClient();
                string newName;
                Random rand = new Random();
                int index = rand.Next(0, umi.machineData.Count);
                int last = umi.machineData[index].FriendlyName.LastIndexOf(' ');
                if (last > 0)
                {
                    newName = umi.machineData[index].FriendlyName.Remove(last);
                }
                else
                {
                    newName = umi.machineData[index].FriendlyName;
                }

                newName = string.Format("{0} {1}", newName, rand.Next(1, 999999));
                client.MachineFriendlyNameSet(umi.UserPuid, true, umi.machineData[index].MachinePuid, true, newName);
                umi.machineData[index].FriendlyName = newName;

                //return the user machine history to the cache if it had no problems
                userMachineCache.PushBack(umi);
            }

            [StressTest]
            public void MachineTrustLevelSet()
            {
                //grab user machine history from the cache or create them if the cache ran out
                UserMachineInfo umi = GetCachedOrCreateNew();
                XUserTestSoapClient client = XUserTestUtil.GetUserClient();
                Random rand = new Random();
                int index = rand.Next(0, umi.machineData.Count);

                client.MachineTrustLevelSet(umi.UserPuid, true, umi.machineData[index].MachinePuid, true, (xonline.xuser.soap.MachineTrustLevel)rand.Next(0, 1), true);

                //return the user machine history to the cache if it had no problems
                userMachineCache.PushBack(umi);
            }

            [StressTest]
            public void UserKeyGet()
            {
                //grab user machine history from the cache or create them if the cache ran out
                UserMachineInfo umi = GetCachedOrCreateNew();
                XUserTestSoapClient client = XUserTestUtil.GetUserClient();

                xonline.xuser.soap.UserKey key = client.UserKeyGet(umi.UserPuid, true);
                // Do basic verification
                ValueCheck.Test("User Gamertag", key.Gamertag, umi.Gamertag);
                ValueCheck.Test("Machine encrypted key", key.RawKey, umi.XenonKey);

                //return the user machine history to the cache if it had no problems
                userMachineCache.PushBack(umi);
            }

            [StressTest]
            public void UserKeyReset()
            {
                //grab user machine history from the cache or create them if the cache ran out
                UserMachineInfo umi = GetCachedOrCreateNew();
                XUserTestSoapClient client = XUserTestUtil.GetUserClient();

                xonline.xuser.soap.UserKey key = client.UserKeyReset(umi.UserPuid, true);
                // Do basic verification
                ValueCheck.Test("User Gamertag", key.Gamertag, umi.Gamertag);
                ValueCheck.TestDifferent("Machine encrypted key", key.EncryptedKey, umi.XenonEncKey);
                ValueCheck.TestDifferent("Machine raw key", key.RawKey, umi.XenonKey);
                ValueCheck.TestDifferent("Machine IV", key.IV, umi.XenonIv);

                umi.XenonIv = key.IV;
                umi.XenonEncKey = key.EncryptedKey;
                umi.XenonKey = key.RawKey;

                //return the user machine history to the cache if it had no problems
                userMachineCache.PushBack(umi);
            }

            [StressTest]
            [CompoundCase("{0}", 1)]
            [CompoundCase("{0}", 10)]
            [CompoundCase("{0}", 25)]
            [CompoundCase("{0}", 50)]
            [CompoundCase("{0}", 75)]
            [CompoundCase("{0}", 100)]
            [CompoundCase("{0}", 200)]
            public void UserNotifyStress(TestNode self)
            {
                int umiCount = (int)self.MyValues[0];

                //grab user machines from the cache or create them if the cache ran out
                List<UserMachineInfo> umis = new List<UserMachineInfo>();
                XUserNotify xuserPost = new XUserNotify();

                for (int i = 0; i < umiCount; )
                {
                    int k = 0;
                    UserMachineInfo umi = GetCachedOrCreateNew();
                    umis.Add(umi);
                    for (k = 0; k < umiCount - i && k < umi.machineData.Count; k++)
                    {
                        xuserPost.SetUserMachinePair((Int64)umi.machineData[k].MachinePuid, (Int64)umi.UserPuid);
                        xuserPost.FillStream();
                    }
                    i += k;
                }

                HttpStatusCode resp = xuserPost.GetResponse();
                if (resp != HttpStatusCode.OK)
                {
                    throw new ExpectedValueCheckException("Unexpected result from UserNotify got", HttpStatusCode.OK, resp);
                }

                //return the machines to the cache if it had no problems
                foreach( UserMachineInfo umi in umis)
                {
                    userMachineCache.PushBack(umi);
                }
            }
        } //class Others

        /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

        public class UserInfo
        {
            public ulong Puid;
            public string Gamertag;
        }

        public class TestNodeWithPrivateUserCache: TestNode
        {
            private TimedQueue<UserInfo> userCache;

            protected UserInfo GetCachedUser()
            {
                UserInfo uinfo=userCache.PopFront();
                if (uinfo==null)
                {
                    uinfo=GenerateNewUser();
                }

                return uinfo;
            }

            protected virtual UserInfo GenerateNewUser()
            {
                UserEditor uedit=UserEditor.CreateNew();
                UserInfo uinfo=new UserInfo();
                uinfo.Puid=uedit.Puid;
                uinfo.Gamertag=uedit.Gamertag;
                return uinfo;
            }

            protected void ReturnToCache(UserInfo uinfo)
            {
                userCache.PushBack(uinfo);
            }

            public TestNodeWithPrivateUserCache()
            {
                userCache=new TimedQueue<UserInfo>();
                userCache.MinimumReuseTime=new TimeSpan(0,0,0,0,100); //a user may not be used more than once every 100ms.  This is arbitrary just to cause us to use a larger pool of users so that there are fewer cache hits.
            }
        }

        [StressTest]
        public class GamertagHistoryLog: TestNodeWithPrivateUserCache
        {
            public override void Run()
            {
                UserInfo user=GetCachedUser();

                GamertagHistoryDetails ghd=new GamertagHistoryDetails
                {
                    UserPuid=user.Puid,
                    MachinePuid=0xfa00ff88ff007770,
                    IpAddress="255.254.253.252",
                    Timestamp=System.DateTime.UtcNow,
                    Result=0,
                    Reason=1,
                    OldGamertag="OldStress",
                    NewGamertag="NewStress",
                };

                new XUserSoapClient().GamertagHistoryLog(ghd);

                //return to cache only if it had no problems
                ReturnToCache(user);
            }
        }

        [StressTest]
        public class PassportHistoryLog: TestNodeWithPrivateUserCache
        {
            public override void Run()
            {
                UserInfo user=GetCachedUser();

                PassportHistoryDetails phd=new PassportHistoryDetails
                {
                    UserPuid=user.Puid,
                    MachinePuid=0xfa00ff88ff007771,
                    IpAddress="254.253.252.251",
                    Timestamp=System.DateTime.UtcNow,
                    Result=0,
                    Reason=1,
                    OldPassportPuid=RandomPuid(),
                    NewPassportPuid=RandomPuid()
                };

                new XUserSoapClient().PassportHistoryLog(phd);

                //return to cache only if it had no problems
                ReturnToCache(user);
            }
        }

        [StressTest]
        public class RecoveryHistoryLog: TestNodeWithPrivateUserCache
        {
            public override void Run()
            {
                UserInfo user=GetCachedUser();

                RecoveryHistoryDetails rhd=new RecoveryHistoryDetails
                {
                    UserPuid=user.Puid,
                    MachinePuid=0xfa00ff88ff007772,
                    IpAddress="253.252.251.250",
                    Timestamp=System.DateTime.UtcNow,
                    Result=0,
                    Reason=1,
                    PassportPuid=RandomPuid()
                };

                new XUserSoapClient().RecoveryHistoryLog(rhd);

                //return to cache only if it had no problems
                ReturnToCache(user);
            }
        }

        [StressTest]
        public class GamertagHistoryGetByUserPuid: TestNodeWithPrivateUserCache
        {
            protected override UserInfo GenerateNewUser()
            {
                UserInfo user=base.GenerateNewUser();

                MachineEditor machA=MachineEditor.CreateNew(MachineType.Xbox360);
                MachineEditor machB=MachineEditor.CreateNew(MachineType.Xbox360);
                MachineEditor machC=MachineEditor.CreateNew(MachineType.Xbox360);

                bool useSecUHDB=!xonline.common.config.Config.GetBoolSetting("xuser_doubleWriteHistory");
                UserGamertagHistoryEditor histEdit=UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                histEdit.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, machA.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(0, 0, 0), 0, "OldyStressA", "NewyStressB", 1, useSecUHDB));
                histEdit.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, machB.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0, "OldyStressC", "NewyStressD", 1, useSecUHDB));
                histEdit.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid, machC.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(2, 0, 0), 0, "OldyStressE", "NewyStressF", 1, useSecUHDB));

                return user;
            }

            public override void Run()
            {
                UserInfo user=GetCachedUser();

                GamertagHistory ret=new XUserSoapClient().GamertagHistoryGetByUserPuid(user.Puid, true, null, true, null, true, true, true);
                ValueCheck.Test("Result was returned", true, ret!=null);
                ValueCheck.Test("Number of details returned", 3, ret.Details.Length);

                //return to cache only if it had no problems
                ReturnToCache(user);
            }
        }

        [StressTest]
        public class GamertagHistoryGetByGamertag: TestNodeWithPrivateUserCache
        {
            protected override UserInfo GenerateNewUser()
            {
                UserInfo user=base.GenerateNewUser();

                MachineEditor mach=MachineEditor.CreateNew(MachineType.Xbox360);
                UserEditor userOtherA=UserEditor.CreateNew();
                UserEditor userOtherB=UserEditor.CreateNew();

                bool useSecUHDB=!xonline.common.config.Config.GetBoolSetting("xuser_doubleWriteHistory");

                UserGamertagHistoryEditor histEditX=UserGamertagHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                histEditX.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(user.Puid,       mach.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(0, 0, 0), 0, user.Gamertag, "NewyStressB", 1, useSecUHDB));

                UserGamertagHistoryEditor histEditA=UserGamertagHistoryEditor.FromUserPuid(userOtherA.Puid, useSecUHDB);
                histEditA.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userOtherA.Puid, mach.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0, user.Gamertag, "NewyStressD", 1, useSecUHDB));

                UserGamertagHistoryEditor histEditB=UserGamertagHistoryEditor.FromUserPuid(userOtherB.Puid, useSecUHDB);
                histEditB.SetHistory(new UserGamertagHistoryEditor.UserGamertagHistoryEntry(userOtherB.Puid, mach.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(2, 0, 0), 0, "OldyStressE", user.Gamertag, 1, useSecUHDB));

                return user;
            }

            public override void Run()
            {
                UserInfo user=GetCachedUser();

                GamertagHistory ret=new XUserSoapClient().GamertagHistoryGetByGamertag(user.Gamertag, null, true, true, true);
                ValueCheck.Test("Result was returned", true, ret!=null);
                ValueCheck.Test("Number of details returned", 3, ret.Details.Length);

                //return to cache only if it had no problems
                ReturnToCache(user);
            }
        }

        [StressTest]
        public class PassportHistoryGet: TestNodeWithPrivateUserCache
        {
            protected override UserInfo GenerateNewUser()
            {
                UserInfo user=base.GenerateNewUser();

                MachineEditor machA=MachineEditor.CreateNew(MachineType.Xbox360);
                MachineEditor machB=MachineEditor.CreateNew(MachineType.Xbox360);
                MachineEditor machC=MachineEditor.CreateNew(MachineType.Xbox360);

                bool useSecUHDB=!xonline.common.config.Config.GetBoolSetting("xuser_doubleWriteHistory");
                UserPassportHistoryEditor histEdit=UserPassportHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                histEdit.SetHistory(new UserPassportHistoryEditor.UserPassportHistoryEntry(user.Puid, machA.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(0, 0, 0), 0, RandomPuid(), RandomPuid(), 1, useSecUHDB));
                histEdit.SetHistory(new UserPassportHistoryEditor.UserPassportHistoryEntry(user.Puid, machB.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0, RandomPuid(), RandomPuid(), 1, useSecUHDB));
                histEdit.SetHistory(new UserPassportHistoryEditor.UserPassportHistoryEntry(user.Puid, machC.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(2, 0, 0), 0, RandomPuid(), RandomPuid(), 1, useSecUHDB));

                return user;
            }

            public override void Run()
            {
                UserInfo user=GetCachedUser();

                PassportHistory ret=new XUserSoapClient().PassportHistoryGet(user.Puid, true, null, true, null, true, true, true);
                ValueCheck.Test("Result was returned", true, ret!=null);
                ValueCheck.Test("Number of details returned", 3, ret.Details.Length);

                //return to cache only if it had no problems
                ReturnToCache(user);
            }
        }

        [StressTest]
        public class RecoveryHistoryGet: TestNodeWithPrivateUserCache
        {
            protected override UserInfo GenerateNewUser()
            {
                UserInfo user=base.GenerateNewUser();

                MachineEditor machA=MachineEditor.CreateNew(MachineType.Xbox360);
                MachineEditor machB=MachineEditor.CreateNew(MachineType.Xbox360);
                MachineEditor machC=MachineEditor.CreateNew(MachineType.Xbox360);

                bool useSecUHDB=!xonline.common.config.Config.GetBoolSetting("xuser_doubleWriteHistory");
                UserRecoveryHistoryEditor histEdit=UserRecoveryHistoryEditor.FromUserPuid(user.Puid, useSecUHDB);
                histEdit.SetHistory(new UserRecoveryHistoryEditor.UserRecoveryHistoryEntry(user.Puid, machA.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(0, 0, 0), 0, RandomPuid(), 1, useSecUHDB));
                histEdit.SetHistory(new UserRecoveryHistoryEditor.UserRecoveryHistoryEntry(user.Puid, machB.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(1, 0, 0), 0, RandomPuid(), 1, useSecUHDB));
                histEdit.SetHistory(new UserRecoveryHistoryEditor.UserRecoveryHistoryEntry(user.Puid, machC.Id, "128.128.128.128", System.DateTime.UtcNow-new System.TimeSpan(2, 0, 0), 0, RandomPuid(), 1, useSecUHDB));

                return user;
            }

            public override void Run()
            {
                UserInfo user=GetCachedUser();

                RecoveryHistory ret=new XUserSoapClient().RecoveryHistoryGet(user.Puid, true, null, true, null, true, true, true);
                ValueCheck.Test("Result was returned", true, ret!=null);
                ValueCheck.Test("Number of details returned", 3, ret.Details.Length);

                //return to cache only if it had no problems
                ReturnToCache(user);
            }
        }
    }; //class Stress
}