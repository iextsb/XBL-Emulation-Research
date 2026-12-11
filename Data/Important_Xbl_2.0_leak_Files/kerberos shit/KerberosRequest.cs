using System.Collections.Generic;
using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    public class HostAddress: AsnBytes
    { //todo...
    };

    /// <summary> Represents a kerberos request (rfc 4120). </summary>
    public class KerberosRequest: Compound.ExplicitTagLengthValue
    {
        // -- data used to build the request

        //KDC Request (contains these and the body below)
        public Raw.Integer            Version;               //request tag 1            //normally always 5
        public Raw.Integer            MessageType;           //request tag 2            //10=as 12=tgs
        public Kerberos.Preauth     []Preauths;              //request tag 3 (optional)

        //KDC Request Body                                   //request tag 4
        public Kerberos.KerberosFlags Options;               //body tag 0
        public Kerberos.PrincipalName ClientName;            //body tag 1
        public Raw.GeneralString      Realm;                 //body tag 2
        public Kerberos.PrincipalName ServerName;            //body tag 3    (optional)
        public Kerberos.Time          FromTime;              //body tag 4    (optional)
        public Kerberos.Time          UntilTime;             //body tag 5
        public Kerberos.Time          FinalRenewalTime;      //body tag 6    (optional)
        public Raw.Integer            NOnce;                 //body tag 7               //SIGNED 32 bit integer range.  Note that the standard says UNSIGNED, but our kerberos server has a long-standing bug in that it expects values in the range of a signed integer instead of an unsigned integer.
        public Raw.Integer          []EncryptionTypes;       //body tag 8
        public HostAddress            HostAddress;           //body tag 9    (optional) //TODO:
        public Kerberos.EncryptedData EncryptedData;         //body tag 10   (optional)
        public Kerberos.Ticket      []Tickets;               //body tag 11   (optional)

        // -- asn glue (TLVs and Sequences) that connect the above data into a hierarchy

        public Compound.Sequence               RequestSequence;      //overall sequence inside the app tag

        public Compound.ExplicitTagLengthValue VersionTag;           //request tag 1
        public Compound.ExplicitTagLengthValue MessageTypeTag;       //request tag 2
        public Compound.ExplicitTagLengthValue PreauthsTag;          //request tag 3
        public Compound.Sequence               PreauthsSequence;

        public Compound.ExplicitTagLengthValue BodyTag;              //request tag 4
        public Compound.Sequence               BodySequence;

        public Compound.ExplicitTagLengthValue OptionsTag;           //body tag 0
        public Compound.ExplicitTagLengthValue ClientNameTag;        //body tag 1
        public Compound.ExplicitTagLengthValue RealmTag;             //body tag 2
        public Compound.ExplicitTagLengthValue ServerNameTag;        //body tag 3
        public Compound.ExplicitTagLengthValue FromTimeTag;          //body tag 4
        public Compound.ExplicitTagLengthValue UntilTimeTag;         //body tag 5
        public Compound.ExplicitTagLengthValue FinalRenewalTimeTag;  //body tag 6
        public Compound.ExplicitTagLengthValue NOnceTag;             //body tag 7
        public Compound.ExplicitTagLengthValue EncryptionTypesTag;   //body tag 8
        public Compound.Sequence               EncryptionTypesSequence;
        public Compound.TagLengthValue       []EncryptionTypeValueTags;
        //public Compound.ExplicitTagLengthValue HostAddressTag;     //body tag 9 //TODO
        public Compound.ExplicitTagLengthValue EncryptedDataTag;     //body tag 10
        public Compound.ExplicitTagLengthValue TicketsTag;           //body tag 11
        public Compound.Sequence               TicketsSequence;

        /// <summary> Creates the above glue components and links all data into a hierarchy then updates length fields.  After this call, GetBytes can be called to produce the actual request to send. </summary>
        public void ConstructRequest()
        {
            //clear all glue
            RequestSequence=null;

            VersionTag=null;
            MessageTypeTag=null;
            PreauthsTag=null;
            PreauthsSequence=null;

            BodyTag=null;
            BodySequence=null;

            OptionsTag=null;
            ClientNameTag=null;
            RealmTag=null;
            ServerNameTag=null;
            FromTimeTag=null;
            UntilTimeTag=null;
            FinalRenewalTimeTag=null;
            NOnceTag=null;
            EncryptionTypesTag=null;
            EncryptionTypesSequence=null;
            EncryptionTypeValueTags=null;
            EncryptedDataTag=null;
            TicketsTag=null;
            TicketsSequence=null;

            //construct glue for components that exist and explicitely tag them... we don't connect them at this point, just create them all
            this.ExplicitTag=new Raw.Tag(10, TagClasses.Application, true);
            RequestSequence=new Compound.Sequence();

            if (Version!=null)
            {
                VersionTag=new Compound.ExplicitTagLengthValue();
                VersionTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
            }

            if (MessageType!=null)
            {
                MessageTypeTag=new Compound.ExplicitTagLengthValue();
                MessageTypeTag.ExplicitTag=new Raw.Tag(2, TagClasses.Context, true);
            }

            if (Preauths!=null)
            {
                PreauthsTag=new Compound.ExplicitTagLengthValue();
                PreauthsTag.ExplicitTag=new Raw.Tag(3, TagClasses.Context, true);
                PreauthsSequence=new Compound.Sequence();
            }

            BodyTag=new Compound.ExplicitTagLengthValue();
            BodyTag.ExplicitTag=new Raw.Tag(4, TagClasses.Context, true);
            BodySequence=new Compound.Sequence();

            if (Options!=null)
            {
                OptionsTag=new Compound.ExplicitTagLengthValue();
                OptionsTag.ExplicitTag=new Raw.Tag(0, TagClasses.Context, true);
            }

            if (ClientName!=null)
            {
                ClientNameTag=new Compound.ExplicitTagLengthValue();
                ClientNameTag.ExplicitTag=new Raw.Tag(1, TagClasses.Context, true);
            }

            if (Realm!=null)
            {
                RealmTag=new Compound.ExplicitTagLengthValue();
                RealmTag.ExplicitTag=new Raw.Tag(2, TagClasses.Context, true);
            }

            if (ServerName!=null)
            {
                ServerNameTag=new Compound.ExplicitTagLengthValue();
                ServerNameTag.ExplicitTag=new Raw.Tag(3, TagClasses.Context, true);
            }

            if (FromTime!=null)
            {
                FromTimeTag=new Compound.ExplicitTagLengthValue();
                FromTimeTag.ExplicitTag=new Raw.Tag(4, TagClasses.Context, true);
            }

            if (UntilTime!=null)
            {
                UntilTimeTag=new Compound.ExplicitTagLengthValue();
                UntilTimeTag.ExplicitTag=new Raw.Tag(5, TagClasses.Context, true);
            }

            if (FinalRenewalTime!=null)
            {
                FinalRenewalTimeTag=new Compound.ExplicitTagLengthValue();
                FinalRenewalTimeTag.ExplicitTag=new Raw.Tag(6, TagClasses.Context, true);
            }

            if (NOnce!=null)
            {
                NOnceTag=new Compound.ExplicitTagLengthValue();
                NOnceTag.ExplicitTag=new Raw.Tag(7, TagClasses.Context, true);
            }

            if (EncryptionTypes!=null)
            {
                EncryptionTypesTag=new Compound.ExplicitTagLengthValue();
                EncryptionTypesTag.ExplicitTag=new Raw.Tag(8, TagClasses.Context, true);
                EncryptionTypesSequence=new Compound.Sequence();
                EncryptionTypeValueTags=new Compound.TagLengthValue[EncryptionTypes.Length];
                for (int i=0; i<EncryptionTypeValueTags.Length; ++i)
                {
                    EncryptionTypeValueTags[i]=new Compound.TagLengthValue();
                }
            }

            if (EncryptedData!=null)
            {
                EncryptedDataTag=new Compound.ExplicitTagLengthValue();
                EncryptedDataTag.ExplicitTag=new Raw.Tag(10, TagClasses.Context, true);
            }

            if (Tickets!=null)
            {
                TicketsTag=new Compound.ExplicitTagLengthValue();
                TicketsTag.ExplicitTag=new Raw.Tag(11, TagClasses.Context, true);
                TicketsSequence=new Compound.Sequence();
            }

            //link data/glue together and recalculate lengths
            Relink();
            RecalculateLengths();
        }

        /// <summary> Links the glue and data into a hierarchy. </summary>
        public void Relink()
        {
            //the outter request container is a sequence
            this.ValueTag=RequestSequence.GetDefaultTag();
            this.Value=RequestSequence;

            //store the parts of the sequence
            List<AsnValueBase> requestSequence=new List<AsnValueBase>();
            {
                if (VersionTag!=null)
                {
                    VersionTag.ValueTag=Version.GetDefaultTag();
                    VersionTag.Value=Version;
                    requestSequence.Add(VersionTag);
                }

                if (MessageTypeTag!=null)
                {
                    MessageTypeTag.ValueTag=MessageType.GetDefaultTag();
                    MessageTypeTag.Value=MessageType;
                    requestSequence.Add(MessageTypeTag);
                }

                if (PreauthsTag!=null)
                {
                    PreauthsTag.ValueTag=PreauthsSequence.GetDefaultTag();
                    PreauthsTag.Value=PreauthsSequence;
                    PreauthsSequence.Values=Preauths;
                    requestSequence.Add(PreauthsTag);
                }

                if (BodyTag!=null)
                {
                    BodyTag.ValueTag=BodySequence.GetDefaultTag();
                    BodyTag.Value=BodySequence;

                    //store the parts of the body
                    List<AsnValueBase> bodySequence=new List<AsnValueBase>();
                    {
                        if (OptionsTag!=null)
                        {
                            OptionsTag.ValueTag=Options.GetDefaultTag();
                            OptionsTag.Value=Options;
                            bodySequence.Add(OptionsTag);
                        }

                        if (ClientNameTag!=null)
                        {
                            ClientNameTag.SetValueTagLengthValue(ClientName);
                            bodySequence.Add(ClientNameTag);
                        }

                        if (RealmTag!=null)
                        {
                            RealmTag.ValueTag=Realm.GetDefaultTag();
                            RealmTag.Value=Realm;
                            bodySequence.Add(RealmTag);
                        }

                        if (ServerNameTag!=null)
                        {
                            ServerNameTag.SetValueTagLengthValue(ServerName);
                            bodySequence.Add(ServerNameTag);
                        }

                        if (FromTimeTag!=null)
                        {
                            FromTimeTag.ValueTag=FromTime.GetDefaultTag();
                            FromTimeTag.Value=FromTime;
                            bodySequence.Add(FromTimeTag);
                        }

                        if (UntilTimeTag!=null)
                        {
                            UntilTimeTag.ValueTag=UntilTime.GetDefaultTag();
                            UntilTimeTag.Value=UntilTime;
                            bodySequence.Add(UntilTimeTag);
                        }

                        if (FinalRenewalTimeTag!=null)
                        {
                            FinalRenewalTimeTag.ValueTag=FinalRenewalTime.GetDefaultTag();
                            FinalRenewalTimeTag.Value=FinalRenewalTime;
                            bodySequence.Add(FinalRenewalTimeTag);
                        }

                        if (NOnceTag!=null)
                        {
                            NOnceTag.ValueTag=NOnce.GetDefaultTag();
                            NOnceTag.Value=NOnce;
                            bodySequence.Add(NOnceTag);
                        }

                        if (EncryptionTypesTag!=null)
                        {
                            EncryptionTypesTag.ValueTag=EncryptionTypesSequence.GetDefaultTag();
                            EncryptionTypesTag.Value=EncryptionTypesSequence;

                            for (int i=0; i<EncryptionTypes.Length; ++i)
                            {
                                EncryptionTypeValueTags[i].Tag=EncryptionTypes[i].GetDefaultTag();
                                EncryptionTypeValueTags[i].Value=EncryptionTypes[i];
                            }

                            EncryptionTypesSequence.Values=EncryptionTypeValueTags;

                            bodySequence.Add(EncryptionTypesTag);
                        }

                        if (EncryptedDataTag!=null)
                        {
                            EncryptedDataTag.SetValueTagLengthValue(EncryptedData);
                            bodySequence.Add(EncryptedDataTag);
                        }

                        if (TicketsTag!=null)
                        {
                            TicketsTag.ValueTag=TicketsSequence.GetDefaultTag();
                            TicketsTag.Value=TicketsSequence;
                            TicketsSequence.Values=new AsnValueBase[Tickets.Length];
                            for (int i=0; i<Tickets.Length; ++i)
                            {
                                TicketsSequence.Values[i]=Tickets[i];
                            }
                        }
                    }
                    BodySequence.Values=bodySequence.ToArray();

                    requestSequence.Add(BodyTag);
                }
            }
            RequestSequence.Values=requestSequence.ToArray();
        }

        /// <summary> Recalculates all lengths fields in the hierarchy. </summary>
        public void RecalculateLengths()
        {
            RecalculateLengths(true);
        }

        //
        public override string ToString()
        {
            string s="";

            s+="Version: "+Version;
            s+="\nMessageType: "+MessageType;
            s+="\nPreauths: ";
            if (Preauths!=null)
            {
                foreach (Kerberos.Preauth pa in Preauths)
                {
                    if (pa!=null)
                    {
                        s+="\n"+pa.ToString();
                    }
                }
            }
            s+="\nOptions: "+Options;
            s+="\nClientName: "+ClientName;
            s+="\nRealm: "+Realm;
            s+="\nServerName: "+ServerName;
            s+="\nFromTime: "+FromTime;
            s+="\nUntilTime: "+UntilTime;
            s+="\nFinalRenewalTime: "+FinalRenewalTime;
            s+="\nNOnce: "+NOnce;
            s+="\nEncryptionTypes: ";
            if (EncryptionTypes!=null)
            {
                bool first=true;
                foreach (Raw.Integer i in EncryptionTypes)
                {
                    if (!first) s+=", ";
                    s+=i;
                    first=false;
                }
            }
            s+="\nHostAddress: "+HostAddress;
            s+="\nEncryptedData: "+EncryptedData;
            s+="\nTickets: ";
            if (Tickets!=null)
            {
                foreach (Kerberos.Ticket t in Tickets)
                {
                    s+=t+"\n";
                }
            }

            return s;
        }
    };

}
