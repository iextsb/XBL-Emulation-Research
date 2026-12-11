using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;

namespace ServerTestFramework.Runner
{
    public partial class StressSchedulerTPSControl : UserControl
    {
        #region Fields

        protected struct PeriodValue
        {
            public float PeriodInSeconds;
            public string PeriodName;

            public PeriodValue (float pis, string pn)
            {
                PeriodInSeconds = pis;
                PeriodName = pn;
            }
        }

        protected List<PeriodValue> Periods;

        #endregion

        #region Properties

        private StressSettingsTPS settings = null;

        /// <summary>
        /// The settings object used by the scheduler that owns this control.
        /// </summary>
        public StressSettingsTPS Settings
        {
            get
            {
                return settings;
            }
            set
            {
                settings = value;
                SyncWithSettings();
            }
        }

        #endregion

        public StressSchedulerTPSControl()
        {
            InitializeComponent();

            Periods = new List<PeriodValue>();

            Periods.Add(new PeriodValue(60f * 60f * 24f, "24 hrs"));
            Periods.Add(new PeriodValue(60f * 60f * 12f, "12 hrs"));
            Periods.Add(new PeriodValue(60f * 60f * 8f, "8 hrs"));
            Periods.Add(new PeriodValue(60f * 60f * 6f, "6 hrs"));
            Periods.Add(new PeriodValue(60f * 60f * 4f, "4 hrs"));
            Periods.Add(new PeriodValue(60f * 60f * 3f, "3 hrs"));
            Periods.Add(new PeriodValue(60f * 60f * 2f, "2 hrs"));
            Periods.Add(new PeriodValue(60f * 60f, "60 mins"));
            Periods.Add(new PeriodValue(60f * 30f, "30 mins"));
            Periods.Add(new PeriodValue(60f * 20f, "20 mins"));
            Periods.Add(new PeriodValue(60f * 15f, "15 mins"));
            Periods.Add(new PeriodValue(60f * 12f, "12 mins"));
            Periods.Add(new PeriodValue(60f * 10f, "10 mins"));
            Periods.Add(new PeriodValue(60f * 6f, "6 mins"));
            Periods.Add(new PeriodValue(60f * 5f, "5 mins"));
            Periods.Add(new PeriodValue(60f * 4f, "4 mins"));
            Periods.Add(new PeriodValue(60f * 3f, "3 mins"));
            Periods.Add(new PeriodValue(60f * 2f, "2 mins"));
            Periods.Add(new PeriodValue(60f, "60 secs"));
            Periods.Add(new PeriodValue(30f, "30 secs"));
            Periods.Add(new PeriodValue(20f, "20 secs"));
            Periods.Add(new PeriodValue(15f, "15 secs"));
            Periods.Add(new PeriodValue(12f, "12 secs"));
            Periods.Add(new PeriodValue(10f, "10 secs"));

            trkSineWavePeriod.Maximum = Periods.Count - 1;
        }

        /// <summary>
        /// Syncs the various child controls with the settings object.
        /// </summary>
        public void SyncWithSettings ()
        {
            StressSettingsTPS sst = Settings;
            if (sst == null) { return; }

            nudMaxThreads.Value = Convert.ToDecimal(sst.MaxThreads);
            chkSineWave.Checked = sst.SinWaveEnabled;
            SyncSineTrackers();
            trkSineWaveMagnitude.Value = (int) (sst.SinWaveMagnitude * 100);
            SyncSineMagnitudeLabel();
            trkSineWavePeriod.Value = PeriodFloatToInt(sst.SinWavePeriod);
            SyncSinePeriodLabel();
            trkSineWavePhase.Value = PhaseFloatToInt(sst.SinWavePhase);
            SyncSinePhaseLabel();
            trkReservedThreads.Value = (int) (sst.ReserveHighTPSThreadRatio * 100);
            SyncReservedThreadsLabel();
            trkScaleTPS.Value = (int) (sst.ScaleTPS * 100);
            SyncScaleTPSLabel();
            nudThreadLife.Value=sst.HangTime;
            nudRampTime.Value=(decimal)sst.StartRampTime;

            nudSleepTime.Value=(decimal)sst.SchedulerSleepTimeMs;
            nudDelayTime.Value=(decimal)sst.SchedulerDelayTimeUs;

            _SyncWithSettingsStatus(sst);
        }

        /// <summary>
        /// Syncs the status labels with the settings values.
        /// </summary>
        public void SyncWithSettingsStatus ()
        {
            StressSettingsTPS sst = Settings;
            if (sst == null) { return; }

            _SyncWithSettingsStatus(sst);
        }

        private void _SyncWithSettingsStatus (StressSettingsTPS sst)
        {
            lblActiveThreads.Text = sst.Status_CurrentThreads.ToString();
            lblSineWaveScale.Text = sst.Status_CurrentSinScalar.ToString("F4");
            lblRampScale.Text=(int)(100*sst.Status_StartRampScale)+"%";
        }

        protected void SyncSineTrackers ()
        {
            bool temp = chkSineWave.Checked;
            trkSineWaveMagnitude.Enabled = temp;
            trkSineWavePeriod.Enabled = temp;
            trkSineWavePhase.Enabled = temp;
        }

        protected void SyncSineMagnitudeLabel ()
        {
            lblSineWaveMagnitude.Text = trkSineWaveMagnitude.Value.ToString() + "%";
        }

        protected void SyncSinePeriodLabel ()
        {
            lblSineWavePeriod.Text = Periods[(Periods.Count - 1) - trkSineWavePeriod.Value].PeriodName;
        }

        protected void SyncSinePhaseLabel ()
        {
            lblSineWavePhase.Text = (trkSineWavePhase.Value * 90).ToString() + "\x00b0";
        }

        protected void SyncReservedThreadsLabel ()
        {
            lblReservedThreads.Text = trkReservedThreads.Value.ToString() + "%";
        }

        protected void SyncScaleTPSLabel ()
        {
            lblScaleTPS.Text = trkScaleTPS.Value.ToString() + "%";
        }

        #region Settings Conversion Functions

        protected int PeriodFloatToInt (float period)
        {
            int ans = 0;
            float diff = float.MaxValue;

            for (int i = 0; i < Periods.Count; ++i)
            {
                float temp_diff = Math.Abs(period - Periods[i].PeriodInSeconds);
                if (temp_diff < diff)
                {
                    ans = i;
                    diff = temp_diff;
                }
            }

            // reverse it, as this is how it was done for some reason, by me...
            return (Periods.Count - 1) - ans;
        }

        protected int PhaseFloatToInt (float phase)
        {
            float pi = Convert.ToSingle(Math.PI);
            float two_pi = pi * 2f;
            float degrees45 = pi / 4f;

            while (phase > two_pi) { phase -= two_pi; }
            while (phase < 0) { phase += two_pi; }

            if (Math.Abs(phase - (pi * 3f) / 2f) < degrees45) { return 3; }
            if (Math.Abs(phase - pi) < degrees45) { return 2; }
            if (Math.Abs(phase - pi / 2f) < degrees45) { return 1; }
            return 0;
        }

        #endregion

        #region GUI Input Handlers

        private void nudMaxThreads_ValueChanged (object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;
            if (sst == null) { return; }

            sst.MaxThreads = Convert.ToInt32(nudMaxThreads.Value);
        }

        private void chkSineWave_CheckedChanged (object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.SinWaveEnabled = chkSineWave.Checked;
            }

            SyncSineTrackers();
        }

        private void trkSineWaveMagnitude_Scroll (object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.SinWaveMagnitude = trkSineWaveMagnitude.Value / 100.0f;
            }

            SyncSineMagnitudeLabel();
        }

        private void trkSineWavePeriod_Scroll (object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.SinWavePeriod = Periods[(Periods.Count - 1) - trkSineWavePeriod.Value].PeriodInSeconds;
            }

            SyncSinePeriodLabel();
        }

        private void trkSineWavePhase_Scroll (object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.SinWavePhase = Convert.ToSingle((trkSineWavePhase.Value * Math.PI) / 2);
            }

            SyncSinePhaseLabel();
        }

        private void trkReservedThreads_Scroll (object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.ReserveHighTPSThreadRatio = trkReservedThreads.Value / 100f;
            }

            SyncReservedThreadsLabel();
        }

        private void trkScaleTPS_Scroll (object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.ScaleTPS = trkScaleTPS.Value / 100f;
            }

            SyncScaleTPSLabel();
        }

        private void nudThreadLife_ValueChanged(object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.HangTime = (int)(nudThreadLife.Value);
            }
        }

        private void nudRampTime_ValueChanged(object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.StartRampTime = (float)(nudRampTime.Value);
            }
        }

        private void nudSleepTime_ValueChanged(object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.SchedulerSleepTimeMs = (int)(nudSleepTime.Value);
            }
        }

        private void nudDelayTime_ValueChanged(object sender, EventArgs e)
        {
            StressSettingsTPS sst = Settings;

            if (sst != null)
            {
                sst.SchedulerDelayTimeUs = (int)(nudDelayTime.Value);
            }
        }

        #endregion
    }
}
