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
        void XMacsPcAccountCreate(
            byte[]    VoucherHash, 
            byte[]    PcId, 
            UInt64    MachinePuid, 
            Int64     PassportPuid, 
            out Int32 Ret
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsPcAccountCreate(
            byte[]    VoucherHash, 
            byte[]    PcId, 
            UInt64    MachinePuid, 
            Int64     PassportPuid, 
            out Int32 Ret
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsPcAccountCreate\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsPcAccountCreateImpl.XMacsPcAccountCreate(
                    VoucherHash,
                    PcId, 
                    MachinePuid, 
                    PassportPuid, 
                    out Ret
                    );
            }
            catch (Exception e)
            {
                if (!(e is PartitionTooBusyException))
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_15,
                        e,
                        "XMacsPcAccountCreate failed."
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsPcAccountCreateImpl
    {
        public static void XMacsPcAccountCreate(
            byte[]    VoucherHash, 
            byte[]    PcId, 
            UInt64    MachinePuid, 
            Int64     PassportPuid, 
            out Int32 Ret
            )
        {
            // It's expected that voucherHash has already been verified. It should exist
            // in tokendb and be valid at this point.
            using (WSClient ws = KdcManagedProxyUtil.BuildWSClient("p_xmacs_pc_account_create", true))
            {
                ws.SetHashVal(BitConverter.ToInt64(VoucherHash, 0));
                ws.AddParameter("@bin_voucher_hash", VoucherHash);
                ws.AddParameter("@b_pc_id", PcId);
                ws.AddParameter("@bi_machine_puid", MachinePuid);
                ws.AddParameter("@si_hash_bucket", ws.Partition);
                ws.AddParameter("@bi_passport_puid", PassportPuid);

                Ret = KdcManagedProxyUtil.ExecuteAndGetRetval(ws);
            }
        }
    }
}

