using System;
using System.Net;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using System.Globalization;
using ServerTestFramework;
using ServerTestFramework.LiveService.FakeSG;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace ServerTestFramework.LiveService.LiveInfo
{
    /// <summary>
    /// This class is for getting live config data from the live registry.
    /// </summary>
    public class XRLGetLiveConfig: XRLPayload<GetLiveConfigRequest, GetLiveConfigResponse>
    {
        /// <summary>
        /// default constructor for XRLGetLiveConfig
        /// normally will be used for negative test cases
        /// </summary>
        public XRLGetLiveConfig(string Configname)
        {
            SetConfigName(Configname);

            Slot.machinePuid=0;
            Slot.ClearServices();
            Slot.AddService(XOService.Liveinfo);
        }

        public XRLGetLiveConfig(): this("default")
        {
        }

        public void SetConfigName(string name)
        {
            Request.configname=name;
            Request.confignameLen=(ushort)name.Length;
        }

        public void SetBetaGroupFlag(bool value)
        {
            if (value)
            {
                Slot.authDataFlags|=CSGInfo.AUTHDATA_FLAGS_ISBETAMACHINE;
            }
            else
            {
                Slot.authDataFlags&=~CSGInfo.AUTHDATA_FLAGS_ISBETAMACHINE;
            }
        }

        public void SetClientVersion(ushort major, ushort minor, ushort build, ushort qfe)
        {
            Slot.wMajorVersion=major;
            Slot.wMinorVersion=minor;
            Slot.wBuildNumber=build;
            Slot.wQFENumber=qfe;
        }

        public override bool Execute()
        {
            System.Net.IPEndPoint ep=Global.XEnv.GetVirtualInterface(xonline.common.config.Interface.liveinfo);
            if (Execute(ep))
            {
                xonline.common.protocol.BlockDeserializer deserializer=new xonline.common.protocol.BlockDeserializer(Response.configBlocks);
                byte []blob=deserializer.Deserialize();
                Response.config=System.Text.UTF8Encoding.UTF8.GetString(blob);
                return true;
            }

            return false;
        }

        public System.Collections.Generic.Dictionary<string, string> ParseResponseSettings ()
        {
            return ParseResponseSettings(true);
        }

        //parses the response into a dictionary of strings representing the settings
        public System.Collections.Generic.Dictionary<string, string> ParseResponseSettings (bool toLowerNames)
        {
            xonline.common.protocol.BlockDeserializer deserializer=new xonline.common.protocol.BlockDeserializer(Response.configBlocks);
            byte []deserializedBytes=deserializer.Deserialize();
            string liveinfoResponse=System.Text.UTF8Encoding.UTF8.GetString(deserializedBytes);

            return ParseResponseString(liveinfoResponse, toLowerNames);
        }

        public static System.Collections.Generic.Dictionary<string, string> ParseResponseString (string responseString)
        {
            return ParseResponseString(responseString, true);
        }

        //parses a string taken from a liveinfo response into a dictionary of strings
        public static System.Collections.Generic.Dictionary<string, string> ParseResponseString(string responseString, bool toLowerNames)
        {
            System.Collections.Generic.Dictionary<string, string> settings = new System.Collections.Generic.Dictionary<string, string>();
            System.Collections.Generic.Dictionary<string, string> settingsCased = new System.Collections.Generic.Dictionary<string, string>();
            string splitMe = responseString;
            int startIndex = 0;

            while(splitMe.IndexOfAny(new char[] { ';' }, startIndex) != -1)
            {
                int toSplit = splitMe.IndexOfAny(new char[] { ';' }, startIndex);


                if((splitMe[toSplit -1]) != '^')
                {
                    string settingString = splitMe.Substring(0, toSplit+1);

                    settingString = EscapeReplacementReverse(settingString);

                    //
                    // Split apart the setting and value
                    // then remove the semi that is supposed to seperate settings.
                    string setting = settingString.Substring(0, settingString.IndexOfAny(new char[] {'='}));
                    string value = settingString.Substring(settingString.IndexOfAny(new char[] {'='}) + 1);
                    value = value.Remove(value.Length - 1);

                    //
                    // Only insert if the setting doesn't already exist
                    // We don't want to write over the build specific
                    // values.
                    //
                    if(!settings.ContainsKey(setting.ToLower()))
                    {
                        settings.Add(setting.ToLower(), value);
                        settingsCased.Add(setting, value);
                    }

                    splitMe = splitMe.Remove(0, toSplit+1);
                    startIndex = 0;
                }
                else
                {
                    startIndex = toSplit+1;
                }
            }

            return (toLowerNames ? settings : settingsCased);
        }

        private static string EscapeReplacementReverse(string _setting)
        {
            _setting = _setting.Replace("^=", "=");
            _setting = _setting.Replace("^;", ";");
            _setting = _setting.Replace("^^", "^");

            return _setting;
        }
    }
}
