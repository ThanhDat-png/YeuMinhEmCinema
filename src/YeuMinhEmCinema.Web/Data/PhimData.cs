using System.Data;
using Microsoft.Data.SqlClient;
using static YeuMinhEmCinema.Web.Data.WebDb;

namespace YeuMinhEmCinema.Web.Data;
/// <summary>Danh mục công khai và lịch chỉ gồm suất được phép bán theo thủ tục SQL.</summary>
public class PhimData
{
    private readonly WebDb db;
    /// <summary>
    /// Nhận WebDb từ DI để phục vụ dữ liệu phim, rạp và lịch chiếu công khai.
    /// </summary>
    /// <param name="db">Thành phần kết nối và thực thi lệnh SQL dùng chung của Web.</param>
    public PhimData(WebDb db)
    {
        this.db = db;
    }

    /// <summary>
    /// Đọc danh mục phim Đang chiếu, Sắp chiếu để nạp bộ lọc lịch chiếu Web.
    /// </summary>
    /// <returns>Bảng mã và tên phim sắp theo tên.</returns>
    public virtual DataTable DanhSach()
    {
        return db.Table(
            "SELECT MaPhim,TenPhim FROM dbo.Phim WHERE TrangThai IN(N'Đang chiếu',N'Sắp chiếu') ORDER BY TenPhim");
    }

    /// <summary>
    /// Đọc các rạp đang hoạt động để hiển thị danh mục và làm bộ lọc.
    /// </summary>
    /// <returns>Bảng mã, tên và địa chỉ rạp.</returns>
    public virtual DataTable Rap()
    {
        return db.Table("SELECT MaRap,TenRap,DiaChi FROM dbo.Rap WHERE TrangThai=N'Đang hoạt động' ORDER BY MaRap");
    }

    /// <summary>
    /// Gọi sp_YMC_WebChiTietPhim để lấy phim được công khai theo mã.
    /// </summary>
    /// <param name="id">Mã phim cần xem chi tiết.</param>
    /// <returns>Dòng chi tiết hoặc null khi thủ tục không trả phim.</returns>
    public virtual DataRow? ChiTiet(int id)
    {
        var table = db.Table("dbo.sp_YMC_WebChiTietPhim", true, P("@MaPhim", id));

        return table.Rows.Count == 0 ? null : table.Rows[0];
    }

    /// <summary>Lấy tối đa 18 suất tương lai, gần nhất trước; không bắt khách đoán ngày có lịch.</summary>
    /// <remarks>Tra tối đa 18 suất mở bán trong tương lai với phim, rạp, phòng đủ điều kiện; đếm ghế hoạt động chưa bị đơn đã trả hoặc đơn giữ còn hạn chiếm.</remarks>
    /// <param name="phim">Mã phim được chọn; null nếu không giới hạn phim trong bộ lọc cho phép rỗng.</param>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <returns>Bảng suất gần nhất theo bộ lọc, kèm số ghế trống.</returns>
    public virtual DataTable GanNhat(int? phim, int? rap, DateTime? ngay = null)
    {
        return db.Table(
            """
            SELECT TOP (18) s.MaSuatChieu,f.MaPhim,f.TenPhim,f.Poster,r.MaRap,r.TenRap,r.DiaChi,p.TenPhong,p.DinhDang,
                s.GioBatDau,s.GioKetThuc,
                (SELECT COUNT(*) FROM dbo.Ghe g
                 WHERE g.MaPhong=p.MaPhong AND g.TrangThai=N'Hoạt động'
                 AND NOT EXISTS(
                    SELECT 1 FROM dbo.GiuGhe h JOIN dbo.DonHang d ON d.MaDonHang=h.MaDonHang
                    WHERE h.MaSuatChieu=s.MaSuatChieu AND h.MaGhe=g.MaGhe
                    AND (d.TrangThai='DA_THANH_TOAN' OR
                        (d.TrangThai='CHO_THANH_TOAN' AND d.HanThanhToanUtc>SYSUTCDATETIME())))) SoGheTrong
            FROM dbo.SuatChieu s JOIN dbo.Phim f ON f.MaPhim=s.MaPhim
            JOIN dbo.PhongChieu p ON p.MaPhong=s.MaPhong JOIN dbo.Rap r ON r.MaRap=p.MaRap
            WHERE (@Phim IS NULL OR s.MaPhim=@Phim) AND (@Rap IS NULL OR r.MaRap=@Rap)
                AND (@Ngay IS NULL OR (s.GioBatDau>=@Ngay AND s.GioBatDau<DATEADD(DAY,1,@Ngay)))
                AND s.GioBatDau>dbo.fn_YMC_GioVietNam() AND s.TrangThai=N'Mở bán'
                AND f.TrangThai=N'Đang chiếu' AND p.TrangThai=N'Đang hoạt động'
                AND r.TrangThai=N'Đang hoạt động'
            ORDER BY s.GioBatDau,r.MaRap,s.MaSuatChieu
            """,
            false,
            new SqlParameter("@Phim", SqlDbType.Int)
            {
                Value = (object?)phim ?? DBNull.Value
            },
            new SqlParameter("@Rap", SqlDbType.Int)
            {
                Value = (object?)rap ?? DBNull.Value
            },
            new SqlParameter("@Ngay", SqlDbType.DateTime2)
            {
                Value = (object?)ngay?.Date ?? DBNull.Value
            });
    }

    /// <summary>Mỗi phim xuất hiện một lần nếu có suất tương lai đang mở bán tại rạp.</summary>
    /// <remarks>Gom phim đang chiếu có suất mở bán trong tương lai tại rạp hoạt động và lấy giờ suất gần nhất của từng phim.</remarks>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu.</param>
    /// <returns>Bảng phim tại rạp sắp theo suất gần nhất.</returns>
    public virtual DataTable PhimTaiRap(int rap)
    {
        return db.Table(
            """
            SELECT f.MaPhim,f.TenPhim,f.Poster,f.ThoiLuong,f.GioiHanTuoi,
                MIN(s.GioBatDau) AS SuatGanNhat
            FROM dbo.Phim f
            JOIN dbo.SuatChieu s ON s.MaPhim=f.MaPhim
            JOIN dbo.PhongChieu p ON p.MaPhong=s.MaPhong
            JOIN dbo.Rap r ON r.MaRap=p.MaRap
            WHERE r.MaRap=@Rap AND r.TrangThai=N'Đang hoạt động'
                AND p.TrangThai=N'Đang hoạt động'
                AND f.TrangThai=N'Đang chiếu' AND s.TrangThai=N'Mở bán'
                AND s.GioBatDau>dbo.fn_YMC_GioVietNam()
            GROUP BY f.MaPhim,f.TenPhim,f.Poster,f.ThoiLuong,f.GioiHanTuoi
            ORDER BY MIN(s.GioBatDau),f.MaPhim
            """,
            false,
            P("@Rap", rap));
    }

    /// <summary>
    /// Gọi sp_YMC_WebLichChieu để lấy suất của một phim theo ngày và rạp tùy chọn.
    /// </summary>
    /// <param name="phim">Mã phim được chọn để tra cứu hoặc lưu dữ liệu.</param>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <returns>Bảng lịch chiếu do thủ tục trả về.</returns>
    public virtual DataTable Lich(int phim, int? rap, DateTime ngay)
    {
        return db.Table("dbo.sp_YMC_WebLichChieu", true, P("@MaPhim", phim), P("@Ngay", ngay.Date), P("@MaRap", rap));
    }
}
