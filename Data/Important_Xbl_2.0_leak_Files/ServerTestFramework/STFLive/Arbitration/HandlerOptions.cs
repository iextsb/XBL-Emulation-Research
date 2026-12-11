using System;
using System.Drawing;
using System.Collections;
using System.ComponentModel;
using System.Windows.Forms;

namespace ServerTestFramework.LiveService.Arbitration
{
	/// <summary>
	/// Summary description for HandlerOptions.
	/// </summary>
	public class HandlerOptions : System.Windows.Forms.Form
	{
		private System.Windows.Forms.Label label1;
		private System.Windows.Forms.Label label2;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.Button button1;
		private System.Windows.Forms.Button button2;
		public System.Windows.Forms.TextBox Delay;
		public System.Windows.Forms.TextBox MaxConn;
		public System.Windows.Forms.RadioButton OptStartStop;
		private System.Windows.Forms.Label label4;
		public  System.Windows.Forms.TextBox textBox1;
		private System.Windows.Forms.Label label5;
		public System.Windows.Forms.Label CurrentConn;
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.Container components = null;

		public HandlerOptions()
		{
			//
			// Required for Windows Form Designer support
			//
			InitializeComponent();

			//
			// TODO: Add any constructor code after InitializeComponent call
			//
		}

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		protected override void Dispose( bool disposing )
		{
			if( disposing )
			{
				if(components != null)
				{
					components.Dispose();
				}
			}
			base.Dispose( disposing );
		}

		#region Windows Form Designer generated code
		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.label1 = new System.Windows.Forms.Label();
			this.Delay = new System.Windows.Forms.TextBox();
			this.label2 = new System.Windows.Forms.Label();
			this.MaxConn = new System.Windows.Forms.TextBox();
			this.label3 = new System.Windows.Forms.Label();
			this.button1 = new System.Windows.Forms.Button();
			this.button2 = new System.Windows.Forms.Button();
			this.OptStartStop = new System.Windows.Forms.RadioButton();
			this.label4 = new System.Windows.Forms.Label();
			this.textBox1 = new System.Windows.Forms.TextBox();
			this.label5 = new System.Windows.Forms.Label();
			this.CurrentConn = new System.Windows.Forms.Label();
			this.SuspendLayout();
			// 
			// label1
			// 
			this.label1.Location = new System.Drawing.Point(32, 40);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(64, 23);
			this.label1.TabIndex = 0;
			this.label1.Text = "Delay";
			// 
			// Delay
			// 
			this.Delay.Location = new System.Drawing.Point(136, 40);
			this.Delay.Name = "Delay";
			this.Delay.TabIndex = 1;
			this.Delay.Text = "200";
			this.Delay.TextChanged += new System.EventHandler(this.Delay_TextChanged);
			// 
			// label2
			// 
			this.label2.Location = new System.Drawing.Point(24, 72);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(104, 23);
			this.label2.TabIndex = 2;
			this.label2.Text = "Max Connections";
			// 
			// MaxConn
			// 
			this.MaxConn.Location = new System.Drawing.Point(136, 72);
			this.MaxConn.Name = "MaxConn";
			this.MaxConn.TabIndex = 3;
			this.MaxConn.Text = "4";
			// 
			// label3
			// 
			this.label3.Location = new System.Drawing.Point(248, 32);
			this.label3.Name = "label3";
			this.label3.Size = new System.Drawing.Size(32, 16);
			this.label3.TabIndex = 4;
			this.label3.Text = "ms";
			// 
			// button1
			// 
			this.button1.Location = new System.Drawing.Point(32, 176);
			this.button1.Name = "button1";
			this.button1.TabIndex = 5;
			this.button1.Text = "ok";
			this.button1.Click += new System.EventHandler(this.button1_Click);
			// 
			// button2
			// 
			this.button2.Location = new System.Drawing.Point(152, 176);
			this.button2.Name = "button2";
			this.button2.TabIndex = 6;
			this.button2.Text = "Close";
			this.button2.Click += new System.EventHandler(this.button2_Click);
			// 
			// OptStartStop
			// 
			this.OptStartStop.Location = new System.Drawing.Point(32, 104);
			this.OptStartStop.Name = "OptStartStop";
			this.OptStartStop.Size = new System.Drawing.Size(192, 24);
			this.OptStartStop.TabIndex = 7;
			this.OptStartStop.Text = "Stop Listner";
			this.OptStartStop.CheckedChanged += new System.EventHandler(this.radioButton1_CheckedChanged);
			// 
			// label4
			// 
			this.label4.Location = new System.Drawing.Point(32, 144);
			this.label4.Name = "label4";
			this.label4.Size = new System.Drawing.Size(96, 16);
			this.label4.TabIndex = 8;
			this.label4.Text = "% Error returned:";
			// 
			// textBox1
			// 
			this.textBox1.Location = new System.Drawing.Point(144, 144);
			this.textBox1.MaxLength = 3;
			this.textBox1.Name = "textBox1";
			this.textBox1.TabIndex = 9;
			this.textBox1.Text = "0";
			// 
			// label5
			// 
			this.label5.Location = new System.Drawing.Point(32, 8);
			this.label5.Name = "label5";
			this.label5.Size = new System.Drawing.Size(128, 23);
			this.label5.TabIndex = 10;
			this.label5.Text = "Current # Connections";
			// 
			// CurrentConn
			// 
			this.CurrentConn.Location = new System.Drawing.Point(168, 8);
			this.CurrentConn.Name = "CurrentConn";
			this.CurrentConn.TabIndex = 11;
			this.CurrentConn.Text = "label6";
			// 
			// HandlerOptions
			// 
			this.AutoScaleBaseSize = new System.Drawing.Size(5, 13);
			this.ClientSize = new System.Drawing.Size(288, 230);
			this.Controls.Add(this.CurrentConn);
			this.Controls.Add(this.label5);
			this.Controls.Add(this.textBox1);
			this.Controls.Add(this.label4);
			this.Controls.Add(this.OptStartStop);
			this.Controls.Add(this.button2);
			this.Controls.Add(this.button1);
			this.Controls.Add(this.label3);
			this.Controls.Add(this.MaxConn);
			this.Controls.Add(this.label2);
			this.Controls.Add(this.Delay);
			this.Controls.Add(this.label1);
			this.Name = "HandlerOptions";
			this.Text = "HandlerOptions";
			this.ResumeLayout(false);

		}
		#endregion

		private void button1_Click(object sender, System.EventArgs e)
		{
			int perr= Convert.ToInt32(textBox1.Text);
			if( perr<100)
			{
				this.DialogResult= DialogResult.OK;
				this.Close();
			}
			else
				textBox1.Text="Error enty  between 1 &100";
		}

		private void button2_Click(object sender, System.EventArgs e)
		{
			this.DialogResult= DialogResult.Cancel;
			this.Close();
		}

		private void radioButton1_CheckedChanged(object sender, System.EventArgs e)
		{
		
		}

		private void Delay_TextChanged(object sender, System.EventArgs e)
		{
		
		}
	}
}
