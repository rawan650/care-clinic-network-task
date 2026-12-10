using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    // Fields on this form:
    //   maskedTextBox2 = Patient, maskedTextBox3 = Procedure,
    //   maskedTextBox1 = Amount (EGP), maskedTextBox5 = Paid (Yes/No), maskedTextBox6 = Search
    public partial class Billing : Form
    {
        private readonly BindingSource bindingSource = new BindingSource();
        private int selectedBillId = -1;
        private ComboBox cmbPaidFilter;

        public Billing()
        {
            InitializeComponent();
            AddFilterControl();
            SetupGrid();
            AppExit.AddExitLabel(panel1, this);

            // The designer does not wire these two events, so we wire them here.
            maskedTextBox6.TextChanged += (s, e) => LoadBills();
            dataGridView1.CellClick += dataGridView1_CellClick;
            UiTheme.Apply(this);
        }

        private void Billing_Load(object sender, EventArgs e)
        {
            LoadBills();
        }

        // ---------------- UI setup ----------------
        private void AddFilterControl()
        {
            Label lblFilter = new Label
            {
                Text = "Show :",
                AutoSize = true,
                Font = new Font("Century Gothic", 9.75F),
                Location = new Point(715, 250)
            };
            cmbPaidFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(715, 271),
                Size = new Size(150, 21)
            };
            cmbPaidFilter.Items.AddRange(new object[] { "All bills", "Paid only", "Unpaid only" });
            cmbPaidFilter.SelectedIndex = 0;
            cmbPaidFilter.SelectedIndexChanged += (s, e) => LoadBills();

            Controls.Add(lblFilter);
            Controls.Add(cmbPaidFilter);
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
        private void LoadBills()
        {
            if (cmbPaidFilter == null) return;

            int paidFilter = cmbPaidFilter.SelectedIndex == 1 ? 1 : cmbPaidFilter.SelectedIndex == 2 ? 0 : -1;

            const string sql =
                @"SELECT b.BillID AS ID,
                         p.Name AS Patient,
                         b.ProcedureName AS [Procedure],
                         b.Amount AS [Amount (EGP)],
                         CASE WHEN b.IsPaid = 1 THEN 'Yes' ELSE 'No' END AS Paid,
                         CONVERT(varchar(10), b.BillDate, 23) AS [Date]
                  FROM Bills b
                  INNER JOIN Patients p ON p.PatientID = b.PatientID
                  WHERE (p.Name LIKE @Search OR b.ProcedureName LIKE @Search)
                    AND (@Paid = -1 OR b.IsPaid = @Paid)
                  ORDER BY b.BillDate DESC, b.BillID DESC";

            try
            {
                bindingSource.DataSource = DbHelper.GetTable(sql,
                    DbHelper.Param("@Search", SqlDbType.NVarChar, "%" + maskedTextBox6.Text.Trim() + "%", 110),
                    DbHelper.Param("@Paid", SqlDbType.Int, paidFilter));
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
        }

        // ---------------- Validation ----------------
        private bool ValidateInputs(out int patientId, out string procedure, out decimal amount, out bool isPaid)
        {
            patientId = 0;
            procedure = maskedTextBox3.Text.Trim();
            amount = 0;
            isPaid = false;

            string patientName = maskedTextBox2.Text.Trim();
            if (patientName == "")
                return InputHelper.Warn("Please enter the patient name.", maskedTextBox2);

            int? id = DbHelper.FindPatientId(patientName);
            if (id == null)
                return InputHelper.Warn("No patient with this name. Add the patient first from the Patients page.", maskedTextBox2);
            patientId = id.Value;

            if (procedure == "")
                return InputHelper.Warn("Please enter the procedure.", maskedTextBox3);
            if (procedure.Length > 100)
                return InputHelper.Warn("Procedure is too long (max 100 characters).", maskedTextBox3);

            if (!decimal.TryParse(maskedTextBox1.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
                return InputHelper.Warn("Amount must be a number (example: 450 or 450.50).", maskedTextBox1);
            if (amount <= 0 || amount > 1000000)
                return InputHelper.Warn("Amount must be greater than 0 and at most 1,000,000.", maskedTextBox1);

            string paid = maskedTextBox5.Text.Trim().ToLowerInvariant();
            if (paid == "yes" || paid == "y" || paid == "paid" || paid == "1" || paid == "true")
                isPaid = true;
            else if (paid == "" || paid == "no" || paid == "n" || paid == "unpaid" || paid == "0" || paid == "false")
                isPaid = false;
            else
                return InputHelper.Warn("Paid must be Yes or No.", maskedTextBox5);

            return true;
        }

        // ---------------- Create (TRANSACTION) ----------------
        // Adding a bill = 2 related commands that must succeed together:
        //   1) INSERT the bill
        //   2) mark the patient's scheduled appointment for this procedure as 'Done'
        // If there is no scheduled appointment to close, step 2 affects 0 rows,
        // so we Rollback and the bill from step 1 is removed as well.
        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                if (!ValidateInputs(out int patientId, out string procedure, out decimal amount, out bool isPaid)) return;

                using (SqlConnection con = DbHelper.GetConnection())
                {
                    con.Open();
                    SqlTransaction transaction = con.BeginTransaction();
                    try
                    {
                        using (SqlCommand insert = new SqlCommand(
                            @"INSERT INTO Bills (PatientID, ProcedureName, Amount, IsPaid)
                              VALUES (@PatientID, @Procedure, @Amount, @IsPaid)", con, transaction))
                        {
                            insert.Parameters.Add("@PatientID", SqlDbType.Int).Value = patientId;
                            insert.Parameters.Add("@Procedure", SqlDbType.NVarChar, 100).Value = procedure;
                            SqlParameter amountParam = insert.Parameters.Add("@Amount", SqlDbType.Decimal);
                            amountParam.Precision = 10;
                            amountParam.Scale = 2;
                            amountParam.Value = amount;
                            insert.Parameters.Add("@IsPaid", SqlDbType.Bit).Value = isPaid;
                            insert.ExecuteNonQuery();
                        }

                        int updated;
                        using (SqlCommand update = new SqlCommand(
                            @"UPDATE TOP (1) Appointments
                              SET Status = 'Done'
                              WHERE PatientID = @PatientID
                                AND ProcedureName = @Procedure
                                AND Status = 'Scheduled'", con, transaction))
                        {
                            update.Parameters.Add("@PatientID", SqlDbType.Int).Value = patientId;
                            update.Parameters.Add("@Procedure", SqlDbType.NVarChar, 100).Value = procedure;
                            updated = update.ExecuteNonQuery();
                        }

                        if (updated == 0)
                            throw new InvalidOperationException(
                                "This patient has no 'Scheduled' appointment for \"" + procedure + "\".");

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                    finally
                    {
                        transaction.Dispose();
                    }
                }

                MessageBox.Show("Bill added and the appointment was marked as Done.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadBills();
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine +
                                "Transaction rolled back - the bill was NOT saved.", "Rolled back",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------------- Update ----------------
        private void button1_Click(object sender, EventArgs e)
        {
            if (selectedBillId < 0)
            {
                MessageBox.Show("Please select a bill from the table first.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (!ValidateInputs(out int patientId, out string procedure, out decimal amount, out bool isPaid)) return;

                int rows = DbHelper.Execute(
                    @"UPDATE Bills
                      SET PatientID = @PatientID, ProcedureName = @Procedure, Amount = @Amount, IsPaid = @IsPaid
                      WHERE BillID = @ID",
                    DbHelper.Param("@PatientID", SqlDbType.Int, patientId),
                    DbHelper.Param("@Procedure", SqlDbType.NVarChar, procedure, 100),
                    DbHelper.Param("@Amount", SqlDbType.Decimal, amount),
                    DbHelper.Param("@IsPaid", SqlDbType.Bit, isPaid),
                    DbHelper.Param("@ID", SqlDbType.Int, selectedBillId));

                if (rows == 0)
                    MessageBox.Show("Bill not found (maybe deleted).", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Bill updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearFields();
                LoadBills();
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
        }

        // ---------------- Delete ----------------
        private void button3_Click(object sender, EventArgs e)
        {
            if (selectedBillId < 0)
            {
                MessageBox.Show("Please select a bill to delete.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show("Delete the selected bill?", "Confirm delete",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                int rows = DbHelper.Execute("DELETE FROM Bills WHERE BillID = @ID",
                    DbHelper.Param("@ID", SqlDbType.Int, selectedBillId));

                MessageBox.Show(rows + " bill deleted.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearFields();
                LoadBills();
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
            maskedTextBox5.Clear();
            selectedBillId = -1;
            dataGridView1.ClearSelection();
            maskedTextBox2.Focus();
        }

        // ---------------- Select record -> load into controls ----------------
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dataGridView1.Rows[e.RowIndex];
            selectedBillId = Convert.ToInt32(row.Cells["ID"].Value);
            maskedTextBox2.Text = Convert.ToString(row.Cells["Patient"].Value);
            maskedTextBox3.Text = Convert.ToString(row.Cells["Procedure"].Value);
            maskedTextBox1.Text = Convert.ToDecimal(row.Cells["Amount (EGP)"].Value).ToString("0.##", CultureInfo.InvariantCulture);
            maskedTextBox5.Text = Convert.ToString(row.Cells["Paid"].Value);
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

        private void label4_Click(object sender, EventArgs e)
        {
            new Appointments().Show();
            this.Hide();
        }

        // Designer-wired handlers (kept so the designer file compiles)
        private void label8_Click(object sender, EventArgs e) { }
        private void label9_Click(object sender, EventArgs e) { }
        private void maskedTextBox2_MaskInputRejected(object sender, MaskInputRejectedEventArgs e) { }
        private void maskedTextBox6_MaskInputRejected(object sender, MaskInputRejectedEventArgs e) { }
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
    }
}
