using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CareClinicClient
{
    /// <summary>
    /// Reception desk / doctor's room terminal.
    /// Connects to the Care Clinic server (TCP), books appointments, reads today's schedule,
    /// changes appointment status, calls patients and receives live notifications.
    /// </summary>
    public partial class ClientForm : Form
    {
        private const int ConnectTimeoutMs = 5000;
        private const int MaxMessages = 500;

        private readonly ClinicClient _client = new ClinicClient();
        private bool _busy;             // connect / disconnect in progress
        private bool _closing;
        private bool _scheduleLoaded;   // refresh the schedule automatically after changes

        public ClientForm()
        {
            InitializeComponent();

            cmbStatus.Items.AddRange(new object[] { "Scheduled", "Done", "Cancelled" });
            cmbStatus.SelectedIndex = 1;
            txtDate.Text = DateTime.Today.ToString("yyyy-MM-dd");

            dgvSchedule.AllowUserToAddRows = false;
            dgvSchedule.ReadOnly = true;
            dgvSchedule.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvSchedule.MultiSelect = false;
            dgvSchedule.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Network events arrive on worker threads -> marshal to the UI thread.
            _client.MessageReceived += fields => RunOnUi(() => HandleServerMessage(fields));
            _client.Disconnected += reason => RunOnUi(() => OnDisconnected(reason));

            UpdateUi();
            SetActivity("Ready. Enter the server address and press Connect.", Color.DimGray);
            UiTheme.Apply(this);
        }

        // =====================================================================
        // Thread-safe UI helpers
        // =====================================================================

        private void RunOnUi(Action action)
        {
            if (IsDisposed || Disposing) return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(action);
                }
                catch (InvalidOperationException ex)
                {
                    // Window handle already destroyed while closing -> nothing to update.
                    Debug.WriteLine("UI update skipped: " + ex.Message);
                }
            }
            else
            {
                action();
            }
        }

        private void AddMessage(string text)
        {
            lstMessages.Items.Add(DateTime.Now.ToString("HH:mm:ss") + "   " + text);
            while (lstMessages.Items.Count > MaxMessages) lstMessages.Items.RemoveAt(0);
            lstMessages.TopIndex = lstMessages.Items.Count - 1;
        }

        private void SetActivity(string text, Color color)
        {
            lblActivity.Text = text;
            lblActivity.ForeColor = color;
        }

        private void UpdateUi()
        {
            bool connected = _client.IsConnected;

            btnConnect.Enabled = !connected && !_busy;
            btnDisconnect.Enabled = connected && !_busy;
            txtHost.Enabled = txtPort.Enabled = txtName.Enabled = !connected && !_busy;

            grpBooking.Enabled = connected && !_busy;
            grpSchedule.Enabled = connected && !_busy;
            txtNote.Enabled = btnSendNote.Enabled = connected && !_busy;

            if (_busy)
            {
                lblConnStatus.Text = "Please wait...";
                lblConnStatus.ForeColor = Color.DarkOrange;
            }
            else if (connected)
            {
                lblConnStatus.Text = "Connected";
                lblConnStatus.ForeColor = Color.SeaGreen;
            }
            else
            {
                lblConnStatus.Text = "Disconnected";
                lblConnStatus.ForeColor = Color.Firebrick;
            }
        }

        // =====================================================================
        // Connect / Disconnect
        // =====================================================================

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            if (_client.IsConnected)
            {
                MessageBox.Show("You are already connected.", "Client", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // ---- validation ----
            string host = txtHost.Text.Trim();
            string name = txtName.Text.Trim();
            int port;
            if (host == "")
            {
                Warn("Please enter the server address (example: 127.0.0.1).", txtHost);
                return;
            }
            if (!int.TryParse(txtPort.Text.Trim(), out port) || port < 1 || port > 65535)
            {
                Warn("Port must be a number between 1 and 65535 (example: 5000).", txtPort);
                return;
            }
            if (name == "" || name.Length > 40)
            {
                Warn("Please enter a desk name (1 to 40 characters), for example: Reception 1.", txtName);
                return;
            }

            _busy = true;
            UpdateUi();
            SetActivity("Connecting to " + host + ":" + port + "...", Color.DarkOrange);

            try
            {
                await _client.ConnectAsync(host, port, name, ConnectTimeoutMs);
                AddMessage("[CONNECTED] Connected to " + host + ":" + port);
                SetActivity("Connected to " + host + ":" + port, Color.SeaGreen);
            }
            catch (SocketException ex)
            {
                string text;
                switch (ex.SocketErrorCode)
                {
                    case SocketError.ConnectionRefused:
                        text = "The server is not running, or the port number is wrong.";
                        break;
                    case SocketError.HostNotFound:
                    case SocketError.NoData:
                        text = "Server address not found. Check the IP address.";
                        break;
                    case SocketError.TimedOut:
                    case SocketError.HostUnreachable:
                    case SocketError.NetworkUnreachable:
                        text = "The server cannot be reached on the network.";
                        break;
                    default:
                        text = ex.Message;
                        break;
                }
                ConnectionFailed(text);
            }
            catch (TimeoutException ex)
            {
                ConnectionFailed(ex.Message + " Check the IP address and that the server is started.");
            }
            catch (IOException ex)
            {
                ConnectionFailed("Connection dropped right after connecting: " + ex.Message);
                await _client.DisconnectAsync();
            }
            catch (ArgumentException ex)
            {
                ConnectionFailed("Invalid server address: " + ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                ConnectionFailed("The connection was closed by the server: " + ex.Message);
                await _client.DisconnectAsync();
            }
            finally
            {
                _busy = false;
                UpdateUi();
            }
        }

        private void ConnectionFailed(string text)
        {
            AddMessage("[CONNECTION FAILED] " + text);
            SetActivity("Connection failed.", Color.Firebrick);
            MessageBox.Show(text, "Connection failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private async void btnDisconnect_Click(object sender, EventArgs e)
        {
            await DisconnectAsync();
        }

        private async Task DisconnectAsync()
        {
            if (!_client.IsConnected || _busy) return;

            _busy = true;
            UpdateUi();
            try
            {
                await _client.DisconnectAsync();
            }
            finally
            {
                _busy = false;
                UpdateUi();
            }
        }

        // Called (on the UI thread) when the receive loop ends for any reason.
        private void OnDisconnected(string reason)
        {
            AddMessage("[DISCONNECTED] " + reason);
            SetActivity(reason, Color.Firebrick);
            _scheduleLoaded = false;
            UpdateUi();
        }

        // =====================================================================
        // Requests to the server
        // =====================================================================

        private async Task<bool> SendRequestAsync(string message, string description)
        {
            if (!_client.IsConnected)
            {
                MessageBox.Show("Connect to the server first.", "Not connected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            try
            {
                await _client.SendAsync(message);
                AddMessage("[SENT] " + description);
                SetActivity("Waiting for the server...", Color.DarkOrange);
                return true;
            }
            catch (ObjectDisposedException)
            {
                AddMessage("[SEND FAILED] The connection was closed.");
            }
            catch (InvalidOperationException ex)
            {
                AddMessage("[SEND FAILED] " + ex.Message);
            }
            catch (OperationCanceledException)
            {
                AddMessage("[SEND FAILED] The connection is closing.");
            }
            catch (IOException ex)
            {
                AddMessage("[SEND FAILED] " + ex.Message);
            }
            SetActivity("Could not send the request.", Color.Firebrick);
            return false;
        }

        private async void btnBook_Click(object sender, EventArgs e)
        {
            string patient = txtPatient.Text.Trim();
            string procedure = txtProcedure.Text.Trim();
            DateTime date;
            DateTime time;

            if (patient == "")
            {
                Warn("Please enter the patient name.", txtPatient);
                return;
            }
            if (!DateTime.TryParseExact(txtDate.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                Warn("Date must be in the format YYYY-MM-DD (example: 2026-12-10).", txtDate);
                return;
            }
            if (!DateTime.TryParseExact(txtTime.Text.Trim(), new[] { "HH:mm", "H:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out time))
            {
                Warn("Time must be in the format HH:MM (example: 14:30).", txtTime);
                return;
            }
            if (procedure == "")
            {
                Warn("Please enter the procedure.", txtProcedure);
                return;
            }

            btnBook.Enabled = false;
            try
            {
                await SendRequestAsync(
                    Protocol.Build(Protocol.Book, patient, date.ToString("yyyy-MM-dd"), time.ToString("HH:mm"), procedure),
                    "Book " + patient + " - " + procedure + " on " + date.ToString("yyyy-MM-dd") + " " + time.ToString("HH:mm"));
            }
            finally
            {
                btnBook.Enabled = true;
            }
        }

        private async void btnCall_Click(object sender, EventArgs e)
        {
            string patient = txtPatient.Text.Trim();
            if (patient == "")
            {
                Warn("Enter (or select from the schedule) the patient to call.", txtPatient);
                return;
            }
            await SendRequestAsync(Protocol.Build(Protocol.Call, patient), "Call patient " + patient);
        }

        private async void btnToday_Click(object sender, EventArgs e)
        {
            await RequestScheduleAsync();
        }

        private async Task RequestScheduleAsync()
        {
            if (await SendRequestAsync(Protocol.Build(Protocol.Today), "Request today's schedule"))
                _scheduleLoaded = true;
        }

        private async void btnSetStatus_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(txtApptId.Text.Trim(), out id) || id <= 0)
            {
                Warn("Select an appointment from the schedule or type its ID.", txtApptId);
                return;
            }
            if (cmbStatus.SelectedItem == null)
            {
                Warn("Choose a status.", cmbStatus);
                return;
            }

            string status = cmbStatus.SelectedItem.ToString();
            await SendRequestAsync(Protocol.Build(Protocol.Status, id.ToString(CultureInfo.InvariantCulture), status),
                "Set appointment #" + id + " to " + status);
        }

        private async void btnSendNote_Click(object sender, EventArgs e)
        {
            string note = txtNote.Text.Trim();
            if (note == "" || note.Length > 300)
            {
                Warn("Write a note (1 to 300 characters).", txtNote);
                return;
            }
            if (await SendRequestAsync(Protocol.Build(Protocol.Note, note), "Note: " + note))
                txtNote.Clear();
        }

        private void txtNote_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnSendNote.PerformClick();
            }
        }

        // =====================================================================
        // Messages from the server (already on the UI thread here)
        // =====================================================================

        private async void HandleServerMessage(string[] f)
        {
            string type = f[0];
            string a = f.Length > 1 ? f[1] : "";
            string b = f.Length > 2 ? f[2] : "";

            switch (type)
            {
                case Protocol.Welcome:
                    AddMessage("[SERVER] Welcome from " + a + " - you are client #" + b);
                    break;

                case Protocol.Ok:
                    AddMessage("[OK] " + b);
                    SetActivity(b, Color.SeaGreen);
                    if (a == Protocol.Book || a == Protocol.Status)
                    {
                        if (a == Protocol.Book) { txtPatient.Clear(); txtTime.Clear(); txtProcedure.Clear(); }
                        await RequestScheduleAsync();   // show the change immediately
                    }
                    break;

                case Protocol.Error:
                    AddMessage("[ERROR] " + b);
                    SetActivity(b, Color.Firebrick);
                    MessageBox.Show(b, "Server rejected the request", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    break;

                case Protocol.Notify:
                    AddMessage("[NOTICE] " + a);
                    SetActivity("New notification from the clinic.", Color.Teal);
                    if (_scheduleLoaded && (a.StartsWith("New appointment", StringComparison.Ordinal) || a.StartsWith("Appointment #", StringComparison.Ordinal)))
                        await RequestScheduleAsync();   // live update of the schedule
                    break;

                case Protocol.Schedule:
                    FillSchedule(f);
                    break;

                case Protocol.Bye:
                    AddMessage("[SERVER] " + a);
                    break;

                default:
                    AddMessage("[UNKNOWN] " + string.Join(" | ", f));
                    break;
            }
        }

        private void FillSchedule(string[] f)
        {
            DataTable table = new DataTable();
            table.Columns.Add("ID", typeof(int));
            table.Columns.Add("Time", typeof(string));
            table.Columns.Add("Patient", typeof(string));
            table.Columns.Add("Procedure", typeof(string));
            table.Columns.Add("Status", typeof(string));

            int count;
            int.TryParse(f.Length > 1 ? f[1] : "0", out count);
            for (int i = 0; i < count; i++)
            {
                int start = 2 + i * Protocol.ScheduleFieldsPerRow;
                if (start + Protocol.ScheduleFieldsPerRow > f.Length) break;   // incomplete data -> ignore the rest

                int id;
                int.TryParse(f[start], out id);
                table.Rows.Add(id, f[start + 1], f[start + 2], f[start + 3], f[start + 4]);
            }

            dgvSchedule.DataSource = table;
            grpSchedule.Text = "Today's schedule (" + table.Rows.Count + " appointments, updated " + DateTime.Now.ToString("HH:mm:ss") + ")";
            SetActivity("Schedule updated: " + table.Rows.Count + " appointment(s) today.", Color.SeaGreen);
        }

        private void dgvSchedule_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = dgvSchedule.Rows[e.RowIndex];
            txtApptId.Text = Convert.ToString(row.Cells["ID"].Value);
            txtPatient.Text = Convert.ToString(row.Cells["Patient"].Value);
            string status = Convert.ToString(row.Cells["Status"].Value);
            int index = cmbStatus.Items.IndexOf(status);
            if (index >= 0) cmbStatus.SelectedIndex = index;
        }

        // =====================================================================
        // Closing: disconnect cleanly first
        // =====================================================================

        private async void ClientForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy)
            {
                e.Cancel = true;   // a connect/disconnect is still running -> let it finish first
                SetActivity("Please wait until the current network operation finishes.", Color.DarkOrange);
                return;
            }
            if (!_client.IsConnected) return;

            e.Cancel = true;
            if (_closing) return;
            _closing = true;

            await _client.DisconnectAsync();   // stop the receive loop and close the socket
            Close();
        }

        private static void Warn(string message, Control focus)
        {
            MessageBox.Show(message, "Invalid input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (focus != null) focus.Focus();
        }
    }
}
