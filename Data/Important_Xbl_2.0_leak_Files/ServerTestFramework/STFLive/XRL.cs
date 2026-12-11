using System;
using System.Reflection;
using System.Net;
using System.Collections;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Utilities;

using xonline.common.service;

namespace ServerTestFramework.LiveService
{
    // Base class for front door data packages
    [StructLayout(LayoutKind.Sequential)]
    public class XRLPayload : WireData
    {
        public event EventHandler PreExecute = null; // Called right before the XRL is executed
        public event EventHandler OnExecute = null; // Called after this XRL gets executed

        public string CustomHeader = String.Empty;

        // These default values are used by derived classes to set certain fields;
        public XOService ServiceId = XOService.User_Account;
        public static ulong defaultUPuid = 0;
        public static ulong[] defaultUPuidArray = null;
        public static ulong defaultMPuid = 0x0009400000000000;
        public CSGInfo Slot;
        public bool ManualSlotSetup = false;		// If set, you will need to set up your own SGInfo slot
        public bool UseHttpAuth = false;
        public bool SetHttpHeader = true;
        public FDTransaction.Transports transport = FDTransaction.Transports.TCP;
        public bool IgnoreUDPReceive = false;

        // This data is to be filled in by the derived class when it calls Execute
        public HttpStatusCode httpStatus
        {
            get
            {
                return xAct.httpStatus;
            }
        }
        public uint XErr
        {
            get
            {
                return xAct.XErr;
            }
        }
        public uint XDelay
        {
            get
            {
                return xAct.XDelay;
            }
        }

        //User-friendly error status message
        public string ErrorStatusMessage
        {
            get
            {
                return "Http="+(int)httpStatus+": "+httpStatus+", XErr="+Global.XErrToString(XErr);
            }
        }

        protected string httpHeader;
        public FDTransaction xAct = new FDTransaction();

        [SubStatic]
        private string CachedHttpHeader = null;

        public XRLPayload()
        {
            if (GlobalFakeSG.FakeSG != null)
                Slot = GlobalFakeSG.FakeSG.GetSlot();

            // Because CSGInfo is declared as a struct, it doesn't need to be instantiated.  It already
            // exists by just the line "public CSGInfo Slot;" above.  By default, the user does not
            // exist.  This will be set in the PopulateSlot() method below, or if you call FakeSG.GetSlot().

            InitializeDefaults();
        }

        protected void DeepCloneTo(ref XRLPayload Dest)
        {
            Dest.PreExecute = this.PreExecute;
            Dest.OnExecute = this.OnExecute;

            if (this.CustomHeader != null)
            {
                Dest.CustomHeader = string.Copy(this.CustomHeader);
            }
            Dest.ServiceId = this.ServiceId;
            Dest.Slot = this.Slot.ShallowClone();
            Dest.ManualSlotSetup = this.ManualSlotSetup;
            Dest.UseHttpAuth = this.UseHttpAuth;
            if (this.httpHeader != null)
            {
                Dest.httpHeader = string.Copy(this.httpHeader);
            }
            Dest.xAct = (FDTransaction)this.xAct.DeepClone();
            if (this.CachedHttpHeader != null)
            {
                Dest.CachedHttpHeader = string.Copy(this.CachedHttpHeader);
            }
            if (this.CrapHeader != null)
            {
                Dest.CrapHeader = (byte[])this.CrapHeader.Clone();
            }
        }

        protected virtual void SetServices()
        {
            Slot.AddService(XOService.Tou);
            Slot.AddService(XOService.User_Account);
            Slot.AddService(XOService.Billing_Offering);
            Slot.AddService(XOService.Auto_Update);
            Slot.AddService(XOService.Base_Subscription);
        }

        // Initializes XRL to default values
        protected virtual void InitializeDefaults()
        {
            foreach (FieldInfo field in GetType().GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (field.GetCustomAttributes(typeof(XRLPayloadFldAttribute), false).Length == 1)
                {
                    XRLPayloadFldAttribute wireInfo = (XRLPayloadFldAttribute)field.GetCustomAttributes(typeof(XRLPayloadFldAttribute), false)[0];

                    if (wireInfo.IsMPuid)
                    {
                        field.SetValue(this, defaultMPuid);
                    }
                    else if (wireInfo.IsUPuid)
                    {
                        if (field.FieldType.IsArray)
                            field.SetValue(this, defaultUPuidArray);
                        else
                            field.SetValue(this, defaultUPuid);
                    }
                    else if (wireInfo.IsTitleId)
                    {
                        field.SetValue(this, 0xFFFE0000);
                    }
                    else if (wireInfo.IsTitleVersion)
                    {
                        field.SetValue(this, (uint)1);
                    }
                    else if (wireInfo.IsTier)
                    {
                        field.SetValue(this, (byte)3);
                    }
                }
            }
        }

        public virtual string GetDumpString()
        {
            string outputString;
            outputString = this.GetType().Name;
            outputString += " XErr:" + Global.XErrToString(XErr) + "  HTTP:" + httpStatus;
            return outputString;
        }

        public void Dump()
        {
            ConsoleX.WriteLine(CC.RED, GetDumpString());
        }

        protected virtual string GetServiceName()
        {
            return "";
        }

        byte[] CrapHeader;
        public virtual byte[] GenerateHttpHeader(IPEndPoint endPoint, MemoryStream reqStream)
        {
            StringBuilder sbURL;
            if (CachedHttpHeader == null)
            {
                sbURL = new StringBuilder();
                sbURL.Append("POST ");
                sbURL.Append(GetServiceName());
                sbURL.Append(" HTTP/1.0\r\n");
                sbURL.Append("Relja: true\r\n");  // This header was requested by SLamb to differentiate tools/tests and real clients
                sbURL.Append("Host: " + endPoint.ToString() + "\r\n");
                CachedHttpHeader = sbURL.ToString();
            }
            sbURL = new StringBuilder(CachedHttpHeader);
            sbURL.Append("Content-Type: xon/" + ((int)ServiceId).ToString("x") + "\r\n");
            sbURL.Append("User-Agent: " + ((int)ServiceId).ToString("x") + "/0.10.4715\r\n");
            sbURL.Append(CustomHeader);
            sbURL.Append("Content-Length: " + reqStream.Length + "\r\n\r\n");

            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();

            CrapHeader = AE.GetBytes(sbURL.ToString());
            return CrapHeader;
        }

        //XXX: OBSOLETE this to make people fix their XRLs
        protected virtual bool InternalExecute(LiveServer sServers, MemoryStream reqStream)
        {
            return InternalExecute(sServers.EPDefault, reqStream);
        }

        // Performs common execute functionality
        protected virtual bool InternalExecute(IPEndPoint endPoint, MemoryStream reqStream)
        {
            byte[] httpHeader;
            // We can potentially add header caching here. We'll do that later
            if (SetHttpHeader)            
                httpHeader = GenerateHttpHeader(endPoint, reqStream);
            else
                httpHeader = new byte[] { };
                   
            xAct.endPoint = endPoint;
            bool bRet = false;

            try
            {
                if (!ManualSlotSetup)
                    PopulateSlot(ref Slot);

                if (PreExecute != null)
                    PreExecute(this, null);

                xAct.transport = transport;
                if (transport == FDTransaction.Transports.UDP)
                {
                    xAct.IgnoreUDPReceive = IgnoreUDPReceive;
                    bRet = xAct.Execute(httpHeader, reqStream, ref Slot);
                }
                else
                {
                    bRet = xAct.Execute(httpHeader, reqStream, ref Slot, true, UseHttpAuth);
                }
            }
            catch (System.IO.IOException)
            {
                // I've commented this out because the TestBase handler really handles this in a better way -Relja
                //				Global.RO.Warn("IOException in " + GetType().Name + ".InternalExecute");
                throw;
            }
            catch (System.Net.Sockets.SocketException)
            {
                // I've commented this out because the TestBase handler really handles this in a better way -Relja
                //				Global.RO.Warn("SocketException in " + GetType().Name + ".InternalExecute");
                throw;
            }
            catch (System.InvalidCastException)
            {
                throw;
            }
            catch (Exception e)
            {
                Console.WriteLine("Something went wrong with the socket");
                Console.WriteLine(e.ToString());
                return false;
            }

            if (OnExecute != null)
                OnExecute(this, null);

            return bRet;
        }

        //Execute an XRL asynchronously.
        protected virtual IAsyncResult BeginInternalExecute(IPEndPoint endPoint, MemoryStream reqStream, 
                                                            AsyncCallback callback)
        {
            byte[] httpHeader;
            // We can potentially add header caching here. We'll do that later
            if (SetHttpHeader)
                httpHeader = GenerateHttpHeader(endPoint, reqStream);
            else
                httpHeader = new byte[] { };

            xAct.endPoint = endPoint;

            try
            {
                if (!ManualSlotSetup)
                    PopulateSlot(ref Slot);

                if (PreExecute != null)
                    PreExecute(this, null);

                xAct.transport = transport;
                if (transport == FDTransaction.Transports.UDP)
                {                    
                    xAct.IgnoreUDPReceive = true;
                    return xAct.BeginExecute(httpHeader, reqStream, ref Slot, true, false, callback, this);
                }
                else
                {
                    return xAct.BeginExecute(httpHeader, reqStream, ref Slot, true, UseHttpAuth, callback, this);
                }
            }
            catch (System.IO.IOException)
            {
                // I've commented this out because the TestBase handler really handles this in a better way -Relja
                //				Global.RO.Warn("IOException in " + GetType().Name + ".InternalExecute");
                throw;
            }
            catch (System.Net.Sockets.SocketException)
            {
                // I've commented this out because the TestBase handler really handles this in a better way -Relja
                //				Global.RO.Warn("SocketException in " + GetType().Name + ".InternalExecute");
                throw;
            }
            catch (System.InvalidCastException)
            {
                throw;
            }
            catch (Exception e)
            {
                Console.WriteLine("Something went wrong with the socket");
                Console.WriteLine(e.ToString());
                throw;
            }
        }

        //Call this to retrieve the result of an asynchronous call.
        protected bool EndInternalExecute(IAsyncResult ar) {
            bool bRet = xAct.EndExecute(ar);
            if (OnExecute != null)
                OnExecute(this, null);

            return bRet;
        }

        virtual protected void ReadResponse(MemoryStream responseStream)
        {
            throw new Exception("The server returned " + responseStream.Length + " bytes, but you are ignoring them. Make sure you override ReadResponse");
        }

        virtual public bool ExecuteSafe()
        {
            bool b = Execute();
            if (!b)
            {
                UnexpectedXRLTestResultException e = new UnexpectedXRLTestResultException(this.GetDumpString());
                e.xrl = this;
                throw e;
            }
            return b;
        }

        virtual public bool Execute()
        {
            throw new Exception("XrlPayload.Execute not provided for type " + ToString());
        }

        virtual public bool Execute(LiveServer sServer)
        {
            return Execute(sServer.EPDefault);
        }

        // This standard execute works well for most cases
        virtual public bool Execute(IPEndPoint endPoint)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)))
                {
                    if (xAct.ResponseContents.Length > 0)
                        ReadResponse(new MemoryStream(xAct.ResponseContents));
                    uRet = true;
                }
            }

            return uRet;
        }

        /// <summary>
        /// Verifies that the specified call failed, and that the returned error matches the expected code. 
        /// This behavior can be overriden to not check for an explicit error code
        /// 
        /// This function will also set ResultCode as needed
        /// </summary>
        public bool TestNegative(uint expectedCode)
        {
            if (httpStatus != HttpStatusCode.OK)
            {
                if (XErr == expectedCode)
                {
                    return true;
                }
            }

            Dump();
            return false;
        }

        // populate the slot that this XRL object already owns and set the manual
        // slot population option to override population later on during execution
        public virtual void ManualPopulateSlot()
        {
            PopulateSlot(ref Slot);
            ManualSlotSetup = true;
        }

        // Populates FakeSG slot information (machine and user PUIDs)
        public virtual void PopulateSlot(ref CSGInfo slot)
        {
            this.SetServices();

            // By default, let's say the user exists.  Tests can override this variable if necessary.
            Slot.UserExists = 1;

            XRLPayloadFldAttribute defaultAttribute = new XRLPayloadFldAttribute();

            foreach (FieldInfo field in GetType().GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                XRLPayloadFldAttribute wireInfo = defaultAttribute;
                if (field.GetCustomAttributes(typeof(XRLPayloadFldAttribute), false).Length == 1)
                    wireInfo = (XRLPayloadFldAttribute)field.GetCustomAttributes(typeof(XRLPayloadFldAttribute), false)[0];

                if (wireInfo.IsMPuid)
                {
                    slot.machinePuid = (ulong)field.GetValue(this);
                }
                else if (wireInfo.IsUPuid)
                {
                    if (field.FieldType.IsArray)
                    {
                        ulong[] ul = (ulong[])field.GetValue(this);
                        if (ul == null)
                        {
                            slot.userPuid0 = 0;
                            slot.userPuid1 = 0;
                            slot.userPuid2 = 0;
                            slot.userPuid3 = 0;
                        }
                        else
                        {
                            slot.userPuid0 = ul[0];
                            slot.userPuid1 = ul[1];
                            slot.userPuid2 = ul[2];
                            slot.userPuid3 = ul[3];

                        }
                    }
                    else
                    {
                        slot.userPuid0 = (ulong)field.GetValue(this);
                    }
                }
                else if (wireInfo.IsTitleId)
                {
                    slot.titleId = (uint)field.GetValue(this);
                }
                else if (wireInfo.IsTitleVersion)
                {
                    slot.titleVersion = (uint)field.GetValue(this);
                }
                else if (wireInfo.IsCountryId)
                {
                    slot.userFlag0 = (uint)((byte)field.GetValue(this) << 8);
                }
                else if (wireInfo.IsTier)
                {
                    slot.SetTier(0, (byte)(field.GetValue(this)));
                }
            }
        }

        public static void SetFlag(byte flag, bool set, ref byte value)
        {
            if (set == true)
                value = (byte)(value | flag);
            else
                value = (byte)(value & ~flag);
        }

        public static void SetFlag(ushort flag, bool set, ref ushort value)
        {
            if (set == true)
                value = (ushort)(value | flag);
            else
                value = (ushort)(value & ~flag);
        }

        public static bool IsFlagSet(byte flag, byte value)
        {
            return ((flag & value) == flag);
        }

        public static bool IsFlagSet(ushort flag, ushort value)
        {
            return ((flag & value) == flag);
        }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class XRLPayloadFldAttribute : WireInfoAttribute
    {
        public bool IsMPuid = false;
        public bool IsUPuid = false;
        public bool IsTitleId = false;
        public bool IsTitleVersion = false;
        public bool IsCountryId = false;
        public bool IsTier = false;
    }

    /// <summary>
    /// This class provides and easy generic way to link an XRL Payload object
    /// with a corresponding XRLObject2 request.  When executing, the request 
    /// object will automatically be serialized and transmitted.  
    /// </summary>
    /// <typeparam name="XRLObject2RequestType">A XRLObject2 request object to base the payload on</typeparam>
    /// <remarks>
    /// The ReadResponse method must be overridden to use this class otherwise 
    /// an exception will be thrown during execution.
    /// </remarks>
    [WireDataInfo(Serialize=false)]
    public class XRLPayload<XRLObject2RequestType> : XRLPayload
        where XRLObject2RequestType : XRLObject2, new()
    {
        private XRLObject2 XRLObject2Request;
        /// <summary>
        /// The request object that will be serialized and transmitted for this payload
        /// </summary>
        public XRLObject2RequestType Request
        {
            get { return (XRLObject2RequestType)XRLObject2Request; }
        }

        /// <summary>
        /// Execute this request using the appropriate request type and reads
        /// the response as appropriate
        /// </summary>
        /// <param name="endPoint">The endpoint against which to execute the request</param>
        /// <returns>True if the request was successfull, false otherwise.</returns>
        public override bool Execute(IPEndPoint endPoint)
        {
            MemoryStream reqStream = new MemoryStream(512);
            Request.WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)))
                {
                    if (xAct.ResponseContents.Length > 0)
                        ReadResponse(new MemoryStream(xAct.ResponseContents));
                    uRet = true;
                }
            }

            return uRet;
        }

        //internal workings
        public XRLPayload()
        {
            XRLObject2Request = new XRLObject2RequestType();
        }

        protected override string GetServiceName()
        {
            if (Request.Xrl == null || Request.Xrl.Length == 0)
            {
                Global.RO.Debug("GetServiceName() warning: Request of type " + Request.GetType().ToString() + " returned an empty Xrl.");
            }

            return Request.Xrl;
        }

        public override void PopulateSlot(ref CSGInfo slot)
        {
            this.SetServices();

            // By default, let's say the user exists.  Tests can override this variable if necessary.
            Slot.UserExists = 1;

            XRLPayloadFldAttribute defaultAttribute = new XRLPayloadFldAttribute();

            foreach (FieldInfo field in Request.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                XRLPayloadFldAttribute wireInfo = defaultAttribute;
                if (field.GetCustomAttributes(typeof(XRLPayloadFldAttribute), false).Length == 1)
                    wireInfo = (XRLPayloadFldAttribute)field.GetCustomAttributes(typeof(XRLPayloadFldAttribute), false)[0];

                if (wireInfo.IsMPuid)
                {
                    slot.machinePuid = (ulong)field.GetValue(Request);
                }
                else if (wireInfo.IsUPuid)
                {
                    if (field.FieldType.IsArray)
                    {
                        ulong[] ul = (ulong[])field.GetValue(Request);
                        if (ul == null)
                        {
                            slot.userPuid0 = 0;
                            slot.userPuid1 = 0;
                            slot.userPuid2 = 0;
                            slot.userPuid3 = 0;
                        }
                        else
                        {
                            slot.userPuid0 = ul[0];
                            slot.userPuid1 = ul[1];
                            slot.userPuid2 = ul[2];
                            slot.userPuid3 = ul[3];

                        }
                    }
                    else
                    {
                        slot.userPuid0 = (ulong)field.GetValue(Request);
                    }
                }
                else if (wireInfo.IsTitleId)
                {
                    slot.titleId = (uint)field.GetValue(Request);
                }
                else if (wireInfo.IsTitleVersion)
                {
                    slot.titleVersion = (uint)field.GetValue(Request);
                }
                else if (wireInfo.IsCountryId)
                {
                    slot.userFlag0 = (uint)((byte)field.GetValue(Request) << 8);
                }
                else if (wireInfo.IsTier)
                {
                    slot.SetTier(0, (byte)(field.GetValue(Request)));
                }
            }
        }
    }

    /// <summary>
    /// This class provides and easy generic way to link an XRL Payload object
    /// with corresponding XRLObject2 request and response objects.  When 
    /// executing, the request object will automatically be serialized and 
    /// transmitted.  If the request is successfull, the response will be read
    /// and parsed into the response object
    /// </summary>
    /// <typeparam name="XRLObject2RequestType">An XRLObject2 request object to base the payload on</typeparam>
    /// <typeparam name="XRLObject2ResponseType">An XRLObject2 response object to base the response on</typeparam>
    public class XRLPayload<XRLObject2RequestType, XRLObject2ResponseType> : XRLPayload<XRLObject2RequestType>
        where XRLObject2RequestType : XRLObject2, new()
        where XRLObject2ResponseType : XRLObject2, new()
    {
        private XRLObject2 XRLObject2Response = null;
        /// <summary>
        /// The response object that the response data will be read into after execution
        /// </summary>
        public XRLObject2ResponseType Response
        {
            get { return (XRLObject2ResponseType)XRLObject2Response; }
        }

        /// <summary>
        /// Reads the response from memory into an instance of our custom response object
        /// </summary>
        /// <param name="responseStream">The response data to read into the object</param>
        protected override void ReadResponse(MemoryStream responseStream)
        {
            XRLObject2Response = new XRLObject2ResponseType();

            if (responseStream != null)
            {
                Response.ReadStream(responseStream);
            }
        }
    }

    /// <summary>
    /// This class provides and easy generic way to link an XRL Payload object
    /// with corresponding XRLObject2 request and response for any API which 
    /// accepts multiple requests in a single request stream.  When executing 
    /// the request objects will automatically be serialized into the request 
    /// stream sequentially.  If the request is successful, the response stream
    /// will be read into an array of corresponding response objects.
    /// </summary>
    /// <typeparam name="XRLObject2RequestType">An XRLObject2 request object to base the payload on</typeparam>
    /// <typeparam name="XRLObject2ResponseType">An XRLObject2 response object to base the response on</typeparam>
    public class XRLPayloads<XRLObject2RequestType, XRLObject2ResponseType> : XRLPayload
        where XRLObject2RequestType : XRLObject2, new()
        where XRLObject2ResponseType : XRLObject2, new()
    {
        /// <summary>
        /// A delegate object used to retrieve some non-static properties from
        /// the request object type that are required to make the request
        /// </summary>
        private XRLObject2RequestType requestObj = null;

        /// <summary>
        /// An array of request objects to send to the server
        /// </summary>
        public XRLObject2RequestType[] Requests = null;
        public XRLObject2ResponseType[] Responses = null;

        //internal workings
        public XRLPayloads()
            : this(0)
        {
        }

        public XRLPayloads(Int32 numRequests)
        {
            Requests = new XRLObject2RequestType[numRequests];
            requestObj = new XRLObject2RequestType();
        }

        protected override string GetServiceName()
        {
            if (requestObj.Xrl == null || requestObj.Xrl.Length == 0)
            {
                Global.RO.Debug("GetServiceName() warning: Request of type " + requestObj.GetType().ToString() + " returned an empty Xrl.");
            }

            return requestObj.Xrl;
        }

        /// <summary>
        /// Writes each of the request objects into the request stream
        /// </summary>
        /// <param name="binaryWriter"></param>
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            if (Requests != null && Requests.Length > 0)
            {
                foreach (XRLObject2RequestType request in Requests)
                {
                    request.WriteStream(binaryWriter);
                }
            }
        }

        /// <summary>
        /// Reads the response from memory into an array of response objects.
        /// There should be one response object for each request object.
        /// </summary>
        /// <param name="responseStream">The response data</param>
        protected override void ReadResponse(MemoryStream responseStream)
        {
            Responses = new XRLObject2ResponseType[Requests.Length];

            if (responseStream != null)
            {
                Int32 index = 0;
                while (responseStream.Position != responseStream.Length)
                {
                    if (index > Requests.Length)
                    {
                        Global.RO.Warn("More responses returned than requested.");
                    }
                    Responses[index] = new XRLObject2ResponseType();
                    Responses[index].ReadStream(responseStream);
                    index++;
                }
            }
        }
    }
}
