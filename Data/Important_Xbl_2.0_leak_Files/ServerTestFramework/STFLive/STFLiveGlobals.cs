using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Xml;
using System.Net;
using ServerTestFramework.LiveService;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.Runner;  // for StfXmlDoc
using Microsoft.Win32;
using xonline.common.config;
using xonline.common.sql.webstore;

namespace ServerTestFramework
{
    /// <summary>
    /// Provides various statics for the entire framework.
    /// </summary>
    public class STFLiveGlobal: InfiniteLifetimeMarshalByRefObject
    {
        static STFLiveGlobal()
        {
            Global.ForceConstruct(); //make sure STFLiveConfig which we depend on gets initialized first
            CoreGlobal.RegisterInitializationCallback(STFLiveInitialize);
            CoreGlobal.RegisterUninitializationCallback(STFLiveUninitialize);
        }

        //this exists only to force the static constructor to run
        public static void ForceConstruct()
        {
        }

        private static Dictionary<string, BulkUserSet> bulkUserSets=new Dictionary<string, BulkUserSet>();

        //
        public static StfXmlDoc Config
        {
            get { return CoreGlobal.Config; }
        }

        // Internal initialize after we have a valid xml document (Global.Config)
        private static void STFLiveInitialize()
        {
            //convert BulkUserSetBase to BulkUserSet that we store
            foreach (string key in Global.UserSetHash.Keys)
            {
                bulkUserSets[key]=new BulkUserSet((BulkUserSetBase)Global.UserSetHash[key]);
            }
        }

        private static void STFLiveUninitialize()
        {
            bulkUserSets.Clear();

            if (!ServerTestFramework.LiveService.FakeSG.GlobalFakeSG.IsFakeSGNull())
            {
                ServerTestFramework.LiveService.FakeSG.GlobalFakeSG.FakeSG.Shutdown();
                ServerTestFramework.LiveService.FakeSG.GlobalFakeSG.FakeSG = null;
            }
        }

        /// <summary>
        /// Returns the BulkUserSet, if specified in the XML file. Grabs either the
        /// userset with tag "" or the first user set, if "" is not found.
        /// </summary>
        /// <returns></returns>
        static public BulkUserSet GetUserSet()
        {
            // Return the first entry in the hash, regardless of the tag
            if (bulkUserSets == null || bulkUserSets.Count <= 0)
                throw new StfException("No BulkUserSet configured, please add a valid <bulkusers> tag to stf.xml");

            // First check for the tagless case
            if (bulkUserSets.ContainsKey(""))
                return bulkUserSets[""];

            // Otherwise let's pick something. This is the only way I know of to get a 
            // value, any value.  Which value you get depends on the hashtable layout, 
            // but at least you'll get something.
            foreach (string k in bulkUserSets.Keys)
            {
                return bulkUserSets[k];
            }

            // Nothing found. This is bad, should have been caught above.
            throw new StfException("GetUserSet: no value found in collection, this shouldn't have made it here");
        }

        /// <summary>
        /// Returns the BulkUserSet, if specified in the XML file, for the given tag. This is
        /// user-settable, in the XML file, and allows for distinct user sets. You may want
        /// to create some Xenon and Xbox users, or partition them manually, etc.
        /// </summary>
        /// <param name="tag"></param>
        /// <returns></returns>
        static public BulkUserSet GetUserSet(string tag)
        {
            string key = tag.ToLower();
            if (bulkUserSets == null)
                throw new StfException("No BulkUserSet configured, please add a <bulkusers> tag to stf.xml");
            if (!bulkUserSets.ContainsKey(key))
                throw new StfException("No BulkUserSet exists in the hash with the tag \"{0}\"", key);
            return bulkUserSets[key];
        }

    }
}
