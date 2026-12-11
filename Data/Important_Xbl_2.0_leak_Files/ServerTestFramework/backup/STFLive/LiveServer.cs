using System;
using System.Net;
using System.Text.RegularExpressions;

namespace ServerTestFramework.LiveService
{
	public class LiveServer : ICloneable
	{
		static Regex RegexIP = new Regex(@"^(\d+)\.(\d+)\.(\d+)\.(\d+)(?::(\d+))?$", RegexOptions.Compiled);

		public string Name;
		public string TextDefault;
		public string[] TextInternet;
		public string[] TextFront;
		public string[] TextBack;
		public IPEndPoint EPDefault;
		public IPEndPoint[] EPInternet;
		public IPEndPoint[] EPFront;
		public IPEndPoint[] EPBack;

		override public string ToString()
		{
			return Name;
		}

		public string	IPToString()
		{
			if (EPDefault.Port!=80)
				return EPDefault.Address.ToString()+":"+EPDefault.Port;
			return EPDefault.Address.ToString();
		}

		public LiveServer(string name, string ipDefault)
		{
			this.Name = name;

			if (ipDefault != null)
			{
				TextDefault = ipDefault;
				EPDefault = ParseIP(ipDefault);
			}
		}

		public LiveServer(string name, string ipDefault, string[] ipInternet, string[] ipFront, string[] ipBack)
		{
			this.Name = name;

			if (ipDefault != null)
			{
				TextDefault = ipDefault;
				EPDefault = ParseIP(ipDefault);
			}

			if (ipInternet != null)
			{
				TextInternet = ipInternet;
				EPInternet = new IPEndPoint[ipInternet.Length];
				for (int i = 0; i < ipInternet.Length; i++)
					EPInternet[i] = ParseIP(ipInternet[i]);
			}

			if (ipFront != null)
			{
				TextFront = ipFront;
				EPFront = new IPEndPoint[ipFront.Length];
				for (int i = 0; i < ipFront.Length; i++)
					EPFront[i] = ParseIP(ipFront[i]);
			}

			if (ipBack != null)
			{
				TextBack = ipBack;
				EPBack = new IPEndPoint[ipBack.Length];
				for (int i = 0; i < ipBack.Length; i++)
					EPBack[i] = ParseIP(ipBack[i]);
			}
		}

		// This is a code compatibility operator, with the change to xconfig
		// we have ophaned code that has not yet been updated so I have this operator
		// to convert implicitly to IPEndPoints - jacobr
		public static implicit operator IPEndPoint(LiveServer ls)
		{
			return ls.EPDefault;
		}

		protected IPEndPoint ParseIP(string s)
		{
			if (s == "")
			{
				return new IPEndPoint(0, 0);
			}
			else
			{
				Match match = RegexIP.Match(s);

				if (!match.Success)
				{
					string []sp=s.Split(':');
					string host=sp[0];
					string port="80";
					if (sp.Length>1)
						port=sp[1];

					IPAddress a=Dns.GetHostEntry(host).AddressList[0];
					return new IPEndPoint(a, Convert.ToInt32(port));
				}
				else
				{
					byte []IPv4=new byte[4];
					uint addr = 0;
					addr |= Convert.ToUInt32(match.Groups[4].Value) << 24;
					addr |= Convert.ToUInt32(match.Groups[3].Value) << 16;
					addr |= Convert.ToUInt32(match.Groups[2].Value) << 8;
					addr |= Convert.ToUInt32(match.Groups[1].Value);

					uint port = 80;
					if (match.Groups[5].Success)
						port = Convert.ToUInt32(match.Groups[5].Value);
			
					return new IPEndPoint((long) addr, (int)port);
				}
			}
		}

		public object Clone()
		{
			return new LiveServer(Name, TextDefault, TextInternet, TextFront, TextBack);
		}
	}
}
