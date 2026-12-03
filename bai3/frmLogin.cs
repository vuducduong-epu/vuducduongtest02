using System;
using System.Drawing;
using System.Windows.Forms;

namespace Bai3_MdiSieuThi
{
    /// <summary>Đăng nhập đơn giản. Tài khoản demo: admin / 123</summary>
    public class frmLogin : Form
    {
        private TextBox txtUser, txtPass;
        private Button btnLogin, btnCancel;
        public string UserName { get; private set; } = "";

        public frmLogin()
        {
            Text = "Đăng nhập hệ thống";
            ClientSize = new Size(360, 190);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            txtUser = new TextBox { Location = new Point(120, 25), Width = 210, Text = "admin" };
            txtPass = new TextBox { Location = new Point(120, 65), Width = 210, UseSystemPasswordChar = true };
            btnLogin = new Button { Text = "Đăng nhập", Location = new Point(120, 115), Size = new Size(100, 34) };
            btnCancel = new Button { Text = "Thoát", Location = new Point(230, 115), Size = new Size(100, 34), DialogResult = DialogResult.Cancel };

            Controls.AddRange(new Control[]
            {
                new Label { Text = "Tài khoản:", Location = new Point(20, 28), AutoSize = true }, txtUser,
                new Label { Text = "Mật khẩu:", Location = new Point(20, 68), AutoSize = true }, txtPass,
                btnLogin, btnCancel,
                new Label { Text = "Demo: admin / 123", Location = new Point(120, 155), AutoSize = true, ForeColor = Color.Gray }
            });
            AcceptButton = btnLogin;
            CancelButton = btnCancel;
            btnLogin.Click += btnLogin_Click;
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (txtUser.Text.Trim() == "admin" && txtPass.Text == "123")
            {
                UserName = txtUser.Text.Trim();
                DialogResult = DialogResult.OK;
            }
            else
            {
                MessageBox.Show("Sai tài khoản hoặc mật khẩu.", "Đăng nhập thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPass.Clear();
                txtPass.Focus();
            }
        }
    }
}
