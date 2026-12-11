using System;
using System.Net;
using System.IO;
using System.Collections;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.LiveService.Stats.StatsDBSim;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Stats
{
	/// <summary>
	/// Summary description for XRLComp.
	/// </summary>
	public class ReqCompCreateLb :XRLPayload
	{
		public uint     _uiTitleId      = 0;
		public uint     _uiTemplateId   = 0;
		public ReqCompCreateLb(uint title,uint tempid)
		{
			_uiTitleId=title;
			_uiTemplateId= tempid;
		}

		protected override string GetServiceName()
		{
			return "/xstats/xstatscompcreatelb.ashx";
		}

		public RepCompCreateLb GetResponse()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );

			WriteStream(reqStream);

			IPEndPoint ippiont=Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd_int);
			bool bRet = InternalExecute(ippiont,reqStream);

			if(XErr != 0)
				throw new StatsException(XErr,"RepCompCreateLb failed");

			RepCompCreateLb resp = (RepCompCreateLb)new RepCompCreateLb().ReadBytes(xAct.ResponseContents);
			return resp;


		}
	}

	public class RepCompCreateLb :WireData
	{
		public uint     _uiLbId     = 0;
	}

	public class ReqCompDeleteLb :XRLPayload
	{
		public uint     _uiTitleId      = 0;
		public uint     _uiLbId         = 0;
		public ReqCompDeleteLb(uint title,uint lbid)
		{
			_uiTitleId= title;
			_uiLbId=lbid;
		}
		protected override string GetServiceName()
		{
			return "/xstats/xstatscompdeletelb.ashx";
		}

		public uint GetResponse()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );

			WriteStream(reqStream);

			IPEndPoint ippiont=Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd_int);
			bool bRet = InternalExecute(ippiont,reqStream);



			if(XErr != 0)
				throw new StatsException(XErr,"RepCompCreateLb failed");

			return 0;


		}



	}

	public class ReqFindRating :XRLPayload
	{
		public uint     _uiTitleId      = 0;
		public uint     _uiLbId         = 0;
		public long     _lRating        = 0;
		public ReqFindRating(uint title,uint lbid,long rating)
		{
			_uiTitleId=title;
			_uiLbId =lbid;
			_lRating=rating;
		}
		protected override string GetServiceName()
		{
			return "/xstats/xstatsfindrating.ashx";
		}

		public RepFindRating GetResponse()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );

			WriteStream(reqStream);

			IPEndPoint ippiont=Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd_int);
			bool bRet = InternalExecute(ippiont,reqStream);

			if(XErr != 0)
				throw new StatsException(XErr,"RepCompCreateLb failed");

			RepFindRating resp = (RepFindRating)new RepFindRating().ReadBytes(xAct.ResponseContents);
			return resp;


		}

	}

	public class RepFindRating :WireData
	{
		public ulong    _ulPuid     = 0;
		public uint     _uiRank     = 0;
		public long     _lRating    = 0;

	}

}
