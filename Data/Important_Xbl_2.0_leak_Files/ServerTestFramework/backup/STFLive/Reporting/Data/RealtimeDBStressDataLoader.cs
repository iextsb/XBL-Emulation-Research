using System;
using System.Collections.Generic;

using System.Data.SqlClient;
using ServerTestFramework.STFLive.Database;

using ServerTestFramework.STFLive.Reporting.Tables;

namespace ServerTestFramework.STFLive.Reporting
{
    /// <summary>
    /// This class contains the logic necessary to load Data objects into the Reporting Realtime Database
    /// or FilterDB databases that feed the Realtime system.
    /// </summary>
    public class RealtimeDBStressDataLoader : ReportingDataLoader
    {
        /// <summary>
        /// UserPuid index - Puid to use in the next data generation
        /// </summary>
        private static string m_MinUserIndex ="";
        private static string m_MaxUserIndex ="";
        private static string m_UserIndex = "";
       
        /// <summary>
        /// Initialize the data index
        /// </summary>
        /// <param name="SeedIndex">Seed value to use</param>
        public string MinUserIndex
        {
            set
            {               
                m_MinUserIndex = value;
                m_UserIndex = value;
            }
            get
            {
                return m_MinUserIndex;
            }
        }
        // Max User index
        public string MaxUserIndex
        {
            set { m_MaxUserIndex = value; }
            get { return m_MaxUserIndex; }
        }


        /// <summary>
        /// Array of titles to use
        /// </summary>
        private static List<string> m_Titles;
        public List<string> Titles
        {
            get { return m_Titles; }
            set { m_Titles = value; }
        }

        /// <summary>
        /// Array of offers to use
        /// </summary>
        private static List<string> m_Offers;
        public List<string> Offers
        {
            get { return m_Offers; }
            set { m_Offers = value; }
        }

       

        /// <summary>
        /// Target table to insert data into
        /// </summary>
        private ReportingTable m_TargetTable;
        public ReportingTable TargetTable
        {
            get { return m_TargetTable; }
            set { m_TargetTable = value; }            
        }

        // Random object for data generation
        private static Random m_Random = new Random();

        /// <summary>
        /// Get the database names supported by this loader object
        /// </summary>
        /// <returns>List of database names</returns>
        public override System.Collections.Generic.List<string> GetSupportedDatabases()
        {
            List<string> retVal = new List<string>(ReportingCommon.Instance.FilterDBs.Count + 1);
            // Return filterDB & RealtimeDB names
            foreach (ReportingDatabase d in ReportingCommon.Instance.FilterDBs)
            {
                retVal.Add(d.DatabaseName);
            }
            retVal.Add(ReportingCommon.Instance.RealtimeDB.DatabaseName);
            return retVal;
        }


        /// <summary>
        /// This method creates a SQL query to add a single row of data into specific tables of a database.
        /// </summary>        
        /// <returns>SQL string to add data</returns>
        public override string InjectSingleData()
        {
            string retVal = "";

            //Initialize random values 
            int nextRandom = m_Random.Next(500000);
            string randomTitle = m_Titles[nextRandom % m_Titles.Count];
            string randomOffer = m_Offers[nextRandom % m_Offers.Count];

            // Create a SQL command based on table type
            switch (m_TargetTable.TableName.ToUpper())
            {
                case "T_SESSION_FACT":  // SESSIONS
                    T_session_fact tempSession = (T_session_fact)m_TargetTable;
                    tempSession.dt_start = new DateRange(1000, 1000);
                    if ((nextRandom % 2) > 0)
                    {
                        retVal = "insert t_session_fact values('" + tempSession.dt_start.dateMax + "', " + nextRandom +
                            ", " + m_UserIndex + ", " + randomTitle + ", " + (1000 + nextRandom)  +  ", " + m_UserIndex + ")";
                    }
                    else
                    {
                        retVal = "insert t_session_fact values('" + tempSession.dt_start.dateMin + "', " + nextRandom +
                         ", " + m_UserIndex + ", " + randomTitle + ", " + (1000 + nextRandom) + ", " + m_UserIndex + ")";
                    }
                    break;
                case "T_PRESENCE_FACT": // PRESENCE
                    T_presence_fact tempPresence = (T_presence_fact)m_TargetTable;
                    tempPresence.dt_start = new DateRange(1000, 1000);
                    if ((nextRandom % 2) > 0)
                    {
                        retVal = "insert t_presence_fact values('" + tempPresence.dt_start.dateMax + "', " + nextRandom + 
                            ", " + m_UserIndex + ", " + m_UserIndex + ", " + randomTitle + ", 192168001001, " + (1000 + nextRandom)  +  ", 1)";
                    }
                    else
                    {
                        retVal = "insert t_presence_fact values('" + tempPresence.dt_start.dateMin + "', " + nextRandom + 
                            ", " + m_UserIndex + ", " + m_UserIndex + ", " + randomTitle + ", 192168001001 , " + (1000 + nextRandom)  +  ", 0)";
                    }
                    
                    break;
                case "T_PURCHASE_FACT": // PURCHASES
                    T_purchase_fact tempPurchase = (T_purchase_fact)m_TargetTable;
                    tempPurchase.dt_when = new DateRange(1000, 1000);
                    if ((nextRandom % 2) > 0)
                    {
                        retVal = "insert t_purchase_fact values('" + tempPurchase.dt_when.dateMax + "', " + m_UserIndex + ", " + m_UserIndex +
                            ", " + ((nextRandom % 3) * 3) + ", " + (nextRandom % 104) + ", 1, " + (nextRandom % 3) + ", " + randomOffer + ", 100, 50)";
                    }
                    else
                    {
                        retVal = "insert t_purchase_fact values('" + tempPurchase.dt_when.dateMin + "', " + m_UserIndex + ", " + m_UserIndex +
                            ", " + ((nextRandom % 3) * 3) + ", " + (nextRandom % 104) + ", 1, " + (nextRandom % 3) + ", " + randomOffer + ", 100, 50)";
                    }
                    
                    break;
                case "T_CONTENT_FACT": // CONTENT
                    T_content_fact tempContent = (T_content_fact)m_TargetTable;
                    tempContent.dt_when = new DateRange(1000, 1000);                    
                    if ((nextRandom % 2) > 0)
                    {
                        retVal = "insert t_content_fact values ('" + tempContent.dt_when.dateMin + "', " + m_UserIndex + ", " + m_UserIndex +
                            ", " + m_UserIndex + ", " + randomTitle + ", " + randomOffer + ", 0x123)";
                    }
                    else
                    {
                        retVal = "insert t_content_fact values ('" + tempContent.dt_when.dateMax + "', " + m_UserIndex + ", " + m_UserIndex +
                            ", " + m_UserIndex + ", " + randomTitle + ", " + randomOffer + ", 0x123)";
                    }

                    break;
                case "T_NEW_ACCOUNT_FACT": // NEW ACCOUNTS
                    T_new_account_fact tempAccount = (T_new_account_fact)m_TargetTable;
                    tempAccount.dt_when = new DateRange(1000, 1000);
                    retVal = "insert t_new_account_fact values('" + tempAccount.dt_when.dateMin + "', " + (nextRandom % 3) + ", " +
                        m_UserIndex + ", " + m_UserIndex + ", 1111, 1111, " + (nextRandom % 104) + ", 1, 1033, -554353576378358, " + nextRandom % 2 + ")";

                    break;
                default:
                    throw new Exception("ERROR: TABLE " + m_TargetTable.TableName + " IS NOT SUPPORTED");                    
            }
            // Increase index
            IncreaseUserDataIndex();

            return retVal;
        }

        /// <summary>
        /// Internal function to increase data index
        /// </summary>
        private void IncreaseUserDataIndex()
        {            
            long temp = 0;
            if (m_UserIndex != "")
            {                
                temp = (long.Parse(m_UserIndex));                
                temp++;
                m_UserIndex = temp.ToString();
                if (m_UserIndex == m_MaxUserIndex)
                {
                    m_UserIndex = m_MinUserIndex;
                }
            }
        }

    } // RealTimeDBDataLoader class
}

