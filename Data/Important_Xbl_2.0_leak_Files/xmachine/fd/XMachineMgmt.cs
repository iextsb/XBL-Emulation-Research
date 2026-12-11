/*
 * Copyright (c) 2011 Microsoft Corporation
 *
 * Xbox Machine Front-Door (xmachine)
 *
 * XMachineMgmt.cs
 *
 * Implementation of XMGMT apis
 *
 */

using System;

using xonline.common.mgmt;
using xonline.common.service;

[assembly: FrontEndAppInitialization(typeof(xonline.server.xmachine.fd.XMachineMgmt), "Init")]

namespace xonline.server.xmachine.fd
{
    public class XMachineMgmt
    {
        private static void Init()
        {
            // Register XMGMT
            XomControl.ControlRequestEvent += new
                XomControl.ControlRequestEventHandler(
                    XMachineMgmt.OnControlRequest
                    );
        }

        public static void OnControlRequest(object sender, ControlRequestEventArgs args)
        {
            string cmd = args.Command.ToLower();
            switch (args.Command)
            {
            case "help":
                XomControlConnection.SendMessage(
                    "XMachine Server Help\r\n"+
                    "  <None Implemented>\r\n",
                    args.RequestId
                    );
                args.Handled = true;
                break;
            }
        }
    }
}
