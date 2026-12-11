/* Wrapper for QueryDB database */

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
    /// Wrapper for talking to QueryDB.
    /// </summary>
    public class QueryDB
    {
        private SqlConnection _conn;
        private string _serverName;

        public QueryDB()
        {
        }
  
        /// <summary>
        /// Connects to QueryDB server taking an array
        /// Only connects to the first server in the array
        /// </summary>
        /// <param name="serverNames">Array of QueryDB server names</param>
        public void ConnectToServer(string []serverNames)
        {
            ConnectToServer(serverNames[0]);
        }

        /// <summary>
        /// Connects to the QueryDB Database
        /// </summary>
        /// <param name="serverName">Name of QueryDB server</param>
        public void ConnectToServer(string serverName)
        {
            try 
            {
                _serverName=serverName;
                _conn = new SqlConnection("server="+_serverName+";database=QueryDB;Integrated Security=SSPI"); 
                _conn.Open();
            } 
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }
        }

        /// <summary>
        /// Closes the connection to QueryDB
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
        /// Allows you to run a command against QueryDB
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
        /// Allows you to pass a query to QueryDB and get a data reader back.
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
