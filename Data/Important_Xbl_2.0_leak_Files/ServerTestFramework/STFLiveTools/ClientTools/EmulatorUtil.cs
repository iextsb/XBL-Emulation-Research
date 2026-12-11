using System;
using System.IO;
using System.Text;
using System.Net;

namespace ServerTestFramework.STFTools
{
    /// <summary>
    /// Utility class for emulator.
    /// </summary>
    public class EmulatorUtil
    {
        public static bool IsEmulatorUp(string emulatorType)
        {            
            string url = null;
            if (String.IsNullOrEmpty(emulatorType))
            {
                return true;
            }
            string template = "http://"+ System.Net.Dns.GetHostName() +"/MusicNetEmulator/";
            switch (emulatorType.Trim().ToLower())
            {
                case "ppsaprofile":
                    url = template + "ppsaProfileEmulator.asmx";
                    break;
                case "ppsacredential":
                    url = template + "ppsaCredentialEmulator.asmx";                    
                    break;
                case "abch":
                    url = template + "abchEmulator.asmx";                    
                    break;
                case "aggregator":
                    url = template + "AggregatorEmulator.asmx";
                    break;
                case "bdk":
                    url = template + "BdkEmulator.asmx";
                    break;
                case "controller":
                    url = template + "Controller.asmx";
                    break;
                case "dmp":
                    url = template + "DMPEmulator.asmx";
                    break;
                case "multirating":
                    url = template + "MultiRatingEmulator.asmx";
                    break;
                case "musicnet":
                    url = template + "MusicNetEmulator.asmx";
                    break;
                case "nicknamelistener":
                    url = template + "NickNameListenerEmulator.asmx";
                    break;
                case "singlerating":
                    url = template + "SingleRatingEmulator.asmx";
                    break;
                case "ups":
                    url = template + "upsEmulator.asmx";
                    break;
                default:
                    break;
            }
            if (String.IsNullOrEmpty(url))
            {
                return true;
            }
            try
            {
                // Create a request to the passed URI.   
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Credentials = CredentialCache.DefaultNetworkCredentials;

                // Get the response object.   
                HttpWebResponse webResponse = (HttpWebResponse)req.GetResponse();
                
                return true;
            }
            catch (Exception e)
            {
                Global.RO.Error(String.Format("Check emulator {0} failed and threw exception {1}.", emulatorType, e.Message));
                return false;
            }  
        }
    }
}
