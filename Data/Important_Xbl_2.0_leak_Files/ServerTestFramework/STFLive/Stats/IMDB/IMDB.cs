using System;
using System.Collections;
using System.Diagnostics;
using ServerTestFramework.LiveService;
using ServerTestFramework;


namespace ServerTestFramework.LiveService.Stats.StatsDBSim
{

	public class StatsException : Exception
	{
		public uint XErr;
		public StatsException(uint Xerr,string message) : base(message)
		{
			XErr=Xerr;
		}
	}

	/// <summary>
	/// Summary description for IMDB.
	/// </summary>
	public class StatsIMDB
	{
		ArrayList PostReqs = new ArrayList();
		ArrayList SetReqs = new ArrayList();
		public PlayerTeamIMDB PlayerDb = new PlayerTeamIMDB();
		public Hashtable ProcIds= new Hashtable();

		public void ClearQueue()
		{
			lock(this)
			{
				PostReqs= new ArrayList();
				SetReqs = new ArrayList();
			}
		}

		public void QueueStatsPost(StatsPostReq req)
		{
			lock(this)
			{
				PostReqs.Add(req);
			}
		}

		public void QueueStatsSet(XRLSetRequest req)
		{
			lock(this)
			{
				SetReqs.Add(req);
			}
		}

		public uint[]  ExecuteSetAll()
		{
			uint[] errors= new uint[SetReqs.Count];
			// we have to increment the global ineration number for each request since we use it to rank user.
			PlayerDb._guiUntier+=1;
			lock(this)
			{
				
				for(int i=0 ; i<SetReqs.Count;i++)
				{
					errors[i]=StatsSetTOIMDB((XRLSetRequest)SetReqs[i]);
				}
			}
			return errors;

		}


		public uint[]  ExecuteAll()
		{
			uint[] errors= new uint[PostReqs.Count];
			// we have to increment the global ineration number for each request since we use it to rank user.
			PlayerDb._guiUntier+=1;
			lock(this)
			{
				
				for(int i=0 ; i<PostReqs.Count;i++)
				{
					errors[i]=PostTOStatsIMDB((StatsPostReq)PostReqs[i]);
				}
			}
			return errors;
		}
		
		
		
		//IsPlayerCondTrue
		public bool  IsCondTrue(StatsProcCall Proc,uint uiTitleId,int paramindex)
		{
			bool retval= false;
			short procindex=0;
			StatParam[] Params =Proc.Params;
			if (paramindex<Params.Length && Params[paramindex]._data is Int16)
				procindex=((short)(Params[paramindex]._data));
			else
				throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"2nd param must be LBID"));
			
			
			if(ProcIds.Contains(procindex)&& (bool)ProcIds[procindex])
			{
				retval=true;
			}
			
			if(procindex ==0)
				retval=true;

			if(procindex!=0 && !ProcIds.Contains(procindex))
				throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"there is no condition proc at index"+(procindex+1)));

			return retval;

		}
		public void  AddToUserConditionMap(StatsProcCall Proc,uint uiTitleId, short procindex)
		{
			ulong Userid =0;
			uint  uiLbId =0;
			byte comptype=0;;
			short statid=0;
			object objvalue= null;
            
			StatParam[] Params =Proc.Params;
			int i=0;

			if (Params[i] is StatParamPuid )
			{
				Userid=(ulong)(Params[i++]._data);
				
			}
			else
				throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"1st params is not users"));

			if (i<Params.Length && Params[i]._data is Int32)
				uiLbId=(uint)((int)(Params[i++]._data));
			else
				throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"2nd param must be LBID"));

			if (i<Params.Length && Params[i]._data is byte)
				comptype=((byte)(Params[i++]._data));
			else
				throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"3nd param must be CompType"));
			
			if (i<Params.Length && Params[i]._data is Int16)
				statid=((short)(Params[i++]._data));
			else
				throw (new StatsException(HResult.XONLINE_E_STAT_BAD_REQUEST,"4th param must be statID"));
			if (i<Params.Length )
				objvalue=((Params[i++]._data));
			

			
			// insert the proc id & val= true if condition Succeed or val=false
			if(PlayerDb.VerifyStatID(uiTitleId,uiLbId,Userid,statid,objvalue,comptype))
				ProcIds.Add((short)(procindex+1),true);
			else
				ProcIds.Add((short)(procindex+1),false);
			
			
			

		}

		protected uint StatsSetTOIMDB(XRLSetRequest req)
		{
			uint Xerr=0;
			try
			{
				// add data to in memroy stats
				if(req.SetReq.Length >20)
				{
					Xerr= HResult.XONLINE_E_STAT_TOO_MANY_SPECS;
					Global.RO.Warn("IMDB:- Records greater then MAx Allowed ");
					return Xerr;
				}

				for(int i=0; i <req.SetReq.Length;i++)
				{
					try
					{
						PlayerDb.SetUserStats(req.SetReq[i]);
					}
					catch(StatsException sExp)
					{
						Xerr= sExp.XErr;
						Global.RO.Warn("IMDB:-"+sExp.Message);
						if(Xerr!=HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT)
							break;
					}
				}
			}
			catch(StatsException sExp)
			{
				Xerr= sExp.XErr;
				Global.RO.Warn("IMDB:-"+sExp.Message);
			}

			return Xerr;
		}

		protected uint PostTOStatsIMDB(StatsPostReq req)
		{
			uint Xerr=0;
			uint titleid =req.data.TitleID;
			ProcIds.Clear();
			

			StatsProcCall[]  tProcCalls = req.data.ProcCalls;

			if(tProcCalls.Length>1000)
			{
				Xerr= HResult.XONLINE_E_STAT_TOO_MANY_PROCEDURES;
				Global.RO.Warn("IMDB:- Too Many Procedures max is 1000");
				return Xerr;
			}

			try
			{
				for( int i=0; i<tProcCalls.Length;i++)
				{
					try
					{
						if(tProcCalls[i].ProcID<StatProcIDs.Replace ||tProcCalls[i].ProcID>StatProcIDs.MuSigmaEx)
							throw new StatsException(HResult.XONLINE_E_STAT_INVALID_PROCEDURE,"INVALID_PROCEDURE "+tProcCalls[i].ProcID);

						if( tProcCalls[i].ProcID==StatProcIDs.CondPlayer)
							AddToUserConditionMap(tProcCalls[i],titleid,(short)i);
						else if( tProcCalls[i].ProcID==StatProcIDs.Replace && IsCondTrue(tProcCalls[i],titleid,2))
							PlayerDb.Replace(tProcCalls[i],titleid);
						else if( tProcCalls[i].ProcID==StatProcIDs.Min && IsCondTrue(tProcCalls[i],titleid,2))
							PlayerDb.Min(tProcCalls[i],titleid);
						else if( tProcCalls[i].ProcID==StatProcIDs.Max && IsCondTrue(tProcCalls[i],titleid,2))
							PlayerDb.Max(tProcCalls[i],titleid);
						else if( tProcCalls[i].ProcID==StatProcIDs.Add && IsCondTrue(tProcCalls[i],titleid,2))
							PlayerDb.Add(tProcCalls[i],titleid);
						else if( tProcCalls[i].ProcID==StatProcIDs.Elo && IsCondTrue(tProcCalls[i],titleid,3))
							PlayerDb.Elo(tProcCalls[i],titleid);
						else if( tProcCalls[i].ProcID==StatProcIDs.MuSigma && IsCondTrue(tProcCalls[i],titleid,1))
                            PlayerDb.MuSigma(tProcCalls[i],titleid);
                        else if( tProcCalls[i].ProcID==StatProcIDs.MuSigmaEx && IsCondTrue(tProcCalls[i],titleid,1))
                            PlayerDb.MuSigmaEx(tProcCalls[i],titleid);
					}
					catch(StatsException sExp)
					{
						Xerr= sExp.XErr;
						Global.RO.Warn("IMDB:-"+sExp.Message);
						if(Xerr!=HResult.XONLINE_S_STAT_CAN_UPLOAD_ATTACHMENT)
							break;
					}

						
						
				}

				

			}
			catch(StatsException sExp)
			{
				Xerr= sExp.XErr;
				Global.RO.Warn("IMDB:-"+sExp.Message);
			}

			return Xerr;
		}

				
	}
}
