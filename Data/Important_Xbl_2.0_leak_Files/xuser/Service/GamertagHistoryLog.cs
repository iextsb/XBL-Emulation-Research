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
        public void GamertagHistoryLog(GamertagHistoryDetails gthd)
        {
            try
            {
                if (gthd == null)
                {
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "Null parameter: GamertagHistoryDetails"
                        );
                }

                GamertagHistoryExtension.Log(gthd);
            }
            catch (Exception e)
            {
                if (gthd != null)
                {
                    Logging.NtEvent(XEvent.Id.ACCOUNTS_GAMERTAG_HISTORY_LOG_ERROR, e,
                       "Error in gamertaglog for user {0} on machine {1}",
                       gthd.UserPuid, gthd.MachinePuid == null ? "<None>" : gthd.MachinePuid.ToString());
                }

                throw;
            }
            finally
            {
                if (gthd != null)
                {
                    Logging.Log(string.Format(
                        "GamertagHistoryLog|{0}|{1}|{2}|{3}",
                        (Puid)gthd.UserPuid, (Puid)(gthd.MachinePuid ?? 0), gthd.NewGamertag ?? string.Empty, gthd.OldGamertag ?? string.Empty
                    ));
                }
            }
        }

    }
}
