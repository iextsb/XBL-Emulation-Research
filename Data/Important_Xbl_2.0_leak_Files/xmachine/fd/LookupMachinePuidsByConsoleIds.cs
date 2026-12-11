//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupMachinePuidsByConsoleIds.cs
//
// Implementation of LookupMachinePuidsByConsoleIds SOAP API for XMachine FD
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
        public class ConsoleIdInfo
        {
            public Puid   MachinePuid;
            public String ConsoleId;
            public Byte[] SecondaryIdentifier;

            public ConsoleIdInfo()
            {
            }

            public ConsoleIdInfo(Puid machinePuid, String consoleId, Byte[] secondaryIdentifier)
            {
                MachinePuid         = machinePuid;
                ConsoleId           = consoleId;
                SecondaryIdentifier = secondaryIdentifier;
            }
        }

        [WebMethod]
        public ConsoleIdInfo[] LookupMachinePuidsByConsoleIds(
            string[] consoleIds
            )
        {
            ConsoleIdInfo[] consoleIdInfo = new ConsoleIdInfo[0];
            HResult         hr            = HResult.S_OK;

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( consoleIds, "consoleIds" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                // Validate Puids 
                consoleIds = ConsoleIds.Validate(consoleIds, false);

                // ConsoleId -> PUIDs
                consoleIdInfo = LookupMachinePuidsByConsoleIdsInternal(consoleIds);
                return consoleIdInfo;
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
                // we log the API, the result (an hr), the number of things
                // they asked for, the number they got  back  and  the  ids
                Xom.Log(
                    XomAreaName.log, "LookupMachinePuidsByConsoleIds|{0}|{1}|{2}|{3}",
                    hr, consoleIds.Length, consoleIdInfo.Length, string.Join("|", consoleIds)
                    );
            }
        }

        private ConsoleIdInfo[] LookupMachinePuidsByConsoleIdsInternal(
            string[] consoleIds
            )
        {
            List<ConsoleIdInfo> consoleIdInfoList = new List<ConsoleIdInfo>();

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
                    ws.StoredProc = "dbo.p_xmachine_lookup_puids_by_console_ids";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_console_lookup_list", dataTables[i]);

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
                            string consoleId   = WSClient.GetString(reader, "vc_console_id").ToUpper();
                            byte[] secondaryId = WSClient.GetBytes(reader, "bin_cert_hash");
                            Puid   machinePuid = (ulong) WSClient.GetInt64(reader, "bi_machine_puid");

                            //
                            // Build and remember the record.
                            // 
                            // Note consoleIdList is a List<> and not a 
                            // HashSet<> because console ids are partition
                            // specific.
                            // 
                            // That is, only a single partition will
                            // ever return data about a particular console
                            // id. Thus we don't need to check for
                            // duplicates.
                            // 
                            ConsoleIdInfo info = new ConsoleIdInfo( 
                                machinePuid, 
                                consoleId, 
                                secondaryId 
                                );
                            consoleIdInfoList.Add( info );
                        }
                    }
                }
            }

            //
            // Return the completed lookups
            // 
            return consoleIdInfoList.ToArray();
        }
    }
}

