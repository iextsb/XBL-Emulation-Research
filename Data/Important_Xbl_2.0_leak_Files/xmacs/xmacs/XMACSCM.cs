using System;
using System.Xml;
using System.IO;
using System.Collections.Generic;

using livetest.core;

using ServerTestFramework;
using ServerTestFramework.LiveService.Auth;

namespace livetest.samples.XMACS {

    /// <summary>
    ///  <para>Xbox Machine Account Creation Server Context Manager. This class 
    ///   prepares XMACSWorkers with the necessary resources to start their
    ///   task. It also contains a Report object to log Worker and 
    ///   ContextManager activity.</para>
    /// 
    ///  <para>stf.xml should be in the same folder as the assembly that holds 
    ///   this class.</para>
    /// </summary>
    public class XMACSCM : IContextManager {

        // Available contexts (this comes from the xml configuration file)
        enum Contexts {
            XBOXCREATE,
            XBOXREUSE,
            XENONCREATE,
            XENONREUSE,
            PANORAMACREATE,
            PANORAMAREUSE
        }

        /// <summary>
        ///  Reporting object used by XMACSWorkers to log events.
        /// </summary>
        public static livetest.core.Report XMACSReport;

        // Boundaries on the # of XmacsClients to have in any of the below 
        // Queues at once. This should match the number of workers in the xml confi
        const int MAX_CLIENTS = 1000;
        const int MIN_CLIENTS = 300;

        string logFilePath;
        Queue<XmacsClient> xboxClients;
        Queue<XmacsClient> xenonClients;
        Queue<XmacsClient> panoramaClients;

        /// <summary>
        ///  Initializes a new XMACSCM object. stf.xml must be in the same 
        ///  folder as the current executing directory.
        /// </summary>
        public XMACSCM () 
        {
            xboxClients = new Queue<XmacsClient>();
            xenonClients = new Queue<XmacsClient>();
            panoramaClients = new Queue<XmacsClient>();

            // STF initialization
            XmlDocument stfDoc = ConfigLoader.GetXMLDocument(@"stf.xml");
            Global.NpdbSettings = null;
            Global.Initialize(stfDoc);
            Global.XEnv.Initialize(stfDoc);

            // Reporting code for XMACS Workers
            XMACSReport = new livetest.core.Report("XMACS report");
            logFilePath = @"log.txt";
            XMACSReport.AddReportDestination(new XMACSReportDestination(new FileInfo(Path.GetFullPath(logFilePath))));

            // This is for Panorama initialization
            AuthClientBase.InitializeKerbClient();
            AuthClientBase.InitializePassportIDCRL();
        }

        #region IContextManager Members

        /// <summary>
        ///  This method checks to see what kind of task the worker is trying 
        ///  to Acquire and sets the AuthContext of the worker appropriately.
        /// </summary>
        /// <param name="types">This method assumes that there is only one 
        ///  type passed in to the xml configuration file</param>
        /// <param name="worker">Worker to acquire resources for.</param>
        /// <returns>true if the worker is ready to execute its next task.
        /// </returns>
        public bool Acquire (uint[] types, Worker worker) 
        {
            XMACSWorker xWorker = (XMACSWorker)worker;

            switch (types[0]) {

                case (uint)Contexts.XBOXCREATE:
                    return createXmacsClient(xWorker, AuthContext.ClientTypes.Xbox, xboxClients);

                case (uint)Contexts.XENONCREATE:
                    return createXmacsClient(xWorker, AuthContext.ClientTypes.Xenon, xenonClients);

                case (uint)Contexts.PANORAMACREATE:
                    return createXmacsClient(xWorker, AuthContext.ClientTypes.Panorama, panoramaClients);

                case (uint)Contexts.XBOXREUSE:
                    return swapXmacsClient(xWorker, xboxClients);

                case (uint)Contexts.XENONREUSE:
                    return swapXmacsClient(xWorker, xenonClients);

                case (uint)Contexts.PANORAMAREUSE:
                    return swapXmacsClient(xWorker, panoramaClients);

                default:
                    throw new Exception("IWorkerManger trying to acquire an invalid context type: "+types[0]);
            }
        }

        /// <summary>
        ///  This simply returns true, nothing needs to be done when a 
        ///  XMACSWorker completes its task.
        /// </summary>
        /// <param name="worker">Worker to release</param>
        /// <returns>true if 'worker' was properly released.</returns>
        public bool Release (Worker worker) 
        {
            XMACSWorker xWorker = (XMACSWorker)worker;

            if(xWorker.xmacsClient == null)
                return true;

            switch (xWorker.xmacsClient.Context.ClientType)
            {
                case AuthContext.ClientTypes.Xbox:
                    if(xboxClients.Count < MAX_CLIENTS)
                        xboxClients.Enqueue(xWorker.xmacsClient);
                    break;

                case AuthContext.ClientTypes.Xenon:
                    if(xenonClients.Count < MAX_CLIENTS)
                        xenonClients.Enqueue(xWorker.xmacsClient);
                    break;

                case AuthContext.ClientTypes.Panorama:
                    if(panoramaClients.Count < MAX_CLIENTS)
                        panoramaClients.Enqueue(xWorker.xmacsClient);
                    break;
            }

            return true;
        }

        /// <summary>
        ///  Converts a string in the xml config file to a Contexts uint value.
        /// </summary>
        /// <param name="typeName">string to convert.</param>
        /// <returns>The uint representation of typeName.</returns>
        public uint ContextTypeNameToId (string typeName) {
            switch (typeName) {
                case "xboxcreate":
                    return (uint)Contexts.XBOXCREATE;
                case "xboxreuse":
                    return (uint)Contexts.XBOXREUSE;
                case "xenoncreate":
                    return (uint)Contexts.XENONCREATE;
                case "xenonreuse":
                    return (uint)Contexts.XENONREUSE;
                case "panoramacreate":
                    return (uint)Contexts.PANORAMACREATE;
                case "panoramareuse":
                    return (uint)Contexts.PANORAMAREUSE;
                default:
                    throw new Exception("Invalid context type read from xml configuration file: "+typeName);
            }
        }

        #endregion

        // Creates a new XmacsClient
        static bool createXmacsClient (XMACSWorker xWorker, 
                                       AuthContext.ClientTypes clientType, 
                                       Queue<XmacsClient> clientQueue)
        {
            if(clientQueue.Count >= MIN_CLIENTS)
            { // If there are enough, reuse an existing XmacsClient
                xWorker.xmacsClient = clientQueue.Dequeue();
                xWorker.xmacsClient.isManualSetup = true;
                XmacsClient.SetDefaults(xWorker.xmacsClient.Context);
            }
            else
            { // Not enough, create a new XmacsClient
                AuthContext newAuthContext = new AuthContext(clientType);
                xWorker.xmacsClient = new XmacsClient(newAuthContext);
                xWorker.xmacsClient.ReceivePacketBuffer = new byte[1500];
                xWorker.xmacsClient.isManualSetup = true;
                XmacsClient.SetDefaults(xWorker.xmacsClient.Context);

                try
                {
                    if(clientType == AuthContext.ClientTypes.Panorama)
                        xWorker.xmacsClient.Context.PassportAuthenticate();
                }
                catch(PassportException pe)
                {
                    XMACSReport.Error("Failed to PassportAuthenticate: "+pe);
                    return false;
                }
            }

            return true;
        }

        // Dequeues an existing XmacsClient from availableClients to give to 
        // an xWorker.
        static bool swapXmacsClient (XMACSWorker xWorker, Queue<XmacsClient> availableClients)
        {
            if(availableClients.Count > 0)
            {
                xWorker.xmacsClient = availableClients.Dequeue();
                return true;
            }
            return false;
        }
    }

    /// <summary>
    ///  Handles reporting for this XMACS test. This basically writes to a text 
    ///  file.
    /// </summary>
    public class XMACSReportDestination : livetest.core.Report.Destination, IDisposable {

        TextWriter textWriter;

        public XMACSReportDestination (FileInfo fInfo) {
            textWriter = new StreamWriter(fInfo.FullName);
        }

        #region IDisposable Members

        public void Dispose () {
            if (textWriter != null)
                textWriter.Close();
        }

        #endregion

        #region Destination Members

        public void Log (livetest.core.Report.Level level, string path, string message) {
            textWriter.WriteLine(path+"--"+level+": "+message);
            textWriter.Flush();
        }

        #endregion
    }
}

