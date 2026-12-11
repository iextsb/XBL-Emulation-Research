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
    public static class PassportHistoryExtension
    {
        #region ReadData
        public static void ReadDetail(this PassportHistoryDetails phd, WstDataReader reader)
        {
            if (phd != null)
            {
                phd.UserPuid = WSClient.GetPuid(reader, "bi_user_puid");
                phd.MachinePuid = WSClient.IsDBNull(reader, "bi_machine_puid") ? (Puid?)null : WSClient.GetPuid(reader, "bi_machine_puid");
                phd.IpAddress = WSClient.IsDBNull(reader, "vc_ip_address") ? null : WSClient.GetString(reader, "vc_ip_address");
                phd.Timestamp = WSClient.GetDateTime(reader, "dt_timestamp");
                phd.HResult = WSClient.GetHResult(reader, "i_hr");
                phd.Reason = WSClient.GetByte(reader, "ti_reason");

                phd.OldPassportPuid = WSClient.IsDBNull(reader, "bi_old_passport_puid") ? (Puid?)null : WSClient.GetPuid(reader, "bi_old_passport_puid");
                phd.NewPassportPuid = WSClient.IsDBNull(reader, "bi_new_passport_puid") ? (Puid?)null : WSClient.GetPuid(reader, "bi_new_passport_puid");

                phd.InitDetails();
            }
        }

        public static PassportHistory Read(this PassportHistory ph, WstDataReader reader, bool details)
        {
            if (ph != null)
            {
                if (!reader.Read())
                {
                    throw new XRLException(
                            HResult.XONLINE_E_DATABASE_RESULT_ERROR,
                            XEvent.Id.ACCOUNTS_HISTORY_GET_ERROR,
                            "Error reading history summary information"
                        );
                }
                
                ph.Unique = WSClient.IsDBNull(reader, "i_unique") ? 0 : WSClient.GetInt32(reader, "i_unique");
                ph.Total = WSClient.IsDBNull(reader, "i_total") ? 0 : WSClient.GetInt32(reader, "i_total");
                ph.First = WSClient.IsDBNull(reader, "dt_first") ? (DateTime?)null : WSClient.GetDateTime(reader, "dt_first");
                ph.Last = WSClient.IsDBNull(reader, "dt_last") ? (DateTime?)null : WSClient.GetDateTime(reader, "dt_last");

                if (details && reader.NextResult())
                {
                    int i = 0;
                    ph.Details = new PassportHistoryDetails[ph.Total];

                    while (reader.Read())
                    {
                        ph.Details[i] = new PassportHistoryDetails();

                        ph.Details[i++].ReadDetail(reader);
                    }
                }
            }
            return ph;
        }

        #endregion

        #region LogData
        public static void LogDetail(this PassportHistoryDetails phd, HistoryParams historyParams, string databaseName)
        {
            if (phd != null)
            {
                Puid hashVal = (Puid)phd.UserPuid;

                using (WSClient ws = new WSClient(databaseName, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    // parameterized stored procedures  and  hashes
                    // allow writes to different  tables/partitions

                    ws.StoredProc = historyParams.StoredProc;
                    ws.SetHashVal(hashVal);

                    // add all of the standard fields to the record

                    ws.AddParameter("bi_user_puid", phd.UserPuid);
                    ws.AddParameter("dt_timestamp", phd.Timestamp);
                    ws.AddParameter("i_hr", phd.HResult);
                    ws.AddParameter("ti_reason", (byte)phd.Reason);

                    // some common fields can be null.  check  that

                    if (phd.MachinePuid != 0) ws.AddParameter("bi_machine_puid", (Puid)phd.MachinePuid);
                    if (phd.IpAddress != null) ws.AddParameter("vc_ip_address", phd.IpAddress);
                    ws.AddParameter("dt_since", DateTime.UtcNow.AddDays(-historyParams.Interval));
                    if (historyParams.UseHash) ws.AddParameter("si_hash_bucket", ws.Partition);

                    // finally we add the operation specific params
                    // for particular operational details we record

                    PassportHistoryExtension.AddParams(phd, ws);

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

        public static void Log(this PassportHistoryDetails phd)
        {
            HResult hr = HResult.S_OK;

            if (phd == null)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Null parameter: PassportHistoryDetails"
                    );
            }

            if (phd.Timestamp < (DateTime)SqlDateTime.MinValue)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid Timestamp:{0}",
                    phd.Timestamp.ToString()
                    );
            }

            if (phd.NewPassportPuid == phd.OldPassportPuid)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "NewPassportPuid cannot be equal to OldPassportPuid: {0}|{1}",
                    phd.NewPassportPuid, phd.OldPassportPuid
                    );
            }

            if ((phd.NewPassportPuid == 0) && (phd.OldPassportPuid == 0))
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "NewPassportPuid and OldPassportPuid cannot both be 0: {0}|{1}",
                    phd.NewPassportPuid, phd.OldPassportPuid
                    );
            }

            if (Enum.IsDefined(typeof(xonline.core.history.HistoryReason), (int)phd.Reason) == false)
            {
                //we did not find the machine puid, it is not valid
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "HistoryReason is invalid: {0}",
                    phd.Reason
                    );
            }

            if (phd.MachinePuid.HasValue == false)
            {
                //because the data contract has the machine puid as IsRequired
                //we cannot leave this null or it crashes inside soap
                //but null is a valid value
                phd.MachinePuid = 0;
            }
            else if (XOn.XboxId.IsMachinePuid((UInt64)phd.MachinePuid) == false)
            {
                if (XOn.XboxId.IsXboxcomMachinePuid((UInt64)phd.MachinePuid))
                {
                    //received an xbox.com machine puid, we then just use the zero'd out puid.
                    phd.MachinePuid = XOn.XboxId.XboxComMachineBase;
                }
                else
                {
                    throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid: {0}",
                    phd.MachinePuid
                    );
                }
            }

            try
            {
                User validateUser = new User(phd.UserPuid);

                if (string.IsNullOrEmpty(validateUser.Gamertag))
                {
                    //we did not find the machine puid, it is not valid
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "UserPuid is invalid: {0}",
                        phd.UserPuid
                        );
                }
            }
            catch (Exception e)
            {
                hr = XblException.GetHResult(e);

                if (e is ExceptionWithEventId)
                {
                    Logging.NtEvent((ExceptionWithEventId)e, "Error validating user '{0}'", (Puid)phd.UserPuid);
                }

                throw;
            }

            LogDetail(phd, _userParams, ConfigUtil.SecUserHistoryWebstoreApp);

            if (Config.GetBoolSetting(Setting.xuser_doubleWriteHistory))
            {
                LogDetail(phd, _userParamsUODB, ConfigUtil.UodbWebstoreApp);
            }

        }
        #endregion

        private static void AddParams(this PassportHistoryDetails phd, WSClient ws)
        {
            if (phd != null)
            {
                if (phd.OldPassportPuid != null) ws.AddParameter("bi_old_passport_puid", (Puid) phd.OldPassportPuid);
                if (phd.NewPassportPuid != null) ws.AddParameter("bi_new_passport_puid", (Puid) phd.NewPassportPuid);
            }
        }

        private static HistoryParams _userParams = new HistoryParams(
            "p_xuser_user_passport_history_add",
            Setting.xuacs_userPassportThreshold,
            Setting.xuacs_userPassportIntervalDays,
            XEvent.Id.ACCOUNTS_USER_PASSPORT_THRESHOLD_EXCEEDED,
            "User {0} exceeded passport change threshold of {1} unique machines in {2} days",
            (byte)CORE.HistoryReason.SwitchUserPassport, (byte)CORE.HistoryReason.PassportChangePassword
        );

        private static HistoryParams _userParamsUODB = new HistoryParams(
            "p_xuacs_user_passport_history_add",
            Setting.xuacs_userPassportThreshold,
            Setting.xuacs_userPassportIntervalDays,
            XEvent.Id.ACCOUNTS_USER_PASSPORT_THRESHOLD_EXCEEDED,
            "User {0} exceeded passport change threshold of {1} unique machines in {2} days",
            false,
            (byte)CORE.HistoryReason.SwitchUserPassport, (byte)CORE.HistoryReason.PassportChangePassword
        );

    }
}
