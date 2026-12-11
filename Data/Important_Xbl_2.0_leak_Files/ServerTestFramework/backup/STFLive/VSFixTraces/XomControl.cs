using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using STF.common.service;


namespace STF.common.mgmt
{
[ComVisible(false)]
public static class XomControl
{
    // 
    // event callback stuff
    //
    [ComVisible(false)]
    public delegate void ControlRequestEventHandler (object sender, ControlRequestEventArgs args);

    private static ControlRequestEventHandler eventHandler;

    public static event ControlRequestEventHandler ControlRequestEvent
    {
        [MethodImpl(MethodImplOptions.Synchronized)]
        add
        {
            ControlRequestEventHandler prev = eventHandler;
            eventHandler = (ControlRequestEventHandler)Delegate.Combine(eventHandler, value);

            // Only startup if this is the first entry to be added
            if (prev == null && eventHandler != null && _isXmgmtConnectionOn)
            {
                XomControlConnection.Startup();
            }
        }

        [MethodImpl(MethodImplOptions.Synchronized)]
        remove
        {
            ControlRequestEventHandler prev = eventHandler;
            eventHandler = (ControlRequestEventHandler)Delegate.Remove(eventHandler, value);

            if (prev != null && eventHandler == null && _isXmgmtConnectionOn)
            {
                XomControlConnection.Shutdown();
            }
        }
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public static void OnControlRequest(ControlRequestEventArgs args)
    {
        if (!_isXmgmtConnectionOn)
            return;
        
        if (eventHandler != null)
        {
            eventHandler(null, args);
        }

        if (args.Handled == false)
        {
            XomControlConnection.SendMessage("Unknown command.\r\n", args.RequestId);
        }
    }

    public static bool ConnectToXmgmt
    {
        get { return _isXmgmtConnectionOn; }
        set { 
                if ( null == eventHandler ) // otherwise it's too late to turn the XMgmt Connection off
                    _isXmgmtConnectionOn = value;
            }
    }
    
    private static bool _isXmgmtConnectionOn = true;
}


[ComVisible(false)]
public class ControlRequestEventArgs : EventArgs
{
    public string FullCommand;
    public string Command;
    public string[] CommandArgs;
    public uint RequestId;

    private HResult _hr = HResult.S_OK;

    public HResult hr
    {
        get
        {
            return _hr;
        }
        set
        {
            if (_hr.IsOk())
            {
                // We're going to keep the first hr != S_OK
                _hr = value;
            }
        }
    }

    // NOTE: this should only be set by event handlers to true when 
    //       an event is responded to.    otherwise, don't set it!
    public bool Handled;
    
    public ControlRequestEventArgs (string message, uint requestId)
    {
        FullCommand = message.Trim();

        // BUGBUG: this won't accept spaces in params values
        string[] parts = FullCommand.Split(new char[] {' '});
        
        //  Remove any zero-length parameters
        ArrayList tempPartsArray = new ArrayList();
        foreach(string part in parts)
        {
            if(part.Length != 0)
                tempPartsArray.Add(part);
        }

        //  Copy to final array
        parts = new string[tempPartsArray.Count];
        tempPartsArray.CopyTo(parts);

        //  Process the command
        this.Command = parts[0].ToLower();
        this.CommandArgs = new string[parts.Length-1]; // Always make it safe for callers to check the length of this
        if (parts.Length > 1)
        {
            Array.Copy(parts, 1, this.CommandArgs, 0, parts.Length-1);
        }
        
        this.RequestId = requestId;
        this.Handled = false;
    }
}

    
}

