-- Sửa danh sách nhân sự: chạy riêng trong YeuMinhEmCinema đã cài SQL 00–30.
-- Không đổi dữ liệu, mật khẩu, vai trò hoặc hợp đồng cột. Chạy lại an toàn.
USE YeuMinhEmCinema;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.sp_YMC_TimNhanVienAdmin
    @NguoiThucHien INT,
    @TuKhoa NVARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.sp_YMC_YeuCauQuyen @NguoiThucHien, 'NHAN_VIEN_QUAN_LY';
    DECLARE @K NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@TuKhoa)), N'');

    SELECT t.MaTaiKhoan, t.TenDangNhap, t.Email, t.DangHoatDong,
        t.KhoaDenLuc, t.PhienBan AS TaiKhoanPhienBan,
        n.MaNhanVien, n.HoTen, n.DienThoai, n.DangLamViec,
        n.PhienBan AS NhanVienPhienBan,
        (SELECT STRING_AGG(v.TenHienThi, N', ')
         FROM dbo.TaiKhoanVaiTro tv
         JOIN dbo.VaiTro v ON v.MaVaiTro = tv.MaVaiTro
         WHERE tv.MaTaiKhoan = t.MaTaiKhoan) AS VaiTro,
        (SELECT STRING_AGG(r.TenRap, N', ')
         FROM dbo.NhanVienRap nr
         JOIN dbo.Rap r ON r.MaRap = nr.MaRap
         WHERE nr.MaNhanVien = n.MaNhanVien) AS RapLamViec
    FROM dbo.TaiKhoan t
    LEFT JOIN dbo.NhanVien n ON n.MaTaiKhoan = t.MaTaiKhoan
    WHERE
        -- Giữ hồ sơ nhân viên, kể cả đã nghỉ/khóa, để quản trị có thể xem lịch sử.
        -- Admin không bắt buộc có hồ sơ NhanVien nên phải kiểm tra vai trò riêng.
        (
            n.MaNhanVien IS NOT NULL
            OR EXISTS
            (
                SELECT 1
                FROM dbo.TaiKhoanVaiTro tv
                JOIN dbo.VaiTro v ON v.MaVaiTro = tv.MaVaiTro
                WHERE tv.MaTaiKhoan = t.MaTaiKhoan
                    AND v.TenVaiTro IN ('ADMIN', 'QUAN_LY', 'BAN_VE', 'SOAT_VE')
            )
        )
        -- Ngoặc bao trọn các nhánh OR, tránh từ khóa vượt qua bộ lọc nhân sự.
        AND
        (
            @K IS NULL
            OR CHARINDEX(@K, t.TenDangNhap) > 0
            OR CHARINDEX(@K, n.HoTen) > 0
            OR CHARINDEX(@K, n.DienThoai) > 0
            OR n.MaNhanVien = TRY_CONVERT(INT, @K)
            OR t.MaTaiKhoan = TRY_CONVERT(INT, @K)
        )
    ORDER BY t.MaTaiKhoan;
END;
GO