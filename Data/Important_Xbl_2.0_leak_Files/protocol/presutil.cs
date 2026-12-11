
using xonline.common.service;

namespace xonline.common.protocol 
{
    //
    // Utility wrappers for making Presence requests and replies as easy as a simple function call
    //
    public class PresReq
    {
        protected virtual HResult SendRequest( string strWho, XOService service, string path, XRLObject2 postOb, ref XRLObject2 respOb )
        {
            return XRLUtil.PostXrlRequest( service, path, postOb, ref respOb );
        }

        protected virtual HResult SendRequest( string strWho, XOService service, string path, XRLObject2 postOb )
        {
            return XRLUtil.PostXrlRequest( service, path, postOb );
        }

        public HResult Alive( ulong qwUserId, 
                                  uint dwTitleId, 
                                  uint dwBuddyListVersion, 
                                  uint dwBlockListVersion, 
                                  uint dwState,            // Must be ( PresDefs.P_STATE_MASK_ONLINE | PresDefs.P_STATE_MASK_CLOAKED )
                                  ulong qwMatchSessionId,  // Must be zero
                                  string szAcctName, 
                                  byte[] rgbTitleStuff,    // Must be null
                                  byte[] rgbNickName,      // Must be null
                                  out uint dwRetBuddyListVersion,
                                  out uint dwRetBlockListVersion,
                                  out ReplyBuddy[] rgReplyBuddies,
                                  out ulong[] rgqwBlockIDs )
        {
            PresenceAliveMsg request = new PresenceAliveMsg();
            PresenceAliveReply response = new PresenceAliveReply();

            // Build the request
            request.qwUserID = qwUserId;
            request.dwTitleID = dwTitleId;
            request.dwBuddyListVersion = dwBuddyListVersion;
            request.dwBlockListVersion = dwBlockListVersion;
            request.dwState = dwState;
            request.qwMatchSessionID = qwMatchSessionId;
            request.szAcctName = szAcctName;
            request.rgbTitleStuff = rgbTitleStuff;
            request.rgbNickName = rgbNickName;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the front door to handle the request
            HResult hr = SendRequest( "Alive, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request, ref xrlo );
            if( HResult.Failed( hr ) )
            {
                dwRetBuddyListVersion = 0;
                dwRetBlockListVersion = 0;
                rgReplyBuddies = null;
                rgqwBlockIDs = null;

                return hr;
            }

            dwRetBuddyListVersion = response.dwBuddyListVersion;
            dwRetBlockListVersion = response.dwBlockListVersion;
            rgReplyBuddies = response.rgReplyBuddies;
            rgqwBlockIDs = response.rgqwBlockIDs;

            return response.hr;
        }

        public HResult Alive2( ulong qwUserId, 
                            uint dwTitleId,
                            XNADDR xnaddr,
                            ulong xnkid,
                            byte[] xnkey, // 16 bytes
                            uint dwBuddyListVersion, 
                            uint dwBlockListVersion, 
                            string szAcctName, 
                            out uint dwRetBuddyListVersion,
                            out uint dwRetBlockListVersion,
                            out ReplyBuddy[] rgReplyBuddies,
                            out ulong[] rgqwBlockIDs )
        {
            PresenceAlive2Msg request = new PresenceAlive2Msg();
            PresenceAliveReply response = new PresenceAliveReply();

            // Build the request
            request.header.sgaddr = xnaddr.sgaddr;
            request.qwUserID = qwUserId;
            request.dwTitleID = dwTitleId;
            request.xnaddr = xnaddr;
            request.xnkid = xnkid;
            request.xnkey = xnkey;
            request.dwBuddyListVersion = dwBuddyListVersion;
            request.dwBlockListVersion = dwBlockListVersion;
            request.szAcctName = szAcctName;

            // For some reason PostXrlRequest won't accept a type that inherits from XRLObject2 for the response
            XRLObject2 xrlo = response;

            // Call the front door to handle the request
            HResult hr = SendRequest( "Alive2, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request, ref xrlo );
            if( HResult.Failed( hr ) )
            {
                dwRetBuddyListVersion = 0;
                dwRetBlockListVersion = 0;
                rgReplyBuddies = null;
                rgqwBlockIDs = null;

                return hr;
            }

            dwRetBuddyListVersion = response.dwBuddyListVersion;
            dwRetBlockListVersion = response.dwBlockListVersion;
            rgReplyBuddies = response.rgReplyBuddies;
            rgqwBlockIDs = response.rgqwBlockIDs;

            return response.hr;
        }
       
        public HResult DeadUser( ulong qwUserId )
        {
            PresenceDeadUserMsg request = new PresenceDeadUserMsg();

            // Build the request
            request.qwUserID = qwUserId;

            return SendRequest( "DeadUser, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request );
        }

        public HResult State( ulong qwUserId, 
                                  uint dwState,
                                  ulong qwMatchSessionId,
                                  byte[] rgbTitleStuff )
        {
            PresenceStateMsg request = new PresenceStateMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.dwState = dwState;
            request.qwMatchSessionID = qwMatchSessionId;
            request.rgbTitleStuff = rgbTitleStuff;

            // Call the front door to handle the request
            HResult hr = SendRequest("State, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult AddFriend( ulong qwUserId,
                                      ulong qwFriendId,
                                      string szFriendAcctName )
        {
            PresenceAddBuddyMsg request = new PresenceAddBuddyMsg();

            // Build the request
            request.qwSenderID = qwUserId;
            request.qwBuddyID = qwFriendId;
            request.szBuddyAcctName = szFriendAcctName;

            // Call the front door to handle the request
            HResult hr = SendRequest("AddFriend, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult AddFriend2( ulong qwUserId,
                                       ulong qwFriendId,
                                       string szFriendAcctName,
                                       uint dwMessageFlags,
                                       MessageDetails details )
        {
            PresenceAddBuddy2Msg request = new PresenceAddBuddy2Msg();

            // Build the request
            request.qwSenderID = qwUserId;
            request.qwBuddyID = qwFriendId;
            request.szBuddyAcctName = szFriendAcctName;
            request.dwMessageFlags = dwMessageFlags;
            request.cbDetails = (ushort) details.Size();
            request.details = details;

            // Call the front door to handle the request
            HResult hr = SendRequest("AddFriend2, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult RemoveFriend(ulong qwUserId,
                                         ulong qwFriendId )
        {
            PresenceDeleteBuddyMsg request = new PresenceDeleteBuddyMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.qwBuddyID = qwFriendId;

            // Call the front door to handle the request
            HResult hr = SendRequest("RemoveFriend, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult AcceptFriend(ulong qwUserId,
                                         ulong qwFriendId )
        {
            PresenceAcceptBuddyMsg request = new PresenceAcceptBuddyMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.qwBuddyID = qwFriendId;

            // Call the front door to handle the request
            HResult hr = SendRequest("AcceptFriend, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult RejectFriend(ulong qwUserId,
                                         ulong qwFriendId,
                                         bool fNever )
        {
            PresenceRejectBuddyMsg request = new PresenceRejectBuddyMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.qwBuddyID = qwFriendId;
            request.fNever = fNever;

            // Call the front door to handle the request
            HResult hr = SendRequest("RejectFriend, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult MuteUser(ulong qwUserId,
                                     ulong qwBlockId )
        {
            PresenceMuteUserMsg request = new PresenceMuteUserMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.qwBlockID = qwBlockId;

            // Call the front door to handle the request
            HResult hr = SendRequest("MuteUser, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult UnmuteUser(ulong qwUserId,
                                       ulong qwBlockId )
        {
            PresenceUnmuteUserMsg request = new PresenceUnmuteUserMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.qwBlockID = qwBlockId;

            // Call the front door to handle the request
            HResult hr = SendRequest("UnmuteUser, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult GameInvite(ulong qwUserId,
                                       uint dwTitleId,
                                       ulong qwMatchSessionId,
                                       ulong[] rgqwInvitees )
        {
            PresenceInviteUserMsg request = new PresenceInviteUserMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.dwTitleID = dwTitleId;
            request.qwMatchSessionID = qwMatchSessionId;
            request.cInvitees = (ushort) rgqwInvitees.Length;
            request.rgqwInvitees = rgqwInvitees;

            // Call the front door to handle the request
            HResult hr = SendRequest("GameInvite, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult GameInvite2(ulong qwUserId,
                                        ulong qwSenderContext,
                                        uint dwTitleId,
                                        uint dwMessageFlags,
                                        MessageDetails details,
                                        ulong[] rgqwInvitees )
        {
            PresenceInviteUser2Msg request = new PresenceInviteUser2Msg();

            // Build the request
            request.qwUserID = qwUserId;
            request.qwSenderContext = qwSenderContext;
            request.dwTitleID = dwTitleId;
            request.dwMessageFlags = dwMessageFlags;
            request.cbDetails = (ushort) details.Size();
            request.details = details;
            request.cInvitees = (ushort) rgqwInvitees.Length;
            request.rgqwInvitees = rgqwInvitees;

            // Call the front door to handle the request
            HResult hr = SendRequest( "GameInvite2, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request );

            return hr;
        }

        public HResult CancelGameInvite(ulong qwUserId,
                                             ulong qwMatchSessionId,
                                             ulong[] rgqwInvitees )
        {
            PresenceCancelInviteMsg request = new PresenceCancelInviteMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.qwMatchSessionID = qwMatchSessionId;
            request.cInvitees = (ushort) rgqwInvitees.Length;
            request.rgqwInvitees = rgqwInvitees;

            // Call the front door to handle the request
            HResult hr = SendRequest("CancelGameInvite, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

        public HResult AnswerGameInvite(ulong qwUserId,
                                             ulong qwHostId,
                                             ulong qwMatchSessionId,
                                             ushort wAnswer )
        {
            PresenceAnswerInviteMsg request = new PresenceAnswerInviteMsg();

            // Build the request
            request.qwUserID = qwUserId;
            request.qwHostID = qwHostId;
            request.qwMatchSessionID = qwMatchSessionId;
            request.wAnswer = wAnswer;

            // Call the front door to handle the request
            HResult hr = SendRequest("AnswerGameInvite, user=" + qwUserId.ToString(), XOService.PresNotification, "/xpnfront/xpresence.srf", request);

            return hr;
        }

    } // class PresReq

} // namespace
