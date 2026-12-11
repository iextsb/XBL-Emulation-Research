using System;
using System.IO;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.core.wiredata;

[assembly: XomAreaDefinition(XomAreaName.passportTrace)]

namespace xonline.common.protocol
{
    public enum ServiceTypeEnum : uint
    {
        Unknown     = 0,
        XboxLive    = 1,
        Zune        = 2,
    }

    public enum UserAgeGroupEnum : uint
    {
        Child = 0,
        Teen = 1,
        Adult = 2,
    }

    public enum ClientTypeEnum : uint
    {
        Unknown     = 0,
        Xbox1       = 1,
        Xenon       = 2,
        Panorama    = 4,
        Web         = 8,
        ZuneDorado  = 16,
        WindowsPhone = 32,

        // Xuacs.GetSupportedCountries uses this value to retreive a static list of countries for Windows Phone
        // versions Mango and below. It is not intended for use anywhere else.
        WindowsPhoneMango = 64,
    }

    public enum KeyId : int
    {
        Ctp = 1
    }

    public class AddressInfoData : WireData
    {
        public ushort street1Length = 0;

        [WireInfo(SizeParam="street1Length")]
        public string street1 = "";

        public ushort street2Length = 0;

        [WireInfo(SizeParam="street2Length")]
        public string street2 = "";

        public ushort cityLength = 0;

        [WireInfo(SizeParam="cityLength")]
        public string city = "";

        public ushort districtLength = 0;

        [WireInfo(SizeParam="districtLength")]
        public string district = "";

        public ushort stateLength = 0;

        [WireInfo(SizeParam="stateLength")]
        public string state = "";

        public ushort postalCodeLength = 0;

        [WireInfo(SizeParam="postalCodeLength")]
        public string postalCode = "";
    }

    public class PhoneInfoData : WireData
    {
        [WireInfo(Min=0, Max=XOn.MAX_PHONE_PREFIX_SIZE)]
        public ushort phonePrefixLength;

        [WireInfo(SizeParam="phonePrefixLength")]
        public string phonePrefix = "";

        [WireInfo(Min=0, Max=XOn.MAX_PHONE_NUMBER_SIZE)]
        public ushort phoneNumberLength;

        [WireInfo(SizeParam="phoneNumberLength")]
        public string phoneNumber = "";

        [WireInfo(Min=0, Max=XOn.MAX_PHONE_EXTENSION_SIZE)]
        public ushort phoneExtensionLength;

        [WireInfo(SizeParam="phoneExtensionLength")]
        public string phoneExtension = "";
    }

    public class CreditCardInfoData : WireData
    {
        public byte     cardType;

        public ushort   accountHolderNameLength = 0;

        [WireInfo(SizeParam="accountHolderNameLength")]
        public string   accountHolderName = "";

        [WireInfo(Min=0, Max=XOn.MAX_CC_NUMBER_SIZE*XOn.UTF8_MULT)]
        public ushort   accountNumberLength = 0;

        [WireInfo(SizeParam="accountNumberLength", MaskString=true)]
        public string   accountNumber = "";

        public ushort   ccvNumberLength = 0;

        [WireInfo(SizeParam="ccvNumberLength", MaskString=true)]
        public string   ccvNumber = "";

        [WireInfo(MaskString=true)]
        public DateTime expirationDate = new DateTime(2001,11,15);
    }

    public class CreditCardInfoDataEx : WireData
    {
        public byte cardType;

        public ushort accountHolderNameLength = 0;

        [WireInfo(SizeParam = "accountHolderNameLength")]
        public string accountHolderName = "";

        public ushort accountNumberLength = 0;

        [WireInfo(SizeParam = "accountNumberLength", MaskString = true)]
        public string encryptedAccountNumber = "";

        public ushort lastFourAccountNumberLength = 0;

        [WireInfo(SizeParam = "lastFourAccountNumberLength", MaskString = true)]
        public string lastFourAccountNumber = "";

        public ushort ccvNumberLength = 0;

        [WireInfo(SizeParam = "ccvNumberLength", MaskString = true)]
        public string encryptedCcvNumber = "";

        [WireInfo(MaskString = true)]
        public DateTime expirationDate = new DateTime(2001, 11, 15);
    }

    public class DirectDebitInfoData : WireData
    {
        public ushort   accountHolderNameLength = 0;

        [WireInfo(SizeParam="accountHolderNameLength")]
        public string   accountHolderName = "";

        public ushort   accountNumberLength = 0;

        [WireInfo(SizeParam="accountNumberLength", MaskString=true)]
        public string   accountNumber = "";

        [WireInfo(Min=0, Max=XOn.MAX_BANK_CODE_SIZE*XOn.UTF8_MULT)]
        public ushort bankCodeLength;

        [WireInfo(SizeParam="bankCodeLength")]
        public string bankCode = "";

        [WireInfo(Min=0, Max=XOn.MAX_BRANCH_CODE_SIZE*XOn.UTF8_MULT)]
        public ushort branchCodeLength;

        [WireInfo(SizeParam="branchCodeLength")]
        public string branchCode = "";

        [WireInfo(Min=0, Max=XOn.MAX_CHECK_DIGITS_SIZE)]
        public ushort checkDigitsLength;

        [WireInfo(SizeParam="checkDigitsLength")]
        public string checkDigits = "";
    }

    public class DirectDebitInfoDataEx : WireData
    {
        public ushort accountHolderNameLength = 0;

        [WireInfo(SizeParam = "accountHolderNameLength")]
        public string accountHolderName = "";

        public ushort accountNumberLength = 0;

        [WireInfo(SizeParam = "accountNumberLength", MaskString = true)]
        public string encryptedAccountNumber = "";

        public ushort lastFourAccountNumberLength = 0;

        [WireInfo(SizeParam = "lastFourAccountNumberLength", MaskString = true)]
        public string lastFourAccountNumber = "";

        [WireInfo(Min = 0, Max = XOn.MAX_BANK_CODE_SIZE * XOn.UTF8_MULT)]
        public ushort bankCodeLength;

        [WireInfo(SizeParam = "bankCodeLength")]
        public string bankCode = "";

        [WireInfo(Min = 0, Max = XOn.MAX_BRANCH_CODE_SIZE * XOn.UTF8_MULT)]
        public ushort branchCodeLength;

        [WireInfo(SizeParam = "branchCodeLength")]
        public string branchCode = "";

        [WireInfo(Min = 0, Max = XOn.MAX_CHECK_DIGITS_SIZE)]
        public ushort checkDigitsLength;

        [WireInfo(SizeParam = "checkDigitsLength")]
        public string checkDigits = "";
    }

    public class WholesaleInfoData : WireData
    {
        public ushort accountHolderNameLength = 0;

        [WireInfo(SizeParam = "accountHolderNameLength")]
        public string accountHolderName = "";

        public ushort externalReferenceIdLength = 0;

        [WireInfo(SizeParam = "externalReferenceIdLength", MaskString = true)]
        public string externalReferenceId = "";

        public ushort wholesalePartnerLength = 0;

        [WireInfo(SizeParam = "wholesalePartnerLength", MaskString = true)]
        public string wholesalePartner = "";

        public ushort encryptedPasswordLength = 0;

        [WireInfo(SizeParam = "encryptedPasswordLength", MaskString = true)]
        public string encryptedPassword = "";
    }

    public class BillingAgreementDetails  : WireData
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

    public class PayPalPayinInfoData : WireData
    {
        public PayPalPayinInfoData()
        {
            billingAgreementDetails = new BillingAgreementDetails();
        }

        public BillingAgreementDetails billingAgreementDetails;
    }

    public class InicisPayinInfoData : WireData
    {
        public ushort billKeyLength;

        [WireInfo( SizeParam = "billKeyLength" )]
        public string billKey;

        public ushort buyerEmailLength;

        [WireInfo( SizeParam = "buyerEmailLength" )]
        public string buyerEmail;

        public ushort firstNameLength;

        [WireInfo( SizeParam = "firstNameLength" )]
        public string firstName;

        public ushort identifierLength;

        [WireInfo( SizeParam = "identifierLength" )]
        public string identifier;

        public ushort lastNameLength;

        [WireInfo( SizeParam = "lastNameLength" )]
        public string lastName;

        public ushort subTypeLength;

        [WireInfo( SizeParam = "subTypeLength" )]
        public string subType;
    }

    public class PassportCredentialInfoData : WireData
    {
        [WireInfo(HexString=true)]
        public Puid PassportPuid;

        public ushort PassportMemberNameLength = 0;
    
        [WireInfo(SizeParam="PassportMemberNameLength")]
        public string PassportMemberName;

        public bool IsActive;	
    }



    


    // requests that contain account creation information should
    // implement this so the common utilities can be created
    public interface ICreateAccountRequest
    {
        string FirstName { get; }
        string LastName { get; }
        string Gamertag { get; }
        string Email { get; }
        PhoneInfoData PhoneInfo { get; }
        AddressInfoData AddressInfo { get; }
        byte PaymentInstrumentType { get; }
        CreditCardInfoData CreditCardInfo { get ; }
        DirectDebitInfoData DirectDebitInfo { get; }
        WholesaleInfoData WholesaleInfo { get; }
        byte CountryId { get; }
        ushort LanguageId { get; }
        string CountryCode { get; }
        DateTime BirthDate { get; }
        ulong MachinePuid { get; }
        byte MsftOptIn { get; }
        byte PartnerOptIn { get; }
    }

    public interface ICreateAccountRequestEx
    {
        string FirstName { get; }
        string LastName { get; }
        string Gamertag { get; }
        string Email { get; }
        PhoneInfoData PhoneInfo { get; }
        AddressInfoData AddressInfo { get; }
        byte PaymentInstrumentType { get; }
        CreditCardInfoDataEx CreditCardInfo { get; }
        DirectDebitInfoDataEx DirectDebitInfo { get; }
        WholesaleInfoData WholesaleInfo { get; }
        byte CountryId { get; }
        ushort LanguageId { get; }
        string CountryCode { get; }
        DateTime BirthDate { get; }
        ulong MachinePuid { get; }
        byte MsftOptIn { get; }
        byte PartnerOptIn { get; }
    }

    public abstract class CreateUserResponse : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong userPuid = 0;
    }

    public interface ITrustedCreateAccountRequest : ICreateAccountRequest
    {
        ulong UserPassportPuid { get; }
        ulong OwnerPassportPuid { get; }
    }


    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class CreateLiveAccountRequest : XRLObject2, ICreateAccountRequest
    {
        [WireInfo(HexString=true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString=true)]
        public ulong offlineXuid = 0;

        [WireInfo(HexString=true)]
        public uint titleId = 0;

        [WireInfo(Min=0, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName = "";

        [WireInfo(Min=0, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName = "";

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag = "";

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedUserPassportPuid;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOwnerPassportPuid;

        [WireInfo(HexString=true)]
        public ulong offerId = 0;

        public ushort billingTokenLength = 0;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken = "";

        public DateTime birthdate;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public int parentalControlGroupId = 0;

        public byte msftOptIn;

        public byte partnerOptIn;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoData creditCardInfo;

        public DirectDebitInfoData directDebitInfo;

        public ushort reservedBytesLength = 0;

        [WireInfo(SizeParam="reservedBytesLength")]
        public byte[] reservedBytes;

        [WireInfo(Serialize=false)]
        public string countryCode;

        public override string Xrl
        {
            get { return "/xuacs/XeCreateLiveAccount.ashx"; }
        }

        // ICreateAccountRequest properties
        public string FirstName
        {
            get { return firstName; }
        }
        public string LastName
        {
            get { return lastName; }
        }
        public string Gamertag
        {
            get { return gamertag; }
        }
        public string Email
        {
            get { return email; }
        }
        public PhoneInfoData PhoneInfo
        {
            get { return phoneInfo; }
        }
        public AddressInfoData AddressInfo
        {
            get { return addressInfo; }
        }
        public byte PaymentInstrumentType
        {
            get { return paymentInstrumentType; }
        }
        public CreditCardInfoData CreditCardInfo
        {
            get { return creditCardInfo; }
        }
        public DirectDebitInfoData DirectDebitInfo
        {
            get { return directDebitInfo; }
        }
        public WholesaleInfoData WholesaleInfo
        {
            get { return new WholesaleInfoData(); }
        }
        public byte CountryId
        {
            get { return countryId; }
        }
        public ushort LanguageId
        {
            get { return languageId; }
        }
        public string CountryCode
        {
            get { return xonline.common.utilities.CountryDictionary.CountryCode(countryId); }
        }

        public DateTime BirthDate
        {
            get { return birthdate; }
        }
        public ulong MachinePuid
        {
            get { return machinePuid; }
        }
        public byte MsftOptIn
        {
            get { return msftOptIn; }
        }
        public byte PartnerOptIn
        {
            get { return partnerOptIn; }
        }
    }

    [WireDataEncryption(AsOfSchemaVersion = "5.4")]
    public class CreateLiveAccountRequestEx : XRLObject2, ICreateAccountRequestEx
    {
        [WireInfo(HexString = true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString = true)]
        public ulong offlineXuid = 0;

        [WireInfo(HexString = true)]
        public uint titleId = 0;

        [WireInfo(Min = 0, Max = XOn.MAX_FIRSTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam = "firstNameLength")]
        public string firstName = "";

        [WireInfo(Min = 0, Max = XOn.MAX_LASTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam = "lastNameLength")]
        public string lastName = "";

        [WireInfo(Min = 1, Max = XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam = "gamertagLength")]
        public string gamertag = "";

        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedUserPassportPuid;

        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOwnerPassportPuid;

        [WireInfo(HexString = true)]
        public ulong offerId = 0;

        public ushort billingTokenLength = 0;

        [WireInfo(SizeParam = "billingTokenLength")]
        public string billingToken = "";

        public DateTime birthdate;

        public ushort emailLength;

        [WireInfo(SizeParam = "emailLength")]
        public string email;

        [WireInfo(Min = 1, Max = XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public int parentalControlGroupId = 0;

        public byte msftOptIn;

        public byte partnerOptIn;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoDataEx creditCardInfo;

        public DirectDebitInfoDataEx directDebitInfo;

        public ushort reservedBytesLength = 0;

        [WireInfo(SizeParam = "reservedBytesLength")]
        public byte[] reservedBytes;

        [WireInfo(Serialize = false)]
        public string countryCode;

        public override string Xrl
        {
            get { return "/xuacs/XeCreateLiveAccountEx.ashx"; }
        }

        // ICreateAccountRequest properties
        public string FirstName
        {
            get { return firstName; }
        }
        public string LastName
        {
            get { return lastName; }
        }
        public string Gamertag
        {
            get { return gamertag; }
        }
        public string Email
        {
            get { return email; }
        }
        public PhoneInfoData PhoneInfo
        {
            get { return phoneInfo; }
        }
        public AddressInfoData AddressInfo
        {
            get { return addressInfo; }
        }
        public byte PaymentInstrumentType
        {
            get { return paymentInstrumentType; }
        }
        public CreditCardInfoDataEx CreditCardInfo
        {
            get { return creditCardInfo; }
        }
        public DirectDebitInfoDataEx DirectDebitInfo
        {
            get { return directDebitInfo; }
        }
        public WholesaleInfoData WholesaleInfo
        {
            get { return new WholesaleInfoData(); }
        }
        public byte CountryId
        {
            get { return countryId; }
        }
        public ushort LanguageId
        {
            get { return languageId; }
        }
        public string CountryCode
        {
            get { return xonline.common.utilities.CountryDictionary.CountryCode(countryId); }
        }

        public DateTime BirthDate
        {
            get { return birthdate; }
        }
        public ulong MachinePuid
        {
            get { return machinePuid; }
        }
        public byte MsftOptIn
        {
            get { return msftOptIn; }
        }
        public byte PartnerOptIn
        {
            get { return partnerOptIn; }
        }
    }

    public class CreateLiveAccountResponse : CreateUserResponse
    {
        [WireInfo(ArraySize = (int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] xboxKey;

        [WireInfo(ArraySize = (int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] xenonKey;
    }

    public class CreateLiveAccountExtra : XRLObject2
    {
        public bool createArgoProfile;
    }

    public class CreateLiveAccountEntryPoint : XRLObject2
    {
        public uint serviceType;
        public uint clientType;
    }


    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class CreateWholesaleAccountRequest : XRLObject2, ICreateAccountRequest {

        [WireInfo(HexString = true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString = true)]
        public ulong offlineXuid = 0;

        [WireInfo(HexString = true)]
        public uint wholesalePartnerId = 0;

        [WireInfo(Min = 1, Max = XOn.MAX_FIRSTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam = "firstNameLength")]
        public string firstName = "";

        [WireInfo(Min = 1, Max = XOn.MAX_LASTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam = "lastNameLength")]
        public string lastName = "";

        [WireInfo(Min = 1, Max = XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam = "gamertagLength")]
        public string gamertag = "";

        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedUserPassportPuid;

        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOwnerPassportPuid;

        [WireInfo(HexString = true)]
        public ulong offerId = 0;

        public DateTime birthdate;

        [WireInfo(Min = 1, Max = XOn.MAX_EMAIL_SIZE * XOn.UTF8_MULT)]
        public ushort emailLength;

        [WireInfo(SizeParam = "emailLength")]
        public string email;

        [WireInfo(Min = 1, Max = XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public int parentalControlGroupId = 0;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public WholesaleInfoData wholesaleInfo;

        public ushort reservedBytesLength = 0;

        [WireInfo(SizeParam = "reservedBytesLength")]
        public byte[] reservedBytes;

        [WireInfo(Serialize = false)]
        public string countryCode;

        [WireInfo(MinSchemaVersion = "6.1")]
        public byte msftOptIn;

        [WireInfo(MinSchemaVersion = "6.1")]
        public byte partnerOptIn;

        public override string Xrl
        {
            get { return "/xuacs/CreateWholesaleAccount.ashx"; }
        }

        // ICreateWholesaleAccountRequest properties
        public string FirstName
        {
            get { return firstName; }
        }
        public string LastName
        {
            get { return lastName; }
        }
        public string Gamertag
        {
            get { return gamertag; }
        }
        public string Email
        {
            get { return email; }
        }
        public PhoneInfoData PhoneInfo
        {
            get { return phoneInfo; }
        }
        public AddressInfoData AddressInfo
        {
            get { return addressInfo; }
        }
        public byte PaymentInstrumentType
        {
            get { return paymentInstrumentType; }
        }
        public CreditCardInfoData CreditCardInfo
        {
            get { return new CreditCardInfoData(); }
        }
        public DirectDebitInfoData DirectDebitInfo
        {
            get { return new DirectDebitInfoData(); }
        }
        public WholesaleInfoData WholesaleInfo
        {
            get { return wholesaleInfo; }
        }
        public byte CountryId
        {
            get { return countryId; }
        }
        public ushort LanguageId
        {
            get { return languageId; }
        }
        public string CountryCode
        {
            get { return xonline.common.utilities.CountryDictionary.CountryCode(countryId); }
        }
        public DateTime BirthDate
        {
            get { return birthdate; }
        }
        public ulong MachinePuid
        {
            get { return machinePuid; }
        }
        public byte MsftOptIn
        {
            get { return msftOptIn; }
        }
        public byte PartnerOptIn
        {
            get { return partnerOptIn; }
        }
    }

    public class CreateWholesaleAccountResponse : CreateUserResponse
    {
        [WireInfo(ArraySize = (int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] xboxKey;

        [WireInfo(ArraySize = (int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] xenonKey;
    }


    public class GetPaymentInstrumentsRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public ushort maxResults;

        [WireInfo(MinSchemaVersion="5.4")]
        public bool includePayPalPayin = false;

        [WireInfo(MinSchemaVersion="5.4")]
        public bool includeExpiredCreditCards = true;

        [WireInfo(MinSchemaVersion="7.1")]
        public bool includeInicisPayin = false;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeGetPaymentInstruments.ashx"; }
        }
    }

    public class PaymentInstrumentInfo : XRLObject2
    {
        public ushort paymentInstrumentIdLength = 0;

        [WireInfo(SizeParam="paymentInstrumentIdLength")]
        public string paymentInstrumentId;

        public byte paymentInstrumentType = 0;

        public byte creditCardType = 0;

        public ushort accountNumberLastFourLength = 0;

        [WireInfo(SizeParam="accountNumberLastFourLength")]
        public string accountNumberLastFour;
    }

    public class PaymentInstrumentInfoEx : XRLObject2
    {
        public ushort paymentInstrumentIdLength = 0;

        [WireInfo(SizeParam="paymentInstrumentIdLength")]
        public string paymentInstrumentId;

        public byte paymentInstrumentType = 0;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public CreditCardInfoData creditCardInfo;

        public DirectDebitInfoData directDebitInfo;

        [WireInfo(MinSchemaVersion = "3.3")]
        public WholesaleInfoData wholesaleInfo;

        [WireInfo(MinSchemaVersion = "5.4")]
        public PayPalPayinInfoData paypalPayinInfo;

        [WireInfo( MinSchemaVersion = "7.1" )]
        public InicisPayinInfoData inicisPayinInfo;
    }

    public class GetPaymentInstrumentsResponse : XRLObject2
    {
        public ushort count;

        [WireInfo(SizeParam="count")]
        public PaymentInstrumentInfoEx[] paymentInstrumentInfo;
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class CreateXboxComAccountRequest : XRLObject2, ITrustedCreateAccountRequest
    {
        [WireInfo(Min=1, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Min=1, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        [WireInfo(HexString=true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString=true)]
        public ulong userPassportPuid = 0;

        [WireInfo(HexString=true)]
        public ulong ownerPassportPuid = 0;

        public DateTime birthdate;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public byte parentalControlGroupId = 0;

        public byte msftOptIn;

        public byte partnerOptIn;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoData creditCardInfo;

        public DirectDebitInfoData directDebitInfo;

        [WireInfo(Serialize=false)]
        public string countryCode;

        public override string Xrl
        {
            get { return "/xuacs/XeCreateXboxComAccount.ashx"; }
        }

        // ICreateAccountRequest properties
        public string FirstName
        {
            get { return firstName; }
        }
        public string LastName
        {
            get { return lastName; }
        }
        public string Gamertag
        {
            get { return gamertag; }
        }
        public string Email
        {
            get { return email; }
        }
        public PhoneInfoData PhoneInfo
        {
            get { return phoneInfo; }
        }
        public AddressInfoData AddressInfo
        {
            get { return addressInfo; }
        }
        public byte PaymentInstrumentType
        {
            get { return paymentInstrumentType; }
        }
        public CreditCardInfoData CreditCardInfo
        {
            get { return creditCardInfo; }
        }
        public DirectDebitInfoData DirectDebitInfo
        {
            get { return directDebitInfo; }
        }
        public WholesaleInfoData WholesaleInfo
        {
            get { return new WholesaleInfoData(); }
        }
        public byte CountryId
        {
            get { return countryId; }
        }
        public ushort LanguageId
        {
            get { return languageId; }
        }
        public string CountryCode
        {
            get { return xonline.common.utilities.CountryDictionary.CountryCode(countryId); }
        }
        public DateTime BirthDate
        {
            get { return birthdate; }
        }
        public ulong MachinePuid
        {
            get { return machinePuid; }
        }
        public ulong UserPassportPuid
        {
            get { return userPassportPuid; }
        }
        public ulong OwnerPassportPuid
        {
            get { return ownerPassportPuid; }
        }
        public byte MsftOptIn
        {
            get { return msftOptIn; }
        }
        public byte PartnerOptIn
        {
            get { return partnerOptIn; }
        }
    }

    public class CreateXboxComAccountResponse : CreateUserResponse
    {
    }

    [WireDataEncryption(AsOfSchemaVersion = "6.1")]
    public class CreateWindowsMobileAccountRequest : XRLObject2, ITrustedCreateAccountRequest
    {
        [WireInfo(Min = 1, Max = XOn.MAX_FIRSTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam = "firstNameLength")]
        public string firstName = "";

        [WireInfo(Min = 1, Max = XOn.MAX_LASTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam = "lastNameLength")]
        public string lastName = "";

        [WireInfo(Min = 1, Max = XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam = "gamertagLength")]
        public string gamertag = "";

        [WireInfo(HexString = true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString = true)]
        public ulong userPassportPuid = 0;

        [WireInfo(HexString = true)]
        public ulong ownerPassportPuid = 0;

        public DateTime birthdate;

        public ushort emailLength = 0;

        [WireInfo(SizeParam = "emailLength")]
        public string email = "";

        [WireInfo(Min = 1, Max = XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public byte parentalControlGroupId = 0;

        public byte msftOptIn;

        public byte partnerOptIn;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoData creditCardInfo;

        public DirectDebitInfoData directDebitInfo;

        [WireInfo(Serialize = false)]
        public string countryCode;

        // ICreateAccountRequest properties
        public string FirstName
        {
            get { return firstName; }
        }
        public string LastName
        {
            get { return lastName; }
        }
        public string Gamertag
        {
            get { return gamertag; }
        }
        public string Email
        {
            get { return email; }
        }
        public PhoneInfoData PhoneInfo
        {
            get { return phoneInfo; }
        }
        public AddressInfoData AddressInfo
        {
            get { return addressInfo; }
        }
        public byte PaymentInstrumentType
        {
            get { return paymentInstrumentType; }
        }
        public CreditCardInfoData CreditCardInfo
        {
            get { return creditCardInfo; }
        }
        public DirectDebitInfoData DirectDebitInfo
        {
            get { return directDebitInfo; }
        }
        public WholesaleInfoData WholesaleInfo
        {
            get { return new WholesaleInfoData(); }
        }
        public byte CountryId
        {
            get { return countryId; }
        }
        public ushort LanguageId
        {
            get { return languageId; }
        }
        public string CountryCode
        {
            get { return xonline.common.utilities.CountryDictionary.CountryCode(countryId); }
        }
        public DateTime BirthDate
        {
            get { return birthdate; }
        }
        public ulong MachinePuid
        {
            get { return machinePuid; }
        }
        public ulong UserPassportPuid
        {
            get { return userPassportPuid; }
        }
        public ulong OwnerPassportPuid
        {
            get { return ownerPassportPuid; }
        }
        public byte MsftOptIn
        {
            get { return msftOptIn; }
        }
        public byte PartnerOptIn
        {
            get { return partnerOptIn; }
        }
        public int ParentalControlGroupId
        {
            get { return parentalControlGroupId; }
        }
    }

    public class CreateWindowsMobileAccountResponse : CreateUserResponse
    {
    }

    public class GenerateGamertagRequest : XRLObject2
    {
        [WireInfo(Min = 0, Max = XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort seedLength = 0;

        [WireInfo(SizeParam = "seedLength")]
        public string seed;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public int gamertagSuggestionType;

        public byte countryId = 103;

        public override string Xrl
        {
            get { return "/xuacs/GenerateGamertag.ashx"; }
        }
    }

    public class GenerateGamertagResponse : XRLObject2
    {
        [WireInfo(Min = 1, Max = XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam = "gamertagLength")]
        public string gamertag = "";
    }

    public class PassportGetUserDataRequest : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] sessionToken;

        public override string Xrl
        {
            get { return "/xuacs/XePassportGetUserData.ashx"; }
        }
    }

    public class PassportGetUserDataResponse : XRLObject2
    {
        [WireInfo(Min=0, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Min=0, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        public DateTime birthdate;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte countryId;

        [WireInfo(Min=0, Max=XOn.MAX_EMAIL_SIZE*XOn.UTF8_MULT)]
        public ushort emailLength = 0;

        [WireInfo(SizeParam="emailLength")]
        public string email;
    }

    public class XePassportGetMemberNameRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public override string Xrl
        {
            get { return "/xuacs/XePassportGetMemberName.ashx"; }
        }
    }

    public class XePassportGetMemberNameResponse : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort userPmnLength = 0;

        [WireInfo(SizeParam="userPmnLength")]
        public string userPmn;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort parentPmnLength = 0;

        [WireInfo(SizeParam="parentPmnLength")]
        public string parentPmn;

        [WireInfo(Min=0, Max=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN, MinSchemaVersion="3.1")]
        public ushort cidLength = 0;

        [WireInfo(SizeParam="cidLength", MinSchemaVersion="3.1")]
        public string userCid;
    }

    public class XePassportGetFriendMemberNameRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;


        [WireInfo(HexString=true)]
        public ulong friendPuid;


        public override string Xrl
        {
            get { return "/xuacs/XePassportGetFriendMemberName.ashx"; }
        }
    }

    public class XePassportGetFriendMemberNameResponse : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort friendPmnLength = 0;

        [WireInfo(SizeParam="friendPmnLength")]
        public string friendPmn;
    }

    public class XePassportGetBuddyGamertagRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort buddyPmnLength = 0;

        [WireInfo(SizeParam="buddyPmnLength")]
        public string buddyPmn;

        public override string Xrl
        {
            get { return "/xuacs/XePassportGetBuddyGamertag.ashx"; }
        }
    }

    public class XePassportGetBuddyGamertagResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong buddyPuid;

        [WireInfo(Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort buddyGamertagLength = 0;

        [WireInfo(SizeParam="buddyGamertagLength")]
        public string buddyGamertag;
    }

    public class XeABCHGetContactlistGamertagsRequest : XRLObject2WithFlags
    {
        static ushort QueryAtSignupForUsersInABCHandXBL         = 0x0001;
        static ushort QueryAtLoginForUsersInABCHandXBL          = 0x0002;

        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ushort requestFlags;

        public override string Xrl
        {
            get { return "/xuacs/XeABCHGetContactlistGamertags.ashx"; }
        }

        public bool queryAtSignupForUsersInABCHandXBL
        {
            get
            {
                return IsFlagSet(QueryAtSignupForUsersInABCHandXBL, requestFlags);
            }
            set
            {
                SetFlag(QueryAtSignupForUsersInABCHandXBL, value, ref requestFlags);
            }
        }

        public bool queryAtLoginForUsersInABCHandXBL
        {
            get
            {
                return IsFlagSet(QueryAtLoginForUsersInABCHandXBL, requestFlags);
            }
            set
            {
                SetFlag(QueryAtLoginForUsersInABCHandXBL, value, ref requestFlags);
            }
        }
    }

    public class XeABCHGetContactlistGamertagsResponse : XRLObject2
    {
        public ushort ABCHGetContactlistItemCount;

        [WireInfo(SizeParam="ABCHGetContactlistItemCount")]
        public ABCHGetContactlistItem [] items;
    }

    public class ABCHGetContactlistItem : XRLObject2WithFlags
    {
        static ushort UserInABCH            = 0x0001;
        static ushort UserInXBL             = 0x0002;

        public ABCHGetContactlistItem()
        {
            responseFlags = 0;
        }

        [WireInfo(HexString=true)]
        public ulong puid;

        [WireInfo(Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort pmnLength = 0;

        [WireInfo(SizeParam="pmnLength")]
        public string pmn;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort displayNameLength = 0;

        [WireInfo(SizeParam="displayNameLength")]
        public string displayName;

        public ushort responseFlags;

        public bool userInABCH
        {
            get
            {
                return IsFlagSet(UserInABCH, responseFlags);
            }
            set
            {
                SetFlag(UserInABCH, value, ref responseFlags);
            }
        }

        public bool userInXBL
        {
            get
            {
                return IsFlagSet(UserInXBL, responseFlags);
            }
            set
            {
                SetFlag(UserInXBL, value, ref responseFlags);
            }
        }
    }

    public class XeUserGetAgeRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong userPuid;

        [WireInfo(HexString = true)]
        public ulong machinePuid;

        [WireInfo(HexString = true)]
        public uint titleId;

        public override string Xrl
        {
            get { return "/xuacs/XeUserGetAge.ashx"; }
        }
    }

    public class XeUserGetAgeResponse : XRLObject2
    {
        public byte userAge;
    }

    public class XeUserGetAgeGroupRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong userPuid;

        [WireInfo(HexString = true)]
        public ulong machinePuid;

        [WireInfo(HexString = true)]
        public uint titleId;

        public override string Xrl
        {
            get { return "/xuacs/XeUserGetAgeGroup.ashx"; }
        }
    }

    public class XeUserGetAgeGroupResponse : XRLObject2
    {
        public uint userAgeGroup;
    }

    public class XeUpsGetProfileRequest : XRLObject2
    {
        public ulong  puid;

        public ushort attributesLength = 0;

        [WireInfo(SizeParam="attributesLength")]
        public string attributes;

        public override string Xrl
        {
            get { return "/xuacs/XeUpsGetProfile.ashx"; }
        }
    }

    public class XeUpsGetProfileResponse : XRLObject2
    {
        public ushort profileLength = 0;

        [WireInfo(SizeParam="profileLength")]
        public string profile;
    }

    public class XeUpsUpdateProfileRequest : XRLObject2
    {
        public ushort profileLength = 0;

        [WireInfo(SizeParam="profileLength")]
        public string profile;

        public override string Xrl
        {
            get { return "/xuacs/XeUpsUpdateProfile.ashx"; }
        }
    }

    public class ReadProfileSettingsRequest : XRLObject2
    {
        public override string Xrl
        {
            get { return "/xuacs/XeReadProfileSettings.ashx"; }
        }
    }

    public class ReadProfileSettingsResponse : XRLObject2
    {
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class AddPaymentInstrumentRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoData creditCardInfo;

        public DirectDebitInfoData directDebitInfo;

        public override string Xrl
        {
            get { return "/xuacs/XeAddPaymentInstrument.ashx"; }
        }
    }

    [WireDataEncryption(AsOfSchemaVersion = "5.4")]
    public class AddPaymentInstrumentRequestEx : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong userPuid;

        [WireInfo(HexString = true)]
        public ulong machinePuid;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoDataEx creditCardInfo;

        public DirectDebitInfoDataEx directDebitInfo;

        public override string Xrl
        {
            get { return "/xuacs/XeAddPaymentInstrumentEx.ashx"; }
        }
    }

    public class AddPaymentInstrumentResponse : XRLObject2
    {
        public ushort paymentInstrumentIdLength = 0;

        [WireInfo(SizeParam="paymentInstrumentIdLength")]
        public string paymentInstrumentId;
    }

    public class RemovePaymentInstrumentRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public ushort paymentInstrumentIdLength = 0;

        [WireInfo(SizeParam="paymentInstrumentIdLength")]
        public string paymentInstrumentId;

        public override string Xrl
        {
            get { return "/xuacs/XeRemovePaymentInstrument.ashx"; }
        }
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class UpdatePaymentInstrumentRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public ushort paymentInstrumentIdLength = 0;

        [WireInfo(SizeParam="paymentInstrumentIdLength")]
        public string paymentInstrumentId;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public CreditCardInfoData creditCardInfo;

        public DirectDebitInfoData directDebitInfo;

        public override string Xrl
        {
            get { return "/xuacs/XeUpdatePaymentInstrument.ashx"; }
        }
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class UpdatePaymentInstrumentRequestEx : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong userPuid;

        [WireInfo(HexString = true)]
        public ulong machinePuid;

        public ushort paymentInstrumentIdLength = 0;

        [WireInfo(SizeParam = "paymentInstrumentIdLength")]
        public string paymentInstrumentId;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public CreditCardInfoDataEx creditCardInfo;

        public DirectDebitInfoDataEx directDebitInfo;

        public override string Xrl
        {
            get { return "/xuacs/XeUpdatePaymentInstrumentEx.ashx"; }
        }
    }

    public class GetUserInfoRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(HexString=true)]
        public uint titleId;

        public override string Xrl
        {
            get { return "/xuacs/XeGetUserInfo.ashx"; }
        }
    }

    public class GetUserInfoResponse : XRLObject2
    {
        [WireInfo(Min=0, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Min=0, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        public AddressInfoData addressInfo;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public byte msftOptIn;

        public byte partnerOptIn;

        public byte age;
    }

    public class GetLinkedGamertagRequest : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPassportPuid;

        public override string Xrl
        {
            get { return "/xuacs/XeGetLinkedGamertag.ashx"; }
        }
    }

    public class GetLinkedGamertagResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class LinkXbox1AccountRequest : XRLObject2, IRecoveryRequest
    {
        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(HexString=true)]
        public uint titleId = 0;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedUserPassportPuid;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOwnerPassportPuid;

        public PhoneInfoData phoneInfo;

        [WireInfo(Min=0, Max=XOn.MAX_POSTALCODE_SIZE)]
        public ushort postalCodeLength;

        [WireInfo(SizeParam="postalCodeLength")]
        public string postalCode;

        [WireInfo(Min=1, Max=XOn.MAX_CC_NAME_SIZE)]
        public ushort cardHolderLength;

        [WireInfo(SizeParam="cardHolderLength")]
        public string cardHolder;

        [WireInfo(Min=1, Max=XOn.MAX_CC_NUMBER_SIZE)]
        public ushort cardNumberLength;

        [WireInfo(SizeParam="cardNumberLength", MaskString=true)]
        public string cardNumber;


        // IRecoveryRequest properties
        public string PostalCode
        {
            get { return postalCode; }
        }
        public string PhonePrefix
        {
            get { return phoneInfo == null ? "" : phoneInfo.phonePrefix; }
        }
        public string PhoneNumber
        {
            get { return phoneInfo == null ? "" : phoneInfo.phoneNumber; }
        }
        public string PhoneExtension
        {
            get { return phoneInfo == null ? "" : phoneInfo.phoneExtension; }
        }
        public string CardHolder
        {
            get { return cardHolder; }
        }
        public string CardNumber
        {
            get { return cardNumber; }
        }

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeLinkXbox1Account.ashx"; }
        }
    }

    public class XePassportGetEncryptedProxyParametersRequest : XRLObject2
    {
        [WireInfo(MinSchemaVersion="3.0")]
        public int serviceId = 0;

        public override string Xrl
        {
            get { return "/xuacs/XePassportGetEncryptedProxyParameters.ashx"; }
        }
    }

    public class XePassportGetEncryptedProxyParametersResponse : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_PASSPORT_LOGIN_TOKEN_REQUEST_MAX_LEN)]
        public ushort loginTokenRequestLength = 0;

        [WireInfo(SizeParam="loginTokenRequestLength")]
        public string loginTokenRequest;

        public uint publicKeyPublicExponent;

        [WireInfo(Min=XOn.XONLINE_PASSPORT_PUBLIC_KEY_MODULUS_MAX_LEN, Max=XOn.XONLINE_PASSPORT_PUBLIC_KEY_MODULUS_MAX_LEN)]
        public ushort publicKeyModulusLength;

        [WireInfo(SizeParam="publicKeyModulusLength")]
        public byte[] publicKeyModulus;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_PUBLIC_KEY_DIGEST_LEN)]
        public byte[] publicKeyDigest;
    }

    public class XePassportCreateRequest : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort passportMemberNameLength = 0;

        [WireInfo(SizeParam="passportMemberNameLength")]
        public string passportMemberName;

        [WireInfo(Min=XOn.XONLINE_PASSPORT_SECRET_QUESTION_MIN_LEN, Max=XOn.XONLINE_PASSPORT_SECRET_QUESTION_MAX_LEN)]
        public ushort secretQuestionLength = 0;

        [WireInfo(SizeParam="secretQuestionLength")]
        public string secretQuestion;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_ENCRYPTED_PASSWORD_MAX_LEN)]
        public ushort encryptedPasswordLength = 0;

        [WireInfo(SizeParam="encryptedPasswordLength")]
        public byte[] encryptedPassword;

        [WireInfo(MinSchemaVersion = "4.0")]
        public byte countryId = 0;

        [WireInfo(MinSchemaVersion = "4.0")]
        public DateTime birthdate = DateTime.FromFileTimeUtc(0);

        // Max = 1 specifies that the data is optional, no other way to declare that in wiredata
        [WireInfo(MinSchemaVersion = "7.1", Max = 1)]
        public ushort accountProofLength;

        [WireInfo(MinSchemaVersion = "7.1", SizeParam = "accountProofLength")]
        public ProofData[] accountProof;

        public override string Xrl
        {
            get { return "/xuacs/XePassportCreate.ashx"; }
        }
    }

    public class GetDependentSignedPuidRequest : XRLObject2
    {
        public PassportToken ownerSessionToken;

        public Puid targetXuid;

        public override string Xrl
        {
            get { return "/xuacs/GetDependentSignedPuid.ashx"; }
        }
    }

    public class GetDependentSignedPuidResponse : XRLObject2
    {
        public PassportToken sessionToken;
    }

    public class XePassportCreateResponse : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] sessionToken;
    }

    public class XePassportLoginRequest : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort passportMemberNameLength = 0;

        [WireInfo(SizeParam="passportMemberNameLength")]
        public string passportMemberName;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_ENCRYPTED_SESSION_KEY_MAX_LEN)]
        public ushort encryptedSessionKeyLength = 0;

        [WireInfo(SizeParam="encryptedSessionKeyLength")]
        public byte[] encryptedSessionKey;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_ENCRYPTED_PASSWORD_MAX_LEN)]
        public ushort encryptedPasswordLength = 0;

        [WireInfo(SizeParam="encryptedPasswordLength")]
        public byte[] encryptedPassword;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_LOGIN_TOKEN_REQUEST_MAX_LEN)]
        public ushort encryptedTokenRequestLength = 0;

        [WireInfo(SizeParam="encryptedTokenRequestLength")]
        public byte[] encryptedTokenRequest;

        [WireInfo(MinSchemaVersion="3.0")]
        public int serviceId = 0;

        public override string Xrl
        {
            get { return "/xuacs/XePassportLogin.ashx"; }
        }
    }

    public class XePassportLoginResponse : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] sessionToken;

        [WireInfo(Min=XOn.XONLINE_PASSPORT_LOGIN_NONCE_MIN_LEN, Max=XOn.XONLINE_PASSPORT_LOGIN_NONCE_MAX_LEN, MinSchemaVersion="3.0")]
        public ushort nonceLength;

        [WireInfo(SizeParam="nonceLength", MinSchemaVersion="3.0")]
        public byte[] nonce;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_LOGIN_CIPHER_VALUE_MAX_LEN, MinSchemaVersion="3.0")]
        public ushort cipherValueLength;

        [WireInfo(SizeParam="cipherValueLength", MinSchemaVersion="3.0")]
        public byte[] cipherValue;
    }

    public class XePassportChangePasswordRequest : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] sessionToken;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort passportMemberNameLength = 0;

        [WireInfo(SizeParam="passportMemberNameLength")]
        public string passportMemberName;

        public ushort encryptedPasswordLength = 0;

        [WireInfo(SizeParam="encryptedPasswordLength")]
        public byte[] encryptedPassword;

        public override string Xrl
        {
            get { return "/xuacs/XePassportChangePassword.ashx"; }
        }
    }

    public class XePassportGetSecretQuestionsRequest : XRLObject2
    {
        public ushort countryId;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public override string Xrl
        {
            get { return "/xuacs/XePassportGetSecretQuestions.ashx"; }
        }
    }

    public class PassportSecretQuestion : XRLObject2
    {
        [WireInfo(Min=XOn.XONLINE_PASSPORT_SECRET_QUESTION_MIN_LEN, Max=XOn.XONLINE_PASSPORT_SECRET_QUESTION_MAX_LEN)]
        public ushort secretQuestionLength;

        [WireInfo(SizeParam="secretQuestionLength")]
        public string secretQuestion;
    }

    public class XePassportGetSecretQuestionsResponse : XRLObject2
    {
        [WireInfo(Min=1, Max=XOn.XONLINE_PASSPORT_SECRET_QUESTION_MAX_COUNT)]
        public ushort secretQuestionsCount;

        [WireInfo(SizeParam="secretQuestionsCount")]
        public PassportSecretQuestion[] secretQuestions;
    }

    public class XeRecoverAccountRequest : XRLObject2
    {
        [WireInfo(MinSchemaVersion = "6.1")]
        public byte visitorSigninAccountFlag;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPuid;

        public override string Xrl
        {
            get { return "/xuacs/XeRecoverAccount.ashx"; }
        }
    }

    public class XeRecoverAccountResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong offlineXuid;

        [WireInfo(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] key;

        [WireInfo(Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        [WireInfo(Max=XOn.XONLINE_USERDOMAIN_SIZE)]
        public ushort domainLength;

        [WireInfo(SizeParam="domainLength")]
        public string domain;

        [WireInfo(Max=XOn.XONLINE_REALM_NAME_SIZE)]
        public ushort realmLength;

        [WireInfo(SizeParam="realmLength")]
        public string realm;
    }

    public class MigrateXbox1UserRequest : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedUserPassportPuid;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedParentPassportPuid;

        [WireInfo(HexString=true)]
        public ulong offlineXuid;

        public ushort userPassportMemberNameLength;

        [WireInfo(SizeParam="userPassportMemberNameLength")]
        public string userPassportMemberName;

        [WireInfo(HexString=true)]
        public uint titleId;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public ushort reservedBytesLength = 0;

        [WireInfo(SizeParam="reservedBytesLength")]
        public byte[] reservedBytes;

        public override string Xrl
        {
            get { return "/xuacs/XeMigrateXbox1User.ashx"; }
        }
    }

    public class MigrateXbox1UserResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] xenonKey;

        [WireInfo(Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        public ushort domainLength;
        [WireInfo(SizeParam="domainLength", Max=XOn.XONLINE_USERDOMAIN_SIZE)]
        public string domain;

        public ushort realmLength;
        [WireInfo(SizeParam="realmLength", Max=XOn.XONLINE_REALM_NAME_SIZE)]
        public string realm;

        public int parentalControlGroupId;

        public int cultureId;
    }

    public class XeSetAccountInfoRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong  userPuid;

        [WireInfo(HexString=true)]
        public ulong  machinePuid;

        [WireInfo(Min=0, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Min=0, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        public DateTime birthdate;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte msftOptIn;

        public byte partnerOptIn;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeSetAccountInfo.ashx"; }
        }
    }

    public class XeGetAccountInfoRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong  userPuid;

        [WireInfo(HexString=true)]
        public ulong  machinePuid;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeGetAccountInfo.ashx"; }
        }
    }

    public class XeGetAccountInfoResponse : XRLObject2
    {
        [WireInfo(Min=0, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Min=0, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        public DateTime birthdate;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public byte msftOptIn;

        public byte partnerOptIn;

        [WireInfo(MinSchemaVersion = "3.2")]
        public byte isLightweight;
    }

    public class XeUserGetAccountInfoRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public Puid userPuid;

        [WireInfo(HexString=true)]
        public Puid machinePuid;

        [WireInfo(HexString=true)]
        public TitleId titleId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeUserGetAccountInfo.ashx"; }
        }
    }

    public class XeUserGetAccountInfoResponse : XRLObject2
    {
        [WireInfo(Min=0, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Min=0, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        public AddressInfoData addressInfo;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public byte age;
    }


    public class GetUserTenureRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public Puid    userPuid;

        [WireInfo(HexString=true)]
        public TitleId titleId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/GetUserTenure.ashx"; }
        }
    }

    public class GetUserTenureResponse : XRLObject2
    {
        public int      tenureLevel;

        public int      tenureMilestone;

        public DateTime nextMilestoneDate;
    }

    public class XeGetAccountInfoFromPassportRequest : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPassportPuid;

        [WireInfo(HexString=true)]
        public ulong  machinePuid;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeGetAccountInfoFromPassport.ashx"; }
        }
    }

    public class XeGetUserTypeRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong machinePuid = 0;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeGetUserType.ashx"; }
        }
    }

    public class XeGetUserTypeResponse : XRLObject2
    {
        public byte userType;

        // the UserType property is a value within the range of the UserTypeEnum
        public byte UserType
        {
            get { return (byte)(userType & 0x7f); }
        }

        // the HasGamerProfile property is true if the high bit is set
        public bool HasGamerProfile
        {
            get { return (userType & 0x80) == 0x80; }
        }
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class MigrateXboxComUserRequest : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPassportPuid;

        [WireInfo(HexString=true)]
        public ulong offlineXuid;

        [WireInfo(HexString=true)]
        public uint titleId;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public byte countryId;

        public ushort languageId;

        [WireInfo(HexString=true)]
        public ulong offerId = 0;

        public ushort billingTokenLength = 0;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken = "";

        [WireInfo(Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoData creditCardInfo;

        public DirectDebitInfoData directDebitInfo;

        [WireInfo(Serialize=false)]
        public string countryCode;

        public override string Xrl
        {
            get { return "/xuacs/XeMigrateXboxComUser.ashx"; }
        }
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class MigrateXboxComUserRequestEx : XRLObject2
    {
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPassportPuid;

        [WireInfo(HexString = true)]
        public ulong offlineXuid;

        [WireInfo(HexString = true)]
        public uint titleId;

        [WireInfo(HexString = true)]
        public ulong machinePuid;

        public byte countryId;

        public ushort languageId;

        [WireInfo(HexString = true)]
        public ulong offerId = 0;

        public ushort billingTokenLength = 0;

        [WireInfo(SizeParam = "billingTokenLength")]
        public string billingToken = "";

        [WireInfo(Max = XOn.MAX_FIRSTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam = "firstNameLength")]
        public string firstName;

        [WireInfo(Max = XOn.MAX_LASTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam = "lastNameLength")]
        public string lastName;

        public ushort emailLength;

        [WireInfo(SizeParam = "emailLength")]
        public string email;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoDataEx creditCardInfo;

        public DirectDebitInfoDataEx directDebitInfo;

        [WireInfo(Serialize = false)]
        public string countryCode;

        public override string Xrl
        {
            get { return "/xuacs/XeMigrateXboxComUserEx.ashx"; }
        }
    }

    public class MigrateXboxComUserResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] xenonKey;

        [WireInfo(Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        public ushort domainLength;
        [WireInfo(SizeParam="domainLength", Max=XOn.XONLINE_USERDOMAIN_SIZE)]
        public string domain;

        public ushort realmLength;
        [WireInfo(SizeParam="realmLength", Max=XOn.XONLINE_REALM_NAME_SIZE)]
        public string realm;

        public int parentalControlGroupId;

        public int cultureId;
    }

    public class ChangeSubscriptionPaymentInstrumentRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public ushort serviceInstanceIdLength = 0;

        [WireInfo(SizeParam="serviceInstanceIdLength")]
        public string serviceInstanceId;

        public ushort paymentInstrumentIdLength = 0;

        [WireInfo(SizeParam="paymentInstrumentIdLength")]
        public string paymentInstrumentId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeChangeSubscriptionPaymentInstrument.ashx"; }
        }
    }

    public class VerifyBillingInfoRequest : XRLObject2, IRecoveryRequest
    {
        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        [WireInfo(Min=0, Max=XOn.MAX_PHONE_PREFIX_SIZE)]
        public ushort phonePrefixLength;

        [WireInfo(SizeParam="phonePrefixLength")]
        public string phonePrefix;

        [WireInfo(Min=0, Max=XOn.MAX_PHONE_NUMBER_SIZE)]
        public ushort phoneNumberLength;

        [WireInfo(SizeParam="phoneNumberLength")]
        public string phoneNumber;

        [WireInfo(Min=0, Max=XOn.MAX_PHONE_EXTENSION_SIZE)]
        public ushort phoneExtensionLength;

        [WireInfo(SizeParam="phoneExtensionLength")]
        public string phoneExtension;

        [WireInfo(Min=0, Max=XOn.MAX_POSTALCODE_SIZE)]
        public ushort postalCodeLength;

        [WireInfo(SizeParam="postalCodeLength")]
        public string postalCode;

        [WireInfo(Min=1, Max=XOn.MAX_CC_NAME_SIZE)]
        public ushort cardHolderLength;

        [WireInfo(SizeParam="cardHolderLength")]
        public string cardHolder;

        [WireInfo(Min=1, Max=XOn.MAX_CC_NUMBER_SIZE)]
        public ushort cardNumberLength;

        [WireInfo(SizeParam="cardNumberLength", MaskString=true)]
        public string cardNumber;


        // IRecoveryRequest properties
        public string PostalCode
        {
            get { return postalCode; }
        }
        public string PhonePrefix
        {
            get { return phonePrefix; }
        }
        public string PhoneNumber
        {
            get { return phoneNumber; }
        }
        public string PhoneExtension
        {
            get { return phoneExtension; }
        }
        public string CardHolder
        {
            get { return cardHolder; }
        }
        public string CardNumber
        {
            get { return cardNumber; }
        }

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeVerifyBillingInfo.ashx"; }
        }
    }

    public class VerifyBillingInfoResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public ushort firstNameLength;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        public ushort lastNameLength;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        public DateTime birthdate;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public byte msftOptIn;

        public byte partnerOptIn;
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class VerifyParentCreditCardRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString=true)]
        public uint titleId = 0;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedParentPassportPuid;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort parentPassportMemberNameLength = 0;

        [WireInfo(SizeParam="parentPassportMemberNameLength")]
        public string parentPassportMemberName;

        [WireInfo(Min=0, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        [WireInfo(Min=1, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName = "";

        [WireInfo(Min=1, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName = "";

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public CreditCardInfoData creditCardInfo;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeVerifyParentCreditCard.ashx"; }
        }
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class VerifyParentCreditCardRequestEx : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString = true)]
        public uint titleId = 0;

        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedParentPassportPuid;

        [WireInfo(Max = XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort parentPassportMemberNameLength = 0;

        [WireInfo(SizeParam = "parentPassportMemberNameLength")]
        public string parentPassportMemberName;

        [WireInfo(Min = 0, Max = XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        [WireInfo(Min = 1, Max = XOn.MAX_FIRSTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort firstNameLength = 0;

        [WireInfo(SizeParam = "firstNameLength")]
        public string firstName = "";

        [WireInfo(Min = 1, Max = XOn.MAX_LASTNAME_SIZE * XOn.UTF8_MULT)]
        public ushort lastNameLength = 0;

        [WireInfo(SizeParam = "lastNameLength")]
        public string lastName = "";

        public ushort emailLength;

        [WireInfo(SizeParam = "emailLength")]
        public string email;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public CreditCardInfoDataEx creditCardInfo;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeVerifyParentCreditCardEx.ashx"; }
        }
    }

    public class XeGetUserWebInfoRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public uint serviceType = (uint) ServiceTypeEnum.XboxLive;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeGetUserWebInfo.ashx"; }
        }
    }

    public class XeGetUserWebInfoResponse : XRLObject2
    {
        [WireInfo(Serialize=false)]
        public static DateTime dummyMinDate = new DateTime(1900, 1, 1);

        [WireInfo(ArraySize=XOn.PRIVILEGE_DWORD_LENGTH)]
        public uint[] userPrivileges;

        public uint tier;

        public DateTime lastWebActivity;

        public int parentalControlGroupId;

        [WireInfo(MinSchemaVersion="2.0")]
        public byte userType;

        [WireInfo(MinSchemaVersion="4.0")]
        public bool billingUnavailable;

        [WireInfo(MinSchemaVersion="4.0")]
        public bool isLightweight;

        [WireInfo(MinSchemaVersion="5.5")]
        public ushort billingAccountIdLength;

        [WireInfo(MinSchemaVersion="5.5", SizeParam="billingAccountIdLength")]
        public string billingAccountId;

        [WireInfo(MinSchemaVersion="6.1")]
        public bool isFreeGamertagChangeEligible;

        [WireInfo(MinSchemaVersion="6.6")]
        public DateTime lastMigratedDate;   

        [WireInfo(MinSchemaVersion="6.6")]
        public DateTime migrationEligibilityDate;    

        [WireInfo(MinSchemaVersion="6.6")]
        public bool isMigrationEligible;    

        [WireInfo(MinSchemaVersion="6.8")]
        public bool isParentallyControlled;    

        public override WireData ReadStream( BinaryReader binaryReader )
        {
            base.ReadStream( binaryReader );

            if( dummyMinDate == lastWebActivity )
            {
                lastWebActivity = DateTime.FromFileTimeUtc(0);
            }

            if( dummyMinDate == lastMigratedDate)
            {
                lastMigratedDate = DateTime.FromFileTimeUtc(0);
            }

            if( dummyMinDate == migrationEligibilityDate)
            {
                migrationEligibilityDate = DateTime.FromFileTimeUtc(0);
            }

            return this;
        }

        public override void WriteStream( BinaryWriter binaryWriter )
        {
            if( DateTime.MinValue == lastWebActivity )
            {
                lastWebActivity = dummyMinDate;
            }

            if( DateTime.MinValue == lastMigratedDate)
            {
                lastMigratedDate= dummyMinDate;
            }

            if( DateTime.MinValue == migrationEligibilityDate)
            {
                migrationEligibilityDate = dummyMinDate;
            }

            base.WriteStream( binaryWriter );
        }
    }

    public class XeUpdateXboxComActivityRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public uint serviceType = (uint) ServiceTypeEnum.XboxLive;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeUpdateXboxComActivity.ashx"; }
        }
    }

    public class XeReserveGamertagRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public byte countryId;

        [WireInfo(Max=64)]
        public ushort maxSuggestedNames;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength  = 0;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        public override string Xrl
        {
            get { return "/xuacs/XeReserveGamertag.ashx"; }
        }
    }

    public class XeReserveGamertagSuggestedName : XRLObject2
    {
        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort nameLength;

        [WireInfo(SizeParam="nameLength")]
        public string name;
    }

    public class XeReserveGamertagResponse : XRLObject2
    {
        public HResult hr;

        [WireInfo(Max=64)]
        public ushort nameCount;

        [WireInfo(SizeParam="nameCount")]
        public XeReserveGamertagSuggestedName[] names;
    }

    public class XeGetGamertagSuggestionsRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong machinePuid;

        public byte countryId;

        [WireInfo(Max = 64)]
        public ushort maxSuggestedNames;

        [WireInfo(Min = 0, Max = XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort seedLength = 0;

        [WireInfo(SizeParam = "seedLength")]
        public string seed;

        public override string Xrl
        {
            get { return "/xuacs/XeGetGamertagSuggestions.ashx"; }
        }
    }

    public class XeGetGamertagSuggestionsSuggestedName : WireData
    {
        [WireInfo(Min = 1, Max = XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort nameLength;

        [WireInfo(SizeParam = "nameLength")]
        public string name;
    }

    public class XeGetGamertagSuggestionsResponse : XRLObject2
    {
        [WireInfo(Max = 64)]
        public ushort nameCount;

        [WireInfo(SizeParam = "nameCount")]
        public XeGetGamertagSuggestionsSuggestedName[] names;
    }

    public class XeTroubleshootAccountRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(Max=1024)]
        public ushort reservedBytesLength;

        [WireInfo(SizeParam="reservedBytesLength")]
        public byte[] reservedBytes;

        public override string Xrl
        {
            get { return "/xuacs/XeTroubleshootAccount.ashx"; }
        }
    }

    public class XeTroubleshootAccountResponse : XRLObject2
    {
        public int newTOS;

        public int nameChangeRequired;

        public int downgraded;

        public DateTime suspendedUntil = DateTime.UtcNow;

        public ushort totalDaysSuspended;

        public DateTime voiceBannedUntil = DateTime.UtcNow;

        public ushort totalDaysVoiceBanned;

        public HResult billingHR;

        [WireInfo(MinSchemaVersion = "5.1")]
        public int userPassportInvalid;

        [WireInfo(MinSchemaVersion = "5.1")]
        public int ownerPassportInvalid;

        [WireInfo(MinSchemaVersion = "9.0")]
        public int gamertagRecycled;

        [WireInfo(Max=1024)]
        public ushort reservedBytesLength;

        [WireInfo(SizeParam="reservedBytesLength")]
        public byte[] reservedBytes;
    }

    public class XeAcknowledgeDowngradeRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userId;

        public override string Xrl
        {
            get { return "/xuacs/XeAcknowledgeDowngrade.ashx"; }
        }
    }

    public class XeAccountQueryRequest : XRLObject2
    {
        public uint requestType;

        [WireInfo(Max=2048)]
        public ushort requestBytesLength;

        [WireInfo(SizeParam="requestBytesLength")]
        public byte[] requestBytes;

        public override string Xrl
        {
            get { return "/xuacs/XeAccountQuery.ashx"; }
        }
    }

    public class XeAccountQueryResponse : XRLObject2
    {
        [WireInfo(Max=2048)]
        public ushort responseBytesLength;

        [WireInfo(SizeParam="responseBytesLength")]
        public byte[] responseBytes;
    }

    public class DisableSubscriptionRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public ushort serviceInstanceIdLength = 0;

        [WireInfo(SizeParam="serviceInstanceIdLength")]
        public string serviceInstanceId;

        public int subscriptionStatusId;

        public bool addViolation;

        public override string Xrl
        {
            get { return "/xuacs/DisableSubscription.ashx"; }
        }
    }

    public class GetNoAgeOutRequest : XRLObject2
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPassportPuid;

        public override string Xrl
        {
            get { return "/xuacs/GetNoAgeOut.ashx"; }
        }
    }

    public class GetNoAgeOutResponse : XRLObject2
    {
        public bool noAgeOut;
    }

    public class ArgoAuthenticateAccountResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong offerId;

        public int subscriptionStatusId;

        public DateTime purchaseDate;

        public DateTime endDate;

        public bool hasViolations;

        [WireInfo(HexString=true)]
        public ulong renewalOfferId;

        [WireInfo(ArraySize=XOn.PRIVILEGE_DWORD_LENGTH*4)]
        public byte[] userPrivileges;

        [WireInfo(Min=0, Max=32)]
        public ushort clientDataLength;

        [WireInfo(SizeParam="clientDataLength")]
        public byte[] clientData;
    }

    public class ArgoAuthenticateAccountRequest : XRLObject2
    {
        public ushort passportTicketLength = 0;

        [WireInfo(SizeParam="passportTicketLength")]
        public string passportTicket;

        public override string Xrl
        {
            get { return "/xuacs/ArgoAuthenticateAccount.ashx"; }
        }
    }

    public class ArgoGetAccountStatusResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public uint userBillingAccountStatus;

        [WireInfo(HexString=true)]
        public ulong offerId = 0;

        public ushort serviceInstanceIdLength = 0;

        [WireInfo(SizeParam="serviceInstanceIdLength")]
        public string serviceInstanceId;

        public int subscriptionStatusId;

        public DateTime purchaseDate;

        public DateTime endDate;

        public bool hasViolations;

        [WireInfo(HexString=true)]
        public ulong renewalOfferId = 0;
    }

    public class ArgoGetAccountStatusRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public override string Xrl
        {
            get { return "/xuacs/ArgoGetAccountStatus.ashx"; }
        }
    }

    public class ArgoTestCreateAccountResponse : XRLObject2
    {
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        [WireInfo(HexString=true)]
        public ulong xboxLivePuid;

        [WireInfo(HexString=true)]
        public ulong passportPuid;

        public ushort passportMemberNameLength;

        [WireInfo(SizeParam="passportMemberNameLength")]
        public string passportMemberName;

        public ushort passportPasswordLength;

        [WireInfo(SizeParam="passportPasswordLength")]
        public string passportPassword;

        public uint pointsBalance;
    }

    public class ArgoTestCreateAccountRequest : XRLObject2
    {
        public bool addPoints;

        public bool addSubscription;

        public override string Xrl
        {
            get { return "/xuacs/ArgoTestCreateAccount.ashx"; }
        }
    }

    public class ArgoTestCreateAccountExRequest : XRLObject2
    {
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        public byte countryId;

        public bool isChildAccount;

        public bool hasPurchaseContentPrivilege;

        public bool hasExplicitContentPrivilege;

        public bool addPoints;

        public bool addSubscription;

        public override string Xrl
        {
            get { return "/xuacs/ArgoTestCreateAccount.ashx"; }
        }
    }

    public class ArgoSignInSubscriptionInfo : XRLObject2
    {
        public ulong offerId;

        public ushort billingInstanceIdLength;

        [WireInfo(SizeParam="billingInstanceIdLength")]
        public string billingInstanceId;

        public ushort subscriptionStatusLength;

        [WireInfo(SizeParam="subscriptionStatusLength")]
        public string subscriptionStatus;

        public bool hasViolations;

        public bool hasPendingCancel;

        public ushort musicNetSkuLength;

        [WireInfo(SizeParam="musicNetSkuLength")]
        public string musicNetSku;

        public DateTime startDate;

        public DateTime endDate;
    }

    public class ArgoSignInResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public bool nameChangeRequired;

        public bool acceptedTermsOfService;

        public bool accountSuspended;

        public bool subscriptionLapsed;

        public bool billingUnavailable;

        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        public byte countryId;

        public ushort geoCountryCodeLength;

        [WireInfo(SizeParam="geoCountryCodeLength")]
        public string geoCountryCode;

        public bool parentallyControlled;

        [WireInfo(ArraySize=XOn.PRIVILEGE_DWORD_LENGTH*4)]
        public byte[] userPrivileges;

        public uint pointsBalance;

        public ArgoSignInSubscriptionInfo subInfo;
    }

    public class ArgoSignInRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        public ushort clientVersionLength = 0;

        [WireInfo(SizeParam="clientVersionLength")]
        public string clientVersion;

        public override string Xrl
        {
            get { return "/xuacs/ArgoSignIn.ashx"; }
        }
    }

    public class AcceptTermsOfServiceRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid = 0;

        [WireInfo(HexString=true)]
        public ulong machinePuid = 0;

        public uint titleId = 0;

        public uint serviceType = 0;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/AcceptTermsOfService.ashx"; }
        }
    }

    public class SwitchUserPassportRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid = 0;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(HexString=true)]
        public uint titleId;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOldUserPassportPuid;

        public ushort oldUserPassportMemberNameLength;

        [WireInfo(SizeParam="oldUserPassportMemberNameLength")]
        public string oldUserPassportMemberName;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedNewUserPassportPuid;

        public ushort newUserPassportMemberNameLength;

        [WireInfo(SizeParam="newUserPassportMemberNameLength")]
        public string newUserPassportMemberName;

        public bool transferBalance;

        public ushort reservedBytesLength = 0;

        [WireInfo(SizeParam="reservedBytesLength")]
        public byte[] reservedBytes;

        public override string Xrl
        {
            get { return "/xuacs/XeSwitchUserPassport.ashx"; }
        }
    }

    public class XeReplaceOwnerPassportRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid = 0;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(HexString=true)]
        public uint titleId;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedNewOwnerPassportPuid;

        public override string Xrl
        {
            get { return "/xuacs/XeReplaceOwnerPassport.ashx"; }
        }
    }

    public class SwitchOwnerPassportRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public Puid userPuid;

        [WireInfo(HexString = true)]
        public Puid machinePuid;

        [WireInfo(HexString = true)]
        public uint titleId;

        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOldOwnerPassportPuid;

        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedNewOwnerPassportPuid;

        public override string Xrl
        {
            get { return "/xuacs/SwitchOwnerPassport.ashx"; }
        }
    }

    public class SwitchUserCountryRequest : XRLObject2
    {
        public Guid trackingGuid;

        [WireInfo(HexString = true)]
        public Puid userPuid;

        public AddressInfoData addressInfo;

        public byte countryId;

        public int cultureId;

        public override string Xrl
        {
            get { return "/xuacs/SwitchUserCountry.ashx"; }
        }
    }

    public class SwitchUserDateOfBirthRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public Puid userPuid;

        public DateTime newDateOfBirth;

        public override string Xrl
        {
            get { return "/xuacs/SwitchUserDateOfBirth.ashx"; }
        }
    }

    public class XeReplaceUserPassportRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid = 0;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        [WireInfo(HexString=true)]
        public uint titleId;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedNewUserPassportPuid;

        public ushort newUserPassportMemberNameLength;

        [WireInfo(SizeParam="newUserPassportMemberNameLength")]
        public string newUserPassportMemberName;

        public bool transferBalance;

        public override string Xrl
        {
            get { return "/xuacs/XeReplaceUserPassport.ashx"; }
        }
    }

    public class XePassportGetPuidFromMemberNameRequest : XRLObject2
    {
        public ushort memberNameLength;

        [WireInfo(SizeParam="memberNameLength")]
        public string memberName;

        public override string Xrl
        {
            get { return "/xuacs/XePassportGetPuidFromMemberName.ashx"; }
        }
    }

    public class XePassportGetPuidFromMemberNameResponse : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong passportPuid;
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class GraduateUserRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString = true)]
        public ulong userPuid;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoData creditCardInfo;

        public DirectDebitInfoData directDebitInfo;
    }

    [WireDataEncryption(AsOfSchemaVersion = "5.4")]
    public class GraduateUserRequestEx : XRLObject2
    {
        [WireInfo(HexString = true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString = true)]
        public ulong userPuid;

        public AddressInfoData addressInfo;

        public PhoneInfoData phoneInfo;

        public byte paymentInstrumentType = 0;

        public CreditCardInfoDataEx creditCardInfo;

        public DirectDebitInfoDataEx directDebitInfo;
    }

    [WireDataEncryption(AsOfSchemaVersion="6.2")]
    public class CreateUserRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong machinePuid = 0;

        [WireInfo(HexString=true)]
        public ulong offlineXuid = 0;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag = "";

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedUserPassportPuid;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOwnerPassportPuid;

        public DateTime birthdate;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte countryId;

        public bool msftOptIn;

        public bool partnerOptIn;
    }

    [WireDataEncryption(AsOfSchemaVersion = "6.8")]
    public class CreateBulkUserRequest : CreateUserRequest
    {
        public ushort emailLength;

        [WireInfo(SizeParam = "emailLength")]
        public string email;

        public bool isFreeGamertagChangeEligible = false;

        public override string Xrl
        {
            get { return "/xuacs/CreateBulkUser.ashx"; }
        }
    }

    public class CreateBulkUserResponse : CreateUserResponse
    {
        [WireInfo(ArraySize = (int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] xenonKey;
    }

    [WireDataEncryption(AsOfSchemaVersion="6.2")]
    public class CreateUserAndBillableAccountRequest : CreateUserRequest
    {
        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        public bool isFreeGamertagChangeEligible = false;

        [WireInfo(MinSchemaVersion = "6.7")]
        public ushort notificationFlags = 0;

        public override string Xrl
        {
            get { return "/xuacs/CreateUserAndBillableAccount.ashx"; }
        }
    }

    public class CreateUserAndBillableAccountResponse : CreateUserResponse
    {
        [WireInfo(ArraySize = (int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] xenonKey;
    }

    [WireDataEncryption(AsOfSchemaVersion="6.2")]
    public class PassportCreateGeneratedRequest : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_PASSPORT_ENCRYPTED_SESSION_KEY_MAX_LEN)]
        public ushort sessionKeyLength = 0;

        [WireInfo(SizeParam="sessionKeyLength")]
        public byte[] sessionKey;

        [WireInfo(Max=XOn.XONLINE_PASSPORT_ENCRYPTED_SESSION_KEY_MAX_LEN)]
        public ushort sessionIVLength = 0;

        [WireInfo(SizeParam="sessionIVLength")]
        public byte[] sessionIV;

        [WireInfo(HexString = true)]
        public Puid machinePuid = 0;

        [WireInfo(Min=0, Max=XOn.XONLINE_NAME_MAX_SIZE, MinSchemaVersion = "6.7")]
        public ushort seedLength = 0;

        [WireInfo(SizeParam="seedLength", MinSchemaVersion = "6.7")]
        public string seed = "";

        [WireInfo(Max=XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN, MinSchemaVersion="6.7")]
        public ushort ownerPassportMemberNameLength = 0;

        [WireInfo(SizeParam="ownerPassportMemberNameLength", MinSchemaVersion="6.7")]
        public string ownerPassportMemberName;

        public DateTime birthdate;

        public byte countryId;

        public override string Xrl
        {
            get { return "/xuacs/PassportCreateGenerated.ashx"; }
        }
    }

    public class PassportCreateGeneratedResponse : XRLObject2
    {
        [WireInfo(Min = 1, Max = XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort memberNameLength = 0;

        [WireInfo(SizeParam = "memberNameLength")]
        public string memberName = "";

        [WireInfo(Max=XOn.XONLINE_PASSPORT_ENCRYPTED_PASSWORD_MAX_LEN)]
        public ushort encryptedPasswordLength = 0;

        [WireInfo(SizeParam="encryptedPasswordLength")]
        public byte[] encryptedPassword;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] sessionToken;
    }


    public class XeGetPassportCredentialListByNameRequest : XRLObject2
    {
        public ushort memberNameLength;

        [WireInfo(SizeParam="memberNameLength")]
        public string memberName;
    
        public override string Xrl
        {
            get { return "/xuacs/XeGetPassportCredentialListByName.ashx"; }
        }
    }



    public class XeGetPassportCredentialListByNameResponse : XRLObject2
    {
        public ushort passportCredentialCount;
    
        [WireInfo(SizeParam="passportCredentialCount")]
        public PassportCredentialInfoData [] credentials;                    

    }

    public class GetKeyRequest : XRLObject2
    {
        public ushort keyId = 0;

        public override string Xrl
        {
            get { return "/xuacs/GetKey.ashx"; }
        }
    }

    public class GetKeyResponse : XRLObject2
    {
        public ushort publicKeyLength = 0;

        [WireInfo(SizeParam = "publicKeyLength")]
        public string publicKey;
    }
}
