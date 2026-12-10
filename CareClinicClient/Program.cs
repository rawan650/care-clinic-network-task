using System;
using System.Windows.Forms;

namespace CareClinicClient
{
    internal static class Program
    {
        /// <summary>
        /// Care Clinic network client (reception desk / doctor's room).
        /// Run several copies to test the multi-client server.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ClientForm());
        }
    }
}
