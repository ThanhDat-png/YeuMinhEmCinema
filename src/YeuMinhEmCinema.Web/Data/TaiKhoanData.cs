using System.Data;
using YeuMinhEmCinema.Web.Services;
using YeuMinhEmCinema.Web.ViewModels;
using static YeuMinhEmCinema.Web.Data.WebDb;

namespace YeuMinhEmCinema.Web.Data;
/// <summary>Xác thực tương thích PasswordHasher và quy tắc khóa đăng nhập của Admin.</summary>
public class TaiKhoanData
{
    private readonly WebDb db;
    /// <summary>
    /// Nhận WebDb từ DI để truy cập tài khoản và hồ sơ khách hàng.
    /// </summary>
    /// <param name="db">Thành phần kết nối và thực thi lệnh SQL dùng chung của Web.</param>
    public TaiKhoanData(WebDb db)
    {
        this.db = db;
    }

    /// <summary>
    /// Đọc hồ sơ chỉ khi tài khoản, khách đều hoạt động, hết khóa, có quyền DON_HANG_CA_NHAN và vai trò KHACH_HANG đang hoạt động.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <returns>Dòng hồ sơ cùng phiên bản tài khoản hoặc null nếu không đủ điều kiện.</returns>
    public DataRow? HoSo(int id)
    {
        var table = db.Table(
            """
            SELECT t.MaTaiKhoan,k.MaKhachHang,k.HoTen,k.DienThoai,k.NgaySinh,k.PhienBan,
                t.TenDangNhap,t.Email,t.PhienBan AS PhienTaiKhoan
            FROM dbo.KhachHang k JOIN dbo.TaiKhoan t ON t.MaTaiKhoan=k.MaTaiKhoan
            WHERE t.MaTaiKhoan=@Id AND t.DangHoatDong=1 AND k.DangHoatDong=1
                AND (t.KhoaDenLuc IS NULL OR t.KhoaDenLuc<=SYSUTCDATETIME())
                AND EXISTS(SELECT 1 FROM dbo.v_YMC_QuyenTaiKhoan q
                    WHERE q.MaTaiKhoan=t.MaTaiKhoan AND q.MaQuyen='DON_HANG_CA_NHAN')
                AND EXISTS(SELECT 1 FROM dbo.TaiKhoanVaiTro tv JOIN dbo.VaiTro v ON v.MaVaiTro=tv.MaVaiTro
                    WHERE tv.MaTaiKhoan=t.MaTaiKhoan AND v.TenVaiTro='KHACH_HANG' AND v.DangHoatDong=1)
            """,
            false,
            P("@Id", id));

        return table.Rows.Count == 0 ? null : table.Rows[0];
    }

    /// <summary>
    /// Đọc lại hồ sơ và so sánh phiên bản tài khoản mã hóa Base64 với phiên bản lưu trong cookie.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="phienBan">Phiên bản tài khoản dạng Base64 lưu trong cookie cần đối chiếu.</param>
    /// <returns>True khi hồ sơ còn hợp lệ và phiên bản khớp.</returns>
    public bool PhienHopLe(int id, string? phienBan)
    {
        var row = HoSo(id);

        return row != null && Convert.ToBase64String((byte[])row["PhienTaiKhoan"]) == phienBan;
    }

    /// <summary>
    /// Đọc hash đăng nhập, kiểm tra qua KhachHangSession và ghi nhận kết quả bằng sp_YMC_GhiNhanDangNhap trước khi đọc hồ sơ khách.
    /// </summary>
    /// <param name="ten">Tên đăng nhập dùng tra hash mật khẩu.</param>
    /// <param name="matKhau">Mật khẩu dạng rõ được nhập để băm, xác minh hoặc so sánh; không tự cắt khoảng trắng.</param>
    /// <returns>Hồ sơ khách đủ điều kiện hoặc null khi không xác thực được.</returns>
    public DataRow? DangNhap(string ten, string matKhau)
    {
        var table = db.Table("dbo.sp_YMC_LayThongTinDangNhap", true, P("@TenDangNhap", ten));

        if (table.Rows.Count == 0)
        {
            return null;
        }

        var row = table.Rows[0];
        var dung = KhachHangSession.KiemTra((string)row["MatKhauHash"], matKhau);
        db.Read(
            "dbo.sp_YMC_GhiNhanDangNhap",
            true,
            P("@MaTaiKhoan", row["MaTaiKhoan"]),
            P("@ThanhCong", dung),
            P("@PhienBan", row["PhienBan"]));

        if (!dung)
        {
            return null;
        }

        return HoSo((int)row["MaTaiKhoan"]);
    }

    /// <summary>
    /// Băm mật khẩu bằng KhachHangSession rồi gọi sp_YMC_DangKyKhachHang với thông tin đăng ký.
    /// </summary>
    /// <param name="model">Thông tin tài khoản và hồ sơ khách đăng ký.</param>
    public void DangKy(DangKyModel model)
    {
        db.Read(
            "dbo.sp_YMC_DangKyKhachHang",
            true,
            P("@TenDangNhap", model.TenDangNhap),
            P("@MatKhauHash", KhachHangSession.Bam(model.MatKhau)),
            P("@HoTen", model.HoTen.Trim()),
            P("@Email", model.Email),
            P("@DienThoai", model.DienThoai));
    }

    /// <summary>
    /// Đọc hồ sơ hiện tại rồi cập nhật hồ sơ qua procedure và email bằng SQL trong cùng transaction, kiểm tra phiên bản để tránh ghi đè thay đổi.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="model">Thông tin họ tên, email, điện thoại và ngày sinh cần cập nhật.</param>
    public void CapNhat(int id, HoSoModel model)
    {
        var row = HoSo(id) ?? throw new InvalidOperationException("Phiên khách hàng không còn hợp lệ.");
        // Gộp hồ sơ và email vào cùng transaction; email trùng phải rollback cả thay đổi hồ sơ.
        db.Read(
            """
            SET XACT_ABORT ON;
            BEGIN TRY
                BEGIN TRANSACTION;
                EXEC dbo.sp_YMC_CapNhatKhachHang @NguoiThucHien,@MaKhachHang,@HoTen,@DienThoai,@NgaySinh,@PhienBan;
                UPDATE dbo.TaiKhoan SET Email=@Email
                WHERE MaTaiKhoan=@NguoiThucHien AND PhienBan=@PhienTaiKhoan
                    AND DangHoatDong=1 AND (KhoaDenLuc IS NULL OR KhoaDenLuc<=SYSUTCDATETIME());
                IF @@ROWCOUNT<>1 THROW 50413,N'Tài khoản đã thay đổi. Vui lòng tải lại.',1;
                COMMIT;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT>0 ROLLBACK;
                THROW;
            END CATCH;
            """,
            false,
            P("@NguoiThucHien", id),
            P("@MaKhachHang", row["MaKhachHang"]),
            P("@HoTen", model.HoTen.Trim()),
            P("@DienThoai", model.DienThoai),
            P("@NgaySinh", model.NgaySinh),
            P("@PhienBan", row["PhienBan"]),
            P("@PhienTaiKhoan", row["PhienTaiKhoan"]),
            P("@Email", model.Email));
    }

    /// <summary>
    /// Xác minh mật khẩu cũ, ghi nhận lần thử để áp dụng cơ chế khóa, đọc lại phiên bản rồi gọi sp_YMC_DoiMatKhau với hash mới.
    /// </summary>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="model">Mật khẩu hiện tại, mật khẩu mới và giá trị xác nhận từ form.</param>
    /// <returns>True sau khi đổi thành công; false khi mật khẩu cũ sai, ngoại lệ được chuyển cho controller.</returns>
    public bool DoiMatKhau(int id, DoiMatKhauModel model)
    {
        var hoSo = HoSo(id) ?? throw new InvalidOperationException("Phiên khách hàng không còn hợp lệ.");
        var row = db.Table("dbo.sp_YMC_LayThongTinDangNhap", true, P("@TenDangNhap", hoSo["TenDangNhap"])).Rows[0];
        var dung = KhachHangSession.KiemTra((string)row["MatKhauHash"], model.MatKhauCu);
        // Ghi nhận sai mật khẩu cũ bằng cùng cơ chế khóa để tránh thử vô hạn qua trang đổi mật khẩu.
        db.Read(
            "dbo.sp_YMC_GhiNhanDangNhap",
            true,
            P("@MaTaiKhoan", id),
            P("@ThanhCong", dung),
            P("@PhienBan", row["PhienBan"]));

        if (!dung)
        {
            return false;
        }

        var moi = db.Table("dbo.sp_YMC_LayThongTinDangNhap", true, P("@TenDangNhap", hoSo["TenDangNhap"])).Rows[0];
        db.Read(
            "dbo.sp_YMC_DoiMatKhau",
            true,
            P("@MaTaiKhoan", id),
            P("@MatKhauHashMoi", KhachHangSession.Bam(model.MatKhauMoi)),
            P("@PhienBan", moi["PhienBan"]));

        return true;
    }
}
