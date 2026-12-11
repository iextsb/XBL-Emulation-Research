using System;
using System.Collections.Generic;
using System.Text;
using System.Net;

namespace ServerTestFramework.Utilities
{
    public class BehaviorInjection
    {
        /// <summary>
        /// Different types of behavior injection.
        /// </summary>
        public enum INJECTION_TYPE
        {
            ALTERNATE_BILLING_URL = 0,
            ALTERNATE_MUSICNET_URL,
            ALTERNATE_DMP_URL,
            ALTERNATE_WMIS_URL,
            ALTERNATE_PASSPORT_URL,
            ALTERNATE_PASSPORT_CREDENTIAL_SERVICE_URL,
            ALTERNATE_PASSPORT_PROFILE_SERVICE_URL,
            ALTERNATE_PASSPORT_ENCRYPTED_PROXIED_AUTH_URL,
            ALTERNATE_UPS_URL,
            ALTERNATE_FINBUS_URL,
            ALTERNATE_ABCH_URL,
            ALTERNATE_CTP_URL,

            SPROC_FAILURE,
            XBANC_MISS,
            NPDB_OVERRIDE,
            DMP_FAILURE,
            PP_LOGIN_FAILURE,
            MUSICNET_FAILURE,
            SCS_FAILURE,
            UPS_FAILURE,
            ABCH_FAILURE,
            FINBUS_FAILURE,
            CTP_FAILURE,
        };

        /// <summary>
        /// Adds a new BEHAVIOR_INJECTION header to the header collection.
        /// </summary>
        /// <param name="_type">The type of behavior to add</param>
        /// <param name="_params">The specific parameters for the chosen bahavior</param>
        /// <param name="_passThrough">Should the bahaviors pass to other servers</param>
        public static string AddBehavior(INJECTION_TYPE _type, string _params, bool _passThrough)
        {
            switch (_type)
            {
                case INJECTION_TYPE.ALTERNATE_BILLING_URL:
                    return AddHeader(String.Format("AlternateBillingUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_MUSICNET_URL:
                    return AddHeader(String.Format("AlternateMusicNetUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_DMP_URL:
                    return AddHeader(String.Format("AlternateDmpUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_WMIS_URL:
                    return AddHeader(String.Format("AlternateWmisUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_PASSPORT_URL:
                    return AddHeader(String.Format("AlternatePassportUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_PASSPORT_CREDENTIAL_SERVICE_URL:
                    return AddHeader(String.Format("AlternatePpCredentialServiceApiUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_PASSPORT_PROFILE_SERVICE_URL:
                    return AddHeader(String.Format("AlternatePpProfileServiceApiUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_PASSPORT_ENCRYPTED_PROXIED_AUTH_URL:
                    return AddHeader(String.Format("AlternatePpEncryptedProxiedAuthUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_UPS_URL:
                    return AddHeader(String.Format("AlternateUpsUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_FINBUS_URL:
                    return AddHeader(String.Format("AlternateFinBusUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_ABCH_URL:
                    return AddHeader(String.Format("AlternateABCHUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ALTERNATE_CTP_URL:
                    return AddHeader(String.Format("AlternateCTPUrl;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.SPROC_FAILURE:
                    return AddHeader(String.Format("SprocFailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.XBANC_MISS:
                    return AddHeader(String.Format("XbancMiss;;{0}", (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.NPDB_OVERRIDE:
                    return AddHeader(String.Format("NpdbOverride;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.DMP_FAILURE:
                    return AddHeader(String.Format("DmpFailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.PP_LOGIN_FAILURE:
                    return AddHeader(String.Format("PassportLoginFailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.MUSICNET_FAILURE:
                    return AddHeader(String.Format("MusicnetFailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.SCS_FAILURE:
                    return AddHeader(String.Format("ScsFailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.UPS_FAILURE:
                    return AddHeader(String.Format("UpsFailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.ABCH_FAILURE:
                    return AddHeader(String.Format("ABCHFailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.FINBUS_FAILURE:
                    return AddHeader(String.Format("FinBusFailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
                case INJECTION_TYPE.CTP_FAILURE:
                    return AddHeader(String.Format("ctptransactionfailure;{0};{1}", _params, (_passThrough == true) ? "passThrough=" : ""));
            };
            return "";
        }

        public const string BIF_KEY = "BEHAVIOR_INJECTIONS: ";

        /// <summary>
        /// Generic Header.add() this will allow non standard adds
        /// </summary>
        /// <param name="_header"></param>
        public static string AddHeader(string _header)
        {
            return String.Format("{0}{1}\r\n", BIF_KEY, _header);
        }

        /// <summary>
        /// BIF supports multiple BIF requests in one header
        /// </summary>
        /// <param name="headers"></param>
        /// <returns></returns>
        public static string AddMultiBIFs(params string[] requests)
        {
            if (requests == null | requests.Length == 0)
                throw new UnexpectedTestResultException("Requests cannot be null or emtpy.");

            StringBuilder bifs = new StringBuilder();
            bifs.Append(BIF_KEY);
            foreach (string request in requests)
            {
                string sTemp = request.Remove(0, BIF_KEY.Length);
                sTemp = sTemp.Replace("\r\n", "");
                bifs.AppendFormat("{0},", sTemp);
            }
            bifs.Remove((bifs.Length - 1), 1);  // remove the last comma
            bifs.Append("\r\n");

            return bifs.ToString();
        }

        //^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
        // Specific Behavior Injection Adds
        //^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

        /// <summary>
        /// Adds an alternate Billing Url
        /// </summary>
        /// <param name="_url">The URL.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternateBillingUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_BILLING_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate MusicNet Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternateMusicNetUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_MUSICNET_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate DMP Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternateDmpUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_DMP_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate Wmis Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternateWmisUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_WMIS_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate Passport Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternatePassportUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_PASSPORT_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate Passport CredentialServiceApi Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternatePassportCredentialServiceUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_PASSPORT_CREDENTIAL_SERVICE_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate Passport ProfileServiceApi Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternatePassportProfileServiceUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_PASSPORT_PROFILE_SERVICE_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate Passport EncryptedProxiedAuth Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternatePassportEncryptedProxiedAuthUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_PASSPORT_ENCRYPTED_PROXIED_AUTH_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate UPS Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternateUpsUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_UPS_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate FinBus Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternateFinBusUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_FINBUS_URL, _url, _passThrough);
        }


        /// <summary>
        /// Adds an alternate ABCH Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternateABCHUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_ABCH_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds an alternate CTPTransactionService Url
        /// </summary>
        /// <param name="_url">The Url.</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddAlternateCTPUrl(string _url, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ALTERNATE_CTP_URL, _url, _passThrough);
        }

        /// <summary>
        /// Adds a specific sproc failure
        /// </summary>
        /// <param name="_sprocName">Name of the sproc to fail</param>
        /// <param name="_dbName">Name of the database on which to fail all sprocs</param>
        /// <param name="_exceptionToThrow">OPTIONAL: Exception to throw on failure</param>
        /// <param name="_timeoutMS">OPTIONAL: Delay in MS</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        /// <exception cref="InvalidOperationException">Thrown if both sproc name AND db name are provided, or when neither are.</exception>
        public static string AddSprocFailure(string _sprocName, string _dbName, string _exceptionToThrow, uint _timeoutMS, bool _passThrough)
        {
            bool hasSprocName = !String.IsNullOrEmpty(_sprocName);
            bool hasDbName = !String.IsNullOrEmpty(_dbName);

            if(!hasSprocName && !hasDbName)
            {
                throw new InvalidOperationException("SprocFailure requires either a Sproc name OR a DB name.");
            }
            if(hasSprocName && hasDbName)
            {
                throw new InvalidOperationException("SprocFailure should only have a Sproc name OR a DB name, not both.");
            }

            StringBuilder stringToSend = new StringBuilder();

            if(hasSprocName)
            {
                stringToSend.Append("sproc=");
                stringToSend.Append(_sprocName);
            }
            else
            {
                stringToSend.Append("db=");
                stringToSend.Append(_dbName);
            }

            if (!String.IsNullOrEmpty(_exceptionToThrow))
            {
                stringToSend.AppendFormat(":exception={0}", _exceptionToThrow);
            }

            if (_timeoutMS != 0)
            {
                stringToSend.AppendFormat(":timeoutMS={0}", _timeoutMS);
            }

            return AddBehavior(INJECTION_TYPE.SPROC_FAILURE, stringToSend.ToString(), _passThrough);
        }

        /// <summary>
        /// Adds an xbanc Mmiss
        /// </summary>
        /// <param name="_passThrough"></param>
        public static string AddXbancMiss(bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.XBANC_MISS, "", _passThrough);
        }

        public static string AddNpdbOverride(string _setting, string _value, bool _passThrough)
        {
            string stringToSend = String.Format("setting={0}:value={1}", _setting, _value);

            return AddBehavior(INJECTION_TYPE.NPDB_OVERRIDE, stringToSend, _passThrough);
        }

        /// <summary>
        /// Adds a specific DMP API failure
        /// </summary>
        /// <param name="_dmpApi">Name of the DMP API to fail</param>
        /// <param name="_dmpError">DMP error to raise</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddDmpFailure(string _dmpApi, string _dmpError, bool _passThrough)
        {
            string stringToSend = String.Format("api={0}:error={1}", _dmpApi, _dmpError);

            return AddBehavior(INJECTION_TYPE.DMP_FAILURE, stringToSend, _passThrough);
        }

        /// <summary>
        /// Adds a specific DMP API timeout
        /// </summary>
        /// <param name="_dmpApi">Name of the DMP API to fail</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddDmpTimeout(string _dmpApi, bool _passThrough)
        {
            string stringToSend = String.Format("api={0}:timeout=1", _dmpApi);

            return AddBehavior(INJECTION_TYPE.DMP_FAILURE, stringToSend, _passThrough);
        }

        /// <summary>
        /// Adds an XML fragment specifying one or more DMP API failures or timeouts
        /// </summary>
        /// <param name="dmpXmlText">XML fragment containing DMP API and/or timeout specifications</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddDmpBehaviorXml(string dmpXmlText, bool _passThrough)
        {
            return AddBehavior(INJECTION_TYPE.DMP_FAILURE, dmpXmlText, _passThrough);
        }

        /// <summary>
        /// Adds a Passport Login failure
        /// </summary>
        /// <param name="faultcode">Passport faultcode</param>
        /// <param name="faultstring">Passport faultstring</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddPassportLoginError(string faultcode, string faultstring, bool _passThrough)
        {
            string stringToSend = String.Format("faultcode={0}", faultcode);

            stringToSend += String.Format(":faultstring={0}", (faultstring ?? "Login failed with error 0x" + faultcode));

            return AddBehavior(INJECTION_TYPE.PP_LOGIN_FAILURE, stringToSend, _passThrough);
        }

        /// <summary>
        /// Adds a Passport Login timeout
        /// </summary>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddPassportLoginTimeout(bool _passThrough)
        {
            string stringToSend = "timeout=0";

            return AddBehavior(INJECTION_TYPE.PP_LOGIN_FAILURE, stringToSend, _passThrough);
        }

        /// <summary>
        /// Adds a specific DMP API failure
        /// </summary>
        /// <param name="error">Musicnet error code</param>
        /// <param name="message">Musicnet error message (optional)</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddMusicnetFailure(string api, int error, string message, bool _passThrough)
        {
            string stringToSend = String.Format("api={0}:error={1}", api, error.ToString("d"));

            if ( !string.IsNullOrEmpty(message) )
            {
                stringToSend += String.Format(":message={0}", message);
            }

            return AddBehavior(INJECTION_TYPE.MUSICNET_FAILURE, stringToSend, _passThrough);
        }

        /// <summary>
        /// Adds a specific Musicnet API timeout
        /// </summary>
        /// <param name="_dmpApi">Name of the DMP API to fail</param>
        /// <param name="_passThrough">Pass through behavior to other servers.</param>
        public static string AddMusicnetTimeout(string api, bool _passThrough)
        {
            string stringToSend = String.Format("api={0}:timeout=1", api);

            return AddBehavior(INJECTION_TYPE.MUSICNET_FAILURE, stringToSend, _passThrough);
        }

        /// <summary>
        /// Adds a specific SCS API failure
        /// </summary>
        /// <param name="api">Name of the SCS API to fail</param>
        /// <param name="error">SCS error to raise.  This can be either a name such as BDK_E_AUTHORIZATION_FAILED or a hex value such as 0x80047611.</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddScsFailure(string api, string error, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:error={1}", api, error);

            return AddBehavior(INJECTION_TYPE.SCS_FAILURE, stringToSend, passThrough);
        }

        /// <summary>
        /// Adds a specific SCS API timeout
        /// </summary>
        /// <param name="api">Name of the SCS API to timeout</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddScsTimeout(string api, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:timeout=1", api);

            return AddBehavior(INJECTION_TYPE.SCS_FAILURE, stringToSend, passThrough);
        }

        /// <summary>
        /// Adds a specific UPS API timeout
        /// </summary>
        /// <param name="api">Name of the UPS API to timeout</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddUpsTimeout(string api, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:timeout=0", api);

            return AddBehavior(INJECTION_TYPE.UPS_FAILURE, stringToSend, passThrough);
        }

        /// <summary>
        /// Adds a specific ABCH API timeout
        /// </summary>
        /// <param name="api">Name of the ABCH API to timeout</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddABCHFailure(bool passThrough)
        {
            return AddBehavior(INJECTION_TYPE.ABCH_FAILURE, "", passThrough);
        }

        /// <summary>
        /// Adds a specific FinBus API failure
        /// </summary>
        /// <param name="api">Name of the FinBus API to fail</param>
        /// <param name="errorCode">FinBus error code to include in FaultDetails</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddFinBusFailure(string api, int errorCode, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:errorCode={1}", api, errorCode);

            return AddBehavior(INJECTION_TYPE.FINBUS_FAILURE, stringToSend, passThrough);
        }

        /// <summary>
        /// Adds a specific FinBus API failure
        /// </summary>
        /// <param name="api">Name of the FinBus API to fail</param>
        /// <param name="errorCode">FinBus error code to include in FaultDetails</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddFinBusFailure(string api, int errorCode, string message, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:errorCode={1}:message={2}", api, errorCode, message);

            return AddBehavior(INJECTION_TYPE.FINBUS_FAILURE, stringToSend, passThrough);
        }

        /// <summary>
        /// Adds a specific FinBus API timeout
        /// </summary>
        /// <param name="api">Name of the FinBus API to fail</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddFinBusTimeout(string api, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:timeout=1", api);

            return AddBehavior(INJECTION_TYPE.FINBUS_FAILURE, stringToSend, passThrough);
        }

        /// <summary>
        /// Adds a specific CTPTransactionService API failure
        /// </summary>
        /// <param name="api">Name of the FinBus API to fail</param>
        /// <param name="error">CTP error to raise</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddCTPFailure(string api, string error, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:error={1}", api, error);

            return AddBehavior(INJECTION_TYPE.CTP_FAILURE, stringToSend, passThrough);
        }

        /// <summary>
        /// Adds a specific CTPTransactionService API timeout
        /// </summary>
        /// <param name="api">Name of the CTP API to fail</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddCTPTimeout(string api, int timeoutValue, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:timeout={1}", api, timeoutValue);

            return AddBehavior(INJECTION_TYPE.CTP_FAILURE, stringToSend, passThrough);
        }


        /// <summary>
        /// Adds a specific CTPTransactionService API timeout
        /// </summary>
        /// <param name="api">Name of the CTP API to fail</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddCTPTimeout(string api, bool passThrough)
        {
            string stringToSend = String.Format("api={0}:timeout=1", api);

            return AddBehavior(INJECTION_TYPE.CTP_FAILURE, stringToSend, passThrough);
        }

        /// <summary>
        /// Adds a specific failure for the CTPTransactionService Purchase API
        /// </summary>
        /// <param name="error">CTP error to raise</param>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddCTPPurchaseFailure(string error, bool passThrough)
        {
            return AddCTPFailure("Purchase", error, passThrough);
        }

        /// <summary>
        /// Adds a timeout for the CTPTransactionService Purchase API
        /// </summary>
        /// <param name="passThrough">Pass through behavior to other servers.</param>
        public static string AddCTPPurchaseTimeout(bool passThrough)
        {
            return AddCTPTimeout("Purchase", passThrough);
        }
    }
}
