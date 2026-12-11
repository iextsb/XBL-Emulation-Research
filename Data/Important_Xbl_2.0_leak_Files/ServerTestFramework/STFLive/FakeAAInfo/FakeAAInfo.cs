using System;
using System.Collections.Generic;
using System.Text;
using System.Net;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.LiveService.FakeAAInfoNameSpace
{
    public class FakeAAInfo : xonline.common.service.AAInfo
    {
        // Expose the constructor
        public FakeAAInfo() : this(0, "") { }

        public FakeAAInfo(ulong passportPuid)
            : this(passportPuid, Dns.GetHostEntry(Dns.GetHostName()).AddressList[0].ToString()) { }

        public FakeAAInfo(ulong passportPuid, string ipAddressInternet) : base(passportPuid, ipAddressInternet) 
        {
            _certDeviceId = "";
            _samlToken = "";
        }

        // These properties are serialized to the AuthZ header
        public new ulong PassportPuid { set { _passportPuid = value; } }
        public new string IpAddressInternet { set { _ipAddressInternet = value; } }
        public new ulong? LiveXuid { set { _liveXuid = value; } }
        public new ulong PassportCId { set { _passportCId = value; } }
        public new DateTime NotAfter { set { _notAfterDateTime = value; } }
        public new DateTime IssueInstant { set { _issueInstantDateTime = value; } }
        public new string CertDeviceId { get { return _certDeviceId; } set { _certDeviceId = value; } }
        public string SamlToken { set { _samlToken = value; } }

        // These properties are not serialized
        public xonline.common.service.XblSamlToken SamlSecurityToken { set { _xblSamlToken = value; } }
        public new System.Net.IPAddress OriginatingIP { set { _originatingIP = value; } }
        public new byte? CountryId { set { _countryId = value; } }
        public new System.Collections.BitArray UserPrivileges { set { _userPrivileges = value; } }

        #region AAInfo Abstract Members

        // No need to implement these.

        protected override void PopulateLiveXuid ()
        {
            throw new NotImplementedException();
        }

        protected override void PopulateUserInfo ()
        {
            throw new NotImplementedException();
        }

        protected override void PopulateUserPrivileges ()
        {
            throw new NotImplementedException();
        }

        #endregion

        public new string ConvertToHttpHeaderValue()
        {
            return base.ConvertToHttpHeaderValue();
        }
    }
}
