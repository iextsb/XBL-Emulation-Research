using System;
using System.Net;

namespace ServerTestFramework.LiveService.FakeSG
{
    /// <summary>
    /// An interface for allowing different implementations of a 'fake' SG.
    /// </summary>
    /// <remarks>
    /// 'Slots' are used for authdata lookup requests.
    /// 'Xboxs' are used for qval related stuff.
    /// </remarks>
	public interface IFakeSGClient
    {
        /// <summary>
        /// Tries to make sure the correct version of FakeSG Service is running and connect to it.
        /// </summary>
        /// <returns>True if it is running and the correct version; false otherwise.</returns>
        bool ConnectToService ();

        /// <summary>
        /// Instructs the IFakeSGClient to stop operation and free resources.
        /// Use of the IFakeSGClient after calling Shutdown is undefined.
        /// </summary>
        void Shutdown ();

        /// <summary>
        /// Gets a new, initialized CSGInfo struct.
        /// </summary>
        /// <returns>Fresh new SPI Auth data.</returns>
        CSGInfo GetSlot ();

        /// <summary>
        /// Sets the CSGInfo data for a given IP:Port.
        /// </summary>
        /// <param name="slot">The authdata to set (contains the port).</param>
        /// <param name="srcIp">IP address of interface XRL request was sent out on.</param>
        void PutSlot (ref CSGInfo Slot, IPAddress srcIp);

        /// <summary>
        /// Reads the CSGInfo data based on the given xboxid.
        /// </summary>
        /// <param name="sgInfo">The target CSGInfo struct.</param>
        /// <param name="xboxId">The machine ID of the xbox to look up.</param>
        void LoadSlot (ref CSGInfo sgInfo, ulong xboxId);

        /// <summary>
        /// Adds or updates xbox information that is given.
        /// </summary>
        void AddXbox (uint sgIp, uint spi, ulong xboxId, uint titleId, uint titleVer, uint titleRegion, 
            byte[] key, ulong clientVersion, CSGInfo.ClientType clientType, uint languageId);

        /// <summary>
        /// Removes an xbox from the list.
        /// </summary>
        /// <param name="xboxId">The xbox to remove.</param>
        void RemoveXbox (ulong xboxId);

        /// <summary>
        /// Sends a dead xbox message and removes it from the list.
        /// FakeSGService only sends the dead xbox message to presence.
        /// </summary>
        /// <param name="xboxId">The xbox to remove.</param>
        void DeadXbox (ulong xboxId);

		/// <summary>
		/// Removes all xboxs.  Analogous to calling DeadXbox on every xbox.
		/// </summary>
        void ClearXboxes ();

        /// <summary>
        /// Update the title information for an xbox.
        /// </summary>
        void SetTitle (ulong xboxId, uint titleId, uint titleVer, uint titleRegion);

        /// <summary>
        /// Changes the alternate titles for an xbox.  The given title will be the only alternate title.
        /// </summary>
        void SetAltTitle (ulong xboxId, uint titleId, int pos);

        /// <summary>
        /// Changes the alternate titles for an xbox.
        /// </summary>
        void SetAltTitles (ulong xboxId, uint[] altTitleIds);

        /// <summary>
        /// Sets the authdata abkey for the given xbox.
        /// </summary>
        void SetKey (ulong xboxId, byte[] key);

        /// <summary>
        /// Update state in presence for an xbox with connected user.
        /// TitleId is opaque and can contain XBOX 1 state or Xenon state but the length
        /// of titleData cannot exceed 256 bytes.
        /// 
        /// Does actually cause state update to be queued and sent to presence eventually.
        /// </summary>
        void SetUserState (ulong xboxId, ulong userId, ulong matchSessionId, uint state, byte[] titleData, ushort titleDataLen);

        /// <summary>
        /// Set the endpoint that the fake SG will use to send client state updates (/xpnfront/state.ashx).
		/// Should be of the form IP:PORT.
        /// </summary>
        void SetStateEndpoint (string endpoint);

        /// <summary>
        /// Set the batching state and interval for user updates.
        /// </summary>
        void SetEnableStateBatching (bool enable, uint intervalmiliSeconds);

        /// <summary>
        /// Add a user to the xbox or modify their flags.
        /// </summary>
        void AddUser (ulong xboxId, ulong userId, uint userFlags);

        /// <summary>
        /// Removes a user from the xbox.
        /// </summary>
        void RemoveUser (ulong xboxId, ulong userId);
		
        /// <summary>
        /// Gets the number of users on a given xbox.
        /// </summary>
        byte GetUserCount (ulong xboxId);

        /// <summary>
        /// Reads a qval packet from the user's queue.
        /// </summary>
        bool ReadUserQValPacket (ulong xboxId, ulong userId, out QValPacket packet);
    }
}
