/* Wrapper for XMatch database */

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
using System.Xml;

namespace ServerTestFramework.Database
{
	/// <summary>
	/// Wrapper for talking to XMatch.
	/// </summary>
	public class XMatch
	{
		private SqlConnection _conn;
		private string _serverName;

		public XMatch()
		{
		}
  
        /// <summary>
        /// Connects to XMatch server taking an array
        /// Only connects to the first server in the array
        /// </summary>
        /// <param name="serverNames">Array of XMatch server names</param>
        public void ConnectToServer(string []serverNames)
        {
            ConnectToServer(serverNames[0]);
        }

        /// <summary>
        /// Connects to the Xmatch Database
        /// </summary>
        /// <param name="serverName">Name of XMatch server</param>
        public void ConnectToServer(string serverName)
        {
            try 
            {
                _serverName=serverName;
                _conn = new SqlConnection("server="+_serverName+";database=xmatch;Integrated Security=SSPI"); 
                _conn.Open();
            } 
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }
        }

        /// <summary>
        /// Closes the connection to XMatch
        /// </summary>
        public void Close()
        {
            lock(_conn)
            {
                // m_SqlConnection could be null
                if (_conn!=null && _conn.State!=ConnectionState.Closed)
                {
                    try
                    {
                        _conn.Close();
                    }
                    catch
                    {
                        // do nothing
                    }
                    _conn=null;
                }
            }
        }

        /// <summary>
        /// Removes the match tables and procs for specified TitleID
        /// Reverses the changes that LiveMatch does to make it 'clean' for running LiveMatch again.
        /// There is a stored proc in NPDB that does the same thing p_match_title_delete
        /// Works for both Xbox and Xenon
        /// </summary>
        /// <param name="titleId">TitleID to remove match tables</param>
        public void ClearMatchConfiguration(uint titleID)
        {
            NpdbUtility npdb = new NpdbUtility();
            npdb.ConnectToServer();

            // Check the LTC to see if this is an xbox or xenon title...
            XmlDocument xmlDoc = new XmlDocument();

            LiveTitleConfigRow titleConfigRow = npdb.GetLiveTitleConfig(titleID);
            if (titleConfigRow == null)
            {
                throw new Exception("Live title config not found for title ID 0x" + titleID.ToString("X08"));
            }

            xmlDoc.LoadXml(titleConfigRow.XmlTitleConfig);
            XmlNamespaceManager nsmgr = new XmlNamespaceManager(xmlDoc.NameTable);
            nsmgr.AddNamespace("xl", "http://www.xboxlive.com/livetitleconfig");

            string generation = xmlDoc.SelectSingleNode("//xl:TitleGeneration",nsmgr).InnerText;
            
            // Check for tables and if there are any drop them...
            string tableNames;
            if (generation == "Xbox")
            {
                tableNames = GetXboxMatchTables(titleID).Trim();
            }
            else
            {
                tableNames= GetMatchTables(titleID).Trim();
            }
            if (tableNames != "")
            {
                // Drop Tables...
                string[] tables = GetMatchTables(titleID).Split(',');
                foreach( string table in tables )
                {
                    IssueCommand(String.Format("DROP TABLE {0:x}", table));
                }
            }

            string procs;
            // Drop Procs...
            if (generation == "Xbox")
            {
                procs = GetXboxStoredProcs(titleID).Trim();
            }
            else
            {
                procs = GetStoredProcs(titleID).Trim();
            }
            if (procs != "")
            {
                IssueCommand(String.Format("DROP PROCEDURE {0}", procs));
            }

            // Delete title from t_match_titles
            npdb.IssueCommand("DELETE FROM t_match_titles WHERE i_title_id = " + ((int)titleID).ToString());
            npdb.Close();
            npdb = null;
        }



        /// <summary>
        /// Gets a list of match tables from the XMatch Db
        /// </summary>
        /// <param name="titleID">Title ID to retrieve matches</param>
        /// <returns>Comma separated list of names</returns>
        public string GetMatchTables(uint titleID)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;
                StringBuilder tables = new StringBuilder();

                try
                {
                    string sql = String.Format("Select name from sysobjects where name like 't_match_sessions_0x{0:x}%' and type='U'", titleID);
                    ReadData(sql, out reader);
            
                    while (reader.Read())
                    {
                        if (tables.Length != 0)
                        {
                            tables.Append(",");
                        }
                        tables.Append(reader.GetString(0));
                
                    }
                }
                finally
                {
                    if(null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                    reader = null;
                }
                return tables.ToString();
            }
        }

        /// <summary>
        /// Gets a list of match tables from the XMatch Db
        /// </summary>
        /// <param name="titleID">Title ID to retrieve matches</param>
        /// <returns>Comma separated list of names</returns>
        public string GetXboxMatchTables(uint titleID)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;
                StringBuilder tables = new StringBuilder();

                try
                {
                    string sql;
                    sql = String.Format("Select name from sysobjects where name='t_match_sessions_{0}' and type='U'", (int)titleID);
                    ReadData(sql, out reader);
            
                    while (reader.Read())
                    {
                        if (tables.Length != 0)
                        {
                            tables.Append(",");
                        }
                        tables.Append(reader.GetString(0));
                
                    }
                }
                finally
                {
                    if(null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                    reader = null;
                }
                return tables.ToString();
            }
        }

        /// <summary>
        /// Return a single stored procedure's text.  This can be used to re-create the stored
        /// procedure.
        /// </summary>
        /// <param name="sprocName">Name of the stored procedure whose text is to be returned.</param>
        /// <returns>Text of the stored procedure.  This begins with a CREATE, and can be used to
        /// re-create the procedure.  Replacing CREATE with ALTER allows modifications in-place.</returns>
        public string GetStoredProc(string sprocName)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;
                string sprocResult = "";

                try
                {
                    string sql = "SELECT OBJECT_DEFINITION(object_id) FROM sys.procedures WHERE OBJECT_NAME(object_id) = '" +
                        sprocName + "'";
                    ReadData(sql, out reader);
            
                    if (reader.Read())
                    {
                        sprocResult = reader.GetString(0);
                    }
                }
                finally
                {
                    if(null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                    reader = null;
                }
                return sprocResult;
            }
        }

        /// <summary>
        /// Get a list of stored procedures in XMatch DB for Matches.
        /// </summary>
        /// <param name="titleID">Title of the matches to be returned</param>
        /// <returns>Comma separated string of match stored procs</returns>
        public string GetStoredProcs(uint titleID)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;
                StringBuilder procs = new StringBuilder();

                try
                {
                    string sql = String.Format(@"Select name from sysobjects where name like 'p_match_session_v2_0x{0:x}%' 
                                                OR name='p_match_session_0x{0:x}_deadxbox' and type='P'", titleID);
                    ReadData(sql, out reader);
            
                    while (reader.Read())
                    {
                        if (procs.Length != 0)
                        {
                            procs.Append(",");
                        }
                        procs.Append(reader.GetString(0));
                    }

                }
                finally
                {
                    if(null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                    reader = null;
                }
                return procs.ToString();
            }
        }

        /// <summary>
        /// Get a list of stored procedures in XMatch DB for Matches.
        /// </summary>
        /// <param name="titleID">Title of the matches to be returned</param>
        /// <returns>Comma separated string of match stored procs</returns>
        public string GetXboxStoredProcs(uint titleID)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;
                StringBuilder procs = new StringBuilder();

                try
                {
                    // Get searches...
                    string sql = String.Format(@"Select name from sysobjects where name like
                        'p_match_search_{0}%' OR name='p_match_session_delete_{0}' OR name='p_match_session_insert_{0}'
                        OR name='p_match_session_update_{0}' and type='P'", (int)titleID);
                    ReadData(sql, out reader);
            
                    while (reader.Read())
                    {
                        if (procs.Length != 0)
                        {
                            procs.Append(",");
                        }
                        procs.Append(reader.GetString(0));
                
                    }
                }
                finally
                {
                    if(null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                    reader = null;
                }
                return procs.ToString();
            }
        }

        /// <summary>
        /// Get a list of column names from a specified table
        /// </summary>
        /// <param name="TableName">Table name to retrieve</param>
        /// <returns>Comma separated list of column names</returns>
        public string GetTableColumns(string tableName)
        {
            lock(_conn)
            {
                SqlDataReader reader = null;
                StringBuilder fields = new StringBuilder();

                try
                {
                    string sql = String.Format("Select * from {0} where bi_session_id=null", tableName);
                    ReadData(sql, out reader);
                    
                    for (int i=0;i < reader.FieldCount; i++)
                    {
                        if (fields.Length != 0)
                        {
                            fields.Append(",");
                        }
                        fields.Append(reader.GetName(i));
                    }
                }
                finally
                {
                    if(null != reader && !reader.IsClosed)
                    {
                        reader.Close();
                    }
                    reader = null;
                }
                return fields.ToString();
            }
        }

        /// <summary>
        /// Executes a SQL Query and returns the single scalar value
        /// </summary>
        /// <param name="sql">SQL Query</param>
        /// <returns>Value of Query</returns>
        public object ExecuteScalar(string sql)
        {
            object value = null;

            try 
            {
                SqlCommand command = new SqlCommand(sql, _conn);
                value = command.ExecuteScalar();
            }
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }

            return value;
        }

        /// <summary>
        /// Allows you to run a command against XMatch
        /// </summary>
        /// <param name="sql">SQL command to execute</param>
        /// <returns>Number of rows affected.</returns>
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

        /// <summary>
        /// Allows you to pass a query to XMatch and get a data reader back.
        /// </summary>
        /// <param name="sql">SQL Query</param>
        /// <param name="reader">Data returned from query</param>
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
}
