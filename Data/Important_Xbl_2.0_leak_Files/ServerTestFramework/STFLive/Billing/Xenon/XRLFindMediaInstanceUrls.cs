using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLFindMediaInstanceUrls: XRLPayload
    {
        public uint mediaInstanceIdCount;

        [WireInfo(SizeParam="mediaInstanceIdCount")]
        public Guid[] mediaInstanceIds;

        public XRLFindMediaInstanceUrls()
        {
            // setup some default values
        }

        protected override string GetServiceName()
        {
            return "/xbos/FindMediaInstanceUrls.ashx";
        }

        public bool Execute(out XRLFindMediaInstanceUrlsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLFindMediaInstanceUrlsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLFindMediaInstanceUrlsResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response = null;
 
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLFindMediaInstanceUrlsResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }

        public string Xrl
        {
            get
            {
                return "/xbos/FindMediaInstanceUrls.ashx";
            }
        }
    }

    public enum MediaUrlType : int
    {
        Video               = 1,
        VideoChapter        = 2,    // unsupported by XBOX client
        SAMI                = 3,
        Image               = 4,
        Music               = 5,
        GameContent         = 6
    }

    public class TypedMediaUrl : WireData
    {
        // We can't serialize enumerations, but we can just add an accessor to convert 
        // it automatically for us
        public int type;

        public MediaUrlType Type
        {
            get { return (MediaUrlType)type; }
        }

        public uint length;
        
        [WireInfo(SizeParam="length")]
        public string url;
    }

    public class MediaInstanceUrl : WireData
    {
        [WireInfo(MinSchemaVersion = "4.1")]
        public Guid mediaId;

        public Guid mediaInstanceId;
        
        public uint fileCount;

        [WireInfo(SizeParam="fileCount")]
        public TypedMediaUrl[] urls;
    }

    public class XRLFindMediaInstanceUrlsResponse : XRLPayload
    {
        public uint mediaInstanceIdCount;

        [WireInfo(SizeParam="mediaInstanceIdCount")]
        public MediaInstanceUrl[] mediaInstanceUrls;
    }

    
}
