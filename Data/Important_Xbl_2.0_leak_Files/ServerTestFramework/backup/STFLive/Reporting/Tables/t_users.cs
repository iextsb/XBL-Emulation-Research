using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_users : ReportingTable
    {
        public static Report Log = new Report("T_users");

        public long _bi_user_puid;
        public byte _f_partner_opt_in;
        public string _vc_gamertag;
        public DateTime _dt_birthdate;
        public string _vc_billing_account_id;


        /// <summary>
        /// Constructors
        /// </summary>
        public  T_users()
        {
            _bi_user_puid = 0;
            _szTableName = "t_users";
        }

        public  T_users(long bi_user_puid, byte f_partner_opt_in, string vc_gamertag, DateTime dt_birthdate, string vc_billing_account_id)
        {
            _szTableName = "t_users";
            _bi_user_puid = bi_user_puid;
            _f_partner_opt_in = f_partner_opt_in;
            _vc_gamertag = vc_gamertag;
            _dt_birthdate = dt_birthdate;
            _vc_billing_account_id = vc_billing_account_id;
            
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public long AddOneRow(SqlConnection conn)
        {
            // Get current max user id in the table
            if(_bi_user_puid == 0)
            {
                try
                {
                    _bi_user_puid = GetMaxUserPUID(conn)+1;
                }
                catch(Exception e)
                {
                    if(e.Message.Contains("No data at t_users"))
                    {
                        _bi_user_puid = 0x0009F00000000000;
                    }
                    else
                    {
                        throw;
                    }
                }

                // Add a row
                AddOneRow(conn, _bi_user_puid);
            }
            else
            {
                SqlCommand Cmd = new SqlCommand();
                Cmd.Connection = conn;

                AddOneRow(Cmd);
            }
            
            return _bi_user_puid;
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd)
        {
            long biMachinePUID;
            
            // Add a row
            biMachinePUID = _bi_user_puid + 0x000F000000000000;

            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_users(bi_user_puid, bi_owner_puid, bi_machine_puid, ti_country_id, ti_created_account_type, ti_account_type, i_language_id, i_culture_id, f_partner_opt_in, vc_gamertag, dt_birthdate, vc_billing_account_id) ");
            Cmd.CommandText += string.Format("values({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, '{9}', '{10}', '{11}')", 
                                                                    _bi_user_puid,  _bi_user_puid, biMachinePUID, 103, 0, 0, 1, 1033, _f_partner_opt_in, _vc_gamertag, _dt_birthdate, _vc_billing_account_id);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid)
        {
            long biMachinePUID;
            
            // Add a row
            biMachinePUID = bi_user_puid + 0x000F000000000000;

            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  bi_user_puid);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long bi_user_puid)
        {
            long biMachinePUID;
            
            // Add a row
            biMachinePUID = bi_user_puid + 0x000F000000000000;

            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_users(bi_user_puid, bi_owner_puid, bi_machine_puid, ti_country_id, ti_created_account_type, ti_account_type, i_language_id, i_culture_id) ");
            Cmd.CommandText += string.Format("values({0}, {1}, {2}, 103, 0, 0, 1, 1033)", bi_user_puid,  bi_user_puid, biMachinePUID);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid, byte ti_created_account_type)
        {
            long biMachinePUID;
            
            // Add a row
            biMachinePUID = bi_user_puid + 0x000F000000000000;

            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  bi_user_puid, ti_created_account_type);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long bi_user_puid, byte ti_created_account_type)
        {
            long biMachinePUID;
            
            // Add a row
            biMachinePUID = bi_user_puid + 0x000F000000000000;

            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_users(bi_user_puid, bi_owner_puid, bi_machine_puid, ti_country_id, ti_created_account_type, ti_account_type, i_language_id, i_culture_id) ");
            Cmd.CommandText += string.Format("values({0}, {1}, {2}, 103, {3}, 0, 1, 1033)", bi_user_puid,  bi_user_puid, biMachinePUID, ti_created_account_type);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }


        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlConnection conn, long bi_user_puid, DateTime dt_birthdate, DateTime dt_created, int i_friend_list_len)
        {
            long biMachinePUID;
            
            // Add a row
            biMachinePUID = bi_user_puid + 0x000F000000000000;

            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow( Cmd,  bi_user_puid, dt_birthdate,  dt_created,  i_friend_list_len);
        }

        /// <summary>
        /// AddOneRow
        /// </summary>
        public void AddOneRow(SqlCommand Cmd, long bi_user_puid, DateTime dt_birthdate, DateTime dt_created, int i_friend_list_len)
        {
            long biMachinePUID;
            
            // Add a row
            biMachinePUID = bi_user_puid + 0x000F000000000000;

            Cmd.CommandType = CommandType.Text;

            Cmd.CommandText   = string.Format("insert into t_users(bi_user_puid, bi_owner_puid, bi_machine_puid, ti_country_id, ti_created_account_type, ti_account_type, i_language_id, i_culture_id, dt_birthdate,  dt_created,  i_friend_list_len) ");
            Cmd.CommandText += string.Format("values({0}, {1}, {2}, 103, 2, 0, 1, 1033, '{3}', '{4}',{5} )", bi_user_puid,  bi_user_puid, biMachinePUID,  dt_birthdate,  dt_created,  i_friend_list_len);  
	     Cmd.CommandTimeout = 300;
            Cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// AddMultipleRowsInTrans
        /// </summary>
        public void AddMultipleRowsInTrans(SqlConnection conn, long bi_user_puid, int iNum)
        {
            long biMachinePUID;

            SqlCommand Cmd = conn.CreateCommand();
            SqlTransaction transaction;

            transaction = conn.BeginTransaction("Transaction");

            Cmd.Connection = conn;
            Cmd.Transaction = transaction;

            for(int ii=0; ii<iNum; ii++)
            {
                // Add a row
                biMachinePUID = bi_user_puid + 0x000F000000000000;

                Cmd.CommandType = CommandType.Text;
                Cmd.CommandText   = string.Format("insert into t_users(bi_user_puid, bi_owner_puid, bi_machine_puid, ti_country_id, ti_created_account_type, ti_account_type, i_language_id, i_culture_id) ");
                Cmd.CommandText += string.Format("values({0}, {1}, {2}, 103, 0, 0, 1, 1033)", bi_user_puid,  bi_user_puid, biMachinePUID);  
	        Cmd.CommandTimeout = 300;
                Cmd.ExecuteNonQuery();

                bi_user_puid++;
            }

            transaction.Commit();

        }

        /// <summary>
        /// AddMultipleRowsInTrans
        /// </summary>
        public void UpdateMultipleRowsInTrans(SqlConnection conn, long bi_user_puid, int iNum)
        {
            SqlCommand Cmd = conn.CreateCommand();
            SqlTransaction transaction;

            transaction = conn.BeginTransaction("Transaction");

            Cmd.Connection = conn;
            Cmd.Transaction = transaction;

            for(int ii=0; ii<iNum; ii++)
            {
                // Update a row
                Cmd.CommandType = CommandType.Text;
                Cmd.CommandText   = string.Format("update  t_users set i_friend_list_ver = {0} where bi_user_puid = {1} ", iNum,  bi_user_puid);  
	        Cmd.CommandTimeout = 300;
                Cmd.ExecuteNonQuery();

                bi_user_puid = FindNextUserID(conn, bi_user_puid);
            }

            transaction.Commit();

        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlConnection conn, long bi_user_puid)
        {
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            UpdateOneRow( Cmd,  bi_user_puid);
        }

        /// <summary>
        /// UpdateOneRow
        /// This is a kind of meaningless update only to trigger update flag for replication
        /// </summary>
        public void UpdateOneRow(SqlCommand Cmd, long bi_user_puid)
        {
            Cmd.CommandType = CommandType.Text;

            // Get i_friend_list_ver
            int i_friend_list_ver;
            
            Cmd.CommandText = string.Format("select i_friend_list_ver from t_users where bi_user_puid  = {0} ",  bi_user_puid);  
            Object obj = Cmd.ExecuteScalar ();

            try
            {
                if(obj == null)
                {
                    Log.Warn("i_friend_list_ver is null for {0}.", bi_user_puid);
                    throw new Exception("i_friend_list_ver is null");
                }
                else
                    i_friend_list_ver = (int) obj ;

                // Update a row
                Cmd.CommandText   = string.Format("update  t_users set i_friend_list_ver = {0}, dt_Change_datetime = '{1}' where bi_user_puid = {2} ", i_friend_list_ver+1,  DateTime.UtcNow,  bi_user_puid);  
    	     Cmd.CommandTimeout = 300;
                Cmd.ExecuteNonQuery();
            }
            catch(Exception e)
            {
                if(e.Message.Contains("i_friend_list_ver is null"))
                {
                    ;
                }
                else
                {
                    throw;
                }
                
            }
            
        }

        /// <summary>
        /// GetContent
        /// </summary>
        public virtual SqlDataReader GetContent(SqlConnection Connection, long bi_user_puid)
        {
            SqlDataReader reader = GetContent( Connection,  bi_user_puid, "t_users");

            return reader;
        }        
        
        /// <summary>
        /// GetContent
        /// szTable should be "t_users" or "t_users_rt"
        /// </summary>
        protected virtual SqlDataReader GetContent(SqlConnection Connection, long bi_user_puid, string szTable)
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM {0} where bi_user_puid = {1}", szTable, bi_user_puid);
            
            cmd.CommandText = query;
            SqlDataReader reader = null;
            try
            {
	        cmd.CommandTimeout = 300;
                reader = cmd.ExecuteReader();
            }
            catch(System.Data.SqlClient.SqlException e)
            {
                Log.Warn(e.Message);
                Log.Warn(query);
            }

            return reader;
        }        
        
    }

    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_users_rt : T_users
    {
        /// <summary>
        /// GetContent
        /// </summary>
        public override SqlDataReader GetContent(SqlConnection Connection, long bi_user_puid)
        {
            SqlDataReader reader = GetContent( Connection,  bi_user_puid, "t_users_rt");

            return reader;
        }        
        

        /// <summary>
        /// Constructors
        /// </summary>
        public  T_users_rt()
        {
            _bi_user_puid = 0;
            _szTableName = "t_users_rt";
        }

        public  T_users_rt(long bi_user_puid, byte f_partner_opt_in, string vc_gamertag, DateTime dt_birthdate, string vc_billing_account_id)
        {
            _szTableName = "t_users_rt";
            _bi_user_puid = bi_user_puid;
            _f_partner_opt_in = f_partner_opt_in;
            _vc_gamertag = vc_gamertag;
            _dt_birthdate = dt_birthdate;
            _vc_billing_account_id = vc_billing_account_id;
            
        }

    }    
}
