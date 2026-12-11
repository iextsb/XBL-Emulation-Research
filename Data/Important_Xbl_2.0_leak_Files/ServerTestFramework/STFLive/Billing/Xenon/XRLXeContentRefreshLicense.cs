using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing.License
{
    public class ContentLicense : WireData
    {
        public const int LiveSignatureLen = 256;
        public const int ReservedLen = 296;
        public const int LicenseesLen = 16;
        public const UInt64 UnrestrictedLicensee = 0xFFFFFFFFFFFFFFFF;
        public const UInt32 LicenseFlagRequireOnline = 0x1;
        public const UInt32 LicenseTypeLive = 0x4c495645;

        public ContentLicenseSignature signature;
        public ContentLicenseBody body;

        public ContentLicensee this[UInt64 licenseeId]
        {
            get
            {
                foreach(var licensee in this.body.licensees)
                {
                    if(licensee.licenseeId == licenseeId)
                    {
                        return licensee;
                    }
                }

                return null;
            }
        }

        public static UInt32 RevertByteOrder(UInt32 x)
        {
            return
                 (((x) & 0x000000FF) << 24) |
                 (((x) & 0x0000FF00) << 8) |
                 (((x) & 0x00FF0000) >> 8) |
                 (((x) & 0xFF000000) >> 24);
        }

        public static UInt64 RevertByteOrder(UInt64 x)
        {
            return
                ((UInt64)RevertByteOrder((UInt32)(x >> 32))) |
                (((UInt64)RevertByteOrder((UInt32)(x & 0xFFFFFFFF))) << 32);
        }

        public ContentLicense()
        {
            this.signature = new ContentLicenseSignature(false);
            this.body = new ContentLicenseBody();
        }

        public ContentLicense(bool validSig)
        {
            this.signature = new ContentLicenseSignature(validSig);
            this.body = new ContentLicenseBody();
        }

        public void RevertLicenseesByteOrder()
        {
            this.body.RevertLicenseesByteOrder();
        }

        public void VerifyLicensee(UInt64 licenseeId, Int32? licenseBits, Int32? licenseFlags)
        {
            ContentLicensee licensee = this[licenseeId];
            if (licensee == null)
            {
                throw new UnexpectedTestResultException(
                    String.Format("Unable to find expected Licensee 0x{0:X16}", licenseeId));
            }

            if (licenseBits.HasValue)
            {
                ServerTestFramework.Utilities.ValueCheck.Test("LicenseBits", licenseBits, licensee.licenseBits);
            }

            if (licenseFlags.HasValue)
            {
                ServerTestFramework.Utilities.ValueCheck.Test("LicenseFlags", licenseFlags, licensee.licenseFlags);
            }
        }

        public byte[] ToArray()
        {
            MemoryStream ms = new MemoryStream((int)XOn.XONLINE_CONTENT_LICENSE_MAX_LEN);
            this.WriteStream(ms);
            return ms.ToArray();
        }

        public override string ToString()
        {
            return this.body.ToString();
        }
    }

    public class ContentLicenseSignature : WireData
    {
        public UInt32 signatureType;

        [WireInfo(ArraySize = ContentLicense.LiveSignatureLen)]
        public byte[] signature;

        [WireInfo(ArraySize = ContentLicense.ReservedLen)]
        public byte[] reserved;

        public ContentLicenseSignature()
        {
            this.signatureType = 0; // invalid signature, for now only LicenseTypeLive is supported
            this.signature = new byte[ContentLicense.LiveSignatureLen];
            this.reserved = new byte[ContentLicense.ReservedLen];
        }

        public ContentLicenseSignature(bool validSig)
        {
            if (validSig)
                this.signatureType = ContentLicense.RevertByteOrder(ContentLicense.LicenseTypeLive);
            else
                this.signatureType = 0; // invalid signature, for now only LicenseTypeLive is supported
            this.signature = new byte[ContentLicense.LiveSignatureLen];
            this.reserved = new byte[ContentLicense.ReservedLen];
        }
    }

    public class ContentLicenseBody : WireData
    {
        [WireInfo(ArraySize = ContentLicense.LicenseesLen)]
        public ContentLicensee[] licensees;

        [WireInfo(ArraySize = (int)XOn.XONLINE_CONTENT_ID_LEN)]
        public byte[] ContentId;

        public UInt32 SizeOfHeaders;

        public ContentLicenseBody()
        {
            this.licensees = new ContentLicensee[ContentLicense.LicenseesLen];
            for (int i = 0; i < this.licensees.Length; i++)
                this.licensees[i] = new ContentLicensee();

            this.ContentId = new byte[20];
            this.SizeOfHeaders = 123; // any value
        }

        public byte[] ToArray()
        {
            MemoryStream ms = new MemoryStream((int)XOn.XONLINE_CONTENT_LICENSE_MAX_LEN);
            this.WriteStream(ms);
            return ms.ToArray();
        }

        public int GetUsedLicenseeCount()
        {
            for (int i = 0; i < this.licensees.Length; i++)
            {
                if (this.licensees[i].licenseeId == 0)
                    return i;
            }
            return this.licensees.Length;
        }

        public void RevertLicenseesByteOrder()
        {
            for (int i = 0; i < licensees.Length; i++)
            {
                licensees[i].licenseeId = ContentLicense.RevertByteOrder(licensees[i].licenseeId);
                licensees[i].licenseBits = ContentLicense.RevertByteOrder(licensees[i].licenseBits);
                licensees[i].licenseFlags = ContentLicense.RevertByteOrder(licensees[i].licenseFlags);
            }
        }

        public override string ToString()
        {
            return String.Format("ContentId: {0}, Licensees: {1}", ServerTestFramework.Utilities.Hexer.tohex(this.ContentId), GetUsedLicenseeCount());
        }
    }

    public class ContentLicensee : WireData
    {
        public UInt64 licenseeId;   // user id, machine id or unrestricted
        public UInt32 licenseBits;  // should be ORed, could mean different offers for the same content package
        public UInt32 licenseFlags; // used by user id only, it is always LicenseFlagRequireOnline. Machine id and Unrestricted are always 0.

        public bool Compare(ContentLicensee other)
        {
            if (this.licenseeId == other.licenseeId && this.licenseFlags == other.licenseFlags && this.licenseBits == other.licenseBits)
                return true;
            else
                return false;
        }

        public override string ToString()
        {
            return String.Format("0x{0:X16} - Bits: 0x{1:X8}, Flags: 0x{2:X8}", licenseeId, licenseBits, licenseFlags);
        }
    }
}

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeContentRefreshLicense : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public UInt64 UserId;
        [XRLPayloadFld(IsMPuid=true)]
        public UInt64 MachineId;
        public UInt16 LicenseLength;
        [WireInfo(SizeParam="LicenseLength")]
        public byte[] License;

        public XRLXeContentRefreshLicense()
        {
            this.MachineId = XbosUser.DefaultMachinePuid;
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeContentRefreshLicense.ashx";
        }

        public bool Execute(out XRLXeContentRefreshLicenseResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeContentRefreshLicenseResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeContentRefreshLicenseResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeContentRefreshLicenseResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeContentRefreshLicenseResponse : XRLPayload
    {
        public UInt16 LicenseLength;
        [WireInfo(SizeParam="LicenseLength")]
        public byte[] License;
    }
}