//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupMachineInfoByMachinePuids.cs
//
// Implementation of LookupMachineInfoByMachinePuids SOAP API for XMachine FD
//
// May-12-2011 - Initial Revision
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
        public class MachineInfo
        {
            public Puid     MachinePuid;
            public String   ConsoleId;
            public Byte[]   SecondaryIdentifier;
            public DateTime ResetDate;
            public DateTime CreateDate;
            public String   FlashVersion;
            public DateTime FlashDate;
            public int      ConsoleRegion;
            public String   UpdateVersion;
            public DateTime UpdateDate;

            public MachineInfo()
            {
            }

            public MachineInfo(
                Puid     machinePuid, 
                String   consoleId,
                Byte[]   secondaryIdentifier,
                DateTime resetDate,
                DateTime createDate,
                String   flashVersion,
                DateTime flashDate,
                int      consoleRegion,
                String   updateVersion,
                DateTime updateDate
                )
            {
                MachinePuid         = machinePuid;
                ConsoleId           = consoleId;
                SecondaryIdentifier = secondaryIdentifier;
                ResetDate           = resetDate;
                CreateDate          = createDate;
                FlashVersion        = flashVersion;
                FlashDate           = flashDate;
                ConsoleRegion       = consoleRegion;
                UpdateVersion       = updateVersion;
                UpdateDate          = updateDate;
            }
        }

        [WebMethod]
        public MachineInfo[] LookupMachineInfoByMachinePuids(
            Puid[] puids
            )
        {
            HResult hr = HResult.S_OK;
            MachineInfo[] machineInfo = new MachineInfo[0];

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
                machineInfo = LookupMachineInfoByMachinePuidsImpl(puids);
                return machineInfo;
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
                    XomAreaName.log, "LookupMachineInfoByMachinePuids|{0}|{1}|{2}|{3}",
                    hr, puids.Length, machineInfo.Length, string.Join("|", puidStrings)
                );
            }
        }

        private MachineInfo[] LookupMachineInfoByMachinePuidsImpl(
            Puid[] puids
            )
        {
            ConsoleIdInfo[] consoleIdInfo = null;
            HashSet<string> consoleIdSet = new HashSet<string>();
            List<string>    consoleIdList = new List<string>();
            MachineInfo[]   machineInfo = null;

            //
            // Grab the majority of the machine info call
            // 
            machineInfo = LookupMachineInfoByMachinePuidsInternal( puids );

            //
            // Grab just the console ids from these machines
            // 
            foreach (MachineInfo info in machineInfo)
            {
                if (consoleIdSet.Contains( info.ConsoleId ) == false)
                {
                    consoleIdSet.Add( info.ConsoleId );
                    consoleIdList.Add( info.ConsoleId );
                }
            }

            //
            // Convert the console ids into the consoleidinfo. 
            // This should give us the missing secondary identifier
            // 
            consoleIdInfo = LookupMachinePuidsByConsoleIdsInternal( consoleIdList.ToArray() );

            //
            // Merge the two results set together
            // 
            foreach (MachineInfo info in machineInfo)
            {
                foreach (ConsoleIdInfo cinfo in consoleIdInfo)
                {
                    if (info.MachinePuid == cinfo.MachinePuid)
                    {
                        // These match, so remember the secondary identifier
                        info.SecondaryIdentifier = cinfo.SecondaryIdentifier;
                        break;
                    }
                }
            }

            //
            // Return the combined results
            // 
            return machineInfo;
        }

        private MachineInfo[] LookupMachineInfoByMachinePuidsInternal(
            Puid[] puids
            )
        {
            List<MachineInfo> machineInfoList = new List<MachineInfo>();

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
                        int consoleIdOrdinal     = reader.GetOrdinal("vc_serial_num");
                        int machinePuidOrdinal   = reader.GetOrdinal("bi_machine_puid");
                        int resetDateOrdinal     = reader.GetOrdinal("dt_reset_date");
                        int createDateOrdinal    = reader.GetOrdinal("dt_creation_date");
                        int flashVersionOrdinal  = reader.GetOrdinal("vc_flash_version");
                        int flashDateOrdinal     = reader.GetOrdinal("dt_flash_version_change_datetime");
                        int consoleRegionOrdinal = reader.GetOrdinal("i_console_region");
                        int updateVersionOrdinal = reader.GetOrdinal("vc_update_version");
                        int updateDateOrdinal    = reader.GetOrdinal("dt_update_version_change_datetime");

                        while (reader.Read())
                        {
                            //
                            // Read the results
                            // 
                            string   consoleId     = reader.GetString( consoleIdOrdinal );
                            Puid     puid          = (ulong) reader.GetInt64( machinePuidOrdinal );
                            DateTime resetDate     = DateTime.MinValue;
                            DateTime createDate    = DateTime.MinValue;
                            string   flashVersion  = reader.GetString( flashVersionOrdinal );
                            DateTime flashDate     = DateTime.MinValue; 
                            int      consoleRegion = reader.GetInt32( consoleRegionOrdinal );
                            string   updateVersion = reader.GetString(  updateVersionOrdinal );
                            DateTime updateDate    = DateTime.MinValue;

                            if (reader.IsDBNull( resetDateOrdinal ) == false)
                            {
                                resetDate = reader.GetDateTime( resetDateOrdinal );
                            }
                            if (reader.IsDBNull( createDateOrdinal ) == false)
                            {
                                createDate = reader.GetDateTime( createDateOrdinal );
                            }
                            if (reader.IsDBNull( flashDateOrdinal ) == false)
                            {
                                flashDate = reader.GetDateTime( flashDateOrdinal );
                            }
                            if (reader.IsDBNull( updateDateOrdinal ) == false)
                            {
                                updateDate = reader.GetDateTime( updateDateOrdinal );
                            }

                            //
                            // Build and remember the record
                            // 
                            // Note: machineInfoList is a List<> and not a
                            // HashSet<> because puids are partition specific.
                            // 
                            // That is, only a single partition will ever return
                            // data about a particular puid. Thus we don't
                            // need to check the machineInfoList for duplicates.
                            // 
                            MachineInfo info = new MachineInfo( 
                                puid, 
                                consoleId,
                                null,
                                resetDate,
                                createDate,
                                flashVersion,
                                flashDate,
                                consoleRegion,
                                updateVersion,
                                updateDate
                                );
                            machineInfoList.Add( info );
                        }
                    }
                }
            }

            //
            // Return the completed lookups
            // 
            return machineInfoList.ToArray();
        }
    }
}
