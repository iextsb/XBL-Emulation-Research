using ServerTestFramework.LiveService.Auth.Asn;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary> Thrown for KdcClient errors. </summary>
    public class KdcClientException: System.Exception
    {
        public KdcClientException() {}
        public KdcClientException(string msg): base(msg) {}
        public KdcClientException(string msg, System.Exception e): base(msg, e) {}
    };

    /// <summary> Wrapper for making requests to and retrieving responses from Xmacs, Askdc, and Xkdc. </summary>
    public class KdcClient
    {
        //Current client type.  Requests and replies will be created and parsed based on the current value of this.
        public AuthContext.ClientTypes CurrentClientType;

        public bool RetryLostPackets=true;  //retry requests that don't get a response
        public bool DecryptReplies=true; //attempt to decrypt reply bodies
        public bool DecryptTickets=true; //attempt to decrypt tickets in replies
        public bool VerifyReplyBasics=true; //verify the bacic fields common to all replies

        public static bool VerboseOutput=false; //writes out details of every request and reply and error

        // -- xmacs stuff

        //most recent xmacs request and reply, and final output to be carried over to the askdc
        public XmacsGenericRequest XmacsRequest;
        public XmacsGenericReply XmacsReply;
        public XmacsGenericReplyOutput XmacsOutput;
        public KerberosError XmacsError;

        //nonces used for the xmacs requests
        public uint []XmacsNOnces=new uint[6];
        public uint XmacsNOncesUsed;

        //xmacs timeout setting
        public static int DefaultXmacsTimeoutTimeInMs=4000;
        public int XmacsTimeoutTimeInMs=DefaultXmacsTimeoutTimeInMs;

        //whether to throw an exception if an xmacs reply is a kerberos error
        public bool XmacsThrowOnKerberosError=true;

        // -- askdc stuff

        //most recent askdc request and reply, and output to be carried over for re-use by askdc or for use by xkdc
        public AskdcGenericRequest AskdcRequest;
        public AskdcGenericReply AskdcReply;
        public AskdcGenericReplyOutput AskdcOutput;
        public KerberosError AskdcError;

        //askdc timeout setting
        public static int DefaultAskdcTimeoutTimeInMs=2000;
        public int AskdcTimeoutTimeInMs=DefaultAskdcTimeoutTimeInMs;

        //delegate for handling preauth required error, for echo (set to null to disable handling and treat as a normal error)
        public delegate void AskdcPreauthRequiredErrorDelegate(ref AskdcGenericRequest askdcRequestToChange, KerberosError askdcReplyError);
        public AskdcPreauthRequiredErrorDelegate AskdcPreauthRequiredErrorHandler=DefaultAskdcPreauthRequiredErrorHandler;

        public KerberosError AskdcEchoError=null; //most recent echo error response
        public static bool DecryptEchoPreauth=true; //decrypt echo preauths

        //whether to throw an exception if an askdc reply is a kerberos error (other than echo unless echo handling is disabled)
        public bool AskdcThrowOnKerberosError=true;

        // -- xkdc stuff

        //most recent xkdc request and reply, and output from the reply
        public XkdcGenericRequest XkdcRequest;
        public XkdcGenericReply XkdcReply;
        public XkdcGenericReplyOutput XkdcOutput;
        public KerberosError XkdcError;

        //nonces used for the xkdc requests
        public uint []XkdcNOnces=new uint[6];
        public uint XkdcNOncesUsed;

        //xkdc timeout setting
        public static int DefaultXkdcTimeoutTimeInMs=2000;
        public int XkdcTimeoutTimeInMs=DefaultXkdcTimeoutTimeInMs;

        //whether to throw an exception if an xkdc reply is not a kerberos error, but the overall hr result from the xbox preauth indicates failure
        public bool XkdcThrowOnOverallHRFailure=true;

        //whether to throw an exception if an xkdc reply is a kerberos error
        public bool XkdcThrowOnKerberosError=true;

        //null means "default expectations", else this overrides expectations.
        public bool? ExpectXkdcServiceAddressFailed=null; //only relevent to request versions 6+.  
        public bool? ExpectXkdcValidTicket=null;

        // -- internals

        protected System.Net.Sockets.Socket socket=new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Dgram, System.Net.Sockets.ProtocolType.Udp);

        private static int lastBoundPort=1025;
        public static int []BlacklistedPorts=new int[]{88, 464, 1900, 22528, 53249}; //windows has problems with kerberos stuff happening on these

        private bool isEchoRetry=false;

        protected static ServerTestFramework.Report ro=new ServerTestFramework.Report("KDC");

        // --
        public static KdcClient CreateForClientType(AuthContext.ClientTypes clientType)
        {
            if (clientType == AuthContext.ClientTypes.Xenon) //xbox360
            {
                return new KdcClientXbox360();
            }
            else if (clientType == AuthContext.ClientTypes.Panorama) //PC
            {
                return new KdcClientPC();
            }
            else if (clientType == AuthContext.ClientTypes.Xbox || clientType == AuthContext.ClientTypes.XenonBackCompat) //xbox1
            {
                return new KdcClientXbox1();
            }
            else
            {
                throw new System.Exception("Unknown client type: " + clientType);
            }
        }

        public KdcClient(AuthContext.ClientTypes initialClientType)
        {
            CurrentClientType=initialClientType;
        }

        // -- Xmacs

        /// <summary>Indicates if this client has completed an Xmacs request</summary>
        public bool SignedInXmacs
        {
            get { return XmacsOutput != null; }
        }

        /// <summary> Clears out any stored xmacs data. </summary>
        public void ClearXmacs()
        {
            XmacsRequest=null;
            XmacsReply=null;
            XmacsOutput=null;
            XmacsError=null;
            XmacsNOncesUsed=0;
        }

        /// <summary> This creates a new XmacsRequest and sets SetDefaults for it.  If an xmacs request had already been done and not cleared, the previously created machine will be reset instead. </summary>
        public void CreateXmacsRequest()
        {
            //save previous request input (if any) for reset and clear
            XmacsGenericRequestInput prevMachineInput=null;
            if (XmacsRequest!=null)
            {
                prevMachineInput=XmacsRequest.Input;
            }
            ClearXmacs();

            //setup new request
            XmacsRequest=XmacsGenericRequest.CreateForClientType(CurrentClientType);
            if (prevMachineInput==null)
            {
                XmacsRequest.Input.SetDefaults();
            }
            else
            {
                XmacsRequest.Input.SetResetDefaults(prevMachineInput);
            }
        }

        /// <summary> Parses an xmacs reply from ASN. </summary>
        public void SetXmacsReply(AsnValueBase asn)
        {
            XmacsReply=null;
            XmacsOutput=null;

            //check for error
            XmacsError=KerberosError.CreateFromAsnIfError(asn);
            if (XmacsError!=null)
            {
                if (VerboseOutput)
                {
                    ro.Debug("Xmacs Error Reply:\n"+XmacsError);
                }

                if (XmacsThrowOnKerberosError)
                {
                    throw new KerberosErrorException(XmacsError, "Xmacs reply was an error."+(XmacsError.ErrorCode!=null?" ("+((KerbErrCode)XmacsError.ErrorCode.Int64).ToString()+")":""));
                }
                else
                {
                    return;
                }
            }

            //set
            XmacsReply=XmacsGenericReply.CreateFromAsnForClientType(asn, CurrentClientType);

            //now decrypt the reply
            if (DecryptReplies || DecryptTickets)
            {
                byte []ticketKey=null;
                if (DecryptTickets)
                {
                    ticketKey=ServiceKeys.Key_XmacsTicket;
                }

                byte []sessionKey=null;
                if (DecryptReplies)
                {
                    sessionKey=XmacsRequest.Input.Key;
                }

                //try all nonces
                bool decryptSuccess=false;
                for (int i=0; i<XmacsNOncesUsed; ++i)
                {
                    decryptSuccess=XmacsReply.Decrypt(sessionKey, ticketKey, XmacsNOnces[i]);
                    if (decryptSuccess)
                    {
                        break;
                    }
                }

                if (!decryptSuccess)
                {
                    ro.Warn("Failed to completely decrypt xmacs reply, after trying all "+XmacsNOncesUsed+" nonce(s).");
                }
            }

            XmacsOutput=XmacsReply.Output;

            if (VerboseOutput)
            {
                ro.Debug("Xmacs Reply:\n"+XmacsReply);
            }

            if (VerifyReplyBasics)
            {
                XmacsReply.VerifyBasics();
            }

            if (XmacsOutput==null)
            {
                throw new KdcClientException("XmacsOutput could not be set from the reply (decrypt failed?).");
            }
        }

        /// <summary> Synchronously sends and receieves the xmacs request and stores the reply. </summary>
        public void ExecuteXmacs(bool prepareRequest)
        {
            //fix up the request if needed
            if (XmacsRequest==null)
            {
                CreateXmacsRequest();
                prepareRequest=true;
            }


            //send and receieve the request, retrying as needed
            AsnValueBase asn=SendAndReceiveWithRetries("Xmacs("+XmacsRequest.Input.ConsoleId+")", XmacsRequest, XmacsNOnces, ref XmacsNOncesUsed, prepareRequest, XmacsTimeoutTimeInMs);

            SetXmacsReply(asn);
        }

        // -- Askdc

        /// <summary>Indicates if this client has completed an Askdc request</summary>
        public bool SignedInAskdc
        {
            get { return AskdcOutput != null; }
        }

        /// <summary> Clears out any stored askdc data. </summary>
        public void ClearAskdc()
        {
            AskdcRequest=null;
            AskdcReply=null;
            AskdcOutput=null;
            AskdcError=null;
            AskdcEchoError=null;
        }

        /// <summary> This creates a new AskdcRequest and sets defaults for it.  If there is a previous askdc ticket it will be carried over into this request.  If no xmacs output exists an xmacs request will be executed. </summary>
        public void CreateAskdcMachineRequest()
        {
            //do xmacs if needed
            if (XmacsOutput==null)
            {
                ExecuteXmacs(true);
            }

            //store information from the previous response (if any)
            Kerberos.Ticket prevTicket=null;
            byte []sessionKey=null;
            if (AskdcOutput!=null)
            {
                prevTicket=AskdcOutput.Ticket;
                sessionKey=AskdcOutput.SessionKey;
            }

            KerberosError previousEchoError=AskdcEchoError; //keep echo error to re-use for the request chain

            //
            ClearAskdc();
            AskdcEchoError=previousEchoError;

            AskdcRequest=AskdcGenericRequest.CreateForClientType(CurrentClientType);
            AskdcRequest.Input.SetMachineDefaults(XmacsOutput, sessionKey, prevTicket);
            if (AskdcEchoError!=null)
            {
                AskdcRequest.Input.SetEchoPreauth(AskdcEchoError, false); //this will just result in storing the bytes, the process right now won't have the decrypted structure as part of the request
            }

            //for xbox360, take the cert from the xmacs request and add that to the input if we have it, so that duplicate console IDs will be distinguishable.
            if (CurrentClientType==AuthContext.ClientTypes.Xenon)
            {
                if (XmacsRequest!=null && XmacsRequest.Input!=null && XmacsRequest.Input is XmacsXbox360RequestInput)
                {
                    AskdcRequest.Input.ConsoleCert=((XmacsXbox360RequestInput)XmacsRequest.Input).FindConsoleCertificateInPreauths();
                }
            }
        }

        /// <summary> This creates a new AskdcRequest and sets defaults for it.  If there is a previous askdc ticket it will be carried over into this request. </summary>
        public void CreateAskdcUserRequest(KdcUser user)
        {
            //create user if it is empty
            if (user==null)
            {
                user=new KdcUser();
            }

            if (user.UserID==0)
            {
                user.CreateUser();
            }

            //store information from the previous response (if any)
            Kerberos.Ticket prevTicket=null;
            byte []sessionKey=null;
            if (AskdcOutput!=null)
            {
                prevTicket=AskdcOutput.Ticket;
                sessionKey=AskdcOutput.SessionKey;
            }

            KerberosError previousEchoError=AskdcEchoError; //keep echo error to re-use for the request chain

            //
            ClearAskdc();

            if (CurrentClientType!=AuthContext.ClientTypes.Panorama) //our KDC doesn't handle echos with pc users correctly yet.  Remove this once it does.
            {
                AskdcEchoError=previousEchoError;
            }

            AskdcRequest=AskdcGenericRequest.CreateForClientType(CurrentClientType);
            AskdcRequest.Input.SetUserDefaults(user, sessionKey, prevTicket);
            if (AskdcEchoError!=null)
            {
                AskdcRequest.Input.SetEchoPreauth(AskdcEchoError, false); //this will just result in storing the bytes, the process right now won't have the decrypted structure as part of the request
            }
        }

        /// <summary> Parses an askdc reply from ASN. </summary>
        public void SetAskdcReply(AsnValueBase asn)
        {
            AskdcReply=null;
            AskdcOutput=null;
            AskdcError=null;

            //check for error.  we expect preauth required and handle that specially
            KerberosError err=KerberosError.CreateFromAsnIfError(asn);
            if (err!=null)
            {
                if (VerboseOutput)
                {
                    ro.Debug("Askdc Error Reply:\n"+err);
                }

                if (AskdcPreauthRequiredErrorHandler!=null && err.ErrorCode.Int64==(long)KerbErrCode.KDC_ERR_PREAUTH_REQUIRED && !isEchoRetry)
                {
                    //update request for echo preauth
                    AskdcEchoError=err;
                    AskdcPreauthRequiredErrorHandler(ref AskdcRequest, err);

                    //try it again now that echo has been set
                    try
                    {
                        isEchoRetry=true;
                        ExecuteAskdc(false);
                    }
                    finally
                    {
                        isEchoRetry=false;
                    }
                    return;
                }

                //it's actually an error (or an echo error and handling was disabled)
                AskdcError=err;
                if (AskdcThrowOnKerberosError)
                {
                    throw new KerberosErrorException(err, "Askdc reply was an error."+(err.ErrorCode!=null?" ("+((KerbErrCode)err.ErrorCode.Int64).ToString()+")":""));
                }
                else
                {
                    return;
                }
            }

            //set and decrypt
            AskdcReply=AskdcGenericReply.CreateFromAsnForClientType(asn, CurrentClientType);

            //now decrypt the reply
            if (DecryptReplies || DecryptTickets)
            {
                byte []ticketKey=null;
                if (DecryptTickets)
                {
                    ticketKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_KdcXboxCom);
                }

                byte []sessionKey=null;
                if (DecryptReplies)
                {
                    sessionKey=AskdcRequest.Input.CompoundKey??AskdcRequest.Input.IndividualKey;
                }

                //try all nonces
                bool decryptSuccess=AskdcReply.Decrypt(sessionKey, ticketKey);
                if (!decryptSuccess)
                {
                    ro.Warn("Failed to completely decrypt askdc reply, after trying all "+XmacsNOncesUsed+" nonce(s).");
                }
            }

            AskdcOutput=AskdcReply.Output;

            if (VerboseOutput)
            {
                ro.Debug("Askdc Reply:\n"+AskdcReply);
            }

            if (VerifyReplyBasics)
            {
                AskdcReply.VerifyBasics();
            }

            if (AskdcOutput==null || AskdcOutput.SessionKey==null)
            {
                throw new KdcClientException("AskdcOutput could not be fully set from the reply (decrypt failed?).");
            }
        }

        /// <summary> Synchronously sends and receieves the askdc request and stores the reply. </summary>
        public void ExecuteAskdc(bool prepareRequest)
        {
            //fix up the request if needed
            if (AskdcRequest==null)
            {
                CreateAskdcMachineRequest();
                prepareRequest=true;
            }

            //send and receieve the request, retrying as needed
            uint []nonces=new uint[6];
            uint nonceCount=0;
            AsnValueBase asn=SendAndReceiveWithRetries("Askdc("+AskdcRequest.Input.ConsoleOrUserName+")", AskdcRequest, nonces, ref nonceCount, prepareRequest, AskdcTimeoutTimeInMs);

            SetAskdcReply(asn);
        }

        //The default way to handle preauth-required (echo) errors from the askdc
        public static void DefaultAskdcPreauthRequiredErrorHandler(ref AskdcGenericRequest askdcRequestToChange, KerberosError askdcReplyError)
        {
            askdcRequestToChange.Input.SetEchoPreauth(askdcReplyError, DecryptEchoPreauth);
            askdcRequestToChange.SetRequest();
            askdcRequestToChange.ConstructRequest();
        }

        // -- Xkdc

        /// <summary>Indicates if this client has completed an Xkdc request</summary>
        public bool SignedInXkdc
        {
            get { return XkdcOutput != null; }
        }

        /// <summary> Clears out any stored xkdc data. </summary>
        public void ClearXkdc()
        {
            XkdcRequest=null;
            XkdcReply=null;
            XkdcOutput=null;
            XkdcError=null;
            XkdcNOncesUsed=0;
        }

        /// <summary> This creates a new XkdcRequest and sets SetDefaults for it. </summary>
        public void CreateXkdcRequest()
        {
            if (AskdcOutput==null)
            {
                ExecuteAskdc(true);
            }

            ClearXkdc();
            XkdcRequest=XkdcGenericRequest.CreateForClientType(CurrentClientType);
            XkdcRequest.Input.SetDefaults(AskdcOutput);
        }

        /// <summary> Parses an xkdc reply from ASN. </summary>
        public void SetXkdcReply(AsnValueBase asn)
        {
            XkdcReply=null;
            XkdcOutput=null;

            //check for error
            XkdcError=KerberosError.CreateFromAsnIfError(asn);
            if (XkdcError!=null)
            {
                if (VerboseOutput)
                {
                    ro.Debug("Xkdc Error Reply:\n"+XkdcError);
                }

                if (XkdcThrowOnKerberosError)
                {
                    throw new KerberosErrorException(XkdcError, "Xkdc reply was an error."+(XkdcError.ErrorCode!=null?" ("+((KerbErrCode)XkdcError.ErrorCode.Int64).ToString()+")":""));
                }
                else
                {
                    return;
                }
            }

            //set
            XkdcReply=XkdcGenericReply.CreateFromAsnForClientType(asn, CurrentClientType);

            //now decrypt the reply
            if (DecryptReplies || DecryptTickets)
            {
                byte []ticketKey=null;
                if (DecryptTickets)
                {
                    ticketKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_SG, "sg", "site1");
                }

                byte []sessionKey=null;
                if (DecryptReplies)
                {
                    sessionKey=XkdcRequest.Input.Key;
                }

                //try all nonces
                bool decryptSuccess=false;
                for (int i=0; i<XkdcNOncesUsed; ++i)
                {
                    decryptSuccess=XkdcReply.Decrypt(sessionKey, ticketKey, XkdcNOnces[i]);
                    if (decryptSuccess)
                    {
                        break;
                    }
                }

                if (!decryptSuccess)
                {
                    ro.Warn("Failed to completely decrypt xkdc reply, after trying all "+XkdcNOncesUsed+" nonce(s).");
                }
            }

            XkdcOutput=XkdcReply.Output;

            if (VerboseOutput)
            {
                ro.Debug("Xkdc Reply:\n"+XkdcReply);
            }

            if (VerifyReplyBasics)
            {
                XkdcReply.VerifyBasics();

                if (XkdcRequest!=null && XkdcRequest.Input!=null && XkdcOutput!=null && XkdcReply!=null)
                {
                    bool gotTicket=(XkdcOutput.ServiceName[1].ToLower()!="site0");
                    bool isAutoDiscover=(XkdcRequest.Input.AutoDiscoverServices!=0);
                    AuthClientBase.VerifyXkdcResponseCommon(XkdcRequest.Input.GetServiceRequestVersion(), XkdcReply.ReplyWasServiceAddressFailure, gotTicket, ExpectXkdcServiceAddressFailed, XkdcOutput.Hr, XkdcOutput.HrUser, isAutoDiscover, ExpectXkdcValidTicket);
                }
            }

            //throw on service result error
            if (XkdcThrowOnOverallHRFailure && XkdcOutput!=null && XkdcOutput.Hr!=0)
            {
                throw new KdcClientException("Overall HR in the Xkdc reply is an error: 0x"+XkdcOutput.Hr.ToString("X"));
            }

            if (XkdcOutput==null || XkdcOutput.SessionKey==null)
            {
                throw new KdcClientException("XkdcOutput could not be fully set from the reply (decrypt failed?).");
            }
        }

        /// <summary> Synchronously sends and receieves the xkdc request and stores the reply. </summary>
        public void ExecuteXkdc(bool prepareRequest)
        {
            //fix up the request if needed
            if (XkdcRequest==null)
            {
                CreateXkdcRequest();
                prepareRequest=true;
            }

            //send and receieve the request, retrying as needed
            AsnValueBase asn=SendAndReceiveWithRetries("Xkdc("+XkdcRequest.Input.ConsoleId+")", XkdcRequest, XkdcNOnces, ref XkdcNOncesUsed, prepareRequest, XkdcTimeoutTimeInMs);

            SetXkdcReply(asn);
        }

        /// <summary> Returns whether the last xkdc reply had services on other sites, or true if we haven't done anything yet. </summary>
        public bool XkdcResultHasMoreSites()
        {
            if (XkdcOutput==null) //no response yet, so return that there are more to do
            {
                return true;
            }

            if (XkdcOutput.Hr!=0 || XkdcOutput.ServiceResults==null) //if the response was bad, do no more
            {
                return false;
            }

            //search services
            foreach (XkdcGenericReplyOutput.ServiceResult service in XkdcOutput.ServiceResults)
            {
                if (service.Hr==1) //1 means the service is on another site
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary> Updates the current xkdc request to only request services that previously returned as being on a different site.  If no request is set, sets a new default one. </summaryP
        public void SetXkdcRequestForNextSite()
        {
            if (XkdcRequest==null)
            {
                CreateXkdcRequest();
            }

            if (XkdcOutput==null || XkdcOutput.ServiceResults==null)
            {
                return;
            }

            //find all services that return as being on a different site
            System.Collections.Generic.List<uint> servicesWithHR1=new System.Collections.Generic.List<uint>();
            foreach (XkdcGenericReplyOutput.ServiceResult service in XkdcOutput.ServiceResults)
            {
                if (service.Hr==1)
                {
                    servicesWithHR1.Add(service.Service);
                }
            }

            //now update the request for the new set of services
            XkdcRequest.Input.SetServices(servicesWithHR1.ToArray());
            XkdcRequest.Input.PrepareForResend();
            XkdcNOncesUsed=0;
        }

        // -- common

        //Synchronously sends and receieves a request and returns the reply
        public AsnValueBase SendAndReceiveWithRetries(string description, KerberosRequestWithInput req, uint []nonceList, ref uint nonceCount, bool rebuildRequest, int timeoutInMs)
        {
            //send and receieve the request, retrying as needed
            int maxTries=1;
            if (RetryLostPackets)
            {
                maxTries=6;
            }

            nonceCount=0;
            byte []replyBytes=null;
            for (int tryNum=0; tryNum<maxTries; ++tryNum)
            {
                //update nonce if needed and store off that we tried that nonce, and rebuild the request
                if (tryNum>0 && rebuildRequest)
                {
                    req.Input.PrepareForResend();
                }

                if (rebuildRequest)
                {
                    req.Input.GeneratePreauths();
                    req.SetRequest();
                    req.ConstructRequest();
                }

                nonceList[nonceCount]=req.Input.GetNOnce();
                ++nonceCount;

                //send the packet
                if (VerboseOutput)
                {
                    long requestLength=req.GetLength();
                    ro.Debug(description+" Request("+requestLength+" bytes):\n"+req);
                }

                byte []sendBytes=req.GetBytes();
                SendPacket(sendBytes);

                //get the reply
                replyBytes=ReceivePacket(timeoutInMs);
                if (replyBytes!=null)
                {
                    break;
                }

                ro.Warn(description+" request timed out after "+timeoutInMs+"ms (try "+(tryNum+1)+" of "+maxTries+", local port="+((System.Net.IPEndPoint)(socket.LocalEndPoint)).Port+")");
            }

            if (replyBytes==null) //all timed out
            {
                throw new ServerTestFramework.Utilities.TimeoutException("All "+maxTries+" "+description+" requests timed out.");
            }

            //parse it to ASN and set the reply
            long replyBytesUsed;
            AsnValueBase asn=Compound.AsnValueParser.Parse(replyBytes, 0, replyBytes.Length, out replyBytesUsed);
            if (replyBytes.Length!=(int)replyBytesUsed)
            {
                //TEMPORARILY added to track down a rare bug: Dump out the bytes if we ever hit this
                Global.RO.Warn("TEMPORARY DEBUG: Reply Bytes: 0x"+ServerTestFramework.Utilities.Hexer.tohex(replyBytes));

                throw new AsnException("Parsing "+description+" reply as ASN: "+replyBytes.Length+" bytes were received but only "+replyBytesUsed+" were used.");
            }

            return asn;
        }

        //bind to a non-recently used port
        private static void BindSocketToNewPort(System.Net.Sockets.Socket socket)
        {
            const int seqMaxTries=10; //try up to 10 ports sequentually, then just ask the system to pick one for us

            for (int tryCount=0; tryCount<seqMaxTries+1; ++tryCount)
            {
                int bindPort=0;

                if (tryCount<seqMaxTries)
                {
                    int origBindChoice=System.Threading.Interlocked.Increment(ref lastBoundPort);
                    bindPort=origBindChoice;
                    if (bindPort>65534)
                    {
                        bindPort-=(65534-1024);
                        System.Threading.Interlocked.CompareExchange(ref lastBoundPort, bindPort+1, origBindChoice);
                    }
                }

                bool skipPort=false;
                foreach (int blackPort in BlacklistedPorts)
                {
                    if (bindPort==blackPort)
                    {
                        skipPort=true;
                    }
                }

                if (skipPort)
                {
                    --tryCount;
                    continue;
                }

                try
                {
                    socket.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Any, bindPort));
                    return;
                }
                catch (System.Net.Sockets.SocketException e)
                {
                    if (bindPort==0)
                    {
                        throw new System.Exception("Failed to bind socket ", e);
                    }
                }
            }
        }

        //sends a packet to the kdc
        public void SendPacket(byte []data)
        {
            if (!socket.IsBound) //we want to specifically bind to a random port that hasn't been recently bound to, to avoid accidentally receiving previously time out'd responses from unrelated requests
            {
                BindSocketToNewPort(socket);
            }

            System.Net.IPEndPoint ep=Global.XEnv.GetVirtualInterface("kdcsvc");
            socket.SendTo(data, ep);
        }

        //receives a packet from the kdc
        public byte[] ReceivePacket(int timeoutInMs)
        {
            System.Collections.ArrayList readList=new System.Collections.ArrayList();
            readList.Add(socket);
            System.Collections.ArrayList errorList=new System.Collections.ArrayList();
            errorList.Add(socket);

            System.Net.Sockets.Socket.Select(readList, null, errorList, timeoutInMs*1000);

            if (errorList.Count>0) //something went wrong, reset it
            {
                ResetSocket();
            }
            else if (readList.Count>0)
            {
                byte []temp=new byte[socket.Available];
                int used=socket.Receive(temp);
                if (used!=temp.Length)
                {
                    System.Array.Resize(ref temp, used);
                }
                return temp;
            }

            return null;
        }

        //resets the socket so it will re-bind on next use
        public void ResetSocket()
        {
            socket.Close();
            socket=new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Dgram, System.Net.Sockets.ProtocolType.Udp);
        }
    };

    // -- KdcClients with types casted as their platform-specific types

    public class KdcClientPlatformSpecific<XmacsRequestType, XmacsReplyType, AskdcRequestType, AskdcReplyType, XkdcRequestType, XkdcReplyType>: KdcClient
        where XmacsRequestType:XmacsGenericRequest where XmacsReplyType:XmacsGenericReply
        where AskdcRequestType:AskdcGenericRequest where AskdcReplyType:AskdcGenericReply
        where XkdcRequestType:XkdcGenericRequest   where XkdcReplyType: XkdcGenericReply
    {
        public new XmacsRequestType XmacsRequest
        {
            get { return (XmacsRequestType)base.XmacsRequest; }
            set { base.XmacsRequest=value; }
        }

        public new XmacsReplyType XmacsReply
        {
            get { return (XmacsReplyType)base.XmacsReply; }
            set { base.XmacsReply=value; }
        }

        public new AskdcRequestType AskdcRequest
        {
            get { return (AskdcRequestType)base.AskdcRequest; }
            set { base.AskdcRequest=value; }
        }

        public new AskdcReplyType AskdcReply
        {
            get { return (AskdcReplyType)base.AskdcReply; }
            set { base.AskdcReply=value; }
        }

        public new XkdcRequestType XkdcRequest
        {
            get { return (XkdcRequestType)base.XkdcRequest; }
            set { base.XkdcRequest=value; }
        }

        public new XkdcReplyType XkdcReply
        {
            get { return (XkdcReplyType)base.XkdcReply; }
            set { base.XkdcReply=value; }
        }

        public KdcClientPlatformSpecific(AuthContext.ClientTypes initialClientType): base(initialClientType) {}
    };

    /// <summary> Identical to KdcClient except member types are xbox360-specific. </summary>
    public class KdcClientXbox360: KdcClientPlatformSpecific<XmacsXbox360Request, XmacsXbox360Reply, AskdcXbox360Request, AskdcXbox360Reply, XkdcXbox360Request, XkdcXbox360Reply>
    {
        public KdcClientXbox360(): base(AuthContext.ClientTypes.Xenon) {}
    }

    /// <summary> Identical to KdcClient except member types are pc-specific. </summary>
    public class KdcClientPC: KdcClientPlatformSpecific<XmacsPCRequest, XmacsPCReply, AskdcPCRequest, AskdcPCReply, XkdcPCRequest, XkdcPCReply>
    {
        public KdcClientPC(): base(AuthContext.ClientTypes.Panorama) {}
    }

    /// <summary> Identical to KdcClient except member types are xbox1-specific. </summary>
    public class KdcClientXbox1: KdcClientPlatformSpecific<XmacsXbox1Request, XmacsXbox1Reply, AskdcXbox1Request, AskdcXbox1Reply, XkdcXbox1Request, XkdcXbox1Reply>
    {
        public KdcClientXbox1(): base(AuthContext.ClientTypes.Xbox) {}
    }
}
