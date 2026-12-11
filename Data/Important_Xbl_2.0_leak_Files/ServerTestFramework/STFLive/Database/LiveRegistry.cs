using ServerTestFramework.Utilities;

using System.Data.SqlClient;

namespace ServerTestFramework.Database
{
    public class LiveRegistrySetting
    {
        public string ClientConfig;
        public ushort Build;
        public ushort Qfe;
        public System.Guid Group;
        public string Setting;
        public string Value;

        public override bool Equals(object otherObject)
        {
            if (!(otherObject is LiveRegistrySetting))
            {
                return false;
            }

            LiveRegistrySetting other=(LiveRegistrySetting)otherObject;

            return ClientConfig==other.ClientConfig &&
                Build==other.Build &&
                Qfe==other.Qfe &&
                Group==other.Group &&
                Setting==other.Setting &&
                Value==other.Value;
        }

        public override int GetHashCode()
        {
            return Build+Qfe;
        }

        public override string ToString()
        {
            return "LiveRegistrySetting("
                +"ClientConfig="+ClientConfig
                +" Build="+Build
                +" Qfe="+Qfe
                +" Group="+Group
                +" Setting="+Setting
                +" Value="+Value
                +")";
        }
    }

    /// <summary> Utilities for manipulating livehive. </summary>
    public class LiveRegistry
    {
        public static void AddSettings(System.Collections.Generic.IEnumerable<LiveRegistrySetting> settings)
        {
            foreach (LiveRegistrySetting s in settings)
            {
                AddSetting(s.ClientConfig, s.Build, s.Qfe, s.Group, s.Setting, s.Value);
            }
        }

        public static void AddSetting(string clientConfig, ushort build, ushort qfe, System.Guid group, string setting, string value)
        {
            string query=QueryGenerator.GenerateUpdateOrInsert(
                "t_live_registry_settings",
                new string[]{"vc_environment",     "vc_client_config", "si_build", "si_qfe", "guid_beta_group_id", "vc_setting", "vc_value"},
                new object[]{Global.XEnv.GetEnv(), clientConfig,       build,      qfe,      group,                setting,      value},
                new string[]{"vc_environment",     "vc_client_config", "si_build", "si_qfe", "guid_beta_group_id", "vc_setting"});

            StaticNpdb.ExecuteNonQuery(query);
        }

        public static LiveRegistrySetting[] GetSettingsForClientConfig(string clientConfig)
        {
            using (Npdb npdb=new Npdb())
            {
                npdb.ConnectToServer();

                SqlDataReader reader;
                npdb.ReadData("select si_build, si_qfe, guid_beta_group_id, vc_setting, vc_value from t_live_registry_settings where vc_environment="+QueryGenerator.EvaluateObject(Global.XEnv.GetEnv())+" and vc_client_config="+QueryGenerator.EvaluateObject(clientConfig), out reader);

                System.Collections.Generic.List<LiveRegistrySetting> list=new System.Collections.Generic.List<LiveRegistrySetting>();

                while (reader.Read())
                {
                    LiveRegistrySetting s=new LiveRegistrySetting();
                    s.ClientConfig=clientConfig;
                    s.Build=(ushort)(short)reader[0];
                    s.Qfe=(ushort)(short)reader[1];
                    s.Group=(System.Guid)reader[2];
                    s.Setting=(string)reader[3];
                    s.Value=(string)reader[4];

                    list.Add(s);
                }

                return list.ToArray();
            }
        }

        public static LiveRegistrySetting[] GetAllSettings()
        {
            using (Npdb npdb=new Npdb())
            {
                npdb.ConnectToServer();

                SqlDataReader reader;
                npdb.ReadData("select vc_client_config, si_build, si_qfe, guid_beta_group_id, vc_setting, vc_value from t_live_registry_settings where vc_environment="+QueryGenerator.EvaluateObject(Global.XEnv.GetEnv()), out reader);

                System.Collections.Generic.List<LiveRegistrySetting> list=new System.Collections.Generic.List<LiveRegistrySetting>();

                while (reader.Read())
                {
                    LiveRegistrySetting s=new LiveRegistrySetting();
                    s.ClientConfig=(string)reader[0];
                    s.Build=(ushort)(short)reader[1];
                    s.Qfe=(ushort)(short)reader[2];
                    s.Group=(System.Guid)reader[3];
                    s.Setting=(string)reader[4];
                    s.Value=(string)reader[5];

                    list.Add(s);
                }

                return list.ToArray();
            }
        }

        public static void RemoveSettingsForClientConfig(string clientConfig)
        {
            StaticNpdb.ExecuteNonQuery("delete from t_live_registry_settings where vc_environment="+QueryGenerator.EvaluateObject(Global.XEnv.GetEnv())+" and vc_client_config="+QueryGenerator.EvaluateObject(clientConfig));
        }
    };
}
