using System;
using System.Data;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class ReportCenter : Form
    {
        private readonly ReportService _service = new ReportService();

        private CancellationTokenSource _cts;   // one per running operation, disposed when it ends
        private bool _isBusy;                   // true while generate/export is running
        private bool _closeRequested;           // user tried to close the form during an operation
        private ClinicReport _report;           // last generated report (never modified after creation)

        public ReportCenter()
        {
            InitializeComponent();
            SetupGrid();
            UpdateButtons();
            UiTheme.Apply(this);
        }

        // ---------------- UI setup ----------------
        private void SetupGrid()
        {
            dgvReport.AllowUserToAddRows = false;
            dgvReport.AllowUserToDeleteRows = false;
            dgvReport.ReadOnly = true;
            dgvReport.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvReport.MultiSelect = false;
            dgvReport.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        }

        private void UpdateButtons()
        {
            btnGenerate.Enabled = !_isBusy;
            btnExport.Enabled = !_isBusy && _report != null && _report.Rows.Count > 0;
            btnCancel.Enabled = _isBusy && _cts != null && !_cts.IsCancellationRequested;
        }

        // ---------------- Start / end of an operation ----------------
        // Everything below runs on the UI thread, so _isBusy / _cts need no lock.
        private CancellationToken BeginOperation(string status)
        {
            _isBusy = true;
            _cts = new CancellationTokenSource();

            progressBar.Maximum = 100;
            progressBar.Value = 0;
            lblStatus.Text = status;
            UpdateButtons();

            return _cts.Token;
        }

        private void EndOperation()
        {
            if (_cts != null)
            {
                _cts.Dispose();
                _cts = null;
            }
            _isBusy = false;
            UpdateButtons();

            // The user asked to close while we were busy -> close now that everything is finished.
            if (_closeRequested)
                Close();
        }

        // Called on the UI thread by Progress<T> (it captured the UI SynchronizationContext).
        private void OnProgress(ReportProgress p)
        {
            if (p.Total > 0)
            {
                progressBar.Maximum = p.Total;
                progressBar.Value = Math.Min(p.Done, p.Total);
                lblStatus.Text = p.Message + "  (" + p.Done + " / " + p.Total + ")";
            }
            else
            {
                lblStatus.Text = p.Message;
            }
        }

        // ---------------- Generate ----------------
        // async void is allowed here because this is an event handler.
        private async void btnGenerate_Click(object sender, EventArgs e)
        {
            if (_isBusy) return;   // protection against a second start

            _report = null;
            dgvReport.DataSource = null;
            lblSummary.Text = "";

            CancellationToken token = BeginOperation("Starting...");
            var progress = new Progress<ReportProgress>(OnProgress);   // created on the UI thread

            try
            {
                ClinicReport report = await _service.GenerateReportAsync(progress, token);

                // Back on the UI thread after the await -> safe to touch controls.
                _report = report;
                ShowReport(report);
                progressBar.Value = progressBar.Maximum;
                lblStatus.Text = "Report ready: " + report.PatientCount + " patients ("
                                 + report.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss") + ").";
            }
            catch (OperationCanceledException)
            {
                progressBar.Value = 0;
                lblStatus.Text = "Report generation was cancelled.";
            }
            catch (SqlException ex)
            {
                progressBar.Value = 0;
                lblStatus.Text = "Report failed (database error).";
                DbHelper.ShowError(ex);
            }
            catch (Exception ex)
            {
                progressBar.Value = 0;
                lblStatus.Text = "Report failed.";
                MessageBox.Show("Unexpected error while generating the report:" + Environment.NewLine + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                EndOperation();
            }
        }

        // ---------------- Export ----------------
        private async void btnExport_Click(object sender, EventArgs e)
        {
            if (_isBusy || _report == null) return;

            ClinicReport report = _report;
            string path;

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "CSV file (*.csv)|*.csv";
                dialog.FileName = "ClinicReport_" + report.GeneratedAt.ToString("yyyyMMdd_HHmmss") + ".csv";
                dialog.OverwritePrompt = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                path = dialog.FileName;
            }

            CancellationToken token = BeginOperation("Exporting...");
            var progress = new Progress<ReportProgress>(OnProgress);

            try
            {
                await _service.ExportToCsvAsync(report, path, progress, token);

                progressBar.Value = progressBar.Maximum;
                lblStatus.Text = "Exported to: " + path;
                MessageBox.Show("Report exported successfully." + Environment.NewLine + path,
                    "Export complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                progressBar.Value = 0;
                lblStatus.Text = "Export was cancelled. No file was saved.";
            }
            catch (IOException ex)
            {
                progressBar.Value = 0;
                lblStatus.Text = "Export failed (file problem).";
                MessageBox.Show("Cannot write the file. Is it open in Excel?" + Environment.NewLine + ex.Message,
                    "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (UnauthorizedAccessException ex)
            {
                progressBar.Value = 0;
                lblStatus.Text = "Export failed (access denied).";
                MessageBox.Show("You do not have permission to write there. Choose another folder." +
                                Environment.NewLine + ex.Message,
                    "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                progressBar.Value = 0;
                lblStatus.Text = "Export failed.";
                MessageBox.Show("Unexpected error while exporting:" + Environment.NewLine + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                EndOperation();
            }
        }

        // ---------------- Cancel / Close ----------------
        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (_isBusy && _cts != null && !_cts.IsCancellationRequested)
            {
                _cts.Cancel();                 // only asks the work to stop; the work stops at its next check
                lblStatus.Text = "Cancelling...";
                UpdateButtons();
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void ReportCenter_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_isBusy) return;   // nothing running -> close normally

            e.Cancel = true;        // never close while background work still touches this form

            if (_closeRequested) return;

            DialogResult answer = MessageBox.Show(
                "An operation is still running. Cancel it and close this window?",
                "Operation in progress", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (answer == DialogResult.Yes)
            {
                _closeRequested = true;                     // EndOperation() will call Close() when work has stopped
                if (_cts != null && !_cts.IsCancellationRequested)
                    _cts.Cancel();
                lblStatus.Text = "Cancelling, the window will close...";
                UpdateButtons();
            }
        }

        // ---------------- Show the finished report ----------------
        private void ShowReport(ClinicReport report)
        {
            DataTable table = new DataTable();
            table.Columns.Add("ID", typeof(int));
            table.Columns.Add("Patient", typeof(string));
            table.Columns.Add("Phone", typeof(string));
            table.Columns.Add("Age", typeof(int));
            table.Columns.Add("Appointments", typeof(int));
            table.Columns.Add("Scheduled", typeof(int));
            table.Columns.Add("Done", typeof(int));
            table.Columns.Add("Cancelled", typeof(int));
            table.Columns.Add("Billed (EGP)", typeof(decimal));
            table.Columns.Add("Paid (EGP)", typeof(decimal));
            table.Columns.Add("Unpaid (EGP)", typeof(decimal));

            foreach (PatientReportRow r in report.Rows)
            {
                table.Rows.Add(r.PatientId, r.Name, r.Phone, r.Age,
                    r.TotalAppointments, r.ScheduledAppointments, r.DoneAppointments, r.CancelledAppointments,
                    r.TotalBilled, r.TotalPaid, r.TotalUnpaid);
            }

            dgvReport.DataSource = table;
            dgvReport.Columns["Billed (EGP)"].DefaultCellStyle.Format = "N2";
            dgvReport.Columns["Paid (EGP)"].DefaultCellStyle.Format = "N2";
            dgvReport.Columns["Unpaid (EGP)"].DefaultCellStyle.Format = "N2";

            lblSummary.Text = string.Format("Patients: {0}   |   Appointments: {1}   |   Billed: {2:N2}   |   Paid: {3:N2}   |   Unpaid: {4:N2}",
                report.PatientCount, report.AppointmentCount,
                report.TotalBilled, report.TotalPaid, report.TotalUnpaid);
        }
    }
}
