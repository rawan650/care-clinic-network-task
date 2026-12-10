using System;
using System.Data;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class loginform : Form
    {
        public loginform()
        {
            InitializeComponent();
            AppExit.AddExitLabel(panel1, this);
            UiTheme.Apply(this);
        }

        // Fill the saved username when "Remember me" was checked last time
        private void Form1_Load(object sender, EventArgs e)
        {
            if (Properties.Settings.Default.RememberMe)
            {
                maskedTextBox1.Text = Properties.Settings.Default.SavedUser;
                checkBox1.Checked = true;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string user = maskedTextBox1.Text.Trim();
            string pass = maskedTextBox2.Text;
            string role = cmbRole.SelectedItem == null ? "" : cmbRole.SelectedItem.ToString();

            // ---- validation ----
            if (user == "") { InputHelper.Warn("Please enter the username.", maskedTextBox1); return; }
            if (pass == "") { InputHelper.Warn("Please enter the password.", maskedTextBox2); return; }
            if (role == "") { InputHelper.Warn("Please choose the role (Doctor or Receptionist).", cmbRole); return; }

            try
            {
                object result = DbHelper.Scalar(
                    @"SELECT COUNT(*) FROM Users
                      WHERE Username = @User AND Password = @Pass AND Role = @Role",
                    DbHelper.Param("@User", SqlDbType.NVarChar, user, 50),
                    DbHelper.Param("@Pass", SqlDbType.NVarChar, pass, 50),
                    DbHelper.Param("@Role", SqlDbType.NVarChar, role, 20));

                if (Convert.ToInt32(result) == 1)
                {
                    Properties.Settings.Default.SavedUser = checkBox1.Checked ? user : "";
                    Properties.Settings.Default.RememberMe = checkBox1.Checked;
                    Properties.Settings.Default.Save();

                    new Dashboard().Show();
                    this.Hide();
                }
                else
                {
                    MessageBox.Show("Wrong username, password or role.", "Login Failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    maskedTextBox2.Clear();
                    maskedTextBox2.Focus();
                }
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
        }

        // Designer-wired handlers (kept so the designer file compiles)
        private void label1_Click(object sender, EventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
        private void maskedTextBox1_MaskInputRejected(object sender, MaskInputRejectedEventArgs e) { }
    }
}
