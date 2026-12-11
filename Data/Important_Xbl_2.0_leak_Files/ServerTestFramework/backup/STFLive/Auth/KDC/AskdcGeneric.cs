using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary> These fields are used when SetRequest is called, to populate the relevent portions of the base KerberosRequest.  This contains fields for all platforms, though not all platforms use all fields. </summary>
    public abstract class AskdcGenericRequestInput: RequestInputCommon
    {
        //See platform-specific file for details.      Used by:
        public string             ConsoleOrUserName; // All
        public byte             []IndividualKey;     // All
        public byte             []CompoundKey;       // All
        public string             Realm;             // All
        public string           []ServerNames;       // All
        public System.DateTime    RequestTime;       // All
        public uint               NOnce;             // All
        public Kerberos.Ticket    PreviousTicket;    // All
        public ulong              PCNOnce;           // PC
        public PassportTicket     PlainPassport;     // PC, Xbox360 (for testing only on Xbox360)
        public PassportTicket     EncryptedPassport; // PC, Xbox360
        public ConsoleCertificate ConsoleCert;       // Xbox360
        public byte               []EchoPreauthBytes;// All

        /// <summary> Sets defaults for a machine request.  If previousTickets is not null then previous authentication is carried over. </summary>
        public abstract void SetMachineDefaults(XmacsGenericReplyOutput xmacsOutput, byte []sessionKey, Kerberos.Ticket previousTicket);

        /// <summary> Sets defaults for a user request.  If previousTickets is not null then previous authentication is carried over. </summary>
        public abstract void SetUserDefaults(KdcUser user, byte []sessionKey, Kerberos.Ticket previousTicket);

        //set stuff common to the different types of askdc requests
        protected void SetDefaultBasics()
        {
            //realm and server names
            Realm="PASSPORT.NET";
            ServerNames=new string[2]{"krbtgt", "XBOX.COM"};

            //request was generated now
            RequestTime=System.DateTime.UtcNow;

            //generate a nonce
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

        /// <summary> Sets the echo preauth data from a kerberos preauth required error response.  Optionally attempts to decrypt it (failure is ignored). </summary>
        public void SetEchoPreauth(KerberosError kerbErr, bool decryptIfAble)
        {
            if (kerbErr.ErrorCode.Int64!=(long)KerbErrCode.KDC_ERR_PREAUTH_REQUIRED)
            {
                throw new KerberosAsnException("Cannot set echo data from kerberos error because it is not KDC_ERR_PREAUTH_REQUIRED.  Error:\n"+kerbErr);
            }

            SetEchoPreauth(kerbErr.ErrorData.Bytes, decryptIfAble);
        }

        /// <summary> Creates the echo preauth and sets the data it contains.  Optionally attempts to decrypt it (failure is ignored).</summary>
        public void SetEchoPreauth(byte []echoData, bool decryptIfAble)
        {
            EchoPreauthBytes=echoData;

            Kerberos.Preauth<Kerberos.PreauthXboxEcho> pa=new Kerberos.Preauth<Kerberos.PreauthXboxEcho>();
            pa.Data.Bytes=echoData;

            if (Preauths!=null)
            {
                Preauths[0]=pa; //slot 0 in the array is always reserved for automatically handling the echo in askdc
            }

            if (decryptIfAble)
            {
                try
                {
                    pa.Data.EncryptionKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_AskdcEcho);
                    pa.Data.Decrypt();
                }
                catch
                {
                    Global.RO.Warn("Failed to decrypt echo preauth data.");
                }
            }
        }
    };

    /// <summary> Used to build an Generic Askdc Request. </summary>
    public abstract class AskdcGenericRequest: KerberosRequestWithInput
    {
        /// <summary> Data used to populate the base KerberosRequest. </summary>
        public new AskdcGenericRequestInput Input { get { return (AskdcGenericRequestInput)base.Input; } }

        /// <summary> Creates an askdc request object for a specific platform. </summary>
        public static AskdcGenericRequest CreateForClientType(AuthContext.ClientTypes clientType)
        {
            if (clientType==AuthContext.ClientTypes.Xenon) //xbox360
            {
                return new AskdcXbox360Request();
            }
            else if (clientType==AuthContext.ClientTypes.Panorama) //PC
            {
                return new AskdcPCRequest();
            }
            else if (clientType==AuthContext.ClientTypes.Xbox || clientType==AuthContext.ClientTypes.XenonBackCompat) //xbox1
            {
                return new AskdcXbox1Request();
            }
            else
            {
                throw new System.Exception("Unknown client type: "+clientType);
            }
        }
    };

    /// <summary> Output from askdc needed for further use by askdc or for use by xkdc. </summary>
    public class AskdcGenericReplyOutput
    {
        public Kerberos.Ticket Ticket;            //ticket from the askdc, to be passed back to the askdc or to the xkdc
        public string          ConsoleOrUserName; //name of the user or machine just authenticated
        public byte          []SessionKey;        //key from the encrypted reply body

        public ulong         []UserIds;           //list of users from previous authentications (important: this is only populated automatically if the askdc ticket is decrypted, otherwise you must populate this yourself)
        public ulong           MachineId;         //machine from previous authentication (important: this is only populated automatically if the askdc ticket is decrypted)

        // -- Code to synthesize a the resulting output from askdc

        public enum AuthDataToSynthesize
        {
            CompoundIdentity,
            XboxIdentity
        };

        //synthesize valid output based on input (will use testnet ticket key)
        //todo: most of this really should be moved into helper functions of the appropriate classes, but we don't have time to "do the right thing" at the moment.
        public void PopulateFromInput(AskdcGenericRequestInput input, AuthDataToSynthesize adType)
        {
            if (input.PlainPassport!=null && input.ConsoleOrUserName=="PC.USER")
            {
                Global.RO.Warn("Plain Passport Auth not implemented for askdc ticket generation.");
            }

            //walk the previous tickets and look at the current request and set the user IDs appropriately
            WindowsPacAuthData prevAdPac=null;
            System.Collections.Generic.List<ulong> prevPuids=new System.Collections.Generic.List<ulong>();
            byte []prevUserAuthCredentials=new byte[4]{2, 2, 2, 2}; //default to random key, which is what everything previously was
            if (input.PreviousTicket!=null)
            {
                System.Collections.Generic.List<ulong> userPuids=new System.Collections.Generic.List<ulong>();

                //the only authdata should be pac
                prevAdPac=(WindowsPacAuthData)input.PreviousTicket.EncryptedBody.AuthorizationData.List.Values[0];

                if (prevAdPac.XboxIdentity!=null) //new KDCs should always have this
                {
                    MachineId=prevAdPac.XboxIdentity.MachineId;

                    for (int u=0; u<4; ++u)
                    {
                        if (prevAdPac.XboxIdentity.UserId[u]!=0)
                        {
                            userPuids.Add(prevAdPac.XboxIdentity.UserId[u]);
                            prevPuids.Add(prevAdPac.XboxIdentity.UserId[u]);
                            prevUserAuthCredentials[u]=prevAdPac.XboxIdentity.UserIdCredential[u];
                        }
                    }

                    prevPuids.Add(MachineId);
                }
                else //for backcompat with older KDCs, accept compound identity
                {
                    MachineId=prevAdPac.Identity.Puid;
                    prevPuids.Add(MachineId);

                    if (prevAdPac.CompoundIdentity!=null)
                    {
                        foreach (WindowsPacAuthData.IdentityStructure pacId in prevAdPac.CompoundIdentity.Identities)
                        {
                            userPuids.Add(pacId.Puid);
                            prevPuids.Add(pacId.Puid);
                        }
                    }
                }

                UserIds=userPuids.ToArray();
            }

            //get the puid for what we're about to pretent to authenticate
            ulong newAuthPuid;
            if (input.ConsoleOrUserName.ToLower().StartsWith("xe.")) //xbox360 machines are in a separate table
            {
                newAuthPuid=ServerTestFramework.Database.MachineEditor.FromName(input.ConsoleOrUserName).Id;
            }
            else //this works for machine and users since both are stored in t_user_names
            {
                newAuthPuid=ServerTestFramework.Database.UserEditor.FromGamerTag(input.ConsoleOrUserName).Puid;
            }

            //build the authdata
            WindowsPacAuthData adPac=new WindowsPacAuthData();
            adPac.Type.Int64=1;
            adPac.ADType=128;

            if (adType==AuthDataToSynthesize.CompoundIdentity)
            {
                adPac.Identity=new WindowsPacAuthData.IdentityStructure(newAuthPuid);

                if (prevPuids.Count>0)
                {
                    adPac.CompoundIdentity=new WindowsPacAuthData.CompoundIdentityStructure();
                    adPac.CompoundIdentity.NumberOfIdentities=(ushort)prevPuids.Count;
                    adPac.CompoundIdentity.Identities=new WindowsPacAuthData.IdentityStructure[prevPuids.Count];
                    for (int i=0; i<prevPuids.Count; ++i)
                    {
                        adPac.CompoundIdentity.Identities[i]=new WindowsPacAuthData.IdentityStructure(prevPuids[i]);
                    }
                }

                adPac.ServerSignature=new WindowsPacAuthData.PacSignatureStructure();
                adPac.ServerSignature.SignatureType=4294967158; //no idea what this means, was pulled out of a KDC in a debugger
                adPac.ServerSignature.Signature=new byte[16];
            }
            else if (adType==AuthDataToSynthesize.XboxIdentity) //use XboxIdentity
            {
                adPac.XboxIdentity=new WindowsPacAuthData.XboxIdentityStructure();

                //populate the new identity from the old data first
                if (prevAdPac!=null)
                {
                    adPac.XboxIdentity.MachineId=prevAdPac.XboxIdentity.MachineId;
                    adPac.XboxIdentity.MachineIdCredential=prevAdPac.XboxIdentity.MachineIdCredential;

                    for (int u=0; u<4; ++u)
                    {
                        adPac.XboxIdentity.UserId[u]=prevAdPac.XboxIdentity.UserId[u];
                        adPac.XboxIdentity.UserIdCredential[u]=prevAdPac.XboxIdentity.UserIdCredential[u];
                    }
                }

                //add in the new entry
                bool newEntryIsMachine=(input.ConsoleOrUserName.ToLower().StartsWith("xe.") || input.ConsoleOrUserName.ToLower().StartsWith("pc.") && input.ConsoleOrUserName!="PC.USER");
                byte newEntryCredType=(byte)WindowsPacAuthData.CT_RandomKey;

                if (newEntryIsMachine)
                {
                    adPac.XboxIdentity.MachineId=newAuthPuid;
                    adPac.XboxIdentity.MachineIdCredential=newEntryCredType;
                }
                else
                {
                    if (input.PlainPassport!=null)
                    {
                        newEntryCredType=(byte)WindowsPacAuthData.CT_RawPassport;
                    }
                    else if (input.EncryptedPassport!=null)
                    {
                        newEntryCredType=(byte)WindowsPacAuthData.CT_EncryptedPassport;
                    }

                    //find a slot to put it
                    int u=0;
                    for (; u<4; ++u)
                    {
                        if (adPac.XboxIdentity.UserId[u]==0)
                        {
                            break;
                        }
                    }

                    if (u==4)
                    {
                        throw new System.Exception("No room in authdata for additional identity.");
                    }

                    adPac.XboxIdentity.UserId[u]=newAuthPuid;
                    adPac.XboxIdentity.UserIdCredential[u]=newEntryCredType;
                }
            }

            adPac.PrivServerSignature=new WindowsPacAuthData.PacSignatureStructure();
            adPac.PrivServerSignature.SignatureType=4294967158; //no idea what this means, was pulled out of a KDC in a debugger
            adPac.PrivServerSignature.Signature=new byte[16];

            adPac.RebuildHeaders();
            adPac.SetupAndCopyToBase();
            adPac.RecalculateLengths(true);

            //build the encrypted ticket body
            Kerberos.EncryptedTicketBody ticketBody=new Kerberos.EncryptedTicketBody();
            ticketBody.EncryptionKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_KdcXboxCom);

            ticketBody.TicketFlags=new Kerberos.KerberosFlags();
            ticketBody.TicketFlags.Initial=true;
            ticketBody.TicketFlags.Preauthenticate=true;

            ticketBody.Key=new Kerberos.EncryptionKey();
            ticketBody.Key.Type.Int64=23;
            ticketBody.Key.Key=new Raw.OctetString();
            ticketBody.Key.Key.Bytes=input.IndividualKey; //todo: generate something random to use?

            ticketBody.ClientRealm=new Raw.GeneralString();
            ticketBody.ClientRealm.String=input.Realm;

            ticketBody.ClientName=new Kerberos.PrincipalName();
            ticketBody.ClientName.Type.Int64=2;
            ticketBody.ClientName.Names=new Compound.TagLengthValue<Raw.GeneralString>[2]{new Compound.TagLengthValue<Raw.GeneralString>(), new Compound.TagLengthValue<Raw.GeneralString>()};
            ticketBody.ClientName.Names[0].Value.String=input.ConsoleOrUserName;
            ticketBody.ClientName.Names[1].Value.String=input.Realm;

            ticketBody.Transite=new Kerberos.TransitedEncoding();
            ticketBody.Transite.Type.Int64=0;

            ticketBody.AuthTime=new Kerberos.Time();
            ticketBody.AuthTime.DateTime=input.RequestTime;

            ticketBody.StartTime=new Kerberos.Time();
            ticketBody.StartTime.DateTime=input.RequestTime;

            ticketBody.EndTime=new Kerberos.Time();
            ticketBody.EndTime.DateTime=input.RequestTime+new System.TimeSpan(365, 0, 0, 0); //year duration

            ticketBody.AuthorizationData=new Kerberos.AuthorizationData();
            ticketBody.AuthorizationData.List.Values=new AsnValueBase[1];
            ticketBody.AuthorizationData.List.Values[0]=adPac;

            ticketBody.OverallTag.RecalculateLengths(true);
            ticketBody.Encrypt();
            ticketBody.RecalculateLengths(true);

            //build the ticket
            Ticket=new Kerberos.Ticket();
            Ticket.Version.Int64=5;

            Ticket.Realm.String=input.Realm;

            Ticket.ServerName=new Kerberos.PrincipalName();
            Ticket.ServerName.Type.Int64=2;
            Ticket.ServerName.Names=new Compound.TagLengthValue<Raw.GeneralString>[2]{new Compound.TagLengthValue<Raw.GeneralString>(), new Compound.TagLengthValue<Raw.GeneralString>()};
            Ticket.ServerName.Names[0].Value.String=input.ServerNames[0];
            Ticket.ServerName.Names[1].Value.String=input.ServerNames[1];

            Ticket.EncryptedBody=ticketBody;

            Ticket.RecalculateLengths(true);

            //set other relevent fields
            ConsoleOrUserName=input.ConsoleOrUserName;
            SessionKey=input.IndividualKey; //todo: generate something random to use?
        }
    };

    /// <summary> Used to parse an Generic Askdc Reply. </summary>
    public class AskdcGenericReply: KerberosReply
    {
        //common output from askdc
        public AskdcGenericReplyOutput Output;

        //AuthData from the decrypted askdc ticket for easy reference
        public WindowsPacAuthData AuthData=null;

        /// <summary> Decrypts the body, tickets, and preauths.  If a key is not supplied, that step is skipped.  This also populates some of the generic Output member.  Returns true only if everything possible was fully decrypted. </summary>
        public virtual bool Decrypt(byte []sessionKey, byte []ticketKey)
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

                if (Body!=null && Body.Key!=null)
                {
                    //we only have output if we successfully decrypted the response
                    Output=new AskdcGenericReplyOutput();
                    Output.Ticket=Ticket;
                    Output.ConsoleOrUserName=ClientName.Names[0].Value.ToString();
                    Output.SessionKey=Body.Key.Key.Bytes;
                }
            }

            if (Ticket!=null && ticketKey!=null)
            {
                Ticket.EncryptedBody.EncryptionKey=ticketKey;
                bool decryptedTicket=false;
                try
                {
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
                            AuthData=WindowsPacAuthData.Create(ctds);
                            Ticket.EncryptedBody.AuthorizationData.List.Values[i]=AuthData;
                        }
                    }
                }
            }

            if (Output!=null && AuthData!=null) //populate output from authdata
            {
                if (AuthData.XboxIdentity!=null) //newer KDCs always use this
                {
                    Output.MachineId=AuthData.XboxIdentity.MachineId;

                    Output.UserIds=new ulong[4];
                    for (int u=0; u<4; ++u)
                    {
                        Output.UserIds[u]=AuthData.XboxIdentity.UserId[u];
                    }
                }
                else //fall back to older KDC behaviour
                {
                    if (AuthData.CompoundIdentity!=null)
                    {
                        Output.UserIds=new ulong[AuthData.CompoundIdentity.NumberOfIdentities];
                        for (int i=0; i<AuthData.CompoundIdentity.NumberOfIdentities; ++i)
                        {
                            Output.UserIds[i]=AuthData.CompoundIdentity.Identities[i].Puid;
                        }
                    }

                    if (AuthData.Identity!=null)
                    {
                        Output.MachineId=AuthData.Identity.Puid;
                    }
                }
            }

            return !failures;
        }

        /// <summary> Verifies that various basic fields common to all askdc replies are correct. </summary>
        public void VerifyBasics()
        {
            ServerTestFramework.Utilities.ValueCheck.Test("AskdcReply Version", 5, Version.Int64);
            ServerTestFramework.Utilities.ValueCheck.Test("AskdcReply MessageType", 11, MessageType.Int64);
            ServerTestFramework.Utilities.ValueCheck.Test("AskdcReply ClientRealm", "PASSPORT.NET", ClientRealm.String);

            if (Body!=null)
            {
                ServerTestFramework.Utilities.ValueCheck.Test("AskdcReply EncryptedBody ServerRealm", "PASSPORT.NET", Body.ServerRealm.String);
                ServerTestFramework.Utilities.ValueCheck.Test("AskdcReply EncryptedBody ServerName Count", 2, Body.ServerName.Names.Length);
                ServerTestFramework.Utilities.ValueCheck.Test("AskdcReply EncryptedBody ServerName[0]", "krbtgt", Body.ServerName.Names[0].Value.String);
                ServerTestFramework.Utilities.ValueCheck.Test("AskdcReply EncryptedBody ServerName[1]", "XBOX.COM", Body.ServerName.Names[1].Value.String);
            }
        }

        /// <summary> Calls the base CreateFromAsn for a specific platform.
        public static AskdcGenericReply CreateFromAsnForClientType(AsnValueBase asn, AuthContext.ClientTypes clientType)
        {
            if (clientType==AuthContext.ClientTypes.Xenon) //xbox360
            {
                return AskdcXbox360Reply.CreateFromAsn<AskdcXbox360Reply>(asn);
            }
            else if (clientType==AuthContext.ClientTypes.Panorama) //PC
            {
                return AskdcPCReply.CreateFromAsn<AskdcPCReply>(asn);
            }
            else if (clientType==AuthContext.ClientTypes.Xbox || clientType==AuthContext.ClientTypes.XenonBackCompat) //xbox1
            {
                return AskdcXbox1Reply.CreateFromAsn<AskdcXbox1Reply>(asn);
            }
            else
            {
                throw new System.Exception("Unknown client type: "+clientType);
            }
        }
    };
}
