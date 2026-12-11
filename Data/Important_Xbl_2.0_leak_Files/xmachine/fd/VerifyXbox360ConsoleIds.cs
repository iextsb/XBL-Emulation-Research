//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// VerifyXbox360ConsoleIds.cs
//
// Implementation of VerifyXbox360ConsoleIds SOAP API for XMachine FD
//
// Jan-23-2011 - Initial Revision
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

        [WebMethod] 
        public ConsoleIdResult[] VerifyXbox360ConsoleIds(
            string[] consoleIds
            )
        {
            HResult           hr               = HResult.S_OK;
            ConsoleIdResult[] consoleIdResults = new ConsoleIdResult[0];

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( consoleIds, "consoleIds" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                consoleIds = Utilities.UniqueIds<string>(Array.ConvertAll<string,string>(consoleIds, (u => u.ToUpper())));
                consoleIdResults = VerifyXbox360ConsoleIdsInternal( consoleIds );

                return consoleIdResults;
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
                    XomAreaName.log, "VerifyXbox360ConsoleIds|{0}|{1}|{2}|",
                    hr, consoleIds.Length, consoleIdResults.Length, string.Join("|", consoleIds )
                    );
            }
        }

        private static ConsoleIdResult[] VerifyXbox360ConsoleIdsInternal(
            string[] consoleIds
            )
        {
            HashSet<string>       uniqueIds        = new HashSet<string>();
            List<ConsoleIdResult> consoleIdResults = new List<ConsoleIdResult>();

            // Build list of unique console ids
            Utilities.UniqueAdd( consoleIds, uniqueIds );

            // Validate every console id
            foreach (string consoleId in uniqueIds)
            {
                ConsoleIdResult verifyResult = new ConsoleIdResult(
                    consoleId,
                    ConsoleIds.HasXbox360Checksum(consoleId) == true ? HResult.S_OK : HResult.E_FAIL
                    );
                consoleIdResults.Add( verifyResult );
            }
            return consoleIdResults.ToArray();
        }
    }
}

