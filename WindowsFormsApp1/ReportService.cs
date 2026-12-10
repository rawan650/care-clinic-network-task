using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    // ------------------------------------------------------------------
    // Data classes (no UI code here)
    // ------------------------------------------------------------------

    /// <summary>One row of the report = one patient with appointment and billing numbers.</summary>
    internal sealed class PatientReportRow
    {
        public int PatientId { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public int Age { get; set; }

        public int TotalAppointments { get; set; }
        public int ScheduledAppointments { get; set; }
        public int DoneAppointments { get; set; }
        public int CancelledAppointments { get; set; }

        public decimal TotalBilled { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalUnpaid { get; set; }
    }

    /// <summary>
    /// The finished report. It is never modified after it is created,
    /// so the UI thread and a background thread can both read it safely.
    /// </summary>
    internal sealed class ClinicReport
    {
        public ClinicReport(DateTime generatedAt, IReadOnlyList<PatientReportRow> rows)
        {
            GeneratedAt = generatedAt;
            Rows = rows;
        }

        public DateTime GeneratedAt { get; }
        public IReadOnlyList<PatientReportRow> Rows { get; }

        public int PatientCount => Rows.Count;
        public int AppointmentCount => Rows.Sum(r => r.TotalAppointments);
        public decimal TotalBilled => Rows.Sum(r => r.TotalBilled);
        public decimal TotalPaid => Rows.Sum(r => r.TotalPaid);
        public decimal TotalUnpaid => Rows.Sum(r => r.TotalUnpaid);
    }

    /// <summary>The value we send through IProgress&lt;T&gt;: how much work is done out of the total.</summary>
    internal sealed class ReportProgress
    {
        public ReportProgress(int done, int total, string message)
        {
            Done = done;
            Total = total;
            Message = message;
        }

        public int Done { get; }
        public int Total { get; }
        public string Message { get; }
    }

    // ------------------------------------------------------------------
    // The service: all the long-running work lives here
    // ------------------------------------------------------------------

    internal sealed class ReportService
    {
        // How many patients are analysed at the same time (each one uses its own connection).
        private const int WorkerCount = 4;

        // One query per patient: appointment counts + billing sums (real database work).
        private const string PatientStatsSql =
            @"SELECT
                (SELECT COUNT(*) FROM Appointments WHERE PatientID = @ID),
                (SELECT COUNT(*) FROM Appointments WHERE PatientID = @ID AND Status = N'Scheduled'),
                (SELECT COUNT(*) FROM Appointments WHERE PatientID = @ID AND Status = N'Done'),
                (SELECT COUNT(*) FROM Appointments WHERE PatientID = @ID AND Status = N'Cancelled'),
                (SELECT ISNULL(SUM(Amount), 0) FROM Bills WHERE PatientID = @ID),
                (SELECT ISNULL(SUM(Amount), 0) FROM Bills WHERE PatientID = @ID AND IsPaid = 1),
                (SELECT ISNULL(SUM(Amount), 0) FROM Bills WHERE PatientID = @ID AND IsPaid = 0)";

        // ================= 1) Generate the report =================

        public async Task<ClinicReport> GenerateReportAsync(IProgress<ReportProgress> progress, CancellationToken token)
        {
            progress?.Report(new ReportProgress(0, 0, "Loading patient list..."));

            // Step 1: load the patient list on a background thread.
            List<PatientReportRow> patients = await Task.Run(() => LoadPatientList(token), token);

            int total = patients.Count;
            if (total == 0)
                return new ClinicReport(DateTime.Now, new List<PatientReportRow>());

            // ---- shared state used by several worker threads ----
            var results = new List<PatientReportRow>(total); // List<T> is NOT thread-safe -> protected by 'sync'
            object sync = new object();
            int completed = 0;                                // changed inside the lock
            int nextIndex = -1;                               // changed with Interlocked
            int step = Math.Max(1, total / 100);              // do not flood the UI with 10,000 updates

            int workers = Math.Min(WorkerCount, total);

            // A linked token lets us stop the other workers if one worker fails.
            using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                CancellationToken ct = linked.Token;
                var tasks = new List<Task>();

                for (int w = 0; w < workers; w++)
                {
                    tasks.Add(Task.Run(() =>
                    {
                        try
                        {
                            while (true)
                            {
                                ct.ThrowIfCancellationRequested();

                                // Each worker takes the next patient. Interlocked makes this step atomic.
                                int index = Interlocked.Increment(ref nextIndex);
                                if (index >= total) break;

                                PatientReportRow row = patients[index];
                                LoadPatientStats(row, ct);

                                int done;
                                lock (sync)
                                {
                                    results.Add(row);
                                    completed++;
                                    done = completed;
                                }

                                if (done % step == 0 || done == total)
                                    progress?.Report(new ReportProgress(done, total, "Analysed " + row.Name));
                            }
                        }
                        catch
                        {
                            linked.Cancel(); // tell the other workers to stop, then rethrow
                            throw;
                        }
                    }, ct));
                }

                // Wait (without blocking the UI) until all workers finish.
                // Throws OperationCanceledException if cancelled, or the first real error.
                await Task.WhenAll(tasks);
            }

            // All workers are finished here, so no lock is needed anymore.
            // Workers finish in random order, so we sort for a stable report.
            List<PatientReportRow> sorted = results
                .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.PatientId)
                .ToList();

            return new ClinicReport(DateTime.Now, sorted);
        }

        private static List<PatientReportRow> LoadPatientList(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            DataTable table = DbHelper.GetTable("SELECT PatientID, Name, Phone, Age FROM Patients ORDER BY Name");

            var list = new List<PatientReportRow>(table.Rows.Count);
            foreach (DataRow r in table.Rows)
            {
                list.Add(new PatientReportRow
                {
                    PatientId = Convert.ToInt32(r["PatientID"]),
                    Name = Convert.ToString(r["Name"]),
                    Phone = Convert.ToString(r["Phone"]),
                    Age = Convert.ToInt32(r["Age"])
                });
            }
            return list;
        }

        // Runs on a worker thread. Uses its OWN connection (connections are never shared between threads).
        private static void LoadPatientStats(PatientReportRow row, CancellationToken ct)
        {
            using (SqlConnection con = DbHelper.GetConnection())
            using (SqlCommand cmd = new SqlCommand(PatientStatsSql, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = row.PatientId;
                con.Open();

                // If the token is cancelled while the query is running, cancel the SQL command too.
                using (ct.Register(() => cmd.Cancel()))
                {
                    try
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                row.TotalAppointments = reader.GetInt32(0);
                                row.ScheduledAppointments = reader.GetInt32(1);
                                row.DoneAppointments = reader.GetInt32(2);
                                row.CancelledAppointments = reader.GetInt32(3);
                                row.TotalBilled = reader.GetDecimal(4);
                                row.TotalPaid = reader.GetDecimal(5);
                                row.TotalUnpaid = reader.GetDecimal(6);
                            }
                        }
                    }
                    catch (SqlException) when (ct.IsCancellationRequested)
                    {
                        // The SQL error was caused by our own cancel -> report it as a cancellation.
                        throw new OperationCanceledException(ct);
                    }
                }
            }
        }

        // ================= 2) Export to CSV =================

        public Task ExportToCsvAsync(ClinicReport report, string filePath,
                                     IProgress<ReportProgress> progress, CancellationToken token)
        {
            return Task.Run(() =>
            {
                // Write to a temporary file first, so a cancelled export never leaves a half-written CSV.
                string tempPath = filePath + ".tmp";
                try
                {
                    int total = report.Rows.Count;
                    int step = Math.Max(1, total / 100);

                    // UTF8 with BOM so Excel shows Arabic names correctly.
                    using (StreamWriter writer = new StreamWriter(tempPath, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine("PatientID,Name,Phone,Age,TotalAppointments,Scheduled,Done,Cancelled,TotalBilled,TotalPaid,TotalUnpaid");

                        for (int i = 0; i < total; i++)
                        {
                            token.ThrowIfCancellationRequested();

                            PatientReportRow r = report.Rows[i];
                            writer.WriteLine(string.Join(",", new[]
                            {
                                r.PatientId.ToString(CultureInfo.InvariantCulture),
                                Csv(r.Name, true),
                                Csv(r.Phone, false),
                                r.Age.ToString(CultureInfo.InvariantCulture),
                                r.TotalAppointments.ToString(CultureInfo.InvariantCulture),
                                r.ScheduledAppointments.ToString(CultureInfo.InvariantCulture),
                                r.DoneAppointments.ToString(CultureInfo.InvariantCulture),
                                r.CancelledAppointments.ToString(CultureInfo.InvariantCulture),
                                r.TotalBilled.ToString("0.00", CultureInfo.InvariantCulture),
                                r.TotalPaid.ToString("0.00", CultureInfo.InvariantCulture),
                                r.TotalUnpaid.ToString("0.00", CultureInfo.InvariantCulture)
                            }));

                            int done = i + 1;
                            if (done % step == 0 || done == total)
                                progress?.Report(new ReportProgress(done, total, "Writing CSV"));
                        }
                    }

                    token.ThrowIfCancellationRequested();

                    if (File.Exists(filePath)) File.Delete(filePath);
                    File.Move(tempPath, filePath);
                }
                catch
                {
                    TryDelete(tempPath);
                    throw;
                }
            }, token);
        }

        // Quotes a value when needed. guardFormula stops Excel from running text like "=1+1" as a formula.
        private static string Csv(string value, bool guardFormula)
        {
            if (string.IsNullOrEmpty(value)) return "";

            if (guardFormula && "=+-@".IndexOf(value[0]) >= 0)
                value = "'" + value;

            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
                value = "\"" + value.Replace("\"", "\"\"") + "\"";

            return value;
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { /* best effort only */ }
        }
    }
}
