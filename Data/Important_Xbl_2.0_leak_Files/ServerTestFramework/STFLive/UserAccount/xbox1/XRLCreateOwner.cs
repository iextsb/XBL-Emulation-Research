using System;
using System.IO;
using System.Net;
using System.Text;
using System.Reflection;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    class OwnerAcctResponse : XRLPayload
    {
        public ulong    Puid=0;
        [XRLPayloadFld(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]      public byte[]  Key=null;
        [XRLPayloadFld(ArraySize=(int)XOn.XONLINE_USERDOMAIN_SIZE)] public string  Domain="";
        [XRLPayloadFld(ArraySize=(int)XOn.XONLINE_REALM_NAME_SIZE)] public string  Realm="";
    }

    public class Owner : XRLPayload
    {
        [XRLPayloadFld(IsMPuid=true)]
        public ulong machinePuid;
        public uint     titleId;
        public DateTime birthdate;

        public byte     msSpam;
        public byte     partnerSpam;

        [XRLPayloadFld(IsCountryId=true)]
        public byte     countryId;
        public ushort   languageId=1;
        public byte     cardTypeId;
        public DateTime cardExpiration;
        public ushort   gamertagLen=0;
        public string   gamertag;
        public ushort   firstNameLen=0;
        public string   firstName;
        public ushort   lastNameLen=0;
        public string   lastName;
        public ushort   street1Len=0;
        public string   street1;
        public ushort   street2Len=0;
        public string   street2;
        public ushort   street3Len=0;
        public string   street3;
        public ushort   cityLen=0;
        public string   city;
        public ushort   stateLen=0;
        public string   state;
        public ushort   postalCodeLen=0;
        public string   postalCode;
        public ushort   phonePrefixLen=0;
        public string   phonePrefix;
        public ushort   phoneNumberLen=0;
        public string   phoneNumber;
        public ushort   phoneExtensionLen=0;
        public string   phoneExtension;
        public ushort   cardHolderLen=0;
        public string   cardHolder;
        public ushort   cardNumberLen=0;
        public string   cardNumber;
        public ushort   emailLen=0;
        public string   email;
        public ushort   bankCodeLen=0;
        public string   bankCode;
        public ushort   branchCodeLen=0;
        public string   branchCode;
        public ushort   checkDigitsLen=0;
        public string   checkDigits;
        public ushort   activationCodeLen=0;
        public string   activationCode;

        
        private ulong m_userPuid = 0;
        public ulong UserPuid { get { return m_userPuid; } }


        public delegate void OwnerNotifyEvent(Owner Request, ulong puid);
        static public event OwnerNotifyEvent    DefaultOnOwnerExecute=null; //  Doesn't get fired - this is just used to initialize OnOwnerExecute
        public event OwnerNotifyEvent           OnOwnerExecute=null;        //  Gets called after this XRL gets executed


        public enum Country : byte  {   US=103,
                                        CA=16,
                                        JP=53,
                                        UK=35,
                                        DE=24,
                                        IT=50,
                                        NL=74,
                                        SE=90,
                                        BE=8,
                                        DK=25,
                                        FI=32,
                                        IE=44,
                                        NO=75,
                                        CH=18,
                                        AU=6,
                                        AT=5,
                                        KR=56,
                                        ES=31,
                                        FR=34,
// Tsunami countries
                                        TW=101, // taiwan
                                        HK=39,  //hong-kong
                                        SG=91, // singapore
                                        MX=71, // mexico
                                        NZ=76, // new zealand
                                        };

        static public byte  []Countries;

        static Owner()
        {
            Country k=new Country();
            FieldInfo []fields=typeof(Country).GetFields();
            Countries=new byte[fields.Length-1];
            // For some reason, the first field is not a part of the enum (__value)
            for (int i=1; i<fields.Length; i++)
            {
                Countries[i-1]=(byte) fields[i].GetValue(k);
            }
        }

        public string GetLast4DigitsOfCC()
        {
            return cardNumber.Substring(cardNumber.Length-4);
        }

        public void MakeMinor()
        {
            this.birthdate=DateTime.Now.AddYears(-14);
        }

        public void SetAddress(byte CountryCode)
        {
            Country cc=(Country) CountryCode;
            SetAddress(cc);
        }

        public void SetAddress(Country CountryCode)
        {
            Owner NewOwner = this;
            switch(CountryCode)
            {
                case Country.AT:
                    NewOwner.city="Vienna";
                    NewOwner.postalCode="1030";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "AT Owner";
                    break;
                case Country.AU:
                    NewOwner.city="Brighton";
                    NewOwner.postalCode="3186";
                    NewOwner.state="VIC";
                    NewOwner.cardHolder = "AU Owner";
                    break;
                case Country.BE:
                    NewOwner.city="Brussels";
                    NewOwner.postalCode="1000";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "BE Owner";
                    break;
                case Country.CA: // Canada
                    NewOwner.city="Victoria";
                    NewOwner.postalCode="V8W 9W2";
                    NewOwner.state="BC";
                    NewOwner.cardHolder = "CA Owner";
                    break;
                case Country.CH:
                    NewOwner.city="Weinfelden";
                    NewOwner.postalCode="8570";
                    NewOwner.state="TG";
                    NewOwner.cardHolder = "CH Owner";
                    break;
                case Country.DE: // Germany
                    NewOwner.city="BERLIN";
                    NewOwner.postalCode="22767";
                    NewOwner.state="";
                    NewOwner.cardHolder = "DE Owner";
                    break;
                case Country.DK:
                    NewOwner.city="København K";
                    NewOwner.postalCode="1202";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "DK Owner";
                    break;
                case Country.FI:
                    NewOwner.city="Helsinki";
                    NewOwner.postalCode="00100";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "FI Owner";
                    break;
                case Country.FR:    // France
                    NewOwner.city="CABOURG";
                    NewOwner.postalCode="14390";
                    NewOwner.state="";
                    NewOwner.cardHolder = "FR Owner";
                    break;
                case Country.IE:
                    NewOwner.city="Banagher-on-the-Shannon";
                    NewOwner.postalCode="";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "IE Owner";
                    break;
                case Country.IT:
                    NewOwner.city="Bologna";
                    NewOwner.postalCode="40053";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "IT Owner";
                    break;
                case Country.JP:    // Japan
                    NewOwner.city="Shibuya-ku";
                    NewOwner.postalCode="1518543";
                    NewOwner.state="Tokyo";
                    NewOwner.cardHolder = "JP Owner";
                    break;
                case Country.NL:
                    NewOwner.city="AMSTERDAM";
                    NewOwner.postalCode="1012 RC";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "NL Owner";
                    break;
                case Country.NO:
                    NewOwner.city="Oslo";
                    NewOwner.postalCode="0980";
                    NewOwner.state="";
                    NewOwner.cardHolder = "NO Owner";
                    break;
                case Country.SE:
                    NewOwner.city="Jukkasjärvi";
                    NewOwner.postalCode="98191";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "SE Owner";
                    break;
                case Country.ES:
                    NewOwner.city="Barcelona";
                    NewOwner.postalCode="08007";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "ES Owner";
                    break;
                case Country.KR:
                    NewOwner.city="Seoul";
                    NewOwner.state="";
                    NewOwner.postalCode="135080";
                    NewOwner.cardHolder = "KR Owner";
                    break;
                case Country.UK:    // UK
                    NewOwner.city="London";
                    NewOwner.postalCode="EC1Y8SY";
                    NewOwner.state="";
                    NewOwner.cardHolder = "UK Owner";
                    break;
                case Country.US:
                    NewOwner.city="Redmond";
                    NewOwner.postalCode="98052";
                    NewOwner.state="WA";
                    NewOwner.cardHolder = "US Owner";
                    break;
//
// Tsunami countries
//
                case Country.TW:    // taiwan
                    NewOwner.city = "Taipei";
                    NewOwner.postalCode = "110";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "TW Owner";
                    break;
                case Country.HK:    // hong-kong
                    NewOwner.city = "Wanchai";
                    NewOwner.postalCode = "";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "HK Owner";
                    break;
                case Country.SG:    // singapore
                    NewOwner.city = "Singapore";
                    NewOwner.postalCode = "179803";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "SG Owner";
                    break;
                case Country.MX:    // mexico
                    NewOwner.city = "México City";
                    NewOwner.postalCode = "11580";
                    NewOwner.state = "Col. Polanco";
                    NewOwner.cardHolder = "MX Owner";
                    break;
                case Country.NZ:    // new zealand
                    NewOwner.city = "Aukland";
                    NewOwner.postalCode = "";
                    NewOwner.state = "";
                    NewOwner.cardHolder = "NZ Owner";
                    break;
                default:
                    throw new Exception("XRLCreateOwner.SetAddress doesn't know how to generate a CC "+CountryCode+" account!");
            }
            NewOwner.countryId=(byte) CountryCode;
        }

        // This is a better way to ensure that no owner without name will be generated
        private Owner()
        {
        }

        public Owner( string sName)
        {
            gamertag = sName;
            OnOwnerExecute=DefaultOnOwnerExecute;

            // don't change this data it has to match up with
            // data in the emulator for account linking, stress
            //
            birthdate = new DateTime( 1963, 3, 25 );
            countryId = 103;
            cardTypeId = 0;
            cardExpiration = new DateTime( 2016, 10, 24 );
            firstName = "Jacob";
            lastName = "Repp";
            street1 = "Lovely Lane 31337";
            street2 = "#1085618612";
            street3 = "";
            city = "Seattle";
            state = "WA";
            postalCode = "98014";
            phonePrefix = "425";
            phoneNumber = "5555555";
            phoneExtension ="";
            cardHolder  = "Bob";
            cardNumber  = "4111111111111111";
            email       = "xboxstress@winisp.net";
            bankCode    = "";
            branchCode  = "";
            checkDigits = "";
            activationCode="1111111111111111111111111";
        }

        // 40000 00000 00000
        private static long CCnum=InitializeCCNum();
        private static long InitializeCCNum()
        {
            long b=00000000000000;
            long secs=(long)(DateTime.Now-(new DateTime(1977,10,24,6,45,0))).TotalSeconds/100;
            b+=secs*4000000;

            return b;
        }

        /// <summary>
        /// Generates a random Visa number
        /// </summary>
        /// <returns></returns>
        static public string GetCCNumber()
        {
            return GetCCNumber("4",16); // Visa
        }

        /// <summary>
        /// Generates a credit card number that conforms to the LUHN formula
        /// </summary>
        /// <param name="prefix">The prefix for the credit card number.</param>
        /// <param name="size">The length of the credit card number.</param>
        /// <returns>A string containing the generated credit card number.</returns>
        static public string GetCCNumber(string prefix, int size)
        {
            long number = DateTime.Now.Ticks;
            string ccnum = number.ToString();
            if (ccnum.Length > size)    // too many characters.. trim trailing characters
                ccnum = ccnum.Substring(0, size);
            if (ccnum.Length < size)    // not enough characters.. add random numbers
            {
                Random r = new Random(Environment.TickCount);
                for (int i=ccnum.Length; i<size; i++) ccnum += r.Next(9).ToString();
            }

            // now prefix the prefix and
            // to make things easier for us we ensure that the last number is zero
            ccnum = prefix + ccnum.Substring(0, ccnum.Length - prefix.Length - "0".Length) + "0";

            // sanity check
            if (ccnum.Length != size)
                throw new ApplicationException("Incorrect length for generated credit card: " + ccnum.Length + " - " + ccnum);

            // now add the number from left to right, doubling each second one to get a total
            int multiplier = 1;
            int total = 0;
            for (int i=ccnum.Length-1; i>=0; i--)
            {
                int n = int.Parse(ccnum[i].ToString()) * multiplier;
                if (n >= 10) n -= 9;
                total += n;
                if (multiplier == 1) multiplier = 2; else multiplier = 1;
            }

            int remainder = 10 - (total % 10);
            if (remainder == 10) remainder = 0;

            // add the modulus of 10 to the end of the string
            ccnum = ccnum.Substring(0, ccnum.Length - 1) + remainder.ToString();

            return ccnum;
        }


        public void GenerateCCNumber()
        {
            switch (this.cardTypeId)
            {
                case 0: // Visa
                    this.cardNumber=Owner.GetCCNumber();
                    break;
                case 1: // Mastercard
                    this.cardNumber=Owner.GetCCNumber("51",16);
                    break;
                case 2: // Amex
                    this.cardNumber=Owner.GetCCNumber("37",15);

//                  this.cardNumber="348355259681798";
//                  this.cardNumber=Owner.GetCCNumber("34447035339090",15);
                    break;
                case 3: // Discover
                    this.cardNumber=Owner.GetCCNumber("6011",16);
//                  this.cardNumber=Owner.GetCCNumber("601180773170230",16);
                    break;
                case 4: // JCB
                    this.cardNumber=Owner.GetCCNumber("35",16);
                    break;
                case 5: // Diners
                    this.cardNumber=Owner.GetCCNumber("36",14);
                    break;
                case 6: // KK
                    this.cardNumber=Owner.GetCCNumber("9410",16);
                    break;
                default:
                    throw new ApplicationException("Don't know how to generate CC type "+this.cardTypeId);
            }
        }

        protected override string GetServiceName()
        {
            return "/xuacs/createowneracct.ashx";
        }

        public ulong Create()
        {
            return Create(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
        }

        public ulong Create(LiveServer sServer)
        {
            return Create(sServer.EPDefault);
        }

        public ulong Create(IPEndPoint endPoint)
        {
            // Prepare request
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            ulong uRet = 0;
            bool bRet=InternalExecute(endPoint, reqStream);

            if(bRet)
            {
                if( (httpStatus == HttpStatusCode.OK) && (XErr == 0) )
                {
                    OwnerAcctResponse respData = new OwnerAcctResponse();
                    MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
                    respData.ReadStream( respBuff );
                    uRet = respData.Puid;
                }
            }

            if (OnOwnerExecute!=null)
                OnOwnerExecute(this, uRet);

            m_userPuid = uRet;

            if (m_userPuid != 0)
                Global.RO.Info("Owner 0x{0:x} created on partition {1}", m_userPuid, UodbWS.WhatServerIsTheUserOn(m_userPuid));

            return( uRet );
        }

        public void LinkToPassport(ulong PassportPuid)
        {
            LinkToPassport(PassportPuid, false);
        }

        public void LinkToPassport(ulong PassportPuid, bool clearExisting)
        {
            if(clearExisting)
            {
                UnLinkFromPassport(PassportPuid);
            }

            XRLLinkWebAccountResponse resp;
            XRLLinkWebAccount req = new XRLLinkWebAccount();
            req.cardHolder = this.cardHolder;
            req.cardNumber = this.cardNumber;
            req.postalCode = this.postalCode;
            req.phoneExtension = this.phoneExtension;
            req.phoneNumber = this.phoneNumber;
            req.phonePrefix = this.phonePrefix;
            req.gamertag = this.gamertag;
            req.webId =  BitConverter.GetBytes(PassportPuid);


            if(!req.Execute(out resp))
                throw new Exception("LinkToPassport: Failed to link owner account: " + req.GetDumpString());
        }

        public void UnLinkFromPassport(ulong PassportPuid)
        {
            ulong puid = 0;
            UodbWS.GetUserByPassport(PassportPuid, out puid);
            if(puid != 0)
            {
                string gamertag = UodbWS.GetGamertag(puid);
                UodbWS.ExecuteSQLNonQuery("update t_users set bi_user_passport_puid = 0, bi_owner_passport_puid = 0  where bi_user_passport_puid = 0x" + PassportPuid.ToString("X"), puid);
                UodbWS.ExecuteSQLNonQuery("delete from t_user_keys where vc_gamertag = '" + gamertag.ToString() + "'", gamertag);
                UodbWS.ExecuteSQLNonQuery("delete from t_xenon_user_keys where vc_gamertag = '" + gamertag.ToString() + "'", gamertag);
                UodbWS.ExecuteSQLNonQuery("delete from t_user_names where vc_gamertag = '" + gamertag.ToString() + "'", gamertag);
                UodbWS.ExecuteSQLNonQuery("delete from t_user_passport_puids where bi_user_passport_puid = 0x" + PassportPuid.ToString("X"), PassportPuid);
            }
        }

        public void LinkToPassport(ulong PassportUserPuid, ulong PassportOwnerPuid)
        {
            LinkToPassport(PassportUserPuid, PassportOwnerPuid, false);
        }

        public void LinkToPassport(ulong PassportUserPuid, ulong PassportOwnerPuid, bool clearExisting)
        {
            if(clearExisting)
            {
                UnLinkFromPassport(PassportUserPuid);
            }

            XRLXeLinkXbox1Account request = new XRLXeLinkXbox1Account();
            
            byte[] user_passport = PassportUtilities.GenerateSessionToken(PassportUserPuid, request.Slot.Key);
            byte[] owner_passport = PassportUtilities.GenerateSessionToken(PassportOwnerPuid, request.Slot.Key);

            request.Gamertag = this.gamertag;
            request.SignedUserPassportPuid = user_passport;
            request.SignedOwnerPassportPuid = owner_passport;
            request.PhoneInfo.PhonePrefix = this.phonePrefix;
            request.PhoneInfo.PhoneNumber = this.phoneNumber;
            request.PhoneInfo.PhoneExtension = this.phoneExtension;
            request.PostalCode = this.postalCode;
            request.CardHolder = this.cardHolder;
            request.CardNumber = this.cardNumber;

            if (!request.Execute())
                throw new UnexpectedTestResultException("XRLXeLinkXbox1Account failed: " + request.GetDumpString());
            if (request.XErr != HResult.S_OK)
                throw new UnexpectedTestResultException(String.Format("XRLXeLinkXbox1Account returned XErr=0x{0:x}", request.XErr));
        }
    }
}
