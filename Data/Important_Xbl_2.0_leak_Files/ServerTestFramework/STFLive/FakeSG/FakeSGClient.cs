using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.ServiceProcess;
using System.Collections;
using System.Reflection;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Tcp;


namespace ServerTestFramework.LiveService.FakeSG
{
    unsafe public class FakeSGClient : FakeSGBase, IFakeSGClient
    {
        // Service file names and paths
        private const    string serviceName = "FakeSGService";
        private const    string exeName     = serviceName + ".exe";
        private readonly string dirPath;
        private readonly string exePath;

        // Interface table that hashes local IP addresses to MMF slot table offsets
        private Hashtable mmfInterfaces = new Hashtable();

        // Name of test for logging.
        private string testName;

        ///////////////////////////////////////////////////
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="testName">Name of test that will be connecting</param>
        public FakeSGClient( string testName )
        {
            this.testName = testName;

            dirPath = Path.Combine(
                Environment.GetFolderPath( Environment.SpecialFolder.ProgramFiles ),
                serviceName );

            exePath = Path.Combine( dirPath, exeName );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Checks if FakeSG Service is runnning.
        /// </summary>
        /// <returns>True if status equals Running</returns>
        private bool IsServiceRunning()
        {
            ServiceController sc = new ServiceController( serviceName );
            bool running = false;
            try
            {
                running = ( sc.Status == ServiceControllerStatus.Running );
            }
            catch( InvalidOperationException ) {}

            return running;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Start the FakeSG Service
        /// </summary>
        /// <returns>True if service is started</returns>
        private bool StartService()
        {
            Global.RO.Info( "Starting FakeSG Service..." );
            ServiceController sc = new ServiceController( serviceName );

            bool started = true;
            try
            {
                sc.Start();
                sc.WaitForStatus( ServiceControllerStatus.Running, new TimeSpan( 0, 0, 30 ) ); // 30 Seconds
            }
            catch( InvalidOperationException )
            {
                Global.RO.Error( "FakeSG Service could not be started." );
                started = false;
            }
            catch( System.ServiceProcess.TimeoutException )
            {
                Global.RO.Error( "FakeSG Service could not be started.  Timed out waiting for running status." );
                started = false;
            }

            // Let dust settle a bit
            System.Threading.Thread.Sleep( 500 );

            return started;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Stop the FakeSG Service
        /// </summary>
        /// <returns>True if service is stopped</returns>
        private bool StopService()
        {
            Global.RO.Info( "Stopping FakeSG Service..." );
            ServiceController sc = new ServiceController( serviceName );

            // TBD!!! Someday it would be nice to have a way to tell any tests that are active
            // at the time that this is happening.

            bool stopped = true;
            try
            {
                sc.Stop();
                sc.WaitForStatus( ServiceControllerStatus.Stopped, new TimeSpan( 0, 0, 30 ) ); // 30 Seconds
            }
            catch( InvalidOperationException )
            {
                Global.RO.Error( "FakeSG Service could not be stopped." );
                stopped = false;
            }
            catch( System.ServiceProcess.TimeoutException )
            {
                Global.RO.Error( "FakeSG Service could not be stopped.  Timed out waiting for stopped status." );
                stopped = false;
            }

            return stopped;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Checks if FakeSG Service is installed
        /// </summary>
        /// <returns>"FakeSGService" is found in enumeration of installed services</returns>
        private bool IsServiceInstalled()
        {
            bool installed = false;
            foreach( ServiceController sc in ServiceController.GetServices() )
            {
                if( sc.ServiceName == serviceName )
                {
                    installed = true;
                    break;
                }
            }

            if( installed && ! File.Exists( exePath ) )
            {
                Global.RO.Warn("The FakeSG Service is not installed in the default location. "  +
                    "Automatic updates will not work! Correct this by manually unistalling service and restarting runner." );
            }

            return installed;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Installs the FakeSG Service
        /// </summary>
        /// <returns>Service copied and installed</returns>
        private bool InstallService()
        {
            Global.RO.Info( "Installing FakeSG Service ..." );

            if( !Directory.Exists( dirPath ) )
                Directory.CreateDirectory( dirPath );

            if( ! CopyRequired( exeName ) ||
                ! CopyRequired( "STFCore.dll" ) ||
                ! CopyRequired( "STFLive.dll" ) ||
                ! CopyRequired( "XblCore.dll" ) ||
                ! CopyOptional( serviceName + ".pdb" ) ||
                ! CopyOptional( "STFCore.pdb" ) ||
                ! CopyOptional( "STFLive.pdb" ) ||
                ! CopyOptional( "XblCore.pdb" ) )
            {
                Global.RO.Error(
                    "FakeSG Service Directory could not be set up properly." +
                    "  Check for required files (STFCore, STFLive, and XblCore dlls) or permissions" );
                return false;
            }

            if( ! InstallUtil( exePath, true ) )
            {
                Global.RO.Error(
                    "FakeSG Service could not be installed." +
                    "  Manually running the .Net InstalUtil may be needed." );
                return false;
            }

            // Let dust settle a bit
            System.Threading.Thread.Sleep( 500 );

            return true;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        ///
        /// </summary>
        /// <returns></returns>
        private bool UninstallService()
        {
            Global.RO.Info( "Uninstalling FakeSG Service ..." );

            if( ! InstallUtil( exePath, false ) )
            {
                Global.RO.Error(
                    "FakeSG Service could not be uninstalled."  +
                    "  Manually running the .Net InstalUtil may be needed." );
                return false;
            }

            // Let dust settle a bit
            System.Threading.Thread.Sleep( 500 );

            return true;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Copies a required file to Service directory
        /// </summary>
        /// <param name="filename">Name of file to copy</param>
        /// <returns>true if copy succedes</returns>
        private bool CopyRequired( string filename )
        {
            string destPath = Path.Combine( dirPath, filename );

            if( ! File.Exists( filename ) )
            {
                Global.RO.Error( Path.Combine( Directory.GetCurrentDirectory(), filename ) + " Doesn't Exist" );
                return false;
            }

            bool replaced = true;
            try
            {
                File.Copy( filename, destPath, true );
            }
            catch( Exception e )
            {
                Global.RO.Error( e.ToString() );
                Global.RO.Error(
                    "Couldn't copy " + Path.Combine( Directory.GetCurrentDirectory(), filename ) +
                    "to " + dirPath );

                replaced = false;
            }

            return replaced;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Copies an optional file to Service directory
        /// </summary>
        /// <param name="filename">Name of file to copy</param>
        /// <returns>true if copy succedes or file is deleted from Service directory</returns>
        private bool CopyOptional( string filename )
        {
            string destPath = Path.Combine( dirPath, filename );

            bool replacedOrDeleted = true;

            bool removeOldFile = false;
            if( File.Exists( filename ) )
            {
                try
                {
                    File.Copy( filename, destPath, true );
                }
                catch( Exception )
                {
                    removeOldFile = true;
                }
            }
            else
            {
                removeOldFile = true;
            }

            if( removeOldFile && File.Exists( destPath ) )
            {
                try
                {
                    File.Delete( destPath );
                }
                catch( Exception e )
                {
                    Global.RO.Error( e.ToString() );
                    Global.RO.Error(
                        "Couldn't delete " + destPath +
                        "when replacement couldn't be copied from " + Directory.GetCurrentDirectory() );

                    replacedOrDeleted = false;
                }
            }

            return replacedOrDeleted;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Use .NET instalutil to install or uninstall FakeSGservice
        /// </summary>
        /// <param name="fileName">Path of Service exe</param>
        /// <param name="install">True to install, False to uninstal</param>
        /// <returns>True if instalation succedes</returns>
        private bool InstallUtil( string fileName, bool install )
        {
            string installUtilPath =
                Path.Combine(Environment.GetEnvironmentVariable("windir"), @"Microsoft.NET\Framework\v2.0.50727");

            if( ! Directory.Exists( installUtilPath ) )
            {
                Global.RO.Error(".NET framework v2.0.50727 is required.");
                return false;
            }

            ProcessStartInfo psi =
                new ProcessStartInfo(
                Path.Combine( installUtilPath, "installutil.exe" ),
                (install ? "" : "/u ") + "\"" + exePath + "\"" );
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;

            Process p = new Process();
            p.StartInfo = psi;

            bool installed = true;
            try
            {
                p.Start();
                p.WaitForExit();
                if( p.ExitCode != 0 )
                {
                    Global.RO.Error(
                        "InstallUtil failed with exit code: "+ p.ExitCode +
                        "\n Standard Out:\n" + p.StandardOutput.ReadToEnd() +
                        "\n Standard Error:\n" + p.StandardError.ReadToEnd() );
                    installed = false;
                }
            }
            catch( Exception e )
            {
                Global.RO.Error(
                    "InstallUtil failed." +
                    "\n Standard Out:\n" + p.StandardOutput.ReadToEnd() +
                    "\n Standard Error:\n" + p.StandardError.ReadToEnd() +
                    "\n Exception\n" + e );
                installed = false;
            }

            return installed;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Sets up Remoting connection to Service
        /// </summary>
        /// <returns>Version Number compitled into FakeSG Service exe.</returns>
        private int InitRemoteControl()
        {
            if( ChannelServices.GetChannel( "tcp" ) == null )
                ChannelServices.RegisterChannel( new TcpChannel(), false );
            if( RemotingConfiguration.IsWellKnownClientType( typeof(FakeSGRemoteController) ) == null )
            {
                WellKnownClientTypeEntry remotetype = new WellKnownClientTypeEntry( typeof(FakeSGRemoteController), "tcp://localhost:9900/RemoteFakeSGService");
                RemotingConfiguration.RegisterWellKnownClientType( remotetype );
            }

            FakeSGRemoteController rc = new FakeSGRemoteController();
            if( rc == null )
            {
                Global.RO.Error(
                    "Could not establish Remoting Connection with Fake SG Service." );
                return -1;
            }

            int serviceVersion = -1;
            try
            {
                serviceVersion = rc.GetServiceVersion();
            }
            catch( Exception e )
            {
                Global.RO.Error(
                    "Could not Get Service Version via Remoting Connection with Fake SG Service.\n" +
                    "Exception:\n" + e );
            }

            return serviceVersion;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Tries to make sure correct version of FakeSG Service is running and connect to it.
        /// </summary>
        /// <returns></returns>
        public bool ConnectToService()
        {
            bool retry = false;

            // Break out of this loop when correct verion of service is running
            // All other error cases, including the case of a retry, returns false directly
            while( true )
            {
                if( retry || ! IsServiceRunning() )
                {
                    if( retry || ! StartService() )
                    {
                        if( ! retry && IsServiceInstalled() )
                        {
                            Global.RO.Error(
                                "FakeSG Service appears to be installed.\n"+
                                "  Check event log to see why it wouldn't start and/or try to start it manually" );
                            return false;
                        }

                        if(	! InstallService() )
                        {
                            return false;
                        }

                        if( ! StartService() )
                        {
                            Global.RO.Error(
                                "  Check event log to see why it wouldn't start and/or try to start it manually" );
                            return false;
                        }
                    }
                }

                // At this point it is certain the sevice is started
                int serviceVersion = InitRemoteControl();
                if( serviceVersion == GetCompiledVersion() )
                {
                    break; // out of retry loop
                }
                if( (serviceVersion == -1) && retry )
                {
                    Global.RO.Error("Check event log to try to find out why and/or try to reststart it manually" );

                    return false;
                }
                else if( serviceVersion > GetCompiledVersion() )
                {
                    Global.RO.Error("Test Version "+GetCompiledVersion()+" is different than Service Version "+serviceVersion+".");

                    //uninstall and reinstall the older version
                    if( ! StopService() )
                    {
                        Global.RO.Error("Check event log to see why it wouldn't stop and/or try to stop it manually" );
                        return false;
                    }

                    if( ! UninstallService() )
                    {
                        return false;
                    }

                    retry = true;
                    continue;
                }

                // At this point the service has a lower version than the client
                if( retry )
                {
                    Global.RO.Error(
                        "Test Version "+GetCompiledVersion()+" is still different than Service Version "+serviceVersion+"."+
                        "  Recompile Test with latest Server Test Framework " );
                    return false;
                }

                Global.RO.Info("FakeSG Service is the wrong version.  Replacing...");

                if( ! StopService() )
                {
                    Global.RO.Error("Check event log to see why it wouldn't stop and/or try to stop it manually" );
                    return false;
                }

                if( ! UninstallService() )
                {
                    return false;
                }

                retry = true;
            }

            // Correct version of the service is running and remoting connection has been made

            if( ! mmf.DoesFileExist() )
            {
                Global.RO.Error(
                    "Memory Mapped File for AuthData hasn't been created by Service\n"+
                    "  Check event log to try to find out why" );
                return false;
            }

            FakeSGRemoteController rc = new FakeSGRemoteController();
            int servicedinterfaces = rc.GetServicedInterfaceCount();
            SetUpMMF( servicedinterfaces );
            System.Threading.Thread.Sleep(500);  // For some reason it takes a teeny bit of time for the MMF to be created or something so we need to wait a little bit.

            if( header->Version != GetCompiledVersion() )
            {
                Global.RO.Error(
                    "Memory Mapped File version "+header->Version+" is different than Test version "+GetCompiledVersion()+"\n"+
                    "  Make sure that all FakeSGService binaries were compiled with the latest version\n" +
                    "  or Try Rebooting to clear any stray tests that could be keeping a bad MMF around" );
                return false;
            }

            for( int i = 0; i < servicedinterfaces; ++i )
            {
                int offset = i * tableSize;
                mmfInterfaces[ rc.GetServicedInterface( offset ) ] = offset;
            }

            return true;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Get a block of slot data ready to be loaded
        /// </summary>
        /// <returns>Fresh new SPI Auth data</returns>
        public CSGInfo GetSlot()
        {
            CSGInfo newSlot = new CSGInfo();
            newSlot.Initialize();
            return newSlot;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Set a block of SPI Auth data to the Service to use
        /// </summary>
        /// <param name="slot">Loaded SPI Auth Data</param>
        /// <param name="srcIp">IP address of interface XRL request was sent out on</param>
        public void PutSlot( ref CSGInfo Slot, IPAddress srcIp )
        {
            int interfaceIndex = 0;
            if (mmfInterfaces.ContainsKey(srcIp))
            {
                interfaceIndex = (int)mmfInterfaces[srcIp];
            }

            CSGInfo* pMirror = (CSGInfo*)( slotPtrs + interfaceIndex);
            pMirror[ Slot.port ] = Slot;
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Loads an SGInfo slot with the info stored in the service's
        /// xbox table.  This can be used to
        /// </summary>
        /// <param name="sgInfo">The slot to be loaded</param>
        /// <param name="xboxId">The machine ID of the xbox to use</param>
        public void LoadSlot( ref CSGInfo sgInfo, ulong xboxId )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.LoadSlot( ref sgInfo, xboxId );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Adds an xbox to the service's table.  Represents an xbox connecting to an SG.
        /// </summary>
        /// <param name="sgIp"></param>
        /// <param name="spi"></param>
        /// <param name="xboxId"></param>
        /// <param name="titleId"></param>
        /// <param name="titleVer"></param>
        /// <param name="titleRegion"></param>
        /// <param name="key"></param>
        /// <param name="clientVersion"></param>
        /// <param name="clientType"></param>
        public void AddXbox(uint sgIp, uint spi, ulong xboxId, uint titleId, uint titleVer, uint titleRegion, byte[] key, ulong clientVersion, CSGInfo.ClientType clientType, uint languageId)
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.AddXbox( sgIp, spi, xboxId, titleId, titleVer, titleRegion, key, clientVersion, clientType, languageId );
        }

		
        ///////////////////////////////////////////////////
        /// <summary>
        /// Removes an xbox to the service's table.  
        /// </summary>
        /// <param name="xboxId"></param>
        public void RemoveXbox( ulong xboxId )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.RemoveXbox( xboxId );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Disconnect the xbox in the fake sg and send the CSgMsgNotifyDelete for the removed
		/// xbox.
        /// </summary>
        /// <param name="xboxId"></param>
		public void DeadXbox( ulong xboxId )
		{
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.DeadXbox( xboxId );
		}

		/// <summary>
		/// Clear the FakeSG of any knoledge of XBoxes. Propogate the clear to the presence server.
		/// </summary>
		public void ClearXboxes()
		{
			FakeSGRemoteController rc = new FakeSGRemoteController();
			rc.ClearXboxes();
		}

        ///////////////////////////////////////////////////
        /// <summary>
        /// Modify an xbox in the service's table.  Represents an xbox changing titles.
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="titleId"></param>
        /// <param name="titleVer"></param>
        /// <param name="titleRegion"></param>
        public void SetTitle( ulong xboxId, uint titleId, uint titleVer, uint titleRegion )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.SetTitle( xboxId, titleId, titleVer, titleRegion );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Modify an xbox in the service's table.  Sets a single Alt Title
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="titleId"></param>
        /// <param name="pos"></param>
        public void SetAltTitle( ulong xboxId, uint titleId, int pos )
        {
            uint[] altTitleIds = new uint[4];
            altTitleIds[pos] = titleId;

            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.SetAltTitles( xboxId, altTitleIds );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Modify an xbox in the service's table.  Sets full set of Alt Titles
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="altTitleIds"></param>
        public void SetAltTitles( ulong xboxId, uint[] altTitleIds )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.SetAltTitles( xboxId, altTitleIds );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Modify an xbox in the service's table.  Changes key
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="key"></param>
        public void SetKey( ulong xboxId, byte[] key )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.SetKey( xboxId, key );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Update state in presence for a xbox with connected user.
        /// TitleId is opaque and contain XBOX 1 state or Xenon state but the length
        /// of titleData cannot exceed 256 bytes.
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="userId"></param>
        /// <param name="matchId"></param>
        /// <param name="state"></param>
        /// <param name="titleId"></param>
        /// <param name="titleData"></param>
        public void SetUserState(ulong xboxId, ulong userId, ulong matchSessionId, uint state, byte []titleData, ushort titleDataLen)
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.SetUserState( xboxId, userId, matchSessionId, state, titleData, titleDataLen);
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Set the endpoint that the fake SG will use to send client state updates.
		/// Should be of the form IP:PORT
        /// </summary>
        /// <param name="endpoint"></param>
        public void SetStateEndpoint(string endpoint)
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.SetStateEndpoint(endpoint);
        }

		///////////////////////////////////////////////////
        /// <summary>
        /// Set the endpoint that the fake SG will use to send client state updates.
        /// </summary>
        /// <param name="endpoint"></param>
        public void SetEnableStateBatching(bool enable, uint intervalmiliSeconds)
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.SetEnableStateBatching(enable, intervalmiliSeconds);
        }
        ///////////////////////////////////////////////////
        /// <summary>
        /// Modify an xbox in the service's table.  Represents a user being logged on.
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="userId"></param>
        public void AddUser( ulong xboxId, ulong userId, uint userFlags )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.AddUser( xboxId, userId, userFlags );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Modify an xbox in the service's table.  Represents a user being logged off.
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="userId"></param>
        public void RemoveUser( ulong xboxId, ulong userId )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            rc.RemoveUser( xboxId, userId );
        }
		
        ///////////////////////////////////////////////////
        /// <summary>
        /// Queries an xbox in the service's table.  Gets current number of users on xbox.
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="userId"></param>
        public byte GetUserCount( ulong xboxId )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            return rc.GetUserCount( xboxId );
        }

        ///////////////////////////////////////////////////
        /// <summary>
        /// Queries an xbox in the service's table.  Gets current Qflags for a user.
        /// </summary>
        /// <param name="xboxId"></param>
        /// <param name="userId"></param>
        public bool ReadUserQValPacket( ulong xboxId, ulong userId, out QValPacket packet )
        {
            FakeSGRemoteController rc = new FakeSGRemoteController();
            return rc.ReadUserQValPacket( xboxId, userId, out packet );
        }
    }
}



