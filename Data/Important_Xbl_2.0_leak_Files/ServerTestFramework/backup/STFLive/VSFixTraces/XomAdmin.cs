using System;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections;

using STF.common.service;

namespace STF.common.mgmt
{
    // this class provides a simple, syncronous, way to issue xon management
    // commands remotely
    [ComVisible(false)]
    public class XomAdminSession
    {
        // this constant is taken from private\mgmt\inc\xomcontrolprot.h
        // don't change it unless you're chaning xomcontrolprot.h.
        // it came first, so it's the master copy
        const int XOMCTRL_ADMIN_PORT = 4100;

        private Socket m_socket;
        private NetworkStream m_networkStream;

        private StreamReader m_streamReader;
        private delegate int StreamReaderReadBlock(char[] rgc, int iIndex, int iMaxCount);
        private delegate string StreamReaderReadLine();
        private StreamReaderReadBlock m_delegateStreamReaderReadBlock;
        private StreamReaderReadLine m_delegateStreamReaderReadLine;

        private StreamWriter m_streamWriter;
        private delegate void StreamWriterWrite(string s);
        private StreamWriterWrite m_delegateStreamWriterWrite;

        // this is the constructor we expect to use most of the time, which knows
        // the port we're trying to connect to. The other constructor is useful
        // for unit testing purposes
        public XomAdminSession(IPAddress ipAddress) : this(ipAddress, XOMCTRL_ADMIN_PORT)
        {
        }

        public XomAdminSession(IPAddress ipAddress, int iPort)
        {
            m_socket = new Socket(
                ipAddress.AddressFamily, 
                SocketType.Stream, 
                ProtocolType.Tcp);

            IPEndPoint ipEndPoint = new IPEndPoint(ipAddress, iPort);

            m_socket.Connect(ipEndPoint);

            // new network stream to wrap the raw socket
            m_networkStream = new NetworkStream(m_socket);

            // a stream reader to wrap the network stream using ASCII encoding
            // the C++ code that implement xmgmtsrv uses char* with the expectation
            // that all messages are text, so ASCII is the right choice.
            m_streamReader = new StreamReader(m_networkStream, new ASCIIEncoding());
            
            // delgates for the stream reader methods we want to be able to call asyncronously
            m_delegateStreamReaderReadBlock = new StreamReaderReadBlock(m_streamReader.ReadBlock);
            m_delegateStreamReaderReadLine = new StreamReaderReadLine(m_streamReader.ReadLine);

            // a stream writer around the network stream using ASCII encoding
            m_streamWriter = new StreamWriter(m_networkStream, new ASCIIEncoding());

            // without this, our command doesn't get sent in a timely fashion, and
            // we'll timeout waiting for the reply to command that still sitting in
            // an output buffer on our machine!
            m_streamWriter.AutoFlush = true;

            // delgate for the stream writer method we want to be able to call asyncronously
            m_delegateStreamWriterWrite = new StreamWriterWrite(m_streamWriter.Write);
        }

        public void Close()
        {
            m_streamReader.Close();
            m_streamWriter.Close();
            m_networkStream.Close();
            m_socket.Shutdown(SocketShutdown.Both);
            m_socket.Close();
        }

        public void SendRequest(
            string sRequest,
            int iTimeoutMilliseconds,
            out string[] rgsResponses,
            out int hrResultCode
        )
        {
            HResult hr;
            SendRequest(sRequest, iTimeoutMilliseconds, out rgsResponses, out hr);
            hrResultCode = (int) (uint) hr;
        }
        
        public void SendRequest(
            string sRequest,
            int iTimeoutMilliseconds,
            out string[] rgsResponses,
            out HResult hrResultCode
        )
        {
            if (sRequest == null)
            {
                throw new ArgumentNullException("sRequest");
            }

            // add \r\n to the request string, if they are not already there...
            if (!sRequest.EndsWith("\r\n"))
            {
                sRequest += "\r\n";
            }

            WriteString(sRequest, iTimeoutMilliseconds);

            // reply is in the following format:
            // first comes zero or more response blocks
            // each response block is in the form of:
            // Size=<size-of-response-block-in-bytes>\r\n<response-block>
            // after all response blocks comes the result block
            // the result block is in the form of:
            // Result=<unsigned-32bit-result-code>\r\n

            ArrayList alResponses = new ArrayList();
            while(true)
            {
                // read a line
                string sLine = ReadLine(iTimeoutMilliseconds);

                // split the line into the token before the = 
                // and the value after the =
                string[] sLineSplit = sLine.Split('=');

                // make sure we have two parts
                if (sLineSplit.Length != 2)
                {
                    string sErr = "Format of admin command response is not correct. "
                        + "Admin command: " + sRequest
                        + "Invalid response fragment: " + sLine;
                    throw new XomException(sErr);
                }

                // let's be nice about accepting whitespace and case
                string sBlockType = sLineSplit[0].Trim().ToUpper();
                string sBlockData = sLineSplit[1].Trim().ToUpper();

                if (sBlockType == "SIZE")
                {
                    // how big is the response block?
                    int iSize;
                    try
                    {
                        iSize = (int)UInt32.Parse(sBlockData);
                    }
                    catch (Exception e)
                    {
                        string sErr = "Unable to parse size of admin command response. "
                            + "Admin command: " + sRequest
                            + "Invalid response fragment: " + sLine
                            + "Exception details: " + e.Message;
                        throw new XomException(sErr);
                    }

                    string sResponse = ReadString(iSize, iTimeoutMilliseconds);
                    alResponses.Add(sResponse);
                }
                else if (sBlockType == "RESULT")
                {
                    // parse the result code
                    try
                    {
                        hrResultCode = UInt32.Parse(sBlockData);
                    }
                    catch (Exception e)
                    {
                        string sErr = "Unable to parse result code in admin command response. "
                            + "Admin command: " + sRequest
                            + "Invalid response fragment: " + sLine
                            + "Exception details: " + e.Message;
                        throw new XomException(sErr);
                    }
                    // this marks the end of the command response, so break out of the loop
                    break;
                }
                else
                {
                    // only "Size" and "Result" are expected!
                    string sErr = "Unknown admin command response. "
                        + "Admin command: " + sRequest
                        + "Unknown response fragment: " + sLine;
                    throw new XomException(sErr);
                }
            }

            // translate the array list into an array to return
            rgsResponses = new string[alResponses.Count];
            alResponses.CopyTo(rgsResponses);
        }

        // a little wrapper around SendRequest that composes a command string
        public void SendCommand(
            string sProcess,
            string sComponent,
            string sCommand,
            int iTimeoutMilliseconds,
            out string[] rgsResponses,
            out int hrResultCode
        )
        {
            HResult hr;
            SendCommand(sProcess, sComponent, sCommand, iTimeoutMilliseconds, out rgsResponses, out hr);
            hrResultCode = (int) (uint) hr;
        }

        public void SendCommand(
            string sProcess,
            string sComponent,
            string sCommand,
            int iTimeoutMilliseconds,
            out string[] rgsResponses,
            out HResult hrResultCode
        )
        {
            // need to have either a process or a compoent to send the command to
            if (sProcess == null && sComponent == null)
            {
                throw new ArgumentNullException("sProcess and sComponent");
            }

            // need to have a command
            if (sCommand == null)
            {
                throw new ArgumentNullException("sCommand");
            }

            // assemble the request string
            string sRequest
                = "exec "
                + (sProcess == null ? String.Empty : sProcess)
                + ":"
                + (sComponent == null ? String.Empty : sComponent)
                + " "
                + sCommand;

            // send the request
            SendRequest(sRequest, iTimeoutMilliseconds, out rgsResponses, out hrResultCode);
        }

        // a wrapper to grab and parse the output of the list command into a
        // convenient form
        public XomProcessComponentPair[] List(int iTimeoutMilliseconds)
        {
            string[] rgsResponses = null;
            int hrResultCode = -1;
            SendRequest(
                "list",
                iTimeoutMilliseconds,
                out rgsResponses,
                out hrResultCode);
            if (hrResultCode != 0)
            {
                throw new XomException(
                    "non-zero hresult returned from 'list' request. hr=" 
                    + hrResultCode.ToString());
            }

            XomProcessComponentPair[] rgXomProcessComponentPairs 
                = new XomProcessComponentPair[rgsResponses.Length];
            for (int i = 0; i < rgsResponses.Length; ++i)
            {
                string sResponse = rgsResponses[i];

                // we expect one process / component pair per response
                // the expected format of each response is:
                // process-name(pid) component-name

                // trim the string, then split it on the space in the middle
                string[] rgsResponseSplit = sResponse.Trim().Split(' ');

                // we should only get two parts from the split
                if (rgsResponseSplit.Length != 2)
                {
                    throw new XomException("Unable to parse response to list command. Reponse fragment: "
                        + sResponse);
                }

                // the second part is the component name
                string sComponent = rgsResponseSplit[1];

                // if we split again on the '('character, we'll get the process name by itself
                string []rgsProcessSplit = rgsResponseSplit[0].Split('(');

                // again, we should only get two parts from the split
                if (rgsProcessSplit.Length != 2)
                {
                    throw new XomException("Unable to parse response to list command. Reponse fragment: "
                        + sResponse);
                }

                // the first part is the process name
                string sProcess = rgsProcessSplit[0];

                // now create the process component pair object in the array
                rgXomProcessComponentPairs[i] = new XomProcessComponentPair(sProcess, sComponent);
            }

            // done, return the array
            return rgXomProcessComponentPairs;
        }

        private string ReadLine(int iTimeoutMilliseconds)
        {
            IAsyncResult iAsyncResult = m_delegateStreamReaderReadLine.BeginInvoke(null, null);

            // wait for up to iTimeoutMilliseconds for the read operation
            // to complete
            bool bSignal = iAsyncResult.AsyncWaitHandle.WaitOne(iTimeoutMilliseconds, false);
            if (!bSignal)
            {
                // the wait timed out!
                throw new XomException("Error: " 
                    + iTimeoutMilliseconds 
                    + " millisecond timeout expired waiting for response from admin server");
            }

            string sLine = m_delegateStreamReaderReadLine.EndInvoke(iAsyncResult);
            return sLine;
        }

        private string ReadString(int iLength, int iTimeoutMilliseconds)
        {
            int iTotalCharsRead = 0;
            char[] rgc = new char[iLength];

            while (iTotalCharsRead < iLength)
            {
                IAsyncResult iAsyncResult 
                    = m_delegateStreamReaderReadBlock.BeginInvoke(
                        rgc,
                        iTotalCharsRead, 
                        iLength - iTotalCharsRead,
                        null, 
                        null);

                // wait for up to iTimeoutMilliseconds for the read operation
                // to complete
                bool bSignal = iAsyncResult.AsyncWaitHandle.WaitOne(iTimeoutMilliseconds, false);
                if (!bSignal)
                {
                    // the wait timed out!
                    throw new XomException("Error: " 
                        + iTimeoutMilliseconds 
                        + " millisecond timeout expired waiting for response from admin server");
                }

                iTotalCharsRead += m_delegateStreamReaderReadBlock.EndInvoke(iAsyncResult);
            }

            return new String(rgc);
        }

        private void WriteString(string s, int iTimeoutMilliseconds)
        {
            IAsyncResult iAsyncResult 
                = m_delegateStreamWriterWrite.BeginInvoke(
                    s,
                    null, 
                    null);

            // wait for up to iTimeoutMilliseconds for the read operation
            // to complete
            bool bSignal = iAsyncResult.AsyncWaitHandle.WaitOne(iTimeoutMilliseconds, false);
            if (!bSignal)
            {
                // the wait timed out!
                throw new XomException("Error: " 
                    + iTimeoutMilliseconds 
                    + " millisecond timeout expired waiting for response from admin server");
            }

            m_delegateStreamWriterWrite.EndInvoke(iAsyncResult);
        }
    }


    [ComVisible(false)]
    public class XomProcessComponentPair
    {
        private string m_sProcess;
        private string m_sComponent;

        public string Process
        {
            get
            {
                return m_sProcess;
            }
        }

        public string Component
        {
            get
            {
                return m_sComponent;
            }
        }

        public XomProcessComponentPair(string sProcess, string sComponent)
        {
            if (sProcess == null)
            {
                throw new ArgumentNullException("sProcess");
            }
            if (sComponent == null)
            {
                throw new ArgumentNullException("sComponent");
            }

            m_sProcess = sProcess;
            m_sComponent = sComponent;
        }
    }

    [ComVisible(false)]
    public class XomException : ApplicationException
    {
        public XomException() : base() {}
        public XomException(string s) : base(s) {}
        protected XomException(
            System.Runtime.Serialization.SerializationInfo si,
            System.Runtime.Serialization.StreamingContext sc
        ) : base(si, sc) {}
        public XomException(string s, Exception e) : base(s, e) {}
    }
}

