using System;
using System.Collections.Generic;
using System.Text;

using ServerTestFramework.STFLive.Reporting;

namespace ServerTestFramework.STFLive.Reporting.Reports
{
    public class MarketRedeemedContentTitleOffer : XBLReport
    {
        /// <summary>
        /// What server you are dealing with
        /// </summary>
        public override ReportingMachines ComponentType
        {
            get { return ReportingMachines.Rosetta; }
        }
        /// <summary>
        /// The name of the server you are dealing with
        /// </summary>
        public override string ComponentName
        {
            get { return ReportingCommon.Instance.ReportingIIS.ComponentName; }
        }

        /// <summary>
        /// Path to report in ReportingService
        /// </summary>
        private string m_ReportPath = "/XBOX Live New Portal/Marketplace Reports/Marketplace Redeemed Content by Title and Offer";
        public override string ReportPath
        {
            get { return m_ReportPath; }
        }

        /// <summary>
        /// Queries the ReportingService to get the parameters for this Report.
        /// </summary>
        /// <returns>A list of Report Parameter Names</returns>
        public override List<string> GetReportParameters()
        {
            return base.GetReportParameters();
        }

        /// <summary>
        /// Verifies that data represented within the reference object is present in this Report
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObject">Object whose data needs verifying</param>
        /// <returns>Description of what was verified</returns>
        public override string Verify(ReportingReferenceObject refObject)
        {
            return "";
        }


        /// <summary>
        /// Verifies that ALL data represented within the reference object container is present in this Report
        /// Throws an exception if verification fails
        /// </summary>
        /// <param name="refObjectContainer">Object whose data needs verifying</param>
        /// <returns>Description fo what was verified</returns>
        public override string Verify(ReportingReferenceObjectContainer refObjectContainer)
        {
            return "";
        }



    }
}
