using System;
using System.IO;
using ServerTestFramework;
using System.Net;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.UserSettings
{
	/// <summary>
	/// Summary description for XRLEnumTitle.
	/// </summary>
	public class EnumTitlesRequest : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong UserId;
		public ulong ForUserId;
		public ushort LocaleId= 1033;
		public ushort StartingIndex;
		public ushort MaxTitles;
		[WireInfo(Serialize=false)]
		public uint LogonTitle = 0;

		[WireInfo(Serialize=false)]
		public AuthModify Modifyflag = AuthModify.None;

		[WireInfo(Serialize=false)]
		public uint LanguageID = 0;

		[WireInfo(Serialize=false)]
		public uint CountryID = 32;

		//CountryID


		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);
			Slot.titleId=LogonTitle;
			
			if(Modifyflag == AuthModify.Change_Title)
			{
				Slot.titleId+=10;
			}
			else if (Modifyflag == AuthModify.Change_User)
			{
				Slot.userPuid0+=10;
				Slot.userPuid1+=10;
				Slot.userPuid2+=10;
				Slot.userPuid3+=10;

			}
		/*	else if (Modifyflag == AuthModify.Read_Activity_All)
			{
				Slot.SetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING);
			}
			*/
			else if (Modifyflag == AuthModify.Read_Activity_FriendOnly)
			{
				Slot.UnsetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING);
				Slot.SetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY);
			}
			else if (Modifyflag == AuthModify.Read_Activity_None)
			{
				Slot.UnsetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING);
				Slot.UnsetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY);
			}

            Slot.SetRegionInfo(CountryID, LanguageID);

			ManualSlotSetup=true;
		}


		

				
		public EnumTitlesRequest() {}
		public EnumTitlesRequest(ulong userId, ulong forUserId, ushort startingIndex, ushort maxTitles)
		{
			UserId = userId;
			ForUserId = forUserId;
			StartingIndex = startingIndex;
			MaxTitles = maxTitles;
		}
        

		public EnumTitlesRequest(ulong userId, ulong forUserId, ushort startingIndex, ushort maxTitles,ushort Locale)
		{
			LocaleId=Locale;
			UserId = userId;
			ForUserId = forUserId;
			StartingIndex = startingIndex;
			MaxTitles = maxTitles;
		}
        
        
		protected override string GetServiceName()
		{
			return "/xstats/enumtitles.ashx";
		}

		public new EnumTitlesResponse Execute()
		{

			EnumTitlesResponse resp= null;

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			
			ManualPopulateSlot();
			bool bRet=InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd),reqStream);

			if( (xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)) )
			{
				if (xAct.ResponseContents.Length>0)
					resp = (EnumTitlesResponse)new EnumTitlesResponse().ReadBytes(xAct.ResponseContents);

			}
			else
			{
				resp = (EnumTitlesResponse)new EnumTitlesResponse();
				resp.XError=xAct.XErr;
			}


			return resp;


		}
        

		public  EnumTitlesResponse ExecuteINT()
		{

			IPEndPoint endpoint = Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd_int);
			EnumTitlesResponse resp= null;

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			
			//Conversions
			ulong requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
			byte [] addr = endpoint.Address.GetAddressBytes();
			uint ip=0;
			for(int i = 0; i < addr.Length; i++) ip = (ip << 8) + addr[i];


			HTTPAuthData authData = new HTTPAuthData((ushort) endpoint.Port,ip,requestId,this.UserId,51,(uint)XOService.Stats,0);
			CustomHeader= HTTPAuthData.HTTP_HEADER_AUTH_DATA +":"+authData.GetBase64EncodedString()+"\r\n";

			bool bRet=InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd_int),reqStream);

			if( (xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)) )
			{
				if (xAct.ResponseContents.Length>0)
					resp = (EnumTitlesResponse)new EnumTitlesResponse().ReadBytes(xAct.ResponseContents);

			}
			else
			{
				resp = (EnumTitlesResponse)new EnumTitlesResponse();
				resp.XError=xAct.XErr;
			}


			return resp;


		}
        
        
             
	}

	public class EnumTitlesResponse : WireData
	{
		public ushort TitlesLen;
		public UserTitle[] Titles;
		[WireInfo(Serialize=false)]
		public uint XError;
	}
    
}
