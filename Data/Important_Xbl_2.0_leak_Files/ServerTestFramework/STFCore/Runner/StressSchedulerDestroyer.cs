using System.Collections.Generic;
using System.Windows.Forms;
using System.Xml;

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.Runner
{
    /// <summary>
    /// Settings for the Destroyer Scheduler
    /// </summary>
    public class StressSettingsDestroyer: StressSettingsTPS
    {
        //Settings
        public float ScaleIncreaseRatePerMinute=0.5f; //per minute
        public float MinAcceptablePassRate=0.98f; //pass% we want. If we are above this then tps will increase.  If we are below this then tps will decrease.
        public float MaxAcceptableThreadUse=0.90f; //we also consider it failing if % threads used is above this

        //Current Status (updated by the scheduler regularly)
        public float Status_CurrentPassRate=1;
    }

    /// <summary>
    /// The destroyer scheduler is based on the TPS scheduler.
    /// It is designed to increase load until a set amount of failures occur.
    /// </summary>
    public class StressSchedulerDestroyer: StressSchedulerTPS
    {
        public override void Initialize(StfXmlDoc config, StressJobList jobListReference, StressSettingsCommon initialCommonSettings)
        {
            lastStateUpdate=System.DateTime.UtcNow;

            if (initialCommonSettings==null)
            {
                Settings2=new StressSettingsDestroyer();
            }

            base.Initialize(config, jobListReference, Settings2);

            Settings2.MaxThreads=500;
            Settings2.HangTime=20; //be more aggresive in getting rid of potentially stuck threads, since we expect failures at some point
            Settings2.ReserveHighTPSThreadRatio=0; //disable reserved threads feature
            Settings2.StartRampTime=1.0f; //I'm feeling a little kind at least?

            forceGuiUpdate=true;
            Tick();
        }

        //This call should block and run tests and block until someone calls Stop.
        public override void Run()
        {
            base.Run();
        }

        //Stop running tests.
        public override void Stop()
        {
            base.Stop();
        }

        //update the world
        public override void Tick()
        {
            //update settings from the gui
            if (labPassRate!=null)
            {
                if (labPassRate.IsHandleCreated)
                {
                    labPassRate.Invoke(new InvokeCode(delegate
                    {
                        //update settings from gui
                        Settings2.MinAcceptablePassRate=(float)nudAcceptablePassRate.Value/100.0f;
                        Settings2.ScaleIncreaseRatePerMinute=(float)nudScaleChangeRate.Value;
                        Settings2.MaxThreads=(int)nudMaxThreads.Value;
                        Settings2.HangTime=(int)nudThreadLife.Value;
                    }));
                }
            }

            //see how much time we need to update for
            double timePassed=(System.DateTime.UtcNow-lastStateUpdate).TotalSeconds;
            if (forceGuiUpdate)
            {
                timePassed=0;
            }
            else
            {
                if (timePassed<0.1f) //no need to adjust that fast
                {
                    return;
                }
                lastStateUpdate=System.DateTime.UtcNow;

                if (timePassed>60) //60s? no way... not reasonable.  something odd happened
                {
                    CoreGlobal.RO.Warn("StressSchedulerDestroyer: Tick() went over 1 minute without being called.");
                    return;
                }

                if (!running)
                {
                    return;
                }
            }

            //determine the current recent pass rate and thread use
            float passCount=0;
            float failCount=0;
            foreach (StressJob job in jobList)
            {
                passCount+=job.Results.RunningPasses30;
                failCount+=job.Results.RunningFails30;
            }

            if (passCount+failCount<0.5f) //low enough that basically nothing happened... assume we are good
            {
                Settings2.Status_CurrentPassRate=1.0f;
            }
            else //calc the pass rate
            {
                Settings2.Status_CurrentPassRate=passCount/(passCount+failCount);
            }

            float threadPercentUse=(float)Settings2.Status_CurrentThreads/Settings2.MaxThreads;

            //adjust our speed scale
            bool passRateGood=Settings2.Status_CurrentPassRate >= Settings2.MinAcceptablePassRate;
            bool threadUseGood=threadPercentUse < Settings2.MaxAcceptableThreadUse;
            bool cpuUseGood=(System.DateTime.UtcNow-Settings2.Status_Last_CPU_Bottleneck).TotalSeconds > 1.1f;

            if (!passRateGood || !threadUseGood || !cpuUseGood) //we broke them, so scale backwards
            {
                Settings2.ScaleTPS -= (Settings2.ScaleIncreaseRatePerMinute/60.0f)*timePassed;
            }
            else //they're good, so onwards!
            {
                Settings2.ScaleTPS += (Settings2.ScaleIncreaseRatePerMinute/60.0f)*timePassed;
            }

            if (Settings2.ScaleTPS<0.5f)
            {
                Settings2.ScaleTPS=0.5f;
            }

            //update gui
            if (labPassRate!=null)
            {
                if (labPassRate.IsHandleCreated)
                {
                    labPassRate.Invoke(new InvokeCode(delegate
                    {
                        //update labels
                        labPassRate.Text="Pass Rate: "+string.Format("{0:F1}",100*Settings2.Status_CurrentPassRate)+"%";
                        labPassRate.ForeColor=(passRateGood?System.Drawing.Color.Green:System.Drawing.Color.Red);
                        labThreadUse.Text="Local Threads Used: "+(int)(100*threadPercentUse)+"%";
                        labThreadUse.ForeColor=(threadUseGood?System.Drawing.Color.Green:System.Drawing.Color.Red);
                        labCPUUse.Text="Local CPU Use: "+(cpuUseGood?"OK":"MAX");
                        labCPUUse.ForeColor=(cpuUseGood?System.Drawing.Color.Green:System.Drawing.Color.Red);
                        labScale.Text="Scale: "+string.Format("{0:F3}",Settings2.ScaleTPS);
                    }));
                }
            }

            forceGuiUpdate=false;
        }

        public override void SaveSettings(XmlNode node)
        {
            //hrm
            if (Settings==null)
            {
                node.RemoveAll();
                return;
            }

            //
            XmlUtil.SetChildNodeValue(node, "MaxThreads", Settings2.MaxThreads);
            XmlUtil.SetChildNodeValue(node, "HangTime", Settings2.HangTime);

            XmlUtil.SetChildNodeValue(node, "ScaleIncreaseRatePerMinute", Settings2.ScaleIncreaseRatePerMinute);
            XmlUtil.SetChildNodeValue(node, "MinAcceptablePassRate", Settings2.MinAcceptablePassRate);
            XmlUtil.SetChildNodeValue(node, "MaxAcceptableThreadUse", Settings2.MaxAcceptableThreadUse);
        }

        public override void LoadSettings(XmlNode node)
        {
            if (Settings == null)
            {
                Settings = new StressSettingsTPS();
            }

            //load settings
            Settings2.MaxThreads = XmlUtil.GetChildNodeValue(node, "MaxThreads", Settings2.MaxThreads);
            Settings2.HangTime = XmlUtil.GetChildNodeValue(node, "HangTime", Settings2.HangTime);

            Settings2.ScaleIncreaseRatePerMinute = XmlUtil.GetChildNodeValue(node, "ScaleIncreaseRatePerMinute", Settings2.ScaleIncreaseRatePerMinute);
            Settings2.MinAcceptablePassRate = XmlUtil.GetChildNodeValue(node, "MinAcceptablePassRate", Settings2.MinAcceptablePassRate);
            Settings2.MaxAcceptableThreadUse = XmlUtil.GetChildNodeValue(node, "MaxAcceptableThreadUse", Settings2.MaxAcceptableThreadUse);

            //push them to the ui
            if (labPassRate!=null)
            {
                if (labPassRate.IsHandleCreated)
                {
                    labPassRate.Invoke(new InvokeCode(delegate
                    {
                        //update settings from gui
                        nudAcceptablePassRate.Value=(decimal)(Settings2.MinAcceptablePassRate*100.0f);
                        nudScaleChangeRate.Value=(decimal)Settings2.ScaleIncreaseRatePerMinute;
                        nudMaxThreads.Value=Settings2.MaxThreads;
                        nudThreadLife.Value=Settings2.HangTime;
                    }));
                }
            }

            forceGuiUpdate=true;
            Tick();
        }

        #region Gui Control

        public override Control SchedulerControl
        {
            get
            {
                if (Settings2==null)
                {
                    Settings2=new StressSettingsDestroyer();
                }

                Panel mainPanel=new Panel();
                mainPanel.Size=new System.Drawing.Size(300, 600);
                mainPanel.Dock=DockStyle.Fill;

                labPassRate=new Label();
                labPassRate.Size=new System.Drawing.Size(300, 20);
                labPassRate.Location=new System.Drawing.Point(5, 5);
                labPassRate.Text="Pass Rate:";
                mainPanel.Controls.Add(labPassRate);

                labThreadUse=new Label();
                labThreadUse.Size=new System.Drawing.Size(300, 20);
                labThreadUse.Location=new System.Drawing.Point(5, 25);
                labThreadUse.Text="Local Threads Used:";
                mainPanel.Controls.Add(labThreadUse);

                labCPUUse=new Label();
                labCPUUse.Size=new System.Drawing.Size(300, 20);
                labCPUUse.Location=new System.Drawing.Point(5, 45);
                labCPUUse.Text="Local CPU Use:";
                mainPanel.Controls.Add(labCPUUse);

                labScale=new Label();
                labScale.Size=new System.Drawing.Size(300, 20);
                labScale.Location=new System.Drawing.Point(5, 65);
                labScale.Text="Scale:";
                mainPanel.Controls.Add(labScale);

                labAcceptablePassRate=new Label();
                labAcceptablePassRate.Size=new System.Drawing.Size(103, 20);
                labAcceptablePassRate.Location=new System.Drawing.Point(2, 97);
                labAcceptablePassRate.Text="Acceptable Pass %";
                mainPanel.Controls.Add(labAcceptablePassRate);

                nudAcceptablePassRate=new NumericUpDown();
                nudAcceptablePassRate.Size=new System.Drawing.Size(50, 25);
                nudAcceptablePassRate.Location=new System.Drawing.Point(105, 95);
                nudAcceptablePassRate.Value=(decimal)(Settings2.MinAcceptablePassRate*100);
                nudAcceptablePassRate.DecimalPlaces=1;
                nudAcceptablePassRate.Increment=1;
                mainPanel.Controls.Add(nudAcceptablePassRate);

                labScaleChangeRate=new Label();
                labScaleChangeRate.Size=new System.Drawing.Size(103, 20);
                labScaleChangeRate.Location=new System.Drawing.Point(2, 122);
                labScaleChangeRate.Text="Scale Change Rate";
                mainPanel.Controls.Add(labScaleChangeRate);

                nudScaleChangeRate=new NumericUpDown();
                nudScaleChangeRate.Size=new System.Drawing.Size(50, 25);
                nudScaleChangeRate.Location=new System.Drawing.Point(105, 120);
                nudScaleChangeRate.Value=(decimal)(Settings2.ScaleIncreaseRatePerMinute);
                nudScaleChangeRate.DecimalPlaces=2;
                nudScaleChangeRate.Increment=(decimal).1f;
                mainPanel.Controls.Add(nudScaleChangeRate);

                labScaleChangeRateUnitInfo=new Label();
                labScaleChangeRateUnitInfo.Size=new System.Drawing.Size(90, 20);
                labScaleChangeRateUnitInfo.Location=new System.Drawing.Point(157, 122);
                labScaleChangeRateUnitInfo.Text="(per minute)";
                mainPanel.Controls.Add(labScaleChangeRateUnitInfo);

                labMaxThreads=new Label();
                labMaxThreads.Size=new System.Drawing.Size(103, 20);
                labMaxThreads.Location=new System.Drawing.Point(2, 147);
                labMaxThreads.Text="Max Threads";
                mainPanel.Controls.Add(labMaxThreads);

                nudMaxThreads=new NumericUpDown();
                nudMaxThreads.Size=new System.Drawing.Size(50, 25);
                nudMaxThreads.Location=new System.Drawing.Point(105, 145);
                nudMaxThreads.DecimalPlaces=0;
                nudMaxThreads.Increment=(decimal)1;
                nudMaxThreads.Minimum=1;
                nudMaxThreads.Maximum=600;
                nudMaxThreads.Value=(decimal)(Settings2.MaxThreads);
                mainPanel.Controls.Add(nudMaxThreads);

                labThreadLife=new Label();
                labThreadLife.Size=new System.Drawing.Size(103, 20);
                labThreadLife.Location=new System.Drawing.Point(2, 172);
                labThreadLife.Text="Thread Life";
                mainPanel.Controls.Add(labThreadLife);

                nudThreadLife=new NumericUpDown();
                nudThreadLife.Size=new System.Drawing.Size(50, 25);
                nudThreadLife.Location=new System.Drawing.Point(105, 170);
                nudThreadLife.Minimum=1;
                nudThreadLife.Maximum=6000;
                nudThreadLife.Value=(decimal)(Settings2.HangTime);
                nudThreadLife.DecimalPlaces=0;
                nudThreadLife.Increment=(decimal)1;
                mainPanel.Controls.Add(nudThreadLife);

                labThreadLifeUnitInfo=new Label();
                labThreadLifeUnitInfo.Size=new System.Drawing.Size(90, 20);
                labThreadLifeUnitInfo.Location=new System.Drawing.Point(157, 172);
                labThreadLifeUnitInfo.Text="(seconds)";
                mainPanel.Controls.Add(labThreadLifeUnitInfo);

                butResetScale=new Button();
                butResetScale.Size=new System.Drawing.Size(115, 25);
                butResetScale.Location=new System.Drawing.Point(3, 200);
                butResetScale.Text="Reset Current Scale";
                butResetScale.Click+=ButtonScaleReset_Click;
                mainPanel.Controls.Add(butResetScale);

                nudResetScale=new NumericUpDown();
                nudResetScale.Size=new System.Drawing.Size(50, 25);
                nudResetScale.Location=new System.Drawing.Point(135, 202);
                nudResetScale.Minimum=(decimal)0.5f;
                nudResetScale.Maximum=5000;
                nudResetScale.Value=(decimal)1;
                nudResetScale.DecimalPlaces=1;
                nudResetScale.Increment=(decimal)0.5f;
                mainPanel.Controls.Add(nudResetScale);

                labResetScaleTo=new Label();
                labResetScaleTo.Size=new System.Drawing.Size(20, 20);
                labResetScaleTo.Location=new System.Drawing.Point(118, 205);
                labResetScaleTo.Text="to:";
                mainPanel.Controls.Add(labResetScaleTo);

                return mainPanel;
            }
        }

        Label labPassRate;
        Label labThreadUse;
        Label labCPUUse;
        Label labScale;

        Label labAcceptablePassRate;
        NumericUpDown nudAcceptablePassRate;

        Label labScaleChangeRate;
        NumericUpDown nudScaleChangeRate;
        Label labScaleChangeRateUnitInfo;

        Label labMaxThreads;
        NumericUpDown nudMaxThreads;

        Label labThreadLife;
        NumericUpDown nudThreadLife;
        Label labThreadLifeUnitInfo;

        Button butResetScale;
        Label labResetScaleTo;
        NumericUpDown nudResetScale;

        public delegate void InvokeCode();

        private void ButtonScaleReset_Click(object sender, System.EventArgs e)
        {
            Settings2.ScaleTPS=(float)nudResetScale.Value;
            forceGuiUpdate=true;
            Tick();
        }

        private bool forceGuiUpdate=false;

        #endregion //Gui Control

        // -- state

        System.DateTime lastStateUpdate;

        protected /*override*/ StressSettingsDestroyer Settings2 //grr at C# not supporting co/contra-varient return types
        {
            get { return (StressSettingsDestroyer)base.Settings; }
            set
            {
                base.Settings=value;
            }
        }
    }
}
