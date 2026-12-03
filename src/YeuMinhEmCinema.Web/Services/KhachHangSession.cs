using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using YeuMinhEmCinema.Web.Data;
using Microsoft.Data.SqlClient;

namespace YeuMinhEmCinema.Web.Services;
/// <summary>Cookie chỉ giữ định danh; mỗi request kiểm tra lại khóa và quyền trong SQL.</summary>
public class KhachHangSession : CookieAuthenticationEvents
{
    private readonly TaiKhoanData data;
    /// <summary>
    /// Nhận TaiKhoanData từ DI để kiểm tra cookie khách bằng dữ liệu hiện hành.
    /// </summary>
    /// <param name="data">Thành phần TaiKhoanData được DI cung cấp để đọc hoặc thao tác dữ liệu cho chức năng.</param>
    public KhachHangSession(TaiKhoanData data)
    {
        this.data = data;
    }

    /// <summary>
    /// Kiểm tra mã tài khoản và phiên bản cookie qua PhienHopLe; ghi log lỗi dữ liệu và từ chối danh tính, đăng xuất nếu không xác minh hợp lệ.
    /// </summary>
    /// <param name="context">Ngữ cảnh cookie chứa danh tính và HttpContext cần kiểm tra.</param>
    /// <returns>Tác vụ hoàn tất việc kiểm tra và đăng xuất khi phiên không hợp lệ.</returns>
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var hopLe = false;

        try
        {
            hopLe = int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                && data.PhienHopLe(id, context.Principal?.FindFirstValue("PhienBan"));
        }
        catch (Exception exception) when (exception is SqlException or InvalidOperationException)
        {
            context.HttpContext.RequestServices.GetRequiredService<ILogger<KhachHangSession>>().LogError(
                "Không kiểm tra được phiên khách. Loại lỗi: {Loai}; mã SQL: {Ma}",
                exception.GetType().Name,
                (exception as SqlException)?.Number);
        }

        if (!hopLe)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    }

    /// <summary>Cookie mã hóa không chứa hash hay mật khẩu; rowversion giúp thu hồi phiên sau đổi mật khẩu.</summary>
    /// <remarks>Tạo danh tính cookie chứa mã tài khoản, tên, vai trò KhachHang và phiên bản tài khoản Base64.</remarks>
    /// <param name="id">Mã tài khoản khách hàng đang được xử lý.</param>
    /// <param name="ten">Họ tên khách dùng làm claim tên hiển thị.</param>
    /// <param name="phienBan">Rowversion tài khoản hiện tại để ghi vào claim PhienBan.</param>
    /// <returns>ClaimsPrincipal dùng cho SignInAsync.</returns>
    public static ClaimsPrincipal TaoDanhTinh(int id, string ten, byte[] phienBan)
    {
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, id.ToString()),
                new Claim(ClaimTypes.Name, ten),
                new Claim(ClaimTypes.Role, "KhachHang"),
                new Claim("PhienBan", Convert.ToBase64String(phienBan))
            },
            CookieAuthenticationDefaults.AuthenticationScheme);

        return new ClaimsPrincipal(identity);
    }

    /// <summary>
    /// Băm mật khẩu bằng PasswordHasher để lưu khi đăng ký hoặc đổi mật khẩu Web.
    /// </summary>
    /// <param name="matKhau">Mật khẩu dạng rõ cần băm trước khi lưu.</param>
    /// <returns>Chuỗi hash do PasswordHasher tạo.</returns>
    public static string Bam(string matKhau)
    {
        return new PasswordHasher<object>().HashPassword(new object(), matKhau);
    }

    /// <summary>
    /// Xác minh hash bằng PasswordHasher, chấp nhận cả kết quả cần băm lại và trả false khi hash sai định dạng.
    /// </summary>
    /// <param name="hash">Chuỗi hash mật khẩu đã lưu để xác minh.</param>
    /// <param name="matKhau">Mật khẩu dạng rõ được nhập để băm, xác minh hoặc so sánh; không tự cắt khoảng trắng.</param>
    /// <returns>True khi xác minh không thất bại; false khi mật khẩu sai hoặc hash lỗi.</returns>
    public static bool KiemTra(string hash, string matKhau)
    {
        try
        {
            return new PasswordHasher<object>().VerifyHashedPassword(new object(), hash, matKhau) != PasswordVerificationResult.Failed;
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or IndexOutOfRangeException)
        {
            return false;
        }
    }
}
