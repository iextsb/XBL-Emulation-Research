using System;
using System.Collections.Generic;

using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    public class ReleaseEditor : EditorCommon
    {
        private static Random r = new Random();


        public string SMRevision;
        public string SOMRevision;
        public int FlashVersion;
        public List<ReleaseEditor.ReleaseApp> Apps = new List<ReleaseApp>();

        private static string RandomString(int size)
        {
            return ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(size);
        }
        public static ReleaseEditor CreateNew()
        {
            return CreateNew(1);
        }

        public static ReleaseEditor CreateNew(int numApps)
        {
            ReleaseEditor re = new ReleaseEditor();

            re.FlashVersion = r.Next(10000, 14000);
            re.SMRevision = RandomString(20);
            re.SOMRevision = RandomString(20);

            for (int i = 0; i < numApps; i++)
            {
                ReleaseApp ra = ReleaseApp.Random(re);
                re.Apps.Add(ra);

                ra.Insert();
            }

            return re;
        }

        public override bool Exists
        {
            // Determines whether a release 'exists' or not.  A release 'exists' if there is at least one application associated with the manifest revision
            // is in the table.  For a release to be in USE, there needs to be a beta group assigned to it.
            get
            {
                if (SMRevision == null || SOMRevision == null || FlashVersion == 0) return false;

                uint rows = UodbWS.ExecuteSQLSelectCount(String.Format("select NULL from t_release_apps " +
                                                   "where ((vc_manifest_revision='{0}' and b_online=0 OR " +
                                                          "vc_manifest_revision='{1}' and b_online=1)",
                                                          SMRevision,
                                                          SOMRevision));
                return (rows != 0);
            }
        }

        public void Assign(Guid groupGuid)
        {
            int bucket = UodbWS.GetHashBucket(groupGuid);
            string query = QueryGenerator.GenerateUpdateOrInsert("t_beta_group_releases",
                                                  new string[] { "uid_group_id", "vc_som_revision", "vc_sm_revision", "i_flash_version", "si_hash_bucket" },
                                                  new string[] { groupGuid.ToString(), SOMRevision, SMRevision, FlashVersion.ToString(), bucket.ToString() },
                                                  new string[] { "uid_group_id" });
            UodbWS.ExecuteSQLNonQuery(query, groupGuid);
        }

        public class ReleaseApp
        {
            public string AppName { get; set; }
            public string FriendlyName { get; set; }
            public bool Online = false;
            public string Version;
            public string ManifestRevision;
            public DateTime ChangeDateTime;

            public static ReleaseApp Random(ReleaseEditor re)
            {
                ReleaseApp ra = new ReleaseApp();
                ra.AppName = RandomString(15);
                ra.FriendlyName = RandomString(15);
                ra.Online = (r.Next(1) == 0);
                ra.Version = String.Format("{0}.{1}.{2}.{3}",
                                            2,
                                            0,
                                            r.Next(5000),
                                            0);
                ra.ManifestRevision = ra.Online ? re.SOMRevision : re.SMRevision;
                ra.ChangeDateTime = DateTime.Now;
                return ra;
            }

            internal void Insert()
            {
                string query = String.Format("insert into t_release_apps values ('{0}','{1}',{2},'{3}','{4}','{5}')",
                                             AppName,
                                             FriendlyName, 
                                             Online ? 1 : 0,
                                             Version,
                                             ManifestRevision,
                                             ChangeDateTime);
                UodbWS.ExecuteSQLNonQuery(query, null);
            }
        }
	}
}
