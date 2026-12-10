# Care Clinic – Clinic Management System (CS312)

A Windows Forms (.NET Framework 4.7.2) clinic management system backed by SQL Server.
It handles patients, appointments and billing, shows reports and charts, and includes a
multithreaded TCP client/server module. Reception desks and doctor rooms use this module
to book appointments and receive live notifications.

## Solution structure

| Project / folder | What it is |
|---|---|
| `WindowsFormsApp1` | Main application: login, dashboard, patients, appointments, billing, Report Center, charts, and the **Clinic Server** (TCP server window) |
| `WindowsFormsApp1/Network` | Server networking code: `ClinicServer`, `ClientSession`, `MessageFraming` / `Protocol` |
| `CareClinicClient` | **TCP client application** for a reception desk or doctor's room |
| `Database/CareClinicDB.sql` | Script that creates the database with sample data |

## Requirements

- Visual Studio 2019/2022 with the ".NET desktop development" workload
- .NET Framework 4.7.2
- SQL Server Express or LocalDB (`(localdb)\MSSQLLocalDB`, installed with Visual Studio)

## Database setup

1. Open `Database/CareClinicDB.sql` in SQL Server Management Studio, or in Visual Studio (SQL Server Object Explorer).
2. Run the whole script. It creates the `CareClinicDB` database, its tables and sample data.
3. The app uses `(localdb)\MSSQLLocalDB` by default. If you use another SQL Server instance (for example `localhost\SQLEXPRESS`), edit the `ConnectionString` in
   `WindowsFormsApp1/DbHelper.cs`. The project uses Windows authentication (`Integrated Security=True`), so the repository contains no database password.

Sample login (demo data only): user `Martina Nabil`, role `Doctor`. The demo password is in the SQL script.

## Build and run

1. Clone the repository.
2. Open `CareClinic.sln`. It contains both projects: `WindowsFormsApp1` (main app + server) and `CareClinicClient`.
3. Right-click the solution and choose **Restore NuGet Packages**. The main project uses `Microsoft.Data.SqlClient`.
4. Build the solution (Ctrl+Shift+B).

To run the server and the clients together, right-click the solution and choose **Properties > Startup Project > Multiple startup projects**. Set both `WindowsFormsApp1` and `CareClinicClient` to **Start**. You can also run `CareClinicClient\bin\Debug\CareClinicClient.exe` several times to get several clients.

## Starting the server

1. Run `WindowsFormsApp1` and log in.
2. On the Dashboard, click **Clinic Server (Network)**.
3. Keep port `5000`, or type a port between 1024 and 65535, then click **Start Server**.
4. The window shows the status, the server's IP addresses, the connected clients, a live log and message counters.
5. Use **Broadcast** to send an announcement to all clients. **Stop Server** disconnects every client cleanly. Closing the window also stops the server first.

## Connecting a client

1. Run `CareClinicClient`. To test several clients, run it two or more times.
2. Fill in **Server IP**, **Port** and **Desk name** (for example `Reception 1` or `Doctor Room`), then click **Connect**.
3. Available actions:
   - **Book**: the server checks that the patient exists and saves a new appointment in the database. All clients are notified.
   - **Load today's schedule**: the server reads today's appointments from the database. The client refreshes this list automatically when another desk makes a change.
   - **Update status**: marks an appointment as Done, Cancelled or Scheduled.
   - **Call patient**: the doctor's room tells every reception desk to send a patient in.
   - **Send note**: sends a text message to all the other desks.

## IP address and port

| Setting | Value |
|---|---|
| Same PC | `127.0.0.1` (localhost / loopback) |
| Different PCs on the same network | the server PC's LAN IP, shown in the server window. Allow the app through Windows Firewall. |
| Default port | `5000` (TCP) |
| Server listens on | `IPAddress.Any` (all network interfaces) |

## Multithreading and asynchronous programming

| Feature | Where |
|---|---|
| Background report generation: 4 worker tasks (`Task.Run`) analyse patients in parallel, each with its own SQL connection | `ReportService.GenerateReportAsync` |
| Progress reporting with `IProgress<T>` / `Progress<T>`, a `ProgressBar` and a status label (Ready, Processing, Completed, Cancelled, Failed) | `ReportCenter` |
| Cooperative cancellation with `CancellationTokenSource`, `ThrowIfCancellationRequested`, a linked token, and `SqlCommand.Cancel` through `token.Register`; the Cancel button works, and the operation can be started again | `ReportService`, `ReportCenter` |
| Background CSV export (`Task.Run`) to a temporary file; a cancelled export leaves no half-written file | `ReportService.ExportToCsvAsync` |
| Synchronization: `lock` protects the shared result list and counter, and `Interlocked` takes the next work item | `ReportService` |
| `async` event handlers and `Task.WhenAll`: dashboard statistics and today's schedule load in parallel off the UI thread | `Dashboard.LoadDashboardAsync` |
| Chart data loads asynchronously and the chart repaints when it is ready | `charts.LoadChartDataAsync` |
| Exception handling: `try`/`catch`/`finally`, with `OperationCanceledException` handled separately from SQL and IO errors; the GUI is always restored | `ReportCenter`, `Dashboard`, `charts` |
| A window cannot close while a background operation is still running | `ReportCenter_FormClosing` |

## Network application

| Feature | Where |
|---|---|
| `TcpListener.Start()` / `AcceptTcpClientAsync()` / `Stop()` | `ClinicServer` |
| `TcpClient.ConnectAsync()` with a 5-second timeout, and `GetStream()` | `ClinicClient` |
| `NetworkStream.ReadAsync` / `WriteAsync`, `Encoding.UTF8.GetBytes` / `GetString` | `MessageFraming` |
| Message framing: a 4-byte length prefix followed by a UTF-8 payload, with fields separated by `|` (escaped) | `MessageFraming`, `Protocol` |
| Bidirectional request/reply (`BOOK`, `TODAY`, `STATUS`, `CALL`, `NOTE` → `OK` / `ERR` / `SCHEDULE`) | `ClinicServer.ProcessRequestAsync` |
| Continuous async receive loop on both sides; one connection is used for the whole session | `HandleClientAsync`, `ReceiveLoopAsync` |
| Multi-client: every client is handled by its own independent task | `ClinicServer.AcceptLoopAsync` |
| Connected-client list protected by `lock` (add, remove, snapshot); broadcasts send from a snapshot and never while holding the lock | `ClinicServer` |
| A per-client `SemaphoreSlim` stops a reply and a broadcast from writing at the same time and corrupting the stream | `ClientSession.SendAsync`, `ClinicClient.SendAsync` |
| Broadcast notifications (new appointment, status change, call patient, notes, server announcements) | `ClinicServer.BroadcastAsync` |
| Thread-safe GUI updates with `InvokeRequired` / `BeginInvoke` | `ServerForm.RunOnUi`, `ClientForm.RunOnUi` |
| Graceful shutdown: the server sends `BYE`, cancels its tokens, stops the listener, closes the sockets and waits for the tasks; the server can be restarted and clients can reconnect | `ClinicServer.StopAsync`, `ClinicClient.DisconnectAsync` |
| Input validation: address, port, desk name, empty messages, sending while not connected, starting twice, connecting twice; buttons are enabled or disabled according to the state | `ServerForm`, `ClientForm` |
| Network exceptions handled: port already in use, server not running (connection refused), wrong address, timeout, unexpected disconnection, protocol errors | both forms, `ClinicServer`, `ClinicClient` |
| Database integration: bookings and status changes are saved through ADO.NET (`DbHelper`); a duplicate slot returns a clear error | `ClinicServer.HandleBookAsync` / `HandleStatusAsync` |

## Suggested test scenario

1. Start the server and connect two clients, `Reception 1` and `Doctor Room`.
2. In Reception 1, book an appointment for `Mona Said`. Doctor Room receives a notification and its schedule refreshes.
3. Book the same date and time again. The server rejects it because the slot is taken.
4. In Doctor Room, select the appointment, set it to **Done**, then click **Call patient**. Reception 1 is notified.
5. Close one client. The other client keeps working.
6. Click **Stop Server**. The clients show "Server: The clinic server is shutting down."
7. Start the server again and reconnect the clients.
