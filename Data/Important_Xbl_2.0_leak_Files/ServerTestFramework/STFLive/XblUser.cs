using System;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.LiveService
{
    using ServerTestFramework.LiveService.UserAccount;
    /// <summary>
    /// XblUserBase is intended to be used for stress purpose only.  Do not create XblUserBase object in your tools.
    /// </summary>
    public class XblUserBase
    {
        internal ulong _puid;
        public ulong Puid
        {
            get
            {
                return _puid;
            }
            set
            {
                this._puid = value;
            }
        }

        public XblUserBase(ulong puid)
        {
            this._puid = puid;
        }

        public XblUserBase()
        {
            this._puid = 0L;
        }

        /// <remarks>
        /// Other type castors should be handled by functional library.  For example, explicit cast to BillingInfo should be handled by UACSCommon.
        /// </remarks>
        public static implicit operator ulong(XblUserBase user)
        {
            return user._puid;
        }
    }

    /// <summary>
    /// XblUser represents user information for server test framework.
    /// Coders should make sure that following guideline is observed:
    /// 1. for libary code that intended to use by other components and thus require absolute performance, you can use _variable to access different fields directly
    /// 2. for utility code, please use provided accessor
    /// 3. utility coder should assume that each field can contain erronous data, including null.  This is to provide test cases writers to test negative (error condition).
    /// please refer to wiki page for more information.
    /// </summary>
    public sealed class XblUser : XblUserBase
    {
        /// <remarks>
        /// _gamertag, _billingInfo and _passportInfo are listed as internal to allow direct access for libraby code that requires absolute performance
        /// please remember that direct access of those members requires more responsibility in the area of house keeping.
        /// we do not add "protected" level of access to those members since XblUser is sealed.  If you make XblUser inheritable, you should consider to make those members
        /// protected internal.
        /// </remarks>
        internal string _gamertag = null;

        internal BillingInfo _billingInfo = null;
        internal PassportInfo _parentPassportInfo = null;
        internal PassportInfo _userPassportInfo = null;
        internal XblUserSettings _userSetting = null;

        /// <remarks>
        /// The following constructor are internal only.  They are intended for library code who need direct access to member variables.  Remember that using these
        /// two constructor may break utility code assumption that puid and gamertag is always there.
        /// </remarks>
        internal XblUser()
        {
        }
/*
        internal XblUser(ulong puid) : base (puid)
        {			
        }
*/
        /// <remarks>
        /// The following constructors are for public consumption.  If you add a new data member for this class, please don't forget to update the constructors.
        /// </remarks>
        internal XblUser(ulong puid, string gamertag) : base (puid)
        {
            this._gamertag = gamertag;
        }

        internal XblUser(ulong puid, string gamertag, BillingInfo billingInfo, PassportInfo userPassportInfo) : base (puid)
        {
            this._gamertag = gamertag;
            this._billingInfo = billingInfo;
            this._userPassportInfo = userPassportInfo;
        }

        internal XblUser(ulong puid, string gamertag, BillingInfo billingInfo, PassportInfo userPassportInfo, PassportInfo parentPassportInfo) : base (puid)
        {
            this._gamertag = gamertag;
            this._billingInfo = billingInfo;
            this._userPassportInfo = userPassportInfo;
            this._parentPassportInfo = parentPassportInfo;
        }

        public string Gamertag
        {
            get
            {
                return this._gamertag;
            }
            set
            {
                this._gamertag = value;
            }
        }

        public override string ToString()
        {
            string userInfoString = "<" + ((this._gamertag == null)? @"No gamertag" : this._gamertag) + ">(0x" + this._puid.ToString("X") + ")";
            return userInfoString;
        }

        public string ToString(bool fullInfo)
        {
            string userInfoString = this.ToString() + Environment.NewLine;
            if (fullInfo)
            {
                userInfoString += ((this._billingInfo != null) ? this._billingInfo.ToString() : "No billing info") + Environment.NewLine;
                userInfoString += ((this._userPassportInfo != null) ? this._userPassportInfo.ToString() : "No user passport info") + Environment.NewLine;
                userInfoString += ((this._parentPassportInfo != null) ? this._parentPassportInfo.ToString() : "No parent passport info") + Environment.NewLine;
            }
            return userInfoString;
        }
    }
}
