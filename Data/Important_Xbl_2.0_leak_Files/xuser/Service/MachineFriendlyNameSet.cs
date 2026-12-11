using System;
using Microsoft.Webstore.WstClient;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.sql.webstore;
using xonline.xuser.contract;

using Microsoft.XboxLive.Auth.Policy;

namespace xonline.xuser.service
{
    public partial class XUser : IXUser
    {
        /// <summary>
        /// MachineFriendlyNameSet, set a friendly name for the specified machine
        /// so the user can more easily refer to it.
        /// </summary>
        /// <param name="userPuid">User puid</param>
        /// <param name="machinePuid">Machine puid</param>
        /// <param name="friendlyName">User friendly name for machine</param>
        public void MachineFriendlyNameSet(
            ulong userPuid,
            ulong  machinePuid,
            string friendlyName
        )
        {
            HResult hr = HResult.S_OK;

            try
            {
                if (userPuid == 0)
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid user puid, {0}", userPuid);
                else if (machinePuid == 0)
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid machine puid, {0}", machinePuid);
                else if ((friendlyName != null) && (friendlyName.Length > 64)) {
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid friendly name, {0}", friendlyName);
                }

                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.StoredProc = "p_xuser_machine_friendly_name_set";
                    ws.SetHashVal(userPuid);

                    ws.AddParameter("@bi_user_puid",     userPuid);
                    ws.AddParameter("@bi_machine_puid",  machinePuid);
                    if (friendlyName != null) ws.AddParameter("@vc_friendly_name", friendlyName);

                    ws.AddParameter(ParamType.RETVAL, "@hr", 0);

                    using (WstDataReader reader = ws.Execute())
                    {
                        hr = (uint) ws.GetIntParameter("@hr");
                        
                        if (hr.IsFailure()) {
                            throw new XblException(hr, "Error setting friendly name for user {0}, machine {1}", (Puid) userPuid, (Puid) machinePuid);
                        }
                    }
                }
            }

            catch (Exception e) {
                hr = XblException.GetHResult(e);
                throw;
            }

            finally {
                Logging.Log(string.Format(
                    "MachineFriendlyNameSet|{0}|{1}|{2}|{3}",
                    hr, (Puid) userPuid, (Puid) machinePuid, friendlyName ?? string.Empty
                ));
            }
        }
    }
}


