using System.Data;
using Microsoft.Data.SqlClient;

namespace YeuMinhEmCinema.Admin;

public static class GiaVeFnbDAL
{
    /// <summary>
    /// Thực thi lệnh dữ liệu giá vé hoặc bắp nước; thêm người thao tác cho procedure, còn SQL trực tiếp được kiểm quyền theo bảng truy vấn.
    /// </summary>
    /// <param name="c">Lệnh truy vấn giá vé, bắp nước cần đọc.</param>
    /// <returns>Bảng dữ liệu do SqlDataAdapter nạp từ lệnh.</returns>
    private static DataTable Doc(SqlCommand c)
    {
        if (c.CommandType == CommandType.StoredProcedure)
            c.Parameters.Add("@NguoiThucHien", SqlDbType.Int).Value = Db.Actor;
        else
            Db.Require(
                c.CommandText.Contains("dbo.GiaVe")
                    || c.CommandText.Contains("dbo.LoaiGhe")
                    || c.CommandText.Contains("dbo.PhongChieu") ? "GIA_VE_XEM" : "FNB_XEM");

        using var cn = new SqlConnection(CauHinh.ChuoiKetNoi);
        c.Connection = cn;
        using var da = new SqlDataAdapter(c);
        var dt = new DataTable();
        da.Fill(dt);

        return dt;
    }

    /// <summary>
    /// Thêm tham số SQL có kiểu và kích thước cụ thể; đổi null thành DBNull và đặt decimal ở độ chính xác 18, không có phần lẻ.
    /// </summary>
    /// <param name="c">Lệnh nhận tham số mới.</param>
    /// <param name="n">Tên tham số SQL cần thêm vào lệnh.</param>
    /// <param name="t">Kiểu SQL khai báo cho tham số.</param>
    /// <param name="v">Giá trị tham số; null được đổi thành DBNull.</param>
    /// <param name="size">Kích thước tham số; 0 để dùng overload không truyền kích thước.</param>
    private static void P(SqlCommand c, string n, SqlDbType t, object? v, int size = 0)
    {
        var p = size == 0 ? c.Parameters.Add(n, t) : c.Parameters.Add(n, t, size);
        p.Value = v ?? DBNull.Value;

        if (t == SqlDbType.Decimal)
        {
            p.Precision = 18;
            p.Scale = 0;
        }
    }

    /// <summary>
    /// Đọc mã và tên loại ghế qua Doc để nạp lựa chọn trong cấu hình giá vé.
    /// </summary>
    /// <returns>Bảng loại ghế sắp theo mã.</returns>
    public static DataTable LoaiGhe()
    {
        using var c = new SqlCommand("SELECT MaLoai,TenLoai FROM dbo.LoaiGhe ORDER BY MaLoai");

        return Doc(c);
    }

    /// <summary>
    /// Đọc các định dạng phòng không rỗng, loại trùng, để nhập hoặc tra giá vé theo định dạng.
    /// </summary>
    /// <returns>Bảng định dạng phòng chiếu.</returns>
    public static DataTable DinhDang()
    {
        using var c = new SqlCommand(
            "SELECT DISTINCT DinhDang FROM dbo.PhongChieu WHERE LEN(LTRIM(RTRIM(DinhDang)))>0 ORDER BY DinhDang");

        return Doc(c);
    }

    /// <summary>
    /// Tra bảng giá vé kèm tên loại ghế, lọc theo từ khóa, loại ghế và trạng thái áp dụng qua Doc.
    /// </summary>
    /// <param name="tuKhoa">Từ khóa tìm kiếm theo các trường được truy vấn; rỗng hoặc null để bỏ lọc từ khóa.</param>
    /// <param name="loai">Mã loại ghế cần áp dụng hoặc lọc; null khi lấy mọi loại.</param>
    /// <param name="bat">Cờ áp dụng giá; null trong tra cứu để không lọc theo cờ.</param>
    /// <returns>Bảng giá có thời gian hiệu lực và phiên bản dữ liệu.</returns>
    public static DataTable GiaVe(string tuKhoa = "", int? loai = null, bool? bat = null)
    {
        using var c = new SqlCommand(
            @"SELECT g.MaGiaVe,l.TenLoai,g.DinhDang,g.LoaiNgay,g.TuNgay,g.DenNgay,
            g.DonGia,g.DangApDung,g.MaLoaiGhe,g.PhienBan FROM dbo.GiaVe g JOIN dbo.LoaiGhe l ON l.MaLoai=g.MaLoaiGhe
            WHERE (@Loai IS NULL OR g.MaLoaiGhe=@Loai) AND (@Bat IS NULL OR g.DangApDung=@Bat)
              AND (@TK=N'' OR l.TenLoai LIKE @Like OR g.DinhDang LIKE @Like)
            ORDER BY l.TenLoai,g.DinhDang,g.LoaiNgay,g.TuNgay DESC,g.MaGiaVe;");
        P(c, "@Loai", SqlDbType.Int, loai);
        P(c, "@Bat", SqlDbType.Bit, bat);
        P(c, "@TK", SqlDbType.NVarChar, tuKhoa.Trim(), 200);
        P(c, "@Like", SqlDbType.NVarChar, "%" + tuKhoa.Trim() + "%", 402);

        return Doc(c);
    }

    /// <summary>
    /// Lưu bảng giá qua sp_YMC_AdminLuuGiaVe, truyền phạm vi ngày áp dụng và phiên bản để kiểm tra cập nhật đồng thời.
    /// </summary>
    /// <param name="ma">Mã giá vé cần sửa; null để thêm giá mới.</param>
    /// <param name="loai">Mã loại ghế được chọn.</param>
    /// <param name="dd">Định dạng phòng chiếu dùng để áp dụng giá vé.</param>
    /// <param name="ln">Loại ngày áp dụng giá: Ngày thường hoặc Cuối tuần.</param>
    /// <param name="tu">Ngày bắt đầu áp dụng giá.</param>
    /// <param name="den">Ngày cuối áp dụng giá; null nếu không giới hạn.</param>
    /// <param name="gia">Đơn giá tính bằng đồng.</param>
    /// <param name="bat">Cờ cho biết giá vé có đang được áp dụng.</param>
    /// <param name="phienBan">Rowversion của dòng đang sửa để kiểm tra cập nhật đồng thời; null khi thêm mới.</param>
    /// <returns>Mã giá vé ở dòng kết quả đầu tiên.</returns>
    public static int LuuGia(
        int? ma,
        int loai,
        string dd,
        string ln,
        DateTime tu,
        DateTime? den,
        decimal gia,
        bool bat,
        byte[]? phienBan)
    {
        using var c = new SqlCommand("dbo.sp_YMC_AdminLuuGiaVe")
        {
            CommandType = CommandType.StoredProcedure
        };
        P(c, "@MaGiaVe", SqlDbType.Int, ma);
        P(c, "@MaLoaiGhe", SqlDbType.Int, loai);
        P(c, "@DinhDang", SqlDbType.NVarChar, dd.Trim(), 50);
        P(c, "@LoaiNgay", SqlDbType.NVarChar, ln, 20);
        P(c, "@TuNgay", SqlDbType.Date, tu.Date);
        P(c, "@DenNgay", SqlDbType.Date, den?.Date);
        P(c, "@DonGia", SqlDbType.Decimal, gia);
        P(c, "@DangApDung", SqlDbType.Bit, bat);
        P(c, "@PhienBan", SqlDbType.Binary, phienBan, 8);

        return Convert.ToInt32(Doc(c).Rows[0][0]);
    }

    /// <summary>
    /// Tra các giá đang áp dụng theo loại ghế, định dạng và ngày chiếu; SQL phân biệt T6–CN với T2–T5.
    /// </summary>
    /// <param name="loai">Mã loại ghế được chọn.</param>
    /// <param name="dd">Định dạng phòng chiếu dùng để áp dụng giá vé.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <returns>Các dòng giá phù hợp; có thể rỗng hoặc nhiều dòng để form cảnh báo.</returns>
    public static DataTable TraGia(int loai, string dd, DateTime ngay)
    {
        using var c = new SqlCommand(
            @"SELECT MaGiaVe,DonGia,LoaiNgay,TuNgay,DenNgay FROM dbo.GiaVe
            WHERE MaLoaiGhe=@Loai AND DinhDang=@DD AND DangApDung=1 AND TuNgay<=@Ngay
            AND (DenNgay IS NULL OR DenNgay>=@Ngay)
            AND LoaiNgay=CASE WHEN (DATEDIFF(DAY,CONVERT(DATE,'19000101'),@Ngay)%7+7)%7>=4
                             THEN N'Cuối tuần' ELSE N'Ngày thường' END;");
        P(c, "@Loai", SqlDbType.Int, loai);
        P(c, "@DD", SqlDbType.NVarChar, dd.Trim(), 50);
        P(c, "@Ngay", SqlDbType.Date, ngay.Date);

        return Doc(c);
    }

    /// <summary>
    /// Tra menu bắp nước theo từ khóa, nhóm và cờ bán; lấy thêm trạng thái có thể bán và phiên bản từ v_YMC_FnbMenu.
    /// </summary>
    /// <param name="tk">Từ khóa tìm kiếm theo các trường được truy vấn; rỗng hoặc null để bỏ lọc từ khóa.</param>
    /// <param name="nhom">Nhóm sản phẩm bắp nước; null trong tra cứu để không lọc nhóm.</param>
    /// <param name="ban">Cờ bán sản phẩm; null trong tra cứu để lấy cả hai trạng thái.</param>
    /// <returns>Bảng sản phẩm cùng tình trạng bán thực tế.</returns>
    public static DataTable Fnb(string tk = "", string? nhom = null, bool? ban = null)
    {
        using var c = new SqlCommand(
            @"SELECT MaSanPham,MaHang,TenSanPham,Nhom,KichCo,DonGia,DangBan,CoTheBan,
            CASE WHEN DangBan=0 THEN N'Ngừng bán' WHEN CoTheBan=0 THEN N'Chặn do thành phần' ELSE N'Đang bán' END AS TinhTrang,
            PhienBan FROM dbo.v_YMC_FnbMenu WHERE (@Nhom IS NULL OR Nhom=@Nhom)
            AND (@Ban IS NULL OR DangBan=@Ban) AND (@TK=N'' OR TenSanPham LIKE @Like OR MaHang LIKE @Like)
            ORDER BY Nhom,TenSanPham,MaSanPham;");
        P(c, "@Nhom", SqlDbType.NVarChar, nhom, 20);
        P(c, "@Ban", SqlDbType.Bit, ban);
        P(c, "@TK", SqlDbType.NVarChar, tk.Trim(), 200);
        P(c, "@Like", SqlDbType.NVarChar, "%" + tk.Trim() + "%", 402);

        return Doc(c);
    }

    /// <summary>
    /// Đọc thành phần, số lượng và trạng thái bán của món trong một combo để sửa cấu hình.
    /// </summary>
    /// <param name="ma">Mã combo cần đọc thành phần.</param>
    /// <returns>Bảng các thành phần của combo.</returns>
    public static DataTable ThanhPhan(int ma)
    {
        using var c = new SqlCommand(
            @"SELECT c.MaThanhPhan,p.MaHang,p.TenSanPham,c.SoLuong,p.DangBan
            FROM dbo.FnbComboChiTiet c JOIN dbo.FnbSanPham p ON p.MaSanPham=c.MaThanhPhan
            WHERE c.MaCombo=@Ma ORDER BY p.MaHang;");
        P(c, "@Ma", SqlDbType.Int, ma);

        return Doc(c);
    }

    /// <summary>
    /// Đọc các sản phẩm đang bán thuộc nhóm khác Combo để lựa chọn thành phần combo.
    /// </summary>
    /// <returns>Bảng mã sản phẩm và tên hiển thị ghép từ mã hàng, tên món.</returns>
    public static DataTable MonLe()
    {
        using var c = new SqlCommand(
            "SELECT MaSanPham,MaHang+N' — '+TenSanPham AS TenHienThi FROM dbo.FnbSanPham WHERE Nhom<>N'Combo' AND DangBan=1 ORDER BY MaHang;");

        return Doc(c);
    }

    /// <summary>
    /// Tạo bảng rỗng đúng cấu trúc MaThanhPhan, SoLuong để truyền thành phần combo cho tầng dữ liệu.
    /// </summary>
    /// <returns>Bảng hai cột dùng đóng gói TVP.</returns>
    public static DataTable TaoThanhPhan()
    {
        var dt = new DataTable();
        dt.Columns.Add("MaThanhPhan", typeof(int));
        dt.Columns.Add("SoLuong", typeof(int));

        return dt;
    }

    /// <summary>
    /// Lưu sản phẩm hoặc combo qua sp_YMC_AdminLuuFnb; chuẩn hóa mã hàng, sao chép thành phần vào TVP và truyền phiên bản dữ liệu.
    /// </summary>
    /// <param name="ma">Mã sản phẩm cần sửa; null để thêm mới.</param>
    /// <param name="code">Mã hàng của sản phẩm hoặc combo.</param>
    /// <param name="ten">Tên sản phẩm hoặc combo.</param>
    /// <param name="nhom">Nhóm sản phẩm bắp nước cần lưu.</param>
    /// <param name="size">Kích cỡ hoặc quy cách sản phẩm.</param>
    /// <param name="gia">Đơn giá tính bằng đồng.</param>
    /// <param name="ban">Cờ cho biết sản phẩm có được bật bán.</param>
    /// <param name="thanhPhan">Bảng các mã thành phần và số lượng cấu thành combo.</param>
    /// <param name="phienBan">Rowversion của dòng đang sửa để kiểm tra cập nhật đồng thời; null khi thêm mới.</param>
    /// <returns>Mã sản phẩm do thủ tục trả về.</returns>
    public static int LuuFnb(
        int? ma,
        string code,
        string ten,
        string nhom,
        string size,
        decimal gia,
        bool ban,
        DataTable thanhPhan,
        byte[]? phienBan)
    {
        using var c = new SqlCommand("dbo.sp_YMC_AdminLuuFnb")
        {
            CommandType = CommandType.StoredProcedure
        };
        P(c, "@MaSanPham", SqlDbType.Int, ma);
        P(c, "@MaHang", SqlDbType.VarChar, code.Trim().ToUpperInvariant(), 30);
        P(c, "@TenSanPham", SqlDbType.NVarChar, ten.Trim(), 150);
        P(c, "@Nhom", SqlDbType.NVarChar, nhom, 20);
        P(c, "@KichCo", SqlDbType.NVarChar, size.Trim(), 50);
        P(c, "@DonGia", SqlDbType.Decimal, gia);
        P(c, "@DangBan", SqlDbType.Bit, ban);
        P(c, "@PhienBan", SqlDbType.Binary, phienBan, 8);
        var tp = TaoThanhPhan();

        foreach (DataRow row in thanhPhan.Rows)
            tp.Rows.Add(row["MaThanhPhan"], row["SoLuong"]);

        var p = c.Parameters.Add("@ThanhPhan", SqlDbType.Structured);
        p.TypeName = "dbo.YMC_FnbThanhPhan";
        p.Value = tp;

        return Convert.ToInt32(Doc(c).Rows[0][0]);
    }
}
