//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// IsConsoleIdAndSCodeBanned.cs
//
// Implementation of IsConsoleIdBanned SOAP API for XMachine FD
//
// Feb-18-2011 - Initial Revision

using System;
using System.Web.Services;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.mgmt;
using xonline.common.service;

namespace xonline.server.xmachine.fd
{
    public partial class XMachine
    {
        [WebMethod]
        public bool IsConsoleIdAndSCodeBanned(
            string consoleId,
            byte[] secondaryId
            )
        {
            ConsoleIdInfo[] consoleInfo = new ConsoleIdInfo[0];
            HResult hr = HResult.S_OK;
            bool isBanned = false;

            try
            {
                // Parameter Validation
                // 
                // Make sure that the finally block is not going to throw
                // an exception because one of the two inputs is malformed
                // 
                if (String.IsNullOrEmpty(consoleId))
                {
                    return isBanned;
                }

                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                try
                {
                    if (secondaryId != null)
                    {
                        Utilities.CheckSCodeFormat(secondaryId);
    
                        // Check if any secondary's match and return 
                        // console/machinepuid information
                        consoleInfo = LookupMachinePuidsByConsoleIdAndSCodeInternal(consoleId, secondaryId);
                    }
                    else
                    {
                        string[] consoleIds = new string[1];
                        consoleIds[0] = consoleId;

                        consoleInfo = LookupMachinePuidsByConsoleIdsInternal(consoleIds);
                    }
                }
                catch  
                {      
                    // If anything goes wrong, the response is going to be false
                    return isBanned;
                }

                // Use returned machinepuid to check if banned
                // Logic:
                // -if no results then we return false not banned
                // -if machinepuid lookup finds banned entry then return true
                // -in unlikely event that two or more were found then
                // check if any of them have been banned and return result
                if (consoleInfo.Length == 0)
                {
                    return isBanned;
                }

                // Grab the current datetime in order to have something to 
                // compare to.
                DateTime current = DateTime.UtcNow;

                // Grab the list of list of unique machine puids.
                Puid[] machinePuids = Utilities.UniqueIds(
                    Array.ConvertAll<ConsoleIdInfo,Puid>(
                        consoleInfo,
                        ( u => (Puid) u.MachinePuid )
                        )
                    );

                // Grab the list of bans associated with those Puids
                MachineBanInfo[] machineBanInfo = LookupBansByMachinePuidsInternal(
                    machinePuids
                    );

                // Check ban results and see if current is in the ban 
                // date range
                foreach (MachineBanInfo banInfo in machineBanInfo)
                {
                    if (banInfo.BanStart < current && banInfo.BanEnd > current)
                    {
                        isBanned = true;
                        return isBanned;
                    }
                }
                return isBanned;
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
                // Quick Fix Ups for the logs
                if (String.IsNullOrEmpty(consoleId))
                {
                    consoleId = "NULL";
                }

                // Format the Secondary Id string in a consistent manner
                string secondaryIdString = Utilities.ByteArrayToString( 
                    secondaryId 
                    );

                Xom.Log(
                    XomAreaName.log, "IsConsoleIdAndSCodeBanned|{0}|{1}|{2}|{3}|{4}",
                    hr, consoleId, secondaryIdString, consoleInfo.Length, isBanned
                );
            }
        }
    }
}
