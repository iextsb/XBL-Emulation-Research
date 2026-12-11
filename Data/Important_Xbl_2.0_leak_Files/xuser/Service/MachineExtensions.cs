using System;

using xonline.common.sql.webstore;
using Microsoft.Webstore.WstClient;

using xonline.xuser.contract;

namespace xonline.xuser.service
{
    public static class MachineExtensions
    {
        public static void Read(this UserMachine userMachine, WstDataReader reader)
        {
            userMachine.UserPuid     = WSClient.GetUInt64(reader, "bi_user_puid");
            userMachine.MachinePuid  = WSClient.GetUInt64(reader, "bi_machine_puid");
            userMachine.DaysSeen     = WSClient.GetInt32(reader, "i_days_seen");
            userMachine.IpAddress    = WSClient.GetNullableString(reader, "vc_ip_address");
            userMachine.FirstSignIn  = WSClient.GetNullableDateTime(reader, "dt_first_signin");
            userMachine.LastSignIn   = WSClient.GetNullableDateTime(reader, "dt_last_signin");
            userMachine.LastSignOut  = WSClient.GetNullableDateTime(reader, "dt_last_signout");
            userMachine.FriendlyName = WSClient.GetNullableString(reader, "vc_friendly_name");
            userMachine.TrustLevel   = WSClient.GetInt32(reader, "i_trust_level");
        }
    }
}

