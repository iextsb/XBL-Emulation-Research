
using System;

namespace ServerTestFramework.STFLive.Reporting
{

    public abstract class ReportingReferenceObject
    {
        protected string m_InitialServer;
        protected string m_InitialDB;

        public virtual string RunDebugQuery()
        {
            throw new Exception("Reporting Debug Query not defined");
        }
    }

}