using System;
using System.Collections.Specialized;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Web;
using System.Web.Services.Protocols;
using System.Xml;

using xonline.common.config;

namespace xonline.common.service
{
    public abstract class BehaviorInjection
    {
        public string InjectionName { get { return _injectionName; } }
        public bool IsPassThrough { get { return _isPassThrough; } }
        public string InjectionLine
        {
            get { return String.Format("{0};{1};{2}", _injectionName, _specificParams, _genericParams); }
        }

        protected BehaviorInjection(string injectionName, string specificParams, string genericParams)
        {
            _injectionName = injectionName;
            _specificParams = specificParams;
            _genericParams = genericParams;
            _isPassThrough = ParameterParsingUtil.ParseAsNameValuePairs(genericParams)["passThrough"] != null;
        }

        private readonly string _injectionName;
        private readonly string _genericParams;
        private readonly string _specificParams;
        private readonly bool _isPassThrough;
    }


    public sealed class UrlRedirect : BehaviorInjection
    {
        public string Url { get { return _url; } }

        private UrlRedirect(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            _url = specificParams;
        }

        public static UrlRedirect Create(BehaviorRequest behaviorRequest)
        {
            return new UrlRedirect(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        private readonly string _url;
    }

    internal sealed class SprocFailure : BehaviorInjection
    {
        public void PerformFailureAction(string db, string sproc)
        {
            if (StripDbPrefixes(sproc.ToLower()) == _sproc || StripWebstorePrefixes(db.ToLower()) == _db)
            {
                if (_timeoutInMs.HasValue)
                {
                    Thread.Sleep(_timeoutInMs.Value);
                }
                if (_ex != null)
                {
                    throw _ex;
                }
            }
        }

        private SprocFailure(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams);

            if (String.IsNullOrEmpty(parameters["sproc"]) && String.IsNullOrEmpty(parameters["db"]))
            {
                throw new Exception(String.Format("SprocFailure must have one of sproc name or db name associated with it, but neither was found in '{0}'.", specificParams));
            }
            if (!String.IsNullOrEmpty(parameters["sproc"])  && !String.IsNullOrEmpty(parameters["db"]))
            {
                throw new Exception(String.Format("SprocFailure must have one of sproc name or db name associated with it, but both were found in '{0}'.", specificParams));
            }
            if (String.IsNullOrEmpty(parameters["exception"]) && String.IsNullOrEmpty(parameters["timeoutMS"]))
            {
                throw new Exception(String.Format("SprocFailure must have at least one of 'exception' and 'timeoutMS' but neither was found in '{0}'.", specificParams));
            }

            if (!String.IsNullOrEmpty(parameters["sproc"]))
            {
                _sproc = StripDbPrefixes(parameters["sproc"].ToLower());
            }

            if (!String.IsNullOrEmpty(parameters["db"]))
            {
                _db = parameters["db"].ToLower();
            }

            if (!String.IsNullOrEmpty(parameters["timeoutMS"]))
            {
                _timeoutInMs = Int32.Parse(parameters["timeoutMS"]);
            }

            // Exception is harder--we need to find that exception type and create our exception to throw later.
            if (!String.IsNullOrEmpty(parameters["exception"]))
            {
                Type exType = Type.GetType(parameters["exception"], true);
                ConstructorInfo ci = exType.GetConstructor(new Type[] { typeof(string) });
                _ex = (Exception)ci.Invoke(new object[] { String.Format("Sproc '{0}' failing by client request.", _sproc) });
            }
        }

        // This actually only normalizes the sproc in one way, which I found to be
        // the most common in our codebase. A more sophisticated solution could be used
        // if we find things with brackets or somthing.
        private string StripDbPrefixes(string rawSproc)
        {
            string prefix = "dbo.";
            if (rawSproc.StartsWith(prefix))
            {
                return rawSproc.Remove(0, prefix.Length);
            }
            else
            {
                return rawSproc;
            }
        }

        private string StripWebstorePrefixes(string rawDb)
        {
            int separatorIndex = rawDb.LastIndexOf('\\');

            if (separatorIndex != -1)
            {
                return rawDb.Substring(separatorIndex + 1);
            }
            else
            {
                return rawDb;
            }
        }

        public static void HandleBehaviorInjection(string db, string sproc)
        {
            // Short-circuit on an empty stored-proc
            if (String.IsNullOrEmpty(db) && String.IsNullOrEmpty(sproc))
            {
                return;
            }

            List<SprocFailure> sprocFailures;
            if (RequestHeaderBehaviorInjectionMgr.TryGetBehaviorInjections("SprocFailure", out sprocFailures))
            {
                sprocFailures.ForEach(delegate(SprocFailure sf) { sf.PerformFailureAction(db, sproc); });
            }
        }

        public static SprocFailure Create(BehaviorRequest behaviorRequest)
        {
            return new SprocFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        private readonly string _sproc;
        private readonly string _db;
        private readonly Exception _ex;
        private readonly int? _timeoutInMs;
    }

    public sealed class ABCHFailure : BehaviorInjection
    {
        public static void HandleBehaviorInjectionFailure()
        {
            bool forceFail = ForceFailOn;
            if (forceFail)
            {
                throw new ApplicationException("ABCHFailure behavior injected.");
            }
        }

        public static bool ForceFailOn
        {
            get
            {
                ABCHFailure obj;
                return RequestHeaderBehaviorInjectionMgr.TryGetBehaviorInjection("ABCHFailure", out obj);
            }
        }

        private ABCHFailure(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            if (!String.IsNullOrEmpty(specificParams))
            {
                throw new Exception(String.Format("ABCHFailure takes no parameters, but the parameter string '{0}' was passed.", specificParams));
            }
        }

        public static ABCHFailure Create(BehaviorRequest behaviorRequest)
        {
            return new ABCHFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }
    }


    public sealed class XbancMiss : BehaviorInjection
    {
        public bool ForceMiss { get { return true; } }

        public static bool HandleBehaviorInjectionQuery(uint[] retVals)
        {
            bool forceMiss = ForceMissOn;
            if (forceMiss)
            {
                for (int idx = 0; idx < retVals.Length; ++idx)
                {
                    retVals[idx] = HResult.S_FALSE;
                }
            }
            return forceMiss;
        }

        public static bool ForceMissOn
        {
            get
            {
                XbancMiss xbancMiss;
                return RequestHeaderBehaviorInjectionMgr.TryGetBehaviorInjection("XbancMiss", out xbancMiss) && xbancMiss.ForceMiss;
            }
        }

        private XbancMiss(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            if (!String.IsNullOrEmpty(specificParams))
            {
                throw new Exception(String.Format("XbancMiss takes no parameters, but the parameter string '{0}' was passed.", specificParams));
            }
        }

        public static XbancMiss Create(BehaviorRequest behaviorRequest)
        {
            return new XbancMiss(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }
    }

    public sealed class NpdbOverrideInjection : BehaviorInjection, ConfigInstance.IConfigurationOverride
    {
        public static string GetInjectedNpdbValue(string setting, string value)
        {
            List<NpdbOverrideInjection> npdbOverrides;
            if (!IsBlackListedSetting(setting) && RequestHeaderBehaviorInjectionMgr.TryGetBehaviorInjections("NpdbOverride", out npdbOverrides))
            {
                NpdbOverrideInjection noi = npdbOverrides.Find(delegate(NpdbOverrideInjection n) { return n._setting == setting; });
                if (noi != null)
                {
                    return noi._value;
                }
            }
            return value;
        }

        private NpdbOverrideInjection(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams, '\\');
            if (parameters.Count != 2 || String.IsNullOrEmpty(parameters["setting"]) || String.IsNullOrEmpty(parameters["value"]))
            {
                throw new Exception(String.Format(
                    "NpdbOverride takes exactly two parameters--'setting' and 'value'. Parameter string was {0}.", specificParams));
            }

            _setting = parameters["setting"];
            _value = parameters["value"];

            Config.DefaultInstance.ConfigurationOverride = this;
        }

        string ConfigInstance.IConfigurationOverride.GetInjectedNpdbValue(string setting, string value)
        {
            return NpdbOverrideInjection.GetInjectedNpdbValue(setting, value);
        }

        public static NpdbOverrideInjection Create(BehaviorRequest behaviorRequest)
        {
            return new NpdbOverrideInjection(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        private static bool IsBlackListedSetting(string setting)
        {
            return Array.Exists(s_blacklistedSettings, delegate(string s) { return setting == s; } );
        }

        private readonly string _setting;
        private readonly string _value;

        private static string[] s_blacklistedSettings = new string[] { Setting.bif_AllowBehaviorInjections };
    }


    public sealed class BehaviorRequest
    {
        public BehaviorRequest(string name, string specificParams, string genericParams)
        {
            // We need to trim the name before checking if the injection is registered
            _name = name.Trim();

            if (!RequestHeaderBehaviorInjectionMgr.IsBehaviorRegistered(_name))
            {
                throw new Exception(String.Format("Client is requesting unregistered behavior '{0}'.", name));
            }

            _specificParams = specificParams.Trim();
            _genericParams = genericParams.Trim();
        }

        public string Name { get { return _name; } }
        public string SpecificParams { get { return _specificParams; } }
        public string GenericParams { get { return _genericParams; } }

        private readonly string _name;
        private readonly string _specificParams;
        private readonly string _genericParams;
    }

    public sealed class DmpFailure : BehaviorInjection
    {
        public delegate void PostCallDelegate();

        internal class DmpApiBehavior
        {
            internal DmpApiBehavior(string api)
            {
                Api = api;
            }

            public string Api;
        }

        internal class DmpApiFailure : DmpApiBehavior
        {
            internal DmpApiFailure(string api, string error) : base(api)
            {
                Error = error;
            }
            public string Error;
        }

        internal class DmpApiTimeout : DmpApiBehavior
        {
            internal DmpApiTimeout(string api, int timeoutMillis) : base(api)
            {
                TimeoutMillis = timeoutMillis;
            }

            public int TimeoutMillis;
        }

        internal class DmpApiOutOfMemory : DmpApiBehavior
        {
            internal DmpApiOutOfMemory(string api) : base(api)
            {
            }
        }

        internal static DmpApiBehavior CreateNewDmpApiBehavior(string api, string error, string timeout)
        {
            if ( string.IsNullOrEmpty(api) )
            {
                throw new ArgumentNullException("CreateNewDmpApiBehavior must have an API name associated with it but none was found.");
            }

            if ( string.IsNullOrEmpty(error) && string.IsNullOrEmpty(timeout) )
            {
                throw new ArgumentException("CreateNewDmpApiBehavior must have either an error name or a timeout associated with it but none was found.");
            }

            if ( !string.IsNullOrEmpty(error) )
            {
                if ( error.Equals("System.OutOfMemoryException", StringComparison.InvariantCultureIgnoreCase) )
                {
                    return new DmpApiOutOfMemory(api);
                }
                else
                {
                    return new DmpApiFailure(api, error);
                }
            }
            else
            {
                int timeoutMillis = 1;
                return new DmpApiTimeout(api, timeoutMillis);
            }
        }

        internal static DmpApiBehavior CreateNewDmpApiBehavior(XmlReader rdr)
        {
            if ( rdr == null ) throw new ArgumentNullException("rdr");
            if ( rdr.NodeType != XmlNodeType.Element ) throw new ArgumentException("rdr must be positioned at an Element node.");

            string api = rdr.GetAttribute("api");
            string error = rdr.GetAttribute("error");
            string timeout = rdr.GetAttribute("timeout");

            return CreateNewDmpApiBehavior(api, error, timeout);
        }

        private DmpFailure(string injectionName, string specificParams, string genericParams) :
            base(injectionName, specificParams, genericParams)
        {
            List<DmpApiBehavior> apiBehaviorList = new List<DmpApiBehavior>();


            string xmlRootTag = "<" + injectionName + "List>";

            if ( specificParams.StartsWith(xmlRootTag) )
            {
                apiBehaviorList = InitBehaviorListFromXml(specificParams);
            }
            else
            {
                NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams);
                string api = parameters["api"];
                string error = parameters["error"];
                string timeout = parameters["timeout"];

                apiBehaviorList.Add(CreateNewDmpApiBehavior(api, error, timeout));
            }

            _dmpApiBehaviors = apiBehaviorList;
        }

        private List<DmpApiBehavior> InitBehaviorListFromXml(string xmlText)
        {
            string rootElementName = this.InjectionName + "List";

            List<DmpApiBehavior> apiBehaviorList = new List<DmpApiBehavior>();

            XmlReader rdr = new XmlTextReader(new StringReader(xmlText));
            rdr.MoveToContent();
            while (rdr.EOF == false)
            {
                if (rdr.Name == rootElementName)
                {
                    if (rdr.NodeType == XmlNodeType.EndElement)
                    {
                        rdr.Skip();
                    }
                    else
                    {
                        rdr.ReadStartElement();
                    }
                    continue;
                }

                if (rdr.Name == this.InjectionName)
                {
                    apiBehaviorList.Add(CreateNewDmpApiBehavior(rdr));
                }
                rdr.Skip();
            }

            return apiBehaviorList;
        }

        private static bool CanRetryError(string dmpError)
        {
            switch (dmpError)
            {
            case "DMP_E_UNKNOWNSERVER_ERROR":
            case "DMP_E_CONFIGURATION_ERROR":
            case "DMP_E_SYSTEM_INTERNAL_ERROR":
            case "DMP_E_PROMO_POINTS_UNAVAILIABLE":
                return true;
            default:
                return false;
            }
        }

        public PostCallDelegate PerformFailureAction(string dmpApi, ref int timeout)
        {
            PostCallDelegate noop = delegate() { };

            foreach (DmpApiBehavior apiBehavior in _dmpApiBehaviors)
            {
                if (apiBehavior.Api.Equals(dmpApi, StringComparison.InvariantCultureIgnoreCase))
                {
                    if ( apiBehavior is DmpApiFailure)
                    {
                        string dmpError = ((DmpApiFailure)apiBehavior).Error;

                        string detailMessage = "This error was artifically injected and was not generated by the actual DMP service.";

                        string canRetry = CanRetryError(dmpError).ToString().ToLower();

                        string innerXml = string.Format("<DMPErrorInfo xmlns=\"http://schemas.microsoft.com/DMP/2004/09/API\"><Property>DMP</Property><Error>{0}</Error><DetailMessage>{1}</DetailMessage><CanRetry>{2}</CanRetry></DMPErrorInfo>", dmpError, detailMessage, canRetry);

                        // create a Details element to return in the SoapException
                        XmlDocument doc = new XmlDocument();
                        XmlNode detailNode = doc.CreateNode(XmlNodeType.Element, SoapException.DetailElementName.Name, SoapException.DetailElementName.Namespace);

                        // construct the SoapException
                        SoapException se = new SoapException(detailMessage, SoapException.ClientFaultCode, HttpContext.Current.Request.Url.AbsoluteUri, detailNode);

                        // overwrite the InnerXml with the serialized DMPErrorInfo
                        se.Detail.InnerXml = innerXml;

                        throw se;
                    }
                    else if ( apiBehavior is DmpApiOutOfMemory )
                    {
                        PostCallDelegate postCall = delegate()
                            {
                                throw new OutOfMemoryException(string.Format("Artificial OutOfMemory exception introduced by BehaviorInjection. Call to DMP.{0} was successfully made", apiBehavior.Api));
                            };

                        return postCall;
                    }
                    else if ( apiBehavior is DmpApiTimeout )
                    {
                       timeout = ((DmpApiTimeout)apiBehavior).TimeoutMillis;

                        // For timeouts, it is possible that the DMP API call can
                        // succeed even with a timeout of 1 ms specified.
                        //
                        // This is presumably because the web service call completes
                        // before the internal timer has a chance to fire.
                        //
                        // This delegate will be called immediately after the DMP call
                        // completes and will force an artifical timeout exception.
                        PostCallDelegate postCall = delegate()
                            {
                                throw new WebException(string.Format("Artificial timeout for {0} introduced by BehaviorInjection. Call to DMP.{0} was successfully made", apiBehavior.Api), WebExceptionStatus.Timeout);
                            };

                        return postCall;
                    }
                }
            }

            return noop;
        }

        public static PostCallDelegate HandleBehaviorInjection(string dmpApi, ref int timeout)
        {
            PostCallDelegate noop = delegate() { };

            if ( string.IsNullOrEmpty(dmpApi) )
            {
                return noop;
            }

            DmpFailure dmpFailure;
            if ( RequestHeaderBehaviorInjectionMgr.TryGetBehaviorInjection("DmpFailure", out dmpFailure) )
            {
                return dmpFailure.PerformFailureAction(dmpApi, ref timeout);
            }
            else
            {
                // not a timeout so return a noop delegate
                return noop;
            }
        }

        public static DmpFailure Create(BehaviorRequest behaviorRequest)
        {
            return new DmpFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        List<DmpApiBehavior> _dmpApiBehaviors = null;
    }

    public sealed class PassportLoginFailure : BehaviorInjection
    {
        private PassportLoginFailure(string injectionName, string specificParams, string genericParams) :
            base(injectionName, specificParams, genericParams)
        {
            NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams);
            string faultcode = parameters["faultcode"];
            string faultstring = parameters["faultstring"];
            string timeout = parameters["timeout"];

            if ( string.IsNullOrEmpty(faultcode) && string.IsNullOrEmpty(timeout) )
            {
                throw new ArgumentNullException("PassportLoginFailure must have at least one of 'faultcode' or 'timeout' but neither was found in '{0}'.", specificParams);
            }

            if ( !string.IsNullOrEmpty(faultcode) )
            {
                _faultcode = faultcode;
                _faultstring = faultstring;
            }
            else
            {
                if ( !string.IsNullOrEmpty(timeout) )
                {
                    _timeoutMillis = Int32.Parse(timeout);
                }
                else
                {
                    _timeoutMillis = 0;
                }
            }
        }

        public string PerformFailureAction(ref int timeout)
        {
            string xmlReply = null;

            if ( !string.IsNullOrEmpty(_faultcode) )
            {
                string xmlReplyFormat =
                    "<?xml version='1.0' encoding='UTF-8'?>" +
                    "<S:Envelope xmlns:S='http://schemas.xmlsoap.org/soap/envelope/' xmlns:wsse='http://schemas.xmlsoap.org/ws/2002/04/secext' xmlns:psf='http://schemas.microsoft.com/Passport/SoapServices/SOAPFault'>" +
                        "<S:Fault>" +
                            "<faultcode>0x{0}</faultcode>" +
                            "<faultstring>{1} (this error was artificially injected and was not returned by the actual Passport Login API)</faultstring>" +
                        "</S:Fault>" +
                    "</S:Envelope>";

                xmlReply = string.Format(xmlReplyFormat, (_faultcode ?? ""), (_faultstring ?? ""));
            }
            else
            {
                // If the timeout value is 0, force an artificial timeout WebException to be thrown.
                // Between the granularity of the .NET timeout mechanism and the low latency of the
                // Passport EncryptedProxiedAuth API, specifying a timeout of 1 millisecond often
                // results in a successful call rather than a timeout.
                if ( _timeoutMillis.HasValue && _timeoutMillis.Value == 0 )
                {
                    throw new WebException("Artificial timeout introduced by BehaviorInjection.  No call to WLID was actually made.", WebExceptionStatus.Timeout);
                }

                timeout = _timeoutMillis.Value;
            }

            return xmlReply;
        }

        public static string HandleBehaviorInjection(ref int timeout)
        {
            PassportLoginFailure ppFailure;
            if ( RequestHeaderBehaviorInjectionMgr.TryGetBehaviorInjection("PassportLoginFailure", out ppFailure) )
            {
                return ppFailure.PerformFailureAction(ref timeout);
            }

            return null;
        }

        public static PassportLoginFailure Create(BehaviorRequest behaviorRequest)
        {
            return new PassportLoginFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        string  _faultcode     = string.Empty;
        string  _faultstring   = string.Empty;
        int?    _timeoutMillis = 0;
    }

    public sealed class MusicnetFailure : BehaviorInjection
    {
        public void PerformFailureAction(string api, string server, string transactionId, ref int timeout)
        {
            if ( api.Equals(_api, StringComparison.InvariantCultureIgnoreCase) )
            {
                if ( _timeoutMillis.HasValue )
                {
                    timeout = _timeoutMillis.Value;
                }
                else
                {
                    string detailMsg = "This error was artifically injected and was not generated by the actual DMP service.";

                    string innerXml = string.Format("<EcommerceB2BServiceException xmlns=\"http://ws.musicnet.com\"><code>{0}</code><details>{1}</details><message>{2}</message><server>{3}</server><transactionId>{4}</transactionId></EcommerceB2BServiceException>", _error, detailMsg, _message ?? "", server, transactionId);

                    // create a Details element to return in the SoapException
                    XmlDocument doc = new XmlDocument();
                    XmlNode detailNode = doc.CreateNode(XmlNodeType.Element, SoapException.DetailElementName.Name, SoapException.DetailElementName.Namespace);

                    // construct the SoapException
                    SoapException se = new SoapException(detailMsg, SoapException.ClientFaultCode, HttpContext.Current.Request.Url.AbsoluteUri, detailNode);

                    // overwrite the InnerXml with the serialized DMPErrorInfo
                    se.Detail.InnerXml = innerXml;

                    throw se;
                }
            }
        }

        private MusicnetFailure(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams);

            string api = parameters["api"];

            if ( string.IsNullOrEmpty(api) )
            {
                throw new Exception(String.Format("MusicnetFailure must have an API name associated with it but none was found in '{0}'.", specificParams));
            }

            _api = api;

            string error = parameters["error"];
            string timeout = parameters["timeout"];

            if ( string.IsNullOrEmpty(error) && string.IsNullOrEmpty(timeout) )
            {
                throw new Exception(String.Format("MusicnetFailure must have at least one of 'error' and 'timeout' but neither was found in '{0}'.", specificParams));
            }

            if ( !string.IsNullOrEmpty(error) )
            {
                _error = error;
                _message = parameters["message"];
            }
            else
            {
                if ( !string.IsNullOrEmpty(timeout) )
                {
                    _timeoutMillis = Int32.Parse(timeout);
                }
                else
                {
                    _timeoutMillis = 1;
                }
            }

        }

        public static void HandleBehaviorInjection(string api, string transactionId, ref int timeout)
        {
            MusicnetFailure mnetFailure;
            if (RequestHeaderBehaviorInjectionMgr.TryGetBehaviorInjection("MusicnetFailure", out mnetFailure))
            {
                mnetFailure.PerformFailureAction(api, Environment.MachineName, transactionId, ref timeout);
            }
        }

        public static MusicnetFailure Create(BehaviorRequest behaviorRequest)
        {
            return new MusicnetFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        string _api = string.Empty;
        string _error = string.Empty;
        string _message = string.Empty;
        int?   _timeoutMillis;
    }

    public sealed class DummyScsFailure : BehaviorInjection
    {
        private DummyScsFailure(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams);

            string api = parameters["api"];

            if ( string.IsNullOrEmpty(api) )
            {
                throw new Exception(String.Format("ScsFailure must have an API name associated with it but none was found in '{0}'.", specificParams));
            }

            string error = parameters["error"];
            string timeout = parameters["timeout"];

            if ( string.IsNullOrEmpty(error) && string.IsNullOrEmpty(timeout) )
            {
                throw new Exception(String.Format("DummyScsFailure must have at least one of 'error' and 'timeout' but neither was found in '{0}'.", specificParams));
            }
        }

        public static DummyScsFailure Create(BehaviorRequest behaviorRequest)
        {
            return new DummyScsFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        public void PerformFailureAction(string api, ref int timeout)
        {
        }
    }
    public sealed class DummyCTPFailure : BehaviorInjection
    {
        private DummyCTPFailure(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams);

            string api = parameters["api"];

            if (string.IsNullOrEmpty(api))
            {
                throw new Exception(String.Format("ctpFailure must have an API name associated with it but none was found in '{0}'.", specificParams));
            }

            string error = parameters["error"];
            string timeout = parameters["timeout"];

            if (string.IsNullOrEmpty(error) && string.IsNullOrEmpty(timeout))
            {
                throw new Exception(String.Format("DummyCTPFailure must have at least one of 'error' and 'timeout' but neither was found in '{0}'.", specificParams));
            }
        }

        public static DummyCTPFailure Create(BehaviorRequest behaviorRequest)
        {
            return new DummyCTPFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        public void PerformFailureAction(string api, ref int timeout)
        {
        }
    }

    public sealed class UpsFailure : BehaviorInjection
    {
        private UpsFailure(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams);

            string api = parameters["api"];

            if ( string.IsNullOrEmpty(api) )
            {
                throw new Exception(String.Format("UpsFailure must have an API name associated with it but none was found in '{0}'.", specificParams));
            }

            _api = api;

            string error = parameters["error"];
            string timeout = parameters["timeout"];

            if ( string.IsNullOrEmpty(error) && string.IsNullOrEmpty(timeout) )
            {
                throw new Exception(String.Format("UpsFailure must have at least one of 'error' and 'timeout' but neither was found in '{0}'.", specificParams));
            }

            if ( !string.IsNullOrEmpty(timeout) )
            {
                _timeoutMillis = Int32.Parse(timeout);
            }
            else
            {
                _timeoutMillis = 0;
            }
        }

        public static void HandleBehaviorInjection(string api, ref int timeout)
        {
            UpsFailure upsFailure;
            if (RequestHeaderBehaviorInjectionMgr.TryGetBehaviorInjection("UpsFailure", out upsFailure))
            {
                upsFailure.PerformFailureAction(api, ref timeout);
            }
        }

        public static UpsFailure Create(BehaviorRequest behaviorRequest)
        {
            return new UpsFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        public void PerformFailureAction(string api, ref int timeout)
        {
            if ( api.Equals(_api, StringComparison.InvariantCultureIgnoreCase) )
            {
                // If the timeout value is 0, force an artificial timeout WebException to be thrown.
                // Between the granularity of the .NET timeout mechanism and the low latency of UPS,
                // specifying a timeout of 1 millisecond often results in a successful call rather than
                // a timeout.
                if ( _timeoutMillis.HasValue )
                {
                    if ( _timeoutMillis.Value == 0 )
                    {
                        throw new WebException("Artificial UPS timeout introduced by BehaviorInjection.  No call to UPS was actually made.", WebExceptionStatus.Timeout);
                    }
                    else
                    {
                        timeout = _timeoutMillis.Value;
                    }
                }
            }
        }

        string _api;
        int? _timeoutMillis;
    }

    public sealed class DummyFinBusFailure : BehaviorInjection
    {
        public void PerformFailureAction(string api, ref int timeout)
        {
            // This method should never be called because the FinBusPublisher service will replace the
            // behavior injection handler for FinBusFailure with one that has the EDIS FaultException
            // contract compiled in.
            throw new Exception(string.Format("DummyFinBusFailure.PerformFailureAction: called for api: {0}; this should never happen!", api));
        }

        private DummyFinBusFailure(string injectionName, string specificParams, string genericParams)
            : base(injectionName, specificParams, genericParams)
        {
            NameValueCollection parameters = ParameterParsingUtil.ParseAsNameValuePairs(specificParams);

            string api = parameters["api"];

            if ( string.IsNullOrEmpty(api) )
            {
                throw new Exception(String.Format("FinBusFailure must have an API name associated with it but none was found in '{0}'.", specificParams));
            }

            _api = api;

            string errorCode = parameters["errorCode"];
            string timeout = parameters["timeout"];

            if ( string.IsNullOrEmpty(errorCode) && string.IsNullOrEmpty(timeout) )
            {
                throw new Exception(String.Format("FinBusFailure must have at least one of 'errorCode' and 'timeout' but neither was found in '{0}'.", specificParams));
            }

            if ( !string.IsNullOrEmpty(errorCode) )
            {
                // 1002 is the one known error code that has been returned by FinBus
                _errorCode = SafeConvert.ToInt32(errorCode, 1002);
                _message = parameters["message"];
            }
            else
            {
                if ( !string.IsNullOrEmpty(timeout) )
                {
                    _timeoutMillis = Int32.Parse(timeout);
                }
                else
                {
                    _timeoutMillis = 1;
                }
            }

        }

        public static void HandleBehaviorInjection(string api, ref int timeout)
        {
            // This method should never be called because the FinBusPublisher service will replace the
            // behavior injection handler for FinBusFailure with one that has the EDIS FaultException
            // contract compiled in.
            throw new Exception(string.Format("DummyFinBusFailure.HandleBehaviorInjection: called for api: {0}; this should never happen!", api));
        }

        public static DummyFinBusFailure Create(BehaviorRequest behaviorRequest)
        {
            return new DummyFinBusFailure(behaviorRequest.Name, behaviorRequest.SpecificParams, behaviorRequest.GenericParams);
        }

        string _api = string.Empty;
        int? _errorCode;
        string _message = string.Empty;
        int?   _timeoutMillis;
    }

    public static class ParameterParsingUtil
    {
        public static List<BehaviorRequest> ParseAllBehaviors(string allBehaviors)
        {
            List<BehaviorRequest> behaviorRequests = new List<BehaviorRequest>();
            if (!String.IsNullOrEmpty(allBehaviors))
            {
                foreach (string request in allBehaviors.Split(','))
                {
                    behaviorRequests.Add(ParseBehaviorLine(request));
                }
            }
            return behaviorRequests;
        }

        public static NameValueCollection ParseAsNameValuePairs(string nameValueParams)
        {
            return ParseAsNameValuePairsImpl(nameValueParams, GetSplittingStrategy(null));
        }

        public static NameValueCollection ParseAsNameValuePairs(string nameValueParams, char escapeChar)
        {
            return ParseAsNameValuePairsImpl(nameValueParams, GetSplittingStrategy(escapeChar));
        }

        private static NameValueCollection ParseAsNameValuePairsImpl(string nameValueParams, ISplittingStrategy splitter)
        {
            NameValueCollection nvc = new NameValueCollection();

            if (!String.IsNullOrEmpty(nameValueParams))
            {
                foreach (string nameValue in splitter.Split(nameValueParams, ':'))
                {
                    string[] nameAndValue = nameValue.Split('=');
                    if (nameAndValue.Length != 2)
                    {
                        throw new Exception(String.Format(
                            "The behavior injection parameter string '{0}' parses incorrectly at parameter '{1}'.", nameValueParams, nameValue));
                    }
                    nvc[nameAndValue[0]] = nameAndValue[1];
                }
            }
            return nvc;
        }

        private static BehaviorRequest ParseBehaviorLine(string line)
        {
            string[] requestParts = line.Split(';');
            return new BehaviorRequest(requestParts[0], requestParts[1], requestParts.Length == 3 ? requestParts[2] : String.Empty);
        }

        private static ISplittingStrategy GetSplittingStrategy(char? escape)
        {
            if (escape.HasValue)
            {
                return new EscapingSplittingStrategy(escape.Value);
            }
            else
            {
                return NormalSplittingStrategy.GetInstance();
            }
        }

        private interface ISplittingStrategy
        {
            string[] Split(string s, char delim);
        }

        private class NormalSplittingStrategy : ISplittingStrategy
        {
            private NormalSplittingStrategy() { }

            public static NormalSplittingStrategy GetInstance()
            {
                return _instance;
            }

            public string[] Split(string s, char delim)
            {
                return s.Split(delim);
            }

            private static NormalSplittingStrategy _instance = new NormalSplittingStrategy();
        }

        private class EscapingSplittingStrategy : ISplittingStrategy
        {
            public EscapingSplittingStrategy(char escape)
            {
                _escape = escape;
            }

            public string[] Split(string s, char delim)
            {
                // First, replace escaped chars with a special character--converting the char to a string because for some reason replace won't do that.
                s = s.Replace(String.Format("{0}{1}", _escape, delim), new string(SPECIAL_CHAR, 1));

                // Now do our normal split:
                string[] initialSplit = s.Split(delim);

                // Walk through the initial split and replace the spacial character with the delimiter.
                return Array.ConvertAll<string, string>(initialSplit, delegate(string init) { return init.Replace(SPECIAL_CHAR, delim); });
            }

            private readonly char _escape;
            private const char SPECIAL_CHAR = (char)0x14; // This is the "Device Control 4" in the ASCII table. Hard to imagine anything having this in it.
        }
    }


    public static class RequestHeaderBehaviorInjectionMgr
    {
        static RequestHeaderBehaviorInjectionMgr()
        {
            AddBehaviorInjectionFactory("AlternateBillingUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternateMusicNetUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternateDmpUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternateWmisUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternatePassportUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternatePpCredentialServiceApiUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternatePpProfileServiceApiUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternatePpEncryptedProxiedAuthUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternateUpsUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternateABCHUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternateSingleRatingSessionUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternateAggregatorSessionUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("AlternateFinBusUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
            AddBehaviorInjectionFactory("SprocFailure", SprocFailure.Create, BehaviorInjectionFactoryFlags.AllowMultiple);
            AddBehaviorInjectionFactory("XbancMiss", XbancMiss.Create, BehaviorInjectionFactoryFlags.None);
            AddBehaviorInjectionFactory("ABCHFailure", ABCHFailure.Create, BehaviorInjectionFactoryFlags.None);
            AddBehaviorInjectionFactory("NpdbOverride", NpdbOverrideInjection.Create, BehaviorInjectionFactoryFlags.AllowMultiple);
            AddBehaviorInjectionFactory("DmpFailure", DmpFailure.Create, BehaviorInjectionFactoryFlags.None);
            AddBehaviorInjectionFactory("PassportLoginFailure", PassportLoginFailure.Create, BehaviorInjectionFactoryFlags.None);
            AddBehaviorInjectionFactory("MusicnetFailure", MusicnetFailure.Create, BehaviorInjectionFactoryFlags.None);
            AddBehaviorInjectionFactory("ScsFailure", DummyScsFailure.Create, BehaviorInjectionFactoryFlags.None);
            AddBehaviorInjectionFactory("UpsFailure", UpsFailure.Create, BehaviorInjectionFactoryFlags.None);
            AddBehaviorInjectionFactory("FinBusFailure", DummyFinBusFailure.Create, BehaviorInjectionFactoryFlags.None);
            AddBehaviorInjectionFactory("AlternateCTPUrl", UrlRedirect.Create, BehaviorInjectionFactoryFlags.AllowLegacy);
        }

        public static bool TryGetBehaviorInjection<T>(string injectionName, out T t)
            where T : BehaviorInjection
        {
            t = null;

            // If we don't allow injections at all, let's not incur this cost and potential for errors.
            if (!AllowBehaviorInjection)
            {
                return false;
            }

            if (TestBehaviorInjectionFactoryFlags(injectionName, BehaviorInjectionFactoryFlags.AllowMultiple))
            {
                throw new Exception(String.Format(
                    "Injection '{0}' allows multiples, but you are asking for only one. That is likely an error.", injectionName));
            }

            List<T> ts = null;
            if (TryGetBehaviorInjectionsImpl(injectionName, out ts))
            {
                t = ts[0];
                return true;
            }
            else
            {
                return false;
            }
        }

        public static bool TryGetBehaviorInjections<T>(string injectionName, out List<T> ts)
            where T : BehaviorInjection
        {
            ts = null;

            // If we don't allow injections at all, let's not incur this cost and potential for errors.
            if (!AllowBehaviorInjection)
            {
                return false;
            }

            if (!TestBehaviorInjectionFactoryFlags(injectionName, BehaviorInjectionFactoryFlags.AllowMultiple))
            {
                throw new Exception(String.Format(
                    "Injection {0} does not have the BehaviorInjectionFactoryFlags.AllowMultiple flag, but you asked for multiple.", injectionName));
            }

            return TryGetBehaviorInjectionsImpl(injectionName, out ts);
        }

        private static bool TryGetBehaviorInjectionsImpl<T>(string injectionName, out List<T> ts)
            where T : BehaviorInjection
        {
            // See if we have a registered behavior injection for this name. If not, that is considered an error,
            // since someone missed a step in creating the injection point.

            if (!IsBehaviorRegistered(injectionName))
            {
                throw new Exception(
                    String.Format("Attempting to get an injection behavior object for a non-registered injection name '{0}'.", injectionName));
            }

            ts = null;

            // Get the headers--if they are there, we have work to do. Otherwise, we just return false;
            List<BehaviorInjection> injections = null;
            if (!s_tdh.Data.TryGetValue(injectionName, out injections))
            {
                return false;
            }
            // Use our creation delegate to crfeate a BehaviorInjection-derived class.
            ts = injections.ConvertAll<T>(delegate(BehaviorInjection bi) { return (T) bi; } );
            return true;
        }


        public static void AddBehaviorInjections(NameValueCollection headers)
        {
            // If we allow behavior injections, then parse everything out.
            // If not, then we rely on the fact that s_tdh will always return us a valid
            // (empty) dictionary and therefore lookups will fail gracefully.
            if (AllowBehaviorInjection)
            {
                s_tdh.Data = new BehaviorInjectionDictionary(headers);
            }
        }

        public static void AddPassThroughBehaviorInjections(NameValueCollection headers)
        {
            foreach (List<BehaviorInjection> bis in s_tdh.Data.Values)
            {
                foreach (BehaviorInjection bi in bis)
                {
                    if (bi.IsPassThrough)
                    {
                        headers.Add(BEHAVIOR_INJECTION_KEY, bi.InjectionLine);
                    }
                }
            }
        }

        public static void ClearBehaviorInjections()
        {
            s_tdh.Data = null;
        }

        public static bool IsBehaviorRegistered(string behaviorName)
        {
            return FindRegisteredBehavior(behaviorName) != null;
        }

        private static BehaviorInjectionFactory FindRegisteredBehavior(string behaviorName)
        {
            return _behaviorInjectionFactories[behaviorName.ToLower()];
        }

        public static void AddBehaviorInjectionFactory(string behaviorName, BehaviorInjectionFactoryDelegate factoryDelegate, BehaviorInjectionFactoryFlags factoryFlags)
        {
            BehaviorInjectionFactory factory = new BehaviorInjectionFactory(behaviorName, factoryDelegate, factoryFlags);

            // add all factories to the dictionary
            _behaviorInjectionFactories.Add(behaviorName.ToLower(), factory);

            // legacy factories also need to be added to the legacy list
            if ( (factoryFlags & BehaviorInjectionFactoryFlags.AllowLegacy) == BehaviorInjectionFactoryFlags.AllowLegacy )
            {
                _legacyBehaviorInjectionFactories.Add(factory);
            }
        }

        public static void RemoveBehaviorInjectionFactory(string behaviorName)
        {
            _behaviorInjectionFactories.Remove(behaviorName.ToLower());
        }

        private static bool TestBehaviorInjectionFactoryFlags(string injectionName, BehaviorInjectionFactoryFlags flags)
        {
            return (FindRegisteredBehavior(injectionName).Flags & flags) == flags;
        }

        private static bool AllowBehaviorInjection
        {
            get
            {
                return Config.IsTestEnvironment() && Config.GetBoolSetting(Setting.bif_AllowBehaviorInjections);
            }
        }

        private sealed class BehaviorInjectionDictionary : Dictionary<string, List<BehaviorInjection>>
        {
            public BehaviorInjectionDictionary()
            {
            }

            public BehaviorInjectionDictionary(NameValueCollection headers)
            {
                // Get all the "new version" injections.
                AddBehaviorRequests(headers[BEHAVIOR_INJECTION_KEY]);

                // Get all the "legacy" injections.
                AddLegacyBehaviorRequests(headers);
            }

            private void AddBehaviorRequests(string requestHeader)
            {
                List<BehaviorRequest> behaviorRequests = ParameterParsingUtil.ParseAllBehaviors(requestHeader);
                behaviorRequests.ForEach(AddItem);
            }

            private void AddLegacyBehaviorRequests(NameValueCollection headers)
            {
                foreach (BehaviorInjectionFactory bif in _legacyBehaviorInjectionFactories)
                {
                    if (headers[bif.BehaviorName] != null)
                    {
                        AddItem(new BehaviorRequest(bif.BehaviorName, headers[bif.BehaviorName], String.Empty));
                    }
                }
            }

            private void AddItem(BehaviorRequest br)
            {
                AddItem(FindRegisteredBehavior(br.Name).FactoryDelegate(br));
            }

            private void AddItem(BehaviorInjection bi)
            {
                if (ContainsKey(bi.InjectionName))
                {
                    if (!TestBehaviorInjectionFactoryFlags(bi.InjectionName, BehaviorInjectionFactoryFlags.AllowMultiple))
                    {
                        throw new Exception(String.Format("Can only specify injection '{0}' once per request.", bi.InjectionName));
                    }
                }
                else
                {
                    this[bi.InjectionName] = new List<BehaviorInjection>();
                }

                this[bi.InjectionName].Add(bi);
            }
        }

        private static ThreadDataHelper<BehaviorInjectionDictionary> s_tdh = new ThreadDataHelper<BehaviorInjectionDictionary>();
        public readonly static string BEHAVIOR_INJECTION_KEY = "BEHAVIOR_INJECTIONS";

        // All active BehaviorInjectionFactories are tracked in this dictionary.  The key is
        // the behaviorName (e.g. "StoredProc", "ScsFailure") in lower-case.
        private static Dictionary<string,BehaviorInjectionFactory> _behaviorInjectionFactories = new Dictionary<string,BehaviorInjectionFactory>();


        // Legacy factories need to be quickly accessed so while they exist in the dictionary,
        // they are also tracked separately in a legacy-specific list so the dictionary does not
        // need to be scanned every time an injection is handled.
        private static List<BehaviorInjectionFactory> _legacyBehaviorInjectionFactories = new List<BehaviorInjectionFactory>();

        public delegate BehaviorInjection BehaviorInjectionFactoryDelegate(BehaviorRequest behaviorRequest);

        [Flags]
        public enum BehaviorInjectionFactoryFlags
        {
            None            = 0x00,
            AllowLegacy     = 0x01,
            AllowMultiple   = 0x02,
        }

        private sealed class BehaviorInjectionFactory
        {
            public BehaviorInjectionFactory(string behaviorName, BehaviorInjectionFactoryDelegate factoryDelegate, BehaviorInjectionFactoryFlags flags)
            {
                _behaviorName = behaviorName;
                _factoryDelegate = factoryDelegate;
                _flags = flags;
            }

            public string BehaviorName { get { return _behaviorName; } }
            public BehaviorInjectionFactoryDelegate FactoryDelegate { get { return _factoryDelegate; } }
            public BehaviorInjectionFactoryFlags Flags { get { return _flags; } }

            private readonly string _behaviorName;
            private readonly BehaviorInjectionFactoryDelegate _factoryDelegate;
            private readonly BehaviorInjectionFactoryFlags _flags;
        }
    }


    /*
     * Thin wrapper over TLS data. Pretty simple.
     */
    internal sealed class ThreadDataHelper<T>
        where T : class, new()
    {
        public ThreadDataHelper()
        {
            _tls = Thread.AllocateDataSlot();
        }

        public T Data
        {
            get { return (T) (Thread.GetData(_tls) ?? new T()); }
            set { Thread.SetData(_tls, value); }
        }

        private LocalDataStoreSlot _tls;
    }
}
