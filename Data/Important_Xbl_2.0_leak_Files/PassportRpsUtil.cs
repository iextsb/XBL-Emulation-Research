//
// PassportRpsUtil.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
//

using System;
using System.Reflection;

using xonline.common.mgmt;
using xonline.common.service;

using Microsoft.Passport.RPS;

namespace xonline.common.passport
{

    // -----------------------------------------------------------------------------------
    // PassportRpsWrapper
    //
    // Provides an instance of RPS with some helper functions, including static helpers
    // for dealing with instances of RPSTicket.
    //
    // It is recommended that you use this class and store an instance of it in the HTTP
    // Application object. At least, that's what the RPS docs do:
    //
    // /* within Application_Start method */
    // PassportRpsWrapper rps;
    // rps = new PassportRpsWrapper();
    // Application["globalRPS"] = rps;
    // rps.Initialize(null);
    //
    // /* in your application */
    // rpsSession = Application["globalRPS"];
    //
    // -----------------------------------------------------------------------------------
    public class PassportRpsWrapper
    {
        private RPS             _rps = null;
        private RPSApplicationAuth _rpsAppAuth = null;
        private AssemblyName    _AssemblyName = null;
        public string Version
        {
            get { return _AssemblyName.Version.ToString(); }
        }

        // We can expose more assembly properties as needed...

        public PassportRpsWrapper()
        {
            _rps = new RPS();
            _rps.Initialize(null);
            _rpsAppAuth = new RPSApplicationAuth(_rps);

            // Get version RPS that we are using
            _AssemblyName = _rps.GetType().Assembly.GetName();
        }

        // ---------------------------------------------------------------------------
        // GetRpsTicketFromToken - Retrieves an RPSTicket from the token string of the
        // form "t=<base64 encoded ticket>".
        //
        // - siteName : name of your site, e.g. test.xboxlive.com
        // - ticketToken : the base64 encoded ticket
        // - authPolicy : specifies authentication policy, e.g. "LBI", "MBI", "HBI". Null
        // is OK and will use the default in the config xml file.
        //
        // ---------------------------------------------------------------------------
        public RPSTicket GetRpsTicketFromToken(
            string siteName,
            string ticketToken,
            string authPolicy)
        {
            const uint  ticketType = 2; // compact tickets
            bool        validated  = false;
            RPSTicket   rpsTicket = null;

            using (RPSAuth rpsAuth = (RPSAuth) _rps.GetObject("rps.auth"))
            {
                using (RPSPropBag rpsPropBag = (RPSPropBag) _rps.GetObject("rps.property.bag"))
                {
                    try
                    {
                        // Step 1/2: authenticate
                        rpsTicket = rpsAuth.Authenticate(siteName, ticketToken, ticketType, rpsPropBag);

                        // Add optional required auth policy. If null, rps will use the 
                        // default policy in the config xml file.
                        if (authPolicy != null)
                        {
                            rpsPropBag["AuthPolicy"] = authPolicy;
                        }
                        
                        // Step 2/2: validate
                        validated = rpsTicket.Validate(rpsPropBag);

                        object reasonHrObj = rpsPropBag["ReasonHR"];
                        HResult reasonHr = reasonHrObj == null ? HResult.S_OK : ((uint)((int) reasonHrObj));

                        if ( !validated || reasonHr.IsFailure())
                        {
                            HandleError(reasonHr, null);
                        }
                    }
                    catch (System.Runtime.InteropServices.COMException e)
                    {
                        Xom.Trace(XomAreaName.passportTrace, LogLevel.L_HIGH, "GetRpsTicketFromToken: caught COMException: hr = " + ((HResult)(uint)e.ErrorCode) + ", Exception:\r\n" + e);

                        HandleError((uint)e.ErrorCode, e);
                    }
                }
            }

            return rpsTicket;
        }

        // ---------------------------------------------------------------------------
        // GetRpsTicketFromDelegationToken - Retrieves an RPSTicket from the 
        // delegation consent token 
        //
        // - siteName : name of your site, e.g. test.xboxlive.com
        // - ticketToken : the base64 encoded ticket
        // - authPolicy : specifies authentication policy, e.g. "LBI", "MBI", "HBI". Null
        // is OK and will use the default in the config xml file.
        //
        // ---------------------------------------------------------------------------
        public RPSTicket GetRpsTicketFromDelegationToken(
            string siteName,
            string delegationToken,
            string[] offerActions)
        {
            bool[] consents;
            RPSTicket rpsTicket = null;

            rpsTicket = GetRpsTicketFromDelegationToken(siteName, delegationToken, offerActions, out consents);

            foreach (bool consent in consents)
            {
                if (!consent)
                {
                    HandleError(HResult.XONLINE_E_PP_E_RPS_NOT_ALL_OFFER_ACTIONS_CONSENTED, null);
                }
            }

            return rpsTicket;
        }

        // ---------------------------------------------------------------------------
        // GetRpsTicketFromDelegationToken - Retrieves an RPSTicket from the 
        // delegation consent token 
        //
        // - siteName : name of your site, e.g. test.xboxlive.com
        // - ticketToken : the base64 encoded ticket
        // - authPolicy : specifies authentication policy, e.g. "LBI", "MBI", "HBI". Null
        // is OK and will use the default in the config xml file.
        //
        // ---------------------------------------------------------------------------
        public RPSTicket GetRpsTicketFromDelegationToken
            ( string siteName
            , string delegationToken
            , string[] offerActions
            , out bool[] consents
            )
        {
            bool[] isGranular;
            string[] contexts;
            RPSTicket rpsTicket = null;

            consents = null;

            try
            {
                _rpsAppAuth.ValidateConsent(siteName, delegationToken, offerActions, out isGranular, out contexts, out consents, out rpsTicket);
            }
            catch (System.Runtime.InteropServices.COMException e)
            {
                Xom.Trace(XomAreaName.passportTrace, LogLevel.L_HIGH, "GetRpsTicketFromDelegationToken: caught COMException: hr = " + ((HResult)(uint)e.ErrorCode) + ", Exception:\r\n" + e);

                HandleError((uint)e.ErrorCode, e);
            }

            return rpsTicket;
        }

        // ---------------------------------------------------------------------------
        // GetAppIdFromTicket - given an RPSTicket, retrieve the AppId.
        // ---------------------------------------------------------------------------
        public static ulong GetAppIdFromTicket(RPSTicket rpsTicket)
        {
            uint highWord = (uint)rpsTicket.Property["AppIdHigh"];
            uint lowWord = (uint)rpsTicket.Property["AppIdLow"];

            return (ulong)Int64Convert.FromUintPair(highWord, lowWord);
        }

        // ---------------------------------------------------------------------------
        // GetCIdFromTicket - given an RPSTicket, retrieve the CId.
        // ---------------------------------------------------------------------------
        public static ulong GetCIdFromTicket(RPSTicket rpsTicket)
        {
            uint cidHigh = (uint) rpsTicket.Property["CIdHigh"];
            uint cidLow = (uint) rpsTicket.Property["CIdLow"];

            return (ulong) Int64Convert.FromUintPair(cidHigh, cidLow);
        }

        // ---------------------------------------------------------------------------
        // GetHexCIdFromTicket - given an RPSTicket, retrieve the HexCId.
        // ---------------------------------------------------------------------------
        public static ulong GetHexCIdFromTicket(RPSTicket rpsTicket)
        {
            return ulong.Parse(rpsTicket.Property["HexCId"].ToString(), System.Globalization.NumberStyles.HexNumber);
        }

        // ---------------------------------------------------------------------------
        // GetPuidFromTicket - given an RPSTicket, retrieve the Passport puid.
        // ---------------------------------------------------------------------------
        public static ulong GetPuidFromTicket(RPSTicket rpsTicket)
        {
            uint puidHigh = (uint) rpsTicket.Property["MemberIdHigh"];
            uint puidLow = (uint) rpsTicket.Property["MemberIdLow"];

            return (ulong) Int64Convert.FromUintPair(puidHigh, puidLow);
        }

        // FYI there is also AuthInstant, but I don't think we will find that of use
        
        // ---------------------------------------------------------------------------
        // GetNotAfterFromTicket - given an RPSTicket, retrieve the NotAfter as a DateTime.
        // ---------------------------------------------------------------------------
        public static DateTime GetIssueInstantDateTimeFromTicket(RPSTicket rpsTicket)
        {
            DateTime date19700101  = new DateTime(1970, 1, 1);

            return date19700101.AddSeconds((UInt32) rpsTicket.Property[ "IssueInstant" ]);
        }

        // ---------------------------------------------------------------------------
        // GetNotAfterDateFromTicket - given an RPSTicket, retrieve the NotAfter as a DateTime.
        // ---------------------------------------------------------------------------
        public static DateTime GetNotAfterDateTimeFromTicket(RPSTicket rpsTicket)
        {
            DateTime date19700101  = new DateTime(1970, 1, 1);

            return date19700101.AddSeconds((UInt32) rpsTicket.Property[ "NotAfter" ]);
        }

        // ---------------------------------------------------------------------------
        // GetExpiryTimeDateTimeFromTicket - given an RPSTicket, retrieve the ExpiryTime as a DateTime.
        // ---------------------------------------------------------------------------
        public static DateTime GetExpiryTimeDateTimeFromTicket(RPSTicket rpsTicket)
        {
            DateTime date19700101 = new DateTime(1970, 1, 1);

            return date19700101.AddSeconds((UInt32)rpsTicket.Property["ExpiryTime"]);
        }

        // ---------------------------------------------------------------------------
        // GetSessionKey - given an RPSTicket, retrieve the SessionKey
        // ---------------------------------------------------------------------------
        public static byte[] GetSessionKey(RPSTicket rpsTicket)
        {
            if (rpsTicket.Property["SessionKey"] != null)
            {
                // Do not under any circumstance use a System.Text.Encoder here.
                // The reason is that the underlying c++ RPS implementation will
                // create the sessionKey by simplying copying the array of bytes
                // into the BSTR buffer.
                // 
                // This means that there are potentially some characters in
                // the string that will decode to different values. EG:
                // 0x6A, 0xDE will decode to 0xFF, 0xFD.

                string sessionKeyString = (string) rpsTicket.Property["SessionKey"];
                Byte[] sessionKey       = new Byte[ sessionKeyString.Length * 2];

                for (int i = 0; i < sessionKeyString.Length; ++i)
                {
                    Int16 entry = (Int16) sessionKeyString[i];

                    sessionKey[(i*2) + 1] = (byte) (entry >>    8);
                    sessionKey[(i*2)    ] = (byte) (entry  & 0xFF);
                }
                return sessionKey;

            }
            return null;
        }

        // ---------------------------------------------------------------------------
        // HandleError - throw a friendly XRLException
        // ---------------------------------------------------------------------------
        private static void HandleError(HResult hrPassport, Exception innerEx)
        {
            Xom.Trace(XomAreaName.passportTrace, LogLevel.L_INFO, "HandleError: hrPassport = " + hrPassport + ", innerEx: " + (innerEx == null ? "" : innerEx.ToString()) );

            HResult xonlineHr = RpsToXonlineHResult(hrPassport);
            string rpsErr = RpsToErrorString(hrPassport);

            Xom.Trace(XomAreaName.passportTrace, LogLevel.L_INFO, "HandleError: hrPassport = " + hrPassport + " -> xonlineHr = " + xonlineHr + ", rpsErr=" + rpsErr);
            
            if (innerEx == null)
            {
                throw new XRLException(
                    xonlineHr,
                    XEvent.Id.COMMON_CODE_146,
                    "PassportRpsWrapper: RPSTicket.Validate failed with error {0}, Passport hr=0x{1:X}",
                    rpsErr,
                    hrPassport);
            }
            else
            {
                throw new XRLException(
                    xonlineHr,
                    XEvent.Id.COMMON_CODE_146,
                    innerEx,
                    "PassportRpsWrapper: RPSTicket.Validate failed with error {0}, Passport hr=0x{1:X}",
                    rpsErr,
                    hrPassport);
            }
        }

        // {{{ RPS error codes
        public static HResult RpsToXonlineHResult(uint rpsHr)
        {
            switch (rpsHr)
            {
            case PP_E_RPS_NOT_INITIALIZED: return HResult.XONLINE_E_RPS_NOT_INITIALIZED;
            case PP_E_RPS_FAILED_TO_CREATE_DOM: return HResult.XONLINE_E_RPS_FAILED_TO_CREATE_DOM;
            case PP_E_RPS_INTERNAL_ERROR: return HResult.XONLINE_E_RPS_INTERNAL_ERROR;
            case PP_E_RPS_INVALID_OBJECT_ID: return HResult.XONLINE_E_RPS_INVALID_OBJECT_ID;
            case PP_E_RPS_OBJECT_ID_CANNOT_OVERWRITE: return HResult.XONLINE_E_RPS_OBJECT_ID_CANNOT_OVERWRITE;
            case PP_E_RPS_FAILED_TO_TLS: return HResult.XONLINE_E_RPS_FAILED_TO_TLS;
            case PP_E_RPS_XML_FILE_ERROR: return HResult.XONLINE_E_RPS_XML_FILE_ERROR;
            case PP_E_RPS_READ_ONLY: return HResult.XONLINE_E_RPS_READ_ONLY;
            case PP_E_RPS_SERVER_CONFIG_ALREADY_INITTED: return HResult.XONLINE_E_RPS_SERVER_CONFIG_ALREADY_INITTED;
            case PP_E_RPS_INVALIDCONFIG: return HResult.XONLINE_E_RPS_INVALIDCONFIG;
            case PP_E_RPS_CERT_NOT_FOUND: return HResult.XONLINE_E_RPS_CERT_NOT_FOUND;
            case PP_E_RPS_SKIBUFFER_TOO_SMALL: return HResult.XONLINE_E_RPS_SKIBUFFER_TOO_SMALL;
            case PP_E_RPS_FILE_TOO_LARGE: return HResult.XONLINE_E_RPS_FILE_TOO_LARGE;
            case PP_E_RPS_INVALID_DATATYPE: return HResult.XONLINE_E_RPS_INVALID_DATATYPE;
            case PP_E_RPS_MORE_DATA: return HResult.XONLINE_E_RPS_MORE_DATA;
            case PP_E_RPS_INVALID_SIGNATURE: return HResult.XONLINE_E_RPS_INVALID_SIGNATURE;
            case PP_E_RPS_ENCRYPTEDKEY_TOO_LARGE: return HResult.XONLINE_E_RPS_ENCRYPTEDKEY_TOO_LARGE;
            case PP_E_RPS_DATA_INTEGRITY_CHECK_FAILED: return HResult.XONLINE_E_RPS_DATA_INTEGRITY_CHECK_FAILED;
            case PP_E_RPS_CERT_WITHOUT_PRIVATE_KEY: return HResult.XONLINE_E_RPS_CERT_WITHOUT_PRIVATE_KEY;
            case PP_E_RPS_NET_CONFIG_CACHE_ALREADY_INITTED: return HResult.XONLINE_E_RPS_NET_CONFIG_CACHE_ALREADY_INITTED;
            case PP_E_RPS_DOMAIN_ATTRIBUTE_NOT_FOUND: return HResult.XONLINE_E_RPS_DOMAIN_ATTRIBUTE_NOT_FOUND;
            case PP_E_RPS_INVALIDDATA: return HResult.XONLINE_E_RPS_INVALIDDATA;
            case PP_E_RPS_TICKET_NOT_INITIALIZED: return HResult.XONLINE_E_RPS_TICKET_NOT_INITIALIZED;
            case PP_E_RPS_TICKET_CANNOT_BE_INITIALIZED_MORE_THAN_ONCE: return HResult.XONLINE_E_RPS_TICKET_CANNOT_BE_INITIALIZED_MORE_THAN_ONCE;
            case PP_E_RPS_SAML_ASSERTION_MISSINGDATA: return HResult.XONLINE_E_RPS_SAML_ASSERTION_MISSINGDATA;
            case PP_E_RPS_INVALID_TIMEWINDOW: return HResult.XONLINE_E_RPS_INVALID_TIMEWINDOW;
            case PP_E_RPS_HTTP_BODY_REQUIRED: return HResult.XONLINE_E_RPS_HTTP_BODY_REQUIRED;
            case PP_E_RPS_INVALID_TICKET_TYPE: return HResult.XONLINE_E_RPS_INVALID_TICKET_TYPE;
            case PP_E_RPS_INVALID_SLIDINGWINDOW: return HResult.XONLINE_E_RPS_INVALID_SLIDINGWINDOW;
            case PP_E_RPS_REASON_INVALID_AUTHMETHOD: return HResult.XONLINE_E_RPS_REASON_INVALID_AUTHMETHOD;
            case PP_E_RPS_NO_SUCH_PROFILE_ATTRIBUTE: return HResult.XONLINE_E_RPS_NO_SUCH_PROFILE_ATTRIBUTE;
            case PP_E_RPS_INVALID_PROFILESCHEMA_TYPE: return HResult.XONLINE_E_RPS_INVALID_PROFILESCHEMA_TYPE;
            case PP_E_RPS_FAILED_DOWNLOAD: return HResult.XONLINE_E_RPS_FAILED_DOWNLOAD;
            case PP_E_RPS_INVALID_SITEID: return HResult.XONLINE_E_RPS_INVALID_SITEID;
            case PP_E_RPS_BASE64DECODE_FAILED: return HResult.XONLINE_E_RPS_BASE64DECODE_FAILED;
            case PP_E_RPS_REASON_TIMEWINDOW_EXPIRED: return HResult.XONLINE_E_RPS_REASON_TIMEWINDOW_EXPIRED;
            case PP_E_RPS_REASON_SLIDINGWINDOW_EXPIRED: return HResult.XONLINE_E_RPS_REASON_SLIDINGWINDOW_EXPIRED;
            case PP_E_RPS_CERT_INVALID_KEY_SPEC: return HResult.XONLINE_E_RPS_CERT_INVALID_KEY_SPEC;
            case PP_E_RPS_INTERNAL_ERROR_CODE_UNSET_IN_EXCEPTION: return HResult.XONLINE_E_RPS_INTERNAL_ERROR_CODE_UNSET_IN_EXCEPTION;
            case PP_E_RPS_REASON_INVALID_AUTHINSTANT_DATATYPE: return HResult.XONLINE_E_RPS_REASON_INVALID_AUTHINSTANT_DATATYPE;
            case PP_E_RPS_REASON_HTTPS_OR_ENCRYPTED_TICKET_NEEDED: return HResult.XONLINE_E_RPS_REASON_HTTPS_OR_ENCRYPTED_TICKET_NEEDED;
            case PP_E_RPS_REASON_INCORRECT_IV_BYTES: return HResult.XONLINE_E_RPS_REASON_INCORRECT_IV_BYTES;
            case PP_E_RPS_REASON_PASSPORT_F_ERROR_ENCOUNTERED: return HResult.XONLINE_E_RPS_REASON_PASSPORT_F_ERROR_ENCOUNTERED;
            case PP_E_RPS_NO_SESSION_KEY: return HResult.XONLINE_E_RPS_NO_SESSION_KEY;
            case PP_E_RPS_INVALID_COOKIE_NAME: return HResult.XONLINE_E_RPS_INVALID_COOKIE_NAME;
            case PP_E_RPS_INVALID_AUTHPOLICY: return HResult.XONLINE_E_RPS_INVALID_AUTHPOLICY;
            case PP_E_RPS_INVALID_ENCRYPT_ALGID: return HResult.XONLINE_E_RPS_INVALID_ENCRYPT_ALGID;
            case PP_E_RPS_REASON_POST_TICKET_TIMEWINDOW_EXPIRED: return HResult.XONLINE_E_RPS_REASON_POST_TICKET_TIMEWINDOW_EXPIRED;
            case PP_E_RPS_TICKET_HAS_NO_SESSIONKEY: return HResult.XONLINE_E_RPS_TICKET_HAS_NO_SESSIONKEY;
            case PP_E_RPSDATA_DATA_TOO_LARGE: return HResult.XONLINE_E_RPSDATA_DATA_TOO_LARGE;
            case PP_E_RPSDATA_INVALID_DATATYPE: return HResult.XONLINE_E_RPSDATA_INVALID_DATATYPE;
            case PP_E_RPSDATA_MORE_DATA: return HResult.XONLINE_E_RPSDATA_MORE_DATA;
            case PP_E_RPSDATA_INVALID_DATAOFFSET: return HResult.XONLINE_E_RPSDATA_INVALID_DATAOFFSET;
            case PP_E_RPSDATA_INVALIDDATA: return HResult.XONLINE_E_RPSDATA_INVALIDDATA;
            case PP_E_RPS_TICKET_HAS_NO_OFFERACTIONS: return HResult.XONLINE_E_PP_E_RPS_TICKET_HAS_NO_OFFERACTIONS;
            case PP_E_RPS_REASON_INVALID_OFFERACTIONS_DATATYPE: return HResult.XONLINE_E_PP_E_RPS_REASON_INVALID_OFFERACTIONS_DATATYPE;
            case PP_E_RPS_REASON_OFFERACTIONS_INVALID: return HResult.XONLINE_E_PP_E_RPS_REASON_OFFERACTIONS_INVALID;
            case PP_E_RPS_NO_OFFERACTIONS: return HResult.XONLINE_E_PP_E_RPS_NO_OFFERACTIONS;
            case PP_E_RPS_REASON_INVALID_ISSUEINSTANT_DATATYPE: return HResult.XONLINE_E_PP_E_RPS_REASON_INVALID_ISSUEINSTANT_DATATYPE;
            case PP_E_RPS_REASON_INVALID_EXPIRYTIME_DATATYPE: return HResult.XONLINE_E_PP_E_RPS_REASON_INVALID_EXPIRYTIME_DATATYPE;
            default: return HResult.XONLINE_E_PASSPORT_ERROR;
            }
        }

        public static string RpsToErrorString(uint rpsHr)
        {
            switch (rpsHr)
            {
            case PP_E_RPS_NOT_INITIALIZED: return "PP_E_RPS_NOT_INITIALIZED";
            case PP_E_RPS_FAILED_TO_CREATE_DOM: return "PP_E_RPS_FAILED_TO_CREATE_DOM";
            case PP_E_RPS_INTERNAL_ERROR: return "PP_E_RPS_INTERNAL_ERROR";
            case PP_E_RPS_INVALID_OBJECT_ID: return "PP_E_RPS_INVALID_OBJECT_ID";
            case PP_E_RPS_OBJECT_ID_CANNOT_OVERWRITE: return "PP_E_RPS_OBJECT_ID_CANNOT_OVERWRITE";
            case PP_E_RPS_FAILED_TO_TLS: return "PP_E_RPS_FAILED_TO_TLS";
            case PP_E_RPS_XML_FILE_ERROR: return "PP_E_RPS_XML_FILE_ERROR";
            case PP_E_RPS_READ_ONLY: return "PP_E_RPS_READ_ONLY";
            case PP_E_RPS_SERVER_CONFIG_ALREADY_INITTED: return "PP_E_RPS_SERVER_CONFIG_ALREADY_INITTED";
            case PP_E_RPS_INVALIDCONFIG: return "PP_E_RPS_INVALIDCONFIG";
            case PP_E_RPS_CERT_NOT_FOUND: return "PP_E_RPS_CERT_NOT_FOUND";
            case PP_E_RPS_SKIBUFFER_TOO_SMALL: return "PP_E_RPS_SKIBUFFER_TOO_SMALL";
            case PP_E_RPS_FILE_TOO_LARGE: return "PP_E_RPS_FILE_TOO_LARGE";
            case PP_E_RPS_INVALID_DATATYPE: return "PP_E_RPS_INVALID_DATATYPE";
            case PP_E_RPS_MORE_DATA: return "PP_E_RPS_MORE_DATA";
            case PP_E_RPS_INVALID_SIGNATURE: return "PP_E_RPS_INVALID_SIGNATURE";
            case PP_E_RPS_ENCRYPTEDKEY_TOO_LARGE: return "PP_E_RPS_ENCRYPTEDKEY_TOO_LARGE";
            case PP_E_RPS_DATA_INTEGRITY_CHECK_FAILED: return "PP_E_RPS_DATA_INTEGRITY_CHECK_FAILED";
            case PP_E_RPS_CERT_WITHOUT_PRIVATE_KEY: return "PP_E_RPS_CERT_WITHOUT_PRIVATE_KEY";
            case PP_E_RPS_NET_CONFIG_CACHE_ALREADY_INITTED: return "PP_E_RPS_NET_CONFIG_CACHE_ALREADY_INITTED";
            case PP_E_RPS_DOMAIN_ATTRIBUTE_NOT_FOUND: return "PP_E_RPS_DOMAIN_ATTRIBUTE_NOT_FOUND";
            case PP_E_RPS_INVALIDDATA: return "PP_E_RPS_INVALIDDATA";
            case PP_E_RPS_TICKET_NOT_INITIALIZED: return "PP_E_RPS_TICKET_NOT_INITIALIZED";
            case PP_E_RPS_TICKET_CANNOT_BE_INITIALIZED_MORE_THAN_ONCE: return "PP_E_RPS_TICKET_CANNOT_BE_INITIALIZED_MORE_THAN_ONCE";
            case PP_E_RPS_SAML_ASSERTION_MISSINGDATA: return "PP_E_RPS_SAML_ASSERTION_MISSINGDATA";
            case PP_E_RPS_INVALID_TIMEWINDOW: return "PP_E_RPS_INVALID_TIMEWINDOW";
            case PP_E_RPS_HTTP_BODY_REQUIRED: return "PP_E_RPS_HTTP_BODY_REQUIRED";
            case PP_E_RPS_INVALID_TICKET_TYPE: return "PP_E_RPS_INVALID_TICKET_TYPE";
            case PP_E_RPS_INVALID_SLIDINGWINDOW: return "PP_E_RPS_INVALID_SLIDINGWINDOW";
            case PP_E_RPS_REASON_INVALID_AUTHMETHOD: return "PP_E_RPS_REASON_INVALID_AUTHMETHOD";
            case PP_E_RPS_NO_SUCH_PROFILE_ATTRIBUTE: return "PP_E_RPS_NO_SUCH_PROFILE_ATTRIBUTE";
            case PP_E_RPS_INVALID_PROFILESCHEMA_TYPE: return "PP_E_RPS_INVALID_PROFILESCHEMA_TYPE";
            case PP_E_RPS_FAILED_DOWNLOAD: return "PP_E_RPS_FAILED_DOWNLOAD";
            case PP_E_RPS_INVALID_SITEID: return "PP_E_RPS_INVALID_SITEID";
            case PP_E_RPS_BASE64DECODE_FAILED: return "PP_E_RPS_BASE64DECODE_FAILED";
            case PP_E_RPS_REASON_TIMEWINDOW_EXPIRED: return "PP_E_RPS_REASON_TIMEWINDOW_EXPIRED";
            case PP_E_RPS_REASON_SLIDINGWINDOW_EXPIRED: return "PP_E_RPS_REASON_SLIDINGWINDOW_EXPIRED";
            case PP_E_RPS_CERT_INVALID_KEY_SPEC: return "PP_E_RPS_CERT_INVALID_KEY_SPEC";
            case PP_E_RPS_INTERNAL_ERROR_CODE_UNSET_IN_EXCEPTION: return "PP_E_RPS_INTERNAL_ERROR_CODE_UNSET_IN_EXCEPTION";
            case PP_E_RPS_REASON_INVALID_AUTHINSTANT_DATATYPE: return "PP_E_RPS_REASON_INVALID_AUTHINSTANT_DATATYPE";
            case PP_E_RPS_REASON_HTTPS_OR_ENCRYPTED_TICKET_NEEDED: return "PP_E_RPS_REASON_HTTPS_OR_ENCRYPTED_TICKET_NEEDED";
            case PP_E_RPS_REASON_INCORRECT_IV_BYTES: return "PP_E_RPS_REASON_INCORRECT_IV_BYTES";
            case PP_E_RPS_REASON_PASSPORT_F_ERROR_ENCOUNTERED: return "PP_E_RPS_REASON_PASSPORT_F_ERROR_ENCOUNTERED";
            case PP_E_RPS_NO_SESSION_KEY: return "PP_E_RPS_NO_SESSION_KEY";
            case PP_E_RPS_INVALID_COOKIE_NAME: return "PP_E_RPS_INVALID_COOKIE_NAME";
            case PP_E_RPS_INVALID_AUTHPOLICY: return "PP_E_RPS_INVALID_AUTHPOLICY";
            case PP_E_RPS_INVALID_ENCRYPT_ALGID: return "PP_E_RPS_INVALID_ENCRYPT_ALGID";
            case PP_E_RPS_REASON_POST_TICKET_TIMEWINDOW_EXPIRED: return "PP_E_RPS_REASON_POST_TICKET_TIMEWINDOW_EXPIRED";
            case PP_E_RPS_TICKET_HAS_NO_SESSIONKEY: return "PP_E_RPS_TICKET_HAS_NO_SESSIONKEY";
            case PP_E_RPSDATA_DATA_TOO_LARGE: return "PP_E_RPSDATA_DATA_TOO_LARGE";
            case PP_E_RPSDATA_INVALID_DATATYPE: return "PP_E_RPSDATA_INVALID_DATATYPE";
            case PP_E_RPSDATA_MORE_DATA: return "PP_E_RPSDATA_MORE_DATA";
            case PP_E_RPSDATA_INVALID_DATAOFFSET: return "PP_E_RPSDATA_INVALID_DATAOFFSET";
            case PP_E_RPSDATA_INVALIDDATA: return "PP_E_RPSDATA_INVALIDDATA";
            case PP_E_RPS_TICKET_HAS_NO_OFFERACTIONS: return "PP_E_RPS_TICKET_HAS_NO_OFFERACTIONS";
            case PP_E_RPS_REASON_INVALID_OFFERACTIONS_DATATYPE: return "PP_E_RPS_REASON_INVALID_OFFERACTIONS_DATATYPE";
            case PP_E_RPS_REASON_OFFERACTIONS_INVALID: return "PP_E_RPS_REASON_OFFERACTIONS_INVALID";
            case PP_E_RPS_NO_OFFERACTIONS: return "PP_E_RPS_NO_OFFERACTIONS";
            case PP_E_RPS_REASON_INVALID_ISSUEINSTANT_DATATYPE: return "PP_E_RPS_REASON_INVALID_ISSUEINSTANT_DATATYPE";
            case PP_E_RPS_REASON_INVALID_EXPIRYTIME_DATATYPE: return "PP_E_RPS_REASON_INVALID_EXPIRYTIME_DATATYPE";
            default: return "<Unknown error>";
            }
        }

        public static bool IsPassportError(HResult hr)
        {
            return (hr >= PP_E_RPS_NOT_INITIALIZED &&
                    hr <= PP_E_RPSDATA_INVALIDDATA);
        }

        public const uint PP_E_RPS_NOT_INITIALIZED                              = 0x80049200;
        public const uint PP_E_RPS_FAILED_TO_CREATE_DOM                         = 0x80049201;
        public const uint PP_E_RPS_INTERNAL_ERROR                               = 0x80049202;
        public const uint PP_E_RPS_INVALID_OBJECT_ID                            = 0x80049203;
        public const uint PP_E_RPS_OBJECT_ID_CANNOT_OVERWRITE                   = 0x80049204;
        public const uint PP_E_RPS_FAILED_TO_TLS                                = 0x80049205;
        public const uint PP_E_RPS_XML_FILE_ERROR                               = 0x80049206;
        public const uint PP_E_RPS_READ_ONLY                                    = 0x80049207;
        public const uint PP_E_RPS_SERVER_CONFIG_ALREADY_INITTED                = 0x80049208;
        public const uint PP_E_RPS_INVALIDCONFIG                                = 0x80049209;
        public const uint PP_E_RPS_CERT_NOT_FOUND                               = 0x8004920a;
        public const uint PP_E_RPS_SKIBUFFER_TOO_SMALL                          = 0x8004920b;
        public const uint PP_E_RPS_FILE_TOO_LARGE                               = 0x8004920c;
        public const uint PP_E_RPS_INVALID_DATATYPE                             = 0x8004920d;
        public const uint PP_E_RPS_MORE_DATA                                    = 0x8004920e;
        public const uint PP_E_RPS_INVALID_SIGNATURE                            = 0x8004920f;
        public const uint PP_E_RPS_ENCRYPTEDKEY_TOO_LARGE                       = 0x80049211;
        public const uint PP_E_RPS_DATA_INTEGRITY_CHECK_FAILED                  = 0x80049212;
        public const uint PP_E_RPS_CERT_WITHOUT_PRIVATE_KEY                     = 0x80049214;
        public const uint PP_E_RPS_NET_CONFIG_CACHE_ALREADY_INITTED             = 0x80049215;
        public const uint PP_E_RPS_DOMAIN_ATTRIBUTE_NOT_FOUND                   = 0x80049216;
        public const uint PP_E_RPS_INVALIDDATA                                  = 0x80049217;
        public const uint PP_E_RPS_TICKET_NOT_INITIALIZED                       = 0x80049218;
        public const uint PP_E_RPS_TICKET_CANNOT_BE_INITIALIZED_MORE_THAN_ONCE  = 0x80049219;
        public const uint PP_E_RPS_SAML_ASSERTION_MISSINGDATA                   = 0x8004921a;
        public const uint PP_E_RPS_INVALID_TIMEWINDOW                           = 0x8004921b;
        public const uint PP_E_RPS_HTTP_BODY_REQUIRED                           = 0x8004921d;
        public const uint PP_E_RPS_INVALID_TICKET_TYPE                          = 0x8004921e;
        public const uint PP_E_RPS_INVALID_SLIDINGWINDOW                        = 0x8004921f;
        public const uint PP_E_RPS_REASON_INVALID_AUTHMETHOD                    = 0x80049220;
        public const uint PP_E_RPS_NO_SUCH_PROFILE_ATTRIBUTE                    = 0x80049222;
        public const uint PP_E_RPS_INVALID_PROFILESCHEMA_TYPE                   = 0x80049223;
        public const uint PP_E_RPS_FAILED_DOWNLOAD                              = 0x80049224;
        public const uint PP_E_RPS_INVALID_SITEID                               = 0x80049226;
        public const uint PP_E_RPS_BASE64DECODE_FAILED                          = 0x80049227;
        public const uint PP_E_RPS_REASON_TIMEWINDOW_EXPIRED                    = 0x80049228;
        public const uint PP_E_RPS_REASON_SLIDINGWINDOW_EXPIRED                 = 0x80049229;
        public const uint PP_E_RPS_CERT_INVALID_KEY_SPEC                        = 0x8004922a;
        public const uint PP_E_RPS_INTERNAL_ERROR_CODE_UNSET_IN_EXCEPTION       = 0x8004922b;
        public const uint PP_E_RPS_REASON_INVALID_AUTHINSTANT_DATATYPE          = 0x8004922c;
        public const uint PP_E_RPS_REASON_HTTPS_OR_ENCRYPTED_TICKET_NEEDED      = 0x8004922d;
        public const uint PP_E_RPS_REASON_INCORRECT_IV_BYTES                    = 0x8004922e;
        public const uint PP_E_RPS_REASON_PASSPORT_F_ERROR_ENCOUNTERED          = 0x8004922f;
        public const uint PP_E_RPS_NO_SESSION_KEY                               = 0x80049230;
        public const uint PP_E_RPS_INVALID_COOKIE_NAME                          = 0x80049231;
        public const uint PP_E_RPS_INVALID_AUTHPOLICY                           = 0x80049232;
        public const uint PP_E_RPS_INVALID_ENCRYPT_ALGID                        = 0x80049233;
        public const uint PP_E_RPS_REASON_POST_TICKET_TIMEWINDOW_EXPIRED        = 0x80049234;
        public const uint PP_E_RPS_TICKET_HAS_NO_SESSIONKEY                     = 0x80049235;
        public const uint PP_E_RPS_TICKET_HAS_NO_OFFERACTIONS                   = 0x80049245;
        public const uint PP_E_RPS_REASON_INVALID_OFFERACTIONS_DATATYPE         = 0x80049246;
        public const uint PP_E_RPS_REASON_OFFERACTIONS_INVALID                  = 0x80049247;
        public const uint PP_E_RPS_NO_OFFERACTIONS                              = 0x80049248;
        public const uint PP_E_RPS_REASON_INVALID_ISSUEINSTANT_DATATYPE         = 0x80049250;
        public const uint PP_E_RPS_REASON_INVALID_EXPIRYTIME_DATATYPE           = 0x80049251;
        public const uint PP_E_RPSDATA_DATA_TOO_LARGE                           = 0x80049400;
        public const uint PP_E_RPSDATA_INVALID_DATATYPE                         = 0x80049401;
        public const uint PP_E_RPSDATA_MORE_DATA                                = 0x80049402;
        public const uint PP_E_RPSDATA_INVALID_DATAOFFSET                       = 0x80049403;
        public const uint PP_E_RPSDATA_INVALIDDATA                              = 0x80049404;


        // }}}

    }


    // -----------------------------------------------------------------------------------
    // PassportRpsUtil
    //
    // This is the static version of the PassportRpsWrapper. If you don't want to cache an
    // instance of PassportRpsWrapper in the application, or for whatever reason don't
    // want to use it, then this all-static class could be useful. It will keep a copy of
    // RPS around in a static.
    //
    // -----------------------------------------------------------------------------------
    public static class PassportRpsUtil
    {
        private static PassportRpsWrapper globalRps = null;

        static PassportRpsUtil()
        {
            globalRps = new PassportRpsWrapper();
        }

        public static RPSTicket GetRpsTicketFromToken(string siteName, string ticketToken)
        {
            return globalRps.GetRpsTicketFromToken(siteName, ticketToken, null);
        }

        public static ulong GetPuidFromTicket(RPSTicket rpsTicket)
        {
            ulong passportPuid = PassportRpsWrapper.GetPuidFromTicket(rpsTicket);

            Xom.Trace(XomAreaName.passportTrace, LogLevel.L_NORMAL, "PassportRpsUtil.GetPuidFromTicket: passportPuid: 0x" + passportPuid.ToString("X"));

            return passportPuid;
        }

        public static ulong GetPuidFromRpsTicketToken(string siteAddress, string ticketToken)
        {
            RPSTicket rpsTicket = GetRpsTicketFromToken(siteAddress, ticketToken);

            ulong puid = GetPuidFromTicket(rpsTicket);

            return puid;
        }

    }
}

