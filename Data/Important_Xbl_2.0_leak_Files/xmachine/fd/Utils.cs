//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// Utils.cs
//
// Misc Functions for XMachine FD
//
// Jan-13-2011 - Initial Revision
// Jan-24-2011 - Split into WebMethod and Internal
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
    public class Utilities
    {
        public static DataTable[] ConsoleIdsToDataTables(WSClient ws, string[] consoleIds, bool insert)
        {
            return ToDataTables(ws, "vc_console_id", consoleIds, Array.ConvertAll(consoleIds, (u => ws.CalcPartition(u))), insert);
        }

        public static DataTable[] PuidsToDataTables(WSClient ws, Puid[] puids, bool insert)
        {
            long[] longPuids = Array.ConvertAll(puids, (u => (long) u));
            return ToDataTables(ws, "bi_machine_puid", longPuids, Array.ConvertAll(longPuids, (u => ws.CalcPartition(u))), insert);
        }

        public static DataTable[] TokensToDataTables(WSClient ws, byte[][] tokens, bool insert)
        {
            return ToDataTables(ws, "bin_voucher_hash", tokens, Array.ConvertAll(tokens, (u => ws.CalcPartition(BitConverter.ToInt64(u, 0)))), insert);
        }

        public static DataTable[] ToDataTables<T>(WSClient ws, string columnName, T[] values, int[] logicalPartitions, bool insert)
        {
            DataTable[] dataTables = new DataTable[ws.PhysicalPartitions];

            for (int i = 0; i < values.Length; i++)
            {
                int partition = ws.GetPhysicalPartition(logicalPartitions[i]);

                if (dataTables[partition] == null)
                {
                    dataTables[partition] = new DataTable();
                    dataTables[partition].Columns.Add(columnName, typeof(T));
                    if (insert) dataTables[partition].Columns.Add("si_hash_bucket", typeof(short));
                }

                if (insert)
                    dataTables[partition].Rows.Add(values[i], logicalPartitions[i]);
                else {
                    dataTables[partition].Rows.Add(values[i]);
                }
            }

            return dataTables;
        }


        public static T[] UniqueIds<T>(T[] ids)
        {
            // spin through the ids to eliminate duplicates

            HashSet<T> hashSet = new HashSet<T>();

            foreach (T id in ids)
            {
                if (hashSet.Contains(id)) continue;
                hashSet.Add(id);
            }

            T[] uniqueIds = new T[hashSet.Count];
            hashSet.CopyTo(uniqueIds);
            return uniqueIds;
        }

        public static void UniqueAdd<T>(T[] ids, HashSet<T> hashSet)
        {
            foreach (T id in ids)
            {
                if (hashSet.Contains(id) == true)
                {
                    continue;
                }
                hashSet.Add(id);
            }
        }

        public static void UniqueAdd<T>(T[] ids, HashSet<T> hashSet, List<T> list)
        {
            foreach (T id in ids)
            {
                if (hashSet.Contains(id) == true)
                {
                    continue;
                }
                hashSet.Add(id);
                list.Add(id);
            }
        }

        public static void CheckArray<T>(T[] array, string paramName)
        {
            if (array == null)
            {
                throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_INVALID_REQUEST, "Null array: {0}", paramName);
            }
            foreach (T element in array)
            {
                if (element == null)
                {
                    throw new XRLExceptionWithoutEvent(HResult.XONLINE_E_INVALID_REQUEST, "Null element in: {0}", paramName);
                }
            }
        }

        public static string ByteArrayToString(byte[] array)
        {
            if (array == null)
            {
                return "NULL";
            }

            string resultString = String.Empty;
            for (int i = 0; i < array.Length; ++i)
            {
                resultString += array[i].ToString("X2");
            }
            return resultString;
        }

        public static bool CheckForPcMachinePuids(Puid[] puids, HResult reasonCode, DateTime banStart, DateTime banEnd)
        {
            bool   hasPcPuids   = false;
            byte[] platformType = Array.ConvertAll( puids, ( u => XOn.XboxId.GetPlatformType( u ) ) );

            for (int i = 0; i < platformType.Length; ++i)
            {
                // Absolutely no xbox 1 or web puids
                if (platformType[i] == XOn.XPLT_XBOX1 ||
                    platformType[i] == XOn.XPLT_WEB)
                {
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "Invalid PlatformType: {0}",
                        puids[i]
                        );
                }

                // Special restrictions for PCs
                if (platformType[i] == XOn.XPLT_PC)
                {
                    hasPcPuids = true;

                    // 1 day buffer to account for clock drift and because it
                    // doesn't really matter --- it is still 7000 years in the
                    // future
                    if (banEnd < DateTime.MaxValue.AddDays(-1))
                    {
                        throw new XRLExceptionWithoutEvent(
                            HResult.XONLINE_E_INVALID_REQUEST,
                            "PC Bans must be permanent: {0} - {1}",
                            puids[i],
                            banEnd
                            );
                    }
                    // 5 minute buffer to account for clock drift
                    if (banStart > DateTime.UtcNow.AddMinutes(5))
                    {
                        throw new XRLExceptionWithoutEvent(
                            HResult.XONLINE_E_INVALID_REQUEST,
                            "PC Bans must start before now: {0} - {1}",
                            puids[i],
                            banStart
                            );
                    }
                    if (reasonCode != HResult.XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED)
                    {
                        throw new XRLExceptionWithoutEvent(
                            HResult.XONLINE_E_INVALID_REQUEST,
                            "PC Bans must be for Reason {0}: {1} - {2}",
                            (HResult) HResult.XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED,
                            puids[i],
                            reasonCode
                            );
                    }
                }

                // Homogenous puid check
                if (i != 0 && platformType[i-1] != platformType[i])
                {
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "Mixed PlatformType: {0} - {1}",
                        puids[i-1],
                        puids[i]
                        );
                }
            }
            return hasPcPuids;
        }

        public static bool CheckSCodeFormat(byte[] scode)
        {
            // The format for the secondary ID as displayed to a customer:
            //     XXXX-XXXX-XXXX-XXAB
            // Where:
            //     XX - 1st 7 bytes of the Secondary Identifier
            //     A  - Checksum of High Nibble
            //     B  - Checksum of Low Nibble
            // 
            // Note: The two checksum nibbles are *not* the 8th byte of the
            // full secondary identifier.
            //
            // Note: If 1 byte and equal to 0 then it is the acceptable "null" case
            //
            if (scode.Length == 1 && scode[0] == 0)
            {
                return true;
            }

            if (scode.Length != 8)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "scode must be 8 bytes - {0}",
                    scode.Length
                    );
            }

            byte lowNibble = 0;
            byte highNibble = 0;
            for (int i = 0; i < 7; ++i)
            {
                lowNibble += (byte)(scode[i] & 0x0F);
                lowNibble &= 0x0F;

                highNibble += (byte)(scode[i] & 0xF0);
                highNibble &= 0xF0;
            }
            byte checkSum = (byte)(lowNibble | highNibble);
            if (scode[7] != checkSum)
            {
                throw new XRLExceptionWithoutEvent(
                    HResult.XONLINE_E_INVALID_REQUEST,
                    "SecondaryId Failed Checksum - Got {0} Expected {1}",
                    scode[7].ToString("X2"),
                    checkSum.ToString("X2")
                    );
            }

            return true;
        }
    }
}
