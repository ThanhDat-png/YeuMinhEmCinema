using System.Data;
using Microsoft.Data.SqlClient;

namespace YeuMinhEmCinema.Admin;

internal static class LichChieuUi
{
    /// <summary>
    /// Tạo hộp chọn cố định cho bộ lọc hoặc form lịch chiếu.
    /// </summary>
    /// <param name="width">Chiều rộng hộp chọn tính bằng pixel.</param>
    /// <returns>ComboBox có chiều rộng được yêu cầu.</returns>
    public static ComboBox Combo(int width = 230)
    {
        return new()
        {
            Width = width,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
    }

    /// <summary>
    /// Tạo ô chọn ngày dùng định dạng dd/MM/yyyy cho màn hình lịch chiếu.
    /// </summary>
    /// <returns>DateTimePicker đã định dạng ngày.</returns>
    public static DateTimePicker Ngay()
    {
        return new()
        {
            Width = 145,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd/MM/yyyy"
        };
    }

    /// <summary>
    /// Tạo nút lịch chiếu, phân biệt màu thao tác chính và gắn hàm xử lý Click.
    /// </summary>
    /// <param name="text">Nội dung chữ cần hiển thị trên nút, nhãn hoặc thông báo của chức năng.</param>
    /// <param name="click">Hàm xử lý sự kiện Click được gắn cho nút.</param>
    /// <param name="chinh">True để nút dùng màu thao tác chính.</param>
    /// <returns>Button đã gắn sự kiện nhấp.</returns>
    public static Button Nut(string text, EventHandler click, bool chinh = false)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(8, 5, 8, 5),
            BackColor = chinh ? Color.FromArgb(211, 47, 47) : Color.FromArgb(51, 65, 85),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Margin = new Padding(4)
        };
        b.Click += click;

        return b;
    }

    /// <summary>
    /// Gom nhãn và control thành một nhóm dọc để bố trí các trường lịch chiếu.
    /// </summary>
    /// <param name="ten">Nhãn mô tả trường nhập.</param>
    /// <param name="c">Control nhập hoặc chọn đặt dưới nhãn.</param>
    /// <returns>Panel chứa nhãn ở trên và control ở dưới.</returns>
    public static Control Nhom(string ten, Control c)
    {
        var p = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Margin = new Padding(4, 4, 10, 8)
        };
        p.Controls.Add(new Label
        {
            Text = ten,
            AutoSize = true
        });
        p.Controls.Add(c);

        return p;
    }

    /// <summary>
    /// Sao chép bảng để gắn ComboBox, có thể chèn lựa chọn đầu mang mã 0 rồi chọn dòng đầu nếu có dữ liệu.
    /// </summary>
    /// <param name="cbo">ComboBox cần nạp dữ liệu.</param>
    /// <param name="dt">Bảng nguồn được sao chép trước khi thêm lựa chọn đầu.</param>
    /// <param name="ma">Tên cột chứa mã.</param>
    /// <param name="ten">Tên cột chứa nhãn hiển thị.</param>
    /// <param name="dau">Nhãn lựa chọn đầu mang mã 0; null để không thêm dòng này.</param>
    public static void Gan(ComboBox cbo, DataTable dt, string ma, string ten, string? dau = null)
    {
        cbo.DataSource = null;
        cbo.DisplayMember = ten;
        cbo.ValueMember = ma;
        var copy = dt.Copy();

        if (dau != null)
        {
            var row = copy.NewRow();
            row[ma] = 0;
            row[ten] = dau;
            copy.Rows.InsertAt(row, 0);
        }

        cbo.DataSource = copy;

        if (copy.Rows.Count > 0)
            cbo.SelectedIndex = 0;
    }

    /// <summary>
    /// Đọc mã đang chọn trong bộ lọc lịch, xem mã 0 hoặc lựa chọn không hợp lệ là chưa chọn.
    /// </summary>
    /// <param name="c">ComboBox cần đọc mã đang chọn.</param>
    /// <returns>Mã dương hoặc null.</returns>
    public static int? Ma(ComboBox c)
    {
        return c.SelectedValue is int n && n > 0 ? n : null;
    }

    /// <summary>
    /// Tạo bảng chỉ đọc, chọn toàn dòng cho danh sách lịch chiếu.
    /// </summary>
    /// <returns>DataGridView với cấu hình dùng chung của lịch chiếu.</returns>
    public static DataGridView Bang()
    {
        return new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None
        };
    }

    /// <summary>
    /// Đặt tiêu đề cột lịch chiếu, ẩn mã nội bộ và chữ ký sao chép, định dạng thời điểm và chiều cao dòng.
    /// </summary>
    /// <param name="g">Bảng giao diện cần gắn dữ liệu, định dạng, lấy dòng hoặc xuất dữ liệu.</param>
    public static void DinhDang(DataGridView g)
    {
        var ten = new Dictionary<string, string>
        {
            ["MaSuatChieu"] = "Mã suất",
            ["MaSuatNguon"] = "Mã nguồn",
            ["TenPhim"] = "Phim",
            ["TenRap"] = "Rạp",
            ["TenPhong"] = "Phòng",
            ["DinhDang"] = "Định dạng",
            ["GioBatDau"] = "Bắt đầu",
            ["GioKetThuc"] = "Kết thúc",
            ["PhutDonPhong"] = "Dọn phòng (phút)",
            ["GioSanSang"] = "Phòng sẵn sàng",
            ["TrangThai"] = "Trạng thái"
        };

        foreach (DataGridViewColumn c in g.Columns)
        {
            if (ten.TryGetValue(c.Name, out var t))
                c.HeaderText = t;

            if (c.Name is "MaPhim" or "MaPhong" or "MaRap" or "ChuKy")
                c.Visible = false;

            if (c.ValueType == typeof(DateTime))
                c.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
        }

        g.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
    }

    /// <summary>
    /// Hiển thị lỗi nghiệp vụ lịch chiếu hoặc hướng dẫn kiểm tra quyền, kết nối; ghi thông tin kỹ thuật vào lich-chieu.log khi có thể.
    /// </summary>
    /// <param name="ex">Ngoại lệ cần ghi nhận và chuyển thành thông báo giao diện.</param>
    /// <param name="owner">Cửa sổ cha của hộp thoại thông báo hoặc chọn file, có thể null nếu không chỉ định.</param>
    public static void Loi(Exception ex, IWin32Window? owner = null)
    {
        string msg;

        if (ex is SqlException sql && sql.Number >= 50000)
            msg = sql.Message;
        else
        {
            msg = ex is SqlException ? "Không thể truy cập dữ liệu. Kiểm tra kết nối và đã chạy script SQL 04–08." : "Thao tác chưa hoàn tất. Kiểm tra quyền truy cập và dữ liệu đầu vào.";

            try
            {
                var path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "YeuMinhEmCinema",
                    "Logs");
                Directory.CreateDirectory(path);
                // Không ghi câu SQL, chuỗi kết nối, hoặc dữ liệu khách hàng.
                File.AppendAllText(
                    Path.Combine(path, "lich-chieu.log"),
                    $"{DateTime.Now:O} {ex.GetType().Name} SQL={(ex as SqlException)?.Number} {ex.StackTrace}\n");
            }
            catch
            {
                System.Diagnostics.Trace.WriteLine("Không ghi được log lịch chiếu.");
            }
        }

        MessageBox.Show(owner, msg, "Thông báo lịch chiếu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
