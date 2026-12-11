using System.Collections.Generic;

using ServerTestFramework;

namespace ServerTestFramework.LiveService.Auth.Asn
{
    /// <summary> Manages fuzzing ASN trees. </summary>
    public static class AsnFuzzing
    {
        /// <summary> Globally enables or disables fuzzing of ASN trees. </summary>
        public static bool Enabled=true;

        /// <summary> Enables verbose output of what structures are being fuzzed. </summary>
        public static bool Verbose=false;

        /// <summary> Used to debug re-encryption bugs. </summary>
        public static bool DebugReEncryption=false;
        public static bool DebugReencryption_AssumeAlreadyDecrypted=false;

        /// <summary> Delegate to call to fuzz an object. </summary>
        public delegate void FuzzAsnValueDelegate(AsnValueBase value, string verboseOrigin);

        /// <summary> List of handlers for fuzzing different types, and their propability of use weights. </summary>
        public static Dictionary<System.Type, List<KeyValuePair<FuzzAsnValueDelegate, int>>> FuzzMethods=new Dictionary<System.Type, List<KeyValuePair<FuzzAsnValueDelegate, int>>>();

        private static Report ro=new Report("AsnFuzzer");

        /// <summary> Registers a new fuzzing method for an ASN type. </summary>
        public static void AddFuzzMethod(System.Type type, FuzzAsnValueDelegate method, int weight)
        {
            if (!FuzzMethods.ContainsKey(type))
            {
                FuzzMethods.Add(type, new List<KeyValuePair<FuzzAsnValueDelegate, int>>());
            }

            FuzzMethods[type].Add(new KeyValuePair<FuzzAsnValueDelegate, int>(method, weight));
        }

        /// <summary> Fuzzes an ASN value tree. </summary>
        public static void Fuzz(AsnValueBase value)
        {
            Fuzz(value, "");
        }

        private static void Fuzz(AsnValueBase value, string verboseOrigin)
        {
            if (!Enabled || value==null)
            {
                return;
            }

            if (Verbose)
            {
                if (verboseOrigin.Length!=0)
                {
                    verboseOrigin=" from "+verboseOrigin;
                }

                string otherInfo=""; //add tag numbers to help with identification
                if (value is Raw.Tag)
                {
                    otherInfo="("+((Raw.Tag)value).Number+")";
                }
                else if (value is Compound.TagLengthValue)
                {
                    if (((Compound.TagLengthValue)value).Tag!=null)
                    {
                        otherInfo="("+((Compound.TagLengthValue)value).Tag.Number+")";
                    }
                }
                else if (value is Compound.ExplicitTagLengthValue)
                {
                    otherInfo="(";
                    if (((Compound.ExplicitTagLengthValue)value).ExplicitTag!=null)
                    {
                        otherInfo+=((Compound.ExplicitTagLengthValue)value).ExplicitTag.Number.ToString();
                    }
                    otherInfo+=",";
                    if (((Compound.ExplicitTagLengthValue)value).ValueTag!=null)
                    {
                        otherInfo+=((Compound.ExplicitTagLengthValue)value).ValueTag.Number.ToString();
                    }
                    otherInfo+=")";
                }

                verboseOrigin=value.GetType().Name.ToString()+otherInfo+verboseOrigin;
            }

            //see if we have a specific type
            List<KeyValuePair<FuzzAsnValueDelegate, int>> potentialMethods;
            if (!FuzzMethods.TryGetValue(value.GetType(), out potentialMethods) || potentialMethods.Count==0)
            {
                //see if we can fall back to a common type
                if (value is Kerberos.Preauth)
                {
                    FuzzMethods.TryGetValue(typeof(Kerberos.Preauth), out potentialMethods);
                }
                else if (value is Kerberos.EncryptedData)
                {
                    FuzzMethods.TryGetValue(typeof(Kerberos.EncryptedData), out potentialMethods);
                }
                else if (value is Kerberos.IEncryptable)
                {
                    FuzzMethods.TryGetValue(typeof(Kerberos.IEncryptable), out potentialMethods);
                }
                else if (value is Compound.TagLengthValue)
                {
                    FuzzMethods.TryGetValue(typeof(Compound.TagLengthValue), out potentialMethods);
                }
                else if (value is Compound.ExplicitTagLengthValue)
                {
                    FuzzMethods.TryGetValue(typeof(Compound.ExplicitTagLengthValue), out potentialMethods);
                }
                else if (value is Compound.Sequence)
                {
                    FuzzMethods.TryGetValue(typeof(Compound.Sequence), out potentialMethods);
                }
                else if (value is AsnBytes)
                {
                    FuzzMethods.TryGetValue(typeof(AsnBytes), out potentialMethods);
                }
            }

            //handle the found methods
            if (potentialMethods!=null && potentialMethods.Count>0)
            {
                //sum the weights
                int totalWeight=0;
                foreach (KeyValuePair<FuzzAsnValueDelegate, int> kvp in potentialMethods)
                {
                    totalWeight+=kvp.Value;
                }

                //pick one randomly and call it
                if (totalWeight>0)
                {
                    int pick=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%totalWeight;
                    int cur=0;
                    foreach (KeyValuePair<FuzzAsnValueDelegate, int> kvp in potentialMethods)
                    {
                        cur+=kvp.Value;
                        if (pick<cur)
                        {
                            if (Verbose)
                            {
                                ro.Debug("Calling "+kvp.Key.Method.Name+" on "+verboseOrigin);
                            }

                            kvp.Key(value, verboseOrigin);

                            break;
                        }
                    }
                }
            }
            else
            {
                ro.Warn("Unable to fuzz value of type "+value.GetType());
            }
        }

        // -- fuzzing methods

        //Any
        public static void FuzzNothing(AsnValueBase baseValue, string verboseOrigin)
        {
        }

        //AsnBytes
        public static void FuzzSingleByte(AsnValueBase baseValue, string verboseOrigin)
        {
            AsnBytes value=(AsnBytes)baseValue;
            if (value.Bytes.Length==0)
            {
                return;
            }

            int which=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%value.Bytes.Length;
            byte b=(byte)(ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%255);
            value.Bytes[which]=b;
        }

        //AsnBytes
        public static void FuzzSingleBit(AsnValueBase baseValue, string verboseOrigin)
        {
            AsnBytes value=(AsnBytes)baseValue;
            if (value.Bytes.Length==0)
            {
                return;
            }

            int which=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%value.Bytes.Length;
            int b=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%8;
            value.Bytes[which]^=(byte)(1<<b);
        }

        //AsnBytes
        public static void FuzzAllBytes(AsnValueBase baseValue, string verboseOrigin)
        {
            AsnBytes value=(AsnBytes)baseValue;
            for (int i=0; i<value.Bytes.Length; ++i)
            {
                byte b=(byte)(ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%255);
                value.Bytes[i]=b;
            }
        }

        //Sequence
        public static void FuzzSequenceForward(AsnValueBase baseValue, string verboseOrigin)
        {
            Compound.Sequence seq=(Compound.Sequence)baseValue;
            foreach (AsnValueBase value in seq.Values)
            {
                Fuzz(value, verboseOrigin);
            }
        }

        //Sequence
        public static void FuzzSequenceDropOne(AsnValueBase baseValue, string verboseOrigin)
        {
            Compound.Sequence seq=(Compound.Sequence)baseValue;
            int indexToDrop=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next()%seq.Values.Length;
            for (int i=0; i<seq.Values.Length; ++i)
            {
                if (i==indexToDrop)
                {
                    seq.Values[i]=null;
                }
                else
                {
                    Fuzz(seq.Values[i], verboseOrigin);
                }
            }
        }

        //TagLengthValue
        public static void FuzzTagLengthValueForward(AsnValueBase baseValue, string verboseOrigin)
        {
            Compound.TagLengthValue tlv=(Compound.TagLengthValue)baseValue;
            Fuzz(tlv.Tag, verboseOrigin);
            Fuzz(tlv.Length, verboseOrigin);
            Fuzz(tlv.Value, verboseOrigin);
        }

        //ExplicitTagLengthValue
        public static void FuzzExplicitTagLengthValueForward(AsnValueBase baseValue, string verboseOrigin)
        {
            Compound.ExplicitTagLengthValue tlv=(Compound.ExplicitTagLengthValue)baseValue;
            Fuzz(tlv.GetExplicitTagLengthValue(), verboseOrigin); //pass it on to the outter one, which will pass it on to the inner one
        }

        //Compound OctetString
        public static void FuzzCompoundOctetStringForward(AsnValueBase baseValue, string verboseOrigin)
        {
            Compound.OctetString os=(Compound.OctetString)baseValue;
            Fuzz(os.Value, verboseOrigin);
        }

        //Preauth
        public static void FuzzPreauthForward(AsnValueBase baseValue, string verboseOrigin)
        {
            Kerberos.Preauth pa=(Kerberos.Preauth)baseValue;
            Fuzz(pa.Type, verboseOrigin);
            Fuzz(pa.Data, verboseOrigin);
        }

        //EncryptedData
        public static void FuzzEncryptedData(AsnValueBase baseValue, string verboseOrigin)
        {
            Kerberos.EncryptedData ed=(Kerberos.EncryptedData)baseValue;

            //handle the tag and length parts
            Fuzz(ed.Tag, verboseOrigin);
            Fuzz(ed.Length, verboseOrigin);

            //we want to fuzz the part of the data inside the encrypted blob
            if (ed is Kerberos.IEncryptable)
            {
                FuzzIEncryptable(ed, verboseOrigin);
            }
            else
            {
                ro.Warn("Unable to fuzz the data inside of an EncryptedData("+ed.GetType()+") because it does not implement IEncryptable.");
            }
        }

        public static void FuzzIEncryptable(AsnValueBase baseValue, string verboseOrigin)
        {
            Kerberos.IEncryptable ie=(Kerberos.IEncryptable)baseValue;

            byte []origBytes=null;
            byte []origDecInnerBytes=null;
            if (DebugReEncryption) //save the original state
            {
                origBytes=baseValue.GetBytes();

                if (DebugReencryption_AssumeAlreadyDecrypted)
                {
                    if (ie is Kerberos.IContainsEncryptedAsn)
                    {
                        origDecInnerBytes=((Kerberos.IContainsEncryptedAsn)ie).GetInnerAsn().GetBytes();
                    }
                    else if (ie is Kerberos.IContainsEncryptedBytes)
                    {
                        origDecInnerBytes=((Kerberos.IContainsEncryptedBytes)ie).GetInnerBytes();
                    }
                }
            }

            ie.Decrypt();

            if (DebugReEncryption)
            {
                //store decrypted bytes for later comparison
                byte []beforeReDecInnerBytes=null;
                if (ie is Kerberos.IContainsEncryptedAsn)
                {
                    beforeReDecInnerBytes=((Kerberos.IContainsEncryptedAsn)ie).GetInnerAsn().GetBytes();
                }
                else if (ie is Kerberos.IContainsEncryptedBytes)
                {
                    beforeReDecInnerBytes=((Kerberos.IContainsEncryptedBytes)ie).GetInnerBytes();
                }

                if (origDecInnerBytes!=null) //compare against the original if we have it
                {
                    string origString=ServerTestFramework.Utilities.Hexer.tohex(origDecInnerBytes);
                    string newString=ServerTestFramework.Utilities.Hexer.tohex(beforeReDecInnerBytes);
                    if (origString!=newString)
                    {
                        Global.RO.Fatal("Re-decryption bug before re-encryption, bytes changed on "+baseValue.GetType()+":\norig bytes: "+origString+"\nnew bytes:  "+newString);
                    }
                }

                //encrypt it back... length of the encrypted blob should stay the same
                ie.Encrypt();
                byte []newBytes=baseValue.GetBytes();
                if (origBytes.Length!=newBytes.Length)
                {
                    string origString=ServerTestFramework.Utilities.Hexer.tohex(origBytes);
                    string newString=ServerTestFramework.Utilities.Hexer.tohex(newBytes);
                    Global.RO.Fatal("Re-encryption bug, length changed after re-encrypting on "+baseValue.GetType()+":\norig bytes: "+origString+"\nnew bytes:  "+newString);
                }

                //decrypt it again, the inner bytes should not have changed
                ie.Decrypt();

                byte []newDecInnerBytes=null;
                if (ie is Kerberos.IContainsEncryptedAsn)
                {
                    newDecInnerBytes=((Kerberos.IContainsEncryptedAsn)ie).GetInnerAsn().GetBytes();
                }
                else if (ie is Kerberos.IContainsEncryptedBytes)
                {
                    newDecInnerBytes=((Kerberos.IContainsEncryptedBytes)ie).GetInnerBytes();
                }

                if (beforeReDecInnerBytes!=null)
                {
                    string origString=ServerTestFramework.Utilities.Hexer.tohex(beforeReDecInnerBytes);
                    string newString=ServerTestFramework.Utilities.Hexer.tohex(newDecInnerBytes);
                    if (origString!=newString)
                    {
                        Global.RO.Fatal("Re-decryption bug after encryption, bytes changed on "+baseValue.GetType()+":\norig bytes: "+origString+"\nnew bytes:  "+newString);
                    }
                }
            }

            if (ie is Kerberos.IContainsEncryptedAsn)
            {
                Fuzz(((Kerberos.IContainsEncryptedAsn)ie).GetInnerAsn(), verboseOrigin);
            }
            else if (ie is Kerberos.IContainsEncryptedBytes)
            {
                byte []innerBytes=((Kerberos.IContainsEncryptedBytes)ie).GetInnerBytes();

                EncryptedBytes tempFuzzContainer=new EncryptedBytes();
                tempFuzzContainer.Bytes=innerBytes;
                Fuzz(tempFuzzContainer, verboseOrigin);

                ((Kerberos.IContainsEncryptedBytes)ie).SetInnerBytes(tempFuzzContainer.Bytes);
            }
            else
            {
                ro.Warn("Unable to fuzz the data inside of an IEncryptable("+ie.GetType()+") because it does not implement either IContainsEncryptedAsn or IContainsEncryptedBytes.");
            }

            ie.Encrypt();
        }

        //TODO: complex types
        // Doing EncryptedData might automatically get us a bunch of the preauths too, if it can re-encrypt with the key that was used after fuzzing the unencrypted portion.

        //PreauthTgsRequest
        //TODO

        //PreauthXenonMacRequest
        //TODO

        //PreauthPacRequestEx
        //TODO

        //PreauthEncryptedTimestamp
        //TODO

        //PreauthXboxClientVersion
        //TODO

        //PreauthXboxPPA
        //TODO

        //PreauthPCAccountCreationRequest
        //TODO

        //PreauthPCAccountCreationRequest_EncPart - maybe, if not part of PreauthPCAccountCreationRequest
        //TODO

        //PreauthPassportAuthenticationRequest
        //TODO

        //PreauthXboxEcho - reminder: it's encrypted with a secret service key, so fuzzing inner part is less interesting
        //TODO

        //PreauthXboxServiceRequest1
        //TODO

        //PreauthXboxServiceRequest2
        //TODO

        //PreauthXenonServiceRequest2
        //TODO

        //PreauthXenonServiceRequest3
        //TODO

        //PreauthCompoundIdentity
        //TODO

        //TODO: these are reply types that we might want to implement in the future if we ever use this for fuzzing the client's kerberos code:
        // PreauthXboxAccountCreation, PreauthPCAccountCreationReply, PreauthXboxServiceAddress, PreauthXboxServiceAddress1, PreauthXboxServiceAddress2, PreauthXenonServiceAddress2, PreauthPassportAuthenticationReply

        // -- populate the existing methods

        static AsnFuzzing()
        {
            //basic types
            AddFuzzMethod(typeof(AsnBytes), FuzzNothing, 1024);
            AddFuzzMethod(typeof(AsnBytes), FuzzSingleByte, 16);
            AddFuzzMethod(typeof(AsnBytes), FuzzSingleBit, 32);
            AddFuzzMethod(typeof(AsnBytes), FuzzAllBytes, 8);

            AddFuzzMethod(typeof(EncryptedBytes), FuzzNothing, 1024);
            AddFuzzMethod(typeof(EncryptedBytes), FuzzSingleByte, 48);
            AddFuzzMethod(typeof(EncryptedBytes), FuzzSingleBit, 64);
            AddFuzzMethod(typeof(EncryptedBytes), FuzzAllBytes, 8);

            AddFuzzMethod(typeof(Raw.Tag), FuzzNothing, 1024);
            AddFuzzMethod(typeof(Raw.Tag), FuzzSingleByte, 2);
            AddFuzzMethod(typeof(Raw.Tag), FuzzSingleBit, 4);
            AddFuzzMethod(typeof(Raw.Tag), FuzzAllBytes, 1);

            AddFuzzMethod(typeof(Raw.Length), FuzzNothing, 1024);
            AddFuzzMethod(typeof(Raw.Length), FuzzSingleByte, 2);
            AddFuzzMethod(typeof(Raw.Length), FuzzSingleBit, 4);
            AddFuzzMethod(typeof(Raw.Length), FuzzAllBytes, 1);

            //complex types
            AddFuzzMethod(typeof(Compound.Sequence), FuzzSequenceForward, 1024);
            AddFuzzMethod(typeof(Compound.Sequence), FuzzSequenceDropOne, 8);

            AddFuzzMethod(typeof(Compound.TagLengthValue), FuzzTagLengthValueForward, 1024);

            AddFuzzMethod(typeof(Compound.OctetString), FuzzCompoundOctetStringForward, 1024);

            AddFuzzMethod(typeof(Compound.ExplicitTagLengthValue), FuzzExplicitTagLengthValueForward, 1024);

            //kerberos types
            AddFuzzMethod(typeof(Kerberos.Preauth), FuzzPreauthForward, 1024);

            AddFuzzMethod(typeof(Kerberos.EncryptedData), FuzzEncryptedData, 1024);
            AddFuzzMethod(typeof(Kerberos.EncryptedData), FuzzTagLengthValueForward, 64);

            AddFuzzMethod(typeof(Kerberos.IEncryptable), FuzzIEncryptable, 1024);

            AddFuzzMethod(typeof(Kerberos.EncryptedTicketBody), FuzzNothing, 1024);
            AddFuzzMethod(typeof(Kerberos.EncryptedTicketBody), FuzzEncryptedData, 0); //this is sort of cheating, since clients can never do this

            //preauths
            //TODO
        }

        //allows us to control fuzzing on encrypted bytes separately from normal bytes
        public class EncryptedBytes: AsnBytes
        {
        };
    };

}
