using xonline.common.service;
using xonline.xuser.soap;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

//!NOTE: This file is copied straight from the XMachine tests.  At some point we should consider finding a common place for this instead of copying it...

namespace XUserTests
{
    /// <summary> Represents a group of tests than need to be tested with the database double write enabled/disabled.  Sets the XUser double write setting and then reloads the config on the service. </summary>
    public class GreaterDoubleWriteTestGroup: TestNode
    {
        private bool enabled;
        private SettingState doubleWriteSetting=null;

        public override void PreRun()
        {
            enabled=(bool)MyValues[0];
            doubleWriteSetting=Global.XEnv.OverrideSetting("ALL", "ALL", xonline.common.config.Setting.xuser_doubleWriteHistory, enabled.ToString());

            CreateContextData();
            SetContextData("DoubleWriteEnabled", enabled);

            XUserTestUtil.ReloadConfig();
        }

        public override void PostRun()
        {
            if (doubleWriteSetting!=null)
            {
                Global.XEnv.RestoreOverrideSettingState(doubleWriteSetting);
                doubleWriteSetting=null;

                XUserTestUtil.ReloadConfig();
            }
        }

        protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
        {
            instances.Add(new CompoundCaseAttribute("DoubleWriteEnabled", true));
            instances.Add(new CompoundCaseAttribute("DoubleWriteDisabled", false));
        }

        public static bool IsDoubleWrite(TestNode node)
        {
            return (bool)node.GetContextData("DoubleWriteEnabled");
        }
    }

    // --

    public class HistoryCommon: TestNode
    {
        public static ulong TruncateXboxComMachinePuid(ulong puid)
        {
            return (ulong)TruncateXboxComMachinePuid((ulong?)puid);
        }

        public static ulong? TruncateXboxComMachinePuid(ulong ?puid)
        {
            if (puid==null)
            {
                return null;
            }
            else if ((((ulong)puid)&0xffff000000000000)==0xffed000000000000)
            {
                return 0xffed000000000000;
            }
            else
            {
                return puid;
            }
        }

        public static bool NullableDatetimeEquals(System.DateTime ?left, System.DateTime ?right, int tolleranceInMs)
        {
            if (left==null || right==null)
            {
                return (left==right);
            }
            else
            {
                return System.Math.Abs(((System.DateTime)left-(System.DateTime)right).TotalMilliseconds)<=tolleranceInMs;
            }
        }

        // --

        public static string HistorySummaryStringer(HistorySummary hist)
        {
            if (hist==null)
            {
                return "";
            }

            return "HistorySummary(First="+hist.First+" Last="+hist.Last+" Total="+hist.Total+" Unique="+hist.Unique+")";
        }

        public static string HistorySummaryStringer(object hist)
        {
            if (hist is HistorySummary)
            {
                return HistorySummaryStringer((HistorySummary)hist);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(hist);
            }
        }

        public static bool HistorySummaryEquals(HistorySummary left, HistorySummary right)
        {
            return NullableDatetimeEquals(left.First, right.First, 1) &&
                NullableDatetimeEquals(left.Last, right.Last, 1) &&
                left.Total==right.Total &&
                left.Unique==right.Unique;
        }

        // --

        public static string HistoryDetailsStringer(HistoryDetails hist)
        {
            if (hist==null)
            {
                return "";
            }

            return "HistoryDetails(UserPuid="+string.Format("0x{0:X}", hist.UserPuid)+" MachinePuid="+string.Format("0x{0:X}", hist.MachinePuid)+" IpAddress="+hist.IpAddress+" Timestamp="+hist.Timestamp+" Result="+string.Format("0x{0:X}", hist.Result)+" Reason="+(int)hist.Reason+/*" Details="+hist.Details+*/")";
        }

        public static string HistoryDetailsStringer(object hist)
        {
            if (hist is HistoryDetails)
            {
                return HistoryDetailsStringer((HistoryDetails)hist);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(hist);
            }
        }

        public static bool HistoryDetailsEquals(HistoryDetails left, HistoryDetails right)
        {
            return left.UserPuid==right.UserPuid &&
                left.MachinePuid==right.MachinePuid &&
                left.IpAddress==right.IpAddress &&
                NullableDatetimeEquals(left.Timestamp, right.Timestamp, 1) &&
                left.Result==right.Result &&
                left.Reason==right.Reason; // &&
                //left.Details==right.Details;
        }

        // --

        public static string GamertagHistoryDetailsStringer(GamertagHistoryDetails hist)
        {
            if (hist==null)
            {
                return "";
            }

            return "GamertagHistoryDetails(OldGamertag="+hist.OldGamertag+" NewGamertag="+hist.NewGamertag+" "+HistoryDetailsStringer(hist)+")";
        }

        public static string GamertagHistoryDetailsStringer(object hist)
        {
            if (hist is GamertagHistoryDetails)
            {
                return GamertagHistoryDetailsStringer((GamertagHistoryDetails)hist);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(hist);
            }
        }

        public static bool GamertagHistoryDetailsEquals(GamertagHistoryDetails left, GamertagHistoryDetails right)
        {
            return left.OldGamertag==right.OldGamertag &&
                left.NewGamertag==right.NewGamertag &&
                HistoryDetailsEquals(left, right);
        }

        // --

        public static string GamertagHistoryStringer(GamertagHistory hist)
        {
            if (hist==null)
            {
                return "";
            }

            return "GamertagHistory("+HistorySummaryStringer(hist)+" Details=("+StringUtils.MakeDeliminatorSeparatedList(hist.Details, ", ", GamertagHistoryDetailsStringer)+"))";
        }

        public static string GamertagHistoryStringer(object hist)
        {
            if (hist is GamertagHistory)
            {
                return GamertagHistoryStringer((GamertagHistory)hist);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(hist);
            }
        }

        public static void VerifyGamertagHistory(GamertagHistory expect, GamertagHistory got)
        {
            ValueCheck.TestAllUnordered("GamertagHistory.HistorySummary", new HistorySummary[]{expect}, new HistorySummary[]{got}, HistoryCommon.HistorySummaryEquals, HistoryCommon.HistorySummaryStringer);
            ValueCheck.TestAllUnordered("GamertagHistory.Details", expect.Details, got.Details, HistoryCommon.GamertagHistoryDetailsEquals, HistoryCommon.GamertagHistoryDetailsStringer);
        }

        // --

        public static string PassportHistoryDetailsStringer(PassportHistoryDetails hist)
        {
            if (hist==null)
            {
                return "";
            }

            return "PassportHistoryDetails(OldPassportPuid="+string.Format("0x{0:X}", hist.OldPassportPuid)+" NewPassportPuid="+string.Format("0x{0:X}", hist.NewPassportPuid)+" "+HistoryDetailsStringer(hist)+")";
        }

        public static string PassportHistoryDetailsStringer(object hist)
        {
            if (hist is PassportHistoryDetails)
            {
                return PassportHistoryDetailsStringer((PassportHistoryDetails)hist);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(hist);
            }
        }

        public static bool PassportHistoryDetailsEquals(PassportHistoryDetails left, PassportHistoryDetails right)
        {
            return left.OldPassportPuid==right.OldPassportPuid &&
                left.NewPassportPuid==right.NewPassportPuid &&
                HistoryDetailsEquals(left, right);
        }

        // --

        public static string PassportHistoryStringer(PassportHistory hist)
        {
            if (hist==null)
            {
                return "";
            }

            return "PassportHistory("+HistorySummaryStringer(hist)+" Details=("+StringUtils.MakeDeliminatorSeparatedList(hist.Details, ", ", PassportHistoryDetailsStringer)+"))";
        }

        public static string PassportHistoryStringer(object hist)
        {
            if (hist is PassportHistory)
            {
                return PassportHistoryStringer((PassportHistory)hist);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(hist);
            }
        }

        public static void VerifyPassportHistory(PassportHistory expect, PassportHistory got)
        {
            ValueCheck.TestAllUnordered("PassportHistory.HistorySummary", new HistorySummary[]{expect}, new HistorySummary[]{got}, HistoryCommon.HistorySummaryEquals, HistoryCommon.HistorySummaryStringer);
            ValueCheck.TestAllUnordered("PassportHistory.Details", expect.Details, got.Details, HistoryCommon.PassportHistoryDetailsEquals, HistoryCommon.PassportHistoryDetailsStringer);
        }

        // --

        public static string RecoveryHistoryDetailsStringer(RecoveryHistoryDetails hist)
        {
            if (hist==null)
            {
                return "";
            }

            return "RecoveryHistoryDetails(PassportPuid="+string.Format("0x{0:X}", hist.PassportPuid)+" "+HistoryDetailsStringer(hist)+")";
        }

        public static string RecoveryHistoryDetailsStringer(object hist)
        {
            if (hist is RecoveryHistoryDetails)
            {
                return RecoveryHistoryDetailsStringer((RecoveryHistoryDetails)hist);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(hist);
            }
        }

        public static bool RecoveryHistoryDetailsEquals(RecoveryHistoryDetails left, RecoveryHistoryDetails right)
        {
            return left.PassportPuid==right.PassportPuid &&
                HistoryDetailsEquals(left, right);
        }

        // --

        public static string RecoveryHistoryStringer(RecoveryHistory hist)
        {
            if (hist==null)
            {
                return "";
            }

            return "RecoveryHistory("+HistorySummaryStringer(hist)+" Details=("+StringUtils.MakeDeliminatorSeparatedList(hist.Details, ", ", RecoveryHistoryDetailsStringer)+"))";
        }

        public static string RecoveryHistoryStringer(object hist)
        {
            if (hist is RecoveryHistory)
            {
                return RecoveryHistoryStringer((RecoveryHistory)hist);
            }
            else
            {
                return StringUtils.MakeDeliminatorSeparatedListDefaultStringer(hist);
            }
        }

        public static void VerifyRecoveryHistory(RecoveryHistory expect, RecoveryHistory got)
        {
            ValueCheck.TestAllUnordered("RecoveryHistory.HistorySummary", new HistorySummary[]{expect}, new HistorySummary[]{got}, HistoryCommon.HistorySummaryEquals, HistoryCommon.HistorySummaryStringer);
            ValueCheck.TestAllUnordered("RecoveryHistory.Details", expect.Details, got.Details, HistoryCommon.RecoveryHistoryDetailsEquals, HistoryCommon.RecoveryHistoryDetailsStringer);
        }
    }

    // --

    public abstract class LogAccumulatorAndCaller<CallType, DbType>
    {
        private System.Collections.Generic.Dictionary<ulong, System.Collections.Generic.List<DbType>> expectedLogs=new System.Collections.Generic.Dictionary<ulong, System.Collections.Generic.List<DbType>>();

        public abstract DbType ConvertCallTypeToDbType(CallType log);
        public abstract DbType[] GetActualRowsFromDb(ulong userPuid, bool hitSecHistoryDbInsteadOfUodb);
        public abstract ulong GetUserPuid(CallType log);
        public abstract ulong GetUserPuid(DbType log);
        public abstract void SetHashBucket(DbType log, short bucket);

        public delegate void CallDelegate(CallType data);
        public void CallAndAccumulate(CallDelegate method, CallType data)
        {
            ulong userPuid=0;
            if (data!=null)
            {
                userPuid=GetUserPuid(data);

                if (!expectedLogs.ContainsKey(userPuid))
                {
                    expectedLogs.Add(userPuid, new System.Collections.Generic.List<DbType>());
                }
            }

            method(data);

            //db should only be written to if the call succeeded

            if (data!=null)
            {
                expectedLogs[userPuid].Add(ConvertCallTypeToDbType(data));
            }
        }

        public void Verify(bool isDoubleWriteEnabled)
        {
            foreach (ulong userPuid in expectedLogs.Keys)
            {
                DbType []actualLogsInUodb=GetActualRowsFromDb(userPuid, false);
                DbType []actualLogsInSecHistoryDb=GetActualRowsFromDb(userPuid, true);

                Global.RO.Debug("Rows for user 0x"+string.Format("{0:X}", userPuid)+" in Uodb: "+actualLogsInUodb.Length);
                Global.RO.Debug("Rows for user 0x"+string.Format("{0:X}", userPuid)+" in SecUserHistoryDb: "+actualLogsInSecHistoryDb.Length);

                if (isDoubleWriteEnabled)
                {
                    FixHashBucket(expectedLogs[userPuid], false);
                    ValueCheck.TestAllUnordered<DbType>("Rows in Uodb for user 0x"+string.Format("{0:X}", userPuid), expectedLogs[userPuid], actualLogsInUodb);
                    FixHashBucket(expectedLogs[userPuid], true);
                    ValueCheck.TestAllUnordered<DbType>("Rows in SecUserHistoryDb for user 0x"+string.Format("{0:X}", userPuid), expectedLogs[userPuid], actualLogsInSecHistoryDb);
                }
                else
                {
                    FixHashBucket(expectedLogs[userPuid], false);
                    ValueCheck.TestAllUnordered<DbType>("Rows in Uodb for user 0x"+string.Format("{0:X}", userPuid), new DbType[0], actualLogsInUodb);
                    FixHashBucket(expectedLogs[userPuid], true);
                    ValueCheck.TestAllUnordered<DbType>("Rows in SecUserHistoryDb for user 0x"+string.Format("{0:X}", userPuid), expectedLogs[userPuid], actualLogsInSecHistoryDb);
                }
            }
        }

        private void FixHashBucket(System.Collections.Generic.IEnumerable<DbType> entries, bool forSecHistoryDbInsteadOfUodb)
        {
            foreach (DbType dbt in entries)
            {
                ulong userPuid=GetUserPuid(dbt);
                if (forSecHistoryDbInsteadOfUodb)
                {
                    SetHashBucket(dbt, (short)WebstoreDB.GetHashBucket(xonline.common.config.ConfigUtil.SecUserHistoryWebstoreApp, userPuid));
                }
                else
                {
                    SetHashBucket(dbt, (short)UodbWS.GetHashBucket(userPuid));
                }
            }
        }
    }
}
