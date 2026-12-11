using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

using xonline.common.exceptions;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.config;
using xonline.common.tools;
using xonline.common.sql.sqlclient;

namespace xonline.server.liveinfo.client
{
    public class LiveInfoConfig
    {
        public enum PlatformType : byte
        {
            xenon
        }

        public LiveInfoConfig()
        {

        }

        public LiveInfoConfig(string config)
        {
            try
            {
                string[] configParts = config.Split('.');

                switch(configParts.Length)
                {
                    case 1: // Just the platform name.
                        Platform = (PlatformType)Enum.Parse(typeof(PlatformType), configParts[0]);
                        break;
                    case 4: // Platform.Build.Qfe.BetaGroupId
                        Platform = (PlatformType)Enum.Parse(typeof(PlatformType), configParts[0]);
                        Build = (ushort?)Int32.Parse(configParts[1]);
                        Qfe = (ushort?)Int32.Parse(configParts[2]);
                        BetaGroupId = new Guid(configParts[3]);
                        break;
                    default:
                        // I could put a little more effort into this, but it'll just be caught below...
                        throw new Exception("Invalid config string.  String needs to be either a platform or Platform.Build.Qfe.BetaGroupId format.");
                }
            }
            catch(Exception e)
            {
                throw new XRLException(
                    HResult.XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG,
                    XEvent.Id.LIVEINFO_CLIENT_ERROR,
                    "Problem parsing the config string.  Look inside for more details.",
                    e);
            }
        }

        public void VerifyValidConfig()
        {
            // My horse for an XOR.
            if((Build.HasValue && !Qfe.HasValue) || (!Build.HasValue && Qfe.HasValue))
            {
                throw new XRLException(
                    HResult.XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG,
                    XEvent.Id.LIVEINFO_CLIENT_ERROR,
                    "Invalid config.  Build and qfe must both be supplied or both omitted.");
            }

            if(!Build.HasValue && !Qfe.HasValue && (BetaGroupId != Guid.Empty))
            {
                throw new XRLException(
                    HResult.XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG,
                    XEvent.Id.LIVEINFO_CLIENT_ERROR,
                    "Invalid config.  A beta group cannot be supplied when build and qfe are null.");
            }
        }

        public PlatformType Platform;
        public ushort? Build;
        public ushort? Qfe;
        public Guid BetaGroupId;

        public string ConfigString
        {
            get
            {
                VerifyValidConfig();

                if(!Build.HasValue && !Qfe.HasValue)
                {
                    return Enum.GetName(typeof(PlatformType), Platform);
                }
                else
                {
                    return String.Format("{0}.{1}.{2}.{3}",
                        Enum.GetName(typeof(PlatformType), Platform),
                        Build.ToString(),
                        Qfe.ToString(),
                        BetaGroupId.ToString());
                }
            }
        }
    }

    public class LiveInfoSetting
    {
        public LiveInfoConfig Config;
        public string Name;
        public string Value;
    }

    public static class LiveInfoClient
    {
        public static void RefreshFrontdoors()
        {
            string[] liveinfoFDs = Config.GetServerListByInterface(Interface.liveinfo);

            if(liveinfoFDs.Length == 0)
            {
                throw new XRLException(
                        HResult.XONLINE_E_LIVEINFO_CLIENT_ERROR,
                        XEvent.Id.LIVEINFO_CLIENT_ERROR,
                        "No frontdoors found to refresh.  Check service configuration");
            }

            foreach(string liveinfoFD in liveinfoFDs)
            {
                string output = CMgmtCommand.RunCommand(liveinfoFD, "exec :liveinfo reloadlivehive\r\n");

                if(!output.Equals("LiveInfo - Data reloaded from NPDB"))
                {
                    string exceptionString = String.Format(
                            "Unexpected return from :liveinfo reloadlivehive on server [{0}].  Got [{1}]",
                            liveinfoFD,
                            output);

                    throw new XRLException(
                            HResult.XONLINE_E_LIVEINFO_CLIENT_ERROR,
                            XEvent.Id.LIVEINFO_CLIENT_ERROR,
                            exceptionString);
                }
            }
        }

        public static List<LiveInfoSetting> GetSettings(LiveInfoConfig key)
        {
            // Make the request
            GetLiveConfigIntRequest request = new GetLiveConfigIntRequest();
            request.configname = key.ConfigString;

            // Call over to LiveInfo
            GetLiveConfigIntResponse resp = new GetLiveConfigIntResponse();

            // Make up a fake sg info for the cross center call...
            HTTPAuthData authData = new HTTPAuthData();

            XRLObject2 xrl = resp as XRLObject2;

            HResult hr = XRLUtil.PostXrlRequest(
                    VirtualInterface.liveinfo_int,
                    request.Xrl,
                    authData.GetBase64EncodedString(),
                    request,
                    ref xrl);

            if(HResult.Failed(hr))
            {
                throw new XblException(
                        hr,
                        "Proxy call to LiveInfo failed with error {0}.",
                        hr);
            }

            List<LiveInfoSetting> settings = new List<LiveInfoSetting>();

            foreach(LiveConfigSetting s in resp.settings)
            {
                LiveInfoSetting set = new LiveInfoSetting();
                set.Config = new LiveInfoConfig(s.configname);
                set.Name = s.name;
                set.Value = s.value;

                settings.Add(set);
            }

            return settings;
        }

        public static void SetSetting(LiveInfoConfig config, LiveInfoSetting setting)
        {
            config.VerifyValidConfig();

            try
            {
                using (SqlClient sql = new SqlClient(Interface.npdb))
                {
                    sql.StoredProc = "p_live_registry_set_setting";

                    sql.AddParameter("@vc_environment", Config.Environment);
                    sql.AddParameter("@vc_client_config", Enum.GetName(typeof(LiveInfoConfig.PlatformType), config.Platform));
                    sql.AddParameter("@guid_beta_group_id", config.BetaGroupId);
                    sql.AddParameter("@vc_setting", setting.Name);
                    sql.AddParameter("@vc_value", setting.Value);

                    if(config.Build.HasValue)
                    {
                        sql.AddParameter("@si_build", (ushort)config.Build);
                    }
                    else
                    {
                        sql.AddParameterObject("@si_build", DBNull.Value);
                    }

                    if(config.Qfe.HasValue)
                    {
                        sql.AddParameter("@si_qfe", (ushort)config.Qfe);
                    }
                    else
                    {
                        sql.AddParameterObject("@si_qfe", DBNull.Value);
                    }

                    sql.ExecuteNonQuery();
                }
            }
            catch(Exception e)
            {
                throw new XRLException(
                    HResult.XONLINE_E_LIVEINFO_CLIENT_ERROR,
                    XEvent.Id.LIVEINFO_CLIENT_ERROR,
                    e,
                    "SetSetting failed with exception.  See inner exception for details.");
            }
        }

        public static void RemoveSetting(LiveInfoConfig config, LiveInfoSetting setting)
        {
            try
            {
                using (SqlClient sql = new SqlClient(Interface.npdb))
                {
                    sql.StoredProc = "p_live_registry_remove_setting";

                    sql.AddParameter("@vc_environment", Config.Environment);
                    sql.AddParameter("@vc_client_config", Enum.GetName(typeof(LiveInfoConfig.PlatformType), config.Platform));
                    sql.AddParameter("@guid_beta_group_id", config.BetaGroupId);
                    sql.AddParameter("@vc_setting", setting.Name);

                    if(config.Build.HasValue)
                    {
                        sql.AddParameter("@si_build", (ushort)config.Build);
                    }
                    else
                    {
                        sql.AddParameterObject("@si_build", DBNull.Value);
                    }

                    if(config.Qfe.HasValue)
                    {
                        sql.AddParameter("@si_qfe", (ushort)config.Qfe);
                    }
                    else
                    {
                        sql.AddParameterObject("@si_qfe", DBNull.Value);
                    }

                    sql.ExecuteNonQuery();
                }
            }
            catch(Exception e)
            {
                throw new XRLException(
                    HResult.XONLINE_E_LIVEINFO_CLIENT_ERROR,
                    XEvent.Id.LIVEINFO_CLIENT_ERROR,
                    e,
                    "RemoveSetting failed with exception.  See inner exception for details.");
            }
        }
    }
}

