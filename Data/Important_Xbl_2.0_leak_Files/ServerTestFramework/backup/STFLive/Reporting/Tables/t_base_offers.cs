using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_base_offers : ReportingTable
    {
        public long AddOneRow(SqlConnection conn)
        {
            long biBaseOfferID;
            
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            // Get current max title id in the table
            Cmd.CommandText = string.Format("select max(bi_offer_id) from t_base_offers");	
            Object obj = Cmd.ExecuteScalar ();

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                biBaseOfferID = -554353576378341;
            else
                biBaseOfferID = (long) obj + 1;

            // Add a row
            Cmd.CommandText   = string.Format("insert into t_base_offers(bi_offer_id, i_tier_id, dt_Change_datetime) ");	
            
            Cmd.CommandText += string.Format("values({0}, 6, '{1}')",  biBaseOfferID, DateTime.UtcNow);
            Cmd.ExecuteNonQuery();

            return biBaseOfferID;
        }

        public void AddOneRow(SqlConnection conn, long biBaseOfferID)
        {
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            Cmd.CommandType = CommandType.Text;

            // Add a row
            Cmd.CommandText   = string.Format("insert into t_base_offers(bi_offer_id, i_tier_id, dt_Change_datetime) ");	
            
            Cmd.CommandText += string.Format("values({0}, 6, '{1}')",  biBaseOfferID, DateTime.UtcNow);
            Cmd.ExecuteNonQuery();
        }
        
    }
}
