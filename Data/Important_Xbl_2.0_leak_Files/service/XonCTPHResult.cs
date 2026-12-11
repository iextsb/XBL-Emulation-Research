using System;

namespace xonline.common.service
{
    /// <summary>
    /// CTP Error codes
    /// If a new error code is added by CTP then corresponding HRESULT needs to be added here as well.
    /// </summary>
    public partial struct HResult
    {
        // "Null input parameter passed to a ban API."
        public const uint XONLINE_E_CTP_BDK_E_BAN_NULL_INPUT_PARAMETER = 0x80190001;
        // "Already banned."
        public const uint XONLINE_E_CTP_BDK_E_ALREADY_BANNED = 0x80190002;
        // "Not banned."
        public const uint XONLINE_E_CTP_BDK_E_NOT_BANNED = 0x80190003;
        // "This account is banned."
        public const uint XONLINE_E_CTP_BDK_E_BANNEDPERSON = 0x80190004;
        // "Country/currency/payment instrument type mismatch."
        public const uint XONLINE_E_CTP_BDK_E_COUNTRY_CURRENCY_PI_MISMATCH = 0x80190005;
        // "Invalid payment instrument type."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PAYMENT_INSTRUMENT_TYPE = 0x80190006;
        // "Invalid credit card type."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CREDIT_CARD_TYPE = 0x80190007;
        // "Decryption failed. Verify that data is encrypted correctly."
        public const uint XONLINE_E_CTP_BDK_E_DECRYPTION_FAILURE = 0x80190008;
        // "Payment instrument is banned."
        public const uint XONLINE_E_CTP_BDK_E_BANNED_PAYMENT_INSTRUMENT = 0x80190009;
        // "Direct debit account validation failed."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_DD_ACCOUNT = 0x80190010;
        // "Concatenated direct debit account number exceeds 24 characters."
        public const uint XONLINE_E_CTP_BDK_E_DD_CONCATENATED_STRING_LENGTH_EXCEEDS_24 = 0x80190011;
        // "Invalid credit card number."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CREDIT_CARD_NUMBER = 0x80190012;
        // "Credit card has already expired."
        public const uint XONLINE_E_CTP_BDK_E_CREDIT_CARD_EXPIRED = 0x80190013;
        // "Address verification failed."
        public const uint XONLINE_E_CTP_BDK_E_AVS_FAILED = 0x80190014;
        // "Address verification through AVS did not provide a result."
        public const uint XONLINE_E_CTP_BDK_E_NO_AVS_RESULT = 0x80190015;
        // "Payment Instrument authorization failed."
        public const uint XONLINE_E_CTP_BDK_E_AUTHORIZATION_FAILED = 0x80190016;
        // "Unable to connect to payment provider."
        public const uint XONLINE_E_CTP_BDK_E_PAYMENT_PROVIDER_CONNECTION_FAILED = 0x80190017;
        // "Invalid country code."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_COUNTRY = 0x80190018;
        // "Invalid account format."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_ACCOUNT_FORMAT = 0x80190019;
        // "Invalid bank code format."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_BANKCODE_FORMAT = 0x80190020;
        // "Invalid branch code format."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_BRANCHCODE_FORMAT = 0x80190021;
        // "Invalid check digit format."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_CHECKDIGIT_FORMAT = 0x80190022;
        // "Account missing."
        public const uint XONLINE_E_CTP_BDK_E_DD_ACCOUNT_MISSING = 0x80190023;
        // "Bank code missing."
        public const uint XONLINE_E_CTP_BDK_E_DD_BANKCODE_MISSING = 0x80190024;
        // "Branch code missing."
        public const uint XONLINE_E_CTP_BDK_E_DD_BRANCHCODE_MISSING = 0x80190025;
        // "Check digit missing."
        public const uint XONLINE_E_CTP_BDK_E_DD_CHECKDIGIT_MISSING = 0x80190026;
        // "Some fields have errors."
        public const uint XONLINE_E_CTP_BDK_E_DD_ERROR_IN_FIELDS = 0x80190027;
        // "Invalid account code."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_ACCOUNT_VALUE = 0x80190028;
        // "Invalid bank code."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_BANKCODE_VALUE = 0x80190029;
        // "Invalid branch code."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_BRANCHCODE_VALUE = 0x80190030;
        // "Invalid check digit."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_CHECKDIGIT_VALUE = 0x80190031;
        // "Account holder name not specified or it exceeds 35 characters."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_ACCOUNT_HOLDER_NAME = 0x80190032;
        // "Soap call to provider failed."
        public const uint XONLINE_E_CTP_BDK_E_DD_UNKNOWN_PROVIDER_FAILURE = 0x80190033;
        // "Payment provider connection timed out."
        public const uint XONLINE_E_CTP_BDK_E_PAYMENT_PROVIDER_CONNECTION_TIMEOUT = 0x80190034;
        // "Transaction declined by payment provider."
        public const uint XONLINE_E_CTP_BDK_E_TRANSACTION_DECLINED_BY_PAYMENT_PROVIDER = 0x80190035;
        // "Payment provider error."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_INITIATE_TRANSACTION_RESULT = 0x80190036;
        // "The wholesale partner specified is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_WHOLESALE_PARTNER = 0x80190037;
        // "PI Not Supported in this version"
        public const uint XONLINE_E_CTP_BDK_E_PI_NOT_SUPPORTED = 0x80190038;
        // "A fatal error occured updating the UPS entries for all PUIDs relating to i_billable_acct_id %1. This account should be investigated and the UPS entries for PUIDs attached to it should be updated manually."
        public const uint XONLINE_E_CTP_BDK_E_UPS_NOT_UPDATED = 0x80190039;
        // "This branch will not support Direct Debit transactions."
        public const uint XONLINE_E_CTP_BDK_E_DD_UNSUPPORTED = 0x80190040;
        // "Internal error
        public const uint XONLINE_E_CTP_BDK_E_DD_MPF_NON_XML_RESPONSE = 0x80190041;
        // "Internal error
        public const uint XONLINE_E_CTP_BDK_E_DD_MPF_INCORRECT_XML_FORMAT = 0x80190042;
        // "Global Collect error
        public const uint XONLINE_E_CTP_BDK_E_DD_GC_NON_XML_RESPONSE = 0x80190043;
        // "Global Collect error
        public const uint XONLINE_E_CTP_BDK_E_DD_GC_INCORRECT_XML_FORMAT = 0x80190044;
        // "Global collect failed to process this request
        public const uint XONLINE_E_CTP_BDK_E_DD_GC_RETURNED_NOK_RESULT = 0x80190045;
        // "Direct Debit account Check performed by Global Collect is not complete for this account."
        public const uint XONLINE_E_CTP_BDK_E_DD_GC_CHECK_INCOMPLETE = 0x80190046;
        // "Global Collect error
        public const uint XONLINE_E_CTP_BDK_E_DD_OPENING_GC_XML_CHECKSPERFORMED = 0x80190047;
        // "Global Collect error
        public const uint XONLINE_E_CTP_BDK_E_DD_GC_XML_INVALID_CHECK_RESULT = 0x80190048;
        // "Global collect returned non null Reformatted Bank Code though the input Bank code was blank."
        public const uint XONLINE_E_CTP_BDK_E_DD_GC_INVALID_RFBANKCODE = 0x80190049;
        // "Invalid payment instrument details."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PAYMENT_INSTRUMENT_DETAILS = 0x80190050;
        // "Invalid ban reason code."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BAN_REASON_CODE = 0x80190051;
        // "Invalid encrypted CVM code."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CVM_CODE = 0x80190052;
        // "Unexpected CVM response code."
        public const uint XONLINE_E_CTP_BDK_E_UNEXPECTED_CVM_RESPONSE_CODE = 0x80190053;
        // "CVM check failed."
        public const uint XONLINE_E_CTP_BDK_E_CVM_FAILED = 0x80190054;
        // "Immediate settlement failed"
        public const uint XONLINE_E_CTP_BDK_E_IMMEDIATE_SETTLEMENT_FAILURE = 0x80190055;
        // "Frequency check failed."
        public const uint XONLINE_E_CTP_BDK_E_FREQUENCY_CHECK_FAILED = 0x80190056;
        // "Invalid merchant index."
        public const uint XONLINE_E_CTP_BDK_E_DD_INVALID_MERCHANT_INDEX = 0x80190057;
        // "Duplicate merchant reference."
        public const uint XONLINE_E_CTP_BDK_E_DD_DUPLICATE_MRN = 0x80190058;
        // "Account validation failed."
        public const uint XONLINE_E_CTP_BDK_E_DD_UNKNOWN_VALIDATION_FAILURE = 0x80190059;
        // "Bank account type may not be specified for this country."
        public const uint XONLINE_E_CTP_BDK_ERROR_DD_BANK_ACCOUNT_TYPE_MUST_BE_NULL = 0x80190060;
        // "Bank account type is required for this country."
        public const uint XONLINE_E_CTP_BDK_ERROR_DD_BANK_ACCOUNT_TYPE_MAY_NOT_BE_NULL = 0x80190061;
        // "Risk check failed."
        public const uint XONLINE_E_CTP_BDK_E_DD_RISK_DECLINE = 0x80190062;
        // "Unable to validate the tax ID."
        public const uint XONLINE_E_CTP_BDK_E_UNABLE_TO_VALIDATE_TAX_ID = 0x80190063;
        // "Number of updates allowed in a period has exceeded the maximum limit."
        public const uint XONLINE_E_CTP_BDK_E_TAX_ID_UPDATE_ATTEMPTS_EXCEEDED = 0x80190064;
        // "External vendor error."
        public const uint XONLINE_E_CTP_BDK_E_EXTERNAL_VENDOR_ERROR = 0x80190065;
        // "Object is already in the specified state."
        public const uint XONLINE_E_CTP_BDK_E_ALREADY_IN_SPECIFIED_STATE = 0x80190066;
        // "Required search criteria field missing. Either a phone number or both first name and last name is required."
        public const uint XONLINE_E_CTP_BDK_E_MISSING_SEARCH_CRITERIA = 0x80190067;
        // "Required field missing."
        public const uint XONLINE_E_CTP_BDK_E_REQUIRED_FIELD_MISSING = 0x80190068;
        // "The account has subscriptions."
        public const uint XONLINE_E_CTP_BDK_E_ACTIVE_SUBSCRIPTIONS = 0x80190069;
        // "Unexpected field"
        public const uint XONLINE_E_CTP_BDK_E_UNEXPECTED_FIELD = 0x80190070;
        // "Invalid account source."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ACCOUNT_SOUCE = 0x80190071;
        // "Creation date/time cannot be later than current date/time."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CREATION_DATE = 0x80190072;
        // "No more tax exemptions are allowed for this account."
        public const uint XONLINE_E_CTP_BDK_E_EXCEEDING_TAX_EXEMPT_LIMITS = 0x80190073;
        // "Generating next ID."
        public const uint XONLINE_E_CTP_BDK_E_GENERATE_NEXT_ID = 0x80190074;
        // "State invalid for the country."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_STATE_FOR_COUNTRY = 0x80190075;
        // "Country for address provided does not match existing country for account."
        public const uint XONLINE_E_CTP_BDK_E_ADDRESS_COUNTRY_ACCOUNT_MISMATCH = 0x80190076;
        // "The offering requested is not available in the country of this account."
        public const uint XONLINE_E_CTP_BDK_E_OFFERING_COUNTRY_ACCOUNT_MISMATCH = 0x80190077;
        // "Invalid account."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BILLABLE_ACCOUNT_ID = 0x80190078;
        // "Invalid account status."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BILLABLE_ACCOUNT_STATUS_ID = 0x80190079;
        // "Invalid phone type."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PHONE_TYPE = 0x80190080;
        // "Invalid offering."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OFFERING_ID = 0x80190081;
        // "The combination of data passed to PurchaseOffering is invalid for the scenario."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PURCHASE_INPUT_DATA = 0x80190082;
        // "UPS profile is missing either FirstName
        public const uint XONLINE_E_CTP_BDK_E_PUID_MISSING_ATTRIBUTE = 0x80190083;
        // "Invalid country code."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_COUNTRY_CODE = 0x80190084;
        // "Invalid address ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ADDRESS_ID = 0x80190085;
        // "Invalid payment instrument ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PAYMENT_METHOD_ID = 0x80190086;
        // "Cannot exceed max ownership for the payment instrument."
        public const uint XONLINE_E_CTP_BDK_E_PI_EXECEED_MAX_OWNER_SHIP = 0x80190087;
        // "Subscription is already cancelled."
        public const uint XONLINE_E_CTP_BDK_E_SUBSCRIPTION_ALREADY_CANCELED = 0x80190088;
        // "A delayed expire request is already pending and should not be requested again."
        public const uint XONLINE_E_CTP_BDK_E_DELAYED_EXPIRE_ALREADY_PENDING = 0x80190089;
        // "A delayed expire is not pending and cannot be undone."
        public const uint XONLINE_E_CTP_BDK_E_DELAYED_EXPIRE_NOT_PENDING = 0x80190090;
        // "A delayed expire is not support unless the subscription is active with no term commits."
        public const uint XONLINE_E_CTP_BDK_E_DELAYED_EXPIRE_NOT_SUPPORTED = 0x80190091;
        // "The value specified for the cancel option/date should be DELAYED_EXPIRE
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CANCEL_DATE = 0x80190092;
        // "Invalid subscription ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBSCRIPTION_ID = 0x80190093;
        // "Invalid period."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PERIOD_TO_PROCESS = 0x80190094;
        // "Invalid subscription status or invalid operation for the status."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBSCRIPTION_STATUS = 0x80190095;
        // "Account is inactive."
        public const uint XONLINE_E_CTP_BDK_E_NON_ACTIVE_ACCOUNT = 0x80190096;
        // "VATIDs do not have an expiration date."
        public const uint XONLINE_E_CTP_BDK_E_VATID_DOESNOTHAVEEXPDATE = 0x80190097;
        // "Expiration date was not specified."
        public const uint XONLINE_E_CTP_BDK_E_TAXID_EXPDATE = 0x80190098;
        // "Invalid tax exemption type."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_EXEMPT_TYPE = 0x80190099;
        // "Invalid Tax Exempt Billable Account Id specified."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_EXEMPT_BILLABLE_ACCOUNT_ID = 0x80190100;
        // "No active subscription for adding a service instance."
        public const uint XONLINE_E_CTP_BDK_E_NO_ACTIVE_SUBSCRIPTION = 0x80190101;
        // "Invalid service instance for adding a new user."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SERVICE_INSTANCE = 0x80190102;
        // "Failed to add a new user to a service instance."
        public const uint XONLINE_E_CTP_BDK_E_ADD_USER_TO_SERVICE_INSTANCE = 0x80190103;
        // "Status change not allowed."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BILLABLEACCTSTATUS = 0x80190104;
        // "No service instances available for the billable account."
        public const uint XONLINE_E_CTP_BDK_E_SERVICE_INSTANCES_NONE = 0x80190105;
        // "Account is already closed."
        public const uint XONLINE_E_CTP_BDK_E_ACCOUNT_CLOSED = 0x80190106;
        // "Period is already past."
        public const uint XONLINE_E_CTP_BDK_E_BILLINGPERIOD_PAST = 0x80190107;
        // "Invalid adjustment GUID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ADJUSTMENTGUID = 0x80190108;
        // "Adjustment not applicable to the specified period."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ADJUSMENT_FOR_PERIOD = 0x80190109;
        // "Adjustment amount is too large."
        public const uint XONLINE_E_CTP_BDK_E_ADJUSTMENT_TOOBIG = 0x80190110;
        // "Adjustment amount is too small."
        public const uint XONLINE_E_CTP_BDK_E_ADJUSTMENT_TOOSMALL = 0x80190111;
        // "Invalid locale."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LOCALE = 0x80190112;
        // "Invalid customer type."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CUSTOMER_TYPE = 0x80190113;
        // "Invalid currency."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CURRENCY = 0x80190114;
        // "Date is already expired."
        public const uint XONLINE_E_CTP_BDK_E_DATE_EXPIRED = 0x80190115;
        // "GUID already exists."
        public const uint XONLINE_E_CTP_BDK_E_GUID_EXISTS = 0x80190116;
        // "Invalid violation ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_VIOLATION_ID = 0x80190117;
        // "Violation ID is required."
        public const uint XONLINE_E_CTP_BDK_E_MISSING_VIOLATION_ID = 0x80190118;
        // "De-provision service instances before proceeding."
        public const uint XONLINE_E_CTP_BDK_E_NEEDTODEPROVISION = 0x80190119;
        // "Partial conversion is already initiated."
        public const uint XONLINE_E_CTP_BDK_E_PARTIALCONV_INITIATED = 0x80190120;
        // "The currency of the account cannot be updated."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_UPDATE_CURRENCY = 0x80190121;
        // "Subscription is expected to be in the partial state."
        public const uint XONLINE_E_CTP_BDK_E_PARTIALCONV_EXPECTED = 0x80190122;
        // "Invalid category. Valid category name has a size limit of 50 characters."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CATEGORY_NAME = 0x80190123;
        // "Offering cannot be purchased."
        public const uint XONLINE_E_CTP_BDK_E_OFFERING_NOT_PURCHASEABLE = 0x80190124;
        // "Offering currency does not match account currency."
        public const uint XONLINE_E_CTP_BDK_E_OFFERING_ACCOUNT_CURRENCY_MISMATCH = 0x80190125;
        // "Offering does not support payment instrument type."
        public const uint XONLINE_E_CTP_BDK_E_OFFERING_PAYMENT_INSTRUMENT_MISMATCH = 0x80190126;
        // "Invalid date."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_DATE = 0x80190127;
        // "Cannot exceed max ownership for the offering."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_EXCEED_MAX_OWNERSHIP = 0x80190128;
        // "Invalid resource ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_RESOURCE_ID = 0x80190129;
        // "Unit of measure reported in the usage event does not match the one in SPS."
        public const uint XONLINE_E_CTP_BDK_E_UNIT_OF_MEASURE_MISMATCH = 0x80190130;
        // "Event date is before the subscription purchase date."
        public const uint XONLINE_E_CTP_BDK_E_EVT_DATE_BEFORE_PURCHASE_DATE = 0x80190131;
        // "Offering invalid for the locale."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OFFERING_FOR_LOCALE = 0x80190132;
        // "Offering is not a base offering."
        public const uint XONLINE_E_CTP_BDK_E_NOT_A_BASE_OFFERING = 0x80190133;
        // "There is a scheduled renewal or pending conversion to an offer that does not support that payment instrument."
        public const uint XONLINE_E_CTP_BDK_E_FUTURE_OFFERING_PAYMENT_INSTRUMENT_MISMATCH = 0x80190134;
        // "Offering is invalid for Country."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OFFERING_FOR_COUNTRY = 0x80190135;
        // "The offering requested conflicts with an existing subscription on this account."
        public const uint XONLINE_E_CTP_BDK_E_MEG_CONFLICT = 0x80190136;
        // "Account state does not allow this operation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ACCOUNT_STATUS = 0x80190137;
        // "Payment instrument has active subscriptions."
        public const uint XONLINE_E_CTP_BDK_E_ACTIVE_SUBSCRIPTIONS_EXIST = 0x80190138;
        // "The account has billing charges."
        public const uint XONLINE_E_CTP_BDK_E_EXISTING_BILLING_ACTIVITY = 0x80190139;
        // "Subscription is in an invalid state for this operation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBSCRIPTION_STATUS_FOR_OPERATION = 0x80190140;
        // "Primary phone required for payment instruments."
        public const uint XONLINE_E_CTP_BDK_E_PRIMARY_PHONE_REQUIRED = 0x80190141;
        // "Account requires an e-mail address for this operation."
        public const uint XONLINE_E_CTP_BDK_E_EMAIL_REQUIRED = 0x80190142;
        // "To perform this operation
        public const uint XONLINE_E_CTP_BDK_E_ACCOUNT_NOT_CLOSED = 0x80190143;
        // "Invalid violation ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_VIOLATION = 0x80190144;
        // "Subscription is cancelled and cannot change status."
        public const uint XONLINE_E_CTP_BDK_E_SUBSCRIPTION_IS_CANCELLED = 0x80190145;
        // "Subscription has no violations."
        public const uint XONLINE_E_CTP_BDK_E_NO_VIOLATION = 0x80190146;
        // "Subscription has violations."
        public const uint XONLINE_E_CTP_BDK_E_EXISTS_VIOLATION = 0x80190147;
        // "Invalid Service Component Id was passed."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SERVICE_COMPONENT_ID = 0x80190148;
        // "End date is already past."
        public const uint XONLINE_E_CTP_BDK_E_END_DATE_IN_THE_PAST = 0x80190149;
        // "End date passed in is later than the latest allowable end date for this subscription."
        public const uint XONLINE_E_CTP_BDK_E_END_DATE_BEYOND_MAX = 0x80190150;
        // "Violation is already set."
        public const uint XONLINE_E_CTP_BDK_E_VIOLATION_ALREADY_SET = 0x80190151;
        // "Violation ID not set."
        public const uint XONLINE_E_CTP_BDK_E_NO_VIOLATION_SET = 0x80190152;
        // "Either there is no path between the current offering and the target offering or the path does not match the calling mode (Convert or Renew)."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CONVERSION = 0x80190153;
        // "Subscription is not in the partial state."
        public const uint XONLINE_E_CTP_BDK_E_SUBS_NOT_INTERMEDIATE = 0x80190154;
        // "Offering is not published."
        public const uint XONLINE_E_CTP_BDK_E_OFFERING_NOT_PUBLISHED = 0x80190155;
        // "Service instances must be de-provisioned to proceed."
        public const uint XONLINE_E_CTP_BDK_E_CONVERSION_NEEDTODEPROVISION = 0x80190156;
        // "Invalid mandate status."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_MANDATE_STATUS = 0x80190157;
        // "Payment instrument status is already GOOD."
        public const uint XONLINE_E_CTP_BDK_E_PI_ALREADY_GOOD = 0x80190158;
        // "Payment instrument status is already DECLINED."
        public const uint XONLINE_E_CTP_BDK_E_PI_ALREADY_DECLINED = 0x80190159;
        // "Payment instrument status is DISABLED and cannot be changed."
        public const uint XONLINE_E_CTP_BDK_E_PI_IS_DISABLED = 0x80190160;
        // "SAP Number is required for Invoice PI."
        public const uint XONLINE_E_CTP_BDK_E_INVOICEPI_SAP_NUMBER_REQUIRED = 0x80190161;
        // "Invoice XML was invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_INVOICE_INFO_XML = 0x80190162;
        // "Max Limit for this PI Type within account reached."
        public const uint XONLINE_E_CTP_BDK_E_MAX_PI_PER_ACCOUNT_REACHED = 0x80190163;
        // "PI country does not match Account country."
        public const uint XONLINE_E_CTP_BDK_E_PI_ACCOUNT_COUNTRY_MISMATCH = 0x80190164;
        // "An error occured. Try again later."
        public const uint XONLINE_E_CTP_BDK_E_ERROR_OCCURRED_TRY_LATER = 0x80190165;
        // "An error occured."
        public const uint XONLINE_E_CTP_BDK_E_ERROR_OCCURRED = 0x80190166;
        // "Payment instrument exists or the payment instrument status is invalid or does not allow the operation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PAYMENT_INSTRUMENT_STATUS = 0x80190167;
        // "Invalid offering GUID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OFFERING_GUID = 0x80190168;
        // "Offering requires a payment instrument."
        public const uint XONLINE_E_CTP_BDK_E_OFFERING_REQUIRES_PI = 0x80190169;
        // "Offering cannot be purchased because it has delayed provisioning components."
        public const uint XONLINE_E_CTP_BDK_E_DELAYED_PROVISIONING_COMPONENTS_EXIST = 0x80190170;
        // "Invalid currency format."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_AMOUNT_FOR_CURRENCY = 0x80190171;
        // "Invalid e-mail address."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_EMAIL_ADDRESS = 0x80190172;
        // "Invalid tax exemption status."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_EXEMPT_STATUS = 0x80190173;
        // "No valid tax exemption certificates exist for the account."
        public const uint XONLINE_E_CTP_BDK_E_NO_VALID_TAX_EXEMPTION = 0x80190174;
        // "Invalid tax exemption status change."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_EXEMPT_STATUS_CHANGE = 0x80190175;
        // "The status of the old payment instrument does not allow this operation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OLD_PAYMENT_INSTRUMENT_STATUS = 0x80190176;
        // "The specified start period is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_START_PERIOD = 0x80190177;
        // "The specified end period is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_END_PERIOD = 0x80190178;
        // "The specified Detailed level is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_DETAILEDLEVEL = 0x80190179;
        // "Difference between BeginDate and EndDate is more than 6 months"
        public const uint XONLINE_E_CTP_BDK_E_EXCEED_DATERANGE_LIMIT = 0x80190180;
        // "Begin Date can never be greater than EndDate"
        public const uint XONLINE_E_CTP_BDK_E_WRONG_DATERANGE = 0x80190181;
        // "Begin date is not valid"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BEGIN_DATE = 0x80190182;
        // "End date is not valid"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_END_DATE = 0x80190183;
        // "End date is greater than the current date"
        public const uint XONLINE_E_CTP_BDK_E_END_DATE_GREATER_THAN_CURRENT_DATE = 0x80190184;
        // "SPS is in compute-only mode."
        public const uint XONLINE_E_CTP_BDK_E_COMPUTE_ONLY = 0x80190185;
        // "Detected that month(s) were missed in periodic processing."
        public const uint XONLINE_E_CTP_BDK_E_MISSED_PROCESSING_PERIOD = 0x80190186;
        // "Subscription is not expired."
        public const uint XONLINE_E_CTP_BDK_E_SUBSCRIPTION_NOT_EXPIRED = 0x80190187;
        // "Subscription can no longer be reinstated."
        public const uint XONLINE_E_CTP_BDK_E_TOOLATE_REINSTATE = 0x80190188;
        // "Only a single Referral node may be passed in to this API."
        public const uint XONLINE_E_CTP_BDK_E_EXTRA_REFERRAL_DATA = 0x80190189;
        // "bstrReferralIDSetXML parameter must be left empty for this API."
        public const uint XONLINE_E_CTP_BDK_E_NO_REFERRAL_UPDATES_ALLOWED = 0x80190190;
        // "Cannot schedule a new renewal because there exists already a free renewal on the subscription."
        public const uint XONLINE_E_CTP_BDK_E_FREE_SCHEDULED_RENEWAL_EXISTS = 0x80190191;
        // "Cannot convert a deal with multiple components with delayed provisioning."
        public const uint XONLINE_E_CTP_BDK_E_DEAL_HAS_MULTIPLE_DELAYED_COMPONENTS = 0x80190192;
        // "The specified cobrand is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_COBRAND = 0x80190193;
        // "This operation is not valid for wholesale subscriptions."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OPERATION_FOR_WHOLESALE_SUBSCRIPTION = 0x80190194;
        // "HCI not valid for Account Id."
        public const uint XONLINE_E_CTP_BDK_E_HCI_NOT_VALID = 0x80190195;
        // "Taiwan users cannot opt out of hard copy tax invoices."
        public const uint XONLINE_E_CTP_BDK_E_CANT_STOP_TAIWAN_TAXINV = 0x80190196;
        // "Adjusting a resource balance is not allowed for subscriptions that are not active."
        public const uint XONLINE_E_CTP_BDK_E_RESOURCE_BALANCE_CHANGE_ON_NONACTIVE_SUBS = 0x80190197;
        // "The type of the token specified was invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TOKEN_TYPE = 0x80190198;
        // "The token Id specified is not valid for the given offering."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_NOT_VALID_FOR_OFFERING = 0x80190199;
        // "Deal Token mapping currently not present in the system to be marked as invalid."
        public const uint XONLINE_E_CTP_BDK_E_DEAL_TOKEN_MAPPING_NOT_PRESENT = 0x80190200;
        // "Maximum consumption count per user reached."
        public const uint XONLINE_E_CTP_BDK_E_MAXIMUM_CONSUMPTION_COUNT_PER_USER_REACHED = 0x80190201;
        // "Error in inserting a new row in table user_token_hash."
        public const uint XONLINE_E_CTP_BDK_E_INSERTING_USER_TOKEN_HASH = 0x80190202;
        // "A token Id and a payment instrument Id cannot both be specified."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_AND_PI_BOTH_SPECIFIED = 0x80190203;
        // "The token class is invalid or does not exist."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_CLASS_INVALID = 0x80190204;
        // "The Input TokenClass Restriction Info Filter is Missing."
        public const uint XONLINE_E_CTP_BDK_E_INPUT_FILTER_XML_MISSING = 0x80190205;
        // "Unable to find the token mapping to the specified token class."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_CLASS_NOT_FOUND = 0x80190206;
        // "Invalid TokenClass Restriction Info Filter."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_INPUT_FILTER_XML = 0x80190207;
        // "A payment instrument cannot be specified."
        public const uint XONLINE_E_CTP_BDK_E_PI_CANNOT_BE_SPECIFIED = 0x80190208;
        // "The subscription specified is not a PrePaid subscription."
        public const uint XONLINE_E_CTP_BDK_E_SUBSCRIPTION_NOT_PREPAID = 0x80190209;
        // "The total number of extended days cannot be less than zero."
        public const uint XONLINE_E_CTP_BDK_E_TOTAL_EXTENSION_LESS_THAN_ZERO = 0x80190210;
        // "The number of days specified is invalid
        public const uint XONLINE_E_CTP_BDK_E_INVALID_NUMBER_OF_DAYS = 0x80190211;
        // "The number of months specified is invalid
        public const uint XONLINE_E_CTP_BDK_E_INVALID_NUMBER_OF_MONTHS = 0x80190212;
        // "The total number of extended days is greater than the maximum allowed for the current subscription."
        public const uint XONLINE_E_CTP_BDK_E_TOTAL_EXTENSION_GREATER_THAN_MAX = 0x80190213;
        // "The deal specified requires a valid Prepaid Token Id to be specified."
        public const uint XONLINE_E_CTP_BDK_E_PREPAID_TOKEN_IS_REQUIRED = 0x80190214;
        // "There are remaining cycles on the current term commit."
        public const uint XONLINE_E_CTP_BDK_E_TERM_COMMIT_EXISTS = 0x80190215;
        // "The specified token cannot be used for the current operation."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_NOT_APPLICABLE = 0x80190216;
        // "Renewal cannot be scheduled if there is already a token based renewal present."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_RENEWAL_PRESENT = 0x80190217;
        // "Error subscription duration exceeds max duration."
        public const uint XONLINE_E_CTP_BDK_E_EXCEEDS_MAXIMUM_DURATION = 0x80190218;
        // "Error conversion credits were applied but the offer does not support conversion credits."
        public const uint XONLINE_E_CTP_BDK_E_CONVERSION_CREDITS_NOT_ENABLED = 0x80190219;
        // "Only BillableAccountAdmin can add the PI."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_USERROLE_FOR_ADDPI = 0x80190220;
        // "Not authorized to use the tax rule configuration group."
        public const uint XONLINE_E_CTP_BDK_E_NOT_AUTHORIZED_TAX_RULE_CONFIG_GROUP = 0x80190221;
        // "BlacklistToken found actions to take
        public const uint XONLINE_E_CTP_BDK_E_BLACKLIST_ACTION_NOT_PERFORMED = 0x80190222;
        // "BlacklistToken was called with invalid bstrSubscriptionAction parameter."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBSCRIPTION_ACTION = 0x80190223;
        // "Invalid distribution channel specified for token class part number."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_DISTRIBUTION_CHANNEL_NOT_FOUND = 0x80190224;
        // "Invalid length for token class part number."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LEN_PART_NUMBER = 0x80190225;
        // "nvalid length for SAP customer name."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LEN_SAP_CUST_NAME = 0x80190226;
        // "Invalid length for Support Vendor name."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LEN_SUPPORT_VENDOR_NAME = 0x80190227;
        // "Failed while inserting in partner_token_class table."
        public const uint XONLINE_E_CTP_BDK_E_INSERING_TOKEN_CLASS_PARTNER = 0x80190228;
        // "Token Part Number is currently associated with other token class please remove the association from the other token class and try again."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_PART_NUMBER_ASSOC_WITH_OTHER_TOKEN_CLASS = 0x80190229;
        // "A token is being delivered to the same service instance at this moment. Please retry."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_ALREADY_DELIVERED = 0x80190230;
        // "A Token passed in does not have an associated Distribution batch."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_DISTRIBUTION_BATCH_INVALID = 0x80190231;
        // "A Distribution Batch associated with the passed in Token is in inactive state."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_DISTRIBUTION_BATCH_INACTIVE = 0x80190232;
        // "A Distribution Program is in inactive state."
        public const uint XONLINE_E_CTP_BDK_E_DISTRIBUTION_PROGRAM_INACTIVE = 0x80190233;
        // "Failed while inserting in reconcile_history table."
        public const uint XONLINE_E_CTP_BDK_E_INSERTING_RECONCILE_HISTORY = 0x80190234;
        // "Specified Token is already issued."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_ALREADY_ISSUED = 0x80190235;
        // "Specified Token is already unissued
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_ALREADY_UNISSUED = 0x80190236;
        // "Failed to update the token issue status in token_instance table."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_ISSUE_UPDATE = 0x80190237;
        // "The input parameter combination does not match the system."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_COMBINATION = 0x80190238;
        // "Invalid Replacement Reason code specified."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REPLACEMENT_REASON_CODE = 0x80190239;
        // "The request failed because the maximum number of replacements for this sequence number have exceeded the threshold value."
        public const uint XONLINE_E_CTP_BDK_E_MAX_REPLACEMENT_REACHED = 0x80190240;
        // "Token Replacement failed due to unknown error."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_REPLACEMENT_FAILED = 0x80190241;
        // "Failed to update Token Distribution status."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_DISTRIBUTION_STATUS_UPDATE = 0x80190242;
        // "Signature does not belong to specified Token."
        public const uint XONLINE_E_CTP_BDK_E_SIGNATURE_TOKEN_MISMATCH = 0x80190243;
        // "Invalid Token Staus Name specified."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_STATUS_NAME = 0x80190244;
        // "Invalid distribution status to issue token."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TOKEN_DISTRIBUTION_STATUS = 0x80190245;
        // "Specified token is replaced token
        public const uint XONLINE_E_CTP_BDK_E_ALREADY_REPLACED_TOKEN = 0x80190246;
        // "Invalid Partner specified or the partner does not have permission to take action on specified token."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_ACTION_ACCESS_DENIED = 0x80190247;
        // "Specified partner does not exist."
        public const uint XONLINE_E_CTP_BDK_E_NOT_EXISTS_PARTNER = 0x80190248;
        // "Specified reseller PKPN is duplicated with the existing PKPN configured by PCT."
        public const uint XONLINE_E_CTP_BDK_E_DUPLICATED_PKPN_WITH_PCT = 0x80190249;
        // "Specified reseller token part number does not exist."
        public const uint XONLINE_E_CTP_BDK_E_NOT_EXISTS_PKPN = 0x80190250;
        // "Specified reseller token instance has already been blacklisted."
        public const uint XONLINE_E_CTP_BDK_E_RESELLER_TOKEN_BLACKLISTED = 0x80190251;
        // "Specified reseller token instance has already been consumed."
        public const uint XONLINE_E_CTP_BDK_E_RESELLER_TOKEN_CONSUMED = 0x80190252;
        // "Server internal error occurred."
        public const uint XONLINE_E_CTP_BDK_E_SERVER_INTERNAL_ERROR = 0x80190253;
        // "Specified reseller channel SKU is duplicated with the existing channel SKU configured by PCT."
        public const uint XONLINE_E_CTP_BDK_E_DUPLICATED_CHANNELSKU_WITH_PCT = 0x80190254;
        // "Percentage on ChannelSKU-PKPN mapping cannot be updated."
        public const uint XONLINE_E_CTP_BDK_E_CHANNELSKU_PKPN_PERCENTAGE_CANNOT_UPDATE = 0x80190255;
        // "ChannelSKU-PKPN mappings cannot be added after setup."
        public const uint XONLINE_E_CTP_BKE_E_CHANNELSKU_PKPN_MAPPING_CANNOT_ADD = 0x80190256;
        // "Sum of all PKPNs' percentage under one channel sku should be less than or equal 1."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PKPN_ALLOCATION = 0x80190257;
        // "The input token number in batch exceeds max allowerd number."
        public const uint XONLINE_E_CTP_BDK_E_EXCEEDS_MAX_TOKEN_INSTANCE = 0x80190258;
        // "Value for returnStatementSet parameter must be 0
        public const uint XONLINE_E_CTP_BDK_E_BAD_RETURN_STATEMENT_SET_INDICATOR = 0x80190259;
        // "The begin billing period is not valid for this account."
        public const uint XONLINE_E_CTP_BDK_E_BAD_BEGIN_BILLING_PERIOD = 0x80190260;
        // "The end billing period is not valid for this account."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_END_BILLING_PERIOD = 0x80190261;
        // "The billing period value cannot be negative."
        public const uint XONLINE_E_CTP_BDK_E_BILLING_PERIOD_NEGATIVE = 0x80190262;
        // "The end period must be greater than start period."
        public const uint XONLINE_E_CTP_BDK_E_BAD_START_END_BILLING_PERIOD = 0x80190263;
        // "The account history date cannot be greater than the current date."
        public const uint XONLINE_E_CTP_BDK_E_CURRENT_DATE_LESS_THAN_ACCOUNT_HISTORY_DATE = 0x80190264;
        // "Cannot pass null for all parameters."
        public const uint XONLINE_E_CTP_BDK_E_NO_NON_NULL_PARAMS = 0x80190265;
        // "The billing period value must be of the format YYYYMM (Y representing the year and M representing month)."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBSCRIPTION_BILLING_PERIOD = 0x80190266;
        // "The billing period value cannot be greater than the subscription duration (i.e. past subscription expiration)."
        public const uint XONLINE_E_CTP_BDK_E_BILLING_PERIOD_GREATER_THAN_SUBSCRIPTION_DURATION = 0x80190267;
        // "The offering guid passed in does not match offering guid on subscription."
        public const uint XONLINE_E_CTP_BDK_E_MISMATCH_SUB_ID_OFFER_GUID = 0x80190268;
        // "The event time stamp is too far in future."
        public const uint XONLINE_E_CTP_BDK_E_EVENT_TIMESTAMP_IN_THE_FUTURE = 0x80190269;
        // "The policy GuidID/Version combination supplied does not exist."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_POLICY_ID = 0x80190270;
        // "The offering specified does not support the country of payment instrument being used."
        public const uint XONLINE_E_CTP_BDK_E_OFFERING_PI_COUNTRY_MISMATCH = 0x80190271;
        // "Error inserting into table agreement_signature."
        public const uint XONLINE_E_CTP_BDK_E_INSERT_AGREEMENT_SIGNATURE = 0x80190272;
        // "Agreement for this subscription has already been signed by this user at a different time."
        public const uint XONLINE_E_CTP_BDK_E_AGREEMENT_ALREADY_SIGNED = 0x80190273;
        // "The specified policy has not been localized in the specified locale."
        public const uint XONLINE_E_CTP_BDK_E_LOCALE_NOT_SUPPORTED_FOR_POLICY = 0x80190274;
        // "The policy specified is valid but the version is incorrect."
        public const uint XONLINE_E_CTP_BDK_E_POLICY_DEAL_VERSION_MISMATCH = 0x80190275;
        // "The policy specified exists but is not valid on the deal/country combination of the supplied subscription."
        public const uint XONLINE_E_CTP_BDK_E_POLICY_DEAL_COUNTRY_MISMATCH = 0x80190276;
        // "The subscription was previously a wholesale subscription which was converted to a direct subscription and is now trying to be converted to wholesale again.  This is not allowed."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_CONVERT_BACK_TO_WHOLESALE = 0x80190277;
        // "A payment instrument cannot specified when the conversion mode is RENEW."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_SPECIFY_PI_DURING_RENEW = 0x80190278;
        // "Renewing from a perpetual offering is not allowed."
        public const uint XONLINE_E_CTP_BDK_E_NO_RENEWAL_FROM_PERPETUAL_OFFERING = 0x80190279;
        // "Tax Exempt Certificate Number is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TECERTIFICATENUMBER = 0x80190280;
        // "Conversions between wholesale offers are not allowed."
        public const uint XONLINE_E_CTP_BDK_E_NO_WHOLESALE_TO_WHOLESALE = 0x80190281;
        // "The status of the new payment instrument specified does not allow this operation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_NEW_PAYMENT_INSTRUMENT_STATUS = 0x80190282;
        // "Renewal does not exist."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_RENEWAL = 0x80190283;
        // "The length of phone number is greater than expected."
        public const uint XONLINE_E_CTP_BDK_E_ERROR_PHONE_STRING_TOOLONG = 0x80190284;
        // "The calling partner does not have access to the token class."
        public const uint XONLINE_E_CTP_BDK_E_ERROR_TOKEN_CLASS_ACCESS_DENIED = 0x80190285;
        // "Last administrator role on the account cannot be removed."
        public const uint XONLINE_E_CTP_BDK_E_LAST_ADMIN_ROLE = 0x80190286;
        // "The PUID is already being used as BillableAccountAdmin."
        public const uint XONLINE_E_CTP_BDK_E_PUID_USED_AS_BILLABLEACCOUNTADMIN = 0x80190287;
        // "Error updating member name."
        public const uint XONLINE_E_CTP_BDK_E_UPDATING_MEMBERNAME = 0x80190288;
        // "Object can have a maximum of 2000 roles."
        public const uint XONLINE_E_CTP_BDK_E_OBJECT_ROLE_LIMIT_EXCEEDED = 0x80190289;
        // "The allowable number of the delegate admins for an account has reached its limit."
        public const uint XONLINE_E_CTP_BDK_E_ACCOUNT_DELADMIN_ROLE_EXCEEDED = 0x80190290;
        // "Provisioning: Provision request malformed."
        public const uint XONLINE_E_CTP_PROVISION_E_MALFORMED_REQUEST = 0x80190291;
        // "Provisioning: Wrong input parameters."
        public const uint XONLINE_E_CTP_PROVISION_E_WRONG_INPUT_PARAMETERS = 0x80190292;
        // "Provisioning: Microsoft Provisioning Framework call failed. %1"
        public const uint XONLINE_E_CTP_PROVISION_E_MPF_CALL_FAILED = 0x80190293;
        // "Provisioning: Error during XML manipulation. %1"
        public const uint XONLINE_E_CTP_PROVISION_E_XML_OPERATION_ERROR = 0x80190294;
        // "Provisioning: MPF client instantiation failed. %1"
        public const uint XONLINE_E_CTP_PROVISION_E_MPF_CREATE = 0x80190295;
        // "Provisioning: General error in startup code. %1"
        public const uint XONLINE_E_CTP_PROVISION_E_CREATION = 0x80190296;
        // "The number of service instances in the provisioning request exceeds the configured limit."
        public const uint XONLINE_E_CTP_BDK_E_EXCEEDS_MAX_NUMBER_OF_SERVICE_INSTANCE_REQUESTS = 0x80190297;
        // "Invalid ZIP code."
        public const uint XONLINE_E_CTP_BDK_E_DBBADZIP = 0x80190298;
        // "The account has subscription(s) in non-cancelled state that require information that you are attempting to remove."
        public const uint XONLINE_E_CTP_BDK_E_REQUIRED_FIELD_MISSING_DUE_TO_SUBSCRIPTIONS = 0x80190299;
        // "The account requires additional attributes before performing the operation."
        public const uint XONLINE_E_CTP_BDK_E_ADDITIONAL_ACCOUNT_DATA_REQUIRED = 0x80190300;
        // "The referrer has already reffered the customer to this offer."
        public const uint XONLINE_E_CTP_BDK_E_ACCT_ALREADY_REFERRED = 0x80190301;
        // "There are no reward offers currently available in the system."
        public const uint XONLINE_E_CTP_BDK_E_REWARD_OFFER_NOT_PURCHASABLE = 0x80190302;
        // "Need to sign the agreement before continuing with the call."
        public const uint XONLINE_E_CTP_BDK_E_AGREEMENT_NOT_SIGNED = 0x80190303;
        // "The user has a violation on their payment instrument."
        public const uint XONLINE_E_CTP_BDK_E_ITEM_VIOLATION_EXISTS = 0x80190304;
        // "Title and/or category is not allowed for this offer."
        public const uint XONLINE_E_CTP_BDK_E_DYNAMIC_TITLE_AND_CATEGORY_CONFIGURATION = 0x80190305;
        // "Account has a pending transaction."
        public const uint XONLINE_E_CTP_BDK_E_PENDING_TRANSACTION = 0x80190306;
        // "Cannot update total."
        public const uint XONLINE_E_CTP_BDK_E_INCREMENT_TOTAL = 0x80190307;
        // "Resource does not belong to this object id."
        public const uint XONLINE_E_CTP_BDK_E_RES_NOT_BELONG_TO_OBJECT = 0x80190308;
        // "Payment instrument on the current subscription has a declining balance."
        public const uint XONLINE_E_CTP_BDK_E_DECLINING_BALANCE = 0x80190309;
        // "Duplicate tracking GUID."
        public const uint XONLINE_E_CTP_BDK_E_DUPLICATE_TRACKING_GUID = 0x80190310;
        // "Invalid credit card expiration date."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_EXPIRATION_DATE = 0x80190311;
        // "Invalid mandate status."
        public const uint XONLINE_E_CTP_BDK_E_UNKNOWN_MANDATE_STATUS = 0x80190312;
        // "Payment method of this type can't support the action"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PAYMENT_METHOD_TYPE = 0x80190313;
        // "Invalid input currency."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CURRENCY2 = 0x80190314;
        // "Invalid amount passed in as argument."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_AMOUNT = 0x80190315;
        // "Invalid billing period."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BILLING_PERIOD = 0x80190316;
        // "Invalid billing anniversary date."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ANNIV = 0x80190317;
        // "Invalid line item ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LINEITEM_ID = 0x80190318;
        // "Invalid line item status."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LINEITEM_STATUS = 0x80190319;
        // "The event type of the line item is invalid for this operation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_EVENT_TYPE = 0x80190320;
        // "Line item ID not associated with an open record."
        public const uint XONLINE_E_CTP_BDK_E_LINE_ITEM_ID_NOT_OPEN = 0x80190321;
        // "Line item has already been offset."
        public const uint XONLINE_E_CTP_BDK_E_LINEITEM_ALREADY_OFFSET = 0x80190322;
        // "Line item has already been Charged back."
        public const uint XONLINE_E_CTP_BDK_E_LINEITEM_ALREADY_CHARGED_BACK = 0x80190323;
        // "Offset amount must be greater than zero but less than or equal to original amount. %1"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OFFSET_AMOUNT = 0x80190324;
        // "Cannot offset line item that is soft- or hard-declined."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_OFFSET_HARD_SOFT_DECLINED = 0x80190325;
        // "Cannot offset line item which is cross SA and BSS transfered."
        public const uint XONLINE_E_CTP_BDK_E_LINEITEM_ALREADY_CROSS_TRANSFERED = 0x80190326;
        // "Amount has not been collected
        public const uint XONLINE_E_CTP_BDK_E_AMOUNT_NOT_COLLECTED_YET = 0x80190327;
        // "Cannot offset line item amount of zero."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_OFFSET_ZERO_AMOUNT = 0x80190328;
        // "The operation cannot be completed because an amount involved is in the process of being sent to the bank for collection."
        public const uint XONLINE_E_CTP_BDK_E_AMOUNT_IN_PROCESS = 0x80190329;
        // "Credit amount should not be zero."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CREDIT_AMOUNT = 0x80190330;
        // "Credit amount should not exceed the limit."
        public const uint XONLINE_E_CTP_BDK_E_CREDIT_AMOUNT_OVER_LIMIT = 0x80190331;
        // "The requested currency(JPY
        public const uint XONLINE_E_CTP_BDK_E_INVALID_AMOUNT_FOR_CURRENCY_2 = 0x80190332;
        // "Same event id already been used
        public const uint XONLINE_E_CTP_BDK_E_DUPLICATE_EVENT_ID = 0x80190333;
        // "Line items in the immediate_settle_in_progress state cannot be offset."
        public const uint XONLINE_E_CTP_BDK_E_OFFSET_IMM_SETTLE_IN_PROG = 0x80190334;
        // "Line item with this settlement amount status cannot be offset."
        public const uint XONLINE_E_CTP_BDK_E_SA_IN_STATE_UNOFFSETABLE = 0x80190335;
        // "this settlement amount status cannot be escheated."
        public const uint XONLINE_E_CTP_BDK_E_SA_IN_STATE_UNESCHEATABLE = 0x80190336;
        // "Offset amount should never exceed the original item amount."
        public const uint XONLINE_E_CTP_BDK_E_OFFSET_AMOUNT_GREATER_THAN_ORIGINAL = 0x80190337;
        // "The subscription is not active. The resource usage event is still being reported for the subscription."
        public const uint XONLINE_E_CTP_BDK_E_RES_BALANCE_CHANGE_ON_NONACTIVE_SUBS = 0x80190338;
        // "the payment instrument already has declines on it"
        public const uint XONLINE_E_CTP_BDK_E_PI_IN_DECLINE = 0x80190339;
        // "The operation is not allowed when there are Settlement Amounts in intermediate status."
        public const uint XONLINE_E_CTP_BDK_E_SA_IN_INTERMEDIATE_STATUS = 0x80190340;
        // "The specified settlement amount id is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SETTLEMENT_AMOUNT_ID = 0x80190341;
        // "This thread has an out-dated usage total it is trying to rate and write a billing transaction for threshold billing."
        public const uint XONLINE_E_CTP_BDK_E_MISMATCH_RATED_USAGE_TOTAL = 0x80190342;
        // "Value for returnStatementSet parameter must be 0
        public const uint XONLINE_E_CTP_BDK_E_BAD_RETURN_STATEMENT_SET_INDICATOR2 = 0x80190343;
        // "%1"
        public const uint XONLINE_E_CTP_BDK_E_ARITHMETIC_OVERFLOW_FOR_ADD_OR_UPDATE_USAGE = 0x80190344;
        // "Refund failed - line item was offset but original line item was never settled."
        public const uint XONLINE_E_CTP_BDK_E_REFUND_LINEITEM_NOT_SETTLED = 0x80190345;
        // "Specified resource balance has already been billed."
        public const uint XONLINE_E_CTP_BDK_E_RESOURCE_BALANCE_INACTIVE = 0x80190346;
        // "The number of units specified is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_NUMBER_OF_UNITS = 0x80190347;
        // "Usage category does not exist for this resource."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_USAGE_CATEGORY = 0x80190348;
        // "The prepaid resource balance is not sufficient for this usage event."
        public const uint XONLINE_E_CTP_BDK_E_INSUFFICIENT_PREPAID_BALANCE = 0x80190349;
        // "Financial reason code does not exist."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_FINANCIAL_REASON_CODE = 0x80190350;
        // "Offset of offset is not permitted through this API."
        public const uint XONLINE_E_CTP_BDK_E_OFFSET_OF_OFFSET_NOT_PERMITTED = 0x80190351;
        // "If offset is not to be shown by getstatement
        public const uint XONLINE_E_CTP_BDK_E_DONOTSHOWOFFSET_MISMATCHED_AMOUNT = 0x80190352;
        // "Invalid financial reason code passed for the offset usage API."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_FIN_REASON_CODE_FOR_OFFSET = 0x80190353;
        // "The line item is associated with a non-offsettable event action."
        public const uint XONLINE_E_CTP_BDK_E_EVENT_ACTION_NOT_OFFSETTABLE = 0x80190354;
        // "Action is not permitted for immediate settle of usage offers."
        public const uint XONLINE_E_CTP_BDK_E_IMMEDIATE_SETTLE_OF_USAGE_NOT_PERMITTED = 0x80190355;
        // "Resource offset is only allowed for usage."
        public const uint XONLINE_E_CTP_BDK_E_RESOURCE_OFFSET_ONLY_ALLOWED_FOR_USAGE = 0x80190356;
        // "Invalid Tax Refund Code."
        public const uint XONLINE_E_CTP_BDK_E_ERROR_PP_INVALID_TAX_REFUND_CODE = 0x80190357;
        // "The transaction confirmation number is already used on the account."
        public const uint XONLINE_E_CTP_BDK_E_DUPLICATE_TRANSACTION_CONFIRMATION_NUMBER = 0x80190358;
        // "The transaction does not exist."
        public const uint XONLINE_E_CTP_BDK_E_TRANSACTION_NOT_EXIST = 0x80190359;
        // "Invalid combination of cumulative authorized amount and cumulative reversed amount."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CUMULATIVE_AMOUNT = 0x80190360;
        // "The transaction event code is unknown."
        public const uint XONLINE_E_CTP_BDK_E_TRANSACTION_EVENT_UNKNOWN = 0x80190361;
        // "The transaction event code is not consistent."
        public const uint XONLINE_E_CTP_BDK_E_TRANSACTION_EVENT_INCONSISTENT = 0x80190362;
        // "Invalid sequence number reported in transaction event."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SEQUENCE_NUMBER = 0x80190363;
        // "Invalid vendor internal transaction id."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_VENDOR_TRANSACTION_ID = 0x80190364;
        // "Invalid rejection reason code."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REJECTION_REASON_CODE = 0x80190365;
        // "Invalid transaction status."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TRANSACTION_STATUS = 0x80190366;
        // "Invalid combination of cumulative authorized tax amount and cumulative reversed tax amount."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CUMULATIVE_TAX_AMOUNT = 0x80190367;
        // "Invalid merchant id."
        public const uint XONLINE_E_CTP_BDK_E_UNKNOWN_MERCHANT_ID = 0x80190368;
        // "Transaction has already been cancelled."
        public const uint XONLINE_E_CTP_BDK_E_TRANSACTION_ALREADY_CANCELLED = 0x80190369;
        // "Passport member name could not be added."
        public const uint XONLINE_E_CTP_BDK_E_PMN_INSERT_FAILURE = 0x80190370;
        // "Payment card number has been used multiple times."
        public const uint XONLINE_E_CTP_BDK_E_BADSAMECARDUSEDMULTIPLETIMES = 0x80190371;
        // "Payment instrument already assigned to account."
        public const uint XONLINE_E_CTP_BDK_E_PI_ALREADY_ON_ACCOUNT = 0x80190372;
        // "Passport ID can have a maximum of 100 roles."
        public const uint XONLINE_E_CTP_BDK_E_PUID_ROLE_LIMIT_EXCEEDED = 0x80190373;
        // "Too many fraud enticing purchases on the payment instrument"
        public const uint XONLINE_E_CTP_BDK_E_TOOMANY_FDE_PURCHASES = 0x80190374;
        // "Passport PUIDs associated with this tax Id has already reaches the maximum limit."
        public const uint XONLINE_E_CTP_BDK_E_TAX_ID_ASSOCIATION_LIMIT_EXCEEDED = 0x80190375;
        // "Access denied."
        public const uint XONLINE_E_CTP_BDK_E_NOPERMISSION = 0x80190376;
        // "Cannot remove self from object."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_REMOVE_SELF = 0x80190377;
        // "XML is either malformed or incorrect for this API."
        public const uint XONLINE_E_CTP_BDK_E_BADXML = 0x80190378;
        // "Comment text length must be between 1 and 512 characters."
        public const uint XONLINE_E_CTP_BDK_E_INVALIDCOMMENTSIZE = 0x80190379;
        // "Invalid cancellation mode."
        public const uint XONLINE_E_CTP_BDK_E_BADCANCELMODE = 0x80190380;
        // "Input parameter is the wrong size."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BUF_SIZE = 0x80190381;
        // "Invalid role."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ROLE = 0x80190382;
        // "Invalid Passport ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PPORT_ID = 0x80190383;
        // "Invalid argument."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ARG = 0x80190384;
        // "Unknown server failure. API name: %2
        public const uint XONLINE_E_CTP_BDK_E_UNKNOWN_SERVER_FAILURE = 0x80190385;
        // "Status must be ENABLED or SUSPENDED."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_STATUS_VALUE = 0x80190386;
        // "Filter must be BASE
        public const uint XONLINE_E_CTP_BDK_E_INVALID_FILTER = 0x80190387;
        // "Missing category."
        public const uint XONLINE_E_CTP_BDK_E_MISSING_CATEGORY = 0x80190388;
        // "Input field is too short."
        public const uint XONLINE_E_CTP_BDK_E_FIELD_TOO_SHORT = 0x80190389;
        // "Input field is too long."
        public const uint XONLINE_E_CTP_BDK_E_FIELD_TOO_LONG = 0x80190390;
        // "Invalid ZIP code."
        public const uint XONLINE_E_CTP_BDK_E_BADZIP = 0x80190391;
        // "Only one of these nodes should be passed."
        public const uint XONLINE_E_CTP_BDK_E_ONLYONENODE = 0x80190392;
        // "Input field length does not meet requirement."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_FIELD_LENGTH = 0x80190393;
        // "Only customer service representatives can invoke this API."
        public const uint XONLINE_E_CTP_BDK_E_CSR_AUTHZ_FAILED = 0x80190394;
        // "Caller is not an account administrator."
        public const uint XONLINE_E_CTP_BDK_E_NOT_ACCOUNT_ADMIN = 0x80190395;
        // "Delegate ID entered was invalid or not specified."
        public const uint XONLINE_E_CTP_BDK_E_DELEGATE_ID_UNSPECIFIED = 0x80190396;
        // "Requester Passport ID must be specified."
        public const uint XONLINE_E_CTP_BDK_E_REQUESTER_ID_UNSPECIFIED = 0x80190397;
        // "Boolean value must be 0 or 1"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_FLAG_VALUE = 0x80190398;
        // "Subscription service instance is inactive."
        public const uint XONLINE_E_CTP_BDK_E_PROVISIONING_INACTIVE_SUBSCRIPTION = 0x80190399;
        // "Invalid object."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OBJECT_ID = 0x80190400;
        // "Input field length of first name does not meet requirement."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_FIRSTNAME_FIELD_LENGTH = 0x80190401;
        // "Input field length of last name does not meet requirement."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LASTNAME_FIELD_LENGTH = 0x80190402;
        // "Input field length of address does not meet requirement."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ADDRESS_FIELD_LENGTH = 0x80190403;
        // "Calling partner is not registered in SPS database."
        public const uint XONLINE_E_CTP_BDK_E_PARTNERNOTINBILLING = 0x80190404;
        // "Rating error has occurred. Check the event log and the tracer."
        public const uint XONLINE_E_CTP_BDK_E_RATING_FAILURE = 0x80190405;
        // "BDKSVR2 started."
        public const uint XONLINE_E_CTP_BDK_SVR2_STARTED = 0x80190406;
        // "CSR call made."
        public const uint XONLINE_E_CTP_BDK_CSR_API_CALL_MADE = 0x80190407;
        // "CSR call attempt by non-CSR caller."
        public const uint XONLINE_E_CTP_BDK_E_CSR_CALL_FROM_NONCSR = 0x80190408;
        // "From and to payment instrument are not on the same account in TransferBalance."
        public const uint XONLINE_E_CTP_BDK_E_TRANS_BALANCE_MISMATCHING_ACCTS = 0x80190409;
        // "Invalid to payment instrument in TransferBalance."
        public const uint XONLINE_E_CTP_BDK_E_TRANS_BALANCE_TO_PI_INVALID = 0x80190410;
        // "Cannot transfer to same payment instrument in TransferBalance."
        public const uint XONLINE_E_CTP_BDK_E_TRANS_BALANCE_TO_SAME_PI = 0x80190411;
        // "Cannot transfer balances between payment instrument types."
        public const uint XONLINE_E_CTP_BDK_E_TRANS_BALANCE_NOT_ALLOW = 0x80190412;
        // "Internal database inconsistencies detected."
        public const uint XONLINE_E_CTP_BDK_E_INTERNAL_ERROR = 0x80190413;
        // "Payment instrument has outstanding balance."
        public const uint XONLINE_E_CTP_BDK_E_OUTSTANDING_BALANCE = 0x80190414;
        // "Invalid  data passed in ReferralData node. Verify that the node exists and that it contains valid XML (1-1024 characters)."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REFERRALDATA_XML = 0x80190415;
        // "Invalid GUID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_GUID = 0x80190416;
        // "Payment instrument type not supported for SettleBalance."
        public const uint XONLINE_E_CTP_E_UNSUPPORTED_PAYMENT_INSTRUMENT = 0x80190417;
        // "Subscription is inactive."
        public const uint XONLINE_E_CTP_BDK_E_SUBSCRIPTION_INACTIVE = 0x80190418;
        // "Payments can only be stopped for credit card and direct debit transactions."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PM_FOR_STOP_PAYMENTS = 0x80190419;
        // "Excessive number of usage events reported in one ReportUsageEvent() call."
        public const uint XONLINE_E_CTP_BDK_E_EXCEEDS_MAX_NUMBER_OF_USAGE_EVENTS = 0x80190420;
        // "Field cannot be updated."
        public const uint XONLINE_E_CTP_BDK_E_FIELD_NOT_UPDATEABLE = 0x80190421;
        // "Calling CancelSubscription with an end date and in compute-only mode is not supported."
        public const uint XONLINE_E_CTP_BDK_E_DEFERRED_COMPUTE_ONLY_NOT_SUPPORTED = 0x80190422;
        // "The SETTLE event should be the last event in the event list for ImportSettleBillingItems."
        public const uint XONLINE_E_CTP_BDK_E_SETTLE_SHOULD_BE_THE_LAST_EVENT = 0x80190423;
        // "Line item payment method is no longer valid."
        public const uint XONLINE_E_CTP_BDK_E_PAYMENT_METHOD_NO_LONGER_VALID = 0x80190424;
        // "Failed to process all usage events."
        public const uint XONLINE_E_CTP_BDK_E_PROCESS_USAGE_EVENTS = 0x80190425;
        // "Object ID does not contain account and subscription information."
        public const uint XONLINE_E_CTP_BDK_E_WRONG_OBJECT_ID_TYPE = 0x80190426;
        // "Field contains invalid characters for a phone number."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PHONE_VALUE = 0x80190427;
        // "Invalid amount."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_AMOUNT_VALUE = 0x80190428;
        // "Payment instrument ID and line item ID do not match."
        public const uint XONLINE_E_CTP_BDK_E_MISMATCH_ACCTID_IN_CLOSEBALANCE = 0x80190429;
        // "InternalAddComment failed. Escalate error to SPG development."
        public const uint XONLINE_E_CTP_BDK_E_INTERNAL_ADD_COMMENT_FAILED = 0x80190430;
        // "Immediate settle flag value not supported."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_IMMEDIATE_SETTLE_VALUE = 0x80190431;
        // "No eligible records were found for this call."
        public const uint XONLINE_E_CTP_BDK_E_NO_RECORDS_FOR_STOP_PAYMENTS = 0x80190432;
        // "Failed to update the settlement amount table with credit card authorization results. This needs to be escalated to SPG development."
        public const uint XONLINE_E_CTP_BDK_E_FAILED_SETTLEMENT_AMOUNT_UPDATE = 0x80190433;
        // "The supplied telenumeric string does not consist of digits exclusively or exceeds the maximum limit."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TELENUMERIC_STRING = 0x80190434;
        // "There are no matches for the requested information."
        public const uint XONLINE_E_CTP_BDK_E_NO_MATCH = 0x80190435;
        // "There are multiple matches for the requested information."
        public const uint XONLINE_E_CTP_BDK_E_MULTIPLE_MATCHES = 0x80190436;
        // "PUID entered was invalid."
        public const uint XONLINE_E_CTP_BDK_E_BAD_PUID = 0x80190437;
        // "ObjectId length must be 16."
        public const uint XONLINE_E_CTP_BDK_E_BAD_OBJECT_ID_LENGTH = 0x80190438;
        // "Start period can never be greater than End period."
        public const uint XONLINE_E_CTP_BDK_E_END_PERIOD_LESS_THAN_START_PERIOD = 0x80190439;
        // "Billing period length must be 6."
        public const uint XONLINE_E_CTP_BDK_E_BAD_BILLING_PERIOD_LENGTH = 0x80190440;
        // "Value for returnStatementSet parameter for GetStatement API must be 0
        public const uint XONLINE_E_CTP_BDK_E_BAD_RETURN_STATEMENT_SET = 0x80190441;
        // "The usage event date specified was invalid.  One possible reason is that it is too far in the future."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_USAGE_EVENT_DATE = 0x80190442;
        // "The default billing period returned was null
        public const uint XONLINE_E_CTP_BDK_E_NULL_DEFAULT_BILLING_PERIOD = 0x80190443;
        // "The start billing period is less than the currently available billing period."
        public const uint XONLINE_E_CTP_BDK_E_BAD_START_BILLING_PERIOD = 0x80190444;
        // "The end billing period is less than the currently available billing period."
        public const uint XONLINE_E_CTP_BDK_E_BAD_END_BILLING_PERIOD = 0x80190445;
        // "The new due date is in the past"
        public const uint XONLINE_E_CTP_BDK_E_NEW_DUE_DATE_IS_PAST = 0x80190446;
        // "The new due date is more than MAXIMUM DELAY days in the future than the original due date"
        public const uint XONLINE_E_CTP_BDK_E_NEW_DUE_DATE_THRESHOLD_PASSED = 0x80190447;
        // "If the applydeclineEffect is off
        public const uint XONLINE_E_CTP_BDK_E_NO_NEW_DUE_DATE_SPECIFIED = 0x80190448;
        // "Invalid transaction type"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TRANSACTION_TYPE = 0x80190449;
        // "Invalid reason code"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REASON_CODE = 0x80190450;
        // "Initialization of group SIDs from AD failed. It may indicate user group configuration is not correct or DNS failure."
        public const uint XONLINE_E_CTP_BDK_E_GROUP_SID_INITIALIZATION_FAILED = 0x80190451;
        // "This operation is not valid for wholesale payment instruments."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OPERATION_FOR_WHOLESALE_PI = 0x80190452;
        // "This operation is not valid for direct debit payment instrument."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OPERATION_FOR_DIRECT_DEBIT = 0x80190453;
        // "Adjustment amount exceeds the resource credit limit."
        public const uint XONLINE_E_CTP_BDK_E_EXCEEDS_RESOURCE_CREDIT_LIMIT = 0x80190454;
        // "Adjusting a resource balance is not allowed for subscriptions that are not active."
        public const uint XONLINE_E_CTP_BDK_E_ADJUST_RESOURCE_BALANCE_FOR_NONACTIVE_SUBS = 0x80190455;
        // "Failed to create mail record for account: %1."
        public const uint XONLINE_E_CTP_BDK_E_FAILED_TO_CREATE_MAIL_RECORD = 0x80190456;
        // "This MSNIA usage event is for a billing period that is not active
        public const uint XONLINE_E_CTP_BDK_E_MSNIA_LATE_USAGE = 0x80190457;
        // "Failed to write asynchronous immediate settlement failure into the audit db for account: %1."
        public const uint XONLINE_E_CTP_BDK_E_FAILED_TO_WRITE_TO_AUDIT_DB = 0x80190458;
        // "This offering is not configured as a referral offer."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REFERRAL_OFFER = 0x80190459;
        // "Reward referral XML is required as this is a referral based offer."
        public const uint XONLINE_E_CTP_BDK_E_REWARD_REFERRAL_XML_REQUIRED = 0x80190460;
        // "Referral PUID not found."
        public const uint XONLINE_E_CTP_BDK_E_REFERRER_NOT_IN_SYSTEM = 0x80190461;
        // "Referrer has exceeded the max number of referrals configured on the offer."
        public const uint XONLINE_E_CTP_BDK_E_REFERRER_EXCEEDED_MAX_REFERRALS_ON_OFFER = 0x80190462;
        // "The referrer does not have an Active or Locked account in the system."
        public const uint XONLINE_E_CTP_BDK_E_REFERRER_NOT_ACTIVE = 0x80190463;
        // "The referrer cannot refer self for the offer."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_REFER_SELF = 0x80190464;
        // "The referral xml has reward referral info but the offer is not configured for reward referrals."
        public const uint XONLINE_E_CTP_BDK_E_OFFER_NOT_CONFIGURED_FOR_REFERRAL = 0x80190465;
        // "The reward referral schema in the referral xml is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REWARD_REFFERAL_SCHEMA = 0x80190466;
        // "The referrer does not have any eligible offers configured for the reward."
        public const uint XONLINE_E_CTP_BDK_E_REFERRER_NOT_ELIGIBLE_FOR_REWARD_OFFER = 0x80190467;
        // "Invalid mandate status for SettleBalance."
        public const uint XONLINE_E_CTP_BDK_E_SETTLE_BALANCE_INVALID_MANDATE_STATUS = 0x80190468;
        // "More than one usage event reported to ReportSingleUsageEvent API"
        public const uint XONLINE_E_CTP_BDK_E_MULTIPLE_USAGE_EVENTS_REPORTED = 0x80190469;
        // "The reported usage is below the threshold in immediate settle usage."
        public const uint XONLINE_E_CTP_BDK_E_BELOW_IMMEDIATE_SETTLE_MINIMUM = 0x80190470;
        // "ReportUsage cannot be used for immediate settle of usage deals; use ReportSingleUsage."
        public const uint XONLINE_E_CTP_BDK_E_REPORT_USAGE_WITH_IMMEDIATE_SETTLE = 0x80190471;
        // "ReportUsage cannot be used for prepaid resource; use ReportSingleUsage."
        public const uint XONLINE_E_CTP_BDK_E_REPORT_USAGE_WITH_PREPAID = 0x80190472;
        // "ReportSingleUsage cannot be used with empty event set."
        public const uint XONLINE_E_CTP_BDK_E_NO_USAGE_EVENT_REPORTED = 0x80190473;
        // "The payment instrument type does not support immediate settlements"
        public const uint XONLINE_E_CTP_BDK_E_IMMEDIATE_SETTLE_NOT_AVAILABLE_FOR_PAYMENT_INSTRUMENT = 0x80190474;
        // "The reported resource and unit of measure do not match."
        public const uint XONLINE_E_CTP_BDK_E_RESOURCE_UNIT_OF_MEASURE_DO_NOT_MATCH = 0x80190475;
        // "Invalid  data passed in RedirectInputInfoXML node."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REDIRECT_INPUTINFO_XML = 0x80190476;
        // "Transaction cannot be cancelled."
        public const uint XONLINE_E_CTP_BDK_E_TRANSACTION_NOT_CANCELLABLE = 0x80190477;
        // "No CDs found."
        public const uint XONLINE_E_CTP_BDK_E_NO_CDS_FOUND = 0x80190478;
        // "Charge descriptor (e.g. credit card descriptor or support info) has invalid characters or length"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CHARGE_DESCRIPTOR = 0x80190479;
        // "This Wholesale payment instrument has no related wholesale partner."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_WHOLESALEPI = 0x80190480;
        // "This partner is not BOBO wholesale partner."
        public const uint XONLINE_E_CTP_BDK_E_NOT_BOBOPARTNER = 0x80190481;
        // "This BOBO wholesale partner has no entitle endpoint."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BOBOPARTNER = 0x80190482;
        // "The entitlement endpoint web service could not be reached"
        public const uint XONLINE_E_CTP_BDK_E_ENTITLEMENT_ENDPOINT_UNAVAILABLE = 0x80190483;
        // "The entitlement endpoint returned a validation failure"
        public const uint XONLINE_E_CTP_BDK_E_ENTITLEMENT_VALIDATION_FAILED = 0x80190484;
        // "The entitlement endpoint is invalid"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ENTITLEMENT_ENDPOINT = 0x80190485;
        // "Calling partner does not have permissions to access the sandboxed object"
        public const uint XONLINE_E_CTP_BDK_E_NOT_AUTHORIZED_TO_ACCESS_OBJECT = 0x80190486;
        // "Calling partner does not have permissions to call on behalf of this partner"
        public const uint XONLINE_E_CTP_BDK_E_UNABLE_TO_CALL_ON_BEHALF_OF = 0x80190487;
        // "Taxware error. Check the event log and the tracer."
        public const uint XONLINE_E_CTP_BDK_E_TAXWARE_FAILURE = 0x80190488;
        // "Address validation error. Check the event log and the tracer."
        public const uint XONLINE_E_CTP_BDK_E_ADDRESS_VALIDATION_FAILURE = 0x80190489;
        // "VERAZIP: Invalid ZIP code."
        public const uint XONLINE_E_CTP_BDK_E_ZIP_INVALID = 0x80190490;
        // "VERAZIP: Invalid state code."
        public const uint XONLINE_E_CTP_BDK_E_STATE_INVALID = 0x80190491;
        // "VERAZIP: Missing ZIP code or city name."
        public const uint XONLINE_E_CTP_BDK_E_ZIP_CITY_MISSING = 0x80190492;
        // "VERAZIP: Invalid state code/ZIP code combination."
        public const uint XONLINE_E_CTP_BDK_E_STATE_ZIP_INVALID = 0x80190493;
        // "VERAZIP: Invalid state code/city name combination."
        public const uint XONLINE_E_CTP_BDK_E_STATE_CITY_INVALID = 0x80190494;
        // "VERAZIP: Invalid state code/ZIP code/city name combinations. Both state code/ZIP code and state code/city name were incorrect."
        public const uint XONLINE_E_CTP_BDK_E_STATE_ZIP_CITY_INVALID = 0x80190495;
        // "VERAZIP: Invalid state code/ZIP code/city name combination."
        public const uint XONLINE_E_CTP_BDK_E_STATE_ZIP_CITY_INVALID2 = 0x80190496;
        // "VERAZIP: Invalid state code/ZIP code/city name combination."
        public const uint XONLINE_E_CTP_BDK_E_STATE_ZIP_CITY_INVALID3 = 0x80190497;
        // "VERAZIP: Invalid state code/ZIP code/city name combination. Verify that state code was passed."
        public const uint XONLINE_E_CTP_BDK_E_STATE_ZIP_CITY_INVALID4 = 0x80190498;
        // "Missing PayPalPayIn RedirectURL."
        public const uint XONLINE_E_CTP_BDK_E_REDIRECTURL_MISSING = 0x80190499;
        // "Invalid soft descriptor."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SOFT_DESCRIPTOR = 0x80190500;
        // "Failed to create billing agreement."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_CREATE_BILLING_AGREEMENT = 0x80190501;
        // "Failed to get payPal billing agreement details."
        public const uint XONLINE_E_CTP_BDK_E_GET_BADETAIL_FAILED = 0x80190502;
        // "Cannot update PayPalPayin payment method again."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_UPDATE_PAYPALPAYIN_PAYMENT_METHOD_AGAIN = 0x80190503;
        // "PayPal-Payin invalid filed value."
        public const uint XONLINE_E_CTP_BDK_E_PP_INVALID_FIELD_VALUE = 0x80190504;
        // "VERAZIP: Multiple counties exist for state code/ZIP code/city name combination."
        public const uint XONLINE_E_CTP_BDK_E_MULTIPLE_COUNTIES_FOUND = 0x80190505;
        // "VERAZIP: Invalid state code for ZIP code. Changed to correct state code."
        public const uint XONLINE_E_CTP_BDK_E_ZIP_INVALID_FOR_ENTERED_STATE = 0x80190506;
        // "VERAZIP: ZIP code has multiple city names."
        public const uint XONLINE_E_CTP_BDK_E_STATE_ZIP_COVERS_MULTIPLE_CITIES = 0x80190507;
        // "VERAZIP: City has multiple ZIP codes."
        public const uint XONLINE_E_CTP_BDK_E_MULTIPLE_CITIES_FOUND = 0x80190508;
        // "Incorrect city name length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_CITYNAME_LENGTH = 0x80190509;
        // "Incorrect country code length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_COUNTRYCODE_LENGTH = 0x80190510;
        // "Incorrect code length for state or province."
        public const uint XONLINE_E_CTP_BDK_E_BAD_STATECODE_LENGTH = 0x80190511;
        // "Incorrect zip code length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_ZIPCODE_LENGTH = 0x80190512;
        // "Incorrect product code length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_PRODUCTCODE_LENGTH = 0x80190513;
        // "Incorrect business location code length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_BUSINESSLOCATIONCODE_LENGTH = 0x80190514;
        // "Incorrect transaction date length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_TRANSACTIONDATE_LENGTH = 0x80190515;
        // "Incorrect VAT registration length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_VATREGISTRATION_LENGTH = 0x80190516;
        // "Incorrect currency code length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_CURRENCYCODE_LENGTH = 0x80190517;
        // "Incorrect WorldTax code length."
        public const uint XONLINE_E_CTP_BDK_E_BAD_WTCODE_LENGTH = 0x80190518;
        // "Invalid input parameter passed to TaxWare or VeraZip."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_INPUT_TO_TAXWARE_OR_VERAZIP = 0x80190519;
        // "The Vat ID provided is of invalid format."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_VATID_FORMAT = 0x80190520;
        // "The Vat ID provided is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_VATID_INVALID = 0x80190521;
        // "Input string contains unsupported characters."
        public const uint XONLINE_E_CTP_BDK_E_UNSUPPORTED_CHAR_EXIST = 0x80190522;
        // "Country code in Address does not match with the country code in Account Info."
        public const uint XONLINE_E_CTP_BDK_E_ERROR_COUNTRYCODE_MISMATCH = 0x80190523;
        // "A Country code is required in Account Info."
        public const uint XONLINE_E_CTP_BDK_E_ERROR_COUNTRYCODE_REQUIRED = 0x80190524;
        // "Token passed is Invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TOKEN_SPECIFIED = 0x80190525;
        // "The token is already blacklisted."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_ALREADY_BLACKLISTED = 0x80190526;
        // "The token is already un-blacklisted."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_ALREADY_UNBLACKLISTED = 0x80190527;
        // "The specified token has been blacklisted."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_BLACKLISTED = 0x80190528;
        // "The specified token belongs to a blacklisted token range."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_RANGE_BLACKLISTED = 0x80190529;
        // "The usage for the specified token has been exceeded."
        public const uint XONLINE_E_CTP_BDK_E_USAGE_COUNT_FOR_TOKEN_EXCEEDED = 0x80190530;
        // "Token Expiry date not set as may be duration based token was not activated correctly."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_EXPIRY_DATE_SET_AS_NULL = 0x80190531;
        // "Failed while consumption to create an entry in token_instance_deal_subscription table."
        public const uint XONLINE_E_CTP_BDK_E_FAILED_INSERTING_TOKEN_INS_DEAL_SUBS = 0x80190532;
        // "Not found non-active token range to be activated."
        public const uint XONLINE_E_CTP_BDK_E_ACTIVATE_TOKEN_RANGE_NOT_PRESENT = 0x80190533;
        // "The specified token has expired."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_EXPIRED = 0x80190534;
        // "The specified token cannot be used yet."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_NOT_STARTED = 0x80190535;
        // "The specified token has not been activated yet."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_RANGE_NOT_ACTIVE = 0x80190536;
        // "The reason code specified is not valid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BLACKLIST_HISTORY_REASON_CODE = 0x80190537;
        // "The specified action is in progress."
        public const uint XONLINE_E_CTP_BDK_E_TRACKING_GUID_NODATA = 0x80190538;
        // "The specified tracking has already been used"
        public const uint XONLINE_E_CTP_BDK_E_DUPLICATE_TOKEN_TRACKING_GUID = 0x80190539;
        // "The specified token has already been activated"
        public const uint XONLINE_E_CTP_BDK_E_ALREADY_ACTIVATED = 0x80190540;
        // "Committed status is not valid for this API."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_COMMITTED_STATUS = 0x80190541;
        // "The description specified is not valid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BLACKLIST_HISTORY_DESCRIPTION = 0x80190542;
        // "Blacklist Effective date passed was prior to the order creation date."
        public const uint XONLINE_E_CTP_BDK_E_BLACKLIST_EFFECTIVE_DATE_LESS_THAN_ORDER_CREATION_DATE = 0x80190543;
        // "The Token has been consumed."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_CONSUMED = 0x80190544;
        // "Part Number specified for the token import is not a valid part number for the associated token class."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PART_NUMBER_FOR_TOKEN_CLASS = 0x80190545;
        // "External reference id is too long or invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_EXTERNAL_REFERENCE_ID = 0x80190546;
        // "The token is already deactivated."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_ALREADY_DEACTIVATED = 0x80190547;
        // "Token Passed in for consumption is a replacement token for which PUID specified at the time of replacement does not match the account admin PUID."
        public const uint XONLINE_E_CTP_BDK_E_REPLACEMENT_TOKEN_PUID_MISMATCH = 0x80190548;
        // "Null parameter was passed for Token Class GUID during token class access verification."
        public const uint XONLINE_E_CTP_ERROR_NULL_INPUT_PARAMETER_TOKEN_CLASS_GUID = 0x80190549;
        // "The argument specified is not a valid bookmark."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BOOKMARK = 0x80190550;
        // "The max argument must be between 1 and 50."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_MAX = 0x80190551;
        // "Internal inconsistency in Token Database."
        public const uint XONLINE_E_CTP_BDK_E_INTERNAL_ERROR_TOKEN = 0x80190552;
        // "The version specified is not supported."
        public const uint XONLINE_E_CTP_BDK_E_UNSUPPORTED_VERSION = 0x80190553;
        // "The quantity specified is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_QUANTITY = 0x80190554;
        // "Invalid product type"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PRODUCT_TYPE = 0x80190555;
        // "The input item external id is duplicate"
        public const uint XONLINE_E_CTP_BDK_E_DUPLICATE_ITEM_EXTERNAL_ID = 0x80190556;
        // "No tax rule was returned for the specified country
        public const uint XONLINE_E_CTP_BDK_E_NO_TAX_RULE_CONFIGURED = 0x80190557;
        // "Fail to calculate tax"
        public const uint XONLINE_E_CTP_BDK_E_TAX_CALCULATION_FAILURE = 0x80190558;
        // "No tax info associated with the account"
        public const uint XONLINE_E_CTP_BDK_E_NO_ASSOCIATED_TAX_INFO = 0x80190559;
        // "Invalid tax calculation info."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_CALCULATION_INFO = 0x80190560;
        // "Tax inclusive calculation cannot be performed for US and CA."
        public const uint XONLINE_E_CTP_BDK_E_NO_TAX_INCLUSIVE_CALCULATION = 0x80190561;
        // "Invalid revenue sku."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REVENUE_SKU = 0x80190562;
        // "Invalid tax amount."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_AMOUNT = 0x80190563;
        // "Invalid tax rate."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_RATE = 0x80190564;
        // "Invalid billing mode."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BILLING_MODE = 0x80190565;
        // "Invalid item entry set."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ITEM_ENTRY_SET = 0x80190566;
        // "Failed to execute operation in billing component."
        public const uint XONLINE_E_CTP_BDK_E_BILLING_FAILURE = 0x80190567;
        // "Failed to execute operation in billing component
        public const uint XONLINE_E_CTP_BDK_E_BILLING_RETRYABLE_FAILURE = 0x80190568;
        // "The original order is is not specified."
        public const uint XONLINE_E_CTP_BDK_E_ORIGINAL_ORDER_ID_NOT_SPECIFIED = 0x80190569;
        // "No matching billing configuration for the specified partner
        public const uint XONLINE_E_CTP_BDK_E_NO_MATCHING_BILLING_CONFIGURATION = 0x80190570;
        // "Invalid billing reference id."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_BILLING_REFERENCE_ID = 0x80190571;
        // "The billing reference id has already been removed."
        public const uint XONLINE_E_CTP_BDK_E_BILLING_REFERENCE_ID_ALREADY_REMOVED = 0x80190572;
        // "Unable to retrieve event ID and billing impact for event."
        public const uint XONLINE_E_CTP_BDK_E_PROCESSIMPORT_OFFSET_LINE_MISSING_FIELD = 0x80190573;
        // "Unable to find line item matching event."
        public const uint XONLINE_E_CTP_BDK_E_PROCESSIMPORT_OFFSET_LINE_MISSING_MATCH_EVENT = 0x80190574;
        // "Cannot process if there is an offset of an offset."
        public const uint XONLINE_E_CTP_BDK_E_CANCELREFUND_OFFSET_OF_OFFSET = 0x80190575;
        // "This can't happen
        public const uint XONLINE_E_CTP_BDK_E_CANCELREFUND_BOTH_LINE_AND_RELATED_LINE = 0x80190575;
        // "The session key passed in does not pass validation checks."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SESSION_KEY = 0x80190577;
        // "This object ID is not entitled to get a deliverable token."
        public const uint XONLINE_E_CTP_BDK_E_NO_PRODUCT_KEY_FOR_OBJECT_ID = 0x80190578;
        // "The token cannot be issued
        public const uint XONLINE_E_CTP_BDK_E_PRODUCT_KEY_NOT_AVAILABLE = 0x80190579;
        // "Either PIN or Sequence number is required as input parameter to validate Token."
        public const uint XONLINE_E_CTP_BDK_E_PIN_OR_SEQ_REQUIRED = 0x80190580;
        // "Either Token Class Guid or Signature or Part Number should be specified for validating Token."
        public const uint XONLINE_E_CTP_BDK_E_INPUT_PARAM_MALFORMED = 0x80190581;
        // "The offset must be between -1 and 365 inclusive."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ADJUSTMENT_OFFSET = 0x80190582;
        // "Invalid item instance ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ITEM_INSTANCE_ID = 0x80190583;
        // "Invalid reason for reverse operation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REVERSE_REASON = 0x80190584;
        // "Only 1 item can be purchased at once."
        public const uint XONLINE_E_CTP_BDK_E_TOO_MANY_ITEMS_IN_PURCHASE = 0x80190585;
        // "PurchaseItem accepts only offers that are configured for item
        public const uint XONLINE_E_CTP_BDK_E_INVALID_OFFERING_TYPE = 0x80190586;
        // "The price specified must be a positive value."
        public const uint XONLINE_E_CTP_BDK_E_PRICE_IS_NEGATIVE = 0x80190587;
        // "Cannot pass in a price and/or currency because it is configured on the item."
        public const uint XONLINE_E_CTP_BDK_E_DYNAMIC_PRICE_CONFIGURATION = 0x80190588;
        // "The maximum allowable DMP point balance is exceeded."
        public const uint XONLINE_E_CTP_BDK_E_DMP_MAX_BALANCE_EXCEEDED = 0x80190589;
        // "Calling partner needs to add a currency because it is not pre-configured."
        public const uint XONLINE_E_CTP_BDK_E_CURRENCY_MISSING = 0x80190590;
        // "The user already has a pending purchase for for this item that must first be cancelled or completed."
        public const uint XONLINE_E_CTP_BDK_E_PENDING_ITEM_PURCHASE = 0x80190591;
        // "Unable to talk to DMP system."
        public const uint XONLINE_E_CTP_BDK_E_DMP_FLOW_NOT_ENABLED = 0x80190592;
        // "Item has been already reversed."
        public const uint XONLINE_E_CTP_BDK_E_ITEM_ALREADY_REVERSED = 0x80190593;
        // "Reversing an item that has not been fulfilled."
        public const uint XONLINE_E_CTP_BDK_E_ITEM_NOT_FULFILLED = 0x80190594;
        // "Unknown DMP error has occurred."
        public const uint XONLINE_E_CTP_BDK_E_DMP_UNKNOWN_ERROR = 0x80190595;
        // "Payment method type does not support operation."
        public const uint XONLINE_E_CTP_BDK_E_ACTION_NOT_APPLICABLE_FOR_PAYMENT_TYPE = 0x80190596;
        // "Redirect vendor returned an invalid CancelTransaction result."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CANCEL_TRANSACTION_RESULT = 0x80190597;
        // "CVM code Missing"
        public const uint XONLINE_E_CTP_BDK_E_CVM_MISSING = 0x80190598;
        // "A fre Trial cannot be purchased using an account. Use only the PUID"
        public const uint XONLINE_E_CTP_BDK_E_ACCOUNT_CANNOT_PURCHASE_FREE_TRIAL = 0x80190599;
        // "Countries in the billable account (in payment method XML) of the donor and the Points account of the beneficiary mismatch"
        public const uint XONLINE_E_CTP_BDK_E_DONOR_BENEFICIARY_COUNTRY_MISMATCH = 0x80190600;
        // "The donor and the beneficiary are the same."
        public const uint XONLINE_E_CTP_BDK_E_DONOR_BENEFICIARY_SAME = 0x80190601;
        // "The renewal does not exists."
        public const uint XONLINE_E_CTP_BDK_E_RENEWAL_DOES_NOT_EXISTS = 0x80190602;
        // "The token schedule rennewal exists for this offer."
        public const uint XONLINE_E_CTP_BDK_E_TOKEN_SCHEDULED_RENEWAL_EXISTS = 0x80190603;
        // "The event could not be queued to notification engine frequently."
        public const uint XONLINE_E_CTP_BDK_E_NOTIFICATION_QUEUE_EVENT_FAIL_FREQUENTLY = 0x80190604;
        // "Unknown notification client error."
        public const uint XONLINE_E_CTP_BDK_E_NOTIFICATION_CLIENT_UNKNOWN_ERROR = 0x80190605;
        // "Notification client initialization failure."
        public const uint XONLINE_E_CTP_BDK_E_NOTIFICATION_CLIENT_INIT_FAIL = 0x80190606;
        // "Notification client queue option is not well configured in tower db."
        public const uint XONLINE_E_CTP_BDK_E_NOTIFICATION_CLIENT_INVALID_QUEUE_OPTION = 0x80190607;
        // "Notification client performs too slow."
        public const uint XONLINE_E_CTP_BDK_E_NOTIFICATION_CLIENT_TOO_SLOW = 0x80190608;
        // "The event could not be queued to notification engine but not happens frequently."
        public const uint XONLINE_E_CTP_BDK_E_NOTIFICATION_QUEUE_EVENT_FAIL_NOT_FREQUENTLY = 0x80190609;
        // "The notification is not related to any partner subscriptions."
        public const uint XONLINE_E_CTP_BDK_E_NOTIFICATION_NO_RELATED_PARTNER_SUBS = 0x80190610;
        // "Specified Discount is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_DISCOUNT = 0x80190611;
        // "Could not insert into a discount table."
        public const uint XONLINE_E_CTP_BDK_E_INSERT_DISCOUNT = 0x80190612;
        // "Only one discount permitted per subscription."
        public const uint XONLINE_E_CTP_BDK_E_DISCOUNT_ALREADY_APPLIED = 0x80190613;
        // "Token is a discount coupon yet no discount was passed."
        public const uint XONLINE_E_CTP_BDK_E_DISCOUNT_REQUIRED_FOR_TOKEN = 0x80190614;
        // "Token is a discount coupon and cannot be associated with a deal."
        public const uint XONLINE_E_CTP_BDK_E_DISCOUNT_TOKEN = 0x80190615;
        // "Failed to insert record into discount_localize table."
        public const uint XONLINE_E_CTP_BDK_E_INSERT_DISCOUNT_LOCALIZE = 0x80190616;
        // "Per Account Usage limit was exceeded for discount."
        public const uint XONLINE_E_CTP_BDK_E_DISCOUNT_USAGE_EXCEEDED = 0x80190617;
        // "Token class and discount are not a valid combination."
        public const uint XONLINE_E_CTP_BDK_E_DISCOUNT_TOKEN_CLASS_MISMATCH = 0x80190618;
        // "Partner does not have access to the specified customer type"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CUSTOMER_TYPE_FOR_PARTNER = 0x80190619;
        // "Category should not be null."
        public const uint XONLINE_E_CTP_BDK_E_NULL_CATEGORY = 0x80190620;
        // "Account ID cannot be null."
        public const uint XONLINE_E_CTP_BDK_E_NULL_ACCOUNTID = 0x80190621;
        // "Subscription Ref ID cannot be null."
        public const uint XONLINE_E_CTP_BDK_E_NULL_SUBSCRIPTIONREFID = 0x80190622;
        // "Invalid Survey Result Code."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SURVEYRESULTCODE = 0x80190623;
        // "CD not found."
        public const uint XONLINE_E_CTP_BDK_E_CD_NOTFOUND = 0x80190624;
        // "Invalid Account ID."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ACCOUNTID = 0x80190625;
        // "Invalid AnonymousInfo Xml."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ANONYMOUS_INFO_XML = 0x80190626;
        // "Unsupported object type."
        public const uint XONLINE_E_CTP_BDK_E_UNSUPPORTED_OBJECT_TYPE = 0x80190627;
        // "Invalid Phone XML."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PHONE_XML = 0x80190628;
        // "Invalid requestor info. Valid Requestor Info has a size limit of 256 Characters."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_REQUESTOR_INFO = 0x80190629;
        // "There are pending transactions on this deal or subscription."
        public const uint XONLINE_E_CTP_BDK_E_PENDING_TRANSACTIONS = 0x80190630;
        // "The lineitem id and settlement id do not match"
        public const uint XONLINE_E_CTP_BDK_E_LINEITEM_SETTLEMENT_AMOUNT_NOT_MATCH = 0x80190631;
        // "Invalid original charge details"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ORIGINAL_CHARGE_DETAILS = 0x80190632;
        // "Partial Chargeback cannot be Processed"
        public const uint XONLINE_E_CTP_BDK_E_PARTIAL_CHAREGBACK = 0x80190633;
        // "Invalid lineitem id for reversal"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LINEITEM_ID_FOR_REVERSAL = 0x80190634;
        // "Invalid chargeback date. Chargeback date must greater or equals to original settlement date"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CHARGEBACK_DATE = 0x80190635;
        // "Invalid chargeback amount."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CHARGEBACK_AMOUNT = 0x80190636;
        // "Tax was already offset for this line item."
        public const uint XONLINE_E_CTP_BDK_E_ALREADY_OFFSET_TAX = 0x80190637;
        // "mappoint is not enabled for the country code."
        public const uint XONLINE_E_CTP_BDK_E_COUNTRY_CODE_MAPPOINT_NOT_ENABLED = 0x80190638;
        // "SCS had error connecting to mappoint due to some network problems."
        public const uint XONLINE_E_CTP_BDK_E_NETWORK_ERROR_CONNECTING_TO_MAPPOINT = 0x80190639;
        // "SCS had some internal error connecting that is preventing connection to mappoint."
        public const uint XONLINE_E_CTP_BDK_E_INTERNAL_ERROR_CONNECTING_TO_MAPPOINT = 0x80190640;
        // "Mappoint returned 0 addresses."
        public const uint XONLINE_E_CTP_BDK_E_ZERO_ADDRESSES_BY_MAPPOINT = 0x80190641;
        // "UNKNOWN ERROR in MAPPOINT API."
        public const uint XONLINE_E_CTP_BDK_E_UNKNOWN_ERROR = 0x80190642;
        // "UNKNOWN ERROR ENCOUNTERED."
        public const uint XONLINE_E_CTP_BDK_E_UPDATE_ADDRESS_UNKNOWN_ERROR = 0x80190643;
        // "Invalid AddressInfo Xml."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ADDRESSINFOXML = 0x80190644;
        // "Mappoint does not support Post Box Addresses currently."
        public const uint XONLINE_E_CTP_BDK_E_POST_BOX_ERROR_MAPPOINT = 0x80190645;
        // "The connection to Mappoint has timed out."
        public const uint XONLINE_E_CTP_BDK_E_MAPPOINT_CONNECTION_MAPPOINT = 0x80190646;
        // "Invalid Chargeback details provided as input"
        public const uint XONLINE_E_CTP_BDK_E_ERROR_INVALID_CHARGEBACK_INPUT_DETAILS = 0x80190647;
        // "Chargeback id not found"
        public const uint XONLINE_E_CTP_BDK_E_CHARGEBACK_NOT_FOUND = 0x80190648;
        // "Chargeback id did not match"
        public const uint XONLINE_E_CTP_BDK_E_CHARGEBACK_NOT_MATCH = 0x80190649;
        // "Double chargeback"
        public const uint XONLINE_E_CTP_BDK_E_DOUBLE_CHARGEBACK = 0x80190650;
        // "Invalid chargebacklineitem id"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CHARGEBACK_LINEITEM_ID = 0x80190651;
        // "Invalid reversal chargeback id"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CHARGEBACK_REVERSAL_ID = 0x80190652;
        // "Invalid chargeback for reversal chargeback id"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CHARGEBACK_ID_FOR_REVERSAL_CHARGEBACK_ID = 0x80190653;
        // "invalid lineitem id for chargeback id"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LINEITEM_ID_FOR_CHARGEBACK_ID = 0x80190654;
        // "invalid lineitem id"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_LINEITEM_TYPE = 0x80190655;
        // "Double chargeback for reversal"
        public const uint XONLINE_E_CTP_BDK_E_DOUBLE_CHARGEBACK_FOR_REVERSAL = 0x80190656;
        // "The country of the address is not supported at this time"
        public const uint XONLINE_E_CTP_BDK_E_COUNTRY_NOT_SUPPORTED = 0x80190657;
        // "SCS has temporarily disabled MAPPOINT support for this country"
        public const uint XONLINE_E_CTP_BDK_E_COUNTRY_MAPPOINT_DISABLED = 0x80190658;
        // "The input parameter is incorrect"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PARAMETER = 0x80190659;
        // "The input ratingrules is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_INPUT_RATINGRULE_DATA = 0x80190660;
        // "Invalid time conversion ratio for time extension."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TIME_CONVERSION_RATIO = 0x80190661;
        // "Invalid round day boundary for time extension."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ROUND_DAY_BOUNDARY = 0x80190662;
        // "Time extension is not supported for target subscription."
        public const uint XONLINE_E_CTP_BDK_E_TIME_EXTENSION_NOT_SUPPORTED = 0x80190663;
        // "The subscription status is invalid for committing subscription conversion."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBS_STATUS_FOR_COMMIT_CONVERT = 0x80190664;
        // "The subscription status is invalid for committing subscription creation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBS_STATUS_FOR_COMMIT_CREATESUBS = 0x80190665;
        // "Tax code is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_CODE = 0x80190666;
        // "Multiple charge or proration rating rule found."
        public const uint XONLINE_E_CTP_BDK_E_MULTIPLE_RATING_RULE_FOUND = 0x80190667;
        // "The subscription status is invalid for abandoning subscription conversion."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBS_STATUS_FOR_ABANDON_CONVERT = 0x80190668;
        // "The subscription status is invalid for abandoning subscription creation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SUBS_STATUS_FOR_ABANDON_CREATESUBS = 0x80190669;
        // "Tax included info is invalid."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TAX_INCLUDED = 0x80190670;
        // "Invalid description or price description."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_DESCRIPTION_PRICEDESC = 0x80190671;
        // "Renew mode of subscription conversion is not supported."
        public const uint XONLINE_E_CTP_BDK_E_RENEW_SUBSCRIPTION_NOT_SUPPORTED = 0x80190672;
        // "Invalid ChargebackID Generation."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_CHARGEBACK_ID = 0x80190673;
        // "Error when Chargeback Processing Failure."
        public const uint XONLINE_E_CTP_BDK_E_CHARGEBACK_PROCESSING_FAILURE = 0x80190674;
        // "Invalid Merchant Reference Number."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_MERCHANT_REFERENCE = 0x80190675;
        // "Error when any input details missing."
        public const uint XONLINE_E_CTP_BDK_E_CHARGEBACK_INFO_MISSING = 0x80190676;
        // "Error while recording chargeback/reversal in Chargeback History table."
        public const uint XONLINE_E_CTP_BDK_E_RECORD_CHARGEBACK_FAILED = 0x80190677;
        // "Double Chargeback Reversal"
        public const uint XONLINE_E_CTP_BDK_E_DOUBLE_CHARGEBACK_REVERSAL = 0x80190678;
        // "Chargeback Processing Reversal"
        public const uint XONLINE_E_CTP_BDK_E_REVERSAL_OF_PROCESSED_CHARGEBACK = 0x80190679;
        // "Payment instrument not associated with subscription"
        public const uint XONLINE_E_CTP_BDK_E_MISMATCH_PAYMENT_SUBSCRIPTION = 0x80190680;
        // "Subscription already converted or renewed"
        public const uint XONLINE_E_CTP_BDK_E_SUBSCRIPTION_ALREADY_CONVERTED_OR_RENEWED = 0x80190681;
        // "Merchant Reference Number missing"
        public const uint XONLINE_E_CTP_BDK_E_MERCHANT_REFERENCE_NUMBER_MISSING = 0x80190682;
        // "Invalid Encrypt Account number"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_ENCRYPT_ACCOUNT_NUMBER = 0x80190683;
        // "Subscription has been scheduled to renew"
        public const uint XONLINE_E_CTP_BDK_E_SUBSCRIPTION_SCHEDULED_RENEWAL = 0x80190684;
        // "Account holder's profile already exists."
        public const uint XONLINE_E_CTP_BDK_E_PROFILE_ALREADY_EXISTS = 0x80190685;
        // "Account holder's profile does not exist."
        public const uint XONLINE_E_CTP_BDK_E_PROFILE_DOES_NOT_EXIST = 0x80190686;
        // "Account does not have an address associated with it."
        public const uint XONLINE_E_CTP_BDK_E_ACCOUNT_WITHOUT_ADDRESS = 0x80190687;
        // "Payout preference (default) is not set."
        public const uint XONLINE_E_CTP_BDK_E_NO_PAYOUT_PREFERENCE = 0x80190688;
        // "Payout preference (default) can not be deleted."
        public const uint XONLINE_E_CTP_BDK_E_CAN_NOT_DELETE_DEFAULT_PAYOUT_PREFERENCE = 0x80190689;
        // "Invalid PayUserInfo XML."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_PAYUSERINFOXML = 0x80190690;
        // "Invalid UserProfile XML."
        public const uint XONLINE_E_CTP_BDK_E_INVALID_USERPROFILEXML = 0x80190691;
        // "Account ID must not be specified."
        public const uint XONLINE_E_CTP_BDK_E_CANNOT_SPECIFY_BILLABLE_ACCOUNT_ID = 0x80190692;
        // "Description length exceeded"
        public const uint XONLINE_E_CTP_BDK_E_DESCRIPTION_MAXLENGTH_EXCEEDED = 0x80190693;
        // "RiME returns Rejected"
        public const uint XONLINE_E_CTP_BDK_E_RIME_REJECTED = 0x80190694;
        // "Invalid Values were sent to RiME"
        public const uint XONLINE_E_CTP_BDK_E_RIME_INVALID_VALUE = 0x80190695;
        // "Referral code not found in SCS database"
        public const uint XONLINE_E_CTP_BDK_E_REFERRAL_CODE_NOT_FOUND = 0x80190696;
        // "Billing subsystem doesn't support line item id for processing chargeback"
        public const uint XONLINE_E_CTP_BDK_E_BSS_NOT_SUPPORTED_LINE_ITEM_ID = 0x80190697;
        // "Billing subsystem encountered internal error."
        public const uint XONLINE_E_CTP_BDK_E_BSS_INTERNAL_SERVER_ERROR = 0x80190698;
        // "Billing subsystem only
        public const uint XONLINE_E_CTP_BDK_E_BSS_INVALID_ORDER_STATUS = 0x80190699;
        // "Billing subsystem doesn't support partial chargeback."
        public const uint XONLINE_E_CTP_BDK_E_BSS_PARITAL_CHARGE_BACK = 0x80190700;
        // "Timeout when calling billing subsystem."
        public const uint XONLINE_E_CTP_BDK_E_BSS_TIMEOUT_ERROR = 0x80190701;
        // "There is no existing provisioning information to complete this call"
        public const uint XONLINE_E_CTP_ERROR_MISSING_PROV_INFO = 0x80190702;
        // "Invalid Resource Type"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_RESOURCE_TYPE = 0x80190703;
        // "fail when submit to payment provider"
        public const uint XONLINE_E_CTP_BDK_E_PAYMENT_PROVIDER_SUBMISSION_FAILED = 0x80190704;
        // "declined when submit to payment provider"
        public const uint XONLINE_E_CTP_BDK_E_PAYMENT_PROVIDER_SUBMISSION_DECLINED = 0x80190705;
        // "fail to encrypt file"
        public const uint XONLINE_E_CTP_BDK_E_ENCRYPTION_FAILURE = 0x80190706;
        // "BDK_E_DMP_FIRST"
        public const uint XONLINE_E_CTP_BDK_E_DMP_FIRST = 0x80190707;
        // "BDK_E_DMP_LAST"
        public const uint XONLINE_E_CTP_BDK_E_DMP_LAST = 0x80190708;
        // "Invalid target user information specified"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TARGET_USER_INFORMATION = 0x80190709;
        // "Invalid delegate user information"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_DELEGATE_USER_INFORMATION = 0x80190710;
        // "Invalid source information"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_SOURCE_USER_INFORMATION = 0x80190711;
        // "Invalid transaction Id"
        public const uint XONLINE_E_CTP_BDK_E_INVALID_TRANSACTION_INFORMATION = 0x80190712;
        // "Transaction information passed in does not match the information stored"
        public const uint XONLINE_E_CTP_BDK_E_NO_MATCHING_TRANSACTION = 0x80190713;
        // "Unable to find transaction in PENDING_PAYOUT state matching the input parameters"
        public const uint XONLINE_E_CTP_BDK_E_NO_MATCHING_PENDINGPAYOUT_TRANSACTION = 0x80190714;
        // "Unable to find transaction in PENDING state matching the input parameters"
        public const uint XONLINE_E_CTP_BDK_E_NO_MATCHING_PENDING_TRANSACTION = 0x80190715;
        // "BDK_E_ORDER_LAYER_FIRST"
        public const uint XONLINE_E_CTP_BDK_E_ORDER_LAYER_FIRST = 0x80190716;
        // "BDK_E_ORDER_LAYER_LAST"
        public const uint XONLINE_E_CTP_BDK_E_ORDER_LAYER_LAST = 0x80190717;
        // "BDK_E_TRANSACTION_LAYER_FIRST"
        public const uint XONLINE_E_CTP_BDK_E_TRANSACTION_LAYER_FIRST = 0x80190718;
        // "BDK_E_TRANSACTION_LAYER_LAST"
        public const uint XONLINE_E_CTP_BDK_E_TRANSACTION_LAYER_LAST = 0x80190719;
        // "Provisioning call from MPF to endpoint failed."
        public const uint XONLINE_E_CTP_BDK_E_PROVISIONING_MPF_CALL_FAILED = 0x80190720;
        // "Invalid adjustment date offset."
        public const uint XONLINE_E_CTP_BDK_E_PROVISIONING_INVALID_ADJUSTMENT_OFFSET = 0x80190721;
        // "Invalid arguments."
        public const uint XONLINE_E_CTP_BDK_E_PROVISIONING_INVALID_ARG = 0x80190722;
        // "Response file received but no request file sent for it."
        public const uint XONLINE_E_CTP_AU_E_NO_REQUEST_SENT = 0x80190723;
        // "CC Account Updater already run for the current day."
        public const uint XONLINE_E_CTP_AU_E_DUPLICATE_RUN = 0x80190724;
        // "Batch files are not configured properly: input
        public const uint XONLINE_E_CTP_AU_E_BAD_BATCH_FORMAT = 0x80190725;
        // "Could not archive inquiry / response file."
        public const uint XONLINE_E_CTP_AU_E_FAIL_TO_ARCHIVE = 0x80190726;
        // "Cannot generate Inquiry file."
        public const uint XONLINE_E_CTP_AU_E_FAIL_TO_GENERATE_INQUIRY_FILE = 0x80190727;
        // "Task for inquiry file generation ended: error(s) found(s) during process
        public const uint XONLINE_E_CTP_AU_E_INQUIRY_GENERATION_TASK_ENDED_UNSUCCESSFULLY = 0x80190728;
        // "Task for response file processing ended: error(s) found(s) during process
        public const uint XONLINE_E_CTP_AU_E_RESPONSE_PROCESS_TASK_ENDED_UNSUCCESSFULLY = 0x80190729;
        // "Task for response file processing ended: error(s) found(s) during process
        public const uint XONLINE_E_CTP_AU_E_UPDATE_PROCESS_TASK_ENDED_UNSUCCESSFULLY = 0x80190730;
        // "Task for request file sending ended: error(s) found(s) during process
        public const uint XONLINE_E_CTP_PP_E_REQUEST_PROCESS_TASK_ENDED_UNSUCCESSFULLY = 0x80190731;
        // "Task for response file processing ended: error(s) found(s) during process
        public const uint XONLINE_E_CTP_PP_E_RESPONSE_PROCESS_TASK_ENDED_UNSUCCESSFULLY = 0x80190732;
        // "SCS_E_CERT_INAVLID"
        public const uint XONLINE_E_CTP_SCS_E_CERT_INAVLID = 0x80190733;
        // "SCS_E_INAVLID_CALLING_PARTNER"
        public const uint XONLINE_E_CTP_SCS_E_INAVLID_CALLING_PARTNER = 0x80190734;
        // "BDK_E_RISK_EVALUATION_FAILED"
        public const uint XONLINE_E_CTP_BDK_E_RISK_EVALUATION_FAILED = 0x80190735;
        // "BDK_E_RISK_EVALUATION_EXCEPTION"
        public const uint XONLINE_E_CTP_BDK_E_RISK_EVALUATION_EXCEPTION = 0x80190736;
        // "BDK_E_RISK_EVALUATION_UNDEFINED"
        public const uint XONLINE_E_CTP_BDK_E_RISK_EVALUATION_UNDEFINED = 0x80190737;
        // "BDK_E_RISK_CONFIGURATION_ERROR"
        public const uint XONLINE_E_CTP_BDK_E_RISK_CONFIGURATION_ERROR = 0x80190738;
        // "BDK_E_RISK_NEXT"
        public const uint XONLINE_E_CTP_BDK_E_RISK_NEXT = 0x80190739;
        // "Risk Engine throw exception"
        public const uint XONLINE_E_CTP_BDK_E_RISK_ENGINE_EXCEPTION = 0x80190740;
        // "Risk Engine throw exception in argument validation"
        public const uint XONLINE_E_CTP_BDK_E_RISK_ARGUMENT_VALIDATION_FAILED = 0x80190741;
        // "Apartment number missing or not found"
        public const uint XONLINE_E_CTP_BDK_E_DAV_APARTMENT = 0x80190742;
        // "Insufficient address information"
        public const uint XONLINE_E_CTP_BDK_E_DAV_INSUFFICIENT = 0x80190743;
        // "House number or PO box not found"
        public const uint XONLINE_E_CTP_BDK_E_DAV_ID = 0x80190744;
        // "Multiple address matches found"
        public const uint XONLINE_E_CTP_BDK_E_DAV_MULTIPLE = 0x80190745;
        // "PO box identifier out of range"
        public const uint XONLINE_E_CTP_BDK_E_DAV_POBOX = 0x80190746;
        // "Route service identified out of range"
        public const uint XONLINE_E_CTP_BDK_E_DAV_ROUTE = 0x80190747;
        // "Street name not found"
        public const uint XONLINE_E_CTP_BDK_E_DAV_STREET = 0x80190748;
        // "Postal code not found"
        public const uint XONLINE_E_CTP_BDK_E_DAV_POSTAL = 0x80190749;
        // "Genreal address error"
        public const uint XONLINE_E_CTP_BDK_E_DAV_GENERAL = 0x80190750;
        // "Missing required address field(s)"
        public const uint XONLINE_E_CTP_BDK_E_DAV_MISSING_DATA = 0x80190751;
        // "Invalid address field(s)"
        public const uint XONLINE_E_CTP_BDK_E_DAV_INVALID_DATA = 0x80190752;
        // "System failure during address check"
        public const uint XONLINE_E_CTP_BDK_E_DAV_SYSTEM_FAILURE = 0x80190753;
        // "Timeout during DAV check"
        public const uint XONLINE_E_CTP_BDK_E_DAV_TIMEOUT = 0x80190754;
        // "Delivery Address Verification system is not available at this time"
        public const uint XONLINE_E_CTP_BDK_E_DAV_DISABLED = 0x80190755;
        // "The character set used for this transaction is not supported by the address verification service."
        public const uint XONLINE_E_CTP_BDK_E_DAV_INVALID_CHARSET = 0x80190756;
        // "BDK_E_RISK_LAST"
        public const uint XONLINE_E_CTP_BDK_E_RISK_LAST = 0x80190757;
        // "Soap request is invalid
        public const uint XONLINE_E_CTP_DMP_E_VALIDATION_ERROR = 0x80190758;
        // "Unknown Server Error."
        public const uint XONLINE_E_CTP_DMP_E_UNKNOWNSERVER_ERROR = 0x80190759;
        // "Server Configuration Problem."
        public const uint XONLINE_E_CTP_DMP_E_CONFIGURATION_ERROR = 0x80190760;
        // "A system internal error has occured."
        public const uint XONLINE_E_CTP_DMP_E_SYSTEM_INTERNAL_ERROR = 0x80190761;
        // "Invalid tenant ID input."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_TENANT = 0x80190762;
        // "The tracking guid does not match the api signature."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_API_SIGNATURE = 0x80190763;
        // "User already registered."
        public const uint XONLINE_E_CTP_DMP_E_USER_REGISTERED = 0x80190764;
        // "The request cannot be completed due to user state."
        public const uint XONLINE_E_CTP_DMP_E_REQUEST_CANNOT_BE_COMPLETED = 0x80190765;
        // "User is not registered."
        public const uint XONLINE_E_CTP_DMP_E_STATUS_UNREGISTERED = 0x80190766;
        // "The NextHandle parameter is invalid."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_NEXTHANDLE = 0x80190767;
        // "Date Range is not supported in the system."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_DATE_RANGE = 0x80190768;
        // "There is not sufficient balance to support this transaction."
        public const uint XONLINE_E_CTP_DMP_E_INSUFFICIENT_BALANCE = 0x80190769;
        // "The input data length is over system size limit."
        public const uint XONLINE_E_CTP_DMP_E_DATA_OVERLIMIT_ERROR = 0x80190770;
        // "The input item ExternalId is not unique within the items array."
        public const uint XONLINE_E_CTP_DMP_E_ITEM_UNIQUENESS_ERROR = 0x80190771;
        // "The item string input has invalid values."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_ITEM_VALUE = 0x80190772;
        // "Not all items included in this request are eligible for credit
        public const uint XONLINE_E_CTP_DMP_E_NOT_ALL_ITEMS_ELIGIBLE_FOR_CREDIT = 0x80190773;
        // "The confirmation id is invalid."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_CONFIRMATION_ID = 0x80190774;
        // "The SKU code is not supported."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_SKU = 0x80190775;
        // "The SKU Type is incorrect for the API."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_SKU_TYPE = 0x80190776;
        // "The promotional SKU has expired."
        public const uint XONLINE_E_CTP_DMP_E_PROMO_EXPIRED = 0x80190777;
        // "The user status is in requested state already."
        public const uint XONLINE_E_CTP_DMP_E_STATUS_NOT_CHANGED = 0x80190778;
        // "The user country is in requested state already."
        public const uint XONLINE_E_CTP_DMP_E_COUNTRY_NOT_CHANGED = 0x80190779;
        // "The transaction type passed in is not valid."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_TRANSACTION_TYPE = 0x80190780;
        // "The original transaction is not eligible for cancellation because it has all or partial credit on it."
        public const uint XONLINE_E_CTP_DMP_E_ORIGINAL_TRANSACTION_HAS_CREDIT = 0x80190781;
        // "The result point balance will exceed the policy max balance."
        public const uint XONLINE_E_CTP_DMP_E_MAX_BALANCE_EXCEEDED = 0x80190782;
        // "The point amount exceeds the policy max acquisition limit per transaction."
        public const uint XONLINE_E_CTP_DMP_E_MAX_ACQUISITION_EXCEEDED = 0x80190783;
        // "The user consumption per period of time would exceed the policy limit."
        public const uint XONLINE_E_CTP_DMP_E_MAX_CONSUMPTION_EXCEEDED = 0x80190784;
        // "There are no more points to distribute for this tenant sku combination."
        public const uint XONLINE_E_CTP_DMP_E_NO_MORE_PROMO_POINTS = 0x80190785;
        // "The system is busy
        public const uint XONLINE_E_CTP_DMP_E_PROMO_POINTS_UNAVAILIABLE = 0x80190786;
        // "The original record was not found
        public const uint XONLINE_E_CTP_DMP_E_ORIGINAL_TRANSACTION_NOT_FOUND = 0x80190787;
        // "The original transaction already is already debited."
        public const uint XONLINE_E_CTP_DMP_E_ORIGINAL_TRANSACTION_HAS_DEBIT = 0x80190788;
        // "The original transaction must be a PurchaseItem transaction type."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_TRANSACTION_TO_CREDIT = 0x80190789;
        // "The supplied reason code is invalid."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_REASON_CODE = 0x80190790;
        // "The promotional points user obtained would exceed the sku limit."
        public const uint XONLINE_E_CTP_DMP_E_PROMOTION_LIMIT_LIFE_MAX = 0x80190791;
        // "The requested state change is not allowed."
        public const uint XONLINE_E_CTP_DMP_E_STATUS_CHANGE_NOT_ALLOWED = 0x80190792;
        // "The property value did not change
        public const uint XONLINE_E_CTP_DMP_E_PROPERTY_VALUE_NOT_CHANGED = 0x80190793;
        // "Not all items eligible for offset."
        public const uint XONLINE_E_CTP_DMP_E_NOT_ALL_ITEMS_ELIGIBLE_FOR_OFFSET = 0x80190794;
        // "The confirmationId is required."
        public const uint XONLINE_E_CTP_DMP_E_MUST_SPECIFY_CONFIRMATION = 0x80190795;
        // "the confirmationId has to be null."
        public const uint XONLINE_E_CTP_DMP_E_CONFIRMATION_HAS_TO_BE_NULL = 0x80190796;
        // "Exchange type is not valid."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_EXCHANGE_TYPE = 0x80190797;
        // "The original transaction for creditbalance call must not be a subscription."
        public const uint XONLINE_E_CTP_DMP_E_CANNOT_CREDIT_SUBSCRIPTION = 0x80190798;
        // "Exchange price supplied does not match system rates."
        public const uint XONLINE_E_CTP_DMP_E_EXCHANGE_PRICE_MISMATCH = 0x80190799;
        // "Source Account is not in Active State for the Transaction."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_SOURCE_ACCOUNT = 0x80190800;
        // "Destination Account is not in Active State for the Transaction."
        public const uint XONLINE_E_CTP_DMP_E_INVALID_DESTINATION_ACCOUNT = 0x80190801;
        // "Source and Transfer Puid's are same."
        public const uint XONLINE_E_CTP_DMP_E_SOURCE_TRANSFER_PUIDS_SAME = 0x80190802;
        // "Source and Destination country code mismatch."
        public const uint XONLINE_E_CTP_DMP_E_COUNTRY_CODE_MISMATCH = 0x80190803;
        // "TransferBalance initiated within the no transfer window for the source account."
        public const uint XONLINE_E_CTP_DMP_E_SOURCETRANSFER_INITIATED_WITHIN_NO_TRANSFER_WINDOW = 0x80190804;
        // "TransferBalance initiated within the no transfer window for the target account."
        public const uint XONLINE_E_CTP_DMP_E_TARGETTRANSFER_INITIATED_WITHIN_NO_TRANSFER_WINDOW = 0x80190805;
        // "Transferred points balance exceeded the system transferred provisional max balance."
        public const uint XONLINE_E_CTP_DMP_E_MAX_BALANCE_TRANSFER_PROVISIONAL_EXCEEDED = 0x80190806;
        // "Transferred points balance exceeded the system transferred promotional max balance."
        public const uint XONLINE_E_CTP_DMP_E_MAX_BALANCE_TRANSFER_PROMOTIONAL_EXCEEDED = 0x80190807;
        // "TransferBalance doesnot support partial transfer
        public const uint XONLINE_E_CTP_DMP_E_PARTIAL_TRANSFER = 0x80190808;
        // "Source Puid cannot be zero for the Transaction."
        public const uint XONLINE_E_CTP_DMP_E_SOURCE_ZERO = 0x80190809;
        // "Destination Puid cannot be zero for the Transaction."
        public const uint XONLINE_E_CTP_DMP_E_DESTINATION_ZERO = 0x80190810;
        // "DelegateUser is not supported in Transfer Balance API"
        public const uint XONLINE_E_CTP_DMP_E_DELEGATE_NOT_SUPPORTED = 0x80190811;
        // "PMN does not exist"
        public const uint XONLINE_E_CTP_DMP_E_INVALID_PMN = 0x80190812;
        // "Invalid points distribution program."
        public const uint XONLINE_E_CTP_DMP_DP_INVALID_DISTRIBUTION_PROGRAM = 0x80190813;
        // "Invalid points distribution program calling partner."
        public const uint XONLINE_E_CTP_DMP_DP_INVALID_DISTRIBUTION_PROGRAM_CALLING_PARTNER = 0x80190814;
        // "Invalid points distribution program selling partner."
        public const uint XONLINE_E_CTP_DMP_DP_INVALID_DISTRIBUTION_PROGRAM_SELLING_PARTNER = 0x80190815;
        // "Invalid points distribution program SKU."
        public const uint XONLINE_E_CTP_DMP_DP_INVALID_DISTRIBUTION_PROGRAM_SKU = 0x80190816;
        // "Invalid points distribution program user."
        public const uint XONLINE_E_CTP_DMP_DP_INVALID_DISTRIBUTION_PROGRAM_USER = 0x80190817;
        // "User is not enrolled in the distribution program."
        public const uint XONLINE_E_CTP_DMP_DP_USER_NOT_ENROLLED = 0x80190818;
        // "User is disabled."
        public const uint XONLINE_E_CTP_DMP_E_USER_DISABLED = 0x80190819;
        // "The point amount acquired per period of time would exceed the policy limit."
        public const uint XONLINE_E_CTP_DMP_E_MAX_ACQUISITIONPERSPAN_EXCEEDED = 0x80190820;
        // "Risk check rejected"
        public const uint XONLINE_E_CTP_TRANSACTION_E_AUTHORIZATION_FAILED = 0x80190821;
        // "Invalid Subscription component response"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_SUBS_RESPONSE = 0x80190822;
        // "The line item has already been refunded."
        public const uint XONLINE_E_CTP_BILLING_E_LINEITEM_ALREADY_REFUND = 0x80190823;
        // "The transaction status is in an invalid status for this operation."
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_TRANSACTION_STATUS = 0x80190824;
        // "Either the request is not allowed of this partner or the partner information is invalid"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_CALLING_PARTER = 0x80190825;
        // "Invalid account status"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_ACCOUNT_STATUS = 0x80190826;
        // "Server encountered unspecified error."
        public const uint XONLINE_E_CTP_BILLING_E_INTERNAL_SERVER_ERROR = 0x80190827;
        // "The partial charge back is not supported"
        public const uint XONLINE_E_CTP_BILLING_E_PARITAL_CHARGE_BACK = 0x80190828;
        // "The passed in line item event id is not consistent with the server side record"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_LINE_ITEM_EVENT = 0x80190829;
        // "The passed in tracking guid is not consistent with the server side record"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_TRACKING_GUID = 0x80190830;
        // "Timeout when calling external component"
        public const uint XONLINE_E_CTP_TRANSACTION_E_EXTERNAL_TIMEOUT_ERROR = 0x80190831;
        // "The passed in tracking guid is not consistent with the server side record"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_TRACKING_GUID = 0x80190832;
        // "The payment method information is invalid or the action is not applicable for this payment method"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_PAYMENT_INSTRUMENT_DETAILS = 0x80190833;
        // "The passed in line item is not consistent with the server side record"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_LINE_ITEM = 0x80190834;
        // "The balance status is in an invalid status for this operation."
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_BALANCE_STATUS = 0x80190835;
        // "The partner payment reference is invalid"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_PARTNER_PAYMENT_REF = 0x80190836;
        // "Cannot get decline type for the decline code"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_DECLINE_CODE = 0x80190837;
        // "The line item has already been charged back."
        public const uint XONLINE_E_CTP_BILLING_E_LINEITEM_ALREADY_CHARGED_BACK = 0x80190838;
        // "The passed in balance id is not consistent with the server side record"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_BALANCE_ID = 0x80190839;
        // "The order status is in an invalid status for this operation."
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_ORDER_STATUS = 0x80190840;
        // "Unsupported server operation."
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_OPERATION = 0x80190841;
        // "Invalid Account component response"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_ACCOUNT_RESPONSE = 0x80190842;
        // "Unsupported server operation."
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_OPERATION = 0x80190843;
        // "Same trasaction was processed by other thread"
        public const uint XONLINE_E_CTP_TRANSACTION_E_TRANSACTION_RACE_CONDITION = 0x80190844;
        // "API request does not pass server side validation."
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_ARGUMENT = 0x80190845;
        // "Invalid PaymentMethod component response"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_PAYMENTMETHOD_RESPONSE = 0x80190846;
        // "The line item has already been transfered cross SA and BSS."
        public const uint XONLINE_E_CTP_BILLING_E_LINEITEM_ALREADY_CROSS_TRANSFERED = 0x80190847;
        // "The payment provider declined the transaction"
        public const uint XONLINE_E_CTP_BILLING_E_PAYMENT_PROVIDER_DECLINE = 0x80190848;
        // "Offset amount must be greater than zero but less than or equal to original amount"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_OFFSET_AMOUNT = 0x80190849;
        // "Server encountered unspecified error."
        public const uint XONLINE_E_CTP_TRANSACTION_E_INTERNAL_SERVER_ERROR = 0x80190850;
        // "The line item status is in an invalid status for this operation."
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_LINE_ITEM_STATUS = 0x80190851;
        // "Invalid DMP component response"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_DMP_RESPONSE = 0x80190852;
        // "The payment provider returned a retryable error."
        public const uint XONLINE_E_CTP_BILLING_E_PAYMENT_PROVIDER_RETRYABLE_ERROR = 0x80190853;
        // "Invalid soft descriptor."
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_SOFT_DESCRIPTOR = 0x80190854;
        // "The payment event type is unexpected in server side."
        public const uint XONLINE_E_CTP_BILLING_E_UNEXPECTED_PAYMENT_EVENT = 0x80190855;
        // "The merchant reference number is invalid."
        public const uint XONLINE_E_CTP_BILLING_E_UNRECOGNIZED_MRN = 0x80190856;
        // "Invalid partner certificate"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_PARTNER = 0x80190857;
        // "The payment provider returned an error."
        public const uint XONLINE_E_CTP_BILLING_E_PAYMENT_PROVIDER_ERROR = 0x80190858;
        // "Invalid Tax component response"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_TAX_RESPONSE = 0x80190859;
        // "Invalid risk check response"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_RISK_RESPONSE = 0x80190860;
        // "API request does not pass server side validation."
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_ARGUMENT = 0x80190861;
        // "The passed in order id is not consistent with the server side record"
        public const uint XONLINE_E_CTP_BILLING_E_INVALID_ORDER_ID = 0x80190862;
        // "Invalid Billing component response"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_BILLING_RESPONSE = 0x80190863;
        // "Invalid payment instrument status"
        public const uint XONLINE_E_CTP_TRANSACTION_E_INVALID_PAYMENT_INSTRUMENT_STATUS = 0x80190864;
        // "Currently DirectDebit Purchase API only supports purchase one and at least one new subscription"
        public const uint XONLINE_E_CTP_TRANSACTION_E_UNSUPPORTED_DD_OPERATION = 0x8015309A;

    }
}
  