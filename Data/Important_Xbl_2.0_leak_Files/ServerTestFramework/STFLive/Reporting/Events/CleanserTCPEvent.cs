using System;
using System.Net;
using System.Net.Sockets;

using System.IO;
using System.Text;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Threading;


using xonline.common.mgmt;
//using xonline.server.cleanser.svr;

using xonline.common.config;


namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// CleanserTCPEvent
    /// </summary>
    public class CleanserTCPEvent : ReportingEvent
    {
        protected int _componentID; 
        protected Socket[] _rptSock;
        protected int _iNumCleanser;
        protected DateTime _dtEvent;


        /// <summary>
        /// CleanserTCPEvent constructor
        /// </summary>
        public CleanserTCPEvent( )
        {
            string[] szServers;

            szServers = Config.GetServerListByInterface(Interface.cleanser);
            _iNumCleanser = szServers.Length;

            _dtEvent = DateTime.UtcNow;
        }
        
        /// <summary>
        /// ConnectToCleanser
        /// </summary>
        public void ConnectToCleanser( int serverID, int componentID)
        {
            string[] szServers;

            szServers = Config.GetServerListByInterface(Interface.cleanser);
            serverID %= _iNumCleanser;
            
            if (_rptSock==null)
            {
                _rptSock = new Socket[_iNumCleanser];
            }

            // Create a TCP/IP socket.
            if(_rptSock[serverID] == null)
                _rptSock[serverID] = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            
            //
            if(_rptSock[serverID].Connected)
            {
                return;
            }
            
            //            
            IInterfaceInfo iface = Config.GetInterface(szServers[serverID], Interface.cleanser);
            IPEndPoint remoteEP = new IPEndPoint(iface.IPAddress, iface.Port);

            // Connect to the remote endpoint.
            _rptSock[serverID].Connect( remoteEP);   

            ReportMessageConnect connect = new  ReportMessageConnect();
            //connect.iServerID = serverID; // ServerID is deprecated in NPDB
            connect.iComponentID = componentID;
            connect.vcServer = szServers[serverID];
            SocketSend(serverID, (byte[])connect);
        }

        /// <summary>
        /// DisconnectFromCleanser
        /// </summary>
        public void DisconnectFromCleanser(int serverID)
        {
            serverID %= _iNumCleanser;
            
            if (_rptSock[serverID] !=null && _rptSock[serverID].Connected)
            {
                ReportMessageBase disconnect = new ReportMessageBase();
                disconnect.bMsgType = ( byte ) RPT_MSG_TYPE.RPT_MSG_DISCONNECT;
                SocketSend(serverID, (byte[])disconnect);
                try
                {
                    _rptSock[serverID].Shutdown(SocketShutdown.Both);
                    _rptSock[serverID].Close();  
                    _rptSock[serverID] = null;
                }
                catch (Exception e)
                {
                    Console.WriteLine("Exception caught: " + e.Message);
                }
           }
        }

        /// <summary>
        /// SocketSend
        /// </summary>
        protected void SocketSend(int serverID, byte[] buffer)
        {      
            serverID %= _iNumCleanser;

            int sizeSent = _rptSock[serverID].Send(buffer, SocketFlags.None);
            
            if ( sizeSent != buffer.Length)
            {
                throw new Exception("Failed to send full message: original size = " + buffer.Length + " sent size  = "+sizeSent);
            }
        }

        /// <summary>
        /// SendMessage
        /// </summary>
        protected void SendMessage(int serverID, int componentID, string logLine)
        {
            serverID %= _iNumCleanser;
            
            ReportMessageData data = new ReportMessageData();                           
            data.szMessage =logLine;
            data.usSize += ( ushort ) ( Encoding.UTF8.GetByteCount( logLine ) );    
            data.llTime = _dtEvent.ToFileTimeUtc( );
            SocketSend(serverID, (byte[])data);
        }

    }

    /// <summary>
    /// MigrateAccountTCPEvent
    /// </summary>
    public class MigrateAccountTCPEvent : CleanserTCPEvent
    {
        private long _userPassportPuid,_userPuid; 
        private int _hr;
    
        public MigrateAccountTCPEvent()
        {
            _componentID = 7; // Component.xuacs;
        }
        
        public void SendLogLine(int serverID, long userPassportPuid, long userPuid, int hr)
        {
            //		MIGRATEXBOX1USER|userPassportPuid|userPuid|hr

            _userPassportPuid = userPassportPuid;
            _userPuid = userPuid;
            _hr = hr;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);
    
            //		MIGRATEXBOX1USER|userPassportPuid|userPuid|hr
            string logLine = string.Format("MIGRATEXBOX1USER|{0}|{1}|{2}",
                                                           _userPassportPuid,_userPuid,_hr );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// ProvisionTCPEvent 
    /// </summary>
    public class ProvisionTCPEvent : CleanserTCPEvent
    {
        private long _aPuid, _userPuid,  _oldXboxOfferId,  _newXboxOfferId;
        private string  _serviceInstanceId;
        private int  _oldTierId, _newTierId;
    
        public ProvisionTCPEvent()
        {
            _componentID = 5; // Component.xcbk;
        }
        
        public void SendLogLine(int serverID, long aPuid, long userPuid, string serviceInstanceId, long oldXboxOfferId, int oldTierId, long newXboxOfferId, int newTierId)
        {
            _aPuid = aPuid;
            _userPuid = userPuid;
            _serviceInstanceId = serviceInstanceId;
            _oldXboxOfferId = oldXboxOfferId;
            _oldTierId = oldTierId;
            _newXboxOfferId = newXboxOfferId;
            _newTierId = newTierId;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);
    
            //	PROVISIONSERVICE|aPuid|userPuid|serviceInstanceId|oldXboxOfferId|oldTierId|newXboxOfferId|newTierId
            string logLine = string.Format("PROVISIONSERVICE|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                                                            _aPuid, _userPuid, _serviceInstanceId, _oldXboxOfferId, _oldTierId, _newXboxOfferId, _newTierId );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// DeprovisionTCPEvent 
    /// </summary>
    public class DeprovisionTCPEvent : CleanserTCPEvent
    {
        private long _aPuid, _userPuid,  _oldXboxOfferId,  _newXboxOfferId;
        private string  _serviceInstanceId;
        private int  _oldTierId, _newTierId;
    
        public DeprovisionTCPEvent()
        {
            _componentID = 5; // Component.xcbk;
        }
        
        public void SendLogLine(int serverID, long aPuid, long userPuid, string serviceInstanceId, long oldXboxOfferId, int oldTierId, long newXboxOfferId, int newTierId)
        {
            _aPuid = aPuid;
            _userPuid = userPuid;
            _serviceInstanceId = serviceInstanceId;
            _oldXboxOfferId = oldXboxOfferId;
            _oldTierId = oldTierId;
            _newXboxOfferId = newXboxOfferId;
            _newTierId = newTierId;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);
    
            //	DEPROVISIONSERVICE|aPuid|userPuid|serviceInstanceId|oldXboxOfferId|oldTierId|newXboxOfferId|newTierId
            string logLine = string.Format("DEPROVISIONSERVICE|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                                                            _aPuid, _userPuid, _serviceInstanceId, _oldXboxOfferId, _oldTierId, _newXboxOfferId, _newTierId );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }



    /// <summary>
    /// ContentTCPEvent
    /// </summary>
    public class ContentTCPEvent : CleanserTCPEvent
    {
        private long _biMachineID, _biUserPUID0, _biUserPUID1, _biUserPUID2, _biUserPUID3; 
        private int _ititleID;
        private long _biOfferID; 
        private int _hresult;
    
        public ContentTCPEvent()
        {
            _componentID = 6; // Component.xbos;
        }

        public void SendLogLine(int serverID, long biMachineID, long biUserPUID0, long biUserPUID1, long biUserPUID2, long biUserPUID3, int ititleID, long biOfferID, int hresult)
        {
            //   CONTENTREF|MachineID|userPUID0|userPUID1|userPUID2|userPUID3|titleID|offerID|hresult|referralNonce|Nonce

            _biMachineID = biMachineID;
            _biUserPUID0 = biUserPUID0;
            _biUserPUID1 = biUserPUID1;
            _biUserPUID2 = biUserPUID2;
            _biUserPUID3 = biUserPUID3; 
            _ititleID = ititleID;
            _biOfferID = biOfferID; 
            _hresult = hresult;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //   CONTENTREF|MachineID|userPUID0|userPUID1|userPUID2|userPUID3|titleID|offerID|hresult|referralNonce|Nonce
            string logLine = string.Format("CONTENTREF|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|fffffff|123123123123123",
                                                           _biMachineID,  _biUserPUID0,  _biUserPUID1,  _biUserPUID2,  _biUserPUID3,  _ititleID,  _biOfferID,  _hresult );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }


    /// <summary>
    /// ContentXeTCPEvent - Not Done
    /// </summary>
    public class ContentXeTCPEvent : CleanserTCPEvent
    {
        private long _owner_machinePuid, _userPuid, _MachinePuid; 
        private string _contentId;
        private int _packageSize, _installSize, _locations,_hresult;
    
        public ContentXeTCPEvent()
        {
            _componentID = 6; // Component.xbos;
        }

        public void SendLogLine(int serverID, long owner_machinePuid, long userPuid, long MachinePuid, string contentId, int packageSize, int installSize, int locations, int hresult)
        {
            _owner_machinePuid = owner_machinePuid;
            _userPuid = userPuid;
            _MachinePuid = MachinePuid;
            _contentId = contentId;
            _packageSize = packageSize; 
            _installSize = installSize;
            _locations = locations; 
            _hresult = hresult;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //        XeContentReferral|owner_machinePuid|userPuid|MachinePuid|contentId|packageSize|installSize|locations|hresult|Nonce
            string logLine = string.Format("XeContentReferral|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|123123123123123",
                                                           _owner_machinePuid, _userPuid, _MachinePuid, _contentId, _packageSize, _installSize, _locations, _hresult );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// PresenceTitleStartTCPEvent
    /// </summary>
    public class PresenceTitleStartTCPEvent : CleanserTCPEvent
    {
        private long _MachinePUID, _UserPUID, _XboxIP, _SessKey; 
        private int _TitleID, _State;
        private short _Xboxport;
    
        public PresenceTitleStartTCPEvent()
        {
            _componentID = 17; // Component.xpserver;
        }

        public void SendLogLine(int serverID, long MachinePUID, int TitleID, long UserPUID, int State, long XboxIP, short Xboxport, long SessKey)
        {
            _MachinePUID = MachinePUID;
            _UserPUID = UserPUID;
            _XboxIP = XboxIP;
            _SessKey = SessKey;
            _TitleID = TitleID; 
            _State = State;
            _Xboxport = Xboxport; 

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            // TITLESTART|      MachinePUID|     TitleID|    UserPUID|              State|Xbox IP|    Xbox port|SessKey
            string logLine = string.Format("TITLESTART|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                                                           _MachinePUID, _TitleID, _UserPUID, _State, _XboxIP, _Xboxport, _SessKey );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// PresenceTitleEndTCPEvent 
    /// </summary>
    public class PresenceTitleEndTCPEvent : CleanserTCPEvent
    {
        private long _MachinePUID, _UserPUID, _XboxIP, _SessKey; 
        private int _TitleID, _State, _Duration;
        private short _Xboxport;
    
        public PresenceTitleEndTCPEvent()
        {
            _componentID = 17; // Component.xpserver;
        }

        public void SendLogLine(int serverID, long MachinePUID, int TitleID, long UserPUID, int State, long XboxIP, short Xboxport, long SessKey, int Duration)
        {
            _MachinePUID = MachinePUID;
            _UserPUID = UserPUID;
            _XboxIP = XboxIP;
            _SessKey = SessKey;
            _TitleID = TitleID; 
            _State = State;
            _Xboxport = Xboxport; 
            _Duration = Duration; 

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //   TITLEND|MachinePUID|     TitleID|    UserPUID|        State|Xbox IP|Xbox port|SessKey|Duration(ms)
            string logLine = string.Format("TITLEND|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}",
                                                           _MachinePUID, _TitleID, _UserPUID, _State, _XboxIP, _Xboxport, _SessKey, _Duration );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// SessionStartTCPEvent
    /// </summary>
    public class SessionStartTCPEvent : CleanserTCPEvent
    {
        private long _MachinePUID, _UserPUID, _SessionID; 
        private int _TitleID, _State;
    
        public SessionStartTCPEvent()
        {
            _componentID = 17; // Component.xpserver;
        }

        public void SendLogLine(int serverID, long MachinePUID,  long UserPUID, int TitleID, int State, long SessionID)
        {
            _MachinePUID = MachinePUID;
            _UserPUID = UserPUID;
            _TitleID = TitleID; 
            _State = State;
            _SessionID = SessionID; 

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //SESSTART|MachinePUID|TitleID|UserPUID|State|SessionID 
            string logLine = string.Format("SESSTART|{0}|{1}|{2}|{3}|{4}",
                                                           _MachinePUID, _TitleID, _UserPUID, _State, _SessionID );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// SessionEndTCPEvent
    /// </summary>
    public class SessionEndTCPEvent : CleanserTCPEvent
    {
        private long _MachinePUID, _UserPUID, _SessionID; 
        private int _TitleID, _State, _Duration;
    
        public SessionEndTCPEvent()
        {
            _componentID = 17; // Component.xpserver;
        }

        public void SendLogLine(int serverID, long MachinePUID,  long UserPUID, int TitleID, int State, long SessionID, int Duration)
        {
            _MachinePUID = MachinePUID;
            _UserPUID = UserPUID;
            _TitleID = TitleID; 
            _State = State;
            _SessionID = SessionID; 
            _Duration = Duration; 

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //SESEND|MachinePUID|TitleID|UserPUID|State|SessionID |Duration(ms)
            string logLine = string.Format("SESEND|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                                                           _MachinePUID, _TitleID, _UserPUID, _State, _SessionID, _Duration );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// PresenceGuestTCPEvent
    /// </summary>
    public class PresenceGuestTCPEvent : CleanserTCPEvent
    {
        private long _MachinePUID, _UserPUID; 
        private int _TitleID, _State, _OldGuests, _NewGuests;
    
        public PresenceGuestTCPEvent()
        {
            _componentID = 17; // Component.xpserver;
        }

        public void SendLogLine(int serverID, long MachinePUID, int TitleID, long UserPUID, int State, int OldGuests, int NewGuests)
        {
            _MachinePUID = MachinePUID;
            _UserPUID = UserPUID;
            _TitleID = TitleID; 
            _State = State;
            _OldGuests = OldGuests; 
            _NewGuests = NewGuests;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            // GUESTCHG|MachinePUID|TitleID|UserPUID|State|OldGuests|NewGuests
            string logLine = string.Format("GUESTCHG|{0}|{1}|{2}|{3}|{4}|{5}",
                                                           _MachinePUID, _TitleID, _UserPUID, _State, _OldGuests, _NewGuests );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// XePurchaseTCPEvent
    /// </summary>
    public class XePurchaseTCPEvent : CleanserTCPEvent
    {
        private long _machinePUID , _userPUID, _offerID; 
        private int _lang, _tier , _paymentType, _priceW, _priceF, _payInstr, _hr;
        private byte _country;
    
        public XePurchaseTCPEvent()
        {
            _componentID = 6; // Component.xbos;
        }

        public void SendLogLine(int serverID, long  machinePUID , long userPUID    , byte country, int lang, int tier, long offerID   , int paymentType, int priceW, int priceF, int payInstr, int hr)
        {
            _machinePUID = machinePUID;
            _userPUID = userPUID;
            _offerID = offerID; 
            _lang = lang;
            _tier = tier; 
            _paymentType = paymentType;
            _priceW = priceW;
            _priceF = priceF;
            _payInstr = payInstr; 
            _hr = hr;
            _country = country;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            // XeOfferPurchase|machinePUID |userPUID    |country|lang|tier| offerID   |paymentType|priceW|priceF|payInstr|hr|Nonce
            string logLine = string.Format("XeOfferPurchase|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}",
                                                            _machinePUID , _userPUID    , _country, _lang, _tier, _offerID   , _paymentType, _priceW, _priceF, _payInstr, _hr);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }


    /// <summary>
    /// EliteMigrationTCPEvent
    /// </summary>
    public class EliteMigrationTCPEvent : CleanserTCPEvent
    {
        private long _biSgNonce, _biUserPUID, _biOldMachinePUID, _biNewMachinePUID; 
        private int _iUserLicenses, _iMachineLicenses, _iHr;
    
        public EliteMigrationTCPEvent()
        {
            _componentID = 6; // xonline.server.xbos;
        }
        
        public void SendLogLine(int serverID, long biSgNonce, long biUserPUID, long biOldMachinePUID, long biNewMachinePUID,  int iUserLicenses, int iMachineLicenses, int iHr)
        {
            //LICTRANSFER|SGNonce|UserPUID|OldMachineID|NewMachineID|UserLicenses|MachineLicenses|hr

            _biSgNonce = biSgNonce;
            _biUserPUID = biUserPUID;
            _biOldMachinePUID = biOldMachinePUID;
            _biNewMachinePUID = biNewMachinePUID;
            _iUserLicenses = iUserLicenses; 
            _iMachineLicenses = iMachineLicenses;
            _iHr = iHr; 

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LICTRANSFER|SGNonce|UserPUID|OldMachineID|NewMachineID|UserLicenses|MachineLicenses|hr
            string logLine = string.Format("LICTRANSFER|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                                                           _biSgNonce, _biUserPUID, _biOldMachinePUID, _biNewMachinePUID,  _iUserLicenses, _iMachineLicenses, _iHr );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// ContentTCPEvent
    /// </summary>
    public class GenericTCPEvent : CleanserTCPEvent
    {
        public GenericTCPEvent()
        {
            _componentID = 3; //random component
        }

        public void SendLogLine(int serverID, string szHeader, int iNumColumn)
        {
            ConnectToCleanser(serverID, _componentID);

            //  Random
            string logLine = string.Format("{0}", szHeader);
            for(int ii=0; ii<iNumColumn; ii++)
            {
                logLine += string.Format("|{0}", ii*12345);
            }

            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

        public void SendLogLine(int serverID, string szHeader, int iNumColumn, int iSizeOfColumn)
        {
            ConnectToCleanser(serverID, _componentID);

            string szColumn = new string('y', iSizeOfColumn);

            //  Random
            string logLine = string.Format("{0}", szHeader);
            for(int ii=0; ii<iNumColumn; ii++)
            {
                logLine += string.Format("|{0}", szColumn);
            }

            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }
        
        
        public void SendLogLine(int serverID, string szHeader, string szLogLine)
        {
            ConnectToCleanser(serverID, _componentID);

            string logLine = string.Format("{0}|{1}", szHeader,szLogLine);
            
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }
    }
    
    /// <summary>
    /// ArgonTCPEvent
    /// </summary>
    public class ArgonTCPEvent : CleanserTCPEvent
    {
        private long _bi_machine_puid; 
        private string _vc_argon_data;
    
        public ArgonTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID, long bi_machine_puid, string vc_argon_data)
        {

            _bi_machine_puid = bi_machine_puid;
            _vc_argon_data = vc_argon_data;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LS-DHW|<machine_puid>|<MSGDATA_ASCIITEXT>
            string logLine = string.Format("LS-DHW|{0}|{1}",
                                                           _bi_machine_puid, _vc_argon_data );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// GeoFenceOfferPurchaseTCPEvent
    /// </summary>
    public class GeoFenceOfferPurchaseTCPEvent : CleanserTCPEvent
    {
        private long _bi_user_puid, _bi_machine_puid, _bi_offer_id; 
        private string _vc_reasoncode, _vc_ip_address, _vc_countrycode ;
    
        public GeoFenceOfferPurchaseTCPEvent()
        {
            _componentID = 6; // Component.xpserver;
        }
        
        public void SendLogLine(int serverID, string vc_reasoncode, long bi_machine_puid, long bi_user_puid, string vc_ip_address, string vc_countrycode, long bi_offer_id)
        {

            _bi_machine_puid = bi_machine_puid;
            _bi_user_puid = bi_user_puid;
            _bi_offer_id = bi_offer_id;
            _vc_reasoncode = vc_reasoncode;
            _vc_ip_address = vc_ip_address;
            _vc_countrycode = vc_countrycode;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            // GeoFenceOfferPurchase|<reasonCode>|user_puid|machine_puid|user_ip|geoinfo_country|offerID
            string logLine = string.Format("GeoFenceOfferPurchase|{0}|{1}|{2}|{3}|{4}|{5}",
                                                           _vc_reasoncode, _bi_user_puid, _bi_machine_puid, _vc_ip_address, _vc_countrycode, _bi_offer_id );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// GeoFenceContentReferralTCPEvent
    /// </summary>
    public class GeoFenceContentReferralTCPEvent : CleanserTCPEvent
    {
        private long _bi_user_puid, _bi_machine_puid, _bi_offer_id; 
        private string _vc_reasoncode, _vc_ip_address, _vc_countrycode ;
    
        public GeoFenceContentReferralTCPEvent()
        {
            _componentID = 6; // Component.xpserver;
        }
        
        public void SendLogLine(int serverID, string vc_reasoncode, long bi_machine_puid, long bi_user_puid, string vc_ip_address, string vc_countrycode, long bi_offer_id)
        {

            _bi_machine_puid = bi_machine_puid;
            _bi_user_puid = bi_user_puid;
            _bi_offer_id = bi_offer_id;
            _vc_reasoncode = vc_reasoncode;
            _vc_ip_address = vc_ip_address;
            _vc_countrycode = vc_countrycode;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            // GeoFenceContentReferral|<reasonCode>|user_puid|machine_puid|user_ip|geoinfo_country|offerID
            string logLine = string.Format("GeoFenceContentReferral|{0}|{1}|{2}|{3}|{4}|{5}",
                                                           _vc_reasoncode, _bi_user_puid, _bi_machine_puid, _vc_ip_address, _vc_countrycode, _bi_offer_id );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// GeoFenceVideoPurchaseTCPEvent
    /// </summary>
    public class GeoFenceVideoPurchaseTCPEvent : CleanserTCPEvent
    {
        private long _bi_user_puid, _bi_machine_puid; 
        private string _vc_reasoncode, _vc_ip_address, _vc_countrycode ;
        private Guid _ui_wmid;
        private int _i_videotype;
        
    
        public GeoFenceVideoPurchaseTCPEvent()
        {
            _componentID = 6; // Component.xpserver;
        }
        
        public void SendLogLine(int serverID, string vc_reasoncode, long bi_machine_puid, long bi_user_puid, string vc_ip_address, string vc_countrycode, Guid ui_wmid, int i_videotype)
        {

            _bi_machine_puid = bi_machine_puid;
            _bi_user_puid = bi_user_puid;
            _vc_reasoncode = vc_reasoncode;
            _vc_ip_address = vc_ip_address;
            _vc_countrycode = vc_countrycode;
            _ui_wmid = ui_wmid;
            _i_videotype = i_videotype;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //GeoFenceVideoPurchase|<reasonCode>|user_puid|machine_puid|user_ip|geoinfo_country|wmid|videoType
            string logLine = string.Format("GeoFenceVideoPurchase|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                                                           _vc_reasoncode, _bi_user_puid, _bi_machine_puid, _vc_ip_address, _vc_countrycode, _ui_wmid,  _i_videotype);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// GeoFenceVideoAcquireURLTCPEvent
    /// </summary>
    public class GeoFenceVideoAcquireURLTCPEvent : CleanserTCPEvent
    {
        private long _bi_user_puid, _bi_machine_puid; 
        private string _vc_reasoncode, _vc_ip_address, _vc_countrycode ;
        private Guid _ui_wmid;
        private int _i_videotype;
        
    
        public GeoFenceVideoAcquireURLTCPEvent()
        {
            _componentID = 6; // Component.xpserver;
        }
        
        public void SendLogLine(int serverID, string vc_reasoncode, long bi_machine_puid, long bi_user_puid, string vc_ip_address, string vc_countrycode, Guid ui_wmid, int i_videotype)
        {

            _bi_machine_puid = bi_machine_puid;
            _bi_user_puid = bi_user_puid;
            _vc_reasoncode = vc_reasoncode;
            _vc_ip_address = vc_ip_address;
            _vc_countrycode = vc_countrycode;
            _ui_wmid = ui_wmid;
            _i_videotype = i_videotype;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //GeoFenceVideoAcquireURL|<reasonCode>|user_puid|machine_puid|user_ip|geoinfo_country|wmid|videoType
            string logLine = string.Format("GeoFenceVideoAcquireURL|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                                                           _vc_reasoncode, _bi_user_puid, _bi_machine_puid, _vc_ip_address, _vc_countrycode, _ui_wmid,  _i_videotype);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// GeoFenceVideoAcquireLicenseTCPEvent
    /// </summary>
    public class GeoFenceVideoAcquireLicenseTCPEvent : CleanserTCPEvent
    {
        private long _bi_user_puid, _bi_machine_puid; 
        private string _vc_reasoncode, _vc_ip_address, _vc_countrycode ;
        private Guid _ui_wmid;
        private int _i_videotype;
        
    
        public GeoFenceVideoAcquireLicenseTCPEvent()
        {
            _componentID = 6; // Component.xpserver;
        }
        
        public void SendLogLine(int serverID, string vc_reasoncode, long bi_machine_puid, long bi_user_puid, string vc_ip_address, string vc_countrycode, Guid ui_wmid, int i_videotype)
        {

            _bi_machine_puid = bi_machine_puid;
            _bi_user_puid = bi_user_puid;
            _vc_reasoncode = vc_reasoncode;
            _vc_ip_address = vc_ip_address;
            _vc_countrycode = vc_countrycode;
            _ui_wmid = ui_wmid;
            _i_videotype = i_videotype;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //GeoFenceVideoAcquireLicense|<reasonCode>|user_puid|machine_puid|user_ip|geoinfo_country|wmid|videoType
            string logLine = string.Format("GeoFenceVideoAcquireLicense|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                                                           _vc_reasoncode, _bi_user_puid, _bi_machine_puid, _vc_ip_address, _vc_countrycode, _ui_wmid,  _i_videotype);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// BannerViewAggTCPEvent
    /// </summary>
    public class BannerViewAggTCPEvent : CleanserTCPEvent
    {
        private long _bi_banner_counter; 
        private byte _ti_banner_type_id;
    
        public BannerViewAggTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID, long bi_banner_counter, byte ti_banner_type_id)
        {

            _bi_banner_counter = bi_banner_counter;
            _ti_banner_type_id = ti_banner_type_id;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LSA-BAN_VW|bannerID|count
            string logLine = string.Format("LSA-BAN_VW|{0}|{1}",
                                                           _ti_banner_type_id, _bi_banner_counter );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }


    /// <summary>
    /// BannerViewTCPEvent
    /// </summary>
    public class BannerViewTCPEvent : CleanserTCPEvent
    {
        private byte _ti_banner_type_id;
        private long _bi_user_puid; 
        private int _i_clienttimestamp; 
        private int _i_seqnum; 
    
        public BannerViewTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID,  byte ti_banner_type_id, long bi_user_puid, int i_clienttimestamp, int i_seqnum)
        {

            _ti_banner_type_id = ti_banner_type_id;
            _bi_user_puid = bi_user_puid;
            _i_clienttimestamp = i_clienttimestamp;
            _i_seqnum = i_seqnum;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LS-BAN_VW|bannerID|userPUID|clientTimestamp|sequenceNumber
            string logLine = string.Format("LS-BAN_VW|{0}|{1}|{2}|{3}",
                                                           _ti_banner_type_id, _bi_user_puid,  _i_clienttimestamp, _i_seqnum);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// BannerClickAggTCPEvent
    /// </summary>
    public class BannerClickAggTCPEvent : CleanserTCPEvent
    {
        private long _bi_banner_counter; 
        private byte _ti_banner_type_id;
    
        public BannerClickAggTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID, long bi_banner_counter, byte ti_banner_type_id)
        {

            _bi_banner_counter = bi_banner_counter;
            _ti_banner_type_id = ti_banner_type_id;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LSA-BAN_CL|bannerID|count
            string logLine = string.Format("LSA-BAN_CL|{0}|{1}",
                                                            _ti_banner_type_id, _bi_banner_counter );
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }


    /// <summary>
    /// BannerClickTCPEvent
    /// </summary>
    public class BannerClickTCPEvent : CleanserTCPEvent
    {
        private byte _ti_banner_type_id;
        private long _bi_user_puid; 
        private int _i_clienttimestamp; 
        private int _i_seqnum; 
    
        public BannerClickTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID,  byte ti_banner_type_id, long bi_user_puid, int i_clienttimestamp, int i_seqnum)
        {

            _ti_banner_type_id = ti_banner_type_id;
            _bi_user_puid = bi_user_puid;
            _i_clienttimestamp = i_clienttimestamp;
            _i_seqnum = i_seqnum;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LS-BAN_CL|bannerID|userPUID|clientTimestamp|sequenceNumber
            string logLine = string.Format("LS-BAN_CL|{0}|{1}|{2}|{3}",
                                                           _ti_banner_type_id, _bi_user_puid,  _i_clienttimestamp, _i_seqnum);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// BannerPurchaseTCPEvent
    /// </summary>
    public class BannerPurchaseTCPEvent : CleanserTCPEvent
    {
        private byte _ti_banner_type_id;
        private long _bi_offer_id; 
        private long _bi_user_puid; 
        private int _i_clienttimestamp; 
   
        public BannerPurchaseTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID,  byte ti_banner_type_id, long bi_offer_id, long bi_user_puid, int i_clienttimestamp)
        {

            _ti_banner_type_id = ti_banner_type_id;
            _bi_user_puid = bi_user_puid;
            _i_clienttimestamp = i_clienttimestamp;
            _bi_offer_id = bi_offer_id;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LS-MP_P|bannerID|offerID|userPUID|clientTimestamp
            string logLine = string.Format("LS-MP_P|{0}|{1}|{2}|{3}",
                                                           _ti_banner_type_id, _bi_offer_id, _bi_user_puid,  _i_clienttimestamp);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// BannerPurchaseAggTCPEvent
    /// </summary>
    public class BannerPurchaseAggTCPEvent : CleanserTCPEvent
    {
        private byte _ti_banner_type_id;
        private long _bi_offer_id; 
        private int _i_count; 
   
        public BannerPurchaseAggTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID,  byte ti_banner_type_id, long bi_offer_id,  int i_count)
        {

            _ti_banner_type_id = ti_banner_type_id;
            _i_count = i_count;
            _bi_offer_id = bi_offer_id;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LSA-MP_P|bannerID|offerID|count
            string logLine = string.Format("LSA-MP_P|{0}|{1}|{2}",
                                                           _ti_banner_type_id, _bi_offer_id, _i_count);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }


    /// <summary>
    /// FusionTCPEvent
    /// </summary>
    public class FusionTCPEvent : CleanserTCPEvent
    {
        private int _i_title_id;
        private int _i_hr; 
        private long _bi_user_puid; 
        private int _i_clienttimestamp; 
   
        public FusionTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID,  int i_title_id, int i_hr, long bi_user_puid, int i_clienttimestamp)
        {

            _i_title_id = i_title_id;
            _bi_user_puid = bi_user_puid;
            _i_clienttimestamp = i_clienttimestamp;
            _i_hr = i_hr;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LS-FU|TitleID|hr|userPuid|clientTimestamp
            string logLine = string.Format("LS-FU|{0}|{1}|{2}|{3}",
                                                           _i_title_id, _i_hr, _bi_user_puid,  _i_clienttimestamp);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// FusionAggTCPEvent
    /// </summary>
    public class FusionAggTCPEvent : CleanserTCPEvent
    {
        private int _i_title_id;
        private int _i_hr; 
        private long _bi_count; 
   
        public FusionAggTCPEvent()
        {
            _componentID = 8; // xonline.server.stringsvr;
        }
        
        public void SendLogLine(int serverID,  int i_title_id, int i_hr, long bi_count)
        {

            _i_title_id = i_title_id;
            _bi_count = bi_count;
            _i_hr = i_hr;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //LSA-FU|TitleID|hr|count
            string logLine = string.Format("LS-FU|{0}|{1}|{2}",
                                                           _i_title_id, _i_hr, _bi_count);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }
        
    /// <summary>
    /// LicenseTCPEvent
    /// </summary>
    public class LicenseTCPEvent : CleanserTCPEvent
    {
        private int _i_clienttimestamp; 
        private Guid _ui_wmid;
        private long  _bi_owner_machine_puid; 
        private long  _bi_current_machine_puid; 
        private long _bi_user_puid; 
        
    
        public LicenseTCPEvent()
        {
            _componentID = 6; // Component.xpserver;
        }
        
        public void SendLogLine(int serverID, int i_clienttimestamp, Guid ui_wmid, long bi_owner_machine_puid, long bi_current_machine_puid, long bi_user_puid)
        {

            _i_clienttimestamp = i_clienttimestamp;
            _ui_wmid = ui_wmid;
            _bi_owner_machine_puid = bi_owner_machine_puid;
            _bi_current_machine_puid = bi_current_machine_puid;
            _bi_user_puid = bi_user_puid;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //ARGOLICENSE|clientTimestamp|wmid|ownerMachinePUID|currentMachinePUID|userPUID
            string logLine = string.Format("ARGOLICENSE|{0}|{1}|{2}|{3}|{4}",
                                                           _i_clienttimestamp, _ui_wmid, _bi_owner_machine_puid, _bi_current_machine_puid, _bi_user_puid);
            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
    /// PurchaseOfferTCPEvent
    /// </summary>
    public class PurchaseOfferTCPEvent : CleanserTCPEvent
    {
        private long _bi_user_puid; 
        private long _bi_machine_puid; 
        private string _vc_ip_address; 
        private int _i_pmt_type; 
        private Guid _ui_offerinstance_id;
        private int  _i_mediatype_id; 
        private int  _i_retail_price_points; 
        private int  _i_retail_price_usd; 
        private Guid _ui_promotion_id;
        private int _i_pricing_rule_id; 
        
    
        public PurchaseOfferTCPEvent()
        {
            _componentID = 6; // Component.xpserver;
        }
        
        public void SendLogLine(int serverID,
                                                long	biuserpuid	,
                                                long	bimachinepuid	,
                                                string	vcipaddress	,
                                                int	ipmttype	,
                                                Guid	uiofferinstanceid	,
                                                int	imediatypeid	,
                                                int	iretailpricepoints	,
                                                int	iretailpriceusd	,
                                                Guid	uipromotionid	,
                                                int	ipricingruleid
        )
        {
            _bi_user_puid	=	biuserpuid	;
            _bi_machine_puid	=	bimachinepuid	;
            _vc_ip_address	=	vcipaddress	;
            _i_pmt_type	=	ipmttype	;
            _ui_offerinstance_id	=	uiofferinstanceid	;
            _i_mediatype_id	=	imediatypeid	;
            _i_retail_price_points	=	iretailpricepoints	;
            _i_retail_price_usd	=	iretailpriceusd	;
            _ui_promotion_id	=	uipromotionid	;
            _i_pricing_rule_id	=	ipricingruleid	;

            SendLogLineInternal(serverID);
        }

        protected void SendLogLineInternal(int serverID)
        {
            ConnectToCleanser(serverID, _componentID);

            //PurchaseOffers|biuserpuid|bimachinepuid|vcipaddress|ipmttype|uiofferinstanceid|imediatypeid|iretailpricepoints|iretailpriceusd|uipromotionid|ipricingruleid
            string logLine = string.Format("PurchaseOffers|{0}|{1}|'{2}'|{3}|{4}||{5}|{6}|{7}|{8}|{9}"
                                                           , _bi_user_puid, _bi_machine_puid, _vc_ip_address, _i_pmt_type, _ui_offerinstance_id, _i_mediatype_id, _i_retail_price_points
                                                           , _i_retail_price_usd,_ui_promotion_id, _i_pricing_rule_id);

            SendMessage(serverID, _componentID, logLine);

            DisconnectFromCleanser(serverID);
        }

    }

    /// <summary>
        
}
