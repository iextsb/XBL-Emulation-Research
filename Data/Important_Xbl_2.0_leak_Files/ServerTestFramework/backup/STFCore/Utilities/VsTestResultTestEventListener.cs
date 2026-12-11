using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Runner;
using System.Collections.Generic;
using System.Xml;

namespace ServerTestFramework
{
    public class VsTestResultTestEventListener: TestEventListener
    {
        public VsTestResultTestEventListener()
        {
        }

        public VsTestResultTestEventListener(string fileName)
        {
            overrideFileName=fileName;
        }

        public string RunDescription=null; //goes into the TestSettings.Deployment.Description node of the result file

        public void OnTestEvent(TestEventArgs evt)
        {
            lock (eventLock)
            {
                if (evt.Action==TestAction.StartAll)
                {
                    //Reset everything
                    topLevelNodes=new List<TestNode>();
                    hasMagicTopLevelNode=false;
                    unitTestIds=new Dictionary<string, System.Guid>();
                    testListIds=new Dictionary<string, System.Guid>();
                    executionIds=new Dictionary<string, System.Guid>();
                    outcomeCounts=new Dictionary<string, int>();
                    startTime=System.DateTime.UtcNow;
                }
                else if (evt.Action==TestAction.StopAll)
                {
                    try
                    {
                        GenerateTrxFile();
                    }
                    catch (System.Exception e)
                    {
                        CoreGlobal.RO.Fatal("Unexpected exception generating .trx file:\n"+e);
                    }
                }
                else if (evt.Action==TestAction.Start || evt.Action==TestAction.PreStart)
                {
                    //If we see a top-level node, remember it for later use
                    if (evt.Node.Parent==null)
                    {
                        if (!topLevelNodes.Contains(evt.Node))
                        {
                            topLevelNodes.Add(evt.Node);
                        }
                    }
                }
            }
        }

        private void GenerateTrxFile()
        {
            System.DateTime startGenTime=System.DateTime.UtcNow;

            //Decide on a filename
            string fileName="FuncOutput\\"+StringUtils.MakeDeliminatorSeparatedList(topLevelNodes, "-", TestNodeStringer);
            fileName+="_"+startTime.ToString("yyyy-MM-dd-HHmm+ss")+".trx";
            if (overrideFileName!=null)
            {
                fileName=overrideFileName;
            }
            else
            {
                System.IO.Directory.CreateDirectory("FuncOutput");
            }

            if (topLevelNodes.Count!=0)
            {
                //build the xml document
                XmlDocument xmlDoc=new XmlDocument();

                //Outter TestRun tag
                XmlNode xmlTestRun=xmlDoc.CreateElement("TestRun", XMLNS); //without this namespace set, vs refuses to load the file
                xmlDoc.AppendChild(xmlTestRun);

                SetAttributeValue(xmlTestRun, "id", System.Guid.NewGuid().ToString());
                SetAttributeValue(xmlTestRun, "name", StringUtils.MakeDeliminatorSeparatedList(topLevelNodes, "-", TestNodeStringer));
                SetAttributeValue(xmlTestRun, "runUser", GetCurrentUser());

                //TestSettings tag inside TestRun
                XmlNode xmlTestSettings=xmlDoc.CreateElement("TestSettings", XMLNS);
                xmlTestRun.AppendChild(xmlTestSettings);

                SetAttributeValue(xmlTestSettings, "id", System.Guid.NewGuid().ToString());
                SetAttributeValue(xmlTestSettings, "name", "STF");

                //Deployment tag inside TestSettings
                XmlNode xmlTestSettingsDeployment=xmlDoc.CreateElement("Deployment", XMLNS);
                xmlTestSettings.AppendChild(xmlTestSettingsDeployment);

                SetAttributeValue(xmlTestSettingsDeployment, "runDeploymentRoot", System.IO.Directory.GetCurrentDirectory());

                //Description tag inside TestSettings
                if (RunDescription!=null)
                {
                    XmlNode xmlTestSettingsDescription=xmlDoc.CreateElement("Description", XMLNS);
                    xmlTestSettingsDescription.InnerXml=FilterAndEscapeString(RunDescription);
                    xmlTestSettings.AppendChild(xmlTestSettingsDescription);
                }

                //Times tag inside TestRun
                XmlNode xmlTimes=xmlDoc.CreateElement("Times", XMLNS);
                xmlTestRun.AppendChild(xmlTimes);

                SetAttributeValue(xmlTimes, "creation", startTime.ToString());
                SetAttributeValue(xmlTimes, "start", startTime.ToString());
                SetAttributeValue(xmlTimes, "finish", System.DateTime.UtcNow.ToString());

                //Add the test details
                GenerateTrxXmlTestDefinitions(xmlDoc, xmlTestRun);
                GenerateTrxXmlTestLists(xmlDoc, xmlTestRun);
                GenerateTrxXmlTestEntries(xmlDoc, xmlTestRun);
                GenerateTrxXmlResults(xmlDoc, xmlTestRun);
                GenerateTrxXmlResultSummary(xmlDoc, xmlTestRun);

                //write to file
                XmlWriterSettings xmlWriterSettings=new XmlWriterSettings();
                xmlWriterSettings.Indent=true;
                xmlWriterSettings.IndentChars="    ";

                using (XmlWriter xmlWriter=XmlWriter.Create(fileName, xmlWriterSettings))
                {
                    xmlDoc.WriteTo(xmlWriter);
                }

                System.DateTime endGenTime=System.DateTime.UtcNow;
                CoreGlobal.RO.Debug(fileName+" generated in "+(endGenTime-startGenTime).TotalSeconds+" seconds.");
            }
        }

        private void GenerateTrxXmlResultSummary(XmlDocument xmlDoc, XmlNode xmlTestRun)
        {
            FunctionalSchedulerNodeData overallFunctionalData=GetOverallResults();

            //ResultSummary tag inside TestRun
            XmlNode xmlResultSummary=xmlDoc.CreateElement("ResultSummary", XMLNS);
            xmlTestRun.AppendChild(xmlResultSummary);

            SetAttributeValue(xmlResultSummary, "outcome", TranslateFunctionalSchedulerDataToVsTestOutcome(overallFunctionalData));

            //Counters tag inside ResultSummary
            XmlNode xmlResultSummaryCounters=xmlDoc.CreateElement("Counters", XMLNS);
            xmlResultSummary.AppendChild(xmlResultSummaryCounters);

            int total=0;
            int executed=0;
            if (outcomeCounts.ContainsKey("Failed"))
            {
                total+=outcomeCounts["Failed"];
                executed+=outcomeCounts["Failed"];
                SetAttributeValue(xmlResultSummaryCounters, "failed", outcomeCounts["Failed"]);
            }
            if (outcomeCounts.ContainsKey("Timeout"))
            {
                total+=outcomeCounts["Timeout"];
                executed+=outcomeCounts["Timeout"];
                SetAttributeValue(xmlResultSummaryCounters, "timeout", outcomeCounts["Timeout"]);
            }
            if (outcomeCounts.ContainsKey("Inconclusive"))
            {
                total+=outcomeCounts["Inconclusive"];
                executed+=outcomeCounts["Inconclusive"];
                SetAttributeValue(xmlResultSummaryCounters, "inconclusive", outcomeCounts["Inconclusive"]);
            }
            if (outcomeCounts.ContainsKey("NotExecuted"))
            {
                total+=outcomeCounts["NotExecuted"];
                SetAttributeValue(xmlResultSummaryCounters, "notExecuted", outcomeCounts["NotExecuted"]);
            }
            if (outcomeCounts.ContainsKey("Warning"))
            {
                total+=outcomeCounts["Warning"];
                executed+=outcomeCounts["Warning"];
                SetAttributeValue(xmlResultSummaryCounters, "warning", outcomeCounts["Warning"]);
            }
            if (outcomeCounts.ContainsKey("Passed"))
            {
                total+=outcomeCounts["Passed"];
                executed+=outcomeCounts["Passed"];
                SetAttributeValue(xmlResultSummaryCounters, "passed", outcomeCounts["Passed"]);
            }

            SetAttributeValue(xmlResultSummaryCounters, "executed", executed);
            SetAttributeValue(xmlResultSummaryCounters, "total", total);

            //It would be nice to store STF's actual scheduler data counters for reference.  The only place I can find to do this is in the value attribute of Counters, which doesn't have any obvious meaning.  VS2010 seems to accept any string there, so for now we'll use it.
            XmlNode xmlResultSummaryStfCounters=xmlDoc.CreateElement("StfCounters", "STF");

            SetAttributeValue(xmlResultSummaryStfCounters, "NumberPassed", overallFunctionalData.NumberPassed);
            SetAttributeValue(xmlResultSummaryStfCounters, "NumberFailed", overallFunctionalData.NumberFailed);
            SetAttributeValue(xmlResultSummaryStfCounters, "NumberFailedWithBug", overallFunctionalData.NumberFailedWithBug);
            SetAttributeValue(xmlResultSummaryStfCounters, "NumberSkipped", overallFunctionalData.NumberSkipped);
            SetAttributeValue(xmlResultSummaryStfCounters, "NumberPreFailed", overallFunctionalData.NumberPreFailed);
            SetAttributeValue(xmlResultSummaryStfCounters, "NumberPostFailed", overallFunctionalData.NumberPostFailed);
            SetAttributeValue(xmlResultSummaryStfCounters, "NumberTimeOutFailed", overallFunctionalData.NumberTimeOutFailed);
            SetAttributeValue(xmlResultSummaryStfCounters, "NumberTotal", overallFunctionalData.NumberTotal);

            SetAttributeValue(xmlResultSummaryCounters, "value", xmlResultSummaryStfCounters.OuterXml.Replace("\"", ""));
        }

        private void GenerateTrxXmlTestDefinitions(XmlDocument xmlDoc, XmlNode xmlTestRun)
        {
            //TestDefinitions tag inside TestRun
            XmlNode xmlTestDefinitions=xmlDoc.CreateElement("TestDefinitions", XMLNS);
            xmlTestRun.AppendChild(xmlTestDefinitions);

            foreach (TestNode node in topLevelNodes)
            {
                FindTestNodeLeavesAndWriteTrxUnitTestEntry(xmlDoc, xmlTestDefinitions, node);
            }
        }

        private void FindTestNodeLeavesAndWriteTrxUnitTestEntry(XmlDocument xmlDoc, XmlNode xmlTestDefinitions, TestNode node)
        {
            if (node.FunctionalData==null || node.FunctionalData.SchedulerData==null)
            {
                return;
            }

            if (node.ChildrenCount==0) //leaf
            {
                WriteTrxUnitTestEntry(xmlDoc, xmlTestDefinitions, node);
            }
            else
            {
                foreach (TestNode child in node.Children)
                {
                    FindTestNodeLeavesAndWriteTrxUnitTestEntry(xmlDoc, xmlTestDefinitions, child);
                }
            }
        }

        private void WriteTrxUnitTestEntry(XmlDocument xmlDoc, XmlNode xmlTestDefinitions, TestNode node)
        {
            //generate and store some ids
            System.Guid testId=TestNodeToPersistantGuid(node);
            System.Guid executionId=System.Guid.NewGuid();

            unitTestIds.Add(node.FullName, testId);
            executionIds.Add(node.FullName, executionId);

            //
            XmlNode xmlUnitTest=xmlDoc.CreateElement("UnitTest", XMLNS);
            xmlTestDefinitions.AppendChild(xmlUnitTest);

            SetAttributeValue(xmlUnitTest, "name", FilterAndEscapeString(node.Name));
            SetAttributeValue(xmlUnitTest, "id", testId.ToString());

            //Description from test node
            if (node.Desc!=null && node.Desc.Length>0)
            {
                XmlNode xmlUnitTestDescription=xmlDoc.CreateElement("Description", XMLNS);
                xmlUnitTestDescription.InnerXml=FilterAndEscapeString(node.Desc);
                xmlUnitTest.AppendChild(xmlUnitTestDescription);
            }

            //Owner tags from test node
            Dictionary<string, NodeTaggingData.ValueSet> nearestTrunkTags=node.TaggingData.GetNearestTrunkTags();
            if (nearestTrunkTags.ContainsKey("Owner"))
            {
                XmlNode xmlUnitTestOwners=xmlDoc.CreateElement("Owners", XMLNS);
                xmlUnitTest.AppendChild(xmlUnitTestOwners);

                //vstst.xsd has a comment saying that multiple owners are not allowed, so we will put them in a comma separated list instead
                XmlNode xmlUnitTestOwner=xmlDoc.CreateElement("Owner", XMLNS);
                xmlUnitTestOwners.AppendChild(xmlUnitTestOwner);

                string ownerListString=StringUtils.MakeCommaSeparatedList(nearestTrunkTags["Owner"]);

                SetAttributeValue(xmlUnitTestOwner, "name", FilterAndEscapeString(ownerListString));
            }

            //Priority tags from test node
            if (nearestTrunkTags.ContainsKey("Priority"))
            {
                NodeTaggingData.ValueSet priorities=nearestTrunkTags["Priority"];
                if (priorities.Count==1)
                {
                    int priorityInt=int.MaxValue;
                    if (int.TryParse(priorities[0].ToString(), out priorityInt))
                    {
                        SetAttributeValue(xmlUnitTest, "priority", priorityInt.ToString());
                    }
                }
            }

            //Execution id
            XmlNode xmlUnitTestExecution=xmlDoc.CreateElement("Execution", XMLNS);
            xmlUnitTest.AppendChild(xmlUnitTestExecution);

            SetAttributeValue(xmlUnitTestExecution, "id", executionId.ToString());

            //Useless to us but the xsd requires it to be present
            XmlNode xmlUnitTestTestMethod=xmlDoc.CreateElement("TestMethod", XMLNS);
            xmlUnitTest.AppendChild(xmlUnitTestTestMethod);

            SetAttributeValue(xmlUnitTestTestMethod, "codeBase", "");
            SetAttributeValue(xmlUnitTestTestMethod, "className", "");
            SetAttributeValue(xmlUnitTestTestMethod, "name", FilterAndEscapeString(node.FullName)); //may as well stick something handy in here
        }

        private void GenerateTrxXmlTestLists(XmlDocument xmlDoc, XmlNode xmlTestRun)
        {
            //TestLists tag inside TestRun
            XmlNode xmlTestLists=xmlDoc.CreateElement("TestLists", XMLNS);
            xmlTestRun.AppendChild(xmlTestLists);

            //If we have multiple top-level nodes with the functional results, create a dummy node to hold them since vstest requires one top-level group
            int numTops=0;
            TestNode top=null;
            foreach (TestNode node in topLevelNodes)
            {
                if (node.FunctionalData!=null && node.FunctionalData.SchedulerData!=null)
                {
                    ++numTops;
                    top=node;
                }
            }

            if (numTops==0)
            {
                return;
            }

            //Add the magic required top-node
            XmlNode xmlTestListMagicTop=xmlDoc.CreateElement("TestList", XMLNS);
            xmlTestLists.AppendChild(xmlTestListMagicTop);

            if (numTops>1)
            {
                hasMagicTopLevelNode=true;

                SetAttributeValue(xmlTestListMagicTop, "name", "Multiple Suites");
                SetAttributeValue(xmlTestListMagicTop, "id", VSTEST_TOP_LEVEL_GUID.ToString());

                foreach (TestNode node in topLevelNodes)
                {
                    FindTestNodeGroupsAndWriteTrxTestListEntry(xmlDoc, xmlTestLists, node);
                }
            }
            else if (numTops==1)
            {
                SetAttributeValue(xmlTestListMagicTop, "name", FilterAndEscapeString(top.FullName));
                SetAttributeValue(xmlTestListMagicTop, "id", VSTEST_TOP_LEVEL_GUID.ToString());

                testListIds.Add(top.FullName, VSTEST_TOP_LEVEL_GUID);

                FindTestNodeGroupsAndWriteTrxTestListEntry(xmlDoc, xmlTestLists, top);
            }
        }

        private void FindTestNodeGroupsAndWriteTrxTestListEntry(XmlDocument xmlDoc, XmlNode xmlTestLists, TestNode node)
        {
            if (node.FunctionalData==null || node.FunctionalData.SchedulerData==null || node.ChildrenCount==0)
            {
                return;
            }

            //Add me
            if ((node.Parent==null && hasMagicTopLevelNode) || node.Parent!=null)
            {
                System.Guid groupGuid=TestNodeToPersistantGuid(node);
                testListIds.Add(node.FullName, groupGuid);

                System.Guid parentGuid;
                if (node.Parent==null && hasMagicTopLevelNode)
                {
                    parentGuid=VSTEST_TOP_LEVEL_GUID;
                }
                else
                {
                    parentGuid=testListIds[node.Parent.FullName];
                }

                XmlNode tl=xmlDoc.CreateElement("TestList", XMLNS);
                xmlTestLists.AppendChild(tl);

                SetAttributeValue(tl, "name", FilterAndEscapeString(node.FullName));
                SetAttributeValue(tl, "id", groupGuid.ToString());
                SetAttributeValue(tl, "parentListId", parentGuid.ToString());

                //Description from test node
                if (node.Desc!=null && node.Desc.Length>0)
                {
                    XmlNode xmlTestListDescription=xmlDoc.CreateElement("Description", XMLNS);
                    xmlTestListDescription.InnerXml=FilterAndEscapeString(node.Desc);
                    tl.AppendChild(xmlTestListDescription);
                }
            }

            //Add children
            foreach (TestNode child in node.Children)
            {
                FindTestNodeGroupsAndWriteTrxTestListEntry(xmlDoc, xmlTestLists, child);
            }
        }

        private void GenerateTrxXmlTestEntries(XmlDocument xmlDoc, XmlNode xmlTestRun)
        {
            //TestEntries tag inside TestRun
            XmlNode xmlTestEntries=xmlDoc.CreateElement("TestEntries", XMLNS);
            xmlTestRun.AppendChild(xmlTestEntries);

            foreach (TestNode child in topLevelNodes)
            {
                FindTestNodeLeavesAndWriteTrxTestEntry(xmlDoc, xmlTestEntries, child);
            }
        }

        private void FindTestNodeLeavesAndWriteTrxTestEntry(XmlDocument xmlDoc, XmlNode xmlTestEntries, TestNode node)
        {
            if (node.FunctionalData==null || node.FunctionalData.SchedulerData==null)
            {
                return;
            }

            if (node.ChildrenCount==0 && node.Parent!=null)
            {
                XmlNode te=xmlDoc.CreateElement("TestEntry", XMLNS);
                xmlTestEntries.AppendChild(te);

                SetAttributeValue(te, "testId", unitTestIds[node.FullName].ToString());
                SetAttributeValue(te, "executionId", executionIds[node.FullName].ToString());
                SetAttributeValue(te, "testListId", testListIds[node.Parent.FullName].ToString());
            }

            foreach (TestNode child in node.Children)
            {
                FindTestNodeLeavesAndWriteTrxTestEntry(xmlDoc, xmlTestEntries, child);
            }
        }

        private void GenerateTrxXmlResults(XmlDocument xmlDoc, XmlNode xmlTestRun)
        {
            //Results tag inside TestRun
            XmlNode xmlResults=xmlDoc.CreateElement("Results", XMLNS);
            xmlTestRun.AppendChild(xmlResults);

            foreach (TestNode child in topLevelNodes)
            {
                FindTestNodeLeavesAndWriteTrxResults(xmlDoc, xmlResults, child);
            }
        }

        private void FindTestNodeLeavesAndWriteTrxResults(XmlDocument xmlDoc, XmlNode xmlResults, TestNode node)
        {
            if (node.FunctionalData==null || node.FunctionalData.SchedulerData==null)
            {
                return;
            }

            if (node.ChildrenCount==0)
            {
                XmlNode utr=xmlDoc.CreateElement("UnitTestResult", XMLNS);
                xmlResults.AppendChild(utr);

                SetAttributeValue(utr, "testName", FilterAndEscapeString(node.FullName));
                SetAttributeValue(utr, "testType", VSTEST_TEST_TYPE_GUID.ToString());
                SetAttributeValue(utr, "testId", unitTestIds[node.FullName].ToString());
                SetAttributeValue(utr, "executionId", executionIds[node.FullName].ToString());
                SetAttributeValue(utr, "testListId", testListIds[node.Parent.FullName].ToString());
                SetAttributeValue(utr, "computerName", FilterAndEscapeString(GetMachineName()));
                SetAttributeValue(utr, "startTime", node.FunctionalData.SchedulerData.StartTime.ToString());
                SetAttributeValue(utr, "endTime", node.FunctionalData.SchedulerData.EndTime.ToString());
                SetAttributeValue(utr, "duration", (node.FunctionalData.SchedulerData.EndTime-node.FunctionalData.SchedulerData.StartTime).ToString());
                string outcome=TranslateFunctionalSchedulerDataToVsTestOutcome(node.FunctionalData.SchedulerData);
                CountOutcome(outcome);
                SetAttributeValue(utr, "outcome", outcome);

                if (node.FunctionalData.SchedulerData.RunException!=null)
                {
                    XmlNode utrOutput=xmlDoc.CreateElement("Output", XMLNS);
                    utr.AppendChild(utrOutput);

                    XmlNode utrOutputException=xmlDoc.CreateElement("Exception", XMLNS);
                    utrOutputException.InnerXml=FilterAndEscapeString(node.FunctionalData.SchedulerData.RunException.ToString());
                    utrOutput.AppendChild(utrOutputException);
                }
            }
            else //group node
            {
                //VsTest doesn't seem to have the concept of a group's setup failing, so we will translate that into every child node that is marked as enabled as being Inconclusive
                if (node.FunctionalData.SchedulerData.NumberTotal==0 && node.FunctionalData.SchedulerData.NumberPreFailed>0)
                {
                    string escapedExceptionText=null;
                    if (node.FunctionalData.SchedulerData.RunException!=null)
                    {
                        escapedExceptionText=FilterAndEscapeString(node.FunctionalData.SchedulerData.RunException.ToString());
                    }

                    foreach (TestNode child in node.Children)
                    {
                        FindTestNodeLeavesAndWriteTrxResultsAsSpecificOutcomeForAllEnabledNodes(xmlDoc, xmlResults, child, "Inconclusive", escapedExceptionText);
                    }

                    return; //don't write normal results for children in this case
                }
            }

            foreach (TestNode child in node.Children)
            {
                FindTestNodeLeavesAndWriteTrxResults(xmlDoc, xmlResults, child);
            }
        }

        private void FindTestNodeLeavesAndWriteTrxResultsAsSpecificOutcomeForAllEnabledNodes(XmlDocument xmlDoc, XmlNode xmlResults, TestNode node, string outcome, string escapedExceptionText)
        {
            if (node.FunctionalData==null || node.FunctionalData.SchedulerData==null || !node.FunctionalData.Enabled || node.FunctionalData.Ignored)
            {
                return;
            }

            if (node.ChildrenCount==0)
            {
                XmlNode utr=xmlDoc.CreateElement("UnitTestResult", XMLNS);
                xmlResults.AppendChild(utr);

                SetAttributeValue(utr, "testName", FilterAndEscapeString(node.FullName));
                SetAttributeValue(utr, "testType", VSTEST_TEST_TYPE_GUID.ToString());
                SetAttributeValue(utr, "testId", unitTestIds[node.FullName].ToString());
                SetAttributeValue(utr, "executionId", executionIds[node.FullName].ToString());
                SetAttributeValue(utr, "testListId", testListIds[node.Parent.FullName].ToString());
                SetAttributeValue(utr, "computerName", FilterAndEscapeString(GetMachineName()));
                SetAttributeValue(utr, "startTime", node.FunctionalData.SchedulerData.StartTime.ToString());
                SetAttributeValue(utr, "endTime", node.FunctionalData.SchedulerData.EndTime.ToString());
                SetAttributeValue(utr, "duration", (node.FunctionalData.SchedulerData.EndTime-node.FunctionalData.SchedulerData.StartTime).ToString());
                CountOutcome(outcome);
                SetAttributeValue(utr, "outcome", outcome);

                if (escapedExceptionText!=null)
                {
                    XmlNode utrOutput=xmlDoc.CreateElement("Output", XMLNS);
                    utr.AppendChild(utrOutput);

                    XmlNode utrOutputException=xmlDoc.CreateElement("Exception", XMLNS);
                    utrOutputException.InnerXml=escapedExceptionText;
                    utrOutput.AppendChild(utrOutputException);
                }
            }

            foreach (TestNode child in node.Children)
            {
                FindTestNodeLeavesAndWriteTrxResultsAsSpecificOutcomeForAllEnabledNodes(xmlDoc, xmlResults, child, outcome, escapedExceptionText);
            }
        }

        private string GetCurrentUser()
        {
            try
            {
                return System.Security.Principal.WindowsIdentity.GetCurrent().Name;
            }
            catch
            {
                return "Unknown";
            }
        }

        private string GetMachineName()
        {
            try
            {
                return System.Environment.MachineName;
            }
            catch
            {
                return "Unknown";
            }
        }

        private FunctionalSchedulerNodeData GetOverallResults()
        {
            //STF supports multiple top-level nodes.  VsTest does not.  So combine the results from all top-level nodes into one result set.
            FunctionalSchedulerNodeData fnd=new FunctionalSchedulerNodeData();
            fnd.RunResult=TEST_RESULTS.NOT_EXECUTED;
            fnd.StartTime=System.DateTime.MaxValue;
            fnd.EndTime=System.DateTime.MinValue;

            foreach (TestNode node in topLevelNodes)
            {
                if (node.FunctionalData==null || node.FunctionalData.SchedulerData==null)
                {
                    continue;
                }

                //run result
                if (fnd.RunResult==TEST_RESULTS.NOT_EXECUTED)
                {
                    fnd.RunResult=node.FunctionalData.SchedulerData.RunResult;
                }

                if (node.FunctionalData.SchedulerData.RunResult==TEST_RESULTS.FAILED)
                {
                    fnd.RunResult=TEST_RESULTS.FAILED;
                }

                //time stamps
                if (node.FunctionalData.SchedulerData.StartTime<fnd.StartTime)
                {
                    fnd.StartTime=node.FunctionalData.SchedulerData.StartTime;
                }

                if (node.FunctionalData.SchedulerData.EndTime>fnd.EndTime)
                {
                    fnd.EndTime=node.FunctionalData.SchedulerData.EndTime;
                }

                fnd.TotalTime+=node.FunctionalData.SchedulerData.TotalTime;

                //counts
                fnd.NumberPassed+=node.FunctionalData.SchedulerData.NumberPassed;
                fnd.NumberFailed+=node.FunctionalData.SchedulerData.NumberFailed;
                fnd.NumberFailedWithBug+=node.FunctionalData.SchedulerData.NumberFailedWithBug;
                fnd.NumberSkipped+=node.FunctionalData.SchedulerData.NumberSkipped;
                fnd.NumberPreFailed+=node.FunctionalData.SchedulerData.NumberPreFailed;
                fnd.NumberPostFailed+=node.FunctionalData.SchedulerData.NumberPostFailed;
                fnd.NumberPostFailed+=node.FunctionalData.SchedulerData.NumberPostFailed;
                fnd.NumberTimeOutFailed+=node.FunctionalData.SchedulerData.NumberTimeOutFailed;
                fnd.NumberTotal+=node.FunctionalData.SchedulerData.NumberTotal;

                //exception... we have to pick one even though there could be multiple
                if (fnd.RunException==null && node.FunctionalData.SchedulerData.RunException!=null)
                {
                    fnd.RunException=node.FunctionalData.SchedulerData.RunException;
                }
            }

            return fnd;
        }

        private string TranslateFunctionalSchedulerDataToVsTestOutcome(FunctionalSchedulerNodeData fnd)
        {
            if (fnd.RunResult==TEST_RESULTS.NOT_EXECUTED || fnd.NumberTotal==0)
            {
                if (fnd.NumberPreFailed==0)
                {
                    return "NotExecuted";
                }
                else
                {
                    return "Inconclusive";
                }
            }
            else if (fnd.NumberTotal==1) //leaf node
            {
                if (fnd.NumberPreFailed>0)
                {
                    return "Inconclusive";
                }
                else if (fnd.NumberTimeOutFailed>0)
                {
                    return "Timeout";
                }
                else if (fnd.NumberFailed>0)
                {
                    if (fnd.NumberFailedWithBug>0)
                    {
                        return "Warning";
                    }
                    else
                    {
                        return "Failed";
                    }
                }
                else if (fnd.NumberPassed>0)
                {
                    if (fnd.NumberPostFailed>0)
                    {
                        return "Warning";
                    }
                    else
                    {
                        return "Passed";
                    }
                }
                else
                {
                    throw new System.Exception("This should never be hit (leaf).");
                }
            }
            else //group node
            {
                if (fnd.NumberPreFailed>0 && fnd.NumberTimeOutFailed==0 && fnd.NumberFailed==0 && fnd.NumberPassed==0)
                {
                    return "Inconclusive";
                }
                else if (fnd.NumberTimeOutFailed>0 && fnd.NumberFailed==0 && fnd.NumberPassed==0)
                {
                    return "Timeout";
                }
                else if (fnd.NumberFailed>0)
                {
                    if (fnd.NumberFailedWithBug==fnd.NumberFailed)
                    {
                        return "Warning";
                    }
                    else
                    {
                        return "Failed";
                    }
                }
                else if (fnd.NumberPassed>0)
                {
                    if (fnd.NumberPostFailed>0)
                    {
                        return "Warning";
                    }
                    else
                    {
                        return "Passed";
                    }
                }
                else
                {
                    throw new System.Exception("This should never be hit (group).");
                }
            }
        }

        private void CountOutcome(string outcome)
        {
            if (!outcomeCounts.ContainsKey(outcome))
            {
                outcomeCounts[outcome]=0;
            }

            ++outcomeCounts[outcome];
        }

        private static void SetAttributeValue(XmlNode node, string name, int value)
        {
            SetAttributeValue(node, name, value.ToString());
        }

        private static void SetAttributeValue(XmlNode node, string name, string value)
        {
            XmlAttribute attr=node.Attributes[name];
            if (attr==null)
            {
                attr=node.OwnerDocument.CreateAttribute(name);
                node.Attributes.Append(attr);
            }
            attr.Value=value;
        }

        private static string TestNodeStringer(object o)
        {
            TestNode node=o as TestNode;
            if (node!=null)
            {
                return node.Name;
            }
            else if (o!=null)
            {
                return o.ToString();
            }
            else
            {
                return "";
            }
        }

        private static string FilterAndEscapeString(string orig)
        {
            System.Text.StringBuilder sbFiltered=new System.Text.StringBuilder(orig.Length);
            foreach (char c in orig)
            {
                if ((c>=32 && c<=126) || c=='\t' || c=='\n' || c=='\r')
                {
                    sbFiltered.Append(c);
                }
                else
                {
                    sbFiltered.Append(' ');
                }
            }

            return System.Security.SecurityElement.Escape(sbFiltered.ToString());
        }

        private static System.Guid TestNodeToPersistantGuid(TestNode node)
        {
            byte []hash=sha1Hasher.ComputeHash(System.Text.Encoding.Unicode.GetBytes(node.FullName));
            byte []truncatedHash=new byte[16];
            System.Array.Copy(hash, truncatedHash, 16);
            return new System.Guid(truncatedHash);
        }

        private static System.Security.Cryptography.HashAlgorithm sha1Hasher=new System.Security.Cryptography.SHA1CryptoServiceProvider(); 

        private object eventLock=new object();
        private System.DateTime startTime;
        private string overrideFileName=null;
        private List<TestNode> topLevelNodes;
        private bool hasMagicTopLevelNode;
        private Dictionary<string, System.Guid> unitTestIds=null;
        private Dictionary<string, System.Guid> testListIds=null;
        private Dictionary<string, System.Guid> executionIds=null;
        private Dictionary<string, int> outcomeCounts=null;

        private static readonly string XMLNS="http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
        private static readonly System.Guid VSTEST_TOP_LEVEL_GUID=new System.Guid("19431567-8539-422a-85d7-44ee4e166bda");
        public static readonly System.Guid VSTEST_TEST_TYPE_GUID=new System.Guid("13cdc9d9-ddb5-4fa4-a97d-d965ccfc6d4b");
    }
}


