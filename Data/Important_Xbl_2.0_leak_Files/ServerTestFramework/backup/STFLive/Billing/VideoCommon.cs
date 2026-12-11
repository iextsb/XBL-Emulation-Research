using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.Billing
{
    public enum XboxUserType
    {
        Xbox1,
        XboxCom,
        XenonSilver,
        XenonGold,
        Argo,
        None
    }

    public enum XboxMachineType
    {
        Xbox,
        Xbox360,
        SameAsUser,
        None
    }

    public class VideoChallenge
    {
        const int maxBlockLength = 3000;
        string challenge = null;

        public VideoChallenge(string challenge)
        {
            this.challenge = challenge;
        }

        public static implicit operator XRLXeWmdrmChallengeBlock[](VideoChallenge c)
        {
            return c.ToChallengeBlocks();
        } 

        public XRLXeWmdrmChallengeBlock[] ToChallengeBlocks()
        {
            if(String.IsNullOrEmpty(this.challenge)) throw new ArgumentException("cannot be null or empty","challenge");

            List<XRLXeWmdrmChallengeBlock> result = new List<XRLXeWmdrmChallengeBlock>();
            byte[] challengeBytes = Encoding.Unicode.GetBytes(this.challenge);

            int index  = 0;
            while(challengeBytes.Length > index)
            {
                XRLXeWmdrmChallengeBlock block = new XRLXeWmdrmChallengeBlock();
                block.challengeBlockLength = (ushort)((challengeBytes.Length - index) < maxBlockLength ? challengeBytes.Length - index : maxBlockLength);
                block.challengeBlock = new byte[block.challengeBlockLength];
                Array.Copy(challengeBytes,index,block.challengeBlock,0,block.challengeBlockLength);
                result.Add(block);
                index += maxBlockLength;
            }
            return result.ToArray();
        }

        public override string ToString()
        {
            return this.challenge;
        }
    }

    public class VideoLicense
    {
        string license = null;
        public VideoLicense(string license)
        {
            this.license = license;
        }

    }

    public class VideoClientException : Exception
    {
        public VideoClientException(string message)
            : base(message)
        {
        }


        public VideoClientException(uint hresult, string message)
            : base(message)
        {
            base.HResult = (int)hresult;
        }

        public uint ErrorCode
        {
            get { return (uint)base.HResult; }
        }
    }

    public class VideoClient
    {
        private ulong userId;
        private ulong machineId;
        private byte countryId;
        private ushort languageId;

        // emulator support
        private string alternateDmpUrl;
        private string alternateBillingUrl;
        
        public ulong UserId
        {
            get { return this.userId; }
            set { this.userId = value; }
        }

        public ulong MachineId
        {
            get { return this.machineId; }
            set { this.machineId = value; }
        }

        public byte CountryId
        {
            get { return this.countryId; }
            set { this.countryId = value; }
        }

        public ushort LanguageId
        {
            get { return this.languageId; }
            set { this.languageId = value; }
        }

        public string AlternateDmpUrl 
        {
            get { return this.alternateDmpUrl; }
            set { this.alternateDmpUrl = value; }
        }

        public string AlternateBillingUrl
        {
            get { return this.alternateBillingUrl; }
            set { this.alternateBillingUrl = value; }
        }

        private void AddAlternateUrls(XRLPayload request) 
        {
            if(!String.IsNullOrEmpty(this.alternateDmpUrl))
            {
                request.CustomHeader += this.alternateDmpUrl;
            }

            if (!string.IsNullOrEmpty(this.alternateBillingUrl))
            {
                request.CustomHeader += this.alternateBillingUrl;
            }
        }
        
        
        public VideoClient(XeUser user)
            : this(user.UserPuid,user.MachinePuid,user.CountryId,user.LanguageId)
        {
        }

        public VideoClient(ulong userId, ulong machineId, byte countryId, ushort languageId)
        {
            this.userId = userId;
            this.machineId = machineId;
            this.countryId = countryId;
            this.languageId = languageId;
        }

        public string AcquireLicense(XRLWMID wmid, out string license)
        {
            return this.AcquireLicense(wmid,"",out license);
        }

        public string AcquireLicense(XRLWMID wmid, string challenge, out string license)
        {
            return AcquireLicense(wmid, challenge, 0, 0, out license);
        }

        public string AcquireLicense(XRLWMID wmid, string challenge, uint ipUInt, uint errorCode, out string license)
        {
            return AcquireLicense(wmid, new VideoChallenge(challenge), ipUInt, errorCode, out license);
        }

        public string AcquireLicense(XRLWMID wmid, VideoChallenge challenge, out string license)
        {
            return AcquireLicense(wmid, challenge, 0, 0, out license);
        }

        public string AcquireLicense(XRLWMID wmid, VideoChallenge challenge, uint ipUInt, uint errorCode, out string license)
        {
            license = String.Empty;

            XRLXeAcquireVideoLicenseRequest request = new XRLXeAcquireVideoLicenseRequest();
            request.userPuid = this.userId;
            request.countryID = this.countryId;
            request.machinePuid = this.machineId;
            request.wmid = wmid;

            if(challenge != null)
            {
                request.challengeBlocks = challenge;
                request.challengeBlockCount = (ushort)request.challengeBlocks.Length;
            }
            
            AddAlternateUrls(request);
            
            // enable manual slot 
            if (ipUInt > 0)
            {
                request.ManualPopulateSlot();
                request.Slot.ipaI = ipUInt;
                request.Slot.ipportI = 0xffff;
            }

            XRLXeAcquireVideoLicenseResponse response = null;
            bool ret = request.Execute(out response);
            if (errorCode != 0)
            {
                if (ret)
                    throw new UnexpectedTestResultException("XRLXeAcquireVideoLicenseRequest should have failed.");
                ValueCheck.TestHR ("request.XErr", errorCode, request.XErr);
            }
            else
            {
                if (!ret)
                    throw new UnexpectedTestResultException("XRLXeAcquireVideoLicenseRequest failed: " + request.GetDumpString());
                ValueCheck.TestHR("request.XErr", HResult.S_OK, request.XErr);

                license = LicenseBlocksToString(response.licenseBlocks);
                return response.contentURL;
            }

            license = null;
            return null;
        }

        public void AcknowledgeLicenseDelivery(XRLWMID wmid)
        {
            AcknowledgeLicenseDelivery(wmid, 0);
        }
        
        public void AcknowledgeLicenseDelivery(XRLWMID wmid, uint errorCode)
        {
            XRLXeAcknowledgeLicenseDeliveryRequest request = new XRLXeAcknowledgeLicenseDeliveryRequest();
            request.userPuid = this.userId;
            request.machinePuid = this.machineId;
            request.wmid = wmid;

            XRLXeAcknowledgeLicenseDeliveryResponse response = null;
            bool ret = request.Execute(out response);
            if (errorCode != 0)
            {
                if (ret)
                    throw new UnexpectedTestResultException("XRLXeAcknowledgeLicenseDeliveryRequest should have failed.");
                ValueCheck.TestHR ("request.XErr", errorCode, request.XErr);
            }
            else
            {
                if (!ret)
                    throw new UnexpectedTestResultException("XRLXeAcknowledgeLicenseDeliveryRequest failed: " + request.GetDumpString());
                ValueCheck.TestHR("request.XErr", HResult.S_OK, request.XErr);
            }
        }

        public string AcquireContentUrl(XRLWMID wmid)
        {
            return AcquireContentUrl(wmid, 0, 0);
        }

        public string AcquireContentUrl(XRLWMID wmid, uint ipUInt, uint errorCode)
        {
            XRLXeAcquireVideoContentURLRequest request = new XRLXeAcquireVideoContentURLRequest();
            request.userPuid = this.userId;
            request.machinePuid = this.machineId;
            request.countryID = this.countryId;
            request.languageID = this.languageId;
            request.wmid = wmid;

            AddAlternateUrls(request);
            
           // enable manual slot 
            if (ipUInt > 0)
            {
                request.ManualPopulateSlot();   
                request.Slot.ipaI = ipUInt;
                request.Slot.ipportI = 0xffff;
            }

            XRLXeAcquireVideoContentURLResponse response = null;
            bool ret = request.Execute(out response);

            if (errorCode != 0)
            {
                if (ret)
                    throw new UnexpectedTestResultException("XRLXeAcquireVideoContentURLRequest should have failed.");
                if (request.XErr != errorCode)
                    throw new UnexpectedTestResultException(String.Format("XRLXeAcquireVideoContentURLRequest returned unexpected error XErr=0x{0:X}, expected XErr=0x{1:X}", request.XErr, errorCode));
            }
            else
            {
                if (!ret)
                    throw new UnexpectedTestResultException("XRLXeAcquireVideoContentURLRequest failed: " + request.GetDumpString());
                if (request.XErr != HResult.S_OK)
                    throw new UnexpectedTestResultException(String.Format("XRLXeAcquireVideoContentURLRequest returned XErr=0x{0:x}", request.XErr));

                return response.contentURL;
            }

            return null;
        }

        public XRLWMID[] Purchase(XRLWMID wmid, uint expectedPrice)
        {
            return this.Purchase(wmid,expectedPrice,(uint)PaymentTypeEnum.Points);
        }

        public XRLWMID[] Purchase(XRLWMID wmid, uint expectedPrice, uint paymentType)
        {
            return Purchase(wmid, expectedPrice, paymentType, 0, 0);
        }

        public XRLWMID[] Purchase(XRLWMID wmid, uint expectedPrice, uint paymentType, uint ipUInt, uint errorCode)
        {
            XRLXeOfferPurchaseVideoRequest request = new XRLXeOfferPurchaseVideoRequest();
            request.userPuid = this.userId;
            request.machinePuid = this.machineId;
            request.wmid = wmid;
            request.expectedPrice = expectedPrice;
            
            AddAlternateUrls(request);

            // enable manual slot 
            if (ipUInt > 0)
            {
                request.ManualPopulateSlot();
                request.Slot.ipaI = ipUInt;
                request.Slot.ipportI = 0xffff;
            }

            XRLXeOfferPurchaseVideoResponse response = null;
            bool ret = request.Execute(out response);

            if (errorCode != 0)
            {
                if (ret)
                    throw new UnexpectedTestResultException("XRLXeOfferPurchaseVideoRequest should have failed.");
                if (request.XErr != errorCode)
                    throw new UnexpectedTestResultException(String.Format("XRLXeOfferPurchaseVideoRequest returned unexpected error XErr=0x{0:X}, expected XErr=0x{1:X}", request.XErr, errorCode));
            }
            else
            {
                if (!ret)
                {
                    if (request.XErr != HResult.S_OK)
                    {
                        Global.RO.Error(String.Format("XRLXeOfferPurchaseVideoRequest returned XErr=0x{0:x}", request.XErr));
                        throw new VideoClientException(request.XErr, "XRLXeOfferPurchaseVideoRequest. Execute returned a failed HRESULT : " + request.XErr.ToString("x"));
                    }
                    Global.RO.Error("XRLXeOfferPurchaseVideoRequest failed: " + request.GetDumpString());
                    throw new VideoClientException("XRLXeOfferPurchaseVideoRequest.Execute failed");
                }
                if (request.XErr != HResult.S_OK)
                {
                    Global.RO.Error(String.Format("XRLXeOfferPurchaseVideoRequest returned XErr=0x{0:x}", request.XErr));
                    throw new VideoClientException(request.XErr, "XRLXeOfferPurchaseVideoRequest. Execute returned a failed HRESULT : " + request.XErr.ToString("x"));
                }

                return response.wmids;
            }

            return null;
        }

        public static string LicenseBlocksToString(XRLXeWmdrmLicenseBlock[] licenseBlocks)
        {
            StringBuilder sb = new StringBuilder();

            foreach(XRLXeWmdrmLicenseBlock block in licenseBlocks)
            {
                sb.Append(Encoding.ASCII.GetString(block.licenseBlock));
            }

            return sb.ToString();
        } 
    }


    public class VideoTestUtil
    {
        public static XeUser CreateUser(XboxUserType userType)
        {
            switch(userType)
            {
                case XboxUserType.Xbox1:
                case XboxUserType.XboxCom:
                case XboxUserType.XenonSilver:
                    return XbosUser.XenonSilverUser();
                case XboxUserType.XenonGold:
                    return XbosUser.XenonGoldUser();
                case XboxUserType.Argo:
                    return new ArgoUser();
                case XboxUserType.None:
                    break;
            }
            throw new ArgumentException("Invalid user type");
        }

        public static void AddConsoleId(ulong machineId)
        {
            XbosWS.AddConsoleId(machineId,"XE.111111111111");
        }

        public static void AddConsoleId(ulong machineId, string serialNo)
        {
            XbosWS.AddConsoleId(machineId, serialNo);
        }
    }

    public class WMInterop
    {
        public static string GetChallenge()
        {
            RMGetLicense rm = new RMGetLicense();
            return rm.GetSystemInfo(); 
        }
    }

    [ComImport, TypeLibType(0x1040), Guid("9EA69F99-F8FF-415E-8B90-35D6DFAF160E")]
    internal interface IRMGetLicense
    {
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020000)]
        void GetLicenseFromURL([In, MarshalAs(UnmanagedType.BStr)] string bstrXMLDoc, [In, MarshalAs(UnmanagedType.BStr)] string bstrURL);

        [return: MarshalAs(UnmanagedType.BStr)]
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020001)]
        string GetSystemInfo();

        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020002)]
        void StoreLicense([In, MarshalAs(UnmanagedType.BStr)] string bstrXMLDoc);

        [return: MarshalAs(UnmanagedType.BStr)]
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020003)]
        string GetDRMVersion();

        [return: MarshalAs(UnmanagedType.BStr)]
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020004)]
        string GetDRMSecurityVersion();

        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020005)]
        void GetLicenseFromURLAsync([In, MarshalAs(UnmanagedType.BStr)] string bstrXMLDoc, [In, MarshalAs(UnmanagedType.BStr)] string bstrURL);

        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020006)]
        void GetAsyncCallStatus([In, Out, MarshalAs(UnmanagedType.Struct)] ref object pvarStatus, [In, Out, MarshalAs(UnmanagedType.Struct)] ref object pvarHResult);
    }

    [ComImport, Guid("9EA69F99-F8FF-415E-8B90-35D6DFAF160E"), CoClass(typeof(RMGetLicenseClass))]
    internal interface RMGetLicense : IRMGetLicense
    {
    }

    [ComImport, ClassInterface(ClassInterfaceType.None), Guid("A9FC132B-096D-460B-B7D5-1DB0FAE0C062"), TypeLibType(2)]
    internal class RMGetLicenseClass : IRMGetLicense, RMGetLicense
    {
        // Methods
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020006)]
        public virtual extern void GetAsyncCallStatus([In, Out, MarshalAs(UnmanagedType.Struct)] ref object pvarStatus, [In, Out, MarshalAs(UnmanagedType.Struct)] ref object pvarHResult);
        [return: MarshalAs(UnmanagedType.BStr)]
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020004)]
        public virtual extern string GetDRMSecurityVersion();
        [return: MarshalAs(UnmanagedType.BStr)]
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020003)]
        public virtual extern string GetDRMVersion();
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020000)]
        public virtual extern void GetLicenseFromURL([In, MarshalAs(UnmanagedType.BStr)] string bstrXMLDoc, [In, MarshalAs(UnmanagedType.BStr)] string bstrURL);
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020005)]
        public virtual extern void GetLicenseFromURLAsync([In, MarshalAs(UnmanagedType.BStr)] string bstrXMLDoc, [In, MarshalAs(UnmanagedType.BStr)] string bstrURL);
        [return: MarshalAs(UnmanagedType.BStr)]
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020001)]
        public virtual extern string GetSystemInfo();
        [MethodImpl(MethodImplOptions.InternalCall, MethodCodeType=MethodCodeType.Runtime), DispId(0x60020002)]
        public virtual extern void StoreLicense([In, MarshalAs(UnmanagedType.BStr)] string bstrXMLDoc);
    }
}

