using System;
using System.IO;
using System.Net;
using xonline.common.config;
using xonline.common.protocol;
using System.Security.Cryptography;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLXSigSignOnBehalf : XRLPayloads<XSigSignOnBehalfRequest, XSigSignOnBehalfResponse>
    {
        public static XSigSignOnBehalfRequest CreateSignRequest(XOService serviceId, Byte[] data)
        {
            return CreateSignRequest((uint)serviceId, data);
        }

        public static XSigSignOnBehalfRequest CreateSignRequest(UInt32 serviceId, Byte[] data)
        {
            XSigSignOnBehalfRequest req = new XSigSignOnBehalfRequest();
            req._serviceId = serviceId;
            req._digest = new SHA1Managed().ComputeHash(data);

            req._authData = new XSigAuthData();
            req._authData._titleID = 0xFFC0FF00;
            req._authData._titleVersion = 1;
            req._authData._XboxID = 0xFF09000000000000;

            return req;
        }

        /// <summary>
        /// This is just a blob of random extra data that is serialized into the
        /// stream after any request objects.  This can be used to simulate a 
        /// variety of negative test cases.
        /// </summary>
        [WireInfo(Serialize = false)]
        public Byte[] ExtraData = null;

        /// <summary>
        /// Creates an empty XRLXSigSignOnBehalf request object
        /// </summary>
        public XRLXSigSignOnBehalf() { }

        /// <summary>
        /// Creates an XRLXSigSignOnBehalf request object with an array of 
        /// requests.  This does not populate the array, but basically just sets
        /// it up with an empty array that can be used.
        /// </summary>
        /// <param name="numRequests">The size of request objects array to create</param>
        public XRLXSigSignOnBehalf(Int32 numRequests) : base(numRequests) { }

        /// <summary>
        /// Creates an XRLXSigSignOnBehalf request with a single request object
        /// initialized with the provide service ID and digest
        /// </summary>
        /// <param name="serviceId">The service ID to initialize the request with</param>
        /// <param name="digest">The digest to initialize the request with</param>
        public XRLXSigSignOnBehalf(XOService serviceId, Byte[] digest) : this((uint)serviceId, digest) { }

        /// <summary>
        /// Creates an XRLXSigSignOnBehalf request with a single request object
        /// initialized with the provide service ID and digest
        /// </summary>
        /// <param name="serviceId">The service ID to initialize the request with</param>
        /// <param name="digest">The digest to initialize the request with</param>
        public XRLXSigSignOnBehalf(UInt32 serviceId, Byte[] digest)
        {
            Requests = new XSigSignOnBehalfRequest[] { CreateSignRequest(serviceId, digest) };
        }

        /// <summary>
        /// Executes an SignOnBehalf request with the provided request object
        /// </summary>
        /// <param name="signRequest">The signing request to execute</param>
        /// <returns>A SignOnBehalf response object</returns>
        public XSigSignOnBehalfResponse Execute(XSigSignOnBehalfRequest signRequest)
        {
            if (signRequest == null)
            {
                throw new ArgumentNullException("signRequest");
            }

            Requests = new XSigSignOnBehalfRequest[] { signRequest };

            if (Execute())
            {
                return Responses[0];
            }

            return null;
        }

        /// <summary>
        /// Executes an SignOnBehalf request with the provided request objects
        /// </summary>
        /// <param name="signRequest">The signing requests to execute</param>
        /// <returns>An array of SignOnBehalf response object</returns>
        public XSigSignOnBehalfResponse[] Execute(XSigSignOnBehalfRequest[] signRequests)
        {
            if (signRequests == null || signRequests.Length == 0)
            {
                throw new ArgumentNullException("signRequests");
            }

            Requests = signRequests;

            if (Execute())
            {
                return Responses;
            }

            return null;
        }

        /// <summary>
        /// Executes the SignOnBehalf request against the default XSig interface
        /// </summary>
        /// <returns>True if the request was successful, false otherwise</returns>
        public override bool Execute()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xsig_int));
        }

        /// <summary>
        /// Overrides the default write stream to allow the writing of some
        /// additional garbage data for test pruposes
        /// </summary>
        /// <param name="binaryWriter">The stream that the data is written to</param>
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            base.WriteStream(binaryWriter);

            if (ExtraData != null && ExtraData.Length > 0)
            {
                binaryWriter.Write(ExtraData);
            }
        }
    }
}
