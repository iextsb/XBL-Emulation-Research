using System;
using System.IO;
using ServerTestFramework;
using System.Net;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Achievement;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserSettings
{
	/// <summary>
	/// Summary description for XRLSyncAll.
	/// </summary>
	public class XRLSyncAllRequest : XRLPayload
	{

		[XRLPayloadFld(IsTitleId=true)]
		public uint TitleId;
		[XRLPayloadFld(IsUPuid=true)]
		public ulong UserId;
		public ushort LocaleId;
		[WireInfo(ArraySize=16)]
		public byte[] Guid;
		//Settings
		public DateTime SettingsVersion;
		public ushort SettingsLen;
		public UserSetting[] Settings;
		// titles
		public DateTime TitlesVersion;
		public ushort TitlesLen = 0;
		public UserTitle[] Titles = null;
		// achievements
		public DateTime AchievementsVersion;
		public ushort AchievementsLen = 0;
		public AchievementWD[] Achievements = null;

		[WireInfo(Serialize=false)]
		public AuthModify Modifyflag = AuthModify.None;

		public XRLSyncAllRequest() {}
		public XRLSyncAllRequest(ulong userId, uint titleId, ushort localeId, byte[] guid)
		{
			UserId = userId;
			TitleId = titleId;
			LocaleId = localeId;
			Guid = guid;
		}
            
     	protected override string GetServiceName()
		{
			return "/xstats/syncall.ashx";
		}

		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);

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
			ManualSlotSetup=true;
		}

		public new SyncAllResponse Execute()
		{

			SyncAllResponse resp= null;

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			if(Modifyflag != AuthModify.None)
				ManualPopulateSlot();


			bool bRet=InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			if( (xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)) )
			{
				if (xAct.ResponseContents.Length>0)
					resp = (SyncAllResponse)new SyncAllResponse().ReadBytes(xAct.ResponseContents);

			}
			else
			{
				resp = (SyncAllResponse)new SyncAllResponse();
				resp.XError=xAct.XErr;
			}


			return resp;


		}

	}

	/// <summary>
	/// SyncSettingsResponse
	/// </summary>
	/// <param name="Version">Version</param>
	/// <param name="SettingsLen">Count of settings</param>
	/// <param name="Settings">User settings collection</param>
	/// <remarks>
	/// Returned in response to SyncSettingsRequest
	/// </remarks>
	public class SyncAllResponse : WireData
	{
		public SyncSettingsResponse Settings = new SyncSettingsResponse();
		public SyncTitlesResponse Titles = new SyncTitlesResponse();
		public SyncAchievementsResponse Achievements = new SyncAchievementsResponse();
		[WireInfo(Serialize=false)]
		public uint XError;
	} 
    

}
