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
        public void PassportHistoryLog(PassportHistoryDetails phd)
        {
            try
            {
                if (phd == null)
                {
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "Null parameter: PassportHistoryDetails"
                        );
                }

                PassportHistoryExtension.Log(phd);
            }
            catch (Exception e)
            {
                if (phd != null)
                {
                    Logging.NtEvent(XEvent.Id.ACCOUNTS_GAMERTAG_HISTORY_LOG_ERROR, e,
                       "Error in passportlog for user {0} on machine {1}",
                       phd.UserPuid, phd.MachinePuid == null ? "<None>" : phd.MachinePuid.ToString());
                }

                throw;
            }
            finally
            {
                if (phd != null)
                {
                    Logging.Log(string.Format(
                        "PassportHistoryLog|{0}|{1}|{2}|{3}",
                        (Puid)phd.UserPuid, (Puid)(phd.MachinePuid ?? 0), phd.NewPassportPuid ?? 0, phd.OldPassportPuid ?? 0
                    ));
                }
            }
        }
    }
}
