//
// TeamTicket.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
using System;
using System.IO;

using xonline.common.service;


namespace xonline.common.protocol 
{
    public class TeamTicket : WireData
    {
        public ulong userID;
        public short cTeams;
        public short cbSignature;
        
        [WireInfo(SizeParam="cTeams")] 
        public ulong [] rgqwTeamIDs;
        
        [WireInfo(SizeParam="cbSignature")] 
        public byte [] rgbSignature;

        [WireInfo(Serialize=false)]
        private bool verified = false;
        
        [WireInfo(Serialize=false)]
        public const int TEAM_TICKET_SIGNATURE_LENGTH = 8;

        [WireInfo(Serialize=false)]
        public const uint MAXIMUM_TEAMS_PER_TICKET = 8;

        // 
        // Must have a default constructor for deserialization
        // 
        public TeamTicket()
        {
        }
        
        public TeamTicket(ulong userId, ulong teamId)
        {
            userID = userId;
            cTeams = 1;
            rgqwTeamIDs = new ulong[1];
            rgqwTeamIDs[0] = teamId;

            cbSignature = 0;
            rgbSignature = null;
        }
        
        public TeamTicket(BinaryReader reader)
        {
            base.ReadStream(reader);
            if (cTeams > MAXIMUM_TEAMS_PER_TICKET)
            {
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.AUTHDATA_BAD_TEAM_TICKETS, "TeamTicket contains too many teams: " + cTeams);
            }
            verified = false;
        }


        // 
        // Methods for creating and validating a ticket given SGInfo
        // 
        private byte[] TicketSignature(SGInfo sginfo)
        {
            MemoryStream m = new MemoryStream(100);
            BinaryWriter w = new BinaryWriter(m);

            w.Write(userID);
            w.Write((short)rgqwTeamIDs.Length);
            w.Write((short)TEAM_TICKET_SIGNATURE_LENGTH);
            foreach(ulong t in rgqwTeamIDs)
            {
                w.Write(t);
            }
            byte[] teamTicket = m.ToArray();

            byte[] fullSignature = sginfo.SignWithKey(teamTicket, 0, teamTicket.Length);
            byte[] signature = new byte[TEAM_TICKET_SIGNATURE_LENGTH];
            Array.Copy(fullSignature,signature,TEAM_TICKET_SIGNATURE_LENGTH);

            return signature;
        }

        public void SignTicket(SGInfo sginfo)
        {
            cbSignature = TEAM_TICKET_SIGNATURE_LENGTH;
            rgbSignature = TicketSignature(sginfo);
        }

        public void SignTicket()
        {
            SignTicket(SGInfo.Current);
        }
        
        public void VerifyTicket(SGInfo sginfo)
        {
            if (!verified && AuthToggle.On)
            {
                if (rgbSignature == null || !ByteArray.Equals(TicketSignature(sginfo), rgbSignature))
                {
                    throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.AUTHDATA_BAD_TEAM_TICKETS_1, "TeamTicket signature verification failed");
                }
                if (!sginfo.IsUserPresent(userID))
                {
                    throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.AUTHDATA_BAD_TEAM_TICKETS_2, "Team ticket is for user not present in auth data: " + userID.ToString("X"));
                }
                verified = true;
            }            
        }

        public void VerifyTicket()
        {
            VerifyTicket(SGInfo.Current);
        }
        
        //
        // Return size of this team ticket after serialization
        //
        public override int Size()
        {
            return 12 + (8 * cTeams) + cbSignature;
        }

        public bool Signed()
        {
            return (cbSignature != 0);
        }
        
        public void ClearSignature()
        {
            cbSignature = 0;
            rgbSignature = null;
        }
        
        // 
        // Helper method to verify that a user is a member of a team
        // 
        public bool VerifyMembership(ulong userId, ulong teamId)
        {
            bool fResult = false;

            if (userId == userID)
            {
                foreach(ulong t in rgqwTeamIDs)
                {
                    if (t == teamId)
                    {
                        fResult = true;
                        break;
                    }
                }
            }
            
            return fResult;            
        }
    }
    
    public class TeamTickets : WireData
    {
        public ushort wType; // == TEAM_TICKETS_TYPE
        public ushort wLength; // number of bytes following this ushort
        public ushort cTickets; // maximum of MAXIMUM_TEAM_TICKETS
        
        [WireInfo(SizeParam="cTickets")] 
        public TeamTicket[] teamTickets;
        
        [WireInfo(Serialize=false)]
        public const ushort TEAM_TICKETS_TYPE = 0x0001;

        [WireInfo(Serialize=false)]
        public const uint MAXIMUM_TEAM_TICKETS = 1024;

        // 
        // Must have a default constructor for deserialization
        // 
        public TeamTickets()
        {
        }
        
        public TeamTickets(BinaryReader reader)
        {
            ReadStream(reader);
        }

        public TeamTickets(TeamTicket[] paramTeamTickets)
        {
            teamTickets = paramTeamTickets;

            cTickets = (ushort)teamTickets.Length;
            if (cTickets > MAXIMUM_TEAM_TICKETS)
            {
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.AUTHDATA_BAD_TEAM_TICKETS_3, "Team Tickets contains too many tickets: " + cTickets);
            }
        }

        //
        // Override default implementations of WireData methods for this class
        //
        public override WireData ReadStream(BinaryReader binaryReader)
        {
            int actualLength = 2;

            try
            {
                wType = binaryReader.ReadUInt16();
            }
            catch (EndOfStreamException)
            {
                //We need to throw a peekcharendofstreamexception instead of a plain endofstream exception
                //This is to accurately tell the same thing as what peekchar would have told us
                //that is there were no more data in the stream
                throw new PeekCharEndOfStreamException();
            }
            
            if (wType != TEAM_TICKETS_TYPE)
            {
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.AUTHDATA_BAD_TEAM_TICKETS_4, "Team Tickets type expected. Received: " + wType.ToString("X"));
            }
            wLength = binaryReader.ReadUInt16();          
            cTickets = binaryReader.ReadUInt16();
            if (cTickets > MAXIMUM_TEAM_TICKETS)
            {
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.AUTHDATA_BAD_TEAM_TICKETS_5, "Team Tickets contains too many tickets: " + cTickets);
            }
            teamTickets = new TeamTicket[cTickets];
            for (int i = 0; i < cTickets; ++i)
            {
                teamTickets[i] = new TeamTicket(binaryReader);
                actualLength += teamTickets[i].Size();
            }
            if (actualLength != wLength)
            {
                throw new XRLException(HResult.XONLINE_E_INVALID_REQUEST, XEvent.Id.AUTHDATA_BAD_TEAM_TICKETS_6, "Team Tickets length inconsistent. Stated:" + wLength + " Actual:" + actualLength);
            }

            return this;                                
        }

        public override void WriteStream(BinaryWriter binaryWriter)
        {            
            wType = TEAM_TICKETS_TYPE;
            cTickets = (ushort)teamTickets.Length;
            wLength = 2; // length of cTickets
            for (int i = 0; i < cTickets; ++i)
            {
                wLength += (ushort)teamTickets[i].Size();
            }
            base.WriteStream(binaryWriter);
        }

        public void VerifyTickets(SGInfo sginfo)
        {
            foreach(TeamTicket t in teamTickets)
            {
                t.VerifyTicket(sginfo);
            }
        }
        
        public void VerifyTickets()
        {
            VerifyTickets(SGInfo.Current);
        }
        
        // 
        // Helper method to verify that a user is a member of a team
        // 
        public bool VerifyMembership(ulong userId, ulong teamId)
        {
            foreach(TeamTicket t in teamTickets)
            {
                if (t.userID == userId)
                {
                    return t.VerifyMembership(userId, teamId);
                }
            }

            return false;
        }

        public void VerifyMembershipThrow(ulong userId, ulong teamId)
        {
            if (false == VerifyMembership(userId, teamId))
            {
                throw new XRLException(HResult.XONLINE_E_TEAMS_NOT_A_MEMBER, XEvent.Id.AUTHDATA_BAD_TEAM_TICKETS_7, "User " + userId + " is not a member of team " + teamId);
            }
        }
    }
}

