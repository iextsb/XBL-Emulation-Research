//------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
//------------------------------------------------------------

using System.IO;
using System.Net;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetKeyRequest : XRLPayload
	{
        public ushort KeyId;

        protected override string GetServiceName()
        {
            return "/xuacs/GetKey.ashx";
        }

        public bool Execute(out XRLXeGetKeyResponse response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int), out response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetKeyResponse response)
        {
            return Execute(sServer.EPDefault, out response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetKeyResponse response)
        {
            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    response = new XRLXeGetKeyResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
	}

    public class XRLXeGetKeyResponse : XRLPayload
    {
        public ushort PublicKeyLength = 0;

        [WireInfo(SizeParam = "PublicKeyLength")]
        public string PublicKey;
    }
}
