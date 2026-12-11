//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// BanMachinePuids.cs
//
// Implementation of BanMachinesPuids SOAP API for XMachine FD
//
// Jan-13-2011 - Initial Revision
// Jan-24-2011 - Split into WebMethod and Internal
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
        public class MachinePuidResult
        {
            public Puid    MachinePuid;
            public HResult Result;

            public MachinePuidResult()
            {
            }

            public MachinePuidResult(Puid machinePuid, HResult result)
            {
                MachinePuid = machinePuid;
                Result      = result;
            }
        }

        [WebMethod]
        public MachinePuidResult[] BanMachinePuids(
            Puid[]   puids,
            HResult  reasonCode,
            DateTime banStart,
            DateTime banEnd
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

                machinePuidResults = BanMachinePuidsImpl( puids, reasonCode, banStart, banEnd );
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
                                "BanMachinePuids",
                                result.MachinePuid.ToString(),
                                reasonCode.ToString(),
                                banStart.ToString(),
                                banEnd.ToString(),
                                result.Result.ToString(),
                                HttpContext.Current.Request.UserHostAddress }
                            )
                        );
                }
            }
        }

        private MachinePuidResult[] BanMachinePuidsImpl(
            Puid[]   puids,
            HResult  reasonCode,
            DateTime banStart,
            DateTime banEnd
            )
        {
            bool                    hasPcPuids      = false;
            HashSet<Puid>           failedPuidsSet  = new HashSet<Puid>();
            HashSet<Puid>           uniquePuidsSet  = new HashSet<Puid>();
            List<MachinePuidResult> banResultsList  = new List<MachinePuidResult>();
            List<Puid>              uniquePuidsList = new List<Puid>();
            Puid[]                  failedPuids     = new Puid[0];

            //
            // Sanity Checks
            //    1 --- ReasonCode must be an HResult failure code
            //    2 --- BanStart must occur before BanEnd
            //    3 --- BanStart must be convertable to SqlDateTime format
            // 
            if (reasonCode.IsFailure() == false)
            {   
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid ReasonCode: {0}", 
                    reasonCode
                    );    
            }
            if (banEnd < banStart)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "BanEnd:{0} < BanStart:{1}",
                    banEnd,
                    banStart
                    );
            }
            if (banStart < (DateTime) SqlDateTime.MinValue)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid BanStart:{0}",
                    banStart
                    );
            }

            //
            // Unique Puid list 
            // 
            puids = Utilities.UniqueIds<Puid>(puids);

            //
            // Sanity Check Machine Puis and determine if any PC puids are present
            // 
            hasPcPuids = Utilities.CheckForPcMachinePuids( puids, reasonCode, banStart, banEnd );

            //
            // Generate a duplicate free set of puids
            // 
            Utilities.UniqueAdd( puids, uniquePuidsSet, uniquePuidsList );

            //
            // If we have some PC machines, determine
            // the tokens that were used and ban them
            // 
            // This will also ban all machines associated with
            // that token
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
                    // Determine a unique set of pc tokens (in encoded form)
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
                    // in the list of PCs to ban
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
                // Ban the tokens but remember which failed
                // 
                string[] failedEncodedTokens = BanPcTokensInternal(
                    pcTokens,
                    true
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
            // Ban the all the machines we have calculated
            // 
            failedPuids = BanMachinePuidsInternal(
                uniquePuidsList.ToArray(),
                reasonCode,
                banStart,
                banEnd
                );
            Utilities.UniqueAdd( failedPuids, failedPuidsSet );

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

        private Puid[] BanMachinePuidsInternal(
            Puid[]   puids,
            HResult  reasonCode,
            DateTime banStart,
            DateTime banEnd
        )
        {
            List<Puid> failedPuids = new List<Puid>();

            //
            // Use Webstore to update the relevant rows
            //
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                HResult     hr         = HResult.S_OK;
                DataTable[] dataTables = Utilities.PuidsToDataTables(ws, puids, true); 
                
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
                    ws.StoredProc = "dbo.p_xmachine_update_machine_ban";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_machine_list", dataTables[i]);
                    ws.AddParameter(ParamType.INPUT, "@i_reason_code", reasonCode);
                    ws.AddParameter(ParamType.INPUT, "@dt_start", banStart);
                    ws.AddParameter(ParamType.INPUT, "@dt_end",   banEnd);
                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", hr );

                    // Execute
                    WstDataReader reader = null;
                    bool queryIsFailed = false;
                    try
                    {
                        reader = ws.Execute();

                        // Check the return
                        hr = (uint) ws.GetIntParameter("@RETVAL");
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
                            "BanMachinePuidsInternal Exception: " + e.ToString()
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

