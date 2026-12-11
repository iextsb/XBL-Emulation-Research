using System;
using System.Collections.Generic;
using System.Security.Cryptography;

using xonline.common.config;
using xonline.common.sql.webstore;

using Microsoft.Webstore.WstClient;

using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;

namespace ServerTestFramework.Database
{
    public enum MachineType
    {
        Invalid,
        Xbox1,
        Xbox360,
        PC,
        Phone,
        XboxCom //These aren't real machines and can't be created.  The real xbox.com uses random numbers, we will allocate puids from a pool in the correct range for this for testing purposes.
    }

    /// <summary>
    /// Utility for altering or creating machines directly in the database.
    /// </summary>
    public class MachineEditor: EditorCommon
    {
        public static MachineType GetMachineType(string consoleId)
        {
            if (String.IsNullOrEmpty(consoleId))
            {
                throw new ArgumentNullException("consoleId");
            }

            string prefix = consoleId.Substring(0, 3).ToUpper();

            switch (prefix)
            {
                case "SN.":
                    return MachineType.Xbox1;
                case "XE.":
                    return MachineType.Xbox360;
                case "PC.":
                    return MachineType.PC;
                case "WM.":
                    return MachineType.Phone;
                default:
                    throw new FormatException("consoleId must start with a two letter machine type prefix");
            }
        }

        public static MachineType GetMachineType(ulong id)
        {
            if ((id&0xFFFF000000000000)==0x0009000000000000)
            {
                return MachineType.Xbox1;
            }
            else if ((id&0xFFFF000000000000)==0xFA00000000000000)
            {
                return MachineType.Xbox360;
            }
            else if ((id&0xFFFF000000000000)==0xFB00000000000000)
            {
                return MachineType.PC;
            }
            else if ((id&0xFFFF000000000000)==0xFC00000000000000)
            {
                return MachineType.Phone;
            }
            else if ((id&0xFFFF000000000000)==0xFFED000000000000)
            {
                return MachineType.XboxCom;
            }
            else
            {
                throw new System.Exception("Unrecognized machine puid platform: "+string.Format("0x{0:X16}", id));
            }
        }

        public static string GetConsoleIdPrefix(MachineType machineType)
        {
            switch (machineType)
            {
                case MachineType.Xbox1:
                    return "SN.";
                case MachineType.Xbox360:
                    return "XE.";
                case MachineType.PC:
                    return "PC.";
                case MachineType.Phone:
                    return "WM.";
                default:
                    throw new ArgumentException("Invalid MachineType specified", "machineType");
            }
        }

        /// <summary>
        /// Machine ID.  This is the only non-cached information we store about the machine.
        /// </summary>
        public ulong Id
        {
            get { return id; }
        }

        private ulong id=0;

        /// <summary> Default fixed value used when a console certificate hash is not provided. </summary>
        public static readonly byte []DefaultCertHash=Hexer.unhex("0x7E57000000000000000000000000000000007E57");

        // --
        #region Create an instance of MachineEditor

        /// <summary>
        /// Construct from an existing machine id (does not guarentee that the machine exists).
        /// </summary>
        public static MachineEditor FromId(ulong machineId)
        {
            MachineEditor machine=new MachineEditor();
            machine.id=machineId;
            return machine;
        }

        /// <summary>
        /// Construct from a WM device id (does not guarentee that the machine exists).
        /// </summary>
        public static MachineEditor FromWMDId(string wmDeviceId)
        {
            return MachineEditor.FromId(UodbWS.LookupMachineIDFromWMDeviceID(wmDeviceId));
        }

        /// <summary>
        /// Construct from an existing console Id.  This does a lookup, and will throw if it does not exist.
        /// ConsoleID is of the form: XE.blahnumbers or SN.blahnumbers or such.
        /// This will throw if there are more than one machines that share the same console ID.
        /// </summary>
        public static MachineEditor FromName(string consoleId)
        {
            return MachineEditor.FromId(UodbWS.LookupMachineIDFromConsoleID(consoleId));
        }

        /// <summary>
        /// Construct from an existing console Id and console certificate sha1 hash.  This does a lookup, and will throw if it does not exist.
        /// consoleID is of the form: XE.blahnumbers or SN.blahnumbers or such.
        /// certHash is a 20 byte sha1 hash of the console certificate, used by xbox360 only.  If null, a default fixed value will be used.
        /// </summary>
        public static MachineEditor FromName(string consoleId, byte []certHash)
        {
            return MachineEditor.FromId(UodbWS.LookupMachineIDFromConsoleID(consoleId, certHash));
        }

        /// <summary>
        /// Construct from an existing console Id and scode (a transformed subset of the console certificate sha1 hash).  This does a lookup, and will throw if it does not exist.
        /// consoleID is of the form: XE.blahnumbers or PC.blahnumbers or such.
        /// scode is of the form XXXX-XXXX-XXXX-XXXX, and is used by xbox360 only.  If this is null then there must be only one machine with the specified console id.
        /// </summary>
        public static MachineEditor FromName(string consoleId, string scode)
        {
            return MachineEditor.FromId(UodbWS.LookupMachineIDFromConsoleID(consoleId, scode));
        }

        /// <summary>
        /// Adds an entry to t_machines for the specified console ID and machine ID
        /// </summary>
        /// <param name="consoleId"></param>
        /// <param name="machineId"></param>
        /// <returns>True if the entry was successfully added, false if a machine with the same ID exists already</returns>
        private static bool AddTMachinesEntry(string consoleId, ulong machineId)
        {
            if (!UodbWS.DoesMachineExist(machineId))
            {
                if (consoleId.StartsWith("SN.")) //for xbox 1, t_machines doesn't prefix the serial number with SN.
                {
                    consoleId = consoleId.Substring(3);
                }

                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PartitionType = WstPartitionType.Logical;
                    ws.SetHashVal(machineId);
                    int bucket = ws.Partition;
                    ws.CommandSql = "exec p_xmacs_insertmachine '" + EscapeString(consoleId) + "', " + (long)machineId + ", " + (int)bucket;
                    ws.ExecuteNonQuery();
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Adds an entry to t_user_names for the specified console ID, and machine ID
        /// </summary>
        /// <param name="consoleId"></param>
        /// <param name="machineId"></param>
        /// <returns>True if the entry was successfully added, false if a machine with the same ID exists already</returns>
        private static bool AddTUserNamesEntry(string consoleId, ulong machineId)
        {
            if (0==(int)UodbWS.ExecuteSQLScalar("select count(*) from t_user_names where vc_gamertag='"+consoleId+"'", consoleId))
            {
                //calculate some crypto magic stuff
                bool isXeKey=!((machineId&0xffff000000000000)==0x0009000000000000);
                byte []rawkey=ServerTestFramework.LiveService.Auth.AuthContext.CalculateKeyFromGamertag(consoleId, isXeKey);
                byte []iv;
                byte []enckey;
                byte []kek=ServerTestFramework.LiveService.Auth.ServiceKeys.GetServiceKey(ServerTestFramework.LiveService.Auth.ServiceKeys.Key_KEK);
                GenerateKey(kek, rawkey, out iv, out enckey);

                byte []sppa1=GenSppa1(consoleId, rawkey);
                byte []ppa2=GenPpa2(consoleId, rawkey);

                //add the name for the machine
                using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PartitionType=WstPartitionType.Logical;
                    ws.SetHashVal(consoleId);
                    int bucket=ws.Partition;
                    ws.CommandSql="exec p_xmacs_insertmachinename '"+EscapeString(consoleId)+"', "+(long)machineId+", 1, 1, 0x"+Hexer.tohex(iv)+", 0x"+Hexer.tohex(enckey)+", 0x"+Hexer.tohex(ppa2)+", 0x"+Hexer.tohex(sppa1)+", "+(int)bucket;
                    ws.ExecuteNonQuery();
                }

                return true;
            }

            return false;
        }

        private static bool AddTMachineXenonKeysEntry(string consoleId, byte []certHash, ulong machineId)
        {
            if (!UodbWS.DoesMachineExist(consoleId, certHash))
            {
                //calculate some crypto magic stuff
                bool isXeKey=!((machineId&0xffff000000000000)==0x0009000000000000);
                byte []rawkey=ServerTestFramework.LiveService.Auth.AuthContext.CalculateKeyFromGamertag(consoleId, isXeKey);
                byte []iv;
                byte []enckey;
                byte []kek=ServerTestFramework.LiveService.Auth.ServiceKeys.GetServiceKey(ServerTestFramework.LiveService.Auth.ServiceKeys.Key_KEK);
                GenerateKey(kek, rawkey, out iv, out enckey);

                //add the name for the machine
                using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PartitionType=WstPartitionType.Logical;
                    ws.SetHashVal(consoleId);
                    int bucket=ws.Partition;
                    ws.CommandSql="exec p_xmacs_insert_machine_xenon_keys '"+EscapeString(consoleId)+"', 0x"+Hexer.tohex(certHash)+", "+(long)machineId+", 1, 1, 0x"+Hexer.tohex(iv)+", 0x"+Hexer.tohex(enckey)+", "+(int)bucket;
                    ws.ExecuteNonQuery();
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Constructs from a console id (SN.XXXXXXXXXXXX or XE.XXXXXXXXXXXX or PC.XXXXXXXXXXXX) and machine id.
        /// If used for a PC machine, the default voucher, a random id, and a new/cached passport will be used.
        /// certHash is a 20 byte sha1 hash of the console certificate, used by xbox360 only.  If null, a default fixed value will be used.
        /// </summary>
        public static MachineEditor CreateOrUseExistingName(string consoleId, byte []certHash, ulong machineId)
        {
            if (certHash==null)
            {
                certHash=DefaultCertHash;
            }

            MachineType consoleType = GetMachineType(consoleId);

            //add t_machines and t_user_names entries
            if (consoleType == MachineType.Xbox360)
            {
                AddTMachineXenonKeysEntry(consoleId, certHash, machineId);
                AddTMachinesEntry(consoleId, machineId);
            }
            else
            {
                Boolean didCreate = AddTUserNamesEntry(consoleId, machineId);
                didCreate = AddTMachinesEntry(consoleId, machineId) || didCreate;

                if(didCreate)
                {
                    if (consoleType == MachineType.PC)
                    {
                        return CreateOrUseExistingPCName(consoleId, machineId, null, null, null);
                    }
                    else if (consoleType == MachineType.Phone)
                    {
                        return CreateOrUseExistingWMName(consoleId, machineId);
                    }
                }
            }

            return FromId(machineId);
        }

        /// <summary> Creates a new xbox360 machine with a random cert hash, so that the second machine using the console id will be assigned a different machine puid. </summary>
        public static MachineEditor CreateDuplicateXbox360(string consoleId)
        {
            ulong machineId=AllocateMachinePuid(MachineType.Xbox360);
            byte []randomHash=new byte[20];
            ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextBytes(randomHash);
            return CreateOrUseExistingName(consoleId, randomHash, machineId);
        }

        /// <summary> Creates a new xbox360 machine, setting up the tables to match how an xbox360 would look before the transition to the xenon machine key table. </summary>
        public static MachineEditor CreateLegacyXbox360()
        {
            string consoleId=GenerateRandomConsoleID(MachineType.Xbox360);
            return CreateLegacyXbox360(consoleId);
        }

        /// <summary> Creates a new xbox360 machine, setting up the tables to match how an xbox360 would look before the transition to the xenon machine key table. </summary>
        public static MachineEditor CreateLegacyXbox360(string consoleId)
        {
            ulong machineId=AllocateMachinePuid(MachineType.Xbox360);

            AddTUserNamesEntry(consoleId, machineId);
            AddTMachinesEntry(consoleId, machineId);

            return FromId(machineId);
        }

        /// <summary>
        /// Constructs from a console id (PC.XXXXXXXXXXXX) and machine id.  Only valid for PC machines.
        /// If voucher is null, the PC test voucher will be used.  If pcId is null a random value will be used.  If passportId is null, a random passport will be created and cached/used.
        /// </summary>
        public static MachineEditor CreateOrUseExistingPCName(string consoleId, System.Nullable<ulong> machineId, string voucher, System.Nullable<ulong> pcId, System.Nullable<ulong> passportId)
        {
            //fix up the voucher, pcid, and passport id
            if (voucher==null)
            {
                voucher="PPPPP-PPPPP-PPPPP-PPPPP-PPPPP";
            }
            byte[] voucherHash = TokendbWS.GetHashForPanoramaVoucher(voucher);

            if (pcId==null)
            {
                pcId=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong();
            }
            byte []pcIdBytes=System.BitConverter.GetBytes((ulong)pcId);

            //look up the machine id... if we have one, we don't need to do anything
            object ret = UodbWS.ExecuteSQLScalar("select bi_machine_puid from t_pc_accounts where bin_voucher_hash=0x" + Hexer.tohex(voucherHash) + " and b_pc_id=0x" + string.Format("{0:X}", pcId), TokendbWS.HashVoucherBytes(voucherHash));
            if (ret!=null)
            {
                return FromId((ulong)(long)ret);
            }

            if (passportId==null)
            {
                passportId=GetCachedPassportId();
            }

            if (machineId==null)
            {
                machineId=AllocateMachinePuid(MachineType.PC);
            }

            if (consoleId==null)
            {
                consoleId=string.Format("PC.{0:X12}", machineId&0x0000ffffffffffff);
            }

            //add t_machines and t_user_names entries
            AddTUserNamesEntry(consoleId, (ulong)machineId);
            AddTMachinesEntry(consoleId, (ulong)machineId);

            //add t_pc_accounts entries
            if (!UodbWS.DoesPCMachineExist(voucherHash, (ulong)pcId))
            {
                using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PartitionType=WstPartitionType.Logical;
                    ws.SetHashVal(TokendbWS.HashVoucherBytes(voucherHash));
                    int bucket=ws.Partition;
                    ws.CommandSql="exec p_xmacs_pc_account_create 0x"+Hexer.tohex(voucherHash)+", 0x"+string.Format("{0:X}",(ulong)pcId)+", "+(long)(ulong)machineId+", "+(short)bucket+", "+(long)(ulong)passportId;
                    ws.ExecuteNonQuery();
                }
            }

            return FromId((ulong)machineId);
        }

        /// <summary>
        /// Constructs from voucher, pcid, and passport id.  Only valid for PC machines.  Voucher should be of the form XXXXX-XXXXX-XXXXX-XXXXX-XXXXX.
        /// </summary>
        public static MachineEditor CreateOrUseExistingPCName(string voucher, ulong pcId, System.Nullable<ulong> passportId)
        {
            byte[] voucherHash = TokendbWS.GetHashForPanoramaVoucher(voucher);

            //look up the machine id... if we have one, we don't need to do anything
            object ret = UodbWS.ExecuteSQLScalar("select bi_machine_puid from t_pc_accounts where bin_voucher_hash=0x" + Hexer.tohex(voucherHash) + " and b_pc_id=0x" + string.Format("{0:X}", pcId), TokendbWS.HashVoucherBytes(voucherHash));
            if (ret!=null)
            {
                return FromId((ulong)(long)ret);
            }

            //generate a console id and puid, then make it
            return CreateOrUseExistingPCName(null, null, voucher, pcId, passportId);
        }

        public static MachineEditor CreateOrUseExistingWMName(string deviceId, ulong machineId)
        {
            if (!UodbWS.DoesWMMachineExist(deviceId, machineId))
            {
                using(WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
                {
                    ws.PartitionType = WstPartitionType.Logical;
                    ws.SetHashVal(deviceId);
                    ws.StoredProc = "p_wm_insert_machine";
                    ws.AddParameter("vc_wmdevice_id", deviceId);
                    ws.AddParameter("bi_machine_puid", machineId);
                    ws.AddParameter("si_hash_bucket", ws.Partition);

                    ws.ExecuteNonQuery();
                }
            }

            return FromId(machineId);
        }

        /// <summary>
        /// Constructs from a console id (SN.XXXXXXXXXXXX or XE.XXXXXXXXXXXX or such).  If it doesn't exist, uses a random machine id.
        /// In the case of xbox360, a default certificate hash will be used.
        /// </summary>
        public static MachineEditor CreateOrUseExistingName(string consoleId)
        {
            return CreateOrUseExistingName(consoleId, null);
        }

        /// <summary>
        /// Constructs from a console id (SN.XXXXXXXXXXXX or XE.XXXXXXXXXXXX or such) and console certificate hash.  If it doesn't exist, uses a random machine id.
        /// certHash is a 20 byte sha1 hash of the console certificate, used by xbox360 only.  If null, a default fixed value will be used.
        /// </summary>
        public static MachineEditor CreateOrUseExistingName(string consoleId, byte []certHash)
        {
            if (certHash==null)
            {
                certHash=DefaultCertHash;
            }

            //see if it already exists (name)
            if (UodbWS.DoesMachineExist(consoleId, certHash))
            {
                return FromId(UodbWS.LookupMachineIDFromConsoleID(consoleId, certHash));
            }

            MachineType machineType=GetMachineType(consoleId);

            //get the puid to use
            ulong puid=0;

            if (machineType==MachineType.PC) //for pc, the puid here matches the console ID, so we don't need to allocate anything
            {
                puid=0xfb00000000000000|Hexer.fromhex(consoleId.Substring(3));
            }
            else if (machineType==MachineType.Phone)
            {
                puid=0xfc00000000000000|Hexer.fromhex(consoleId.Substring(3));
            }

            if (puid==0)
            {
                puid=AllocateMachinePuid(machineType);
            }

            return CreateOrUseExistingName(consoleId, certHash, puid);
        }

        /// <summary> Reserves a new machine puid in npdb for use by a specific machine type. </summary>
        public static ulong AllocateMachinePuid(MachineType type)
        {
            return AllocateMachinePuid(type, 1);
        }

        /// <summary> Reserves a range of new machine puids in npdb for use by a specific machine type. </summary>
        public static ulong AllocateMachinePuid(MachineType type, uint count)
        {
            //we can't allocate xbox.com puids since they aren't real, so just randomly generate one
            if (type==MachineType.XboxCom)
            {
                return 0xffed000000000000 | (RandomEx.GlobalRandGen.NextUlong()&0x0000ffffffffffff);
            }

            //get puid base
            ulong baseid=0xffff000000000000;
            switch (type)
            {
                case MachineType.Xbox1:
                    baseid=0x0009000000000000;
                    break;
                case MachineType.Xbox360:
                    baseid=0xfa00000000000000;
                    break;
                case MachineType.PC:
                    baseid=0xfb00000000000000;
                    break;
                case MachineType.Phone:
                    baseid=0xfc00000000000000;
                    break;
                default:
                    throw new System.ArgumentException("Invalid machine type: "+type);
            }

            using (Npdb npdb=new Npdb())
            {
                npdb.ConnectToServer();
                return npdb.AllocatePuids(0, count, null, baseid);
            }
        }

        /// <summary> Constructs from an machine id, creating the machine in the db if it does not already exist. </summary>
        public static MachineEditor CreateOrUseExistingId(ulong machineId)
        {
            MachineEditor mach=MachineEditor.FromId(machineId);
            if (mach.Exists)
            {
                return mach;
            }

            MachineType mtype=GetMachineType(machineId);
            string cid=GenerateRandomConsoleID(mtype);

            return CreateOrUseExistingName(cid, null, machineId);
        }

        /// <summary>
        /// Creates a new MachineEditor with the Xbox360 machine 
        /// type and a random machine id and console id.
        /// </summary>
        public static MachineEditor CreateNew()
        {
            return CreateNew(MachineType.Xbox360);
        }

        /// <summary>
        /// Creates a new machine editor of the given type with a 
        /// random machine id and random console id.
        /// </summary>
        public static MachineEditor CreateNew(MachineType type)
        {
            byte[] certHash = RandomEx.GlobalRandGen.GenerateRandomBlob(20);
            string consoleId = GenerateRandomConsoleID(type);
            return CreateOrUseExistingName(consoleId, certHash);
        }

        /// <summary> Generates a random valid console ID for a specific machine type for a machine that does not currently exist. </summary>
        public static string GenerateRandomConsoleID(MachineType type)
        {
            String consoleId;
            String prefix = GetConsoleIdPrefix(type);

            do
            {
                if (type == MachineType.PC || type == MachineType.Phone)
                {
                    // For the PC and Phone, the ConsoleId is just the zero 
                    // padded machine id in hex with the appropriate prefix
                    consoleId = string.Format("{0}{1:X12}", prefix, AllocateMachinePuid(type) & 0x0000ffffffffffff);
                }
                else //xbox1 or xbox360
                {
                    //the id itself
                    ulong cidValue = 1 + RandomEx.GlobalRandGen.NextUlong() % 0xffffffffe; //36 bits max
                    string cidString = cidValue.ToString("D11");

                    //the checksum digit
                    int sum = 0;
                    for (int i = 0; i < 11; ++i)
                    {
                        int digit = (int)(cidString[i] - '0');
                        sum += digit;
                    }

                    // ConsoleId = XX.###########C
                    consoleId = prefix + cidString + (sum % 10);
                }
            } while (UodbWS.DoesMachineExist(consoleId, null));

            return consoleId;
        }

        /// <summary> Gets the passport id used to create PC machine accounts in cases where the passport ID is not provided by the caller. </summary>
        public static ulong GetCachedPassportId()
        {
            if (cachedPassportId!=0 || (System.DateTime.UtcNow-cachedPassportDate).TotalMinutes<=60)
            {
                return cachedPassportId;
            }

            lock (cachedPassportLock)
            {
                if (cachedPassportId!=0 || (System.DateTime.UtcNow-cachedPassportDate).TotalMinutes<=60)
                {
                    return cachedPassportId;
                }

                //make the passport user
                ServerTestFramework.LiveService.UserAccount.UacsCommon.PassportUser passportUser=null;
                if (cachedPassportName==null)
                {
                    Global.RO.Debug("Creating a cached passport user...");

                    ServerTestFramework.LiveService.UserAccount.UacsCommon uc = new ServerTestFramework.LiveService.UserAccount.UacsCommon();
                    for (int i=0; i<10; ++i)
                    {
                        try
                        {
                            passportUser = uc.CreatePassportUser();
                            break;
                        }
                        catch (System.Exception e)
                        {
                            if (i==9) throw;
                            Global.RO.Debug("CreatePassportUser failed(will retry):"+e.Message);
                            System.Threading.Thread.Sleep(i*100);
                        }
                    }

                    cachedPassportPassword=passportUser.Password;
                    cachedPassportName=passportUser.MemberName;
                    Global.RO.Debug("Cached passport: "+passportUser.MemberName+" "+passportUser.Password);
                }

                //get their ticket, which will give us their passport id
                byte []ticket;
                byte []key;
                ServerTestFramework.LiveService.Auth.AuthClientBase.GetPassportTicket(cachedPassportName, cachedPassportPassword, out ticket, out key, "MBI_KEY_OLD", ServerTestFramework.LiveService.Auth.AuthClientBase.PassportSite.KdcPanorama); //TODO: Change this policy when we write a new panorama xmacs preauth that encrypts the ticket
                cachedPassportSessionKey=key;
                cachedPassportTicket=ticket;

                if (passportUser!=null)
                {
                    //cachedPassportId=(ulong)System.BitConverter.ToInt64(key, 0); //first 8 bytes has the puid
                    cachedPassportId=passportUser.PassportPuid;
                }
                cachedPassportDate=System.DateTime.UtcNow;
            }

            return cachedPassportId;
        }

        private static ulong cachedPassportId=0;
        private static string cachedPassportName=null;
        private static string cachedPassportPassword=null;
        private static byte []cachedPassportTicket=null;
        private static byte []cachedPassportSessionKey=null;
        private static System.DateTime cachedPassportDate=System.DateTime.MinValue;
        private static object cachedPassportLock=new object();

        /// <summary> Gets the passport login/password used to create PC machine accounts in cases where the passport ID is not provided by the caller. </summary>
        public static void GetCachedPassportLoginInfo(out string userName, out string userPassword)
        {
            GetCachedPassportId();
            userName=cachedPassportName;
            userPassword=cachedPassportPassword;
        }

        /// <summary> Gets the passport login/password used to create PC machine accounts in cases where the passport ID is not provided by the caller. </summary>
        public static void GetCachedPassportTicket(out byte []ticket, out byte []sessionKey)
        {
            GetCachedPassportId();
            ticket=cachedPassportTicket;
            sessionKey=cachedPassportSessionKey;
        }

        /// <summary>
        /// MachineEditors are not created directy.  Use the static
        /// factory methods like CreateNew instead.
        /// </summary>
        private MachineEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the machine

        /// <summary>
        /// Whether the machine actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesMachineExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// ConsoleId of the machine t_machines.
        /// </summary>
        public string ConsoleId
        {
            get
            {
                return GetGenericMachineProperty<string>("vc_serial_num", "consoleid");
            }

            set
            {
                SetGenericMachineProperty("vc_serial_num", "consoleid", value);
            }
        }

        /// <summary> 20 byte sha1 hash of the Xenon Console Certificate.  This only exists for xbox360 and will be null or ignored for anything else. </summary>
        public byte []CertHash
        {
            get
            {
                string cid=ConsoleId;
                if (cid.ToLower().StartsWith("xe."))
                {
                    object ret=UodbWS.ExecuteSQLScalar("select bin_cert_hash from t_machine_xenon_keys where vc_console_id='"+EscapeString(cid)+"' and bi_machine_puid="+(long)Id, cid);
                    if (ret==null)
                    {
                        return null;
                    }

                    return (byte[])ret;
                }
                else
                {
                    return null;
                }
            }

            set
            {
                string cid=ConsoleId;
                if (cid.ToLower().StartsWith("xe."))
                {
                    UodbWS.ExecuteSQLNonQuery("update t_machine_xenon_keys set bin_cert_hash=0x"+Hexer.tohex(value)+" where vc_console_id='"+EscapeString(cid)+"' and bi_machine_puid="+(long)Id, cid);
                }
            }
        }

        /*/// <summary>
        /// Date the machine is blocked from.
        /// THIS IS DEPRECATED and will no longer be used by the service after the 2011 March XSR.  It will be deleted from t_machines shortly after that.
        /// </summary>
        public System.DateTime BlockedDate
        {
            get
            {
                Global.RO.Warn("BlockedDate is deprecated and no longer respected by the service.");
                return GetGenericMachineProperty<System.DateTime>("dt_blocked_date", "blockeddate");
            }

            set
            {
                Global.RO.Warn("BlockedDate is deprecated and no longer respected by the service.");
                SetGenericMachineProperty("dt_blocked_date", "blockeddate", value);
            }
        }*/

        /// <summary>
        /// Date the machine was last reset.
        /// </summary>
        public System.DateTime ResetDate
        {
            get
            {
                return GetGenericMachineProperty<System.DateTime>("dt_reset_date", "resetdate");
            }

            set
            {
                SetGenericMachineProperty("dt_reset_date", "resetdate", value);
            }
        }

        /// <summary>
        /// Whether the machine is a beta user.
        /// TODO: This is deprecated and should NOT be used.  It will be removed after the column is actually deleted from production.
        /// </summary>
        public byte BetaUser
        {
            get
            {
                return GetGenericMachineProperty<byte>("ti_beta_user", "betauser");
            }

            set
            {
                SetGenericMachineProperty("ti_beta_user", "betauser", value);
            }
        }

        /// <summary>
        /// Beta title for the machine.
        /// TODO: This is deprecated and should NOT be used.  It will be removed after the column is actually deleted from production.
        /// </summary>
        public System.Nullable<int> BetaTitle
        {
            get
            {
                return GetGenericNullableMachineProperty<int>("i_beta_title_id", "betatitle");
            }

            set
            {
                SetGenericNullableMachineProperty("i_beta_title_id", "betatitle", value);
            }
        }

        /// <summary>
        /// Console's certificate type.
        /// </summary>
        public int ConsoleCertificateType
        {
            get
            {
                return GetGenericMachineProperty<int>("i_cert_console_type", "certconstype");
            }

            set
            {
                SetGenericMachineProperty("i_cert_console_type", "certconstype", value);
            }
        }

        /// <summary>
        /// Console's certificate part number.
        /// </summary>
        public byte[] ConsoleCertificatePartNumber
        {
            get
            {
                return GetGenericMachineProperty<byte[]>("bin_cert_part_number", "binpartnum");
            }

            set
            {
                SetGenericMachineProperty("bin_cert_part_number", "binpartnum", "0x"+Hexer.tohex(value));
            }
        }

        /// <summary>
        /// Machine's creation date
        /// </summary>
        public System.Nullable<System.DateTime> CreationDate
        {
            get
            {
                return GetGenericNullableMachineProperty<System.DateTime>("dt_creation_date", "creationdate");
            }

            set
            {
                SetGenericNullableMachineProperty("dt_creation_date", "creationdate", value);
            }
        }

        /// <summary>
        /// Hash bucket for the machine (for t_machines).
        /// </summary>
        public short HashBucket
        {
            get
            {
                return GetGenericMachineProperty<short>("si_hash_bucket", "hashbucket");
            }
        }

        /// <summary>
        /// Machine's most recently seen client version, as updated by the xkdc.
        /// </summary>
        public string ClientFlashVersion
        {
            get
            {
                return GetGenericMachineProperty<string>("vc_flash_version", "clientflashversion");
            }

            set
            {
                SetGenericMachineProperty("vc_flash_version", "clientflashversion", value);
            }
        }

        /// <summary>
        /// The date that the client's flash version column was last updated.
        /// </summary>
        public System.Nullable<System.DateTime> ClientFlashVersionChangedDate
        {
            get
            {
                return GetGenericNullableMachineProperty<System.DateTime>("dt_flash_version_change_datetime", "flash_version_change_datetime");
            }

            set
            {
                SetGenericNullableMachineProperty("dt_flash_version_change_datetime", "flash_version_change_datetime", value);
            }
        }

        /// <summary>
        /// Machine's most recently seen region, as updated by the xkdc.
        /// </summary>
        public int ConsoleRegion
        {
            get
            {
                return GetGenericMachineProperty<int>("i_console_region", "consoleRegion");
            }

            set
            {
                SetGenericMachineProperty("i_console_region", "consoleRegion", value);
            }
        }

        /// <summary>
        /// Machine's most recently requested flash update version, as updated by xbos.
        /// </summary>
        public string ClientFlashUpdateVersion
        {
            get
            {
                return GetGenericMachineProperty<string>("vc_update_version", "clientupdateversion");
            }

            set
            {
                SetGenericMachineProperty("vc_update_version", "clientupdateversion", value);
            }
        }

        /// <summary>
        /// The date that the client's flash update version column was last updated.
        /// </summary>
        public System.Nullable<System.DateTime> ClientFlashUpdateVersionChangedDate
        {
            get
            {
                return GetGenericNullableMachineProperty<System.DateTime>("dt_update_version_change_datetime", "update_version_change_datetime");
            }

            set
            {
                SetGenericNullableMachineProperty("dt_update_version_change_datetime", "update_version_change_datetime", value);
            }
        }

        /// <summary>
        /// Generic implementation of returning a property from a machine (or cache if able).
        /// </summary>
        private TypeOfProperty GetGenericMachineProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_machines where bi_machine_puid="+(long)id, id);
            if (ret!=null)
            {
                if (ret==System.DBNull.Value)
                {
                    return default(TypeOfProperty);
                }

                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_machines", columnName, id.ToString());
        }

        /// <summary>
        /// Generic implementation of returning a property from a machine (or cache if able), for columns that may be null.
        /// </summary>
        private System.Nullable<TypeOfProperty> GetGenericNullableMachineProperty<TypeOfProperty>(string columnName, string cacheName)
            where TypeOfProperty:struct
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_machines where bi_machine_puid="+(long)id, id);
            if (ret!=null)
            {
                if (ret==System.DBNull.Value)
                {
                    return null;
                }

                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_machines", columnName, id.ToString());
        }

        /// <summary>
        /// Generic implementation of setting a property in a machine.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetGenericMachineProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            if (value==null)
            {
                UodbWS.ExecuteSQLNonQuery("update t_machines set "+columnName+"=null where bi_machine_puid="+(long)id, id);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("update t_machines set "+columnName+"='"+EscapeString(value.ToString())+"' where bi_machine_puid="+(long)id, id);
            }
        }

        /// <summary>
        /// Generic implementation of setting a property in a machine for columns that may be null.  The value must be convertible to a string in a way that SQL understands, or null.
        /// </summary>
        private void SetGenericNullableMachineProperty<TypeOfProperty>(string columnName, string cacheName, System.Nullable<TypeOfProperty> value)
            where TypeOfProperty:struct
        {
            if (value==null)
            {
                UodbWS.ExecuteSQLNonQuery("update t_machines set "+columnName+"=null where bi_machine_puid="+(long)id, id);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("update t_machines set "+columnName+"='"+EscapeString(value.ToString())+"' where bi_machine_puid="+(long)id, id);
            }

            SetCacheEntry(cacheName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Machine (id=0)";
            }
            else
            {
                return string.Format("Machine 0x{0:X}", id);
            }
        }

        //Long string containing every field of the machine.  This call is expensive, as it makes many db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Machine 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    ret+="\nConsoleId="+ConsoleId;
                    ret+="\nResetDate="+ResetDate;
                    ret+="\nConsoleCertificateType="+ConsoleCertificateType;
                    ret+="\nConsoleCertificatePartNumber=0x"+Hexer.tohex(ConsoleCertificatePartNumber);
                    ret+="\nCreationDate="+CreationDate;
                    ret+="\nClientFlashVersion="+ClientFlashVersion;
                    ret+="\nConsoleRegion="+ConsoleRegion;
                    return ret;
                }
            }
        }

        #region Helpers and Crypto Magic
        //mostly taken from our old dbposter

        private static void GenerateKey(byte[] kek, byte[] rawkey, out byte[] iv, out byte[] enckey)
        {
            RijndaelManaged aes = new RijndaelManaged();
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Padding = PaddingMode.None;
            aes.GenerateIV();
            iv = aes.IV;

            enckey = new byte[16];
            System.IO.MemoryStream keystream = new System.IO.MemoryStream(enckey);
            CryptoStream cs = new CryptoStream(keystream, aes.CreateEncryptor(kek, iv), CryptoStreamMode.Write);
            cs.Write(rawkey, 0, 16);
            cs.Close();
        }

        public static byte[] DecryptKey(byte[] iv, byte[] enckey)
        {
            byte []kek=ServiceKeys.GetServiceKey(ServiceKeys.Key_KEK);
            return DecryptKey(kek, iv, enckey);
        }

        public static byte[] DecryptKey(byte[] kek, byte[] iv, byte[] enckey)
        {
            RijndaelManaged aes = new RijndaelManaged();
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Padding = PaddingMode.None;
            aes.GenerateIV();
            aes.IV=iv;

            byte []rawkey=new byte[16];
            System.IO.MemoryStream keystream = new System.IO.MemoryStream(rawkey);
            CryptoStream cs = new CryptoStream(keystream, aes.CreateDecryptor(kek, iv), CryptoStreamMode.Write);
            cs.Write(enckey, 0, 16);
            cs.Close();

            return rawkey;
        }

        private static byte[] GenSppa1(string name, byte[] key)
        {
            byte[] hashablename = MakeHashableName(name);

            // Compute SPPA1
            HMACSHA1 hmac = new HMACSHA1(key);
            CryptoStream cs = new CryptoStream(System.IO.Stream.Null, hmac, CryptoStreamMode.Write);
            cs.Write(hashablename, 0, hashablename.Length);
            cs.Close();

            SHA1 sha = new SHA1Managed();
            byte[] shahmac = sha.ComputeHash(hmac.Hash);
            hmac.Clear();
            sha.Clear();
            return shahmac;
        }

        private static byte[] GenPpa2(string name, byte[] key)
        {
            byte[] hashablename = MakeHashableName(name);
            byte[] doublename = new byte[32];
            hashablename.CopyTo(doublename, 0);
            hashablename.CopyTo(doublename, 16);

            HMACSHA1 hmac = new HMACSHA1(key);
            byte[] longppa2 = hmac.ComputeHash(doublename);
            hmac.Clear();

            byte[] ppa2 = new byte[8];
            for (int i = 0; i < 8; i++)
                ppa2[i] = longppa2[i];

            return ppa2;
        }

        private static byte[] MakeHashableName(string s)
        {
            byte[] tempbytes = new System.Text.ASCIIEncoding().GetBytes(s.ToUpper());

            byte[] data = new byte[16];
            tempbytes.CopyTo(data, 0);

            return data;
        }

        /// <summary>
        /// Completely removes a machine from existance.
        /// </summary>
        public void CompletelyRemoveMachine()
        {
            string query="delete from t_subscriptions where bi_primary_puid="+(long)id+"\n";
            query+="delete from t_user_licenses where bi_machine_id="+(long)id+"\n";
            UodbWS.ExecuteSQLNonQuery(query, null);

            query = "delete from t_dmp_purchase_transactions where bi_machine_puid=" + (long)id + "\n";
            query+= "delete from t_user_license_pending_dmp_reporting where bi_machine_puid=" + (long)id + "\n";
            query+="delete from t_user_offer_instance_purchases where bi_machine_puid="+(long)id+"\n";
            UserCommercedbWS.ExecuteSQLNonQuery(query, null);

            query="delete from t_machine_security_information where bi_machine_id="+(long)id+"\n";
            query+="delete from t_machine_title_activations where bi_machine_puid="+(long)id+"\n";
            query+="delete from t_machine_trial_count where bi_machine_id="+(long)id+"\n";
            query+="delete from t_pc_accounts where bi_machine_puid="+(long)id+"\n";
            query+="delete from t_machine_beta_groups where bi_machine_puid="+(long)id+"\n";
            UodbWS.ExecuteSQLNonQuery(query, null);

            string cid=null;
            if (Exists)
            {
                cid=ConsoleId;
                string cidWithPrefix=cid; //if it does not start with **., it's xbox1 and needs the prefix added
                if (cidWithPrefix.Length>=3 && cidWithPrefix[2]!='.') cidWithPrefix="SN."+cidWithPrefix;

                query="delete from t_user_keys where vc_gamertag='"+cidWithPrefix+"'\n";
                query+="delete from t_xenon_user_keys where vc_gamertag='"+cidWithPrefix+"'\n";
                query+="delete from t_machine_xenon_keys where vc_console_id='"+cidWithPrefix+"' and bi_machine_puid="+(long)id+"\n";
                query+="delete from t_user_names where vc_gamertag='"+cidWithPrefix+"'\n";
                UodbWS.ExecuteSQLNonQuery(query, null);
            }
            else
            {
                query="delete from t_user_keys where vc_gamertag in (select vc_gamertag from t_user_names where bi_user_puid="+(long)id+")\n";
                query+="delete from t_xenon_user_keys where vc_gamertag in (select vc_gamertag from t_user_names where bi_user_puid="+(long)id+")\n";
                query+="delete from t_user_names where vc_gamertag in (select vc_gamertag from t_user_names where bi_user_puid="+(long)id+")\n";
                UodbWS.ExecuteSQLNonQuery(query, null);
            }

            UodbWS.ExecuteSQLNonQuery("delete from t_machines where bi_machine_puid="+(long)id, null);

            UodbWS.ExecuteSQLNonQuery("delete from t_user_names where bi_user_puid="+(long)id, null);
        }

        /// <summary>
        /// Set's the machines key's input vector, which is 16 bytes long.
        /// </summary>
        public void SetIV(byte []iv)
        {
            UodbWS.ExecuteSQLNonQuery("update t_user_keys set bin_iv=0x"+Hexer.tohex(iv)+" where vc_gamertag='"+EscapeString(ConsoleId)+"'", ConsoleId); //for legacy machine rows
            UodbWS.ExecuteSQLNonQuery("update t_machine_xenon_keys set bin_iv=0x"+Hexer.tohex(iv)+" where vc_console_id='"+EscapeString(ConsoleId)+"' and bi_machine_puid="+(long)id, ConsoleId);
        }

        /// <summary>
        /// Set's the machines encrypted key, which is 16 bytes long.
        /// </summary>
        public void SetKey(byte []password)
        {
            UodbWS.ExecuteSQLNonQuery("update t_user_keys set bin_key=0x"+Hexer.tohex(password)+" where vc_gamertag='"+EscapeString(ConsoleId)+"'", ConsoleId); //for legacy machine rows
            UodbWS.ExecuteSQLNonQuery("update t_machine_xenon_keys set bin_key=0x"+Hexer.tohex(password)+" where vc_console_id='"+EscapeString(ConsoleId)+"' and bi_machine_puid="+(long)id, ConsoleId);
        }

        /// <summary>
        /// Get's the machines raw key, which for tests we just calculate from their console ID.
        /// </summary>
        public byte[] CalculateKey()
        {
            //!TODO: Should factor in cert hash somehow so we don't have identical keys for the same console ID
            bool isXeKey=!((Id&0xffff000000000000)==0x0009000000000000);
            return ServerTestFramework.LiveService.Auth.AuthContext.CalculateKeyFromGamertag(GetDecoratedConsoleId(), isXeKey);
        }

        /// <summary> Retrieves the encrypted session key for the machine. </summary>
        public byte[] GetEncryptedKey()
        {
            byte []key=null;

            if ((Id&0xfa00000000000000) == 0xfa00000000000000) //xbox360 uses a different table normally
            {
                key=(byte[])UodbWS.ExecuteSQLScalar("select bin_key from t_machine_xenon_keys where vc_console_id='"+EscapeString(ConsoleId)+"' and bi_machine_puid="+(long)id, ConsoleId);
            }

            if (key==null) //other platforms, or old xbox360 machine that haven't yet migrated
            {
                key=(byte[])UodbWS.ExecuteSQLScalar("select bin_key from t_user_keys where vc_gamertag='"+EscapeString(ConsoleId)+"'", ConsoleId);
            }

            return key;
        }

        /// <summary>
        /// Set's the machine's ppa2 entry, which is 8 bytes long.
        /// </summary>
        public void SetPPA2(byte []ppa2)
        {
            UodbWS.ExecuteSQLNonQuery("update t_user_keys set bin_ppa2=0x"+Hexer.tohex(ppa2)+" where vc_gamertag='"+EscapeString(ConsoleId)+"'", ConsoleId);
        }

        /// <summary>
        /// Set's the machines's sppa1 entry, which is 20 bytes long.
        /// </summary>
        public void SetSPPA1(byte []sppa1)
        {
            UodbWS.ExecuteSQLNonQuery("update t_user_keys set bin_sppa1=0x"+Hexer.tohex(sppa1)+" where vc_gamertag='"+EscapeString(ConsoleId)+"'", ConsoleId);
        }

        /// <summary> Creates or replaces the genealogy entry for the machine. </summary>
        public void SetGenealogyEntry(bool isActive, int sequenceNumber, string onlineKey, byte []key)
        {
            string cid=ConsoleId;
            string sppa1String="0x"+Hexer.tohex(GenSppa1(cid, key));

            StaticNpdb.ExecuteNonQuery("use genealogy; delete from OnlineGaming where SerialNumber='"+cid+"' and SPPA1="+sppa1String+"; insert into OnlineGaming (SerialNumber, PartNumber, OnlineKey, OnlineKeyVer, MACAddr, GameRegionCode, TVRegionCode, IsActive, PPA2, SPPA1, FirstAppeared, LastUpdated, SequenceNumber, SequenceChangeDate) values ('"+cid+"', 'F23-00061', '"+onlineKey+"', '0001', '000000000000', '00000001', '00000000', '"+(isActive?"1":"0")+"', 0x"+Hexer.tohex(GenPpa2(cid, key))+", "+sppa1String+", getutcdate(), getutcdate(), "+sequenceNumber+", getutcdate())");
        }

        /// <summary> Returns the ConsoleID with any decorations attached. </summary>
        public string GetDecoratedConsoleId()
        {
            string cid=ConsoleId;
            if (cid[2]!='.') //xbox1 is not decorated in t_machines
            {
                cid="SN."+cid;
            }
            return cid;
        }

        /// <summary> Returns the SCode that is computed from the CertHash.  Only applicable to Xbox360. </summary>
        public byte[] ComputeSCodeBytes()
        {
            byte []certHash=CertHash;
            if (certHash==null || certHash.Length==0)
            {
                return null;
            }

            //scode is the first 7 bytes of the certificate hash then a 1 byte checksum of the nibbles
            byte[] scode=new byte[8];
            for (int digit=0; digit<7; ++digit)
            {
                scode[digit]=certHash[digit];
            }

            uint checksumLow=0;
            uint checksumHigh=0;
            for (int digit=0; digit<7; ++digit)
            {
                unchecked
                {
                    checksumLow+=(uint)(scode[digit]&0x0f);
                    checksumHigh+=(uint)((scode[digit]&0xf0)>>4);
                }
            }

            scode[7]=(byte)((checksumLow&0x0f)|((checksumHigh&0x0f)<<4));
            return scode;
        }

        /// <summary> Returns the SCode that is computed from the CertHash.  Only applicable to Xbox360. </summary>
        public string ComputeSCode()
        {
            byte []scodeBytes=ComputeSCodeBytes();
            if (scodeBytes==null || scodeBytes.Length!=8)
            {
                return null;
            }

            string scode="";
            for (int segments=0; segments<4; ++segments)
            {
                if (scode.Length>0)
                {
                    scode+="-";
                }

                scode+=string.Format("{0:X2}", scodeBytes[segments*2+0]);
                scode+=string.Format("{0:X2}", scodeBytes[segments*2+1]);
            }
            return scode;
        }

        #endregion

        #region Adjust "assets" of the machine

        public struct MachineBanStatus: System.IEquatable<MachineBanStatus>
        {
            public ulong MachineId;
            public int ReasonCode; //reason for the ban
            public System.DateTime StartDate; //date the ban starts
            public System.DateTime EndDate; //date the ban ends
            public short HashBucket;

            public MachineBanStatus(ulong id, int reason, System.DateTime start, System.DateTime end)
            {
                MachineId=id;
                ReasonCode=reason;
                StartDate=start;
                EndDate=end;
                HashBucket=(short)UodbWS.GetHashBucket(id);
            }

            public override bool Equals(object other)
            {
                if(!(other is MachineBanStatus))
                {
                    return false;
                }

                return Equals((MachineBanStatus)other);
            }

            public bool Equals(MachineBanStatus other)
            {
                return MachineId==other.MachineId &&
                    ReasonCode==other.ReasonCode &&
                    System.Math.Abs((StartDate-other.StartDate).TotalMilliseconds)<10 &&
                    System.Math.Abs((EndDate-other.EndDate).TotalMilliseconds)<10 &&
                    HashBucket==other.HashBucket;
            }

            public override int GetHashCode()
            {
                return unchecked((int)MachineId^ReasonCode);
            }

            public override string ToString()
            {
                return "MachineBanStatus(MachineId="+string.Format("0x{0:X}", MachineId)+" ReasonCode="+string.Format("0x{0:X}", ReasonCode)+" StartDate="+StartDate+" EndDate="+EndDate+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Removes all machine bans from this machine.  This does not remove console bans. </summary>
        public void RemoveAllMachineBans()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_machine_banned where bi_machine_puid="+(long)Id, Id);
        }

        /// <summary> Adds or updates a machine ban for this machine using the default reason forever.  This does not add a console ban. </summary>
        public void BanMachine()
        {
            MachineBanStatus bs=new MachineBanStatus(Id, unchecked((int)0x8015190D), System.DateTime.UtcNow-new System.TimeSpan(0, 5, 0), System.DateTime.MaxValue);
            BanMachine(bs);
        }

        /// <summary> Adds or updates a machine ban for this machine.  A machine may be banned for multiple reasons.  This does not add a console ban. </summary>
        public void BanMachine(int ReasonCode, System.DateTime start, System.DateTime end)
        {
            MachineBanStatus bs=new MachineBanStatus(Id, ReasonCode, start, end);
            BanMachine(bs);
        }

        /// <summary> Adds or updates a machine ban for this machine.  A machine may be banned for multiple reasons.  This does not add a console ban. </summary>
        public static void BanMachine(MachineBanStatus ban)
        {
            string query=QueryGenerator.GenerateUpdateOrInsert("t_machine_banned",
                                                  new string[]{"bi_machine_puid", "i_reason_code", "dt_start",    "dt_end",    "si_hash_bucket"},
                                                  new object[]{ban.MachineId,     ban.ReasonCode,  ban.StartDate, ban.EndDate, ban.HashBucket},
                                                  new string[]{"bi_machine_puid", "i_reason_code"});
            UodbWS.ExecuteSQLNonQuery(query, ban.MachineId);
        }

        /// <summary> Retrieves all machine bans for this machine, sorted by ban reason ascending.  This does not retrieve console bans. </summary>
        public MachineBanStatus[] GetAllMachineBans()
        {
            System.Collections.Generic.List<MachineBanStatus> bans=new System.Collections.Generic.List<MachineBanStatus>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                WebstoreDB.SetHashValue(ws, Id);
                ws.CommandSql="select i_reason_code, dt_start, dt_end, si_hash_bucket from t_machine_banned where bi_machine_puid="+(long)id+" order by i_reason_code";

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        MachineBanStatus bs=new MachineBanStatus();
                        bs.MachineId=Id;
                        bs.ReasonCode=(int)reader[0];
                        bs.StartDate=(System.DateTime)reader[1];
                        bs.EndDate=(System.DateTime)reader[2];
                        bs.HashBucket=(short)reader[3];

                        bans.Add(bs);
                    }
                }
            }

            return bans.ToArray();
        }

        public struct MachineBanHistory
        {
            public ulong MachineId;
            public System.DateTime ChangeTime;
            public int ReasonCode;
            public System.DateTime StartDate;
            public System.DateTime EndDate;
            public short HashBucket;

            public MachineBanHistory(ulong id, System.DateTime changeTime, int reason, System.DateTime start, System.DateTime end)
            {
                MachineId=id;
                ChangeTime=changeTime;
                ReasonCode=reason;
                StartDate=start;
                EndDate=end;
                HashBucket=(short)UodbWS.GetHashBucket(id);
            }

            public override string ToString()
            {
                return "MachineBanHistory(MachineId="+string.Format("0x{0:X}", MachineId)+" ChangeTime="+ChangeTime+" ReasonCode="+string.Format("0x{0:X}", ReasonCode)+" StartDate="+StartDate+" EndDate="+EndDate+" HashBucket="+HashBucket+")";
            }
        }

        /// <summary> Retrieves all machine ban history for this machine.  This does not retrieve console ban history. </summary>
        public MachineBanHistory[] GetAllMachineBanHistories()
        {
            System.Collections.Generic.List<MachineBanHistory> bans=new System.Collections.Generic.List<MachineBanHistory>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                WebstoreDB.SetHashValue(ws, Id);
                ws.CommandSql="select dt_timestamp, i_reason_code, dt_start, dt_end, si_hash_bucket from t_machine_banned_history where bi_machine_puid="+(long)id;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        MachineBanHistory bs=new MachineBanHistory();
                        bs.MachineId=Id;
                        bs.ChangeTime=(System.DateTime)reader[0];
                        bs.ReasonCode=(int)reader[1];
                        bs.StartDate=(System.DateTime)reader[2];
                        bs.EndDate=(System.DateTime)reader[3];
                        bs.HashBucket=(short)reader[4];

                        bans.Add(bs);
                    }
                }
            }

            return bans.ToArray();
        }

        #endregion

        /// <summary> Converts an AuthContext client type to a MachineType. </summary>
        public static MachineType AuthClientTypeToMachineType(ServerTestFramework.LiveService.Auth.AuthContext.ClientTypes clientType)
        {
            if (clientType==ServerTestFramework.LiveService.Auth.AuthContext.ClientTypes.Xbox) return MachineType.Xbox1;
            else if (clientType==ServerTestFramework.LiveService.Auth.AuthContext.ClientTypes.Xenon) return MachineType.Xbox360;
            else if (clientType==ServerTestFramework.LiveService.Auth.AuthContext.ClientTypes.XenonBackCompat) return MachineType.Xbox360;
            else if (clientType==ServerTestFramework.LiveService.Auth.AuthContext.ClientTypes.Panorama) return MachineType.PC;
            else
            {
                throw new System.Exception("Unhandled client type: "+clientType);
            }
        }
    };
}
