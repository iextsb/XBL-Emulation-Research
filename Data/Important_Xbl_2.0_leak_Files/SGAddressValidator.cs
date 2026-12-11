//
// SGAddressValidator.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Simple, fast, static class for determining if a request came from a real SG's client ip 
// range or not. 
//
// 7/2007 kgoodier
//

using System;
using System.Collections.Generic;
using System.Net;
using System.Web;

using xonline.common.config;
using xonline.common.mgmt;

namespace xonline.common.service
{

public static class SGAddressValidator
{

    public enum Answer 
    {
        Yes,
        No,
        Unknown
    };

    // -------------------------------------------------------------------------
    // Check - did this request come from a real SG? Note this doesn't work on Xblobs 
    // (returns Unknown) nor does it work for STF requests (FakeSG) -- it will return No 
    // when it should probably return Yes.
    //
    // Returns 
    // Yes if request ip came from real SG
    // No if it didn't
    // Unknown if Xblob or STF or otherwise unknown
    // -------------------------------------------------------------------------
    public static Answer Check(HttpContext ctx)
    {
        return Check(new HttpContextAdapter(ctx));
    }

    public static Answer Check(HttpContextAdapter ctx)
    {
        // Don't blow up if HttpContext is null
        if (ctx == null)
        {
            return Answer.Unknown;
        }

        IPAddress srcIP = null;
        ushort srcPort  = 0;
        GetSourceAddress(ctx, ref srcIP, ref srcPort);
        Answer ans = Check(srcIP, srcPort);

        // We need to check for STF tests, which will use FakeSG to provide SGInfo but 
        // won't come from any known IP address.  The http header that identifies tests is 
        // "Relja: true".
        if (ans == Answer.No && ctx.Request != null && ctx.Request.Headers["Relja"] != null)
        {
            ans = Answer.Unknown;
        }

        return ans;
    }

    // -------------------------------------------------------------------------
    // Check - overload for IPAddress
    // -------------------------------------------------------------------------
    public static Answer Check(IPAddress ipAddr, ushort port)
    {
        UInt32 ip = ConfigUtil.IpAddressToDword(ipAddr);
        return Check(ip, port);
    }

    // -------------------------------------------------------------------------
    // Check - overload for uint32 ip (real implementation)
    // -------------------------------------------------------------------------
    public static Answer Check(UInt32 ip, ushort port)
    {
        // Ensure static initialization complete, see Initialize
        Initialize();
        
        // Grab a local copy of the global
        Dictionary<string, IInterfaceInfo> sgInterfaces = _SgInterfaces;
        if (sgInterfaces == null)
        {
            Xom.Trace(XomAreaName.aainfo, LogLevel.L_LOW, "SGAddressValidator: Check returning Unknown, not initialized");
            return Answer.Unknown;
        }

        // Handy IInterfaceInfo fields:
        //   SgIpAddressBegin (IPAddress)
        //   SgIpAddressBeginDword
        //   SgIpAddressEnd (IPAddress)
        //   SgIpAddressEndDword
        //   SgPortBegin (int)
        //   SgPortEnd (int)
   
        foreach (IInterfaceInfo ifInfo in sgInterfaces.Values)
        {
            if (ip < ifInfo.SgIpAddressBeginDword ||
                ip > ifInfo.SgIpAddressEndDword)
            {
                continue;
            }

            if (port < ifInfo.SgPortBegin ||
                port > ifInfo.SgPortEnd)
            {
                continue;
            }

            Xom.Trace(XomAreaName.aainfo, LogLevel.L_LOW, String.Format(
                    "SGAddressValidator: Check returning Yes for ip 0x{0:X}, port {1}", 
                    ip, port));
            return Answer.Yes;
        }
   
        Xom.Trace(XomAreaName.aainfo, LogLevel.L_LOW, String.Format(
                "SGAddressValidator: Check returning No for ip 0x{0:X}, port {1}", 
                ip, port));
        return Answer.No;
    }
    


    // -------------------------------------------------------------------------
    // SGAddressValidator - static constructor, loads all SG ip settings from NPDB 
    // (t_server_nics).
    // -------------------------------------------------------------------------
    static SGAddressValidator()
    {
        // register for callbacks
        Config.ServerListChange += new ServerListChangeEventHandler(SGAddressValidator.OnServerListChange);
        Config.InterfaceChange += new InterfaceChangeEventHandler(SGAddressValidator.OnInterfaceChange);
    }

    //////////////////////////////////////////////////////////
    // Initialize
    //
    // Public static methods of this class MUST call this method (Initialize) to guarantee
    // all static members are properly initialized before doing any work.
    // Note: Right now this is really limited to just public methods that need to access _SgInterfaces
    private static void Initialize()
    {
        if ( !_fInitialized )
        {
            lock ( _lockInit )
            {
                if ( !_fInitialized )
                {
                    Xom.Trace(XomAreaName.aainfo, LogLevel.L_NORMAL, "SGAddressValidator: Initializing...");

                    // Kick off a fresh refresh
                    string[] servers = Config.GetServerListByInterface(Interface.sgsvc_int);
                    Dictionary<string, IInterfaceInfo> sgInterfaces = new Dictionary<string, IInterfaceInfo>(servers.Length);
                    RefreshServerList(servers, sgInterfaces);
                    
                    // Swap out member with fresh local copy real fast like
                    _SgInterfaces = sgInterfaces;
                    _fInitialized = true;

                    Xom.Trace(XomAreaName.aainfo, LogLevel.L_NORMAL, "SGAddressValidator: Done initializing.");
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // Callback from Config when server lists change
    // -------------------------------------------------------------------------
    public static void OnServerListChange(
        object sender, 
        ServerListChangeEventArgs args)
    {
        if (args.Interface != Interface.sgsvc_int)
        {
            // we're only concerned with the sg's internal interfaces
            return;
        }

        // Ensure static initialization complete, see Initialize
        Initialize();

        // We're dumb. Maybe only 1 server changed, but we're going to rebuild the whole 
        // thing. Not too expensive, much simpler.
        Dictionary<string, IInterfaceInfo> sgInterfaces = new Dictionary<string, IInterfaceInfo>(args.ValueNew.Length);
        RefreshServerList(args.ValueNew, sgInterfaces);
        
        // Swap out member with fresh local copy real fast like
        _SgInterfaces = sgInterfaces;
    }

    // -------------------------------------------------------------------------
    // Callback from Config when interfaces change
    // -------------------------------------------------------------------------
    public static void OnInterfaceChange(
        object sender,
        InterfaceChangeEventArgs args)
    {
        if (args.Interface != Interface.sgsvc_int)
        {
            // we're only concerned with the sg's internal interfaces
            return;
        }

        // Ensure static initialization complete, see Initialize
        Initialize();

        RefreshInterface(args.ValueNew, _SgInterfaces);
    }

    // -------------------------------------------------------------------------
    // RefreshServerList - reloads the entire list of SG ips
    // -------------------------------------------------------------------------
    private static void RefreshServerList(
        string[] serverList, 
        Dictionary<string, IInterfaceInfo> sgInterfaces)
    {
        foreach (string server in serverList)
        {
            IInterfaceInfo ifInfo = Config.GetInterface(server, Interface.sgsvc_int);
            RefreshInterface(ifInfo, sgInterfaces);
        }
    }

    // -------------------------------------------------------------------------
    // RefreshInterface - reloads only a single SG ip and replaces its entry in the 
    // dictionary.
    // -------------------------------------------------------------------------
    private static void RefreshInterface(
        IInterfaceInfo ifInfo,
        Dictionary<string, IInterfaceInfo> sgInterfaces)
    {
        // nothing fancy... but it could be!
        sgInterfaces[ifInfo.ServerName] = ifInfo;
        Xom.Trace(XomAreaName.aainfo, LogLevel.L_NORMAL, String.Format(
                "SGAddressValidator: Server({0}) Ip({1} - {2}) Port({3} - {4})",
                ifInfo.ServerName, 
                ifInfo.SgIpAddressBeginString, ifInfo.SgIpAddressEndString,
                ifInfo.SgPortBegin, ifInfo.SgPortEnd));
    }

    // -------------------------------------------------------------------------
    // Retrieve the request's IP address and port
    // -------------------------------------------------------------------------
    public static void GetSourceAddress(
        HttpContext ctx,
        ref IPAddress srcIP,
        ref ushort srcPort)
    {
        GetSourceAddress(new HttpContextAdapter(ctx), ref srcIP, ref srcPort);
    }

    public static void GetSourceAddress(
        HttpContextAdapter ctx,
        ref IPAddress srcIP, 
        ref ushort srcPort)
    {
        string sgIPPort = ctx.Request.Headers[XHttpHdr.SGIPPORT];
        if (sgIPPort != null)
        {
            // The UDP adaptor adds this header so the front door attempts to talk back to the
            // correct IP and port.
            // XrlScan also adds this header, because the GetServerVariables() call below
            // is incredibly expensive (for reasons beyond our understanding...)
            int colon = sgIPPort.IndexOf(':');
            if (colon == -1)
            {
                throw new ExceptionWithEventId(XEvent.Id.AUTHDATA_VERIFICATION_ERROR_1, "SGIPPort invalid: " + sgIPPort);
            }
            srcIP = IPAddress.Parse(sgIPPort.Substring(0,colon));
            srcPort = Convert.ToUInt16(sgIPPort.Substring(colon + 1));
        }
        else
        {
            srcIP = ctx.Request.RemoteEP.Address;
            srcPort = (ushort)ctx.Request.RemoteEP.Port;
        }
    }

    private static Dictionary<string, IInterfaceInfo>    _SgInterfaces = null;
    private static volatile bool _fInitialized = false;
    private static object _lockInit = new object();

}

}

