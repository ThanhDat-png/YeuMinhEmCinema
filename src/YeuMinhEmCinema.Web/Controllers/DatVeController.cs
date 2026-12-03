using System.Security.Claims;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using YeuMinhEmCinema.Web.Data;
using YeuMinhEmCinema.Web.Services;
using YeuMinhEmCinema.Web.ViewModels;

namespace YeuMinhEmCinema.Web.Controllers;
/// <summary>Ghế và bắp nước được kiểm tra lại tại server trước khi giữ bằng SQL.</summary>
[Authorize(Roles = "KhachHang")]
public class DatVeController : Controller
{
    private readonly DatVeData data;
    private readonly TaiKhoanData taiKhoan;
    /// <summary>
    /// Nhận các thành phần dữ liệu đặt vé và tài khoản từ DI để dùng trong các bước chọn ghế, bắp nước và giữ ghế.
    /// </summary>
    /// <param name="data">Thành phần DatVeData được DI cung cấp để đọc hoặc thao tác dữ liệu cho chức năng.</param>
    /// <param name="taiKhoan">Thành phần đọc hồ sơ tài khoản để điền thông tin liên hệ khi đặt vé.</param>
    public DatVeController(DatVeData data, TaiKhoanData taiKhoan)
    {
        this.data = data;
        this.taiKhoan = taiKhoan;
    }

    /// <summary>
    /// Bắt đầu đặt vé: kiểm tra mã suất, đọc hồ sơ khách, tạo mã yêu cầu mới và nạp suất, ghế, menu qua Tai.
    /// </summary>
    /// <param name="id">Mã suất chiếu cần đặt vé.</param>
    /// <returns>Trang chọn ghế, yêu cầu đăng nhập hoặc phản hồi 400, 404 theo dữ liệu.</returns>
    [HttpGet]
    public IActionResult Ghe(int id)
    {
        if (!ModelState.IsValid || id < 1)
        {
            return BadRequest("Suất chiếu không hợp lệ.");
        }

        var row = taiKhoan.HoSo(Id());

        if (row == null)
        {
            return Challenge();
        }

        var model = new DatVeModel
        {
            MaSuatChieu = id,
            MaYeuCau = Guid.NewGuid(),
            HoTen = (string)row["HoTen"],
            DienThoai = row["DienThoai"] as string
        };

        if (!Tai(model))
        {
            return NotFound("Suất chiếu đã ngừng bán hoặc đã bắt đầu.");
        }

        return View(model);
    }

    /// <summary>
    /// Nạp lại dữ liệu và kiểm tra ghế trước khi chuyển từ bước chọn ghế sang chọn bắp nước.
    /// </summary>
    /// <param name="model">Thông tin suất, ghế, bắp nước, mã yêu cầu và liên hệ; được bổ sung dữ liệu hiển thị khi nạp.</param>
    /// <returns>Trang bắp nước khi hợp lệ, trang ghế có lỗi hoặc phản hồi 400 khi suất ngừng bán.</returns>
    [HttpPost]
    public IActionResult BapNuoc(DatVeModel model)
    {
        if (!Tai(model))
        {
            return BadRequest("Suất chiếu không còn mở bán.");
        }

        KiemTraGhe(model);

        if (!ModelState.IsValid)
        {
            return View("Ghe", model);
        }

        model.ChonBap = true;

        return View(model);
    }

    /// <summary>
    /// Kiểm tra cấu trúc lựa chọn rồi gọi DatVeData.TaoDon; khi lỗi nghiệp vụ SQL thì tải lại ghế và giữ các ghế còn chọn được.
    /// </summary>
    /// <param name="model">Thông tin suất, ghế, bắp nước, mã yêu cầu và liên hệ; được bổ sung dữ liệu hiển thị khi nạp.</param>
    /// <returns>Chuyển đến chi tiết đơn, trang ghế hoặc bắp nước có lỗi, hay phản hồi 400.</returns>
    [HttpPost]
    public IActionResult GiuGhe(DatVeModel model)
    {
        if (!Tai(model))
        {
            return BadRequest("Suất chiếu không còn mở bán.");
        }

        // Retry trước tiên để SQL trả đơn cũ theo MaYeuCau, không từ chối ghế do chính đơn đó đang giữ.
        if (model.Ghe.Count is < 1 or > 8
            || model.Ghe.Distinct().Count() != model.Ghe.Count
            || model.MaYeuCau == Guid.Empty
            || model.Fnb.Count > 1000
            || model.Fnb.Count(f => f.SoLuong > 0) > 20
            || model.Fnb.Select(f => f.MaSanPham).Distinct().Count() != model.Fnb.Count)
        {
            ModelState.AddModelError("", "Chọn 1–8 ghế khác nhau và tối đa 20 sản phẩm.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                var don = data.TaoDon(Id(), model);

                return RedirectToAction("ChiTiet", "Don", new
                {
                    id = don
                });
            }
            catch (SqlException exception) when (exception.Number >= 50000 && exception.Number < 51000)
            {
                ModelState.AddModelError("", WebErrors.ThongBao(exception));
                Tai(model);
                model.Ghe = model.Ghe.Where(
                    ma => model.SoDo.AsEnumerable().Any(r => (int)r["MaGhe"] == ma
                        && (string)r["TinhTrang"] == "Trống"
                        && r["Gia"] != DBNull.Value)).ToList();
                TempData["ThongBao"] = "Trạng thái ghế đã được tải lại. Vui lòng kiểm tra lựa chọn.";
                Tai(model);

                return View("Ghe", model);
            }
        }

        model.ChonBap = true;

        return View("BapNuoc", model);
    }

    /// <summary>
    /// Nạp suất còn được bán, sơ đồ ghế và menu qua DatVeData vào model dùng chung giữa các bước đặt vé.
    /// </summary>
    /// <param name="model">Thông tin suất, ghế, bắp nước, mã yêu cầu và liên hệ; được bổ sung dữ liệu hiển thị khi nạp.</param>
    /// <returns>True khi tìm được suất và nạp xong; false nếu mã không hợp lệ theo điều kiện kiểm tra hoặc không có suất.</returns>
    private bool Tai(DatVeModel model)
    {
        if (!ModelState.IsValid && model.MaSuatChieu < 1)
        {
            return false;
        }

        model.Suat = data.Suat(model.MaSuatChieu);

        if (model.Suat == null)
        {
            return false;
        }

        model.SoDo = data.Ghe(model.MaSuatChieu);
        model.Menu = data.Menu();

        return true;
    }

    /// <summary>
    /// Kiểm tra có 1–8 ghế khác nhau, mỗi ghế còn trống và có giá trên sơ đồ đã nạp; ghi lỗi vào ModelState.
    /// </summary>
    /// <param name="model">Thông tin suất, ghế, bắp nước, mã yêu cầu và liên hệ; được bổ sung dữ liệu hiển thị khi nạp.</param>
    private void KiemTraGhe(DatVeModel model)
    {
        if (model.Ghe.Count is < 1 or > 8 || model.Ghe.Distinct().Count() != model.Ghe.Count)
        {
            ModelState.AddModelError("", "Chọn từ 1 đến 8 ghế khác nhau.");
        }

        foreach (var ma in model.Ghe)
        {
            if (!model.SoDo.AsEnumerable().Any(r => (int)r["MaGhe"] == ma
                && (string)r["TinhTrang"] == "Trống"
                && r["Gia"] != DBNull.Value))
            {
                ModelState.AddModelError("", "Một ghế đã được giữ, đã bán, hỏng hoặc chưa có giá. Hãy chọn lại.");
                break;
            }
        }
    }

    /// <summary>
    /// Lấy mã tài khoản từ claim NameIdentifier của khách đã xác thực để truyền cho tầng dữ liệu đặt vé.
    /// </summary>
    /// <returns>Mã tài khoản hiện tại.</returns>
    private int Id()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
