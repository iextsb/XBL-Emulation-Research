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
        void XMacsPcAccountLookup(
            byte[]     VoucherHash,
            byte[]     PcId,
            UInt64     UserPuid,
            out UInt64 MachinePuid,
            out UInt32 TitleId,
            [MarshalAs(UnmanagedType.Bool)] 
            out bool   TokenAlreadyUsed,
            [MarshalAs(UnmanagedType.Bool)] 
            out bool   TitleRequiresActivation,
            out Int32  Ret
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsPcAccountLookup(
            byte[]     VoucherHash, 
            byte[]     PcId, 
            UInt64     UserPuid, 
            out UInt64 MachinePuid, 
            out UInt32 TitleId, 
            out bool   TokenAlreadyUsed, 
            out bool   TitleRequiresActivation, 
            out Int32  Ret
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsPcAccountLookup\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsPcAccountLookupImpl.XMacsPcAccountLookup(
                    VoucherHash, 
                    PcId, 
                    UserPuid, 
                    out MachinePuid, 
                    out TitleId, 
                    out TokenAlreadyUsed, 
                    out TitleRequiresActivation, 
                    out Ret
                    );
            }
            catch (Exception e)
            {
                if (!(e is PartitionTooBusyException))
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_13,
                        e,
                        "XMacsPcAccountLookup failed."
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsPcAccountLookupImpl
    {
        // From xmacsdb.h
        const Int32 PcAccountLookupSucceeded            = 0;
        const Int32 PcAccountLookupVoucherInvalid       = 1;
        const Int32 PcAccountLookupVoucherBanned        = 2;
        const Int32 PcAccountLookupNotFound             = 3;
        const Int32 PcAccountLookupVoucherUsageExceeded = 4;
        const Int32 PcAccountLookupVoucherInUse         = 5;
        const Int32 PcAccountLookupFailed               = 6;

        public static void XMacsPcAccountLookup(
            byte[]     VoucherHash,
            byte[]     PcId,
            UInt64     UserPuid,
            out UInt64 MachinePuid,
            out UInt32 TitleId,
            out bool   TokenAlreadyUsed,
            out bool   TitleRequiresActivation,
            out Int32  Ret
            )
        {
            UInt64 userPuidConsumedBy;
            string voucherXml = string.Empty;

            //Assign a value before control leaves the method
            MachinePuid = 0;
            TitleId = 0;
            TokenAlreadyUsed = false;
            TitleRequiresActivation = false;

            // Call tokendb procedure to get xml of offers for voucher hash passed. Also
            // returns the user puid, if any, that last consumed this voucher.
            GetVoucherXmlByHash(
                VoucherHash, 
                out voucherXml, 
                out userPuidConsumedBy, 
                out Ret
                );

            if (Ret == 0)
            {
                using (WSClient ws = KdcManagedProxyUtil.BuildWSClient("p_xmacs_pc_account_lookup", false))
                {
                    ws.SetHashVal(BitConverter.ToInt64(VoucherHash, 0));
                    ws.AddParameter("@bin_voucher_hash", VoucherHash);
                    ws.AddParameter("@voucherXml", voucherXml == null ? string.Empty : voucherXml);
                    ws.AddParameter("@b_pc_id", PcId);
                    ws.AddParameter(ParamType.OUTPUT, "@bi_machine_puid", (ulong)0);

                    Ret = KdcManagedProxyUtil.ExecuteAndGetRetval(ws);

                    MachinePuid = (ulong)ws.GetLongParameter("@bi_machine_puid");
                }

                // If we're not going to create (3) or reset (0) the account, then no need
                // to map the voucher to a title id.
                if (Ret != PcAccountLookupSucceeded && Ret != PcAccountLookupNotFound)
                {
                    return;
                }

                // Map voucher (offer) to title id

                // Pull out offer from xml like so:
                // <vouchers>
                //   <voucher bi_offer_id="1" i_use_count="1" i_voucher_status_id="1" />
                // </vouchers>

                long offerId = 0;
                try
                {
                    XmlDocument xmlDoc = new XmlDocument();
                    xmlDoc.LoadXml(voucherXml);
                    XPathNavigator xpath = xmlDoc.CreateNavigator();
                    XPathNavigator xv = xpath.SelectSingleNode("/vouchers/voucher");
                    string s = xv.GetAttribute("bi_offer_id", String.Empty);
                    offerId = long.Parse(s);
                }
                catch (Exception e)
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_BAD_OFFER_XML, 
                        e,
                        "Failed parsing offer id from the tokendb's xml blob"
                        );

                    TitleId = 0;
                    return;
                }

                // Look up title from t_offer_titles as well as info about that title in
                // t_title_info. If there is nothing in t_title_info for the title, then
                // this will return nothing.
                using (WSClient ws = KdcManagedProxyUtil.BuildWSClient("p_xmacs_get_offer_titles", false))
                {
                    ws.Partition = WSClient.ANY_PARTITION;
                    ws.AddParameter("@bi_offer_id", offerId);
                    ws.AddParameter("@i_platform_type", XOn.XPLT_PC);
                    using (WstDataReader reader = KdcManagedProxyUtil.ExecuteSproc(ws))
                    {
                        if (reader.Read())
                        {
                            TitleId = (UInt32)reader.GetInt32(0);
                            TitleRequiresActivation = reader.GetBoolean(1);
                        }

                        // @@@ What if more than 1 row comes back? Take first one? Or
                        // return invalid title (0)? We'll go with the former.
                    }
                }

                // Note if userPuid is 0 but this token has been consumed by somebody,
                // then we still say it is in use for SSA titles.
                if (userPuidConsumedBy != 0)
                {
                    TokenAlreadyUsed = true;
                    if (TitleRequiresActivation && userPuidConsumedBy != UserPuid)
                    {
                        Ret = PcAccountLookupVoucherInUse;  // voucher in use
                        return;
                    }
                }

            }
        }

        /// <summary>
        /// Gets the Xml representation of voucher with bi_offer_id,i_use_count,i_voucher_status_id
        /// </summary>
        /// <param name="voucherHash"></param>
        /// <param name="voucherXml"></param>
        private static void GetVoucherXmlByHash(
            byte[]     VoucherHash,
            out string VoucherXml,
            out UInt64 UserPuid,
            out Int32  Ret
            )
        {
            VoucherXml = string.Empty;
            UserPuid = 0;

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.SetHashVal(BitConverter.ToInt64(VoucherHash, 0));
                ws.StoredProc = "dbo.p_xmacs_get_voucher_byhash";
                ws.AddParameter("@bin_voucher_hash", VoucherHash);
                ws.AddParameter(ParamType.OUTPUT, "@voucherxml", VoucherXml, -1);
                ws.AddParameter(ParamType.OUTPUT, "@bi_user_puid_consumed_by", UserPuid);

                Ret = KdcManagedProxyUtil.ExecuteAndGetRetval(ws);
                VoucherXml = ws.GetStringParameter("@voucherxml");
                UserPuid = (UInt64)ws.GetLongParameter("@bi_user_puid_consumed_by");
            }
        }
    }
}

