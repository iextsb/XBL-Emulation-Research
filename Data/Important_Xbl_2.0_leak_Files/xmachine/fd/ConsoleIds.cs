//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// ConsoleIds.cs
//
// Misc ConsoleId Functions for XMachine FD
//
// Feb-28-2011 - Initial Revision
// 

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;

using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;

using Microsoft.Webstore.WstClient;

namespace xonline.server.xmachine.fd
{
    public class ConsoleIds
    {
        private const int    DOT_OFFSET     = 2;
        private const int    PREFIX_LENGTH  = 3;
        private const string PREFIX_XBOX360 = "XE.";
        private const int    VALID_LENGTH   = 15;

        public static string Validate(string consoleId, bool xbox360Only)
        {
            bool   isXbox360 = false;
            string id        = consoleId;

            // Basic Sanity Checks
            if (id == null || id.Length != VALID_LENGTH || id[DOT_OFFSET] != '.')
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_LOGON_INVALID_CONSOLE_ID,
                    "Invalid ConsoleId: {0}",
                    id
                    );
            }

            // Upper ConsoleIds
            id = id.ToUpper();

            // Extra checks to require an Xbox 360s console ids
            isXbox360 = HasXbox360Prefix(id);
            if (xbox360Only == true && isXbox360 != true)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_LOGON_INVALID_CONSOLE_ID,
                    "Invalid Non-Xbox360 ConsoleId: {0}",
                    id
                    );
            }
            if (isXbox360 == true && HasXbox360Checksum(id) == false)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_LOGON_INVALID_CONSOLE_ID,
                    "Invalid Checksum for ConsoleId: {0}",
                    id
                    );
            }
            return id;
        }

        public static string[] Validate(string[] consoleIds, bool xbox360Only)
        {
            consoleIds = Utilities.UniqueIds<string>(Array.ConvertAll<string,string>(consoleIds, ( u => u.ToUpper())));

            foreach (string id in consoleIds)
            {
                Validate( id, xbox360Only );
            }
            return consoleIds;
        }

        public static bool HasXbox360Prefix(string id)
        {
            if (id != null && id.Length == VALID_LENGTH && id.StartsWith(PREFIX_XBOX360) == true)
            {
                return true;
            }
            return false;
        }

        public static bool HasXbox360Checksum(string id)
        {
            if (HasXbox360Prefix(id) == false)
            {
                return false;
            }

            // Convert console id to Decimal format
            uint actualChecksum = 0;
            uint reportedCheckSum = 0;
            ulong subConsoleId;

            try
            {
                string temp = id.Substring( PREFIX_LENGTH );

                subConsoleId = ulong.Parse(
                    temp.Substring(
                        0,
                        temp.Length - 1
                        )
                    );
                reportedCheckSum = uint.Parse(
                    temp.Substring(
                        temp.Length - 1
                        )
                    );
            }
            catch (Exception)
            {
                return false;
            }

            // Range check
            if (subConsoleId == 0 || subConsoleId > 0x0FFFFFFFFF)
            {
                return false;
            }

            // Calculate the checksum
            while (subConsoleId != 0)
            {
                actualChecksum += (uint) (subConsoleId % 10);
                subConsoleId /= 10;
            }

            // Validate the checksum
            actualChecksum %= 10;
            if (reportedCheckSum != actualChecksum)
            {
                return false;
            }
            return true;
        }
    }
}
