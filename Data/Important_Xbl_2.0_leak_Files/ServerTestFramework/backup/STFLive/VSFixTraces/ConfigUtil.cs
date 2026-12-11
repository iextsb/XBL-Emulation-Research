using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Xml;

namespace STF.common.config
{
    [ComVisible(false)]
    public static class ConfigUtil
    {
        public static uint IpAddressToDword( IPAddress ip )
        {
            byte[] addr = ip.GetAddressBytes();
            return ((uint)addr[3]) + ((uint)addr[2] << 8) + ((uint)addr[1] << 16) + ((uint)addr[0] << 24);
        }

        public static string UodbWebstoreApp
        {
            get
            {
                IVirtualInterfaceInfo vInterfaceInfo = Config.GetVirtualInterface(VirtualInterface.uodb, Config.SiteId);

                return vInterfaceInfo.WebstoreApp;
            }
        }

        public static string SecpDbWebstoreApp
        {
           get
           {
               IVirtualInterfaceInfo vInterfaceInfo = Config.GetVirtualInterface(VirtualInterface.secpdb, Config.SiteId);
               return vInterfaceInfo.WebstoreApp;
           }
        }

        public static string SecDbWebstoreApp
        {
           get
           {
               IVirtualInterfaceInfo vInterfaceInfo = Config.GetVirtualInterface(VirtualInterface.secdb, Config.SiteId);
               return vInterfaceInfo.WebstoreApp;
           }
        }

        public static string TokendbWebstoreApp
        {
            get
            {
                IVirtualInterfaceInfo vInterfaceInfo = Config.GetVirtualInterface(VirtualInterface.tokendb, Config.SiteId);

                return vInterfaceInfo.WebstoreApp;
            }
        }

        public static string UserCommercedbWebstoreApp
        {
            get
            {
                IVirtualInterfaceInfo vInterfaceInfo = Config.GetVirtualInterface(VirtualInterface.usercommercedb, Config.SiteId);

                return vInterfaceInfo.WebstoreApp;
            }
        }

        public static string EventSysDbWebstoreApp
        {
            get
            {
                IVirtualInterfaceInfo vInterfaceInfo = Config.GetVirtualInterface(VirtualInterface.eventsysdb, Config.SiteId);

                return vInterfaceInfo.WebstoreApp;
            }
        }

        public static string NpdbWebstoreApp
        {
            get
            {
                IVirtualInterfaceInfo vInterfaceInfo = Config.GetVirtualInterface(VirtualInterface.npdb, Config.SiteId);

                return vInterfaceInfo.WebstoreApp;
            }
        }

        public static string GetWebstoreApp(string viface)
        {
            IVirtualInterfaceInfo vInterfaceInfo = Config.GetVirtualInterface(viface, Config.SiteId);
            return vInterfaceInfo.WebstoreApp;
        }


        public static string FECatalogDBXboxConnectionString
        {
            get
            {
                IVirtualInterfaceInfo fexbox = Config.GetVirtualInterface(VirtualInterface.fecatalogdbxbox);
                return fexbox.SqlConnectionString;
            }
        }

        public static IVirtualInterfaceInfo FECatalogDBZuneVirtualInterfaceInfo
        {
            get
            {
                string virtualInterfaceName = Config.GetSetting(Setting.catalog_activeFECatalogDBZuneVirtualInterface);

                try
                {
                    IVirtualInterfaceInfo fezune = Config.GetVirtualInterface(virtualInterfaceName);
                    return fezune;
                }
                catch (ApplicationException e)
                {
                    throw new ApplicationException(string.Format(
                        "There was a problem loading the FECatalogDBZune virtual interface '{0}' from the " +
                        "catalog_activeFECatalogDBZuneVirtualInterface setting.  Have the Zune NPDB-upgrade scripts " +
                        "been run in this environment?\n", virtualInterfaceName), e);
                }
            }
        }

        public static string FECatalogDBZuneConnectionString
        {
            get
            {
                IVirtualInterfaceInfo fezune = FECatalogDBZuneVirtualInterfaceInfo;
                return fezune.SqlConnectionString;
            }
        }

        public static IVirtualInterfaceInfo FECatalogDBSearchVirtualInterfaceInfo
        {
            get
            {
                string virtualInterfaceName = Config.GetSetting(Setting.catalog_activeFECatalogDBSearchVirtualInterface);
                try
                {
                    IVirtualInterfaceInfo feSearch = Config.GetVirtualInterface(virtualInterfaceName);
                    return feSearch;
                }
                catch (ApplicationException e)
                {
                    throw new ApplicationException(string.Format(
                        "There was a problem loading the FECatalogDBSearch virtual interface '{0}' from the " +
                        "catalog_activeFECatalogDBSearchVirtualInterface setting.  Have the Zune NPDB-upgrade scripts " +
                        "been run in this environment?\n", virtualInterfaceName), e);
                }
            }
        }

        public static string FECatalogDBSearchConnectionString
        {
            get
            {
                IVirtualInterfaceInfo feSearch = FECatalogDBSearchVirtualInterfaceInfo;
                return feSearch.SqlConnectionString;
            }
        }

        public static string NpdbConnectionString
        {
            get
            {
                return Config.NpdbConnectionString;
            }
        }

        public static string WebdbConnectionString
        {
            get
            {
                IInterfaceInfo webdb = Config.GetSingleInterface(Interface.webdb);
                return webdb.SqlConnectionString;
            }
        }

        public static string ToolsdbConnectionString
        {
            get
            {
                IInterfaceInfo toolsdb = Config.GetSingleInterface(Interface.toolsdb);
                return toolsdb.SqlConnectionString;
            }
        }

        //
        // Web services
        //
        public static string AlertsWebServiceURL
        {
            get
            {
                IVirtualInterfaceInfo wcalerts = Config.GetVirtualInterface(VirtualInterface.wcalerts, 1);
                return string.Format("http://{0}:{1}/alerts/alerts.asmx", wcalerts.IPAddressString, wcalerts.Port);
            }
        }

        public static string QueryWebServiceURL
        {
            get
            {
                IVirtualInterfaceInfo wcquery = Config.GetVirtualInterface(VirtualInterface.wcquery, 1);
                return string.Format("http://{0}:{1}/query/query.asmx", wcquery.IPAddressString, wcquery.Port);
            }
        }

        public static string PresenceWebServiceURL
        {
            get
            {
                IVirtualInterfaceInfo wcpresence = Config.GetVirtualInterface(VirtualInterface.wcpresence, 1);
                return string.Format("http://{0}:{1}/presence/presence.asmx", wcpresence.IPAddressString, wcpresence.Port);
            }
        }

        public static string GetUserCommerceWebstoreApp()
        {
            return ConfigUtil.UserCommercedbWebstoreApp;
        }

        public static string GetParams(string[,] parameters)
        {
            string str = "";

            for (int n = 0; n < parameters.GetLength(0); n++)
            {
                if (String.IsNullOrEmpty(parameters[n,0]))
                {
                    continue;
                }
                str = String.Concat(
                    str,
                    parameters[n,0],
                    "=",
                    parameters[n,1],
                    ";"
                    );
            }
            return str;
        }

        public static string[,] GetParams(string str)
        {
            if ( str == null )
            {
                return null;
            }

            string[] pairs = str.Split( new char[] { ';' } );
            pairs = Array.FindAll<string>(pairs, delegate(string s) {
                 return !String.IsNullOrEmpty(s);
            });
            string[] param;
            string[,] paramList = new string[pairs.Length, 2];
            char[] pairDelim = new char[] { '=' };

            for (int n = 0; n < pairs.Length; n++)
            {
                param = pairs[n].Split( pairDelim );

                if (param.Length != 2)
                {
// TODO: to call Xom.NtEvent now would require bringing a dependency on
// STF.server.mgmt.mc into components that don't have that now.
// Instead of logging and continuing, this should really throw an exception
// with an event id of XEvent.Id.COMMON_CONFIG_239.  I don't want to change the
// behavior of this now with all of the config churn but once everything has
// stabilized and there is a 1-box environment, I will change this.
                    return null;
                }

                paramList[n,0] = param[0].ToLower();
                paramList[n,1] = param[1];
            }

            return paramList;
        }

        public static string[,] GetParams(string str, string defaults)
        {
            bool found;
            int  index;
            int  m;
            int  n;
            int  total;

            if ( defaults == null )
            {
                return GetParams(str);
            }
            if ( str == null)
            {
                return GetParams(defaults);
            }

            string[,] pairs = GetParams(str);
            string[,] defaultPairs = GetParams(defaults);

            //
            // We have to store at least the original number of entries
            //
            total = pairs.GetLength(0);

            //
            // Count the number of pairs we will need for the final result
            //
            for (n = 0; n < defaultPairs.GetLength(0); n++)
            {
                found = false;

                for (m = 0; m < pairs.GetLength(0); m++)
                {
                    if (pairs[m,0] == defaultPairs[n,0])
                    {
                        found = true;
                        break;
                    }
                }

                if (found == false)
                {
                    total++;
                }
            }

            //
            // Build a final pairs that can hold the merged set
            //
            string[,] final = new string[total, 2];

            //
            // Copy in the original values
            //
            for (n = 0; n < pairs.GetLength(0); n++)
            {
                final[n,0] = pairs[n,0];
                final[n,1] = pairs[n,1];
            }

            //
            // Copy in the missing entries
            //
            for (index = pairs.GetLength(0), n = 0; n < defaultPairs.GetLength(0); n++)
            {
                found = false;

                for (m = 0; m < pairs.GetLength(0); m++)
                {
                    if (pairs[m,0] == defaultPairs[n,0])
                    {
                        found = true;
                        break;
                    }
                }

                if (found == false)
                {
                    final[index,0] = defaultPairs[n,0];
                    final[index,1] = defaultPairs[n,1];
                    index++;
                }
            }

            return final;
        }
    }
}
