using System;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Matchmaking
{

    public enum SessionType {
        Social,
        Ranked
    };

    /// <summary>
    /// MatchSessionMgr keeps track of all sessions created by Create and Split.
    /// It can then check the expected delay in time for a session ID to be deleted and
    /// verify the session no longer exists after that inverval has elapsed.
    /// </summary>
    public class MatchSessionMgr
    {
        /// <summary>
        /// Makes the code in this class a little more legible, otherwise adds nothing new to the conversation
        /// </summary>
        private class SessionIdList : Queue<long> { }

        /// <summary>
        /// Stores all registered sessions' IDs bucketed by Title ID
        /// </summary>
        private Dictionary<uint, SessionIdList> sessionIdsByTitleId = new Dictionary<uint, SessionIdList>();

        /// <summary>
        /// Returns the total number of sessions registered with the session manager
        /// </summary>
        public int RegisteredSessionsCount
        {
            get
            {
                lock (this)
                {
                    int count = 0;
                    foreach (SessionIdList sessionIdList in sessionIdsByTitleId.Values)
                    {
                        count += sessionIdList.Count;
                    }
                    return count;
                }
            }
        }

        /// <summary>
        /// RegisterSession stores the title and session IDs of a newly created/split session in order to 
        /// confirm the session's subsequent deferred deletion
        /// </summary>
        /// <param name="titleId">The title ID; used to get the expected delete delay seconds for this session ID</param>
        /// <param name="sessionId">The newly created or split session ID</param>
        public void RegisterSession(uint titleId, long sessionId)
        {
            lock (this)
            {
                if (!sessionIdsByTitleId.ContainsKey(titleId))
                {
                    sessionIdsByTitleId[titleId] = new SessionIdList();
                }
                sessionIdsByTitleId[titleId].Enqueue(sessionId);
            }
        }

        private void SortTitleInfoListByDelay(List<MatchTitle> matchTitles)
        {
            if (matchTitles == null)
            {
                throw new UnexpectedTestResultException("SortTitleInfoListByDelay: matchTitles cannot be null");
            }
            matchTitles.Sort(
                // Reflexivity, anti-symmetry, and transivity all in one convenient method
                delegate(MatchTitle x, MatchTitle y)
                {
                    if (x.DeleteDelaySeconds == y.DeleteDelaySeconds)
                    {
                        return 0;
                    }
                    else if (x.DeleteDelaySeconds < y.DeleteDelaySeconds)
                    {
                        return -1;
                    }
                    else
                    {
                        return 1;
                    }
                }
                );
        }

        /// <summary>
        /// Verifies all sessions registered via RegisterSession() get cleaned up.
        /// </summary>
        /// <returns>true: all sessions were cleaned up; false: a session existed after it should have been deleted</returns>
        public bool VerifyAllSessionsDeleted()
        {
            lock (this)
            {
                int slept = 0;
                List<MatchTitle> matchTitles = MatchTitleMgr.GetMatchTitlesByIds(sessionIdsByTitleId.Keys);
                SortTitleInfoListByDelay(matchTitles);
                foreach (MatchTitle matchTitle in matchTitles)
                {
                    if (matchTitle.DeleteDelaySeconds - slept > 0)
                    {
                        System.Threading.Thread.Sleep((matchTitle.DeleteDelaySeconds - slept) * 1000);
                        slept += matchTitle.DeleteDelaySeconds;
                    }

                    // Force a DeadXbox msg through the server to enable server session clean-up code
                    XRLDeadXBox deadXboxReq = new XRLDeadXBox((uint)matchTitle.TitleId);
                    deadXboxReq.sgaddr = new SGADDR();
                    if (!deadXboxReq.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd)))
                    {
                        throw new Exception("DeadXBox failed with XErr == " + deadXboxReq.XErr);
                    }

                    SessionIdList sessionIds = sessionIdsByTitleId[(uint)matchTitle.TitleId];
                    System.Diagnostics.Debug.Assert(sessionIds.Count != 0, "It should be impossible to register a title w/o sessions");
                    for (int i = 0; i < sessionIds.Count; i++)
                    {
                        long sessionId = sessionIds.Dequeue();
                        if (MatchUtil.VerifySessionExists(matchTitle.DbList.Split(';'), (uint)matchTitle.TitleId, sessionId))
                        {
                            // Session should NOT exist at this point in time
                            return false;
                        }
                    }
                }
            }
            return true;
        }
    }


    //Class to represent SessionIDs.  They are transmitted down the wire in byte[], but are most
    //useful for debugging in long.  
    public class SessionID
    {
        private long _sessionID;

        public SessionID(byte[] sessionID)
        {
            _sessionID = sessionIDConvert(sessionID);
        }

        public SessionID(long sessionID)
        {
            _sessionID = sessionID;
        }

        // convert byte[8] to long; integer is little endian on the wire:
        // 01020304 on the wire is actually interpreted as int=0x04030201 internally
        // little endian locally
        public static long sessionIDConvert(byte[] sessID)
        {
            long lSessID = 0;
            for (int i = 7; i >= 0; i--)
            {
                lSessID <<= 8;
                lSessID += sessID[i];
            }
            return lSessID;
        }

        private static byte[] sessionIDConvert(long lSessID)
        {
            byte[] sessID = new byte[8];
            for (int i = 0; i < 8; i++)
            {
                sessID[i] = (byte)(lSessID & 0xFF);
                lSessID >>= 8;
            }
            return sessID;
        }

        public static explicit operator byte[](SessionID sessionID)
        {
            return sessionIDConvert(sessionID._sessionID);
        }

        public static implicit operator long(SessionID sessionID)
        {
            return sessionID._sessionID;
        }

        public override string ToString()
        {
            return "0x" + ((long)this).ToString("X");
        }
    }


    //A class to represent all match sessions.  Handles creation, update, and deletion.  Something
    //of a wrapper for createUpdate(which is itself a wrapper.  This one's smaller though.)
    public class MatchSession {
        //this single MatchSessionMgr entity keeps track of all sessions created.  On Creates, sessions are registered with
        //the manager.  The manager can then query the DB for each created session to ensure it was
        //deleted properly.
        public static MatchSessionMgr MatchSessionMgr = new MatchSessionMgr();

        private bool created;
        private bool skipCleanup = false; //if this is set, don't bother deleting the session on
                                          //deconstruction
        private bool allowUpdateAtAllTimes = false;  //if this is set, allow updates even on
                                                     //non-created or deleted sessions.  (useful in
                                                     //concurrency cases where you delete and then update)
        private bool requestsNeedMultiplayerPrivilege = false; //if this is set, the split and
                                                               //search will also have the
                                                               //multiplayer privilege given in the
                                                               //SGInfo.  Without it the
                                                               //search/split would not find the
                                                               //session.  Create/update stores this
                                                               //privilege so it's unnecessary.

        private XRL2CreateUpdateSession createUpdateReq;
        private uint titleID = Constants.XENON_TITLE; //the usual default

        private string initialServer;  //this holds either the whole session, or the breadcrumb of the
        //session, if the session has moved.
        private string sandwichServer; //when null, should correspond to a non-breadcrumbed session.
        //Otherwise holds the location of the sandwich.


        private InterfaceBucket initialBucket;  //this holds the bucket on which the session was
                                                //created.  The bucketID will never change, although
                                                //migrations may modify the actual bucket and will
                                                //require this to be synced.
        private InterfaceBucket sandwichBucket; //This holds the bucket which the session's type and
                                                //mode should point to.  For round-robined servers
                                                //the actual DBs must be searched to find which RRID
                                                //it happened to be on.


        //PERFORMANCE OPTIONS
        private static bool perfOverride = false;  //if set, this prevents debug output, and prevents
        //verification calls to the database.  This prepares
        //MatchSession to be used in a stress
        //environment.  Note that much of the bookkeeping
        //is disabled if this flag is true, and outside
        //verify calls will fail.  TODO:Bring the verify
        //calls out of MatchUtilities and in here!

        private static bool debugOutput = false; //if set, this will print some debug output to the
                                                 //STF Console while sessions are created, split,
                                                 //updated, etc.

        private static bool enableLogging = true;  //determines whether all created sessions should
        //have all their calls logged.
        private ArrayList sessionLog;  //a log of all calls related to this session.

        public class LogEntry {
            public string name;
            public WireData sentXRL;  //this is optional data.  Be careful to clone re-used XRLs.
            //store the responses too?
            public LogEntry(string name, WireData sentXRL) {
                this.name = DateTime.Now + name;
                this.sentXRL = sentXRL;
            }
        }

        //////////////////////////////
        ////////  ACCESSORS  /////////
        //////////////////////////////
        public SessionID GetSessionID() {
            return new SessionID(GetBaseSession().SessionID); //on this line, SessionID is a
                                                              //variable name.  Above, it's a return
                                                              //type.  Sorry.
        }

        public long GetSessionMode() {
            const int INVALID_VALUE = -1;
            XRLXeAttribParam gameMode = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_MODE, 
                                                             new XRLXeIntValue(INVALID_VALUE));
            GetAttrib(gameMode);
            long returnedVal = ((XRLXeIntValue) (gameMode.aValue)).intValue;
            if (returnedVal != INVALID_VALUE) {
                return returnedVal;
            } else throw new ArgumentException("Error!  Retrieving the game mode attribute failed!");
        }
        
        public uint TitleID {
            get {
                return titleID;
            }
            set { 
                if (created) {
                    Global.RO.Warn("Cannot change titleID after this session has been created!");
                } else {
                    this.titleID = value;
                    createUpdateReq.baseCreateUpdate.baseSession.dwTitleID = value;
                }
            }
        }

        //shortcut for outside to set what platform(Xenon, XBox1, etc.) created this session
        public void SetClientType(CSGInfo.ClientType creatorType) {
            createUpdateReq.SetClientType(creatorType);  //set the info in the request.
            createUpdateReq.Slot.SetClientType(creatorType);  //set the info in FakeSG.
        }
        //shortcut to retriving the HostAddress
        public XRLxnaddr HostAddress { 
            get {
                return GetBaseSession().HostAddress;
            }
        }

        //internal shortcut for getting at the baseSession.
        private XRLBaseSession GetBaseSession() {
            return createUpdateReq.baseCreateUpdate.baseSession;
        }

        //if we delete the session in the DB by other means, let the MatchSession know so it doesn't
        //try to delete it.
        public void SkipCleanup() {
            skipCleanup = true;
            //tell the match session mgr?
        }

        public void AllowUpdateAtAllTimes() {
            allowUpdateAtAllTimes = true;
        }

        //if there's an Xerr returned in the CreateUpdate request, return it here.
        public string GetErrorMsg() {
            return MatchUtil.ErrMsgFromXRLPayload("Error from create request:", createUpdateReq);
        }

        public string GetServer() { 
            if (perfOverride) Global.RO.Warn("Warning!  Server variable is not accurate, as perfOverride flag prevents updates!");
            return initialServer;
        }
        public string GetSandwichServer() { 
            if (perfOverride) Global.RO.Warn("Warning!  Sandwich server variable is not accurate, as perfOverride flag prevents updates!");
            return sandwichServer;
        }

        public InterfaceBucket GetBucket() { return initialBucket; }
        public InterfaceBucket GetSandwichBucket() { return sandwichBucket; }



        /////////////////////////////////
        ////////  CONSTRUCTORS  /////////
        /////////////////////////////////

        //we default to non-delayed creation
        public MatchSession() : this(true) {

        }

        //Standard constructor.
        public MatchSession(bool createNow) {
            created = false;
            createUpdateReq = new XRL2CreateUpdateSession();
            if (createNow) {
                Create();
            }
            sessionLog = new ArrayList();            
            if (enableLogging) sessionLog.Add(new LogEntry("Create:Normal", null));
        }
        
        //Create using a search result(such as a SplitSession response).  This session has already 
        //been created for us, so we just need to set up an XRL2CreateUpdateSession to hold all
        //the appropriate info.  Note that this does *not* actually create the session.  
        //However, we need to make sure the session acts like it was created.
        public MatchSession(uint titleID, XRL2SingleSearchResult existingSession)
        {
            //remove the many nulls that pad out the attrib list.
            XRLXeAttribParam [] filteredAttribs = 
                MatchUtil.FilterOutAttribs(existingSession.Attribs, Constants.X_ATTRIBUTE_DATATYPE_NULL);

            //constructor handles the attribs
            createUpdateReq = new XRL2CreateUpdateSession(filteredAttribs);

            //fill in everything else
            this.titleID = titleID;
            GetBaseSession().dwTitleID = titleID;
            GetBaseSession().SessionID = existingSession.SessionID;  //shallow copy ok, dropping search result
//            SessionInfo.KeyExchangeKey = existingSession.KeyExchangeKey;  //dropping exchange key.
            GetBaseSession().HostAddress = existingSession.HostAddress;
            GetBaseSession().dwPublicOpen = existingSession.dwPublicOpen;
            GetBaseSession().dwPrivateOpen = existingSession.dwPrivateOpen;
            GetBaseSession().dwPublicFilled = existingSession.dwPublicFilled;
            GetBaseSession().dwPrivateFilled = existingSession.dwPrivateFilled;

            DoPostCreatePaperwork();
            if (enableLogging) sessionLog.Add(new LogEntry("Create:From Existing Session", existingSession));
        }

        //Create a MatchSession if someone's gone to the trouble of making the entire
        //createUpdateRequest for us.
        public MatchSession(uint titleID, XRL2CreateUpdateSession createUpdateReq, XRLSessionInfo sessionInfo) {
            this.createUpdateReq = createUpdateReq;
            Array.Copy(sessionInfo.SessionID, 
                       createUpdateReq.baseCreateUpdate.baseSession.SessionID,8);
            this.TitleID = titleID;
            DoPostCreatePaperwork();
            if (enableLogging) sessionLog.Add(new LogEntry("Create:From Existing CreateUpdate request.", null));
        }

        //let's make sure we clean up after ourselves.  This only is called when
        //garbage collection occurs, so don't rely on this for test cleanup.  It
        //will guarantee that when STF ends the sessions will be cleared, however.

        //EDIT:This has always proven to be more trouble than it's worth.  Forget the cleanup.
        ~MatchSession() {
            if (created && !skipCleanup) {
//                Delete();  
            }
        }

        //Tell the create to be run with the cross platform multiplayer privilege in the SGInfo.  This can only be done
        //*before* the create is called.
        public void SetCrossPlatformPrivilege() {
            if (created) {
                Global.RO.Warn("Warning!  Attempt to set cross platform privilege after the session is created!" +
                               "  This can only be done before creation.  Ignoring.");
                return;
            }
            createUpdateReq.ManualPopulateSlot();
            createUpdateReq.Slot.SetPrivilege(XOn.XPRIVILEGE_CROSS_PLATFORM_MULTIPLAYER);
            requestsNeedMultiplayerPrivilege = true;
        }

        //CREATION METHODS
        //when a session has been created, certain changes need to be done...
        //1)Save the initial game mode for breadcrumb purposes.
        //2)Set the sessionID in the saved XRL request so that subsequent executes will act as updates.
        public bool Create() {
            //call this *only* when creating
            if (created) {
                Global.RO.Warn("Warning!  Attempt to create an already-created session!");
                return false;
            }
            if (!ExecuteCreateXRL()) {
                Global.RO.Error("Create session failed with error code:" + ErrMsgFromXRLPayload("", createUpdateReq));
                Global.RO.Error("No exception thrown--check event viewer for more details");
                return false;
            }
            DoPostCreatePaperwork();
            return true;
        }

        //a shortcut for creating sessions with a certain game type.  Added for backwards
        //compatibility with existing commands and code.
        public bool Create(SessionType sessionType) {
            if (sessionType == SessionType.Ranked) {
                this.UpdateAttrib(new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_TYPE,
                                                       new XRLXeIntValue(Constants.X_ATTRIBUTE_GAME_TYPE_RANKED)),
                                  false);
            } else if (sessionType == SessionType.Social) {
                this.UpdateAttrib(new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_TYPE,
                                                       new XRLXeIntValue(Constants.X_ATTRIBUTE_GAME_TYPE_STANDARD)),
                                  false);
            } else {Global.RO.Warn("Attempt to set create session with invalid game type!");}
            return Create();
        }

        private bool ExecuteCreateXRL() {
            XRLSessionInfo sessionInfo;
            bool success = createUpdateReq.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd), 
                                                   out sessionInfo);
            //save the sesionID in the baseCreateUpdate.  Future executes will now perform updates.
            if (success) {
                Array.Copy(sessionInfo.SessionID, 
                           createUpdateReq.baseCreateUpdate.baseSession.SessionID,8);
                PrintDebugOutput("Creating session with ID " + this.GetSessionID());
            }
            return success;
        }

        //do the note-keeping that modifies internal variables so we know this is a created session.
        private void DoPostCreatePaperwork() {
            created = true;
            MatchSessionMgr.RegisterSession(titleID, GetSessionID());
            RecordInitialServerLocation();
            if (enableLogging) sessionLog = new ArrayList();
        }

        //This simplified method is called during creations(Create, Split), to record where the
        //session is created.
        private void RecordInitialServerLocation() {
            if (perfOverride) return;   //if perf override, we do nothing here.  Verifies will fail.

            //if migrating record vc_next_server.  Otherwise, vc_server.  Set sandwich server to
            //null--nobody is created with a sandwich.
            this.initialBucket = MatchUtil.FindInterfaceBucketForSession(this, true);
            this.sandwichBucket = initialBucket;

            //if migration date is in past...take nextServer.  Note that most of the time,
            //nextServer will be the same as Server
            initialServer = MatchUtil.SelectServerFromBucket(initialBucket);
            sandwichServer = initialServer;  //we always start with one session.
            PrintDebugOutput("Recording location of sessionID " + GetSessionID() + " as on server " + initialServer);
        }

        //This method handles all Updates, and will store the location of the session.  It will also
        //handle locate and store the location of both pieces of breadcrumbed sessions.
        public void UpdateServerLocation() {
            if (perfOverride) return;   //if perf override, we do nothing here.  Verifies will fail.

            //find the buckets.
            this.initialBucket = MatchUtil.FindInterfaceBucketForSession(this, true);
            this.sandwichBucket = MatchUtil.FindInterfaceBucketForSession(this, false);

            //Convert these to servers
            string newServer = MatchUtil.SelectServerFromBucket(initialBucket);
            string newSandwichServer = MatchUtil.SelectServerFromBucket(sandwichBucket);
            if (initialServer != newServer) {
                PrintDebugOutput("Moving session " + this.GetSessionID() + " from " + initialServer + " to " + newServer);//DEBUG
            }

            //mention the sandwich if the sandwich is different
            if ((sandwichServer != newSandwichServer) && (newSandwichServer != newServer)) { 
                PrintDebugOutput("Moving sandwich of session " + this.GetSessionID() + " from " + sandwichServer + " to " + newSandwichServer);//DEBUG
            }

            if (newServer.Equals("")) {
                throw new Exception("Invalid server found when attempting to update server location!");
            }
            initialServer = newServer;

            if (newSandwichServer.Equals("")) {
                throw new Exception("Invalid server found when attempting to update sandwich server location!");                
            }
            sandwichServer = newSandwichServer;

            if (enableLogging) sessionLog.Add(new LogEntry("[Internal]UpdateServerLocation:buckets old vs. new:\n" +
                                                           initialBucket + ", " + sandwichBucket + "\n" +
                                                           "initialServer old vs. new:" + "\n" + 
                                                           initialServer + ", " + newServer + "\n" +
                                                           "  currentSserver old vs. new:" + "\n" +
                                                           sandwichServer + ", " + newSandwichServer + "\n", null));

        }
        
        //UPDATE METHODS
        public bool Update() {
            if (!allowUpdateAtAllTimes) {
                if (!created) {
                    Global.RO.Warn("Warning!  Attempt to update a session that is not created!");
                    return false;
                }
            }
            if (!ExecuteUpdateXRL()) {
                Global.RO.Error("Update Session failed!  HR result below--Check event viewer for more details.");
                Global.RO.Error(GetErrorMsg());
                return false;
            }
            UpdateServerLocation();
            if (enableLogging) sessionLog.Add(new LogEntry("Update:Updating server session to match data.", null));
            return true;
        }

        //Run the same XRL, but expecting no response.  This is required for updates.
        private bool ExecuteUpdateXRL() {
            return createUpdateReq.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd));
        }
        

        //default to adding attribs as they are made.  Note that this method requires the attrib to *not*
        //be present.
        public bool AddAttrib(XRLXeAttribParam newParam) {
            return AddAttrib(newParam, true);
        }

        public bool AddAttrib(XRLXeAttribParam newParam, bool addNow) {
            createUpdateReq.AddAttrib(newParam);
            if (addNow) {
                if (!Update()) {
                    Global.RO.Error("Error adding an attribute to this session!  Check event viewer for more details.");
                    return false;
                }
            }
            if (enableLogging) sessionLog.Add(new LogEntry("Update:Adding attribute " + newParam.ToString(), null));
            return true;
        }

        public bool AddAttribs(XRLXeAttribParam[] newParams, bool addNow) {
            createUpdateReq.AddAttribs(newParams);
            if (addNow) {
                if (!Update()) {
                    Global.RO.Error("Error adding attributes to this session!  Check event viewer for more details.");
                    return false;
                }
            }
            string paramText = "";
            for (int i=0; i<newParams.Length; i++) {
                paramText = paramText + newParams[i].ToString() + "|";
            }
            if (enableLogging) sessionLog.Add(new LogEntry("Update:Adding attributes:" + paramText , null));
            return true;            
        }

        //default to updating attribs as they are made.  Note that this method requires the attrib to be present.
        public bool UpdateAttrib(XRLXeAttribParam newParam) {
            return UpdateAttrib(newParam, true);
        }

        public bool UpdateAttrib(XRLXeAttribParam newParam, bool updateNow) {
            createUpdateReq.UpdateAttrib(newParam);
            if (updateNow) {
                if (!Update()) {
                    Global.RO.Error("Error updating an attribute to this session!  Check event viewer for more details.");
                    return false;
                }
            }
            if (enableLogging) sessionLog.Add(new LogEntry("Update:Updating attribute " + newParam.ToString(), null));
            return true;
        }

        //Fill the passed in attribute's value with the corresponding value of the attribute for this session.
        //Leaves the value unchanged if there is no attribute here.
        //Eessentially forwards the call to the contained class.
        public void GetAttrib(XRLXeAttribParam attribToFill) {
            createUpdateReq.RetrieveCurrentValue(attribToFill);
        }

        
        //Create a new session with identical characteristics of the old one, but a new host.
        //Default host to a 360.
        public MatchSession Split(bool changeHost)
        {
            return Split(changeHost, CSGInfo.ClientType.Xenon);
        }

        //Create a new session with identical characteristics of the old one, but a new host.
        //Returns a session that, by the split call, is already-created.
        public MatchSession Split(bool changeHost, CSGInfo.ClientType clientType)
        {
            XRLSplitSession splitReq = CreateSplitSessionRequest(changeHost, clientType);
            if (requestsNeedMultiplayerPrivilege) {
                splitReq.Slot.SetPrivilege(XOn.XPRIVILEGE_CROSS_PLATFORM_MULTIPLAYER);
            }
            MatchSession newSession = ExecuteSplitAndReturnNewSession(splitReq);
            return newSession;
        }

        //Create a split request to be executed on this session.
        private XRLSplitSession CreateSplitSessionRequest(bool changeHost, CSGInfo.ClientType clientType) {
            XRLxnaddr newHostAddr = GetBaseSession().HostAddress;
            if (changeHost)
            {
                newHostAddr = MatchUtil.CreateRandomXNADDR();
                //TODO: Update attributes GAMER_PUID and HOST_NAME
            }
            //note the attribs(and potentially address) are shallow copied.  This doesn't matter,
            //because we eventually forget the request, and use the response to generate the new
            //MatchSession.  The response carries all the attributes of the existing session.
            XRLSplitSession splitReq = new XRLSplitSession((byte []) GetSessionID(), titleID, newHostAddr,
                                                           createUpdateReq.baseCreateUpdate.Attribs);
            splitReq.Slot.SetClientType(clientType);
            return splitReq;
        }

        //Execute a split request and return the new MatchSession.
        private MatchSession ExecuteSplitAndReturnNewSession(XRLSplitSession splitReq) {
            XRL2SingleSearchResult splitResp;
            PrintDebugOutput("Attempting to split off of session ID " + GetSessionID().ToString() + " for title ID " +
                             splitReq.dwTitleID.ToString("X"));
            if (!splitReq.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd), out splitResp))
            {
                throw new Exception(ErrMsgFromXRLPayload("SplitSession failed", splitReq));
            }
            MatchSession newSession = new MatchSession(titleID, splitResp);
            PrintDebugOutput("Split has created a new session with ID " + newSession.GetSessionID().ToString() + " for title ID " + 
                             newSession.titleID.ToString("X"));
            if (enableLogging) sessionLog.Add(new LogEntry("Split:oldSessID " + GetSessionID().ToString() + 
                                                           ", newSessID:" + newSession.GetSessionID().ToString(), splitReq));
            return newSession;
        }

        public void Join(int publicJoins, int privateJoins) {
            uint currentPublicOpen = (uint) GetBaseSession().dwPublicOpen;
            uint newPublicOpen = (uint) (currentPublicOpen - publicJoins);
            if (newPublicOpen < 0) {
                Global.RO.Warn("Warning!  Attempt to join more players than this session has available(public slots)!");
            }

            uint currentPrivateOpen = (uint) GetBaseSession().dwPrivateOpen;
            uint newPrivateOpen = (uint) (currentPrivateOpen - privateJoins);
            if (newPrivateOpen < 0) {
                Global.RO.Warn("Warning!  Attempt to join more players than this session has abailable(private slots)!");
            }

            //warn, but in case a negative test case wants this, allow.
            GetBaseSession().dwPublicOpen = newPublicOpen;
            GetBaseSession().dwPrivateOpen = newPrivateOpen;
            GetBaseSession().dwPublicFilled = (uint) (GetBaseSession().dwPublicFilled + publicJoins);
            GetBaseSession().dwPrivateFilled = (uint) (GetBaseSession().dwPrivateFilled + privateJoins);
            if (enableLogging) sessionLog.Add(new LogEntry("Update:Joining public:" + publicJoins + " private:" + privateJoins, null));
            Update();
        }
        
        //These methods will open/close the session forcefully.  Note that this doesn't take into
        //account the number of joins, so use only if you don't care about joining users.
        public bool IsClosed() {
            return (GetBaseSession().dwPublicOpen == 0);
        }

        //close the session by setting the public open slots to 0.
        public void ForceClose(bool closeNow) {
            GetBaseSession().dwPublicOpen = 0;
            if (closeNow) {
                Update();
            }
        }

        //open the session by setting the public open slots to 8.
        public void ForceOpen(bool openNow) {
            GetBaseSession().dwPublicOpen = 8;
            if (openNow) {
                Update();
            }
        }


        //create a search designed to target this one session.  Basically, generate a search and
        //throw all of this session's attributes into it.  This *only* works for Xenon sessions, as
        //it forces a typecast on the base attribs.
        public XRL2SearchSession CreateSearchSession(uint spIndex) {
            //clone the attributes, and place them in the child class.
            XRLXeAttribParam [] searchAttribs = GetAttribs();
            //this copies only pointers--we rely on XRL2SearchSession to make a deep copy of these attributes.
            XRL2SearchSession ans = new XRL2SearchSession(searchAttribs, spIndex);
            ans.baseSearchSession.dwTitleID = TitleID;
            if (requestsNeedMultiplayerPrivilege) {
                ans.Slot.SetPrivilege(XOn.XPRIVILEGE_CROSS_PLATFORM_MULTIPLAYER);
            }
            return ans;
        }

        //return a list of pointers to the attribs.  DO NOT MODIFY THE DATA.  These are references to
        //the data, and changing it will bring the session out of sync with the database.
        public XRLXeAttribParam [] GetAttribs() {
            XRLXeAttribParam [] attribs= new XRLXeAttribParam[createUpdateReq.baseCreateUpdate.Attribs.Length];
            for(int i=0; i<createUpdateReq.baseCreateUpdate.Attribs.Length; i++) {
                attribs[i] = (XRLXeAttribParam) createUpdateReq.baseCreateUpdate.Attribs[i];
            }
            return attribs;
        }

        //get the numeric value of the attrib in the attribID.  Returns -1 if not found, throws
        //exception if the attrib is not numeric.
        public double GetNumericValueOfAttrib(uint attribID) {
            XRLXeAttribParam [] attribs = this.GetAttribs();
            for (int i=0; i< attribs.Length; i++) {
                if (attribs[i].attribParamID == attribID) {
                    return attribs[i].aValue.GetNumericValue();
                }
            }
            return -1;
        }
        
        //call down to the wrapped class.  Verify what's in the request vs. what came back from the
        //search.Note that the search must be the standard SearchByID query, because the existing 
        //verify code is very stringent about the size of the response.
        public bool Verify(XRL2SearchResults searchResults) {
            if (!created) {
                Global.RO.Warn("Warning!  Attempt to verify session that has not been created!");
                return false;
            }
            return createUpdateReq.Verify(searchResults, this.IsRanked());
        }
        
        //timeout is how many milliseconds to wait for the server to succesfully finish the operation
        public bool Delete(int timeout) {
            PrintDebugOutput("Deleting session " + GetSessionID());
            if (!created) {
                Global.RO.Warn("Attempt to delete a session that was not created yet!");
                return false;
            } else {
                bool deleteSuccess = MatchUtil.DeleteSession((byte[]) GetSessionID(), titleID, timeout);
                if (deleteSuccess) {
                    created = false;
                }
                if (enableLogging) sessionLog.Add(new LogEntry("Delete: successful?:" + deleteSuccess, null));
                return deleteSuccess;
            }
        }

        public bool Delete()
        {
            return Delete(FDTransaction.sReceiveTimeOut);
        }

        //the signal we get if someone turns off their xbox unexpectedly
        public void DeadXbox() {
            XRLDeadXBox req = new XRLDeadXBox(titleID);
            req.sgaddr.ReadBytes(createUpdateReq.baseCreateUpdate.baseSession.HostAddress.abOnline);
            if (!req.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd))) {
                throw new Exception(ErrMsgFromXRLPayload("DeadXBox failed", req));
            }
            PrintDebugOutput("DeadXboxed session ID " + GetSessionID().ToString() + " for title ID " + titleID.ToString("X"));

            if (enableLogging) sessionLog.Add(new LogEntry("DeadXbox", null));
            this.created = false;  //don't forget, we shouldn't exist anymore.
        }

        //kill every session that hooks up to this SG.  This could be a lot.
        public bool DeadSG() {
            XRLDeadXBox req = new XRLDeadXBox(titleID);
            req.sgaddr.ReadBytes(createUpdateReq.baseCreateUpdate.baseSession.HostAddress.abOnline);
            req.sgaddr.dwSpiSg = 0;  //set these values to 0
            req.sgaddr.qwXboxID = 0; //so that the FD knows it's a DeadSG call.
            if (!req.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xmatchfd))) {
                throw new Exception(ErrMsgFromXRLPayload("DeadSG failed", req));
            }
            PrintDebugOutput("DeadSGed session ID " + GetSessionID().ToString() + " for title ID " + titleID.ToString("X"));

            if (enableLogging) sessionLog.Add(new LogEntry("DeadSG", null));
            this.created = false;  //don't forget, we shouldn't exist anymore.
            return true;
        }


        /////////////////////////////////
        //////////   UTILITY   //////////
        /////////////////////////////////

        //helpful messages.  Move this to MatchUtil?
        private static string ErrMsgFromXRLPayload(string prepend, XRLPayload xrlPayload) {
            return (prepend + " [HTTP Status: " + xrlPayload.xAct.httpStatus +
                    ", XErr: " + Global.XErrToString(xrlPayload.XErr) + "]");
        }

        //simple predicate.  True if ranked, false otherwise.
        public bool IsRanked() {
            const long INVALID_VALUE = -1;
            XRLXeAttribParam rankedAttrib = new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_TYPE,
                                                                 new XRLXeIntValue(INVALID_VALUE));
            GetAttrib(rankedAttrib); //fill rankedAttrib
                                     //with the value.
            if (((XRLXeIntValue) rankedAttrib.aValue).intValue == INVALID_VALUE) {
                throw new ArgumentException("Error!  IsRanked retrieved a bad value, or failed to retrieve one at all!");
            }
            if (((XRLXeIntValue) rankedAttrib.aValue).intValue == Constants.X_ATTRIBUTE_GAME_TYPE_RANKED) {
                return true;
            } else return false;
        }

        //true if the session's mode moves it to a different server.
        public bool IsBreadcrumbed() {
            return initialBucket.Bucket != sandwichBucket.Bucket;
        }

        public string GetSessionInfo() {
            return "Game Type(ranked or standard):" + MatchUtil.GetBits(GetSessionID(), 8, 9) + "\n" +
                "Game Mode(CTF, etc.)):" + MatchUtil.GetBits(GetSessionID(), 10, 15) +  "\n" +
                "Server Type(xbl, system link):" + MatchUtil.GetBits(GetSessionID(), 4, 7) +  "\n" +
                "Round RobinID:" + MatchUtil.GetBits(GetSessionID(), 0, 3);
        }

        //return info on this session by enumerating all of its attributes.
        public string EnumerateAttribs() {
            string ans = "";
            foreach (XRLXeAttribParam attrib in createUpdateReq.baseCreateUpdate.Attribs) {
                ans += attrib.attribParamID.ToString("X") + ":" + attrib.aValue.ToString() + " \n ";
            }
            return ans;
        }

        //potentially create a log class to wrap the arraylist up?
        public string PrintLog() {
            string ans = "";
            foreach (LogEntry entry in sessionLog) {
                ans = ans + entry.name + "\n";
            }
            return ans;
        }

        private void PrintDebugOutput(string str) {
            if (debugOutput) Global.RO.Debug(str);
        }
        
    }
}
