using System;
using System.Collections;
using System.Text;
using System.IO;
using System.Xml;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Auth
{

    /// <summary>
    /// Holds information about both SG and LSP sites
    /// </summary>
    public class SiteInfo
    {
        public string       serverName;         // either "sg" or "ts"
        public uint         siteId;
        public byte[]       siteKey;
        public IPEndPoint   siteIp;             // real ip of server
        public IPEndPoint   siteVip;            // ip of vip in front of server
        public int          authdataVersion;    // typically 3

        // For LSP only
        public byte[]       tsXnKid;            // 8 bytes
        public byte[]       tsXnKey;            // 16 bytes (not transmitted in keyex)
        public byte[]       tsKeyExchangeKey;   // Hmac-Sha1(xnkey, xnkid | xnkey)

        public string siteName
        {
            get { return "site" + siteId.ToString(); }
        }

        public bool IsLsp
        {
            get { return (serverName == "ts"); }
        }

        public bool IsSg
        {
            get { return (serverName == "sg"); }
        }

        public SiteInfo(string servername, uint siteid, byte[] sitekey, string sitevip, string siteip, int authdataversion, byte[] tsxnkid, byte[] tsxnkey)
        {
            serverName          = servername;
            siteId              = siteid;
            siteKey             = sitekey;
            authdataVersion     = authdataversion;
            tsXnKid             = tsxnkid;
            tsXnKey             = tsxnkey;

            Init(sitevip, siteip);  // no ip override
        }

        public SiteInfo (string servername, uint siteid, byte[] sitekey, IPEndPoint sitevip, IPEndPoint siteip, int authdataversion, byte[] tsxnkid, byte[] tsxnkey, byte[] tskek)
        {
            serverName = servername;
            siteId = siteid;
            siteKey = sitekey;
            siteVip = sitevip;
            siteIp = siteip;
            authdataVersion = authdataversion;
            tsXnKid = tsxnkid;
            tsXnKey = tsxnkey;
            tsKeyExchangeKey = tskek;
        }

        public SiteInfo(XmlNode node)
        {
            serverName          = GetStringAttr(node, "servername", false);
            siteId              = GetUintAttr(node, "siteid", false);
            siteKey             = GetByteArrayAttr(node, "sitekey", false);
            if (IsLsp)
            {
                // Old style?
                bool bOldLsp  = (null != GetStringAttr(node, "xnkid", true));
                if (bOldLsp)
                {
                    tsXnKid             = GetByteArrayAttr(node, "xnkid", false);
                    tsXnKey             = GetByteArrayAttr(node, "xnkey", false);
                }
            }
            authdataVersion     = GetIntAttr(node, "authdataversion", true);
            string sitevip      = GetStringAttr(node, "vip", true);
            string siteip       = GetStringAttr(node, "ip", true);
            Init(sitevip, siteip);
        }

        /// <summary>
        /// Finish doing common constructor things, cleaning up defaults, etc
        /// </summary>
        /// <param name="sitevip">VIP address for site; optional for SG, required for LSP</param>
        /// <param name="siteip">IP address for site; optional for SG, optional for LSP</param>
        private void Init(string sitevip, string siteip)
        {
            if (authdataVersion == 0)
                authdataVersion = 3;

            // The VIP what we will base the Xnkid off of.
            if (sitevip != null)
            {
                IpAddr ipaddr = new IpAddr(sitevip);
                siteVip = ipaddr.GetIPEndPoint();
                siteVip.Port = 3074;
            }
            else if (IsSg)
            {
                // Use either NPDB or a local override for the SG IP address
                siteVip = Global.XEnv.GetVirtualInterface(VirtualInterface.sgsvc);
            }
            else if (IsLsp)
            {
                throw new Exception("Must specify a site VIP address for an LSP site");
            }
            
            // The site IP is what we will connect to. By default, it is the VIP, but 
            // can be overridden.
            if (siteip != null)
            {
                IpAddr ipaddr = new IpAddr(siteip);
                siteIp = ipaddr.GetIPEndPoint();
                siteIp.Port = 3074;
            }
            else
            {
                siteIp = siteVip;
            }


            // If LSP, we need to build some keys so we don't have to talk to the datacenter
            // to retrieve them.  Must use the advertised IP address, which would be the VIP
            // address in the UDP load-balancing scenario.
            if (IsLsp)
            {
                // For the new SG in back-compat mode, we need to generate the xnkid and 
                // xnkeys.  We can do this based on the IP address.
                if (tsXnKid == null || tsXnKey == null)
                {
                    BuildTSKey(siteKey, siteVip.Address.GetAddressBytes(), out tsXnKid, out tsXnKey);
                }

                // For the old SG, we have to grab the keys from the querydb. They can be 
                // provided in the XML config file. 
                
                // For both TS-style SGs, we need to generate the key exchange key, which 
                // is:
                // Hmac-Sha1(xnkey, xnkid | xnkey)
                BuildKeyExchangeKey(tsXnKid, tsXnKey, out tsKeyExchangeKey);
            }
        }

        /// <summary>
        /// Outputs an 8 byte TS session key, the same one that is advertised by the LSPSG
        /// to query.  
        /// </summary>
        /// <param name="siteKey">16 byte key site key of LSP server</param>
        /// <param name="ipBytes">IP address of LSP server</param>
        /// <returns>8 byte TS session key</returns>
        public static void BuildTSKey(byte[] siteKey, byte[] ipBytes, 
            out byte[] xnkid, out byte[] xnkey)
        {
            byte[] salt_xnkid = new byte[] {(byte)'X',(byte)'K',(byte)'I',(byte)'D'};
            byte[] salt_xnkey = new byte[] {(byte)'X',(byte)'K',(byte)'E',(byte)'Y'};

            byte[] hash = new byte[20];

            // generate xnkid

            AuthClientBase.XcHmac4(
                siteKey,     siteKey.Length,
                salt_xnkid,  salt_xnkid.Length,
                ipBytes,     ipBytes.Length,
                null,        0,
                null,        0,
                hash,        hash.Length);
            
            xnkid = new byte[8];
            Array.Copy(hash, xnkid, xnkid.Length);
            xnkid[0] = 0xE0; // XNET_XNKID_ONLINE_TITLESERVER
            
            // generate xnkey
            
            AuthClientBase.XcHmac4(
                siteKey,     siteKey.Length,
                salt_xnkey,  salt_xnkey.Length,
                ipBytes,     ipBytes.Length,
                null,        0,
                null,        0,
                hash,        hash.Length);

            xnkey = new byte[16];
            Array.Copy(hash, xnkey, xnkey.Length);
        }

        public static void BuildKeyExchangeKey(byte[] xnkid, byte[] xnkey, out byte[] keyExchangeKey)
        {
            // the XNKID and the XNKEY is what we send up the wire, but what 
            // it's really used in the key-exchange is Hmac-Sha1(xnkey, xnkid | 
            // xnkey)

            byte[] hash = new byte[20];

            AuthClientBase.XcHmac4(
                xnkey,       xnkey.Length,
                xnkid,       xnkid.Length,
                xnkey,       xnkey.Length,
                null,        0,
                null,        0,
                hash,        hash.Length);

            keyExchangeKey = new byte[16];
            Array.Copy(hash, keyExchangeKey, keyExchangeKey.Length);
        }

        public override string ToString()
        {
            string s = String.Format("SiteInfo[{0}]: site={1} (0x{2:X8}), ip={3}, vip={4}, authdataver={5}, sitekey={6}",
                serverName,
                siteId,
                siteId,
                siteIp.ToString(),
                siteVip.ToString(),
                authdataVersion,
                Hexer.tohex(siteKey));
            if (IsLsp)
            {
                s += String.Format(", xnkid={0}, keyexchangekey={1}", 
                    (tsXnKid != null ? Hexer.tohex(tsXnKid) : ""),
                    (tsKeyExchangeKey != null ? Hexer.tohex(tsKeyExchangeKey) : ""));
            }
            return s;
        }

        public SiteInfo CloneDeep()
        {
            SiteInfo s = new SiteInfo(
                serverName, 
                siteId, 
                siteKey == null ? null : (byte[])siteKey.Clone(), 
                siteVip == null ? null : new IPEndPoint(siteVip.Address, siteVip.Port),
                siteIp == null ? null : new IPEndPoint(siteIp.Address, siteIp.Port), 
                authdataVersion,
                tsXnKid == null ? null : (byte[])tsXnKid.Clone(),
                tsXnKey == null ? null : (byte[])tsXnKey.Clone(),
                tsKeyExchangeKey == null ? null : (byte[])tsKeyExchangeKey.Clone());
            return s;
        }

        #region XML parsing aids....

        private static string GetStringAttr(XmlNode n, string attr, bool bOptional)
        {
            XmlAttribute a = n.Attributes[attr];
            if (a == null || a.Value == null)
            {
                if (!bOptional)
                    throw new Exception(String.Format("Need to specify a <siteinfo {0}=...> attribute in <settingsgroup name=\"Auth\"> section in your XML file", attr));
                else
                    return null;
            }
            return a.Value;
        }

        private static int GetIntAttr(XmlNode n, string attr, bool bOptional)
        {
            string a = GetStringAttr(n, attr, bOptional);
            if (a == null)
            {
                return 0;
            }

            // Default number style is base 10 integer
            System.Globalization.NumberStyles numberStyle = System.Globalization.NumberStyles.Integer;

            // is this a hex number?
            if (a.ToLower().IndexOf("0x") >= 0)
            {
                // Strip trailing "0x"
                a = a.Substring(2);
                numberStyle = System.Globalization.NumberStyles.HexNumber;
            }
            else if (a.ToLower().IndexOfAny(new char[] {'a', 'b', 'c', 'd', 'e', 'f'}) > 0)
            {
                numberStyle = System.Globalization.NumberStyles.HexNumber;
            }
            return int.Parse(a, numberStyle);
        }

        private static uint GetUintAttr(XmlNode n, string attr, bool bOptional)
        {
            string a = GetStringAttr(n, attr, bOptional);
            if (a == null)
            {
                return 0;
            }
            // Default number style is base 10 integer
            System.Globalization.NumberStyles numberStyle = System.Globalization.NumberStyles.Integer;

            // is this a hex number?
            if (a.ToLower().IndexOf("0x") >= 0)
            {
                // Strip trailing "0x"
                a = a.Substring(2);
                numberStyle = System.Globalization.NumberStyles.HexNumber;
            }
            else if (a.ToLower().IndexOfAny(new char[] {'a', 'b', 'c', 'd', 'e', 'f'}) > 0)
            {
                numberStyle = System.Globalization.NumberStyles.HexNumber;
            }
            return uint.Parse(a, numberStyle);        
        }

        private static byte[] GetByteArrayAttr(XmlNode n, string attr, bool bOptional)
        {
            string a = GetStringAttr(n, attr, bOptional);
            if (a == null)
            {
                return null;
            }
            return Hexer.unhex(a);
        }

        #endregion


    }

    public class SiteInfoManager
    {
        private static ArrayList LspSites = null;
        private static ArrayList SgSites = null;

        public static SiteInfo GetDefaultLspSite()
        {
            Check();
            if (LspSites.Count == 0)
            {
                throw new Exception("No LSP sites are defined");
            }
            
            // Just return the first one for now
            return (SiteInfo)LspSites[0];
        }

        public static SiteInfo GetDefaultSgSite()
        {
            Check();
            if (SgSites.Count == 0)
            {
                throw new Exception("No SG sites are defined");
            }
            
            // Just return the first one for now
            return (SiteInfo)SgSites[0];
        }

        public static SiteInfo GetLspSite(uint siteId)
        {
            Check();
            if (LspSites.Count == 0)
            {
                throw new Exception("No LSP sites are defined");
            }
            
            foreach (object o in LspSites)
            {
                SiteInfo site = (SiteInfo)o;
                if (site.siteId == siteId)
                {
                    return site;
                }
            }
            return null;
        }

        public static SiteInfo GetSgSite(uint siteId)
        {
            Check();
            if (SgSites.Count == 0)
            {
                throw new Exception("No SG sites are defined");
            }
            
            foreach (object o in SgSites)
            {
                SiteInfo site = (SiteInfo)o;
                if (site.siteId == siteId)
                {
                    return site;
                }
            }
            return null;
        }

        private static object initLocker=new object(); //used to prevent several threads from trying to call init at the same time
        private static string initEnv=null; //env we were inited for
        
        public static void Initialize()
        {
            lock(initLocker)
            {
                //if it was already done by another thread, stop
                if ((LspSites != null && SgSites != null))
                {
                    return;
                }

                initEnv=Global.CurrentEnvironment.Environment;
            
                // Force it to re-initialize
                SgSites = new ArrayList();
                LspSites = new ArrayList();

                XmlElement el = Global.GetEnvironmentSettingsGroup();
                if (el == null)
                {
                    Global.RO.Warn("[SiteInfo] No <settingsgroup environment=\"" + initEnv + "\"> section found in your XML file, trying Auth");
                    el = Global.GetSettingsGroup("Auth");
                    if (el == null)
                    {
                        Global.RO.Warn("[SiteInfo] No <settingsgroup name=\"Auth\" found in your XML file");
                        AddDefaultSgSite();
                        return;
                    }
                }
                XmlNodeList nodes = el.SelectNodes("siteinfo");
                if (nodes == null || nodes.Count == 0)
                {
                    Global.RO.Debug("[SiteInfo] No <siteinfo> section found in your XML file, LSP probably won't work now");
                    AddDefaultSgSite();
                    return;
                }

                foreach (XmlNode node in nodes)
                {
                    SiteInfo site = new SiteInfo(node);
                    if (site.IsLsp)
                        LspSites.Add(site);
                    else
                        SgSites.Add(site);
                    Global.RO.Debug("[SiteInfo] Added {0}", site.ToString());
                }

                // SG site1 is common enough that we should add it by default IF no other SG site
                // has been configured.
                if (SgSites.Count == 0)
                {
                    AddDefaultSgSite();
                }
            }
        }

        /// <summary>
        /// Lazy initialization, will do it upon first request
        /// </summary>
        private static void Check()
        {
            lock(initLocker)
            {
                if (initEnv!=Global.CurrentEnvironment.Environment)
                {
                    LspSites=null;
                    SgSites=null;
                }

                if (LspSites == null || SgSites == null)
                {
                    Initialize();
                }
            }
        }

        /// <summary>
        /// Add essential basic info about SG site1.. for the lazy..
        /// </summary>
        private static void AddDefaultSgSite()
        {
            byte []site1SgKey=ServiceKeys.GetServiceKey(ServiceKeys.Key_SG, "sg", "site1");
            SiteInfo site = new SiteInfo("sg", 1, site1SgKey, (string)null, (string)null, 4, null, null);
            SgSites.Add(site);
        }

        public static new string ToString()
        {
            StringBuilder sb = new StringBuilder(2000);
            foreach (object o in SgSites)
            {
                sb.Append((o as SiteInfo).ToString());
            }
            foreach (object o in LspSites)
            {
                sb.Append((o as SiteInfo).ToString());
            }
            return sb.ToString();            
        }
    
    }

}
