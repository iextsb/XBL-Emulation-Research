using System;
using System.Text;
using System.ServiceModel;
using System.Net;
using System.Collections;
using System.Web;
using System.IO;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;
//using xonline.xuser.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.LiveService.PresNotiCommon;
using xonline.xuser.soap;

namespace XUserTests
{
    public class XUserTestGroup : TestNode
    {
        public static bool checkedMaster = false;
        public override void PreRun()
        {
            if (checkedMaster == false)
            {
                if (!ServerTestFramework.LiveService.XSTS.XstsUtil.IsMasterKeyInstalled())
                {
                    ServerTestFramework.LiveService.XSTS.XstsUtil.InstallMasterKey();
                }
                checkedMaster = true;
            }
            base.PreRun();
        }
    }

    public class XUserTestUtil
    {
        // IMPORTANT:
        // If this is set to true, tests will validate specific error messages returned from the server to ensure that the correct failure is happening.
        // However a default installation of xuser prevents detailed errors from being returned to the caller.  So by default this is false and we only validate that "any error" occurs.
        // To enable exception details coming back from the server, edit web.config and edit this line, changing the value from false to true: <serviceDebug includeExceptionDetailInFaults="true"/>
        public static bool ValidateErrorDetails = true;

        // --

                public static string UserKeyStringer(UserKey uk)
        {
            if (uk==null)
            {
                return "";
            }

            return "UserKey(Gamertag="+uk.Gamertag+" EncryptedKey=0x"+Hexer.tohex(uk.EncryptedKey)+" RawKey=0x"+Hexer.tohex(uk.RawKey)+" Version="+uk.Version+" IV=0x"+Hexer.tohex(uk.IV)+" PPA=0x"+Hexer.tohex(uk.PPA)+" SPPA=0x"+Hexer.tohex(uk.SPPA)+")";
        }

        public static void ValidateUserKeyAgainstUserEditor(UserKey uk, UserEditor ue)
        {
            ValueCheck.Test("Gamertag in UserKey", ue.Gamertag, uk.Gamertag);
            ValueCheck.TestAll("EncryptedKey in UserKey", ue.XenonEncKey, uk.EncryptedKey);
            ValueCheck.TestAll("RawKey in UserKey", ue.XenonKey, uk.RawKey);
            ValueCheck.TestAll("IV in UserKey", ue.XenonIv, uk.IV);
            ValueCheck.TestAll("PPA in UserKey", ue.XenonPpa2, uk.PPA);
            ValueCheck.TestAll("SPPA in UserKey", ue.XenonSppa1, uk.SPPA);
            ValueCheck.Test("Version in UserKey", ue.XenonKeyVersion, uk.Version);
        }

        public static void ValidateKeysAreDifferent(UserKey uk1, UserKey uk2)
        {
            ValueCheck.TestNotAll("EncryptedKey in UserKey", uk1.EncryptedKey, uk2.EncryptedKey);
            ValueCheck.TestNotAll("RawKey in UserKey", uk1.RawKey, uk2.RawKey);
            ValueCheck.TestNotAll("IV in UserKey", uk1.IV, uk2.IV);
            ValueCheck.TestNotAll("PPA in UserKey", uk1.PPA, uk2.PPA);
            ValueCheck.TestNotAll("SPPA in UserKey", uk1.SPPA, uk2.SPPA);
        }

        public static void ValidateKeysAreSame(UserKey uk1, UserKey uk2)
        {
            ValueCheck.Test("Gamertag in UserKey", uk1.Gamertag, uk2.Gamertag);
            ValueCheck.TestAll("EncryptedKey in UserKey", uk1.EncryptedKey, uk2.EncryptedKey);
            ValueCheck.TestAll("RawKey in UserKey", uk1.RawKey, uk2.RawKey);
            ValueCheck.TestAll("IV in UserKey", uk1.IV, uk2.IV);
            ValueCheck.TestAll("PPA in UserKey", uk1.PPA, uk2.PPA);
            ValueCheck.TestAll("SPPA in UserKey", uk1.SPPA, uk2.SPPA);
            ValueCheck.Test("Version in UserKey", uk1.Version, uk2.Version);
        }

        public static UserKey PopulateUserKeyFromUserEditor(UserEditor ue)
        {
            UserKey uk=new UserKey();
            uk.Gamertag=ue.Gamertag;
            uk.EncryptedKey=ue.XenonEncKey;
            uk.RawKey=ue.XenonKey;
            uk.IV=ue.XenonIv;
            uk.PPA=ue.XenonPpa2;
            uk.SPPA=ue.XenonSppa1;
            uk.Version=ue.XenonKeyVersion;
            return uk;
        }

        // --

        public static UserMachineHistoryEditor CreateUserMachineHistory(string consoleId, string gamerTag)
        {
            Puid xuid;
            UserEditor ue;
            MachineEditor me;
            UserMachineHistoryEditor ume;

            if (gamerTag == null)
            {
                ue = UserEditor.CreateNew(UserCreationType.Xbox360);
            }
            else
            {
                ue = UserEditor.CreateOrUseExistingGamerTag(gamerTag, UserCreationType.Xbox360);
            }

            if (consoleId == null)
            {
                me = MachineEditor.CreateNew(MachineType.Xbox360);
                xuid = (Puid)me.Id;
            }
            else
            {
                me = MachineEditor.CreateOrUseExistingName(consoleId);
                xuid = (Puid)me.Id;
            }
            ume = UserMachineHistoryEditor.CreateOrUseExisting(ue.Puid, (ulong)xuid);
            
            Global.RO.Debug("Created Machine History for Console: {0} ({1}) GT: {2} (0x{3:X016})", me.ConsoleId, xuid, ue.Gamertag, ue.Puid);
            return ume;
        }

        public static UserMachineHistoryEditor[] CreateUserMachineHistorys(ulong? startId, ulong count, bool useNewSchema)
        {
            UserEditor ue;
            UserMachineHistoryEditor[] umes = new UserMachineHistoryEditor[count];
            ue = UserEditor.CreateNew(UserCreationType.Xbox360);
            for (ulong i = 0; i < count; i++)
            {
                if (startId == 0)
                {
                    umes[i] = XUserTestUtil.CreateUserMachineHistory(null, ue.Gamertag);
                }
                else
                {
                    umes[i] = XUserTestUtil.CreateUserMachineHistory(string.Format("XE.{0:d012}", startId + i), ue.Gamertag);
                }
                if (useNewSchema == true)
                {
                    umes[i].FriendlyName = string.Format("FN_{0}_{1}", ue.Gamertag, i);
                    umes[i].FirstSignin = DateTime.Now.AddDays((double)i - (double)count);
                    umes[i].LastSignin = DateTime.Now.AddDays(((double)i - (double)count) + 2);
                    umes[i].LastSignout = DateTime.Now.AddDays(((double)i - (double)count) + 2.1);
                }
                else
                {
                    umes[i].FirstSeen = DateTime.Now.AddDays((double)i - (double)count);
                    umes[i].LastSeen = DateTime.Now.AddDays(((double)i - (double)count) + 2.1);
                }
            }
            return umes;
        }

        public static UserMachineHistoryEditor[] CreateUserMachineHistorys(ulong startId, ulong count)
        {
            return CreateUserMachineHistorys(startId, count, false);
        }

        // Create some machines
        public static Puid CreateUser(Puid? xuid, string gamerTag)
        {
            UserEditor ue;
            if (gamerTag == null)
            {
                ue = UserEditor.CreateNew(UserCreationType.Xbox360);
                Global.RO.Debug("CreateNewUser: 0x{0:X016}", ue.Puid);
            }
            else
            {
                ue = UserEditor.CreateOrUseExistingGamerTag(gamerTag, UserCreationType.Xbox360);
                Global.RO.Debug("CreateOrUseExistingGamerTag PUID: 0x{0:X016} GT: {1}", ue.Puid, gamerTag);
            }

            if (xuid != null)
            {
                UserMachineHistoryEditor ume = UserMachineHistoryEditor.CreateOrUseExisting(ue.Puid, (ulong)xuid);
            }
            return (Puid)ue.Puid;
        }
        
        public static UserEditor[] CreateUserEditors(int count)
        {
            return CreateUserEditors(count, UserCreationType.Xbox360);
        }

        public static UserEditor[] CreateUserEditors(int count, UserCreationType type)
        {
            UserEditor[] ues = new UserEditor[count];

            for (int i = 0; i < count; i++)
            {
                ues[i] = UserEditor.CreateNew(type);
            }
            return ues;
        }

        public static Puid CreateUser(Puid? xuid)
        {
            return CreateUser(xuid, null);
        }
        public static Puid CreateUser()
        {
            return (Puid)CreateUser(null, null);
        }

        public static Puid CreateMachine(string consoleId)
        {
            MachineEditor me = MachineEditor.CreateOrUseExistingName(consoleId);
            return (Puid)me.Id;
        }

        public static Puid CreateMachine(Puid xuid)
        {
            MachineEditor me;
            if (xuid != 0)
            {
                me = MachineEditor.CreateOrUseExistingId((ulong)xuid);
            }
            else
            {
                me = MachineEditor.CreateNew(MachineType.Xbox360);
            }
            return (Puid) me.Id;
        }

        public static Puid CreateMachine()
        {
 
            return CreateMachine(0);
        }

        //XUser will block calls that exceed the content length and return 400.
        public static void ExecuteCallExpecting400(SimpleCall call)
        {
            try
            {
                call();
            }
            catch (System.Net.WebException we)
            {
                if (we.Message.ToString().Contains("request failed with HTTP status 400"))
                {
                    Global.RO.Debug("Got expected HTTP error: " + we.Message);
                    return;
                }

                throw;
            }

            throw new UnexpectedTestResultException("Call unexpectedly succeeded.");
        }

        public static void ExecuteCallExpecting403(SimpleCall call)
        {
            try
            {
                call();
            }
            catch (System.Net.WebException we)
            {
                if (we.Message.ToString().Contains("request failed with HTTP status 403"))
                {
                    Global.RO.Debug("Got expected HTTP error: " + we.Message);
                    return;
                }

                throw;
            }

            throw new UnexpectedTestResultException("Call unexpectedly succeeded.");
        }

        public delegate void SimpleCall();

        public static void ExecuteCallExpectingSoapError(SimpleCall call, string substringMatch)
        {
            if (ValidateErrorDetails)
            {
                try
                {
                    call();
                }
                catch (System.Web.Services.Protocols.SoapException se)
                {
                    if (se.Message.ToLower().Contains(substringMatch.ToLower()))
                    {
                        Global.RO.Debug("Got expected SOAP error: "+se.Message);
                        return;
                    }

                    throw;
                }

                throw new UnexpectedTestResultException("Call unexpectedly succeeded.");
            }
            else //Do NOT validate specific errors
            {
                try
                {
                    call();
                }
                catch (System.Web.Services.Protocols.SoapHeaderException)
                {
                    return;
                }

                throw new UnexpectedTestResultException("Call unexpectedly succeeded.");
            }
        }

        public static ulong CreateDuplicateXbox360Machine(string consoleId)
        {
            KdcClientXbox360 client=new KdcClientXbox360();
            client.CreateXmacsRequest();
            client.XmacsRequest.Input.ConsoleId=consoleId;
            client.XmacsRequest.Input.ConsoleCert=new ConsoleCertificate();
            client.XmacsRequest.Input.ConsoleCert.SetConsoleIdFromGamertag(client.XmacsRequest.Input.ConsoleId);
            client.XmacsRequest.Input.ConsoleCert.ConsolePublicKey.GenerateRandomKey();
            client.XmacsRequest.Input.ConsoleCert.Sign();
            client.ExecuteXmacs(true);

            ulong puid=client.XmacsOutput.MachineId;
            Global.RO.Debug("Created Xbox360: MachineId=0x{0:X} ConsoleId={1} CertHash=0x{2}", puid, client.XmacsOutput.ConsoleId, Hexer.tohex(client.XmacsRequest.Input.FindConsoleCertificateInPreauths().ComputeHash()));
            return puid;
        }

        public static string CreateUnlimitedPCVoucher()
        {
            string voucher=TokendbWS.CreatePanoramaVoucher(-1);
            Global.RO.Debug("Created new unlimited use count PC voucher: "+voucher+"(Hash=0x"+Hexer.tohex(TokendbWS.GetHashForPanoramaVoucher(voucher))+")"); //CreatePanoramaVoucher already has debug output
            return voucher;
        }

        public static ulong CreatePCMachine(string voucher)
        {
            KdcClientPC client=new KdcClientPC();
            client.CreateXmacsRequest();
            client.XmacsRequest.Input.SponsorToken=voucher;
            client.ExecuteXmacs(true);

            ulong puid=client.XmacsOutput.MachineId;
            Global.RO.Debug("Created PC: MachineId=0x{0:X} ConsoleId={1} Voucher={2}(Hash=0x{3}) PcId=0x{4}", 
                            puid, client.XmacsOutput.ConsoleId, voucher, Hexer.tohex(TokendbWS.GetHashForPanoramaVoucher(voucher)), client.XmacsRequest.Input.PcId);
            return puid;
        }

        public static ulong CreatePhoneMachine()
        {
            //TODO: At some point in the future maybe use the sts client to do this?
            MachineEditor mach=MachineEditor.CreateNew(MachineType.Phone);
            Global.RO.Debug("Created Phone: MachineId=0x{0:X} ConsoleId={1}", mach.Id, mach.ConsoleId);
            return mach.Id;
        }

        public static BasicHttpBinding DefaultBasicHttpBinding(string wsbName)
        {
            BasicHttpBinding wsb = new BasicHttpBinding();
            wsb.Name = wsbName;
            wsb.CloseTimeout = TimeSpan.Parse("00:01:00");
            wsb.OpenTimeout = TimeSpan.Parse("00:01:00");
            wsb.ReceiveTimeout = TimeSpan.Parse("00:10:00");
            wsb.SendTimeout = TimeSpan.Parse("00:01:00");

            wsb.BypassProxyOnLocal = false;
            wsb.HostNameComparisonMode =
                System.ServiceModel.HostNameComparisonMode.StrongWildcard;
            wsb.MaxBufferPoolSize = 524288;
            wsb.MaxReceivedMessageSize = 6553600;
            wsb.MessageEncoding =
                System.ServiceModel.WSMessageEncoding.Text;
            wsb.TextEncoding = System.Text.Encoding.UTF8;
            wsb.UseDefaultWebProxy = true;
            wsb.AllowCookies = false;

            wsb.Security.Transport.ProxyCredentialType = HttpProxyCredentialType.None;
            wsb.Security.Mode = BasicHttpSecurityMode.None;

            return wsb;
        }

        public static xonline.xuser.soap.XUserTestSoapClient GetUserClient()
        {
            return new xonline.xuser.soap.XUserTestSoapClient(true); 
        }

        public static xonline.xuser.soap.XUserTestSoapClient GetUserClient(string subUrl)
        {
            return new xonline.xuser.soap.XUserTestSoapClient(subUrl, true);
        }

        public static void VerifyMachines(xonline.xuser.soap.UserMachine[] machines, UserMachineHistoryEditor[] umes)
        {
            foreach (xonline.xuser.soap.UserMachine machine in machines)
            {
                bool found = false;
                foreach (UserMachineHistoryEditor ume in umes)
                {
                    if (machine.MachinePuid == ume.MachinePuid)
                    {
                        VerifyMachine(machine, ume);
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    throw new ExpectedValueCheckException("No Maching consoles were found in USerMachineHistoryEditor");
                }
            }
        }

        public static void VerifyMachine(xonline.xuser.soap.UserMachine machine, UserMachineHistoryEditor ume)
        {
           
            if (machine.MachinePuid != ume.MachinePuid)
            {
                throw new ExpectedValueCheckException(
                        string.Format("machine.MachinePuid (0x{0:X016}) != ume.MachinePuid (0x{1:X016})", machine.MachinePuid, ume.MachinePuid)); 
            }

            if (ume.FirstSignin != null)
            {
                if (machine.FirstSignIn != ume.FirstSignin)
                {
                    throw new ExpectedValueCheckException(
                            string.Format("machine.FirstSignIn ({0}) != ume.FirstSignin ({1})", machine.FirstSignIn, ume.FirstSignin));
                }
            }
            else
            {
                if (machine.FirstSignIn != ume.FirstSeen)
                {
                    throw new ExpectedValueCheckException(
                            string.Format("machine.FirstSignIn ({0}) != ume.FirstSignin ({1})", machine.FirstSignIn, ume.FirstSeen));
                }
            }

            if (ume.LastSignin != null)
            {
                if (machine.LastSignIn != ume.LastSignin)
                {
                    throw new ExpectedValueCheckException(
                            string.Format("machine.LastSignIn ({0}) != ume.FirstSignin ({1})", machine.LastSignIn, ume.LastSignin));
                }
            }
            else
            {
                if (machine.LastSignIn != ume.LastSeen)
                {
                    throw new ExpectedValueCheckException(
                            string.Format("machine.LastSignIn ({0}) != ume.FirstSignin ({1})", machine.LastSignIn, ume.LastSeen));
                }
            }

            if (ume.LastSignout != null)
            {
                if (machine.LastSignOut != ume.LastSignout)
                {
                    throw new ExpectedValueCheckException(
                            string.Format("machine.LastSignOut ({0}) != ume.LastSignout ({1})", machine.LastSignOut, ume.LastSignout));
                }
            }

            if (machine.DaysSeen != ume.DaysSeen)
            {
                throw new ExpectedValueCheckException(
                        string.Format("machine.DaysSeen ({0}) != ume.DaysSeen ({1})", machine.DaysSeen, ume.DaysSeen));
            }
            if (machine.IpAddress == null)
            {
                if (ume.IPAddress != null && ume.IPAddress.Length > 0)
                {
                    throw new ExpectedValueCheckException(
                                        string.Format("machine.IpAddress ({0}) != ume.IpAddress ({1})", machine.IpAddress, ume.IPAddress));
                }
            }
            else if (machine.IpAddress != ume.IPAddress)
            {
                throw new ExpectedValueCheckException(
                    string.Format("machine.IpAddress ({0}) != ume.IpAddress ({1})", machine.IpAddress, ume.IPAddress));
            }

            if (machine.TrustLevel != ume.TrustLevel)
            {
                throw new ExpectedValueCheckException(
                    string.Format("machine.TrustLevel ({0}) != ume.TrustLevel ({1})", machine.TrustLevel, ume.TrustLevel));
            }

        }

        public static void PrintMachines(xonline.xuser.soap.UserMachine[] machines)
        {
            Global.RO.Debug("Count: {0}", machines.Length);
            if (machines.Length > 0)
            {
                Global.RO.Debug("{0,-18} {1,-22} {2,-22} {3,-22} {4,8} {5,-22} {6,-18} {7,10}",
                    "Machine Puid", "FirstSignIn", "LastSignIn", "LastSignOut",
                    "DaysSeen", "FriendlyName", "IpAddress", "TrustLevel");
                foreach (xonline.xuser.soap.UserMachine machine in machines)
                {
                    Global.RO.Debug("0x{0:X016} {1,-22} {2,-22} {3,-22} {4,8} {5,-22} {6,-18} {7,10}",
                         machine.MachinePuid, machine.FirstSignIn, machine.LastSignIn,
                         machine.LastSignOut, machine.DaysSeen,
                         machine.FriendlyName ?? string.Empty,
                         machine.IpAddress ?? string.Empty,
                         machine.TrustLevel
                     );
                }
            }
        }

        public static void PrintGamertagHistory(xonline.xuser.soap.GamertagHistory gth)
        {
            Global.RO.Debug("Count: {0} (Unique: {1})", gth.Total, gth.Unique);

            if (gth.Details != null && gth.Details.Length > 0)
            {
                Global.RO.Debug("{0,-18} {1,-18} {2,-18} {3,-18} {4,-18}",
                    "Machine Puid", "IpAddress", "NewGamerTag", "OldGamerTag", "User Puid");

                foreach (GamertagHistoryDetails gthd in gth.Details)
                {
                    PrintGamertagHistoryDetail(gthd);
                }
            }
        }

        public static void PrintGamertagHistoryDetail(xonline.xuser.soap.GamertagHistoryDetails gthd)
        {
            Global.RO.Debug("0x{0:X016} {1,-18} {2,-18} {3,-18} 0x{4:X016}",
                gthd.MachinePuid,
                gthd.IpAddress ?? string.Empty,
                gthd.NewGamertag ?? string.Empty,
                gthd.OldGamertag ?? string.Empty,
                gthd.UserPuid);
            
        }

        public static void PrintPassportHistory(xonline.xuser.soap.PassportHistory ph)
        {
            Global.RO.Debug("Count: {0} (Unique: {1})", ph.Total, ph.Unique);

            if (ph.Details != null && ph.Details.Length > 0)
            {
                Global.RO.Debug("{0,-18} {1,-18} {2,-18} {3,-18} {4,-18}",
                    "Machine Puid", "IpAddress", "NewPassportPuid", "OldPassportPuid", "User Puid");

                foreach (PassportHistoryDetails phd in ph.Details)
                {
                    PrintPassportHistoryDetail(phd);
                }
            }
        }

        public static void PrintPassportHistoryDetail(xonline.xuser.soap.PassportHistoryDetails phd)
        {
            Global.RO.Debug("0x{0:X016} {1,-18} 0x{2:X016} 0x{3:X016} 0x{4:X016}",
                phd.MachinePuid,
                phd.IpAddress ?? string.Empty,
                phd.NewPassportPuid,
                phd.OldPassportPuid,
                phd.UserPuid);
        }

        public static void PrintRecoveryHistory(xonline.xuser.soap.RecoveryHistory rh)
        {
            Global.RO.Debug("Count: {0} (Unique: {1})", rh.Total, rh.Unique);

            if (rh.Details != null && rh.Details.Length > 0)
            {
                Global.RO.Debug("{0,-18} {1,-18} {2,-18} {3,-18}",
                    "Machine Puid", "IpAddress", "Passport Puid", "User Puid");

                foreach (RecoveryHistoryDetails rhd in rh.Details)
                {
                    PrintRecoveryHistoryDetail(rhd);
                }
            }
        }

        public static void PrintRecoveryHistoryDetail(xonline.xuser.soap.RecoveryHistoryDetails rhd)
        {
            Global.RO.Debug("0x{0:X016} {1,-18} 0x{2:X016} 0x{3:X016}",
                rhd.MachinePuid,
                rhd.IpAddress ?? string.Empty,
                rhd.PassportPuid,
                rhd.UserPuid);
        }

        public static void PrintHistoryDetail(xonline.xuser.soap.HistoryDetails[] hd)
        {
            Global.RO.Debug("HistoryDetails Count: {0}", hd.Length);

            foreach (HistoryDetails hds in hd)
            {
                Global.RO.Debug("0x{0:X016} {1,-18} 0x{3:X016}",
                    hds.MachinePuid,
                    hds.IpAddress ?? string.Empty,
                    hds.UserPuid);
            }
        }

        public static string ByteToString(byte[] arrayValue)
        {
            // BitConverted adds '-' which I don't want for these
            StringBuilder sb = new StringBuilder("0x");
            foreach (byte bt in arrayValue)
            {
                sb = sb.Append(Convert.ToString(bt, 16).ToUpper());
            }

            return sb.ToString();
        }

        public static void PrintUserKey(xonline.xuser.soap.UserKey key)
        {
            Global.RO.Debug("{0,-13} {1:,-7} {2,-36} {3,-36} {4,-36} {5,-19} {6,-36}",
                "Gamertag", "Version", "IV", "Encrypted key", "Raw Key", "PPA", "SPPA");

            Global.RO.Debug("{0,-13} {1,-7} {2,-36} {3,-36} {4,-36} {5,-19} {6,-36}",
                key.Gamertag, key.Version,
                ByteToString(key.IV),
                ByteToString(key.EncryptedKey),
                ByteToString(key.RawKey),
                ByteToString(key.PPA),
                ByteToString(key.SPPA)
                );
        }

        public static bool ByteArraysEqual(byte[] b1, byte[] b2)
        {
            if (b1 == b2)
                return true;
            if (b1 == null || b2 == null)
                return false;
            if (b1.Length != b2.Length)
                return false;

            for (int i = 0; i < b1.Length; i++)
            {
                if (b1[i] != b2[i])
                    return false;
            }
            return true; 
        }

        public static void VerifyUserKey(xonline.xuser.soap.UserKey userKey, UserEditor userEditor)
        {
            if (userKey.Gamertag != userEditor.Gamertag)
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.MachinePuid {0} != userEditor.MachinePuid {1}", userKey.Gamertag, userEditor.Gamertag));
            }

            if (userKey.Version != userEditor.XenonKeyVersion)
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.Version {0} != userEditor.XenonKeyVersion {1}", userKey.Version, userEditor.XenonKeyVersion));
            }

            if (!ByteArraysEqual(userKey.IV, userEditor.XenonIv))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.IV {0} != userEditor.XenonIv {1}", ByteToString(userKey.IV), ByteToString(userEditor.XenonIv)));
            }
            
            if (!ByteArraysEqual(userKey.EncryptedKey, userEditor.XenonEncKey))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.EncryptedKey {0} != userEditor.XenonEncKey {1}", ByteToString(userKey.EncryptedKey), ByteToString(userEditor.XenonEncKey)));
            }

            if (!ByteArraysEqual(userKey.PPA, userEditor.XenonPpa2))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.PPA {0} != userEditor.XenonPpa2 {1}", ByteToString(userKey.PPA), ByteToString(userEditor.XenonPpa2)));
            }
            
            if (!ByteArraysEqual(userKey.SPPA, userEditor.XenonSppa1))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.SPPA {0} != userEditor.XenonSppa1 {1}", ByteToString(userKey.SPPA), ByteToString(userEditor.XenonSppa1)));
            }

            if (!ByteArraysEqual(userKey.RawKey, userEditor.XenonKey))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.RawKey {0} != userEditor.XenonKey {1}", ByteToString(userKey.RawKey), ByteToString(userEditor.XenonKey)));
            }
        }

        public static void VerifyResetUserKey(xonline.xuser.soap.UserKey userKey, xonline.xuser.soap.UserKey userKey2)
        {
            if (userKey.Gamertag != userKey2.Gamertag)
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.MachinePuid {0} != userKey2.MachinePuid {1}", userKey.Gamertag, userKey2.Gamertag));
            }

            if (userKey.Version != userKey2.Version)
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.Version {0} != userKey2.XenonKeyVersion {1}", userKey.Version, userKey2.Version));
            }

            if (ByteArraysEqual(userKey.IV, userKey2.IV))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.IV {0} == userKey2.XenonIv {1}", ByteToString(userKey.IV), ByteToString(userKey2.IV)));
            }

            if (ByteArraysEqual(userKey.EncryptedKey, userKey2.EncryptedKey))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.EncryptedKey {0} == userKey2.XenonEncKey {1}", ByteToString(userKey.EncryptedKey), ByteToString(userKey2.EncryptedKey)));
            }

            if (ByteArraysEqual(userKey.PPA, userKey2.PPA))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.PPA {0} == userKey2.XenonPpa2 {1}", ByteToString(userKey.PPA), ByteToString(userKey2.PPA)));
            }

            if (ByteArraysEqual(userKey.SPPA, userKey2.SPPA))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.SPPA {0} == userKey2.XenonSppa1 {1}", ByteToString(userKey.SPPA), ByteToString(userKey2.SPPA)));
            }


            if (ByteArraysEqual(userKey.RawKey, userKey2.RawKey))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.RawKey {0} == userKey2.XenonKey {1}", ByteToString(userKey.RawKey), ByteToString(userKey2.RawKey)));
            }
        }

        public static void CompairUserKey(xonline.xuser.soap.UserKey userKey, xonline.xuser.soap.UserKey userKey2)
        {
            if (userKey.Gamertag != userKey2.Gamertag)
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.MachinePuid {0} != userKey2.MachinePuid {1}", userKey.Gamertag, userKey2.Gamertag));
            }

            if (userKey.Version != userKey2.Version)
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.Version {0} != userKey2.XenonKeyVersion {1}", userKey.Version, userKey2.Version));
            }

            if (!ByteArraysEqual(userKey.IV, userKey2.IV))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.IV {0} != userKey2.XenonIv {1}", ByteToString(userKey.IV), ByteToString(userKey2.IV)));
            }

            if (!ByteArraysEqual(userKey.EncryptedKey, userKey2.EncryptedKey))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.EncryptedKey {0} != userKey2.XenonEncKey {1}", ByteToString(userKey.EncryptedKey), ByteToString(userKey2.EncryptedKey)));
            }

            if (!ByteArraysEqual(userKey.PPA, userKey2.PPA))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.PPA {0} != userKey2.XenonPpa2 {1}", ByteToString(userKey.PPA), ByteToString(userKey2.PPA)));
            }

            if (!ByteArraysEqual(userKey.SPPA, userKey2.SPPA))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.SPPA {0} != userKey2.XenonSppa1 {1}", ByteToString(userKey.SPPA), ByteToString(userKey2.SPPA)));
            }

            if (!ByteArraysEqual(userKey.RawKey, userKey2.RawKey))
            {
                throw new ExpectedValueCheckException(
                        string.Format("userKey.RawKey {0} != userKey2.XenonKey {1}", ByteToString(userKey.RawKey), ByteToString(userKey2.RawKey)));
            }
        }

        public static int TranslateSoapEnumTrustLevel(xonline.xuser.soap.MachineTrustLevel mtl)
        {
            if (mtl == xonline.xuser.soap.MachineTrustLevel.Unknown)
            {
                return -1;
            }
            else if (mtl == xonline.xuser.soap.MachineTrustLevel.Untrusted)
            {
                return 0;
            }
            else if (mtl == xonline.xuser.soap.MachineTrustLevel.Trusted)
            {
                return 1;
            }
            else
            {
                throw new UnexpectedTestResultException("Unhandled trest level: " + mtl);
            }
        }

        public static void ReloadConfig()
        {
            String xmgmtText;
            
            if(!ManagementConsole.ExecuteOnAllIISProcess(Interface.xuser, "xuser", "xuser configcacherefresh", out xmgmtText))
            {
                // This just means that XUser isn't running yet so we can ignore this error
                if (!xmgmtText.Contains("No process id for w3wp:xuser seems to be running"))
                {
                    throw new UnexpectedTestResultException("Unable to reload configuration: " + xmgmtText);
                }
            }
        }
    }

    class XUserNotify
    {
        WebRequest _request;
        HttpWebResponse _responce;
        BinaryWriter _binaryWriter = null;
        string _url;
        bool _isStreamFilled = false;
        public Int16 _notificationType = 0;      // notification type - ignored
        public Int16 _notificationLength = 55;   // notification length - ignored
        public Int32 _sgIp = 0;                  // IPAddress of SG - ignored
        public Int32 _spi = 0;                   // SPI - logged only
        public Int64 _mPuid = 0;                 // machine puid
        public Int32 _reserved = 0;              // reserved
        public Int64[] _uPuids;                  // array of user puids
        public Int32 _clientIp = 0;              // Client IP address
        public Int32 _SingOut = 0;               // Singin == 0 Signout == 1

        public XUserNotify()
        {
            IVirtualInterfaceInfo viInfo = Config.GetVirtualInterface(VirtualInterface.xuser_int, Config.SiteId);
            _url = string.Format("{0}://{1}:{2}/XUser/UserNotify.ashx", viInfo.Protocol, viInfo.IPAddressString, viInfo.Port);
            //_url = string.Format("{0}://{1}:{2}/XUser/UserNotify.ashx", viInfo.Protocol, "S1XBLXMCHIIS801", "13060");
            BuildRequest();
        }

        public XUserNotify(string url)
        {
            _url = url;
            BuildRequest();
        }

        private void BuildRequest()
        {
            _request = WebRequest.Create(_url);
            _request.Method = "POST";
            _request.ContentType = "xon/0";
            _uPuids = new Int64[4];
            for (int i = 0; i < _uPuids.Length; i++)
            {
                _uPuids[i] = 0;
            }
            _sgIp = BitConverter.ToInt32(IPAddress.Parse("157.54.131.10").GetAddressBytes(), 0);
            SetLocalIPAddress();
        }

        public void SetLocalIPAddress()
        {
            IPAddress[] ipAddresses = Dns.GetHostAddresses(Dns.GetHostName());
            foreach (IPAddress ipAddress in ipAddresses)
            {
                if (ipAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    _clientIp = BitConverter.ToInt32(ipAddress.GetAddressBytes(), 0);
                    break;
                }
            }
        }
        //
        // We allow for calling this publicly to create partial streams
        //
        public BinaryWriter OpenStreamWriter()
        {

            if (_binaryWriter == null)
            {
                _binaryWriter = new BinaryWriter(_request.GetRequestStream());
            }

            return _binaryWriter;
        }

        public void CloseStreamWriter()
        {
            if (_binaryWriter != null)
            {
                _binaryWriter.Close();
                _binaryWriter = null;
            }
        }

        public HttpStatusCode GetResponse()
        {
            HttpStatusCode retcode;
            // we do this to allow for multiple direct stream fills
            if (!_isStreamFilled)
            {
                FillStream();
            }
            CloseStreamWriter();
            //
            // Execute the query Framework will handle any exceptions
            //
            _responce = (HttpWebResponse)_request.GetResponse();
            if (_responce != null)
            {
                StreamReader sr = new StreamReader(_responce.GetResponseStream());
                string ret = sr.ReadToEnd();
                if (ret.Length > 0)
                {
                    Global.RO.Debug("Http Response: \"{0}\"", ret);
                }
            }
            retcode = _responce.StatusCode;
            _responce.Close();
            //BuildRequest();
            return retcode;

        }

        public void SetUserMachinePair(Int64 mPuid, Int64 uPuid)
        {
            Int64[] uPuids = new Int64[1];
            uPuids[0] = uPuid;
            SetUserMachinePair(mPuid, uPuids);
        }
        public void FillStream()
        {
            //
            // Designed to be called multiple times publicly to add more items to the stream
            //
            _isStreamFilled = true;
            BinaryWriter bw = OpenStreamWriter();
            bw.Write((Int16)_notificationType);     // notification type - ignored
            bw.Write((Int16)_notificationLength);   // notification length - ignored
            bw.Write((UInt32)_sgIp);                // IPAddress of SG – ignored.
            bw.Write((UInt32)_spi);                 // SPI – logged only
            bw.Write((UInt64)_mPuid);               // machine puid
            bw.Write((UInt32)_reserved);            // reserved – ignored

            //Int64[4] puids
            foreach (ulong uPuid in _uPuids)
            {
                bw.Write((UInt64)uPuid);
            }
            bw.Write((UInt32)_clientIp);            // host reveres client ip
            bw.Write((UInt32)_SingOut);             // Signin == 0 Signout == 1
        }

        public void SetUserMachinePair(Int64 mPuid, Int64[] uPuids)
        {
            _mPuid = mPuid; 
            int count = 0;

            if (uPuids.Length > 4)
            {
                throw new ExpectedValueCheckException("uPuids list must have 4 or less items");
            }
            // Int64[4] puids
            foreach (Int64 uPuid in uPuids)
            {
                _uPuids[count] = uPuid;
                count++;
            }

            //
            // make sure the rest of the PUIDs are empty
            //
            while (count < 4)
            {
                _uPuids[count] = 0;
                count++;
            }

        }

    }
}
