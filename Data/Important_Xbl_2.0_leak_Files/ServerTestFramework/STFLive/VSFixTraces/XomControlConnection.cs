using System;
using System.IO;
using System.Text;
using SysDiag = System.Diagnostics ;
using System.Threading;
using System.Runtime.InteropServices;
using System.Security.Principal;

using STF.common.service;

namespace STF.common.mgmt
{
[ComVisible(false)]
public static class XomControlConnection
{

    const uint XOMCTRL_MAXPROCESSNAME = 256;
    const uint XOMCTRL_MAXCOMPONENTNAME = 256;
    const uint XOMCTRL_MAXMESSAGESIZE = 30720;
    const int PIPE_BUFFER_SIZE = (int)XOMCTRL_MAXMESSAGESIZE;

    const uint XOMCTRLMSGID_REGISTER = 0x01;
    const uint XOMCTRLMSGID_REQUEST = 0x02;
    const uint XOMCTRLMSGID_RESPONSE = 0x03;
    const uint XOMCTRLMSGID_RESPONSE_DONE = 0x04;

    class RegisterMsg
    {
        public uint Size = 12 + XOMCTRL_MAXPROCESSNAME + XOMCTRL_MAXCOMPONENTNAME;
        public uint Type = XomControlConnection.XOMCTRLMSGID_REGISTER;
        public uint ProcessId = 0;
        public string ProcessName = "";
        public string ComponentName = "";


        public void Write(PipeStream pipe, UTF8Encoding enc)
        {
            byte[] processNameBytes = enc.GetBytes(ProcessName);
            byte[] componentNameBytes = enc.GetBytes(ComponentName);

            pipe.Writer.Write(Size);
            pipe.Writer.Write(Type);
            pipe.Writer.Write(ProcessId);

            pipe.Writer.Write(processNameBytes);
            if (processNameBytes.Length < XOMCTRL_MAXPROCESSNAME)
            {
                pipe.Writer.Write(new byte[XOMCTRL_MAXPROCESSNAME - processNameBytes.Length]);
            }

            pipe.Writer.Write(componentNameBytes);
            if (componentNameBytes.Length < XOMCTRL_MAXPROCESSNAME)
            {
                pipe.Writer.Write(new byte[XOMCTRL_MAXCOMPONENTNAME - componentNameBytes.Length]);
            }

            pipe.Flush();

        }
    }

    class RequestMsg
    {
        public uint Size = 0;
        public uint Type = XomControlConnection.XOMCTRLMSGID_REQUEST;
        public uint RequestId;
        public string Message = "";

        public byte[] SizeBytes = new byte[4];

        public void Read(byte[] bytes, int cb, UTF8Encoding enc)
        {
            MemoryStream memstream = new MemoryStream(bytes);
            BinaryReader reader = new BinaryReader(memstream);

            if (cb <= 12)
            {
                Xom.NtEvent( XEvent.Id.COMMON_HACK_4, "Invalid control message received! Size=" + Size + "; Expected size > 12." );
                Type = 0;
                return;
            }

            Size = reader.ReadUInt32();
            if (Size != cb)
            {
                Xom.NtEvent( XEvent.Id.COMMON_HACK_5, "Invalid control message received! Size (" + Size + ") != msg size (" + cb + ")" );
                Type = 0;
                return;
            }

            Type = reader.ReadUInt32();
            if (Type != XomControlConnection.XOMCTRLMSGID_REQUEST)
            {
                Xom.NtEvent( XEvent.Id.COMMON_HACK_6, "Invalid control message received! Type=" + Type + "; Expected Type=" + XomControlConnection.XOMCTRLMSGID_REQUEST );
                Type = 0;
                return;
            }

            RequestId = reader.ReadUInt32();
            Message = enc.GetString(reader.ReadBytes((int)Size - 12));
        }

    }


    class ResponseMsg
    {
        public const uint ResponseMsgSize = 12;  // plus message body 

        public uint Type = XomControlConnection.XOMCTRLMSGID_RESPONSE;
        public uint RequestId = 0;
        public string Message = "";

        public void Write(PipeStream pipe, UTF8Encoding enc)
        {
            byte[] messageBytes = enc.GetBytes(Message);
            uint messageSize = (uint)messageBytes.Length;
            uint messageIndex = 0;  // once in a while, I miss pointers
            
            while (messageSize > 0)
            {
                // Don't exceed max message size, or else xmgmtsrv will fizzle and burn.
                uint bytesToSend = Math.Min(
                    messageSize, 
                    XomControlConnection.XOMCTRL_MAXMESSAGESIZE - ResponseMsgSize);

                pipe.Writer.Write(ResponseMsgSize + bytesToSend);
                pipe.Writer.Write(Type);
                pipe.Writer.Write(RequestId);
                pipe.Writer.Write(messageBytes, (int)messageIndex, (int)bytesToSend);

                messageSize -= bytesToSend;
                messageIndex += bytesToSend;
            }
            
            pipe.Flush();
        }
    }

    class ResponseDoneMsg
    {
        public uint Size = 16;
        public uint Type = XomControlConnection.XOMCTRLMSGID_RESPONSE_DONE;
        public uint RequestId = 0;
        public HResult hr = HResult.S_OK;

        public void Write(PipeStream pipe, UTF8Encoding enc)
        {
            pipe.Writer.Write(Size);
            pipe.Writer.Write(Type);
            pipe.Writer.Write(RequestId);
            pipe.Writer.Write(hr);
            pipe.Flush();
        }
    }

    public static void Startup()
    {
        Connect();
        _timer = new System.Threading.Timer(new TimerCallback(XmgmtWatchDogFunc), _id, 30 * 1000, 30 * 1000);
        _init = true;
    }

    private static void Connect()
    {
        if (_pipe != null)
        {
            return;
        }

        // Try to get a global lock, multiple timers events or callers
        // should be protected from multi-init problems
        lock (objectLock)
        {
            try
            {
                // Allow quick test above but serialize access to initialization
                // code path
                if(_pipe != null)
                {
                    return;
                }

                // Use a cached identity so that we can restart the xomcontrolconnection
                // from the health URL. This is required to reopen the pipe connection.
                // and property run the watchdog
                if(null == _id)
                {
                    _id = WindowsIdentity.GetCurrent();
                }
                else
                {
                    _id.Impersonate();
                }

                _pipe = new PipeStream("\\\\.\\pipe\\xmgmtsrvpipe", PIPE_BUFFER_SIZE);

                // register
                RegisterMsg msg = new RegisterMsg();
                msg.ProcessId = (uint) SysDiag.Process.GetCurrentProcess().Id;
                msg.ProcessName = SysDiag.Process.GetCurrentProcess().MainModule.ModuleName;
                msg.ComponentName = XomLoggingControl.AssemblyName;

                if (msg.ProcessName.EndsWith(".exe", StringComparison.InvariantCultureIgnoreCase))
                {
                    msg.ProcessName = msg.ProcessName.Substring(0, msg.ProcessName.Length - 4);
                }

                msg.Write(_pipe, _enc);

                StartReading();

                Xom.NtEvent( XEvent.Id.COMMON_INFO_46, "Connection with Xmgmtsrv is established."  );

            }
            catch(Exception e)
            {
                Xom.NtEvent( XEvent.Id.COMMON_CONFIG_252, e, "Failed to connect to Xmgmtsrv. No remote administration is available.");
                _pipe = null;
            }
        }
    }

    private static void StartReading()
    {
        try
        {
            lock (objectLock)
            {
                if( ( _pipe != null ) && _pipe.CanRead )
                {
                    byte[] buf= new byte[PIPE_BUFFER_SIZE];

                    _pipe.BeginRead(buf, 0, PIPE_BUFFER_SIZE, new AsyncCallback(XomControlConnection.ReadMessage), buf);
                }
            }
        }
        catch(Exception e)
        {
            Xom.NtEvent( XEvent.Id.MGMT_READ_FAILURE, e, "XomControlConnection.StartReading() failed to begin reading, the pipe connection will be released.");
            Disconnect();
        }
    }

    public static void ReadMessage(IAsyncResult ar)
    {
        int cb = 0;

        try
        {
            lock (objectLock)
            {
                cb = ( _pipe != null ) ? _pipe.EndRead(ar) : 0;

                if (cb==0)  // end of stream
                {
                    if (_pipe != null)
                    {
                        // Only fire this event if there is an unexpected shutdown of the connection, standard close (_pipe = null)
                        // is perfectly reasonable and should not be the cause of an event.
                        Xom.NtEvent(XEvent.Id.COMMON_CONFIG_253, "Xmgmtsrv pipe closed. No remote administration is available.");
                    }
                    Disconnect();
                }
            }
        }
        catch ( Exception e )
        {
            Disconnect();
            Xom.NtEvent( XEvent.Id.COMMON_CONFIG_254, e, "Failed to read from Xmgmtsrv pipe. No remote administration is available.");
            cb = 0;
        }

        if (cb > 0)
        {
            RequestMsg msg = new RequestMsg();
            msg.Read((byte[])ar.AsyncState, cb, _enc);

            ControlRequestEventArgs args = new ControlRequestEventArgs(msg.Message, msg.RequestId);

            try
            {
                XomControl.OnControlRequest(args);
            }
            catch(Exception)
            {
                args.hr = HResult.E_FAIL;
            }

            ResponseDoneMsg msgDone = new ResponseDoneMsg();
            msgDone.RequestId = msg.RequestId;
            msgDone.hr = args.hr;

            
            try
            {
                lock (objectLock)
                {
                    if( _pipe != null )
                    {
                        // The service may have stopped after sending 'AdminSessionDied'
                        // at which point the pipe has been disposed. The write will fail
                        // if we don't handle this the containing process will crash
                        msgDone.Write(_pipe, _enc);
                    }
                }
            }
            catch( Exception e )
            {
                Disconnect();
                Xom.NtEvent( XEvent.Id.COMMON_CONFIG_PIPE_HANDLE_DISPOSED, e, "Xmgmtsrv pipe disposed, No remote administration is available.");
                cb = 0;
            }
        }

        // Only if all of the previous work resulted succeeded (bytes read and returned) should another read be scheduled.
        if (cb > 0)
        {
            StartReading();
        }
    }

    public static void SendMessage(string message, uint requestId)
    {
        ResponseMsg msg = new ResponseMsg();
        msg.RequestId = requestId;
        msg.Message = message;

        try
        {
            lock (objectLock)
            {
                msg.Write(_pipe, _enc);
            }
        }
        catch ( Exception e )
        {
            Disconnect();
            Xom.NtEvent( XEvent.Id.COMMON_CONFIG_255, e, "Failed to write to Xmgmtsrv pipe. No remote administration is available.");
        }
    }



    private static void Disconnect()
    {
        lock (objectLock)
        {
            // The watchdog timer serves to reconnect the pipe when it gets closed (by 
            // this function). Please don't also kill the watchdog function here. When you 
            // call _timer.Dispose(), it will NOT make a "final" callback.

            // Cleanup pipe
            try
            {
                if (_pipe != null)
                {
                    _pipe.Dispose();
                }
            }
            catch(Exception)
            {
            }
            finally
            {
                _pipe = null;
            }
        }
    }

    public static void Shutdown()
    {
        _init = false;
        if (_timer != null)
        {
            _timer.Dispose();
            _timer = null;
        }

        Disconnect();
    }
    public static void XmgmtWatchDogFunc(object o)
    {
        lock (objectLock)
        {
            if (_init)
            {
                Connect();
            }
        }
    }

    private static volatile bool _init = false;
    private static WindowsIdentity _id = null;
    private static Timer _timer = null;
    private static UTF8Encoding _enc = new UTF8Encoding();
    private static PipeStream _pipe;

    private static object objectLock = new object();
}
}
