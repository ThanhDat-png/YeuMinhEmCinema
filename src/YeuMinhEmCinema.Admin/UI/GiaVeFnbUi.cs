using System.Data;

namespace YeuMinhEmCinema.Admin;

internal static class GiaVeFnbUi
{
    /// <summary>
    /// Tạo ô nhập giá nguyên đồng, giới hạn từ 1 đến một tỷ và bước tăng 1.000 cho giá vé, bắp nước.
    /// </summary>
    /// <returns>NumericUpDown có giá trị mặc định 80.000.</returns>
    internal static NumericUpDown Gia()
    {
        return new()
        {
            Minimum = 1,
            Maximum = 1000000000,
            Value = 80000,
            DecimalPlaces = 0,
            ThousandsSeparator = true,
            Increment = 1000,
            Width = 210
        };
    }

    /// <summary>
    /// Đặt nhãn cột giá vé, bắp nước, ẩn mã phụ và phiên bản, định dạng ngày và đơn giá trên bảng.
    /// </summary>
    /// <param name="g">Bảng giao diện cần gắn dữ liệu, định dạng, lấy dòng hoặc xuất dữ liệu.</param>
    internal static void DinhDang(DataGridView g)
    {
        var map = new Dictionary<string, string>
        {
            ["MaGiaVe"] = "Mã giá",
            ["TenLoai"] = "Loại ghế",
            ["DinhDang"] = "Định dạng",
            ["LoaiNgay"] = "Loại ngày",
            ["TuNgay"] = "Từ ngày",
            ["DenNgay"] = "Đến ngày",
            ["DonGia"] = "Đơn giá (đ)",
            ["DangApDung"] = "Đang bật",
            ["MaSanPham"] = "Mã SP",
            ["MaHang"] = "Mã hàng",
            ["TenSanPham"] = "Tên sản phẩm",
            ["Nhom"] = "Nhóm",
            ["KichCo"] = "Kích cỡ",
            ["DangBan"] = "Bật bán",
            ["CoTheBan"] = "Có thể bán",
            ["TinhTrang"] = "Tình trạng",
            ["SoLuong"] = "Số lượng"
        };

        foreach (DataGridViewColumn c in g.Columns)
        {
            if (map.TryGetValue(c.Name, out var text))
                c.HeaderText = text;

            if (c.Name is "MaLoaiGhe" or "PhienBan" or "MaThanhPhan")
                c.Visible = false;

            if (c.ValueType == typeof(DateTime))
                c.DefaultCellStyle.Format = "dd/MM/yyyy";

            if (c.Name == "DonGia")
                c.DefaultCellStyle.Format = "N0";
        }
    }

    /// <summary>
    /// Hiển thị lỗi nghiệp vụ SQL của giá vé, bắp nước; lỗi khác được ghi log kỹ thuật và hiện hướng dẫn kiểm tra kết nối, script.
    /// </summary>
    /// <param name="ex">Ngoại lệ cần ghi nhận và chuyển thành thông báo giao diện.</param>
    /// <param name="owner">Cửa sổ cha của hộp thoại thông báo hoặc chọn file, có thể null nếu không chỉ định.</param>
    internal static void Loi(Exception ex, IWin32Window owner)
    {
        if (ex is Microsoft.Data.SqlClient.SqlException s && s.Number >= 50000)
            MessageBox.Show(owner, s.Message, "Giá vé & F&B", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        else
        {
            try
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "YeuMinhEmCinema",
                    "Logs");
                Directory.CreateDirectory(dir);
                File.AppendAllText(
                    Path.Combine(dir, "gia-ve-fnb.log"),
                    $"{DateTime.Now:O} {ex.GetType().Name} SQL={(ex as Microsoft.Data.SqlClient.SqlException)?.Number} {ex.StackTrace}\n");
            }
            catch
            {
                System.Diagnostics.Trace.WriteLine("Không ghi được log Giá vé & F&B.");
            }

            MessageBox.Show(
                owner,
                "Không hoàn tất thao tác. Kiểm tra kết nối và đã chạy script 09_GiaVe_Fnb.sql. Chi tiết kỹ thuật được ghi vào log.",
                "Giá vé & F&B",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Tạo nhãn ghi chú tự xuống dòng theo chiều rộng tối đa cho các form giá vé, bắp nước.
    /// </summary>
    /// <param name="text">Nội dung chữ cần hiển thị trên nút, nhãn hoặc thông báo của chức năng.</param>
    /// <returns>Control nhãn đã đặt nội dung và khoảng đệm.</returns>
    internal static Control GhiChu(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(600, 0),
            Padding = new Padding(6)
        };
    }

    /// <summary>
    /// Xuất các ô đã định dạng của cột đang hiện sang CSV qua CsvUtility, theo thứ tự hiển thị và tên file được chọn.
    /// </summary>
    /// <param name="g">Bảng giao diện cần gắn dữ liệu, định dạng, lấy dòng hoặc xuất dữ liệu.</param>
    /// <param name="owner">Cửa sổ cha của hộp thoại thông báo hoặc chọn file, có thể null nếu không chỉ định.</param>
    /// <param name="ten">Tiền tố tên file CSV được đề xuất cho người dùng.</param>
    internal static void Xuat(DataGridView g, IWin32Window owner, string ten)
    {
        if (g.Rows.Count == 0)
        {
            MessageBox.Show(owner, "Không có dữ liệu để xuất.");

            return;
        }

        using var f = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"{ten}-{DateTime.Now:yyyyMMdd-HHmm}.csv",
            DefaultExt = "csv",
            AddExtension = true
        };

        if (f.ShowDialog(owner) != DialogResult.OK)
            return;

        try
        {
            var cols = g.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
            var dt = new DataTable();

            foreach (var c in cols)
                dt.Columns.Add(c.HeaderText);

            foreach (DataGridViewRow row in g.Rows)
                dt.Rows.Add(cols.Select(c => row.Cells[c.Index].FormattedValue?.ToString() ?? "").Cast<object>().ToArray());

            CsvUtility.Ghi(f.FileName, dt);
            MessageBox.Show(owner, "Đã xuất danh sách đang hiển thị.");
        }
        catch (Exception ex)
        {
            Loi(ex, owner);
        }
    }
}
