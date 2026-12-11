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
	/// StatsEnumByUserRequest
	/// </summary>
	/// <param name="TitleId">Title ID</param>
	/// <param name="UserId">User id for beginning of page</param>
	/// <param name="PageSize">Count of max rows to retrieve for enum</param>
	/// <param name="Spec">Query spec</param>
	/// <returns>StatsReadResponse</returns>
	/// <remarks>
	/// Enumerate list of users starting with specified user id and
	/// including up to the number of rows specified by page size
	/// </remarks>
	public class StatsEnumByUserRequest : XRLPayload
	{
		public uint  TitleId  = 0;
		public ulong UserId   = 0;
		public uint  PageSize = 0;
		public uint  SpecsLen = 0;
		public StatsSpec[] Specs = null;

		public StatsEnumByUserRequest(uint title , ulong puid , uint psize,StatsSpec spec)
		{
			TitleId= title;
			UserId=puid;
			PageSize=psize;
			Specs =new StatsSpec[]{spec};
		}

		public StatsEnumByUserRequest(uint title , ulong puid , uint psize,StatsSpec[] specs)
		{
			TitleId= title;
			UserId=puid;
			PageSize=psize;
			Specs =specs;
		}


		protected override string GetServiceName()
		{
			return "/xstats/xstatenumbyuser.ashx";
		}

		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);
			Slot.SetClientType(CSGInfo.ClientType.Xenon);
			
			ManualSlotSetup=true;
		}

		public uint ExecuteStress()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
			ManualPopulateSlot();
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
			// create a streem here and then read all data;
			return xAct.XErr;
				
		}

		new public StatsEnumResponse Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
			ManualPopulateSlot();
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
			// create a streem here and then read all data;
			StatsEnumResponse readResp = (StatsEnumResponse)new StatsEnumResponse().ReadBytes(XErr,xAct.ResponseContents);
			return readResp;
				
		}
	}

	/// <summary>
	/// StatsEnumByRankRequest
	/// </summary>
	/// <param name="TitleId">Title ID</param>
	/// <param name="Rank">Rank value for beginning of page</param>
	/// <param name="PageSize">Count of max rows to retrieve for enum</param>
	/// <param name="Spec">Query spec</param>
	/// <returns>StatsReadResponse</returns>
	/// <remarks>
	/// Enumerate list of users starting with specified rank and
	/// including up to the number of rows specified by page size
	/// </remarks>
	public class StatsEnumByRankRequest : XRLPayload
	{
		public uint  TitleId  = 0;
		public ulong Rank     = 0;
		public uint  PageSize = 0;
		public uint  SpecsLen = 0;
		public StatsSpec[] Specs = null;

		public StatsEnumByRankRequest(uint title , ulong rank , uint psize,StatsSpec spec)
		{
			TitleId= title;
			Rank=rank;
			PageSize=psize;
			Specs =new StatsSpec[]{spec};
		}

		public StatsEnumByRankRequest(uint title , ulong rank , uint psize,StatsSpec[] specs)
		{
			TitleId= title;
			Rank=rank;
			PageSize=psize;
			Specs =specs;
		}

		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);
			Slot.SetClientType(CSGInfo.ClientType.Xenon);
			
			ManualSlotSetup=true;
		}

		new public StatsEnumResponse Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
			ManualPopulateSlot();
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
			// create a streem here and then read all data;
			StatsEnumResponse readResp = (StatsEnumResponse)new StatsEnumResponse().ReadBytes(XErr,xAct.ResponseContents);
			return readResp;
				
		}

		public uint ExecuteStress()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
			ManualPopulateSlot();
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
			// create a streem here and then read all data;
			return xAct.XErr;
				
		}

		protected override string GetServiceName()
		{
			return "/xstats/xstatenumbyrank.ashx";
		}
	}

	/// <summary>
	/// StatsEnumByRatingRequest
	/// </summary>
	/// <param name="TitleId">Title ID</param>
	/// <param name="Rating">Rating for beginning of page</param>
	/// <param name="PageSize">Count of max rows to retrieve for enum</param>
	/// <param name="Spec">Query spec</param>
	/// <returns>StatsReadResponse</returns>
	/// <remarks>
	/// Enumerate list of users starting with specified rating and
	/// including up to the number of rows specified by page size
	/// </remarks>
	public class StatsEnumByRatingRequest : XRLPayload
	{
		public uint  TitleId  = 0;
		public ulong Rating   = 0;
		public uint  PageSize = 0;
		public uint  SpecsLen = 0;
		public StatsSpec[] Specs = null;

		public StatsEnumByRatingRequest(uint title , ulong rating , uint psize,StatsSpec spec)
		{
			TitleId= title;
			Rating=rating;
			PageSize=psize;
			Specs =new StatsSpec[]{spec};
		}

		public StatsEnumByRatingRequest(uint title , ulong rating , uint psize,StatsSpec[] specs)
		{
			TitleId= title;
			Rating=rating;
			PageSize=psize;
			Specs =specs;
		}


		protected override string GetServiceName()
		{
			return "/xstats/xstatenumbyrating.ashx";
		}
		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);
			Slot.SetClientType(CSGInfo.ClientType.Xenon);
			
			ManualSlotSetup=true;
		}

		new public StatsEnumResponse Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
			ManualPopulateSlot();
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
			// create a streem here and then read all data;
			StatsEnumResponse readResp = (StatsEnumResponse)new StatsEnumResponse().ReadBytes(XErr,xAct.ResponseContents);
			return readResp;
				
		}

		//ExecutStress
		public uint ExecuteStress()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
			ManualPopulateSlot();
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
			// create a streem here and then read all data;
			return xAct.XErr;
				
		}
	}



	public class StatsEnumResponse : WireData
	{

		public uint xResult =0;
		public ushort ResultLen = 0;
		public StatsResultSet[] Result = null;

		public StatsEnumResponse ReadBytes(uint XErr,byte[]  Respdata)
		{
			xResult = XErr;
			if(XResult.Succeeded(XErr))
			{
				MemoryStream RespStream = new MemoryStream(Respdata);
				BinaryReader reader = new BinaryReader(RespStream);
				ResultLen = reader.ReadUInt16();
				Result= new StatsResultSet[ResultLen];
				for(int i=0;i<ResultLen;i++)
				{
					Result[i] = (StatsResultSet)new StatsResultSet().ReadStream(RespStream);
				}
			}
			return this;
		}
	}

	
}
