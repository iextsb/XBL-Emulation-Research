using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Web.Services;
using System.Xml.Serialization;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;
using System.Data.SqlClient;
using System.Data.SqlTypes;
using System.Web;
using CORE = xonline.core.history;

using Microsoft.Webstore.WstClient;

namespace xonline.server.xmachine.fd
{
    public partial class XMachine
    {
        public class PassportHistoryDetails : HistoryDetails
        {
            public ulong ?OldPassportPuid;
            public ulong ?NewPassportPuid;

            public PassportHistoryDetails()
            {
            }

            public PassportHistoryDetails(
                Puid userPuidIn, Puid machinePuidIn, string ipAddressIn, HResult hrIn, byte reasonIn, Puid? oldPassportPuid, Puid? newPassportPuid
            )
                : base(userPuidIn, machinePuidIn, ipAddressIn, hrIn, reasonIn)
            {
                OldPassportPuid = oldPassportPuid;
                NewPassportPuid = newPassportPuid;

                InitDetails();
            }

            public void InitDetails()
            {
                Details = string.Format(
                     "OldPassportPuid = {0}, NewPassportPuid = {1}",
                     OldPassportPuid == null ? "<none>" : "'" + OldPassportPuid + "'",
                     NewPassportPuid == null ? "<none>" : "'" + NewPassportPuid + "'");
            }
        }

        [WebMethod]
        public void LogPassportHistory(PassportHistoryDetails phd)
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

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                LogPassportHistoryInternal(phd);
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
                Xom.Log(XomAreaName.log, "LogPassportHistory|{0}|{1}|{2}|{3}|{4}",
                         hr, phd.UserPuid, phd.MachinePuid.ToString(), phd.IpAddress, HttpContext.Current.Request.UserHostAddress);

            }

        }

        private void LogPassportHistoryInternal(PassportHistoryDetails phd)
        {
            HResult hr = HResult.S_OK;

            if ((phd.MachinePuid == 0) || (XOn.XboxId.IsMachinePuid((UInt64)phd.MachinePuid)) == false)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid: {0}",
                    phd.MachinePuid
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

            if ((phd.NewPassportPuid == null) && (phd.OldPassportPuid == null))
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "NewPassportPuid and OldPassportPuid cannot both be null: {0}|{1}",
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

            //Verify the machinepuid
            MachinePuidInfo[] mPuids = LookupConsoleIdsByMachinePuidsInternal(new Puid[] { phd.MachinePuid });

            if ((mPuids == null) || (mPuids.Length < 1))
            {
                //we did not find the machine puid, it is not valid
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid on lookup: {0}",
                    phd.MachinePuid
                    );
            }

            LogDetail(phd, _machinePassportParams, ConfigUtil.SecMachineHistoryWebstoreApp);

            if (Config.GetBoolSetting(Setting.xmachine_doubleWriteHistory))
            {
                LogDetail(phd, _machinePassportParamsUODB, ConfigUtil.UodbWebstoreApp);
            }

        }

        private void LogDetail(PassportHistoryDetails phd, HistoryParams historyParams, string databaseName)
        {

            Puid hashVal = (Puid)phd.MachinePuid;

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

                if (phd.OldPassportPuid != null) ws.AddParameter("bi_old_passport_puid", (Puid)phd.OldPassportPuid);
                if (phd.NewPassportPuid != null) ws.AddParameter("bi_new_passport_puid", (Puid)phd.NewPassportPuid);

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
                        SqlException    sqlExcept = (SqlException)e.InnerException;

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

        private static readonly HistoryParams _machinePassportParams = new HistoryParams(
            "p_xmachine_machine_passport_history_add",
            Setting.xuacs_machinePassportThreshold,
            Setting.xuacs_machinePassportIntervalDays,
            XEvent.Id.ACCOUNTS_MACHINE_PASSPORT_THRESHOLD_EXCEEDED,
            "Machine {0} exceeded passport change threshold of {1} unique users in {2} days",
            (byte)CORE.HistoryReason.SwitchUserPassport, (byte)CORE.HistoryReason.PassportChangePassword
        );

        private static readonly HistoryParams _machinePassportParamsUODB = new HistoryParams(
            "p_xuacs_machine_passport_history_add",
            Setting.xuacs_machinePassportThreshold,
            Setting.xuacs_machinePassportIntervalDays,
            XEvent.Id.ACCOUNTS_MACHINE_PASSPORT_THRESHOLD_EXCEEDED,
            "Machine {0} exceeded passport change threshold of {1} unique users in {2} days",
            false,
            (byte)CORE.HistoryReason.SwitchUserPassport, (byte)CORE.HistoryReason.PassportChangePassword
        );
    }
}
