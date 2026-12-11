// 
// Message.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Presence Service Integration
// Xbox Online Service
// 
// Author: phansen
//

using xonline.common.service;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.TeamProxy)]

namespace xonline.common.protocol 
{    
    //
    // Teams Definitions
    //
    public class TeamDefs
    {
        public const uint MAX_TEAM_COUNT                            = 8;
        public const uint MAX_TEAM_MEMBER_COUNT                     = 100;

        //
        // Unicode zero-teminated strings length
        //
        public const uint MAX_TEAM_NAME_SIZE                        = 16;
        public const uint MAX_TEAM_DESCRIPTION_SIZE                 = 256;
        public const uint MAX_TEAM_MOTTO_SIZE                       = 256;
        public const uint MAX_TEAM_URL_SIZE                         = 256;

        public const uint MAX_TEAM_DATA_SIZE                        = 100;
        public const uint MAX_TEAM_MEMBER_DATA_SIZE                 = 100;

        //
        // Team constants
        //
        public const uint MAX_TEAMS                                 = MAX_TEAM_COUNT;
        public const uint MAX_TEAM_NAME_CHAR                        = MAX_TEAM_NAME_SIZE;
        public const uint MAX_TEAM_NAME_BYTES                       = MAX_TEAM_NAME_SIZE * 2;
        public const uint MAX_TEAM_DESCRIPTION_CHAR                 = MAX_TEAM_DESCRIPTION_SIZE;
        public const uint MAX_TEAM_DESCRIPTION_BYTES                = MAX_TEAM_DESCRIPTION_SIZE * 2;
        public const uint MAX_TEAM_MOTTO_CHAR                       = MAX_TEAM_MOTTO_SIZE;
        public const uint MAX_TEAM_MOTTO_BYTES                      = MAX_TEAM_MOTTO_SIZE * 2;
        public const uint MAX_TEAM_URL_CHAR                         = MAX_TEAM_URL_SIZE;
        public const uint MAX_TEAM_URL_BYTES                        = MAX_TEAM_URL_SIZE * 2;
        public const uint MAX_TEAM_DATA_BYTES                       = MAX_TEAM_DATA_SIZE;
        public const uint MAX_TEAM_MEMBER_DATA_BYTES                = MAX_TEAM_MEMBER_DATA_SIZE;
        
    };
    
    public class TeamsXrlObject : XRLObject2
    {
        public override string Xrl
        {
            get
            {
                return "/xpnfront/xteams.srf";
            }
        }   
    }

    //
    // Structure Representing a request to get a team ticket for a ser
    //  maps to PMSG_TEAM_GET_TICKET in xonline.x
    //  
    public class TeamGetTicketMsg : XRLObject2
    {
        public TeamGetTicketMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_GET_TICKET,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;

        public override int Size()
        {
            // sizeof( PMSG_TEAM_GET_TICKET )
            return 44;
        }        
        
    };

    //
    // Structure Representing the reply to an TeamGetTicketMsg message
    //  maps to PMSG_TEAM_GET_TICKET_REPLY in xonline.x
    //  
    public class TeamGetTicketReply : XRLObject2
    {
        public TeamGetTicketReply()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_GET_TICKET_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public TeamTicket       sTeamTicket;

        public override int Size()
        {
            // sizeof( PMSG_TEAM_GET_TICKET_REPLY )
            return 36 + sTeamTicket.Size();
        }        
    };

    //
    //  Maps to P_TEAM_CREATE_MSG in xonline.x
    //  
    public class TeamCreateMsg : TeamsXrlObject
    {
        public TeamCreateMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_CREATE,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public uint             dwMaxMembers;
        public short            cbTeamName;
        public short            cbTeamDescription;
        public short            cbTeamMotto;
        public short            cbTeamURL;
        public short            cbTeamData;
        public short            cbCreatorData;

        [WireInfo(SizeParam="cbTeamName")]
        public byte[]           rgbTeamName;

        [WireInfo(SizeParam="cbTeamDescription")]
        public byte[]           rgbTeamDescription;

        [WireInfo(SizeParam="cbTeamMotto")]
        public byte[]           rgbTeamMotto;

        [WireInfo(SizeParam="cbTeamURL")]
        public byte[]           rgbTeamURL;

        [WireInfo(SizeParam="cbTeamData")]
        public byte[]           rgbTeamData;
        
        [WireInfo(SizeParam="cbCreatorData")]
        public byte[]           rgbCreatorData;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamCreateMsg ) + cbTeamName + cbTeamDescription + cbTeamMotto + cbTeamURL + cbTeamData + cbCreatorData
            return 32 + 28 + cbTeamName + cbTeamDescription + cbTeamMotto + cbTeamURL + cbTeamData + cbCreatorData;
        }
    };

    public class TeamCreateXeMsg : TeamCreateMsg
    {
        public TeamCreateXeMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_CREATE_XE,this);
        }
    }

    //
    //  Maps to P_TEAM_CREATE_REPLY_MSG in xonline.x
    //  
    public class TeamCreateReplyMsg : XRLObject2
    {
        public TeamCreateReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_CREATE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public ulong            qwTeamID;
        public ulong            ftCreated;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamCreateReplyMsg )
            return 32 + 20;
        } 
    }; 

    //
    //  Maps to P_TEAM_DELETE_MSG in xonline.x
    //  
    public class TeamDeleteMsg : TeamsXrlObject
    {
        public TeamDeleteMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_DELETE,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ulong            qwTeamID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamDeleteMsg )
            return 32 + 20;
        } 
    };
 
    //
    // Structure Representing a request to get a team ticket for a ser
    //  maps to P_TEAM_DELETE_REPLY_MSG in xonline.x
    //  
    public class TeamDeleteReplyMsg : XRLObject2
    {
        public TeamDeleteReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_DELETE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamDeleteReplyMsg )
            return 32 + 4;
        } 
    };

    //
    // Maps to P_TEAM_REMOVE_MSG in xonline.x
    //  
    public class TeamRemoveMsg : TeamsXrlObject
    {
        public TeamRemoveMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_REMOVE,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ulong            qwTeamID;
        public ulong            qwMemberID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamRemoveMsg ) + cbTeamName + cbTeamDescription + cbTeamMotto + cbTeamURL + cbTeamData + cbCreatorData
            return 32 + 28;
        }
    };
 
    //
    //  Maps to P_TEAM_REMOVE_REPLY_MSG in xonline.x
    //  
    public class TeamRemoveReplyMsg : XRLObject2
    {
        public TeamRemoveReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_REMOVE_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamRemoveReplyMsg )
            return 32 + 4;
        } 
    };

    //
    //  Maps to P_TEAM_MANAGE_TEAM_MSG in xonline.x
    //  
    public class TeamManageTeamMsg : TeamsXrlObject
    {
        public TeamManageTeamMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_MANAGE_TEAM,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ulong            qwTeamID;
        public short            cbTeamName;
        public short            cbTeamDescription;
        public short            cbTeamMotto;
        public short            cbTeamURL;
        public short            cbTeamData;

        [WireInfo(SizeParam="cbTeamName")]
        public byte[]           rgbTeamName;

        [WireInfo(SizeParam="cbTeamDescription")]
        public byte[]           rgbTeamDescription;

        [WireInfo(SizeParam="cbTeamMotto")]
        public byte[]           rgbTeamMotto;

        [WireInfo(SizeParam="cbTeamURL")]
        public byte[]           rgbTeamURL;

        [WireInfo(SizeParam="cbTeamData")]
        public byte[]           rgbTeamData;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamManageTeamMsg ) + cbTeamName + cbTeamDescription + cbTeamMotto + cbTeamURL + cbTeamData
            return 32 + 30 + cbTeamName + cbTeamDescription + cbTeamMotto + cbTeamURL + cbTeamData;
        }
    };

    public class TeamManageTeamXeMsg : TeamManageTeamMsg
    {
        public TeamManageTeamXeMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_MANAGE_TEAM_XE,this);
        }
    }

    //
    //  Maps to P_TEAM_MANAGE_TEAM_REPLY_MSG in xonline.x
    //  
    public class TeamManageTeamReplyMsg : XRLObject2
    {
        public TeamManageTeamReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_MANAGE_TEAM_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamManageTeamReplyMsg )
            return 32 + 4;
        } 
    };
 
    //
    //  Maps to P_TEAM_MANAGE_MEMBER_MSG in xonline.x
    //  
    public class TeamManageMemberMsg : TeamsXrlObject
    {
        public TeamManageMemberMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_MANAGE_MEMBER,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ulong            qwTeamID;
        public ulong            qwMemberID;
        public uint             dwMemberPriv;
        public short            cbMemberData;
        
        [WireInfo(SizeParam="cbMemberData")]
        public byte[]           rgbMemberData;
        
        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamManageTeamMsg ) + cbMemberData
            return 32 + 34 + cbMemberData;
        }
    };

    //
    //  Maps to P_TEAM_MANAGE_MEMBER_REPLY_MSG in xonline.x
    //  
    public class TeamManageMemberReplyMsg : XRLObject2
    {
        public TeamManageMemberReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_MANAGE_MEMBER_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamManageMemberReplyMsg )
            return 32 + 4;
        } 
    };

    //
    //  Maps to P_TEAM_RECRUIT_MSG in xonline.x
    //  
    public class TeamRecruitMsg : TeamsXrlObject
    {
        public TeamRecruitMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_RECRUIT,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ulong            qwTeamID;
        public ulong            qwMemberID;
        [WireInfo(ArraySize=PresDefs.XONLINE_GAMERTAG_SIZE)]
        public string           szMemberName;
        public uint             dwMemberPriv;
        public uint             dwMessageFlags;
        public short            cbMemberData;
        public short            cbDetails;

        [WireInfo(SizeParam="cbDetails")]
        public byte[]           rgbDetails;
        
        [WireInfo(SizeParam="cbMemberData")]
        public byte[]           rgbMemberData;  

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamManageTeamMsg ) + cbDetails + cbMemberData
            return 32 + 56 + cbDetails + cbMemberData;
        }
    };

    //
    //  Maps to P_TEAM_RECRUIT_REPLY_MSG in xonline.x
    //  
    public class TeamRecruitReplyMsg : XRLObject2
    {
        public TeamRecruitReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_RECRUIT_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamRecruitReplyMsg )
            return 32 + 4;
        } 
    };

    //
    //  Maps to P_TEAM_JOIN_MSG in xonline.x
    //  
    public class TeamJoinMsg : TeamsXrlObject
    {
        public TeamJoinMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_JOIN,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ulong            qwTeamID;
        public uint             dwRecruitMsgID;
        public byte             bAnswer;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamJoinMsg )
            return 32 + 25;
        }
    };

    //
    //  Maps to P_TEAM_JOIN_REPLY_MSG in xonline.x
    //  
    public class TeamJoinReplyMsg : XRLObject2
    {
        public TeamJoinReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_JOIN_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamJoinReplyMsg )
            return 32 + 4;
        } 
    };

    //
    //  Maps to P_REPLY_TEAM in xonline.x
    //  
    public class ReplyTeam : TeamsXrlObject
    {
        public ulong            qwTeamID;
        public uint             dwNumMembers;
        public short            cbTeamName;
        public short            cbTeamDescription;
        public short            cbTeamMotto;
        public short            cbTeamURL;
        public short            cbTeamData;
        public ulong            ftCreated;

        [WireInfo(SizeParam="cbTeamName")]
        public byte[]           rgbTeamName;

        [WireInfo(SizeParam="cbTeamDescription")]
        public byte[]           rgbTeamDescription;

        [WireInfo(SizeParam="cbTeamMotto")]
        public byte[]           rgbTeamMotto;

        [WireInfo(SizeParam="cbTeamURL")]
        public byte[]           rgbTeamURL;

        [WireInfo(SizeParam="cbTeamData")]
        public byte[]           rgbTeamData;

        public override int Size()
        {
            // sizeof( ReplyTeam ) + cbTeamName + cbTeamDescription + cbTeamMotto + cbTeamURL + cbTeamData
            return 30 + cbTeamName + cbTeamDescription + cbTeamMotto + cbTeamURL + cbTeamData;
        } 
    };

    //
    //  Maps to P_REPLY_USER_TEAM in xonline.x
    //  
    public class ReplyUserTeam : WireData
    {
        public ulong            qwTeamID;
        public uint             fMember;

        [WireInfo(ArraySize=(int)TeamDefs.MAX_TEAM_NAME_BYTES)]
        public byte[]           rgbTeamName;

        public override int Size()
        {
            // sizeof( ReplyUserTeam ) 
            return 12 + (int)TeamDefs.MAX_TEAM_NAME_BYTES;
        } 
    };

    //
    //  Maps to P_REPLY_TEAM_MEMBER in xonline.x
    //  
    public class ReplyTeamMember : XRLObject2
    {
        public ulong            qwMemberID;
        public byte             cbMemberName;
        public uint             fMember;
        public uint             dwMemberPriv;
        public short            cbMemberData;
        public ulong            ftJoined;

        [WireInfo(SizeParam="cbMemberName")]
        public string           szMemberName;
        
        [WireInfo(SizeParam="cbMemberData")]
        public byte[]           rgbMemberData;

        public override int Size()
        {
            // sizeof( ReplyTeamMember ) + cbMemberName + cbMemberData
            return 27 + cbMemberName + cbMemberData;
        }
    };

    //
    //  Maps to P_TEAM_LIST_TEAMS_MSG in xonline.x
    //  
    public class TeamListTeamsMsg : TeamsXrlObject
    {
        public TeamListTeamsMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_LIST_TEAMS,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public uint             cTeamIDs;

        [WireInfo(SizeParam="cTeamIDs")]
        public ulong[]          rgqwTeamIDs;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamListTeamsMsg )
            return 32 + 16 + ((int)cTeamIDs * 8);
        }       
    };

    //
    //  Maps to P_TEAM_LIST_TEAMS_REPLY_MSG in xonline.x
    //  
    public class TeamListTeamsReplyMsg : XRLObject2
    {
        public TeamListTeamsReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_LIST_TEAMS_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public uint             cTeams;

        [WireInfo(SizeParam="cTeams")]
        public ReplyTeam[]      replyTeam;

        public override int Size()
        {
            int iSize = 0;
            int i;

            // sizeof( BASE_MSG_HEADER )
            iSize += 32;

            // sizeof( TeamListTeamsReplyMsg )
            iSize += 8;

            for (i=0; i<cTeams; i++)
            {
                iSize += replyTeam[i].Size();
            }

            return iSize;
        }
    };

    //
    //  Maps to P_TEAM_LIST_USER_TEAMS_MSG in xonline.x
    //  
    public class TeamListUserTeamsMsg : TeamsXrlObject
    {
        public TeamListUserTeamsMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_LIST_USER_TEAMS,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamListUserTeamsMsg )
            return 32 + 12;
        }       
    };

    //
    //  Maps to P_TEAM_LIST_USER_TEAMS_REPLY_MSG in xonline.x
    //  
    public class TeamListUserTeamsReplyMsg : XRLObject2
    {
        public TeamListUserTeamsReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_LIST_USER_TEAMS_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public uint             cTeams;

        [WireInfo(SizeParam="cTeams")]
        public ReplyUserTeam[] replyUserTeam;

        public override int Size()
        {
            int iSize = 0;
            int i;

            // sizeof( BASE_MSG_HEADER )
            iSize += 32;

            // sizeof( TeamListUserTeamsReplyMsg )
            iSize += 8;

            for (i=0; i<cTeams; i++)
            {
                iSize += replyUserTeam[i].Size();
            }
            
            return iSize;
        }
    };

    //
    //  Maps to P_TEAM_LIST_MEMBERS_MSG in xonline.x
    //  
    public class TeamListMembersMsg : TeamsXrlObject
    {
        public TeamListMembersMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_LIST_MEMBERS,this);
        }

        public BaseHeader       header;
        public ulong            qwUserID;
        public uint             dwTitleID;
        public ulong            qwTeamID;
        public uint             fShowRecruits;

        public override int Size()
        {
            // sizeof( BASE_MSG_HEADER ) + sizeof( TeamListMembersMsg )
            return 32 + 24;
        }
    };

    //
    //  Maps to P_TEAM_LIST_TEAMS_REPLY_MSG in xonline.x
    //  
    public class TeamListMembersReplyMsg : XRLObject2
    {
        public TeamListMembersReplyMsg()
        {
            header = new BaseHeader(P_MSG_TYPES.PMSG_TEAM_LIST_MEMBERS_REPLY,this);
        }

        public BaseHeader       header;
        public HResult          hr;
        public ulong            qwTeamID;
        public ushort           cMembers;

        [WireInfo(SizeParam="cMembers")]
        public ReplyTeamMember[]      replyTeamMember;

        public override int Size()
        {
            int iSize = 0;
            int i;

            // sizeof( BASE_MSG_HEADER )
            iSize += 32;

            // sizeof( TeamListMembersReplyMsg )
            iSize += 14;

            for (i=0; i<cMembers; i++)
            {
                iSize += replyTeamMember[i].Size();
            }

            return iSize;
        }
    };
}


