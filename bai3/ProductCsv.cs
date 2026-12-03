using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Bai3_MdiSieuThi
{
    /// <summary>Đọc / ghi CSV (phân cách bằng dấu chấm phẩy, mở trực tiếp được bằng Excel Việt Nam)</summary>
    public static class ProductCsv
    {
        private const string Sep = ";";

        public static void Export(string path, IEnumerable<Product> items)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(Sep, "Id", "Name", "Category", "Price", "Quantity", "ImagePath"));
            foreach (var p in items)
            {
                sb.AppendLine(string.Join(Sep,
                    Escape(p.Id),
                    Escape(p.Name),
                    Escape(p.Category),
                    p.Price.ToString(CultureInfo.InvariantCulture),
                    p.Quantity.ToString(CultureInfo.InvariantCulture),
                    Escape(p.ImagePath)));
            }
            // UTF-8 có BOM để Excel hiển thị đúng tiếng Việt
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        public static List<Product> Import(string path, out int skipped)
        {
            skipped = 0;
            var result = new List<Product>();
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length == 0) return result;

            char sep = lines[0].Contains(";") ? ';' : ',';

            for (int i = 1; i < lines.Length; i++)   // dòng 0 là header
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;

                List<string> f = SplitLine(lines[i], sep);
                if (f.Count < 5) { skipped++; continue; }

                if (!decimal.TryParse(f[3].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price) || price < 0)
                { skipped++; continue; }

                if (!int.TryParse(f[4].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int qty) || qty < 0)
                { skipped++; continue; }

                result.Add(new Product
                {
                    Id = f[0].Trim(),
                    Name = f[1].Trim(),
                    Category = f[2].Trim(),
                    Price = price,
                    Quantity = qty,
                    ImagePath = f.Count > 5 ? f[5].Trim() : ""
                });
            }
            return result;
        }

        private static string Escape(string s)
        {
            if (s == null) s = "";
            if (s.IndexOfAny(new[] { ';', ',', '"', '\r', '\n' }) >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private static List<string> SplitLine(string line, char sep)
        {
            var res = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else sb.Append(c);
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == sep) { res.Add(sb.ToString()); sb.Clear(); }
                    else sb.Append(c);
                }
            }
            res.Add(sb.ToString());
            return res;
        }
    }
}
