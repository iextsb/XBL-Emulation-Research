using System;
using System.Net;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using System.Globalization;
using ServerTestFramework.LiveService.Presence;

using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Storage
{
    /// <summary>
    /// This class is for download a file from storage database
    /// </summary>
    public class XRLReadAchievements : XRLPayload
    {
        public MyReadFileToken accessToken;

        protected override string GetServiceName()
        {
            return "/stfd/readtitlefiles.ashx";
        }

        private void setConstructor()
        {
            uint randomTitleId = (uint)new Random().Next();
            uint randomPartitionKeySeed = (byte)new Random().Next(2 ^ 8 - 1);
            ulong randomPartitionKeyValue = (ulong)((new Random((int)randomPartitionKeySeed).NextDouble()) * 0xffffffffffffffff);
            ulong randomUserPUID = ((ulong)((new Random().NextDouble()) * 0xffffffffffffffff) & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_UserPuidMask;
            ulong randomXBoxPUID = ((ulong)((new Random().NextDouble()) * 0xffffffffffffffff) & Auth.SgClient.k_CounterPuidMask) | Auth.SgClient.k_XenonMachinePuidMask;
            uint randomTitleVersion = (uint)new Random().Next();

            string pathName = String.Format("//global.{0}/u:{1}/{2}{3}",
                                            randomTitleId.ToString("x"),
                                            randomPartitionKeyValue.ToString("x"),
                                            randomTitleId.ToString("x"),
                                            Guid.NewGuid().ToString());

            ServiceId = XOService.Storage;

            accessToken = new MyReadFileToken();
            accessToken.baseAT.flags = 0;
            accessToken.baseAT.operation = (ushort)Constants.Operation.ReadAchievements;
            accessToken.baseAT.pathName = pathName;
            accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
            accessToken.baseAT.serviceId = (uint)XOService.Stats;
            accessToken.baseAT.userPuid = randomUserPUID;
            accessToken.baseAT.version = Constants.accessTokenVersion;
            accessToken.baseAT.xboxPuid = randomXBoxPUID;
            accessToken.readAT.tokenExpirationDate = (long)System.DateTime.UtcNow.AddYears(1).ToFileTimeUtc();
            accessToken.readAT.signatureLen = 0;
            accessToken.readAT.signature = null;

            // set up SGAuth field
            this.ManualSlotSetup = true;
            this.Slot.machinePuid = accessToken.baseAT.xboxPuid;
            this.Slot.userPuid0 = accessToken.baseAT.userPuid;
            this.Slot.titleId = randomTitleId;
            this.Slot.titleVersion = randomTitleVersion;
            this.Slot.userFlag0 = 0;
            this.Slot.ClearServices();
            this.Slot.AddService(XOService.Storage);
        }

        public XRLReadAchievements(string pathName)
        {
            setConstructor();
            this.accessToken.baseAT.pathName = pathName;
            this.accessToken.baseAT.pathNameLen = (ushort)pathName.Length;
        }

        /// <summary>
        /// Send XRLReadAchievements requests to the xstorage front door
        /// </summary>
        /// <returns></returns>
        public bool Execute(out XRLReadAchievementsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stfd_storage), out Response);
        }

        /// <summary>
        /// send XRLReadAchievements http request to storage front door and get the response back
        /// </summary>
        /// <param name="sServer">Storage front door</param>
        /// <param name="Response">XRLReadAchievements response</param>
        /// <returns></returns>
        public bool Execute(IPEndPoint sServer, out XRLReadAchievementsResponse Response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(sServer, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLReadAchievementsResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);
                    uRet = true;
                }
            }
            return uRet;
        }
    }

    public class AchievementInfo : WireData
    {
        public uint id;
        public ushort blobLength;
        public ushort blobExtraLength;
        public ushort chunkCount;

        [WireInfo(SizeParam = "blobLength")]
        public byte[] blob = null;
    }

    /// <summary>
    /// This class is for XRLReadAchievementsResponse
    /// </summary>
    public class XRLReadAchievementsResponse : XRLPayload
    {
        public uint ulTitleId;
        public ushort numItems;

        [WireInfo(SizeParam = "numItems")]
        public AchievementInfo[] resultItems = null;
    }
}
