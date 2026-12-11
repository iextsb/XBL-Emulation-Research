using System.IO;

namespace ServerTestFramework.LiveService.Auth.Asn
{
    /// <summary> Thrown for kerberos asn related errors. </summary>
    public class KerberosAsnException: AsnException
    {
        public KerberosAsnException() {}
        public KerberosAsnException(string msg): base(msg) {}
        public KerberosAsnException(string msg, System.Exception e): base(msg, e) {}
    };

    /// <summary> Kerberos-specific ASN encodings. </summary>
    public partial class Kerberos
    {
        /// <summary> A bitstring for kerberos flags.  The standard says this value must contain AT LEAST 32 bits.  It will normally contain exactly 32 bits.  Proper DER encoding will only encode as many bits as needed (truncating trailing 0's in excess of the first 32 bits) (the implementation here does not enforce this). This is a raw value. </summary>
        public class KerberosFlags: Raw.BitString
        {
            public bool Forwardable
            {
                get { return GetBit(1); }
                set { SetBit(1, value); }
            }
            public bool Forwarded
            {
                get { return GetBit(2); }
                set { SetBit(2, value); }
            }
            public bool Proxiable
            {
                get { return GetBit(3); }
                set { SetBit(3, value); }
            }
            public bool Proxied
            {
                get { return GetBit(4); }
                set { SetBit(4, value); }
            }
            public bool AllowPostdate
            {
                get { return GetBit(5); }
                set { SetBit(5, value); }
            }
            public bool Postdated
            {
                get { return GetBit(6); }
                set { SetBit(6, value); }
            }
            public bool Invalid
            {
                get { return GetBit(7); }
                set { SetBit(7, value); }
            }
            public bool Renewable
            {
                get { return GetBit(8); }
                set { SetBit(8, value); }
            }
            public bool Initial
            {
                get { return GetBit(9); }
                set { SetBit(9, value); }
            }
            public bool Preauthenticate
            {
                get { return GetBit(10); }
                set { SetBit(10, value); }
            }
            public bool HardwareAuthentication
            {
                get { return GetBit(11); }
                set { SetBit(11, value); }
            }
            public bool TransistedPolicyChecked
            {
                get { return GetBit(12); }
                set { SetBit(12, value); }
            }
            public bool OkAsDelegate
            {
                get { return GetBit(13); }
                set { SetBit(13, value); }
            }
            public bool Canonicalize
            {
                get { return GetBit(15); }
                set { SetBit(15, value); }
            }
            public bool DisableTransistedCheck
            {
                get { return GetBit(26); }
                set { SetBit(26, value); }
            }
            public bool RenewableOk
            {
                get { return GetBit(27); }
                set { SetBit(27, value); }
            }
            public bool EncryptedTKTInSessionkey
            {
                get { return GetBit(28); }
                set { SetBit(28, value); }
            }
            public bool Renew
            {
                get { return GetBit(30); }
                set { SetBit(30, value); }
            }
            public bool Validate
            {
                get { return GetBit(31); }
                set { SetBit(31, value); }
            }

            //
            public override string ToString()
            {
                string s="";
                if (Forwardable) s+="Forwardable ";
                if (Forwarded) s+="Forwarded ";
                if (Proxiable) s+="Proxiable ";
                if (Proxied) s+="Proxied ";
                if (AllowPostdate) s+="AllowPostdate ";
                if (Postdated) s+="Postdated ";
                if (Invalid) s+="Invalid ";
                if (Renewable) s+="Renewable ";
                if (Initial) s+="Initial ";
                if (Preauthenticate) s+="Preauthenticate ";
                if (HardwareAuthentication) s+="HardwareAuthentication ";
                if (TransistedPolicyChecked) s+="TransistedPolicyChecked ";
                if (OkAsDelegate) s+="OkAsDelegate ";
                if (Canonicalize) s+="Canonicalize ";
                if (DisableTransistedCheck) s+="DisableTransistedCheck ";
                if (RenewableOk) s+="RenewableOk ";
                if (EncryptedTKTInSessionkey) s+="EncryptedTKTInSessionkey ";
                if (Renew) s+="Renew ";
                if (Validate) s+="Validate ";
                s+="("+base.ToString()+")";
                return s;
            }

            public KerberosFlags()
            {
                Count=32;
            }

            public KerberosFlags(Raw.BitString rawbase)
            {
                Bytes=rawbase.Bytes;
            }
        };

        /// <summary> A bitstring for ap option flags.  The standard says this value must contain AT LEAST 32 bits.  It will normally contain exactly 32 bits.</summary>
        public class APOptions: Raw.BitString
        {
            public bool UseSessionKey
            {
                get { return GetBit(1); }
                set { SetBit(1, value); }
            }
            public bool MutualAuthRequired
            {
                get { return GetBit(2); }
                set { SetBit(2, value); }
            }

            //
            public override string ToString()
            {
                string s="";
                if (UseSessionKey) s+="UseSessionKey ";
                if (MutualAuthRequired) s+="MutualAuthRequired ";
                s+="("+base.ToString()+")";
                return s;
            }

            public APOptions()
            {
                Count=32;
            }

            public APOptions(Raw.BitString rawbase)
            {
                Bytes=rawbase.Bytes;
            }
        };

        /// <summary> A sequence of name type and names. This is a tagged value and keeps itself linked together. </summary>
        public class PrincipalName: Compound.TagLengthValue
        {
            //Values used for the name
            public Raw.Integer Type                                    //tag 0
            {
                get { return type; }
                set
                {
                    type=value;
                    TypeTag.Value=value;
                    OverallSequence.Values[0]=(value==null?null:TypeTag);
                }
            }
            private Raw.Integer type=new Raw.Integer();

            public Compound.TagLengthValue<Raw.GeneralString> []Names  //tag 1
            {
                get { return names; }
                set
                {
                    names=value;
                    NameSequence.Values=value;
                    NameSequenceTag.Value=NameSequence;
                    OverallSequence.Values[1]=(value==null?null:NameSequenceTag);
                }
            }
            private Compound.TagLengthValue<Raw.GeneralString> []names=new Compound.TagLengthValue<Raw.GeneralString>[0];

            //Glue used to hold the values
            public Compound.Sequence OverallSequence=new Compound.Sequence();
            public Compound.ExplicitTagLengthValue TypeTag=new Compound.ExplicitTagLengthValue();             //tag 0
            public Compound.ExplicitTagLengthValue NameSequenceTag=new Compound.ExplicitTagLengthValue();     //tag 1
            public Compound.Sequence NameSequence=new Compound.Sequence();

            //
            public PrincipalName()
            {
                Tag=OverallSequence.GetDefaultTag();
                Value=OverallSequence;

                OverallSequence.Values=new AsnValueBase[2];
                OverallSequence.Values[0]=TypeTag;
                OverallSequence.Values[1]=NameSequenceTag;

                TypeTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                TypeTag.ValueTag=Type.GetDefaultTag();
                TypeTag.Value=Type;

                NameSequenceTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                NameSequenceTag.ValueTag=NameSequence.GetDefaultTag();
                NameSequenceTag.Value=NameSequence;

                NameSequence.Values=names;
            }

            //loads from an asn tag containing the sequence containing everything
            public static PrincipalName CreateFromAsn(Compound.TagLengthValue tag)
            {
                if (tag.Tag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
                {
                    throw new KerberosAsnException("PrincipalName tag does not contain a sequence.");
                }

                Compound.Sequence seq=(Compound.Sequence)tag.Value;

                //copy parts out of sequence
                PrincipalName pn=new PrincipalName();
                pn.Type=null;
                pn.Names=null;

                pn.OverallSequence=seq;
                pn.SetFrom(tag);

                foreach (AsnValueBase val in seq.Values)
                {
                    Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                    ulong expTagNumber=expTag.ExplicitTag.Number;
                    if (expTagNumber==0) //Type
                    {
                        pn.TypeTag=expTag;
                        pn.Type=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==1) //Names
                    {
                        pn.NameSequenceTag=expTag;
                        Compound.Sequence nameSeq=(Compound.Sequence)expTag.Value;
                        pn.Names=new Compound.TagLengthValue<Raw.GeneralString>[nameSeq.Values.Length];
                        for (int i=0; i<nameSeq.Values.Length; ++i)
                        {
                            Compound.TagLengthValue nameTag=(Compound.TagLengthValue)nameSeq.Values[i];
                            pn.Names[i]=new Compound.TagLengthValue<Raw.GeneralString>();
                            pn.Names[i].Tag=nameTag.Tag;
                            pn.Names[i].Length=nameTag.Length;
                            pn.Names[i].Value=(Raw.GeneralString)nameTag.Value;
                        }
                    }
                    else
                    {
                        Global.RO.Warn("Unknown explicit tag found while parsing principal: "+expTag);
                    }
                }

                return pn;
            }

            public override string ToString()
            {
                string s="PrincipalType("+Type+")";
                if (Names!=null)
                {
                    foreach (Compound.TagLengthValue<Raw.GeneralString> tlv in Names)
                    {
                        if (tlv!=null)
                        {
                            s+=" Name("+tlv.Value+")";
                        }
                    }
                }
                return s;
            }
        };

        /// <summary> Kerberos Time.  This is identical to GeneralizedTime, except that fractional seconds are always omitted. This is a raw value. </summary>
        public class Time: Raw.GeneralizedTime
        {
            public new System.DateTime DateTime
            {
                get
                {
                    System.DateTime dt=base.DateTime;
                    return dt.AddMilliseconds(-dt.Millisecond);
                }

                set
                {
                    base.DateTime=value.AddMilliseconds(-value.Millisecond);
                }
            }

            public Time()
            {
            }

            public Time(Raw.GeneralizedTime rawtime)
            {
                Bytes=rawtime.Bytes;
            }
        };

        /// <summary> Encryption key. This is a tagged value and keeps itself linked together. </summary>
        public class EncryptionKey: CommonTypeDataSequence
        {
            //public Raw.Integer Type      //tag 0
            public Raw.OctetString Key     //tag 1
            {
                get { return Data; }
                set { Data=value; }
            }

            protected new Raw.OctetString Data //hide base
            {
                get { return base.Data; }
                set { base.Data=value; }
            }

            public static EncryptionKey CreateFromAsn(Compound.TagLengthValue tag)
            {
                return CommonTypeDataSequence.CreateFromAsn<EncryptionKey>(tag);
            }

            public override string ToString()
            {
                return "Type("+Type+") Key("+(Key==null?"":"0x"+ServerTestFramework.Utilities.Hexer.tohex(Key.Bytes))+")";
            }
        };

        /// <summary> The class can encrypt or decrypt the data it contains. </summary>
        public interface IEncryptable
        {
            void Encrypt();
            void Decrypt();
        };

        /// <summary> Exposes the asn tree inside of an encrypted structure. </summary>
        public interface IContainsEncryptedAsn: IEncryptable
        {
            AsnValueBase GetInnerAsn();
        };

        /// <summary> Exposes the raw bytes inside of an encrypted structure. </summary>
        public interface IContainsEncryptedBytes: IEncryptable
        {
            byte[] GetInnerBytes();
            void SetInnerBytes(byte []data);
        };

        /// <summary> Encrypted data. This is a tagged value and keeps itself linked together.  It is suggested that any derived classes implement either IContainsEncryptedAsn or IContainsEncryptedBytes so that encrypted data may be fuzzed. </summary>
        public class EncryptedData: Compound.TagLengthValue
        {
            //Values to be encoded
            public Raw.Integer Type      //tag 0
            {
                get { return type; }
                set
                {
                    type=value;
                    TypeTag.Value=value;
                    Sequence.Values[0]=(value==null?null:TypeTag);
                }
            }
            private Raw.Integer type=new Raw.Integer();

            public Raw.Integer Version   //tag 1 (optional)
            {
                get { return version; }
                set
                {
                    version=value;
                    VersionTag.Value=value;
                    Sequence.Values[1]=(value==null?null:VersionTag);
                }
            }
            private Raw.Integer version=null;

            public Raw.OctetString EncryptedBytes  //tag 2
            {
                get { return encryptedBytes; }
                set
                {
                    encryptedBytes=value;
                    EncryptedBytesTag.Value=value;
                    Sequence.Values[2]=(value==null?null:EncryptedBytesTag);
                }
            }
            private Raw.OctetString encryptedBytes=new Raw.OctetString();

            //glue holding this sequence together
            public Compound.Sequence Sequence=new Compound.Sequence();
            public Compound.ExplicitTagLengthValue TypeTag=new Compound.ExplicitTagLengthValue();    //tag 0
            public Compound.ExplicitTagLengthValue VersionTag=new Compound.ExplicitTagLengthValue(); //tag 1
            public Compound.ExplicitTagLengthValue EncryptedBytesTag=new Compound.ExplicitTagLengthValue();    //tag 2

            //
            public EncryptedData()
            {
                Tag=Sequence.GetDefaultTag();
                Value=Sequence;

                Sequence.Values=new AsnValueBase[3];
                Sequence.Values[0]=TypeTag;
                Sequence.Values[1]=null;
                Sequence.Values[2]=EncryptedBytesTag;

                TypeTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                TypeTag.ValueTag=Type.GetDefaultTag();
                TypeTag.Value=Type;
                Type.Int64=23; //type we use for about everything

                VersionTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                VersionTag.ValueTag=Type.GetDefaultTag();
                VersionTag.Value=Version;

                EncryptedBytesTag.ExplicitTag=new Raw.Tag(2, TagClasses.Context, true);
                EncryptedBytesTag.ValueTag=EncryptedBytes.GetDefaultTag();
                EncryptedBytesTag.Value=EncryptedBytes;
            }

            public override string ToString()
            {
                return "Type("+Type+") Version("+Version+") EncBytes("+(EncryptedBytes==null?"":EncryptedBytes.GetLength()+" bytes")+")";
            }

            //loads from an asn tag containing the sequence containing everything
            public static EncryptedData CreateFromAsn(Compound.TagLengthValue tag)
            {
                EncryptedData enc=new EncryptedData();
                enc.SetFromAsn(tag);
                return enc;
            }

            public void SetFromAsn(Compound.TagLengthValue tag)
            {
                if (tag.Tag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
                {
                    throw new KerberosAsnException("EncryptedData tag does not contain a sequence.");
                }

                Compound.Sequence seq=(Compound.Sequence)tag.Value;

                //copy parts out of sequence
                SetFrom(tag);
                Sequence=new Compound.Sequence();
                Sequence.Values=new AsnValueBase[3];
                Value=Sequence;

                Type=null;
                Version=null;
                EncryptedBytes=null;

                foreach (AsnValueBase val in seq.Values)
                {
                    Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                    ulong expTagNumber=expTag.ExplicitTag.Number;
                    if (expTagNumber==0) //Type
                    {
                        TypeTag=expTag;
                        Type=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==1) //Version
                    {
                        VersionTag=expTag;
                        Version=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==2) //Data
                    {
                        EncryptedBytesTag=expTag;
                        EncryptedBytes=(Raw.OctetString)expTag.Value;
                    }
                    else
                    {
                        Global.RO.Warn("Unknown explicit tag found while parsing EncryptedData: "+expTag);
                    }
                }
            }

            public override long SetBytes(byte []bytes, long dataStart, long dataLength)
            {
                long ret=base.SetBytes(bytes, dataStart, dataLength);

                //pull our parts out
                Type=null;
                Version=null;
                EncryptedBytes=null;

                Sequence=(Compound.Sequence)Value;

                foreach (AsnValueBase v in Sequence.Values)
                {
                    Compound.ExplicitTagLengthValue tlv=(Compound.ExplicitTagLengthValue)v;
                    int tlvExpTagNumber=(int)tlv.ExplicitTag.Number;

                    if (tlvExpTagNumber==0) //type
                    {
                        TypeTag=tlv;
                    }
                    else if (tlvExpTagNumber==1) //version
                    {
                        VersionTag=tlv;
                    }
                    else if (tlvExpTagNumber==2) //data
                    {
                        EncryptedBytesTag=tlv;
                    }
                }

                type=(Raw.Integer)TypeTag.Value;
                version=(Raw.Integer)VersionTag.Value;
                encryptedBytes=(Raw.OctetString)EncryptedBytesTag.Value;

                return ret;
            }
        };

        /// <summary> The time(s) of a last request. This is a tagged value. </summary>
        public class LastRequest //: Compound.TagLengthValue
        {
            //individual last request entry
            public class LastRequestEntry
            {
                public Raw.Integer Type;      //tag 0
                public Time Time;             //tag 1
            };

            //list of last requests
            public LastRequestEntry []LastRequests;

            //
            public override string ToString()
            {
                string s="";
                bool first=true;
                foreach (LastRequestEntry e in LastRequests)
                {
                    if (!first) s+=", ";
                    s+="LastRequest(Type="+e.Type+" Time="+e.Time+")";
                    first=false;
                }
                return s;
            }

            //loads from an asn tag containing the sequence containing everything
            public static LastRequest CreateFromAsn(Compound.TagLengthValue tag)
            {
                if (tag.Tag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
                {
                    throw new KerberosAsnException("LastRequest tag does not contain a sequence.");
                }

                Compound.Sequence listSeq=(Compound.Sequence)tag.Value;

                //go through the list of last requests
                LastRequest req=new LastRequest();
                req.LastRequests=new LastRequestEntry[listSeq.Values.Length];
                for (int listInd=0; listInd<listSeq.Values.Length; ++listInd)
                {
                    Compound.TagLengthValue seqTlv=(Compound.TagLengthValue)listSeq.Values[listInd];
                    Compound.Sequence seq=(Compound.Sequence)seqTlv.Value;

                    //copy parts out of inner sequence
                    LastRequestEntry ent=new LastRequestEntry();
                    ent.Type=null;
                    ent.Time=null;
                    foreach (AsnValueBase val in seq.Values)
                    {
                        Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                        ulong expTagNumber=expTag.ExplicitTag.Number;
                        if (expTagNumber==0) //Type
                        {
                            ent.Type=(Raw.Integer)expTag.Value;
                        }
                        else if (expTagNumber==1) //Time
                        {
                            ent.Time=new Time((Raw.GeneralizedTime)expTag.Value);
                        }
                        else
                        {
                            Global.RO.Warn("Unknown explicit tag found while parsing LastRequest: "+expTag);
                        }

                        req.LastRequests[listInd]=ent;
                    }
                }

                return req;
            }
        };

        /// <summary> A kerberos ticket. This is a tagged value and keeps itself linked together. </summary>
        public class Ticket: Compound.TagLengthValue
        {
            //Values to be encoded
            public Raw.Integer Version            //tag 0
            {
                get { return version; }
                set
                {
                    version=value;
                    VersionTag.Value=value;
                    Sequence.Values[0]=(value==null?null:VersionTag);
                }
            }
            private Raw.Integer version=new Raw.Integer();

            public Raw.GeneralString Realm        //tag 1
            {
                get { return realm; }
                set
                {
                    realm=value;
                    RealmTag.Value=value;
                    Sequence.Values[1]=(value==null?null:RealmTag);
                }
            }
            private Raw.GeneralString realm=new Raw.GeneralString();

            public PrincipalName ServerName       //tag 2
            {
                get { return serverName; }
                set
                {
                    serverName=value;
                    ServerNameTag.SetValueTagLengthValue(value);
                    Sequence.Values[2]=(value==null?null:ServerNameTag);
                }
            }
            private PrincipalName serverName=new PrincipalName();

            public EncryptedTicketBody EncryptedBody  //tag 3
            {
                get { return encryptedBody; }
                set
                {
                    encryptedBody=value;
                    EncryptedBodyTag.SetValueTagLengthValue(value);
                    Sequence.Values[3]=(value==null?null:EncryptedBodyTag);
                }
            }
            private EncryptedTicketBody encryptedBody=new EncryptedTicketBody();

            //glue holding this all together
            public Compound.TagLengthValue SequenceTag=new Compound.TagLengthValue();
            public Compound.Sequence Sequence=new Compound.Sequence();

            public Compound.ExplicitTagLengthValue VersionTag=new Compound.ExplicitTagLengthValue();         //tag 0
            public Compound.ExplicitTagLengthValue RealmTag=new Compound.ExplicitTagLengthValue();           //tag 1
            public Compound.ExplicitTagLengthValue ServerNameTag=new Compound.ExplicitTagLengthValue();      //tag 2
            public Compound.ExplicitTagLengthValue EncryptedBodyTag=new Compound.ExplicitTagLengthValue();   //tag 3

            //
            public Ticket()
            {
                Tag=new Raw.Tag(1, TagClasses.Application, true);
                Value=SequenceTag;

                SequenceTag.Tag=Sequence.GetDefaultTag();
                SequenceTag.Value=Sequence;

                Sequence.Values=new AsnValueBase[4];
                Sequence.Values[0]=VersionTag;
                Sequence.Values[1]=RealmTag;
                Sequence.Values[2]=ServerNameTag;
                Sequence.Values[3]=EncryptedBodyTag;

                VersionTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                VersionTag.ValueTag=Version.GetDefaultTag();
                VersionTag.Value=Version;

                RealmTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                RealmTag.ValueTag=Realm.GetDefaultTag();
                RealmTag.Value=Realm;

                ServerNameTag.ExplicitTag=new Raw.Tag(2, TagClasses.Context, true);
                ServerNameTag.SetValueTagLengthValue(ServerName);

                EncryptedBodyTag.ExplicitTag=new Raw.Tag(3, TagClasses.Context, true);
                EncryptedBodyTag.SetValueTagLengthValue(EncryptedBody);
            }

            //
            public override string ToString()
            {
                string s="";
                s+="Ticket Version: "+Version;
                s+="\nTicket Realm: "+Realm;
                s+="\nTicket ServerName: "+ServerName;
                s+="\nTicket EncryptedBody:\n"+EncryptedBody;

                return s;
            }

            //Loads from an asn tag containing the sequence containing everything.  This does not attempt to decrypt the ticket body.
            public static Ticket CreateFromAsn(Compound.TagLengthValue tag)
            {
                if (tag.Tag.CompareTo(new Raw.Tag(1, TagClasses.Application, true))!=0)
                {
                    throw new KerberosAsnException("Tag is wrong for a ticket: "+tag);
                }

                Compound.TagLengthValue seqTag=(Compound.TagLengthValue)tag.Value;
                Compound.Sequence seq=(Compound.Sequence)seqTag.Value;

                //copy parts to top level glue and values
                Ticket t=new Ticket();

                t.SetFrom(tag);

                t.SequenceTag=seqTag;
                t.Sequence=seq;

                //copy parts out of sequence
                foreach (AsnValueBase val in seq.Values)
                {
                    Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                    ulong expTagNumber=expTag.ExplicitTag.Number;
                    if (expTagNumber==0) //Version
                    {
                        t.VersionTag=expTag;
                        t.Version=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==1) //Realm
                    {
                        t.RealmTag=expTag;
                        t.Realm=(Raw.GeneralString)expTag.Value;
                    }
                    else if (expTagNumber==2) //ServerName
                    {
                        t.ServerNameTag=expTag;
                        t.ServerName=PrincipalName.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else if (expTagNumber==3) //EncryptedData
                    {
                        t.EncryptedBodyTag=expTag;
                        EncryptedTicketBody etb=new EncryptedTicketBody();
                        etb.SetFromAsn(expTag.GetValueTagLengthValue());
                        t.EncryptedBody=etb;
                    }
                    else
                    {
                        Global.RO.Warn("Unknown explicit tag found while parsing Ticket: "+expTag);
                    }
                }

                return t;
            }
        };

        /// <summary> The body of kerberos ticket, which is encrypted when stored inside a ticket. This keeps itself linked together. </summary>
        public class EncryptedTicketBody: EncryptedData, IContainsEncryptedAsn
        {
            //data used to build the request
            public KerberosFlags      TicketFlags       //tag 0
            {
                get { return ticketFlags; }
                set
                {
                    ticketFlags=value;
                    TicketFlagsTag.Value=ticketFlags;
                    OverallSequence.Values[0]=(value==null?null:TicketFlagsTag);
                }
            }
            private KerberosFlags ticketFlags;

            public EncryptionKey      Key               //tag 1
            {
                get { return key; }
                set
                {
                    key=value;
                    KeyTag.SetValueTagLengthValue(key);
                    OverallSequence.Values[1]=(value==null?null:KeyTag);
                }
            }
            private EncryptionKey      key;

            public Raw.GeneralString  ClientRealm       //tag 2
            {
                get { return clientRealm; }
                set
                {
                    clientRealm=value;
                    ClientRealmTag.Value=clientRealm;
                    OverallSequence.Values[2]=(value==null?null:ClientRealmTag);
                }
            }
            private Raw.GeneralString  clientRealm;

            public PrincipalName      ClientName        //tag 3
            {
                get { return clientName; }
                set
                {
                    clientName=value;
                    ClientNameTag.SetValueTagLengthValue(clientName);
                    OverallSequence.Values[3]=(value==null?null:ClientNameTag);
                }
            }
            private PrincipalName      clientName;

            public TransitedEncoding  Transite          //tag 4
            {
                get { return transite; }
                set
                {
                    transite=value;
                    TransiteTag.SetValueTagLengthValue(transite);
                    OverallSequence.Values[4]=(value==null?null:TransiteTag);
                }
            }
            private TransitedEncoding  transite;

            public Time               AuthTime          //tag 5
            {
                get { return authTime; }
                set
                {
                    authTime=value;
                    AuthTimeTag.Value=authTime;
                    OverallSequence.Values[5]=(value==null?null:AuthTimeTag);
                }
            }
            private Time               authTime;

            public Time               StartTime         //tag 6  (optional)
            {
                get { return startTime; }
                set
                {
                    startTime=value;
                    StartTimeTag.Value=startTime;
                    OverallSequence.Values[6]=(value==null?null:StartTimeTag);
                }
            }
            private Time               startTime;

            public Time               EndTime           //tag 7
            {
                get { return endTime; }
                set
                {
                    endTime=value;
                    EndTimeTag.Value=endTime;
                    OverallSequence.Values[7]=(value==null?null:EndTimeTag);
                }
            }
            private Time               endTime;

            public Time               FinalRenewalTime  //tag 8  (optional)
            {
                get { return finalRenewalTime; }
                set
                {
                    finalRenewalTime=value;
                    FinalRenewalTimeTag.Value=finalRenewalTime;
                    OverallSequence.Values[8]=(value==null?null:FinalRenewalTimeTag);
                }
            }
            private Time               finalRenewalTime;

            public HostAddress        ClientAddress     //tag 9  (optional)  //TODO
            {
                get { return clientAddress; }
                set
                {
                    clientAddress=value;
                    ClientAddressTag.Value=clientAddress;
                    OverallSequence.Values[9]=(value==null?null:ClientAddressTag);
                }
            }
            private HostAddress        clientAddress;

            public AuthorizationData  AuthorizationData //tag 10 (optional)
            {
                get { return authorizationData; }
                set
                {
                    authorizationData=value;
                    AuthorizationDataTag.SetValueTagLengthValue(authorizationData);
                    OverallSequence.Values[10]=(value==null?null:AuthorizationDataTag);
                }
            }
            private AuthorizationData  authorizationData;

            //asn glue (TLVs and Sequences) that connect the above data into a hierarchy
            public Compound.ExplicitTagLengthValue OverallTag=new Compound.ExplicitTagLengthValue();
            public Compound.Sequence OverallSequence=new Compound.Sequence();
            public Compound.ExplicitTagLengthValue TicketFlagsTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue KeyTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue ClientRealmTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue ClientNameTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue TransiteTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue AuthTimeTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue StartTimeTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue EndTimeTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue FinalRenewalTimeTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue ClientAddressTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue AuthorizationDataTag=new Compound.ExplicitTagLengthValue();

            //Key used to encrypt and decrypt the ticket
            public byte []EncryptionKey;

            public EncryptedTicketBody()
            {
                OverallTag.ExplicitTag=new Raw.Tag(3, TagClasses.Application, true);
                OverallTag.ValueTag=new Raw.Tag(16, TagClasses.Universal, true);
                OverallTag.Value=OverallSequence;

                OverallSequence.Values=new AsnValueBase[11];

                TicketFlagsTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                TicketFlagsTag.ValueTag=(new KerberosFlags()).GetDefaultTag();

                KeyTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                KeyTag.ValueTag=new Raw.Tag(0x10, TagClasses.Universal, false);

                ClientRealmTag.ExplicitTag=new Raw.Tag(2, TagClasses.Context, true);
                ClientRealmTag.ValueTag=(new Raw.GeneralString()).GetDefaultTag();

                ClientNameTag.ExplicitTag=new Raw.Tag(3, TagClasses.Context, true);
                ClientNameTag.ValueTag=new Raw.Tag(0x10, TagClasses.Universal, false);

                TransiteTag.ExplicitTag=new Raw.Tag(4, TagClasses.Context, true);
                TransiteTag.ValueTag=new Raw.Tag(0x10, TagClasses.Universal, false);

                AuthTimeTag.ExplicitTag=new Raw.Tag(5, TagClasses.Context, true);
                AuthTimeTag.ValueTag=(new Time()).GetDefaultTag();

                StartTimeTag.ExplicitTag=new Raw.Tag(6, TagClasses.Context, true);
                StartTimeTag.ValueTag=(new Time()).GetDefaultTag();

                EndTimeTag.ExplicitTag=new Raw.Tag(7, TagClasses.Context, true);
                EndTimeTag.ValueTag=(new Time()).GetDefaultTag();

                FinalRenewalTimeTag.ExplicitTag=new Raw.Tag(8, TagClasses.Context, true);
                FinalRenewalTimeTag.ValueTag=(new Time()).GetDefaultTag();

                ClientAddressTag.ExplicitTag=new Raw.Tag(9, TagClasses.Context, true);
                ClientAddressTag.ValueTag=new Raw.Tag(0x10, TagClasses.Universal, false); //TODO

                AuthorizationDataTag.ExplicitTag=new Raw.Tag(10, TagClasses.Context, true);
                AuthorizationDataTag.ValueTag=new Raw.Tag(0x10, TagClasses.Universal, false);
            }

            public void Encrypt()
            {
                byte []rawBytes=OverallTag.GetBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncrypt(rawBytes, EncryptionKey, KdcCrypto.TICKET_SALT);
            }

            public void Decrypt()
            {
                //decrypt and parse
                byte []decryptedBytes;
                decryptedBytes=KdcCrypto.RC4HMACDecrypt(EncryptedBytes.Bytes, EncryptionKey, KdcCrypto.TICKET_SALT);

                long bytesUsed;
                AsnValueBase bodyAsn=Compound.AsnValueParser.Parse(decryptedBytes, 0, decryptedBytes.Length, out bytesUsed);
                if (bytesUsed!=(long)decryptedBytes.Length)
                {
                    throw new KerberosAsnException("Not all bytes in an encrypted ticket body were used.");
                }

                //set
                Compound.ExplicitTagLengthValue bodyTlv=(Compound.ExplicitTagLengthValue)bodyAsn;
                SetInnerAsn(bodyTlv);
            }

            public AsnValueBase GetInnerAsn()
            {
                return OverallTag;
            }

            //Loads values from an asn tag containing the sequence containing everything.
            public void SetInnerAsn(AsnValueBase asn)
            {
                Compound.ExplicitTagLengthValue outterTag=asn as Compound.ExplicitTagLengthValue;
                if (outterTag==null)
                {
                    throw new KerberosAsnException("EncryptedTicketBody must start with an explicit tag-length-value.");
                }

                if (outterTag.ExplicitTag.CompareTo(new Raw.Tag(3, TagClasses.Application, true))!=0)
                {
                    throw new KerberosAsnException("Application Tag is wrong for encrypted ticket body: "+outterTag.ExplicitTag);
                }

                if (outterTag.ValueTag.CompareTo(new Raw.Tag(16, TagClasses.Universal, true))!=0)
                {
                    throw new KerberosAsnException("Value Tag is wrong for encrypted ticket body: "+outterTag.ValueTag);
                }

                Compound.Sequence seq=(Compound.Sequence)outterTag.Value;

                //copy the parts
                OverallSequence=new Compound.Sequence();
                OverallSequence.Values=new AsnValueBase[11];
                OverallTag.SetFrom(outterTag);

                TicketFlags=null;
                Key=null;
                ClientRealm=null;
                ClientName=null;
                Transite=null;
                AuthTime=null;
                StartTime=null;
                EndTime=null;
                FinalRenewalTime=null;
                ClientAddress=null;
                AuthorizationData=null;

                foreach (AsnValueBase val in seq.Values)
                {
                    Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                    ulong expTagNumber=expTag.ExplicitTag.Number;
                    if (expTagNumber==0) //Ticket Flags
                    {
                        TicketFlagsTag=expTag;
                        TicketFlags=new KerberosFlags((Raw.BitString)expTag.Value);
                    }
                    else if (expTagNumber==1) //Key
                    {
                        KeyTag=expTag;
                        Key=Kerberos.EncryptionKey.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else if (expTagNumber==2) //Client Realm
                    {
                        ClientRealmTag=expTag;
                        ClientRealm=(Raw.GeneralString)expTag.Value;
                    }
                    else if (expTagNumber==3) //Client Name
                    {
                        ClientNameTag=expTag;
                        ClientName=PrincipalName.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else if (expTagNumber==4) //Transisted
                    {
                        TransiteTag=expTag;
                        Transite=TransitedEncoding.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else if (expTagNumber==5) //Auth Time
                    {
                        AuthTimeTag=expTag;
                        AuthTime=new Time((Raw.GeneralizedTime)expTag.Value);
                    }
                    else if (expTagNumber==6) //Start Time
                    {
                        StartTimeTag=expTag;
                        StartTime=new Time((Raw.GeneralizedTime)expTag.Value);
                    }
                    else if (expTagNumber==7) //End Time
                    {
                        EndTimeTag=expTag;
                        EndTime=new Time((Raw.GeneralizedTime)expTag.Value);
                    }
                    else if (expTagNumber==8) //Final Renewal Time
                    {
                        FinalRenewalTimeTag=expTag;
                        FinalRenewalTime=new Time((Raw.GeneralizedTime)expTag.Value);
                    }
                    else if (expTagNumber==9) //Client Address
                    {
                        //TODO:
                        ClientAddress=new HostAddress();
                    }
                    else if (expTagNumber==10) //Authorization Data
                    {
                        AuthorizationDataTag=expTag;
                        AuthorizationData=AuthorizationData.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else
                    {
                        Global.RO.Warn("Unknown explicit tag found while parsing EncryptedTicketBody: "+expTag);
                    }
                }
            }

            //
            public override string ToString()
            {
                if (ClientName==null) //not decrypted
                {
                    return base.ToString();
                }

                string s="";
                s+="EncTicket TicketFlags: "+TicketFlags;
                s+="\nEncTicket Key: "+Key;
                s+="\nEncTicket ClientRealm: "+ClientRealm;
                s+="\nEncTicket ClientName: "+ClientName;
                s+="\nEncTicket Transited: "+Transite;
                s+="\nEncTicket AuthTime: "+AuthTime;
                s+="\nEncTicket StartTime: "+StartTime;
                s+="\nEncTicket EndTime: "+EndTime;
                s+="\nEncTicket FinalRenewalTime: "+FinalRenewalTime;
                s+="\nEncTicket ClientAddress: "+ClientAddress;
                s+="\nEncTicket AuthorizationData: "+AuthorizationData;

               return s;
            }
        };

        /// <summary> Data about previous realm authentication. This is a tagged value and keeps itself linked together. </summary>
        public class TransitedEncoding: CommonTypeDataSequence
        {
            public static TransitedEncoding CreateFromAsn(Compound.TagLengthValue tag)
            {
                return CommonTypeDataSequence.CreateFromAsn<TransitedEncoding>(tag);
            }

            public override string ToString()
            {
                string s="";
                s+="Type("+Type+") ";
                //the contents here is normally just a string... so let's pretend.
                Raw.GeneralString gs=new Raw.GeneralString();
                gs.Bytes=Data.Bytes;
                s+="Contents("+(Data==null?"":gs.String)+")";
                return s;
            }
        };

        /// <summary> A kerberos Authenticator structure. </summary>
        public class Authenticator: Compound.ExplicitTagLengthValue
        {
            //values present in this structure
            public Raw.Integer Version    //tag 0      //normally 5
            {
                get { return version; }
                set
                {
                    version=value;
                    VersionTag.Value=value;
                    MainSequence.Values[0]=(value==null?null:VersionTag);
                }
            }
            private Raw.Integer version=new Raw.Integer();

            public Raw.GeneralString Realm //tag 1
            {
                get { return realm; }
                set
                {
                    realm=value;
                    RealmTag.Value=value;
                    MainSequence.Values[1]=(value==null?null:RealmTag);
                }
            }
            private Raw.GeneralString realm=new Raw.GeneralString();

            public PrincipalName ClientName //tag 2
            {
                get { return clientName; }
                set
                {
                    clientName=value;
                    ClientNameTag.SetValueTagLengthValue(value);
                    MainSequence.Values[2]=(value==null?null:ClientNameTag);
                }
            }
            private PrincipalName clientName=new PrincipalName();

            public Checksum Checksum //tag 3 (optional)
            {
                get { return checksum; }
                set
                {
                    checksum=value;
                    ChecksumTag.Value=value;
                    MainSequence.Values[3]=(value==null?null:ChecksumTag);
                }
            }
            private Checksum checksum=null;

            public Raw.Integer ClientTimeMicroseconds    //tag 4
            {
                get { return clientTimeMicroseconds; }
                set
                {
                    clientTimeMicroseconds=value;
                    ClientTimeMicrosecondsTag.Value=value;
                    MainSequence.Values[4]=(value==null?null:ClientTimeMicrosecondsTag);
                }
            }
            private Raw.Integer clientTimeMicroseconds=new Raw.Integer();

            public Raw.GeneralizedTime ClientTime    //tag 5
            {
                get { return clientTime; }
                set
                {
                    clientTime=value;
                    ClientTimeTag.Value=value;
                    MainSequence.Values[5]=(value==null?null:ClientTimeTag);
                }
            }
            private Raw.GeneralizedTime clientTime=new Raw.GeneralizedTime();

            public EncryptionKey SubKey //tag 6 (optional)
            {
                get { return subKey; }
                set
                {
                    subKey=value;
                    SubKeyTag.Value=value;
                    MainSequence.Values[6]=(value==null?null:SubKeyTag);
                }
            }
            public EncryptionKey subKey;

            public Raw.Integer SequenceNumber    //tag 7 (optional)
            {
                get { return sequenceNumber; }
                set
                {
                    sequenceNumber=value;
                    SequenceNumberTag.Value=value;
                    MainSequence.Values[7]=(value==null?null:SequenceNumberTag);
                }
            }
            private Raw.Integer sequenceNumber=new Raw.Integer();

            public AuthorizationData AuthorizationData  //tag 8 (optional)
            {
                get { return authorizationData; }
                set
                {
                    authorizationData=value;
                    AuthorizationDataTag.SetValueTagLengthValue(value);
                    MainSequence.Values[8]=(value==null?null:AuthorizationDataTag);
                }
            }
            private AuthorizationData authorizationData=null;

            //glue used to hold the above data together
            public Compound.Sequence MainSequence=new Compound.Sequence();
            public Compound.ExplicitTagLengthValue VersionTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue RealmTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue ClientNameTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue ChecksumTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue ClientTimeMicrosecondsTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue ClientTimeTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue SubKeyTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue SequenceNumberTag=new Compound.ExplicitTagLengthValue();
            public Compound.ExplicitTagLengthValue AuthorizationDataTag=new Compound.ExplicitTagLengthValue();

            //
            public Authenticator()
            {
                ExplicitTag=new Raw.Tag(2, TagClasses.Application, true);
                ValueTag=MainSequence.GetDefaultTag();
                Value=MainSequence;

                version.Int64=5;

                MainSequence.Values=new AsnValueBase[9];
                MainSequence.Values[0]=VersionTag;
                MainSequence.Values[1]=RealmTag;
                MainSequence.Values[2]=ClientNameTag;
                MainSequence.Values[3]=null;
                MainSequence.Values[4]=ClientTimeMicrosecondsTag;
                MainSequence.Values[5]=ClientTimeTag;
                MainSequence.Values[6]=null;
                MainSequence.Values[7]=SequenceNumberTag;
                MainSequence.Values[8]=null;

                VersionTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                VersionTag.ValueTag=version.GetDefaultTag();
                VersionTag.Value=version;

                RealmTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                RealmTag.ValueTag=realm.GetDefaultTag();
                RealmTag.Value=realm;

                ClientNameTag.ExplicitTag=new Raw.Tag(2, TagClasses.Context, true);
                ClientNameTag.SetValueTagLengthValue(clientName);

                ChecksumTag.ExplicitTag=new Raw.Tag(3, TagClasses.Context, true);
                ChecksumTag.ValueTag=(new Compound.Sequence()).GetDefaultTag();

                ClientTimeMicrosecondsTag.ExplicitTag=new Raw.Tag(4, TagClasses.Context, true);
                ClientTimeMicrosecondsTag.ValueTag=clientTimeMicroseconds.GetDefaultTag();
                ClientTimeMicrosecondsTag.Value=clientTimeMicroseconds;

                ClientTimeTag.ExplicitTag=new Raw.Tag(5, TagClasses.Context, true);
                ClientTimeTag.ValueTag=clientTime.GetDefaultTag();
                ClientTimeTag.Value=clientTime;

                SubKeyTag.ExplicitTag=new Raw.Tag(6, TagClasses.Context, true);
                SubKeyTag.ValueTag=(new Compound.Sequence()).GetDefaultTag();

                SequenceNumberTag.ExplicitTag=new Raw.Tag(7, TagClasses.Context, true);
                SequenceNumberTag.ValueTag=sequenceNumber.GetDefaultTag();
                SequenceNumberTag.Value=sequenceNumber;

                AuthorizationDataTag.ExplicitTag=new Raw.Tag(8, TagClasses.Context, true);
                AuthorizationDataTag.ValueTag=(new Compound.Sequence()).GetDefaultTag();
            }

            //loads from an asn tag containing the sequence containing everything
            public static Authenticator CreateFromAsn(Compound.ExplicitTagLengthValue tag)
            {
                if (tag.ValueTag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
                {
                    throw new KerberosAsnException("Authenticator tag does not contain a sequence.");
                }

                Compound.Sequence seq=(Compound.Sequence)tag.Value;

                //copy parts out of sequence
                Authenticator auth=new Authenticator();
                auth.Version=null;
                auth.Realm=null;
                auth.ClientName=null;
                auth.Checksum=null;
                auth.ClientTimeMicroseconds=null;
                auth.ClientTime=null;
                auth.SubKey=null;
                auth.SequenceNumber=null;
                auth.AuthorizationData=null;

                auth.MainSequence=new Compound.Sequence();
                auth.MainSequence.Values=new AsnValueBase[9];
                auth.SetFrom(tag);
                auth.Value=auth.MainSequence;

                foreach (AsnValueBase val in seq.Values)
                {
                    Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                    ulong expTagNumber=expTag.ExplicitTag.Number;
                    if (expTagNumber==0) //Version
                    {
                        auth.VersionTag=expTag;
                        auth.Version=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==1) //Realm
                    {
                        auth.RealmTag=expTag;
                        auth.Realm=(Raw.GeneralString)expTag.Value;
                    }
                    else if (expTagNumber==2) //ClientName
                    {
                        auth.ClientNameTag=expTag;
                        auth.ClientName=PrincipalName.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else if (expTagNumber==3) //Checksum
                    {
                        auth.ChecksumTag=expTag;
                        auth.Checksum=(Checksum)Checksum.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else if (expTagNumber==4) //ClientTimeMicroseconds
                    {
                        auth.ClientTimeMicrosecondsTag=expTag;
                        auth.ClientTimeMicroseconds=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==5) //ClientTime
                    {
                        auth.ClientTimeTag=expTag;
                        auth.ClientTime=(Raw.GeneralizedTime)expTag.Value;
                    }
                    else if (expTagNumber==6) //SubKey
                    {
                        auth.SubKeyTag=expTag;
                        auth.SubKey=Kerberos.EncryptionKey.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else if (expTagNumber==7) //SequenceNumber
                    {
                        auth.SequenceNumberTag=expTag;
                        auth.SequenceNumber=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==8) //AuthorizationData
                    {
                        auth.AuthorizationDataTag=expTag;
                        auth.AuthorizationData=Kerberos.AuthorizationData.CreateFromAsn(expTag.GetValueTagLengthValue());
                    }
                    else
                    {
                        Global.RO.Warn("Unknown explicit tag found while parsing authenticator: "+expTag);
                    }
                }

                return auth;
            }

            public override string ToString()
            {
                string s="";
                s+="Authenticator Version: "+Version;
                s+="\nAuthenticator Realm: "+Realm;
                s+="\nAuthenticator ClientName: "+ClientName;
                s+="\nAuthenticator Checksum: "+Checksum;
                s+="\nAuthenticator ClientTimeMicroseconds: "+ClientTimeMicroseconds;
                s+="\nAuthenticator ClientTime: "+ClientTime;
                s+="\nAuthenticator SubKey: "+SubKey;
                s+="\nAuthenticator SequenceNumber: "+SequenceNumber;
                s+="\nAuthenticator AuthorizationData: "+AuthorizationData;
                return s;
            }
        };

        /// <summary> A kerberos Authenticator structure, encrypted. </summary>
        public class EncryptedAuthenticator: EncryptedData, IContainsEncryptedAsn
        {
            //The authenticator
            public Authenticator Authenticator;

            //encryption key used to encrypt and decrypt
            public byte []EncryptionKey;

            public void Decrypt()
            {
                byte []asnBytes=KdcCrypto.RC4HMACDecrypt(EncryptedBytes.Bytes, EncryptionKey, KdcCrypto.TGS_REQ_AP_REQ_AUTH_SALT);

                long bytesUsed;
                AsnValueBase asn=Compound.AsnValueParser.Parse(asnBytes, 0, asnBytes.Length, out bytesUsed);
                if (bytesUsed!=(long)asnBytes.Length)
                {
                    throw new KerberosAsnException("Not all bytes in an encrypted authenticator were used.");
                }

                Compound.ExplicitTagLengthValue etlv=(Compound.ExplicitTagLengthValue)asn;
                Authenticator=Kerberos.Authenticator.CreateFromAsn(etlv);
            }

            //encrypts Authenticator to EncryptedAuthenticator
            public void Encrypt()
            {
                byte []rawBytes=Authenticator.GetBytes();
                EncryptedBytes.Bytes=KdcCrypto.RC4HMACEncrypt(rawBytes, EncryptionKey, KdcCrypto.TGS_REQ_AP_REQ_AUTH_SALT);
            }

            public AsnValueBase GetInnerAsn()
            {
                return Authenticator;
            }

            public override string ToString()
            {
                if (Authenticator==null) //not decrypted or set
                {
                    return base.ToString();
                }

                return Authenticator.ToString();
            }
        };

        /// <summary> Authorization Data.  This is used as part of an authenticator, or inside the encrypted part of a ticket for the service to return data back to itself. </summary>
        public class AuthorizationData: Compound.TagLengthValue
        {
            public Compound.Sequence List //this is a sequence of CommonTypeDataSequence
            {
                get { return list; }
                set
                {
                    Value=value;
                    list=value;
                }
            }
            private Compound.Sequence list=new Compound.Sequence();

            //
            public AuthorizationData()
            {
                Tag=list.GetDefaultTag();
                Value=list;
            }

            public static AuthorizationData CreateFromAsn(Compound.TagLengthValue tag)
            {
                //check outter sequence tag
                if (tag.Tag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
                {
                    throw new KerberosAsnException("Tag does not contain a sequence to parse an AuthorizationData from.");
                }

                Compound.Sequence seq=(Compound.Sequence)tag.Value;

                //parse each one as CommonTypeDataSequence
                AuthorizationData ad=new AuthorizationData();
                ad.List.Values=new CommonTypeDataSequence[seq.Values.Length];

                ad.SetFrom(tag);
                ad.Value=ad.List;

                for (int i=0; i<seq.Values.Length; ++i)
                {
                    Compound.TagLengthValue tlv=(Compound.TagLengthValue)seq.Values[i];
                    ad.List.Values[i]=CommonTypeDataSequence.CreateFromAsn<CommonTypeDataSequence>(tlv);
                }

                return ad;
            }

            public override string ToString()
            {
                string s="";
                if (list!=null)
                {
                    foreach (AsnValueBase vb in list.Values)
                    {
                        s+="\nAD "+vb;
                    }
                }

                return s;
            }
        };

        /// <summary> A checksum. </summary>
        public class Checksum: CommonTypeDataSequence
        {
            public static Checksum CreateFromAsn(Compound.TagLengthValue tag)
            {
                return CommonTypeDataSequence.CreateFromAsn<Checksum>(tag);
            }
        };

        /// <summary> A sequencey with tag 0 for an integer Type and tag 1 for octet string Data.  This construct is a recurring theme, so this is just a common base class. </summary>
        public class CommonTypeDataSequence: Compound.TagLengthValue
        {
            //Values to be encoded
            public Raw.Integer Type      //tag 0
            {
                get { return type; }
                set
                {
                    type=value;
                    TypeTag.Value=value;
                    Sequence.Values[0]=(value==null?null:TypeTag);
                }
            }
            private Raw.Integer type=new Raw.Integer();

            public Raw.OctetString Data  //tag 1
            {
                get { return data; }
                set
                {
                    data=value;
                    DataTag.Value=value;
                    Sequence.Values[1]=(value==null?null:DataTag);
                }
            }
            private Raw.OctetString data=new Raw.OctetString();

            //glue holding this sequence together
            public Compound.Sequence Sequence=new Compound.Sequence();
            public Compound.ExplicitTagLengthValue TypeTag=new Compound.ExplicitTagLengthValue();    //tag 0
            public Compound.ExplicitTagLengthValue DataTag=new Compound.ExplicitTagLengthValue();    //tag 1

            //
            public CommonTypeDataSequence()
            {
                Tag=Sequence.GetDefaultTag();
                Value=Sequence;

                Sequence.Values=new AsnValueBase[2];
                Sequence.Values[0]=TypeTag;
                Sequence.Values[1]=DataTag;

                TypeTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
                TypeTag.ValueTag=Type.GetDefaultTag();
                TypeTag.Value=Type;

                DataTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
                DataTag.ValueTag=Data.GetDefaultTag();
                DataTag.Value=Data;
            }

            public override string ToString()
            {
                string s="";
                s+="Type("+Type+") ";
                s+="Data("+Data+")";
                return s;
            }

            //loads from an asn tag containing the sequence containing everything
            public static CommonTypeDataSequenceType CreateFromAsn<CommonTypeDataSequenceType>(Compound.TagLengthValue tag) where CommonTypeDataSequenceType:CommonTypeDataSequence, new()
            {
                CommonTypeDataSequenceType ctds=new CommonTypeDataSequenceType();
                ctds.SetFromAsn(tag);
                return ctds;
            }

            public void SetFromAsn(Compound.TagLengthValue tag)
            {
                if (tag.Tag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
                {
                    throw new KerberosAsnException("Tag does not contain a sequence to parse a CommonTypeDataSequence from.");
                }

                Compound.Sequence seq=(Compound.Sequence)tag.Value;

                //copy the parts out
                SetFrom(tag);
                Sequence=new Compound.Sequence();
                Sequence.Values=new AsnValueBase[2];
                Value=Sequence;

                Type=null;
                Data=null;

                foreach (AsnValueBase val in seq.Values)
                {
                    Compound.ExplicitTagLengthValue expTag=(Compound.ExplicitTagLengthValue)val;
                    ulong expTagNumber=expTag.ExplicitTag.Number;
                    if (expTagNumber==0) //Type
                    {
                        TypeTag=expTag;
                        Type=(Raw.Integer)expTag.Value;
                    }
                    else if (expTagNumber==1) //Data
                    {
                        DataTag=expTag;
                        Data=(Raw.OctetString)expTag.Value;
                    }
                    else
                    {
                        Global.RO.Warn("Unknown explicit tag found while parsing CommonTypeDataSequence: "+expTag);
                    }
                }
            }
        };
    }; //class Kerberos
}