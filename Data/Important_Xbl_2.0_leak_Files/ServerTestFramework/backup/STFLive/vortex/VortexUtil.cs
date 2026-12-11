using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;

using System.Net;
using System.IO;
using System.Web;
using System.Net.Cache;
using System.Net.Sockets;
using System.Xml.Serialization;
using System.Xml;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.Utilities;

using xonline.common.config;
using xonline.common.core.etx;
using xonline.common.protocol;
using xonline.common.utilities2;
using xonline.common.service;
using xonline.common.core.etx.extensions;
using System.Security.Cryptography;

namespace ServerTestFramework.LiveService.Vortex
{
    /// <summary>
    /// Generic helper methods.
    /// </summary>
    public static class VortexUtil
    {
        private static Report ro = new Report("VortexUtil");
        public static readonly string vortex_Component = "vortexfd";
        public static readonly string vortex_Interface = "vortexfd";
        public static readonly string vortex_VirtualInterface = "vortexfd";
        public static readonly ulong nonceMagicNumber = 7401667;
        

        static VortexUtil()
        {
            System.Net.ServicePointManager.Expect100Continue = false;
        }

        public static byte[] StringToBytes(string content)
        {
            if (content == null)
                return null;

            MemoryStream ms = new MemoryStream();
            StreamWriter sw = new StreamWriter(ms, System.Text.UTF8Encoding.UTF8);
            sw.Write(content);
            sw.Close();
            return ms.ToArray();
        }

        public static UInt32 ConvertIPToNetwork(System.Net.IPAddress ip)
        {
            byte[] bytes = ip.GetAddressBytes();

            return (UInt32)((bytes[0] << 24) | (bytes[1] << 16) |
                (bytes[2] << 8) | bytes[3]);
        }

        public static byte[] EndianFlipGuid(byte[] bytes)
        {
            byte[] copy = new byte[bytes.Length];
            Array.Copy(bytes, copy, bytes.Length);
            Array.Reverse(copy, 0, 4);
            Array.Reverse(copy, 4, 2);
            Array.Reverse(copy, 6, 2);

            return copy;
        }

        public static Guid EndianFlipGuid(Guid guid)
        {
            return new Guid(EndianFlipGuid(guid.ToByteArray()));
        }

        public class RandomUnicodeString
        {
            private Random _r;

            public RandomUnicodeString()
            {
                _r = new Random();
            }

            public string GetString(int length)
            {
                byte[] str = new byte[length * 2];

                for (int i = 0; i < length * 2; i += 2)
                {
                    int chr = _r.Next(0xD7FF);
                    str[i + 1] = (byte)((chr & 0xFF00) >> 8);
                    str[i] = (byte)(chr & 0xFF);
                }

                return Encoding.Unicode.GetString(str);
            }
        }

        private static Random rand = new Random();

        public static byte[] GenerateRandomBlob(int length)
        {
            List<byte> randomBlob = new List<byte>();
            for (int k = 0; k < length; k++)
            {
                randomBlob.Add((byte)rand.Next(255));
            }
            return randomBlob.ToArray();
        }

        public static byte[] GenerateRepeatedBlob(int length, byte repeatByte)
        {
            List<byte> randomBlob = new List<byte>();
            for (int k = 0; k < length; k++)
            {
                randomBlob.Add(repeatByte);
            }
            return randomBlob.ToArray();
        }        

        /// <summary>
        /// Posts an HTTP request to a given endpoint.
        /// </summary>
        /// <param name="url"></param>
        /// <param name="method"></param>
        /// <param name="content"></param>
        /// <param name="fKeepAlive"></param>
        /// <returns></returns>
        public static string PostRequest(string url, string method, byte[] content, bool fKeepAlive, NameValueCollection headers)
        {
            try
            {
                ro.Debug("HTTP Request: {0}", url);

                HttpWebRequest webreq = (HttpWebRequest)WebRequest.Create(url);
                webreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                webreq.UserAgent = "VortexDVT/0.1";

                webreq.KeepAlive = fKeepAlive;
                webreq.Method = method;
                webreq.Timeout = 20000;
                if (content == null)
                    webreq.ContentType = "text/xml"; // @@@?                
                else
                    webreq.ContentType = "xon/2"; // 2 is stringserver


                webreq.ContentLength = content == null ? 0 : content.Length;

                if (headers != null)
                    webreq.Headers.Add(headers);

                // @@@ Floken header?
                webreq.Headers.Add("X-Floken", "0");

                //IFLC header                
                if (!String.IsNullOrEmpty(webreq.Address.Query))
                {
                    byte[] queryStringBytes = System.Text.Encoding.UTF8.GetBytes(webreq.Address.Query.Substring(1));
                    MemoryStream streamQuery = new MemoryStream(queryStringBytes);
                    string sig = LogCollectorCrypto.CreateSignature(streamQuery);
                    webreq.Headers.Add("X-IFLCDIGEST", sig);
                }


                // Set all headers prior to this!
                if (content != null)
                {
                    // This initiates the send, btw                    
                    webreq.GetRequestStream().Write(content, 0, content.Length);
                }

                // Finish and get response
                HttpWebResponse webresp = (HttpWebResponse)webreq.GetResponse();

                // Read body
                StreamReader sr = new StreamReader(webresp.GetResponseStream());
                string contentResponse = sr.ReadToEnd();

                webresp.Close();
                sr.Close();

                return contentResponse;
            }
            catch (WebException we)
            {
                // We throw, so no need to print this
                // ro.Error("Got WebException:\n{0}", we.ToString());
                ro.Warn("WebException: {0}, Status {1}", we.Message, we.Status);

                if (we.Response != null)
                {
                    StreamReader sr = null;
                    try
                    {
                        ro.Debug("WebException Response headers:\n{0}", we.Response.Headers);

                        //                     sr = new StreamReader(we.Response.GetResponseStream());
                        //                     String s = sr.ReadToEnd();

                    }
                    finally
                    {
                        we.Response.Close();
                        if (sr != null)
                            sr.Close();
                    }
                }

                throw;
            }
        }

        /// <summary>
        /// Sends no special headers.
        /// </summary>
        /// <param name="url"></param>
        /// <param name="method"></param>
        /// <param name="content"></param>
        /// <param name="fKeepAlive"></param>
        /// <returns></returns>
        public static string PostRequest(string url, string method, byte[] content, bool fKeepAlive)
        {
            return PostRequest(url, method, content, fKeepAlive, null);
        }

        /// <summary>
        /// Generates an HTTP header used by the "PostRequestFast" method which skips HTTPWebRequest 
        /// and does the TCP dirty work itself.
        /// </summary>
        /// <param name="endPoint"></param>
        /// <param name="httpMethod"></param>
        /// <param name="httpPath"></param>
        /// <param name="contentLength"></param>
        /// <returns></returns>
        private static byte[] GenerateHttpHeader(IPEndPoint endPoint, string httpMethod, string httpPath, int contentLength)
        {
            StringBuilder sbURL;

            sbURL = new StringBuilder();
            sbURL.Append(httpMethod + " " + httpPath);
            sbURL.Append(" HTTP/1.0\r\n");
            sbURL.Append("Host: " + endPoint.ToString() + "\r\n");
            sbURL.Append("Content-Type: text/xml\r\n");
            sbURL.Append("User-Agent: Vortex/0\r\n");
            sbURL.Append("Content-Length: " + contentLength + "\r\n\r\n");

            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();
            return AE.GetBytes(sbURL.ToString());
        }

        /// <summary>
        /// Similar to post request, but skips HTTPWebRequest and does the dirty work itself.
        /// </summary>
        /// <param name="endPoint"></param>
        /// <param name="url"></param>
        /// <param name="method"></param>
        /// <param name="content"></param>
        /// <param name="fReadResponse"></param>
        public static void PostRequestFast(IPEndPoint endPoint, string url, string method, byte[] content, bool fReadResponse)
        {
            byte[] httpHeader = GenerateHttpHeader(endPoint, method, url, (content == null) ? 0 : content.Length);

            MyWebTransaction xAct = new MyWebTransaction();
            xAct.endPoint = endPoint;

            xAct.ExecuteTCP(httpHeader, content, true, fReadResponse);
        }

        public static IPAddress LocalIPAddress()
        {
            return IpHelper.GetBestInterface(Global.XEnv.GetVirtualInterface("vortexfd").Address);            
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

    /// <summary>
    /// Sends packets directly to Vortex via http LogBinary.
    /// </summary>
    public class LogBinaryTransport : IVxTransport
    {
        public LogBinaryTransport(string virtualInterface)
        {
            Init(virtualInterface);
        }

        public void Init(string virtualInterface)
        {
            IPEndPoint viIP = Global.XEnv.GetVirtualInterface(virtualInterface);
            _apiName = "http://" + viIP.ToString() + "/vortex/logbinary.ashx";
        }

        public void Send(byte[] message)
        {
            VortexUtil.PostRequest(_apiName, "POST", message, false);
        }

        public void Send(string message)
        {
            throw new NotSupportedException("LogBinary requires a byte[] for input");
        }

        public void SetAuthdata(Authdata_Base ad)
        {
            // @@@ TODO: fire up FakeSG, put this authdata into the slot
        }

        protected string _apiName;
    }

    /// <summary>
    /// Sends packets directly.
    /// </summary>
    public class DirectUdpTransport : IVxTransport
    {
        public DirectUdpTransport(string virtualInterface)
        {
            Init(virtualInterface);
        }

        public void Init(string virtualInterface)
        {
            _udp = new UdpClient();
            IVirtualInterfaceInfo vii = Config.GetVirtualInterface(virtualInterface);
#pragma warning disable 618 // disable IPAddress warning
            _remoteEP = new IPEndPoint(vii.IPAddress, vii.Port);
#pragma warning restore 618 // enable Obsolete warning
        }

        public void Send(byte[] dgram)
        {
            _udp.Send(dgram, dgram.Length, _remoteEP);
        }

        public void Send(string message)
        {
            byte[] dgram = UTF8Encoding.UTF8.GetBytes(message);
            Send(dgram);
        }

        public void SetAuthdata(Authdata_Base ad)
        {
            // @@@ TODO: fire up FakeSG, put this authdata into the slot
        }

        private UdpClient _udp;
        private IPEndPoint _remoteEP;
    }

    /// <summary>
    /// Sends packets through the SG.
    /// </summary>
    public class SgUdpTransport : IVxTransport
    {
        public SgUdpTransport(string virtualInterface)
        {
            Init(virtualInterface);
        }

        public void Init(string virtualInterface)
        {
            _lastUsed = DateTime.Now;
            IVirtualInterfaceInfo vii = Config.GetVirtualInterface(virtualInterface);
            _internetPort = vii.InternetPort;
        }

        public void Send(byte[] dgram)
        {
            if (_sg == null ||
                _sg.Context == null ||
                _sg.Context.SecKeys == null ||
                (DateTime.Now - _lastUsed) > _idleTimeout)
            {
                Global.RO.Debug("Send(): need to sign in, elapsed time {0}", (DateTime.Now - _lastUsed).ToString());
                SignIn();
            }

            // We're going to use the "new-ish" XSP code. FuncPacketXsp.cs is the primary 
            // user of this stuff. The rest of the STF code does not use this.

            XspBuffer xsp;
            XspSession xspSession = new XspSession(_sg.Context.SecKeys);

            // bit of an uberhack
            _sg.SequenceXmit++;

            // bit of a hack
            xspSession.SyncSequenceNumbers(_sg);

            xsp = xspSession.EncodeUdp(
                666,                    // source port, doesn't really matter
                (uint)_internetPort,    // dest port, talk to Vortex
                dgram,
                (uint)dgram.Length);

            _sg.Context.Udp.SendFast(
                xsp.RawBuffer,
                (int)xsp.RawBufferLength,
                _sg.IpServer);

            _lastUsed = DateTime.Now;

            // we ignore responses, if any
        }

        public void Send(string message)
        {
            byte[] dgram = UTF8Encoding.UTF8.GetBytes(message);
            Send(dgram);
        }

        public void SetAuthdata(Authdata_Base ad)
        {
            _authdata = ad;
            SignIn();
        }

        private void SignIn()
        {
            _sg = new SgClient(new AuthContext(AuthContext.ClientTypes.Xenon));
            _sg.Context.Authdata = _authdata;
            _sg.TimeoutInMs = 1000;
            _sg.FakeSignInXkdc();
            //            _sg.KeyexResult.keyexResp.NonceInit
            try
            {
                // could set custom authdata properties here if we wanted to
                _sg.SignInSG();
            }
            catch (ServerTestFramework.Utilities.TimeoutException)
            {
                // Often times out the first time. ?? Try again once.
                Global.RO.Debug("SignIn(): timed out on first keyex, trying again");

                // @@@ why does calling SignInSG() again not work?
                //_sg.SignInSG();

                _sg = new SgClient(new AuthContext(AuthContext.ClientTypes.Xenon));
                _sg.Context.Authdata = _authdata;
                _sg.TimeoutInMs = 1000;
                _sg.FakeSignInXkdc();
                _sg.SignInSG();
            }

            // Verify we are actually connected and can send & receive encrypted data
            QOS q = new QOS();
            if (!q.SendRecv(_sg))
            {
                throw new ServerTestFramework.Utilities.TimeoutException("QOS exchange timed out");
            }

            Global.RO.Debug("SignIn(): All clear");
            NonceValue = BitConverter.ToUInt64(_sg.KeyexResult.keyexResp.NonceResp, 0);
            _lastUsed = DateTime.Now;
        }

        private SgClient _sg;
        private int _internetPort;
        private DateTime _lastUsed;
        private TimeSpan _idleTimeout = TimeSpan.FromSeconds(60); // SG has a 2 minute timeout. We'll play it safe.
        private Authdata_Base _authdata;
        public ulong NonceValue = 0;
    }

    public interface IVxTransport
    {
        void Init(string virtualInterface);
        void Send(byte[] message);
        void Send(string message);
        void SetAuthdata(Authdata_Base ad);
    }

    #region Vortex Binary protocol helpers

    /// <summary>
    /// Represents one of the defined vortex protocol types.
    /// </summary>
    public enum VortexProtocolType
    {
        Unused = 0,
        DistMon = 1,
        Invalid = 255
    }

    /// <summary>
    /// Represents one of the defined vortex field types.
    /// </summary>
    public enum EtxFieldType
    {
        Terminator = 0,
        VarInt = 1,
        Blob = 2,
        Single = 3,
        Double = 4,
        String = 5,
        SVarInt = 6,
        Special = 7,
        //From now on these are special cases, not real ids
        Guid = 401, //Special case of blob
        DateTime = 402, //Special case of Varint
        AutovalueWrapper = 403 //Special case of Varint

    }

    /// <summary>
    /// A vortex etx message. Does all the hard work of writing and validating.
    /// </summary>
    public class VortexEtxMessage
    {
        public VortexProtocolType ProtocolType { get; set; }
        public VortexEtxEventBatch Batch { get; set; }

        public VortexEtxMessage(VortexEtxEventBatch messages, VortexProtocolType protocolType)
        {
            this.Batch = messages;
            this.ProtocolType = protocolType;
        }

        public void Write(System.IO.Stream stream)
        {
            VortexProtocolWriter writer = new VortexProtocolWriter(stream);
            writer.Write(this);
        }

        public void ReadAndValidateEtxMessages(MemoryStream rawData)
        {
            ReadAndValidateEtxMessages(rawData, null);
        }
        public void ReadAndValidateEtxMessages(MemoryStream rawData, string expectedError)
        {
            if (!String.IsNullOrEmpty(expectedError))
                Global.RO.Debug("Looking for exception: " + expectedError);

            try
            {
                List<VxEvent> result = VxProtocol.ReadStream(rawData);
                if (result.Count != this.Batch.Events.Count)
                    throw new Exception("The number of events read by VxProtocol reader did not match the number of events written.");


                ValidateEtxEvents(result, expectedError);


                if (!String.IsNullOrEmpty(expectedError))
                    throw new Exception("Succeded when expecting an exception.");
            }
            catch (Exception ex)
            {
                if (!String.IsNullOrEmpty(expectedError))
                {
                    if (ex.Message.Contains(expectedError))
                        Global.RO.Debug("Found the proper exception: " + ex.Message);
                    else
                        throw;
                }
                else
                    throw;
            }
        }

        public void ValidateEtxFields(VxEvent.VortexFieldCollection result, List<VortexEtxField> expected, string expectedError)
        {
            foreach (VortexEtxField expectedField in expected)
            {
                switch (expectedField.FieldType)
                {
                    case EtxFieldType.Guid:
                    case EtxFieldType.Blob:
                        byte[] expectedBlob;

                        if (expectedField.FieldValue is BlobTestHelper)
                            expectedBlob = (byte[])(BlobTestHelper)expectedField.FieldValue;
                        else if (expectedField.FieldValue is Guid)
                            expectedBlob = ((Guid)expectedField.FieldValue).ToByteArray();
                        else
                            expectedBlob = (byte[])expectedField.FieldValue;

                        byte[] resultBlob = result.GetBytes(expectedField.FieldId);
                        if (expectedBlob.Length != resultBlob.Length)
                            throw new Exception(String.Format("Length did not match. Expected {0} obtained {1}", expectedBlob.Length, resultBlob.Length));
                        for (int k = 0; k < expectedBlob.Length; k++)
                        {
                            if (expectedBlob[k] != resultBlob[k])
                                throw new Exception(String.Format("Values did not match. Expected {0} obtained {1}", expectedBlob[k], resultBlob[k]));
                        }
                        break;
                    case EtxFieldType.Single:
                        {
                            float expectedResult = Convert.ToSingle(expectedField.FieldValue);
                            float obtainedResult = result.GetSingle(expectedField.FieldId);

                            if (expectedResult != obtainedResult)
                                throw new Exception(String.Format("Values did not match. Expected {0} obtained {1}", expectedResult, obtainedResult));
                        }
                        break;
                    case EtxFieldType.Double:
                        {
                            double expectedResult = Convert.ToDouble(expectedField.FieldValue);
                            double obtainedResult = result.GetDouble(expectedField.FieldId);
                            if (expectedResult != obtainedResult)
                                throw new Exception(String.Format("Values did not match. Expected {0} obtained {1}", expectedResult, obtainedResult));
                        }
                        break;
                    case EtxFieldType.VarInt:
                        {
                            ValidateVarInt(expectedField.FieldValue, result, expectedField.FieldId);
                        }
                        break;
                    case EtxFieldType.DateTime:
                    case EtxFieldType.SVarInt:
                        {
                            long val;
                            if (expectedField.FieldValue is DateTime)
                            {
                                val = (long)((DateTime)expectedField.FieldValue).ToFileTimeUtc();
                                ValidateSVarInt(val, result, expectedField.FieldId);
                            }
                            else
                                ValidateSVarInt(expectedField.FieldValue, result, expectedField.FieldId);
                        }
                        break;
                    case EtxFieldType.String:
                        {
                            string expectedResult = Convert.ToString(expectedField.FieldValue);
                            string obtainedResult = result.GetString(expectedField.FieldId);
                            if (expectedResult != obtainedResult)
                                throw new Exception(String.Format("Values did not match. Expected {0} obtained {1}", expectedResult, obtainedResult));
                        }
                        break;
                    case EtxFieldType.AutovalueWrapper:
                        string expectedVal = ((AutoValueTestHelper)(expectedField.FieldValue)).ExpectedValue.ToString();
                        SpecialField sField = result.GetSpecialField(expectedField.FieldId);

                        if (sField.Value.ToString() != expectedVal)
                            throw new Exception(String.Format("Values did not match. Expected {0} obtained {1}", expectedVal, sField.Value.ToString()));
                        break;
                    case EtxFieldType.Special:
                        SpecialField spField = result.GetSpecialField(expectedField.FieldId);
                        VortexEtxField innerField = (VortexEtxField)expectedField.FieldValue;

                        //@@@@TODO:GHETTO FIX ME
                        if (spField.Id != innerField.FieldId || spField.Value.ToString() != innerField.FieldValue.ToString())
                            throw new Exception(String.Format("Special Field {0}:{1} was not found, instead obtained {2}:{3}", innerField.FieldId, innerField.FieldValue, spField.Id, spField.Value));
                        break;
                    default:
                        break;
                }
            }
        }

        public void ValidateEtxEvents(List<VxEvent> result, string expectedError)
        {
            int messageOrdinal = 0;
            foreach (VortexEtxEvent etxEvent in this.Batch.Events)
            {
                if (result[messageOrdinal].Timestamp != DateTime.FromFileTimeUtc(this.Batch.BaseTimestamp + etxEvent.DeltaTimestamp))
                    throw new Exception("Timestamps did not match in event " + etxEvent.EventId);

                if (etxEvent.EventId != result[messageOrdinal].EventId)
                    throw new Exception(String.Format("Event IDs did not match. Expected {0} obtained {1}", etxEvent.EventId, result[messageOrdinal].EventId));

                if (!(((Blob)(etxEvent.ExpectedProducerId)).Equals(result[messageOrdinal].ProducerId)))
                    throw new Exception("Producer id mismatch!");


                if (result[messageOrdinal].ToString() != etxEvent.ToWireString(this.Batch.BaseTimestamp, true))
                {
                    Global.RO.Debug("The following ToStrings() did not match:");
                    Global.RO.Debug("Server:" + result[messageOrdinal].ToString());
                    Global.RO.Debug("Expected:" + etxEvent.ToWireString(this.Batch.BaseTimestamp, true));
                    throw new Exception("VxEvent and local tostrings did not match!");
                }

                if (result[messageOrdinal].ToString(false) != etxEvent.ToWireString(0, false))
                {
                    Global.RO.Debug("The following ToStrings() did not match:");
                    Global.RO.Debug("Server:" + result[messageOrdinal].ToString(false));
                    Global.RO.Debug("Expected:" + etxEvent.ToWireString(0, false));

                    throw new Exception("VxEvent and local tostrings did not match!");
                }

                ValidateEtxFields(result[messageOrdinal].EventFields, etxEvent.Fields, expectedError);

                messageOrdinal++;
            }
        }

        public void ValidateSVarInt(object expectedValueObj, VxEvent.VortexFieldCollection result, uint ordinal)
        {
            Func<Int64, object, bool> validateSigned = (e, o) =>
            {
                Int64 min = Convert.ToInt64(o.GetType().GetField("MinValue").GetValue(this));
                Int64 max;
                try
                {
                    max = Convert.ToInt64(o.GetType().GetField("MaxValue").GetValue(this));
                }
                catch (OverflowException)
                {
                    return true; //Not going to be a valid validation.
                }
                Int64 co = Convert.ToInt64(o);

                if (e < min || e > max)
                    return true; //Stuff will be wrong.

                if (e != co)
                    throw new Exception(String.Format("Values did not match. Expected {0} obtained {1}. Type under test: {2} ", e, co, co.GetType().Name));
                else
                    return false;
            };

            Int64 expectedValue = Convert.ToInt64(expectedValueObj);

            //These might go away, and are troublesome, for now check the top level one only.
            //validateSigned(expectedValue, result.GetSByte(ordinal));                
            //validateSigned(expectedValue, result.GetInt16(ordinal));
            //validateSigned(expectedValue, result.GetInt32(ordinal));
            validateSigned(expectedValue, result.GetInt64(ordinal));
            //validateSigned(expectedValue, result.GetByte(ordinal));
            //validateSigned(expectedValue, result.GetUInt16(ordinal));
            //validateSigned(expectedValue, result.GetUInt32(ordinal));
            //validateSigned(expectedValue, result.GetUInt64(ordinal));                
        }
        public void ValidateVarInt(object expectedValueObj, VxEvent.VortexFieldCollection result, uint ordinal)
        {
            Func<UInt64, object, bool> validateUnsigned = (e, o) =>
            {
                UInt64 max = Convert.ToUInt64(o.GetType().GetField("MaxValue").GetValue(this));
                UInt64 min;
                try
                {
                    min = Convert.ToUInt64(o.GetType().GetField("MinValue").GetValue(this));
                }
                catch (OverflowException)
                {
                    return true; //Not going to be a valid validation.
                }

                if (e < min || e > max)
                    return true; //Stuff will be wrong.

                UInt64 co = Convert.ToUInt64(o);
                if (e != co)
                    throw new Exception(String.Format("Values did not match. Expected {0} obtained {1}. Type under test: {2} ", e, co, o.GetType().Name));
                else
                    return false;
            };


            UInt64 expectedValue = Convert.ToUInt64(expectedValueObj);


            //These might go away, and are troublesome, for now check the top level one only.
            //validateUnsigned(expectedValue, result.GetInt16(ordinal));
            //validateUnsigned(expectedValue, result.GetInt32(ordinal));
            //validateUnsigned(expectedValue, result.GetInt64(ordinal));
            //validateUnsigned(expectedValue, result.GetSByte(ordinal));
            //validateUnsigned(expectedValue, result.GetByte(ordinal));
            //validateUnsigned(expectedValue, result.GetUInt16(ordinal));
            //validateUnsigned(expectedValue, result.GetUInt32(ordinal));
            validateUnsigned(expectedValue, result.GetUInt64(ordinal));
        }

        public byte[] ToArray()
        {
            MemoryStream ms = new MemoryStream();
            this.Write(ms);
            ms.Position = 0;
            return ms.ToArray();
        }
    }

    /// <summary>
    /// A batch of events.
    /// </summary>
    public class VortexEtxEventBatch
    {
        public Int64 BaseTimestamp { get; set; }
        public List<VortexEtxEvent> Events { get; set; }

        public void AddEvent(VortexEtxEvent etxEvent)
        {
            this.Events.Add(etxEvent);
        }
        public VortexEtxEventBatch(IEnumerable<VortexEtxEvent> events)
        {
            BaseTimestamp = DateTime.Now.ToFileTimeUtc();
            this.Events = new List<VortexEtxEvent>();

            if (events != null)
                this.Events.AddRange(events);
        }
        public VortexEtxEventBatch(VortexEtxEvent etxEvent)
            : this(new VortexEtxEvent[] { etxEvent })
        {
        }
        public VortexEtxEventBatch()
            : this(new VortexEtxEvent[] { })
        {
        }
    }

    /// <summary>
    /// A specific etx event. Contains a group of fields.
    /// </summary>
    public class VortexEtxEvent
    {
        public const int LOGSTRINGID_ORDINAL = 1;
        public const int MAX_FIELDID = 256;

        internal static readonly byte[] PXUIDKey = new byte[] { 0x58, 0x62, 0x6F, 0x78, 0x33, 0x36, 0x30, 0x20, 0x52, 0x75, 0x6C, 0x65, 0x7A, 0x21 };

        public ulong nonce = VortexUtil.nonceMagicNumber;
        public byte[] ProducerId { get; set; }
        private byte[] expectedProducerId;
        public byte[] ExpectedProducerId
        {
            get
            {
                if (expectedProducerId == null)
                    return ProducerId;
                else
                    return expectedProducerId;
            }
            set
            {
                expectedProducerId = value;
            }
        }

        public uint EventId { get; set; } //???
        public Int64 DeltaTimestamp { get; set; } //???        

        public List<VortexEtxField> Fields { get; set; }
        public List<VortexEtxField> HeaderFields { get; set; }

        public VortexEtxEvent(IEnumerable<VortexEtxField> fields, uint messageId)
            : this(fields, new byte[] { 0 }, messageId)
        {
        }

        public VortexEtxEvent(IEnumerable<VortexEtxField> fields, byte[] producerId, uint messageId)
        {
            if (fields != null)
                this.Fields = new List<VortexEtxField>(fields);
            else
                this.Fields = new List<VortexEtxField>();

            HeaderFields = new List<VortexEtxField>();

            this.ProducerId = producerId;
            this.EventId = messageId;
        }

        public VortexEtxField GetFieldByOrdinal(uint fieldId)
        {
            int count = Fields.Count;
            for (int k = 0; k < count; k++)
            {
                if (Fields[k].FieldId == fieldId)
                    return Fields[k];
            }
            return null;
        }

        public uint GetMaxFieldId()
        {
            uint maxId = 0;

            int count = Fields.Count;
            for (int k = 0; k < count; k++)
            {
                if (Fields[k].FieldId > maxId)
                    maxId = Fields[k].FieldId;
            }

            return (maxId > MAX_FIELDID) ? MAX_FIELDID : maxId;
        }

        public DataField GetFieldDefinition(uint fieldId)
        {
            if (this.EventManifest != null)
            {
                Event evt = GetEventDefinition();
                if (evt != null)
                    return evt.DataFields.Ordinals[fieldId];
            }
            return null;
        }

        public DataField GetHeaderDefinition(uint fieldId)
        {
            if (this.EventManifest != null)
            {
                Event evt = GetEventDefinition();
                if (evt != null)
                {
                    if (evt.HeaderFields.Ordinals.ContainsKey(fieldId))
                        return evt.HeaderFields.Ordinals[fieldId];
                    else
                        return null;
                }
                else
                    return VortexProtocolInputBase.HeaderDefinitions[3].DataFields.Ordinals[fieldId];
            }
            return null;
        }

        public Event GetEventDefinition()
        {
            if (this.EventManifest != null)
            {
                if (this.EventManifest.Producers.Fingerprints.ContainsKey(this.ProducerId))
                    return this.EventManifest.GetEventByOrdinal(this.ProducerId, this.EventId);
            }
            
            return null;
        }

        public string GetLogstringId()
        {
            if (this.EventManifest != null)
            {
                Event evt = GetEventDefinition();
                if (evt != null && !String.IsNullOrEmpty(evt.LogStringId))
                    return evt.LogStringId;
                else if (evt != null && !String.IsNullOrEmpty(evt.Symbol))
                    return evt.Symbol;
                else
                    return ((Blob)this.ExpectedProducerId) + "@" + EventId;
            }
            return null;
        }        
        
        //Simpler rules for just raw object tostring
        public string ToWireString(Int64 baseTimeStamp, bool includeTimestamp)
        {
            StringBuilder buf = new StringBuilder("");
            Blob b = (Blob)ExpectedProducerId;

            CreateRawHeader(buf, baseTimeStamp, includeTimestamp);
            uint maxId = GetMaxFieldId();


            for (uint k = 1; k <= maxId; k++)
            {
                VortexEtxField field = GetFieldByOrdinal(k);
                if (field != null)
                {
                    object fv = field.FieldValue;
                
                    if (fv is VortexEtxField)
                        fv = ((VortexEtxField)fv).FieldValue;

                    if (fv is AutoValueTestHelper)
                    {
                        AutoValueTestHelper avh = (AutoValueTestHelper)fv;
                        fv = avh.ExpectedValue;
                    }

                    if (fv is BlobTestHelper)
                    {
                        fv = ((Blob)((BlobTestHelper)fv).arr).ToString();
                    }

                    if (fv is Guid)
                    {
                        fv = ((Guid)fv).ToByteArray();
                    }

                    if (fv == null)
                        continue;
                    else if (fv is ulong)
                        buf.Append(((ulong)fv).ToString("X"));
                    else if (fv is uint)
                        buf.Append(((uint)fv).ToString("X"));
                    else if (fv is ushort)
                        buf.Append(((ushort)fv).ToString("X"));
                    else if (fv is byte)
                        buf.Append(((byte)fv).ToString("X"));
                    else if (fv is byte[])
                        buf.Append(((Blob)(byte[])fv).ToString());
                    else if (fv is DateTime)
                        buf.Append(((DateTime)fv).ToFileTimeUtc());
                    else
                        buf.Append(fv.ToString());
                }
                buf.Append("|");
            }

            if (buf.Length != 0)
                buf.Remove(buf.Length - 1, 1);

            return buf.ToString();
        }

        public void CreateVortexHeader(StringBuilder buf)
        {
            CreateVortexHeader(buf, PrivacyTreatments.PassThrough);
        }

        public void CreateVortexHeader(StringBuilder buf, PrivacyTreatments treatment)
        {
            Blob b = (Blob)ExpectedProducerId;
            Event ev = GetEventDefinition();

            if (ev != null && ev.HeaderVersion != 0 && !VortexProtocolInputBase.HeaderDefinitions.ContainsKey(ev.HeaderVersion))
                return;

            var sortedHeaders = from hf in HeaderFields
                                orderby hf.FieldId ascending
                                select hf;
            //Output headers except the first cleanser timestamp that's always there.
            foreach (VortexEtxField f in sortedHeaders)
            {
                object fv = f.FieldValue;

                if (fv is VortexEtxField)
                    fv = ((VortexEtxField)fv).FieldValue;

                if (fv is AutoValueTestHelper)
                {
                    AutoValueTestHelper avh = (AutoValueTestHelper)fv;
                    fv = avh.ExpectedValue;
                }

                if (f.FieldId != 1 && ev != null && !ev.HeaderFields.Ordinals.ContainsKey(f.FieldId))
                {
                    continue;
                }

                if (ev != null)
                {
                    if (!(f.FieldId == 1 && ev.HeaderFields.Ordinals[f.FieldId].AutoValue == AutoValues.Timestamp))
                    {
                        TransformOutput(ev.HeaderFields.Ordinals[f.FieldId], fv, ref buf, treatment);
                        buf.Append("|");
                    }
                }
                else
                {
                    if (!(f.FieldId == 1))
                    {
                        TransformOutput(VortexProtocolInputBase.HeaderDefinitions[3].DataFields.Ordinals[f.FieldId], fv, ref buf, treatment);
                        buf.Append("|");
                    }
                }
            }            
        }

        public void CreateRawHeader(StringBuilder buf, Int64 baseTimeStamp, bool includeTimestamp)
        {            
            //I've got NOTHING. I'm some kinda raw object. Let's do the ghetto header.            
            DateTime dt = DateTime.MinValue;
            try
            {
                dt = DateTime.FromFileTimeUtc(baseTimeStamp + this.DeltaTimestamp);
            }
            catch (Exception)
            {
            }

            if (includeTimestamp && dt != DateTime.MinValue)
            buf.Append(dt.ToString("yyyy/MM/dd HH:mm:ss.fff") + "|");

            string logstringId = GetLogstringId();
            if (String.IsNullOrEmpty(logstringId))
                buf.Append(String.Format("{0}@{1}|", ((Blob)this.ExpectedProducerId).ToString(), EventId));
            else
                buf.Append(logstringId + "|");            
        }        

        public override string ToString()
        {
            return ToString(PrivacyTreatments.PassThrough);
        }

        public string ToString(PrivacyTreatments treatment)
        {
            StringBuilder buf = new StringBuilder("");
            Blob b = (Blob)ExpectedProducerId;            

            CreateVortexHeader(buf, treatment);
            uint maxId = GetMaxFieldId();


            for (uint k = 1; k <= maxId; k++)
            {
                VortexEtxField field = GetFieldByOrdinal(k);
                
                DataField fieldDef = null;
                if (field != null)
                    fieldDef = this.GetFieldDefinition(field.FieldId);

                if (fieldDef != null && fieldDef.Name.Contains("SPECIALFIELD"))
                    continue; //We don't expect this to be a real thing, it'll get eradicated. Skip it.

                //If we have a field AND either the field definition is null or we don't have a deprecated liveservice autovalue then we have something to mess with.
                if (field != null &&
                    (fieldDef == null || !(fieldDef.Deprecated == true && fieldDef.AutoValueCreator == AutoValueCreators.LiveService)))
                {
                    object fv = field.FieldValue;

                    if (fv is VortexEtxField)
                    {
                        VortexEtxField vef = (VortexEtxField)fv;
                        fv = ((VortexEtxField)fv).FieldValue;
                        if (vef.FieldId == VortexEtxEvent.LOGSTRINGID_ORDINAL && field.FieldType == EtxFieldType.Special)
                            continue;                        
                    }

                    if (fv is AutoValueTestHelper)
                    {
                        AutoValueTestHelper avh = (AutoValueTestHelper)fv;
                        fv = avh.ExpectedValue;
                    }

                    TransformOutput(fieldDef, fv, ref buf, treatment);
                }
                buf.Append("|");
            }

            if (buf.Length != 0)
                buf.Remove(buf.Length - 1, 1);

            return buf.ToString();
        }

        private bool IsValidInOutCombo(DataField fieldDef)
        {
            DataFieldType dfType = fieldDef.InType;
            AutoValues? av = fieldDef.AutoValue;
            bool res = false;
            switch (fieldDef.OutType)
            {
                case OutputType.String:
                    res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.Binary) || (dfType == DataFieldType.UnicodeString);
                    break;
                case OutputType.Number:
                    res = (dfType == DataFieldType.UInt16) || (dfType == DataFieldType.UInt32) || (dfType == DataFieldType.UInt8) || (dfType == DataFieldType.UInt64) || (dfType == DataFieldType.Int8) || (dfType == DataFieldType.Int16) || (dfType == DataFieldType.Int32) || (dfType == DataFieldType.Int64);
                    break;
                case OutputType.HexNumber:
                    res = (dfType == DataFieldType.UInt16) || (dfType == DataFieldType.UInt32) || (dfType == DataFieldType.UInt8) || (dfType == DataFieldType.UInt64) || (dfType == DataFieldType.Int8) || (dfType == DataFieldType.Int16) || (dfType == DataFieldType.Int32) || (dfType == DataFieldType.Int64);
                    break;
                case OutputType.Float:
                    res = (dfType == DataFieldType.Float) || (dfType == DataFieldType.Double);
                    break;
                case OutputType.DateTime:
                    res = (dfType == DataFieldType.UInt64) || (dfType == DataFieldType.Int64);
                    break;
                case OutputType.Ipv4Address:
                    res = (dfType == DataFieldType.UInt32) || (dfType == DataFieldType.Binary);
                    break;
                case OutputType.GUID:
                case OutputType.LBIOnlyGUID:
                    res = (dfType == DataFieldType.GUID) || (dfType == DataFieldType.Binary);
                    break;
                case OutputType.SgNonce:
                case OutputType.Xuid:
                case OutputType.FlowToken:
                    res = (dfType == DataFieldType.UInt64);
                    break;
                case OutputType.HResult:
                    res = (dfType == DataFieldType.UInt32) || (dfType == DataFieldType.Int32);
                    break;
                case OutputType.XexVersion:
                    res = (dfType == DataFieldType.UInt32);
                    break;
                case OutputType.TitleName:
                    res = (dfType == DataFieldType.UInt32);
                    break;
                case OutputType.ConsoleId:
                    res = (dfType == DataFieldType.UInt64) || (dfType == DataFieldType.Binary);
                    break;
                default:
                    break;
            }
            if (av != null)
            {
                switch (av)
                {
                    case AutoValues.CountryId:
                        res = (dfType == DataFieldType.UInt8) || (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString);
                        break;
                    case AutoValues.CultureId:
                        res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString);
                        break;
                    case AutoValues.FlowToken:
                        res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString) || (dfType == DataFieldType.UInt64);
                        break;
                    case AutoValues.Ipv4Address:
                        res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString) || (dfType == DataFieldType.UInt32);
                        break;
                    case AutoValues.LanguageId:
                        res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString) || (dfType == DataFieldType.UInt8);
                        break;
                    case AutoValues.MembershipType:
                        res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString) || (dfType == DataFieldType.UInt8);
                        break;
                    case AutoValues.Timestamp:
                        res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString) || (dfType == DataFieldType.UInt64) || (dfType == DataFieldType.Int64);
                        break;
                    case AutoValues.TitleId:
                        res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString) || (dfType == DataFieldType.UInt32);
                        break;
                    case AutoValues.PrimarySgNonce:
                        res = (dfType == DataFieldType.UInt64);
                        break;
                    case AutoValues.MachineId:
                        res = (dfType == DataFieldType.UInt64);
                        break;
                    case AutoValues.LogStringId:
                        res = (dfType == DataFieldType.AnsiString) || (dfType == DataFieldType.UnicodeString);
                        break;
                    default:
                        break;
                }
            }
            
            return res;
        }

        /// <summary>
        /// Creates the PXUID from the XUID
        /// </summary>
        /// <param name="xuid">Xuid that we are transforming</param>
        /// <returns>The pXuid hash to check against</returns>
        private string GenPXuid(ulong xuid)
        {
            using (HMACSHA256 hash = new HMACSHA256(PXUIDKey))
            {
                byte[] hashXuid;
                byte[] result = new byte[16];
               
                // compute the stable sha256 hash of the xuid
                hashXuid = hash.ComputeHash(BitConverter.GetBytes(xuid));
                
                // take the top 128 bits of the hash as result
                Buffer.BlockCopy(hashXuid, 16, result, 0, result.Length);
                return BitConverter.ToString(result).Replace("-","");
            }

            
        }

        private void TransformOutput(DataField fieldDef, object fv, ref StringBuilder buf)
        {
            TransformOutput(fieldDef, fv, ref buf, PrivacyTreatments.PassThrough);
        }

        private void TransformOutput(DataField fieldDef, object fv, ref StringBuilder buf, PrivacyTreatments privacyType)
        {
            try
            {
                if (fv == null) return;

                bool defAvailable = fieldDef != null;

                // For LBI output, all data should be LBI so filter out all PII info.  XUID needs to be anon.
                // For MBI output, the LBI Only GUID needs to be filtered
                if (privacyType != PrivacyTreatments.PassThrough)
                {
                    switch (fieldDef.OutType)
                    {
                        case OutputType.FlowToken:
                        case OutputType.Ipv4Address:
                        case OutputType.SgNonce:
                            if (privacyType == PrivacyTreatments.LBI)
                            {
                                // return without putting anything on the stream
                                return;
                            }
                            break;
                        case OutputType.LBIOnlyGUID:
                            if (privacyType == PrivacyTreatments.MBI)
                            {
                                // return without putting anything on the stream
                                return;
                            }
                            break;
                        case OutputType.Xuid:
                            if (privacyType == PrivacyTreatments.LBI)
                            {
                                // call xuid transform stuff
                                string privacyXuid = GenPXuid((ulong)fv);
                                
                                // then make sure it isn't the same
                                if (privacyXuid == ((ulong)fv).ToString("X"))
                                {
                                    throw new Exception("PXUID and XUID are equal.  PXUID conversion failed.");
                                }
                                buf.Append(privacyXuid);
                                return;
                            }
                            break;
                        default: // Let it fall through out of the bing DCR stuff
                            break;
                    }
                }

                if (defAvailable && !IsValidInOutCombo(fieldDef))
                    return;

                if (!defAvailable)
                {
                    if (fv is byte[])
                    {
                        Blob fieldBlob = (Blob)(byte[])fv;
                        fv = fieldBlob;
                    }

                    if (fv is UInt64 || fv is UInt32 || fv is UInt16 || fv is byte)
                        fv = Convert.ToUInt64(fv).ToString("X"); //Just upconvert

                    if (fv is Guid)
                        fv = ((Blob)((Guid)fv).ToByteArray()).ToString();
                    buf.Append(fv.ToString());
                }
                else
                {
                    if (fv is Guid)
                    {
                        if (fieldDef.InType == DataFieldType.GUID || fieldDef.OutType == OutputType.GUID || fieldDef.OutType == OutputType.LBIOnlyGUID)
                            fv = VortexUtil.EndianFlipGuid(((Guid)fv)).ToString();

                        if (!(fv is string)) //Didn't succeed above.
                        {
                            fv = VortexUtil.EndianFlipGuid(((Guid)fv).ToByteArray());                            
                        }
                    }
                    else if (fv is DateTime)
                    {
                        if (fieldDef.OutType == OutputType.DateTime)
                            fv = ((DateTime)fv).ToString("yyyy/MM/dd HH:mm:ss.fff");
                        fv = ((DateTime)fv).ToFileTimeUtc(); //ulong to print in hex
                    }
                    else if (fv is byte[])
                    {
                        if (fieldDef.OutType == OutputType.Ipv4Address)
                        {
                            if (((byte[])fv).Length == 4)
                                fv = new IPAddress((byte[])fv);
                            else
                                fv = String.Empty; //Invalid case, going to get emptied out.
                        }
                        else if (fieldDef.OutType == OutputType.GUID)
                        {
                            fv = new Guid((byte[])fv).ToString();
                        }
                        else if (fieldDef.OutType == OutputType.ConsoleId)
                        {
                            fv = ConvertConsoleId((byte[])fv);
                        }
                        else
                        {
                            Blob fieldBlob = (Blob)(byte[])fv;
                            fv = fieldBlob.ToString();
                        }
                    }
                    else if (fv is BlobTestHelper)
                    {
                        BlobTestHelper hlp = (BlobTestHelper)fv;
                        Blob fieldBlob = (Blob)(byte[])hlp.arr;
                        fv = fieldBlob.ToString();
                    }

                    //Separate numbers in case someone like datetime dumped it back down as a number and to do the final append.
                    if (fv is ulong)
                    {
                        if (fieldDef.OutType == OutputType.DateTime)
                            buf.Append(DateTime.FromFileTimeUtc(((long)((ulong)fv))).ToString("yyyy/MM/dd HH:mm:ss.fff"));
                        else if (fieldDef.OutType == OutputType.HexNumber || fieldDef.OutType == OutputType.Xuid || fieldDef.OutType == OutputType.SgNonce)  // added XUIDs here for Bing DCR
                            buf.Append(((ulong)fv).ToString("X"));
                        else if (fieldDef.OutType == OutputType.Number)
                            buf.Append(((ulong)fv));
                        else if (fieldDef.OutType == OutputType.FlowToken)
                        {
                            Floken flowtoken = new Floken((ulong)fv);
                            buf.Append(flowtoken.ToString());
                        }
                        else if (fieldDef.OutType == OutputType.ConsoleId)
                            buf.Append(ConvertConsoleId((ulong)fv));
                    }
                    else if (fv is uint)
                    {
                        if (fieldDef.OutType == OutputType.Number)
                            buf.Append(((uint)fv));
                        else if (fieldDef.OutType == OutputType.HexNumber)
                            buf.Append(((uint)fv).ToString("X"));
                        else if (fieldDef.OutType == OutputType.HResult)
                        {
                            xonline.common.service.HResult hr = (xonline.common.service.HResult)(uint)fv;
                            buf.Append(hr.ToString());
                            buf.Append(":");
                            if (hr.HasName)
                                buf.Append(hr.Name);
                        }
                        else if (fieldDef.OutType == OutputType.XexVersion)
                        {
                            uint dwVersion = (uint)fv;
                            buf.Append(String.Format("{0}.{1}.{2}.{3}",
                                ((dwVersion & 0xF0000000) >> 28),
                                ((dwVersion & 0x0F000000) >> 24),
                                ((dwVersion & 0x00FFFF00) >> 8),
                                (dwVersion & 0x000000FF)));
                        }
                        else if (fieldDef.OutType == OutputType.TitleName)
                        {
                            TitleId titleId = (TitleId)(uint)fv;
                            buf.Append(titleId.ToString());
                            buf.Append(":");
                            //Dev needs to add titlename. here @@TODO
                        }
                        else if (fieldDef.OutType == OutputType.Ipv4Address)
                        {
                            buf.Append(new IPAddress(VortexUtil.ConvertIPToNetwork(new IPAddress((uint)fv))));
                        }
                    }
                    else if (fv is ushort)
                    {
                        if (fieldDef.OutType == OutputType.Number)
                            buf.Append(((ushort)fv));
                        else if (fieldDef.OutType == OutputType.HexNumber)
                            buf.Append(((ushort)fv).ToString("X"));
                    }
                    else if (fv is byte)
                    {
                        if (fieldDef.OutType == OutputType.Number)
                            buf.Append(((byte)fv));
                        else if (fieldDef.OutType == OutputType.HexNumber)
                            buf.Append(((byte)fv).ToString("X"));
                    }
                    else if (fv is long)
                    {
                        if (fieldDef.OutType == OutputType.Number)
                            buf.Append(((long)fv));
                        else if (fieldDef.OutType == OutputType.HexNumber)
                            buf.Append(((long)fv).ToString("X"));
                        else if (fieldDef.OutType == OutputType.DateTime)
                            buf.Append(DateTime.FromFileTimeUtc(((long)fv)).ToString("yyyy/MM/dd HH:mm:ss.fff"));
                    }
                    else if (fv is int)
                    {
                        if (fieldDef.OutType == OutputType.Number)
                            buf.Append(((int)fv));
                        else if (fieldDef.OutType == OutputType.HexNumber)
                            buf.Append(((int)fv).ToString("X"));
                        else if (fieldDef.OutType == OutputType.HResult)
                        {
                            try
                            {
                                xonline.common.service.HResult hr = (xonline.common.service.HResult)fv;
                                buf.Append(hr.ToString());
                                buf.Append(":");
                                if (hr.HasName)
                                    buf.Append(hr.Name);
                            }
                            catch (Exception)
                            {
                                buf.Append("0x" + Convert.ToInt32(fv).ToString("X") + ":");
                            }
                        }
                    }
                    else if (fv is short)
                    {
                        if (fieldDef.OutType == OutputType.Number)
                            buf.Append(((short)fv));
                        else if (fieldDef.OutType == OutputType.HexNumber)
                            buf.Append(((short)fv).ToString("X"));
                    }
                    else if (fv is sbyte)
                    {
                        if (fieldDef.OutType == OutputType.Number)
                            buf.Append(((sbyte)fv));
                        else if (fieldDef.OutType == OutputType.HexNumber)
                            buf.Append(((sbyte)fv).ToString("X"));
                    }
                    else if (fv is float)
                    {
                        buf.Append(((float)fv).ToString("R"));
                    }
                    else if (fv is double)
                    {
                        buf.Append(((double)fv).ToString("R"));
                    }
                    else
                        buf.Append(fv.ToString());
                }
            }
            catch (Exception ex)
            {
                Global.RO.Info("Swallowing possibly benign exception (negative test case)while adding data to a field:\r\n" + ex.Message);
            }
        }

        private string ConvertConsoleId(ulong consoleId)
        {
            //
            // The least significant nibble is the verification digit.  The remaining
            // 36 bits form the real console identifier.
            //     
            consoleId = consoleId & 0xFFFFFFFFFF; //Only first 5 bytes.
            UInt64 CheckDigit = (consoleId) & 0xF;
            consoleId >>= 4;

            return (consoleId.ToString() + CheckDigit.ToString()).PadLeft(12, '0');
        }
        private string ConvertConsoleId(byte[] ConsoleIdA)
        {            
            ulong consoleId = 0;
            for (int i = 0; i < 5; i++)
                consoleId = (consoleId << 8) + ConsoleIdA[i];

            UInt64 CheckDigit = (consoleId) & 0xF;
            consoleId >>= 4;

            return (consoleId.ToString() + CheckDigit.ToString()).PadLeft(12, '0');
        }

        private EtxManifest etxManifest;
        public EtxManifest EventManifest 
        {
            get
            {
                return etxManifest;
            }
            set
            {
                etxManifest = VortexUtil.CloneManifest(value);
            }
        } //Used for test purposes.        
    }

    /// <summary>
    /// A specific etx field.
    /// </summary>
    public class VortexEtxField
    {
        public EtxFieldType FieldType { get; set; }
        public uint FieldId { get; set; }

        public object FieldValue { get; set; }
        public uint FieldTypeId
        {
            get
            {
                EtxFieldType type = this.FieldType;

                //Handle convenience wrappers.
                if (type == EtxFieldType.Guid)
                    type = EtxFieldType.Blob;
                else if (this.FieldType == EtxFieldType.DateTime)
                    type = EtxFieldType.SVarInt;

                return (((uint)(type)) & 7) | (FieldId << 3);
            }
        }

        public VortexEtxField(EtxFieldType fieldType, uint fieldId, object value)
        {
            this.FieldType = fieldType;
            this.FieldId = fieldId;
            this.FieldValue = value;
        }
    }

    public struct BlobTestHelper
    {
        public byte[] arr;
        public int length;

        public static explicit operator byte[](BlobTestHelper blob)
        {
            return blob.arr;
        }
    }

    public class AutoValueTestHelper
    {
        private SpecialField field;
        private bool exactMatch = true;
        public bool ExactMatch
        {
            get { return exactMatch; }
            set { exactMatch = value; }
        }

        public AutoValues? AvType { get; set; }

        public object ExpectedValue { get; set; }
        public object PushValue { get; set; }
        public SpecialField InnerField { get { return field; } set { field = value; } }

        public AutoValueTestHelper(AutoValues? avType, object expectedValue, object pushValue)
        {
            AvType = avType;
            field = new SpecialField();
            if (AutoValues.LogStringId == avType)
                field.Id = VortexEtxEvent.LOGSTRINGID_ORDINAL;
            else
                field.Id = (uint)EtxFieldType.Special;
            ExpectedValue = expectedValue;
            PushValue = pushValue;
        }

        public AutoValueTestHelper(AutoValues avType)
            : this(avType, null, null)
        {
        }

    }

    /// <summary>
    /// Does all the actual byte stream writing work. 
    /// 7Bit encoding taken from Kevin's code. We do not support .NET's 
    /// native BinaryWriter.Write7BitEncodedInt - it breaks on read of negative ints.
    /// </summary>
    public class VortexProtocolWriter : BinaryWriter
    {

        public bool Hook_DisableSpecialFieldTerminator { get; set; }
        public bool Hook_DisableFieldTerminator { get; set; }

        private static readonly VortexEtxField FieldTerminator = new VortexEtxField(EtxFieldType.Terminator, 0, null);
        public VortexProtocolWriter()
            : base()
        {
        }

        public VortexProtocolWriter(System.IO.Stream output)
            : base(output)
        {
        }

        public VortexProtocolWriter(System.IO.Stream output, Encoding encoding)
            : base(output, encoding)
        {
        }

        public void Write(VortexEtxMessage data)
        {
            base.Write((byte)data.ProtocolType);
            Write(data.Batch);
        }

        private void Write(VortexEtxEventBatch batch)
        {
            base.Write(batch.BaseTimestamp);
            foreach (VortexEtxEvent msg in batch.Events)
            {
                Write(msg);
            }
        }

        private void Write(VortexEtxEvent msg)
        {
            if (msg.ProducerId != null)
                WriteBlob(msg.ProducerId.Length, msg.ProducerId);

            WriteVarInt(msg.EventId);
            WriteVarInt(msg.DeltaTimestamp);

            foreach (VortexEtxField field in msg.Fields)
                Write(field);

            if (!Hook_DisableFieldTerminator)
                Write(FieldTerminator);
        }

        private void Write(VortexEtxField field)
        {
            if (field.FieldValue is AutoValueTestHelper)
                return;
            if (field.FieldType != EtxFieldType.Terminator)
            {
                WriteVarInt(field.FieldTypeId);
                WriteObject(field.FieldValue);
            }
            else
                base.Write((byte)0);
        }

        private void WriteObject(object o)
        {
            //Go through supported types
            if (o is Byte)
                WriteVarInt((Byte)o);
            else if (o is UInt16)
                WriteVarInt((UInt16)o);
            else if (o is UInt32)
                WriteVarInt((UInt32)o);
            else if (o is UInt64)
                WriteVarInt((UInt64)o);
            else if (o is SByte)
                WriteVarInt((SByte)o);
            else if (o is Int16)
                WriteVarInt((Int16)o);
            else if (o is Int32)
                WriteVarInt((Int32)o);
            else if (o is Int64)
                WriteVarInt((Int64)o);
            else if (o is DateTime)
                WriteVarInt(((DateTime)o).ToFileTimeUtc());
            else if (o is float)
                Write((float)o);
            else if (o is double)
                Write((double)o);
            else if (o is byte[])
                WriteBlob((byte[])o);
            else if (o is BlobTestHelper)
            {
                BlobTestHelper hlp = (BlobTestHelper)o;
                WriteBlob(hlp.length, hlp.arr);
            }
            else if (o is Guid)
                WriteBlob(((Guid)o).ToByteArray());
            else if (o is DateTime)
                WriteVarInt((ulong)((DateTime)o).ToFileTimeUtc());
            else if (o is string)
                WriteBlob(UTF8Encoding.UTF8.GetBytes((string)o));
            else if (o is VortexEtxField)
                Write((VortexEtxField)o);
            else
                throw new InvalidCastException(o.GetType().Name + " type was unrecognized.");
        }

        private void WriteBlob(int length, byte[] bytes)
        {
            WriteVarInt((UInt64)length);
            base.Write(bytes);
        }

        private void WriteBlob(byte[] bytes)
        {
            WriteVarInt((UInt64)bytes.Length);
            base.Write(bytes);
        }
        private void WriteDateTime(DateTime dt)
        {
            WriteVarInt(DateTime.Now.ToFileTimeUtc());
        }

        private void WriteVarInt(Byte n)
        {
            WriteVarInt((UInt64)n);
        }
        private void WriteVarInt(UInt16 n)
        {
            WriteVarInt((UInt64)n);
        }
        private void WriteVarInt(UInt32 n)
        {
            WriteVarInt((UInt64)n);
        }
        /// <summary>
        /// Snapshot from VortexProt.cs
        /// </summary>
        /// <param name="v"></param>
        /// <returns></returns>
        private void WriteVarInt(UInt64 n)
        {
            while (n >= 0x80)
            {
                Write((byte)(n | 0x80));
                n = n >> 7;
            }
            Write((byte)n);
        }

        private void WriteVarInt(SByte n)
        {
            WriteVarInt((Int64)n);
        }
        private void WriteVarInt(Int16 n)
        {
            WriteVarInt((Int64)n);
        }
        private void WriteVarInt(Int32 n)
        {
            WriteVarInt((Int64)n);
        }
        /// <summary>
        /// Snapshot from VortexProt.cs
        /// </summary>
        /// <param name="v"></param>
        /// <returns></returns>
        private void WriteVarInt(Int64 n)
        {
            ulong num = ToZigZag(unchecked((ulong)n));
            WriteVarInt(num);
        }

        private ulong ToZigZag(ulong v)
        {
            // Must right-shift with a signed left-hand-side, to ensure an arithmetic 
            // shift. Basically, we want all 0's if MSB is 0 or all 1's if MSB is 1. 
            ulong signbitmask = (ulong)((long)v >> 63);
            return (v << 1) ^ signbitmask;
        }
    }
    #endregion

    /// <summary>
    /// Helper library pulled from IFLIC test cases.
    /// </summary>
    public class LogCollectorCrypto
    {

        private static readonly byte[] keyMask = new byte[] 
        {
            0xbb, 0xe9, 0x98, 0x69, 0xb9, 0x8d, 0xc8, 0xfd, 
            0x8a, 0x69, 0x19, 0xb9, 0x09, 0x88, 0xc8, 0xfd,
            0x2b, 0x09, 0xd9, 0x69, 0x39, 0xa9
        };
        private static readonly byte[] protectedKey = new byte[]
        {
            0xa7, 0x80, 0xa9, 0x04, 0x22, 0x4f, 0xd6, 0x1e, 0x03, 0x5f, 0x51, 0x02, 0xae, 0x34, 0xcb, 0x7a
        };

        private static byte[] GetKey()
        {
            byte[] signingKey = new byte[protectedKey.Length];

            for (int i = 0; i < protectedKey.Length; i++)
            {
                signingKey[i] = (byte)(keyMask[i] ^ protectedKey[i]);
            }

            return signingKey;
        }

        public static bool VerifySignature(byte[] signature, Stream content)
        {
            using (HMACSHA1 hasher = new HMACSHA1(GetKey()))
            {
                content.Seek(0, SeekOrigin.Begin);
                byte[] computedSignature = hasher.ComputeHash(content);

                if (computedSignature.Length != signature.Length)
                {
                    return false;
                }

                for (uint currentByte = 0; currentByte < computedSignature.Length; ++currentByte)
                {
                    if (signature[currentByte] != computedSignature[currentByte])
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public static string CreateSignature(Stream content)
        {
            using (HMACSHA1 hasher = new HMACSHA1(GetKey()))
            {
                byte[] computedSignature = hasher.ComputeHash(content);

                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                foreach (byte chunk in computedSignature)
                {
                    sb.Append(chunk.ToString("X2"));
                }

                return sb.ToString();
            }
        }
    }

    /// <summary>
    /// This class exposes the protected fields of an AAInfo object for writing.
    /// Ripped right out of sts test and modified for my convenience.
    /// </summary>
    public class AAInfoWrapper : xonline.common.service.AAInfo
    {
        // Expose the constructor
        public AAInfoWrapper()
            : base()
        {
            _ipAddressInternet = "";
            _certDeviceId = "";
            _samlToken = "";
        }

        // These properties are serialized to the AuthZ header
        public new ulong PassportPuid { get { return _passportPuid; } set { _passportPuid = value; } }
        public new string IpAddressInternet { set { _ipAddressInternet = value; } }
        public new Floken FlowToken { set { _flowToken = value; } }
        public new ulong? LiveXuid { set { _liveXuid = value; } }
        public new ulong PassportCId { get { return _passportCId; } set { _passportCId = value; } }
        public new DateTime NotAfter { get { return _notAfterDateTime; } set { _notAfterDateTime = value; } }
        public new DateTime IssueInstant { get { return _issueInstantDateTime; } set { _issueInstantDateTime = value; } }
        public new string CertDeviceId { get { return _certDeviceId; } set { _certDeviceId = value; } }
        public string SamlToken { get { return _samlToken; } set { _samlToken = value; } }

        // These properties are not serialized
        public xonline.common.service.XblSamlToken SamlSecurityToken { set { _xblSamlToken = value; } }
        public new System.Net.IPAddress OriginatingIP { set { _originatingIP = value; } }
        public new byte? CountryId { set { _countryId = value; } }
        public new System.Collections.BitArray UserPrivileges { set { _userPrivileges = value; } }

        private VortexEtxMessage message;
                
        public void FillOutAAinfo(VortexEtxMessage message)
        {
            this.message = message;
            if (message != null)
                foreach (VortexEtxEvent evt in message.Batch.Events)
                {
                    foreach (VortexEtxField f in evt.Fields)
                    {
                        FillInData(evt, f, false);
                    }
                    foreach (VortexEtxField f in evt.HeaderFields)
                    {
                        FillInData(evt, f, true);
                    }
                }
        }

        public void FillInData(VortexEtxEvent evt, VortexEtxField f, bool fromHeader)
        {
            if (f.FieldValue is AutoValueTestHelper)
            {
                AutoValueTestHelper avh = (AutoValueTestHelper)f.FieldValue;

                DataField fDef = null;
                if (fromHeader)
                    fDef = evt.GetHeaderDefinition(f.FieldId);
                else
                    fDef = evt.GetFieldDefinition(f.FieldId);
                switch (avh.AvType)
                {

                    case AutoValues.FlowToken:
                        {
                            if (avh.ExpectedValue == null)
                            {
                                if (fDef.InType == DataFieldType.UInt64)
                                    avh.ExpectedValue = (ulong)0;
                                else
                                    avh.ExpectedValue = "FT0";
                            }
                        }
                        break;
                    case AutoValues.Ipv4Address:
                        {
                            if (avh.ExpectedValue == null)
                            {
                                if (fDef.InType == DataFieldType.UInt32)
                                {
                                    avh.ExpectedValue = VortexUtil.ConvertIPToNetwork(VortexUtil.LocalIPAddress());
                                }
                                else
                                    avh.ExpectedValue = VortexUtil.LocalIPAddress().ToString();
                                IpAddressInternet = avh.ExpectedValue.ToString();
                            }
                        }
                        break;
                    case AutoValues.Timestamp:
                        {
                            if (avh.ExpectedValue == null)
                            {
                                if (fDef.InType == DataFieldType.UInt64)
                                    avh.ExpectedValue = (ulong)message.Batch.BaseTimestamp;
                                else if (fDef.InType == DataFieldType.Int64)
                                    avh.ExpectedValue = (long)message.Batch.BaseTimestamp;
                                else
                                    avh.ExpectedValue = DateTime.FromFileTimeUtc(message.Batch.BaseTimestamp).ToString("yyyy/MM/dd HH:mm:ss.fff");
                            }
                        }
                        break;
                    case AutoValues.LogStringId:
                        break;
                    default:
                        avh.ExpectedValue = ""; //Empty string if unsupported.                                    
                        break;
                }
                if (avh.ExpectedValue == null)
                    avh.ExpectedValue = avh.PushValue;
            }
        }

        #region AAInfo Abstract Members

        // No need to implement these.

        protected override void PopulateLiveXuid()
        {
            throw new NotImplementedException();
        }

        protected override void PopulateUserInfo()
        {
            throw new NotImplementedException();
        }

        protected override void PopulateUserPrivileges()
        {
            throw new NotImplementedException();
        }

        #endregion
    }
}

namespace ServerTestFramework.LiveService.Vortex.CAKE
{
    #region CAKE Helpers

    /// <summary>
    /// Base class for NPDB CAKE settings. Defines the general structure of 
    /// what it means to be a CAKE npdb setting and how to write yourself into NPDB.
    /// If you are something that gets written directly into NPDB you must implement
    /// GetMultisettingName() so that NPDBSetting knows where to write the serialized XML.
    /// </summary>
    public class NPDBSetting : IXmlSerializable
    {
        protected virtual string GetMultisettingName()
        {
            throw new NotImplementedException();
        }

        public void AddUpdateToServer()
        {
            Global.XEnv.MultiSettingAdd(Global.XEnv.GetEnv(), VortexUtil.vortex_Component, "-1", "ALL", GetMultisettingName(), ToXmlString());
            Global.XEnv.ForceConfigReload(VortexUtil.vortex_Interface);
        }

        public void DeleteALLFromServer()
        {
            Global.XEnv.MultiSettingDelete(Global.XEnv.GetEnv(), VortexUtil.vortex_Component, "-1", "ALL", GetMultisettingName());
            Global.XEnv.ForceConfigReload(VortexUtil.vortex_Interface);
        }

        public void DeleteFromServer()
        {
            Global.XEnv.MultiSettingDeleteValue(Global.XEnv.GetEnv(), VortexUtil.vortex_Component, "-1", "ALL", GetMultisettingName(), this.ToXmlString());
            Global.XEnv.ForceConfigReload(VortexUtil.vortex_Interface);
        }

        public void LoadFromNPDB()
        {
            throw new NotImplementedException();
        }

        public bool ExistsInServer()
        {
            string[] vals = new string[] { "Remove this later. Don't need this right now since we're not shipping CAKE so I'm just gonna disable it." };//Global.XEnv.MultiSettingRead(this.GetMultisettingName());

            string expectedVal = ToXmlString();
            foreach (string val in vals)
            {
                if (val == expectedVal)
                    return true;
            }
            return false;
        }

        public string ToXmlString()
        {
            MemoryStream stream = new MemoryStream();
            XmlWriter writer = XmlWriter.Create(stream);

            XmlSerializer serializer = new XmlSerializer(this.GetType());
            serializer.Serialize(stream, this);

            if (stream == null || stream.Length == 0)
                return null;

            stream.Flush();
            stream.Position = 0;
            StreamReader sr = new StreamReader(stream);
            string s = sr.ReadToEnd();
            return s.Remove(0, s.IndexOf("\r\n") + 2); //Take out the standard xml header thingy

        }

        #region IXmlSerializable Members

        public virtual System.Xml.Schema.XmlSchema GetSchema()
        {
            throw new NotImplementedException();
        }

        public virtual void ReadXml(XmlReader reader)
        {
            throw new NotImplementedException();
        }

        public virtual void WriteXml(XmlWriter writer)
        {
            throw new NotImplementedException();
        }

        #endregion
    }

    [Serializable]
    public class EventBuilder : NPDBSetting, IXmlSerializable
    {
        private string Name { get; set; }

        [XmlIgnore]
        public Dictionary<string, string> fields = new Dictionary<string, string>();

        public EventBuilder(string name)
            : this()
        {
            this.Name = name;
        }

        public EventBuilder()
        {
            fields = new Dictionary<string, string>();
        }

        public static EventBuilder Create(string name, string[] names, string[] values)
        {
            CAKE.EventBuilder builder = new CAKE.EventBuilder(name);
            for (int k = 0; k < names.Length; k++)
                builder.fields.Add(names[k], values[k]);

            return builder;
        }

        public static EventBuilder Create(string name, string names, string values)
        {
            return Create(name, new string[] { names }, new string[] { values });
        }

        public override void ReadXml(System.Xml.XmlReader reader)
        {
            if (reader.NodeType == XmlNodeType.None)
                reader.ReadToFollowing("EventBuilder");

            this.Name = reader["name"];
            reader.ReadStartElement("EventBuilder");
            if (reader.NodeType == XmlNodeType.None)
                return;
            while (reader.NodeType != System.Xml.XmlNodeType.EndElement)
            {
                string key = reader.Name;
                reader.ReadStartElement();
                string value = reader.ReadString();
                reader.ReadEndElement();
                fields.Add(key, value);
            }
            reader.ReadEndElement();

        }

        public override void WriteXml(System.Xml.XmlWriter writer)
        {
            if (Name != null)
                writer.WriteAttributeString("name", Name);

            foreach (string key in fields.Keys)
            {
                writer.WriteStartElement(key);
                writer.WriteValue(fields[key]);
                writer.WriteEndElement();
            }
        }

        public override System.Xml.Schema.XmlSchema GetSchema()
        {
            return null;
        }
    }

    [Serializable]
    public class EventBuilderRef : NPDBSetting, IXmlSerializable
    {
        [XmlIgnore]
        public string Name { get; set; }

        public EventBuilderRef(string name)
        {
            Name = name;
        }

        public EventBuilderRef()
        {
        }

        public static EventBuilderRef Create(string name)
        {
            CAKE.EventBuilderRef builderRef = new CAKE.EventBuilderRef(name);

            return builderRef;
        }

        public override void ReadXml(System.Xml.XmlReader reader)
        {
            if (reader.NodeType == XmlNodeType.None)
                reader.ReadToFollowing("EventBuilderRef");

            this.Name = reader["name"];
            reader.ReadStartElement("EventBuilderRef");
        }

        public override void WriteXml(System.Xml.XmlWriter writer)
        {
            if (Name != null)
                writer.WriteAttributeString("name", Name);
        }

        public override System.Xml.Schema.XmlSchema GetSchema()
        {
            return null;
        }
    }

    [Serializable]
    public class EventSink : NPDBSetting, IXmlSerializable
    {
        public string Name { get; set; }
        public string InitParams { get; set; }

        [XmlIgnore]
        public Dictionary<string, string> fields = new Dictionary<string, string>();

        public EventSink(string name)
            : this()
        {
            this.Name = name;
        }

        public EventSink()
        {
            fields = new Dictionary<string, string>();
        }

        public static EventSink Create(string name, string[] names, string[] values)
        {
            CAKE.EventSink sink = new CAKE.EventSink(name);
            sink.InitParams = "target=remote;enable=yes";
            for (int k = 0; k < names.Length; k++)
                sink.fields.Add(names[k], values[k]);

            return sink;
        }

        public static EventSink Create(string name, string names, string values)
        {
            return Create(name, new string[] { names }, new string[] { values });
        }

        public override void ReadXml(System.Xml.XmlReader reader)
        {
            if (reader.NodeType == XmlNodeType.None)
                reader.ReadToFollowing("EventSink");

            this.Name = reader["name"];
            this.InitParams = reader["initparams"];
            reader.ReadStartElement("EventSink");
            if (reader.NodeType == XmlNodeType.None)
                return;
            while (reader.NodeType != System.Xml.XmlNodeType.EndElement)
            {
                string key = reader.Name;
                reader.ReadStartElement();
                string value = reader.ReadString();
                reader.ReadEndElement();
                fields.Add(key, value);
            }
            reader.ReadEndElement();

        }

        public override void WriteXml(System.Xml.XmlWriter writer)
        {
            if (Name != null)
                writer.WriteAttributeString("name", Name);

            if (InitParams != null)
                writer.WriteAttributeString("initparams", InitParams);

            foreach (string key in fields.Keys)
            {
                writer.WriteStartElement(key);
                writer.WriteValue(fields[key]);
                writer.WriteEndElement();
            }
        }

        public override System.Xml.Schema.XmlSchema GetSchema()
        {
            return null;
        }
    }

    [Serializable]
    public class Log : NPDBSetting, IXmlSerializable
    {
        [XmlIgnore]
        public List<Stream> Streams { get; set; }

        [XmlIgnore]
        public string Name { get; set; }

        public void AddStream(Stream str)
        {
            Streams.Add(str);
        }

        public void RemoveStream(Stream str)
        {
            RemoveStream(str.Name);
        }

        public void RemoveStream(string name)
        {
            for (int k = 0; k < Streams.Count; k++)
            {
                if (Streams[k].Name == name)
                {
                    Streams.RemoveAt(k);
                    break;
                }
            }
        }

        public Log()
        {
            Streams = new List<Stream>();
        }
        public Log(string name)
            : this()
        {
            Name = name;
        }

        public static Log Create(string name, Stream[] arr)
        {
            CAKE.Log log = new CAKE.Log(name);

            if (arr != null && arr.Length > 0)
            {
                foreach (Stream s in arr)
                {
                    log.AddStream(s);
                }
            }

            return log;
        }

        public static Log Create(string name, Stream arr)
        {
            return Create(name, new Stream[] { arr });
        }

        public override void ReadXml(System.Xml.XmlReader reader)
        {
            if (reader.NodeType == XmlNodeType.None)
                reader.ReadToFollowing("Log");

            this.Name = reader["id"];
            reader.ReadStartElement("Log");

            XmlSerializer serializer = new XmlSerializer(typeof(Stream));

            while (reader.NodeType != System.Xml.XmlNodeType.EndElement && reader.NodeType != XmlNodeType.None)
                Streams.Add((Stream)serializer.Deserialize(reader));
            reader.ReadEndElement();
        }

        public override void WriteXml(System.Xml.XmlWriter writer)
        {
            if (Name != null)
                writer.WriteAttributeString("id", Name);
            XmlSerializer serializer = new XmlSerializer(typeof(Stream));
            foreach (Stream str in Streams)
            {
                serializer.Serialize(writer, str);
            }
        }

        public override System.Xml.Schema.XmlSchema GetSchema()
        {
            return null;
        }


        #region NPDBSetting Members
        protected override string GetMultisettingName()
        {
            //Replace with proper NPDB setting.
            return "vortex_cake_log_config_xml";
        }
        #endregion
    }

    [Serializable]
    public class Query : NPDBSetting, IXmlSerializable
    {
        List<EventSink> sinks;
        [XmlIgnore]
        public string Name { get; set; }

        public void AddSink(EventSink sink)
        {
            sinks.Add(sink);
        }

        public Query()
        {
            sinks = new List<EventSink>();
        }

        public Query(string name)
            : this()
        {
            Name = name;
        }

        public static Query Create(string name, EventSink[] arr)
        {
            CAKE.Query query = new CAKE.Query(name);

            if (arr != null && arr.Length > 0)
            {
                foreach (EventSink s in arr)
                {
                    query.AddSink(s);
                }
            }

            return query;
        }

        public static Query Create(string name, EventSink sink)
        {
            return Create(name, new EventSink[] { sink });
        }

        public override void ReadXml(System.Xml.XmlReader reader)
        {
            if (reader.NodeType == XmlNodeType.None)
                reader.ReadToFollowing("Query");

            this.Name = reader["name"];
            reader.ReadStartElement("Query");
            if (reader.NodeType == XmlNodeType.None)
                return;

            XmlSerializer serializer = new XmlSerializer(typeof(EventSink));

            while (reader.NodeType != System.Xml.XmlNodeType.EndElement && reader.NodeType != XmlNodeType.None)
                sinks.Add((EventSink)serializer.Deserialize(reader));
            reader.ReadEndElement();
        }

        public override void WriteXml(System.Xml.XmlWriter writer)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(EventSink));

            if (Name != null)
                writer.WriteAttributeString("name", Name);

            foreach (EventSink evtSink in sinks)
            {
                serializer.Serialize(writer, evtSink);
            }
        }

        public override System.Xml.Schema.XmlSchema GetSchema()
        {
            return null;
        }

        #region NPDBSetting Members
        protected override string GetMultisettingName()
        {
            //Replace with proper NPDB setting.
            return "vortex_cake_query_config_xml";
        }
        #endregion
    }

    [Serializable]
    public class Stream : NPDBSetting, IXmlSerializable
    {
        [XmlIgnore]
        public List<EventBuilderRef> BuilderRefs { get; set; }

        [XmlIgnore]
        public List<EventBuilder> Builders { get; set; }

        [XmlIgnore]
        public string Name { get; set; }


        public Stream()
        {
            Builders = new List<EventBuilder>();
            BuilderRefs = new List<EventBuilderRef>();
        }
        public Stream(string name)
            : this()
        {
            Name = name;
        }

        public static Stream Create(string name, EventBuilder builder)
        {
            CAKE.Stream stream = new CAKE.Stream(name);
            stream.Builders.Add(builder);
            return stream;
        }

        public static Stream Create(string name, EventBuilderRef builderRef)
        {
            CAKE.Stream stream = new CAKE.Stream(name);
            stream.BuilderRefs.Add(builderRef);
            return stream;
        }

        public override void ReadXml(System.Xml.XmlReader reader)
        {
            if (reader.NodeType == XmlNodeType.None)
                reader.ReadToFollowing("Stream");

            this.Name = reader["name"];
            reader.ReadStartElement("Stream");


            XmlSerializer serializer = new XmlSerializer(typeof(EventBuilder));
            XmlSerializer refSerializer = new XmlSerializer(typeof(EventBuilderRef));

            while (reader.NodeType != System.Xml.XmlNodeType.EndElement && reader.NodeType != XmlNodeType.None)
            {
                if (reader.Name == "EventBuilder")
                    Builders.Add((EventBuilder)serializer.Deserialize(reader));
                else if (reader.Name == "EventBuilderRef")
                    BuilderRefs.Add((EventBuilderRef)refSerializer.Deserialize(reader));
            }

            reader.ReadEndElement();

        }

        public override void WriteXml(System.Xml.XmlWriter writer)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(EventBuilder));
            XmlSerializer refSerializer = new XmlSerializer(typeof(EventBuilderRef));

            if (Name != null)
                writer.WriteAttributeString("name", Name);

            foreach (EventBuilder builder in Builders)
                serializer.Serialize(writer, builder);

            foreach (EventBuilderRef builderRef in BuilderRefs)
                serializer.Serialize(writer, builderRef);
        }

        public override System.Xml.Schema.XmlSchema GetSchema()
        {
            return null;
        }
    }
    #endregion
}
