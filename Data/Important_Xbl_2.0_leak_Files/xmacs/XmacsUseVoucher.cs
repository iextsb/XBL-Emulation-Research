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
        void XMacsUseVoucher(
            byte[]    VoucherHash,
            UInt64    UserPuid,
            out Int32 Ret
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsUseVoucher(
            byte[]    VoucherHash,
            UInt64    UserPuid,
            out Int32 Ret
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsUseVoucher\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsUseVoucherImpl.XMacsUseVoucher(
                    VoucherHash,
                    UserPuid,
                    out Ret
                    );
            }
            catch (Exception e)
            {
                if (!(e is PartitionTooBusyException))
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_17,
                        e,
                        "XMacsUseVoucher failed."
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsUseVoucherImpl
    {
        public static void XMacsUseVoucher(
            byte[]    VoucherHash, 
            UInt64    UserPuid,
            out Int32 Ret
            )
        {
            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                // Returns:
                // 0x80154007       -- XONLINE_E_ACCOUNTS_INVALID_VOUCHER
                // 0x80154009       -- XONLINE_E_ACCOUNTS_VOUCHER_ALREADY_USED
                // 0x0              -- success

                ws.SetHashVal(BitConverter.ToInt64(VoucherHash, 0));
                ws.StoredProc = "dbo.p_xuacs_use_voucher";
                ws.AddParameter("@bin_voucher_hash", VoucherHash);
                ws.AddParameter("@bi_user_puid", UserPuid);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                Ret = KdcManagedProxyUtil.ExecuteAndGetRetval(ws);
            }
        }
    }
}

