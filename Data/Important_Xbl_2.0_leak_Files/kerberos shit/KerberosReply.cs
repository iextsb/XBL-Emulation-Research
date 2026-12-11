using System.Collections.Generic;
using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary> Represents a kerberos reply (rfc 4120). </summary>
    public partial class KerberosReply
    {
        public Raw.Integer            Version;               //tag 0             //normally always 5
        public Raw.Integer            MessageType;           //tag 1             //11=as 13=tgs
        public Kerberos.Preauth     []Preauths;              //tag 2 (optional)  //TODO: we need to parse these into the specific preauths still...
        public Raw.GeneralString      ClientRealm;           //tag 3
        public Kerberos.PrincipalName ClientName;            //tag 4
        public Kerberos.Ticket        Ticket;                //tag 5
        public Kerberos.EncryptedData EncryptedData;         //tag 6             //contains the KerberosReplyBody

        //This can be set by calling DecryptBody.  It holds the decrypted version of the encrypted portion of the reply.
        public KerberosReplyBody      Body;
    };

    /// <summary> Portion of the reply contained within the EncryptedData field of a KerberosReply. </summary>
    public partial class KerberosReplyBody
    {
        public Kerberos.EncryptionKey Key;                   //tag 0
        public Kerberos.LastRequest   LastRequest;           //tag 1
        public Raw.Integer            NOnce;                 //tag 2             //SIGNED 32 bit integer range.  Note that the standard says UNSIGNED, but our kerberos server has a long-standing bug in that it expects values in the range of a signed integer instead of an unsigned integer.
        public Kerberos.Time          KeyExpiration;         //tag 3  (optional)
        public Kerberos.KerberosFlags TicketFlags;           //tag 4
        public Kerberos.Time          AuthTime;              //tag 5
        public Kerberos.Time          StartTime;             //tag 6  (optional)
        public Kerberos.Time          EndTime;               //tag 7
        public Kerberos.Time          FinalRenewalTime;      //tag 8  (optional)
        public Raw.GeneralString      ServerRealm;           //tag 9
        public Kerberos.PrincipalName ServerName;            //tag 10
        public HostAddress            ClientAddress;         //tag 11 (optional) //TODO:
    };

    //functions in KerberosReply
    public partial class KerberosReply
    {
        /// <summary> Walks through an asn tree containing a kerberos reply and creates a KerberosReply using the data from the tree.  This does not validate the presence of all fields.  This also does not decrypt anything. </summary>
        public static ReplyType CreateFromAsn<ReplyType>(AsnValueBase asnTree) where ReplyType:KerberosReply, new()
        {
            //Extract the overall application tag for a reply and its sequence
            Compound.ExplicitTagLengthValue mainAppTag=asnTree as Compound.ExplicitTagLengthValue;
            Compound.Sequence mainAppSequence;
            if (mainAppTag==null)
            {
                throw new KerberosAsnException("Overall kdc reply is not contained within an ASN explicit tag.");
            }

            ulong mainAppTagNumber=mainAppTag.ExplicitTag.Number;
            if (!(mainAppTagNumber==11 || mainAppTagNumber==13) || mainAppTag.ExplicitTag.Class!=TagClasses.Application || !mainAppTag.ExplicitTag.Constructed) //11=as 13=tgs
            {
                //if the reply is a kerberos error, parse that out instead
                if (mainAppTagNumber==30)
                {
                    try
                    {
                        KerberosError error=KerberosError.CreateFromAsn(asnTree);
                        throw new KerberosErrorException(error, "Failed to parse Kerberos Reply because it was a Kerberos Error instead.");
                    }
                    catch (KerberosErrorException)
                    {
                        throw;
                    }
                    catch (System.Exception e)
                    {
                        throw new KerberosAsnException("Overall kdc reply was a kerberos error, and there was an exception parsing it: "+e);
                    }
                }

                throw new KerberosAsnException("Overall kdc reply has the wrong explicit tag: "+mainAppTag.ExplicitTag.ToString());
            }

            if (mainAppTag.ValueTag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
            {
                throw new KerberosAsnException("Overall kdc reply has the wrong value tag: "+mainAppTag.ValueTag.ToString());
            }

            mainAppSequence=(Compound.Sequence)mainAppTag.Value;

            //step through the main sequence
            ReplyType reply=new ReplyType();
            long lastTagNumber=-1;
            foreach (AsnValueBase seqEntry in mainAppSequence.Values)
            {
                Compound.ExplicitTagLengthValue tag=seqEntry as Compound.ExplicitTagLengthValue;
                if (tag==null)
                {
                    throw new KerberosAsnException("The main sequence in the overall kdc reply has an entry that is not explicitely tagged.");
                }

                ulong tagNumber=tag.ExplicitTag.Number;
                if ((long)tagNumber<=lastTagNumber)
                {
                    throw new KerberosAsnException("Tag numbers are out of order in kdc reply's main sequence.");
                }

                //match the tag number and process it
                if (tagNumber==0) //version
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.Integer()).GetDefaultTag(), tag.ValueTag);
                    reply.Version=(Raw.Integer)tag.Value;
                }
                else if (tagNumber==1) //message type
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.Integer()).GetDefaultTag(), tag.ValueTag);
                    reply.MessageType=(Raw.Integer)tag.Value;
                }
                else if (tagNumber==2) //preauths
                {
                    KerberosReplyHelpers.VerifyTag((new Compound.Sequence()).GetDefaultTag(), tag.ValueTag);
                    Compound.Sequence paSequence=(Compound.Sequence)tag.Value;

                    reply.Preauths=new Kerberos.Preauth[paSequence.Values.Length];
                    for (int i=0; i<reply.Preauths.Length; ++i)
                    {
                        Compound.TagLengthValue paTag=(Compound.TagLengthValue)paSequence.Values[i];
                        Kerberos.Preauth genericPA=Kerberos.Preauth.CreateFromAsn(paTag);
                        reply.Preauths[i]=PreauthHelpers.CreateSpecificPreauth(genericPA);
                    }
                }
                else if (tagNumber==3) //client realm
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralString()).GetDefaultTag(), tag.ValueTag);
                    reply.ClientRealm=(Raw.GeneralString)tag.Value;
                }
                else if (tagNumber==4) //client name
                {
                    reply.ClientName=Kerberos.PrincipalName.CreateFromAsn(tag.GetValueTagLengthValue());
                }
                else if (tagNumber==5) //ticket
                {
                    reply.Ticket=Kerberos.Ticket.CreateFromAsn(tag.GetValueTagLengthValue());
                }
                else if (tagNumber==6) //encrypted data
                {
                    reply.EncryptedData=Kerberos.EncryptedData.CreateFromAsn(tag.GetValueTagLengthValue());
                }
                else
                {
                    Global.RO.Warn("Unhandled tag number in KerberosReply: "+tagNumber);
                }
            }

            reply.AfterCreatefromAsn();
            return reply;
        }

        /// <summary> Decrypts the contents of EncryptedData and stores it in Body. </summary>
        public void DecryptBody(byte []key)
        {
            if (EncryptedData==null)
            {
                throw new KerberosAsnException("There is no encrypted data in the reply.");
            }

            //pick salt type then decrypt it
            uint saltType;
            //BUG: our server incorrectly always uses the TGS salt, even in the AS case.
            saltType=KdcCrypto.TGS_REP_SALT;
            /*int messageType=(int)(MessageType.Int64);
            if (messageType==11) //as
            {
                saltType=KdcCrypto.AS_REP_SALT;
            }
            else if (messageType==13) //tgs
            {
                saltType=KdcCrypto.TGS_REP_SALT;
            }
            else
            {
                Global.RO.Warn("Unknown message type("+messageType+") during DecryptReply, so using AS salt");
                saltType=KdcCrypto.AS_REP_SALT;
            }*/

            byte []decryptedBytes=KdcCrypto.RC4HMACDecrypt(EncryptedData.EncryptedBytes.Bytes, key, saltType);

            //parse it to asn and fill in the encrypted reply
            long bytesUsed;
            AsnValueBase bodyAsn=Compound.AsnValueParser.Parse(decryptedBytes, 0, decryptedBytes.Length, out bytesUsed);
            if (bytesUsed!=(long)decryptedBytes.Length)
            {
                throw new KerberosAsnException("Not all bytes in an encrypted reply were used.");
            }

            Body=KerberosReplyBody.CreateFromAsn(bodyAsn);
        }

        //used by derived classes, called after a reply has been build from asn
        protected virtual void AfterCreatefromAsn()
        {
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
                    s+="\n"+pa.ToString();
                }
            }
            s+="\nClientRealm: "+ClientRealm;
            s+="\nClientName: "+ClientName;

            if (Ticket==null)
            {
                s+="\nTicket: ";
            }
            else
            {
                s+="\n"+Ticket;
            }

            if (EncryptedData==null || Body==null)
            {
                s+="\nEncryptedData: "+EncryptedData;
            }
            else
            {
                s+="\n"+Body;
            }

            return s;
        }
    }; //KerberosReply

    public partial class KerberosReplyBody
    {
        /// <summary> Walks through an asn tree containing a kerberos reply body and creates a KerberosReplyBody using the data from the tree.  This does not validate the presence of all fields. </summary>
        public static KerberosReplyBody CreateFromAsn(AsnValueBase asnTree)
        {
            //Extract the overall application tag for a body and its sequence
            Compound.ExplicitTagLengthValue mainBodyTag=asnTree as Compound.ExplicitTagLengthValue;
            Compound.Sequence mainBodySequence;
            if (mainBodyTag==null)
            {
                throw new KerberosAsnException("Kdc reply body is not contained within an ASN explicit tag.");
            }

            ulong mainBodyTagNumber=mainBodyTag.ExplicitTag.Number;
            if (!(mainBodyTagNumber==25 || mainBodyTagNumber==26) || mainBodyTag.ExplicitTag.Class!=TagClasses.Application || !mainBodyTag.ExplicitTag.Constructed) //25=as 26=tgs
            {
                throw new KerberosAsnException("Kdc reply body has the wrong explicit tag: "+mainBodyTag.ExplicitTag);
            }

            if (mainBodyTag.ValueTag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
            {
                throw new KerberosAsnException("Kdc reply body has the wrong value tag: "+mainBodyTag.ValueTag.ToString());
            }

            mainBodySequence=(Compound.Sequence)mainBodyTag.Value;

            //step through the body sequence
            KerberosReplyBody body=new KerberosReplyBody();

            long lastTagNumber=-1;
            foreach (AsnValueBase seqEntry in mainBodySequence.Values)
            {
                Compound.ExplicitTagLengthValue tag=seqEntry as Compound.ExplicitTagLengthValue;
                if (tag==null)
                {
                    throw new KerberosAsnException("The main sequence in the kdc reply body has an entry that is not explicitely tagged.");
                }

                ulong tagNumber=tag.ExplicitTag.Number;
                if ((long)tagNumber<=lastTagNumber)
                {
                    throw new KerberosAsnException("Tag numbers are out of order in kdc reply body's main sequence.");
                }

                //match the tag number and process it
                if (tagNumber==0) //encryption key
                {
                    body.Key=Kerberos.EncryptionKey.CreateFromAsn(tag.GetValueTagLengthValue());
                }
                else if (tagNumber==1) //last request
                {
                    body.LastRequest=Kerberos.LastRequest.CreateFromAsn(tag.GetValueTagLengthValue());
                }
                else if (tagNumber==2) //nonce
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.Integer()).GetDefaultTag(), tag.ValueTag);
                    body.NOnce=(Raw.Integer)tag.Value;
                }
                else if (tagNumber==3) //key expiration
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralizedTime()).GetDefaultTag(), tag.ValueTag);
                    body.KeyExpiration=new Kerberos.Time((Raw.GeneralizedTime)tag.Value);
                }
                else if (tagNumber==4) //flags
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.BitString()).GetDefaultTag(), tag.ValueTag);
                    body.TicketFlags=new Kerberos.KerberosFlags((Raw.BitString)tag.Value);
                }
                else if (tagNumber==5) //auth time
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralizedTime()).GetDefaultTag(), tag.ValueTag);
                    body.AuthTime=new Kerberos.Time((Raw.GeneralizedTime)tag.Value);
                }
                else if (tagNumber==6) //start time
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralizedTime()).GetDefaultTag(), tag.ValueTag);
                    body.StartTime=new Kerberos.Time((Raw.GeneralizedTime)tag.Value);
                }
                else if (tagNumber==7) //end time
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralizedTime()).GetDefaultTag(), tag.ValueTag);
                    body.EndTime=new Kerberos.Time((Raw.GeneralizedTime)tag.Value);
                }
                else if (tagNumber==8) //renew until
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralizedTime()).GetDefaultTag(), tag.ValueTag);
                    body.FinalRenewalTime=new Kerberos.Time((Raw.GeneralizedTime)tag.Value);
                }
                else if (tagNumber==9) //server realm
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralString()).GetDefaultTag(), tag.ValueTag);
                    body.ServerRealm=(Raw.GeneralString)tag.Value;
                }
                else if (tagNumber==10) //server name
                {
                    body.ServerName=Kerberos.PrincipalName.CreateFromAsn(tag.GetValueTagLengthValue());
                }
                else if (tagNumber==11) //client address
                {
                    //TODO:
                    body.ClientAddress=new HostAddress();
                }
                else
                {
                    Global.RO.Warn("Unhandled tag number in KerberosReplyBody: "+tagNumber);
                }
            }

            return body;
        }

        //
        public override string ToString()
        {
            string s="";
            s+="EncBody Key: "+Key;
            s+="\nEncBody LastRequest: "+LastRequest;
            s+="\nEncBody NOnce: "+NOnce;
            s+="\nEncBody KeyExpiration: "+KeyExpiration;
            s+="\nEncBody TicketFlags: "+TicketFlags;
            s+="\nEncBody AuthTime: "+AuthTime;
            s+="\nEncBody StartTime: "+StartTime;
            s+="\nEncBody EndTime: "+EndTime;
            s+="\nEncBody FinalRenewalTime: "+FinalRenewalTime;
            s+="\nEncBody ServerRealm: "+ServerRealm;
            s+="\nEncBody ServerName: "+ServerName;
            s+="\nEncBody ClientAddress: "+ClientAddress;
            return s;
        }
    }; //KerberosReplyBody

    /// <summary> Helpers used in mapping asn trees to replies. </summary>
    public class KerberosReplyHelpers
    {
        public static void VerifyTag(Raw.Tag expect, Raw.Tag got)
        {
            if (expect.CompareTo(got)!=0)
            {
                throw new KerberosAsnException("ASN tag mismatch.  Expected("+expect+") Got("+got+")");
            }
        }
    };
}

