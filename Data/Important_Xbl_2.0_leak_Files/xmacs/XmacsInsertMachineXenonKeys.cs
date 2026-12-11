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
        void XMacsInsertMachineXenonKeys(
            string    ConsoleId,
            byte[]    CertHash,
            UInt64    MachinePuid,
            Int32     KeyEncKeyVersion,
            Int32     KeyVersion,
            byte[]    IV,
            byte[]    Password,
            out Int32 Ret
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsInsertMachineXenonKeys(
            string    ConsoleId,
            byte[]    CertHash,
            UInt64    MachinePuid,
            Int32     KeyEncKeyVersion,
            Int32     KeyVersion,
            byte[]    IV,
            byte[]    Password,
            out Int32 Ret
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsInsertMachineXenonKeys\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsInsertMachineXenonKeysImpl.XMacsInsertMachineXenonKeys(
                    ConsoleId, 
                    CertHash, 
                    MachinePuid, 
                    KeyEncKeyVersion, 
                    KeyVersion, 
                    IV, 
                    Password, 
                    out Ret
                    );
            }
            catch (Exception e)
            {
                if (!(e is PartitionTooBusyException))
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_27,
                        e,
                        "XmacsInsertMachineXenonKeys failed."
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsInsertMachineXenonKeysImpl
    {
        public static void XMacsInsertMachineXenonKeys(
            string    ConsoleId,
            byte[]    CertHash,
            UInt64    MachinePuid,
            Int32     KeyEncKeyVersion,
            Int32     KeyVersion,
            byte[]    IV,
            byte[]    Password,
            out Int32 Ret
            )
        {
            File.AppendAllText("c:\\sql.log", "1337\r\n");
                string connectionString = "Server=HBL\\SQLExpress;database=uodb;uid=sa;pwd=#r4T45$ffe;Trusted_Connection=False;";
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    try
                    {
			            File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                        File.AppendAllText("c:\\sql.log", "XMacsInsertMachineXenonKeys\r\n");
				        SqlCommand mySqlCommand = new SqlCommand("p_xmacs_insert_machine_xenon_keys", conn);
				        mySqlCommand.CommandType = CommandType.StoredProcedure;
        								
				        //SqlParameter param1 = new SqlParameter("@vc_console_id", SqlDbType.NVarChar, 16);
				        //param1.Value = ConsoleId;
				        mySqlCommand.Parameters.Add("@vc_console_id", SqlDbType.NVarChar, 16);
				        mySqlCommand.Parameters["@vc_console_id"].Value = ConsoleId;
				        File.AppendAllText("c:\\sql.log", "ConsoleId: " + ConsoleId + "\r\n");
        			
				        //SqlParameter param2 = new SqlParameter("@bin_cert_hash", SqlDbType.Binary, 20);
				        //param2.Value = CertHash;
				        mySqlCommand.Parameters.Add("@bin_cert_hash", SqlDbType.Binary, 20);
				        mySqlCommand.Parameters["@bin_cert_hash"].Value = CertHash;
				        File.AppendAllText("c:\\sql.log", "CertHash: yes\r\n");
        				
				        //SqlParameter param3 = new SqlParameter("@bi_machine_puid", SqlDbType.BigInt);
				        //param3.Value = MachinePuid;	
				        mySqlCommand.Parameters.Add("@bi_machine_puid", SqlDbType.BigInt);
				        mySqlCommand.Parameters["@bi_machine_puid"].Value = (Int64)MachinePuid;
				        File.AppendAllText("c:\\sql.log", "MachinePuid: " + MachinePuid.ToString() + "\r\n");
        				
				        //SqlParameter param4 = new SqlParameter("@i_key_enc_key_version", SqlDbType.Int);
				        //param4.Value = KeyEncKeyVersion;
				        mySqlCommand.Parameters.Add("@i_key_enc_key_version", SqlDbType.Int);
				        mySqlCommand.Parameters["@i_key_enc_key_version"].Value = KeyEncKeyVersion;
				        File.AppendAllText("c:\\sql.log", "KeyEncKeyVersion: " + KeyEncKeyVersion.ToString() + "\r\n");

				        //SqlParameter param5 = new SqlParameter("@i_key_version", SqlDbType.Int);
				        //param5.Value = KeyVersion;
				        mySqlCommand.Parameters.Add("@i_key_version", SqlDbType.Int);
				        mySqlCommand.Parameters["@i_key_version"].Value = KeyVersion;
				        File.AppendAllText("c:\\sql.log", "KeyVersion: " + KeyVersion.ToString() + "\r\n");
        				
				        //SqlParameter param6 = new SqlParameter("@bin_iv", SqlDbType.Binary, 16);
				        //param6.Value = IV;	
				        mySqlCommand.Parameters.Add("@bin_iv", SqlDbType.Binary, 16);
				        mySqlCommand.Parameters["@bin_iv"].Value = IV;
				        File.AppendAllText("c:\\sql.log", "IV: yes\r\n");
        				
				        //SqlParameter param7 = new SqlParameter("@bin_key", SqlDbType.Binary, 16);
				        //param7.Value = Password;
				        mySqlCommand.Parameters.Add("@bin_key", SqlDbType.Binary, 16);
				        mySqlCommand.Parameters["@bin_key"].Value = Password;
				        File.AppendAllText("c:\\sql.log", "Password: yes\r\n");
        				
				        //SqlParameter param8 = new SqlParameter("@si_hash_bucket", SqlDbType.SmallInt);
				        //param8.Value = 0;
				        mySqlCommand.Parameters.Add("@si_hash_bucket", SqlDbType.SmallInt);
                        mySqlCommand.Parameters["@si_hash_bucket"].Value = (Int16)1;
                        File.AppendAllText("c:\\sql.log", "si_hash_bucket:\r\n");
				        conn.Open();
					    mySqlCommand.ExecuteNonQuery();
				}
				catch (Exception ex) {
					File.AppendAllText("c:\\sql.log", "ex: "+ ex.Message +"\r\n");
				}
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
				conn.Close();
				
				Ret = 0;
			}
		}
	}
}
