
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;


namespace STF.common.mgmt
{

    [ComVisible(false)]
    public class PipeStream : IDisposable
    {

        private FileStream _stream;
        private BinaryReader _reader;
        private BinaryWriter _writer;

        public PipeStream(string name, int bufferSize)
        {
            Open(name, bufferSize);
        }


        public void Open(string name, int bufferSize)
        {
            SafeFileHandle hPipe = new SafeFileHandle(PipeNative.CreateFile(
                                            name,
                                            PipeNative.GENERIC_READ | PipeNative.GENERIC_WRITE, 
                                            0,
                                            0, 
                                            PipeNative.OPEN_EXISTING, 
                                            PipeNative.FILE_FLAG_OVERLAPPED, 
                                            0), true);

            if( hPipe.IsInvalid )
            {
                ulong err =(ulong) Marshal.GetLastWin32Error();
                if ( err!= PipeNative.ERROR_PIPE_BUSY )
                {
                    throw new Exception("Could not open pipe: " + name + ": 0x" + Marshal.GetLastWin32Error().ToString("x"));
                }
                // if pipe is busy, retry later
                if ( PipeNative.WaitNamedPipe ( name, 60000 ) )
                {
                    hPipe = new SafeFileHandle(PipeNative.CreateFile(
                        name,
                        PipeNative.GENERIC_READ | PipeNative.GENERIC_WRITE, 
                        0,
                        0, 
                        PipeNative.OPEN_EXISTING, 
                        PipeNative.FILE_FLAG_OVERLAPPED, 
                        0), true);

                    if( hPipe.IsInvalid )
                    {
                        throw new Exception("Second attempt to open pipe failed: " + name + ": 0x" + Marshal.GetLastWin32Error().ToString("x"));
                    }
                }

                if( hPipe.IsInvalid )
                {
                    throw new Exception("Timed out waiting for named pipe to connect: " + name + ": 0x" + Marshal.GetLastWin32Error().ToString("x"));
                }
            }

            
            uint dwMode = PipeNative.PIPE_READMODE_MESSAGE;

            int iRes = PipeNative.SetNamedPipeHandleState(
                                            hPipe.DangerousGetHandle(),
                                            ref dwMode,
                                            IntPtr.Zero,
                                            IntPtr.Zero );

            if( iRes == 0 )
            {
                throw new Exception( "SetNamedPipeHandleState failed: 0x" + Marshal.GetLastWin32Error().ToString("x") );
            }

            _stream = new FileStream( hPipe, FileAccess.ReadWrite, bufferSize, true );
            _reader = new BinaryReader( _stream );
            _writer = new BinaryWriter( _stream );
        }

        public IAsyncResult BeginRead(byte[] array, int offset, int numBytes,  AsyncCallback userCallback, object stateObject)
        {
            return _stream.BeginRead(array, offset, numBytes, userCallback, stateObject);
        }

        public IAsyncResult BeginWrite(byte[] array, int offset, int numBytes, AsyncCallback userCallback, object stateObject)
        {
            return _stream.BeginWrite(array, offset, numBytes, userCallback, stateObject);
        }

        public int EndRead(IAsyncResult result)
        {
            return _stream.EndRead(result);
        }
        
        public void EndWrite(IAsyncResult result)
        {
            _stream.EndWrite(result);
        }

        public int Read(byte[] array, int offset, int count)
        {
            return _stream.Read(array, offset, count);
        }

        public void Write(byte[] array, int offset, int count)
        {
            _stream.Write(array, offset, count);
        }

        public bool CanRead
        {
            get { return _stream.CanRead; }
        }

        public bool CanWrite
        {
            get { return _stream.CanWrite; }
        }
        

        public void Flush()
        {
            _stream.Flush();
        }

        public void Close()
        {
            _stream.Close();
        }

        public BinaryReader Reader
        {
            get { return _reader; }
        }

        public BinaryWriter Writer
        {
            get { return _writer; }
        }

        public void Dispose()
        {
            Close();
            GC.SuppressFinalize(this);
        }

        
    }

    [ComVisible(false)]
    [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
    [SuppressUnmanagedCodeSecurity]
    public class PipeNative 
    {
        public const uint PIPE_ACCESS_OUTBOUND = 0x00000002;
        public const uint PIPE_ACCESS_DUPLEX = 0x00000003;
        public const uint PIPE_ACCESS_INBOUND = 0x00000001;
        
        public const uint PIPE_WAIT = 0x00000000;
        public const uint PIPE_NOWAIT = 0x00000001;
        public const uint PIPE_READMODE_BYTE = 0x00000000;
        public const uint PIPE_READMODE_MESSAGE = 0x00000002;
        public const uint PIPE_TYPE_BYTE = 0x00000000;
        public const uint PIPE_TYPE_MESSAGE = 0x00000004;
        
        public const uint PIPE_CLIENT_END = 0x00000000;
        public const uint PIPE_SERVER_END = 0x00000001;
        
        public const uint PIPE_UNLIMITED_INSTANCES = 255;
        
        public const uint NMPWAIT_WAIT_FOREVER = 0xffffffff;
        public const uint NMPWAIT_NOWAIT = 0x00000001;
        public const uint NMPWAIT_USE_DEFAULT_WAIT = 0x00000000;
        
        public const uint GENERIC_READ = (0x80000000);
        public const uint GENERIC_WRITE = (0x40000000);
        public const uint GENERIC_EXECUTE = (0x20000000);
        public const uint GENERIC_ALL = (0x10000000);

        public const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        
        public const uint CREATE_NEW        = 1;
        public const uint CREATE_ALWAYS     = 2;
        public const uint OPEN_EXISTING     = 3;
        public const uint OPEN_ALWAYS       = 4;
        public const uint TRUNCATE_EXISTING = 5;
        
        public const int INVALID_HANDLE_VALUE = -1;
        public const ulong ERROR_PIPE_BUSY = 231;
        public const ulong ERROR_NO_DATA = 232;
        public const ulong ERROR_PIPE_NOT_CONNECTED = 233;
        public const ulong ERROR_PIPE_CONNECTED = 535;
        public const ulong ERROR_PIPE_LISTENING = 536;


        [DllImport("kernel32.dll", SetLastError = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        public static extern IntPtr CreateFile(
                                            [MarshalAs(UnmanagedType.LPStr)] String lpFileName,				// file name
                                            uint dwDesiredAccess,			// access mode
                                            uint dwShareMode,				// share mode
                                            uint attr,				        // SD
                                            uint dwCreationDisposition,		// how to create
                                            uint dwFlagsAndAttributes,		// file attributes
                                            uint hTemplateFile);			// handle to template file
        
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern int SetNamedPipeHandleState(
                                            IntPtr hPipe,
                                            ref uint dwMode,
                                            IntPtr MaxCollectionCount,
                                            IntPtr CollectDataTimeout );

        [DllImport("kernel32.dll", SetLastError = true, BestFitMapping = false, ThrowOnUnmappableChar = true)]
        public static extern bool WaitNamedPipe(
            [MarshalAs(UnmanagedType.LPStr)] String lpNamedPipeName,
            uint nTimeOut
            );

    }

}
