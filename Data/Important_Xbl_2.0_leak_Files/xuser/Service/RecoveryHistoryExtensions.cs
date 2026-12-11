using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data.SqlTypes;
using Microsoft.Webstore.WstClient;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.user;
using xonline.common.sql.webstore;
using xonline.common.crypto;
using xonline.xuser.contract;
using xonline.common.mgmt;
using CORE = xonline.core.history;

namespace xonline.xuser.service
{
    public static class RecoveryHistoryExtension
    {
        #region ReadData
        public static void ReadDetail(this RecoveryHistoryDetails rhd, WstDataReader reader)
        {
            if (rhd != null)
            {
                rhd.UserPuid = WSClient.GetPuid(reader, "bi_user_puid");
                rhd.MachinePuid = WSClient.IsDBNull(reader, "bi_machine_puid") ? (Puid?)null : WSClient.GetPuid(reader, "bi_machine_puid");
                rhd.IpAddress = WSClient.IsDBNull(reader, "vc_ip_address") ? null : WSClient.GetString(reader, "vc_ip_address");
                rhd.Timestamp = WSClient.GetDateTime(reader, "dt_timestamp");
                rhd.HResult = WSClient.GetHResult(reader, "i_hr");
                rhd.Reason = WSClient.GetByte(reader, "ti_reason");

                rhd.PassportPuid = WSClient.GetPuid(reader, "bi_user_passport_puid");
                rhd.InitDetails();
            }
        }

        public static RecoveryHistory Read(this RecoveryHistory rh, WstDataReader reader, bool details)
        {
            if (rh != null)
            {
                if (!reader.Read())
                {
                    throw new XRLException(
                            HResult.XONLINE_E_DATABASE_RESULT_ERROR,
                            XEvent.Id.ACCOUNTS_HISTORY_GET_ERROR,
                            "Error reading history summary information"
                        );
                }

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

                        rh.Details[i++].ReadDetail(reader);
                    }
                }
            }
            return rh;
        }

        #endregion

        #region LogData
        public static void LogDetail(this RecoveryHistoryDetails rhd, HistoryParams historyParams, string databaseName)
        {
            if (rhd != null)
            {
                Puid hashVal = (Puid)rhd.UserPuid;

                using (WSClient ws = new WSClient(databaseName, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    // parameterized stored procedures  and  hashes
                    // allow writes to different  tables/partitions

                    ws.StoredProc = historyParams.StoredProc;
                    ws.SetHashVal(hashVal);

                    // add all of the standard fields to the record

                    ws.AddParameter("bi_user_puid", rhd.UserPuid);
                    ws.AddParameter("dt_timestamp", rhd.Timestamp);
                    ws.AddParameter("i_hr", rhd.HResult);
                    ws.AddParameter("ti_reason", (byte)rhd.Reason);

                    // some common fields can be null.  check  that

                    if (rhd.MachinePuid != 0) ws.AddParameter("bi_machine_puid", (Puid)rhd.MachinePuid);
                    if (rhd.IpAddress != null) ws.AddParameter("vc_ip_address", rhd.IpAddress);
                    ws.AddParameter("dt_since", DateTime.UtcNow.AddDays(-historyParams.Interval));
                    ws.AddParameter("si_hash_bucket", ws.Partition);

                    // finally we add the operation specific params
                    // for particular operational details we record

                    RecoveryHistoryExtension.AddParams(rhd, ws);

                    // add return value to receive the return value

                    HResult hr = HResult.S_OK;
                    ws.AddParameter(ParamType.RETVAL, "@hr", hr);

                    // execute and convert result set into  history
                    // summary used to test  configured  thresholds

                    try
                    {
                        using (WstDataReader reader = ws.Execute())
                        {
                            if ((hr = (uint)ws.GetIntParameter("@hr")).IsFailure())
                            {
                                throw new XRLException(
                                    hr, XEvent.Id.ACCOUNTS_HISTORY_LOG_ERROR, "Error logging history"
                                );
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        if (e.InnerException is SqlException)
                        {
                            SqlException sqlExcept = (SqlException)e.InnerException;

                            if ((sqlExcept.Number == 2601) || (sqlExcept.Number == 2627))//duplicate key
                            {
                                throw new XRLException(
                                    hr, XEvent.Id.ACCOUNTS_HISTORY_LOG_ERROR,
                                    "Existing log record found"
                                );
                            }
                        }
                    }
                }
            }
        }

        public static void Log(this RecoveryHistoryDetails rhd)
        {
            HResult hr = HResult.S_OK;

            if (rhd == null)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Null parameter: RecoveryHistoryDetails"
                    );
            }

            if (rhd.Timestamp < (DateTime)SqlDateTime.MinValue)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid Timestamp:{0}",
                    rhd.Timestamp.ToString()
                    );
            }

            if (rhd.PassportPuid == 0)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "PassportPuid is invalid: {0}",
                    rhd.PassportPuid
                    );
            }

            if (Enum.IsDefined(typeof(xonline.core.history.HistoryReason), (int)rhd.Reason) == false)
            {
                //we did not find the machine puid, it is not valid
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "HistoryReason is invalid: {0}",
                    rhd.Reason
                    );
            }

            if (rhd.MachinePuid == null || rhd.MachinePuid == 0 || rhd.MachinePuid.HasValue == false)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Null parameter:MachinePuid"
                    );
            }
             
            if (XOn.XboxId.IsMachinePuid((UInt64)rhd.MachinePuid) == false)
            {
                     throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid: {0}",
                    rhd.MachinePuid
                    );
            }

            try
            {
                User validateUser = new User(rhd.UserPuid);

                if (string.IsNullOrEmpty(validateUser.Gamertag))
                {
                    //we did not find the machine puid, it is not valid
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "UserPuid is invalid: {0}",
                        rhd.UserPuid
                        );
                }
            }
            catch (Exception e)
            {
                hr = XblException.GetHResult(e);

                if (e is ExceptionWithEventId)
                {
                    Logging.NtEvent((ExceptionWithEventId)e, "Error validating user '{0}'", (Puid)rhd.UserPuid);
                }

                throw;
            }

            LogDetail(rhd, _userParams, ConfigUtil.SecUserHistoryWebstoreApp);

            if (Config.GetBoolSetting(Setting.xuser_doubleWriteHistory))
            {
                LogDetail(rhd, _userParamsUODB, ConfigUtil.UodbWebstoreApp);
            }

        }
        #endregion

        private static void AddParams(this RecoveryHistoryDetails rhd, WSClient ws)
        {
            if (rhd != null)
            {
                ws.AddParameter("bi_user_passport_puid", (Puid) rhd.PassportPuid);
            }
        }

        private static HistoryParams _userParams = new HistoryParams(
             "p_xuser_user_recovery_history_add",
             Setting.xuacs_userRecoveryThreshold,
             Setting.xuacs_userRecoveryIntervalDays,
             XEvent.Id.ACCOUNTS_USER_RECOVERY_THRESHOLD_EXCEEDED,
             "User {0} exceeded recovery threshold of {1} unique machines in {2} days",
             (byte)CORE.HistoryReason.RecoverAccount
         );

        private static HistoryParams _userParamsUODB = new HistoryParams(
             "p_xuacs_user_recovery_history_add",
             Setting.xuacs_userRecoveryThreshold,
             Setting.xuacs_userRecoveryIntervalDays,
             XEvent.Id.ACCOUNTS_USER_RECOVERY_THRESHOLD_EXCEEDED,
             "User {0} exceeded recovery threshold of {1} unique machines in {2} days",
             (byte)CORE.HistoryReason.RecoverAccount
         );
    }
}
