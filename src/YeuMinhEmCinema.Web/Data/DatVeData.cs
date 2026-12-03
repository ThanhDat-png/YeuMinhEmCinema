using System.Data;
using Microsoft.Data.SqlClient;
using YeuMinhEmCinema.Web.ViewModels;
using static YeuMinhEmCinema.Web.Data.WebDb;

namespace YeuMinhEmCinema.Web.Data;
/// <summary>Đặt vé Web qua procedure hiện có, luôn lấy chủ đơn từ tài khoản xác thực.</summary>
public class DatVeData
{
    private readonly WebDb db;
    /// <summary>
    /// Nhận WebDb từ DI để thực hiện các truy vấn và procedure trong luồng đặt vé Web.
    /// </summary>
    /// <param name="db">Thành phần kết nối và thực thi lệnh SQL dùng chung của Web.</param>
    public DatVeData(WebDb db)
    {
        this.db = db;
    }

    /// <summary>
    /// Tra suất còn mở bán trong tương lai, phim Đang chiếu và rạp, phòng hoạt động trước khi cho đặt vé.
    /// </summary>
    /// <param name="id">Mã suất chiếu cần đặt vé.</param>
    /// <returns>Dòng thông tin suất hoặc null khi không đủ điều kiện.</returns>
    public DataRow? Suat(int id)
    {
        var table = db.Table(
            """
            SELECT s.MaSuatChieu,s.MaPhim,f.TenPhim,r.TenRap,p.TenPhong,p.DinhDang,s.GioBatDau
            FROM dbo.SuatChieu s JOIN dbo.Phim f ON f.MaPhim=s.MaPhim
            JOIN dbo.PhongChieu p ON p.MaPhong=s.MaPhong JOIN dbo.Rap r ON r.MaRap=p.MaRap
            WHERE s.MaSuatChieu=@Id AND s.TrangThai=N'Mở bán' AND s.GioBatDau>dbo.fn_YMC_GioVietNam()
                AND f.TrangThai=N'Đang chiếu' AND p.TrangThai=N'Đang hoạt động' AND r.TrangThai=N'Đang hoạt động'
            """,
            false,
            P("@Id", id));

        return table.Rows.Count == 0 ? null : table.Rows[0];
    }

    /// <summary>
    /// Đọc sơ đồ qua sp_YMC_SoDoGheTheoSuat rồi ghép giá theo loại ghế, định dạng và ngày chiếu; chỉ nhận giá khi có đúng một dòng áp dụng.
    /// </summary>
    /// <param name="suat">Mã suất chiếu đang được chọn để đọc ghế hoặc tạo đơn.</param>
    /// <returns>Bảng ghế có cột Gia; giá là DBNull nếu không xác định duy nhất.</returns>
    public DataTable Ghe(int suat)
    {
        var table = db.Table("dbo.sp_YMC_SoDoGheTheoSuat", true, P("@MaSuatChieu", suat));
        table.Columns.Add("Gia", typeof(decimal));
        var gia = db.Table(
            """
            SELECT g.MaGhe, CASE WHEN COUNT(v.MaGiaVe)=1 THEN MIN(v.DonGia) END AS Gia
            FROM dbo.SuatChieu s JOIN dbo.PhongChieu p ON p.MaPhong=s.MaPhong
            JOIN dbo.Ghe g ON g.MaPhong=s.MaPhong
            LEFT JOIN dbo.GiaVe v ON v.MaLoaiGhe=g.MaLoaiGhe AND v.DinhDang=p.DinhDang
                AND v.LoaiNgay=CASE WHEN (DATEDIFF(DAY,'19000101',CONVERT(DATE,s.GioBatDau))%7+7)%7>=4
                    THEN N'Cuối tuần' ELSE N'Ngày thường' END
                AND v.DangApDung=1 AND v.TuNgay<=CONVERT(DATE,s.GioBatDau)
                AND (v.DenNgay IS NULL OR v.DenNgay>=CONVERT(DATE,s.GioBatDau))
            WHERE s.MaSuatChieu=@Id GROUP BY g.MaGhe
            """,
            false,
            P("@Id", suat));
        var dictionary = gia.AsEnumerable().ToDictionary(r => (int)r["MaGhe"], r => r["Gia"]);

        foreach (DataRow row in table.Rows)
        {
            row["Gia"] = dictionary.GetValueOrDefault((int)row["MaGhe"], DBNull.Value);
        }

        return table;
    }

    /// <summary>
    /// Đọc các sản phẩm có thể bán từ v_YMC_FnbMenu để nạp bước chọn bắp nước.
    /// </summary>
    /// <returns>Bảng sản phẩm sắp theo nhóm và tên.</returns>
    public DataTable Menu()
    {
        return db.Table(
            "SELECT MaSanPham,TenSanPham,Nhom,DonGia FROM dbo.v_YMC_FnbMenu WHERE CoTheBan=1 ORDER BY Nhom,TenSanPham");
    }

    /// <summary>
    /// Chuyển ghế và món có số lượng dương thành TVP, gọi sp_YMC_TaoDonGiuGhe kênh WEB với mã yêu cầu và tài khoản khách.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="model">Thông tin suất, ghế, bắp nước, mã yêu cầu và liên hệ; được bổ sung dữ liệu hiển thị khi nạp.</param>
    /// <returns>Mã đơn hàng lấy từ kết quả procedure.</returns>
    public long TaoDon(int id, DatVeModel model)
    {
        var ghe = new DataTable();
        ghe.Columns.Add("MaGhe", typeof(int));

        foreach (var ma in model.Ghe)
        {
            ghe.Rows.Add(ma);
        }

        var fnb = new DataTable();
        fnb.Columns.Add("MaSanPham", typeof(int));
        fnb.Columns.Add("SoLuong", typeof(int));

        foreach (var item in model.Fnb.Where(f => f.SoLuong > 0))
        {
            fnb.Rows.Add(item.MaSanPham, item.SoLuong);
        }

        var result = db.Table(
            "dbo.sp_YMC_TaoDonGiuGhe",
            true,
            P("@NguoiThucHien", id),
            P("@MaYeuCau", model.MaYeuCau),
            P("@MaSuatChieu", model.MaSuatChieu),
            P("@Kenh", "WEB"),
            P("@HoTenLienHe", model.HoTen.Trim()),
            P("@DienThoaiLienHe", model.DienThoai),
            new SqlParameter("@DanhSachGhe", SqlDbType.Structured)
            {
                TypeName = "dbo.YMC_DanhSachGhe",
                Value = ghe
            },
            new SqlParameter("@DanhSachFnb", SqlDbType.Structured)
            {
                TypeName = "dbo.YMC_DanhSachFnb",
                Value = fnb
            });

        return (long)result.Rows[0]["MaDonHang"];
    }

    /// <summary>Không dựa vào quyền Admin khi tra đơn; kiểm tra chủ sở hữu trước procedure dùng chung.</summary>
    /// <remarks>Kiểm tra đơn liên kết đúng tài khoản và hồ sơ khách đang hoạt động trước khi controller cho xem hoặc thao tác đơn.</remarks>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="don">Mã đơn hàng cần đọc hoặc thực hiện thao tác.</param>
    /// <returns>True khi truy vấn trả đúng một dòng đơn thuộc khách.</returns>
    public bool ThuocKhach(int id, long don)
    {
        return db.Table(
            """
            SELECT d.MaDonHang FROM dbo.DonHang d JOIN dbo.KhachHang k ON k.MaKhachHang=d.MaKhachHang
            WHERE d.MaDonHang=@Don AND k.MaTaiKhoan=@Id AND k.DangHoatDong=1
            """,
            false,
            P("@Don", don),
            P("@Id", id)).Rows.Count == 1;
    }

    /// <summary>
    /// Gọi sp_YMC_XemChiTietDon với mã tài khoản và đơn; controller kiểm tra chủ đơn trước khi gọi hàm này.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="don">Mã đơn hàng cần đọc hoặc thực hiện thao tác.</param>
    /// <returns>DataSet chi tiết do procedure dùng chung trả về.</returns>
    public DataSet ChiTiet(int id, long don)
    {
        return db.Read("dbo.sp_YMC_XemChiTietDon", true, P("@NguoiThucHien", id), P("@MaDonHang", don));
    }

    /// <summary>
    /// Gọi sp_YMC_HuyDonChuaThanhToan với lý do cố định khách hủy trên Web và tài khoản thực hiện.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="don">Mã đơn hàng cần đọc hoặc thực hiện thao tác.</param>
    public void Huy(int id, long don)
    {
        db.Read(
            "dbo.sp_YMC_HuyDonChuaThanhToan",
            true,
            P("@NguoiThucHien", id),
            P("@MaDonHang", don),
            P("@LyDo", "Khách hủy đơn trên Web."));
    }

    /// <summary>
    /// Gọi sp_YMC_WebMoPhongThanhToan để mô phỏng thanh toán đơn; việc giới hạn môi trường được kiểm ở controller.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="don">Mã đơn hàng cần đọc hoặc thực hiện thao tác.</param>
    public void MoPhong(int id, long don)
    {
        db.Read("dbo.sp_YMC_WebMoPhongThanhToan", true, P("@MaTaiKhoan", id), P("@MaDonHang", don));
    }

    /// <summary>
    /// Kiểm tra vé thuộc khách, đơn đã trả và vé còn hiệu lực hoặc đã sử dụng, rồi dùng QRCoder tạo QR từ GUID.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="ve">GUID vé cần chuyển thành mã QR.</param>
    /// <returns>Ảnh PNG QR vé hoặc null khi không tìm thấy vé đủ điều kiện.</returns>
    public byte[]? Ve(int id, Guid ve)
    {
        var table = db.Table(
            """
            SELECT v.MaVe FROM dbo.Ve v JOIN dbo.DonHang d ON d.MaDonHang=v.MaDonHang
            JOIN dbo.KhachHang k ON k.MaKhachHang=d.MaKhachHang
            WHERE v.MaVe=@Ve AND k.MaTaiKhoan=@Id AND k.DangHoatDong=1
                AND d.TrangThai='DA_THANH_TOAN' AND v.TrangThai IN('HIEU_LUC','DA_SU_DUNG')
            """,
            false,
            P("@Ve", ve),
            P("@Id", id));

        if (table.Rows.Count == 0)
        {
            return null;
        }

        using var generator = new QRCoder.QRCodeGenerator();
        using var data = generator.CreateQrCode(ve.ToString("D"), QRCoder.QRCodeGenerator.ECCLevel.M);
        using var qr = new QRCoder.PngByteQRCode(data);

        return qr.GetGraphic(5);
    }

    /// <summary>
    /// Tra lịch sử đơn của khách, suy trạng thái hết hạn lúc đọc và lấy 10 đơn mỗi trang kèm tổng số kết quả.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="trangThai">Trạng thái đơn cần lọc, null để lấy mọi trạng thái.</param>
    /// <param name="trang">Số trang cần đọc, bắt đầu từ 1.</param>
    /// <returns>Model lịch sử gồm bảng đơn, tổng số, trang và trạng thái lọc.</returns>
    public LichSuModel LichSu(int id, string? trangThai, int trang)
    {
        // Hết hạn được suy ra bằng giờ server khi đọc, không thay đổi dữ liệu bằng GET.
        var result = db.Read(
            """
            SELECT d.MaDonHang,d.MaThamChieu,d.TongTien,d.NgayTaoUtc,
                CASE WHEN d.TrangThai='CHO_THANH_TOAN' AND d.HanThanhToanUtc<=SYSUTCDATETIME()
                    THEN 'HET_HAN' ELSE d.TrangThai END AS TrangThai
            INTO #Don FROM dbo.DonHang d JOIN dbo.KhachHang k ON k.MaKhachHang=d.MaKhachHang
            WHERE k.MaTaiKhoan=@Id AND k.DangHoatDong=1;
            SELECT COUNT(*) AS Tong FROM #Don WHERE @TT IS NULL OR TrangThai=@TT;
            SELECT * FROM #Don WHERE @TT IS NULL OR TrangThai=@TT ORDER BY MaDonHang DESC
                OFFSET (@Trang-1)*10 ROWS FETCH NEXT 10 ROWS ONLY;
            """,
            false,
            P("@Id", id),
            P("@TT", trangThai),
            P("@Trang", trang));

        return new LichSuModel
        {
            Tong = (int)result.Tables[0].Rows[0]["Tong"],
            Don = result.Tables[1],
            Trang = trang,
            TrangThai = trangThai
        };
    }
}
