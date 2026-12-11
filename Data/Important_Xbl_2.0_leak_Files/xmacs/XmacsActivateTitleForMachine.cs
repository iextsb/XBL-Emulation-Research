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
        void XMacsActivateTitleForMachine(
            UInt64    MachinePuid,
            UInt32    TitleId,
            UInt32    ConsoleTypeId,
            out Int32 Ret
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsActivateTitleForMachine(
            UInt64    MachinePuid,
            UInt32    TitleId,
            UInt32    ConsoleTypeId,
            out Int32 Ret
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsActivateTitleForMachine\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsActivateTitleForMachineImpl.XMacsActivateTitleForMachine(
                    MachinePuid, 
                    TitleId,
                    ConsoleTypeId,
                    out Ret
                    );
            }
            catch (Exception e)
            {
                if (!(e is PartitionTooBusyException))
                {
                    Xom.NtEvent(
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_18,
                        e,
                        "XMacsActivateTitleForMachine failed"
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsActivateTitleForMachineImpl
    {
        public static void XMacsActivateTitleForMachine(
            UInt64    MachinePuid, 
            UInt32    TitleId, 
            UInt32    ConsoleTypeId, 
            out Int32 Ret
            )
        {
            using (WSClient ws = KdcManagedProxyUtil.BuildWSClient("p_xmacs_activate_title_for_machine", true))
            {
                ws.SetHashVal(MachinePuid);
                ws.AddParameter("@bi_machine_puid", MachinePuid);
                ws.AddParameter("@i_title_id", TitleId);
                ws.AddParameter("@ti_console_type_id", (byte)ConsoleTypeId);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                Ret = KdcManagedProxyUtil.ExecuteAndGetRetval(ws);
            }
        }
    }
}

