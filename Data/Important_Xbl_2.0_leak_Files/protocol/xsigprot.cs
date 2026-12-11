/*==========================================================================
 *
 *  XSigProt.cs -- This module defines the wire protocol for Signature server
 *
 *
 *  Copyright (C) Microsoft Corporation.  All Rights Reserved.
 *
 ***************************************************************************/

using System;
using System.IO;
using System.Xml.Serialization;

using xonline.common.service;
namespace xonline.common.protocol
{
    public class XSigAuthData : WireData
    {
        public uint        _titleID;
        public uint        _titleVersion;
        public ulong       _XboxID;
        public ulong       _userID1;
        public ulong       _userID2;
        public ulong       _userID3;
        public ulong      _userID4;
        static public int GetSizeInBytes()
        {
            return 48;
        }
    };

    // ------------------------------------------
    //      SignOnBehalf request
    // ------------------------------------------
    public class XSigSignOnBehalfRequest : XRLObject2
    {
        public const int XONLINE_XSIG_DIGEST_SIZE=20;
        public uint        _serviceId;

        [WireInfo(ArraySize=XONLINE_XSIG_DIGEST_SIZE)]
        public byte[]  _digest;

        public XSigAuthData  _authData;

        static public int GetSizeInBytes()
        {
            return 4+XSigAuthData.GetSizeInBytes()+XSigSignOnBehalfRequest.XONLINE_XSIG_DIGEST_SIZE;
        }

        public virtual new string ToString()
        {
            string szSigData = _serviceId.ToString("X8") + "|"
                +(ByteConvert.ToString(_digest))+ "|"
                + _authData._titleID.ToString("X8") + "|"
                + _authData._titleVersion.ToString("X8") + "|"
                + _authData._XboxID.ToString("X16") + "|"
                + _authData._userID1.ToString("X16") + "|"
                + _authData._userID2.ToString("X16") + "|"
                + _authData._userID3.ToString("X16") + "|"
                + _authData._userID4.ToString("X16");

            return szSigData;
        }

        public override string Xrl
        {
            get { return "/xsig/SignOnBehalf.ashx"; }
        }
    }

    // ------------------------------------------
    //      GetSigningKey request
    // ------------------------------------------
    //
    // None: This request type takes no input data.


    public class XSigSignature : XRLObject2
    {
        public const int XONLINE_XSIG_RESERVED_SIZE = 16;
        public const int XONLINE_XSIG_SIGNATURE_KEY_SIZE = 20;
        public const short XONLINE_XSIG_SIGNATURE_VERSION = 1;

        public short       _signatureVersion = XONLINE_XSIG_SIGNATURE_VERSION;
        public short       _keyVersion;
        public uint        _serviceId = 0;
        public long        _timeStamp ;
        public XSigAuthData       _authData;
        [WireInfo(ArraySize=XONLINE_XSIG_RESERVED_SIZE)]
        public byte[]  _reserved;
        [WireInfo(ArraySize=XONLINE_XSIG_SIGNATURE_KEY_SIZE)]
        public byte[]  _signature;

        [WireInfo(Serialize=false)]
        public ulong _liNonce = 0;

        static public int GetSizeInBytes()
        {
            return 16 + XSigAuthData.GetSizeInBytes() + XONLINE_XSIG_RESERVED_SIZE + XONLINE_XSIG_SIGNATURE_KEY_SIZE;
        }

        // NOTE: Since WireData overloads operator byte[], casting this object to a byte[] will allow you to
        // get the signature for use as a binary array.

        public virtual new string ToString()
        {
            string szSigData;

            if ( this._signature == null )
            {
                szSigData = this._signatureVersion.ToString("X4")   + "|" +
                    ((int)   this._keyVersion).ToString("X4")       + "|" +
                    ((uint) this._serviceId).ToString("X8")         + "|" +
                    (this._timeStamp).ToString("X16")               + "|" +
                    (this._liNonce).ToString("X16")                 + "|" +
                    ((int)   this._authData._titleID).ToString("X8")          + "|" +
                    ((int)   this._authData._titleVersion).ToString("X8")     + "|" +
                    ((ulong) this._authData._XboxID).ToString("X16")          + "|" +
                    ((ulong) this._authData._userID1).ToString("X16")         + "|" +
                    ((ulong) this._authData._userID2).ToString("X16")         + "|" +
                    ((ulong) this._authData._userID3).ToString("X16")         + "|" +
                    ((ulong) this._authData._userID4).ToString("X16")         + "|" +
                    "null";
            }
            else
            {
                szSigData = this._signatureVersion.ToString("X4")   + "|" +
                    ((int)   this._keyVersion).ToString("X4")       + "|" +
                    ((uint) this._serviceId).ToString("X8")         + "|" +
                    (this._timeStamp).ToString("X16")               + "|" +
                    (this._liNonce).ToString("X16")                 + "|" +
                    ((int)   this._authData._titleID).ToString("X8")          + "|" +
                    ((int)   this._authData._titleVersion).ToString("X8")     + "|" +
                    ((ulong) this._authData._XboxID).ToString("X16")          + "|" +
                    ((ulong) this._authData._userID1).ToString("X16")         + "|" +
                    ((ulong) this._authData._userID2).ToString("X16")         + "|" +
                    ((ulong) this._authData._userID3).ToString("X16")         + "|" +
                    ((ulong) this._authData._userID4).ToString("X16")         + "|" +
                    (ByteConvert.ToString(this._signature));
            }

            return szSigData;
        }

    };

    // ------------------------------------------
    //      SignOnBehalf response
    // ------------------------------------------
    public class XSigSignOnBehalfResponse : XRLObject2
    {
        public uint          _hresult;
        public XSigSignature _signature;
    }

    // ------------------------------------------
    //      XSigVerifySignatureRequest request
    // ------------------------------------------
    public class XSigVerifySignatureRequest : XRLObject2
    {
        [WireInfo(ArraySize=XSigSignOnBehalfRequest.XONLINE_XSIG_DIGEST_SIZE)]
        public byte[]  _digest;
        public XSigSignature  _signature;

        static public int GetSizeInBytes()
        {
            return XSigSignature.GetSizeInBytes()+XSigSignOnBehalfRequest.XONLINE_XSIG_DIGEST_SIZE;
        }

        public override string Xrl
        {
            get { return "/xsig/VerifySignature.ashx"; }
        }
    }

    // ------------------------------------------
    //      XSigVerifySignatureResponse
    // ------------------------------------------
    public class XSigVerifySignatureResponse : XRLObject2
    {
         public uint      _hresult;
    }

    // ------------------------------------------
    //      CheckRevocation
    // ------------------------------------------

    public class ContentTuple : WireData
    {
        public uint TitleId;
        public uint TitleVersion;
        public ulong ConsolePuid;

        [WireInfo(ArraySize=5)]
        public byte[] ConsoleId = new byte[5];

        [WireInfo(ArraySize=4)]
        public ulong[] UserPuid = new ulong[4];

        [WireInfo(ArraySize=20)]
        public byte[] Digest = new byte[20];

        public override WireData ReadStream(BinaryReader reader)
        {
            TitleId = reader.ReadUInt32();
            TitleVersion = reader.ReadUInt32();
            ConsolePuid = reader.ReadUInt64();

            ConsoleId = reader.ReadBytes(5);
            if (ConsoleId.Length != 5)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.COMMON_CODE_177, "failed to read 5 bytes for ConsoleID!");
            }


            for (int i = 0; i < UserPuid.Length; i++)
                UserPuid[i] = reader.ReadUInt64();

            Digest = reader.ReadBytes(20);
            if (Digest.Length != 20)
            {
                throw new XRLException(HResult.XONLINE_E_END_OF_STREAM, XEvent.Id.COMMON_CODE_178, "failed to read 20 bytes for Digest!");
            }

            return this;
        }

    }

    public class CheckRevocationRequest : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_SIG_MAX_CONTENT_TUPLES)]
        public uint NumContentTuples = 0;

        [WireInfo(SizeParam="NumContentTuples")]
        public ContentTuple[] Tuples = new ContentTuple[0];

        public override string Xrl
        {
            get { return "/xsig/CheckRevocation.ashx"; }
        }

        public override WireData ReadStream(BinaryReader reader)
        {
            NumContentTuples = reader.ReadUInt32();
            if (NumContentTuples > XOn.XONLINE_SIG_MAX_CONTENT_TUPLES)
            {
                throw new XRLException(HResult.E_INVALIDARG, XEvent.Id.COMMON_CODE_179, "Rquest contained too many Content Tuples!");
            }

            Tuples = new ContentTuple[NumContentTuples];
            for (int i = 0; i < NumContentTuples; i++)
            {
                Tuples[i] = new ContentTuple();
                Tuples[i].ReadStream(reader);
            }

            return this;
        }

    }

    public class CheckRevocationResponse : XRLObject2
    {
        [WireInfo(Max=XOn.XONLINE_SIG_MAX_CONTENT_TUPLES)]
        public uint NumHrs = 0;

        [WireInfo(SizeParam="NumHrs")]
        public uint[] Hrs = new uint[0];

        public override void WriteStream(BinaryWriter writer)
        {
            writer.Write(Hrs.Length);
            for (int i = 0; i < Hrs.Length; i++)
            {
                writer.Write(Hrs[i]);
            }
        }
    }


    public class XmstvCreateCertificateRequest : XRLObject2
    {
        const int RSAPUB_2048_SIZE = 272;
        public const int SHA1_DIGEST_SIZE = 20;

        public uint Flags;

        [WireInfo(ArraySize=RSAPUB_2048_SIZE)]
        public byte[] AvPubKey;

        [WireInfo(ArraySize=RSAPUB_2048_SIZE)]
        public byte[] NonAvPubKey;

        public ulong KeyNonce;

        [WireInfo(ArraySize=SHA1_DIGEST_SIZE)]
        public byte[] KeyedHash;

        public override string Xrl
        {
            get
            {
                return "/xsig/XmstvCreateCertificate.ashx";
            }
        }
    }


    public class XmstvCreateCertificateResponse : XRLObject2
    {
        public const int MAX_CERT_SIZE = 1500;

        [WireInfo(Min=1, Max=MAX_CERT_SIZE)]
        public ushort AvCertificateSize;

        [WireInfo(SizeParam="AvCertificateSize")]
        public byte[] AvCertificate;

        [WireInfo(Min=1, Max=MAX_CERT_SIZE)]
        public ushort AvSerializedCertificateSize;

        [WireInfo(SizeParam="AvSerializedCertificateSize")]
        public byte[] AvSerializedCertificate;

        [WireInfo(Min=1, Max=MAX_CERT_SIZE)]
        public ushort NonAvCertificateSize;

        [WireInfo(SizeParam="NonAvCertificateSize")]
        public byte[] NonAvCertificate;

        [WireInfo(Min=1, Max=MAX_CERT_SIZE)]
        public ushort NonAvSerializedCertificateSize;

        [WireInfo(SizeParam="NonAvSerializedCertificateSize")]
        public byte[] NonAvSerializedCertificate;
    }


    public class CreateCertificateRequest : XRLObject2
    {
        public const int MAX_APPID_LEN = 64;
        public const int RSAPUB_2048_SIZE = 272;

        [WireInfo(Min = 1, Max = MAX_APPID_LEN)]
        public ushort appIdLen;

        [WireInfo(SizeParam = "appIdLen")]
        public string appId;

        public ulong userPuid;

        [WireInfo(ArraySize = RSAPUB_2048_SIZE)]
        public byte[] PubKey;

        public override string Xrl
        {
            get
            {
                return "/xsig/CreateCertificate.ashx";
            }
        }
    }


    public class CreateCertificateResponse : XRLObject2
    {
        public const int MAX_CERT_SIZE = 1500;

        [WireInfo(Min = 1, Max = MAX_CERT_SIZE)]
        public ushort CertificateSize;

        [WireInfo(SizeParam = "CertificateSize")]
        public byte[] Certificate;

        [WireInfo(Min = 1, Max = MAX_CERT_SIZE)]
        public ushort SerializedCertificateSize;

        [WireInfo(SizeParam = "SerializedCertificateSize")]
        public byte[] SerializedCertificate;
    }

    public class CreateCertificate2Request : XRLObject2
    {
        public const int MAX_APPID_LEN = 64;
        public const int XE_CONSOLE_CERTIFICATE_SIZE = 424;
        public const int CONSOLE_CERTIFICATE_SIGNATURE_SIZE = 256;

        [WireInfo(Min = 1, Max = MAX_APPID_LEN)]
        public ushort appIdLen;

        [WireInfo(SizeParam = "appIdLen")]
        public string appId;

        [WireInfo(ArraySize = XE_CONSOLE_CERTIFICATE_SIZE - CONSOLE_CERTIFICATE_SIGNATURE_SIZE)]
        public byte[] ConsoleCertificate;

        [WireInfo(ArraySize = CONSOLE_CERTIFICATE_SIGNATURE_SIZE)]
        public byte[] Signature;

        public override string Xrl
        {
            get
            {
                return "/xsig/CreateCertificate2.ashx";
            }
        }
    }

    public class XEConsoleCertificate : WireData
    {
        public const int XE_CONSOLE_CERTIFICATE_SIZE = 424;
        public const int CONSOLE_ID_SIZE = 5;
        public const int CONSOLE_CERT_PART_NUMBER_SIZE = 11;
        public const int CONSOLE_CERTIFICATE_RESERVED_SIZE = 4;
        public const int CONSOLE_PUBLIC_KEY_EXPONENT_SIZE = 4;
        public const int CONSOLE_PUBLIC_KEY_MODULUS_SIZE = 128;
        public const int CONSOLE_CERTIFICATE_SIGNATURE_SIZE = 256;

        [WireInfo(Min = 1, Max = XE_CONSOLE_CERTIFICATE_SIZE)]
        public ushort CertSize;             // Size of this structure (424);

        [WireInfo(ArraySize = CONSOLE_ID_SIZE)]
        public byte[] ConsoleId;            // Uniquely ids console

        [WireInfo(ArraySize = CONSOLE_CERT_PART_NUMBER_SIZE)]
        public byte[] ConsolePartNumber;    // Identifies mfg part number

        [WireInfo(ArraySize = CONSOLE_CERTIFICATE_RESERVED_SIZE)]
        public byte[] Reserved;             // Reserved for future use

        public ushort Privileges;           // Privileges for SG

        public uint ConsoleType;            // States whether console is a retail or dev/test kit

        public ulong ManufacturingDate;     // Date of mfg for console

        [WireInfo(ArraySize = CONSOLE_PUBLIC_KEY_EXPONENT_SIZE + CONSOLE_PUBLIC_KEY_MODULUS_SIZE)]
        public byte[] ConsolePublicKey;     // Console's Public Key

        [WireInfo(ArraySize = CONSOLE_CERTIFICATE_SIGNATURE_SIZE)]
        public byte[] Signature;      // RsaSign(MasterKey.Private, CertSize thru ConsolePublicKey)

    }

    public class CreateCertificate2Response : XRLObject2
    {
        public const int MAX_CERT_SIZE = 1500;

        [WireInfo(Min = 1, Max = MAX_CERT_SIZE)]
        public ushort CertificateSize;

        [WireInfo(SizeParam = "CertificateSize")]
        public byte[] Certificate;

        [WireInfo(Min = 1, Max = MAX_CERT_SIZE)]
        public ushort SerializedCertificateSize;

        [WireInfo(SizeParam = "SerializedCertificateSize")]
        public byte[] SerializedCertificate;
    }

    public interface ILicenseApiResponse
    {
        MediaInstanceIdOfferIdPair IdPair { get; set; }
        HResult Hr { get; set; }
    }

    public class MediaInstanceIdOfferIdPair : WireData
    {
        public Guid miid;
        public Guid oid;
    }

    public class MediaLicense : WireData, ILicenseApiResponse
    {
        public MediaInstanceIdOfferIdPair idPair;

        public ushort licenseType;

        public const int LICENSE_BLOCK_MAX_COUNT = 13;

        [XmlIgnoreAttribute]
        [WireInfo(Max=LICENSE_BLOCK_MAX_COUNT)]
        public ushort licenseBlockCount;

        [XmlIgnoreAttribute]
        [WireInfo(SizeParam="licenseBlockCount")]
        public XeGenericBlock[] licenseBlocks;

        [WireInfo(Serialize=false)]
        public byte[] license;

        public HResult hr;

        [XmlIgnoreAttribute]
        public MediaInstanceIdOfferIdPair IdPair { get { return idPair; } set { idPair = value; } }
        [XmlIgnoreAttribute]
        public HResult Hr { get { return hr; } set { hr = value; } }
    }

    public class AcquireMediaLicensesRequest : XRLObject2
    {
        [WireInfo(Min=1)]
        public ushort idPairsLength;

        [WireInfo(SizeParam="idPairsLength")]
        public MediaInstanceIdOfferIdPair[] idPairs;

        public ulong userPuid;

        public const int CLIENT_INFO_BLOCK_MAX_COUNT = 13;

        [WireInfo(Min=1, Max=CLIENT_INFO_BLOCK_MAX_COUNT)]
        public ushort clientInfoBlockCount;

        [WireInfo(SizeParam="clientInfoBlockCount")]
        public XeGenericBlock[] clientInfoBlocks;

        public override string Xrl { get { return "/xsig/AcquireMediaLicenses.ashx"; } }
    }

    public class AcquireMediaLicensesResponse : XRLObject2
    {
        [WireInfo(Min=1)]
        public ushort mediaLicensesLength;

        [WireInfo(SizeParam="mediaLicensesLength")]
        public MediaLicense[] mediaLicenses;
    }


    public class Acknowledgement : WireData, ILicenseApiResponse
    {
        public MediaInstanceIdOfferIdPair idPair;

        public HResult hr;

        [XmlIgnoreAttribute]
        public MediaInstanceIdOfferIdPair IdPair { get { return idPair; } set { idPair = value; } }
        [XmlIgnoreAttribute]
        public HResult Hr { get { return hr; } set { hr = value; } }
    }

    public class AcknowledgeLicensesDeliveryRequest : XRLObject2
    {
        public ulong userPuid;

        [WireInfo(Min=1)]
        public ushort idPairsLength;

        [WireInfo(SizeParam="idPairsLength")]
        public MediaInstanceIdOfferIdPair[] idPairs;

        public override string Xrl { get { return "/xsig/AcknowledgeLicensesDelivery.ashx"; } }
    }

    public class AcknowledgeLicensesDeliveryResponse : XRLObject2
    {
        [WireInfo(Min=1)]
        public ushort acknowledgementsLength;

        [WireInfo(SizeParam="acknowledgementsLength")]
        public Acknowledgement[] acknowledgements;
    }


    public class RefreshGameLicenseRequest : XRLObject2
    {
        public UInt64 userId;

        public UInt64 machineId;

        [WireInfo(Min=1, Max=XOn.XONLINE_CONTENT_LICENSE_MAX_LEN)]
        public UInt16 licenseLength;

        [WireInfo(SizeParam="licenseLength")]
        public byte[] license;

        public override string Xrl { get { return "/xsig/RefreshGameLicense.ashx"; } }
    }

    public class RefreshGameLicenseResponse : XRLObject2
    {
        [WireInfo(Min=1, Max=XOn.XONLINE_CONTENT_LICENSE_MAX_LEN)]
        public UInt16 licenseLength;

        [WireInfo(SizeParam="licenseLength")]
        public byte[] license;
    }

    public enum UpdateTransferStateEnum
    {
        Start,
        Complete,
        Cancel
    }

    public class UpdateLicenseTransferStateRequest : XRLObject2
    {
        public UpdateTransferStateEnum command;

        public UInt64 userPuid;

        public override string Xrl { get { return "/xsig/UpdateLicenseTransferState.ashx"; } }
    }

    public enum LicenseTransferStatusEnum
    {
        LicenseTransferTimeout = -2,
        MultipleSignInDetected = -1,

        NotStarted = 0,
        PendingConsoleSignIn = 1,
        PendingUserConfirmation = 2,
        Completed = 3
    }

    public class GetLicenseTransferStateRequest : XRLObject2
    {
        public UInt64 userPuid;

        public override string Xrl { get { return "/xsig/GetLicenseTransferState.ashx"; } }
    }

    public class ConsoleLicenseCount : WireData
    {
        public UInt32 licenseCount;

        public UInt16 consoleIdLength;

        [WireInfo(SizeParam = "consoleIdLength")]
        public string consoleId;
    }

    public class GetLicenseTransferStateResponse : XRLObject2
    {
        public const int XONLINE_CONSOLEID_LENGTH   = 16;
        public const int XONLINE_CONSOLE_ARRAY_SIZE = 100;

        public LicenseTransferStatusEnum currentStatus = LicenseTransferStatusEnum.NotStarted;

        public Boolean restartAllowed = true;

        public DateTime lastUpdated = WireData.MinDateTimeValue;

        [WireInfo(Max = XONLINE_CONSOLEID_LENGTH)]
        public UInt16 consoleIdLength;

        [WireInfo(SizeParam = "consoleIdLength")]
        public string consoleId;

        [WireInfo(Max = XONLINE_CONSOLE_ARRAY_SIZE)]
        public UInt16 sourceConsolesLength;

        [WireInfo(SizeParam = "sourceConsolesLength")]
        public ConsoleLicenseCount[] sourceConsoles;

        public UInt16 sourceVideoConsolesLength;

        [WireInfo(SizeParam = "sourceVideoConsolesLength")]
        public ConsoleLicenseCount[] sourceVideoConsoles;

        [WireInfo(MinSchemaVersion = "7.0")]
        public DateTime nextAvailableTransfer = WireData.MinDateTimeValue;

    }


    public sealed class GetSignedHeaderRequest : XRLObject2
    {
        public const int XONLINE_HEADER_HASH_SIZE = 20;

        public const uint ONLY_LEGAL_FILE_TYPE = 0x52475459;

        public UInt32 fileSize;

        public UInt32 fileType;

        [WireInfo(ArraySize = XONLINE_HEADER_HASH_SIZE)]
        public byte[] fileHash;

        public override string Xrl { get { return "/xsig/GetSignedHeader.ashx"; } }
    }

    public sealed class GetSignedHeaderResponse : XRLObject2
    {
        public UInt32 headerSize;

        [WireInfo(SizeParam = "headerSize", LimitString = true)]
        public byte[] header;
    }

    public sealed class ValidateCertificateRequest : XRLObject2
    {
        // Everyone loves powers of 2.
        public const int MAX_CERT_SIZE = 32768;

        [WireInfo(Min = 1, Max = MAX_CERT_SIZE)]
        public ushort certificateSize;

        [WireInfo(SizeParam = "certificateSize")]
        public byte[] certificate;

        public override string Xrl
        {
            get
            {
                return "/xsig/ValidateCertificate.ashx";
            }
        }
    }

    public sealed class ValidateCertificateResponse : XRLObject2
    {
        public HResult  hr;
        public DateTime validUntil;
    }

    public class CreatePlayReadyCertificateRequest : XRLObject2
    {
        public const int PUBLIC_SIGNING_KEY_LEN = 64;
        public const int PUBLIC_ENCRYPTION_KEY_LEN = 64;

        [WireInfo(Min=0, Max=0)]
        public uint flags;

        [WireInfo(ArraySize=PUBLIC_SIGNING_KEY_LEN)]
        public byte[] publicSigningKey;

        [WireInfo(ArraySize=PUBLIC_ENCRYPTION_KEY_LEN)]
        public byte[] publicEncryptionKey;

        public override string Xrl { get { return "/xsig/CreatePlayReadyCertificate.ashx"; } }
    }

    public class CreatePlayReadyCertificateResponse : XRLObject2
    {
        public const int CERTIFICATE_BLOCK_MAX_COUNT = 3;

        [WireInfo(Min=1, Max=CERTIFICATE_BLOCK_MAX_COUNT)]
        public ushort certBlockCount;

        [WireInfo(SizeParam="certBlockCount")]
        public XeGenericBlock[] certBlocks;
    }
}
