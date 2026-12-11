using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;


/* Wire protocol:
	public class GetProductFeaturesRequest : XRLObject2
    {
        public int productId;
        public int LCID;
        public string Xrl
        {
            get 
            { 
                return "/xbos/GetProductFeatures.ashx"; 
            }
        }
    }
	
    public class GetProductFeaturesResponse : XRLObject2
    {
        public ushort playersOffline;
        public ushort playersSystemLink;
        public ushort playersLive;
        public int HDTVModeRank;
        public ushort HDTVModeLength;
        [WireInfo(SizeParam="HDTVModeLength")]
        public string HDTVMode;
        public ushort HDTVModeResourceNameLength;
        [WireInfo(SizeParam="HDTVModeResourceNameLength")]
        public string HDTVModeResourceName;
        public bool camera;
        public bool hardDriveEnhanced;
        public bool dolby51;
        public bool liveAware;
        public bool customSoundtrack;
        public bool liveContentDownload;
        public bool userCreatableContent;
        public bool liveMultiplayer;
        public bool multiplayerVersus;
        public bool liveCoOp;
        public bool coOp;
        public bool liveClan;
        public bool memoryUnit;
        public bool liveTournaments;
        public bool peripherals;
        public bool liveScoreboard;
        public bool premiumOffers;
        public bool liveStats;
        public bool systemLink;
        public bool liveVoice;
        public bool XboxSupport;
        public bool Xbox2Support;
        public bool liveMessaging;
        public bool liveVoiceMessaging;
        public bool liveServiceProxy;
    }
 */

namespace ServerTestFramework.LiveService.Billing
{
	public class XRLGetProductFeatures 
	{
		public class XRLGetProductFeaturesRequest : XRLPayload
		{
			public int ProductId = 0;
			public int LCID = 0;

			protected override string GetServiceName()
			{
				return "/xbos/GetProductFeatures.ashx";
			}

			public override bool Execute(IPEndPoint endPoint)
			{
				int class_size = this.Size();
				MemoryStream memory_stream = new MemoryStream(class_size);
				WriteStream(memory_stream);
 
				bool return_value = false;
				return_value = InternalExecute(endPoint, memory_stream);

				if (return_value == true)
				{
					if ((xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)))
					{
						// read the response here
						//m_response = new XRLXeContentDetailsResponse();
						//if (xAct.ResponseContents.Length > 0)
						//	m_response.ReadStream(new MemoryStream(xAct.ResponseContents));
						return_value = true;
					}
				}

				return return_value;
			}
		}


		public class XRLGetProductFeaturesResponse : XRLPayload
		{

		}
	}
}

