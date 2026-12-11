using System.Data.SqlClient;
using System.Xml;

using ServerTestFramework;

namespace ServerTestFramework.TestDB
{
    ///<summary> Used to open a connection with TestDB. </summary>
    public class TestDB
    {
        //reporting object for TestDB output.  Anything sent to this area will not be logged to TestDB itself.
        public static Report RO=new Report("TestDB");

        ///<summary> Opens a connection to the default TestDB.  You are responsible for closing the returned connection. </summary>
        public static SqlConnection OpenConnection()
        {
            //find regressiondb group
            XmlElement regEl=Global.Config.SelectSingleNode("/stf/config/regressiondb") as XmlElement;
            if(regEl==null)
            {
                throw new System.Exception("No regressiondb group is defined in global config.");
            }

            //grab the name of the server
            XmlNodeList nlist=regEl.SelectNodes("ip");
            if (nlist.Count==0)
            {
                throw new System.Exception("No regressiondb servers are defined in the global config.");
            }
            else if (nlist.Count>1)
            {
                TestDB.RO.Debug("More than 1 TestDB servers are defined.  Ignoring all but the first.");
            }

            //
            return OpenConnection(nlist[0].InnerText);
        }

        ///<summary> Opens a connection to a TestDB.  You are responsible for closing the returned connection. </summary>
        public static SqlConnection OpenConnection(string ipOrName)
        {
            SqlConnection c=new SqlConnection("Data Source="+ipOrName+";Initial Catalog=testdb;Integrated Security=SSPI");
            c.Open();
            return c;
        }
    };

    /// <summary> Used as a base class for classes that reuse a connection to TestDB. </summary>
    public class TestDBConnector: System.IDisposable
    {
        /// <summary> Connects to TestDB to prepare to read. </summary>
        public TestDBConnector()
        {
            sqlConnection=TestDB.OpenConnection();
        }

        /// <summary> Closes the connection to TestDB. </summary>
        public void Dispose()
        {
            if (sqlConnection!=null)
            {
                sqlConnection.Close();
            }
            sqlConnection=null;
        }

        //The sql connection to TestDB
        protected SqlConnection sqlConnection=null;
    }
}
