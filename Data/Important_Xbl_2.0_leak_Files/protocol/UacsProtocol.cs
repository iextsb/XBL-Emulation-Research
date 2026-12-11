using System;

using xonline.common.service;
using xonline.core.wiredata;

namespace xonline.common.protocol
{
    public class AcceptTermsOfUseRequest : XRLObject2
    {
        public ulong userPuid = 0;

        public ulong machinePuid = 0;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/AcceptTou.ashx"; }
        }
    }


    public class ChangeGamertagRequest : XRLObject2
    {
        public ulong machinePuid     = 0;

        public ulong userPuid        = 0;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength = 0;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag       = "";

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/ChangeGamertag.ashx"; }
        }
    }

    public class ChangeGamertagResponse : XRLObject2
    {
        [WireInfo(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] key  = null;    // new key
    }


    public class ClearSubscriptionsRequest : XRLObject2
    {
        public ulong machinePuid = 0;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/ClearSubscriptions.ashx"; }
        }
    }

    public class EnumerateEligibleRequest : XRLObject2
    {
        public ulong       userPuid;

        public uint        titleId;

        public uint        clientBufferSize;

        public uint        rating;

        public DateTime    lastChangedDate = DateTime.Now;

        public uint        offeringType;

        public uint        bitFilter;

        public uint        descriptionIndex;

        public ushort      startingIndex;

        public ushort      maxResults;

        [WireInfo(Min=XOn.XONLINE_LANGUAGE_MIN, Max=XOn.XONLINE_LANGUAGE_MAX)]
        public ushort      languageId;

        public ushort      voucherLength;

        [WireInfo(SizeParam="voucherLength")]
        public string      voucher;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/EnumerateEligible.ashx"; }
        }
    }

    public class GetANIDRequest : XRLObject2
    {
        public ulong userXuid;

        public override string Xrl
        {
            get { return "/xuacs/XeGetANID.ashx"; }
        }
    }

    public class GetANIDResponse : XRLObject2
    {
        public ushort AnidLength;

        [WireInfo(SizeParam = "AnidLength")]
        public string userAnid;

        public HResult anidHr;
    }

    public class GetPaymentInfoRequest : XRLObject2
    {
        public ulong userPuid;

        [WireInfo(ArraySize = XOn.ACCOUNT_PIN_LENGTH, MaskString=true)]
        public byte[] accountPin;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/GetPaymentInfo.ashx"; }
        }
    }

    public class GetPaymentInfoResponse : XRLObject2
    {
        public byte countryId;

        public byte cardTypeId;

        [WireInfo(MaskString=true)]
        public DateTime cardExpiration;

        public byte msSpam;

        public byte partnerSpam;

        public ushort firstNameLength;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        public ushort lastNameLength;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        public ushort street1Length;

        [WireInfo(SizeParam="street1Length")]
        public string street1;

        public ushort street2Length;

        [WireInfo(SizeParam="street2Length")]
        public string street2;

        public ushort districtLength;

        [WireInfo(SizeParam="districtLength")]
        public string district;

        public ushort cityLength;

        [WireInfo(SizeParam="cityLength")]
        public string city;

        public ushort stateLength;

        [WireInfo(SizeParam="stateLength")]
        public string state;

        public ushort postalCodeLength;

        [WireInfo(SizeParam="postalCodeLength")]
        public string postalCode;

        public ushort phonePrefixLength;

        [WireInfo(SizeParam="phonePrefixLength")]
        public string phonePrefix;

        public ushort phoneNumberLength;

        [WireInfo(SizeParam="phoneNumberLength")]
        public string phoneNumber;

        public ushort phoneExtensionLength;

        [WireInfo(SizeParam="phoneExtensionLength")]
        public string phoneExtension;

        public ushort cardHolderLength;

        [WireInfo(SizeParam="cardHolderLength")]
        public string cardHolder;

        public ushort cardNumberLength;

        [WireInfo(SizeParam="cardNumberLength", MaskString=true)]
        public string cardNumber;

        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        public ushort bankCodeLength;

        [WireInfo(SizeParam="bankCodeLength")]
        public string bankCode;

        public ushort branchCodeLength;

        [WireInfo(SizeParam="branchCodeLength")]
        public string branchCode;

        public ushort checkDigitsLength;

        [WireInfo(SizeParam="checkDigitsLength", MaskString=true)]
        public string checkDigits;
    }

    public class GetPostalCodeRequest : XRLObject2
    {
        public byte countryId = 0;

        public ushort postalCodeLength = 0;

        [WireInfo(SizeParam="postalCodeLength")]
        public string postalCode = String.Empty;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/GetPostalCode.ashx"; }
        }
    }

    public class GetPostalCodeResponse : XRLObject2
    {
        public byte matchCount;

        [WireInfo(SizeParam="matchCount")]
        public PostalCodeMatch[] match;
    }

    public class PostalCodeMatch : WireData
    {
        public ushort postalCodeLength = 0;

        [WireInfo(SizeParam="postalCodeLength")]
        public string postalCode = String.Empty;

        public ushort provinceLength = 0;

        [WireInfo(SizeParam="provinceLength")]
        public string province = String.Empty;

        public ushort cityLength = 0;

        [WireInfo(SizeParam="cityLength")]
        public string city = String.Empty;

        public ushort streetLength = 0;

        [WireInfo(SizeParam="streetLength")]
        public string street = String.Empty;
    }

    [WireDataEncryption(AsOfSchemaVersion = "5.4")]
    public class CreateAccountRequest : XRLObject2, ICreateAccountRequest
    {
        public ulong machinePuid;

        public uint titleId;

        public DateTime birthdate;

        public byte msSpam;

        public byte partnerSpam;

        public byte countryId;

        [WireInfo(Min=1, Max=XOn.MAX_DASH_LANG_ID)]
        public ushort languageId;

        public byte cardTypeId;

        [WireInfo(MaskString=true)]
        public DateTime cardExpiration;

        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort gamertagLength;

        [WireInfo(SizeParam="gamertagLength")]
        public string gamertag;

        [WireInfo(Min=1, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Min=1, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        [WireInfo(Min=1, Max=XOn.MAX_STREET_SIZE*XOn.UTF8_MULT)]
        public ushort street1Length;

        [WireInfo(SizeParam="street1Length")]
        public string street1;

        [WireInfo(Min=0, Max=XOn.MAX_STREET_SIZE*XOn.UTF8_MULT)]
        public ushort street2Length;

        [WireInfo(SizeParam="street2Length")]
        public string street2;

        [WireInfo(Min=0, Max=XOn.MAX_DISTRICT_SIZE*XOn.UTF8_MULT)]
        public ushort districtLength;

        [WireInfo(SizeParam="districtLength")]
        public string district;

        [WireInfo(Min=1, Max=XOn.MAX_CITY_SIZE*XOn.UTF8_MULT)]
        public ushort cityLength;

        [WireInfo(SizeParam="cityLength")]
        public string city;

        [WireInfo(Min=0, Max=XOn.MAX_STATE_SIZE*XOn.UTF8_MULT)]
        public ushort stateLength;

        [WireInfo(SizeParam="stateLength")]
        public string state;

        [WireInfo(Min=0, Max=XOn.MAX_POSTALCODE_SIZE*XOn.UTF8_MULT)]
        public ushort postalCodeLength;

        [WireInfo(SizeParam="postalCodeLength")]
        public string postalCode;

        [WireInfo(Min=1, Max=XOn.MAX_PHONE_PREFIX_SIZE*XOn.UTF8_MULT)]
        public ushort phonePrefixLength;

        [WireInfo(SizeParam="phonePrefixLength")]
        public string phonePrefix;

        [WireInfo(Min=1, Max=XOn.MAX_PHONE_NUMBER_SIZE*XOn.UTF8_MULT)]
        public ushort phoneNumberLength;

        [WireInfo(SizeParam="phoneNumberLength")]
        public string phoneNumber;

        [WireInfo(Min=0, Max=XOn.MAX_PHONE_EXTENSION_SIZE*XOn.UTF8_MULT)]
        public ushort phoneExtensionLength;

        [WireInfo(SizeParam="phoneExtensionLength")]
        public string phoneExtension;

        [WireInfo(Min=1, Max=XOn.MAX_CC_NAME_SIZE*XOn.UTF8_MULT)]
        public ushort cardHolderLength;

        [WireInfo(SizeParam="cardHolderLength")]
        public string cardHolder;

        [WireInfo(Min=1, Max=XOn.MAX_CC_NUMBER_SIZE*XOn.UTF8_MULT)]
        public ushort cardNumberLength;

        [WireInfo(SizeParam="cardNumberLength", MaskString=true)]
        public string cardNumber;

        [WireInfo(Min=1, Max=XOn.MAX_EMAIL_SIZE)]
        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        [WireInfo(Min=0, Max=XOn.MAX_BANK_CODE_SIZE*XOn.UTF8_MULT)]
        public ushort bankCodeLength;

        [WireInfo(SizeParam="bankCodeLength")]
        public string bankCode;

        [WireInfo(Min=0, Max=XOn.MAX_BRANCH_CODE_SIZE*XOn.UTF8_MULT)]
        public ushort branchCodeLength;

        [WireInfo(SizeParam="branchCodeLength")]
        public string branchCode;

        [WireInfo(Min=0, Max=XOn.MAX_CHECK_DIGITS_SIZE)]
        public ushort checkDigitsLength;

        [WireInfo(SizeParam="checkDigitsLength", MaskString=true)]
        public string checkDigits;

        [WireInfo(Min=0, Max=XOn.ACTIVATION_CODE_LENGTH)]
        public ushort activationCodeLength;

        [WireInfo(SizeParam="activationCodeLength")]
        public string activationCode;

        [WireInfo(Serialize=false)]
        public string countryCode;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/CreateOwnerAcct.ashx"; }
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
            get
            {
                PhoneInfoData pi = new PhoneInfoData();
                pi.phonePrefix = phonePrefix;
                pi.phoneNumber = phoneNumber;
                pi.phoneExtension = phoneExtension;
                return pi;
            }
        }
        public AddressInfoData AddressInfo
        {
            get
            {
                AddressInfoData ai = new AddressInfoData();
                ai.street1 = street1;
                ai.street2 = street2;
                ai.city = city;
                ai.district = district;
                ai.state = state;
                ai.postalCode = postalCode;
                return ai;
            }
        }
        public byte PaymentInstrumentType
        {
            get { return (byte) 1; }
        }
        public CreditCardInfoData CreditCardInfo
        {
            get
            {
                CreditCardInfoData cci = new CreditCardInfoData();
                cci.accountHolderName = cardHolder;
                cci.accountNumber = cardNumber;
                cci.cardType = cardTypeId;
                cci.expirationDate = cardExpiration;
                return cci;
            }
        }
        public DirectDebitInfoData DirectDebitInfo
        {
            get { return new DirectDebitInfoData(); }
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
            get { return msSpam; }
        }
        public byte PartnerOptIn
        {
            get { return partnerSpam; }
        }
    }

    public class CreateAccountResponse : XRLObject2
    {
        public ulong puid;

        [WireInfo(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] key;

        [WireInfo(ArraySize=(int)XOn.XONLINE_USERDOMAIN_SIZE)]
        public string domain;

        [WireInfo(ArraySize=(int)XOn.XONLINE_REALM_NAME_SIZE)]
        public string realm;
    }

    public class GetSubscriptionInfoRequest : XRLObject2
    {
        public ulong userPuid;

        public override string Xrl
        {
            get { return "/xuacs/GetSubscriptionInfo.ashx"; }
        }
    }

    public class GetSubscriptionInfoResponse : XRLObject2
    {
        public byte subscriptionLengthInMonths;

        public uint paymentTypeId;
    }

    public class GetSubscriptionStatusRequest : XRLObject2
    {
        public ulong userPuid;

        public ulong machinePuid;

        public uint  titleId;

        public uint  serviceId;

        public uint  languageId;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/GetSubscriptionStatus.ashx"; }
        }
    }

    public class GetSubscriptionStatusResponse : XRLObject2
    {
        public ulong currentOfferId;

        public byte  currentOfferStatus;

        public byte  anniversaryDate;

        public DateTime startDate;

        public DateTime endDate;

        public uint  renewalGracePeriod;

        public byte  renewalStatus;

        public ulong renewalOfferId;

        //
        // + Details object for current offer
        //
        public GetSubscriptionStatusDetailsData currentOfferDetails;

        //
        // + Details object for renewal offer if applicable
        //

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/GetSubscriptionStatus.ashx"; }
        }
    }

    public class GetSubscriptionStatusDetailsData : XRLObject2
    {
        public uint   wholePart;

        public byte   fractionalPart;

        public byte   currencyFormat;

        [WireInfo(ArraySize=3)]
        public string ISOCode;

        public uint   offeringDetails;
    }

    // requests that contain account recovery type information should
    // implement this so the common comparison routine can be used.
    public interface IRecoveryRequest
    {
        string PostalCode { get; }
        string PhonePrefix { get; }
        string PhoneNumber { get; }
        string PhoneExtension { get; }
        string CardHolder { get; }
        string CardNumber { get; }
    }

    [WireDataEncryption(AsOfSchemaVersion="5.4")]
    public class LinkWebAccountRequest : XRLObject2, IRecoveryRequest
    {
        [WireInfo(Min=1)]
        public uint credentialType;

        [WireInfo(Min=1, Max=128)] // TODO: fix the max value
        public ushort webIdLen;

        [WireInfo(SizeParam="webIdLen")]
        public byte[] webId;

        public byte webIdIsOwner;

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
            get { return "/xuacs/LinkWebAccount.ashx"; }
        }
    }

    public class LinkWebAccountResponse : XRLObject2
    {
        public ulong userPuid;

        public ulong ownerPuid;

        public ulong oldUserWebPuid;

        public ulong oldOwnerWebPuid;
    }

    public class RenewSubscriptionRequest : XRLObject2
    {
        public ulong    userPuid;

        public ulong    machinePuid;

        public uint     titleId;

        public ulong    offerId;

        [WireInfo(Min=0, Max=XOn.ACTIVATION_CODE_LENGTH)]
        public ushort   voucherLength;

        [WireInfo(SizeParam="voucherLength")]
        public string   voucher;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/RenewSubscription.ashx"; }
        }
    }

    public class ReserveNameRequest : XRLObject2
    {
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
            get { return "/xuacs/ReserveName.ashx"; }
        }
    }

    public class ReserveNameSuggestedName : XRLObject2
    {
        [WireInfo(Min=1, Max=XOn.XONLINE_NAME_MAX_SIZE)]
        public ushort nameLength;

        [WireInfo(SizeParam="nameLength")]
        public string name;
    }

    public class ReserveNameResponse : XRLObject2
    {
        [WireInfo(Max=64)]
        public ushort nameCount;

        [WireInfo(SizeParam="nameCount")]
        public ReserveNameSuggestedName[] names;
    }

    [WireDataEncryption(AsOfSchemaVersion = "5.4")]
    public class RestoreAccountRequest : XRLObject2, IRecoveryRequest
    {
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
            get { return "/xuacs/RestoreAccount.ashx"; }
        }
    }

    public class RestoreAccountResponse : XRLObject2
    {
        public ulong userPuid;

        [WireInfo(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] key;

        [WireInfo(ArraySize=(int)XOn.XONLINE_USERDOMAIN_SIZE)]
        public string domain;

        [WireInfo(ArraySize=(int)XOn.XONLINE_REALM_NAME_SIZE)]
        public string realm;
    }

    [WireDataEncryption(AsOfSchemaVersion = "5.4")]
    public class SetPaymentInfoRequest : XRLObject2
    {
        public ulong userPuid;

        [WireInfo(ArraySize=XOn.ACCOUNT_PIN_LENGTH, MaskString=true)]
        public byte[] accountPin;

        public byte countryId;

        public byte cardTypeId;

        [WireInfo(MaskString=true)]
        public DateTime cardExpiration;

        public byte msSpam;

        public byte partnerSpam;

        [WireInfo(Min=1, Max=XOn.MAX_FIRSTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort firstNameLength;

        [WireInfo(SizeParam="firstNameLength")]
        public string firstName;

        [WireInfo(Min=1, Max=XOn.MAX_LASTNAME_SIZE*XOn.UTF8_MULT)]
        public ushort lastNameLength;

        [WireInfo(SizeParam="lastNameLength")]
        public string lastName;

        [WireInfo(Min=1, Max=XOn.MAX_STREET_SIZE*XOn.UTF8_MULT)]
        public ushort street1Length;

        [WireInfo(SizeParam="street1Length")]
        public string street1;

        [WireInfo(Min=0, Max=XOn.MAX_STREET_SIZE*XOn.UTF8_MULT)]
        public ushort street2Length;

        [WireInfo(SizeParam="street2Length")]
        public string street2;

        [WireInfo(Min=0, Max=XOn.MAX_DISTRICT_SIZE*XOn.UTF8_MULT)]
        public ushort districtLength;

        [WireInfo(SizeParam="districtLength")]
        public string district;

        [WireInfo(Min=1, Max=XOn.MAX_CITY_SIZE*XOn.UTF8_MULT)]
        public ushort cityLength;

        [WireInfo(SizeParam="cityLength")]
        public string city;

        [WireInfo(Min=0, Max=XOn.MAX_STATE_SIZE*XOn.UTF8_MULT)]
        public ushort stateLength;

        [WireInfo(SizeParam="stateLength")]
        public string state;

        [WireInfo(Min=0, Max=XOn.MAX_POSTALCODE_SIZE*XOn.UTF8_MULT)]
        public ushort postalCodeLength;

        [WireInfo(SizeParam="postalCodeLength")]
        public string postalCode;

        [WireInfo(Min=1, Max=XOn.MAX_PHONE_PREFIX_SIZE*XOn.UTF8_MULT)]
        public ushort phonePrefixLength;

        [WireInfo(SizeParam="phonePrefixLength")]
        public string phonePrefix;

        [WireInfo(Min=1, Max=XOn.MAX_PHONE_NUMBER_SIZE*XOn.UTF8_MULT)]
        public ushort phoneNumberLength;

        [WireInfo(SizeParam="phoneNumberLength")]
        public string phoneNumber;

        [WireInfo(Min=0, Max=XOn.MAX_PHONE_EXTENSION_SIZE*XOn.UTF8_MULT)]
        public ushort phoneExtensionLength;

        [WireInfo(SizeParam="phoneExtensionLength")]
        public string phoneExtension;

        [WireInfo(Min=1, Max=XOn.MAX_CC_NAME_SIZE*XOn.UTF8_MULT)]
        public ushort cardHolderLength;

        [WireInfo(SizeParam="cardHolderLength")]
        public string cardHolder;

        [WireInfo(Min=1, Max=XOn.MAX_CC_NUMBER_SIZE*XOn.UTF8_MULT)]
        public ushort cardNumberLength;

        [WireInfo(SizeParam="cardNumberLength", MaskString=true)]
        public string cardNumber;

        [WireInfo(Min=1, Max=XOn.MAX_EMAIL_SIZE)]
        public ushort emailLength;

        [WireInfo(SizeParam="emailLength")]
        public string email;

        [WireInfo(Min=0, Max=XOn.MAX_BANK_CODE_SIZE*XOn.UTF8_MULT)]
        public ushort bankCodeLength;

        [WireInfo(SizeParam="bankCodeLength")]
        public string bankCode;

        [WireInfo(Min=0, Max=XOn.MAX_BRANCH_CODE_SIZE*XOn.UTF8_MULT)]
        public ushort branchCodeLength;

        [WireInfo(SizeParam="branchCodeLength")]
        public string branchCode;

        [WireInfo(Min=0, Max=XOn.MAX_CHECK_DIGITS_SIZE)]
        public ushort checkDigitsLength;

        [WireInfo(SizeParam="checkDigitsLength", MaskString=true)]
        public string checkDigits;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/SetPaymentInfo.ashx"; }
        }
    }

    public class SetUserAccountStatusRequest : XRLObject2
    {
        public ulong puid           = 0;

        public int newTermsOfService = 0;

        public int forceNameChangeRequired = 0;

        public DateTime suspendedUntil = DateTime.Now;

        public ushort totalDaysSuspended = 0;

        public DateTime voiceBannedUntil = DateTime.Now;

        public ushort totalDaysVoiceBanned = 0;

        public uint billingAccountStatus = 0;

        public uint resetPassword = 0;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/SetUserAccountStatus.ashx"; }
        }
    }

    public class TroubleshootAccountRequest : XRLObject2
    {
        public ulong userPuid;

        public ulong machinePuid;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/TroubleshootAccount.ashx"; }
        }
    }

    public class TroubleshootAccountResponse : XRLObject2
    {
        public int newTOS;

        public int nameChangeRequired;

        public DateTime suspendedUntil = DateTime.UtcNow;

        public ushort totalDaysSuspended;

        public DateTime voiceBannedUntil = DateTime.UtcNow;

        public ushort totalDaysVoiceBanned;

        public HResult billingHR;
    }

    public class VerifyBillingPinRequest : XRLObject2
    {
        public ulong  userPuid;

        [WireInfo(ArraySize=XOn.ACCOUNT_PIN_LENGTH, MaskString=true)]
        public byte[] accountPin;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/VerifyBillingPIN.ashx"; }
        }
    }

    public class VerifyVoucherRequest : XRLObject2
    {
        public byte countryId;

        public ushort voucherLength;

        [WireInfo(SizeParam="voucherLength")]
        public string voucher;

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/VerifyVoucherGetOffer.ashx"; }
        }
    }

    public class VerifyVoucherResponse : XRLObject2
    {
        public ulong offerId;
    }

    public class SetUserSettingsRequest : XRLObject2
    {
        public ulong    userPuid           =0;        // user we're talking about

        public ushort   userFlags          =0;        // the new user flags

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/SetUserSettings.ashx"; }
        }
    }

    public class SetUserSettings2Request : XRLObject2
    {
        public ulong    userPuid           =0;        // user we're talking about

        public ushort   tier               =0;        // the new tier of the user

        public ushort   userFlags          =0;        // the new user flags

        [WireInfo(ArraySize=XOn.PRIVILEGE_DWORD_LENGTH)]
        public uint[]   userPrivileges;               // the new user privileges

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/SetUserSettings2.ashx"; }
        }
    }

    public class XeGetPointsBalanceRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public ulong userPuid;

        [WireInfo(HexString=true)]
        public ulong machinePuid;

        public override string Xrl
        {
            get
            {
                return "/xuacs/XeGetPointsBalance.ashx";
            }
        }
    }

    public class XeGetPointsBalanceResponse : XRLObject2WithFlags
    {
        static byte AboveLowBalance             = 0x01;

        public XeGetPointsBalanceResponse()
        {
            responseFlags = 0;
        }

        public uint pointsBalance;

        public byte dmpAccountStatus;

        public byte responseFlags; // aboveLowBalance

        public bool aboveLowBalance
        {
            get
            {
                return IsFlagSet(AboveLowBalance, responseFlags);
            }
            set
            {
                SetFlag(AboveLowBalance, value, ref responseFlags);
            }
        }
    }

    public class PassportToken : WireData
    {
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPuid;   // Passport session ticket.

        public static implicit operator byte[] (PassportToken value)
        {
            return value.signedPuid;
        }

        public static implicit operator PassportToken(byte[] value)
        {
            PassportToken t = new PassportToken();
            t.signedPuid = value;
            return t;
        }
    }

    public class UpdateParentalControlsRequest : XRLObject2
    {
        public ulong    userPuid           =0;        // user we're talking about

        [WireInfo(ArraySize=XOn.PRIVILEGE_DWORD_LENGTH)]
        public uint[]   userGrantPrivileges;               // the user granted privileges

        [WireInfo(ArraySize=XOn.PRIVILEGE_DWORD_LENGTH)]
        public uint[]   userRestrictPrivileges;               // the user restricted privileges

        [WireInfo(Min=1, Max=XOn.XONLINE_MAX_PARENTAL_CONTROLS_SOURCE_LENGTH*XOn.UTF8_MULT)]
        public ushort sourceLength = 0;

        [WireInfo(SizeParam="sourceLength", NullTerminate=true)]
        public string source;

        [WireInfo(MinSchemaVersion = "6.3")]
        public ushort tokenLength = 0;

        [WireInfo(MinSchemaVersion = "6.3", SizeParam = "tokenLength", NullTerminate = false)]
        public PassportToken[] tokens = null;

        [WireInfo(MinSchemaVersion = "6.5")]
        public uint setProfilePermissionEntries = 0;

        [WireInfo(MinSchemaVersion = "6.5")]
        public uint clearProfilePermissionEntries = 0;
        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeUpdateParentalControls.ashx"; }
        }
    }

    public class GetParentalControlsRequest : XRLObject2
    {
        public Puid requestorPuid = 0;    // user making the request.

        public Puid userPuid = 0;        // user we're talking about.

        public override string Xrl
        {
            get { return "/xuacs/GetParentalControls.ashx"; }
        }
    }

    public class GetParentalControlsResponse : XRLObject2
    {
        [WireInfo(ArraySize = XOn.PRIVILEGE_DWORD_LENGTH)]
        public uint[]       userGrantPrivileges;               // the user granted privileges

        [WireInfo(ArraySize = XOn.PRIVILEGE_DWORD_LENGTH)]
        public uint[]       userRestrictPrivileges;               // the user restricted privileges
    }

    public class GetUserBillingNotificationsRequest : XRLObject2
    {
        public const byte FlagUnreadNotifications   = 0x0001; // set bit 0 for notifications with read flag to be returned
        public const byte FlagTransientNotification = 0x0002; // set bit 1 for notification to be treated as unread until expiration date

        [WireInfo(HexString=true)]
        public       ulong    userPuid;         // userid to read notifications for

        public       byte     flags;            // Set bit 0 for all messages

        public       DateTime notificationDate; // notifications before this date

        public override string Xrl
        {
            get { return "/xuacs/GetUserBillingNotifications.ashx"; }
        }
    }

    public class UserBillingNotification : WireData
    {
        public const int      notificationIdSubscriptionExpiration = 10020;
        public const int      notificationIdCreditCardDecline      = 20010;

        public       DateTime notificationDate = DateTime.MinValue; // Date of arrival

        public       int      isReadNotification = 0;

        // Protocol only supports
        public       int      notificationId = 0;

        // Valid for notificationId = CreditCardDecline only
        public       int      creditCardType = 0; // maps to XONLINE_CREDIT_CARD_TYPE in xondefs.h

        // Valid for notificationId = CreditCardDecline only
        public       ushort   accountNumberLastFour = 0;

        // Valid for notificationId = CreditCardDecline only
        public       int      declineReasonId = 0; // maps to XONLINE_CREDIT_CARD_DECLINE_TYPE in xondefs.h

        // Valid for notificationId = SubscriptionExpiration
        public       DateTime subscriptionExpirationDate;

        // Valid for notificationId = SubscriptionExpiration
        [WireInfo(MinSchemaVersion = "6.2")]
        public       bool     subscriptionIsTrial;

        // Valid for notificationId = SubscriptionExpiration
        [WireInfo(MinSchemaVersion = "6.2", HexString=true)]
        public       uint     subscriptionTitleId;

        // Valid for notificationId = SubscriptionExpiration
        [WireInfo(MinSchemaVersion = "6.2")]
        public       Guid     subscriptionOfferId;
    }

    public class GetUserBillingNotificationsResponse : XRLObject2
    {
        public const int      MAX_COUNT = 10;

        [WireInfo(Max=MAX_COUNT)]
        public ushort userBillingNotificationsCount;

        [WireInfo(SizeParam="userBillingNotificationsCount")]
        public UserBillingNotification[] userBillingNotifications;
    }

    public class XeGetUserSubscriptionDetailsRequest : XRLObject2
    {
        public ulong userPuid;

        public ulong machinePuid;

        [WireInfo(HexString=true)]
        public ulong offerId;

        public ushort instanceIdLength = 0;

        [WireInfo(SizeParam="instanceIdLength")]
        public string instanceId = "";

        //
        // Helpers for client & widget code
        //
        public override string Xrl
        {
            get { return "/xuacs/XeGetUserSubscriptionDetails.ashx"; }
        }
    }

    public class UserSubscriptionDetailsData : XRLObject2
    {
        public const ushort maxFormattedPriceLength = 20;

        public uint wholePart;

        public byte fractionalPart;

        [WireInfo(HexString=true)]
        public byte currencyFormat;

        [WireInfo(Min=0, Max=3)]
        public ushort isoCodeLength;

        [WireInfo(SizeParam="isoCodeLength")]
        public string isoCode;

        [WireInfo(Min=0, Max=maxFormattedPriceLength)]
        public ushort formattedPriceLength;

        [WireInfo(SizeParam="formattedPriceLength")]
        public string formattedPrice;

        [WireInfo(HexString=true)]
        public uint offeringDetails;
    }

    public class XeGetUserSubscriptionDetailsResponse : XRLObject2
    {
        public const ushort maxDescriptionLength = 500;
        public const ushort maxFriendlyNameLength = 50;

        public ushort subscriptionIdLength = 0;

        [WireInfo(SizeParam="subscriptionIdLength")]
        public string subscriptionId = "";

        [WireInfo(Max=maxDescriptionLength)]
        public ushort descriptionLength = 0;

        [WireInfo(SizeParam="descriptionLength")]
        public string description = "";

        public byte currentOfferStatus;

        [WireInfo(MinSchemaVersion = "4.3")]
        public bool delayedCancel;

        [WireInfo(Max=(maxFriendlyNameLength * 2))]
        public ushort friendlyNameLength = 0;

        [WireInfo(SizeParam="friendlyNameLength")]
        public string friendlyName = "";

        public byte anniversaryDate;

        public DateTime purchaseDate = DateTime.UtcNow;

        public DateTime activationDate = DateTime.UtcNow;

        public DateTime endDate = DateTime.UtcNow;

        public byte hasViolations;

        public uint renewalGracePeriod;

        public byte renewalOfferStatus;

        [WireInfo(HexString=true)]
        public ulong renewalOfferId;

        public UserSubscriptionDetailsData currentOfferDetails;

        public UserSubscriptionDetailsData renewalOfferDetails;

        public PaymentInstrumentInfoEx paymentInstrument;

    }

    public class EnumFamilyMembersRequest : XRLObject2
    {
        [WireInfo(HexString=true)]
        public Puid userPuid = 0;

        // When the user is logged in, the passport token can be NULL and this API will validate
        // identity through the SG. In cases where a user isn't logged in (such as account recovery),
        // the caller can pass a passport token to be used instead.
        [WireInfo(MinSchemaVersion = "7.0", Max=1)]
        public ushort userPassportTokenLength = 0;

        [WireInfo(MinSchemaVersion = "7.0", SizeParam = "userPassportTokenLength", NullTerminate = false)]
        public PassportToken[] userPassportToken = null;

        public override string Xrl
        {
            get { return "/xuacs/EnumFamilyMembers.ashx"; }
        }
    }

    public class FamilyDefs
    {
        public const ushort FAMILY_OWNER = 0x0001;
        public const ushort FAMILY_SUBSCRIPTION_GOLD = 0x0002;
    }

    public class FamilyMember : WireData
    {
        [WireInfo(HexString = true)]
        public Puid userPuid;

        public ushort userFlags = 0; // FAMILY_* flags from FamilyDefs

        [WireInfo(ArraySize = PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string gamertag;
    }

    public class EnumFamilyMembersResponse : XRLObject2
    {
        // 25 dependents + owner
        public const ushort MAX_FAMILY_MEMBERS = 26;

        [WireInfo(Max = MAX_FAMILY_MEMBERS)]
        public ushort numFamilyMembers;

        [WireInfo(SizeParam = "numFamilyMembers")]
        public FamilyMember[] familyMembers;
    }

    public class AddDependentRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public Puid machinePuid = 0;

        // The xuid of the new dependent
        [WireInfo(HexString = true)]
        public Puid userPuid = 0;

        // The xuid of the new owner. This user must be signed in.
        [WireInfo(HexString = true)]
        public Puid ownerPuid = 0;

        // The passport credentials of the old owner. If the dependent was an independent
        // account, this will be the passport of the dependent. If the dependent was owned
        // by another account and is being transferred, this is the old owner.
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOldOwnerPassportPuid;

        public override string Xrl
        {
            get { return "/xuacs/AddDependent.ashx"; }
        }
    }

    public class RemoveDependentRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public Puid machinePuid = 0;

        // The xuid of the dependent being removed from the family
        [WireInfo(HexString = true)]
        public Puid userPuid = 0;

        // The xuid of the owner performing the remove operation
        [WireInfo(HexString = true)]
        public Puid ownerPuid = 0;

        public override string Xrl
        {
            get { return "/xuacs/RemoveDependent.ashx"; }
        }
    }

    // If the user is the owner of a family and has a family gold subscription,
    // this allows the user to see how many users can be granted gold rights
    // as partof the subscription and how many gold seats are available to be assigned.
    // This is used by the family center application to display information about the
    // user's subscription.
    public class FamilySubscriptionGoldUserCountRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public Puid userPuid = 0;

        public override string Xrl
        {
            get { return "/xuacs/FamilySubscriptionGoldUserCount.ashx"; }
        }
    }

    public class FamilySubscriptionGoldUserCountResponse : XRLObject2
    {
        // The total number of gold seats that are provided by the family subscription of the
        // requesting user, including the one provided to the subscriber.
        // If the requesting user does not have an active family subscription, or is a dependent
        // that had been assigned a gold seat in a family subscription, this will be 0.
        public ushort total;

        // The number of gold seats for the requesting user's family subscription that have not
        // had dependents assigned to them
        public ushort available;
    }

    public class FamilySubscriptionAssignGoldUserRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public Puid machinePuid = 0;

        // The xuid of the dependent being assigned a gold seat
        [WireInfo(HexString = true)]
        public Puid userPuid = 0;

        // The xuid of the owner performing the assignment operation
        [WireInfo(HexString = true)]
        public Puid ownerPuid = 0;

        public override string Xrl
        {
            get { return "/xuacs/FamilySubscriptionAssignGoldUser.ashx"; }
        }
    }

    public class FamilySubscriptionRemoveGoldUserRequest : XRLObject2
    {
        [WireInfo(HexString = true)]
        public Puid machinePuid = 0;

        // The xuid of the dependent being removed from a gold seat
        [WireInfo(HexString = true)]
        public Puid userPuid = 0;

        // The xuid of the owner performing the remove operation
        [WireInfo(HexString = true)]
        public Puid ownerPuid = 0;

        public override string Xrl
        {
            get { return "/xuacs/FamilySubscriptionRemoveGoldUser.ashx"; }
        }
    }

    /// <summary>
    /// Request class for Preview Merge subscription. Takes primary and secondary puid
    /// </summary>
    public class PreviewMergeSubscriptionRequest : XRLObject2
    {
        // The xuid of the primary family gold primary user
        [WireInfo(HexString = true)]
        public Puid primaryUserPuid = 0;

        // The xuid of the secondary  gold  user whose subscription is being merged with Primary
        [WireInfo(HexString = true)]
        public Puid secondaryUserPuid = 0;

        // 0 if there's no owner passport token, 1 if there is.
        // a passport token is required if the secondary user is not a
        // dependent of the primary user.
        [WireInfo(Max = 1)]
        public ushort ownerPassportTokenLength;

        // The passport token of the secondary's owner
        [WireInfo(SizeParam = "ownerPassportTokenLength")]
        public PassportToken[] ownerPassportToken;

        public override string Xrl
        {
            get { return "/xuacs/PreviewMergeSubscription.ashx"; }
        }
    }

    /// <summary>
    /// Response for PreviewMergeSubscription Request
    /// </summary>
    public class PreviewMergeSubscriptionResponse : XRLObject2
    {
        //Months transfered to Family gold subscription
        public uint monthsTransferred;

        //Next charge data for family gold subscription
        public DateTime nextChargeDate;
    }

    public class GetParentalControlGroupTemplatesRequest : XRLObject2
    {
        // The user making the request
        public ulong userPuid = 0;

        public override string Xrl
        {
            get { return "/xuacs/GetParentalControlGroupTemplates.ashx"; }
        }
    }

    // Information about a single privilege/permission setting in a template definition
    public class ParentalControlGroupSettingDefinition : WireData
    {
        public uint settingId;
        public bool enabled;
    }

    public class ParentalControlGroupTemplateDefinition : WireData
    {
        public const byte MaxSettings = 32;

        public int parentalControlGroupId;

        // The default privileges settings for the template
        [WireInfo(Max = MaxSettings)]
        public byte privilegeCount;

        [WireInfo(SizeParam = "privilegeCount")]
        public ParentalControlGroupSettingDefinition[] privileges;

        // The default profile permission settings for the template
        [WireInfo(Max = MaxSettings)]
        public byte permissionCount;

        [WireInfo(SizeParam = "permissionCount")]
        public ParentalControlGroupSettingDefinition[] permissions;
    }

    public class GetParentalControlGroupTemplatesResponse : XRLObject2
    {
        [WireInfo(ArraySize = 3)]
        public ParentalControlGroupTemplateDefinition[] templates;
    }

    public class UserParentalControlGroup : WireData
    {
        [WireInfo(HexString = true)]
        public Puid userPuid;

        // The id of the user's parental control group
        public int parentalControlGroupId;

        // true if any privileges/permissions have been changed
        // from the template value
        public bool custom;
    }

    public class GetUserParentalControlGroupRequest : XRLObject2
    {
        // 25 dependents + owner
        public const ushort MaxFamilyMembers = 26;

        public const byte MaxSettings = 32;

        // Must be signed in and must either be the target user (you can alway
        // see your own parental control group) or must be the owner of the target.
        public Puid requestorPuid;

        // The users whose parental control group are being requested
        [WireInfo(Max = MaxFamilyMembers)]
        public byte userPuidCount;

        [WireInfo(SizeParam = "userPuidCount")]
        public Puid[] userPuids;

        public override string Xrl
        {
            get { return "/xuacs/GetUserParentalControlGroup.ashx"; }
        }
    }

    public class GetUserParentalControlGroupResponse : XRLObject2
    {
        // A list of the requested users and their effective parental control group.
        // Any requested user that the requestor doesn't have permission to see will
        // not be in the result array.
        [WireInfo(Max = GetUserParentalControlGroupRequest.MaxFamilyMembers)]
        public byte userCount;

        [WireInfo(SizeParam = "userCount")]
        public UserParentalControlGroup[] users;
    }

    public class UpdateParentalControlGroupRequest : XRLObject2
    {
        // The target user to update
        public ulong userPuid = 0;

        // The new parental control group to set on the target user.
        public int parentalControlGroupId;

        // 0 if there's no owner passport token, 1 if there is.
        [WireInfo(Max = 1)]
        public ushort ownerPassportLength;

        // The passport token of the target's owner
        [WireInfo(SizeParam = "ownerPassportLength")]
        public PassportToken[] ownerPassport;

        public override string Xrl
        {
            get { return "/xuacs/UpdateParentalControlGroup.ashx"; }
        }
    }

}
