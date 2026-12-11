using System;
using System.Net;

using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;

namespace ServerTestFramework.LiveService.FakeSG
{
	public interface IFakeSGRemoteControl
	{
		int GetServiceVersion();

		int       GetInterfaceCount();
		IPAddress GetInterfaceAddress( int index );

		void LoadSlot( ref CSGInfo sgInfo, ulong xboxId );

        void AddXbox(uint sgIp, uint spi, ulong xboxId, uint titleId, uint titleVer, uint titleRegion, byte[] key, ulong clientVersion, CSGInfo.ClientType clientType, uint languageId);
		void RemoveXbox( ulong xboxId );
		void DeadXbox( ulong xboxId );
		void ClearXboxes();
		void SetTitle( ulong xboxId, uint titleId, uint titleVer, uint titleRegion );
		void SetAltTitles( ulong xboxId, uint[] altTitleIds );
		void SetKey( ulong xboxId, byte[] key );
		void SetUserState(ulong xboxId, ulong userId, ulong matchSessionId, uint state, byte []titleData, ushort titleDataLen);
		void SetStateEndpoint(string endpoint);
		void SetEnableStateBatching(bool enable, uint intervalmiliSeconds);
		
		void   AddUser( ulong xboxId, ulong userId, uint userFlags );
		void   RemoveUser( ulong xboxId, ulong userId );
		byte   GetUserCount( ulong xboxId );
		bool   ReadUserQValPacket( ulong xboxId, ulong userId, out QValPacket packet );
	}

	public class FakeSGRemoteController : MarshalByRefObject
	{
		IFakeSGRemoteControl rc = (IFakeSGRemoteControl) FakeSGBase.GetSingleton();

		public int GetServiceVersion()
		{
			return rc.GetServiceVersion();
		}
		
		public int GetServicedInterfaceCount()
		{
			return rc.GetInterfaceCount();
		}

		public IPAddress GetServicedInterface( int index )
		{
			return rc.GetInterfaceAddress( index );
		}

		public void LoadSlot( ref CSGInfo sgInfo, ulong xboxId )
		{
			rc.LoadSlot( ref sgInfo, xboxId );
		}
		
        public void AddXbox(uint sgIp, uint spi, ulong xboxId, uint titleId, uint titleVer, uint titleRegion, byte[] key, ulong clientVersion, CSGInfo.ClientType clientType, uint languageId)
        {
            rc.AddXbox( sgIp, spi, xboxId, titleId, titleVer, titleRegion, key, clientVersion, clientType, languageId );
        }

		public void RemoveXbox( ulong xboxId )
		{
			rc.RemoveXbox( xboxId );
		}

		public void DeadXbox( ulong xboxId )
		{
			rc.DeadXbox( xboxId );
		}

		public void ClearXboxes()
		{
			rc.ClearXboxes();
		}

		public void SetTitle( ulong xboxId, uint titleId, uint titleVer, uint titleRegion )
		{
			rc.SetTitle( xboxId, titleId, titleVer, titleRegion );
		}

		public void SetAltTitles( ulong xboxId, uint[] altTitleIds )
		{
			rc.SetAltTitles( xboxId, altTitleIds );
		}

		public void SetKey( ulong xboxId, byte[] key )
		{
			rc.SetKey( xboxId, key );
		}

		public void SetUserState(ulong xboxId, ulong userId, ulong matchSessionId, uint state, byte []titleData, ushort titleDataLen)
		{
			rc.SetUserState(xboxId, userId, matchSessionId, state, titleData, titleDataLen);
		}

		public void SetStateEndpoint(string endpoint)
		{
			rc.SetStateEndpoint(endpoint);
		}
		
		public void SetEnableStateBatching(bool enable, uint intervalmiliSeconds)
		{
			rc.SetEnableStateBatching(enable, intervalmiliSeconds);
		}

		public void AddUser( ulong xboxId, ulong userId, uint userFlags )
		{
			rc.AddUser( xboxId, userId, userFlags );
		}

		public void RemoveUser( ulong xboxId, ulong userId )
		{
			rc.RemoveUser( xboxId, userId );
		}

		public byte GetUserCount( ulong xboxId )
		{
			return rc.GetUserCount( xboxId );
		}

		public bool ReadUserQValPacket( ulong xboxId, ulong userId, out QValPacket packet )
		{
			return rc.ReadUserQValPacket( xboxId, userId, out packet );
		}
	}
}
