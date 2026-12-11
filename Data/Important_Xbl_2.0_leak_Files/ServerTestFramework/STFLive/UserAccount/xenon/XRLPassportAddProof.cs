using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class ProofData : WireData
    {
        /// <summary>
        /// Enumeration detailing the type of the strong proof
        /// </summary>
        public byte proofType;

        /// <summary>
        /// Protocol element to hold the length of the string
        /// </summary>
        [WireInfo(Max = XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort proofDataLength;

        /// <summary>
        /// The actual data of the strong proof.
        /// </summary>
        [WireInfo(SizeParam = "proofDataLength")]
        public string proofData;
    }

    // Test serializer does not support inheritence, so must copy the fields over from the
    // base class in order for the serialization to work properly.
    public class ProofStatus : WireData
    {
        /// <summary>
        /// Enumeration detailing the type of the strong proof
        /// </summary>
        public byte proofType;

        /// <summary>
        /// Protocol element to hold the length of the string
        /// </summary>
        [WireInfo(Max = XOn.XONLINE_PASSPORT_MEMBER_NAME_MAX_LEN)]
        public ushort proofDataLength;

        /// <summary>
        /// The actual data of the strong proof.
        /// </summary>
        [WireInfo(SizeParam = "proofDataLength")]
        public string proofData;

        /// <summary>
        /// Flag to state if the strong proof has already been confirmed
        /// </summary>
        public bool isConfirmed;
    }

    public class XRLPassportAddProof : XRLPayload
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

        /// <summary>
        /// The strong proof data
        /// </summary>
        public ProofData proofData;

        protected override string GetServiceName()
        {
            return "/xuacs/PassportAddProof.ashx";
        }

        public bool Execute(out XRLPassportAddProofResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLPassportAddProofResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLPassportAddProofResponse Response)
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
                    Response = new XRLPassportAddProofResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLPassportAddProofResponse : XRLPayload
    {
        /// <summary>
        /// Flag to state if the strong proof has already been confirmed
        /// </summary>
        public bool isConfirmed;
    }
}