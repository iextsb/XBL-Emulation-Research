using System;
using System.Collections.Generic;
using Microsoft.Webstore.WstClient;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.user;
using xonline.common.sql.webstore;
using xonline.common.crypto;
using xonline.xuser.contract;


namespace xonline.xuser.service
{
    public static class UserKeyExtensions
    {
        public static void Generate(this UserKey userKey, string gamertag)
        {
            byte[] rawKey, encryptedKey, IV, SPPA, PPA;

            KEKCryptoMgr.GenerateNewKey(out IV, out encryptedKey, out rawKey);
            KEKCryptoMgr.GenPPAforDBWrp(gamertag, (byte[]) rawKey.Clone(), out SPPA, out PPA);

            userKey.Gamertag     = gamertag;
            userKey.Version      = KEKCryptoMgr.GetKeyVersion();
            userKey.RawKey       = rawKey;
            userKey.EncryptedKey = encryptedKey;
            userKey.IV           = IV;
            userKey.SPPA         = SPPA;
            userKey.PPA          = PPA;
        }


        public static void Save(this UserKey userKey)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.StoredProc = "p_xuser_key_reset";

                ws.AddParameter("@vc_gamertag", userKey.Gamertag);
                ws.AddParameter("@i_key_enc_key_version", userKey.Version);
                ws.AddParameter("@bin_key", userKey.EncryptedKey);
                ws.AddParameter("@bin_iv", userKey.IV);
                ws.AddParameter("@bin_sppa", userKey.SPPA);
                ws.AddParameter("@bin_ppa", userKey.PPA);
                ws.AddParameter(ParamType.RETVAL, "@hr", 0);

                ws.SetHashVal(userKey.Gamertag);
                ws.ExecuteScalar();

                HResult hr = (uint) ws.GetIntParameter("@hr");

                if (hr.IsFailure()) {
                    throw new XblException(hr, "Error resetting user key for user '{0}'" + userKey.Gamertag);
                }
            }
        }


        public static UserKey Load(this UserKey userKey, string gamertag)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.StoredProc = "p_xuser_key_get";
                ws.AddParameter("@vc_gamertag", gamertag);
                ws.SetHashVal(gamertag);

                using (WstDataReader reader = ws.Execute())
                {
                    if (! reader.Read()) {
                        throw new XblException(
                            HResult.XONLINE_E_XUSER_KEY_NOT_FOUND, "Error loading for user '{0}'", gamertag
                        );
                    }

                    userKey.Gamertag     = WSClient.GetString(reader, "vc_gamertag");
                    userKey.Version      = WSClient.GetInt32(reader, "i_key_enc_key_version");
                    userKey.IV           = WSClient.GetNullableBytes(reader, "bin_iv");
                    userKey.EncryptedKey = WSClient.GetNullableBytes(reader, "bin_key");
                    userKey.SPPA         = WSClient.GetNullableBytes(reader, "bin_sppa");
                    userKey.PPA          = WSClient.GetNullableBytes(reader, "bin_ppa");

                    // if we have the encrypted key the we need to decrypt
                    // it.  because C# is stupid, we need a local variable

                    if ((userKey.EncryptedKey != null) && (userKey.EncryptedKey.Length > 0))
                    {
                        try
                        {
                            byte[] rawKey;
                            KEKCryptoMgr.DecryptWithKEK(userKey.Version, userKey.IV, userKey.EncryptedKey, out rawKey);
                            userKey.RawKey = rawKey;
                        }
                        catch (Exception e) {
                            throw new XblException(
                                HResult.XONLINE_E_XUSER_KEY_DECRYPTION_ERROR, e, "Error loading for user '{0}'", gamertag
                            );
                        }
                    }
                }

                return userKey;
            }
        }
    }
}
