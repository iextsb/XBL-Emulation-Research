// 
// RequestTracker.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Active Auth Module
// Xbox Online Service
//
// ActiveAuth RequestTracker class to aid in anti-dos implementation. 
//
// Author: kgoodier 9/2007
//

using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web;
using System.Diagnostics;

using xonline.common.service;
using xonline.common.mgmt;
using xonline.common.utilities2;

// "a reference to a volatile field will not be treated as volatile"
#pragma warning disable 420

namespace xonline.server.activeauth.module
{

// -----------------------------------------------------------------------------------
// RequestTracker class, for tracking requests
// -----------------------------------------------------------------------------------
internal class RequestTracker
{

    internal RequestTracker(
        string trackingThreshold,
        string throttlingThreshold,
        string blockingThreshold,
        int maxRecordsToTrack,
        int banTimeInSeconds)
    {
        MaxRecordsToTrack = maxRecordsToTrack;
        BanTimeInSeconds  = banTimeInSeconds;

        // Important to do reverse order, high to low. This is to ensure we have good 
        // settings and the built-in checks all pass. Also don't use the safety-wrapped 
        // accessors as the parameters, as high/low can be twiddled around. Seems like we 
        // could find a way to make this less fragile...

        SetBlockingThreshold(blockingThreshold);
        SetThrottlingThreshold(throttlingThreshold);
        SetTrackingThreshold(trackingThreshold);

    }

    // -------------------------------------------------------------------------------
    // SetBlockingThreshold - helper
    // -------------------------------------------------------------------------------
    internal void SetBlockingThreshold(string threshold)
    {
        int high, low;
        GetThresholdSettingValues(threshold, out high, out low);
            
        if (low < ThrottlingThresholdOff)
            throw new ArgumentException("BlockingThresholdOff cannot be less than ThrottlingThresholdOff");
        if (high < ThrottlingThresholdOn)
            throw new ArgumentException("BlockingThresholdOn cannot be less than ThrottlingThresholdOn");

        _BlockingThresholdOn  = high;
        _BlockingThresholdOff = low;
            
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].BlockingThresholdOn.RawValue  = high;
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].BlockingThresholdOff.RawValue = low;
    }

    // -------------------------------------------------------------------------------
    // SetThrottlingThreshold - helper
    // -------------------------------------------------------------------------------
    internal void SetThrottlingThreshold(string threshold)
    {
        int high, low;
        GetThresholdSettingValues(threshold, out high, out low);
            
        if (low > BlockingThresholdOff || low < TrackingThresholdOff)
            throw new ArgumentException("ThrottlingThresholdOff cannot be greater than BlockingThresholdOff or less than TrackingThresholdOff");
        if (high > BlockingThresholdOn || high < TrackingThresholdOn)
            throw new ArgumentException("ThrottlingThresholdOn cannot be greater than BlockingThresholdOn or less than TrackingThresholdOn");

        _ThrottlingThresholdOn  = high;
        _ThrottlingThresholdOff = low;
            
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].ThrottlingThresholdOn.RawValue  = high;
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].ThrottlingThresholdOff.RawValue = low;
    }

    // -------------------------------------------------------------------------------
    // SetTrackingTreshold - helper
    // -------------------------------------------------------------------------------
    internal void SetTrackingThreshold(string threshold)
    {
        int high, low;
        GetThresholdSettingValues(threshold, out high, out low);
        
        if (low > ThrottlingThresholdOff)
            throw new ArgumentException("TrackingThresholdOff cannot be greater than ThrottlingThresholdOff");
        if (high > ThrottlingThresholdOn)
            throw new ArgumentException("TrackingThresholdOn cannot be greater than ThrottlingThresholdOn");

        _TrackingThresholdOn  = high;
        _TrackingThresholdOff = low;
            
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].TrackingThresholdOn.RawValue  = high;
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].TrackingThresholdOff.RawValue = low;
    }


    // -------------------------------------------------------------------------------
    // Return value when looking up a client. Informs caller what action should be taken.
    // -------------------------------------------------------------------------------
    internal enum ClientState
    {
        Ok,             // client is good
        LimitExceeded,  // limit has just been exceeded (throttled or blocked)
        TempBanned,     // client already exceeded limit and is temporarily banned
    };
    
    // -------------------------------------------------------------------------------
    // TrackerState - current state of the ReqestTracker
    // -------------------------------------------------------------------------------
    internal enum TrackerState
    {
        Off,
        Tracking,
        Throttling,
        Blocking
    };


    // -------------------------------------------------------------------------------
    // Increment - Global Perf counter management.
    // -------------------------------------------------------------------------------
    internal void Increment()
    {
        //
        // First thing: increment global count and change current state.
        // 
        int globalRequestsInProgress = Interlocked.Increment(ref _GlobalRequestsInProgress);
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].ActiveRequests.RawValue = _GlobalRequestsInProgress;
    }

    // -------------------------------------------------------------------------------
    // HandleRequest - called for each request by a client. Returns the state of the client.  
    // -------------------------------------------------------------------------------
    internal ClientState HandleRequest(string ipAddressString)
    {
        int globalRequestsInProgress = _GlobalRequestsInProgress;

        UpdateState(globalRequestsInProgress);

        if (_State == TrackerState.Off)
        {
            return ClientState.Ok;
        }

        //
        // Lookup ip address
        //
        IPAddress ipAddress = IPAddress.Parse(ipAddressString);
        IPAddress ipBase;
        IpRecord  ipUserRecord;
        bool      fFoundIpRecord; 

#if true
        fFoundIpRecord = ActiveAuthModule.IpRanges.Lookup(ipAddress, out ipBase, out ipUserRecord);
#else
        // @@@ dvt only!! This will include IP+PORT instead of just IP in the key.
        string strPort = HttpContext.Current.Request.ServerVariables.Get("REMOTE_PORT");
        ushort srcPort = (ushort)IPAddress.HostToNetworkOrder((short)Convert.ToUInt16(strPort));
        long dvtIp = ByteOrder.IpAddressToUInt32(ipAddress) + (srcPort);
        ipBase = new IPAddress(dvtIp & 0xFFFFFFFF);
        ipUserRecord = new IpRecord();
        fFoundIpRecord = false;
#endif

        
        //
        // Get client record, update request count
        //
        ClientRecord clientRec = GetClientRecordAndIncrement(ipBase);
        if (clientRec == null)
        {
            Trace.Error("RequestTracker.Increment: tracking dictionary is unexpectedly null.");
            return ClientState.Ok;
        }

        //
        // Ok. Expensive stuff is out of the way. We're going to store the state in a 
        // local var and work with it from here on out.
        //
        TrackerState currentState = _State;
        
        //
        // Get client throttle limit. The AverageRequestsPerActiveClient relies on an 
        // accurate client count, which only happens after GetClientRecordAndIncrement() 
        // is called.
        //
        int clientThrottleLimit;
        if (!fFoundIpRecord)
        {
            // Failed to find override for client. Use fancy threshold instead of the 
            // provided default value.
            clientThrottleLimit = AverageRequestsPerActiveClient;
            Debug.Assert(clientThrottleLimit > 0);
        }
        else
        {
            Trace.Low("IpRanges: {0} mapped to {1}, count {2}", 
                      ipAddress, ipBase, ipUserRecord);
            clientThrottleLimit = ipUserRecord.ThrottleLimit;
        }

        if (clientThrottleLimit >= ThrottlingThresholdOn)
        {
            Trace.High("RequestTracking: clientThrottleLimit {0} is higher than ThrottlingThresholdOn {1}, adjusting for client {2}",
                       clientThrottleLimit, ThrottlingThresholdOn, ipBase);
            clientThrottleLimit = ThrottlingThresholdOn - 1;
        }
  
        
        //
        // Begin the enforcement.
        //

        // If client exceeded the throttling limit and is temporarily banned, meaning she 
        // recently exceeded some limit, then we want to drop the request. We don't want 
        // to log an event to reduce spam. It doesn't matter what state we're in now 
        // (tracking, throttling, or blocking).
        ulong secondsSinceLastInfraction = (ulong)((DateTime.UtcNow - clientRec.LastInfractionTime).TotalSeconds);
        if (secondsSinceLastInfraction < (ulong)BanTimeInSeconds &&
            clientRec.Count > clientThrottleLimit)
        {
            // No event.
            Trace.High("RequestTracker: TempBanned for {0}({1}), count {2}, global {3}, infraction {4}",
                       ipAddress, ipBase, clientRec.Count, globalRequestsInProgress, secondsSinceLastInfraction);

            return ClientState.TempBanned;
        }

        // Nothing more to do if we're only tracking, already did it
        if (currentState == TrackerState.Tracking)
        {
            Trace.Low("RequestTracker: Ok [track only] for {0}({1}), count {2} (limit {3}), global {4}",
                      ipAddress, ipBase, clientRec.Count, clientThrottleLimit, globalRequestsInProgress);

            return ClientState.Ok;
        }

        // Brand new infringement if one of the following:
        // 1. We're blocking everything
        // 2. We're throttling and client exceeded her allowed count
        if (currentState == TrackerState.Blocking ||
            (currentState == TrackerState.Throttling && clientRec.Count > clientThrottleLimit))
        {
            clientRec.LastInfractionTime = DateTime.UtcNow;

            Trace.High("RequestTracker: LimitExceeded for {0}({1}), count {2} (limit {3}), global {4}",
                       ipAddress, ipBase, clientRec.Count, clientThrottleLimit, globalRequestsInProgress);

          Xom.NtEvent(XEvent.Id.AAM_ANTIDOS_LIMIT_EXCEEDED, 
                    "The client at ip address {0}({1}) has been temporarily banned.\r\n" +
                    "Tracking state: {2}.\r\n" +
                    "Request threshold: {3}.\r\n" +
                    "Client requests in progress: {4}.\r\n" +
                    "Global requests in progress: {5}.\r\n" +
                    "Ban time: {6} seconds.", 
                    ipAddress,
                    ipBase,
                    currentState,
                    clientThrottleLimit,
                    clientRec.Count,
                    globalRequestsInProgress,
                    BanTimeInSeconds);

            return ClientState.LimitExceeded;
        }

        Trace.Low("RequestTracker: Ok for {0}({1}), count {2}, global {3}, state {4}",
                  ipAddress, ipBase, clientRec.Count, globalRequestsInProgress, currentState);

        return ClientState.Ok;

    }

    // -------------------------------------------------------------------------------
    // Decrement - called at the end of every request. clientRec may be null, which could 
    // happen if Increment never looked up the client record.  This ok, and we should 
    // handle it.  
    //
    // We will always decrement the global count, though.
    // -------------------------------------------------------------------------------
    internal void Decrement(ClientRecord clientRec)
    {
        // We originally incremented the requests, then the clients. Let's undo that in 
        // reverse order.

        if (clientRec != null)
        {
            Debug.Assert(clientRec.Count > 0);
            Debug.Assert(!clientRec.IsReusable);
           
            // We care about 1 -> 0 transitions
            int newCount = Interlocked.Decrement(ref clientRec.Count);
            if (newCount == 0)
            {
                Interlocked.Decrement(ref _GlobalActiveClients);
                ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].ActiveClients.RawValue = _GlobalActiveClients;
            }
        }

        // Now the request...
        Interlocked.Decrement(ref _GlobalRequestsInProgress);
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].ActiveRequests.RawValue = _GlobalRequestsInProgress;
        
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].AverageRequestsPerActiveClient.RawValue = AverageRequestsPerActiveClient;
    }
    
    // -------------------------------------------------------------------------------
    // GetReportAllClients - returns a list of all clients being tracked. Watch out.
    // -------------------------------------------------------------------------------
    internal string GetReportAllClients()
    {
        // Get local copy of dictionary (for thread safety)
        LimitedSizeDictionary<IPAddress, ClientRecord> clientDict = _ClientDictionary;
        if (clientDict == null)
        {
            return "Tracking is currently turned off.";
        }

        return clientDict.ToString();
    }


    public override string ToString()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendFormat("RequestTracker:\r\n");
        sb.AppendFormat("  TrackingThresholdOff   : {0}\r\n", TrackingThresholdOff);
        sb.AppendFormat("  TrackingThresholdOn    : {0}\r\n", TrackingThresholdOn);
        sb.AppendFormat("  ThrottlingThresholdOff : {0}\r\n", ThrottlingThresholdOff);
        sb.AppendFormat("  ThrottlingThresholdOn  : {0}\r\n", ThrottlingThresholdOn);
        sb.AppendFormat("  BlockingThresholdOff   : {0}\r\n", BlockingThresholdOff);
        sb.AppendFormat("  BlockingThresholdOn    : {0}\r\n", BlockingThresholdOn);
        sb.AppendFormat("  MaxRecordsToTrack      : {0}\r\n", MaxRecordsToTrack);
        sb.AppendFormat("  BanTimeInSeconds       : {0}\r\n", BanTimeInSeconds);
        sb.AppendFormat("  CurrentState           : {0}\r\n", CurrentState);
        return sb.ToString();
    }


    // 
    // Begin private members
    //
    
    // -------------------------------------------------------------------------------
    // GetThresholdValues - parses the config string "<on threshold>, <off threshold>". It 
    // does so smartly.
    // -------------------------------------------------------------------------------
    private static void GetThresholdSettingValues(string threshold, out int high, out int low)
    {
        string[] tokens = threshold.Split(new char[] { ',', ';' });
        if (tokens.Length == 0 || tokens.Length > 2)
        {
            throw new ArgumentException("Parameter should be in the format \"<high>, <low>\"", "threshold");
        }

        if (tokens.Length == 1)
        {
            high = int.Parse(tokens[0]);
            low = high;
        }
        else
        {
            high = int.Parse(tokens[0]);
            low  = int.Parse(tokens[1]);
            if (high < low)
            {
                int t = high;
                high = low;
                low = t;
            }
        }
    }



    // -------------------------------------------------------------------------------
    // GetClientRecordAndIncrement - wrapper for retrieving a ClientRecord from the 
    // dictionary
    // -------------------------------------------------------------------------------
    private ClientRecord GetClientRecordAndIncrement(IPAddress ipKey)
    {
        // Get local copy of dictionary (for thread safety)
        LimitedSizeDictionary<IPAddress, ClientRecord> clientDict = _ClientDictionary;
        if (clientDict == null)
        {
            return null;
        }

        // Get client record. The dictionary isn't thread safe, so we have to protect 
        // access to the Get() call with a lock. We also want to increment clientRec.Count 
        // before releasing the lock, so that the record doesn't end up getting 
        // repurposed. 
        //
        // Don't hold this lock any longer than necessary, though.
        ClientRecord clientRec;
        int newCount = 0;
        lock (clientDict)
        {
            clientRec = clientDict.Get(ipKey);

            // We care about 0 -> 1 transitions
            newCount = Interlocked.Increment(ref clientRec.Count);
            // Store client record in local context. Need this on the EndRequest callback.
            AuthUtils.SetClientRecord(HttpContext.Current, clientRec);
        }
        if (newCount == 1)
        {
            Interlocked.Increment(ref _GlobalActiveClients);
            ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].ActiveClients.RawValue = _GlobalActiveClients;
        }

        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].AverageRequestsPerActiveClient.RawValue = AverageRequestsPerActiveClient;

        return clientRec;
    }



    // -------------------------------------------------------------------------------
    // UpdateState - given a new measurement, updates the internal state. This will log an 
    // event when the state changes. We move up or down in single state increments, even 
    // though multiple states may have been "jumped".  
    // -------------------------------------------------------------------------------
    private void UpdateState(int reqCountGlobal)
    {
        switch (_State)
        {

        case TrackerState.Off:
            if (reqCountGlobal >= TrackingThresholdOn)
            {
                _State = TrackerState.Tracking;
                TurnOnTracking();
//                 Xom//NtEvent(XEvent.Id.AAM_INFO_TRACKING_START, String.Format(
//                            "Anti-Dos request tracking for up to {0} records has been turned on. Count {1} exceeds threshold {2}.",
//                            MaxRecordsToTrack, reqCountGlobal, TrackingThresholdOn));
            }
            break;

        case TrackerState.Tracking:
            if (reqCountGlobal >= ThrottlingThresholdOn)
            {
                _State = TrackerState.Throttling;
                Xom.NtEvent(XEvent.Id.AAM_INFO_THROTTLING_START,
                           "Anti-Dos request throttling has been turned on. Count {0} exceeds threshold {1}.",
                           reqCountGlobal, ThrottlingThresholdOn);
            }
            else if (reqCountGlobal < TrackingThresholdOff)
            {
                _State = TrackerState.Off;
                TurnOffTracking();
//                 Xom//NtEvent(XEvent.Id.AAM_INFO_TRACKING_STOP, String.Format(
//                            "Anti-Dos request tracking has been turned off. Count {0} is below threshold {1}.",
//                            reqCountGlobal, TrackingThresholdOff));
            }
            break;

        case TrackerState.Throttling:
            if (reqCountGlobal >= BlockingThresholdOn)
            {
                _State = TrackerState.Blocking;
                Xom.NtEvent(XEvent.Id.AAM_INFO_BLOCKING_START, 
                           "Anti-Dos request blocking has been turned on. Count {0} exceeds threshold {1}.",
                           reqCountGlobal, BlockingThresholdOn);
            }
            else if (reqCountGlobal < ThrottlingThresholdOff)
            {
                _State = TrackerState.Tracking;
                Xom.NtEvent(XEvent.Id.AAM_INFO_THROTTLING_STOP, 
                           "Anti-Dos request throttling has been turned off. Count {0} is below threshold {1}. Tracking is still enabled.",
                           reqCountGlobal, ThrottlingThresholdOff);
            }
            break;

        case TrackerState.Blocking:
            if (reqCountGlobal < BlockingThresholdOff)
            {
                _State = TrackerState.Throttling;
                Xom.NtEvent(XEvent.Id.AAM_INFO_BLOCKING_STOP, 
                           "Anti-Dos request blocking has been turned off. Count {0} is below threshold {1}. Throttling is still enabled.",
                           reqCountGlobal, BlockingThresholdOff);
            }
            break;
        }
            
        ModuleGlobalCounters.Counters[ActiveAuthModule.AppPoolId].CurrentState.RawValue = (int)_State;
    }

    // -------------------------------------------------------------------------------
    // TurnOnTracking - called to enable the whole system. Allocates memory.
    // -------------------------------------------------------------------------------
    private void TurnOnTracking()
    {
        _ClientDictionary = new LimitedSizeDictionary<IPAddress, ClientRecord>((uint)MaxRecordsToTrack);
    }

    // -------------------------------------------------------------------------------
    // TurnOffTracking - called to disable the whole system. Frees up memory.
    // -------------------------------------------------------------------------------
    private void TurnOffTracking()
    {
        // oh .net, you and your garbage collection...
        _ClientDictionary = null;
    }

    // -------------------------------------------------------------------------------
    // Accessors for the settings.  Changes to the thresholds should be done through the 
    // Set*Threshold() helper functions.
    // -------------------------------------------------------------------------------

    internal int TrackingThresholdOff
    {
        get { return _TrackingThresholdOff; }
    }

    internal int TrackingThresholdOn
    {
        get { return _TrackingThresholdOn; }
    }

    internal int ThrottlingThresholdOff
    {
        get { return _ThrottlingThresholdOff; }
    }

    internal int ThrottlingThresholdOn
    {
        get { return _ThrottlingThresholdOn; }
    }

    internal int BlockingThresholdOff
    {
        get { return _BlockingThresholdOff; }
    }

    internal int BlockingThresholdOn
    {
        get { return _BlockingThresholdOn; }
    }

    internal int MaxRecordsToTrack
    {
        get { return _MaxRecordsToTrack; }
        set 
        { 
            if (value < 0)
                throw new ArgumentException("Value cannot be negative");
            _MaxRecordsToTrack = value; 
            LimitedSizeDictionary<IPAddress, ClientRecord> clientDict = _ClientDictionary;
            if (clientDict != null)
            {
                clientDict.MaxSize = (uint)_MaxRecordsToTrack;
            }
        }
    }

    internal int BanTimeInSeconds
    {
        get { return _BanTimeInSeconds; }
        set { _BanTimeInSeconds = value; }
    }

    internal int GlobalRequestsInProgress
    {
        get { return _GlobalRequestsInProgress; }
    }

    internal int GlobalActiveClients
    {
        get { return _GlobalActiveClients; }
    }

    internal TrackerState CurrentState
    {
        get { return _State; }
    }

    internal int AverageRequestsPerActiveClient
    {
        get 
        {
            int numClients = _GlobalActiveClients;
            int numRequests = _GlobalRequestsInProgress;
            if (numClients <= 0 || numRequests < numClients)
            {
                // Every client is making at least 1 requests.. or else they wouldn't be a 
                // client, now would they?  So let's return 1 for the edge cases & little 
                // race conditions that can crop up.
                Trace.High("AverageRequestsPerActiveClient: numClients {0}, numRequests {1}", numClients, numRequests);
                return 1;
            }
            // We will always return a value >= 1 and < infinity.
            Debug.Assert(numRequests >= numClients);
            Debug.Assert(numClients > 0);
            return (int)(numRequests / numClients);
        }
    }


    // Bunch of settings. The "threshold" ones are in RequestsInProgress units.
    
    private volatile int _TrackingThresholdOff   = 0;
    private volatile int _TrackingThresholdOn    = 0;
    private volatile int _ThrottlingThresholdOff = 0;
    private volatile int _ThrottlingThresholdOn  = 0;
    private volatile int _BlockingThresholdOff   = 0;
    private volatile int _BlockingThresholdOn    = 0;
    private volatile int _MaxRecordsToTrack      = 0;  // must store since dictionary may be unavailable
    private volatile int _BanTimeInSeconds       = 0;

    // Internal members

    private volatile int          _GlobalRequestsInProgress   = 0;
    private volatile int          _GlobalActiveClients        = 0;
    private volatile TrackerState _State                      = TrackerState.Off;
    
    // Our super fancy limited-size dictionary. If you reference this, please make sure to 
    // first grab a local reference. This member could go away at any point, so using 
    // exclusively a local reference is the thread-safe thing to do.

    private volatile LimitedSizeDictionary<IPAddress, ClientRecord> _ClientDictionary = null;


}



}

