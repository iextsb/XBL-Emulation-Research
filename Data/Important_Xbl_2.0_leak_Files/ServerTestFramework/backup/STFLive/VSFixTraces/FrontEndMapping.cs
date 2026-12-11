using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Reflection;
using System.Web;

using STF.common.config;
using STF.common.exceptions;
using STF.common.service;
using STF.common.installer;
using STF.common.sql.sqlclient;

namespace STF.common.feapp
{
    internal class FrontEndMapping : Dictionary<string, XOService>
    {
        private string _xrl;

        private FrontEndMapping(string xrl)
        {
            _xrl = xrl.ToLower();
        }

        /// <summary>
        /// Return a list of interfaces that are valid for the mapping
        /// </summary>
        internal string[] Interfaces {
            get { 
                string[] interfaces = new string[Count];
                Keys.CopyTo(interfaces, 0);
                return interfaces;
            }
        }

        #region Static Methods

        // initialize the dictionary to empty.  that way if we fail
        // to load the mappings we can run without a null reference

        private static Dictionary<string, FrontEndMapping> _mappings = new Dictionary<string, FrontEndMapping>();
        private static string[] _interfaces = null;

        static FrontEndMapping()
        {
            List<string> interfaces = new List<string>();

            // get the list of interfaces on which we are  listening  by
            // reflecting on assembly attributes for XomIisConfigurators

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                foreach (XomInstallerAttribute attribute in assembly.GetCustomAttributes(typeof(XomInstallerAttribute), true)) {
                    if (attribute.ConfiguratorType != typeof(XomIisConfigurator)) continue;
                    interfaces.Add(attribute.InterfaceKey);
                }
            }

            Config.XrlMappingsChange += new XrlMappingsChangeEventHandler(OnXrlMappingsChange);
            LoadMappings(_interfaces = interfaces.ToArray());
        }

        /// <summary>
        /// Get mapping for the current call by taking the raw URL
        /// from the HTTP context as a key to lookup in our mappnig table
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
                                              
        internal static FrontEndMapping Get(HttpContext context) {
            return Get(context.Request.RawUrl.Split('?')[0].ToLower());
        }

        internal static FrontEndMapping Get(string xrl) {
            if (_mappings.ContainsKey(xrl)) return _mappings[xrl];
            throw new XblException(HResult.E_FAIL, "No mapping found for '" + xrl + "'");
        }

        private static void OnXrlMappingsChange(object sender, EventArgs e) {
            LoadMappings(_interfaces);
        }

        private static void LoadMappings(string[] interfaces) 
        {
            FrontEndMapping mapping;
            Dictionary<string, FrontEndMapping> mappings = new Dictionary<string, FrontEndMapping>(StringComparer.OrdinalIgnoreCase);

            // for each interface defined by this front end

            for (int i = 0; i < interfaces.Length; i++) 
            {
                using (SqlClient client = new SqlClient(Interface.npdb))
                {
                    // get the interface to get the vdir, vsite and service id

                    IInterfaceInfo interfaceInfo = Config.GetInterface(_interfaces[i]);
                    client.ClearParameters();

                    client.StoredProc = "p_xrlscan_get_valid_xrls";
                    client.AddParameter("@vc_server", Config.Server);
                    client.AddParameter("@vc_vdir", interfaceInfo.VDir);
                    client.AddParameter("@vc_vsite", interfaceInfo.VSite);

                    // add the mapping records for each xrl. if there is
                    // is already a mapping just add the interface to it

                    using (SqlDataReader reader = client.Execute())
                    {
                        while (reader.Read())
                        {
                            string xrl = reader.GetString(reader.GetOrdinal("vc_xrl"));

                            // check if there is an existing mapping. if
                            // not then we create a new one for this xrl

                            if (!mappings.TryGetValue(xrl, out mapping)) {
                                mappings[xrl] = mapping = new FrontEndMapping(xrl);
                            }

                            // add this interface to the    xrl  mapping
                            mapping.Add(interfaceInfo.Interface, (XOService) interfaceInfo.ServiceId);
                        }
                    }
                }
            }

            // replace original mapping dictionary with new dictionary
            _mappings = mappings;
        }
        #endregion
    }
}
