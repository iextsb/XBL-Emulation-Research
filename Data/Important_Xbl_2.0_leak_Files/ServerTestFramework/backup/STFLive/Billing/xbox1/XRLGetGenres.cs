using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;


/* Wire protocol:
	public class GetGenresRequest : XRLObject2
    {
        public int productType;
        public string Xrl
        {
            get 
            { 
                return "/xbos/GetGenres.ashx"; 
            }
        }
    } 
	
	public class GetGenresResponse : XRLObject2
    {
        public ushort genresReturned = 0;
        [WireInfo(SizeParam="genresReturned")]
        public GenreInfo [] genres;
    }

    public class GenreInfo : XRLObject2
    {
        public int genreId = 0;
        public ushort genreNameLength = 0;
        [WireInfo(SizeParam="genreNameLength")]
        public string genreName = "";
        public ushort genreResourceLength = 0;
        [WireInfo(SizeParam="genreResourceLength")]
        public string resourceName = "";
    }
*/

namespace ServerTestFramework.LiveService.Billing
{
	public class XRLGetGenres 
	{
		public class XRLGetGenresRequest : XRLPayload
		{
			public int ProductType = 0;

			protected override string GetServiceName()
			{
				return "/xbos/GetGenres.ashx";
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


		public class XRLGetGenresResponse : XRLPayload
		{

		}
	}
}

