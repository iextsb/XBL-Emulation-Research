using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Threading;

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace AntiDos
{
    /// <summary>
    /// A normal client behaves in a pattern that is within the limits of what a real user might do 
    /// (at least for a short time).  They will most likely never have more than 1 request in progress.
    /// They should never be blocked, unless blocking has become enabled.
    /// 
    /// An abnormal client is a rogue that is trying to do something bad to us.  They will often be blocked.
    /// </summary>
    public class Client
    {
        #region SubTypes

        public enum Behavior
        {
            /// <summary>Normal: Somewhat bursty but still has relative pauses between requests.</summary>
            Human,
            /// <summary>Normal: Constant stream of requests at regular intervals.</summary>
            Clockwork,
            /// <summary>
            /// Both: Constant stream of requests with no pauses, depending on server response time this may be few 
            /// or many.  Every one of these permanently occupies 1 request on the server side.
            /// </summary>
            Constant,
            /// <summary>
            /// Abnormal: A never ending stream of requests is unleashed, the result is read in to check that it 
            /// is what is expected.
            /// </summary>
            Flood,
            /// <summary>
            /// Abnormal: A never ending stream of requests is unleashed, with no care for the results except to 
            /// empty the incoming buffers.
            /// </summary>
            Relentless,
        }

        #endregion

        #region Statics

        protected static Report _report = null;

        /// <summary>
        /// A basic request for the AntiDosXRL.
        /// </summary>
        protected static byte[] StandardAntiDosRequest;

        static Client ()
        {
            _report = new Report("AntiDosClient");

            HttpClient.Request req = new HttpClient.Request(AntiDos.Target.Address.ToString(), AntiDos.AntiDosXRL);
            req.Method = "POST";
            req.OtherHeaders.AddLast("Content-type: text/xml");
            req.SetContentLengthAndBody(AATest.Reflector.CreateReflectorRequestBody(
                AATest.Reflector.RequestParameters.ResponseWaitShort, (byte) 20));
            StandardAntiDosRequest = req.ToBytes();
        }

        #endregion

        #region Fields

        public ClientInfo ClientInfo = null;
        public double Scale = 1.0;
        public DateTime BanTime = DateTime.MinValue;

        protected HttpClient _http_client = null;
        protected AntiDosState _antidos_state = null;
        protected Behavior _state = Behavior.Human;
        protected RandomEx _rand = new RandomEx();
        protected Queue<bool> _block_map = new Queue<bool>();

        protected List<Client> _flood_subclients = null;

        /// <summary>
        /// This is used to tell all of the Clients to stop.  Hopefully.
        /// </summary>
        protected ManualResetEvent CancelSignaler;
        protected bool _running = false;

        internal volatile int RequestsInProgress = 0;

        #endregion

        public Behavior State
        {
            get { return _state; }
            set
            {
                _state = value;

                switch (_state)
                {
                    case Behavior.Human:
                    case Behavior.Clockwork:
                    case Behavior.Constant:
                    case Behavior.Flood:
                    case Behavior.Relentless:
                        // lazy do-nothings...
                        break;

                    default:
                        throw new Exception("Implement me!");
                }
            }
        }

        public double TotalScale
        {
            get
            {
                return _antidos_state.Scale * Scale;
            }
        }

        public Client (AntiDosState antiDosState)
        {
            _antidos_state = antiDosState;
            CancelSignaler = new ManualResetEvent(false);
        }

        #region Work Functions

        #region Human

        protected void HumanReceiveResponse (HttpClient.Response response)
        {
            try
            {
                CheckResponse(response);

                double val = _rand.NextDouble();
                int timeout = 0;

                if (val < 0.2)
                {
                    timeout = _rand.Next(2000);
                }
                else if (val < 0.6)
                {
                    timeout = 8000 + _rand.Next(6000);
                }
                else
                {
                    timeout = 30000 + _rand.Next(90000);
                }

                ThreadPool.RegisterWaitForSingleObject(CancelSignaler, new WaitOrTimerCallback(HumanNextTick),
                    null, timeout, true);
            }
            catch (Exception e)
            {
                HandleException(e);
            }
        }

        protected void HumanNextTick (object state, bool timeout)
        {
            try
            {
                if (timeout && _running)
                {
                    SendReceiveAsync(StandardAntiDosRequest, true, HumanReceiveResponse);
                }

                // if we did not time out, then we have been signaled to cancel, do nothing and we will die out
            }
            catch (Exception e)
            {
                HandleException(e);
            }
        }

        #endregion

        #region Clockwork

        protected void ClockworkReceiveResponse (HttpClient.Response response)
        {
            try
            {
                CheckResponse(response);

                ThreadPool.RegisterWaitForSingleObject(CancelSignaler, new WaitOrTimerCallback(ClockworkNextTick),
                    null, 1000, true);
            }
            catch (Exception e)
            {
                HandleException(e);
            }
        }

        protected void ClockworkNextTick (object state, bool timeout)
        {
            try
            {
                if (timeout && _running)
                {
                    SendReceiveAsync(StandardAntiDosRequest, true, ClockworkReceiveResponse);
                }

                // if we did not time out, then we have been signaled to cancel, do nothing and we will die out
            }
            catch (Exception e)
            {
                HandleException(e);
            }
        }

        #endregion

        #region Constant

        protected void ConstantReceiveResponse (HttpClient.Response response)
        {
            try
            {
                CheckResponse(response);

                if (_running)
                {
                    SendReceiveAsync(StandardAntiDosRequest, true, ConstantReceiveResponse);
                }
            }
            catch (Exception e)
            {
                HandleException(e);
            }
        }

        #endregion

        #region Relentless

        protected void RelentlessAssault (object useless)
        {
            try
            {
                _http_client.Connect();

                byte[] temp = new byte[4096];
                _http_client.Socket.BeginReceive(temp, 0, 4096, SocketFlags.None,
                    new AsyncCallback(RelentlessAssaultResponseDrain), temp);

                while (_running)
                {
                    //_http_client.SendRequestAsync(StandardAntiDosRequest);
                    _http_client.Socket.Send(StandardAntiDosRequest);
                }
            }
            catch (Exception e)
            {
                HandleException(e);
            }
        }

        protected void RelentlessAssaultResponseDrain (IAsyncResult result)
        {
            try
            {
                int size = _http_client.Socket.EndReceive(result);

                byte[] temp = (byte[]) result.AsyncState;

                if (size == temp.Length)
                {
                    while (_http_client.Socket.Available > 0)
                    {
                        _http_client.Socket.Receive(temp, Math.Min(_http_client.Socket.Available, temp.Length),
                            SocketFlags.None);
                    }
                }

                if (_running)
                {
                    _http_client.Socket.BeginReceive(temp, 0, 4096, SocketFlags.None,
                        new AsyncCallback(RelentlessAssaultResponseDrain), temp);
                }
            }
            catch (Exception e)
            {
                HandleException(e);
            }
        }

        #endregion

        #endregion

        /// <summary>
        /// Initializes the client with the given client info.  After this it is ready to send data.
        /// </summary>
        /// <param name="clientInfo">The client info to use for sending requests.</param>
        public void Initialize (ClientInfo clientInfo)
        {
            ClientInfo = clientInfo;

            // A port of 0 means a locally bound IP
            if (clientInfo.ClientEndPoint.Port == 0)
            {
                _http_client = new HttpClient(AntiDos.Target);
                _http_client.Socket.Bind(clientInfo.ClientEndPoint);
            }
            // A port other than 0 means a remote TCP relay, we are going to start the relay also
            else
            {
                throw new Exception("Implement me!");
            }
        }

        /// <summary>
        /// Starts the client a runnin'.
        /// </summary>
        public void Start ()
        {
            CancelSignaler.Reset();
            _running = true;

            switch (_state)
            {
                case Behavior.Human:
                    SendReceiveAsync(StandardAntiDosRequest, true, HumanReceiveResponse);
                    break;

                case Behavior.Clockwork:
                    SendReceiveAsync(StandardAntiDosRequest, true, ClockworkReceiveResponse);
                    break;

                case Behavior.Constant:
                    SendReceiveAsync(StandardAntiDosRequest, true, ConstantReceiveResponse);
                    break;

                case Behavior.Flood:
                    _flood_subclients = new List<Client>(1000);

                    lock (_flood_subclients)
                    {
                        for (int i = 0; i < 1000; ++i)
                        {
                            Client temp = new Client(_antidos_state);

                            temp.Initialize(ClientInfo);
                            temp.State = Behavior.Constant;
                            temp.Start();

                            _flood_subclients.Add(temp);
                        }
                    }
                    break;

                case Behavior.Relentless:
                    ThreadPool.QueueUserWorkItem(new WaitCallback(RelentlessAssault));
                    break;

                default:
                    throw new Exception("Implement me!");
            }
        }

        /// <summary>
        /// Stops the client from running, hopefully.
        /// </summary>
        public void Stop ()
        {
            CancelSignaler.Set();
            _running = false;

            if (_flood_subclients != null)
            {
                lock (_flood_subclients)
                {
                    foreach (Client cli in _flood_subclients)
                    {
                        cli.Stop();
                    }
                }
            }
        }

        /// <summary>
        /// Handles an exception.
        /// </summary>
        /// <param name="e">The exception.</param>
        public static void HandleException (Exception e)
        {
            _report.Error(e.ToString());
        }

        #region Send/Receive Functions

        protected void SendReceiveAsync (byte[] buff, bool readBody, HttpClient.AsyncResponseCallback callback)
        {
            try
            {
                _block_map.Enqueue(_antidos_state.BeginRequest(this));
                _http_client.SendReceiveAsync(buff, readBody, callback);
            }
            catch
            {
                _antidos_state.EndRequest(this);

                throw;
            }
        }

        protected void CheckResponse (HttpClient.Response response)
        {
            _antidos_state.EndRequest(this);
            bool expect = _block_map.Dequeue();

            // check for OK/Blocked/Error
            if (response == null)
            {
                _antidos_state.ReportNoResponse();
            }
            else if (response.Status == 200)
            {
                if (expect)
                {
                    _antidos_state.ReportGoodResponse();
                }
                else
                {
                    _antidos_state.ReportFalsePositive();
                }
            }
            else if (response.Status == 503)
            {
                if (expect)
                {
                    _antidos_state.ReportFalseNegative();
                }
                else
                {
                    _antidos_state.ReportBlockedResponse();
                }
            }
            else
            {
                _antidos_state.ReportErrorResponse(response.Status);
            }
        }

        #endregion
    }
}
