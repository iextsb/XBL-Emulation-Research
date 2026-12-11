using System;
using ServerTestFramework.LiveService;


namespace ServerTestFramework.LiveService.Matchmaking
{
    public class MatchPartUtil {
        const long DEFAULT_TYPE = Constants.X_ATTRIBUTE_GAME_TYPE_RANKED;
        
        const long DEFAULT_FIRST_MODE = Constants.CONTEXT_GAME_MODE_MODEA;
        const long DEFAULT_SECOND_MODE = Constants.CONTEXT_GAME_MODE_MODEB;

        public const uint DEFAULT_TITLEID = Constants.XENON_PARTITIONED_TITLE;

        public static MatchSession CreateGenericSession(string name) {
            return CreateGenericSession(name, DEFAULT_TYPE, DEFAULT_FIRST_MODE); //this is the
                                                                   //default in XRL2CreateUpdateSession.cs
        }
        
        //generic form that takes a starting type and mode as well.
        public static MatchSession CreateGenericSession(string name, long type, long mode) {
            return CreateGenericSession(name, type, mode, DEFAULT_TITLEID);
        }

        //super-generic form that takes titleid too.  Should be used rarely, as partitioning tests
        //should use the partitioning title.
        public static MatchSession CreateGenericSession(string name, long type, long mode, uint titleid) {
            // create a session with no custom attributes first
            uint titleID = titleid;
            MatchSession testSession = new MatchSession(false);
            testSession.TitleID = titleID;
            //let's add an attribute we expect no one else to have, so we can ID this session later
            testSession.UpdateAttrib(new XRLXeAttribParam(Constants.X_ATTRIBUTE_HOST_NAME, 
                                                          new XRLXeStringValue(name)),
                                     false); //Don't update!  Wait till creation.
            //set the initial type
            testSession.UpdateAttrib(new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_TYPE,
                                                          new XRLXeIntValue(type)),
                                     false); //Don't update!  Wait till creation.
            //set the initial mode.
            testSession.UpdateAttrib(new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_MODE,
                                                          new XRLXeIntValue(mode)),
                                     false); //Don't update!  Wait till creation.
            if (!testSession.Create()) { //now create.
                throw new Exception("Error on creating an ordinary session!  Err Msg:" + 
                                    testSession.GetErrorMsg());
            }
            return testSession;
        }

        //Create a breadcrumbed session.  This will have started on the server for mode A and moved
        //to the server for mode B.
        public static MatchSession CreateBreadcrumbedSession(string name) {
            return CreateBreadcrumbedSession(name, DEFAULT_TYPE, DEFAULT_FIRST_MODE, DEFAULT_SECOND_MODE);
        }

        //more generic form that can take any two modes.
        public static MatchSession CreateBreadcrumbedSession(string name, long type, long firstMode, long secondMode) {
            MatchSession testSession = CreateGenericSession(name, type, firstMode);
            if (! testSession.UpdateAttrib(new XRLXeAttribParam(Constants.X_ATTRIBUTE_GAME_MODE, 
                                                                new XRLXeIntValue(secondMode)))) {
                throw new Exception("Could not create a breadcrumbed session!  Update of game mode failed!");
            }
            return testSession;

        }

        //verify that a session is present, on the correct server, and can be found through
        //appropriate calls.
        public static bool PositiveVerify(MatchSession testSession) {
            bool success = true;
            success = MatchUtil.VerifySearchByID(testSession) && success;
            success = MatchUtil.VerifySearchByQuery(testSession) && success;
            success = MatchUtil.VerifyServerAndPartitionInfo(testSession) && success;

            return success;
        }

        //Like PostiveVerify, but it retries the query search multiple times.  This is
        //for round-robining verifies, because standard sessions get thrown on multiple servers.
        public static bool PositiveVerifyAndRetryQuery(MatchSession testSession) {
            bool success = true;
            success = MatchUtil.VerifySearchByID(testSession) && success;
            success = MatchUtil.VerifyServerAndPartitionInfo(testSession) && success;
            bool foundByQuery = false;
            for (int i=0; i<5; i++) {
                Global.RO.Info("Searching by query, attempt " + i + ".  Round-robining through servers to hit the session.  Errors can be ignored while retrying.");
                if (MatchUtil.VerifySearchByQuery(testSession)) {
                    foundByQuery = true;
                    break;
                }
            }
            return success && foundByQuery;
        }


        //verify a session is not present.
        public static bool NegativeVerify(MatchSession testSession) {
            bool success = true;
            success = MatchUtil.VerifySessionNotPresent(testSession) && success;
            return success;
        }
        
    }
}
