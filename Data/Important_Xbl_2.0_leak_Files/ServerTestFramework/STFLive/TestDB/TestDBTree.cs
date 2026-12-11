using System.Data.SqlClient;
using System.Collections.Generic;

using ServerTestFramework;

namespace ServerTestFramework.TestDB
{
    /*///<summary> A node in a tree that represents part of TestDB's node tree. </summary>
    public class LinkedTestDBNode
    {
        public LinkedTestDBNode Parent=null; //null if root
        public LinkedTestDBNode []Children=new LinkedTestDBNode[0]; //empty if none

        public int Id=0; //ID of the node in TestDB
        public string Name; //name of the node in TestDB

        public string FullName //fully qualitfied name of the node that uniquely identifies it from all other nodes
        {
            get
            {
                if (Parent==null)
                {
                    return Name;
                }

                return Parent.FullName+"."+Name;
            }
        }
    };*/
}