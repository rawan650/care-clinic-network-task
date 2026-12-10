namespace WindowsFormsApp1
{
    partial class ServerForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblPort = new System.Windows.Forms.Label();
            this.txtPort = new System.Windows.Forms.TextBox();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnStop = new System.Windows.Forms.Button();
            this.lblStatus = new System.Windows.Forms.Label();
            this.lblAddress = new System.Windows.Forms.Label();
            this.lblClients = new System.Windows.Forms.Label();
            this.lstClients = new System.Windows.Forms.ListBox();
            this.lblLog = new System.Windows.Forms.Label();
            this.lstLog = new System.Windows.Forms.ListBox();
            this.lblBroadcast = new System.Windows.Forms.Label();
            this.txtBroadcast = new System.Windows.Forms.TextBox();
            this.btnBroadcast = new System.Windows.Forms.Button();
            this.btnClearLog = new System.Windows.Forms.Button();
            this.lblStats = new System.Windows.Forms.Label();
            this.SuspendLayout();
            //
            // lblTitle
            //
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Century Gothic", 15.75F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.Teal;
            this.lblTitle.Location = new System.Drawing.Point(18, 12);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(220, 25);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Clinic Server (TCP)";
            //
            // lblPort
            //
            this.lblPort.AutoSize = true;
            this.lblPort.Font = new System.Drawing.Font("Century Gothic", 9.75F);
            this.lblPort.Location = new System.Drawing.Point(20, 60);
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new System.Drawing.Size(44, 17);
            this.lblPort.TabIndex = 1;
            this.lblPort.Text = "Port :";
            //
            // txtPort
            //
            this.txtPort.Location = new System.Drawing.Point(70, 58);
            this.txtPort.MaxLength = 5;
            this.txtPort.Name = "txtPort";
            this.txtPort.Size = new System.Drawing.Size(80, 20);
            this.txtPort.TabIndex = 2;
            this.txtPort.Text = "5000";
            //
            // btnStart
            //
            this.btnStart.BackColor = System.Drawing.Color.Teal;
            this.btnStart.Font = new System.Drawing.Font("Century Gothic", 9.75F, System.Drawing.FontStyle.Bold);
            this.btnStart.ForeColor = System.Drawing.Color.White;
            this.btnStart.Location = new System.Drawing.Point(165, 52);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(120, 32);
            this.btnStart.TabIndex = 3;
            this.btnStart.Text = "Start Server";
            this.btnStart.UseVisualStyleBackColor = false;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            //
            // btnStop
            //
            this.btnStop.Font = new System.Drawing.Font("Century Gothic", 9.75F, System.Drawing.FontStyle.Bold);
            this.btnStop.ForeColor = System.Drawing.Color.Firebrick;
            this.btnStop.Location = new System.Drawing.Point(295, 52);
            this.btnStop.Name = "btnStop";
            this.btnStop.Size = new System.Drawing.Size(120, 32);
            this.btnStop.TabIndex = 4;
            this.btnStop.Text = "Stop Server";
            this.btnStop.UseVisualStyleBackColor = true;
            this.btnStop.Click += new System.EventHandler(this.btnStop_Click);
            //
            // lblStatus
            //
            this.lblStatus.Font = new System.Drawing.Font("Century Gothic", 9.75F, System.Drawing.FontStyle.Bold);
            this.lblStatus.Location = new System.Drawing.Point(430, 60);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(370, 20);
            this.lblStatus.TabIndex = 5;
            this.lblStatus.Text = "Status: Stopped";
            //
            // lblAddress
            //
            this.lblAddress.Font = new System.Drawing.Font("Century Gothic", 9F);
            this.lblAddress.ForeColor = System.Drawing.Color.DimGray;
            this.lblAddress.Location = new System.Drawing.Point(20, 92);
            this.lblAddress.Name = "lblAddress";
            this.lblAddress.Size = new System.Drawing.Size(780, 18);
            this.lblAddress.TabIndex = 6;
            this.lblAddress.Text = "Server address:";
            //
            // lblClients
            //
            this.lblClients.AutoSize = true;
            this.lblClients.Font = new System.Drawing.Font("Century Gothic", 9.75F, System.Drawing.FontStyle.Bold);
            this.lblClients.Location = new System.Drawing.Point(20, 120);
            this.lblClients.Name = "lblClients";
            this.lblClients.Size = new System.Drawing.Size(160, 17);
            this.lblClients.TabIndex = 7;
            this.lblClients.Text = "Connected clients (0)";
            //
            // lstClients
            //
            this.lstClients.FormattingEnabled = true;
            this.lstClients.HorizontalScrollbar = true;
            this.lstClients.Location = new System.Drawing.Point(20, 140);
            this.lstClients.Name = "lstClients";
            this.lstClients.Size = new System.Drawing.Size(300, 290);
            this.lstClients.TabIndex = 8;
            //
            // lblLog
            //
            this.lblLog.AutoSize = true;
            this.lblLog.Font = new System.Drawing.Font("Century Gothic", 9.75F, System.Drawing.FontStyle.Bold);
            this.lblLog.Location = new System.Drawing.Point(335, 120);
            this.lblLog.Name = "lblLog";
            this.lblLog.Size = new System.Drawing.Size(80, 17);
            this.lblLog.TabIndex = 9;
            this.lblLog.Text = "Server log";
            //
            // lstLog
            //
            this.lstLog.FormattingEnabled = true;
            this.lstLog.HorizontalScrollbar = true;
            this.lstLog.Location = new System.Drawing.Point(335, 140);
            this.lstLog.Name = "lstLog";
            this.lstLog.Size = new System.Drawing.Size(465, 290);
            this.lstLog.TabIndex = 10;
            //
            // lblBroadcast
            //
            this.lblBroadcast.AutoSize = true;
            this.lblBroadcast.Font = new System.Drawing.Font("Century Gothic", 9.75F);
            this.lblBroadcast.Location = new System.Drawing.Point(20, 450);
            this.lblBroadcast.Name = "lblBroadcast";
            this.lblBroadcast.Size = new System.Drawing.Size(165, 17);
            this.lblBroadcast.TabIndex = 11;
            this.lblBroadcast.Text = "Announcement to all :";
            //
            // txtBroadcast
            //
            this.txtBroadcast.Location = new System.Drawing.Point(190, 448);
            this.txtBroadcast.MaxLength = 300;
            this.txtBroadcast.Name = "txtBroadcast";
            this.txtBroadcast.Size = new System.Drawing.Size(415, 20);
            this.txtBroadcast.TabIndex = 12;
            this.txtBroadcast.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtBroadcast_KeyDown);
            //
            // btnBroadcast
            //
            this.btnBroadcast.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.btnBroadcast.ForeColor = System.Drawing.Color.Teal;
            this.btnBroadcast.Location = new System.Drawing.Point(615, 443);
            this.btnBroadcast.Name = "btnBroadcast";
            this.btnBroadcast.Size = new System.Drawing.Size(95, 30);
            this.btnBroadcast.TabIndex = 13;
            this.btnBroadcast.Text = "Broadcast";
            this.btnBroadcast.UseVisualStyleBackColor = true;
            this.btnBroadcast.Click += new System.EventHandler(this.btnBroadcast_Click);
            //
            // btnClearLog
            //
            this.btnClearLog.Font = new System.Drawing.Font("Century Gothic", 9F);
            this.btnClearLog.Location = new System.Drawing.Point(715, 443);
            this.btnClearLog.Name = "btnClearLog";
            this.btnClearLog.Size = new System.Drawing.Size(85, 30);
            this.btnClearLog.TabIndex = 14;
            this.btnClearLog.Text = "Clear log";
            this.btnClearLog.UseVisualStyleBackColor = true;
            this.btnClearLog.Click += new System.EventHandler(this.btnClearLog_Click);
            //
            // lblStats
            //
            this.lblStats.Font = new System.Drawing.Font("Century Gothic", 9F);
            this.lblStats.ForeColor = System.Drawing.Color.DimGray;
            this.lblStats.Location = new System.Drawing.Point(20, 485);
            this.lblStats.Name = "lblStats";
            this.lblStats.Size = new System.Drawing.Size(780, 18);
            this.lblStats.TabIndex = 15;
            this.lblStats.Text = "Messages received: 0     Messages sent: 0";
            //
            // ServerForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(820, 515);
            this.Controls.Add(this.lblStats);
            this.Controls.Add(this.btnClearLog);
            this.Controls.Add(this.btnBroadcast);
            this.Controls.Add(this.txtBroadcast);
            this.Controls.Add(this.lblBroadcast);
            this.Controls.Add(this.lstLog);
            this.Controls.Add(this.lblLog);
            this.Controls.Add(this.lstClients);
            this.Controls.Add(this.lblClients);
            this.Controls.Add(this.lblAddress);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.btnStop);
            this.Controls.Add(this.btnStart);
            this.Controls.Add(this.txtPort);
            this.Controls.Add(this.lblPort);
            this.Controls.Add(this.lblTitle);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "ServerForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Care Clinic - Server";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.ServerForm_FormClosing);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblPort;
        private System.Windows.Forms.TextBox txtPort;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnStop;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.Label lblAddress;
        private System.Windows.Forms.Label lblClients;
        private System.Windows.Forms.ListBox lstClients;
        private System.Windows.Forms.Label lblLog;
        private System.Windows.Forms.ListBox lstLog;
        private System.Windows.Forms.Label lblBroadcast;
        private System.Windows.Forms.TextBox txtBroadcast;
        private System.Windows.Forms.Button btnBroadcast;
        private System.Windows.Forms.Button btnClearLog;
        private System.Windows.Forms.Label lblStats;
    }
}
