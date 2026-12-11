using ServerTestFramework.LiveService.Auth;

namespace ServerTestFramework.LiveService.Auth.Asn
{
    public partial class Kerberos
    {
        /// <summary> Returns the type number for a preauth. </summary>
        public interface IGetPreauthNumber
        {
            int GetPreauthNumber();
        }

        /// <summary> A Kerberos Preauth.  This is intended to be held directly within the sequence of preauths. </summary>
        public class Preauth: AsnValueBase
        {
            //Values used for the preauth
            public Raw.Integer Type      //tag 1
            {
                get { return type; }
                set
                {
                    type=value;
                    TypeTag.Value=value;
                }
            }
            private Raw.Integer type=new Raw.Integer();

            public AsnValueBase Data     //tag 2
            {
                get { return data; }
                set
                {
                    data=value;
                    DataContainer.Value=value;
                }
            }
            private AsnValueBase data=null;

            //Glue used to hold the values
            public Compound.TagLengthValue SequenceTag=new Compound.TagLengthValue();
            public Compound.Sequence Sequence=new Compound.Sequence();
            public Compound.ExplicitTagLengthValue TypeTag=new Compound.ExplicitTagLengthValue(); //tag 1
            public Compound.ExplicitTagLengthValue DataTag=new Compound.ExplicitTagLengthValue(); //tag 2
            public Compound.OctetString DataContainer=new Compound.OctetString();

            //
            public Preauth()
            {
                //link everything together
                SequenceTag.Tag=Sequence.GetDefaultTag();
                SequenceTag.Value=Sequence;

                Sequence.Values=new AsnValueBase[2];
                Sequence.Values[0]=TypeTag;
                Sequence.Values[1]=DataTag;

                TypeTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                TypeTag.ValueTag=Type.GetDefaultTag();
                TypeTag.Value=Type;

                DataTag.ExplicitTag=new Raw.Tag(2, TagClasses.Context, true);
                DataTag.ValueTag=DataContainer.GetDefaultTag();
                DataTag.ValueTag.Constructed=false; //even though in some cases our preauth itself is actually asn encoded... we still always say that it's not for some reason.
                DataTag.Value=DataContainer;

                DataContainer.Value=Data;
            }

            public override void AppendBytesTo(System.IO.MemoryStream byteList)
            {
                SequenceTag.AppendBytesTo(byteList);
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                return SequenceTag.ProcessLengths(updateLengthFields, updateNestedStructures);
            }

            //loads from an asn tag containing the sequence containing everything
            public static Preauth CreateFromAsn(Compound.TagLengthValue tag)
            {
                if (tag.Tag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
                {
                    throw new KerberosAsnException("Preauth tag does not contain a sequence.");
                }

                Compound.Sequence seq=(Compound.Sequence)tag.Value;

                //copy parts out of sequence
                Preauth pa=new Preauth();
                pa.Type=null;
                pa.Data=null;
                foreach (AsnValueBase val in seq.Values)
                {
                    Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                    ulong expTagNumber=expTag.ExplicitTag.Number;
                    if (expTagNumber==1) //Type
                    {
                        pa.Type=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==2) //Data
                    {
                        pa.Data=expTag.Value;
                    }
                    else
                    {
                        Global.RO.Warn("Unknown explicit tag found while parsing preauth: "+expTag);
                    }
                }

                return pa;
            }

            public override string ToString()
            {
                return "PA-"+Type.ToString()+": "+Data.ToString();
            }
        };

        /// <summary> A typed version of Preauth, where Data points to an instance of a specific type and Type is initialized to the preauth's value. </summary>
        public class Preauth<PreauthType>: Preauth where PreauthType: AsnValueBase, IGetPreauthNumber, new()
        {
            public new PreauthType Data
            {
                get { return (PreauthType)base.Data; }
                set
                {
                    base.Data=value;
                    DataContainer.Value=value;
                }
            }

            public Preauth()
            {
                Data=new PreauthType();
                Type.Int64=Data.GetPreauthNumber();
            }
        };

        /// <summary> PADATA_TGS_REQ(1) - Used to get a ticket from our Xkdc.  It is an encoding of an AP-REQ, which contains a ticket from our Askdc and an authenticator. </summary>
        public class PreauthTgsRequest: Compound.ExplicitTagLengthValue, IGetPreauthNumber
        {
            //Values used in the structure
            public Raw.Integer   Version       //tag 0   //normally 5
            {
                get { return version; }
                set
                {
                    version=value;
                    VersionTag.Value=value;
                }
            }
            private Raw.Integer version=new Raw.Integer();

            public Raw.Integer   MessageType   //tag 1   //normally 14
            {
                get { return messageType; }
                set
                {
                    messageType=value;
                    MessageTypeTag.Value=value;
                }
            }
            private Raw.Integer messageType=new Raw.Integer();

            public APOptions     APOptions     //tag 2   //we normally set nothing here
            {
                get { return apOptions; }
                set
                {
                    apOptions=value;
                    APOptionsTag.Value=value;
                }
            }
            private APOptions apOptions=new APOptions();

            public Ticket        Ticket        //tag 3   //this will be the ticket from our Askdc
            {
                get { return ticket; }
                set
                {
                    ticket=value;
                    TicketTag.SetValueTagLengthValue(value);
                }
            }
            private Ticket ticket;

            public EncryptedAuthenticator EncryptedAuthenticator //tag 4  //encrypted version of Authenticator
            {
                get { return encAuthenticator; }
                set
                {
                    encAuthenticator=value;
                    AuthenticatorTag.SetValueTagLengthValue(encAuthenticator);
                }
            }
            private EncryptedAuthenticator encAuthenticator=new EncryptedAuthenticator();

            //glue
            public Compound.Sequence MainSequence=new Compound.Sequence();
            public Compound.ExplicitTagLengthValue VersionTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue MessageTypeTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue APOptionsTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue TicketTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue AuthenticatorTag=new Compound.ExplicitTagLengthValue();

            //
            public PreauthTgsRequest()
            {
                //values
                Version.Int64=5;
                MessageType.Int64=14;

                //glue
                ExplicitTag=new Raw.Tag(14, TagClasses.Application, true);
                ValueTag=MainSequence.GetDefaultTag();
                Value=MainSequence;

                MainSequence.Values=new AsnValueBase[5];
                MainSequence.Values[0]=VersionTag;
                MainSequence.Values[1]=MessageTypeTag;
                MainSequence.Values[2]=APOptionsTag;
                MainSequence.Values[3]=TicketTag;
                MainSequence.Values[4]=AuthenticatorTag;

                VersionTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                VersionTag.ValueTag=Version.GetDefaultTag();
                VersionTag.Value=Version;

                MessageTypeTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                MessageTypeTag.ValueTag=MessageType.GetDefaultTag();
                MessageTypeTag.Value=MessageType;

                APOptionsTag.ExplicitTag=new Raw.Tag(2, TagClasses.Context, true);
                APOptionsTag.ValueTag=APOptions.GetDefaultTag();
                APOptionsTag.Value=APOptions;

                TicketTag.ExplicitTag=new Raw.Tag(3, TagClasses.Context, true);
                //TicketTag.SetValueTagLengthValue(Ticket);

                AuthenticatorTag.ExplicitTag=new Raw.Tag(4, TagClasses.Context, true);
                AuthenticatorTag.SetValueTagLengthValue(encAuthenticator);
            }

            //
            public override string ToString()
            {
                string s="TgsRequest: Version="+Version+" MessageType="+MessageType+" APOptions="+APOptions;
                s+="\nTgsRequest Ticket:\n"+Ticket;
                s+="\nTgsRequest Authenticator:\n"+EncryptedAuthenticator;
                return s;
            }

            public int GetPreauthNumber()
            {
                return 1;
            }
        };

        /// <summary> PADATA_XENON_MAC_REQUEST(209) - Machine Account Creation Request for Xbox 360. </summary>
        public class PreauthXenonMacRequest: AsnValueBase, IGetPreauthNumber
        {
            //Actual data fields for the request
            public byte []EncryptedSessionKey;      //should always be 256 bytes.  the session key is encrypted with the xmacs public key
            public ulong  AuthTime;                 //the current time, as a windows 64 bit time value
            public byte []Signature;                //should always be 128 bytes.  the auth time and a sha1 hash of the session key, sha1 hashed then signed with the console key
            public ConsoleCertificate Certificate;  //the console's certificate

            //Additional data needed to correctly set the above fields (not part of the request itself)
            public byte[] RawSessionKey
            {
                get { return rawSessionKey; }
            }
            private byte []rawSessionKey;

            //sets all fields to new valid defaults for a specific console ID (which must start with XE.).  If session key is not specified, one is calculated from the console ID.  Defaults to a retail console type.
            public void SetDefaults(string consoleID, byte []sessionKey, bool useTestKey)
            {
                SetDefaults(consoleID, sessionKey, ConsoleCertificate.CONSOLE_TYPE_RETAIL, useTestKey);
            }

            //sets all fields to new valid defaults for a specific console ID (which must start with XE.).  If session key is not specified, one is calculated from the console ID.
            public void SetDefaults(string consoleID, byte []sessionKey, uint consoleType, bool useTestKey)
            {
                if (sessionKey==null)
                {
                    if (RawSessionKey==null)
                    {
                        sessionKey=AuthContext.CalculateKeyFromGamertag(consoleID, true);
                    }
                    else
                    {
                        sessionKey=RawSessionKey;
                    }
                }
                SetAndEncryptSessionKey(sessionKey, useTestKey);

                AuthTime=(ulong)System.DateTime.UtcNow.ToFileTimeUtc();

                Certificate=new ConsoleCertificate();
                Certificate.SetConsoleIdFromGamertag(consoleID);
                Certificate.SetConsoleType(consoleType);
                Certificate.Sign();

                Sign();
            }

            //sets the the encrypted session key, from a raw session key
            public void SetAndEncryptSessionKey(byte []sessionKey, bool useTestKey)
            {
                rawSessionKey=sessionKey;

                if (useTestKey)
                {
                    EncryptedSessionKey=XmacsKeys.EncryptWithTestKey(sessionKey);
                }
                else
                {
                    EncryptedSessionKey=XmacsKeys.EncryptWithRealKey(sessionKey);
                }
            }

            //This calculates a signature from EncryptedSessionKey and AuthTime and sets it into Signature.
            public void Sign()
            {
                //do the sha1 stuff
                System.Security.Cryptography.SHA1 sha1=new System.Security.Cryptography.SHA1Managed();

                byte []hashOfSessionKey=sha1.ComputeHash(RawSessionKey);

                byte []combinedBytes=new byte[hashOfSessionKey.Length+8];
                System.Array.Copy(System.BitConverter.GetBytes(AuthTime), 0, combinedBytes, 0, 8);
                System.Array.Copy(hashOfSessionKey, 0, combinedBytes, 8, hashOfSessionKey.Length);

                byte []finalHash=sha1.ComputeHash(combinedBytes);

                //sign that hash now
                if (Certificate.ConsolePublicKey.CspBlob==null) //use default test console key
                {
                    Signature=ConsoleKeys.SignHashWithConsoleKey(finalHash);
                }
                else //use the console private key that matches the public key in the certificate
                {
                    Signature=ConsoleKeys.SignHashWithConsoleCspBlob(finalHash, Certificate.ConsolePublicKey.CspBlob);
                }
            }

            //
            public override void AppendBytesTo(System.IO.MemoryStream byteList)
            {
                byteList.Write(EncryptedSessionKey, 0, EncryptedSessionKey.Length);
                byteList.Write(System.BitConverter.GetBytes(AuthTime), 0, 8);
                byteList.Write(Signature, 0, Signature.Length);
                Certificate.WriteStream(byteList);
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                long len=EncryptedSessionKey.Length;
                len+=8;
                len+=Signature.Length;
                len+=Certificate.Size();
                return len;
            }

            public int GetPreauthNumber()
            {
                return 209;
            }

            public override string ToString()
            {
                if (Signature==null) //not set yet?
                {
                    return "XenonMacRequest";
                }

                string s="XenonMacRequest:";
                s+="\nPAXenonMac SessionKey=0x"+ServerTestFramework.Utilities.Hexer.tohex(RawSessionKey);
                s+="\nPAXenonMac AuthTime="+AuthTime+" ("+System.DateTime.FromFileTimeUtc((long)AuthTime)+")";
                s+="\nPAXenonMac Signature=0x"+ServerTestFramework.Utilities.Hexer.tohex(Signature);
                s+="\nPAXenonMac ConsoleCertificate:\n";
                s+=Certificate;
                return s;
            }
        };

        /// <summary> PADATA_XENON_MAC_REQUEST2(219) - Machine Account Creation Request (v2) for Xbox 360. </summary>
        public class PreauthXenonMacRequest2: AsnValueBase, IGetPreauthNumber
        {
            //Actual data fields for the request
            public byte []EncryptedSessionKey;      //should always be 256 bytes.  the session key is encrypted with the xmacs public key
            public ulong  AuthTime;                 //the current time, as a windows 64 bit time value
            public byte []SerialNumber;             //12 byte console serial number, encoded as ascii with leading 0s (no null termination or anything)
            public byte []Signature;                //should always be 128 bytes.  the auth time and a sha1 hash of the session key, sha1 hashed then signed with the console key
            public ConsoleCertificate Certificate;  //the console's certificate

            //Helper for getting/setting serial number as a string
            public string SerialNumberAsString
            {
                get
                {
                    return ServerTestFramework.Utilities.ByteEncoding.Instance.GetString(SerialNumber);
                }

                set
                {
                    SerialNumber=ServerTestFramework.Utilities.ByteEncoding.Instance.GetBytes(value);
                }
            }

            //Additional data needed to correctly set the above fields (not part of the request itself)
            public byte[] RawSessionKey
            {
                get { return rawSessionKey; }
            }
            private byte []rawSessionKey;

            //sets all fields to new valid defaults for a specific console ID (which must start with XE.).  If session key is not specified, one is calculated from the console ID.  Defaults to a retail console type.
            public void SetDefaults(string consoleID, byte []sessionKey, bool useTestKey)
            {
                SetDefaults(consoleID, sessionKey, ConsoleCertificate.CONSOLE_TYPE_RETAIL, useTestKey, null);
            }

            //sets all fields to new valid defaults for a specific console ID (which must start with XE.).  If session key is not specified, one is calculated from the console ID.
            public void SetDefaults(string consoleID, byte []sessionKey, uint consoleType, bool useTestKey, string serialNum)
            {
                if (sessionKey==null)
                {
                    if (RawSessionKey==null)
                    {
                        sessionKey=AuthContext.CalculateKeyFromGamertag(consoleID, true);
                    }
                    else
                    {
                        sessionKey=RawSessionKey;
                    }
                }
                SetAndEncryptSessionKey(sessionKey, useTestKey);

                AuthTime=(ulong)System.DateTime.UtcNow.ToFileTimeUtc();

                if (serialNum==null)
                {
                    serialNum=GenerateRandomConsoleSerialNumber();
                }
                SerialNumberAsString=serialNum;

                Certificate=new ConsoleCertificate();
                Certificate.SetConsoleIdFromGamertag(consoleID);
                Certificate.SetConsoleType(consoleType);
                Certificate.Sign();

                Sign();
            }

            //sets the the encrypted session key, from a raw session key
            public void SetAndEncryptSessionKey(byte []sessionKey, bool useTestKey)
            {
                rawSessionKey=sessionKey;

                if (useTestKey)
                {
                    EncryptedSessionKey=XmacsKeys.EncryptWithTestKey(sessionKey);
                }
                else
                {
                    EncryptedSessionKey=XmacsKeys.EncryptWithRealKey(sessionKey);
                }
            }

            //This calculates a signature from EncryptedSessionKey and AuthTime and sets it into Signature.
            public void Sign()
            {
                //do the sha1 stuff
                System.Security.Cryptography.SHA1 sha1=new System.Security.Cryptography.SHA1Managed();

                byte []hashOfSessionKey=sha1.ComputeHash(RawSessionKey);

                byte []combinedBytes=new byte[hashOfSessionKey.Length+20]; // SerialNum = 12 bytes, AuthTime = 8 bytes

                // Bytes 0-7 : AuthTime
                System.Array.Copy(System.BitConverter.GetBytes(AuthTime), 0, combinedBytes, 0, 8);

                // Bytes 8-19 : Serial Number
                System.Array.Copy(SerialNumber, 0, combinedBytes, 8, 12);

                // Bytes 20+ : Session Key Hash
                System.Array.Copy(hashOfSessionKey, 0, combinedBytes, 20, hashOfSessionKey.Length);

                byte []finalHash=sha1.ComputeHash(combinedBytes);

                //sign that hash now
                if (Certificate.ConsolePublicKey.CspBlob==null) //use default test console key
                {
                    Signature=ConsoleKeys.SignHashWithConsoleKey(finalHash);
                }
                else //use the console private key that matches the public key in the certificate
                {
                    Signature=ConsoleKeys.SignHashWithConsoleCspBlob(finalHash, Certificate.ConsolePublicKey.CspBlob);
                }
            }

            //
            public override void AppendBytesTo(System.IO.MemoryStream byteList)
            {
                byteList.Write(EncryptedSessionKey, 0, EncryptedSessionKey.Length);
                byteList.Write(System.BitConverter.GetBytes(AuthTime), 0, 8);

                byteList.Write(SerialNumber, 0, 12);

                byteList.Write(Signature, 0, Signature.Length);
                Certificate.WriteStream(byteList);
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                long len=EncryptedSessionKey.Length;
                len+=20;
                len+=Signature.Length;
                len+=Certificate.Size();
                return len;
            }

            //Generates a valid random console serial number.
            public static string GenerateRandomConsoleSerialNumber()
            {
                uint rand0=(uint)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(1000000);
                uint rand1=(uint)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(1000000);
                return rand0.ToString("D6")+rand1.ToString("D6");
            }

            public int GetPreauthNumber()
            {
                return 219;
            }

            public override string ToString()
            {
                if (Signature==null) //not set yet?
                {
                    return "XenonMacRequest2";
                }

                string s="XenonMacRequest2:";
                s+="\nPAXenonMac SessionKey=0x"+ServerTestFramework.Utilities.Hexer.tohex(RawSessionKey);
                s+="\nPAXenonMac AuthTime="+AuthTime+" ("+System.DateTime.FromFileTimeUtc((long)AuthTime)+")";
                s+="\nPAXenonMac SerialNum="+SerialNumber;
                s+="\nPAXenonMac Signature=0x"+ServerTestFramework.Utilities.Hexer.tohex(Signature);
                s+="\nPAXenonMac ConsoleCertificate:\n";
                s+=Certificate;
                return s;
            }
        };

        /// <summary> PADATA_PAC_REQUEST_EX (131) - Privilege Access Certificate Request with... extra!.  This is some variation of a windows PAC request.  It is ASN encoded. </summary>
        public class PreauthPacRequestEx: Compound.TagLengthValue, IGetPreauthNumber
        {
            //Values to be stored
            public Raw.Boolean IncludePac                          //tag 0
            {
                get { return includePac; }
                set
                {
                    includePac=value;
                    IncludePacTag.Value=value;
                }
            }
            private Raw.Boolean includePac=new Raw.Boolean();

            public Compound.TagLengthValue<Raw.Integer> []Sections   //tag 1
            {
                get { return sections; }
                set
                {
                    sections=value;
                    SectionSequence.Values=value;
                }
            }
            private Compound.TagLengthValue<Raw.Integer> []sections=new Compound.TagLengthValue<Raw.Integer>[0];

            //Glue used to hold the values
            public Compound.Sequence OverallSequence=new Compound.Sequence();
            public Compound.ExplicitTagLengthValue IncludePacTag=new Compound.ExplicitTagLengthValue();       //tag 0
            public Compound.ExplicitTagLengthValue SectionSequenceTag=new Compound.ExplicitTagLengthValue();  //tag 1
            public Compound.Sequence SectionSequence=new Compound.Sequence();

            //
            public PreauthPacRequestEx()
            {
                Tag=OverallSequence.GetDefaultTag();
                Value=OverallSequence;

                OverallSequence.Values=new AsnValueBase[2];
                OverallSequence.Values[0]=IncludePacTag;
                OverallSequence.Values[1]=SectionSequenceTag;

                IncludePacTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                IncludePacTag.ValueTag=IncludePac.GetDefaultTag();
                IncludePacTag.Value=IncludePac;

                SectionSequenceTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                SectionSequenceTag.ValueTag=SectionSequence.GetDefaultTag();
                SectionSequenceTag.Value=SectionSequence;

                SectionSequence.Values=sections;
            }

            public int GetPreauthNumber()
            {
                return 131;
            }

            public override string ToString()
            {
                string s="PacRequestEx: ";
                s+="IncludePac="+IncludePac;
                foreach (Compound.TagLengthValue<Raw.Integer> sec in Sections)
                {
                    s+=", Value="+sec.Value;
                }
                return s;
            }
        };

        /// <summary> PADATA_ENC_TIMESTAMP(2) - An encrypted timestamp.  it is ASN encoded. </summary>
        public class PreauthEncryptedTimestamp: EncryptedData, IGetPreauthNumber, IContainsEncryptedAsn
        {
            //this is what gets encrypted
            public class TimestampBody: AsnValueBase
            {
                //the timestamp of the request (without milliseconds)
                public Time Timestamp
                {
                    get {return timestamp;}
                    set
                    {
                        timestamp=value;
                        TimestampTag.Value=value;
                        Sequence.Values[0]=(value==null?null:TimestampTag);
                    }
                }
                private Time timestamp=new Time();

                //milliseconds field of the timestamp (optional)
                public Raw.Integer Milliseconds
                {
                    get {return milliseconds;}
                    set
                    {
                        milliseconds=value;
                        MillisecondsTag.Value=value;
                        Sequence.Values[1]=(value==null?null:MillisecondsTag);
                    }
                }
                private Raw.Integer milliseconds=new Raw.Integer();

                //glue
                public Compound.TagLengthValue SequenceTag=new Compound.TagLengthValue();
                public Compound.Sequence Sequence=new Compound.Sequence();
                public Compound.ExplicitTagLengthValue TimestampTag=new Compound.ExplicitTagLengthValue();
                public Compound.ExplicitTagLengthValue MillisecondsTag=new Compound.ExplicitTagLengthValue();

                //
                public TimestampBody()
                {
                    SequenceTag.Tag=Sequence.GetDefaultTag();
                    SequenceTag.Value=Sequence;

                    Sequence.Values=new AsnValueBase[2];
                    Sequence.Values[0]=TimestampTag;
                    Sequence.Values[1]=MillisecondsTag;

                    TimestampTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                    TimestampTag.ValueTag=Timestamp.GetDefaultTag();
                    TimestampTag.Value=Timestamp;

                    MillisecondsTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                    MillisecondsTag.ValueTag=Milliseconds.GetDefaultTag();
                    MillisecondsTag.Value=Milliseconds;
                }

                public override void AppendBytesTo(System.IO.MemoryStream byteList)
                {
                    SequenceTag.AppendBytesTo(byteList);
                }

                public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
                {
                    return SequenceTag.ProcessLengths(updateLengthFields, updateNestedStructures);
                }
            };

            //The actual timestamp.  This is used when Encrypt is called, and set when Decrypt is called.
            public TimestampBody Timestamp;

            //key used for encryption and decryption.
            public byte []EncryptionKey;

            //Encrypts Timestamp and sets it to the EncryptedBytes member of the base EncryptedData.
            public void Encrypt()
            {
                byte []bytes=Timestamp.GetBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncrypt(bytes, EncryptionKey, KdcCrypto.TIMESTAMP_SALT);
            }

            //Decrypts the Data member of the base EncryptedData and stores it in Timestamp.
            public void Decrypt()
            {
                byte []bytes=KdcCrypto.RC4HMACDecrypt(EncryptedBytes.Bytes, EncryptionKey, KdcCrypto.TIMESTAMP_SALT);

                long bytesUsed;
                AsnValueBase asnValues=Compound.AsnValueParser.Parse(bytes, 0, bytes.Length, out bytesUsed);

                Compound.TagLengthValue tlv=(Compound.TagLengthValue)asnValues;
                SetInnerAsn(tlv);
            }

            public AsnValueBase GetInnerAsn()
            {
                return Timestamp;
            }

            public void SetInnerAsn(Compound.TagLengthValue tlv)
            {
                Compound.Sequence seq=(Compound.Sequence)tlv.Value;

                Timestamp.SequenceTag=tlv;
                Timestamp.Sequence=new Compound.Sequence();
                Timestamp.Sequence.Values=new AsnValueBase[2];
                Timestamp.SequenceTag.Value=Timestamp.Sequence;

                Timestamp.Timestamp=null;
                Timestamp.Milliseconds=null;

                foreach (AsnValueBase val in seq.Values)
                {
                    Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                    ulong expTagNumber=expTag.ExplicitTag.Number;
                    if (expTagNumber==0) //Timestamp
                    {
                        Timestamp.TimestampTag=expTag;
                        Timestamp.Timestamp=new Kerberos.Time((Raw.GeneralizedTime)expTag.Value);
                    }
                    else if (expTagNumber==1) //Milliseconds
                    {
                        Timestamp.MillisecondsTag=expTag;
                        Timestamp.Milliseconds=(Raw.Integer)expTag.Value;
                    }
                    else
                    {
                        Global.RO.Warn("Unknown explicit tag found while parsing inner EncryptedTimestamp: "+expTag);
                    }
                }
            }

            public void SetTimestamp(System.DateTime time)
            {
                Timestamp=new Kerberos.PreauthEncryptedTimestamp.TimestampBody();
                Timestamp.Timestamp.DateTime=time;
                Timestamp.Milliseconds.Int64=time.Millisecond;
                Timestamp.ProcessLengths(true, true);
            }

            //
            public PreauthEncryptedTimestamp()
            {
                Type.Int64=0x17; //rc4 hmac
                Version=null; //we don't normally include this field
            }

            public int GetPreauthNumber()
            {
                return 2;
            }

            public override string ToString()
            {
                return "EncryptedTimestamp: Timestamp="+Timestamp.Timestamp+" Milliseconds="+Timestamp.Milliseconds;
            }
        };

        /// <summary> PADATA_XBOX_CLIENT_VERSION(206) - Xbox client and title version preauth. </summary>
        public class PreauthXboxClientVersion: AsnValueBase, IGetPreauthNumber, IContainsEncryptedBytes
        {
            //Fields stored in this preauth
            public byte []Signature; //a 20 byte hmac4 signature of the version string (using session key and nonce)
            public Raw.GeneralString VersionString=new Raw.GeneralString(); //null-terminated version string of the form: Xbox Version=%s Title=0x%08X TitleVersion=%d

            //Encryption key used to sign the request
            public byte []EncryptionKey;
            public uint EncryptionNOnce;

            //Calculates and sets the Signature from the VersionString
            public void Sign()
            {
                Signature=KdcCrypto.GenerateHMAC4SignatureUsingNonceAndKey(VersionString.GetBytes(), EncryptionKey, EncryptionNOnce);
            }

            //to satisfy IEncryptable, instead we'll sign instead here
            public void Encrypt()
            {
                Sign();
            }

            //to satisfy IEncryptable, does nothing
            public void Decrypt()
            {
            }

            public byte[] GetInnerBytes()
            {
                return VersionString.GetBytes();
            }

            public void SetInnerBytes(byte []data)
            {
                VersionString.SetBytes(data);
            }

            //Helper to more easily set the version string
            public void SetVersion(string clientVersion, uint titleId, uint titleVersion)
            {
                VersionString.String=string.Format("Xbox Version={0} Title=0x{1:X8} TitleVersion={2}\0", clientVersion, titleId, titleVersion);
            }

            public void SetVersion(uint clientVersion, uint titleId, uint titleVersion)
            {
                string versionString=((clientVersion&0xf0000000)>>28)+"."+((clientVersion&0x0f000000)>>24)+"."+((clientVersion&0x00ffff00)>>8)+"."+(clientVersion&0x000000ff);
                VersionString.String=string.Format("Xbox Version={0} Title=0x{1:X8} TitleVersion={2}\0", versionString, titleId, titleVersion);
            }

            //
            public override void AppendBytesTo(System.IO.MemoryStream byteList)
            {
                byteList.Write(Signature, 0, Signature.Length);
                VersionString.AppendBytesTo(byteList);
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                long len=Signature.Length;
                len+=VersionString.ProcessLengths(updateLengthFields, updateNestedStructures);
                return len;
            }

            public int GetPreauthNumber()
            {
                return 206;
            }

            public override string ToString()
            {
                return "XboxClientVersion: "+VersionString;
            }
        };

        /// <summary> PADATA_XBOX_ACCOUNT_CREATION(203) - Information about a created machine account.  This is returned by xmacs. </summary>
        public class PreauthXboxAccountCreation: AsnBytes, IGetPreauthNumber
        {
            //Unencrypted data below.  The encrypted version of the data is stored in Bytes.
            public ulong  MachineId;
            public string ConsoleId; //up to 16 chars
            public string Domain;    //up to 20 chars
            public string Realm;     //up to 24 chars
            public byte []Key;       //session key used to talk to askdc - 16 bytes

            //The data above is held inside of an EncryptedData structure
            Kerberos.EncryptedData DataContainer;

            //Decrypts Bytes using a key and a specific nonce as part of the salt, and stores it in the above fields.
            public void Decrypt(byte []key, uint nonce)
            {
                //the first part is not encrypted, it is an ASN EncryptedData.  Pull that out.
                long bytesUsed;
                AsnValueBase asnValues=Compound.AsnValueParser.Parse(Bytes, 0, Bytes.Length, out bytesUsed);
                DataContainer=Kerberos.EncryptedData.CreateFromAsn((Compound.TagLengthValue)asnValues);

                if (DataContainer.EncryptedBytes.Bytes.Length!=84+KdcCrypto.HmacCryptoOverhead)
                {
                    throw new KerberosAsnException("Unable to decrypt PreauthXboxAccountCreation: Expected "+(84+KdcCrypto.HmacCryptoOverhead)+" bytes of encrypted data but there are "+DataContainer.EncryptedBytes.Bytes.Length);
                }

                //decrypt the encrypted bytes inside that container
                byte []decryptedBytes=KdcCrypto.RC4HMACDecryptUsingNonce(DataContainer.EncryptedBytes.Bytes, key, nonce, KdcCrypto.PA_XBOX_ACCOUNT_CREATION_SALT);

                //store fields
                MachineId=System.BitConverter.ToUInt64(decryptedBytes, 0);
                ConsoleId=ServerTestFramework.Utilities.ByteEncoding.Instance.GetNullTerminatedString(decryptedBytes, 8, 16);
                Domain=ServerTestFramework.Utilities.ByteEncoding.Instance.GetNullTerminatedString(decryptedBytes, 24, 20);
                Realm=ServerTestFramework.Utilities.ByteEncoding.Instance.GetNullTerminatedString(decryptedBytes, 44, 24);
                Key=new byte[16];
                System.Array.Copy(decryptedBytes, 68, Key, 0, 16);
            }

            //
            public int GetPreauthNumber()
            {
                return 203;
            }

            public override string ToString()
            {
                if (Key==null) //prolly not decrypted yet
                    return base.ToString();
                else
                    return "XboxAccountCreation: Id=0x"+ServerTestFramework.Utilities.Hexer.tohex(MachineId)+" ConsoleId="+ConsoleId+" Domain="+Domain+" Realm="+Realm+" Key=0x"+ServerTestFramework.Utilities.Hexer.tohex(Key);
            }
        };

        /// <summary> PADATA_XBOX_PPA(204) - Pre-Pre-Auth data for the askdc and xbox1 xmacs. </summary>
        public class PreauthXboxPPA: AsnValueBase, IGetPreauthNumber
        {
            public ulong  CurrentTime; //64 bit windows time value
            public byte []PPA1;        //20 bytes
            public byte []SPPA2;       //20 bytes

            //calculates and sets the PPA1 and SPPA2 fields.
            public void CalculatePPA(string consoleId, byte []key, ulong timestamp)
            {
                PPA1=GenPpa1(consoleId, key);
                SPPA2=GenSppa2(GenPpa2(consoleId, key), timestamp);
            }

            //calculates the ppa1 from a consoleID and key
            public static byte[] GenPpa1(string name, byte[] key)
            {
                byte []hashablename = new byte[16];
                System.Array.Copy((new System.Text.ASCIIEncoding().GetBytes(name.ToUpper())), 0, hashablename, 0, (name.Length<16?name.Length:16));

                System.Security.Cryptography.HMACSHA1 hmac=new System.Security.Cryptography.HMACSHA1(key);
                System.Security.Cryptography.CryptoStream cs=new System.Security.Cryptography.CryptoStream(System.IO.Stream.Null, hmac, System.Security.Cryptography.CryptoStreamMode.Write);
                cs.Write(hashablename, 0, hashablename.Length);
                cs.Close();

                //hmac.Clear(); //is this needed?
                return hmac.Hash;
            }

            //calculates the ppa2 from a console ID, key
            public static byte[] GenPpa2(string name, byte [] key)
            {
                byte []hashablename = new byte[16];
                System.Array.Copy((new System.Text.ASCIIEncoding().GetBytes(name.ToUpper())), 0, hashablename, 0, (name.Length<16?name.Length:16));

                byte[] doublename = new byte[32];
                hashablename.CopyTo(doublename, 0);
                hashablename.CopyTo(doublename, 16);

                System.Security.Cryptography.HMACSHA1 hmac=new System.Security.Cryptography.HMACSHA1(key);
                byte[] basePpa2=hmac.ComputeHash(doublename);
                hmac.Clear();

                return basePpa2;
            }

            //calculates the sppa2 from a ppa2 blob and timestamp
            public static byte[] GenSppa2(byte []ppa2, ulong timestamp)
            {
                //sha1 hash of first 8 bytes of basePpa2 and timestamp
                byte []sha1Ppa2Time=new byte[16];
                System.Array.Copy(ppa2, 0, sha1Ppa2Time, 0, 8);
                System.Array.Copy(System.BitConverter.GetBytes(timestamp), 0, sha1Ppa2Time, 8, 8);

                System.Security.Cryptography.SHA1 sha=new System.Security.Cryptography.SHA1Managed();
                byte []sppa2=sha.ComputeHash(sha1Ppa2Time);
                sha.Clear();

                return sppa2;
            }

            //
            public override void AppendBytesTo(System.IO.MemoryStream byteList)
            {
                byteList.Write(System.BitConverter.GetBytes(CurrentTime), 0, 8);
                byteList.Write(PPA1, 0, PPA1.Length);
                byteList.Write(SPPA2, 0, SPPA2.Length);
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                long len=8;
                len+=PPA1.Length;
                len+=SPPA2.Length;
                return len;
            }

            public override string ToString()
            {
                return "PreauthXboxPPA: CurrentTime="+CurrentTime+"("+System.DateTime.FromFileTimeUtc((long)CurrentTime)+") PPA1=0x"+ServerTestFramework.Utilities.Hexer.tohex(PPA1)+" SPPA2=0x"+ServerTestFramework.Utilities.Hexer.tohex(SPPA2);
            }

            public int GetPreauthNumber()
            {
                return 204;
            }
        };

        /// <summary> PADATA_XENON_PPA(216) - Pre-Pre-Auth data for the askdc for xbox360 machines. </summary>
        public class PreauthXenonPPA: AsnValueBase, IGetPreauthNumber
        {
            public byte []CertificateHash; //20 byte SHA1 hash of the console certificate

            //calculates certificate hash from the certificate
            public void CalculateHash(ConsoleCertificate cert)
            {
               CertificateHash=cert.ComputeHash();
            }

            //
            public override void AppendBytesTo(System.IO.MemoryStream byteList)
            {
                byteList.Write(CertificateHash, 0, CertificateHash.Length);
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                return CertificateHash.Length;
            }

            public override string ToString()
            {
                return "PreauthXenonPPA: CertificateHash=0x"+ServerTestFramework.Utilities.Hexer.tohex(CertificateHash);
            }

            public int GetPreauthNumber()
            {
                return 216;
            }
        };

        /// <summary> PADATA_PC_ACCOUNT_CREATION(212) Request.  Request to create a PC machine account.  Note that the preauth number is the same number as the Response. </summary>
        public class PreauthPCAccountCreationRequest: AsnBytes, IGetPreauthNumber
        {
            public ulong    PCNOnce;            //NOnce for the PC preauth (unrelated to the NOnce in the kerberos request)
            public ushort   PassportTicketLen;  //Length of the passport ticket bytes
            public byte   []PassportTicket;     //Bytes of the passport ticket
            public ushort   EncDataLen;         //Length of the encrypted data portion
            public byte   []EncData;            //Bytes of the encrypted data

            public PreauthPCAccountCreationRequest_EncPart EncryptedPart=new PreauthPCAccountCreationRequest_EncPart(); //representation of EncData

            //Decrypts the encrypted part
            public void Decrypt(byte []key)
            {
                throw new System.Exception("TODO: implement this.");
            }

            //Encrypts the encrypted part and stores everything in Bytes
            public void Encrypt(byte []key)
            {
                //encrypt the encrypted part and store it
                EncryptedPart.EncryptionKey=key;
                EncryptedPart.Encrypt();
                EncryptedPart.RecalculateLengths(true);

                EncData=EncryptedPart.GetBytes();
                EncDataLen=(EncData.Length>65535?(ushort)65535:(ushort)EncData.Length);

                //now pack this struct into the bytes to store in Bytes
                byte []rawBytes=new byte[12+PassportTicket.Length+EncData.Length];
                System.Array.Copy(System.BitConverter.GetBytes(PCNOnce), 0, rawBytes, 0, 8);
                System.Array.Copy(System.BitConverter.GetBytes(PassportTicketLen), 0, rawBytes, 8, 2);
                System.Array.Copy(PassportTicket, 0, rawBytes, 10, PassportTicket.Length);
                System.Array.Copy(System.BitConverter.GetBytes(EncDataLen), 0, rawBytes, 10+PassportTicket.Length+0, 2);
                System.Array.Copy(EncData, 0, rawBytes, 10+PassportTicket.Length+2, EncData.Length);

                Bytes=rawBytes;
            }

            //
            public override long SetBytes(byte []data, long dataStart, long dataLength)
            {
                //set into base
                long ret=base.SetBytes(data, dataStart, dataLength);

                //also copy the unencrypted portion out
                PCNOnce=System.BitConverter.ToUInt64(data, (int)dataStart+0);
                PassportTicketLen=System.BitConverter.ToUInt16(data, (int)dataStart+8);
                PassportTicket=new byte[PassportTicketLen];
                System.Array.Copy(data, dataStart+10, PassportTicket, 0, PassportTicketLen);
                EncDataLen=System.BitConverter.ToUInt16(data, (int)dataStart+10+PassportTicketLen+0);
                EncData=new byte[EncDataLen];
                System.Array.Copy(data, dataStart+10+PassportTicketLen+2, EncData, 0, EncDataLen);

                return ret;
            }

            public override string ToString()
            {
                if (PassportTicket==null) //prolly not set yet
                    return base.ToString();

                string s="PreauthPCAccountCreationRequest:";
                s+="\nPAPCMacReq PCNOnce: "+PCNOnce;
                s+="\nPAPCMacReq PassportTicketLen: "+PassportTicketLen;
                s+="\nPAPCMacReq PassportTicket: "+PassportTicket.Length+" bytes of data";
                if (EncryptedPart!=null) //print out encrypted part
                {
                    s+="\nPAPCMacReqEnc PcId: "+EncryptedPart.PcId;
                    s+="\nPAPCMacReqEnc SponsorTokenLen: "+EncryptedPart.SponsorTokenLen;
                    s+="\nPAPCMacReqEnc SponsorToken: 0x"+ServerTestFramework.Utilities.Hexer.tohex(EncryptedPart.SponsorToken)+" ("+ServerTestFramework.Utilities.ByteEncoding.Instance.GetString(EncryptedPart.SponsorToken)+")";
                }
                else //not decrypted, so just print out the EncData
                {
                    s+="\nPAPCMacReq EncDataLen: "+EncDataLen;
                    s+="\nPAPCMacReq EncData: "+EncData.Length+" bytes of data";
                }

                return s;
            }

            public int GetPreauthNumber()
            {
                return 212;
            }
        }

        /// <summary> Encrypted portion of the PreauthPCAccountCreationRequest preauth. </summary>
        public class PreauthPCAccountCreationRequest_EncPart: EncryptedData, IContainsEncryptedBytes
        {
            public ulong  PcId;            //Random value generated by the PC for this specific machine account
            public ushort SponsorTokenLen; //length of SponsorToken
            public byte []SponsorToken;    //5x5.  up to 41 bytes.  or exactly 41 bytes?

            //key used to encrypted the data
            public byte []EncryptionKey;

            //
            public PreauthPCAccountCreationRequest_EncPart()
            {
                //set key type and version for encrypted data structure
                Type.Int64=0x17;
                Version=null;
            }

            //Decrypts EncryptedData's Data.Bytes and stores the result in the above fields
            public void Decrypt()
            {
                throw new System.Exception("TODO: implement this.");
            }

            //Encrypts the above fields and stores the result in EncryptedData's Data.Bytes
            public void Encrypt()
            {
                byte []encPartBytes=GetInnerBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncrypt(encPartBytes, EncryptionKey, KdcCrypto.PA_PC_ACCOUNT_CREATION_SALT);
            }

            public byte[] GetInnerBytes()
            {
                byte []encPartBytes=new byte[10+SponsorToken.Length];
                System.Array.Copy(System.BitConverter.GetBytes(PcId), 0, encPartBytes, 0, 8);
                System.Array.Copy(System.BitConverter.GetBytes(SponsorTokenLen), 0, encPartBytes, 8, 2);
                System.Array.Copy(SponsorToken, 0, encPartBytes, 10, SponsorToken.Length);
                return encPartBytes;
            }

            public void SetInnerBytes(byte []data)
            {
                throw new System.Exception("TODO: implement this.");
            }
        }

        /// <summary> PADATA_PC_ACCOUNT_CREATION2(220) Request.  Request to create a PC machine account.  In this version the passport ticket is in the encrypted part, and the request encrypted with a random key. </summary>
        public class PreauthPCAccountCreationRequest2: AsnBytes, IGetPreauthNumber
        {
            public byte   []EncryptedSessionKey; //should always be 256 bytes.  The session key is encrypted with the xmacs public key.
            public ushort   EncDataLen;          //Length of the encrypted data portion
            public byte   []EncData;             //Bytes of the encrypted data

            public PreauthPCAccountCreationRequest2_EncPart EncryptedPart=new PreauthPCAccountCreationRequest2_EncPart(); //representation of EncData
            public byte []RawSessionKey; //Not directly part of the request but required.  Session key is used to encrypt EncData.  This is also encrypted with the xmacs public key and stored in EncryptedSessionKey.
            public bool UseTestXmacsPublicKey; //If true uses the test key.  Else uses the retail key.

            //sets all fields to new valid defaults for a specific console ID (which must start with XE.).  If session key is not specified, one is calculated from the console ID.
            public void SetDefaults(byte []sessionKey, ulong pcId, byte []passportTicket, byte []sponsorToken, bool useTestKey)
            {
                UseTestXmacsPublicKey=useTestKey;
                RawSessionKey=sessionKey;

                if (RawSessionKey==null)
                {
                    RawSessionKey=new byte[16];
                    ServerTestFramework.Utilities.RandomEx.GlobalRandGen.NextBytes(RawSessionKey);
                }

                EncryptedPart.SetDefaults(pcId, passportTicket, sponsorToken);
            }

            //Decrypts the encrypted part
            public void Decrypt()
            {
                throw new System.Exception("TODO: implement this.");
            }

            //Encrypts the encrypted part and stores everything in Bytes
            public void Encrypt()
            {
                //Encrypt the session key with the xmacs public key
                if (UseTestXmacsPublicKey)
                {
                    EncryptedSessionKey=XmacsKeys.EncryptWithTestKey(RawSessionKey);
                }
                else
                {
                    EncryptedSessionKey=XmacsKeys.EncryptWithRealKey(RawSessionKey);
                }

                //encrypt the encrypted part and store it
                EncryptedPart.EncryptionKey=RawSessionKey;
                EncryptedPart.Encrypt();
                EncryptedPart.RecalculateLengths(true);

                RepackEncryptedPartAndAllBytes();
            }

            //stores all structures back into Bytes as they currently are in this structure and the encrypted bytes part of the substructure.  This does not re-perform any encryption and only re-evaluates the length of the encrypted data blob.
            public void RepackEncryptedPartAndAllBytes()
            {
                EncData=EncryptedPart.GetBytes();
                EncDataLen=(EncData.Length>65535?(ushort)65535:(ushort)EncData.Length);

                RepackAllBytes();
            }

            //stores all structures back into Bytes as they currently are in this structure.  This does not re-perform any encryption or re-evaluate any lengths.
            public void RepackAllBytes()
            {
                byte []rawBytes=new byte[256+2+EncData.Length];
                System.Array.Copy(EncryptedSessionKey, 0, rawBytes, 0, 256);
                System.Array.Copy(System.BitConverter.GetBytes(EncDataLen), 0, rawBytes, 256, 2);
                System.Array.Copy(EncData, 0, rawBytes, 256+2, EncData.Length);

                Bytes=rawBytes;
            }

            //
            public override long SetBytes(byte []data, long dataStart, long dataLength)
            {
                //set into base
                long ret=base.SetBytes(data, dataStart, dataLength);

                //also copy the unencrypted portion out
                System.Array.Copy(data, dataStart+0, EncryptedSessionKey, 0, 256);
                EncDataLen=System.BitConverter.ToUInt16(data, (int)dataStart+256);
                EncData=new byte[EncDataLen];
                System.Array.Copy(data, dataStart+256+2, EncData, 0, EncDataLen);

                return ret;
            }

            public override string ToString()
            {
                if (EncryptedPart.PassportTicket==null) //prolly not set yet
                    return base.ToString();

                string s="PreauthPCAccountCreationRequest2:";
                if (EncryptedPart!=null) //print out encrypted part
                {
                    s+="\n"+EncryptedPart.ToString();
                }
                else //not decrypted, so just print out the EncData
                {
                    s+="\nPAPCMacReq2 EncDataLen: "+EncDataLen;
                    s+="\nPAPCMacReq2 EncData: "+EncData.Length+" bytes of data";
                }

                return s;
            }

            public int GetPreauthNumber()
            {
                return 220;
            }
        }

        /// <summary> Encrypted portion of the PreauthPCAccountCreationRequest2 preauth. </summary>
        public class PreauthPCAccountCreationRequest2_EncPart: EncryptedData, IContainsEncryptedBytes
        {
            public ulong  AuthTime;          //the current time, as a windows 64 bit time value
            public ulong  PcId;              //Random value generated by the PC for this specific machine account
            public ushort PassportTicketLen; //Length of the passport ticket bytes
            public ushort SponsorTokenLen;   //length of SponsorToken
            public byte []PassportTicket;    //Bytes of the passport ticket
            public byte []SponsorToken;      //5x5.  up to 41 bytes.  or exactly 41 bytes?

            //key used to encrypted the data
            public byte []EncryptionKey;

            //
            public PreauthPCAccountCreationRequest2_EncPart()
            {
                //set key type and version for encrypted data structure
                Type.Int64=0x17;
                Version=null;
            }

            public void SetDefaults(ulong pcId, byte []passportTicket, byte []sponsorToken)
            {
                AuthTime=(ulong)System.DateTime.UtcNow.ToFileTimeUtc();
                PcId=pcId;
                PassportTicket=passportTicket;
                PassportTicketLen=(ushort)PassportTicket.Length;
                SponsorToken=sponsorToken;
                SponsorTokenLen=(ushort)SponsorToken.Length;
            }

            //Decrypts EncryptedData's Data.Bytes and stores the result in the above fields
            public void Decrypt()
            {
                throw new System.Exception("TODO: implement this.");
            }

            //Encrypts the above fields (packed by calling GetInnerBytes) and stores the result in EncryptedData's Data.Bytes
            public void Encrypt()
            {
                byte []encPartBytes=GetInnerBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncrypt(encPartBytes, EncryptionKey, KdcCrypto.PA_PC_ACCOUNT_CREATION_SALT);
            }

            //Encrypts rawBytes and stores them in EncryptedData's Data.Bytes
            public void Encrypt(byte []rawBytes)
            {
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncrypt(rawBytes, EncryptionKey, KdcCrypto.PA_PC_ACCOUNT_CREATION_SALT);
            }

            public byte[] GetInnerBytes()
            {
                byte []encPartBytes=new byte[8+8+2+2+PassportTicket.Length+SponsorToken.Length];
                System.Array.Copy(System.BitConverter.GetBytes(AuthTime), 0, encPartBytes, 0, 8);
                System.Array.Copy(System.BitConverter.GetBytes(PcId), 0, encPartBytes, 8, 8);
                System.Array.Copy(System.BitConverter.GetBytes(PassportTicketLen), 0, encPartBytes, 16, 2);
                System.Array.Copy(System.BitConverter.GetBytes(SponsorTokenLen), 0, encPartBytes, 18, 2);
                System.Array.Copy(PassportTicket, 0, encPartBytes, 20, PassportTicket.Length);
                System.Array.Copy(SponsorToken, 0, encPartBytes, 20+PassportTicket.Length, SponsorToken.Length);
                return encPartBytes;
            }

            public void SetInnerBytes(byte []data)
            {
                throw new System.Exception("TODO: implement this.");
            }

            public override string ToString()
            {
                string s="";
                s+="PAPCMacReq2Enc AuthTime="+AuthTime+" ("+System.DateTime.FromFileTimeUtc((long)AuthTime)+")";
                s+="\nPAPCMacReq2Enc PcId: "+PcId;
                s+="\nPAPCMacReq2Enc PassportTicketLen: "+PassportTicketLen;
                s+="\nPAPCMacReq2Enc SponsorTokenLen: "+SponsorTokenLen;
                s+="\nPAPCMacReq2Enc PassportTicket: "+PassportTicket.Length+" bytes of data";
                s+="\nPAPCMacReq2Enc SponsorToken: 0x"+ServerTestFramework.Utilities.Hexer.tohex(SponsorToken)+" ("+ServerTestFramework.Utilities.ByteEncoding.Instance.GetString(SponsorToken)+")";
                return s;
            }
        }

        /// <summary> PADATA_PC_ACCOUNT_CREATION(212) Reply.  Response to a PC machine account request.  Note that the preauth number is the same number as the Request. </summary>
        public class PreauthPCAccountCreationReply: EncryptedData, IGetPreauthNumber
        {
            public ulong   MachineId;
            public byte  []MachineKey; //array of length 16

            //Decrypts EncryptedData's Data.Bytes and stores the result in the above fields
            public void Decrypt(byte []key)
            {
                //decrypt
                byte []rawBytes=KdcCrypto.RC4HMACDecrypt(EncryptedBytes.Bytes, key, KdcCrypto.PA_PC_ACCOUNT_CREATION_REP_SALT);

                //parse
                MachineId=System.BitConverter.ToUInt64(rawBytes, 0);
                MachineKey=new byte[rawBytes.Length-8];
                System.Array.Copy(rawBytes, 8, MachineKey, 0, rawBytes.Length-8);
            }

            //Encrypts the above fields and stores the result in EncryptedData's Data.Bytes
            public void Encrypt(byte []key)
            {
                throw new System.Exception("TODO: Implement this.");
            }

            public override string ToString()
            {
                if (MachineKey==null) //not decrypted yet
                {
                    return base.ToString();
                }

                string s="PreauthPCAccountCreationReply:";
                s+="\nPAPCMacRep MachineId: 0x"+MachineId.ToString("X");
                s+="\nPAPCMacRep MachineKey: 0x"+ServerTestFramework.Utilities.Hexer.tohex(MachineKey);
                return s;
            }

            public int GetPreauthNumber()
            {
                return 212;
            }
        }

        /// <summary> PADATA_PASSPORT_AUTHENTICATION(213) Request.  Request to authenicate a passport user.  Note that the preauth number is the same number as the Response. </summary>
        public class PreauthPassportAuthenticationRequest: AsnBytes, IGetPreauthNumber
        {
            public ulong    PCNOnce;            //NOnce for the PC preauth (unrelated to the NOnce in the kerberos request)
            public ushort   PassportTicketLen;  //Length of the passport ticket bytes
            public byte   []PassportTicket;     //Bytes of the passport ticket

            //Decrypts Bytes and stores it in the above fields.  Note that since this isn't encrypted, we really just store the bytes.
            public void Decrypt(byte []key)
            {
                throw new System.Exception("TODO: implement this.");
            }

            //Encrypts the above fields and stores it in Bytes.  Note that since this isn't encrypted, we really just store the bytes.
            public void Encrypt(byte []key)
            {
                //pack this struct into the bytes
                byte []rawBytes=new byte[10+PassportTicket.Length];
                System.Array.Copy(System.BitConverter.GetBytes(PCNOnce), 0, rawBytes, 0, 8);
                System.Array.Copy(System.BitConverter.GetBytes(PassportTicketLen), 0, rawBytes, 8, 2);
                System.Array.Copy(PassportTicket, 0, rawBytes, 10, PassportTicket.Length);

                //encrypt and store it
                Bytes=rawBytes;
            }

            public override string ToString()
            {
                if (PassportTicket==null) //prolly not set yet
                    return base.ToString();

                string s="PreauthPassportAuthenticationRequest:";
                s+="\nPAPPAuthReq PCNOnce: "+PCNOnce;
                s+="\nPAPPAuthReq PassportTicketLen: "+PassportTicketLen;
                s+="\nPAPPAuthReq PassportTicket: "+PassportTicket.Length+" bytes of data";

                return s;
            }

            public int GetPreauthNumber()
            {
                return 213;
            }
        }

        /// <summary> PADATA_PASSPORT_AUTHENTICATION(213) Reply.  Response to a passport authentication request.  Note that the preauth number is the same number as the Request. </summary>
        public class PreauthPassportAuthenticationReply: EncryptedData, IGetPreauthNumber
        {
            ulong  UserId;        //xbox live user id
            byte []GamertagBytes; //array of length 16.  xbox live gamertag

            public string Gamertag
            {
                get { return ServerTestFramework.Utilities.ByteEncoding.Instance.GetString(GamertagBytes).Replace("\0",""); }
            }

            //Decrypts EncryptedData's Data.Bytes and stores the result in the above fields
            public void Decrypt(byte []key)
            {
                //decrypt
                byte []rawBytes=KdcCrypto.RC4HMACDecrypt(EncryptedBytes.Bytes, key, KdcCrypto.PA_PASSPORT_AUTHENTICATION_SALT);

                //parse
                UserId=System.BitConverter.ToUInt64(rawBytes, 0);
                GamertagBytes=new byte[rawBytes.Length-8];
                System.Array.Copy(rawBytes, 8, GamertagBytes, 0, rawBytes.Length-8);
            }

            //Encrypts the above fields and stores the result in EncryptedData's Data.Bytes
            public void Encrypt(byte []key)
            {
                throw new System.Exception("TODO: Implement this.");
            }

            public override string ToString()
            {
                if (GamertagBytes==null) //not decrypted yet
                {
                    return base.ToString();
                }

                string s="PreauthPassportAuthenticationReply:";
                s+="\nPAPPAuthRep UserId: 0x"+UserId.ToString("X");
                s+="\nPAPPAuthRep Gamertag: "+Gamertag;
                return s;
            }

            public int GetPreauthNumber()
            {
                return 213;
            }
        }

        /// <summary> PADATA_ENCRYPTED_PASSPORT_AUTHENTICATION(218) - Encrypted passport ticket authentication.  This us used by the Askdc. </summary>
        public class PreauthEncryptedPassport: EncryptedData, IGetPreauthNumber, IContainsEncryptedBytes
        {
            public ushort PassportTicketLength;
            public byte []PassportTicket;

            //key used for encryption and decryption.
            public byte []EncryptionKey;

            //Encrypts the ticket and sets it to the EncryptedBytes member of the base EncryptedData.
            public void Encrypt()
            {
                //pack this struct into the bytes
                byte []bytes=GetInnerBytes();

                //encrypt it and store
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncrypt(bytes, EncryptionKey, KdcCrypto.PA_PASSPORT_AUTHENTICATION_SALT);
            }

            //Decrypts the Data member of the base EncryptedData and stores it in Timestamp.
            public void Decrypt()
            {
                //decrypt
                byte []bytes=KdcCrypto.RC4HMACDecrypt(EncryptedBytes.Bytes, EncryptionKey, KdcCrypto.PA_PASSPORT_AUTHENTICATION_SALT);

                //set the members from the bytes
                SetInnerBytes(bytes);
            }

            public byte[] GetInnerBytes()
            {
                byte []rawBytes=new byte[2+PassportTicket.Length];
                System.Array.Copy(System.BitConverter.GetBytes(PassportTicketLength), 0, rawBytes, 0, 2);
                System.Array.Copy(PassportTicket, 0, rawBytes, 2, PassportTicket.Length);
                return rawBytes;
            }

            public void SetInnerBytes(byte []data)
            {
                PassportTicketLength=System.BitConverter.ToUInt16(data, 0);

                PassportTicket=new byte[data.Length-2];
                System.Array.Copy(data, 2, PassportTicket, 0, data.Length-2);
            }

            //
            public PreauthEncryptedPassport()
            {
                Type.Int64=0x17; //rc4 hmac
                Version=null; //we don't normally include this field
            }

            public int GetPreauthNumber()
            {
                return 218;
            }

            public override string ToString()
            {
                if (PassportTicket==null) //prolly not set yet
                    return base.ToString();

                string s="PreauthEncryptedPassport:";
                s+="\nPEP Enc PassportTicketLen: "+PassportTicketLength;
                s+="\nPEP Enc PassportTicket: "+PassportTicket.Length+" bytes of data";

                return s;
            }
        };

        /// <summary> PADATA_XBOX_ECHO(205) - Echo response preauth for the askdc. </summary>
        public class PreauthXboxEcho: AsnBytes, IGetPreauthNumber, IContainsEncryptedBytes
        {
            public ulong  Timestamp; //64 bit windows time value
            public uint   Ipv4;      //ipv4 version of the IP from which the request originated
            public byte []Random;    //3 bytes: random values to mix up the final encrypted data
            public byte   Checksum;  //sum of the bytes in the rest of the struct, mod 256

            //Key used to encrypt the data
            public byte []EncryptionKey;

            //Decrypts Bytes and stores the result in the above fields
            public void Decrypt()
            {
                //decrypt
                byte []data=new byte[Bytes.Length];
                System.Array.Copy(Bytes, data, Bytes.Length);

                try
                {
                    AuthClientBase.XcCrypt2(AuthClientBase.XC_SERVICE_AES256_CIPHER, AuthClientBase.XC_SERVICE_DECRYPT,
                        EncryptionKey, (uint)EncryptionKey.Length,
                        new byte[16], 16,
                        data, (uint)data.Length,
                        new byte[0], 0);
                }
                finally
                {
                    AuthClientBase.SpewKerbclientDebug();
                }

                //map
                SetInnerBytes(data);
            }

            //Encrypts the above fields and stores the result in Bytes
            public void Encrypt()
            {
                byte []data=GetInnerBytes();
                try
                {
                    AuthClientBase.XcCrypt2(AuthClientBase.XC_SERVICE_AES256_CIPHER, AuthClientBase.XC_SERVICE_ENCRYPT,
                        EncryptionKey, (uint)EncryptionKey.Length,
                        new byte[16], 16,
                        data, (uint)data.Length,
                        new byte[0], 0);
                }
                finally
                {
                    AuthClientBase.SpewKerbclientDebug();
                }

                Bytes=data;
            }

            public byte[] GetInnerBytes()
            {
                byte []data=new byte[16];

                System.Array.Copy(System.BitConverter.GetBytes(Timestamp), 0, data, 0, 8);
                System.Array.Copy(System.BitConverter.GetBytes(Ipv4), 0, data, 8, 4);
                System.Array.Copy(Random, 0, data, 12, 3);
                data[15]=Checksum;

                return data;
            }

            public void SetInnerBytes(byte []data)
            {
                Timestamp=System.BitConverter.ToUInt64(data, 0);
                Ipv4=System.BitConverter.ToUInt32(data, 8);
                Random=new byte[3];
                System.Array.Copy(data, 12, Random, 0, 3);
                Checksum=data[15];
            }

            public override string ToString()
            {
                if (Random==null) //prolly not decrypted yet
                    return base.ToString();
                else
                    return "PreauthXboxEcho: Timestamp="+Timestamp+"("+System.DateTime.FromFileTimeUtc((long)Timestamp)+") Ipv4="+Ipv4+" Random=0x"+ServerTestFramework.Utilities.Hexer.tohex(Random)+" Checksum="+Checksum;
            }

            public int GetPreauthNumber()
            {
                return 205;
            }
        };

        /// <summary> PADATA_XBOX_SERVICE_REQUEST2(201) - Xbox1 service request. </summary>
        public class PreauthXboxServiceRequest1: EncryptedData, IGetPreauthNumber, IContainsEncryptedBytes
        {
            public ushort           RequestVersion;            //normally 1
            public ushort           RequestSize;               //size of this struct, normally 108
            public ushort           ClientVersionMajor;
            public ushort           ClientVersionMinor;
            public ushort           ClientVersionBuild;
            public ushort           ClientVersionQFE;
            public uint             TitleID;                   //upper 16 bits is publisher ID portion
            public uint             TitleVersion;
            public uint             TitleRegion;
            public ulong          []UserIDs;                   //should be an array of length 4, with 0's for unused entries.
            public uint             NumServices;               //total number of services requested
            public uint           []DwordServiceIDs;           //should be an array of length 12, with 0's for unused entries.

            //Key an nonce used to encrypt the data
            public byte []EncryptionKey;
            public uint EncryptionNOnce;

            //
            public PreauthXboxServiceRequest1()
            {
                //set key type and version for encrypted data structure
                Type.Int64=0x17;
                Version=null;
            }

            //Decrypts EncryptedData's Data.Bytes and stores the result in the above fields
            public void Decrypt()
            {
                throw new System.Exception("TODO: implement this.");
            }

            //Encrypts the above fields and stores the result in EncryptedData's Data.Bytes
            public void Encrypt()
            {
                byte []rawBytes=GetInnerBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncryptUsingNonce(rawBytes, EncryptionKey, EncryptionNOnce, KdcCrypto.PA_XBOX_SERVICE_REQUEST_SALT);
            }

            public byte[] GetInnerBytes()
            {
                byte []rawBytes=new byte[108];
                System.Array.Copy(System.BitConverter.GetBytes(RequestVersion), 0, rawBytes, 0, 2);
                System.Array.Copy(System.BitConverter.GetBytes(RequestSize), 0, rawBytes, 2, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionMajor), 0, rawBytes, 4, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionMinor), 0, rawBytes, 6, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionBuild), 0, rawBytes, 8, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionQFE), 0, rawBytes, 10, 2);
                System.Array.Copy(System.BitConverter.GetBytes(TitleID), 0, rawBytes, 12, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleVersion), 0, rawBytes, 16, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleRegion), 0, rawBytes, 20, 4);
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(UserIDs[i]), 0, rawBytes, 24+i*8, 8);
                }
                System.Array.Copy(System.BitConverter.GetBytes(NumServices), 0, rawBytes, 56, 4);
                for (int i=0; i<12; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(DwordServiceIDs[i]), 0, rawBytes, 60+i*4, 4);
                }
                return rawBytes;
            }

            public void SetInnerBytes(byte []data)
            {
                throw new System.Exception("TODO: implement this.");
            }

            public override string ToString()
            {
                if (UserIDs==null) //prolly not decrypted yet
                    return base.ToString();

                string s="PreauthXboxServiceRequest1:";
                s+="\nPAXboxSR1 RequestVersion: "+RequestVersion;
                s+="\nPAXboxSR1 RequestSize: "+RequestSize;
                s+="\nPAXboxSR1 ClientVersionMajor: "+ClientVersionMajor;
                s+="\nPAXboxSR1 ClientVersionMinor: "+ClientVersionMinor;
                s+="\nPAXboxSR1 ClientVersionBuild: "+ClientVersionBuild;
                s+="\nPAXboxSR1 ClientVersionQFE: "+ClientVersionQFE;
                s+="\nPAXboxSR1 TitleID: "+TitleID+" (0x"+string.Format("{0:X8}",TitleID)+")";
                s+="\nPAXboxSR1 TitleVersion: "+TitleVersion;
                s+="\nPAXboxSR1 TitleRegion: "+TitleRegion;
                s+="\nPAXboxSR1 UserIDs: ";
                for (int i=0; i<4; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=string.Format("0x{0:X16}", UserIDs[i]);
                }
                s+="\nPAXboxSR1 NumServices: "+NumServices;
                s+="\nPAXboxSR1 DwordServiceIDs: ";
                for (int i=0; i<12; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=DwordServiceIDs[i];
                }

                return s;
            }

            public int GetPreauthNumber()
            {
                return 201;
            }
        };

        /// <summary> PADATA_XBOX_SERVICE_REQUEST2(201) - Xbox1 service request that supports more services. </summary>
        public class PreauthXboxServiceRequest2: EncryptedData, IGetPreauthNumber, IContainsEncryptedBytes
        {
            public ushort           RequestVersion;            //normally 2
            public ushort           RequestSize;               //size of this struct, normally 108
            public ushort           ClientVersionMajor;
            public ushort           ClientVersionMinor;
            public ushort           ClientVersionBuild;
            public ushort           ClientVersionQFE;
            public uint             TitleID;                   //upper 16 bits is publisher ID portion
            public uint             TitleVersion;
            public uint             TitleRegion;
            public ulong          []UserIDs;                   //should be an array of length 4, with 0's for unused entries.
            public uint             NumServices;               //total number of services requested
            public byte           []ByteServiceIDs;            //should be an array of length 12, with 0's for unused entries.
            public uint           []Reserved0;                 //should be 5 dwords padding.  used to make this length match v1
            public uint           []DwordServiceIDs;           //should be an array of length 4, with 0's for unused entries.

            //Key an nonce used to encrypt the data
            public byte []EncryptionKey;
            public uint EncryptionNOnce;

            //
            public PreauthXboxServiceRequest2()
            {
                //set key type and version for encrypted data structure
                Type.Int64=0x17;
                Version=null;
            }

            //Decrypts EncryptedData's Data.Bytes and stores the result in the above fields
            public void Decrypt()
            {
                throw new System.Exception("TODO: implement this.");
            }

            //Encrypts the above fields and stores the result in EncryptedData's Data.Bytes
            public void Encrypt()
            {
                byte []rawBytes=GetInnerBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncryptUsingNonce(rawBytes, EncryptionKey, EncryptionNOnce, KdcCrypto.PA_XBOX_SERVICE_REQUEST_SALT);
            }

            public byte[] GetInnerBytes()
            {
                byte []rawBytes=new byte[108];
                System.Array.Copy(System.BitConverter.GetBytes(RequestVersion), 0, rawBytes, 0, 2);
                System.Array.Copy(System.BitConverter.GetBytes(RequestSize), 0, rawBytes, 2, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionMajor), 0, rawBytes, 4, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionMinor), 0, rawBytes, 6, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionBuild), 0, rawBytes, 8, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionQFE), 0, rawBytes, 10, 2);
                System.Array.Copy(System.BitConverter.GetBytes(TitleID), 0, rawBytes, 12, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleVersion), 0, rawBytes, 16, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleRegion), 0, rawBytes, 20, 4);
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(UserIDs[i]), 0, rawBytes, 24+i*8, 8);
                }
                System.Array.Copy(System.BitConverter.GetBytes(NumServices), 0, rawBytes, 56, 4);
                for (int i=0; i<12; ++i)
                {
                    rawBytes[60+i]=ByteServiceIDs[i];
                }
                for (int i=0; i<5; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(Reserved0[i]), 0, rawBytes, 72+i*4, 4);
                }
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(DwordServiceIDs[i]), 0, rawBytes, 92+i*4, 4);
                }
                return rawBytes;
            }

            public void SetInnerBytes(byte []data)
            {
                throw new System.Exception("TODO: implement this.");
            }

            public override string ToString()
            {
                if (UserIDs==null) //prolly not decrypted yet
                    return base.ToString();

                string s="PreauthXboxServiceRequest2:";
                s+="\nPAXboxSR2 RequestVersion: "+RequestVersion;
                s+="\nPAXboxSR2 RequestSize: "+RequestSize;
                s+="\nPAXboxSR2 ClientVersionMajor: "+ClientVersionMajor;
                s+="\nPAXboxSR2 ClientVersionMinor: "+ClientVersionMinor;
                s+="\nPAXboxSR2 ClientVersionBuild: "+ClientVersionBuild;
                s+="\nPAXboxSR2 ClientVersionQFE: "+ClientVersionQFE;
                s+="\nPAXboxSR2 TitleID: "+TitleID+" (0x"+string.Format("{0:X8}",TitleID)+")";
                s+="\nPAXboxSR2 TitleVersion: "+TitleVersion;
                s+="\nPAXboxSR2 TitleRegion: "+TitleRegion;
                s+="\nPAXboxSR2 UserIDs: ";
                for (int i=0; i<4; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=string.Format("0x{0:X16}", UserIDs[i]);
                }
                s+="\nPAXboxSR2 NumServices: "+NumServices;
                s+="\nPAXboxSR2 ByteServiceIDs: ";
                for (int i=0; i<12; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=ByteServiceIDs[i];
                }
                s+="\nPAXboxSR2 Reserved0: ";
                for (int i=0; i<5; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=Reserved0[i];
                }
                s+="\nPAXboxSR2 DwordServiceIDs: ";
                for (int i=0; i<4; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=DwordServiceIDs[i];
                }

                return s;
            }

            public int GetPreauthNumber()
            {
                return 201;
            }
        };

        /// <summary> Access to fields common to all of the different xenon service request preauths.  This is purely to make validation simpler. </summary>
        public abstract class PreauthXenonServiceRequestBase: EncryptedData, IGetPreauthNumber, IContainsEncryptedBytes
        {
            //common fields
            public ushort           RequestVersion;            //normally 4 for preauth 210 and 5 for preauth 214

            public ushort           ClientVersionMajor;
            public ushort           ClientVersionMinor;
            public ushort           ClientVersionBuild;
            public ushort           ClientVersionQFE;
            public uint             FlashVersion;              //format is 0xMmbbbbqq, where M=major m=minor bbbb=build qq=qfe
            public uint             TitleID;                   //upper 16 bits is publisher ID portion
            public uint             TitleVersion;
            public uint             TitleRegion;
            public uint             ConsoleRegion;
            public uint             MediaID;
            public ushort           LanguageID;
            public ushort           AutoDiscoverServices;      //normally either 0 or 1
            public ulong          []UserIDs;                   //should be an array of length 4, with 0's for unused entries.

            public uint           []DwordServiceIDs;           //should be an array of length 4, with 0's for unused entries

            //Key an nonce used to encrypt the data
            public byte []EncryptionKey;
            public uint EncryptionNOnce;

            //required inherited interfaces
            public abstract int GetPreauthNumber();
            public abstract void Decrypt();
            public abstract void Encrypt();
            public abstract byte[] GetInnerBytes();
            public abstract void SetInnerBytes(byte []data);

            //manipulate byte services for the request
            public abstract byte[] GetRequestedByteServices();
            public abstract void SetRequestedByteServices(byte []services);
        };

        /// <summary> PADATA_XENON_SERVICE_REQUEST2(210) - Original Xbox360/PC service request. </summary>
        public class PreauthXenonServiceRequest2: PreauthXenonServiceRequestBase
        {
            public ushort           RequestSize;               //size of this struct, normally 124
            public ushort           NumByteServices;           //number of used entries in ByteServiceIDs
            public ushort           NumDwordServices;          //number of used entries in DwordServiceIDs
            public byte           []ByteServiceIDs;            //should be an array of length 32, with 0's for unused entries.

            //manipulate byte services for the request
            public override byte[] GetRequestedByteServices()
            {
                return ByteServiceIDs;
            }

            public override void SetRequestedByteServices(byte []services)
            {
                ByteServiceIDs=(byte[])services.Clone();
            }

            //
            public PreauthXenonServiceRequest2()
            {
                //set key type and version for encrypted data structure
                Type.Int64=0x17;
                Version=null;
            }

            //Decrypts EncryptedData's Data.Bytes and stores the result in the above fields
            public override void Decrypt()
            {
                byte []rawBytes=KdcCrypto.RC4HMACDecryptUsingNonce(EncryptedBytes.Bytes, EncryptionKey, EncryptionNOnce, KdcCrypto.PA_XBOX_SERVICE_REQUEST_SALT);
                SetInnerBytes(rawBytes);
            }

            //Encrypts the above fields and stores the result in EncryptedData's Data.Bytes
            public override void Encrypt()
            {
                byte []rawBytes=GetInnerBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncryptUsingNonce(rawBytes, EncryptionKey, EncryptionNOnce, KdcCrypto.PA_XBOX_SERVICE_REQUEST_SALT);
            }

            public override byte[] GetInnerBytes()
            {
                byte []rawBytes=new byte[124];
                System.Array.Copy(System.BitConverter.GetBytes(RequestVersion), 0, rawBytes, 0, 2);
                System.Array.Copy(System.BitConverter.GetBytes(RequestSize), 0, rawBytes, 2, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionMajor), 0, rawBytes, 4, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionMinor), 0, rawBytes, 6, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionBuild), 0, rawBytes, 8, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionQFE), 0, rawBytes, 10, 2);
                System.Array.Copy(System.BitConverter.GetBytes(FlashVersion), 0, rawBytes, 12, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleID), 0, rawBytes, 16, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleVersion), 0, rawBytes, 20, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleRegion), 0, rawBytes, 24, 4);
                System.Array.Copy(System.BitConverter.GetBytes(ConsoleRegion), 0, rawBytes, 28, 4);
                System.Array.Copy(System.BitConverter.GetBytes(MediaID), 0, rawBytes, 32, 4);
                System.Array.Copy(System.BitConverter.GetBytes(LanguageID), 0, rawBytes, 36, 2);
                System.Array.Copy(System.BitConverter.GetBytes(AutoDiscoverServices), 0, rawBytes, 38, 2);
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(UserIDs[i]), 0, rawBytes, 40+i*8, 8);
                }
                System.Array.Copy(System.BitConverter.GetBytes(NumByteServices), 0, rawBytes, 72, 2);
                System.Array.Copy(System.BitConverter.GetBytes(NumDwordServices), 0, rawBytes, 74, 2);
                for (int i=0; i<32; ++i)
                {
                    rawBytes[76+i]=ByteServiceIDs[i];
                }
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(DwordServiceIDs[i]), 0, rawBytes, 108+i*4, 4);
                }

                return rawBytes;
            }

            public override void SetInnerBytes(byte []data)
            {
                RequestVersion=System.BitConverter.ToUInt16(data, 0);
                RequestSize=System.BitConverter.ToUInt16(data, 2);
                ClientVersionMajor=System.BitConverter.ToUInt16(data, 4);
                ClientVersionMinor=System.BitConverter.ToUInt16(data, 6);
                ClientVersionBuild=System.BitConverter.ToUInt16(data, 8);
                ClientVersionQFE=System.BitConverter.ToUInt16(data, 10);
                FlashVersion=System.BitConverter.ToUInt32(data, 12);
                TitleID=System.BitConverter.ToUInt32(data, 16);
                TitleVersion=System.BitConverter.ToUInt32(data, 20);
                TitleRegion=System.BitConverter.ToUInt32(data, 24);
                ConsoleRegion=System.BitConverter.ToUInt32(data, 28);
                MediaID=System.BitConverter.ToUInt32(data, 32);
                LanguageID=System.BitConverter.ToUInt16(data, 36);
                AutoDiscoverServices=System.BitConverter.ToUInt16(data, 38);
                for (int i=0; i<4; ++i)
                {
                    UserIDs[i]=System.BitConverter.ToUInt64(data, 40+i*8);
                }
                NumByteServices=System.BitConverter.ToUInt16(data, 72);
                NumDwordServices=System.BitConverter.ToUInt16(data, 74);
                for (int i=0; i<32; ++i)
                {
                    ByteServiceIDs[i]=data[76+i];
                }
                for (int i=0; i<4; ++i)
                {
                    DwordServiceIDs[i]=System.BitConverter.ToUInt32(data, 108+i*4);
                }
            }

            public override string ToString()
            {
                if (UserIDs==null) //prolly not decrypted yet
                    return base.ToString();

                string s="PreauthXenonServiceRequest2:";
                s+="\nPAXenonSR2 Version: "+RequestVersion;
                s+="\nPAXenonSR2 RequestSize: "+RequestSize;
                s+="\nPAXenonSR2 ClientVersionMajor: "+ClientVersionMajor;
                s+="\nPAXenonSR2 ClientVersionMinor: "+ClientVersionMinor;
                s+="\nPAXenonSR2 ClientVersionBuild: "+ClientVersionBuild;
                s+="\nPAXenonSR2 ClientVersionQFE: "+ClientVersionQFE;
                s+="\nPAXenonSR2 FlashVersion: "+FlashVersion+" ("+((FlashVersion&0xf0000000)>>28)+"."+((FlashVersion&0x0f000000)>>24)+"."+((FlashVersion&0x00ffff00)>>8)+"."+(FlashVersion&0x000000ff)+")";
                s+="\nPAXenonSR2 TitleID: "+TitleID+" (0x"+string.Format("{0:X8}",TitleID)+")";
                s+="\nPAXenonSR2 TitleVersion: "+TitleVersion;
                s+="\nPAXenonSR2 TitleRegion: "+TitleRegion;
                s+="\nPAXenonSR2 ConsoleRegion: "+ConsoleRegion;
                s+="\nPAXenonSR2 MediaID: "+MediaID;
                s+="\nPAXenonSR2 LanguageID: "+LanguageID;
                s+="\nPAXenonSR2 AutoDiscoverServices: "+AutoDiscoverServices;
                s+="\nPAXenonSR2 UserIDs: ";
                for (int i=0; i<4; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=string.Format("0x{0:X16}", UserIDs[i]);
                }
                s+="\nPAXenonSR2 NumByteServices: "+NumByteServices;
                s+="\nPAXenonSR2 NumDwordServices: "+NumDwordServices;
                s+="\nPAXenonSR2 ByteServiceIDs: ";
                for (int i=0; i<32; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=ByteServiceIDs[i];
                }
                s+="\nPAXenonSR2 DwordServiceIDs: ";
                for (int i=0; i<4; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=DwordServiceIDs[i];
                }

                return s;
            }

            public override int GetPreauthNumber()
            {
                return 210;
            }
        };

        /// <summary> PADATA_XENON_SERVICE_REQUEST3(214) - Updated Xbox360/PC service request that supports 128 services. </summary>
        public class PreauthXenonServiceRequest3: PreauthXenonServiceRequestBase
        {
            public byte           []ByteServiceBits;           //should be an array of length 16, 1 bit per service
            public uint           []ReservedForUserPinsLater;  //should be an array of length 4, zero'd out
            public ulong            FlowToken;

            //manipulate byte services for the request
            public override byte[] GetRequestedByteServices()
            {
                System.Collections.Generic.List<byte> services=new System.Collections.Generic.List<byte>();
                for (byte b=0; b<128; ++b)
                {
                    if (GetByteServiceBit(b))
                    {
                        services.Add(b);
                    }
                }

                return services.ToArray();
            }

            public override void SetRequestedByteServices(byte []services)
            {
                ByteServiceBits=new byte[16];
                foreach (byte b in services)
                {
                    SetByteServiceBit(b, true);
                }
            }

            public bool GetByteServiceBit(int service)
            {
                if (service>=128)
                {
                    throw new System.Exception("XenonServiceRequest3 can only represent byte services in the range of 0-127");
                }

                //TODO: is this little endian or big endian?
                int byt=service/8;
                int bit=service%8;

                return 0!=(ByteServiceBits[byt]&(1<<bit));
            }

            public void SetByteServiceBit(int service, bool value)
            {
                if (service>=128)
                {
                    throw new System.Exception("XenonServiceRequest3 can only represent byte services in the range of 0-127");
                }

                //TODO: is this little endian or big endian?
                int byt=service/8;
                int bit=service%8;

                if (value)
                {
                    ByteServiceBits[byt]|=(byte)(1<<bit);
                }
                else
                {
                    ByteServiceBits[byt]&=(byte)~(1<<bit);
                }
            }

            //
            public PreauthXenonServiceRequest3()
            {
                //set key type and version for encrypted data structure
                Type.Int64=0x17;
                Version=null;
            }

            //Decrypts EncryptedData's Data.Bytes and stores the result in the above fields
            public override void Decrypt()
            {
                byte []rawBytes=KdcCrypto.RC4HMACDecryptUsingNonce(EncryptedBytes.Bytes, EncryptionKey, EncryptionNOnce, KdcCrypto.PA_XBOX_SERVICE_REQUEST_SALT);
                SetInnerBytes(rawBytes);
            }

            //Encrypts the above fields and stores the result in EncryptedData's Data.Bytes
            public override void Encrypt()
            {
                byte []rawBytes=GetInnerBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncryptUsingNonce(rawBytes, EncryptionKey, EncryptionNOnce, KdcCrypto.PA_XBOX_SERVICE_REQUEST_SALT);
            }

            public override byte[] GetInnerBytes()
            {
                byte []rawBytes=new byte[126];
                System.Array.Copy(System.BitConverter.GetBytes(RequestVersion), 0, rawBytes, 0, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionMajor), 0, rawBytes, 2, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionMinor), 0, rawBytes, 4, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionBuild), 0, rawBytes, 6, 2);
                System.Array.Copy(System.BitConverter.GetBytes(ClientVersionQFE), 0, rawBytes, 8, 2);
                System.Array.Copy(System.BitConverter.GetBytes(FlashVersion), 0, rawBytes, 10, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleID), 0, rawBytes, 14, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleVersion), 0, rawBytes, 18, 4);
                System.Array.Copy(System.BitConverter.GetBytes(TitleRegion), 0, rawBytes, 22, 4);
                System.Array.Copy(System.BitConverter.GetBytes(ConsoleRegion), 0, rawBytes, 26, 4);
                System.Array.Copy(System.BitConverter.GetBytes(MediaID), 0, rawBytes, 30, 4);
                System.Array.Copy(System.BitConverter.GetBytes(LanguageID), 0, rawBytes, 34, 2);
                System.Array.Copy(System.BitConverter.GetBytes(AutoDiscoverServices), 0, rawBytes, 36, 2);
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(UserIDs[i]), 0, rawBytes, 38+i*8, 8);
                }
                System.Array.Copy(ByteServiceBits, 0, rawBytes, 70, 16);
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(DwordServiceIDs[i]), 0, rawBytes, 86+i*4, 4);
                }
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(ReservedForUserPinsLater[i]), 0, rawBytes, 102+i*4, 4);
                }
                System.Array.Copy(System.BitConverter.GetBytes(FlowToken), 0, rawBytes, 118, 8);

                return rawBytes;
            }

            public override void SetInnerBytes(byte []data)
            {
                RequestVersion=System.BitConverter.ToUInt16(data, 0);
                ClientVersionMajor=System.BitConverter.ToUInt16(data, 2);
                ClientVersionMinor=System.BitConverter.ToUInt16(data, 4);
                ClientVersionBuild=System.BitConverter.ToUInt16(data, 6);
                ClientVersionQFE=System.BitConverter.ToUInt16(data, 8);
                FlashVersion=System.BitConverter.ToUInt32(data, 10);
                TitleID=System.BitConverter.ToUInt32(data, 14);
                TitleVersion=System.BitConverter.ToUInt32(data, 18);
                TitleRegion=System.BitConverter.ToUInt32(data, 22);
                ConsoleRegion=System.BitConverter.ToUInt32(data, 26);
                MediaID=System.BitConverter.ToUInt32(data, 30);
                LanguageID=System.BitConverter.ToUInt16(data, 34);
                AutoDiscoverServices=System.BitConverter.ToUInt16(data, 36);
                for (int i=0; i<4; ++i)
                {
                    UserIDs[i]=System.BitConverter.ToUInt64(data, 38+i*8);
                }
                System.Array.Copy(data, 70, ByteServiceBits, 0, 16);
                for (int i=0; i<4; ++i)
                {
                    DwordServiceIDs[i]=System.BitConverter.ToUInt32(data, 86+i*4);
                }
                for (int i=0; i<4; ++i)
                {
                    ReservedForUserPinsLater[i]=System.BitConverter.ToUInt32(data, 102+i*4);
                }
                FlowToken=System.BitConverter.ToUInt64(data, 118);
            }

            public override string ToString()
            {
                if (UserIDs==null) //prolly not decrypted yet
                    return base.ToString();

                string s="PreauthXenonServiceRequest3:";
                s+="\nPAXenonSR3 Version: "+RequestVersion;
                s+="\nPAXenonSR3 ClientVersionMajor: "+ClientVersionMajor;
                s+="\nPAXenonSR3 ClientVersionMinor: "+ClientVersionMinor;
                s+="\nPAXenonSR3 ClientVersionBuild: "+ClientVersionBuild;
                s+="\nPAXenonSR3 ClientVersionQFE: "+ClientVersionQFE;
                s+="\nPAXenonSR3 FlashVersion: "+FlashVersion+" ("+((FlashVersion&0xf0000000)>>28)+"."+((FlashVersion&0x0f000000)>>24)+"."+((FlashVersion&0x00ffff00)>>8)+"."+(FlashVersion&0x000000ff)+")";
                s+="\nPAXenonSR3 TitleID: "+TitleID+" (0x"+string.Format("{0:X8}",TitleID)+")";
                s+="\nPAXenonSR3 TitleVersion: "+TitleVersion;
                s+="\nPAXenonSR3 TitleRegion: "+TitleRegion;
                s+="\nPAXenonSR3 ConsoleRegion: "+ConsoleRegion;
                s+="\nPAXenonSR3 MediaID: "+MediaID;
                s+="\nPAXenonSR3 LanguageID: "+LanguageID;
                s+="\nPAXenonSR3 AutoDiscoverServices: "+AutoDiscoverServices;
                s+="\nPAXenonSR3 UserIDs: ";
                for (int i=0; i<4; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=string.Format("0x{0:X16}", UserIDs[i]);
                }
                s+="\nPAXenonSR3 ByteServiceIDs: ";
                bool isFirstAddedEntry=false;
                for (int i=0; i<128; ++i)
                {
                    if (GetByteServiceBit(i))
                    {
                        if (isFirstAddedEntry) s+=", ";
                        isFirstAddedEntry=true;
                        s+=i;
                    }
                }
                s+="\nPAXenonSR3 DwordServiceIDs: ";
                for (int i=0; i<4; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=DwordServiceIDs[i];
                }
                s+="\nPAXenonSR3 Reserved(for UserPin later): ";
                for (int i=0; i<4; ++i)
                {
                    if (i>=1) s+=", ";
                    s+=ReservedForUserPinsLater[i];
                }
                s+="\nPAXenonSR3 FlowToken: "+string.Format("0x{0:X}", FlowToken);

                return s;
            }

            public override int GetPreauthNumber()
            {
                return 214;
            }
        };

        /// <summary> PADATA_XBOX_SERVICE_ADDRESS(202) - Site and service information returned by xkdc for xbox1.  This is a dummy base class used to create the correct derived class based on the contents. </summary>
        public class PreauthXboxServiceAddress: AsnBytes, IGetPreauthNumber
        {
            private uint internalDecryptedNumServices=0;
            private byte []internalDecryptedBytes;

            //The data in the struct is held inside of an EncryptedData structure
            public Kerberos.EncryptedData DataContainer;

            //Creates either PreauthXboxServiceAddress1 or PreauthXboxServiceAddress2
            public PreauthXboxServiceAddress DecryptAndCreateSpecific(byte []key, uint nonce)
            {
                //Decrypt and extract the number of services contained
                Decrypt(key, nonce);

                //now create the appropriate type
                PreauthXboxServiceAddress addy;
                if (internalDecryptedNumServices<=12) //v1
                {
                    addy=new PreauthXboxServiceAddress1();
                }
                else //v2
                {
                    addy=new PreauthXboxServiceAddress2();
                }

                addy.Bytes=Bytes;
                addy.SetFieldsFromBytes(internalDecryptedBytes);
                return addy;
            }

            //Decrypts Bytes using a key and a specific nonce as part of the salt, and creates the specific type to return.
            public void Decrypt(byte []key, uint nonce)
            {
                //the first part is not encrypted, it is an ASN EncryptedData.  Pull that out.
                long bytesUsed;
                AsnValueBase asnValues=Compound.AsnValueParser.Parse(Bytes, 0, Bytes.Length, out bytesUsed);
                DataContainer=Kerberos.EncryptedData.CreateFromAsn((Compound.TagLengthValue)asnValues);

                if (DataContainer.EncryptedBytes.Bytes.Length!=224+KdcCrypto.HmacCryptoOverhead)
                {
                    throw new KerberosAsnException("Unable to decrypt PreauthXboxServiceAddress: Expected "+(224+KdcCrypto.HmacCryptoOverhead)+" bytes of encrypted data but there are "+DataContainer.EncryptedBytes.Bytes.Length);
                }

                //decrypt the encrypted bytes
                internalDecryptedBytes=KdcCrypto.RC4HMACDecryptUsingNonce(DataContainer.EncryptedBytes.Bytes, key, nonce, KdcCrypto.PA_XBOX_SERVICE_ADDRESS_SALT);
                SetFieldsFromBytes(internalDecryptedBytes);
            }

            public virtual void SetFieldsFromBytes(byte []data)
            {
                internalDecryptedNumServices=System.BitConverter.ToUInt32(data, 76);
            }

            //returns whether the encrypted data has been properly decrypted and set
            public virtual bool IsValid()
            {
                return false;
            }

            public int GetPreauthNumber()
            {
                return 202;
            }
        }

        /// <summary> PADATA_XBOX_SERVICE_ADDRESS(202) - Site and service information.  This is returned by xkdc for xbox1. </summary>
        public class PreauthXboxServiceAddress1: PreauthXboxServiceAddress
        {
            //Unencrypted data below.  The asn encrypted data container is stored in Bytes.
            public uint     Hr;                    //overall hresult for the request
            public uint   []HrUser;                //array of 4 hresults, one for each user
            public uint   []UserFlags;             //array of 4 dword flags, one for each user
            public uint     BwLimit;               //bandwidth throttling mechanism that's not currently used
            public uint   []Reserved0;             //array of 8 dwords
            public uint     SiteIP;                //packed IP address of the site
            public uint     NumServices;           //number of actual services returned
            public XboxServiceResult           []DwordServiceResult; //array of 12 results

            public struct XboxServiceResult
            {
                public uint   ServiceID;
                public uint   Hr;
                public ushort ServicePort;
                public ushort Reserved0;

                public static XboxServiceResult FromBytes(byte []bytes, int offset)
                {
                    XboxServiceResult me=new XboxServiceResult();
                    me.ServiceID=System.BitConverter.ToUInt32(bytes, offset);
                    me.Hr=System.BitConverter.ToUInt32(bytes, offset+4);
                    me.ServicePort=System.BitConverter.ToUInt16(bytes, offset+8);
                    me.Reserved0=System.BitConverter.ToUInt16(bytes, offset+10);
                    return me;
                }
            };

            //convenient way to get the IP as a string
            public string GetSiteIPString()
            {
                return ""+(SiteIP&0xff)+"."+((SiteIP&(0xff00))>>8)+"."+((SiteIP&(0xff0000))>>16)+"."+((SiteIP&(0xff000000))>>24);
            }

            //Stores a blob of bytes into the above fields.
            public override void SetFieldsFromBytes(byte []data)
            {
                Hr=System.BitConverter.ToUInt32(data, 0);
                HrUser=new uint[4];
                for (int i=0; i<4; ++i)
                    HrUser[i]=System.BitConverter.ToUInt32(data, 4+i*4);
                UserFlags=new uint[4];
                for (int i=0; i<4; ++i)
                    UserFlags[i]=System.BitConverter.ToUInt32(data, 20+i*4);
                BwLimit=System.BitConverter.ToUInt32(data, 36);
                Reserved0=new uint[8];
                for (int i=0; i<8; ++i)
                    Reserved0[i]=System.BitConverter.ToUInt32(data, 40+i*4);
                SiteIP=System.BitConverter.ToUInt32(data, 72);
                NumServices=System.BitConverter.ToUInt32(data, 76);
                DwordServiceResult=new XboxServiceResult[12];
                for (int i=0; i<12; ++i)
                    DwordServiceResult[i]=XboxServiceResult.FromBytes(data, 80+i*12);
            }

            //sets relevent fields into the generic xkdc output
            public void SetIntoGenericXkdcOutput(XkdcGenericReplyOutput xkdcOutput)
            {
                xkdcOutput.Hr=Hr;
                xkdcOutput.HrUser=HrUser;
                xkdcOutput.UserFlags=UserFlags;
                xkdcOutput.SiteIP=GetSiteIPString();
                xkdcOutput.UserPrivileges=new uint[12]; //xbox1 doesn't have privileges

                System.Collections.Generic.List<XkdcGenericReplyOutput.ServiceResult> resultsList=new System.Collections.Generic.List<XkdcGenericReplyOutput.ServiceResult>();
                if (DwordServiceResult!=null)
                {
                    for (int i=0; i<DwordServiceResult.Length; ++i)
                    {
                        if (DwordServiceResult[i].ServiceID!=0 || DwordServiceResult[i].Hr!=0 || DwordServiceResult[i].ServicePort!=0)
                        {
                            XkdcGenericReplyOutput.ServiceResult r=new XkdcGenericReplyOutput.ServiceResult();
                            r.Service=DwordServiceResult[i].ServiceID;
                            r.Hr=DwordServiceResult[i].Hr;
                            r.Port=DwordServiceResult[i].ServicePort;
                            resultsList.Add(r);
                        }
                    }
                }
                xkdcOutput.ServiceResults=resultsList.ToArray();
                xkdcOutput.UserBanExpireTime=new ulong[4]; //xbox1 doesn't have ban expiration times
            }

            //returns whether the encrypted data has been properly decrypted and set
            public override bool IsValid()
            {
                return HrUser!=null;
            }

            //
            public override string ToString()
            {
                if (!IsValid())
                    return base.ToString();
                else
                {
                    string s="PreauthXboxServiceAddress1:";
                    s+="\nPAXboxSA1 Hr: 0x"+Hr.ToString("X");
                    s+="\nPAXboxSA1 HrUser: [0]=0x"+HrUser[0].ToString("X")+"  [1]=0x"+HrUser[1].ToString("X")+"  [2]=0x"+HrUser[2].ToString("X")+"  [3]=0x"+HrUser[3].ToString("X");
                    s+="\nPAXboxSA1 UserFlags: [0]=0x"+UserFlags[0].ToString("X")+"  [1]=0x"+UserFlags[1].ToString("X")+"  [2]=0x"+UserFlags[2].ToString("X")+"  [3]=0x"+UserFlags[3].ToString("X");
                    s+="\nPAXboxSA1 BwLimit: "+BwLimit;
                    s+="\nPAXboxSA1 SiteIP: "+GetSiteIPString();
                    s+="\nPAXboxSA1 NumServices: "+NumServices;
                    s+="\nPAXboxSA1 DwordServiceResult: ";
                    bool firstDsr=true;
                    for (int dsr=0; dsr<4; ++dsr)
                    {
                        if (DwordServiceResult[dsr].ServiceID!=0 || DwordServiceResult[dsr].Hr!=0 || DwordServiceResult[dsr].ServicePort!=0 || DwordServiceResult[dsr].Reserved0!=0)
                        {
                            if (!firstDsr) s+=", ";
                            firstDsr=false;
                            s+="(Service="+DwordServiceResult[dsr].ServiceID+" Hr=0x"+DwordServiceResult[dsr].Hr.ToString("X")+" Port="+DwordServiceResult[dsr].ServicePort+" Reserved="+DwordServiceResult[dsr].Reserved0+")";
                        }
                    }
                    return s;
                }
            }
        };

        /// <summary> PADATA_XBOX_SERVICE_ADDRESS(202) - Site and service information.  This is returned by xkdc for xbox1. </summary>
        public class PreauthXboxServiceAddress2: PreauthXboxServiceAddress
        {
            //Unencrypted data below.  The asn encrypted data container is stored in Bytes.
            public uint     Hr;                    //overall hresult for the request
            public uint   []HrUser;                //array of 4 hresults, one for each user
            public uint   []UserFlags;             //array of 4 dword flags, one for each user
            public uint     BwLimit;               //bandwidth throttling mechanism that's not currently used
            public uint   []Reserved0;             //array of 8 dwords
            public uint     SiteIP;                //packed IP address of the site
            public uint     NumServices;           //number of actual services returned
            public XboxSingleByteServiceResult                    []ByteServiceResult;  //array of 12 results
            public PreauthXboxServiceAddress1.XboxServiceResult   []DwordServiceResult; //array of 4 results

            public struct XboxSingleByteServiceResult
            {
                public byte   ServiceID;
                public byte   Reserved;
                public ushort ServicePort;
                public uint   Result;

                public static XboxSingleByteServiceResult FromBytes(byte []bytes, int offset)
                {
                    XboxSingleByteServiceResult me=new XboxSingleByteServiceResult();
                    me.ServiceID=bytes[offset];
                    me.Reserved=bytes[offset+1];
                    me.ServicePort=System.BitConverter.ToUInt16(bytes, offset+2);
                    me.Result=System.BitConverter.ToUInt32(bytes, offset+4);
                    return me;
                }
            };

            //convenient way to get the IP as a string
            public string GetSiteIPString()
            {
                return ""+(SiteIP&0xff)+"."+((SiteIP&(0xff00))>>8)+"."+((SiteIP&(0xff0000))>>16)+"."+((SiteIP&(0xff000000))>>24);
            }

            //Stores a blob of bytes into the above fields.
            public override void SetFieldsFromBytes(byte []data)
            {
                Hr=System.BitConverter.ToUInt32(data, 0);
                HrUser=new uint[4];
                for (int i=0; i<4; ++i)
                    HrUser[i]=System.BitConverter.ToUInt32(data, 4+i*4);
                UserFlags=new uint[4];
                for (int i=0; i<4; ++i)
                    UserFlags[i]=System.BitConverter.ToUInt32(data, 20+i*4);
                BwLimit=System.BitConverter.ToUInt32(data, 36);
                Reserved0=new uint[8];
                for (int i=0; i<8; ++i)
                    Reserved0[i]=System.BitConverter.ToUInt32(data, 40+i*4);
                SiteIP=System.BitConverter.ToUInt32(data, 72);
                NumServices=System.BitConverter.ToUInt32(data, 76);
                ByteServiceResult=new XboxSingleByteServiceResult[12];
                for (int i=0; i<12; ++i)
                    ByteServiceResult[i]=XboxSingleByteServiceResult.FromBytes(data, 80+i*8);
                DwordServiceResult=new PreauthXboxServiceAddress1.XboxServiceResult[4];
                for (int i=0; i<4; ++i)
                    DwordServiceResult[i]=PreauthXboxServiceAddress1.XboxServiceResult.FromBytes(data, 176+i*12);
            }

            //sets relevent fields into the generic xkdc output
            public void SetIntoGenericXkdcOutput(XkdcGenericReplyOutput xkdcOutput)
            {
                xkdcOutput.Hr=Hr;
                xkdcOutput.HrUser=HrUser;
                xkdcOutput.UserFlags=UserFlags;
                xkdcOutput.SiteIP=GetSiteIPString();
                xkdcOutput.UserPrivileges=new uint[12]; //xbox1 doesn't have privileges

                System.Collections.Generic.List<XkdcGenericReplyOutput.ServiceResult> resultsList=new System.Collections.Generic.List<XkdcGenericReplyOutput.ServiceResult>();
                if (ByteServiceResult!=null)
                {
                    for (int i=0; i<ByteServiceResult.Length; ++i)
                    {
                        if (ByteServiceResult[i].ServiceID!=0 || ByteServiceResult[i].Result!=0 || ByteServiceResult[i].ServicePort!=0)
                        {
                            XkdcGenericReplyOutput.ServiceResult r=new XkdcGenericReplyOutput.ServiceResult();
                            r.Service=ByteServiceResult[i].ServiceID;
                            r.Hr=ByteServiceResult[i].Result;
                            r.Port=ByteServiceResult[i].ServicePort;
                            resultsList.Add(r);
                        }
                    }
                }
                if (DwordServiceResult!=null)
                {
                    for (int i=0; i<DwordServiceResult.Length; ++i)
                    {
                        if (DwordServiceResult[i].ServiceID!=0 || DwordServiceResult[i].Hr!=0 || DwordServiceResult[i].ServicePort!=0)
                        {
                            XkdcGenericReplyOutput.ServiceResult r=new XkdcGenericReplyOutput.ServiceResult();
                            r.Service=DwordServiceResult[i].ServiceID;
                            r.Hr=DwordServiceResult[i].Hr;
                            r.Port=DwordServiceResult[i].ServicePort;
                            resultsList.Add(r);
                        }
                    }
                }
                xkdcOutput.ServiceResults=resultsList.ToArray();
                xkdcOutput.UserBanExpireTime=new ulong[4]; //xbox1 doesn't have ban expiration times
            }

            //returns whether the encrypted data has been properly decrypted and set
            public override bool IsValid()
            {
                return HrUser!=null;
            }

            //
            public override string ToString()
            {
                if (!IsValid()) //prolly not decrypted yet
                    return base.ToString();
                else
                {
                    string s="PreauthXboxServiceAddress2:";
                    s+="\nPAXboxSA2 Hr: 0x"+Hr.ToString("X");
                    s+="\nPAXboxSA2 HrUser: [0]=0x"+HrUser[0].ToString("X")+"  [1]=0x"+HrUser[1].ToString("X")+"  [2]=0x"+HrUser[2].ToString("X")+"  [3]=0x"+HrUser[3].ToString("X");
                    s+="\nPAXboxSA2 UserFlags: [0]=0x"+UserFlags[0].ToString("X")+"  [1]=0x"+UserFlags[1].ToString("X")+"  [2]=0x"+UserFlags[2].ToString("X")+"  [3]=0x"+UserFlags[3].ToString("X");
                    s+="\nPAXboxSA2 BwLimit: "+BwLimit;
                    s+="\nPAXboxSA2 SiteIP: "+GetSiteIPString();
                    s+="\nPAXboxSA2 NumServices: "+NumServices;
                    s+="\nPAXboxSA2 ByteServiceResult: ";
                    bool firstBsr=true;
                    for (int bsr=0; bsr<12; ++bsr)
                    {
                        if (ByteServiceResult[bsr].ServiceID!=0 || ByteServiceResult[bsr].Reserved!=0 || ByteServiceResult[bsr].ServicePort!=0 || ByteServiceResult[bsr].Result!=0)
                        {
                            if (!firstBsr) s+=", ";
                            firstBsr=false;
                            s+="(Service="+ByteServiceResult[bsr].ServiceID+" Reserved="+ByteServiceResult[bsr].Reserved+" Port="+ByteServiceResult[bsr].ServicePort+" Result="+ByteServiceResult[bsr].Result+")";
                        }
                    }
                    s+="\nPAXboxSA2 DwordServiceResult: ";
                    bool firstDsr=true;
                    for (int dsr=0; dsr<4; ++dsr)
                    {
                        if (DwordServiceResult[dsr].ServiceID!=0 || DwordServiceResult[dsr].Hr!=0 || DwordServiceResult[dsr].ServicePort!=0 || DwordServiceResult[dsr].Reserved0!=0)
                        {
                            if (!firstDsr) s+=", ";
                            firstDsr=false;
                            s+="(Service="+DwordServiceResult[dsr].ServiceID+" Hr=0x"+DwordServiceResult[dsr].Hr.ToString("X")+" Port="+DwordServiceResult[dsr].ServicePort+" Reserved="+DwordServiceResult[dsr].Reserved0+")";
                        }
                    }
                    return s;
                }
            }
        };

        /// <summary> Possible responses for requests for byte services. Note that the numeric values here corresponde to XenonServiceAddress3's meanings. </summary>
        public enum ByteServiceResultValue
        {
            Granted=0,
            OtherSite=1,
            Denied=2,
            Invalid=3
        };

        /// <summary> Fields and methods common to the different xenon service address preauths. </summary>
        public abstract class PreauthXenonServiceAddressBase: AsnBytes, IGetPreauthNumber
        {
            //Unencrypted data below.  The asn encrypted data container is stored in Bytes.  These are fields common to both of the different preauths.
            public uint     Hr;                    //overall hresult for the request
            public uint   []HrUser;                //array of 4 hresults, one for each user
            public uint   []UserFlags;             //array of 4 dword flags, one for each user
            public uint     SiteIP;                //packed IP address of the site
            public XenonServiceResult           []DwordServiceResult; //array of 4 results
            public uint     LiveTitleId;           //title id
            public XboxServiceAlternateTitleID  []AltLiveTitleIds;    //array of 4 alt IDs

            public abstract int GetExpectedSize();

            //The data above (and the preauth-specific data) is held inside of an EncryptedData structure
            public Kerberos.EncryptedData DataContainer;

            //convenient way to get the IP as a string
            public string GetSiteIPString()
            {
                return ""+(SiteIP&0xff)+"."+((SiteIP&(0xff00))>>8)+"."+((SiteIP&(0xff0000))>>16)+"."+((SiteIP&(0xff000000))>>24);
            }

            //convenient way to get a specific privilege bit for a user from the dword arrays
            public abstract bool GetUserPrivilegeBit(int user, int bit);

            //Gets the result for a specific byte service
            public abstract ByteServiceResultValue GetByteServiceResult(int service);

             //Decrypts Bytes using a key and a specific nonce and stores it in the unencrypted fields.
            public void Decrypt(byte[] key, uint nonce)
            {
                //the first part is not encrypted, it is an ASN EncryptedData.  Pull that out.
                long bytesUsed;
                AsnValueBase asnValues = Compound.AsnValueParser.Parse(Bytes, 0, Bytes.Length, out bytesUsed);
                DataContainer = Kerberos.EncryptedData.CreateFromAsn((Compound.TagLengthValue)asnValues);

                int expectedEncryptedSize=GetExpectedSize()+KdcCrypto.HmacCryptoOverhead;
                if (DataContainer.EncryptedBytes.Bytes.Length!=expectedEncryptedSize)
                {
                    throw new KerberosAsnException("Unable to decrypt PreauthXenonServiceAddress: Expected " + expectedEncryptedSize + " bytes of encrypted data but there are " + DataContainer.EncryptedBytes.Bytes.Length);
                }

                //decrypt the encrypted bytes
                byte[] decryptedBytes = KdcCrypto.RC4HMACDecryptUsingNonce(DataContainer.EncryptedBytes.Bytes, key, nonce, KdcCrypto.PA_XBOX_SERVICE_ADDRESS_SALT);

                //store the decrypted bytes into the unencrypted fields
                ReadDecryptedBytes(new System.IO.BinaryReader(new System.IO.MemoryStream(decryptedBytes)));
            }

            //copied raw bytes into the unencrypted version of the fields
            protected abstract void ReadDecryptedBytes(System.IO.BinaryReader reader);

            public abstract void SetIntoGenericXkdcOutput(XkdcGenericReplyOutput xkdcOutput);

            //returns whether the encrypted data has been properly decrypted and set
            public bool IsValid()
            {
                return HrUser!=null;
            }

            public abstract int GetPreauthNumber();
        };

        /// <summary> PADATA_XENON_SERVICE_ADDRESS2(211) - Site, service, and privilege information.  This is returned by xkdc in response to a XenonServiceRequest2. </summary>
        public class PreauthXenonServiceAddress2: PreauthXenonServiceAddressBase
        {
            //Unencrypted data below.  The asn encrypted data container is stored in Bytes.
            public uint     BwLimit;               //bandwidth throttling mechanism that's not currently used
            public uint   []UserPrivileges;        //4 (1 for each user) blobs of 256 bits, of privileges (stored as 8 dwords each)
            public ushort   NumServices;           //number of actual services returned
            public XenonSingleByteServiceResult []ByteServiceResult;  //array of 32 results

            public override int GetExpectedSize()
            {
                return 354;
            }

            //convenient way to get a specific privilege bit for a user from the dword arrays
            public override bool GetUserPrivilegeBit(int user, int bit)
            {
                int dword=bit/32;
                int subbit=bit%32;
                return (UserPrivileges[user*8+dword]&(1<<subbit))!=0;
            }

            public override ByteServiceResultValue GetByteServiceResult(int service)
            {
                if (service==0)
                {
                    return ByteServiceResultValue.Invalid;
                }

                for (int i=0; i<32; ++i)
                {
                    if (ByteServiceResult[i].ServiceID==service)
                    {
                        return (ByteServiceResultValue)ByteServiceResult[i].Result;
                    }
                }

                return ByteServiceResultValue.Invalid;
            }

            protected override void ReadDecryptedBytes(System.IO.BinaryReader reader)
            {
                //store fields
                Hr = reader.ReadUInt32();
                HrUser = new uint[4];
                for (int i = 0; i < 4; ++i)
                    HrUser[i] = reader.ReadUInt32();
                UserFlags = new uint[4];
                for (int i = 0; i < 4; ++i)
                    UserFlags[i] = reader.ReadUInt32();
                BwLimit = reader.ReadUInt32();
                SiteIP = reader.ReadUInt32();
                UserPrivileges = new uint[32];
                for (int i = 0; i < 32; ++i)
                    UserPrivileges[i]=reader.ReadUInt32();
                NumServices = reader.ReadUInt16();
                ByteServiceResult = new XenonSingleByteServiceResult[32];
                for (int i = 0; i < 32; ++i)
                    ByteServiceResult[i] = XenonSingleByteServiceResult.FromStream(reader);
                DwordServiceResult = new XenonServiceResult[4];
                for (int i = 0; i < 4; ++i)
                    DwordServiceResult[i] = XenonServiceResult.FromStream(reader);
                LiveTitleId = reader.ReadUInt32();
                AltLiveTitleIds = new XboxServiceAlternateTitleID[4];
                for (int i = 0; i < 4; ++i)
                    AltLiveTitleIds[i] = XboxServiceAlternateTitleID.FromStream(reader);
            }

            //sets relevent fields into the generic xkdc output
            public override void SetIntoGenericXkdcOutput(XkdcGenericReplyOutput xkdcOutput)
            {
                xkdcOutput.Hr=Hr;
                xkdcOutput.HrUser=HrUser;
                xkdcOutput.UserFlags=UserFlags;
                xkdcOutput.SiteIP=GetSiteIPString();

                xkdcOutput.UserPrivileges=new uint[4*3];
                xkdcOutput.MachinePrivileges=0;
                for (int i=0; i<4; ++i) //each user
                {
                    System.Array.Copy(UserPrivileges, i*8+5, xkdcOutput.UserPrivileges, i*3, 3);
                    xkdcOutput.MachinePrivileges|=UserPrivileges[i*8+4];
                }

                System.Collections.Generic.List<XkdcGenericReplyOutput.ServiceResult> resultsList=new System.Collections.Generic.List<XkdcGenericReplyOutput.ServiceResult>();
                if (ByteServiceResult!=null)
                {
                    for (int i=0; i<ByteServiceResult.Length; ++i)
                    {
                        if (ByteServiceResult[i].ServiceID!=0 || ByteServiceResult[i].Result!=0 || ByteServiceResult[i].ServicePort!=0)
                        {
                            XkdcGenericReplyOutput.ServiceResult r=new XkdcGenericReplyOutput.ServiceResult();
                            r.Service=ByteServiceResult[i].ServiceID;
                            r.Hr=ByteServiceResult[i].Result;
                            r.Port=ByteServiceResult[i].ServicePort;
                            resultsList.Add(r);
                        }
                    }
                }
                if (DwordServiceResult!=null)
                {
                    for (int i=0; i<DwordServiceResult.Length; ++i)
                    {
                        if (DwordServiceResult[i].ServiceID!=0 || DwordServiceResult[i].Result!=0 || DwordServiceResult[i].ServicePort!=0)
                        {
                            XkdcGenericReplyOutput.ServiceResult r=new XkdcGenericReplyOutput.ServiceResult();
                            r.Service=DwordServiceResult[i].ServiceID;
                            r.Hr=DwordServiceResult[i].Result;
                            r.Port=DwordServiceResult[i].ServicePort;
                            resultsList.Add(r);
                        }
                    }
                }
                xkdcOutput.ServiceResults=resultsList.ToArray();

                xkdcOutput.FlowToken=0;
                xkdcOutput.UserBanExpireTime=new ulong[4]; //service address2 doesn't have ban expiration times
            }

            //
            public override int GetPreauthNumber()
            {
                return 211;
            }

            public override string ToString()
            {
                if (HrUser==null) //prolly not decrypted yet
                    return base.ToString();
                else
                {
                    string s="PreauthXenonServiceAddress2:";
                    s+="\nPAXenonSA2 Hr: 0x"+Hr.ToString("X");
                    s+="\nPAXenonSA2 HrUser: [0]=0x"+HrUser[0].ToString("X")+"  [1]=0x"+HrUser[1].ToString("X")+"  [2]=0x"+HrUser[2].ToString("X")+"  [3]=0x"+HrUser[3].ToString("X");
                    s+="\nPAXenonSA2 UserFlags: [0]=0x"+UserFlags[0].ToString("X")+"  [1]=0x"+UserFlags[1].ToString("X")+"  [2]=0x"+UserFlags[2].ToString("X")+"  [3]=0x"+UserFlags[3].ToString("X");
                    s+="\nPAXenonSA2 BwLimit: "+BwLimit;
                    s+="\nPAXenonSA2 SiteIP: "+GetSiteIPString();
                    for (int u=0; u<4; ++u)
                    {
                        s+="\nPAXenonSA2 UserPrivileges["+u+"]: ";
                        bool first=true;
                        for (int p=0; p<256; ++p)
                        {
                            if (GetUserPrivilegeBit(u, p))
                            {
                                if (!first) s+=", ";
                                first=false;
                                s+=p.ToString();
                            }
                        }
                    }
                    s+="\nPAXenonSA2 NumServices: "+NumServices;
                    s+="\nPAXenonSA2 ByteServiceResult: ";
                    bool firstBsr=true;
                    for (int bsr=0; bsr<32; ++bsr)
                    {
                        if (ByteServiceResult[bsr].ServiceID!=0 || ByteServiceResult[bsr].ServicePort!=0 || ByteServiceResult[bsr].Result!=0)
                        {
                            if (!firstBsr) s+=", ";
                            firstBsr=false;
                            s+="(Service="+ByteServiceResult[bsr].ServiceID+" Port="+ByteServiceResult[bsr].ServicePort+" Result="+ByteServiceResult[bsr].Result+")";
                        }
                    }
                    s+="\nPAXenonSA2 DwordServiceResult: ";
                    bool firstDsr=true;
                    for (int dsr=0; dsr<4; ++dsr)
                    {
                        if (DwordServiceResult[dsr].ServiceID!=0 || DwordServiceResult[dsr].ServicePort!=0 || DwordServiceResult[dsr].Result!=0)
                        {
                            if (!firstDsr) s+=", ";
                            firstDsr=false;
                            s+="(Service="+DwordServiceResult[dsr].ServiceID+" Port="+DwordServiceResult[dsr].ServicePort+" Result="+DwordServiceResult[dsr].Result+")";
                        }
                    }
                    s+="\nPAXenonSA2 LiveTitleId: 0x"+LiveTitleId.ToString("X");
                    s+="\nPAXenonSA2 AltLiveTitleIds: ";
                    bool firstAt=true;
                    for (int at=0; at<4; ++at)
                    {
                        if (AltLiveTitleIds[at].ServiceID!=0 || AltLiveTitleIds[at].AltTitleID!=0)
                        {
                            if (!firstAt) s+=", ";
                            firstAt=false;
                            s+="(ServiceID="+AltLiveTitleIds[at].ServiceID+" AltTitleID=0x"+AltLiveTitleIds[at].AltTitleID.ToString("X")+")";
                        }
                    }
                    return s;
                }
            }
        };

        /// <summary> PADATA_XENON_SERVICE_ADDRESS3(215) - Site, service, and privilege information.  This is returned by xkdc in response to a XenonServiceRequest3. </summary>
        public class PreauthXenonServiceAddress3: PreauthXenonServiceAddressBase
        {
            //Unencrypted data below.  The asn encrypted data container is stored in Bytes.
            public uint   []UserPrivileges;        //4 (1 for each user) blobs of 96 bits, of privileges (stored as 3 dwords each)
            public uint     MachinePrivileges;     //privileges for the machine itself
            public byte   []ByteServiceBits;       //array of 32 bytes, 2 bits per service
            public ulong    FlowToken;

            public override int GetExpectedSize()
            {
                return 184;
            }

            //convenient way to get a specific privilege bit for a user from the dword arrays
            public override bool GetUserPrivilegeBit(int user, int bit)
            {
                if (bit<160)
                {
                    throw new System.Exception("XenonServiceAddress3 does not have a representation of user priveleges below 160.");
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

            public override ByteServiceResultValue GetByteServiceResult(int service)
            {
                //TODO: big endian or little endian?
                int byt=service/4;
                int bit=(service%4)*2;

                return (ByteServiceResultValue)((ByteServiceBits[byt]>>bit)&0x3);
            }

            protected override void ReadDecryptedBytes(System.IO.BinaryReader reader)
            {
                //store fields
                Hr = reader.ReadUInt32();
                HrUser = new uint[4];
                for (int i = 0; i < 4; ++i)
                    HrUser[i] = reader.ReadUInt32();
                UserFlags = new uint[4];
                for (int i = 0; i < 4; ++i)
                    UserFlags[i] = reader.ReadUInt32();
                SiteIP = reader.ReadUInt32();
                UserPrivileges = new uint[4*3];
                for (int i = 0; i < 12; ++i)
                    UserPrivileges[i]=reader.ReadUInt32();
                MachinePrivileges = reader.ReadUInt32();
                ByteServiceBits = reader.ReadBytes(32);
                DwordServiceResult = new XenonServiceResult[4];
                for (int i = 0; i < 4; ++i)
                    DwordServiceResult[i] = XenonServiceResult.FromStream(reader);
                LiveTitleId = reader.ReadUInt32();
                AltLiveTitleIds = new XboxServiceAlternateTitleID[4];
                for (int i = 0; i < 4; ++i)
                    AltLiveTitleIds[i] = XboxServiceAlternateTitleID.FromStream(reader);
                FlowToken = reader.ReadUInt64();
            }

            //sets relevent fields into the generic xkdc output
            public override void SetIntoGenericXkdcOutput(XkdcGenericReplyOutput xkdcOutput)
            {
                xkdcOutput.Hr=Hr;
                xkdcOutput.HrUser=HrUser;
                xkdcOutput.UserFlags=UserFlags;
                xkdcOutput.SiteIP=GetSiteIPString();

                xkdcOutput.UserPrivileges=UserPrivileges;
                xkdcOutput.MachinePrivileges=MachinePrivileges;

                System.Collections.Generic.List<XkdcGenericReplyOutput.ServiceResult> resultsList=new System.Collections.Generic.List<XkdcGenericReplyOutput.ServiceResult>();
                if (ByteServiceBits!=null)
                {
                    for (int i=0; i<128; ++i)
                    {
                        ByteServiceResultValue result=GetByteServiceResult(i);
                        if (result!=ByteServiceResultValue.Invalid)
                        {
                            XkdcGenericReplyOutput.ServiceResult r=new XkdcGenericReplyOutput.ServiceResult();
                            r.Service=(uint)i;
                            r.Hr=(uint)result;
                            r.Port=(result==0?(ushort)i:(ushort)0); //set port to 0 if it failed to mirror older preauth behaviour
                            resultsList.Add(r);
                        }
                    }
                }
                if (DwordServiceResult!=null)
                {
                    for (int i=0; i<DwordServiceResult.Length; ++i)
                    {
                        if (DwordServiceResult[i].ServiceID!=0 || DwordServiceResult[i].Result!=0 || DwordServiceResult[i].ServicePort!=0)
                        {
                            XkdcGenericReplyOutput.ServiceResult r=new XkdcGenericReplyOutput.ServiceResult();
                            r.Service=DwordServiceResult[i].ServiceID;
                            r.Hr=DwordServiceResult[i].Result;
                            r.Port=DwordServiceResult[i].ServicePort;
                            resultsList.Add(r);
                        }
                    }
                }
                xkdcOutput.ServiceResults=resultsList.ToArray();

                xkdcOutput.FlowToken=FlowToken;
                xkdcOutput.UserBanExpireTime=new ulong[4]; //service address3 doesn't have ban expiration times
            }

            //
            public override int GetPreauthNumber()
            {
                return 215;
            }

            public override string ToString()
            {
                if (HrUser==null) //prolly not decrypted yet
                    return base.ToString();
                else
                {
                    string s="PreauthXenonServiceAddress3:";
                    s+="\nPAXenonSA3 Hr: 0x"+Hr.ToString("X");
                    s+="\nPAXenonSA3 HrUser: [0]=0x"+HrUser[0].ToString("X")+"  [1]=0x"+HrUser[1].ToString("X")+"  [2]=0x"+HrUser[2].ToString("X")+"  [3]=0x"+HrUser[3].ToString("X");
                    s+="\nPAXenonSA3 UserFlags: [0]=0x"+UserFlags[0].ToString("X")+"  [1]=0x"+UserFlags[1].ToString("X")+"  [2]=0x"+UserFlags[2].ToString("X")+"  [3]=0x"+UserFlags[3].ToString("X");
                    s+="\nPAXenonSA3 SiteIP: "+GetSiteIPString();
                    for (int u=0; u<4; ++u)
                    {
                        s+="\nPAXenonSA3 UserPrivileges["+u+"]: ";
                        bool first=true;
                        for (int p=160; p<256; ++p)
                        {
                            if (GetUserPrivilegeBit(u, p))
                            {
                                if (!first) s+=", ";
                                first=false;
                                s+=p.ToString();
                            }
                        }
                    }
                    {
                        s+="\nPAXenonSA3 MachinePrivileges: ";
                        bool first=true;
                        for (int p=128; p<160; ++p)
                        {
                            if (GetMachinePrivilegeBit(p))
                            {
                                if (!first) s+=", ";
                                first=false;
                                s+=p.ToString();
                            }
                        }
                    }
                    s+="\nPAXenonSA3 ByteServiceResult: ";
                    bool firstBsr=true;
                    for (int bsr=0; bsr<128; ++bsr)
                    {
                        ByteServiceResultValue result=GetByteServiceResult(bsr);
                        if (result!=ByteServiceResultValue.Invalid)
                        {
                            if (!firstBsr) s+=", ";
                            firstBsr=false;
                            s+=bsr+"="+result;
                        }
                    }
                    s+="\nPAXenonSA3 DwordServiceResult: ";
                    bool firstDsr=true;
                    for (int dsr=0; dsr<4; ++dsr)
                    {
                        if (DwordServiceResult[dsr].ServiceID!=0 || DwordServiceResult[dsr].ServicePort!=0 || DwordServiceResult[dsr].Result!=0)
                        {
                            if (!firstDsr) s+=", ";
                            firstDsr=false;
                            s+="(Service="+DwordServiceResult[dsr].ServiceID+" Port="+DwordServiceResult[dsr].ServicePort+" Result="+DwordServiceResult[dsr].Result+")";
                        }
                    }
                    s+="\nPAXenonSA3 LiveTitleId: 0x"+LiveTitleId.ToString("X");
                    s+="\nPAXenonSA3 AltLiveTitleIds: ";
                    bool firstAt=true;
                    for (int at=0; at<4; ++at)
                    {
                        if (AltLiveTitleIds[at].ServiceID!=0 || AltLiveTitleIds[at].AltTitleID!=0)
                        {
                            if (!firstAt) s+=", ";
                            firstAt=false;
                            s+="(ServiceID="+AltLiveTitleIds[at].ServiceID+" AltTitleID=0x"+AltLiveTitleIds[at].AltTitleID.ToString("X")+")";
                        }
                    }
                    s+="\nPAXenonSA3 FlowToken: "+string.Format("0x{0:X}", FlowToken);
                    return s;
                }
            }
        };

        /// <summary> XENON_SERVICE_ADDRESS_FAILURE (217) - Failure information returned in response to a XenonServiceRequest3 when the version is >=6 and the overall Hr is not success. </summary>
        public class PreauthXenonServiceAddressFailure: EncryptedData, IGetPreauthNumber, IContainsEncryptedBytes
        {
            //Unencrypted data below.  The asn encrypted data container is stored in Bytes.
            public uint Hr;                    //overall HResult for the request
            public uint []HrUser;              //array of 4 hresults, one for each user
            public ulong ConsoleBanExpireTime; //64-bit windows format timestamp for when the console ban expires, or 0 if not banned.
            public ulong []UserBanExpireTime;  //array of 64-bit windows format timestamps for when the each user's ban expires, or 0 if not banned.

            //Key used to encrypt and decrypt
            public byte []Key;
            public uint KeyNonce;

            public int GetExpectedSize()
            {
                return 60;
            }

            public void Encrypt()
            {
                byte []rawBytes=GetInnerBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncryptUsingNonce(EncryptedBytes.Bytes, Key, KeyNonce, KdcCrypto.PA_XBOX_SERVICE_ADDRESS_SALT);
            }

            public void Decrypt()
            {
                byte []rawBytes=KdcCrypto.RC4HMACDecryptUsingNonce(EncryptedBytes.Bytes, Key, KeyNonce, KdcCrypto.PA_XBOX_SERVICE_ADDRESS_SALT);
                SetInnerBytes(rawBytes);
            }

            public byte[] GetInnerBytes()
            {
                byte []data=new byte[GetExpectedSize()];
                System.Array.Copy(System.BitConverter.GetBytes(Hr), 0, data, 0, 4);
                for (int i=0; i<4; ++i)
                    System.Array.Copy(System.BitConverter.GetBytes(HrUser[i]), 0, data, 4+i*4, 4);
                System.Array.Copy(System.BitConverter.GetBytes(ConsoleBanExpireTime), 0, data, 20, 8);
                for (int i=0; i<4; ++i)
                    System.Array.Copy(System.BitConverter.GetBytes(UserBanExpireTime[i]), 0, data, 28+i*8, 8);
                return data;
            }

            public void SetInnerBytes(byte []data)
            {
                Hr=System.BitConverter.ToUInt32(data, 0);
                HrUser=new uint[4];
                for (int i=0; i<4; ++i)
                    HrUser[i]=System.BitConverter.ToUInt32(data, 4+i*4);
                ConsoleBanExpireTime=System.BitConverter.ToUInt64(data, 20);
                UserBanExpireTime=new ulong[4];
                for (int i=0; i<4; ++i)
                    UserBanExpireTime[i]=System.BitConverter.ToUInt64(data, 28+i*8);
            }

            public void SetIntoGenericXkdcOutput(XkdcGenericReplyOutput xkdcOutput)
            {
                xkdcOutput.Hr=Hr;
                xkdcOutput.HrUser=HrUser;
                xkdcOutput.UserFlags=new uint[4]; //failure doesn't have user flags
                xkdcOutput.SiteIP="";
                xkdcOutput.UserPrivileges=new uint[12]; //failure doesn't have privileges
                xkdcOutput.ServiceResults=new XkdcGenericReplyOutput.ServiceResult[0]; //failure doesn't have services
                xkdcOutput.ConsoleBanExpireTime=ConsoleBanExpireTime;
                xkdcOutput.UserBanExpireTime=UserBanExpireTime;
            }

            public int GetPreauthNumber()
            {
                return 217;
            }

            //returns whether the unencrypted data has been properly decrypted and set
            public bool IsValid()
            {
                return HrUser!=null;
            }

            public override string ToString()
            {
                if (!IsValid()) //prolly not decrypted yet
                    return base.ToString();
                else
                {
                    string s="PreauthXenonServiceFailure:";
                    s+="\nPAXenonSAF Hr: 0x"+Hr.ToString("X");
                    s+="\nPAXenonSAF HrUser: [0]=0x"+HrUser[0].ToString("X")+"  [1]=0x"+HrUser[1].ToString("X")+"  [2]=0x"+HrUser[2].ToString("X")+"  [3]=0x"+HrUser[3].ToString("X");
                    s+="\nPAXenonSAF ConsoleBanExpireTime:"+ConsoleBanExpireTime+"("+System.DateTime.FromFileTimeUtc(unchecked((long)ConsoleBanExpireTime))+")";
                    s+="\nPAXenonSAF UserBanExpireTime: [0]="+UserBanExpireTime[0]+"("+System.DateTime.FromFileTimeUtc(unchecked((long)UserBanExpireTime[0]))+") [1]="+UserBanExpireTime[1]+"("+System.DateTime.FromFileTimeUtc(unchecked((long)UserBanExpireTime[1]))+") [2]="+UserBanExpireTime[2]+"("+System.DateTime.FromFileTimeUtc(unchecked((long)UserBanExpireTime[2]))+") [3]="+UserBanExpireTime[3]+"("+System.DateTime.FromFileTimeUtc(unchecked((long)UserBanExpireTime[3]))+")";
                    return s;
                }
            }
        };

        /// <summary> PADATA_COMPOUND_IDENTITY(130) - A sequence of tickets, obtained from the Askdc and passed back into the Askdc. </summary>
        public class PreauthCompoundIdentity: AsnValueBase, IGetPreauthNumber
        {
            public Kerberos.Ticket []Tickets
            {
                get { return tickets; }
                set
                {
                    tickets=value;
                    Sequence.Values=tickets;
                }
            }
            private Kerberos.Ticket []tickets;

            //glue
            public Compound.TagLengthValue SequenceTag=new Compound.TagLengthValue();
            public Compound.Sequence Sequence=new Compound.Sequence();

            //
            public PreauthCompoundIdentity()
            {
                SequenceTag.Tag=Sequence.GetDefaultTag();
                SequenceTag.Value=Sequence;
            }

            public override void AppendBytesTo(System.IO.MemoryStream byteList)
            {
                SequenceTag.AppendBytesTo(byteList);
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                return SequenceTag.ProcessLengths(updateLengthFields, updateNestedStructures);
            }

            public int GetPreauthNumber()
            {
                return 130;
            }

            public override string ToString()
            {
                string s="PreauthCompoundIdentity: Tickets Count="+(Tickets==null?"0":Tickets.Length.ToString());

                if (Tickets!=null)
                {
                    for (int i=0; i<Tickets.Length; ++i)
                    {
                        s+="\nPreauthCompoundIdentity Ticket 0:\n"+Tickets[i];
                    }
                }

                return s;
            }
        };

        /// <summary> A preauth with any number that holds bytes, used for negative tests for preauths we don't know how to generate. </summary>
        public class PreauthDummyPlaceholder: AsnBytes, IGetPreauthNumber
        {
            public int PreauthNumber=0;

            public PreauthDummyPlaceholder()
            {
                Bytes=new byte[1];
            }

            public int GetPreauthNumber()
            {
                return PreauthNumber;
            }
        }

        #region Shared structs

        public struct XenonSingleByteServiceResult
        {
            public byte ServiceID;
            public ushort ServicePort;
            public byte Result;        // XENON_SERVICE_STATUS_*

            public static XenonSingleByteServiceResult FromBytes(byte[] bytes, int offset)
            {
                XenonSingleByteServiceResult me = new XenonSingleByteServiceResult();
                me.ServiceID = bytes[offset];
                me.ServicePort = System.BitConverter.ToUInt16(bytes, offset + 1);
                me.Result = bytes[offset + 3];
                return me;
            }

            public static XenonSingleByteServiceResult FromStream(System.IO.BinaryReader reader)
            {
                XenonSingleByteServiceResult me = new XenonSingleByteServiceResult();
                me.ServiceID = reader.ReadByte();
                me.ServicePort = reader.ReadUInt16();
                me.Result = reader.ReadByte();
                return me;
            }
        };

        public struct XenonServiceResult
        {
            public uint ServiceID;
            public ushort ServicePort;
            public byte Result;        // XENON_SERVICE_STATUS_*

            public static XenonServiceResult FromBytes(byte[] bytes, int offset)
            {
                XenonServiceResult me = new XenonServiceResult();
                me.ServiceID = System.BitConverter.ToUInt32(bytes, offset);
                me.ServicePort = System.BitConverter.ToUInt16(bytes, offset + 4);
                me.Result = bytes[offset + 6];
                return me;
            }

            public static XenonServiceResult FromStream(System.IO.BinaryReader reader)
            {
                XenonServiceResult me = new XenonServiceResult();
                me.ServiceID = reader.ReadUInt32();
                me.ServicePort = reader.ReadUInt16();
                me.Result = reader.ReadByte();
                return me;
            }
        };

        public struct XboxServiceAlternateTitleID
        {
            public byte ServiceID;
            public uint AltTitleID;

            public static XboxServiceAlternateTitleID FromBytes(byte[] bytes, int offset)
            {
                XboxServiceAlternateTitleID me = new XboxServiceAlternateTitleID();
                me.ServiceID = bytes[offset];
                me.AltTitleID = System.BitConverter.ToUInt32(bytes, offset + 1);
                return me;
            }

            public static XboxServiceAlternateTitleID FromStream(System.IO.BinaryReader reader)
            {
                XboxServiceAlternateTitleID me = new XboxServiceAlternateTitleID();
                me.ServiceID = reader.ReadByte();
                me.AltTitleID = reader.ReadUInt32();
                return me;
            }
        };

        #endregion Shared structs
    }; //class Kerberos

    //common helpers
    public class PreauthHelpers
    {
        /// <summary> Attempts to create a specific preauth type from a generic preauth. </summary>
        public static Kerberos.Preauth CreateSpecificPreauth(Kerberos.Preauth genericPA)
        {
            int paNum=(int)genericPA.Type.Int64;

            Kerberos.Preauth pa;
            if (paNum==202)
            {
                pa=new Kerberos.Preauth<Kerberos.PreauthXboxServiceAddress>(); //assign a generic one for now, the specific one will be re-assigned over later after the blob is decrypted so the type can be determined
            }
            else if (paNum==203)
            {
                pa=new Kerberos.Preauth<Kerberos.PreauthXboxAccountCreation>();
            }
            else if (paNum==211)
            {
                pa=new Kerberos.Preauth<Kerberos.PreauthXenonServiceAddress2>();
            }
            else if (paNum==212)
            {
                pa=new Kerberos.Preauth<Kerberos.PreauthPCAccountCreationReply>();
            }
            else if (paNum==213)
            {
                pa=new Kerberos.Preauth<Kerberos.PreauthPassportAuthenticationReply>();
            }
            else if (paNum == 215)
            {
                pa = new Kerberos.Preauth<Kerberos.PreauthXenonServiceAddress3>();
            }
            else if (paNum == 217)
            {
                pa = new Kerberos.Preauth<Kerberos.PreauthXenonServiceAddressFailure>();
            }
            else
            {
                Global.RO.Warn("CreateSpecificPreauth: Don't know how to create a preauth of type "+paNum+" so leaving it generic.");
                return genericPA;
            }

            pa.Type=genericPA.Type;
            pa.Data.SetBytes(genericPA.Data.GetBytes());
            return pa;
        }

        /// <summary> Creates a preauth of the specific type.  If the preauth is unknown or not enough information was provided to generate it, a dummy preauth will be created. </summary>
        public static Kerberos.Preauth GenerateDefaultPreauth(int preauthNumber, byte []sessionKey, System.DateTime requestTime, string principalName, Kerberos.Ticket tgtTicket, uint nonce, uint titleId, uint titleVersion, uint flashVersion, ulong pcNonce, PassportTicket plainPassport, PassportTicket encPassport, ConsoleCertificate consoleCert, bool includePac, byte []echoPreauthBytes)
        {
            if (preauthNumber==1 && tgtTicket!=null) //PADATA_TGS_REQ
            {
                Kerberos.Preauth<Kerberos.PreauthTgsRequest> pa=new Kerberos.Preauth<Kerberos.PreauthTgsRequest>();
                pa.Data.Ticket=tgtTicket;
                Kerberos.Authenticator auth=new Kerberos.Authenticator();
                auth.Realm.String="PASSPORT.NET";
                auth.ClientName.Type.Int64=2;
                auth.ClientName.Names=new Compound.TagLengthValue<Raw.GeneralString>[2];
                auth.ClientName.Names[0]=new Compound.TagLengthValue<Raw.GeneralString>();
                auth.ClientName.Names[0].Value.String=principalName;
                auth.ClientName.Names[1]=new Compound.TagLengthValue<Raw.GeneralString>();
                auth.ClientName.Names[1].Value.String="PASSPORT.NET";
                Kerberos.Time ktime=new Kerberos.Time();
                ktime.DateTime=requestTime;
                auth.ClientTime=ktime;
                auth.ClientTimeMicroseconds.Int64=requestTime.Millisecond*1000;
                auth.SequenceNumber.Int64=nonce; //we DO follow the standard here
                auth.RecalculateLengths(true);
                pa.Data.EncryptedAuthenticator.Authenticator=auth;
                pa.Data.EncryptedAuthenticator.RecalculateLengths(true);
                pa.Data.EncryptedAuthenticator.EncryptionKey=sessionKey;
                pa.Data.EncryptedAuthenticator.Encrypt();
                return pa;
            }

            if (preauthNumber==2) //PADATA_ENC_TIMESTAMP
            {
                Kerberos.Preauth<Kerberos.PreauthEncryptedTimestamp> pa=new Kerberos.Preauth<Kerberos.PreauthEncryptedTimestamp>();
                pa.Data.SetTimestamp(requestTime);
                pa.Data.EncryptionKey=sessionKey;
                pa.Data.Encrypt();
                return pa;
            }

            if (preauthNumber==130 && tgtTicket!=null) //PADATA_COMPOUND_IDENTITY
            {
                Kerberos.Preauth<Kerberos.PreauthCompoundIdentity> pa=new Kerberos.Preauth<Kerberos.PreauthCompoundIdentity>();
                pa.Data.Tickets=new Kerberos.Ticket[]{tgtTicket};
                return pa;
            }

            if (preauthNumber==131) //PADATA_PAC_REQUEST_EX
            {
                //This used to be used by our kdc and allowed the client to tell the server to include the pac authdata.  Now our server completely ignores it and always does the right thing.
                Kerberos.Preauth<Kerberos.PreauthPacRequestEx> pa=new Kerberos.Preauth<Kerberos.PreauthPacRequestEx>();
                if (includePac)
                {
                    pa.Data.IncludePac.Bool=true;
                    pa.Data.Sections=new Compound.TagLengthValue<Raw.Integer>[2];
                    pa.Data.Sections[0]=new Compound.TagLengthValue<Raw.Integer>();
                    pa.Data.Sections[0].Value.Int64=13;
                    pa.Data.Sections[1]=new Compound.TagLengthValue<Raw.Integer>();
                    pa.Data.Sections[1].Value.Int64=14;
                }
                else
                {
                    pa.Data.IncludePac.Bool=false;
                }
                return pa;
            }

            if (preauthNumber==204) //PADATA_XBOX_PPA
            {
                Kerberos.Preauth<Kerberos.PreauthXboxPPA> pa=new Kerberos.Preauth<Kerberos.PreauthXboxPPA>();
                pa.Data.CurrentTime=(ulong)requestTime.ToFileTimeUtc();
                pa.Data.CalculatePPA(principalName, sessionKey, pa.Data.CurrentTime);
                return pa;
            }

            if (preauthNumber==205 && echoPreauthBytes!=null) //PADATA_XBOX_ECHO
            {
                Kerberos.Preauth<Kerberos.PreauthXboxEcho> pa=new Kerberos.Preauth<Kerberos.PreauthXboxEcho>();
                pa.Data.Bytes=echoPreauthBytes;
                return pa;
            }

            if (preauthNumber==206) //PADATA_XBOX_CLIENT_VERSION
            {
                Kerberos.Preauth<Kerberos.PreauthXboxClientVersion> pa=new Kerberos.Preauth<Kerberos.PreauthXboxClientVersion>();
                pa.Data.SetVersion(flashVersion, titleId, titleVersion);
                pa.Data.EncryptionKey=sessionKey;
                pa.Data.EncryptionNOnce=nonce;
                pa.Data.Sign();
                return pa;
            }

            if (preauthNumber==213) //PADATA_PASSPORT_AUTHENTICATION
            {
                Kerberos.Preauth<Kerberos.PreauthPassportAuthenticationRequest> pa=new Kerberos.Preauth<Kerberos.PreauthPassportAuthenticationRequest>();
                pa.Data.PCNOnce=pcNonce;
                if (plainPassport!=null)
                {
                    pa.Data.PassportTicket=plainPassport.Bytes;
                    pa.Data.PassportTicketLen=(ushort)plainPassport.Bytes.Length;
                }
                else //put something empty there
                {
                    Global.RO.Warn("GenerateDefaultPreauth: no ticket provided for PADATA_PASSPORT_AUTHENTICATION, so generating dummy data.");
                    pa.Data.PassportTicket=new byte[400];
                    pa.Data.PassportTicketLen=400;
                }
                pa.Data.Encrypt(null); //not really encrypting here, Key is not used
                return pa;
            }

            if (preauthNumber==216) //PADATA_XENON_PPA
            {
                Kerberos.Preauth<Kerberos.PreauthXenonPPA> pa=new Kerberos.Preauth<Kerberos.PreauthXenonPPA>();
                if (consoleCert!=null)
                {
                    pa.Data.CalculateHash(consoleCert);
                }
                else //just give them something blank of the right size
                {
                    pa.Data.CertificateHash=new byte[20];
                }
                return pa;
            }

            if (preauthNumber==218) //PADATA_ENCRYPTED_PASSPORT_AUTHENTICATION
            {
                Kerberos.Preauth<Kerberos.PreauthEncryptedPassport> pa=new Kerberos.Preauth<Kerberos.PreauthEncryptedPassport>();
                if (encPassport!=null)
                {
                    pa.Data.PassportTicket=encPassport.Bytes;
                    pa.Data.PassportTicketLength=(ushort)encPassport.Bytes.Length;
                }
                else //put something empty there
                {
                    Global.RO.Warn("GenerateDefaultPreauth: no ticket provided for PADATA_ENCRYPTED_PASSPORT_AUTHENTICATION, so generating dummy data.");
                    pa.Data.PassportTicket=new byte[300];
                    pa.Data.PassportTicketLength=300;
                }
                pa.Data.EncryptionKey=sessionKey;
                pa.Data.Encrypt();
                return pa;
            }

            Global.RO.Warn("GenerateDefaultPreauth: "+preauthNumber+" not handled, so generating a dummy preauth.");
            Kerberos.Preauth<Kerberos.PreauthDummyPlaceholder> dummy=new Kerberos.Preauth<Kerberos.PreauthDummyPlaceholder>();
            dummy.Data.PreauthNumber=preauthNumber;
            dummy.Type.Int64=dummy.Data.GetPreauthNumber();
            return dummy;
        }
    }; //class PreauthHelpers
} //namespace ServerTestFramework.LiveService.Auth.Asn
