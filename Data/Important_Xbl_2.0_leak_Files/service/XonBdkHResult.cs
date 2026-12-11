

//
// XonBdkErrorAutoGen.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// This is an auto-generated file. Please don't modify directly.
//
// This file defines constants for all of the BDK errors returned by SCS APIs and
// indicates whether the error is retryable and includes the supplied description.
//
// It is generated from the BdkError.xml file contained in public\ext\xonline-ext\SCS\$(SCS_SDK)\inc.
//

using System;

namespace xonline.common.service
{

    public partial struct HResult
    {
        // Null input parameter passed to a "ban" API.
        public const uint XONLINE_E_BILLING_BAN_NULL_INPUT_PARAMETER = 0x80167594;

        // Already banned.
        public const uint XONLINE_E_BILLING_ALREADY_BANNED = 0x80167599;

        // Not banned.
        public const uint XONLINE_E_BILLING_NOT_BANNED = 0x8016759E;

        // This account is banned.
        public const uint XONLINE_E_BILLING_BANNEDPERSON = 0x801675BC;

        // Country/currency/payment instrument type mismatch.
        public const uint XONLINE_E_BILLING_COUNTRY_CURRENCY_PI_MISMATCH = 0x801675C1;

        // Invalid payment instrument type.
        public const uint XONLINE_E_BILLING_INVALID_PAYMENT_INSTRUMENT_TYPE = 0x801675C8;

        // Invalid credit card type.
        public const uint XONLINE_E_BILLING_INVALID_CREDIT_CARD_TYPE = 0x801675CB;

        // Decryption failed. Verify that data is encrypted correctly.
        public const uint XONLINE_E_BILLING_DECRYPTION_FAILURE = 0x801675D0;

        // Payment instrument is banned.
        public const uint XONLINE_E_BILLING_BANNED_PAYMENT_INSTRUMENT = 0x801675C6;

        // Direct debit account validation failed.
        public const uint XONLINE_E_BILLING_INVALID_DD_ACCOUNT = 0x801675E4;

        // Concatenated direct debit account number exceeds 24 characters.
        public const uint XONLINE_E_BILLING_DD_CONCATENATED_STRING_LENGTH_EXCEEDS_24 = 0x801675E9;

        // Invalid credit card number.
        public const uint XONLINE_E_BILLING_INVALID_CREDIT_CARD_NUMBER = 0x80167530;

        // Credit card has already expired.
        public const uint XONLINE_E_BILLING_CREDIT_CARD_EXPIRED = 0x80167531;

        // Address verification failed.
        public const uint XONLINE_E_BILLING_AVS_FAILED = 0x8016760C;

        // Address verification through AVS did not provide a result.
        public const uint XONLINE_E_BILLING_NO_AVS_RESULT = 0x8016760D;

        // Payment Instrument authorization failed.
        public const uint XONLINE_E_BILLING_AUTHORIZATION_FAILED = 0x80167611;

        // Unable to connect to payment provider.
        public const uint XONLINE_E_BILLING_PAYMENT_PROVIDER_CONNECTION_FAILED = 0x8016761B;

        // Invalid country code.
        public const uint XONLINE_E_BILLING_DD_INVALID_COUNTRY = 0x8016762F;

        // Invalid account format.
        public const uint XONLINE_E_BILLING_DD_INVALID_ACCOUNT_FORMAT = 0x80167634;

        // Invalid bank code format.
        public const uint XONLINE_E_BILLING_DD_INVALID_BANKCODE_FORMAT = 0x80167639;

        // Invalid branch code format.
        public const uint XONLINE_E_BILLING_DD_INVALID_BRANCHCODE_FORMAT = 0x8016763E;

        // Invalid check digit format.
        public const uint XONLINE_E_BILLING_DD_INVALID_CHECKDIGIT_FORMAT = 0x80167643;

        // Account missing.
        public const uint XONLINE_E_BILLING_DD_ACCOUNT_MISSING = 0x80167648;

        // Bank code missing.
        public const uint XONLINE_E_BILLING_DD_BANKCODE_MISSING = 0x8016764D;

        // Branch code missing.
        public const uint XONLINE_E_BILLING_DD_BRANCHCODE_MISSING = 0x80167652;

        // Check digit missing.
        public const uint XONLINE_E_BILLING_DD_CHECKDIGIT_MISSING = 0x80167657;

        // Some fields have errors.
        public const uint XONLINE_E_BILLING_DD_ERROR_IN_FIELDS = 0x8016765C;

        // Invalid account code.
        public const uint XONLINE_E_BILLING_DD_INVALID_ACCOUNT_VALUE = 0x80167661;

        // Invalid bank code.
        public const uint XONLINE_E_BILLING_DD_INVALID_BANKCODE_VALUE = 0x80167666;

        // Invalid branch code.
        public const uint XONLINE_E_BILLING_DD_INVALID_BRANCHCODE_VALUE = 0x8016766B;

        // Invalid check digit.
        public const uint XONLINE_E_BILLING_DD_INVALID_CHECKDIGIT_VALUE = 0x80167670;

        // Account holder name not specified or it exceeds 35 characters.
        public const uint XONLINE_E_BILLING_DD_INVALID_ACCOUNT_HOLDER_NAME = 0x8016767A;

        // Soap call to provider failed.
        public const uint XONLINE_E_BILLING_DD_UNKNOWN_PROVIDER_FAILURE = 0x8016771F;

        // Payment provider connection timed out.
        public const uint XONLINE_E_BILLING_PAYMENT_PROVIDER_CONNECTION_TIMEOUT = 0x8016767F;

        // Transaction declined by payment provider.
        public const uint XONLINE_E_BILLING_TRANSACTION_DECLINED_BY_PAYMENT_PROVIDER = 0x80167680;

        // Payment provider error.
        public const uint XONLINE_E_BILLING_INVALID_INITIATE_TRANSACTION_RESULT = 0x80167681;

        // The wholesale partner specified is invalid.
        public const uint XONLINE_E_BILLING_INVALID_WHOLESALE_PARTNER = 0x80167684;

        // PI Not Supported in this version
        public const uint XONLINE_E_BILLING_PI_NOT_SUPPORTED = 0x80167693;

        // A fatal error occured updating the UPS entries for all PUIDs relating to i_billable_acct_id %1. This account should be investigated and the UPS entries for PUIDs attached to it should be updated manually.
        public const uint XONLINE_E_BILLING_UPS_NOT_UPDATED = 0x8016769D;

        // This branch will not support Direct Debit transactions.
        public const uint XONLINE_E_BILLING_DD_UNSUPPORTED = 0x801676A2;

        // Internal error, Return from MPF is not in XML format.
        public const uint XONLINE_E_BILLING_DD_MPF_NON_XML_RESPONSE = 0x801676A7;

        // Internal error, Return XML from MPF is not in correct format.
        public const uint XONLINE_E_BILLING_DD_MPF_INCORRECT_XML_FORMAT = 0x801676AC;

        // Global Collect error, Return from Global Collect is not in XML format.
        public const uint XONLINE_E_BILLING_DD_GC_NON_XML_RESPONSE = 0x801676B1;

        // Global Collect error, Return XML from Global Collect is not in correct format.
        public const uint XONLINE_E_BILLING_DD_GC_INCORRECT_XML_FORMAT = 0x801676B6;

        // Global collect failed to process this request, returned NOT OK result.
        public const uint XONLINE_E_BILLING_DD_GC_RETURNED_NOK_RESULT = 0x801676BB;

        // Direct Debit account Check performed by Global Collect is not complete for this account.
        public const uint XONLINE_E_BILLING_DD_GC_CHECK_INCOMPLETE = 0x801676C0;

        // Global Collect error, Return XML from Global Collect is not in correct format. Error in CHECKSPERFORMED node of the return XML.
        public const uint XONLINE_E_BILLING_DD_OPENING_GC_XML_CHECKSPERFORMED = 0x801676C5;

        // Global Collect error, Return XML from Global Collect is not in correct format. Data within CHECKSPERFORMED nodes are invalid.
        public const uint XONLINE_E_BILLING_DD_GC_XML_INVALID_CHECK_RESULT = 0x801676CA;

        // Global collect returned non null Reformatted Bank Code though the input Bank code was blank.
        public const uint XONLINE_E_BILLING_DD_GC_INVALID_RFBANKCODE = 0x801676CF;

        // Invalid payment instrument details.
        public const uint XONLINE_E_BILLING_INVALID_PAYMENT_INSTRUMENT_DETAILS = 0x801676D9;

        // Invalid ban reason code.
        public const uint XONLINE_E_BILLING_INVALID_BAN_REASON_CODE = 0x801676DE;

        // Invalid encrypted CVM code.
        public const uint XONLINE_E_BILLING_INVALID_CVM_CODE = 0x801676E3;

        // Unexpected CVM response code.
        public const uint XONLINE_E_BILLING_UNEXPECTED_CVM_RESPONSE_CODE = 0x801676E8;

        // CVM check failed.
        public const uint XONLINE_E_BILLING_CVM_FAILED = 0x801676ED;

        // Immediate settlement failed
        public const uint XONLINE_E_BILLING_IMMEDIATE_SETTLEMENT_FAILURE = 0x801676EE;

        // Frequency check failed.
        public const uint XONLINE_E_BILLING_FREQUENCY_CHECK_FAILED = 0x801676F2;

        // Invalid merchant index.
        public const uint XONLINE_E_BILLING_DD_INVALID_MERCHANT_INDEX = 0x801676F7;

        // Duplicate merchant reference.
        public const uint XONLINE_E_BILLING_DD_DUPLICATE_MRN = 0x801676FC;

        // Account validation failed.
        public const uint XONLINE_E_BILLING_DD_UNKNOWN_VALIDATION_FAILURE = 0x80167701;

        // Bank account type may not be specified for this country.
        public const uint XONLINE_E_BILLING_ROR_DD_BANK_ACCOUNT_TYPE_MUST_BE_NULL = 0x80167706;

        // Bank account type is required for this country.
        public const uint XONLINE_E_BILLING_ROR_DD_BANK_ACCOUNT_TYPE_MAY_NOT_BE_NULL = 0x8016770B;

        // Risk check failed.
        public const uint XONLINE_E_BILLING_DD_RISK_DECLINE = 0x80167715;

        // Unable to validate the tax ID.
        public const uint XONLINE_E_BILLING_UNABLE_TO_VALIDATE_TAX_ID = 0x80167724;

        // Number of updates allowed in a period has exceeded the maximum limit.
        public const uint XONLINE_E_BILLING_TAX_ID_UPDATE_ATTEMPTS_EXCEEDED = 0x80167729;

        // External vendor error.
        public const uint XONLINE_E_BILLING_EXTERNAL_VENDOR_ERROR = 0x8016772E;

        // Object is already in the specified state.
        public const uint XONLINE_E_BILLING_ALREADY_IN_SPECIFIED_STATE = 0x80169C41;

        // Required search criteria field missing. Either a phone number or both first name and last name is required.
        public const uint XONLINE_E_BILLING_MISSING_SEARCH_CRITERIA = 0x80169C44;

        // Required field missing.
        public const uint XONLINE_E_BILLING_REQUIRED_FIELD_MISSING = 0x80169C45;

        // The account has subscriptions.
        public const uint XONLINE_E_BILLING_ACTIVE_SUBSCRIPTIONS = 0x80169C46;

        // Unexpected field
        public const uint XONLINE_E_BILLING_UNEXPECTED_FIELD = 0x80169C47;

        // Invalid account source.
        public const uint XONLINE_E_BILLING_INVALID_ACCOUNT_SOUCE = 0x80169C4D;

        // Creation date/time cannot be later than current date/time.
        public const uint XONLINE_E_BILLING_INVALID_CREATION_DATE = 0x80169C4E;

        // No more tax exemptions are allowed for this account.
        public const uint XONLINE_E_BILLING_EXCEEDING_TAX_EXEMPT_LIMITS = 0x80169C55;

        // Generating next ID.
        public const uint XONLINE_E_BILLING_GENERATE_NEXT_ID = 0x80169C59;

        // State invalid for the country.
        public const uint XONLINE_E_BILLING_INVALID_STATE_FOR_COUNTRY = 0x80169C5F;

        // Country for address provided does not match existing country for account.
        public const uint XONLINE_E_BILLING_ADDRESS_COUNTRY_ACCOUNT_MISMATCH = 0x80169C61;

        // The offering requested is not available in the country of this account.
        public const uint XONLINE_E_BILLING_OFFERING_COUNTRY_ACCOUNT_MISMATCH = 0x80169C62;

        // Invalid account.
        public const uint XONLINE_E_BILLING_INVALID_BILLABLE_ACCOUNT_ID = 0x80169CC2;

        // Invalid account status.
        public const uint XONLINE_E_BILLING_INVALID_BILLABLE_ACCOUNT_STATUS_ID = 0x80169CC7;

        // Invalid phone type.
        public const uint XONLINE_E_BILLING_INVALID_PHONE_TYPE = 0x80169CD6;

        // Invalid offering.
        public const uint XONLINE_E_BILLING_INVALID_OFFERING_ID = 0x80169CE5;

        // The combination of data passed to PurchaseOffering is invalid for the scenario.
        public const uint XONLINE_E_BILLING_INVALID_PURCHASE_INPUT_DATA = 0x80169CE6;

        // UPS profile is missing either FirstName, LastName, Country or PMN
        public const uint XONLINE_E_BILLING_PUID_MISSING_ATTRIBUTE = 0x80169CE7;

        // Invalid country code.
        public const uint XONLINE_E_BILLING_INVALID_COUNTRY_CODE = 0x80169CEA;

        // Invalid address ID.
        public const uint XONLINE_E_BILLING_INVALID_ADDRESS_ID = 0x80169CEF;

        // Invalid payment instrument ID.
        public const uint XONLINE_E_BILLING_INVALID_PAYMENT_METHOD_ID = 0x80169CF9;

        // Cannot exceed max ownership for the payment instrument.
        public const uint XONLINE_E_BILLING_PI_EXECEED_MAX_OWNER_SHIP = 0x80169D03;

        // Subscription is already cancelled.
        public const uint XONLINE_E_BILLING_SUBSCRIPTION_ALREADY_CANCELED = 0x80169D08;

        // A delayed expire request is already pending and should not be requested again.
        public const uint XONLINE_E_BILLING_DELAYED_EXPIRE_ALREADY_PENDING = 0x80169D0A;

        // A delayed expire is not pending and cannot be undone.
        public const uint XONLINE_E_BILLING_DELAYED_EXPIRE_NOT_PENDING = 0x80169D0B;

        // A delayed expire is not support unless the subscription is active with no term commits.
        public const uint XONLINE_E_BILLING_DELAYED_EXPIRE_NOT_SUPPORTED = 0x80169D0C;

        // The value specified for the cancel option/date should be DELAYED_EXPIRE, UNDO_DELAYED_EXPIRE, IMMEDIATE_EXPIRE or IMMEDIATE_CANCEL.
        public const uint XONLINE_E_BILLING_INVALID_CANCEL_DATE = 0x80169D09;

        // Invalid subscription ID.
        public const uint XONLINE_E_BILLING_INVALID_SUBSCRIPTION_ID = 0x80169D0D;

        // Invalid period.
        public const uint XONLINE_E_BILLING_INVALID_PERIOD_TO_PROCESS = 0x80169D2B;

        // Invalid subscription status or invalid operation for the status.
        public const uint XONLINE_E_BILLING_INVALID_SUBSCRIPTION_STATUS = 0x80169D3A;

        // Account is inactive.
        public const uint XONLINE_E_BILLING_NON_ACTIVE_ACCOUNT = 0x80169D94;

        // VATIDs do not have an expiration date.
        public const uint XONLINE_E_BILLING_VATID_DOESNOTHAVEEXPDATE = 0x80169D95;

        // Expiration date was not specified.
        public const uint XONLINE_E_BILLING_TAXID_EXPDATE = 0x80169D96;

        // Invalid tax exemption type.
        public const uint XONLINE_E_BILLING_INVALID_TAX_EXEMPT_TYPE = 0x80169D97;

        // Invalid Tax Exempt Billable Account Id specified.
        public const uint XONLINE_E_BILLING_INVALID_TAX_EXEMPT_BILLABLE_ACCOUNT_ID = 0x80169D98;

        // No active subscription for adding a service instance.
        public const uint XONLINE_E_BILLING_NO_ACTIVE_SUBSCRIPTION = 0x80169D99;

        // Invalid service instance for adding a new user.
        public const uint XONLINE_E_BILLING_INVALID_SERVICE_INSTANCE = 0x80169D9E;

        // Failed to add a new user to a service instance.
        public const uint XONLINE_E_BILLING_ADD_USER_TO_SERVICE_INSTANCE = 0x80169DA3;

        // Status change not allowed.
        public const uint XONLINE_E_BILLING_INVALID_BILLABLEACCTSTATUS = 0x80169DA8;

        // No service instances available for the billable account.
        public const uint XONLINE_E_BILLING_SERVICE_INSTANCES_NONE = 0x80169DBC;

        // Account is already closed.
        public const uint XONLINE_E_BILLING_ACCOUNT_CLOSED = 0x80169DD1;

        // Period is already past.
        public const uint XONLINE_E_BILLING_BILLINGPERIOD_PAST = 0x80169DD6;

        // Invalid adjustment GUID.
        public const uint XONLINE_E_BILLING_INVALID_ADJUSTMENTGUID = 0x80169DD7;

        // Adjustment not applicable to the specified period.
        public const uint XONLINE_E_BILLING_INVALID_ADJUSMENT_FOR_PERIOD = 0x80169DD8;

        // Adjustment amount is too large.
        public const uint XONLINE_E_BILLING_ADJUSTMENT_TOOBIG = 0x80169DD9;

        // Adjustment amount is too small.
        public const uint XONLINE_E_BILLING_ADJUSTMENT_TOOSMALL = 0x80169DDB;

        // Invalid locale.
        public const uint XONLINE_E_BILLING_INVALID_LOCALE = 0x80169DE5;

        // Invalid customer type.
        public const uint XONLINE_E_BILLING_INVALID_CUSTOMER_TYPE = 0x80169DE6;

        // Invalid currency.
        public const uint XONLINE_E_BILLING_INVALID_CURRENCY = 0x80169DE7;

        // Date is already expired.
        public const uint XONLINE_E_BILLING_DATE_EXPIRED = 0x80169DE8;

        // GUID already exists.
        public const uint XONLINE_E_BILLING_GUID_EXISTS = 0x80169DEA;

        // Invalid violation ID.
        public const uint XONLINE_E_BILLING_INVALID_VIOLATION_ID = 0x80169DEC;

        // Violation ID is required.
        public const uint XONLINE_E_BILLING_MISSING_VIOLATION_ID = 0x80169DED;

        // De-provision service instances before proceeding.
        public const uint XONLINE_E_BILLING_NEEDTODEPROVISION = 0x80169DEF;

        // Partial conversion is already initiated.
        public const uint XONLINE_E_BILLING_PARTIALCONV_INITIATED = 0x80169DF0;

        // The currency of the account cannot be updated.
        public const uint XONLINE_E_BILLING_CANNOT_UPDATE_CURRENCY = 0x80169DF1;

        // Subscription is expected to be in the partial state.
        public const uint XONLINE_E_BILLING_PARTIALCONV_EXPECTED = 0x80169DF2;

        // Invalid category. Valid category name has a size limit of 50 characters.
        public const uint XONLINE_E_BILLING_INVALID_CATEGORY_NAME = 0x80169DF3;

        // Offering cannot be purchased.
        public const uint XONLINE_E_BILLING_OFFERING_NOT_PURCHASEABLE = 0x80169DF5;

        // Offering currency does not match account currency.
        public const uint XONLINE_E_BILLING_OFFERING_ACCOUNT_CURRENCY_MISMATCH = 0x80169DF6;

        // Offering does not support payment instrument type.
        public const uint XONLINE_E_BILLING_OFFERING_PAYMENT_INSTRUMENT_MISMATCH = 0x80169DF7;

        // Invalid date.
        public const uint XONLINE_E_BILLING_INVALID_DATE = 0x80169DF8;

        // Cannot exceed max ownership for the offering.
        public const uint XONLINE_E_BILLING_CANNOT_EXCEED_MAX_OWNERSHIP = 0x80169DF9;

        // Invalid resource ID.
        public const uint XONLINE_E_BILLING_INVALID_RESOURCE_ID = 0x80169E02;

        // Unit of measure reported in the usage event does not match the one in SPS.
        public const uint XONLINE_E_BILLING_UNIT_OF_MEASURE_MISMATCH = 0x80169E03;

        // Event date is before the subscription purchase date.
        public const uint XONLINE_E_BILLING_EVT_DATE_BEFORE_PURCHASE_DATE = 0x80169E04;

        // Offering invalid for the locale.
        public const uint XONLINE_E_BILLING_INVALID_OFFERING_FOR_LOCALE = 0x80169E05;

        // Offering is not a base offering.
        public const uint XONLINE_E_BILLING_NOT_A_BASE_OFFERING = 0x80169E06;

        // There is a scheduled renewal or pending conversion to an offer that does not support that payment instrument.
        public const uint XONLINE_E_BILLING_FUTURE_OFFERING_PAYMENT_INSTRUMENT_MISMATCH = 0x80169E08;

        // Offering is invalid for Country.
        public const uint XONLINE_E_BILLING_INVALID_OFFERING_FOR_COUNTRY = 0x80169E09;

        // The offering requested conflicts with an existing subscription on this account.
        public const uint XONLINE_E_BILLING_MEG_CONFLICT = 0x80169E0A;

        // Account state does not allow this operation.
        public const uint XONLINE_E_BILLING_INVALID_ACCOUNT_STATUS = 0x80169E16;

        // Payment instrument has active subscriptions.
        public const uint XONLINE_E_BILLING_ACTIVE_SUBSCRIPTIONS_EXIST = 0x80169E1B;

        // The account has billing charges.
        public const uint XONLINE_E_BILLING_EXISTING_BILLING_ACTIVITY = 0x80169E1C;

        // Subscription is in an invalid state for this operation.
        public const uint XONLINE_E_BILLING_INVALID_SUBSCRIPTION_STATUS_FOR_OPERATION = 0x80169E20;

        // Primary phone required for payment instruments.
        public const uint XONLINE_E_BILLING_PRIMARY_PHONE_REQUIRED = 0x80169E25;

        // Account requires an e-mail address for this operation.
        public const uint XONLINE_E_BILLING_EMAIL_REQUIRED = 0x80169E2A;

        // To perform this operation, the account should be closed.
        public const uint XONLINE_E_BILLING_ACCOUNT_NOT_CLOSED = 0x80169E2B;

        // Invalid violation ID.
        public const uint XONLINE_E_BILLING_INVALID_VIOLATION = 0x80169E13;

        // Subscription is cancelled and cannot change status.
        public const uint XONLINE_E_BILLING_SUBSCRIPTION_IS_CANCELLED = 0x80169E14;

        // Subscription has no violations.
        public const uint XONLINE_E_BILLING_NO_VIOLATION = 0x80169E15;

        // Subscription has violations.
        public const uint XONLINE_E_BILLING_EXISTS_VIOLATION = 0x80169E17;

        // Invalid Service Component Id was passed.
        public const uint XONLINE_E_BILLING_INVALID_SERVICE_COMPONENT_ID = 0x80169E32;

        // End date is already past.
        public const uint XONLINE_E_BILLING_END_DATE_IN_THE_PAST = 0x80169E33;

        // End date passed in is later than the latest allowable end date for this subscription.
        public const uint XONLINE_E_BILLING_END_DATE_BEYOND_MAX = 0x80169E34;

        // Violation is already set.
        public const uint XONLINE_E_BILLING_VIOLATION_ALREADY_SET = 0x80169E3E;

        // Violation ID not set.
        public const uint XONLINE_E_BILLING_NO_VIOLATION_SET = 0x80169E43;

        // Either there is no path between the current offering and the target offering or the path does not match the calling mode (Convert or Renew).
        public const uint XONLINE_E_BILLING_INVALID_CONVERSION = 0x80169E4D;

        // Subscription is not in the partial state.
        public const uint XONLINE_E_BILLING_SUBS_NOT_INTERMEDIATE = 0x80169E4E;

        // Offering is not published.
        public const uint XONLINE_E_BILLING_OFFERING_NOT_PUBLISHED = 0x80169E52;

        // Service instances must be de-provisioned to proceed.
        public const uint XONLINE_E_BILLING_CONVERSION_NEEDTODEPROVISION = 0x80169E53;

        // Invalid mandate status.
        public const uint XONLINE_E_BILLING_INVALID_MANDATE_STATUS = 0x80169E57;

        // Payment instrument status is already GOOD.
        public const uint XONLINE_E_BILLING_PI_ALREADY_GOOD = 0x80169E61;

        // Payment instrument status is already DECLINED.
        public const uint XONLINE_E_BILLING_PI_ALREADY_DECLINED = 0x80169E66;

        // Payment instrument status is DISABLED and cannot be changed.
        public const uint XONLINE_E_BILLING_PI_IS_DISABLED = 0x80169E6B;

        // SAP Number is required for Invoice PI.
        public const uint XONLINE_E_BILLING_INVOICEPI_SAP_NUMBER_REQUIRED = 0x80169E70;

        // Invoice XML was invalid.
        public const uint XONLINE_E_BILLING_INVALID_INVOICE_INFO_XML = 0x80169E71;

        // Max Limit for this PI Type within account reached.
        public const uint XONLINE_E_BILLING_MAX_PI_PER_ACCOUNT_REACHED = 0x8016AD81;

        // PI country does not match Account country.
        public const uint XONLINE_E_BILLING_PI_ACCOUNT_COUNTRY_MISMATCH = 0x80169E77;

        // An error occured. Try again later.
        public const uint XONLINE_E_BILLING_ERROR_OCCURRED_TRY_LATER = 0x80169E78;

        // An error occured.
        public const uint XONLINE_E_BILLING_ERROR_OCCURRED = 0x80169E79;

        // Payment instrument exists or the payment instrument status is invalid or does not allow the operation.
        public const uint XONLINE_E_BILLING_INVALID_PAYMENT_INSTRUMENT_STATUS = 0x80169E7F;

        // Invalid offering GUID.
        public const uint XONLINE_E_BILLING_INVALID_OFFERING_GUID = 0x80169E84;

        // Offering requires a payment instrument.
        public const uint XONLINE_E_BILLING_OFFERING_REQUIRES_PI = 0x80169E89;

        // Offering cannot be purchased because it has delayed provisioning components.
        public const uint XONLINE_E_BILLING_DELAYED_PROVISIONING_COMPONENTS_EXIST = 0x80169E93;

        // Invalid currency format.
        public const uint XONLINE_E_BILLING_INVALID_AMOUNT_FOR_CURRENCY = 0x80169E99;

        // Invalid e-mail address.
        public const uint XONLINE_E_BILLING_INVALID_EMAIL_ADDRESS = 0x80169EA2;

        // Invalid tax exemption status.
        public const uint XONLINE_E_BILLING_INVALID_TAX_EXEMPT_STATUS = 0x80169EAC;

        // No valid tax exemption certificates exist for the account.
        public const uint XONLINE_E_BILLING_NO_VALID_TAX_EXEMPTION = 0x80169EAD;

        // Invalid tax exemption status change.
        public const uint XONLINE_E_BILLING_INVALID_TAX_EXEMPT_STATUS_CHANGE = 0x80169EB1;

        // The status of the old payment instrument does not allow this operation.
        public const uint XONLINE_E_BILLING_INVALID_OLD_PAYMENT_INSTRUMENT_STATUS = 0x80169EB6;

        // The specified start period is invalid.
        public const uint XONLINE_E_BILLING_INVALID_START_PERIOD = 0x80169EC4;

        // The specified end period is invalid.
        public const uint XONLINE_E_BILLING_INVALID_END_PERIOD = 0x80169EC5;

        // The specified Detailed level is invalid.
        public const uint XONLINE_E_BILLING_INVALID_DETAILEDLEVEL = 0x80169EC6;

        // Difference between BeginDate and EndDate is more than 6 months
        public const uint XONLINE_E_BILLING_EXCEED_DATERANGE_LIMIT = 0x80169EC7;

        // Begin Date can never be greater than EndDate
        public const uint XONLINE_E_BILLING_WRONG_DATERANGE = 0x80169EC8;

        // Begin date is not valid
        public const uint XONLINE_E_BILLING_INVALID_BEGIN_DATE = 0x80169EC9;

        // End date is not valid
        public const uint XONLINE_E_BILLING_INVALID_END_DATE = 0x80169ECB;

        // End date is greater than the current date
        public const uint XONLINE_E_BILLING_END_DATE_GREATER_THAN_CURRENT_DATE = 0x80169ECC;

        // SPS is in compute-only mode.
        public const uint XONLINE_E_BILLING_COMPUTE_ONLY = 0x80169ECA;

        // Detected that month(s) were missed in periodic processing.
        public const uint XONLINE_E_BILLING_MISSED_PROCESSING_PERIOD = 0x80169F33;

        // Subscription is not expired.
        public const uint XONLINE_E_BILLING_SUBSCRIPTION_NOT_EXPIRED = 0x80169F43;

        // Subscription can no longer be reinstated.
        public const uint XONLINE_E_BILLING_TOOLATE_REINSTATE = 0x80169F44;

        // Only a single Referral node may be passed in to this API.
        public const uint XONLINE_E_BILLING_EXTRA_REFERRAL_DATA = 0x80169F47;

        // bstrReferralIDSetXML parameter must be left empty for this API.
        public const uint XONLINE_E_BILLING_NO_REFERRAL_UPDATES_ALLOWED = 0x80169F4C;

        // Cannot schedule a new renewal because there exists already a free renewal on the subscription.
        public const uint XONLINE_E_BILLING_FREE_SCHEDULED_RENEWAL_EXISTS = 0x80169F4D;

        // Cannot convert a deal with multiple components with delayed provisioning.
        public const uint XONLINE_E_BILLING_DEAL_HAS_MULTIPLE_DELAYED_COMPONENTS = 0x80169F4E;

        // The specified cobrand is invalid.
        public const uint XONLINE_E_BILLING_INVALID_COBRAND = 0x80169F56;

        // This operation is not valid for wholesale subscriptions.
        public const uint XONLINE_E_BILLING_INVALID_OPERATION_FOR_WHOLESALE_SUBSCRIPTION = 0x80169F65;

        // HCI not valid for Account Id.
        public const uint XONLINE_E_BILLING_HCI_NOT_VALID = 0x80169F83;

        // Taiwan users cannot opt out of hard copy tax invoices.
        public const uint XONLINE_E_BILLING_CANT_STOP_TAIWAN_TAXINV = 0x80169F85;

        // Adjusting a resource balance is not allowed for subscriptions that are not active.
        public const uint XONLINE_E_BILLING_RESOURCE_BALANCE_CHANGE_ON_NONACTIVE_SUBS = 0x80169FB5;

        // The type of the token specified was invalid.
        public const uint XONLINE_E_BILLING_INVALID_TOKEN_TYPE = 0x8016A00A;

        // The token Id specified is not valid for the given offering.
        public const uint XONLINE_E_BILLING_TOKEN_NOT_VALID_FOR_OFFERING = 0x8016A04B;

        // Deal Token mapping currently not present in the system to be marked as invalid.
        public const uint XONLINE_E_BILLING_DEAL_TOKEN_MAPPING_NOT_PRESENT = 0x8016A04C;

        // Maximum consumption count per user reached.
        public const uint XONLINE_E_BILLING_MAXIMUM_CONSUMPTION_COUNT_PER_USER_REACHED = 0x8016A00B;

        // Error in inserting a new row in table user_token_hash.
        public const uint XONLINE_E_BILLING_INSERTING_USER_TOKEN_HASH = 0x8016A00C;

        // A token Id and a payment instrument Id cannot both be specified.
        public const uint XONLINE_E_BILLING_TOKEN_AND_PI_BOTH_SPECIFIED = 0x8016A06E;

        // The token class is invalid or does not exist.
        public const uint XONLINE_E_BILLING_TOKEN_CLASS_INVALID = 0x8016A073;

        // The Input TokenClass Restriction Info Filter is Missing.
        public const uint XONLINE_E_BILLING_INPUT_FILTER_XML_MISSING = 0x8016A074;

        // Unable to find the token mapping to the specified token class.
        public const uint XONLINE_E_BILLING_TOKEN_CLASS_NOT_FOUND = 0x801613AB;

        // Invalid TokenClass Restriction Info Filter.
        public const uint XONLINE_E_BILLING_INVALID_INPUT_FILTER_XML = 0x8016A075;

        // A payment instrument cannot be specified.
        public const uint XONLINE_E_BILLING_PI_CANNOT_BE_SPECIFIED = 0x8016A078;

        // The subscription specified is not a PrePaid subscription.
        public const uint XONLINE_E_BILLING_SUBSCRIPTION_NOT_PREPAID = 0x8016A07D;

        // The total number of extended days cannot be less than zero.
        public const uint XONLINE_E_BILLING_TOTAL_EXTENSION_LESS_THAN_ZERO = 0x8016A082;

        // The number of days specified is invalid, possibly because the subscription doesn't have that many days remaining.
        public const uint XONLINE_E_BILLING_INVALID_NUMBER_OF_DAYS = 0x8016A087;

        // The number of months specified is invalid, possibly because it is negative.
        public const uint XONLINE_E_BILLING_INVALID_NUMBER_OF_MONTHS = 0x8016A088;

        // The total number of extended days is greater than the maximum allowed for the current subscription.
        public const uint XONLINE_E_BILLING_TOTAL_EXTENSION_GREATER_THAN_MAX = 0x8016A08C;

        // The deal specified requires a valid Prepaid Token Id to be specified.
        public const uint XONLINE_E_BILLING_PREPAID_TOKEN_IS_REQUIRED = 0x8016A096;

        // There are remaining cycles on the current term commit.
        public const uint XONLINE_E_BILLING_TERM_COMMIT_EXISTS = 0x8016A09B;

        // The specified token cannot be used for the current operation.
        public const uint XONLINE_E_BILLING_TOKEN_NOT_APPLICABLE = 0x8016A0A0;

        // Renewal cannot be scheduled if there is already a token based renewal present.
        public const uint XONLINE_E_BILLING_TOKEN_RENEWAL_PRESENT = 0x8016A0A5;

        // Error subscription duration exceeds max duration.
        public const uint XONLINE_E_BILLING_EXCEEDS_MAXIMUM_DURATION = 0x8016A0FA;

        // Error conversion credits were applied but the offer does not support conversion credits.
        public const uint XONLINE_E_BILLING_CONVERSION_CREDITS_NOT_ENABLED = 0x8016A104;

        // Only BillableAccountAdmin can add the PI.
        public const uint XONLINE_E_BILLING_INVALID_USERROLE_FOR_ADDPI = 0x8016A10E;

        // BlacklistToken found actions to take, but BSTRSubscriptionAction was set to DONOTHING.
        public const uint XONLINE_E_BILLING_BLACKLIST_ACTION_NOT_PERFORMED = 0x8016A0AA;

        // BlacklistToken was called with invalid bstrSubscriptionAction parameter.
        public const uint XONLINE_E_BILLING_INVALID_SUBSCRIPTION_ACTION = 0x8016A0AF;

        // Invalid distribution channel specified for token class part number.
        public const uint XONLINE_E_BILLING_TOKEN_DISTRIBUTION_CHANNEL_NOT_FOUND = 0x8016A0B9;

        // Invalid length for token class part number.
        public const uint XONLINE_E_BILLING_INVALID_LEN_PART_NUMBER = 0x8016A0BE;

        // nvalid length for SAP customer name.
        public const uint XONLINE_E_BILLING_INVALID_LEN_SAP_CUST_NAME = 0x8016A0C3;

        // Invalid length for Support Vendor name.
        public const uint XONLINE_E_BILLING_INVALID_LEN_SUPPORT_VENDOR_NAME = 0x8016A0C8;

        // Failed while inserting in partner_token_class table.
        public const uint XONLINE_E_BILLING_INSERING_TOKEN_CLASS_PARTNER = 0x8016A0CD;

        // Token Part Number is currently associated with other token class please remove the association from the other token class and try again.
        public const uint XONLINE_E_BILLING_TOKEN_PART_NUMBER_ASSOC_WITH_OTHER_TOKEN_CLASS = 0x8016A0D2;

        // A token is being delivered to the same service instance at this moment. Please retry.
        public const uint XONLINE_E_BILLING_TOKEN_ALREADY_DELIVERED = 0x8016148D;

        // A Token passed in does not have an associated Distribution batch.
        public const uint XONLINE_E_BILLING_TOKEN_DISTRIBUTION_BATCH_INVALID = 0x80169DDA;

        // A Distribution Batch associated with the passed in Token is in inactive state.
        public const uint XONLINE_E_BILLING_TOKEN_DISTRIBUTION_BATCH_INACTIVE = 0x80169DDF;

        // A Distribution Program is in inactive state.
        public const uint XONLINE_E_BILLING_DISTRIBUTION_PROGRAM_INACTIVE = 0x80169DE9;

        // Failed while inserting in reconcile_history table.
        public const uint XONLINE_E_BILLING_INSERTING_RECONCILE_HISTORY = 0x801614BE;

        // Specified Token is already issued.
        public const uint XONLINE_E_BILLING_TOKEN_ALREADY_ISSUED = 0x801614C3;

        // Specified Token is already unissued, can not unissue the same token again.
        public const uint XONLINE_E_BILLING_TOKEN_ALREADY_UNISSUED = 0x801614C8;

        // Failed to update the token issue status in token_instance table.
        public const uint XONLINE_E_BILLING_TOKEN_ISSUE_UPDATE = 0x801614CD;

        // The input parameter combination does not match the system.
        public const uint XONLINE_E_BILLING_INVALID_COMBINATION = 0x801614D2;

        // Invalid Replacement Reason code specified.
        public const uint XONLINE_E_BILLING_INVALID_REPLACEMENT_REASON_CODE = 0x801614D7;

        // The request failed because the maximum number of replacements for this sequence number have exceeded the threshold value.
        public const uint XONLINE_E_BILLING_MAX_REPLACEMENT_REACHED = 0x801614DC;

        // Token Replacement failed due to unknown error.
        public const uint XONLINE_E_BILLING_TOKEN_REPLACEMENT_FAILED = 0x801614E1;

        // Failed to update Token Distribution status.
        public const uint XONLINE_E_BILLING_TOKEN_DISTRIBUTION_STATUS_UPDATE = 0x801614E6;

        // Signature does not belong to specified Token.
        public const uint XONLINE_E_BILLING_SIGNATURE_TOKEN_MISMATCH = 0x801614EB;

        // Invalid Token Staus Name specified.
        public const uint XONLINE_E_BILLING_INVALID_STATUS_NAME = 0x801614F0;

        // Invalid distribution status to issue token.
        public const uint XONLINE_E_BILLING_INVALID_TOKEN_DISTRIBUTION_STATUS = 0x801614F5;

        // Specified token is replaced token, can not provide replacement for Replaced Token.
        public const uint XONLINE_E_BILLING_ALREADY_REPLACED_TOKEN = 0x801614FA;

        // Invalid Partner specified or the partner does not have permission to take action on specified token.
        public const uint XONLINE_E_BILLING_TOKEN_ACTION_ACCESS_DENIED = 0x801614FF;

        // Value for returnStatementSet parameter must be 0, 1, or 2.
        public const uint XONLINE_E_BILLING_BAD_RETURN_STATEMENT_SET_INDICATOR = 0x8016A604;

        // The begin billing period is not valid for this account.
        public const uint XONLINE_E_BILLING_BAD_BEGIN_BILLING_PERIOD = 0x8016A609;

        // The end billing period is not valid for this account.
        public const uint XONLINE_E_BILLING_INVALID_END_BILLING_PERIOD = 0x8016A60E;

        // The billing period value cannot be negative.
        public const uint XONLINE_E_BILLING_BILLING_PERIOD_NEGATIVE = 0x8016A613;

        // The end period must be greater than start period.
        public const uint XONLINE_E_BILLING_BAD_START_END_BILLING_PERIOD = 0x8016A618;

        // The account history date cannot be greater than the current date.
        public const uint XONLINE_E_BILLING_CURRENT_DATE_LESS_THAN_ACCOUNT_HISTORY_DATE = 0x8016A61D;

        // Cannot pass null for all parameters.
        public const uint XONLINE_E_BILLING_NO_NON_NULL_PARAMS = 0x8016A622;

        // The billing period value must be of the format YYYYMM (Y representing the year and M representing month).
        public const uint XONLINE_E_BILLING_INVALID_SUBSCRIPTION_BILLING_PERIOD = 0x8016A627;

        // The billing period value cannot be greater than the subscription duration (i.e. past subscription expiration).
        public const uint XONLINE_E_BILLING_BILLING_PERIOD_GREATER_THAN_SUBSCRIPTION_DURATION = 0x8016A62C;

        // The offering guid passed in does not match offering guid on subscription.
        public const uint XONLINE_E_BILLING_MISMATCH_SUB_ID_OFFER_GUID = 0x8016A6FE;

        // The event time stamp is too far in future.
        public const uint XONLINE_E_BILLING_EVENT_TIMESTAMP_IN_THE_FUTURE = 0x8016A70D;

        // The policy GuidID/Version combination supplied does not exist.
        public const uint XONLINE_E_BILLING_INVALID_POLICY_ID = 0x80169F88;

        // The offering specified does not support the country of payment instrument being used.
        public const uint XONLINE_E_BILLING_OFFERING_PI_COUNTRY_MISMATCH = 0x80169F89;

        // Error inserting into table agreement_signature.
        public const uint XONLINE_E_BILLING_INSERT_AGREEMENT_SIGNATURE = 0x80169F8D;

        // Agreement for this subscription has already been signed by this user at a different time.
        public const uint XONLINE_E_BILLING_AGREEMENT_ALREADY_SIGNED = 0x80169F92;

        // The specified policy has not been localized in the specified locale.
        public const uint XONLINE_E_BILLING_LOCALE_NOT_SUPPORTED_FOR_POLICY = 0x80169F9C;

        // The policy specified is valid but the version is incorrect.
        public const uint XONLINE_E_BILLING_POLICY_DEAL_VERSION_MISMATCH = 0x80169F9E;

        // The policy specified exists but is not valid on the deal/country combination of the supplied subscription.
        public const uint XONLINE_E_BILLING_POLICY_DEAL_COUNTRY_MISMATCH = 0x80169FA1;

        // The subscription was previously a wholesale subscription which was converted to a direct subscription and is now trying to be converted to wholesale again.  This is not allowed.
        public const uint XONLINE_E_BILLING_CANNOT_CONVERT_BACK_TO_WHOLESALE = 0x8016A6D1;

        // A payment instrument cannot specified when the conversion mode is RENEW.
        public const uint XONLINE_E_BILLING_CANNOT_SPECIFY_PI_DURING_RENEW = 0x8016A6D6;

        // Renewing from a perpetual offering is not allowed.
        public const uint XONLINE_E_BILLING_NO_RENEWAL_FROM_PERPETUAL_OFFERING = 0x8016A6E5;

        // Tax Exempt Certificate Number is invalid.
        public const uint XONLINE_E_BILLING_INVALID_TECERTIFICATENUMBER = 0x8016A6EA;

        // Conversions between wholesale offers are not allowed.
        public const uint XONLINE_E_BILLING_NO_WHOLESALE_TO_WHOLESALE = 0x8016A708;

        // The status of the new payment instrument specified does not allow this operation.
        public const uint XONLINE_E_BILLING_INVALID_NEW_PAYMENT_INSTRUMENT_STATUS = 0x8016A712;

        // Renewal does not exist.
        public const uint XONLINE_E_BILLING_INVALID_RENEWAL = 0x8016A71C;

        // The length of phone number is greater than expected.
        public const uint XONLINE_E_BILLING_ERROR_PHONE_STRING_TOOLONG = 0x8016A721;

        // The calling partner does not have access to the token class.
        public const uint XONLINE_E_BILLING_ERROR_TOKEN_CLASS_ACCESS_DENIED = 0x8016A72B;

        // Last administrator role on the account cannot be removed.
        public const uint XONLINE_E_BILLING_LAST_ADMIN_ROLE = 0x8016C3C3;

        // The PUID is already being used as BillableAccountAdmin.
        public const uint XONLINE_E_BILLING_PUID_USED_AS_BILLABLEACCOUNTADMIN = 0x8016C3C4;

        // Error updating member name.
        public const uint XONLINE_E_BILLING_UPDATING_MEMBERNAME = 0x8016C3C8;

        // Object can have a maximum of 2000 roles.
        public const uint XONLINE_E_BILLING_OBJECT_ROLE_LIMIT_EXCEEDED = 0x8016C3CD;

        // The allowable number of the delegate admins for an account has reached its limit.
        public const uint XONLINE_E_BILLING_ACCOUNT_DELADMIN_ROLE_EXCEEDED = 0x8016C3CE;

        // Provisioning: Provision request malformed.
        public const uint XONLINE_E_BILLING_MALFORMED_REQUEST = 0x8016AB7D;

        // Provisioning: Wrong input parameters.
        public const uint XONLINE_E_BILLING_WRONG_INPUT_PARAMETERS = 0x8016AB7E;

        // Provisioning: Microsoft Provisioning Framework call failed. %1
        public const uint XONLINE_E_BILLING_MPF_CALL_FAILED = 0x8016AB7F;

        // Provisioning: Error during XML manipulation. %1
        public const uint XONLINE_E_BILLING_XML_OPERATION_ERROR = 0x8016AB80;

        // Provisioning: MPF client instantiation failed. %1
        public const uint XONLINE_E_BILLING_MPF_CREATE = 0x8016AB81;

        // Provisioning: General error in startup code. %1
        public const uint XONLINE_E_BILLING_CREATION = 0x8016AB82;

        // The number of service instances in the provisioning request exceeds the configured limit.
        public const uint XONLINE_E_BILLING_EXCEEDS_MAX_NUMBER_OF_SERVICE_INSTANCE_REQUESTS = 0x8016ABA2;

        // Invalid ZIP code.
        public const uint XONLINE_E_BILLING_DBBADZIP = 0x8016ABA3;

        // The account has subscription(s) in non-cancelled state that require information that you are attempting to remove.
        public const uint XONLINE_E_BILLING_REQUIRED_FIELD_MISSING_DUE_TO_SUBSCRIPTIONS = 0x8016ABA4;

        // The account requires additional attributes before performing the operation.
        public const uint XONLINE_E_BILLING_ADDITIONAL_ACCOUNT_DATA_REQUIRED = 0x8016ABA5;

        // The referrer has already reffered the customer to this offer.
        public const uint XONLINE_E_BILLING_ACCT_ALREADY_REFERRED = 0x8016ABCE;

        // There are no reward offers currently available in the system.
        public const uint XONLINE_E_BILLING_REWARD_OFFER_NOT_PURCHASABLE = 0x8016ABDA;

        // Need to sign the agreement before continuing with the call.
        public const uint XONLINE_E_BILLING_AGREEMENT_NOT_SIGNED = 0x8016AC79;

        // The user has a violation on their payment instrument.
        public const uint XONLINE_E_BILLING_ITEM_VIOLATION_EXISTS = 0x8016AC7A;

        // Title and/or category is not allowed for this offer.
        public const uint XONLINE_E_BILLING_DYNAMIC_TITLE_AND_CATEGORY_CONFIGURATION = 0x8016AC7B;

        // Account has a pending transaction.
        public const uint XONLINE_E_BILLING_PENDING_TRANSACTION = 0x8016AC7C;

        // Cannot update total.
        public const uint XONLINE_E_BILLING_INCREMENT_TOTAL = 0x80164E39;

        // Resource does not belong to this object id.
        public const uint XONLINE_E_BILLING_RES_NOT_BELONG_TO_OBJECT = 0x80164E57;

        // Payment instrument on the current subscription has a declining balance.
        public const uint XONLINE_E_BILLING_DECLINING_BALANCE = 0x80164E5C;

        // Duplicate tracking GUID.
        public const uint XONLINE_E_BILLING_DUPLICATE_TRACKING_GUID = 0x80164E75;

        // Invalid credit card expiration date.
        public const uint XONLINE_E_BILLING_INVALID_EXPIRATION_DATE = 0x80164EA7;

        // Invalid mandate status.
        public const uint XONLINE_E_BILLING_UNKNOWN_MANDATE_STATUS = 0x80164EAC;

        // Payment method of this type can't support the action
        public const uint XONLINE_E_BILLING_INVALID_PAYMENT_METHOD_TYPE = 0x80164EB2;

        // Invalid input currency.
        public const uint XONLINE_E_BILLING_INVALID_CURRENCY2 = 0x80164EC0;

        // Invalid amount passed in as argument.
        public const uint XONLINE_E_BILLING_INVALID_AMOUNT = 0x80164EFC;

        // Invalid billing period.
        public const uint XONLINE_E_BILLING_INVALID_BILLING_PERIOD = 0x80164F42;

        // Invalid billing anniversary date.
        public const uint XONLINE_E_BILLING_INVALID_ANNIV = 0x80164F9C;

        // Invalid line item ID.
        public const uint XONLINE_E_BILLING_INVALID_LINEITEM_ID = 0x80164FF6;

        // The event type of the line item is invalid for this operation.
        public const uint XONLINE_E_BILLING_INVALID_EVENT_TYPE = 0x8016501E;

        // Line item ID not associated with an open record.
        public const uint XONLINE_E_BILLING_LINE_ITEM_ID_NOT_OPEN = 0x80165046;

        // Line item has already been offset.
        public const uint XONLINE_E_BILLING_LINEITEM_ALREADY_OFFSET = 0x8016504B;

        // Line item has already been Charged back.
        public const uint XONLINE_E_BILLING_LINEITEM_ALREADY_CHARGED_BACK = 0x8016504D;

        // Offset amount must be greater than zero but less than or equal to original amount. %1
        public const uint XONLINE_E_BILLING_INVALID_OFFSET_AMOUNT = 0x80165050;

        // Cannot offset line item that is soft- or hard-declined.
        public const uint XONLINE_E_BILLING_CANNOT_OFFSET_HARD_SOFT_DECLINED = 0x80165055;

        // Amount has not been collected, so it cannot be offset and immediately settled.
        public const uint XONLINE_E_BILLING_AMOUNT_NOT_COLLECTED_YET = 0x8016505A;

        // Cannot offset line item amount of zero.
        public const uint XONLINE_E_BILLING_CANNOT_OFFSET_ZERO_AMOUNT = 0x8016505F;

        // The operation cannot be completed because an amount involved is in the process of being sent to the bank for collection.
        public const uint XONLINE_E_BILLING_AMOUNT_IN_PROCESS = 0x80165064;

        // Credit amount should not be zero.
        public const uint XONLINE_E_BILLING_INVALID_CREDIT_AMOUNT = 0x80165082;

        // Credit amount should not exceed the limit.
        public const uint XONLINE_E_BILLING_CREDIT_AMOUNT_OVER_LIMIT = 0x80165083;

        // Invalid amount for currency (JPY or KRW).
        public const uint XONLINE_E_BILLING_INVALID_AMOUNT_FOR_CURRENCY_2 = 0x80165084;

        // Same event id already been used, please create a new event id and retry.
        public const uint XONLINE_E_BILLING_DUPLICATE_EVENT_ID = 0x80165091;

        // Line items in the immediate_settle_in_progress state cannot be offset.
        public const uint XONLINE_E_BILLING_OFFSET_IMM_SETTLE_IN_PROG = 0x8016509B;

        // Line item with this settlement amount status cannot be offset.
        public const uint XONLINE_E_BILLING_SA_IN_STATE_UNOFFSETABLE = 0x801650A5;

        // this settlement amount status cannot be escheated.
        public const uint XONLINE_E_BILLING_SA_IN_STATE_UNESCHEATABLE = 0x801650A6;

        // Offset amount should never exceed the original item amount.
        public const uint XONLINE_E_BILLING_OFFSET_AMOUNT_GREATER_THAN_ORIGINAL = 0x801650AA;

        // The subscription is not active. The resource usage event is still being reported for the subscription.
        public const uint XONLINE_E_BILLING_RES_BALANCE_CHANGE_ON_NONACTIVE_SUBS = 0x801650AF;

        // the payment instrument already has declines on it
        public const uint XONLINE_E_BILLING_PI_IN_DECLINE = 0x801650C8;

        // The operation is not allowed when there are Settlement Amounts in intermediate status.
        public const uint XONLINE_E_BILLING_SA_IN_INTERMEDIATE_STATUS = 0x801651D1;

        // The specified settlement amount id is invalid.
        public const uint XONLINE_E_BILLING_INVALID_SETTLEMENT_AMOUNT_ID = 0x801651D6;

        // This thread has an out-dated usage total it is trying to rate and write a billing transaction for threshold billing.
        public const uint XONLINE_E_BILLING_MISMATCH_RATED_USAGE_TOTAL = 0x801651E5;

        // Value for returnStatementSet parameter must be 0, 1, or 2.
        public const uint XONLINE_E_BILLING_BAD_RETURN_STATEMENT_SET_INDICATOR2 = 0x801651BD;

        // %1
        public const uint XONLINE_E_BILLING_ARITHMETIC_OVERFLOW_FOR_ADD_OR_UPDATE_USAGE = 0x801651EA;

        // Refund failed - line item was offset but original line item was never settled.
        public const uint XONLINE_E_BILLING_REFUND_LINEITEM_NOT_SETTLED = 0x80165217;

        // Specified resource balance has already been billed.
        public const uint XONLINE_E_BILLING_RESOURCE_BALANCE_INACTIVE = 0x80165226;

        // Usage category does not exist for this resource.
        public const uint XONLINE_E_BILLING_INVALID_NUMBER_OF_UNITS = 0x80165235;

        // Usage category does not exist for this resource.
        public const uint XONLINE_E_BILLING_INVALID_USAGE_CATEGORY = 0x8016523A;

        // The prepaid resource balance is not sufficient for this usage event.
        public const uint XONLINE_E_BILLING_INSUFFICIENT_PREPAID_BALANCE = 0x8016523F;

        // Financial reason code does not exist.
        public const uint XONLINE_E_BILLING_INVALID_FINANCIAL_REASON_CODE = 0x80165262;

        // Offset of offset is not permitted through this API.
        public const uint XONLINE_E_BILLING_OFFSET_OF_OFFSET_NOT_PERMITTED = 0x80165267;

        // If offset is not to be shown by getstatement, the offset amount must match the original amount.
        public const uint XONLINE_E_BILLING_DONOTSHOWOFFSET_MISMATCHED_AMOUNT = 0x80165276;

        // Invalid financial reason code passed for the offset usage API.
        public const uint XONLINE_E_BILLING_INVALID_FIN_REASON_CODE_FOR_OFFSET = 0x8016527B;

        // The line item is associated with a non-offsettable event action.
        public const uint XONLINE_E_BILLING_EVENT_ACTION_NOT_OFFSETTABLE = 0x80165280;

        // Action is not permitted for immediate settle of usage offers.
        public const uint XONLINE_E_BILLING_IMMEDIATE_SETTLE_OF_USAGE_NOT_PERMITTED = 0x80165285;

        // Resource offset is only allowed for usage.
        public const uint XONLINE_E_BILLING_RESOURCE_OFFSET_ONLY_ALLOWED_FOR_USAGE = 0x8016528A;

        // Invalid Tax Refund Code.
        public const uint XONLINE_E_BILLING_ERROR_PP_INVALID_TAX_REFUND_CODE = 0x801652AD;

        // The transaction confirmation number is already used on the account.
        public const uint XONLINE_E_BILLING_DUPLICATE_TRANSACTION_CONFIRMATION_NUMBER = 0x801655FA;

        // The transaction does not exist.
        public const uint XONLINE_E_BILLING_TRANSACTION_NOT_EXIST = 0x80165609;

        // Invalid combination of cumulative authorized amount and cumulative reversed amount.
        public const uint XONLINE_E_BILLING_INVALID_CUMULATIVE_AMOUNT = 0x80165613;

        // The transaction event code is unknown.
        public const uint XONLINE_E_BILLING_TRANSACTION_EVENT_UNKNOWN = 0x80165618;

        // The transaction event code is not consistent.
        public const uint XONLINE_E_BILLING_TRANSACTION_EVENT_INCONSISTENT = 0x8016561D;

        // Invalid sequence number reported in transaction event.
        public const uint XONLINE_E_BILLING_INVALID_SEQUENCE_NUMBER = 0x80165622;

        // Invalid vendor internal transaction id.
        public const uint XONLINE_E_BILLING_INVALID_VENDOR_TRANSACTION_ID = 0x80165627;

        // Invalid rejection reason code.
        public const uint XONLINE_E_BILLING_INVALID_REJECTION_REASON_CODE = 0x8016562C;

        // Invalid transaction status.
        public const uint XONLINE_E_BILLING_INVALID_TRANSACTION_STATUS = 0x80165659;

        // Invalid combination of cumulative authorized tax amount and cumulative reversed tax amount.
        public const uint XONLINE_E_BILLING_INVALID_CUMULATIVE_TAX_AMOUNT = 0x8016566D;

        // Invalid merchant id.
        public const uint XONLINE_E_BILLING_UNKNOWN_MERCHANT_ID = 0x80165677;

        // Transaction has already been cancelled.
        public const uint XONLINE_E_BILLING_TRANSACTION_ALREADY_CANCELLED = 0x8016567C;

        // Passport member name could not be added.
        public const uint XONLINE_E_BILLING_PMN_INSERT_FAILURE = 0x801661BC;

        // Payment card number has been used multiple times.
        public const uint XONLINE_E_BILLING_BADSAMECARDUSEDMULTIPLETIMES = 0x801661D0;

        // Payment instrument already assigned to account.
        public const uint XONLINE_E_BILLING_PI_ALREADY_ON_ACCOUNT = 0x801661DF;

        // Passport ID can have a maximum of 100 roles.
        public const uint XONLINE_E_BILLING_PUID_ROLE_LIMIT_EXCEEDED = 0x801661E4;

        // Too many fraud enticing purchases on the payment instrument
        public const uint XONLINE_E_BILLING_TOOMANY_FDE_PURCHASES = 0x801661E5;

        // Passport PUIDs associated with this tax Id has already reaches the maximum limit.
        public const uint XONLINE_E_BILLING_TAX_ID_ASSOCIATION_LIMIT_EXCEEDED = 0x8016620C;

        // Access denied.
        public const uint XONLINE_E_BILLING_NOPERMISSION = 0x80162711;

        // Cannot remove self from object.
        public const uint XONLINE_E_BILLING_CANNOT_REMOVE_SELF = 0x80162712;

        // XML is either malformed or incorrect for this API.
        public const uint XONLINE_E_BILLING_BADXML = 0x80162713;

        // Comment text length must be between 1 and 512 characters.
        public const uint XONLINE_E_BILLING_INVALIDCOMMENTSIZE = 0x80162714;

        // Invalid cancellation mode.
        public const uint XONLINE_E_BILLING_BADCANCELMODE = 0x80162715;

        // Input parameter is the wrong size.
        public const uint XONLINE_E_BILLING_INVALID_BUF_SIZE = 0x80162716;

        // Invalid role.
        public const uint XONLINE_E_BILLING_INVALID_ROLE = 0x80162717;

        // Invalid Passport ID.
        public const uint XONLINE_E_BILLING_INVALID_PPORT_ID = 0x80162718;

        // Invalid argument.
        public const uint XONLINE_E_BILLING_INVALID_ARG = 0x8016271A;

        // Unknown server failure. API name: %2, Error code: 0x%3, Error description: %1.
        public const uint XONLINE_E_BILLING_UNKNOWN_SERVER_FAILURE = 0x8016271F;

        // Status must be ENABLED or SUSPENDED.
        public const uint XONLINE_E_BILLING_INVALID_STATUS_VALUE = 0x80162720;

        // Filter must be BASE, UPGRADE, DOWNGRADE, RENEWAL, or empty.
        public const uint XONLINE_E_BILLING_INVALID_FILTER = 0x80162721;

        // Missing category.
        public const uint XONLINE_E_BILLING_MISSING_CATEGORY = 0x80162722;

        // Input field is too short.
        public const uint XONLINE_E_BILLING_FIELD_TOO_SHORT = 0x80162723;

        // Input field is too long.
        public const uint XONLINE_E_BILLING_FIELD_TOO_LONG = 0x80162724;

        // Invalid ZIP code.
        public const uint XONLINE_E_BILLING_BADZIP = 0x80162725;

        // Only one of these nodes should be passed.
        public const uint XONLINE_E_BILLING_ONLYONENODE = 0x80162726;

        // Input field length does not meet requirement.
        public const uint XONLINE_E_BILLING_INVALID_FIELD_LENGTH = 0x80162727;

        // Only customer service representatives can invoke this API.
        public const uint XONLINE_E_BILLING_CSR_AUTHZ_FAILED = 0x80162728;

        // Caller is not an account administrator.
        public const uint XONLINE_E_BILLING_NOT_ACCOUNT_ADMIN = 0x80162729;

        // Delegate ID entered was invalid or not specified.
        public const uint XONLINE_E_BILLING_DELEGATE_ID_UNSPECIFIED = 0x8016272A;

        // Requester Passport ID must be specified.
        public const uint XONLINE_E_BILLING_REQUESTER_ID_UNSPECIFIED = 0x8016272B;

        // Boolean value must be 0 or 1
        public const uint XONLINE_E_BILLING_INVALID_FLAG_VALUE = 0x8016272C;

        // Subscription service instance is inactive.
        public const uint XONLINE_E_BILLING_PROVISIONING_INACTIVE_SUBSCRIPTION = 0x8016272D;

        // Invalid object.
        public const uint XONLINE_E_BILLING_INVALID_OBJECT_ID = 0x8016272E;

        // Input field length of first name does not meet requirement.
        public const uint XONLINE_E_BILLING_INVALID_FIRSTNAME_FIELD_LENGTH = 0x8016272F;

        // Input field length of last name does not meet requirement.
        public const uint XONLINE_E_BILLING_INVALID_LASTNAME_FIELD_LENGTH = 0x80162730;

        // Input field length of address does not meet requirement.
        public const uint XONLINE_E_BILLING_INVALID_ADDRESS_FIELD_LENGTH = 0x80162731;

        // Calling partner is not registered in SPS database.
        public const uint XONLINE_E_BILLING_PARTNERNOTINBILLING = 0x80162738;

        // Rating error has occurred. Check the event log and the tracer.
        public const uint XONLINE_E_BILLING_RATING_FAILURE = 0x8016273D;

        // BDKSVR2 started.
        public const uint XONLINE_E_BILLING_R2_STARTED = 0x80162742;

        // CSR call made.
        public const uint XONLINE_E_BILLING_R_API_CALL_MADE = 0x80162743;

        // CSR call attempt by non-CSR caller.
        public const uint XONLINE_E_BILLING_CSR_CALL_FROM_NONCSR = 0x80162744;

        // "From" and "to" payment instrument are not on the same account in TransferBalance.
        public const uint XONLINE_E_BILLING_TRANS_BALANCE_MISMATCHING_ACCTS = 0x8016274C;

        // Invalid "to" payment instrument in TransferBalance.
        public const uint XONLINE_E_BILLING_TRANS_BALANCE_TO_PI_INVALID = 0x80162751;

        // Cannot transfer to same payment instrument in TransferBalance.
        public const uint XONLINE_E_BILLING_TRANS_BALANCE_TO_SAME_PI = 0x80162756;

        // Cannot transfer balances between payment instrument types.
        public const uint XONLINE_E_BILLING_TRANS_BALANCE_NOT_ALLOW = 0x8016275B;

        // Internal database inconsistencies detected.
        public const uint XONLINE_E_BILLING_INTERNAL_ERROR = 0x80162760;

        // Payment instrument has outstanding balance.
        public const uint XONLINE_E_BILLING_OUTSTANDING_BALANCE = 0x80162765;

        // Invalid  data passed in ReferralData node. Verify that the node exists and that it contains valid XML (1-1024 characters).
        public const uint XONLINE_E_BILLING_INVALID_REFERRALDATA_XML = 0x8016276A;

        // Invalid GUID.
        public const uint XONLINE_E_BILLING_INVALID_GUID = 0x8016276F;

        // Payment instrument type not supported for SettleBalance.
        public const uint XONLINE_E_BILLING_UNSUPPORTED_PAYMENT_INSTRUMENT = 0x80162774;

        // Subscription is inactive.
        public const uint XONLINE_E_BILLING_SUBSCRIPTION_INACTIVE = 0x80162779;

        // Payments can only be stopped for credit card and direct debit transactions.
        public const uint XONLINE_E_BILLING_INVALID_PM_FOR_STOP_PAYMENTS = 0x8016277E;

        // Excessive number of usage events reported in one ReportUsageEvent() call.
        public const uint XONLINE_E_BILLING_EXCEEDS_MAX_NUMBER_OF_USAGE_EVENTS = 0x80162783;

        // Field cannot be updated.
        public const uint XONLINE_E_BILLING_FIELD_NOT_UPDATEABLE = 0x80162788;

        // Calling CancelSubscription with an end date and in compute-only mode is not supported.
        public const uint XONLINE_E_BILLING_DEFERRED_COMPUTE_ONLY_NOT_SUPPORTED = 0x8016278D;

        // The SETTLE event should be the last event in the event list for ImportSettleBillingItems.
        public const uint XONLINE_E_BILLING_SETTLE_SHOULD_BE_THE_LAST_EVENT = 0x8016278E;

        // Line item payment method is no longer valid.
        public const uint XONLINE_E_BILLING_PAYMENT_METHOD_NO_LONGER_VALID = 0x8016278F;

        // Failed to process all usage events.
        public const uint XONLINE_E_BILLING_PROCESS_USAGE_EVENTS = 0x80162790;

        // Object ID does not contain account and subscription information.
        public const uint XONLINE_E_BILLING_WRONG_OBJECT_ID_TYPE = 0x80162791;

        // Field contains invalid characters for a phone number.
        public const uint XONLINE_E_BILLING_INVALID_PHONE_VALUE = 0x80162792;

        // Invalid amount.
        public const uint XONLINE_E_BILLING_INVALID_AMOUNT_VALUE = 0x80162797;

        // Payment instrument ID and line item ID do not match.
        public const uint XONLINE_E_BILLING_MISMATCH_ACCTID_IN_CLOSEBALANCE = 0x80162793;

        // InternalAddComment failed. Escalate error to SPG development.
        public const uint XONLINE_E_BILLING_INTERNAL_ADD_COMMENT_FAILED = 0x80162794;

        // Immediate settle flag value not supported.
        public const uint XONLINE_E_BILLING_INVALID_IMMEDIATE_SETTLE_VALUE = 0x80162795;

        // No eligible records were found for this call.
        public const uint XONLINE_E_BILLING_NO_RECORDS_FOR_STOP_PAYMENTS = 0x8016279C;

        // Failed to update the settlement amount table with credit card authorization results. This needs to be escalated to SPG development.
        public const uint XONLINE_E_BILLING_FAILED_SETTLEMENT_AMOUNT_UPDATE = 0x801627A6;

        // The supplied telenumeric string does not consist of digits exclusively or exceeds the maximum limit.
        public const uint XONLINE_E_BILLING_INVALID_TELENUMERIC_STRING = 0x801627B0;

        // There are no matches for the requested information.
        public const uint XONLINE_E_BILLING_NO_MATCH = 0x801627BA;

        // There are multiple matches for the requested information.
        public const uint XONLINE_E_BILLING_MULTIPLE_MATCHES = 0x801627C4;

        // PUID entered was invalid.
        public const uint XONLINE_E_BILLING_BAD_PUID = 0x801627CE;

        // ObjectId length must be 16.
        public const uint XONLINE_E_BILLING_BAD_OBJECT_ID_LENGTH = 0x801627D9;

        // Start period can never be greater than End period.
        public const uint XONLINE_E_BILLING_END_PERIOD_LESS_THAN_START_PERIOD = 0x801627DA;

        // Billing period length must be 6.
        public const uint XONLINE_E_BILLING_BAD_BILLING_PERIOD_LENGTH = 0x801627DB;

        // Value for returnStatementSet parameter for GetStatement API must be 0, 1, or 2.
        public const uint XONLINE_E_BILLING_BAD_RETURN_STATEMENT_SET = 0x801627DC;

        // The usage event date specified was invalid.  One possible reason is that it is too far in the future.
        public const uint XONLINE_E_BILLING_INVALID_USAGE_EVENT_DATE = 0x801627DF;

        // The default billing period returned was null, cannot proceed. This could be due to the current date time being less than the account creation date.
        public const uint XONLINE_E_BILLING_NULL_DEFAULT_BILLING_PERIOD = 0x801627E0;

        // The start billing period is less than the currently available billing period.
        public const uint XONLINE_E_BILLING_BAD_START_BILLING_PERIOD = 0x801627E1;

        // The end billing period is less than the currently available billing period.
        public const uint XONLINE_E_BILLING_BAD_END_BILLING_PERIOD = 0x801627E2;

        // The new due date is in the past
        public const uint XONLINE_E_BILLING_NEW_DUE_DATE_IS_PAST = 0x801627E7;

        // The new due date is more than MAXIMUM DELAY days in the future than the original due date
        public const uint XONLINE_E_BILLING_NEW_DUE_DATE_THRESHOLD_PASSED = 0x801627EC;

        // If the applydeclineEffect is off, we need a new due date specified
        public const uint XONLINE_E_BILLING_NO_NEW_DUE_DATE_SPECIFIED = 0x801627F1;

        // Invalid transaction type
        public const uint XONLINE_E_BILLING_INVALID_TRANSACTION_TYPE = 0x801627F6;

        // Invalid reason code
        public const uint XONLINE_E_BILLING_INVALID_REASON_CODE = 0x801627FB;

        // Initialization of group SIDs from AD failed. It may indicate user group configuration is not correct or DNS failure.
        public const uint XONLINE_E_BILLING_GROUP_SID_INITIALIZATION_FAILED = 0x8016280B;

        // This operation is not valid for wholesale payment instruments.
        public const uint XONLINE_E_BILLING_INVALID_OPERATION_FOR_WHOLESALE_PI = 0x8016280C;

        // This operation is not valid for direct debit payment instrument.
        public const uint XONLINE_E_BILLING_INVALID_OPERATION_FOR_DIRECT_DEBIT = 0x8016280D;

        // Adjustment amount exceeds the resource credit limit.
        public const uint XONLINE_E_BILLING_EXCEEDS_RESOURCE_CREDIT_LIMIT = 0x8016280E;

        // Adjusting a resource balance is not allowed for subscriptions that are not active.
        public const uint XONLINE_E_BILLING_ADJUST_RESOURCE_BALANCE_FOR_NONACTIVE_SUBS = 0x8016280F;

        // Failed to create mail record for account: %1.
        public const uint XONLINE_E_BILLING_FAILED_TO_CREATE_MAIL_RECORD = 0x80162810;

        // This MSNIA usage event is for a billing period that is not active, in other words late usage is being reported but not billed.
        public const uint XONLINE_E_BILLING_MSNIA_LATE_USAGE = 0x80162811;

        // Failed to write asynchronous immediate settlement failure into the audit db for account: %1.
        public const uint XONLINE_E_BILLING_FAILED_TO_WRITE_TO_AUDIT_DB = 0x80162812;

        // This offering is not configured as a referral offer.
        public const uint XONLINE_E_BILLING_INVALID_REFERRAL_OFFER = 0x8016ABCC;

        // Reward referral XML is required as this is a referral based offer.
        public const uint XONLINE_E_BILLING_REWARD_REFERRAL_XML_REQUIRED = 0x80162813;

        // Referral PUID not found.
        public const uint XONLINE_E_BILLING_REFERRER_NOT_IN_SYSTEM = 0x80162814;

        // Referrer has exceeded the max number of referrals configured on the offer.
        public const uint XONLINE_E_BILLING_REFERRER_EXCEEDED_MAX_REFERRALS_ON_OFFER = 0x80162815;

        // The referrer does not have an Active or Locked account in the system.
        public const uint XONLINE_E_BILLING_REFERRER_NOT_ACTIVE = 0x80162816;

        // The referrer cannot refer self for the offer.
        public const uint XONLINE_E_BILLING_CANNOT_REFER_SELF = 0x80162817;

        // The referral xml has reward referral info but the offer is not configured for reward referrals.
        public const uint XONLINE_E_BILLING_OFFER_NOT_CONFIGURED_FOR_REFERRAL = 0x80162818;

        // The reward referral schema in the referral xml is invalid.
        public const uint XONLINE_E_BILLING_INVALID_REWARD_REFFERAL_SCHEMA = 0x80162819;

        // The referrer does not have any eligible offers configured for the reward.
        public const uint XONLINE_E_BILLING_REFERRER_NOT_ELIGIBLE_FOR_REWARD_OFFER = 0x8016281A;

        // Invalid mandate status for SettleBalance.
        public const uint XONLINE_E_BILLING_SETTLE_BALANCE_INVALID_MANDATE_STATUS = 0x8016281B;

        // More than one usage event reported to ReportSingleUsageEvent API
        public const uint XONLINE_E_BILLING_MULTIPLE_USAGE_EVENTS_REPORTED = 0x8016281C;

        // The reported usage is below the threshold in immediate settle usage.
        public const uint XONLINE_E_BILLING_BELOW_IMMEDIATE_SETTLE_MINIMUM = 0x8016281D;

        // ReportUsage cannot be used for immediate settle of usage deals; use ReportSingleUsage.
        public const uint XONLINE_E_BILLING_REPORT_USAGE_WITH_IMMEDIATE_SETTLE = 0x8016281E;

        // ReportUsage cannot be used for prepaid resource; use ReportSingleUsage.
        public const uint XONLINE_E_BILLING_REPORT_USAGE_WITH_PREPAID = 0x8016281F;

        // ReportSingleUsage cannot be used with empty event set.
        public const uint XONLINE_E_BILLING_NO_USAGE_EVENT_REPORTED = 0x80162820;

        // The payment instrument type does not support immediate settlements
        public const uint XONLINE_E_BILLING_IMMEDIATE_SETTLE_NOT_AVAILABLE_FOR_PAYMENT_INSTRUMENT = 0x80162821;

        // The reported resource and unit of measure do not match.
        public const uint XONLINE_E_BILLING_RESOURCE_UNIT_OF_MEASURE_DO_NOT_MATCH = 0x80162822;

        // Invalid  data passed in RedirectInputInfoXML node.
        public const uint XONLINE_E_BILLING_INVALID_REDIRECT_INPUTINFO_XML = 0x80162823;

        // Transaction cannot be cancelled.
        public const uint XONLINE_E_BILLING_TRANSACTION_NOT_CANCELLABLE = 0x80162824;

        // No CDs found.
        public const uint XONLINE_E_BILLING_NO_CDS_FOUND = 0x80162825;

        // Charge descriptor (e.g. credit card descriptor or support info) has invalid characters or length
        public const uint XONLINE_E_BILLING_INVALID_CHARGE_DESCRIPTOR = 0x80162826;

        // This Wholesale payment instrument has no related wholesale partner.
        public const uint XONLINE_E_BILLING_INVALID_WHOLESALEPI = 0x801628A0;

        // This partner is not BOBO wholesale partner.
        public const uint XONLINE_E_BILLING_NOT_BOBOPARTNER = 0x801628A1;

        // This BOBO wholesale partner has no entitle endpoint.
        public const uint XONLINE_E_BILLING_INVALID_BOBOPARTNER = 0x801628A2;

        // The entitlement endpoint web service could not be reached
        public const uint XONLINE_E_BILLING_ENTITLEMENT_ENDPOINT_UNAVAILABLE = 0x801628FA;

        // The entitlement endpoint returned a validation failure
        public const uint XONLINE_E_BILLING_ENTITLEMENT_VALIDATION_FAILED = 0x801628FB;

        // The entitlement endpoint is invalid
        public const uint XONLINE_E_BILLING_INVALID_ENTITLEMENT_ENDPOINT = 0x801628FC;

        // Calling partner does not have permissions to access the sandboxed object
        public const uint XONLINE_E_BILLING_NOT_AUTHORIZED_TO_ACCESS_OBJECT = 0x80169D57;

        // Calling partner does not have permissions to call on behalf of this partner
        public const uint XONLINE_E_BILLING_UNABLE_TO_CALL_ON_BEHALF_OF = 0x80162828;

        // Taxware error. Check the event log and the tracer.
        public const uint XONLINE_E_BILLING_TAXWARE_FAILURE = 0x8016EA60;

        // Address validation error. Check the event log and the tracer.
        public const uint XONLINE_E_BILLING_ADDRESS_VALIDATION_FAILURE = 0x8016EA61;

        // VERAZIP: Invalid ZIP code.
        public const uint XONLINE_E_BILLING_ZIP_INVALID = 0x8016EA6B;

        // VERAZIP: Invalid state code.
        public const uint XONLINE_E_BILLING_STATE_INVALID = 0x8016EA6C;

        // VERAZIP: Missing ZIP code or city name.
        public const uint XONLINE_E_BILLING_ZIP_CITY_MISSING = 0x8016EA6D;

        // VERAZIP: Invalid state code/ZIP code combination.
        public const uint XONLINE_E_BILLING_STATE_ZIP_INVALID = 0x8016EA6E;

        // VERAZIP: Invalid state code/city name combination.
        public const uint XONLINE_E_BILLING_STATE_CITY_INVALID = 0x8016EA6F;

        // VERAZIP: Invalid state code/ZIP code/city name combinations. Both state code/ZIP code and state code/city name were incorrect.
        public const uint XONLINE_E_BILLING_STATE_ZIP_CITY_INVALID = 0x8016EA70;

        // VERAZIP: Invalid state code/ZIP code/city name combination.
        public const uint XONLINE_E_BILLING_STATE_ZIP_CITY_INVALID2 = 0x8016EA71;

        // VERAZIP: Invalid state code/ZIP code/city name combination.
        public const uint XONLINE_E_BILLING_STATE_ZIP_CITY_INVALID3 = 0x8016EA72;

        // VERAZIP: Invalid state code/ZIP code/city name combination. Verify that state code was passed.
        public const uint XONLINE_E_BILLING_STATE_ZIP_CITY_INVALID4 = 0x8016EA73;

        // VERAZIP: Multiple counties exist for state code/ZIP code/city name combination.
        public const uint XONLINE_E_BILLING_MULTIPLE_COUNTIES_FOUND = 0x8016EA7D;

        // VERAZIP: Invalid state code for ZIP code. Changed to correct state code.
        public const uint XONLINE_E_BILLING_ZIP_INVALID_FOR_ENTERED_STATE = 0x8016EA7E;

        // VERAZIP: ZIP code has multiple city names.
        public const uint XONLINE_E_BILLING_STATE_ZIP_COVERS_MULTIPLE_CITIES = 0x8016EA89;

        // VERAZIP: City has multiple ZIP codes.
        public const uint XONLINE_E_BILLING_MULTIPLE_CITIES_FOUND = 0x8016EA8A;

        // Incorrect city name length.
        public const uint XONLINE_E_BILLING_BAD_CITYNAME_LENGTH = 0x8016EA8B;

        // Incorrect country code length.
        public const uint XONLINE_E_BILLING_BAD_COUNTRYCODE_LENGTH = 0x8016EA8C;

        // Incorrect code length for state or province.
        public const uint XONLINE_E_BILLING_BAD_STATECODE_LENGTH = 0x8016EA8D;

        // Incorrect zip code length.
        public const uint XONLINE_E_BILLING_BAD_ZIPCODE_LENGTH = 0x8016EA8E;

        // Incorrect product code length.
        public const uint XONLINE_E_BILLING_BAD_PRODUCTCODE_LENGTH = 0x8016EA8F;

        // Incorrect business location code length.
        public const uint XONLINE_E_BILLING_BAD_BUSINESSLOCATIONCODE_LENGTH = 0x8016EA90;

        // Incorrect transaction date length.
        public const uint XONLINE_E_BILLING_BAD_TRANSACTIONDATE_LENGTH = 0x8016EA91;

        // Incorrect VAT registration length.
        public const uint XONLINE_E_BILLING_BAD_VATREGISTRATION_LENGTH = 0x8016EA92;

        // Incorrect currency code length.
        public const uint XONLINE_E_BILLING_BAD_CURRENCYCODE_LENGTH = 0x8016EA93;

        // Incorrect WorldTax code length.
        public const uint XONLINE_E_BILLING_BAD_WTCODE_LENGTH = 0x8016EA94;

        // Invalid input parameter passed to TaxWare or VeraZip.
        public const uint XONLINE_E_BILLING_INVALID_INPUT_TO_TAXWARE_OR_VERAZIP = 0x8016EA95;

        // The Vat ID provided is of invalid format.
        public const uint XONLINE_E_BILLING_INVALID_VATID_FORMAT = 0x8016EA97;

        // The Vat ID provided is invalid.
        public const uint XONLINE_E_BILLING_INVALID_VATID_INVALID = 0x8016EA98;

        // Input string contains unsupported characters.
        public const uint XONLINE_E_BILLING_UNSUPPORTED_CHAR_EXIST = 0x8016EA9C;

        // Country code in Address does not match with the country code in Account Info.
        public const uint XONLINE_E_BILLING_ERROR_COUNTRYCODE_MISMATCH = 0x8016EAA1;

        // A Country code is required in Account Info.
        public const uint XONLINE_E_BILLING_ERROR_COUNTRYCODE_REQUIRED = 0x8016EAA6;

        // Token passed is Invalid.
        public const uint XONLINE_E_BILLING_INVALID_TOKEN_SPECIFIED = 0x8016138D;

        // The token is already blacklisted.
        public const uint XONLINE_E_BILLING_TOKEN_ALREADY_BLACKLISTED = 0x80161392;

        // The token is already un-blacklisted.
        public const uint XONLINE_E_BILLING_TOKEN_ALREADY_UNBLACKLISTED = 0x80161393;

        // The specified token has been blacklisted.
        public const uint XONLINE_E_BILLING_TOKEN_BLACKLISTED = 0x801613BF;

        // The specified token belongs to a blacklisted token range.
        public const uint XONLINE_E_BILLING_TOKEN_RANGE_BLACKLISTED = 0x801613C4;

        // The usage for the specified token has been exceeded.
        public const uint XONLINE_E_BILLING_USAGE_COUNT_FOR_TOKEN_EXCEEDED = 0x801613C9;

        // Token Expiry date not set as may be duration based token was not activated correctly.
        public const uint XONLINE_E_BILLING_TOKEN_EXPIRY_DATE_SET_AS_NULL = 0x801613CE;

        // Failed while consumption to create an entry in token_instance_deal_subscription table.
        public const uint XONLINE_E_BILLING_FAILED_INSERTING_TOKEN_INS_DEAL_SUBS = 0x801613CF;

        // Not found non-active token range to be activated.
        public const uint XONLINE_E_BILLING_ACTIVATE_TOKEN_RANGE_NOT_PRESENT = 0x801613D3;

        // The specified token has expired.
        public const uint XONLINE_E_BILLING_TOKEN_EXPIRED = 0x801613F1;

        // The specified token cannot be used yet.
        public const uint XONLINE_E_BILLING_TOKEN_NOT_STARTED = 0x801613F6;

        // The specified token has not been activated yet.
        public const uint XONLINE_E_BILLING_TOKEN_RANGE_NOT_ACTIVE = 0x801613FB;

        // The reason code specified is not valid.
        public const uint XONLINE_E_BILLING_INVALID_BLACKLIST_HISTORY_REASON_CODE = 0x8016141E;

        // The specified action is in progress.
        public const uint XONLINE_E_BILLING_TRACKING_GUID_NODATA = 0x8016145A;

        // The specified tracking has already been used
        public const uint XONLINE_E_BILLING_DUPLICATE_TOKEN_TRACKING_GUID = 0x8016145F;

        // The specified token has already been activated
        public const uint XONLINE_E_BILLING_ALREADY_ACTIVATED = 0x8016146E;

        // Committed status is not valid for this API.
        public const uint XONLINE_E_BILLING_INVALID_COMMITTED_STATUS = 0x80161470;

        // The description specified is not valid.
        public const uint XONLINE_E_BILLING_INVALID_BLACKLIST_HISTORY_DESCRIPTION = 0x80161473;

        // Blacklist Effective date passed was prior to the order creation date.
        public const uint XONLINE_E_BILLING_BLACKLIST_EFFECTIVE_DATE_LESS_THAN_ORDER_CREATION_DATE = 0x80161478;

        // The Token has been consumed.
        public const uint XONLINE_E_BILLING_TOKEN_CONSUMED = 0x8016147D;

        // Part Number specified for the token import is not a valid part number for the associated token class.
        public const uint XONLINE_E_BILLING_INVALID_PART_NUMBER_FOR_TOKEN_CLASS = 0x80161482;

        // External reference id is too long or invalid.
        public const uint XONLINE_E_BILLING_INVALID_EXTERNAL_REFERENCE_ID = 0x80161483;

        // The token is already deactivated.
        public const uint XONLINE_E_BILLING_TOKEN_ALREADY_DEACTIVATED = 0x80161487;

        // Token Passed in for consumption is a replacement token for which PUID specified at the time of replacement does not match the account admin PUID.
        public const uint XONLINE_E_BILLING_REPLACEMENT_TOKEN_PUID_MISMATCH = 0x80161491;

        // Null parameter was passed for Token Class GUID during token class access verification.
        public const uint XONLINE_E_BILLING_NULL_INPUT_PARAMETER_TOKEN_CLASS_GUID = 0x80161496;

        // The argument specified is not a valid bookmark.
        public const uint XONLINE_E_BILLING_INVALID_BOOKMARK = 0x80161484;

        // The max argument must be between 1 and 50.
        public const uint XONLINE_E_BILLING_INVALID_MAX = 0x80161485;

        // Internal inconsistency in Token Database.
        public const uint XONLINE_E_BILLING_INTERNAL_ERROR_TOKEN = 0x80161455;

        // Unable to retrieve event ID and billing impact for event.
        public const uint XONLINE_E_BILLING_PROCESSIMPORT_OFFSET_LINE_MISSING_FIELD = 0x8016CD14;

        // Unable to find line item matching event.
        public const uint XONLINE_E_BILLING_PROCESSIMPORT_OFFSET_LINE_MISSING_MATCH_EVENT = 0x8016CD46;

        // Cannot process if there is an offset of an offset.
        public const uint XONLINE_E_BILLING_CANCELREFUND_OFFSET_OF_OFFSET = 0x8016CD78;

        // This can't happen, both line item and related line item in the active list.
        public const uint XONLINE_E_BILLING_CANCELREFUND_BOTH_LINE_AND_RELATED_LINE = 0x8016CDAA;

        // The session key passed in does not pass validation checks.
        public const uint XONLINE_E_BILLING_INVALID_SESSION_KEY = 0x8016768E;

        // This object ID is not entitled to get a deliverable token.
        public const uint XONLINE_E_BILLING_NO_PRODUCT_KEY_FOR_OBJECT_ID = 0x8016A0B4;

        // The token cannot be issued, either because the database is unavailable or there are no more unused tokens.
        public const uint XONLINE_E_BILLING_PRODUCT_KEY_NOT_AVAILABLE = 0x80161488;

        // Either PIN or Sequence number is required as input parameter to validate Token.
        public const uint XONLINE_E_BILLING_PIN_OR_SEQ_REQUIRED = 0x80161489;

        // Either Token Class Guid or Signature or Part Number should be specified for validating Token.
        public const uint XONLINE_E_BILLING_INPUT_PARAM_MALFORMED = 0x8016148A;

        // The offset must be between -1 and 365 inclusive.
        public const uint XONLINE_E_BILLING_INVALID_ADJUSTMENT_OFFSET = 0x8016CDB7;

        // Invalid item instance ID.
        public const uint XONLINE_E_BILLING_INVALID_ITEM_INSTANCE_ID = 0x8016CDDC;

        // Invalid reason for reverse operation.
        public const uint XONLINE_E_BILLING_INVALID_REVERSE_REASON = 0x8016CDDD;

        // Only 1 item can be purchased at once.
        public const uint XONLINE_E_BILLING_TOO_MANY_ITEMS_IN_PURCHASE = 0x8016CDE0;

        // PurchaseItem accepts only offers that are configured for item, PurchaseSubscription accepts only subscription offers and the account must be specified, or free trial offer and account must not be specified.
        public const uint XONLINE_E_BILLING_INVALID_OFFERING_TYPE = 0x8016CDE1;

        // The price specified must be a positive value.
        public const uint XONLINE_E_BILLING_PRICE_IS_NEGATIVE = 0x8016CDE2;

        // Cannot pass in a price and/or currency because it is configured on the item.
        public const uint XONLINE_E_BILLING_DYNAMIC_PRICE_CONFIGURATION = 0x8016CDE3;

        // The maximum allowable DMP point balance is exceeded.
        public const uint XONLINE_E_BILLING_DMP_MAX_BALANCE_EXCEEDED = 0x8016CDE4;

        // Calling partner needs to add a currency because it is not pre-configured.
        public const uint XONLINE_E_BILLING_CURRENCY_MISSING = 0x8016CDE5;

        // The user already has a pending purchase for for this item that must first be cancelled or completed.
        public const uint XONLINE_E_BILLING_PENDING_ITEM_PURCHASE = 0x8016CDE6;

        // Unable to talk to DMP system.
        public const uint XONLINE_E_BILLING_DMP_FLOW_NOT_ENABLED = 0x8016CDE7;

        // Item has been already reversed.
        public const uint XONLINE_E_BILLING_ITEM_ALREADY_REVERSED = 0x8016CDE8;

        // Reversing an item that has not been fulfilled.
        public const uint XONLINE_E_BILLING_ITEM_NOT_FULFILLED = 0x8016CDE9;

        // Unknown DMP error has occurred.
        public const uint XONLINE_E_BILLING_DMP_UNKNOWN_ERROR = 0x8016CDEA;

        // Payment method type does not support operation.
        public const uint XONLINE_E_BILLING_ACTION_NOT_APPLICABLE_FOR_PAYMENT_TYPE = 0x8016CDEC;

        // Redirect vendor returned an invalid CancelTransaction result.
        public const uint XONLINE_E_BILLING_INVALID_CANCEL_TRANSACTION_RESULT = 0x8016CDED;

        // CVM code Missing
        public const uint XONLINE_E_BILLING_CVM_MISSING = 0x8016CDEE;

        // A fre Trial cannot be purchased using an account. Use only the PUID
        public const uint XONLINE_E_BILLING_ACCOUNT_CANNOT_PURCHASE_FREE_TRIAL = 0x8016CDEF;

        // Countries in the billable account (in payment method XML) of the donor and the Points account of the beneficiary mismatch
        public const uint XONLINE_E_BILLING_DONOR_BENEFICIARY_COUNTRY_MISMATCH = 0x8016CDF0;

        // The donor and the beneficiary are the same.
        public const uint XONLINE_E_BILLING_DONOR_BENEFICIARY_SAME = 0x8016CDF1;

        // The renewal does not exists.
        public const uint XONLINE_E_BILLING_RENEWAL_DOES_NOT_EXISTS = 0x8016AC9A;

        // The token schedule rennewal exists for this offer.
        public const uint XONLINE_E_BILLING_TOKEN_SCHEDULED_RENEWAL_EXISTS = 0x8016AC9C;

        // Specified Discount is invalid.
        public const uint XONLINE_E_BILLING_INVALID_DISCOUNT = 0x8016ACAD;

        // Could not insert into a discount table.
        public const uint XONLINE_E_BILLING_INSERT_DISCOUNT = 0x8016ACB2;

        // Only one discount permitted per subscription.
        public const uint XONLINE_E_BILLING_DISCOUNT_ALREADY_APPLIED = 0x8016ACB7;

        // Token is a discount coupon yet no discount was passed.
        public const uint XONLINE_E_BILLING_DISCOUNT_REQUIRED_FOR_TOKEN = 0x8016ACBC;

        // Token is a discount coupon and cannot be associated with a deal.
        public const uint XONLINE_E_BILLING_DISCOUNT_TOKEN = 0x8016ACC1;

        // Failed to insert record into discount_localize table.
        public const uint XONLINE_E_BILLING_INSERT_DISCOUNT_LOCALIZE = 0x8016ACC6;

        // Per Account Usage limit was exceeded for discount.
        public const uint XONLINE_E_BILLING_DISCOUNT_USAGE_EXCEEDED = 0x8016ACCB;

        // Token class and discount are not a valid combination.
        public const uint XONLINE_E_BILLING_DISCOUNT_TOKEN_CLASS_MISMATCH = 0x8016ACD0;

        // Partner does not have access to the specified customer type
        public const uint XONLINE_E_BILLING_INVALID_CUSTOMER_TYPE_FOR_PARTNER = 0x8016AD18;

        // Category should not be null.
        public const uint XONLINE_E_BILLING_NULL_CATEGORY = 0x8016AC62;

        // Account ID cannot be null.
        public const uint XONLINE_E_BILLING_NULL_ACCOUNTID = 0x8016AC63;

        // Subscription Ref ID cannot be null.
        public const uint XONLINE_E_BILLING_NULL_SUBSCRIPTIONREFID = 0x8016AC64;

        // Invalid Survey Result Code.
        public const uint XONLINE_E_BILLING_INVALID_SURVEYRESULTCODE = 0x8016AC65;

        // CD not found.
        public const uint XONLINE_E_BILLING_CD_NOTFOUND = 0x8016AC66;

        // Invalid Account ID.
        public const uint XONLINE_E_BILLING_INVALID_ACCOUNTID = 0x8016AC67;

        // Invalid AnonymousInfo Xml.
        public const uint XONLINE_E_BILLING_INVALID_ANONYMOUS_INFO_XML = 0x8016AC68;

        // Unsupported object type.
        public const uint XONLINE_E_BILLING_UNSUPPORTED_OBJECT_TYPE = 0x8016AC69;

        // Invalid Phone XML.
        public const uint XONLINE_E_BILLING_INVALID_PHONE_XML = 0x8016AC6A;

        // Invalid requestor info. Valid Requestor Info has a size limit of 256 Characters.
        public const uint XONLINE_E_BILLING_INVALID_REQUESTOR_INFO = 0x8016AC6C;

        // There are pending transactions on this deal or subscription.
        public const uint XONLINE_E_BILLING_PENDING_TRANSACTIONS = 0x8016ACAA;

        // The lineitem id and settlement id do not match
        public const uint XONLINE_E_BILLING_LINEITEM_SETTLEMENT_AMOUNT_NOT_MATCH = 0x801652D0;

        // Invalid original charge details
        public const uint XONLINE_E_BILLING_INVALID_ORIGINAL_CHARGE_DETAILS = 0x801652D5;

        // Partial Chargeback cannot be Processed
        public const uint XONLINE_E_BILLING_PARTIAL_CHAREGBACK = 0x801652D8;

        // Invalid lineitem id for reversal
        public const uint XONLINE_E_BILLING_INVALID_LINEITEM_ID_FOR_REVERSAL = 0x801652DA;

        // Invalid chargeback date. Chargeback date must greater or equals to original settlement date
        public const uint XONLINE_E_BILLING_INVALID_CHARGEBACK_DATE = 0x801652E9;

        // Invalid chargeback amount.
        public const uint XONLINE_E_BILLING_INVALID_CHARGEBACK_AMOUNT = 0x801652EE;

        // Tax was already offset for this line item.
        public const uint XONLINE_E_BILLING_ALREADY_OFFSET_TAX = 0x801652F1;

        // mappoint is not enabled for the country code.
        public const uint XONLINE_E_BILLING_COUNTRY_CODE_MAPPOINT_NOT_ENABLED = 0x80169CEB;

        // SCS had error connecting to mappoint due to some network problems.
        public const uint XONLINE_E_BILLING_NETWORK_ERROR_CONNECTING_TO_MAPPOINT = 0x8016CE4F;

        // SCS had some internal error connecting that is preventing connection to mappoint.
        public const uint XONLINE_E_BILLING_INTERNAL_ERROR_CONNECTING_TO_MAPPOINT = 0x8016CE50;

        // Mappoint returned 0 addresses.
        public const uint XONLINE_E_BILLING_ZERO_ADDRESSES_BY_MAPPOINT = 0x8016CE51;

        // UNKNOWN ERROR in MAPPOINT API.
        public const uint XONLINE_E_BILLING_UNKNOWN_ERROR = 0x8016CE52;

        // UNKNOWN ERROR ENCOUNTERED.
        public const uint XONLINE_E_BILLING_UPDATE_ADDRESS_UNKNOWN_ERROR = 0x8016ACA4;

        // Invalid AddressInfo Xml.
        public const uint XONLINE_E_BILLING_INVALID_ADDRESSINFOXML = 0x8016CE54;

        // Mappoint does not support Post Box Addresses currently.
        public const uint XONLINE_E_BILLING_POST_BOX_ERROR_MAPPOINT = 0x8016CE55;

        // The connection to Mappoint has timed out.
        public const uint XONLINE_E_BILLING_MAPPOINT_CONNECTION_MAPPOINT = 0x8016CE56;

        // Invalid Chargeback details provided as input
        public const uint XONLINE_E_BILLING_ERROR_INVALID_CHARGEBACK_INPUT_DETAILS = 0x8016D818;

        // Chargeback id not found
        public const uint XONLINE_E_BILLING_CHARGEBACK_NOT_FOUND = 0x8016D81D;

        // Chargeback id did not match
        public const uint XONLINE_E_BILLING_CHARGEBACK_NOT_MATCH = 0x8016D827;

        // Double chargeback
        public const uint XONLINE_E_BILLING_DOUBLE_CHARGEBACK = 0x8016D836;

        // Invalid chargebacklineitem id
        public const uint XONLINE_E_BILLING_INVALID_CHARGEBACK_LINEITEM_ID = 0x8016D83B;

        // Invalid reversal chargeback id
        public const uint XONLINE_E_BILLING_INVALID_CHARGEBACK_REVERSAL_ID = 0x8016D84A;

        // Invalid chargeback for reversal chargeback id
        public const uint XONLINE_E_BILLING_INVALID_CHARGEBACK_ID_FOR_REVERSAL_CHARGEBACK_ID = 0x8016D84F;

        // invalid lineitem id for chargeback id
        public const uint XONLINE_E_BILLING_INVALID_LINEITEM_ID_FOR_CHARGEBACK_ID = 0x8016D854;

        // invalid lineitem id
        public const uint XONLINE_E_BILLING_INVALID_LINEITEM_TYPE = 0x8016D859;

        // Double chargeback for reversal
        public const uint XONLINE_E_BILLING_DOUBLE_CHARGEBACK_FOR_REVERSAL = 0x8016D868;

        // The country of the address is not supported at this time
        public const uint XONLINE_E_BILLING_COUNTRY_NOT_SUPPORTED = 0x8016ACA5;

        // SCS has temporarily disabled MAPPOINT support for this country
        public const uint XONLINE_E_BILLING_COUNTRY_MAPPOINT_DISABLED = 0x8016ACA6;

        // The input parameter is incorrect
        public const uint XONLINE_E_BILLING_INVALID_PARAMETER = 0x8016ACA7;

        // Invalid ChargebackID Generation.
        public const uint XONLINE_E_BILLING_INVALID_CHARGEBACK_ID = 0x8016283C;

        // Error when Chargeback Processing Failure.
        public const uint XONLINE_E_BILLING_CHARGEBACK_PROCESSING_FAILURE = 0x8016283D;

        // Invalid Merchant Reference Number.
        public const uint XONLINE_E_BILLING_INVALID_MERCHANT_REFERENCE = 0x8016283E;

        // Error when any input details missing.
        public const uint XONLINE_E_BILLING_CHARGEBACK_INFO_MISSING = 0x8016283F;

        // Error while recording chargeback/reversal in Chargeback History table.
        public const uint XONLINE_E_BILLING_RECORD_CHARGEBACK_FAILED = 0x80162840;

        // Double Chargeback Reversal
        public const uint XONLINE_E_BILLING_DOUBLE_CHARGEBACK_REVERSAL = 0x80162841;

        // Chargeback Processing Reversal
        public const uint XONLINE_E_BILLING_REVERSAL_OF_PROCESSED_CHARGEBACK = 0x80162842;

        // Payment instrument not associated with subscription
        public const uint XONLINE_E_BILLING_MISMATCH_PAYMENT_SUBSCRIPTION = 0x80162843;

        // Subscription already converted or renewed
        public const uint XONLINE_E_BILLING_SUBSCRIPTION_ALREADY_CONVERTED_OR_RENEWED = 0x80162844;

        // Merchant Reference Number missing
        public const uint XONLINE_E_BILLING_MERCHANT_REFERENCE_NUMBER_MISSING = 0x80162845;

        // Invalid Encrypt Account number
        public const uint XONLINE_E_BILLING_INVALID_ENCRYPT_ACCOUNT_NUMBER = 0x80162846;

        // Subscription has been scheduled to renew
        public const uint XONLINE_E_BILLING_SUBSCRIPTION_SCHEDULED_RENEWAL = 0x80162847;

        // Account holder's profile already exists.
        public const uint XONLINE_E_BILLING_PROFILE_ALREADY_EXISTS = 0x80162848;

        // Account holder's profile does not exist.
        public const uint XONLINE_E_BILLING_PROFILE_DOES_NOT_EXIST = 0x80162849;

        // Account does not have an address associated with it.
        public const uint XONLINE_E_BILLING_ACCOUNT_WITHOUT_ADDRESS = 0x8016284A;

        // Payout preference (default) is not set.
        public const uint XONLINE_E_BILLING_NO_PAYOUT_PREFERENCE = 0x8016284B;

        // Payout preference (default) can not be deleted.
        public const uint XONLINE_E_BILLING_CAN_NOT_DELETE_DEFAULT_PAYOUT_PREFERENCE = 0x8016284C;

        // Invalid PayUserInfo XML.
        public const uint XONLINE_E_BILLING_INVALID_PAYUSERINFOXML = 0x8016284D;

        // Invalid UserProfile XML.
        public const uint XONLINE_E_BILLING_INVALID_USERPROFILEXML = 0x8016284E;

        // Account ID must not be specified.
        public const uint XONLINE_E_BILLING_CANNOT_SPECIFY_BILLABLE_ACCOUNT_ID = 0x8016284F;

        // Description length exceeded
        public const uint XONLINE_E_BILLING_DESCRIPTION_MAXLENGTH_EXCEEDED = 0x80162850;

        // RiME returns "Rejected"
        public const uint XONLINE_E_BILLING_RIME_REJECTED = 0x80162851;

        // Invalid Values were sent to RiME
        public const uint XONLINE_E_BILLING_RIME_INVALID_VALUE = 0x80162852;

        // Referral code not found in SCS database
        public const uint XONLINE_E_BILLING_REFERRAL_CODE_NOT_FOUND = 0x8016AC59;

        // There is no existing provisioning information to complete this call
        public const uint XONLINE_E_BILLING_MISSING_PROV_INFO = 0x8016D2FD;

        // Invalid Resource Type
        public const uint XONLINE_E_BILLING_INVALID_RESOURCE_TYPE = 0x8016AC5A;

        // fail when submit to payment provider
        public const uint XONLINE_E_BILLING_PAYMENT_PROVIDER_SUBMISSION_FAILED = 0x80164E2A;

        // declined when submit to payment provider
        public const uint XONLINE_E_BILLING_PAYMENT_PROVIDER_SUBMISSION_DECLINED = 0x80164E2B;

        // fail to encrypt file
        public const uint XONLINE_E_BILLING_ENCRYPTION_FAILURE = 0x80164E2C;

        // BDK_E_DMP_FIRST
        public const uint XONLINE_E_BILLING_DMP_FIRST = 0x8016FA00;

        // BDK_E_DMP_LAST
        public const uint XONLINE_E_BILLING_DMP_LAST = 0x8016FDE7;

        // Invalid target user information specified
        public const uint XONLINE_E_BILLING_INVALID_TARGET_USER_INFORMATION = 0x80167918;

        // Invalid delegate user information
        public const uint XONLINE_E_BILLING_INVALID_DELEGATE_USER_INFORMATION = 0x80167919;

        // Invalid source information
        public const uint XONLINE_E_BILLING_INVALID_SOURCE_USER_INFORMATION = 0x8016791A;

        // Invalid transaction Id
        public const uint XONLINE_E_BILLING_INVALID_TRANSACTION_INFORMATION = 0x8016791B;

        // Transaction information passed in does not match the information stored
        public const uint XONLINE_E_BILLING_NO_MATCHING_TRANSACTION = 0x8016791C;

        // Unable to find transaction in PENDING_PAYOUT state matching the input parameters
        public const uint XONLINE_E_BILLING_NO_MATCHING_PENDINGPAYOUT_TRANSACTION = 0x8016791D;

        // Unable to find transaction in PENDING state matching the input parameters
        public const uint XONLINE_E_BILLING_NO_MATCHING_PENDING_TRANSACTION = 0x8016791E;

        // BDK_E_ORDER_LAYER_FIRST
        public const uint XONLINE_E_BILLING_ORDER_LAYER_FIRST = 0x8016DAC1;

        // BDK_E_ORDER_LAYER_LAST
        public const uint XONLINE_E_BILLING_ORDER_LAYER_LAST = 0x8016DEA8;

        // BDK_E_TRANSACTION_LAYER_FIRST
        public const uint XONLINE_E_BILLING_TRANSACTION_LAYER_FIRST = 0x8016DEA9;

        // BDK_E_TRANSACTION_LAYER_LAST
        public const uint XONLINE_E_BILLING_TRANSACTION_LAYER_LAST = 0x8016E290;

        // SCS_E_CERT_INAVLID
        public const uint XONLINE_E_BILLING_CERT_INAVLID = 0x8016E678;

        // SCS_E_INAVLID_CALLING_PARTNER
        public const uint XONLINE_E_BILLING_INAVLID_CALLING_PARTNER = 0x8016E679;

        // BDK_E_RISK_EVALUATION_FAILED
        public const uint XONLINE_E_BILLING_RISK_EVALUATION_FAILED = 0x8016FDE9;

        // BDK_E_RISK_EVALUATION_EXCEPTION
        public const uint XONLINE_E_BILLING_RISK_EVALUATION_EXCEPTION = 0x8016FDEA;

        // BDK_E_RISK_EVALUATION_UNDEFINED
        public const uint XONLINE_E_BILLING_RISK_EVALUATION_UNDEFINED = 0x8016FDEB;

        // BDK_E_RISK_CONFIGURATION_ERROR
        public const uint XONLINE_E_BILLING_RISK_CONFIGURATION_ERROR = 0x8016FDEC;

        // BDK_E_RISK_NEXT
        public const uint XONLINE_E_BILLING_RISK_NEXT = 0x8016FDED;

        // Apartment number missing or not found
        public const uint XONLINE_E_BILLING_DAV_APARTMENT = 0x8016FE4C;

        // Insufficient address information
        public const uint XONLINE_E_BILLING_DAV_INSUFFICIENT = 0x8016FE4D;

        // House number or PO box not found
        public const uint XONLINE_E_BILLING_DAV_ID = 0x8016FE4E;

        // Multiple address matches found
        public const uint XONLINE_E_BILLING_DAV_MULTIPLE = 0x8016FE4F;

        // PO box identifier out of range
        public const uint XONLINE_E_BILLING_DAV_POBOX = 0x8016FE50;

        // Route service identified out of range
        public const uint XONLINE_E_BILLING_DAV_ROUTE = 0x8016FE51;

        // Street name not found
        public const uint XONLINE_E_BILLING_DAV_STREET = 0x8016FE52;

        // Postal code not found
        public const uint XONLINE_E_BILLING_DAV_POSTAL = 0x8016FE53;

        // Genreal address error
        public const uint XONLINE_E_BILLING_DAV_GENERAL = 0x8016FE54;

        // Missing required address field(s)
        public const uint XONLINE_E_BILLING_DAV_MISSING_DATA = 0x8016FE55;

        // Invalid address field(s)
        public const uint XONLINE_E_BILLING_DAV_INVALID_DATA = 0x8016FE56;

        // System failure during address check
        public const uint XONLINE_E_BILLING_DAV_SYSTEM_FAILURE = 0x8016FE57;

        // Timeout during DAV check
        public const uint XONLINE_E_BILLING_DAV_TIMEOUT = 0x8016FE58;

        // Delivery Address Verification system is not available at this time
        public const uint XONLINE_E_BILLING_DAV_DISABLED = 0x8016FE59;

        // BDK_E_RISK_LAST
        public const uint XONLINE_E_BILLING_RISK_LAST = 0x8016FFFF;

        // CVV reentry required
        public const uint XONLINE_E_BILLING_RISK_CVV_E_REENTRY_REQUIRED = 0x8016FDF0;

        // CVV reentry retryable failure
        public const uint XONLINE_E_BILLING_RISK_CVV_E_REENTRY_FAILED_RETRYABLE = 0x8016FDF1;

        // CVV reentry non retryable failure
        public const uint XONLINE_E_BILLING_RISK_CVV_E_REENTRY_FAILED_NONRETRYABLE = 0x8016FDF2;

     
    }
}
  