/* Npdb wrapper class */

using System;
using System.Data;
using System.Data.SqlTypes;
using System.Data.SqlClient;
using System.Data.Common;
using System.Collections;
using System.Text;
using System.Runtime.InteropServices;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{

    public class WebdbTitleInformation
    {
        public UInt32   TitleId;
        public byte     ESRBRating;
        public Int32    ClusterId;
        public string   DefaultLocale;
        public DateTime Changed;
        public WebdbTitleNameCollection TitleNames;

        public override bool Equals(object obj)
        {
            if (obj is WebdbTitleInformation)
            {
                return
                    (
                    (obj as WebdbTitleInformation).TitleId == TitleId &&
                    (obj as WebdbTitleInformation).ESRBRating == ESRBRating &&
                    (obj as WebdbTitleInformation).ClusterId == ClusterId &&
                    (obj as WebdbTitleInformation).DefaultLocale == DefaultLocale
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
            return String.Format("TitleId[0x{0:x}] ESRBRating[{1}] ClusterId[{2}] DefaultLocale[{3}] Changed[{4}]",
                TitleId, ESRBRating, ClusterId, DefaultLocale, Changed);
        }
    }

    public class WebdbTitleName
    {
        public UInt32   TitleId;
        public string   Locale;
        public string   DisplayName;

        public override bool Equals(object obj)
        {
            if (obj is WebdbTitleName)
            {
                return
                    (
                    (obj as WebdbTitleName).TitleId == TitleId &&
                    (obj as WebdbTitleName).Locale == Locale &&
                    (obj as WebdbTitleName).DisplayName == DisplayName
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
            return String.Format("TitleId[0x{0:x}] Locale[{1}] DisplayName[{2}]",
                TitleId, Locale, DisplayName);
        }
    }

    public class WebdbTitleNameCollection : CollectionBase
    {
        public WebdbTitleName this[int index]
        {
            get { return List[index] as WebdbTitleName; }
            set { List[index] = value; }
        }

        public int Add(WebdbTitleName val)
        {
            return List.Add(val);
        }

        public bool Contains(WebdbTitleName val)
        {
            return List.Contains(val);
        }

        public void Remove(WebdbTitleName val)
        {
            List.Remove(val);
        }
    }

    public class WebdbLeaderboardName
    {
        public UInt32   TitleId;
        public Int32    LeaderboardId;
        public string   Locale;
        public string   DisplayName;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is WebdbLeaderboardName)
            {
                return
                    (
                    (obj as WebdbLeaderboardName).TitleId == TitleId &&
                    (obj as WebdbLeaderboardName).LeaderboardId == LeaderboardId &&
                    (obj as WebdbLeaderboardName).Locale == Locale &&
                    (obj as WebdbLeaderboardName).DisplayName == DisplayName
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
            return String.Format("TitleId[0x{0:x}] LeaderboardId[{1}] Locale[{2}] DisplayName[{3}] Changed[{4}]",
                TitleId, LeaderboardId, Locale, DisplayName, Changed);
        }
    }

    public class WebdbLeaderboardNameCollection : CollectionBase
    {
        public WebdbLeaderboardName this[int index]
        {
            get { return List[index] as WebdbLeaderboardName; }
            set { List[index] = value; }
        }

        public int Add(WebdbLeaderboardName val)
        {
            return List.Add(val);
        }

        public bool Contains(WebdbLeaderboardName val)
        {
            return List.Contains(val);
        }

        public void Remove(WebdbLeaderboardName val)
        {
            List.Remove(val);
        }
    }

    public class WebdbRawAttribute
    {
        public UInt32   TitleId;
        public Int32    LeaderboardId;
        public Int32    RawAttributeId;
        public bool     IsPuidAttribute;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is WebdbRawAttribute)
            {
                return
                    (
                    (obj as WebdbRawAttribute).TitleId == TitleId &&
                    (obj as WebdbRawAttribute).LeaderboardId == LeaderboardId &&
                    (obj as WebdbRawAttribute).RawAttributeId == RawAttributeId &&
                    (obj as WebdbRawAttribute).IsPuidAttribute == IsPuidAttribute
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
            return String.Format("TItleId[0x{0:x}] LeaderboardId[{1}] RawAttributeId[{2}] IsPuidAttribute[{3}] Changed[{4}]",
                TitleId, LeaderboardId, RawAttributeId, IsPuidAttribute, Changed);
        }
    }

    public class WebdbRawAttributeCollection : CollectionBase
    {
        public WebdbRawAttribute this[int index]
        {
            get { return List[index] as WebdbRawAttribute; }
            set { List[index] = value; }
        }

        public int Add(WebdbRawAttribute val)
        {
            return List.Add(val);
        }

        public bool Contains(WebdbRawAttribute val)
        {
            return List.Contains(val);
        }

        public void Remove(WebdbRawAttribute val)
        {
            List.Remove(val);
        }
    }

    public class WebdbFormattedAttribute
    {
        public UInt32   TitleId;
        public Int32    LeaderboardId;
        public string   FriendlyName;
        public Int32    Type;
        public string   Formula;
        public WebdbFormattedAttributeNameCollection Names;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is WebdbFormattedAttribute)
            {
                return
                    (
                    (obj as WebdbFormattedAttribute).TitleId == TitleId &&
                    (obj as WebdbFormattedAttribute).LeaderboardId == LeaderboardId &&
                    (obj as WebdbFormattedAttribute).FriendlyName == FriendlyName &&
                    (obj as WebdbFormattedAttribute).Type == Type &&
                    (obj as WebdbFormattedAttribute).Formula == Formula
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
            return String.Format("TitleId[0x{0:x}] LeaderboardId[{1}] FriendlyName[{2}] Type[{3}] Formula[{4}] Changed[{5}]",
                TitleId, LeaderboardId, FriendlyName, Type, Formula, Changed);
        }
    }

    public class WebdbFormattedAttributeCollection : CollectionBase
    {
        public WebdbFormattedAttribute this[int index]
        {
            get { return List[index] as WebdbFormattedAttribute; }
            set { List[index] = value; }
        }

        public int Add(WebdbFormattedAttribute val)
        {
            return List.Add(val);
        }

        public bool Contains(WebdbFormattedAttribute val)
        {
            return List.Contains(val);
        }

        public void Remove(WebdbFormattedAttribute val)
        {
            List.Remove(val);
        }
    }

    public class WebdbFormattedAttributeName
    {
        public UInt32   TitleId;
        public Int32    LeaderboardId;
        public string   FriendlyName;
        public string   Locale;
        public string   DisplayName;
        public DateTime Changed;

        public override bool Equals(object obj)
        {
            if (obj is WebdbFormattedAttributeName)
            {
                return
                    (
                    (obj as WebdbFormattedAttributeName).TitleId == TitleId &&
                    (obj as WebdbFormattedAttributeName).LeaderboardId == LeaderboardId &&
                    (obj as WebdbFormattedAttributeName).FriendlyName == FriendlyName &&
                    (obj as WebdbFormattedAttributeName).Locale == Locale &&
                    (obj as WebdbFormattedAttributeName).DisplayName == DisplayName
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
            return String.Format("TitleId[0x{0:x}] LeaderboardId[{1}] FriendlyName[{2}] Locale[{3}] DisplayName[{4}] Changed[{5}]",
                TitleId, LeaderboardId, FriendlyName, Locale, DisplayName, Changed);
        }
    }

    public class WebdbFormattedAttributeNameCollection : CollectionBase
    {
        public WebdbFormattedAttributeName this[int index]
        {
            get { return List[index] as WebdbFormattedAttributeName; }
            set { List[index] = value; }
        }

        public int Add(WebdbFormattedAttributeName val)
        {
            return List.Add(val);
        }

        public bool Contains(WebdbFormattedAttributeName val)
        {
            return List.Contains(val);
        }

        public void Remove(WebdbFormattedAttributeName val)
        {
            List.Remove(val);
        }
    }

    public class WebdbLeaderboard
    {
        public UInt32   TitleId;
        public Int32    LeaderboardId;
        public byte     ResetType;
        public Int32    EntriesPerCacheLine;
        public Int32    ExpirationSeconds;
        public Int32    LeaderboardType;
        public bool     DontList;
        public DateTime Changed;
        public WebdbLeaderboardNameCollection Names;
        public WebdbRawAttributeCollection RawAttributes;
        public WebdbFormattedAttributeCollection FormattedAttributes;
    }

    public class WebdbLeaderboardCollection : CollectionBase
    {
        public WebdbLeaderboard this[int index]
        {
            get { return List[index] as WebdbLeaderboard; }
            set { List[index] = value; }
        }

        public int Add(WebdbLeaderboard val)
        {
            return List.Add(val);
        }

        public bool Contains(WebdbLeaderboard val)
        {
            return List.Contains(val);
        }

        public void Remove(WebdbLeaderboard val)
        {
            List.Remove(val);
        }
    }

    /// <summary>
    /// This is a wrapper class for talking to the WebDB.
    /// </summary>
    [ComVisible(false)]
    public class Webdb: IDisposable
    {
        SqlConnection _conn;
        string _serverName;

        public Webdb()
        {
        }

        public void ConnectToServer(string []serverNames)
        {
            ConnectToServer(serverNames[0]);
        }

        public void ConnectToServer(string serverName)
        {
            try 
            {
                _serverName=serverName;
                _conn = new SqlConnection("server="+_serverName+";database=webdb;Integrated Security=SSPI"); 
                _conn.Open();
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }
        }

        public void ConnectToServer()
        {
            ConnectToServer(xonline.common.config.Config.GetServerListByInterface(xonline.common.config.Interface.webdb)[0]);
        }

        public void Close()
        {
            lock(_conn)
            {
                // m_SqlConnection could be null
                if (_conn!=null && _conn.State!=ConnectionState.Closed)
                {
                    _conn.Close();
                    _conn=null;
                }
            }
        }

        public void Dispose()
        {
            Close();
        }

        public SqlDataReader GetTitles()
        {
            lock(_conn)
            {
                SqlDataReader reader = null;

                string sql = @"select ti.i_title_id, tni.vc_display_name 
from t_title_info as ti 
    inner join t_title_name_info as tni on tni.i_title_id=ti.i_title_id and tni.vc_locale_id=ti.vc_default_locale
order by tni.vc_display_name";

                ReadData(sql, out reader);
                return reader;
            }
        }

        /// <summary>
        /// Retrieves the title information from the WebDB, including localized title names.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>A WebdbTitleInformation object describing the title in WebDB.</returns>
        public WebdbTitleInformation GetTitleInformation(uint titleId)
        {
            WebdbTitleInformation ti = null;

            lock(_conn)
            {
                SqlDataReader reader = null;
                SqlCommand command = null;
                SqlParameter param = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "p_webdb_tmr_get_title_info";

                param = new SqlParameter();
                param.ParameterName = "@i_title_id";
                param.DbType = DbType.Int32;
                param.Direction = ParameterDirection.Input;
                param.Value = (int)titleId;
                command.Parameters.Add(param);

                reader = command.ExecuteReader();
                try
                {
                    if (reader.Read())
                    {
                        ti = new WebdbTitleInformation();
                        ti.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        ti.ESRBRating = reader.GetByte(reader.GetOrdinal("ti_esrb_rating"));
                        ti.ClusterId = reader.GetInt32(reader.GetOrdinal("i_cluster_id"));
                        ti.DefaultLocale = reader.GetString(reader.GetOrdinal("vc_default_locale"));
                        ti.Changed = reader.GetDateTime(reader.GetOrdinal("dt_Change_datetime"));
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

            // Get all the localized title strings for this title
            if (ti != null)
            {
                ti.TitleNames = GetTitleNames(titleId);
            }

            return ti;
        }

        /// <summary>
        /// Retrieves all the localized title names for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>A collection of WebdbTitleName objects. Null if none exist.</returns>
        public WebdbTitleNameCollection GetTitleNames(uint titleId)
        {
            WebdbTitleNameCollection names = new WebdbTitleNameCollection();

            lock(_conn)
            {
                SqlCommand command = null;
                SqlDataReader reader = null;
                SqlParameter param = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "p_webdb_tmr_get_title_name_info";

                param = new SqlParameter();
                param.ParameterName = "@i_title_id";
                param.DbType = DbType.Int32;
                param.Direction = ParameterDirection.Input;
                param.Value = (int)titleId;
                command.Parameters.Add(param);

                reader = command.ExecuteReader();
                try
                {
                    while (reader.Read())
                    {
                        WebdbTitleName name = new WebdbTitleName();
                        name.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        name.Locale = reader.GetString(reader.GetOrdinal("vc_locale_id"));
                        name.DisplayName = reader.GetString(reader.GetOrdinal("vc_display_name"));
                        names.Add(name);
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

            return names;
        }

        /// <summary>
        /// Retrieves the leaderboard data for the specified title, including all localized names, raw attributes
        /// and formatted attributes.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>A collection of WebdbLeaderboard objects. Null is none exist.</returns>
        public WebdbLeaderboardCollection GetLeaderboards(uint titleId)
        {
            WebdbLeaderboardCollection lbs = new WebdbLeaderboardCollection();

            lock(_conn)
            {
                SqlCommand command = null;
                SqlDataReader reader = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.Text;
                command.CommandText = "SELECT * FROM t_leaderboard_info WHERE i_title_id = 0x" + titleId.ToString("x8");

                reader = command.ExecuteReader();
                try
                {
                    while (reader.Read())
                    {
                        WebdbLeaderboard lb = new WebdbLeaderboard();
                        lb.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        lb.LeaderboardId = reader.GetInt32(reader.GetOrdinal("i_lb_id"));
                        lb.ResetType = reader.GetByte(reader.GetOrdinal("ti_reset_type"));
                        lb.EntriesPerCacheLine = reader.GetInt32(reader.GetOrdinal("i_entries_per_cache_line"));
                        lb.ExpirationSeconds = reader.GetInt32(reader.GetOrdinal("i_expiration_seconds"));
                        lb.LeaderboardType = reader.GetInt32(reader.GetOrdinal("i_lb_type"));
                        lb.DontList = Convert.ToBoolean(reader.GetByte(reader.GetOrdinal("ti_dont_list")));
                        lb.Changed = reader.GetDateTime(reader.GetOrdinal("dt_Change_datetime"));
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

            // We need to do this down here because each of these methods uses the lock() mechanism.
            if (lbs != null)
            {
                foreach (WebdbLeaderboard lb in lbs)
                {
                    lb.Names = GetLeaderboardNames(lb.TitleId, lb.LeaderboardId);
                    lb.RawAttributes = GetLeaderboardRawAttributes(lb.TitleId, lb.LeaderboardId);
                    lb.FormattedAttributes = GetLeaderboardFormattedAttributes(lb.TitleId, lb.LeaderboardId);
                }
            }

            return lbs;
        }

        /// <summary>
        /// Retrieves the localized names for the specified title and leaderboard.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="leaderboardId">Leaderboard ID</param>
        /// <returns>A collection of WebdbLeaderboardName objects. Null if none exist.</returns>
        public WebdbLeaderboardNameCollection GetLeaderboardNames(uint titleId, int leaderboardId)
        {
            WebdbLeaderboardNameCollection names = new WebdbLeaderboardNameCollection();

            lock(_conn)
            {
                SqlCommand command = null;
                SqlDataReader reader = null;
                SqlParameter param = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "p_webdb_tmr_get_lb_name_info";

                param = new SqlParameter();
                param.ParameterName = "@i_title_id";
                param.DbType = DbType.Int32;
                param.Direction = ParameterDirection.Input;
                param.Value = (int)titleId;
                command.Parameters.Add(param);

                param = new SqlParameter();
                param.ParameterName = "@i_lb_id";
                param.DbType = DbType.Int32;
                param.Direction = ParameterDirection.Input;
                param.Value = leaderboardId;
                command.Parameters.Add(param);

                reader = command.ExecuteReader();
                try
                {
                    while (reader.Read())
                    {
                        WebdbLeaderboardName name = new WebdbLeaderboardName();
                        name.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        name.LeaderboardId = reader.GetInt32(reader.GetOrdinal("i_lb_id"));
                        name.Locale = reader.GetString(reader.GetOrdinal("vc_locale_id"));
                        name.DisplayName = reader.GetString(reader.GetOrdinal("vc_display_name"));
                        name.Changed = reader.GetDateTime(reader.GetOrdinal("dt_Change_datetime"));
                        names.Add(name);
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

            return names;
        }

        /// <summary>
        /// Retrieves the raw attributes for the specified leaderboard
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="leaderboardId">Leaderboard ID</param>
        /// <returns>A collection of WebdbRawAttributes object. Null if none exist.</returns>
        public WebdbRawAttributeCollection GetLeaderboardRawAttributes(uint titleId, int leaderboardId)
        {
            WebdbRawAttributeCollection attrs = new WebdbRawAttributeCollection();

            lock(_conn)
            {
                SqlCommand command = null;
                SqlDataReader reader = null;
                SqlParameter param = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "p_webdb_tmr_get_raw_attribute_info";

                param = new SqlParameter();
                param.ParameterName = "@i_title_id";
                param.DbType = DbType.Int32;
                param.Direction = ParameterDirection.Input;
                param.Value = (int)titleId;
                command.Parameters.Add(param);

                param = new SqlParameter();
                param.ParameterName = "@i_lb_id";
                param.DbType = DbType.Int32;
                param.Direction = ParameterDirection.Input;
                param.Value = leaderboardId;
                command.Parameters.Add(param);

                reader = command.ExecuteReader();
                try
                {
                    while (reader.Read())
                    {
                        WebdbRawAttribute attr = new WebdbRawAttribute();
                        attr.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        attr.LeaderboardId = reader.GetInt32(reader.GetOrdinal("i_lb_id"));
                        attr.RawAttributeId = reader.GetInt32(reader.GetOrdinal("i_raw_attribute_id"));
                        attr.IsPuidAttribute = Convert.ToBoolean(reader.GetByte(reader.GetOrdinal("ti_puid_attribute")));
                        attr.Changed = reader.GetDateTime(reader.GetOrdinal("dt_Change_datetime"));
                        attrs.Add(attr);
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

            return attrs;
        }

        /// <summary>
        /// Retrieves the formatted attributes for the specified leaderboard, including the localized
        /// formatted attribute names.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="leaderboardId">Leaderboard ID</param>
        /// <returns>A collection of WebdbFormattedAttribute objects. Null if none exist.</returns>
        public WebdbFormattedAttributeCollection GetLeaderboardFormattedAttributes(uint titleId, int leaderboardId)
        {
            WebdbFormattedAttributeCollection attrs = new WebdbFormattedAttributeCollection();

            lock(_conn)
            {
                SqlCommand command = null;
                SqlDataReader reader = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.Text;
                command.CommandText = "SELECT * FROM t_leaderboard_formatted_attribute_info WHERE i_title_id = 0x" + titleId.ToString("x8") +
                    " AND i_lb_id = " + leaderboardId.ToString();

                reader = command.ExecuteReader();
                try
                {
                    if (reader.HasRows)
                    {
                        attrs = new WebdbFormattedAttributeCollection();
                        while (reader.Read())
                        {
                            WebdbFormattedAttribute attr = new WebdbFormattedAttribute();
                            attr.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                            attr.LeaderboardId = reader.GetInt32(reader.GetOrdinal("i_lb_id"));
                            attr.FriendlyName = reader.GetString(reader.GetOrdinal("vc_name"));
                            attr.Type = reader.GetInt32(reader.GetOrdinal("i_type"));
                            attr.Formula = reader.GetString(reader.GetOrdinal("vc_formula"));
                            attr.Changed = reader.GetDateTime(reader.GetOrdinal("dt_Change_datetime"));
                            attrs.Add(attr);
                        }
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

            foreach (WebdbFormattedAttribute attr in attrs)
            {
                attr.Names = GetLeaderboardFormattedAttributeNames(attr.TitleId, attr.LeaderboardId, attr.FriendlyName);
            }

            return attrs;
        }

        /// <summary>
        /// Retrieves the localized names for a formatted attribute on the specified leaderboard.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="leaderboardId">Leaderboard ID</param>
        /// <param name="friendlyName">Friendly name of the formatted attribute</param>
        /// <returns>A collection of WebdbFormattedAttributeName objects. Null if none exist.</returns>
        public WebdbFormattedAttributeNameCollection GetLeaderboardFormattedAttributeNames(uint titleId, int leaderboardId, string friendlyName)
        {
            WebdbFormattedAttributeNameCollection names = new WebdbFormattedAttributeNameCollection();

            lock(_conn)
            {
                SqlCommand command = null;
                SqlDataReader reader = null;
                SqlParameter param = null;

                command = _conn.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = "p_webdb_tmr_get_attribute_name_info";

                param = new SqlParameter();
                param.ParameterName = "@i_title_id";
                param.DbType = DbType.Int32;
                param.Direction = ParameterDirection.Input;
                param.Value = (int)titleId;
                command.Parameters.Add(param);

                param = new SqlParameter();
                param.ParameterName = "@i_lb_id";
                param.DbType = DbType.Int32;
                param.Direction = ParameterDirection.Input;
                param.Value = leaderboardId;
                command.Parameters.Add(param);

                param = new SqlParameter();
                param.ParameterName = "@vc_name";
                param.DbType = DbType.StringFixedLength;
                param.Size = 8;
                param.Direction = ParameterDirection.Input;
                param.Value = friendlyName;
                command.Parameters.Add(param);

                reader = command.ExecuteReader();
                try
                {
                    while (reader.Read())
                    {
                        WebdbFormattedAttributeName name = new WebdbFormattedAttributeName();
                        name.TitleId = (uint)reader.GetInt32(reader.GetOrdinal("i_title_id"));
                        name.LeaderboardId = reader.GetInt32(reader.GetOrdinal("i_lb_id"));
                        name.FriendlyName = reader.GetString(reader.GetOrdinal("vc_name"));
                        name.Locale = reader.GetString(reader.GetOrdinal("vc_locale_id"));
                        name.DisplayName = reader.GetString(reader.GetOrdinal("vc_display_name"));
                        name.Changed = reader.GetDateTime(reader.GetOrdinal("dt_Change_datetime"));
                        names.Add(name);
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

            return names;
        }

        public object ExecuteScalar(string sql)
        {
            object value = null;

            try 
            {
                SqlCommand command = new SqlCommand(sql, _conn);
                value = ExecuteScalar(command);
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }

            return value;
        }

        public object ExecuteScalar(SqlCommand cmd)
        {
            return cmd.ExecuteScalar();
        }

        public int IssueCommand(string sql)
        {
            int affected = 0;

            try 
            {
                SqlCommand command = new SqlCommand(sql, _conn);
                affected = command.ExecuteNonQuery();
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }

            return affected;
        }

        public void ReadData(string sql, out SqlDataReader reader)
        {
            try
            {
                SqlCommand command = new SqlCommand(sql, _conn);
                reader = command.ExecuteReader();

                if (reader == null)
                {
                    throw new DatabaseException(_conn, "Execute reader failed");
                }
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }
        }
    }

    /// <summary> This is a wrapper for the WebDB class, with static methods that can be directly called to get results. </summary>
    public class StaticWebDB
    {
        public static int ExecuteNonQuery(string query)
        {
            using (Webdb db=new Webdb())
            {
                db.ConnectToServer();
                return db.IssueCommand(query);
            }
        }

        public static object ExecuteScalar(string query)
        {
            using (Webdb db=new Webdb())
            {
                db.ConnectToServer();
                return db.ExecuteScalar(query);
            }
        }

        public static object ExecuteScalar(SqlCommand cmd)
        {
            using (Webdb db = new Webdb())
            {
                db.ConnectToServer();
                return db.ExecuteScalar(cmd);
            }
        }
    }
}
