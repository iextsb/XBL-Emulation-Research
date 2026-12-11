using System;
using System.Runtime.InteropServices;

using STF.common.config;
using STF.common.service;

namespace STF.common.mgmt
{
    [ComVisible(false)]
    public class XomLogLevel
    {
        public const sbyte Muted = -1;
        public const sbyte Off = -1;
        public const sbyte Low = 0;
        public const sbyte On = 0;
        public const sbyte Yes = 0;
        public const sbyte Info = 1;
        public const sbyte Normal = 1;
        public const sbyte High = 2;
        public const sbyte Warning = 2;
        public const sbyte Error = 3;
        public const byte Max = 4;
    }


    [ComVisible(false)]
    public class XomLogArea
    {
        // ResetContextLogging
        // Called at the beggining of a request to reset the context logging flag
        // for the thread.
        public static void ResetContextLogging()
        {
            _threadContextLogStatus = false;
        }

        // SetContextLogging
        // Can be called anywhere to enable/disable context logging for the local
        // thread.
        public static void SetContextLogging(bool fLog)
        {
            _threadContextLogStatus = fLog;
        }

        public static bool GetContextLogging()
        {
            // Context logging is on if there is status is true
            return _threadContextLogStatus;
        }

        public static sbyte GetLevel(string level)
        {
            sbyte n;

            switch(level.ToLower())
            {
                case "-1":
                case "muted":
                case "off":
                case "no":
                    n = -1;
                    break;

                case "0":
                case "low":
                case "on":
                case "yes":
                    n = 0;
                    break;

                case "1":
                case "info":
                case "normal":
                    n = 1;
                    break;

                case "2":
                case "high":
                case "warning":
                    n = 2;
                    break;

                case "3":
                case "error":
                    n = 3;
                    break;

                // Level '4' is added to be consistent with the C++ implementation
                // It's the same thing as the '-1' or muted level
                case "4":
                    n = -1;
                    break;

                default:
                    throw new ArgumentOutOfRangeException("level", level, "Unrecognized value.");
            }

            return n;
        }

        public static bool ParseContextOnlySetting(string sw)
        {
            if (sw == "on" || sw == "true" || sw == "yes" || sw == "1")
            {
                return true;
            }
            else if (sw == "off" || sw == "false" || sw == "no" || sw == "0")
            {
                return false;
            }
            else
            {
                throw new ArgumentOutOfRangeException("Invalid value for ContextOnly area setting");
            }
        }


        //
        // Per-instance initialization
        //
        public XomLogArea( string name, string setting )
        {
            _name = name;
            _setting = setting;
        }

        public void Init( string settings )
        {
            //
            // Create a the parameter list
            //
            string[,] parameters = ConfigUtil.GetParams( settings );
            if ( parameters == null )
            {
                return;
            }

            for ( int n = 0; n < parameters.GetLength( 0 ); n++ )
            {
                switch( parameters[ n, 0 ] )
                {
                case "target":

                    string        targetName = parameters[ n, 1 ];
                    XomLogTarget  target = null;

                    //
                    // Find or build the target
                    //

                    if (!XomLoggingControl.Targets.TryGetValue(targetName, out target))
                    {
                        target = XomLoggingControl.CreateTarget( targetName );
                    }

                    //
                    // Insert the target into the list
                    //

                    if (target != null)
                    {
                        AddTarget( target );
                    }
                    else
                    {
                        throw new Exception(String.Format(
                            "The setting \"{0}\" for XMGMT area \"{1}\" specified an unknown target \"{2}\".",
                            Setting, Name, targetName));
                    }
                    break;

                case "enable":
                    _filterLevel = XomLogArea.GetLevel( parameters[ n, 1 ] );
                    break;

                case "contextonly":
                    _fContextOnly = XomLogArea.ParseContextOnlySetting(parameters[n,1]);
                    break;

                default:
                    throw new ArgumentOutOfRangeException( _name, parameters[ n, 0 ], "Unrecognized setting." );
                }
            }
        }

        //
        // Property accessors
        //
        public string Name
        {
            get { return _name; }
        }

        public string Setting
        {
            get { return _setting; }
        }

        public sbyte FilterLevel
        {
            get { return _filterLevel; }
            set { _filterLevel = value; }
        }

        public XomDictionary<XomLogTarget> Targets
        {
            get { return _logTargets; }
        }

        public bool ContextOnly
        {
            get { return _fContextOnly; }
            set { _fContextOnly = value; }
        }

        public bool Enabled
        {
            get { return FilterLevel > XomLogLevel.Muted && FilterLevel < XomLogLevel.Max && Targets.Count > 0; }
        }

        // RIP CtxLog. 2001 - 2009.
        // CtxLog is dead for managed. Not used, and won't be unless we fix it up. But it 
        // used to be here, if you want to reference it.

        // RIP macro-based logging. 2001 - 2009.

        // Log function used by new macro-free Xom logging.  This function only checks the 
        // areas themselves for the log level, it
        // no longer considers file+line overrides.  It is a combination of the Log() function above, plus the necessary code 
        // from the CanLog() function below.  Once all of the logging has switched to the new system, the Log() functions above
        // can be removed.
        public void Log(XomLogTargetContext msgCtx, sbyte level, ushort msgId, byte[] msgData, Exception e, string formatStr, params object[] args)
        {
            // Don't log if muted, or there are no targets
            if (!Enabled)
            {
                return;
            }

            // Don't log if message is below the area's level
            if(level < _filterLevel) {
                return;
            }

            try {
                _logTargets.ForEach(
                    delegate(XomLogTarget targ)
                    {
                        try {
                            // Format the string to be logged
                            string message = string.Format(formatStr, args);
                            targ.Log(msgCtx, _name, level, msgId, msgData, message, e);
                        }
                        catch {
                            // review: is there something we can do if an exception is caught??
                        }
                    });
            }
            catch {
                // exception thrown while logging?  OH NOES!!
            }
        }

        public void AddTarget(XomLogTarget target)
        {
            _logTargets.Add(target.Name, target);
            target.Startup( );
        }

        public bool RemoveTarget(XomLogTarget target)
        {
            bool ret = _logTargets.Remove(target.Name);
            return ret;
        }

        //
        // Helper methods
        //
        private bool CanLog( sbyte level, int line, string file, ref uint sig )
        {
            bool fCanLog = false;

            if( ( sig & 0xffff0000 ) == XomLoggingControl.LastChangeSignature )
            {
                // Use last CanLog result stored in the signature. That will save us from checking if the area is
                // enabled, has targets and stuff. However, if this area is marked as 'Context Only', we can only log
                // if the thread has the context logging flag on.
                fCanLog = ( 0 != ( sig & 0x0000ffff ) ) && (!_fContextOnly || XomLogArea.GetContextLogging());
            }
            else
            {
                uint uiLastChangeSig;

                do
                {
                    uiLastChangeSig = XomLoggingControl.LastChangeSignature;

                    //
                    // If not special-cased in the override list, the current level of the area
                    // determines if we should log or not.
                    //
                    if( !XomLoggingControl.CheckOverrideList( file, line, ref fCanLog ) )
                    {
                        fCanLog = (_filterLevel != XomLogLevel.Muted) && ( level >= _filterLevel );
                    }

                    //
                    // No matter how it got figured out, we only want to log if there's a destination
                    //
                    fCanLog = fCanLog && ( _logTargets.Count > 0 );

                }
                while( XomLoggingControl.LastChangeSignature != uiLastChangeSig );

                //
                // (Atomically?) update the caller's copy of the signature + flags uint
                //
                uint uiNewSig = uiLastChangeSig | ( fCanLog ? (uint)1 : (uint)0 );


                // Interlocked.Exchange( sig, uiNewSig );
                sig = uiNewSig;
            }

            return fCanLog;
        }

        //
        // Private data members
        //
        private string _name = "";
        private string _setting;
        private sbyte _filterLevel = XomLogLevel.Muted;
        private XomDictionary<XomLogTarget> _logTargets = new XomDictionary<XomLogTarget>();
        private bool _fContextOnly = false;

        // Thread local storage to keep track of thread context log status. We'll
        // use it to determine weather or not a context-only area should log or
        // not.
        [ThreadStaticAttribute]
        private static bool _threadContextLogStatus = false;
    }


}
