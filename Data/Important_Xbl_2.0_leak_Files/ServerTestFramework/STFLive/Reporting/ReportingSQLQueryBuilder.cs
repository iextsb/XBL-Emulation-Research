
using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;

namespace ServerTestFramework.STFLive.Reporting
{

    /// <summary>
    /// Type of query to do against a particular table
    /// </summary>
    public enum ReportingQueryType
    {
        Strict, // All known values passed in will be verified
        Loose,  // Only values marked with attribute [LooseQuery] will be processed
        Individual // Only the first value in the list will be verified
    }

    /// <summary>
    /// Helper class
    /// </summary>
    public class ReportingPair
    {
        // TODO: Column Name/Value pair
    }

    /// <summary>
    /// Runs a query against a Reporting server
    /// 
    /// First deconstructs the query, running a count query first
    /// </summary>
    public class ReportingSQLQueryRunner
    {
        // Functions
        /// <summary>
        /// Order expected (count query then select query
        /// </summary>
        /// <param name="queries">Queries to run against the server</param>
        /// <param name="ReportingServer">Server to hit</param>
        /// <param name="ReportingDB">Database to hit</param>
        /// <param name="count"></param>
        /// <param name="Results">Results and counts from queries</param>
        /// <returns>If there were any errors</returns>
        public static bool RunQuery(List<string> queries, string ReportingServer, string ReportingDB, out int count, out ArrayList Results) // First should query count and should only return results if under a certain amount
        {
            count = 0;
            Results = null;
            //TODO: Open a connection
            foreach (string s in queries)
            {
                StringBuilder sb = new StringBuilder();
                sb.Append(s);
                // TODO: Make sure the query is not a count query to begin with
                sb.Replace("select ", "select count ");
                //TODO: Run String builder query
                //      If too many results are returned
                //         continue; // Don't run the query
            }
            return false;
        }

        public static ArrayList RunDebugQuerySet()
        {
            // TODO: Run strict queries, then loose queries, then individual queries, compile resutls, and spit back an arraylist of strings
            return null;
        }

    }

    /// <summary>
    /// Contains helpful utility functions for building SQL queries
    /// </summary>
    public class ReportingSQLQueryBuilder
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="ReportingTableType"></param>
        /// <param name="KnownValues"></param>
        /// <param name="TypeOfQuery"></param>
        /// <returns></returns>
        public static string BuildQuery(Type ReportingTableType, Queue<ReportingPair> KnownValues, ReportingQueryType TypeOfQuery)
        {
            //TODO: Walk through table type looking for table types
            //      Parse items
            //      "select * from " + table + " where "
            //      if individual
            //           Grab first known value
            //            + column name + " = " + Known Value
            //      if loose
            //         foreach (LooseItem in Parsed Items)
            //             if (LooseItem exists in known values)
            //                + column name + " = " + Known Value + " and "
            //         remove last " and "
            //      if strict
            //         foreach (Item in Parsed Items)
            //             if (Item exists in known values)
            //                + column name + " = " + Known Value + " and "
            return "";
        }

        public static string QueryIndividualValue(Type reportingTable, ReportingPair KnownValue)
        {
            // Call build query with correct parameters
            return "";
        }
        // TODO: Add more helpful functions

    }

    // TODO: Add OLAP Query builder
}