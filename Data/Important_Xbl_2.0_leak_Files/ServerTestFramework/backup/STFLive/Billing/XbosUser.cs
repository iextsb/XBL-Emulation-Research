using System;
using System.Collections;
using System.Data;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserAccount;

namespace ServerTestFramework.LiveService.Billing
{
    /// <summary>
    /// Argo user for music and video purchase
    /// </summary>
    public class ArgoUser : XeUser
    {
        public ArgoUser()
            : base()
        {
            ArgoCreate(true, 0);
        }

        public ArgoUser(bool withPaymentInstrument)
            : base()
        {
            ArgoCreate(withPaymentInstrument, 0);
        }

        public ArgoUser(string gamerTag, Country countryId, ulong machinePuid, bool withPaymentInstrument) 
            : base(true, gamerTag, countryId)
        {
            ArgoCreate(withPaymentInstrument, machinePuid);
        }

        protected void ArgoCreate(bool withPaymentInstrument, ulong machinePuid)
        {
            if (machinePuid > 0)
                this.MachinePuid = machinePuid;
            if (withPaymentInstrument)
            {
                this.OfferId = Offers.GetBaseOfferId(Offers.BaseOffers.GoldCC1Year);
                this.PaymentInstrumentType = PaymentInstrumentInfoEx.PaymentInstrumentTypeEnum.CreditCard;
                this.CreditCardInfo = CreditCardRandomizer.GenerateVisaCard();
            }
            if (this.Create() == 0) throw new UnexpectedTestResultException("XeUser.Create() failed: " + this.GetDumpString());
            UodbWS.WaitForQueueRemoval(this.UserPuid, false);
        }
    }

    /// <summary>
    /// Xenon user used by Xbos
    /// </summary>
    public class XbosUser
    {
        public const ulong DefaultMachinePuid = 0xfa00000012341234;
        public delegate void CustomizeXeUserDelegate(XeUser user);

        // user account types
        public const byte Xbox1Account = 0;
        public const byte XboxComAccount = 1;
        public const byte XenonAccount = 2;
        public const byte ZuneAccount = 3;
        public const byte PanoramaAccount = 4;

        // Xbox1 user, default to not waiting callback
        public static Owner Xbox1User()
        {
            return Xbox1User(false);
        }

        // Xbox1 user
        public static Owner Xbox1User(bool waitForCallbackCompletion)
        {
            UacsCommon UACS = new UacsCommon();
            Owner owner = UACS.GenerateOwner();
            if (owner.Create() == 0)
                throw new UnexpectedTestResultException("Owner.Create() failed: " + owner.GetDumpString());

            UodbWS.WaitForQueueRemoval(owner.UserPuid, waitForCallbackCompletion);

            return owner;
        }

        public static ulong Xbox1MigratedUser()
        {
            // create an xbox1 user
            Owner owner = Xbox1User();

            // migrate the xbox1 user
            XRLXeMigrateXbox1User request = new XRLXeMigrateXbox1User();
            XRLXeMigrateXbox1UserResponse response = new XRLXeMigrateXbox1UserResponse();

            request.SignedUserPassportPuid = PassportUtilities.GenerateSessionToken(request.Slot.Key);
            request.SignedParentPassportPuid = request.SignedUserPassportPuid;
            request.UserPassportMemberName = "xbltest-" + Guid.NewGuid().ToString() + Global.PassportMemberDomain;
            request.OfflineXuid = 0;

            // link the xbox1 account to the web
            ulong passportPuid = PassportUtilities.GetPuidFromSessionToken(request.SignedUserPassportPuid);
            owner.LinkToPassport(passportPuid);

            if (!request.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeMigrateXbox1User failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeMigrateXbox1User returned XErr=0x{0:x}", request.XErr));

            return owner.UserPuid;
        }

        public static XeUser MinorUser()
        {
            XeUser parent = new XeUser(true);
            ulong userPuid = parent.Create();
            if (userPuid == 0) throw new UnexpectedTestResultException("Parent XeUser.Create failed: " + parent.GetDumpString());
            XeUser user = new XeUser(true);
            userPuid = user.CreateMinor(parent, true);  // minor
            if (userPuid == 0) throw new UnexpectedTestResultException("Minor XeUser.Create failed: " + user.GetDumpString());
            Global.RO.Info("A minor user is created");
            
            return user;
        }

        public static XeUser JuvenileUser()
        {
            XeUser parent = new XeUser(true);
            ulong userPuid = parent.Create();
            if (userPuid == 0) throw new UnexpectedTestResultException("Parent XeUser.Create failed: " + parent.GetDumpString());
            XeUser user = new XeUser(true);
            userPuid = user.CreateMinor(parent, false); // Juvenile
            if (userPuid == 0) throw new UnexpectedTestResultException("Juvenile XeUser.Create failed: " + user.GetDumpString());
            Global.RO.Info("A juvenile user is created");

            return user;
        }

        // Xenon silver user, default to not waiting callback
        public static XeUser XenonSilverUser()
        {
            return XenonSilverUser(0, false);
        }

        public static XeUser XenonSilverUser(ulong machinePuid)
        {
            return XenonSilverUser(machinePuid, false);
        }

        // Xenon silver user
        public static XeUser XenonSilverUser(ulong machinePuid, bool waitForCallbackCompletion)
        {
            return XenonSilverUser(machinePuid, waitForCallbackCompletion, "", XeUser.Country.US, XeUser.Language.en);
        }

        public static XeUser XenonSilverUser(ulong machinePuid, bool waitForCallbackCompletion, string gamerTag, XeUser.Country country, XeUser.Language language)
        {
            return XenonSilverUser(machinePuid, waitForCallbackCompletion, gamerTag, country, language, null);
        }

        public static XeUser XenonSilverUser(ulong machinePuid, bool waitForCallbackCompletion, string gamerTag, XeUser.Country country, XeUser.Language language, CustomizeXeUserDelegate customize)
        {
            XeUser user;
            if (string.IsNullOrEmpty(gamerTag))
                user = new XeUser(true, country);
            else
                user = new XeUser(true, gamerTag, country);
            user.LanguageId = (ushort)language;
            if (machinePuid > 0)
                user.MachinePuid = machinePuid;

            // execute customization delegate (if one was provided)
            if (customize != null)
            {
                customize(user);
            }

            if (user.Create() == 0) throw new UnexpectedTestResultException("XeUser.Create() failed: " + user.GetDumpString());
            UodbWS.WaitForQueueRemoval(user.UserPuid, waitForCallbackCompletion);

            return user;
        }

        // Xenon gold user, default to PP 1 year and not waiting callback
        public static XeUser XenonGoldUser()
        {
            return XenonGoldPPUser();
        }

        public static XeUser XenonGoldUser(XeUser.Country country, bool waitForCallbackCompletion)
        {
            XeUser user = new XeUser(true, country);
            user.CreateAsGold = true;

            if (user.Create() == 0) throw new UnexpectedTestResultException("XeUser.Create() failed: " + user.GetDumpString());
            UodbWS.WaitForQueueRemoval(user.UserPuid, waitForCallbackCompletion);

            return user;
        }

        public static XeUser XenonGoldUser(ulong machinePuid)
        {
            return XenonGoldPPUser(machinePuid);
        }

        // Xenon gold PP user, default to PP 1 year and not waiting callback
        public static XeUser XenonGoldPPUser()
        {
            return XenonGoldPPUser(0);
        }

        public static XeUser XenonGoldPPUser(ulong machinePuid)
        {
            return XenonGoldPPUser(Offers.BaseOffers.GoldPP1Year, machinePuid, false);
        }

        // Xenon gold CC user, default to CC 1 year and not waiting callback
        public static XeUser XenonGoldCCUser()
        {
            return XenonGoldCCUser(Offers.BaseOffers.GoldCC1Year, 0, false);
        }

        // Xenon gold PP user
        public static XeUser XenonGoldPPUser(Offers.BaseOffers ppOffer, ulong machinePuid, bool waitForCallbackCompletion)
        {
            XeUser user = new XeUser(true);
            if (machinePuid > 0)
                user.MachinePuid = machinePuid;
            user.OfferId = Offers.GetBaseOfferId(ppOffer);
            user.BillingToken = Offers.GetBaseOfferPrepaidVoucherCode(ppOffer);

            if (user.Create() == 0) throw new UnexpectedTestResultException("XeUser.Create() failed: " + user.GetDumpString());
            UodbWS.WaitForQueueRemoval(user.UserPuid, waitForCallbackCompletion);

            return user;
        }

        // Xenon gold CC user
        public static XeUser XenonGoldCCUser(Offers.BaseOffers ccOffer, ulong machinePuid, bool waitForCallbackCompletion)
        {
            XeUser user = new XeUser(true);
            if (machinePuid > 0)
                user.MachinePuid = machinePuid;
            user.OfferId = Offers.GetBaseOfferId(ccOffer);
            user.PaymentInstrumentType = PaymentInstrumentInfoEx.PaymentInstrumentTypeEnum.CreditCard;
            user.CreditCardInfo = CreditCardRandomizer.GenerateVisaCard();

            if (user.Create() == 0) throw new UnexpectedTestResultException("XeUser.Create() failed: " + user.GetDumpString());
            UodbWS.WaitForQueueRemoval(user.UserPuid, waitForCallbackCompletion);

            return user;
        }

        // common function
        public static void DisableSub(ulong userPuid, SubscriptionStatus status, bool violation, int numOfSub, int statusId)
        {
            DisableSub(userPuid, status, violation, numOfSub, statusId, null);
        }

        // common function
        public static void DisableSub(ulong userPuid, SubscriptionStatus status, bool violation, int numOfSub, int statusId, string serviceInstanceId)
        {
            // keep track of the last change time, so we can wait on SCG long enough
            SubscriptionInfo[] si = UodbWS.GetUserServiceIDs(userPuid);
            DateTime lastChange = DateTime.UtcNow.AddYears(-100);
            for (int i = 0; i < si.Length; i++)
            {
                if (lastChange < si[i].changeTime)
                    lastChange = si[i].changeTime;
            }

            XRLDisableSubscription request = new XRLDisableSubscription();

            request.UserPuid = userPuid;
            if (serviceInstanceId == null)
                request.ServiceInstanceId = UodbWS.GetUsersSubscriptionInstanceId(userPuid);
            else
                request.ServiceInstanceId = serviceInstanceId;
            request.SubscriptionStatusId = (int)status;
            request.AddViolation = violation;

            // need the machine puid match, otherwise AddPaymentInstrument will fail
            request.ManualPopulateSlot();
            request.Slot.machinePuid = 0xfa00000012341234;

            if (!request.Execute())
                throw new UnexpectedTestResultException("DisableSubscription failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("DisableSubscription returned XErr=0x{0:x}", request.XErr));

            // give SCG enough time to process, max wait 240 seconds
            DateTime newLastChange = DateTime.UtcNow.AddYears(-100);
            for (int num = 0; num < 80; num++)
            {
                Global.RO.Info("Attemp #" + num);
                System.Threading.Thread.Sleep(3000);
                // get the new last change time
                si = UodbWS.GetUserServiceIDs(userPuid);
                newLastChange = DateTime.UtcNow.AddYears(-100);
                for (int i = 0; i < si.GetLength(0); i++)
                {
                    if (newLastChange < si[i].changeTime)
                        newLastChange = si[i].changeTime;
                }
                if (newLastChange > lastChange)
                    break;
            }

            Global.RO.Info("Number of subscriptions: {0:}", si.GetLength(0));
            for (int i = 0; i < si.GetLength(0); i++)
            {
                Global.RO.Info("{0} subscription status: {1}", i, si[i].statusId);
            }

            // get user type from t_users table
            byte userType = Convert.ToByte(UodbWS.GetUserProperty(userPuid, "ti_account_type"));
            Global.RO.Info("Status: " + status.ToString() + ", violation: " + violation + ", Account type in t_users table: " + userType);
            if (userType == XenonAccount)
            {
                byte downGraded = Convert.ToByte(UodbWS.GetUserProperty(userPuid, "f_downgraded"));
                Global.RO.Info("f_downgraded flag in t_users table: " + downGraded);
                if (statusId >= 3 && statusId <= 4 && !violation)
                {
                    // Flag the user as having been downgraded to silver (only if no billing violations) and not suspended
                    if (downGraded != 1)
                        throw new UnexpectedTestResultException("Downgraded flag should be 1");
                }
            }

            // suspened, canceled, expired
            if (statusId >= 2 && statusId <= 4)
            {
                // account requires management
                UserInfo ui = UodbWS.GetUserInfo(userPuid);
                Global.RO.Info("BillingAccountStatus in t_users table: " + ui.billingAccountStatus.ToString("X"));
                if (ui.billingAccountStatus != 0x80151200) // XONLINE_E_LOGON_USER_ACCOUNT_REQUIRES_MANAGEMENT
                    throw new UnexpectedTestResultException("User status: 0x" + ui.billingAccountStatus.ToString("X"));
            }

            if (si.GetLength(0) != numOfSub)
                throw new UnexpectedTestResultException(string.Format("Expected number of subscription - {0}, returned - {1}", numOfSub, si.GetLength(0)));
            for (int i = 0; i < numOfSub; i++)
            {
                if (si[i].statusId != statusId)
                {
                    // statusId 10 is the old subscription
                    if (si[i].statusId == 10 || si[i].statusId == 0)
                        continue;
                    else
                        throw new UnexpectedTestResultException(string.Format("Expected status id - {0}, returned - {1}", statusId, si[i].statusId));
                }
            }
        }

        public static XRLXeSubscriptionEnumerateResponse XeSubscriptionEnumerate(ulong userPuid, byte countryId, ushort languageId, uint offerType, ushort requestFlags)
        {
            return XeSubscriptionEnumerate(userPuid, countryId, languageId, offerType, requestFlags, XOn.XENON_DASH_TITLE_ID);
        }

        public static XRLXeSubscriptionEnumerateResponse XeSubscriptionEnumerate(ulong userPuid, byte countryId, ushort languageId, uint offerType, ushort requestFlags, uint titleId)
        {
            XRLXeSubscriptionEnumerate enumRequest = new XRLXeSubscriptionEnumerate();
            XRLXeSubscriptionEnumerateResponse enumResponse = new XRLXeSubscriptionEnumerateResponse();

            enumRequest.UserPuid = userPuid;
            enumRequest.UserTier = UodbWS.GetUserTier(userPuid);
            enumRequest.TitleID = titleId;
            enumRequest.CountryID = countryId;
            enumRequest.LanguageID = languageId;
            enumRequest.GameRating = 0xFF;  // all possible game rating
            enumRequest.OfferType = offerType;
            enumRequest.PaymentType = (uint)PaymentTypeEnum.All;
            enumRequest.RequestFlags = requestFlags;

            if (!enumRequest.Execute(out enumResponse))
                throw new UnexpectedTestResultException("XRLXeSubscriptionEnumerate failed: " + enumRequest.GetDumpString());
            if (enumRequest.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeSubscriptionEnumerate returned XErr=0x{0:x}", enumRequest.XErr));

            Global.RO.Info(enumResponse.OffersReturned.ToString() + " eligible subscription(s) found.");

            for (int i = 0; i < enumResponse.OffersReturned; i++)
            {
                Global.RO.Info("\t" + i.ToString() + " - offerid:0x" + enumResponse.Subscriptions[i].OfferID.ToString("X") +
                               " name:" + enumResponse.Subscriptions[i].OfferName);
            }
            return enumResponse;
        }

        public enum UserSubType
        {
            Gold,
            Silver,
            FreeTrial,
            FortyEightHoursGamePlay
        };

        /// <summary>
        /// check if the user has the correct privileges
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="pType"></param>
        public static void CheckDefaultPrivileges(ulong userPuid, UserSubType pType)
        {
            UserPrivileges privs = new UserPrivileges(XeGetUserWebInfo(userPuid).UserPrivileges);

            Global.RO.Info("CheckDefaultPrivileges for " + pType);

            ArrayList a = new ArrayList();

            if (pType == UserSubType.Gold)
            {
                a.AddRange(UserPrivileges._goldDefaults);
            }
            else if (pType == UserSubType.Silver)
            {
                a.AddRange(UserPrivileges._silverDefaults);
            }
            else if (pType == UserSubType.FortyEightHoursGamePlay)
            {
                a.AddRange(UserPrivileges._silverDefaults);
                a.AddRange(UserPrivileges._48HoursGamePlayAddon);
            }
            else if (pType == UserSubType.FreeTrial)
            {
                a.AddRange(UserPrivileges._silverDefaults);
                a.AddRange(UserPrivileges._freeTrialAddon);
            }

            for (byte i = UserPrivileges.XONLINE_PRIVILEGE_MIN; i <= UserPrivileges.XONLINE_PRIVILEGE_MAX; i++)
            {
                if (!a.Contains(i))
                {
                    ValueCheck.IsTrue(!privs[(int)i], "Should not set Privilege: " + i);
                }
                else
                    ValueCheck.IsTrue(privs[(int)i], "Missing Privilege: " + i);

                if (i == UserPrivileges.XONLINE_PRIVILEGE_MAX) break;
            }

            Global.RO.Success("CheckDefaultPrivileges passed");
        }

        // get user privileges through an API for web
        public static XRLXeGetUserWebInfoResponse XeGetUserWebInfo(ulong userPuid)
        {
            XRLXeGetUserWebInfo requestWeb = new XRLXeGetUserWebInfo();
            XRLXeGetUserWebInfoResponse response = new XRLXeGetUserWebInfoResponse();
            requestWeb.UserPuid = userPuid;
            if (!requestWeb.Execute(out response))
                throw new UnexpectedTestResultException("XRLXeGetUserWebInfo failed: " + requestWeb.GetDumpString());
            if (requestWeb.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeGetUserWebInfo returned XErr=0x{0:x}", requestWeb.XErr));
            return response;
        }

        public static void UpdatePrivilege(ulong userPuid, bool grant, int priv)
        {
            UserPrivileges oldPrivs;
            UserPrivileges newPrivs;
            UserPrivileges revokePrivs;
            oldPrivs = new UserPrivileges(XeGetUserWebInfo(userPuid).UserPrivileges);

            XRLXeUpdateParentalControls request = new XRLXeUpdateParentalControls();

            request.UserPuid = userPuid;
            request.Source = "stftest"; // this is the grantor of the priv (for auditing)
            UserPrivileges privs = new UserPrivileges();
            UserPrivileges restrictPrivs = new UserPrivileges();
            privs.SetAllPrivs(true);
            privs.SetPrivilege(priv, grant);
            restrictPrivs.SetAllPrivs(false);
            restrictPrivs.SetPrivilege(priv, !grant);

            request.UserGrantPrivileges = privs.ToArray();
            request.UserRestrictPrivileges = restrictPrivs.ToArray();
            request.ManualPopulateSlot();
            request.Slot.wBuildNumber = 2908; // a build number for 2006 sprind release
            request.Slot.wMajorVersion = 2;
            request.Slot.wMinorVersion = 0;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XeUpdateParentalControlsTests failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XeUpdateParentalControlsTests returned XErr=0x{0:x}", request.XErr));

            // get the updated privileges
            privs = new UserPrivileges(XeGetUserWebInfo(userPuid).UserPrivileges);
            UodbWS.GetUserPrivileges(userPuid, out newPrivs, out revokePrivs);

            //if (privs.ToArray()[7] != 0x9bf9a000)    // same as the silver adult account
            //    throw new UnexpectedTestResultException("The privileges are not updated as expected.");
            //if (revokePrivs.ToArray()[7] != 0x04000000)
            //    throw new UnexpectedTestResultException("Revoke privileges don't match for video message.");
        }
    }
}
