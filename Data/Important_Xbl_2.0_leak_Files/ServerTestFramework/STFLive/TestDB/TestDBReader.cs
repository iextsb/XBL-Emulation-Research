using System.Data.SqlClient;
using System.Collections.Generic;

using ServerTestFramework;

namespace ServerTestFramework.TestDB
{
    /// <summary> Used to read data from TestDB. </summary>
    public class TestDBReader: TestDBConnector
    {
        ///<summary> Clears all cached TestDB data. </summary>
        public static void ClearCache()
        {
            cachedEnvironmentList=null;
        }

        ///<summary> Gets a list of the names of all root nodes. </summary>
        public string[] GetRootNodeNames()
        {
            using (SqlDataReader reader=new SqlCommand("exec p_get_node_tree_roots", sqlConnection).ExecuteReader())
            {
                List<string> names=new List<string>();
                while (reader.Read())
                {
                    if ((int)reader[0]!=0) //ignore the master node
                    {
                        names.Add((string)reader[1]);
                    }
                }

                names.Sort();
                return names.ToArray();
            }
        }

        ///<summary> Gets a list of all versions. </summary>
        public Version[] GetVersionList()
        {
            //precache environment list
            GetEnvironmentList();

            //lookup from db
            using (SqlDataReader reader=new SqlCommand("exec p_get_versions", sqlConnection).ExecuteReader())
            {
                List<Version> versions=new List<Version>();
                while (reader.Read())
                {
                    Version ver=new Version();
                    ver.Id=(int)reader[0];
                    ver.Environment=GetEnvironment((int)reader[1]);
                    ver.Number=new VersionNumber((int)reader[2], (int)reader[3], (int)reader[4], (int)reader[5]);
                    ver.Description=(reader[6]==System.DBNull.Value?"":(string)reader[6]);
                    versions.Add(ver);
                }

                return versions.ToArray();
            }
        }

        ///<summary> Gets a list of all environments. </summary>
        public Environment[] GetEnvironmentList()
        {
            //hit cache if we have it
            if (cachedEnvironmentList!=null)
            {
                return cachedEnvironmentList;
            }

            //hit db
            using (SqlDataReader reader=new SqlCommand("exec p_get_environments", sqlConnection).ExecuteReader())
            {
                List<Environment> envs=new List<Environment>();
                while (reader.Read())
                {
                    Environment env=new Environment();
                    env.Id=(int)reader[0];
                    env.Name=(string)reader[1];
                    env.NpdbAddress=(string)reader[2];
                    envs.Add(env);
                }

                cachedEnvironmentList=envs.ToArray();
                return envs.ToArray();
            }
        }

        ///<summary> Given a specific environment ID, returns information about that enviornment. </summary>
        public Environment GetEnvironment(int id)
        {
            Environment []envs=GetEnvironmentList();
            foreach (Environment env in envs)
            {
                if (env.Id==id)
                {
                    return env;
                }
            }

            throw new System.Exception("Environment ID "+id+" not found in environment list.");
        }

        /*///<summary> Returns a TestDBNode for a given ID from testdb, or null if not found. </summary>
        public TestDBNode FindNode(int id)
        {
            if (id==0) //the master root of all is not represented
            {
                return null;
            }

            //try local cache
            if (cachedNodesById.ContainsKey(id))
            {
                return cachedNodesById[id];
            }

            //load from db
        }

        ///<summary> Returns a TestDBNode for a given fully qualified name from testdb, or null if not found. </summary>
        public TestDBNode FindNode(string fullName)
        {
            //try local cache
            TestDBNode node=null;
            if (cachedNodesByName.TryGetValue(fullName, out node))
            {
                return node;
            }

            //hit the db?
            //TODO:
            return null;
        }*/

        //TODO: load cache
        //TODO: clear cache

        // --

#region Internal Workings
        //local cache of nodes that we've loaded from RegDB before
        //Dictionary<string,TestDBNode> cachedNodesByName=new Dictionary<string,TestDBNode>(); //hashed on FullName
        //Dictionary<int,TestDBNode> cachedNodesById=new Dictionary<int,TestDBNode>(); //hashed on Id

        private static Environment[] cachedEnvironmentList=null;
#endregion
    };

    //
    public struct Version
    {
        public int Id;
        public VersionNumber Number;
        public Environment Environment;
        public string Description;
    };

    public struct VersionNumber
    {
        public int Major;
        public int Minor;
        public int Build;
        public int Qfe;

        //public VersionNumber()
        //{}

        public VersionNumber(int maj, int min, int build, int qfe)
        {
            Major=maj;
            Minor=min;
            Build=build;
            Qfe=qfe;
        }
    };

    public struct Environment
    {
        public int Id;
        public string Name;
        public string NpdbAddress;
    };

    public struct TestDBNode
    {
        public int Id;
        public int ParentId;
        public string Name;
    };
}
