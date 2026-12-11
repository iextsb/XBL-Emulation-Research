using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections;
using System.Collections.Specialized;


using ServerTestFramework.STFLive.Database;
namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// 
    /// </summary>
    public class DailyProcessing_GameUsage_Verification : ReportingVerification
    {
        public static Report Log = new Report("DailyProcessing_GameUsage_Verification");
        
        protected ReportingDB _rdb;        
        protected DateTime _dtStart;
        protected DateTime _dtEnd;
        protected int _iStart;
        protected int _iEnd;

    /// <summary>
    /// 
    /// </summary>
        public DailyProcessing_GameUsage_Verification(ReportingDB rdb, DateTime dtStart, DateTime dtEnd) 
        {
            _rdb = rdb;
            _dtStart = dtStart;
            _dtEnd = dtEnd;
            _iStart = ReportingHelper.fn_get_i_date(_dtStart);
            _iEnd = ReportingHelper.fn_get_i_date(_dtEnd);
        }

/*
        /// <summary>
        /// 
        /// </summary>
        protected bool VerifyPresenceSingle()
        {
            bool bReturn = true;
            long biUserPuid;
            int     iResult;

            try
            {
                //string szStagingTable = string.Format("t_presence_fact_{0}", szReplicationProvider);
                
                // Find a row from staging table
                SqlCommand Cmd = new SqlCommand();
                Cmd.Connection = _rdb.Connection;
                Cmd.CommandType = CommandType.Text;

                Cmd.CommandText   = string.Format("select bi_user_puid from v_presence_fact where dt_start >= '{0}' and dt_start < '{1}'",  _dtStart, _dtEnd);
                Object obj = Cmd.ExecuteScalar ();

                if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                    throw new NoReturnedRowException(string.Format("No such data in v_presence_fact"));

                biUserPuid = (long) obj;

                // Verify the same row is in final fact table
                Cmd.CommandText   = string.Format("select count(*) from t_rdb_presence_fact where i_date = {0} and bi_user_puid = {1}", _iStart, biUserPuid);
                iResult = (int) Cmd.ExecuteScalar ();

                if(iResult == 0)                
                    throw new NoReturnedRowException(string.Format("No such data in t_rdb_presence_fact"));

                bReturn = true;
            }
            catch(NoReturnedRowException)
            {
                bReturn = false;
            }
            
            return bReturn;            
        }
*/
        /// <summary>
        /// 
        /// </summary>
        protected bool VerifyFactTableSingle(string szTablePart, string szKeyMember)
        {
            bool bReturn = true;
            //long biUserPuid;
            int     iResult;

            try
            {
                // Find a row from staging table
                SqlCommand Cmd = new SqlCommand();
                Cmd.Connection = _rdb.Connection;
                Cmd.CommandType = CommandType.Text;

                if(szTablePart == "content_fact")
                    Cmd.CommandText   = string.Format("select {0} from v_{1} where dt_when >= '{2}' and dt_when < '{3}' and i_title_id <> 0",  szKeyMember, "content_fact", _dtStart, _dtEnd);
                else if(szTablePart == "content_xbox360_fact")
                    Cmd.CommandText   = string.Format("select {0} from v_{1} where dt_when >= '{2}' and dt_when < '{3}' and i_title_id = 0",  szKeyMember, "content_fact", _dtStart, _dtEnd);
                else if(szTablePart == "presence_fact" || szTablePart == "session_fact")
                    Cmd.CommandText   = string.Format("select {0} from v_{1} where dt_start >= '{2}' and dt_start < '{3}'",  szKeyMember, szTablePart, _dtStart, _dtEnd);
                else
                    Cmd.CommandText   = string.Format("select {0} from v_{1} where dt_when >= '{2}' and dt_when < '{3}'",  szKeyMember, szTablePart, _dtStart, _dtEnd);

                Object obj = Cmd.ExecuteScalar ();

                if(obj == null )
                //if(Object.ReferenceEquals(obj.GetType(),DBNull.Value.GetType()) )
                {
                    Log.Warn(string.Format("No data in v_{0} on {1}", szTablePart, _dtStart) );
                    throw new NoReturnedRowException();
                }

                //biUserPuid = (long) obj;

                // Verify the same row is in final fact table
                Cmd.CommandText   = string.Format("select count(*) from t_rdb_{0} where i_date = {1} and bi_user_puid = {2}", szTablePart, _iStart, obj);
                iResult = (int) Cmd.ExecuteScalar ();

                if(iResult == 0)                
                {
                    Log.Warn(string.Format("No data in t_rdb_{0} where i_date = {1} and bi_user_puid = {2}", szTablePart, _iStart, obj) );
                    throw new NoReturnedRowException();
                }

                Log.Info(string.Format("VerifyFactTableSingle for t_rdb_{0} passed", szTablePart) );
                bReturn = true;
            }
            catch(NoReturnedRowException)
            {
                Log.Warn(string.Format("VerifyFactTableSingle for t_rdb_{0} failed", szTablePart) );
                bReturn = false;
            }
            
            return bReturn;            
        }

        public class NoReturnedRowException : Exception
        {
            public NoReturnedRowException() : base() {}
        }

    }

    /// <summary>
    /// 
    /// </summary>
    public class DailyProcessing_GameUsage_Verification_BVT : DailyProcessing_GameUsage_Verification
    {
        public DailyProcessing_GameUsage_Verification_BVT(ReportingDB rdb, DateTime dtStart, DateTime dtEnd) : base(rdb,  dtStart, dtEnd) {}

        public bool Verify()
        {
            bool bReturn = true, bResult;
            Hashtable basicKeyInTable = new Hashtable();

            basicKeyInTable.Add("content_fact", "bi_user_puid");
            basicKeyInTable.Add("content_xbox360_fact", "bi_user_puid");
            basicKeyInTable.Add("guest_fact", "bi_user_puid");
            basicKeyInTable.Add("migrate_account_fact", "bi_user_puid");
            basicKeyInTable.Add("new_account_fact", "bi_user_puid");
            basicKeyInTable.Add("presence_fact", "bi_user_puid");
            basicKeyInTable.Add("provision_fact", "bi_user_puid");
            basicKeyInTable.Add("purchase_fact", "bi_user_puid");
            basicKeyInTable.Add("session_fact", "bi_user_puid");
            basicKeyInTable.Add("elite_migration_fact", "bi_user_puid");

            ICollection szTables = basicKeyInTable.Keys;

            foreach(string szTable in szTables)
            {
                bResult = VerifyFactTableSingle(szTable, (string)basicKeyInTable[szTable]);
                if(bResult == false)
                    bReturn = false;
            }

            return bReturn;
        }
    }
    
}
