using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class UserParentalControlGroup : WireData
    {
        [WireInfo(HexString = true)]
        public ulong userPuid;

        // The id of the user's parental control group, or -1 for Custom
        public int parentalControlGroupId;

        // true if any privileges/permissions have been changed
        // from the template value
        public bool custom;
    }

    public class XRLXeGetUserParentalControlGroupRequest : XRLPayload
    {
        // 25 dependents + owner
        public const byte MaxFamilyMembers = 26;

        // Must be signed in and must either be the target user (you can alway
        // see your own parental control group) or must be the owner of the target.
        [XRLPayloadFld(IsUPuid = true)]
        public ulong requestorPuid;

        // The users whose parental control group are being requested
        [WireInfo(Max = MaxFamilyMembers)]
        public byte userPuidCount;

        [WireInfo(SizeParam = "userPuidCount")]
        public ulong[] userPuids;

        protected override string GetServiceName()
        {
            return "/xuacs/GetUserParentalControlGroup.ashx";
        }

        public bool Execute(out XRLXeGetUserParentalControlGroupResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetUserParentalControlGroupResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetUserParentalControlGroupResponse Response)
        {
            int class_size = this.Size();
            MemoryStream memory_stream = new MemoryStream(class_size);
            WriteStream(memory_stream);

            Console.WriteLine("XRLXeGetUserParentalControlGroupRequest Called...");

            byte[] httpHeader = GenerateHttpHeader(endPoint, memory_stream);
            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();

            Console.WriteLine("HTTP Header: {0}", new string(AE.GetChars(httpHeader)));

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, memory_stream);

            Console.WriteLine("XRLXeGetUserParentalControlGroupRequest Internal Execute Returned {0}", bRet);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXeGetUserParentalControlGroupResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }
            return uRet;
        }
    }

    public class XRLXeGetUserParentalControlGroupResponse : XRLPayload
    {
        // A list of the requested users and their effective parental control group.
        // Any requested user that the requestor doesn't have permission to see will
        // not be in the result array.
        [WireInfo(Max = XRLXeGetUserParentalControlGroupRequest.MaxFamilyMembers)]
        public byte userCount;

        [WireInfo(SizeParam = "userCount")]
        public UserParentalControlGroup[] users;
    }
}
