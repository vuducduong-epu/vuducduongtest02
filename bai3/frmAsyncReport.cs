using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bai3_MdiSieuThi
{
    public class RevenueRow
    {
        public string Month { get; set; }
        public int Orders { get; set; }
        public decimal Revenue { get; set; }
        public decimal AveragePerOrder { get; set; }
    }

    public class SyncLog
    {
        public DateTime Time { get; set; }
        public double Rate { get; set; }
        public int NewOrders { get; set; }
        public int TotalOrders { get; set; }
        public int ThreadId { get; set; }     // Id thread đã sinh dữ liệu (khác thread UI)
    }

    /// <summary>Form con 2 - Báo cáo thống kê &amp; đồng bộ dữ liệu bất đồng bộ</summary>
    public class frmAsyncReport : Form
    {
        private readonly BindingList<SyncLog> _syncLogs = new BindingList<SyncLog>();
        private CancellationTokenSource _cts;
        private int _clickCount;

        private Button btnLoad, btnTestUi, btnStartSync, btnStopSync;
        private Label lblStatus, lblClicks, lblTotal, lblRate, lblOrders, lblLast;
        private DataGridView dgvReport, dgvSync;
        private SplitContainer split;

        public frmAsyncReport()
        {
            BuildUi();
            Load += (s, e) => split.SplitterDistance = Math.Max(80, split.Height / 2);
            FormClosing += (s, e) => _cts?.Cancel();     // dừng luồng nền khi đóng form
        }

        // =====================================================
        // GIAO DIỆN
        // =====================================================
        private void BuildUi()
        {
            Text = "Thống kê Doanh thu (Async)";
            ClientSize = new Size(980, 620);
            Font = new Font("Segoe UI", 10F);

            // --- 2 nhóm nút ở trên ---
            var tbl = new TableLayoutPanel { Dock = DockStyle.Top, Height = 140, ColumnCount = 2, RowCount = 1 };
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            var grpReport = new GroupBox { Text = "Scenario B - Tải dữ liệu bất đồng bộ (async/await)", Dock = DockStyle.Fill };
            btnLoad = new Button { Text = "Tải Báo Cáo Doanh Thu", Location = new Point(15, 30), Size = new Size(210, 36) };
            btnTestUi = new Button { Text = "Bấm thử (UI có đơ không?)", Location = new Point(235, 30), Size = new Size(210, 36) };
            lblStatus = new Label { Text = "Trạng thái: sẵn sàng", Location = new Point(15, 78), AutoSize = true };
            lblClicks = new Label { Text = "Số lần bấm thử: 0", Location = new Point(15, 104), AutoSize = true };
            grpReport.Controls.AddRange(new Control[] { btnLoad, btnTestUi, lblStatus, lblClicks });

            var grpSync = new GroupBox { Text = "Scenario C - Đồng bộ nền mỗi 2 giây (Cross-Thread an toàn)", Dock = DockStyle.Fill };
            btnStartSync = new Button { Text = "Bắt đầu đồng bộ", Location = new Point(15, 30), Size = new Size(150, 36) };
            btnStopSync = new Button { Text = "Dừng", Location = new Point(175, 30), Size = new Size(90, 36), Enabled = false };
            lblRate = new Label { Text = "Tỷ giá USD/VND: --", Location = new Point(15, 78), AutoSize = true };
            lblOrders = new Label { Text = "Tổng đơn hàng mới: --", Location = new Point(15, 104), AutoSize = true };
            lblLast = new Label { Text = "Cập nhật lúc: --", Location = new Point(250, 78), AutoSize = true };
            grpSync.Controls.AddRange(new Control[] { btnStartSync, btnStopSync, lblRate, lblOrders, lblLast });

            tbl.Controls.Add(grpReport, 0, 0);
            tbl.Controls.Add(grpSync, 1, 0);

            // --- Hai lưới dữ liệu ---
            split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };

            lblTotal = new Label { Dock = DockStyle.Top, Height = 28, Text = "Báo cáo doanh thu theo tháng (chưa tải)", Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            dgvReport = MakeGrid();
            dgvReport.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tháng", DataPropertyName = nameof(RevenueRow.Month) });
            dgvReport.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Số đơn",
                DataPropertyName = nameof(RevenueRow.Orders),
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
            dgvReport.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Doanh thu",
                DataPropertyName = nameof(RevenueRow.Revenue),
                DefaultCellStyle = new DataGridViewCellStyle { Format = "#,##0 \"đ\"", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
            dgvReport.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "TB / đơn",
                DataPropertyName = nameof(RevenueRow.AveragePerOrder),
                DefaultCellStyle = new DataGridViewCellStyle { Format = "#,##0 \"đ\"", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
            split.Panel1.Controls.Add(dgvReport);
            split.Panel1.Controls.Add(lblTotal);

            var lblSyncTitle = new Label { Dock = DockStyle.Top, Height = 28, Text = "Nhật ký đồng bộ (dòng mới nhất ở trên cùng)", Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            dgvSync = MakeGrid();
            dgvSync.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Thời gian",
                DataPropertyName = nameof(SyncLog.Time),
                DefaultCellStyle = new DataGridViewCellStyle { Format = "HH:mm:ss" }
            });
            dgvSync.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Tỷ giá USD/VND",
                DataPropertyName = nameof(SyncLog.Rate),
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
            dgvSync.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Đơn mới", DataPropertyName = nameof(SyncLog.NewOrders) });
            dgvSync.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tổng đơn", DataPropertyName = nameof(SyncLog.TotalOrders) });
            dgvSync.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Thread nền (Id)", DataPropertyName = nameof(SyncLog.ThreadId) });
            dgvSync.DataSource = new BindingSource { DataSource = _syncLogs };
            split.Panel2.Controls.Add(dgvSync);
            split.Panel2.Controls.Add(lblSyncTitle);

            Controls.Add(split);
            Controls.Add(tbl);

            btnLoad.Click += btnLoad_Click;
            btnTestUi.Click += (s, e) => lblClicks.Text = $"Số lần bấm thử: {++_clickCount}";
            btnStartSync.Click += btnStartSync_Click;
            btnStopSync.Click += btnStopSync_Click;
        }

        private static DataGridView MakeGrid() => new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        // =====================================================
        // SCENARIO B: async / await + Task.Run
        // =====================================================
        private async void btnLoad_Click(object sender, EventArgs e)
        {
            var parent = MdiParent as frmMain;

            btnLoad.Enabled = false;
            lblStatus.Text = "Trạng thái: đang tải...";
            parent?.BeginBusy("Đang tải báo cáo doanh thu...");   // bật ProgressBar trên StatusStrip Form cha

            // Progress<T> được tạo ở UI thread -> Report() tự chuyển về UI thread
            var progress = new Progress<int>(p => lblStatus.Text = $"Trạng thái: đang xử lý {p}%");

            try
            {
                // Tác vụ nặng chạy ở thread phụ, UI thread vẫn rảnh để phản hồi
                List<RevenueRow> rows = await Task.Run(() => BuildRevenueReport(progress));

                if (IsDisposed) return;
                dgvReport.DataSource = rows;
                decimal total = rows.Sum(r => r.Revenue);
                lblTotal.Text = $"Báo cáo doanh thu theo tháng - Tổng cộng: {total:N0} đ";
                lblStatus.Text = "Trạng thái: tải xong lúc " + DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                if (!IsDisposed) lblStatus.Text = "Trạng thái: lỗi - " + ex.Message;
            }
            finally
            {
                parent?.EndBusy();                                 // tắt ProgressBar
                if (!IsDisposed) btnLoad.Enabled = true;
            }
        }

        /// <summary>Chạy ở thread phụ: giả lập truy xuất CSDL ~4 giây</summary>
        private static List<RevenueRow> BuildRevenueReport(IProgress<int> progress)
        {
            const int steps = 40;
            for (int i = 1; i <= steps; i++)
            {
                Thread.Sleep(100);                    // 40 x 100ms = 4 giây (hoặc dùng await Task.Delay trong async lambda)
                progress.Report(i * 100 / steps);
            }

            var rnd = new Random();
            var list = new List<RevenueRow>();
            for (int m = 1; m <= 12; m++)
            {
                int orders = rnd.Next(300, 900);
                decimal revenue = orders * (decimal)rnd.Next(150000, 450000);
                list.Add(new RevenueRow
                {
                    Month = "Tháng " + m,
                    Orders = orders,
                    Revenue = revenue,
                    AveragePerOrder = Math.Round(revenue / orders, 0)
                });
            }
            return list;
        }

        // =====================================================
        // SCENARIO C: tiến trình nền + cập nhật UI an toàn
        // =====================================================
        private void btnStartSync_Click(object sender, EventArgs e)
        {
            if (_cts != null) return;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            btnStartSync.Enabled = false;
            btnStopSync.Enabled = true;

            Task.Run(() => SyncLoop(token));
        }

        private void btnStopSync_Click(object sender, EventArgs e)
        {
            _cts?.Cancel();
            _cts = null;
            btnStartSync.Enabled = true;
            btnStopSync.Enabled = false;
            (MdiParent as frmMain)?.SetSyncInfo("Đồng bộ: đã dừng");
        }

        /// <summary>Chạy ở THREAD PHỤ - tuyệt đối không đụng trực tiếp vào Control</summary>
        private void SyncLoop(CancellationToken token)
        {
            var rnd = new Random();
            double rate = 25000;
            int totalOrders = 0;

            while (!token.IsCancellationRequested)
            {
                rate += (rnd.NextDouble() - 0.5) * 40;
                int newOrders = rnd.Next(0, 8);
                totalOrders += newOrders;

                var log = new SyncLog
                {
                    Time = DateTime.Now,
                    Rate = Math.Round(rate, 2),
                    NewOrders = newOrders,
                    TotalOrders = totalOrders,
                    ThreadId = Environment.CurrentManagedThreadId
                };

                try
                {
                    if (IsDisposed || !IsHandleCreated) break;
                    RunOnUi(() => ApplySyncData(log));     // chuyển về UI thread
                }
                catch (ObjectDisposedException) { break; }
                catch (InvalidOperationException) { break; }   // form đã đóng

                if (token.WaitHandle.WaitOne(2000)) break;     // chờ 2 giây, hoặc thoát ngay nếu bị hủy
            }
        }

        /// <summary>Quy tắc Thread Safety: kiểm tra InvokeRequired rồi Invoke về UI thread</summary>
        private void RunOnUi(Action action)
        {
            if (InvokeRequired) this.Invoke(action);
            else action();
        }

        /// <summary>Luôn chạy ở UI thread</summary>
        private void ApplySyncData(SyncLog log)
        {
            lblRate.Text = $"Tỷ giá USD/VND: {log.Rate:N2}";
            lblOrders.Text = $"Tổng đơn hàng mới: {log.TotalOrders}";
            lblLast.Text = "Cập nhật lúc: " + log.Time.ToString("HH:mm:ss");

            _syncLogs.Insert(0, log);                       // thêm dòng mới lên DataGridView
            while (_syncLogs.Count > 50) _syncLogs.RemoveAt(_syncLogs.Count - 1);

            (MdiParent as frmMain)?.SetSyncInfo($"Đồng bộ lúc {log.Time:HH:mm:ss} | USD/VND: {log.Rate:N2} | Đơn mới: {log.NewOrders}");
        }
    }
}
