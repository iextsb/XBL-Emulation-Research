//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupMachinePuidsByConsoleIdAndSCode.cs
//
// Implementation of LookupMachinePuidsByConsoleIdAndSCode SOAP API for XMachine FD
//
// Feb-15-2011 - Initial Revision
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
        public ConsoleIdInfo[] LookupMachinePuidsByConsoleIdAndSCode(
            string consoleId,
            byte[] secondaryId
        )
        {
            ConsoleIdInfo[] consoleIdInfo = new ConsoleIdInfo[0];
            HResult         hr            = HResult.S_OK;

            // Validate the console id is non null since the logging code will break otherwise
            if (consoleId == null)
            {
                throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_INVALID_REQUEST,"Null consoleId");
            }
            // Validate that we have secondary id present
            if (secondaryId == null)
            {
                throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_INVALID_REQUEST,"Null secondaryId"); 
            }

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                Utilities.CheckSCodeFormat(secondaryId);

                consoleIdInfo = LookupMachinePuidsByConsoleIdAndSCodeInternal(consoleId, secondaryId);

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
                string secondaryIdString = Utilities.ByteArrayToString(
                    secondaryId
                    );

                // we log the API, the result (an hr), the number of things
                // they asked for, the number they got  back  and  the  ids
                Xom.Log(
                    XomAreaName.log, "LookupMachinePuidsByConsoleIdAndSCode|{0}|1|{1}|{2}|{3}",
                    hr, consoleIdInfo.Length, secondaryIdString, consoleId
                );
            }
        }

        private ConsoleIdInfo[] LookupMachinePuidsByConsoleIdAndSCodeInternal(string consoleId, byte[] secondaryId)
        {
            ConsoleIdInfo[] consoleIdInfo = new ConsoleIdInfo[0];

            // Pull up the details on this console id
            string[] consoleIds = new string[] { consoleId.ToUpper() };

            consoleIds = ConsoleIds.Validate(consoleIds, true);
            consoleIdInfo = LookupMachinePuidsByConsoleIdsInternal(consoleIds);

            // No results means that the answer is obvious
            if (consoleIdInfo.Length < 1)
            {
                return consoleIdInfo;
            }

            // Find any that match
            List<ConsoleIdInfo> consoleIdInfoList = new List<ConsoleIdInfo>();
            foreach (ConsoleIdInfo info in consoleIdInfo)
            {
                bool matched = true;
                for (int i = 0; i < 7; ++i)
                {
                    if (info.SecondaryIdentifier[i] != secondaryId[i])
                    {
                        matched = false;
                        break;
                    }
                }

                if (matched)
                {
                    consoleIdInfoList.Add(info);
                }
            }

            // Return the matching set
            return consoleIdInfoList.ToArray();
        }
    }
}

