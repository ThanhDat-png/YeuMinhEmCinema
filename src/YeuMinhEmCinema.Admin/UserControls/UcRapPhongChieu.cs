using System.Data;

namespace YeuMinhEmCinema.Admin
{
    public partial class UcRapPhongChieu : UserControl
    {
        // Lưu thông tin mục đang chọn trên TreeView
        private class NodeInfo
        {
            public string Loai
            {
                get;
                set;
            } = ""; // "RAP" hoặc "PHONG"
            public int Ma
            {
                get;
                set;
            }
            public string Ten
            {
                get;
                set;
            } = "";
            public string TrangThai
            {
                get;
                set;
            } = "";
            public int MaRap
            {
                get;
                set;
            }
            public string TenRap
            {
                get;
                set;
            } = "";
            public string DinhDang
            {
                get;
                set;
            } = "";
            public int SucChua
            {
                get;
                set;
            }
        }

        // Lưu thông tin ghế đang được chọn trên sơ đồ
        private class GheInfo
        {
            public int MaGhe
            {
                get;
                set;
            }
            public int MaPhong
            {
                get;
                set;
            }
            public string HangGhe
            {
                get;
                set;
            } = "";
            public int SoGhe
            {
                get;
                set;
            }
            public int MaLoaiGhe
            {
                get;
                set;
            }
            public string TenLoaiGhe
            {
                get;
                set;
            } = "";
            public string TrangThai
            {
                get;
                set;
            } = "";
            public Button? NutGhe
            {
                get;
                set;
            }
        }

        private readonly TextBox _timPhong = new()
        {
            Dock = DockStyle.Fill,
            MaxLength = 100,
            PlaceholderText = "Mã hoặc tên phòng",
            AccessibleName = "Tìm phòng"
        };
        private readonly Label _soPhong = new()
        {
            AutoSize = true,
            Padding = new Padding(2)
        };
        private bool CoQuyenSua => Db.Has("RAP_XEM") && Db.Has("RAP_QUAN_LY");

        private NodeInfo? _nodeDangChon;
        private GheInfo? _gheDangChon;
        private DataTable? _bangLoaiGhe;
        /// <summary>
        /// Khởi tạo màn hình rạp, phòng, ghế, bộ tìm phòng và các menu ngữ cảnh; nạp loại ghế và cây rạp, phòng.
        /// </summary>
        public UcRapPhongChieu()
        {
            InitializeComponent();
            KhoiTaoTimPhong();
            // Trước khi mở menu rạp, phòng, cập nhật quyền theo lựa chọn hiện tại.
            cmsRapPhong.Opening += (_, _) => CapNhatQuyenThaoTac();
            // Trước khi mở menu ghế, cập nhật quyền với ghế đang chọn.
            cmsGhe.Opening += (_, _) => CapNhatQuyenThaoTac();
            NapDanhSachLoaiGheVaoCombo();
            NapCayRapVaPhong();
        }

        /// <summary>
        /// Thêm vùng tìm phòng vào bố cục cây và gắn nút tìm, xóa lọc cùng phím Enter.
        /// </summary>
        private void KhoiTaoTimPhong()
        {
            var layout = pnlLeft.Controls.OfType<TableLayoutPanel>().Single();
            layout.RowCount = 4;
            layout.RowStyles.Insert(1, new RowStyle(SizeType.AutoSize));
            layout.SetRow(trvRapPhong, 2);
            layout.SetRow(pnlLeftButtons, 3);
            var filter = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 1,
                RowCount = 3,
                Margin = Padding.Empty
            };
            filter.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = true
            };
            // Nhấp tìm phòng tải cây rạp, phòng theo từ khóa hiện tại.
            buttons.Controls.Add(AdminUi.Button("Tìm phòng", () => NapCayRapVaPhong()));
            // Nhấp xóa lọc xóa từ khóa rồi tải lại cây.
            buttons.Controls.Add(
                AdminUi.Button(
                    "Xóa lọc",
                    () =>
                    {
                        _timPhong.Clear();
                        NapCayRapVaPhong();
                    }));
            filter.Controls.Add(_timPhong, 0, 0);
            filter.Controls.Add(buttons, 0, 1);
            filter.Controls.Add(_soPhong, 0, 2);
            layout.Controls.Add(filter, 0, 1);
            // Nhấn Enter trong ô tìm phòng chặn phím mặc định và tìm kiếm.
            _timPhong.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    NapCayRapVaPhong();
                }
            };
            // Đổi từ khóa chỉ nhắc bấm tìm, chưa tự truy vấn cây.
            _timPhong.TextChanged += (_, _) => _soPhong.Text = "Bấm Tìm phòng để áp dụng.";
        }

        /// <summary>
        /// Cập nhật nút và menu theo quyền sửa, loại nút cây đang chọn và việc đã chọn ghế.
        /// </summary>
        private void CapNhatQuyenThaoTac()
        {
            bool edit = CoQuyenSua, room = _nodeDangChon?.Loai == "PHONG", selected = _nodeDangChon != null;
            btnThemRap.Enabled = edit;
            btnThemPhong.Enabled = tsmThemPhong.Enabled = edit && selected;
            btnSuaRapPhong.Enabled = btnDoiTrangThai.Enabled = tsmSua.Enabled = tsmDoiTrangThai.Enabled = edit && selected;
            btnSuaPhong.Enabled = btnDoiTrangThaiPhong.Enabled = btnTaoSoDoGhe.Enabled = tsmTaoSoDo.Enabled = edit && room;
            bool seat = edit && _gheDangChon != null;
            btnDoiLoaiGhe.Enabled = btnDoiTrangThaiGhe.Enabled = seat;
            cboDoiLoaiGhe.Enabled = edit;
            tsmGheThuong.Enabled = tsmGheVip.Enabled = tsmGheSweetbox.Enabled = tsmDanhDauHong.Enabled = tsmDanhDauHoatDong.Enabled = seat;
        }

        /// <summary>
        /// Đọc danh mục loại ghế từ GheDAL và gắn hộp chọn để đổi loại ghế.
        /// </summary>
        private void NapDanhSachLoaiGheVaoCombo()
        {
            try
            {
                _bangLoaiGhe = GheDAL.LayDanhSachLoaiGhe();
                cboDoiLoaiGhe.DataSource = _bangLoaiGhe;
                cboDoiLoaiGhe.DisplayMember = "TenLoai";
                cboDoiLoaiGhe.ValueMember = "MaLoai";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không tải được danh mục loại ghế:\n" + ex.Message,
                    "Lỗi nạp dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Nạp toàn bộ cây dữ liệu Cụm rạp và Phòng chiếu từ database SQL Server.
        /// Sức chứa của từng phòng được tính toán động từ danh sách ghế.
        /// </summary>
        /// <remarks>Nạp rạp và phòng qua DAL theo từ khóa, dựng cây phân cấp, xóa sơ đồ cũ và chọn lại phòng yêu cầu hoặc phòng đầu tiên.</remarks>
        /// <param name="maPhongCanChon">Mã phòng cần chọn lại trong cây, null để dùng phòng đầu tìm được.</param>
        public void NapCayRapVaPhong(int? maPhongCanChon = null)
        {
            trvRapPhong.BeginUpdate();
            trvRapPhong.Nodes.Clear();
            _nodeDangChon = null;
            _gheDangChon = null;

            while (flpGhe.Controls.Count > 0)
                flpGhe.Controls[0].Dispose();

            lblGheDangChon.Text = "Ghế đang chọn: [Chưa chọn]";
            lblThongTinPhong.Text = "Chọn phòng để xem sơ đồ ghế.";
            _soPhong.Text = "Đang tải…";
            CapNhatQuyenThaoTac();
            TreeNode? nodeCanChon = null;

            try
            {
                DataTable dtRap = RapDAL.LayDanhSachRap();
                DataTable dtPhong = PhongChieuDAL.LayDanhSachTatCaPhong(_timPhong.Text.Trim());
                _soPhong.Text = $"{dtPhong.Rows.Count} phòng phù hợp";

                foreach (DataRow rowRap in dtRap.Rows)
                {
                    int maRap = Convert.ToInt32(rowRap["MaRap"]);
                    string tenRap = rowRap["TenRap"]?.ToString() ?? "";
                    string trangThaiRap = rowRap["TrangThai"]?.ToString() ?? "Đang hoạt động";

                    if (!string.IsNullOrWhiteSpace(_timPhong.Text) && !dtPhong.AsEnumerable().Any(p => (int)p["MaRap"] == maRap))
                        continue;

                    TreeNode nodeRap = new TreeNode($"📍 {tenRap} [{trangThaiRap}]")
                    {
                        Tag = new NodeInfo
                        {
                            Loai = "RAP",
                            Ma = maRap,
                            Ten = tenRap,
                            TrangThai = trangThaiRap
                        }
                    };

                    if (trangThaiRap != "Đang hoạt động")
                    {
                        nodeRap.ForeColor = Color.FromArgb(148, 163, 184); // Màu xám cho rạp ngừng hoạt động
                    }

                    // Tìm các phòng chiếu thuộc cụm rạp này
                    DataRow[] danhSachPhong = dtPhong.Select($"MaRap = {maRap}");

                    foreach (DataRow rowPhong in danhSachPhong)
                    {
                        int maPhong = Convert.ToInt32(rowPhong["MaPhong"]);
                        string tenPhong = rowPhong["TenPhong"]?.ToString() ?? "";
                        string dinhDang = rowPhong["DinhDang"]?.ToString() ?? "2D";
                        string trangThaiPhong = rowPhong["TrangThai"]?.ToString() ?? "Đang hoạt động";
                        int sucChua = Convert.ToInt32(rowPhong["SucChua"]);
                        TreeNode nodePhong = new TreeNode($"🎬 #{maPhong} {tenPhong} ({dinhDang} - {sucChua} ghế)")
                        {
                            Tag = new NodeInfo
                            {
                                Loai = "PHONG",
                                Ma = maPhong,
                                Ten = tenPhong,
                                TrangThai = trangThaiPhong,
                                MaRap = maRap,
                                TenRap = tenRap,
                                DinhDang = dinhDang,
                                SucChua = sucChua
                            }
                        };

                        if (trangThaiPhong != "Đang hoạt động")
                        {
                            nodePhong.ForeColor = Color.FromArgb(148, 163, 184);
                        }

                        if (maPhongCanChon.HasValue && maPhong == maPhongCanChon.Value)
                        {
                            nodeCanChon = nodePhong;
                        }
                        else if (nodeCanChon == null)
                            {
                                nodeCanChon = nodePhong;
                            }

                        nodeRap.Nodes.Add(nodePhong);
                    }

                    trvRapPhong.Nodes.Add(nodeRap);
                }

                trvRapPhong.ExpandAll();

                if (dtPhong.Rows.Count == 0)
                    lblThongTinPhong.Text = "Không có phòng phù hợp trong phạm vi của bạn.";
                // Tự động chọn phòng đầu tiên hoặc phòng vừa cập nhật
                if (nodeCanChon != null)
                {
                    trvRapPhong.SelectedNode = nodeCanChon;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Lỗi kết nối cơ sở dữ liệu khi tải danh sách Rạp và Phòng chiếu:\n" + ex.Message,
                    "Lỗi nạp dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                trvRapPhong.EndUpdate();
                CapNhatQuyenThaoTac();
            }
        }

        /// <summary>
        /// Vẽ sơ đồ ghế đúng với số lượng và trạng thái ghế thực tế của phòng chiếu đang chọn.
        /// TUYỆT ĐỐI KHÔNG hiển thị ghế đã bán vì trạng thái bán vé thuộc từng suất chiếu cụ thể.
        /// </summary>
        /// <remarks>Đọc ghế của phòng qua GheDAL, nhóm theo hàng và vẽ nút mang GheInfo; cập nhật số ghế hoạt động, hỏng và gắn thao tác chọn ghế.</remarks>
        /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
        /// <param name="tenPhong">Tên phòng để lưu hoặc hiển thị trong cửa sổ.</param>
        /// <param name="dinhDang">Định dạng chiếu của phòng.</param>
        /// <param name="tenRap">Tên rạp để lưu hoặc hiển thị trong cửa sổ.</param>
        /// <param name="trangThaiPhong">Trạng thái phòng để hiển thị trên nhãn thông tin.</param>
        private void VeSoDoGhe(int maPhong, string tenPhong, string dinhDang, string tenRap, string trangThaiPhong)
        {
            _gheDangChon = null;
            lblGheDangChon.Text = "Ghế đang chọn: [Chưa chọn]";
            btnDoiLoaiGhe.Enabled = false;
            btnDoiTrangThaiGhe.Enabled = false;
            flpGhe.SuspendLayout();

            while (flpGhe.Controls.Count > 0)
                flpGhe.Controls[0].Dispose();

            flpGhe.FlowDirection = FlowDirection.TopDown;
            flpGhe.WrapContents = false;
            flpGhe.AutoScrollPosition = Point.Empty;

            try
            {
                DataTable dtGhe = GheDAL.LayDanhSachGheTheoPhong(maPhong);
                int tongSoGhe = dtGhe.Rows.Count;
                int soGheHoatDong = 0;
                int soGheHong = 0;

                foreach (DataRow r in dtGhe.Rows)
                {
                    string tt = r["TrangThai"]?.ToString() ?? "Hoạt động";

                    if (tt == "Hoạt động")
                        soGheHoatDong++;
                    else
                        soGheHong++;
                }

                lblThongTinPhong.Text = $"🎬 {tenPhong} ({dinhDang}) — {tenRap} [{trangThaiPhong}]\n" + $"• Sức chứa: {tongSoGhe} ghế ({soGheHoatDong} hoạt động, {soGheHong} hỏng/ngừng)";

                if (tongSoGhe == 0)
                {
                    Label lblTrong = new Label
                    {
                        Text = CoQuyenSua ? "Phòng chưa có ghế. Bấm Tạo sơ đồ ghế để bổ sung." : "Phòng chiếu này hiện chưa có ghế nào trong sơ đồ.",
                        Font = new Font("Segoe UI", 10F, FontStyle.Italic),
                        ForeColor = Color.FromArgb(100, 116, 139),
                        TextAlign = ContentAlignment.MiddleCenter,
                        Size = new Size(500, 100),
                        Margin = new Padding(20)
                    };
                    flpGhe.Controls.Add(lblTrong);
                    flpGhe.ResumeLayout(true);

                    return;
                }

                // Gom nhóm các ghế theo từng Hàng ghế (A, B, C...)
                var danhSachHang = dtGhe.AsEnumerable().GroupBy(r => r.Field<string>("HangGhe")?.Trim() ?? "").OrderBy(g => g.Key.Length).ThenBy(g => g.Key);

                foreach (var nhomHang in danhSachHang)
                {
                    string tenHang = nhomHang.Key;
                    // Mỗi hàng là một panel không ngắt dòng. Hàng rộng dùng thanh cuộn ngang.
                    FlowLayoutPanel hangGhe = new FlowLayoutPanel
                    {
                        AutoSize = true,
                        AutoSizeMode = AutoSizeMode.GrowAndShrink,
                        FlowDirection = FlowDirection.LeftToRight,
                        WrapContents = false,
                        Margin = new Padding(0, 0, 0, 6),
                        Padding = Padding.Empty
                    };
                    flpGhe.Controls.Add(hangGhe);
                    // Nhãn tên hàng ghế hiển thị ở đầu mỗi hàng
                    Label lblTenHang = new Label
                    {
                        Text = tenHang,
                        Width = 32,
                        Height = 36,
                        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                        ForeColor = Color.FromArgb(71, 85, 105),
                        TextAlign = ContentAlignment.MiddleCenter,
                        Margin = new Padding(2, 4, 4, 4)
                    };
                    hangGhe.Controls.Add(lblTenHang);
                    var danhSachGheTrongHang = nhomHang.OrderBy(r => r.Field<int>("SoGhe")).ToList();

                    for (int i = 0; i < danhSachGheTrongHang.Count; i++)
                    {
                        DataRow rowGhe = danhSachGheTrongHang[i];
                        int maGhe = Convert.ToInt32(rowGhe["MaGhe"]);
                        int soGhe = Convert.ToInt32(rowGhe["SoGhe"]);
                        int maLoaiGhe = Convert.ToInt32(rowGhe["MaLoaiGhe"]);
                        string tenLoaiGhe = rowGhe["TenLoaiGhe"]?.ToString() ?? "Ghế thường";
                        string trangThaiGhe = rowGhe["TrangThai"]?.ToString() ?? "Hoạt động";
                        GheInfo info = new GheInfo
                        {
                            MaGhe = maGhe,
                            MaPhong = maPhong,
                            HangGhe = tenHang,
                            SoGhe = soGhe,
                            MaLoaiGhe = maLoaiGhe,
                            TenLoaiGhe = tenLoaiGhe,
                            TrangThai = trangThaiGhe
                        };
                        Button btnGhe = new Button
                        {
                            Width = 48,
                            Height = 36,
                            Margin = new Padding(3),
                            FlatStyle = FlatStyle.Flat,
                            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                            ForeColor = Color.White,
                            Cursor = Cursors.Hand,
                            Tag = info,
                            ContextMenuStrip = cmsGhe
                        };
                        btnGhe.FlatAppearance.BorderSize = 1;
                        btnGhe.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
                        info.NutGhe = btnGhe;
                        DinhDangMauSacGhe(btnGhe, info);
                        // Sự kiện khi click chọn ghế
                        // Nhấp ghế truyền GheInfo đã gắn cho ChonGhe để cập nhật lựa chọn.
                        btnGhe.Click += (s, e) =>
                        {
                            ChonGhe(info);
                        };
                        hangGhe.Controls.Add(btnGhe);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Lỗi khi tải sơ đồ ghế từ cơ sở dữ liệu:\n" + ex.Message,
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                flpGhe.ResumeLayout(true);
            }
        }

        /// <summary>
        /// Đặt nhãn, màu và viền ghế theo trạng thái cùng tên loại ghế để phân biệt ghế thường, VIP, Sweetbox hoặc hỏng.
        /// </summary>
        /// <param name="btnGhe">Nút đang đại diện cho ghế trên sơ đồ.</param>
        /// <param name="info">Thông tin ghế, trạng thái, loại và nút giao diện liên quan.</param>
        private void DinhDangMauSacGhe(Button btnGhe, GheInfo info)
        {
            if (info.TrangThai != "Hoạt động")
            {
                // Ghế hỏng / ngừng sử dụng
                btnGhe.Text = $"{info.HangGhe}{info.SoGhe}✖";
                btnGhe.BackColor = Color.FromArgb(71, 85, 105); // Xám đậm
                btnGhe.ForeColor = Color.FromArgb(254, 202, 202); // Đỏ nhạt
                btnGhe.FlatAppearance.BorderColor = Color.FromArgb(239, 68, 68);
            }
            else
            {
                btnGhe.Text = $"{info.HangGhe}{info.SoGhe}";
                btnGhe.ForeColor = Color.White;
                btnGhe.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

                if (info.TenLoaiGhe.Contains("VIP", StringComparison.OrdinalIgnoreCase))
                {
                    btnGhe.BackColor = Color.FromArgb(245, 158, 11); // Cam hổ phách
                }
                else if (info.TenLoaiGhe.Contains("Sweetbox", StringComparison.OrdinalIgnoreCase)
                        || info.TenLoaiGhe.Contains("Đôi", StringComparison.OrdinalIgnoreCase))
                    {
                        btnGhe.BackColor = Color.FromArgb(139, 92, 246); // Tím
                }
                    else
                    {
                        btnGhe.BackColor = Color.FromArgb(16, 185, 129); // Xanh lá
                }
            }
        }

        /// <summary>
        /// Bỏ viền ghế cũ, lưu ghế đang chọn, làm nổi bật nút và đồng bộ loại ghế cùng các thao tác được phép.
        /// </summary>
        /// <param name="info">Thông tin ghế, trạng thái, loại và nút giao diện liên quan.</param>
        private void ChonGhe(GheInfo info)
        {
            // Bỏ highlight ghế trước đó
            if (_gheDangChon?.NutGhe != null && !_gheDangChon.NutGhe.IsDisposed)
            {
                _gheDangChon.NutGhe.FlatAppearance.BorderSize = 1;
                _gheDangChon.NutGhe.FlatAppearance.BorderColor = _gheDangChon.TrangThai != "Hoạt động" ? Color.FromArgb(239, 68, 68) : Color.FromArgb(203, 213, 225);
            }

            _gheDangChon = info;
            // Highlight ghế đang chọn với viền nổi bật
            if (info.NutGhe != null && !info.NutGhe.IsDisposed)
            {
                info.NutGhe.FlatAppearance.BorderSize = 2;
                info.NutGhe.FlatAppearance.BorderColor = Color.FromArgb(37, 99, 235); // Xanh dương đậm
            }

            lblGheDangChon.Text = $"Ghế {info.HangGhe}{info.SoGhe} [{info.TenLoaiGhe}] ({info.TrangThai})";
            // Đồng bộ combobox chọn loại ghế
            if (_bangLoaiGhe != null)
            {
                cboDoiLoaiGhe.SelectedValue = info.MaLoaiGhe;
            }

            btnDoiLoaiGhe.Enabled = CoQuyenSua;
            btnDoiTrangThaiGhe.Enabled = CoQuyenSua;
            CapNhatQuyenThaoTac();
            btnDoiTrangThaiGhe.Text = info.TrangThai == "Hoạt động" ? "⛔ Báo hỏng ghế" : "✅ Kích hoạt ghế";
        }

        #region XỬ LÝ SỰ KIỆN TREEVIEW
        /// <summary>
        /// Xử lý lựa chọn trên cây: vẽ sơ đồ nếu chọn phòng, xóa sơ đồ nếu chọn rạp và cập nhật trạng thái các nút.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Nút cây được chọn cùng thông tin sự kiện chọn.</param>
        private void trvRapPhong_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node?.Tag is not NodeInfo tag)
                return;

            _nodeDangChon = tag;

            if (tag.Loai == "PHONG")
            {
                btnTaoSoDoGhe.Enabled = CoQuyenSua;
                btnSuaPhong.Enabled = CoQuyenSua;
                btnDoiTrangThaiPhong.Enabled = CoQuyenSua;
                btnDoiTrangThai.Text = tag.TrangThai == "Đang hoạt động" ? "🔄 Ngừng phòng" : "🔄 Mở phòng";
                btnDoiTrangThaiPhong.Text = tag.TrangThai == "Đang hoạt động" ? "⛔ Ngừng hoạt động" : "✅ Hoạt động lại";
                VeSoDoGhe(tag.Ma, tag.Ten, tag.DinhDang, tag.TenRap, tag.TrangThai);
            }
            else // RAP
            {
                btnTaoSoDoGhe.Enabled = false;
                btnSuaPhong.Enabled = false;
                btnDoiTrangThaiPhong.Enabled = false;
                btnDoiTrangThai.Text = tag.TrangThai == "Đang hoạt động" ? "🔄 Ngừng rạp" : "🔄 Mở rạp";
                lblThongTinPhong.Text = $"🏛️ CỤM RẠP: {tag.Ten} [{tag.TrangThai}]\n" + $"• Chọn một phòng chiếu trong cây danh mục bên trái để xem sơ đồ ghế.";
                flpGhe.SuspendLayout();

                while (flpGhe.Controls.Count > 0)
                    flpGhe.Controls[0].Dispose();

                flpGhe.FlowDirection = FlowDirection.TopDown;
                flpGhe.WrapContents = false;
                flpGhe.AutoScrollPosition = Point.Empty;
                flpGhe.ResumeLayout(true);
                _gheDangChon = null;
                lblGheDangChon.Text = "Ghế đang chọn: [Chưa chọn]";
                btnDoiLoaiGhe.Enabled = false;
                btnDoiTrangThaiGhe.Enabled = false;
            }

            CapNhatQuyenThaoTac();
        }

        /// <summary>
        /// Chọn nút cây dưới con trỏ khi nhấp chuột phải để menu ngữ cảnh thao tác đúng rạp hoặc phòng.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Nút cây và nút chuột được bấm.</param>
        private void trvRapPhong_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                trvRapPhong.SelectedNode = e.Node;
            }
        }

        #endregion
        #region THAO TÁC CỤM RẠP VÀ PHÒNG CHIẾU
        /// <summary>
        /// Mở form thêm rạp và nạp lại cây khi lưu thành công.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnThemRap_Click(object sender, EventArgs e)
        {
            using FormThemSuaRap form = new FormThemSuaRap();

            if (form.ShowDialog(this) == DialogResult.OK)
            {
                NapCayRapVaPhong();
            }
        }

        /// <summary>
        /// Lấy rạp mặc định từ nút cây đang chọn, mở form thêm phòng và tải lại cây khi lưu thành công.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnThemPhong_Click(object sender, EventArgs e)
        {
            int maRapMacDinh = 0;

            if (_nodeDangChon != null)
            {
                maRapMacDinh = _nodeDangChon.Loai == "RAP" ? _nodeDangChon.Ma : _nodeDangChon.MaRap;
            }

            using FormThemSuaPhongChieu form = new FormThemSuaPhongChieu(maRapMacDinh);

            if (form.ShowDialog(this) == DialogResult.OK)
            {
                NapCayRapVaPhong();
            }
        }

        /// <summary>
        /// Mở form sửa rạp hoặc phòng tùy loại nút cây; tải lại cây và chọn lại phòng sau khi sửa.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnSuaRapPhong_Click(object sender, EventArgs e)
        {
            if (_nodeDangChon == null)
            {
                MessageBox.Show(
                    "Vui lòng chọn một cụm rạp hoặc phòng chiếu trong cây danh mục để sửa.",
                    "Chưa chọn mục",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            if (_nodeDangChon.Loai == "RAP")
            {
                using FormThemSuaRap form = new FormThemSuaRap(_nodeDangChon.Ma);

                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    NapCayRapVaPhong();
                }
            }
            else // PHONG
            {
                using FormThemSuaPhongChieu form = new FormThemSuaPhongChieu(_nodeDangChon.Ma, true);

                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    NapCayRapVaPhong(_nodeDangChon.Ma);
                }
            }
        }

        /// <summary>
        /// Xác định trạng thái hoạt động đối nghịch, yêu cầu xác nhận rồi gọi RapDAL hoặc PhongChieuDAL để đổi và nạp lại cây.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnDoiTrangThai_Click(object sender, EventArgs e)
        {
            if (_nodeDangChon == null)
            {
                MessageBox.Show(
                    "Vui lòng chọn cụm rạp hoặc phòng chiếu để đổi trạng thái.",
                    "Chưa chọn mục",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            string trangThaiMoi = _nodeDangChon.TrangThai == "Đang hoạt động" ? "Ngừng hoạt động" : "Đang hoạt động";

            if (_nodeDangChon.Loai == "RAP")
            {
                DialogResult xacNhan = MessageBox.Show(
                    $"Bạn có chắc chắn muốn chuyển trạng thái cụm rạp '{_nodeDangChon.Ten}' sang '{trangThaiMoi}'?\n\n(Hệ thống lưu giữ nguyên vẹn dữ liệu trong database, không xóa vật lý).",
                    "Xác nhận đổi trạng thái rạp",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (xacNhan == DialogResult.Yes)
                {
                    var (thanhCong, thongBao) = RapDAL.DoiTrangThaiRap(_nodeDangChon.Ma, trangThaiMoi);

                    if (thanhCong)
                    {
                        MessageBox.Show(thongBao, "Thông báo thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        NapCayRapVaPhong();
                    }
                    else
                    {
                        MessageBox.Show(thongBao, "Lỗi cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            else // PHONG
            {
                DialogResult xacNhan = MessageBox.Show(
                    $"Bạn có chắc chắn muốn chuyển trạng thái phòng chiếu '{_nodeDangChon.Ten}' sang '{trangThaiMoi}'?\n\n(Hệ thống lưu giữ nguyên vẹn dữ liệu trong database, không xóa vật lý).",
                    "Xác nhận đổi trạng thái phòng",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (xacNhan == DialogResult.Yes)
                {
                    var (thanhCong, thongBao) = PhongChieuDAL.DoiTrangThaiPhong(_nodeDangChon.Ma, trangThaiMoi);

                    if (thanhCong)
                    {
                        MessageBox.Show(thongBao, "Thông báo thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        NapCayRapVaPhong(_nodeDangChon.Ma);
                    }
                    else
                    {
                        MessageBox.Show(thongBao, "Lỗi cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        /// <summary>
        /// Kiểm tra đã chọn phòng rồi mở FormTaoSoDoGhe; tải lại cây và sơ đồ để cập nhật sức chứa khi tạo xong.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnTaoSoDoGhe_Click(object sender, EventArgs e)
        {
            if (_nodeDangChon == null || _nodeDangChon.Loai != "PHONG")
            {
                MessageBox.Show(
                    "Vui lòng chọn một phòng chiếu để tạo sơ đồ ghế.",
                    "Chưa chọn phòng",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            using FormTaoSoDoGhe form = new FormTaoSoDoGhe(_nodeDangChon.Ma, _nodeDangChon.Ten, _nodeDangChon.TenRap);

            if (form.ShowDialog(this) == DialogResult.OK)
            {
                // Sau khi tạo xong, tải lại để cập nhật số ghế và vẽ lại sơ đồ
                NapCayRapVaPhong(_nodeDangChon.Ma);
            }
        }

        /// <summary>
        /// Chuyển sự kiện nút sửa phòng sang hàm sửa rạp, phòng dùng chung.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnSuaPhong_Click(object sender, EventArgs e)
        {
            btnSuaRapPhong_Click(sender, e);
        }

        /// <summary>
        /// Chuyển sự kiện nút trạng thái phòng sang hàm đổi trạng thái rạp, phòng dùng chung.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnDoiTrangThaiPhong_Click(object sender, EventArgs e)
        {
            btnDoiTrangThai_Click(sender, e);
        }

        #endregion
        #region THAO TÁC ĐỔI LOẠI GHẾ VÀ TRẠNG THÁI GHẾ
        /// <summary>
        /// Lấy loại ghế từ ComboBox, gọi GheDAL.CapNhatLoaiGhe rồi cập nhật GheInfo, màu và lựa chọn khi thành công.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnDoiLoaiGhe_Click(object sender, EventArgs e)
        {
            if (_gheDangChon == null)
            {
                MessageBox.Show(
                    "Vui lòng click chọn một ghế trên sơ đồ trước.",
                    "Chưa chọn ghế",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            if (cboDoiLoaiGhe.SelectedValue == null)
                return;

            int maLoaiMoi = Convert.ToInt32(cboDoiLoaiGhe.SelectedValue);
            string tenLoaiMoi = cboDoiLoaiGhe.Text;
            var (thanhCong, thongBao) = GheDAL.CapNhatLoaiGhe(_gheDangChon.MaGhe, maLoaiMoi);

            if (thanhCong)
            {
                _gheDangChon.MaLoaiGhe = maLoaiMoi;
                _gheDangChon.TenLoaiGhe = tenLoaiMoi;

                if (_gheDangChon.NutGhe != null)
                {
                    DinhDangMauSacGhe(_gheDangChon.NutGhe, _gheDangChon);
                }

                ChonGhe(_gheDangChon);
                MessageBox.Show(
                    $"Đã đổi ghế {_gheDangChon.HangGhe}{_gheDangChon.SoGhe} sang '{tenLoaiMoi}'.",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(thongBao, "Lỗi cập nhật ghế", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Đảo trạng thái ghế qua GheDAL.DoiTrangThaiGhe, cập nhật thông tin và vẽ lại sơ đồ để làm mới số ghế hoạt động, hỏng.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnDoiTrangThaiGhe_Click(object sender, EventArgs e)
        {
            if (_gheDangChon == null)
            {
                MessageBox.Show(
                    "Vui lòng click chọn một ghế trên sơ đồ trước.",
                    "Chưa chọn ghế",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            string trangThaiMoi = _gheDangChon.TrangThai == "Hoạt động" ? "Hỏng/Ngừng sử dụng" : "Hoạt động";
            var (thanhCong, thongBao) = GheDAL.DoiTrangThaiGhe(_gheDangChon.MaGhe, trangThaiMoi);

            if (thanhCong)
            {
                _gheDangChon.TrangThai = trangThaiMoi;

                if (_gheDangChon.NutGhe != null)
                {
                    DinhDangMauSacGhe(_gheDangChon.NutGhe, _gheDangChon);
                }

                ChonGhe(_gheDangChon);
                // Cập nhật lại số liệu thống kê trên nhãn phòng
                if (_nodeDangChon != null && _nodeDangChon.Loai == "PHONG")
                {
                    VeSoDoGhe(
                        _nodeDangChon.Ma,
                        _nodeDangChon.Ten,
                        _nodeDangChon.DinhDang,
                        _nodeDangChon.TenRap,
                        _nodeDangChon.TrangThai);
                }
            }
            else
            {
                MessageBox.Show(thongBao, "Lỗi cập nhật trạng thái ghế", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion
        #region MENU NGỮ CẢNH (CONTEXT MENU)
        /// <summary>
        /// Chuyển lệnh thêm phòng trên menu ngữ cảnh sang xử lý của nút thêm phòng.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmThemPhong_Click(object sender, EventArgs e)
        {
            btnThemPhong_Click(sender, e);
        }

        /// <summary>
        /// Chuyển lệnh sửa trên menu ngữ cảnh sang hàm sửa rạp hoặc phòng hiện tại.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmSua_Click(object sender, EventArgs e)
        {
            btnSuaRapPhong_Click(sender, e);
        }

        /// <summary>
        /// Chuyển lệnh trạng thái trên menu ngữ cảnh sang hàm đổi trạng thái rạp hoặc phòng.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmDoiTrangThai_Click(object sender, EventArgs e)
        {
            btnDoiTrangThai_Click(sender, e);
        }

        /// <summary>
        /// Chuyển lệnh tạo sơ đồ trên menu ngữ cảnh sang hàm tạo ghế của phòng.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmTaoSoDo_Click(object sender, EventArgs e)
        {
            btnTaoSoDoGhe_Click(sender, e);
        }

        /// <summary>
        /// Nạp lại cây từ menu ngữ cảnh, truyền mã nút hiện tại làm mã phòng cần chọn nếu có.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmLamMoi_Click(object sender, EventArgs e)
        {
            NapCayRapVaPhong(_nodeDangChon?.Ma);
        }

        /// <summary>
        /// Tìm mã loại ghế theo tên trong danh mục đã nạp, gọi GheDAL.CapNhatLoaiGhe và cập nhật nút ghế khi thành công.
        /// </summary>
        /// <param name="tenLoai">Tên loại ghế cần tìm trong danh mục đã nạp.</param>
        private void DoiLoaiGheTheoTen(string tenLoai)
        {
            if (_gheDangChon == null || _bangLoaiGhe == null)
                return;

            DataRow[] rows = _bangLoaiGhe.Select($"TenLoai = '{tenLoai.Replace("'", "''")}'");

            if (rows.Length > 0)
            {
                int maLoai = Convert.ToInt32(rows[0]["MaLoai"]);
                var (thanhCong, thongBao) = GheDAL.CapNhatLoaiGhe(_gheDangChon.MaGhe, maLoai);

                if (thanhCong)
                {
                    _gheDangChon.MaLoaiGhe = maLoai;
                    _gheDangChon.TenLoaiGhe = tenLoai;

                    if (_gheDangChon.NutGhe != null)
                    {
                        DinhDangMauSacGhe(_gheDangChon.NutGhe, _gheDangChon);
                    }

                    ChonGhe(_gheDangChon);
                }
                else
                {
                    MessageBox.Show(thongBao, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Đổi ghế đang chọn sang Ghế thường thông qua DoiLoaiGheTheoTen.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmGheThuong_Click(object sender, EventArgs e)
        {
            DoiLoaiGheTheoTen("Ghế thường");
        }

        /// <summary>
        /// Đổi ghế đang chọn sang Ghế VIP thông qua DoiLoaiGheTheoTen.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmGheVip_Click(object sender, EventArgs e)
        {
            DoiLoaiGheTheoTen("Ghế VIP");
        }

        /// <summary>
        /// Đổi ghế đang chọn sang Ghế Sweetbox thông qua DoiLoaiGheTheoTen.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmGheSweetbox_Click(object sender, EventArgs e)
        {
            DoiLoaiGheTheoTen("Ghế Sweetbox");
        }

        /// <summary>
        /// Ghi trạng thái Hỏng/Ngừng sử dụng cho ghế qua GheDAL, cập nhật lựa chọn và vẽ lại sơ đồ phòng khi thành công.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmDanhDauHong_Click(object sender, EventArgs e)
        {
            if (_gheDangChon == null)
                return;

            var (thanhCong, thongBao) = GheDAL.DoiTrangThaiGhe(_gheDangChon.MaGhe, "Hỏng/Ngừng sử dụng");

            if (thanhCong)
            {
                _gheDangChon.TrangThai = "Hỏng/Ngừng sử dụng";

                if (_gheDangChon.NutGhe != null)
                    DinhDangMauSacGhe(_gheDangChon.NutGhe, _gheDangChon);

                ChonGhe(_gheDangChon);

                if (_nodeDangChon != null && _nodeDangChon.Loai == "PHONG")
                {
                    VeSoDoGhe(
                        _nodeDangChon.Ma,
                        _nodeDangChon.Ten,
                        _nodeDangChon.DinhDang,
                        _nodeDangChon.TenRap,
                        _nodeDangChon.TrangThai);
                }
            }
            else
                MessageBox.Show(thongBao, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>
        /// Ghi trạng thái Hoạt động cho ghế qua GheDAL, cập nhật lựa chọn và vẽ lại sơ đồ phòng khi thành công.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void tsmDanhDauHoatDong_Click(object sender, EventArgs e)
        {
            if (_gheDangChon == null)
                return;

            var (thanhCong, thongBao) = GheDAL.DoiTrangThaiGhe(_gheDangChon.MaGhe, "Hoạt động");

            if (thanhCong)
            {
                _gheDangChon.TrangThai = "Hoạt động";

                if (_gheDangChon.NutGhe != null)
                    DinhDangMauSacGhe(_gheDangChon.NutGhe, _gheDangChon);

                ChonGhe(_gheDangChon);

                if (_nodeDangChon != null && _nodeDangChon.Loai == "PHONG")
                {
                    VeSoDoGhe(
                        _nodeDangChon.Ma,
                        _nodeDangChon.Ten,
                        _nodeDangChon.DinhDang,
                        _nodeDangChon.TenRap,
                        _nodeDangChon.TrangThai);
                }
            }
            else
                MessageBox.Show(thongBao, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        #endregion
    }
}
