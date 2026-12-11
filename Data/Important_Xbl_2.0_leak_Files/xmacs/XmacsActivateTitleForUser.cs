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
        void XMacsActivateTitleForUser(
            UInt64    UserPuid,
            UInt32    TitleId,
            UInt32    ConsoleTypeId,
            out Int32 Ret
            );
    }

    public partial class KdcManagedProxyImpl : IKdcManagedProxy
    {
        public void XMacsActivateTitleForUser(
            UInt64    UserPuid, 
            UInt32    TitleId, 
            UInt32    ConsoleTypeId, 
            out Int32 Ret
            )
        {
            try
            {
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                File.AppendAllText("c:\\sql.log", "XMacsActivateTitleForUser\r\n");
				File.AppendAllText("c:\\sql.log", "-----------------------------------------\r\n");
                XMacsActivateTitleForUserImpl.XMacsActivateTitleForUser(
                    UserPuid, 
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
                        XEvent.Id.KDC_KDCMANAGEDPROXY_INTEROP_19,
                        e,
                        "XMacsActivateTitleForUserfailed"
                        );
                }
                throw;
            }
        }
    }

    internal static class XMacsActivateTitleForUserImpl
    {
        public static void XMacsActivateTitleForUser(
            UInt64    UserPuid, 
            UInt32    TitleId, 
            UInt32    ConsoleTypeId, 
            out Int32 Ret
            )
        {
            using (WSClient ws = KdcManagedProxyUtil.BuildWSClient("p_xmacs_activate_title_for_user", true))
            {
                ws.SetHashVal(UserPuid);
                ws.AddParameter("@bi_user_puid", UserPuid);
                ws.AddParameter("@i_title_id", TitleId);
                ws.AddParameter("@ti_console_type_id", (byte)ConsoleTypeId);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                Ret = KdcManagedProxyUtil.ExecuteAndGetRetval(ws);
            }
        }
    }
}

