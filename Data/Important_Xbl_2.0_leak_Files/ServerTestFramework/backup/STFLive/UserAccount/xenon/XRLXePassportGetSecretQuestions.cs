using System;
using System.Net;
using System.IO;
using xonline.common.config;



namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXePassportGetSecretQuestions : XRLPayload
    {
        public ushort CountryId;
        public ushort LanguageId;

        protected override string GetServiceName()
        {
            return "/xuacs/XePassportGetSecretQuestions.ashx";
        }

        public bool Execute(out XRLXePassportGetSecretQuestionsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePassportGetSecretQuestionsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePassportGetSecretQuestionsResponse Response)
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
                    Response = new XRLXePassportGetSecretQuestionsResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePassportGetSecretQuestionsResponse : XRLPayload
    {
        public ushort SecretQuestionsCount;
        [WireInfo(SizeParam="SecretQuestionsCount")]
        public XRLPassportSecretQuestion[] SecretQuestions;
    }

    public class XRLPassportSecretQuestion : XRLPayload
    {
        public ushort SecretQuestionLength;
        [WireInfo(SizeParam="SecretQuestionLength")]
        public string SecretQuestion;
    }
}