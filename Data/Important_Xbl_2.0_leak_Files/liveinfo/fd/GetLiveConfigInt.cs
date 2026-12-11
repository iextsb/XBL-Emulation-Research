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
    public sealed class GetLiveConfigInt : IHttpHandler
    {
        public void ProcessRequest(HttpContext ctx)
        {
            HResult hr = HResult.S_OK;

            GetLiveConfigIntRequest req = new GetLiveConfigIntRequest();
            GetLiveConfigIntResponse resp = new GetLiveConfigIntResponse();
            Dictionary<string, LiveConfigSetting> settings = new Dictionary<string, LiveConfigSetting>();

            Xom.Trace(XomAreaName.glcTrace, LogLevel.L_LOW, "GetLiveConfigInt: entered.");

            // Parse request
            try
            {
                req.ReadFromRequest(ctx.Request);

                string[] configParts = req.configname.Split('.');

                switch(configParts.Length)
                {
                    case 1: // Just the platform name.
                        ExtractSettings(configParts[0], ref settings);
                        break;
                    case 4: // Platform.Build.Qfe.BetaGroupId
                        // First, take the settings for the platform.
                        ExtractSettings(configParts[0], ref settings);

                        // Now take the settings for that build, but no group
                        string buildConfig = String.Format(
                                "{0}.{1}.{2}.{3}",
                                configParts[0],
                                configParts[1],
                                configParts[2],
                                Guid.Empty);

                        ExtractSettings(buildConfig, ref settings);

                        // Now get their beta settingsx
                        if(new Guid(configParts[3]) != Guid.Empty)
                        {
                            ExtractSettings(req.configname, ref settings);
                        }
                        break;

                    default:
                    // I could put a little more effort into this, but it'll just be caught below...
                    throw new Exception("Invalid config string.  String needs to be either a platform or Platform.Build.Qfe.BetaGroupId format.");
                }
            }
            catch (Exception e)
            {
                // We deliberately hand back the same error here as the
                // case where we could parse the request, so that the attacker
                // doesn't know that they caused an exception
                hr = HResult.XONLINE_E_LIVEINFO_HIVE_INVALID_CONFIG;

                Xom.NtEvent(XEvent.Id.LIVEINFO_HIVE_HACK_ERROR_PROCESSING_REQUEST, e,
                    "Invalid GetLiveConfigInt request"
                );
            }
            finally
            {
                if (HResult.Failed(hr))
                {
                    XRLUtil.SetXRLResponse(
                        ctx.Response,
                        XOService.Liveinfo,
                        0,
                        hr
                        );
                }
                else
                {
                    // Set up the response
                    resp.settings = new LiveConfigSetting[settings.Values.Count];
                    settings.Values.CopyTo(resp.settings, 0);

                    XRLUtil.SetXRLResponse(
                        ctx.Response,
                        XOService.Liveinfo,
                        0,
                        hr,
                        resp);
                }

                string[] logParts = new string[] {
                    "GLCI",
                    req.configname,
                    hr.ToString()
                };

                string logMsg = String.Join("|", logParts);

                Xom.Log(XomAreaName.log, logMsg);

                Xom.Trace(XomAreaName.glcTrace, LogLevel.L_LOW, "GetLiveConfigInt: exiting.");
            }
        }

        public static void ExtractSettings(string config, ref Dictionary<string, LiveConfigSetting> dict)
        {
            // Note that if there's no settings, this doesn't throw an error.  That's fine.
            foreach(LiveHiveConfig c in GetLiveConfig.ClientConfigs)
            {
                if(c.Config == config)
                {
                    foreach(NameValuePair nvp in c.Settings)
                    {
                        LiveConfigSetting set = new LiveConfigSetting();
                        set.configname = c.Config;
                        set.name = LiveInfoUtil.UnescapeLiveRegistryString(nvp.Name);
                        set.value = LiveInfoUtil.UnescapeLiveRegistryString(nvp.Value);

                        dict[set.name] = set;
                    }
                }
            }
        }

        //
        // Can this instance be reused?
        // Since we hold no state in the requests, then the answer is yes.
        //
        public bool IsReusable { get { return true; } }
    }
}

