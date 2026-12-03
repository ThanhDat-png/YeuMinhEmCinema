using System.Data;

namespace YeuMinhEmCinema.Admin;

public partial class UcGiaVeVaFnb : UserControl
{
    private readonly DataGridView _gia = LichChieuUi.Bang(), _fnb = LichChieuUi.Bang(), _tp = LichChieuUi.Bang();
    private readonly ComboBox _loai = LichChieuUi.Combo(), _ttGia = LichChieuUi.Combo(180), _nhom = LichChieuUi.Combo(160), _ttFnb = LichChieuUi.Combo(160);
    private readonly TextBox _timGia = new()
    {
        Width = 220,
        MaxLength = 200,
        PlaceholderText = "Loại ghế / định dạng"
    }, _timFnb = new()
    {
        Width = 220,
        MaxLength = 200,
        PlaceholderText = "Mã hoặc tên sản phẩm"
    };
    private readonly Label _soGia = new()
    {
        AutoSize = true,
        Padding = new Padding(6)
    }, _soFnb = new()
    {
        AutoSize = true,
        Padding = new Padding(6)
    };
    /// <summary>
    /// Tạo hai tab quản lý giá vé và sản phẩm, combo với bộ lọc, bảng thành phần và sự kiện mở form thêm, sửa, xuất CSV.
    /// </summary>
    public UcGiaVeVaFnb()
    {
        InitializeComponent();
        Dock = DockStyle.Fill;
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.White;
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill
        };
        var g = new TabPage("Giá vé");
        var f = new TabPage("Sản phẩm & combo");
        tabs.TabPages.AddRange(new[]
        {
            g,
            f
        });
        Controls.Add(tabs);
        _ttGia.Items.AddRange(new object[]
        {
            "Tất cả trạng thái",
            "Đang bật",
            "Ngừng áp dụng"
        });
        _ttGia.SelectedIndex = 0;
        _ttFnb.Items.AddRange(new object[]
        {
            "Tất cả trạng thái",
            "Bật bán",
            "Ngừng bán"
        });
        _ttFnb.SelectedIndex = 0;
        _nhom.Items.AddRange(new object[]
        {
            "Tất cả nhóm",
            "Bắp",
            "Nước",
            "Đồ ăn",
            "Combo"
        });
        _nhom.SelectedIndex = 0;
        var ag = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = true
        };
        ag.Controls.AddRange(
            new Control[]
            {
                LichChieuUi.Nhom("Loại ghế", _loai),
                LichChieuUi.Nhom("Trạng thái", _ttGia),
                LichChieuUi.Nhom("Tìm kiếm", _timGia)
            });
        // Nhấp lọc giá đọc lại bảng theo điều kiện hiện tại.
        ag.Controls.Add(LichChieuUi.Nut("Lọc", (_, _) => TaiGia()));
        // Nhấp làm mới đặt lại bộ lọc và nạp giá, sản phẩm qua Nap.
        ag.Controls.Add(LichChieuUi.Nut("Làm mới", (_, _) => Nap()));
        // Nhấp thêm giá mở SuaGia với dòng null.
        ag.Controls.Add(LichChieuUi.Nut("+ Thêm giá", (_, _) => SuaGia(null), true));
        // Nhấp sửa yêu cầu chọn dòng giá trước khi mở form.
        ag.Controls.Add(
            LichChieuUi.Nut(
                "Sửa giá / bật tắt",
                (_, _) =>
                {
                    var row = Chon(_gia);

                    if (row == null)
                    {
                        MessageBox.Show("Chọn một dòng giá để sửa.");

                        return;
                    }

                    SuaGia(row);
                }));
        // Nhấp tra giá mở FormTraGiaVe để kiểm tra theo ngày chiếu.
        ag.Controls.Add(
            LichChieuUi.Nut(
                "Tra giá theo ngày",
                (_, _) =>
                {
                    using var form = new FormTraGiaVe();
                    form.ShowDialog(FindForm());
                }));
        // Nhấp xuất giá chuyển các cột đang hiện của bảng giá sang CSV.
        ag.Controls.Add(LichChieuUi.Nut("Xuất CSV", (_, _) => GiaVeFnbUi.Xuat(_gia, FindForm()!, "GiaVe")));
        var lg = Khung(ag, _gia, _soGia);
        g.Controls.Add(lg);
        lg.Controls.Add(
            GiaVeFnbUi.GhiChu(
                "Giá cho mỗi mã ghế. Ngày thường: T2–T5; cuối tuần: T6–CN. Hai mốc ngày được tính gồm cả ngày đầu/cuối. Chưa cấu hình ngày lễ riêng."),
            0,
            0);
        var af = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = true
        };
        af.Controls.AddRange(
            new Control[]
            {
                LichChieuUi.Nhom("Nhóm", _nhom),
                LichChieuUi.Nhom("Trạng thái cấu hình", _ttFnb),
                LichChieuUi.Nhom("Tìm kiếm", _timFnb)
            });
        // Nhấp lọc sản phẩm đọc lại menu theo điều kiện hiện tại.
        af.Controls.Add(LichChieuUi.Nut("Lọc", (_, _) => TaiFnb()));
        // Nhấp làm mới menu đặt lại bộ lọc và nạp dữ liệu qua Nap.
        af.Controls.Add(LichChieuUi.Nut("Làm mới", (_, _) => Nap()));
        // Nhấp thêm món, combo mở SuaFnb với dòng null.
        af.Controls.Add(LichChieuUi.Nut("+ Thêm món / combo", (_, _) => SuaFnb(null), true));
        // Nhấp sửa yêu cầu chọn dòng sản phẩm trước khi mở form.
        af.Controls.Add(
            LichChieuUi.Nut(
                "Sửa / bật tắt bán",
                (_, _) =>
                {
                    var row = Chon(_fnb);

                    if (row == null)
                    {
                        MessageBox.Show("Chọn sản phẩm để sửa.");

                        return;
                    }

                    SuaFnb(row);
                }));
        // Nhấp xuất menu chuyển cột đang hiện của bảng sản phẩm sang CSV.
        af.Controls.Add(LichChieuUi.Nut("Xuất CSV", (_, _) => GiaVeFnbUi.Xuat(_fnb, FindForm()!, "MenuFnb")));
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
        split.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
        split.Controls.Add(_fnb, 0, 0);
        split.Controls.Add(GiaVeFnbUi.GhiChu("Thành phần combo đang chọn (sản phẩm lẻ không có thành phần):"), 0, 1);
        split.Controls.Add(_tp, 0, 2);
        var lf = Khung(af, split, _soFnb);
        f.Controls.Add(lf);
        lf.Controls.Add(
            GiaVeFnbUi.GhiChu(
                "Combo không lồng combo. Ngừng bán món lẻ có thể làm combo liên quan chưa bán được. Module này chưa quản lý tồn kho."),
            0,
            0);
        // Đổi dòng sản phẩm nạp thành phần nếu dòng mới là combo.
        _fnb.SelectionChanged += (_, _) => TaiThanhPhan();
        // Nhấp đúp dòng giá mở form sửa; e.RowIndex loại trường hợp nhấp tiêu đề.
        _gia.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                SuaGia(Chon(_gia));
        };
        // Nhấp đúp dòng sản phẩm mở form sửa; e.RowIndex loại trường hợp nhấp tiêu đề.
        _fnb.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                SuaFnb(Chon(_fnb));
        };
        // Nhấn Enter trong ô tìm giá chặn phím mặc định và áp dụng lọc giá.
        _timGia.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TaiGia();
            }
        };
        // Nhấn Enter trong ô tìm sản phẩm chặn phím mặc định và áp dụng lọc menu.
        _timFnb.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                TaiFnb();
            }
        };
        // Khi mở giá, bắp nước, nạp danh mục và hai bảng qua Nap.
        Load += (_, _) => Nap();
    }

    /// <summary>
    /// Bố trí vùng ghi chú, bộ lọc, dữ liệu và số lượng kết quả theo chiều dọc cho tab giá vé hoặc bắp nước.
    /// </summary>
    /// <param name="bar">Control chứa các bộ lọc và nút thao tác.</param>
    /// <param name="grid">Vùng chứa bảng dữ liệu của tab.</param>
    /// <param name="count">Control hiển thị số dòng hoặc ghi chú kết quả.</param>
    /// <returns>TableLayoutPanel chứa các control được truyền vào.</returns>
    private static TableLayoutPanel Khung(Control bar, Control grid, Control count)
    {
        var p = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(10)
        };
        p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        p.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        p.Controls.Add(bar, 0, 1);
        p.Controls.Add(grid, 0, 2);
        p.Controls.Add(count, 0, 3);

        return p;
    }

    /// <summary>
    /// Đọc dòng dữ liệu đang chọn của bảng giá hoặc sản phẩm để mở form sửa.
    /// </summary>
    /// <param name="g">Bảng giao diện cần gắn dữ liệu, định dạng, lấy dòng hoặc xuất dữ liệu.</param>
    /// <returns>DataRow được chọn hoặc null.</returns>
    private static DataRow? Chon(DataGridView g)
    {
        return (g.CurrentRow?.DataBoundItem as DataRowView)?.Row;
    }

    /// <summary>
    /// Nạp loại ghế, đặt lại toàn bộ bộ lọc và tải cả bảng giá, sản phẩm về trạng thái ban đầu.
    /// </summary>
    private void Nap()
    {
        try
        {
            LichChieuUi.Gan(_loai, GiaVeFnbDAL.LoaiGhe(), "MaLoai", "TenLoai", "Tất cả loại ghế");
            _ttGia.SelectedIndex = 0;
            _ttFnb.SelectedIndex = 0;
            _nhom.SelectedIndex = 0;
            _timGia.Clear();
            _timFnb.Clear();
            TaiGia();
            TaiFnb();
        }
        catch (Exception ex)
        {
            GiaVeFnbUi.Loi(ex, FindForm()!);
        }
    }

    /// <summary>
    /// Tra giá qua GiaVeFnbDAL.GiaVe theo bộ lọc, gắn bảng và cập nhật số dòng giá.
    /// </summary>
    private void TaiGia()
    {
        try
        {
            var dt = GiaVeFnbDAL.GiaVe(_timGia.Text, LichChieuUi.Ma(_loai), _ttGia.SelectedIndex == 0 ? null : _ttGia.SelectedIndex == 1);
            AdminUi.BindTable(_gia, dt);
            GiaVeFnbUi.DinhDang(_gia);
            _soGia.Text = $"{dt.Rows.Count} dòng giá. Chọn Sửa giá để thay đổi hoặc ngừng áp dụng; không xóa giá.";
        }
        catch (Exception ex)
        {
            _gia.DataSource = null;
            GiaVeFnbUi.Loi(ex, FindForm()!);
        }
    }

    /// <summary>
    /// Tra sản phẩm qua GiaVeFnbDAL.Fnb theo từ khóa, nhóm, cờ bán rồi gắn bảng và nạp thành phần combo đang chọn.
    /// </summary>
    private void TaiFnb()
    {
        try
        {
            var dt = GiaVeFnbDAL.Fnb(
                _timFnb.Text,
                _nhom.SelectedIndex == 0 ? null : _nhom.Text,
                _ttFnb.SelectedIndex == 0 ? null : _ttFnb.SelectedIndex == 1);
            AdminUi.BindTable(_fnb, dt);
            GiaVeFnbUi.DinhDang(_fnb);
            _soFnb.Text = $"{dt.Rows.Count} sản phẩm. Có thể bán = bật bán và thành phần combo hợp lệ.";
            TaiThanhPhan();
        }
        catch (Exception ex)
        {
            _fnb.DataSource = null;
            _tp.DataSource = null;
            GiaVeFnbUi.Loi(ex, FindForm()!);
        }
    }

    /// <summary>
    /// Đọc thành phần qua GiaVeFnbDAL.ThanhPhan nếu dòng đang chọn là combo; xóa bảng thành phần với món lẻ hoặc không có lựa chọn.
    /// </summary>
    private void TaiThanhPhan()
    {
        var row = Chon(_fnb);

        if (row == null || row["Nhom"].ToString() != "Combo")
        {
            _tp.DataSource = null;

            return;
        }

        try
        {
            AdminUi.BindTable(_tp, GiaVeFnbDAL.ThanhPhan(Convert.ToInt32(row["MaSanPham"])));
            GiaVeFnbUi.DinhDang(_tp);
        }
        catch (Exception ex)
        {
            _tp.DataSource = null;
            GiaVeFnbUi.Loi(ex, FindForm()!);
        }
    }

    /// <summary>
    /// Mở FormGiaVe để thêm hoặc sửa theo dòng dữ liệu và tải lại giá khi hộp thoại trả OK.
    /// </summary>
    /// <param name="row">Dòng giá cần sửa; null để mở chế độ thêm.</param>
    private void SuaGia(DataRow? row)
    {
        using var f = new FormGiaVe(row);

        if (f.ShowDialog(FindForm()) == DialogResult.OK)
            TaiGia();
    }

    /// <summary>
    /// Mở FormFnb để thêm hoặc sửa sản phẩm, combo và tải lại menu khi hộp thoại trả OK.
    /// </summary>
    /// <param name="row">Dòng sản phẩm cần sửa; null để mở chế độ thêm.</param>
    private void SuaFnb(DataRow? row)
    {
        using var f = new FormFnb(row);

        if (f.ShowDialog(FindForm()) == DialogResult.OK)
            TaiFnb();
    }
}
