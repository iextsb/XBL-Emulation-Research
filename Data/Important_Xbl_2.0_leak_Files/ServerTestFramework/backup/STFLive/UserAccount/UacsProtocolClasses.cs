using System;
using System.Net;
using System.IO;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class AddressInfoData : XRLPayload
    {
        public ushort Street1Length = 0;
        [WireInfo(SizeParam="Street1Length")]
        public string Street1;
        public ushort Street2Length = 0;
        [WireInfo(SizeParam="Street2Length")]
        public string Street2;
        public ushort CityLength = 0;
        [WireInfo(SizeParam="CityLength")]
        public string City;
        public ushort DistrictLength = 0;
        [WireInfo(SizeParam="DistrictLength")]
        public string District;
        public ushort StateLength = 0;
        [WireInfo(SizeParam="StateLength")]
        public string State;
        public ushort PostalCodeLength = 0;
        [WireInfo(SizeParam="PostalCodeLength")]
        public string PostalCode;

        // igore all length fields and any fields in XRLPayload
        public string Compare(AddressInfoData other)
        {
            StringBuilder sRet = new StringBuilder();
            if (this.Street1 != other.Street1)
            {
                if (!string.IsNullOrEmpty(this.Street1) || !string.IsNullOrEmpty(other.Street1))
                    sRet.Append(string.Format("First.Street1 = {0}, Second.Street1 = {1}\r\n", this.Street1, other.Street1));
            }
            if (this.Street2 != other.Street2)
            {
                if (!string.IsNullOrEmpty(this.Street2) || !string.IsNullOrEmpty(other.Street2))
                    sRet.Append(string.Format("First.Street2 = {0}, Second.Street2 = {1}\r\n", this.Street2, other.Street2));
            }
            if (this.City != other.City)
            {
                if (!string.IsNullOrEmpty(this.City) || !string.IsNullOrEmpty(other.City))
                    sRet.Append(string.Format("First.City = {0}, Second.City = {1}\r\n", this.City, other.City));
            }
            if (this.District != other.District)
            {
                if (!string.IsNullOrEmpty(this.District) || !string.IsNullOrEmpty(other.District))
                    sRet.Append(string.Format("First.District = {0}, Second.District = {1}\r\n", this.District, other.District));
            }
            if (this.State != other.State)
            {
                if (!string.IsNullOrEmpty(this.State) || !string.IsNullOrEmpty(other.State))
                    sRet.Append(string.Format("First.State = {0}, Second.State = {1}\r\n", this.State, other.State));
            }
            if (this.PostalCode != other.PostalCode)
            {
                if (!string.IsNullOrEmpty(this.PostalCode) || !string.IsNullOrEmpty(other.PostalCode))
                    sRet.Append(string.Format("First.PostalCode = {0}, Second.PostalCode = {1}\r\n", this.PostalCode, other.PostalCode));
            }
            if (sRet.Length > 0)
                sRet.Insert(0, "AddressInfoData:\r\n");
            return sRet.ToString();
        }

        public void SetDefaultAddress(XeUser.Country countryCode)
        {
            switch(countryCode)
            {
                case XeUser.Country.AE: // UAE
                case XeUser.Country.AT:
                    Street1="9931 Lovely Lane NE";
                    City="Vienna";
                    PostalCode="1030";
                    State = "";
                    break;
                case XeUser.Country.AU: // Australia
                    Street1="9931 Lovely Lane NE";
                    City="Brighton";
                    PostalCode="3186";
                    State="VIC";
                    break;
                case XeUser.Country.BE: // Belgium
                    Street1="9931 Lovely Lane NE";
                    City="Brussels";
                    PostalCode="1000";
                    break;
                case XeUser.Country.BR: // Brazil
                    Street1="9931 Lovely Lane NE";
                    City="Sao Paulo";
                    PostalCode="07141-970";
                    break;
                case XeUser.Country.CA: // Canada
                    Street1="9931 Lovely Lane NE";
                    City="Victoria";
                    PostalCode="V8W 9W2";
                    State="BC";
                    break;
                case XeUser.Country.CH: // Switzerland
                    Street1="9931 Lovely Lane NE";
                    City="Weinfelden";
                    PostalCode="8570";
                    State="TG";
                    break;
                case XeUser.Country.CL: // Chile
                    Street1 = "9931 Lovely Lane NE";
                    City = "Santiago";
                    PostalCode = "8340457";
                    State = "";
                    break;
                case XeUser.Country.CO: // Colombia
                    Street1="9931 Lovely Lane NE";
                    City = "Medellin";
                    PostalCode = "";
                    State = "";
                    break;
                case XeUser.Country.CN: // China
                    Street1 = "9931 Lovely Lane NE";
                    City = "BeiJing";
                    PostalCode = "100001";
                    State = "";
                    break;
                case XeUser.Country.CZ: // Czech Republic
                    Street1="9931 Lovely Lane NE";
                    City = "Prague";
                    PostalCode = "109 99";
                    State = "";
                    break;
                case XeUser.Country.DE: // Germany
                    Street1="9931 Lovely Lane NE";
                    City="BERLIN";
                    PostalCode="22767";
                    State="";
                    break;
                case XeUser.Country.DK: // Denmark
                    Street1="9931 Lovely Lane NE";
                    City="København K";
                    PostalCode="1202";
                    State = "";
                    break;
                case XeUser.Country.ES: // Spain
                    Street1="9931 Lovely Lane NE";
                    City="Barcelona";
                    PostalCode="08007";
                    State = "";
                    break;
                case XeUser.Country.FI: // Finland
                    Street1="9931 Lovely Lane NE";
                    City="Helsinki";
                    PostalCode="00100";
                    State = "";
                    break;
                case XeUser.Country.FR: // France
                    Street1="9931 Lovely Lane NE";
                    City="CABOURG";
                    PostalCode="14390";
                    State="";
                    break;
                case XeUser.Country.GR: // Greece
                    Street1="9931 Lovely Lane NE";
                    City = "Thessaloniki";
                    PostalCode = "575 00";
                    State = "";
                    break;
                case XeUser.Country.HK: // Hong Kong
                    Street1="9931 Lovely Lane NE";
                    City = "Wanchai";
                    PostalCode = "";
                    State = "";
                    break;
                case XeUser.Country.HU: // Hungary
                    Street1="9931 Lovely Lane NE";
                    City = "Budapest";
                    PostalCode = "1111";
                    State = "";
                    break;
                case XeUser.Country.IE: // Ireland
                    Street1="9931 Lovely Lane NE";
                    City="Banagher-on-the-Shannon";
                    PostalCode="";
                    State = "";
                    break;
                case XeUser.Country.IN:  // India
                    Street1 = "9931 Lovely Lane NE";
                    City = "Gurgaon";
                    PostalCode = "122002";
                    State = "";
                    break;
                case XeUser.Country.IT: // Italy
                    Street1="9931 Lovely Lane NE";
                    City="Bologna";
                    PostalCode="40053";
                    State = "";
                    break;
                case XeUser.Country.JP: // Japan
                    Street1="9931 Lovely Lane NE";
                    City="Shibuya-ku";
                    PostalCode="151-8543";
                    State="Tokyo";
                    break;
                case XeUser.Country.KR: // Korea
                    Street1="9931 Lovely Lane NE";
                    City="Seoul";
                    State="";
                    PostalCode="135-080";
                    break;
                case XeUser.Country.MX: // Mexico
                    Street1="9931 Lovely Lane NE";
                    City = "México City";
                    PostalCode = "11580";
                    State = "Col. Polanco";
                    break;
                case XeUser.Country.NL: // Netherlands
                    Street1="9931 Lovely Lane NE";
                    City="AMSTERDAM";
                    PostalCode="1012 RC";
                    State = "";
                    break;
                case XeUser.Country.NO: // Norway
                    Street1="9931 Lovely Lane NE";
                    City="Oslo";
                    PostalCode="0980";
                    State="";
                    break;
                case XeUser.Country.NZ: // New Zealand
                    Street1="9931 Lovely Lane NE";
                    City = "Aukland";
                    PostalCode = "";
                    State = "";
                    break;
                case XeUser.Country.PL: // Poland
                    Street1="9931 Lovely Lane NE";
                    City = "Warsaw";
                    PostalCode = "00-540";
                    State = "";
                    break;
                case XeUser.Country.PT: // Portugal
                    Street1="9931 Lovely Lane NE";
                    City = "Lisboa";
                    PostalCode = "1250-096";
                    State = "";
                    break;
                case XeUser.Country.RU: // Russia
                    Street1="9931 Lovely Lane NE";
                    City = "Moscow";
                    PostalCode = "113035";
                    State = "";
                    break;
                case XeUser.Country.SE: // Sweden
                    Street1="9931 Lovely Lane NE";
                    City="Jukkasjärvi";
                    PostalCode="981 91";
                    State = "";
                    break;
                case XeUser.Country.SG: // Singapore
                    Street1="9931 Lovely Lane NE";
                    City = "Singapore";
                    PostalCode = "179803";
                    State = "";
                    break;
                case XeUser.Country.TW: // Taiwan
                    Street1="9931 Lovely Lane NE";
                    City = "Taipei";
                    PostalCode = "110";
                    State = "";
                    break;
                case XeUser.Country.GB: // UK
                    Street1="9931 Lovely Lane NE";
                    City="London";
                    PostalCode="EC1Y 8SY";
                    State="";
                    break;
                case XeUser.Country.US:
                    Street1="9931 Lovely Lane NE";
                    City="Redmond";
                    PostalCode="98052";
                    State="WA";
                    break;
                case XeUser.Country.ZA: // South Africa
                    Street1="9931 Lovely Lane NE";
                    City="Cape Town";
                    PostalCode="7800";
                    State="";
                    break;
                default:
                    throw new Exception("AddressInfoData.SetDefaultAddress doesn't know how to generate a CC "+countryCode+" account!");
            }
        }
    }

    public class PhoneInfoData : XRLPayload
    {
        public ushort PhonePrefixLength;
        [WireInfo(SizeParam="PhonePrefixLength")]
        public string PhonePrefix;
        public ushort PhoneNumberLength;
        [WireInfo(SizeParam="PhoneNumberLength")]
        public string PhoneNumber;
        public ushort PhoneExtensionLength;
        [WireInfo(SizeParam="PhoneExtensionLength")]
        public string PhoneExtension;

         // igore all length fields and any fields in XRLPayload
        public string Compare(PhoneInfoData other)
        {
            StringBuilder sRet = new StringBuilder();
            if (this.PhonePrefix != other.PhonePrefix)
            {
                sRet.Append(string.Format("First.PhonePrefix = {0}, Second.PhonePrefix = {1}\r\n", this.PhonePrefix, other.PhonePrefix));
            }
            if (this.PhoneNumber != other.PhoneNumber)
            {
                sRet.Append(string.Format("First.PhoneNumber = {0}, Second.PhoneNumber = {1}\r\n", this.PhoneNumber, other.PhoneNumber));
            }
            if (this.PhoneExtension != other.PhoneExtension)
            {
                sRet.Append(string.Format("First.PhoneExtension = {0}, Second.PhoneExtension = {1}\r\n", this.PhoneExtension, other.PhoneExtension));
            }
            if (sRet.Length > 0)
                sRet.Insert(0, "PhoneInfoData:\r\n");
            return sRet.ToString();
        }
    }

    public class CreditCardInfoData : XRLPayload
    {
        public enum CreditCardType
        {
            Visa            = 0,
            MasterCard      = 1,
            AmEx            = 2,
            Discover        = 3,
            JCB             = 4,
            Diners          = 5,
            KLCC            = 6
        };

        public byte     CardType;
        public ushort   AccountHolderNameLength = 0;
        [WireInfo(SizeParam="AccountHolderNameLength")]
        public string   AccountHolderName;
        public ushort   AccountNumberLength = 0;
        [WireInfo(SizeParam="AccountNumberLength")]
        public string   AccountNumber;
        public ushort   CcvNumberLength = 0;
        [WireInfo(SizeParam="CcvNumberLength")]
        public string   CcvNumber;
        public DateTime ExpirationDate = DateTime.UtcNow.AddYears(2);

        // igore all length fields and any fields in XRLPayload
        public string Compare(CreditCardInfoData other, bool bUpdatePi)
        {
            StringBuilder sRet = new StringBuilder();

            // as part of the credit card payment instrument all that we can update is the accountholdername and the expirationdate
            if (!bUpdatePi && (this.CardType != other.CardType))
            {
                sRet.Append(string.Format("First.CardType = {0}, Second.CardType = {1}\r\n", this.CardType, other.CardType));
            }
            // only compare the last four digits
            if (!bUpdatePi && (this.AccountNumber.Substring(this.AccountNumber.Length - 4) != other.AccountNumber.Substring(other.AccountNumber.Length - 4)))
            {
                sRet.Append(string.Format("First.AccountNumber = {0}, Second.AccountNumber = {1}\r\n", this.AccountNumber, other.AccountNumber));
            }
            /* comment out since SCG does not support Ccv number currently
            if (this.CcvNumber != other.CcvNumber)
            {
                sRet.Append(string.Format("First.CcvNumber = {0}, Second.CcvNumber = {1}\r\n", this.CcvNumber, other.CcvNumber));
            }
            */
            if (this.AccountHolderName != other.AccountHolderName)
            {
                sRet.Append(string.Format("First.AccountHolderName = {0}, Second.AccountHolderName = {1}\r\n", this.AccountHolderName, other.AccountHolderName));
            }
            if (this.ExpirationDate.ToString("yyyy-MM") != other.ExpirationDate.ToString("yyyy-MM"))
            {
                sRet.Append(string.Format("First.ExpirationDate = {0}, Second.ExpirationDate = {1}\r\n", this.ExpirationDate, other.ExpirationDate));
            }
            if (sRet.Length > 0)
                sRet.Insert(0, "CreditCardInfoData:\r\n");
            return sRet.ToString();
        }
    }

    public class DirectDebitInfoData : XRLPayload
    {
        public ushort   AccountHolderNameLength = 0;
        [WireInfo(SizeParam="AccountHolderNameLength")]
        public string   AccountHolderName;
        public ushort   AccountNumberLength = 0;
        [WireInfo(SizeParam="AccountNumberLength")]
        public string   AccountNumber;
        public ushort   BankCodeLength;
        [WireInfo(SizeParam="BankCodeLength")]
        public string   BankCode;
        public ushort   BranchCodeLength;
        [WireInfo(SizeParam="BranchCodeLength")]
        public string   BranchCode;
        public ushort   CheckDigitsLength;
        [WireInfo(SizeParam="CheckDigitsLength")]
        public string   CheckDigits;

        // igore all length fields and any fields in XRLPayload
        public string Compare(DirectDebitInfoData other, bool bUpdatePi)
        {
            StringBuilder sRet = new StringBuilder();

            // as part of the direct debit payment instrument all that we can update is the accountholdername, bankcode and checkdigits
            if (!bUpdatePi && (this.AccountNumber != other.AccountNumber))
            {
                sRet.Append(string.Format("First.AccountNumber = {0}, Second.AccountNumber = {1}\r\n", this.AccountNumber, other.AccountNumber));
            }
            if (!bUpdatePi && (this.BranchCode != other.BranchCode))
            {
                sRet.Append(string.Format("First.BranchCode = {0}, Second.BranchCode = {1}\r\n", this.BranchCode, other.BranchCode));
            }
            if (this.AccountHolderName != other.AccountHolderName)
            {
                sRet.Append(string.Format("First.AccountHolderName = {0}, Second.AccountHolderName = {1}\r\n", this.AccountHolderName, other.AccountHolderName));
            }
            if (this.BankCode != other.BankCode)
            {
                sRet.Append(string.Format("First.BankCode = {0}, Second.BankCode = {1}\r\n", this.BankCode, other.BankCode));
            }
            if (this.CheckDigits != other.CheckDigits)
            {
                sRet.Append(string.Format("First.CheckDigits = {0}, Second.CheckDigits = {1}\r\n", this.CheckDigits, other.CheckDigits));
            }
            if (sRet.Length > 0)
                sRet.Insert(0, "DirectDebitInfoData:\r\n");
            return sRet.ToString();
        }
    }

    public class WholesaleInfoData : XRLPayload {
        public ushort AccountHolderNameLength = 0;

        [WireInfo(SizeParam = "AccountHolderNameLength")]
        public string AccountHolderName = "";

        public ushort ExternalReferenceIdLength = 0;
        [WireInfo(SizeParam = "ExternalReferenceIdLength")]
        public string ExternalReferenceId = "";

        public ushort WholesalePartnerLength = 0;
        [WireInfo(SizeParam = "WholesalePartnerLength")]
        public string WholesalePartner = "";

        public ushort EncryptedPasswordLength = 0;
        [WireInfo(SizeParam = "EncryptedPasswordLength")]
        public string EncryptedPassword = "";
        // igore all length fields and any fields in XRLPayload

        public string Compare(WholesaleInfoData other, bool bUpdatePi)
        {
            StringBuilder sRet = new StringBuilder();

            // as part of the direct debit payment instrument all that we can update is the accountholdername, bankcode and checkdigits
            if (this.AccountHolderName != other.AccountHolderName)
            {
                sRet.Append(string.Format("First.AccountHolderName = {0}, Second.AccountHolderName = {1}\r\n", this.AccountHolderName, other.AccountHolderName));
            }
            if (this.ExternalReferenceId != other.ExternalReferenceId)
            {
                sRet.Append(string.Format("First.ExternalReferenceId = {0}, Second.ExternalReferenceId = {1}\r\n", this.ExternalReferenceId, other.ExternalReferenceId));
            }
            if (this.WholesalePartnerLength != other.WholesalePartnerLength)
            {
                sRet.Append(string.Format("First.WholesalePartnerLength = {0}, Second.WholesalePartnerLength = {1}\r\n", this.WholesalePartnerLength, other.WholesalePartnerLength));
            }
            if (this.EncryptedPassword != other.EncryptedPassword)
            {
                sRet.Append(string.Format("First.EncryptedPassword = {0}, Second.EncryptedPassword = {1}\r\n", this.EncryptedPassword, other.EncryptedPassword));
            }
            if (sRet.Length > 0)
                sRet.Insert(0, "WholesaleInfoData:\r\n");
            return sRet.ToString();
        }
    }

    public class BillingAgreementDetails : XRLPayload
    {
        public ushort payerEmailLength;

        [WireInfo(SizeParam = "payerEmailLength")]
        public string payerEmail;

        public ushort billingAgreementIdLength;

        [WireInfo(SizeParam = "billingAgreementIdLength")]
        public string billingAgreementId;

        public ushort firstNameLength;

        [WireInfo(SizeParam = "firstNameLength")]
        public string firstName;

        public ushort lastNameLength;

        [WireInfo(SizeParam = "lastNameLength")]
        public string lastName;

        public ushort middleNameLength;

        [WireInfo(SizeParam = "middleNameLength")]
        public string middleName;

        public ushort payerBusinessLength;

        [WireInfo(SizeParam = "payerBusinessLength")]
        public string payerBusiness;

        public ushort payerCountryLength;

        [WireInfo(SizeParam = "payerCountryLength")]
        public string payerCountry;

        public ushort billingAgreementDescriptionLength;

        [WireInfo(SizeParam = "billingAgreementDescriptionLength")]
        public string billingAgreementDescription;
    }

    public class PayPalPayinInfoData : XRLPayload
    {
        public PayPalPayinInfoData()
        {
            billingAgreementDetails = new BillingAgreementDetails();
        }

        public BillingAgreementDetails billingAgreementDetails;


        // igore all length fields and any fields in XRLPayload
        public string Compare(PayPalPayinInfoData other, bool bUpdatePi)
        {
            StringBuilder sRet = new StringBuilder();

            if (!bUpdatePi && (this.billingAgreementDetails.payerEmail != other.billingAgreementDetails.payerEmail))
            {
                sRet.Append(string.Format("First.payerEmail = {0}, Second.payerEmail = {1}\r\n", this.billingAgreementDetails.payerEmail, other.billingAgreementDetails.payerEmail));
            }
            if (!bUpdatePi && (this.billingAgreementDetails.billingAgreementId != other.billingAgreementDetails.billingAgreementId))
            {
                sRet.Append(string.Format("First.billingAgreementId = {0}, Second.billingAgreementId = {1}\r\n", this.billingAgreementDetails.billingAgreementId, other.billingAgreementDetails.billingAgreementId));
            }
            if (this.billingAgreementDetails.firstName != other.billingAgreementDetails.firstName)
            {
                sRet.Append(string.Format("First.firstName = {0}, Second.firstName = {1}\r\n", this.billingAgreementDetails.firstName, other.billingAgreementDetails.firstName));
            }
            if (this.billingAgreementDetails.lastName != other.billingAgreementDetails.lastName)
            {
                sRet.Append(string.Format("First.lastName = {0}, Second.lastName = {1}\r\n", this.billingAgreementDetails.lastName, other.billingAgreementDetails.lastName));
            }
            if (this.billingAgreementDetails.middleName != other.billingAgreementDetails.middleName)
            {
                sRet.Append(string.Format("First.middleName = {0}, Second.middleName = {1}\r\n", this.billingAgreementDetails.middleName, other.billingAgreementDetails.middleName));
            }
            if (this.billingAgreementDetails.payerBusiness != other.billingAgreementDetails.payerBusiness)
            {
                sRet.Append(string.Format("First.payerBusiness = {0}, Second.payerBusiness = {1}\r\n", this.billingAgreementDetails.payerBusiness, other.billingAgreementDetails.payerBusiness));
            }
            if (this.billingAgreementDetails.payerCountry != other.billingAgreementDetails.payerCountry)
            {
                sRet.Append(string.Format("First.payerCountry = {0}, Second.payerCountry = {1}\r\n", this.billingAgreementDetails.payerCountry, other.billingAgreementDetails.payerCountry));
            }
            if (this.billingAgreementDetails.billingAgreementDescription != other.billingAgreementDetails.billingAgreementDescription)
            {
                sRet.Append(string.Format("First.billingAgreementDescription = {0}, Second.billingAgreementDescription = {1}\r\n", this.billingAgreementDetails.billingAgreementDescription, other.billingAgreementDetails.billingAgreementDescription));
            }

            if (sRet.Length > 0)
                sRet.Insert(0, "PayPalPayinInfoData:\r\n");
            return sRet.ToString();
        }
    }

    public class PaymentInstrumentInfo : XRLPayload
    {
        public ushort PaymentInstrumentIdLength;
        [WireInfo(SizeParam="PaymentInstrumentIdLength")]
        public string PaymentInstrumentId;
        public byte   PaymentInstrumentType;
        public byte   CreditCardType;
        public ushort AccountNumberLastFourLength;
        [WireInfo(SizeParam="AccountNumberLastFourLength")]
        public string AccountNumberLastFour;

        // igore all length fields and any fields in XRLPayload
        public string Compare(PaymentInstrumentInfo other)
        {
            StringBuilder sRet = new StringBuilder();
            if (this.PaymentInstrumentId != other.PaymentInstrumentId)
            {
                sRet.Append(string.Format("First.PaymentInstrumentId = {0}, Second.PaymentInstrumentId = {1}\r\n", this.PaymentInstrumentId, other.PaymentInstrumentId));
            }
            if (this.PaymentInstrumentType != other.PaymentInstrumentType)
            {
                sRet.Append(string.Format("First.PaymentInstrumentType = {0}, Second.PaymentInstrumentType = {1}\r\n", this.PaymentInstrumentType, other.PaymentInstrumentType));
            }
            if (this.CreditCardType != other.CreditCardType)
            {
                sRet.Append(string.Format("First.CreditCardType = {0}, Second.CreditCardType = {1}\r\n", this.CreditCardType, other.CreditCardType));
            }
            if (this.AccountNumberLastFour != other.AccountNumberLastFour)
            {
                sRet.Append(string.Format("First.AccountNumberLastFour = {0}, Second.AccountNumberLastFour = {1}\r\n", this.AccountNumberLastFour, other.AccountNumberLastFour));
            }
            if (sRet.Length > 0)
                sRet.Insert(0, "PaymentInstrumentInfo:\r\n");
            return sRet.ToString();
        }
    }

    public class PaymentInstrumentInfoEx : XRLPayload
    {
        public enum PaymentInstrumentTypeEnum
        {
            None            = 0,
            CreditCard      = 1,
            DirectDebit     = 2,
            Wholesale       = 3
        };

        public ushort              PaymentInstrumentIdLength = 0;
        [WireInfo(SizeParam="PaymentInstrumentIdLength")]
        public string              PaymentInstrumentId;
        public byte                PaymentInstrumentType = 0;
        public AddressInfoData     AddressInfo;
        public PhoneInfoData       PhoneInfo;
        public CreditCardInfoData  CreditCardInfo;
        public DirectDebitInfoData DirectDebitInfo;

        [WireInfo(MinSchemaVersion = "3.3")]
        public WholesaleInfoData wholesaleInfo;

        [WireInfo(MinSchemaVersion = "5.4")]
        public PayPalPayinInfoData PayPalPayinInfo;

        // igore all length fields and any fields in XRLPayload
        public string Compare(PaymentInstrumentInfoEx other, bool bUpdatePi)
        {
            StringBuilder sRet = new StringBuilder();
            String sComp = "";
            if (this.PaymentInstrumentId != other.PaymentInstrumentId)
            {
                sRet.Append(string.Format("First.PaymentInstrumentId = {0}, Second.PaymentInstrumentId = {1}\r\n", this.PaymentInstrumentId, other.PaymentInstrumentId));
            }
            if (this.PaymentInstrumentType != other.PaymentInstrumentType)
            {
                sRet.Append(string.Format("First.PaymentInstrumentType = {0}, Second.PaymentInstrumentType = {1}\r\n", this.PaymentInstrumentType, other.PaymentInstrumentType));
            }

            if (this.AddressInfo == null || other.AddressInfo == null)
            {
                if (!(this.AddressInfo == null && other.AddressInfo == null))
                {
                    sRet.Append("AddressInfoData: Different -  one is null.\r\n");
                }
            }
            else if ((sComp = this.AddressInfo.Compare(other.AddressInfo)).Length > 0)
            {
                sRet.Append(sComp);
            }

            if (this.PhoneInfo == null || other.PhoneInfo == null)
            {
                if (!(this.PhoneInfo == null && other.PhoneInfo == null))
                {
                    sRet.Append("PhoneInfo: Different -  one is null.\r\n");
                }
            }
            else if ((sComp = this.PhoneInfo.Compare(other.PhoneInfo)).Length > 0)
            {
                sRet.Append(sComp);
            }

            if (this.CreditCardInfo == null || other.CreditCardInfo == null)
            {
                if (!(this.CreditCardInfo == null && other.CreditCardInfo == null))
                {
                    sRet.Append("CreditCardInfo: Different -  one is null.\r\n");
                }
            }
            else if ((sComp = this.CreditCardInfo.Compare(other.CreditCardInfo, bUpdatePi)).Length > 0)
            {
                sRet.Append(sComp);
            }

            if (this.DirectDebitInfo == null || other.DirectDebitInfo == null)
            {
                if (!(this.DirectDebitInfo == null && other.DirectDebitInfo == null))
                {
                    sRet.Append("DirectDebitInfo: Different -  one is null.\r\n");
                }
            }
            else if ((sComp = this.DirectDebitInfo.Compare(other.DirectDebitInfo, bUpdatePi)).Length > 0)
            {
                sRet.Append(sComp);
            }


            if (this.PayPalPayinInfo == null || other.PayPalPayinInfo == null)
            {
                if (!(this.PayPalPayinInfo == null && other.PayPalPayinInfo == null))
                {
                    sRet.Append("PayPalPayinInfo: Different -  one is null.\r\n");
                }
            }
            else if ((sComp = this.PayPalPayinInfo.Compare(other.PayPalPayinInfo, bUpdatePi)).Length > 0)
            {
                sRet.Append(sComp);
            }


            if (sRet.Length > 0)
                sRet.Insert(0, "PaymentInstrumentInfoEx:\r\n");
            return sRet.ToString();
        }
   }

    public class CreditCardInfoDataEx : XRLPayload
    {
        public byte CardType;

        public ushort AccountHolderNameLength = 0;

        [WireInfo( SizeParam = "AccountHolderNameLength" )]
        public string AccountHolderName = "";

        public ushort AccountNumberLength = 0;

        [WireInfo( SizeParam = "AccountNumberLength" )]
        public string EncryptedAccountNumber = "";

        public ushort LastFourAccountNumberLength = 0;

        [WireInfo( SizeParam = "LastFourAccountNumberLength" )]
        public string LastFourAccountNumber = "";

        public ushort CcvNumberLength = 0;
        [WireInfo( SizeParam = "CcvNumberLength" )]
        public string EncryptedCcvNumber = "";

        public DateTime ExpirationDate = new DateTime( 2001, 11, 15 );

    }

    public class DirectDebitInfoDataEx : XRLPayload
    {
        public ushort AccountHolderNameLength = 0;

        [WireInfo( SizeParam = "AccountHolderNameLength" )]
        public string AccountHolderName = "";

        public ushort AccountNumberLength = 0;

        [WireInfo( SizeParam = "AccountNumberLength" )]
        public string EncryptedAccountNumber = "";

        public ushort LastFourAccountNumberLength = 0;

        [WireInfo( SizeParam = "LastFourAccountNumberLength" )]
        public string LastFourAccountNumber = "";

        [WireInfo( Min = 0, Max = XOn.MAX_BANK_CODE_SIZE * XOn.UTF8_MULT )]
        public ushort BankCodeLength;

        [WireInfo( SizeParam = "BankCodeLength" )]
        public string BankCode = "";

        [WireInfo( Min = 0, Max = XOn.MAX_BRANCH_CODE_SIZE * XOn.UTF8_MULT )]
        public ushort BranchCodeLength;

        [WireInfo( SizeParam = "BranchCodeLength" )]
        public string BranchCode = "";

        [WireInfo( Min = 0, Max = XOn.MAX_CHECK_DIGITS_SIZE )]
        public ushort CheckDigitsLength;

        [WireInfo( SizeParam = "CheckDigitsLength" )]
        public string CheckDigits = "";
    }
}