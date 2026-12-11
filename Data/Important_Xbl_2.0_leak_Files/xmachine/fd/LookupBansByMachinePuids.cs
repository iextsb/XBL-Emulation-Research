//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupBansByMachinePuids.cs
//
// Implementation of LookupBansByMachinePuids SOAP API for XMachine FD
//
// Jan-22-2011 - Initial Revision
// Jan-24-2011 - Split into WebMethod and Internal
// Feb-09-2011 - Split into LookupConsoleBans and LookupMachineBans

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
        public class MachineBanInfo
        {
            public Puid     MachinePuid;
            public String   ConsoleId;
            public HResult  ReasonCode;
            public DateTime BanStart;
            public DateTime BanEnd;

            public MachineBanInfo()
            {
            }

            public MachineBanInfo(
                Puid     machinePuid, 
                String   consoleId, 
                HResult  reasonCode, 
                DateTime banStart, 
                DateTime banEnd
                )
            {
                MachinePuid = machinePuid;
                ConsoleId   = consoleId;
                ReasonCode  = reasonCode;
                BanStart    = banStart;
                BanEnd      = banEnd;
            }
        }

        [WebMethod]
        public ConsoleBanInfo[] LookupConsoleBansByMachinePuids(
            Puid[] puids
            )
        {
            ConsoleBanInfo[] consoleBans = new ConsoleBanInfo[0];
            HResult          hr          = HResult.S_OK;

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( puids, "machinePuids" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                // Unique puids
                puids = Utilities.UniqueIds<Puid>(puids);

                // Puids to console ids
                MachinePuidInfo[] machinePuidInfo = LookupConsoleIdsByMachinePuidsInternal(puids);

                // Unique console ids
                string[] consoleIds  = Utilities.UniqueIds(
                    Array.ConvertAll<MachinePuidInfo, string>(
                        machinePuidInfo, 
                        (u => (string)u.ConsoleId)
                        )
                    );

                // Console Bans
                consoleBans = LookupBansByConsoleIdsInternal(consoleIds);
                return consoleBans;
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
                    XomAreaName.log, "LookupConsoleBansByMachinePuids|{0}|{1}|{2}|{3}",
                    hr, puids.Length, consoleBans.Length, string.Join("|", puidStrings)
                );
            }
        }

        [WebMethod]
        public MachineBanInfo[] LookupMachineBansByMachinePuids(
            Puid[] puids
            )
        {
            HResult          hr          = HResult.S_OK;
            MachineBanInfo[] machineBans = new MachineBanInfo[0];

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

                // Machine Bans
                machineBans = LookupBansByMachinePuidsInternal(puids);
                return machineBans;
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
                    XomAreaName.log, "LookupMachineBansByMachinePuids|{0}|{1}|{2}|{3}",
                    hr, puids.Length, machineBans.Length, string.Join("|", puidStrings)
                );
            }
        }

        private MachineBanInfo[] LookupBansByMachinePuidsInternal(
            Puid[] puids
            )
        {
            List<MachineBanInfo> machineBanList = new List<MachineBanInfo>();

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
                    ws.StoredProc = "dbo.p_xmachine_lookup_machine_bans_by_puids";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_machine_lookup_list", dataTables[i]);

                    //
                    // Execute
                    // 
                    using (WstDataReader reader = ws.Execute())
                    {
                        while (reader.Read())
                        {
                            //
                            // Read the results
                            // 
                            string   consoleId  = WSClient.GetString(reader, "vc_serial_num").ToUpper();
                            Puid     puid       = (ulong) WSClient.GetInt64(reader, "bi_machine_puid");
                            HResult  reasonCode = WSClient.GetUInt32(reader, "i_reason_code");
                            DateTime banStart   = WSClient.GetDateTime(reader, "dt_start");
                            DateTime banEnd     = WSClient.GetDateTime(reader, "dt_end");

                            //
                            // Build the record
                            // 
                            MachineBanInfo info = new MachineBanInfo(
                                puid,
                                consoleId,
                                reasonCode,
                                banStart,
                                banEnd
                                );

                            //
                            // Remember the record
                            // 
                            machineBanList.Add( info );
                        }                                
                    }
                }
            }

            //
            // Return the completed lookups
            //
            return machineBanList.ToArray();
        }
    }
}

