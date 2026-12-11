using System;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.sql.webstore;
using xonline.xuser.contract;

using Microsoft.Webstore.WstClient;
using Microsoft.XboxLive.Auth;
using Microsoft.XboxLive.Auth.Policy;
using Microsoft.XboxLive.Auth.Claims;

namespace xonline.xuser.service
{
    public partial class XUser : IXUser
    {
        /// <summary>
        /// MachineTrustLevelSet, for the specified used, set the trust level
        /// for the specified machine.   Caller must supply a XUID claim  for
        /// the user and if setting the trust level to Trusted,  a device  id
        /// claim.
        /// </summary>
        /// <param name="userPuid">User puid</param>
        /// <param name="machinePuid">Machine puid</param>
        /// <param name="trustLevel">trust level</param>
        public void MachineTrustLevelSet(
            ulong userPuid,
            ulong machinePuid,
            MachineTrustLevel trustLevel
        )
        {
            HResult hr = HResult.S_OK;

            try {
                if (userPuid == 0)
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid user puid, {0}", userPuid);
                else if (machinePuid == 0)
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid machine puid, {0}", machinePuid);

                // when raising the trust on a given machine  then
                // the caller needs to be signed into that machine
                
                else if (trustLevel == MachineTrustLevel.Trusted) {

                    // check for device claim  issued  by  default
                    // issuer (xsts) or if the  call  is  internal

                    AuthHelper authHelper = new AuthHelper();

                    if (! authHelper.IsInternal()) {
                        if (! authHelper.VerifyEquals(AuthClaimTypes.DeviceId, machinePuid)) {
                            throw new XblException(
                                HResult.XONLINE_E_ACCESS_DENIED, "Invalid machine puid, {0}", machinePuid
                            );
                        }
                    }
                }
                
                // they have to set to trusted or untrusted, we do
                // not support any other temporary values like  -1

                else if (trustLevel != MachineTrustLevel.Untrusted) {
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid trust level, {0}", trustLevel);
                }

                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.StoredProc = "p_xuser_machine_trust_level_set";
                    ws.SetHashVal(userPuid);

                    ws.AddParameter("@bi_user_puid", userPuid);
                    ws.AddParameter("@bi_machine_puid", machinePuid);
                    ws.AddParameter("@i_trust_level", (int) trustLevel);
                    ws.AddParameter(ParamType.RETVAL, "@hr", 0);

                    using (WstDataReader reader = ws.Execute())
                    {
                        hr = (uint) ws.GetIntParameter("@hr");
                        
                        if (hr.IsFailure()) {
                            throw new XblException(hr, "Error setting trust level for user {0}, machine {1}", (Puid) userPuid, (Puid) machinePuid);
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
                    "MachineTrustLevelSet|{0}|{1}|{2}|{3}", hr, (Puid) userPuid, (Puid) machinePuid, trustLevel
                ));
            }
        }
    }
}


