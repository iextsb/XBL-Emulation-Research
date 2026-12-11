//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupMachinePuidByConsoleIdAndXuid.cs
//
// Implementation of LookupMachinePuidByConsoleIdAndXuid SOAP API for XMachine FD
//
// Feb-01-2011 - Initial Revision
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

using xonline.core.history;

using Microsoft.Webstore.WstClient;

namespace xonline.server.xmachine.fd
{
    public partial class XMachine
    {
        [WebMethod]
        public ConsoleIdInfo[] LookupMachinePuidByConsoleIdAndXuid(
            string consoleId,
            Puid   userId
        )
        {
            ConsoleIdInfo[] consoleIdInfo = new ConsoleIdInfo[0];
            HResult         hr            = HResult.S_OK;

            // Validate the console id is non null since the logging code will break otherwise
            if (consoleId == null)
            {
                throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_INVALID_REQUEST,"Null consoleId");
            }

            try
            {
                string[] consoleIds = new string[1];

                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                // Pull up the details on this console id
                consoleIds[0] = ConsoleIds.Validate( consoleId, false );
                consoleIdInfo = LookupMachinePuidsByConsoleIdsInternal(consoleIds);

                // If the answer is obvious, then don't bother with the user lookup
                if (consoleIdInfo.Length < 2)
                {
                    return consoleIdInfo;
                }

                // Grab the user - machine history for this user with all the details. This
                // should provide the list of machine puids that this user has been on.
                UserMachineHistory userMachineHistory = new UserMachineHistory( userId, null, null, true );
                List<ConsoleIdInfo> consoleIdInfoList = new List<ConsoleIdInfo>();

                if (userMachineHistory != null && userMachineHistory.Details != null)
                {
                    // Loop thru each of the possible consoles and find the most recently used by the user
                    // The list is sorted in decending order, so it should be an issue of finding
                    // the fist matching entry
                    for (int i = 0; i < userMachineHistory.Details.Length; ++i)
                    {
                        foreach (ConsoleIdInfo info in consoleIdInfo)
                        {
                            if (info.MachinePuid == userMachineHistory.Details[i].MachinePuid)
                            {
                                consoleIdInfoList.Add( info );
                                break;
                            }
                        }
                        if (consoleIdInfoList.Count > 0)
                        {
                            break;
                        }
                    }
                }

                // Return the matching set
                consoleIdInfo = consoleIdInfoList.ToArray();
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
                    XomAreaName.log, "LookupMachinePuidByConsoleIdAndXuid|{0}|1|{1}|{2}|{3}",
                    hr, consoleIdInfo.Length, userId, consoleId
                );
            }
        }
    }
}

