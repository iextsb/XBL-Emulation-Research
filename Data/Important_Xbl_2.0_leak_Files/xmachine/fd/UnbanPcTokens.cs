//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// UnbanPcTokens.cs
//
// Implementation of UnbanPcTokens SOAP API for XMachine FD
//
// Jan-15-2011 - Initial Revision
// 

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
using System.Web;
using System.Web.Services;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;

using Microsoft.Webstore.WstClient;

namespace xonline.server.xmachine.fd
{
    public partial class XMachine
    {
        [WebMethod]
        public PcTokenBanResult[] UnbanPcTokens(
            byte[][] tokens
            )
        {
            PcTokenBanResult[] pcTokenBanResults = new PcTokenBanResult[0];

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( tokens, "pcTokens" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                pcTokenBanResults = UnbanPcTokensImpl( tokens );
                return pcTokenBanResults;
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
                foreach (PcTokenBanResult result in pcTokenBanResults)
                {
                    string voucherString = Utilities.ByteArrayToString(
                        result.VoucherHash
                        );

                    Xom.Log(
                        XomAreaName.log,
                        string.Join(
                            "|",
                            new string[] {
                                "UnbanPcTokens",
                                voucherString,
                                result.Result.ToString(),
                                HttpContext.Current.Request.UserHostAddress }
                            )
                        );
                }
            }
        }

        private PcTokenBanResult[] UnbanPcTokensImpl(
            byte[][] tokens
            )
        {
            byte[][]               uniqueTokens     = null;
            HashSet<Puid>          failedPuidsSet   = new HashSet<Puid>();
            HashSet<Puid>          uniquePuidsSet   = new HashSet<Puid>();
            HashSet<string>        failedTokensSet  = new HashSet<string>();
            HashSet<string>        uniqueTokensSet  = new HashSet<string>();
            List<Puid>             uniquePuidsList  = new List<Puid>(); 
            List<PcTokenBanResult> banResultsList   = new List<PcTokenBanResult>();
            List<string>           uniqueTokensList = new List<string>();
            string[]               failedTokens     = null;

            //
            // Make sure that the tokens are all properly formated
            // 
            foreach (byte[] token in tokens)
            {
                if (token.Length != 20)
                {
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "Token Hashes must be 20 bytes long: {0}",
                        Utilities.ByteArrayToString( token )
                        );
                }
            }

            //
            // Generate a duplicate free set of tokens
            // 
            Utilities.UniqueAdd( 
                Array.ConvertAll(
                    tokens, 
                    ( u => (string) Convert.ToBase64String( u ) )
                    ),
                uniqueTokensSet, 
                uniqueTokensList 
                );
            uniqueTokens = Array.ConvertAll(
                uniqueTokensList.ToArray(),
                ( u => (byte[]) Convert.FromBase64String( u ) )
                );

            //
            // Convert the list of tokens into PC Puids.
            // 
            PcTokenInfoInternal[] pcTokenList;
            pcTokenList = LookupMachinePuidsByPcTokensInternal(
                uniqueTokens
                );
            Utilities.UniqueAdd( 
                Array.ConvertAll( pcTokenList, ( u=> (Puid) u.MachinePuid ) ),
                uniquePuidsSet,
                uniquePuidsList
                );

            //
            // unban the all the machines we have calculated
            // 
            Puid[] failedPuids = UnbanMachinePuidsInternal(
                uniquePuidsList.ToArray(),
                HResult.XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED
                );
            Utilities.UniqueAdd( failedPuids, failedPuidsSet );

            //
            // Corrolate failures back to PcTokens
            // 
            foreach (PcTokenInfoInternal info in pcTokenList)
            {
                if (failedTokensSet.Contains(info.EncodedHash) == true)
                {
                    continue;
                }
                if (failedPuidsSet.Contains(info.MachinePuid) == true)
                {
                    failedTokensSet.Add(info.EncodedHash);
                }
            }

            //
            // Ban all the tokens we have
            // 
            failedTokens = BanPcTokensInternal(
                uniqueTokens,
                false
                );
            Utilities.UniqueAdd( failedTokens, failedTokensSet );

            //
            // Build and return the outcome
            //                  
            foreach (string encodedVoucher in uniqueTokensSet)
            {
                HResult result = HResult.S_OK;

                if (failedTokensSet.Contains( encodedVoucher ) == true)
                {
                    result = HResult.E_FAIL;
                }

                PcTokenBanResult banResult = new PcTokenBanResult(
                    Convert.FromBase64String( encodedVoucher ),
                    result
                    );
                banResultsList.Add(banResult);
            }
            return banResultsList.ToArray();
        }
    }
}

