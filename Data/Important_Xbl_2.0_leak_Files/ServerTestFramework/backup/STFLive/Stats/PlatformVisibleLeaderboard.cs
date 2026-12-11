using System;
using System.IO;
using System.Net;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Runtime.Serialization;

using ServerTestFramework;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Stats.Util;
using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.Stats
{
    public class t_PlatformVisibleLeaderboard
    {
        public t_PlatformVisibleLeaderboard()
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand Cmd = npdb.CreateCommand();
                Cmd.CommandText = "SELECT * FROM sys.tables WHERE name = 't_stats_platform_visible_leaderboards'";
                Cmd.CommandType = CommandType.Text;

                // Execute the command
                if (null == npdb.ExecuteScalar(Cmd))
                    throw new Exception("t_stats_platform_visible_leaderboards table not found in NPDB");
            }
            finally
            {
                npdb.Close();
            }
        }

        //Returns row count that match the given Title ID
        public int RowCount(int i_title_id)
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand Cmd = npdb.CreateCommand();
                Cmd.CommandText = "SELECT COUNT(*) FROM t_stats_platform_visible_leaderboards WHERE i_title_id =" + i_title_id;
                Cmd.CommandType = CommandType.Text;

                // Execute the command
                return (int)npdb.ExecuteScalar(Cmd);
            }
            finally
            {
                npdb.Close();
            }
        }

        //Returns row count that match all fields values given
        public int RowCount(int i_title_id, int i_lb_id, string vc_locale, int si_rating_attr_id, byte ti_flags, byte ti_type, byte ti_format, string vc_name, string vc_rating)
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            short si_rating_short = (short)si_rating_attr_id;

            try
            {
                SqlCommand Cmd = npdb.CreateCommand();
                Cmd.CommandText = String.Format("SELECT COUNT(*) FROM t_stats_platform_visible_leaderboards WHERE i_title_id = {0} AND i_lb_id = {1} AND vc_locale = '{2}' AND ti_flags = {3} AND ti_type = {4} AND ti_format = {5} AND vc_name = '{6}' AND vc_rating = '{7}' AND si_rating_attr_id = {8}", i_title_id, i_lb_id, vc_locale, ti_flags, ti_type, ti_format, vc_name, vc_rating, si_rating_short);
                Cmd.CommandType = CommandType.Text;

                // Execute the command
                return (int)npdb.ExecuteScalar(Cmd);
            }
            finally
            {
                npdb.Close();
            }
        }

        //Insert data to table using sproc - p_stats_platform_visible_leaderboard_add and NOT reloads in-memory DB using Xmgmt
        public void insert(int i_title_id, int i_lb_id, string vc_locale, short si_rating_attr_id, byte ti_flags, byte ti_type, byte ti_format, string vc_name, string vc_rating)
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand CreateLBCmd = npdb.CreateCommand();
                CreateLBCmd.CommandText = "p_stats_platform_visible_leaderboard_add";
                CreateLBCmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                CreateLBCmd.Parameters.Add(ret);

                CreateLBCmd.Parameters.Add("@i_title_id", SqlDbType.Int).Value = i_title_id;
                CreateLBCmd.Parameters.Add("@i_lb_id", SqlDbType.Int).Value = i_lb_id;
                CreateLBCmd.Parameters.Add("@vc_locale", SqlDbType.VarChar).Value = vc_locale;
                CreateLBCmd.Parameters.Add("@si_rating_attr_id", SqlDbType.SmallInt).Value = si_rating_attr_id;
                CreateLBCmd.Parameters.Add("@ti_flags", SqlDbType.TinyInt).Value = ti_flags;
                CreateLBCmd.Parameters.Add("@ti_type", SqlDbType.TinyInt).Value = ti_type;
                CreateLBCmd.Parameters.Add("@ti_format", SqlDbType.TinyInt).Value = ti_format;
                CreateLBCmd.Parameters.Add("@vc_name", SqlDbType.NVarChar).Value = vc_name;
                CreateLBCmd.Parameters.Add("@vc_rating", SqlDbType.NVarChar).Value = vc_rating;

                // Execute the command
                npdb.ExecuteScalar(CreateLBCmd);

                if ((int)ret.Value != 0)
                {
                    Global.RO.Error("p_stats_platform_visible_leaderboard_add returned " + ret.Value);
                    throw new Exception("ERROR: p_stats_platform_visible_leaderboard_add returned " + ret.Value);
                }
            }
            finally
            {
                npdb.Close();
            }
        }

        //Insert data to table using sproc - p_stats_platform_visible_leaderboard_add and reloads in-memory DB using Xmgmt
        public void insert_reload(int i_title_id, int i_lb_id, string vc_locale, short si_rating_attr_id, byte ti_flags, byte ti_type, byte ti_format, string vc_name, string vc_rating)
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand CreateLBCmd = npdb.CreateCommand();
                CreateLBCmd.CommandText = "p_stats_platform_visible_leaderboard_add";
                CreateLBCmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                CreateLBCmd.Parameters.Add(ret);

                CreateLBCmd.Parameters.Add("@i_title_id", SqlDbType.Int).Value = i_title_id;
                CreateLBCmd.Parameters.Add("@i_lb_id", SqlDbType.Int).Value = i_lb_id;
                CreateLBCmd.Parameters.Add("@vc_locale", SqlDbType.VarChar).Value = vc_locale;
                CreateLBCmd.Parameters.Add("@si_rating_attr_id", SqlDbType.SmallInt).Value = si_rating_attr_id;
                CreateLBCmd.Parameters.Add("@ti_flags", SqlDbType.TinyInt).Value = ti_flags;
                CreateLBCmd.Parameters.Add("@ti_type", SqlDbType.TinyInt).Value = ti_type;
                CreateLBCmd.Parameters.Add("@ti_format", SqlDbType.TinyInt).Value = ti_format;
                CreateLBCmd.Parameters.Add("@vc_name", SqlDbType.VarChar).Value = vc_name;
                CreateLBCmd.Parameters.Add("@vc_rating", SqlDbType.VarChar).Value = vc_rating;

                // Execute the command
                npdb.ExecuteScalar(CreateLBCmd);

                //Reload the platformVisibleLeaderboard table using Xtstats so that the in-memory table is in-sync
                Global.XEnv.ExecuteXmgmtCommand(xonline.common.config.Interface.xstatsfd_int, "e :xstatsfd reloadplatformvisibleleaderboards");

                if ((int)ret.Value != 0)
                {
                    Global.RO.Error("p_stats_platform_visible_leaderboard_add returned " + ret.Value);
                    throw new Exception("ERROR: p_stats_platform_visible_leaderboard_add returned " + ret.Value);
                }
            }
            finally
            {
                npdb.Close();
            }
        }

        //DELETEs data from table using sproc - p_stats_platform_visible_leaderboards_delete_all_for_title_id and NOT reloads in-memory DB using Xmgmt
        public void delete(int i_title_id)
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand CreateLBCmd = npdb.CreateCommand();
                CreateLBCmd.CommandText = "p_stats_platform_visible_leaderboards_delete_all_for_title_id";
                CreateLBCmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                CreateLBCmd.Parameters.Add(ret);

                CreateLBCmd.Parameters.Add("@i_title_id", SqlDbType.Int).Value = i_title_id;

                // Execute the command
                npdb.ExecuteScalar(CreateLBCmd);

                if ((int)ret.Value != 0)
                {
                    Global.RO.Error("p_stats_platform_visible_leaderboard_add returned " + ret.Value);
                    throw new Exception("ERROR: p_stats_platform_visible_leaderboard_add returned " + ret.Value);
                }
            }
            finally
            {
                npdb.Close();
            }
        }

        //DELETEs data from table using sproc - p_stats_platform_visible_leaderboards_delete_all_for_title_id and reloads in-memory DB using Xmgmt
        public void delete_reload(int i_title_id)
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand CreateLBCmd = npdb.CreateCommand();
                CreateLBCmd.CommandText = "p_stats_platform_visible_leaderboards_delete_all_for_title_id";
                CreateLBCmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                CreateLBCmd.Parameters.Add(ret);

                CreateLBCmd.Parameters.Add("@i_title_id", SqlDbType.Int).Value = i_title_id;

                // Execute the command
                npdb.ExecuteScalar(CreateLBCmd);

                //Reload the platformVisibleLeaderboard table using Xtstats so that the in-memory table is in-sync 
                Global.XEnv.ExecuteXmgmtCommand(xonline.common.config.Interface.xstatsfd_int, "e :xstatsfd reloadplatformvisibleleaderboards");

                if ((int)ret.Value != 0)
                {
                    Global.RO.Error("p_stats_platform_visible_leaderboard_add returned " + ret.Value);
                    throw new Exception("ERROR: p_stats_platform_visible_leaderboard_add returned " + ret.Value);
                }
            }
            finally
            {
                npdb.Close();
            }
        }
    }
}
