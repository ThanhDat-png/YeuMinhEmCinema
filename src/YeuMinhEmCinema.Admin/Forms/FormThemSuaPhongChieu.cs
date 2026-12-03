using System.Data;

namespace YeuMinhEmCinema.Admin
{
    public partial class FormThemSuaPhongChieu : Form
    {
        private readonly int _maPhong = 0;
        private readonly int _maRapMacDinh = 0;
        private readonly bool _laChucNangSua = false;
        /// <summary>
        /// Khởi tạo form ở chế độ Thêm phòng chiếu mới.
        /// </summary>
        /// <remarks>Khởi tạo form thêm phòng, nạp rạp và đặt định dạng, trạng thái mặc định.</remarks>
        /// <param name="maRapMacDinh">Mã rạp chọn sẵn khi thêm phòng; 0 nếu chưa chỉ định.</param>
        public FormThemSuaPhongChieu(int maRapMacDinh = 0)
        {
            InitializeComponent();
            _maRapMacDinh = maRapMacDinh;
            _laChucNangSua = false;
            lblTieuDeForm.Text = "🎬 THÊM PHÒNG CHIẾU MỚI";
            btnLuu.Text = "Thêm phòng";
            NapDanhSachRap();
            cboDinhDang.SelectedIndex = 0; // 2D Digital
            cboTrangThai.SelectedIndex = 0; // Đang hoạt động
        }

        /// <summary>
        /// Khởi tạo form ở chế độ Sửa phòng chiếu.
        /// </summary>
        /// <remarks>Khởi tạo form sửa phòng và nạp phòng theo mã; thân hàm luôn đặt chế độ sửa thành true.</remarks>
        /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
        /// <param name="laChucNangSua">Tham số hiện không được đọc; constructor luôn đặt form ở chế độ sửa.</param>
        public FormThemSuaPhongChieu(int maPhong, bool laChucNangSua) : this()
        {
            _maPhong = maPhong;
            _laChucNangSua = true;
            lblTieuDeForm.Text = $"🎬 CHỈNH SỬA PHÒNG CHIẾU (MÃ: {_maPhong})";
            btnLuu.Text = "Cập nhật";
            TaiDuLieuPhongCu();
        }

        /// <summary>
        /// Nạp rạp qua RapDAL vào hộp chọn và ưu tiên mã rạp mặc định nếu được truyền vào.
        /// </summary>
        private void NapDanhSachRap()
        {
            try
            {
                DataTable dtRap = RapDAL.LayDanhSachRap();
                cboRap.DataSource = dtRap;
                cboRap.DisplayMember = "TenRap";
                cboRap.ValueMember = "MaRap";

                if (_maRapMacDinh > 0)
                {
                    cboRap.SelectedValue = _maRapMacDinh;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Lỗi khi tải danh sách cụm rạp:\n" + ex.Message,
                    "Lỗi nạp dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Đọc phòng qua PhongChieuDAL để điền rạp, tên, định dạng, trạng thái; đóng form khi không đọc được dữ liệu.
        /// </summary>
        private void TaiDuLieuPhongCu()
        {
            try
            {
                DataRow? row = PhongChieuDAL.LayPhongTheoMa(_maPhong);

                if (row == null)
                {
                    MessageBox.Show(
                        $"Không tìm thấy dữ liệu phòng chiếu có mã {_maPhong}.",
                        "Không tìm thấy",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    Close();

                    return;
                }

                if (row["MaRap"] != DBNull.Value)
                {
                    cboRap.SelectedValue = Convert.ToInt32(row["MaRap"]);
                }

                txtTenPhong.Text = row["TenPhong"]?.ToString() ?? "";
                string dinhDang = row["DinhDang"]?.ToString() ?? "2D Digital";
                int idxDinhDang = cboDinhDang.Items.IndexOf(dinhDang);

                if (idxDinhDang < 0)
                {
                    cboDinhDang.Items.Add(dinhDang);
                    idxDinhDang = cboDinhDang.Items.Count - 1;
                }

                cboDinhDang.SelectedIndex = idxDinhDang;
                string trangThai = row["TrangThai"]?.ToString() ?? "Đang hoạt động";
                int idxTrangThai = cboTrangThai.Items.IndexOf(trangThai);
                cboTrangThai.SelectedIndex = idxTrangThai >= 0 ? idxTrangThai : 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Lỗi khi nạp dữ liệu phòng chiếu:\n" + ex.Message,
                    "Lỗi hệ thống",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                Close();
            }
        }

        /// <summary>
        /// Kiểm tra rạp và tên phòng rồi gọi PhongChieuDAL.ThemPhong hoặc CapNhatPhong; trả OK nếu lưu thành công.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnLuu_Click(object sender, EventArgs e)
        {
            if (cboRap.SelectedValue == null)
            {
                MessageBox.Show(
                    "Vui lòng chọn cụm rạp cho phòng chiếu.",
                    "Thiếu thông tin",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                cboRap.Focus();

                return;
            }

            int maRap = Convert.ToInt32(cboRap.SelectedValue);
            string tenPhong = txtTenPhong.Text.Trim();
            string dinhDang = cboDinhDang.SelectedItem?.ToString() ?? "2D Digital";
            string trangThai = cboTrangThai.SelectedItem?.ToString() ?? "Đang hoạt động";

            if (string.IsNullOrWhiteSpace(tenPhong))
            {
                MessageBox.Show("Vui lòng nhập tên phòng chiếu.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTenPhong.Focus();

                return;
            }

            bool thanhCong;
            string thongBao;

            if (_laChucNangSua)
            {
                (thanhCong, thongBao) = PhongChieuDAL.CapNhatPhong(_maPhong, maRap, tenPhong, dinhDang, trangThai);
            }
            else
            {
                (thanhCong, thongBao, _) = PhongChieuDAL.ThemPhong(maRap, tenPhong, dinhDang, trangThai);
            }

            if (thanhCong)
            {
                MessageBox.Show(thongBao, "Thông báo thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show(thongBao, "Lỗi lưu phòng chiếu", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Đóng form phòng chiếu với kết quả Cancel khi bấm hủy.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnHuy_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
