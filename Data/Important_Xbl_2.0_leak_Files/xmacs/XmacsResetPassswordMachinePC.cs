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
        void XMacsResetPasswordMachinePC(
            string    ConsoleId,
            UInt64    MachinePuid,
            Int32     KeyEncKeyVersion,
            Int32     KeyVersion,
            byte[]    IV,
            byte[]    Password,
            byte[]    Ppa2,
            byte[]    Sppa1,
            out Int32 Ret
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsResetPasswordMachinePC(
            string    ConsoleId,
            UInt64    MachinePuid,
            Int32     KeyEncKeyVersion,
            Int32     KeyVersion,
            byte[]    IV,
            byte[]    Password,
            byte[]    Ppa2,
            byte[]    Sppa1,
            out Int32 Ret
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsResetPasswordMachinePC\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsResetPasswordMachinePCImpl.XMacsResetPasswordMachinePC(
                    ConsoleId,
                    MachinePuid,
                    KeyEncKeyVersion, 
                    KeyVersion, 
                    IV, 
                    Password,
                    Ppa2,
                    Sppa1,
                    out Ret
                    );
            }
            catch (Exception e)
            {
                if (!(e is PartitionTooBusyException))
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_14,
                        e,
                        "XMacsResetPasswordMachinePC failed."
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsResetPasswordMachinePCImpl
    {
        static public void XMacsResetPasswordMachinePC(
            string    ConsoleId,
            UInt64    MachinePuid,
            Int32     KeyEncKeyVersion,
            Int32     KeyVersion,
            byte[]    IV,
            byte[]    Password,
            byte[]    Ppa2,
            byte[]    Sppa1,
            out Int32 Ret
            )
        {
            using (WSClient ws = KdcManagedProxyUtil.BuildWSClient("p_xmacs_reset_password_machine_pc", true))
            {
                ws.SetHashVal(ConsoleId);
 
                ws.AddParameter("@vc_console_id",         ConsoleId);
                ws.AddParameter("@bi_machine_puid",       MachinePuid);
                ws.AddParameter("@i_key_enc_key_version", KeyEncKeyVersion);
                ws.AddParameter("@i_key_version",         KeyVersion);
                ws.AddParameter("@bin_iv",                IV);
                ws.AddParameter("@bin_key",               Password);
                ws.AddParameter("@bin_ppa2",              Ppa2);
                ws.AddParameter("@bin_sppa1",             Sppa1);
                ws.AddParameter("@si_hash_bucket",        ws.Partition);

                Ret = KdcManagedProxyUtil.ExecuteAndGetRetval(ws);
            }
        }
    }
}
