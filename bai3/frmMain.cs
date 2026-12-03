using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Bai3_MdiSieuThi
{
    /// <summary>Form cha MDI</summary>
    public class frmMain : Form
    {
        private MenuStrip menuStrip;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblUser, lblSync, lblBusy;
        private ToolStripProgressBar prgBusy;

        private int _busyCount;          // đếm số tác vụ nặng đang chạy
        private bool _forceExit;         // true: đóng mà không hỏi lại (khi hủy đăng nhập lại)

        public frmMain(string userName)
        {
            Text = "Bài 3 - Hệ thống MDI quản lý siêu thị";
            IsMdiContainer = true;                       // BẮT BUỘC cho Form cha MDI
            WindowState = FormWindowState.Maximized;
            Font = new Font("Segoe UI", 10F);

            BuildMenu();
            BuildStatus();
            SetUser(userName);
        }

        // =====================================================
        // MENU & STATUS
        // =====================================================
        private void BuildMenu()
        {
            menuStrip = new MenuStrip();

            var mnuSystem = new ToolStripMenuItem("&Hệ thống");
            mnuSystem.DropDownItems.Add(new ToolStripMenuItem("Đăng xuất", null, (s, e) => DoLogout()));
            mnuSystem.DropDownItems.Add(new ToolStripSeparator());
            mnuSystem.DropDownItems.Add(new ToolStripMenuItem("Thoát", null, (s, e) => Close()));

            var mnuCatalog = new ToolStripMenuItem("&Danh mục");
            mnuCatalog.DropDownItems.Add(new ToolStripMenuItem("Quản lý Sản phẩm", null, (s, e) => OpenChild<frmProductCatalog>()));
            mnuCatalog.DropDownItems.Add(new ToolStripMenuItem("Quản lý Nhập xuất", null, (s, e) => OpenChild<frmStockMovement>()));

            var mnuReport = new ToolStripMenuItem("&Báo cáo");
            mnuReport.DropDownItems.Add(new ToolStripMenuItem("Thống kê Doanh thu", null, (s, e) => OpenChild<frmAsyncReport>()));

            var mnuWindow = new ToolStripMenuItem("&Cửa sổ");
            mnuWindow.DropDownItems.Add(new ToolStripMenuItem("Cascade", null, (s, e) => LayoutMdi(MdiLayout.Cascade)));
            mnuWindow.DropDownItems.Add(new ToolStripMenuItem("Tile Horizontal", null, (s, e) => LayoutMdi(MdiLayout.TileHorizontal)));
            mnuWindow.DropDownItems.Add(new ToolStripMenuItem("Tile Vertical", null, (s, e) => LayoutMdi(MdiLayout.TileVertical)));

            menuStrip.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuCatalog, mnuReport, mnuWindow });
            menuStrip.MdiWindowListItem = mnuWindow;     // hiện danh sách cửa sổ con đang mở
            MainMenuStrip = menuStrip;
            Controls.Add(menuStrip);
        }

        private void BuildStatus()
        {
            statusStrip = new StatusStrip();
            lblUser = new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Right };
            lblSync = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft, Text = "Đồng bộ: chưa chạy" };
            lblBusy = new ToolStripStatusLabel { Text = "Đang xử lý...", Visible = false };
            prgBusy = new ToolStripProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Width = 160,
                Visible = false
            };
            statusStrip.Items.AddRange(new ToolStripItem[] { lblUser, lblSync, lblBusy, prgBusy });
            Controls.Add(statusStrip);
        }

        private void SetUser(string name) => lblUser.Text = "Người dùng: " + name;

        // =====================================================
        // SCENARIO A: điều hướng MDI - mở hoặc Activate form con
        // =====================================================
        private void OpenChild<T>() where T : Form, new()
        {
            T existing = MdiChildren.OfType<T>().FirstOrDefault();
            if (existing != null)
            {
                if (existing.WindowState == FormWindowState.Minimized)
                    existing.WindowState = FormWindowState.Normal;
                existing.Activate();                      // đã mở -> đưa lên trước
                return;
            }

            var child = new T();                          // chưa mở -> tạo mới
            child.MdiParent = this;
            child.Show();
        }

        // =====================================================
        // API cho Form con (ProgressBar dùng chung, nhãn đồng bộ)
        // =====================================================
        public void BeginBusy(string text = "Đang xử lý...")
        {
            if (IsDisposed) return;
            _busyCount++;
            lblBusy.Text = text;
            lblBusy.Visible = true;
            prgBusy.Visible = true;
        }

        public void EndBusy()
        {
            if (IsDisposed) return;
            if (_busyCount > 0) _busyCount--;
            if (_busyCount == 0)
            {
                prgBusy.Visible = false;
                lblBusy.Visible = false;
            }
        }

        /// <summary>An toàn khi gọi từ thread khác</summary>
        public void SetSyncInfo(string text)
        {
            if (IsDisposed) return;
            if (statusStrip.InvokeRequired)
                statusStrip.Invoke(new Action(() => lblSync.Text = text));
            else
                lblSync.Text = text;
        }

        // =====================================================
        // ĐĂNG XUẤT / THOÁT
        // =====================================================
        private void DoLogout()
        {
            if (MessageBox.Show("Bạn có chắc muốn đăng xuất?", "Đăng xuất",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            foreach (Form child in MdiChildren) child.Close();
            Hide();

            using (var login = new frmLogin())
            {
                if (login.ShowDialog() == DialogResult.OK)
                {
                    SetUser(login.UserName);
                    Show();
                }
                else
                {
                    _forceExit = true;
                    Close();
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_forceExit && e.CloseReason != CloseReason.WindowsShutDown)
            {
                if (MessageBox.Show("Bạn có chắc chắn muốn thoát chương trình?", "Xác nhận thoát",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
                    e.Cancel = true;
            }
            base.OnFormClosing(e);
        }
    }
}
