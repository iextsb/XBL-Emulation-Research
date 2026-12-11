//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupBansByConsoleIds.cs
//
// Implementation of LookupBansByConsoleIds SOAP API for XMachine FD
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
        public class ConsoleBanInfo
        {
            public String   ConsoleId;
            public HResult  ReasonCode;
            public DateTime BanStart;
            public DateTime BanEnd;

            public ConsoleBanInfo()
            {
            }

            public ConsoleBanInfo(
                String consoleId, 
                HResult reasonCode, 
                DateTime banStart, 
                DateTime banEnd
                )
            {
                ConsoleId  = consoleId;
                ReasonCode = reasonCode;
                BanStart   = banStart;
                BanEnd     = banEnd;
            }
        }

        [WebMethod]
        public ConsoleBanInfo[] LookupConsoleBansByConsoleIds(
            string[] consoleIds
            )
        {
            ConsoleBanInfo[] consoleBans = new ConsoleBanInfo[0];
            HResult          hr          = HResult.S_OK;

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( consoleIds, "consoleIds" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                // Sanity check the console ids (xbox360 only)
                consoleIds = ConsoleIds.Validate(consoleIds, true);

                // ConsoleBans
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
                Xom.Log(
                    XomAreaName.log, "LookupBansByConsoleIds|{0}|{1}|{2}|{3}",
                    hr, consoleIds.Length, consoleBans.Length, string.Join("|", consoleIds)
                );
            }
        }

        [WebMethod]
        public MachineBanInfo[] LookupMachineBansByConsoleIds(
            string[] consoleIds
            )
        {
            HResult          hr          = HResult.S_OK;
            MachineBanInfo[] machineBans = new MachineBanInfo[0];

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( consoleIds, "consoleIds" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                // Sanity check the console ids 
                consoleIds = ConsoleIds.Validate(consoleIds, false);

                // Console Ids to Puids
                ConsoleIdInfo[] consoleIdInfo = LookupMachinePuidsByConsoleIdsInternal(consoleIds);

                // Unique Puids
                Puid[] puids = Utilities.UniqueIds(
                    Array.ConvertAll<ConsoleIdInfo, Puid>(
                        consoleIdInfo, 
                        (u => u.MachinePuid)
                        )
                    );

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
                Xom.Log(
                    XomAreaName.log, "LookupMachineBansByConsoleIds|{0}|{1}|{2}|{3}",
                    hr, consoleIds.Length, machineBans.Length, string.Join("|", consoleIds)
                );
            }
        }

        private ConsoleBanInfo[] LookupBansByConsoleIdsInternal(
            string[] consoleIds
            )
        {
            List<ConsoleBanInfo> consoleBanList = new List<ConsoleBanInfo>();

            //
            // Use webstore to lookup the relevant rows
            // 
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                DataTable[] dataTables = Utilities.ConsoleIdsToDataTables(ws, consoleIds, false);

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
                    ws.StoredProc = "dbo.p_xmachine_lookup_console_bans_by_console_ids";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_console_lookup_list", dataTables[i]);

                    //
                    // Execute
                    // 
                    using (WstDataReader reader = ws.Execute())
                    {
                        //
                        // First result set is the console ban information
                        // 
                        while (reader.Read())
                        {
                            //
                            // Read the results
                            // 
                            string consoleId = WSClient.GetString(reader, "vc_console_id").ToUpper();
                            HResult reasonCode = WSClient.GetUInt32(reader, "i_reason_code");
                            DateTime banStart = WSClient.GetDateTime(reader, "dt_since");
                            DateTime banEnd = DateTime.MaxValue;

                            //
                            // Build the record
                            // 
                            ConsoleBanInfo info = new ConsoleBanInfo(
                                consoleId,
                                reasonCode,
                                banStart,
                                banEnd
                                );

                            //
                            // Remember the record
                            // 
                            consoleBanList.Add(info);
                        }
                    }
                }
            }

            return consoleBanList.ToArray();
        }
    }
}
