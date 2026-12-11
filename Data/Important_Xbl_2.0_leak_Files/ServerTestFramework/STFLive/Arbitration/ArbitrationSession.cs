using System;
using System.Collections;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Arbitration;
using ServerTestFramework.LiveService.Presence;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Arbitration
{
	/// <summary>
	/// This is a wrapper class that represents a shared arbitration session
	/// which you would use to
	/// </summary>
	///
	public class ArbSessionBase
	{

		protected ArrayList machines= new ArrayList();
		public ulong SessionId;
		public ulong SessionNonce;
		public uint TitleId;

		public ArbSessionBase(uint title)
		{
			TitleId = title;
			RandomEx rand = new RandomEx();
			SessionId = rand.NextUlong();
			SessionNonce = rand.NextUlong();
		}



		public class Machine
		{
			public ulong []Users;
			public uint UserCount;
			public ulong MachinePuid;


			public Machine()
			{
				UserCount = 0;
				Users = new ulong[4];
				MachinePuid = new RandomEx().NextPuid();
			}

			public void AddUser(ulong userPuid)
			{
				Users[UserCount++] = userPuid;
			}
		}


	}
	public class ArbitrationSession :ArbSessionBase
	{
		public enum SessionType
		{
			Stats=0,
			Competition=1

			// TODO: add more session types as needed
		}



		SessionType Type;

		public ushort Flags;

		public ArbitrationSession(SessionType type, uint titleId):base(titleId)
		{
			Type = type;
			switch(type)
			{
				case SessionType.Competition:
					Flags = XRLRegister.Flags.IsTournament;
					break;
				case SessionType.Stats:
					Flags =0;
					break;
				// TODO: add more flags here
			}
		}

		/// <summary>
		/// Create a new machine participating in the session.
		/// </summary>
		/// <returns>Index of machine for later calls to AddUser</returns>
		public uint AddMachine()
		{
			uint index = (uint)machines.Count;
			machines.Add(new Machine());
			return index;
		}

		/// <summary>
		/// Add a user playing on a machine by index.
		/// </summary>
		/// <param name="machine">Index of machine in session</param>
		/// <param name="userPuid">Unique ID of user</param>
		public void AddUser(uint machineId, ulong userPuid,ulong[] TeamPuids)
		{
			if(machineId >= machines.Count)
				throw new IndexOutOfRangeException("Machine index: " + machineId + " is out of range");

			Machine m = (Machine)machines[(int)machineId];
			if(m.UserCount > 3)
				throw new IndexOutOfRangeException("Machine index: " + machineId + " already has 4 participating users");


    		m.AddUser(userPuid);
		}

		/// <summary>
		/// Add a single user playing on their own machine.
		/// </summary>
		/// <param name="userPuid">The unique ID of the user</param>
		public void AddUser(ulong userPuid)
		{
			AddUser(AddMachine(), userPuid,null);
		}

		/// <summary>
		/// Add a single user playing on their own machine.
		/// </summary>
		/// <param name="userPuid">The unique ID of the user</param>
		public void AddUser(ulong userPuid,ulong[] teamPuids)
		{
			AddUser(AddMachine(), userPuid,teamPuids);
		}

		public void RegisterParticipants()
		{
			foreach(Machine m in machines)
			{
				XRLRegister register = new XRLRegister(this, m.Users, m.UserCount);
				register.machinePuid = m.MachinePuid;
				System.Console.WriteLine("XRLRegister"+register.machinePuid);
				register.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xarb));
			}
		}

		public void ReportSingleResult(byte[] bundle)
		{
			//if(Type != SessionType.Competition)
			//	throw new InvalidOperationException("Session was not created as a competition, you cannot report tournement results");

			foreach(Machine m in machines)
			{
				XRLReportResult report = new XRLReportResult();
				report.machinePuid = m.MachinePuid;
				report.sessionId = SessionId;
				report.sessionNonce = SessionNonce;
				report.titleId = TitleId;

				if(Flags == (ushort)SessionType.Competition)
				{
					report.flags |= XRLReportResult.Flags.TournamentBundleInfoSubmit;
					report.tournamentBundle = new TournamentBundle();
					report.tournamentBundle.bundle=bundle;
				}
				else if (Flags ==(ushort) SessionType.Stats)
				{
					report.flags |= XRLReportResult.Flags.StatsBundleInfoSubmit;
					report.statsBundle = new StatsBundle();
					report.statsBundle.bundle=bundle;
				}



				report.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xarb));
			}
		}

		// TODO: add other reporting wrappers here
	}
}
