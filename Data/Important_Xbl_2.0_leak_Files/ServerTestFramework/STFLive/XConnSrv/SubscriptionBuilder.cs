using System;
using System.Collections.Generic;
using System.Threading;
using System.Reflection;
using ServerTestFramework.LiveService.GI;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.UserAccount;
using xonline.common.diagnostics;
using xonline.common.protocol.SubNoti;
using xonline.common.community;

namespace ServerTestFramework.LiveService.XConnSrv
{
    /// <summary>
    /// This class is used to create correct DATA_OBJECT_SPECIFIERS used for subscriptions with XConnSrv
    /// </summary>
    public class SubscriptionBuilder
    {
        #region GET DATA OBJECT SPECIFIERS

        /// <summary>
        /// Creates a single DATA_OBJECT_SPECIFIER for the given User ID of the given DATA_TYPE to be used for subscriptions
        /// </summary>
        public static DATA_OBJECT_SPECIFIER GetDataObjectSpecifierForSingleUser(DATA_TYPES type, ulong userId)
        {
            DATA_OBJECT_SPECIFIER dos = new DATA_OBJECT_SPECIFIER();
            dos.dwDataSubType = 0;
            dos.qwOwnerXUID = userId;
            dos.wDataType = (ushort)type;
            dos.wObjectSize = 0;

            UserListData userListData = new UserListData(DATA_TYPES.eFriendsList);
            userListData.rgUsers = new UserData[100];
            for (int iUser = 0; iUser < userListData.rgUsers.Length; iUser++)
            {
                userListData.rgUsers[iUser] = new UserData();
            }

            BasicPresence basicPres = new BasicPresence();
            
            RichPresenceData richPres = new RichPresenceData();
            richPres.sRichPresence = new string(' ', 128);

            unsafe
            {
                switch (type)
                {
                    case DATA_TYPES.eFriendsList:
                        {
                            dos.wObjectSize = (ushort)userListData.Size(); // Size for 100 friend

                            break;
                        }
                    case DATA_TYPES.eBasicPresence:
                        {
                            dos.wObjectSize = (ushort)basicPres.Size();

                            break;
                        }
                    case DATA_TYPES.eExtendedPresence:
                        {
                            dos.wObjectSize = (ushort)sizeof(BASE_DATA_HEADER); // TODO

                            break;
                        }
                    case DATA_TYPES.eRichPresenceString:
                        {
                            dos.wObjectSize = (ushort)richPres.Size(); // 256 is the maximum length of Rich Presence string

                            break;
                        }
                    case DATA_TYPES.eBasicProfile:
                        {
                            dos.wObjectSize = (ushort)sizeof(BASE_DATA_HEADER); // TODO

                            break;
                        }
                    case DATA_TYPES.eExtendedProfile:
                        {
                            dos.wObjectSize = (ushort)sizeof(BASE_DATA_HEADER); // TODO

                            break;
                        }
                    case DATA_TYPES.eAvatar:
                        {
                            dos.wObjectSize = (ushort)(sizeof(BASE_DATA_HEADER) + 1000); // TODO
                            dos.dwDataSubType = 4294838225; // Avatar Editor Title Id: FFFE 07D1

                            break;
                        }
                    case DATA_TYPES.ePartyInfo:
                        {
                            dos.wObjectSize = (ushort)sizeof(BASE_DATA_HEADER); // TODO

                            break;
                        }
                }
            }

            return dos;
        }

        /// <summary>
        /// Creates a single DATA_OBJECT_SPECIFIER for the given PNUser of the given DATA_TYPE to be used for subscriptions
        /// </summary>
        public static DATA_OBJECT_SPECIFIER GetDataObjectSpecifierForSingleUser(DATA_TYPES type, PNUser user)
        {
            return GetDataObjectSpecifierForSingleUser(type, user.UserId);
        }

        /// <summary>
        /// Creates a DATA_OBJECT_SPECIFIER array for the given User IDs of the given DATA_TYPE to be used for subscriptions
        /// </summary>
        public static DATA_OBJECT_SPECIFIER[] GetDataObjectSpecifierArrayForUsers(DATA_TYPES type, ulong[] userIds)
        {
            DATA_OBJECT_SPECIFIER[] result = new DATA_OBJECT_SPECIFIER[userIds.Length];
            int i = 0;

            foreach (ulong userId in userIds)
            {
                result[i++] = GetDataObjectSpecifierForSingleUser(type, userId);
            }

            return result;
        }

        /// <summary>
        /// Creates a DATA_OBJECT_SPECIFIER array for the given PNUsers of the given DATA_TYPE to be used for subscriptions
        /// </summary>
        public static DATA_OBJECT_SPECIFIER[] GetDataObjectSpecifierArrayForUsers(DATA_TYPES type, PNUser[] users)
        {
            DATA_OBJECT_SPECIFIER[] result = new DATA_OBJECT_SPECIFIER[users.Length];
            int i = 0;

            foreach (PNUser user in users)
            {
                result[i++] = GetDataObjectSpecifierForSingleUser(type, user);
            }

            return result;
        }

        #endregion // GET DATA OBJECT SPECIFIERS

        #region SUBSCRIBE

        /// <summary>
        /// Subscribe to a user for a given type
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, DATA_TYPES type, ulong user)
        {
            return Subscribe(connection, type, new ulong[] { user });
        }

        /// <summary>
        /// Subscribe to a user for a given type on the given indicies
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, int[] userIndicies, DATA_TYPES type, ulong user)
        {
            return Subscribe(connection, userIndicies, type, new ulong[] { user });
        }

        /// <summary>
        /// Subscribe to a user for a given type on the given indicies with the given header flags
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, int[] userIndicies, uint headerFlags, DATA_TYPES type, ulong user)
        {
            return Subscribe(connection, userIndicies, headerFlags, type, new ulong[] { user });
        }

        /// <summary>
        /// Subscribe to users for the given type
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, DATA_TYPES type, ulong[] users)
        {
            return connection.Subscribe(GetDataObjectSpecifierArrayForUsers(type, users));
        }

        /// <summary>
        /// Subscribe to users for the given type on the given indicies
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, int[] userIndicies, DATA_TYPES type, ulong[] users)
        {
            return connection.Subscribe(GetDataObjectSpecifierArrayForUsers(type, users), userIndicies);
        }

        /// <summary>
        /// Subscribe to users for the given type on the given indicies wit hthe given header flags
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, int[] userIndicies, uint headerFlags, DATA_TYPES type, ulong[] users)
        {
            return connection.Subscribe(GetDataObjectSpecifierArrayForUsers(type, users), userIndicies, headerFlags);
        }

        /// <summary>
        /// Subscribe to a user for a given type
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, DATA_TYPES type, PNUser user)
        {
            return Subscribe(connection, type, new PNUser[] { user });
        }

        /// <summary>
        /// Subscribe to a user for a given type on the given indicies
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, int[] userIndicies, DATA_TYPES type, PNUser user)
        {
            return Subscribe(connection, userIndicies, type, new PNUser[] { user });
        }

        /// <summary>
        /// Subscribe to a user for a given type on the given indicies with the given header flags
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, int[] userIndicies, uint headerFlags, DATA_TYPES type, PNUser user)
        {
            return Subscribe(connection, userIndicies, headerFlags, type, new PNUser[] { user });
        }

        /// <summary>
        /// Subscribe to users for the given type
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, DATA_TYPES type, PNUser[] users)
        {
            return connection.Subscribe(GetDataObjectSpecifierArrayForUsers(type, users));
        }

        /// <summary>
        /// Subscribe to users for the given type on the given indicies
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, int[] userIndicies, DATA_TYPES type, PNUser[] users)
        {
            return connection.Subscribe(GetDataObjectSpecifierArrayForUsers(type, users), userIndicies);
        }

        /// <summary>
        /// Subscribe to users for the given type on the given indicies wit hthe given header flags
        /// </summary>
        public static SUBSCRIBE_REPLY Subscribe(PNConnection connection, int[] userIndicies, uint headerFlags, DATA_TYPES type, PNUser[] users)
        {
            return connection.Subscribe(GetDataObjectSpecifierArrayForUsers(type, users), userIndicies, headerFlags);
        }

        /// <summary>
        /// Basic SUBSCRIBE_REPLY verification verificiation verifying number of objects returned
        /// </summary>
        public bool ValidateSubscribeReply(PNConnection connection, SUBSCRIBE_REPLY subscribeReply, DATA_TYPES type, PNUser[] users)
        {
            DATA_OBJECT_SPECIFIER[] subscriptions = GetDataObjectSpecifierArrayForUsers(type, users);

            Assert.IsTrue(subscribeReply.dwNumDataObjects == subscriptions.Length, "NumObjects in reply (" + subscribeReply.dwNumDataObjects +
                ") does not match number of objects in request (" + subscriptions.Length + ")");
            Assert.IsTrue(subscribeReply.rgDataObjects.Length == subscriptions.Length, "Number of objects in reply (" + subscribeReply.rgDataObjects.Length +
                ") does not match the number of objects in request (" + subscriptions.Length + ")");

            for (int j = 0; j < subscriptions.Length; j++)
            {
                bool bFound = false;
                foreach (SUBSCRIPTION_DATA sd in subscribeReply.rgDataObjects)
                {
                    if (sd.qwOwnerXUID == subscriptions[j].qwOwnerXUID && sd.wDataType == subscriptions[j].wDataType)
                    {
                        Assert.IsTrue(subscribeReply.rgDataObjects[j].wDataType == subscriptions[j].wDataType, "Data Type in reply (" + subscribeReply.rgDataObjects[j].wDataType +
                            ") does not match the data type in request (" + subscriptions[j].wDataType + ")");

                        bFound = true;
                        break;
                    }
                }

                Assert.IsTrue(bFound, "Owner XUID was not found in the SUBSCRIBE_REPLY");
            }

            return true;
        }

        #endregion // SUBSCRIBE
    }
}