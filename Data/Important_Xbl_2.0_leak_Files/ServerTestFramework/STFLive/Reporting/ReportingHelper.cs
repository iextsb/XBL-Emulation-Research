using System;
using System.Data;
using System.Data.SqlClient;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Xml;

// Common Reporting Helper functions

namespace ServerTestFramework.STFLive.Reporting
{
    public class ReportingHelper
    {
        public static Report Log = new Report("ReportingHelper");

        //
        //  Classes
        //

        /// <summary>
        /// ColumnInfo 
        /// </summary>
        public class ColumnInfo
        {
            public string _szColumnName;
            public object _obj;
            public Type _tt;
            public bool _bKey;

            public ColumnInfo(string sCol, object obj, Type tt) 
            {
                _szColumnName=sCol; 
                _obj = obj; 
                _tt =tt;
            }
        }

        //
        //  Functions
        //

        /// <summary>
        /// fn_get_i_time 
        /// </summary>
        public static int fn_get_i_time(DateTime dt)
        {
            int iTime = dt.Hour*10000000+dt.Minute*100000+dt.Second*1000+dt.Millisecond;

            return iTime;
        }

        /// <summary>
        /// fn_get_dt_time 
        /// </summary>
        public static DateTime fn_get_dt_datetime(int iDate, int iTime)
        {
            DateTime dtDate = new DateTime(iDate / 10000, (iDate / 100) % 100, iDate % 100, iTime / 10000000, (iTime / 100000) % 100000, (iTime / 1000) % 1000, iTime % 1000);

            return dtDate;
        }

        /// <summary>
        /// fn_get_i_date 
        /// </summary>
        public static int fn_get_i_date(DateTime dt)
        {
            int iDate = dt.Year*10000+dt.Month*100+dt.Day;

            return iDate;
        }

        /// <summary>
        /// fn_get_dt_date 
        /// </summary>
        public static DateTime fn_get_dt_date(int iDate)
        {
            DateTime dtDate = new DateTime(iDate / 10000, (iDate / 100) % 100, iDate % 100);

            return dtDate;
        }

        /// <summary>
        /// API to get single row from a table
        /// </summary>
        /// <param name="sProvider"> SQLDataProvider </param>
        /// <param name="szTable"></param>
        /// <returns> SqlDataReader </returns>
        public static SqlDataReader GetTopContent(SqlConnection Connection, string szTable)  
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;
            cmd.CommandText = string.Format("SELECT top 1 * FROM [{0}]", szTable);
            SqlDataReader reader = null;
            reader = cmd.ExecuteReader();

            return reader;
        }

           /// <summary>
        /// API to get single row from a table
        /// </summary>
        /// <param name="sProvider"> SQLDataProvider </param>
        /// <param name="szTable"></param>
        /// <returns> SqlDataReader </returns>
        public static NameValueCollection GetTopContent(ReportingDatabase Database, string szTable)
        {            
            NameValueCollection result = new NameValueCollection();
            // Iterate through reader
            SqlConnection Connection = new SqlConnection(string.Format("Integrated Security=SSPI;Initial Catalog={0};server={1}", Database.DatabaseName, Database.ComponentName));
            Connection.Open();
            SqlDataReader reader = GetTopContent(Connection, szTable);
            while (reader.Read())
            {              
                // Scroll through each column in reader
                for (int i = 0; i < reader.FieldCount; i++)
                {                    
                   
                   result.Add(reader.GetName(i), reader.GetValue(i).ToString());
                   
                }
            }
            if (reader != null)
            {
                reader.Close();
            }
            reader = null;
            Connection.Close();
            Connection = null;
            return result;
        }

        /// <summary>
        /// API to get single row from a table with conditions
        /// </summary>
        /// <param name="sProvider"> SQLDataProvider </param>
        /// <param name="szTable"></param>
        /// <param name="aList"> ArrayList of ColumnInfo </param>
        /// <returns> SqlDataReader </returns>
        public static SqlDataReader GetContent(SqlConnection Connection, string szTable, ArrayList aList)  
        {
            SqlCommand cmd;

            cmd = new SqlCommand();
            cmd.Connection = Connection;
            cmd.CommandType = CommandType.Text;

            string query = string.Format("SELECT top 1 * FROM [{0}]  ", szTable);
            
            for(int ii=0; ii<aList.Count; ii++)
            {
                ColumnInfo td = (ColumnInfo)aList[ii];
                
                if(ii == 0)
                    query += string.Format(" WHERE ");
                else
                    query += string.Format(" AND ");

                if(td._tt.ToString() == "System.String")
                {
                        query += string.Format(" {0} = '{1}'", td._szColumnName,  ((string)td._obj).Replace("'","''"));
                }
                else if(td._tt.ToString()  == "System.Boolean"|| td._tt.ToString()  == "System.Guid" )
                {
                        query += string.Format(" {0} = '{1}'", td._szColumnName,  td._obj);
                }
                else
                {
                        query += string.Format(" {0} = {1}", td._szColumnName,  td._obj);
                }
            }

            cmd.CommandText = query;
            SqlDataReader reader = null;
            try
            {
                reader = cmd.ExecuteReader();
            }
            catch(System.Data.SqlClient.SqlException e)
            {
                Log.Warn(e.Message);
                Log.Warn(query);
            }

            return reader;
        }

        /// <summary>
        /// CompareSingleRow 
        /// Compare a row in two tables column by column
        /// Currently it only cares about Byte, Int16, Int32, Int64, Boolean and String type
        /// </summary>
        public static bool CompareSingleRow(ArrayList sArrayList, ArrayList tArrayList)
        {
            bool bResult = true;
            
            for(int ii=0; ii<sArrayList.Count; ii++)
            {
                ColumnInfo std = (ColumnInfo)sArrayList[ii];
                ColumnInfo ttd = (ColumnInfo)tArrayList[ii];

                Log.Info("Comparing {0}...", std._szColumnName);
                
                if(std._szColumnName != ttd._szColumnName)
                {
                    Log.Warn("_szColumnNames are different : {0} : {1}", std._szColumnName, ttd._szColumnName);
                    bResult = false;
                    continue;
                }
                if(std._tt != ttd._tt)
                {
                    Log.Warn("Types are different : {0} : {1}", std._tt.ToString(), ttd._tt.ToString());
                    bResult = false;
                    continue;
                }

                bool bSame=true;
                
                if(std._tt.ToString() == "System.Byte")
                    bSame = ((System.Byte)std._obj == (System.Byte)ttd._obj);
                else if(std._tt.ToString() == "System.String")
                    bSame = ((System.String)std._obj == (System.String)ttd._obj);
                else if(std._tt.ToString() == "System.Int64")
                    bSame = ((System.Int64)std._obj == (System.Int64)ttd._obj);
                else if(std._tt.ToString() == "System.Int32")
                    bSame = ((System.Int32)std._obj == (System.Int32)ttd._obj);
                else if(std._tt.ToString() == "System.Int16")
                    bSame = ((System.Int16)std._obj == (System.Int16)ttd._obj);
                else if(std._tt.ToString() == "System.Boolean")
                    bSame = ((System.Boolean)std._obj == (System.Boolean)ttd._obj);
                else if(std._tt.ToString() == "System.Guid")
                    bSame = ((System.Guid)std._obj == (System.Guid)ttd._obj);
                else if(std._tt.ToString() == "System.Decimal")
                    bSame = ((System.Decimal)std._obj == (System.Decimal)ttd._obj);
                    
                if(bSame)
                {
                    Log.Info("Values are same : {0} : {1}", std._obj.ToString(), ttd._obj.ToString());
                }
                else
                {
                    Log.Warn("Values are different : {0} : {1}", std._obj.ToString(), ttd._obj.ToString());
                    bResult = false;
                }
            }

            return bResult;
        }


        /// <summary>
        /// FillColumnInfo 
        /// </summary>
        public static ArrayList FillColumnInfo(SqlDataReader sReader)
        {
            ArrayList   sArrayList = new ArrayList();

            for(int ii=0; ii<sReader.FieldCount; ii++)
            {
                string sCol = sReader.GetName(ii);
                object obj = sReader.GetValue(ii);
                Type tt = obj.GetType();

                // Removing columns hard to compare  from the list
                // Adding Hack to remove npdb:t_game_config:xml_config from comparing list since its type is ntext but tt returns string
                if(tt.ToString() == "System.DateTime" || tt.ToString() == "System.Byte[]" || tt.ToString() == "System.DBNull" || sCol == "xml_config")
                    continue;
                    
                ReportingHelper.ColumnInfo td = new ReportingHelper.ColumnInfo(sCol, obj, tt);
                sArrayList.Add(td);
            }

            return sArrayList;
        }
                
        /// <summary>
        /// GetArgumentString 
        /// </summary>
        public static string GetArgumentString(XmlDocument doc, string szTag)
        {
            XmlNodeList elemList = doc.GetElementsByTagName(szTag);
            if(elemList.Count != 1)
                throw new Exception("Num of " + szTag + " in xml is " + elemList.Count);

            return elemList[0].InnerXml;
        }

        /// <summary>
        /// GetArgumentInt 
        /// </summary>
        public static int GetArgumentInt(XmlDocument doc, string szTag)
        {
            XmlNodeList elemList = doc.GetElementsByTagName(szTag);
            if(elemList.Count != 1)
                throw new Exception("Num of " + szTag + " in xml is " + elemList.Count);

            return Int32.Parse(elemList[0].InnerXml);
        }

        /// <summary>
        /// GetArgumentBool 
        /// </summary>
        public static bool GetArgumentBool(XmlDocument doc, string szTag)
        {
            XmlNodeList elemList = doc.GetElementsByTagName(szTag);
            if(elemList.Count != 1)
                throw new Exception("Num of " + szTag + " in xml is " + elemList.Count);

            if(elemList[0].InnerXml.Equals("0"))
                return false;
            else
                return true;
        }




        /// <summary>
        /// Compare if two collections are equal. They are considered equal if they have the same number
        /// of objects and all objects from Data1 are present in Data2
        /// </summary>
        /// <param name="Data1">First Name/Value Collection</param>
        /// <param name="Data2">Second Name/Value Collection</param>
        /// <returns>True if the 2 sets of data are equal. False for everything else</returns>
        public static bool CollectionCompare_Equal(NameValueCollection Data1, NameValueCollection Data2)
        {
            // Parameter check
            if (Data1 == null || Data2 == null)
            {
                return false;
            }
            if (Data1.Count == 0 || Data2.Count == 0)
            {
                return false;
            }
            // Check that they have the same amount of records
            if (Data1.Count != Data2.Count)
            {
                return false;
            }
            // If the sets have the same length and all data from Data1 is present in Data2, then they are equal
            return CollectionCompare_DataPresent(Data1, Data2);
        }


        /// <summary>
        /// Compare if two collections are different. They are considered different if they have the different number
        /// of objects or objects from Data1 are not present in Data2
        /// </summary>
        /// <param name="Data1">First Name/Value Collection</param>
        /// <param name="Data2">Second Name/Value Collection</param>
        /// <returns>True if the 2 sets of data are different. False for everything else</returns>
        public static bool CollectionCompare_Different(NameValueCollection Data1, NameValueCollection Data2)
        {
            // Parameter check
            if (Data1 == null || Data2 == null)
            {
                return false;
            }
            if (Data1.Count == 0 || Data2.Count == 0)
            {
                return false;
            }
            // If the sets have different lenghts then they are different
            if (Data1.Count != Data2.Count)
            {
                return true;
            }
            // If the sets have the same length, and data from Data1 is NOT PRESENT in Data2, then they are different
            return !CollectionCompare_DataPresent(Data1, Data2);
        }

        /// <summary>
        /// Compare the values of a collection against each other to find if any are repeated
        /// </summary>
        /// <param name="Data1">Name/Value Collection</param>
        /// <returns>True if the set of data has repeated values. False for everything else</returns>
        public static bool CollectionNoRepeatedValues(NameValueCollection Data1)
        {
            // Parameter check
            if (Data1 == null)
            {
                return false;
            }
            if (Data1.Count == 0)
            {
                return false;
            }
            // Loop through all the values in the collection
            for (int currentValue = 0; currentValue < Data1.Count; currentValue++)
            {
                // Loop through all the keys in the collection
                for (int currentKey = 0; currentKey < Data1.AllKeys.Length; currentKey++)
                {
                    // Skip comparison if keys and values match
                    if (currentKey == currentValue)
                    {
                        continue;
                    }
                    // If the value is found for another key, then return true
                    if (Data1.Get(currentValue) == Data1.Get(Data1.GetKey(currentKey)))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// Compare if all the elements from Data1 are present in Data2. Note that this DOES NOT mean they are equal
        /// </summary>
        /// <param name="Data1">First Name/Value Collection</param>
        /// <param name="Data2">Second Name/Value Collection</param>
        /// <returns>True if ALL elements from Data1 are present in Data2 (This does not mean that Data1 = Data2)</returns>
        public static bool CollectionCompare_DataPresent(NameValueCollection Data1, NameValueCollection Data2)
        {
            // Parameter check
            if (Data1 == null || Data2 == null)
            {
                return false;
            }
            if (Data1.Count == 0 || Data2.Count == 0)
            {
                return false;
            }

            // Loop through Data1
            for (int i = 0; i < Data1.Count; i++)
            {
                for (int j = 0; j < Data2.Count; j++)
                {
                    try
                    {
                        // If the element from Data1 is found in Data2 then continue to the next Data1 element
                        if (Convert.ToDouble(Data1.Get(i)) == Convert.ToDouble(Data2.Get(j)))
                        {
                            break;
                        }
                    }
                    catch (FormatException) // This means data is not numeric
                    {
                        // If any of the elements of Data1 are not in Data2, return false                    
                        if (Data1.Get(i) == Data2.Get(j))
                        {
                            break;
                        }
                    }
                    // If any of the elements of Data1 are not in Data2, return false
                    if (j == (Data2.Count - 1))
                    {
                        return false;
                    }
                }
            }

            return true;
        }



    }//class ReportingHelper

    // Table Definitions    
    public class DateRange
    {
        public string dateMin;
        public string dateMax;
        public int minDelta;
        public int maxDelta;

        /// <summary>
        /// Constructor for DateRange. Set dateMin and dateMax values.
        /// </summary>        
        /// <param name="minus">Delta to subtract from current time in seconds</param>
        /// <param name="plus">Delta to add to current time in seconds</param>
        public DateRange(int minus, int plus)
        {
            minDelta = minus;
            maxDelta = plus;
            Reset();
        }
                /// <summary>
        /// Constructor for DateRange. Set dateMin and dateMax values.
        /// </summary>
        /// <param name="Seed">Initial Time</param>
        /// <param name="minus">Delta to subtract from current time in seconds</param>
        /// <param name="plus">Delta to add to current time in seconds</param>
        public DateRange(DateTime Seed, int minus, int plus)
        {
            minDelta = minus;
            maxDelta = plus;
            Reset(Seed);
        }

        /// <summary>
        /// Recenters the date range around the current time.
        /// </summary>
        public void Reset()
        {
            DateTime dtNow = DateTime.Now;
            dateMin = dtNow.AddSeconds(minDelta * (-1)).ToString("MM/dd/yyyy HH:mm:ss.fff");
            dateMax = dtNow.AddSeconds(maxDelta).ToString("MM/dd/yyyy HH:mm:ss.fff");
        }
        /// <summary>
        /// Recenters the date range around the time in 'Seed'
        /// </summary>
        public void Reset(DateTime Seed)
        {
            DateTime dtNow = Seed;
            dateMin = dtNow.AddSeconds(minDelta * (-1)).ToString("MM/dd/yyyy HH:mm:ss.fff");
            dateMax = dtNow.AddSeconds(maxDelta).ToString("MM/dd/yyyy HH:mm:ss.fff");
        }
    }


    /// <summary>
    /// Basic Reporting Ref object test class
    /// </summary>
    public class TestRefObject : ReportingReferenceObject
    {
        private string m_Query = "";
        public string DebugQuery
        {
            set { m_Query = value; }
            get { return m_Query; }
        }

        /// <summary>
        /// Return RefObject Debug Query
        /// </summary>
        /// <returns></returns>
        public override string RunDebugQuery()
        {
            return m_Query;
        }
    }//class TestRefObject
    
}
