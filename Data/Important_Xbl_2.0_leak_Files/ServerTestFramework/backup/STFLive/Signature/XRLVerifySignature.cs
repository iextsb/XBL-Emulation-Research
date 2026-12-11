using System;
using System.IO;
using System.Net;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;
using System.Security.Cryptography;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLXSigVerifySignature : XRLPayloads<XSigVerifySignatureRequest, XSigVerifySignatureResponse>
    {
        /// <summary>
        /// Creates a XSigVerifySignatureRequest from a blob of data.  This 
        /// includes hashing the data and constructing a valid signature.  The 
        /// signature is generated using the default test signing key.
        /// </summary>
        /// <param name="data">The data to create the request from</param>
        /// <returns>A valid XSigVerifySignatureRequest for the given data</returns>
        /// <remarks>
        /// If the returned request is modified, you will need to sign it again
        /// if you want it to have a valid signature
        /// </remarks>
        public static XSigVerifySignatureRequest CreateVerifyRequest(Byte[] data)
        {
            return CreateVerifyRequest(data, Keys.SigMaster[0]);
        }

        /// <summary>
        /// Creates a XSigVerifySignatureRequest from a blob of data.  This 
        /// includes hashing the data and constructing a valid signature.  The 
        /// signature is generated using the provided key.
        /// </summary>
        /// <param name="data">The data to create the request from</param>
        /// <param name="key">The key to sign the request with</param>
        /// <returns>A valid XSigVerifySignatureRequest for the given data</returns>
        /// <remarks>
        /// If the returned request is modified, you will need to sign it again
        /// if you want it to have a valid signature
        /// </remarks>
        public static XSigVerifySignatureRequest CreateVerifyRequest(Byte[] data, Byte[] key)
        {
            XSigVerifySignatureRequest req = new XSigVerifySignatureRequest();

            req._digest = new SHA1Managed().ComputeHash(data);

            req._signature = new XSigSignature();
            req._signature.Initialize();
            req.Sign(key);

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
        /// Creates an empty XRLXSigVerifySignature request object
        /// </summary>
        public XRLXSigVerifySignature() { }

        /// <summary>
        /// Creates an XRLXSigVerifySignature request object with an array of 
        /// requests.  This does not populate the array, but basically just sets
        /// it up with an empty array that can be used.
        /// </summary>
        /// <param name="numRequests">The size of request objects array to create</param>
        public XRLXSigVerifySignature(Int32 numRequests) : base(numRequests) { }

        /// <summary>
        /// Creates an XRLXSigVerifySignature request object with a single
        /// request object created using the provided data.  If the request is 
        /// modified at all, it will need to be signed again.
        /// </summary>
        /// <param name="data"></param>
        public XRLXSigVerifySignature(Byte[] data)
            : base(1)
        {
            Requests[0] = CreateVerifyRequest(data);
        }

        /// <summary>
        /// Executes the VerifySignature request against the default XSig interface
        /// </summary>
        /// <returns>True if the request was successful, false otherwise</returns>
        public override bool Execute()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xsig));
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
