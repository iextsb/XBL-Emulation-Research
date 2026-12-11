using System;
using System.Collections;

using Microsoft.Webstore.WstClient;

using xonline.common.sql.webstore;
using xonline.common.config;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Base class for WebStore databases - taking into account partitioned tables
    /// </summary>
    public static class WebstoreDB
    {
        // Using Webstore. select statement only, can set to AnyPartition by making hash to null
        public static object ExecuteSQLScalar(string dbWebstoreApp, string sql, object hash)
        {
            using (WSClient ws = new WSClient(dbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                if (hash == null)
                    ws.Partition = WstCommand.AnyPartition;
                else
                {
                    SetHashValue(ws, hash);
                }
                ws.CommandSql = sql;

                return ws.ExecuteScalar();
            }
        }

        // Using Webstore. WRITEONLY command type, can set to All Physical Partitions by makeing hash to null
        public static int ExecuteSQLNonQuery(string dbWebstoreApp, string sql, object hash)
        {
            return ExecuteSQLNonQuery(dbWebstoreApp, sql, hash, 0);
        }

        // Using Webstore. WRITEONLY command type, can set to All Physical Partitions by makeing hash to null
        public static int ExecuteSQLNonQuery(string dbWebstoreApp, string sql, object hash, int timeoutInS)
        {
            int RowsAffected = 0;

            using (WSClient ws = new WSClient(dbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                if (timeoutInS!=0)
                {
                    ws.Command.CommandTimeout=timeoutInS;
                }

                if (hash != null)
                {
                    ws.PartitionType = WstPartitionType.Logical;
                    SetHashValue(ws, hash);
                    ws.CommandSql = sql;

                    RowsAffected = ws.ExecuteNonQuery();
                    return RowsAffected;
                }

                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    RowsAffected += ws.ExecuteNonQuery();
                }
                return RowsAffected;    // the total number from all physical partitions
            }
        }

        // Using Webstore. "select count" statement only.  Sums together the scalar returned 
        // from each physical partition and returns that.
        public static uint ExecuteSQLSelectCount(string dbWebstoreApp, string sql)
        {
            uint count=0;

            using (WSClient ws = new WSClient(dbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.CommandSql = sql;

                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.PhysicalPartition = p;

                    object res=ws.ExecuteScalar();
                    count+=(uint)((int)res);
                }
            }

            return count;
        }

        // get the total number of physical partitions
        public static int WstPhysicalPartitionCount(string dbWebstoreApp)
        {
            using (WSClient ws = new WSClient(dbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                return ws.PhysicalPartitions;
            }
        }

        // get the logical partition from hash (si_hash_bucket)
        public static int GetHashBucket(string dbWebstoreApp, object hash)
        {
            using (WSClient ws = new WSClient(dbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                SetHashValue(ws, hash);

                return ws.Partition;
            }
        }

        public static void SetHashValue(WSClient ws, object hash)
        {
            Type t = hash.GetType();
            if (t == typeof(ulong))
                ws.SetHashVal((ulong)hash);
            else if (t == typeof(long))
                ws.SetHashVal((long)hash);
            else if (t == typeof(string))
                ws.SetHashVal((string)hash);
            else if (t == typeof(System.Guid))
                ws.SetHashVal((System.Guid)hash);
            else
                throw new UnexpectedTestResultException("Only ulong, long, string, and guid types are supported for hash values.");
        }

        // for speical tables like t_dmp_purchase_transaction_music_details and t_dmp_purchase_transaction_music_items,
        // the hash column is userPuid, but it is not a column in the table, instead it is borrowed from another table, for this
        // case, t_dmp_purchase_transactions table. So we add the hashCol as the second input parameter here
        public static int ExecuteSQLSelect(string dbWebstoreApp, UodbTable dbtable, object hashCol)
        {
            object hash;
            if (hashCol != null)
                hash = hashCol;
            else
                hash = GetHashFromUodbTable(dbtable);
            Global.RO.Debug("Executing UodbTable SELECT: {0}", dbtable.GetSqlSelectStatement());
            string sql = dbtable.GetSqlSelectStatement();

            using (WSClient ws = new WSClient(dbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                if (hash == null)
                    ws.Partition = WstCommand.AnyPartition;
                else
                {
                    SetHashValue(ws, hash);
                }
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    // Read only the first row for now
                    int rowcount = 0;
                    if (myDataReader.Read())
                    {
                        rowcount++;
                        for (int i = 0; i < myDataReader.FieldCount; i++)
                        {
                            string fieldname = myDataReader.GetName(i);
                            object fieldvalue = myDataReader.GetValue(i);
                            dbtable.SetProperty(fieldname, fieldvalue);
                        }
                    }

                    // See if more than 1 row was returned
                    if (rowcount == 1)
                    {
                        while (myDataReader.Read())
                            rowcount++;
                    }

                    myDataReader.Close();
                    return rowcount;
                }
            }
        }

        public static object GetHashFromUodbTable(UodbTable dbtable)
        {
            object hash = null;
            if (dbtable.IsPartitioned)
            {
                // So t_vouchers hashes based on the token hash, which is a byte array.
                // But it doesn't work like the Hasher class expects -- it just uses the
                // first 8 bytes of the byte array as-is.  I don't want to change the
                // behavior of Hasher for binary data in case it would break other things,
                // so we're going to have to special-case the vouchers here. See
                // DbpScriptEngine.cs in dbposter for additional details.
                if (dbtable.TableName == "t_vouchers" || dbtable.TableName == "t_pc_accounts" || dbtable.TableName == "t_vouchers_used")
                {
                    byte[] voucher = (byte[])dbtable.PartitioningValue;
                    hash = BitConverter.ToInt64(voucher, 0);
                }
                else
                {
                    hash = dbtable.PartitioningValue;
                }
            }

            return hash;
        }
    }
}
