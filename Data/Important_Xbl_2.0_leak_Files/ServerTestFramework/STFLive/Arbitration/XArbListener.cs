using System;
using System.Windows.Forms;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Presence;


namespace ServerTestFramework.LiveService.Arbitration
{
	public class Stressbundle: WireData
	{
		public int	UsersLen=0;
		public ulong[]	Users = null;
		public int	randamdataLen=0;
		public byte []  randamdata=null;

		public override void WriteStream(BinaryWriter binaryWriter)
		{
			if (Users != null)
			{
				UsersLen = Users.Length;
				binaryWriter.Write(UsersLen);
				foreach (ulong user in Users)
				{
					binaryWriter.Write(user);
				}
			}
			else
			{
				binaryWriter.Write(UsersLen);
			}
			if (randamdata != null)
			{
				randamdataLen = randamdata.Length;
				binaryWriter.Write(randamdataLen);
				binaryWriter.Write(randamdata);
			}
			else
			{
				binaryWriter.Write(randamdataLen);
			}
		}

	}
	public class StressSessionHandler
	{
		private static Hashtable Activeht = Hashtable.Synchronized(new Hashtable(20000)); 
		private static Hashtable InActiveht = Hashtable.Synchronized(new Hashtable(20000));
		private static Hashtable BackUP = Hashtable.Synchronized(new Hashtable(20000)); 
		private static int MaxSessionTime = 600 ;  // in seconds
		private DateTime ActiveTime;
		public System.Threading.Timer tmr;
		private static long FailCount;

		void ClearSessions(Object state)
		{
			lock(InActiveht)
			{
				lock(BackUP)
				{
					Hashtable tmp= InActiveht;
					InActiveht= BackUP;
					BackUP=tmp;
				}
			}
			// TODO Add Code to check
			// Go through the backup and see if all  sessions not recived are problamitic. else increment the Fail count.
			FailCount += BackUP.Count;
			Global.RO.Error("Invalid Session Count :"+FailCount);
			BackUP.Clear();
		}

		public StressSessionHandler()
		{
			ActiveTime= DateTime.UtcNow;
			ActiveTime.AddSeconds(MaxSessionTime*2);
			tmr = new System.Threading.Timer(new TimerCallback(ClearSessions), null,Timeout.Infinite, Timeout.Infinite);
		}

		public bool Contains(object Key)
		{
			bool contains= false;
/*
			if(InActiveht.Count > 0)
				contains = InActiveht.Contains(Key);
			else
			{	
				// if the time is 3 times the session time Swap
				lock(this)
				{
					if(DateTime.Compare(ActiveTime, DateTime.UtcNow)<0)
					{
						lock(Activeht)
						{
							lock(InActiveht)
							{
								Hashtable tmp=Activeht;
								Activeht = InActiveht;
								InActiveht=tmp;
								ActiveTime= DateTime.UtcNow;
								ActiveTime.AddSeconds(MaxSessionTime*2);
								tmr.Change((MaxSessionTime*1000)*2, Timeout.Infinite );

							}

						}
					}
				}
			}
*/
			if(!contains)
				contains = Activeht.Contains(Key);
			return contains;
		}

		public void Remove(object Key)
		{
			if(InActiveht.Count > 0 && InActiveht.Contains(Key))
				InActiveht.Remove(Key);
			else
				Activeht.Remove(Key);
		}

		public void Add(object key ,object Value)
		{
			Activeht.Add(key,Value);
		}

	}

	/// <summary>
	/// XArbListener threads listen for stats or query posts back from Arbitration server.
	/// </summary>
	/// 
	public class XArbListener : XHttpListenerIOCP
	{
		//Type of listners
		public enum types
		{
			invalid=0,
			stats,
			query
		}

		//Data structure stored in hash table
		public class SlotData
		{
			public BundledAuthData authData=null;
			public byte[] bundle= null;
		}


		//Protected member variables
		protected types listenerType= types.invalid;
		protected string ListnerName=null;
		public static AutoResetEvent aRE = new AutoResetEvent(false);

		//Static regular expressions
		private static Regex _regexBundledAuthData = new Regex(@"^BundledAuthData: (?<authdata>.*)\r", RegexOptions.Compiled | RegexOptions.Multiline);
		private static Regex _regexSessionIdNonce = new Regex(@"^POST /\w(?<sessionidnonce>\w{32})(?<bundlesize>\w{8})",RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.Multiline);
		

		
		//The hashtable
		public Hashtable ht = Hashtable.Synchronized(new Hashtable()); 
		public static bool IsStress=false;

		// this table is used only in case fo stress.
		public static StressSessionHandler  Stressht= new StressSessionHandler();
		static RandomEx RandomGen = new RandomEx();

		//Initialize member variable in constructor
		public XArbListener(types type, int listenPort): base(listenPort)
		{			
			Initialize(type);
		}
		public XArbListener(types type, int listenPort, string name, int Delay, int MaxConnection) : base(listenPort, Delay, MaxConnection)
		{	ListnerName = name;
			Initialize(type);
		}

		private void Initialize(types type)
		{
			listenerType=type;
			int availWorkerThreads, availCompletionPortThreads;
			ThreadPool.GetAvailableThreads(out availWorkerThreads, out availCompletionPortThreads);
			if (Global.RO != null)
			{
				Global.RO.Info("Available Worker Threads is:" + availWorkerThreads);
				Global.RO.Info("Available Completion Port Threads is:" + availCompletionPortThreads);
			}
		}

		//Stop the listner
		public override void Stop()
		{
			base.Stop();
			XArbListener.aRE.Set();
		}

		//Clear the slots
		public bool ClearSlots()
		{
			ht.Clear();
			return true;
		}

		//Remove a slot
		public void RemoveSlot(ulong sessionId, ulong sessionNonce)
		{
			ht.Remove(sessionId.ToString("X16")+sessionNonce.ToString("X16"));
		}

		//Get a slot and then remove it
		public bool GetSlot(ulong sessionId, ulong sessionNonce, out SlotData slotData)
		{
			return GetSlot(sessionId, sessionNonce, out slotData, true, new TimeSpan(0,0,0));
		}

		//Get a slot (wait for it) and then remove it
		public bool GetSlot(ulong sessionId, ulong sessionNonce, out SlotData slotData, TimeSpan ts)
		{
			return GetSlot(sessionId, sessionNonce, out slotData, true, ts);
		}

		//Get a slot and leave it
		public bool PeekSlot(ulong sessionId, ulong sessionNonce, out SlotData slotData)
		{
			return GetSlot(sessionId, sessionNonce, out slotData, false, new TimeSpan(0,0,0));
		}

		//Get a slot (wait for it) and leave it
		public bool PeekSlot(ulong sessionId, ulong sessionNonce, out SlotData slotData, TimeSpan ts)
		{
			return GetSlot(sessionId, sessionNonce, out slotData, false, ts);
		}

		//Slot get/peek helper
		protected bool GetSlot(ulong sessionId, ulong sessionNonce, out SlotData slotData, bool destroy, TimeSpan ts)
		{
			slotData=null;

			//Look up the item with the key or wait
			object obj=null;
			obj=ht[sessionId.ToString("X16")+sessionNonce.ToString("X16")];
			long waitTicks = ts.Ticks;
			long startTime = DateTime.Now.Ticks;
			while ((obj==null)&&(waitTicks>0))
			{
				XArbListener.aRE.WaitOne(new TimeSpan(waitTicks),true);
				string key = sessionId.ToString("X16")+sessionNonce.ToString("X16");
				obj=ht[sessionId.ToString("X16")+sessionNonce.ToString("X16")];
				if (obj==null)
				{	
					waitTicks-=DateTime.Now.Ticks-startTime;
				}
			}
			if (obj==null)
			{
				return false;
			}

			slotData=(SlotData)obj;

			if (destroy)
			{
				RemoveSlot(sessionId, sessionNonce);
			}

			return true;
		}
		
		//Parse the incoming request an store it
		public override bool ProcessData(byte[] bytes,int bundleIndex, int contentLength)
		{
			System.Diagnostics.Debug.WriteLine("XArbListener: Entered ProcessData()");
			bool retval= false;
			string sessionidnonce=null;
			uint bundleSize=0;
			byte[] tmpBytes=null;
			System.Text.ASCIIEncoding AE=new System.Text.ASCIIEncoding();
			string sURL = AE.GetString(bytes,0,bundleIndex);

			bool parseevertthing= true;

			//Allocate new Bundle of Data to store
			Match match = null;
			SlotData sd = new SlotData();

			

			try
			{
				//Get SessionId, Nonce and Bundle Length from the URL
				match = _regexSessionIdNonce.Match(sURL);
				if (match.Success)
				{
					sessionidnonce=match.Groups["sessionidnonce"].Value;
					bundleSize=System.UInt32.Parse(match.Groups["bundlesize"].Value,System.Globalization.NumberStyles.HexNumber);
				}
				else
				{
					Global.RO.Error("regex match for sessionidnonce failed");
					return false ;
				}

				if(XArbListener.IsStress)
				{
					// Validate the response from the server 5% of the time
					int val = RandomGen.Next(0,20);
					if (val < 19)
					{
						parseevertthing = false;
					}
				}

				if(parseevertthing)
				{
					//Store Auth Data
					match = _regexBundledAuthData.Match(sURL);
					if (match.Success)
					{
						sd.authData=new BundledAuthData(match.Groups["authdata"].ToString());
					}
					//Store the bundle
					if ((bundleIndex>=0) && (bundleSize<=contentLength))
					{
						sd.bundle=new byte[bundleSize];
						Array.Copy(bytes,bundleIndex,sd.bundle,0,bundleSize);
					}
					else
					{
						Global.RO.Error("Store the bundle failed");
						return  false;
					}

					//Store team tickets if we have them
					if (contentLength>bundleSize)
					{
						tmpBytes=new byte[contentLength-bundleSize];
						Array.Copy(bytes,bundleIndex+bundleSize,tmpBytes,0,contentLength-bundleSize);
					}
					if(!XArbListener.IsStress)
					{
						ht[sessionidnonce]=sd;
						XArbListener.aRE.Set();
						retval= true;
					}
					//Global.RO.Info("Validation succeeded");
				}

				//Add bundle data to hashtable
			
				//ConsoleX.ClearLine();
				//ConsoleX.WriteLine(listenerType.ToString()+" bundle received. Size: "+sd.bundle.Length);
				
				if(XArbListener.IsStress)
				{
					retval= true;

					if(XArbListener.Stressht.Contains(sessionidnonce))
					{
						XArbListener.Stressht.Remove(sessionidnonce);
					}
					else
					{
						return(retval);
					}

					if(parseevertthing)
					{
						//verify if the packet is correct here...
						Stressbundle Data =(Stressbundle) new Stressbundle().ReadBytes(sd.bundle);
						//check if all users are correct.
						Hashtable users = new Hashtable();
	
						if(Data.Users.Length != sd.authData.users.Length)
							Global.RO.Error("user count do not match");
					
						for(int i=0;i< sd.authData.users.Length;i++)
						{
							users.Add(sd.authData.users[i].qwUserID,null);
							
						}
						for(int i=0;i< Data.Users.Length;i++)
						{
							if(!users.Contains(Data.Users[i]))
								Global.RO.Error("user Does not exist :" +Data.Users[i] );
						}
					}
				
					

				}
			}
			catch(Exception  e )
			{
				Global.RO.Error("ProcessData threw exception:");
				Global.RO.Error(e.ToString());
				Global.RO.Error(bytes.ToString());
				retval= false;
			}

			return  retval;
		}

		
		// menu handler that can be used to change stress options.
		public void OptionHandler(Object sender, System.EventArgs e) 
		{
			// Code goes here that handles the Click event.
			HandlerOptions tmp = new HandlerOptions();
			tmp.Delay.Text=  delay.ToString();
			tmp.MaxConn.Text= maxCon.ToString();
			tmp.textBox1.Text= PercentError.ToString();
			tmp.CurrentConn.Text= Handlers.ToString();

			if(IsRunning)
				tmp.OptStartStop.Text= "Stop "+ListnerName+" Listner";
			else
				tmp.OptStartStop.Text= "Start "+ListnerName+" Listner ";
			if(tmp.ShowDialog()==DialogResult.OK)
			{
				lock(this)
				{
					delay=Convert.ToInt32(tmp.Delay.Text);
					int tmpmaxconn = Convert.ToInt32(tmp.MaxConn.Text);
					
					if(tmpmaxconn<maxCon)
					{
						maxCon=tmpmaxconn;
						Stop();
						Go();

					}
					else
						maxCon=tmpmaxconn;

					if(tmp.OptStartStop.Checked)
					{
						if(IsRunning)
						{
							IsRunning=false;
							Stop();
						}
						else
						{
							IsRunning=true;
							Go();
						}
					}
					int error = Convert.ToInt32(tmp.textBox1.Text);
					if(error>=0)
						PercentError=error;

				}
				
			}
		}




		
	}
}
