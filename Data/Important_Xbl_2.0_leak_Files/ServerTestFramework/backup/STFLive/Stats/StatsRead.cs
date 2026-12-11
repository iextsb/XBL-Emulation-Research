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
	/// Summary description for StatsRead.
	/// </summary>
	public class StatsSpec : WireData
	{
		public uint ViewId;
		public uint ColumnIdsLen = 0;
		public ushort[] ColumnIds = null;

		public StatsSpec(uint view ,ushort[] columns)
		{
			ViewId= view;
			ColumnIds=columns;

		}

		public StatsSpec(uint view ,uint columncount,ushort[] columns)
		{
			ViewId= view;
			ColumnIdsLen=columncount;
			ColumnIds=columns;
			this.ManualArraySize=true;

		}
	}

	public class StatsReadRequest : XRLPayload
	{
		public uint TitleId;
		public uint UsersLen;
		public ulong[] Users = null;
		public uint SpecsLen;
		public StatsSpec[] Specs = null;

		public StatsReadRequest(uint title, ulong[] puids ,StatsSpec[] statspecs)
		{
			TitleId=title;
			Users=puids;
			Specs=statspecs;

		}

		public StatsReadRequest(uint title,uint usercount, ulong[] puids ,uint speccount,StatsSpec[] statspecs)
		{
			TitleId=title;
			UsersLen=usercount;
			Users=puids;
			SpecsLen=speccount;
			Specs=statspecs;
			this.ManualArraySize=true;

		}

		protected override string GetServiceName()
		{
			return "/xstats/xstatread.ashx";
		}
		
		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);
			Slot.SetClientType(CSGInfo.ClientType.Xenon);
			
			ManualSlotSetup=true;
		}

		

		new public StatsReadResponse Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
			ManualPopulateSlot();
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
			// create a streem here and then read all data;
			StatsReadResponse readResp = (StatsReadResponse)new StatsReadResponse().ReadBytes(XErr,xAct.ResponseContents);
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


	}


	public class StatsReadResponse : WireData
	{
		public uint xResult =0;
		public uint ResultsLen = 0;
		public StatsResultSet[] Results = null;

		public StatsReadResponse ReadBytes(uint XErr,byte[]  Respdata)
		{
			xResult = XErr;
			if(XResult.Succeeded(XErr))
			{

				MemoryStream RespStream = new MemoryStream(Respdata);
				BinaryReader reader = new BinaryReader(RespStream);
				ResultsLen= reader.ReadUInt32();
				Results = new StatsResultSet[ResultsLen];
				for(int count =0 ; count< ResultsLen; count++ )
				{
					Results[count] = (StatsResultSet)new StatsResultSet().ReadStream(RespStream);
					
				}
					
			}
			return this;
		}
	}


	public class StatsResultSet : WireData
	{
		public ulong ViewId;
		public uint ViewSize = 0;
		public uint RowsLen = 0;
		public StatsRow[] Rows = null;
	}

	public class StatsRow : WireData
	{
		public ulong Puid = 0;
		public uint  Rank   = 0;
		public ulong Rating = 0;
		public uint GamerTagLen= 0;
		public string GamerTag = null;
		public uint ColumnsLen = 0;
		public XrlSubAttr[] Columns = null;

		public override WireData ReadStream(BinaryReader binaryReader)
		{
			Puid= binaryReader.ReadUInt64();
			Rank= binaryReader.ReadUInt32();
			Rating=binaryReader.ReadUInt64();
			GamerTagLen=binaryReader.ReadUInt32();
			byte[] rawBytes = binaryReader.ReadBytes( (int)GamerTagLen );
			GamerTag = utf8.GetString( rawBytes );
			ColumnsLen=binaryReader.ReadUInt32();
			Columns = new XrlSubAttr[ColumnsLen];
			for(int count=0;count<ColumnsLen;count++)
			{
				Columns[count]= (XrlSubAttr)new XrlSubAttr(true).ReadStream(binaryReader);
			}

			return this;
		}
	}




}
