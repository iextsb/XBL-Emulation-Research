namespace AntiDos
{
    public partial class AntiDosForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose (bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent ()
        {
            this.components = new System.ComponentModel.Container();
            System.Windows.Forms.Label label1;
            System.Windows.Forms.Label label2;
            System.Windows.Forms.Label label3;
            System.Windows.Forms.Label label4;
            System.Windows.Forms.GroupBox groupBox1;
            System.Windows.Forms.GroupBox groupBox2;
            System.Windows.Forms.Label label5;
            System.Windows.Forms.GroupBox groupBox3;
            System.Windows.Forms.Label label13;
            System.Windows.Forms.Label label12;
            System.Windows.Forms.Label label11;
            System.Windows.Forms.Label label10;
            System.Windows.Forms.Label label9;
            System.Windows.Forms.Label label8;
            System.Windows.Forms.Label label7;
            System.Windows.Forms.Label label6;
            System.Windows.Forms.Label label14;
            System.Windows.Forms.Label label15;
            System.Windows.Forms.Label label16;
            System.Windows.Forms.Label label17;
            this.lblMaxClients = new System.Windows.Forms.Label();
            this.lblFileName = new System.Windows.Forms.Label();
            this.butLoadClientList = new System.Windows.Forms.Button();
            this.nudNumClockwork = new System.Windows.Forms.NumericUpDown();
            this.nudClientCount = new System.Windows.Forms.NumericUpDown();
            this.lblBlockingThreshold = new System.Windows.Forms.Label();
            this.lblThrottlingThreshold = new System.Windows.Forms.Label();
            this.lblTrackingThreshold = new System.Windows.Forms.Label();
            this.lblExpectState = new System.Windows.Forms.Label();
            this.lblAvgReqPerClient = new System.Windows.Forms.Label();
            this.lblActiveClients = new System.Windows.Forms.Label();
            this.lblReqInProg = new System.Windows.Forms.Label();
            this.lblTestCase = new System.Windows.Forms.Label();
            this.ofdClientList = new System.Windows.Forms.OpenFileDialog();
            this.tmrCurrentValues = new System.Windows.Forms.Timer(this.components);
            this.lblNumHuman = new System.Windows.Forms.Label();
            this.nudNumConstant = new System.Windows.Forms.NumericUpDown();
            this.nudNumFlood = new System.Windows.Forms.NumericUpDown();
            this.nudNumRelentless = new System.Windows.Forms.NumericUpDown();
            label1 = new System.Windows.Forms.Label();
            label2 = new System.Windows.Forms.Label();
            label3 = new System.Windows.Forms.Label();
            label4 = new System.Windows.Forms.Label();
            groupBox1 = new System.Windows.Forms.GroupBox();
            groupBox2 = new System.Windows.Forms.GroupBox();
            label5 = new System.Windows.Forms.Label();
            groupBox3 = new System.Windows.Forms.GroupBox();
            label13 = new System.Windows.Forms.Label();
            label12 = new System.Windows.Forms.Label();
            label11 = new System.Windows.Forms.Label();
            label10 = new System.Windows.Forms.Label();
            label9 = new System.Windows.Forms.Label();
            label8 = new System.Windows.Forms.Label();
            label7 = new System.Windows.Forms.Label();
            label6 = new System.Windows.Forms.Label();
            label14 = new System.Windows.Forms.Label();
            label15 = new System.Windows.Forms.Label();
            label16 = new System.Windows.Forms.Label();
            label17 = new System.Windows.Forms.Label();
            groupBox1.SuspendLayout();
            groupBox2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize) (this.nudNumClockwork)).BeginInit();
            ((System.ComponentModel.ISupportInitialize) (this.nudClientCount)).BeginInit();
            groupBox3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize) (this.nudNumConstant)).BeginInit();
            ((System.ComponentModel.ISupportInitialize) (this.nudNumFlood)).BeginInit();
            ((System.ComponentModel.ISupportInitialize) (this.nudNumRelentless)).BeginInit();
            this.SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(76, 21);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(90, 13);
            label1.TabIndex = 1;
            label1.Text = "Number of Clients";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte) (0)));
            label2.Location = new System.Drawing.Point(6, 45);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(48, 13);
            label2.TabIndex = 3;
            label2.Text = "Current";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new System.Drawing.Point(6, 58);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(57, 13);
            label3.TabIndex = 4;
            label3.Text = "File Name:";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new System.Drawing.Point(6, 71);
            label4.Name = "label4";
            label4.Size = new System.Drawing.Size(64, 13);
            label4.TabIndex = 5;
            label4.Text = "Max Clients:";
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(this.lblMaxClients);
            groupBox1.Controls.Add(this.lblFileName);
            groupBox1.Controls.Add(label4);
            groupBox1.Controls.Add(label3);
            groupBox1.Controls.Add(label2);
            groupBox1.Controls.Add(this.butLoadClientList);
            groupBox1.Location = new System.Drawing.Point(12, 12);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new System.Drawing.Size(230, 97);
            groupBox1.TabIndex = 8;
            groupBox1.TabStop = false;
            groupBox1.Text = "Clients";
            // 
            // lblMaxClients
            // 
            this.lblMaxClients.AutoSize = true;
            this.lblMaxClients.Location = new System.Drawing.Point(76, 71);
            this.lblMaxClients.Name = "lblMaxClients";
            this.lblMaxClients.Size = new System.Drawing.Size(10, 13);
            this.lblMaxClients.TabIndex = 7;
            this.lblMaxClients.Text = "-";
            // 
            // lblFileName
            // 
            this.lblFileName.AutoSize = true;
            this.lblFileName.Location = new System.Drawing.Point(76, 58);
            this.lblFileName.Name = "lblFileName";
            this.lblFileName.Size = new System.Drawing.Size(10, 13);
            this.lblFileName.TabIndex = 6;
            this.lblFileName.Text = "-";
            // 
            // butLoadClientList
            // 
            this.butLoadClientList.Location = new System.Drawing.Point(6, 19);
            this.butLoadClientList.Name = "butLoadClientList";
            this.butLoadClientList.Size = new System.Drawing.Size(97, 23);
            this.butLoadClientList.TabIndex = 2;
            this.butLoadClientList.Text = "Load Client List";
            this.butLoadClientList.UseVisualStyleBackColor = true;
            this.butLoadClientList.Click += new System.EventHandler(this.butLoadClientList_Click);
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(label17);
            groupBox2.Controls.Add(this.nudNumRelentless);
            groupBox2.Controls.Add(label16);
            groupBox2.Controls.Add(this.nudNumFlood);
            groupBox2.Controls.Add(label15);
            groupBox2.Controls.Add(this.nudNumConstant);
            groupBox2.Controls.Add(this.lblNumHuman);
            groupBox2.Controls.Add(label14);
            groupBox2.Controls.Add(label5);
            groupBox2.Controls.Add(this.nudNumClockwork);
            groupBox2.Controls.Add(this.nudClientCount);
            groupBox2.Controls.Add(label1);
            groupBox2.Location = new System.Drawing.Point(12, 115);
            groupBox2.Name = "groupBox2";
            groupBox2.Size = new System.Drawing.Size(230, 174);
            groupBox2.TabIndex = 9;
            groupBox2.TabStop = false;
            groupBox2.Text = "Settings";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new System.Drawing.Point(76, 66);
            label5.Name = "label5";
            label5.Size = new System.Drawing.Size(97, 13);
            label5.TabIndex = 3;
            label5.Text = "Number Clockwork";
            // 
            // nudNumClockwork
            // 
            this.nudNumClockwork.Location = new System.Drawing.Point(6, 64);
            this.nudNumClockwork.Name = "nudNumClockwork";
            this.nudNumClockwork.Size = new System.Drawing.Size(64, 20);
            this.nudNumClockwork.TabIndex = 2;
            this.nudNumClockwork.ValueChanged += new System.EventHandler(this.nudPercentAbnormal_ValueChanged);
            // 
            // nudClientCount
            // 
            this.nudClientCount.Location = new System.Drawing.Point(6, 19);
            this.nudClientCount.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.nudClientCount.Name = "nudClientCount";
            this.nudClientCount.Size = new System.Drawing.Size(64, 20);
            this.nudClientCount.TabIndex = 0;
            this.nudClientCount.ValueChanged += new System.EventHandler(this.nudClientCount_ValueChanged);
            // 
            // groupBox3
            // 
            groupBox3.Controls.Add(this.lblBlockingThreshold);
            groupBox3.Controls.Add(this.lblThrottlingThreshold);
            groupBox3.Controls.Add(this.lblTrackingThreshold);
            groupBox3.Controls.Add(this.lblExpectState);
            groupBox3.Controls.Add(this.lblAvgReqPerClient);
            groupBox3.Controls.Add(this.lblActiveClients);
            groupBox3.Controls.Add(this.lblReqInProg);
            groupBox3.Controls.Add(this.lblTestCase);
            groupBox3.Controls.Add(label13);
            groupBox3.Controls.Add(label12);
            groupBox3.Controls.Add(label11);
            groupBox3.Controls.Add(label10);
            groupBox3.Controls.Add(label9);
            groupBox3.Controls.Add(label8);
            groupBox3.Controls.Add(label7);
            groupBox3.Controls.Add(label6);
            groupBox3.Location = new System.Drawing.Point(12, 295);
            groupBox3.Name = "groupBox3";
            groupBox3.Size = new System.Drawing.Size(230, 150);
            groupBox3.TabIndex = 10;
            groupBox3.TabStop = false;
            groupBox3.Text = "Current Values";
            // 
            // lblBlockingThreshold
            // 
            this.lblBlockingThreshold.AutoSize = true;
            this.lblBlockingThreshold.Location = new System.Drawing.Point(114, 125);
            this.lblBlockingThreshold.Name = "lblBlockingThreshold";
            this.lblBlockingThreshold.Size = new System.Drawing.Size(10, 13);
            this.lblBlockingThreshold.TabIndex = 15;
            this.lblBlockingThreshold.Text = "-";
            // 
            // lblThrottlingThreshold
            // 
            this.lblThrottlingThreshold.AutoSize = true;
            this.lblThrottlingThreshold.Location = new System.Drawing.Point(114, 112);
            this.lblThrottlingThreshold.Name = "lblThrottlingThreshold";
            this.lblThrottlingThreshold.Size = new System.Drawing.Size(10, 13);
            this.lblThrottlingThreshold.TabIndex = 14;
            this.lblThrottlingThreshold.Text = "-";
            // 
            // lblTrackingThreshold
            // 
            this.lblTrackingThreshold.AutoSize = true;
            this.lblTrackingThreshold.Location = new System.Drawing.Point(114, 99);
            this.lblTrackingThreshold.Name = "lblTrackingThreshold";
            this.lblTrackingThreshold.Size = new System.Drawing.Size(10, 13);
            this.lblTrackingThreshold.TabIndex = 13;
            this.lblTrackingThreshold.Text = "-";
            // 
            // lblExpectState
            // 
            this.lblExpectState.AutoSize = true;
            this.lblExpectState.Location = new System.Drawing.Point(122, 77);
            this.lblExpectState.Name = "lblExpectState";
            this.lblExpectState.Size = new System.Drawing.Size(10, 13);
            this.lblExpectState.TabIndex = 12;
            this.lblExpectState.Text = "-";
            // 
            // lblAvgReqPerClient
            // 
            this.lblAvgReqPerClient.AutoSize = true;
            this.lblAvgReqPerClient.Location = new System.Drawing.Point(122, 64);
            this.lblAvgReqPerClient.Name = "lblAvgReqPerClient";
            this.lblAvgReqPerClient.Size = new System.Drawing.Size(10, 13);
            this.lblAvgReqPerClient.TabIndex = 11;
            this.lblAvgReqPerClient.Text = "-";
            // 
            // lblActiveClients
            // 
            this.lblActiveClients.AutoSize = true;
            this.lblActiveClients.Location = new System.Drawing.Point(122, 51);
            this.lblActiveClients.Name = "lblActiveClients";
            this.lblActiveClients.Size = new System.Drawing.Size(10, 13);
            this.lblActiveClients.TabIndex = 10;
            this.lblActiveClients.Text = "-";
            // 
            // lblReqInProg
            // 
            this.lblReqInProg.AutoSize = true;
            this.lblReqInProg.Location = new System.Drawing.Point(122, 38);
            this.lblReqInProg.Name = "lblReqInProg";
            this.lblReqInProg.Size = new System.Drawing.Size(10, 13);
            this.lblReqInProg.TabIndex = 9;
            this.lblReqInProg.Text = "-";
            // 
            // lblTestCase
            // 
            this.lblTestCase.AutoSize = true;
            this.lblTestCase.Location = new System.Drawing.Point(62, 16);
            this.lblTestCase.Name = "lblTestCase";
            this.lblTestCase.Size = new System.Drawing.Size(10, 13);
            this.lblTestCase.TabIndex = 8;
            this.lblTestCase.Text = "-";
            // 
            // label13
            // 
            label13.AutoSize = true;
            label13.Location = new System.Drawing.Point(6, 77);
            label13.Name = "label13";
            label13.Size = new System.Drawing.Size(83, 13);
            label13.TabIndex = 7;
            label13.Text = "Expected State:";
            // 
            // label12
            // 
            label12.AutoSize = true;
            label12.Location = new System.Drawing.Point(6, 125);
            label12.Name = "label12";
            label12.Size = new System.Drawing.Size(101, 13);
            label12.TabIndex = 6;
            label12.Text = "Blocking Threshold:";
            // 
            // label11
            // 
            label11.AutoSize = true;
            label11.Location = new System.Drawing.Point(6, 112);
            label11.Name = "label11";
            label11.Size = new System.Drawing.Size(104, 13);
            label11.TabIndex = 5;
            label11.Text = "Throttling Threshold:";
            // 
            // label10
            // 
            label10.AutoSize = true;
            label10.Location = new System.Drawing.Point(6, 64);
            label10.Name = "label10";
            label10.Size = new System.Drawing.Size(114, 13);
            label10.TabIndex = 4;
            label10.Text = "Avg Requests / Client:";
            // 
            // label9
            // 
            label9.AutoSize = true;
            label9.Location = new System.Drawing.Point(6, 51);
            label9.Name = "label9";
            label9.Size = new System.Drawing.Size(74, 13);
            label9.TabIndex = 3;
            label9.Text = "Active Clients:";
            // 
            // label8
            // 
            label8.AutoSize = true;
            label8.Location = new System.Drawing.Point(6, 38);
            label8.Name = "label8";
            label8.Size = new System.Drawing.Size(110, 13);
            label8.TabIndex = 2;
            label8.Text = "Requests in Progress:";
            // 
            // label7
            // 
            label7.AutoSize = true;
            label7.Location = new System.Drawing.Point(6, 99);
            label7.Name = "label7";
            label7.Size = new System.Drawing.Size(102, 13);
            label7.TabIndex = 1;
            label7.Text = "Tracking Threshold:";
            // 
            // label6
            // 
            label6.AutoSize = true;
            label6.Location = new System.Drawing.Point(6, 16);
            label6.Name = "label6";
            label6.Size = new System.Drawing.Size(58, 13);
            label6.TabIndex = 0;
            label6.Text = "Test Case:";
            // 
            // ofdClientList
            // 
            this.ofdClientList.DefaultExt = "xml";
            this.ofdClientList.Filter = "XML files|*.xml";
            this.ofdClientList.Title = "Load Client List";
            // 
            // tmrCurrentValues
            // 
            this.tmrCurrentValues.Enabled = true;
            this.tmrCurrentValues.Interval = 1000;
            this.tmrCurrentValues.Tick += new System.EventHandler(this.tmrCurrentValues_Tick);
            // 
            // label14
            // 
            label14.AutoSize = true;
            label14.Location = new System.Drawing.Point(76, 44);
            label14.Name = "label14";
            label14.Size = new System.Drawing.Size(81, 13);
            label14.TabIndex = 4;
            label14.Text = "Number Human";
            // 
            // lblNumHuman
            // 
            this.lblNumHuman.AutoSize = true;
            this.lblNumHuman.Location = new System.Drawing.Point(6, 44);
            this.lblNumHuman.Name = "lblNumHuman";
            this.lblNumHuman.Size = new System.Drawing.Size(10, 13);
            this.lblNumHuman.TabIndex = 5;
            this.lblNumHuman.Text = "-";
            // 
            // nudNumConstant
            // 
            this.nudNumConstant.Location = new System.Drawing.Point(6, 90);
            this.nudNumConstant.Name = "nudNumConstant";
            this.nudNumConstant.Size = new System.Drawing.Size(64, 20);
            this.nudNumConstant.TabIndex = 6;
            this.nudNumConstant.ValueChanged += new System.EventHandler(this.nudNumConstant_ValueChanged);
            // 
            // label15
            // 
            label15.AutoSize = true;
            label15.Location = new System.Drawing.Point(76, 92);
            label15.Name = "label15";
            label15.Size = new System.Drawing.Size(89, 13);
            label15.TabIndex = 7;
            label15.Text = "Number Constant";
            // 
            // nudNumFlood
            // 
            this.nudNumFlood.Location = new System.Drawing.Point(6, 116);
            this.nudNumFlood.Name = "nudNumFlood";
            this.nudNumFlood.Size = new System.Drawing.Size(64, 20);
            this.nudNumFlood.TabIndex = 8;
            this.nudNumFlood.ValueChanged += new System.EventHandler(this.nudNumFlood_ValueChanged);
            // 
            // label16
            // 
            label16.AutoSize = true;
            label16.Location = new System.Drawing.Point(76, 118);
            label16.Name = "label16";
            label16.Size = new System.Drawing.Size(73, 13);
            label16.TabIndex = 9;
            label16.Text = "Number Flood";
            // 
            // nudNumRelentless
            // 
            this.nudNumRelentless.Location = new System.Drawing.Point(6, 142);
            this.nudNumRelentless.Name = "nudNumRelentless";
            this.nudNumRelentless.Size = new System.Drawing.Size(64, 20);
            this.nudNumRelentless.TabIndex = 10;
            this.nudNumRelentless.ValueChanged += new System.EventHandler(this.nudNumRelentless_ValueChanged);
            // 
            // label17
            // 
            label17.AutoSize = true;
            label17.Location = new System.Drawing.Point(76, 144);
            label17.Name = "label17";
            label17.Size = new System.Drawing.Size(96, 13);
            label17.TabIndex = 11;
            label17.Text = "Number Relentless";
            // 
            // AntiDosForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(254, 455);
            this.Controls.Add(groupBox3);
            this.Controls.Add(groupBox2);
            this.Controls.Add(groupBox1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "AntiDosForm";
            this.Text = "AntiDos Settings";
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            groupBox2.ResumeLayout(false);
            groupBox2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize) (this.nudNumClockwork)).EndInit();
            ((System.ComponentModel.ISupportInitialize) (this.nudClientCount)).EndInit();
            groupBox3.ResumeLayout(false);
            groupBox3.PerformLayout();
            ((System.ComponentModel.ISupportInitialize) (this.nudNumConstant)).EndInit();
            ((System.ComponentModel.ISupportInitialize) (this.nudNumFlood)).EndInit();
            ((System.ComponentModel.ISupportInitialize) (this.nudNumRelentless)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.NumericUpDown nudClientCount;
        private System.Windows.Forms.Button butLoadClientList;
        private System.Windows.Forms.Label lblFileName;
        private System.Windows.Forms.Label lblMaxClients;
        private System.Windows.Forms.NumericUpDown nudNumClockwork;
        private System.Windows.Forms.Label lblExpectState;
        private System.Windows.Forms.Label lblAvgReqPerClient;
        private System.Windows.Forms.Label lblActiveClients;
        private System.Windows.Forms.Label lblReqInProg;
        private System.Windows.Forms.Label lblTestCase;
        private System.Windows.Forms.Label lblBlockingThreshold;
        private System.Windows.Forms.Label lblThrottlingThreshold;
        private System.Windows.Forms.Label lblTrackingThreshold;
        private System.Windows.Forms.OpenFileDialog ofdClientList;
        private System.Windows.Forms.Timer tmrCurrentValues;
        private System.Windows.Forms.Label lblNumHuman;
        private System.Windows.Forms.NumericUpDown nudNumConstant;
        private System.Windows.Forms.NumericUpDown nudNumFlood;
        private System.Windows.Forms.NumericUpDown nudNumRelentless;
    }
}