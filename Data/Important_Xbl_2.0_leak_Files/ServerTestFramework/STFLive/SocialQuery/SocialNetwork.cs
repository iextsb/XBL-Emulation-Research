//Tools for creation of a social network.

using System.Collections;
using System.Threading;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;

using xonline.common.config;
using xonline.common.community;

namespace ServerTestFramework.LiveService.SocialQuery
{

    public class JumpInEntry {
        public uint titleID;
        public bool beaconed;

        public JumpInEntry(uint titleID, bool beaconed) {
            this.titleID = titleID;
            this.beaconed = beaconed;
        }
    }

    public class UserRecord {
        public PNUser user;
        public ArrayList jumpInList;
        const int JUMPIN_LIST_SIZE = 6;

        public UserRecord(PNUser user) {
            this.user = user;
            jumpInList = new ArrayList(JUMPIN_LIST_SIZE);
        }

        //find the index of a title in the jump in list.
        private int FindTitleIDIndex(uint titleID) {
            for (int i=0; i< jumpInList.Count; i++) {
                if (((JumpInEntry) jumpInList[i]).titleID == titleID) {
                    return i;
                }
            }
            return -1;
        }

        //Set the beacon flag.
        public void SetBeacon(uint titleID) {
            int index = FindTitleIDIndex(titleID);
            if (index != -1) {
                ((JumpInEntry) jumpInList[index]).beaconed = true;
            }
            //How is sorting of beacons done?  Is this by most recently beaconed?
        }

        public void ChangeTitle(uint titleID) {
            //implement the logic we decide here.  We should display the number of items in the
            //list, but keep the rest so if one is removed, the one further back in the list is
            //pulled back.

            //search for the titleID to see if we've played it before
            //if we have, remove it from the current spot.
            int index = FindTitleIDIndex(titleID);
            if (index != -1) {
                jumpInList.RemoveAt(index);
            }

            //now add it to the front.
            jumpInList.Insert(0, new JumpInEntry(titleID, false));
        }

        public ArrayList GetJumpInList() {
            //return here the first JUMPIN_LIST_SIZE items in the ArrayList.  If there aren't that
            //many, currently return a smaller list.  TODO:Pad that with zeroes?
            if (jumpInList.Count <= JUMPIN_LIST_SIZE) {
                return jumpInList.GetRange(0, jumpInList.Count);
            } else {
                return jumpInList.GetRange(0, JUMPIN_LIST_SIZE);
            }

        }
    }


    //a class to contain Social Networks, organized by their arguments.  This allows reuse of them.
    public class SocialNetworkHash {
        public Hashtable networkStore;

        public SocialNetworkHash() {
            networkStore = new Hashtable();
        }

        private string MakeKey(int friendSize, double edgeProbability, double loggedIn) {
            return friendSize + "_" + edgeProbability + "_" + loggedIn;
        }

        //gets a social network of this type.  If it exists, reuse.
        public SocialNetwork Get(int friendSize, double edgeProbability, double loggedIn) {
            string key = MakeKey(friendSize, edgeProbability, loggedIn);
            if (networkStore[key] == null) {
                networkStore[key] = new SocialNetwork(friendSize, edgeProbability, loggedIn);
                return (SocialNetwork) networkStore[key];
            } else {
                return (SocialNetwork) networkStore[key];
            }
        }
        //forcefully replaces a social network.
        public SocialNetwork Replace(int friendSize, double edgeProbability, double loggedIn) {
            string key = MakeKey(friendSize, edgeProbability, loggedIn);
            networkStore[key] = new SocialNetwork(friendSize, edgeProbability, loggedIn);
            return (SocialNetwork) networkStore[key];
        }
        //forcefully removes a social network, whether it exists or not.
        public void Remove(int friendSize, double edgeProbability, double loggedIn) {
            string key = MakeKey(friendSize, edgeProbability, loggedIn);
            networkStore[key] = null;
        }

    }

    public class SocialNetwork {
        public static FriendsCommon _fc;
        public int networkSize;

        public ArrayList userRecords; //PNUsers in here
        private Hashtable xuidToName;

        //create a number of conencted friends
        public SocialNetwork() {
            _fc = new FriendsCommon();
        }
        
        //Create a standard network, with random edging and random logged in/logged out status.
        //Friends are made quickly, so no subscriptions.  Consider logging everyone out and then
        //logging some in to initialize.
        public SocialNetwork(int friendSize, double edgeProbability, double loggedIn) {
            _fc = new FriendsCommon();
            RandomEx randGen = new RandomEx();
            userRecords = new ArrayList(friendSize);
            xuidToName = new Hashtable();
            //Make a friend.  For each friend, cycle through existing friends.
            //If rand < edgeProbability, then make them friends.
            for(int i=0; i<friendSize; i++) {
                Global.RO.Info("Creating new user.");
                PNUser newUser = _fc.CreateXenonUser(true);
                xuidToName[newUser.UserId] = newUser.Name;
                foreach(UserRecord record in userRecords) {
                    PNUser user = record.user;
                    if(randGen.NextDouble() < edgeProbability) {
                        Global.RO.Info("Making " + user.UserId.ToString("X") + " and " + newUser.UserId.ToString("X") + " friends.");
                        MakeFriends(user, newUser);
                    }
                }
                //TODO:if it fails all of them, we may need to do something special to make sure the
                //network is connected.
                UserRecord newRecord = new UserRecord(newUser);
                //may need to set an initial title if we log users in.
                userRecords.Add(newRecord);
            }
        }

        //returns an ArrayList of PNUsers.
        public ArrayList GetFriends(ulong xuid) {
            ArrayList ans = new ArrayList();
            FriendsList list = FriendsListUtil.GetFriendsListForXuid(xuid);
            foreach (UserData user in list.rgUsers) {
                ans.Add(GetPNUser(user.qwXUID));
            }
            return ans;
        }

        public void MakeFriends(PNUser a, PNUser[] list) {
            foreach (PNUser b in list)
            {
                FriendsListUtil.Add(a.UserId, b.UserId, a.Name, b.Name);
                FriendsListUtil.Accept(b.UserId, a.UserId);
            }
        }

        public void MakeFriends(PNUser a, PNUser b) {
            MakeFriends(a, new PNUser[] { b });
        }

        
        //expose some userRecord items to the outside
        public ulong GetXuid(int userIndex) {
            return ((UserRecord) userRecords[userIndex]).user.UserId;
        }

        public void ChangeTitle(int userIndex, uint titleID) {
            ((UserRecord) userRecords[userIndex]).ChangeTitle(titleID);
        }

        public void GetJumpInList(int userIndex) {
            ((UserRecord) userRecords[userIndex]).GetJumpInList();
        }

        public PNUser GetPNUser(ulong xuid) {
            foreach (UserRecord record in userRecords) {
                if (record.user.UserId == xuid) {
                    return record.user;
                }
            }
            return null;
        }

        public string GetNameOfXuid(ulong xuid) {
            return (string) xuidToName[xuid];
        }

        //Create a network with a hub.

        //Create a network for small scale stress purposes.  This will have a queue for logged off users and
        //logged in users.  Rely on bulkusers for creation?
    }


}
