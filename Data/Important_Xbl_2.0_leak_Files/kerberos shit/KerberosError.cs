using System.Collections.Generic;
using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary> An exception containing a kerberos error. </summary>
    public class KerberosErrorException: KerberosAsnException
    {
        public KerberosError Error;

        public KerberosErrorException(KerberosError ke) { Error=ke; }
        public KerberosErrorException(KerberosError ke, string msg): base(msg) { Error=ke; }
        public KerberosErrorException(KerberosError ke, string msg, System.Exception e): base(msg, e) { Error=ke; }

        public override string ToString()
        {
            string s=base.ToString();
            s+="\nKerberos Error:\n"+Error;
            return s;
        }
    };

    /// <summary> Represents a kerberos error (rfc 4120). </summary>
    public class KerberosError
    {
        public Raw.Integer            Version;                //tag 0             //normally always 5
        public Raw.Integer            MessageType;            //tag 1             //should be 30
        public Kerberos.Time          ClientTime;             //tag 2  (optional)
        public Raw.Integer            ClientTimeMicroseconds; //tag 3  (optional)
        public Kerberos.Time          ServerTime;             //tag 4
        public Raw.Integer            ServerTimeMicroseconds; //tag 5
        public Raw.Integer            ErrorCode;              //tag 6
        public Raw.GeneralString      ClientRealm;            //tag 7
        public Kerberos.PrincipalName ClientName;             //tag 8  (optional)
        public Raw.GeneralString      ServerRealm;            //tag 9
        public Kerberos.PrincipalName ServerName;             //tag 10
        public Raw.GeneralString      ErrorText;              //tag 11 (optional)
        public Raw.OctetString        ErrorData;              //tag 12 (optional)

        /// <summary> Walks through an asn tree containing a kerberos error and creates a KerberosError using the data from the tree.  If the message is not a kerberos error, this throws. </summary>
        public static KerberosError CreateFromAsn(AsnValueBase asnTree)
        {
            KerberosError err=CreateFromAsnIfError(asnTree);
            if (err==null)
            {
                throw new KerberosAsnException("The asn tree is not a kerberos error.");
            }

            return err;
        }

        /// <summary> Walks through an asn tree containing a kerberos error and creates a KerberosError using the data from the tree.  If the message is not tagged as a kerberos error, this returns null. </summary>
        public static KerberosError CreateFromAsnIfError(AsnValueBase asnTree)
        {
            //Extract the overall application tag for a reply and its sequence
            Compound.ExplicitTagLengthValue mainAppTag=asnTree as Compound.ExplicitTagLengthValue;
            Compound.Sequence mainAppSequence;
            if (mainAppTag==null)
            {
                return null;
            }

            //verify error tag
            ulong mainAppTagNumber=mainAppTag.ExplicitTag.Number;
            if (mainAppTagNumber!=30 || mainAppTag.ExplicitTag.Class!=TagClasses.Application || !mainAppTag.ExplicitTag.Constructed)
            {
                return null;
            }

            if (mainAppTag.ValueTag.CompareTo((new Compound.Sequence()).GetDefaultTag())!=0)
            {
                throw new KerberosAsnException("Overall kdc error has the wrong value tag: "+mainAppTag.ValueTag.ToString());
            }

            mainAppSequence=(Compound.Sequence)mainAppTag.Value;

            //step through the main sequence
            KerberosError err=new KerberosError();
            long lastTagNumber=-1;
            foreach (AsnValueBase seqEntry in mainAppSequence.Values)
            {
                Compound.ExplicitTagLengthValue tag=seqEntry as Compound.ExplicitTagLengthValue;
                if (tag==null)
                {
                    throw new KerberosAsnException("The main sequence in the overall kdc error has an entry that is not explicitely tagged.");
                }

                ulong tagNumber=tag.ExplicitTag.Number;
                if ((long)tagNumber<=lastTagNumber)
                {
                    throw new KerberosAsnException("Tag numbers are out of order in kdc error's main sequence.");
                }

                //match the tag number and process it
                if (tagNumber==0) //version
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.Integer()).GetDefaultTag(), tag.ValueTag);
                    err.Version=(Raw.Integer)tag.Value;
                }
                else if (tagNumber==1) //message type
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.Integer()).GetDefaultTag(), tag.ValueTag);
                    err.MessageType=(Raw.Integer)tag.Value;
                }
                else if (tagNumber==2) //client time
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralizedTime()).GetDefaultTag(), tag.ValueTag);
                    err.ClientTime=new Kerberos.Time((Raw.GeneralizedTime)tag.Value);
                }
                else if (tagNumber==3) //client time microseconds
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.Integer()).GetDefaultTag(), tag.ValueTag);
                    err.ClientTimeMicroseconds=(Raw.Integer)tag.Value;
                }
                else if (tagNumber==4) //server time
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralizedTime()).GetDefaultTag(), tag.ValueTag);
                    err.ServerTime=new Kerberos.Time((Raw.GeneralizedTime)tag.Value);
                }
                else if (tagNumber==5) //server time microseconds
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.Integer()).GetDefaultTag(), tag.ValueTag);
                    err.ServerTimeMicroseconds=(Raw.Integer)tag.Value;
                }
                else if (tagNumber==6) //error code
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.Integer()).GetDefaultTag(), tag.ValueTag);
                    err.ErrorCode=(Raw.Integer)tag.Value;
                }
                else if (tagNumber==7) //client realm
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralString()).GetDefaultTag(), tag.ValueTag);
                    err.ClientRealm=(Raw.GeneralString)tag.Value;
                }
                else if (tagNumber==8) //client name
                {
                    err.ClientName=Kerberos.PrincipalName.CreateFromAsn(tag.GetValueTagLengthValue());
                }
                else if (tagNumber==9) //server realm
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralString()).GetDefaultTag(), tag.ValueTag);
                    err.ServerRealm=(Raw.GeneralString)tag.Value;
                }
                else if (tagNumber==10) //server name
                {
                    err.ServerName=Kerberos.PrincipalName.CreateFromAsn(tag.GetValueTagLengthValue());
                }
                else if (tagNumber==11) //error text
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.GeneralString()).GetDefaultTag(), tag.ValueTag);
                    err.ErrorText=(Raw.GeneralString)tag.Value;
                }
                else if (tagNumber==12) //error data
                {
                    KerberosReplyHelpers.VerifyTag((new Raw.OctetString()).GetDefaultTag(), tag.ValueTag);
                    err.ErrorData=(Raw.OctetString)tag.Value;
                }
                else
                {
                    Global.RO.Warn("Unhandled tag number in KerberosReply: "+tagNumber);
                }
            }

            return err;
        }

        //
        public override string ToString()
        {
            string s="";

            s+="Version: "+Version;
            s+="\nMessageType: "+MessageType;
            s+="\nClientTime: "+ClientTime;
            s+="\nClientTimeMicroseconds: "+ClientTimeMicroseconds;
            s+="\nServerTime: "+ServerTime;
            s+="\nServerTimeMicroseconds: "+ServerTimeMicroseconds;
            s+="\nErrorCode: "+(ErrorCode==null?"":ErrorCode+"("+(KerbErrCode)ErrorCode.Int64+")");
            s+="\nClientRealm: "+ClientRealm;
            s+="\nClientName: "+ClientName;
            s+="\nServerRealm: "+ServerRealm;
            s+="\nServerName: "+ServerName;
            s+="\nErrorText: "+ErrorText;
            s+="\nErrorData: "+ErrorData;

            return s;
        }
    };
}
