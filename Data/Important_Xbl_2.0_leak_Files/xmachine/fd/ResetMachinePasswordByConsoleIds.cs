//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// ResetMachinePasswordByConsoleIds.cs
//
// Implementation of ResetMachinePasswordByConsoleIds SOAP API for XMachine FD
//
// Jan-30-2011 - Initial Revision
// 

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
using System.Web;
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
        [WebMethod]
        public ConsoleIdResult[] ResetMachinePasswordByConsoleIds(
            string[] consoleIds
            )
        {
            ConsoleIdResult[] consoleIdResults = new ConsoleIdResult[0];

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( consoleIds, "consoleIds" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                consoleIdResults = ResetMachinePasswordByConsoleIdsImpl( consoleIds );
                return consoleIdResults;
            }
            catch (Exception e)
            {
                if ((e is XRLExceptionWithoutEvent) == false)
                {
                    FrontEndApp.LogException(e);
                }
                throw;
            }
            finally
            {
                foreach (ConsoleIdResult result in consoleIdResults)
                {
                    Xom.Log(
                        XomAreaName.log,
                        string.Join(
                            "|",
                            new string[] {
                                "ResetMachinePasswordByConsoleIds",
                                result.ConsoleId,
                                result.Result.ToString(),
                                HttpContext.Current.Request.UserHostAddress }
                            )
                        );
                }
            }
        }

        private ConsoleIdResult[] ResetMachinePasswordByConsoleIdsImpl(
            string[] consoleIds
            )
        {
            ConsoleIdInfo[]       consoleIdList    = new ConsoleIdInfo[0];
            HashSet<String>       consoleIdsSet    = new HashSet<String>();
            HashSet<String>       failedIdsSet     = new HashSet<String>();
            List<ConsoleIdResult> resetResultsList = new List<ConsoleIdResult>();
       
            //
            // Verify that the console ids are correctly formatted Xbox 360
            // console ids. We don't want to populate our database with 
            // invalid entries.
            // 
            consoleIds = ConsoleIds.Validate(consoleIds, true);

            //
            // Convert the console ids into machine puids
            // 
            try 
            {
                consoleIdList = LookupMachinePuidsByConsoleIdsInternal(consoleIds);
                if (consoleIdList.Length == 0)
                {
                    throw new XRLExceptionWithoutEvent(
                        HResult.E_FAIL,
                        "Could not convert console ids to machine puids"
                        );
                }
            }
            catch (Exception e)
            {
                HResult hr = XblException.GetHResult(e);

                return Array.ConvertAll<string,ConsoleIdResult>(
                    consoleIds,
                    ( u => new ConsoleIdResult( u, hr ) )
                    );
            }

            //
            // Build a Hashset of the console ids with machine puids. 
            // Any console ids not in the list will be considered to
            // have failed
            // 
            Utilities.UniqueAdd( 
                Array.ConvertAll(
                    consoleIdList,
                    ( u => (string) u.ConsoleId )
                    ), 
                consoleIdsSet 
                );
            foreach (String id in consoleIds)
            {
                if (consoleIdsSet.Contains(id) == true)
                {
                    continue;
                }
                failedIdsSet.Add(id);
            }

            //
            // Reset all the console ids we have found
            // 
            String[] tempFailedIdsList;
            tempFailedIdsList = ResetMachinePasswordByConsoleIdsInternal(
                consoleIds
                );
            Utilities.UniqueAdd( tempFailedIdsList, failedIdsSet );

            //
            // Reset the machine puids
            // 
            Puid[] machinePuids = Array.ConvertAll(
                consoleIdList,
                ( u => (Puid) u.MachinePuid )
                );
            HashSet<Puid> failedPuidsSet = new HashSet<Puid>();

            //
            // Update t_machines.dt_reset_date
            // 
            Puid[] failedPuids = ResetMachinePasswordDateByMachinePuidsInternal(
                machinePuids
                );
            Utilities.UniqueAdd( failedPuids, failedPuidsSet );

            //
            // Corrolate failures back to ConsoleIds
            // 
            foreach (ConsoleIdInfo info in consoleIdList)
            {
                if (failedIdsSet.Contains(info.ConsoleId) == true)
                {
                    continue;
                }
                if (failedPuidsSet.Contains(info.MachinePuid) == true)
                {
                    failedIdsSet.Add(info.ConsoleId);
                }
            }

            //
            // Build and return the outcome
            // 
            foreach (String id in consoleIds)
            {
                ConsoleIdResult resetResult = new ConsoleIdResult(
                    id,
                    (failedIdsSet.Contains( id ) == false ? HResult.S_OK : HResult.E_FAIL)
                    );
                resetResultsList.Add( resetResult );
            }
            return resetResultsList.ToArray();
        }

        private string[] ResetMachinePasswordByConsoleIdsInternal(
            string[] consoleIds
        )
        {
            List<String> failedIds = new List<String>();

            //
            // Use Webstore to update the relevant rows
            //
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                HResult     hr            = HResult.S_OK;
                DataTable[] consoleTables = Utilities.ConsoleIdsToDataTables(ws, consoleIds, false);

                //
                // Determine a random IV and KEY for all of these consoles. It probably is
                // okay if all the consoles share the same IV and KEY since it would be
                // almost impossible to guess one
                // 
                Random rnd = new Random( unchecked((int) DateTime.Now.Ticks) );

                byte[] iv  = new Byte[16];
                byte[] key = new Byte[16];

                rnd.NextBytes( iv );
                rnd.NextBytes( key );

                //
                // Update records across all the partitions for the console ids
                // 
                for (int i = 0; i < consoleTables.Length; ++i)
                {
                    // Skip over partitions with no work
                    if (consoleTables[i] == null)
                    {
                        continue;
                    }

                    // Build the parameters
                    ws.ClearParameters();
                    ws.StoredProc = "dbo.p_xmachine_reset_password_machine";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_console_reset_list", consoleTables[i]);
                    ws.AddParameter("@bin_iv", iv );
                    ws.AddParameter("@bin_key", key );
                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", hr );

                    // Execute
                    try
                    {
                        ws.ExecuteNonQuery();

                        // Check the return
                        hr = (uint) ws.GetIntParameter("@RETVAL");
                        if (hr.IsFailure())
                        {
                            throw new XRLExceptionWithoutEvent(
                                hr,
                                "p_xmachine_reset_password_machine() failed"
                                );
                        }
                    }
                    catch (Exception e)
                    {
                        Xom.Trace(
                            XomAreaName.xmachine,
                            LogLevel.L_WARNING,
                            "ResetMachinePasswordByConsoleIdsInternal Exception: " + e.ToString()
                            );

                        // Remember which console ids we failed on
                        foreach (DataRow row in consoleTables[i].Rows)
                        {
                            failedIds.Add( ( (string) row["vc_console_id"]).ToUpper() );
                        }
                    }
                }
            }
            return failedIds.ToArray();
        }

        private Puid[] ResetMachinePasswordDateByMachinePuidsInternal(
            Puid[] puids
            )
        {
            List<Puid> failedPuids = new List<Puid>();

            //
            // Use Webstore to update the relevant rows
            //
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                HResult     hr         = HResult.S_OK;
                DataTable[] dataTables = Utilities.PuidsToDataTables(ws, puids, false);

                //
                // Update records across all the partitions
                // 
                for (int i = 0; i < dataTables.Length; ++i)
                {
                    // Skip over partitions with no work
                    if (dataTables[i] == null)
                    {
                        continue;
                    }

                    // Build the parameters
                    ws.ClearParameters();
                    ws.StoredProc = "dbo.p_xmachine_reset_machine";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_machine_reset_list", dataTables[i]);
                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", hr );

                    // Execute
                    try
                    {
                        ws.ExecuteNonQuery();

                        // Check the return
                        hr = (uint) ws.GetIntParameter("@RETVAL");
                        if (hr.IsFailure())
                        {
                            throw new XRLExceptionWithoutEvent(
                                hr,
                                "p_xmachine_reset_password() failed"
                                );
                        }
                    }
                    catch (Exception e)
                    {
                        Xom.Trace(
                            XomAreaName.xmachine,
                            LogLevel.L_WARNING,
                            "ResetMachinePasswordDateByMachinePuidsInternal Exception: " + e.ToString()
                            );

                        // Remember which Puids we failed on
                        foreach (DataRow row in dataTables[i].Rows)
                        {
                            failedPuids.Add( (Puid) (long) row["bi_machine_puid"] );
                        }
                    }
                }
            }
            return failedPuids.ToArray();
        }
    }
}

