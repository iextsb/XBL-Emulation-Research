using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary> These fields are used when SetRequest is called, to populate the relevent portions of the base KerberosRequest.  This contains fields for all platforms, though not all platforms use all fields. </summary>
    public abstract class XmacsGenericRequestInput: RequestInputCommon
    {
        //See platform-specific file for details.        Used by:
        public string                ConsoleId;           // All
        public byte                []Key;                 // All
        public string                Realm;               // All
        public string              []ServerNames;         // All
        public System.DateTime       RequestTime;         // All
        public uint                  NOnce;               // All
        public uint                  ConsoleType;         // Xbox360
        public System.Nullable<bool> UseTestKey;          // Xbox360, PC
        public ulong                 PCNOnce;             // PC
        public ulong                 PcId;                // PC
        public string                SponsorToken;        // PC
        public PassportTicket        PlainPassport;       // PC
        public PassportTicket        EncryptedPassport;   // PC
        public ConsoleCertificate    ConsoleCert;         // Xbox360
        public string                ConsoleSerialNumber; // Xbox360

        /// <summary> Sets values for a random new machine.  </summary>
        public virtual void SetDefaults()
        {
            //set realm and service
            Realm="MACS.XBOX.COM";
            ServerNames=new string[2]{"krbtgt","XBOX.COM"};

            //use current time
            RequestTime=System.DateTime.UtcNow;

            //random nonce
            SetRandomNOnce();
        }

        /// <summary> Sets defaults to reset an already-created machine. </summary>
        public abstract void SetResetDefaults(XmacsGenericRequestInput prevMachineInput);

        /// <summary> Gets the current requset time. </summary>
        public override System.DateTime GetRequestTime()
        {
            return RequestTime;
        }

        /// <summary> Sets the request time. </summary>
        public override void SetRequestTime(System.DateTime newTime)
        {
            RequestTime=newTime;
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
    };

    /// <summary> Used to build an Generic Xmacs Request. </summary>
    public abstract class XmacsGenericRequest: KerberosRequestWithInput
    {
        /// <summary> Data used to populate the base KerberosRequest. </summary>
        public new XmacsGenericRequestInput Input { get { return (XmacsGenericRequestInput)base.Input; } }

        /// <summary> Creates an xmacs request object for a specific platform. </summary>
        public static XmacsGenericRequest CreateForClientType(AuthContext.ClientTypes clientType)
        {
            if (clientType==AuthContext.ClientTypes.Xenon || clientType==AuthContext.ClientTypes.XenonBackCompat) //xbox360
            {
                return new XmacsXbox360Request();
            }
            else if (clientType==AuthContext.ClientTypes.Panorama) //PC
            {
                return new XmacsPCRequest();
            }
            else if (clientType==AuthContext.ClientTypes.Xbox) //xbox1
            {
                return new XmacsXbox1Request();
            }
            else
            {
                throw new System.Exception("Unknown client type: "+clientType);
            }
        }
    };

    /// <summary> Output from xmacs needed for use by askdc. </summary>
    public class XmacsGenericReplyOutput
    {
        public ulong  MachineId;
        public string ConsoleId;
        public byte []MachineKey;

        public void PopulateFromDatabase(ServerTestFramework.Database.MachineEditor dbMachine)
        {
            MachineId=dbMachine.Id;
            ConsoleId=dbMachine.GetDecoratedConsoleId();
            MachineKey=dbMachine.CalculateKey();
        }
    };

    /// <summary> Used to parse an Generic Xmacs Reply. </summary>
    public class XmacsGenericReply: KerberosReply
    {
        //common output from xmacs
        public XmacsGenericReplyOutput Output;

        /// <summary> Decrypts the body, tickets, and preauths.  If a key is not supplied, that step is skipped.  This also populates the generic Output member.  Returns true only if everything possible was fully decrypted. </summary>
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
            }

            if (Ticket!=null && ticketKey!=null)
            {
                bool decryptedTicket=false;
                try
                {
                    Ticket.EncryptedBody.EncryptionKey=ticketKey;
                    Ticket.EncryptedBody.Decrypt();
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
                        Kerberos.CommonTypeDataSequence ctds=(Kerberos.CommonTypeDataSequence)Ticket.EncryptedBody.AuthorizationData.List.Values[i];
                        if (ctds.Type.Int64==1) //this is windows server pac auth data
                        {
                            Ticket.EncryptedBody.AuthorizationData.List.Values[i]=WindowsPacAuthData.Create(ctds);
                        }
                    }
                }
            }

            return !failures;
        }

        /// <summary> Verifies that various basic fields common to all xmacs replies are correct. </summary>
        public void VerifyBasics()
        {
            ServerTestFramework.Utilities.ValueCheck.Test("XmacsReply Version", 5, Version.Int64);
            ServerTestFramework.Utilities.ValueCheck.Test("XmacsReply MessageType", 11, MessageType.Int64);
            ServerTestFramework.Utilities.ValueCheck.Test("XmacsReply ClientRealm", "MACS.XBOX.COM", ClientRealm.String);

            if (Body!=null)
            {
                ServerTestFramework.Utilities.ValueCheck.Test("XmacsReply EncryptedBody ServerRealm", "MACS.XBOX.COM", Body.ServerRealm.String);
                ServerTestFramework.Utilities.ValueCheck.Test("XmacsReply EncryptedBody ServerName Count", 2, Body.ServerName.Names.Length);
                ServerTestFramework.Utilities.ValueCheck.Test("XmacsReply EncryptedBody ServerName[0]", "krbtgt", Body.ServerName.Names[0].Value.String);
                ServerTestFramework.Utilities.ValueCheck.Test("XmacsReply EncryptedBody ServerName[1]", "XBOX.COM", Body.ServerName.Names[1].Value.String);
            }
        }

        /// <summary> Calls the base CreateFromAsn for a specific platform.
        public static XmacsGenericReply CreateFromAsnForClientType(AsnValueBase asn, AuthContext.ClientTypes clientType)
        {
            if (clientType==AuthContext.ClientTypes.Xenon || clientType==AuthContext.ClientTypes.XenonBackCompat) //xbox360
            {
                return XmacsXbox360Reply.CreateFromAsn<XmacsXbox360Reply>(asn);
            }
            else if (clientType==AuthContext.ClientTypes.Panorama) //PC
            {
                return XmacsPCReply.CreateFromAsn<XmacsPCReply>(asn);
            }
            else if (clientType==AuthContext.ClientTypes.Xbox) //xbox1
            {
                return XmacsXbox1Reply.CreateFromAsn<XmacsXbox1Reply>(asn);
            }
            else
            {
                throw new System.Exception("Unknown client type: "+clientType);
            }
        }
    };
}
