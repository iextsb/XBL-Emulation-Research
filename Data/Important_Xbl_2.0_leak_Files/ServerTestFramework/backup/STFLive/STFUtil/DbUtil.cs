using System;
using ServerTestFramework;
using xonline.common.diagnostics;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

using xonline.common.config;
using xonline.common.mgmt;

namespace xonline.common.stfutil
{
    public class DbUtil
    {
        public static SqlConnection CreateDb(string iface)
        {
            IInterfaceInfo ifaceinfo = Config.GetSingleInterface(iface);
            return CreateDb(ifaceinfo.IPAddressString, ifaceinfo.DBName);
        
        }        
        
        public static SqlConnection CreateDb(string server, string dbname)
        {
            SqlConnection cxn = null;
            
            cxn = new SqlConnection("Data Source=" + server + 
                                      ";Initial Catalog=master" + 
                                      ";Integrated Security=SSPI");
            cxn.Open();
            SqlCommand cmd = cxn.CreateCommand();
            
            // try to kill any sessions on the database we're about to drop
            try
            {
                cmd.CommandText = "sp_who";
                SqlDataReader reader = cmd.ExecuteReader();
                string kills = "";
                
                while (reader.Read())
                {
                    if (!reader.IsDBNull(reader.GetOrdinal("dbname")) && (string)reader["dbname"] == dbname)
                    {
                        kills += "kill " + reader.GetInt16(reader.GetOrdinal("spid")) + "\r\n";
                    }
                }
                
                reader.Close();
                
                if (kills != "")
                {
                    cmd.CommandText = kills;
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException se)
            {
                Console.WriteLine("    Attempting to kill existing users failed with " + se.Message + ". Continuing...");
            }
                        
                
            
            

            // Attempt to create the database. If it already exists, we continue and just re-initialize it with the test data
            try
            {
                cmd.CommandText = "if exists (select * from sysdatabases where name = '" + dbname + "') " + 
                                    "begin drop database " + dbname + " end " + 
                                    "create database " + dbname;
                
                cmd.ExecuteNonQuery();
                
                cxn.ChangeDatabase(dbname);
                                                                                    
                cmd = cxn.CreateCommand();
                cmd.CommandText = "sp_addrole 'ClientLib'";
                cmd.ExecuteNonQuery();
            }
            catch (SqlException se)
            {
                // REVIEW: continue as if everything is good. This is horribly slow since we have to wait for the DB drop to fail with a timeout error
                Console.WriteLine("    Database creation failed with message " + se.Message + ". Continuing...");
            }
                
            
            return cxn;
            
        }
        
        public static void ExecuteSqlFile(SqlConnection cxn, string sqlfile)
        {
            using (StreamReader reader = new StreamReader(sqlfile))
            {
                string fileText = reader.ReadToEnd();
                string[] statements = Regex.Split(fileText, "^go\\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
                
                SqlCommand cmd = cxn.CreateCommand();
                cmd.Transaction =  cxn.BeginTransaction();
                
                foreach (string sql in statements)
                {
                    if (sql.Trim() != "")
                    {
                        try
                        {
                            cmd.CommandText = sql;
                            cmd.ExecuteNonQuery();
                        }
                        catch (SqlException e)
                        {
                            cmd.Transaction.Rollback();
                            throw new Exception("An error occured executing " + sqlfile + ", Line " + e.LineNumber + ":\r\n" + e.Message);
                        }
                            
                    }    
                }
                
                cmd.Transaction.Commit();
                
                
            }        
        }
    }    
}                          
        

