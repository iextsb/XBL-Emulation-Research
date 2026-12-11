using System.Collections.Generic;
using System.Windows.Forms;
using System.Xml;
using System.IO;
using System.Threading;
using System;

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.Runner
{
    /// <summary> Current state of the scheduler. </summary>
    public enum StressSchedulerStage
    {
        NotStarted,
        Running
    };

    /// <summary>
    /// Interface for stress test schedulers.
    /// </summary>
    public interface StressTestScheduler
    {
        /// <summary>
        /// Called to set up the scheduler.
        /// </summary>
        void Initialize(StfXmlDoc config, StressJobList jobListReference, StressSettingsCommon initialCommonSettings);

        /// <summary>
        /// Shuts down the scheduler.
        /// </summary>
        void Shutdown();

        /// <summary>
        /// This call will block and run tests and block until someone calls Stop.
        /// </summary>
        void Run();

        /// <summary>
        /// Stop running tests.
        /// </summary>
        void Stop();

        /// <summary>
        /// Gets the control associated with the scheduler.
        /// </summary>
        Control SchedulerControl
        {
            get;
        }

        /// <summary>
        /// May be called regularly by anything using the scheduler.  For instance can be used to update the
        /// control with status information.
        /// </summary>
        void Tick ();

        /// <summary>
        /// Gets a scale value from a stress job.
        /// </summary>
        /// <param name="job">The job to get from.</param>
        /// <returns>The scale value from the stress job.</returns>
        float GetScaleValue (StressJob job);

        /// <summary>
        /// Sets a scale value on a stress job.
        /// </summary>
        /// <param name="job">The job to set on.</param>
        /// <param name="val">The scale value to set.</param>
        void SetScaleValue (StressJob job, float val);

        /// <summary>
        /// The name of the scale value used by this scheduler.  Displayed on GUI elements.
        /// </summary>
        string ScaleName
        {
            get;
        }

        /// <summary>
        /// Load settings from an xml fragment.
        /// </summary>
        /// <param name="node">The root of the settings.</param>
        void LoadSettings(XmlNode node);

        /// <summary>
        /// Save settings to an xml fragment.
        /// </summary>
        /// <param name="node">The root of the settings.</param>
        void SaveSettings(XmlNode node);

        /// <summary> Returns the settings used by the current scheduler. </summary>
        StressSettingsCommon GetSettings();

        /// <summary>
        /// Number of threads in use by this scheduler that are currently active (not stopped)
        /// </summary>
        int ActiveThreads { get; }
    }

    /// <summary> Settings shared by all stress schedulers. </summary>
    public class StressSettingsCommon
    {
        //common settings
        public bool SkipPreRun=false;   //prevents calling PreRun when stress starts
        public bool SkipPostRun=false;  //prevents calling PostRun when stress stops

        //not really a setting, but the base for the actual schedulers is an interface which can't declare members, so putting it here for now
        public volatile StressSchedulerStage Stage=StressSchedulerStage.NotStarted;

        /// <summary> Copies all our members in from another settings object. </summary>
        public void CopyFrom(StressSettingsCommon other)
        {
            SkipPreRun=other.SkipPreRun;
            SkipPostRun=other.SkipPostRun;
        }
    }

    /// <summary> Helpers for doing things with the stress schedulers. </summary>
    public static class StressSchedulerHelpers
    {
        /// <summary> Starts a stress scheduler and blocks until it stops running. </summary>
        public static void RunScheduler(StressTestScheduler scheduler, StressJobList stressJobs)
        {
            //Don't allow start if it's already running.
            if (scheduler.GetSettings().Stage!=StressSchedulerStage.NotStarted)
            {
                CoreGlobal.RO.Error("Unable to start Stress Scheduler("+scheduler.GetType()+") because it is not in the NotStarted stage.  It is: "+scheduler.GetSettings().Stage);
                return;
            }

            //Now run
            try
            {
                //Run (blocks until done)
                CoreGlobal.RO.Info("Running Stress.");
                scheduler.GetSettings().Stage=StressSchedulerStage.Running;
                scheduler.Run();
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Error("An error occured running stress:\n" + e.ToString());
            }

            // in case Run fails for some reason, won't hurt if stress has already stopped
            scheduler.GetSettings().Stage=StressSchedulerStage.NotStarted;
            StopScheduler(scheduler);
        }

        /// <summary> Stop a scheduler that is running.  This blocks until the scheduler is finished stopping. </summary>
        public static void StopScheduler(StressTestScheduler scheduler)
        {
            if (scheduler.GetSettings().Stage!=StressSchedulerStage.Running)
            {
                return;
            }

            try
            {
                scheduler.Stop();
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Error("Exception trying to stop scheduler("+scheduler.GetType()+"):\n"+e);
            }

            if (scheduler.GetSettings().Stage!=StressSchedulerStage.NotStarted)
            {
                CoreGlobal.RO.Debug("Waiting on stress scheduler to return to the Not Started stage...");
                //TODO: use blocking objects rather than busy loop
                while (scheduler.GetSettings().Stage!=StressSchedulerStage.NotStarted)
                {
                    Thread.Sleep(100);
                }
            }

            CoreGlobal.RO.Debug("Stress scheduler has finished running.");
        }

        /// <summary> Verifies and performs if needed the PreRun steps for a node and any of its parents. </summary>
        public static bool VerifyOrPerformPreRun(TestNode node, StressSettingsCommon stressSettings)
        {
            //check global settings first
            if (stressSettings.SkipPreRun)
            {
                return true;
            }

            //return instantly for nonactionable states (we don't want to take a lock normally)
            if (node.StressData.RunStatus==StressNodeData.StressRunStatus.Runnable)
            {
                return true;
            }
            else if (node.StressData.RunStatus==StressNodeData.StressRunStatus.PreRunFailed || node.StressData.RunStatus==StressNodeData.StressRunStatus.PreRunInProgress)
            {
                return false;
            }

            lock (node.StressData.RunStatusLock)
            {
                //check again now that we have the lock
                if (node.StressData.RunStatus==StressNodeData.StressRunStatus.Runnable)
                {
                    return true;
                }
                else if (node.StressData.RunStatus==StressNodeData.StressRunStatus.PreRunFailed || node.StressData.RunStatus==StressNodeData.StressRunStatus.PreRunInProgress)
                {
                    return false;
                }

                //now kick off the prerun on another thread
                if (node.StressData.RunStatus!=StressNodeData.StressRunStatus.NotStarted)
                {
                    CoreGlobal.RO.Warn("VerifyOrPerformPreRun: Expected status to be NotStarted.  This should never happen.  NOT performing PreRun...");
                    return false;
                }

                node.StressData.RunStatus=StressNodeData.StressRunStatus.PreRunInProgress;
                ThreadMaker.CreateThread(VerifyOrPerformPreRun_ThreadProc, node).Start();
            }

            return node.StressData.RunStatus==StressNodeData.StressRunStatus.Runnable;
        }

        //work performed on a separate thread for VerifyOrPerformPreRun
        private static void VerifyOrPerformPreRun_ThreadProc(object data)
        {
            TestNode node=(TestNode)data;

            lock (node.StressData.RunStatusLock)
            {
                //verify we're in a state that's valid to try this from
                if (!(node.StressData.RunStatus==StressNodeData.StressRunStatus.NotStarted || node.StressData.RunStatus==StressNodeData.StressRunStatus.PreRunInProgress))
                {
                    return;
                }

                node.StressData.RunStatus=StressNodeData.StressRunStatus.PreRunInProgress;

                //parents have to be ready first
                if (node.Parent!=null)
                {
                    VerifyOrPerformPreRun_ThreadProc(node.Parent);

                    if (node.Parent.StressData.RunStatus!=StressNodeData.StressRunStatus.Runnable) //if the parent prerun failed, we can't try ours
                    {
                        node.StressData.RunStatus=StressNodeData.StressRunStatus.PreRunFailed;
                        return;
                    }
                }

                //try the PreRun
                try
                {
                    node.Scheduler_DoPreRun(RUN_TYPE.STRESS);
                    node.StressData.RunStatus=StressNodeData.StressRunStatus.Runnable;
                }
                catch (System.Exception e)
                {
                    CoreGlobal.RO.Error("PreRun(Stress) failed for node "+node.FullName+".  This node and any children will not be runnable.\n"+e);
                    node.StressData.RunStatus=StressNodeData.StressRunStatus.PreRunFailed;
                }
            }
        }

        /*/// <summary> Cleans up a node and parents (by running post-run on nodes that failed prerun) so that they may have their PreRun step attempted again. </summary>
        public static void PrepareNodeForRetry(TestNode node)
        {
            if (node.StressData.RunStatus!=StressNodeData.StressRunStatus.PreRunFailed)
            {
                return;
            }

            //todo
        }*/

        /// <summary> Performs PostRun steps for all jobs. </summary>
        public static void PerformPostRun(StressJobList stressJobs, StressSettingsCommon stressSettings)
        {
            //check global settings first
            if (stressSettings.SkipPostRun)
            {
                return;
            }

            //
            CoreGlobal.RO.Info("Calling PostRun on relevent stress nodes...");

            LinkedList<TestNode> preRanNodes=new LinkedList<TestNode>();
            LinkedList<TestNode> parentsToRun=new LinkedList<TestNode>();

            //pre or post run every node
            foreach (StressJob job in stressJobs)
            {
                TestNode node=job.BaseNode;

                for (int i=0; i<2; ++i) //2 passes
                {
                    bool parentPass=(i!=0);

                    if (parentPass) //do parents
                    {
                        parentsToRun.Clear();
                        TestNode parentCur=node.Parent;
                        while (parentCur!=null)
                        {
                            parentsToRun.AddLast(parentCur);
                            parentCur=parentCur.Parent;
                        }

                        foreach (TestNode parent in parentsToRun)
                        {
                            if (!preRanNodes.Contains(parent)) //only if we haven't already done it
                            {
                                preRanNodes.AddFirst(parent);

                                try
                                {
                                    if (parent.StressData.RunStatus!=StressNodeData.StressRunStatus.NotStarted)
                                    {
                                        WaitForPreRunToComplete(parent);
                                        parent.StressData.RunStatus=StressNodeData.StressRunStatus.NotStarted;
                                        parent.Scheduler_DoPostRun(RUN_TYPE.STRESS);
                                    }
                                }
                                catch (System.Exception exc)
                                {
                                    CoreGlobal.RO.Warn("PostRun failed on "+parent+":\n"+exc);
                                }
                            }
                        }
                    }
                    else //do us
                    {
                        try
                        {
                            if (node.StressData.RunStatus!=StressNodeData.StressRunStatus.NotStarted)
                            {
                                WaitForPreRunToComplete(node);
                                node.StressData.RunStatus=StressNodeData.StressRunStatus.NotStarted;
                                node.Scheduler_DoPostRun(RUN_TYPE.STRESS);
                            }
                        }
                        catch (System.Exception exc)
                        {
                            CoreGlobal.RO.Warn("PostRun failed on "+node+":\n"+exc);
                        }
                    }
                }
            }
        }

        //waits on a node to complete the PreRun it has in progress, if any.
        private static void WaitForPreRunToComplete(TestNode node)
        {
            if (node.StressData.RunStatus==StressNodeData.StressRunStatus.PreRunInProgress)
            {
                CoreGlobal.RO.Debug("Waiting on "+node.FullName+" to complete PreRun...");
            }

            while (node.StressData.RunStatus==StressNodeData.StressRunStatus.PreRunInProgress)
            {
                System.Threading.Thread.Sleep(50); //todo: use blocking objects instead.  this is a rare condition only on stopping stress, so for now its good enough.
            }
        }
    }
}