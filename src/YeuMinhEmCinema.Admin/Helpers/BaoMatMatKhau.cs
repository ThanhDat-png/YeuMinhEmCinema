using Microsoft.AspNetCore.Identity;

namespace YeuMinhEmCinema.Admin
{
    internal static class BaoMatMatKhau
    {
        // PasswordHasher tự tạo salt và lưu thông tin cần thiết
        // trong chuỗi băm để kiểm tra mật khẩu sau này.
        private static readonly PasswordHasher<object> BoBam = new();
        private static readonly object NguoiDung = new();
        /// <summary>
        /// Kiểm tra mật khẩu ít nhất 12 ký tự rồi dùng PasswordHasher tạo chuỗi băm cho thao tác tạo hoặc đổi mật khẩu.
        /// </summary>
        /// <param name="matKhau">Mật khẩu dạng rõ cần băm trước khi lưu.</param>
        /// <returns>Chuỗi băm chứa thông tin phục vụ xác minh mật khẩu.</returns>
        public static string TaoHash(string matKhau)
        {
            ArgumentNullException.ThrowIfNull(matKhau);

            if (matKhau.Length < 12)
            {
                throw new ArgumentException("Mật khẩu phải có ít nhất 12 ký tự.");
            }

            return BoBam.HashPassword(NguoiDung, matKhau);
        }

        /// <summary>
        /// Xác minh mật khẩu bằng PasswordHasher; xem dữ liệu rỗng hoặc lỗi định dạng hash là xác minh thất bại.
        /// </summary>
        /// <param name="matKhauHash">Chuỗi hash mật khẩu đã lưu để xác minh.</param>
        /// <param name="matKhauNhap">Mật khẩu dạng rõ người dùng vừa nhập.</param>
        /// <returns>Kết quả Failed, Success hoặc SuccessRehashNeeded của PasswordHasher.</returns>
        public static PasswordVerificationResult KiemTra(string matKhauHash, string matKhauNhap)
        {
            if (string.IsNullOrEmpty(matKhauHash) || string.IsNullOrEmpty(matKhauNhap))
            {
                return PasswordVerificationResult.Failed;
            }

            try
            {
                return BoBam.VerifyHashedPassword(NguoiDung, matKhauHash, matKhauNhap);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or IndexOutOfRangeException)
            {
                return PasswordVerificationResult.Failed;
            }
        }
    }
}
