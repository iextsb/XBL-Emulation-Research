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
    public static class GamertagHistoryExtension
    {
        #region ReadData
        public static void ReadDetail(this GamertagHistoryDetails gthd, WstDataReader reader)
        {
            if (gthd != null)
            {
                gthd.UserPuid = WSClient.GetPuid(reader, "bi_user_puid");
                gthd.MachinePuid = WSClient.IsDBNull(reader, "bi_machine_puid") ? (Puid?)null : WSClient.GetPuid(reader, "bi_machine_puid");
                gthd.IpAddress = WSClient.IsDBNull(reader, "vc_ip_address") ? null : WSClient.GetString(reader, "vc_ip_address");
                gthd.Timestamp = WSClient.GetDateTime(reader, "dt_timestamp");
                gthd.HResult = WSClient.GetHResult(reader, "i_hr");
                gthd.Reason = WSClient.GetByte(reader, "ti_reason");

                gthd.OldGamertag = WSClient.IsDBNull(reader, "vc_old_gamertag") ? null : WSClient.GetString(reader, "vc_old_gamertag");
                gthd.NewGamertag = WSClient.IsDBNull(reader, "vc_new_gamertag") ? null : WSClient.GetString(reader, "vc_new_gamertag");

                gthd.InitDetails();
            }
        }

        public static GamertagHistory Read(this GamertagHistory gth, WstDataReader reader, bool details)
        {
            if (gth != null)
            {
                if (!reader.Read())
                {
                    throw new XRLException(
                            HResult.XONLINE_E_DATABASE_RESULT_ERROR,
                            XEvent.Id.ACCOUNTS_HISTORY_GET_ERROR,
                            "Error reading history summary information"
                        );
                }

                gth.Unique = WSClient.IsDBNull(reader, "i_unique") ? 0 : WSClient.GetInt32(reader, "i_unique");
                gth.Total = WSClient.IsDBNull(reader, "i_total") ? 0 : WSClient.GetInt32(reader, "i_total");
                gth.First = WSClient.IsDBNull(reader, "dt_first") ? (DateTime?)null : WSClient.GetDateTime(reader, "dt_first");
                gth.Last = WSClient.IsDBNull(reader, "dt_last") ? (DateTime?)null : WSClient.GetDateTime(reader, "dt_last");

                if (details && reader.NextResult())
                {
                    int i = 0;
                    gth.Details = new GamertagHistoryDetails[gth.Total];

                    while (reader.Read())
                    {
                        gth.Details[i] = new GamertagHistoryDetails();

                        gth.Details[i++].ReadDetail(reader);
                    }
                }
            }
           return gth;
        }

        #endregion

        #region LogData
        public static void LogDetail(this GamertagHistoryDetails gthd, HistoryParams historyParams, string databaseName)
        {
            if (gthd != null)
            {
                Puid hashVal = (Puid)gthd.UserPuid;

                using (WSClient ws = new WSClient(databaseName, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    // parameterized stored procedures  and  hashes
                    // allow writes to different  tables/partitions

                    ws.StoredProc = historyParams.StoredProc;
                    ws.SetHashVal(hashVal);

                    // add all of the standard fields to the record

                    ws.AddParameter("bi_user_puid", gthd.UserPuid);
                    ws.AddParameter("dt_timestamp", gthd.Timestamp);
                    ws.AddParameter("i_hr", gthd.HResult);
                    ws.AddParameter("ti_reason", (byte)gthd.Reason);

                    // some common fields can be null.  check  that

                    if (gthd.MachinePuid != 0) ws.AddParameter("bi_machine_puid", (Puid)gthd.MachinePuid);
                    if (gthd.IpAddress != null) ws.AddParameter("vc_ip_address", gthd.IpAddress);
                    ws.AddParameter("dt_since", DateTime.UtcNow.AddDays(-historyParams.Interval));
                    if (historyParams.UseHash) ws.AddParameter("si_hash_bucket", ws.Partition);

                    // finally we add the operation specific params
                    // for particular operational details we record

                    GamertagHistoryExtension.AddParams(gthd, ws);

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

        public static void Log(this GamertagHistoryDetails gthd)
        {
            HResult hr = HResult.S_OK;

            if (gthd.Timestamp < (DateTime)SqlDateTime.MinValue)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid Timestamp:{0}",
                    gthd.Timestamp.ToString()
                    );
            }

            if ((gthd.NewGamertag == null) && (gthd.OldGamertag == null))
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "NewGamertag and OldGamertag cannot be null"
                    );
            }

            if (gthd.OldGamertag == gthd.NewGamertag)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "NewGamertag and OldGamertag cannot be equal {0}|{1}",
                    gthd.OldGamertag,
                    gthd.NewGamertag
                    );
            }

            if (((gthd.NewGamertag != null) && (gthd.NewGamertag.Length > 16)) || ((gthd.OldGamertag != null) && (gthd.OldGamertag.Length > 16)))
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Gamertag too long, max length is 16 bytes long: {0}|{1}",
                    gthd.NewGamertag, gthd.OldGamertag
                    );
            }

            if (Enum.IsDefined(typeof(xonline.core.history.HistoryReason), (int)gthd.Reason) == false)
            {
                //we did not find the machine puid, it is not valid
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "HistoryReason is invalid: {0}",
                    gthd.Reason
                    );
            }

            if (gthd.MachinePuid.HasValue == false)
            {
                //because the data contract has the machine puid as IsRequired
                //we cannot leave this null or it crashes inside soap
                //but null is a valid value
                gthd.MachinePuid = 0;
            }
            else if (XOn.XboxId.IsMachinePuid((UInt64)gthd.MachinePuid) == false)
            {
                if (XOn.XboxId.IsXboxcomMachinePuid((UInt64)gthd.MachinePuid))
                {
                    //received an xbox.com machine puid, we then just use the zero'd out puid.
                    gthd.MachinePuid = XOn.XboxId.XboxComMachineBase;
                }
                else
                {
                    throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid: {0}",
                    gthd.MachinePuid
                    );
                }
            }

            try
            {
                User validateUser = new User(gthd.UserPuid);

                if (string.IsNullOrEmpty(validateUser.Gamertag))
                {
                    //we did not find the machine puid, it is not valid
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "UserPuid is invalid: {0}",
                        gthd.UserPuid
                        );
                }
            }
            catch (Exception e)
            {
                hr = XblException.GetHResult(e);

                if (e is ExceptionWithEventId)
                {
                    Logging.NtEvent((ExceptionWithEventId)e, "Error validating user '{0}'", (Puid)gthd.UserPuid);
                }

                throw;
            }

            
            LogDetail(gthd, _userParams, ConfigUtil.SecUserHistoryWebstoreApp);

            if (Config.GetBoolSetting(Setting.xuser_doubleWriteHistory))
            {
                LogDetail(gthd, _userParamsUODB, ConfigUtil.UodbWebstoreApp);
            }

        }
        #endregion

        private static void AddParams(this GamertagHistoryDetails gthd, WSClient ws)
        {
            if (gthd != null)
            {
                if (gthd.OldGamertag != null) ws.AddParameter("vc_old_gamertag", gthd.OldGamertag);
                if (gthd.NewGamertag != null) ws.AddParameter("vc_new_gamertag", gthd.NewGamertag);
            }
        }

        private static HistoryParams _userParams = new HistoryParams(
            "p_xuser_user_gamertag_history_add",
            Setting.xuacs_userGamertagThreshold,
            Setting.xuacs_userGamertagIntervalDays,
            XEvent.Id.ACCOUNTS_USER_GAMERTAG_THRESHOLD_EXCEEDED,
            "User {0} exceeded gamertag change threshold of {1} unique machines in {2} days",
            (byte)CORE.HistoryReason.PurchaseGamertag
        );

        private static HistoryParams _userParamsUODB = new HistoryParams(
            "p_xuacs_user_gamertag_history_add",
            Setting.xuacs_userGamertagThreshold,
            Setting.xuacs_userGamertagIntervalDays,
            XEvent.Id.ACCOUNTS_USER_GAMERTAG_THRESHOLD_EXCEEDED,
            "User {0} exceeded gamertag change threshold of {1} unique machines in {2} days",
            false,
            (byte)CORE.HistoryReason.PurchaseGamertag
        );
    }
}
