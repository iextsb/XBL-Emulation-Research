using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;

using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.ServiceModel.Security;
using Microsoft.IdentityModel.Tokens.Saml2;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.WSFederation;
using Microsoft.IdentityModel.Protocols.WSTrust;
using Microsoft.IdentityModel.Claims;
using Microsoft.IdentityModel.SecurityTokenService;

namespace ServerTestFramework.LiveService.XSTS
{
    public class RSTGenerator : RequestSecurityToken
    {
        public string XuidOverride
        {
            get;
            set;
        }

        public bool UseDelegationToken
        {
            get;
            set;
        }

        public string BodyOverride
        {
            get;
            set;
        }

        public RSTGenerator()
        {            
        }        

        public string BuildRST()
        {
            if (BodyOverride == null)
            {
                WSTrust13RequestSerializer serializer = new WSTrust13RequestSerializer();

                var rstString = new StringBuilder();
                using (XmlWriter writer = new XmlTextWriter(new StringWriter(rstString)))
                {
                    serializer.WriteXml(this, writer, new WSTrustSerializationContext());
                }

                return rstString.ToString();
            }
            else
                return BodyOverride;
        }

        public string BuildFormattedRST()
        {
            string rawRST = BuildRST();
            if (!String.IsNullOrEmpty(rawRST))            
                return XElement.Parse(rawRST.ToString()).ToString();
            else           
                return null;
        }
    }
}
