using System;
using System.Collections.Generic;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.sql.webstore;
using xonline.xuser.contract;

using Microsoft.Webstore.WstClient;

namespace xonline.xuser.service
{
    public partial class XUser : IXUser
    {
        public void RecoveryHistoryLog(RecoveryHistoryDetails rhd)
        {
            try
            {
                if (rhd == null)
                {
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "Null parameter: RecoveryHistoryDetails"
                        );
                }

                RecoveryHistoryExtension.Log(rhd);
            }
            catch (Exception e)
            {
                if (rhd != null)
                {
                    Logging.NtEvent(XEvent.Id.ACCOUNTS_GAMERTAG_HISTORY_LOG_ERROR, e,
                       "Error in recoverylog for user {0} on machine {1}",
                       rhd.UserPuid, rhd.MachinePuid == null ? "<None>" : rhd.MachinePuid.ToString());
                }

                throw;
            }
            finally
            {
                if (rhd != null)
                {
                    Logging.Log(string.Format(
                        "RecoveryHistoryLog|{0}|{1}|{2}",
                        (Puid)rhd.UserPuid,
                        rhd.MachinePuid == null ? "<None>" : rhd.MachinePuid.ToString(),
                        rhd.PassportPuid.ToString()
                    ));
                }
            }
        }
    }
}
