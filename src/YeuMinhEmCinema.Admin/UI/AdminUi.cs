using System.Data;
using System.Globalization;

namespace YeuMinhEmCinema.Admin;

internal static class AdminUi
{
    internal static Color Primary = AdminTheme.Primary;
    // Callback nhấp dùng Guard để chuyển ngoại lệ của action thành thông báo.
    /// <summary>
    /// Tạo nút Admin và bọc thao tác nhấp bằng Guard để hiển thị lỗi nhất quán.
    /// </summary>
    /// <param name="text">Nội dung chữ cần hiển thị trên nút, nhãn hoặc thông báo của chức năng.</param>
    /// <param name="action">Thao tác cần chạy khi người dùng kích hoạt chức năng.</param>
    /// <returns>Nút đã gắn thao tác có xử lý ngoại lệ.</returns>
    internal static Button Button(string text, Action action)
    {
        return MakeButton(text, (_, _) => Guard(action));
    }

    /// <summary>
    /// Tạo nút theo kích thước, màu mặc định và gắn EventHandler cho sự kiện Click.
    /// </summary>
    /// <param name="text">Nội dung chữ cần hiển thị trên nút, nhãn hoặc thông báo của chức năng.</param>
    /// <param name="h">Hàm xử lý sự kiện Click được gắn cho nút.</param>
    /// <returns>Nút sẵn sàng thêm vào bố cục.</returns>
    private static Button MakeButton(string text, EventHandler h)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(95, 34),
            Margin = new Padding(4),
            FlatStyle = FlatStyle.Flat,
            BackColor = Primary,
            ForeColor = Color.White
        };
        b.Click += h;

        return b;
    }

    /// <summary>
    /// Thực hiện thao tác giao diện và chuyển ngoại lệ qua Db.Error để hiển thị hộp thông báo.
    /// </summary>
    /// <param name="action">Thao tác cần chạy khi người dùng kích hoạt chức năng.</param>
    internal static void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            MessageBox.Show(Db.Error(ex), "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Hiện hộp thoại Yes/No để xác nhận thao tác trên Admin.
    /// </summary>
    /// <param name="text">Nội dung chữ cần hiển thị trên nút, nhãn hoặc thông báo của chức năng.</param>
    /// <returns>True khi người dùng chọn Yes.</returns>
    internal static bool Confirm(string text)
    {
        return MessageBox.Show(text, "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    /// <summary>
    /// Tạo bảng chỉ đọc, chọn toàn dòng và tự sinh cột cho các màn hình dữ liệu Admin.
    /// </summary>
    /// <returns>DataGridView với cấu hình dùng chung.</returns>
    internal static DataGridView Grid()
    {
        return new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            AutoGenerateColumns = true
        };
    }

    /// <summary>
    /// Gắn DataTable bằng BindTable, đặt nhãn cột quen dùng, ẩn dữ liệu nhạy cảm và định dạng số, ngày.
    /// </summary>
    /// <param name="g">Bảng giao diện cần gắn dữ liệu, định dạng, lấy dòng hoặc xuất dữ liệu.</param>
    /// <param name="t">Bảng dữ liệu dùng để gắn vào control.</param>
    internal static void Bind(DataGridView g, DataTable t)
    {
        BindTable(g, t);
        var names = new Dictionary<string, string>
        {
            {
                "MaDonHang",
                "Mã đơn"
            },
            {
                "TenPhim",
                "Tên phim"
            },
            {
                "TenRap",
                "Rạp"
            },
            {
                "TenPhong",
                "Phòng"
            },
            {
                "HoTen",
                "Họ tên"
            },
            {
                "TrangThai",
                "Trạng thái"
            },
            {
                "TongTien",
                "Tổng tiền (đ)"
            },
            {
                "NhanGhe",
                "Ghế"
            },
            {
                "DienThoai",
                "Điện thoại"
            },
            {
                "TenDangNhap",
                "Tên đăng nhập"
            },
            {
                "MaTaiKhoan",
                "Mã tài khoản"
            },
            {
                "MaNhanVien",
                "Mã nhân viên"
            },
            {
                "MaKhachHang",
                "Mã khách"
            },
            {
                "GioBatDau",
                "Giờ chiếu (VN)"
            },
            {
                "NgayTaoUtc",
                "Tạo lúc (UTC)"
            },
            {
                "TenSanPham",
                "Sản phẩm"
            },
            {
                "DonGia",
                "Đơn giá (đ)"
            },
            {
                "SoLuong",
                "Số lượng"
            },
            {
                "MaVe",
                "Mã vé / QR"
            }
        };

        foreach (DataGridViewColumn c in g.Columns)
        {
            if (names.TryGetValue(c.Name, out var title))
                c.HeaderText = title;

            if (c.Name.Contains("PhienBan") || c.Name is "MatKhauHash")
                c.Visible = false;

            if (c.ValueType == typeof(decimal))
                c.DefaultCellStyle.Format = "N0";

            if (c.ValueType == typeof(DateTime))
                c.DefaultCellStyle.Format = c.Name is "TuNgay" or "DenNgay" or "NgaySinh" or "NgayKhoiChieu" ? "dd/MM/yyyy" : "dd/MM/yyyy HH:mm";
        }
    }

    // rowversion is binary concurrency data, never an image; keep it in the DataRow only.
    /// <summary>
    /// Tạo lại các cột theo kiểu DataColumn trước khi gắn bảng; bỏ cột byte, phiên bản và hash mật khẩu để không hiện dữ liệu kỹ thuật.
    /// </summary>
    /// <param name="g">Bảng giao diện cần gắn dữ liệu, định dạng, lấy dòng hoặc xuất dữ liệu.</param>
    /// <param name="t">Bảng dữ liệu dùng để gắn vào control.</param>
    internal static void BindTable(DataGridView g, DataTable t)
    {
        g.DataSource = null;
        g.AutoGenerateColumns = false;
        g.Columns.Clear();

        foreach (DataColumn c in t.Columns)
        {
            if (c.DataType == typeof(byte[]) || c.ColumnName.Contains("PhienBan") || c.ColumnName == "MatKhauHash")
                continue;

            DataGridViewColumn column = c.DataType == typeof(bool) ? new DataGridViewCheckBoxColumn() : new DataGridViewTextBoxColumn();
            column.Name = c.ColumnName;
            column.DataPropertyName = c.ColumnName;
            column.HeaderText = c.ColumnName;
            column.ValueType = c.DataType;
            g.Columns.Add(column);
        }

        g.DataSource = t;
    }

    /// <summary>
    /// Lấy DataRow tương ứng với dòng hiện tại cho các thao tác sửa, hủy hoặc xem chi tiết.
    /// </summary>
    /// <param name="g">Bảng giao diện cần gắn dữ liệu, định dạng, lấy dòng hoặc xuất dữ liệu.</param>
    /// <returns>Dòng đang chọn; ném ngoại lệ nếu chưa chọn dòng dữ liệu.</returns>
    internal static DataRow Row(DataGridView g)
    {
        return (g.CurrentRow?.DataBoundItem as DataRowView)?.Row ?? throw new ArgumentException("Chọn một dòng trong bảng trước.");
    }

    /// <summary>
    /// Tạo hộp chọn dạng danh sách cố định dùng trên các bộ lọc và hộp thoại Admin.
    /// </summary>
    /// <returns>ComboBox với kích thước, lề mặc định.</returns>
    internal static ComboBox Combo()
    {
        return new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 230,
            Margin = new Padding(5)
        };
    }

    /// <summary>
    /// Gắn bảng vào ComboBox và chỉ định cột mã cùng cột hiển thị.
    /// </summary>
    /// <param name="c">ComboBox cần gắn dữ liệu.</param>
    /// <param name="t">Bảng dữ liệu dùng để gắn vào control.</param>
    /// <param name="value">Tên cột chứa mã lựa chọn.</param>
    /// <param name="display">Tên cột chứa nhãn hiển thị trong ComboBox.</param>
    internal static void Bind(ComboBox c, DataTable t, string value, string display)
    {
        c.DataSource = null;
        c.ValueMember = value;
        c.DisplayMember = display;
        c.DataSource = t;
    }

    /// <summary>
    /// Đọc mã số nguyên đang chọn trong ComboBox trước khi gọi thao tác dữ liệu.
    /// </summary>
    /// <param name="c">ComboBox cần đọc mã đang chọn.</param>
    /// <returns>Mã đã chọn; ném ngoại lệ nếu lựa chọn không phải số nguyên.</returns>
    internal static int Id(ComboBox c)
    {
        return c.SelectedValue is int n ? n : throw new ArgumentException("Chọn đủ thông tin từ danh sách.");
    }

    /// <summary>
    /// Tạo nhãn tự giãn với lề chuẩn để dùng cạnh ô nhập và bộ lọc.
    /// </summary>
    /// <param name="s">Nội dung chữ của nhãn.</param>
    /// <returns>Label chứa nội dung được truyền vào.</returns>
    internal static Label Label(string s)
    {
        return new()
        {
            Text = s,
            AutoSize = true,
            Margin = new Padding(6, 10, 2, 2)
        };
    }

    /// <summary>
    /// Tạo ô nhập có giới hạn ký tự và kích thước chuẩn cho form Admin.
    /// </summary>
    /// <param name="max">Số ký tự tối đa cho ô nhập.</param>
    /// <returns>TextBox mới với MaxLength đã đặt.</returns>
    internal static TextBox Text(int max = 150)
    {
        return new()
        {
            Width = 230,
            MaxLength = max,
            Margin = new Padding(5)
        };
    }

    /// <summary>
    /// Xuất các cột đang hiện theo thứ tự trên bảng và dữ liệu DefaultView sang CSV qua CsvUtility; hỏi vị trí lưu trước khi ghi.
    /// </summary>
    /// <param name="g">Bảng giao diện cần gắn dữ liệu, định dạng, lấy dòng hoặc xuất dữ liệu.</param>
    internal static void Export(DataGridView g)
    {
        if (g.DataSource is not DataTable t)
            throw new ArgumentException("Chưa có dữ liệu để xuất.");

        using var d = new SaveFileDialog
        {
            Filter = "CSV UTF-8|*.csv",
            FileName = $"Cinema-{DateTime.Now:yyyyMMdd-HHmm}.csv"
        };

        if (d.ShowDialog() == DialogResult.OK)
        {
            var columns = g.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible
                && t.Columns.Contains(c.DataPropertyName)).OrderBy(c => c.DisplayIndex).Select(c => c.DataPropertyName).Distinct().ToArray();

            if (columns.Length == 0)
                throw new ArgumentException("Không có cột dữ liệu đang hiển thị để xuất.");

            CsvUtility.Ghi(d.FileName, t.DefaultView.ToTable(false, columns));
        }
    }

    /// <summary>
    /// Tạo cửa sổ cơ bản dùng cho xem chi tiết với tiêu đề, kích thước và khả năng cuộn mặc định.
    /// </summary>
    /// <param name="title">Tiêu đề cửa sổ hoặc trang dữ liệu.</param>
    /// <returns>Form chưa hiển thị để nơi gọi thêm nội dung.</returns>
    internal static Form Dialog(string title)
    {
        return new()
        {
            Text = title,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(600, 540),
            MinimumSize = new Size(500, 400),
            Font = new Font("Segoe UI", 10),
            AutoScroll = true
        };
    }
}

internal sealed class EditDialog : Form
{
    private readonly FlowLayoutPanel body = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
        Padding = new Padding(20)
    };
    /// <summary>
    /// Khởi tạo hộp thoại nhập liệu dùng chung và thêm vùng chứa các trường.
    /// </summary>
    /// <param name="title">Tiêu đề cửa sổ hoặc trang dữ liệu.</param>
    internal EditDialog(string title)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(510, 570);
        Font = new Font("Segoe UI", 10);
        Controls.Add(body);
    }

    /// <summary>
    /// Thêm nhãn và control nhập liệu vào hộp thoại, đặt chiều rộng dùng chung.
    /// </summary>
    /// <param name="label">Nhãn hiển thị cạnh trường nhập hoặc trên nút.</param>
    /// <param name="c">Control nhập liệu cần thêm vào hộp thoại.</param>
    /// <typeparam name="T">Kiểu control nhập liệu kế thừa Control, được giữ nguyên khi trả về.</typeparam>
    /// <returns>Chính control được thêm để nơi gọi đọc hoặc cấu hình tiếp.</returns>
    internal T Field<T>(string label, T c)
    where T : Control
    {
        body.Controls.Add(AdminUi.Label(label));
        c.Width = 430;
        body.Controls.Add(c);

        return c;
    }

    /// <summary>
    /// Tạo ô nhập văn bản có giá trị ban đầu và giới hạn ký tự rồi thêm vào hộp thoại qua Field.
    /// </summary>
    /// <param name="label">Nhãn hiển thị cạnh trường nhập hoặc trên nút.</param>
    /// <param name="value">Nội dung ban đầu của ô nhập.</param>
    /// <param name="max">Số ký tự tối đa cho ô nhập.</param>
    /// <returns>TextBox đã thêm vào vùng nội dung.</returns>
    internal TextBox TextField(string label, string value = "", int max = 150)
    {
        var t = AdminUi.Text(max);
        t.Text = value;

        return Field(label, t);
    }

    // Callback lưu chỉ trả OK và đóng sau khi save thành công.
    /// <summary>
    /// Thêm nút lưu; khi bấm, chạy công việc lưu và chỉ trả OK, đóng hộp thoại sau khi công việc hoàn tất.
    /// </summary>
    /// <param name="save">Công việc kiểm tra, ghi dữ liệu cần hoàn tất trước khi đóng hộp thoại với OK.</param>
    internal void Save(Action save)
    {
        body.Controls.Add(
            AdminUi.Button(
                "Lưu",
                () =>
                {
                    save();
                    DialogResult = DialogResult.OK;
                    Close();
                }));
    }
}

public abstract class DataPage : UserControl
{
    protected readonly FlowLayoutPanel Bar = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = true,
        WrapContents = true,
        Padding = new Padding(8)
    };
    protected readonly DataGridView Grid = AdminUi.Grid();
    protected readonly TableLayoutPanel PageLayout = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = 3
    };
    private bool busy;
    /// <summary>
    /// Tạo bố cục trang dữ liệu gồm tiêu đề, thanh thao tác và bảng, dùng làm nền cho các UserControl nghiệp vụ.
    /// </summary>
    /// <param name="title">Tiêu đề cửa sổ hoặc trang dữ liệu.</param>
    protected DataPage(string title)
    {
        Dock = DockStyle.Fill;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.White;
        PageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        PageLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        PageLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        PageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        PageLayout.Controls.Add(
            new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 9, 0, 0)
            },
            0,
            0);
        PageLayout.Controls.Add(Bar, 0, 1);
        PageLayout.Controls.Add(Grid, 0, 2);
        Controls.Add(PageLayout);
    }

    // Callback thao tác trang chuyển công việc sang Run để ngăn chạy chồng.
    /// <summary>
    /// Thêm nút chức năng vào trang dữ liệu, bọc thao tác bằng Run và bật nút theo quyền nếu có yêu cầu.
    /// </summary>
    /// <param name="text">Nội dung chữ cần hiển thị trên nút, nhãn hoặc thông báo của chức năng.</param>
    /// <param name="action">Thao tác cần chạy khi người dùng kích hoạt chức năng.</param>
    /// <param name="right">Mã quyền cần kiểm tra; null ở nút thao tác nếu không yêu cầu kiểm tra thêm.</param>
    protected void Action(string text, Action action, string? right = null)
    {
        var b = AdminUi.Button(text, () => Run(action));

        if (right != null)
            b.Enabled = Db.Has(right);

        Bar.Controls.Add(b);
    }

    /// <summary>
    /// Ngăn thao tác chồng nhau bằng cờ busy, bật con trỏ chờ và gọi Guard; luôn khôi phục trạng thái khi kết thúc.
    /// </summary>
    /// <param name="action">Thao tác cần chạy khi người dùng kích hoạt chức năng.</param>
    protected void Run(Action action)
    {
        if (busy)
            return;

        busy = true;
        UseWaitCursor = true;

        try
        {
            AdminUi.Guard(action);
        }
        finally
        {
            UseWaitCursor = false;
            busy = false;
        }
    }

    // Nhấp xuất CSV dùng AdminUi.Export với bảng hiện tại.
    /// <summary>
    /// Thêm hai thao tác chuẩn: tải lại dữ liệu theo callback và xuất bảng hiện tại thành CSV.
    /// </summary>
    /// <param name="reload">Hàm đọc lại dữ liệu của trang hiện tại.</param>
    protected void StandardActions(Action reload)
    {
        Action("Tải lại", reload);
        Action("Xuất CSV", () => AdminUi.Export(Grid));
    }
}
