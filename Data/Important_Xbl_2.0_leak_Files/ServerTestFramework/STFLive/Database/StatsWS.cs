using System;
using System.Collections;
using System.Data;
using System.Threading;

using Microsoft.Webstore.WstClient;
using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.service;
using xonline.common.protocol;
using Microsoft.Xbox.Privacy.Client;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Summary description for StatsWS.
    /// </summary>
    public class StatsWS
    {
        // partitioned by user puid
        static public object GetUserStats(long puid, int title, int lbid)
        {
            object Statsvalue = null;
            string query = "SELECT [vb_data] FROM [t_stats_leaderboard_data] where [i_title_id]= " + title + " and  [i_lb_id]=" + lbid + " and [bi_puid]=" + puid;

            Statsvalue = UodbWS.ExecuteSQLScalar(query, puid);
            return Statsvalue;
        }


        static public int GetGUIDOccurrences(Guid guid, ulong puid)
        {
            int retval = 0;
            string query = "SELECT i_occurrences FROM [t_sync_guids] where bi_user_id =" + puid + " and bin_guid=0x" + ByteConvert.ToString(guid.ToByteArray());

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = query;

                    object val = ws.ExecuteScalar();
                    if (val != null)
                    {
                        retval = (int)val;
                        System.Console.WriteLine(ws.Command.Database.Name);
                    }
                }

                return retval;
            }
        }

        static public ulong GetTeamid(string teamName, uint titleid)
        {
            ulong teamid = 0;

            string query = "SELECT [bi_team_puid] FROM [t_xprof_team_names]";
            query += " where i_title_id=" + titleid.ToString() + " and vc_full_name='" + teamName + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = query;
                    object retval = ws.ExecuteScalar();
                    if (retval != null)
                        teamid = (ulong)((long)ws.ExecuteScalar());
                    if (teamid != 0)
                        break;
                }

                return teamid;
            }
        }
    }
}