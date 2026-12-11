// 
// FeedbackProt.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Feedback Service Integration
// Xbox Online Service
// 
// Author: masonb
//

using System;
using xonline.common.service;
using xonline.common.mgmt;


[assembly: XomAreaDefinition(XomAreaName.FeedbackProxy)]


namespace xonline.common.protocol 
{    
    //
    // Feedback definitions
    //
    public class FeedbackDefs
    {
        // Header name for redirecting presence requests for stress testing. 
        public const string AlternatePresenceDestinationHeaderName = "AlternatePresenceDestination";
        
        // 
        // Enumeration of feedback types
        //  Maps to XONLINE_FEEDBACK_TYPE in xonline.x
        //
        public enum FeedbackType : byte
        {
            NegNickname = 0,
            NegGameplay = 1,
            NegScreaming = 2,
            NegHarassment = 3,
            NegLewdness = 4,
            PosAttitude = 5,
            PosSession = 6,
            PosStatsAttachment = 7,
            NegStatsAttachment = 8,
            NegStatsAttachmentCheating = 9,
            NegMessageInappropriate = 10,
            NegMessageSpam = 11,
            NegTeamName = 12,
            NegTeamMotto = 13,
            NegTeamContent = 14,
            NegTeamDescription = 15,
            NegTeamURL = 16,
            NegCompetitionName = 17,
            NegCompetitionMotto = 18,
            NegCompetitionContent = 19,

            // Add new public types here
  
            NumTypes,

            MinServiceType = 254,

            // Add new private service types here and decrement MinServiceType

            ServiceDataMachine = 255,

        }

        // 
        // Enumeration of player review types
        //  Maps to ??? in xonline.x
        //
        public enum PlayerReview : uint
        {
            Prefer = 0,
            AvoidTrashTalk = 1,
            AvoidLanguage = 2,
            AvoidDisruptive = 3,
            AvoidAggressive = 4,
            AvoidUnsporting = 5,
            AvoidDisconnect = 6,
            AvoidUnskilled = 7,
            AvoidTooGood = 8,
            AvoidUnfamiliar = 9,


            // Add new review types here
        }
        
        // 
        // Enumeration of player review types
        //  Maps to ??? in xonline.x
        //
        public enum ComplaintType : uint
        {
            OffensiveGamertag = 0,
            OffensiveMotto = 1,
            OffensiveTextMessage = 2,
            OffensiveVoiceMail = 3,
            OffensiveVoiceChat = 4,
            OffensiveInGame = 5,
            TamperingFeedback = 6,
            TamperingSystem = 7,
            TamperingCheating = 8,
            OffensiveUserContent = 9,
            OffensiveVideoMessage = 10,
            OffensiveVideoChat = 11,
            OffensiveGamerPicture = 12,
            OffensiveInGameVideo = 13,
            OffensivePhotoMessage  = 14,
            OffensiveUrl = 15,
            ChildAbuse = 16,
            
            // Add new complaint types here
  
        }
        
    } // end definitions

    //
    // Structure Representing a Feedback request.
    //  Maps to XONFEEDBACK_SEND_REQUEST in xonline.x
    //  
    public class FeedbackRequest : XRLObject2
    {
        public ulong   ulSendPUID;
        public ulong   ulTargetPUID;
        public uint    uiTitleID;
        public byte    bFeedbackType;
        public byte    bTextSize;

        [WireInfo(SizeParam="bTextSize")]
        public string  szText;

        public override string Xrl
        {
            get
            {
                return "/fbserver/fbserver.ashx";
            }
        }
    }

    //
    // Structure Representing a Player Review request.
    //  Maps to ??? in xonline.x
    //  
    public class SubmitReviewRequest : XRLObject2
    {
        public ulong   senderPUID;
        public ulong   targetPUID;
        public uint    titleID;
        public uint    type;
        public ulong   context;

        public override string Xrl
        {
            get
            {
                return "/fbserver/submitreview.ashx";
            }
        }
    }


    //
    // Structure Representing an enumeration of Player Reviews sent by a particular user.
    //  Maps to ??? in xonline.x
    //  
    public class EnumerateSentReviewsRequest : XRLObject2
    {
        public ulong   senderPUID;
        public uint    page;
        public uint    resultsPerPage;

        public override string Xrl
        {
            get
            {
                return "/fbserver/enumsentreview.ashx";
            }
        }
    }

    //
    // Structure Representing an enumeration of Player Reviews received by a particular user.
    //  Maps to ??? in xonline.x
    //  
    public class EnumerateRecdReviewsRequest : XRLObject2
    {
        public ulong   targetPUID;
        public uint    page;
        public uint    resultsPerPage;

        public override string Xrl
        {
            get
            {
                return "/fbserver/enumrecdreview.ashx";
            }
        }

    }

    //
    // A single PlayerReview result
    //  
    public class PlayerReview : WireData
    {
        public ulong       senderPUID;
        public ulong       targetPUID;
        public uint        titleID;
        public uint        type;
        public ulong       context;
        public DateTime    dtSubmitted;
    }

    //
    // A reply to either a EnumerateSentReviewsRequest or EnumerateRecdReviewsRequest message
    //  
    public class EnumerateReviewsReply : XRLObject2
    {
        public HResult     hr;
        public uint        cReviews;

        [WireInfo(SizeParam="cReviews")]
        public PlayerReview [] reviews;
    }


    //
    // Structure Representing an request to retrieve a users aggregated Player Reviews data.
    //  Maps to ??? in xonline.x
    //  
    public class GetAggregateReviewsRequest : XRLObject2
    {
        public ulong   targetPUID;

        public override string Xrl
        {
            get
            {
                return "/fbserver/getaggreview.ashx";
            }
        }
    }

    //
    // A single AggregateReview result
    //  
    public class AggregateReview : WireData
    {
        public ulong       targetPUID;
        public uint        count;
        public uint        type;
    }

    //
    // A reply to a GetAggregateReviewsRequest message
    //  
    public class GetAggregateReviewsReply : XRLObject2
    {
        public HResult     hr;
        public uint        cReviews;

        [WireInfo(SizeParam="cReviews")]
        public AggregateReview [] aggReviews;
    }

    //
    // Structure Representing an request to retrieve a users aggregated Player Reviews data.
    //  Maps to ??? in xonline.x
    //  
    public class SubmitComplaintRequest : XRLObject2
    {
        public ulong   senderPUID;
        public ulong   targetPUID;
        public uint    titleID;
        public uint    type;
        public ulong   context;
	
        public override string Xrl
        {
            get
            {
                return "/fbserver/submitcomplaint.ashx";
            }
        }
    }

    //
    // Structures for the XeSchemaUnitTest component.
    //

    public class XeSchemaUnitTestComplexType : XRLObject2
    {
        [WireInfo(MinSchemaVersion="3.0")]        
        public ushort  v3_ushort_field = '\0';
        [WireInfo(MinSchemaVersion="4.0")]        
        public int     v4_int_field = 0;
    }
    
    public class XeSchemaUnitTestRequest : XRLObject2
    {
        public uint                         v1_uint_field = 0;
        [WireInfo(MaxSchemaVersion="3.0")]
        public ulong                        v1_ulong_field = 0;
        
        [WireInfo(MinSchemaVersion="2.0")]        
        public uint                         v2_string_field_length = 7;
        [WireInfo(SizeParam="v2_string_field_length", MinSchemaVersion="2.0")]
        public string                       v2_string_field = "default";

        [WireInfo(MinSchemaVersion="3.0")]
        public XeSchemaUnitTestComplexType  v3_4_complex_field;

        public override string Xrl
        {
            get
            {
                return "/fbserver/XeSchemaUnitTest.ashx";
            }
        }
    }

    public class XeSchemaUnitTestResponse : XRLObject2
    {
        public uint                         v1_uint_field = 0;
        [WireInfo(MaxSchemaVersion="3.0")]
        public ulong                        v1_ulong_field = 0;
        
        [WireInfo(MinSchemaVersion="2.0")]        
        public uint                         v2_string_field_length = 7;
        [WireInfo(SizeParam="v2_string_field_length", MinSchemaVersion="2.0")]
        public string                       v2_string_field = "default";

        [WireInfo(MinSchemaVersion="3.0")]
        public XeSchemaUnitTestComplexType  v3_4_complex_field = new XeSchemaUnitTestComplexType();
    }

    
}
