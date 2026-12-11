using System;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

using ServerTestFramework;
using ServerTestFramework.LiveService.FakeSG;

using xonline.common.billing;
using xonline.common.diagnostics;
using xonline.common.protocol;
using xonline.common.puidmgr;
using xonline.common.service;
using xonline.common.user;
using xonline.common.utilities;

namespace xonline.common.stfutil
{
    public class AccountsUtil
    {
        public static CSGInfo CreateSGInfoSlot()
        {
            ulong machinePuid = PUIDMgr.GetNewXenonPuid();
            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();

            slot.machinePuid = machinePuid;
            slot.languageID = (ushort)1;

            slot.wMajorVersion = 2;
            slot.wMinorVersion = 0;
            slot.wBuildNumber = 6509;
            slot.wQFENumber = 0;

            slot.titleId = XOn.XENON_LIVE_SIGNUP_TITLE_ID;
            slot.authDataFlags |= xonline.common.service.SGInfo.XONLINE_AUTHDATA_FLAGS_ISXENON_MASK;

            return slot;
        }

        public static CSGInfo CreateSGInfoSlot(User u)
        {
            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();

            slot.machinePuid = u.MachinePuid;
            slot.languageID = (ushort)u.LanguageId;
            slot.userPuid0 = u.Puid;
            slot.userFlag0 = ((((uint)u.Tier << 4) << 8) | (uint)u.CountryId) << 8;
            slot.wMajorVersion = 2;
            slot.wMinorVersion = 0;
            slot.wBuildNumber = 6509;
            slot.wQFENumber = 0;

            if ( u.AccountType == User.XenonAccount )
            {
                slot.titleId = XOn.XENON_LIVE_SIGNUP_TITLE_ID;
                slot.authDataFlags |= xonline.common.service.SGInfo.XONLINE_AUTHDATA_FLAGS_ISXENON_MASK;
            }
            else if ( u.AccountType == User.Xbox1Account )
            {
                slot.titleId = XOn.DASH_TITLE_ID;
                slot.authDataFlags &= (~xonline.common.service.SGInfo.XONLINE_AUTHDATA_FLAGS_ISXENON_MASK);
            }

            if ( u.IsJuvenileAccount )
            {
                slot.userFlag0 |= 0x01000000;
            }

            return slot;
        }

        public static string CreateHttpAuthData()
        {
            HTTPAuthData httpAuthData = new HTTPAuthData();
            httpAuthData.OverrideTitleID = XOn.WEB_TITLE_ID;
            httpAuthData.OverrideXboxID = 0;

            httpAuthData.OverridePrivileges[0] |= ((uint)1) << (byte)xonline.common.service.XOService.User_Account;
            httpAuthData.OverrideNumPrivileges++;

            httpAuthData.OverridePrivileges[0] |= ((uint)1) << (byte)xonline.common.service.XOService.Base_Subscription;
            httpAuthData.OverrideNumPrivileges++;

            string authData = httpAuthData.GetBase64EncodedString();
            return authData;
        }

        public static string CreateHttpAuthData(User u)
        {
            HTTPAuthData httpAuthData = new HTTPAuthData();
            httpAuthData.OverrideTitleID = XOn.WEB_TITLE_ID;
            httpAuthData.OverrideXboxID = 0;

            uint dwUserFlags = 0;
            XUIDAndTrust.SetUserFlagCountry(ref dwUserFlags, (uint)u.CountryId);
            XUIDAndTrust.SetUserFlagLanguage(ref dwUserFlags, (uint)u.LanguageId);
            XUIDAndTrust.SetUserFlagTier(ref dwUserFlags, (uint)u.Tier);

            httpAuthData.LogonUsers[0] = new XUIDAndTrust(u.Puid, dwUserFlags, 0.0F);

            httpAuthData.OverridePrivileges[0] |= ((uint)1) << (byte)xonline.common.service.XOService.Base_Subscription;
            httpAuthData.OverrideNumPrivileges++;

            httpAuthData.OverridePrivileges[0] |= ((uint)1) << (byte)xonline.common.service.XOService.User_Account;
            httpAuthData.OverrideNumPrivileges++;

            httpAuthData.OverridePrivileges[0] |= ((uint)1) << (byte)xonline.common.service.XOService.Billing_Offering;
            httpAuthData.OverrideNumPrivileges++;

            string authData = httpAuthData.GetBase64EncodedString();
            return authData;
        }

        public static User CreateAdultUser()
        {
            return CreateAdultUser(103, PaymentInstrumentTypeEnum.CreditCard, CardTypeEnum.Visa);
        }

        public static User CreateAdultUser(byte countryId)
        {
            return CreateAdultUser(countryId, PaymentInstrumentTypeEnum.CreditCard, CardTypeEnum.Visa);
        }

        public static User CreateAdultUser(CardTypeEnum ccType)
        {
            return CreateAdultUser(103, PaymentInstrumentTypeEnum.CreditCard, ccType);
        }

        public static User CreateAdultUser(byte countryId, CardTypeEnum ccType)
        {
            return CreateAdultUser(countryId, PaymentInstrumentTypeEnum.CreditCard, ccType);
        }

        public static User CreateAdultUser(PaymentInstrumentTypeEnum piType, CardTypeEnum ccType)
        {
            return CreateAdultUser(103, piType, ccType);
        }

        public static User CreateAdultUser(byte countryId, PaymentInstrumentTypeEnum piType, CardTypeEnum ccType)
        {
            CreateLiveAccountRequest req = CreateAdultUserRequest(countryId, piType, ccType);
            return CreateUserFromRequest(req);
        }

        public static User CreateJuvenileUser()
        {
            return CreateJuvenileUser(103, PaymentInstrumentTypeEnum.CreditCard, CardTypeEnum.Visa);
        }

        public static User CreateJuvenileUser(byte countryId)
        {
            return CreateJuvenileUser(countryId, PaymentInstrumentTypeEnum.CreditCard, CardTypeEnum.Visa);
        }

        public static User CreateJuvenileUser(byte countryId, CardTypeEnum ccType)
        {
            return CreateJuvenileUser(countryId, PaymentInstrumentTypeEnum.CreditCard, ccType);
        }

        public static User CreateJuvenileUser(PaymentInstrumentTypeEnum piType, CardTypeEnum ccType)
        {
            return CreateJuvenileUser(103, piType, ccType);
        }

        public static User CreateJuvenileUser(byte countryId, PaymentInstrumentTypeEnum piType, CardTypeEnum ccType)
        {
            CreateLiveAccountRequest req = CreateJuvenileUserRequest(countryId, piType, ccType);
            return CreateUserFromRequest(req);
        }

        public static User CreateUserFromRequest(CreateLiveAccountRequest req)
        {
            return CreateUserFromRequest(req, null);
        }

        public static User CreateUserFromRequest(CreateLiveAccountRequest req, WebHeaderCollection httpHeaders)
        {
            CreateLiveAccountResponse resp = new CreateLiveAccountResponse();

            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.machinePuid = req.machinePuid;
            slot.userPuid0 = 0;
            slot.titleId = XOn.XENON_LIVE_SIGNUP_TITLE_ID;
            slot.authDataFlags |= xonline.common.service.SGInfo.XONLINE_AUTHDATA_FLAGS_ISXENON_MASK;

            XRLObject2 xrlo = resp;
            HResult hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.User_Account, req.Xrl, httpHeaders, req, ref xrlo);

            if ( false == HResult.Succeeded(hr) )
            {
                throw new XRLException(hr, XEvent.Id.COMMON_CODE_199, "CreateUserFromRequest: CreateLiveAccount failed.");
            }

            User u = new User();
            u.Load(resp.userPuid);

            return u;
        }

        public static CreateLiveAccountRequest CreateAdultUserRequest()
        {
            return CreateAdultUserRequest(103, PaymentInstrumentTypeEnum.CreditCard, CardTypeEnum.Visa);
        }

        public static CreateLiveAccountRequest CreateAdultUserRequest(byte countryId)
        {
            return CreateAdultUserRequest(countryId, PaymentInstrumentTypeEnum.CreditCard, CardTypeEnum.Visa);
        }

        public static CreateLiveAccountRequest CreateAdultUserRequest(CardTypeEnum ccType)
        {
            return CreateAdultUserRequest(103, PaymentInstrumentTypeEnum.CreditCard, ccType);
        }

        public static CreateLiveAccountRequest CreateAdultUserRequest(byte countryId, CardTypeEnum ccType)
        {
            return CreateAdultUserRequest(countryId, PaymentInstrumentTypeEnum.CreditCard, ccType);
        }

        public static CreateLiveAccountRequest CreateAdultUserRequest(PaymentInstrumentTypeEnum piType, CardTypeEnum ccType)
        {
            return CreateAdultUserRequest(103, piType, ccType);
        }

        public static CreateLiveAccountRequest CreateAdultUserRequest(byte countryId, PaymentInstrumentTypeEnum piType, CardTypeEnum ccType)
        {
            CreateLiveAccountRequest req = CreateUserRequest(countryId, piType, ccType);
            req.birthdate = new DateTime(1970, 1, 1);

            return req;
        }

        public static CreateLiveAccountRequest CreateJuvenileUserRequest()
        {
            return CreateJuvenileUserRequest(103, PaymentInstrumentTypeEnum.CreditCard, CardTypeEnum.Visa);
        }

        public static CreateLiveAccountRequest CreateJuvenileUserRequest(byte countryId)
        {
            return CreateJuvenileUserRequest(countryId, PaymentInstrumentTypeEnum.CreditCard, CardTypeEnum.Visa);
        }

        public static CreateLiveAccountRequest CreateJuvenileUserRequest(CardTypeEnum ccType)
        {
            return CreateJuvenileUserRequest(103, PaymentInstrumentTypeEnum.CreditCard, ccType);
        }

        public static CreateLiveAccountRequest CreateJuvenileUserRequest(byte countryId, PaymentInstrumentTypeEnum piType, CardTypeEnum ccType)
        {
            CreateLiveAccountRequest req = CreateUserRequest(countryId, piType, ccType);

            // juvenile accounts have different owner passport puid
            req.signedOwnerPassportPuid = PassportTestUtil.Create();

            // set age to the country's min user age
            int minUserAge = CountryDictionary.MinAge(countryId).User;
            DateTime now = DateTime.UtcNow;

            req.birthdate = new DateTime(now.Year - minUserAge, now.Month, now.Day);

            return req;
        }

        public static CreateLiveAccountRequest CreateUserRequest(byte countryId, PaymentInstrumentTypeEnum piType, CardTypeEnum ccType)
        {
            CreateLiveAccountRequest req = CreateGenericLiveAccountRequest();

            req.addressInfo = CreateAddressInfo(countryId);
            req.countryId = countryId;
            req.languageId = xonline.common.service.XOn.XC_LANGUAGE_ENGLISH;

            req.paymentInstrumentType = (byte) piType;
            switch (piType)
            {
            case PaymentInstrumentTypeEnum.CreditCard:
                req.creditCardInfo = CreateCreditCardInfo(ccType);
                break;
            case PaymentInstrumentTypeEnum.DirectDebit:
                req.directDebitInfo = CreateDirectDebitInfo();
                break;
            case PaymentInstrumentTypeEnum.None:
                req.offerId = 0;
                req.billingToken = "CRYCP-BM9W4-KH3B6-6MRQT-HHGBF";
                break;
            }

            return req;
        }

        public static AddressInfoData CreateAddressInfo()
        {
            return CreateAddressInfo(103); // US
        }

        public static AddressInfoData CreateAddressInfo(byte countryId)
        {
            AddressInfoData ai = new AddressInfoData();

            switch (countryId)
            {
            case 5:  // AT
                {
                    ai.street1 = "Liechtenstienstrabe 89";
                    ai.city = "Vienna";
                    ai.postalCode = "1090";
                }
                break;
            case 6:  // AU
                {
                    ai.street1 = "7 Haas";
                    ai.city = "Broome";
                    ai.state = "WA";
                    ai.postalCode = "6725";
                }
                break;
            case 8:  // BE
                {
                    ai.street1 = "20 Place Rogier";
                    ai.city = "Brussels";
                    ai.postalCode = "1210";
                }
                break;
            case 16: // CA
                {
                    ai.street1 = "1348 Robson Street";
                    ai.city = "Vancouver";
                    ai.state = "BC";
                    ai.postalCode = "V6E 1C5";
                }
                break;
            case 18: // CH
                {
                    ai.street1 = "TrockMatt 6c";
                    ai.city = "Othmarsingen";
                    ai.postalCode = "5504";
                }
                break;
            case 24: // DE
                {
                    ai.street1 = "111 Foo";
                    ai.city = "Mnchen";
                    ai.postalCode = "80788";
                }
                break;
            case 25: // DK
                {
                    ai.street1 = "Gammel Strand 50";
                    ai.city = "Kbenhavn";
                    ai.postalCode = "1202";
                }
                break;
            case 31: // ES
                {
                    ai.street1 = "Grand Via 12";
                    ai.city = "Madrid";
                    ai.postalCode = "28013";
                }
                break;
            case 32: // FI
                {
                    ai.street1 = "Pohjoinen Rautatiekatu 23";
                    ai.city = "Helsinki";
                    ai.postalCode = "00100";
                }
                break;
            case 34: // FR
                {
                    ai.street1 = "15 rue Edouard Manet";
                    ai.city = "Paris";
                    ai.postalCode = "75013";
                }
                break;
            case 35: // GB
                {
                    ai.street1 = "87-135 Brompton Road";
                    ai.street2 = "Knightsbridge";
                    ai.city = "London";
                    ai.postalCode = "SW1X 7XL";
                }
                break;
            case 39: // HK
                {
                    ai.street1 = "Salisbury Road";
                    ai.city = "Kowloon";
                }
                break;
            case 44: // IE
                {
                    ai.street1 = "4 Chapel Hill";
                    ai.city = "Kildaire";
                    ai.state = "Kildaire";
                }
                break;
            case 50: // IT
                {
                    ai.street1 = "Via A. Lamarmora 28";
                    ai.city = "Firenze";
                    ai.postalCode = "50121";
                }
                break;
            case 53: // JP
                {
                    ai.street1 = "\x1753415361677F89";
                    ai.city = "\x2D674C5E025E17533A53";
                    ai.state = "\x1753776D5390";
                    ai.postalCode = "0010010";
                }
                break;
            case 56: // KR
                {
                    ai.street1 = "123 Elm St.";
                    ai.city = "Seoul";
                    ai.postalCode = "110-700";
                }
                break;
            case 71: // MX
                {
                    ai.street1 = "Paseo de los cocoteros";
                    ai.city = "Nuevo Vallarta";
                    ai.state = "NAY";
                    ai.postalCode = "63735";
                }
                break;
            case 74: // NL
                {
                    ai.street1 = "Nieuwezijds Voorburgwal 5";
                    ai.city = "Amsterdam";
                    ai.postalCode = "1012 RC";
                }
                break;
            case 75: // NO
                {
                    ai.street1 = "Ruths Vei 25 B";
                    ai.city = "Oslo";
                    ai.postalCode = "0980";
                }
                break;
            case 76: // NZ
                {
                    ai.street1 = "Queen Street";
                    ai.city = "Methven";
                    ai.postalCode = "8353";
                }
                break;
            case 90: // SE
                {
                    ai.street1 = "Norra Vallgaton 62";
                    ai.city = "Malmo";
                    ai.postalCode = "20180";
                }
                break;
            case 91: // SG
                {
                    ai.street1 = "Joo Chait Road";
                    ai.city = "Singapore";
                    ai.postalCode = "427373";
                }
                break;
            case 101: // TW
                {
                    ai.street1 = "Pei Ta Road";
                    ai.city = "Hsinchu";
                    ai.postalCode = "300";
                }
                break;
            case 103: // US
            default:
                {
                    ai.street1 = "123 Main St.";
                    ai.street2 = "Apt. #321";
                    ai.state = "AK";
                    ai.city = "Eek";
                    ai.postalCode = "99578";
                }
                break;
            }
            return ai;
        }

        public static CreateLiveAccountRequest CreateGenericLiveAccountRequest()
        {
            CreateLiveAccountRequest req = new CreateLiveAccountRequest();

            req.titleId = XOn.XENON_LIVE_SIGNUP_TITLE_ID;
            req.machinePuid = PUIDMgr.GetNewXenonPuid();
            req.signedUserPassportPuid = PassportTestUtil.Create();
            req.signedOwnerPassportPuid = req.signedUserPassportPuid;
            req.gamertag = GetRandomGamertag();
            req.firstName = "Joe";
            req.lastName = "Blow";

            req.addressInfo = new AddressInfoData();

            req.phoneInfo = CreatePhoneInfo();
            req.email = req.gamertag + "@xboxtest.com";
            req.birthdate = new DateTime(1980,1,1);
            req.paymentInstrumentType = (byte) PaymentInstrumentTypeEnum.None;
            req.offerId = 0xFFFE07D18000000A;
            req.billingToken = "";

            req.creditCardInfo = new CreditCardInfoData();
            req.directDebitInfo = new DirectDebitInfoData();

            return req;
        }

        public static User CreateXbox1UserFromRequest(CreateAccountRequest caReq)
        {
            CreateAccountResponse caResp = new CreateAccountResponse();

            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            slot.machinePuid = caReq.machinePuid;
            slot.userPuid0 = 0;
            slot.titleId = XOn.DASH_TITLE_ID;

            XRLObject2 xrlo = caResp;
            HResult hr = StfXrlUtil.PostXrlRequest(ref slot, xonline.common.service.XOService.User_Account, caReq.Xrl, caReq, ref xrlo);

            if ( false == HResult.Succeeded(hr) )
            {
                throw new XRLException(hr, XEvent.Id.COMMON_CODE_200, "CreateUserFromRequest: CreateLiveAccount failed.");
            }

            User u = new User();
            u.Load(caResp.puid);

            return u;
        }

        public static CreateAccountRequest CreateXbox1JuvenileUserRequest(byte countryId, CardTypeEnum ccType)
        {
            CreateAccountRequest caReq = CreateGenericXbox1AccountRequest();

            AddressInfoData addr = CreateAddressInfo(countryId);
            caReq.street1    = addr.street1;
            caReq.street2    = addr.street2;
            caReq.city       = addr.city;
            caReq.district   = addr.district;
            caReq.state      = addr.state;
            caReq.postalCode = addr.postalCode;
            caReq.countryId  = countryId;
            caReq.languageId = xonline.common.service.XOn.XC_LANGUAGE_ENGLISH;

            CreditCardInfoData cc = CreateCreditCardInfo(ccType);
            caReq.cardTypeId = (byte) ccType;
            caReq.cardHolder = cc.accountHolderName;
            caReq.cardNumber = cc.accountNumber;
            caReq.cardExpiration = cc.expirationDate;

            // set age to the country's min user age
            int minUserAge = CountryDictionary.MinAge(countryId).User;
            DateTime now = DateTime.UtcNow;
            caReq.birthdate = new DateTime(now.Year - minUserAge, now.Month, now.Day);

            return caReq;
        }


        public static CreateAccountRequest CreateXbox1UserRequest(byte countryId, CardTypeEnum ccType)
        {
            CreateAccountRequest caReq = CreateGenericXbox1AccountRequest();

            AddressInfoData addr = CreateAddressInfo(countryId);
            caReq.street1    = addr.street1;
            caReq.street2    = addr.street2;
            caReq.city       = addr.city;
            caReq.district   = addr.district;
            caReq.state      = addr.state;
            caReq.postalCode = addr.postalCode;
            caReq.countryId  = countryId;
            caReq.languageId = xonline.common.service.XOn.XC_LANGUAGE_ENGLISH;

            CreditCardInfoData cc = CreateCreditCardInfo(ccType);
            caReq.cardTypeId = (byte) ccType;
            caReq.cardHolder = cc.accountHolderName;
            caReq.cardNumber = cc.accountNumber;
            caReq.cardExpiration = cc.expirationDate;

            return caReq;
        }


        public static CreateAccountRequest CreateGenericXbox1AccountRequest()
        {
            CreateAccountRequest caReq = new CreateAccountRequest();

            caReq.machinePuid = PUIDMgr.GetNewPUID();
            caReq.titleId = XOn.DASH_TITLE_ID;
            caReq.birthdate = new DateTime(1980,1,1);
            caReq.msSpam = 1;
            caReq.partnerSpam = 0;
            caReq.gamertag = GetRandomGamertag();
            caReq.firstName = "Joe";
            caReq.lastName = "Blow";
            caReq.email = caReq.gamertag + "@xboxtest.com";
            caReq.activationCode = "1111111111111111111111111";

            PhoneInfoData phoneInfo = CreatePhoneInfo();
            caReq.phonePrefix = phoneInfo.phonePrefix;
            caReq.phoneNumber = phoneInfo.phoneNumber;
            caReq.phoneExtension = phoneInfo.phoneExtension;

            return caReq;
        }

        public static PhoneInfoData CreatePhoneInfo()
        {
            PhoneInfoData pi = new PhoneInfoData();
            pi.phonePrefix = "888";
            pi.phoneNumber = "5551212";

            return pi;
        }

        public static CreditCardInfoData CreateVisaInfo()
        {
            return CreateCreditCardInfo(CardTypeEnum.Visa);
        }

        public static CreditCardInfoData CreateCreditCardInfo(CardTypeEnum ccType)
        {
            CreditCardInfoData cci = new CreditCardInfoData();
            cci.cardType = (byte) ccType;
            cci.accountHolderName = "Joe Blow";
            switch (ccType)
            {
            case CardTypeEnum.Visa:
                cci.accountNumber = CCNumber.GetCCNumberVISA();
                break;
            case CardTypeEnum.MasterCard:
                cci.accountNumber = CCNumber.GetCCNumberMC();
                break;
            case CardTypeEnum.AmEx:
                cci.accountNumber = CCNumber.GetCCNumberAMEX();
                break;
            case CardTypeEnum.Discover:
                cci.accountNumber = CCNumber.GetCCNumberDiscover();
                break;
            case CardTypeEnum.JCB:
                cci.accountNumber = CCNumber.GetCCNumberJCB();
                break;
            case CardTypeEnum.Diners:
                cci.accountNumber = CCNumber.GetCCNumberDiners();
                break;
            case CardTypeEnum.KLCC:
                cci.accountNumber = CCNumber.GetCCNumber();
                break;
            }
            cci.expirationDate = new DateTime(DateTime.UtcNow.Year + 3, 1, 1);

            return cci;
        }

        public static DirectDebitInfoData CreateDirectDebitInfo()
        {
            DirectDebitRandomizer ddr = new DirectDebitRandomizer("DE");
            ddr.Randomize();

            DirectDebitInfoData ddi = new DirectDebitInfoData();
            ddi.accountHolderName = "Joe Blow";
            ddi.accountNumber = ddr.AccountNumber;
            ddi.branchCode = ddr.BranchCode;
            return ddi;
        }

        public static string GetRandomGamertag()
        {
            string name = "";

            for (;;)
            {
                string[] names = null;
                GamertagSuggestionParameters parameters = new GamertagSuggestionParameters(null, 1, 103);
                GamertagSuggestions gamerTagSuggestions = GamertagSuggestionsFactory.GetGamerTagSuggestions(GamertagSuggestionType.NounAdjectiveSuggestion);

                gamerTagSuggestions.GetNameSuggestions(parameters, out names);

                name = names[0];
                int padLength = (int)XOn.XONLINE_NAME_MAX_SIZE - name.Length;

                if ( padLength > 0 )
                {
                    Random r = new Random();
                    string pad = r.Next().ToString().Substring(1, padLength);
                    name += pad;
                }

                if ( NameUtil.VetName(name) )
                {
                    break;
                }
            }

            return name;
        }

        public static ulong CreateOfflineXuid()
        {
            RandomNumberGenerator rng = RandomNumberGenerator.Create();
            byte[] xuidBytes = new byte[8];
            rng.GetBytes(xuidBytes);
            return BitConverter.ToUInt64(xuidBytes, 0);
        }

        /// <summary>
        /// *** FOR INTERNAL MICROSOFT TEST ONLY ***
        /// This file will generate and validate credit card numbers based on the checksum.
        /// The credit card numbers created by this class are for internal test only. They
        /// will pass the checksum requirement but they are NOT real credit cards and they
        /// are useless in production or outside of Microsoft.
        /// NEVER attempt to use these cards in production or outside of Microsoft. You will
        /// not be able to purchase anything and you will be committing FRAUD.
        /// Immediately upon completion of testing, you must discard the credit card number.
        ///
        /// Vendors under NDA can also use these cards for test purposes only. This generator
        /// should not used outside of the MS network.
        /// </summary>

        public class CCNumber
        {
            public enum CreditCardType {unknown, VISA, VISA13, MasterCard, AMEX, Discover, JCB, Diners}


            public static string GetCCNumber()          {return GetCCNumber(CreditCardType.unknown);}
            public static string GetCCNumberVISA()      {return GetCCNumber(CreditCardType.VISA);}
            public static string GetCCNumberVISA13()    {return GetCCNumber(CreditCardType.VISA13);}
            public static string GetCCNumberMC()        {return GetCCNumber(CreditCardType.MasterCard);}
            public static string GetCCNumberAMEX()      {return GetCCNumber(CreditCardType.AMEX);}
            public static string GetCCNumberDiscover()  {return GetCCNumber(CreditCardType.Discover);}
            public static string GetCCNumberJCB()       {return GetCCNumber(CreditCardType.JCB);}
            public static string GetCCNumberDiners()    {return GetCCNumber(CreditCardType.Diners);}

            private static string GetCCNumber(CreditCardType aCreditCardType)
            {
                string creditCardNumber = null;
                string creditCardPrefix = null;
                int    creditCardLength = 0;
                bool   randomNumberFlag = true;
                int    temp             = 0;
                int    sum              = 0;
                Random randomNumber     = null;

                // need to sleep for 10 milliseconds in case the function gets called back to back
                Thread.Sleep(10);
                randomNumber = new Random((int) DateTime.Now.Ticks);

                // Generate prefix depending on the type of card
                switch(aCreditCardType)
                {
                case CreditCardType.VISA:
                    creditCardPrefix = "4";
                    creditCardLength = 16;
                    break;
                case CreditCardType.VISA13:
                    creditCardPrefix = "4";
                    creditCardLength = 13;
                    break;
                case CreditCardType.MasterCard:
                    randomNumberFlag = true;
                    temp = 0;

                    while (randomNumberFlag)
                    {
                        // Need a number from 1 to 5.
                        // In order to get a 5, need to ask for a 6 and then test.
                        temp = randomNumber.Next(1,6);
                        if (temp < 5)
                            randomNumberFlag = false;
                    }

                    creditCardPrefix = "5" + temp.ToString();
                    creditCardLength = 16;
                    break;
                case CreditCardType.AMEX:
                    randomNumberFlag = true;
                    temp = 0;

                    while (randomNumberFlag)
                    {
                        // Need either a 4 or a 7.
                        // In order to get a 7, need to ask for an 8 and then test.
                        temp = randomNumber.Next(4,8);
                        if ((temp == 4) || (temp == 7))
                            randomNumberFlag = false;
                    }

                    creditCardPrefix = "3" + temp.ToString();
                    creditCardLength = 15;
                    break;
                case CreditCardType.Discover:
                    creditCardPrefix = "6011";
                    creditCardLength = 16;
                    break;
                case CreditCardType.JCB:
                    creditCardPrefix = "354";
                    creditCardLength = 16;
                    break;
                case CreditCardType.Diners:
                    randomNumberFlag = true;
                    temp = 0;

                    while (randomNumberFlag)
                    {
                        // Need a number from 0 to 8 but not 7.
                        // In order to get a 8, need to ask for a 9 and then test.
                        temp = randomNumber.Next(0,9);
                        if ((temp < 9) && (temp != 7))
                            randomNumberFlag = false;
                    }

                    if (temp < 6)
                        creditCardPrefix = "30" + temp.ToString();
                    else
                        creditCardPrefix = "3" + temp.ToString();
                    creditCardLength = 14;
                    break;
                default:    // build a number that will pass the checksum but fail the prefix check
                    creditCardPrefix = "0";
                    creditCardLength = 16;
                    break;
                }

                creditCardNumber = creditCardPrefix;

                // Generate the remaining credit card numbers less the checksum number
                for (int i = 0; i < (creditCardLength - creditCardPrefix.Length - 1); i++)
                {
                    temp = randomNumber.Next(0,10);
                    if (temp > 9)
                        i--;
                    else
                        creditCardNumber += temp.ToString();
                }

                // Generate the checksum digit based on LUHN mod10
                sum  = 0;
                temp = 0;
                for (int i = (creditCardNumber.Length - 1); i >= 0; i--)
                {
                    temp = ((Convert.ToInt32(creditCardNumber[i]) - '0') * 2);
                    if (temp < 10)
                        sum += temp;
                    else
                        sum += ((temp / 10) + (temp % 10));

                    if (i - 1 >= 0)
                    {
                        i--;
                        sum += (Convert.ToInt32(creditCardNumber[i]) - '0');
                    }
                }

                if (sum % 10 == 0)
                    temp = 0;
                else
                    temp = (10 - (sum % 10));

                creditCardNumber += temp.ToString();

                return creditCardNumber;
            }

            public static CreditCardType ValidateCCNumber(string creditCardNumber)
            {
                CreditCardType result = CreditCardType.unknown;

                // Determine typr of card: VISA, MasterCard, AMEX, Discover
                // Test prefix and number of digits
                if (creditCardNumber.StartsWith("4") &&
                    (creditCardNumber.Length == 13 || creditCardNumber.Length == 16))
                {
                    result = CreditCardType.VISA;
                }
                else if ((creditCardNumber.StartsWith("51") || creditCardNumber.StartsWith("52") ||
                          creditCardNumber.StartsWith("53") || creditCardNumber.StartsWith("54") || creditCardNumber.StartsWith("55")) &&
                         creditCardNumber.Length == 16)
                {
                    result = CreditCardType.MasterCard;
                }
                else if ((creditCardNumber.StartsWith("34") || creditCardNumber.StartsWith("37")) &&
                         creditCardNumber.Length == 15)
                {
                    result = CreditCardType.AMEX;
                }
                else if (creditCardNumber.StartsWith("6011") &&
                         creditCardNumber.Length == 16)
                {
                    result = CreditCardType.Discover;
                }
                else if ((creditCardNumber.StartsWith("3") && creditCardNumber.Length == 16) ||
                         (creditCardNumber.StartsWith("1800") || creditCardNumber.StartsWith("2131") && creditCardNumber.Length == 15))
                {
                    result = CreditCardType.JCB;
                }
                else if ((creditCardNumber.StartsWith("300") || creditCardNumber.StartsWith("301") || creditCardNumber.StartsWith("302") ||
                          creditCardNumber.StartsWith("303") || creditCardNumber.StartsWith("304") || creditCardNumber.StartsWith("305") ||
                          creditCardNumber.StartsWith("36") || creditCardNumber.StartsWith("38")) &&
                         creditCardNumber.Length == 14)
                {
                    result = CreditCardType.Diners;
                }
                else
                    result = CreditCardType.unknown;

                // Apply the LUHN mod10 check to determine if the credit card is valid
                if (result != CreditCardType.unknown)
                {
                    int sum = 0;
                    int temp = 0;
                    for (int i = (creditCardNumber.Length - 1); i >= 0; i--)
                    {
                        sum += (Convert.ToInt32(creditCardNumber[i]) - 48);

                        if (i - 1 >= 0)
                        {
                            i--;
                            temp = ((Convert.ToInt32(creditCardNumber[i]) - 48) * 2);
                            if (temp < 10)
                                sum += temp;
                            else
                                sum += ((temp / 10) + (temp % 10));
                        }
                    }

                    // Determine if credit card number is valid
                    if (sum % 10 != 0)
                        result = CreditCardType.unknown;
                }

                return result;
            }
        }
    }
}
