//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// UnbanMachinePuids.cs
//
// Implementation of UnbanMachinesPuids SOAP API for XMachine FD
//
// Jan-19-2011 - Initial Revision
// Jan-24-2011 - Split into WebMethod and Internal
// 

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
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
        public MachinePuidResult[] UnbanMachinePuids(
            Puid[]   puids,
            HResult  reasonCode
        )
        {
            MachinePuidResult[] machinePuidResults = new MachinePuidResult[0];

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( puids, "machinePuids" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                machinePuidResults = UnbanMachinePuidsImpl( puids, reasonCode );
                return machinePuidResults;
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
                foreach (MachinePuidResult result in machinePuidResults)
                {
                    Xom.Log(
                        XomAreaName.log,
                        string.Join(
                            "|",
                            new string[] {
                                "UnbanMachinePuids",
                                result.MachinePuid.ToString(),
                                reasonCode.ToString(),
                                result.Result.ToString(),
                                HttpContext.Current.Request.UserHostAddress }
                            )
                        );
                }
            }
        }

        private MachinePuidResult[] UnbanMachinePuidsImpl(
            Puid[]   puids,
            HResult  reasonCode
            )
        {
            bool                    hasPcPuids      = false;
            HashSet<string>         failedIdsSet    = new HashSet<string>();
            HashSet<Puid>           failedPuidsSet  = new HashSet<Puid>();
            HashSet<Puid>           uniquePuidsSet  = new HashSet<Puid>();
            List<MachinePuidResult> banResultsList  = new List<MachinePuidResult>();
            List<Puid>              uniquePuidsList = new List<Puid>();
            MachinePuidInfo[]       machinePuidInfo = new MachinePuidInfo[0];
            Puid[]                  failedPuids     = new Puid[0];
            string[]                failedIds       = new string[0];

            //
            // Sanity Checks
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
            // Unique Puid list
            //                 
            puids = Utilities.UniqueIds<Puid>(puids);

            //
            // Sanity Check Machine Puids and determine if any PC puids are present
            // 
            hasPcPuids = Utilities.CheckForPcMachinePuids( puids, reasonCode, DateTime.MinValue, DateTime.MaxValue );

            //
            // Generate a duplicate free set of puids
            // 
            Utilities.UniqueAdd(puids, uniquePuidsSet, uniquePuidsList);

            //
            // Generate a list of of console ids. We will need
            // this when we reset the machine accounts
            // 
            try
            {
                machinePuidInfo = LookupConsoleIdsByMachinePuidsInternal( 
                    uniquePuidsList.ToArray() 
                    );
            }
            catch (Exception e)
            {
                HResult hr = XblException.GetHResult(e);

                return Array.ConvertAll<Puid,MachinePuidResult>(
                    puids,
                    ( u => new MachinePuidResult( u, hr ) )
                    );
            }

            //
            // If we have some PC machines, determine
            // the tokens that were used and unban them.
            // 
            // This will also unban all machines associated
            // with that token
            // 
            if (hasPcPuids == true)
            {
                byte[][]              pcTokens    = new byte[0][];
                PcTokenInfoInternal[] pcTokenList = new PcTokenInfoInternal[0];

                try
                {
                    //
                    // Convert the list of PC Puids into the complete list of 
                    // puids and tokens
                    // 
                    pcTokenList = LookupPcMachinePuidsByMachinePuidsInternal(
                        uniquePuidsList.ToArray()
                        );

                    //
                    // Determine a unique set of pc tokens
                    // 
                    HashSet<string> uniqueEncodedPcTokensSet = new HashSet<string>();
                    Utilities.UniqueAdd( 
                        Array.ConvertAll( pcTokenList, ( u => (string) u.EncodedHash ) ),
                        uniqueEncodedPcTokensSet
                        );

                    string[] encodedPcTokens = new string[uniqueEncodedPcTokensSet.Count];
                    uniqueEncodedPcTokensSet.CopyTo( encodedPcTokens );

                    //
                    // Convert back to a byte representation
                    // 
                    pcTokens = Array.ConvertAll(
                        encodedPcTokens,
                        ( u => (byte[]) Convert.FromBase64String( u ) )
                        );

                    //
                    // Look at each PC puid and make sure that it is 
                    // in the list of PCs to unban
                    // 
                    Utilities.UniqueAdd( 
                        Array.ConvertAll( pcTokenList, ( u => (Puid) u.MachinePuid ) ),
                        uniquePuidsSet,
                        uniquePuidsList
                        );
                }
                catch (Exception e)
                {
                    HResult hr = XblException.GetHResult(e);

                    return Array.ConvertAll<Puid,MachinePuidResult>(
                        uniquePuidsList.ToArray(),
                        ( u => new MachinePuidResult( u, hr ) )
                        );
                }

                //
                // Unban the tokens but remember which failed
                // 
                string[] failedEncodedTokens = BanPcTokensInternal(
                    pcTokens,
                    false
                    );

                //
                // Corrolate the failures back to Puids
                // 
                HashSet<string> failedEncodedTokensSet = new HashSet<string>();
                Utilities.UniqueAdd( failedEncodedTokens, failedEncodedTokensSet );

                foreach (PcTokenInfoInternal info in pcTokenList)
                {
                    if (failedPuidsSet.Contains(info.MachinePuid) == true)
                    {
                        continue;
                    }
                    if (failedEncodedTokensSet.Contains(info.EncodedHash) == true)
                    {
                        failedPuidsSet.Add(info.MachinePuid);
                    }
                }
            }

            //
            // Unban all the machines
            // 
            failedPuids = UnbanMachinePuidsInternal(
                uniquePuidsList.ToArray(),
                reasonCode
                );
            Utilities.UniqueAdd( failedPuids, failedPuidsSet );

            //
            // In order to deal with the possibility that an unbanned
            // machine also has a console ban against it, we need to 
            // reset all of the machine accounts as well
            // 
            failedPuids = ResetMachinePasswordDateByMachinePuidsInternal(
                uniquePuidsList.ToArray()
                );
            Utilities.UniqueAdd( failedPuids, failedPuidsSet );

            failedIds = ResetMachinePasswordByConsoleIdsInternal(
                Array.ConvertAll(
                    machinePuidInfo,
                    ( u => (string) u.ConsoleId )
                    )
                );
            Utilities.UniqueAdd( failedIds, failedIdsSet );

            //
            // Convert all the failed console ids back to machine puids
            // 
            foreach (MachinePuidInfo info in machinePuidInfo)
            {
                if (failedIdsSet.Contains(info.ConsoleId) == false)
                {
                    continue;
                }
                if (failedPuidsSet.Contains(info.MachinePuid) == false)
                {
                    failedPuidsSet.Add( info.MachinePuid );
                }
            }

            //
            // Build and return the outcome
            // 
            foreach (Puid puid in uniquePuidsSet)
            {
                MachinePuidResult banResult = new MachinePuidResult(
                    puid,
                    (failedPuidsSet.Contains( puid ) == false ? HResult.S_OK : HResult.E_FAIL)
                    );
                banResultsList.Add(banResult);
            }
            return banResultsList.ToArray();
        }

        private Puid[] UnbanMachinePuidsInternal(
            Puid[]   puids,
            HResult  reasonCode
            )
        {
            List<Puid> failedPuids = new List<Puid>();

            //
            // Use Webstore to update the relevant rows
            //
            using (WSClient _ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                HResult     hr         = HResult.S_OK;
                DataTable[] dataTables = Utilities.PuidsToDataTables(_ws, puids, true);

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
                    _ws.ClearParameters();
                    _ws.StoredProc = "dbo.p_xmachine_undo_machine_ban";
                    _ws.PhysicalPartition = i;
                    _ws.Parameters.AddWithValue("@xmachine_machine_list", dataTables[i]);
                    _ws.AddParameter(ParamType.INPUT, "@i_reason_code", reasonCode);
                    _ws.AddParameter(ParamType.RETVAL, "@RETVAL", hr );

                    // Execute
                    WstDataReader reader = null;
                    bool queryIsFailed = false;
                    try
                    {
                        reader = _ws.Execute();

                        // Check the return
                        hr = (uint) _ws.GetIntParameter("@RETVAL");
                        if (hr.IsFailure())
                        {
                            queryIsFailed = true;
                        }
                    }
                    catch (Exception e)
                    {
                        queryIsFailed = true;
                        Xom.Trace(
                            XomAreaName.xmachine,
                            LogLevel.L_WARNING,
                            "UnBanMachinePuidsInternal Exception: " + e.ToString()
                            );
                    }

                    if (queryIsFailed)
                    {
                        // If the whole query failed, add all of the puids to the failed list
                        foreach (DataRow row in dataTables[i].Rows)
                        {
                            failedPuids.Add( (Puid) (long) row["bi_machine_puid"] );
                        }
                    }

                    if (reader != null)
                    {
                        using (reader)
                        {
                            // First result set is a list of failed puids
                            while (reader.Read())
                            {
                                Puid machinePuid = (ulong) WSClient.GetInt64(reader, "bi_machine_puid");
                                if (!failedPuids.Contains(machinePuid))
                                {
                                    failedPuids.Add(machinePuid);
                                }
                            }
                        }
                    }
                }
            }
            return failedPuids.ToArray();
        }
    }
}

