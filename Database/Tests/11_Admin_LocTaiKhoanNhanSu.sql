-- Chỉ đọc dữ liệu: chạy trên database đang cần kiểm tra sau script 31.
-- Chọn một người quản trị có quyền NHAN_VIEN_QUAN_LY, không giả danh khách để kiểm tra.
SET NOCOUNT ON;
DECLARE @Actor INT = (SELECT TOP(1) MaTaiKhoan FROM dbo.v_YMC_QuyenTaiKhoan WHERE MaQuyen='NHAN_VIEN_QUAN_LY' ORDER BY MaTaiKhoan);
IF @Actor IS NULL THROW 50995,N'Không có tài khoản đủ quyền để kiểm tra.',1;
DECLARE @Rows TABLE (
    MaTaiKhoan INT, TenDangNhap VARCHAR(50), Email NVARCHAR(254), DangHoatDong BIT,
    KhoaDenLuc DATETIME2(0), TaiKhoanPhienBan BINARY(8), MaNhanVien INT, HoTen NVARCHAR(150),
    DienThoai VARCHAR(20), DangLamViec BIT, NhanVienPhienBan BINARY(8), VaiTro NVARCHAR(MAX), RapLamViec NVARCHAR(MAX)
);
INSERT @Rows EXEC dbo.sp_YMC_TimNhanVienAdmin @Actor;
IF EXISTS(
    SELECT 1 FROM @Rows x WHERE x.MaNhanVien IS NULL AND NOT EXISTS(
        SELECT 1 FROM dbo.TaiKhoanVaiTro tv JOIN dbo.VaiTro v ON v.MaVaiTro=tv.MaVaiTro
        WHERE tv.MaTaiKhoan=x.MaTaiKhoan AND v.TenVaiTro IN('ADMIN','QUAN_LY','BAN_VE','SOAT_VE'))
) THROW 50995,N'FAIL: còn tài khoản ngoài nhân sự.',1;
IF EXISTS(
    SELECT t.MaTaiKhoan FROM dbo.TaiKhoan t WHERE EXISTS(SELECT 1 FROM dbo.NhanVien n WHERE n.MaTaiKhoan=t.MaTaiKhoan)
    OR EXISTS(SELECT 1 FROM dbo.TaiKhoanVaiTro tv JOIN dbo.VaiTro v ON v.MaVaiTro=tv.MaVaiTro
        WHERE tv.MaTaiKhoan=t.MaTaiKhoan AND v.TenVaiTro IN('ADMIN','QUAN_LY','BAN_VE','SOAT_VE'))
    EXCEPT SELECT MaTaiKhoan FROM @Rows
) THROW 50995,N'FAIL: mất tài khoản nhân sự cần giữ.',1;
PRINT N'PASS: danh sách đúng tập nhân viên/quản trị, giữ nguyên 13 cột.';
DECLARE @Keyword NVARCHAR(150);
DECLARE Customers CURSOR LOCAL FAST_FORWARD FOR
    SELECT t.TenDangNhap FROM dbo.TaiKhoan t
    WHERE NOT EXISTS(SELECT 1 FROM dbo.NhanVien n WHERE n.MaTaiKhoan=t.MaTaiKhoan)
    AND NOT EXISTS(SELECT 1 FROM dbo.TaiKhoanVaiTro tv JOIN dbo.VaiTro v ON v.MaVaiTro=tv.MaVaiTro
        WHERE tv.MaTaiKhoan=t.MaTaiKhoan AND v.TenVaiTro IN('ADMIN','QUAN_LY','BAN_VE','SOAT_VE'))
    UNION ALL
    SELECT CONVERT(NVARCHAR(150),t.MaTaiKhoan) FROM dbo.TaiKhoan t
    WHERE NOT EXISTS(SELECT 1 FROM dbo.NhanVien n WHERE n.MaTaiKhoan=t.MaTaiKhoan)
    AND NOT EXISTS(SELECT 1 FROM dbo.TaiKhoanVaiTro tv JOIN dbo.VaiTro v ON v.MaVaiTro=tv.MaVaiTro
        WHERE tv.MaTaiKhoan=t.MaTaiKhoan AND v.TenVaiTro IN('ADMIN','QUAN_LY','BAN_VE','SOAT_VE'));
OPEN Customers;
FETCH NEXT FROM Customers INTO @Keyword;
WHILE @@FETCH_STATUS=0
BEGIN
    DELETE @Rows;
    INSERT @Rows EXEC dbo.sp_YMC_TimNhanVienAdmin @Actor,@Keyword;
    IF EXISTS(SELECT 1 FROM @Rows x WHERE x.MaNhanVien IS NULL AND NOT EXISTS(
        SELECT 1 FROM dbo.TaiKhoanVaiTro tv JOIN dbo.VaiTro v ON v.MaVaiTro=tv.MaVaiTro
        WHERE tv.MaTaiKhoan=x.MaTaiKhoan AND v.TenVaiTro IN('ADMIN','QUAN_LY','BAN_VE','SOAT_VE')))
        THROW 50995,N'FAIL: tìm theo tên/mã làm lộ khách hàng trong nhân sự.',1;
    FETCH NEXT FROM Customers INTO @Keyword;
END;
CLOSE Customers;
DEALLOCATE Customers;
PRINT N'PASS: tìm theo tên và mã tài khoản không vượt bộ lọc nhân sự.';
DELETE @Rows;
INSERT @Rows EXEC dbo.sp_YMC_TimNhanVienAdmin @Actor,N'   ';
IF NOT EXISTS(SELECT 1 FROM @Rows WHERE MaTaiKhoan=@Actor) THROW 50995,N'FAIL: từ khóa trắng không trả quản trị.',1;
PRINT N'PASS: từ khóa trắng vẫn giữ tài khoản quản trị.';