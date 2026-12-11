using System;
using System.Collections.Generic;
using System.Text;

using ServerTestFramework.STFLive.Database;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// Abstract class for Xbox Live Report objects. Each object will map to a specific report
    /// </summary>
    public abstract class XBLReport
    {
        /// <summary>
        /// What server you are dealing with
        /// </summary>
        public virtual ReportingMachines ComponentType
        {
            get { return ReportingMachines.Uninitialized; }
        }
        /// <summary>
        /// The name of the server you are dealing with
        /// </summary>
        public virtual string ComponentName
        {
            get { return "Uninitialized"; }
        }

        /// <summary>
        /// Path to report in ReportingService
        /// </summary>
        public abstract string ReportPath
        {
            get;
        }

        /// <summary>
        /// Queries the ReportingService to get the parameters for this Report.
        /// </summary>
        /// <returns>A list of Report Parameter Names</returns>
        public virtual List<string> GetReportParameters()
        {
            // Get common instance
            ReportingCommon rcommon = ReportingCommon.Instance;
            return ((ReportingIIS)rcommon.ReportingIIS).GetReportParameters(ReportPath);            
        }

        /// <summary>
        /// Verifies that data represented within the reference object is present in this Report
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObject">Object whose data needs verifying</param>
        /// <returns>Description of what was verified</returns>
        public abstract string Verify(ReportingReferenceObject refObject);
        
        /// <summary>
        /// Verifies that ALL data represented within the reference object container is present in this Report
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObjectContainer">Object whose data needs verifying</param>
        /// <returns>Description fo what was verified</returns>
        public abstract string Verify(ReportingReferenceObjectContainer refObjectContainer);

    }
}
