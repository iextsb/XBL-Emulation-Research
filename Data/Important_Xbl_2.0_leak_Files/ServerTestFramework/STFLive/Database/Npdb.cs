/* Npdb wrapper class */

using System;
using System.Data;
using System.Data.SqlTypes;
using System.Data.SqlClient;
using System.Data.Common;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Runtime.InteropServices;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

using xonline.common.config;

namespace ServerTestFramework.Database
{
    public enum REVOCATION_DELIVERY_TYPE
    {
        GETREVOCATIONLIST = 1,
        CHECKREVOCATION = 2
    };

    /// <summary>
    /// Data structure returned from GetGameConfig()
    /// </summary>
    public class GameConfigRow
    {
        public Int32    TitleId;
        public DateTime Changed;
        public String   XmlConfig;
        public String   XdkVersion;
    }

    /// <summary>
    /// Data structure returned from GetLiveTitleConfig()
    /// </summary>
    public class LiveTitleConfigRow
    {
        public UInt32   TitleId;
        public DateTime Changed;
        public String   XmlTitleConfig;
    }

    /// <summary>
    /// Data structure describing an entry in the t_stringsvr_strings table
    /// </summary>
    public class StringServerString
    {
        public UInt32   TitleId;
        public Int32    StringId;
        public String   Locale;
        public DateTime Changed;
        public DateTime Expires;
        public String   Value;

        public override bool Equals(object obj)
        {
            if (obj is StringServerString)
            {
                return
                    (
                    (obj as StringServerString).TitleId == TitleId &&
                    (obj as StringServerString).StringId == StringId &&
                    (obj as StringServerString).Locale == Locale &&
                    (obj as StringServerString).Value == Value
                    );
            }
            else
            {
                return false;
            }
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public override string ToString()
        {
            return String.Format("TitleId[0x{0:x}] StringId[{1}] Locale[{2}] Changed[{3}] Expires[{4}] Value[{5}]",
                TitleId, StringId, Locale, Changed, Expires, Value);
        }
    }


    /// <summary>
    /// Collection of StringServerString objects
    /// </summary>
    public class StringServerStrings : CollectionBase
    {
        public StringServerStrings() {}

        public StringServerString this[int index]
        {
            get { return List[index] as StringServerString; }
            set { List[index] = value; }
        }

        public int Add(StringServerString val)
        {
            return List.Add(val);
        }

        public bool Contains(StringServerString val)
        {
            return List.Contains(val);
        }

        public void Remove(StringServerString val)
        {
            List.Remove(val);
        }
    }

    /// <summary>
    /// Class defining a leaderboard entry in the t_stats_leaderboards table
    /// and a competition template entry in the t_stats_competition_templates table.
    /// The IsCompetitionTemplate member will be set to true if the object defines an
    /// Xbox1 Competition Template, otherwise it will be false;
    /// </summary>
    public class Leaderboard
    {
        public UInt32   TitleId;
        public Int32    LeaderboardId;
        public Int32    ResetType;
        public bool     Top100;
        public bool     IsTeamLb;
        public bool     RequiresArbitration;
        public Int32    DecayDays;
        public string   EloBase;
        public Int32    EloK;
        public Int32    EloNew;
        public string   EloCTable;
        public Int32    AttachCount;
        public Int32    MaxAttachSize;
        public DateTime LastReset;
        public bool     IsCompetitionTemplate;

        public override bool Equals(object obj)
        {
            if (obj is Leaderboard)
            {
                return
                    (
                    (obj as Leaderboard).TitleId == TitleId &&
                    (obj as Leaderboard).LeaderboardId == LeaderboardId &&
                    (obj as Leaderboard).ResetType == ResetType &&
                    (obj as Leaderboard).Top100 == Top100 &&
                    (obj as Leaderboard).IsTeamLb == IsTeamLb &&
                    (obj as Leaderboard).RequiresArbitration == RequiresArbitration &&
                    (obj as Leaderboard).DecayDays == DecayDays &&
                    (obj as Leaderboard).EloBase == EloBase &&
                    (obj as Leaderboard).EloK == EloK &&
                    (obj as Leaderboard).EloNew == EloNew &&
                    (obj as Leaderboard).EloCTable == EloCTable &&
                    (obj as Leaderboard).AttachCount == AttachCount &&
                    (obj as Leaderboard).MaxAttachSize == MaxAttachSize &&
                    (obj as Leaderboard).IsCompetitionTemplate == IsCompetitionTemplate
                    );
            }

            return false;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public override string ToString()
        {
            string ret;

            if (IsCompetitionTemplate)
            {
                ret = String.Format("TitleId[0x{0:x}] TemplateId[{1}] ResetType[{2}] Top100[{3}] IsTeamLb[{4}] " +
                    "RequiresArbitration[{5}] DecayDays[{6}] EloBase[{7}] EloK[{8}] EloNew[{9}] EloCTable[{10}] " +
                    "AttachCount[{11}] MaxAttachSize[{12}]",
                    TitleId, LeaderboardId, ResetType, Top100, IsTeamLb, RequiresArbitration, DecayDays, EloBase,
                    EloK, EloNew, EloCTable, AttachCount, MaxAttachSize);
            }
            else
            {
                ret = String.Format("TitleId[0x{0:x}] LeaderboardId[{1}] ResetType[{2}] Top100[{3}] IsTeamLb[{4}] " +
                    "RequiresArbitration[{5}] DecayDays[{6}] EloBase[{7}] EloK[{8}] EloNew[{9}] EloCTable[{10}] " +
                    "AttachCount[{11}] MaxAttachSize[{12}] LastReset[{13}]",
                    TitleId, LeaderboardId, ResetType, Top100, IsTeamLb, RequiresArbitration, DecayDays, EloBase,
                    EloK, EloNew, EloCTable, AttachCount, MaxAttachSize, LastReset);
            }

            return ret;
        }
    }

    public class LeaderboardCollection : CollectionBase
    {
        public Leaderboard this[int index]
        {
            get { return List[index] as Leaderboard; }
            set { List[index] = value; }
        }

        public int Add(Leaderboard val)
        {
            return List.Add(val);
        }

        public bool Contains(Leaderboard val)
        {
            return List.Contains(val);
        }

        public void Remove(Leaderboard val)
        {
            List.Remove(val);
        }
    }

    public class Digest
    {
        public byte[] bin_digests;
        public short ti_is_blacklisted;
        public DateTime dt_Change_datetime;
        public REVOCATION_DELIVERY_TYPE ti_revocation_delivery_type;
        public String vc_revocation_reason;
    }

    public class MatchTitle
    {
        public int TitleId;
        public int SessionExpiration;
        public int? ForceXenonBehavior;
        public string DbList;
        public int DeleteDelaySeconds;
        public byte? RevokeCrossPlatform;

        public MatchTitle()
        {
        }

        public MatchTitle(MatchTitle source)
        {
            TitleId = source.TitleId;
            SessionExpiration = source.SessionExpiration;
            ForceXenonBehavior = source.ForceXenonBehavior;
            DbList = source.DbList;
            DeleteDelaySeconds = source.DeleteDelaySeconds;
            RevokeCrossPlatform = source.RevokeCrossPlatform;
        }
    }

    /// <summary> This is a wrapper class for talking to the NPDB for service-specific data. </summary>
    [ComVisible(false)]
    public class NpdbUtility: Npdb
    {
        public SqlDataReader GetAllUserSettings()
        {
            lock(_conn)
            {
                SqlDataReader reader = null;

                string sql = "select i_setting_id, vc_name, vc_location, i_permission_flags from t_stats_user_setting_ids";
                ReadData(sql, out reader);
                return reader;
            }
        }

        public void ScheduleDowntime(DateTime start, DateTime end)
        {
            lock(_conn)
            {
                SqlDateTime sqlStart = new SqlDateTime(start);
                SqlDateTime sqlEnd = new SqlDateTime(end);

                string sql = "insert into t_svc_downtime (dt_downtime_start, dt_downtime_end) values ('"+sqlStart.ToString()+"', '"+sqlEnd.ToString()+"')";
                IssueCommand(sql);
            }
        }

        public void ClearDowntime()
        {
            lock(_conn)
            {
                string sql = "delete from t_svc_downtime";
                IssueCommand(sql);
            }
        }

        public void ClearSpecificDowntime(DateTime start, DateTime end)
        {
            lock(_conn)
            {
                SqlDateTime sqlStart = new SqlDateTime(start);
                SqlDateTime sqlEnd = new SqlDateTime(end);

                string sql = "delete from t_svc_downtime where dt_downtime_start = '" + sqlStart.ToString() + "' AND dt_downtime_end = '" + sqlEnd.ToString() + "'";
                IssueCommand(sql);
            }
        }

        public SqlDataReader GetSpecificDowntime(DateTime start, DateTime end)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;

                SqlDateTime sqlStart = new SqlDateTime(start);
                SqlDateTime sqlEnd = new SqlDateTime(end);

                string sql = "select dt_downtime_start, dt_downtime_end from t_svc_downtime where dt_downtime_start = '" + sqlStart.ToString() + "' AND dt_downtime_end = '" + sqlEnd.ToString() + "'";
                ReadData(sql, out reader);

                return reader;
            }
        }

        public SqlDataReader GetAllDowntime()
        {
            lock(_conn)
            {
                SqlDataReader reader = null;

                string sql = "select dt_downtime_start, dt_downtime_end from t_svc_downtime order by dt_downtime_start, dt_downtime_end asc";
                ReadData(sql, out reader);

                return reader;
            }
        }

        public uint GetCronJobBEnabled(ulong jobId)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;
                uint returnValue = 0;

                try
                {
                    string sql = "select b_enabled from t_cron_jobs where (i_job_id = " + jobId + ")";

                    ReadData(sql, out reader);
                    returnValue = (uint)reader.GetValue(0);
                }
                finally
                {
                    if(null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                }

                return returnValue;
            }


        }

        /// <summary>
        /// Xenon M1 work: t_blacklisted_machines table is moved from uodb to npdb
        /// </summary>
        /// <param name="puid"></param>
        /// <param name="isBlacklisted"></param>
        public void BlacklistMachine(ulong puid, bool isBlacklisted)
        {
            lock(_conn)
            {
                new SqlCommand("DELETE FROM t_blacklisted_machines WHERE bi_machine_puid = " + puid.ToString(), _conn).ExecuteNonQuery();

                new SqlCommand("INSERT INTO dbo.t_blacklisted_machines " + 
                    "(bi_machine_puid, ti_is_blacklisted) VALUES " + 
                    "(" + puid.ToString() + ", " + (isBlacklisted ? "1" : "0") + ")", 
                    _conn).ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Xenon M1 work: t_blacklisted_titles table is moved from uodb to npdb
        /// </summary>
        /// <param name="puid"></param>
        /// <param name="isBlacklisted"></param>
        public void BlacklistTitle(uint title, uint version, bool isBlacklisted)
        {
            lock(_conn)
            {
                new SqlCommand("DELETE FROM t_blacklisted_titles WHERE i_title_id = " + title.ToString() + " and i_title_version = " + version.ToString(), _conn).ExecuteNonQuery();

                new SqlCommand("INSERT INTO dbo.t_blacklisted_titles " + 
                    "(i_title_id, i_title_version, ti_is_blacklisted) VALUES " + 
                    "(" + title.ToString() + ", " + version.ToString() + ", " + (isBlacklisted ? "1" : "0") + ")", 
                    _conn).ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Xenon M1 work: t_blacklisted_users table is moved from uodb to npdb
        /// </summary>
        /// <param name="puid"></param>
        /// <param name="isBlacklisted"></param>
        public void BlacklistUser(ulong puid, bool isBlacklisted)
        {
            lock(_conn)
            {
                new SqlCommand("DELETE FROM t_blacklisted_users WHERE bi_user_puid = " + puid.ToString(), _conn).ExecuteNonQuery();

                new SqlCommand("INSERT INTO dbo.t_blacklisted_users " + 
                    "(bi_user_puid, ti_is_blacklisted) VALUES " + 
                    "(" + puid.ToString() + ", " + (isBlacklisted ? "1" : "0") + ")", 
                    _conn).ExecuteNonQuery();
            }
        }

        /// <summary>
        /// t_blacklisted_digests now contains data for both DietOrange and content
        /// revocation. It is partitioned based on a new row named ti_revocation_delivery_type.
        /// delivery_type == 1 (Revocation List Only)
        /// delivery_type == 2 (CheckRevocaton Only)
        /// </summary>
        /// <param name="digest"></param>
        /// <param name="isBlacklisted"></param>
        public void BlacklistDigest(byte[] digest, bool isBlacklisted)
        {
            BlacklistDigest(digest, isBlacklisted, REVOCATION_DELIVERY_TYPE.CHECKREVOCATION, "No Reason Given");
        }
        public void BlacklistDigest(byte[] digest, bool isBlacklisted, REVOCATION_DELIVERY_TYPE type, string reason)
        {
            try
            {
                lock (_conn)
                {
                    SqlCommand cmd = new SqlCommand("p_xcbt_blacklist_digest", _conn);
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@bin_digest", SqlDbType.Binary, 20).Value = digest;
                    cmd.Parameters.Add("@ti_is_blacklisted", SqlDbType.TinyInt).Value = isBlacklisted ? 1 : 0;
                    cmd.Parameters.Add("@ti_revocation_delivery_type", SqlDbType.TinyInt).Value = type;
                    cmd.Parameters.Add("@vc_revocation_reason", SqlDbType.NVarChar, 80).Value = reason;
                    cmd.ExecuteNonQuery();
                }
            }
            // Bug 135242:  there is duplicate data in the table from prodbase and the sproc cannot update it
            catch (System.Data.SqlClient.SqlException ex)
            {
                if (ex.Message.Contains(@"Violation of PRIMARY KEY constraint 'pk_blacklisted_digests'. Cannot insert duplicate key in object 'dbo.t_blacklisted_digests'"))
                {
                    Global.RO.Warn("Bug 135242: Duplicate data found in t_blacklisted_digests, ignoring sql exception until sproc fixed.");
                }
                else
                {
                    throw;
                }
            }
        }

        
        /// <summary>
        /// Xenon M1 work: t_blacklisted_digests table is moved from uodb to npdb
        /// Determines if digest is blacklisted.
        /// </summary>
        /// <param name="digest"></param>
        /// <returns></returns>
        public bool IsBlacklistedDigest(byte [] digest, bool remove)
        {
            lock(_conn)
            {
                bool bRet = false;

                SqlDataReader myDataReader = null;
                SqlCommand mySqlCommand = new SqlCommand("select count(*) from t_blacklisted_digests where bin_digest = 0x"+Hexer.tohex(digest)+" and ti_is_blacklisted <> 0", _conn);

                try
                {
                    myDataReader = mySqlCommand.ExecuteReader();

                    // Always call Read before accessing data.
                    if (myDataReader.Read())
                    {
                        bRet=(myDataReader.GetInt32(0) == 1);
                    }

                    if (remove)
                    {
                        myDataReader.Close();
                        SqlCommand cmd = new SqlCommand("update t_blacklisted_digests set ti_is_blacklisted = 0 where bin_digest = 0x"+Hexer.tohex(digest)+" and ti_is_blacklisted <> 0", _conn);
                        cmd.ExecuteNonQuery();
                    }
                }
                finally
                {
                    // Always call Close when done reading.
                    if (myDataReader != null && !myDataReader.IsClosed)
                        myDataReader.Close();
                }
                return bRet;
            }
        }

        public void DeleteDigest(byte[] digest)
        {
            lock(_conn)
            {
                new SqlCommand("DELETE FROM t_blacklisted_digests WHERE bin_digest = 0x" + Hexer.tohex(digest), _conn).ExecuteNonQuery();
            }
        }

        public Digest[] GetDigests()
        {
            const string SQL = @"use npdb select * from t_blacklisted_digests";

            System.Collections.ArrayList tempDigests = new ArrayList();
            SqlDataReader reader;
            lock(_conn)
            {
                ReadData(SQL, out reader);
                while (reader.Read())
                {
                    Digest digest = new Digest();
                    digest.bin_digests = (byte[])reader.GetValue(reader.GetOrdinal("bin_digest"));
                    digest.ti_is_blacklisted = (short)reader.GetByte(reader.GetOrdinal("ti_is_blacklisted"));
                    digest.dt_Change_datetime = reader.GetDateTime(reader.GetOrdinal("dt_Change_datetime"));
                    digest.ti_revocation_delivery_type = (REVOCATION_DELIVERY_TYPE)reader.GetByte(reader.GetOrdinal("ti_revocation_delivery_type"));
                    digest.vc_revocation_reason = reader.GetString(reader.GetOrdinal("vc_revocation_reason"));
                    tempDigests.Add(digest);
                }
                reader.Close();
            }

            Digest[] digests = new Digest[tempDigests.Count];
            tempDigests.CopyTo(0, digests, 0, digests.Length);
            return(digests);
        }

        public void SaveGameConfig(uint titleId, string xmlConfig)
        {
            SaveGameConfig(titleId, xmlConfig);
        }

        public void SaveGameConfig(uint titleId, string xmlConfig, string xdkVersion)
        {
            lock(_conn)
            {
                SpGameSaveConfig sp = new SpGameSaveConfig();
                sp.titleId = titleId;
                sp.xmlConfig = xmlConfig;
                sp.xdkVersion = xdkVersion;

                if(IssueCommand(sp.GenerateExecString()) == 0)
                {
                    throw new DatabaseException(_conn, "Failed to insert game config");
                }
            }
        }

        public uint GetGameConfig(uint titleId, out GameConfigRow gameConfig)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;
                uint hr = HResult.S_FALSE;
                gameConfig = null;

                SqlCommand cmd = null;
                SqlParameter param = null;

                try
                {

                    cmd = new SqlCommand("p_game_get_config", _conn);
                    cmd.CommandType = CommandType.StoredProcedure;

                    param = new SqlParameter();
                    param.ParameterName = "RETURN_CODE";
                    param.Direction = ParameterDirection.ReturnValue;
                    param.DbType =     DbType.Int32;
                    cmd.Parameters.Add(param);

                    param = new SqlParameter();
                    param.ParameterName = "@i_title_id";
                    param.Direction = ParameterDirection.Input;
                    param.DbType = DbType.Int32;
                    param.Value = (int)titleId;
                    cmd.Parameters.Add(param);
                    
                    reader = cmd.ExecuteReader();

                    if(reader.HasRows)
                    {
                        int titleIdOrdinal = reader.GetOrdinal("i_title_id");
                        int changedOrdinal = reader.GetOrdinal("dt_changed");
                        int xmlConfigOrdinal = reader.GetOrdinal("xml_config");
                        int xdkVersionOrdinal = reader.GetOrdinal("vc_xdk_version");

                        SqlParameter retParam = cmd.Parameters["RETURN_CODE"];
                        if(null != retParam && null != retParam.Value)
                        {
                            hr = (UInt32)retParam.Value;
                        }
                        else
                        {
                            // TODO-jacobr: this operation has been failing but we have data.. just mark
                            // the request as S_OK for now.
                            hr = HResult.S_OK;
                        }

                        if(HResult.S_OK == hr && reader.Read())
                        {
                            gameConfig = new GameConfigRow();

                            // i_title_id, dt_changed, xml_config, vc_xdk_version 
                            gameConfig.TitleId       = reader.GetInt32(titleIdOrdinal);
                            gameConfig.Changed       = reader.GetDateTime(changedOrdinal);
                            gameConfig.XmlConfig     = reader.GetString(xmlConfigOrdinal);
                            gameConfig.XdkVersion    = reader.GetString(xdkVersionOrdinal);
                        }
                    }
                }
                finally
                {
                    if(null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                }

                return hr;
            }
        }

        public uint[] GetAllGameTitles()
        {
            return this.GetAllGameTitles(false);
        }
        public uint[] GetAllGameTitles(bool filter)
        {
            System.Collections.ArrayList titleList = new ArrayList();
            lock(_conn)
            {
                SqlDataReader myDataReader = null;
                SqlCommand mySqlCommand = new SqlCommand("SELECT i_title_id from dbo.t_game_config", _conn);
                try
                {
                    myDataReader = mySqlCommand.ExecuteReader();
                    // Always call Read before accessing data.
                    while (myDataReader.Read())
                    {
                        uint titleId = (uint)myDataReader.GetInt32(0);
                        if (!filter || (titleId & 0xFFFF0000) > 0)
                        {
                            titleList.Add(titleId);
                        }
                    }
                }
                finally
                {
                    // Always call Close when done reading.
                    if (myDataReader != null)
                        myDataReader.Close();
                }
                if (titleList.Count > 0)
                {
                    return (uint[])titleList.ToArray(System.Type.GetType("System.UInt32"));
                }
                else
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Gets the Live Title Config (LTC) data for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>A LiveTitleConfigRow object that will contain the Live Title Config data</returns>
        public LiveTitleConfigRow GetLiveTitleConfig(uint titleId)
        {
            LiveTitleConfigRow liveTitleConfig = null;
            lock (_conn)
            {
                SqlDataReader reader = null;
                SqlCommand command = null;
                SqlParameter param = null;

                try
                {
                    command = _conn.CreateCommand();
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "p_live_title_config_get";
                    
                    param = new SqlParameter();
                    param.ParameterName = "@i_title_id";
                    param.Direction = ParameterDirection.Input;
                    param.DbType = DbType.Int32;
                    param.Value = (int)titleId;
                    command.Parameters.Add(param);

                    reader = command.ExecuteReader();
                    if (reader.HasRows)
                    {
                        // The p_live_title_config_Get SP doesn't return the Title ID in the result set
                        int changedOrdinal = reader.GetOrdinal("dt_changed");
                        int xmlTitleCOnfigOrdinal = reader.GetOrdinal("xml_title_config");

                        if (reader.Read())
                        {
                            liveTitleConfig = new LiveTitleConfigRow();
                            liveTitleConfig.TitleId = titleId;
                            liveTitleConfig.Changed = reader.GetDateTime(changedOrdinal);
                            liveTitleConfig.XmlTitleConfig = reader.GetString(xmlTitleCOnfigOrdinal);
                        }
                    }
                }
                finally
                {
                    if (null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                }
            }

            return liveTitleConfig;
        }

        /// <summary>
        /// Sets the delete delay in seconds for a particular Match title ID.
        /// Note: this method does NOT call xmgmt cmd to reload title IDs on Match servers.
        /// </summary>
        /// <param name="titleId"></param>
        /// <param name="seconds"></param>
        public void SetMatchTitleDeleteDelay(uint titleId, int seconds)
        {
            lock (_conn)
            {
                SqlCommand command = _conn.CreateCommand();
                command.CommandText = "UPDATE t_match_titles SET i_delete_delay_seconds = " + seconds.ToString() +
                    " WHERE i_title_id = 0x" + titleId.ToString("X");
                int rowsAffected = command.ExecuteNonQuery();
                if (rowsAffected != 1)
                {
                    throw new UnexpectedTestResultException("Failed to update delete delay secs for title id " + 
                        titleId.ToString("X"));
                }
            }
        }

        /// <summary>
        /// Sets the delete delay in seconds for a particular Match title ID.
        /// Note: this method does NOT call xmgmt cmd to reload title IDs on Match servers.
        /// </summary>
        /// <param name="titleId"></param>
        /// <param name="seconds"></param>
        public void SetMatchTitleRevokeCrossPlatform(uint titleId, int? setting)
        {
            lock (_conn)
            {
                SqlCommand command = _conn.CreateCommand();
                string value = GetStringValueOrNULL(setting);
                command.CommandText = "UPDATE t_match_titles SET ti_revoke_cross_platform = " + value +
                    " WHERE i_title_id = 0x" + titleId.ToString("X");
                int rowsAffected = command.ExecuteNonQuery();
                if (rowsAffected != 1)
                {
                    throw new UnexpectedTestResultException("Failed to update revoke cross platform for title id " +
                        titleId.ToString("X"));
                }
            }
        }

        private MatchTitle ReadMatchTitle(SqlDataReader reader)
        {
            MatchTitle matchTitle = new MatchTitle();
            matchTitle.TitleId = reader.GetInt32(reader.GetOrdinal("i_title_id"));
            matchTitle.SessionExpiration = reader.GetInt32(reader.GetOrdinal("i_session_expiration"));
            if (!reader.IsDBNull(reader.GetOrdinal("i_force_xenon_behavior")))
            {
                matchTitle.ForceXenonBehavior = reader.GetInt32(reader.GetOrdinal("i_force_xenon_behavior"));
            }
            else
            {
                matchTitle.ForceXenonBehavior = null;
            }
            matchTitle.DbList = reader.GetString(reader.GetOrdinal("vc_db_list"));
            matchTitle.DeleteDelaySeconds = reader.GetInt32(reader.GetOrdinal("i_delete_delay_seconds"));
            if (!reader.IsDBNull(reader.GetOrdinal("ti_revoke_cross_platform")))
            {
                matchTitle.RevokeCrossPlatform = reader.GetByte(reader.GetOrdinal("ti_revoke_cross_platform"));
            }
            else
            {
                matchTitle.RevokeCrossPlatform = null;
            }
            return matchTitle;
        }

        public MatchTitle GetMatchTitle(uint titleId)
        {
            MatchTitle matchTitle = null;
            lock (_conn)
            {
                SqlDataReader reader = null;
                try
                {
                    SqlCommand command = _conn.CreateCommand();
                    command.CommandText = "SELECT * FROM t_match_titles WHERE i_title_id = 0x" + 
                        titleId.ToString("X");
                    reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        matchTitle = ReadMatchTitle(reader);
                    }
                }
                finally
                {
                    if (reader != null && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                }
            }
            return matchTitle;
        }

        public List<MatchTitle> GetMatchTitles()
        {
            List<MatchTitle> matchTitles = new List<MatchTitle>();
            lock (_conn)
            {
                SqlDataReader reader = null;
                try
                {
                    SqlCommand command = _conn.CreateCommand();
                    command.CommandText = "SELECT * FROM t_match_titles";

                    reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        matchTitles.Add(ReadMatchTitle(reader));
                    }
                }
                finally
                {
                    if (reader != null && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                }
            }
            return matchTitles;
        }

        private string GetStringValueOrNULL(object x)
        {
            if (x == null)
            {
                return "NULL";
            }
            return x.ToString();
        }

        public void UpdateMatchTitle(MatchTitle matchTitle)
        {
            const string UPDATE_TEMPLATE = @"UPDATE t_match_titles
SET i_session_expiration = __SessionExpiration__,
i_force_xenon_behavior = __ForceXenonBehavior__,
vc_db_list = '__DbList__',
i_delete_delay_seconds = __DeleteDelaySeconds__,
ti_revoke_cross_platform = __RevokeCrossPlatform__
WHERE i_title_id = 0x__TitleId__";

            StringBuilder updateCmdSb = new StringBuilder(UPDATE_TEMPLATE);
            updateCmdSb.Replace("__SessionExpiration__", matchTitle.SessionExpiration.ToString());
            updateCmdSb.Replace("__ForceXenonBehavior__", GetStringValueOrNULL(matchTitle.ForceXenonBehavior));
            updateCmdSb.Replace("__DbList__", matchTitle.DbList);
            updateCmdSb.Replace("__DeleteDelaySeconds__", GetStringValueOrNULL(matchTitle.DeleteDelaySeconds));
            updateCmdSb.Replace("__RevokeCrossPlatform__", GetStringValueOrNULL(matchTitle.RevokeCrossPlatform));
            updateCmdSb.Replace("__TitleId__", matchTitle.TitleId.ToString("X"));

            lock (_conn)
            {
                SqlCommand command = _conn.CreateCommand();
                command.CommandText = updateCmdSb.ToString();
                int rowsAffected = command.ExecuteNonQuery();
                if (rowsAffected != 1)
                {
                    throw new Exception("UpdateMatchTitle: rowsAffected != 1; rowsAffected == " + rowsAffected);
                }
            }
        }

        /// <summary>
        /// Returns all title strings from the t_stringsvr_strings table for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>
        /// A collection of StringServerString objects representing each title string.
        /// </returns>
        public StringServerStrings GetTitleStrings(uint titleId)
        {
            StringServerStrings titleStrings = new StringServerStrings();

            lock (_conn)
            {
                SqlDataReader reader = null;
                SqlCommand command = null;
                
                try
                {
                    command = _conn.CreateCommand();
                    command.CommandText = "SELECT * FROM t_stringsvr_strings WHERE i_title_id=0x" +
                        titleId.ToString("x") + " AND i_string_id=0";

                    reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        StringServerString titleString = new StringServerString();
                        titleString.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        titleString.StringId = reader.GetInt32(reader.GetOrdinal("i_string_id"));
                        titleString.Locale = reader.GetString(reader.GetOrdinal("vc_locale"));
                        titleString.Changed = reader.GetDateTime(reader.GetOrdinal("dt_modified"));
                        titleString.Expires = reader.GetDateTime(reader.GetOrdinal("dt_expire"));
                        titleString.Value = reader.GetString(reader.GetOrdinal("nvc_text"));
                        titleStrings.Add(titleString);
                    }
                }
                finally
                {
                    if (reader != null && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                }
            }

            return titleStrings;
        }

        /// <summary>
        /// Returns all strings in the t_stringsvr_strings table for a specified StringID
        /// </summary>
        /// <param name="stringID">ID of the strings to be returned</param>
        /// <returns>A collection of StringServerString objects representing each title string.</returns>
        /// <remarks>This method returns all strings for a specified StringID that are in t_stringsvr_strings
        /// without regard to the titleID assigned to the string
        /// </remarks>
        public StringServerStrings GetStringsByID(uint stringID)
        {
            StringServerStrings titleStrings = new StringServerStrings();

            lock (_conn)
            {
                SqlDataReader reader = null;
                SqlCommand command = null;
                
                try
                {
                    command = _conn.CreateCommand();
                    command.CommandText = String.Format("SELECT * FROM t_stringsvr_strings WHERE i_string_id={0}", stringID);

                    reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        StringServerString titleString = new StringServerString();
                        titleString.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        titleString.StringId = reader.GetInt32(reader.GetOrdinal("i_string_id"));
                        titleString.Locale = reader.GetString(reader.GetOrdinal("vc_locale"));
                        titleString.Changed = reader.GetDateTime(reader.GetOrdinal("dt_modified"));
                        titleString.Expires = reader.GetDateTime(reader.GetOrdinal("dt_expire"));
                        titleString.Value = reader.GetString(reader.GetOrdinal("nvc_text"));
                        titleStrings.Add(titleString);
                    }
                }
                finally
                {
                    if (reader != null && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                }
            }

            return titleStrings;
        }

        /// <summary>
        /// Retrieves the leaderboard definitions for a specified Title ID
        /// </summary>
        /// <param name="titleId">Title Id</param>
        /// <returns>A collection of Leaderboard objects.</returns>
        public LeaderboardCollection GetLeaderboards(uint titleId)
        {
            return GetLeaderboardsOrTemplates(titleId, false);
        }

        /// <summary>
        /// Retrieves the Competition Template definitions for the specified Title Id
        /// </summary>
        /// <param name="titleId">Xbox1 Title Id</param>
        /// <returns>
        /// A collection of Leaderboard objects with the IsCompetitionTemplate member set to true.
        /// </returns>
        public LeaderboardCollection GetCompetitionTemplates(uint titleId)
        {
            return GetLeaderboardsOrTemplates(titleId, true);
        }

        /// <summary>
        /// Retrieves either leaderboard definitions or competition template definitions for
        /// the given title id.
        /// </summary>
        /// <param name="titleId">Title Id</param>
        /// <param name="isTemplate">Flag indicating whether to retrieve leaderboards or competition templates</param>
        /// <returns>A collection of Leaderboard objects</returns>
        private LeaderboardCollection GetLeaderboardsOrTemplates(uint titleId, bool isTemplate)
        {
            LeaderboardCollection lbs = new LeaderboardCollection();

            lock(_conn)
            {
                SqlDataReader reader = null;
                SqlCommand command = null;
                string idColName;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.Text;
                if (isTemplate)
                {
                    command.CommandText = "SELECT * FROM t_stats_competition_templates WHERE i_title_id=0x" + titleId.ToString("x8");
                    idColName = "i_comp_templ_id";
                }
                else
                {
                    command.CommandText = "SELECT * FROM t_stats_leaderboards WHERE i_title_id=0x" + titleId.ToString("x8");
                    idColName = "i_lb_id";
                }

                reader = command.ExecuteReader();
                try
                {
                    while (reader.Read())
                    {
                        Leaderboard lb = new Leaderboard();
                        lb.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        lb.LeaderboardId = reader.GetInt32(reader.GetOrdinal(idColName));
                        lb.ResetType = reader.GetInt32(reader.GetOrdinal("i_reset_type"));
                        lb.Top100 = Convert.ToBoolean(reader.GetByte(reader.GetOrdinal("ti_top_100")));
                        lb.IsTeamLb = Convert.ToBoolean(reader.GetByte(reader.GetOrdinal("ti_is_team_lb")));
                        lb.RequiresArbitration = Convert.ToBoolean(reader.GetByte(reader.GetOrdinal("ti_req_arb")));
                        lb.DecayDays = reader.GetInt32(reader.GetOrdinal("i_decay_days"));
                        lb.EloBase = reader.GetString(reader.GetOrdinal("c_Elo_E"));
                        lb.EloK = reader.GetInt32(reader.GetOrdinal("i_Elo_K"));
                        lb.EloNew = reader.GetInt32(reader.GetOrdinal("i_Elo_New"));
                        lb.EloCTable = reader.GetString(reader.GetOrdinal("vc_Elo_C_table"));
                        lb.AttachCount = reader.GetInt32(reader.GetOrdinal("i_attach_count"));
                        lb.MaxAttachSize = reader.GetInt32(reader.GetOrdinal("i_max_attach_size"));
                        lb.LastReset = isTemplate ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("dt_last_reset"));
                        lb.IsCompetitionTemplate = isTemplate;
                        lbs.Add(lb);
                    }
                }
                finally
                {
                    if (reader != null)
                    {
                        reader.Close();
                    }
                }
            }

            return lbs;
        }

        public void PropSgScript(string scriptName, string script, byte[] binaryBlob)
        {
            PropSgScript(scriptName, true, script, binaryBlob, true, true);
        }
        public void PropSgScript(string scriptName, string script, byte[] binaryBlob, bool kick, bool timeout)
        {
            PropSgScript(scriptName, true, script, binaryBlob, kick, timeout);
        }
        public void PropSgScript(string scriptName, bool enabled, string script, byte[] binaryBlob, bool kick, bool timeout)
        {
            if (scriptName == null || scriptName == "")
                throw new Exception("scriptName must not be null");

            // Delete it first just to be safe
            RemoveSgScript(scriptName);

            SqlCommand cmd = new SqlCommand();
            cmd.Connection = _conn;
            cmd.CommandType = CommandType.Text;
            cmd.CommandText = 
                "INSERT INTO dbo.t_sg_scripts (vc_script_name, ti_enabled, txt_script, im_blob, ti_chal_kick_enabled, ti_chal_timeout_enabled) \n" +
                "VALUES (@vc_script_name, " + (enabled ? 1 : 0) + ", @txt_script, @im_blob, " + (kick ? 1 : 0) + ", " + (timeout ? 1 : 0) + ")";
            cmd.Parameters.Add("@vc_script_name", SqlDbType.NVarChar).Value = scriptName;
            cmd.Parameters.Add("@txt_script", SqlDbType.Text).Value = script == null ? (object)DBNull.Value : (object)script;
            cmd.Parameters.Add("@im_blob", SqlDbType.Image).Value = binaryBlob == null ? (object)DBNull.Value : (object)binaryBlob;

            int rows = cmd.ExecuteNonQuery();
        }

        public bool RemoveSgScript(string scriptName)
        {
            if (scriptName == null || scriptName == "")
                throw new Exception("scriptName must not be null");

            SqlCommand cmd = new SqlCommand();
            cmd.Connection = _conn;
            cmd.CommandType = CommandType.Text;
            cmd.CommandText = 
                "DELETE dbo.t_sg_scripts \n" +
                "WHERE vc_script_name = @vc_script_name";
            cmd.Parameters.Add("@vc_script_name", SqlDbType.NVarChar).Value = scriptName;

            int rows = cmd.ExecuteNonQuery();

            return rows > 0;
        }
    }
}
