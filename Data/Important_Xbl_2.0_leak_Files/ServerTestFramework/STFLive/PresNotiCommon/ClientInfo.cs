// ClientInfo.cs
//
//	Test Client informaion and state.  
//	(Needed for PresNoti framework and test cases but might be generally usefull)
//

using System;
using System.Net;
using System.Xml;
using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.PresNotiCommon
{
	//////////////////////////////////////
	// PN Client Info
	//	Info that is or needs to be made unique for each client test machine
	//
	public class PNClientInfo
	{
		private static uint _LocalIP = 0;
		public static uint LocalIP
		{
			get 
			{
				if(_LocalIP == 0)
				{
					// Get local IP to use as that of the SG connected too.
					IPHostEntry hostEntry = Dns.GetHostEntry( Dns.GetHostName() );

					if( Global.SGIPMatchAddr != IPAddress.Any )
					{
						// A "match" pattern was found in the config xml file
						byte[] matchBytes = Global.SGIPMatchAddr.GetAddressBytes();

						for(int i = 0; i < hostEntry.AddressList.Length; ++i)
						{
							byte[] ipBytes = hostEntry.AddressList[i].GetAddressBytes();
							
							if (ipBytes.Length!=4)
							{
								// No support for IPv6 addresses
								continue;
							}

							// Match the bytes in the address to what we want to find (0 indicates a skip)
							int j;
							for(j = 0; j < ipBytes.Length; ++j)
							{
								if(matchBytes[j] != 0 && ipBytes[j] != matchBytes[j])
								{
									break;
								}
							}

							if(j == ipBytes.Length)
							{
								_LocalIP = ((uint) ipBytes[3]<<24) |
									((uint) ipBytes[2]<<16) |
									((uint) ipBytes[1]<< 8) |
									((uint) ipBytes[0]<< 0);
							}
						}
					}
					else 
					{
						// Use the first address in the list
						_LocalIP = uint.MaxValue;
						IPAddress[] addressList = hostEntry.AddressList;
						foreach( IPAddress ip in addressList )
						{
							byte[] ipBytes = ip.GetAddressBytes();
							if (ipBytes.Length == 4) 
							{
								uint IP = 
									((uint) ipBytes[3]<<24) |
									((uint) ipBytes[2]<<16) |
									((uint) ipBytes[1]<< 8) |
									((uint) ipBytes[0]<< 0);
					
								uint hoOld = (uint)IPAddress.NetworkToHostOrder( (int)_LocalIP );
								uint hoNew = (uint)IPAddress.NetworkToHostOrder( (int)IP );

								if( hoNew < hoOld )
								{
									_LocalIP = IP;
								}
							}
						}
					}
				}
				return _LocalIP;
			}
		}

		///////////////////////////////////////////////////////////////////////
		// Static Property: Client ID
		//	Used to differentiate test clients for ID generation
		public static ushort ClientId
		{
			get{ return clientId; }
		}
		private static ushort clientId = 1;

		static PNClientInfo()
		{
			int randomId = new RandomEx().Next();
			clientId = (ushort)(((randomId >> 16) + randomId) & 0xffff);
		}
	}
}

