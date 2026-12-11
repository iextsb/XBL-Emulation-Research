using System;
using System.IO;
using ServerTestFramework;
using System.Net;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserSettings
{
	public class ContextString : WireData
	{
		public uint ContextId;
		public uint NameLen;
		public string Name;
	}    
    
	public class ContextEnumRequest : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint TitleId;
		public uint ContextId;
		public ushort LocaleId;
		public uint StartingIndex;
		public uint MaxContexts;

		public ContextEnumRequest(uint title,uint CId,ushort locale,uint stIdx,uint Len)
		{
			TitleId =title;
			ContextId =CId;
			LocaleId =locale;
			StartingIndex=stIdx;
			MaxContexts=Len;


		}
        
		protected override string GetServiceName()
		{
			return "/xstats/contextenum.ashx";
		}

		public new ContextEnumResponse Execute()
		{

			ContextEnumResponse resp= null;

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			
			ManualPopulateSlot();
			bool bRet=InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			if( (xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)) )
			{
				if (xAct.ResponseContents.Length>0)
					resp = (ContextEnumResponse)new ContextEnumResponse().ReadBytes(xAct.ResponseContents);

			}
			else
			{
				resp = (ContextEnumResponse)new ContextEnumResponse();
				resp.XError=xAct.XErr;
			}


			return resp;


		}
        
            
	}
    
	public class ContextEnumResponse : WireData
	{
		public uint TotalContexts;
       	public uint ContextsLen;
		public ContextString[] Contexts;

		[WireInfo(Serialize=false)]
		public uint XError;
	}
        
}
