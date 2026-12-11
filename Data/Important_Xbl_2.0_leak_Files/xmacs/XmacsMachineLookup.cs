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
        void XMacsMachineLookup(
            UInt64       MachinePuid, 
            out DateTime BlockDate, 
            out DateTime ResetDate,
            [MarshalAs(UnmanagedType.Bool)]
            out bool     IsFound
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsMachineLookup(
            UInt64       MachinePuid, 
            out DateTime BlockDate, 
            out DateTime ResetDate,
            out bool     IsFound
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsMachineLookup\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsMachineLookupImpl.XMacsMachineLookup(
                    MachinePuid, 
                    out BlockDate, 
                    out ResetDate,
                    out IsFound
                    );
            }
            catch (Exception e)
            {
                if (!(e is PartitionTooBusyException))
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_16,
                        e,
                        "XMacsMachineLookup failed."
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsMachineLookupImpl
    {
        public static void XMacsMachineLookup(
            UInt64       MachinePuid, 
            out DateTime BlockDate, 
            out DateTime ResetDate,
            out bool     IsFound
            )
        {
            BlockDate = DateTime.MaxValue;
            ResetDate = DateTime.MinValue;
            IsFound   = true;

            using (WSClient ws = KdcManagedProxyUtil.BuildWSClient("p_xmacs_lookup_machine_pc", false))
            {
                ws.SetHashVal(MachinePuid);
                ws.AddParameter("@bi_machine_puid", MachinePuid);

                using (WstDataReader reader = KdcManagedProxyUtil.ExecuteSproc(ws))
                {
                    while (reader.Read())
                    {
                        // Reset date must be present
                        ResetDate = WSClient.GetDateTime( reader, "dt_reset_date");

                        // Block date may be present or null
                        if (WSClient.IsDBNull(reader,"dt_block_date") == false)
                        {
                            BlockDate = WSClient.GetDateTime( reader, "dt_block_date");
                        }

                        // See if the machine is found
                        if (reader.FieldCount >= 2)
                        {
                            IsFound = (WSClient.GetInt32( reader, "i_found" ) != 0 ? true : false);
                        }

                        // One result set only
                        break;
                    }
                }
            }
        }
    }
}

