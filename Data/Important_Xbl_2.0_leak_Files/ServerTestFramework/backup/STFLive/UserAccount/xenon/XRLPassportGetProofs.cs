using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLPassportGetProofs : XRLPayload
    {
        /// <summary>
        /// The Xuid of the account that is attempting to perform the operation.
        /// Since the console can have multiple users attached, need to distinguish
        /// which user is making the request.
        /// </summary>
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;

        /// <summary>
        /// The console where the user make the request.
        /// </summary>
        [XRLPayloadFld(IsMPuid = true)]
        public ulong machinePuid;

        /// <summary>
        /// Standard Xbox protocol element to state that this operation should be
        /// password verified.  It represents the signed passport puid of the account
        /// being accessed.
        /// </summary>
        public PassportToken sessionToken;

        protected override string GetServiceName()
        {
            return "/xuacs/PassportGetProofs.ashx";
        }

        public bool Execute(out XRLPassportGetProofsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLPassportGetProofsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLPassportGetProofsResponse Response)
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
                    Response = new XRLPassportGetProofsResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLPassportGetProofsResponse : XRLPayload
    {
        /// <summary>
        /// Protocol element to hold the array length.
        /// </summary>
        public ushort proofsLength;

        /// <summary>
        /// The list of strong proofs returned from passport
        /// </summary>
        [WireInfo(SizeParam = "proofsLength")]
        public ProofStatus[] proofs;
    }
}