using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Provides a way to run a process and capture it's output.
    /// </summary>
    public class ProcessWrapper
    {
        public static Report ro = new Report("ProcessWrapper");
        public bool Verbose = false;
        public bool EchoOutput=false;

        protected string _processName;
        protected string _exePath;
        protected string _workingDirectory;
        protected int _executeTimeout;
        protected string _output;
        protected string _error;
        protected Dictionary<string, string> _environmentVariables;

        public ProcessWrapper()
        {
            _processName = "";
            _exePath = "";
            _workingDirectory = "";
            _executeTimeout = 120;
            _output = "";
            _environmentVariables = null;
        }

        public ProcessWrapper(string name, string path) : this()
        {
            _processName = name;
            _exePath = path;
        }

        public ProcessWrapper(string name, string path, string workingDir, int timeout)
        {
            _processName = name;
            _exePath = path;
            _workingDirectory = workingDir;
            _executeTimeout = timeout;
            _output = "";
        }

        /// <summary>
        /// Gets or sets the friendly name of the process.
        /// </summary>
        public string ProcessName
        {
            get { return _processName; }
            set { _processName = value; }
        }

        /// <summary>
        /// Gets or sets the fully-qualified path to the process executable.
        /// </summary>
        public string ExecutablePath
        {
            get { return _exePath; }
            set { _exePath = value; }
        }

        /// <summary>
        /// Gets or sets the name of the working directory.
        /// </summary>
        public string WorkingDirectory
        {
            get { return _workingDirectory; }
            set { _workingDirectory = value; }
        }

        /// <summary>
        /// Gets or sets the number of seconds to allow the process to run before abandoning it. Default is 120.
        /// </summary>
        public int ExecutionTimeout
        {
            get { return _executeTimeout; }
            set { _executeTimeout = value; }
        }

        /// <summary>
        /// Gets the text written by the running process to the Standard Output stream.
        /// </summary>
        public string Output
        {
            get { return _output; }
        }

        /// <summary>
        /// Gets the text written by the running process to the Standard Error stream.
        /// </summary>
        public string Error
        {
            get { return _error; }
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append( "ProcessName      = " + _processName + "\r\n" );
            sb.Append( "ExePath          = " + _exePath + "\r\n" );
            sb.Append( "WorkingDirectory = " + _workingDirectory + "\r\n" );
            sb.Append( "ExecuteTimeout   = " + _executeTimeout + "\r\n" );
            return sb.ToString();
        }

        public void SetEnvironmentVariable(string variableName, string value)
        {
            if (variableName == null)
            {
                throw new ArgumentNullException("variableName");
            }

            if (variableName.Length > 0)
            {
                if (_environmentVariables == null)
                {
                    _environmentVariables = new Dictionary<string, string>();
                }

                if (_environmentVariables.ContainsKey(variableName))
                {
                    // Replace the existing value of the environment variable
                    // Zero-length values will cause the variable to be removed later
                    if (value == null)
                    {
                        value = "";
                    }
                    _environmentVariables[variableName] = value;
                }
                else
                {
                    // null or zero-length values are invalid
                    if (value == null || value.Length == 0)
                    {
                        throw new ArgumentException("Cannot set a blank environment variable value.");
                    }
                    _environmentVariables.Add(variableName, value);
                }
            }
        }

        /// <summary>
        /// Method to run the process with the specified arguments.
        /// </summary>
        /// <param name="arguments">The command line arguments to send to the process.</param>
        /// <returns>The return code from the process.</returns>
        /// <remarks>
        /// The following exceptions can be thrown by this method:
        ///        ArgumentNullException        If the arguments string is null.
        ///        ProcessException            If the timeout expired waiting for the process to finish.
        ///        
        /// These exceptions can be thrown from the Process.Start method:
        ///        InvalidOperationException
        ///        Win32Exception
        ///        ObjectDisposedException
        /// </remarks>
        public int Run(string arguments)
        {
            if (arguments == null)
                throw new ArgumentNullException("arguments");

            Process process = new Process();
            ProcessOutputReader por = new ProcessOutputReader(process, false);
            ProcessOutputReader per = new ProcessOutputReader(process, true);
            por.Verbose=Verbose;
            per.Verbose=Verbose;
            por.EchoOutput=EchoOutput;
            per.EchoOutput=EchoOutput;
            Thread readThreadOut = ThreadMaker.CreateThread(por.ReadOutput);
            Thread readThreadErr = ThreadMaker.CreateThread(per.ReadOutput);
            bool processTimedOut = false;

            ro.Debug("Executing {0} {1}", _exePath, arguments);

            process.StartInfo.FileName = _exePath;
            process.StartInfo.WorkingDirectory = _workingDirectory;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.Arguments = arguments.Trim();
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.CreateNoWindow = true;

            // Set any defined environment variables
            if (_environmentVariables != null)
            {
                foreach (KeyValuePair<string, string> kvp in _environmentVariables)
                {
                    if (process.StartInfo.EnvironmentVariables.ContainsKey(kvp.Key))
                    {
                        // Replace the existing value. If the value is
                        // zero-length, remove the variable from the list
                        if (kvp.Value.Length > 0)
                        {
                            process.StartInfo.EnvironmentVariables[kvp.Key] = kvp.Value;
                        }
                        else
                        {
                            process.StartInfo.EnvironmentVariables.Remove(kvp.Key);
                        }
                    }
                    else
                    {
                        // Don't bother setting blank variables
                        if (kvp.Value.Length > 0)
                        {
                            process.StartInfo.EnvironmentVariables.Add(kvp.Key, kvp.Value);
                        }
                    }
                }
            }

            try
            {
                process.Start();

                // Start the read output thread
                if (Verbose)
                    ro.Debug("Beginning output read threads");
                readThreadOut.Start();
                readThreadErr.Start();

                // Wait for the process to end or the timeout to expire
                processTimedOut = !process.WaitForExit(_executeTimeout * 1000);
                if (Verbose)
                    ro.Debug("WaitForExit returned {0}", !processTimedOut);
            }
            catch (ThreadAbortException) //if we're going down, take our spawned process out too
            {
                ro.Debug("Killing wrapped process.");
                process.Kill();
            }
            finally
            {
                // Wait for all the _output to be read
                if (readThreadOut.Join(10000))
                {
                    if (Verbose)
                        ro.Debug("Read output thread exited normally.");
                }
                else
                {
                    if (Verbose)
                        ro.Debug("The read output thread did not exit within 10 seconds of process termination.");
                }

                if (readThreadErr.Join(10000))
                {
                    if (Verbose)
                        ro.Debug("Read error thread exited normally.");
                }
                else
                {
                    if (Verbose)
                        ro.Debug("The read error thread did not exit within 10 seconds of process termination.");
                }

                _output = por.Output;
                _error = per.Output;
            }

            if (processTimedOut)
                throw new ProcessException(_processName, "Timeout waiting for the process to finish.", _output);

            return process.ExitCode;
        }
    }

    /// <summary>
    /// Thread procedure wrapper that allows data to be passed in and out of the procedure.
    /// Used to read process output.
    /// </summary>
    internal class ProcessOutputReader
    {
        public bool Verbose=false;
        public bool EchoOutput=false;

        private Process _runningProcess;
        private string _stdOut;

        private bool readStdErr;

        internal ProcessOutputReader(Process RunningProcess, bool useStdErrInsteadOfStdOut)
        {
            if (RunningProcess == null)
            {
                throw new ArgumentNullException("RunningProcess");
            }

            _runningProcess = RunningProcess;
            _stdOut = String.Empty;
            readStdErr=useStdErrInsteadOfStdOut;
        }

        internal string Output
        {
            get { return _stdOut; }
        }

        internal void ReadOutput()
        {
            if (Verbose)
                ProcessWrapper.ro.Debug("Starting ReadOutput thread");

            // Sit in a loop reading the Standard Output buffer until
            // the process has been marked terminated and the buffer is empty.
            int bufferLength = 4096;
            int outputCharsRead = 0;
            char [] buffer = new char[bufferLength];
            StringBuilder outputData = new StringBuilder(bufferLength);
            StringBuilder echoBuffer = new StringBuilder(bufferLength);
            do
            {
                if (!readStdErr)
                {
                    outputCharsRead = _runningProcess.StandardOutput.Read(buffer, 0, bufferLength);
                }
                else
                {
                    outputCharsRead = _runningProcess.StandardError.Read(buffer, 0, bufferLength);
                }

                if (outputCharsRead > 0)
                {
                    outputData.Append(buffer, 0, outputCharsRead);

                    if (EchoOutput)
                    {
                        echoBuffer.Append(buffer, 0, outputCharsRead);
                        OutputEchoBuffer(ref echoBuffer, false);
                    }
                }
            } while (!(outputCharsRead == 0 && _runningProcess.HasExited));

            if (EchoOutput)
            {
                OutputEchoBuffer(ref echoBuffer, true);
            }

            if (outputData.Length>0 || Verbose)
            {
                ProcessWrapper.ro.Debug((readStdErr?"Error":"Output")+" characters read: {0}", outputData.Length);
            }

            _stdOut = outputData.ToString();
        }

        internal void OutputEchoBuffer(ref StringBuilder echoBuffer, bool flushAll)
        {
            string inputString=echoBuffer.ToString();

            //lop off line-break deliminated parts
            int lastBreak=0;
            int nextBreak;
            while (true)
            {
                //find the end of the next chunk
                nextBreak=-1;
                if (lastBreak<inputString.Length)
                {
                    nextBreak=inputString.IndexOf('\n', lastBreak);

                    if (nextBreak==-1 && flushAll)
                    {
                        nextBreak=inputString.Length;
                    }
                    else if (nextBreak!=-1)
                    {
                        ++nextBreak; //skip the \n
                    }
                }

                if (nextBreak==-1 || nextBreak==lastBreak)
                {
                    break;
                }

                //spit out that chunk and remove it from the buffer
                int chunkStart=lastBreak;
                int chunkLen=nextBreak-lastBreak;
                echoBuffer.Remove(0,chunkLen);
                string chunk=inputString.Substring(chunkStart, chunkLen);
                chunk=chunk.Replace("\r","").Replace("\n","");

                ProcessWrapper.ro.Info(chunk);

                //
                lastBreak=nextBreak;
            }
        }
    }

    public class ProcessException : Exception
    {
        protected string _output = "";
        protected string name = "";

        public ProcessException(string _processName) : base()
        {
            name = _processName;
        }
        public ProcessException(string _processName, string message) : base(message)
        {
            name = _processName;
        }
        public ProcessException(string _processName, string message, Exception innerException) :
            base (message, innerException)
        {
            name = _processName;
        }
        public ProcessException(string _processName, string message, string processOutput) : base(message)
        {
            name = _processName;
            _output = processOutput;
        }
        public ProcessException(string _processName, string message, string processOutput, Exception innerException) :
            base (message, innerException)
        {
            name = _processName;
            _output = processOutput;
        }

        public string ProcessOutput
        {
            get { return _output; }
            set { _output = value; }
        }

        public string ProcessName
        {
            get { return name; }
            set { name = value; }
        }

        public override string Message
        {
            get
            {
                if (name.Length > 0)
                    return name + ": " + base.Message;
                else
                    return base.Message;
            }
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder(base.ToString());
            if (!String.IsNullOrEmpty(ProcessName) && !String.IsNullOrEmpty(ProcessOutput))
            {
                sb.AppendLine("\nOutput from " + ProcessName + ":");
                sb.AppendLine(ProcessOutput);
            }
            return sb.ToString();
        }
    }
}
