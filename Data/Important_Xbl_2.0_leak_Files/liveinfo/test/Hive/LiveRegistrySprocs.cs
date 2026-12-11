using System;
using System.Data.SqlClient;
using System.Text;

using ServerTestFramework;
using ServerTestFramework.Database;

using xonline.common.utilities2;
using ServerTestFramework.Utilities;

namespace Hive.Functional
{
    [TestGroup]
    public class LiveRegistrySprocs : TestNode
    {
        private class LiveRegistrySetting : IEquatable<LiveRegistrySetting>
        {
            public LiveRegistrySetting(SqlDataReader reader)
                : this((string)reader[0], SafeReadInt16(reader, 1), SafeReadInt16(reader, 2), (byte)reader[3], (string)reader[4], MungeValue((string)reader[5]), (Guid)reader[6])
            {
            }

            public static LiveRegistrySetting FromObject(object o)
            {
                return new LiveRegistrySetting((object[])o);
            }

            private LiveRegistrySetting(object[] objects)
                : this((string)objects[0], (Int16)objects[1], (Int16)objects[2], (byte)objects[3], (string)objects[4], (string)objects[5], SafeGuidFromString((string)objects[6]))
            {
            }

            private LiveRegistrySetting(string clientConfig, Int16? build, Int16? qfe, byte betaMachine, string setting, string value, Guid? betaGroupId)
            {
                ClientConfig = clientConfig;
                Build = build;
                Qfe = qfe;
                BetaMachine = betaMachine;
                Setting = setting;
                Value = value;
                BetaGroupId = betaGroupId;
            }

            public override int GetHashCode()
            {
                return base.GetHashCode();
            }

            public override bool Equals(object obj)
            {
                LiveRegistrySetting setting = obj as LiveRegistrySetting;
                if (setting == null)
                {
                    return false;
                }

                return this.Equals(setting);
            }

            public bool Equals(LiveRegistrySetting lrs)
            {
                return ClientConfig == lrs.ClientConfig
                    && Build == lrs.Build
                    && Qfe == lrs.Qfe
                    && BetaMachine == lrs.BetaMachine
                    && Setting == lrs.Setting
                    && Value == lrs.Value
                    && NullableGuidToGuid(BetaGroupId) == NullableGuidToGuid(lrs.BetaGroupId);
            }

            public override string ToString()
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(String.Format("ClientConfig = {0}", ClientConfig));
                sb.AppendLine(String.Format("Build = {0}", Build));
                sb.AppendLine(String.Format("Qfe = {0}", Qfe));
                sb.AppendLine(String.Format("BetaMachine = {0}", BetaMachine));
                sb.AppendLine(String.Format("Setting = {0}", Setting));
                sb.AppendLine(String.Format("Value = {0}", Value));
                sb.AppendLine(String.Format("BetaGroupId = {0}", BetaGroupId.HasValue ? BetaGroupId.ToString() : "null"));

                return sb.ToString();
            }

            // NOTE: Docs say that if I implement IEquatable, I should override Equals and GetHashCode. I'm not because I don't care about them (yet).

            private static string MungeValue(string raw)
            {
                string temp = raw.Replace("^", "^^");
                temp = temp.Replace(";", "^;");
                temp = temp.Replace("=", "^=");
                return temp;
            }

            private static Int16? SafeReadInt16(SqlDataReader reader, int index)
            {
                if (reader.IsDBNull(index))
                {
                    return null;
                }
                else
                {
                    return (Int16?)reader[index];
                }
            }

            private static Guid? SafeGuidFromString(string s)
            {
                if (s == null)
                {
                    return null;
                }
                else
                {
                    return new Guid(s);
                }
            }

            private static Guid NullableGuidToGuid(Guid? ng)
            {
                if (ng.HasValue)
                {
                    return ng.Value;
                }
                else
                {
                    return Guid.Empty;
                }
            }

            public static void Insert(LiveRegistrySetting setting)
            {
                RegistrySprocUtil.ManualInsert(ENVIRONMENT, setting);
            }

            public static void Set(LiveRegistrySetting setting)
            {
                RegistrySprocUtil.SprocSet(ENVIRONMENT, setting);
            }

            public static void Test(LiveRegistrySetting expectedSetting)
            {
                LiveRegistrySetting gotSetting = RegistrySprocUtil.GetOneSettingManual(ENVIRONMENT, expectedSetting.Setting);
                ValueCheck.Test("LiveRegistrySetting", expectedSetting, gotSetting);
            }

            public string ClientConfig;
            public Int16? Build;
            public Int16? Qfe;
            public byte BetaMachine;
            public string Setting;
            public string Value;
            public Guid? BetaGroupId;
        }

        private static class RegistrySprocUtil
        {
            private const string MANUAL_INSERT_GROUP = "INSERT INTO t_live_registry_settings (vc_environment, vc_client_config, si_build, si_qfe, vc_setting, vc_value, guid_beta_group_id)"
                                                        + " VALUES ('{0}', '{1}', {2}, {3}, '{4}', '{5}', '{6}')";

            private const string MANUAL_INSERT_NO_GROUP = "INSERT INTO t_live_registry_settings (vc_environment, vc_client_config, si_build, si_qfe, vc_setting, vc_value)"
                                                            + " VALUES ('{0}', '{1}', {2}, {3}, '{4}', '{5}')";

            private const string P_LIVE_REGISTRY_GET_ALL_SETTINGS = "EXEC p_live_registry_get_all_settings '{0}'";

            private const string P_LIVE_REGISTRY_SET_SETTING_GROUP = "EXEC p_live_registry_set_setting '{0}', '{1}', '{2}', '{3}', {4}, {5}, {6}, '{7}'";

            private const string P_LIVE_REGISTRY_SET_SETTING_NO_GROUP = "EXEC p_live_registry_set_setting '{0}', '{1}', '{2}', '{3}', {4}, {5}, {6}";

            private const string MANUAL_GET_SETTING = "SELECT vc_client_config, si_build, si_qfe, CASE WHEN guid_beta_group_id = '1A75281C-6B30-4BA8-80C6-66B339F2BA89' THEN CAST(1 AS TINYINT) ELSE CAST(0 AS TINYINT) END ti_beta_machine, vc_setting, vc_value, guid_beta_group_id FROM t_live_registry_settings"
                                                        + " WHERE vc_environment = '{0}' AND vc_setting = '{1}'";

            private static void IssueCommand(string sql)
            {
                using (Npdb npdb = new Npdb())
                {
                    npdb.ConnectToServer();
                    npdb.IssueCommand(sql);
                }
            }

            public static void ManualInsert(string environment, LiveRegistrySetting lrs)
            {
                string sql = null;
                if (lrs.BetaGroupId.HasValue)
                {
                    sql = String.Format(MANUAL_INSERT_GROUP, environment, lrs.ClientConfig, lrs.Build, lrs.Qfe, lrs.Setting, lrs.Value, lrs.BetaGroupId);
                }
                else
                {
                    sql = String.Format(MANUAL_INSERT_NO_GROUP, environment, lrs.ClientConfig, lrs.Build, lrs.Qfe, lrs.Setting, lrs.Value);
                }

                IssueCommand(sql);
            }

            public static void SprocSet(string environment, LiveRegistrySetting lrs)
            {
                string sql = null;
                if (lrs.BetaGroupId.HasValue)
                {
                    sql = String.Format(P_LIVE_REGISTRY_SET_SETTING_GROUP, environment, lrs.ClientConfig, lrs.Setting, lrs.Value, lrs.Build, lrs.Qfe, lrs.BetaMachine, lrs.BetaGroupId);
                }
                else
                {
                    sql = String.Format(P_LIVE_REGISTRY_SET_SETTING_NO_GROUP, environment, lrs.ClientConfig, lrs.Setting, lrs.Value, lrs.Build, lrs.Qfe, lrs.BetaMachine);
                }

                IssueCommand(sql);
            }

            private static LiveRegistrySetting GetSingleSettingFromCommand(string sql, string setting)
            {
                using (Npdb npdb = new Npdb())
                {
                    npdb.ConnectToServer();

                    SqlDataReader reader;

                    npdb.ReadData(sql, out reader);

                    using (reader)
                    {
                        while (reader.Read())
                        {
                            LiveRegistrySetting lrs = new LiveRegistrySetting(reader);
                            if (lrs.Setting == setting)
                            {
                                return lrs;
                            }
                        }
                    }

                    throw new UnexpectedTestResultException(String.Format("Could not find setting named {0}", setting));
                }
            }

            public static LiveRegistrySetting GetOneSettingSproc(string environment, string setting)
            {
                string sql = String.Format(P_LIVE_REGISTRY_GET_ALL_SETTINGS, environment);
                return GetSingleSettingFromCommand(sql, setting);
            }

            public static LiveRegistrySetting GetOneSettingManual(string environment, string setting)
            {
                string sql = String.Format(MANUAL_GET_SETTING, environment, setting);
                return GetSingleSettingFromCommand(sql, setting);
            }
        }

        private const string ENVIRONMENT = "xblob";
        private const string CLIENT_CONFIG = "xenon";
        private const Int16 BUILD = 1234;
        private const Int16 QFE = 5678;
        private const byte BETA_MACHINE = 0;
        private const string SETTING_NAME_PREFIX = "P_Live_Registry_Get_All_Settings_Direct_";

        [TestCase, Description("Test p_live_registry_get_all_settings directly.")]
        [Owner("TobiasB"), TestFrequency("Daily"), TestCasePriority(1)]
        [CompoundCase("Normal Case with a beta group",
            new object[]
                {
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_1", "setting_1_value", "00000000-0000-0000-0000-000000000001" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_2", "setting_2_value", "00000000-0000-0000-0000-000000000002" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_3", "setting_3_value", "00000000-0000-0000-0000-000000000003" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_4", "setting_4_value", "00000000-0000-0000-0000-000000000004" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_5", "setting_5_value", "00000000-0000-0000-0000-000000000005" },
                })]
        [CompoundCase("Normal Case with no beta group",
            new object[]
                {
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_1", "setting_1_value", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_2", "setting_2_value", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_3", "setting_3_value", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_4", "setting_4_value", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_5", "setting_5_value", null },
                })]
        public class P_Live_Registry_Get_All_Settings: TestNode
        {
            private LiveRegistrySetting[] _rglrs = null;

            public override void PreRun()
            {
                _rglrs = Array.ConvertAll<object, LiveRegistrySetting>(MyValues, LiveRegistrySetting.FromObject);
                Array.ForEach(_rglrs, LiveRegistrySetting.Insert);
            }

            public override void Run()
            {
                Array.ForEach(_rglrs, LiveRegistrySetting.Test);
            }

            public override void PostRun()
            {
                Utils.EmptyConfigDatabase(SETTING_NAME_PREFIX, CLIENT_CONFIG);
            }
        }

        [TestCase, Description("Test p_live_registry_set_setting directly for insertion--not update.")]
        [Owner("TobiasB"), TestFrequency("Daily"), TestCasePriority(1)]
        [CompoundCase("Normal Case with a beta group",
            new object[]
                {
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_1", "setting_1_value", "00000000-0000-0000-0000-000000000001" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_2", "setting_2_value", "00000000-0000-0000-0000-000000000002" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_3", "setting_3_value", "00000000-0000-0000-0000-000000000003" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_4", "setting_4_value", "00000000-0000-0000-0000-000000000004" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_5", "setting_5_value", "00000000-0000-0000-0000-000000000005" },
                })]
        [CompoundCase("Normal Case with no beta group",
            new object[]
                {
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_1", "setting_1_value", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_2", "setting_2_value", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_3", "setting_3_value", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_4", "setting_4_value", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_5", "setting_5_value", null },
                })]
        public class P_Live_Registry_Set_Setting_Insert : TestNode
        {
            private LiveRegistrySetting[] _rglrs = null;

            public override void PreRun()
            {
                _rglrs = Array.ConvertAll<object, LiveRegistrySetting>(MyValues, LiveRegistrySetting.FromObject);
            }

            public override void Run()
            {
                Array.ForEach(_rglrs, LiveRegistrySetting.Set);
                Array.ForEach(_rglrs, LiveRegistrySetting.Test);
            }

            public override void PostRun()
            {
                Utils.EmptyConfigDatabase(SETTING_NAME_PREFIX, CLIENT_CONFIG);
            }
        }

        [TestCase, Description("Test p_live_registry_set_setting directly for update, using the same beta groups.")]
        [Owner("TobiasB"), TestFrequency("Daily"), TestCasePriority(1)]
        [CompoundCase("Normal Case with a beta group",
            new object[]
                {
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_1", "setting_1_value_1", "00000000-0000-0000-0000-000000000001" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_2", "setting_2_value_1", "00000000-0000-0000-0000-000000000002" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_1", "setting_1_value_2", "00000000-0000-0000-0000-000000000001" },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_2", "setting_2_value_2", "00000000-0000-0000-0000-000000000002" },
                })]
        [CompoundCase("Normal Case with no beta group",
            new object[]
                {
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_1", "setting_1_value_1", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_2", "setting_2_value_1", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_1", "setting_1_value_2", null },
                    new object[] { CLIENT_CONFIG, BUILD, QFE, BETA_MACHINE, "P_Live_Registry_Get_All_Settings_Direct_setting_2", "setting_2_value_2", null },
                })]
        public class P_Live_Registry_Set_Setting_Update : TestNode
        {
            private LiveRegistrySetting[] _rglrsInsert;
            private LiveRegistrySetting[] _rglrsUpdate;

            public override void PreRun()
            {
                object[] insert;
                object[] update;
                ArrayUtil.SplitArray(MyValues, 2, out insert, out update);
                _rglrsInsert = Array.ConvertAll<object, LiveRegistrySetting>(insert, LiveRegistrySetting.FromObject);
                _rglrsUpdate = Array.ConvertAll<object, LiveRegistrySetting>(update, LiveRegistrySetting.FromObject);
            }

            public override void Run()
            {
                Array.ForEach(_rglrsInsert, LiveRegistrySetting.Set);
                Array.ForEach(_rglrsInsert, LiveRegistrySetting.Test);
                Array.ForEach(_rglrsUpdate, LiveRegistrySetting.Set);
                Array.ForEach(_rglrsUpdate, LiveRegistrySetting.Test);
            }

            public override void PostRun()
            {
                Utils.EmptyConfigDatabase(SETTING_NAME_PREFIX, CLIENT_CONFIG);
            }
        }
    }
}
