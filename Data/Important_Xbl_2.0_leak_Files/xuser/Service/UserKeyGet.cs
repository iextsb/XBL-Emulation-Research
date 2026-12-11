using System;

using xonline.common.exceptions;
using xonline.common.service;
using xonline.xuser.contract;

using Microsoft.IdentityModel;
using Microsoft.XboxLive.Auth.Policy;

namespace xonline.xuser.service
{
    public partial class XUser : IXUser
    {
        /// <summary>
        /// UserKeyGet, for the specified user, get the user key.
        /// </summary>
        /// <param name="userPuid">User puid</param>
        /// <returns>returns the key</returns>
        public UserKey UserKeyGet(
            ulong userPuid
        )
        {
            string gamertag = string.Empty;
            HResult hr = HResult.S_OK;

            try {
                User user = new User(userPuid);

                // construct an empty key object,  fill it in using
                // the data we find in the  database  (by gamertag)

                UserKey userKey = new UserKey();
                userKey.Load(gamertag = user.Gamertag);
                return userKey;
            }

            catch (Exception e) {
                hr = XblException.GetHResult(e);

                if (e is ExceptionWithEventId) {
                    Logging.NtEvent((ExceptionWithEventId) e, "Error getting key for user '{0}'", (Puid) userPuid);
                }

                throw;
            }

            finally {
                ulong machinePuid = Logging.MachinePuid;

                Logging.Log(string.Format(
                    "UserKeyGet|{0}|{1}|{2}|{3}",
                    hr, (Puid) userPuid, (Puid) machinePuid, gamertag
                ));
            }
        }
    }
}
