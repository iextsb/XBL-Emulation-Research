using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Web.Services;
using System.Xml;
using System.Xml.Serialization;
using System.Runtime.Serialization;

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
       public class GamertagHistoryDetails : HistoryDetails
       {
           public string OldGamertag;
           public string NewGamertag;

           public GamertagHistoryDetails()
           {
           }

           public GamertagHistoryDetails(
               Puid userPuid, Puid machinePuid, string ipAddress, HResult hr, byte reason,
               string oldGamertagIn, string newGamertagIn
           )
               : base(userPuid, machinePuid, ipAddress, hr, reason)
           {
               OldGamertag = oldGamertagIn;
               NewGamertag = newGamertagIn;

               InitDetails();
           }

           public void InitDetails()
           {
                 Details = string.Format("OldGamertag = {0}, NewGamertag = {1}",
                 OldGamertag == null ? "<none>" : "'" + OldGamertag + "'",
                 NewGamertag == null ? "<none>" : "'" + NewGamertag + "'");
           }
        }

        [WebMethod]
        public void LogGamertagHistory(GamertagHistoryDetails gthd)
        {
            HResult hr = HResult.S_OK;

            if (gthd == null)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Null parameter: GamertagHistoryDetails"
                    );
            }

            if (gthd.Timestamp < (DateTime)SqlDateTime.MinValue)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid Timestamp:{0}",
                    gthd.Timestamp.ToString()
                    );
            }

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                LogGamertagHistoryInternal(gthd);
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
                XomAreaName.log, "LogGamertagHistory|{0}|{1}|{2}|{3}|{4}",
                hr, gthd.UserPuid , gthd.MachinePuid.ToString(), gthd.IpAddress, HttpContext.Current.Request.UserHostAddress);
            }

        }

        private void LogGamertagHistoryInternal(GamertagHistoryDetails gthd)
        {
            HResult hr = HResult.S_OK;

            if ((gthd.NewGamertag == null) && (gthd.OldGamertag == null))
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "NewGamertag and OldGamertag cannot both be null"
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
 
            if ((gthd.MachinePuid == 0) || (XOn.XboxId.IsMachinePuid((UInt64)gthd.MachinePuid)) == false)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid: {0}",
                    gthd.MachinePuid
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

            //Verify the machinepuid
            MachinePuidInfo[] mPuids = LookupConsoleIdsByMachinePuidsInternal(new Puid[] {gthd.MachinePuid});

            if ((mPuids == null) || (mPuids.Length < 1))
            {
                //we did not find the machine puid, it is not valid
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "MachinePuid is invalid on lookup: {0}",
                    gthd.MachinePuid
                    );
            }

            LogDetail(gthd, _machineGamertagParams, ConfigUtil.SecMachineHistoryWebstoreApp);

            if (Config.GetBoolSetting(Setting.xmachine_doubleWriteHistory))
            {
                LogDetail(gthd, _machineGamertagParamsUODB, ConfigUtil.UodbWebstoreApp);
            }
        }

        private void LogDetail(GamertagHistoryDetails gthd, HistoryParams historyParams, string databaseName)
        {
            Puid hashVal = (Puid)gthd.MachinePuid;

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
                if (gthd.OldGamertag != null) ws.AddParameter("vc_old_gamertag", gthd.OldGamertag);
                if (gthd.NewGamertag != null) ws.AddParameter("vc_new_gamertag", gthd.NewGamertag);

                // add return value to receive the return value

                HResult hr = HResult.S_OK;
                ws.AddParameter(ParamType.RETVAL, "@hr", hr);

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
    
        private static readonly HistoryParams _machineGamertagParams = new HistoryParams(
            "p_xmachine_machine_gamertag_history_add",
            Setting.xuacs_machineGamertagThreshold,
            Setting.xuacs_machineGamertagIntervalDays,
            XEvent.Id.ACCOUNTS_MACHINE_GAMERTAG_THRESHOLD_EXCEEDED,
            "Machine {0} exceeded gamertag change threshold of {1} unique users in {2} days",
            (byte)CORE.HistoryReason.PurchaseGamertag
        );

        private static readonly HistoryParams _machineGamertagParamsUODB = new HistoryParams(
            "p_xuacs_machine_gamertag_history_add",
            Setting.xuacs_machineGamertagThreshold,
            Setting.xuacs_machineGamertagIntervalDays,
            XEvent.Id.ACCOUNTS_MACHINE_GAMERTAG_THRESHOLD_EXCEEDED,
            "Machine {0} exceeded gamertag change threshold of {1} unique users in {2} days",
            false,
            (byte)CORE.HistoryReason.PurchaseGamertag
        );

    }
}
