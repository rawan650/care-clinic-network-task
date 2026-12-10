using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Exit button shared by all main forms (they have no title bar, so no X button).
    /// Exiting first stops the clinic server cleanly (if it is running), then closes the application.
    /// </summary>
    internal static class AppExit
    {
        private static bool _exiting;

        /// <summary>Adds an "Exit" item at the bottom of the left teal side panel.</summary>
        public static void AddExitLabel(Panel sidePanel, Form owner)
        {
            Label lblExit = new Label
            {
                Text = "Exit",
                AutoSize = true,
                Cursor = Cursors.Hand,
                BackColor = Color.Teal,
                ForeColor = Color.MistyRose,
                Font = new Font("Century Gothic", 12F, FontStyle.Bold),
                Location = new Point(13, sidePanel.Height - 50)
            };
            lblExit.MouseEnter += (s, e) => lblExit.ForeColor = Color.White;
            lblExit.MouseLeave += (s, e) => lblExit.ForeColor = Color.MistyRose;
            lblExit.Click += async (s, e) => await ExitAsync(owner);

            sidePanel.Controls.Add(lblExit);
            lblExit.BringToFront();
        }

        public static async Task ExitAsync(IWin32Window owner)
        {
            if (_exiting) return;

            if (MessageBox.Show(owner, "Are you sure you want to exit Care Clinic?", "Exit",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _exiting = true;
            try
            {
                // Close all network connections before the process ends.
                await ServerForm.StopServerIfRunningAsync();
            }
            finally
            {
                Application.Exit();
            }
        }
    }
}
