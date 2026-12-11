
using System;
using System.Text;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.PresNotiCommon;

using xonline.common.protocol.SubNoti;
using xonline.common.community;

namespace ServerTestFramework.LiveService.Presence
{
	/// <summary>
	/// Create a multi-value wait state where all conditions must be
	/// met for the wait to complete.
	/// </summary>
	public  partial class PNConditionalWaitState
	{
		/// <summary>
		/// Condition class that wraps a qflag change on a user. This condition
		/// will be satisified when that qflag is delivered to the user.
		/// </summary>
		protected class QFlagCondition  : Condition
		{
			public uint QFlagMask;
            public DATA_TYPES NotificationType;

			public override string ToString()
			{
				StringBuilder buffer = new StringBuilder().Append(
						"QFlagCondition: Source: ").Append(
						Source.UserId.ToString("x")).Append(
						", Target: ").Append(
						Target.UserId.ToString("x")).Append(
						", QFlags: ").Append(
						QFlagMask.ToString("x8")).Append(
						", Active: ").Append(
						Active);

				return buffer.ToString();
			}

            public override bool CheckNotification(UserNotification noti)
            {
                bool check = false;
                switch (noti.NotificationDataType)
                {
                    case DATA_TYPES.eAvatar:
                        break;
                    case DATA_TYPES.eBasicPresence:
                        {
                            PNUser.BuddyInfo buddyInfo = Target.GetBuddyInfo(Source.UserId);
                            check = (null != buddyInfo) && (noti.SubscriptionData.data != null);

                            // Check peers fallthrough
                            if (!check)
                            {
                                PNUser.PeerInfo peerInfo = Target.GetPeerInfo(Source.UserId);
                                check = (null != peerInfo) && (noti.SubscriptionData.data != null);
                            }

                            break;
                        }
                    case DATA_TYPES.eBasicProfile:
                        break;
                    case DATA_TYPES.eConnSrvLocation:
                        break;
                    case DATA_TYPES.eExtendedPresence:
                        break;
                    case DATA_TYPES.eExtendedProfile:
                        break;
                    case DATA_TYPES.eFriendsList:
                        break;
                    case DATA_TYPES.ePartyInfo:
                        break;
                    case DATA_TYPES.eRichPresenceString:
                        {
                            PNUser.BuddyInfo buddyInfo = Target.GetBuddyInfo(Source.UserId);
                            check = (null != buddyInfo) && (noti.SubscriptionData.data != null);

                            // Check peers fallthrough
                            if (!check)
                            {
                                PNUser.PeerInfo peerInfo = Target.GetPeerInfo(Source.UserId);
                                check = (null != peerInfo) && (noti.SubscriptionData.data != null);
                            }

                            break;
                        }

                    default:
                        break;
                }

                if (check)
                {
                    Global.RO.Debug("Matched Notification: 0x{0:x} for Source: {1:x}, Target: {2:x}",
                            noti.NotificationDataType.ToString(), Source.UserId, Target.UserId);
                }

                return check;
                
            }

			public override bool Check(QValPacket qval)
			{
				// Read all qvals for the target
				bool check = false;
				if((qval.QFlags & QFlagMask) != 0)
				{
					// See if the correct target user was dequeued
					if(0 != (QFlagMask & XonPresNoti.QFLAG_MASK_BUDDY_REQ))
					{
						PNUser.BuddyInfo info = Target.GetBuddyInfo(Source.UserId);
						check = ((null != info) && (XonPresNoti.P_BUDDY_STATUS_PENDING == info.Status));
					}
					if(0 != (QFlagMask & XonPresNoti.QFLAG_MASK_LIST_CHANGE))
					{
						PNUser.BuddyInfo info = Target.GetBuddyInfo(Source.UserId);
						check = (null != info); 
					}
					if(0 != (QFlagMask & XonPresNoti.QFLAG_MASK_PRESENCE))
					{
						PNUser.BuddyInfo info = Target.GetBuddyInfo(Source.UserId);
						check = (null != info) ; //&& (null != info.Presence); 
					}
					if(0 != (QFlagMask & XonPresNoti.QFLAG_MASK_INVITE))
					{
						PNUser.InvitationInfo info = Target.GetInvitationInfo(Source.UserId);
						check = (null != info) && (null != info.Invitation);
					}
					if(0 != (QFlagMask & XonPresNoti.QFLAG_MASK_INVITE_ANSWER))
					{
						PNUser.InvitationInfo info = Target.GetInvitationInfo(Target.UserId);
						check = (null != info) && (info.InvitationAnswers.ContainsKey(Source.UserId));
					}
					if(0 != (QFlagMask & XonPresNoti.QFLAG_MASK_PEER_PRESENCE))
					{
						PNUser.PeerInfo info = Target.GetPeerInfo(Source.UserId);
						check = (null != info);// && (null != info.PeerPresence); 
					}
					if(0 != (QFlagMask & XonPresNoti.QFLAG_MASK_PRESENCE_2))
					{
						PNUser.BuddyInfo buddyInfo = Target.GetBuddyInfo(Source.UserId);
						check = (null != buddyInfo) && (buddyInfo.RichPresenceData != null); 

						// Check peers fallthrough
						if(!check)
						{
							PNUser.PeerInfo peerInfo = Target.GetPeerInfo(Source.UserId);
							check = (null != peerInfo) && (null != peerInfo.RichPresenceData); 
						}
					}
				}

				if(check)
				{
					Global.RO.Debug("Matched QFlagMask: 0x{0:x} for Source: {1:x}, Target: {2:x}", 
							qval.QFlags, Source.UserId, Target.UserId);
				}

				return check;
			}
		}

		/// <summary>
		/// Condition class that wraps a messaging qval change.
		/// will be satisified when that qval data is delivered to the user.
		/// </summary>
		protected class MessagingCondition : Condition
		{
			public uint DataFlags;
			public uint MsgType;

            public override bool CheckNotification(UserNotification noti)
            {
                throw new Exception("Call Check with Qval");
            }
			public override string ToString()
			{
				StringBuilder buffer = new StringBuilder();

                buffer.Append("MessagingCondition: Source: ");
                buffer.Append(Source.UserId.ToString("x"));

                buffer.Append(", Target: ");
                buffer.Append(Target.UserId.ToString("x"));

                buffer.Append(", DataFlags: ");
                buffer.Append(DataFlags.ToString("x8"));

                buffer.Append(", MsgType: ");
                buffer.Append(MsgType.ToString("x2"));

                buffer.Append(", Active: ");
                buffer.Append(Active);

				return buffer.ToString();
			}

			public override bool Check(QValPacket qval)
			{
				// Read all qvals for the target
				bool check   = false;
				uint msgId   = 0;
				uint msgData = 0;

				PNUser.MessageInfo []rgInfo = Target.GetMessageInfoFrom(Source);
				foreach(PNUser.MessageInfo info in rgInfo)
				{
					// Check the found item from the sender
					// and the dataflags specified match
					if(    (0 == DataFlags || DataFlags == (info.Data & DataFlags)) 
						&& (0 == MsgType || ((info.Data >> 24 & 0xff) == MsgType))
						&& (null == info.Message || info.Message.SenderID == Source.UserId))
					{
						check    = true;
						msgId    = info.Id;
						msgData  = info.Data;
					}
				}

				if(check)
				{
					Global.RO.Debug("Matched MsgId: {0:x}, MsgData: {1:x}, Source: {2:x}, Target: {3:x}", 
							msgId,
							msgData,
							Source.UserId,
							Target.UserId);
				}

				return check;
			}
		}

		/// <summary>
		/// Condition class that wraps a deleted message qval change.
		/// will be satisified when that qval data is delivered to the user.
		/// </summary>
		protected class DeletedMessagingCondition : Condition
		{
			public uint MsgId;

			public override string ToString()
			{
				StringBuilder buffer = new StringBuilder().Append(
						"DeletedMessagingCondition: Source: ").Append(
						Source.UserId.ToString("x")).Append(
						", Target: ").Append(
						Target.UserId.ToString("x")).Append(
						", MsgId: ").Append(
						MsgId.ToString("x8")).Append(
						"Active: ").Append(
						Active);

				return buffer.ToString();
			}

            public override bool CheckNotification(UserNotification noti)
            {
                throw new Exception("Call Check with Qval");
            }

			public override bool Check(QValPacket qval)
			{
				// Read all qvals for the target
				bool check   = false;
				uint msgId   = 0;
				uint msgData = 0;

				PNUser.MessageInfo []rgInfo = Target.GetMessageInfoFrom(Source);
				foreach(PNUser.MessageInfo info in rgInfo)
				{
					// Match message ID, ensure message has been marked deleted
					// by deleted message qval and if the message has been retrieved
					// check that the source ID matches
					if(info.Id == MsgId && true == info.Deleted && (null != info.Message || info.Message.SenderID == Source.UserId))
					{
						check    = true;
						msgId    = info.Id;
						msgData  = info.Data;
					}
				}

				if(check)
				{
					Global.RO.Debug("Matched Deleted MsgId: {0:x}, MsgData: {1:x}, Source: {2:x}, Target: {3:x}", 
							msgId,
							msgData,
							Source.UserId,
							Target.UserId);
				}

				return check;
			}
		}

		/// <summary>
		/// Add a new required qflag that should arive based on the action of 
		/// a certain sender.
		/// </summary>
		/// <param name="qFlagMask">Bits to wait on, usually this will be a single bit. See XonPresNoti for bit definitions.</param>
		/// <param name="sender">Initiator of the action.</param>
		public void AddRequiredQFlag(uint qFlagMask, PNUser source, PNUser target)
		{
			QFlagCondition cond = new QFlagCondition();
			cond.Source = source;
			cond.Target = target;
			cond.QFlagMask = qFlagMask;
			_Conditions.Add(cond);
		}

		/// <summary>
		/// Add a new required messaging qval that should arive based on the action
		/// of the sender. Match the type of the message.
		/// </summary>
		public void AddRequiredMessageType(uint msgType, PNUser source, PNUser target)
		{
			MessagingCondition cond = new MessagingCondition();
			cond.Source    = source;
			cond.Target    = target;
			cond.MsgType   = msgType;
			cond.DataFlags = 0;
			_Conditions.Add(cond);
		}

		/// <summary>
		/// Add a new required messaging qval that should arive based on the action
		/// of the sender. Match the data flags in the message
		/// </summary>
		public void AddRequiredMessageData(uint dataFlags, PNUser source, PNUser target)
		{
			MessagingCondition cond = new MessagingCondition();
			cond.Source    = source;
			cond.Target    = target;
			cond.MsgType   = 0;
			cond.DataFlags = dataFlags;
			_Conditions.Add(cond);
		}

		/// <summary>
		/// Add a new required deleted messaging qval that should arive based on the action
		/// of the sender.
		/// </summary>
		public void AddRequiredDeletedMessageId(uint msgId, PNUser source, PNUser target)
		{
			DeletedMessagingCondition cond = new DeletedMessagingCondition();
			cond.Source = source;
			cond.Target = target;
			cond.MsgId = msgId;
			_Conditions.Add(cond);
		}

        public void WaitOnQValConditions()
        {
            WaitOnQValConditions(false);
        }

        public void WaitOnQValConditions(bool ErrorOnUnexpectedQval)
		{
			DateTime abortTime = DateTime.Now.AddSeconds(MaxTimeout);
			ProgressInfo progress = new ProgressInfo("Waiting on conditions", (uint)_Conditions.Count, 1);

			Global.RO.Debug("PNConditionalWaitState.WaitOnConditions(): begin wait duration {0} seconds", MaxTimeout);

			if(0 == _Conditions.Count)
			{
				Global.RO.Warn("WaitOnConditions(): No conditions have been set.");
				goto lbDone;
			}

			Hashtable targetsHash = new Hashtable();
			ArrayList toRemove = new ArrayList();
			uint activeCount = 0;

			// Mark all conditions active and collect the set 
			// of all targets hashed to target ID
			foreach(Condition cond in _Conditions)
			{
				// Mark condition active cond.Active = true;
				activeCount++;
				cond.Active = true;
				
				// Hang array of conditions off of target ID in hash
				ArrayList conditions = (ArrayList)targetsHash[cond.Target.UserId];
				if(null == conditions)
				{
					conditions = new ArrayList();
					targetsHash[cond.Target.UserId] = conditions;
				}
				conditions.Add(cond);
				Global.RO.Debug("PNConditionalWaitState.WaitOnConditions(): added condition: {0}", cond.ToString());
			}
			
			try
			{
				ArrayList targetsHashToRemove = new ArrayList();

                while(activeCount > 0 && abortTime > DateTime.Now)
				{
                    // Poll qvals for all target users
					QValPacket qval = null;

					targetsHashToRemove.Clear();

					// Loop over each distinct target type
					IDictionaryEnumerator enumerator = targetsHash.GetEnumerator();
					while(enumerator.MoveNext())
					{
						ulong targetId        = (ulong)enumerator.Key; 
						ArrayList conditions  = enumerator.Value as ArrayList;

						// Get the first condition and the target for group of conditions
						PNUser target = (conditions[0] as Condition).Target;

						
						// First check for and process any qvals on target
						if(target.Xbox.ReadUserQValPacket(target.UserId, out qval))
						{
							Global.RO.Debug("PNConditionalWaitState.WaitForConditions(): processing packet: QVal: 0x{0:x8}, QFlags: 0x{1:x8} ({2}), Ids: ({3:x}, {4:x}, {5:x}), Data: ({6:x}, {7:x}, {8:x}), Deleted: ({9:x}, {10:x}, {11:x})", 
										qval.QVal, 
										qval.QFlags, 
										XonPresNoti.BuildQFlagsString(qval.QFlags),
										qval.NewMessageId(0),
										qval.NewMessageId(1),
										qval.NewMessageId(2),
										qval.NewMessageData(0),
										qval.NewMessageData(1),
										qval.NewMessageData(2),
										qval.DeletedMessageId(0),
										qval.DeletedMessageId(1),
										qval.DeletedMessageId(2));

							target.HandleQValPacket(qval);

							// Process the conditions linked to target
							foreach(Condition cond in conditions)
							{
								if(cond.Check(qval))
								{
									cond.Active = false;
									activeCount--;
									toRemove.Add(cond);
									progress.Step();
									Global.RO.Debug("PNConditionalWaitState.WaitForConditions(): matched cond: {0}", cond.ToString());
								}
							}

							if(toRemove.Count > 0)
							{
								// Remove the matched conditions
								foreach(Condition cond in toRemove)
								{
									conditions.Remove(cond);
								}

								// Clear conditions to remove array
								toRemove.Clear();
							}
                            else if (ErrorOnUnexpectedQval)
                            {
                                throw new UnexpectedTestResultException(String.Format("QVal received by User {0} did not match any conditions.", target.UserId));
                            }
						
						} // end qval read

						// Satisfied all of this targets conditions, make for removal
						// and go to next item.
						if(0 == conditions.Count)
						{
							targetsHashToRemove.Add(targetId);
						}
					} // End target hash loop

					// Process any removal targets from the target hash (this cannot be done
					// while using collection enumeration so we do it out of the while loop
					// here.)
					//
					foreach(UInt64 targetId in targetsHashToRemove)
					{
						targetsHash.Remove(targetId);
					}

					Thread.Sleep(PNUser.QValPollingInterval);
				} // End active timeout loop
			} 
			catch(Exception)
			{
				// Log uncaught conditions and re-throw
				progress.Finish();
				Global.RO.Error("PNConditionalWaitState.WaitForConditions(): unexpected exception, current state: \n" + this.ToString());
				throw;
			}

			// Catch timeout condition
			if(activeCount > 0 && abortTime < DateTime.Now)
			{
				progress.Finish();
				throw new TimeOutException((ushort)MaxTimeout, "Timed out waiting on conditions:\n" + this.ToString());
			}

lbDone:
			// Normal or early exit
			progress.Finish();
		}
	}
}





