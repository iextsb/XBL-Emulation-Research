using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.LiveService.FakeSG;
using System.Net;
using System.Net.Sockets;
using ServerTestFramework.LiveService.XConnSrv;
using xonline.common.protocol.SubNoti;
using xonline.common.config;
using xonline.common.community;

namespace ServerTestFramework.LiveService.XConnSrv
{
    public class PNConnection
    {
        public enum PNConnectionState : uint
        {
            NOT_CONNECTED = 0,
            CONNECTING = 1,
            CONNECTED = 2
        }

        private uint _userIndexFlags;
        private ulong[] _userIds;
        private ulong _xboxId;
        private bool _reconnect;
        private ConnSrvConnection _connection;
        private PNConnectionState _state;
        private readonly string _server;

        //Create 4 dictionary for 4 users.

        public List<Dictionary<ulong, DATA_OBJECT_SPECIFIER>> SubscribedUsers = new List<Dictionary<ulong, DATA_OBJECT_SPECIFIER>>(4);

        private static int s_msTimeOut = 30000;

        public static string ConfiguredServer
        {
            get
            {
                IVirtualInterfaceInfo info = Config.GetVirtualInterface(VirtualInterface.XConnSrv, Config.SiteId);
                return info.IPAddressString;
                
                //System.Net.IPEndPoint endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.XConnSrv);
                //VirtualInterfaceInfo info = (VirtualInterfaceInfo)Config.GetVirtualInterface(VirtualInterface.XConnSrv);
                //info.IPAddress = endPoint.Address;
                //return info.IPAddressString;
            }
        }

        public PNConnection() : this(ConfiguredServer, 0) { }

        public PNConnection(string server) : this(server, 0) { }

        public PNConnection(ulong xboxId) : this(ConfiguredServer, xboxId) { }

        public PNConnection(ulong xboxId, bool notificationsEnabled) : this(ConfiguredServer, xboxId, notificationsEnabled) { }

        public PNConnection(bool notificationsEnabled) : this(ConfiguredServer, 0, notificationsEnabled) { }

        public PNConnection(string server, ulong xboxId) : this(server, xboxId, true) { }

        public PNConnection(string server, ulong xboxId, bool notificationsEnabled)
        {
            _server = server;
            _connection = null;
            _xboxId = xboxId;
            _state = PNConnectionState.NOT_CONNECTED;

            EstablishConnection();

            //Add 4 dictionary for four possible users on the connection. 
            SubscribedUsers.Add(new Dictionary<ulong, DATA_OBJECT_SPECIFIER>());
            SubscribedUsers.Add(new Dictionary<ulong, DATA_OBJECT_SPECIFIER>());
            SubscribedUsers.Add(new Dictionary<ulong, DATA_OBJECT_SPECIFIER>());
            SubscribedUsers.Add(new Dictionary<ulong, DATA_OBJECT_SPECIFIER>());

            _connection.Closed += new EventHandler(OnClosed);

            if (notificationsEnabled == true)
            {
                // subscribe to notifications
                _connection.Notified += new ConnSrvConnection.NotifiedEventHandler(OnNotification);
            }

            _connection.Init(this);
        }

        public void EstablishConnection()
        {
            if (_connection != null)
            {
                // make an effort to close the old one
                try
                {
                    _connection.Close();
                    _connection = null;
                }
                catch { }
            }

            _state = PNConnectionState.CONNECTING;
            _connection = ConnSrv.Lookup(_server).CreateInstance();
        }

        public bool Connected
        {
            get
            {
                //Console.WriteLine(_state.ToString());
                if (_connection != null)
                    return this._connection.Socket.Connected;
                else
                    return false;
            }
        }

        private void SyncWaitWithTimeout(IAsyncResult result)
        {
            ConnSrvMessageAsyncResult request = result as ConnSrvMessageAsyncResult;
            if (request != null)
            {
                request.Wait(s_msTimeOut);
                if (request.TimedOut)
                {
                    throw new TimeoutException("Sync Request Timed Out");
                }
            }
        }

        public CONNECT_REPLY Connect(int[] rgUserIndices, ulong[] rgUserIds)
        {
            return Connect(rgUserIndices, rgUserIds, false);
        }

        public CONNECT_REPLY Connect(int[] rgUserIndices, ulong[] rgUserIds, bool reconnect)
        {
            _userIndexFlags = SubNotiDefs.UserIndicesToFlags(rgUserIndices);
            _userIds = rgUserIds;
            _reconnect = reconnect;
            return Connect();
        }

        public CONNECT_REPLY Connect(bool reconnect)
        {
            _reconnect = reconnect;
            return Connect();
        }

        public CONNECT_REPLY Connect()
        {
            IAsyncResult result = BeginConnect(new AsyncCallback(OnConnect));
            SyncWaitWithTimeout(result);
            CONNECT_REPLY response = result.AsyncState as CONNECT_REPLY;
            return response;
        }

        public IAsyncResult BeginConnect(int[] rgUserIndices, ulong[] rgUserIds, bool reconnect, AsyncCallback fn)
        {
            _reconnect = reconnect;
            return BeginConnect(rgUserIndices, rgUserIds, fn);
        }

        public IAsyncResult BeginConnect(int[] rgUserIndices, ulong[] rgUserIds, AsyncCallback fn)
        {
            _userIndexFlags = SubNotiDefs.UserIndicesToFlags(rgUserIndices);
            _userIds = rgUserIds;
            return BeginConnect(fn);
        }

        public IAsyncResult BeginConnect(AsyncCallback fn)
        {
            if (_xboxId != 0)
            {
                if (GlobalFakeSG.FakeSG != null)
                {
                    // Setup SG Auth if needed
                    CSGInfo slot = new CSGInfo();
                    GlobalFakeSG.FakeSG.LoadSlot(ref slot, _xboxId);

                    slot.port = (ushort)((IPEndPoint)_connection.Socket.LocalEndPoint).Port;
                    GlobalFakeSG.FakeSG.PutSlot(ref slot, ((IPEndPoint)_connection.Socket.LocalEndPoint).Address);
                }
            }

            return SendConnectMsg(fn);
        }

        private IAsyncResult SendConnectMsg(AsyncCallback fn)
        {
            byte[] message = null;
            unsafe
            {
                message = new byte[sizeof(CONNECT_MESSAGE) + sizeof(ulong) * _userIds.Length];
                fixed (byte* pMessage = &message[0])
                {
                    CONNECT_MESSAGE* pConnect = (CONNECT_MESSAGE*)pMessage;
                    pConnect->header.dwUserIndexFlags = _userIndexFlags;
                    pConnect->header.dwTotalSize = (uint)message.Length;
                    pConnect->header.dwProtocolVersion = SubNotiDefs.CURRENT_PROTOCOL_VERSION;
                    pConnect->header.dwMessageType = (int)MESSAGE_TYPES.eConnect;
                    pConnect->header.dwHeaderFlags = _reconnect ? (uint)SubNotiDefs.XONLINE_CONNSRV_CONNECT_RECONNECT : 0;
                    pConnect->wNumUsers = (ushort)_userIds.Length;

                    // Add the users' XUIDS to the message
                    ulong* pData = (ulong*)(pMessage + sizeof(CONNECT_MESSAGE));
                    for (int i = 0; i < _userIds.Length; ++i)
                    {
                        *pData = _userIds[i];
                        pData++;
                    }
                }
            }
            ConnSrvMessageSendContext hsctxt = new ConnSrvMessageSendContext(message);
            IAsyncResult asy = _connection.Send(hsctxt, fn);

            return asy;
        }

        public void OnConnect(IAsyncResult asy)
        {
            CONNECT_REPLY reply = EndConnect(asy);
            if (reply != null && reply.hr == 0)
            {
                _state = PNConnectionState.CONNECTED;
            }
            else
            {
                _state = PNConnectionState.NOT_CONNECTED;
            }
        }

        public CONNECT_REPLY EndConnect(IAsyncResult asy)
        {
            CONNECT_REPLY response = asy.AsyncState as CONNECT_REPLY;
            return response;
        }

        public void Disconnect()
        {
            _state = PNConnectionState.NOT_CONNECTED;
            if (_connection != null)
            {
                ConnSrvConnection connection = _connection;
                _connection = null;
                connection.Close();
            }
        }

        public DISCONNECT_REPLY Disconnect(uint reason, int[] userIndices)
        {
            _userIndexFlags = SubNotiDefs.UserIndicesToFlags(userIndices);
            return Disconnect(reason);
        }

        public DISCONNECT_REPLY Disconnect(uint reason)
        {
            IAsyncResult result = BeginDisconnect(reason, new AsyncCallback(OnDisconnect));
            SyncWaitWithTimeout(result);
            DISCONNECT_REPLY response = result.AsyncState as DISCONNECT_REPLY;
            return response;
        }

        public IAsyncResult BeginDisconnect(uint dwReason, AsyncCallback fn)
        {
            byte[] message = null;
            unsafe
            {
                message = new byte[sizeof(DISCONNECT_MESSAGE)];
                fixed (byte* pMessage = &message[0])
                {
                    DISCONNECT_MESSAGE* pDisconnect = (DISCONNECT_MESSAGE*)pMessage;
                    pDisconnect->header.dwUserIndexFlags = _userIndexFlags;
                    pDisconnect->header.dwTotalSize = (uint)message.Length;
                    pDisconnect->header.dwProtocolVersion = SubNotiDefs.CURRENT_PROTOCOL_VERSION;
                    pDisconnect->header.dwMessageType = (int)MESSAGE_TYPES.eDisconnect;
                    pDisconnect->header.dwHeaderFlags = 0;

                    pDisconnect->dwReason = dwReason;
                }
            }

            ConnSrvMessageSendContext hsctxt = new ConnSrvMessageSendContext(message);
            IAsyncResult asy = _connection.Send(hsctxt, fn);

            return asy;
        }

        public void OnDisconnect(IAsyncResult asy)
        {
            DISCONNECT_REPLY reply = EndDisconnect(asy);
            //TODO: Commenting it for now. We need a way to ask server to see if the connection exists or not.
            //_state = PNConnectionState.NOT_CONNECTED;
        }

        public DISCONNECT_REPLY EndDisconnect(IAsyncResult asy)
        {
            DISCONNECT_REPLY response = asy.AsyncState as DISCONNECT_REPLY;
            return response;
        }

        public SUBSCRIBE_REPLY Subscribe(DATA_OBJECT_SPECIFIER[] rgDataObjects, int[] rgUserIndices, uint headerFlags)
        {
            IAsyncResult result = BeginSubscribe(rgDataObjects, SubNotiDefs.UserIndicesToFlags(rgUserIndices), headerFlags, new AsyncCallback(OnSubscribe));
            SyncWaitWithTimeout(result);
            SUBSCRIBE_REPLY response = result.AsyncState as SUBSCRIBE_REPLY;
            return response;
        }

        public SUBSCRIBE_REPLY Subscribe(DATA_OBJECT_SPECIFIER[] rgDataObjects, int[] rgUserIndices)
        {
            IAsyncResult result = BeginSubscribe(rgDataObjects, SubNotiDefs.UserIndicesToFlags(rgUserIndices), 0, new AsyncCallback(OnSubscribe));
            SyncWaitWithTimeout(result);
            SUBSCRIBE_REPLY response = result.AsyncState as SUBSCRIBE_REPLY;
            //Get the data from header that who called subscribe.
            int[] userIndices = SubNotiDefs.UserFlagsToIndices(response.header.dwUserIndexFlags);
            if (response.hr == HResult.S_OK)
            {
                //Get the dos from response, and add it to our collection for later use.
                for (int i = 0; i < response.dwNumDataObjects; i++)
                {
                    DATA_OBJECT_SPECIFIER doSpec = new DATA_OBJECT_SPECIFIER();
                    doSpec.qwOwnerXUID = response.rgDataObjects[i].qwOwnerXUID;
                    doSpec.wDataType = response.rgDataObjects[i].wDataType;
                    doSpec.dwDataSubType = response.rgDataObjects[i].dwDataSubType;
                    doSpec.wObjectSize = response.rgDataObjects[i].wObjectSize;
                    //Add it to dictionary for that user.
                    for (int j = 0; j < userIndices.Length; j++)
                    {
                        //SubscribedUsers[userIndices[j]].Add(SubNotiDefs.GetDataKeyString(doSpec), doSpec);
                    }
                }
            }
            return response;
        }

        public SUBSCRIBE_REPLY Subscribe(DATA_OBJECT_SPECIFIER[] rgDataObjects)
        {
            return this.Subscribe(rgDataObjects, SubNotiDefs.UserFlagsToIndices(_userIndexFlags));
        }

        public IAsyncResult BeginSubscribe(DATA_OBJECT_SPECIFIER[] rgDataObjects, uint userIndexFlags, uint headerFlags, AsyncCallback fn)
        {
            byte[] message = null;
            unsafe
            {
                uint numDataObjects = (uint)rgDataObjects.Length;
                message = new byte[sizeof(SUBSCRIBE_MESSAGE) + numDataObjects * sizeof(DATA_OBJECT_SPECIFIER)];
                fixed (byte* pMessage = &message[0])
                {
                    SUBSCRIBE_MESSAGE* pSubscribe = (SUBSCRIBE_MESSAGE*)pMessage;
                    pSubscribe->header.dwUserIndexFlags = userIndexFlags;
                    pSubscribe->header.dwTotalSize = (uint)message.Length;
                    pSubscribe->header.dwProtocolVersion = SubNotiDefs.CURRENT_PROTOCOL_VERSION;
                    pSubscribe->header.dwMessageType = (int)MESSAGE_TYPES.eSubscribe;
                    pSubscribe->header.dwHeaderFlags = headerFlags;

                    pSubscribe->dwNumDataObjects = numDataObjects;
                    DATA_OBJECT_SPECIFIER* pData = (DATA_OBJECT_SPECIFIER*)(pMessage + sizeof(SUBSCRIBE_MESSAGE));
                    for (int i = 0; i < numDataObjects; i++)
                    {
                        *pData = rgDataObjects[i];
                        pData++;
                    }
                }
            }

            ConnSrvMessageSendContext hsctxt = new ConnSrvMessageSendContext(message);
            IAsyncResult asy = _connection.Send(hsctxt, fn);

            return asy;
        }

        public void OnSubscribe(IAsyncResult asy)
        {
            SUBSCRIBE_REPLY reply = EndSubscribe(asy);
        }

        public SUBSCRIBE_REPLY EndSubscribe(IAsyncResult asy)
        {
            SUBSCRIBE_REPLY response = asy.AsyncState as SUBSCRIBE_REPLY;

            Global.RO.Info("Successfully subscribed to " + response.dwNumDataObjects + " items.");

            return response;
        }

        public UNSUBSCRIBE_REPLY Unsubscribe(DATA_OBJECT_SPECIFIER[] rgDataObjects, int[] rgUserIndices)
        {
            IAsyncResult result = BeginUnsubscribe(rgDataObjects, SubNotiDefs.UserIndicesToFlags(rgUserIndices), new AsyncCallback(OnUnsubscribe));
            SyncWaitWithTimeout(result);
            UNSUBSCRIBE_REPLY response = result.AsyncState as UNSUBSCRIBE_REPLY;
            //Remove user from our collection if s_ok
            if (response.hr == HResult.S_OK)
            {
                for (int i = 0; i < rgDataObjects.Length; i++)
                {
                    for (int j = 0; j < rgUserIndices.Length; j++)
                    {
                        //SubscribedUsers[rgUserIndices[j]].Remove(SubNotiDefs.GetDataKeyString(rgDataObjects[i]));
                    }
                }
            }
            return response;
        }

        public UNSUBSCRIBE_REPLY Unsubscribe(DATA_OBJECT_SPECIFIER[] rgDataObjects)
        {
            return this.Unsubscribe(rgDataObjects, SubNotiDefs.UserFlagsToIndices(_userIndexFlags));
        }

        public IAsyncResult BeginUnsubscribe(DATA_OBJECT_SPECIFIER[] rgDataObjects, uint userIndexFlags, AsyncCallback fn)
        {
            byte[] message = null;
            unsafe
            {
                uint numDataObjects = (uint)rgDataObjects.Length;
                message = new byte[sizeof(UNSUBSCRIBE_MESSAGE) + numDataObjects * sizeof(DATA_OBJECT_SPECIFIER)];
                fixed (byte* pMessage = &message[0])
                {
                    UNSUBSCRIBE_MESSAGE* pUnsubscribe = (UNSUBSCRIBE_MESSAGE*)pMessage;
                    pUnsubscribe->header.dwUserIndexFlags = userIndexFlags;
                    pUnsubscribe->header.dwTotalSize = (uint)message.Length;
                    pUnsubscribe->header.dwProtocolVersion = SubNotiDefs.CURRENT_PROTOCOL_VERSION;
                    pUnsubscribe->header.dwMessageType = (int)MESSAGE_TYPES.eUnsubscribe;
                    pUnsubscribe->header.dwHeaderFlags = 0;

                    pUnsubscribe->dwNumDataObjects = numDataObjects;
                    DATA_OBJECT_SPECIFIER* pData = (DATA_OBJECT_SPECIFIER*)(pMessage + sizeof(UNSUBSCRIBE_MESSAGE));
                    for (int i = 0; i < numDataObjects; i++)
                    {
                        *pData = rgDataObjects[i];
                        pData++;
                    }
                }
            }

            ConnSrvMessageSendContext hsctxt = new ConnSrvMessageSendContext(message);
            IAsyncResult asy = _connection.Send(hsctxt, fn);

            return asy;
        }

        public void OnUnsubscribe(IAsyncResult asy)
        {
            UNSUBSCRIBE_REPLY reply = EndUnsubscribe(asy);
        }

        public UNSUBSCRIBE_REPLY EndUnsubscribe(IAsyncResult asy)
        {
            UNSUBSCRIBE_REPLY response = asy.AsyncState as UNSUBSCRIBE_REPLY;
            return response;
        }

        public QUERY_REPLY Query(DATA_OBJECT_SPECIFIER[] rgDataObjects)
        {
            IAsyncResult result = BeginQuery(rgDataObjects, new AsyncCallback(OnQuery));
            SyncWaitWithTimeout(result);
            QUERY_REPLY response = result.AsyncState as QUERY_REPLY;
            return response;
        }

        public IAsyncResult BeginQuery(DATA_OBJECT_SPECIFIER[] rgDataObjects, AsyncCallback fn)
        {
            byte[] message = null;
            unsafe
            {
                uint numDataObjects = (uint)rgDataObjects.Length;
                message = new byte[sizeof(QUERY_MESSAGE) + numDataObjects * sizeof(DATA_OBJECT_SPECIFIER)];
                fixed (byte* pMessage = &message[0])
                {
                    QUERY_MESSAGE* pQuery = (QUERY_MESSAGE*)pMessage;
                    pQuery->header.dwUserIndexFlags = _userIndexFlags;
                    pQuery->header.dwTotalSize = (uint)message.Length;
                    pQuery->header.dwProtocolVersion = SubNotiDefs.CURRENT_PROTOCOL_VERSION;
                    pQuery->header.dwMessageType = (int)MESSAGE_TYPES.eQuery;
                    pQuery->header.dwHeaderFlags = 0;

                    pQuery->dwNumDataObjects = numDataObjects;
                    DATA_OBJECT_SPECIFIER* pData = (DATA_OBJECT_SPECIFIER*)(pMessage + sizeof(QUERY_MESSAGE));
                    for (int i = 0; i < numDataObjects; i++)
                    {
                        *pData = rgDataObjects[i];
                        pData++;
                    }
                }
            }

            ConnSrvMessageSendContext hsctxt = new ConnSrvMessageSendContext(message);
            IAsyncResult asy = _connection.Send(hsctxt, fn);

            return asy;
        }

        public void OnQuery(IAsyncResult asy)
        {
            EndQuery(asy);
        }

        public QUERY_REPLY EndQuery(IAsyncResult asy)
        {
            QUERY_REPLY response = asy.AsyncState as QUERY_REPLY;
            return response;
        }

        /// <summary>
        /// Used to publish the given data w/ corresponding DATA_OBJECT_SPECIFIER to Acceleration
        /// </summary>
        /// <param name="rgDataObjects">Array of DATA_OBJECT_SPECIFIERs directly corresponding to the same index in the rgData array</param>
        /// <param name="rgData">Array of byte[] holding data for each item to publish</param>
        /// <returns></returns>
        public PUBLISH_REPLY Publish(DATA_OBJECT_SPECIFIER[] rgDataObjects, byte[][] rgData)
        {
            if (rgDataObjects.Length != rgData.Length || rgDataObjects.Length == 0)
                return null;

            IAsyncResult result = BeginPublish(rgDataObjects, rgData, new AsyncCallback(OnPublish));
            SyncWaitWithTimeout(result);
            PUBLISH_REPLY response = result.AsyncState as PUBLISH_REPLY;
            return response;
        }

        public IAsyncResult BeginPublish(DATA_OBJECT_SPECIFIER[] rgDataObjects, byte[][] rgData, AsyncCallback fn)
        {
            byte[] message = null;
            unsafe
            {
                int numDataObjects = rgDataObjects.Length;
                byte[][] rgBlobs = new byte[numDataObjects][];
                int totalSize = sizeof(PUBLISH_MESSAGE);

                // Lets build each of the inner blobs
                for (int doSpec = 0; doSpec < numDataObjects; ++doSpec)
                {
                    byte[] blob = new byte[sizeof(BASE_DATA_HEADER) + rgData[doSpec].Length];
                    
                    // Set up the header
                    fixed (byte* pBlob = &blob[0])
                    {
                        BASE_DATA_HEADER* pHeader = (BASE_DATA_HEADER*)pBlob;
                        pHeader->doSpec = rgDataObjects[doSpec];
                        pHeader->dwHeaderFlags = 0;
                    }

                    // Copy in the data
                    System.Buffer.BlockCopy(rgData[doSpec], 0, blob, sizeof(BASE_DATA_HEADER), rgData[doSpec].Length);

                    totalSize += blob.Length;
                    rgBlobs[doSpec] = blob;
                }

                // Create the epic publish blob
                message = new byte[totalSize];

                // Set up the header
                fixed (byte* pMessage = &message[0])
                {
                    PUBLISH_MESSAGE* pPublish = (PUBLISH_MESSAGE*)pMessage;
                    pPublish->header.dwUserIndexFlags = _userIndexFlags;
                    pPublish->header.dwTotalSize = (uint)message.Length;
                    pPublish->header.dwProtocolVersion = SubNotiDefs.CURRENT_PROTOCOL_VERSION;
                    pPublish->header.dwMessageType = (int)MESSAGE_TYPES.ePublish;
                    pPublish->header.dwHeaderFlags = 0;
                    pPublish->dwNumDataObjects = (uint)numDataObjects;
                }

                // Now copy in all the baby blobs
                int blobOffset = sizeof(PUBLISH_MESSAGE);
                for (int blob = 0; blob < numDataObjects; ++blob)
                {
                    System.Buffer.BlockCopy(rgBlobs[blob], 0, message, blobOffset, rgBlobs[blob].Length);
                    blobOffset += rgBlobs[blob].Length;
                }
            }

            ConnSrvMessageSendContext hsctxt = new ConnSrvMessageSendContext(message);
            IAsyncResult asy = _connection.Send(hsctxt, fn);

            return asy;
        }

        public void OnPublish(IAsyncResult asy)
        {
            EndPublish(asy);
        }

        public PUBLISH_REPLY EndPublish(IAsyncResult asy)
        {
            PUBLISH_REPLY response = asy.AsyncState as PUBLISH_REPLY;
            return response;
        }

        public event ConnSrvConnection.NotifiedEventHandler Notified;
 
        private List<DATA_NOTIFICATION> NotificationRecd = new List<DATA_NOTIFICATION>();

        public List<DATA_NOTIFICATION> NotificationsReceived
        {
            get
            {
                return NotificationRecd;
            }
        }

        private void OnNotification(object oSender, ConnSrvConnection.NotifiedEventArgs args)
        {
            if (oSender != _connection)
            {
                // not the connection we care about.  
                ConnSrvConnection connection = oSender as ConnSrvConnection;
                if (connection != null)
                {
                    // best chance to kill it
                    try
                    {
                        connection.Close();
                    }
                    catch{}
                }
                return;
            }

            // echo the notification to any subscribers
            DATA_NOTIFICATION dn = (DATA_NOTIFICATION)args.In;
            this.NotificationRecd.Add(dn);

            Global.RO.Warn("Notification Received!");
            Global.RO.Warn("  Owner: " + dn.rgDataObjects[0].qwOwnerXUID.ToString("X"));
            Global.RO.Warn("  DataType: " + dn.rgDataObjects[0].wDataType);
            Global.RO.Warn("  ObjectSize: " + dn.rgDataObjects[0].wObjectSize);
            

            if (Notified != null)
            {
                Notified(oSender, args);
            }
        }

        public void ClearNotificationRecievedList()
        {
            this.NotificationRecd.Clear();
        }

        public bool VerifyIndividualNotificationReceived(DATA_OBJECT_SPECIFIER doSpec, uint userIndex, int waitSeconds)
        {
            /*
             * poll for some amount of time.
             * in a loop
             * check the queue if there is anything in there.
             * dequeue it and verify against datakeystring
            */

            int sleepTime = 1000;//mili seconds
            int loopctr = sleepTime * waitSeconds;
            for (int i = 0; i <= loopctr; i+=100)
            {
                foreach (DATA_NOTIFICATION d in this.NotificationRecd)
                {
                    if (d.dwNumDataObjects != 0)
                    {
                        foreach (SUBSCRIPTION_DATA s in d.rgDataObjects)
                        {
                            if (s.qwOwnerXUID == doSpec.qwOwnerXUID &&
                                s.wDataType == doSpec.wDataType &&
                                s.wObjectSize == doSpec.wObjectSize &&
                                (d.header.dwUserIndexFlags & (1 << (int)userIndex)) == (1 << (int)userIndex))
                            {
                                return true;
                            }
                        }
                    }
                }
                System.Threading.Thread.Sleep(100);
            }
            Global.RO.Warn("Notification not found for key: " + CacheUtil.GetDataKeyString(doSpec));
            return false;
        }

        public bool VerifyNotificationsReceived(DATA_OBJECT_SPECIFIER[] doSpecs, uint userIndex, int waitSeconds)
        {
            foreach (DATA_OBJECT_SPECIFIER dos in doSpecs)
            {
                if (! this.VerifyIndividualNotificationReceived(dos, userIndex, waitSeconds))
                    return false;
            }

            return true;
        }

        public bool VerifyNotificationSize(DATA_OBJECT_SPECIFIER doSpec, uint userIndex)
        {
            foreach (DATA_NOTIFICATION d in this.NotificationRecd)
            {
                if (d.dwNumDataObjects != 0)
                {
                    foreach (SUBSCRIPTION_DATA s in d.rgDataObjects)
                    {
                        if (s.qwOwnerXUID == doSpec.qwOwnerXUID && s.wDataType == doSpec.wDataType)
                        {
                            if (s.wObjectSize == doSpec.wObjectSize)
                                return true;
                            else
                                return false;
                        }
                    }
                }
            }
            return false;
        }

        public bool VerifyNotificationPrivacy(int expectedPrivacy)
        {
            if (expectedPrivacy == CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_EVERYONE)
                expectedPrivacy = CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_EVERYONE | CacheUtil.XONLINE_CACHE_DATA_FLAG_SHARE_FRIENDS;

            foreach (DATA_NOTIFICATION d in this.NotificationRecd)
            {
                if (d.dwNumDataObjects != 0)
                {
                    foreach (SUBSCRIPTION_DATA s in d.rgDataObjects)
                    {
                        if ((s.dwHeaderFlags & expectedPrivacy) != expectedPrivacy)
                        {
                            if (s.data.Length == 0) continue; //offline notification doesn't matter. it is always share everyone.
                            Global.RO.Warn("Notification privacy mismatch. Actual: " + s.dwHeaderFlags + " != Expected: " + expectedPrivacy);
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        public uint GetTotalNotificationsLength()
        {
            return GetTotalNotificationsLength(false);
        }

        public uint GetTotalNotificationsLength(bool filterOffline)
        {
            uint count = 0;
            foreach (DATA_NOTIFICATION d in this.NotificationRecd)
            {
                foreach (SUBSCRIPTION_DATA s in d.rgDataObjects)
                {
                    if (s.data.Length == 0 & filterOffline)
                        continue;
                    if ((s.wDataType == (ushort)DATA_TYPES.eBasicPresence) || (s.wDataType == (ushort)DATA_TYPES.eRichPresenceString))
                        count++;
                }
            }
            return count;
        }

        public SUBSCRIPTION_DATA GetNotification(DATA_OBJECT_SPECIFIER doSpec, bool filterOffline)
        {
            SUBSCRIPTION_DATA result = null;
            foreach (DATA_NOTIFICATION d in this.NotificationRecd)
            {
                if (d.dwNumDataObjects != 0)
                {
                    foreach (SUBSCRIPTION_DATA s in d.rgDataObjects)
                    {
                        if (s.qwOwnerXUID == doSpec.qwOwnerXUID && s.wDataType == doSpec.wDataType)
                        {
                            if (s.wObjectSize == doSpec.wObjectSize)
                            {
                                result = s;
                                break;
                            }
                        }
                    }
                }
            }

            if (result != null && filterOffline && result.data.Length == 0) //offline notif has data length of 0
                result = null;

            return result;
        }
        public SUBSCRIPTION_DATA GetNotification(DATA_OBJECT_SPECIFIER doSpec)
        {
            return GetNotification(doSpec, false);
        }

        public void OnClosed(object oSender, EventArgs o)
        {
            if (oSender != _connection)
            {
                // don't care
                return;
            }
            Global.RO.Debug("Connection closed. Good bye.");
            this._state = PNConnectionState.NOT_CONNECTED;
        }

        public IPAddress ClientIPAddr {
            get
            {
                IPEndPoint ipe = (IPEndPoint)_connection.Socket.LocalEndPoint;
                return ipe.Address;
            }
        }

        public int ClientIPPort
        {
            get
            {
                IPEndPoint ipe = (IPEndPoint)_connection.Socket.LocalEndPoint;
                return ipe.Port;
            }
        }

        public PNConnectionState State
        {
            get
            {
                return _state;
            }
        }
    }
}
