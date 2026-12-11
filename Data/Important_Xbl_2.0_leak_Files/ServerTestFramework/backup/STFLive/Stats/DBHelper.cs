using System;
using System.Data;
using System.Collections;
using System.Net;
using System.Data.SqlClient;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Stats.StatsDBSim;
using ServerTestFramework.LiveService.LBServer;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Stats
{
    public class DBHelper
    {
        protected bool      _updateStatsSim;
        protected StatsIMDB _statsIMDB;

        protected static int _recNum = 1;

        /// <summary>
        /// DBHelper without stats server simulation.
        /// </summary>
        public DBHelper()
        {
            DBHelperDoInit(null, false);
        }
        
        //TODO: Remove exposure of UpdateStatsSim, this is an implementation detail.
        //      Whether or not we update should depend entirely on if there is something to update,
        //      and the API should reflect that.  This fix is stop-gap, the API needs to change and
        //      all effected code needs to be updated.
        /// <summary>
        /// DBHelper with stats server simulation.
        /// </summary>
        /// <param name="StatsImdb">IMDB to use for simulation</param>
        /// <param name="UpdateStatsSim">Keep simulation up to date?</param>
        public DBHelper(StatsIMDB  StatsImdb, bool UpdateStatsSim)
        {
            if (null == StatsImdb)
            {
                UpdateStatsSim = false;
            }

            DBHelperDoInit(StatsImdb, UpdateStatsSim);
        }

        private void DBHelperDoInit(StatsIMDB StatsImdb, bool UpdateStatsSim)
        {
            // Only allow updates if a StatsImdb was actually supplied;
            // asking for updates with a null _statsIMDB is an AV waiting to happen.
            _updateStatsSim = UpdateStatsSim;
            _statsIMDB      = StatsImdb;
        }

        /// <summary>
        /// Used to get a Leaderboard Server's descriptive name.
        /// </summary>
        /// <param name="index">Leaderboard Server Index: 0 to n where n = TotalLBServers - 1</param>
        /// <returns>Name of the Leaderboard Server for the given index</returns>
        static public string LBSname(int index)
        {
            string retval = null;

            string[] tmp = Global.XEnv.GetServerListByInterface(Interface.lbsvr);
            if( 0 <= index && index < tmp.Length )
                retval = tmp[index];

            return  retval;
        }

        /// <summary>
        /// Used to get Information on a Leaderboard Server given its index.
        /// </summary>
        /// <param name="index">Leaderboard Server Index: 0 to n where n = TotalLBServers - 1</param>
        /// <returns>IPEndPoint Structure describing the Leaderboard for the given index</returns>
        static public IPEndPoint LBSinfo(int index)
        {
            IPEndPoint retval = null;

            IPEndPoint[] tmp = Global.XEnv.GetInterface(Interface.lbsvr);
            if ( 0 <= index && index < tmp.Length )
                retval = tmp[index];

            return  retval;
        }

        /// <summary>
        /// Used to set a Title as Read/Write
        /// </summary>
        /// <param name="TitleID">TitleId to set as Read/Write</param>
        /// <param name="maxReadwrites">Max Number of Reads/Writes.  Recommended Value: 5</param>
        public void SetTitleReadWrite(int TitleID,int maxReadwrites)
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand CreateLBCmd = npdb.CreateCommand();
                CreateLBCmd.CommandText = "p_stats_title_set_limits";
                CreateLBCmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                CreateLBCmd.Parameters.Add(ret);

                CreateLBCmd.Parameters.Add( "@i_title_id",   SqlDbType.Int).Value = TitleID;
                CreateLBCmd.Parameters.Add( "@i_max_writes", SqlDbType.Int).Value = maxReadwrites;
                CreateLBCmd.Parameters.Add( "@i_max_reads",  SqlDbType.Int).Value = maxReadwrites;

                // Execute the command
                npdb.ExecuteScalar(CreateLBCmd);

                if((int)ret.Value != 0)
                {
                    Global.RO.Error("p_Stats_ResetTitle returned " + ret.Value);
                    throw new Exception("ERROR: p_Stats_ResetTitle returned "+ ret.Value); // TODO: wtf? when do we throw and when don't we??!?
                }
            }
            finally
            {
                npdb.Close();
            }
        }

        /// <summary>
        /// Sets up half of the needed information for a title.  Here to reproduce a bug.
        /// </summary>
        /// <param name="Title_id">Title Id to "half" configure</param>
        /// <param name="lbtypes">Array of leaderboards to create for the title</param>
        public void HalfConfigureTitle(int Title_id,LeaderboardInfo[] lbtypes)
        {
            DeleteTitle(Title_id);
            Global.RO.Debug("**************************title deleted "+Title_id);

            for ( int i=0 ; i < lbtypes.Length ; i++ )
            {

                if(lbtypes[i]._AllowAttachments)
                    HalfCreateNewLeaderBoards(Title_id,(int)lbtypes[i]._uiLbId,lbtypes[i].ResetType,10,100,lbtypes[i]._IsTop100,0,lbtypes[i].ELOParams,lbtypes[i]._IsTeam,lbtypes[i]._IsArbitration,lbtypes[i]._ServerIndex);
                else
                    HalfCreateNewLeaderBoards(Title_id,(int)lbtypes[i]._uiLbId,lbtypes[i].ResetType,0,0,lbtypes[i]._IsTop100,0,lbtypes[i].ELOParams,lbtypes[i]._IsTeam,lbtypes[i]._IsArbitration,lbtypes[i]._ServerIndex);


            }
            reloadStatFDs();

        }

        /// <summary>
        /// Completely (re)configure a Title.  Any leaderboards already existing are laid waste.
        /// </summary>
        /// <param name="Title_id">Title Id to configure</param>
        /// <param name="lbtypes">Array of leaderboards to create for the title</param>
        public void ConfigureTitle(int Title_id,LeaderboardInfo[] lbtypes)
        {
            DeleteTitle(Title_id);
            Global.RO.Debug("**************************title deleted "+Title_id);

            for ( int i=0 ; i<lbtypes.Length ; i++ )
            {

                if(lbtypes[i]._AllowAttachments)
                    CreateNewLeaderBoards(Title_id,(int)lbtypes[i]._uiLbId,lbtypes[i].ResetType,10,100,lbtypes[i]._IsTop100,0,lbtypes[i].ELOParams,lbtypes[i]._IsTeam,lbtypes[i]._IsArbitration,lbtypes[i]._ServerIndex);
                else
                    CreateNewLeaderBoards(Title_id,(int)lbtypes[i]._uiLbId,lbtypes[i].ResetType,0,0,lbtypes[i]._IsTop100,0,lbtypes[i].ELOParams,lbtypes[i]._IsTeam,lbtypes[i]._IsArbitration,lbtypes[i]._ServerIndex);


            }
            reloadStatFDs();

        }

        /// <summary>
        /// Delete a Leaderboard, removing it from NPDB.
        /// </summary>
        /// <param name="Title_id">Title Id for leaderboard</param>
        /// <param name="LB_Type">Leaderboard Id to delete</param>
        /// <param name="ServerIndex">LBS Index where the leaderboard resides</param>
        public void deleteLeaderBoard(int Title_id,int LB_Type,int ServerIndex)
        {
            DeleteLb proc = new DeleteLb(Title_id,LB_Type);
            InternalExecuteLeaderboardRequest(proc, ServerIndex);
        }

        /// <summary>
        /// Create a non-arbitrated gamertag leaderboard with no ELo Params on LBS Index 0.
        /// </summary>
        /// <param name="Title_id">Title Id to create leaderboard for</param>
        /// <param name="LB_Type">Leaderboard Id to create</param>
        /// <param name="Reset_Type">Reset Type: 0=Never, 1=Weekly, 2=Monthly, 3=Yearly</param>
        /// <param name="AttCount">Attachment Count: 0 to n</param>
        /// <param name="Max_AttSize">Max Attachment Size: 0 to 11264 (11MB)</param>
        /// <param name="IsTop100">Is this a Top 100 Leaderboard?</param>
        /// <param name="Decayindays">Time until a user's leaderboard entry becomes invalid and subject to removal, 0=Never</param>
        /// <returns>0, no matter what</returns>
        public int CreateV2LB(int Title_id,int LB_Type,int Reset_Type, int AttCount,int Max_AttSize,byte IsTop100,int Decayindays)
        {
            int retval = CreateNewLeaderBoards(Title_id,LB_Type,Reset_Type, AttCount,Max_AttSize,IsTop100,Decayindays,null,0,0,0);
            return retval;
        }

        /// <summary>
        /// Half-Creates a leaderboard for a title.
        /// 
        /// Leaderbord is cleaned up by manually removing the row from NPDB.
        /// </summary>
        /// <param name="Title_id">Title Id to create leaderboard for</param>
        /// <param name="LB_Type">Leaderboard Id to create</param>
        /// <param name="Reset_Type">Reset Type: 0=Never, 1=Weekly, 2=Monthly, 3=Yearly</param>
        /// <param name="AttCount">Attachment Count: 0 to n</param>
        /// <param name="Max_AttSize">Max Attachment Size: 0 to 11264 (11MB)</param>
        /// <param name="IsTop100">Is this a a Top 100 Leaderboard?</param>
        /// <param name="Decayindays">Time until a user's leaderboard entry becomes invalid and subject to removal: 0=Never</param>
        /// <param name="param">ELo Parameters, used to define the curve for ranking</param>
        /// <param name="IsTeamLB">Is this a Team Leaderboard?</param>
        /// <param name="IsArbitrated">Should this leaderboard be arbitrated?</param>
        /// <param name="ServerIndex">Index of the Leaderboard Server to create the leadboard on</param>
        /// <returns>1, no matter what</returns>
        public int HalfCreateNewLeaderBoards(int Title_id,int LB_Type,int Reset_Type, int AttCount,int Max_AttSize,byte IsTop100,int Decayindays,string param,byte IsTeamLB,byte IsArbitrated,int ServerIndex)
        {

            if(_updateStatsSim)
            {
                if(AttCount>0)
                    _statsIMDB.PlayerDb.CreateLeaderboard((uint)Title_id,(uint)LB_Type,param,true,IsTop100);
                else
                    _statsIMDB.PlayerDb.CreateLeaderboard((uint)Title_id,(uint)LB_Type,param,false,IsTop100);
            }

            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand Cmd = npdb.CreateCommand();
                Cmd.CommandText = "p_stats_lb_add";
                Cmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                Cmd.Parameters.Add(ret);

                Cmd.Parameters.Add("@vc_server", SqlDbType.VarChar).Value  = LBSname(ServerIndex);
                Cmd.Parameters.Add("@i_title_id", SqlDbType.Int).Value     = Title_id;
                Cmd.Parameters.Add("@i_lb_id", SqlDbType.Int).Value        = LB_Type;
                Cmd.Parameters.Add("@i_reset_type", SqlDbType.Int).Value   = (int)Reset_Type;
                Cmd.Parameters.Add("@ti_top_100", SqlDbType.TinyInt).Value = IsTop100;

                Cmd.Parameters.Add("@ti_team", SqlDbType.TinyInt).Value       = IsTeamLB;
                Cmd.Parameters.Add("@ti_req_arb", SqlDbType.TinyInt).Value    = IsArbitrated;
                Cmd.Parameters.Add("@i_decay_days", SqlDbType.Int).Value      = Decayindays;
                Cmd.Parameters.Add("@i_attach_count", SqlDbType.Int).Value    = AttCount;
                Cmd.Parameters.Add("@i_max_attach_size", SqlDbType.Int).Value = Max_AttSize;

                //eloparam

                if(param !=null)
                {
                    string [] data = param.Split(new char[]{'=',';'});
                    if(data.Length>=8)
                    {
                        Cmd.Parameters.Add( "@c_Elo_E",        SqlDbType.Char    ).Value = data[1].Trim();
                        Cmd.Parameters.Add( "@i_Elo_K",        SqlDbType.Int     ).Value = data[3].Trim();
                        Cmd.Parameters.Add( "@i_Elo_New",      SqlDbType.Int     ).Value = data[5].Trim();
                        Cmd.Parameters.Add( "@vc_Elo_C_table", SqlDbType.VarChar ).Value = data[7].Trim();
                    }
                }

                // Execute the command
                npdb.ExecuteScalar(Cmd);

                if ( (int)ret.Value >1 || (int)ret.Value < 0 )
                {
                    Global.RO.Error("p_stats_lb_add returned "+ ret.Value);
                    throw new Exception("ERROR: p_stats_lb_add returned "+ ret.Value);
                }
            }
            finally
            {
                npdb.Close();
            }

            return 1;

        }

        /// <summary>
        /// Used to modify a leaderboard's attributes after it has already been created.
        /// </summary>
        /// <param name="Title_id">Title Id for the leaderboard to modify</param>
        /// <param name="LB_Type">Id of the Leaderboard to modify</param>
        /// <param name="Reset_Type">New Reset Type: 0=Never, 1=Weekly, 2=Monthly, 3=Yearly</param>
        /// <param name="IsTop100">Enable/Disable Top 100 functionality</param>
        /// <param name="Decayindays">New Decay Time: 0=Never</param>
        /// <returns></returns>
        public int UpdateLeaderBoards(int Title_id,int LB_Type,int Reset_Type,byte IsTop100,int Decayindays)
        {
            int retval = 0;

            string command = "UPDATE [t_stats_leaderboards]";
            command = command + " SET [i_reset_type]="+Reset_Type.ToString()+", [ti_top_100]="+IsTop100.ToString()+", [i_decay_days]=" +Decayindays.ToString();
            command = command + " WHERE [i_title_id]="+Title_id.ToString()+" and  [i_lb_id]="+LB_Type.ToString();

            retval = StaticNpdb.ExecuteNonQuery(command);

            return retval;
        }

        /// <summary>
        /// Used to create a new Leaderboard for a given title.
        /// </summary>
        /// <param name="Title_id">Title Id to create leaderboard for</param>
        /// <param name="LB_Type">Leaderboard Id to create</param>
        /// <param name="Reset_Type">Reset Type: 0=Never, 1=Weekly, 2=Monthly, 3=Yearly</param>
        /// <param name="AttCount">Attachment Count: 0 to n</param>
        /// <param name="Max_AttSize">Max Attachment Size: 0 to 11264 (11MB)</param>
        /// <param name="IsTop100">Is this a a Top 100 Leaderboard?</param>
        /// <param name="Decayindays">Time until a user's leaderboard entry becomes invalid and subject to removal: 0=Never</param>
        /// <param name="param">ELo Parameters, used to define the curve for ranking</param>
        /// <param name="IsTeamLB">Is this a Team Leaderboard?</param>
        /// <param name="IsArbitrated">Should this leaderboard be arbitrated?</param>
        /// <param name="ServerIndex">Index of the Leaderboard Server to create the leadboard on</param>
        /// <returns>0, no matter what</returns>
        public int CreateNewLeaderBoards(int Title_id,int LB_Type,int Reset_Type, int AttCount,int Max_AttSize,byte IsTop100,int Decayindays,string param,byte IsTeamLB,byte IsArbitrated,int ServerIndex)
        {
            if(_updateStatsSim)
            {
                if( AttCount > 0 )
                    _statsIMDB.PlayerDb.CreateLeaderboard((uint)Title_id,(uint)LB_Type,param,true,IsTop100);
                else
                    _statsIMDB.PlayerDb.CreateLeaderboard((uint)Title_id,(uint)LB_Type,param,false,IsTop100);
            }

            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                // statsCon closed in the finally block

                SqlCommand Cmd = npdb.CreateCommand();
                Cmd.CommandText = "p_stats_lb_add";
                Cmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;

                Cmd.Parameters.Add(ret);
                Cmd.Parameters.Add( "@vc_server",    SqlDbType.VarChar ).Value = LBSname(ServerIndex);
                Cmd.Parameters.Add( "@i_title_id",   SqlDbType.Int     ).Value = Title_id;
                Cmd.Parameters.Add( "@i_lb_id",      SqlDbType.Int     ).Value = LB_Type;
                Cmd.Parameters.Add( "@i_reset_type", SqlDbType.Int     ).Value = (int)Reset_Type;
                Cmd.Parameters.Add( "@ti_top_100",   SqlDbType.TinyInt ).Value = IsTop100;

                Cmd.Parameters.Add( "@ti_team",           SqlDbType.TinyInt ).Value = IsTeamLB;
                Cmd.Parameters.Add( "@ti_req_arb",        SqlDbType.TinyInt ).Value = IsArbitrated;
                Cmd.Parameters.Add( "@i_decay_days",      SqlDbType.Int     ).Value = Decayindays;
                Cmd.Parameters.Add( "@i_attach_count",    SqlDbType.Int     ).Value = AttCount;
                Cmd.Parameters.Add( "@i_max_attach_size", SqlDbType.Int     ).Value = Max_AttSize;

                //eloparam

                if(param !=null)
                {
                    string [] data = param.Split(new char[]{'=',';'});
                    if(data.Length>=8)
                    {
                        Cmd.Parameters.Add( "@c_Elo_E",        SqlDbType.Char    ).Value = data[1].Trim();
                        Cmd.Parameters.Add( "@i_Elo_K",        SqlDbType.Int     ).Value = data[3].Trim();
                        Cmd.Parameters.Add( "@i_Elo_New",      SqlDbType.Int     ).Value = data[5].Trim();
                        Cmd.Parameters.Add( "@vc_Elo_C_table", SqlDbType.VarChar ).Value = data[7].Trim();
                    }
                }

                // Execute the command
                npdb.ExecuteScalar(Cmd);

                if((int)ret.Value >1||(int)ret.Value <0) //BUGBUG: 0 AND 1 are ok?  Is this an off by one?
                {
                    Global.RO.Error("p_stats_lb_add returned "+ ret.Value);
                    throw new Exception("ERROR: p_stats_lb_add returned "+ ret.Value);  //TODO: to throw or not to throw...
                }
            }
            finally
            {
                npdb.Close();
            }

            // load lb in lbs
            CreateLB proc = new CreateLB(Title_id,LB_Type,"");
            InternalExecuteLeaderboardRequest(proc, ServerIndex);

            return 0;
        }

        /// <summary>
        /// Reload the Stats Front Doors, updating leaderboard information for all titles.
        /// </summary>
        public void reloadStatFDs()
        {
            //Global.XEnv.ExecuteXmgmtCommand(Interface.xstatsfd,"exec :xstatsfd ReloadDBMap");
            IPEndPoint[] machines = Global.XEnv.GetInterface(Interface.xstatsfd_int);
            foreach (IPEndPoint mac in machines)
            {
                try
                {
                    XRLReloadDBmap req = new XRLReloadDBmap();
                    if(req.Execute(mac) == false)
                    {
                        Global.RO.Warn("ReloadDBMap failed on server "+machines[0].Address.ToString());
                    }
                }
                catch(Exception)
                {
                    Global.RO.Warn("ReloadDBMap failed on server "+machines[0].Address.ToString());
                    throw;
                }
            }
        }

        /// <summary>
        /// Clear all Leaderboards.  Remove all Leaderboards from NPDB.  Remove Title.
        /// </summary>
        /// <param name="titleid"></param>
        public void DeleteTitle(int titleid)
        {
            // Update in-memory state //
            if (_updateStatsSim)
            {
                // Delete units for title from imdb.
                _statsIMDB.PlayerDb.ClearallTitle();
            }

            // Remove all leaderboards for the title from the Leaderboard Servers //

            // Execute request on all leaderboards
            DeleteTitle proc = new DeleteTitle(titleid);
            InternalExecuteLeaderboardRequest(proc, -1);

            // Remove leaderboard entries for the title from NPDB //
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand Cmd = npdb.CreateCommand();
                Cmd.CommandText = "p_stats_title_delete";
                Cmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                Cmd.Parameters.Add(ret);

                Cmd.Parameters.Add("@i_title_id", SqlDbType.Int).Value =  titleid;

                // Execute the command
                npdb.ExecuteScalar(Cmd);

                if((int)ret.Value != 0)
                {
                    Global.RO.Debug("p_stats_title_delete returned "+ ret.Value);
                    //throw new Exception("ERROR: p_stats_title_delete returned "+ ret.Value);
                }
            }
            finally
            {
                npdb.Close();
            }
        }

        /// <summary>
        /// Create a Competition Partition.
        /// </summary>
        /// <param name="i_title_id">Title Id to create the partition for</param>
        /// <param name="partition">Partition Number/param>
        /// <param name="ServerIndex">Index of Leaderboard Server to create the partition on</param>
        /// <returns>0 on success, -1 on failure</returns>
        public int CreateCompetitionPartition(int i_title_id,byte partition,int ServerIndex)
        {
            int retVal = -1;

            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                string[] lbserver = Global.XEnv.GetServerListByInterface(Interface.lbsvr);

                SqlCommand CreateLBCmd = npdb.CreateCommand();
                CreateLBCmd.CommandText = "p_stats_competition_partition_add";
                CreateLBCmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                CreateLBCmd.Parameters.Add(ret);

                CreateLBCmd.Parameters.Add( "@vc_server",      SqlDbType.NVarChar ).Value = lbserver[ServerIndex];
                CreateLBCmd.Parameters.Add( "@i_title_id",     SqlDbType.Int      ).Value = i_title_id;
                CreateLBCmd.Parameters.Add( "@i_comp_part_id", SqlDbType.TinyInt  ).Value = partition;

                // Execute the command
                npdb.ExecuteScalar(CreateLBCmd);

                if ((int)ret.Value == 0)
                {
                    // Success:
                    reloadStatFDs();
                    retVal = 0;
                }
                else
                {
                    Global.RO.Error("p_stats_competition_partition_add returned " + ret.Value);
                    //throw new Exception("ERROR: p_Stats_CreateNewLeaderBoard returned "+ ret.Value);
                }
            }
            finally
            {
                npdb.Close();
            }

            return retVal;
        }

        /// <summary>
        /// Creates a Competition Template for a given title (must be done prior to creating a Competition Partition).
        /// </summary>
        /// <param name="i_title_id">Title Id to create the template for</param>
        /// <param name="i_templateId">Template Id to create: 0 to 255</param>
        /// <param name="ti_reset_type">Reset Type: 0=Never, 1=Weekly, 2=Monthly, 3=Yearly</param>
        /// <param name="i_att_count">Attachment Count: 0 to n</param>
        /// <param name="i_max_att_size">Max Attachment Size: 0 to 11264 (11MB)</param>
        /// <param name="i_decay_days">Time until a user's leaderboard entry becomes invalid and subject to removal: 0=Never</param>
        /// <param name="vc_params">ELo Parameters, used to define the curve for ranking</param>
        /// <param name="ti_isTeam">Is this a Team Leaderboard?</param>
        /// <param name="ti_reqArbitration">Should this leaderboard be arbitrated?</param>
        /// <param name="ServerIndex">Index of the Leaderboard Server to create the template on</param>
        /// <returns>0 on success, -1 on failure</returns>
        public int CreateCompetitionTemplate(int i_title_id,int i_templateId,byte @ti_reset_type,int i_att_count,int i_max_att_size, int i_decay_days, string vc_params, byte ti_isTeam, byte ti_reqArbitration,int ServerIndex)
        {
            int retVal = -1;

            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                SqlCommand CreateLBCmd = npdb.CreateCommand();
                CreateLBCmd.CommandText = "p_stats_competition_template_add";
                CreateLBCmd.CommandType = CommandType.StoredProcedure;

                // Set the parameters
                SqlParameter ret = new SqlParameter();
                ret.Direction = ParameterDirection.ReturnValue;
                CreateLBCmd.Parameters.Add(ret);

                CreateLBCmd.Parameters.Add( "@i_title_id",      SqlDbType.Int     ).Value = i_title_id;
                CreateLBCmd.Parameters.Add( "@i_comp_templ_id", SqlDbType.Int     ).Value = i_templateId;
                CreateLBCmd.Parameters.Add( "@i_reset_type",    SqlDbType.Int     ).Value = ti_reset_type;
                CreateLBCmd.Parameters.Add( "@i_decay_days",    SqlDbType.Int     ).Value = i_decay_days;
                CreateLBCmd.Parameters.Add( "@ti_team",         SqlDbType.TinyInt ).Value = ti_isTeam;
                CreateLBCmd.Parameters.Add( "@ti_req_arb",      SqlDbType.TinyInt ).Value = ti_reqArbitration;

                // Execute the command
                npdb.ExecuteScalar(CreateLBCmd);

                if ((int)ret.Value == 0)
                {
                    // Success:
                    retVal = 0;
                }
                else
                {
                    Global.RO.Error("p_stats_competition_template_add returned " + ret.Value);
                    //throw new Exception("ERROR: p_Stats_CreateNewLeaderBoard returned "+ ret.Value);
                }
            }
            finally
            {
                npdb.Close();
            }

            return retVal;
        }

        /// <summary>
        /// Resets a title, clearing all leaderboards but not removing them from NPDB.
        /// </summary>
        /// <param name="Title_id">Title Id to reset</param>
        /// <returns>true on success, false on failure</returns>
        public static bool ResetTile(uint Title_id)
        {
            bool resetSucceeded = false;

            XRLResetUser ResetReq = new XRLResetUser(Title_id,0,0);

            // execute and get response
            System.Threading.Thread.Sleep(50); //TODO: Why is this sleep here?
            XRLResponse response = ResetReq.Execute();

            if( response != null && response.xResult == 0 )
            {
                resetSucceeded = true;
            }

            return resetSucceeded;
        }

        /// <summary>
        /// Private function to submit LBS Requests and return results.
        /// </summary>
        /// <param name="Proc">Fully-Formed StatsMessage to submit in the request</param>
        /// <param name="ServerIndex">Index of the Leaderboard Server to execute request on: -1 = All</param>
        /// <returns>An ArrayList of results of type: ProcCallResp or null in the error case</returns>
        private static ArrayList InternalExecuteLeaderboardRequest(StatsMessage Proc, int ServerIndex)
        {
            // We must make an lbsClient for each InternalExecute as LBSClient is not threadsafe
            // and InternalExecuteLeaderboardRequest() is reentrant.
            LBSClient lbsClient = new LBSClient("StatsTest");           

            LBSRequest req = new LBSRequest();
            req.AddProc(Proc);

            ArrayList resp = null;

            // Execute on a single Leaderboard Server
            if (0 <= ServerIndex)
            {
                
                IPEndPoint server = LBSinfo(ServerIndex);
                if (null != server)
                {
                    lbsClient.Connect(server);
                    resp = lbsClient.Execute(req, _recNum);
                    lbsClient.DisConnect();

                    System.Threading.Interlocked.Increment(ref _recNum);
                }
                else
                {
                    // Invalid Server Index: No Match
                }
            }

            // Execute on *all* Leaderboard Servers
            else if (-1 == ServerIndex)
            {
                IPEndPoint[] slist = Global.XEnv.GetInterface(Interface.lbsvr);
                if (null != slist && slist.Length > 0)
                {
                    resp = new ArrayList(slist.Length);

                    ArrayList partialResp;
                    foreach (IPEndPoint server in slist)
                    {
                        lbsClient.Connect(server);
                        partialResp = lbsClient.Execute(req, _recNum);
                        lbsClient.DisConnect();

                        System.Threading.Interlocked.Increment(ref _recNum);

                        resp.AddRange(partialResp);
                    }
                }
            }

            // Invalid Server Index: Negative
            else
            {
                // resp is already null
            }

            return resp;
        }

        /// <summary>
        /// Resets all leaderboards on the Leaderboard Serever with index 0 that would be elegible for reset on the provided date.
        /// </summary>
        /// <param name="dt_today">A future date, used to trigger weekly/monthly/yearly resets; will become the "Last Reset Date" for any reset leaderboards.</param>
        public void ResetLeaderboards(DateTime dt_today)
        {
            TestAutoReset proc = new TestAutoReset(dt_today.ToFileTimeUtc());
            InternalExecuteLeaderboardRequest(proc, 0);
        }

        /// <summary>
        /// Change the last write time of all entries on a given leaderboard.
        /// </summary>
        /// <param name="iLbType">Leaderboard Id to change last write times for</param>
        /// <param name="title">Title Id for leaderboard</param>
        /// <param name="iDayDiff">Number of days to adjust the last write time by</param>
        static public void ChangeLastWriteTime(int iLbType,uint title, int iDayDiff)
        {
            TestChangeLastUpdateTime proc = new TestChangeLastUpdateTime((int)title, iLbType, iDayDiff);
            InternalExecuteLeaderboardRequest(proc, 0);
        }

        /// <summary>
        /// Auto-Decay all elegible leaderboards on the Leaderboard server with index 0.
        /// </summary>
        static public void Decay()
        {
            TestAutoDecay proc = new TestAutoDecay(DateTime.UtcNow.ToFileTimeUtc());
            InternalExecuteLeaderboardRequest(proc, 0);
        }

        /// <summary>
        /// Auto-Trim all Top 100 Leaderboards on the Leaderboard Server with index 0.
        /// </summary>
        static public void TrimLB()
        {
            TestTrimLb proc = new TestTrimLb();
            InternalExecuteLeaderboardRequest(proc, 0);
        }
    }
}
