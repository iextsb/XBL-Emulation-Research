using System;
using System.Reflection;
using System.Text;
using System.IO;
using System.Web;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Globalization;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Xml;
using System.Xml.Serialization;
using System.Xml.Linq;

using System.Data;
using System.Data.Sql;
using System.Data.SqlTypes;
using System.Data.SqlClient;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using XRLLogBinary = ServerTestFramework.LiveService.StringServer.XRLLogBinary;
using xonline.common.config;
using xonline.common.core.etx;
using xonline.common.core.etx.extensions;
using xonline.common.service;
using xonline.common.utilities2;

namespace ServerTestFramework.LiveService.Vortex
{
#region Core base classes
    /// <summary>
    /// Daddy class that listens in to XomLog and accumulates logs in a List<string>.
    /// </summary>
    public class BaseXomListener
    {
        //public const string clickstreamQuery = "vxclickstreamcount";
        public const string eventTypeCountQuery = "VxEventTypeCountQuery";
        public const string passthroughQuery = "VxPassthroughQuery";
        static int _reqRefCount;
        protected static bool xomListening = false;
        private static List<string> incomingXomLogs = new List<string>();
        private static List<string> componentAreas = new List<string>();
        private static List<string> componentAreasStopped = new List<string>();        
        public static bool Logging { get; set; }

        static BaseXomListener()
        {
            Logging = true;
        }

        /// <summary>
        /// Returns a COPY!!!!!! We don't want anyone screwing with the original.
        /// </summary>
        protected static List<string> IncomingXomLogs
        {
            get
            {
                List<string> copyLogs;
                lock (incomingXomLogs)
                {
                    copyLogs = new List<string>(incomingXomLogs);
                }
            
                return copyLogs;
            }
        }

        public static int CachedLogCount
        {
            get
            {
                return IncomingXomLogs.Count;
            }
        }

        /// <summary>
        /// Starts listening to the XomLog remote.
        /// </summary>
        public static void StartXomListener(string component, string area, string interfaceVal)
        {
            string key = string.Format("{0}|{1}|{2}", component, area, interfaceVal);
            
            lock (componentAreas)
            {
                if (!componentAreas.Contains(key))
                {
                    IPEndPoint[] xmgmtIPs = ManagementListener.GetXmgmtEndPoints(interfaceVal);

                    foreach (IPEndPoint xmgmtIP in xmgmtIPs)
                    {                        
                        ManagementListener.Listen(xmgmtIP, component, area, Listener);
                        Log("Listening to vortexsvc::log on {0}", xmgmtIP);
                        xomListening = true;
                    }
                    componentAreas.Add(key);

                    if (componentAreasStopped.Contains(key))
                        componentAreasStopped.Remove(key);
                }
            }
        }       

        /// <summary>
        /// Stops listening to the XomLog remote.
        /// </summary>
        public static void StopXomListener(string component, string area, string interfaceVal)
        {
            string key = string.Format("{0}|{1}|{2}", component, area, interfaceVal);
            lock (componentAreas)
            {
                if (componentAreas.Contains(key))
                {
                    IPEndPoint[] xmgmtIPs = ManagementListener.GetXmgmtEndPoints(interfaceVal);

                    foreach (IPEndPoint xmgmtIP in xmgmtIPs)
                    {
                        ManagementListener.Stop(xmgmtIP, component, area, Listener);
                        Log("Listening to vortexsvc::log on {0}", xmgmtIP);
                    }                                                            

                    componentAreasStopped.Add(key);
                    componentAreas.Remove(key);

                    if (componentAreas.Count == 0)
                        xomListening = false;
                }                                
            }
        }

        /// <summary>
        /// Stops listening to the XomLog remote.
        /// </summary>
        public static void StopAllXomListeners()
        {
            lock (componentAreas)
            {
                string[] caCopy = componentAreas.ToArray();
                foreach (string ca in caCopy)
                {
                    string[] cas = ca.Split('|');
                    StopXomListener(cas[0], cas[1], cas[2]);
                }                
            }
        }
        /// <summary>
        /// Starts everything stopped by StopAllXomListeners()
        /// </summary>
        public static void RestartXomListeners()
        {
            lock (componentAreas)
            {
                string[] caCopy = componentAreasStopped.ToArray();
                componentAreasStopped.Clear();

                foreach (string ca in caCopy)
                {
                    string[] cas = ca.Split('|');
                    StartXomListener(cas[0], cas[1], cas[2]);
                }                
            }
        }       
        

        /// <summary>
        /// Used to add a dependency to the integrity of the incomingXomLogs cache. If something is using the object, we won't clear.
        /// </summary>
        public static int ReqRefCount
        {
            get { return _reqRefCount; }
            set
            {
                //Take advantage of the setter to clear logs.
                lock (incomingXomLogs)
                {
                    if (value > 0)
                        _reqRefCount = value;
                    else
                    {
                        _reqRefCount = 0;
                        incomingXomLogs.Clear();
                    }
                }
            }
        }

        /// <summary>
        /// Empties out the cache of logs that have been received.
        /// </summary>
        public static void FlushXomLogCache()
        {
            lock (incomingXomLogs)
            {
                incomingXomLogs.Clear();
            }
        }

        public static void Log(string val, params object[] args)
        {
            if (Logging)
            {
                if (args != null && args.Length > 0)
                    Global.RO.Debug(val, args);
                else
                    Global.RO.Debug(val);
            }
        }        

        /// <summary>
        /// Gets called whenever we receive a log.
        /// </summary>
        /// <param name="dgram"></param>
        public static void Listener(ManagementListener.Datagram dgram)
        {
            if (dgram != null)
            {
                Log(dgram.ToString());
            }
            else
            {
                Log("Dropping log, datagram was null.");
                return;
            }

            if (dgram.Text == null)
            {
                Log("Dropping log, see previous debug line.");
                return;
            }            

            lock (incomingXomLogs)
            {
                incomingXomLogs.Add(String.Format("{0}${1}${2}", DateTime.Now, dgram.Flowtoken, dgram.Text));
            }
        }

        /// <summary>
        /// Parses out the fields from the incoming xomlog. Moved out mainly to get
        /// ugly code out of the main methods.
        /// </summary>
        /// <param name="incomingString"></param>
        /// <param name="respTime"></param>
        /// <param name="payload"></param>
        public void ParseRemoteLog(string incomingString, out DateTime respTime, out String payload, out string flowToken)
        {
            string[] fields = incomingString.Split(new char[] {'$'}, 3);            
            
            respTime = DateTime.MinValue;
            DateTime.TryParse(fields[0], out respTime); //Arrival time.
            flowToken = fields[1];
            payload = fields[2];  //Actual log.                        
        }
    }

    /// <summary>
    /// Represents a high level log passing through vortex.
    /// </summary>
    public abstract class VortexLogBase : BaseXomListener
    {
        /// <summary>
        /// This is used for logging latency and for timing waits. Start it off with object creation time as a starting value.
        /// </summary>
        protected DateTime reqTime = DateTime.Now;
        private int queryWindow = 5000;
        protected bool foundMatch;
        protected string flowToken = "FT0";        
        bool validateNotProcessed = false;

        /// <summary>
        /// Long to hold the privacy Treatment flags that we are using
        /// </summary>
        private PrivacyTreatments privacyTreatment = PrivacyTreatments.PassThrough;

        /// <summary>
        /// Gets or sets the privacy treatment.
        /// </summary>
        /// <value>The privacy treatment.</value>
        public PrivacyTreatments PrivacyTreatment
        {
            get
            {
                return privacyTreatment;
            }
            set
            {
                privacyTreatment = value;
            }
        }

        /// <summary>
        /// Used to determine the maximum wait.
        /// </summary>
        public int QueryWindowMS
        {
            get
            {
                return queryWindow;
            }
            set
            {
                queryWindow = value;
            }
        }

        public string ExpectedResultOverride { get; set; }

        /// <summary>
        /// If this is set to true, validation checks that the item did not go through to processing.
        /// </summary>
        public bool ValidateNotProcessed
        {
            get
            {
                return validateNotProcessed;
            }
            set
            {
                validateNotProcessed = value;
            }
        }

        protected static Report ro = new Report("Vortex");

        public void CheckLogs(object logLine)
        {                  
            DateTime startTime = DateTime.Now;
            //Give it a shot 'tries' times with sleeps after every attempt of 1 second. Tries
            //is calculated by getting the number of tries needed to reach 1.25 times the query length.
            //This should give it enough time to outlast the worst case scenario, results
            //that span across 2 query windows.
            
            int sleepTime = 1000;
            int tries = (int)Math.Ceiling((((double)QueryWindowMS)*1.25d)/sleepTime);

            if (tries > 20) //Cap it at 20. Adjust sleeptime.
            {
                tries = 20;
                sleepTime = (int)((QueryWindowMS * 1.25) / 20);
            }

            for (int i = 0; i < tries; i++)
            {
                lock (IncomingXomLogs)
                {
                    //Standard for loop so I can keep track of the index and clean up afterwards.                        
                    for (int k = 0; k < IncomingXomLogs.Count; k++)
                    {
                        String payload;
                        DateTime respTime;
                        string flowToken;

                        ParseRemoteLog(IncomingXomLogs[k], out respTime, out payload, out flowToken);

                        if (CompareExpectedVsReceived(logLine, payload))
                        {
                            //Now compare flowtokens: 
                            if (flowToken != this.flowToken)
                                throw new Exception(String.Format("Flowtoken didn't match. Obtained:{0} Expected:{1}", flowToken, this.flowToken));
                            if (validateNotProcessed)
                                throw new Exception("Found the logline we didn't want! Check the logs.");
                            //Time spent waiting for this to be found.
                            TimeSpan timeSpent = DateTime.Now - respTime;
                            Log("Found my matching log!");
                            Log(String.Format("Log:{0}", payload));
                            Log(String.Format("It took {0} seconds for the response to go through vortex and get to the remote log target.", timeSpent.TotalSeconds));
                            foundMatch = true;
                            IncomingXomLogs.RemoveAt(0);
                            return;
                        }
                        else
                        {
                            if ((((DateTime.Now - (startTime)).TotalMilliseconds * 1.50) > (double)QueryWindowMS) && ValidateNotProcessed)
                            {
                                ro.Debug("Waited 1.5 times the query window and saw nothing on the pipeline.");
                                return;
                            }
                        }
                    }
                }

                ResetValidationState();
                AfterValidationFailure();
                Thread.Sleep(sleepTime);
            }
        }

        /// <summary>
        /// Actually does the validation by generating an expected logline and matching it to the server code.
        /// It calls GenerateExpectedLogLine and tries to match it to the incoming xom logs.
        /// </summary>
        public void Validate()
        {
            //Validation start
            DateTime valStart = DateTime.Now;

            string expectedLogLine = GenerateExpectedResult();
            if (ExpectedResultOverride != null)
                expectedLogLine = ExpectedResultOverride;
            foundMatch = false;
            if (validateNotProcessed)
                Log("Starting the search for the absence of the following log:");
            else
                Log("Starting the search for my matching log:");
            Log(expectedLogLine.ToString());            

            try
            {
                CheckLogs(expectedLogLine);
            }
            catch (ThreadAbortException)
            {
            }
            catch (Exception)
            {
                Log("Exception while trying to validate that the logline was passed through.");
                throw;
            }
            finally
            {
                if ((!foundMatch && !validateNotProcessed) || validateNotProcessed)
                {
                    ro.Debug("Dumping cache of received loglines."); ///@@@ probably should show only the ones in the time range of this test case.

                    ro.Debug("-------");
                    lock (IncomingXomLogs)
                    {
                        foreach (string str in IncomingXomLogs)
                        {
                            ro.Debug(str);
                        }
                    }
                    ro.Debug("-------");
                }
                else if (!validateNotProcessed)
                {
                    AfterValidationSuccess();
                }                
            }

            if (!foundMatch && !validateNotProcessed)            
                throw new Exception("Could not find a match for the generated logline. Possible culprit (batched cases might throw this off): \r\n" + expectedLogLine);            
        }

        protected virtual void SendRequestInternal()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Generates the content and sends the request.
        /// Starts the validation method.
        /// </summary>
        public void SendRequest(bool validate)
        {
            //Make sure we're tracking before we send out the request to avoid clearing out the incoming requests cache.
            if (validate)
                ReqRefCount++;

            try
            {
                reqTime = DateTime.Now;
                
                SendRequestInternal();

                if (validate)
                {
                    if (!xomListening)
                    {
                        ro.Warn("We can't validate if we're not listening for logs. Call VortexHTTP.StartRemoteListener() before using this class and StopRemoteListener() when you are done.");
                        throw new Exception("Test assembly tried to validate without listening for the data we need to validate.");
                    }
                    this.Validate();
                }
            }
            finally
            {
                if (validate)
                    ReqRefCount--;
            }
        }
        /// <summary>
        /// Generates the content and sends the request.
        /// Starts the validation method.
        /// </summary>
        public void SendRequest()
        {
            SendRequest(true);
        }

        /// <summary>
        /// Virtual method meant to be overriden by the derived classes. This will be called by clients and
        /// inside validation methods to generate an expected result to compare against the server result.
        /// </summary>
        /// <returns></returns>
        public virtual string GenerateExpectedResult()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Compares a payload received from the xom listener to the one generated by the class.
        /// </summary>
        /// <param name="generatedPayload"></param>
        /// <param name="serverPayload"></param>
        /// <returns></returns>
        public virtual bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            throw new NotImplementedException();
        }        

        /// <summary>
        /// Called after we try to validate and fail.
        /// </summary>
        public virtual void AfterValidationFailure()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Called after we try to validate and succeed. Do nothing by default.
        /// </summary>
        public virtual void AfterValidationSuccess()
        {            
        }

        /// <summary>
        /// Called whenever you're done with iterating over the incomingXomLogs so if you do some aggregation type of stuff,
        /// you can reset your state every time we iterate.
        /// </summary>
        public virtual void ResetValidationState()
        {
            //Do nothing
        }
    }

#endregion Core base classes

#region Base classes that define the type of data sent to vortex
    /// <summary>
    /// Stuff that goes in through string inputs. 
    /// </summary>
    public abstract class VortexStringInputBase : VortexLogBase
    {
        protected Dictionary<string, string> parameters;
        protected Dictionary<string, bool> filteredParams;        

        /// <summary>
        /// Initializes a Logstring2 object. Takes in the URL to use for the http requests. 
        /// </summary>        
        public VortexStringInputBase()
        {
            this.parameters = new Dictionary<string, string>();
            this.filteredParams = new Dictionary<string, bool>();
        }

        /// <summary>
        /// Generates parameters. They will follow the format XX=valueXX.
        /// </summary>
        /// <param name="additionalParameters"></param>
        public void GenerateParameters(int additionalParameters)
        {
            Random rand = new Random();
            int rangeMin = 1, rangeMax = 35;

            if (additionalParameters > rangeMax)
            {
                rangeMax = additionalParameters;
                //Just add them sequentially at this point...

                for (int k = 1; k <= additionalParameters; k++)
                {
                    if (parameters.ContainsKey(k.ToString()))
                        additionalParameters++; //skip and add one to the end.
                    else
                        parameters.Add(k.ToString(), String.Format("value{0}", k));
                }
            }
            else
            {
                for (int k = 1; k < additionalParameters; k++)
                {
                    int index = rand.Next(rangeMin, rangeMax);

                    while (parameters.ContainsKey(index.ToString()))
                    {
                        index = (index + 1) % (rangeMax + 1); // If I go over the max roll over 
                        if (index == 0) //I HATE ZEROES ok not really we usually start from 1 on the logs
                            index++;
                    }
                    parameters.Add(index.ToString(), String.Format("value{0}", index));
                }
            }
        }

        /// <summary>
        /// Adds or updates a parameter using a straight mapping to an int to identify the field.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(string type, string value)
        {
            AddUpdateParameter(type, value, false);
        }

        /// <summary>
        /// Adds or updates a parameter. If it's filtered it won't show up on the expected output.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(string type, string value, bool filtered)
        {
            if (parameters.ContainsKey(type))
                parameters[type] = value;
            else
                parameters.Add(type, value);

            if (filteredParams.ContainsKey(type))
                filteredParams[type] = filtered;
            else
                filteredParams.Add(type, filtered);
        }

        /// <summary>
        /// Adds or updates a parameter. Converts the int into a string.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(int type, string value)
        {
            AddUpdateParameter(type.ToString(), value, false);
        }

        /// <summary>
        /// Adds or updates a parameter using a straight mapping to an int to identify the field.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(int type, string value, bool filtered)
        {
            AddUpdateParameter(type.ToString(), value, filtered);
        }

        /// <summary>
        /// Starts over on the params.
        /// </summary>
        public void ClearParameters()
        {
            parameters.Clear();
            filteredParams.Clear();
        }

    }

    /// <summary>
    /// Stuff that goes in through Vortex protocol stream input.
    /// </summary>
    public abstract class VortexProtocolInputBase : VortexLogBase
    {        
        private static bool verifyCleanser = true;
        protected VortexEtxMessage customMessage = null;
        protected VortexEtxMessage sentMessage;        
        protected int runningCount;
        protected Dictionary<uint, List<VortexEtxField>> parameters;
        protected Dictionary<uint, List<VortexEtxField>> headerValues;
        protected uint defaultHeaderVersion = 2;
        protected byte[] customContent = null;
        public static Dictionary<uint, Event> HeaderDefinitions = new Dictionary<uint,Event>();
        public EtxManifest etxEventManifest;
        public EtxManifest EtxEventManifest 
        {
            get
            { 
                return etxEventManifest; 
            }
            set
            {
                etxEventManifest = CloneManifest(value);                                
                foreach (Producer p in etxEventManifest.Producers)
                    foreach (Event e in p.Events)
                    {
                        e.HeaderFields.Clear();
                        if (HeaderDefinitions.ContainsKey(e.HeaderVersion))
                        {
                            e.HeaderFields.AddRange(HeaderDefinitions[e.HeaderVersion].DataFields);
                        }
                        else if (e.HeaderVersion == 0)
                        {
                            e.HeaderFields.AddRange(HeaderDefinitions[defaultHeaderVersion].DataFields);
                            e.HeaderVersion = (byte)defaultHeaderVersion;
                        }
                    }
            }
        }

        public static bool VerifyCleanser
        {
            get
            {
                return verifyCleanser;
            }
            set
            {
                verifyCleanser = value;
            }
        }

        public string[] ExpectedResultOverrides { get; set; }
        public VortexEtxMessage SentMessage { get { return sentMessage; } }
        protected bool SGInfoAvailable = false;
        protected bool AAInfoAvailable = false;

        /// <summary>
        /// The content of the UDP message.
        /// </summary>
        public VortexEtxMessage CustomMessage
        {
            get { return customMessage; }
            set { customMessage = value; }
        }

        public byte[] ProducerID
        {
            get;
            set;
        }

        /// <summary>
        /// The content of the HTTP request.
        /// </summary>
        public byte[] CustomContent
        {
            get { return customContent; }
            set { customContent = value; }
        }

        /// <summary>
        /// Initializes a Logstring2 object. Takes in the URL to use for the http requests. 
        /// </summary>        
        public VortexProtocolInputBase()
        {
            this.parameters = new Dictionary<uint, List<VortexEtxField>>();
            this.headerValues = new Dictionary<uint, List<VortexEtxField>>();
            this.ProducerID = new byte[] { (byte)0 };            
        }
        /// <summary>
        /// Static konstructor.
        /// </summary>
        static VortexProtocolInputBase()
        {
            HeaderDefinitions = new Dictionary<uint, Event>();
            GetServerHeaders();
        }    

        /// <summary>
        /// Adds or updates a parameter. If it's filtered it won't show up on the expected output.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(VortexEtxField value)
        {
            AddUpdateParameter(0, value);
        }

        /// <summary>
        /// Adds or updates a parameter. 
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(uint eventOrdinal, VortexEtxField value)
        {
            if (parameters.ContainsKey(eventOrdinal))
                parameters[eventOrdinal].Add(value);
            else
                parameters.Add(eventOrdinal, new List<VortexEtxField>(new VortexEtxField[] { value }));
            
        }

        /// <summary>
        /// Adds or updates a parameter. 
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateHeaderValue(uint eventId, VortexEtxField value)
        {
            if (headerValues.ContainsKey(eventId))
            {
                for (int k = 0; k < headerValues[eventId].Count; k++)
                {
                    if (headerValues[eventId][k].FieldId == value.FieldId)
                        return;
                }

                headerValues[eventId].Add(value);
            }
            else
                headerValues.Add(eventId, new List<VortexEtxField>(new VortexEtxField[] { value }));
        }

        /// <summary>
        /// Adds or updates a parameter. 
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(uint eventOrdinal, EtxFieldType type, uint ordinal, object value)
        {
            VortexEtxField field = new VortexEtxField(type, ordinal, value);
            AddUpdateParameter(eventOrdinal, field);
        }

        /// <summary>
        /// Adds or updates a parameter. 
        /// </summary>
        /// <param name="type"></param>
        /// <param name="value"></param>
        public void AddUpdateParameter(EtxFieldType type, uint ordinal, object value)
        {
            AddUpdateParameter(0, type, ordinal, value);
        }

        /// <summary>
        /// Starts over on the params.
        /// </summary>
        public void ClearParameters()
        {
            parameters.Clear();
        }
       
        //For a given producer (assumed to be stored by the test class' manifest)
        //Generate data matching each datatype, outType, and autovalue.
        public void GenerateDataForManifestProducer(Producer p)
        {            
            foreach (Event e in p.Events)
            {
                this.ProducerID = p.Fingerprint;

                foreach (DataField df in e.DataFields)
                {
                    EtxFieldType fieldType;
                    object data;
                    GenerateData(df, out fieldType, out data);
                    if (df.AutoValue != null && df.AutoValueCreator != null && df.AutoValueCreator == AutoValueCreators.LiveService)
                    {
                        if (df.AutoValueCreator != null)
                        {
                            if (df.AutoValue == AutoValues.LogStringId)
                                data = (e.LogStringId == null) ? e.Symbol : e.LogStringId;
                            this.AddUpdateParameter(e.Ordinal, EtxFieldType.AutovalueWrapper, df.Ordinal, new AutoValueTestHelper(df.AutoValue ?? AutoValues.WebRepGroupId, null, data));
                        }
                    }
                    else
                    {
                        if (df.Name.Contains("SPECIALFIELD"))
                            this.AddUpdateParameter(e.Ordinal, new VortexEtxField(EtxFieldType.Special, df.Ordinal, new VortexEtxField(EtxFieldType.String, VortexEtxEvent.LOGSTRINGID_ORDINAL, data )));
                        else
                            this.AddUpdateParameter(e.Ordinal, fieldType, df.Ordinal, data);
                    }
                }

                if (e.HeaderVersion == 0)
                    e.HeaderVersion = 2;

                if (VortexHTTPBinary.HeaderDefinitions.ContainsKey(e.HeaderVersion))
                {
                    Event header = VortexHTTPBinary.HeaderDefinitions[e.HeaderVersion];
                    foreach (DataField df in header.DataFields)
                    {
                        EtxFieldType fieldType;
                        object data;
                        GenerateData(df, out fieldType, out data);
                        if (df.AutoValue != null && df.AutoValueCreator != null && df.AutoValueCreator == AutoValueCreators.LiveService)
                        {
                            if (df.AutoValueCreator != null)
                            {
                                if (df.AutoValue == AutoValues.LogStringId)
                                    data = (e.LogStringId == null) ? e.Symbol : e.LogStringId;
                                this.AddUpdateHeaderValue(e.Ordinal, new VortexEtxField(EtxFieldType.AutovalueWrapper, df.Ordinal, new AutoValueTestHelper(df.AutoValue ?? AutoValues.WebRepGroupId, null, data)));
                            }
                        }
                        else
                            this.AddUpdateHeaderValue(e.Ordinal, new VortexEtxField(EtxFieldType.AutovalueWrapper, df.Ordinal, new AutoValueTestHelper(null, string.Empty, null)));
                    }
                }
            }
            
        }
        public string[] GenerateExpectedStrings()
        {            
            List<string> list = new List<string>();

            if (ExpectedResultOverrides != null)
                return ExpectedResultOverrides;
            
            if (sentMessage != null)
            {
                foreach (VortexEtxEvent evt in sentMessage.Batch.Events)
                {                    
                    evt.EventManifest = EtxEventManifest;

                    if (this.PrivacyTreatment == PrivacyTreatments.PassThrough)
                    {
                        string evtString = evt.ToString();
                        list.Add(evtString);
                    }

                    if (0 != (this.PrivacyTreatment & PrivacyTreatments.LBI))
                    {
                        string evtString = evt.ToString(PrivacyTreatments.LBI);
                        list.Add(evtString);
                    }

                    if (0 != (this.PrivacyTreatment & PrivacyTreatments.MBI))
                    {
                        string evtString = evt.ToString(PrivacyTreatments.MBI);
                        list.Add(evtString);
                    }
                }
                ExpectedResultOverrides = list.ToArray(); //For test perf do this once
            }
            else
                ExpectedResultOverrides = new string[] { };

            return ExpectedResultOverrides;
        }
        
        List<String> foundStrings = new List<String>();
        public bool CompareExpectedVsReceived(string serverPayload)
        {
            string[] expectedStrings = GenerateExpectedStrings();
            foreach (string s in expectedStrings)
            {
                if (!foundStrings.Contains(s) && s == serverPayload)
                {
                    Global.RO.Debug("Match:{0}", serverPayload);
                    runningCount++;
                    foundStrings.Add(s);
                    break;
                }
            }            

            //If we actually found an exact count, return found.
            int expectedCount = (sentMessage != null) ? sentMessage.Batch.Events.Count : expectedStrings.Length;
            if (runningCount == expectedCount && (runningCount != 0))
                return true;

            return false;
        }

        public void ClearParametersAndHeaders()
        {
            this.parameters.Clear();
            this.headerValues.Clear();
        }

        public byte[] BuildContent()
        {
            
            VortexEtxMessage message;
            if (CustomContent != null)                            
                return CustomContent;            
            else if (CustomMessage != null)            
                message = CustomMessage;            
            else
            {
                VortexEtxEventBatch etxEventBatch = new VortexEtxEventBatch();
                foreach (uint key in parameters.Keys)
                {
                    VortexEtxEvent etxEvent = new VortexEtxEvent(parameters[key], ProducerID, (uint)key);
                    etxEventBatch.AddEvent(etxEvent);
                }                

                message = new VortexEtxMessage(etxEventBatch, VortexProtocolType.DistMon);                
            }

            sentMessage = message;


            //Add headers
            foreach (VortexEtxEvent etxEvent in message.Batch.Events)
            {
                etxEvent.EventManifest = EtxEventManifest;
                if (headerValues.ContainsKey(etxEvent.EventId))
                    etxEvent.HeaderFields.AddRange(headerValues[etxEvent.EventId]);
                else
                {
                    Event h = HeaderDefinitions[3];

                    EtxFieldType fieldType;
                    object data;
                    foreach (DataField df in h.DataFields)
                    {
                        GenerateData(df, out fieldType, out data);
                        if (df.AutoValue != null && df.AutoValueCreator != null && df.AutoValueCreator == AutoValueCreators.LiveService)
                        {
                            if (df.AutoValueCreator != null)
                            {
                                if (df.AutoValue == AutoValues.LogStringId)
                                    data = etxEvent.GetLogstringId();
                                AddUpdateHeaderValue(etxEvent.EventId, new VortexEtxField(EtxFieldType.AutovalueWrapper, df.Ordinal, new AutoValueTestHelper(df.AutoValue ?? AutoValues.WebRepGroupId, null, data)));
                            }
                        }
                    }
                    etxEvent.HeaderFields.AddRange(headerValues[etxEvent.EventId]);
                }
            }
            headerValues.Clear();


            return message.ToArray();
        }

        public override void AfterValidationSuccess()
        {
            //Let's look at the cleanser!!
            ValidateCleanserFiles();
            
            //Reverting perf optimization
            ExpectedResultOverrides = null;
            ExpectedResultOverride = null;
            Global.RO.Info("Clearing out expected result overrides after validation success.");
        }
        /// <summary>
        /// Checks for both files that match the ETX manifest event fingerprint, and the manifest definition itself.
        /// </summary>
        private void ValidateCleanserFiles()
        {
            if (this.EtxEventManifest != null && verifyCleanser)
            {
                IPEndPoint[] ipEps = ManagementListener.GetXmgmtEndPoints(Interface.cleanser);
                Dictionary<VortexEtxEvent, bool> foundDict = new Dictionary<VortexEtxEvent, bool>();

                //Try 5 times in 10 seconds. It better be there by then.
                for (int k = 0; k < 5; k++)
                {
                    if (k != 0)
                        Thread.Sleep(2000);

                    foreach (IPEndPoint ipEp in ipEps)
                    {
                        string approot = Global.XEnv.GetSetting("setup_logroot");
                        string baseConfigPath = String.Format("\\\\{0}\\{1}\\app\\cleanser\\data", ipEp.Address, approot.Replace(":", "$"));
                        DateTime now = DateTime.UtcNow;
                        string nowPath = String.Format("{0}\\{1}\\{2}", now.Year, now.Month, now.Day);

                        foreach (VortexEtxEvent evt in sentMessage.Batch.Events)
                        {
                            if (!foundDict.ContainsKey(evt))
                                foundDict.Add(evt, false);
                            List<string> logStringIds = new List<string>();
                            if (PrivacyTreatment == PrivacyTreatments.PassThrough)
                            {
                                logStringIds.Add(evt.GetLogstringId());
                            }

                            if (0 != (PrivacyTreatment & PrivacyTreatments.LBI))
                            {
                                logStringIds.Add("LBI-" + evt.GetLogstringId());
                            }
                            
                            if (0 != (PrivacyTreatment & PrivacyTreatments.MBI))
                            {
                                logStringIds.Add("MBI-" + evt.GetLogstringId());
                            }

                            //MASKING A "BUG" - work in progress on dev side. This will be configurable in a later test checkin.
                            //Event e = ApplyHeaders(evt.EventManifest.GetEventByOrdinal(evt.ProducerId, evt.EventId));
                            Event e = evt.EventManifest.GetEventByOrdinal(evt.ProducerId, evt.EventId);

                            foreach (string logstringId in logStringIds)
                            {
                                string definitionPath = String.Format("{0}\\{1}\\{2}-{3}.etx.xml", baseConfigPath, logstringId, e.Fingerprint, (HeaderDefinitions.ContainsKey(e.HeaderVersion) ? e.HeaderVersion : 0));
                                string logfilesPath = String.Format("{0}\\{1}\\{2}", baseConfigPath, logstringId, nowPath);

                                try
                                {
                                    if (!File.Exists(definitionPath))
                                    {
                                        Global.RO.Info("Could not find the definition file for this manifest. Looking for:" + definitionPath);
                                    }
                                    else
                                    {
                                        Producer dummyProducer = new Producer("dummy", Blob.Parse("00"));
                                        string text = File.ReadAllText(definitionPath);
                                        Event innerE = new Event(XElement.Parse(text));
                                        if (!e.Equals(innerE))
                                        {
                                            Global.RO.Info("The manifest saved and the one in the test weren't the same! Looking for event with symbol:" + e.Symbol + " and producer id:" + ((Blob)evt.ProducerId) + "in file:" + definitionPath);
                                        }
                                    }

                                    if (!Directory.Exists(logfilesPath))
                                    {
                                        Global.RO.Info("Uhhh this directory should totally exist. Something's wrong. Looking for:" + logfilesPath);
                                    }
                                    else
                                    {
                                        DirectoryInfo di = new DirectoryInfo(logfilesPath);
                                        FileInfo[] files = di.GetFiles(String.Format("*{0}-{1}*", e.Fingerprint, (HeaderDefinitions.ContainsKey(e.HeaderVersion) ? e.HeaderVersion : 0)));

                                        if (files.Length == 0)
                                        {
                                            Global.RO.Info("This directory should have files that match the event fingerprint!!! Whaaat! Directory:" + logfilesPath);
                                        }
                                        else
                                        {
                                            foundDict[evt] = true;
                                        }
                                    }

                                }
                                catch (Exception)
                                {
                                    //File handle might still be open let the cleanser finish.
                                    Global.RO.Info("Retrying search. Reasons for a legitimate retry are probably related to the tests outrunning the cleanser. (Handle not released, folder not created, file not created)");
                                }
                            }
                        }                        
                    }
                    
                    foreach (VortexEtxEvent e in sentMessage.Batch.Events)
                    {
                        if (foundDict[e] == false) //Find at least one of each.
                            break;
                        return;
                    }
                }

                foreach (VortexEtxEvent e in sentMessage.Batch.Events)
                {
                    if (foundDict[e] == false) //Find at least one of each.
                        throw new Exception("Failed to find an event manifest or a well named cleanser log file. Review the test case's logs to figure out which one triggered the failure. Unfortunately it may not be immediately obvious where the problem occured if we're in an expended environment (which one really got the logline???).");
                }
            }
        }     

        public static void GetServerHeaders()
        {
            string sqlCmd = "p_etx_get_event_headers";

            string connStr = Config.GetSingleInterface(Interface.npdb).SqlConnectionString;

            using (SqlConnection sql = new SqlConnection(connStr))
            {
                sql.Open();

                using (SqlCommand cmd = new SqlCommand(sqlCmd, sql))
                {
                    cmd.CommandType = CommandType.Text;
                    SqlDataReader s = cmd.ExecuteReader();

                    while (s.Read())
                    {                        
                        Event h = new Event(XElement.Parse((string)s[6]));
                        HeaderDefinitions.Add(h.Value, h);
                    }
                }
            }
        }

        /// <summary>
        /// Just generates data for each datatype.
        /// </summary>
        /// <param name="inType"></param>
        /// <param name="outType"></param>
        /// <param name="data"></param>
        public void GenerateData(DataField df, out EtxFieldType outType, out object data)
        {
            DataFieldType inType = GetNativeAutovalueType(df);
            data = null;
            switch (inType)
            {
                case DataFieldType.UnicodeString:
                    outType = EtxFieldType.String;
                    VortexUtil.RandomUnicodeString str = new VortexUtil.RandomUnicodeString();
                    data = str.GetString(5);
                    break;
                case DataFieldType.AnsiString:
                    outType = EtxFieldType.String;
                    data = "TestString Replace me!";
                    break;
                case DataFieldType.Binary:
                    outType = EtxFieldType.Blob;
                    //Let's check for values that need to be of certain sizes to be valid. 
                    if (df.OutType == OutputType.ConsoleId)
                        data = new byte[] { 0x05, 0x35, 0xbd, 0xa5, 0xe8 }; //Ian's console id to make the output recognizable.
                    //data = VortexUtil.GenerateRandomBlob(5);
                    else if (df.OutType == OutputType.Ipv4Address)
                        data = VortexUtil.GenerateRandomBlob(4);
                    else
                        data = VortexUtil.GenerateRandomBlob(16);
                    break;
                case DataFieldType.Double:
                    outType = EtxFieldType.Double;
                    data = Double.MaxValue;
                    break;
                case DataFieldType.Float:
                    outType = EtxFieldType.Single;
                    data = float.MaxValue;
                    break;
                case DataFieldType.Int16:
                    outType = EtxFieldType.SVarInt;
                    data = Int16.MaxValue;
                    break;
                case DataFieldType.Int32:
                    outType = EtxFieldType.SVarInt;
                    data = Int32.MaxValue/4;
                    break;
                case DataFieldType.Int64:
                    outType = EtxFieldType.SVarInt;
                    data = DateTime.Now.ToFileTimeUtc(); //Convenient for certain tests :)
                    break;
                case DataFieldType.Int8:
                    outType = EtxFieldType.SVarInt;
                    data = sbyte.MaxValue;
                    break;
                case DataFieldType.UInt16:
                    outType = EtxFieldType.VarInt;
                    data = UInt16.MaxValue;
                    break;
                case DataFieldType.UInt32:
                    outType = EtxFieldType.VarInt;
                    data = (UInt32)270544960; //Just like it for IP addresses
                    if (df.OutType == OutputType.HResult)
                        data = (UInt32)0x8015B00B;
                    break;
                case DataFieldType.UInt64:
                    outType = EtxFieldType.VarInt;
                    //data = (ulong)DateTime.Now.ToFileTimeUtc(); //Convenient for certain tests :)
                    data = (ulong)0x0B4A720c22;
                    break;
                case DataFieldType.UInt8:
                    outType = EtxFieldType.VarInt;
                    data = byte.MaxValue;
                    break;
                case DataFieldType.GUID:
                    outType = EtxFieldType.Guid;
                    data = Guid.NewGuid();
                    break;
                default:
                    outType = EtxFieldType.String;
                    break;
            }
        }

        public DataFieldType GetNativeAutovalueType(DataField df)
        {
            DataFieldType returnType = df.InType;
            if (df.AutoValue != null && df.AutoValueCreator != null && df.AutoValueCreator == AutoValueCreators.LiveService)
            {
                switch (df.AutoValue)
                {
                    case AutoValues.CountryId:
                    case AutoValues.MembershipType:
                    case AutoValues.LanguageId:
                        returnType = DataFieldType.UInt8;
                        break;
                    default:
                        returnType = df.InType;
                        break;

                }
            }
            return returnType;
        }

        public static EtxManifest CloneManifest(EtxManifest man)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(EtxManifest));
            MemoryStream ms = new MemoryStream();
            serializer.Serialize(ms, man);
            ms.Position = 0;
            XmlReader reader = XmlReader.Create(ms);
            return new EtxManifest(reader);
        }

    }    
#endregion  

#region Base classes that define the input listener the data is sent to.
    /// <summary>
    /// Represents an HTTP request sent to vortex
    /// </summary>
    public abstract class VortexHTTPString : VortexStringInputBase
    {
        protected string customQS;
        protected bool fKeepAlive = false;
        protected string method = "GET";
        protected string customContent = null;
        protected string reqUrl;
        
        private bool useXrl = false;    

        #region Public properties
        /// <summary>
        /// The content of the HTTP request.
        /// </summary>
        public String CustomContent
        {
            get { return customContent; }
            set { customContent = value; }
        }

        /// <summary>
        /// Send the request using an XRL object.
        /// </summary>
        public bool UseXRL
        {
            get { return useXrl; }
            set { useXrl = value; }
        }

        /// <summary>
        /// Custom query string. Overrides any parameters or any of that crap.
        /// </summary>
        public String CustomQS
        {
            get { return customQS; }
            set { customQS = value; }
        }

        /// <summary>
        /// The method of the HTTP request. (i.e. GET)
        /// </summary>
        public String Method
        {
            get { return method; }
            set { method = value; }
        }

        /// <summary>
        /// Used for the HTTP request.
        /// </summary>
        public bool KeepAlive
        {
            get { return fKeepAlive; }
            set { fKeepAlive = value; }
        }

        /// <summary>
        /// URL to hit in the HTTP request.
        /// </summary>
        public String RequestURL
        {
            get { return reqUrl; }
            set { reqUrl = value; }
        }

        #endregion Public properties

        /// <summary>
        /// Initializes a Logstring2 object. Takes in the URL to use for the http requests. 
        /// </summary>
        /// <param name="url"></param>
        /// <param name="category"></param>
        /// <param name="timeStamp"></param>
        public VortexHTTPString(string url)
        {
            this.reqUrl = url;
        }

        protected override void SendRequestInternal()
        {
            if (useXrl)
                SendXRLRequest();
            else
                SendHTTPRequest();
        }

        private void SendHTTPRequest()
        {
            String reqUrl = GetRequestURL();
            reqTime = DateTime.Now;

            string content = BuildContent();
            VortexUtil.PostRequest(reqUrl, method, VortexUtil.StringToBytes(content), fKeepAlive);
        }
        protected virtual void SendXRLRequest()
        {
            throw new Exception("Not implemented.");            
        }        

        /// <summary>
        /// Returns the URL + query string that would be used to hit the server.
        /// </summary>
        /// <returns></returns>
        public string GetRequestURL()
        {
            StringBuilder url = new StringBuilder(reqUrl);
            url.Append(BuildQueryString());

            return url.ToString();
        }

        /// <summary>
        /// Uses the parameters dictionary to generate a query string, and post it to the reqUrl using TCP haxorz
        /// </summary>
        /// <param name="ep"></param>
        /// <param name="fReadResponse"></param>
        public void SendRequestFast(IPEndPoint ep, bool fReadResponse)
        {
            String queryString = BuildQueryString();
            String content = BuildContent();

            VortexUtil.PostRequestFast(ep, String.Format("{0}{1}", reqUrl, queryString), method, VortexUtil.StringToBytes(content), fKeepAlive);
        }

        /// <summary>
        /// Generates the query string.
        /// </summary>
        /// <returns></returns>
        public virtual string BuildQueryString()
        {
            if (!String.IsNullOrEmpty(customQS))
                return customQS;
            else
                return string.Empty;
        }

        public virtual string BuildContent()
        {
            if (!String.IsNullOrEmpty(CustomContent))
                return CustomContent;
            else
                return null;
        }

        /// <summary>
        /// In StreamInsight, we have a set window for our histogram query. This method will sleep for the required time + 1 second, then trigger a CTI event.
        /// to flush out the logs.
        /// </summary>
        public override void  AfterValidationFailure()
        {            
            //Trigger a CTI
            /*CTIs don't exist without StreamInsight.	    
            string flushUrl = reqUrl.Substring(0, reqUrl.LastIndexOf("/")) + "/logstring2.ashx?v1=CTIFLUSH"; //Kinda hacky... transforms the reqUrl into logstring2 and posts
            VortexUtil.PostRequest(flushUrl, "GET", null, false);
            */
        }
    }

    /// <summary>
    /// Vortex UDP listener + Vortex protocol stream
    /// </summary>
    public class VortexUDPBinary : VortexProtocolInputBase
    {           
        protected string virtualInterface;        

        bool useDirect = false;        

        IVxTransport transport;        

        #region Public properties

        public bool UseDirect
        {
            get { return useDirect; }
            set 
            {                
                if (value)
                    transport = new DirectUdpTransport(virtualInterface);
                else
                    transport = new SgUdpTransport(virtualInterface);

                useDirect = value;
            }
        }

        #endregion Public properties

        /// <summary>
        /// Initializes a UDP object. 
        /// </summary>
        /// <param name="url"></param>
        /// <param name="category"></param>
        /// <param name="timeStamp"></param>
        public VortexUDPBinary(string virtualInterface)
        {
            this.virtualInterface = virtualInterface;
            if (this.virtualInterface == null)
            {
                throw new ArgumentNullException("virtualInterface", "VirtualInterface not specified!");
            }

            if (useDirect)
                transport = new DirectUdpTransport(virtualInterface);
            else
                transport = new SgUdpTransport(virtualInterface);
        }

        public void ResetTransport()
        {
            if (useDirect)
                transport = new DirectUdpTransport(virtualInterface);
            else
                transport = new SgUdpTransport(virtualInterface);
        }

        protected override void SendRequestInternal()
        {
            byte[] message = BuildMessage();
            transport.Send(message);

            if ((transport is SgUdpTransport))
            {
                ulong nonce = ((SgUdpTransport)transport).NonceValue;
                foreach (VortexEtxEvent evt in sentMessage.Batch.Events)
                    evt.nonce = nonce;
                this.SGInfoAvailable = true;
            }
            else
            {
                foreach (VortexEtxEvent evt in sentMessage.Batch.Events)
                    evt.nonce = 0;
                SGInfoAvailable = false;
            }
        }

        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)serverPayload);
        }
        
        public override void AfterValidationFailure()
        {
            /* No StreamInsight
            VortexUDPBinary flusher = new VortexUDPBinary(virtualInterface);
            flusher.UseDirect = true;
            flusher.AddUpdateParameter(new VortexEtxField(EtxFieldType.VarInt, 0, 7401667));
            flusher.SendRequest(false); //VERY IMPORTANT TO SAY FALSE THANKS.
            runningCount = 0;
             */
        }
        public override string GenerateExpectedResult()
        {
            runningCount = 0; //We'll do comparisons soon after a generate...
            string[] outStrs = this.GenerateExpectedStrings();
            string outBuf = String.Empty;

            foreach (string s in outStrs)
            {
                outBuf += s + "\r\n";
            }
            return outBuf; //Not really used.
        }
        public byte[] BuildMessage()
        {
            return BuildContent();
	}
    }

    /// <summary>
    /// Vortex UDP listener + Vortex protocol stream
    /// </summary>
    public class VortexUDPBinaryXRL : VortexProtocolInputBase
    {           
        private bool setSGInfo = true;
        private string reqUrl;
        #region Public properties
               
        /// <summary>
        /// URL to hit in the HTTP request.
        /// </summary>
        public string RequestURL
        {
            get { return reqUrl; }
            set { reqUrl = value; }
        }
                
        /// <summary>
        /// Set or don't set SGInfo into the fakesg.
        /// </summary>
        public bool SetSGInfo
        {
            get { return setSGInfo; }
            set
            {
                SGInfoAvailable = value;
                setSGInfo = value;
            }
        }
        
        #endregion Public properties

        /// <summary>
        /// Initializes a VortexHTTPBinary object. Takes in the URL to use for the http requests. 
        /// </summary>
        /// <param name="url"></param>        
        public VortexUDPBinaryXRL(string url)
        {
            this.reqUrl = url;
            this.SGInfoAvailable = true;
        }

        protected override void SendRequestInternal()
        {
            SendXRLRequest();            
        }        

        protected virtual void SendXRLRequest()
        {
            XRLLogBinaryVortex binaryReq = new XRLLogBinaryVortex();
            binaryReq.transport=FDTransaction.Transports.UDP;

            binaryReq.IgnoreUDPReceive = true;
	    binaryReq.SetHttpHeader = false;
            binaryReq.logBytes = BuildContent();
            binaryReq.logBytesLength = binaryReq.logBytes.Length;
            binaryReq.message = sentMessage;
            if (SetSGInfo)
                binaryReq.ManualPopulateSlot();

            binaryReq.Execute();
        }        

        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)serverPayload);
        }

        public override void AfterValidationFailure()
        {            
        }

        public override string GenerateExpectedResult()
        {
            runningCount = 0; //We'll do comparisons soon after a generate...
            string[] outStrs = this.GenerateExpectedStrings();
            string outBuf = String.Empty;

            foreach (string s in outStrs)
            {
                outBuf += s + "\r\n";
            }
            return outBuf; //Not really used.
        }


    }

    /// <summary>
    /// Vortex UDP listener + Vortex protocol stream
    /// </summary>
    public class VortexHTTPBinary : VortexProtocolInputBase
    {
        protected string customQS;
        protected bool fKeepAlive = false;
        protected string method = "POST";        
        protected string reqUrl;        
        private bool useXrl = true;
        private bool setSGInfo = true;
        private bool setAAInfo = true;
        #region Public properties        
        
        /// <summary>
        /// Custom query string. Overrides any parameters or any of that crap.
        /// </summary>
        public String CustomQS
        {
            get { return customQS; }
            set { customQS = value; }
        }

        /// <summary>
        /// The method of the HTTP request. (i.e. GET)
        /// </summary>
        public String Method
        {
            get { return method; }
            set { method = value; }
        }

        /// <summary>
        /// Used for the HTTP request.
        /// </summary>
        public bool KeepAlive
        {
            get { return fKeepAlive; }
            set { fKeepAlive = value; }
        }

        /// <summary>
        /// URL to hit in the HTTP request.
        /// </summary>
        public string RequestURL
        {
            get { return reqUrl; }
            set { reqUrl = value; }
        }

        /// <summary>
        /// Set or don't set AAInfo in the request header.
        /// </summary>
        public bool SetAAInfo
        {
            get { return setAAInfo; }
            set 
            {
                AAInfoAvailable = value;
                setAAInfo = value; 
            }
        }

        /// <summary>
        /// Set or don't set SGInfo into the fakesg.
        /// </summary>
        public bool SetSGInfo
        {
            get { return setSGInfo; }
            set 
            {
                SGInfoAvailable = value;
                setSGInfo = value; 
            }
        }

        /// <summary>
        /// Use the XRL object or just call directly.
        /// </summary>
        public bool UseXRL
        {
            get { return useXrl; }
            set { useXrl = value; }
        }
        #endregion Public properties

        /// <summary>
        /// Initializes a VortexHTTPBinary object. Takes in the URL to use for the http requests. 
        /// </summary>
        /// <param name="url"></param>        
        public VortexHTTPBinary(string url)
        {
            this.reqUrl = url;
            this.SGInfoAvailable = true;
        }        

        protected override void SendRequestInternal()
        {
            if (useXrl)
                SendXRLRequest();
            else
                SendHTTPRequest();
        }

        private void SendHTTPRequest()
        {
            String reqUrl = GetRequestURL();
            reqTime = DateTime.Now;

            byte[] content = BuildContent();
            
            NameValueCollection headers = new NameValueCollection();

            AAInfoWrapper info = new AAInfoWrapper();
            info.FillOutAAinfo(sentMessage);
            
            AAInfo.MarshallToHeaders(headers, info);
            if (SetAAInfo)                
                VortexUtil.PostRequest(reqUrl, method, content, fKeepAlive, headers);
            else
                VortexUtil.PostRequest(reqUrl, method, content, fKeepAlive);
        }
      
        protected virtual void SendXRLRequest()
        {
            XRLLogBinaryVortex binaryReq = new XRLLogBinaryVortex();
            binaryReq.logBytes = BuildContent();
            binaryReq.logBytesLength = binaryReq.logBytes.Length;
            binaryReq.message = sentMessage;
            if (SetSGInfo)
                binaryReq.ManualPopulateSlot();            

            binaryReq.Execute();
        }        

        /// <summary>
        /// Returns the URL + query string that would be used to hit the server.
        /// </summary>
        /// <returns></returns>
        public string GetRequestURL()
        {
            StringBuilder url = new StringBuilder(reqUrl);
            url.Append(BuildQueryString());

            return url.ToString();
        }

        /// <summary>
        /// Uses the parameters dictionary to generate a query string, and post it to the reqUrl using TCP haxorz
        /// </summary>
        /// <param name="ep"></param>
        /// <param name="fReadResponse"></param>
        public void SendRequestFast(IPEndPoint ep, bool fReadResponse)
        {
            String queryString = BuildQueryString();
            byte[] content = BuildContent();
            VortexUtil.PostRequestFast(ep, String.Format("{0}{1}", reqUrl, queryString), method, content, fKeepAlive);            
        }

        /// <summary>
        /// Generates the query string.
        /// </summary>
        /// <returns></returns>
        public virtual string BuildQueryString()
        {
            if (!String.IsNullOrEmpty(customQS))
                return customQS;
            else
                return string.Empty;
        }                     

        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)serverPayload);
        }

        public override void AfterValidationFailure()
        {
            /* No need to flush with Vortex FD...
            VortexHTTPBinary flusher = new VortexHTTPBinary(this.RequestURL);                        
            flusher.useXrl = this.useXrl;
            flusher.AddUpdateParameter(new VortexEtxField(EtxFieldType.VarInt, 1, 7401667));
            flusher.SendRequest(false); //VERY IMPORTANT TO SAY FALSE THANKS.
            runningCount = 0;
             */
        }
        
        public override string GenerateExpectedResult()
        {
            runningCount = 0; //We'll do comparisons soon after a generate...
            string[] outStrs = this.GenerateExpectedStrings();
            string outBuf = String.Empty;

            foreach (string s in outStrs)
            {
                outBuf += s + "\r\n";
            }
            return outBuf; //Not really used.
        }

        
    }

#endregion

#region Miscellaneous classes
    /// <summary>
    /// Used to validate clickstream counts
    /// </summary>
    public class VortexClickstreamCount : VortexStringInputBase
    {
        string area;
        string pageName;
        string eventType;
        int count;
        int runningCount;
        int windowSizeSeconds = 5;

        public VortexClickstreamCount(string area, string pageName, string eventType, int count, int windowSizeSeconds)
        {
            ReqRefCount++; //Build a log dependency 
            this.area = area;
            this.pageName = pageName;
            this.eventType = eventType;
            this.count = count;
            this.windowSizeSeconds = windowSizeSeconds;
            this.QueryWindowMS = windowSizeSeconds * 1000;
        }

        /// <summary>
        /// Resets the running count of events of this type we've seen - usually validation is preceded by this generate call. 
        /// </summary>
        /// <returns></returns>
        public override string GenerateExpectedResult()
        {
            runningCount = 0; //We'll do comparisons soon after a generate...
            return String.Format("{0}|{1}|{2}|{3}|{4}", area, windowSizeSeconds, count, pageName, eventType);
        }

        public override void AfterValidationFailure()
        {
            //@@@Replace with UDP flusher since it's cleaner... right now UDP doesn't work with the CS query.
            string url;
            IPEndPoint viIP;

            viIP = Global.XEnv.GetVirtualInterface(VirtualInterface.authsg);
            url = "http://" + viIP.ToString() + "/vortex/logstring2.ashx";


            VortexLS2 flusher = new VortexLS2(url);
            flusher.AddUpdateParameter(1, "flush");
            flusher.SendRequest(false);
        }

        public bool CompareExpectedVsReceived(string generatedPayload, string serverPayload)
        {
            //Clean out timestamp
            serverPayload = serverPayload.Substring(serverPayload.IndexOf("|") + 1);

            string[] serverFields = serverPayload.Split('|');
            string[] generatedFields = generatedPayload.Split('|');
            if (serverFields[0] == generatedFields[0] && generatedFields[3] == serverFields[3] && generatedFields[4] == serverFields[4])
            {
                //Keep a count of the totals we've seen over all time windows.
                runningCount += Convert.ToInt32(serverFields[2]);
                //@@@TODOWouldn't catch extra data if we happen to match the size during an accumulation... it would stop as a success... probably scan through inc logs and re-validate the total for safety.
                // Returns success if we're an exact match OR if our IDs are the same and the running count has added up to the expected count.
                return runningCount == this.count;
            }
            else
                return false;
        }
        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)generatedPayload, (string)serverPayload);
        }

        public override void ResetValidationState()
        {
            runningCount = 0;
        }

        ~VortexClickstreamCount()
        {
            ReqRefCount--; //Release a log dependency
        }
    }

    /// <summary>
    /// Used to validate event type counts
    /// </summary>
    public class VortexEventtypeCount : VortexStringInputBase
    {
        string area;        
        int count;
        int runningCount;
        int windowSizeSeconds = 60;

        public VortexEventtypeCount(string area, int count, int windowSizeSeconds)
        {
            ReqRefCount++; //Build a log dependency 
            this.area = area;            
            this.count = count;
            this.windowSizeSeconds = windowSizeSeconds;
            this.QueryWindowMS = windowSizeSeconds * 1000;
        }

        /// <summary>
        /// Resets the running count of events of this type we've seen - usually validation is preceded by this generate call. 
        /// </summary>
        /// <returns></returns>
        public override string GenerateExpectedResult()
        {
            runningCount = 0; //We'll do comparisons soon after a generate...
            return String.Format("EVENTCOUNT|{0}|{1}|{2}", windowSizeSeconds, count, area);
        }

        public override void AfterValidationFailure()
        {
            //@@@Replace with UDP flusher since it's cleaner... right now UDP doesn't work with the CS query.
            string url;
            IPEndPoint viIP;

            viIP = Global.XEnv.GetVirtualInterface(VirtualInterface.authsg);
            url = "http://" + viIP.ToString() + "/vortex/logstring2.ashx";


            VortexLS2 flusher = new VortexLS2(url);
            flusher.AddUpdateParameter(1, "flush");
            flusher.SendRequest(false);
        }

        public bool CompareExpectedVsReceived(string generatedPayload, string serverPayload)
        {
            string[] serverFields = serverPayload.Split('|');
            string[] generatedFields = generatedPayload.Split('|');
            if (serverFields[0] == generatedFields[0] && generatedFields[2] == serverFields[2] && generatedFields[3] == serverFields[3])
            {
                //Keep a count of the totals we've seen over all time windows.
                runningCount += Convert.ToInt32(serverFields[2]);
                //@@@TODOWouldn't catch extra data if we happen to match the size during an accumulation... it would stop as a success... probably scan through inc logs and re-validate the total for safety.
                // Returns success if we're an exact match OR if our IDs are the same and the running count has added up to the expected count.
                return runningCount == this.count;
            }
            else
                return false;
        }
        public override bool CompareExpectedVsReceived(object generatedPayload, object serverPayload)
        {
            return CompareExpectedVsReceived((string)generatedPayload, (string)serverPayload);
        }

        public override void ResetValidationState()
        {
            runningCount = 0;
        }

        ~VortexEventtypeCount()
        {
            ReqRefCount--; //Release a log dependency
        }
    }        

    /// <summary>
    /// Used to validate debug traces if needed.
    /// </summary>
    public class VortexTraceListener : BaseXomListener
    {
        public static void StartTraceListener()
        {
            BaseXomListener.StartXomListener(VortexUtil.vortex_Component, "vortextrace", VortexUtil.vortex_Interface);
            ReqRefCount++;
        }

        public static void StopTraceListener()
        {
            BaseXomListener.StopXomListener(VortexUtil.vortex_Component, "vortextrace", VortexUtil.vortex_Interface);
            ReqRefCount--;
        }

        /// <summary>
        /// Traces - not going too hardcore on this one, just going
        /// to check that a string is contained, like an error code 
        /// for example.
        /// </summary>
        /// <param name="val"></param>
        /// <returns></returns>
        public static bool CheckIfContained(string val)
        {
            foreach (string s in IncomingXomLogs)
            {
                if (s.Contains(val))
                    return true;
            }
            return false;
        }
    }    
#endregion
}

