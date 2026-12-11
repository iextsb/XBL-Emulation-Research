using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.utilities;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Billing;
using ServerTestFramework.Database;
using xonline.common.service;
using xonline.common.protocol;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XeUser
    {
        public XRLXeCreateLiveAccount m_request;
        public XRLXeCreateLiveAccountResponse m_response;

        private bool m_createPassport = false;
        private byte[] m_passportUserSessionToken;
        private byte[] m_passportOwnerSessionToken;
        private byte m_countryId;
        private byte m_paymentInstrumentType = 0;
        private ulong m_userPuid = 0;


        public string PassportPassword = "";
        public ulong PassportPuid = 0;
        public string FirstName = "";
        public string LastName = "";
        public bool GenerateGamertag = false;
        public string Gamertag = "";
        public string PassportMemberName = "";
        public ulong OfferId = 0;
        public string BillingToken = "";
        public DateTime BirthDate;
        public string Email;
        public ushort LanguageId;
        public int ParentalControlGroup = 0;
        public byte MsftOptIn;
        public byte PartnerOptIn;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public CreditCardInfoData CreditCardInfo;
        public DirectDebitInfoData DirectDebitInfo;
        public XRLXeCreateLiveAccountExtra CreateLiveAccountExtra = null;
        public XRLXeCreateLiveAccountEntryPoint CreateLiveAccountEntryPoint = null;


        public enum Language : ushort
        {
            en = 1,     //ENGLISH
            ja = 2,     //JAPANESE
            de = 3,     //GERMAN
            fr = 4,     //FRENCH
            es = 5,     //SPANISH
            it = 6,     //ITALIAN
            ko = 7,     //KOREAN
            zh = 8,     //TCHINESE (zh-CHT)
            pt = 9,     //PORTUGUESE
            szh = 10,   //SCHINESE (zh-CHS)
            pl = 11,    //POLISH
            ru = 12,    //RUSSIAN
            da = 13,    //DANISH
            fi = 14,    //FINNISH
            nb = 15,    //NORWEGIAN (Bokmål)
            nl = 16,    //DUTCH
            sv = 17,    //SWEDISH
            cs = 18,    //CZECH
            el = 19,    //GREEK
            hu = 20     //HUNGARIAN
        }

        public enum Country : byte
        {
            AE = 1,   // United Arab Emirates
            AT = 5,   // Austria
            AU = 6,   // Australia
            BE = 8,   // Belgium
            BR = 13,  // Brazil
            CA = 16,  // Canada
            CH = 18,  // Switzerland
            CL = 19,  // Chile
            CN = 20,  // China
            CO = 21,  // Colombia
            CZ = 23,  // Czech Republic
            DE = 24,  // Germany
            DK = 25,  // Denmark
            ES = 31,  // Spain
            FI = 32,  // Finland
            FR = 34,  // France
            GB = 35,  // Great Britain
            GR = 37,  // Greece
            HK = 39,  // Hong Kong
            HU = 42,  // Hungary
            IE = 44,  // Ireland
            IN = 46,  // India
            IT = 50,  // Italy
            JP = 53,  // Japan
            KR = 56,  // Korea
            NL = 74,  // Netherlands
            MX = 71,  // Mexico
            NO = 75,  // Norway
            NZ = 76,  // new zealand
            PL = 82,  // Poland
            PT = 84,  // Portugal
            RU = 88,  // Russia
            SE = 90,  // Sweden
            SG = 91,  // Singapore
            TW = 101, // Taiwan
            US = 103, // United States
            ZA = 109, // South Africa
        };

        public static implicit operator XeUser(LightWgtXeUser temp)
        {
            //if pass in a null value, then return a null value;
            if (temp == null)
            {
                return null;
            }

            //if temp doesn't contain request and response info, that means temp is empty, then return null;
            if (!temp.outputDict.ContainsKey(XeUserParam.response))
            {
                return null;
            }
            CreateUserAndBillableAccountRequest req = ((XRLCreateUserAndBillableAccount)temp.outputDict[XeUserParam.response]).Request;
            CreateUserAndBillableAccountResponse resp = ((XRLCreateUserAndBillableAccount)temp.outputDict[XeUserParam.response]).Response;

            XeUser user1 = new XeUser();

            FieldAccessor.CopyFieldValueFromDiffObject(user1, "m_passportUserSessionToken", req, "signedUserPassportPuid");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "m_passportOwnerSessionToken", req, "signedOwnerPassportPuid");

            FieldAccessor.CopyFieldValueFromDiffObject(user1, "m_countryId", req, "countryId");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "m_userPuid", resp, "userPuid");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "Gamertag", req, "gamertag");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "BirthDate", req, "birthdate");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "Email", req, "email");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "LanguageId", req, "languageId");
            FieldAccessor.SetProperty(user1, "MsftOptIn",
                                        Convert.ToByte(FieldAccessor.GetProperty(req, "msftOptIn")));
            FieldAccessor.SetProperty(user1, "PartnerOptIn",
                                        Convert.ToByte(FieldAccessor.GetProperty(req, "partnerOptIn")));
            if (temp.outputDict.ContainsKey(XeUserParam.passportPassword))
            {
                FieldAccessor.SetProperty(user1, "PassportPassword", (string)(temp.outputDict[XeUserParam.passportPassword]));
            }
            if (temp.outputDict.ContainsKey(XeUserParam.passportMemberName))
            {
                FieldAccessor.SetProperty(user1, "PassportMemberName", (string)(temp.outputDict[XeUserParam.passportMemberName]));
            }
            if (temp.outputDict.ContainsKey(XeUserParam.addressInfo))
            {
                FieldAccessor.SetProperty(user1, "AddressInfo", (AddressInfoData)(temp.outputDict[XeUserParam.addressInfo]));
            }
            if (temp.outputDict.ContainsKey(XeUserParam.phoneInfo))
            {
                FieldAccessor.SetProperty(user1, "PhoneInfo", (PhoneInfoData)(temp.outputDict[XeUserParam.phoneInfo]));
            }

            return user1;
        }

        public static implicit operator XeUser(XeLiveAccountUser temp)
        {
            //if pass in a null value, then return a null value;
            if (temp == null)
            {
                return null;
            }

            //if temp doesn't contain request and response info, that means temp is empty, then return null;
            if (!temp.outputDict.ContainsKey(XeUserParam.request) ||
                !temp.outputDict.ContainsKey(XeUserParam.response))
            {
                return null;
            }
            XRLXeCreateLiveAccount req = (XRLXeCreateLiveAccount)temp.outputDict[XeUserParam.request];
            XRLXeCreateLiveAccountResponse resp = (XRLXeCreateLiveAccountResponse)temp.outputDict[XeUserParam.response];

            XeUser user1 = new XeUser();

            FieldAccessor.CopyFieldValueFromDiffObject(user1, "m_passportUserSessionToken", req, "SignedUserPassportPuid");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "m_passportOwnerSessionToken", req, "SignedOwnerPassportPuid");

            FieldAccessor.CopyFieldValueFromDiffObject(user1, "m_countryId", req, "CountryId");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "m_userPuid", resp, "UserPuid");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "Gamertag", req, "Gamertag");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "BirthDate", req, "Birthdate");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "Email", req, "Email");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "LanguageId", req, "LanguageId");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "MsftOptIn", req, "MsftOptIn");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "PartnerOptIn", req, "PartnerOptIn");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "AddressInfo", req, "AddressInfo");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "PhoneInfo", req, "PhoneInfo");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "CreditCardInfo", req, "CreditCardInfo");
            FieldAccessor.CopyFieldValueFromDiffObject(user1, "DirectDebitInfo", req, "DirectDebitInfo");

            return user1;
        }

        public byte[] PassportSessionToken
        {
            get { return m_passportUserSessionToken; }
            set { m_passportUserSessionToken = value; }
        }
        public byte[] PassportOwnerSessionToken
        {
            get { return m_passportOwnerSessionToken; }
            set { m_passportOwnerSessionToken = value; }
        }
        public ulong PassportUserPuid
        {
            get { return PassportUtilities.GetPuidFromSessionToken(this.m_passportUserSessionToken); }
            set { this.m_passportUserSessionToken = PassportUtilities.GenerateSessionToken(value, xrl.Slot.Key); }
        }
        public ulong PassportOwnerPuid
        {
            get { return PassportUtilities.GetPuidFromSessionToken(this.m_passportOwnerSessionToken); }
            set { this.m_passportOwnerSessionToken = PassportUtilities.GenerateSessionToken(value, xrl.Slot.Key); }
        }
        public PaymentInstrumentInfoEx.PaymentInstrumentTypeEnum PaymentInstrumentType
        {
            get { return (PaymentInstrumentInfoEx.PaymentInstrumentTypeEnum)m_paymentInstrumentType; }
            set { m_paymentInstrumentType = (byte)value; }
        }
        public ulong MachinePuid
        {
            get { return m_request.MachinePuid; }
            set { m_request.MachinePuid = value; }
        }
        public byte CountryId
        {
            get { return m_countryId; }
            set { m_countryId = value; }
        }
        public int Age
        {
            get
            {
                DateTime now = DateTime.UtcNow;
                int age = now.Year - BirthDate.Year;

                if ((BirthDate.Month > now.Month) ||
                    (BirthDate.Month == now.Month) &&
                    (BirthDate.Day > now.Day))
                {
                    age--;
                }

                return age;
            }
        }
        public bool IsSilverTier
        {
            get
            {
                return (OfferId == Offers.GetBaseOfferId(Offers.BaseOffers.SilverFreeTrial));
            }
        }
        public uint XErr
        {
            get { return m_request.XErr; }
        }
        protected void SetAddress(Country countryCode)
        {
            AddressInfo = new AddressInfoData();
            AddressInfo.SetDefaultAddress(countryCode);
            m_countryId = (byte)countryCode;
        }


        public XeUser()
        {
            InitValues(false, true, "", Country.US);
        }

        public XeUser(bool createPassport)
        {
            InitValues(createPassport, true, "", Country.US);
        }

        public XeUser(bool createPassport, ulong machinePuid)
        {
            InitValues(createPassport, true, "", Country.US);
            m_request.MachinePuid = machinePuid;
        }

        public XeUser(bool createPassport, Country countryId)
        {
            InitValues(createPassport, true, "", countryId);
        }

        public XeUser(bool createPassport, string gamerTag)
        {
            InitValues(createPassport, false, gamerTag, Country.US);
        }

        public XeUser(bool createPassport, string gamerTag, Country countryId)
        {
            InitValues(createPassport, false, gamerTag, countryId);
        }

        public ulong Create()
        {
            SetDefaults();

            int retryCount = 0;
            do
            {
                bool succeeded = false;

                try
                {
                    succeeded = m_request.Execute(out m_response);
                }
                catch (System.Net.Sockets.SocketException e)
                {
                    Global.RO.Warn("XRL execution has SocketException");
                    Global.RO.Warn("Error code 0X{0:X}", e.ErrorCode);
                    Global.RO.Warn("SocketError {0}", e.SocketErrorCode.ToString("F"));
                    Global.RO.Warn("Error message {0}", e.Message);
                    m_userPuid = 0;
                    continue;
                }

                if (succeeded)
                {
                    m_userPuid = m_response.UserPuid;
                    break;
                }
                else
                {
                    m_userPuid = 0;
                    if ((m_request.XErr != HResult.XONLINE_E_ACCOUNTS_NAME_TAKEN) || (!this.GenerateGamertag))
                    {
                        // Can't fix this error
                        break;
                    }
                    else
                    {
                        Global.RO.Info("XeUser.Create() got XONLINE_E_ACCOUNTS_NAME_TAKEN. Retrying...");

                        // Generate a new gamertag and rety create
                        m_request.Gamertag = this.Gamertag = GenerateTheGamerTag();

                        UpdateUserSessionToken();
                        m_request.SignedUserPassportPuid = m_passportUserSessionToken;
                        m_request.SignedOwnerPassportPuid = m_passportOwnerSessionToken;
                    }
                }
            } while (retryCount++ < 3); // Loop while NAME_TAKEN error is returned

            // grab the fake passport info if we didn't create a passport account
            if (!m_createPassport)
            {
                m_passportUserSessionToken = m_request.SignedUserPassportPuid;
                m_passportOwnerSessionToken = m_request.SignedOwnerPassportPuid;
            }

            ShowServerID(m_userPuid);

            return m_userPuid;
        }

        public ulong CreateMinor(byte[] newParentSessionToken, byte parentCountryID, bool restricted)
        {
            int age;
            
            if(restricted)
            {
                age = CountryDictionary.MinAge(parentCountryID).User - 1;
            }
            else
            {
                age = CountryDictionary.MinAge(parentCountryID).Billing - 1;
            }
            BirthDate = DateTime.UtcNow.AddYears(-age);

            return CreateMinor(newParentSessionToken, parentCountryID, restricted, BirthDate);
        }

        public ulong CreateMinor(byte[] newParentSessionToken, byte parentCountryID, bool restricted, DateTime birthDate)
        {
            SetDefaults();
            SetMinorDefaults(newParentSessionToken, parentCountryID, restricted, birthDate);

            int retryCount = 0;
            do
            {
                bool succeeded = false;

                try
                {
                    succeeded = m_request.Execute(out m_response);
                }
                catch (System.Net.Sockets.SocketException e)
                {
                    Global.RO.Warn("XRL execution has SocketException");
                    Global.RO.Warn("Error code 0X{0:X}", e.ErrorCode);
                    Global.RO.Warn("SocketError {0}", e.SocketErrorCode.ToString("F"));
                    Global.RO.Warn("Error message {0}", e.Message);
                    m_userPuid = 0;
                    continue;
                }
                if (succeeded)
                {
                    m_userPuid = m_response.UserPuid;
                    break;
                }
                else
                {
                    m_userPuid = 0;
                    if ((m_request.XErr != HResult.XONLINE_E_ACCOUNTS_NAME_TAKEN) || (!this.GenerateGamertag))
                    {
                        // Can't fix this error
                        break;
                    }
                    else
                    {
                        Global.RO.Info("XeUser.Create() got XONLINE_E_ACCOUNTS_NAME_TAKEN. Retrying...");

                        // Generate a new gamertag and rety create
                        m_request.Gamertag = this.Gamertag = GenerateTheGamerTag();
                    }
                }
            } while (retryCount++ < 3); // Loop while NAME_TAKEN error is returned

            // grab the fake passport info if we didn't create a passport account
            if (!m_createPassport)
            {
                // Owner puid and session token are set in SetMinorDefaults()
                m_passportUserSessionToken = m_request.SignedUserPassportPuid;
            }

            if (m_userPuid != 0)
                Global.RO.Info("Minor user 0x{0:x} created on partition {1}", m_userPuid, UodbWS.WhatServerIsTheUserOn(m_userPuid));

            return m_userPuid;
        }

        public ulong CreateMinor(XeUser parentUser, bool restricted)
        {
            int age;
            
            if(restricted)
            {
                age = CountryDictionary.MinAge(parentUser.CountryId).User - 1;
            }
            else
            {
                age = CountryDictionary.MinAge(parentUser.CountryId).Billing - 1;
            }
            BirthDate = DateTime.UtcNow.AddYears(-age);

            return CreateMinor(parentUser,  restricted, BirthDate);
        }

        public ulong CreateMinor(XeUser parentUser, bool restricted, DateTime birthDate)
        {
            SetDefaults();
            SetMinorDefaults(parentUser, restricted, birthDate);

            int retryCount = 0;
            do
            {
                bool succeeded = false;

                try
                {
                    succeeded = m_request.Execute(out m_response);
                }
                catch (System.Net.Sockets.SocketException e)
                {
                    Global.RO.Warn("XRL execution has SocketException");
                    Global.RO.Warn("Error code 0X{0:X}", e.ErrorCode);
                    Global.RO.Warn("SocketError {0}", e.SocketErrorCode.ToString("F"));
                    Global.RO.Warn("Error message {0}", e.Message);
                    m_userPuid = 0;
                    continue;
                }

                if (succeeded)
                {
                    m_userPuid = m_response.UserPuid;
                    break;
                }
                else
                {
                    m_userPuid = 0;
                    if ((m_request.XErr != HResult.XONLINE_E_ACCOUNTS_NAME_TAKEN) || (!this.GenerateGamertag))
                    {
                        // Can't fix this error
                        break;
                    }
                    else
                    {
                        Global.RO.Info("XeUser.Create() got XONLINE_E_ACCOUNTS_NAME_TAKEN. Retrying...");

                        // Generate a new gamertag and rety create
                        m_request.Gamertag = this.Gamertag = GenerateTheGamerTag();
                    }
                }
            } while (retryCount++ < 3); // Loop while NAME_TAKEN error is returned

            // grab the fake passport info if we didn't create a passport account
            if (!m_createPassport)
            {
                // Owner puid and session token are set in SetMinorDefaults()
                m_passportUserSessionToken = m_request.SignedUserPassportPuid;
            }

            if (m_userPuid != 0)
                Global.RO.Info("Minor user 0x{0:x} created on partition {1}", m_userPuid, UodbWS.WhatServerIsTheUserOn(m_userPuid));

            return m_userPuid;
        }

        public void CreateLightWeightUserWithOutAdress(Country countryId)
        {
            InitLightWeightValues(true, countryId, false, true);
            Create();
        }

        public void CreateLightWeightUserWithOutPersonalInfo(Country countryId)
        {
            InitLightWeightValues(true, countryId, false, false);
            Create();
        }

        public void InitLightWeightValues(bool createPassport, Country countryId, bool createAddress, bool createPersonalInfo)
        {
            m_request = new XRLXeCreateLiveAccount();
            m_response = new XRLXeCreateLiveAccountResponse();

            if (createPersonalInfo)
            {
                FirstName = "John";
                LastName = "Smith";
                PhoneInfo = new PhoneInfoData();
                GeneratePhoneInfo(countryId, out PhoneInfo);
            }
            else
            {
                FirstName = "";
                LastName = "";

                PhoneInfoData phoneInfo = new PhoneInfoData();
                phoneInfo.PhonePrefix = "";
                phoneInfo.PhoneNumber = "";

                this.PhoneInfo = phoneInfo;
            }
            this.GenerateGamertag = true;
            this.Gamertag = GenerateTheGamerTag();
            PassportMemberName = "";
            OfferId = Offers.GetBaseOfferId(Offers.BaseOffers.SilverFreeTrial);
            BillingToken = "";
            BirthDate = DateTime.UtcNow.AddYears(-30);
            Email = "johnsmith" + Global.PassportMemberDomain;
            LanguageId = CountryLanguage.GetFirstLanguageFromCountry((byte)countryId);
            m_countryId = (byte)countryId;
            if (createAddress)
            {
                SetAddress(countryId);
            }
            else
            {
                AddressInfoData addressInfo = new AddressInfoData();
                addressInfo.Street1 = "";
                addressInfo.Street2 = "";
                addressInfo.City = "";
                addressInfo.PostalCode = "";
                addressInfo.State = "";
                this.AddressInfo = addressInfo;
            }
            ParentalControlGroup = 0;
            MsftOptIn = 0;
            PartnerOptIn = 0;

            m_paymentInstrumentType = 0;
            CreditCardInfo = new CreditCardInfoData();
            DirectDebitInfo = new DirectDebitInfoData();
            m_createPassport = createPassport;
            //m_request.MachinePuid = 0xfa00000012341234;  // random value
            m_request.MachinePuid = MachineEditor.CreateNew().Id;
            //m_request.TitleId = 0xFFFE07D1; // xenon dash title id
            m_request.TitleId = 0xFFFE07DE; // signup app title id
        }

        public bool CreateAsGold
        {
            set
            {
                if (value)
                {
                    // By default, use the gold pre-paid one year offer for a gold subscription
                    this.CreateOffer = Offers.BaseOffers.GoldPP1Year;
                }
                else
                {
                    // And for non-gold accounts, we just use the free silver offer
                    this.CreateOffer = Offers.BaseOffers.SilverFreeTrial;
                }
            }
        }

        public Offers.BaseOffers CreateOffer
        {
            set
            {
                this.OfferId = Offers.GetBaseOfferId(value);
                try
                {
                    this.BillingToken = Offers.GetBaseOfferPrepaidVoucherCode(value);
                }
                catch (Exception)
                {
                    // We we're unable to get a voucher code for the given offer, so we'll assume it doesn't have one
                    this.BillingToken = "";
                }
            }
        }

        public void SetDefaults()
        {
            if (m_createPassport)
                UpdateUserSessionToken();
            PopulateXRLRequestValue(m_request);
        }

        //To purchas with token, lightweight user needs to have account info
        private bool SetAccountInfoRequestExecution()
        {
            XRLXeSetAccountInfo request = new XRLXeSetAccountInfo();
            request.UserPuid = m_userPuid;
            request.FirstName = FirstName;
            request.LastName = LastName;
            request.Birthdate = BirthDate;
            request.Email = Email;
            request.AddressInfo = AddressInfo;
            request.PhoneInfo = PhoneInfo;
            request.LanguageId = LanguageId;
            request.MsftOptIn = MsftOptIn;
            request.PartnerOptIn = PartnerOptIn;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XeSetAccountInfo failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XeSetAccountInfo returned XErr=0x{0:x}", request.XErr));

            return true;
        }

        public ulong CreateUserAndBillableAccountRequestExecution()
        {
            XRLCreateUserAndBillableAccount xrl = new XRLCreateUserAndBillableAccount();
            xrl.Request.machinePuid = MachineEditor.CreateNew().Id;
            xrl.Request.gamertag = this.Gamertag;
            xrl.Request.signedUserPassportPuid = m_passportUserSessionToken;
            xrl.Request.signedOwnerPassportPuid = m_passportOwnerSessionToken;
            xrl.Request.birthdate = BirthDate;
            xrl.Request.email = Email;
            xrl.Request.languageId = LanguageId;
            xrl.Request.countryId = CountryId;
            xrl.Request.msftOptIn = Convert.ToBoolean(MsftOptIn);
            xrl.Request.partnerOptIn = Convert.ToBoolean(PartnerOptIn);
            xrl.Request.isFreeGamertagChangeEligible = false;
            xrl.Request.offlineXuid = 0;

            int retryCount = 0;
            int maxRetries = 5;

            while (retryCount++ < maxRetries)
            {
                Global.RO.Debug("Request: gamertag=" + xrl.Request.gamertag);

                if (!xrl.Execute())
                {
                    // Execution did not succeed;
                    if (xrl.XErr != HResult.XONLINE_E_ACCOUNTS_NAME_TAKEN && xrl.XErr != HResult.XONLINE_E_ACCOUNTS_FORBIDDEN_GAMERTAG)
                        throw new Exception("XRLCreateUserAndBillableAccount failed with gamertag: " + this.Gamertag + " --- " + xrl.ErrorStatusMessage);
                    else
                    {
                        Global.RO.Info("XeUser.CreateUserAndBillableAccount() got XONLINE_E_ACCOUNTS_NAME_TAKEN or XONLINE_E_ACCOUNTS_FORBIDDEN_GAMERTAG. Retrying...");

                        // Generate a new gamertag and rety create
                        xrl.Request.gamertag = this.Gamertag = GenerateTheGamerTag();
                        if (m_createPassport)
                        {
                            UacsCommon.PassportUser passportUser = (new UacsCommon()).CreatePassportUser(this.CountryId);
                            this.PassportMemberName = passportUser.MemberName;
                            this.PassportPassword = passportUser.Password;

                            //If this is an independent user (non-minor user), we also need to update signedOwnerPassportPuid;
                            //If not, no need to update owner's PassportPuid;
                            if (xrl.Request.signedOwnerPassportPuid == xrl.Request.signedUserPassportPuid)
                                xrl.Request.signedOwnerPassportPuid = m_passportOwnerSessionToken = passportUser.SessionToken;
                            xrl.Request.signedUserPassportPuid = m_passportUserSessionToken = passportUser.SessionToken;
                        }
                    }
                }
                else
                    break;
            }

            if (retryCount >= maxRetries)
                throw new Exception(String.Format("XeUser.CreateUserAndBillableAccount(): unable to create user after {0} tries ...", maxRetries));

            // Execution succeeds;
            Global.RO.Debug("Response userPuid: " + xrl.Response.userPuid.ToString());

            m_userPuid = xrl.Response.userPuid;
            ShowServerID(m_userPuid);

            return xrl.Response.userPuid;
        }

        public ulong CreateUserAndBillableAccount()
        {
            if (m_createPassport)
                UpdateUserSessionToken();
            CreateUserAndBillableAccountRequestExecution();
            SetAccountInfoRequestExecution();
            return m_userPuid;
        }

        public ulong CreateMinorUserAndBillableAccount(XeUser parentUser, bool restricted)
        {
            if (m_createPassport)
                UpdateUserSessionToken();

            int age;
            
            if(restricted)
            {
                age = CountryDictionary.MinAge(parentUser.CountryId).User - 1;
            }
            else
            {
                age = CountryDictionary.MinAge(parentUser.CountryId).Billing - 1;
            }
            BirthDate = DateTime.UtcNow.AddYears(-age);
           
            SetNeededValuesForMinorUser(parentUser.PassportSessionToken, parentUser.CountryId, restricted, BirthDate);
            CreateUserAndBillableAccountRequestExecution();
            SetAccountInfoRequestExecution();
            return m_userPuid;
        }

        public string GetDumpString()
        {
            return m_request.GetDumpString();
        }

        public XRLXeCreateLiveAccount xrl
        {
            get { return m_request; }
            set { m_request = value; }
        }

        public ulong UserPuid
        {
            get { return m_userPuid; }
            set { m_userPuid = value; }
        }

        /// <summary>
        /// Facilitate the easy addition of a visa card to the user's account.
        /// </summary>
        /// <returns>Returns the PaymentInstrumentId returned from SCG</returns>
        public string AddPaymentInstrumentVisa()
        {
            XRLXeAddPaymentInstrument request;
            return AddPaymentInstrumentVisa(out request);
        }

        /// <summary>
        /// Facilitate the easy addition of a visa card to the user's account.
        /// </summary>
        /// <param name="request">Returns the request object in case the user needs the cc number/details</param>
        /// <returns>Returns the PaymentInstrumentId returned from SCG</returns>
        public string AddPaymentInstrumentVisa(out XRLXeAddPaymentInstrument request)
        {
            request = new XRLXeAddPaymentInstrument();
            XRLXeAddPaymentInstrumentResponse response;
            ExecuteAddPaymentInstrumentRequest(request, out response);
            return response.PaymentInstrumentId;
        }

        public string AddPaymentInstrumentVisa(out XRLXeAddPaymentInstrument request, out XRLXeAddPaymentInstrumentResponse response)
        {
            request = new XRLXeAddPaymentInstrument();
            ExecuteAddPaymentInstrumentRequest(request, out response);
            return response.PaymentInstrumentId;
        }

        /// <summary>
        /// Facilitate the easy addition of a visa card with a specific credit card number to this
        /// user's account.  This allows the return of certain AVS codes returned by a bank emulator on
        /// the SCG side.
        /// </summary>
        /// <param name="request">Returns the request object in case the user needs the cc number/details</param>
        /// <returns>Returns the PaymentInstrumentId returned from SCG</returns>
        public string AddPaymentInstrumentVisa(string creditCardNumber)
        {
            XRLXeAddPaymentInstrument request = new XRLXeAddPaymentInstrument();
            XRLXeAddPaymentInstrumentResponse response;
            request.CreditCardInfo.AccountNumber = creditCardNumber;

            ExecuteAddPaymentInstrumentRequest(request, out response);
            return response.PaymentInstrumentId;
        }

        /// <summary>
        /// Facilitate the easy addition of a direct debit payment instrument to the user's account.
        /// </summary>
        /// <returns>Returns the PaymentInstrumentId returned from SCG</returns>
        public string AddPaymentInstrumentDirectDebit()
        {
            string countryCode = "";
            switch ((Country)this.CountryId)
            {
                case Country.DE:
                    countryCode = "DE";
                    break;
                case Country.GB:
                    countryCode = "UK";
                    break;
                default:
                    throw new UnexpectedTestResultException("This user is not in a supported direct debit country.");
            }


            XRLXeAddPaymentInstrument request = new XRLXeAddPaymentInstrument();
            XRLXeAddPaymentInstrumentResponse response = new XRLXeAddPaymentInstrumentResponse();

            request.UserPuid = this.UserPuid;
            request.PaymentInstrumentType = (byte)XRLXeAddPaymentInstrument.PaymentInstrumentTypeEnum.DirectDebit;
            request.DirectDebitInfo.AccountHolderName = this.FirstName + " " + this.LastName;


            DirectDebitRandomizer dd = new DirectDebitRandomizer(countryCode);
            dd.Randomize();
            request.DirectDebitInfo.AccountNumber = dd.AccountNumber;
            request.DirectDebitInfo.BankCode = dd.BankCode;
            request.DirectDebitInfo.BranchCode = dd.BranchCode;
            request.DirectDebitInfo.CheckDigits = dd.CheckDigits;

            if (!request.Execute(out response))
                throw new Exception("XRLXeAddPaymentInstrument failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new Exception(String.Format("XRLXeAddPaymentInstrument returned XErr=0x{0:x}", request.XErr));

            return response.PaymentInstrumentId;
        }

        public uint AddPoints_500()
        {
            // add a temporary payment instrument (we wouldn't have to do this if the points bundel voucher was working)
            string paymentInstrumentId = this.AddPaymentInstrumentVisa();

            // we need to first check our balance so the DMP account can be created
            uint balance_before = this.GetPointsBalance();

            XRLXeOfferPurchase request = new XRLXeOfferPurchase();

            request.UserPuid = this.UserPuid;
            request.OfferID = Offers.GetPointsOfferId(Offers.PointsOffers.CC500US);   // 500 points cc offer
            request.SchemaVersion = WireData.MakeSchemaVersion(1, 0);
            request.LanguageID = this.LanguageId;
            request.CountryID = this.CountryId;
            request.Tier = 3;
            request.PaymentType = (uint)PaymentTypeEnum.CreditCard;
            request.PaymentInstrumentID = paymentInstrumentId;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XRLXeOfferPurchase failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchase returned XErr=0x{0:x}", request.XErr));

            uint balance_after = this.GetPointsBalance();

            if (balance_after - balance_before != 500)
                throw new UnexpectedTestResultException(String.Format("Points balance is unexpected. Actual {0}, Expected {1}", balance_after, (balance_before + 500)));

            // now remove the temporary payment instrument
            XRLXeRemovePaymentInstrument removePI = new XRLXeRemovePaymentInstrument();
            removePI.UserPuid = this.UserPuid;
            removePI.PaymentInstrumentId = paymentInstrumentId;
            if (!removePI.Execute())
                throw new UnexpectedTestResultException("XRLXeRemovePaymentInstrument failed: " + removePI.GetDumpString());

            return balance_after;
        }

        public uint GetPointsBalance()
        {
            XRLXeGetPointsBalance request = new XRLXeGetPointsBalance();
            XRLXeGetPointsBalanceResponse response = new XRLXeGetPointsBalanceResponse();
            request.userPuid = this.UserPuid;

            if (!request.Execute(out response))
                throw new Exception("XRLXeGetPointsBalance failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new Exception(String.Format("XRLXeGetPointsBalance returned XErr=0x{0:x}", request.XErr));

            return response.PointsBalance;
        }

        /// <summary>
        /// Returns all payment instruments associated with this account
        /// </summary>
        /// <returns>Returns an array of payment instrument types</returns>
        public PaymentInstrumentInfoEx[] GetPaymentInstruments()
        {
            XRLXeGetPaymentInstruments request = new XRLXeGetPaymentInstruments();
            XRLXeGetPaymentInstrumentsResponse response = new XRLXeGetPaymentInstrumentsResponse();

            request.UserPuid = this.UserPuid;
            request.MaxResults = 1000;
            if (!request.Execute(out response))
                throw new Exception("XRLXeGetPaymentInstrumentsResponse failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new Exception(String.Format("XRLXeGetPaymentInstrumentsResponse returned XErr=0x{0:x}", request.XErr));

            return response.PaymentInstrumentInfo;
        }

        private void InitValues(bool createPassport, bool generateGamerTag, string gamerTag, Country countryId)
        {
            m_request = new XRLXeCreateLiveAccount();
            m_response = new XRLXeCreateLiveAccountResponse();

            string generatedGamerTag = "";
            if (generateGamerTag)
                generatedGamerTag = GenerateTheGamerTag();
            else
                generatedGamerTag = gamerTag;

            FirstName = "John";
            LastName = "Smith";
            this.GenerateGamertag = generateGamerTag;
            this.Gamertag = generatedGamerTag;
            PassportMemberName = "";
            OfferId = Offers.GetBaseOfferId(Offers.BaseOffers.SilverFreeTrial);
            BillingToken = "";
            BirthDate = DateTime.UtcNow.AddYears(-30);
            Email = "johnsmith" + Global.PassportMemberDomain;
            LanguageId = CountryLanguage.GetFirstLanguageFromCountry((byte)countryId);
            m_countryId = (byte)countryId;
            SetAddress(countryId);
            ParentalControlGroup = 0;
            MsftOptIn = 0;
            PartnerOptIn = 0;
            PhoneInfo = new PhoneInfoData();
            GeneratePhoneInfo(countryId, out PhoneInfo);
            m_paymentInstrumentType = 0;
            CreditCardInfo = new CreditCardInfoData();
            DirectDebitInfo = new DirectDebitInfoData();
            m_createPassport = createPassport;
            
            //m_request.MachinePuid = 0xfa00000012341234;  // random value
            m_request.MachinePuid = MachineEditor.CreateNew().Id;
            //m_request.TitleId = 0xFFFE07D1; // xenon dash title id
            m_request.TitleId = 0xFFFE07DE; // signup app title id
        }

        private string GenerateTheGamerTag()
        {
            RandomEx rnd = new RandomEx();
            return rnd.GenerateRandomString("XEN", 15);
        }

        private void GeneratePhoneInfo(Country country, out PhoneInfoData phoneInfo)
        {
            phoneInfo = new PhoneInfoData();
            phoneInfo.PhonePrefix = "425";
            phoneInfo.PhoneNumber = "7075555";
            return;
        }

        private void SetMinorDefaults(XeUser parentUser, bool restricted, DateTime birthDate)
        {
            SetNeededValuesForMinorUser(parentUser.PassportSessionToken, parentUser.CountryId, restricted, birthDate);

            m_request.Birthdate = birthDate;
            m_request.ParentalControlGroupId = ParentalControlGroup;
            m_request.SignedOwnerPassportPuid = m_passportOwnerSessionToken;
        }

        private void SetMinorDefaults(byte[] newParentSessionToken, byte parentCountryID, bool restricted, DateTime birthDate)
        {
            SetNeededValuesForMinorUser(newParentSessionToken, parentCountryID, restricted, birthDate);

            m_request.Birthdate = birthDate;
            m_request.ParentalControlGroupId = ParentalControlGroup;
            m_request.SignedOwnerPassportPuid = m_passportOwnerSessionToken;
        }

        //private method responsible for actual execution.  Guarantees only code from this class can
        //call it, and that it is therefore initialized appropriately.  All return information goes
        //through the response.
        private void ExecuteAddPaymentInstrumentRequest(XRLXeAddPaymentInstrument request,
                                                        out XRLXeAddPaymentInstrumentResponse response)
        {
            response = new XRLXeAddPaymentInstrumentResponse();
            request.UserPuid = this.UserPuid;
            request.AddressInfo.SetDefaultAddress((Country)m_countryId);

            if (!request.Execute(out response))
                throw new Exception("XRLXeAddPaymentInstrument failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new Exception(String.Format("XRLXeAddPaymentInstrument returned XErr=0x{0:x}", request.XErr));
        }

        private void ShowServerID(ulong userPuid)
        {
            if (userPuid == 0)
                Global.RO.Info("User 0x{0:x} puid is 0, not able to show server ID.", userPuid);
            else
            {
                string server = "";
                try
                {
                    server = UodbWS.WhatServerIsTheUserOn(userPuid);
                }
                catch (Exception exc)
                {
                    // It's not the end of the world if we can't figure out the server
                    server = "(error retreiving server: " + exc.Message + ")";
                }
                Global.RO.Info("User 0x{0:x} created on partition {1}", userPuid, server);
            }
        }

        private void PopulateXRLRequestValue(XRLXeCreateLiveAccount request)
        {
            request.FirstName = FirstName;
            request.LastName = LastName;
            request.Gamertag = this.Gamertag;
            request.SignedUserPassportPuid = m_passportUserSessionToken;
            request.SignedOwnerPassportPuid = m_passportOwnerSessionToken;
            request.OfferId = OfferId;
            request.BillingToken = BillingToken;
            request.Birthdate = BirthDate;
            request.Email = Email;
            request.LanguageId = LanguageId;
            request.CountryId = CountryId;
            request.ParentalControlGroupId = ParentalControlGroup;
            request.MsftOptIn = MsftOptIn;
            request.PartnerOptIn = PartnerOptIn;
            request.AddressInfo = AddressInfo;
            request.PhoneInfo = PhoneInfo;
            request.PaymentInstrumentType = m_paymentInstrumentType;
            request.CreditCardInfo = this.CreditCardInfo;
            request.DirectDebitInfo = this.DirectDebitInfo;

            // If CreateLiveAccountExtra is specified use that
            // Otherwise try to use CreateLiveAccountEntryPoint info
            if (this.CreateLiveAccountExtra != null)
            {
                request.ReservedBytes = (byte[])this.CreateLiveAccountExtra;
            }
            else if (this.CreateLiveAccountEntryPoint != null)
            {
                request.ReservedBytes =
                    (byte[])this.CreateLiveAccountEntryPoint;
            }
        }

        private void SetNeededValuesForMinorUser(byte[] newParentSessionToken, byte parentCountryID, bool restricted, DateTime birthDate)
        {
            BirthDate = birthDate;

            // For a minor, u.ParentalControlGroupId == RESTRICTED or MEDIUM
            ParentalControlGroup = restricted ? XOn.PARENTAL_CONTROL_GROUP_RESTRICTED : XOn.PARENTAL_CONTROL_GROUP_MEDIUM;

            m_passportOwnerSessionToken = newParentSessionToken;
        }

        private void UpdateUserSessionToken()
        {
            // create the passport account here.
            UacsCommon.PassportUser passportUser = (new UacsCommon()).CreatePassportUser(this.CountryId);
            PassportMemberName = passportUser.MemberName;
            PassportPassword = passportUser.Password;
            m_passportUserSessionToken = passportUser.SessionToken;
            m_passportOwnerSessionToken = passportUser.SessionToken;
        }
    }  /* *+++++ END CLASS XEUSER ++++* */








    public class XRLXeCreateLiveAccount : XRLPayload
    {

        private Random m_rnd;
        private ulong m_dummyPuid;
        public ulong DummyPuid { get { return m_dummyPuid; } }

        public XRLXeCreateLiveAccount()
        {
            m_rnd = new Random((int)DateTime.Now.Ticks);
            Slot.SetClientType(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.Xenon);
        }

        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid = MachineEditor.CreateNew().Id;  // xenon machines must start with 0xfa00
        public ulong offlineXuid = 0;
        [XRLPayloadFld(IsTitleId=true)]
        public uint TitleId = 0;
        public ushort FirstNameLength = 0;
        [WireInfo(SizeParam="FirstNameLength")]
        public string FirstName = "";
        public ushort LastNameLength = 0;
        [WireInfo(SizeParam="LastNameLength")]
        public string LastName = "";
        public ushort GamertagLength = 0;
        [WireInfo(SizeParam="GamertagLength")]
        public string Gamertag = "";
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedUserPassportPuid;
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedOwnerPassportPuid;
        public ulong OfferId = 0;
        public ushort BillingTokenLength = 0;
        [WireInfo(SizeParam="BillingTokenLength")]
        public string BillingToken = "";
        public DateTime Birthdate;
        public ushort EmailLength;
        [WireInfo(SizeParam="EmailLength")]
        public string Email;
        public ushort LanguageId;
        public byte CountryId;
        public int ParentalControlGroupId = 0;
        public byte MsftOptIn;
        public byte PartnerOptIn;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public byte PaymentInstrumentType = 0;
        public CreditCardInfoData CreditCardInfo;
        public DirectDebitInfoData DirectDebitInfo;
        public ushort ReservedBytesLength = 0;
        [WireInfo(SizeParam="ReservedBytesLength")]
        public byte[] ReservedBytes;


        protected override string GetServiceName()
        {
            return "/xuacs/XeCreateLiveAccount.ashx";
        }

        public bool Execute(out XRLXeCreateLiveAccountResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeCreateLiveAccountResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeCreateLiveAccountResponse Response)
        {
            // Removed the following line because bug #48041 caused dummpy passport puids to fail user account creation
            // m_dummyPuid = (((ulong)m_rnd.Next()) << 32) + ((ulong)m_rnd.Next());
            if (this.SignedUserPassportPuid == null)
            {
                UacsCommon UACS = new UacsCommon();
                UacsCommon.PassportUser ppu = UACS.CreatePassportUser(CountryId);
                m_dummyPuid = ppu.PassportPuid;
            }
            if (this.SignedOwnerPassportPuid == null && this.SignedUserPassportPuid != null)
                this.SignedOwnerPassportPuid = this.SignedUserPassportPuid;

            if (this.SignedUserPassportPuid == null)
                this.SignedUserPassportPuid = PassportUtilities.GenerateSessionToken(m_dummyPuid, Slot.Key);
            if (this.SignedOwnerPassportPuid == null)
                this.SignedOwnerPassportPuid = PassportUtilities.GenerateSessionToken(m_dummyPuid, Slot.Key);


            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeCreateLiveAccountResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeCreateLiveAccountExtra : XRLPayload
    {
        public bool CreateArgoProfile = false;
    }

    public class XRLXeCreateLiveAccountEntryPoint : XRLPayload
    {
        public uint ServiceType;
        public uint ClientType;
    }

    public class XRLXeCreateLiveAccountResponse : XRLPayload
    {
        public ulong  UserPuid;
        [WireInfo(ArraySize=16)] //XOn.XONLINE_KEY_LENGTH
        public byte[] XboxKey;
        [WireInfo(ArraySize=16)] //XOn.XONLINE_KEY_LENGTH
        public byte[] XenonKey;
    }


    public class XRLXeCreateWholesaleAccount : XRLPayload {

        private Random m_rnd;
        private ulong m_dummyPuid;
        public ulong DummyPuid { get { return m_dummyPuid; } }

        public XRLXeCreateWholesaleAccount()
        {
            m_rnd = new Random((int) DateTime.Now.Ticks);
            Slot.SetClientType(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.Xenon);
        }

        [XRLPayloadFld(IsMPuid = true)]
        public ulong MachinePuid = MachineEditor.CreateNew().Id;  // xenon machines must start with 0xfa00
        public ulong offlineXuid = 0;
        public uint WholesalePartnerId = 0;
        public ushort FirstNameLength = 0;
        [WireInfo(SizeParam = "FirstNameLength")]
        public string FirstName = "";
        public ushort LastNameLength = 0;
        [WireInfo(SizeParam = "LastNameLength")]
        public string LastName = "";
        public ushort GamertagLength = 0;
        [WireInfo(SizeParam = "GamertagLength")]
        public string Gamertag = "";
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedUserPassportPuid;
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedOwnerPassportPuid;
        public ulong OfferId = 0;
        public DateTime Birthdate;
        public ushort EmailLength;
        [WireInfo(SizeParam = "EmailLength")]
        public string Email;
        public ushort LanguageId;
        public byte CountryId;
        public int ParentalControlGroupId = 0;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public byte PaymentInstrumentType = 0;
        public WholesaleInfoData WholesaleInfo;
        public ushort ReservedBytesLength = 0;
        [WireInfo(SizeParam = "ReservedBytesLength")]
        public byte[] ReservedBytes;


        protected override string GetServiceName()
        {
            return "/xuacs/CreateWholesaleAccount.ashx";
        }

        public bool Execute(out XRLXeCreateWholesaleAccountResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeCreateWholesaleAccountResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeCreateWholesaleAccountResponse Response)
        {
            // Removed the following line because bug #48041 caused dummpy passport puids to fail user account creation
            // m_dummyPuid = (((ulong)m_rnd.Next()) << 32) + ((ulong)m_rnd.Next());
            if (this.SignedUserPassportPuid == null)
            {
                UacsCommon UACS = new UacsCommon();
                UacsCommon.PassportUser ppu = UACS.CreatePassportUser(CountryId);
                m_dummyPuid = ppu.PassportPuid;
            }
            if (this.SignedOwnerPassportPuid == null && this.SignedUserPassportPuid != null)
                this.SignedOwnerPassportPuid = this.SignedUserPassportPuid;

            if (this.SignedUserPassportPuid == null)
                this.SignedUserPassportPuid = PassportUtilities.GenerateSessionToken(m_dummyPuid, Slot.Key);
            if (this.SignedOwnerPassportPuid == null)
                this.SignedOwnerPassportPuid = PassportUtilities.GenerateSessionToken(m_dummyPuid, Slot.Key);


            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXeCreateWholesaleAccountResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeCreateWholesaleAccountResponse : XRLPayload {
        public ulong UserPuid;
        [WireInfo(ArraySize = 16)] //XOn.XONLINE_KEY_LENGTH
        public byte[] XboxKey;
        [WireInfo(ArraySize = 16)] //XOn.XONLINE_KEY_LENGTH
        public byte[] XenonKey;
    }
}
