using System;
using System.Threading;
using System.Net;
using System.Runtime.InteropServices;

using livetest.core;

using ServerTestFramework.LiveService.Auth;

namespace livetest.samples.XMACS {

    /// <summary>
    ///  The XMACSWorker class has two types of tasks. One of the tasks is to
    ///  sign in to the XMACS and create a new machine account. The other task
    ///  is to reuse a machine account and sign in to the XMACS. Each platform
    ///  has this pair of tasks. After the XMACSWorker sends the request to the
    ///  XMACS, it waits in a system thread for a response. At the time the 
    ///  request is sent, the XMACSWorker registers itself with a
    ///  TimeoutManager. This TimeoutManager will cause the XMACSWorker to end
    ///  its waiting and log an error to Report held by the XMACSCM class.
    /// </summary>
    public class XMACSWorker : UDPWorker {

        // Statics
        static TimeoutManager timeoutManager = new TimeoutManager(1000);
        const int TIMEOUT = 30000; // in ms

        // Member Variables
        public XmacsClient xmacsClient;
        int timeoutID;


        public XMACSWorker () { }


        /// <summary>Starts the XMACS sign-in process.</summary>
        public void BeginSignIn () {
            try {
                xmacsClient.BuildRequest();

                StartReceive(xmacsClient.ReceivePacketBuffer,
                             0, xmacsClient.ReceivePacketBuffer.Length,
                             new ReceiveCallback(SignInComplete));

                timeoutID = timeoutManager.Add(
                    delegate() {
                        EndReceive(true);
                        XMACSCM.XMACSReport.Error("Worker timedout: "+xmacsClient.Context.ClientType);
                        Fail("Worker timedout waiting for a response from the XMACS.");
                        Finish();

                    }, TIMEOUT);

                //Send it
                SendTo(xmacsClient.SendPacketBuffer, 0, xmacsClient.SendPacketBufferLength, xmacsClient.IpServer);

            } catch (Exception e) {
                EndReceive(true);
                HandleException(e);
                Finish();
            }
        }


        // Executed if this worker receives a response from the XMACS before 
        // the expiration of the timeout.
        void SignInComplete (EndPoint sender, int bytesReceived)
        {
            timeoutManager.Remove(timeoutID);

            if(_Exception == null)
            {
                try
                {
                    xmacsClient.ReceivePacketBufferLength = bytesReceived;
                    xmacsClient.VerifyResponse();
                }
                catch(Exception e)
                {
                    HandleException(e);
                }
            }

            Finish();
        }


        // Handles any exceptions encountered in this worker. Notice that it 
        // makes sure to remove the worker from the TimeoutManager, otherwise 
        // the timeout delegate will be launched after the worker starts 
        // working on its next task.
        void HandleException (Exception e) 
        {
            timeoutManager.Remove(timeoutID);
            XMACSCM.XMACSReport.Error(xmacsClient.Context.ClientType+"--"+e.ToString());
            _Exception = e;
        }
    }
}