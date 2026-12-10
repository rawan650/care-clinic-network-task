using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class charts : Form
    {
        private readonly string[] labels = { "Patients", "Appointments", "Bills", "Unpaid Bills" };
        private int[] values = new int[4];   // filled from the database (UI thread only)
        private bool loading = true;

        public charts()
        {
            InitializeComponent();

            // The form has no border, so allow closing it with a click or Esc.
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            panelChart.Click += (s, e) => Close();

            // Load the numbers after the window is shown, on a worker thread.
            Shown += async (s, e) => await LoadChartDataAsync();
            UiTheme.Apply(this);
        }

        private async Task LoadChartDataAsync()
        {
            try
            {
                int[] result = await Task.Run(() => QueryChartData());   // database work off the UI thread
                values = result;                                         // back on the UI thread
            }
            catch (SqlException ex)
            {
                DbHelper.ShowError(ex);
            }
            finally
            {
                loading = false;
                if (!IsDisposed) panelChart.Invalidate();                // repaint with the real values
            }
        }

        private static int[] QueryChartData()
        {
            const string sql =
                @"SELECT (SELECT COUNT(*) FROM Patients),
                         (SELECT COUNT(*) FROM Appointments),
                         (SELECT COUNT(*) FROM Bills),
                         (SELECT COUNT(*) FROM Bills WHERE IsPaid = 0)";

            int[] result = new int[4];
            using (SqlConnection con = DbHelper.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        for (int i = 0; i < result.Length; i++)
                            result[i] = reader.GetInt32(i);
                    }
                }
            }
            return result;
        }

        private void panelChart_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Brush[] colors = { Brushes.SteelBlue, Brushes.SeaGreen, Brushes.Orange, Brushes.IndianRed };

            int left = 50, bottom = panelChart.Height - 40, top = 40;
            int chartHeight = bottom - top;
            int barWidth = 60, gap = 65;

            // scale the chart to the biggest value (rounded up to a multiple of 5)
            int maxValue = Math.Max(1, values.Max());
            maxValue = ((maxValue + 4) / 5) * 5;

            using (Font titleFont = new Font("Century Gothic", 12, FontStyle.Bold))
            using (Font textFont = new Font("Century Gothic", 9))
            using (Font hintFont = new Font("Century Gothic", 7))
            using (Pen axisPen = new Pen(Color.Black, 2))
            {
                g.DrawString("Clinic Statistics (live from database)", titleFont, Brushes.Black, 120, 8);

                if (loading)
                {
                    g.DrawString("Loading data...", textFont, Brushes.Gray, left + 200, top + chartHeight / 2);
                    return;
                }

                g.DrawLine(axisPen, left, top, left, bottom);
                g.DrawLine(axisPen, left, bottom, panelChart.Width - 20, bottom);
                g.DrawString(maxValue.ToString(), textFont, Brushes.Gray, 10, top - 6);
                g.DrawString("0", textFont, Brushes.Gray, 30, bottom - 8);

                for (int i = 0; i < values.Length; i++)
                {
                    int barHeight = values[i] * chartHeight / maxValue;
                    int x = left + gap + i * (barWidth + gap);
                    int y = bottom - barHeight;

                    g.FillRectangle(colors[i], x, y, barWidth, barHeight);
                    g.DrawRectangle(Pens.Black, x, y, barWidth, barHeight);

                    g.DrawString(values[i].ToString(), textFont, Brushes.Black, x + 22, y - 18);
                    g.DrawString(labels[i], textFont, Brushes.Black, x - 8, bottom + 6);
                }

                g.DrawString("Click or press Esc to close", hintFont, Brushes.Gray,
                             panelChart.Width - 140, panelChart.Height - 14);
            }
        }
    }
}
