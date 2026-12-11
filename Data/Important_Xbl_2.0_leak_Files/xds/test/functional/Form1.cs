using System;
using System.Drawing;
using System.Collections;
using System.ComponentModel;
using System.Windows.Forms;
using System.Data;
using System.Xml;
using System.Net;
using System.Net.Sockets;



namespace xonline.server.download.test.functional 
{
	/// <summary>
	/// Summary description for Form1.
	/// </summary>
	public class MainWindow : System.Windows.Forms.Form
	{
        private System.Windows.Forms.MenuItem menuItem1;
        private System.Windows.Forms.ContextMenu MainMenu;
        private System.Windows.Forms.GroupBox ReflectionGroupBox;
        private System.Windows.Forms.Button Start;
        private System.Windows.Forms.Label ProtocolVersionLabel;
        private System.Windows.Forms.TextBox ProtocolVersion;
        private System.Windows.Forms.Label RequestTypeLabel;
        private System.Windows.Forms.ComboBox RequestType;
        private System.Windows.Forms.Label ReturnPacketSizeLabel;
        private System.Windows.Forms.TextBox ReturnPacketSize;
        private System.Windows.Forms.Label PayloadLabel;
        private System.Windows.Forms.TextBox Payload;
        private System.Windows.Forms.GroupBox ResultGB;
        private System.Windows.Forms.TextBox Results;
        private System.Windows.Forms.GroupBox LogDataGB;
        private System.Windows.Forms.Label SerialNumberLabel;
        private System.Windows.Forms.TextBox SerialNumber;
        private System.Windows.Forms.Label PPALabel;
        private System.Windows.Forms.TextBox PPA1;
        private System.Windows.Forms.Label LogDataLabel;
        private System.Windows.Forms.TextBox LogData;
        private System.Windows.Forms.Button Clear;
        private System.Windows.Forms.Label XDSIPLabel;
        private System.Windows.Forms.TextBox IP;
        private System.Windows.Forms.Label PortLabel;
        private System.Windows.Forms.TextBox Port;
        private System.Windows.Forms.Label NoticeLabel;
        private System.Windows.Forms.Label AnyPortLabel;
        private System.Windows.Forms.Label SecondaryPacketSizeLabel;
        private System.Windows.Forms.TextBox SecondaryPacketSize;
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.Container components = null;

		public MainWindow()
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
				if (components != null) 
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
            this.MainMenu = new System.Windows.Forms.ContextMenu();
            this.menuItem1 = new System.Windows.Forms.MenuItem();
            this.ReflectionGroupBox = new System.Windows.Forms.GroupBox();
            this.SecondaryPacketSize = new System.Windows.Forms.TextBox();
            this.SecondaryPacketSizeLabel = new System.Windows.Forms.Label();
            this.AnyPortLabel = new System.Windows.Forms.Label();
            this.Port = new System.Windows.Forms.TextBox();
            this.PortLabel = new System.Windows.Forms.Label();
            this.IP = new System.Windows.Forms.TextBox();
            this.XDSIPLabel = new System.Windows.Forms.Label();
            this.Payload = new System.Windows.Forms.TextBox();
            this.PayloadLabel = new System.Windows.Forms.Label();
            this.ReturnPacketSize = new System.Windows.Forms.TextBox();
            this.ReturnPacketSizeLabel = new System.Windows.Forms.Label();
            this.RequestType = new System.Windows.Forms.ComboBox();
            this.RequestTypeLabel = new System.Windows.Forms.Label();
            this.ProtocolVersion = new System.Windows.Forms.TextBox();
            this.ProtocolVersionLabel = new System.Windows.Forms.Label();
            this.Start = new System.Windows.Forms.Button();
            this.ResultGB = new System.Windows.Forms.GroupBox();
            this.Results = new System.Windows.Forms.TextBox();
            this.LogDataGB = new System.Windows.Forms.GroupBox();
            this.LogData = new System.Windows.Forms.TextBox();
            this.LogDataLabel = new System.Windows.Forms.Label();
            this.PPA1 = new System.Windows.Forms.TextBox();
            this.PPALabel = new System.Windows.Forms.Label();
            this.SerialNumber = new System.Windows.Forms.TextBox();
            this.SerialNumberLabel = new System.Windows.Forms.Label();
            this.NoticeLabel = new System.Windows.Forms.Label();
            this.Clear = new System.Windows.Forms.Button();
            this.ReflectionGroupBox.SuspendLayout();
            this.ResultGB.SuspendLayout();
            this.LogDataGB.SuspendLayout();
            this.SuspendLayout();
            // 
            // MainMenu
            // 
            this.MainMenu.MenuItems.AddRange(new System.Windows.Forms.MenuItem[] {
                                                                                     this.menuItem1});
            // 
            // menuItem1
            // 
            this.menuItem1.Index = 0;
            this.menuItem1.Text = "Settings";
            // 
            // ReflectionGroupBox
            // 
            this.ReflectionGroupBox.Controls.AddRange(new System.Windows.Forms.Control[] {
                                                                                             this.SecondaryPacketSize,
                                                                                             this.SecondaryPacketSizeLabel,
                                                                                             this.AnyPortLabel,
                                                                                             this.Port,
                                                                                             this.PortLabel,
                                                                                             this.IP,
                                                                                             this.XDSIPLabel,
                                                                                             this.Payload,
                                                                                             this.PayloadLabel,
                                                                                             this.ReturnPacketSize,
                                                                                             this.ReturnPacketSizeLabel,
                                                                                             this.RequestType,
                                                                                             this.RequestTypeLabel,
                                                                                             this.ProtocolVersion,
                                                                                             this.ProtocolVersionLabel});
            this.ReflectionGroupBox.Location = new System.Drawing.Point(8, 16);
            this.ReflectionGroupBox.Name = "ReflectionGroupBox";
            this.ReflectionGroupBox.Size = new System.Drawing.Size(616, 168);
            this.ReflectionGroupBox.TabIndex = 0;
            this.ReflectionGroupBox.TabStop = false;
            this.ReflectionGroupBox.Text = "Reflection Request";
            // 
            // SecondaryPacketSize
            // 
            this.SecondaryPacketSize.Enabled = false;
            this.SecondaryPacketSize.Location = new System.Drawing.Point(120, 104);
            this.SecondaryPacketSize.Name = "SecondaryPacketSize";
            this.SecondaryPacketSize.Size = new System.Drawing.Size(40, 20);
            this.SecondaryPacketSize.TabIndex = 14;
            this.SecondaryPacketSize.Text = "128";
            // 
            // SecondaryPacketSizeLabel
            // 
            this.SecondaryPacketSizeLabel.Enabled = false;
            this.SecondaryPacketSizeLabel.Location = new System.Drawing.Point(8, 96);
            this.SecondaryPacketSizeLabel.Name = "SecondaryPacketSizeLabel";
            this.SecondaryPacketSizeLabel.Size = new System.Drawing.Size(104, 32);
            this.SecondaryPacketSizeLabel.TabIndex = 13;
            this.SecondaryPacketSizeLabel.Text = "Secondary Packet Size";
            this.SecondaryPacketSizeLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // AnyPortLabel
            // 
            this.AnyPortLabel.Location = new System.Drawing.Point(464, 80);
            this.AnyPortLabel.Name = "AnyPortLabel";
            this.AnyPortLabel.TabIndex = 12;
            this.AnyPortLabel.Text = "Use 0 for any port";
            // 
            // Port
            // 
            this.Port.Location = new System.Drawing.Point(520, 56);
            this.Port.Name = "Port";
            this.Port.Size = new System.Drawing.Size(88, 20);
            this.Port.TabIndex = 11;
            this.Port.Text = "0";
            // 
            // PortLabel
            // 
            this.PortLabel.Location = new System.Drawing.Point(464, 56);
            this.PortLabel.Name = "PortLabel";
            this.PortLabel.Size = new System.Drawing.Size(56, 24);
            this.PortLabel.TabIndex = 10;
            this.PortLabel.Text = "Port";
            // 
            // IP
            // 
            this.IP.Location = new System.Drawing.Point(288, 56);
            this.IP.Name = "IP";
            this.IP.Size = new System.Drawing.Size(160, 20);
            this.IP.TabIndex = 9;
            this.IP.Text = "192.168.86.173";
            // 
            // XDSIPLabel
            // 
            this.XDSIPLabel.Location = new System.Drawing.Point(208, 56);
            this.XDSIPLabel.Name = "XDSIPLabel";
            this.XDSIPLabel.Size = new System.Drawing.Size(48, 23);
            this.XDSIPLabel.TabIndex = 8;
            this.XDSIPLabel.Text = "XDS IP";
            this.XDSIPLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // Payload
            // 
            this.Payload.Location = new System.Drawing.Point(120, 136);
            this.Payload.Name = "Payload";
            this.Payload.Size = new System.Drawing.Size(488, 20);
            this.Payload.TabIndex = 7;
            this.Payload.Text = "*";
            // 
            // PayloadLabel
            // 
            this.PayloadLabel.Location = new System.Drawing.Point(8, 136);
            this.PayloadLabel.Name = "PayloadLabel";
            this.PayloadLabel.Size = new System.Drawing.Size(96, 16);
            this.PayloadLabel.TabIndex = 6;
            this.PayloadLabel.Text = "Payload";
            this.PayloadLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // ReturnPacketSize
            // 
            this.ReturnPacketSize.Location = new System.Drawing.Point(120, 56);
            this.ReturnPacketSize.Name = "ReturnPacketSize";
            this.ReturnPacketSize.Size = new System.Drawing.Size(40, 20);
            this.ReturnPacketSize.TabIndex = 5;
            this.ReturnPacketSize.Text = "128";
            // 
            // ReturnPacketSizeLabel
            // 
            this.ReturnPacketSizeLabel.Location = new System.Drawing.Point(8, 56);
            this.ReturnPacketSizeLabel.Name = "ReturnPacketSizeLabel";
            this.ReturnPacketSizeLabel.Size = new System.Drawing.Size(104, 16);
            this.ReturnPacketSizeLabel.TabIndex = 4;
            this.ReturnPacketSizeLabel.Text = "Return Packet Size";
            this.ReturnPacketSizeLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // RequestType
            // 
            this.RequestType.Items.AddRange(new object[] {
                                                             "XDS_REQUEST_TYPES.REFLECT_SAMEIPPORT",
                                                             "XDS_REQUEST_TYPES.REFLECT_DIFFERENTIP",
                                                             "XDS_REQUEST_TYPES.REFLECT_SAMEIP_DIFFERENTPORT",
                                                             "XDS_REQUEST_TYPES.REFLECT_ICMP",
                                                             "XDS_REQUEST_TYPES.REFLECT_LOG"});
            this.RequestType.Location = new System.Drawing.Point(288, 24);
            this.RequestType.Name = "RequestType";
            this.RequestType.Size = new System.Drawing.Size(320, 21);
            this.RequestType.TabIndex = 3;
            this.RequestType.Text = "XDS_REQUEST_TYPES.REFLECT_SAMEIPPORT";
            this.RequestType.SelectedIndexChanged += new System.EventHandler(this.RequestType_SelectedIndexChanged);
            // 
            // RequestTypeLabel
            // 
            this.RequestTypeLabel.Location = new System.Drawing.Point(208, 24);
            this.RequestTypeLabel.Name = "RequestTypeLabel";
            this.RequestTypeLabel.Size = new System.Drawing.Size(80, 16);
            this.RequestTypeLabel.TabIndex = 2;
            this.RequestTypeLabel.Text = "Request Type";
            this.RequestTypeLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // ProtocolVersion
            // 
            this.ProtocolVersion.Location = new System.Drawing.Point(120, 24);
            this.ProtocolVersion.Name = "ProtocolVersion";
            this.ProtocolVersion.Size = new System.Drawing.Size(40, 20);
            this.ProtocolVersion.TabIndex = 1;
            this.ProtocolVersion.Text = "1";
            // 
            // ProtocolVersionLabel
            // 
            this.ProtocolVersionLabel.Location = new System.Drawing.Point(8, 24);
            this.ProtocolVersionLabel.Name = "ProtocolVersionLabel";
            this.ProtocolVersionLabel.Size = new System.Drawing.Size(88, 16);
            this.ProtocolVersionLabel.TabIndex = 0;
            this.ProtocolVersionLabel.Text = "Protocol Version";
            this.ProtocolVersionLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // Start
            // 
            this.Start.Location = new System.Drawing.Point(520, 544);
            this.Start.Name = "Start";
            this.Start.Size = new System.Drawing.Size(104, 24);
            this.Start.TabIndex = 1;
            this.Start.Text = "Send";
            this.Start.Click += new System.EventHandler(this.Start_Click);
            // 
            // ResultGB
            // 
            this.ResultGB.Controls.AddRange(new System.Windows.Forms.Control[] {
                                                                                   this.Results});
            this.ResultGB.Location = new System.Drawing.Point(8, 288);
            this.ResultGB.Name = "ResultGB";
            this.ResultGB.Size = new System.Drawing.Size(616, 248);
            this.ResultGB.TabIndex = 3;
            this.ResultGB.TabStop = false;
            this.ResultGB.Text = "Results";
            // 
            // Results
            // 
            this.Results.AcceptsReturn = true;
            this.Results.AcceptsTab = true;
            this.Results.Location = new System.Drawing.Point(8, 16);
            this.Results.Multiline = true;
            this.Results.Name = "Results";
            this.Results.ReadOnly = true;
            this.Results.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.Results.Size = new System.Drawing.Size(600, 224);
            this.Results.TabIndex = 0;
            this.Results.Text = "";
            // 
            // LogDataGB
            // 
            this.LogDataGB.Controls.AddRange(new System.Windows.Forms.Control[] {
                                                                                    this.LogData,
                                                                                    this.LogDataLabel,
                                                                                    this.PPA1,
                                                                                    this.PPALabel,
                                                                                    this.SerialNumber,
                                                                                    this.SerialNumberLabel});
            this.LogDataGB.Location = new System.Drawing.Point(8, 192);
            this.LogDataGB.Name = "LogDataGB";
            this.LogDataGB.Size = new System.Drawing.Size(616, 96);
            this.LogDataGB.TabIndex = 4;
            this.LogDataGB.TabStop = false;
            this.LogDataGB.Text = "Log Data";
            // 
            // LogData
            // 
            this.LogData.Enabled = false;
            this.LogData.Location = new System.Drawing.Point(120, 64);
            this.LogData.Name = "LogData";
            this.LogData.Size = new System.Drawing.Size(488, 20);
            this.LogData.TabIndex = 5;
            this.LogData.Text = "Sent to the logs";
            // 
            // LogDataLabel
            // 
            this.LogDataLabel.Enabled = false;
            this.LogDataLabel.Location = new System.Drawing.Point(8, 64);
            this.LogDataLabel.Name = "LogDataLabel";
            this.LogDataLabel.TabIndex = 4;
            this.LogDataLabel.Text = "Log Data";
            this.LogDataLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // PPA1
            // 
            this.PPA1.Enabled = false;
            this.PPA1.Location = new System.Drawing.Point(288, 24);
            this.PPA1.MaxLength = 128;
            this.PPA1.Name = "PPA1";
            this.PPA1.Size = new System.Drawing.Size(320, 20);
            this.PPA1.TabIndex = 3;
            this.PPA1.Text = "*";
            // 
            // PPALabel
            // 
            this.PPALabel.Enabled = false;
            this.PPALabel.Location = new System.Drawing.Point(240, 24);
            this.PPALabel.Name = "PPALabel";
            this.PPALabel.Size = new System.Drawing.Size(40, 16);
            this.PPALabel.TabIndex = 2;
            this.PPALabel.Text = "PPA 1";
            this.PPALabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // SerialNumber
            // 
            this.SerialNumber.Enabled = false;
            this.SerialNumber.Location = new System.Drawing.Point(120, 24);
            this.SerialNumber.Name = "SerialNumber";
            this.SerialNumber.TabIndex = 1;
            this.SerialNumber.Text = "999999999999";
            // 
            // SerialNumberLabel
            // 
            this.SerialNumberLabel.Enabled = false;
            this.SerialNumberLabel.Location = new System.Drawing.Point(8, 24);
            this.SerialNumberLabel.Name = "SerialNumberLabel";
            this.SerialNumberLabel.Size = new System.Drawing.Size(112, 16);
            this.SerialNumberLabel.TabIndex = 0;
            this.SerialNumberLabel.Text = "Xbox Serial Number";
            this.SerialNumberLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // NoticeLabel
            // 
            this.NoticeLabel.Enabled = false;
            this.NoticeLabel.Location = new System.Drawing.Point(8, 544);
            this.NoticeLabel.Name = "NoticeLabel";
            this.NoticeLabel.Size = new System.Drawing.Size(160, 16);
            this.NoticeLabel.TabIndex = 6;
            this.NoticeLabel.Text = "* generates random data.";
            // 
            // Clear
            // 
            this.Clear.Location = new System.Drawing.Point(408, 544);
            this.Clear.Name = "Clear";
            this.Clear.Size = new System.Drawing.Size(104, 24);
            this.Clear.TabIndex = 5;
            this.Clear.Text = "Clear";
            this.Clear.Click += new System.EventHandler(this.Clear_Click);
            // 
            // MainWindow
            // 
            this.AutoScaleBaseSize = new System.Drawing.Size(5, 13);
            this.ClientSize = new System.Drawing.Size(632, 573);
            this.Controls.AddRange(new System.Windows.Forms.Control[] {
                                                                          this.Clear,
                                                                          this.LogDataGB,
                                                                          this.ResultGB,
                                                                          this.Start,
                                                                          this.ReflectionGroupBox,
                                                                          this.NoticeLabel});
            this.Name = "MainWindow";
            this.Tag = "";
            this.Text = "Form1";
            this.ReflectionGroupBox.ResumeLayout(false);
            this.ResultGB.ResumeLayout(false);
            this.LogDataGB.ResumeLayout(false);
            this.ResumeLayout(false);

        }
		#endregion

		/// <summary>
		/// The main entry point for the application.
		/// </summary>
		[STAThread]
		static void Main() 
		{
			Application.Run(new MainWindow());
		}


        private void Start_Click(object sender, System.EventArgs e)
        {
            uint selected = (uint)RequestType.SelectedIndex;
            CReflectionReply reply = null;

            switch( selected )
            {
                case 0:
                case 1:
                case 2:
                {
                    ReflectionRequest( ref reply );
                }
                    break;
                case 3:
                {
                    if ( ReflectionRequest( ref reply ) )
                    {
                        ICMPRequest( reply );
                    }
                }
                    break;
                case 4:
                {
                    if ( ReflectionRequest( ref reply ) )
                    {
                        LogRequest( reply );
                    }
                }
                    break;
                default:
                    PrintToResults( "Not a valid selection." );
                    break;
            }
                    
        }
        private bool UdpSendAndReceive( string remoteIpAddr, int timeOutInSecs, byte[] sendData, byte[] recvData )
        {
            Socket udp = new Socket( AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp );
            System.Net.IPEndPoint remoteIPEP = new IPEndPoint( IPAddress.Parse(remoteIpAddr), 3074 );
            bool bRes = true;
            int bytesSent = 0;
            int bytesRecv = 0;
            string output = "";
                        
            try 
            {
                // bind to the local host.
                IPHostEntry localHE = Dns.GetHostByName(Dns.GetHostName());
				
                //Bind the UDP client to any local port chosen by the kernel.
                IPEndPoint localIpEP = new IPEndPoint( localHE.AddressList[0], 0 );
				
                udp.Bind( localIpEP );
		
                bytesSent = udp.SendTo( sendData,  remoteIPEP );

                // ensure we sent the entire packet.
                if ( bytesSent != sendData.Length )
                {
                    throw new Exception( "The number of bytes sent does not equal the number of bytes in buffer.  bytesSent="
                        + bytesSent.ToString() + " data length=" + sendData.Length.ToString()
                        + " remote IP=" + remoteIpAddr );
                }
                
                // poll for results
                if ( udp.Poll( timeOutInSecs * 100000, SelectMode.SelectRead ) )
                {
                    EndPoint remoteEP = (remoteIPEP);

                    // receive bytes.
                    bytesRecv = udp.ReceiveFrom( recvData, ref remoteEP );

                    // show a little information.
                    output = "RemoteEP = " + remoteEP.ToString() + "  Packet Size= " + bytesRecv;
                    PrintToResults( output );
                }
                else
                {
                    PrintToResults( "Timeout" );
                    bRes = false;
                }
                
                udp.Close();
            }
            catch ( System.Exception exception )
            {
                PrintToResults( exception.Message );
                bRes = false;
            }

            return bRes;
        }

        private bool ReflectionRequest( ref CReflectionReply rreply )
        {
            CReflectionRequest request = null;
            byte[] msg = null;
            byte[] resp = new byte[512];
            string output = "";
            bool bRes = false;
            ushort requesttype = 0;
            string payload = "";
                        
            try 
            {
                if ( RequestType.SelectedIndex == 3 || RequestType.SelectedIndex == 4 )
                {
                    requesttype = (ushort)0;
                }
                else
                {
                    requesttype = (ushort)RequestType.SelectedIndex;
                }

                // set random data for payload test.
                if ( Payload.Text == "*" )
                {
                    payload = GenerateRandomString( (int.Parse(ReturnPacketSize.Text)) - 36 );
                }
                else
                {
                    payload = Payload.Text;
                }

                // gather variables
                request = new CReflectionRequest( ushort.Parse(ProtocolVersion.Text),
                                                  requesttype, 
                                                  ushort.Parse( ReturnPacketSize.Text ),
                                                  payload
                                                );

                // build 
                msg = request.GetPacket();

                if ( UdpSendAndReceive( IP.Text, 5, msg, resp ) )
                {
                    // received response.
                    output += "Received Size=" + resp.Length;

                    CReflectionReply rr = new CReflectionReply( resp );

                    // output results.
                    IPAddress ip = new IPAddress( rr.ClientSrcIP );
                    System.Text.ASCIIEncoding ascii = new System.Text.ASCIIEncoding();

                    output += " TimeStamp=" + rr.TimeStamp.ToString() 
                        + " Signature= " + ascii.GetString( rr.Signature )
                        + " ClientIP=" + ip.ToString()
                        + " ClientPort=0x" + rr.ClientSrcPort.ToString("X")
                        + " LengthOfPayload=" + rr.LengthOfPayload.ToString()
                        + " Payload=" + ascii.GetString( rr.Payload )
                        + "\r\n";
                    
                    rreply = rr;
                    bRes = true;
                }

            }
            catch ( System.Exception exception )
            {
                output = exception.Message;
            }
            PrintToResults( output );

            return bRes;
        }

        private bool ICMPRequest( CReflectionReply rr )
        {
            CICMPRequest request = null;
            byte[] msg = null;
            byte[] resp = new byte[512];
            string output = "";
            bool bRes = true;
                        
            try 
            {
                request = new CICMPRequest( ushort.Parse(ProtocolVersion.Text),
                    (ushort)RequestType.SelectedIndex, 
                    rr.Signature,
                    rr.TimeStamp,
                    uint.Parse(SecondaryPacketSize.Text)
                    );

                // build 
                msg = request.GetPacket();

                if ( UdpSendAndReceive( IP.Text, 5, msg, resp ) )
                {
                    PrintToResults( "This isn't suppose to succeed!");
                    bRes = false;
                }
                else
                {
                    PrintToResults( "Send failed... could be because if ICMP reply.  Please do a netmon to verify.!");
                }
            }
            catch ( SocketException sockexception )
            {
                output = sockexception.Message;
                bRes = true;
            }
            catch ( System.Exception exception )
            {
                output = exception.Message;
                bRes = false;    
            }
            PrintToResults( output );

            return bRes;
        }

        private bool LogRequest( CReflectionReply rr )
        {
            CLogRequest request = null;
            byte[] msg = null;
            byte[] resp = new byte[512];
            string output = "";
            bool bRes = true;
            string PPA = "";
                        
            try 
            {
                // check the PPA field... * for random data.
                if ( PPA1.Text == "*" )
                {
                    PPA = GenerateRandomString( 20 );
                }
                else
                {
                    PPA = PPA1.Text;
                }

                request = new CLogRequest( ushort.Parse(ProtocolVersion.Text),
                    (ushort)RequestType.SelectedIndex, 
                    rr.Signature,
                    rr.TimeStamp,
                    SerialNumber.Text,
                    PPA, 
                    (ushort)LogData.Text.Length,
                    LogData.Text,
                    uint.Parse(SecondaryPacketSize.Text)
                    );

                // build 
                msg = request.GetPacket();

                if ( UdpSendAndReceive( IP.Text, 1, msg, resp ) )
                {
                    // received response.
                    output += "Received Size=" + resp.Length;

                    CLogReply reply = new CLogReply( resp );

                    output += " TimeStamp=" + rr.TimeStamp.ToString();
                }
                else
                {
                    bRes = false;
                }
            }
            catch ( System.Exception exception )
            {
                output = exception.Message;
                bRes = false;    
            }
            PrintToResults( output );

            return bRes;
        }

        private void PrintToResults( string sMsg )
        {
            Results.Text = sMsg + "\r\n" + Results.Text;
        }

        private void RequestType_SelectedIndexChanged(object sender, System.EventArgs e)
        {
            uint selected = (uint)RequestType.SelectedIndex;

            switch( selected )
            {
                case 0:
                case 1:
                case 2:
                {
                    SerialNumberLabel.Enabled = false;
                    LogDataLabel.Enabled = false;
                    SerialNumber.Enabled = false;
                    LogData.Enabled = false;
                    PPALabel.Enabled = false;
                    PPA1.Enabled = false;
                    NoticeLabel.Enabled = false;
                    SecondaryPacketSize.Enabled = false;
                    SecondaryPacketSizeLabel.Enabled = false;
                }
                    break;
                case 3:
                {
                    SerialNumberLabel.Enabled = false;
                    LogDataLabel.Enabled = false;
                    SerialNumber.Enabled = false;
                    LogData.Enabled = false;
                    PPALabel.Enabled = false;
                    PPA1.Enabled = false;
                    NoticeLabel.Enabled = false;
                    SecondaryPacketSize.Enabled = true;
                    SecondaryPacketSizeLabel.Enabled = true;
                }
                    break;
                case 4:
                {
                    SerialNumberLabel.Enabled = true;
                    LogDataLabel.Enabled = true;
                    SerialNumber.Enabled = true;
                    LogData.Enabled = true;
                    PPALabel.Enabled = true;
                    PPA1.Enabled = true;
                    NoticeLabel.Enabled = true;
                    SecondaryPacketSize.Enabled = true;
                    SecondaryPacketSizeLabel.Enabled = true;
                }
                    break;
                default:
                    PrintToResults( "Not a valid selection." );
                    break;
            }

            this.Update();
        }

        private void Clear_Click(object sender, System.EventArgs e)
        {
            Results.Text = "";
            Results.Update();
        }

        private string GenerateRandomString( int size )
        {
            string result = "";
            byte[] randData = new byte[size];
            System.Text.ASCIIEncoding asci = new System.Text.ASCIIEncoding();

            System.Random rand = new System.Random();
            
            rand.NextBytes( randData );
            result = asci.GetString( randData );
            return result;
        }

        private void Stress_Click(object sender, System.EventArgs e)
        {
            // figure this out... start stress mgr.
        }
	}
}
