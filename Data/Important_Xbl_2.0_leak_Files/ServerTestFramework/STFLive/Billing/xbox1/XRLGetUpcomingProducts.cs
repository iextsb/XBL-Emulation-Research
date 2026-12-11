using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;


/* Wire protocol:
	public class GetUpcomingProductsRequest : XRLObject2
    {
        public int LCID;
        public int productTypeId;
        public DateTime currentDate;
        public uint daysBefore;
        public uint daysAfter;
        public string Xrl
        {
            get 
            { 
                return "/xbos/GetUpcomingProducts.ashx"; 
            }
        }
    }

    public class GetUpcomingProductsResponse : XRLObject2
    {
        public int productsReturned = 0;
        [WireInfo(SizeParam="productsReturned")]
        public GetUpcomingProductsInfo [] products;
    }    

    public class GetUpcomingProductsInfo : XRLObject2
    {
        public int productId;
        public ushort titleLength;
        [WireInfo(SizeParam="titleLength")]
        public string title;
        public ushort shortTitleLength;
        [WireInfo(SizeParam="shortTitleLength")]
        public string shortTitle;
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
        public ushort productUrlLength;
        [WireInfo(SizeParam="productUrlLength")]
        public string productUrl;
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
	public class XRLGetUpcomingProducts 
	{
		public class XRLGetUpcomingProductsRequest : XRLPayload
		{
			public int LCID = 0;
			public int ProductTypeId = 0;
			public DateTime CurrentDate = DateTime.UtcNow;
			public uint DaysBefore = 0;
			public uint DaysAfter = 0;

			protected override string GetServiceName()
			{
				return "/xbos/GetUpcomingProducts.ashx";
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


		public class XRLGetUpcomingProductsResponse : XRLPayload
		{

		}
	}
}


