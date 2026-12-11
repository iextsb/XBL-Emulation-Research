using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Text;
using System.Windows.Forms;

namespace ServerTestFramework.Runner
{
    public partial class StressSchedulerPriControl : UserControl
    {
        public StressSchedulerPriControl ()
        {
            InitializeComponent();
        }

        public StressSchedulerPriority Scheduler
        {
            get { return _scheduler; }
            set
            {
                _scheduler = value;
                SyncWithScheduler();
            }
        }

        private StressSchedulerPriority _scheduler = null;

        private void nupMaxThreads_ValueChanged (object sender, EventArgs e)
        {
            if (_scheduler != null)
            {
                _scheduler.MaxThreads = Convert.ToInt32(nudMaxThreads.Value);
            }
        }

        public void SyncWithScheduler ()
        {
            if (_scheduler == null)
            {
                return;
            }

            lblCurrentThreads.Text = _scheduler.NumThreads.ToString();
            nudMaxThreads.Value = Convert.ToDecimal(_scheduler.MaxThreads);
        }
    }
}
