using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Bai2_QuanLyKho
{
    public class frmInventoryManager : Form
    {
        // ====== Dữ liệu ======
        private readonly BindingList<Product> _products = new BindingList<Product>();
        private readonly BindingSource _bs = new BindingSource();
        private readonly ErrorProvider _err = new ErrorProvider();
        private readonly Timer _clock = new Timer { Interval = 1000 };
        private Product _selected;
        private string _currentImagePath = "";

        // ====== Controls ======
        private MenuStrip menuStrip;
        private ToolStrip toolStrip;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblCount, lblQty, lblValue, lblSpring, lblClock;

        private GroupBox grpInput;
        private Panel pnlButtons;
        private TextBox txtProductId, txtProductName, txtPrice;
        private ComboBox cboCategory;
        private NumericUpDown numQuantity;
        private PictureBox picProductImage;
        private Button btnChooseImage, btnAdd, btnUpdate, btnDelete, btnClear;
        private DataGridView dgvProducts;

        public frmInventoryManager()
        {
            BuildUi();
            ConfigureGrid();
            SeedData();

            _bs.DataSource = _products;
            dgvProducts.DataSource = _bs;

            // Mỗi khi danh sách thay đổi (Thêm/Sửa/Xóa/Import) -> cập nhật StatusStrip
            _products.ListChanged += (s, e) => UpdateStatus();
            UpdateStatus();

            _clock.Tick += (s, e) => lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            _clock.Start();
            lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

            Shown += (s, e) => ClearForm();
            FormClosed += (s, e) => _clock.Stop();
        }

        // =====================================================
        // GIAO DIỆN
        // =====================================================
        private void BuildUi()
        {
            Text = "Bài 2 - Quản lý kho & xuất báo cáo";
            ClientSize = new Size(1000, 680);
            MinimumSize = new Size(960, 640);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            // ---- Icon vẽ bằng code (không cần file resource) ----
            Image icoOpen = MakeIcon(Color.SteelBlue, "O");
            Image icoSave = MakeIcon(Color.SeaGreen, "S");
            Image icoImport = MakeIcon(Color.DarkOrange, "I");
            Image icoExport = MakeIcon(Color.MediumPurple, "E");
            Image icoExit = MakeIcon(Color.Firebrick, "X");

            // ---- MenuStrip ----
            menuStrip = new MenuStrip();
            var mnuSystem = new ToolStripMenuItem("&System");
            mnuSystem.DropDownItems.Add(new ToolStripMenuItem("&Open File...", icoOpen, (s, e) => ImportCsv()) { ShortcutKeys = Keys.Control | Keys.O });
            mnuSystem.DropDownItems.Add(new ToolStripMenuItem("&Save Report...", icoSave, (s, e) => SaveReport()) { ShortcutKeys = Keys.Control | Keys.S });
            mnuSystem.DropDownItems.Add(new ToolStripSeparator());
            mnuSystem.DropDownItems.Add(new ToolStripMenuItem("E&xit", icoExit, (s, e) => Close()));

            var mnuTools = new ToolStripMenuItem("&Tools");
            mnuTools.DropDownItems.Add(new ToolStripMenuItem("&Import CSV...", icoImport, (s, e) => ImportCsv()));
            mnuTools.DropDownItems.Add(new ToolStripMenuItem("&Export CSV...", icoExport, (s, e) => ExportCsv()));
            menuStrip.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuTools });
            MainMenuStrip = menuStrip;

            // ---- ToolStrip ----
            toolStrip = new ToolStrip { ImageScalingSize = new Size(24, 24) };
            toolStrip.Items.Add(MakeToolButton("Mở file", icoOpen, (s, e) => ImportCsv()));
            toolStrip.Items.Add(MakeToolButton("Lưu báo cáo", icoSave, (s, e) => SaveReport()));
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(MakeToolButton("Import CSV", icoImport, (s, e) => ImportCsv()));
            toolStrip.Items.Add(MakeToolButton("Export CSV", icoExport, (s, e) => ExportCsv()));
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(MakeToolButton("Thoát", icoExit, (s, e) => Close()));

            // ---- StatusStrip ----
            statusStrip = new StatusStrip();
            lblCount = new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Right };
            lblQty = new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Right };
            lblValue = new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Right };
            lblSpring = new ToolStripStatusLabel { Spring = true };
            lblClock = new ToolStripStatusLabel();
            statusStrip.Items.AddRange(new ToolStripItem[] { lblCount, lblQty, lblValue, lblSpring, lblClock });

            // ---- Grid ----
            dgvProducts = new DataGridView { Dock = DockStyle.Fill };

            // ---- Nút chức năng ----
            pnlButtons = new Panel { Dock = DockStyle.Top, Height = 56 };
            btnAdd = MakeButton("Thêm mới", 20, 130);
            btnUpdate = MakeButton("Cập nhật", 160, 130);
            btnDelete = MakeButton("Xóa", 300, 130);
            btnClear = MakeButton("Làm mới / Hủy", 440, 160);
            pnlButtons.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });

            // ---- Khu vực nhập liệu + ảnh ----
            grpInput = new GroupBox { Text = "Thông tin sản phẩm", Dock = DockStyle.Top, Height = 240 };

            txtProductId = new TextBox { Location = new Point(140, 32), Width = 300, ReadOnly = true, BackColor = SystemColors.Control };
            txtProductName = new TextBox { Location = new Point(140, 72), Width = 300 };
            cboCategory = new ComboBox { Location = new Point(140, 112), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            cboCategory.Items.AddRange(new object[] { "Điện thoại", "Laptop", "Máy tính bảng", "Màn hình", "Âm thanh", "Phụ kiện" });
            txtPrice = new TextBox { Location = new Point(140, 152), Width = 300 };
            numQuantity = new NumericUpDown { Location = new Point(140, 192), Width = 120, Minimum = 0, Maximum = 1000000 };

            picProductImage = new PictureBox
            {
                Location = new Point(620, 28),
                Size = new Size(220, 160),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.WhiteSmoke
            };
            btnChooseImage = new Button { Text = "Chọn ảnh", Location = new Point(620, 196), Size = new Size(220, 32) };

            grpInput.Controls.AddRange(new Control[]
            {
                MakeLabel("Mã sản phẩm:", 20, 35),  txtProductId,
                MakeLabel("Tên sản phẩm:", 20, 75), txtProductName,
                MakeLabel("Loại:", 20, 115),         cboCategory,
                MakeLabel("Đơn giá (đ):", 20, 155), txtPrice,
                MakeLabel("Số lượng tồn:", 20, 195), numQuantity,
                MakeLabel("Ảnh đại diện:", 500, 35), picProductImage, btnChooseImage
            });

            // Thứ tự Add quan trọng với Dock: Fill/Bottom trước, rồi các Top, MenuStrip add cuối cùng
            Controls.Add(dgvProducts);
            Controls.Add(statusStrip);
            Controls.Add(pnlButtons);
            Controls.Add(grpInput);
            Controls.Add(toolStrip);
            Controls.Add(menuStrip);

            _err.BlinkStyle = ErrorBlinkStyle.NeverBlink;
            _err.SetIconPadding(cboCategory, 2);

            btnAdd.Click += btnAdd_Click;
            btnUpdate.Click += btnUpdate_Click;
            btnDelete.Click += btnDelete_Click;
            btnClear.Click += (s, e) => ClearForm();
            btnChooseImage.Click += btnChooseImage_Click;
            dgvProducts.SelectionChanged += dgvProducts_SelectionChanged;
        }

        private static Label MakeLabel(string text, int x, int y)
            => new Label { Text = text, Location = new Point(x, y), AutoSize = true };

        private static Button MakeButton(string text, int x, int width)
            => new Button { Text = text, Location = new Point(x, 10), Size = new Size(width, 36) };

        private static ToolStripButton MakeToolButton(string text, Image img, EventHandler onClick)
            => new ToolStripButton(text, img, onClick) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText, ToolTipText = text };

        /// <summary>Vẽ icon tròn có chữ cái bằng GDI+ (thay cho file .ico)</summary>
        private static Image MakeIcon(Color color, string glyph)
        {
            var bmp = new Bitmap(24, 24);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(color)) g.FillEllipse(b, 1, 1, 22, 22);
                using (var f = new Font("Segoe UI", 9F, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(glyph, f, Brushes.White, new RectangleF(0, 0, 24, 24), sf);
            }
            return bmp;
        }

        private void ConfigureGrid()
        {
            dgvProducts.AutoGenerateColumns = false;
            dgvProducts.AllowUserToAddRows = false;
            dgvProducts.AllowUserToDeleteRows = false;
            dgvProducts.ReadOnly = true;
            dgvProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvProducts.MultiSelect = false;
            dgvProducts.RowHeadersVisible = false;
            dgvProducts.BackgroundColor = Color.White;
            dgvProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvProducts.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvProducts.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 252);

            dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Mã SP", DataPropertyName = nameof(Product.Id), FillWeight = 10 });
            dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tên sản phẩm", DataPropertyName = nameof(Product.Name), FillWeight = 30 });
            dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Loại", DataPropertyName = nameof(Product.Category), FillWeight = 15 });
            dgvProducts.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Đơn giá",
                DataPropertyName = nameof(Product.Price),
                FillWeight = 15,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "#,##0 \"đ\"", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
            dgvProducts.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Tồn kho",
                DataPropertyName = nameof(Product.Quantity),
                FillWeight = 10,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });
            dgvProducts.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "File ảnh", DataPropertyName = nameof(Product.ImageFileName), FillWeight = 20 });
        }

        private void SeedData()
        {
            _products.Add(new Product { Id = "SP001", Name = "Bàn phím cơ Keychron K2", Category = "Phụ kiện", Price = 2190000, Quantity = 40 });
            _products.Add(new Product { Id = "SP002", Name = "MacBook Air M2", Category = "Laptop", Price = 24990000, Quantity = 6 });
        }

        // =====================================================
        // HÌNH ẢNH (OpenFileDialog)
        // =====================================================
        private void btnChooseImage_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn ảnh sản phẩm";
                ofd.Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                _currentImagePath = ofd.FileName;   // lưu đường dẫn, gán vào Product khi Thêm/Cập nhật
                ShowImage(_currentImagePath);
            }
        }

        private void ShowImage(string path)
        {
            var old = picProductImage.Image;
            picProductImage.Image = null;
            old?.Dispose();

            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
            try
            {
                // Đọc qua stream + copy sang Bitmap mới để KHÔNG khóa file ảnh trên đĩa
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                using (var img = Image.FromStream(fs))
                    picProductImage.Image = new Bitmap(img);
            }
            catch
            {
                // File ảnh hỏng -> để trống
            }
        }

        // =====================================================
        // CSV / REPORT (SaveFileDialog & OpenFileDialog)
        // =====================================================
        private void ExportCsv()
        {
            if (_products.Count == 0)
            {
                MessageBox.Show("Danh sách trống, không có gì để xuất.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Xuất dữ liệu ra CSV";
                sfd.Filter = "CSV (*.csv)|*.csv";
                sfd.FileName = $"KhoHang_{DateTime.Now:yyyyMMdd_HHmm}.csv";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ProductCsv.Export(sfd.FileName, _products);
                    MessageBox.Show($"Đã xuất {_products.Count} sản phẩm ra:\n{sfd.FileName}", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể ghi file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ImportCsv()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file CSV";
                ofd.Filter = "CSV (*.csv)|*.csv|Tất cả file (*.*)|*.*";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                if (_products.Count > 0 &&
                    MessageBox.Show("Dữ liệu hiện tại sẽ bị thay thế bởi nội dung file. Tiếp tục?", "Xác nhận",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                try
                {
                    var list = ProductCsv.Import(ofd.FileName, out int skipped);

                    _products.RaiseListChangedEvents = false;   // nạp hàng loạt, chỉ refresh 1 lần
                    _products.Clear();
                    foreach (var p in list) _products.Add(p);
                    _products.RaiseListChangedEvents = true;
                    _products.ResetBindings();

                    ClearForm();
                    UpdateStatus();
                    MessageBox.Show($"Đã nạp {list.Count} sản phẩm" + (skipped > 0 ? $", bỏ qua {skipped} dòng lỗi." : "."),
                        "Import CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể đọc file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void SaveReport()
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Lưu báo cáo tổng hợp";
                sfd.Filter = "Text (*.txt)|*.txt";
                sfd.FileName = $"BaoCao_Kho_{DateTime.Now:yyyyMMdd_HHmm}.txt";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                var sb = new StringBuilder();
                sb.AppendLine("BÁO CÁO TỔNG HỢP KHO HÀNG");
                sb.AppendLine("Thời gian: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));
                sb.AppendLine(new string('=', 78));
                sb.AppendLine($"{"Mã",-8}{"Tên sản phẩm",-32}{"Loại",-16}{"SL",6}{"Đơn giá",16}");
                sb.AppendLine(new string('-', 78));
                foreach (var p in _products)
                    sb.AppendLine($"{p.Id,-8}{Cut(p.Name, 30),-32}{Cut(p.Category, 14),-16}{p.Quantity,6:N0}{p.Price,16:N0}");
                sb.AppendLine(new string('=', 78));
                sb.AppendLine($"Số mặt hàng     : {_products.Count}");
                sb.AppendLine($"Tổng số lượng   : {_products.Sum(p => p.Quantity):N0}");
                sb.AppendLine($"Tổng giá trị kho: {_products.Sum(p => p.Price * p.Quantity):N0} đ");

                try
                {
                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("Đã lưu báo cáo:\n" + sfd.FileName, "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể ghi file: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static string Cut(string s, int max)
            => string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s.Substring(0, max));

        // =====================================================
        // STATUS STRIP
        // =====================================================
        private void UpdateStatus()
        {
            int totalQty = _products.Sum(p => p.Quantity);
            decimal totalValue = _products.Sum(p => p.Price * p.Quantity);
            lblCount.Text = $"Số mặt hàng: {_products.Count}";
            lblQty.Text = $"Tổng số lượng: {totalQty:N0}";
            lblValue.Text = $"Tổng giá trị kho: {totalValue:N0} đ";
        }

        // =====================================================
        // VALIDATION + CRUD
        // =====================================================
        private bool ValidateInput(out decimal price)
        {
            _err.Clear();
            Control firstInvalid = null;

            if (string.IsNullOrWhiteSpace(txtProductName.Text))
            {
                _err.SetError(txtProductName, "Tên sản phẩm không được để trống.");
                firstInvalid = firstInvalid ?? txtProductName;
            }
            if (cboCategory.SelectedIndex < 0)
            {
                _err.SetError(cboCategory, "Vui lòng chọn loại sản phẩm.");
                firstInvalid = firstInvalid ?? cboCategory;
            }
            if (!decimal.TryParse(txtPrice.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out price) || price < 0)
            {
                _err.SetError(txtPrice, "Đơn giá phải là số hợp lệ và không nhỏ hơn 0.");
                firstInvalid = firstInvalid ?? txtPrice;
            }

            firstInvalid?.Focus();
            return firstInvalid == null;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput(out decimal price)) return;

            _products.Add(new Product
            {
                Id = txtProductId.Text,
                Name = txtProductName.Text.Trim(),
                Category = cboCategory.Text,
                Price = price,
                Quantity = (int)numQuantity.Value,
                ImagePath = _currentImagePath
            });

            if (dgvProducts.RowCount > 0)
                dgvProducts.FirstDisplayedScrollingRowIndex = dgvProducts.RowCount - 1;
            ClearForm();
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (_selected == null)
            {
                MessageBox.Show("Hãy chọn một dòng để cập nhật.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!ValidateInput(out decimal price)) return;

            _selected.Name = txtProductName.Text.Trim();
            _selected.Category = cboCategory.Text;
            _selected.Price = price;
            _selected.Quantity = (int)numQuantity.Value;
            _selected.ImagePath = _currentImagePath;
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (_selected == null)
            {
                MessageBox.Show("Hãy chọn một dòng để xóa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show($"Bạn có chắc muốn xóa \"{_selected.Name}\"?", "Xác nhận xóa",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            _products.Remove(_selected);
            ClearForm();
        }

        private void dgvProducts_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvProducts.SelectedRows.Count == 0)
            {
                _selected = null;
                btnUpdate.Enabled = btnDelete.Enabled = false;
                return;
            }
            var p = dgvProducts.SelectedRows[0].DataBoundItem as Product;
            if (p == null) return;

            _selected = p;
            txtProductId.Text = p.Id;
            txtProductName.Text = p.Name;
            cboCategory.SelectedIndex = cboCategory.Items.IndexOf(p.Category);
            txtPrice.Text = p.Price.ToString("0.##", CultureInfo.CurrentCulture);
            numQuantity.Value = Math.Min(Math.Max(p.Quantity, (int)numQuantity.Minimum), (int)numQuantity.Maximum);
            _currentImagePath = p.ImagePath ?? "";
            ShowImage(_currentImagePath);

            _err.Clear();
            btnUpdate.Enabled = btnDelete.Enabled = true;
        }

        private void ClearForm()
        {
            _err.Clear();
            txtProductId.Text = NextId();
            txtProductName.Clear();
            cboCategory.SelectedIndex = -1;
            txtPrice.Clear();
            numQuantity.Value = 0;
            _currentImagePath = "";
            ShowImage("");

            dgvProducts.ClearSelection();
            _selected = null;
            btnUpdate.Enabled = btnDelete.Enabled = false;
            txtProductName.Focus();
        }

        private string NextId()
        {
            int max = 0;
            foreach (var p in _products)
            {
                string digits = new string(p.Id.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int n) && n > max) max = n;
            }
            return $"SP{max + 1:D3}";
        }

        // =====================================================
        // THOÁT: hỏi Yes/No
        // =====================================================
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason != CloseReason.WindowsShutDown)
            {
                var r = MessageBox.Show("Bạn có chắc chắn muốn thoát chương trình?", "Xác nhận thoát",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.No) e.Cancel = true;
            }
            base.OnFormClosing(e);
        }
    }
}
