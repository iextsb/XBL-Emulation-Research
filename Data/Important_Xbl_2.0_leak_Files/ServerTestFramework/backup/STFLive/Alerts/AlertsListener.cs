using System;
using System.Collections;
using System.Net.Sockets;
using System.Xml;
using System.IO;
using System.Threading;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using System.Diagnostics;

namespace ServerTestFramework.LiveService.Alerts
{
	/// <summary>
	/// MSN Alerts backend simulator
	/// </summary>
	public class AlertsListener : XHttpListener
	{

		/// <summary>
		/// Auto reset event for triggering gets from hash table to wakeup
		/// </summary>
		public static AutoResetEvent aRE = new AutoResetEvent(false);

		/// <summary>
		/// Hash table that stores alert data or alert counts
		/// </summary>
		public static Hashtable ht = Hashtable.Synchronized(new Hashtable());

		/// <summary>
		/// Running in stress mode?  Depends on constructor used
		/// </summary>
		private static bool isStress=false;

		/// <summary>
		/// Performance counter category
		/// </summary>
		private static string CounterCategory = "Alerts Stress Testing Listener";
		private static string[] CounterNames = {"Alerts Received"};

		/// <summary>
		/// Functional tests store Alert Data in Hashtable
		/// </summary>
		public class AlertData
		{
			public string notifyLang;
			public string subjectText;
			public string viewText;
			public string baseURL;
			public string actionURL;
			public string subscribeURL;
			public string iconURL;
		}

		/// <summary>
		/// Constructor for functional tests
		/// </summary>
		/// <param name="listenPort"></param>
		public AlertsListener(int listenPort, CPUIDList puidList):base(listenPort)
		{
			MemoryStream ms = null;
			BinaryReader br = null;
			ulong webId = 0UL;

			isStress=false;

			//Establish a queue in a hashtable for each webId in the form it will come back to us in for speed.
			int puids=puidList.GetSize();
			for (int i=0; i<puids;i++)
			{
				ms = new MemoryStream(puidList[i].WebId);
				br = new BinaryReader(ms);
				webId = br.ReadUInt64();
				ht[AlertsSQL.FormatSubscriberId(webId)]=new Queue();
			}
		}

		/// <summary>
		/// Constructor for stress
		/// </summary>
		/// <param name="listenPort"></param>
		public AlertsListener(int listenPort, ulong firstPuid, ulong puidCount):base(listenPort)
		{
			isStress=true;
		
			for (ulong i=0; i<puidCount; i++){
				ht[AlertsSQL.FormatSubscriberId(firstPuid+i)] = new long();
			}
			Counters.CreateCategory(CounterCategory,CounterNames);

		}

		/// <summary>
		/// Gets alert data stored in hashtable (functional tests)
		/// </summary>
		/// <param name="puid"></param>
		/// <param name="ad"></param>
		/// <param name="ts"></param>
		/// <returns></returns>
		public bool GetAlertData(ulong puid, out AlertData ad, TimeSpan ts)
		{
			ad=null;
			string puidStr = AlertsSQL.FormatSubscriberId(puid);

			Queue q=(Queue)(ht[puidStr]);
			long waitTicks = ts.Ticks;
			long startTime = DateTime.Now.Ticks;

			while (waitTicks>=0)
			{
				if (q.Count<=0)
				{
					aRE.WaitOne(new TimeSpan(waitTicks),true);	
					waitTicks-=DateTime.Now.Ticks-startTime;
					startTime=DateTime.Now.Ticks;
				}
				else
				{
					lock (q)
					{
						//Did it disappear before we locked it?
						if (q.Count>0)
						{
							ad=(AlertData)q.Dequeue();
							return true;
						}
					}
					waitTicks-=DateTime.Now.Ticks-startTime;
					startTime=DateTime.Now.Ticks;
				}
			}
			return false;
		}

		/// <summary>
		/// Peek at alert data stored in hashtable (functional tests)
		/// </summary>
		/// <param name="puid"></param>
		/// <param name="ad"></param>
		/// <param name="ts"></param>
		/// <returns></returns>
		public bool PeekAlertData(ulong puid, out AlertData ad, TimeSpan ts)
		{
			ad=null;
			string puidStr = AlertsSQL.FormatSubscriberId(puid);

			Queue q=(Queue)(ht[puidStr]);
			long waitTicks = ts.Ticks;
			long startTime = DateTime.Now.Ticks;

			while (waitTicks>=0)
			{
				if (q.Count<=0)
				{
					aRE.WaitOne(new TimeSpan(waitTicks),true);	
					waitTicks-=DateTime.Now.Ticks-startTime;
					startTime=DateTime.Now.Ticks;
				}
				else
				{
					lock (q)
					{
						//Did it disappear before we locked it?
						if (q.Count>0)
						{
							ad=(AlertData)q.Peek();
							return true;
						}
					}
					waitTicks-=DateTime.Now.Ticks-startTime;
					startTime=DateTime.Now.Ticks;
				}
			}
			return false;
		}

		/// <summary>
		/// Consumes incoming alerts soap requests and stores data based on test mode
		/// </summary>
		/// <param name="reqData"></param>
		/// <param name="index"></param>
		/// <param name="contentLen"></param>
		/// <returns></returns>
		public override bool ProcessData(byte[] reqData, int index, int contentLen)
		{
			XmlDocument xmd = new XmlDocument();
			MemoryStream ms = new MemoryStream(reqData,index,contentLen);
			xmd.Load(ms);
			string puid = xmd.DocumentElement["soap:Header"]["Target"]["ToPPUser"].Attributes["puid"].Value;

			//Drop unexpected alerts
			if (null==ht[puid])
			{
				ConsoleX.WriteLine(CC.WARNING,"Dropping alert for "+puid);
				return true;
			}

			if (isStress)
			{
				
				object o = ht[puid];
				lock(o)
				{
					long l = (long) o;
					Interlocked.Increment(ref l);
					ht[puid]=l;
				}
				Counters.Increment(CounterCategory,CounterNames[0]);
			}
			else
			{
				lock(ht[puid])
				{
					AlertData ad = new AlertData();
					ad.notifyLang=xmd.DocumentElement["soap:Body"]["Notify"].GetAttribute("xml:lang");
					ad.subjectText=xmd.DocumentElement["soap:Body"]["Notify"]["Meta"]["Subject"].InnerText;
					ad.baseURL=xmd.DocumentElement["soap:Body"]["Notify"]["Meta"].Attributes["baseUrl"].InnerText;
					ad.actionURL=xmd.DocumentElement["soap:Body"]["Notify"]["Meta"]["Action"].Attributes["url"].InnerText;
					ad.subscribeURL=xmd.DocumentElement["soap:Body"]["Notify"]["Meta"]["Subscr"].Attributes["url"].InnerText;
					ad.iconURL=xmd.DocumentElement["soap:Body"]["Notify"]["Meta"]["Icon"].Attributes["url"].InnerText;
					ad.viewText=xmd.DocumentElement["soap:Body"]["Notify"]["Content"]["View"].InnerText;
					((Queue)(ht[puid])).Enqueue(ad);
					aRE.Set();
					//Console.WriteLine("Received an alert for "+puid);

				}
			}

			return true;
		}

		/// <summary>
		/// Start the listener
		/// </summary>
		public override void Go()
		{
			base.Go ();
			ConsoleX.WriteLine(CC.WHITE,"Alert Listener Started");
		}

		/// <summary>
		/// Stop that closes socket so that thread abort exception will trigger
		/// </summary>
		public override void Stop()
		{
			aRE.Set();
			base.Stop();
			ConsoleX.WriteLine(CC.WHITE,"Alert Listener Stopped");
		}

		public bool FlushData()
		{
			Queue q = null;
			foreach(string str in ht.Keys)
			{
				q = (Queue) ht[str];
				lock (q)
				{
					q.Clear();
				}
			}
			return true;
		}
	}
}
