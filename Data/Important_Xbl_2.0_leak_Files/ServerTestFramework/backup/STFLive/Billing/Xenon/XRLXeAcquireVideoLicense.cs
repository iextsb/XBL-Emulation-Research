using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeWmdrmChallengeBlock : XRLPayload
    {
        public ushort challengeBlockLength;
        [WireInfo(SizeParam="challengeBlockLength")]
        public byte[] challengeBlock;
    }

    public class XRLXeAcquireVideoLicenseRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;
        public byte countryID;
        public ushort languageID;
        public byte tier;
        [XRLPayloadFld(IsMPuid = true)]
        public ulong machinePuid;
        public XRLWMID wmid;
        public ushort challengeBlockCount;
        [WireInfo(SizeParam="challengeBlockCount")]
        public XRLXeWmdrmChallengeBlock[] challengeBlocks;

        public XRLXeAcquireVideoLicenseRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeAcquireVideoLicense.ashx";
        }

        public bool Execute(out XRLXeAcquireVideoLicenseResponse response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering),out response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeAcquireVideoLicenseResponse response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            response = null;

            if(InternalExecute(endPoint,reqStream))
            {
                if(xAct.httpStatus == HttpStatusCode.OK && xAct.XErr == 0)
                {
                    response = new XRLXeAcquireVideoLicenseResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    response.ReadStream(respBuff);
                    return true;
                }
            }
            return false;
        }
    }

    public class XRLXeWmdrmLicenseBlock : XRLPayload
    {
        public ushort licenseBlockLength;
        [WireInfo(SizeParam="licenseBlockLength")]
        public byte[] licenseBlock;
    }

    public class XRLXeAcquireVideoLicenseResponse : XRLPayload
    {
        public ushort licenseBlockCount;
        [WireInfo(SizeParam="licenseBlockCount")]
        public XRLXeWmdrmLicenseBlock[] licenseBlocks;
        public ushort contentURLLength;
        [WireInfo(SizeParam="contentURLLength")]
        public string contentURL;
    }
}
