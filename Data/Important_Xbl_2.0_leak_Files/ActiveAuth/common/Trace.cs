
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;

using xonline.common.mgmt;

namespace xonline.server.activeauth.common
{

/// <summary>
/// Trace class - handy wrappers for making tracing prettier and easier 
/// </summary>
internal static class Trace
{
    internal static void Low(string format, params object[] args)
    {
        Xom.Trace(XomAreaName.aamodule, LogLevel.L_LOW, Timestamp + format, args);
    }

    internal static void Normal(string format, params object[] args)
    {
        Xom.Trace(XomAreaName.aamodule, LogLevel.L_NORMAL, Timestamp + format, args);
    }

    internal static void High(string format, params object[] args)
    {
        Xom.Trace(XomAreaName.aamodule, LogLevel.L_HIGH, Timestamp + format, args);
    }

    internal static void Error(string format, params object[] args)
    {
        Xom.Trace(XomAreaName.aamodule, LogLevel.L_ERROR, Timestamp + format, args);
    }

    private static string Timestamp
    {
        get
        {
            DateTime dt = DateTime.Now;
            return dt.ToString(@"hh:mm:ss.fff ");
        }
    }

}


} // namespace



