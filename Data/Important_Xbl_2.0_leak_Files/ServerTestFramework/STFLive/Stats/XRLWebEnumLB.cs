using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.LiveService.Stats.Util;
using ServerTestFramework.Utilities;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Stats
{
	/// <summary>
	///
	/// </summary>
	public class XRLWebEnumLB:XRLPayload
	{
		public uint		TitleId;
		public uint		LBId;
		public ulong	PivotOrPageStart;
		public byte		IsPivotUser;
		public uint		PageSize;

		public XRLWebEnumLB(uint titleId,uint lbid,ulong pivot_pagestart,byte isPivotUser,uint pageSize)
		{
			TitleId = titleId;
			LBId = lbid;
			PivotOrPageStart = pivot_pagestart;
			IsPivotUser =isPivotUser;
			PageSize = pageSize;
			ServiceId=XOService.Stats;
		}

		protected override string GetServiceName()
		{
			return "/xstats/xstatswebenumlb.ashx";
		}


		public XRLWebEnumLBResponse ExecuteNull()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			//WriteStream( reqStream );
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd_int),reqStream);

			XRLWebEnumLBResponse EnumLBResp = (XRLWebEnumLBResponse)new XRLWebEnumLBResponse().ReadBytes(XErr,xAct.ResponseContents);
			return EnumLBResp;

		}

		public XRLWebEnumLBResponse Execute(int NoOfBytesToWrite)
		{
			// Prepare request

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			MemoryStream reqModStream= new MemoryStream( 512 );
			reqModStream.Write(reqStream.GetBuffer(),0,(int)(reqStream.Length-NoOfBytesToWrite));
			bool bRet = this.InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd_int),reqModStream);

			XRLWebEnumLBResponse EnumLBResp = (XRLWebEnumLBResponse)new XRLWebEnumLBResponse().ReadBytes(XErr,xAct.ResponseContents);
			return EnumLBResp;

		}

		new public XRLWebEnumLBResponse Execute()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd_int),reqStream);

			XRLWebEnumLBResponse EnumLBResp = (XRLWebEnumLBResponse)new XRLWebEnumLBResponse().ReadBytes(XErr,xAct.ResponseContents);
			return EnumLBResp;

		}
		public uint ExecuteStress()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd_int),reqStream);

			//XRLWebEnumLBResponse EnumLBResp = (XRLWebEnumLBResponse)new XRLWebEnumLBResponse().ReadBytes(XErr,xAct.ResponseContents);
			return xAct.XErr;

		}
	}


	public class XRLWebEnumLBResponse:XRLResponse
	{
		public uint uiLbSize=0;
		public ulong ulLastResetTime;
		public uint RepUserLBLen=0;
		public WebEnumLBUserdata[] RepUserLB;

		public XRLWebEnumLBResponse()
		{

		}

		public XRLWebEnumLBResponse ReadBytes(uint XErr ,byte[]  Respdata)
		{
			base.xResult = XErr;
			if(XResult.Succeeded(XErr))
			{
				MemoryStream RespStream = new MemoryStream(Respdata);
				BinaryReader _reader= new BinaryReader(RespStream);

				uiLbSize = _reader.ReadUInt32();
				ulLastResetTime = _reader.ReadUInt64();
				RepUserLBLen =_reader.ReadUInt32();


				RepUserLB = new WebEnumLBUserdata[RepUserLBLen];
				for(int count =0 ; count< RepUserLBLen; count++ )
				{
					RepUserLB[count] = (WebEnumLBUserdata)new WebEnumLBUserdata().ReadStream(RespStream);
					//RespData[count]= new GetResponseData().
				}

			}
			return this;
		}


	}
}
