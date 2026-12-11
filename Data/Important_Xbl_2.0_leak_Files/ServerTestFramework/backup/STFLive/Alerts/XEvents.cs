using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Security;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using System.IO;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Alerts
{
	/// <summary>
	/// Wiredata for sending Alerts.
	/// </summary>
	public class XEvents:WireData
	{
		public const uint XONLINE_MAX_ALERT_SIZE = 1432;

		/// <summary>
		/// Alert Types
		/// </summary>
		sealed public class Types
		{
			public const ushort TitleCustom=0x0001;
			public const ushort FriendRequest=0x0002;
			public const ushort GameInvite=0x0003;
			public const ushort TeamRecruit=0x0004;
			public const ushort CompReminder=0x0005;
			public const ushort CompRequest=0x0006;
			public const ushort LiveMessage=0x0007;
			public const ushort Logon=0x0100;
			public const ushort Unknown=0x00FE;
		}

		/// <summary>
		/// System.Net.Sockets.UdpClient override to expose socket's client 
		/// </summary>
		private MyUdpClient localClient;
		protected class MyUdpClient : System.Net.Sockets.UdpClient
		{
			public ushort Bind()
			{
				Client.Bind(new IPEndPoint(IPAddress.Any, 0));
				return (ushort)((IPEndPoint)Client.LocalEndPoint).Port;
			}
			public new Socket Client 
			{
				get
				{
					return base.Client;
				}
			}
		}

		/// <summary>
		/// Used for unicode string conversions
		/// </summary>
		private new static UnicodeEncoding unicodeEnc = new UnicodeEncoding();

		/// <summary>
		/// Controls whether the connection to the xevent service is dropped after each udp transmit
		/// </summary>
		[WireInfoAttribute(Serialize=false)]
		public bool fDisconnectAfterTransmit=true;

		/// <summary>
		/// Serialized WireData
		/// </summary>
		public uint	titleId=XOn.DASH_TITLE_ID;
		public ushort type=0;
		public ushort flags=0;
		public ushort recipientsLen=0;
		public byte senderGamertagLen=0;
		public byte dataLen=0;
		public ulong senderUserId=0UL;
		public XEventsRecipients[] recipients=null;
		[WireInfoAttribute(UnicodeEncoded=true)]
		public char[] data;
		public string senderGamertag;

		/// <summary>
		/// Accessor: sets recipients and zeros out length for re-serialization
		/// </summary>
		public XEventsRecipients[] Recipients
		{
			set 
			{
				recipients = value;
				recipientsLen = 0;
			}
		}

		/// <summary>
		/// Accessor: converts standard string into unicode; then stores it for serialization.  Zero's out length for re-serialization.
		/// </summary>
		public string Data
		{
			set 
			{
				dataLen = 0;
				if (null!=value)
				{
					data=value.ToCharArray();
				}
				else
				{
					data=null;
				}
			}
			get
			{
				return new String(data);
			}
		}

		/// <summary>
		/// Accessor: sets gamertag and zeros out length for re-serialization
		/// </summary>
		public string SenderGamertag
		{
			set
			{
				senderGamertag=value;
				senderGamertagLen = 0;
			}
		}

		/// <summary>
		/// Destructor ensures connectioned is dropped during garbage collection at least.
		/// </summary>
		~XEvents()
		{
			Disconnect();
		}

		/// <summary>
		/// Call this when you are done with the object
		/// </summary>
		public void UnInitialize()
		{
			Disconnect();
		}

		/// <summary>
		/// Connects to an endpoint or switches endpoints on the fly
		/// </summary>
		/// <param name="endPoint"></param>
		/// <returns></returns>
		protected bool Connect(IPEndPoint endPoint)
		{
			bool retval = true;

			if ((localClient!=null) && (localClient.Client!=null))
			{
				IPEndPoint localEndPoint = (IPEndPoint)localClient.Client.RemoteEndPoint;
				if ((localClient.Client.Connected) && (true==endPoint.Address.Equals(localEndPoint.Address))) return true;
			}

			Disconnect();
			localClient=new MyUdpClient();
			if ((null==localClient) || (null==localClient.Client))
			{
				return false;
			}

			localClient.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReceiveTimeout,35000);
			localClient.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.SendTimeout,35000);

			try
			{
				localClient.Bind();
				localClient.Connect(endPoint);
			}
			catch(SocketException)
			{
				//An error occurred when attempting to access the socket.
				retval=false;
			}
			catch(ArgumentNullException)
			{
				//Bind: localEP is a null reference.
				//Connect: endPoint is a null reference.
				retval=false;
			}
			catch (ObjectDisposedException)
			{
				//The Socket has been closed.
				retval=false;
			}
			catch (SecurityException)
			{
				//Bind Only: A caller higher in the call stack does not have permission for the requested operation
				retval=false;
			}
			return retval;
		}

		/// <summary>
		/// Disconnects from and endpoint
		/// </summary>
		/// <returns></returns>
		protected bool Disconnect()
		{
			try
			{
				if ((localClient!=null) && (localClient.Client!=null) && (localClient.Client.Connected))
				{
					localClient.Close();
				}
			}
			catch (SocketException)
			{
				//An error occurred when accessing the socket
			}
			return true;
		}

		/// <summary>
		/// Serialize data to wire with default STF XEvent server
		/// </summary>
		/// <returns>
		/// Success or Failure
		/// </returns>
		public bool Execute()
		{
			return Execute(Global.XEnv.GetInterface(Interface.xevents)[0]);
		}

		/// <summary>
		/// Serialize data to wire
		/// </summary>
		/// <param name="sServer">
		/// LiveServer object to server target
		/// </param>
		/// <returns>
		/// Success or failure
		/// </returns>
		public bool Execute(LiveServer sServer)
		{
			return Execute(sServer.EPDefault);
		}

		/// <summary>
		/// Serialize data to wire
		/// </summary>
		/// <param name="endPoint">
		/// IPEndPoint object to server target
		/// </param>
		/// <returns>
		/// Success or failure
		/// </returns>
		public bool Execute(IPEndPoint endPoint)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			
			if (false==Connect(endPoint))
			{
				return false;
			}

			byte []data=reqStream.ToArray();
			localClient.Send(data,data.Length);

			if (fDisconnectAfterTransmit)
			{
				Disconnect();
			}

			return true;
		}

	}

	/// <summary>
	/// Wiredata portion for recipients of alert
	/// </summary>
	public class XEventsRecipients : WireData
	{
		public ulong webId;
		public ulong userId;
	}

}
