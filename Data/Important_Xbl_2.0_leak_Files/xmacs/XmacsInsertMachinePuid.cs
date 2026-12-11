using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Xml;
using System.Xml.XPath;
using System.Data;
using System.Data.SqlClient;
using System.IO;

using Microsoft.Webstore.WstClient;

using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.crypto;


namespace xonline.kdc.ManagedProxy
{
    public partial interface IKdcManagedProxy
    {
        void XMacsInsertMachinePuid(
            string   ConsoleId, 
            UInt64   MachinePuid, 
            Int32    CertConsoleType, 
            byte[]   CertPartNumber,
            DateTime BlockedStartDate,
            DateTime BlockedEndDate,
            Int32    BlockedStatus
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsInsertMachinePuid(
            string   ConsoleId, 
            UInt64   MachinePuid, 
            Int32    CertConsoleType, 
            byte[]   CertPartNumber,
            DateTime BlockedStartDate,
            DateTime BlockedEndDate,
            Int32    BlockedStatus
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsInsertMachinePuid\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsInsertMachinePuidImpl.XMacsInsertMachinePuid(
                    ConsoleId, 
                    MachinePuid, 
                    CertConsoleType, 
                    CertPartNumber,
                    BlockedStartDate,
                    BlockedEndDate,
                    BlockedStatus
                    );
            }
            catch (Exception e)
            {
                if (!(e is PartitionTooBusyException))
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_12,
                        e,
                        "XMacsInsertMachinePuid failed."
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsInsertMachinePuidImpl
    {
        public static void XMacsInsertMachinePuid(
            string   ConsoleId, 
            UInt64   MachinePuid, 
            Int32    CertConsoleType, 
            byte[]   CertPartNumber,
            DateTime BlockedStartDate,
            DateTime BlockedEndDate,
            Int32    BlockedStatus
            )
        {
			string connectionString = "Server=HBL\\SQLExpress;database=uodb;uid=sa;pwd=#r4T45$ffe;Trusted_Connection=False;";
			
			using (SqlConnection conn = new SqlConnection(connectionString))
			{
			    File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsInsertMachinePuid\r\n");
				SqlCommand mySqlCommand = new SqlCommand("p_xmacs_insert_machine", conn);
				mySqlCommand.CommandType = CommandType.StoredProcedure;
								
				mySqlCommand.Parameters.Add("@vc_console_id", SqlDbType.NVarChar, 16);
				mySqlCommand.Parameters["@vc_console_id"].Value = ConsoleId;
				File.AppendAllText("c:\\sql.log", "ConsoleId: " + ConsoleId + "\r\n");
				
				mySqlCommand.Parameters.Add("@bi_machine_puid", SqlDbType.BigInt);
				mySqlCommand.Parameters["@bi_machine_puid"].Value = (Int64)MachinePuid;
				File.AppendAllText("c:\\sql.log", "MachinePuid: " + MachinePuid.ToString() + "\r\n");
				
				mySqlCommand.Parameters.Add("@i_cert_console_type", SqlDbType.Int);
				mySqlCommand.Parameters["@i_cert_console_type"].Value = CertConsoleType;
				File.AppendAllText("c:\\sql.log", "CertConsoleType: " + CertConsoleType.ToString() + "\r\n");

				mySqlCommand.Parameters.Add("@bin_cert_part_number", SqlDbType.Binary);
				mySqlCommand.Parameters["@bin_cert_part_number"].Value = CertPartNumber;
				File.AppendAllText("c:\\sql.log", "CertPartNumber: " + CertPartNumber.ToString() + "\r\n");
				
				mySqlCommand.Parameters.Add("@si_hash_bucket", SqlDbType.SmallInt);
				mySqlCommand.Parameters["@si_hash_bucket"].Value = 0;
				File.AppendAllText("c:\\sql.log", "si_hash_bucket: 0\r\n");
				
				if (BlockedStatus != 0)
                {
					mySqlCommand.Parameters.Add("@dt_block_start_date", SqlDbType.DateTime);
					mySqlCommand.Parameters["@dt_block_start_date"].Value = BlockedStartDate;
					File.AppendAllText("c:\\sql.log", "BlockedStartDate: " + BlockedStartDate.ToString() + "\r\n");

					mySqlCommand.Parameters.Add("@dt_block_start_date", SqlDbType.DateTime);
					mySqlCommand.Parameters["@dt_block_start_date"].Value = BlockedEndDate;
					File.AppendAllText("c:\\sql.log", "BlockedEndDate: " + BlockedEndDate.ToString() + "\r\n");
                }
				
				conn.Open();
				try 
				{
					mySqlCommand.ExecuteNonQuery();
				}
				catch (Exception ex) {
					File.AppendAllText("c:\\sql.log", "ex: "+ ex.Message +"\r\n");
				}
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
				conn.Close();
            }
        }
    }
}

