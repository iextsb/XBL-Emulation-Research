using System;
using ServerTestFramework.LiveService.Auth.Asn;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;

namespace ServerTestFramework.LiveService.Auth
{
    public class AuthDataBuilder
    {
        public static Kerberos.CommonTypeDataSequence CreateFrom(Kerberos.CommonTypeDataSequence cdts)
        {
            long type = cdts.Type.Int64;

            switch(type)
            {
                case 1:
                    return WindowsPacAuthData.Create(cdts);
                case 200:
                    return new Xbox2XkdcAuthData(cdts);
                case 300:
                    return new XenonXkdcAuthData(cdts);
                case 400:
                    return new Xenon2XkdcAuthData(cdts);
            }

            // If we don't get a valid type from sequence, just return the same thing
            return cdts;
        }
    }

    /// <summary> Windows server PAC Authdata.  This is used by both askdc and xkdc. </summary>
    public class WindowsPacAuthData: Kerberos.CommonTypeDataSequence
    {
        public const uint CT_Unknown=0;
        public const uint CT_Password=1;
        public const uint CT_RandomKey=2;
        public const uint CT_Certificate=3;
        public const uint CT_PIN=4;
        public const uint CT_SID=5;
        public const uint CT_RawPassport=6;
        public const uint CT_EncryptedPassport=7;

        public int ADType; //taken from the inner type data pair

        public struct PacTypeStructure
        {
            public uint BufferCount; //number of PacInfoBufferStructure
            public uint Version;     //currently always 0

            public byte[] GetBytes()
            {
                byte []blob=new byte[8];
                System.Array.Copy(System.BitConverter.GetBytes(BufferCount), 0, blob, 0, 4);
                System.Array.Copy(System.BitConverter.GetBytes(Version), 0, blob, 4, 4);
                return blob;
            }
        }
        public PacTypeStructure PacType=new PacTypeStructure();

        public struct PacInfoBufferStructure
        {
            public uint Type;        //type of structure
            public uint BufferSize;  //size of structure
            public ulong Offset;     //offset (from the very start of PacTypeStructure) in bytes of the start of the structure

            public byte[] GetBytes()
            {
                byte []blob=new byte[16];
                System.Array.Copy(System.BitConverter.GetBytes(Type), 0, blob, 0, 4);
                System.Array.Copy(System.BitConverter.GetBytes(BufferSize), 0, blob, 4, 4);
                System.Array.Copy(System.BitConverter.GetBytes(Offset), 0, blob, 8, 8);
                return blob;
            }
        }
        public PacInfoBufferStructure []PacInfo;

        //we normally have 1 of these in the old kdc, 0 in the new
        public class IdentityStructure
        {
            public uint  LengthOfIdentity;   //Should be 24.
            public uint  IdentityAttributes; //We set this to 0.
            public uint  IdentityType;       //We only use ID_PUID, or value 0.
            public uint  CredentialIdType;   //We use 2, 6, and 7.
            public ulong Puid;

            public IdentityStructure() {}
            public IdentityStructure(ulong puid)
            {
                LengthOfIdentity=24;
                IdentityAttributes=0;
                IdentityType=0;
                CredentialIdType=2;
                Puid=puid;
            }

            public byte[] GetBytes()
            {
                byte []blob=new byte[24];
                System.Array.Copy(System.BitConverter.GetBytes(LengthOfIdentity), 0, blob, 0, 4);
                System.Array.Copy(System.BitConverter.GetBytes(IdentityAttributes), 0, blob, 4, 4);
                System.Array.Copy(System.BitConverter.GetBytes(IdentityType), 0, blob, 8, 4);
                System.Array.Copy(System.BitConverter.GetBytes(CredentialIdType), 0, blob, 12, 4);
                System.Array.Copy(System.BitConverter.GetBytes(Puid), 0, blob, 16, 8);
                return blob;
            }

            public override string ToString()
            {
                return "Identity(Puid=0x"+ServerTestFramework.Utilities.Hexer.tohex(Puid)+" Attributes="+IdentityAttributes+" Type="+IdentityType+" CredentialId="+CredentialIdType+")";
            }
        }
        public IdentityStructure Identity;

        //we normally have 0-1 of these in the old kdc, 0 in the new
        public class CompoundIdentityStructure
        {
            public ushort NumberOfIdentities;
            public IdentityStructure []Identities;

            public byte[] GetBytes()
            {
                byte []blob=new byte[4+24*Identities.Length];
                System.Array.Copy(System.BitConverter.GetBytes(NumberOfIdentities), 0, blob, 0, 2); //skip 2 bytes
                for (int i=0; i<Identities.Length; ++i)
                {
                    System.Array.Copy(Identities[i].GetBytes(), 0, blob, 4+i*24, 24); //skip 2 bytes
                }
                return blob;
            }
        }
        public CompoundIdentityStructure CompoundIdentity;

        //we normally have 0 of these in the old kdc, 1 in the new
        public class XboxIdentityStructure
        {
            public ulong MachineId;
            public ulong []UserId=new ulong[4];
            public byte MachineIdCredential;
            public byte []UserIdCredential=new byte[4];

            public byte[] GetBytes()
            {
                byte []blob=new byte[45];
                System.Array.Copy(System.BitConverter.GetBytes(MachineId), 0, blob, 0, 8);
                for (int i=0; i<4; ++i)
                {
                    System.Array.Copy(System.BitConverter.GetBytes(UserId[i]), 0, blob, 8+i*8, 8);
                }
                blob[40]=MachineIdCredential;
                for (int i=0; i<4; ++i)
                {
                    blob[41+i]=UserIdCredential[i];
                }
                return blob;
            }

            public override string ToString()
            {
                return "XboxIdentity("+
                    "MachineId=0x"+ServerTestFramework.Utilities.Hexer.tohex(MachineId)+" Cred="+MachineIdCredential+", "+
                    "User0Id=0x"+ServerTestFramework.Utilities.Hexer.tohex(UserId[0])+" Cred="+UserIdCredential[0]+", "+
                    "User1Id=0x"+ServerTestFramework.Utilities.Hexer.tohex(UserId[1])+" Cred="+UserIdCredential[1]+", "+
                    "User2Id=0x"+ServerTestFramework.Utilities.Hexer.tohex(UserId[2])+" Cred="+UserIdCredential[2]+", "+
                    "User3Id=0x"+ServerTestFramework.Utilities.Hexer.tohex(UserId[3])+" Cred="+UserIdCredential[3]+
                    ")";
            }
        };

        public XboxIdentityStructure XboxIdentity;

        //we normally have 2 different signatures in the old kdc, 1 in the new
        public class PacSignatureStructure
        {
            public uint SignatureType;
            public byte []Signature;

            public byte[] GetBytes()
            {
                byte []blob=new byte[20];
                System.Array.Copy(System.BitConverter.GetBytes(SignatureType), 0, blob, 0, 4);
                System.Array.Copy(Signature, 0, blob, 4, 16);
                return blob;
            }
        }
        public PacSignatureStructure ServerSignature;
        public PacSignatureStructure PrivServerSignature;

        //This was found in the pc xmacs response ticket, and is a bug (but has long since been fixed, so should never be seen again)
        byte []ValidationSamInfo3Blob;  //supposedly contains an NDR encoded _PAC_NETLOGON_VALIDATION_SAM_INFO3 structure.

        /// <summary> Loads all fields from auth data bytes. </summary>
        public static WindowsPacAuthData Create(Kerberos.CommonTypeDataSequence genericAD)
        {
            WindowsPacAuthData ad=new WindowsPacAuthData();

            //copy to base first
            ad.SetFromAsn(genericAD);

            //The data in there is another CommonTypeDataSequence, which we need to parse out
            long used=0;
            AsnValueBase innerAsn=Compound.AsnValueParser.Parse(ad.Data.Bytes, 0, ad.Data.Bytes.Length, out used);
            Compound.TagLengthValue innerTlv=(Compound.TagLengthValue)innerAsn; //this is actually for an outter sequence of the inner data
            Compound.Sequence innerSeq=(Compound.Sequence)innerTlv.Value;
            Compound.TagLengthValue innerInnerTlv=(Compound.TagLengthValue)innerSeq.Values[0]; //this is the actual CommonTypeDataSequence
            Kerberos.CommonTypeDataSequence innerTypeDataPair=Kerberos.CommonTypeDataSequence.CreateFromAsn<Kerberos.CommonTypeDataSequence>(innerInnerTlv);

            //now we'll interpret the bytes into ourself
            ad.ADType=(int)innerTypeDataPair.Type.Int64;
            byte []data=innerTypeDataPair.Data.Bytes;

            //first grab the PacType structure
            ad.PacType.BufferCount=System.BitConverter.ToUInt32(data, 0);
            ad.PacType.Version=System.BitConverter.ToUInt32(data, 4);

            //now grab the series of PacInfo
            int offset=8;
            ad.PacInfo=new PacInfoBufferStructure[ad.PacType.BufferCount];
            for (int i=0; i<ad.PacType.BufferCount; ++i)
            {
                ad.PacInfo[i]=new PacInfoBufferStructure();
                ad.PacInfo[i].Type=System.BitConverter.ToUInt32(data, offset+0);
                ad.PacInfo[i].BufferSize=System.BitConverter.ToUInt32(data, offset+4);
                ad.PacInfo[i].Offset=System.BitConverter.ToUInt64(data, offset+8);
                offset+=16;
            }

            //now grab the actual meaningful data out
            foreach (PacInfoBufferStructure pib in ad.PacInfo)
            {
                if (pib.Type==88) //'X' - XboxIdentity
                {
                    if (ad.XboxIdentity!=null)
                    {
                        throw new UnexpectedTestResultException("Multiple XboxIdentity structures found in PAC AuthData.");
                    }

                    ServerTestFramework.Utilities.ValueCheck.Test("XboxIdentity Size", 45, pib.BufferSize);

                    ad.XboxIdentity=new XboxIdentityStructure();
                    ad.XboxIdentity.MachineId=System.BitConverter.ToUInt64(data, (int)pib.Offset+0);
                    ad.XboxIdentity.UserId[0]=System.BitConverter.ToUInt64(data, (int)pib.Offset+8);
                    ad.XboxIdentity.UserId[1]=System.BitConverter.ToUInt64(data, (int)pib.Offset+16);
                    ad.XboxIdentity.UserId[2]=System.BitConverter.ToUInt64(data, (int)pib.Offset+24);
                    ad.XboxIdentity.UserId[3]=System.BitConverter.ToUInt64(data, (int)pib.Offset+32);
                    ad.XboxIdentity.MachineIdCredential=data[pib.Offset+40];
                    ad.XboxIdentity.UserIdCredential[0]=data[pib.Offset+41];
                    ad.XboxIdentity.UserIdCredential[1]=data[pib.Offset+42];
                    ad.XboxIdentity.UserIdCredential[2]=data[pib.Offset+43];
                    ad.XboxIdentity.UserIdCredential[3]=data[pib.Offset+44];
                }
                else if (pib.Type==13) //PAC_CLIENT_IDENTITY
                {
                    ad.Identity=ParseIdentity(data, (int)pib.Offset);
                }
                else if (pib.Type==14) //PAC_COMPOUND_IDENTITY
                {
                    ad.CompoundIdentity=new CompoundIdentityStructure();
                    ad.CompoundIdentity.NumberOfIdentities=System.BitConverter.ToUInt16(data, (int)pib.Offset);
                    ad.CompoundIdentity.Identities=new IdentityStructure[ad.CompoundIdentity.NumberOfIdentities];
                    offset=(int)pib.Offset+4; //its 2 bytes, but due sloppy network coding it is padded like a C struct on a 32-bit machine, so it actually consumes 4 bytes
                    for (int i=0; i<ad.CompoundIdentity.NumberOfIdentities; ++i)
                    {
                        ad.CompoundIdentity.Identities[i]=ParseIdentity(data, offset);
                        offset+=(int)ad.CompoundIdentity.Identities[i].LengthOfIdentity;
                    }
                }
                else if (pib.Type==6) //PAC_SERVER_CHECKSUM
                {
                    ad.ServerSignature=new PacSignatureStructure();
                    ad.ServerSignature.SignatureType=System.BitConverter.ToUInt32(data, (int)pib.Offset+0);
                    ad.ServerSignature.Signature=new byte[pib.BufferSize-4];
                    System.Array.Copy(data, (int)pib.Offset+4, ad.ServerSignature.Signature, 0, ad.ServerSignature.Signature.Length);
                }
                else if (pib.Type==7) //PAC_PRIVSVR_CHECKSUM
                {
                    ad.PrivServerSignature=new PacSignatureStructure();
                    ad.PrivServerSignature.SignatureType=System.BitConverter.ToUInt32(data, (int)pib.Offset+0);
                    ad.PrivServerSignature.Signature=new byte[pib.BufferSize-4];
                    System.Array.Copy(data, (int)pib.Offset+4, ad.PrivServerSignature.Signature, 0, ad.PrivServerSignature.Signature.Length);
                }
                else if (pib.Type==1) //PAC_LOGON_INFO
                {
                    ad.ValidationSamInfo3Blob=new byte[pib.BufferSize];
                    System.Array.Copy(data, (int)pib.Offset, ad.ValidationSamInfo3Blob, 0, ad.ValidationSamInfo3Blob.Length);
                }
                else
                {
                    Global.RO.Warn("WindowsPacAuthData.Create: Unsupported pac info type "+pib.Type+" ignored.");
                }
            }

            if (ad.XboxIdentity!=null && (ad.Identity!=null || ad.CompoundIdentity!=null))
            {
                throw new UnexpectedTestResultException("Both XboxIdentity and old PAC Identities should not be present at the same time.");
            }

            return ad;
        }

        //We really should integrate this better with the AsnValueBase so it can be automatically serialized/deserialized like everything else.  We don't have time to do the right thing now, so this is a quick hack to copy the data in this structure back into the base class so it gets picked up when serialized later.
        public void SetupAndCopyToBase()
        {
            //convert the pieces to a blob of bytes
            byte []blob=GetStructBytes();

            //pack the bytes into asn containers and stuff that into the base
            Kerberos.CommonTypeDataSequence innerSeq=new Kerberos.CommonTypeDataSequence();
            innerSeq.Type.Int64=ADType;
            Raw.OctetString blobOs=new Raw.OctetString();
            blobOs.Bytes=blob;
            innerSeq.Data=blobOs;
            innerSeq.RecalculateLengths(true);

            Raw.OctetString outterOs=new Raw.OctetString();
            outterOs.Bytes=innerSeq.GetBytes();

            Compound.TagLengthValue outterTag=new Compound.TagLengthValue();
            outterTag.Tag=(new Compound.Sequence()).GetDefaultTag();
            outterTag.Value=outterOs;
            outterTag.RecalculateLengths(true);

            Raw.OctetString containingOs=new Raw.OctetString();
            containingOs.Bytes=outterTag.GetBytes();
            Data=containingOs;
        }

        //gets the bytes that represent the pac authdata blob (not including the asn container)
        protected byte[] GetStructBytes()
        {
            System.Collections.Generic.List<byte> blob=new System.Collections.Generic.List<byte>();

            blob.AddRange(PacType.GetBytes());

            foreach (PacInfoBufferStructure pi in PacInfo)
            {
                blob.AddRange(pi.GetBytes());
            }

            if (Identity!=null)
            {
                blob.AddRange(Identity.GetBytes());
            }

            if (CompoundIdentity!=null)
            {
                blob.AddRange(CompoundIdentity.GetBytes());
            }

            if (XboxIdentity!=null)
            {
                blob.AddRange(XboxIdentity.GetBytes());
            }

            if (ServerSignature!=null)
            {
                blob.AddRange(ServerSignature.GetBytes());
            }

            if (PrivServerSignature!=null)
            {
                blob.AddRange(PrivServerSignature.GetBytes());
            }

            return blob.ToArray();
        }

        //Recreates PacType and PacInfo and fills them in with valid stuff based on the other fields.  Also recomputes the signatures.
        public void RebuildHeaders()
        {
            //infos (this assumes the structure is ordered 13,14,6,7
            System.Collections.Generic.List<PacInfoBufferStructure> pibsList=new System.Collections.Generic.List<PacInfoBufferStructure>();

            //figure out the start of the actual buffers
            uint offset=0;
            offset+=8; //PacTypeStructure

            if (Identity!=null)
            {
                offset+=16; //PacInfoBufferStructure
            }

            if (CompoundIdentity!=null)
            {
                offset+=16; //PacInfoBufferStructure
            }

            if (XboxIdentity!=null)
            {
                offset+=16; //PacInfoBufferStructure
            }

            if (ServerSignature!=null)
            {
                offset+=16; //PacInfoBufferStructure
            }

            if (PrivServerSignature!=null)
            {
                offset+=16; //PacInfoBufferStructure
            }

            //fill in the info headers
            uint serverSignatureOffset=0, privServerSignatureOffset=0;

            if (Identity!=null)
            {
                PacInfoBufferStructure pibs=new PacInfoBufferStructure();
                pibs.Type=13;
                pibs.Offset=offset;
                pibs.BufferSize=24;
                offset+=24;
                pibsList.Add(pibs);
            }

            if (CompoundIdentity!=null)
            {
                uint bytesUsed=4+(uint)CompoundIdentity.Identities.Length*24;

                PacInfoBufferStructure pibs=new PacInfoBufferStructure();
                pibs.Type=14;
                pibs.Offset=offset;
                pibs.BufferSize=bytesUsed;
                offset+=bytesUsed;
                pibsList.Add(pibs);
            }

            if (XboxIdentity!=null)
            {
                uint bytesUsed=45;

                PacInfoBufferStructure pibs=new PacInfoBufferStructure();
                pibs.Type=88; //'X'
                pibs.Offset=offset;
                pibs.BufferSize=bytesUsed;
                offset+=bytesUsed;
                pibsList.Add(pibs);
            }

            if (ServerSignature!=null)
            {
                PacInfoBufferStructure pibs=new PacInfoBufferStructure();
                pibs.Type=6;
                pibs.Offset=offset;
                serverSignatureOffset=offset;
                pibs.BufferSize=20;
                offset+=20;
                pibsList.Add(pibs);
            }

            if (PrivServerSignature!=null)
            {
                PacInfoBufferStructure pibs=new PacInfoBufferStructure();
                pibs.Type=7;
                pibs.Offset=offset;
                privServerSignatureOffset=offset;
                pibs.BufferSize=20;
                offset+=20;
                pibsList.Add(pibs);
            }

            PacInfo=pibsList.ToArray();

            //type
            PacType=new PacTypeStructure();
            PacType.BufferCount=(uint)PacInfo.Length;
            PacType.Version=0;

            //now recompute the signatures
            byte []blob=GetStructBytes();

            if (privServerSignatureOffset!=0)
            {
                //zero out the existing signature in the blob so we don't checksum an old checksum
                System.Array.Copy(new byte[16], 0, blob, privServerSignatureOffset+4, 16);

                //it's all a lie.  contrary to what all the higher level kdc code says, it's not encrypted with a key or salt at all, it's just a md5 hash
                /*uint cksumType=7;
                uint salt=KERB_NON_KERB_CKSUM_SALT;  //17: KdcCrypo.NON_CKSUM_SALT
                byte []key=rgKey_XboxCom_Testnet;
                byte []checksum;
                m_pIKerbCrypt->Checksum(..., out checksum);  //CKerbCryptDll::Checksum(  //pcsChecksum->Sum   //md5Sum
                PrivServerSignature.Signature=checksum;*/

                PrivServerSignature.Signature=System.Security.Cryptography.MD5.Create().ComputeHash(blob);
            }

            if (serverSignatureOffset!=0)
            {
                //zero out the existing signature in the blob so we don't checksum an old checksum
                System.Array.Copy(new byte[16], 0, blob, serverSignatureOffset+4, 16);

                //plain old md5
                ServerSignature.Signature=System.Security.Cryptography.MD5.Create().ComputeHash(blob);
            }
        }

        private static IdentityStructure ParseIdentity(byte []data, int offset)
        {
            IdentityStructure id=new IdentityStructure();
            id.LengthOfIdentity=System.BitConverter.ToUInt32(data, offset+0);
            id.IdentityAttributes=System.BitConverter.ToUInt32(data, offset+4);
            id.IdentityType=System.BitConverter.ToUInt32(data, offset+8);
            id.CredentialIdType=System.BitConverter.ToUInt32(data, offset+12);
            if (id.IdentityType!=0) //we only know puid
            {
                Global.RO.Warn("WindowsPacAuthData.ParseIdentity: Non-puid identity is not supported.");
            }
            else
            {
                id.Puid=System.BitConverter.ToUInt64(data, offset+16);
            }

            return id;
        }

        public uint FindPuidCredentialType(ulong puid)
        {
            if (XboxIdentity!=null)
            {
                if (XboxIdentity.MachineId==puid)
                {
                    return XboxIdentity.MachineIdCredential;
                }

                for (int u=0; u<4; ++u)
                {
                    if (XboxIdentity.UserId[u]==puid)
                    {
                        return XboxIdentity.UserIdCredential[u];
                    }
                }
            }
            else
            {
                if (Identity!=null && Identity.Puid==puid)
                {
                    return Identity.CredentialIdType;
                }

                if (CompoundIdentity!=null)
                {
                    foreach (IdentityStructure iden in CompoundIdentity.Identities)
                    {
                        if (iden.Puid==puid)
                        {
                            return iden.CredentialIdType;
                        }
                    }
                }
            }

            throw new UnexpectedTestResultException("Unable to find puid in authdata: 0x"+ServerTestFramework.Utilities.Hexer.tohex(puid));
        }

        public override string ToString()
        {
            string s="WindowsPacAD - ASN Type "+Type+":";
            s+=" ADType("+ADType+")";

            if (Identity!=null)
            {
                s+=" Single"+Identity.ToString();
            }

            if (CompoundIdentity!=null)
            {
                s+=" Compound(";
                bool first=true;
                foreach (IdentityStructure id in CompoundIdentity.Identities)
                {
                    if (!first)
                    {
                        s+=" ";
                    }
                    first=false;

                    s+=id.ToString();
                }
                s+=")";
            }

            if (XboxIdentity!=null)
            {
                s+=" "+XboxIdentity.ToString();
            }

            //don't care about the signatures, so only indicating if they are present
            if (ServerSignature!=null)
            {
                s+=" ServerSignature(Type "+ServerSignature.SignatureType+", "+ServerSignature.Signature.Length+" bytes)";
            }
            if (PrivServerSignature!=null)
            {
                s+=" PrivServerSignature(Type "+PrivServerSignature.SignatureType+", "+PrivServerSignature.Signature.Length+" bytes)";
            }

            //the sam3 info blob
            if (ValidationSamInfo3Blob!=null)
            {
                s+=" ValidationSamInfo3Blob(0x"+ServerTestFramework.Utilities.Hexer.tohex(ValidationSamInfo3Blob)+")";
            }

            return s;
        }
    }

    /// <summary>
    /// Represents a user information object contained in an authdata struct
    /// </summary>
    public class Xuid
    {
        public ulong UserID;
        public uint UserFlags;

        public Xuid(ulong userId, uint userFlags)
        {
            this.UserID = userId;
            this.UserFlags = userFlags;
        }

        public Xuid(byte[] bytes, int offset)
        {
            UserID = System.BitConverter.ToUInt64(bytes, offset + 0);
            UserFlags = System.BitConverter.ToUInt32(bytes, offset + 16);
        }

        public override string ToString()
        {
            return "UserID=0x" + ServerTestFramework.Utilities.Hexer.tohex(UserID) + " UserFlags=0x" + ServerTestFramework.Utilities.Hexer.tohex(UserFlags);
        }
    }

    /// <summary>
    /// Base authdata clrass for all Xbox authdata structures
    /// </summary>
    public abstract class XboxAuthDataBase : Kerberos.CommonTypeDataSequence
    {
        /// <summary>
        /// All authdata structs coming back from the XKDC have the signature prepended
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] ServerSignature; // 16 bytes

        private ushort authDataVersion;
        private ushort authDataSize;
        private ushort clientMajorVersion;
        private ushort clientMinorVersion;
        private ushort clientBuildNumber;
        private ushort clientQFENumber;

        public virtual ushort AuthDataVersion { get { return authDataVersion; } set { authDataVersion = value; }}
        public virtual ushort AuthDataSize { get { return authDataSize; } set { authDataSize = value; } }
        public virtual ushort ClientMajorVersion { get { return clientMajorVersion; } set { clientMajorVersion = value; } }
        public virtual ushort ClientMinorVersion { get { return clientMinorVersion; } set { clientMinorVersion = value; } }
        public virtual ushort ClientBuildNumber { get { return clientBuildNumber; } set { clientBuildNumber = value; } }
        public virtual ushort ClientQFENumber { get { return clientQFENumber; } set { clientQFENumber = value; } }

        // The following members are available in all versions of authdata
        public abstract ulong XboxID { get; set; }
        public abstract uint TitleID { get; set; }
        public abstract uint TitleVersion { get; set; }
        public abstract uint TitleRegion { get; set; }
        public abstract byte[] Key { get; set; }

        /// <summary>
        /// Get information about a specific user
        /// </summary>
        /// <param name="userIndex">The index of the user to lookup</param>
        /// <returns>The Xuid (user id and flags) of the specified user</returns>
        public abstract Xuid GetUser(uint userIndex);
        /// <summary>
        /// Get the trust factor of a specific user
        /// </summary>
        /// <param name="userIndex">The index of the user to lookup</param>
        /// <returns>A value between 0.0 and 1.0 representing the trust factor of the specified user</returns>
        public abstract float GetUserTrustFactor(uint userIndex);

        /// <summary>
        /// Indicates the number of services of a specific type contained in the authdata
        /// </summary>
        public abstract uint ServiceCount { get; }
        /// <summary>
        /// Determines if the authdata grants a specific service
        /// </summary>
        /// <param name="serviceId">The id of the service to check for</param>
        /// <returns>True if the authdata grants the given service, false otherwise.</returns>
        public abstract bool HasService(uint serviceId);
        /// <summary>
        /// Add a grant for the given service to the authdata
        /// </summary>
        /// <param name="serviceId">The id of the service to grant</param>
        public abstract void AddService(uint serviceId);
        /// <summary>
        /// Removes a grant for a given service from the authdata
        /// </summary>
        /// <param name="serviceId">The id of the service to revoke</param>
        public abstract void RemoveService(uint serviceId);
        /// <summary>
        /// Allows removal of a service at a specific position in the authdata.
        /// Depending on the authdata type this will have a different effect
        /// </summary>
        /// <param name="index">The index of the service to revoke</param>
        public abstract void RemoveServiceAt(uint index);

        /// <summary> Retrieves a list of byte services that are present. </summary>
        public abstract uint[] GetByteServices();

        /// <summary> Retrieves a list of dword services that are present. </summary>
        public abstract uint[] GetDwordServices();

        /// <summary>
        /// Get an alternate title id from the authdata
        /// </summary>
        /// <param name="index">The index to check</param>
        /// <returns>The alternate title id at the given index</returns>
        public abstract uint GetAltTitleId(uint index);

        /// <summary>
        /// Create an empty XboxAuthDataBase structure
        /// </summary>
        public XboxAuthDataBase() { }

        /// <summary>
        /// Create an XboxAuthDataBase structure and populate it from 
        /// the provided ASN data
        /// </summary>
        /// <param name="cdts">The ASN data to create the structure from</param>
        public XboxAuthDataBase(Kerberos.CommonTypeDataSequence ctds)
        {
            //copy to base first
            SetFromAsn(ctds);

            System.IO.BinaryReader reader=new System.IO.BinaryReader(new System.IO.MemoryStream(ctds.Data.Bytes));
            ReadFrom(reader);
        }

        /// <summary>
        /// Override in inheriting classes to read raw data from the encoded 
        /// structure into the version specific authdata fields
        /// </summary>
        /// <param name="reader">The reader which contains the raw authdata</param>
        public virtual void ReadFrom(BinaryReader reader)
        {
            this.ServerSignature = reader.ReadBytes(16);
            this.AuthDataVersion = reader.ReadUInt16();
            this.AuthDataSize = reader.ReadUInt16();

            // Lets do a quick check to ensure that we have enough bytes remaining
            long remainingBytes = reader.BaseStream.Length - reader.BaseStream.Position;
            // If there are fewer bytes remaining than the expected size make a note
            if (remainingBytes < (this.AuthDataSize - (sizeof(UInt16) * 2)))
            {
                Global.RO.Warn("Not enough stream data for authdata structure.");
            }

            this.ClientMajorVersion = reader.ReadUInt16();
            this.ClientMinorVersion = reader.ReadUInt16();
            this.ClientBuildNumber = reader.ReadUInt16();
            this.ClientQFENumber = reader.ReadUInt16();
        }

        // A bunch of delegate helper methods for printing stuff out
        // These should be in STF Utilities.
        public delegate String ConvertToStringDelegate<T>(T t);
        public static String ObjToString<T>(T t)
        {
            return t.ToString();
        }

        public static String ValuesToList<T>(T[] values)
        {
            return ValuesToList(values, "", ObjToString);
        }

        public static String ValuesToList<T>(T[] values, String prefix, ConvertToStringDelegate<T> converter)
        {
            if (values.Length == 0)
            {
                return String.Empty;
            }

            StringBuilder sb = new StringBuilder();

            foreach (T t in values)
            {
                sb.AppendFormat("{0}{1}, ", prefix, converter(t));
            }

            sb.Remove(sb.Length - 2, 2);
            return sb.ToString();
        }
    }

    /// <summary>
    /// Xbox2Authdata from inside an xkdc ticket.
    /// </summary>
    public class Xbox2XkdcAuthData : XboxAuthDataBase
    {
        private uint    titleId;
        private uint    titleVersion;
        private uint    titleRegion;
        private ulong   xboxID;
        private Xuid[]  users; //array of 4
        private uint    numServices;
        private uint[]  services; //array of 12
        private float[] userTrustFactor; //array of 4
        private uint[]  altTitleID; //array of 4
        private byte[]  key; //16 bytes

        public override uint TitleID { get { return titleId; } set { titleId = value; } }
        public override uint TitleVersion { get { return titleVersion; } set { titleVersion = value; } }
        public override uint TitleRegion { get { return titleRegion; } set { titleRegion = value; } }
        public override ulong XboxID { get { return xboxID; } set { xboxID = value; } }
        public override byte[] Key { get { return key; } set { key = value; } }

        public override Xuid GetUser(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex");
            }

            return users[userIndex];
        }

        public override float GetUserTrustFactor(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex");
            }

            return userTrustFactor[userIndex];
        }

        public override uint GetAltTitleId(uint index)
        {
            if (index > 3)
            {
                throw new ArgumentOutOfRangeException("index");
            }

            return altTitleID[index];
        }

        /// <summary>
        /// Indicates the total number of services in this authdata
        /// </summary>
        public override uint ServiceCount { get { return numServices; } }

        public override bool HasService(uint serviceId)
        {
            for (int i = 0; i < numServices; i++)
            {
                if (services[i] == serviceId)
                {
                    return true;
                }
            }

            return false;
        }

        public override void AddService(uint serviceId)
        {
            if (numServices < 12)
            {
                services[numServices++] = serviceId;
            }
        }

        public override void RemoveService(uint serviceId)
        {
            bool found = false;
            for (int i = 0; i < numServices; i++)
            {
                if (found)
                {
                    // Shift the service down and clear the current one
                    services[i - 1] = services[i];
                    services[i] = 0;
                }
                else if (services[i] == serviceId)
                {
                    found = true;
                    // We need to clear this in case it's the last service
                    services[i] = 0;
                }
            }

            if (found)
            {
                numServices--;
            }
        }

        public override void RemoveServiceAt(uint index)
        {
            if (index >= numServices)
            {
                throw new IndexOutOfRangeException("index");
            }

            RemoveService(services[index]);
        }

        public override uint[] GetByteServices()
        {
            System.Collections.Generic.List<uint> bs = new System.Collections.Generic.List<uint>();

            foreach (uint s in services)
            {
                if (s>0 && s<=127)
                {
                    bs.Add(s);
                }
            }

            return bs.ToArray();
        }

        public override uint[] GetDwordServices()
        {
            System.Collections.Generic.List<uint> dws = new System.Collections.Generic.List<uint>();

            foreach (uint s in services)
            {
                if (s>=256)
                {
                    dws.Add(s);
                }
            }

            return dws.ToArray();
        }

        /// <summary>
        /// Create an empty Xbox2XkdcAuthData structure
        /// </summary>
        public Xbox2XkdcAuthData() { }

        /// <summary>
        /// Create an Xbox2XkdcAuthData structure and populate it from 
        /// the provided ASN data
        /// </summary>
        /// <param name="cdts">The ASN data to create the structure from</param>
        public Xbox2XkdcAuthData(Kerberos.CommonTypeDataSequence cdts) : base(cdts) { }

        public override void ReadFrom(BinaryReader reader)
        {
            base.ReadFrom(reader);

            // Let's check a few things.
            if (AuthDataVersion != 0x02)
            {
                Global.RO.Warn("Attempting to read Xbox2AuthData from authdata version 0x{0:X}", AuthDataVersion);
            }

            if (AuthDataSize != 180)
            {
                Global.RO.Warn("Xbox2AuthData structure not expected size.  Expected: {0}, Got: {1}", 180, AuthDataSize);
            }

            this.TitleID = reader.ReadUInt32();
            this.TitleVersion = reader.ReadUInt32();
            this.TitleRegion = reader.ReadUInt32();
            this.XboxID = reader.ReadUInt64();
            this.users = new Xuid[4];
            for (int i = 0; i < 4; i++)
            {
                this.users[i] = new Xuid(reader.ReadUInt64(), reader.ReadUInt32());
            }

            this.numServices = reader.ReadUInt32();
            this.services = new uint[12];
            for (int i = 0; i < 12; i++)
            {
                this.services[i] = reader.ReadUInt32();
            }

            this.userTrustFactor = new float[4];
            for (int i = 0; i < 4; i++)
            {
                this.userTrustFactor[i] = reader.ReadSingle();
            }

            this.altTitleID = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                this.altTitleID[i] = reader.ReadUInt32();
            }

            this.Key = reader.ReadBytes(16);
        }

        /// <summary> Loads all fields from auth data bytes. </summary>
        public static Xbox2XkdcAuthData Create(Kerberos.CommonTypeDataSequence genericAD)
        {
            return new Xbox2XkdcAuthData(genericAD);
        }

        public override string ToString()
        {
            string s="Xbox2AuthData - ASN Type "+Type+":";
            s+="\nXkdcAD ServerSignature: 0x"+ServerTestFramework.Utilities.Hexer.tohex(ServerSignature);
            s+="\nXkdcAD AuthDataVersion: "+AuthDataVersion;
            s+="\nXkdcAD AuthDataSize: "+AuthDataSize;
            s+="\nXkdcAD ClientVersion: "+ClientMajorVersion+"."+ClientMinorVersion+"."+ClientBuildNumber+"."+ClientQFENumber;
            s+="\nXkdcAD TitleID: 0x"+ServerTestFramework.Utilities.Hexer.tohex(TitleID);
            s+="\nXkdcAD TitleVersion: "+TitleVersion;
            s+="\nXkdcAD TitleRegion: "+TitleRegion;
            s+="\nXkdcAD XboxID: 0x" + ServerTestFramework.Utilities.Hexer.tohex(XboxID);
            s+="\nXkdcAD Users: " + ValuesToList(users);
            s+="\nXkdcAD NumServices: " + numServices;
            s+="\nXkdcAD ServiceID: " + ValuesToList(services);
            s+="\nXkdcAD UserTrustFactor: " + ValuesToList(userTrustFactor);
            s+="\nXkdcAD AltTitleID: " + ValuesToList(altTitleID, "0x", ServerTestFramework.Utilities.Hexer.tohex);
            s+="\nXkdcAD Key: 0x"+ServerTestFramework.Utilities.Hexer.tohex(Key);
            return s;
        }
    }

    /// <summary>
    /// Base Authdata class for all Xenon authdata structures
    /// </summary>
    public abstract class XenonAuthDataBase : XboxAuthDataBase
    {
        // Members new to AuthData3+
        public abstract uint AuthDataFlags { get; set; }
        public abstract uint ConsoleRegion { get; set; }
        public abstract uint MediaId { get; set; }
        public abstract ushort LanguageId { get; set; }

        public abstract bool HasPrivilege(uint privilegeId);
        public abstract bool HasPrivilege(uint privilegeId, uint userIndex);
        public abstract void SetPrivilege(uint privilegeId);
        public abstract void SetPrivilege(uint privilegeId, uint userIndex);
        public abstract void ClearPrivilege(uint privilegeId);
        public abstract void ClearPrivilege(uint privilegeId, uint userIndex);
        public abstract byte[] GetPrivileges();
        public abstract byte[] GetPrivileges(uint userIndex);
        public abstract uint[] GetDwordServicesArray();

        public override uint[] GetByteServices()
        {
            System.Collections.Generic.List<uint> bs = new System.Collections.Generic.List<uint>();

            for (uint s=0; s<128; ++s)
            {
                if (HasService(s))
                {
                    bs.Add(s);
                }
            }

            return bs.ToArray();
        }

        public override uint[] GetDwordServices()
        {
            System.Collections.Generic.List<uint> dws = new System.Collections.Generic.List<uint>();

            foreach (uint s in GetDwordServicesArray())
            {
                if (s!=0)
                {
                    dws.Add(s);
                }
            }

            return dws.ToArray();
        }

        public XenonAuthDataBase() { }

        public XenonAuthDataBase(Kerberos.CommonTypeDataSequence genericAd) : base(genericAd) { }
    }

    /// <summary> 
    /// XenonAuthdata from inside an xkdc ticket.
    /// </summary>
    public class XenonXkdcAuthData: XenonAuthDataBase
    {
        private uint    titleId;
        private uint    titleVersion;
        private uint    titleRegion;
        private uint    consoleRegion;
        private uint    mediaId;
        private ushort  languageId;
        private uint    authDataFlags;
        private ushort  numPrivileges;
        private byte[]  privileges; //256 bits, 32 bytes, or 8 dwords
        private ulong   xboxID;
        private Xuid[]  users; //array of 4
        private float[] userTrustFactor; //array of 4
        private ushort  numDwordServices;
        private uint[]  services; //array of 4
        private uint[]  altTitleID; //array of 4
        private byte[]  key; //16 bytes

        public override uint AuthDataFlags { get { return authDataFlags; } set { authDataFlags = value; } }
        public override uint TitleID { get { return titleId; } set { titleId = value; } }
        public override uint TitleVersion { get { return titleVersion; } set { titleVersion = value; } }
        public override uint TitleRegion { get { return titleRegion; } set { titleRegion = value; } }
        public override ulong XboxID { get { return xboxID; } set { xboxID = value; } }

        public override uint ConsoleRegion { get { return consoleRegion; } set { consoleRegion = value; } }
        public override uint MediaId { get { return mediaId; } set { mediaId = value; } }
        public override ushort LanguageId { get { return languageId; } set { languageId = value; } }

        public override byte[] Key { get { return key; } set { key = value; } }

        public override Xuid GetUser(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex");
            }

            return users[userIndex];
        }

        public override float GetUserTrustFactor(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex");
            }

            return userTrustFactor[userIndex];
        }

        public override uint GetAltTitleId(uint index)
        {
            if (index > 3)
            {
                throw new ArgumentOutOfRangeException("index");
            }

            return altTitleID[index];
        }

        public override bool HasPrivilege(uint privilegeId, uint userIndex)
        {
            return HasPrivilege(privilegeId);
        }

        public override bool HasPrivilege(uint privilegeId)
        {
            if (privilegeId > 255)
            {
                return false;
            }

            // Figure out which byte it's in
            uint privilegeByte = privilegeId / 8;
            // And create the privilege mask
            byte privilegeMask = (byte)(1 << ((int)privilegeId % 8));

            return (privileges[privilegeByte] & privilegeMask) == privilegeMask;
        }

        public override void SetPrivilege(uint privilegeId, uint userIndex)
        {
            // AuthData3 does not have user specific privileges
            // so we just ignore the user index
            SetPrivilege(privilegeId);
        }

        public override void SetPrivilege(uint privilegeId)
        {
            if (privilegeId > 255)
            {
                throw new ArgumentOutOfRangeException("privilegeId");
            }

            // Figure out which byte it's in
            uint privilegeByte = privilegeId / 8;
            // And create the privilege mask
            byte privilegeMask = (byte)(1 << ((int)privilegeId % 8));

            privileges[privilegeByte] |= privilegeMask;
        }

        public override void ClearPrivilege(uint privilegeId, uint userIndex)
        {
            // AuthData3 does not have user specific privileges
            // so we just ignore the user index
            ClearPrivilege(privilegeId);
        }

        public override void ClearPrivilege(uint privilegeId)
        {
            if (privilegeId > 255)
            {
                throw new ArgumentOutOfRangeException("privilegeId");
            }

            // Figure out which byte it's in
            uint privilegeByte = privilegeId / 8;
            // And create the privilege mask
            byte privilegeMask = (byte)(1 << ((int)privilegeId % 8));

            privileges[privilegeByte] &= (byte)~privilegeMask;
        }

        public override byte[] GetPrivileges(uint userIndex)
        {
            return GetPrivileges();
        }

        public override byte[] GetPrivileges()
        {
            byte[] privs = new byte[32];
            Array.Copy(this.privileges, privs, 32);

            return privs;
        }

        public override uint[] GetDwordServicesArray()
        {
            return services;
        }

        /// <summary>
        /// Indicates the number of DWORD services in this authdata
        /// </summary>
        public override uint ServiceCount { get { return numDwordServices; } }

        public override bool HasService(uint serviceId)
        {
            // Check in base services
            if (serviceId < 128)
            {
                return HasPrivilege(serviceId);
            }
            // Check in extended services
            {
                for (int i = 0; i < numDwordServices; i++)
                {
                    if (services[i] == serviceId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override void AddService(uint serviceId)
        {
            if (serviceId < 128)
            {
                // Check is privileges
                SetPrivilege(serviceId);
            }
            else
            {
                // Check in DWORD services
                if (numDwordServices < 4)
                {
                    services[numDwordServices++] = serviceId;
                }
            }
        }

        public override void RemoveService(uint serviceId)
        {
            if (serviceId < 128)
            {
                ClearPrivilege(serviceId);
            }
            else
            {
                bool found = false;
                for (int i = 0; i < numDwordServices; i++)
                {
                    if (found)
                    {
                        // Shift the service down and clear the current one
                        services[i - 1] = services[i];
                        services[i] = 0;
                    }
                    else if (services[i] == serviceId)
                    {
                        found = true;
                        // We need to clear it here in case it's the last service
                        services[i] = 0;
                    }
                }

                if (found)
                {
                    numDwordServices--;
                }
            }
        }

        public override void RemoveServiceAt(uint index)
        {
            if (index > 3)
            {
                throw new IndexOutOfRangeException("index");
            }

            RemoveService(services[index]);
        }

        /// <summary>
        /// Create an empty XenonXkdcAuthData structure
        /// </summary>
        public XenonXkdcAuthData() { }

        /// <summary>
        /// Create an XenonXkdcAuthData structure and populate it from 
        /// the provided ASN data
        /// </summary>
        /// <param name="cdts">The ASN data to create the structure from</param>
        public XenonXkdcAuthData(Kerberos.CommonTypeDataSequence cdts) : base(cdts) { }

        public override void ReadFrom(BinaryReader reader)
        {
            base.ReadFrom(reader);

            // Let's check a few things.
            if (AuthDataVersion != 0x03)
            {
                Global.RO.Warn("Attempting to read XenonAuthData from authdata version 0x{0:X}", AuthDataVersion);
            }

            if (AuthDataSize != 194)
            {
                Global.RO.Warn("XenonAuthData structure not expected size.  Expected: {0}, Got: {1}", 194, AuthDataSize);
            }

            this.TitleID = reader.ReadUInt32();
            this.TitleVersion = reader.ReadUInt32();
            this.TitleRegion = reader.ReadUInt32();
            this.ConsoleRegion = reader.ReadUInt32();
            this.MediaId = reader.ReadUInt32();
            this.LanguageId = reader.ReadUInt16();
            this.AuthDataFlags = reader.ReadUInt32();
            this.numPrivileges = reader.ReadUInt16();
            this.privileges = reader.ReadBytes(32);
            this.XboxID = reader.ReadUInt64();

            this.users = new Xuid[4];
            for (int i = 0; i < 4; i++)
            {
                this.users[i] = new Xuid(reader.ReadUInt64(), reader.ReadUInt32());
            }

            this.userTrustFactor = new float[4];
            for (int i = 0; i < 4; i++)
            {
                this.userTrustFactor[i] = reader.ReadSingle();
            }

            this.numDwordServices = reader.ReadUInt16();
            this.services = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                this.services[i] = reader.ReadUInt32();
            }

            this.altTitleID = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                this.altTitleID[i] = reader.ReadUInt32();
            }

            this.Key = reader.ReadBytes(16);
        }

        /// <summary> Loads all fields from auth data bytes. </summary>
        public static XenonXkdcAuthData Create(Kerberos.CommonTypeDataSequence genericAD)
        {
            return new XenonXkdcAuthData(genericAD);
        }

        public override string ToString()
        {
            string s = "XenonAuthData - ASN Type " + Type + ":";
            s += "\nXkdcAD ServerSignature: 0x" + ServerTestFramework.Utilities.Hexer.tohex(ServerSignature);
            s += "\nXkdcAD AuthDataVersion: " + AuthDataVersion;
            s += "\nXkdcAD AuthDataSize: " + AuthDataSize;
            s += "\nXkdcAD ClientVersion: " + ClientMajorVersion + "." + ClientMinorVersion + "." + ClientBuildNumber + "." + ClientQFENumber;
            s += "\nXkdcAD TitleID: 0x" + ServerTestFramework.Utilities.Hexer.tohex(TitleID);
            s += "\nXkdcAD TitleVersion: " + TitleVersion;
            s += "\nXkdcAD TitleRegion: " + TitleRegion;
            s += "\nXkdcAD ConsoleRegion: " + ConsoleRegion;
            s += "\nXkdcAD MediaID: " + mediaId;
            s += "\nXkdcAD LanguageID: " + languageId;
            s += "\nXkdcAD AuthDataFlags: 0x" + ServerTestFramework.Utilities.Hexer.tohex(AuthDataFlags);
            s += "\nXkdcAD NumPrivileges: " + numPrivileges;
            s += "\nXkdcAD Privileges: 0x" + ServerTestFramework.Utilities.Hexer.tohex(privileges);
            s += "\nXkdcAD XboxID: 0x" + ServerTestFramework.Utilities.Hexer.tohex(XboxID);
            s += "\nXkdcAD Users: " + ValuesToList(users);
            s += "\nXkdcAD UserTrustFactor: " + ValuesToList(userTrustFactor);
            s += "\nXkdcAD NumDwordServices: " + numDwordServices;
            s += "\nXkdcAD ServiceID: " + ValuesToList(services);
            s += "\nXkdcAD AltTitleID: " + ValuesToList(altTitleID, "0x", ServerTestFramework.Utilities.Hexer.tohex);
            s += "\nXkdcAD Key: 0x" + ServerTestFramework.Utilities.Hexer.tohex(Key);
            return s;
        }
    }

    /// <summary>
    /// Xenon2Authdata from inside an xkdc ticket.
    /// </summary>
    public class Xenon2XkdcAuthData : XenonAuthDataBase
    {
        private uint authDataFlags;
        private ulong xboxId;
        private float consoleTrustFactor;
        private uint titleId;
        private uint titleVersion;
        private uint titleRegion;
        private uint consoleRegion;
        private uint mediaId;
        private ushort languageId;
        private ushort numExtendedServices;
        private uint[] extendedServices; // Array of 4, This is *not* a bitmask of services
        private Xuid[] users; //array of 4
        private float[] userTrustFactor; //array of 4

        private uint[] baseServices; // Array of 4, This is a bitmask of services
        private uint[] machinePrivileges; // Array of 1, This is a bitmask of privileges
        private uint[][] userPrivileges; // Array of 4x3, This is a bitmask of privileges

        private uint[] altTitleID; //array of 4
        private ulong flowToken;
        private byte[] reserved; //array of 24
        private byte[] key; //16 bytes

        public override uint AuthDataFlags { get { return authDataFlags; } set { authDataFlags = value; } }
        public override ulong XboxID { get { return xboxId; } set { xboxId = value; } }
        public virtual float ConsoleTrustFactor { get { return consoleTrustFactor; } set { consoleTrustFactor = value; } }
        public override uint TitleID { get { return titleId; } set { titleId = value; } }
        public override uint TitleVersion { get { return titleVersion; } set { titleVersion = value; } }
        public override uint TitleRegion { get { return titleRegion; } set { titleRegion = value; } }
        public override uint ConsoleRegion { get { return consoleRegion; } set { consoleRegion = value; } }
        public override uint MediaId { get { return mediaId; } set { mediaId = value; } }
        public override ushort LanguageId { get { return languageId; } set { languageId = value; } }
        public ulong FlowToken { get { return flowToken; } set { flowToken = value; } }
        public override byte[] Key { get { return key; } set { key = value; } }

        public override Xuid GetUser(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex");
            }

            return users[userIndex];
        }

        public override float GetUserTrustFactor(uint userIndex)
        {
            if (userIndex > 3)
            {
                throw new ArgumentOutOfRangeException("userIndex");
            }

            return userTrustFactor[userIndex];
        }

        public override uint GetAltTitleId(uint index)
        {
            if (index > 3)
            {
                throw new ArgumentOutOfRangeException("index");
            }

            return altTitleID[index];
        }

        public override bool HasPrivilege(uint privilegeId)
        {
            return HasPrivilege(privilegeId, 0);
        }

        public override bool HasPrivilege(uint privilegeId, uint userIndex)
        {
            if (privilegeId < 128)
            {
                // Check in base services

                // Figure out which DWORD it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                return (baseServices[privilegeDword] & privilegeMask) == privilegeMask;
            }
            else if (privilegeId < 160)
            {
                // Check in machine privileges
                privilegeId -= 128;

                // Figure out which DWORD it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                return (machinePrivileges[privilegeDword] & privilegeMask) == privilegeMask;
            }
            else if(privilegeId < 256)
            {
                // Check in user privileges
                privilegeId -= 160;

                // Figure out which byte it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                return (userPrivileges[userIndex][privilegeDword] & privilegeMask) == privilegeMask;
            }

            return false;
        }

        public override void SetPrivilege(uint privilegeId)
        {
            SetPrivilege(privilegeId, 0);
        }

        public override void SetPrivilege(uint privilegeId, uint userIndex)
        {
            if (privilegeId < 128)
            {
                // Check in base services

                // Figure out which DWORD it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                baseServices[privilegeDword] |= privilegeMask;
            }
            else if (privilegeId < 160)
            {
                // Check in machine privileges
                privilegeId -= 128;

                // Figure out which DWORD it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                machinePrivileges[privilegeDword] |= privilegeMask;
            }
            else if (privilegeId < 256)
            {
                // Check in user privileges
                privilegeId -= 160;

                // Figure out which byte it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                userPrivileges[userIndex][privilegeDword] |= privilegeMask;
            }
        }

        public override void ClearPrivilege(uint privilegeId)
        {
            ClearPrivilege(privilegeId, 0);
        }

        public override void ClearPrivilege(uint privilegeId, uint userIndex)
        {
            if (privilegeId < 128)
            {
                // Check in base services

                // Figure out which DWORD it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                baseServices[privilegeDword] &= ~privilegeMask;
            }
            else if (privilegeId < 160)
            {
                // Check in machine privileges
                privilegeId -= 128;

                // Figure out which DWORD it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                machinePrivileges[privilegeDword] &= ~privilegeMask;
            }
            else if (privilegeId < 256)
            {
                // Check in user privileges
                privilegeId -= 160;

                // Figure out which byte it's in
                uint privilegeDword = privilegeId / 32;
                // And create the privilege mask
                uint privilegeMask = (uint)1 << ((int)privilegeId % 32);

                userPrivileges[userIndex][privilegeDword] &= ~privilegeMask;
            }
        }

        public override byte[] GetPrivileges()
        {
            return GetPrivileges(0);
        }

        public override byte[] GetPrivileges(uint userIndex)
        {
            byte[] privs = new byte[32];

            // Copy all the base services
            AddBytes(baseServices, ref privs, 0);
            // Copy all machine privs
            AddBytes(machinePrivileges, ref privs, 4);
            // Copy all privileges for the given user (must do each uint)
            AddBytes(userPrivileges[userIndex], ref privs, 5);

            return privs;
        }

        public override uint[] GetDwordServicesArray()
        {
            return extendedServices;
        }

        private void AddBytes(uint[] src, ref byte[] dest, int destIndex)
        {
            byte[] srcBytes = null;
            int index = destIndex;
            for (int i = 0; i < src.Length; i++)
            {
                srcBytes = BitConverter.GetBytes(src[i]);
                for (int j = 0; j < srcBytes.Length; j++)
                {
                    dest[index++] = srcBytes[j];
                }
            }
        }

        /// <summary>
        /// Indicates the number of extended services in this authdata
        /// </summary>
        public override uint ServiceCount { get { return numExtendedServices; } }

        public override bool HasService(uint serviceId)
        {
            // Check in base services
            if (serviceId < 128)
            {
                return HasPrivilege(serviceId);
            }
            // Check in extended services
            {
                for (int i = 0; i < numExtendedServices; i++)
                {
                    if (extendedServices[i] == serviceId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override void AddService(uint serviceId)
        {
            if (serviceId < 128)
            {
                // Add to base services
                SetPrivilege(serviceId);
            }
            else
            {
                // Add to extended services
                if (numExtendedServices < 4)
                {
                    extendedServices[numExtendedServices++] = serviceId;
                }
            }
        }

        public override void RemoveService(uint serviceId)
        {
            // Remove from base services
            if (serviceId < 128)
            {
                ClearPrivilege(serviceId);
            }
            // Remove from extended services
            {
                bool found = false;
                for (int i = 0; i < numExtendedServices; i++)
                {
                    if (found)
                    {
                        // Shift the service down and clear the current one
                        extendedServices[i - 1] = extendedServices[i];
                        extendedServices[i] = 0;
                    }
                    else if (extendedServices[i] == serviceId)
                    {
                        found = true;
                        // We need to clear it here in case it's the last service
                        extendedServices[i] = 0;
                    }
                }

                if (found)
                {
                    numExtendedServices--;
                }
            }
        }

        public override void RemoveServiceAt(uint index)
        {
            RemoveService(extendedServices[index]);
        }

        /// <summary>
        /// Create an empty Xenon2XkdcAuthData structure
        /// </summary>
        public Xenon2XkdcAuthData() { }

        /// <summary>
        /// Create an Xenon2XkdcAuthData structure and populate it from 
        /// the provided ASN data
        /// </summary>
        /// <param name="cdts">The ASN data to create the structure from</param>
        public Xenon2XkdcAuthData(Kerberos.CommonTypeDataSequence ctds) : base(ctds) { }

        public override void ReadFrom(BinaryReader reader)
        {
            base.ReadFrom(reader);

            // Let's check a few things.
            if (AuthDataVersion != 0x04)
            {
                Global.RO.Warn("Attempting to read Xenon2AuthData from authdata version 0x{0:X}", AuthDataVersion);
            }

            if (AuthDataSize != 256)
            {
                Global.RO.Warn("Xenon2AuthData structure not expected size.  Expected: {0}, Got: {1}", 256, AuthDataSize);
            }

            this.AuthDataFlags = reader.ReadUInt32();
            this.XboxID = reader.ReadUInt64();
            this.ConsoleTrustFactor = reader.ReadSingle();
            this.TitleID = reader.ReadUInt32();
            this.TitleVersion = reader.ReadUInt32();
            this.TitleRegion = reader.ReadUInt32();
            this.ConsoleRegion = reader.ReadUInt32();
            this.MediaId = reader.ReadUInt32();
            this.LanguageId = reader.ReadUInt16();

            this.numExtendedServices = reader.ReadUInt16();
            this.extendedServices = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                this.extendedServices[i] = reader.ReadUInt32();
            }

            this.users = new Xuid[4];
            for (int i = 0; i < 4; i++)
            {
                this.users[i] = new Xuid(reader.ReadUInt64(), reader.ReadUInt32());
            }

            this.userTrustFactor = new float[4];
            for (int i = 0; i < 4; i++)
            {
                this.userTrustFactor[i] = reader.ReadSingle();
            }

            this.baseServices = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                this.baseServices[i] = reader.ReadUInt32();
            }

            this.machinePrivileges = new uint[1];
            for (int i = 0; i < 1; i++)
            {
                this.machinePrivileges[i] = reader.ReadUInt32();
            }

            this.userPrivileges = new uint[4][]; // 3 uints for each user
            for (int i = 0; i < 4; i++)
            {
                this.userPrivileges[i] = new uint[3];
                for (int j = 0; j < 3; j++)
                {
                    this.userPrivileges[i][j] = reader.ReadUInt32();
                }
            }

            this.altTitleID = new uint[4];
            for (int i = 0; i < 4; i++)
            {
                this.altTitleID[i] = reader.ReadUInt32();
            }

            this.flowToken = reader.ReadUInt64();
            this.reserved = reader.ReadBytes(16);
            this.Key = reader.ReadBytes(16);
        }

        /// <summary> Loads all fields from auth data bytes. </summary>
        public static Xenon2XkdcAuthData Create(Kerberos.CommonTypeDataSequence genericAD)
        {
            return new Xenon2XkdcAuthData(genericAD);
        }

        public override string ToString()
        {
            StringBuilder s = new StringBuilder();
            s.AppendFormat("Xenon2AuthData - ASN Type {0}:\n", Type);
            s.AppendFormat("XkdcAD ServerSignature: 0x{0}\n", ServerTestFramework.Utilities.Hexer.tohex(ServerSignature));
            s.AppendFormat("XkdcAD AuthDataVersion: {0}\n", AuthDataVersion);
            s.AppendFormat("XkdcAD AuthDataSize: {0}\n", AuthDataSize);
            s.AppendFormat("XkdcAD ClientVersion: {0}.{1}.{2}.{3}\n", ClientMajorVersion, ClientMinorVersion, ClientBuildNumber, ClientQFENumber);
            s.AppendFormat("XkdcAD AuthDataFlags: 0x{0}\n", ServerTestFramework.Utilities.Hexer.tohex(AuthDataFlags));
            s.AppendFormat("XkdcAD XboxID: 0x{0}\n", ServerTestFramework.Utilities.Hexer.tohex(XboxID));
            s.AppendFormat("XkdcAD ConsoleTrustFactor: {0}\n", ConsoleTrustFactor);
            s.AppendFormat("XkdcAD TitleID: 0x{0}\n", ServerTestFramework.Utilities.Hexer.tohex(TitleID));
            s.AppendFormat("XkdcAD TitleVersion: {0}\n", TitleVersion);
            s.AppendFormat("XkdcAD TitleRegion: {0}\n", TitleRegion);
            s.AppendFormat("XkdcAD ConsoleRegion: {0}\n", ConsoleRegion);
            s.AppendFormat("XkdcAD MediaID: {0}\n", MediaId);
            s.AppendFormat("XkdcAD LanguageID: {0}\n", LanguageId);

            s.AppendFormat("XkdcAD NumExtendedServices: {0}\n", numExtendedServices);
            s.AppendFormat("XkdcAD ExtendedServices: {0}\n", ValuesToList(extendedServices, "0x", ServerTestFramework.Utilities.Hexer.tohex));
            s.AppendFormat("XkdcAD Users: {0}\n", ValuesToList(users));
            s.AppendFormat("XkdcAD UserTrustFactor: {0}\n", ValuesToList(userTrustFactor));

            s.AppendFormat("XkdcAD BaseServices: {0}\n", ValuesToList(baseServices, "0x", ServerTestFramework.Utilities.Hexer.tohex));
            s.AppendFormat("XkdcAD MachinePrivileges: {0}\n", ValuesToList(machinePrivileges, "0x", ServerTestFramework.Utilities.Hexer.tohex));
            uint[] userpriv = new uint[3];
            for (int i = 0; i < users.Length; i++)
            {
                if (users[i].UserID != 0)
                {
                    userpriv = new uint[] { userPrivileges[i][0], userPrivileges[i][1], userPrivileges[i][2] };
                    s.AppendFormat("XkdcAD UserPrivileges[{0}]: {1}\n", i, ValuesToList(userpriv, "0x", ServerTestFramework.Utilities.Hexer.tohex));
                }
            }

            s.AppendFormat("XkdcAD AltTitleID: {0}\n", ValuesToList(altTitleID, "0x", ServerTestFramework.Utilities.Hexer.tohex));
            s.AppendFormat("XkdcAD FlowToken: 0x{0}\n", ServerTestFramework.Utilities.Hexer.tohex(FlowToken));
            s.AppendFormat("XkdcAD Key: 0x{0}\n", ServerTestFramework.Utilities.Hexer.tohex(Key));

            return s.ToString();
        }
    }
}
