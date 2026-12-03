using System;
using System.Windows.Forms;

namespace Bai1_QuanLyThietBi
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new frmDeviceManager());
        }
    }
}
