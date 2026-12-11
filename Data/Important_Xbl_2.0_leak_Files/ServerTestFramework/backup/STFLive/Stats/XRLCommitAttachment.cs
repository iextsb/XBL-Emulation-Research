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
	public class XRLCommitAttachment:XRLPayload
	{
		public uint Titleid;
		public uint AttSize;
		public uint AttSizeUnComp;
		public ushort PathNameLen;
		public ushort SetRefDataLen;
		public byte[] PathName;
		public SetDataReference[] SetRefData;
		bool Truncate= false;

		public XRLCommitAttachment(uint title,uint SizeOfAtt,uint SizeOfAttUncomp, ushort PathLen,byte[] Path,ushort RefLen,SetDataReference[] RefData)
		{
			Titleid =title;
			AttSize =SizeOfAtt;
			AttSizeUnComp=SizeOfAttUncomp;
			PathNameLen=PathLen;
			SetRefDataLen=RefLen;
			PathName=Path;
			SetRefData=RefData;
			ServiceId=XOService.Stats;

		}
		public XRLCommitAttachment(uint title,uint SizeOfAtt,uint SizeOfAttUncomp, ushort PathLen,byte[] Path,ushort RefLen,SetDataReference[] RefData ,bool truncate)
		{
			Titleid =title;
			AttSize =SizeOfAtt;
			AttSizeUnComp=SizeOfAttUncomp;
			PathNameLen=PathLen;
			SetRefDataLen=RefLen;
			PathName=Path;
			SetRefData=RefData;
			Truncate=truncate;
			ServiceId=XOService.Stats;

		}

		protected override string GetServiceName()
		{
			return "/xstats/xstatscommitatt.ashx";
		}

		protected void WriteTruncatedStream(MemoryStream reqStream)
		{
			BinaryWriter bWriter= new BinaryWriter(reqStream);
			bWriter.Write(Titleid);
			bWriter.Write(AttSize);
			bWriter.Write(AttSizeUnComp);
			bWriter.Write(PathNameLen);
			bWriter.Write(SetRefDataLen);

		}

		new public XRLResponse Execute()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			if(Truncate==true)
			{
				WriteTruncatedStream(reqStream);
			}
			else
			{
				WriteStream(reqStream);
			}

			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			//if(bRet)
			{
				XRLResponse resp = new XRLResponse(XErr);
				return resp;
			}

			//return( null );

		}

	}



	public class XRLResponse
	{
		public uint xResult =0;
		public XRLResponse()
		{
		}
		public XRLResponse(uint err)
		{
			xResult = err;
		}
	}
}
