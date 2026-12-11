using System;
using System.Data;
using System.Data.SqlClient;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Tables
{
    /// <summary>
    /// A class representing individual database tables
    /// </summary>
    public class T_offers : ReportingTable
    {
        public static Report Log = new Report("T_Offers");

        public long AddOneRow(SqlConnection conn, byte tiConsoleType)
        {
            long biOfferID;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            biOfferID = GetMaxOfferID(Cmd);

            AddOneRow( Cmd,  tiConsoleType,  biOfferID+1);

            return biOfferID+1;
        }

        public long AddOneRow(SqlConnection conn, byte tiConsoleType, long biOfferID)
        {
            // Add a row
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;

            AddOneRow(Cmd,  tiConsoleType,  biOfferID);

            return biOfferID;
        }

        public long AddOneRow(SqlCommand Cmd, byte tiConsoleType, long biOfferID)
        {
            long original_biOfferId = biOfferID;
            // Add a row
            Cmd.CommandType = CommandType.Text;
            
            // Check for duplicate offers
            Cmd.CommandText = "Select count(*) as ExistingOffers from t_offers where bi_offer_id = " + biOfferID;

            // If the offer ID was found, then increase it and try to insert it
            if (((int)Cmd.ExecuteScalar()) > 0)
            {
                Log.Info("Offer ID " + biOfferID + " already exists in t_offers");

            }
            else
            {
                Cmd.CommandText = string.Format("insert into t_offers(bi_offer_id, ti_console_type_id, dt_start_date, dt_end_date, i_offer_type_id, i_offer_frequency_id,");
                Cmd.CommandText += string.Format("b_cancelable, i_ESRB_id, i_bitfilter, i_install_size, i_package_size, i_policy_flags, vc_billing_svc_component_id,");
                Cmd.CommandText += string.Format("vc_friendly_name, si_global_offer_details, dt_Change_datetime) ");

                Cmd.CommandText += string.Format("values({0}, 0, '8/24/2003', '12/31/2999', 2, 0,", biOfferID);
                Cmd.CommandText += string.Format("0, 6, 1, 568, 1516989, 2, ' ',");
                Cmd.CommandText += string.Format("'Large Free Sam', 0, '{0}')", DateTime.UtcNow);
                Cmd.ExecuteNonQuery();
            }
            return biOfferID;
        }

        public long GetMaxOfferID(SqlConnection conn)
        {
            long biOfferID;
            
            // Get current max title id in the table
            SqlCommand Cmd = new SqlCommand();
            Cmd.Connection = conn;
            biOfferID = GetMaxOfferID(Cmd);

            return biOfferID;
        }

        public long GetMaxOfferID(SqlCommand Cmd)
        {
            long biOfferID;
            
            // Get current max title id in the table
            Cmd.CommandType = CommandType.Text;
            Cmd.CommandText = string.Format("select max(bi_offer_id) from t_offers");	
            Object obj = Cmd.ExecuteScalar ();

            if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                biOfferID = 0x60341AFF00000002;
            else
                biOfferID = (long) obj;

            return biOfferID;
        }

    }
}
