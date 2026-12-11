using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for manipulating console bans directly in the database.
    /// </summary>
    public class ConsoleBanEditor
    {
        /// <summary>
        /// Console ID.  This is the only non-cached information we store about the console (or set of consoles).
        /// </summary>
        public string ConsoleId
        {
            get { return id; }
        }

        private string id;

        // --
        #region Create an instance of ConsoleBanEditor

        /// <summary>
        /// Construct from a console id (does not guarentee that the console exists).
        /// </summary>
        public static ConsoleBanEditor FromConsoleId(string consoleId)
        {
            ConsoleBanEditor cbe=new ConsoleBanEditor();
            cbe.id=consoleId;
            return cbe;
        }

        //constructor is not for public consumption.
        private ConsoleBanEditor()
        {
        }

        #endregion

        #region Adjust "assets" of the console ban

        public struct ConsoleBanStatus: System.IEquatable<ConsoleBanStatus>
        {
            public string ConsoleId;
            public int ReasonCode; //reason for the ban
            public System.DateTime StartDate; //Start date of the ban.  There is no end date.
            public short HashBucket;

            public ConsoleBanStatus(string id, int reason, System.DateTime start)
            {
                ConsoleId=id;
                ReasonCode=reason;
                StartDate=start;
                HashBucket=(short)UodbWS.GetHashBucket(id);
            }

            public override bool Equals(object other)
            {
                if(!(other is ConsoleBanStatus))
                {
                    return false;
                }

                return Equals((ConsoleBanStatus)other);
            }

            public bool Equals(ConsoleBanStatus other)
            {
                return ConsoleId==other.ConsoleId &&
                    ReasonCode==other.ReasonCode &&
                    System.Math.Abs((StartDate-other.StartDate).TotalMilliseconds)<10 &&
                    HashBucket==other.HashBucket;
            }

            public override int GetHashCode()
            {
                return unchecked((ConsoleId!=null?ConsoleId.GetHashCode():0)^ReasonCode);
            }

            public override string ToString()
            {
                return "ConsoleBanStatus(ConsoleId="+ConsoleId+" ReasonCode="+string.Format("0x{0:X}", ReasonCode)+" StartDate="+StartDate+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Removes all console bans from this console.  This does not remove machine bans. </summary>
        public void RemoveAllConsoleBans()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_machine_banned_console_id where vc_console_id='"+ConsoleId+"'", ConsoleId);
        }

        /// <summary> Adds or updates a console ban for this console using the default reason forever.  This does not add a machine ban. </summary>
        public void BanConsole()
        {
            ConsoleBanStatus bs=new ConsoleBanStatus(ConsoleId, unchecked((int)0x8015190D), System.DateTime.UtcNow-new System.TimeSpan(0, 5, 0));
            BanConsole(bs);
        }

        /// <summary> Adds or updates a console ban for this console.  A console may be banned for multiple reasons.  This does not add a machine ban. </summary>
        public void BanConsole(int ReasonCode, System.DateTime start)
        {
            ConsoleBanStatus bs=new ConsoleBanStatus(ConsoleId, ReasonCode, start);
            BanConsole(bs);
        }

        /// <summary> Adds or updates a console ban for this console.  A console may be banned for multiple reasons.  This does not add a machine ban. </summary>
        public static void BanConsole(ConsoleBanStatus ban)
        {
            string query=QueryGenerator.GenerateUpdateOrInsert("t_machine_banned_console_id",
                                                  new string[]{"vc_console_id", "i_reason_code", "dt_since",     "si_hash_bucket"},
                                                  new object[]{ban.ConsoleId,    ban.ReasonCode,  ban.StartDate, ban.HashBucket},
                                                  new string[]{"vc_console_id", "i_reason_code"});
            UodbWS.ExecuteSQLNonQuery(query, ban.ConsoleId);
        }

        /// <summary> Retrieves all console bans for this console, sorted by reason code ascending.  This does not retrieve machine bans. </summary>
        public ConsoleBanStatus[] GetAllConsoleBans()
        {
            System.Collections.Generic.List<ConsoleBanStatus> bans=new System.Collections.Generic.List<ConsoleBanStatus>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                WebstoreDB.SetHashValue(ws, ConsoleId);
                ws.CommandSql="select i_reason_code, dt_since, si_hash_bucket from t_machine_banned_console_id where vc_console_id='"+ConsoleId.Replace("'","''")+"' order by i_reason_code";

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        ConsoleBanStatus bs=new ConsoleBanStatus();
                        bs.ConsoleId=ConsoleId;
                        bs.ReasonCode=(int)reader[0];
                        bs.StartDate=(System.DateTime)reader[1];
                        bs.HashBucket=(short)reader[2];

                        bans.Add(bs);
                    }
                }
            }

            return bans.ToArray();
        }

        public struct ConsoleBanHistory
        {
            public string ConsoleId;
            public System.DateTime ChangeTime;
            public int ReasonCode;
            public System.DateTime StartDate;
            public System.DateTime EndDate;
            public short HashBucket;

            public ConsoleBanHistory(string id, System.DateTime changeTime, int reason, System.DateTime start, System.DateTime end)
            {
                ConsoleId=id;
                ChangeTime=changeTime;
                ReasonCode=reason;
                StartDate=start;
                EndDate=end;
                HashBucket=(short)UodbWS.GetHashBucket(id);
            }

            public override string ToString()
            {
                return "ConsoleBanHistory(ConsoleId="+ConsoleId+" ChangeTime="+ChangeTime+" ReasonCode="+string.Format("0x{0:X}", ReasonCode)+" StartDate="+StartDate+" EndDate="+EndDate+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Retrieves all console ban history for this console.  This does not retrieve machine ban history. </summary>
        public ConsoleBanHistory[] GetAllConsoleBanHistories()
        {
            System.Collections.Generic.List<ConsoleBanHistory> bans=new System.Collections.Generic.List<ConsoleBanHistory>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                WebstoreDB.SetHashValue(ws, ConsoleId);
                ws.CommandSql="select dt_timestamp, i_reason_code, dt_start, dt_end, si_hash_bucket from t_machine_banned_console_id_history where vc_console_id='"+ConsoleId.Replace("'","''")+"'";

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        ConsoleBanHistory bs=new ConsoleBanHistory();
                        bs.ConsoleId=ConsoleId;
                        bs.ChangeTime=(System.DateTime)reader[0];
                        bs.ReasonCode=(int)reader[1];
                        bs.StartDate=(System.DateTime)reader[2];
                        bs.EndDate=(System.DateTime)reader[3];
                        bs.HashBucket=(short)reader[4];

                        bans.Add(bs);
                    }
                }
            }

            return bans.ToArray();
        }

        #endregion
    };
}
