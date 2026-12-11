using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

using xonline.common.config;
using xonline.common.service;
using xonline.common.mgmt;

namespace xonline.xuser.service
{
    public class Management
    {
        public static void Init()
        {
            Config.Assembly = Assembly.GetExecutingAssembly();
            XomLoggingControl.Init();

            XomControl.ControlRequestEvent += new XomControl.ControlRequestEventHandler(OnXomControlRequest);
        }

        /// <summary>
        /// Event handler for the Xmgmt control request event
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public static void OnXomControlRequest(object sender, ControlRequestEventArgs args)
        {
            try
            {
                switch (args.Command)
                {
                    case "help":
                        XomControlConnection.SendMessage(Config.Assembly.GetName().Name + " help:\r\n" +
                                                          "    echo [value] -- Echos the value.\r\n" +
                                                          "\r\n",
                                                        args.RequestId);

                        args.Handled = true;
                        break;

                    case "echo":
                        string val = args.CommandArgs[0];
                        XomControlConnection.SendMessage("Echo:" + val, args.RequestId);
                        args.Handled = true;
                        break;
                }
            }
            catch (Exception e)
            {
                HResult hr = XRLException.ToHResult(e, HResult.E_FAIL);
                XomControlConnection.SendMessage(string.Format("Error: {0}, hr = {1}\r\n\r\n", e.ToString(), hr), args.RequestId);

                Logging.Log(e);
            }
        }
    }
}
