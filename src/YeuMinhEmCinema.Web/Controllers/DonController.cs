using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using YeuMinhEmCinema.Web.Data;
using YeuMinhEmCinema.Web.Services;
using YeuMinhEmCinema.Web.ViewModels;

namespace YeuMinhEmCinema.Web.Controllers;
/// <summary>Đơn và vé luôn giới hạn theo chủ tài khoản, kể cả truy cập trực tiếp bằng ID.</summary>
[Authorize(Roles = "KhachHang")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DonController : Controller
{
    private readonly DatVeData data;
    private readonly IWebHostEnvironment environment;
    private readonly IConfiguration configuration;
    /// <summary>
    /// Nhận dữ liệu đơn, môi trường chạy và cấu hình từ DI để xử lý đơn và kiểm soát thanh toán mô phỏng.
    /// </summary>
    /// <param name="data">Thành phần DatVeData được DI cung cấp để đọc hoặc thao tác dữ liệu cho chức năng.</param>
    /// <param name="environment">Môi trường hosting dùng kiểm tra Development trước khi mô phỏng thanh toán.</param>
    /// <param name="configuration">Cấu hình ứng dụng dùng đọc chuỗi kết nối hoặc cờ mô phỏng tại nơi sử dụng.</param>
    public DonController(DatVeData data, IWebHostEnvironment environment, IConfiguration configuration)
    {
        this.data = data;
        this.environment = environment;
        this.configuration = configuration;
    }

    /// <summary>
    /// Kiểm tra bộ lọc lịch sử đơn, gọi DatVeData.LichSu của khách hiện tại và đưa về trang cuối nếu vượt phạm vi.
    /// </summary>
    /// <param name="trangThai">Trạng thái cần lưu hoặc lọc; null trong tra cứu để bỏ điều kiện trạng thái.</param>
    /// <param name="trang">Số trang cần đọc, bắt đầu từ 1.</param>
    /// <returns>Trang lịch sử đơn, chuyển hướng trang hợp lệ hoặc phản hồi 400.</returns>
    public IActionResult Index(string? trangThai, int trang = 1)
    {
        trangThai = string.IsNullOrWhiteSpace(trangThai) ? null : trangThai;

        if (!ModelState.IsValid
            || trang is < 1 or > 1000000
            || (trangThai != null
            && !new[]
        {
            "CHO_THANH_TOAN",
            "DA_THANH_TOAN",
            "DA_HUY",
            "HET_HAN",
            "DA_HOAN_TIEN"
        }.Contains(trangThai)))
        {
            return BadRequest("Bộ lọc đơn không hợp lệ.");
        }

        var model = data.LichSu(Id(), trangThai, trang);

        if (trang > Math.Max(1, model.TongTrang))
        {
            return RedirectToAction(nameof(Index), new
                {
                    trangThai,
                    trang = Math.Max(1, model.TongTrang)
                });
        }

        return View(model);
    }

    /// <summary>
    /// Kiểm tra đơn thuộc khách hiện tại bằng ThuocKhach trước khi đọc chi tiết và xác định có cho mô phỏng thanh toán.
    /// </summary>
    /// <param name="id">Mã đơn hàng của khách cần xem hoặc thao tác.</param>
    /// <returns>Trang chi tiết đơn hoặc phản hồi 404.</returns>
    public IActionResult ChiTiet(long id)
    {
        if (!ModelState.IsValid || id < 1 || !data.ThuocKhach(Id(), id))
        {
            return NotFound("Không tìm thấy đơn của bạn.");
        }

        return View(new DonModel
            {
                ChiTiet = data.ChiTiet(Id(), id),
                ChoPhepMoPhong = MoPhongBat()
            });
    }

    /// <summary>
    /// Kiểm tra quyền sở hữu rồi gọi DatVeData.Huy; lưu thông báo thành công hoặc lỗi nghiệp vụ vào TempData.
    /// </summary>
    /// <param name="id">Mã đơn hàng của khách cần xem hoặc thao tác.</param>
    /// <returns>Chuyển về chi tiết đơn hoặc phản hồi 404 khi không tìm thấy đơn của khách.</returns>
    [HttpPost]
    public IActionResult Huy(long id)
    {
        if (!ModelState.IsValid || id < 1 || !data.ThuocKhach(Id(), id))
        {
            return NotFound();
        }

        try
        {
            data.Huy(Id(), id);
            TempData["ThongBao"] = "Đã hủy đơn và giải phóng ghế.";
        }
        catch (SqlException exception) when (exception.Number >= 50000 && exception.Number < 51000)
        {
            TempData["ThongBao"] = WebErrors.ThongBao(exception);
        }

        return RedirectToAction(nameof(ChiTiet), new
        {
            id
        });
    }

    /// <summary>
    /// Chỉ xử lý mô phỏng khi môi trường và cấu hình cho phép; kiểm tra chủ đơn, phân biệt thất bại với thành công trước khi gọi DatVeData.MoPhong.
    /// </summary>
    /// <param name="id">Mã đơn hàng của khách cần xem hoặc thao tác.</param>
    /// <param name="ketQua">Kết quả mô phỏng: thanh-cong hoặc that-bai.</param>
    /// <returns>Chuyển về chi tiết đơn có thông báo hoặc phản hồi 400, 403, 404 theo kiểm tra.</returns>
    [HttpPost]
    public IActionResult ThanhToan(long id, string ketQua)
    {
        // Cổng duy nhất của mô phỏng: kiểm tra cả môi trường và cấu hình ở server.
        if (!MoPhongBat())
        {
            return StatusCode(403, "Thanh toán mô phỏng chỉ được bật trong Development.");
        }

        if (!ModelState.IsValid || id < 1 || !data.ThuocKhach(Id(), id))
        {
            return NotFound();
        }

        if (ketQua == "that-bai")
        {
            TempData["ThongBao"] = "Mô phỏng giao dịch thất bại. Chưa thu tiền, chưa phát hành vé; bạn có thể thử lại trước hạn.";

            return RedirectToAction(nameof(ChiTiet), new
            {
                id
            });
        }

        if (ketQua != "thanh-cong")
        {
            return BadRequest("Kết quả mô phỏng không hợp lệ.");
        }

        try
        {
            data.MoPhong(Id(), id);
            TempData["ThongBao"] = "Mô phỏng thành công (không có tiền thật). Vé đã được phát hành cho đồ án.";
        }
        catch (SqlException exception) when (exception.Number >= 50000 && exception.Number < 51000)
        {
            TempData["ThongBao"] = WebErrors.ThongBao(exception);
        }

        return RedirectToAction(nameof(ChiTiet), new
        {
            id
        });
    }

    /// <summary>
    /// Kiểm tra GUID vé rồi lấy ảnh qua DatVeData.Ve, nơi kiểm tra vé của khách và trạng thái đơn.
    /// </summary>
    /// <param name="id">GUID vé cần trả ảnh QR.</param>
    /// <returns>Ảnh PNG của QR vé hoặc phản hồi 400, 404.</returns>
    public IActionResult Qr(Guid id)
    {
        if (!ModelState.IsValid || id == Guid.Empty)
        {
            return BadRequest();
        }

        var bytes = data.Ve(Id(), id);

        if (bytes == null)
        {
            return NotFound();
        }

        return File(bytes, "image/png");
    }

    /// <summary>
    /// Kiểm tra đồng thời môi trường Development và cờ ThanhToan:ChoPhepMoPhong để bảo vệ cổng mô phỏng.
    /// </summary>
    /// <returns>True khi cả hai điều kiện bật mô phỏng đều thỏa mãn.</returns>
    private bool MoPhongBat()
    {
        return environment.IsDevelopment() && configuration.GetValue<bool>("ThanhToan:ChoPhepMoPhong");
    }

    /// <summary>
    /// Đọc claim NameIdentifier để xác định khách đang xem hoặc thao tác đơn.
    /// </summary>
    /// <returns>Mã tài khoản đã xác thực.</returns>
    private int Id()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
