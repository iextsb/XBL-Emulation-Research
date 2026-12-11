//#define DEBUG_BAD_LENGTHS

using System.IO;

/// <summary> ASN.1 DER.  Currently only used by the KDC. </summary>
namespace ServerTestFramework.LiveService.Auth.Asn
{
    /// <summary> Used to build up a collection of asn encoded bytes. </summary>
    public abstract class AsnValueBase
    {
        //When this is called, the type should append all of its bytes to byteList.
        public abstract void AppendBytesTo(MemoryStream byteList);

        //Calls AppendBytesTo and returns the result as a byte array (the returned byte array does not share memory with the existing structure).
        public byte[] GetBytes()
        {
            MemoryStream byteList=new MemoryStream();
            AppendBytesTo(byteList);
            return byteList.ToArray();
        }

        //Assigns a value from an incoming set of bytes.  Returns how many bytes were actually used.
        public virtual long SetBytes(byte []data, long dataStart, long dataLength)
        {
            throw new System.Exception("AsnValueBase type "+GetType().ToString()+" does not implement SetBytes().");
        }

        public long SetBytes(byte []data)
        {
            return SetBytes(data, 0, data.Length);
        }

        //Recalculates every asn raw Length field in the structure (if applicable), optionally including recursing into all nested structures.  Also returns the number of bytes needed to store it.
        public long RecalculateLengths(bool updateNestedStructures)
        {
            return ProcessLengths(true, updateNestedStructures);
        }

        //Returns the number of bytes needed to store the data as it currently stands.  This may not reflect an accurate valid encoding if data has changed and all lengths were not updated.
        public long GetLength()
        {
            return ProcessLengths(false, false);
        }

        //Returns the number of bytes needed to store an asn value as it currently stands.  Optionally updates the Length field in a structure and in nested structures (this may affect the length).  Intended only for use by asn encoding implementations.
        public abstract long ProcessLengths(bool updateLengthFields, bool updateNestedStructures);
    };

    /// <summary> An AsnValueBase that is an array of stored bytes. </summary>
    public class AsnBytes: AsnValueBase
    {
        public byte []Bytes=new byte[0];

        public override long SetBytes(byte []data, long dataStart, long dataLength)
        {
            Bytes=new byte[dataLength];
            System.Array.Copy(data, dataStart, Bytes, 0, dataLength);
            return dataLength;
        }

        public override void AppendBytesTo(MemoryStream byteList)
        {
            byteList.Write(Bytes, 0, Bytes.Length);
        }

        public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
        {
            return Bytes.LongLength;
        }

        public override string ToString()
        {
            return "0x"+ServerTestFramework.Utilities.Hexer.tohex(Bytes);
        }
    };

    /// <summary> This may be used by the ASN parser to represent bytes that failed to parse. </summary>
    public class BadAsnBytes: AsnBytes
    {
        public System.Exception Error;  //exception from parsing

        public BadAsnBytes(System.Exception e, byte []data, long dataStart, long dataLength)
        {
            Error=e;
            try
            {
                Bytes=new byte[dataLength];
                System.Array.Copy(data, dataStart, Bytes, 0, dataLength);
            }
            catch (System.Exception)
            {
                Error=new System.Exception("Error storing bytes in BadAsnBytes, start="+dataStart+" length="+dataLength+" data.Length="+(data==null?"null":data.Length.ToString()), e);
            }
        }

        public override string ToString()
        {
            string s="";
            if (Error!=null)
            {
                s+=Error.ToString()+"\n";
            }

            s+="Bytes: "+base.ToString();
            return s;
        }
    };

    /// <summary> Returns an asn tag that identifies an object. </summary>
    public interface IGetDefaultTag
    {
        Raw.Tag GetDefaultTag();
    };

    /// <summary> Thrown by accessors if a conversion to or from a set of bytes is not possible. </summary>
    public class CannotRepresentValueException: AsnException
    {
    };

    /// <summary> Thrown for asn related errors. </summary>
    public class AsnException: System.Exception
    {
        public AsnException() {}
        public AsnException(string msg): base(msg) {}
        public AsnException(string msg, System.Exception e): base(msg, e) {}
    };

    /// <summary> Possible classes of tags.  This lives in the upper 2 bits of a tag. </summary>
    public enum TagClasses: byte
    {
        Universal=0,   //00
        Application=1, //01
        Context=2,     //10
        Private=3      //11
    };

    /// <summary> Basic raw ASN values, which are not part of a structured type or type-length-value form. </summary>
    public class Raw
    {
        /// <summary> An arbitrary-length positive integer encoded in septets with the most significant bit set to indicate another octet of data follows.  This is mostly used internally as part of encoding other tags. </summary>
        public class VariableLengthPositiveInteger: AsnBytes
        {
            public ulong UInt64
            {
                set
                {
                    //figure out how many bytes we need to store this
                    if      (value<(ulong)128) Bytes=new byte[1];
                    else if (value<(ulong)128*128) Bytes=new byte[2];
                    else if (value<(ulong)128*128*128) Bytes=new byte[3];
                    else if (value<(ulong)128*128*128*128) Bytes=new byte[4];
                    else if (value<(ulong)128*128*128*128*128) Bytes=new byte[5];
                    else if (value<(ulong)128*128*128*128*128*128) Bytes=new byte[6];
                    else if (value<(ulong)128*128*128*128*128*128*128) Bytes=new byte[7];
                    else if (value<(ulong)128*128*128*128*128*128*128*128) Bytes=new byte[8];
                    else if (value<(ulong)128*128*128*128*128*128*128*128*128) Bytes=new byte[9];
                    else Bytes=new byte[10];

                    //break the number into septets and store each one in an octet, leaving the high bit empty
                    ulong accum=value;
                    for (int i=Bytes.Length-1; i>=0; --i)
                    {
                        Bytes[i]=(byte)(accum&(ulong)0x7f);
                        accum>>=7;
                    }

                    //mark the high bits as "more" for all but the last octet
                    for (int i=0; i<Bytes.Length-1; ++i)
                    {
                        Bytes[i]|=0x80;
                    }
                }

                get
                {
                    //extract a septet from each octet
                    ulong val=0;
                    for (int i=0; i<Bytes.Length; ++i)
                    {
                        if ((val&0xfe00000000000000)!=0)
                        {
                            throw new CannotRepresentValueException();
                        }

                        val<<=7;
                        val|=(ulong)Bytes[i]&(ulong)0x7f;
                    }
                    return val;
                }
            }

            //this is variable length, so only consume what we need
            public override long SetBytes(byte []data, long dataStart, long dataLength)
            {
                long len=0;
                for (long i=0; i<dataLength; ++i)
                {
                    len=i+1;
                    if ((data[dataStart+i]&0x80) == 0)
                    {
                        break;
                    }
                }

                Bytes=new byte[len];
                System.Array.Copy(data, dataStart, Bytes, 0, len);
                return len;
            }

            public override string ToString()
            {
                if (Bytes==null || Bytes.Length==0)
                {
                    return "";
                }

                return UInt64.ToString();
            }
        };

        /// <summary> A tag. </summary>
        public class Tag: AsnBytes, System.IComparable<Tag>
        {
            //the tag number
            public ulong Number
            {
                set
                {
                    //save the class/constructed bits
                    TagClasses classes=TagClasses.Private;
                    bool constructed=false;

                    if (Bytes.Length>0)
                    {
                        classes=Class;
                        constructed=Constructed;
                    }

                    if (value<0x1f) //short form
                    {
                        Bytes=new byte[1];
                        Bytes[0]=(byte)value;
                    }
                    else //long form
                    {
                        VariableLengthPositiveInteger asnint=new VariableLengthPositiveInteger();
                        asnint.UInt64=value;

                        Bytes=new byte[1+asnint.Bytes.Length];
                        Bytes[0]=0x1f;
                        System.Array.Copy(asnint.Bytes, 0, Bytes, 1, asnint.Bytes.Length);
                    }

                    //restore class/constructed bits
                    Class=classes;
                    Constructed=constructed;
                }

                get
                {
                    //see if it's in short form
                    byte shortFormValue=(byte)(Bytes[0]&0x1f);
                    if (shortFormValue<=0x1e)
                    {
                        return shortFormValue;
                    }

                    //nope, long form
                    if (Bytes.Length==1)
                    {
                        throw new CannotRepresentValueException();
                    }

                    //the rest of the bytes are a regular asn int for the tag number
                    VariableLengthPositiveInteger asnint=new VariableLengthPositiveInteger();
                    asnint.Bytes=new byte[Bytes.Length-1];
                    System.Array.Copy(Bytes, 1, asnint.Bytes, 0, asnint.Bytes.Length);
                    return asnint.UInt64;
                }
            }

            //the class of the tag (upper 2 bits)
            public TagClasses Class
            {
                set
                {
                    if (Bytes.Length==0)
                    {
                        Bytes=new byte[1];
                    }

                    Bytes[0]=(byte)((Bytes[0]&0x3f) | ((((byte)value)<<6)&0xc0));
                }

                get
                {
                    return (TagClasses)(Bytes[0]>>6);
                }
            }

            //whether it is in constructed form (3rd bit from the top) - this is true if the value of a tlv is itself another tlv
            public bool Constructed
            {
                set
                {
                    if (Bytes.Length==0)
                    {
                        Bytes=new byte[1];
                    }

                    Bytes[0]=(byte)((Bytes[0]&0xdf) | (value?0x20:0));
                }
                get
                {
                    return (Bytes[0]&0x20)!=0;
                }
            }

            //we override this to only pull what we need, since it makes up a part of a Tag-Length-Value container
            public override long SetBytes(byte []data, long dataStart, long dataLength)
            {
                byte shortFormValue=(byte)(data[dataStart]&0x1f);
                if (shortFormValue<=0x1e) //it's in short form
                {
                    Bytes=new byte[1];
                    Bytes[0]=data[dataStart];
                    return 1;
                }
                else //it's in long form
                {
                    VariableLengthPositiveInteger vlint=new VariableLengthPositiveInteger();
                    long vlintLength=vlint.SetBytes(data, dataStart+1, dataLength-1);
                    Bytes=new byte[vlint.Bytes.Length+1];
                    Bytes[0]=data[dataStart];
                    System.Array.Copy(vlint.Bytes, 0, Bytes, 1, vlint.Bytes.Length);
                    return Bytes.Length;
                }
            }

            //
            public Tag()
            {
            }

            public Tag(ulong tagNumber, TagClasses tagClass, bool isConstructed)
            {
                Number=tagNumber;
                Class=tagClass;
                Constructed=isConstructed;
            }

            public override string ToString()
            {
                if (Bytes.Length==0) return "Bad Tag (0 bytes)";

                string s="";
                s+=(Constructed?"Constructed":"Nonconstructed");
                s+=" Class="+Class;
                s+=" Number=";
                try
                {
                    s+=Number.ToString();
                }
                catch
                {
                    s+="Error";
                }

                return s;
            }

            public int CompareTo(Tag other)
            {
                TagClasses myClass=Class;
                TagClasses theirClass=other.Class;
                if (myClass!=theirClass)
                {
                    return myClass<theirClass?-1:1;
                }

                ulong myNumber=Number;
                ulong theirNumber=other.Number;
                if (myNumber!=theirNumber)
                {
                    return myNumber<theirNumber?-1:1;
                }

                bool myConstructed=Constructed;
                bool theirConstructed=other.Constructed;
                if (myConstructed!=theirConstructed)
                {
                    return myConstructed?1:-1;
                }

                return 0;
            }
        };

        /// <summary> A length in the range of 0 through 2^1008-1. </summary>
        public class Length: AsnBytes
        {
            public ulong UInt64
            {
                set
                {
                    if (value<0x80) //short form
                    {
                        Bytes=new byte[1];
                        Bytes[0]=(byte)value;
                    }
                    else //long form
                    {
                        //see how many bytes we need to store this length
                        byte bytesNeeded;
                        if (value<(ulong)256) bytesNeeded=1;
                        else if (value<(ulong)256*256) bytesNeeded=2;
                        else if (value<(ulong)256*256*256) bytesNeeded=3;
                        else if (value<(ulong)256*256*256*256) bytesNeeded=4;
                        else if (value<(ulong)256*256*256*256*256) bytesNeeded=5;
                        else if (value<(ulong)256*256*256*256*256*256) bytesNeeded=6;
                        else if (value<(ulong)256*256*256*256*256*256*256) bytesNeeded=7;
                        else bytesNeeded=8;

                        //set up the length-of-length octet
                        Bytes=new byte[1+bytesNeeded];
                        Bytes[0]=(byte)(0x80 | bytesNeeded);

                        //store the length as a series of octets
                        ulong accum=value;
                        for (int i=bytesNeeded+1-1; i>=1; --i)
                        {
                            Bytes[i]=(byte)(accum&0xff);
                            accum>>=8;
                        }
                    }
                }

                get
                {
                    //see if it's in short form
                    if ((Bytes[0]&0x80)==0)
                    {
                        if (Bytes.Length>1)
                        {
                            throw new CannotRepresentValueException();
                        }

                        return Bytes[0];
                    }

                    //it's in long form, so see how many octets we have
                    byte bytesNeeded=(byte)(Bytes[0]&0x7f);
                    if (Bytes.Length-1!=bytesNeeded || bytesNeeded>8)
                    {
                        throw new CannotRepresentValueException();
                    }

                    //read the octets out
                    ulong accum=0;
                    for (int i=1; i<Bytes.Length; ++i)
                    {
                        accum<<=8;
                        accum|=Bytes[i];
                    }

                    return accum;
                }
            }

            //we override this to only pull what we need, since it makes up a part of a Tag-Length-Value container
            public override long SetBytes(byte []data, long dataStart, long dataLength)
            {
                if (data[dataStart]<0x80) //it's in short form
                {
                    Bytes=new byte[1];
                    Bytes[0]=data[dataStart];
                    return 1;
                }
                else //it's in long form
                {
                    byte bytesTotal=(byte)((data[dataStart]&0x7f)+1);
                    Bytes=new byte[bytesTotal];
                    System.Array.Copy(data, dataStart, Bytes, 0, bytesTotal);
                    return bytesTotal;
                }
            }

            //if enabled, we'll throw if they try to encode a length comprised of no bytes, as this is totally invalid but a common mistake
            #if DEBUG_BAD_LENGTHS
            public override void AppendBytesTo(MemoryStream byteList)
            {
                if (Bytes.Length==0)
                {
                    throw new AsnException("DEBUG_BAD_LENGTHS: Attempt to encode a length made up of 0 bytes.");
                }

                byteList.Write(Bytes, 0, Bytes.Length);
            }
            #endif

            public override string ToString()
            {
                if (Bytes==null || Bytes.Length==0)
                {
                    return "";
                }

                return UInt64.ToString();
            }
        };

        /// <summary> A true-or-false value. (0x01) </summary>
        public class Boolean: AsnBytes, IGetDefaultTag
        {
            public bool Bool
            {
                set
                {
                    Bytes=new byte[1];
                    Bytes[0]=(byte)(value?0xff:0x00);
                }

                get
                {
                    return Bytes[0]!=0;
                }
            }

            public override string ToString()
            {
                return (Bool?"True":"False");
            }

            //IGetDefaultTag
            public Raw.Tag GetDefaultTag()
            {
                return new Raw.Tag(0x01, TagClasses.Universal, false);
            }
        };

        /// <summary> An arbitrary-length two's compliment integer for storing positive or negative values. (0x02) </summary>
        public class Integer: AsnBytes, IGetDefaultTag
        {
            public long Int64
            {
                set
                {
                    //figure out how many redundant bytes are prefixed to the value
                    int redundantBytes=0;
                    if (value<0)
                    {
                        for (int i=7; i>=1; --i)
                        {
                            if ((((value>>(i*8))&0xff)==0xff) && (((value>>((i-1)*8))&0x80)==0x80))
                            {
                                ++redundantBytes;
                            }
                            else
                            {
                                break;
                            }
                        }
                    }
                    else //value>0
                    {
                        for (int i=7; i>=1; --i)
                        {
                            if (((value&((long)0xff<<(i*8))) == 0) && ((value&((long)0x80<<(i-1)*8)) == 0))
                            {
                                ++redundantBytes;
                            }
                            else
                            {
                                break;
                            }
                        }
                    }

                    //store the relevent bytes
                    int usefulBytes=8-redundantBytes;
                    Bytes=new byte[usefulBytes];
                    for (int i=0; i<usefulBytes; ++i)
                    {
                        Bytes[i]=(byte)(value>>((usefulBytes-i-1)*8));
                    }
                }

                get
                {
                    if (Bytes.Length>8)
                    {
                        throw new CannotRepresentValueException();
                    }

                    //copy what we have
                    long accum=0;
                    for (int i=0; i<Bytes.Length; ++i)
                    {
                        accum<<=8;
                        accum|=Bytes[i];
                    }

                    //sign-extend if needed
                    if ((Bytes[0]&0x80)!=0)
                    {
                        for (int i=Bytes.Length; i<8; ++i)
                        {
                            accum|=(long)0xff<<(i*8);
                        }
                    }

                    return accum;
                }
            }

            public override string ToString()
            {
                if (Bytes==null || Bytes.Length==0)
                {
                    return "";
                }

                return Int64.ToString();
            }

            //IGetDefaultTag
            public Raw.Tag GetDefaultTag()
            {
                return new Raw.Tag(0x02, TagClasses.Universal, false);
            }
        };

        /// <summary> A string of 8-bit binary values. (0x04) </summary>
        public class OctetString: AsnBytes, IGetDefaultTag
        {
            //IGetDefaultTag
            public Raw.Tag GetDefaultTag()
            {
                return new Raw.Tag(0x04, TagClasses.Universal, false);
            }
        };

        /// <summary> A string of bits.  The first octet contains the count of the number of unused bits in the last octet. (0x03) </summary>
        public class BitString: AsnBytes, IGetDefaultTag
        {
            //number of bits actually stored
            public ulong Count
            {
                get
                {
                    if (Bytes.Length==0)
                    {
                        return 0;
                    }

                    return ((ulong)Bytes.LongLength-1)*8 - Bytes[0];
                }

                set
                {
                    if (Count!=value)
                    {
                        int bytesNeeded=(int)(value/8);
                        int spareBits=(int)(8-value%8);
                        if (spareBits==8)
                        {
                            spareBits=0;
                        }
                        if (spareBits>0)
                        {
                            ++bytesNeeded;
                        }

                        System.Array.Resize(ref Bytes, bytesNeeded+1);
                        Bytes[0]=(byte)spareBits;
                    }
                }
            }

            //retrieves a specific bit number
            public bool GetBit(ulong bitNumber)
            {
                int byteInd=(int)(1+bitNumber/8);
                int bitInd=(int)(7-bitNumber%8);

                return (Bytes[byteInd]&(1<<bitInd)) != 0;
            }

            //sets a specific bit number on or off
            public void SetBit(ulong bitNumber, bool value)
            {
                int byteInd=(int)(1+bitNumber/8);
                int bitInd=(int)(7-bitNumber%8);

                if (value)
                {
                    Bytes[byteInd]|=(byte)(1<<bitInd);
                }
                else
                {
                    Bytes[byteInd]&=(byte)~(1<<bitInd);
                }
            }

            //Get or set from a series of 1's and 0's.
            public string String
            {
                get
                {
                    if (Bytes.LongLength==0)
                    {
                        return "EmptyBitString";
                    }

                    ulong count=Count;
                    if (count>((ulong)Bytes.LongLength-1)*8) //if it's not a valid bitstring, default to byte representation
                    {
                        return "InvalidBitString("+base.ToString()+")";
                    }

                    string s="";
                    for (ulong i=0; i<count; ++i)
                    {
                        s+=GetBit(i)?"1":"0";
                    }
                    return s;
                }

                set
                {
                    Count=(ulong)value.Length;
                    for (int i=0; i<value.Length; ++i)
                    {
                        if (value[i]=='0')
                        {
                            SetBit((ulong)i, false);
                        }
                        else if (value[i]=='1')
                        {
                            SetBit((ulong)i, true);
                        }
                        else
                        {
                            throw new CannotRepresentValueException();
                        }
                    }
                }
            }

            public override string ToString()
            {
                return String;
            }

            //IGetDefaultTag
            public Raw.Tag GetDefaultTag()
            {
                return new Raw.Tag(0x03, TagClasses.Universal, false);
            }
        };

        /// <summary> A general string with 8-bit characters.  TODO: Control characters? (0x1B) </summary>
        public class GeneralString: AsnBytes, IGetDefaultTag
        {
            public string String
            {
                get
                {
                    return ServerTestFramework.Utilities.ByteEncoding.Instance.GetString(Bytes);
                }

                set
                {
                    Bytes=ServerTestFramework.Utilities.ByteEncoding.Instance.GetBytes(value);
                }
            }

            public GeneralString()
            {
                Bytes=new byte[0];
            }

            public override string ToString()
            {
                return String.Replace("\0", "");
            }

            //IGetDefaultTag
            public Raw.Tag GetDefaultTag()
            {
                return new Raw.Tag(0x1B, TagClasses.Universal, false);
            }
        };

        /// <summary> Represents a date and time. (0x18) </summary>
        public class GeneralizedTime: GeneralString
        {
            public System.DateTime DateTime
            {
                get
                {
                    string s=String;
                    if (s.EndsWith("Z"))
                    {
                        s=s.Substring(0, s.Length-1); //strip the Z
                    }

                    if (s.Length<14 || (s.Length>=16 && s[15]!='.'))
                    {
                        throw new CannotRepresentValueException();
                    }

                    int year=int.Parse(s.Substring(0,4));
                    int month=int.Parse(s.Substring(4,2));
                    int day=int.Parse(s.Substring(6,2));
                    int hour=int.Parse(s.Substring(8,2));
                    int minute=int.Parse(s.Substring(10,2));
                    int second=int.Parse(s.Substring(12,2));
                    double subsecond=0;
                    if (s.Length>14)
                    {
                        subsecond=double.Parse(s.Substring(14));
                    }

                    return new System.DateTime(year, month, day, hour, minute, second, (int)(subsecond*1000));
                }

                set
                {
                    //format is YYYYMMDDHHMMSS.sZ, with the .s portion (an arbitrary number of digits for the fractional second) optional
                    string s="";
                    s+=string.Format("{0:D4}", value.Year);
                    s+=string.Format("{0:D2}", value.Month);
                    s+=string.Format("{0:D2}", value.Day);
                    s+=string.Format("{0:D2}", value.Hour);
                    s+=string.Format("{0:D2}", value.Minute);
                    s+=string.Format("{0:D2}", value.Second);
                    if (value.Millisecond>0)
                    {
                        s+="."+value.Second;
                    }
                    s+="Z";
                    String=s;
                }
            }

            public override string ToString()
            {
                return String;
            }

            //IGetDefaultTag
            public new Raw.Tag GetDefaultTag()
            {
                return new Raw.Tag(0x18, TagClasses.Universal, false);
            }
        };

        public class Oid : AsnBytes, IGetDefaultTag
        {
            public System.Security.Cryptography.Oid GetOid ()
            {
                return new System.Security.Cryptography.Oid(ToString());
            }

            public override string ToString ()
            {
                if (Bytes == null || Bytes.Length == 0)
                {
                    return "";
                }

                System.Text.StringBuilder ans = new System.Text.StringBuilder();

                VariableLengthPositiveInteger vlint = new VariableLengthPositiveInteger();
                int pos = 0;
                int len = Bytes.Length;

                while (len > 0)
                {
                    long vlintLength = vlint.SetBytes(Bytes, pos, len);
                    ulong val = vlint.UInt64;

                    if (pos == 0)
                    {
                        if (val < 40)
                        {
                            ans.Append('0');
                        }
                        else if (val < 80)
                        {
                            ans.Append('1');
                            val -= 40;
                        }
                        else
                        {
                            ans.Append('2');
                            val -= 80;
                        }
                    }

                    ans.Append('.');
                    ans.Append(val);

                    pos += (int)vlintLength;
                    len -= (int)vlintLength;
                }

                return ans.ToString();
            }

            //IGetDefaultTag
            public Raw.Tag GetDefaultTag ()
            {
                return new Raw.Tag(0x06, TagClasses.Universal, false);
            }
        }
    }; //class Raw

    /// <summary> Basic ASN encodings that are made up of either multiple or nested ASN types. </summary>
    public class Compound
    {
        /// <summary> A Tag-Length-Value.  This is the basis for most ASN encoding.  Note that the value itself might be another TagLengthValue, or some other ASN type. </summary>
        public class TagLengthValue: AsnValueBase
        {
            public Raw.Tag Tag=new Raw.Tag();
            public Raw.Length Length=new Raw.Length();
            public AsnValueBase Value=null;

            public override void AppendBytesTo(MemoryStream byteList)
            {
                if (Tag!=null)
                {
                    Tag.AppendBytesTo(byteList);
                }
                if (Length!=null)
                {
                    Length.AppendBytesTo(byteList);
                }
                if (Value!=null)
                {
                    Value.AppendBytesTo(byteList);
                }
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                long len=0;
                if (Value!=null)
                {
                    if (updateNestedStructures)
                    {
                        len=Value.ProcessLengths(updateLengthFields, updateNestedStructures);
                    }
                    else
                    {
                        len=Value.GetLength();
                    }

                    if (updateLengthFields)
                    {
                        Length.UInt64=(ulong)len;
                    }
                }
                else if (updateLengthFields)
                {
                    Length.UInt64=0;
                }

                if (Tag!=null)
                {
                    len+=Tag.GetLength();
                }

                if (Length!=null)
                {
                    len+=Length.GetLength();
                }
                return len;
            }

            public override long SetBytes(byte []data, long dataStart, long dataLength)
            {
                long tagLength=0;
                long lengthLength=0;
                long valueLength=0;
                long describedValueLength=0;

                //parse tag, length, and value
                try
                {
                    tagLength=Tag.SetBytes(data, dataStart, dataLength);

                    lengthLength=Length.SetBytes(data, dataStart+tagLength, dataLength-tagLength);

                    describedValueLength=(long)Length.UInt64;
                    Value=AsnValueParser.ParseTagValue(Tag, data, dataStart+tagLength+lengthLength, describedValueLength, out valueLength);
                }
                catch (System.Exception e)
                {
                    throw new AsnException("Exception parsing TagLengthValue with Tag("+(Tag==null?"null":Tag.ToString())+")", e);
                }

                //verify and return
                if (describedValueLength!=valueLength)
                {
                    //todo: investigate what ASN keyword this corresponds to.  From looking at the bytes it should obviously be a sequence even though its not contained in a sequence tag, so make it a sequence.
                    //todo: this is the simplest implementation but causes the first element of the sequence to be re-parsed.  We should use what we already parsed instead.
                    Sequence seq=new Sequence();
                    seq.SetBytes(data, dataStart+tagLength+lengthLength, describedValueLength);
                    Value=seq;
                }

                return tagLength+lengthLength+describedValueLength;
            }

            public void SetFrom(TagLengthValue tlv)
            {
                Tag=tlv.Tag;
                Length=tlv.Length;
                Value=tlv.Value;
            }

            public override string ToString()
            {
                return "Tag("+Tag+") Length("+Length+") Value("+Value+")";
            }
        };

        /// <summary> A typed version of the generic TagLengthValue.  Value and Tag are initally set a new instance and that instance's default tag. </summary>
        public class TagLengthValue<ValueType>: TagLengthValue where ValueType: AsnValueBase, IGetDefaultTag, new()
        {
            public new ValueType Value
            {
                get { return (ValueType)base.Value; }
                set { base.Value=value; }
            }

            public TagLengthValue()
            {
                Value=new ValueType();
                Tag=Value.GetDefaultTag();
            }
        };

        /// <summary> This is a TagLengthValue contained within another Tag-Length pair, which is how explicit tagging is done. </summary>
        public class ExplicitTagLengthValue: AsnValueBase
        {
            public Raw.Tag ExplicitTag
            {
                get { return outterTLV.Tag; }
                set { outterTLV.Tag=value; }
            }

            public Raw.Length ExplicitLength
            {
                get { return outterTLV.Length; }
                set { outterTLV.Length=value; }
            }

            public Raw.Tag ValueTag
            {
                get { return innerTLV.Tag; }
                set { innerTLV.Tag=value; }
            }

            public Raw.Length ValueLength
            {
                get { return innerTLV.Length; }
                set { innerTLV.Length=value; }
            }

            public AsnValueBase Value
            {
                get { return innerTLV.Value; }
                set { innerTLV.Value=value; }
            }

            public ExplicitTagLengthValue()
            {
                outterTLV.Value=innerTLV;
            }

            public override void AppendBytesTo(MemoryStream byteList)
            {
                outterTLV.AppendBytesTo(byteList);
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                return outterTLV.ProcessLengths(updateLengthFields, updateNestedStructures);
            }

            public override string ToString()
            {
                return "ExplicitTag("+ExplicitTag+") ExplicitLength("+ExplicitLength+") ValueTag("+ValueTag+") ValueLength("+ValueLength+") Value("+Value+")";
            }

            public TagLengthValue GetExplicitTagLengthValue()
            {
                return outterTLV;
            }

            public TagLengthValue GetValueTagLengthValue()
            {
                return innerTLV;
            }

            public void SetValueTagLengthValue(TagLengthValue tlv)
            {
                innerTLV=tlv;
                outterTLV.Value=innerTLV;
            }

            public void SetFrom(ExplicitTagLengthValue etlv)
            {
                outterTLV=etlv.GetExplicitTagLengthValue();
                innerTLV=etlv.GetValueTagLengthValue();
                outterTLV.Value=innerTLV;
            }

            //the nested tag-length-values
            private TagLengthValue outterTLV=new TagLengthValue();
            private TagLengthValue innerTLV=new TagLengthValue();
        };

        /// <summary> A sequence or sequence of. (0x10) </summary>
        public class Sequence: AsnValueBase, IGetDefaultTag
        {
            public AsnValueBase []Values=new AsnValueBase[0]; //normally these are always each a TLV

            public override void AppendBytesTo(MemoryStream byteList)
            {
                foreach (AsnValueBase value in Values)
                {
                    if (value!=null)
                    {
                        value.AppendBytesTo(byteList);
                    }
                }
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                long len=0;
                foreach (AsnValueBase value in Values)
                {
                    if (value!=null)
                    {
                        if (updateNestedStructures)
                        {
                            len+=value.ProcessLengths(updateLengthFields, updateNestedStructures);
                        }
                        else
                        {
                            len+=value.GetLength();
                        }
                    }
                }
                return len;
            }

            public override long SetBytes(byte []data, long dataStart, long dataLength)
            {
                 System.Collections.Generic.List<AsnValueBase> list=new System.Collections.Generic.List<AsnValueBase>();
                 long totalLength=0;

                 while (totalLength<dataLength)
                 {
                    try
                    {
                        long bytesUsed=0;
                        list.Add(AsnValueParser.Parse(data, dataStart+totalLength, dataLength-totalLength, out bytesUsed));
                        totalLength+=bytesUsed;
                    }
                    catch (System.Exception e)
                    {
                        throw new AsnException("Exception parsing Sequence index "+list.Count, e);
                    }
                 }

                 Values=list.ToArray();
                 return totalLength;
            }

            public override string ToString()
            {
                if (Values==null) return "Empty Sequence";
                return "Sequence of "+Values.Length+" values";
            }

            //IGetDefaultTag
            public Raw.Tag GetDefaultTag()
            {
                return new Raw.Tag(0x10, TagClasses.Universal, true);
            }
        };

        /// <summary> A string of 8-bit binary values, which are taken from a nested asn value. (0x04) </summary>
        public class OctetString: AsnValueBase, IGetDefaultTag
        {
            public AsnValueBase Value=null;

            public override void AppendBytesTo(MemoryStream byteList)
            {
                if (Value!=null)
                {
                    Value.AppendBytesTo(byteList);
                }
            }

            public override long ProcessLengths(bool updateLengthFields, bool updateNestedStructures)
            {
                long len=0;
                if (Value!=null)
                {
                    if (updateNestedStructures)
                    {
                        len=Value.ProcessLengths(updateLengthFields, updateNestedStructures);
                    }
                    else
                    {
                        len=Value.GetLength();
                    }
                }
                return len;
            }

            public override long SetBytes(byte []data, long dataStart, long dataLength)
            {
                 System.Collections.Generic.List<AsnValueBase> list=new System.Collections.Generic.List<AsnValueBase>();
                 long usedLength=0;

                try
                {
                    Value=AsnValueParser.Parse(data, dataStart, dataLength, out usedLength);
                }
                catch (System.Exception e)
                {
                    throw new AsnException("Exception parsing contents of Compound.OctetString", e);
                }

                return usedLength;
            }

            public override string ToString()
            {
                return "OctetString("+Value+")";
            }

            //IGetDefaultTag
            public Raw.Tag GetDefaultTag()
            {
                return new Raw.Tag(0x04, TagClasses.Universal, true);
            }
        };

        /// <summary> Processes asn TLVs or universal tag values. </summary>
        public class AsnValueParser
        {
            /// <summary> Controls whether the parser will throw when parsing bad ASN or whether it instead places a BadAsnBytes structure into the tree. </summary>
            public static bool ThrowOnBadAsn=true;

            /// <summary> Controls whether a TagLengthValue of a TagLengthValue gets converted to an ExplicitTagLengthValue. </summary>
            public static bool ConvertExplicitTags=true;

            /// <summary> Processes an asn tag-length-value into the appropriate asn structure (including all nested structures). </summary>
            public static AsnValueBase Parse(byte []data, long dataStart, long dataLength, out long dataLengthUsed)
            {
                //parse it as a simple tlv first
                TagLengthValue outterTlv=new TagLengthValue();

                try
                {
                    dataLengthUsed=outterTlv.SetBytes(data, dataStart, dataLength);
                }
                catch (System.Exception e)
                {
                    if (ThrowOnBadAsn)
                    {
                        throw;
                    }

                    dataLengthUsed=dataLength; //we have to set this, so pretend we consumed it all
                    return new BadAsnBytes(e, data, dataStart, dataLength);
                }

                //if the value is a tlv itself, then we will convert it to an ExplicitTagLengthValue instead
                if (outterTlv.Value!=null && ConvertExplicitTags)
                {
                    TagLengthValue innerTlv=outterTlv.Value as TagLengthValue;
                    if (innerTlv!=null)
                    {
                        ExplicitTagLengthValue expTlv=new ExplicitTagLengthValue();
                        expTlv.ExplicitTag=outterTlv.Tag;
                        expTlv.ExplicitLength=outterTlv.Length;
                        expTlv.ValueTag=innerTlv.Tag;
                        expTlv.ValueLength=innerTlv.Length;
                        expTlv.Value=innerTlv.Value;
                        return expTlv;
                    }
                }

                return outterTlv;
            }

            /// <summary> Creates as asn structure for a specific tag type and parses data into it. </summary>
            public static AsnValueBase ParseTagValue(Raw.Tag tag, byte []data, long dataStart, long dataLength, out long dataLengthUsed)
            {
                try
                {
                    //see if we have a private or a nested type inside
                    if (tag.Class!=TagClasses.Universal)
                    {
                        if (tag.Constructed) //other asn data is nested inside
                        {
                            TagLengthValue innerTlv=new TagLengthValue();
                            dataLengthUsed=innerTlv.SetBytes(data, dataStart, dataLength);
                            return innerTlv;
                        }
                        else //some sort of private data type?  represent it with just its bytes
                        {
                            AsnBytes unknown=new AsnBytes();
                            dataLengthUsed=unknown.SetBytes(data, dataStart, dataLength);
                            return unknown;
                        }
                    }

                    //parse it to one of the universal tag types
                    AsnValueBase value;
                    int tagNumber=(int)tag.Number;
                    switch (tagNumber)
                    {
                        case 0x01: //boolean (1)
                            value=new Raw.Boolean();
                            break;
                        case 0x02: //integer (2)
                            value=new Raw.Integer();
                            break;
                        case 0x03: //bit string (3)
                            value=new Raw.BitString();
                            break;
                        case 0x04: //octet string (4)
                        {
                            if (tag.Constructed)
                            {
                                value=new Compound.OctetString();
                            }
                            else
                            {
                                value=new Raw.OctetString();
                            }
                            break;
                        }
                        case 0x06: // oid (6)
                            value = new Raw.Oid();
                            break;
                        case 0x10: //sequence (16)
                        case 0x11: //set (17)
                            value=new Compound.Sequence();
                            break;
                        case 0x18: //generalized time (24)
                            value=new Raw.GeneralizedTime();
                            break;
                        case 0x1b: //general string (27)
                            value=new Raw.GeneralString();
                            break;
                        default:
                            throw new AsnException("Parsing of universal tag "+tagNumber+" is not implemented.");
                    };

                    dataLengthUsed=value.SetBytes(data, dataStart, dataLength);
                    return value;
                }
                catch (System.Exception e)
                {
                    if (ThrowOnBadAsn)
                    {
                        throw;
                    }

                    dataLengthUsed=dataLength; //we have to set this, so pretend we consumed it all
                    return new BadAsnBytes(e, data, dataStart, dataLength);
                }
            }
        };
    }; //class Compound
} //namespace ServerTestFramework.LiveService.Auth.Asn
