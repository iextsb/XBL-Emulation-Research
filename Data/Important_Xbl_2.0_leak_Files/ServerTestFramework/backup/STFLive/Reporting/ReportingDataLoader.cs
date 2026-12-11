
using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// A class containing the logic necessary to load data for a particular type of data
    /// </summary>
    public abstract class ReportingDataLoader
    {
        public abstract List<string> GetSupportedDatabases();
        
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public virtual string InjectSingleData()
        {
            return "";
        }

        public virtual string InjectSingleData(ReportingTable TargetTable)
        {
            return "";
        }
    }

}