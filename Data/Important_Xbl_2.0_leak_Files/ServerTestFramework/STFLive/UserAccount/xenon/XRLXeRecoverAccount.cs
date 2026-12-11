using System;
using System.IO;
using System.Net;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeRecoverAccount : XRLPayload<XeRecoverAccountRequest, XeRecoverAccountResponse>
    {
        public XRLXeRecoverAccount()
        {
            // Set the machinePuid in the request to something semi-valid, but 
            // recognizable if it's not properly being set by the user
            this.Request.machinePuid = 0xFA00000012341234;

            // 10/12/2009 - RaphaMun checked in server code to validate that the calling code is at least 6.1.
            // Calls made without the schema version default to 1.0 which is rejected after RaphaMun's changes
            // This also requires adding an override to Execute to add the schema version to the header since
            // the default XRLPayload::Execute() doesn't add the schema version in the header by default
            this.SchemaVersion = WireData.MakeSchemaVersion(6, 1);
        }

        /// <summary>
        /// Execute this XeRecoverAccount request against the xuacs virtual interface
        /// </summary>
        /// <returns>True if the request was successful, false otherwise</returns>
        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
        }

        /// <summary>
        /// Execute this request using the appropriate request type and reads
        /// the response as appropriate
        /// </summary>
        /// <param name="endPoint">The endpoint against which to execute the request</param>
        /// <returns>True if the request was successfull, false otherwise.</returns>
        public override bool Execute(IPEndPoint endPoint)
        {
            MemoryStream reqStream = new MemoryStream(512);
            Request.WriteStream(reqStream);

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)))
                {
                    if (xAct.ResponseContents.Length > 0)
                        ReadResponse(new MemoryStream(xAct.ResponseContents));
                    uRet = true;
                }
            }

            return uRet;
        }

        /// <summary>
        /// Populates the appropritate variables in the SG Slot with values from the request
        /// </summary>
        /// <param name="slot">The SGSlot to populate</param>
        public override void PopulateSlot(ref CSGInfo slot)
        {
            this.Slot.titleId = XOn.XENON_DASH_TITLE_ID;
            this.Slot.machinePuid = Request.machinePuid;
            this.Slot.SetClientType(CSGInfo.ClientInfo.ToClientType(Request.machinePuid));
            
            base.PopulateSlot(ref slot);
        }
    }

    public class XeRecoverAccountRequest60 : XRLPayload
    {
        [WireInfo(HexString = true)]
        public ulong machinePuid;

        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedPuid;

        private XRLObject2 XRLObject2Response = null;
        /// <summary>
        /// The response object that the response data will be read into after execution
        /// </summary>
        public XeRecoverAccountResponse Response
        {
            get { return (XeRecoverAccountResponse)XRLObject2Response; }
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeRecoverAccount.ashx";
        }

        public XeRecoverAccountRequest60()
        {
            // Set the machinePuid in the request to something semi-valid, but 
            // recognizable if it's not properly being set by the user
            this.machinePuid = 0xFA00000012341234;

            // 10/12/2009 - RaphaMun checked in server code to validate that the calling code is at least 6.1.
            // Calls made without the schema version default to 1.0 which is rejected after RaphaMun's changes
            // This also requires adding an override to Execute to add the schema version to the header since
            // the default XRLPayload::Execute() doesn't add the schema version in the header by default
            this.SchemaVersion = WireData.MakeSchemaVersion(6, 0);
        }

        /// <summary>
        /// Execute this XeRecoverAccount request against the xuacs virtual interface
        /// </summary>
        /// <returns>True if the request was successful, false otherwise</returns>
        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
        }

        /// <summary>
        /// Execute this request using the appropriate request type and reads
        /// the response as appropriate
        /// </summary>
        /// <param name="endPoint">The endpoint against which to execute the request</param>
        /// <returns>True if the request was successfull, false otherwise.</returns>
        public override bool Execute(IPEndPoint endPoint)
        {
            MemoryStream reqStream = new MemoryStream(512);
            this.WriteStream(reqStream);

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)))
                {
                    if (xAct.ResponseContents.Length > 0)
                        ReadResponse(new MemoryStream(xAct.ResponseContents));
                    uRet = true;
                }
            }

            return uRet;
        }

        protected override void ReadResponse(MemoryStream responseStream)
        {
            XRLObject2Response = new XeRecoverAccountResponse();

            if (responseStream != null)
            {
                Response.ReadStream(responseStream);
            }
        }

        /// <summary>
        /// Populates the appropritate variables in the SG Slot with values from the request
        /// </summary>
        /// <param name="slot">The SGSlot to populate</param>
        public override void PopulateSlot(ref CSGInfo slot)
        {
            this.Slot.titleId = XOn.XENON_DASH_TITLE_ID;
            this.Slot.machinePuid = this.machinePuid;
            this.Slot.SetClientType(CSGInfo.ClientInfo.ToClientType(this.machinePuid));

            base.PopulateSlot(ref slot);
        }
    }

}