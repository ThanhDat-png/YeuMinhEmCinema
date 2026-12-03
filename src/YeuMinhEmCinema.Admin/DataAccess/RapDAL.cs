using System.Data;

namespace YeuMinhEmCinema.Admin;

public static class RapDAL
{
    /// <summary>
    /// Tra rạp trong phạm vi tài khoản bằng fn_YMC_CoPhamViRap, kèm số phòng và tổng số ghế; lọc tên, địa chỉ, trạng thái.
    /// </summary>
    /// <param name="tuKhoa">Từ khóa tìm kiếm theo các trường được truy vấn; rỗng hoặc null để bỏ lọc từ khóa.</param>
    /// <param name="trangThai">Trạng thái cần lưu hoặc lọc; null trong tra cứu để bỏ điều kiện trạng thái.</param>
    /// <returns>Bảng rạp cùng các số liệu tổng hợp.</returns>
    public static DataTable LayDanhSachRap(string? tuKhoa = null, string? trangThai = null)
    {
        Db.Require("RAP_XEM");

        return Db.Query(
            @"SELECT r.MaRap,r.TenRap,r.DiaChi,r.TrangThai,COUNT(DISTINCT p.MaPhong) SoLuongPhong,COUNT(g.MaGhe) TongSucChua
 FROM dbo.Rap r LEFT JOIN dbo.PhongChieu p ON p.MaRap=r.MaRap LEFT JOIN dbo.Ghe g ON g.MaPhong=p.MaPhong
 WHERE dbo.fn_YMC_CoPhamViRap(@A,r.MaRap)=1 AND(@TK IS NULL OR CHARINDEX(@TK,r.TenRap)>0 OR CHARINDEX(@TK,r.DiaChi)>0) AND(@TT IS NULL OR r.TrangThai=@TT)
 GROUP BY r.MaRap,r.TenRap,r.DiaChi,r.TrangThai ORDER BY r.MaRap",
            ("@A", Db.Actor),
            ("@TK", string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa),
            ("@TT", trangThai is null or "Tất cả" ? null : trangThai));
    }

    /// <summary>
    /// Kiểm tra quyền RAP_XEM với rạp được chọn rồi đọc thông tin rạp theo mã.
    /// </summary>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <returns>Dòng rạp hoặc null nếu không tìm thấy.</returns>
    public static DataRow? LayRapTheoMa(int maRap)
    {
        Db.Require("RAP_XEM", maRap);

        return Db.First(Db.Query("SELECT * FROM dbo.Rap WHERE MaRap=@M", ("@M", maRap)));
    }

    /// <summary>
    /// Thêm rạp qua sp_YMC_LuuRap, kèm người thao tác để xử lý tại SQL.
    /// </summary>
    /// <param name="tenRap">Tên rạp để lưu hoặc hiển thị trong cửa sổ.</param>
    /// <param name="diaChi">Địa chỉ rạp, có thể rỗng.</param>
    /// <param name="trangThai">Trạng thái phim, rạp, phòng hoặc suất cần lưu theo chức năng của hàm.</param>
    /// <returns>Cờ thành công, thông báo và mã rạp mới; mã bằng 0 khi lỗi.</returns>
    public static (bool thanhCong, string thongBao, int maRapMoi) ThemRap(string tenRap, string? diaChi, string trangThai)
    {
        try
        {
            var t = Db.Table(
                "dbo.sp_YMC_LuuRap",
                ("@NguoiThucHien", Db.Actor),
                ("@TenRap", tenRap),
                ("@DiaChi", diaChi),
                ("@TrangThai", trangThai));

            return (true, "Đã lưu rạp.", Convert.ToInt32(t.Rows[0][0]));
        }
        catch (Exception e)
        {
            return (false, Db.Error(e), 0);
        }
    }

    /// <summary>
    /// Cập nhật thông tin rạp qua sp_YMC_LuuRap và chuyển ngoại lệ thành thông báo cho form.
    /// </summary>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <param name="tenRap">Tên rạp để lưu hoặc hiển thị trong cửa sổ.</param>
    /// <param name="diaChi">Địa chỉ rạp, có thể rỗng.</param>
    /// <param name="trangThai">Trạng thái phim, rạp, phòng hoặc suất cần lưu theo chức năng của hàm.</param>
    /// <returns>Cờ thành công và thông báo.</returns>
    public static (bool thanhCong, string thongBao) CapNhatRap(int maRap, string tenRap, string? diaChi, string trangThai)
    {
        try
        {
            Db.Call(
                "dbo.sp_YMC_LuuRap",
                ("@NguoiThucHien", Db.Actor),
                ("@MaRap", maRap),
                ("@TenRap", tenRap),
                ("@DiaChi", diaChi),
                ("@TrangThai", trangThai));

            return (true, "Đã lưu rạp.");
        }
        catch (Exception e)
        {
            return (false, Db.Error(e));
        }
    }

    /// <summary>
    /// Đọc rạp hiện tại rồi gọi CapNhatRap với trạng thái mới, giữ tên và địa chỉ hiện có.
    /// </summary>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <param name="trangThaiMoi">Trạng thái mới cần ghi cho đối tượng đang chọn.</param>
    /// <returns>Cờ thành công và thông báo xử lý.</returns>
    public static (bool thanhCong, string thongBao) DoiTrangThaiRap(int maRap, string trangThaiMoi)
    {
        try
        {
            var r = LayRapTheoMa(maRap) ?? throw new ArgumentException("Không tìm thấy rạp.");

            return CapNhatRap(maRap, (string)r["TenRap"], r["DiaChi"] as string, trangThaiMoi);
        }
        catch (Exception e)
        {
            return (false, Db.Error(e));
        }
    }
}
