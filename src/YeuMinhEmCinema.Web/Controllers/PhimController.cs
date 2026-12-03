using System.Data;
using Microsoft.AspNetCore.Mvc;
using YeuMinhEmCinema.Web.Data;
using YeuMinhEmCinema.Web.ViewModels;

namespace YeuMinhEmCinema.Web.Controllers;
/// <summary>Khách chưa đăng nhập vẫn được xem phim, trailer, rạp và lịch.</summary>
public class PhimController : Controller
{
    private readonly PhimData data;
    /// <summary>
    /// Nhận PhimData từ DI để phục vụ chi tiết phim, lịch chiếu và danh sách rạp.
    /// </summary>
    /// <param name="data">Thành phần PhimData được DI cung cấp để đọc hoặc thao tác dữ liệu cho chức năng.</param>
    public PhimController(PhimData data)
    {
        this.data = data;
    }

    /// <summary>
    /// Kiểm tra bộ lọc, đọc phim công khai qua PhimData và dựng lịch phù hợp bằng TaoLich.
    /// </summary>
    /// <param name="id">Mã phim cần xem chi tiết.</param>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <returns>Trang chi tiết phim hoặc phản hồi 400, 404.</returns>
    public IActionResult ChiTiet(int id, int? maRap, DateTime? ngay)
    {
        if (!HopLe(id, maRap, ngay))
        {
            return BadRequest("Mã phim, rạp hoặc ngày không hợp lệ.");
        }

        var phim = data.ChiTiet(id);

        if (phim == null)
        {
            return NotFound("Phim không tồn tại hoặc đã ngừng công khai.");
        }

        var model = TaoLich(id, maRap, ngay);
        model.Phim = phim;

        return View(model);
    }

    /// <summary>
    /// Kiểm tra bộ lọc rồi dựng model lịch qua TaoLich để xem suất theo phim, rạp và ngày.
    /// </summary>
    /// <param name="maPhim">Mã phim được chọn; null nếu không giới hạn phim trong bộ lọc cho phép rỗng.</param>
    /// <param name="maRap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <returns>Trang lịch chiếu hoặc phản hồi 400 khi bộ lọc sai.</returns>
    public IActionResult Lich(int? maPhim, int? maRap, DateTime? ngay)
    {
        if (!HopLe(maPhim, maRap, ngay))
        {
            return BadRequest("Bộ lọc lịch chiếu không hợp lệ.");
        }

        return View(TaoLich(maPhim, maRap, ngay));
    }

    /// <summary>
    /// Đọc các rạp đang hoạt động qua PhimData.Rap để hiển thị danh sách rạp trên Web.
    /// </summary>
    /// <returns>Trang danh sách rạp.</returns>
    public IActionResult Rap()
    {
        return View(data.Rap());
    }

    /// <summary>
    /// Kiểm tra rạp đang hoạt động, đặt thông tin rạp vào ViewData và đọc phim có suất sắp tới tại rạp.
    /// </summary>
    /// <param name="id">Mã rạp cần xem các phim có suất sắp tới.</param>
    /// <returns>Trang phim tại rạp hoặc phản hồi 400, 404.</returns>
    public IActionResult PhimTaiRap(int id)
    {
        if (!ModelState.IsValid || id <= 0)
        {
            return BadRequest("Mã rạp không hợp lệ.");
        }

        var rap = data.Rap().AsEnumerable().FirstOrDefault(row => (int)row["MaRap"] == id);

        if (rap == null)
        {
            return NotFound("Rạp không tồn tại hoặc đang ngừng hoạt động.");
        }

        ViewData["TenRap"] = rap["TenRap"];
        ViewData["DiaChi"] = rap["DiaChi"];
        ViewData["MaRap"] = id;

        return View(data.PhimTaiRap(id));
    }

    /// <summary>
    /// Kiểm tra ModelState, mã phim, rạp dương nếu có và ngày nằm trong khoảng được chấp nhận.
    /// </summary>
    /// <param name="phim">Mã phim được chọn; null nếu không giới hạn phim trong bộ lọc cho phép rỗng.</param>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <returns>True khi toàn bộ bộ lọc hợp lệ.</returns>
    private bool HopLe(int? phim, int? rap, DateTime? ngay)
    {
        return ModelState.IsValid
            && (phim == null
            || phim > 0)
            && (rap == null
            || rap > 0)
            && (ngay == null
            || (ngay >= new DateTime(2000, 1, 1)
            && ngay < new DateTime(9999, 12, 31)));
    }

    /// <summary>
    /// Dựng model với danh mục phim, rạp và ngày mặc định theo giờ Việt Nam; tra lịch theo ngày khi có cả phim và ngày, còn lại lấy suất gần nhất.
    /// </summary>
    /// <param name="phim">Mã phim được chọn; null nếu không giới hạn phim trong bộ lọc cho phép rỗng.</param>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    /// <param name="ngay">Ngày dùng để tra dữ liệu; phần giờ được bỏ khi lọc theo ngày.</param>
    /// <returns>Model chứa điều kiện lọc và bảng suất để view hiển thị.</returns>
    private LichModel TaoLich(int? phim, int? rap, DateTime? ngay)
    {
        var model = new LichModel
        {
            MaPhim = phim,
            MaRap = rap,
            Ngay = ngay?.Date ?? DateTime.UtcNow.AddHours(7).Date,
            XemGanNhat = !ngay.HasValue,
            DanhSachPhim = data.DanhSach(),
            Rap = data.Rap()
        };
        // Không chọn phim vẫn có suất gợi ý; mọi bộ lọc khách chọn đều được giữ.
        model.Lich = phim.HasValue && ngay.HasValue ? data.Lich(phim.Value, rap, model.Ngay) : data.GanNhat(phim, rap, ngay);

        return model;
    }
}
