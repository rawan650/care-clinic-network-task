using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class Dashboard : Form
    {
        public Dashboard()
        {
            InitializeComponent();
            AddReportCenterButton();
            AddServerButton();
            AppExit.AddExitLabel(panel1, this);
            UiTheme.Apply(this);
        }

        private void AddReportCenterButton()
        {
            Button btnReportCenter = new Button
            {
                Text = "Report Center",
                Size = new Size(150, Statistics.Height),
                Location = new Point(Statistics.Right + 10, Statistics.Top),
                UseVisualStyleBackColor = true
            };

            btnReportCenter.Click += (sender, e) =>
            {
                using (ReportCenter form = new ReportCenter())
                {
                    form.ShowDialog(this);
                }
            };

            Controls.Add(btnReportCenter);
        }

        // Opens the TCP server window (network module).
        private void AddServerButton()
        {
            Button btnServer = new Button
            {
                Text = "Clinic Server (Network)",
                Size = new Size(170, Statistics.Height),
                Location = new Point(Statistics.Right + 170, Statistics.Top),
                UseVisualStyleBackColor = true
            };
            btnServer.Click += (sender, e) => ServerForm.ShowServer();
            Controls.Add(btnServer);
        }

        // ---------------- Load (asynchronous) ----------------
        // The two database reads run on worker threads at the same time (Task.Run + Task.WhenAll),
        // so the window appears immediately and stays responsive while the data loads.
        private async void Dashboard_Load(object sender, EventArgs e)
        {
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            await LoadDashboardAsync();
        }

        private async Task LoadDashboardAsync()
        {
            label7.Text = "...";
            label10.Text = "...";
            label12.Text = "...";
            label14.Text = "...";
            dataGridView1.Rows.Clear();

            try
            {
                Task<DashboardStats> statsTask = Task.Run(() => QueryStatistics());
                Task<List<object[]>> scheduleTask = Task.Run(() => QueryTodaySchedule());

                await Task.WhenAll(statsTask, scheduleTask);

                // Back on the UI thread here -> safe to update the controls.
                DashboardStats stats = statsTask.Result;   // already completed, .Result does not block
                label7.Text = stats.Patients.ToString();
                label10.Text = stats.TodayAppointments.ToString();
                label12.Text = stats.Revenue.ToString("N0");
                label14.Text = stats.Unpaid.ToString("N0");

                foreach (object[] row in scheduleTask.Result)
                    dataGridView1.Rows.Add(row);
            }
            catch (SqlException ex)
            {
                label7.Text = label10.Text = label12.Text = label14.Text = "-";
                DbHelper.ShowError(ex);
            }
        }

        // ---------------- ExecuteScalar: single values (worker thread, no UI code) ----------------
        private sealed class DashboardStats
        {
            public int Patients;
            public int TodayAppointments;
            public decimal Revenue;
            public decimal Unpaid;
        }

        private static DashboardStats QueryStatistics()
        {
            DashboardStats s = new DashboardStats();
            s.Patients = Convert.ToInt32(DbHelper.Scalar("SELECT COUNT(*) FROM Patients"));
            s.TodayAppointments = Convert.ToInt32(DbHelper.Scalar(
                "SELECT COUNT(*) FROM Appointments WHERE AppDate = @Today AND Status <> 'Cancelled'",
                DbHelper.Param("@Today", SqlDbType.Date, DateTime.Today)));

            // SUM returns NULL when there are no rows -> handled by ToMoney()
            s.Revenue = ToMoney(DbHelper.Scalar("SELECT SUM(Amount) FROM Bills WHERE IsPaid = 1"));
            s.Unpaid = ToMoney(DbHelper.Scalar("SELECT SUM(Amount) FROM Bills WHERE IsPaid = 0"));
            return s;
        }

        private static decimal ToMoney(object value)
        {
            return (value == null || value == DBNull.Value) ? 0m : Convert.ToDecimal(value);
        }

        // ---------------- SqlDataReader: connected access (worker thread, no UI code) ----------------
        private static List<object[]> QueryTodaySchedule()
        {
            List<object[]> rows = new List<object[]>();

            const string sql =
                @"SELECT a.AppDate, a.AppTime, p.Name, a.ProcedureName, a.Status
                  FROM Appointments a
                  INNER JOIN Patients p ON p.PatientID = a.PatientID
                  WHERE a.AppDate = @Today
                  ORDER BY a.AppTime";

            using (SqlConnection con = DbHelper.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@Today", SqlDbType.Date).Value = DateTime.Today;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        DateTime day = reader.GetDateTime(0);
                        TimeSpan time = reader.GetTimeSpan(1);
                        string patient = reader.GetString(2);
                        string procedure = reader.GetString(3);
                        string status = reader.IsDBNull(4) ? "" : reader.GetString(4);

                        rows.Add(new object[] { day.ToString("yyyy-MM-dd"), time.ToString(@"hh\:mm"), patient, procedure, status });
                    }
                }
            }
            return rows;
        }

        // Statistics button -> chart from database data
        private void button5_Click(object sender, EventArgs e)
        {
            new charts().Show();
        }

        // ---------------- Navigation ----------------
        private void label4_Click(object sender, EventArgs e)
        {
            new Appointments().Show();
            this.Hide();
        }

        private void label2_Click(object sender, EventArgs e)
        {
            new patients().Show();
            this.Hide();
        }

        private void label5_Click(object sender, EventArgs e)
        {
            new Billing().Show();
            this.Hide();
        }

        // Designer-wired handlers (kept so the designer file compiles)
        private void label1_Click(object sender, EventArgs e) { }
        private void button1_Click(object sender, EventArgs e) { }
        private void button2_Click(object sender, EventArgs e) { }
        private void button3_Click(object sender, EventArgs e) { }
        private void button4_Click(object sender, EventArgs e) { }
        private void label10_Click(object sender, EventArgs e) { }
        private void label14_Click(object sender, EventArgs e) { }
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
        private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e) { }
    }
}
