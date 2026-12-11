using System;
using System.Collections.Generic;
using System.Text;

using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;

using xonline.common.service;
using xonline.common.config;
using xonline.common.protocol;
using xonline.core.wiredata;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLPassportCreateGenerated : XRLPayload<PassportCreateGeneratedRequest, PassportCreateGeneratedResponse>
    {
        //virtual interface to use
        public string ServerInterface=Interface.xuacs;

        //automatically set sginfo to match the request for these items
        public bool AutoSGInfoMachinePuid=true;
        public bool AutoSGInfoServices=true;

        //automatically create and cache these items
        public bool AutoCreateMachine=true;

        //
        private Dictionary<string, ulong> cachedMachine=new Dictionary<string, ulong>();

        private SymmetricKey symmetricKey = new SymmetricKey();
        private string password;
        
        public XRLPassportCreateGenerated()
        {
            ManualPopulateSlot();

            Slot.machinePuid=0;
            Slot.ClearServices();
        
            Request.sessionKey  = symmetricKey.Key;
            Request.sessionIV   = symmetricKey.IV;
        }

        public string Password
        {   
            get{ return password; }
        }
        
        /// <summary> Perform the create request, creating a machine if required </summary>
        /// <returns>True if the request is successful, False otherwise.</returns>
        public override bool Execute()
        {
            //create user/machine if needed
            if (AutoCreateMachine)
            {
                if (!cachedMachine.ContainsKey(Global.XEnv.GetEnv()))
                {
                    cachedMachine[Global.XEnv.GetEnv()]=MachineEditor.CreateNew().Id;
                }

                Request.machinePuid=cachedMachine[Global.XEnv.GetEnv()];
            }

            //set auto sg info
            if (AutoSGInfoMachinePuid)
            {
                Slot.machinePuid=Request.machinePuid;
                Slot.SetClientType(CSGInfo.ClientInfo.ToClientType(Slot.machinePuid));
            }

            if (AutoSGInfoServices)
            {
                Slot.ClearServices();
                Slot.AddService(XOService.User_Account);
            }

            // to support schema version
            if (!CustomHeader.Contains("X-Schema-Ver:"))
                CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(Request.SchemaVersion) + "\r\n";
            
            //execute
            bool bRC = Execute(Global.XEnv.GetVirtualInterface(ServerInterface));

            if ( bRC && null != Response )
            {
                byte[] bytePassword;
                ASCIIEncoding ascii = new ASCIIEncoding();
                
                bytePassword = symmetricKey.Decrypt( Response.encryptedPassword );
                password = ascii.GetString( bytePassword );
            }

            return bRC;            
        }
    }
}

