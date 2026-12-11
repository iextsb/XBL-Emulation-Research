using System;
using System.Data.SqlTypes;
using System.Security.Cryptography;
using System.Text;
using System.IO;

using ServerTestFramework;
using ServerTestFramework.LiveService.FakeSG;

using xonline.common.offer;
using xonline.common.billing;
using xonline.common.diagnostics;
using xonline.common.puidmgr;
using xonline.common.service;
using xonline.common.user;
using xonline.common.utilities;
using xonline.common.protocol;
using xonline.common.stfutil;

namespace xonline.common.stfutil
//namespace UacsDevTest
{
    public class PassportTestUtil
    {
        public static string GenerateRandomPassportMemberName()
        {
            RandomNumberGenerator rand = RandomNumberGenerator.Create();
            byte[] nameBytes = new byte[8];
            rand.GetBytes(nameBytes);
            return String.Format("Xe{0}@xboxtest.com", PassportClient.ByteArrayToString(nameBytes));
        }

        public static uint Create(
            string passportMemberName,
            string password,
            string secretQuestion,
            string secretAnswer,
            DateTime birthdate,
            byte countryId,
            out byte[] sessionToken
        )
        {
            XePassportCreateRequest req = new XePassportCreateRequest();
            XePassportCreateResponse resp = new XePassportCreateResponse();
            byte[] encryptedCredentials = null;
            HResult hr = HResult.E_FAIL;

            XRLObject2 xrlo = null;

            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.machinePuid = 0;
            slot.userPuid0 = 0;

            if ( PassportClientGlobal.Global is PassportClient)
            {
                PassportClient passport = (PassportClient) PassportClientGlobal.Global;
                passport.TestGenerateEncryptedCredentials("", password,
                    secretAnswer, out encryptedCredentials);
            }
            else if ( PassportClientGlobal.Global is FakePassportClient )
            {
                FakePassportClient passport = (FakePassportClient) PassportClientGlobal.Global;
                passport.TestGenerateEncryptedCredentials("", password,
                    secretAnswer, out encryptedCredentials);
            }
            else
            {
                throw new Exception("PassportClientGlobal.Global is neither an instance of PassportClient nor FakePassportClient!");
            }
            
            req.passportMemberName = passportMemberName;
            req.secretQuestion     = secretQuestion;
            req.encryptedPassword  = encryptedCredentials;
            req.birthdate          = birthdate;
            req.countryId          = countryId;
            
            xrlo = resp;
            hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.User_Account, req.Xrl, req, ref xrlo);

            if(HResult.Succeeded(hr))
            {
                sessionToken = resp.sessionToken;
            }
            else
            {
                sessionToken = null;
            }

            return hr;
        }
        
        public static uint Create(
            string passportMemberName,
            string password,
            string secretQuestion,
            string secretAnswer,
            out byte[] sessionToken
        )
        {
            XePassportCreateRequest req = new XePassportCreateRequest();
            XePassportCreateResponse resp = new XePassportCreateResponse();
            byte[] encryptedCredentials = null;
            HResult hr = HResult.E_FAIL;

            XRLObject2 xrlo = null;

            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.machinePuid = 0;
            slot.userPuid0 = 0;

            if ( PassportClientGlobal.Global is PassportClient)
            {
                PassportClient passport = (PassportClient) PassportClientGlobal.Global;
                passport.TestGenerateEncryptedCredentials("", password,
                    secretAnswer, out encryptedCredentials);
            }
            else if ( PassportClientGlobal.Global is FakePassportClient )
            {
                FakePassportClient passport = (FakePassportClient) PassportClientGlobal.Global;
                passport.TestGenerateEncryptedCredentials("", password,
                    secretAnswer, out encryptedCredentials);
            }
            else
            {
                throw new Exception("PassportClientGlobal.Global is neither an instance of PassportClient nor FakePassportClient!");
            }

            req.passportMemberName = passportMemberName;
            req.secretQuestion     = secretQuestion;
            req.encryptedPassword  = encryptedCredentials;

            xrlo = resp;
            hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.User_Account, req.Xrl, req, ref xrlo);

            if(HResult.Succeeded(hr))
            {
                sessionToken = resp.sessionToken;
            }
            else
            {
                sessionToken = null;
            }

            return hr;
        }

        public static byte[] Create()
        {
            HResult hr;
            string pmn = GenerateRandomPassportMemberName();
            byte[] sessionToken;

            hr = Create(pmn, "supersecret", "What's your favorite colour?", "magenta", out sessionToken);

            if(HResult.Failed(hr))
                throw new Exception("Failed to create passport. hr = " + hr.ToString());

            return sessionToken;
        }

        public static uint Login(
            string passportMemberName,
            string password,
            out byte[] sessionToken
        )
        {
            return Login(
                    passportMemberName,
                    password,
                    XOn.XONLINE_PASSPORT_LOGIN_MESSENGER_SERVICE_ID,
                    out sessionToken);
        }

        public static uint Login(
            string passportMemberName,
            string password,
            int serviceId,
            out byte[] sessionToken
        )
        {
            PassportClient passport;
            byte[] encSesKey;
            byte[] encPassw;
            byte[] encReq;
            XePassportLoginRequest req;
            XePassportLoginResponse rep;
            HResult hr = HResult.E_FAIL;

            passport = (PassportClient) PassportClientGlobal.Global;
            passport.TestGenerateEncryptedLoginParts(
                password,
                out encSesKey,
                out encPassw,
                out encReq);

            req = new XePassportLoginRequest();
            req.passportMemberName    = passportMemberName;
            req.encryptedSessionKey   = encSesKey;
            req.encryptedPassword     = encPassw;
            req.encryptedTokenRequest = encReq;
            req.serviceId             = serviceId;

            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.machinePuid = 0;
            slot.userPuid0 = 0;

            rep = new XePassportLoginResponse();
            XRLObject2 xrlo = rep;
            hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.User_Account, req.Xrl, req, ref xrlo);

            if(HResult.Succeeded(hr))
            {
                sessionToken = rep.sessionToken;
            }
            else
            {
                sessionToken = new byte[0];
            }

            return hr;
        }

        public static uint ChangePassword(
            byte[] sessionToken,
            string pmn,
            string oldPassword,
            string newPassword
        )
        {
            byte[] encryptedCredentials;
            PassportClient passport;
            HResult hr = HResult.E_FAIL;

            passport = (PassportClient) PassportClientGlobal.Global;
            passport.TestGenerateEncryptedCredentials(oldPassword, newPassword,
                "", out encryptedCredentials);

        #if false
            hr = passport.ChangePassword(GetPuidFromSignedPuid(sessionToken), pmn, encryptedCredentials);
        #else
            XePassportChangePasswordRequest req = new XePassportChangePasswordRequest();
            req.sessionToken       = sessionToken;
            req.passportMemberName = pmn;
            req.encryptedPassword  = encryptedCredentials;

            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.machinePuid = 0;
            slot.userPuid0 = 0;

            hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.User_Account, req.Xrl, req);
        #endif

            return hr;
        }

        public static UInt64 GetPuidFromSignedPuid(
            byte[] signedPuid)
        {
            BinaryReader br = new BinaryReader(new MemoryStream(signedPuid));
            return br.ReadUInt64();
        }
    }
}
