using System;
using System.Collections.Generic;
using System.Data.SqlTypes;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.sql.webstore;
using xonline.xuser.contract;

using Microsoft.Webstore.WstClient;
//using Microsoft.XboxLive.Auth.Policy;

namespace xonline.xuser.service
{
    public partial class XUser : IXUser
    {
        /// <summary>
        /// RecoveryHistoryGet, for the specified user 
        /// get the history </summary>
        /// <param name="userPuid">User puid</param>
		/// <param name="machinePuid">Machine puid</param>
        /// <param name="ipaddress">ipaddress name</param>
        /// <param name="since">history since a given date and time</param>
        /// <returns>returns zero or records matching the specified criteria</returns>
        public RecoveryHistory RecoveryHistoryGet(
            ulong userPuid, 
			ulong? machinePuid,
            DateTime? since, 
            bool details
            )
        {
            HResult hr = HResult.S_OK;

            if (since.HasValue == true && since.Value < (DateTime)SqlDateTime.MinValue)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid since:{0}",
                    since.Value
                    );
            }

            try 
            {
                if (userPuid == 0) 
				{
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid user puid: {0}", (Puid) userPuid);
                }

                //We should pull from SecUserHistory database, but if we are 
                //still in double write mode then we have not migrated
                //completely out of UODB so get from there if the
                //doublewrite setting is still set to true
                string databaseName = ConfigUtil.SecUserHistoryWebstoreApp;

                string storedProcedureName = "p_xuser_user_recovery_history_get";

                if (Config.GetBoolSetting(Setting.xuser_doubleWriteHistory))
                {
                    databaseName = ConfigUtil.UodbWebstoreApp;
                    storedProcedureName = "p_xuacs_user_recovery_history_get";
                }

                Puid? tempMachinePuid = machinePuid.HasValue ? (Puid)machinePuid : (Puid?)null;

                //GetByUserPuid
                return GetRecoveryByUserPuid(databaseName, storedProcedureName, (Puid)userPuid, tempMachinePuid, since, details);
            }
            catch (Exception e) {
                hr = XblException.GetHResult(e);
                throw;
            }

            finally
            {
                Logging.Log(string.Format(
                    "RecoveryHistoryGet|{0}|{1}|{2}|{3}",
                    hr, 
					(Puid) userPuid,
					machinePuid == null ? "<none>" : machinePuid.ToString(),
                    since.HasValue       ? since.ToString()                : string.Empty
                ));
            }
             
        }

        private static RecoveryHistory GetRecoveryHistory(WSClient ws, DateTime? since, bool details)
        {
            if (since != null) ws.AddParameter(ParamType.INPUT, "@dt_since", (DateTime)since);
            ws.AddParameter(ParamType.INPUT, "@b_details", details ? 1 : 0);
            ws.AddParameter(ParamType.RETVAL, "@hr", (int)HResult.S_OK);

            using (WstDataReader reader = ws.Execute())
            {
                HResult hr = (uint)ws.GetIntParameter("@hr");
                if (hr.IsSuccess())
                {
                    return RecoveryHistoryExtension.Read(new RecoveryHistory(), reader, details);
                }
                else
                    return null;
            }
        }

        private static RecoveryHistory GetRecoveryByUserPuid(string databaseName, string storedProcedureName, Puid userPuid, Puid? machinePuid, DateTime? since, bool details)
        {
            using (WSClient ws = new WSClient(databaseName, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.SetHashVal(userPuid);
                ws.StoredProc = storedProcedureName;
                ws.AddParameter("@bi_user_puid", userPuid);
                if (machinePuid != null && machinePuid != 0) 
				{
			        ws.AddParameter("@bi_machine_puid", (Puid) machinePuid);
				}
                return GetRecoveryHistory(ws, since, details);
            }
        }
    }
}
