using System;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Runner;
using System.Collections;

namespace ServerTestFramework.Reporting
{
    public class RegDBTestEventListener : TestEventListener
    {
        private RegDB regDB;

        public RegDBTestEventListener(string buildNo, int iterationNo)
        {
            regDB = new RegDB(buildNo, iterationNo);
        }

        public void OnTestEvent(TestEventArgs e)
        {
            if (e.Node==null)
            {
                return;
            }

            if (e.Node.ChildrenCount>0) //only send out leaf node events
            {
                return;
            }

            //hack up the testName into the old suite/group/case, since RegDB doesn't yet understand arbitrary trees.
            string []parts=e.Node.FullName.Split(new char[]{'.'});
            string suiteName="_";
            string groupName="_";
            string caseName="_";
            if (parts.Length>=1) suiteName=parts[0];
            if (parts.Length>=2) groupName=parts[1];
            if (parts.Length>=3) caseName=parts[2];
            for (int i=3; i<parts.Length; ++i)
                caseName+="."+parts[i];

            int bugId=e.BugID;

            //
            try
            {
                switch(e.Action)
                {
                    case TestAction.Start:
                        regDB.Start(suiteName, groupName, caseName, e.Details, bugId);
                        break;
                    case TestAction.Pass:
                        regDB.Pass(suiteName, groupName, caseName, e.Details, bugId);
                        break;
                    case TestAction.Fail: case TestAction.PreFail: case TestAction.PostFail:
                        regDB.Fail(suiteName, groupName, caseName, e.Details, bugId);
                        break;
                }
            }
            catch (Exception ex)
            {
                Global.RO.Warn(e.Node.FullName + ": Failed to log test event to regression DB: " + ex.Message);
            }
        }
    }
}

