using System;
using System.Net;
using System.IO;
using xonline.common.config;



namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXePassportGetUserData : XRLPayload
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SessionToken;

        protected override string GetServiceName()
        {
            return "/xuacs/XePassportGetUserData.ashx";
        }

        public bool Execute(out XRLXePassportGetUserDataResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePassportGetUserDataResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePassportGetUserDataResponse Response)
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
                    Response = new XRLXePassportGetUserDataResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePassportGetUserDataResponse : XRLPayload
    {
        public ushort            FirstNameLength;
        [WireInfo(SizeParam="FirstNameLength")]
        public string            FirstName;
        public ushort            LastNameLength;
        [WireInfo(SizeParam="LastNameLength")]
        public string            LastName;
        public DateTime          Birthdate;
        public AddressInfoData   AddressInfo;
        public PhoneInfoData     PhoneInfo;
        public byte              CountryId;
    }
}