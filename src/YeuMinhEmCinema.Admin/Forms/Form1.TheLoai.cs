namespace YeuMinhEmCinema.Admin;

public partial class Form1
{
    // Callback khởi tạo nút danh mục hiện rỗng; nghiệp vụ được gắn trong KhoiTaoTheLoai.
    private readonly Button btnDanhMucTheLoai = AdminUi.Button("Danh mục thể loại", () =>
    {
    });
    // Callback khởi tạo nút gán thể loại hiện rỗng; nghiệp vụ được gắn trong KhoiTaoTheLoai.
    private readonly Button btnGanTheLoai = AdminUi.Button("Thể loại của phim", () =>
    {
    });
    /// <summary>
    /// Thêm nút danh mục và gán thể loại, gắn sự kiện mở hộp thoại tương ứng và nạp lại bảng phim sau thao tác.
    /// </summary>
    private void KhoiTaoTheLoai()
    {
        var group = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(3)
        };
        group.Controls.Add(btnDanhMucTheLoai);
        group.Controls.Add(btnGanTheLoai);
        pnlChucNang.Controls.Add(group);
        // Nhấp danh mục mở FormTheLoai rồi tải lại phim để cập nhật thể loại.
        btnDanhMucTheLoai.Click += (_, _) => AdminUi.Guard(
            () =>
            {
                using var f = new FormTheLoai();
                f.ShowDialog(this);
                TaiDanhSachPhim();
            });
        // Nhấp gán thể loại lấy phim được chọn, mở FormGanTheLoai và tải lại phim khi lưu OK.
        btnGanTheLoai.Click += (_, _) => AdminUi.Guard(
            () =>
            {
                var row = AdminUi.Row(dgvPhim);
                using var f = new FormGanTheLoai((int)row["MaPhim"], (string)row["TenPhim"]);

                if (f.ShowDialog(this) == DialogResult.OK)
                    TaiDanhSachPhim();
            });
    }
}
