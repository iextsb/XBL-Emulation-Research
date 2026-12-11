using System;
using System.Collections.Generic;
using System.Text;
using ServerTestFramework.Utilities;    

namespace ServerTestFramework.Database
{

    /// <summary>
    /// Represents an easy way to retrieve values from and modify tables in the UODB. 
    /// Intended to represent a single row.
    /// </summary>
    public class UodbTable
    {
        private string _tableName;
        private string _partitionedColumnName;
        private Dictionary<string, object> _properties;
        private Dictionary<string, object> _constraints;

        /// <summary>
        /// The name of the table
        /// </summary>
        public string TableName
        {
            get { return _tableName; }
        }

        /// <summary>
        /// Is this a partitioned or a non-partitioned (mirrored) table?
        /// </summary>
        public bool IsPartitioned
        {
            get { return _partitionedColumnName != null; }
        }

        /// <summary>
        /// Retrieves the value for the partitioned column from the constraints
        /// or properties. This is the value that needs to be hashed on.
        /// </summary>
        public object PartitioningValue
        {
            get
            {
                if (!IsPartitioned) 
                    throw new System.InvalidOperationException("UodbTable " + _tableName + " is not partitioned");
                // Check constraints first, then properties. I think that makes sense.
                if (_constraints.ContainsKey(_partitionedColumnName))
                    return _constraints[_partitionedColumnName];
                if (_properties.ContainsKey(_partitionedColumnName))
                    return _properties[_partitionedColumnName];
                throw new System.ArgumentNullException("Cannot find a value for " + _partitionedColumnName + " in either properties or constraints in UodbTable " + _tableName);
            }
        }

        /// <summary>
        /// Constructor for a non-partitioned (mirrored) database table
        /// </summary>
        /// <param name="tableName">Name of the table, i.e. t_users</param>
        public UodbTable(string tableName)
        {
            _tableName = tableName;
            _partitionedColumnName = null;
            _properties = new Dictionary<string, object>();
            _constraints = new Dictionary<string, object>();
        }
        
        /// <summary>
        /// Constructor for a partitioned database table
        /// </summary>
        /// <param name="tableName">Name of the table, i.e. t_users</param>
        /// <param name="partitionedColumnName">Name of the column this table is partitioned on, i.e. bi_user_puid</param>
        public UodbTable(string tableName, string partitionedColumnName)
        {
            _tableName = tableName;
            _partitionedColumnName = partitionedColumnName;
            _properties = new Dictionary<string, object>();
            _constraints = new Dictionary<string, object>();
        }

        /// <summary>
        /// Add or change a property and its value. A property is a column in the table.
        /// </summary>
        /// <param name="columnName">Name of property (column) to update</param>
        /// <param name="value">New value</param>
        public void SetProperty(string columnName, object value)
        {
            _properties[columnName] = value;
        }

        /// <summary>
        /// Add or change a constraint and its value. A constraint is a column in the
        /// table and is used in the "... WHERE constraints" part of the SQL clause.
        /// </summary>
        /// <param name="columnName">Name of constraint (column) to update</param>
        /// <param name="value">New value</param>
        public void SetConstraint(string columnName, object value)
        {
            _constraints[columnName] = value;
        }

        /// <summary>
        /// Retrieve a value for the column.
        /// </summary>
        /// <param name="columnName">Name of table's column</param>
        /// <returns>Data cell for row/column</returns>
        public object GetProperty(string columnName)
        {
            return _properties[columnName];
        }

        /// <summary>
        /// The SQL UPDATE statement for this dbtable
        /// </summary>
        public string GetSqlUpdateStatement()
        {
            string props = GetProperties();
            string constraints = GetConstraints();

            // Need properties to update, and need constraints so we don't 
            // update the whole table.
            if (props == null || constraints == null)
                throw new System.ArgumentNullException("No constraints or properties set, one or more of each are required for the UPDATE statement in UodbTable " + _tableName);

            return "UPDATE " + _tableName + " SET " + props + " WHERE " + constraints;
        }

        /// <summary>
        /// The SQL SELECT statement for this dbtable
        /// </summary>
        public string GetSqlSelectStatement()
        {
            string constraints = GetConstraints();

            if (constraints == null)
                throw new ArgumentNullException("No constraints set, one or more are required for the SELECT statement in UodbTable " + _tableName);

            return "SELECT * FROM " + _tableName + " WHERE " + constraints;
        }

        /// <summary>
        /// The SQL DELETE statement for this dbtable
        /// </summary>
        public string GetSqlDeleteStatement()
        {
            string constraints = GetConstraints();

            if (constraints == null)
                throw new ArgumentNullException("No constraints set, one or more are required for the DELETE statement in UodbTable " + _tableName);

            return "DELETE FROM " + _tableName + " WHERE " + constraints;
        }

        private string GetProperties()
        {
            return GetKeyValuePairs(_properties, ", ");
        }

        private string GetConstraints()
        {
            return GetKeyValuePairs(_constraints, " AND ");
        }

        private string GetKeyValuePairs(Dictionary<string, object> dictionary, string separator)
        {
            StringBuilder sb = new StringBuilder(200);
            if (dictionary.Count == 0)
            {
                return null;
            }
            int count = 0;
            foreach (KeyValuePair<string, object> kvp in dictionary)
            {
                string value;
                Type t = kvp.Value.GetType();
                if (t == typeof(Byte) ||
                    t == typeof(SByte) ||
                    t == typeof(Int16) ||
                    t == typeof(UInt16) ||
                    t == typeof(Int32) ||
                    t == typeof(UInt32) ||
                    t == typeof(Int64) ||
                    t == typeof(UInt64))
                {
                    value = String.Format("0x{0:X}", kvp.Value);
                }
                else if (t == typeof(string)
                      || t == typeof(DateTime)
                      || t == typeof(TimeSpan))
                {
                    value = "'" + kvp.Value.ToString() + "'";
                }
                else if (t == typeof(Byte[]) ||
                         t == typeof(SByte[]))
                {
                    value = "0x" + Hexer.tohex((byte[])kvp.Value);
                }
                else
                {
                    value = kvp.Value.ToString();
                }

                sb.AppendFormat("{0}={1}{2}",
                    kvp.Key,
                    value,
                    count < dictionary.Count - 1 ? separator : "");
                count++;
            }
            return sb.ToString();
        }

        public override string ToString()
        {
            string props = GetKeyValuePairs(_properties, ", ");
            string constraints = GetKeyValuePairs(_constraints, ", ");
            return String.Join("\n", new string[] {
                IsPartitioned ? 
                    String.Format("[{0}, partitioned on {1}={2}]", _tableName, _partitionedColumnName, PartitioningValue) :
                    String.Format("[{0}, non-partitioned]", _tableName),
                "Properties: " + props,
                "Constraints: " + constraints });
        }

        #region Test method
        public static string Test()
        {
            StringBuilder sb = new StringBuilder(1000);
            UodbTable t;

            sb.AppendLine("\nTesting non-partitioned (+)");
            t = new UodbTable("t_machines");
            t.SetConstraint("bi_machine_puid", 0xFA00000000000001);
            t.SetConstraint("dt_blocked_date", "2006-01-01 00:00:00.000");
            t.SetProperty("dt_blocked_date", "2006-01-01 00:00:00.000");
            t.SetProperty("dt_reset_date", "2006-01-01 00:00:00.000");
            sb.AppendLine(t.ToString());
            sb.AppendLine(t.GetSqlSelectStatement());
            sb.AppendLine(t.GetSqlUpdateStatement());

            sb.AppendLine("\nTesting partitioned (+)");
            t = new UodbTable("t_machines", "bi_machine_puid");
            t.SetConstraint("bi_machine_puid", 0xFA00000000000001);
            t.SetConstraint("dt_blocked_date", "2006-01-01 00:00:00.000");
            t.SetProperty("dt_blocked_date", "2006-01-01 00:00:00.000");
            t.SetProperty("dt_reset_date", "2006-01-01 00:00:00.000");
            sb.AppendLine(t.ToString());
            sb.AppendLine(t.GetSqlSelectStatement());
            sb.AppendLine(t.GetSqlUpdateStatement());

            try
            {
                sb.AppendLine("\nTesting non-partitioned (-)");
                t = new UodbTable("t_machines");
                t.SetProperty("dt_blocked_date", "2006-01-01 00:00:00.000");
                sb.AppendLine(t.ToString());
                sb.AppendLine(t.GetSqlSelectStatement());
                sb.AppendLine(t.GetSqlUpdateStatement());
            }
            catch (Exception e) { sb.AppendLine(e.Message); }

            try
            {
                sb.AppendLine("\nTesting non-partitioned (-)");
                t = new UodbTable("t_machines");
                t.SetConstraint("dt_blocked_date", "2006-01-01 00:00:00.000");
                sb.AppendLine(t.ToString());
                sb.AppendLine(t.GetSqlSelectStatement());
                sb.AppendLine(t.GetSqlUpdateStatement());
            }
            catch (Exception e) { sb.AppendLine(e.Message); }

            try
            {
                sb.AppendLine("\nTesting partitioned (-)");
                t = new UodbTable("t_machines", "bi_machine_puid");
                //t.SetConstraint("bi_machine_puid", 0xFA00000000000001);
                t.SetConstraint("dt_blocked_date", "2006-01-01 00:00:00.000");
                t.SetProperty("dt_blocked_date", "2006-01-01 00:00:00.000");
                t.SetProperty("dt_reset_date", "2006-01-01 00:00:00.000");
                sb.AppendLine(t.ToString());
                sb.AppendLine(t.GetSqlSelectStatement());
                sb.AppendLine(t.GetSqlUpdateStatement());
            }
            catch (Exception e) { sb.AppendLine(e.Message); }

            return sb.ToString();
        }
        #endregion

    }


}
