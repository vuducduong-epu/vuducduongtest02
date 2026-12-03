using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Bai3_MdiSieuThi
{
    public class StockMovement
    {
        public DateTime Time { get; set; }
        public string ProductName { get; set; }
        public string Type { get; set; }       // "Nhập" / "Xuất"
        public int Quantity { get; set; }
    }

    /// <summary>Form con phụ - Quản lý nhập xuất kho (đơn giản)</summary>
    public class frmStockMovement : Form
    {
        private readonly BindingList<StockMovement> _list = new BindingList<StockMovement>();
        private readonly ErrorProvider _err = new ErrorProvider();
        private TextBox txtProduct;
        private ComboBox cboType;
        private NumericUpDown numQty;
        private Button btnAdd;
        private DataGridView dgv;
        private Label lblSummary;

        public frmStockMovement()
        {
            Text = "Quản lý Nhập xuất";
            ClientSize = new Size(760, 460);
            Font = new Font("Segoe UI", 10F);

            var pnl = new Panel { Dock = DockStyle.Top, Height = 60 };
            txtProduct = new TextBox { Location = new Point(110, 16), Width = 220 };
            cboType = new ComboBox { Location = new Point(400, 16), Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
            cboType.Items.AddRange(new object[] { "Nhập", "Xuất" });
            cboType.SelectedIndex = 0;
            numQty = new NumericUpDown { Location = new Point(560, 16), Width = 80, Minimum = 0, Maximum = 100000, Value = 1 };
            btnAdd = new Button { Text = "Ghi nhận", Location = new Point(655, 12), Size = new Size(90, 34) };
            pnl.Controls.AddRange(new Control[]
            {
                new Label { Text = "Sản phẩm:", Location = new Point(15, 20), AutoSize = true }, txtProduct,
                new Label { Text = "Loại:", Location = new Point(350, 20), AutoSize = true }, cboType,
                new Label { Text = "SL:", Location = new Point(520, 20), AutoSize = true }, numQty,
                btnAdd
            });

            lblSummary = new Label { Dock = DockStyle.Bottom, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };

            dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                ReadOnly = true,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Thời gian",
                DataPropertyName = nameof(StockMovement.Time),
                DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy HH:mm:ss" }
            });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sản phẩm", DataPropertyName = nameof(StockMovement.ProductName), FillWeight = 150 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Loại", DataPropertyName = nameof(StockMovement.Type), FillWeight = 50 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Số lượng", DataPropertyName = nameof(StockMovement.Quantity), FillWeight = 50 });
            dgv.DataSource = new BindingSource { DataSource = _list };

            Controls.Add(dgv);
            Controls.Add(lblSummary);
            Controls.Add(pnl);

            _err.BlinkStyle = ErrorBlinkStyle.NeverBlink;
            btnAdd.Click += btnAdd_Click;
            UpdateSummary();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            _err.Clear();
            bool ok = true;
            if (string.IsNullOrWhiteSpace(txtProduct.Text)) { _err.SetError(txtProduct, "Nhập tên sản phẩm."); ok = false; }
            if (numQty.Value <= 0) { _err.SetError(numQty, "Số lượng phải lớn hơn 0."); ok = false; }
            if (!ok) return;

            _list.Insert(0, new StockMovement
            {
                Time = DateTime.Now,
                ProductName = txtProduct.Text.Trim(),
                Type = cboType.Text,
                Quantity = (int)numQty.Value
            });
            txtProduct.Clear();
            numQty.Value = 1;
            txtProduct.Focus();
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            int nhap = _list.Where(x => x.Type == "Nhập").Sum(x => x.Quantity);
            int xuat = _list.Where(x => x.Type == "Xuất").Sum(x => x.Quantity);
            lblSummary.Text = $"Tổng nhập: {nhap:N0}   |   Tổng xuất: {xuat:N0}   |   Chênh lệch: {nhap - xuat:N0}";
        }
    }
}
