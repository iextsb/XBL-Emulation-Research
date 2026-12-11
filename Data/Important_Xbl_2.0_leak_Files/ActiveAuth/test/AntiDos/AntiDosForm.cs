using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

using ServerTestFramework;

namespace AntiDos
{
    public partial class AntiDosForm : Form
    {
        protected AntiDosState _state = null;
        protected Report _report = null;

        public AntiDosForm ()
        {
            InitializeComponent();
            _report = new Report("AntiDosForm");
        }

        public AntiDosForm (AntiDosState state) : this()
        {
            _state = state;
        }

        private void butLoadClientList_Click (object sender, EventArgs e)
        {
            if (ofdClientList.ShowDialog(this) == DialogResult.OK)
            {
                LoadClientList(ofdClientList.FileName);
            }
        }

        public void LoadClientList (string file)
        {
            try
            {
                _state.LoadClientFile(file);
            }
            catch (Exception exc)
            {
                HandleException(exc);
            }

            // set values as needed
            lblFileName.Text = Path.GetFileName(_state.ClientFile);
            lblMaxClients.Text = _state.ClientListSize.ToString();

            nudClientCount.Value = nudClientCount.Maximum = new decimal(_state.ClientListSize);
            nudNumClockwork.Value = nudNumConstant.Value = nudNumFlood.Value = decimal.Zero;
        }

        private void HandleException (Exception e)
        {
            _report.Error(e.ToString());
        }

        private void nudClientCount_ValueChanged (object sender, EventArgs e)
        {
            _state.ClientsToUse = Convert.ToInt32(nudClientCount.Value);

            int humies = _state.NumberHuman;
            lblNumHuman.Text = humies.ToString();

            decimal dec_humies = Convert.ToDecimal(humies);
            nudNumClockwork.Maximum += dec_humies;
            nudNumConstant.Maximum += dec_humies;
            nudNumFlood.Maximum += dec_humies;
            nudNumRelentless.Maximum += dec_humies;
        }

        private void nudPercentAbnormal_ValueChanged (object sender, EventArgs e)
        {
            _state.NumberClockwork = Convert.ToInt32(nudNumClockwork.Value);
            SetClientCountMinimum();
        }

        private void nudNumConstant_ValueChanged (object sender, EventArgs e)
        {
            _state.NumberConstant = Convert.ToInt32(nudNumConstant.Value);
            SetClientCountMinimum();
        }

        private void nudNumFlood_ValueChanged (object sender, EventArgs e)
        {
            _state.NumberFlood = Convert.ToInt32(nudNumFlood.Value);
            SetClientCountMinimum();
        }

        private void nudNumRelentless_ValueChanged (object sender, EventArgs e)
        {
            _state.NumberRelentless = Convert.ToInt32(nudNumRelentless.Value);
            SetClientCountMinimum();
        }

        private void SetClientCountMinimum ()
        {
            nudClientCount.Minimum = nudNumClockwork.Value + nudNumConstant.Value + nudNumFlood.Value + 
                nudNumRelentless.Value;

            lblNumHuman.Text = _state.NumberHuman.ToString();
        }

        private void tmrCurrentValues_Tick (object sender, EventArgs e)
        {
            lblFileName.Text = Path.GetFileName(_state.ClientFile);
            lblMaxClients.Text = _state.ClientListSize.ToString();

            decimal max = Convert.ToDecimal(_state.ClientListSize);
            if (nudClientCount.Maximum != max) { nudClientCount.Maximum = max; }

            decimal ctu = Convert.ToDecimal(_state.ClientsToUse);
            if (nudClientCount.Value != ctu) { nudClientCount.Value = ctu; }

            string temp = _state.CurrentTestCase;
            lblTestCase.Text = (temp == null ? "-" : temp);

            lblReqInProg.Text = _state.RequestsInProgress.ToString();
            lblActiveClients.Text = _state.ActiveClients.ToString();
            lblAvgReqPerClient.Text = _state.AverageRequestsPerClient.ToString();
            lblExpectState.Text = _state.ExpectedState.ToString();

            lblTrackingThreshold.Text = _state.TrackingThreshold;
            lblThrottlingThreshold.Text = _state.ThrottlingThreshold;
            lblBlockingThreshold.Text = _state.BlockingThreshold;
        }
    }
}