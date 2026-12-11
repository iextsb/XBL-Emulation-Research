using System;
using System.Globalization;

using xonline.common.mgmt;
using xonline.common.service;

using Microsoft.IdentityModel.Claims;
using Microsoft.XboxLive.Auth;
using Microsoft.XboxLive.Auth.Claims;

[assembly: XomAreaDefinition(XomAreaName.log)]

namespace xonline.xuser.service
{
    internal class Logging
    {

        internal static void Init()
        {
        }

        internal static void NtEvent(ExceptionWithEventId e, string format, params object[] args)
        {
            Xom.NtEvent(((ExceptionWithEventId) e).EventId, (Exception) e, format, args);
        }

        internal static void NtEvent(XEvent.Id eventId, Exception e, string format, params object[] args)
        {
            Xom.NtEvent(eventId, e, format, args);
        }

        internal static void NtEvent(XEvent.Id eventId, string format, params object[] args)
        {
            Xom.NtEvent(eventId, format, args);
        }

        internal static void Log(Exception e)
        {
            Xom.Log(XomAreaName.log, "{0}", e.ToString());
        }
 
        internal static void Log(string logMsg)
        {
            Xom.Log(XomAreaName.log, logMsg);
        }

        internal static ulong MachinePuid {
            get {
                try {
                    AuthHelper helper = new AuthHelper();
                    Claim claim = helper.FindClaim(AuthClaimTypes.DeviceId);
                    return ulong.Parse(claim.Value, NumberStyles.HexNumber);
                }
                catch {
                    return 0;
                }
            }
        }
    }
}
