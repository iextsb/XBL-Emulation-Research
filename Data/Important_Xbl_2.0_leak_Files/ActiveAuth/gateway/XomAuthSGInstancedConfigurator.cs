/*

AuthSGInstancedConfigurator class

This class overrides the behavior of the XomAuthSGConfigurator class to pick
instance specific cert identifiers from site.xml. It basically changes the
SSL identifier used to access site.xml to the Info1 value in npdb + ".<instanceName>" 
*/

using System;
using xonline.common.installer;
using xonline.server.activeauth.common;

namespace xonline.server.activeauth.gateway
{
    public class XomAuthSGInstancedConfigurator : XomAuthSGConfigurator
    {
        public override string SSLInfoIdentifier
        {
            get
            {
                string sslInfoIdentifier = base.SSLInfoIdentifier;
                return string.Format("{0}.{1}", sslInfoIdentifier, AuthConfig.InstanceNameInInstallerContext);
            }
        }
    }
}


