using System;

using xonline.common.utilities2;

namespace xonline.common.service
{
    /// <summary>
    ///     This can be used as a generic validation module. To use this, do the following:
    ///     1)  Make the Validators that you will need (look around for existing ones first
    ///         as there's a chance you can reuse something.
    ///     1a) Implement DoCheckImpl on your new classes, see comment block
    ///         by that function declaration for details.
    ///     2)  Pass a bunch of Validators into MakeValidatorChain, which will return
    ///         a Validator that will do everything for you.
    ///     2a) In addition to the Validators, pass in the "final result" of the chain.
    ///     3)  Call DoCheck
    ///     3a) If this return true, you're good to go.
    ///     3b) If it returns false, we should not generate a certificate.  To get an
    ///         error message suitable for an exception, get the ErrorMessage property.
    /// </summary>
    ///
    /// <remarks>
    ///     Internally, the CertificateRequestChecker is basically a Chain of Responsiblity (GoF, page 233),
    ///     implemented as a linked-list of CertificateRequestGenerators.
    /// </remarks>
    public abstract class Validator
    {
        ///
        /// <summary>
        ///     Makes a Validator chain out of the Validators passed in.
        ///     Note that this alters the validators passed in--it doesn't clone them.
        /// </summary>
        ///
        /// <param name="finalResult">
        ///     Indicates whether the final result, if nothing has an opinion, should be true or false.
        ///     Note that these are modified as they are chained together.
        /// </param>
        /// <param name="validators">An array of validators to chain together, in the order in which they are passed in.</param>
        ///
        /// <returns>The first validator passed in, with the rest chained to it.</returns>
        ///
        public static Validator MakeValidatorChain(bool finalResult, params Validator[] validators)
        {
            if (validators == null || validators.Length <= 0)
            {
                throw new ArgumentException("You must pass in one or more valid Validators to make a Validator chain.", "validators");
            }

            int idx = 0;
            while (idx < validators.Length - 1)
            {
                validators[idx]._next = validators[idx + 1];
                ++idx;
            }
            validators[idx]._next = new EndOfChainValidator(finalResult);

            return validators[0];
        }


        ///
        /// <summary>
        ///     Actually do the check.
        /// </summary>
        ///
        /// <returns>Whether validation passed or failed.</returns>
        ///
        public bool DoCheck()
        {
            // Call the virtual checking function.
            // This is where the subclass gets to do its work.
            DoCheckResults result = DoCheckImpl();

            // If the subclass says this is absolutely a valid request
            // (as in a white-list case), then stop checking and
            // return true.  This indicates that no other check
            // could convince us that this is an invalid request.
            if (result == DoCheckResults.AbsoluteYes)
            {
                return true;
            }

            // If the subclass says this is absolutely not a valid
            // request, then stop checking and return false.  This
            // indicates that no other check could convince us that
            // this is a valid request.
            // Note that if we return false, we *must* have
            // set our ErrorMessage property.
            else if (result == DoCheckResults.AbsoluteNo)
            {
                if (String.IsNullOrEmpty(ErrorMessage))
                {
                    throw new ApplicationException("DoCheck is about to return false but has no error message.");
                }
                return false;
            }

            // If the subclass says "meh" then pass the decision down the list.
            else if (result == DoCheckResults.NoOpinion)
            {
                if (_next != null)
                    {
                    return _next.DoCheck();
                    }
                else
                    {
                    throw new ApplicationException("Use an EndOfChainCertificateChecker do a final yes or no answer.");
                    }
            }

            // This is an unexpected case which indicates that a member
            // has been added to DoCheckResults but hasn't been implemented
            // in this function, which would pretty much be the end
            // of the world.
            else
            {
                throw new ApplicationException(String.Format("Unexpected return value from DoCheckImpl: {0}.", result));
            }
        }


        ///
        /// <summary>
        ///     If DoCheck return false, this will contain an error message.
        /// </summary>
        ///
        /// <remarks>
        ///     Note that DoCheck could have return false because of
        ///     a checker further down in the list.  So if we don't
        ///     have a string and we aren't the last checker, we pass
        ///     the call down the list.
        ///
        ///     Subclasses can set the error message for themselves
        ///     using the protected setter.
        /// </remarks>
        ///
        /// <returns>An error string representing why the validation didn't pass.</returns>
        ///
        public string ErrorMessage
        {
            get
            {
                if (String.IsNullOrEmpty(_error) && _next != null)
                {
                    return _next.ErrorMessage;
                }
                else
                {
                    return _error;
                }
            }
            protected set { _error = value; }
        }


        ///
        /// <summary>
        ///     If DoCheck returns false, this will contain a logging string, which is 
        ///     shorter than the normal error message
        /// </summary>
        ///
        /// <remarks>
        ///     Note that DoCheck could have return false because of
        ///     a checker further down in the list.  So if we haven't
        ///     set the hr and we aren't the last checker, we pass
        ///     the call down the list.
        ///
        ///     Subclasses can set the error message for themselves
        ///     using the protected setter.
        ///
        ///     NOTE: Unlike ErrorMessage, subclasses are not required to set this field 
        ///     on failure. If they don't set this, but have set ErrorMessage, we will 
        ///     generate one for them.
        /// </remarks>
        ///
        /// <returns>A short error string giving a hint to ops and dev as to what 
        /// failed.</returns>
        ///
        public string LogError
        {
            get
            {
                if (String.IsNullOrEmpty(_logError))
                {
                    // If they haven't set the log error, but have set the error, then we 
                    // should use a default. Also, if this is the end of the chain, we 
                    // need a default.
                    if (!String.IsNullOrEmpty(_error) || _next == null)
                    {
                        return this.GetType().Name;
                    }
                    else
                    {
                        return _next.LogError;
                    }
                }
                else
                {
                    return _logError;
                }
            }
            protected set
            {
                if (value.Length > LOG_ERROR_MAX_LEN)
                {
                    throw new ArgumentException(String.Format("Validator.LogError set to {0}, which has length of {1}, which is greater than {2}.",
                                                              value, value.Length, LOG_ERROR_MAX_LEN));
                }
                else
                {
                    _logError = value;
                }
            }
        }


        ///
        /// <summary>
        ///     If DoCheck return false, this will contain an error code.
        /// </summary>
        ///
        /// <remarks>
        ///     Note that DoCheck could have return false because of
        ///     a checker further down in the list.  So if we haven't
        ///     set the hr and we aren't the last checker, we pass
        ///     the call down the list.
        ///
        ///     Subclasses can set the error message for themselves
        ///     using the protected setter.
        /// </remarks>
        ///
        /// <returns>An error code representing why the validation didn't pass.</returns>
        ///
        public HResult Hr
        {
            get
            {
                if (_hrSet)
                {
                    return _hr;
                }
                else if (_next != null)
                {
                    return _next.Hr;
                }
                else
                {
                    return DEFAULT_HRESULT;
                }
            }

            protected set
            {
                _hr = value;
                _hrSet = true;
            }
        }


        ///
        /// <summary>
        ///     Derived classes must implement this function.  The meanings of the
        ///     return values are detailed below.  Take a look at DoCheck to see
        ///     how these are used.
        /// </summary>
        ///
        /// <returns>The result of the validation.</returns>
        public enum DoCheckResults
        {
            AbsoluteYes = 1,    // Absolutely return true from DoCheck.  Stop checking.
            NoOpinion   = 2,    // Don't really care.  Continue checking.
            AbsoluteNo  = 3,    // Absolutely return false from Docheck.  Stop checking.
        }
        protected abstract DoCheckResults DoCheckImpl();


        private string _error = String.Empty;
        private string _logError = String.Empty;
        private Validator _next = null;
        private HResult _hr = 0;
        private bool _hrSet = false;

        // I'd rather not introduce any new dependencies.
        private const uint DEFAULT_HRESULT = HResult.E_ACCESSDENIED;
        private const uint LOG_ERROR_MAX_LEN = 20;
    }


    //
    // From here on down we have Validators that might be of general use.
    //

    //
    // Ensures that the request comes in from a supported client.
    //
    public sealed class PlatformValidator : Validator
    {
        public PlatformValidator(byte[] platforms)
        {
            _platforms = platforms;
        }

        public PlatformValidator(byte allowedPlatform, byte[] platforms)
            : this(platforms)
        {
            _allowedPlatform = allowedPlatform;
        }

        public static PlatformValidator MakeXbox360PlatformValidator()
        {
            return new PlatformValidator(new byte[] {XOn.XPLT_XBOX360} );
        }

        override protected DoCheckResults DoCheckImpl()
        {
            byte platformDetected = GetPlatform();
            if (!Array.Exists(_platforms, delegate(byte platform) { return platform == platformDetected; } ))
            {
                this.ErrorMessage = String.Format(
                    "Request came from an unexpected platform type {0}. The allowed platform types are {1}.",
                    platformDetected,
                    EnumerableFormatter.FormatEnumerable(_platforms));
                return DoCheckResults.AbsoluteNo;
            }

            return DoCheckResults.NoOpinion;
        }

        private byte GetPlatform()
        {
            if (_allowedPlatform.HasValue)
            {
                return _allowedPlatform.Value;
            }
            else
            {
                if (SGInfo.IsActiveAuth())
                {
                    return XOn.XPLT_WEB;
                }
                else
                {
                    return SGInfo.Current.GetPlatformType();
                }
            }
        }

        private readonly byte[] _platforms;
        private readonly byte? _allowedPlatform;
    }


    //
    // A trivial checker that just returns yes or no. This can be used for the end of the chain.
    //
    sealed class EndOfChainValidator : Validator
    {
        public EndOfChainValidator(bool finalResult)
        {
            _finalAnswer = finalResult ? DoCheckResults.AbsoluteYes : DoCheckResults.AbsoluteNo;
        }

        override protected DoCheckResults DoCheckImpl()
        {
            return _finalAnswer;
        }

        private readonly DoCheckResults _finalAnswer;
    }
}
