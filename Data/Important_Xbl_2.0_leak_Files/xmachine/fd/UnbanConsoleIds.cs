//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// UnbanConsoleIds.cs
//
// Implementation of UnbanConsoleIds SOAP API for XMachine FD
//
// Jan-19-2011 - Initial Revision
// Jan-24-2011 - Split into WebMethod and Internal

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
        public ConsoleIdResult[] UnbanConsoleIds(
            string[] consoleIds,
            HResult  reasonCode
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

                consoleIdResults = UnbanConsoleIdsImpl( consoleIds, reasonCode );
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
                                "UnbanConsoleIds",
                                result.ConsoleId,
                                reasonCode.ToString(),
                                result.Result.ToString(),
                                HttpContext.Current.Request.UserHostAddress }
                            )
                        );
                }
            }
        }

        private ConsoleIdResult[] UnbanConsoleIdsImpl(
            string[] consoleIds,
            HResult  reasonCode
            )
        {
            ConsoleIdInfo[]       consoleIdList  = new ConsoleIdInfo[0];
            HashSet<string>       failedIdsSet   = new HashSet<string>();
            List<ConsoleIdResult> banResultsList = new List<ConsoleIdResult>();

            //
            // Sanity Checks:
            //    1 --- ReasonCode must be an HResult failure code or 0
            // 
            if (reasonCode.IsFailure() == false && reasonCode.IsOk() == false)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid ReasonCode: {0}", 
                    reasonCode
                    );    
            }
    
            //
            // Verify that the console ids are correctly formated Xbox 360
            // console ids. We don't want to populate our database with
            // invalid entries
            // 
            consoleIds = ConsoleIds.Validate(consoleIds, true);

            //
            // Convert the console ids into machine puids
            //
            try 
            {
                consoleIdList = LookupMachinePuidsByConsoleIdsInternal(consoleIds);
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
            // If we have any machine puids, attempt to unban them
            // 
            if (consoleIdList.Length > 0)
            {
                HashSet<Puid> machinePuidsSet  = new HashSet<Puid>();
                List<Puid>    machinePuidsList = new List<Puid>();

                Utilities.UniqueAdd(
                    Array.ConvertAll( consoleIdList, ( u => (Puid) u.MachinePuid ) ),
                    machinePuidsSet,
                    machinePuidsList
                    );

                Puid[] failedPuids = UnbanMachinePuidsInternal(
                    machinePuidsList.ToArray(),
                    reasonCode
                    );

                //
                // Remember failures
                // 
                HashSet<Puid> failedPuidsSet = new HashSet<Puid>();
                Utilities.UniqueAdd( failedPuids, failedPuidsSet );

                //
                // Corrolate to ConsoleId failures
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
            }

            //
            // Unban all the console ids that we have found
            // 
            string[] tempFailedIdsList = UnbanConsoleIdsInternal(
                consoleIds,
                reasonCode
                );
            Utilities.UniqueAdd( tempFailedIdsList, failedIdsSet );

            //
            // Build and return the outcome
            // 
            foreach (string id in consoleIds)
            {
                ConsoleIdResult banResult = new ConsoleIdResult(
                    id,
                    (failedIdsSet.Contains( id ) == false ? HResult.S_OK : HResult.E_FAIL)
                    );
                banResultsList.Add( banResult );
            }
            return banResultsList.ToArray();
        }

        private
        string[] 
        UnbanConsoleIdsInternal(
            string[] consoleIds,
            HResult  reasonCode
            )
        {
            List<string> failedList = new List<string>();

            //
            // Use Webstore to update the relevant rows
            //
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                HResult     hr            = HResult.S_OK;
                DataTable[] consoleTables = Utilities.ConsoleIdsToDataTables(ws, consoleIds, true);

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
                    ws.StoredProc = "dbo.p_xmachine_undo_console_ban";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_console_list", consoleTables[i]);
                    ws.AddParameter(ParamType.INPUT, "@i_reason_code", reasonCode);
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
                                "p_xmachine_undo_console_ban() failed"
                                );
                        }
                    }
                    catch (Exception)
                    {
                        // Remember which console ids we failed on
                        foreach (DataRow row in consoleTables[i].Rows)
                        {
                            failedList.Add( ( (string) row["vc_console_id"]).ToUpper() );
                        }
                    }
                }
            }
            return failedList.ToArray();
        }
    }
}

