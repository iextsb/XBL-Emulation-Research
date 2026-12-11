using System;

using xonline.common.exceptions;
using xonline.common.service;
using xonline.xuser.contract;

using Microsoft.XboxLive.Auth.Policy;

namespace xonline.xuser.service
{
    public partial class XUser : IXUser
    {
        /// <summary>
        /// Reset the keys for the specified user.  We could lookup the
        /// gamertag, but there are races if it is  being  changed.  So
        /// force them to pass it in.
        /// 
        /// Note also even though we reset both the xbox1 and xenon key
        /// we only return the xenon key to the user.
        /// </summary>
        /// <param name="gamertag">Gamertag used to generate the key</param>
        /// <returns>returns the key</returns>
        public UserKey UserKeyReset(
            ulong userPuid
        )
        {
            HResult hr = HResult.S_OK;
            string gamertag = string.Empty;

            try {
            
                // get user (to get gamertag and find key partition)
            
                User user = new User(userPuid);

                // construct an empty key object,  fill it in using
                // generate,  and then save the key to the database

                UserKey userKey = new UserKey();
                userKey.Generate(gamertag = user.Gamertag);
                userKey.Save();

                // set user reset date so kdc  invalidates  tickets
                user.Reset();
                
                // and return the newly generated key to the caller
                return userKey;
            }

            catch (Exception e) {
                hr = XblException.GetHResult(e);

                if (e is ExceptionWithEventId) {
                    Logging.NtEvent((ExceptionWithEventId)e, "Error resetting key for user '{0}'", (Puid) userPuid);
                }

                throw;
            }

            finally
            {
                ulong machinePuid = Logging.MachinePuid;

                Logging.Log(string.Format(
                    "UserKeyReset|{0}|{1}|{2}|{3}",
                    hr, (Puid) userPuid, (Puid) machinePuid, gamertag
                ));
            }
        }

    }
}
