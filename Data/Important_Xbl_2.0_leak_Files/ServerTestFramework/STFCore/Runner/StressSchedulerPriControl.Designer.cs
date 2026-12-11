namespace ServerTestFramework.Runner
{
    partial class StressSchedulerPriControl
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent ()
        {
            System.Windows.Forms.Label label1;
            System.Windows.Forms.Label label2;
            System.Windows.Forms.Label label3;
            this.lblCurrentThreads = new System.Windows.Forms.Label();
            this.nudMaxThreads = new System.Windows.Forms.NumericUpDown();
            label1 = new System.Windows.Forms.Label();
            label2 = new System.Windows.Forms.Label();
            label3 = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize) (this.nudMaxThreads)).BeginInit();
            this.SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(3, 0);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(82, 13);
            label1.TabIndex = 0;
            label1.Text = "Current threads:";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new System.Drawing.Point(17, 22);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(68, 13);
            label2.TabIndex = 2;
            label2.Text = "Max threads:";
            // 
            // label3
            // 
            label3.Anchor = ((System.Windows.Forms.AnchorStyles) ((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
                        | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            label3.Location = new System.Drawing.Point(3, 58);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(148, 56);
            label3.TabIndex = 4;
            label3.Text = "Throttling was not ported, please use the TPS scheduler for this functionality.";
            // 
            // lblCurrentThreads
            // 
            this.lblCurrentThreads.AutoSize = true;
            this.lblCurrentThreads.Location = new System.Drawing.Point(91, 0);
            this.lblCurrentThreads.Name = "lblCurrentThreads";
            this.lblCurrentThreads.Size = new System.Drawing.Size(10, 13);
            this.lblCurrentThreads.TabIndex = 1;
            this.lblCurrentThreads.Text = "-";
            // 
            // nudMaxThreads
            // 
            this.nudMaxThreads.Location = new System.Drawing.Point(91, 20);
            this.nudMaxThreads.Maximum = new decimal(new int[] {
            600,
            0,
            0,
            0});
            this.nudMaxThreads.Name = "nudMaxThreads";
            this.nudMaxThreads.Size = new System.Drawing.Size(57, 20);
            this.nudMaxThreads.TabIndex = 3;
            this.nudMaxThreads.ValueChanged += new System.EventHandler(this.nupMaxThreads_ValueChanged);
            // 
            // StressSchedulerPriControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.AutoScrollMinSize = new System.Drawing.Size(154, 114);
            this.Controls.Add(label3);
            this.Controls.Add(this.nudMaxThreads);
            this.Controls.Add(label2);
            this.Controls.Add(this.lblCurrentThreads);
            this.Controls.Add(label1);
            this.Name = "StressSchedulerPriControl";
            this.Size = new System.Drawing.Size(154, 114);
            ((System.ComponentModel.ISupportInitialize) (this.nudMaxThreads)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblCurrentThreads;
        private System.Windows.Forms.NumericUpDown nudMaxThreads;

    }
}
