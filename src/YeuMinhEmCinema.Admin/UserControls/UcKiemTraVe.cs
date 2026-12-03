using System.Data;

namespace YeuMinhEmCinema.Admin;

public partial class UcKiemTraVe : DataPage
{
    private readonly TextBox code = AdminUi.Text(100);
    private readonly ComboBox show = AdminUi.Combo();
    private readonly DateTimePicker day = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        Width = 125
    };
    private readonly Label status = new()
    {
        AutoSize = true,
        Padding = new Padding(5),
        Text = "Chọn suất trước khi kiểm vé."
    };
    private readonly Button lookup, confirm;
    /// <summary>
    /// Tạo màn hình soát vé với ngày, suất và mã GUID; gắn thao tác tra cứu, xác nhận vào rạp và làm mới kết quả khi đổi ngữ cảnh.
    /// </summary>
    public UcKiemTraVe() : base("Kiểm vé — chọn suất, quét QR hoặc dán mã vé")
    {
        show.Width = 580;
        show.AccessibleName = "Suất chiếu đang soát";
        show.DropDownWidth = 1000;
        day.AccessibleName = "Ngày soát vé";
        code.Width = 350;
        code.PlaceholderText = "Mã vé / QR (GUID)";
        code.AccessibleName = "Mã vé / QR";
        var context = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = true
        };
        context.Controls.AddRange(
            new Control[]
            {
                AdminUi.Label("Ngày"),
                day,
                AdminUi.Button("Tải suất", LoadShows),
                AdminUi.Label("Suất đang soát"),
                show
            });
        var inputs = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = true
        };
        // Nhấp tra cứu gọi Check(false), chỉ xem kết quả, chưa xác nhận vào rạp.
        lookup = AdminUi.Button("Tra cứu", () => Run(() => Check(false)));
        // Nhấp xác nhận hiện suất, phòng đang soát; chỉ gọi Check(true) sau khi đồng ý.
        confirm = AdminUi.Button(
            "Xác nhận vào rạp",
            () => Run(
                () =>
                {
                    var row = SelectedShow();

                    if (AdminUi.Confirm($"Xác nhận vào {row["TenRap"]} — {row["TenPhong"]}\n{show.Text}?"))
                        Check(true);
                }));
        inputs.Controls.AddRange(new Control[]
        {
            code,
            lookup,
            confirm
        });
        Bar.FlowDirection = FlowDirection.TopDown;
        Bar.WrapContents = false;
        Bar.Controls.AddRange(new Control[]
        {
            context,
            inputs,
            status
        });
        // Đổi suất soát xóa kết quả và cập nhật nút theo quyền.
        show.SelectedIndexChanged += (_, _) => ClearResult();
        // Đổi mã vé xóa bảng để không giữ kết quả của vé trước.
        code.TextChanged += (_, _) => Grid.DataSource = null;
        // Đổi ngày nạp lại danh sách suất được phép soát.
        day.ValueChanged += (_, _) => Run(LoadShows);
        // Nhấn Enter trong ô mã vé tra cứu Check(false), chưa xác nhận vào rạp.
        code.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Run(() => Check(false));
            }
        };
        // Khi mở kiểm vé, đọc suất soát của ngày đang chọn.
        Load += (_, _) => Run(LoadShows);
        ClearResult();
    }

    /// <summary>
    /// Đọc dòng suất đang chọn trước khi kiểm vé.
    /// </summary>
    /// <returns>Dòng suất; ném ngoại lệ nếu chưa chọn suất hợp lệ.</returns>
    private DataRow SelectedShow()
    {
        return (show.SelectedItem as DataRowView)?.Row ?? throw new ArgumentException("Chọn suất chiếu đang soát trước khi kiểm vé.");
    }

    /// <summary>
    /// Xóa kết quả kiểm vé, cập nhật nút tra cứu, xác nhận theo lựa chọn suất và quyền VE_KIEM_TRA.
    /// </summary>
    private void ClearResult()
    {
        Grid.DataSource = null;
        bool selected = show.SelectedItem is DataRowView;
        lookup.Enabled = confirm.Enabled = selected && Db.Has("VE_KIEM_TRA");
        status.Text = selected ? $"Đang soát: {show.Text}" : "Chọn suất trước khi kiểm vé. Danh sách gồm cả suất từ hôm trước còn chiếu trong ngày.";
    }

    /// <summary>
    /// Gọi sp_YMC_LaySuatSoatVe theo ngày, tạo nhãn suất kèm rạp, phòng, phim và yêu cầu người dùng chủ động chọn suất.
    /// </summary>
    private void LoadShows()
    {
        show.DataSource = null;
        ClearResult();
        var table = Db.Table("dbo.sp_YMC_LaySuatSoatVe", ("@NguoiThucHien", Db.Actor), ("@Ngay", day.Value.Date));
        table.Columns.Add("HienThi", typeof(string));

        foreach (DataRow row in table.Rows)
            row["HienThi"] = $"#{row["MaSuatChieu"]} • {row["TenRap"]} / {row["TenPhong"]} • {Convert.ToDateTime(row["GioBatDau"]):dd/MM HH:mm} • {row["TenPhim"]}";

        AdminUi.Bind(show, table, "MaSuatChieu", "HienThi");
        show.SelectedIndex = -1;
        ClearResult();

        if (table.Rows.Count == 0)
            status.Text = "Không có suất trong ngày thuộc phạm vi của bạn. Chọn ngày khác hoặc tải lại suất.";
    }

    /// <summary>
    /// Kiểm tra mã vé dạng GUID rồi gọi sp_YMC_KiemTraVe với suất, phòng và cờ xác nhận; xóa ô mã sau khi xác nhận thành công.
    /// </summary>
    /// <param name="confirmEntry">True để xác nhận vé vào rạp; false để chỉ tra cứu.</param>
    private void Check(bool confirmEntry)
    {
        Grid.DataSource = null;
        var row = SelectedShow();

        if (!Guid.TryParse(code.Text.Trim(), out var id))
            throw new ArgumentException("Mã QR/mã vé phải là GUID hợp lệ.");

        var table = Db.Table(
            "dbo.sp_YMC_KiemTraVe",
            ("@NguoiThucHien", Db.Actor),
            ("@MaVe", id),
            ("@XacNhanVaoRap", confirmEntry),
            ("@MaSuatChieu", (int)row["MaSuatChieu"]),
            ("@MaPhong", (int)row["MaPhong"]));
        AdminUi.Bind(Grid, table);

        if (confirmEntry)
        {
            MessageBox.Show("Đã xác nhận vé vào rạp.");
            code.Clear();
            code.Focus();
        }
    }
}
