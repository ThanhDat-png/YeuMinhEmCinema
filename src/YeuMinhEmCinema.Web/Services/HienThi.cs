using System.Globalization;

namespace YeuMinhEmCinema.Web.Services;
/// <summary>Chuyển mã trạng thái nội bộ và thời gian SQL sang nội dung khách hàng dễ đọc.</summary>
public static class HienThi
{
    /// <summary>
    /// Định dạng giá trị tiền theo văn hóa vi-VN, không có phần thập phân và thêm đơn vị đồng cho view.
    /// </summary>
    /// <param name="value">Giá trị có thể chuyển sang decimal để định dạng tiền.</param>
    /// <returns>Chuỗi tiền để hiển thị trên Web.</returns>
    public static string Tien(object value)
    {
        return Convert.ToDecimal(value).ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
    }

    /// <summary>
    /// Đổi mã trạng thái đơn hoặc vé thành nhãn tiếng Việt tại các view.
    /// </summary>
    /// <param name="value">Mã trạng thái đơn hoặc vé cần đổi sang nhãn tiếng Việt.</param>
    /// <returns>Nhãn tương ứng hoặc Không xác định khi mã không được liệt kê.</returns>
    public static string TrangThai(object value)
    {
        return value.ToString() switch
        {
            "CHO_THANH_TOAN" => "Chờ thanh toán",
            "DA_THANH_TOAN" => "Đã thanh toán",
            "DA_HUY" => "Đã hủy",
            "HET_HAN" => "Hết hạn",
            "DA_HOAN_TIEN" => "Đã hoàn tiền",
            "HIEU_LUC" => "Còn hiệu lực",
            "DA_SU_DUNG" => "Đã sử dụng",
            _ => "Không xác định"
        };
    }

    /// <summary>
    /// Cộng 7 giờ vào thời gian UTC rồi định dạng ngày, giờ để hiển thị thời điểm đơn theo giờ Việt Nam.
    /// </summary>
    /// <param name="value">Giá trị thời gian UTC có thể chuyển sang DateTime.</param>
    /// <returns>Chuỗi dd/MM/yyyy HH:mm:ss.</returns>
    public static string GioUtc(object value)
    {
        return Convert.ToDateTime(value).AddHours(7).ToString("dd/MM/yyyy HH:mm:ss");
    }

    /// <summary>Chỉ mở trailer YouTube/Vimeo qua liên kết ngoài, không nhúng HTML tùy ý.</summary>
    /// <remarks>Chỉ chấp nhận URL trailer tuyệt đối HTTPS, không có thông tin đăng nhập và thuộc các tên miền YouTube, Vimeo được liệt kê.</remarks>
    /// <param name="value">Đường dẫn trailer dạng chuỗi cần kiểm tra.</param>
    /// <returns>URL tuyệt đối đã chuẩn hóa hoặc null nếu không thỏa điều kiện.</returns>
    public static string? Trailer(object value)
    {
        if (Uri.TryCreate(value as string, UriKind.Absolute, out var uri)
            && uri.Scheme == "https"
            && string.IsNullOrEmpty(uri.UserInfo)
            && uri.Host is "youtube.com" or "www.youtube.com" or "youtu.be" or "vimeo.com" or "www.vimeo.com")
        {
            return uri.AbsoluteUri;
        }

        return null;
    }
}
