/* Events database wrapper class */

using System;
using System.Collections;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Data.SqlTypes;

using ServerTestFramework.Utilities;

using xonline.common.config;

namespace ServerTestFramework.Database
{
    public class EventRecord : Object
    {
        public int      Index;
        public DateTime Time;
        public string   Service;
        public char     Type;
        public int      EventId;
        public string   Server;
        public string   Description;
        public uint     TitleId;
        public uint     Count;

        public override int GetHashCode() 
        {
            return base.GetHashCode();
        }

        public override bool Equals(object er2) 
        {
            object er1 = this;

            if ((null == er1) && (null == er2)) 
            {
                return true;
            }

            if ((null == er1) || (null == er2)) 
            {
                return false;
            }

            if ((er1.GetType() != er2.GetType())) 
            {
                return false;
            }

            EventRecord  record1 = (EventRecord)er1;
            EventRecord  record2 = (EventRecord)er2;

            if (record1.Index != record2.Index) 
            {
                return false;
            }

            if (record1.Time != record2.Time) 
            {
                return false;
            }

            if (record1.Service != record2.Service) 
            {
                return false;
            }

            if (record1.Type != record2.Type) 
            {
                return false;
            }

            if (record1.EventId != record2.EventId) 
            {
                return false;
            }

            if (record1.Server != record2.Server) 
            {
                return false;
            }

            if (record1.Description != record2.Description) 
            {
                return false;
            }

            if (record1.TitleId != record2.TitleId) 
            {
                return false;
            }

            if (record1.Count != record2.Count) 
            {
                return false;
            }

            return true;
        }
    } 

    public class EventCheck 
    {
        public  char    Type;
        public  int     EventId;
        public  string  Description;
        public  bool    Optional;

        public EventCheck(
            char    _Type,
            int     _EventId,
            string  _Description,
            bool    _Optional) 
        {
            Type = _Type;
            EventId = _EventId;
            Description = _Description;
            Optional = _Optional;
        }

        public EventCheck(
            char    _Type,
            int     _EventId,
            string  _Description)
        {
            Type = _Type;
            EventId = _EventId;
            Description = _Description;
            Optional = false;
        }
    }

    /// <summary>
    /// This is a wrapper class for talking to the events database.
    /// </summary>
    public class Events
    {
        SqlConnection _conn;
        string        _serverName;
        object        _readerLock;
        Hashtable     _serviceStartTable;
        Hashtable     _serviceEndTable;

        public Events()
        {
            _readerLock = new object();
            _serviceStartTable = new Hashtable();
            _serviceEndTable = new Hashtable();

            string[] serverNames = Config.GetServerListByInterface(Interface.eventsdb);
            _serverName = serverNames[0];
        }

        public void Close() 
        {
            lock(_readerLock)
            {
                if (IsConnected()) _conn.Close();
            }
        }

        private bool IsConnected()
        {
            return (null != _conn) && (ConnectionState.Closed != _conn.State);
        }

        private void ConnectToServer()
        {
            if (IsConnected()) return;

            try 
            {
                _conn = new SqlConnection("server=" + _serverName + ";database=eventsdb;Integrated Security=SSPI"); 
                _conn.Open();
            } 
            catch(SqlException sqlex)
            {
                throw new DatabaseException(_conn, sqlex);
            }
        }

        public void GetEventsServiceStart(string service)
        {
            string[] services = { service };

            GetEventsServiceStart(services);
        }

        public void GetEventsServiceStart(string[] services)
        {
            // get the latest entry
            ArrayList  recordSet = GetResultSet("select top 1 i_index, dt_time, vc_app, c_type, i_event_id, vc_server, vc_description, i_title_id, i_Count_lastmin from t_events order by i_index desc");

            // map the service and entry
            foreach (string service in services) 
            {
                _serviceStartTable[service] = ((EventRecord) recordSet[0]).Index;
            }
        }

        public void GetEventsServiceEnd(string service)
        {
            string[] services = { service };

            GetEventsServiceEnd(services);
        }

        public void GetEventsServiceEnd(string[] services)
        {
            // get the latest entry
            ArrayList  recordSet = GetResultSet("select top 1 i_index, dt_time, vc_app, c_type, i_event_id, vc_server, vc_description, i_title_id, i_Count_lastmin from t_events order by i_index desc");

            // map the service and entry
            foreach (string service in services) 
            {
                _serviceEndTable[service] = ((EventRecord) recordSet[0]).Index;
            }
        }

        public bool GetEventsServiceCheck(string service, ref ArrayList eventsCheck, ref ArrayList eventsUnexpected) 
        {
            return GetEventsServerCheck(service, "", ref eventsCheck, ref eventsUnexpected);
        }

        public bool GetEventsServerCheck(string service, string server, ref ArrayList eventsCheck, ref ArrayList eventsUnexpected) 
        {
            // eventsUnexpected is the list of unexpected events
            eventsUnexpected = new ArrayList();

            // get all matching events
            ArrayList  eventRecords = GetLatestEventsMatching(0, service, server, (int)_serviceStartTable[service], (int)_serviceEndTable[service]);

            // iterate all entries looking for expected and unexpected events
            foreach (EventRecord eventRecord in eventRecords) 
            {
                // iterate all counts of this entry
                for (int countIndex = 0; countIndex <= eventRecord.Count; countIndex++) 
                {
                    EventCheck  eventFound = null;

                    // look for an expected event
                    foreach (EventCheck eventCheck in eventsCheck) 
                    {
                        if (eventCheck.Type != eventRecord.Type) 
                        {
                            continue;
                        }

                        if (eventCheck.EventId != eventRecord.EventId) 
                        {
                            continue;
                        }

                        if (-1 == eventRecord.Description.IndexOf(eventCheck.Description)) 
                        {
                            continue;
                        }

                        eventFound = eventCheck;
                        break;
                    }

                    if (null == eventFound) 
                    {
                        eventsUnexpected.Add(eventRecord);
                    }
                    else 
                    {
                        eventsCheck.Remove(eventFound);
                    }
                }
            }

            // reset count of any unexpected events
            foreach (EventRecord eventRecord in eventsUnexpected) 
            {
                eventRecord.Count = 0;
            }

            return (0 == eventsCheck.Count) && (0 == eventsUnexpected.Count);
        }

        public ArrayList GetLatestEvents(uint count)
        {
            return GetResultSet("select top " + count + " i_index, dt_time, vc_app, c_type, i_event_id, vc_server, vc_description, i_title_id, i_Count_lastmin from t_events order by i_index desc");
        }

        private ArrayList GetLatestEventsMatching(uint count, string service, string server, int start, int end)
        {
            string query = "";
            string pred = "";

            if (0 < count) 
            {
                query = "select top " + count + " * from t_events";
            }
            else 
            {
                query = "select * from t_events";
            }

            if ("" != service.ToUpper())
            {
                pred = " where vc_app = '" + service + "'";
            }

            if ("" != server.ToUpper())
            {
                if (0 < pred.Length)
                {
                    pred += " and";
                }
                else
                {
                    pred += " where";
                }
                pred += " vc_server = '" + server + "'";
            }

            if (0 < pred.Length) 
            {
                pred += " and";
            }
            else 
            {
                pred += " where";
            }
            pred += " i_index >= '" + start + "'";
            if (0 < end) 
            {
                pred += " and i_index <= '" + end + "'";
            }

            pred += " order by i_index desc";

            return GetResultSet(query + pred);
        }

        public ArrayList GetLatestEventsMatching(uint count, string service, string server, DateTime start, DateTime end)
        {
            string query = "";
            string pred = "";
            SqlDateTime sqlStart = SqlDateTime.MinValue;
            SqlDateTime sqlEnd = SqlDateTime.MaxValue;

            try 
            {
                sqlStart = new SqlDateTime(start);
            }
            catch (SqlTypeException)
            {
                sqlStart = SqlDateTime.MinValue;
            }

            try 
            {
                sqlEnd = new SqlDateTime(end);
            }
            catch (SqlTypeException)
            {
                sqlEnd = SqlDateTime.MaxValue;
            }

            if (0 < count) 
            {
                query = "select top " + count + " * from t_events";
            }
            else 
            {
                query = "select * from t_events";
            }

            if ("" != service.ToUpper())
            {
                pred = " where vc_app = '" + service + "'";
            }

            if ("" != server.ToUpper())
            {
                if (0 < pred.Length)
                {
                    pred += " and";
                }
                else
                {
                    pred += " where";
                }
                pred += " vc_server = '" + server + "'";
            }

            if (0 < pred.Length) 
            {
                pred += " and";
            }
            else 
            {
                pred += " where";
            }
            pred += " dt_time >= '" + sqlStart.ToString() + "'";
            if (SqlDateTime.MinValue < sqlEnd) 
            {
                pred += " and dt_time <= '" + sqlEnd.ToString() + "'";
            }

            pred += " order by i_index desc";

            return GetResultSet(query + pred);
        }

        private ArrayList GetResultSet(string query)
        {
            SqlDataReader reader = null;
            ArrayList results = new ArrayList(128);

            lock(_readerLock)
            {
                try
                {
                    ReadData(query, out reader);

                    while(reader.Read())
                    {
                        EventRecord record = new EventRecord();

                        record.Index       = (int)reader["i_index"];
                        record.Time        = (DateTime)reader["dt_time"];
                        record.Service     = (string)reader["vc_app"];
                        record.Type        = ((string) reader["c_type"])[0];
                        record.EventId     = (DBNull.Value == reader["i_Count_lastmin"]) ? 0 : (int)reader["i_event_id"];
                        record.Server      = (string)reader["vc_server"];
                        record.Description = (string)reader["vc_description"];
                        record.TitleId     = (DBNull.Value == reader["i_title_id"]) ? 0 : (uint)((int)reader["i_title_id"]);
                        record.Count       = (DBNull.Value == reader["i_Count_lastmin"]) ? 0 : (uint)((int)reader["i_Count_lastmin"]);

                        results.Add(record);
                    }
                }
                catch(Exception ex)
                {
                    Global.RO.Warn("Exception occured reading event data: " + ex.ToString());
                }

                if (null != reader) reader.Close();
            }

            return results;
        }

        private void ReadData(string sql, out SqlDataReader reader)
        {
            lock(_readerLock)
            {
                ConnectToServer();

                try
                {
                    SqlCommand command = new SqlCommand(sql, _conn);
                    reader = command.ExecuteReader();

                    if (null == reader)
                    {
                        throw new DatabaseException(_conn, "Execute reader failed");
                    }
                }
                catch(SqlException sqlex)
                {
                    throw new DatabaseException(_conn, sqlex);
                }
            }
        }
    }
}
