using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

using STF.common.config;
using STF.common.service;
using STF.common.mgmt;

//
// We always have one default area that's used by Xom.NtEvent and Xom.NtDataEvent statements
//
[assembly: XomAreaDefinition(XomAreaName.DefaultNtLog)]

[assembly: XomAreaDefinition(XomAreaName.XomInstrumentation)]

namespace STF.common.mgmt
{
    [ComVisible(false)]
public class XomLineOverride
{
    public XomLineOverride(
        string szFileName,
        uint uiLineNum,
        bool fLogIt )
    {
        szFile = szFileName;
        uiLine = uiLineNum;
        fCanLog = fLogIt;
    }

    public string szFile;
    public uint uiLine;
    public bool fCanLog;
}

[ComVisible(false)]
public class XomLoggingControl
{
    /// <summary>maximum length of string sent to event log</summary>
    public const int MaxEventLength = ConfigEventLogger.MaxEventLength;

    private static TargetDictionary _targets = new TargetDictionary();
    private static XomDictionary<XomLogArea> _areas = new XomDictionary<XomLogArea>();
    private static int _iLastChangeSignature = 0x10000;
    private static string _overrideAssemblyName;
    private static string _logRoot = null;
    private static string _defaultTargetSettings = null;

    private static ArrayList _overrides;

    private static DateTime _initTime;

    public static TargetDictionary Targets
    {
        get { return _targets; }
    }

    public static XomDictionary<XomLogArea> Areas
    {
        get { return _areas; }
    }

    public static uint LastChangeSignature
    {
        get { return( (uint) _iLastChangeSignature ); }
    }

    public static string OverrideAssemblyName
    {
        get { return _overrideAssemblyName; }
        set { _overrideAssemblyName = value; }
    }

    public static string AssemblyName
    {
        get
        {
            if (_overrideAssemblyName==null)
                return Path.GetFileNameWithoutExtension(Config.AssemblyPath);
            else
                return _overrideAssemblyName;
        }
    }

    public static string LogRoot
    {
        get { return _logRoot; }
    }

    public static string DefaultTargetSettings
    {
        get { return _defaultTargetSettings; }
    }

    public static TimeSpan UpTime
    {
        get { return DateTime.UtcNow - _initTime; }
    }

    public static void RegisterNewChange()
    {
        int iOldSig;

        do
        {
            iOldSig = _iLastChangeSignature;
        }
        while( Interlocked.CompareExchange(
                                ref _iLastChangeSignature,
                                (int)( ( (uint) iOldSig + 0x00010000) & 0xFFFF0000 ),
                                iOldSig ) != iOldSig );
    }

    static XomLoggingControl()
    {
        _overrides = ArrayList.Synchronized( new ArrayList() );
        _initTime = DateTime.UtcNow;
    }

    public static void WriteEarlyEvent(
        XEvent.Id eventId,
        string eventText)
    {
        // since log targets are not yet initialized, try writing directly to the event
        // log. We'll try to use the component name (name of the dll), but if that fails
        // for some reason, we'll use "xmgmt". We will also ensure the source has been
        // created.

        string source = "commonconfig";
        try
        {
            source = Config.ComponentName;
        }
        catch {};

        // Since the code isn't guaranteed to be running as an admin, we can't be nice and
        // create a source. So you're kinda screwed if you want to actually write an
        // event. instead of simply returning, let's try it and let an exception happen if
        // it happens.

        // 1=info, 2=warning, 3=error
        uint level = ((((uint) eventId) >> 30) & 0x3);
        EventLogEntryType entryType =
            level == 1 ? EventLogEntryType.Information :
            level == 2 ? EventLogEntryType.Warning :
            EventLogEntryType.Error;

        int start;
        int len;
        int maxIndex = eventText.Length - 1;

        for( start = 0; start < maxIndex; start += len ) { // event string must be < 32766 characters
            len = Math.Min( eventText.Length - start, MaxEventLength );
            EventLog.WriteEntry(
                source,
                eventText.Substring( start, len ),
                entryType,
                (int) (((uint) eventId) & 0xFFFF));
        }
    }

    private static volatile bool _init = false;
    private static object _initLock = new object();

    public static void Init()
    {
        if (!_init)
        {
            lock (_initLock)
            {
                if (!_init)
                {
                    Init(Config.Assembly);

                    // initialize the Config-related xmgmt commands
                    ConfigXmgmtCmd.Init();
                    _init = true;
                }
            }
        }
    }

    private static void Init(Assembly assembly)
    {
        try
        {
            // Create default targets
            //
            XomLoggingControl.Targets.Add( "debugoutput", "type=debugoutput" );
            XomLoggingControl.Targets.Add( "ntlog", "type=ntlog;source=" + Config.ComponentName);
            XomLoggingControl.Targets.Add( "console", "type=console" );

        }
        catch (Exception e)
        {
            WriteEarlyEvent(
                XEvent.Id.COMMON_CONFIG_256,
                "LoggingControl: An error occurred while constructing default targets: " + e);
            throw;
        }

        // Attempt to cache settings to be loaded:
        Config.TryCacheSettings(Setting.setup_logroot, Setting.xmgmt_default_target_settings);
        try
        {
            _logRoot = Config.GetSetting(Setting.setup_logroot);
        }
        catch (Exception e)
        {
            _logRoot = null;
            WriteEarlyEvent(
                XEvent.Id.COMMON_CONFIG_257,
                "LoggingControl: An error occurred while retrieving the log root setting: " + e);
            throw;
        }

        try
        {
            _defaultTargetSettings = Config.GetSetting(Setting.xmgmt_default_target_settings);
        }
        catch (Exception e)
        {
            _defaultTargetSettings = null;
            WriteEarlyEvent(
                XEvent.Id.COMMON_CONFIG_258,
                "LoggingControl: An error occurred while retrieving target settings: " + e);
            throw;
        }

        try
        {
            //
            // Do the necessary search and replace on the default target settings
            //

            if (_defaultTargetSettings != null)
            {
                //
                // The targetList specification is a concatenation of multiple,
                // comma delimited setting strings, each of which describes a single
                // target.  Each of these specifications may contain one or more
                // replacable string tokens (identified by surrounding '#'
                // characters) which can be computed from the machine name,
                // component name, or config setting
                //

                if ( _logRoot != null )
                {
                    _defaultTargetSettings = _defaultTargetSettings.Replace(
                        "#LOGROOT#",
                        _logRoot
                        );
                }
                if ( Config.ComponentName != null )
                {
                    _defaultTargetSettings = _defaultTargetSettings.Replace(
                        "#COMPONENT#",
                        Config.ComponentName
                        );
                }
                if ( Config.Server != null )
                {
                    _defaultTargetSettings = _defaultTargetSettings.Replace(
                        "#MACHINE#",
                        Config.Server.ToLower()
                        );
                }
            }

            // register the application  assembly, this assembly (XblCore.dll, unless you've XLUSE_'d this feature),  and
            // all of the assemblies that it references
            RegisterAssembly(Assembly.GetExecutingAssembly());

            RegisterAssemblyAndReferences(assembly);

            //
            // Configure the target settings for our built-in area. This area is
            // added when we register the assembly, so we unfortunately can't
            // move these lines up to the top.
            //

            XomLogArea ntLogArea = XomLoggingControl.Areas[XomAreaName.DefaultNtLog];  // will throw if not exist
            ntLogArea.AddTarget(XomLoggingControl.Targets["ntlog"]);
            ntLogArea.AddTarget(XomLoggingControl.Targets["debugoutput"]);
            ntLogArea.FilterLevel = XomLogLevel.Low;

            Config.DefaultInstance.HandleLogEvent += OnConfigLogEvent;

            if ( 2 == XomLoggingControl.Targets.Count )
            {
              Xom.NtEvent( XEvent.Id.COMMON_CONFIG_260, "No new targets found." );
            }

            XomControl.ControlRequestEvent += new XomControl.ControlRequestEventHandler(XomLoggingControl.OnControlRequest);

        }
        catch (Exception e)
        {
            WriteEarlyEvent(XEvent.Id.COMMON_CONFIG_261, "XomLoggingControl: An error occurred while retrieving target settings: " + e.ToString());
        }
    }

    private static void OnConfigLogEvent(uint eventId, string message, string componentName)
    {
        // ComponentName is configured as part of the nt event infrastructure, so no need to specify here.
      Xom.NtEvent((XEvent.Id)eventId, message);
    }

    private static List<Assembly> _registeredAssemblies = new List<Assembly>();
    public static void RegisterAssembly(Assembly a)
    {
        // Don't register assembly if it's already been registered
        if( _registeredAssemblies.Contains(a)) {
            return;
        }
        _registeredAssemblies.Add(a);

        // Find all areas defined in this assembly using the XomAreaDefinition attribute
        List<string> xomAreaNames = new List<string>();
        object[] atts = a.GetCustomAttributes(false);
        for(int i = 0; i < atts.Length; i++) {
            XomAreaDefinitionAttribute xaa = atts[i] as XomAreaDefinitionAttribute;
            if(xaa != null) {
                if(xomAreaNames.Contains(xaa.Name) == false) {
                    xomAreaNames.Add(xaa.Name);
                }
            }
        }

        // Build list of area setting names and cache the settings
        List<string> areaSettingNames = new List<string>();
        foreach(string areaName in xomAreaNames) {
            areaSettingNames.Add("xmgmt_area_" + areaName);
        }
        Config.TryCacheSettings(areaSettingNames.ToArray());

        // Register areas found by XomAreaDefinition attribute
        foreach(string areaName in xomAreaNames) {
            string settingVarName = "xmgmt_area_" + areaName;

            // Get the config setting for the area
            Type t = typeof(STF.common.config.Setting);
            FieldInfo fi = t.GetField(settingVarName);
            if(fi == null) {
                WriteEarlyEvent(XEvent.Id.COMMON_CONFIG_259,
                                string.Format("Failed to register XMGMT area \"{0}\" in assembly {1}. Field '{2}' not found in the STF.common.config.Setting class.",
                                              areaName, a.FullName, settingVarName));
            } else {
                string settingVal = (string)fi.GetValue(null);

                // Create an area and register it
                XomLogArea area = new XomLogArea(areaName, settingVal);
                XomLoggingControl.RegisterArea(area);
            }
        }
    }

    public static void RegisterAssemblyAndReferences(Assembly a)
    {
        RegisterAssembly(a);

        foreach (AssemblyName assemblyName in a.GetReferencedAssemblies())
        {
            try
            {
                RegisterAssembly(Assembly.Load(assemblyName));
            }
            catch (Exception e)
            {
                WriteEarlyEvent(XEvent.Id.XMGMT_FAILED_TO_REGISTER_ASSEMBLY, String.Format(
                    "XomLoggingControl: An error occurred while registering assembly {0} referenced " +
                    "by assembly {1}. This is likely not fatal. Exception: {2}",
                    assemblyName,
                    a,
                    e.Message));
            }
        }
    }

    public static void RegisterArea( XomLogArea theArea )
    {
        theArea.Init( Config.GetSetting( theArea.Setting ) );

        XomLoggingControl.Areas[ theArea.Name ] = theArea;
    }

    public static bool RegisterNewArea( string areaName, string areaSettings )
    {
        // Already exists? We won't do anything.

        XomLogArea area;
        if (XomLoggingControl.Areas.TryGetValue(areaName, out area))
        {
            return false;
        }

        // No NPDB setting name
        area = new XomLogArea(areaName, null);

        // But we have the settings passed into us
        area.Init(areaSettings);

        // Will throw if it already exists, for the rare race condition. But that's ok.
        XomLoggingControl.Areas.Add(area.Name, area);

        return true;
    }

    public static XomLogTarget CreateTarget( string theTarget )
    {
        string       targetSettings = null;
        XomLogTarget target = null;

        try
        {
            targetSettings = Config.GetSetting( "xmgmt_target_" + theTarget );
            if ( targetSettings != null )
            {
                //
                // The targetList specification is a concatenation of multiple,
                // comma delimited setting strings, each of which describes a
                // single target.  Each of these specifications may contain one
                // or more replacable string tokens (identified by surrounding
                // '#' characters) which can be computed from the machine name,
                // component name, or config setting
                //

                if ( LogRoot != null )
                {
                    targetSettings = targetSettings.Replace(
                        "#LOGROOT#",
                        LogRoot
                        );
                }
                if ( Config.ComponentName != null )
                {
                    targetSettings = targetSettings.Replace(
                        "#COMPONENT#",
                        Config.ComponentName
                        );
                }

                if ( Config.Server != null )
                {
                    targetSettings = targetSettings.Replace(
                        "#MACHINE#",
                        Config.Server.ToLower()
                        );
                }

                // Debug.WriteLine("XMGMT: calling XomLoggingControl.Targets.Add(\"" + theTarget + "\", \"" + targetSettings + "\")...");
                try
                {
                    target = XomLoggingControl.Targets.Add(
                        theTarget,
                        targetSettings,
                        DefaultTargetSettings
                        );
                }
                catch (Exception e)
                {
                    WriteEarlyEvent(
                        XEvent.Id.COMMON_CONFIG_259,
                        String.Format("Failed to add target {0}, params {1}. Exception: {2}\r\n",
                            theTarget,
                            targetSettings,
                            e.Message
                                      )
                        );
                }
            }
        }
        catch (Exception e)
        {
            WriteEarlyEvent(XEvent.Id.COMMON_CONFIG_261, "XomLoggingControl: An error occurred while creating a target: " + e.ToString());
        }
        return target;
    }

    public static void OnControlRequest(object sender, ControlRequestEventArgs args)
    {
        try
        {
            switch (args.Command)
            {
            case "h":
            case "help":
                ProcessHelpRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "gv":
            case "getversion":
                ProcessGetVersionRequest(args);
                args.Handled = true;
                break;

            case "la":
            case "listareas":
                ProcessListAreasRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "lt":
            case "listtargets":
                ProcessListTargetsRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "cal":
            case "changearealevel":
                ProcessChangeAreaLevelRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "nt":
            case "newtarget":
                ProcessNewTargetRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "dt":
            case "deletetarget":
                ProcessDeleteTargetRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "at":
            case "addtarget":
                ProcessAddTargetRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "rt":
            case "removetarget":
                ProcessRemoveTargetRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "rst":
            case "resettarget":
                ProcessResetTargetRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "lo":
            case "listoverrides":
                ProcessListOverridesRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "so":
            case "setoverride":
                ProcessSetOverrideRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "ro":
            case "removeoverride":
                ProcessRemoveOverrideRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "sco":
            case "setcontextonly":
                ProcessSetContextOnlyRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "ut":
            case "uptime":
                ProcessUpTimeRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "na":
            case "newarea":
                ProcessNewAreaRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "da":
            case "deletearea":
                ProcessDeleteAreaRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;

            case "adminsessiondied":
                ProcessAdminSessionDiedRequest(args.CommandArgs, args.RequestId);
                args.Handled = true;
                break;
            }
        }
        catch(Exception e)
        {
            XomControlConnection.SendMessage("Error: " + e.ToString() + "\r\n\r\n", args.RequestId);
        }

    }

    public static void ProcessHelpRequest(string[] args, uint requestId)
    {
        // Note: NewArea and DeleteArea are not shown because no one should ever need to
        // run them. They are really only useful for testing.

        XomControlConnection.SendMessage(
            "Logging and tracing help:\r\n" +
            "  GetVersion\r\n" +
            "  UpTime\r\n" +
            "  ListAreas\r\n" +
            "  ListTargets\r\n" +
            //"  NewArea <area name> <settings>\r\n" +
            //"  DeleteArea <area name>\r\n" +
            "  ChangeAreaLevel <area name> <level = 0,1,2,3,4>\r\n" +
            "  NewTarget <target name> <target parameters>\r\n" +
            "    where <target parameters> can be:\r\n" +
            "       type=File;prefix=<filename prefix>;RotationTime=<time in minutes>;RotationSize=<size in bytes>\r\n" +
            "       type=Remote;address=<ip or hostname of rtrace terminal>\r\n" +
            "  DeleteTarget <target name>\r\n" +
            "  AddTarget <target name> <area name>\r\n" +
            "  RemoveTarget <target name> <area name>\r\n" +
            "  ResetTarget <target name>\r\n" +
            "  ListOverrides\r\n" +
            "  SetOverride <filename> <line> <log 0=no, 1=yes>\r\n" +
            "  RemoveOverride <override index>\r\n" +
            "  SetContextOnly <area name> <yes/no>\r\n\r\n", requestId);
    }

    public static void ProcessGetVersionRequest(ControlRequestEventArgs args)
    {
        try
        {
            Module mod = Config.Assembly.GetModules()[0];
            FileVersionInfo version = FileVersionInfo.GetVersionInfo(mod.FullyQualifiedName);
            XomControlConnection.SendMessage(version.FileVersion, args.RequestId);
        }
        catch(Exception)
        {
            args.hr = HResult.E_FAIL;
        }
    }

    public static void ProcessListAreasRequest(string[] args, uint requestId)
    {
        string areaFilter = args.Length > 0 ? args[0].ToLower() : null;

        StringBuilder strB = new StringBuilder();

        // It's nice when the areas are in sorted order, so we'll incur the more expensive
        // hit since this is a rare operation.
        XomLoggingControl.Areas.SortedForEach(
            delegate(XomLogArea area) {
                string areaName = area.Name.ToLower();
                if ( areaFilter == null || areaName.StartsWith(areaFilter, StringComparison.InvariantCultureIgnoreCase) )
                {
                    strB.Append("Area: ");
                    strB.Append(areaName.PadRight(22));
                    strB.Append(" Lvl: ");
                    strB.Append(area.FilterLevel.ToString().PadLeft(2));
                    strB.Append(" Targets: ");

                    area.Targets.ForEach(
                        delegate(XomLogTarget target)
                        {
                            strB.Append(target.Name);
                            strB.Append(" ");
                        });

                    if (area.ContextOnly)
                    {
                        strB.Append(" ContextOnly=Yes");
                    }

                    strB.Append("\r\n");
                }
            }
        );

        strB.Append("\r\n\r\n");
        XomControlConnection.SendMessage(strB.ToString(), requestId);
    }

    public static void ProcessListTargetsRequest(string[] args, uint requestId)
    {
        StringBuilder strB = new StringBuilder();

        XomLoggingControl.Targets.ForEach(
            delegate(XomLogTarget target)
            {
                strB.Append("Target: ");
                strB.Append(target.Name.PadRight(20));
                strB.Append(" Params: ");
                strB.Append(target.Params);
                strB.Append("\r\n");
            });

        strB.Append("\r\n\r\n");
        XomControlConnection.SendMessage(strB.ToString(), requestId);
    }

    public static void ProcessChangeAreaLevelRequest(string[] args, uint requestId)
    {
        XomLogArea area;
        sbyte oldLvl;

        if (args.Length != 2)
        {
            ProcessHelpRequest(args, requestId);
            return;
        }

        area = Areas[args[0]];
        if (area == null)
        {
            XomControlConnection.SendMessage("Error: Area '" + args[0] + "' not found.", requestId);
            return;
        }

        oldLvl = area.FilterLevel;
        area.FilterLevel = XomLogArea.GetLevel(args[1]);

        RegisterNewChange();

        XomControlConnection.SendMessage("Changed filter level of area '" + args[0] + "' from " + oldLvl + " to " + area.FilterLevel + "\r\n\r\n" , requestId);
    }


    public static void ProcessNewTargetRequest(string[] args, uint requestId)
    {
        if (args.Length != 2)
        {
            ProcessHelpRequest(args, requestId);
            return;
        }
        XomLogTarget target = Targets[args[0]];

        if (target != null)
        {
            XomControlConnection.SendMessage("Target " + args[0] + " already exists, cannot replace.\r\n\r\n" , requestId);
        }
        else
        {
            Targets.Add(args[0], args[1], requestId);

            RegisterNewChange();

            XomControlConnection.SendMessage("Added target " + args[0] + "\r\n\r\n" , requestId);
        }
    }

    public static void ProcessDeleteTargetRequest(string[] args, uint requestId)
    {
        StringBuilder strB = new StringBuilder();
        bool found = false;

        //
        // remove from areas
        //
        XomLogTarget target = Targets[args[0]];

        if (target != null)
        {
            XomLoggingControl.Areas.ForEach(
                delegate(XomLogArea area)
                {
                    if (area.RemoveTarget(target))
                    {
                        strB.Append("Removed " + args[0] + " from " + area.Name + "\r\n");
                        found = true;
                    }
                }
            );

            if (Targets.Remove(target.Name))
            {
                strB.Append("Removed " + args[0] + " from targets list\r\n\r\n");
                found = true;
            }
        }

        if ( !found )
        {
            XomControlConnection.SendMessage("Error: Target '" + args[0] + "' not found!\r\n\r\n" , requestId);
        }
        else
        {
            RegisterNewChange();

            XomControlConnection.SendMessage(strB.ToString() , requestId);
        }
    }

    public static void ProcessAddTargetRequest(string[] args, uint requestId)
    {
        XomLogTarget target;
        XomLogArea area;

        if (args.Length != 2)
        {
            ProcessHelpRequest(args, requestId);
            return;
        }

        area = Areas[args[1]];
        if (area == null)
        {
            XomControlConnection.SendMessage("Error: Area '" + args[1] + "' not found!\r\n\r\n" , requestId);
            return;
        }

        target = Targets[args[0]];
        if (target == null)
        {
            XomControlConnection.SendMessage("Error: Target '" + args[0] + "' not found!\r\n\r\n" , requestId);
            return;
        }

        area.AddTarget(target);

        RegisterNewChange();

        XomControlConnection.SendMessage("Target '" + args[0] + "' assigned to area '" + args[1] + "'\r\n\r\n" , requestId);
    }

    public static void ProcessRemoveTargetRequest(string[] args, uint requestId)
    {
        XomLogTarget target;
        XomLogArea area;

        if (args.Length != 2)
        {
            ProcessHelpRequest(args, requestId);
            return;
        }

        if (!XomLoggingControl.Areas.TryGetValue(args[1], out area))
        {
            XomControlConnection.SendMessage("Error: Area '" + args[1] + "' not found!\r\n\r\n" , requestId);
            return;
        }

        target = Targets[args[0]];
        if (target == null)
        {
            XomControlConnection.SendMessage("Error: Target '" + args[0] + "' not found!\r\n\r\n" , requestId);
            return;
        }

        area.RemoveTarget(target);

        RegisterNewChange();

        XomControlConnection.SendMessage("Target '" + args[0] + "' removed from area '" + args[1] + "'\r\n\r\n" , requestId);
    }

    public static void ProcessResetTargetRequest(string[] args, uint requestId)
    {
        XomLogTarget target = Targets[args[0]];

        if( target == null )
        {
            XomControlConnection.SendMessage("Error: Target '" + args[0] + "' not found!\r\n\r\n" , requestId);
            return;
        }

        target.Reset();

        RegisterNewChange();

        XomControlConnection.SendMessage("Target '" + args[0] + "' has been reset.\r\n\r\n" , requestId);
    }

    public static void ProcessListOverridesRequest( string[] args, uint requestId )
    {
        StringBuilder strB = new StringBuilder();

        IEnumerator overEnum = _overrides.GetEnumerator();
        int iOverride = 0;

        while( overEnum.MoveNext() )
        {
            XomLineOverride lo = (XomLineOverride) overEnum.Current;

            // "%d: F:%s L:%d On:%d\r\n"
            strB.Append( iOverride );
            strB.Append( ": F:" );
            strB.Append( lo.szFile );
            strB.Append( " L:" );
            strB.Append( lo.uiLine );
            strB.Append( " On:" );
            strB.Append( lo.fCanLog ? "1\r\n" : "0\r\n" );

            iOverride++;
        }

        if( 0 == iOverride )
        {
            strB.Append( "No overrides currently active\r\n" );
        }

        XomControlConnection.SendMessage( strB.ToString(), requestId );
    }

    public static void ProcessSetOverrideRequest( string[] args, uint requestId )
    {
        //
        // Find out what the caller wants to override
        //
        if( args.Length != 3 )
        {
            ProcessHelpRequest( args, requestId );
            return;
        }

        string szFile = args[ 0 ].ToLower();
        uint uiLine = Convert.ToUInt32( args[ 1 ] );
        bool fCanLog = true;

        try
        {
            fCanLog = Convert.ToBoolean( args[ 2 ] );
        }
        catch
        {
            fCanLog = ( Convert.ToInt32( args[ 2 ] ) != 0 );
        }

        //
        // See if this override already exists
        //
        XomLineOverride lo = null;
        IEnumerator overEnum = _overrides.GetEnumerator();
        int iOverride = 0;

        while( overEnum.MoveNext() )
        {
            lo = (XomLineOverride) overEnum.Current;

            if( ( lo.uiLine == uiLine ) && ( lo.szFile == szFile ) )
            {
                break;
            }

            lo = null;
            iOverride++;
        }

        if( lo != null )
        {
            lo.fCanLog = fCanLog;
        }
        else
        {
            lo = new XomLineOverride( szFile, uiLine, fCanLog );

            iOverride = _overrides.Add( lo );
        }

        RegisterNewChange();

        XomControlConnection.SendMessage(
                                "Override #" + iOverride + " added/altered\r\n",
                                requestId );
    }

    public static void ProcessRemoveOverrideRequest( string[] args, uint requestId )
    {
        if( args.Length != 1 )
        {
            ProcessHelpRequest( args, requestId );
            return;
        }

        int iIndex = Convert.ToInt32( args[ 0 ] );

        try
        {
            _overrides.RemoveAt( iIndex );
        }
        catch
        {
            XomControlConnection.SendMessage( "Override remove of index " + iIndex + " failed\r\n", requestId );
            return;
        }

        RegisterNewChange();

        XomControlConnection.SendMessage( "Override " + iIndex + " removed\r\n", requestId );
    }

    public static void ProcessSetContextOnlyRequest(string[] args, uint requestId)
    {
        if (args.Length != 2)
        {
            ProcessHelpRequest(args, requestId);
            return;
        }

        XomLogArea area;
        if (!XomLoggingControl.Areas.TryGetValue(args[1], out area))
        {
            XomControlConnection.SendMessage("Error: Area '" + args[0] + "' not found.", requestId);
            return;
        }

        area.ContextOnly = XomLogArea.ParseContextOnlySetting(args[1]);

        RegisterNewChange();

        XomControlConnection.SendMessage("Area context only setting updated." , requestId);
    }

    private static void ProcessUpTimeRequest(string[] args, uint requestId)
    {
        if (args.Length != 0)
        {
            ProcessHelpRequest(args, requestId);
            return;
        }

        XomControlConnection.SendMessage(UpTime.ToString() , requestId);
    }

    private static void ProcessNewAreaRequest(string[] args, uint requestId)
    {
        if (args.Length < 1 || args.Length > 2)
        {
            ProcessHelpRequest(args, requestId);
            return;
        }

        bool fOk = RegisterNewArea(args[0], args.Length > 1 ? args[1] : null);

        RegisterNewChange();

        XomControlConnection.SendMessage("Area \"" + args[0] + "\" " + (string)((fOk) ? "" : "not ") + "created.", requestId);
    }
    private static void ProcessDeleteAreaRequest(string[] args, uint requestId)
    {
        if (args.Length != 1)
        {
            ProcessHelpRequest(args, requestId);
            return;
        }

        XomLoggingControl.Areas.Remove(args[0]);

        RegisterNewChange();

        XomControlConnection.SendMessage("Area \"" + args[0] + "\" removed.", requestId);
    }

    public static void ProcessAdminSessionDiedRequest(string[] args, uint requestId)
    {
        List<XomLogTarget> targets = new List<XomLogTarget>();

        XomLoggingControl.Targets.ForEach(
            delegate(XomLogTarget target)
            {
                if (target.Session == requestId)
                {
                    targets.Add(target);
                }
            });

        // If there is nothing to remove, cut out early.
        if (targets.Count == 0)
        {
            return;
        }

        foreach (XomLogTarget target in targets)
        {
            //
            // remove from areas
            //

            XomLoggingControl.Areas.ForEach(
                delegate(XomLogArea area)
                {
                    area.RemoveTarget(target);
                }
            );

            Targets.Remove(target.Name);
        }

        RegisterNewChange();
    }

    public static void Close()
    {
        XomLoggingControl.Targets.ForEach(
            delegate(XomLogTarget target)
            {
                target.Close();
            });

        XomControl.ControlRequestEvent -= new XomControl.ControlRequestEventHandler(XomLoggingControl.OnControlRequest);
    }

    public static bool CheckOverrideList( string szFile, int iLine, ref bool fCanLog )
    {
        //
        // See if this override already exists
        //
        XomLineOverride lo = null;
        IEnumerator overEnum = _overrides.GetEnumerator();

        bool fRet = false;
        int cchFile = 0;

        while( overEnum.MoveNext() )
        {
            lo = (XomLineOverride) overEnum.Current;

            if( lo.uiLine == iLine )
            {
                int cchPattern = lo.szFile.Length;

                if( 0 == cchFile )
                {
                    cchFile = szFile.Length;
                }

                if( ( cchFile >= cchPattern ) &&
                    ( szFile.Substring( cchFile - cchPattern ) == lo.szFile ) )
                {
                    fCanLog = lo.fCanLog;
                    fRet = true;
                    break;
                }
            }
        }

        return( fRet );
    }
}

//------------------------------------------------------------------------
// New public entrypoints for all Xom logging/tracing/eventing
//------------------------------------------------------------------------
public static class Xom
{
    //
    // XomTrace
    //

    public static void Trace(string areaName, XomLogTargetContext msgCtx, LogLevel level, string msgFormat, params object[] args)
    {
        // Lookup the area by name
        XomLogArea area = GetAreaByName(areaName);
        if(area == null) {
            return;
        }

        area.Log(msgCtx, (sbyte)level, 0, null, null, msgFormat, args);
    }

    public static void Trace(string areaName, LogLevel level, string msgFormat, params object[] args)
    {
        //Instrument(XomAreaName.DefaultNtLog);
        Trace(areaName, new XomLogTargetContext(Floken.Current), level, msgFormat, args);
    }

    //
    // XomLog
    //

    public static void Log(string areaName, XomLogTargetContext msgCtx, Exception e, string msgFormat, params object[] args)
    {
        // Lookup the area by name
        XomLogArea area = GetAreaByName(areaName);
        if(area == null) {
            return;
        }

        area.Log(msgCtx, (sbyte)LogLevel.L_NORMAL, 0, null, e, msgFormat, args);
    }

    public static void Log(string areaName, XomLogTargetContext msgCtx, string msgFormat, params object[] args)
    {
        Log(areaName, msgCtx, null, msgFormat, args);
    }

    public static void Log(string areaName, string msgFormat, params object[] args)
    {
        Instrument(areaName);
        Log(areaName, new XomLogTargetContext(Floken.Current), null, msgFormat, args);
    }

    public static void Log(string areaName, Exception ex, string msgFormat, params object[] args)
    {
        Instrument(areaName);
        Log(areaName, new XomLogTargetContext(Floken.Current), ex, msgFormat, args);
    }

    //
    // XomNtEvent
    //

    // Replacements for XomNtDataEvent
    public static void NtDataEvent(XEvent.Id eventId, XomLogTargetContext msgCtx, byte[] msgData, string msgFormat, params object[] args)
    {
        NtDataEvent(eventId, msgCtx, null, msgData, msgFormat, args);
    }
    public static void NtDataEvent(XEvent.Id eventId, XomLogTargetContext msgCtx, Exception ex, byte[] msgData, string msgFormat, params object[] args)
    {
        // Get the DefaultNtLog area
        XomLogArea area = GetAreaByName(XomAreaName.DefaultNtLog);
        if(area == null) {
            return;
        }

        // Pull the level out of the EventID
        sbyte level = (sbyte)((((uint)XEvent.SeverityFromId(eventId)) >> 30) & 0x3);

        // Log to the area
        area.Log(msgCtx, level, XEvent.MessageFromId(eventId), msgData, ex, msgFormat, args);
    }

    // Replacements for XomNtEvent
    public static void NtEvent(XEvent.Id eventId, XomLogTargetContext msgCtx, string msgFormat, params object[] args)
    {
        NtDataEvent(eventId, msgCtx, null, msgFormat, args);
    }
    public static void NtEvent(XEvent.Id eventId, XomLogTargetContext msgCtx, Exception ex, string msgFormat, params object[] args)
    {
        NtDataEvent(eventId, msgCtx, ex, null, msgFormat, args);
    }

    // Replacements for XomNtDataDynEvent
    public static void NtDataDynEvent(XEvent.Id eventId, XomLogTargetContext msgCtx, byte[] msgData, string msgFormat, params object[] args)
    {
        NtDataEvent(eventId, msgCtx, null, msgData, "Dynamic Event: " + msgFormat, args);
    }
    public static void NtDataDynEvent(XEvent.Id eventId, XomLogTargetContext msgCtx, Exception ex, byte[] msgData, string msgFormat, params object[] args)
    {
        NtDataEvent(eventId, msgCtx, ex, msgData, "Dynamic Event: " + msgFormat, args);
    }

    //
    // Non-flowtoken-providing overrides for events.
    //

    // Replacements for XomNtDataEvent
    public static void NtDataEvent(XEvent.Id eventId, byte[] msgData, string msgFormat, params object[] args)
    {
        Instrument(XomAreaName.DefaultNtLog);
        NtDataEvent(eventId, new XomLogTargetContext(Floken.Current), null, msgData, msgFormat, args);
    }
    public static void NtDataEvent(XEvent.Id eventId, Exception ex, byte[] msgData, string msgFormat, params object[] args)
    {
        Instrument(XomAreaName.DefaultNtLog);
        NtDataEvent(eventId, new XomLogTargetContext(Floken.Current), ex, msgData, msgFormat, args);
    }

    // Replacements for XomNtEvent
    public static void NtEvent(XEvent.Id eventId, string msgFormat, params object[] args)
    {
        Instrument(XomAreaName.DefaultNtLog);
        NtDataEvent(eventId, new XomLogTargetContext(Floken.Current), null, msgFormat, args);
    }
    public static void NtEvent(XEvent.Id eventId, Exception ex, string msgFormat, params object[] args)
    {
        Instrument(XomAreaName.DefaultNtLog);
        NtDataEvent(eventId, new XomLogTargetContext(Floken.Current), ex, null, msgFormat, args);
    }

    // Replacements for XomNtDataDynEvent
    public static void NtDataDynEvent(XEvent.Id eventId, byte[] msgData, string msgFormat, params object[] args)
    {
        Instrument(XomAreaName.DefaultNtLog);
        NtDataEvent(eventId, new XomLogTargetContext(Floken.Current), null, msgData, "Dynamic Event: " + msgFormat, args);
    }
    public static void NtDataDynEvent(XEvent.Id eventId, Exception ex, byte[] msgData, string msgFormat, params object[] args)
    {
        Instrument(XomAreaName.DefaultNtLog);
        NtDataEvent(eventId, new XomLogTargetContext(Floken.Current), ex, msgData, "Dynamic Event: " + msgFormat, args);
    }

    public static XomLogArea GetAreaByName(string areaName)
    {
        XomLogArea area;
        if (!XomLoggingControl.Areas.TryGetValue(areaName, out area))
        {
            return null;
        }
        return area;
    }

    private static class Throttler
    {
        private class ThrottleInfo
        {
            public long Count;
            public DateTime LastReportTime;
        }

        private static Dictionary<string, ThrottleInfo> _ThrottledMessages = new Dictionary<string, ThrottleInfo>();
        private static object _ThrottledMessagesLock = new object();

        internal static bool ShouldSquelch(string key, out long count, int secondsToSquelch, bool resetCount)
        {
            count = 0;
            try
            {
                ThrottleInfo info;

                // Minimize lock time
                lock (_ThrottledMessagesLock)
                {
                    if (!_ThrottledMessages.TryGetValue(key, out info))
                    {
                        info = new ThrottleInfo();
                        info.Count = 0;
                        info.LastReportTime = DateTime.MinValue;
                        _ThrottledMessages[key] = info;
                    }
                }

                // Tick
                count = Interlocked.Increment(ref info.Count);
                TimeSpan elapsedTime = DateTime.Now - info.LastReportTime;

                // Time to report?
                if (elapsedTime.TotalSeconds >= secondsToSquelch)
                {
                    info.LastReportTime = DateTime.Now;
                    if (resetCount)
                    {
                        info.Count = 0;
                    }

                    // false = don't throttle
                    return false;
                }

                // true = throttle
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

    }

    [ThreadStatic]
    private static int _InstrumentCount = 0;

    private static void Instrument(string areaName)
    {
        try
        {
            if (++_InstrumentCount > 1)
            {
                // recursion FAIL!
                return;
            }

            // Write to our special area
            XomLogArea area = GetAreaByName(XomAreaName.XomInstrumentation);
            if (area == null) {
                return;
            }

            // No targets = feature shut off (as much as possible)
            if (area.Targets.Count <= 0)
            {
                return;
            }

            // Is SgInfo available?
            // Bail out for mainline cases
            string sgInfoState;
            if (AAInfo.IsCached)
            {
                sgInfoState = "aacache";
                //return;
            }
            else if (AAInfo.IsActiveAuthAvailable)
            {
                sgInfoState = "aaget";
            }
            else if (SGInfo.IsCached)
            {
                sgInfoState = "cache";
                //return;
            }
            else if (SGInfo.IsAvailable)
            {
                sgInfoState = "get";
            }
            else
            {
                sgInfoState = "none";
                //return;
            }

            // Get file and line number of the original Xom.Log / Xom.NtEvent call
            string srcFile;
            ushort srcLine;
            EventBuilder.GetStackSrc(new StackTrace(true), out srcFile, out srcLine);
            int pos = srcFile.IndexOf("\\private\\");
            if (pos > 0)
            {
                srcFile = srcFile.Substring(pos);
            }

            // Throttle messages...
            string key = srcFile + ":" + srcLine + ":" + sgInfoState;
            long count;

            // once per hour
            if (!Throttler.ShouldSquelch(key, out count, 3600, false))
            {
                // Log it
                area.Log(XomLogTargetContext.Empty, (sbyte)LogLevel.L_NORMAL, 0, null, null,
                         "SGINFOSTATE|{0}|{1}|{2}:{3}|{4}",
                         sgInfoState, areaName, srcFile, srcLine, count);
            }
        }
        catch (Exception)
        {
        }
        finally
        {
            _InstrumentCount--;
        }
    }
}

//------------------------------------------------------------------------
// Log level enumeration (matches levels used by old macros)
//------------------------------------------------------------------------
public enum LogLevel : sbyte {
    L_ON      = 0, L_LOW    = 0,
    L_INFO    = 1, L_NORMAL = 1,
    L_WARNING = 2, L_HIGH   = 2,
    L_ERROR   = 3,
    L_MUTED   = 4, L_OFF    = 4,
};

//------------------------------------------------------------------------
// Attrubite used to tag an assembly that defines a log area
//------------------------------------------------------------------------
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public class XomAreaDefinitionAttribute : Attribute
{
    public XomAreaDefinitionAttribute(string areaName)
    {
        this.Name = areaName;
    }

    public readonly string Name;
}
}
