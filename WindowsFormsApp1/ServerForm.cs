using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsApp1.Network;

namespace WindowsFormsApp1
{
    /// <summary>
    /// GUI of the Care Clinic TCP server (opened from Dashboard -> "Clinic Server").
    /// The ClinicServer raises its events on worker threads, so every UI update goes through
    /// RunOnUi(), which uses InvokeRequired / BeginInvoke to run the code on the UI thread.
    /// </summary>
    public partial class ServerForm : Form
    {
        private const int MaxLogLines = 500;

        private static ServerForm _instance;   // only one server window (and one server) per app

        private readonly ClinicServer _server = new ClinicServer();
        private bool _busy;          // Start/Stop in progress
        private bool _closing;       // the user closed the window while the server was running

        public ServerForm()
        {
            InitializeComponent();

            _server.Log += text => RunOnUi(() => AppendLog(text));
            _server.ClientsChanged += () => RunOnUi(RefreshClients);

            lblAddress.Text = "Server address: 127.0.0.1 (this PC)" + GetLocalAddresses();
            UpdateUi();
            UiTheme.Apply(this);
        }

        /// <summary>Shows the single server window (creates it the first time).</summary>
        public static void ShowServer()
        {
            if (_instance == null || _instance.IsDisposed)
                _instance = new ServerForm();

            _instance.Show();
            if (_instance.WindowState == FormWindowState.Minimized)
                _instance.WindowState = FormWindowState.Normal;
            _instance.BringToFront();
        }

        /// <summary>Used by the Exit button: stops the server (if any) before the application closes.</summary>
        public static async Task StopServerIfRunningAsync()
        {
            ServerForm form = _instance;
            if (form == null || form.IsDisposed) return;

            while (form._busy) await Task.Delay(100);   // a Start/Stop is already running -> wait for it
            await form.StopServerAsync();
        }

        // ---------------- Thread-safe UI updates ----------------
        private void RunOnUi(Action action)
        {
            if (IsDisposed || Disposing) return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(action);   // asynchronous: the worker thread does not wait for the UI
                }
                catch (InvalidOperationException ex)
                {
                    // The window handle is already destroyed (form closing) -> nothing left to update.
                    Debug.WriteLine("UI update skipped: " + ex.Message);
                }
            }
            else
            {
                action();
            }
        }

        private void AppendLog(string text)
        {
            lstLog.Items.Add(DateTime.Now.ToString("HH:mm:ss") + "   " + text);
            while (lstLog.Items.Count > MaxLogLines) lstLog.Items.RemoveAt(0);
            lstLog.TopIndex = lstLog.Items.Count - 1;
            UpdateStats();
        }

        private void RefreshClients()
        {
            ClientSession[] clients = _server.GetClientsSnapshot();
            lstClients.BeginUpdate();
            lstClients.Items.Clear();
            foreach (ClientSession c in clients.OrderBy(x => x.Id))
                lstClients.Items.Add(c.ToString());
            lstClients.EndUpdate();

            lblClients.Text = "Connected clients (" + clients.Length + ")";
            UpdateStats();
        }

        private void UpdateStats()
        {
            lblStats.Text = "Messages received: " + _server.MessagesReceived + "     Messages sent: " + _server.MessagesSent;
        }

        private void UpdateUi()
        {
            bool running = _server.IsRunning;
            btnStart.Enabled = !running && !_busy;
            btnStop.Enabled = running && !_busy;
            txtPort.Enabled = !running && !_busy;
            btnBroadcast.Enabled = running && !_busy;
            txtBroadcast.Enabled = running;

            if (_busy)
                lblStatus.Text = "Status: please wait...";
            else if (running)
                lblStatus.Text = "Status: Listening on port " + _server.Port;
            else
                lblStatus.Text = "Status: Stopped";
            lblStatus.ForeColor = running ? System.Drawing.Color.SeaGreen : System.Drawing.Color.Firebrick;
        }

        // ---------------- Start ----------------
        private void btnStart_Click(object sender, EventArgs e)
        {
            if (_server.IsRunning)
            {
                MessageBox.Show("The server is already running.", "Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int port;
            if (!int.TryParse(txtPort.Text.Trim(), out port) || port < 1024 || port > 65535)
            {
                InputHelper.Warn("Port must be a number between 1024 and 65535 (example: 5000).", txtPort);
                return;
            }

            try
            {
                _server.Start(port);
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                AppendLog("Start failed: port " + port + " is already in use.");
                MessageBox.Show("Port " + port + " is already in use by another program (or another server window).\nChoose another port.",
                    "Cannot start server", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SocketException ex)
            {
                AppendLog("Start failed: " + ex.Message);
                MessageBox.Show("Cannot start the server:\n" + ex.Message, "Network error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                UpdateUi();
            }
        }

        // ---------------- Stop ----------------
        private async void btnStop_Click(object sender, EventArgs e)
        {
            await StopServerAsync();
        }

        private async Task StopServerAsync()
        {
            if (!_server.IsRunning || _busy) return;

            _busy = true;
            UpdateUi();
            try
            {
                await _server.StopAsync();   // UI stays responsive while clients are closed
            }
            catch (Exception ex)
            {
                AppendLog("Error while stopping: " + ex.Message);
            }
            finally
            {
                _busy = false;
                UpdateUi();
                RefreshClients();
                if (_closing) Close();                   // the user asked to close during the stop
            }
        }

        // ---------------- Broadcast ----------------
        private async void btnBroadcast_Click(object sender, EventArgs e)
        {
            string text = txtBroadcast.Text.Trim();
            if (!_server.IsRunning)
            {
                MessageBox.Show("Start the server first.", "Server", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (text == "" || text.Length > 300)
            {
                InputHelper.Warn("Write a message (1 to 300 characters).", txtBroadcast);
                return;
            }

            btnBroadcast.Enabled = false;
            try
            {
                int count = await _server.BroadcastAnnouncementAsync(text);
                AppendLog("Broadcast delivered to " + count + " client(s).");
                txtBroadcast.Clear();
            }
            catch (InvalidOperationException ex)
            {
                AppendLog("Broadcast failed: " + ex.Message);
            }
            catch (OperationCanceledException)
            {
                AppendLog("Broadcast cancelled (server stopping).");
            }
            finally
            {
                UpdateUi();
            }
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            lstLog.Items.Clear();
        }

        private void txtBroadcast_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnBroadcast.PerformClick();
            }
        }

        // ---------------- Graceful shutdown when the window closes ----------------
        private async void ServerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_server.IsRunning && !_busy) return;   // nothing running -> close normally

            e.Cancel = true;                             // first stop the server, then close
            if (_closing) return;
            _closing = true;
            AppendLog("Window closing: stopping the server first...");

            if (!_busy)
                await StopServerAsync();                 // StopServerAsync closes the window when done
        }

        // ---------------- Helpers ----------------
        private static string GetLocalAddresses()
        {
            try
            {
                string[] ips = Dns.GetHostAddresses(Dns.GetHostName())
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                    .Select(a => a.ToString())
                    .ToArray();
                return ips.Length == 0 ? "" : "   |   LAN: " + string.Join(", ", ips);
            }
            catch (SocketException)
            {
                return "";
            }
        }
    }
}
