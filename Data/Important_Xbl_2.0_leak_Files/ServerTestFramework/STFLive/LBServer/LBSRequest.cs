using System;
using System.IO;
using System.Collections;
using ServerTestFramework;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.LiveService.LBServer
{

	public class ProcIds
	{
		public static int CreateLb  = 1;
		public static int DeleteLb  = 2;
		public static int DeleteTitle = 6;
		
		//

		public static int LbProcIdDeleteLbFromMemoryOnly = 12;
		public static int LbProcIdSetLbToReadOnly        = 13;
		public static int  LbProcIdSetLbToReadWrite       = 14; 
		public static int  LbProcIdIsSafeToDeleteLb       = 15;
		public static int  LbProcIdCreateAndLoadOneLb     = 16;
		public static int  LbProcIdGetLbStatus            = 17;

		public static int TestAutoResetLb               = 1001;
		public static int TestAutoDecayLb               = 1002;
		public static int TestChangeLastUpdateTimeLb               = 1003;
		public static int TestTrimLb               = 1004;
	}

	public class StatsMessage
	{
		public ProcCall ProcDef=null;
		public virtual ProcCall GetProc()
		{
			return ProcDef;
		}
	}

	/* public class StatsEnum :StatsMessage
	{
		public StatsEnum(int title,int lbid,int startrank,int count)
		{
			ProcDef = new ProcCall(ProcIds.StatEnum,3);
			ProcDef.AddParam(title);
			ProcDef.AddParam(lbid);
			ProcDef.AddParam(startrank);
			ProcDef.AddParam(count);
		}

	}

	public class StatsRead:StatsMessage
	{
        public StatsRead(int title,int lbid,long puid)
		{
			ProcDef = new ProcCall(ProcIds.StatRead,3);
			ProcDef.AddParam(title);
			ProcDef.AddParam(lbid);
			ProcDef.AddParam(puid);
		}
	
	}

	public class StatsWrite:StatsMessage
	{
		public StatsWrite(int title,int lbid,long puid,short statscount)
		{
			short paramcount = (short)(statscount*2+5);
			ProcDef = new ProcCall(ProcIds.StatWrite,paramcount);
			ProcDef.AddParam(title);
			ProcDef.AddParam(lbid);
			ProcDef.AddParam(puid);
			ProcDef.AddParam((long)0);
			ProcDef.AddParam(statscount);
			
		}

		public void AddStats(short id,int data)
		{
			ProcDef.AddParam(id);
			ProcDef.AddParam(data);
		}
		public void AddStats(short id,long data)
		{
			ProcDef.AddParam(id);
			ProcDef.AddParam(data);
		}
		public void AddStats(short id,double data)
		{
			ProcDef.AddParam(id);
			ProcDef.AddParam(data);
		}
		public void AddStats(short id,string data)
		{
			ProcDef.AddParam(id);
			ProcDef.AddParam(data);
		}
			
	}
	*/

	public class CreateLB :StatsMessage
	{
		public CreateLB(int title, int LBid, string Params)
		{
			ProcDef= new ProcCall(ProcIds.CreateLb,3);
			ProcDef.AddParam(title);
			ProcDef.AddParam(LBid);
			ProcDef.AddParam(Params);

		}
		
	}

	public class DeleteLb:StatsMessage
	{
		public DeleteLb(int title, int LBid)
		{
			ProcDef= new ProcCall(ProcIds.DeleteLb,2);
			ProcDef.AddParam(title);
			ProcDef.AddParam(LBid);
			
		}
		
	}


	public class DeleteTitle:StatsMessage
	{
		public DeleteTitle(int title)
		{
			ProcDef= new ProcCall(ProcIds.DeleteTitle,1);
			ProcDef.AddParam(title);
		}
		
	}


	public class SetLbToReadOnly :StatsMessage
	{
		public SetLbToReadOnly(int title, int LBid)
		{
			ProcDef= new ProcCall(ProcIds.LbProcIdSetLbToReadOnly,2);
			ProcDef.AddParam(title);
			ProcDef.AddParam(LBid);
		}
		
	}

	public class SetLbToReadWrite :StatsMessage
	{
		public SetLbToReadWrite(int title, int LBid)
		{
			ProcDef= new ProcCall(ProcIds.LbProcIdSetLbToReadWrite,2);
			ProcDef.AddParam(title);
			ProcDef.AddParam(LBid);
		}
		
	}

	public class LoadOneLb :StatsMessage
	{
		public LoadOneLb(int title, int LBid)
		{
			ProcDef= new ProcCall(ProcIds.LbProcIdCreateAndLoadOneLb,2);
			ProcDef.AddParam(title);
			ProcDef.AddParam(LBid);
		}
		
	}

	public class UnLoadOneLb :StatsMessage
	{
		public UnLoadOneLb(int title, int LBid)
		{
			ProcDef= new ProcCall(ProcIds.LbProcIdDeleteLbFromMemoryOnly,2);
			ProcDef.AddParam(title);
			ProcDef.AddParam(LBid);
		}
		
	}


	public class IsSafeToDeleteLb :StatsMessage
	{
		public IsSafeToDeleteLb(int seed)
		{
			ProcDef= new ProcCall(ProcIds.LbProcIdIsSafeToDeleteLb,1);
			ProcDef.AddParam(seed);
		}
		
	}


	public class TestAutoReset:StatsMessage
	{
		public TestAutoReset(long dtime)
		{
			ProcDef= new ProcCall(ProcIds.TestAutoResetLb,1);
			ProcDef.AddParam(dtime);
		}
		
	}

	public class TestAutoDecay:StatsMessage
	{
		public TestAutoDecay(long dtime)
		{
			ProcDef= new ProcCall(ProcIds.TestAutoDecayLb,1);
			ProcDef.AddParam(dtime);
		}
		
	}
	public class TestTrimLb:StatsMessage
	{
		public TestTrimLb()
		{
			ProcDef= new ProcCall(ProcIds.TestTrimLb,0);
			
		}
		
	}

	public class TestChangeLastUpdateTime:StatsMessage
	{
		public TestChangeLastUpdateTime(int title,int lbid,int ndays)
		{
			ProcDef= new ProcCall(ProcIds.TestChangeLastUpdateTimeLb,3);
			ProcDef.AddParam(title);
			ProcDef.AddParam(lbid);
			ProcDef.AddParam(ndays);
		}
		
	}



	/// <summary>
	/// Summary description for LBSRequest.
	/// </summary>
	public class LBSRequest
	{
		public ArrayList ProcCalls = new ArrayList();
		
		public LBSRequest()
		{
		}

		public void AddProc(ProcCall proc)
		{
			ProcCalls.Add(proc);
		}

		public void AddProc(CreateLB proc)
		{
			ProcCalls.Add(proc.GetProc());
		}

		public void AddProc(DeleteTitle proc)
		{
			ProcCalls.Add(proc.GetProc());
		}

		public void AddProc(DeleteLb proc)
		{
			ProcCalls.Add(proc.GetProc());
		}
		
		

		public void AddProc(TestAutoReset proc)
		{
			ProcCalls.Add(proc.GetProc());
		}
		public void AddProc(TestAutoDecay proc)
		{
			ProcCalls.Add(proc.GetProc());
		}
		public void AddProc(TestChangeLastUpdateTime proc)
		{
			ProcCalls.Add(proc.GetProc());
		}

		public void AddProc(StatsMessage proc)
		{
			ProcCalls.Add(proc.GetProc());
		}

			
	}
}
