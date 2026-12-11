//DBPoster was moved from an old SQL tool that several tests required as a manual pre-step to use.
//It was then converted to webstore.  There is likely a good amount of old unused code floating around all of this.

using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Collections;
using System.Diagnostics;
using System.Text.RegularExpressions;

using xonline.common.config;
using xonline.common.sql.webstore;
using Microsoft.Webstore.WstClient;

namespace ServerTestFramework.Utilities.DBPoster
{
    public enum DBPMode
    {
        DBP_NONE,
        DBP_ADD,
        DBP_UPDATE
    };

    public class ImportFileException : System.Exception
    {
        public ImportFileException() : base() {}
        public ImportFileException(string s) : base(s) {}
        public ImportFileException(string s, System.Exception e) : base(s, e) {}
    }

    public struct RowCommand
    {
        public string databasename;
        public DBTable table;
        public string[] rowvalues;
        public uint []rowPartitions;
    }

    public class DBPoster
    {
        private bool info = false;
        private DBPMode mode = DBPMode.DBP_ADD;
        private ArrayList tables = new ArrayList();
        WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);
        //WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE);
        bool wasFailure=false;

        public string stringKEK = null;

        static bool IsParam(string s, string param)
        {
            if (s.Length > 0 && (s[0] == '-' || s[0] == '/') && s.Substring(1) == param)
            {
                return true;
            }
            return false;
        }

        // Main DBPoster Interface
        public static bool Post(DBPMode mode, string layoutFilename, string dataFilename)
        {
            return Post(mode, layoutFilename, dataFilename, null, false);
        }
        public static bool Post(DBPMode mode, string layoutFilename, string dataFilename, string kek, bool showCommandOnly)
        {
            //make the poster object and set it up
            DBPoster dbposter = new DBPoster();

            dbposter.mode=mode;

            if (kek!=null)
            {
                dbposter.stringKEK=kek;
            }

            if (showCommandOnly!=false)
            {
                dbposter.info=true;
            }

            //do the post
            dbposter.Run(dataFilename, layoutFilename);

            return !dbposter.wasFailure;
        }

        //
        void LoadTables(string filename)
        {
            FileStream fs = File.OpenRead(filename);
            StreamReader sr = new StreamReader(fs);

            string tablename = null;
            bool partitioned = false;
            ArrayList tableentries = new ArrayList();

            String s = sr.ReadLine().Trim();
            while (s != null)
            {
                if (s == "")
                {
                    s = sr.ReadLine();
                    continue;
                }

                if (s.StartsWith("["))
                {
                    if (tablename != null)
                    {
                        tables.Add(new DBTable(tablename, partitioned, (string[])tableentries.ToArray(typeof(System.String))));
                        tableentries.Clear();
                    }

                    char[] separators = {','};
                    string[] tableline = s.Remove(s.Length-1, 1).Remove(0, 1).Split(separators);
                    TrimStrArray(tableline);
                    tablename = tableline[0];
                    partitioned = tableline[1] == "partitioned";

                    s = sr.ReadLine();
                    continue;
                }

                if (tablename == null)
                {
                    throw new ImportFileException("Table name must be the first line in file.");
                }

                tableentries.Add(s);

                s = sr.ReadLine();
            }

            tables.Add(new DBTable(tablename, partitioned, (string[])tableentries.ToArray(typeof(System.String))));
        }

        long HexStrToInt(string s)
        {
            if (s.ToLower().StartsWith("0x"))
            {
                s = s.Remove(0, 2);
            }

            long val = 0;
            for (int i = 0; i < s.Length; i++)
            {
                byte nibble = DbpScriptEngine.unhex(s[i]);
                val = (val << 4) | nibble;
            }

            return val;
        }

        string DBFormat(DBTable table, int index, string s)
        {
            if (s.StartsWith("$") && !s.StartsWith("$$"))
                return s.Substring(1);
            else if (s.StartsWith("$$"))
                s = s.Substring(1);

            switch(table.getColumnType(index))
            {
                case SQLDataType.SDT_TINYINT: return s.ToLower().StartsWith("0x") ? ((byte)HexStrToInt(s)).ToString() : s;
                case SQLDataType.SDT_SMALLINT: return s.ToLower().StartsWith("0x") ? ((short)HexStrToInt(s)).ToString() : s;
                case SQLDataType.SDT_INT: return s.ToLower().StartsWith("0x") ? ((int)HexStrToInt(s)).ToString() : s;
                case SQLDataType.SDT_BIGINT: return s.ToLower().StartsWith("0x") ? HexStrToInt(s).ToString() : s;
                case SQLDataType.SDT_SMALLDATETIME:
                case SQLDataType.SDT_DATETIME: return "'" + s + "'";
                case SQLDataType.SDT_NVARCHAR: return "'" + s + "'";
                case SQLDataType.SDT_VARCHAR: return "'" + s + "'";
                case SQLDataType.SDT_BINARY: return s;
                case SQLDataType.SDT_VARBINARY: return s;
                case SQLDataType.SDT_REAL: return s;
                case SQLDataType.SDT_FLOAT: return s;
                default: Debug.Assert(false); break;
            }

            return s;
        }

        void ExecuteCommand(string databasename, DBTable table, string[] row, uint []hashvals)
        {
            bool isPart = hashvals!=null;
            uint []vals=hashvals;
            if (!isPart) //do on all (physical)
            {
                ws.PartitionType = Microsoft.Webstore.WstClient.WstPartitionType.Physical;

                vals=new uint[ws.PhysicalPartitions];
                for (uint i=0;i<ws.PhysicalPartitions;++i)
                {
                    vals[i]=i;
                }
            }
            else //use logical partitioning (hash)
            {
                ws.PartitionType = Microsoft.Webstore.WstClient.WstPartitionType.Logical;
                ws.Partition = 1;
            }

            foreach (uint val in vals)
            {
                if (isPart)
                {
                    //ws.SetHashVal(val);
                    ws.Partition=(int)val;
                    if (info)
                    {
                        Console.WriteLine("set hash to: "+val+" (should be partition "+ws.GetPhysicalPartition((int)val)+")");
                    }
                }
                else
                {
                    ws.PhysicalPartition=(int)val;
                    if (info)
                    {
                        Console.WriteLine("set partition to: "+val);
                    }
                }

                if (mode == DBPMode.DBP_ADD)
                {
                    ExecuteInsert(databasename, table, row);
                }
                //else if (mode == DBPMode.DBP_COMPARE)
                //{
                //    bool itemfound = ExecuteCompare(databasename, table, row, false);
                //}
                //else if (mode == DBPMode.DBP_REMOVE)
                //{
                //    ExecuteRemove(databasename, table, row);
                //}
                else if (mode == DBPMode.DBP_UPDATE)
                {
                    ExecuteUpdateOrInsert(databasename, table, row);
                }
            }
        }

        void ExecuteInsert(string databasename, DBTable table, string[] rowvalues)
        {
            string command = "INSERT INTO " + table.getTableName() + " VALUES (";

            for (int i = 0; i < rowvalues.Length; i++)
            {
                command += DBFormat(table, i, rowvalues[i]) + ", ";
            }

            //remove the last ", " from the end of command
            command = command.Remove(command.LastIndexOf(", "), 2);

            command += ")";

            if (!info)
            {
                ws.CommandSql=command;
                try
                {
                    ws.ExecuteNonQuery();
                }
                catch(Exception sqle)
                {
                    wasFailure=true;
                    // 2627 = Violation of primary key constraint, i.e. already exists
                    //if (sqle.Number != 2627)
                    //{
                    Console.Out.WriteLine("Command: " + command);
                    Console.WriteLine("  Failed -- \"{0}\"", sqle.Message);
                    //}
                }
            }
            else
            {
                Console.Out.WriteLine(command);
            }
        }


        void ExecuteUpdateOrInsert(string databasename, DBTable table, string[] rowvalues)
        {
            //TODO: change this to use a single sql query with an if statement, so we don't have to hit the server 2x per entry

            // Check for existence of record
            string command = "SELECT COUNT(*) FROM " + table.getTableName();
            string keys = "";
            for (int i = 0; i < rowvalues.Length; i++)
            {
                // Is this a key column?
                if (table.getColumnMark(i) > 0)
                {
                    keys += table.getColumnName(i) + "=" + DBFormat(table, i, rowvalues[i]) + " AND ";
                }
            }

            //remove the last ", " from the end of command
            keys = keys.Remove(keys.LastIndexOf(" AND "), 5);

            // finish building commmand
            command += " WHERE " + keys;

            ws.CommandSql=command;
            try
            {
                if ((int)ws.ExecuteScalar() == 0)
                {
                    // Not in database
                    ExecuteInsert(databasename, table, rowvalues);
                }
                else
                {
                    // Already exists
                    ExecuteUpdate(databasename, table, rowvalues);
                }
            }
            catch(SqlException sqle)
            {
                wasFailure=true;
                Console.Out.WriteLine("Command: " + command);
                Console.WriteLine("  Failed -- \"{0}\"", sqle.Message);
            }
        }

        void ExecuteUpdate(string databasename, DBTable table, string[] rowvalues)
        {
            string command = "UPDATE " + table.getTableName();

            // Build list of key constraints and values at same time
            string values = "";
            string keys = "";
            for (int i = 0; i < rowvalues.Length; i++)
            {
                // If a key, we can't update the value, so it's a constraint
                if (table.getColumnMark(i) > 0)
                {
                    keys += table.getColumnName(i) + "=" + DBFormat(table, i, rowvalues[i]) + " AND ";
                }
                else
                {
                    values += table.getColumnName(i) + "=" + DBFormat(table, i, rowvalues[i]) + ", ";
                }
            }

            //remove the last ", " from the end of command
            keys = keys.Remove(keys.LastIndexOf(" AND "), 5);
            values = values.Remove(values.LastIndexOf(", "), 2);

            // finish building commmand
            command += " SET " + values;
            command += " WHERE " + keys;

            if (!info)
            {
                ws.CommandSql=command;
                try
                {
                    ws.ExecuteNonQuery();
                }
                catch(Exception sqle)
                {
                    wasFailure=true;
                    // 2627 = Violation of primary key constraint, i.e. already exists
                    //if (sqle.Number != 2627)
                    //{
                    Console.Out.WriteLine("Command: " + command);
                    Console.WriteLine("  Failed -- \"{0}\"", sqle.Message);
                    //}
                }
            }
            else
            {
                Console.Out.WriteLine(command);
            }
        }

        //gets... a block of 256 puids?  from npdb?
        private ulong GetPuidBlock(string dbName, bool bXenon)
        {
            uint bucket = (uint)(new Random().Next(420));

            if (info)
            {
                Console.Out.WriteLine("Would retrieve puids here.");
                return 0;
            }
            else
            {
                Database.Npdb npdb=new Database.Npdb();
                npdb.ConnectToServer();
                ulong puids=npdb.AllocatePuids(bucket, 256, null, (bXenon?0xFA00000000000000:0));
                npdb.Close();

                return puids;
            }
        }

        void Run(string filename, string tablesfilename)
        {
            string dbusername = null;
            string dbpassword = null;
            //string[] dbcluster = null;
            //string[] dbpuid = null;
            bool ingeneralsection = false;
            string databasename = null;
            int deletecolumn = 0;
            int testcolumn = 0;

            DBTable table = null;
            RowCommand testalreadycommand;
            testalreadycommand.databasename = null; testalreadycommand.table = null; testalreadycommand.rowvalues = null;

            DbpScriptEngine dbpscript = new DbpScriptEngine();

            dbpscript.stringKEK=stringKEK;

            try
            {
                try
                {
                    LoadTables(tablesfilename);
                }
                catch(Exception e)
                {
                    throw new ImportFileException("Error loading tables file", e);
                }

                // rows is an arraylist of RowCommands
                ArrayList rows = new ArrayList();

                FileStream fs = File.OpenRead(filename);
                StreamReader sr = new StreamReader(fs);

                string s = sr.ReadLine().Trim();
                while (s != null)
                {
                    if (s == "")
                    {
                        s = sr.ReadLine();
                        continue;
                    }

                    if (s.StartsWith("["))
                    {
                        if (s == "[general]")
                        {
                            ingeneralsection = true;
                            s = sr.ReadLine();
                            continue;
                        }

                        if (dbusername == null)
                        {
                            throw new ImportFileException("File must start with a [general] section.");
                        }

                        // We are leaving the general section
                        if (ingeneralsection)
                        {
                            ingeneralsection = false;
                        }

                        char[] separators = {' '};
                        string[] tableheader = s.Split(separators);
                        TrimStrArray(tableheader);

                        if (tableheader.Length < 3 || tableheader[1] != "in")
                        {
                            throw new ImportFileException("Table header should be in the format \"[<tablename> in <databasename>]\".");
                        }

                        string tablename = TrimBrackets(tableheader[0]);
                        databasename = TrimBrackets(tableheader[2]);
                        
                        // Parse newly added key/value pairs. Currently supports the following:
                        //   deletecolumn=<0-based column number>, default is 0
                        //   testcolumn=<0-based column number>, default is 0
                        // Both are optional.
                        deletecolumn = 0;
                        testcolumn = 0;
                        if (tableheader.Length >= 4) 
                        {
                            for (int pairidx = 3; pairidx < tableheader.Length; pairidx++)
                            {
                                char[] separators2 = {'='};
                                string[] s2 = tableheader[pairidx].Split(separators2);
                                TrimStrArray(s2);
                                if (s2.Length != 2)
                                {
                                    throw new ImportFileException("Table header should be in the format \"[<tablename> in <databasename> [deletecolumn=<columnnumber>] [testcolumn=<columnnumber>]]\".");
                                }
                                else if (s2[0] == "deletecolumn")
                                {
                                    deletecolumn = int.Parse(TrimBrackets(s2[1]));
                                }
                                else if (s2[0] == "testcolumn")
                                {
                                    testcolumn = int.Parse(TrimBrackets(s2[1]));
                                }
                                else
                                {
                                    throw new ImportFileException("Table header should be in the format \"[<tablename> in <databasename> [deletecolumn=<columnnumber>] [testcolumn=<columnnumber>]]\".");
                                }
                            }
                        }

                        table = FindTable(tables, tablename);

                        if (table == null)
                        {
                            throw new ImportFileException("Table \"" + tablename + "\" not found in table definition file.");
                        }
                        
                        s = sr.ReadLine();
                        continue;
                    }

                    if (ingeneralsection)
                    {
                        Debug.Assert(table == null);
                        char [] c = {'='};
                        string[] keyvalue = s.Split(c);

                        if (keyvalue[0] == "name")
                        {
                            dbusername = keyvalue[1];
                        }
                        else if (keyvalue[0] == "password")
                        {
                            dbpassword = keyvalue[1];
                        }
                        else if (keyvalue[0] == "test")
                        {
                            Regex regex = new Regex(@"^.+?=(?<username>.+) in (?<tablename>\w+) in (?<databasename>\w+)$");
                            Match match = regex.Match(s);

                            if (match.Success)
                            {
                                testalreadycommand.databasename = match.Groups["databasename"].Value;
                                testalreadycommand.table = FindTable(tables, match.Groups["tablename"].Value);
                                testalreadycommand.rowvalues = new string[1];
                                testalreadycommand.rowvalues[0] = match.Groups["username"].Value;
                            }
                        }
                        else
                        {
                            throw new ImportFileException("\"" + s + "\" not recognized.");
                        }

                        s = sr.ReadLine();
                        continue;
                    }

                    RowCommand row;

                    char[] delim = {'\t'};
                    row.rowvalues = s.Split(delim);

                    row.databasename = databasename;
                    row.table = table;

                    for (int i = 0; i < 2; i++)
                    {
                        try
                        {
                            dbpscript.Run(row.rowvalues, row.table);
                            break;
                        }
                        catch(OutOfPuidsException e)
                        {
                            int puidblocksize = 256;
                            ulong puidblockstart = GetPuidBlock("npdb", e.IsXenon);
                            dbpscript.AddPuidBlock((long)puidblockstart, puidblocksize, e.IsXenon);
                        }
                    }

                    row.rowPartitions = FindPartitions(ws, table, row.rowvalues[0]);
                    rows.Add(row);

                    s = sr.ReadLine();
                }

                /*if (mode == DBPMode.DBP_REMOVE)
                {
                    for (int i = rows.Count-1; i >= 0; i--)
                    {
                        RowCommand row = (RowCommand)rows[i];
                        ExecuteCommand(row.databasename, row.table, row.rowvalues, row.rowPartitions);
                    }
                }
                else*/
                {
                    for (int i = 0; i < rows.Count; i++)
                    {
                        RowCommand row = (RowCommand)rows[i];
                        ExecuteCommand(row.databasename, row.table, row.rowvalues, row.rowPartitions);
                    }
                }

                Console.WriteLine("Done.");

                // Dump users to file, so we can map gamertags <-> puids
                string dumpfile = Path.GetFileNameWithoutExtension(filename) + ".log";
                if (this.mode == DBPMode.DBP_ADD || this.mode == DBPMode.DBP_UPDATE)
                {
                    dbpscript.DumpUsers(dumpfile, false);
                }

                // Dump machines to file, so we can map machine ids <-> onlinekey
                if (this.mode == DBPMode.DBP_ADD || this.mode == DBPMode.DBP_UPDATE)
                {
                    dbpscript.DumpMachines(dumpfile, true);
                }

            }
            catch (Exception e) 
            {
                Console.WriteLine("PBPoster failed: " + e);
            }
            finally
            {
            }
        }

        private static void TrimStrArray(string[] sa)
        {
            for (int i = 0; i < sa.Length; i++)
            {
                sa[i] = sa[i].Trim();
            }
        }

        private static string TrimBrackets(string s)
        {
            if (s.Length <= 0)
                return s;

            if (s[0] == '[' || s[0] == ']')
            {
                s = s.Remove(0, 1);
            }
            if (s[s.Length-1] == '[' || s[s.Length-1] == ']')
            {
                s = s.Remove(s.Length-1, 1);
            }
            return s;
        }

        private static DBTable FindTable(ArrayList tables, string tablename)
        {
            DBTable table = null;

            for (int i = 0; i < tables.Count; i++)
            {
                if (((DBTable)tables[i]).getTableName() == tablename)
                {
                    table = (DBTable)tables[i];
                    break;
                }
            }

            return table;
        }

        //gets a list of partition hashes (null means all partitions)
        private static uint[] FindPartitions(WSClient ws, DBTable table, string rowvalue)
        {
            uint[] returnedconnections=null; //null means do all partitions

            if (table.getPartitioned())
            {
                returnedconnections = new uint[1];
                returnedconnections[0] = (uint)DbpScriptEngine.GetWSHashValue(ws,table,0,rowvalue);
            }

            return returnedconnections;
        }

    }
}
