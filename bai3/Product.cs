using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace Bai3_MdiSieuThi
{
    public class Product : INotifyPropertyChanged
    {
        private string _id = "";
        private string _name = "";
        private string _category = "";
        private decimal _price;
        private int _quantity;
        private string _imagePath = "";

        public string Id { get => _id; set => SetField(ref _id, value); }
        public string Name { get => _name; set => SetField(ref _name, value); }
        public string Category { get => _category; set => SetField(ref _category, value); }
        public decimal Price { get => _price; set => SetField(ref _price, value); }
        public int Quantity { get => _quantity; set => SetField(ref _quantity, value); }

        /// <summary>Đường dẫn file ảnh (chỉ lưu đường dẫn, không lưu ảnh vào đối tượng)</summary>
        public string ImagePath
        {
            get => _imagePath;
            set
            {
                if (_imagePath == value) return;
                _imagePath = value ?? "";
                OnChanged(nameof(ImagePath));
                OnChanged(nameof(ImageFileName));
            }
        }

        /// <summary>Tên file ảnh - dùng để hiển thị trên Grid</summary>
        public string ImageFileName => string.IsNullOrEmpty(_imagePath) ? "" : Path.GetFileName(_imagePath);

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));

        private void SetField<T>(ref T field, T value, [CallerMemberName] string prop = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;
            OnChanged(prop);
        }
    }
}
