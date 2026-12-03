using System.Data;

namespace YeuMinhEmCinema.Admin;

public partial class UcBanVeTaiQuay : DataPage
{
    private readonly ComboBox filmSearch = AdminUi.Combo();
    private bool loadingMovies;
    private bool loadingShows;
    private readonly ComboBox rap = AdminUi.Combo(), suat = AdminUi.Combo(), payment = AdminUi.Combo();
    private readonly DateTimePicker day = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy",
        Width = 135
    };
    private readonly TextBox name = AdminUi.Text(), phone = AdminUi.Text(20), txn = AdminUi.Text(100);
    private readonly FlowLayoutPanel seats = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        BackColor = Color.WhiteSmoke
    };
    private readonly DataGridView menu = AdminUi.Grid();
    private readonly Label summary = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = false,
        Padding = new Padding(8),
        ForeColor = Color.FromArgb(211, 47, 47)
    };
    private readonly ToolTip seatTip = new();
    private readonly HashSet<int> selected = new();
    private DataTable seatTable = new();
    private readonly TextBox cash = AdminUi.Text(30);
    private readonly Label change = new()
    {
        AutoSize = true,
        Margin = new Padding(6, 10, 2, 2)
    };
    private bool paid;
    private Pending? pending;
    private long? order;
    private decimal total;
    private sealed record Pending(Guid Request, int Suat, DataTable Ghe, DataTable Fnb, string Ten, string Phone);
    private readonly System.Windows.Forms.Timer timer = new()
    {
        Interval = 1000
    };
    private DateTime? expires;
    private string message = "Chọn suất và ghế; giá thực tế được SQL chốt khi giữ chỗ.";
    /// <summary>
    /// Khởi tạo quầy bán vé với bộ lọc suất, sơ đồ ghế, menu, thông tin thu tiền và các bước giữ ghế, thanh toán, xuất vé.
    /// </summary>
    public UcBanVeTaiQuay() : base("Bán vé tại quầy — giữ ghế → thu tiền → phát vé")
    {
        suat.Width = 520;
        name.PlaceholderText = "Tên liên hệ (bắt buộc)";
        phone.PlaceholderText = "Điện thoại";
        txn.PlaceholderText = "Mã giao dịch / biên nhận";
        filmSearch.Width = 250;
        filmSearch.DropDownWidth = 420;
        filmSearch.AccessibleName = "Chọn phim tại quầy";
        Bar.Controls.AddRange(new Control[]
        {
            AdminUi.Label("Rạp"),
            rap,
            day,
            AdminUi.Label("Phim"),
            filmSearch
        });
        Action("Tải suất", LoadShows);
        // Chọn phim sẽ tải suất của đúng mã phim; bỏ qua sự kiện phát sinh khi đang nạp danh sách.
        filmSearch.SelectedIndexChanged += (_, _) =>
        {
            if (!loadingMovies && pending == null && !order.HasValue)
                Run(LoadShows);
        };
        // Đổi rạp hoặc ngày sẽ xóa giỏ xem trước và đọc lại các phim có suất bán tại lựa chọn mới.
        void FilterChanged()
        {
            if (pending != null || order.HasValue)
                return;

            Run(LoadMovies);
        }

        rap.SelectedIndexChanged += (_, _) => FilterChanged();
        day.ValueChanged += (_, _) => FilterChanged();
        // Đổi suất trước khi giữ đơn xóa ghế, menu cũ và yêu cầu tải lại trước khi chọn.
        suat.SelectedIndexChanged += (_, _) =>
        {
            if (!loadingShows
                && pending == null
                && !order.HasValue)
                ClearPreview("Suất đã đổi. Bấm Tải ghế / menu trước khi chọn ghế.");
        };
        Bar.Controls.Add(suat);
        Action("Tải ghế / menu", LoadSeats);
        Bar.Controls.AddRange(new Control[]
        {
            name,
            phone,
            payment,
            txn
        });
        payment.Items.AddRange(new object[]
        {
            "TIEN_MAT",
            "CHUYEN_KHOAN"
        });
        payment.SelectedIndex = 0;
        cash.Width = 220;
        cash.PlaceholderText = "VD: 100000 hoặc 100.000";
        cash.AccessibleName = "Tiền khách đưa";
        Bar.Controls.AddRange(new Control[]
        {
            AdminUi.Label("Khách đưa (tiền mặt)"),
            cash,
            change
        });
        // Đổi phương thức xóa tiền mặt đã nhập và cập nhật điều kiện nhập tiền.
        // Đổi tiền khách đưa cập nhật số còn thiếu hoặc tiền thừa.
        cash.TextChanged += (_, _) => UpdateCash();
        payment.SelectedIndexChanged += (_, _) =>
        {
            cash.Clear();
            UpdateCash();
        };
        UpdateCash();
        // Nhấp xuất vé yêu cầu có mã đơn rồi chuyển sang HoaDonExporter.
        Action("1. Giữ ghế / thử lại", Reserve, "BAN_VE");
        Action("2. Xác nhận đã thu tiền", Pay, "BAN_VE");
        Action(
            "Xuất vé / phiếu QR",
            () => HoaDonExporter.Xuat(order ?? throw new ArgumentException("Chưa có đơn.")));
        Action("Hủy giữ / đơn mới", NewCart);
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        body.Controls.Add(seats, 0, 0);
        body.Controls.Add(menu, 1, 0);
        body.Controls.Add(summary, 0, 1);
        body.SetColumnSpan(summary, 2);
        PageLayout.Controls.Remove(Grid);
        PageLayout.Controls.Add(body, 0, 2);
        // Xác thực ô số lượng yêu cầu e.FormattedValue là số nguyên 0–99; e.Cancel chặn nhập sai.
        menu.ReadOnly = false;
        menu.CellValidating += (_, e) =>
        {
            if (e.ColumnIndex >= 0
                && menu.Columns[e.ColumnIndex].Name == "SoLuong"
                && (!int.TryParse(Convert.ToString(e.FormattedValue), out int n)
                || n < 0
                || n > 99))
            {
                e.Cancel = true;
                menu.Rows[e.RowIndex].ErrorText = "Số lượng phải từ 0 đến 99.";
            }
        };
        // Kết thúc sửa ô menu xóa lỗi dòng và tính lại tổng tạm tính.
        menu.CellEndEdit += (_, e) =>
        {
            menu.Rows[e.RowIndex].ErrorText = "";
            UpdateQuote();
        };
        // Khi hủy màn hình quầy, giải phóng timer và tooltip ghế.
        // Khi mở quầy, nạp rạp trong phạm vi quyền, nạp suất và chạy đồng hồ hiển thị.
        // Mỗi nhịp timer cập nhật nhãn hạn giữ và thời gian còn lại.
        timer.Tick += (_, _) => UpdateSummary();
        Load += (_, _) => Run(
            () =>
            {
                AdminUi.Bind(rap, Db.Raps(), "MaRap", "TenRap");
                LoadMovies();
                timer.Start();
            });
        Disposed += (_, _) =>
        {
            timer.Dispose();
            seatTip.Dispose();
        };
    }

    /// <summary>
    /// Chặn chỉnh sửa giỏ khi đã có yêu cầu giữ hoặc mã đơn, yêu cầu hoàn tất hoặc hủy trước.
    /// </summary>
    private void EnsureEditable()
    {
        if (pending != null || order != null)
            throw new ArgumentException("Đơn đã có yêu cầu giữ. Hoàn tất hoặc bấm Hủy giữ / đơn mới trước khi đổi giỏ.");
    }

    /// <summary>
    /// Xóa lựa chọn ghế, bảng giá, menu và tiền tạm tính; cập nhật thông báo giỏ cùng phần tiền khách đưa.
    /// </summary>
    /// <param name="text">Nội dung chữ cần hiển thị trên nút, nhãn hoặc thông báo của chức năng.</param>
    private void ClearPreview(string text)
    {
        selected.Clear();
        seatTable = new DataTable();

        foreach (Control c in seats.Controls.Cast<Control>().ToArray())
            c.Dispose();

        seats.Controls.Clear();
        menu.DataSource = null;
        total = 0;
        cash.Clear();
        message = text;
        UpdateSummary();
        UpdateCash();
    }

    /// <summary>
    /// Nạp các phim có suất mở bán theo rạp và ngày qua GiaoDichDAL.SuatTheoPhim.
    /// Loại phim trùng do có nhiều suất, thêm lời nhắc chọn phim và xóa dữ liệu ghế, menu của bộ lọc cũ.
    /// </summary>
    private void LoadMovies()
    {
        EnsureEditable();
        loadingMovies = true;
        filmSearch.DataSource = null;
        suat.DataSource = null;
        ClearPreview("Chọn phim để xem suất chiếu.");

        try
        {
            if (rap.SelectedValue is not int rapId)
            {
                message = "Chọn rạp để xem danh sách phim.";
                UpdateSummary();
                return;
            }

            var shows = GiaoDichDAL.SuatTheoPhim(rapId, day.Value);
            var movies = shows.DefaultView.ToTable(true, "MaPhim", "TenPhim");
            movies.DefaultView.Sort = "TenPhim ASC";
            movies = movies.DefaultView.ToTable();
            var placeholder = movies.NewRow();
            placeholder["MaPhim"] = 0;
            placeholder["TenPhim"] = movies.Rows.Count == 0
                ? "— Không có phim có suất mở bán —"
                : "— Chọn phim —";
            movies.Rows.InsertAt(placeholder, 0);
            AdminUi.Bind(filmSearch, movies, "MaPhim", "TenPhim");
            filmSearch.SelectedIndex = 0;
            message = movies.Rows.Count == 1
                ? "Không có suất mở bán tại rạp trong ngày đã chọn. Chọn ngày hoặc rạp khác."
                : "Chọn phim trong danh sách để tải suất chiếu.";
            UpdateSummary();
        }
        catch
        {
            message = "Không tải được danh sách phim. Kiểm tra rạp, ngày hoặc quyền rồi thử lại.";
            UpdateSummary();
            throw;
        }
        finally
        {
            loadingMovies = false;
        }
    }

    /// <summary>
    /// Kiểm tra phim đã chọn rồi đọc suất theo đúng mã phim qua GiaoDichDAL.SuatTheoPhim.
    /// Tải ghế khi có kết quả và thông báo nếu chưa chọn phim hoặc suất không còn mở bán.
    /// </summary>
    private void LoadShows()
    {
        EnsureEditable();
        ClearPreview("Đang tìm suất…");
        suat.DataSource = null;

        if (filmSearch.SelectedValue is not int movieId || movieId <= 0)
        {
            message = "Chọn phim trong danh sách; nếu danh sách trống, hãy chọn ngày hoặc rạp khác.";
            UpdateSummary();
            return;
        }

        try
        {
            loadingShows = true;
            AdminUi.Bind(
                suat,
                GiaoDichDAL.SuatTheoPhim(AdminUi.Id(rap), day.Value, movieId),
                "MaSuatChieu",
                "TenHienThi");

            if (suat.Items.Count == 0)
            {
                message = "Phim đã chọn không còn suất mở bán trong ngày tại rạp này. Chọn phim, ngày hoặc rạp khác.";
                UpdateSummary();
            }
            else
                LoadSeats();
        }
        catch
        {
            message = "Không tải được suất. Kiểm tra bộ lọc hoặc quyền rồi thử lại.";
            UpdateSummary();
            throw;
        }
        finally
        {
            loadingShows = false;
        }
    }

    /// <summary>
    /// Nạp trạng thái ghế và giá duy nhất theo suất, vẽ các nút ghế được chọn, nạp menu bắp nước với số lượng ban đầu bằng 0.
    /// </summary>
    private void LoadSeats()
    {
        EnsureEditable();
        cash.Clear();
        int id = AdminUi.Id(suat);
        seatTable = GiaoDichDAL.Ghe(id);
        var prices = Db.Query(
            @"SELECT g.MaGhe,MIN(v.DonGia) DonGia,COUNT(v.MaGiaVe) SoGia FROM dbo.SuatChieu s JOIN dbo.PhongChieu p ON p.MaPhong=s.MaPhong JOIN dbo.Ghe g ON g.MaPhong=p.MaPhong
  LEFT JOIN dbo.GiaVe v ON v.MaLoaiGhe=g.MaLoaiGhe AND v.DinhDang=p.DinhDang AND v.DangApDung=1 AND v.TuNgay<=CONVERT(DATE,s.GioBatDau) AND(v.DenNgay IS NULL OR v.DenNgay>=CONVERT(DATE,s.GioBatDau))
  AND v.LoaiNgay=CASE WHEN(DATEDIFF(DAY,CONVERT(DATE,'19000101'),CONVERT(DATE,s.GioBatDau))%7+7)%7>=4 THEN N'Cuối tuần' ELSE N'Ngày thường' END
  WHERE s.MaSuatChieu=@S GROUP BY g.MaGhe",
            ("@S", id));
        seatTable.Columns.Add("DonGia", typeof(decimal));

        foreach (DataRow r in seatTable.Rows)
        {
            var p = prices.AsEnumerable().FirstOrDefault(x => (int)x["MaGhe"] == (int)r["MaGhe"]);

            if (p != null && (int)p["SoGia"] == 1)
                r["DonGia"] = p["DonGia"];
        }

        selected.Clear();

        foreach (Control c in seats.Controls.Cast<Control>().ToArray())
            c.Dispose();

        seats.Controls.Clear();

        foreach (var group in seatTable.AsEnumerable().GroupBy(r => (string)r["HangGhe"]))
        {
            var row = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(5)
            };
            row.Controls.Add(new Label
                {
                    Text = group.Key,
                    Width = 30,
                    Margin = new Padding(3, 15, 0, 0)
                });

            foreach (var r in group)
            {
                int gid = (int)r["MaGhe"];
                bool free = (string)r["TinhTrang"] == "Trống" && r["DonGia"] != DBNull.Value;
                var b = new Button
                {
                    Text = $"{r["HangGhe"]}{r["SoGhe"]}",
                    Size = new Size(58, 40),
                    Margin = new Padding(3),
                    Enabled = free,
                    BackColor = free ? Color.White : Color.LightGray
                };
                seatTip.SetToolTip(
                    b,
                    $"{r["TenLoai"]} — {r["TinhTrang"]} — {(r["DonGia"] == DBNull.Value ? "Chưa có giá duy nhất" : $"{r["DonGia"]:N0} đ")}");
                // Nhấp ghế kiểm tra giỏ còn sửa được, đảo lựa chọn ghế, đổi màu và tính lại báo giá.
                b.Click += (_, _) => Run(
                    () =>
                    {
                        EnsureEditable();

                        if (!selected.Add(gid))
                            selected.Remove(gid);

                        b.BackColor = selected.Contains(gid) ? Color.LightSkyBlue : Color.White;
                        UpdateQuote();
                    });
                row.Controls.Add(b);
            }

            seats.SetFlowBreak(row, true);
            seats.Controls.Add(row);
        }

        var m = GiaoDichDAL.Fnb();
        m.Columns.Add("SoLuong", typeof(int));

        foreach (DataRow r in m.Rows)
            r["SoLuong"] = 0;

        AdminUi.Bind(menu, m);

        foreach (DataGridViewColumn c in menu.Columns)
            c.ReadOnly = c.Name != "SoLuong";

        message = "Trắng: trống có giá; xanh: đang chọn; xám: không chọn được. Tối đa 8 ghế. Bắp nước nhập số lượng ở cột cuối.";
        UpdateQuote();
    }

    /// <summary>
    /// Tính tạm tổng ghế đang chọn và số lượng bắp nước; cập nhật tổng quan, tiền khách đưa khi chưa chốt đơn.
    /// </summary>
    private void UpdateQuote()
    {
        if (order.HasValue)
            return;

        decimal v = seatTable.AsEnumerable().Where(r => selected.Contains((int)r["MaGhe"])).Sum(r => r["DonGia"] == DBNull.Value ? 0 : (decimal)r["DonGia"]);

        if (menu.DataSource is DataTable t)
            v += t.AsEnumerable().Sum(r => (decimal)r["DonGia"] * Convert.ToInt32(r["SoLuong"]));

        total = v;
        UpdateSummary();
        UpdateCash();
    }

    /// <summary>
    /// Cập nhật nhãn số ghế, tổng tiền, mã đơn và thời gian giữ còn lại; đổi hạn UTC sang giờ Việt Nam để hiển thị.
    /// </summary>
    private void UpdateSummary()
    {
        string time = expires.HasValue ? $" | Hạn giữ VN: {expires.Value.AddHours(7):HH:mm:ss} | Còn {Math.Max(0, (int)(expires.Value - DateTime.UtcNow).TotalSeconds)} giây" : "";
        summary.Text = $"{message}\nGhế: {selected.Count} — Tổng {(order.HasValue ? "đơn" : "tạm tính")}: {total:N0} đ{time}\n{(order.HasValue ? $"Mã đơn: {order}" : "")}";
    }

    /// <summary>
    /// Khóa hoặc mở bộ lọc, thông tin liên hệ, ghế và menu khi giỏ chuyển sang yêu cầu giữ hoặc được tạo mới.
    /// </summary>
    /// <param name="yes">True để khóa nhập liệu, false để mở lại khi bắt đầu giỏ mới.</param>
    private void LockInputs(bool yes)
    {
        filmSearch.Enabled = rap.Enabled = day.Enabled = suat.Enabled = name.Enabled = phone.Enabled = menu.Enabled = seats.Enabled = !yes;
    }

    /// <summary>
    /// Kiểm tra giỏ, đóng gói ghế và bắp nước vào Pending có mã yêu cầu cố định; gọi GiaoDichDAL.Tao và giữ mã để thử lại nếu chưa rõ kết quả.
    /// </summary>
    private void Reserve()
    {
        if (order.HasValue)
        {
            MessageBox.Show("Đã giữ đơn này. Bấm xác nhận thu tiền hoặc hủy giữ.");

            return;
        }

        if (pending == null)
        {
            if (!menu.EndEdit())
                throw new ArgumentException("Sửa số lượng bắp nước chưa hợp lệ trước khi giữ ghế.");

            if (menu.DataSource is DataTable mt)
                BindingContext?[mt]?.EndCurrentEdit();

            if (selected.Count is < 1 or > 8)
                throw new ArgumentException("Chọn từ 1 đến 8 ghế.");

            if (string.IsNullOrWhiteSpace(name.Text))
                throw new ArgumentException("Nhập tên liên hệ.");

            var g = new DataTable();
            g.Columns.Add("MaGhe", typeof(int));

            foreach (int id in selected)
                g.Rows.Add(id);

            var f = new DataTable();
            f.Columns.Add("MaSanPham", typeof(int));
            f.Columns.Add("SoLuong", typeof(int));

            if (menu.DataSource is DataTable t)
                foreach (DataRow r in t.Rows)
                {
                    int n = Convert.ToInt32(r["SoLuong"]);

                    if (n is < 0 or > 99)
                        throw new ArgumentException("Số lượng bắp nước 0–99.");

                    if (n > 0)
                        f.Rows.Add(r["MaSanPham"], n);
                }

            pending = new Pending(Guid.NewGuid(), AdminUi.Id(suat), g, f, name.Text.Trim(), phone.Text.Trim());
            LockInputs(true);
        }

        try
        {
            var p = pending;
            var r = GiaoDichDAL.Tao(p.Request, p.Suat, p.Ghe, p.Fnb, p.Ten, p.Phone);
            SetOrder(r);
        }
        catch
        {
            message = "Yêu cầu giữ chưa được xác nhận. Bấm Giữ ghế / thử lại dùng cùng mã; muốn bỏ yêu cầu bấm Hủy giữ / đơn mới.";
            UpdateSummary();
            throw;
        }
    }

    /// <summary>
    /// Nhận dòng đơn từ SQL để chốt mã, tổng tiền, hạn giữ và cờ đã trả; khóa giỏ và cập nhật phần thu tiền.
    /// </summary>
    /// <param name="r">Dòng kết quả đơn với mã, trạng thái, tổng tiền và hạn giữ UTC.</param>
    private void SetOrder(DataRow r)
    {
        cash.Clear();
        paid = (string)r["TrangThai"] == "DA_THANH_TOAN";
        order = Convert.ToInt64(r["MaDonHang"]);
        total = Convert.ToDecimal(r["TongTien"]);
        expires = DateTime.SpecifyKind((DateTime)r["HanThanhToanUtc"], DateTimeKind.Utc);
        message = $"Đơn {r["TrangThai"]}. Chỉ xác nhận thanh toán sau khi thực sự nhận tiền.";
        LockInputs(true);
        UpdateSummary();
        UpdateCash();
    }

    /// <summary>
    /// Cập nhật trạng thái nhập tiền và thông báo thiếu, thừa theo phương thức, tình trạng đơn; đọc tiền mặt bằng TienMat.Doc.
    /// </summary>
    private void UpdateCash()
    {
        bool isCash = payment.Text == "TIEN_MAT";
        cash.Enabled = isCash && order.HasValue && !paid;
        payment.Enabled = txn.Enabled = !paid;

        if (paid)
        {
            change.Text = "Đã thanh toán. Bắt đầu đơn mới để thu tiếp.";

            return;
        }

        if (!isCash)
        {
            change.Text = "Chuyển khoản: đối chiếu mã và đúng tổng đơn.";

            return;
        }

        if (!order.HasValue)
        {
            change.Text = "Giữ ghế để chốt tổng tiền trước khi nhập tiền khách đưa.";

            return;
        }

        if (string.IsNullOrWhiteSpace(cash.Text))
        {
            change.Text = $"Cần thu: {total:N0} đ — nhập tiền khách đưa.";

            return;
        }

        try
        {
            decimal tendered = TienMat.Doc(cash.Text);
            change.Text = tendered < total ? $"Còn thiếu: {total - tendered:N0} đ" : $"Tiền thừa: {tendered - total:N0} đ";
        }
        catch (ArgumentException)
        {
            change.Text = "Số tiền chưa hợp lệ (VD: 100000 hoặc 100.000).";
        }
    }

    /// <summary>
    /// Kiểm tra đơn, tiền mặt hoặc mã chuyển khoản, xin xác nhận đã nhận đủ tiền rồi gọi GiaoDichDAL.Thu; cập nhật trạng thái đã thanh toán.
    /// </summary>
    private void Pay()
    {
        if (!order.HasValue)
            throw new ArgumentException("Giữ ghế trước khi thu tiền.");

        if (paid)
        {
            MessageBox.Show("Đơn này đã thanh toán. Xuất vé hoặc bắt đầu đơn mới.");

            return;
        }

        decimal cashChange = payment.Text == "TIEN_MAT" ? TienMat.TienThua(total, cash.Text) : 0;

        if (payment.Text == "CHUYEN_KHOAN" && string.IsNullOrWhiteSpace(txn.Text))
            throw new ArgumentException("Nhập mã giao dịch đã đối soát. SQL không kiểm ngân hàng tự động.");

        if (string.IsNullOrWhiteSpace(txn.Text))
            txn.Text = "QUAY_" + Guid.NewGuid().ToString("N");

        string cashInfo = payment.Text == "TIEN_MAT" ? $"\nKhách đưa: {TienMat.Doc(cash.Text):N0} đ — Trả lại: {cashChange:N0} đ" : "";

        if (!AdminUi.Confirm(
            $"Xác nhận đã nhận đủ {total:N0} đ bằng {payment.Text}?{cashInfo}\nMã: {txn.Text}\nGiữ nguyên mã này nếu thao tác cần thử lại."))
            return;
        // Chỉ tổng đơn được ghi nhận thu; tiền khách đưa/tiền thừa là hỗ trợ thao tác tại quầy.
        GiaoDichDAL.Thu(order.Value, txn.Text.Trim(), payment.Text, total);
        paid = true;
        expires = null;
        message = "Đã thanh toán, vé đã phát hành. Xuất vé / phiếu QR hoặc bắt đầu đơn mới.";
        UpdateSummary();
        UpdateCash();
        MessageBox.Show("Thanh toán đã được ghi nhận. Có thể xuất vé QR.");
    }

    /// <summary>
    /// Xác nhận mở giỏ mới, tra đơn theo mã yêu cầu cũ và hủy nếu còn chờ thanh toán; xóa trạng thái giỏ và tải lại suất.
    /// </summary>
    private void NewCart()
    {
        if (!AdminUi.Confirm("Bắt đầu giỏ mới? Đơn chưa thanh toán đang giữ sẽ được hủy; đơn đã thanh toán vẫn giữ nguyên."))
            return;

        if (pending != null)
        {
            Db.Require("BAN_VE");
            var t = Db.Query(
                @"SELECT d.* FROM dbo.DonHang d JOIN dbo.SuatChieu s ON s.MaSuatChieu=d.MaSuatChieu JOIN dbo.PhongChieu p ON p.MaPhong=s.MaPhong
   WHERE d.MaYeuCau=@Q AND d.NguoiTao=@A AND dbo.fn_YMC_CoPhamViRap(@A,p.MaRap)=1",
                ("@Q", pending.Request),
                ("@A", Db.Actor));

            if (t.Rows.Count > 0)
            {
                var r = t.Rows[0];

                if ((string)r["TrangThai"] == "CHO_THANH_TOAN")
                    GiaoDichDAL.Huy(Convert.ToInt64(r["MaDonHang"]), "Khách đổi giỏ tại quầy");
            }
        }

        pending = null;
        order = null;
        expires = null;
        paid = false;
        cash.Clear();
        selected.Clear();
        txn.Clear();
        UpdateCash();
        LockInputs(false);
        LoadMovies();
    }
}
