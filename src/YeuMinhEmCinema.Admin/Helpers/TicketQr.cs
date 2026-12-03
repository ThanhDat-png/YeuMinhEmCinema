using QRCoder;

namespace YeuMinhEmCinema.Admin;

internal static class TicketQr
{
    /// <summary>
    /// Dùng QRCoder tạo ảnh QR từ GUID vé dạng D để chèn vào phiếu đơn.
    /// </summary>
    /// <param name="ticket">GUID vé cần chuyển thành mã QR.</param>
    /// <returns>Dữ liệu ảnh PNG với mức sửa lỗi M và kích thước điểm 5.</returns>
    internal static byte[] Create(Guid ticket)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(ticket.ToString("D"), QRCodeGenerator.ECCLevel.M);
        using var qr = new PngByteQRCode(data);

        return qr.GetGraphic(5);
    }
}
