using System;
using System.IO;
using System.Diagnostics;
using System.ComponentModel;
using System.Collections;

namespace ServerTestFramework.Utilities.DBPoster
{
    public enum SQLDataType {SDT_TINYINT, SDT_SMALLINT, SDT_INT, SDT_BIGINT, SDT_SMALLDATETIME, SDT_DATETIME, SDT_NVARCHAR, SDT_VARCHAR, SDT_BINARY, SDT_VARBINARY, SDT_REAL, SDT_FLOAT};

    /// <summary>
    /// Summary description for DBTable.
    /// </summary>
    public class DBTable
    {
        class column {public int mark; public string name; public SQLDataType type; public int size;};
        
        private string tablename = null;
        private bool partitioned = false;
        private column[] columns;

        private int atoi(string s)
        {
            return (int)new Int32Converter().ConvertFromString(s);
        }

        public string getTableName() {return tablename;}
        public bool getPartitioned() {return partitioned;}
        public int getColumnMark(int i) {return columns[i].mark;}
        public string getColumnName(int i) {return columns[i].name;}
        public SQLDataType getColumnType(int i) {return columns[i].type;}
        public int getColumnSize(int i) {return columns[i].size;}

        public DBTable(string tablename, bool partitioned, string[] entries)
        {
            this.tablename = tablename;
            this.partitioned = partitioned;

            ArrayList al = new ArrayList();

            for (int i = 0; i < entries.Length; i++)
            {
                char[] delim = {'\t'};
                string[] entry = entries[i].Split(delim);
                
                column c = new column();
                c.mark = atoi(entry[0]);
                c.name = entry[1];
                c.size = atoi(entry[3]);
                switch(entry[2])
                {
                    case "tinyint": c.type = SQLDataType.SDT_TINYINT; break;
                    case "bit": c.type = SQLDataType.SDT_TINYINT; break;
                    case "smallint": c.type = SQLDataType.SDT_SMALLINT; break;
                    case "int": c.type = SQLDataType.SDT_INT; break;
                    case "bigint": c.type = SQLDataType.SDT_BIGINT; break;
                    case "smalldatetime": c.type = SQLDataType.SDT_SMALLDATETIME; break;
                    case "datetime": c.type = SQLDataType.SDT_DATETIME; break;
                    case "nvarchar": c.type = SQLDataType.SDT_NVARCHAR; break;
                    case "varchar": c.type = SQLDataType.SDT_VARCHAR; break;
                    case "binary": c.type = SQLDataType.SDT_BINARY; break;
                    case "varbinary": c.type = SQLDataType.SDT_VARBINARY; break;
                    case "float": c.type = SQLDataType.SDT_FLOAT; break;
                    case "real": c.type = SQLDataType.SDT_REAL; break;
                    default: Debug.Assert(false); break;
                }

                al.Add(c);
            }

            columns = new column[al.Count];
            object[] o = al.ToArray();
            for (int i = 0; i < o.Length; i++)
            {
                columns[i] = (column)o[i];
            }
        }
    }
}
