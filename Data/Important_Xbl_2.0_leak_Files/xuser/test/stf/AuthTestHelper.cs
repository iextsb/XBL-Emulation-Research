//-----------------------------------------------------------------------
// <copyright file="AuthTestHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft. All rights reserved.
//     Internal use only.
// </copyright>
//-----------------------------------------------------------------------

using System;
using System.Collections.ObjectModel;
using System.Security.Principal;
using System.Threading;
using Microsoft.IdentityModel.Claims;
using Microsoft.XboxLive.Auth.Claims;
using ServerTestFramework;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.XSTS;

namespace XUserTests
{
    public static class AuthTestHelper
    {
        public static Claim MakeSystemClaim(string name, string value, string type)
        {
            return new Claim(name, value, type, "System");
        }

        public static Claim MakeXstsClaim(string name, string value, string type)
        {
            return new Claim(name, value, type, "xsts.xboxlive.com");
        }

        public static Claim MakeUserPuidClaim(ulong puid)
        {
            return MakeXstsClaim(AuthClaimTypes.Xuid, puid.ToString(), AuthClaimTypes.ValueTypes[AuthClaimTypes.Xuid]);
        }

        public static Claim MakeMachinePuidClaim(ulong puid)
        {
            return MakeXstsClaim(AuthClaimTypes.DeviceId, puid.ToString("X16"), AuthClaimTypes.ValueTypes[AuthClaimTypes.DeviceId]);
        }
    }
}

///////////

namespace Microsoft.Xbox.Devices.Test.Integration.Common
{
    public static class AuthTestHelper
    {
        // All values borrowed from Platform.MvcSample
        private const string Issuer = "xsts.xboxlive.com";

        public static ClaimsPrincipal GetClaimsPrincipal(ulong xuid)
        {
            return GetClaimsPrincipal(xuid, Convert.ToUInt32("FFFE0000", 16), "1", Convert.ToUInt64("FA00FFFFFFFFFFFF", 16));
        }

        public static ClaimsPrincipal GetClaimsPrincipal(ulong xuid, ulong deviceId)
        {
            return GetClaimsPrincipal(xuid, Convert.ToUInt32("FFFE0000", 16), "1", deviceId);
        }

        public static ClaimsPrincipal GetClaimsPrincipal(ulong? xuid, uint? titleId, string platformType, ulong? deviceId)
        {
            Collection<Claim> claims = new Collection<Claim>()
            {
                new Claim(AuthClaimTypes.AgeGroup, "Adult", AuthClaimTypes.ValueTypes[AuthClaimTypes.AgeGroup], Issuer),
                new Claim(AuthClaimTypes.ClientIpPort, "10.124.212.84:65535", AuthClaimTypes.ValueTypes[AuthClaimTypes.ClientIpPort], Issuer),
                new Claim(AuthClaimTypes.Country, "103", AuthClaimTypes.ValueTypes[AuthClaimTypes.Country], Issuer),
                new Claim(AuthClaimTypes.FlowToken, "EF594473B7D97D8D", AuthClaimTypes.ValueTypes[AuthClaimTypes.FlowToken], Issuer),
                new Claim(AuthClaimTypes.Gamertag, "STFUWIB98GSPDRE", AuthClaimTypes.ValueTypes[AuthClaimTypes.Gamertag], Issuer),
                new Claim(AuthClaimTypes.Language, "1", AuthClaimTypes.ValueTypes[AuthClaimTypes.Language], Issuer),
                new Claim(AuthClaimTypes.Privileges, "255", AuthClaimTypes.ValueTypes[AuthClaimTypes.Privileges], Issuer),
                new Claim(AuthClaimTypes.Puid, "37FFF893377D2", AuthClaimTypes.ValueTypes[AuthClaimTypes.Puid], Issuer),
                new Claim(AuthClaimTypes.Tier, "Gold", AuthClaimTypes.ValueTypes[AuthClaimTypes.Tier], Issuer),
                new Claim(AuthClaimTypes.TitleVersion, "1", AuthClaimTypes.ValueTypes[AuthClaimTypes.TitleVersion], Issuer),
            };

            if (deviceId.HasValue)
            {
                claims.Add(new Claim(AuthClaimTypes.DeviceId, deviceId.Value.ToString("X"), AuthClaimTypes.ValueTypes[AuthClaimTypes.DeviceId], Issuer));
            }

            if (!String.IsNullOrEmpty(platformType))
            {
                claims.Add(new Claim(AuthClaimTypes.DeviceType, platformType, AuthClaimTypes.ValueTypes[AuthClaimTypes.DeviceType], Issuer));
            }

            if (titleId.HasValue)
            {
                claims.Add(new Claim(AuthClaimTypes.TitleId, titleId.Value.ToString("D"), AuthClaimTypes.ValueTypes[AuthClaimTypes.TitleId], Issuer));
            }

            if (xuid.HasValue)
            {
                claims.Add(new Claim(AuthClaimTypes.Xuid, xuid.Value.ToString("D"), AuthClaimTypes.ValueTypes[AuthClaimTypes.Xuid], Issuer));
            }

            Collection<IClaimsIdentity> identities = new Collection<IClaimsIdentity>()
            {
                new ClaimsIdentity(claims, AuthenticationTypes.Federation)
            };

            return new ClaimsPrincipal(identities);
        }

        public static void SetClaimsOnThread(ulong callerXuid)
        {
            Thread.CurrentPrincipal = GetClaimsPrincipal(callerXuid);
        }

        public static void SetClaimsOnThread(ulong callerXuid, ulong deviceId)
        {
            Thread.CurrentPrincipal = GetClaimsPrincipal(callerXuid, deviceId);
        }

        public static void SetClaimsOnThread(ulong? callerXuid, uint? titleId, uint? platformType, ulong? deviceId)
        {
            Thread.CurrentPrincipal = GetClaimsPrincipal(callerXuid, titleId, platformType.ToString(), deviceId);
        }

        public static void SetClaimsOnThread(ulong? callerXuid, uint? titleId, string platformType, ulong? deviceId)
        {
            Thread.CurrentPrincipal = GetClaimsPrincipal(callerXuid, titleId, platformType, deviceId);
        }

        public static void SetClaimsOnThread(IPrincipal principal)
        {
            Thread.CurrentPrincipal = principal;
        }

        public static string GetXSTSTestToken(ulong userId, ulong machineId, uint titleId)
        {
            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.userPuid0 = userId;
            slot.machinePuid = machineId;
            slot.titleId = titleId;

            SimpleXSTSClient clt = new SimpleXSTSClient();
            string s = clt.GetTokenStringFromSTS(SimpleXSTSClient.CreateDefaultRST(), slot, 0);
            return string.Format("Authorization: XBL2.0 x={0}", s);
        }
    }
}
