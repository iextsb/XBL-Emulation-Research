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
        void XMacsResetPasswordMachineXenonLegacy(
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
        public void XMacsResetPasswordMachineXenonLegacy(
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
                File.AppendAllText("c:\\sql.log", "XMacsResetPasswordMachineXenonLegacy\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsResetPasswordMachineXenonLegacyImpl.XMacsResetPasswordMachineXenonLegacy(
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
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_30,
                        e,
                        "XMacsResetPasswordMachineXenonLegacy failed."
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsResetPasswordMachineXenonLegacyImpl
    {
        static public void XMacsResetPasswordMachineXenonLegacy(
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
            using (WSClient ws = KdcManagedProxyUtil.BuildWSClient("p_xmacs_reset_password_machine_xenon_legacy", true))
            {
                ws.SetHashVal(ConsoleId);
 
                ws.AddParameter("@vc_console_id",         ConsoleId);
                ws.AddParameter("@bin_cert_hash",         CertHash);
                ws.AddParameter("@bi_machine_puid",       MachinePuid);
                ws.AddParameter("@i_key_enc_key_version", KeyEncKeyVersion);
                ws.AddParameter("@i_key_version",         KeyVersion);
                ws.AddParameter("@bin_iv",                IV);
                ws.AddParameter("@bin_key",               Password);
                ws.AddParameter("@si_hash_bucket",        ws.Partition);

                Ret = KdcManagedProxyUtil.ExecuteAndGetRetval(ws);
            }
        }
    }
}
