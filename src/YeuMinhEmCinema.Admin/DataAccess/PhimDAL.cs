using System.Data;

namespace YeuMinhEmCinema.Admin;

public static class PhimDAL
{
    /// <summary>
    /// Kiểm tra quyền PHIM_XEM rồi gọi sp_YMC_LayPhimKemTheLoaiAdmin để tìm phim kèm thể loại theo bộ lọc.
    /// </summary>
    /// <param name="tuKhoa">Từ khóa tìm kiếm theo các trường được truy vấn; rỗng hoặc null để bỏ lọc từ khóa.</param>
    /// <param name="trangThai">Trạng thái cần lưu hoặc lọc; null trong tra cứu để bỏ điều kiện trạng thái.</param>
    /// <returns>Bảng phim dùng trên màn hình quản lý.</returns>
    public static DataTable LayDanhSachPhim(string? tuKhoa = null, string? trangThai = null)
    {
        Db.Require("PHIM_XEM");

        return Db.Table(
            "dbo.sp_YMC_LayPhimKemTheLoaiAdmin",
            ("@NguoiThucHien", Db.Actor),
            ("@TuKhoa", string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim()),
            ("@TrangThai", trangThai is null or "Tất cả" or "Tất cả trạng thái" ? null : trangThai));
    }

    /// <summary>
    /// Kiểm tra quyền PHIM_XEM rồi đọc một phim theo mã để nạp form sửa.
    /// </summary>
    /// <param name="maPhim">Mã phim được chọn để tra cứu hoặc lưu dữ liệu.</param>
    /// <returns>Dòng phim hoặc null nếu không tìm thấy.</returns>
    public static DataRow? LayPhimTheoMa(int maPhim)
    {
        Db.Require("PHIM_XEM");

        return Db.First(Db.Query("SELECT * FROM dbo.Phim WHERE MaPhim=@M", ("@M", maPhim)));
    }

    /// <summary>
    /// Lưu thông tin phim qua sp_YMC_LuuPhim, kèm tài khoản thực hiện; bắt lỗi và chuyển thành kết quả cho form.
    /// </summary>
    /// <param name="ma">Mã phim cần sửa; null để thêm mới.</param>
    /// <param name="ten">Tên phim cần lưu.</param>
    /// <param name="mota">Nội dung mô tả phim, có thể rỗng.</param>
    /// <param name="thoiluong">Thời lượng phim tính bằng phút.</param>
    /// <param name="ngay">Ngày khởi chiếu cần lưu cho phim.</param>
    /// <param name="tuoi">Mã giới hạn độ tuổi của phim.</param>
    /// <param name="poster">Đường dẫn poster được lưu cho phim, có thể rỗng.</param>
    /// <param name="trailer">Đường dẫn trailer được lưu cho phim, có thể rỗng.</param>
    /// <param name="tt">Trạng thái chiếu cần lưu cho phim.</param>
    /// <returns>Cờ thành công và thông báo lưu hoặc lỗi.</returns>
    private static (bool, string) Luu(
        int? ma,
        string ten,
        string? mota,
        int thoiluong,
        DateTime ngay,
        string tuoi,
        string? poster,
        string? trailer,
        string tt)
    {
        try
        {
            Db.Call(
                "dbo.sp_YMC_LuuPhim",
                ("@NguoiThucHien", Db.Actor),
                ("@MaPhim", ma),
                ("@TenPhim", ten.Trim()),
                ("@MoTa", mota),
                ("@ThoiLuong", thoiluong),
                ("@NgayKhoiChieu", ngay.Date),
                ("@GioiHanTuoi", tuoi),
                ("@Poster", poster),
                ("@Trailer", trailer),
                ("@TrangThai", tt));

            return (true, "Đã lưu phim.");
        }
        catch (Exception e)
        {
            return (false, Db.Error(e));
        }
    }

    /// <summary>
    /// Thêm phim bằng hàm Luu với mã phim null để thủ tục thực hiện nhánh tạo mới.
    /// </summary>
    /// <param name="tenPhim">Tên phim cần lưu.</param>
    /// <param name="moTa">Nội dung mô tả phim, có thể rỗng.</param>
    /// <param name="thoiLuong">Thời lượng phim tính bằng phút.</param>
    /// <param name="ngayKhoiChieu">Ngày khởi chiếu của phim.</param>
    /// <param name="gioiHanTuoi">Mã giới hạn độ tuổi của phim.</param>
    /// <param name="poster">Đường dẫn poster được lưu cho phim, có thể rỗng.</param>
    /// <param name="trailer">Đường dẫn trailer được lưu cho phim, có thể rỗng.</param>
    /// <param name="trangThai">Trạng thái phim, rạp, phòng hoặc suất cần lưu theo chức năng của hàm.</param>
    /// <returns>Cờ thành công và thông báo từ Luu.</returns>
    public static (bool thanhCong, string thongBao) ThemPhim(
        string tenPhim,
        string? moTa,
        int thoiLuong,
        DateTime ngayKhoiChieu,
        string gioiHanTuoi,
        string? poster,
        string? trailer,
        string trangThai)
    {
        return Luu(null, tenPhim, moTa, thoiLuong, ngayKhoiChieu, gioiHanTuoi, poster, trailer, trangThai);
    }

    /// <summary>
    /// Cập nhật phim đã chọn bằng hàm Luu với mã phim hiện có.
    /// </summary>
    /// <param name="maPhim">Mã phim được chọn để tra cứu hoặc lưu dữ liệu.</param>
    /// <param name="tenPhim">Tên phim cần lưu.</param>
    /// <param name="moTa">Nội dung mô tả phim, có thể rỗng.</param>
    /// <param name="thoiLuong">Thời lượng phim tính bằng phút.</param>
    /// <param name="ngayKhoiChieu">Ngày khởi chiếu của phim.</param>
    /// <param name="gioiHanTuoi">Mã giới hạn độ tuổi của phim.</param>
    /// <param name="poster">Đường dẫn poster được lưu cho phim, có thể rỗng.</param>
    /// <param name="trailer">Đường dẫn trailer được lưu cho phim, có thể rỗng.</param>
    /// <param name="trangThai">Trạng thái phim, rạp, phòng hoặc suất cần lưu theo chức năng của hàm.</param>
    /// <returns>Cờ thành công và thông báo từ Luu.</returns>
    public static (bool thanhCong, string thongBao) CapNhatPhim(
        int maPhim,
        string tenPhim,
        string? moTa,
        int thoiLuong,
        DateTime ngayKhoiChieu,
        string gioiHanTuoi,
        string? poster,
        string? trailer,
        string trangThai)
    {
        return Luu(maPhim, tenPhim, moTa, thoiLuong, ngayKhoiChieu, gioiHanTuoi, poster, trailer, trangThai);
    }

    /// <summary>
    /// Đọc phim hiện tại rồi lưu lại với trạng thái Ngừng chiếu; giữ các trường thông tin đọc được của phim.
    /// </summary>
    /// <param name="maPhim">Mã phim được chọn để tra cứu hoặc lưu dữ liệu.</param>
    /// <returns>Cờ thành công và thông báo; trả lỗi nếu không tìm thấy phim.</returns>
    public static (bool thanhCong, string thongBao) NgungChieuPhim(int maPhim)
    {
        try
        {
            var r = LayPhimTheoMa(maPhim) ?? throw new ArgumentException("Không tìm thấy phim.");

            return Luu(
                maPhim,
                (string)r["TenPhim"],
                r["MoTa"] as string,
                (int)r["ThoiLuong"],
                (DateTime)r["NgayKhoiChieu"],
                (string)r["GioiHanTuoi"],
                r["Poster"] as string,
                r["Trailer"] as string,
                "Ngừng chiếu");
        }
        catch (Exception e)
        {
            return (false, Db.Error(e));
        }
    }
}
