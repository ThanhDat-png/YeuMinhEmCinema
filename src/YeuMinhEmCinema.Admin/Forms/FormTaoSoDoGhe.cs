using System.Data;

namespace YeuMinhEmCinema.Admin
{
    public partial class FormTaoSoDoGhe : Form
    {
        private readonly int _maPhong;
        private readonly string _tenPhong;
        private readonly string _tenRap;
        /// <summary>
        /// Khởi tạo form tạo sơ đồ cho phòng, hiển thị rạp, phòng và nạp số ghế hiện có cùng danh mục loại ghế.
        /// </summary>
        /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
        /// <param name="tenPhong">Tên phòng để lưu hoặc hiển thị trong cửa sổ.</param>
        /// <param name="tenRap">Tên rạp để lưu hoặc hiển thị trong cửa sổ.</param>
        public FormTaoSoDoGhe(int maPhong, string tenPhong, string tenRap)
        {
            InitializeComponent();
            _maPhong = maPhong;
            _tenPhong = tenPhong;
            _tenRap = tenRap;
            lblThongTinPhong.Text = $"🎬 Phòng: {_tenPhong} | Cụm rạp: {_tenRap}";
            CapNhatSoGheHienTai();
            NapDanhSachLoaiGhe();
            CapNhatGiaiThichHang();
        }

        /// <summary>
        /// Đếm ghế của phòng qua GheDAL.DemSoGheCuaPhong và cập nhật nhãn sức chứa hiện có.
        /// </summary>
        private void CapNhatSoGheHienTai()
        {
            int soGhe = GheDAL.DemSoGheCuaPhong(_maPhong);
            lblSoGheHienTai.Text = $"Số ghế hiện có trong phòng: {soGhe} ghế";
        }

        /// <summary>
        /// Nạp danh mục loại ghế qua GheDAL và chọn loại đầu tiên làm mặc định nếu danh sách có dữ liệu.
        /// </summary>
        private void NapDanhSachLoaiGhe()
        {
            try
            {
                DataTable dtLoai = GheDAL.LayDanhSachLoaiGhe();
                cboLoaiGheMacDinh.DataSource = dtLoai;
                cboLoaiGheMacDinh.DisplayMember = "TenLoai";
                cboLoaiGheMacDinh.ValueMember = "MaLoai";

                if (cboLoaiGheMacDinh.Items.Count > 0)
                {
                    cboLoaiGheMacDinh.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi nạp danh sách loại ghế:\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Diễn giải số hàng nhập thành dải ký tự hàng từ A để người dùng xem trước phạm vi tạo ghế.
        /// </summary>
        private void CapNhatGiaiThichHang()
        {
            int soHang = (int)numSoHang.Value;
            char hangDau = 'A';
            char hangCuoi = (char)('A' + soHang - 1);
            lblGiaiThichHang.Text = $"(Tương ứng các hàng ghế từ {hangDau} đến {hangCuoi})";
        }

        /// <summary>
        /// Cập nhật mô tả dải hàng khi người dùng thay đổi số hàng cần tạo.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void numSoHang_ValueChanged(object sender, EventArgs e)
        {
            CapNhatGiaiThichHang();
        }

        /// <summary>
        /// Lấy cấu hình hàng, số ghế, loại ghế, yêu cầu xác nhận rồi gọi GheDAL.TaoSoDoGhe; trả OK khi tạo thành công.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnTaoSoDo_Click(object sender, EventArgs e)
        {
            int soHang = (int)numSoHang.Value;
            int soGheMoiHang = (int)numSoGheMoiHang.Value;

            if (cboLoaiGheMacDinh.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn loại ghế mặc định.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                return;
            }

            int maLoaiGhe = Convert.ToInt32(cboLoaiGheMacDinh.SelectedValue);
            DialogResult xacNhan = MessageBox.Show(
                $"Bạn có chắc chắn muốn tạo sơ đồ gồm {soHang} hàng và {soGheMoiHang} ghế/hàng cho phòng '{_tenPhong}'?\n\n(Hệ thống bảo đảm giữ nguyên toàn bộ ghế đã có, không xóa hoặc ghi đè).",
                "Xác nhận tạo sơ đồ ghế",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (xacNhan != DialogResult.Yes)
                return;

            var (thanhCong, thongBao, soGheDaTao, soGheBoQua) = GheDAL.TaoSoDoGhe(_maPhong, soHang, soGheMoiHang, maLoaiGhe);

            if (thanhCong)
            {
                MessageBox.Show(thongBao, "Thông báo thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show(thongBao, "Lỗi tạo sơ đồ ghế", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Đóng hộp thoại tạo sơ đồ với kết quả Cancel khi bấm đóng.
        /// </summary>
        /// <param name="sender">Đối tượng phát sinh sự kiện giao diện.</param>
        /// <param name="e">Thông tin sự kiện do WinForms truyền vào.</param>
        private void btnDong_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
