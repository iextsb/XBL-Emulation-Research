using System;
using System.Collections.Generic;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.service;
using xonline.common.sql.webstore;
using xonline.xuser.contract;

using Microsoft.Webstore.WstClient;
using Microsoft.XboxLive.Auth.Policy;

namespace xonline.xuser.service
{
    public partial class XUser : IXUser
    {
        /// <summary>
        /// MachineGet, for the specified user, get the machines that match
        /// the specified criteria.
        /// </summary>
        /// <param name="userPuid">User puid</param>
        /// <param name="machinePuid">Machine has this specific machinePuid</param>
        /// <param name="friendlyName">user has given the machine this name</param>
        /// <param name="since">user has signed in or out of the machine after this time</param>
        /// <returns>returns zero or more machine records matching the specified criteria</returns>
        public UserMachine[] MachineGet(
            ulong     userPuid,
            ulong?    machinePuid,
            string    friendlyName,
            DateTime? since
        )
        {
            HResult hr = HResult.S_OK;
            List<UserMachine> machineList = new List<UserMachine>();

            try {
                if (userPuid == 0)
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid user puid, {0}", (Puid) userPuid);
                else if ((machinePuid.HasValue) && (machinePuid == 0)) {
                    throw new XblException(HResult.XONLINE_E_INVALID_REQUEST, "Invalid machine puid, {0}", (Puid) machinePuid);
                }

                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
                {
                    ws.StoredProc = "p_xuser_machine_get";
                    ws.SetHashVal(userPuid);

                    ws.AddParameter("@bi_user_puid", userPuid);
                    ws.AddParameter(ParamType.RETVAL, "@hr", (int) 0);
                    
                    // if the machine is null or the friendly name is null
                    // then we are getting all the machines for this  user

                    if (machinePuid.HasValue) ws.AddParameter("@bi_machine_puid", machinePuid.Value);
                    if (friendlyName != null) ws.AddParameter("@vc_friendly_name", friendlyName);
                    if (since.HasValue) ws.AddParameter("@dt_since", since.Value);

                    using (WstDataReader reader = ws.Execute())
                    {
                        hr = (uint) ws.GetIntParameter("@hr");

                        if (hr.IsFailure())  {
                            throw new XblException(hr, "Error getting machines for user, {0}", (Puid) userPuid);
                        }

                        while (reader.Read()) {
                            UserMachine userMachine = new UserMachine();
                            userMachine.Read(reader);
                            machineList.Add(userMachine);
                        }
                    }

                    return machineList.ToArray();
                }
            }

            catch (Exception e) {
                hr = XblException.GetHResult(e);
                throw;
            }

            finally
            {
                Logging.Log(string.Format(
                    "MachineGet|{0}|{1}|{2}|{3}|{4}|{5}",
                    hr, (Puid) userPuid,
                    machinePuid.HasValue ? ((Puid) machinePuid).ToString() : string.Empty,
                    friendlyName != null ? friendlyName                    : string.Empty,
                    since.HasValue       ? since.ToString()                : string.Empty,
                    machineList.Count
                ));
            }
        }
    }
}
