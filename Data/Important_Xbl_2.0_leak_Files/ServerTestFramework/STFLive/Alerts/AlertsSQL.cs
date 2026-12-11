using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections;
using System.Text.RegularExpressions;
using System.ServiceProcess;

namespace ServerTestFramework.LiveService.Alerts
{
	/// <summary>
	/// Access object for Alerts SQL databases xboxNSMain and xboxAlerts.
	/// </summary>
	public class AlertsSQL
	{
		/// <summary>
		/// Alerts databases
		/// </summary>
		private const string c_instanceDB = "xboxNSMain";
		private const string c_applicationDB = "xboxAlerts";

		/// <summary>
		/// Database connection instances
		/// </summary>
		protected SqlConnection m_instanceConnection;
		protected SqlConnection m_applicationConnection;

		/// <summary>
		/// Name of physical box that alerts databases reside on
		/// </summary>
		protected string m_ServerName;

		/// <summary>
		/// Constructor
		/// </summary>
		public AlertsSQL(){}

		/// <summary>
		/// Destructor ensures that database connection is closed
		/// </summary>
		~AlertsSQL()
		{
			Close();
		}

		/// <summary>
		/// Formats a subscriber id ulong into 0x########:0x########
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <returns></returns>
		public static string FormatSubscriberId(ulong subscriberId)
		{
			string  strSubscriberId;
			uint    high;
			uint    low;

			high = (uint)(subscriberId >> 32);
			low = (uint)subscriberId;
            
			strSubscriberId = "0x" + high.ToString("x8") + ":0x" + low.ToString("x8");
            
			return strSubscriberId;
		}

		/// <summary>
		/// Open connections to Alerts databases
		/// </summary>
		/// <param name="_ServerName"></param>
		/// <returns></returns>
		public bool ConnectToServer(string _ServerName)
		{
			bool ret=false;

			m_ServerName=_ServerName;
			m_instanceConnection = new SqlConnection("server="+_ServerName+";database="+c_instanceDB+";Integrated Security=SSPI"); 
			m_applicationConnection = new SqlConnection("server="+_ServerName+";database="+c_applicationDB+";Integrated Security=SSPI"); 

			try
			{
				m_instanceConnection.Open();
				m_applicationConnection.Open();
				ret=true;
			}
			catch
			{
				if ((m_instanceConnection!=null) && (m_instanceConnection.State!=ConnectionState.Closed))
				{
					m_instanceConnection.Close();
					m_instanceConnection=null;
				}
				if ((m_applicationConnection!=null) && (m_applicationConnection.State!=ConnectionState.Closed))
				{
					m_applicationConnection.Close();
					m_applicationConnection=null;
				}
			}

			return ret;
		}

		/// <summary>
		/// Close connections to Alerts databases
		/// </summary>
		public void Close()
		{
			if ((m_instanceConnection!=null) && (m_instanceConnection.State!=ConnectionState.Closed))
			{
				m_instanceConnection.Close();
//				m_instanceConnection=null;		// setting these to null yielded an invalid operation, commenting out for the time being.  .NET can clean up
			}
			if ((m_applicationConnection!=null) && (m_applicationConnection.State!=ConnectionState.Closed))
			{
				m_applicationConnection.Close();
//				m_applicationConnection=null;	// setting these to null yielded an invalid operation, commenting out for the time being.  .NET can clean up
			}
		}

		/// <summary>
		/// Stored procedure wrapper for NSGetProtocols
		/// </summary>
		/// <param name="protocolName"></param>
		/// <param name="className"></param>
		/// <param name="assemblyName"></param>
		/// <returns></returns>
		public bool NSGetProtocols(out string[] protocolName, out string[] className, out string[] assemblyName)
		{
			bool ret=false;
			int index=0;
			protocolName=null;
			className=null;
			assemblyName=null;
			ArrayList aProtocolName = new ArrayList();
			ArrayList aClassName = new ArrayList();
			ArrayList aAssemblyName = new ArrayList();

			lock (m_instanceConnection)
			{
				SqlDataReader myDataReader=null;
				SqlCommand mySqlCommand = new SqlCommand("NSGetProtocols",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;

				try
				{
					myDataReader=mySqlCommand.ExecuteReader();
					while (myDataReader.Read())
					{
						index=0;
						string str=null;
			
						str=myDataReader.GetString(index++);
						aProtocolName.Add(str);
						if (myDataReader.IsDBNull(index++))
						{
							aClassName.Add(null);
						}
						else
						{
							str=myDataReader.GetString(index-1);
							aClassName.Add(str);
						}
						if (myDataReader.IsDBNull(index++))
						{
							aAssemblyName.Add(null);
						}
						else
						{
							str=myDataReader.GetString(index-1);
							aAssemblyName.Add(str);
						}
					}
					ret=true;
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
				finally
				{
					if (myDataReader!=null)
					{
						myDataReader.Close();
						myDataReader=null;
					}
				}
				protocolName=(string[])aProtocolName.ToArray(typeof(string));
				className=(string[])aClassName.ToArray(typeof(string));
				assemblyName=(string[])aAssemblyName.ToArray(typeof(string));
			}
			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSInsertProtocols
		/// </summary>
		/// <param name="protocolName"></param>
		/// <param name="className"></param>
		/// <param name="assemblyName"></param>
		/// <returns></returns>
		public bool NSInsertProtocol(string protocolName, string className, string assemblyName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSInsertProtocol",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@ProtocolName",SqlDbType.NVarChar,255).Value=protocolName;
				mySqlCommand.Parameters.Add("@ClassName",SqlDbType.NVarChar,255).Value=className;
				mySqlCommand.Parameters.Add("@AssemblyName",SqlDbType.NVarChar,255).Value=assemblyName;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSUpdateProtocol
		/// </summary>
		/// <param name="protocolName"></param>
		/// <param name="className"></param>
		/// <param name="assemblyName"></param>
		/// <returns></returns>
		public bool NSUpdateProtocol(string protocolName, string className, string assemblyName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSUpdateProtocol",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@ProtocolName",SqlDbType.NVarChar,255).Value=protocolName;
				mySqlCommand.Parameters.Add("@ClassName",SqlDbType.NVarChar,255).Value=className;
				mySqlCommand.Parameters.Add("@AssemblyName",SqlDbType.NVarChar,255).Value=assemblyName;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSDeleteProtocol
		/// </summary>
		/// <param name="protocolName"></param>
		/// <returns></returns>
		public bool NSDeleteProtocol(string protocolName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand = new SqlCommand("NSDeleteProtocol",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@ProtocolName",SqlDbType.NVarChar,255).Value=protocolName;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSGetDeliveryChannels
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <param name="protocolName"></param>
		/// <returns></returns>
		public bool NSGetDeliveryChannels(out string[] deliveryChannelName, out string[] protocolName)
		{
			bool ret=false;
			int index=0;
			deliveryChannelName=null;
			protocolName=null;
			ArrayList aDeliveryChannelName = new ArrayList();
			ArrayList aProtocolName = new ArrayList();

			lock (m_instanceConnection)
			{
				SqlDataReader myDataReader=null;
				SqlCommand mySqlCommand = new SqlCommand("NSGetDeliveryChannels",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;

				try
				{
					myDataReader=mySqlCommand.ExecuteReader();
					while (myDataReader.Read())
					{
						index=0;
						string str=null;
			
						str=myDataReader.GetString(index++);
						aDeliveryChannelName.Add(str);
						str=myDataReader.GetString(index++);
						aProtocolName.Add(str);
					}
					ret=true;
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
				finally
				{
					if (myDataReader!=null)
					{
						myDataReader.Close();
						myDataReader=null;
					}
				}
				deliveryChannelName=(string[])aDeliveryChannelName.ToArray(typeof(string));
				protocolName=(string[])aProtocolName.ToArray(typeof(string));
			}
			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSInsertDeliveryChannel
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <param name="protocolName"></param>
		/// <returns></returns>
		public bool NSInsertDeliveryChannel(string deliveryChannelName, string protocolName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSInsertDeliveryChannel",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;
				mySqlCommand.Parameters.Add("@ProtocolName",SqlDbType.NVarChar,255).Value=protocolName;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSUpdateDeliveryChannel
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <param name="protocolName"></param>
		/// <returns></returns>
		public bool NSUpdateDeliveryChannel(string deliveryChannelName, string protocolName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSUpdateDeliveryChannel",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;
				mySqlCommand.Parameters.Add("@ProtocolName",SqlDbType.NVarChar,255).Value=protocolName;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSDeleteDeliveryChannel
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <returns></returns>
		public bool NSDeleteDeliveryChannel(string deliveryChannelName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand = new SqlCommand("NSDeleteDeliveryChannel",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSGetDeliveryChannelArguments
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <param name="argumentName"></param>
		/// <param name="argumentValue"></param>
		/// <returns></returns>
		public bool NSGetDeliveryChannelArguments(string deliveryChannelName, out string[] argumentName, out string[] argumentValue)
		{
			bool ret=false;
			int index=0;
			argumentName=null;
			argumentValue=null;
			ArrayList aArgumentName = new ArrayList();
			ArrayList aArgumentValue = new ArrayList();

			lock (m_instanceConnection)
			{
				SqlDataReader myDataReader=null;
				SqlCommand mySqlCommand = new SqlCommand("NSGetDeliveryChannelArguments",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;

				try
				{
					myDataReader=mySqlCommand.ExecuteReader();
					while (myDataReader.Read())
					{
						index=0;
						string str=null;
			
						str=myDataReader.GetString(index++);
						aArgumentName.Add(str);
						str=myDataReader.GetString(index++);
						aArgumentValue.Add(str);
					}
					ret=true;
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
				finally
				{
					if (myDataReader!=null)
					{
						myDataReader.Close();
						myDataReader=null;
					}
				}
				argumentName=(string[])aArgumentName.ToArray(typeof(string));
				argumentValue=(string[])aArgumentValue.ToArray(typeof(string));
			}
			return ret;
		}

		/// <summary>
		/// Calls NSDeliveryChannelArguments store procedure and then retrieves the value for the named argument
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <param name="argumentName"></param>
		/// <param name="argumentValue"></param>
		/// <returns></returns>
		public bool GetDeliveryChannelArgumentValue(string deliveryChannelName, string argumentName, out string argumentValue)
		{
			string[] names=null;
			string[] values=null;
			argumentValue=null;

			if (!NSGetDeliveryChannelArguments(deliveryChannelName, out names, out values)) return false;
			for (int i=0; i<names.Length; i++)
			{
				if (names[i].ToLower().CompareTo(argumentName.ToLower())==0)
				{
					argumentValue=values[i];
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Stored procedure wrapper for NSInsertDeliveryChannelArgument
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <param name="argumentName"></param>
		/// <param name="argumentValue"></param>
		/// <returns></returns>
		public bool NSInsertDeliveryChannelArgument(string deliveryChannelName, string argumentName, string argumentValue)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSInsertDeliveryChannelArgument",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;
				mySqlCommand.Parameters.Add("@ArgumentName",SqlDbType.NVarChar,255).Value=argumentName;
				mySqlCommand.Parameters.Add("@ArgumentValue",SqlDbType.NVarChar,4000).Value=argumentValue;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSUpdateDeliveryChannelArgument
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <param name="argumentName"></param>
		/// <param name="argumentValue"></param>
		/// <returns></returns>
		public bool NSUpdateDeliveryChannelArgument(string deliveryChannelName, string argumentName, string argumentValue)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSUpdateDeliveryChannelArgument",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;
				mySqlCommand.Parameters.Add("@ArgumentName",SqlDbType.NVarChar,255).Value=argumentName;
				mySqlCommand.Parameters.Add("@ArgumentValue",SqlDbType.NVarChar,4000).Value=argumentValue;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSDeleteDeliveryChannelArguments
		/// </summary>
		/// <param name="deliveryChannelName"></param>
		/// <returns></returns>
		public bool NSDeleteDeliveryChannelArguments(string deliveryChannelName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand = new SqlCommand("NSDeleteDeliveryChannelArguments",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;

				try
				{
					if (mySqlCommand.ExecuteNonQuery()>=1)
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSGetEvents
		/// </summary>
		/// <param name="type"></param>
		/// <param name="locale"></param>
		/// <param name="message"></param>
		/// <returns></returns>
		public bool NSGetEvents(out int[] type, out string[] locale, out string[] message)
		{
			bool ret=false;
			int index=0;	// indexes reader
			ArrayList aType = new ArrayList();
			ArrayList aLocale = new ArrayList();
			ArrayList aMessage = new ArrayList();

			lock (m_applicationConnection)
			{
				SqlDataReader myDataReader=null;
				SqlCommand mySqlCommand = new SqlCommand("select * from NSxContentEventsEvents",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.Text;

				try
				{
					string str=null;
					int t=0;
					myDataReader=mySqlCommand.ExecuteReader();
					while (myDataReader.Read())
					{
						// EventBatchId - uint
						// EventId - uint
						// type - uint
						// locale - string
						// message - string
						// Date					
						index=2;	// skip the EventBatchId and EventId

						t=myDataReader.GetInt32(index++);
						aType.Add(t);
						str=myDataReader.GetString(index++);
						aLocale.Add(str);
						str=myDataReader.GetString(index++);
						aMessage.Add(str);
					}
					ret=true;
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
				finally
				{
					if (myDataReader!=null)
					{
						myDataReader.Close();
						myDataReader=null;
					}
				}
				type=(int[])aType.ToArray(typeof(int));
				locale=(string[])aLocale.ToArray(typeof(string));
				message=(string[])aMessage.ToArray(typeof(string));
			}
			return ret;
		}
 
		/// <summary>
		/// Stored procedure wrapper for NSGetSubscribers
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="enabled"></param>
		/// <returns></returns>
		public bool NSGetSubscribers(ulong subscriberId, out bool enabled)
		{
			bool ret=false;
			int index=0;
			enabled=false;

			lock (m_instanceConnection)
			{
				SqlDataReader myDataReader=null;
				SqlCommand mySqlCommand = new SqlCommand("NSGetSubscribers",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);

				try
				{
					myDataReader=mySqlCommand.ExecuteReader();
					if (myDataReader.Read())
					{
						enabled=myDataReader.GetBoolean(++index);
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
				finally
				{
					if (myDataReader!=null)
					{
						myDataReader.Close();
						myDataReader=null;
					}
				}
			}
			return ret;
		}
 
		/// <summary>
		/// Stored procedure wrapper for NSInsertSubscribers
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="enabled"></param>
		/// <returns></returns>
		public bool NSInsertSubscriber(ulong subscriberId, bool enabled)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSInsertSubscriber",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);
				mySqlCommand.Parameters.Add("@Enabled",SqlDbType.Bit,1).Value=enabled;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSUpdateSubscriber
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="enabled"></param>
		/// <returns></returns>
		public bool NSUpdateSubscriber(ulong subscriberId, bool enabled)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSUpdateSubscriber",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);
				mySqlCommand.Parameters.Add("@Enabled",SqlDbType.Bit,1).Value=enabled;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSDeleteSubscriber
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <returns></returns>
		public bool NSDeleteSubscriber(ulong subscriberId)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand = new SqlCommand("NSDeleteSubscriber",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSGetSubscriberDevices
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="deviceName"></param>
		/// <param name="deviceTypeName"></param>
		/// <param name="deviceAddress"></param>
		/// <param name="deliveryChannelName"></param>
		/// <returns></returns>
		public bool NSGetSubscriberDevices(ulong subscriberId, out string[] deviceName, out string[] deviceTypeName, out string[] deviceAddress, out string[] deliveryChannelName)
		{
			bool ret=false;
			int index=0;
			deviceName=null;
			deviceTypeName=null;
			deliveryChannelName=null;
			ArrayList aDeviceName = new ArrayList();
			ArrayList aDeviceTypeName = new ArrayList();
			ArrayList aDeviceAddress = new ArrayList();
			ArrayList aDeliveryChannelName = new ArrayList();

			lock (m_instanceConnection)
			{
				SqlDataReader myDataReader=null;
				SqlCommand mySqlCommand = new SqlCommand("NSGetSubscriberDevices",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);

				try
				{
					string str=null;
					myDataReader=mySqlCommand.ExecuteReader();
					while (myDataReader.Read())
					{
						index=0;
						str=myDataReader.GetString(index++);
						aDeviceName.Add(str);
						str=myDataReader.GetString(index++);
						aDeviceTypeName.Add(str);
						if (myDataReader.IsDBNull(index++))
						{
							aDeviceAddress.Add(null);
						}
						else
						{
							str=myDataReader.GetString(index-1);
							aDeviceAddress.Add(str);
						}
						str=myDataReader.GetString(index++);
						aDeliveryChannelName.Add(str);
					}
					ret=true;
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
				finally
				{
					if (myDataReader!=null)
					{
						myDataReader.Close();
						myDataReader=null;
					}
				}
				deviceName=(string[])aDeviceName.ToArray(typeof(string));
				deviceTypeName=(string[])aDeviceTypeName.ToArray(typeof(string));
				deviceAddress=(string[])aDeviceAddress.ToArray(typeof(string));
				deliveryChannelName=(string[])aDeliveryChannelName.ToArray(typeof(string));
			}
			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSInsertSubscriberDevice
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="deviceName"></param>
		/// <param name="deviceTypeName"></param>
		/// <param name="deliveryChannelName"></param>
		/// <returns></returns>
		public bool NSInsertSubscriberDevice(ulong subscriberId, string deviceName, string deviceTypeName, string deliveryChannelName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSInsertSubscriberDevice",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);
				mySqlCommand.Parameters.Add("@DeviceName",SqlDbType.NVarChar,255).Value=deviceName;
				mySqlCommand.Parameters.Add("@DeviceTypeName",SqlDbType.NVarChar,255).Value=deviceTypeName;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSUpdateSubscriberDevice
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="deviceName"></param>
		/// <param name="deviceTypeName"></param>
		/// <param name="deliveryChannelName"></param>
		/// <returns></returns>
		public bool NSUpdateSubscriberDevice(ulong subscriberId, string deviceName, string deviceTypeName, string deliveryChannelName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSUpdateSubscriberDevice",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);
				mySqlCommand.Parameters.Add("@DeviceName",SqlDbType.NVarChar,255).Value=deviceName;
				mySqlCommand.Parameters.Add("@DeviceTypeName",SqlDbType.NVarChar,255).Value=deviceTypeName;
				mySqlCommand.Parameters.Add("@DeliveryChannelName",SqlDbType.NVarChar,255).Value=deliveryChannelName;

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSDeleteSubscriberDevice
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="deviceName"></param>
		/// <returns></returns>
		public bool NSDeleteSubscriberDevice(ulong subscriberId, string deviceName)
		{
			bool ret=false;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand = new SqlCommand("NSDeleteSubscriberDevice",m_instanceConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);
				mySqlCommand.Parameters.Add("@DeviceName",SqlDbType.NVarChar,255).Value=deviceName;

				try
				{
					if (mySqlCommand.ExecuteNonQuery()>=1)
					{
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSInsertxLiveSubscriptionsSubscription
		/// </summary>
		/// <param name="enabled"></param>
		/// <param name="type"></param>
		/// <param name="deviceName"></param>
		/// <param name="subscriberXUID"></param>
		/// <param name="subscriber"></param>
		/// <param name="subscriberLocale"></param>
		/// <param name="subscriberId"></param>
		/// <param name="subscriptionId"></param>
		/// <returns></returns>
		public bool NSInsertxLiveSubscriptionsSubscription(bool enabled, uint type, string deviceName, ulong subscriberXUID, string subscriber, string subscriberLocale, ulong subscriberId, out ulong subscriptionId)
		{
			bool ret=false;
			subscriptionId=0;

			lock (m_applicationConnection)
			{
				uint hr=0;

				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSInsertxLiveSubscriptionsSubscription",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				SqlParameter SqlParamReturn = mySqlCommand.Parameters.Add("@Ret", SqlDbType.Int);
				SqlParamReturn.Direction = ParameterDirection.ReturnValue;                
				SqlParameter SqlParamSubscriptionId = mySqlCommand.Parameters.Add("@SubscriptionId",SqlDbType.BigInt);
				SqlParamSubscriptionId.Direction=ParameterDirection.Output;
				mySqlCommand.Parameters.Add("@Enabled",SqlDbType.Bit).Value=enabled;
				mySqlCommand.Parameters.Add("@Type",SqlDbType.Int).Value=type;
				mySqlCommand.Parameters.Add("@DeviceName",SqlDbType.NVarChar,255).Value=deviceName;
				mySqlCommand.Parameters.Add("@SubscriberXUID",SqlDbType.BigInt).Value=subscriberXUID;
				mySqlCommand.Parameters.Add("@Subscriber",SqlDbType.NChar,16).Value=subscriber;
				mySqlCommand.Parameters.Add("@SubscriberLocale",SqlDbType.NChar,10).Value=subscriberLocale;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						hr=(uint)(int)SqlParamReturn.Value;
						subscriptionId = (ulong)(long)SqlParamSubscriptionId.Value;

						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Stored procedure wrapper for NSInsertxContentSubscriptionsSubscription
		/// </summary>
		/// <param name="enabled"></param>
		/// <param name="type"></param>
		/// <param name="deviceName"></param>
		/// <param name="subscriberLocale"></param>
		/// <param name="subscriberId"></param>
		/// <param name="subscriptionId"></param>
		/// <returns></returns>
		public bool NSInsertxContentSubscriptionsSubscription(bool enabled, int type, string deviceName, string subscriberLocale, ulong subscriberId, out ulong subscriptionId)
		{
			bool ret=false;
			subscriptionId=0;

			lock (m_applicationConnection)
			{
				uint hr=0;

				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSInsertxContentSubscriptionsSubscription",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				SqlParameter SqlParamReturn = mySqlCommand.Parameters.Add("@Ret", SqlDbType.Int);
				SqlParamReturn.Direction = ParameterDirection.ReturnValue;                
				SqlParameter SqlParamSubscriptionId = mySqlCommand.Parameters.Add("@SubscriptionId",SqlDbType.BigInt);
				SqlParamSubscriptionId.Direction=ParameterDirection.Output;
				mySqlCommand.Parameters.Add("@Enabled",SqlDbType.Bit).Value=enabled;
				mySqlCommand.Parameters.Add("@Type",SqlDbType.Int).Value=type;
				mySqlCommand.Parameters.Add("@DeviceName",SqlDbType.NVarChar,255).Value=deviceName;
				mySqlCommand.Parameters.Add("@SubscriberLocale",SqlDbType.NChar,10).Value=subscriberLocale;
				mySqlCommand.Parameters.Add("@SubscriberId",SqlDbType.NVarChar,255).Value=FormatSubscriberId(subscriberId);

				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						hr=(uint)(int)SqlParamReturn.Value;
						subscriptionId = (ulong)(long)SqlParamSubscriptionId.Value;

						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Adds a content event to the DB through batch system
		/// </summary>
		/// <param name="type"></param>
		/// <param name="locale"></param>
		/// <param name="message"></param>
		/// <param name="deliveryTime"></param>
		/// <returns></returns>
		public bool AddContentEvent(int type, string locale, string message, DateTime deliveryTime)
		{
			bool ret=false;
			
			lock (m_applicationConnection)
			{
				uint hr=0;

				//Start tne batch
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSEventBeginBatchxContentEvents",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				SqlParameter SqlParamReturn = mySqlCommand.Parameters.Add("@Ret", SqlDbType.Int);
				SqlParamReturn.Direction = ParameterDirection.ReturnValue;                
				SqlParameter SqlParamBatchId = mySqlCommand.Parameters.Add("@EventBatchId",SqlDbType.BigInt);
				SqlParamBatchId.Direction=ParameterDirection.Output;
				mySqlCommand.Parameters.Add("@ProviderName",SqlDbType.NVarChar, 255).Value = "xContentEP";
				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						hr=(uint)(int)SqlParamReturn.Value;
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}

				if (!ret) return ret;

				//Add the event
				mySqlCommand = new SqlCommand("NSEventWritexContentEvents",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				SqlParamReturn = mySqlCommand.Parameters.Add("@Ret", SqlDbType.Int);
				SqlParamReturn.Direction = ParameterDirection.ReturnValue;                
				mySqlCommand.Parameters.Add("@EventBatchId", SqlDbType.BigInt).Value = SqlParamBatchId.Value;
				mySqlCommand.Parameters.Add("@Type", SqlDbType.Int).Value = unchecked((int)type);
				mySqlCommand.Parameters.Add("@Locale", SqlDbType.NVarChar, 10).Value = locale;
				mySqlCommand.Parameters.Add("@Message", SqlDbType.NVarChar, 255).Value = message;
				mySqlCommand.Parameters.Add("@DeliveryTime", SqlDbType.DateTime).Value = deliveryTime;
				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						hr=(uint)(int)SqlParamReturn.Value;
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}

				if (!ret) return ret;

				// Commit the batch
				mySqlCommand = new SqlCommand("NSEventFlushBatchxContentEvents",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				SqlParamReturn = mySqlCommand.Parameters.Add("@Ret", SqlDbType.Int);
				SqlParamReturn.Direction = ParameterDirection.ReturnValue;                
				mySqlCommand.Parameters.Add("@EventBatchId", SqlDbType.BigInt).Value = SqlParamBatchId.Value;
				mySqlCommand.Parameters.Add("@EventCount", SqlDbType.Int).Value = 1;
				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						hr=(uint)(int)SqlParamReturn.Value;
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Adds a title event to the DB through batch system
		/// </summary>
		/// <param name="titleId"></param>
		/// <param name="locale"></param>
		/// <param name="name"></param>
		/// <returns></returns>
		public bool AddTitleEvent(uint titleId, string locale, string titleName)
		{
			bool ret=false;
			
			lock (m_applicationConnection)
			{
				uint hr=0;

				//Start tne batch
				SqlCommand mySqlCommand=null;
				mySqlCommand = new SqlCommand("NSEventBeginBatchxTitleEvents",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				SqlParameter SqlParamReturn = mySqlCommand.Parameters.Add("@Ret", SqlDbType.Int);
				SqlParamReturn.Direction = ParameterDirection.ReturnValue;                
				SqlParameter SqlParamBatchId = mySqlCommand.Parameters.Add("@EventBatchId",SqlDbType.BigInt);
				SqlParamBatchId.Direction=ParameterDirection.Output;
				mySqlCommand.Parameters.Add("@ProviderName",SqlDbType.NVarChar, 255).Value = "xContentEP";
				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						hr=(uint)(int)SqlParamReturn.Value;
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}

				if (!ret) return ret;

				//Add the event
				mySqlCommand = new SqlCommand("NSEventWritexTitleEvents",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				SqlParamReturn = mySqlCommand.Parameters.Add("@Ret", SqlDbType.Int);
				SqlParamReturn.Direction = ParameterDirection.ReturnValue;                
				mySqlCommand.Parameters.Add("@EventBatchId", SqlDbType.BigInt).Value = SqlParamBatchId.Value;
				mySqlCommand.Parameters.Add("@TitleId", SqlDbType.Int).Value = unchecked((int)titleId);
				mySqlCommand.Parameters.Add("@TitleLocale", SqlDbType.NVarChar, 10).Value = locale;
				mySqlCommand.Parameters.Add("@TitleName", SqlDbType.NVarChar, 30).Value = titleName;
				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						hr=(uint)(int)SqlParamReturn.Value;
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}

				if (!ret) return ret;

				// Commit the batch
				mySqlCommand = new SqlCommand("NSEventFlushBatchxTitleEvents",m_applicationConnection);
				mySqlCommand.CommandType=CommandType.StoredProcedure;
				SqlParamReturn = mySqlCommand.Parameters.Add("@Ret", SqlDbType.Int);
				SqlParamReturn.Direction = ParameterDirection.ReturnValue;                
				mySqlCommand.Parameters.Add("@EventBatchId", SqlDbType.BigInt).Value = SqlParamBatchId.Value;
				mySqlCommand.Parameters.Add("@EventCount", SqlDbType.Int).Value = 1;
				try
				{
					if (1==mySqlCommand.ExecuteNonQuery())
					{
						hr=(uint)(int)SqlParamReturn.Value;
						ret=true;
					}
				}
				catch
				{
					if (mySqlCommand!=null)
					{
						mySqlCommand.Cancel();
						mySqlCommand=null;
					}
				}
			}

			return ret;
		}

		/// <summary>
		/// Gets data for a title
		/// </summary>
		/// <param name="titleId"></param>
		/// <param name="titleLocale"></param>
		/// <param name="titleName"></param>
		/// <returns></returns>
		public bool GetTitle(uint titleId, string titleLocale, out string titleName)
		{
			bool ret=false;
			int index=0;
			titleName=null;

			lock (m_applicationConnection)
			{
				SqlDataReader myDataReader = null;
				SqlCommand mySqlCommand = new SqlCommand("SELECT TitleName FROM xTitleChron WHERE TitleId = 0x"+titleId.ToString("X8")+" AND TitleLocale = '"+titleLocale+"'", m_applicationConnection);

				try
				{
					myDataReader = mySqlCommand.ExecuteReader();

					if (myDataReader.Read())
					{
						titleName=myDataReader.GetString(index++);
						ret=true;
					}
				}
				finally
				{
					if (myDataReader != null)
						myDataReader.Close();
				}
			}
			return ret;
		}

		/// <summary>
		/// Sets data for a title
		/// </summary>
		/// <param name="titleId"></param>
		/// <param name="titleLocale"></param>
		/// <param name="titleName"></param>
		/// <returns></returns>
		public bool SetTitle(uint titleId, string titleLocale, string titleName)
		{
			bool fRows=false;
			int FieldsAffected = 0;

			lock (m_applicationConnection)
			{
				SqlDataReader myDataReader=null;
				SqlCommand mySqlCommand = new SqlCommand("SELECT * FROM xTitleChron WHERE TitleId = "+((int)titleId).ToString()+" AND TitleLocale = N'"+titleLocale+"'",m_applicationConnection);
				try
				{
					myDataReader=mySqlCommand.ExecuteReader();
					fRows=myDataReader.Read();
				}
				finally
				{
					if (myDataReader!=null)
					{
						myDataReader.Close();
						myDataReader=null;
					}
				}

				if (!fRows)
				{
					mySqlCommand = new SqlCommand(				
						"INSERT INTO xTitleChron (TitleId,TitleLocale,TitleName) "+
						"VALUES ("+
						((int)titleId).ToString()+","+
						"'"+titleLocale+"',"+
						"'"+titleName+"'"+
						")",
						m_applicationConnection);
	
					FieldsAffected = 0;
					try{FieldsAffected=mySqlCommand.ExecuteNonQuery();}
					catch{}
				}
				else
				{
					mySqlCommand = new SqlCommand(				
						"UPDATE xTitleChron "+
						"SET TitleName = '"+titleName+"' "+" "+
						"WHERE TitleId = "+((int)titleId).ToString()+" AND TitleLocale = N'"+titleLocale+"'",
						m_applicationConnection);
	
					FieldsAffected = 0;
					try{FieldsAffected=mySqlCommand.ExecuteNonQuery();}
					catch{}
				}
			}
			return (FieldsAffected==1);
		}

		/// <summary>
		/// Deletes data about a title
		/// </summary>
		/// <param name="titleId"></param>
		/// <returns></returns>
		public bool DeleteTitle(uint titleId)
		{
			bool ret=true;
			bool fRows=false;
			int FieldsAffected = 0;

			lock (m_applicationConnection)
			{
				SqlDataReader myDataReader=null;
				SqlCommand mySqlCommand = new SqlCommand("SELECT * FROM xTitleChron WHERE TitleId = 0x"+titleId.ToString("X8")+"",m_applicationConnection);
				try
				{
					myDataReader=mySqlCommand.ExecuteReader();
					fRows=myDataReader.Read();
				}
				finally
				{
					if (myDataReader!=null)
					{
						myDataReader.Close();
						myDataReader=null;
					}
				}

				if (fRows)
				{
					mySqlCommand = new SqlCommand(				
						"DELETE FROM xTitleChron WHERE TitleId = 0x"+titleId.ToString("X8"),
						m_applicationConnection);
	
					FieldsAffected = 0;
					try
					{
						FieldsAffected=mySqlCommand.ExecuteNonQuery();
						if (FieldsAffected==0)
						{
							ret=false;
						}
					}
					catch
					{
						ret=false;
					}
				}
			}
			return ret;
		}

		/// <summary>
		/// Delete all subscriber devices that match deviceName
		/// </summary>
		/// <param name="deviceName"></param>
		/// <returns></returns>
		public bool DeleteSubscriberDevices(string deliveryChannelName)
		{
			bool ret=true;
			int FieldsAffected = 0;

			lock (m_instanceConnection)
			{
				SqlCommand mySqlCommand = new SqlCommand("DELETE FROM NSSubscriberDevices WHERE DeliveryChannelName = '"+deliveryChannelName+"'",m_instanceConnection);
				try
				{
					FieldsAffected=mySqlCommand.ExecuteNonQuery();						
					if (FieldsAffected==0)
					{
						ret=false;
					}
				}
				catch
				{
					ret=false;
				}
			}
			return ret;
		}
				
		/// <summary>
		/// Dynamically rewrites stored procedures that distributor uses to create work items with new delivery channel
		/// Specifically NSCreatexLiveNotificationsDistributorWorkItems and NSCreatexContentNotificationsDistributorWorkItems
		/// </summary>
		/// <param name="deliveryChannel"></param>
		/// <returns></returns>
		public bool AlterNSCreatexNotificationsDistributorWorkItems(string deliveryChannel)
		{
			string sprocText1=null;
			string sprocText2=null;
			if (!GetStoredProcedureText(m_applicationConnection,"NSCreatexLiveNotificationsDistributorWorkItems",out sprocText1)) return false;
			if (!GetStoredProcedureText(m_applicationConnection,"NSCreatexContentNotificationsDistributorWorkItems",out sprocText2)) return false;
			string newSprocText1=sprocText1;
			string newSprocText2=sprocText2;
			if (!AlterNSCreatexNotificationsDistributorWorkItemsText(ref newSprocText1,deliveryChannel))return false;
			if (!AlterNSCreatexNotificationsDistributorWorkItemsText(ref newSprocText2,deliveryChannel))return false;
			if (!ExecuteNonQuery(newSprocText1))return false;
			if (!ExecuteNonQuery(newSprocText2))
			{
				//Rollback if possible
				ExecuteNonQuery(sprocText1);
				return false;
			}

			return true;
		}

		/// <summary>
		/// Gets the text of a stored procedure
		/// </summary>
		/// <param name="conn"></param>
		/// <param name="sprocName"></param>
		/// <param name="sprocText"></param>
		/// <returns></returns>
		private bool GetStoredProcedureText(SqlConnection conn, string sprocName, out string sprocText)
		{
			bool ret=false;
			int index=0;
			string tmpText=null;
			sprocText=null;
			int id=0;

			lock (conn)
			{
				SqlDataReader myDataReader = null;
				SqlCommand mySqlCommand = new SqlCommand("SELECT id FROM sysobjects WHERE name = '"+sprocName+"' AND type = 'P'", conn);

				try
				{
					myDataReader = mySqlCommand.ExecuteReader();

					if (myDataReader.Read())
					{
						id=myDataReader.GetInt32(index++);
					}
					myDataReader.Close();

					mySqlCommand = new SqlCommand("select text from syscomments WHERE id = "+id,conn);
					myDataReader = mySqlCommand.ExecuteReader();
					while (myDataReader.Read())
					{
						index=0;
						tmpText=myDataReader.GetString(index++);
						sprocText=sprocText+tmpText;
					}
					ret=true;

				}
				finally
				{
					if (myDataReader != null)
						myDataReader.Close();
				}
			}
			return ret;

		}

		/// <summary>
		/// Helper method for updating NSCreatexContentNotificationsDistributorWorkItems
		/// </summary>
		/// <param name="sprocText"></param>
		/// <param name="deliveryChannel"></param>
		/// <returns></returns>
		private bool AlterNSCreatexNotificationsDistributorWorkItemsText(ref string sprocText, string deliveryChannel)
		{
			string newSprocText=null;
			Regex _regexFindChannels = new Regex(@"[\040]*-- Create work item for (?<cname>.*?) channel.*?\n(.*?\)--\s*\S*\n\n)", RegexOptions.Compiled | RegexOptions.Singleline);
			Regex _regexFindChannelName = new Regex(@"N'(?<cname>.*?)'", RegexOptions.Compiled | RegexOptions.Singleline);
			MatchCollection matches = _regexFindChannels.Matches(sprocText);
			bool found=false;

			if (matches.Count>0)
			{
				//Prefix
				newSprocText=sprocText.Substring(0,matches[0].Index).Replace("CREATE PROCEDURE","ALTER PROCEDURE");

				//Remove any delivery channel that matches
				Match match = null;
				
				for (int i=0; i<matches.Count;i++)
				{
					match=_regexFindChannelName.Match(matches[i].Value);
					if (!match.Success) continue;
					if (match.Groups[1].Value.ToLower().CompareTo(deliveryChannel.ToLower())==0)
					{
						found=true;
					}
					newSprocText=newSprocText+matches[i].Value;
				}

				//Add new delivery channel if needed
				if (!found)
				{
					string newDeliveryChannel=matches[0].Value;
					match=_regexFindChannelName.Match(matches[0].Value);
					newDeliveryChannel = newDeliveryChannel.Replace(match.Groups[1].Value,deliveryChannel);
					newSprocText=newSprocText+newDeliveryChannel;
				}

				//Postfix
				newSprocText=newSprocText+sprocText.Substring(matches[matches.Count-1].Index+matches[matches.Count-1].Length);
				sprocText=newSprocText;

				return true;
			}

			return false;
		}

		/// <summary>
		/// Helper method for executing non queries
		/// </summary>
		/// <param name="query"></param>
		/// <returns></returns>
		private bool ExecuteNonQuery(string query)
		{
			bool ret=false;
			int rowsAffected=0;

			lock (m_applicationConnection)
			{
				SqlCommand mySqlCommand = new SqlCommand(query, m_applicationConnection);

				try
				{
					rowsAffected = mySqlCommand.ExecuteNonQuery();
					if (rowsAffected==-1)
					{
						ret=true;
					}
				}
				catch{}
			}
			return ret;
		}

		/// <summary>
		/// Get the SQL server UTC Date
		/// </summary>
		/// <returns></returns>
		public DateTime GetUTCDate()
		{
			lock(m_applicationConnection)
			{

				DateTime ret=DateTime.MinValue;
				int index=0;
				SqlDataReader myDataReader = null;
				SqlCommand mySqlCommand = new SqlCommand("SELECT GETUTCDATE()", m_applicationConnection);

				try
				{
					myDataReader = mySqlCommand.ExecuteReader();

					// Always call Read before accessing data.
					if (myDataReader.Read())
					{
						ret=myDataReader.GetDateTime(index++);
					}
				}
				finally
				{
					// Always call Close when done reading.
					if (myDataReader != null)
						myDataReader.Close();
				}

				return ret;
			}
		}

	}

	/// <summary>
	/// Access object for Alerts SQLNS service
	/// </summary>
	public class AlertsSQLNS
	{
		/// <summary>
		/// Service name
		/// </summary>
		private const string serviceName = "ns$xbox";

		/// <summary>
		/// Remote server name
		/// </summary>
		private string m_serverName=null;

		/// <summary>
		/// Service control object
		/// </summary>
		private ServiceController m_sc = null;

		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="serverName"></param>
		public AlertsSQLNS(string serverName)
		{
			m_serverName=serverName;
		}

		bool WaitForServiceControllerStatus(string serviceName, string m_serverName, ServiceControllerStatus waitForStatus, int retrySecs)
		{
			int retry = 0;
			ServiceController tempSC = null;

			//Have to create a new ServiceController each time you want the status!
			tempSC = new ServiceController(serviceName, m_serverName);
			if (null==tempSC)
			{
				return(false);
			}

			while (!tempSC.Status.Equals(waitForStatus))
			{
				System.Threading.Thread.Sleep(500);
				++retry;
				if ((retrySecs / 2) == retry)	// Recheck status every 0.5 seconds
				{
					return(false);
				}

				tempSC = new ServiceController(serviceName, m_serverName);
				if (null==tempSC)
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Restart the service
		/// </summary>
		/// <returns></returns>
		public bool Restart()
		{
			try
			{
				m_sc = new ServiceController(serviceName,m_serverName);
				if (null==m_sc) return false;

				if (!m_sc.Status.Equals(ServiceControllerStatus.Stopped))
				{
					try
					{
						m_sc.Stop();
						if (!WaitForServiceControllerStatus(serviceName, m_serverName, ServiceControllerStatus.Stopped, 30))
						{
							return false;
						}
					}
					catch
					{
						return false;
					}
				}

				try
				{
					m_sc.Start();
					if (!WaitForServiceControllerStatus(serviceName, m_serverName, ServiceControllerStatus.Running, 30))
					{
						return false;
					}
				}
				catch
				{
					return false;
				}
			}
			finally
			{
				m_sc=null;
			}

			return true;
		}
	}
}
