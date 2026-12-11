/*
 * Copyright (c) 2008 Microsoft Corporation
 *
 * LiveInfo FD Service Utilities
 *
 * LiveInfoUtil.cs
 *
 * Implementation of LiveInfoUtil for LiveInfo FD Service
 *
 */

using System.Diagnostics;
using xonline.common.mgmt;
using xonline.common.service;

namespace xonline.server.liveinfo.fd
{
    public static class LiveInfoUtil
    {
        public static string EscapeLiveRegistryString(string s)
        {
            return s.Replace("^", "^^").Replace("=", "^=").Replace(";", "^;");
        }

        public static string UnescapeLiveRegistryString(string s)
        {
            return s.Replace("^^", "^").Replace("^=", "=").Replace("^;", ";");
        }

        public static uint ReverseBytes(uint inValue)
        {
            return (inValue & 0x000000FFU) << 24 | (inValue & 0x0000FF00U) << 8 |
                   (inValue & 0x00FF0000U) >> 8 | (inValue & 0xFF000000U) >> 24;
        }
    }
} // namespace xonline.server.liveinfo.fd


