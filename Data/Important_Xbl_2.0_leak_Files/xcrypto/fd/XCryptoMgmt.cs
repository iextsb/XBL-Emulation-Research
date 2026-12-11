using System;
using System.Collections.Generic;

using xonline.common.config;
using xonline.common.xcrypto;
using xonline.common.service;
using xonline.common.protocol;
using xonline.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.log)]
[assembly: XomAreaDefinition(XomAreaName.Reporting)]
[assembly: XomAreaDefinition(XomAreaName.XCrypto)]

namespace xonline.server.xcrypto.fd
{
    public static class XCryptoMgmt
    {
        private static string _helpString = "XCrypto help:\r\n RefreshCache -- Force the XCrypto cache to refresh";

        static XCryptoMgmt()
        {
            XomControl.ControlRequestEvent += new XomControl.ControlRequestEventHandler(XCryptoMgmt.OnControlRequest);
        }
        
        public static void Init()
        {
            // This space intentionally left blank.
            // This empty function is referenced by XCrypto, so it will
            // run the static constructor when the assembly is referenced.
        }

        public static void OnControlRequest(object sender, ControlRequestEventArgs args)
        {
            string cmd = args.Command.ToLower();
            switch(cmd)
            {
                case "help":
                   XomControlConnection.SendMessage(_helpString, args.RequestId);
                   args.Handled = true;
                   break;
                case "refreshcache":
                   try
                   {
                       CryptoKeyCache.RefreshCache();
                       XomControlConnection.SendMessage("Cache successfully refreshed.", args.RequestId);
                   }
                   catch(Exception e)
                   {
                       XomControlConnection.SendMessage("Cache failed to refresh.  Exception:", args.RequestId);
                       XomControlConnection.SendMessage(e.ToString(), args.RequestId);
                   }

                   args.Handled = true;
                   break;
            }
        }
    }
}
