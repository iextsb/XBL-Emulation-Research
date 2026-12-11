using System;
using System.Data;
using System.Data.SqlTypes;
using System.Data.SqlClient;
using System.Data.Common;
using System.Text;

namespace ServerTestFramework.Database
{
	/// <summary>
	/// Helper exception for database related errors
	/// </summary>
	public class DatabaseException : Exception
	{
		string _dbmsg;

		public override string Message
		{
			get
			{
				if(_dbmsg != null)
					return _dbmsg;
				else
					return base.Message;
			}
		}

		/// <summary>
		/// Construct a new database exception describing all of the errors
		/// </summary>
		/// <param name="conn">Database connection that threw the error</param>
		/// <param name="ex">Sql exception object to be described</param>
		public DatabaseException(SqlConnection conn, SqlException sqlex) : base()
		{
			StringBuilder msg = new StringBuilder(256);
			msg.Append("DatabaseException: ");
			msg.Append(sqlex.ToString());
			msg.Append(": ");
			msg.Append(conn.ConnectionString);
			msg.Append(": ");
			for (int i=0; i < sqlex.Errors.Count; i++)
			{
				msg.Append("Error: ");
				msg.Append(sqlex.Errors[i].ToString());
				msg.Append("\n");
			}
			_dbmsg = msg.ToString();
		}

		/// <summary>
		/// Construct a new database exception for the given connection.
		/// </summary>
		/// <param name="conn">Database connection that threw the error</param>
		/// <param name="message">Specific message to attach to the exception</param>
		public DatabaseException(SqlConnection conn, string message) : base()
		{
			StringBuilder msg = new StringBuilder(256);
			msg.Append("DatabaseException: ");
			msg.Append(conn.ConnectionString);
			msg.Append(": ");
			msg.Append(message);
			_dbmsg = msg.ToString();
		}
		
		/// <summary>
		/// Construct a new database exception.
		/// </summary>
		/// <param name="message">Specific message to attach to the exception</param>
		public DatabaseException(string message) : base(message)
		{
			_dbmsg = null;
		}
	}
}
