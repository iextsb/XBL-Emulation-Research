using System;

using Microsoft.Passport.Test.Ppcrl;
using xonline.common.config;
using xonline.common.diagnostics;


namespace ServerTestFramework.Utilities
{

    public class IDCRLUtilities
    {
        static IDCRLUtilities()
        {
            Guid appGuid = new Guid("28880461-ed9b-4911-b691-474503c690e7");
            const int PPCRL_VERSION = 1;

            ManagedIDCRL.Initialize_Options[] initOps = new ManagedIDCRL.Initialize_Options[1];
            initOps[0].optionType = ManagedIDCRL.IDCRL_OPTION_ID.IDCRL_OPTION_ENVIRONMENT;
            initOps[0].proxyUserInfo = "int";

            _msidcrl = new ManagedIDCRL();
            _msidcrl.InitializeEx(ref appGuid, PPCRL_VERSION, (uint)ManagedIDCRL.UpdateFlag.DEFAULT_UPDATE_POLICY, initOps);
        }

        public static string GetRpsTicketToken(string user, string password, string partner, string policy)
        {
            //ManagedIDCRL.LogonState logonState;
            ManagedIDCRL.AuthState authState;
            int identity;

            _msidcrl.CreateIdentityHandle(user, (uint)ManagedIDCRL.IdentityFlag.IDENTITY_SHARE_ALL, out identity);
            _msidcrl.SetCredential(identity, ManagedIDCRL.PPCRL_CREDTYPE_PASSWORD, password);
            _msidcrl.LogonIdentity(identity, null, (uint)ManagedIDCRL.LogonFlag.LOGONIDENTITY_DEFAULT);
            _msidcrl.AuthIdentityToService(identity, partner, policy, (uint)ManagedIDCRL.ServiceTokenFlags.SERVICE_TOKEN_REQUEST_TYPE_NONE, out authState);

            return authState.Token;
        }

        public static string GetArgoTicket(string user, string password) 
        {
            return GetRpsTicketToken(user, password, Config.GetSetting(Setting.crux_passportSiteAddress), "HBI");
        }
        

        private static ManagedIDCRL _msidcrl = null;
    }
}
