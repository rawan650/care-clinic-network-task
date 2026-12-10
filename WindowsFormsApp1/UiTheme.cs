using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>
    /// One modern look for the whole application.
    /// Called once at the end of every form constructor: UiTheme.Apply(this);
    /// It only changes colours, fonts, borders and hover effects - it does not move,
    /// rename or remove any control, and it does not change any behaviour.
    /// It also lets the user drag the borderless windows by the side panel / background.
    /// </summary>
    internal static class UiTheme
    {
        public static readonly Color Primary = Color.FromArgb(0, 128, 128);      // Teal (same as the side panel)
        public static readonly Color PrimaryDark = Color.FromArgb(0, 96, 100);
        public static readonly Color PrimaryLight = Color.FromArgb(204, 236, 236);
        public static readonly Color Surface = Color.White;
        public static readonly Color RowAlt = Color.FromArgb(244, 250, 250);
        public static readonly Color GridLine = Color.FromArgb(222, 232, 232);
        public static readonly Color Outline = Color.FromArgb(178, 210, 210);
        public static readonly Color TextDark = Color.FromArgb(33, 37, 41);

        private const string FontName = "Century Gothic";
        private static readonly string[] NavItems = { "Dashboard", "Patients", "Appointments", "Billing" };

        public static void Apply(Form form)
        {
            form.BackColor = Surface;

            if (form.FormBorderStyle == FormBorderStyle.None)
            {
                // Thin teal frame around borderless windows.
                form.Paint += (s, e) =>
                {
                    using (Pen pen = new Pen(Primary))
                        e.Graphics.DrawRectangle(pen, 0, 0, form.ClientSize.Width - 1, form.ClientSize.Height - 1);
                };
                EnableDrag(form, form);
            }

            StyleChildren(form, form);
        }

        private static void StyleChildren(Control parent, Form form)
        {
            Control[] children = new Control[parent.Controls.Count];
            parent.Controls.CopyTo(children, 0);      // copy: we may add controls while styling

            foreach (Control c in children)
            {
                if (c is Panel && Same(c.BackColor, Color.Teal))
                    StyleSidePanel((Panel)c, form);
                else if (c is Button)
                    StyleButton((Button)c);
                else if (c is DataGridView)
                    StyleGrid((DataGridView)c);
                else if (c is TextBoxBase)
                    StyleTextBox((TextBoxBase)c);
                else if (c is ComboBox)
                    ((ComboBox)c).FlatStyle = FlatStyle.Flat;
                else if (c is ListBox)
                    StyleListBox((ListBox)c);
                else if (c is Label && Same(c.BackColor, SystemColors.Control))
                    c.BackColor = Color.Transparent;          // no grey boxes on the white background

                if (!(c is DataGridView) && c.HasChildren)
                    StyleChildren(c, form);
            }
        }

        // ---------------- Side menu ----------------
        private static void StyleSidePanel(Panel panel, Form form)
        {
            if (form.FormBorderStyle == FormBorderStyle.None)
                EnableDrag(panel, form);

            Control[] items = new Control[panel.Controls.Count];
            panel.Controls.CopyTo(items, 0);          // copy: the accent bar is added inside the loop

            foreach (Control c in items)
            {
                Label label = c as Label;
                if (label == null)
                {
                    if (c is PictureBox && form.FormBorderStyle == FormBorderStyle.None) EnableDrag(c, form);
                    continue;
                }

                if (Array.IndexOf(NavItems, label.Text) < 0)
                {
                    // Title / logo text: drag the window from here as well (the Exit item has its own style).
                    if (label.Text != "Exit" && form.FormBorderStyle == FormBorderStyle.None) EnableDrag(label, form);
                    continue;
                }

                bool isCurrentPage = Same(label.ForeColor, Color.PaleTurquoise);
                label.Cursor = Cursors.Hand;

                if (isCurrentPage)
                {
                    // White accent bar next to the page we are on.
                    Panel accent = new Panel
                    {
                        BackColor = Color.White,
                        Size = new Size(4, label.Height),
                        Location = new Point(2, label.Top)
                    };
                    panel.Controls.Add(accent);
                    label.ForeColor = Color.White;
                }
                else
                {
                    Color normal = label.ForeColor;
                    Font normalFont = label.Font;
                    Font hoverFont = new Font(label.Font, label.Font.Style | FontStyle.Underline);
                    label.MouseEnter += (s, e) => { label.ForeColor = Color.White; label.Font = hoverFont; };
                    label.MouseLeave += (s, e) => { label.ForeColor = normal; label.Font = normalFont; };
                }
            }
        }

        // ---------------- Buttons ----------------
        private static void StyleButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;

            if (b.Font.Name != FontName)
                b.Font = new Font(FontName, b.Font.Size, FontStyle.Bold);

            if (b.Text == "")
            {
                // Dashboard statistic cards (empty buttons behind the number labels).
                b.BackColor = Surface;
                b.FlatAppearance.BorderColor = GridLine;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.MouseOverBackColor = Surface;
                b.FlatAppearance.MouseDownBackColor = Surface;
                return;
            }

            b.Cursor = Cursors.Hand;

            if (Same(b.BackColor, Color.Teal))
            {
                // Main action (Add, Login, Start...): filled teal.
                b.BackColor = Primary;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = PrimaryDark;
                b.FlatAppearance.MouseDownBackColor = PrimaryDark;
            }
            else
            {
                // Secondary action: white with a coloured outline (keeps the original meaning, e.g. red Delete).
                bool plainText = Same(b.ForeColor, SystemColors.ControlText) || Same(b.ForeColor, Color.Black);
                if (plainText) b.ForeColor = PrimaryDark;

                b.BackColor = Surface;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = plainText ? Outline : b.ForeColor;
                b.FlatAppearance.MouseOverBackColor = RowAlt;
                b.FlatAppearance.MouseDownBackColor = PrimaryLight;
            }
        }

        // ---------------- Tables ----------------
        private static void StyleGrid(DataGridView g)
        {
            g.BorderStyle = BorderStyle.None;
            g.BackgroundColor = Surface;
            g.GridColor = GridLine;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.RowHeadersVisible = false;
            g.EnableHeadersVisualStyles = false;

            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 34;
            g.ColumnHeadersDefaultCellStyle.BackColor = Primary;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Primary;
            g.ColumnHeadersDefaultCellStyle.Font = new Font(FontName, 9F, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 0, 0);

            g.DefaultCellStyle.Font = new Font(FontName, 9F);
            g.DefaultCellStyle.ForeColor = TextDark;
            g.DefaultCellStyle.BackColor = Surface;
            g.DefaultCellStyle.SelectionBackColor = PrimaryLight;
            g.DefaultCellStyle.SelectionForeColor = TextDark;
            g.DefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = RowAlt;
            g.RowTemplate.Height = 28;

            if (g.AutoSizeColumnsMode == DataGridViewAutoSizeColumnsMode.None)
                g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        // ---------------- Inputs ----------------
        private static void StyleTextBox(TextBoxBase t)
        {
            t.BorderStyle = BorderStyle.FixedSingle;
            t.Font = new Font(FontName, 9F);
            t.ForeColor = TextDark;
        }

        private static void StyleListBox(ListBox l)
        {
            l.BorderStyle = BorderStyle.FixedSingle;
            l.Font = new Font(FontName, 8.5F);
            l.ForeColor = TextDark;
        }

        // Color.Teal == Color.FromArgb(0,128,128) is false in .NET (named vs. unnamed colour), so compare the ARGB value.
        private static bool Same(Color a, Color b)
        {
            return a.ToArgb() == b.ToArgb();
        }

        // ---------------- Drag a borderless window ----------------
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        private static void EnableDrag(Control handle, Form form)
        {
            handle.MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                ReleaseCapture();
                SendMessage(form.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
            };
        }
    }
}
