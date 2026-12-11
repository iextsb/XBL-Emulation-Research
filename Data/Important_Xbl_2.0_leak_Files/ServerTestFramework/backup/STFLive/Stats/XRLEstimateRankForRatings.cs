using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using System.Threading;
using System.ComponentModel;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.LiveService.Stats.Util;
using xonline.common.config;
using ServerTestFramework.LiveService.FakeSG;

namespace ServerTestFramework.LiveService.Stats
{
	/// <summary>
	/// Summary description for XRLEstimateRankForRatings.
	/// </summary>
    public class StatsEstimateRankRequestStruct:WireData
    {
        public int   m_nLbId = 0;
        public ulong m_ulRating = 0;
        public StatsEstimateRankRequestStruct(int lbid, ulong rating)
        {
            m_nLbId =lbid;
            m_ulRating=rating;
        }
    }
    
    public class StatsEstimateRankForRatingsRequest:XRLPayload
    {
        public int  m_nTitleId = 0;

       
        public uint m_uRatingRequestCount = 0;

        [WireInfo(SizeParam="m_uRatingRequestCount")]
        public StatsEstimateRankRequestStruct[] m_arrRatingStruct = null;

        protected override string GetServiceName()
        {
            return "/xstats/xstatestimaterankforratings.ashx";
        }

        new public StatsEstimateRankForRatingsResponse Execute()
        {
            // Prepare request
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );
            bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

            StatsEstimateRankForRatingsResponse RankForRatingsResponse = (StatsEstimateRankForRatingsResponse)new StatsEstimateRankForRatingsResponse().ReadBytes(XErr,xAct.ResponseContents);
             return RankForRatingsResponse;

        }

        public uint ExecuteStress()
        {
            // Prepare request
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);
            bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd), reqStream);

            return XErr;

        }


    }

    public class StatsEstimateRankForRatingsResponse:XRLResponse
    {
        
        public uint m_uRankForRatingReplyCount = 0;
       
        public uint[] m_arruiRankForRating = null;

        public StatsEstimateRankForRatingsResponse ReadBytes(uint XErr ,byte[]  Respdata)
        {
            base.xResult = XErr;
            if(XResult.Succeeded(XErr))
            {

                MemoryStream RespStream = new MemoryStream(Respdata);
                BinaryReader _reader= new BinaryReader(RespStream);
                m_uRankForRatingReplyCount =  _reader.ReadUInt32();

                m_arruiRankForRating = new uint[m_uRankForRatingReplyCount];

                for(int i=0;i<m_uRankForRatingReplyCount;i++)
                {
                    m_arruiRankForRating[i]= _reader.ReadUInt32();
                }


            }
            return this;
        }

       
    }

}
