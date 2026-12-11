using System;
using System.Collections.Generic;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.sql.webstore;
using xonline.common.crypto;
using xonline.xuser.contract;

using Microsoft.Webstore.WstClient;

namespace xonline.xuser.server
{
    public static class UserKeyExtensions
    {
        public static void Generate(this UserKey userKey, string gamertag)
        {
            byte[] rawKey, encryptedKey, IV, SPPA, PPA;
            
            KEKCryptoMgr.GenerateNewKey(out IV, out encryptedKey, out rawKey);
            KEKCryptoMgr.GenPPAforDBWrp(gamertag, (byte[]) rawKey.Clone(), out SPPA, out PPA);

            userKey.Gamertag     = gamertag;
            userKey.RawKey       = rawKey;
            userKey.EncryptedKey = encryptedKey;
            userKey.IV           = IV;
            userKey.SPPA         = SPPA;
            userKey.PPA          = PPA;
        }

        public static void Read(this UserKey userKey, WstDataReader reader)
        {
            userKey.Gamertag     = WSClient.GetString(reader, "vc_gamertag");
            userKey.RawKey       = WSClient.GetNullableBytes(reader, "bin_raw_key");
            userKey.EncryptedKey = WSClient.GetNullableBytes(reader, "bin_encrypted_key");
            userKey.IV           = WSClient.GetNullableBytes(reader, "bin_iv");
            userKey.SPPA         = WSClient.GetNullableBytes(reader, "bin_sppa");
            userKey.PPA          = WSClient.GetNullableBytes(reader, "bin_ppa");
        }
    }
}
