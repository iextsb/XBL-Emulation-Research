/******************************************************************************
  
  Copyright (c) 2003 Microsoft Corporation
  
  xdelay.cs
  
  Server side support for client throttling. Provides a common way for services
  to add the X-Delay http header to their responses.
  
  
******************************************************************************/ 

using System;
using System.Collections;
using System.Collections.Specialized;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web;
using System.Xml.XPath;

using xonline.common.config;
using xonline.common.mgmt;


namespace xonline.common.service 
{
    // XDelay
    // Provides a common way for server applications to support client 
    // throttling though the X-Delay header.
    [ComVisible(false)]
    public class XDelay
    {
        
        static XDelay()
        {
            XomControl.ControlRequestEvent += new XomControl.ControlRequestEventHandler(XDelay.OnControlRequest);
            Config.XdelaySettingsChange += new XdelaySettingsChangeEventHandler(XDelay.OnXdelaySettingsChange);
        }
        
        // AddDelayHeader
        // Add X-Delay header to the application's response. 
        //
        // Normally, this will automatically be called by XRLUtil.SetXRLResponse(), using
        // the current page name as the setting.
        //
        // Call this directly (*after*, or in leiu of, calling SetXRLResponse()) iif you 
        // want to set the delay to some custom setting.  
        //
        static public void AddDelayHeader(HttpResponse resp, uint uiTitleId, string reqType)
        {
            RequestParameters reqparam = null;
            bool usingDefaultParameters = false;
            
            if (_parameters == null)
            {
                lock(typeof(XDelay))
                {
                    if(_parameters == null)
                    {
                        LoadConfiguration();
                    }
                }
            }
            
            if (_parameters != null)        
            {        
                // Look for title specific configuration        
                reqparam = (RequestParameters) _parameters[new TitleIdRequestKey(uiTitleId, reqType)];        
                    
                if (reqparam == null)
                {        
                    // Try default configuration
                    reqparam = (RequestParameters) _parameters[new TitleIdRequestKey(0, reqType)];        
                    usingDefaultParameters = true;
                }        

                if(reqparam != null)
                {
                    if(reqparam.delay != 0)
                    {
                        if(!usingDefaultParameters ||     // Bug 34183 - don't use default delay on xbox 1
                           !SGInfo.IsXbox())
                        {
                            // Add Header        
                            resp.AppendHeader("X-Delay", reqparam.delay.ToString());       
                        }
                    }
                    
                    if(reqparam.sleep != 0 &&           // Bug 41972 - only sleep for xbox 1
                       SGInfo.IsXbox())
                    {
                        Thread.Sleep(reqparam.sleep);
                    }
                }
            }   
        }
        
        // LoadConfiguration
        // Loads or reloads configuration.
        static public void LoadConfiguration()
        {
            try
            {
                _parameters = LoadConfigurationFromNpdb();
            }
            catch(Exception e)
            {
                throw new ExceptionWithEventId(XEvent.Id.COMMON_CONFIG_276,
                    "Failed to process Xdelay settings", e);
            }
        }

        protected static Hashtable LoadConfigurationFromNpdb() 
        {
            SqlConnection sql       = null;
            SqlDataReader reader    = null;
            Hashtable parameters    = new Hashtable();
            StringCollection pages  = GetPageList();
            
            try
            {
                sql = new SqlConnection(Config.NpdbConnectionString);
                sql.Open();
    
                SqlCommand cmd = new SqlCommand("dbo.p_xdelay_get_settings", sql);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@vc_component", SqlDbType.NVarChar).Value = Config.ComponentName;
                reader = cmd.ExecuteReader();
                
                while(reader.Read())
                {
                    UInt32 titleId   = (UInt32) reader.GetInt32(0);
                    string request   = reader.GetString(1).ToLower();
                    
                    RequestParameters reqparam = new RequestParameters();
                    reqparam.delay = reader.GetInt32(2);
                    reqparam.sleep = reader.GetInt32(3);
                    
                    if (!pages.Contains(request))
                    {
                      Xom.NtEvent(XEvent.Id.COMMON_CONFIG_277, "Throttle setting " + request + " does not have a matching URL in web.config!");    
                    }    
                    
                    parameters[new TitleIdRequestKey(titleId, request)] = reqparam;
                }
                
                return parameters;
            }
            finally
            {
                if(reader != null)
                    reader.Close();
                    
                if(sql != null)
                    sql.Close();
            }
        }

        public static StringCollection GetPageList()
        {
            StringCollection pages = new StringCollection();
            XPathDocument doc = new XPathDocument(Path.GetDirectoryName( AppDomain.CurrentDomain.BaseDirectory ) + "\\web.config");
            
            XPathNavigator root = doc.CreateNavigator();
            XPathNodeIterator iter = root.Select("/configuration/system.webServer/handlers/add");
            
            while (iter.MoveNext())
            {
                pages.Add(Path.GetFileNameWithoutExtension(iter.Current.GetAttribute("path", "")).ToLower());
            }
            
            return pages;
            
        }
        
        static volatile protected Hashtable _parameters = null;
        // static public string _configFile = Path.GetDirectoryName( AppDomain.CurrentDomain.BaseDirectory ) + "\\throttling.ini";        

        
        // Common config will notify us when settings change in the database giving
        // us an opportunity to 
        public static void OnXdelaySettingsChange(object sender, EventArgs args)
        {
            LoadConfiguration();  
        }
        
        //
        // Control stuff
        //
    
        public static void OnControlRequest(object sender, ControlRequestEventArgs args)
        {
            try
            {
                switch (args.Command)
                {
                case "help":
                    XomControlConnection.SendMessage("Throttling help:\r\n" +
                                " ReloadThrottleConfig (rtc) -- Reloads the throttling config settings.\r\n" +
                                " SetXDelay HexTitleID RequestName DelayInMS -- Manually sets XDelay for titleID/request pair.\r\n" +
                                "   Operations should always modify throttling.ini and use ReloadThrottleConfig.\r\n" +
                                "   SetXDelay is for test team usage only.\r\n",
                                args.RequestId);
                    
                    args.Handled = true;
                    break;
                    
                case "reloadthrottleconfig":
                case "rtc":
                    XomControlConnection.SendMessage(ProcessReloadConfig(args), args.RequestId);
                    args.Handled = true;
                    break;

                case "setxdelay":
                    XomControlConnection.SendMessage(ManuallySetXDelay(args), args.RequestId);
                    args.Handled = true;
                    break;
                }
            }
            catch(Exception e)
            {
                XomControlConnection.SendMessage("Error: " + e.ToString() + "\r\n\r\n", args.RequestId);
            }
        }

        public static string ProcessReloadConfig(ControlRequestEventArgs args)
        {
            try
            {
                LoadConfiguration();
                return "Throttling configuration reloaded.";
            }
            catch (Exception e)
            {
                return "Error reloading configuration!\r\n" + e.ToString();
            }    
                
        }
        
        public static string ManuallySetXDelay(ControlRequestEventArgs args)
        {
            try
            {
                if ( args.CommandArgs.Length < 3 )
                {
                    throw new Exception("Usage: SetXDelay HexTitleID RequestName DelayInMS [SleepInMS]");
                }
                
                StringCollection pages = GetPageList();
                    
                uint uiTitleId = 0;
                    
                uiTitleId = Convert.ToUInt32(args.CommandArgs[0], 16);

                string requestName = args.CommandArgs[1].ToLower();
                if (!pages.Contains(requestName))
                {
                    throw new Exception(requestName + " is not a valid URL prefix");
                }    
                
                // find the RequestParameters object for the titleid, 
                // requestName key pair so we can update it. If there is no 
                // such object, create a new one.
                
                TitleIdRequestKey key      = new TitleIdRequestKey(uiTitleId, requestName);
                RequestParameters reqparam  = (RequestParameters) _parameters[key];
                if(reqparam == null)
                {
                    reqparam = new RequestParameters();
                    _parameters[key] = reqparam;
                }

                // update delay
                int iDelay = Convert.ToInt32(args.CommandArgs[2]);
                
                if(iDelay < 0 || iDelay > 20000)
                {
                    throw new Exception("Invalid delay: " + iDelay);
                }

                reqparam.delay = iDelay;

                // update sleep
                if(args.CommandArgs.Length >= 4)
                {
                    int sleep = Convert.ToInt32(args.CommandArgs[3]);

                    if(sleep < 0 || sleep > 20000)
                    {
                        throw new Exception("Invalid sleep: " + sleep);
                    }

                    reqparam.sleep = sleep;
                }
                
                return string.Format("Manually Set XDelay for titleID {0} request {1} to delay {2}, sleep {3}",
                                     uiTitleId.ToString("X"), requestName, reqparam.delay.ToString(), reqparam.sleep.ToString());
            }
            catch (Exception e)
            {
                args.hr = HResult.E_FAIL;
                return "Error Manually Setting XDelay: " + e.ToString();
            }
        }
    
        
        // TitleIdRequestKey
        // Hashtable key made of uiTitleId + requestType
        protected struct TitleIdRequestKey
        {
            public TitleIdRequestKey(uint uiTitleId, string requestType)
            {
                _uiTitleId = uiTitleId;
                _iRequestType = requestType.ToLower().GetHashCode();
            }
            
            public override int GetHashCode() 
            {
                return ((int)_uiTitleId) + ((int)_iRequestType);
            }
    
            public override bool Equals(object obj)
            {
                TitleIdRequestKey otherObj = (TitleIdRequestKey) obj;
                return (otherObj._uiTitleId == _uiTitleId) &&
                    (otherObj._iRequestType == _iRequestType);
            }
            
            public uint     _uiTitleId;
            public int      _iRequestType;
        }

        // RequestParameters
        // Parameters for the request
        protected class RequestParameters
        {
            public int delay = 0;       // delay in milliseconds. Only one request can be made every delay period. the client is required to wait/delay the next request if the required time hasn't passed by.
            public int sleep = 0;       // sleep in milliseconds. The server will sleep for this period of time before returning the response to the request to the client. this only applies to xbox 1 
        }
    }
}
