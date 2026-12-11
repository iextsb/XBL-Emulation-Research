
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
	public partial class PNConditionalWaitState
	{
		protected abstract class Condition
		{
			public bool   Active;
			public PNUser Source;
			public PNUser Target;

			public abstract bool Check(QValPacket qval);
            public abstract bool CheckNotification(UserNotification noti);
		}

		ArrayList  _Conditions;
		ArrayList  _Completed;

		public uint MaxTimeout;


		/// <summary>
		/// Create a new conditional wait state for a target user. A default of 5 seconds
		/// will be used for the wait timeout.
		/// </summary>
		/// <param name="user">User to act as the target</param>
		public PNConditionalWaitState() : this(60)
		{
		}
		
		
		/// <summary>
		/// Create a new conditional wait state for a target user.
		/// </summary>
		/// <param name="user">User to act as the target</param>
		/// <param name="maxTimeoutSeconds">Timeout in seconds for the wait state</param>
		public PNConditionalWaitState(uint maxTimeoutSeconds)
		{
			_Conditions = new ArrayList();
			_Completed = new ArrayList();
			MaxTimeout = maxTimeoutSeconds;
		}

		/// <summary>
		/// Add a new required qflag that should arive based on the action of 
		/// a certain sender.
		/// </summary>
		/// <param name="qFlagMask">Bits to wait on, usually this will be a single bit. See XonPresNoti for bit definitions.</param>
		/// <param name="sender">Initiator of the action.</param>
        public void AddRequiredNotification(DATA_TYPES notificationType, PNUser source, PNUser target)
        {
            QFlagCondition cond = new QFlagCondition();
            cond.Source = source;
            cond.Target = target;
            cond.NotificationType = notificationType;
            _Conditions.Add(cond);
        }

		/// <summary>
		/// Build a condition string.
		/// </summary>
		/// <returns>A string representing all conditions currently unsatisfied</returns>
		public override string ToString()
		{
			StringBuilder buffer = new StringBuilder(512);
			uint count = 0;

			foreach(Condition cond in _Conditions)
			{
				if(cond.Active)
				{
					buffer.Append(String.Format("[{0}]: {1}\n", 
								count, 
								cond.ToString()));
				}
				count++;
			}

			return buffer.ToString();
		}

        public void WaitOnConditions()
        {
            WaitOnConditions(false);
        }

		/// <summary>
		/// Wait on all conditions.
		/// </summary>
		public void WaitOnConditions(bool ErrorOnUnexpectedQval)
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
					//QValPacket qval = null;

					targetsHashToRemove.Clear();

					// Loop over each distinct target type
					IDictionaryEnumerator enumerator = targetsHash.GetEnumerator();
					while(enumerator.MoveNext())
					{
						ulong targetId        = (ulong)enumerator.Key; 
						ArrayList conditions  = enumerator.Value as ArrayList;

						// Get the first condition and the target for group of conditions
						PNUser target = (conditions[0] as Condition).Target;


                        List<UserNotification> notis = new List<UserNotification>();
                        target.Xbox.GetUserNotificationFromQueue(target.UserId, out notis);

                        foreach (UserNotification n in notis)
                        {
                            Global.RO.Debug("PNConditionalWaitState.WaitForConditions(): processing notification: From:{0}, To:{1}, Type:{2}, RecievedOn:{3}", n.FromXuid, n.ForXuid, n.NotificationDataType.ToString(), n.NotificationReceivedTime);
                            target.Xbox.ProcessTCPNotification(n);
                            foreach (Condition cond in conditions)
                            {
                                if (cond.CheckNotification(n))
                                {
                                    cond.Active = false;
                                    activeCount--;
                                    toRemove.Add(cond);
                                    progress.Step();
                                    Global.RO.Debug("PNConditionalWaitState.WaitForConditions(): matched cond: {0}", cond.ToString());
                                }
                            }

                            if (toRemove.Count > 0)
                            {
                                // Remove the matched conditions
                                foreach (Condition cond in toRemove)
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

                        }
                        ////if (target.Xbox.GetUserNotificationFromQueue(target.UserId, out
                        //// First check for and process any qvals on target
                        //if(target.Xbox.ReadUserQValPacket(target.UserId, out qval))
                        //{
                        //    Global.RO.Debug("PNConditionalWaitState.WaitForConditions(): processing packet: QVal: 0x{0:x8}, QFlags: 0x{1:x8} ({2}), Ids: ({3:x}, {4:x}, {5:x}), Data: ({6:x}, {7:x}, {8:x}), Deleted: ({9:x}, {10:x}, {11:x})", 
                        //                qval.QVal, 
                        //                qval.QFlags, 
                        //                XonPresNoti.BuildQFlagsString(qval.QFlags),
                        //                qval.NewMessageId(0),
                        //                qval.NewMessageId(1),
                        //                qval.NewMessageId(2),
                        //                qval.NewMessageData(0),
                        //                qval.NewMessageData(1),
                        //                qval.NewMessageData(2),
                        //                qval.DeletedMessageId(0),
                        //                qval.DeletedMessageId(1),
                        //                qval.DeletedMessageId(2));

                        //    target.HandleQValPacket(qval);

                        //    // Process the conditions linked to target
                        //    foreach(Condition cond in conditions)
                        //    {
                        //        if(cond.Check(qval))
                        //        {
                        //            cond.Active = false;
                        //            activeCount--;
                        //            toRemove.Add(cond);
                        //            progress.Step();
                        //            Global.RO.Debug("PNConditionalWaitState.WaitForConditions(): matched cond: {0}", cond.ToString());
                        //        }
                        //    }

                        //    if(toRemove.Count > 0)
                        //    {
                        //        // Remove the matched conditions
                        //        foreach(Condition cond in toRemove)
                        //        {
                        //            conditions.Remove(cond);
                        //        }

                        //        // Clear conditions to remove array
                        //        toRemove.Clear();
                        //    }
                        //    else if (ErrorOnUnexpectedQval)
                        //    {
                        //        throw new UnexpectedTestResultException(String.Format("QVal received by User {0} did not match any conditions.", target.UserId));
                        //    }
						
                        //} // end qval read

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

					Thread.Sleep(PNUser.NotificationPollingInterval);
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





