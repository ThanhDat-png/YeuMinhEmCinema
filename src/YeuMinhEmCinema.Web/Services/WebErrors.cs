using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace YeuMinhEmCinema.Web.Services;
/// <summary>Ghi mã chẩn đoán an toàn, không ghi câu SQL, cookie, mật khẩu hay kết nối.</summary>
public class WebErrors : IExceptionFilter
{
    private readonly ILogger<WebErrors> logger;
    /// <summary>
    /// Nhận logger từ DI để ghi nhận lỗi chưa được controller xử lý.
    /// </summary>
    /// <param name="logger">Bộ ghi log được DI cung cấp cho thành phần.</param>
    public WebErrors(ILogger<WebErrors> logger)
    {
        this.logger = logger;
    }

    /// <summary>
    /// Chuyển lỗi trùng tên, email hoặc lỗi nghiệp vụ SQL thành thông báo cho form Web.
    /// </summary>
    /// <param name="exception">Ngoại lệ SQL cần đổi thành thông báo hiển thị cho khách.</param>
    /// <returns>Thông báo trùng, thông báo từ SQL trong dải 50000–50999 hoặc lỗi chung.</returns>
    public static string ThongBao(SqlException exception)
    {
        if (exception.Number is 2601 or 2627)
        {
            return "Tên đăng nhập hoặc email đã được sử dụng. Vui lòng kiểm tra lại.";
        }

        if (exception.Number >= 50000 && exception.Number < 51000)
        {
            return exception.Message;
        }

        return "Chưa xử lý được dữ liệu. Vui lòng thử lại sau.";
    }

    /// <summary>
    /// Ghi loại lỗi và mã SQL, trả view lỗi chung với HTTP 503 rồi đánh dấu ngoại lệ đã xử lý.
    /// </summary>
    /// <param name="context">Ngữ cảnh ngoại lệ MVC để đặt kết quả lỗi và đánh dấu đã xử lý.</param>
    public void OnException(ExceptionContext context)
    {
        logger.LogError(
            "Lỗi Web: {Loai}; mã SQL: {Ma}",
            context.Exception.GetType().Name,
            (context.Exception as SqlException)?.Number);
        context.Result = new ViewResult
        {
            ViewName = "~/Views/Home/Loi.cshtml",
            StatusCode = 503
        };
        context.ExceptionHandled = true;
    }
}
