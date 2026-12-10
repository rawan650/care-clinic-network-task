using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1.Network
{
    /// <summary>
    /// Care Clinic TCP server.
    /// Reception desks and doctor rooms (CareClinicClient) connect to it to:
    ///   - book appointments (saved in the CareClinicDB database),
    ///   - read today's schedule,
    ///   - change an appointment status (Done / Cancelled),
    ///   - call the next patient and send notes.
    /// Every change is broadcast to all connected clients.
    ///
    /// No UI code here: the server reports activity through events that are raised on
    /// background threads. The form must marshal them to the UI thread (see ServerForm).
    /// </summary>
    internal sealed class ClinicServer
    {
        private static readonly string[] AllowedStatuses = { "Scheduled", "Done", "Cancelled" };

        // ---- shared state ----
        // The client list is used by the accept loop, by every client task, by broadcasts
        // and by the UI (snapshot). List<T> is not thread-safe -> every access is inside lock(_clientsLock).
        private readonly object _clientsLock = new object();
        private readonly List<ClientSession> _clients = new List<ClientSession>();

        private int _nextClientId;          // Interlocked
        private long _messagesReceived;     // Interlocked
        private long _messagesSent;         // Interlocked

        // Changed only by Start/StopAsync, which are called from the UI thread.
        private TcpListener _listener;
        private CancellationTokenSource _cts;
        private Task _acceptTask;

        public event Action<string> Log;          // raised on worker threads
        public event Action ClientsChanged;       // raised on worker threads

        public bool IsRunning { get { return _listener != null; } }
        public int Port { get; private set; }
        public long MessagesReceived { get { return Interlocked.Read(ref _messagesReceived); } }
        public long MessagesSent { get { return Interlocked.Read(ref _messagesSent); } }

        // =====================================================================
        // Start / Stop
        // =====================================================================

        /// <summary>Starts listening. Throws SocketException if the port is already in use.</summary>
        public void Start(int port)
        {
            if (IsRunning) throw new InvalidOperationException("The server is already running.");

            TcpListener listener = new TcpListener(IPAddress.Any, port);   // all network interfaces
            listener.Start();                                               // may throw (port in use)

            _listener = listener;
            _cts = new CancellationTokenSource();
            Port = port;

            OnLog("Server started. Listening on port " + port + " (endpoint " + listener.LocalEndpoint + ").");
            _acceptTask = AcceptLoopAsync(listener, _cts.Token);
        }

        public async Task StopAsync()
        {
            if (!IsRunning) return;

            OnLog("Stopping server...");
            TcpListener listener = _listener;
            CancellationTokenSource cts = _cts;

            // 1) Say goodbye to every client (best effort, max 1 second).
            Task bye = BroadcastAsync(Protocol.Build(Protocol.Bye, "The clinic server is shutting down."), null, CancellationToken.None);
            await Task.WhenAny(bye, Task.Delay(1000));

            // 2) Cancel all loops, stop listening and close every socket.
            cts.Cancel();
            listener.Stop();

            ClientSession[] sessions;
            lock (_clientsLock) sessions = _clients.ToArray();
            foreach (ClientSession s in sessions) s.Close();

            // 3) Wait until the accept loop and every client task have finished (max 3 seconds).
            List<Task> running = sessions.Where(s => s.HandlerTask != null).Select(s => s.HandlerTask).ToList();
            if (_acceptTask != null) running.Add(_acceptTask);
            await Task.WhenAny(Task.WhenAll(running), Task.Delay(3000));

            lock (_clientsLock) _clients.Clear();
            cts.Dispose();
            _cts = null;
            _listener = null;
            _acceptTask = null;

            OnLog("Server stopped. All connections closed.");
            OnClientsChanged();
        }

        // =====================================================================
        // Accept loop: one task waits for new clients
        // =====================================================================

        private async Task AcceptLoopAsync(TcpListener listener, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient tcp;
                try
                {
                    tcp = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (ObjectDisposedException)
                {
                    break;                                  // listener.Stop() was called
                }
                catch (InvalidOperationException)
                {
                    break;                                  // listener is not started anymore
                }
                catch (SocketException ex)
                {
                    if (token.IsCancellationRequested) break;
                    OnLog("Accept error: " + ex.Message);
                    continue;
                }

                if (token.IsCancellationRequested)
                {
                    tcp.Close();
                    break;
                }

                ClientSession session;
                try
                {
                    session = new ClientSession(Interlocked.Increment(ref _nextClientId), tcp);
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is SocketException)
                {
                    OnLog("A client disconnected before it could be registered: " + ex.Message);
                    tcp.Close();
                    continue;
                }

                lock (_clientsLock) _clients.Add(session);

                OnLog("Client #" + session.Id + " connected from " + session.EndPoint + ".");
                OnClientsChanged();

                // Each client is served by its own independent task.
                session.HandlerTask = HandleClientAsync(session, token);
            }
        }

        // =====================================================================
        // One task per client: continuous asynchronous receive loop
        // =====================================================================

        private async Task HandleClientAsync(ClientSession session, CancellationToken token)
        {
            string reason = "client disconnected";

            // When the server stops, closing the socket wakes up the pending ReadAsync.
            using (token.Register(session.Close))
            {
                try
                {
                    await SendAsync(session, Protocol.Build(Protocol.Welcome, "Care Clinic Server",
                        session.Id.ToString(CultureInfo.InvariantCulture)), token).ConfigureAwait(false);

                    while (!token.IsCancellationRequested)
                    {
                        string message = await MessageFraming.ReadMessageAsync(session.Stream, token).ConfigureAwait(false);
                        if (message == null) break;   // the client closed the connection

                        Interlocked.Increment(ref _messagesReceived);
                        OnLog("Received from " + session.Name + " (#" + session.Id + "): " + Shorten(message));

                        await ProcessRequestAsync(session, Protocol.Parse(message), token).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    reason = "server stopping";
                }
                catch (ObjectDisposedException)
                {
                    reason = token.IsCancellationRequested ? "server stopping" : "connection closed";
                }
                catch (IOException ex)
                {
                    reason = token.IsCancellationRequested ? "server stopping" : "connection lost (" + ex.Message + ")";
                }
                catch (SocketException ex)
                {
                    reason = "network error (" + ex.Message + ")";
                }
                catch (InvalidDataException ex)
                {
                    reason = "protocol error (" + ex.Message + ")";
                }
                catch (Exception ex)
                {
                    reason = "unexpected error (" + ex.Message + ")";
                }
                finally
                {
                    lock (_clientsLock) _clients.Remove(session);
                    session.Close();
                    OnLog("Client #" + session.Id + " (" + session.Name + ") disconnected: " + reason + ".");
                    OnClientsChanged();
                }
            }
        }

        // =====================================================================
        // Request handling (request / reply + broadcast)
        // =====================================================================

        private async Task ProcessRequestAsync(ClientSession s, string[] f, CancellationToken token)
        {
            string command = f[0].Trim().ToUpperInvariant();
            try
            {
                switch (command)
                {
                    case Protocol.Hello:
                        await HandleHelloAsync(s, f, token).ConfigureAwait(false);
                        break;
                    case Protocol.Book:
                        await HandleBookAsync(s, f, token).ConfigureAwait(false);
                        break;
                    case Protocol.Today:
                        await HandleTodayAsync(s, token).ConfigureAwait(false);
                        break;
                    case Protocol.Status:
                        await HandleStatusAsync(s, f, token).ConfigureAwait(false);
                        break;
                    case Protocol.Call:
                        await HandleCallAsync(s, f, token).ConfigureAwait(false);
                        break;
                    case Protocol.Note:
                        await HandleNoteAsync(s, f, token).ConfigureAwait(false);
                        break;
                    default:
                        await ReplyErrorAsync(s, command, "Unknown command.", token).ConfigureAwait(false);
                        break;
                }
            }
            catch (SqlException ex)
            {
                // A database problem must not disconnect the client: report it and keep the session.
                OnLog("Database error while handling " + command + ": " + ex.Message);
                string text = (ex.Number == 2627 || ex.Number == 2601)
                    ? "This date and time is already booked. Choose another slot."
                    : "Database error on the server (" + ex.Number + ").";
                await ReplyErrorAsync(s, command, text, token).ConfigureAwait(false);
            }
        }

        private async Task HandleHelloAsync(ClientSession s, string[] f, CancellationToken token)
        {
            string name = Field(f, 1);
            if (name == "" || name.Length > 40)
            {
                await ReplyErrorAsync(s, Protocol.Hello, "Client name must be 1 to 40 characters.", token).ConfigureAwait(false);
                return;
            }

            s.Name = name;
            OnClientsChanged();
            await ReplyOkAsync(s, Protocol.Hello, "Welcome " + name + "! You are client #" + s.Id + ".", token).ConfigureAwait(false);
            await BroadcastAsync(Protocol.Build(Protocol.Notify, name + " joined the clinic network."), s, token).ConfigureAwait(false);
        }

        private async Task HandleBookAsync(ClientSession s, string[] f, CancellationToken token)
        {
            string patient = Field(f, 1);
            string dateText = Field(f, 2);
            string timeText = Field(f, 3);
            string procedure = Field(f, 4);

            // ---- validation (same rules as the Appointments form) ----
            if (patient == "" || patient.Length > 100)
            {
                await ReplyErrorAsync(s, Protocol.Book, "Patient name is required (max 100 characters).", token).ConfigureAwait(false);
                return;
            }
            DateTime date;
            if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                await ReplyErrorAsync(s, Protocol.Book, "Date must be YYYY-MM-DD.", token).ConfigureAwait(false);
                return;
            }
            if (date < DateTime.Today || date > DateTime.Today.AddYears(1))
            {
                await ReplyErrorAsync(s, Protocol.Book, "Date must be between today and one year from now.", token).ConfigureAwait(false);
                return;
            }
            DateTime parsedTime;
            if (!DateTime.TryParseExact(timeText, new[] { "HH:mm", "H:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedTime))
            {
                await ReplyErrorAsync(s, Protocol.Book, "Time must be HH:MM (example 14:30).", token).ConfigureAwait(false);
                return;
            }
            TimeSpan time = parsedTime.TimeOfDay;
            if (time < new TimeSpan(8, 0, 0) || time > new TimeSpan(22, 0, 0))
            {
                await ReplyErrorAsync(s, Protocol.Book, "The clinic works from 08:00 to 22:00.", token).ConfigureAwait(false);
                return;
            }
            if (procedure == "" || procedure.Length > 100)
            {
                await ReplyErrorAsync(s, Protocol.Book, "Procedure is required (max 100 characters).", token).ConfigureAwait(false);
                return;
            }

            // ---- database work on a worker thread (blocking ADO.NET calls) ----
            int? patientId = await Task.Run(() => DbHelper.FindPatientId(patient), token).ConfigureAwait(false);
            if (patientId == null)
            {
                await ReplyErrorAsync(s, Protocol.Book, "No patient named \"" + patient + "\". Add the patient first from the Patients page.", token).ConfigureAwait(false);
                return;
            }

            object newId = await Task.Run(() => DbHelper.Scalar(
                @"INSERT INTO Appointments (PatientID, AppDate, AppTime, ProcedureName, Status)
                  OUTPUT INSERTED.AppointmentID
                  VALUES (@PatientID, @AppDate, @AppTime, @Procedure, N'Scheduled')",
                DbHelper.Param("@PatientID", SqlDbType.Int, patientId.Value),
                DbHelper.Param("@AppDate", SqlDbType.Date, date),
                DbHelper.Param("@AppTime", SqlDbType.Time, time),
                DbHelper.Param("@Procedure", SqlDbType.NVarChar, procedure, 100)), token).ConfigureAwait(false);

            string when = date.ToString("yyyy-MM-dd") + " " + time.ToString(@"hh\:mm");
            await ReplyOkAsync(s, Protocol.Book, "Appointment #" + newId + " booked for " + patient + " on " + when + ".", token).ConfigureAwait(false);
            await BroadcastAsync(Protocol.Build(Protocol.Notify,
                "New appointment #" + newId + ": " + patient + " - " + procedure + " on " + when + " (booked by " + s.Name + ")."),
                s, token).ConfigureAwait(false);
        }

        private async Task HandleTodayAsync(ClientSession s, CancellationToken token)
        {
            DataTable table = await Task.Run(() => DbHelper.GetTable(
                @"SELECT a.AppointmentID, CONVERT(varchar(5), a.AppTime, 108) AS AppTime,
                         p.Name, a.ProcedureName, a.Status
                  FROM Appointments a
                  INNER JOIN Patients p ON p.PatientID = a.PatientID
                  WHERE a.AppDate = @Today
                  ORDER BY a.AppTime",
                DbHelper.Param("@Today", SqlDbType.Date, DateTime.Today)), token).ConfigureAwait(false);

            List<string> fields = new List<string> { Protocol.Schedule, table.Rows.Count.ToString(CultureInfo.InvariantCulture) };
            foreach (DataRow r in table.Rows)
            {
                fields.Add(Convert.ToString(r["AppointmentID"], CultureInfo.InvariantCulture));
                fields.Add(Convert.ToString(r["AppTime"]));
                fields.Add(Convert.ToString(r["Name"]));
                fields.Add(Convert.ToString(r["ProcedureName"]));
                fields.Add(Convert.ToString(r["Status"]));
            }

            await SendAsync(s, Protocol.Build(fields.ToArray()), token).ConfigureAwait(false);
        }

        private async Task HandleStatusAsync(ClientSession s, string[] f, CancellationToken token)
        {
            int id;
            if (!int.TryParse(Field(f, 1), out id) || id <= 0)
            {
                await ReplyErrorAsync(s, Protocol.Status, "Appointment ID must be a positive number.", token).ConfigureAwait(false);
                return;
            }
            string status = Array.Find(AllowedStatuses, a => a.Equals(Field(f, 2), StringComparison.OrdinalIgnoreCase));
            if (status == null)
            {
                await ReplyErrorAsync(s, Protocol.Status, "Status must be Scheduled, Done or Cancelled.", token).ConfigureAwait(false);
                return;
            }

            object patientName = await Task.Run(() => DbHelper.Scalar(
                @"UPDATE Appointments SET Status = @Status WHERE AppointmentID = @ID;
                  SELECT p.Name FROM Appointments a INNER JOIN Patients p ON p.PatientID = a.PatientID
                  WHERE a.AppointmentID = @ID;",
                DbHelper.Param("@Status", SqlDbType.NVarChar, status, 20),
                DbHelper.Param("@ID", SqlDbType.Int, id)), token).ConfigureAwait(false);

            if (patientName == null || patientName == DBNull.Value)
            {
                await ReplyErrorAsync(s, Protocol.Status, "Appointment #" + id + " was not found.", token).ConfigureAwait(false);
                return;
            }

            await ReplyOkAsync(s, Protocol.Status, "Appointment #" + id + " is now " + status + ".", token).ConfigureAwait(false);
            await BroadcastAsync(Protocol.Build(Protocol.Notify,
                "Appointment #" + id + " (" + patientName + ") changed to " + status + " by " + s.Name + "."), s, token).ConfigureAwait(false);
        }

        private async Task HandleCallAsync(ClientSession s, string[] f, CancellationToken token)
        {
            string patient = Field(f, 1);
            if (patient == "" || patient.Length > 100)
            {
                await ReplyErrorAsync(s, Protocol.Call, "Enter the patient name to call.", token).ConfigureAwait(false);
                return;
            }

            await ReplyOkAsync(s, Protocol.Call, "Call sent for " + patient + ".", token).ConfigureAwait(false);
            await BroadcastAsync(Protocol.Build(Protocol.Notify,
                s.Name + " is calling patient " + patient + " - please send them in."), s, token).ConfigureAwait(false);
        }

        private async Task HandleNoteAsync(ClientSession s, string[] f, CancellationToken token)
        {
            string text = Field(f, 1);
            if (text == "" || text.Length > 300)
            {
                await ReplyErrorAsync(s, Protocol.Note, "Note must be 1 to 300 characters.", token).ConfigureAwait(false);
                return;
            }

            int count = await BroadcastAsync(Protocol.Build(Protocol.Notify, "Note from " + s.Name + ": " + text), s, token).ConfigureAwait(false);
            await ReplyOkAsync(s, Protocol.Note, "Note delivered to " + count + " other client(s).", token).ConfigureAwait(false);
        }

        // =====================================================================
        // Sending helpers
        // =====================================================================

        private Task ReplyOkAsync(ClientSession s, string command, string text, CancellationToken token)
        {
            return SendAsync(s, Protocol.Build(Protocol.Ok, command, text), token);
        }

        private Task ReplyErrorAsync(ClientSession s, string command, string text, CancellationToken token)
        {
            OnLog("Rejected " + command + " from " + s.Name + ": " + text);
            return SendAsync(s, Protocol.Build(Protocol.Error, command, text), token);
        }

        private async Task SendAsync(ClientSession s, string message, CancellationToken token)
        {
            await s.SendAsync(message, token).ConfigureAwait(false);
            Interlocked.Increment(ref _messagesSent);
        }

        /// <summary>Server announcement typed by the doctor/admin in the server window.</summary>
        public Task<int> BroadcastAnnouncementAsync(string text)
        {
            CancellationTokenSource cts = _cts;
            if (cts == null) throw new InvalidOperationException("The server is not running.");
            OnLog("Broadcast: " + text);
            return BroadcastAsync(Protocol.Build(Protocol.Notify, "[Server] " + text), null, cts.Token);
        }

        /// <summary>Sends a message to every client except 'except'. Returns how many received it.</summary>
        private async Task<int> BroadcastAsync(string message, ClientSession except, CancellationToken token)
        {
            ClientSession[] targets;
            lock (_clientsLock)                       // take a snapshot, never send while holding the lock
                targets = _clients.Where(c => c != except).ToArray();

            bool[] results = await Task.WhenAll(targets.Select(c => TrySendAsync(c, message, token))).ConfigureAwait(false);
            return results.Count(ok => ok);
        }

        // A failed send to one client must not stop the broadcast to the others.
        private async Task<bool> TrySendAsync(ClientSession s, string message, CancellationToken token)
        {
            try
            {
                await SendAsync(s, message, token).ConfigureAwait(false);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is SocketException)
            {
                OnLog("Could not send to client #" + s.Id + " (" + ex.Message + "). Closing it.");
                s.Close();   // its receive loop ends and removes it from the list
                return false;
            }
        }

        // =====================================================================
        // Misc
        // =====================================================================

        public ClientSession[] GetClientsSnapshot()
        {
            lock (_clientsLock) return _clients.ToArray();
        }

        private static string Field(string[] f, int index)
        {
            return index < f.Length ? f[index].Trim() : "";
        }

        private static string Shorten(string message)
        {
            string text = string.Join(" | ", Protocol.Parse(message));
            return text.Length > 120 ? text.Substring(0, 120) + "..." : text;
        }

        private void OnLog(string text)
        {
            Action<string> handler = Log;
            if (handler != null) handler(text);
        }

        private void OnClientsChanged()
        {
            Action handler = ClientsChanged;
            if (handler != null) handler();
        }
    }
}
