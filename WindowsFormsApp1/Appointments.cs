using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class Appointments : Form
    {
        private static readonly string[] AllowedStatuses = { "Scheduled", "Done", "Cancelled" };

        private readonly BindingSource bindingSource = new BindingSource();
        private int selectedAppointmentId = -1;
        private ComboBox cmbStatusFilter;

        public Appointments()
        {
            InitializeComponent();
            AddFilterControl();
            SetupGrid();
            AppExit.AddExitLabel(panel1, this);
            UiTheme.Apply(this);
            this.Load += (s, e) => LoadAppointments();
        }

        // ---------------- UI setup ----------------
        private void AddFilterControl()
        {
            Label lblFilter = new Label
            {
                Text = "Status :",
                AutoSize = true,
                Font = new Font("Century Gothic", 9.75F),
                Location = new Point(795, 254)
            };
            cmbStatusFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(795, 275),
                Size = new Size(110, 21)
            };
            cmbStatusFilter.Items.AddRange(new object[] { "All", "Scheduled", "Done", "Cancelled" });
            cmbStatusFilter.SelectedIndex = 0;
            cmbStatusFilter.SelectedIndexChanged += (s, e) => LoadAppointments();

            Controls.Add(lblFilter);
            Controls.Add(cmbStatusFilter);
        }

        private void SetupGrid()
        {
            dataGridView1.Columns.Clear();
            dataGridView1.AutoGenerateColumns = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.ReadOnly = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.DataSource = bindingSource;
        }

        // ---------------- Read / Search / Filter ----------------
        private void LoadAppointments()
        {
            if (cmbStatusFilter == null) return;

            const string sql =
                @"SELECT a.AppointmentID AS ID,
                         p.Name AS Patient,
                         CONVERT(varchar(10), a.AppDate, 23) AS [Date],
                         CONVERT(varchar(5),  a.AppTime, 108) AS [Time],
                         a.ProcedureName AS [Procedure],
                         a.Status
                  FROM Appointments a
                  INNER JOIN Patients p ON p.PatientID = a.PatientID
                  WHERE (p.Name LIKE @Search OR a.ProcedureName LIKE @Search)
                    AND (@Status = 'All' OR a.Status = @Status)
                  ORDER BY a.AppDate DESC, a.AppTime";

            try
            {
                bindingSource.DataSource = DbHelper.GetTable(sql,
                    DbHelper.Param("@Search", SqlDbType.NVarChar, "%" + maskedTextBox6.Text.Trim() + "%", 110),
                    DbHelper.Param("@Status", SqlDbType.NVarChar, cmbStatusFilter.SelectedItem.ToString(), 20));
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
        }

        // Search box (wired in the designer)
        private void maskedTextBox6_TextChanged(object sender, EventArgs e)
        {
            LoadAppointments();
        }

        // ---------------- Validation ----------------
        private bool ValidateInputs(out int patientId, out DateTime appDate, out TimeSpan appTime,
                                    out string procedure, out string status)
        {
            patientId = 0;
            appDate = DateTime.MinValue;
            appTime = TimeSpan.Zero;
            procedure = maskedTextBox4.Text.Trim();
            status = null;

            string patientName = maskedTextBox1.Text.Trim();
            if (patientName == "")
                return InputHelper.Warn("Please enter the patient name.", maskedTextBox1);

            int? id = DbHelper.FindPatientId(patientName);   // may throw SqlException (caught by caller)
            if (id == null)
                return InputHelper.Warn("No patient with this name. Add the patient first from the Patients page.", maskedTextBox1);
            patientId = id.Value;

            if (!DateTime.TryParseExact(maskedTextBox2.Text.Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out appDate))
                return InputHelper.Warn("Date must be in the format YYYY-MM-DD (example: 2026-12-05).", maskedTextBox2);
            if (appDate < DateTime.Today.AddYears(-5) || appDate > DateTime.Today.AddYears(1))
                return InputHelper.Warn("Date must be within the last 5 years and the next year.", maskedTextBox2);

            string[] timeFormats = { "HH:mm", "H:mm", "HH-mm", "H-mm" };
            if (!DateTime.TryParseExact(maskedTextBox3.Text.Trim(), timeFormats,
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedTime))
                return InputHelper.Warn("Time must be in the format HH:MM (example: 14:30).", maskedTextBox3);
            appTime = parsedTime.TimeOfDay;
            if (appTime < new TimeSpan(8, 0, 0) || appTime > new TimeSpan(22, 0, 0))
                return InputHelper.Warn("The clinic works from 08:00 to 22:00.", maskedTextBox3);

            if (procedure == "")
                return InputHelper.Warn("Please enter the procedure.", maskedTextBox4);
            if (procedure.Length > 100)
                return InputHelper.Warn("Procedure is too long (max 100 characters).", maskedTextBox4);

            string statusText = maskedTextBox5.Text.Trim();
            if (statusText == "") statusText = "Scheduled";
            status = Array.Find(AllowedStatuses, s => s.Equals(statusText, StringComparison.OrdinalIgnoreCase));
            if (status == null)
                return InputHelper.Warn("Status must be Scheduled, Done or Cancelled.", maskedTextBox5);

            return true;
        }

        // ---------------- Create ----------------
        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ValidateInputs(out int patientId, out DateTime appDate, out TimeSpan appTime,
                                    out string procedure, out string status)) return;

                int rows = DbHelper.Execute(
                    @"INSERT INTO Appointments (PatientID, AppDate, AppTime, ProcedureName, Status)
                      VALUES (@PatientID, @AppDate, @AppTime, @Procedure, @Status)",
                    DbHelper.Param("@PatientID", SqlDbType.Int, patientId),
                    DbHelper.Param("@AppDate", SqlDbType.Date, appDate),
                    DbHelper.Param("@AppTime", SqlDbType.Time, appTime),
                    DbHelper.Param("@Procedure", SqlDbType.NVarChar, procedure, 100),
                    DbHelper.Param("@Status", SqlDbType.NVarChar, status, 20));

                MessageBox.Show(rows + " appointment added.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadAppointments();
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);   // e.g. same date & time already booked -> 2627
            }
        }

        // ---------------- Update ----------------
        private void button1_Click(object sender, EventArgs e)
        {
            if (selectedAppointmentId < 0)
            {
                MessageBox.Show("Please select an appointment from the table first.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (!ValidateInputs(out int patientId, out DateTime appDate, out TimeSpan appTime,
                                    out string procedure, out string status)) return;

                int rows = DbHelper.Execute(
                    @"UPDATE Appointments
                      SET PatientID = @PatientID, AppDate = @AppDate, AppTime = @AppTime,
                          ProcedureName = @Procedure, Status = @Status
                      WHERE AppointmentID = @ID",
                    DbHelper.Param("@PatientID", SqlDbType.Int, patientId),
                    DbHelper.Param("@AppDate", SqlDbType.Date, appDate),
                    DbHelper.Param("@AppTime", SqlDbType.Time, appTime),
                    DbHelper.Param("@Procedure", SqlDbType.NVarChar, procedure, 100),
                    DbHelper.Param("@Status", SqlDbType.NVarChar, status, 20),
                    DbHelper.Param("@ID", SqlDbType.Int, selectedAppointmentId));

                if (rows == 0)
                    MessageBox.Show("Appointment not found (maybe deleted).", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Appointment updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearFields();
                LoadAppointments();
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
        }

        // ---------------- Delete ----------------
        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedAppointmentId < 0)
            {
                MessageBox.Show("Please select an appointment to delete.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show("Delete the selected appointment?", "Confirm delete",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                int rows = DbHelper.Execute("DELETE FROM Appointments WHERE AppointmentID = @ID",
                    DbHelper.Param("@ID", SqlDbType.Int, selectedAppointmentId));

                MessageBox.Show(rows + " appointment deleted.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadAppointments();
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
        }

        // ---------------- Clear ----------------
        private void button4_Click(object sender, EventArgs e)
        {
            ClearFields();
        }

        private void ClearFields()
        {
            maskedTextBox1.Clear();
            maskedTextBox2.Clear();
            maskedTextBox3.Clear();
            maskedTextBox4.Clear();
            maskedTextBox5.Clear();
            selectedAppointmentId = -1;
            dataGridView1.ClearSelection();
            maskedTextBox1.Focus();
        }

        // ---------------- Select record -> load into controls ----------------
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dataGridView1.Rows[e.RowIndex];
            selectedAppointmentId = Convert.ToInt32(row.Cells["ID"].Value);
            maskedTextBox1.Text = Convert.ToString(row.Cells["Patient"].Value);
            maskedTextBox2.Text = Convert.ToString(row.Cells["Date"].Value);
            maskedTextBox3.Text = Convert.ToString(row.Cells["Time"].Value);
            maskedTextBox4.Text = Convert.ToString(row.Cells["Procedure"].Value);
            maskedTextBox5.Text = Convert.ToString(row.Cells["Status"].Value);
        }

        // ---------------- Navigation ----------------
        private void label1_Click(object sender, EventArgs e)
        {
            new Dashboard().Show();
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

        private void label7_Click(object sender, EventArgs e) { }
    }
}
