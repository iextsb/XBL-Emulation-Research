using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;


/* Wire protocol:
	public class GetRatingsRequest : XRLObject2
    {
        public int LCID;
        public string Xrl
        {
            get 
            { 
                return "/xbos/GetRatings.ashx"; 
            }
        }
    }

    public class GetRatingsResponse : XRLObject2
    {
        public ushort ratingsReturned = 0;
        [WireInfo(SizeParam="ratingsReturned")]
        public RatingInfo [] ratings;
    }

    public class RatingInfo : XRLObject2
    {
        public int ratingId;
        public int ratingOrder;
        public ushort ratingNameLength;
        [WireInfo(SizeParam="ratingNameLength")]
        public string ratingName;
        public ushort ratingResourceLength;
        [WireInfo(SizeParam="ratingResourceLength")]
        public string resourceName;
    }
 */

namespace ServerTestFramework.LiveService.Billing
{
	public class XRLGetRatings 
	{
		public class XRLGetRatingsRequest : XRLPayload
		{
			public int LCID = 0;

			protected override string GetServiceName()
			{
				return "/xbos/GetRatings.ashx";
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


		public class XRLGetRatingsResponse : XRLPayload
		{

		}
	}
}

