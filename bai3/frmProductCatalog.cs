using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Bai3_MdiSieuThi
{
    /// <summary>Form con 1 - kế thừa nghiệp vụ Bài 1 (CRUD + Validation) & Bài 2 (ảnh + CSV)</summary>
    public class frmProductCatalog : Form
    {
        private readonly BindingList<Product> _products = new BindingList<Product>();
        private readonly BindingSource _bs = new BindingSource();
        private readonly ErrorProvider _err = new ErrorProvider();
        private Product _selected;
        private string _currentImagePath = "";

        private GroupBox grpInput;
        private Panel pnlButtons, pnlSummary;
        private Label lblSummary;
        private TextBox txtProductId, txtProductName, txtPrice;
        private ComboBox cboCategory;
        private NumericUpDown numQuantity;
        private PictureBox picProductImage;
        private Button btnChooseImage, btnAdd, btnUpdate, btnDelete, btnClear, btnImport, btnExport;
        private DataGridView dgvProducts;

        public frmProductCatalog()
        {
            BuildUi();
            ConfigureGrid();

            _products.Add(new Product { Id = "SP001", Name = "Sữa tươi Vinamilk 1L", Category = "Đồ uống", Price = 32000, Quantity = 120 });
            _products.Add(new Product { Id = "SP002", Name = "Mì Hảo Hảo (thùng 30 gói)", Category = "Thực phẩm khô", Price = 110000, Quantity = 45 });
            _products.Add(new Product { Id = "SP003", Name = "Nước giặt OMO 3.6kg", Category = "Gia dụng", Price = 189000, Quantity = 30 });

            _bs.DataSource = _products;
            dgvProducts.DataSource = _bs;
            _products.ListChanged += (s, e) => UpdateSummary();
            UpdateSummary();

            Shown += (s, e) => ClearForm();
        }

        private void BuildUi()
        {
            Text = "Quản lý Sản phẩm";
            ClientSize = new Size(960, 600);
            Font = new Font("Segoe UI", 10F);

            dgvProducts = new DataGridView { Dock = DockStyle.Fill };

            pnlSummary = new Panel { Dock = DockStyle.Bottom, Height = 32, BackColor = Color.FromArgb(235, 240, 248) };
            lblSummary = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };
            pnlSummary.Controls.Add(lblSummary);

            pnlButtons = new Panel { Dock = DockStyle.Top, Height = 54 };
            btnAdd = MakeButton("Thêm mới", 15, 110);
            btnUpdate = MakeButton("Cập nhật", 135, 110);
            btnDelete = MakeButton("Xóa", 255, 90);
            btnClear = MakeButton("Làm mới", 355, 110);
            btnImport = MakeButton("Import CSV", 520, 120);
            btnExport = MakeButton("Export CSV", 650, 120);
            pnlButtons.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear, btnImport, btnExport });

            grpInput = new GroupBox { Text = "Thông tin sản phẩm", Dock = DockStyle.Top, Height = 230 };
            txtProductId = new TextBox { Location = new Point(140, 32), Width = 300, ReadOnly = true, BackColor = SystemColors.Control };
            txtProductName = new TextBox { Location = new Point(140, 70), Width = 300 };
            cboCategory = new ComboBox { Location = new Point(140, 108), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            cboCategory.Items.AddRange(new object[] { "Đồ uống", "Thực phẩm khô", "Thực phẩm tươi", "Gia dụng", "Mỹ phẩm", "Khác" });
            txtPrice = new TextBox { Location = new Point(140, 146), Width = 300 };
            numQuantity = new NumericUpDown { Location = new Point(140, 184), Width = 120, Minimum = 0, Maximum = 1000000 };

            picProductImage = new PictureBox
            {
                Location = new Point(620, 26),
                Size = new Size(200, 150),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.WhiteSmoke
            };
            btnChooseImage = new Button { Text = "Chọn ảnh", Location = new Point(620, 183), Size = new Size(200, 32) };

            grpInput.Controls.AddRange(new Control[]
            {
                MakeLabel("Mã sản phẩm:", 20, 35),  txtProductId,
                MakeLabel("Tên sản phẩm:", 20, 73), txtProductName,
                MakeLabel("Loại:", 20, 111),         cboCategory,
                MakeLabel("Đơn giá (đ):", 20, 149), txtPrice,
                MakeLabel("Số lượng tồn:", 20, 187), numQuantity,
                MakeLabel("Ảnh:", 530, 35), picProductImage, btnChooseImage
            });

            Controls.Add(dgvProducts);
            Controls.Add(pnlSummary);
            Controls.Add(pnlButtons);
            Controls.Add(grpInput);

            _err.BlinkStyle = ErrorBlinkStyle.NeverBlink;
            _err.SetIconPadding(cboCategory, 2);

            btnAdd.Click += btnAdd_Click;
            btnUpdate.Click += btnUpdate_Click;
            btnDelete.Click += btnDelete_Click;
            btnClear.Click += (s, e) => ClearForm();
            btnImport.Click += btnImport_Click;
            btnExport.Click += btnExport_Click;
            btnChooseImage.Click += btnChooseImage_Click;
            dgvProducts.SelectionChanged += dgvProducts_SelectionChanged;
            FormClosed += (s, e) => picProductImage.Image?.Dispose();
        }

        private static Label MakeLabel(string text, int x, int y)
            => new Label { Text = text, Location = new Point(x, y), AutoSize = true };

        private static Button MakeButton(string text, int x, int width)
            => new Button { Text = text, Location = new Point(x, 9), Size = new Size(width, 36) };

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

        private void UpdateSummary()
        {
            lblSummary.Text = $"Số mặt hàng: {_products.Count}   |   Tổng số lượng: {_products.Sum(p => p.Quantity):N0}   |   Tổng giá trị: {_products.Sum(p => p.Price * p.Quantity):N0} đ";
        }

        // ---------- Ảnh ----------
        private void btnChooseImage_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn ảnh sản phẩm";
                ofd.Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                _currentImagePath = ofd.FileName;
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
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                using (var img = Image.FromStream(fs))
                    picProductImage.Image = new Bitmap(img);
            }
            catch { }
        }

        // ---------- CSV ----------
        private void btnExport_Click(object sender, EventArgs e)
        {
            if (_products.Count == 0)
            {
                MessageBox.Show("Danh sách trống.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"SanPham_{DateTime.Now:yyyyMMdd_HHmm}.csv" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ProductCsv.Export(sfd.FileName, _products);
                    MessageBox.Show("Đã xuất file:\n" + sfd.FileName, "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv|Tất cả (*.*)|*.*" })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var list = ProductCsv.Import(ofd.FileName, out int skipped);
                    _products.RaiseListChangedEvents = false;
                    _products.Clear();
                    foreach (var p in list) _products.Add(p);
                    _products.RaiseListChangedEvents = true;
                    _products.ResetBindings();
                    ClearForm();
                    UpdateSummary();
                    MessageBox.Show($"Đã nạp {list.Count} sản phẩm" + (skipped > 0 ? $", bỏ qua {skipped} dòng lỗi." : "."),
                        "Import CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ---------- Validation + CRUD ----------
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
            if (MessageBox.Show($"Xóa \"{_selected.Name}\"?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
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
    }
}
