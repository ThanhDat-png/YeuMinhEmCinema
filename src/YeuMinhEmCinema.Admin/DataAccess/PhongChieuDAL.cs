using System.Data;

namespace YeuMinhEmCinema.Admin;

public static class PhongChieuDAL
{
    /// <summary>
    /// Tra phòng trên các rạp qua DanhSach với mã rạp null, phục vụ danh sách phòng tổng hợp.
    /// </summary>
    /// <param name="tuKhoa">Từ khóa tìm kiếm theo các trường được truy vấn; rỗng hoặc null để bỏ lọc từ khóa.</param>
    /// <returns>Bảng phòng do thủ tục tra cứu trả về.</returns>
    public static DataTable LayDanhSachTatCaPhong(string? tuKhoa = null)
    {
        return DanhSach(null, tuKhoa);
    }

    /// <summary>
    /// Tra các phòng thuộc rạp đã chọn qua DanhSach, không áp dụng từ khóa.
    /// </summary>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <returns>Bảng phòng của rạp.</returns>
    public static DataTable LayDanhSachPhongTheoRap(int maRap)
    {
        return DanhSach(maRap, null);
    }

    /// <summary>
    /// Gọi sp_YMC_TraCuuPhongAdmin với tài khoản hiện tại, mã rạp và từ khóa để tra phòng trong Admin.
    /// </summary>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="tuKhoa">Từ khóa tìm kiếm theo các trường được truy vấn; rỗng hoặc null để bỏ lọc từ khóa.</param>
    /// <returns>Bảng phòng phù hợp với bộ lọc và phạm vi quyền.</returns>
    private static DataTable DanhSach(int? rap, string? tuKhoa)
    {
        return Db.Table("dbo.sp_YMC_TraCuuPhongAdmin", ("@NguoiThucHien", Db.Actor), ("@TuKhoa", tuKhoa), ("@MaRap", rap));
    }

    /// <summary>
    /// Kiểm tra quyền RAP_XEM theo rạp của phòng rồi đọc phòng, tên rạp và số ghế đã tạo.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <returns>Dòng phòng hoặc null nếu không có kết quả.</returns>
    public static DataRow? LayPhongTheoMa(int maPhong)
    {
        Db.Require("RAP_XEM", Db.RoomRap(maPhong));

        return Db.First(
            Db.Query(
                "SELECT p.*,r.TenRap,(SELECT COUNT(*) FROM dbo.Ghe g WHERE g.MaPhong=p.MaPhong) SucChua FROM dbo.PhongChieu p JOIN dbo.Rap r ON r.MaRap=p.MaRap WHERE p.MaPhong=@P",
                ("@P", maPhong)));
    }

    /// <summary>
    /// Đếm ghế trong phòng sau khi kiểm tra quyền xem theo phạm vi rạp.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <returns>Số bản ghi ghế của phòng.</returns>
    public static int LaySucChuaPhong(int maPhong)
    {
        Db.Require("RAP_XEM", Db.RoomRap(maPhong));

        return Convert.ToInt32(Db.Query("SELECT COUNT(*) FROM dbo.Ghe WHERE MaPhong=@P", ("@P", maPhong)).Rows[0][0]);
    }

    /// <summary>
    /// Thêm phòng qua sp_YMC_LuuPhong; bắt lỗi để form nhận được thông báo thay vì ngoại lệ.
    /// </summary>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <param name="tenPhong">Tên phòng để lưu hoặc hiển thị trong cửa sổ.</param>
    /// <param name="dinhDang">Định dạng chiếu của phòng.</param>
    /// <param name="trangThai">Trạng thái phim, rạp, phòng hoặc suất cần lưu theo chức năng của hàm.</param>
    /// <returns>Cờ thành công, thông báo và mã phòng mới; mã bằng 0 khi lỗi.</returns>
    public static (bool thanhCong, string thongBao, int maPhongMoi) ThemPhong(int maRap, string tenPhong, string dinhDang, string trangThai)
    {
        try
        {
            var t = Db.Table(
                "dbo.sp_YMC_LuuPhong",
                ("@NguoiThucHien", Db.Actor),
                ("@MaRap", maRap),
                ("@TenPhong", tenPhong),
                ("@DinhDang", dinhDang),
                ("@TrangThai", trangThai));

            return (true, "Đã lưu phòng.", Convert.ToInt32(t.Rows[0][0]));
        }
        catch (Exception e)
        {
            return (false, Db.Error(e), 0);
        }
    }

    /// <summary>
    /// Cập nhật rạp, tên, định dạng và trạng thái của phòng qua sp_YMC_LuuPhong.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <param name="tenPhong">Tên phòng để lưu hoặc hiển thị trong cửa sổ.</param>
    /// <param name="dinhDang">Định dạng chiếu của phòng.</param>
    /// <param name="trangThai">Trạng thái phim, rạp, phòng hoặc suất cần lưu theo chức năng của hàm.</param>
    /// <returns>Cờ thành công và thông báo.</returns>
    public static (bool thanhCong, string thongBao) CapNhatPhong(int maPhong, int maRap, string tenPhong, string dinhDang, string trangThai)
    {
        try
        {
            Db.Call(
                "dbo.sp_YMC_LuuPhong",
                ("@NguoiThucHien", Db.Actor),
                ("@MaPhong", maPhong),
                ("@MaRap", maRap),
                ("@TenPhong", tenPhong),
                ("@DinhDang", dinhDang),
                ("@TrangThai", trangThai));

            return (true, "Đã lưu phòng.");
        }
        catch (Exception e)
        {
            return (false, Db.Error(e));
        }
    }

    /// <summary>
    /// Đọc phòng hiện tại rồi gọi CapNhatPhong với trạng thái mới, giữ các thông tin còn lại.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <param name="trangThaiMoi">Trạng thái mới cần ghi cho đối tượng đang chọn.</param>
    /// <returns>Cờ thành công và thông báo cập nhật hoặc lỗi.</returns>
    public static (bool thanhCong, string thongBao) DoiTrangThaiPhong(int maPhong, string trangThaiMoi)
    {
        try
        {
            var r = LayPhongTheoMa(maPhong) ?? throw new ArgumentException("Không tìm thấy phòng.");

            return CapNhatPhong(maPhong, (int)r["MaRap"], (string)r["TenPhong"], (string)r["DinhDang"], trangThaiMoi);
        }
        catch (Exception e)
        {
            return (false, Db.Error(e));
        }
    }
}
