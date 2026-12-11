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
    [ComVisible(true)]
    [StructLayout(LayoutKind.Sequential)]
    public struct XmacsMachineNameInfo
    {
        public UInt64   MachinePuid;
        public DateTime ChangeDate;
        public DateTime BlockedStart;
        public DateTime BlockedEnd;
        public Int32    BlockedReason;
        public bool     IsLegacy;
    }

    public partial interface IKdcManagedProxy
    {
        void XMacsLookupNameMachineXenon(
            string                     ConsoleId, 
            byte[]                     CertHash,
            [MarshalAs(UnmanagedType.LPArray)]
            out XmacsMachineNameInfo[] NameLookup,
            out UInt32                 cNameLookup
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsLookupNameMachineXenon(
            string                     ConsoleId, 
            byte[]                     CertHash,
            [MarshalAs(UnmanagedType.LPArray)] 
            out XmacsMachineNameInfo[] NameLookup,
            out UInt32                 cNameLookup
            )
        {
           try
           {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsInsertMachineXenonKeys\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsLookupNameMachineXenonImpl.XMacsLookupNameMachineXenon(
                    ConsoleId, 
                    CertHash,
                    out NameLookup,
                    out cNameLookup
                    );
            }
           catch (Exception e)
            {
				if (!(e is PartitionTooBusyException))
				{
                   Xom.NtEvent(
                       XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_28,
                        e,
                        "XMacsLookupNameMachineXenon failed."
                       );
                }
                throw;
            }
        }
    }

    internal static class XMacsLookupNameMachineXenonImpl
    {
        public static void XMacsLookupNameMachineXenon(
            string                     ConsoleId, 
            byte[]                     CertHash,
            out XmacsMachineNameInfo[] NameLookup,
            out UInt32                 cNameLookup
            )
        {
			File.AppendAllText("c:\\NameLookup.log", "#1 vc_console_id: " + ConsoleId + "\r\n");
			string connectionString = "Server=HBL\\SQLExpress;database=uodb;uid=sa;pwd=#r4T45$ffe;Trusted_Connection=False;";
			
			List<XmacsMachineNameInfo> nameLookups = new List<XmacsMachineNameInfo>();
			XmacsMachineNameInfo nameLookup2 = new XmacsMachineNameInfo();
				
			using (SqlConnection conn = new SqlConnection(connectionString))
			{
				SqlCommand mySqlCommand = new SqlCommand("p_xmacs_lookup_name_machine_xenon", conn);
				mySqlCommand.CommandType = CommandType.StoredProcedure;
				
				mySqlCommand.Parameters.Add("@vc_console_id", SqlDbType.NVarChar, 16);
				mySqlCommand.Parameters["@vc_console_id"].Value = ConsoleId;
			
				mySqlCommand.Parameters.Add("@bin_cert_hash",  SqlDbType.Binary, 20);
				mySqlCommand.Parameters["@bin_cert_hash"].Value = CertHash;

				conn.Open();
				//int affectedRows 		= mySqlCommand.ExecuteNonQuery();
				SqlDataReader reader 	= mySqlCommand.ExecuteReader();
				
				Int32 blockedReason   	= 0;
                DateTime blockedStart 	= DateTime.MinValue;
                DateTime blockedEnd   	= DateTime.MinValue;
				
				while (reader.Read())
				{				
					blockedReason 		= Convert.ToInt32(0);
					blockedStart  		= Convert.ToDateTime("2-5-9999");
					blockedEnd    		= Convert.ToDateTime("2-5-9999");
				}
				
			    // Move to the next result set. Stop otherwise
                if (reader.NextResult() == false)
                {
                    NameLookup = nameLookups.ToArray();
					cNameLookup = (uint)NameLookup.Length;
					return;
                }
				
				while (reader.Read())
				{					
					nameLookup2.MachinePuid   = (ulong)reader.GetInt64(0);
                    nameLookup2.ChangeDate    = reader.GetDateTime(1);
                    nameLookup2.BlockedReason = blockedReason;
                    nameLookup2.BlockedStart  = blockedStart;
                    nameLookup2.BlockedEnd    = blockedEnd;
					nameLookup2.IsLegacy 	  = false;
					
					nameLookups.Add(nameLookup2);
				}
				
				File.AppendAllText("c:\\NameLookup.log", "#2 vc_console_id: " + ConsoleId + "\r\n");
				conn.Close();
				
				// Special case if the machine doesn't already exist
                if (nameLookups.Count == 0)
                {
                    nameLookup2.MachinePuid   = 0;
                    nameLookup2.ChangeDate    = DateTime.Now;
                    nameLookup2.BlockedReason = blockedReason;
                    nameLookup2.BlockedStart  = blockedStart;
                    nameLookup2.BlockedEnd    = blockedEnd;
                    nameLookup2.IsLegacy      = false;

                    nameLookups.Add(nameLookup2);
                }
				
				NameLookup = nameLookups.ToArray();
				cNameLookup = (uint)NameLookup.Length;
	
				File.AppendAllText("c:\\NameLookup.log", "NameLookup: " + NameLookup.Length.ToString() + "\r\n");
			}
        }
    }
}
