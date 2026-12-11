namespace ServerTestFramework.Runner
{
    partial class StressSchedulerTPSControl
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.Label label1;
            System.Windows.Forms.Label label2;
            System.Windows.Forms.Label label3;
            System.Windows.Forms.Label label4;
            System.Windows.Forms.Label label5;
            System.Windows.Forms.Label label6;
            System.Windows.Forms.Panel panel1;
            System.Windows.Forms.Panel panel2;
            System.Windows.Forms.Label label7;
            System.Windows.Forms.Label label8;
            this.nudMaxThreads = new System.Windows.Forms.NumericUpDown();
            this.lblActiveThreads = new System.Windows.Forms.Label();
            this.chkSineWave = new System.Windows.Forms.CheckBox();
            this.lblSineWaveScale = new System.Windows.Forms.Label();
            this.trkSineWaveMagnitude = new System.Windows.Forms.TrackBar();
            this.trkSineWavePeriod = new System.Windows.Forms.TrackBar();
            this.trkSineWavePhase = new System.Windows.Forms.TrackBar();
            this.lblSineWaveMagnitude = new System.Windows.Forms.Label();
            this.lblSineWavePeriod = new System.Windows.Forms.Label();
            this.lblSineWavePhase = new System.Windows.Forms.Label();
            this.trkReservedThreads = new System.Windows.Forms.TrackBar();
            this.lblReservedThreads = new System.Windows.Forms.Label();
            this.lblScaleTPS = new System.Windows.Forms.Label();
            this.trkScaleTPS = new System.Windows.Forms.TrackBar();
            this.labThreadLifeDesc = new System.Windows.Forms.Label();
            this.nudThreadLife = new System.Windows.Forms.NumericUpDown();
            this.labRampDesc = new System.Windows.Forms.Label();
            this.nudRampTime = new System.Windows.Forms.NumericUpDown();
            this.labRampUnit = new System.Windows.Forms.Label();
            this.lblRampScale = new System.Windows.Forms.Label();
            this.labSleepDesc = new System.Windows.Forms.Label();
            this.nudSleepTime = new System.Windows.Forms.NumericUpDown();
            this.labDelayDesc = new System.Windows.Forms.Label();
            this.nudDelayTime = new System.Windows.Forms.NumericUpDown();
            label1 = new System.Windows.Forms.Label();
            label2 = new System.Windows.Forms.Label();
            label3 = new System.Windows.Forms.Label();
            label4 = new System.Windows.Forms.Label();
            label5 = new System.Windows.Forms.Label();
            label6 = new System.Windows.Forms.Label();
            panel1 = new System.Windows.Forms.Panel();
            panel2 = new System.Windows.Forms.Panel();
            label7 = new System.Windows.Forms.Label();
            label8 = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.nudMaxThreads)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkSineWaveMagnitude)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkSineWavePeriod)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkSineWavePhase)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkReservedThreads)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkScaleTPS)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudThreadLife)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRampTime)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudSleepTime)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDelayTime)).BeginInit();
            this.SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(13, 0);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(82, 13);
            label1.TabIndex = 0;
            label1.Text = "Active Threads:";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new System.Drawing.Point(13, 23);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(72, 13);
            label2.TabIndex = 1;
            label2.Text = "Max Threads:";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new System.Drawing.Point(10, 109);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(74, 13);
            label3.TabIndex = 5;
            label3.Text = "Current Scale:";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new System.Drawing.Point(19, 130);
            label4.Name = "label4";
            label4.Size = new System.Drawing.Size(28, 13);
            label4.TabIndex = 8;
            label4.Text = "Mag";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new System.Drawing.Point(10, 152);
            label5.Name = "label5";
            label5.Size = new System.Drawing.Size(37, 13);
            label5.TabIndex = 9;
            label5.Text = "Period";
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new System.Drawing.Point(10, 174);
            label6.Name = "label6";
            label6.Size = new System.Drawing.Size(37, 13);
            label6.TabIndex = 10;
            label6.Text = "Phase";
            // 
            // panel1
            // 
            panel1.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            panel1.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            panel1.Enabled = false;
            panel1.Location = new System.Drawing.Point(3, 76);
            panel1.Name = "panel1";
            panel1.Size = new System.Drawing.Size(185, 1);
            panel1.TabIndex = 16;
            // 
            // panel2
            // 
            panel2.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            panel2.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            panel2.Enabled = false;
            panel2.Location = new System.Drawing.Point(3, 204);
            panel2.Name = "panel2";
            panel2.Size = new System.Drawing.Size(185, 1);
            panel2.TabIndex = 17;
            // 
            // label7
            // 
            label7.AutoSize = true;
            label7.Location = new System.Drawing.Point(3, 217);
            label7.Name = "label7";
            label7.Size = new System.Drawing.Size(98, 13);
            label7.TabIndex = 18;
            label7.Text = "Reserved Threads:";
            // 
            // label8
            // 
            label8.AutoSize = true;
            label8.Location = new System.Drawing.Point(3, 265);
            label8.Name = "label8";
            label8.Size = new System.Drawing.Size(61, 13);
            label8.TabIndex = 21;
            label8.Text = "Scale TPS:";
            // 
            // nudMaxThreads
            // 
            this.nudMaxThreads.Location = new System.Drawing.Point(98, 20);
            this.nudMaxThreads.Maximum = new decimal(new int[] {
            600,
            0,
            0,
            0});
            this.nudMaxThreads.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.nudMaxThreads.Name = "nudMaxThreads";
            this.nudMaxThreads.Size = new System.Drawing.Size(57, 20);
            this.nudMaxThreads.TabIndex = 2;
            this.nudMaxThreads.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.nudMaxThreads.ValueChanged += new System.EventHandler(this.nudMaxThreads_ValueChanged);
            // 
            // lblActiveThreads
            // 
            this.lblActiveThreads.AutoSize = true;
            this.lblActiveThreads.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblActiveThreads.Location = new System.Drawing.Point(95, 0);
            this.lblActiveThreads.Name = "lblActiveThreads";
            this.lblActiveThreads.Size = new System.Drawing.Size(10, 13);
            this.lblActiveThreads.TabIndex = 3;
            this.lblActiveThreads.Text = "-";
            // 
            // chkSineWave
            // 
            this.chkSineWave.AutoSize = true;
            this.chkSineWave.Location = new System.Drawing.Point(3, 89);
            this.chkSineWave.Name = "chkSineWave";
            this.chkSineWave.Size = new System.Drawing.Size(117, 17);
            this.chkSineWave.TabIndex = 4;
            this.chkSineWave.Text = "Sine Wave Scaling";
            this.chkSineWave.UseVisualStyleBackColor = true;
            this.chkSineWave.CheckedChanged += new System.EventHandler(this.chkSineWave_CheckedChanged);
            // 
            // lblSineWaveScale
            // 
            this.lblSineWaveScale.AutoSize = true;
            this.lblSineWaveScale.Location = new System.Drawing.Point(90, 109);
            this.lblSineWaveScale.Name = "lblSineWaveScale";
            this.lblSineWaveScale.Size = new System.Drawing.Size(10, 13);
            this.lblSineWaveScale.TabIndex = 6;
            this.lblSineWaveScale.Text = "-";
            // 
            // trkSineWaveMagnitude
            // 
            this.trkSineWaveMagnitude.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.trkSineWaveMagnitude.AutoSize = false;
            this.trkSineWaveMagnitude.LargeChange = 10;
            this.trkSineWaveMagnitude.Location = new System.Drawing.Point(53, 130);
            this.trkSineWaveMagnitude.Maximum = 100;
            this.trkSineWaveMagnitude.Name = "trkSineWaveMagnitude";
            this.trkSineWaveMagnitude.Size = new System.Drawing.Size(97, 15);
            this.trkSineWaveMagnitude.TabIndex = 7;
            this.trkSineWaveMagnitude.TickFrequency = 10;
            this.trkSineWaveMagnitude.Value = 50;
            this.trkSineWaveMagnitude.Scroll += new System.EventHandler(this.trkSineWaveMagnitude_Scroll);
            // 
            // trkSineWavePeriod
            // 
            this.trkSineWavePeriod.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.trkSineWavePeriod.AutoSize = false;
            this.trkSineWavePeriod.LargeChange = 1;
            this.trkSineWavePeriod.Location = new System.Drawing.Point(53, 152);
            this.trkSineWavePeriod.Maximum = 20;
            this.trkSineWavePeriod.Name = "trkSineWavePeriod";
            this.trkSineWavePeriod.Size = new System.Drawing.Size(97, 15);
            this.trkSineWavePeriod.TabIndex = 11;
            this.trkSineWavePeriod.Value = 20;
            this.trkSineWavePeriod.Scroll += new System.EventHandler(this.trkSineWavePeriod_Scroll);
            // 
            // trkSineWavePhase
            // 
            this.trkSineWavePhase.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.trkSineWavePhase.AutoSize = false;
            this.trkSineWavePhase.LargeChange = 1;
            this.trkSineWavePhase.Location = new System.Drawing.Point(53, 174);
            this.trkSineWavePhase.Maximum = 3;
            this.trkSineWavePhase.Name = "trkSineWavePhase";
            this.trkSineWavePhase.Size = new System.Drawing.Size(97, 15);
            this.trkSineWavePhase.TabIndex = 12;
            this.trkSineWavePhase.Value = 1;
            this.trkSineWavePhase.Scroll += new System.EventHandler(this.trkSineWavePhase_Scroll);
            // 
            // lblSineWaveMagnitude
            // 
            this.lblSineWaveMagnitude.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblSineWaveMagnitude.Location = new System.Drawing.Point(149, 130);
            this.lblSineWaveMagnitude.Name = "lblSineWaveMagnitude";
            this.lblSineWaveMagnitude.Size = new System.Drawing.Size(39, 13);
            this.lblSineWaveMagnitude.TabIndex = 13;
            this.lblSineWaveMagnitude.Text = "-";
            // 
            // lblSineWavePeriod
            // 
            this.lblSineWavePeriod.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblSineWavePeriod.Location = new System.Drawing.Point(149, 152);
            this.lblSineWavePeriod.Name = "lblSineWavePeriod";
            this.lblSineWavePeriod.Size = new System.Drawing.Size(39, 13);
            this.lblSineWavePeriod.TabIndex = 14;
            this.lblSineWavePeriod.Text = "-";
            // 
            // lblSineWavePhase
            // 
            this.lblSineWavePhase.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblSineWavePhase.Location = new System.Drawing.Point(149, 174);
            this.lblSineWavePhase.Name = "lblSineWavePhase";
            this.lblSineWavePhase.Size = new System.Drawing.Size(39, 13);
            this.lblSineWavePhase.TabIndex = 15;
            this.lblSineWavePhase.Text = "-";
            // 
            // trkReservedThreads
            // 
            this.trkReservedThreads.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.trkReservedThreads.AutoSize = false;
            this.trkReservedThreads.Location = new System.Drawing.Point(6, 233);
            this.trkReservedThreads.Maximum = 75;
            this.trkReservedThreads.Name = "trkReservedThreads";
            this.trkReservedThreads.Size = new System.Drawing.Size(182, 20);
            this.trkReservedThreads.TabIndex = 19;
            this.trkReservedThreads.TickFrequency = 5;
            this.trkReservedThreads.Value = 5;
            this.trkReservedThreads.Scroll += new System.EventHandler(this.trkReservedThreads_Scroll);
            // 
            // lblReservedThreads
            // 
            this.lblReservedThreads.AutoSize = true;
            this.lblReservedThreads.Location = new System.Drawing.Point(107, 217);
            this.lblReservedThreads.Name = "lblReservedThreads";
            this.lblReservedThreads.Size = new System.Drawing.Size(10, 13);
            this.lblReservedThreads.TabIndex = 20;
            this.lblReservedThreads.Text = "-";
            // 
            // lblScaleTPS
            // 
            this.lblScaleTPS.AutoSize = true;
            this.lblScaleTPS.Location = new System.Drawing.Point(70, 265);
            this.lblScaleTPS.Name = "lblScaleTPS";
            this.lblScaleTPS.Size = new System.Drawing.Size(10, 13);
            this.lblScaleTPS.TabIndex = 22;
            this.lblScaleTPS.Text = "-";
            // 
            // trkScaleTPS
            // 
            this.trkScaleTPS.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.trkScaleTPS.AutoSize = false;
            this.trkScaleTPS.LargeChange = 100;
            this.trkScaleTPS.Location = new System.Drawing.Point(6, 281);
            this.trkScaleTPS.Maximum = 1000;
            this.trkScaleTPS.Name = "trkScaleTPS";
            this.trkScaleTPS.Size = new System.Drawing.Size(182, 20);
            this.trkScaleTPS.TabIndex = 23;
            this.trkScaleTPS.TickFrequency = 100;
            this.trkScaleTPS.Value = 100;
            this.trkScaleTPS.Scroll += new System.EventHandler(this.trkScaleTPS_Scroll);
            // 
            // labThreadLifeDesc
            // 
            this.labThreadLifeDesc.AutoSize = true;
            this.labThreadLifeDesc.Location = new System.Drawing.Point(13, 49);
            this.labThreadLifeDesc.Name = "labThreadLifeDesc";
            this.labThreadLifeDesc.Size = new System.Drawing.Size(159, 13);
            this.labThreadLifeDesc.TabIndex = 24;
            this.labThreadLifeDesc.Text = "Thread Life:                            (s)";
            // 
            // nudThreadLife
            // 
            this.nudThreadLife.Location = new System.Drawing.Point(98, 47);
            this.nudThreadLife.Maximum = new decimal(new int[] {
            6000,
            0,
            0,
            0});
            this.nudThreadLife.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.nudThreadLife.Name = "nudThreadLife";
            this.nudThreadLife.Size = new System.Drawing.Size(57, 20);
            this.nudThreadLife.TabIndex = 25;
            this.nudThreadLife.Value = new decimal(new int[] {
            120,
            0,
            0,
            0});
            this.nudThreadLife.ValueChanged += new System.EventHandler(this.nudThreadLife_ValueChanged);
            // 
            // labRampDesc
            // 
            this.labRampDesc.AutoSize = true;
            this.labRampDesc.Location = new System.Drawing.Point(3, 315);
            this.labRampDesc.Name = "labRampDesc";
            this.labRampDesc.Size = new System.Drawing.Size(127, 13);
            this.labRampDesc.TabIndex = 26;
            this.labRampDesc.Text = "Ramp Up Time (on Start):";
            // 
            // nudRampTime
            // 
            this.nudRampTime.Location = new System.Drawing.Point(13, 333);
            this.nudRampTime.Maximum = new decimal(new int[] {
            6000,
            0,
            0,
            0});
            this.nudRampTime.Name = "nudRampTime";
            this.nudRampTime.Size = new System.Drawing.Size(61, 20);
            this.nudRampTime.TabIndex = 27;
            this.nudRampTime.Value = new decimal(new int[] {
            5,
            0,
            0,
            0});
            this.nudRampTime.ValueChanged += new System.EventHandler(this.nudRampTime_ValueChanged);
            // 
            // labRampUnit
            // 
            this.labRampUnit.AutoSize = true;
            this.labRampUnit.Location = new System.Drawing.Point(73, 335);
            this.labRampUnit.Name = "labRampUnit";
            this.labRampUnit.Size = new System.Drawing.Size(18, 13);
            this.labRampUnit.TabIndex = 28;
            this.labRampUnit.Text = "(s)";
            // 
            // lblRampScale
            // 
            this.lblRampScale.AutoSize = true;
            this.lblRampScale.Location = new System.Drawing.Point(136, 316);
            this.lblRampScale.Name = "lblRampScale";
            this.lblRampScale.Size = new System.Drawing.Size(10, 13);
            this.lblRampScale.TabIndex = 29;
            this.lblRampScale.Text = "-";
            // 
            // labSleepDesc
            // 
            this.labSleepDesc.AutoSize = true;
            this.labSleepDesc.Location = new System.Drawing.Point(3, 360);
            this.labSleepDesc.Name = "labSleepDesc";
            this.labSleepDesc.Size = new System.Drawing.Size(127, 13);
            this.labSleepDesc.TabIndex = 26;
            this.labSleepDesc.Text = "Sleep time (ms):";
            // 
            // nudSleepTime
            // 
            this.nudSleepTime.Location = new System.Drawing.Point(13, 378);
            this.nudSleepTime.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.nudSleepTime.Name = "nudSleepTime";
            this.nudSleepTime.Size = new System.Drawing.Size(81, 20);
            this.nudSleepTime.TabIndex = 27;
            this.nudSleepTime.Value = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.nudSleepTime.ValueChanged += new System.EventHandler(this.nudSleepTime_ValueChanged);
            // 
            // labDelayDesc
            // 
            this.labDelayDesc.AutoSize = true;
            this.labDelayDesc.Location = new System.Drawing.Point(3, 400);
            this.labDelayDesc.Name = "labDelayDesc";
            this.labDelayDesc.Size = new System.Drawing.Size(127, 13);
            this.labDelayDesc.TabIndex = 26;
            this.labDelayDesc.Text = "Delay Time (us):";
            // 
            // nudDelayTime
            // 
            this.nudDelayTime.Location = new System.Drawing.Point(13, 418);
            this.nudDelayTime.Maximum = new decimal(new int[] {
            10000000,
            0,
            0,
            0});
            this.nudDelayTime.Name = "nudDelayTime";
            this.nudDelayTime.Size = new System.Drawing.Size(81, 20);
            this.nudDelayTime.TabIndex = 27;
            this.nudDelayTime.Value = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.nudDelayTime.ValueChanged += new System.EventHandler(this.nudDelayTime_ValueChanged);
            // 
            // StressSchedulerTPSControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.AutoScrollMinSize = new System.Drawing.Size(148, 275);
            this.Controls.Add(this.lblRampScale);
            this.Controls.Add(this.nudRampTime);
            this.Controls.Add(this.labRampDesc);
#if INSTRUMENTED_SCHEDULER
            this.Controls.Add(this.nudSleepTime);
            this.Controls.Add(this.labSleepDesc);
            this.Controls.Add(this.nudDelayTime);
            this.Controls.Add(this.labDelayDesc);
#endif
            this.Controls.Add(this.nudThreadLife);
            this.Controls.Add(this.labThreadLifeDesc);
            this.Controls.Add(this.trkScaleTPS);
            this.Controls.Add(this.lblScaleTPS);
            this.Controls.Add(label8);
            this.Controls.Add(this.lblReservedThreads);
            this.Controls.Add(this.trkReservedThreads);
            this.Controls.Add(label7);
            this.Controls.Add(panel2);
            this.Controls.Add(panel1);
            this.Controls.Add(this.lblSineWavePhase);
            this.Controls.Add(this.lblSineWavePeriod);
            this.Controls.Add(this.lblSineWaveMagnitude);
            this.Controls.Add(this.trkSineWavePhase);
            this.Controls.Add(this.trkSineWavePeriod);
            this.Controls.Add(label6);
            this.Controls.Add(label5);
            this.Controls.Add(label4);
            this.Controls.Add(this.trkSineWaveMagnitude);
            this.Controls.Add(this.lblSineWaveScale);
            this.Controls.Add(label3);
            this.Controls.Add(this.chkSineWave);
            this.Controls.Add(this.lblActiveThreads);
            this.Controls.Add(this.nudMaxThreads);
            this.Controls.Add(label2);
            this.Controls.Add(label1);
            this.Controls.Add(this.labRampUnit);
            this.Name = "StressSchedulerTPSControl";
            this.Size = new System.Drawing.Size(191, 378);
            ((System.ComponentModel.ISupportInitialize)(this.nudMaxThreads)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkSineWaveMagnitude)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkSineWavePeriod)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkSineWavePhase)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkReservedThreads)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trkScaleTPS)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudThreadLife)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRampTime)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudSleepTime)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDelayTime)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.NumericUpDown nudMaxThreads;
        private System.Windows.Forms.Label lblActiveThreads;
        private System.Windows.Forms.CheckBox chkSineWave;
        private System.Windows.Forms.Label lblSineWaveScale;
        private System.Windows.Forms.TrackBar trkSineWaveMagnitude;
        private System.Windows.Forms.TrackBar trkSineWavePeriod;
        private System.Windows.Forms.TrackBar trkSineWavePhase;
        private System.Windows.Forms.Label lblSineWaveMagnitude;
        private System.Windows.Forms.Label lblSineWavePeriod;
        private System.Windows.Forms.Label lblSineWavePhase;
        private System.Windows.Forms.TrackBar trkReservedThreads;
        private System.Windows.Forms.Label lblReservedThreads;
        private System.Windows.Forms.Label lblScaleTPS;
        private System.Windows.Forms.TrackBar trkScaleTPS;
        private System.Windows.Forms.Label labThreadLifeDesc;
        private System.Windows.Forms.NumericUpDown nudThreadLife;
        private System.Windows.Forms.Label labRampDesc;
        private System.Windows.Forms.NumericUpDown nudRampTime;
        private System.Windows.Forms.Label labRampUnit;
        private System.Windows.Forms.Label lblRampScale;
        private System.Windows.Forms.Label labSleepDesc;
        private System.Windows.Forms.NumericUpDown nudSleepTime;
        private System.Windows.Forms.Label labDelayDesc;
        private System.Windows.Forms.NumericUpDown nudDelayTime;
    }
}
