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
        public class UserMachineHistoryDetails
        {
            public UserMachineHistoryDetails()
            {
            }

            public UserMachineHistoryDetails(
                ulong userPuid,
                ulong machinePuid,
                int daysSeen,
                string ipAddress,
                DateTime firstSignin,
                DateTime lastSignin,
                DateTime lastSignout,
                string friendlyName,
                int trustLevel)
            {
                UserPuid = userPuid;
                MachinePuid = machinePuid;
                DaysSeen = daysSeen;
                IpAddress = ipAddress;
                FirstSignin = firstSignin;
                LastSignin = lastSignin;
                LastSignout = lastSignout;
                FriendlyName = friendlyName;
                TrustLevel = trustLevel;               
            }

            public ulong UserPuid       { get; set; }
            public ulong? MachinePuid   { get; set; }
            public int DaysSeen         { get; set; }
            public string IpAddress     { get; set; }
            public DateTime FirstSignin { get; set; }
            public DateTime LastSignin  { get; set; }
            public DateTime LastSignout { get; set; }
            public string FriendlyName  { get; set; }
            public int TrustLevel       { get; set; }          

            // not real days seen. most days seen before a date.
            // it could be less,  but it is definitely no  more.
            public int DaysSeenBefore(DateTime before)
            {
                TimeSpan timespan = before - (DateTime)FirstSignin;
                if (timespan.TotalDays < 0) return 0;
                if (timespan.TotalDays < DaysSeen) return (int)timespan.TotalDays;
                return DaysSeen;
            }
        }

        /// <summary>
        /// Get the user history based on the machine puid
        /// </summary>
        /// <param name="machinePuid"></param>
        /// <param name="since"></param>
        /// <returns></returns>
        [WebMethod]
        public UserMachineHistoryDetails[] LookupUserHistoryByMachinePuid(ulong machinePuid, DateTime? since)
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

                return GetByMachinePuid((Puid)machinePuid, since);
            }

            catch (Exception e)
            {
                hr = XblException.GetHResult(e);

                if (e is ExceptionWithEventId)
                {
                    Xom.Log(
                        XomAreaName.log, "Error in LookupUserHistoryByMachinePuid : {0}|{1}",
                        hr, (Puid)machinePuid
                    );
                }

                throw;
            }

            finally
            {

                Xom.Log(XomAreaName.log, "LookupUserHistoryByMachinePuid|{0}|{1}",
                   hr, (Puid)machinePuid
                );
            }
        }

        private UserMachineHistoryDetails[] GetByMachinePuid(Puid machinePuid, DateTime? since)
        {
            List<UserMachineHistoryDetails> machineHistoryList = new List<UserMachineHistoryDetails>();

            using (WstConnection connection = new WstConnection(ConfigUtil.UodbWebstoreApp))
            {
                connection.Open();

                //For now we can only request this data from UODB
                string databaseName = ConfigUtil.UodbWebstoreApp;
                string storedProcedureName = "p_xmachine_machine_get";

                for (int i = 0; i < connection.SqlPartitions.Count; i++)
                {
                    using (WSClient ws = new WSClient(databaseName, CmdType.WRITETHENREAD_COMMANDTYPE))
                    {
                        ws.ClearParameters();

                        ws.StoredProc = storedProcedureName;
                        ws.PhysicalPartition = i;

                        ws.AddParameter("@bi_machine_puid", machinePuid);
                        if (since != null) ws.AddParameter("@dt_since", (DateTime)since);

                        using (WstDataReader reader = ws.Execute())
                        {
                            while (reader.Read())
                            {
                                UserMachineHistoryDetails umhd = new UserMachineHistoryDetails();
                                umhd.UserPuid = WSClient.GetPuid(reader, "bi_user_puid");
                                umhd.MachinePuid = WSClient.GetPuid(reader, "bi_machine_puid");
                                umhd.DaysSeen = WSClient.GetInt32(reader, "i_days_seen");
                                umhd.IpAddress = WSClient.IsDBNull(reader, "vc_ip_address") ? null : WSClient.GetString(reader, "vc_ip_address");
                                umhd.FirstSignin = WSClient.GetDateTime(reader, "dt_first_signin");
                                umhd.LastSignin = WSClient.GetDateTime(reader, "dt_last_signin");
                                umhd.LastSignout = WSClient.GetDateTime(reader, "dt_last_signout");
                                umhd.FriendlyName = WSClient.IsDBNull(reader, "vc_friendly_name") ? null : WSClient.GetString(reader, "vc_friendly_name");
                                umhd.TrustLevel = WSClient.GetInt32(reader, "i_trust_level");
                                machineHistoryList.Add(umhd);
                            }
                        }

                    }
                }
            }
            return machineHistoryList.ToArray();
        }
    }
}
