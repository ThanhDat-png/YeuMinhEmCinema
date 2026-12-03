using System.Data;

namespace YeuMinhEmCinema.Admin;

internal static class GiaoDichDAL
{
    /// <summary>
    /// Tìm suất bán tại quầy theo rạp, ngày và tên phim bằng sp_YMC_TimSuatTaiQuay, kèm tài khoản đang thao tác.
    /// </summary>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <param name="tenPhim">Tên phim; trong hàm tra cứu đây là từ khóa lọc tên phim.</param>
    /// <returns>Bảng suất chiếu phù hợp.</returns>
    internal static DataTable Suat(int rap, DateTime ngay, string? tenPhim = null)
    {
        return Db.Table(
            "dbo.sp_YMC_TimSuatTaiQuay",
            ("@NguoiThucHien", Db.Actor),
            ("@MaRap", rap),
            ("@Ngay", ngay.Date),
            ("@TenPhim", tenPhim));
    }

    /// <summary>
    /// Đọc suất mở bán theo rạp và ngày để nạp lựa chọn phim tại quầy.
    /// Khi có mã phim, chỉ lấy suất của đúng phim đó; kiểm tra quyền BAN_VE trong phạm vi rạp trước khi đọc.
    /// </summary>
    /// <param name="rap">Mã rạp được chọn tại quầy.</param>
    /// <param name="ngay">Ngày bắt đầu chiếu cần tra cứu.</param>
    /// <param name="maPhim">Mã phim cần lọc chính xác; null để lấy mọi phim có suất đủ điều kiện.</param>
    /// <returns>Bảng mã, tên phim và thông tin lựa chọn suất còn mở bán trong tương lai.</returns>
    internal static DataTable SuatTheoPhim(int rap, DateTime ngay, int? maPhim = null)
    {
        Db.Require("BAN_VE", rap);
        if (ngay.Date >= new DateTime(9999, 12, 31))
            throw new ArgumentException("Chọn ngày bán vé hợp lệ.");

        return Db.Query(
            @"SELECT s.MaSuatChieu,f.MaPhim,f.TenPhim,
                CONCAT(f.TenPhim,N' | ',CONVERT(VARCHAR(16),s.GioBatDau,120),N' | ',p.TenPhong,N' | ',p.DinhDang) TenHienThi
              FROM dbo.SuatChieu s JOIN dbo.Phim f ON f.MaPhim=s.MaPhim
              JOIN dbo.PhongChieu p ON p.MaPhong=s.MaPhong JOIN dbo.Rap r ON r.MaRap=p.MaRap
              WHERE p.MaRap=@Rap AND s.TrangThai=N'Mở bán' AND s.GioBatDau>dbo.fn_YMC_GioVietNam()
                AND s.GioBatDau>=@Ngay AND s.GioBatDau<DATEADD(DAY,1,@Ngay)
                AND p.TrangThai=N'Đang hoạt động' AND r.TrangThai=N'Đang hoạt động'
                AND f.TrangThai=N'Đang chiếu' AND (@Phim IS NULL OR f.MaPhim=@Phim)
              ORDER BY s.GioBatDau,s.MaSuatChieu",
            ("@Rap", rap), ("@Ngay", ngay.Date), ("@Phim", maPhim));
    }

    /// <summary>
    /// Xác định rạp của suất, kiểm tra quyền BAN_VE rồi gọi sp_YMC_SoDoGheTheoSuat để nạp ghế cho quầy.
    /// </summary>
    /// <param name="suat">Mã suất chiếu đang được chọn để đọc ghế hoặc tạo đơn.</param>
    /// <returns>Bảng trạng thái ghế theo suất.</returns>
    internal static DataTable Ghe(int suat)
    {
        int rap = Convert.ToInt32(
            Db.Query(
                "SELECT p.MaRap FROM dbo.SuatChieu s JOIN dbo.PhongChieu p ON p.MaPhong=s.MaPhong WHERE s.MaSuatChieu=@S",
                ("@S", suat)).Rows[0][0]);
        Db.Require("BAN_VE", rap);

        return Db.Table("dbo.sp_YMC_SoDoGheTheoSuat", ("@MaSuatChieu", suat));
    }

    /// <summary>
    /// Kiểm tra quyền BAN_VE rồi đọc các món có thể bán từ v_YMC_FnbMenu để chọn kèm vé.
    /// </summary>
    /// <returns>Bảng sản phẩm bắp nước đang có thể bán.</returns>
    internal static DataTable Fnb()
    {
        Db.Require("BAN_VE");

        return Db.Query(
            "SELECT MaSanPham,MaHang,TenSanPham,Nhom,DonGia FROM dbo.v_YMC_FnbMenu WHERE CoTheBan=1 ORDER BY Nhom,TenSanPham");
    }

    /// <summary>
    /// Tạo đơn giữ ghế kênh QUAY bằng sp_YMC_TaoDonGiuGhe, truyền danh sách ghế và bắp nước dưới dạng TVP.
    /// </summary>
    /// <param name="request">Mã yêu cầu giữ ghế, dùng lại cùng mã khi thử lại thao tác.</param>
    /// <param name="suat">Mã suất chiếu đang được chọn để đọc ghế hoặc tạo đơn.</param>
    /// <param name="ghe">Bảng mã ghế có cột MaGhe để truyền TVP.</param>
    /// <param name="fnb">Bảng sản phẩm và số lượng có cột MaSanPham, SoLuong để truyền TVP.</param>
    /// <param name="ten">Họ tên liên hệ của đơn tại quầy.</param>
    /// <param name="dt">Số điện thoại liên hệ của đơn.</param>
    /// <returns>Dòng kết quả đầu tiên của thủ tục tạo đơn.</returns>
    internal static DataRow Tao(Guid request, int suat, DataTable ghe, DataTable fnb, string ten, string dt)
    {
        return Db.Table(
            "dbo.sp_YMC_TaoDonGiuGhe",
            ("@NguoiThucHien", Db.Actor),
            ("@MaYeuCau", request),
            ("@MaSuatChieu", suat),
            ("@Kenh", "QUAY"),
            ("@DanhSachGhe", new Tvp("dbo.YMC_DanhSachGhe", ghe)),
            ("@DanhSachFnb", new Tvp("dbo.YMC_DanhSachFnb", fnb)),
            ("@HoTenLienHe", ten),
            ("@DienThoaiLienHe", dt)).Rows[0];
    }

    /// <summary>
    /// Đọc các bảng chi tiết đơn qua sp_YMC_XemChiTietDon, kèm người đang đăng nhập để thủ tục kiểm tra quyền.
    /// </summary>
    /// <param name="don">Mã đơn hàng cần đọc hoặc thực hiện thao tác.</param>
    /// <returns>Bộ bảng thông tin đơn, vé và bắp nước do thủ tục trả về.</returns>
    internal static DataSet ChiTiet(long don)
    {
        return Db.Call("dbo.sp_YMC_XemChiTietDon", ("@NguoiThucHien", Db.Actor), ("@MaDonHang", don));
    }

    /// <summary>
    /// Gửi xác nhận thu tiền tại quầy tới sp_YMC_XacNhanThanhToan với mã giao dịch, phương thức và số tiền.
    /// </summary>
    /// <param name="don">Mã đơn hàng cần đọc hoặc thực hiện thao tác.</param>
    /// <param name="ma">Mã giao dịch thu tiền để gửi tới thủ tục thanh toán.</param>
    /// <param name="pt">Mã phương thức thanh toán, được gửi cho thủ tục xác nhận thu tiền.</param>
    /// <param name="tien">Số tiền của đơn cần ghi nhận thanh toán.</param>
    internal static void Thu(long don, string ma, string pt, decimal tien)
    {
        Db.Call(
            "dbo.sp_YMC_XacNhanThanhToan",
            ("@NguoiThucHien", Db.Actor),
            ("@MaDonHang", don),
            ("@MaGiaoDich", ma),
            ("@PhuongThuc", pt),
            ("@SoTien", tien));
    }

    /// <summary>
    /// Gửi yêu cầu hủy đơn chưa thanh toán cùng lý do đến sp_YMC_HuyDonChuaThanhToan.
    /// </summary>
    /// <param name="don">Mã đơn hàng cần đọc hoặc thực hiện thao tác.</param>
    /// <param name="lydo">Lý do hủy đơn chưa thanh toán.</param>
    internal static void Huy(long don, string lydo)
    {
        Db.Call(
            "dbo.sp_YMC_HuyDonChuaThanhToan",
            ("@NguoiThucHien", Db.Actor),
            ("@MaDonHang", don),
            ("@LyDo", lydo));
    }

    internal sealed record TrangDon(DataTable DuLieu, int TongKetQua);
    /// <summary>
    /// Tra danh sách đơn Admin bằng sp_YMC_DanhSachDonAdmin, lọc theo rạp, ngày, trạng thái và từ khóa; mỗi trang có tối đa 50 dòng.
    /// </summary>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <param name="tu">Ngày đầu của bộ lọc đơn.</param>
    /// <param name="den">Ngày cuối của bộ lọc đơn, tính gồm ngày này.</param>
    /// <param name="tt">Trạng thái đơn cần lọc, null để lấy mọi trạng thái.</param>
    /// <param name="trang">Số trang cần đọc, bắt đầu từ 1.</param>
    /// <param name="tuKhoa">Từ khóa tìm kiếm theo các trường được truy vấn; rỗng hoặc null để bỏ lọc từ khóa.</param>
    /// <returns>Dữ liệu trang và tổng số kết quả lấy từ tham số đầu ra.</returns>
    internal static TrangDon Don(int rap, DateTime tu, DateTime den, string? tt, int trang = 1, string? tuKhoa = null)
    {
        using var command = Db.Command(
            "dbo.sp_YMC_DanhSachDonAdmin",
            true,
            ("@NguoiThucHien", Db.Actor),
            ("@MaRap", rap),
            ("@TuNgay", tu.Date),
            ("@DenNgay", den.Date),
            ("@TrangThai", tt),
            ("@Trang", trang),
            ("@KichThuocTrang", 50),
            ("@TuKhoa", tuKhoa));
        var count = command.Parameters.Add("@TongKetQua", System.Data.SqlDbType.Int);
        count.Direction = ParameterDirection.Output;
        var data = Db.Read(command).Tables[0];

        return new TrangDon(data, Convert.ToInt32(count.Value));
    }
}
