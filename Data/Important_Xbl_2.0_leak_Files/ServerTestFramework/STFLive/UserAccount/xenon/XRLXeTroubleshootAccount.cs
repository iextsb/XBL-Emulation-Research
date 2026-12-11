using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeTroubleshootAccount : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        public ushort ReservedBytesLength;
        [WireInfo(SizeParam="ReservedBytesLength")]
        public byte[] ReservedBytes;
        
        public XRLXeTroubleshootAccount()
        {
            this.MachinePuid = MachineEditor.CreateNew().Id;
            this.Slot.titleId = XOn.XENON_DASH_TITLE_ID;
            this.Slot.SetClientType(FakeSG.CSGInfo.ClientType.Xenon);
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeTroubleshootAccount.ashx";
        }

        public bool Execute(out XRLXeTroubleshootAccountResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeTroubleshootAccountResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeTroubleshootAccountResponse Response)
        {
            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";
            
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeTroubleshootAccountResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeTroubleshootAccountResponse : XRLPayload
    {
        public int NewTOS;
        public int NameChangeRequired;
        public int Downgraded;
        public DateTime SuspendedUntil = DateTime.UtcNow;
        public ushort TotalDaysSuspended;
        public DateTime VoiceBannedUntil = DateTime.UtcNow;
        public ushort TotalDaysVoiceBanned;
        public uint BillingHR;        
        [WireInfo(MinSchemaVersion = "5.1")] 
        public int userPassportInvalid;
        [WireInfo(MinSchemaVersion = "5.1")]
        public int ownerPassportInvalid;
        [WireInfo(MinSchemaVersion = "9.0")]
        public int GamertagRecycled;
        [WireInfo(Max = 1024)]
        public ushort ReservedBytesLength;
        [WireInfo(SizeParam = "ReservedBytesLength")]
        public byte[] ReservedBytes;
    }
}
