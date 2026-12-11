using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;


/* Wire protocol:
	public class GetProductInfoRequest : XRLObject2
    {
        public int productId;
        public int LCID;
        public string Xrl
        {
            get 
            { 
                return "/xbos/GetProductInfo.ashx"; 
            }
        }
    }

    public class GetProductInfoResponse : XRLObject2
    {
        public ushort imageCMSGuidLength;
        [WireInfo(SizeParam="imageCMSGuidLength")]
        public string imageCMSGuid;
        public ushort titleLength;
        [WireInfo(SizeParam="titleLength")]
        public string title;
        public uint descriptionLength;
        [WireInfo(SizeParam="descriptionLength")]
        public string description;        
        public ushort developerLength;
        [WireInfo(SizeParam="developerLength")]
        public string developer;        
        public ushort developerUrlLength;
        [WireInfo(SizeParam="developerUrlLength")]
        public string developerUrl;
        public ushort publisherLength;
        [WireInfo(SizeParam="publisherLength")]
        public string publisher;        
        public ushort publisherUrlLength;
        [WireInfo(SizeParam="publisherUrlLength")]
        public string publisherUrl;        
        public ushort manufacturerLength;
        [WireInfo(SizeParam="manufacturerLength")]
        public string manufacturer;        
        public ushort manufacturerUrlLength;
        [WireInfo(SizeParam="manufacturerUrlLength")]
        public string manufacturerUrl;
        public bool platinumHit;
        public bool XboxExclusive;
        public double price;
        public int genre;
        public ushort genreNameLength;
        [WireInfo(SizeParam="genreNameLength")]
        public string genreName;
        public ushort genreResourceNameLength;
        [WireInfo(SizeParam="genreResourceNameLength")]
        public string genreResourceName;            
        public ushort genreTextLength;
        [WireInfo(SizeParam="genreTextLength")]
        public string genreText;        
        public int rating;
        public ushort ratingNameLength;
        [WireInfo(SizeParam="ratingNameLength")]
        public string ratingName;    
        public ushort ratingResourceNameLength;
        [WireInfo(SizeParam="ratingResourceNameLength")]
        public string ratingResourceName;        
        public ushort ratingDescriptionLength;
        [WireInfo(SizeParam="ratingDescriptionLength")]
        public string ratingDescription;
        public bool XboxSupport;
        public bool Xbox2Support;
        public DateTime releaseDate;
        public ushort releaseDateStringLength;
        [WireInfo(SizeParam="releaseDateStringLength")]
        public string releaseDateString;        
    }
 */

namespace ServerTestFramework.LiveService.Billing
{
	public class XRLGetProductInfo 
	{
		public int ProductId = 0;
		public int LCID = 0;

		public class XRLGetProductInfoRequest : XRLPayload
		{
			protected override string GetServiceName()
			{
				return "/xbos/GetProductInfo.ashx";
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

		public class XRLGetProductInfoResponse : XRLPayload
		{

		}
	}
}

