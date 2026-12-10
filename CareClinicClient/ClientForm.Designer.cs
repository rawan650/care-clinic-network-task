namespace CareClinicClient
{
    partial class ClientForm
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
            this.grpConnection = new System.Windows.Forms.GroupBox();
            this.lblHost = new System.Windows.Forms.Label();
            this.txtHost = new System.Windows.Forms.TextBox();
            this.lblPort = new System.Windows.Forms.Label();
            this.txtPort = new System.Windows.Forms.TextBox();
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.btnConnect = new System.Windows.Forms.Button();
            this.btnDisconnect = new System.Windows.Forms.Button();
            this.lblConnStatus = new System.Windows.Forms.Label();
            this.grpBooking = new System.Windows.Forms.GroupBox();
            this.lblPatient = new System.Windows.Forms.Label();
            this.txtPatient = new System.Windows.Forms.TextBox();
            this.lblDate = new System.Windows.Forms.Label();
            this.txtDate = new System.Windows.Forms.TextBox();
            this.lblTime = new System.Windows.Forms.Label();
            this.txtTime = new System.Windows.Forms.TextBox();
            this.lblProcedure = new System.Windows.Forms.Label();
            this.txtProcedure = new System.Windows.Forms.TextBox();
            this.btnBook = new System.Windows.Forms.Button();
            this.btnCall = new System.Windows.Forms.Button();
            this.lblHint = new System.Windows.Forms.Label();
            this.grpSchedule = new System.Windows.Forms.GroupBox();
            this.btnToday = new System.Windows.Forms.Button();
            this.dgvSchedule = new System.Windows.Forms.DataGridView();
            this.lblApptId = new System.Windows.Forms.Label();
            this.txtApptId = new System.Windows.Forms.TextBox();
            this.cmbStatus = new System.Windows.Forms.ComboBox();
            this.btnSetStatus = new System.Windows.Forms.Button();
            this.grpMessages = new System.Windows.Forms.GroupBox();
            this.lstMessages = new System.Windows.Forms.ListBox();
            this.txtNote = new System.Windows.Forms.TextBox();
            this.btnSendNote = new System.Windows.Forms.Button();
            this.lblActivity = new System.Windows.Forms.Label();
            this.grpConnection.SuspendLayout();
            this.grpBooking.SuspendLayout();
            this.grpSchedule.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSchedule)).BeginInit();
            this.grpMessages.SuspendLayout();
            this.SuspendLayout();
            //
            // grpConnection
            //
            this.grpConnection.Controls.Add(this.lblHost);
            this.grpConnection.Controls.Add(this.txtHost);
            this.grpConnection.Controls.Add(this.lblPort);
            this.grpConnection.Controls.Add(this.txtPort);
            this.grpConnection.Controls.Add(this.lblName);
            this.grpConnection.Controls.Add(this.txtName);
            this.grpConnection.Controls.Add(this.btnConnect);
            this.grpConnection.Controls.Add(this.btnDisconnect);
            this.grpConnection.Controls.Add(this.lblConnStatus);
            this.grpConnection.Font = new System.Drawing.Font("Century Gothic", 9F);
            this.grpConnection.Location = new System.Drawing.Point(12, 10);
            this.grpConnection.Name = "grpConnection";
            this.grpConnection.Size = new System.Drawing.Size(916, 70);
            this.grpConnection.TabIndex = 0;
            this.grpConnection.TabStop = false;
            this.grpConnection.Text = "Connection";
            //
            // lblHost
            //
            this.lblHost.AutoSize = true;
            this.lblHost.Location = new System.Drawing.Point(12, 31);
            this.lblHost.Name = "lblHost";
            this.lblHost.Size = new System.Drawing.Size(66, 17);
            this.lblHost.TabIndex = 0;
            this.lblHost.Text = "Server IP :";
            //
            // txtHost
            //
            this.txtHost.Location = new System.Drawing.Point(84, 28);
            this.txtHost.Name = "txtHost";
            this.txtHost.Size = new System.Drawing.Size(120, 22);
            this.txtHost.TabIndex = 1;
            this.txtHost.Text = "127.0.0.1";
            //
            // lblPort
            //
            this.lblPort.AutoSize = true;
            this.lblPort.Location = new System.Drawing.Point(215, 31);
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new System.Drawing.Size(40, 17);
            this.lblPort.TabIndex = 2;
            this.lblPort.Text = "Port :";
            //
            // txtPort
            //
            this.txtPort.Location = new System.Drawing.Point(260, 28);
            this.txtPort.MaxLength = 5;
            this.txtPort.Name = "txtPort";
            this.txtPort.Size = new System.Drawing.Size(60, 22);
            this.txtPort.TabIndex = 3;
            this.txtPort.Text = "5000";
            //
            // lblName
            //
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(332, 31);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(78, 17);
            this.lblName.TabIndex = 4;
            this.lblName.Text = "Desk name :";
            //
            // txtName
            //
            this.txtName.Location = new System.Drawing.Point(415, 28);
            this.txtName.MaxLength = 40;
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(145, 22);
            this.txtName.TabIndex = 5;
            this.txtName.Text = "Reception 1";
            //
            // btnConnect
            //
            this.btnConnect.BackColor = System.Drawing.Color.Teal;
            this.btnConnect.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.btnConnect.ForeColor = System.Drawing.Color.White;
            this.btnConnect.Location = new System.Drawing.Point(575, 23);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(100, 32);
            this.btnConnect.TabIndex = 6;
            this.btnConnect.Text = "Connect";
            this.btnConnect.UseVisualStyleBackColor = false;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            //
            // btnDisconnect
            //
            this.btnDisconnect.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.btnDisconnect.ForeColor = System.Drawing.Color.Firebrick;
            this.btnDisconnect.Location = new System.Drawing.Point(681, 23);
            this.btnDisconnect.Name = "btnDisconnect";
            this.btnDisconnect.Size = new System.Drawing.Size(100, 32);
            this.btnDisconnect.TabIndex = 7;
            this.btnDisconnect.Text = "Disconnect";
            this.btnDisconnect.UseVisualStyleBackColor = true;
            this.btnDisconnect.Click += new System.EventHandler(this.btnDisconnect_Click);
            //
            // lblConnStatus
            //
            this.lblConnStatus.Font = new System.Drawing.Font("Century Gothic", 9.75F, System.Drawing.FontStyle.Bold);
            this.lblConnStatus.Location = new System.Drawing.Point(790, 31);
            this.lblConnStatus.Name = "lblConnStatus";
            this.lblConnStatus.Size = new System.Drawing.Size(120, 20);
            this.lblConnStatus.TabIndex = 8;
            this.lblConnStatus.Text = "Disconnected";
            //
            // grpBooking
            //
            this.grpBooking.Controls.Add(this.lblPatient);
            this.grpBooking.Controls.Add(this.txtPatient);
            this.grpBooking.Controls.Add(this.lblDate);
            this.grpBooking.Controls.Add(this.txtDate);
            this.grpBooking.Controls.Add(this.lblTime);
            this.grpBooking.Controls.Add(this.txtTime);
            this.grpBooking.Controls.Add(this.lblProcedure);
            this.grpBooking.Controls.Add(this.txtProcedure);
            this.grpBooking.Controls.Add(this.btnBook);
            this.grpBooking.Controls.Add(this.btnCall);
            this.grpBooking.Controls.Add(this.lblHint);
            this.grpBooking.Font = new System.Drawing.Font("Century Gothic", 9F);
            this.grpBooking.Location = new System.Drawing.Point(12, 90);
            this.grpBooking.Name = "grpBooking";
            this.grpBooking.Size = new System.Drawing.Size(450, 165);
            this.grpBooking.TabIndex = 1;
            this.grpBooking.TabStop = false;
            this.grpBooking.Text = "Book appointment / call patient";
            //
            // lblPatient
            //
            this.lblPatient.AutoSize = true;
            this.lblPatient.Location = new System.Drawing.Point(12, 25);
            this.lblPatient.Name = "lblPatient";
            this.lblPatient.Size = new System.Drawing.Size(85, 17);
            this.lblPatient.TabIndex = 0;
            this.lblPatient.Text = "Patient name";
            //
            // txtPatient
            //
            this.txtPatient.Location = new System.Drawing.Point(15, 44);
            this.txtPatient.MaxLength = 100;
            this.txtPatient.Name = "txtPatient";
            this.txtPatient.Size = new System.Drawing.Size(200, 22);
            this.txtPatient.TabIndex = 1;
            //
            // lblDate
            //
            this.lblDate.AutoSize = true;
            this.lblDate.Location = new System.Drawing.Point(225, 25);
            this.lblDate.Name = "lblDate";
            this.lblDate.Size = new System.Drawing.Size(115, 17);
            this.lblDate.TabIndex = 2;
            this.lblDate.Text = "Date (YYYY-MM-DD)";
            //
            // txtDate
            //
            this.txtDate.Location = new System.Drawing.Point(228, 44);
            this.txtDate.MaxLength = 10;
            this.txtDate.Name = "txtDate";
            this.txtDate.Size = new System.Drawing.Size(105, 22);
            this.txtDate.TabIndex = 3;
            //
            // lblTime
            //
            this.lblTime.AutoSize = true;
            this.lblTime.Location = new System.Drawing.Point(343, 25);
            this.lblTime.Name = "lblTime";
            this.lblTime.Size = new System.Drawing.Size(83, 17);
            this.lblTime.TabIndex = 4;
            this.lblTime.Text = "Time (HH:MM)";
            //
            // txtTime
            //
            this.txtTime.Location = new System.Drawing.Point(346, 44);
            this.txtTime.MaxLength = 5;
            this.txtTime.Name = "txtTime";
            this.txtTime.Size = new System.Drawing.Size(90, 22);
            this.txtTime.TabIndex = 5;
            //
            // lblProcedure
            //
            this.lblProcedure.AutoSize = true;
            this.lblProcedure.Location = new System.Drawing.Point(12, 75);
            this.lblProcedure.Name = "lblProcedure";
            this.lblProcedure.Size = new System.Drawing.Size(66, 17);
            this.lblProcedure.TabIndex = 6;
            this.lblProcedure.Text = "Procedure";
            //
            // txtProcedure
            //
            this.txtProcedure.Location = new System.Drawing.Point(15, 94);
            this.txtProcedure.MaxLength = 100;
            this.txtProcedure.Name = "txtProcedure";
            this.txtProcedure.Size = new System.Drawing.Size(200, 22);
            this.txtProcedure.TabIndex = 7;
            //
            // btnBook
            //
            this.btnBook.BackColor = System.Drawing.Color.Teal;
            this.btnBook.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.btnBook.ForeColor = System.Drawing.Color.White;
            this.btnBook.Location = new System.Drawing.Point(228, 88);
            this.btnBook.Name = "btnBook";
            this.btnBook.Size = new System.Drawing.Size(100, 32);
            this.btnBook.TabIndex = 8;
            this.btnBook.Text = "Book";
            this.btnBook.UseVisualStyleBackColor = false;
            this.btnBook.Click += new System.EventHandler(this.btnBook_Click);
            //
            // btnCall
            //
            this.btnCall.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.btnCall.ForeColor = System.Drawing.Color.Teal;
            this.btnCall.Location = new System.Drawing.Point(336, 88);
            this.btnCall.Name = "btnCall";
            this.btnCall.Size = new System.Drawing.Size(100, 32);
            this.btnCall.TabIndex = 9;
            this.btnCall.Text = "Call patient";
            this.btnCall.UseVisualStyleBackColor = true;
            this.btnCall.Click += new System.EventHandler(this.btnCall_Click);
            //
            // lblHint
            //
            this.lblHint.Font = new System.Drawing.Font("Century Gothic", 8F);
            this.lblHint.ForeColor = System.Drawing.Color.DimGray;
            this.lblHint.Location = new System.Drawing.Point(12, 130);
            this.lblHint.Name = "lblHint";
            this.lblHint.Size = new System.Drawing.Size(425, 28);
            this.lblHint.TabIndex = 10;
            this.lblHint.Text = "The server checks the patient and saves the appointment in the clinic database. The patient must already exist.";
            //
            // grpSchedule
            //
            this.grpSchedule.Controls.Add(this.btnToday);
            this.grpSchedule.Controls.Add(this.dgvSchedule);
            this.grpSchedule.Controls.Add(this.lblApptId);
            this.grpSchedule.Controls.Add(this.txtApptId);
            this.grpSchedule.Controls.Add(this.cmbStatus);
            this.grpSchedule.Controls.Add(this.btnSetStatus);
            this.grpSchedule.Font = new System.Drawing.Font("Century Gothic", 9F);
            this.grpSchedule.Location = new System.Drawing.Point(12, 262);
            this.grpSchedule.Name = "grpSchedule";
            this.grpSchedule.Size = new System.Drawing.Size(450, 295);
            this.grpSchedule.TabIndex = 2;
            this.grpSchedule.TabStop = false;
            this.grpSchedule.Text = "Today\'s schedule";
            //
            // btnToday
            //
            this.btnToday.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.btnToday.ForeColor = System.Drawing.Color.Teal;
            this.btnToday.Location = new System.Drawing.Point(15, 22);
            this.btnToday.Name = "btnToday";
            this.btnToday.Size = new System.Drawing.Size(190, 28);
            this.btnToday.TabIndex = 0;
            this.btnToday.Text = "Load today\'s schedule";
            this.btnToday.UseVisualStyleBackColor = true;
            this.btnToday.Click += new System.EventHandler(this.btnToday_Click);
            //
            // dgvSchedule
            //
            this.dgvSchedule.BackgroundColor = System.Drawing.SystemColors.Control;
            this.dgvSchedule.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvSchedule.Location = new System.Drawing.Point(15, 56);
            this.dgvSchedule.Name = "dgvSchedule";
            this.dgvSchedule.RowHeadersVisible = false;
            this.dgvSchedule.Size = new System.Drawing.Size(420, 185);
            this.dgvSchedule.TabIndex = 1;
            this.dgvSchedule.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvSchedule_CellClick);
            //
            // lblApptId
            //
            this.lblApptId.AutoSize = true;
            this.lblApptId.Location = new System.Drawing.Point(12, 256);
            this.lblApptId.Name = "lblApptId";
            this.lblApptId.Size = new System.Drawing.Size(103, 17);
            this.lblApptId.TabIndex = 2;
            this.lblApptId.Text = "Appointment ID :";
            //
            // txtApptId
            //
            this.txtApptId.Location = new System.Drawing.Point(120, 253);
            this.txtApptId.MaxLength = 9;
            this.txtApptId.Name = "txtApptId";
            this.txtApptId.Size = new System.Drawing.Size(60, 22);
            this.txtApptId.TabIndex = 3;
            //
            // cmbStatus
            //
            this.cmbStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbStatus.Location = new System.Drawing.Point(190, 252);
            this.cmbStatus.Name = "cmbStatus";
            this.cmbStatus.Size = new System.Drawing.Size(110, 24);
            this.cmbStatus.TabIndex = 4;
            //
            // btnSetStatus
            //
            this.btnSetStatus.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.btnSetStatus.ForeColor = System.Drawing.Color.Teal;
            this.btnSetStatus.Location = new System.Drawing.Point(310, 248);
            this.btnSetStatus.Name = "btnSetStatus";
            this.btnSetStatus.Size = new System.Drawing.Size(125, 30);
            this.btnSetStatus.TabIndex = 5;
            this.btnSetStatus.Text = "Update status";
            this.btnSetStatus.UseVisualStyleBackColor = true;
            this.btnSetStatus.Click += new System.EventHandler(this.btnSetStatus_Click);
            //
            // grpMessages
            //
            this.grpMessages.Controls.Add(this.lstMessages);
            this.grpMessages.Controls.Add(this.txtNote);
            this.grpMessages.Controls.Add(this.btnSendNote);
            this.grpMessages.Font = new System.Drawing.Font("Century Gothic", 9F);
            this.grpMessages.Location = new System.Drawing.Point(475, 90);
            this.grpMessages.Name = "grpMessages";
            this.grpMessages.Size = new System.Drawing.Size(453, 467);
            this.grpMessages.TabIndex = 3;
            this.grpMessages.TabStop = false;
            this.grpMessages.Text = "Messages and notifications";
            //
            // lstMessages
            //
            this.lstMessages.FormattingEnabled = true;
            this.lstMessages.HorizontalScrollbar = true;
            this.lstMessages.ItemHeight = 16;
            this.lstMessages.Location = new System.Drawing.Point(15, 24);
            this.lstMessages.Name = "lstMessages";
            this.lstMessages.Size = new System.Drawing.Size(423, 388);
            this.lstMessages.TabIndex = 0;
            //
            // txtNote
            //
            this.txtNote.Location = new System.Drawing.Point(15, 427);
            this.txtNote.MaxLength = 300;
            this.txtNote.Name = "txtNote";
            this.txtNote.Size = new System.Drawing.Size(318, 22);
            this.txtNote.TabIndex = 1;
            this.txtNote.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtNote_KeyDown);
            //
            // btnSendNote
            //
            this.btnSendNote.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.btnSendNote.ForeColor = System.Drawing.Color.Teal;
            this.btnSendNote.Location = new System.Drawing.Point(340, 422);
            this.btnSendNote.Name = "btnSendNote";
            this.btnSendNote.Size = new System.Drawing.Size(98, 30);
            this.btnSendNote.TabIndex = 2;
            this.btnSendNote.Text = "Send note";
            this.btnSendNote.UseVisualStyleBackColor = true;
            this.btnSendNote.Click += new System.EventHandler(this.btnSendNote_Click);
            //
            // lblActivity
            //
            this.lblActivity.Font = new System.Drawing.Font("Century Gothic", 9F, System.Drawing.FontStyle.Bold);
            this.lblActivity.Location = new System.Drawing.Point(12, 565);
            this.lblActivity.Name = "lblActivity";
            this.lblActivity.Size = new System.Drawing.Size(916, 20);
            this.lblActivity.TabIndex = 4;
            this.lblActivity.Text = "Ready.";
            //
            // ClientForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(940, 592);
            this.Controls.Add(this.lblActivity);
            this.Controls.Add(this.grpMessages);
            this.Controls.Add(this.grpSchedule);
            this.Controls.Add(this.grpBooking);
            this.Controls.Add(this.grpConnection);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "ClientForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Care Clinic - Reception / Doctor Client";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.ClientForm_FormClosing);
            this.grpConnection.ResumeLayout(false);
            this.grpConnection.PerformLayout();
            this.grpBooking.ResumeLayout(false);
            this.grpBooking.PerformLayout();
            this.grpSchedule.ResumeLayout(false);
            this.grpSchedule.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSchedule)).EndInit();
            this.grpMessages.ResumeLayout(false);
            this.grpMessages.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.GroupBox grpConnection;
        private System.Windows.Forms.Label lblHost;
        private System.Windows.Forms.TextBox txtHost;
        private System.Windows.Forms.Label lblPort;
        private System.Windows.Forms.TextBox txtPort;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Button btnDisconnect;
        private System.Windows.Forms.Label lblConnStatus;
        private System.Windows.Forms.GroupBox grpBooking;
        private System.Windows.Forms.Label lblPatient;
        private System.Windows.Forms.TextBox txtPatient;
        private System.Windows.Forms.Label lblDate;
        private System.Windows.Forms.TextBox txtDate;
        private System.Windows.Forms.Label lblTime;
        private System.Windows.Forms.TextBox txtTime;
        private System.Windows.Forms.Label lblProcedure;
        private System.Windows.Forms.TextBox txtProcedure;
        private System.Windows.Forms.Button btnBook;
        private System.Windows.Forms.Button btnCall;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.GroupBox grpSchedule;
        private System.Windows.Forms.Button btnToday;
        private System.Windows.Forms.DataGridView dgvSchedule;
        private System.Windows.Forms.Label lblApptId;
        private System.Windows.Forms.TextBox txtApptId;
        private System.Windows.Forms.ComboBox cmbStatus;
        private System.Windows.Forms.Button btnSetStatus;
        private System.Windows.Forms.GroupBox grpMessages;
        private System.Windows.Forms.ListBox lstMessages;
        private System.Windows.Forms.TextBox txtNote;
        private System.Windows.Forms.Button btnSendNote;
        private System.Windows.Forms.Label lblActivity;
    }
}
