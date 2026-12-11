using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;


/* Wire protocol:
	public class GetProductAssetsRequest : XRLObject2
    {
        public int productId;
        public int LCID;
        public int assetTypeId;
        public string Xrl
        {
            get 
            { 
                return "/xbos/GetProductAssets.ashx"; 
            }
        }
    }

    public class GetProductAssetsResponse : XRLObject2
    {
        public int assetsReturned = 0;
        [WireInfo(SizeParam="assetsReturned")]
        public AssetInfo [] assets;
    }    

    public class AssetInfo : XRLObject2
    {
        public ushort nameLength;
        [WireInfo(SizeParam="nameLength")]
        public string name;
        public ushort CMSGuidLength;
        [WireInfo(SizeParam="CMSGuidLength")]
        public string CMSGuid;
        public ushort ThumbnailCMSGuidLength;
        [WireInfo(SizeParam="ThumbnailCMSGuidLength")]
        public string ThumbnailCMSGuid;
    }
 */

namespace ServerTestFramework.LiveService.Billing
{
	public class XRLGetProductAssets 
	{
		public class XRLGetProductAssetsRequest : XRLPayload
		{
			public int ProductId = 0;
			public int LCID = 0;
			public int AssetTypeId = 0;

			protected override string GetServiceName()
			{
				return "/xbos/GetProductAssets.ashx";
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


		public class XRLGetProductAssetsResponse : XRLPayload
		{

		}
	}
}

