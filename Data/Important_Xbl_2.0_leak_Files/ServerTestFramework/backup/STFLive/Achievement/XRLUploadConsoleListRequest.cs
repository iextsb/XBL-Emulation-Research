using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using xonline.common.config;
using xonline.common.service;
using ServerTestFramework;
using System.Net;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.UserSettings;
using ServerTestFramework.LiveService.FakeSG;


namespace ServerTestFramework.LiveService.UploadConsoleList
{
    public class ConsoleIdData : WireData
    {
        [WireInfo(ArraySize = 5)]
        public byte[] ConsoleId = null;

        public ConsoleIdData()
        {

        }
        // Useful for tests creating these
        public ConsoleIdData(byte[] ConsoleId)
        {
            this.ConsoleId = ConsoleId;
        }

        // Used for displaying the consoleId in output strings mostly
        public static ulong GetDecimalValue(byte[] consoleIdBytes)
        {
            if (consoleIdBytes == null)
            {
                return 0;
            }

            ulong result = 0;
            for (int i = consoleIdBytes.Length - 1; i >= 0; --i)
            {
                result = (result << 8) + consoleIdBytes[i];
            }
            return result;
        }

    }

	public class XRLUploadConsoleListRequest : XRLPayload
	{
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserId = 0;
        
        public ConsoleIdData UploadingConsoleId = new ConsoleIdData();
        public ConsoleIdData SigningConsoleId = new ConsoleIdData();

        // should come from STF.common.service.XOn.XONLINE_MAX_CONSOLE_AUDIT_LIST
        // but STFLive keeps looking in ServerTestFramework.STF.common... which is wrong
        [WireInfo(Max = 100)]
        public byte ConsoleCount = 0;

        [WireInfo(SizeParam = "ConsoleCount")]
        public ConsoleIdData[] ConsoleIdList = null;

        // Empty, need to set in test, rejected by the service API because consoleList is empty
        public XRLUploadConsoleListRequest()
        {

        }

        // Simple for saying the upload, signing and console list is same consoleid
        public XRLUploadConsoleListRequest(ulong puid, byte[] consoleId)
        {
            UserId = puid;
            UploadingConsoleId.ConsoleId = consoleId;
            SigningConsoleId.ConsoleId = consoleId;
            ConsoleCount = 1;
            ConsoleIdData consoleList = new ConsoleIdData();
            consoleList.ConsoleId = consoleId;
            ConsoleIdList = new ConsoleIdData[] { consoleList };
        }

        // Most flexible for specifying the upload consoleid, signing consoleid
        // and the Console List being Sync'ed
        public XRLUploadConsoleListRequest(ulong puid, byte[] uploadingconsoleId, byte[] signingconsoleId, ConsoleIdData [] consoleList)
        {
            UserId = puid;
            UploadingConsoleId.ConsoleId = uploadingconsoleId;
            SigningConsoleId.ConsoleId = signingconsoleId;
            ConsoleCount = (byte)consoleList.Length;
            ConsoleIdList = new ConsoleIdData[consoleList.Length];
            ConsoleIdList = consoleList;
        }

        // Need to have this request which has no response size expected
        // which is not a standard API we normally have
        public uint PostXRLUploadConsoleListRequest(ulong user, XRLUploadConsoleListRequest req, CSGInfo.ClientType client)
        {
            uint hr;
            
            // FakeSG stuff
            CSGInfo slot = GlobalFakeSG.FakeSG.GetSlot();
            //Set the client type passed in 
            slot.SetClientType(client);
            slot.titleId = XOn.XENON_DASH_TITLE_ID;  //not sure this is required
            slot.userPuid0 = user;

            //MemoryStream reqStream = new MemoryStream(req., 0, requestData.Length, true, true);
            MemoryStream reqStream = new MemoryStream();
            req.WriteStream( reqStream );

            string uri = "POST " + GetServiceName() + " HTTP/1.0\r\n";

            WebHeaderCollection headers = new WebHeaderCollection();
            headers.Add("Content-Type", "xon/" + ((int)XOService.Profile).ToString("x"));
            headers.Add("User-Agent", ((int)XOService.Profile).ToString("x") + "/1.0.4325");
            headers.Add("Content-Length", reqStream.Length.ToString());
            if (req.httpHeader != null)
            {
                headers.Add(req.httpHeader);
            }

            // if no schema version is present, default to be the current schema version
            if (headers["X-Schema-Ver"] == null)
            {
                headers.Add("X-Schema-Ver", WireInfoAttribute.VersionToString(this.SchemaVersion));
            }

            FDTransaction xAct = new FDTransaction();
            xAct.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.profilefd);
            xAct.AppendSGIPPort = false; ;

            string headerString = uri + headers.ToString();
            ASCIIEncoding ascii = new ASCIIEncoding();
            byte[] headerBytes = ascii.GetBytes(headerString);

            bool retValue = xAct.Execute(headerBytes, reqStream, ref slot);

            hr = xAct.XErr;

            if (!retValue && HResult.Succeeded(hr))
            {
                throw new Exception("PostXRLUploadConsoleListRequest: failed request: " + headerString);
            }

            return hr;
        }

        protected override string GetServiceName()
        {
            return "/xstats/uploadconsoleauditlist.ashx";
        }
	}
}
