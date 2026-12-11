using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Xml;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

using xonline.common.config;

namespace ServerTestFramework.LiveService.Auth
{
    /// <summary>
    /// Aids in managing challenge/response and filter files on the SG server -- 
    /// configuring, enumerating, enabling, etc.
    /// </summary>
    public class ChallengeManager
    {
        #region Statics

        /// <summary>Report object for use by ChallengeManager.</summary>
        private static Report ro = new Report("ChallengeManager");

        #region Preconfigured Scripts

        /// <summary>Container for preconfigured scripts.</summary>
        private static Dictionary<string, LuaScript> _PreconfiguredLuaScripts = null;

        /// <summary>Preconfigured Lua scripts.</summary>
        public static Dictionary<string, LuaScript> PreconfiguredLuaScripts
        {
            get
            {
                if (_PreconfiguredLuaScripts == null)
                {
                    LoadPreconfiguredLuaScripts(Global.Config);
                }
                return _PreconfiguredLuaScripts;
            }
        }

        /// <summary>
        /// Loads Lua scripts from an Xml document.
        /// </summary>
        /// <param name="config">The Xml document to load scripts from.</param>
        public static void LoadPreconfiguredLuaScripts (XmlDocument config)
        {
            // Only select these nodes:
            // <sgscripts><sgscript type="lua">
            XmlNodeList scriptNodes = config.SelectNodes("//sgscripts/sgscript[@type='lua']");
            if (scriptNodes == null)
                return;

            Dictionary<string, LuaScript> scripts = new Dictionary<string, LuaScript>(scriptNodes.Count);

            foreach (XmlNode scriptNode in scriptNodes)
            {
                string name = null;
                string script = null;
                byte[] blob = null;

                // Atrributes first
                name = scriptNode.Attributes["name"].Value;
                if (name == null || name == "")
                {
                    ro.Warn("The 'name' attribute in {0} cannot be null", scriptNode.ToString());
                    continue;
                }

                XmlAttribute filename_attr = scriptNode.Attributes["external"];
                if (filename_attr != null)
                {
                    string filename = filename_attr.Value;

                    if (filename == null || filename == string.Empty)
                    {
                        ro.Warn("The 'external' attribute cannot be empty:\n" + scriptNode.ToString());
                        continue;
                    }
                    else
                    {
                        // find the file, look in these places
                        string[] paths = new string[] { "{0}", "{0}.lua", "suites\\{0}", "suites\\{0}.lua" };

                        foreach (string format in paths)
                        {
                            string temp = string.Format(format, filename);
                            if (File.Exists(temp))
                            {
                                filename = temp;
                                break;
                            }
                        }

                        if (!File.Exists(filename))
                        {
                            ro.Warn("Could not find external file referenced:\n" + scriptNode.ToString());
                            continue;
                        }

                        // load the file and its .bin (if it exists)
                        script = File.ReadAllText(filename);

                        filename += ".bin";

                        if (File.Exists(filename))
                        {
                            blob = File.ReadAllBytes(filename);
                        }
                    }
                }

                // Loop through children
                foreach (XmlNode childNode in scriptNode.ChildNodes)
                {
                    if (childNode.Name.ToLower() == "script")
                    {
                        script = childNode.InnerText;
                    }
                    else if (childNode.Name.ToLower() == "blob")
                    {
                        string temp_blob = childNode.InnerText;
                        // Trim whitespace
                        temp_blob = temp_blob.Replace(" ", "");
                        temp_blob = temp_blob.Replace("\n", "");
                        temp_blob = temp_blob.Replace("\r", "");

                        blob = Hexer.unhex(temp_blob);
                    }
                    else
                    {
                        ro.Warn("Unknown node {0} found in {1} node", childNode.ToString(), scriptNode.ToString());
                    }
                }

                // Insert into dictionary
                scripts[name] = new LuaScript() { Name = name, Script = script, Blob = blob };
                ro.Debug("Added \"{0}\" to pre-configured LUA scripts", name);

            }

            _PreconfiguredLuaScripts = scripts;
        }

        #endregion

        #endregion

        #region Script Management

        /// <summary>Our scripts.</summary>
        private Dictionary<LuaScript, LuaScriptAuthdata> _Scripts = new Dictionary<LuaScript, LuaScriptAuthdata>();

        /// <summary>
        /// Adds a script to our collection and the database.
        /// </summary>
        /// <param name="luaScript">The script to add.</param>
        public void AddScript (LuaScript luaScript)
        {
            AddScript(luaScript, true);
        }

        /// <summary>
        /// Adds a script to our collection and the database.
        /// </summary>
        /// <param name="luaScript">The script to add.</param>
        /// <param name="reload">If true, reloads the SG(s).</param>
        public void AddScript (LuaScript luaScript, bool reload)
        {
            // check for already here
            lock (_Scripts)
            {
                if (_Scripts.ContainsKey(luaScript))
                {
                    return;
                }
            }

            LuaScriptAuthdata lsa = new LuaScriptAuthdata(AuthdataTarget, luaScript);

            lock (_Scripts)
            {
                _Scripts.Add(luaScript, lsa);
            }

            lsa.ModifiedScript.PropScript(reload);
        }

        /// <summary>
        /// Removes a script from our collection and the database.
        /// </summary>
        /// <param name="luaScript">The script to remove.</param>
        public void RemoveScript (LuaScript luaScript)
        {
            RemoveScript(luaScript, true);
        }

        /// <summary>
        /// Removes a script from our collection and the database.
        /// </summary>
        /// <param name="luaScript">The script to remove.</param>
        /// <param name="reload">If true, reloads the SG(s).</param>
        public void RemoveScript (LuaScript luaScript, bool reload)
        {
            LuaScriptAuthdata lsa = null;

            lock (_Scripts)
            {
                if (!_Scripts.TryGetValue(luaScript, out lsa))
                {
                    return;
                }
            }

            lsa.ModifiedScript.RemoveScript(reload);

            lock (_Scripts)
            {
                _Scripts.Remove(luaScript);
            }
        }

        /// <summary>
        /// Removes a script from our collection and the database.
        /// </summary>
        /// <param name="scriptName">The script to remove.</param>
        public void RemoveScript (string scriptName)
        {
            RemoveScript(scriptName, true);
        }

        /// <summary>
        /// Removes a script from our collection and the database.
        /// </summary>
        /// <param name="scriptName">The script to remove.</param>
        /// <param name="reload">If true, reloads the SG(s).</param>
        public void RemoveScript (string scriptName, bool reload)
        {
            RemoveScript(_Scripts.First(s => s.Key.Name == scriptName).Key, reload);
        }

        /// <summary>
        /// Removes all scripts from our collection and the database.
        /// </summary>
        public void RemoveAllScripts ()
        {
            RemoveAllScripts(true);
        }

        /// <summary>
        /// Removes all scripts from our collection and the database.
        /// </summary>
        /// <param name="reload">If true, reloads the SG(s).</param>
        public void RemoveAllScripts (bool reload)
        {
            lock (_Scripts)
            {
                foreach (var kvp in _Scripts)
                {
                    kvp.Value.ModifiedScript.RemoveScript(false);
                }
                _Scripts.Clear();
            }

            if (reload)
            {
                SgServerInfo.ReloadChallenges();
            }
        }

        #endregion

        #region Authdata Targeting

        /// <summary>
        /// Types of authdata targeting.
        /// </summary>
        public enum AuthdataTargetType
        {
            Version,
            Title,
        }

        /// <summary>The type of targeting this manager uses.</summary>
        public AuthdataTargetType AuthdataTarget { get; set; }

        /// <summary>
        /// The authdata associated with a Lua script.
        /// </summary>
        private class LuaScriptAuthdata
        {
            /// <summary>Static for value used to uniquely identify the script.</summary>
            private static int AuthdataIdentiferIndex = 0;

            /// <summary>This value will be replaced in scripts with the challenge id.</summary>
            private const string ChallengeDeclareMacro = "--{ChallengeManager.ChallengeDeclare}";

            /// <summary>This value will be replaced in scripts with the default binary blob.</summary>
            private const string DefaultBinaryMacro = "--{ChallengeManager.DefaultBinary}";

            /// <summary>This value will be replaced in scripts with the target filter.</summary>
            private const string AuthdataTargetMacro = "--{ChallengeManager.AuthdataTarget}";

            #region Lua Code for Macro Replacements

            private const string ChallengeDeclareReplace = @"
ChallengeDeclare({0}, '{1}', {2}, {3}, {4})
";
            private const string DefaultBinaryReplace = @"
__Binary = Buffer.new('109B4C547A611BD257BAe9C7D94D2DF1803AEE2CABBB1B8D9277F54389FD8FA927Dc227E1585A2D4DF506C0911DEAFC2C705BFACD88F032CBBBD9CE1A905C319BBAC270AF2877F42A7B66B152EA9B4C195837B5D0F2AC53F28F2B7E6237A252A9516FD5591F0042C5C22221311301D4E742288981AC737CA2F91E2676E116A08C5D76BA7C17421512D7D8F88B8DFAE4889273B87A46F5818D710C4996D7BB381C14F44CA9A0EF13B4027B6AA6844FA02579C715005C1F78C747D04FDCF6A097D10B9AC3801C11A6E72795E967CA4E0ED6C0DAFAC196CEB4F50F1FDB246303A61C94CAECF87F8B83DB008785D62A3FE9600010110000100030000200000800070')
";

            private const string AuthdataTargetForVersion = @"
if Spi.GetClientMajor() ~= 0x5347 or Spi.GetClientMinor() ~= 0x434D or Spi.GetClientBuild() ~= {0} or Spi.GetClientQfe() ~= {1} then
   return
end";

            private const string AuthdataTargetForTitle = @"
if Spi.GetTitleId() ~= 0x5347434D or Spi.GetTitleVersion() ~= 0x{0:X4}{1:X4} then
   return
end";

            #endregion

            public LuaScriptAuthdata (AuthdataTargetType targetType, LuaScript baseScript)
            {
                TargetType = targetType;
                AuthdataIdentifier = System.Threading.Interlocked.Increment(ref AuthdataIdentiferIndex);

                if (baseScript.Script.Contains(ChallengeDeclareMacro) ||
                    baseScript.Script.Contains(DefaultBinaryMacro) || 
                    baseScript.Script.Contains(AuthdataTargetMacro))
                {
                    ModifiedScript = new LuaScript(baseScript);

                    // modify name
                    ModifiedScript.Name += AuthdataIdentifier.ToString();

                    // modify script for challenge declaration
                    ModifiedScript.Script = ModifiedScript.Script.Replace(ChallengeDeclareMacro, 
                        "--{ChallengeManager.ChallengeDeclare Expanded}" +
                        string.Format(ChallengeDeclareReplace, 
                        0x53470000 | (AuthdataIdentifier & 0xFFFF), ModifiedScript.Name.Replace('\'', '_'),
                        ModifiedScript.IsSync.ToString().ToLower(), ModifiedScript.IsPc.ToString().ToLower(),
                        ModifiedScript.IsDevkit.ToString().ToLower()));

                    // modify script for default binary blob
                    ModifiedScript.Script = ModifiedScript.Script.Replace(DefaultBinaryMacro,
                        "--{ChallengeManager.DefaultBinary Expanded}" + DefaultBinaryReplace);
                    
                    // modify script for targetting
                    string format = null;

                    switch (targetType)
                    {
                        case AuthdataTargetType.Version:
                            format = AuthdataTargetForVersion;
                            break;

                        case AuthdataTargetType.Title:
                            format = null;
                            break;
                    }

                    ModifiedScript.Script = ModifiedScript.Script.Replace(AuthdataTargetMacro, 
                        "--{ChallengeManager.AuthdataTarget Expanded}" +
                        string.Format(format, (AuthdataIdentifier >> 16) & 0xFFFF, AuthdataIdentifier & 0xFFFF));
                }
                else
                {
                    ModifiedScript = baseScript;
                }
            }

            public AuthdataTargetType TargetType;
            public int AuthdataIdentifier;
            public LuaScript ModifiedScript;
        }

        /// <summary>
        /// Sets the given authdata so that the given script will target it.
        /// </summary>
        /// <param name="luaScript">The script to target.</param>
        /// <param name="authdata">The authdata to modify.</param>
        public void SetAuthdataForScript (LuaScript luaScript, Authdata_Base authdata)
        {
            // find the entry for the given script
            LuaScriptAuthdata lsa = null;

            lock (_Scripts)
            {
                if (!_Scripts.TryGetValue(luaScript, out lsa))
                {
                    return;
                }
            }

            // set the authdata accordingly
            switch (lsa.TargetType)
            {
                case AuthdataTargetType.Version:
                    authdata.MajorVersion = 0x5347;
                    authdata.MinorVersion = 0x434D;
                    authdata.BuildNumber = (ushort)((lsa.AuthdataIdentifier >> 16) & 0xFFFF);
                    authdata.QFENumber = (ushort)(lsa.AuthdataIdentifier & 0xFFFF);
                    break;

                case AuthdataTargetType.Title:
                    authdata.TitleId = 0x5347434D;
                    authdata.TitleVersion = (uint)lsa.AuthdataIdentifier;
                    break;
            }
        }

        /// <summary>
        /// Gets the challenge id that a script was propped with.
        /// </summary>
        /// <param name="luaScript">The script to get the challenge id of.</param>
        /// <returns>The challenge id of the script.</returns>
        public uint GetChallengeIdForScript (LuaScript luaScript)
        {
            // find the entry for the given script
            LuaScriptAuthdata lsa = null;

            lock (_Scripts)
            {
                if (!_Scripts.TryGetValue(luaScript, out lsa))
                {
                    return 0;
                }
            }

            return (uint)(0x53470000 | (lsa.AuthdataIdentifier & 0xFFFF));
        }

        #endregion
    }

    /// <summary>
    /// A lua script that can be put into t_sg_scripts.
    /// </summary>
    public class LuaScript
    {
        /// <summary>Name of the script (vc_script_name).</summary>
        public string Name { get; set; }

        /// <summary>If true, is enabled; if false its not (ti_enabled).</summary>
        public bool Enabled { get; set; }

        /// <summary>The script body (txt_script).</summary>
        public string Script { get; set; }

        /// <summary>The binary blob (im_blob).</summary>
        public byte[] Blob { get; set; }

        /// <summary>Sets the __KickEnabled field in the challenge/controller's Lua global table (ti_chal_kick_enabled).</summary>
        public bool KickEnabled { get; set; }

        /// <summary>Sets the __TimeoutEnabled field in the challenge/controller's Lua global table (ti_chal_timeout_enabled).</summary>
        public bool TimeoutEnabled { get; set; }

        /// <summary>Used to replace the ChallengeDeclare macro.</summary>
        public bool IsSync { get; set; }

        /// <summary>Used to replace the ChallengeDeclare macro.</summary>
        public bool IsPc { get; set; }

        /// <summary>Used to replace the ChallengeDeclare macro.</summary>
        public bool IsDevkit { get; set; }

        /// <summary>
        /// Basic constructor.
        /// </summary>
        public LuaScript ()
        {
            Enabled = true;
        }

        /// <summary>
        /// Copy constructor.
        /// </summary>
        /// <param name="script">The script to copy.</param>
        public LuaScript (LuaScript luaScript)
        {
            Name = luaScript.Name;
            Enabled = luaScript.Enabled;
            Script = luaScript.Script;
            Blob = (luaScript.Blob == null ? null : (byte[])luaScript.Blob.Clone());
            KickEnabled = luaScript.KickEnabled;
            TimeoutEnabled = luaScript.TimeoutEnabled;
            IsSync = luaScript.IsSync;
            IsPc = luaScript.IsPc;
            IsDevkit = luaScript.IsDevkit;
        }

        /// <summary>
        /// Props the Lua script to the database and conditionally reloads the SG.
        /// </summary>
        /// <param name="reload">If true, reload the SG; if false, don't.</param>
        public void PropScript (bool reload)
        {
            // Insert into t_sg_scripts in npdb
            using (NpdbUtility npdb = new NpdbUtility())
            {
                npdb.ConnectToServer();
                npdb.PropSgScript(Name, Enabled, Script, Blob, KickEnabled, TimeoutEnabled);
            }

            // Force a reload of the config
            if (reload)
            {
                SgServerInfo.ReloadChallenges();
            }
        }

        /// <summary>
        /// Removes the Lua script from the database and conditionally reloads the SG.
        /// </summary>
        /// <param name="reload">If true, reload the SG; if false, don't.</param>
        public void RemoveScript (bool reload)
        {
            // Delete from t_sg_scripts in npdb
            using (NpdbUtility npdb = new NpdbUtility())
            {
                npdb.ConnectToServer();
                npdb.RemoveSgScript(Name);
            }

            // Force a reload of the config
            if (reload)
            {
                SgServerInfo.ReloadChallenges();
            }
        }
    }
}
