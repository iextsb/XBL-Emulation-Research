using System;
using System.IO;
using System.Net;
using xonline.common.config;
using xonline.common.service;
using xonline.common.protocol;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLGetSigningKey : XRLPayload
    {
        [XRLPayloadFld(IsMPuid = true)]
        public ulong machinePuid = 0xFF09000000000000;
        [XRLPayloadFld(IsUPuid = true, ArraySize = 4)]
        public ulong[] userPuids = null;
        [XRLPayloadFld(IsTitleId = true)]
        public uint titleID = 0xffc0fe00;
        [XRLPayloadFld(IsTitleVersion = true)]
        public uint titleVersion = 1;

        [WireInfo(Serialize = false)]
        public Byte[] ExtraData;

        [WireInfo(Serialize = false)]
        public XSigSignature Response;

        public XRLGetSigningKey()
        {
            ServiceId = XOService.Signature_Server;
        }

        protected override string GetServiceName() { return "/xsig/getsigningkey.ashx"; }

        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Signature_Server);
        }

        /// <summary>
        /// This is being overridden to prevent STF from overwriting the values that we've provided as defaults
        /// </summary>
        protected override void InitializeDefaults() { }

        protected IPEndPoint server = Global.XEnv.GetVirtualInterface(VirtualInterface.xsig);
        public IPEndPoint Server
        {
            get { return server; }
            set { server = value; }
        }

        public new XSigSignature Execute()
        {
            return Execute(null);
        }

        public XSigSignature Execute(byte[] blob)
        {
            ExtraData = blob;

            Response = null;
            // We don't care about the response, we just return whatever gets
            // thrown into the signature
            base.Execute(server);

            return Response;
        }

        /// <summary>
        /// This request takes no parameters, so this method is just used to 
        /// write extra data into the request stream for test purposes.
        /// </summary>
        /// <param name="binaryWriter">The stream to write the request to</param>
        public override void  WriteStream(BinaryWriter binaryWriter)
        {
            if(ExtraData != null && ExtraData.Length > 0)
            {
                binaryWriter.Write(ExtraData);
            }
        }

        /// <summary>
        /// Validates the response size and the reads it into an XSigSignature
        /// </summary>
        /// <param name="responseStream">The stream to read the response from</param>
        protected override void ReadResponse(MemoryStream responseStream)
        {
            Response = new XSigSignature();
            Response.ReadStream(responseStream);
        }
    }
}
