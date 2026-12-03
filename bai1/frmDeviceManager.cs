using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Bai1_QuanLyThietBi
{
    public class frmDeviceManager : Form
    {
        // ====== Dữ liệu & binding ======
        private readonly BindingList<Device> _devices = new BindingList<Device>();
        private readonly BindingSource _bs = new BindingSource();
        private readonly ErrorProvider _err = new ErrorProvider();
        private Device _selected;   // đối tượng đang được chọn trên Grid

        // ====== Controls ======
        private GroupBox grpInput;
        private Panel pnlButtons;
        private TextBox txtDeviceId, txtDeviceName, txtPrice;
        private ComboBox cboCategory;
        private NumericUpDown numQuantity;
        private Button btnAdd, btnUpdate, btnDelete, btnClear;
        private DataGridView dgvDevices;

        public frmDeviceManager()
        {
            BuildUi();
            ConfigureGrid();
            SeedData();
            BindData();

            // Sau khi form hiện ra thì bỏ chọn dòng đầu (DataGridView tự chọn dòng 1)
            Shown += (s, e) => ClearForm();
        }

        // =====================================================
        // 1. DỰNG GIAO DIỆN BẰNG CODE
        // =====================================================
        private void BuildUi()
        {
            Text = "Bài 1 - Quản lý danh mục thiết bị điện tử";
            ClientSize = new Size(960, 620);
            MinimumSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            // --- Grid (Fill) ---
            dgvDevices = new DataGridView { Dock = DockStyle.Fill };

            // --- Khu vực nút ---
            pnlButtons = new Panel { Dock = DockStyle.Top, Height = 56 };
            btnAdd = MakeButton("Thêm mới", 20, 130);
            btnUpdate = MakeButton("Cập nhật", 160, 130);
            btnDelete = MakeButton("Xóa", 300, 130);
            btnClear = MakeButton("Làm mới / Hủy", 440, 160);
            pnlButtons.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });

            // --- Khu vực nhập liệu ---
            grpInput = new GroupBox { Text = "Thông tin thiết bị", Dock = DockStyle.Top, Height = 170 };

            txtDeviceId = new TextBox { Location = new Point(130, 32), Width = 260, ReadOnly = true, BackColor = SystemColors.Control };
            txtDeviceName = new TextBox { Location = new Point(130, 72), Width = 260 };
            cboCategory = new ComboBox { Location = new Point(130, 112), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            cboCategory.Items.AddRange(new object[] { "Điện thoại", "Laptop", "Máy tính bảng", "Màn hình", "Âm thanh", "Phụ kiện" });
            cboCategory.SelectedIndex = -1;

            txtPrice = new TextBox { Location = new Point(550, 32), Width = 260 };
            numQuantity = new NumericUpDown { Location = new Point(550, 72), Width = 120, Minimum = 0, Maximum = 100000, Value = 0 };

            grpInput.Controls.AddRange(new Control[]
            {
                MakeLabel("Mã thiết bị:", 20, 35),   txtDeviceId,
                MakeLabel("Tên thiết bị:", 20, 75),  txtDeviceName,
                MakeLabel("Loại thiết bị:", 20, 115), cboCategory,
                MakeLabel("Đơn giá (đ):", 440, 35),  txtPrice,
                MakeLabel("Số lượng tồn:", 440, 75), numQuantity
            });

            // Thứ tự Add: Fill trước, các control Top sau (control add sau sẽ được xếp trước)
            Controls.Add(dgvDevices);
            Controls.Add(pnlButtons);
            Controls.Add(grpInput);

            // --- ErrorProvider ---
            _err.BlinkStyle = ErrorBlinkStyle.NeverBlink;
            _err.SetIconPadding(cboCategory, 2);

            // --- Sự kiện ---
            btnAdd.Click += btnAdd_Click;
            btnUpdate.Click += btnUpdate_Click;
            btnDelete.Click += btnDelete_Click;
            btnClear.Click += (s, e) => ClearForm();
            dgvDevices.SelectionChanged += dgvDevices_SelectionChanged;
        }

        private static Label MakeLabel(string text, int x, int y)
            => new Label { Text = text, Location = new Point(x, y), AutoSize = true };

        private static Button MakeButton(string text, int x, int width)
            => new Button { Text = text, Location = new Point(x, 10), Size = new Size(width, 36) };

        // =====================================================
        // 2. CẤU HÌNH DATAGRIDVIEW HOÀN TOÀN BẰNG CODE
        // =====================================================
        private void ConfigureGrid()
        {
            dgvDevices.AutoGenerateColumns = false;          // BẮT BUỘC: tự tạo cột bằng code
            dgvDevices.AllowUserToAddRows = false;
            dgvDevices.AllowUserToDeleteRows = false;
            dgvDevices.ReadOnly = true;                      // không cho sửa trực tiếp
            dgvDevices.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDevices.MultiSelect = false;
            dgvDevices.RowHeadersVisible = false;
            dgvDevices.BackgroundColor = Color.White;
            dgvDevices.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvDevices.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvDevices.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 252);

            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
            { Name = "colId", HeaderText = "Mã TB", DataPropertyName = nameof(Device.Id), FillWeight = 12 });

            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
            { Name = "colName", HeaderText = "Tên thiết bị", DataPropertyName = nameof(Device.Name), FillWeight = 38 });

            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
            { Name = "colCategory", HeaderText = "Loại", DataPropertyName = nameof(Device.Category), FillWeight = 20 });

            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colPrice",
                HeaderText = "Đơn giá",
                DataPropertyName = nameof(Device.Price),
                FillWeight = 20,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "#,##0 \"đ\"",                  // định dạng tiền tệ
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            });

            dgvDevices.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colQty",
                HeaderText = "Tồn kho",
                DataPropertyName = nameof(Device.Quantity),
                FillWeight = 10,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });
        }

        private void SeedData()
        {
            _devices.Add(new Device { Id = "TB001", Name = "iPhone 15 Pro", Category = "Điện thoại", Price = 28990000, Quantity = 15 });
            _devices.Add(new Device { Id = "TB002", Name = "Dell XPS 13", Category = "Laptop", Price = 32500000, Quantity = 7 });
            _devices.Add(new Device { Id = "TB003", Name = "Tai nghe Sony WH-1000XM5", Category = "Âm thanh", Price = 7490000, Quantity = 22 });
        }

        private void BindData()
        {
            _bs.DataSource = _devices;       // BindingSource bọc BindingList<Device>
            dgvDevices.DataSource = _bs;     // Grid nối với BindingSource
        }

        // =====================================================
        // 3. VALIDATION + ERRORPROVIDER
        // =====================================================
        private bool ValidateInput(out decimal price)
        {
            _err.Clear();
            Control firstInvalid = null;

            if (string.IsNullOrWhiteSpace(txtDeviceName.Text))
            {
                _err.SetError(txtDeviceName, "Tên thiết bị không được để trống.");
                firstInvalid = firstInvalid ?? txtDeviceName;
            }

            if (cboCategory.SelectedIndex < 0)
            {
                _err.SetError(cboCategory, "Vui lòng chọn loại thiết bị.");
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

        // =====================================================
        // 4. CÁC CHỨC NĂNG
        // =====================================================
        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput(out decimal price)) return;

            var device = new Device
            {
                Id = txtDeviceId.Text,
                Name = txtDeviceName.Text.Trim(),
                Category = cboCategory.Text,
                Price = price,
                Quantity = (int)numQuantity.Value
            };

            _devices.Add(device);   // Grid tự hiện dòng mới, KHÔNG cần nạp lại dữ liệu

            if (dgvDevices.RowCount > 0)
                dgvDevices.FirstDisplayedScrollingRowIndex = dgvDevices.RowCount - 1;

            ClearForm();
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (_selected == null)
            {
                MessageBox.Show("Hãy chọn một dòng trên danh sách để cập nhật.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!ValidateInput(out decimal price)) return;

            // Gán lại thuộc tính -> INotifyPropertyChanged -> Grid tự cập nhật
            _selected.Name = txtDeviceName.Text.Trim();
            _selected.Category = cboCategory.Text;
            _selected.Price = price;
            _selected.Quantity = (int)numQuantity.Value;
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (_selected == null)
            {
                MessageBox.Show("Hãy chọn một dòng trên danh sách để xóa.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var result = MessageBox.Show($"Bạn có chắc muốn xóa thiết bị \"{_selected.Name}\"?",
                "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes) return;

            _devices.Remove(_selected);
            ClearForm();
        }

        // Click dòng trên Grid -> đổ ngược lên các control
        private void dgvDevices_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvDevices.SelectedRows.Count == 0)
            {
                _selected = null;
                btnUpdate.Enabled = btnDelete.Enabled = false;
                return;
            }

            var d = dgvDevices.SelectedRows[0].DataBoundItem as Device;
            if (d == null) return;

            _selected = d;
            txtDeviceId.Text = d.Id;
            txtDeviceName.Text = d.Name;
            cboCategory.SelectedIndex = cboCategory.Items.IndexOf(d.Category);
            txtPrice.Text = d.Price.ToString("0.##", CultureInfo.CurrentCulture);
            numQuantity.Value = Math.Min(Math.Max(d.Quantity, (int)numQuantity.Minimum), (int)numQuantity.Maximum);

            _err.Clear();
            btnUpdate.Enabled = btnDelete.Enabled = true;
        }

        private void ClearForm()
        {
            _err.Clear();
            txtDeviceId.Text = NextId();
            txtDeviceName.Clear();
            cboCategory.SelectedIndex = -1;
            txtPrice.Clear();
            numQuantity.Value = 0;

            dgvDevices.ClearSelection();
            _selected = null;
            btnUpdate.Enabled = btnDelete.Enabled = false;
            txtDeviceName.Focus();
        }

        /// <summary>Sinh mã tự động: TB + (số lớn nhất hiện có + 1)</summary>
        private string NextId()
        {
            int max = 0;
            foreach (var d in _devices)
            {
                string digits = new string(d.Id.Where(char.IsDigit).ToArray());
                if (int.TryParse(digits, out int n) && n > max) max = n;
            }
            return $"TB{max + 1:D3}";
        }
    }
}
