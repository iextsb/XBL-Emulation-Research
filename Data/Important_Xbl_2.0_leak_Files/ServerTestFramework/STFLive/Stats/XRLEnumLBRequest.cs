using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.LiveService.Stats.Util;
using xonline.common.config;
using xonline.common.service;



namespace ServerTestFramework.LiveService.Stats
{
	/// <summary>
	///
	/// </summary>
	public class XRLEnumLBRequest:XRLPayload
	{
		public uint		TitleId;
		public uint		LBType;
		public ulong	Pivot;
		public byte		IsPivotUser;
		public uint		PageSize;
		public uint		AttribIdLen=0;
		public ushort[]	AttribId = null;


		public XRLEnumLBRequest(uint titleId,uint lBType,ulong pivot,byte isPivotUser,uint pageSize,ushort[] AttribIds)
		{
			ServiceId=XOService.Stats;
			TitleId = titleId;
			LBType = lBType;
			Pivot = pivot;
			IsPivotUser =isPivotUser;
			PageSize = pageSize;
			AttribIdLen = (uint)AttribIds.Length;
			AttribId = AttribIds;

		}

		public XRLEnumLBRequest(uint titleId,uint lBType,ulong pivot,byte isPivotUser,uint pageSize,uint attrCount,int SpecialAttMask)
		{
			ServiceId=XOService.Stats;
			TitleId = titleId;
			LBType = lBType;
			Pivot = pivot;
			IsPivotUser =isPivotUser;
			PageSize = pageSize;
			AttribIdLen = attrCount;
			AttribId = new ushort[AttribIdLen];

			ushort addattr=1;
			for (uint index=0;index <attrCount;index++)
			{
				if((SpecialAttMask & SpecialAttribMask.AttachmentPathName) == SpecialAttribMask.AttachmentPathName)
				{
					AttribId[index] = SpecialAttrib.AttachmentPathName;
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentPathName);
				}
				else if((SpecialAttMask & SpecialAttribMask.AttachmentSize) == SpecialAttribMask.AttachmentSize)
				{
					AttribId[index] = SpecialAttrib.AttachmentSize;
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.AttachmentSize);
				}
				else if((SpecialAttMask & SpecialAttribMask.Nickname) == SpecialAttribMask.Nickname)
				{
					AttribId[index] = SpecialAttrib.Nickname;
					SpecialAttMask = SpecialAttMask & (~SpecialAttribMask.Nickname);
				}
				else
				{

					AttribId[index]= addattr;
					addattr++;
				}
				//}

			}


		}

		protected override string GetServiceName()
		{
			return "/xstats/xstatsenumlb.ashx";
		}


		public uint ExecuteStress()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			
			return xAct.XErr;

		}

		public XRLEnumLBResponse ExecuteEx()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			XRLEnumLBResponse EnumLBResp = (XRLEnumLBResponse)new XRLEnumLBResponse().ReadBytes(XErr,xAct.ResponseContents);
			return EnumLBResp;

		}
		new public XRLEnumLBResponse Execute()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			XRLEnumLBResponse EnumLBResp = (XRLEnumLBResponse)new XRLEnumLBResponse().ReadBytes(XErr,xAct.ResponseContents);
			return EnumLBResp;

		}

		public XRLEnumLBResponse Execute(bool shortmessage , bool longmessage)
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			BinaryWriter bwriter = new BinaryWriter(reqStream);
			ulong i=59843243980;

			if(shortmessage)
			{
				bwriter.Write(TitleId);
				bwriter.Write(LBType);
				bwriter.Write(Pivot);
				bwriter.Write(IsPivotUser);
				bwriter.Write(PageSize);
				bwriter.Write(AttribId.Length);
				for(int idx=0;idx<(AttribId.Length-1);idx++)
				{
					bwriter.Write(AttribId[idx]);
				}

			}
			if (longmessage)
			{
				WriteStream( reqStream );
				bwriter.Write(i);

			}
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			XRLEnumLBResponse EnumLBResp = (XRLEnumLBResponse)new XRLEnumLBResponse().ReadBytes(XErr,xAct.ResponseContents);
			return EnumLBResp;

		}
	}

	public class XRLEnumLBResponse:XRLResponse
	{
		public uint uiLbSize=0;
		public uint RepUserLBLen=0;
		public uint AttCount=0;
		public EnumLBUserdata[] RepUserLB;

		public XRLEnumLBResponse()
		{

		}

		public XRLEnumLBResponse ReadBytes(uint XErr ,byte[]  Respdata)
		{
			base.xResult = XErr;
			if(XResult.Succeeded(XErr))
			{
				MemoryStream RespStream = new MemoryStream(Respdata);
				BinaryReader _reader= new BinaryReader(RespStream);

				uiLbSize = _reader.ReadUInt32();
				RepUserLBLen =_reader.ReadUInt32();
				AttCount =_reader.ReadUInt32();

				RepUserLB = new EnumLBUserdata[RepUserLBLen];
				for(int count =0 ; count< RepUserLBLen; count++ )
				{
					RepUserLB[count] = (EnumLBUserdata)new EnumLBUserdata(AttCount).ReadStream(RespStream);
					//RespData[count]= new GetResponseData().
				}

			}
			return this;
		}

	}
}


namespace ServerTestFramework.LiveService.Stats.Util
{



	public class EnumLBUserdata
	{
		public ELBUserHead Userdata;
		public uint AttlistSize;
		public XRLAttList AttList;

		public EnumLBUserdata(uint AttSize)
		{
			AttlistSize = AttSize;
		}

		public EnumLBUserdata ReadStream(Stream stream)
		{
			Userdata = (ELBUserHead)new ELBUserHead().ReadStream(stream);
			AttList = (XRLAttList)new XRLAttList(AttlistSize).ReadStream(stream);
			return  this;
		}

		public class ELBUserHead: WireData
		{
			public ulong UserID;
			public uint Rank;
			public ulong Rating;
			public byte XNameLen;
			public byte NickNameLen;
			public byte[] XName;
			public byte[] NickName;
		}




	}


	public class WebEnumLBUserdata
	{
		public ulong UserID=0;
		public uint Rank=0;
		public ulong Rating=0;
		public byte AttrLen=0;
		public XRLAttList Attr=null;

		public WebEnumLBUserdata()
		{

		}
		public WebEnumLBUserdata ReadStream(Stream stream)
		{
			BinaryReader _reader= new BinaryReader(stream);
			UserID = _reader.ReadUInt64();
			Rank = _reader.ReadUInt32();
			Rating=_reader.ReadUInt64();
			AttrLen=_reader.ReadByte();


			Attr = (XRLAttList)new XRLAttList((uint)AttrLen).ReadStream(stream);
			return this;
		}

	}

}