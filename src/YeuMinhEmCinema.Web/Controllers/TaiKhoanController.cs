using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using YeuMinhEmCinema.Web.Data;
using YeuMinhEmCinema.Web.Services;
using YeuMinhEmCinema.Web.ViewModels;

namespace YeuMinhEmCinema.Web.Controllers;
/// <summary>Luồng khách hàng, không cung cấp quyền hoặc giao diện quản trị.</summary>
public class TaiKhoanController : Controller
{
    private readonly TaiKhoanData data;
    /// <summary>
    /// Nhận TaiKhoanData từ DI để xử lý đăng nhập, đăng ký và hồ sơ khách.
    /// </summary>
    /// <param name="data">Thành phần TaiKhoanData được DI cung cấp để đọc hoặc thao tác dữ liệu cho chức năng.</param>
    public TaiKhoanController(TaiKhoanData data)
    {
        this.data = data;
    }

    /// <summary>
    /// Tạo model trang đăng nhập và giữ đường dẫn quay lại để xử lý sau khi xác thực.
    /// </summary>
    /// <param name="returnUrl">Đường dẫn mong muốn quay lại sau đăng nhập; bước POST kiểm tra URL nội bộ.</param>
    /// <returns>Trang nhập thông tin đăng nhập.</returns>
    [HttpGet]
    public IActionResult DangNhap(string? returnUrl)
    {
        return View(new DangNhapModel
        {
            ReturnUrl = returnUrl
        });
    }

    /// <summary>
    /// Kiểm tra model rồi xác thực qua TaiKhoanData, tạo cookie bằng KhachHangSession và chỉ quay lại URL nội bộ; xóa mật khẩu khi trả form lỗi.
    /// </summary>
    /// <param name="model">Tên đăng nhập, mật khẩu và đường dẫn quay lại từ form.</param>
    /// <returns>Tác vụ trả chuyển hướng sau đăng nhập hoặc form có lỗi.</returns>
    [HttpPost]
    public async Task<IActionResult> DangNhap(DangNhapModel model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var row = data.DangNhap(model.TenDangNhap, model.MatKhau);

                if (row != null)
                {
                    await HttpContext.SignInAsync(
                        KhachHangSession.TaoDanhTinh((int)row["MaTaiKhoan"], (string)row["HoTen"], (byte[])row["PhienTaiKhoan"]));

                    if (Url.IsLocalUrl(model.ReturnUrl))
                    {
                        return LocalRedirect(model.ReturnUrl!);
                    }

                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError("", "Thông tin không đúng hoặc tài khoản khách đang bị khóa/ngừng hoạt động.");
            }
            catch (SqlException exception) when (exception.Number >= 50000 && exception.Number < 51000)
            {
                ModelState.AddModelError("", "Chưa đăng nhập được. Kiểm tra thông tin hoặc chờ hết thời gian khóa.");
            }
        }

        model.MatKhau = "";
        ModelState.SetModelValue(nameof(model.MatKhau), "", "");

        return View(model);
    }

    /// <summary>
    /// Tạo model rỗng để hiển thị form đăng ký khách hàng.
    /// </summary>
    /// <returns>Trang đăng ký mới.</returns>
    [HttpGet]
    public IActionResult DangKy()
    {
        return View(new DangKyModel());
    }

    /// <summary>
    /// Kiểm tra mật khẩu và model trước khi gọi TaiKhoanData.DangKy; xử lý lỗi trùng và xóa các ô mật khẩu khi trả form.
    /// </summary>
    /// <param name="model">Thông tin tài khoản và hồ sơ khách đăng ký.</param>
    /// <returns>Chuyển đến đăng nhập khi thành công hoặc trang đăng ký có lỗi.</returns>
    [HttpPost]
    public IActionResult DangKy(DangKyModel model)
    {
        if (string.IsNullOrEmpty(model.MatKhau) || model.MatKhau.Length < 12)
        {
            ModelState.AddModelError(nameof(model.MatKhau), "Mật khẩu phải có ít nhất 12 ký tự.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                data.DangKy(model);
                TempData["ThongBao"] = "Đăng ký thành công. Bạn có thể đăng nhập.";

                return RedirectToAction(nameof(DangNhap));
            }
            catch (SqlException exception) when (exception.Number is 2601 or 2627)
            {
                ModelState.AddModelError("", WebErrors.ThongBao(exception));
            }
        }

        model.MatKhau = "";
        model.XacNhanMatKhau = "";
        ModelState.SetModelValue(nameof(model.MatKhau), "", "");
        ModelState.SetModelValue(nameof(model.XacNhanMatKhau), "", "");

        return View(model);
    }

    /// <summary>
    /// Xóa cookie xác thực của khách qua SignOutAsync sau yêu cầu đăng xuất.
    /// </summary>
    /// <returns>Tác vụ trả chuyển hướng về trang chủ.</returns>
    [Authorize(Roles = "KhachHang")]
    [HttpPost]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync();

        return RedirectToAction("Index", "Home");
    }

    /// <summary>
    /// Đọc hồ sơ tài khoản hiện tại qua TaiKhoanData để điền form họ tên, liên hệ và ngày sinh.
    /// </summary>
    /// <returns>Trang hồ sơ hoặc yêu cầu xác thực lại khi không có hồ sơ hợp lệ.</returns>
    [Authorize(Roles = "KhachHang")]
    [HttpGet]
    public IActionResult HoSo()
    {
        var row = data.HoSo(Id());

        if (row == null)
        {
            return Challenge();
        }

        return View(
            new HoSoModel
            {
                HoTen = (string)row["HoTen"],
                Email = row["Email"] as string,
                DienThoai = row["DienThoai"] as string,
                NgaySinh = row["NgaySinh"] as DateTime?
            });
    }

    /// <summary>
    /// Kiểm tra ngày sinh, cập nhật hồ sơ qua TaiKhoanData rồi tạo lại cookie với tên và phiên bản mới; đưa lỗi SQL vào ModelState.
    /// </summary>
    /// <param name="model">Thông tin họ tên, email, điện thoại và ngày sinh cần cập nhật.</param>
    /// <returns>Tác vụ trả chuyển hướng hồ sơ khi lưu thành công hoặc form có lỗi.</returns>
    [Authorize(Roles = "KhachHang")]
    [HttpPost]
    public async Task<IActionResult> HoSo(HoSoModel model)
    {
        if (model.NgaySinh > DateTime.UtcNow.AddHours(7).Date)
        {
            ModelState.AddModelError(nameof(model.NgaySinh), "Ngày sinh không được ở tương lai.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                data.CapNhat(Id(), model);
                var row = data.HoSo(Id())!;
                await HttpContext.SignInAsync(KhachHangSession.TaoDanhTinh(Id(), (string)row["HoTen"], (byte[])row["PhienTaiKhoan"]));
                TempData["ThongBao"] = "Đã cập nhật hồ sơ.";

                return RedirectToAction(nameof(HoSo));
            }
            catch (SqlException exception) when (exception.Number >= 50000 || exception.Number is 2601 or 2627)
            {
                ModelState.AddModelError("", WebErrors.ThongBao(exception));
            }
        }

        return View(model);
    }

    /// <summary>
    /// Tạo model rỗng cho form đổi mật khẩu của khách đã xác thực.
    /// </summary>
    /// <returns>Trang đổi mật khẩu.</returns>
    [Authorize(Roles = "KhachHang")]
    [HttpGet]
    public IActionResult DoiMatKhau()
    {
        return View(new DoiMatKhauModel());
    }

    /// <summary>
    /// Đổi mật khẩu qua TaiKhoanData sau khi model hợp lệ, đăng xuất khi thành công và xóa các giá trị mật khẩu khi trả lỗi.
    /// </summary>
    /// <param name="model">Mật khẩu hiện tại, mật khẩu mới và giá trị xác nhận từ form.</param>
    /// <returns>Tác vụ trả chuyển hướng đăng nhập hoặc trang đổi mật khẩu có lỗi.</returns>
    [Authorize(Roles = "KhachHang")]
    [HttpPost]
    public async Task<IActionResult> DoiMatKhau(DoiMatKhauModel model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                if (data.DoiMatKhau(Id(), model))
                {
                    await HttpContext.SignOutAsync();
                    TempData["ThongBao"] = "Đã đổi mật khẩu. Vui lòng đăng nhập lại.";

                    return RedirectToAction(nameof(DangNhap));
                }

                ModelState.AddModelError(nameof(model.MatKhauCu), "Mật khẩu hiện tại không đúng.");
            }
            catch (SqlException exception) when (exception.Number >= 50000)
            {
                ModelState.AddModelError("", WebErrors.ThongBao(exception));
            }
        }

        model.MatKhauCu = "";
        model.MatKhauMoi = "";
        model.XacNhanMatKhau = "";

        return View(model);
    }

    /// <summary>Ảnh đại diện chỉ được đọc bởi chính tài khoản đang đăng nhập.</summary>
    /// <remarks>Đọc ảnh đại diện theo tài khoản, nhận diện PNG/JPEG bằng KieuAnh và đặt nosniff; dùng ảnh mặc định nếu thiếu hoặc sai dấu hiệu định dạng.</remarks>
    /// <returns>Ảnh đại diện hoặc chuyển hướng đến ảnh mặc định.</returns>
    [Authorize(Roles = "KhachHang")]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult AnhDaiDien()
    {
        var path = DuongDanAnh();

        if (!System.IO.File.Exists(path))
        {
            return Redirect("~/images/brand-mascot.png");
        }

        var bytes = System.IO.File.ReadAllBytes(path);
        var type = KieuAnh(bytes);

        if (type == null)
        {
            return Redirect("~/images/brand-mascot.png");
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return File(bytes, type);
    }

    /// <summary>Không dùng tên file khách gửi; giới hạn PNG/JPEG 2 MB và lưu ngoài wwwroot.</summary>
    /// <remarks>Kiểm tra ảnh tối đa 2 MB và dấu hiệu PNG/JPEG rồi ghi qua file tạm riêng, thay ảnh đích và dọn file tạm.</remarks>
    /// <param name="anh">File ảnh khách tải lên, có thể null nếu chưa chọn file.</param>
    /// <returns>Tác vụ trả chuyển hướng về hồ sơ cùng thông báo kết quả kiểm tra hoặc cập nhật.</returns>
    [Authorize(Roles = "KhachHang")]
    [HttpPost]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> DoiAnh(IFormFile? anh)
    {
        if (anh == null || anh.Length == 0 || anh.Length > 2 * 1024 * 1024)
        {
            TempData["ThongBao"] = "Chọn ảnh PNG hoặc JPEG, dung lượng tối đa 2 MB.";

            return RedirectToAction(nameof(HoSo));
        }

        using var stream = new MemoryStream();
        await anh.CopyToAsync(stream);
        var bytes = stream.ToArray();

        if (KieuAnh(bytes) == null)
        {
            TempData["ThongBao"] = "File không có định dạng PNG/JPEG hợp lệ.";

            return RedirectToAction(nameof(HoSo));
        }

        var path = DuongDanAnh();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // File tạm riêng cho mỗi request tránh hai lần tải đồng thời ghi đè dở dang.
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            await System.IO.File.WriteAllBytesAsync(temporary, bytes);
            System.IO.File.Move(temporary, path, true);
        }
        finally
        {
            if (System.IO.File.Exists(temporary))
            {
                System.IO.File.Delete(temporary);
            }
        }

        TempData["ThongBao"] = "Đã cập nhật ảnh đại diện.";

        return RedirectToAction(nameof(HoSo));
    }

    /// <summary>
    /// Tạo đường dẫn file ảnh riêng theo mã tài khoản bên trong App_Data/Avatars của ứng dụng.
    /// </summary>
    /// <returns>Đường dẫn ảnh có tên mã tài khoản và đuôi .bin.</returns>
    private string DuongDanAnh()
    {
        var environment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();

        return Path.Combine(environment.ContentRootPath, "App_Data", "Avatars", Id() + ".bin");
    }

    /// <summary>
    /// Nhận diện loại ảnh bằng độ dài và các byte đầu, cuối mà hàm kiểm tra, trước khi lưu hoặc trả ảnh đại diện.
    /// </summary>
    /// <param name="bytes">Dữ liệu file cần kiểm tra dấu hiệu PNG hoặc JPEG.</param>
    /// <returns>MIME image/png, image/jpeg hoặc null nếu không khớp dấu hiệu được kiểm.</returns>
    private static string? KieuAnh(byte[] bytes)
    {
        if (bytes.Length >= 24 && bytes.AsSpan(0, 8).SequenceEqual(new byte[]
        {
            137,
            80,
            78,
            71,
            13,
            10,
            26,
            10
        }))
        {
            return "image/png";
        }

        if (bytes.Length >= 4 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255 && bytes[^2] == 255 && bytes[^1] == 217)
        {
            return "image/jpeg";
        }

        return null;
    }

    /// <summary>
    /// Lấy mã tài khoản từ claim NameIdentifier để thao tác hồ sơ, mật khẩu và ảnh đại diện.
    /// </summary>
    /// <returns>Mã tài khoản hiện tại.</returns>
    private int Id()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
