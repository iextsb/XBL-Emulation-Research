using System;
using System.Data;
using System.Net;
using System.Data.SqlClient;
using xonline.common.config;

using xonline.common.sql.webstore;
using Microsoft.Webstore.WstClient;
using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.UserSettings
{
    /// <summary>
    /// Summary description for DBHelper.
    /// </summary>
    ///
    public enum TestUSetting
    {
        Test_int64		=272670721,
        Test_Activity	=272670722,
        Test_UCC		=272670723,
        Test_Console_RO	=272670724,
        Test_Web_RO		=272670725,
        Test_Title_RO	=272670726,
        Test_Not_Shared	=272670727,
        Test_Friend_Only =272670728,
        Test_stringL1	=536977409,
        Test_stringLM	=602447873,
        Test_stringLM_1	=602382337,
        Test_stringLM_2	=569679873,
        Test_binary1	=805412865,
        Test_binary8	=805871617,
        Test_binary16	=806395905,
        Test_binary32	=807444481,
        Test_binary64	=809541633,
        Test_binaryM	=870883329,
        Test_binaryM_1	=870817793,
        Test_binaryM_2	=838115329,
        Test_bMaxNo		=870883330,

    }
    public class DBHelper
    {
        public static bool IsSettingCorrectInDB(int id ,string name, string location,int permission)
        {
            
            string query ="SELECT * from [t_stats_user_setting_ids] where [i_setting_id] = "+id+" and [vc_name] = '"+name+"' and [vc_location] = '"+location+"' and [i_permission_flags] = "+ permission;
            bool returnVal = false;
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();

            try
            {
                // Execute the command
                SqlDataReader myReader;
                npdb.ReadData(query, out myReader);

                using (myReader)
                {
                    if (myReader.HasRows == false) returnVal = false;
                    else
                        returnVal = true;
                }
            }
            catch(Exception ex)
            {
                Global.RO.Warn("Error quering NPDB for setting ID "+name+"\n" + ex.ToString());
                return false;
                //Global.RO.Info(ex.ToString());
            }
            finally
            {
                npdb.Close();
            }
            return returnVal;

        }
        public static int AddSetting(int id ,string name, string location,int permission)
        {
            if (IsSettingCorrectInDB(id,name,location,permission)) return 0;
            
            string query ="INSERT INTO [t_stats_user_setting_ids]([i_setting_id], [vc_name], [vc_location], [i_permission_flags])";
            query +="VALUES("+id+",'"+name+"','"+location+"',"+permission+")";
            
            int retval = 0;
            try
            {
                // Execute the command
                retval = StaticNpdb.ExecuteNonQuery(query);
            }
            catch(Exception ex)
            {
                Global.RO.Warn("Setting "+name+" already exists in NPDB. " + ex.ToString());
                //Global.RO.Info(ex.ToString());
            }

            return retval;

        }

        //adds specified service type to specified existing user (1 for XBox Live, 2 for Zune) to t_stats_user_per_service_type_data
        public static int AddServiceType(ulong userID ,int serviceType, DateTime acceptedTOS, DateTime provisioned, DateTime suspendedUntil, DateTime lastSuspended, int timesSuspended, DateTime lastActivity, int hashBucket, DateTime lastChanged)
        {
            string query ="INSERT INTO [t_user_per_service_type_data] ";
            query +="VALUES("+userID+", "+serviceType+", '"+acceptedTOS+"', '"+provisioned+"', '"+suspendedUntil+"', '"+lastSuspended+"', "+timesSuspended+", '"+lastActivity+"', "+hashBucket+",'"+lastChanged+"')";

            int retval = UodbWS.ExecuteSQLNonQuery(query, userID);
            
            return retval;

        }

        public static int ClearTestSettings()
        {
            string query= "delete FROM [t_stats_user_setting_ids] where vc_name like 'Test_%'";
            return StaticNpdb.ExecuteNonQuery(query);
        }

        //clears all rows in t_stats_user_per_service_type_data for specified user
        public static int ClearServiceTypeSettingsByUser(ulong userID)
        {
            string query= "delete FROM [t_user_per_service_type_data] where bi_user_puid = "+userID;

            int retval = UodbWS.ExecuteSQLNonQuery(query, userID);

            return retval;
        }
    }
}
