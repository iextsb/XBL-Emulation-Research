//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupBanHistoryByMachinePuids.cs
//
// Implementation of LookupBansByMachinePuids SOAP API for XMachine FD
//
// Feb-28-2011 - Initial Revision


using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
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
        public class MachineBanHistoryInfo
        {
            public Puid     MachinePuid;
            public DateTime EntryDate;
            public HResult  ReasonCode;
            public DateTime BanStart;
            public DateTime BanEnd;

            public MachineBanHistoryInfo()
            {
            }

            public MachineBanHistoryInfo(
                Puid     machinePuid, 
                DateTime entryDate,
                HResult  reasonCode, 
                DateTime banStart, 
                DateTime banEnd
                )
            {
                MachinePuid = machinePuid;
                EntryDate   = entryDate;
                ReasonCode  = reasonCode;
                BanStart    = banStart;
                BanEnd      = banEnd;
            }
        }

        [WebMethod]
        public MachineBanHistoryInfo[] LookupBanHistoryByMachinePuid(
             Puid puid,
             DateTime? since
            )
        {
            MachineBanHistoryInfo[] machineBanhistory = new MachineBanHistoryInfo[0];
            HResult hr                                = HResult.S_OK;

            if (since.HasValue == true && since.Value < (DateTime) SqlDateTime.MinValue)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "Invalid since:{0}",
                    since.Value
                    );
            }

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                machineBanhistory = LookupBanHistoryByMachinePuidInternal(puid, since);

                return machineBanhistory;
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
                    XomAreaName.log, "LookupBanHistoryByMachinePuid|{0}|{1}|{2}",
                    hr, puid, machineBanhistory.Length
                );
            }
        }

        public MachineBanHistoryInfo[] LookupBanHistoryByMachinePuidInternal(
            Puid puid,
            DateTime? since
            )
        {
            List<MachineBanHistoryInfo> machineBanHistoryList = new List<MachineBanHistoryInfo>();

            //
            // Use webstore to lookup the relevant rows
            // 
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                //
                // Craft the webstore call
                // 
                ws.ClearParameters();
                ws.StoredProc = "dbo.p_xmachine_lookup_ban_history_by_puid";
                ws.SetHashVal(puid);
                ws.Parameters.AddWithValue("@bi_machine_puid", (long) puid);
                ws.AddParameter(ParamType.RETVAL, "@RETVAL", (int) HResult.S_OK );

                if (since != null) ws.Parameters.AddWithValue("@dt_since", since);

                //
                // Execute
                // 
                using (WstDataReader reader = ws.Execute())
                {
                    HResult hr = (uint) ws.GetIntParameter("@RETVAL");
                    if (hr.IsFailure())
                    {
                        throw new XRLExceptionWithoutEvent(
                            hr,
                            "Invalid puid:{0}",
                            puid
                            );
                    }

                    while (reader.Read())
                    {
                        //
                        // Read the results
                        // 
                        Puid machinePuid = (ulong)WSClient.GetInt64(reader, "bi_machine_puid");
                        DateTime entryDate = WSClient.GetDateTime(reader, "dt_timestamp");
                        HResult reasonCode = WSClient.GetUInt32(reader, "i_reason_code");
                        DateTime banStart = WSClient.GetDateTime(reader, "dt_start");
                        DateTime banEnd = WSClient.GetDateTime(reader, "dt_end");

                        //
                        // Build the record
                        // 
                        MachineBanHistoryInfo info = new MachineBanHistoryInfo(
                            machinePuid,
                            entryDate,
                            reasonCode,
                            banStart,
                            banEnd
                            );

                        //
                        // Remember the record
                        // 
                        machineBanHistoryList.Add(info);
                    }
                }
            }

            //
            // Return the completed lookups
            //
            return machineBanHistoryList.ToArray();
        }
    }
}

