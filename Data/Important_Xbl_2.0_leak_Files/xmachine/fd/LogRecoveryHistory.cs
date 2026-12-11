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
    public class RecoveryHistoryDetails : HistoryDetails
    {
        public ulong PassportPuid;

        public RecoveryHistoryDetails()
        {
        }

        public RecoveryHistoryDetails(
            Puid userPuidIn, Puid machinePuidIn, string ipAddressIn, HResult hrIn, byte reasonIn, Puid passportPuid
        )
            : base(userPuidIn, machinePuidIn, ipAddressIn, hrIn, reasonIn)
        {
            PassportPuid = passportPuid;

            InitDetails();
        }

        public void InitDetails()
        {
            Details = string.Format("PassportPuid = {0}", PassportPuid);
        }
    }

    public partial class XMachine
    {
        [WebMethod]
        public void LogRecoveryHistory(RecoveryHistoryDetails rhd)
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

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                LogRecoveryHistoryInternal(rhd);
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
                Xom.Log(XomAreaName.log, "LogRecoveryHistory|{0}|{1}|{2}|{3}|{4}",
                         hr, rhd.UserPuid, rhd.MachinePuid.ToString(), rhd.IpAddress, HttpContext.Current.Request.UserHostAddress);
            }

        }

        private void LogRecoveryHistoryInternal(RecoveryHistoryDetails rhd)
        {
            HResult hr = HResult.S_OK;

            if (rhd.PassportPuid == 0)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "PassportPuid is invalid: {0}",
                    rhd.PassportPuid
                    );
            }


            if ((rhd.MachinePuid == 0) || (XOn.XboxId.IsMachinePuid((UInt64)rhd.MachinePuid)) == false)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid: {0}",
                    rhd.MachinePuid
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

            //Verify the machinepuid
            MachinePuidInfo[] mPuids = LookupConsoleIdsByMachinePuidsInternal(new Puid[] { rhd.MachinePuid });

            if ((mPuids == null) || (mPuids.Length < 1))
            {
                //we did not find the machine puid, it is not valid
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid on lookup: {0}",
                    rhd.MachinePuid
                    );
            }

            LogDetail(rhd, _machineRecoveryParams, ConfigUtil.SecMachineHistoryWebstoreApp);

            if (Config.GetBoolSetting(Setting.xmachine_doubleWriteHistory))
            {
                LogDetail(rhd, _machineRecoveryParamsUODB, ConfigUtil.UodbWebstoreApp);
            }

        }

        private void LogDetail(RecoveryHistoryDetails rhd, HistoryParams historyParams, string databaseName)
        {

            Puid hashVal = (Puid)rhd.MachinePuid;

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

                ws.AddParameter("bi_user_passport_puid", (Puid)rhd.PassportPuid);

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

        private static readonly HistoryParams _machineRecoveryParams = new HistoryParams(
             "p_xmachine_machine_recovery_history_add",
             Setting.xuacs_machineRecoveryThreshold,
             Setting.xuacs_machineRecoveryIntervalDays,
             XEvent.Id.ACCOUNTS_MACHINE_RECOVERY_THRESHOLD_EXCEEDED,
             "Machine {0} exceeded recovery threshold of {1} unique users in {2} days",
             (byte)CORE.HistoryReason.RecoverAccount
         );

        private static readonly HistoryParams _machineRecoveryParamsUODB = new HistoryParams(
             "p_xuacs_machine_recovery_history_add",
             Setting.xuacs_machineRecoveryThreshold,
             Setting.xuacs_machineRecoveryIntervalDays,
             XEvent.Id.ACCOUNTS_MACHINE_RECOVERY_THRESHOLD_EXCEEDED,
             "Machine {0} exceeded recovery threshold of {1} unique users in {2} days",
             (byte)CORE.HistoryReason.RecoverAccount
         );
    }
}
