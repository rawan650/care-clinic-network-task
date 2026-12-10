using System;
using System.Data;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Central place for the connection string and common ADO.NET helpers.
    /// </summary>
    internal static class DbHelper
    {
        // LocalDB (comes with Visual Studio). If you use SQL Server Express change
        // Data Source to .\SQLEXPRESS  (example: Data Source=.\SQLEXPRESS;...)
        public const string ConnectionString =
      @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CareClinicDB;" +
      @"Integrated Security=True;TrustServerCertificate=True";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        /// <summary>Creates a typed parameter. null becomes DBNull.Value.</summary>
        public static SqlParameter Param(string name, SqlDbType type, object value, int size = 0)
        {
            SqlParameter p = size > 0 ? new SqlParameter(name, type, size) : new SqlParameter(name, type);
            p.Value = value ?? DBNull.Value;
            return p;
        }

        /// <summary>Disconnected access: SqlDataAdapter.Fill() into a DataTable.</summary>
        public static DataTable GetTable(string sql, params SqlParameter[] parameters)
        {
            DataTable table = new DataTable();
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(table); // Fill opens and closes the connection by itself
                }
            }
            return table;
        }

        /// <summary>INSERT / UPDATE / DELETE. Returns the number of affected rows.</summary>
        public static int Execute(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Single value (COUNT, SUM, MAX...). May return null or DBNull.Value.</summary>
        public static object Scalar(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                con.Open();
                return cmd.ExecuteScalar();
            }
        }

        /// <summary>Returns the PatientID for an exact patient name, or null if not found.</summary>
        public static int? FindPatientId(string name)
        {
            object result = Scalar("SELECT TOP 1 PatientID FROM Patients WHERE Name = @Name ORDER BY PatientID",
                Param("@Name", SqlDbType.NVarChar, name, 100));
            if (result == null || result == DBNull.Value) return null;
            return Convert.ToInt32(result);
        }

        /// <summary>Shows a clear message for common SQL Server errors.</summary>
        public static void ShowError(SqlException ex)
        {
            string message;
            switch (ex.Number)
            {
                case 2627:
                case 2601:
                    message = "This record already exists (duplicate value).";
                    break;
                case 547:
                    message = "The operation breaks a database rule (invalid value or related records exist).";
                    break;
                case 515:
                    message = "A required field is missing.";
                    break;
                case 208:
                    message = "A database table is missing. Run Database\\CareClinicDB.sql first.";
                    break;
                case 4060:
                    message = "Cannot open database CareClinicDB. Run Database\\CareClinicDB.sql first.";
                    break;
                case 2628:
                case 8152:
                    message = "One of the values is too long.";
                    break;
                case -1:
                case 2:
                case 53:
                case 18456:
                    message = "Cannot connect to SQL Server. Check the connection string in DbHelper.cs.";
                    break;
                default:
                    message = "A database error occurred.";
                    break;
            }

            MessageBox.Show(message + Environment.NewLine + Environment.NewLine +
                            "Details: " + ex.Message + " (Error " + ex.Number + ")",
                            "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal static class InputHelper
    {
        /// <summary>Shows a validation warning, focuses the control and returns false.</summary>
        public static bool Warn(string message, Control focus)
        {
            MessageBox.Show(message, "Invalid input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            if (focus != null) focus.Focus();
            return false;
        }
    }
}
