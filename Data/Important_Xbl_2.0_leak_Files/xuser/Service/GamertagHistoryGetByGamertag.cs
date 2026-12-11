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
        /// GamertagHistoryGetByGamertag, for the specified user by a specified gamertag, 
        /// get the history </summary>
        /// <param name="gamertag">gamertag name</param>
        /// <param name="since">history since a given date and time</param>
        /// <returns>returns zero or records matching the specified criteria</returns>
        public GamertagHistory GamertagHistoryGetByGamertag(
            string gamertag, 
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

            if (String.IsNullOrEmpty(gamertag))
            {
                throw new XRLExceptionWithoutEvent(
                   HResult.XONLINE_E_INVALID_REQUEST,
                   "Gamertag cannot be null or empty"
                   );
            }

            if (gamertag.Length > 16)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Gamertag too long, max length is 16 bytes long: {0}",
                    gamertag
                    );
            }

            try 
            {
                //We should pull from SecUserHistory database, but if we are 
                //still in double write mode then we have not migrated
                //completely out of UODB so get from there if the
                //doublewrite setting is still set to true
                string databaseName = ConfigUtil.SecUserHistoryWebstoreApp;
                string storedProcedureName = "p_xuser_user_gamertag_history_get";

                if (Config.GetBoolSetting(Setting.xuser_doubleWriteHistory))
                {
                    databaseName = ConfigUtil.UodbWebstoreApp;
                    storedProcedureName = "p_xuacs_user_gamertag_history_get";
                }

                //GetByGamertag
      
                storedProcedureName = "p_xuser_gamertag_history_get";

                if (Config.GetBoolSetting(Setting.xuser_doubleWriteHistory))
                {
                   storedProcedureName = "p_xuacs_gamertag_history_get";
                }
                return GetByGamertag(databaseName, storedProcedureName, gamertag, since, details);


            }
            catch (Exception e) {
                hr = XblException.GetHResult(e);
                throw;
            }

            finally
            {
                Logging.Log(string.Format(
                    "GamertagHistoryGet|{0}|{1}|{2}",
                    hr,
                    gamertag != null ? gamertag                            : string.Empty,
                    since.HasValue       ? since.ToString()                : string.Empty
                ));
            }
        }

        private static GamertagHistory GetByGamertag(string databaseName, string storedProcedureName, string gamertag, DateTime? since, bool details)
        {
            SortedList<DateTime, GamertagHistoryDetails> gamertagHistoryList = new SortedList<DateTime, GamertagHistoryDetails>();

            using (WstConnection connection = new WstConnection(databaseName))
            {
                connection.Open();

                for (int i = 0; i < connection.SqlPartitions.Count; i++)
                {
                    using (WSClient ws = new WSClient(databaseName, CmdType.WRITETHENREAD_COMMANDTYPE))
                    {
                        ws.StoredProc = storedProcedureName; 
                        ws.PhysicalPartition = i;

                        ws.AddParameter("@vc_gamertag", gamertag);
                        if (since != null) ws.AddParameter("@dt_since", (DateTime)since);
                        ws.AddParameter(ParamType.RETVAL, "@hr", 0);

                        using (WstDataReader reader = ws.Execute())
                        {
                            HResult hr = (uint)ws.GetIntParameter("@hr");
                            if (hr.IsFailure()) throw new XblException(hr, "Error getting history for gamertag '{0}'", gamertag);

                            // the data is strewn across multiple partitions, we need
                            // to sort the history details based on  their  timestamp

                            while (reader.Read())
                            {
                                GamertagHistoryDetails gamertagHistoryDetail = new GamertagHistoryDetails();
                                gamertagHistoryDetail.ReadDetail(reader);
                                gamertagHistoryList.Add(gamertagHistoryDetail.Timestamp, gamertagHistoryDetail);
                            }
                        }
                    }
                }
            }

            // now take all the details from all the partitions and create
            // a proper gamertag history object with all of those  details

            GamertagHistoryDetails[] gamertagHistoryDetails = new GamertagHistoryDetails[gamertagHistoryList.Count];
            gamertagHistoryList.Values.CopyTo(gamertagHistoryDetails, 0);
            GamertagHistory gth = new GamertagHistory(gamertagHistoryDetails);
            if (details)
            {
                gth.Details = gamertagHistoryDetails;
            }
            return gth;
        }

    }
}
