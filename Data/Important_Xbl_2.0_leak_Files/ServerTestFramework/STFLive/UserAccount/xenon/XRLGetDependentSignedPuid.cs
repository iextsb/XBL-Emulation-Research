using System;
using System.IO;
using System.Net;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;


namespace ServerTestFramework.LiveService.UserAccount
{
#if false    
    public class PuidObj : WireData
    {
        private ulong _value;

        private PuidObj(ulong value)
        {
            _value = value;
        }

        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }

        public override string ToString()
        {
            // the one way to display an HResult
            return "0x" + _value.ToString("X016");
        }

        public static implicit operator PuidObj(ulong value)
        {
            return new PuidObj(value);
        }

        public static implicit operator ulong(PuidObj PuidObj)
        {
            // convert a puid to ulong
            return PuidObj._value;
        }


        // explicit cast...
        public static explicit operator PuidObj(long value)
        {
            return new PuidObj((ulong)value);
        }

        public static explicit operator long(PuidObj PuidObj)
        {
            return (long)PuidObj._value;
        }

    }
#endif

    public class XRLXeGetDependentSignedPuidRequest : XRLPayload
    {
        public PassportToken ownerSessionToken;

        public Puid targetXuid;

        public XRLXeGetDependentSignedPuidRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/xuacs/GetDependentSignedPuid.ashx";
        }

        public bool Execute(out XRLXeGetDependentSignedPuidResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetDependentSignedPuidResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetDependentSignedPuidResponse Response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            Console.WriteLine("Execute Called...");

            byte[] httpHeader = GenerateHttpHeader(endPoint, reqStream);
            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();

            Console.WriteLine("HTTP Header: {0}", new string(AE.GetChars(httpHeader)));

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Console.WriteLine("Internal Execute Returned {0}", bRet);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXeGetDependentSignedPuidResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetDependentSignedPuidResponse : XRLPayload
    {
        public PassportToken sessionToken;    }

}
