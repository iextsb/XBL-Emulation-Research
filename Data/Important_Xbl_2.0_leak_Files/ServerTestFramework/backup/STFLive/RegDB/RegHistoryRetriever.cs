using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Runner;

using System.Data.SqlClient;


#pragma warning disable 420 //ref to volatile will not be treated as volatile.  C#'s Interlocked functions retartedly do not take volatile references.

namespace ServerTestFramework.Reporting
{
    /// <summary>
    /// Get information from RegDB.
    /// </summary>
    public class RegDBInfo
    {
        SqlConnection sqlCon;

        /// <summary>
        /// close the sql connection
        /// </summary>
        public void Close()
        {
            if (sqlCon!=null)
            {
                sqlCon.Close();
                sqlCon=null;
            }
        }

        /// <summary>
        /// Retrieves a list of all suites in RegDB
        /// </summary>
        public string[] GetAllSuites()
        {
            System.Collections.Generic.List<string> suites=new System.Collections.Generic.List<string>();

            if (sqlCon==null)
            {
                sqlCon=RegDB.OpenSQLConnection();
            }

            string query="SELECT SubComponent FROM [RegDB].[dbo].[SubComponent] order by SubComponent";
            SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();
            while (reader.Read())
            {
                suites.Add((string)reader[0]);
            }
            reader.Close();

            return suites.ToArray();
        }

        /// <summary>
        /// Retrieves a list of all environments in RegDB, with an array that can be indexed by environmentID
        /// </summary>
        public string[] GetAllEnvironments()
        {
            System.Collections.Generic.List<string> envs=new System.Collections.Generic.List<string>();

            if (sqlCon==null)
            {
                sqlCon=RegDB.OpenSQLConnection();
            }

            string query="select EnvironmentID, Name from [RegDB].[dbo].[Environments] order by EnvironmentID";
            SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();
            int lastID=-1;
            while (reader.Read())
            {
                int id=(int)(System.Byte)reader[0];

                while (lastID+1<id)
                {
                    envs.Add("?");
                    ++lastID;
                }

                envs.Add((string)reader[1]);

                lastID=id;
            }
            reader.Close();

            return envs.ToArray();
        }

        //
        public class BuildRun
        {
            public int EnvironmentID;
            public string Build; //in XX.XX.XXXX.XXXX form

            public int IterationID; //the ID in the iteration table that this entry came from
        }

        /// <summary>
        /// Retrieves a list of all build runs in RegDB
        /// </summary>
        /// <returns></returns>
        public BuildRun[] GetAllBuilds()
        {
            System.Collections.Generic.List<BuildRun> builds=new System.Collections.Generic.List<BuildRun>();

            if (sqlCon==null)
            {
                sqlCon=RegDB.OpenSQLConnection();
            }

            string query="select IterationID, BuildNo, IterationNO, EnvironmentID from [RegDB].[dbo].[Iteration] order by BuildNo desc, IterationNO desc";
            SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();
            while (reader.Read())
            {
                BuildRun b=new BuildRun();
                b.EnvironmentID=(int)(System.Byte)reader[3];
                b.Build=(string)reader[1];
                b.Build+="."+((int)reader[2]).ToString().PadLeft(4,'0');
                b.IterationID=(int)reader[0];

                builds.Add(b);
            }
            reader.Close();

            return builds.ToArray();
        }

        /// <summary>
        /// Gets the pass and total count for a build for a suite
        /// </summary>
        public void GetSuitePassCountForBuild(string suite, int iterID, out int pass, out int total)
        {
            pass=0;
            total=0;

            if (sqlCon==null)
            {
                sqlCon=RegDB.OpenSQLConnection();
            }

            string query="declare @i int;\n"+
                         "SELECT @i=SubCompID FROM [RegDB].[dbo].[SubComponent] where SubComponent='"+suite+"';\n"+
                         "exec sp_SubComponentStatForBuild "+iterID+", @i";

            SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();
            if (reader.Read())
            {
                pass=(int)reader[2];
                int fail=(int)reader[3];
                total=pass+fail;
            }
            reader.Close();
        }

        /// <summary>
        /// Gets RegDB's view of a suite's tree
        /// </summary>
        public static RegDBTreeReader.Node GetSuiteTree(string suite)
        {
            RegDBTreeReader.Node root=RegDBTreeReader.GetSuiteTree(suite);
            ConvertTreeFromOldFormat(root);
            return root;
        }

        //convert from the old 3-tier system into generic children
        private static void ConvertTreeFromOldFormat(RegDBTreeReader.Node node)
        {
            //expand my children
            foreach (RegDBTreeReader.Node child in node.Children)
            {
                ConvertTreeFromOldFormat(child);
            }

            //if I have a dot in my name, expand me
            if (node.Name.Contains("."))
            {
                int dotInd=node.Name.IndexOf('.');
                string newName=node.Name.Substring(0,dotInd);
                string childName=node.Name.Substring(dotInd+1, node.Name.Length-dotInd-1);

                node.Name=newName;
                RegDBTreeReader.Node newChild=new RegDBTreeReader.Node(childName, node);
                node.Children.AddLast(newChild);
            }

            //consolidate children that have the same name
omgtryagain:
            foreach (RegDBTreeReader.Node child1 in node.Children)
            {
                string firstName1=child1.Name.Split(new char[]{'.'})[0];

                foreach (RegDBTreeReader.Node child2 in node.Children)
                {
                    if (child1!=child2)
                    {
                        string firstName2=child2.Name.Split(new char[]{'.'})[0];

                        if (firstName1==firstName2)
                        {
                            //move 2's children into 1
                            foreach (RegDBTreeReader.Node c2Kid in child2.Children)
                            {
                                c2Kid.Parent=child1;
                                child1.Children.AddLast(c2Kid);
                            }
                            child2.Children.Clear();

                            //remove 2
                            node.Children.Remove(child2);

                            goto omgtryagain;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Gets whether a test leaf node passed or ran
        /// </summary>
        public void GetLeafPassFail(string fullName, int iterID, out int pass, out int total)
        {
            pass=0;
            total=0;

            //break the name down into the old suite/group/case system
            string []parts=fullName.Split(new char[]{'.'});
            if (parts.Length<3)
            {
                Global.RO.Warn("Old RegDB system can't handle less than 3 levels of tree structure.. returning nothing for "+fullName);
                return;
            }

            string suite=parts[0];
            string group=parts[1];
            string casee=parts[2];
            for (int i=3; i<parts.Length; ++i)
                casee+="."+parts[i];

            //do query
            if (sqlCon==null)
            {
                sqlCon=RegDB.OpenSQLConnection();
            }

            string query="select top 1 Result from [RegDB].[dbo].[TestRun] where IterationID="+iterID+" and TestCaseID="+
                         "(select top 1 TestCaseID from [RegDB].[dbo].[TestCase] where TestCaseName='"+casee+"' and TestGroupID="+
                         "  (select top 1 TestGroupID from [RegDB].[dbo].[TestGroup] where TestGroup='"+group+"' and SubCompID="+
                         "    (select top 1 SubCompID from [RegDB].[dbo].[SubComponent] where SubComponent='"+suite+"')"+
                         "  )"+
                         ")";

            SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();
            if (reader.Read())
            {
                pass=((int)reader[0]!=0)?1:0;
                total=1;
            }
            reader.Close();
        }

        /// <summary>
        /// Retrieves output from RegDB and throws it at a report destination
        /// </summary>
        public static void GetNodeOutputToReportDestination(string fullName, int iterID, Report.Destination dest)
        {
            //break the name down into the old suite/group/case system
            string []parts=fullName.Split(new char[]{'.'});

            string suite=parts[0];
            string group=null;
            string casee=null;
            if (parts.Length>=2) group=parts[1];
            if (parts.Length>=3) casee=parts[2];
            for (int i=3; i<parts.Length; ++i)
                casee+="."+parts[i];

            //make the appropriate inquirer
            RegDBInquirer inq;
            if (casee!=null) //case
            {
                inq=new RegDBInquirer(suite, group, casee);
            }
            else if (group!=null) //group
            {
                inq=new RegDBInquirer(suite, group);
            }
            else //suite
            {
                inq=new RegDBInquirer(suite);
            }

            //get logs
            inq.GetLog((uint)iterID, dest);
        }

        //retrieves the history for a node
        public static RegDBInquirer.RegDBHistory[] GetNodeHistory(string fullName)
        {
            //break the name down into the old suite/group/case system
            string []parts=fullName.Split(new char[]{'.'});

            string suite=parts[0];
            string group=null;
            string casee=null;
            if (parts.Length>=2) group=parts[1];
            if (parts.Length>=3) casee=parts[2];
            for (int i=3; i<parts.Length; ++i)
                casee+="."+parts[i];

            //make the appropriate inquirer
            RegDBInquirer inq;
            if (casee!=null) //case
            {
                inq=new RegDBInquirer(suite, group, casee);
            }
            else if (group!=null) //group
            {
                inq=new RegDBInquirer(suite, group);
            }
            else //suite
            {
                inq=new RegDBInquirer(suite);
            }

            //get history
            return inq.GetHistory();
        }
    }



    // -- the interface to the code above uses the unified node system.
    // -- the old code below is all coded to the suite/group/test schema.



    /// <summary>
    /// Retrieves a node tree containing every test group and case that RegDB contains for a specific suite.
    /// </summary>
    public class RegDBTreeReader
    {
        //a node of the tree
        public class Node
        {
            public string Name;

            public string FullName
            {
                get
                {
                    if (Parent==null)
                        return Name;
                    else
                        return Parent+"."+Name;
                }
            }

            public System.Collections.Generic.LinkedList<Node> Children;
            public Node Parent;

            public Node(string myName, Node parent)
            {
                Name=myName;
                Parent=parent;
                Children=new System.Collections.Generic.LinkedList<Node>();
            }
        };

        //the retriever
        public static Node GetSuiteTree(string suiteName)
        {
            //find the suite's ID
            SqlConnection sqlCon=RegDB.OpenSQLConnection();
            string query="SELECT [SubCompID] FROM [RegDB].[dbo].[SubComponent] where SubComponent='" + suiteName + "'";
            SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();
            if (!reader.Read()) return null;

            uint suiteID=(uint)(int)reader[0];
            reader.Close();

            Node root=new Node(suiteName, null);

            //get a list of all groups within that suite
            query="SELECT [TestGroupID],[TestGroup] FROM [RegDB].[dbo].[TestGroup] where SubCompID=" + suiteID;
            reader=new SqlCommand(query, sqlCon).ExecuteReader();

            SqlConnection sqlConCase=RegDB.OpenSQLConnection();

            while (reader.Read())
            {
                //make group node
                uint groupID=(uint)(int)reader[0];
                string groupName=(string)reader[1];

                Node groupNode=new Node(groupName, root);

                //look up all cases within that group
                string queryCase="SELECT [TestCaseName] FROM [RegDB].[dbo].[TestCase] where TestGroupID=" + groupID;
                SqlDataReader readerCase=new SqlCommand(queryCase, sqlConCase).ExecuteReader();

                while (readerCase.Read())
                {
                    string caseName=(string)readerCase[0];

                    groupNode.Children.AddLast(new Node(caseName, groupNode));
                }

                //
                readerCase.Close();

                root.Children.AddLast(groupNode);
            }

            sqlConCase.Close();

            //
            reader.Close();
            sqlCon.Close();

            return root;
        }
    };

    /// <summary>
    /// Represents a specific component (suite, group or case) on which queries can be performed.
    /// </summary>
    public class RegDBInquirer
    {
        // -- Public Constructors

        /// <summary>
        /// This query is about a specific test suite.
        /// </summary>
        public RegDBInquirer(string suiteName)
        {
            this.suiteName=suiteName;
        }

        /// <summary>
        /// This query is about a specific test group.
        /// </summary>
        public RegDBInquirer(string suiteName, string groupName): this(suiteName)
        {
            this.groupName=groupName;

            if (suiteName==null || suiteName.Length==0)
            {
                throw new System.Exception("RegDB Query is invalid: Queries involving a group or case must have a valid suite name.");
            }
        }

        /// <summary>
        /// This query is about a specific test case.
        /// </summary>
        public RegDBInquirer(string suiteName, string groupName, string caseName): this(suiteName,groupName)
        {
            this.caseName=caseName;
            
            if (groupName==null || groupName.Length==0)
            {
                throw new System.Exception("RegDB Query is invalid: Queries involving a case must have a valid group name.");
            }
        }

        // -- Public Interface

        //retrieves the suite that this represents
        public string SuiteName { get {return suiteName;} }
        //retrieves the group that this represents (or null if none)
        public string GroupName { get {return groupName;} }
        //retrieves the case name that this represents (or null if none)
        public string CaseName { get {return caseName;} }

        /// <summary>
        /// represents a pass/fail entry for as specific build of a component.
        /// </summary>
        public class RegDBHistory: System.IComparable<RegDBHistory>
        {
            //Build number
            public string Build { get {return build;} }
            public uint Iteration { get {return iter;} }
            public uint IterationID { get {return iterID;} }
            public string Environment { get {return envName;} }

            //For group/suites, these are the number of subcomponents that passed and failed.  For test cases, either Passed will be 1 or Failed will be 1.
            public uint Passed;
            public uint Failed;

            //
            public RegDBHistory(string environment, uint iterationID, string buildNum, uint iterNum)
            {
                envName=environment;
                iterID=iterationID;
                build=buildNum;
                iter=iterNum;
            }
            private uint iterID, iter;
            private string build;
            private string envName;

            //
            public int CompareTo(RegDBHistory them)
            {
                int buildCmp=string.Compare(Build,them.Build);
                if (buildCmp!=0)
                    return -buildCmp;

                if (Iteration<them.Iteration)
                    return 1;
                else if (Iteration>them.Iteration)
                    return -1;
                else
                    return 0;
            }
        };

        /// <summary>
        /// Retrieves the history of the component that this object represents.
        /// </summary>
        public RegDBHistory[] GetHistory()
        {
            //return from cache if possible
            if (historyCache!=null)
            {
                return historyCache;
            }

            //
            SqlConnection sqlCon=RegDB.OpenSQLConnection();

            //Get a list of matching suites
            {
                string query="SELECT [SubCompID] FROM [RegDB].[dbo].[SubComponent] where SubComponent='" + suiteName + "'";
                SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();

                if (!reader.Read()) //no entry for suite in the db
                {
                    return historyCache=new RegDBHistory[0];
                }

                suiteID=(uint)(int)reader[0];

                if (reader.Read())
                {
                    Global.RO.Warn("Duplicates suite names found in RegDB... this should never happen.  Only the first ID will be used.");
                }

                reader.Close();
            }

            //If no group detail was requested, return info about the suite
            if (groupName==null)
            {
                string queryOfDoom=@"select [IterationID],[TotalPass],[TotalFail] from ( 
                    SELECT [IterationID],[TotalPass],[TotalFail] FROM [RegDB].[dbo].[BuildSummary] where SubCompID="+suiteID+@" 
                  union 
                    select [IterationID],0 as TotalPass,0 as TotalFail from [RegDB].[dbo].OutputLogs where SubComponentID="+suiteID+@" and IterationID not in
                      (SELECT [IterationID] FROM [RegDB].[dbo].[BuildSummary] where SubCompID="+suiteID+@" )
                ) as aoeu";

                SqlDataReader reader=new SqlCommand(queryOfDoom, sqlCon).ExecuteReader();

                System.Collections.ArrayList vec=new System.Collections.ArrayList();
                while (reader.Read())
                {
                    string env; string build; uint iter;
                    LookupBuildFromIterID((uint)(int)reader[0], out build, out iter, out env);

                    RegDBHistory e=new RegDBHistory(env, (uint)(int)reader[0], build, iter);
                    e.Passed=(uint)(int)reader[1];
                    e.Failed=(uint)(int)reader[2];
                    vec.Add(e);
                }

                RegDBHistory []histArr=new RegDBHistory[vec.Count];
                for (uint i=0; i<vec.Count; ++i)
                {
                    histArr[i]=(RegDBHistory)vec[(int)i];
                }

                reader.Close();

                //
                System.Array.Sort(histArr);
                return historyCache=histArr;
            }

            //Get a list of matching groups
            {
                string query="SELECT [TestGroupID] FROM [RegDB].[dbo].[TestGroup] where [SubCompID]=" + suiteID + " and [TestGroup]='" + groupName + "'";
                SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();

                if (!reader.Read()) //no entry for group in the db
                {
                    return historyCache=new RegDBHistory[0];
                }

                groupID=(uint)(int)reader[0];

                if (reader.Read())
                {
                    Global.RO.Warn("Duplicates group names found for a suite in RegDB... this should never happen.  Only the first ID will be used.");
                }

                reader.Close();
            }

            //If no case info was requested, return info about the group
            if (caseName==null)
            {
                string query="EXEC regdb..sp_GetIterationInfo_Group "+groupID;
                SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader(); //returns iterationID, build, iteration number, environment

                System.Collections.Generic.List<RegDBHistory> vec = new System.Collections.Generic.List<RegDBHistory>();
                while (reader.Read())
                {
                    RegDBHistory h=new RegDBHistory((string)reader[5],(uint)(int)reader[0], (string)reader[1], (uint)(int)reader[2]);
                    h.Passed=(uint)(int)reader[3];
                    h.Failed=(uint)(int)reader[4]-h.Passed;
                    vec.Add(h);
                }

                return historyCache=vec.ToArray();
            }

            //Get a list of matching cases
            {
                string query="SELECT [TestCaseID] FROM [RegDB].[dbo].[TestCase] where TestGroupID=" + groupID + " and TestCaseName='" + caseName + "'";
                SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();

                if (!reader.Read()) //no entry for suite in the db
                {
                    return historyCache=new RegDBHistory[0];
                }

                caseID=(uint)(int)reader[0];

                if (reader.Read())
                {
                    Global.RO.Warn("Duplicates case names found for a group in a suite in RegDB... this should never happen.  Only the first ID will be used.");
                }

                reader.Close();
            }

            //Return info about those cases
            {
                string queryOfDoom=@"SELECT [IterationID],[Result] FROM (
                  SELECT [IterationID],[Result] FROM [RegDB].[dbo].[TestRun] where TestCaseID="+caseID+@"
                union
                  select [IterationId],0 as Result from [RegDB].[dbo].OutputLogs where CaseID="+caseID+@" and IterationID not in
                    (SELECT [IterationID] FROM [RegDB].[dbo].[TestRun] where TestCaseID="+caseID+@")
                ) as aoeu";
                SqlDataReader reader=new SqlCommand(queryOfDoom, sqlCon).ExecuteReader();

                System.Collections.ArrayList vec=new System.Collections.ArrayList();
                while (reader.Read())
                {
                    string env; string build; uint iter;
                    LookupBuildFromIterID((uint)(int)reader[0], out build, out iter, out env);

                    RegDBHistory e=new RegDBHistory(env, (uint)(int)reader[0], build, iter);
                    e.Passed=(uint)(int)reader[1];
                    e.Failed=1-(uint)(int)reader[1];
                    vec.Add(e);
                }

                RegDBHistory []histArr=new RegDBHistory[vec.Count];
                for (uint i=0; i<vec.Count; ++i)
                {
                    histArr[i]=(RegDBHistory)vec[(int)i];
                }

                System.Array.Sort(histArr);
                return historyCache=histArr;
            }
        }

        /// <summary>
        /// Retrieves the output from a specific build of the component represented by this object.
        /// </summary>
        public string GetLog(RegDBHistory version)
        {
            return GetLog(version.IterationID);
        }
        /// <summary>
        /// Retrieves the output from a specific build of the component represented by this object.
        /// /// if outDst is non-null, then the log is pushed into a specific reporting destination rather than returned as a string
        /// </summary>
        public string GetLog(RegDBHistory version, Report.Destination outDst)
        {
            return GetLog(version.IterationID, outDst);
        }
        /// <summary>
        /// Retrieves the output from a specific build of the component represented by this object.
        /// </summary>
        public string GetLog(string environment, string build, uint iteration)
        {
            uint iterID=LookupIterIDFromBuild(build,iteration,environment);
            return GetLog(iterID);
        }
        /// <summary>
        /// Retrieves the output from a specific build of the component represented by this object.
        /// </summary>
        public string GetLog(uint iterationID)
        {
            return GetLog(iterationID,null);
        }
        /// <summary>
        /// Retrieves the output from a specific build of the component represented by this object.
        /// if outDst is non-null, then the log is pushed into a specific reporting destination rather than returned as a string
        /// </summary>
        public string GetLog(uint iterationID, Report.Destination outDst)
        {
            try
            {
                System.Threading.Interlocked.Increment(ref retrievingHistoryCount);

                if (cancelLog)
                {
                    return "";
                }

                //if we have no history populated yet, retrieve it
                if (historyCache==null)
                {
                    GetHistory();
                }

                //
                SqlConnection sqlCon=RegDB.OpenSQLConnection();

                //Grab all log entries that matches our iteration ID and suite ID, and optionally group and case IDs
                string query="SELECT [Date],[LogLevel],[Data] FROM [RegDB].[dbo].[OutputLogs] where SubComponentID="+suiteID+" and IterationID="+iterationID;
                if (groupName!=null)
                {
                    query+=" and GroupID="+groupID;
                }
                if (caseName!=null)
                {
                    query+=" and CaseID="+caseID;
                }

                query+=" order by Id";

                SqlDataReader reader=new SqlCommand(query, sqlCon).ExecuteReader();

                //pool the entries into a nice happy string
                string log="";
                if (outDst!=null)
                {
                    log=null;
                }

                while (reader.Read())
                {
                    System.DateTime dt=(System.DateTime)reader[0];
                    uint logLevel=(uint)(byte)reader[1];
                    string text=(string)reader[2];

                    string fullTestName=suiteName;
                    if (groupName!=null) fullTestName+="."+groupName;
                    if (caseName!=null) fullTestName+="."+caseName;

                    //check for cancel
                    if (cancelLog)
                    {
                        string cancelStr="\n-----GetLog() request cancelled-----\n";

                        if (outDst==null)
                        {
                            log+=cancelStr;
                        }
                        else
                        {
                            outDst.Log(Report.INFO, null, cancelStr, fullTestName, dt);
                        }

                        break;
                    }

                    //handle the logline
                    if (outDst==null)
                    {
                        log+=Report.FormatLogLine(dt, logLevel, "", text);
                        log+="\n";
                    }
                    else
                    {
                        outDst.Log(logLevel, null, text, fullTestName, dt);
                    }
                }

                return log;
            }
            finally
            {
                System.Threading.Interlocked.Decrement(ref retrievingHistoryCount);
                if (retrievingHistoryCount==0) cancelLog=false;
            }
        }

        /// <summary>
        /// Cancels a currently running GetLog() request.
        /// This blocks until log retrieval is actually halted.
        /// </summary>
        public void CancelGetLog()
        {
            while (retrievingHistoryCount!=0)
            {
                cancelLog=true;
                System.Threading.Thread.Sleep(50);
            }
        }

        // -- Internal stuff

        //Looks up the build and iteration number for a specific iteration ID
        private void LookupBuildFromIterID(uint iterID, out string build, out uint iter, out string env)
        {
            if (iterID==0)
            {
                throw new System.Exception("IterationID of 0 is invalid.");
            }

            lock (iterCache)
            {
                //hit cache first
                if (iterCache.Contains(iterID))
                {
                    IterCacheEntry entry=(IterCacheEntry)iterCache[iterID];
                    build=entry.build;
                    iter=entry.iterNum;
                    env=entry.env;
                    return;
                }

                //hit db
                if (sqlConLookup==null)
                {
                    sqlConLookup=RegDB.OpenSQLConnection();
                }

                string query="SELECT [BuildNo],[IterationNO],[EnvironmentID] FROM [RegDB].[dbo].[Iteration] where IterationID="+iterID;
                SqlDataReader reader=new SqlCommand(query, sqlConLookup).ExecuteReader();
                
                if (!reader.Read())
                {
                    reader.Close();
                    throw new System.Exception("IterationID "+iterID+" not found in Iteration table.");
                }

                build=(string)reader[0];
                iter=(uint)(int)reader[1];
                int envID=(int)(byte)reader[2];

                reader.Close();

                //get env name from ID
                query="SELECT Name FROM [RegDB].[dbo].[Environments] where EnvironmentId="+envID;
                reader=new SqlCommand(query, sqlConLookup).ExecuteReader();
                
                if (!reader.Read())
                {
                    reader.Close();
                    throw new System.Exception("EnvironmentID "+envID+" not found in Environments table.");
                }

                env=(string)reader[0];

                reader.Close();

                //add to cache
                { //evil C# scope-ness fix
                    IterCacheEntry entry=new IterCacheEntry();
                    entry.build=build;
                    entry.iterNum=iter;
                    entry.env=env;
                    iterCache.Add(iterID,entry);
                }
            }
        }

        //Looks up the build and iteration number for a specific iteration ID
        private uint LookupIterIDFromBuild(string build, uint iter, string env)
        {
            if (sqlConLookup==null)
            {
                sqlConLookup=RegDB.OpenSQLConnection();
            }

            string query="SELECT [IterationID] FROM [RegDB].[dbo].[Iteration] where BuildNo='" + build + "' and IterationNO=" + iter + " and Environment=" + env;
            uint id=(uint)(int)(new SqlCommand(query, sqlConLookup).ExecuteScalar());

            return id;
        }

        //name of the suite/group/case that we represent for an environment
        private string suiteName,groupName,caseName;

        //cached history
        RegDBHistory[] historyCache=null;
        object lockHistoryRetrieval=new object();

        //RegDB IDs populated by GetHistory()
        uint suiteID; //us
        uint groupID; //us, if we are a group
        uint caseID; //us, if we are a case

        //cached sql connections (so .NET doesn't freak out)
        SqlConnection sqlConLookup; //for lookups

        //interruption control
        volatile bool cancelLog=false;
        volatile int retrievingHistoryCount=0;

        //cache of different iteration IDs
        class IterCacheEntry
        {
            public string build;
            public uint iterNum;
            public string env;
        }
        System.Collections.Hashtable iterCache=new System.Collections.Hashtable();
    };
};
