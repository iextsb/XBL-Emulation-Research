using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Web.Services;
using System.Xml.Serialization;
using System.Runtime.Serialization;
using System.Data.SqlTypes;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;

using Microsoft.Webstore.WstClient;

namespace xonline.server.xmachine.fd
{
       public partial class XMachine
       {
       public class RecoveryHistory : HistorySummary
       {
           public RecoveryHistoryDetails[] Details { get; set; }

           public RecoveryHistory()
           {
           }

           public RecoveryHistory(RecoveryHistoryDetails[] details)
               : base(details)
           {
           }
        }

        [WebMethod]
        public RecoveryHistory LookupRecoveryHistoryByMachinePuid(ulong machinePuid, ulong? userPuid, DateTime? since, bool details)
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
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                //We should pull from SecMachineHistory database, but if we are 
                //still in double write mode then we have not migrated
                //completely out of UODB so get from there if the
                //doublewrite setting is still set to true
                string databaseName = ConfigUtil.SecMachineHistoryWebstoreApp;

                string storedProcedureName = "p_xmachine_machine_recovery_history_get";

                if (Config.GetBoolSetting(Setting.xmachine_doubleWriteHistory))
                {
                    databaseName = ConfigUtil.UodbWebstoreApp;
                    storedProcedureName = "p_xuacs_machine_recovery_history_get";
                }

                Puid? tempuserPuid = userPuid.HasValue ? (Puid)userPuid : (Puid?)null;
                return LookupRecoveryHistoryByMachinePuidInternal(databaseName, storedProcedureName, (Puid)machinePuid, tempuserPuid, since, details);
            }
            catch (Exception e)
            {
                if ((e is XRLExceptionWithoutEvent) == false)
                {
                    FrontEndApp.LogException(e);
                }
                hr = XblException.GetHResult(e);
                throw;
            }
            finally
            {
                Xom.Log(
                    XomAreaName.log, "LookupRecoveryHistoryByMachinePuid|{0}|{1}|{2}",
                    hr, machinePuid.ToString(), userPuid == null ? "<none>" : userPuid.ToString()
                );
            }
        }

        private RecoveryHistory LookupRecoveryHistoryByMachinePuidInternal(string databaseName, string storedProcedureName, Puid machinePuid, Puid? userPuid, DateTime? since, bool details)
        {
            using (WSClient ws = new WSClient(databaseName, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.SetHashVal(machinePuid);
                ws.StoredProc = storedProcedureName;
                ws.AddParameter("@bi_machine_puid", machinePuid);

                if ((userPuid != null) && (userPuid != 0)) ws.AddParameter("@bi_user_puid", (Puid)userPuid);
                
                if (since != null) ws.AddParameter(ParamType.INPUT, "@dt_since", (DateTime)since);
                ws.AddParameter(ParamType.INPUT, "@b_details", details ? 1 : 0);
                ws.AddParameter(ParamType.RETVAL, "@hr", (int)HResult.S_OK);

                using (WstDataReader reader = ws.Execute())
                {
                    HResult hr = (uint)ws.GetIntParameter("@hr");
                    if (hr.IsSuccess())
                    {
                        if (!reader.Read())
                        {
                            throw new XRLException(
                                    HResult.XONLINE_E_DATABASE_RESULT_ERROR,
                                    XEvent.Id.ACCOUNTS_HISTORY_GET_ERROR,
                                    "Error reading history summary information"
                                );
                        }

                        RecoveryHistory rh = new RecoveryHistory();

                        rh.Unique = WSClient.IsDBNull(reader, "i_unique") ? 0 : WSClient.GetInt32(reader, "i_unique");
                        rh.Total = WSClient.IsDBNull(reader, "i_total") ? 0 : WSClient.GetInt32(reader, "i_total");
                        rh.First = WSClient.IsDBNull(reader, "dt_first") ? (DateTime?)null : WSClient.GetDateTime(reader, "dt_first");
                        rh.Last = WSClient.IsDBNull(reader, "dt_last") ? (DateTime?)null : WSClient.GetDateTime(reader, "dt_last");

                        if (details && reader.NextResult())
                        {
                            int i = 0;
                            rh.Details = new RecoveryHistoryDetails[rh.Total];

                            while (reader.Read())
                            {
                                rh.Details[i] = new RecoveryHistoryDetails();

                                rh.Details[i].UserPuid = WSClient.GetPuid(reader, "bi_user_puid");
                                rh.Details[i].MachinePuid = WSClient.IsDBNull(reader, "bi_machine_puid") ? 0 : WSClient.GetPuid(reader, "bi_machine_puid");
                                rh.Details[i].IpAddress = WSClient.IsDBNull(reader, "vc_ip_address") ? null : WSClient.GetString(reader, "vc_ip_address");
                                rh.Details[i].Timestamp = WSClient.GetDateTime(reader, "dt_timestamp");
                                rh.Details[i].HResult = WSClient.GetHResult(reader, "i_hr");
                                rh.Details[i].Reason = WSClient.GetByte(reader, "ti_reason");

                                rh.Details[i].PassportPuid = WSClient.GetPuid(reader, "bi_user_passport_puid");
                                rh.Details[i].InitDetails();
                                i++;
                            }
                        }

                        return rh;
                    }
                    else
                        return null;
                }
            }
        }
    }
}
