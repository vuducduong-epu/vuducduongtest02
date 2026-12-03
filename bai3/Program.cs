using System;
using System.Windows.Forms;

namespace Bai3_MdiSieuThi
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string user;
            using (var login = new frmLogin())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
                user = login.UserName;
            }
            Application.Run(new frmMain(user));
        }
    }
}
