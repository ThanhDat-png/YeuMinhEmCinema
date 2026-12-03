using Microsoft.Data.SqlClient;
using System.Data;

namespace YeuMinhEmCinema.Admin;

public static class SuatChieuDAL
{
    /// <summary>
    /// Tạo đối tượng kết nối theo CauHinh để các thao tác lịch chiếu sử dụng; chưa mở kết nối tại đây.
    /// </summary>
    /// <returns>Kết nối SQL chưa mở.</returns>
    private static SqlConnection KetNoi()
    {
        return new(CauHinh.ChuoiKetNoi);
    }

    /// <summary>
    /// Đọc dữ liệu lịch chiếu bằng SqlDataAdapter; procedure được thêm người thao tác, còn lệnh SQL trực tiếp được kiểm quyền LICH_CHIEU_XEM.
    /// </summary>
    /// <param name="cmd">Lệnh SQL hoặc procedure cần đọc dữ liệu.</param>
    /// <returns>Bảng kết quả của lệnh.</returns>
    private static DataTable Doc(SqlCommand cmd)
    {
        if (cmd.CommandType == CommandType.StoredProcedure)
            cmd.Parameters.Add("@NguoiThucHien", SqlDbType.Int).Value = Db.Actor;
        else
            Db.Require("LICH_CHIEU_XEM");

        using var cn = KetNoi();
        cmd.Connection = cn;
        using var da = new SqlDataAdapter(cmd);
        var dt = new DataTable();
        da.Fill(dt);

        return dt;
    }

    /// <summary>
    /// Thêm tham số số nguyên có thể rỗng vào lệnh lịch chiếu, dùng DBNull khi không chọn bộ lọc.
    /// </summary>
    /// <param name="c">Lệnh SQL cần gắn tham số.</param>
    /// <param name="ten">Tên tham số SQL cần thêm.</param>
    /// <param name="value">Số nguyên cần gắn; null được đổi thành DBNull.</param>
    private static void So(SqlCommand c, string ten, int? value)
    {
        c.Parameters.Add(ten, SqlDbType.Int).Value = (object?)value ?? DBNull.Value;
    }

    /// <summary>
    /// Thêm tham số ngày vào lệnh lịch chiếu, bỏ phần giờ và dùng DBNull nếu giá trị rỗng.
    /// </summary>
    /// <param name="c">Lệnh SQL cần gắn tham số.</param>
    /// <param name="ten">Tên tham số SQL cần thêm.</param>
    /// <param name="value">Ngày cần gắn, bỏ phần giờ; null được đổi thành DBNull.</param>
    private static void Ngay(SqlCommand c, string ten, DateTime? value)
    {
        c.Parameters.Add(ten, SqlDbType.Date).Value = (object?)value?.Date ?? DBNull.Value;
    }

    /// <summary>
    /// Tra suất chiếu trong phạm vi rạp được phép, kết hợp phim, phòng và giờ dọn xong; áp dụng các bộ lọc trên màn hình lịch.
    /// </summary>
    /// <param name="tuNgay">Ngày bắt đầu bộ lọc, null để không giới hạn đầu khoảng.</param>
    /// <param name="denNgay">Ngày cuối bộ lọc được tính gồm cả ngày này, null để không giới hạn cuối khoảng.</param>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <param name="maPhim">Mã phim được chọn; null nếu không giới hạn phim trong bộ lọc cho phép rỗng.</param>
    /// <param name="trangThai">Trạng thái cần lưu hoặc lọc; null trong tra cứu để bỏ điều kiện trạng thái.</param>
    /// <param name="tuKhoa">Từ khóa tìm kiếm theo các trường được truy vấn; rỗng hoặc null để bỏ lọc từ khóa.</param>
    /// <returns>Bảng suất chiếu sắp theo giờ bắt đầu và mã suất.</returns>
    public static DataTable LayDanhSachSuatChieu(
        DateTime? tuNgay = null,
        DateTime? denNgay = null,
        int? maRap = null,
        int? maPhong = null,
        int? maPhim = null,
        string? trangThai = null,
        string? tuKhoa = null)
    {
        using var c = new SqlCommand(
            @"SELECT sc.MaSuatChieu,p.TenPhim,r.TenRap,pc.TenPhong,
            pc.DinhDang,sc.GioBatDau,sc.GioKetThuc,sc.PhutDonPhong,
            DATEADD(MINUTE,sc.PhutDonPhong,sc.GioKetThuc) AS GioSanSang,sc.TrangThai,
            sc.MaPhim,sc.MaPhong,r.MaRap
            FROM dbo.SuatChieu sc JOIN dbo.Phim p ON p.MaPhim=sc.MaPhim
            JOIN dbo.PhongChieu pc ON pc.MaPhong=sc.MaPhong JOIN dbo.Rap r ON r.MaRap=pc.MaRap
            WHERE dbo.fn_YMC_CoPhamViRap(@A,r.MaRap)=1 AND (@Tu IS NULL OR sc.GioBatDau>=@Tu)
              AND (@Den IS NULL OR sc.GioBatDau<DATEADD(DAY,1,@Den))
              AND (@Rap IS NULL OR r.MaRap=@Rap) AND (@Phong IS NULL OR sc.MaPhong=@Phong)
              AND (@Phim IS NULL OR sc.MaPhim=@Phim) AND (@TT IS NULL OR sc.TrangThai=@TT)
              AND (@TK IS NULL OR p.TenPhim LIKE @TK)
            ORDER BY sc.GioBatDau,sc.MaSuatChieu;");
        So(c, "@A", Db.Actor);
        Ngay(c, "@Tu", tuNgay);
        Ngay(c, "@Den", denNgay);
        So(c, "@Rap", maRap);
        So(c, "@Phong", maPhong);
        So(c, "@Phim", maPhim);
        c.Parameters.Add("@TT", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(trangThai) ? DBNull.Value : trangThai;
        c.Parameters.Add("@TK", SqlDbType.NVarChar, 402).Value = string.IsNullOrWhiteSpace(tuKhoa) ? DBNull.Value : "%" + tuKhoa.Trim() + "%";

        return Doc(c);
    }

    /// <summary>
    /// Đọc danh sách rạp rồi loại những rạp ngoài Db.Raps; có thể chỉ lấy rạp đang hoạt động để xếp lịch.
    /// </summary>
    /// <param name="hoatDong">True để chỉ nạp lựa chọn đáp ứng điều kiện hoạt động trong truy vấn.</param>
    /// <returns>Bảng rạp được phép lựa chọn.</returns>
    public static DataTable LayRap(bool hoatDong = false)
    {
        using var c = new SqlCommand(
            "SELECT MaRap,TenRap FROM dbo.Rap " + (hoatDong ? "WHERE TrangThai=N'Đang hoạt động' " : "") + "ORDER BY MaRap;");
        var result = Doc(c);
        var allowed = Db.Raps().AsEnumerable().Select(r => (int)r["MaRap"]).ToHashSet();

        foreach (DataRow r in result.Rows.Cast<DataRow>().ToArray())
            if (!allowed.Contains((int)r["MaRap"]))
                result.Rows.Remove(r);

        return result;
    }

    /// <summary>
    /// Đọc phim phục vụ bộ lọc hoặc xếp lịch; khi xếp lịch chỉ lấy phim Sắp chiếu và Đang chiếu.
    /// </summary>
    /// <param name="xepLich">True để chỉ lấy phim Sắp chiếu hoặc Đang chiếu cho chức năng xếp lịch.</param>
    /// <returns>Bảng phim có thời lượng và ngày khởi chiếu.</returns>
    public static DataTable LayPhim(bool xepLich = false)
    {
        using var c = new SqlCommand(
            "SELECT MaPhim,TenPhim,ThoiLuong,NgayKhoiChieu FROM dbo.Phim " + (xepLich ? "WHERE TrangThai IN(N'Sắp chiếu',N'Đang chiếu') " : "") + "ORDER BY TenPhim,MaPhim;");

        return Doc(c);
    }

    /// <summary>
    /// Đọc phòng trong phạm vi quyền và rạp đã chọn; chế độ hoạt động yêu cầu cả rạp, phòng hoạt động và có ghế hoạt động.
    /// </summary>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="hoatDong">True để chỉ nạp lựa chọn đáp ứng điều kiện hoạt động trong truy vấn.</param>
    /// <returns>Bảng phòng đủ điều kiện theo chế độ tra cứu.</returns>
    public static DataTable LayPhong(int? maRap, bool hoatDong = false)
    {
        using var c = new SqlCommand(
            @"SELECT p.MaPhong,p.TenPhong,p.DinhDang FROM dbo.PhongChieu p
            JOIN dbo.Rap r ON r.MaRap=p.MaRap WHERE dbo.fn_YMC_CoPhamViRap(@A,p.MaRap)=1 AND (@Rap IS NULL OR p.MaRap=@Rap) " + (hoatDong ? @"AND p.TrangThai=N'Đang hoạt động' AND r.TrangThai=N'Đang hoạt động'
            AND EXISTS(SELECT 1 FROM dbo.Ghe g WHERE g.MaPhong=p.MaPhong AND g.TrangThai=N'Hoạt động') " : "") + "ORDER BY p.MaPhong;");
        So(c, "@A", Db.Actor);
        So(c, "@Rap", maRap);

        return Doc(c);
    }

    /// <summary>
    /// Tra lịch chiếm phòng từ đầu ngày đến đầu ngày kế tiếp qua LayLichPhongTrongKhoang.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <returns>Bảng suất giao với ngày xem, gồm thời gian dọn phòng.</returns>
    public static DataTable LayLichPhongTrongNgay(int maPhong, DateTime ngay)
    {
        return LayLichPhongTrongKhoang(maPhong, ngay.Date, ngay.Date.AddDays(1));
    }

    /// <summary>
    /// Tra các suất chưa hủy có khoảng chiếm phòng giao với khoảng xem; kiểm quyền theo rạp và tính cả thời gian dọn phòng.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <param name="tu">Mốc bắt đầu khoảng xem lịch.</param>
    /// <param name="den">Mốc cuối khoảng xem; phải sau mốc bắt đầu.</param>
    /// <returns>Bảng lịch phòng gồm suất qua ngày và giờ phòng sẵn sàng.</returns>
    public static DataTable LayLichPhongTrongKhoang(int maPhong, DateTime tu, DateTime den)
    {
        if (den <= tu)
        {
            throw new ArgumentException("Khoảng xem lịch không hợp lệ.");
        }

        // Bao gồm suất từ ngày trước còn chiếm phòng và thời gian dọn phòng.
        // Truy vấn có tham số; giữ nguyên kiểm quyền xem lịch và phạm vi rạp.
        using var c = new SqlCommand(
            @"SELECT sc.MaSuatChieu,p.TenPhim,sc.GioBatDau,sc.GioKetThuc,
            sc.PhutDonPhong,DATEADD(MINUTE,sc.PhutDonPhong,sc.GioKetThuc) AS GioSanSang,sc.TrangThai
            FROM dbo.SuatChieu sc JOIN dbo.Phim p ON p.MaPhim=sc.MaPhim
            WHERE sc.MaPhong=@Phong AND sc.TrangThai<>N'Đã hủy'
            AND sc.GioBatDau<@Den
            AND DATEADD(MINUTE,sc.PhutDonPhong,sc.GioKetThuc)>@Tu
            ORDER BY sc.GioBatDau,sc.MaSuatChieu;");
        Db.Require("LICH_CHIEU_XEM", Db.RoomRap(maPhong));
        So(c, "@Phong", maPhong);
        var tuParameter = c.Parameters.Add("@Tu", SqlDbType.DateTime2);
        tuParameter.Scale = 0;
        tuParameter.Value = tu;
        var denParameter = c.Parameters.Add("@Den", SqlDbType.DateTime2);
        denParameter.Scale = 0;
        denParameter.Value = den;

        return Doc(c);
    }

    /// <summary>
    /// Chuẩn bị lệnh procedure thêm hoặc sửa suất, gắn phim, phòng, giờ bắt đầu, số phút dọn và mã suất khi có.
    /// </summary>
    /// <param name="ten">Tên stored procedure thêm hoặc sửa suất.</param>
    /// <param name="maPhim">Mã phim được chọn để tra cứu hoặc lưu dữ liệu.</param>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <param name="gio">Thời điểm bắt đầu suất chiếu.</param>
    /// <param name="don">Số phút dọn phòng sau khi phim kết thúc.</param>
    /// <param name="ma">Mã suất khi sửa; null khi tạo lệnh thêm.</param>
    /// <returns>Lệnh SQL chưa thực thi.</returns>
    private static SqlCommand LenhSuat(string ten, int maPhim, int maPhong, DateTime gio, int don, int? ma = null)
    {
        var c = new SqlCommand(ten)
        {
            CommandType = CommandType.StoredProcedure
        };
        So(c, "@MaPhim", maPhim);
        So(c, "@MaPhong", maPhong);
        So(c, "@PhutDonPhong", don);
        var p = c.Parameters.Add("@GioBatDau", SqlDbType.DateTime2);
        p.Scale = 0;
        p.Value = gio;

        if (ma.HasValue)
            So(c, "@MaSuatChieu", ma);

        return c;
    }

    /// <summary>
    /// Tạo suất chiếu qua sp_YMC_AdminThemSuatChieu bằng LenhSuat và Doc.
    /// </summary>
    /// <param name="phim">Mã phim được chọn để tra cứu hoặc lưu dữ liệu.</param>
    /// <param name="phong">Mã phòng chiếu dùng để lưu suất.</param>
    /// <param name="gio">Thời điểm bắt đầu suất chiếu.</param>
    /// <param name="don">Số phút dọn phòng sau khi phim kết thúc.</param>
    /// <returns>Mã suất chiếu được tạo.</returns>
    public static int Them(int phim, int phong, DateTime gio, int don)
    {
        using var c = LenhSuat("dbo.sp_YMC_AdminThemSuatChieu", phim, phong, gio, don);
        var dt = Doc(c);

        return Convert.ToInt32(dt.Rows[0]["MaSuatChieu"]);
    }

    /// <summary>
    /// Lưu thay đổi suất chiếu qua sp_YMC_AdminSuaSuatChieu bằng LenhSuat và Doc.
    /// </summary>
    /// <param name="ma">Mã suất chiếu cần cập nhật.</param>
    /// <param name="phim">Mã phim được chọn để tra cứu hoặc lưu dữ liệu.</param>
    /// <param name="phong">Mã phòng chiếu dùng để lưu suất.</param>
    /// <param name="gio">Thời điểm bắt đầu suất chiếu.</param>
    /// <param name="don">Số phút dọn phòng sau khi phim kết thúc.</param>
    public static void Sua(int ma, int phim, int phong, DateTime gio, int don)
    {
        using var c = LenhSuat("dbo.sp_YMC_AdminSuaSuatChieu", phim, phong, gio, don, ma);
        Doc(c);
    }

    /// <summary>
    /// Gọi sp_YMC_AdminDoiTrangThaiSuat để đổi trạng thái suất với tài khoản đang thao tác.
    /// </summary>
    /// <param name="ma">Mã suất chiếu cần cập nhật.</param>
    /// <param name="trangThai">Trạng thái phim, rạp, phòng hoặc suất cần lưu theo chức năng của hàm.</param>
    public static void DoiTrangThai(int ma, string trangThai)
    {
        using var cn = KetNoi();
        using var c = new SqlCommand("dbo.sp_YMC_AdminDoiTrangThaiSuat", cn)
        {
            CommandType = CommandType.StoredProcedure
        };
        So(c, "@NguoiThucHien", Db.Actor);
        So(c, "@MaSuatChieu", ma);
        c.Parameters.Add("@TrangThaiMoi", SqlDbType.NVarChar, 30).Value = trangThai;
        cn.Open();
        c.ExecuteNonQuery();
    }

    /// <summary>
    /// Yêu cầu chọn rạp rồi gọi sp_YMC_AdminSaoChepLich ở chế độ xem trước hoặc ghi, kèm chữ ký kết quả đã xem nếu có.
    /// </summary>
    /// <param name="nguon">Ngày chứa lịch chiếu cần sao chép.</param>
    /// <param name="dich">Ngày nhận các suất sao chép.</param>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="phong">Mã phòng để lưu suất hoặc giới hạn sao chép; null khi chọn mọi phòng của rạp.</param>
    /// <param name="xem">True để xem trước; false để ghi các suất sao chép.</param>
    /// <param name="chuKy">Chữ ký từ lần xem trước dùng khi xác nhận sao chép, null nếu chưa có.</param>
    /// <returns>Bảng dự kiến sao chép hoặc kết quả ghi do procedure trả về.</returns>
    public static DataTable SaoChep(DateTime nguon, DateTime dich, int? rap, int? phong, bool xem, string? chuKy = null)
    {
        if (!rap.HasValue)
            throw new ArgumentException("Chọn một rạp để sao chép lịch.");

        using var c = new SqlCommand("dbo.sp_YMC_AdminSaoChepLich")
        {
            CommandType = CommandType.StoredProcedure
        };
        Ngay(c, "@NgayNguon", nguon);
        Ngay(c, "@NgayDich", dich);
        So(c, "@MaRap", rap);
        So(c, "@MaPhong", phong);
        c.Parameters.Add("@XemTruoc", SqlDbType.Bit).Value = xem;
        c.Parameters.Add("@ChuKy", SqlDbType.VarChar, 64).Value = (object?)chuKy ?? DBNull.Value;

        return Doc(c);
    }
}
