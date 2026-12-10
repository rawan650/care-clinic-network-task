using System;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class patients : Form
    {
        private readonly BindingSource bindingSource = new BindingSource();
        private int selectedPatientId = -1;   // Primary key of the selected row

        private TextBox txtSearch;
        private ComboBox cmbAgeFilter;

        public patients()
        {
            InitializeComponent();
            AddSearchAndFilterControls();
            SetupGrid();
            AppExit.AddExitLabel(panel1, this);
            UiTheme.Apply(this);
        }

        private void patients_Load(object sender, EventArgs e)
        {
            LoadPatients();
        }

        // ---------------- UI setup ----------------
        private void AddSearchAndFilterControls()
        {
            Font font = new Font("Century Gothic", 9.75F);

            Label lblSearch = new Label { Text = "Search :", AutoSize = true, Font = font, Location = new Point(620, 196) };
            txtSearch = new TextBox { Location = new Point(685, 195), Size = new Size(216, 20) };
            txtSearch.TextChanged += (s, e) => LoadPatients();

            Label lblFilter = new Label { Text = "Age group :", AutoSize = true, Font = font, Location = new Point(705, 248) };
            cmbAgeFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(705, 270),
                Size = new Size(196, 21)
            };
            cmbAgeFilter.Items.AddRange(new object[] { "All", "Children (< 18)", "Adults (18 - 59)", "Seniors (60+)" });
            cmbAgeFilter.SelectedIndex = 0;
            cmbAgeFilter.SelectedIndexChanged += (s, e) => LoadPatients();

            Controls.Add(lblSearch);
            Controls.Add(txtSearch);
            Controls.Add(lblFilter);
            Controls.Add(cmbAgeFilter);
        }

        private void SetupGrid()
        {
            dataGridView1.Columns.Clear();           // remove the designer columns, use DB columns
            dataGridView1.AutoGenerateColumns = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.ReadOnly = true;            // edits go through the DB, not the grid
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;
            dataGridView1.DataSource = bindingSource; // Data Binding: grid <- BindingSource <- DataTable
        }

        // ---------------- Read / Search / Filter ----------------
        private void LoadPatients()
        {
            if (txtSearch == null || cmbAgeFilter == null) return;

            string sql = @"SELECT PatientID AS ID, Name, Phone, Age, Notes
                           FROM Patients
                           WHERE (Name LIKE @Search OR Phone LIKE @Search)";

            switch (cmbAgeFilter.SelectedIndex)   // fixed SQL text, no user input here
            {
                case 1: sql += " AND Age < 18"; break;
                case 2: sql += " AND Age BETWEEN 18 AND 59"; break;
                case 3: sql += " AND Age >= 60"; break;
            }
            sql += " ORDER BY Name";

            try
            {
                bindingSource.DataSource = DbHelper.GetTable(sql,
                    DbHelper.Param("@Search", SqlDbType.NVarChar, "%" + txtSearch.Text.Trim() + "%", 110));
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
        }

        // ---------------- Validation ----------------
        private bool ValidateInputs(out string name, out string phone, out int age, out string notes)
        {
            name = maskedTextBox1.Text.Trim();
            phone = maskedTextBox2.Text.Trim();
            notes = maskedTextBox4.Text.Trim();
            age = 0;

            if (name == "")
                return InputHelper.Warn("Please enter the patient name.", maskedTextBox1);
            if (name.Length > 100)
                return InputHelper.Warn("Name is too long (max 100 characters).", maskedTextBox1);
            if (!Regex.IsMatch(phone, @"^\+?\d{8,14}$"))
                return InputHelper.Warn("Phone must contain 8 to 14 digits only.", maskedTextBox2);
            if (!int.TryParse(maskedTextBox3.Text.Trim(), out age))
                return InputHelper.Warn("Age must be a whole number.", maskedTextBox3);
            if (age < 0 || age > 120)
                return InputHelper.Warn("Age must be between 0 and 120.", maskedTextBox3);
            if (notes.Length > 250)
                return InputHelper.Warn("Notes are too long (max 250 characters).", maskedTextBox4);

            return true;
        }

        // ---------------- Create ----------------
        private void button2_Click(object sender, EventArgs e)
        {
            if (!ValidateInputs(out string name, out string phone, out int age, out string notes)) return;

            try
            {
                int rows = DbHelper.Execute(
                    @"INSERT INTO Patients (Name, Phone, Age, Notes)
                      VALUES (@Name, @Phone, @Age, @Notes)",
                    DbHelper.Param("@Name", SqlDbType.NVarChar, name, 100),
                    DbHelper.Param("@Phone", SqlDbType.VarChar, phone, 15),
                    DbHelper.Param("@Age", SqlDbType.Int, age),
                    DbHelper.Param("@Notes", SqlDbType.NVarChar, notes == "" ? null : notes, 250));

                MessageBox.Show(rows + " patient added.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadPatients();
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);   // e.g. duplicate phone -> error 2627
            }
        }

        // ---------------- Update ----------------
        private void button1_Click(object sender, EventArgs e)
        {
            if (selectedPatientId < 0)
            {
                MessageBox.Show("Please select a patient from the table first.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!ValidateInputs(out string name, out string phone, out int age, out string notes)) return;

            try
            {
                int rows = DbHelper.Execute(
                    @"UPDATE Patients
                      SET Name = @Name, Phone = @Phone, Age = @Age, Notes = @Notes
                      WHERE PatientID = @ID",
                    DbHelper.Param("@Name", SqlDbType.NVarChar, name, 100),
                    DbHelper.Param("@Phone", SqlDbType.VarChar, phone, 15),
                    DbHelper.Param("@Age", SqlDbType.Int, age),
                    DbHelper.Param("@Notes", SqlDbType.NVarChar, notes == "" ? null : notes, 250),
                    DbHelper.Param("@ID", SqlDbType.Int, selectedPatientId));

                if (rows == 0)
                    MessageBox.Show("Patient not found (maybe deleted).", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Patient updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearFields();
                LoadPatients();
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
        }

        // ---------------- Delete (TRANSACTION) ----------------
        // Deleting a patient must also delete his bills and appointments.
        // All 3 DELETE commands succeed together (Commit) or nothing changes (Rollback).
        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedPatientId < 0)
            {
                MessageBox.Show("Please select a patient to delete.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Delete this patient together with ALL his appointments and bills?",
                    "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            int bills = 0, appointments = 0, patientsDeleted = 0;
            try
            {
                using (SqlConnection con = DbHelper.GetConnection())
                {
                    con.Open();
                    SqlTransaction transaction = con.BeginTransaction();
                    try
                    {
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM Bills WHERE PatientID = @ID", con, transaction))
                        {
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = selectedPatientId;
                            bills = cmd.ExecuteNonQuery();
                        }
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM Appointments WHERE PatientID = @ID", con, transaction))
                        {
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = selectedPatientId;
                            appointments = cmd.ExecuteNonQuery();
                        }
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM Patients WHERE PatientID = @ID", con, transaction))
                        {
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = selectedPatientId;
                            patientsDeleted = cmd.ExecuteNonQuery();
                        }

                        if (patientsDeleted == 0)
                            throw new InvalidOperationException("The patient no longer exists.");

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();   // undo the bills/appointments deletes too
                        throw;
                    }
                    finally
                    {
                        transaction.Dispose();
                    }
                }

                MessageBox.Show(string.Format("Deleted 1 patient, {0} appointment(s) and {1} bill(s).", appointments, bills),
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message + " Nothing was deleted (transaction rolled back).", "Rolled back",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            ClearFields();
            LoadPatients();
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
            selectedPatientId = -1;
            dataGridView1.ClearSelection();
            maskedTextBox1.Focus();
        }

        // ---------------- Select record -> load into controls ----------------
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dataGridView1.Rows[e.RowIndex];
            selectedPatientId = Convert.ToInt32(row.Cells["ID"].Value);
            maskedTextBox1.Text = Convert.ToString(row.Cells["Name"].Value);
            maskedTextBox2.Text = Convert.ToString(row.Cells["Phone"].Value);
            maskedTextBox3.Text = Convert.ToString(row.Cells["Age"].Value);
            object notes = row.Cells["Notes"].Value;
            maskedTextBox4.Text = (notes == null || notes == DBNull.Value) ? "" : notes.ToString();  // NULL handling
        }

        // ---------------- Navigation ----------------
        private void label1_Click(object sender, EventArgs e)
        {
            new Dashboard().Show();
            this.Hide();
        }

        private void label4_Click(object sender, EventArgs e)
        {
            new Appointments().Show();
            this.Hide();
        }

        private void label5_Click(object sender, EventArgs e)
        {
            new Billing().Show();
            this.Hide();
        }

        // Designer-wired handlers (kept so the designer file compiles)
        private void panel1_Paint(object sender, PaintEventArgs e) { }
        private void label7_Click(object sender, EventArgs e) { }
        private void maskedTextBox1_MaskInputRejected(object sender, MaskInputRejectedEventArgs e) { }
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
    }
}
