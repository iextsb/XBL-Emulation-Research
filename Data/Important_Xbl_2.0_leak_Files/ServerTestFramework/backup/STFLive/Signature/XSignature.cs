using System;
using System.IO;
using System.Security.Cryptography;
using ServerTestFramework.Utilities;
using xonline.common.service;
using xonline.common.protocol;

namespace ServerTestFramework.LiveService.Signature
{
    /// <summary>
    /// This provides access to all of the raw test master signing keys that are
    /// used by the service.
    /// </summary>
    public class Keys
    {
        public static byte[][] SigMaster = 
        {
            Hexer.unhex("9c75a3c7eb57ad0205e0bc24ce08e36488a76e3487aa520c7e08cc0d05eec5ab"),
            Hexer.unhex("9490425f094e849ac676241acd8588bef320e026ba582881a20f1a393ddcf6ec"),
            Hexer.unhex("0000000000000000000000000000000000000000000000000000000000000000"),
            Hexer.unhex("b15b96f8706af6d96c35348244de88010daa22bae71bccee5ff947d17c85c19c"),
            Hexer.unhex("c230e0197273d6f5fa953046a08524b1ea1e7c53a7da9394d20c0564a0454b69")
        };
    }

    /// <summary>
    /// This class provides a bunch of extension methods on xonline service
    /// objects that we can't modify as they aren't part of test code.
    /// </summary>
    public static class SignatureExtensionMethods
    {
        /// <summary>
        /// Sign an XSigVerifySignatureRequest object, by generating the 
        /// signature for the digest in the request and setting it on the sig.
        /// </summary>
        /// <param name="verifyRequest">The request to sign</param>
        public static void Sign(this XSigVerifySignatureRequest verifyRequest)
        {
            Sign(verifyRequest, Keys.SigMaster[0]);
        }

        /// <summary>
        /// Sign an XSigVerifySignatureRequest object, by generating the 
        /// signature for the digest in the request and setting it on the sig.
        /// </summary>
        /// <param name="verifyRequest">The request to sign</param>
        /// <param name="key">The key to sign the request with</param>
        public static void Sign(this XSigVerifySignatureRequest verifyRequest, Byte[] key)
        {
            verifyRequest._signature.ComputeSignature(verifyRequest._digest, key);
        }

        /// <summary>
        /// Initialize an XSigSignature with some sane default values
        /// </summary>
        /// <param name="sig"></param>
        public static void Initialize(this XSigSignature sig)
        {
            sig._signatureVersion = XSigSignature.XONLINE_XSIG_SIGNATURE_VERSION;
            sig._keyVersion = 1;
            sig._serviceId = 0;
            sig._timeStamp = DateTime.UtcNow.Ticks;

            sig._authData = new XSigAuthData();
            sig._authData._titleID = 0xFFC0FE00;
            sig._authData._titleVersion = 1;
            sig._authData._XboxID = 0xFF09000000000000;

            sig._reserved = new Byte[XSigSignature.XONLINE_XSIG_RESERVED_SIZE];

            sig._signature = new Byte[XSigSignature.XONLINE_XSIG_SIGNATURE_KEY_SIZE];
        }

        /// <summary>
        /// Compute the intermediate signing key for an XSigSignature.
        /// </summary>
        /// <param name="sig">The signature to generate the intermediate key from</param>
        /// <param name="key">The XSig key to hash the key with</param>
        /// <returns></returns>
        public static Byte[] ComputeIntermediateSignature(this XSigSignature sig, Byte[] key)
        {
            MemoryStream ms = new MemoryStream();
            BinaryWriter wr = new BinaryWriter(ms);

            wr.Write(sig._serviceId);
            wr.Write(sig._timeStamp);
            wr.Write(sig._authData._titleID);
            wr.Write(sig._authData._titleVersion);
            wr.Write(sig._authData._XboxID);
            wr.Write(sig._authData._userID1);
            wr.Write(sig._authData._userID2);
            wr.Write(sig._authData._userID3);
            wr.Write(sig._authData._userID4);

            return new HMACSHA1(key).ComputeHash(ms.ToArray());
        }

        /// <summary>
        /// Compute the signature of a given digest and signature.
        /// </summary>
        /// <param name="sig">The XSigSignature to generate a signature for</param>
        /// <param name="digest">The digest to generate a signature for</param>
        public static void ComputeSignature(this XSigSignature sig, Byte[] digest)
        {
            ComputeSignature(sig, digest, Keys.SigMaster[0]);
        }

        /// <summary>
        /// Compute the signature of a given digest and signature.
        /// </summary>
        /// <param name="sig">The XSigSignature to generate a signature for</param>
        /// <param name="digest">The digest to generate a signature for</param>
        /// <param name="key">The key to generate a signature with</param>
        public static void ComputeSignature(this XSigSignature sig, Byte[] digest, Byte[] key)
        {
            Byte[] intermediateSig = ComputeIntermediateSignature(sig, key);
            sig._signature = new HMACSHA1(intermediateSig).ComputeHash(digest);
        }
    }
}
