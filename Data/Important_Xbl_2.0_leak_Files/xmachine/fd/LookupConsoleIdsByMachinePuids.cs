//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupConsoleIdByMachinePuids.cs
//
// Implementation of LookupConsoleIdByMachinePuids SOAP API for XMachine FD
//
// Jan-21-2011 - Initial Revision
// Jan-24-2011 - Split into WebMethod and Internal
// 

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Web.Services;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;

using Microsoft.Webstore.WstClient;

namespace xonline.server.xmachine.fd
{
    public partial class XMachine
    {
        public class MachinePuidInfo
        {
            public Puid   MachinePuid;
            public String ConsoleId;

            public MachinePuidInfo()
            {
            }

            public MachinePuidInfo(Puid machinePuid, String consoleId)
            {
                MachinePuid = machinePuid;
                ConsoleId   = consoleId;
            }
        }

        [WebMethod]
        public MachinePuidInfo[] LookupConsoleIdsByMachinePuids(
            Puid[] puids
        )
        {
            HResult hr = HResult.S_OK;
            MachinePuidInfo[] machinePuidInfo = new MachinePuidInfo[0];

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( puids, "machinePuids" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                // Unique Puids
                puids = Utilities.UniqueIds<Puid>(puids);

                // MachinePuids -> ConsoleIds
                machinePuidInfo = LookupConsoleIdsByMachinePuidsInternal(puids);
                return machinePuidInfo;
            }
            catch (Exception e)
            {
                if ((e is XRLExceptionWithoutEvent) == false)
                {
                    FrontEndApp.LogException(e);
                }
                hr = XblException.GetHResult(e);
                throw;
            }
            finally
            {
                string[] puidStrings = Array.ConvertAll<Puid, string>(puids, (u => u.ToString()));

                Xom.Log(
                    XomAreaName.log, "LookupConsoleIdsByMachinePuids|{0}|{1}|{2}|{3}",
                    hr, puids.Length, machinePuidInfo.Length, string.Join("|", puidStrings)
                );
            }
        }


        private MachinePuidInfo[] LookupConsoleIdsByMachinePuidsInternal(
            Puid[] puids
        )
        {
            List<MachinePuidInfo> machinePuidInfoList = new List<MachinePuidInfo>();

            //
            // Use webstore to lookup the relevant rows
            // 
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                DataTable[] dataTables = Utilities.PuidsToDataTables(ws, puids, false);

                //
                // Look thru every physical partition
                // 
                for (int i = 0; i < dataTables.Length; ++i)
                {
                    //
                    // Skip over partitions with no work
                    // 
                    if (dataTables[i] == null)
                    {
                        continue;
                    }

                    //
                    // Craft the webstore call
                    // 
                    ws.ClearParameters();
                    ws.StoredProc = "dbo.p_xmachine_lookup_console_ids_by_puids";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_machine_lookup_list", dataTables[i]);

                    using (WstDataReader reader = ws.Execute())
                    {
                        while (reader.Read())
                        {
                            //
                            // Read the results
                            // 
                            string consoleId = WSClient.GetString(reader, "vc_serial_num");
                            Puid   puid      = (ulong) WSClient.GetInt64(reader, "bi_machine_puid");

                            //
                            // Build and remember the record
                            // 
                            // Note: machinePuidInfoList is a List<> and not a
                            // HashSet<> because puids are partition specific.
                            // 
                            // That is, only a single partition will ever return
                            // data about a particular puid. Thus we don't
                            // need to check the machinePuidInfoList for duplicates.
                            // 
                            MachinePuidInfo info = new MachinePuidInfo( 
                                puid, 
                                consoleId
                                );
                            machinePuidInfoList.Add( info );
                        }
                    }
                }
            }

            //
            // Return the completed lookups
            // 
            return machinePuidInfoList.ToArray();
        }
    }
}
