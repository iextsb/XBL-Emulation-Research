using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary> These fields are used when SetRequest is called, to populate the relevent portions of the KerberosRequest.  This is a subset of everything in the request, but should contain all the most common stuff we want to trivially play with. </summary>
    public abstract class XkdcGenericRequestInput: RequestInputCommon
    {
        //See platform-specific file for details.        Used by:
        public Kerberos.Ticket Ticket;                // All
        public string          ConsoleId;             // All
        public byte          []Key;                   // All
        public string          Realm;                 // All
        public string        []ServerNames;           // All
        public System.DateTime RequestTime;           // All
        public uint            NOnce;                 // All

        public ushort          ClientMajorVersion;    // All
        public ushort          ClientMinorVersion;    // All
        public ushort          ClientBuildVersion;    // All
        public ushort          ClientQFEVersion;      // All
        public uint            FlashVersion;          // Xbox360, PC
        public uint            TitleID;               // All
        public uint            TitleVersion;          // All
        public uint            TitleRegion;           // All
        public uint            ConsoleRegion;         // Xbox360, PC
        public uint            MediaID;               // Xbox360, PC
        public ushort          LanguageID;            // Xbox360, PC
        public ushort          AutoDiscoverServices;  // Xbox360, PC
        public ulong         []UserIDs;               // All
        public uint          []Services;              // All
        public uint          []UserPINs;              // Xbox360, PC
        public ulong           FlowToken;             // Xbox360, PC
        public uint?           XenonPreauthVersion;   // Xbox360, PC
        public ushort?         ServiceRequestVersion; // Xbox360, PC

        /// <summary> Sets Services and updates ServerNames accordingly.  If serviceList is null, it will be an autodiscover request. </summary>
        public virtual void SetServices(uint []serviceList)
        {
            Services=serviceList;
            ServerNames=new string[2]{"sg","S0"};
            if (Services==null)
            {
                Services=new uint[0];
                AutoDiscoverServices=1;
            }
            else if (Services.Length>0)
            {
                AutoDiscoverServices=0;
                ServerNames=new string[2]{"sg","S"+Services[0]};
            }
        }

        /// <summary> Sets defaults for a new xkdc request. </summary>
        public abstract void SetDefaults(AskdcGenericReplyOutput askdcOutput);

        //set stuff common to the different types of xkdc requests
        protected void SetDefaultBasics()
        {
            Realm="XBOX.COM";
            RequestTime=System.DateTime.UtcNow;
            SetRandomNOnce();
        }

        /// <summary> Sets the request time. </summary>
        public override void SetRequestTime(System.DateTime newTime)
        {
            RequestTime=newTime;
        }

        /// <summary> Gets the current requset time. </summary>
        public override System.DateTime GetRequestTime()
        {
            return RequestTime;
        }

        /// <summary> Sets a new random nonce. </summary>
        public override void SetRandomNOnce()
        {
            NOnce=unchecked((uint)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong());
        }

        /// <summary> Gets the current nonce. </summary>
        public override uint GetNOnce()
        {
            return NOnce;
        }

        /// <summary>
        /// Copy all of the properties from this input object onto another.
        /// </summary>
        /// <param name="input">The input object to copy </param>
        public void CopyTo(XkdcGenericRequestInput input)
        {
            input.Ticket = Ticket;
            input.ConsoleId = ConsoleId;
            input.Key = Key;
            input.Realm = Realm;
            input.ServerNames = ServerNames;
            input.RequestTime = RequestTime;
            input.NOnce = NOnce;

            input.ClientMajorVersion = ClientMajorVersion;
            input.ClientMinorVersion = ClientMinorVersion;
            input.ClientBuildVersion = ClientBuildVersion;
            input.ClientQFEVersion = ClientQFEVersion;
            input.FlashVersion = FlashVersion;
            input.TitleID = TitleID;
            input.TitleVersion = TitleVersion;
            input.TitleRegion = TitleRegion;
            input.ConsoleRegion = ConsoleRegion;
            input.MediaID = MediaID;
            input.LanguageID = LanguageID;
            input.AutoDiscoverServices = AutoDiscoverServices;
            input.UserIDs = UserIDs;
            input.Services = Services;
            input.UserPINs = UserPINs;
            input.FlowToken = FlowToken;
            input.XenonPreauthVersion = XenonPreauthVersion;
        }

        /// <summary> Gets the service request version that will be used based on the current state. </summary>
        public abstract ushort GetServiceRequestVersion();
    }

    public abstract class XkdcGenericRequest : KerberosRequestWithInput
    {
        /// <summary>
        /// Data used to populate the base KerberosRequest.
        /// </summary>
        public new XkdcGenericRequestInput Input
        {
            get { return (XkdcGenericRequestInput)base.Input; }
            set { base.Input = value; }
        }

        /// <summary> Creates an xmacs request object for a specific platform. </summary>
        public static XkdcGenericRequest CreateForClientType(AuthContext.ClientTypes clientType)
        {
            if (clientType==AuthContext.ClientTypes.Xenon) //xbox360
            {
                return new XkdcXbox360Request();
            }
            else if (clientType==AuthContext.ClientTypes.Panorama) //PC
            {
                return new XkdcPCRequest();
            }
            else if (clientType==AuthContext.ClientTypes.Xbox || clientType==AuthContext.ClientTypes.XenonBackCompat) //xbox1
            {
                return new XkdcXbox1Request();
            }
            else
            {
                throw new System.Exception("Unknown client type: "+clientType);
            }
        }
    }

    /// <summary> Summarized and reformatted subset of the output from xkdc.  This contains everything needed to sign into the sg. </summary>
    public class XkdcGenericReplyOutput
    {
        public Kerberos.Ticket Ticket;               //Ticket that can be presented to the SG
        public byte          []SessionKey;           //Session key to talk to the SG
        public uint            Hr=0xffffffff;        //overall hresult for the request - initialize to an invalid value to prevent misinterpretation if it never gets set
        public uint          []HrUser;               //array of 4 hresults, one for each user
        public uint          []UserFlags;            //array of 4 dword flags, one for each user
        public string        []ServiceName;          //name of the service.  this is normally similar to "sg" and "site1"
        public string          SiteIP;               //IP address of the site
        public uint          []UserPrivileges;       //4 (1 for each user) blobs of 96 bits, of privileges (stored as 3 dwords each)
        public uint            MachinePrivileges;    //privileges for the machine
        public ServiceResult []ServiceResults;       //list of services returned and their status
        public ulong           FlowToken;            //Identifies a session for 1 or more users
        public ulong           ConsoleBanExpireTime; //windows filetime that a console ban expires
        public ulong         []UserBanExpireTime;    //array of 4 windows filetimes that a user ban expires

        public XboxAuthDataBase XboxAuthData;        //only available if we were able to decrypt the portion of the ticket encrypted with the secret service key

        //generic service result capable of storing all types of services
        public struct ServiceResult
        {
            public uint   Service;
            public uint   Hr;
            public ushort Port;

            public ServiceResult(uint service, uint hr, ushort port)
            {
                Service=service;
                Hr=hr;
                Port=port;
            }
        }

        //convenient way to get a specific privilege bit for a user from the dword arrays
        public bool GetUserPrivilegeBit(int user, int bit)
        {
            if (bit<160)
            {
                throw new System.Exception("User priveleges do not exist below 160.");
            }

            int dword=(bit/32)-5;
            int subbit=bit%32;
            return (UserPrivileges[user*3+dword]&(1<<subbit))!=0;
        }

        //convenient way to get a specific machine privilege
        public bool GetMachinePrivilegeBit(int bit)
        {
            if (bit<128 || bit>=160)
            {
                throw new System.Exception("Machine priveleges only exist in the range 128-160.");
            }

            int subbit=bit%32;
            return (MachinePrivileges&(1<<subbit))!=0;
        }

        //convenient way to get the ban expiration dates as a .net datetime
        public System.DateTime GetConvertedConsoleBanExpireTime()
        {
            return System.DateTime.FromFileTimeUtc(unchecked((long)ConsoleBanExpireTime));
        }

        public System.DateTime GetConvertedUserBanExpireTime(int userIndex)
        {
            return System.DateTime.FromFileTimeUtc(unchecked((long)UserBanExpireTime[userIndex]));
        }
    }

    public class XkdcGenericReply: KerberosReply
    {
        //common output from xkdc
        public XkdcGenericReplyOutput Output;
        public bool ReplyWasServiceAddressFailure=false;

        /// <summary> Decrypts the body, tickets, and preauths.  If a key is not supplied, that step is skipped.  This also populates some of the generic Output member.  Returns true only if everything possible was fully decrypted. </summary>
        public virtual bool Decrypt(byte []sessionKey, byte []ticketKey, uint nonce)
        {
            bool failures=false;

            if (sessionKey!=null)
            {
                try
                {
                    DecryptBody(sessionKey);
                }
                catch (System.Exception e)
                {
                    Global.RO.Warn("Failed to decrypt body of a "+GetType().ToString()+" with session key: "+e.Message);
                    failures=true;
                }

                if (Body!=null)
                {
                    //we only have output if we successfully decrypted the response
                    Output=new XkdcGenericReplyOutput();
                    Output.Ticket=Ticket;
                    Output.SessionKey=Body.Key.Key.Bytes;
                    Output.ServiceName=new string[Body.ServerName.Names.Length];
                    for (int i=0; i<Body.ServerName.Names.Length; ++i)
                    {
                        Output.ServiceName[i]=Body.ServerName.Names[i].Value.ToString();
                    }
                }
            }

            if (Ticket!=null && ticketKey!=null)
            {
                bool decryptedTicket=false;
                try
                {
                    Ticket.EncryptedBody.EncryptionKey=ticketKey;
                    Ticket.EncryptedBody.Decrypt(); //The XKDC will encrypt the ticket with a random key if the request failed according to the preauth in the response
                    decryptedTicket=true;
                }
                catch (System.Exception e)
                {
                    Global.RO.Warn("Failed to decrypt ticket of a "+GetType().ToString()+" with ticket key: "+e.Message);
                    failures=true;
                }

                if (decryptedTicket && Ticket.EncryptedBody.AuthorizationData!=null)
                {
                    for (int i=0; i<Ticket.EncryptedBody.AuthorizationData.List.Values.Length; ++i)
                    {
                        //translate into typed authdata if we can
                        Kerberos.CommonTypeDataSequence authData=AuthDataBuilder.CreateFrom((Kerberos.CommonTypeDataSequence)Ticket.EncryptedBody.AuthorizationData.List.Values[i]);
                        Ticket.EncryptedBody.AuthorizationData.List.Values[i]=authData;

                        //store xbox authdata is a convenient location
                        if (Output!=null && authData is XboxAuthDataBase)
                        {
                            Output.XboxAuthData=(XboxAuthDataBase)authData;
                        }
                    }
                }
            }

            return !failures;
        }

        /// <summary> Verifies that various basic fields common to all xkdc replies are correct. </summary>
        public virtual void VerifyBasics()
        {
            ServerTestFramework.Utilities.ValueCheck.Test("XkdcReply Version", 5, Version.Int64);
            ServerTestFramework.Utilities.ValueCheck.Test("XkdcReply MessageType", 13, MessageType.Int64);
            ServerTestFramework.Utilities.ValueCheck.Test("XkdcReply ClientRealm", "PASSPORT.NET", ClientRealm.String);

            if (Body!=null)
            {
                ServerTestFramework.Utilities.ValueCheck.Test("XkdcReply EncryptedBody ServerRealm", "XBOX.COM", Body.ServerRealm.String);
                ServerTestFramework.Utilities.ValueCheck.Test("XkdcReply EncryptedBody ServerName Count", 2, Body.ServerName.Names.Length);
                ServerTestFramework.Utilities.ValueCheck.Test("XkdcReply EncryptedBody ServerName[0]", "sg", Body.ServerName.Names[0].Value.String);
            }
        }

        /// <summary> Calls the base CreateFromAsn for a specific platform.
        public static XkdcGenericReply CreateFromAsnForClientType(AsnValueBase asn, AuthContext.ClientTypes clientType)
        {
            if (clientType==AuthContext.ClientTypes.Xenon) //xbox360
            {
                return XkdcXbox360Reply.CreateFromAsn<XkdcXbox360Reply>(asn);
            }
            else if (clientType==AuthContext.ClientTypes.Panorama) //PC
            {
                return XkdcPCReply.CreateFromAsn<XkdcPCReply>(asn);
            }
            else if (clientType==AuthContext.ClientTypes.Xbox || clientType==AuthContext.ClientTypes.XenonBackCompat) //xbox1
            {
                return XkdcXbox1Reply.CreateFromAsn<XkdcXbox1Reply>(asn);
            }
            else
            {
                throw new System.Exception("Unknown client type: "+clientType);
            }
        }
    }
}
