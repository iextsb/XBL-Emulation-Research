using System.Collections;
using System.Collections.Generic;

//A simple class to hold a set of MatchSessions.  Uses for this might include ensuring batches of
//sessions are created, deleted, etc.  Sessions are keyed in the hashtable by the ToStringed version
//of SessionIDs.

namespace ServerTestFramework.LiveService.Matchmaking {

    public class MatchSessionSet {
        private Hashtable sessions;

        public MatchSessionSet() {
            sessions = new Hashtable();
        }
        
        //returns a list of all SessionIDs in the hashtable.
        public ArrayList GetSessionIDs() {
            ArrayList allIds = new ArrayList();
            foreach (MatchSession session in sessions.Values) {
                allIds.Add(session.GetSessionID());
            }
            return allIds;
        }
        public void AddSession(MatchSession session) {
            sessions.Add(session.GetSessionID().ToString(), session);
        }
        
        public bool DeleteSession(MatchSession session) {
            return DeleteSession(session.GetSessionID());
        }

        public bool DeleteSession(SessionID id) {
            if (!sessions.ContainsKey(id.ToString())) {
                return false;
            }
            sessions.Remove(id.ToString());
            return true;
        }
        public bool IsEmpty() {
            return (sessions.Count == 0);
        }

    }

}
