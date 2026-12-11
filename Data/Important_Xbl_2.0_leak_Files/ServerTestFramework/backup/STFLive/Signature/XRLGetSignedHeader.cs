using System;
using System.Collections.Generic;
using System.Text;

using xonline.common.config;
using xonline.common.protocol;
using ServerTestFramework.Utilities;
using System.Security.Cryptography;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLGetSignedHeader : XRLPayload<GetSignedHeaderRequest, GetSignedHeaderResponse>
    {
        private static SHA1Managed sha1 = new SHA1Managed();

        public override bool Execute()
        {
            int fileSize = RandomEx.GlobalRandGen.Next(1024);
            byte[] file = RandomEx.GlobalRandGen.GenerateRandomBlob(fileSize);

            return Execute(file);
        }

        public bool Execute(byte[] file)
        {
            return Execute(sha1.ComputeHash(file), (uint)file.Length, GetSignedHeaderRequest.ONLY_LEGAL_FILE_TYPE);
        }

        public bool Execute(byte[] fileHash, uint fileSize)
        {
            return Execute(fileHash, fileSize, GetSignedHeaderRequest.ONLY_LEGAL_FILE_TYPE);
        }

        public bool Execute(byte[] fileHash, uint fileSize, uint fileType)
        {
            this.Request.fileType = fileType;
            this.Request.fileHash = fileHash;
            this.Request.fileSize = fileSize;

            return base.Execute(Global.XEnv.GetVirtualInterface(Interface.xsig_int));
        }

        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Signature_Server);
        }
    }
}
