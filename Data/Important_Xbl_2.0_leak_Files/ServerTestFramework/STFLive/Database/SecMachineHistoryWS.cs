using System;
using System.Collections;
using System.Text;
using System.Transactions;
using Microsoft.Webstore.WstClient;

using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.protocol;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Billing;
using System.Collections.Generic;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Interfaces with the SecUserHistory WebStore - taking into account partitioned tables
    /// </summary>
    public class SecMachineHistoryWS
    {
        public static String WebstoreApp
        {
            get { return ConfigUtil.SecMachineHistoryWebstoreApp; }
        }

        /// <summary>
        /// Execute a SQL Scalar statment that returns a single value using Webstore
        /// </summary>
        /// <param name="sql">The scalar SQL statement to execute</param>
        /// <param name="hash">The object to use as the Webstore hash value, or null to set AnyPartition</param>
        /// <returns>The result of the select statement</returns>
        public static object ExecuteSQLScalar(string sql, object hash)
        {
            return WebstoreDB.ExecuteSQLScalar(WebstoreApp, sql, hash);
        }

        /// <summary>
        /// Execute a SQL WRITEONLY command using Webstore
        /// </summary>
        /// <param name="sql">The scalar SQL statement to execute</param>
        /// <param name="hash">The object to use as the Webstore hash value, or null to set AllPhysicalPartitions</param>
        /// <returns>The number of affected rows</returns>
        public static int ExecuteSQLNonQuery(string sql, object hash)
        {
            return WebstoreDB.ExecuteSQLNonQuery(WebstoreApp, sql, hash);
        }

        /// <summary>
        /// Execute a SQL select count command using Webstore.
        /// </summary>
        /// <param name="sql">The SQL count statement to execute</param>
        /// <returns>The number sum of the counts across each partition</returns>
        public static uint ExecuteSQLSelectCount(string sql)
        {
            return WebstoreDB.ExecuteSQLSelectCount(WebstoreApp, sql);
        }

        /// <summary>
        /// Get the total number of physical partitions
        /// </summary>
        /// <returns>The total number of physical partitions</returns>
        public static int WstPhysicalPartitionCount()
        {
            return WebstoreDB.WstPhysicalPartitionCount(WebstoreApp);
        }

        /// <summary>
        /// Get the logical partition from a given hash object(si_hash_bucket)
        /// </summary>
        /// <param name="hash">The object to get the Webstore Hash Bucket for.</param>
        /// <returns>The webstore hash bucket for the given object</returns>
        public static int GetHashBucket(object hash)
        {
            return WebstoreDB.GetHashBucket(WebstoreApp, hash);
        }
    }
}
