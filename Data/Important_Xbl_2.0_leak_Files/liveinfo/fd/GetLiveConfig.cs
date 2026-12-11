/*
 * Copyright (c) 2008 Microsoft Corporation
 *
 * Xbox Live Info Front-Door (Live Info)
 *
 * GetLiveConfig.cs
 *
 * Implementation of GetLiveConfig request
 *
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Caching;
using System.Xml.Serialization;

using Microsoft.Webstore.WstClient;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.sql.sqlclient;
using xonline.common.health;
using xonline.common.sql.webstore;

[assembly: XomAreaDefinition(XomAreaName.glcTrace)]

namespace xonline.server.liveinfo.fd
{
    public sealed class GetLiveConfig : IHttpHandler
    {
        public void ProcessRequest(HttpContext ctx)
        {
            Dictionary<string, byte[]> localHive = LiveHive;
            GetLiveConfigRequest req = new GetLiveConfigRequest();
            string configname = "[Not Specified]";
            HResult hr = HResult.S_OK;
            byte[] rawResponse = null;

            Xom.Trace(XomAreaName.glcTrace, LogLevel.L_LOW, "GetLiveConfig: entered.");

            // Parse request
            try
            {
                req.ReadFromRequest(ctx.Request);
                Xom.Trace(
                    "glcTrace",
                    LogLevel.L_NORMAL,
                    "GetLiveConfig: request parsed:" + req.ToString()
                    );

                // Iterate through the ordered list of possible config names. By the end of this either we have the right settings or there are no settings.
                foreach (string possibleConfigName in GetConfigNames(req.configname, SGInfo.Current.BuildNumber.ToString(), SGInfo.Current.QFENumber.ToString(), new SGMachineBetaGroupMgr()))
                {
                    if (localHive.TryGetValue(possibleConfigName, out rawResponse))
                    {
                        configname = possibleConfigName;
                        break;
                    }
                }

                // Did we find some bytes to send back?
                if (rawResponse != null)
                {
                    // Send reply
                    XRLUtil.SetXRLResponse(
                        ctx.Response,
                        XOService.Liveinfo,
                        hr,
                        rawResponse
                        );
                    Xom.Trace(
                        "glcTrace",
                        LogLevel.L_LOW,
                        "GetLiveConfig: completed successfully."
                        );
                }
                else
                {
                    hr = HResult.XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG;
                }

            }
            catch (Exception e)
            {
                // We deliberately hand back the same error here as the
                // case where we could parse the request, so that the attacker
                // doesn't know that they caused an exception
                hr = HResult.XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG;

                Xom.NtEvent(XEvent.Id.LIVEINFO_HIVE_HACK_ERROR_PROCESSING_REQUEST, e,
                    "Invalid GetLiveConfig request"
                );
            }
            finally
            {
                string logMsg =
                    "GLC" + "|" +
                    SGInfo.Current.MachineId.ToString("X") + "|" +
                    configname + "|" +
                    hr + "|" +
                    SGInfo.Current.Nonce.ToString("X");
                Xom.Log(XomAreaName.log, logMsg);

                if (HResult.Failed(hr))
                {
                    XRLUtil.SetXRLResponse(
                        ctx.Response,
                        XOService.Liveinfo,
                        hr
                        );
                    Xom.Trace(
                        "glcTrace",
                        LogLevel.L_HIGH,
                        logMsg
                        );
                }
            }

            Xom.Trace(XomAreaName.glcTrace, LogLevel.L_LOW, "GetLiveConfig: exiting.");
            return;
        }

        //
        // Can this instance be reused?
        // Since we hold no state in the requests, then the answer is yes.
        //
        public bool IsReusable { get { return true; } }

        //
        // Configuration portions
        //
        public static HResult LoadLiveHive()
        {
            HResult hr = HResult.S_OK;
            try
            {
                _LoadLiveHive(ref LiveHive, ref LiveHiveConfigs, ref LiveHiveHealthCheckConfigs);
                LiveHiveRefreshTime = DateTime.Now;
                Interlocked.Increment(ref LiveHiveRefreshCount);
                LiveInfoCounters.Counters.TotalSucceededLoadFromNpdb.Increment();
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.LIVEINFO_HIVE_CONFIG_ERROR_LOADING, e,
                    "NPDB stored procedure p_live_registry_get_all_settings failed."
                );

                hr = HResult.XONLINE_E_LIVEINFO_HIVE_ERROR_LOADING_CONFIG;
                Interlocked.Increment(ref LiveHiveRefreshFailedCount);
                LiveInfoCounters.Counters.TotalFailedLoadFromNpdb.Increment();
                LiveHiveRefreshException = e;
                LiveHiveRefreshFailedTime = DateTime.Now;

            }
            finally
            {
                LiveInfoCounters.Counters.TotalLoadFromNpdb.Increment();
            }
            return hr;
        }

        private static void _LoadLiveHive(
            ref Dictionary<string, byte[]> localLiveHive,
            ref List<LiveHiveConfig> localLiveHiveConfigs,
            ref List<LiveHiveConfig> localLiveHiveHealthConfigs
            )
        {
            // Local variable for the final dictionary
            // [config_name.build_num.qfe_num] = byte[]
            Dictionary<string, byte[]> finalHive;

            // Local variable for the intermediate dictionary
            // [config_name.build_num.qfe_num] = string
            // [config_name] = string
            Dictionary<string, string> intermediateHive;

            // Local variable for the main working-set dictionary. This is
            // the dictionary that we will use to build the final directionary
            // [config_name][build_num.qfe_num][setting] = string
            Dictionary<string, Dictionary<string, Dictionary<string, string>>> mainHive;

            // Local variable for the beta group working set dictionary. This
            // dictionary differs from the mainHive in that all of the entries
            // here belong only to machines in beta groups
            // [config_name][group_id][build_num.qfe_num][setting] = string
            Dictionary<string, Dictionary<string, Dictionary<string, Dictionary<string, string>>>> betaGroupHive;

            // Local variable for the non-build specific settings. This is
            // the dictionary whose contents we will merge into the working-set
            // dictionary to produce the final working-set dictionary
            // [config_name][setting] = string
            Dictionary<string, Dictionary<string, string>> secondaryHive;

            // Local variable to store the multi-setting dictionary that will
            // allow the FD to determine whether a config can be access by both
            // config.build.qfe and by config
            // [config_name] = bool
            Dictionary<string, bool> sharedConfigNames;

            // Local variable to hold the hive config
            List<LiveHiveConfig> hiveConfigs;
            List<LiveHiveConfig> hiveHealthConfigs;

            // Local variable to store the multi-setting we got back from config
            string[] multiSetting;

            // Local variable to help us build strings
            StringBuilder localSettings;

            Xom.Trace(XomAreaName.glcTrace, LogLevel.L_HIGH, "GetLiveConfig: Loading Settings from NPDB");

            // Padding for readability
            intermediateHive = new Dictionary<string, string>(
                StringComparer.InvariantCultureIgnoreCase
                );
            sharedConfigNames = new Dictionary<string, bool>(
                StringComparer.InvariantCultureIgnoreCase
                );
            hiveConfigs       = new List<LiveHiveConfig>();
            hiveHealthConfigs = new List<LiveHiveConfig>();

            BuildInitialHives(out mainHive, out betaGroupHive, out secondaryHive);

            // Obtain the list of configs that are allowed to be accessed by
            // both the canonical format of config.build.qfe and by the short
            // format of just config.
            multiSetting = Config.GetMultiSetting(
                MultiSetting.liveinfo_allowed_shared_config_names
                );
            foreach (string setting in multiSetting)
            {
                sharedConfigNames[setting] = true;
            }

            // For every setting that we have in the secondary hive, make sure
            // that this setting/value is present in the leaf of the main hive
            foreach (KeyValuePair<string, Dictionary<string, Dictionary<string, string>>> kvpConfig in mainHive)
            {
                // Loop over all the build_qfe
                foreach (KeyValuePair<string, Dictionary<string, string>> kvpBuildQfe in kvpConfig.Value)
                {
                    // Loop over all the named configs in the secondary hive
                    foreach (KeyValuePair<string, Dictionary<string, string>> kvpSecondary in secondaryHive)
                    {
                        // We can skip if this config doesn't have settings that
                        // applies to the main hive
                        if (kvpSecondary.Key != kvpConfig.Key)
                        {
                            continue;
                        }

                        // Loop over all the settings in the secondary named
                        // config of the secondary hive
                        foreach (KeyValuePair<string, string> kvpSetting in kvpSecondary.Value)
                        {
                            // Does this setting exist in the specified config
                            // and build? If not, then add it
                            if (kvpBuildQfe.Value.ContainsKey(kvpSetting.Key) == false)
                            {
                                kvpBuildQfe.Value[kvpSetting.Key] =
                                    kvpSetting.Value;
                            }
                        }
                    }

                    // Do the beta hives support this config? If not, then nothing to do
                    if (betaGroupHive.ContainsKey(kvpConfig.Key) == false)
                    {
                        continue;
                    }

                    // Take the opportunity to backfill any missing settings
                    // into the beta-machine hive
                    foreach (KeyValuePair<string, string> kvpSetting in kvpBuildQfe.Value)
                    {
                        // Loop over all the beta groups
                        foreach (KeyValuePair<string, Dictionary<string, Dictionary<string, string>>> kvpBetaGroups in betaGroupHive[kvpConfig.Key])
                        {
                            // If this beta group doesn't support this build, then ignore it
                            if (kvpBetaGroups.Value.ContainsKey(kvpBuildQfe.Key) == false)
                            {
                                continue;
                            }

                            // Don't overwrite the beta setting
                            if (kvpBetaGroups.Value[kvpBuildQfe.Key].ContainsKey(kvpSetting.Key) == false)
                            {
                                kvpBetaGroups.Value[kvpBuildQfe.Key][kvpSetting.Key] = kvpSetting.Value;
                            }
                        }
                    }
                }
            }

            // For every setting that we have in the secondary hive, make sure
            // that this setting/value is present in the leaf of the beta hives
            foreach (KeyValuePair<string, Dictionary<string, Dictionary<string, Dictionary<string, string>>>> kvpConfig in betaGroupHive)
            {
                // Loop over all the beta groups
                foreach (KeyValuePair<string, Dictionary<string, Dictionary<string, string>>> kvpBetaGroup in kvpConfig.Value)
                {
                    // Loop over all the build_qfe
                    foreach (KeyValuePair<string, Dictionary<string, string>> kvpBuildQfe in kvpBetaGroup.Value)
                    {
                        // Loop over all the named configs in the secondary hive
                        foreach (KeyValuePair<string, Dictionary<string, string>> kvpSecondary in secondaryHive)
                        {
                            // We can skip if this config doesn't have settings that
                            // applies to the main hive
                            if (kvpSecondary.Key != kvpConfig.Key)
                            {
                                continue;
                            }

                            // Loop over all the settings in the secondary named
                            // config of the secondary hive
                            foreach (KeyValuePair<string, string> kvpSetting in kvpSecondary.Value)
                            {
                                // Does this setting exist in the specified config
                                // and build? If not, then add it
                                if (kvpBuildQfe.Value.ContainsKey(kvpSetting.Key) == false)
                                {
                                    kvpBuildQfe.Value[kvpSetting.Key] =
                                        kvpSetting.Value;
                                }
                            }
                        }
                    }
                }
            }

            // At this point, the main hive should have all the elements that it
            // needs, so it is time to start building the final dictionary
            foreach (KeyValuePair<string, Dictionary<string, Dictionary<string, string>>> kvpConfig in mainHive)
            {
                // Loop over all the build_qfe
                foreach (KeyValuePair<string, Dictionary<string, string>> kvpBuildQfe in kvpConfig.Value)
                {
                    string configName = string.Format(
                        "{0}.{1}.{2}",
                        kvpConfig.Key,
                        kvpBuildQfe.Key,
                        LiveHiveTableEntry.NO_GROUP
                        );
                    string setting;

                    // Allocate a new liveHiveConfig so that we can store the
                    // details of this config for the healthcheck
                    LiveHiveConfig hiveConfig       = new LiveHiveConfig(configName);
                    LiveHiveConfig hiveHealthConfig = new LiveHiveConfig(configName);
                    hiveConfigs.Add(hiveConfig);
                    hiveHealthConfigs.Add(hiveHealthConfig);

                    // Allocate the setting string
                    localSettings = new StringBuilder();

                    // Build up the setting string by iterating over all the
                    // key and values
                    foreach (KeyValuePair<string, string> kvpSetting in kvpBuildQfe.Value)
                    {
                        setting = string.Format(
                            "{0}={1};",
                            kvpSetting.Key,
                            kvpSetting.Value
                            );
                        localSettings.Append(setting);
                        hiveConfig.AddSetting(kvpSetting.Key, kvpSetting.Value);
                    }

                    // Store the entry in the intermediate dictionary
                    intermediateHive[configName] = localSettings.ToString();
                }
            }

            // The beta machine hive should have all the elements that it needs
            // so add those to the final dictionary
            foreach (KeyValuePair<string, Dictionary<string, Dictionary<string, Dictionary<string, string>>>> kvpConfig in betaGroupHive)
            {
                // Loop over all the beta groups
                foreach (KeyValuePair<string, Dictionary<string, Dictionary<string, string>>> kvpBetaGroup in kvpConfig.Value)
                {
                    // Loop over all the build_qfe
                    foreach (KeyValuePair<string, Dictionary<string, string>> kvpBuildQfe in kvpBetaGroup.Value)
                    {
                        string configName = string.Format(
                            "{0}.{1}.{2}",
                            kvpConfig.Key,
                            kvpBuildQfe.Key,
                            kvpBetaGroup.Key
                            );
                        string setting;

                        // Allocate a new liveHiveConfig so that we can store the
                        // details of this config for the healthcheck
                        LiveHiveConfig hiveConfig       = new LiveHiveConfig(configName);
                        LiveHiveConfig hiveHealthConfig = new LiveHiveConfig(configName);
                        hiveConfigs.Add(hiveConfig);
                        hiveHealthConfigs.Add(hiveHealthConfig);

                        // Allocate the setting string
                        localSettings = new StringBuilder();

                        // Build up the setting string by iterating over all the
                        // key and values
                        foreach (KeyValuePair<string, string> kvpSetting in kvpBuildQfe.Value)
                        {
                            setting = string.Format(
                                "{0}={1};",
                                kvpSetting.Key,
                                kvpSetting.Value
                                );
                            localSettings.Append(setting);
                            hiveConfig.AddSetting(kvpSetting.Key, kvpSetting.Value);
                        }

                        // Store the entry in the intermediate dictionary
                        intermediateHive[configName] = localSettings.ToString();
                    }
                }
            }

            // We need to do another pass over the entries in the secondaryHive
            // and add the entries that are in the sharedConfigNames dictionary
            // to also be in the final hive
            foreach (KeyValuePair<string, Dictionary<string, string>> kvpConfig in secondaryHive)
            {
                string configName = kvpConfig.Key;

                if (sharedConfigNames.ContainsKey(configName) == false)
                {
                    continue;
                }

                string setting;

                // Allocate a new liveHiveConfig so that we can store the
                // details of this config for the healthcheck
                LiveHiveConfig hiveConfig = new LiveHiveConfig(configName);
                LiveHiveConfig hiveHeathConfig = new LiveHiveConfig(configName);
                hiveConfigs.Add(hiveConfig);
                hiveHealthConfigs.Add(hiveHeathConfig);

                // Allocate the setting string
                localSettings = new StringBuilder();

                // Build up the setting string by iterating over all the
                // key and values
                foreach (KeyValuePair<string, string> kvpSetting in kvpConfig.Value)
                {
                    setting = string.Format(
                        "{0}={1};",
                        kvpSetting.Key,
                        kvpSetting.Value
                        );
                    localSettings.Append(setting);
                    hiveConfig.AddSetting(kvpSetting.Key, kvpSetting.Value);
                }

                // Store the entry in the intermediate dictionary
                intermediateHive[configName] = localSettings.ToString();
            }

            // The final pass is to turn all the entries in the intermediate
            // dictionary into the final dictionary. The reason that we build
            // the intermediate dictionary in several passes was so that we
            // could avoid having to run the code that builds the final
            // dictionary in multiple places
            DictionaryStringValueSerializer finalSerializer = new DictionaryStringValueSerializer(intermediateHive);
            finalHive = finalSerializer.Serialize();

            // Return a Hive in the form of strings for keys and byte[]
            // for values.
            localLiveHive              = finalHive;
            localLiveHiveConfigs       = hiveConfigs;
            localLiveHiveHealthConfigs = hiveHealthConfigs;
        }

        // Accessor functions
        public static uint ClientConfigCount
        {
            get { return (uint)LiveHive.Count; }
        }

        public static DateTime ClientConfigRefreshTime
        {
            get { return LiveHiveRefreshTime; }
        }

        public static DateTime ClientConfigRefreshFailedTime
        {
            get { return LiveHiveRefreshFailedTime; }
        }

        public static Exception ClientConfigRefreshException
        {
            get { return LiveHiveRefreshException; }
        }

        public static uint ClientConfigRefreshCount
        {
            get { return (uint)LiveHiveRefreshCount; }
        }

        public static uint ClientConfigRefreshFailedCount
        {
            get { return (uint)LiveHiveRefreshFailedCount; }
        }

        public static List<LiveHiveConfig> ClientConfigs
        {
            get { return LiveHiveConfigs; }
        }

        public static List<LiveHiveConfig> ClientHealthCheckConfigs
        {
            get { return LiveHiveHealthCheckConfigs; }
        }

        public static uint ClientConfigLimit
        {
            get { return (uint)int.Parse(Config.GetSetting(Setting.liveinfo_clientconfiglimit)); }
        }

        public static Dictionary<string, byte[]> RawConfigs
        {
            get { return LiveHive; }
        }

        // The Hive
        private static Dictionary<string, byte[]> LiveHive = new Dictionary<string, byte[]>(StringComparer.InvariantCultureIgnoreCase);

        // The Hive Details as Name Value Pairs
        private static List<LiveHiveConfig> LiveHiveConfigs = new List<LiveHiveConfig>();

        // The Hive Details as Name Value Pairs
        private static List<LiveHiveConfig> LiveHiveHealthCheckConfigs = new List<LiveHiveConfig>();

        // The last update time of the hive
        private static DateTime LiveHiveRefreshTime = DateTime.MinValue;

        // The last failed update time of the hive
        private static DateTime LiveHiveRefreshFailedTime = DateTime.MinValue;

        // The last exception
        private static Exception LiveHiveRefreshException = new Exception();

        // The number of times that we succeeded reloading the hive
        private static int LiveHiveRefreshCount = 0;

        // The number of times that we failed reloading the hive
        private static int LiveHiveRefreshFailedCount = 0;

        private static void BuildInitialHives(
            out Dictionary<string, Dictionary<string, Dictionary<string, string>>> mainHive,
            out Dictionary<string, Dictionary<string, Dictionary<string, Dictionary<string, string>>>> betaGroupHive,
            out Dictionary<string, Dictionary<string, string>> secondaryHive)
        {
            mainHive = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>(
                StringComparer.InvariantCultureIgnoreCase
                );
            betaGroupHive = new Dictionary<string, Dictionary<string, Dictionary<string, Dictionary<string, string>>>>(
                StringComparer.InvariantCultureIgnoreCase
                );
            secondaryHive = new Dictionary<string, Dictionary<string, string>>(
                StringComparer.InvariantCultureIgnoreCase
                );

            foreach (LiveHiveTableEntry entry in GetLiveHiveEntries())
            {
                // Do we have non-null build and QFE?
                // Note that the constaints on the table enforce
                // that both ushorts are non-null or they are both
                // null
                if (entry.IsBuildAndQfeValid)
                {
                    // Generate the string we will use
                    string build_qfe = String.Format("{0}.{1}", entry.Build, entry.Qfe);

                    // Is this a beta setting or not?
                    if (!entry.IsBetaMachine)
                    {   
                        // Make sure that we have allocated all the dictionariesthat we need in mainHive.
                        EnsureDictionaryEntry(mainHive, entry.ClientConfig, StringToStringStringCreator);
                        EnsureDictionaryEntry(mainHive[entry.ClientConfig], build_qfe, StringToStringCreator);  

                        // No, it is not. Store it in the main hive
                        mainHive[entry.ClientConfig][build_qfe][entry.Setting] = entry.Value;
                    }
                    else
                    {       
                        // Make sure we have allocated all the dictionaries that we need in the beta hive too.
                        EnsureDictionaryEntry(betaGroupHive, entry.ClientConfig, StringToStringStringStringCreator);
                        EnsureDictionaryEntry(betaGroupHive[entry.ClientConfig], entry.BetaGroupId.ToString(), StringToStringStringCreator);
                        EnsureDictionaryEntry(betaGroupHive[entry.ClientConfig][entry.BetaGroupId.ToString()], build_qfe, StringToStringCreator);

                        // Yes, it is. Store it in the beta group hive
                        betaGroupHive[entry.ClientConfig][entry.BetaGroupId.ToString()][build_qfe][entry.Setting] = entry.Value;
                    }
                }
                else
                {
                    // Make sure that we have allocated all the dicationary
                    // that we need
                    EnsureDictionaryEntry(secondaryHive, entry.ClientConfig, StringToStringCreator);

                    // Remember the setting
                    secondaryHive[entry.ClientConfig][entry.Setting] = entry.Value;
                }
            }
        }

        private static IEnumerable<string> GetFlashBetaGroups()
        {
            List<string> groups = new List<string>();

            groups.Add(LiveHiveTableEntry.INITIAL_BETA_GROUP.ToString());
            groups.Add((new Guid("314e6d77-fa85-49f1-9e48-3c46a22c653a")).ToString());

            return groups;
        }

        private class DictionaryStringValueSerializer
        {
            public DictionaryStringValueSerializer(Dictionary<string, string> orig)
            {
                _orig = orig;
            }

            public Dictionary<string, byte[]> Serialize()
            {
                Dictionary<string, byte[]> final = new Dictionary<string, byte[]>(_orig.Count, StringComparer.InvariantCultureIgnoreCase);

                foreach (KeyValuePair<string, string> kvpConfig in _orig)
                {
                    if (!String.IsNullOrEmpty(kvpConfig.Value))
                    {
                        final[kvpConfig.Key] = SerializeLiveConfigValue(kvpConfig.Key, kvpConfig.Value);
                    }
                }

                return final;
            }

            private byte[] SerializeLiveConfigValue(string configName, string value)
            {
                // Turn the string builder object into the final byte
                // array that we will need
                byte[] b = _utf8Encoding.GetBytes(value);

                // At this point, we should be able to build a live
                // response object so that we can turn that into a
                // byte array
                GetLiveConfigResponse resp = new GetLiveConfigResponse();

                // Fill in the absolute number of bytes in the string
                resp.configLen = (uint)b.Length;

                // Turn the reponse into a set of generic blocks
                BlockSerializer serializer = new BlockSerializer(
                    b,
                    1,
                    GetLiveConfigResponse.CONFIG_BLOCK_MAX_COUNT
                    );
                if (serializer.IsEmptyBlockCount)
                {
                    throw new XRLException(
                        HResult.E_FAIL,
                        XEvent.Id.LIVEINFO_HIVE_CONFIG_ERROR_EMPTY_RESPONSE,
                        "Config {0} is Empty.",
                        configName
                        );
                }
                if (serializer.IsBlockCountOutOfRange)
                {
                    throw new XRLException(
                        HResult.E_FAIL,
                        XEvent.Id.LIVEINFO_HIVE_CONFIG_ERROR_TOO_LARGE_RESPONSE,
                        "Config {0} uses more than {1} Blocks",
                        configName,
                        GetLiveConfigResponse.CONFIG_BLOCK_MAX_COUNT
                        );
                }

                // Set the blocks for the response
                resp.configBlocks = serializer.Serialize();
                resp.configBlockCount = (ushort)resp.configBlocks.Length;

                return resp.GetBytes();
            }

            private Dictionary<string, string> _orig;
            UTF8Encoding _utf8Encoding = new UTF8Encoding();
        }

        private delegate TValue ValueCreator<TValue>();

        private static Dictionary<string, Dictionary<string, string>> StringToStringStringCreator()
        {
            return new Dictionary<string, Dictionary<string, string>>(StringComparer.InvariantCultureIgnoreCase);
        }

        private static Dictionary<string, Dictionary<string, Dictionary<string, string>>> StringToStringStringStringCreator()
        {
            return new Dictionary<string, Dictionary<string, Dictionary<string, string>>>(StringComparer.InvariantCultureIgnoreCase);
        }

        private static Dictionary<string, string> StringToStringCreator()
        {
            return new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);
        }

        private static void EnsureDictionaryEntry<TKey, TValue>(Dictionary<TKey, TValue> dictionary, TKey key, ValueCreator<TValue> creator)
        {
            if (!dictionary.ContainsKey(key))
            {
                dictionary[key] = creator();
            }
        }

        private sealed class SGMachineBetaGroupMgr
        {
            public bool TryGetBetaGroup(out string groupId)
            {
                groupId = String.Empty;
                if (SGInfo.IsBeta())
                {
                    using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
                    {
                        ws.StoredProc = "dbo.p_beta_group_machine_get_groups";
                        ws.AddParameter(ParamType.INPUT, "@bi_machine_puid", SGInfo.Current.MachineId);
                        ws.SetHashVal(SGInfo.Current.MachineId);

                        using (WstDataReader reader = ws.Execute())
                        {
                            // There should only be one record
                            if (reader.Read())
                            {
                                groupId = ((Guid)reader["uid_group_id"]).ToString();
                            }
                        }
                    }
                }

                return !String.IsNullOrEmpty(groupId);
            }
        }

        private static IEnumerable<string> GetConfigNames(string rawConfigName, string build, string qfe, SGMachineBetaGroupMgr mgr)
        {
            string betaGroupId;
            if (mgr.TryGetBetaGroup(out betaGroupId))
            {
                yield return String.Format("{0}.{1}.{2}.{3}", rawConfigName, build, qfe, betaGroupId);
            }

            yield return String.Format("{0}.{1}.{2}.{3}", rawConfigName, build, qfe, LiveHiveTableEntry.NO_GROUP.ToString());
            yield return rawConfigName;
        }

        private sealed class LiveHiveTableEntry
        {
            public string ClientConfig { get { return _clientConfig; } }
            public ushort Build { get { return _build; } }
            public ushort Qfe { get { return _qfe; } }
            public string Setting { get { return _setting; } }
            public string Value { get { return _value; } }
            public Guid BetaGroupId { get { return _betaGroupId; } }
            public bool IsBetaMachine { get { return _isBetaMachine; } }
            public bool IsBuildAndQfeValid { get { return _isBuildAndQfeValid; } }

            public LiveHiveTableEntry(string clientConfig, ushort? build, ushort? qfe, byte betaMachine, string setting, string value, Guid betaGroupId)
            {
                // There is a SQL constraint that ensures that build and qfe are either both null or both non-null
                // so we don't validate that here.
                _clientConfig = clientConfig;
                _isBuildAndQfeValid = build.HasValue && qfe.HasValue;
                if (_isBuildAndQfeValid)
                {
                    _build = build.Value;
                    _qfe = qfe.Value;
                }
                else
                {
                    build = 0;
                    _qfe = 0;
                }
                _setting = setting;
                _value = value;
                _betaGroupId = betaGroupId;
                _isBetaMachine = _betaGroupId != NO_GROUP;
            }

            public static Guid INITIAL_BETA_GROUP = new Guid("1A75281C-6B30-4BA8-80C6-66B339F2BA89");
            public static Guid NO_GROUP = Guid.Empty;
            private readonly string _clientConfig;
            private readonly ushort _build;
            private readonly ushort _qfe;
            private readonly string _setting;
            private readonly string _value;
            private readonly Guid _betaGroupId;
            private readonly bool _isBuildAndQfeValid;
            private readonly bool _isBetaMachine;
        }

        private static IEnumerable<LiveHiveTableEntry> GetLiveHiveEntries()
        {
            using (SqlClient client = new SqlClient(Interface.npdb))
            {
                client.StoredProc = "p_live_registry_get_all_settings";
                client.AddParameter("@vc_environment", Config.Environment);


                using (SqlDataReader reader = client.Execute())
                {
                    while (reader.Read())
                    {
                        string clientConfig = (string)reader["vc_client_config"];
                        string setting = (string)reader["vc_setting"];
                        string value = (string)reader["vc_value"];
                        ushort? build = null;
                        ushort? qfe = null;
                        byte betaMachine = (byte)reader["ti_beta_machine"];
                        Guid betaGroupId = (Guid)reader["guid_beta_group_id"];

                        // We don't tolerate '.' in the client config
                        if (clientConfig.Contains(".") == true)
                        {
                            throw new XRLException(
                                HResult.E_FAIL,
                                XEvent.Id.LIVEINFO_HIVE_CONFIG_ERROR_BAD_CONFIG_NAME,
                                "Config {0} contains a '.' in the name.",
                                clientConfig
                                );
                        }

                        // Do the escape sequence replacement on the key string
                        setting = LiveInfoUtil.EscapeLiveRegistryString(setting);

                        // Remove leading/trailing spaces from the setting
                        setting = setting.Trim();

                        // Do the escape sequence replacement on the value string
                        value = LiveInfoUtil.EscapeLiveRegistryString(value);

                        if (reader.IsDBNull(reader.GetOrdinal("si_build")) == false)
                        {
                            // Grab the build number for future reference
                            build = (ushort)(short)reader["si_build"];

                            // Grab the qfe number for future reference
                            qfe = (ushort)(short)reader["si_qfe"];
                        }

                        yield return new LiveHiveTableEntry(clientConfig, build, qfe, betaMachine, setting, value, betaGroupId);
                    }
                }
            }
        }
    }

    public class LiveHiveConfig
    {
        // Name of the config
        [XmlAttribute]
        public string               Config;

        // Name / Value Pairs for the settings
        public List<NameValuePair>  Settings;

        // Method to add a new NVP
        public void AddSetting(string n, string v)
        {
            NameValuePair info = new NameValuePair();
            info.Name = n;
            info.Value = v;

            Settings.Add(info);
        }

        public LiveHiveConfig(string c)
        {
            Config = c;
            Settings = new List<NameValuePair>();
        }

        public  LiveHiveConfig()
        {
            Settings = new List<NameValuePair>();
        }
    }
}

