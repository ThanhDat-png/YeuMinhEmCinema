using System.Data;
using Microsoft.Data.SqlClient;

namespace YeuMinhEmCinema.Admin;

internal readonly record struct Tvp(string TypeName, DataTable Value);
internal static class Db
{
    internal static int Actor => PhienDangNhap.TaiKhoan?.MaTaiKhoan ?? throw new InvalidOperationException("Bạn cần đăng nhập lại.");

    /// <summary>
    /// Tạo lệnh SQL hoặc procedure với thời gian chờ 30 giây; suy kiểu tham số, xử lý TVP và giá trị null cho tầng dữ liệu Admin.
    /// </summary>
    /// <param name="text">Câu SQL hoặc tên procedure cần thực thi.</param>
    /// <param name="proc">True để thực thi tên stored procedure, false để thực thi câu SQL trực tiếp.</param>
    /// <param name="args">Các cặp tên, giá trị tham số SQL; giá trị Tvp được đóng gói dạng bảng.</param>
    /// <returns>Lệnh SQL đã gắn tham số nhưng chưa thực thi.</returns>
    internal static SqlCommand Command(string text, bool proc, params (string Name, object? Value)[] args)
    {
        var c = new SqlCommand(text)
        {
            CommandType = proc ? CommandType.StoredProcedure : CommandType.Text,
            CommandTimeout = 30
        };
        foreach (var (n, v) in args)
        {
            SqlParameter p;

            if (v is Tvp tv)
            {
                p = c.Parameters.Add(n, SqlDbType.Structured);
                p.TypeName = tv.TypeName;
                p.Value = tv.Value;
                continue;
            }

            var type = v switch
            {
                int => SqlDbType.Int,
                long => SqlDbType.BigInt,
                bool => SqlDbType.Bit,
                Guid => SqlDbType.UniqueIdentifier,
                DateTime => SqlDbType.DateTime2,
                decimal => SqlDbType.Decimal,
                byte[] => SqlDbType.Binary,
                _ => SqlDbType.NVarChar
            };
            p = c.Parameters.Add(n, type);
            p.Value = v ?? DBNull.Value;

            if (type == SqlDbType.NVarChar)
                p.Size = -1;

            if (type == SqlDbType.Binary)
                p.Size = 8;

            if (type == SqlDbType.Decimal)
            {
                p.Precision = 18;
                p.Scale = 0;
            }

            if (type == SqlDbType.DateTime2)
                p.Scale = 0;
        }

        return c;
    }

    /// <summary>
    /// Tạo kết nối từ CauHinh, dùng SqlDataAdapter đọc mọi bảng kết quả và giải phóng cả lệnh sau khi đọc.
    /// </summary>
    /// <param name="c">Lệnh cần thực thi; hàm giải phóng lệnh sau khi đọc.</param>
    /// <returns>DataSet chứa các bảng kết quả.</returns>
    internal static DataSet Read(SqlCommand c)
    {
        using (c)
            using (var cn = new SqlConnection(CauHinh.ChuoiKetNoi))
                using (var da = new SqlDataAdapter(c))
                {
                    c.Connection = cn;
                    var ds = new DataSet();
                    da.Fill(ds);

                    return ds;
                }
    }

    /// <summary>
    /// Thực thi SQL trực tiếp qua Command và Read cho các thao tác đọc trong Admin.
    /// </summary>
    /// <param name="sql">Câu SQL cố định hoặc tên procedure tùy chế độ thực thi.</param>
    /// <param name="p">Các cặp tên và giá trị tham số của lệnh dữ liệu.</param>
    /// <returns>Bảng kết quả đầu tiên.</returns>
    internal static DataTable Query(string sql, params (string, object?)[] p)
    {
        return Read(Command(sql, false, p)).Tables[0];
    }

    /// <summary>
    /// Gọi stored procedure qua Command và Read để nhận nhiều bảng kết quả.
    /// </summary>
    /// <param name="name">Tên stored procedure cần gọi.</param>
    /// <param name="p">Các cặp tên và giá trị tham số của lệnh dữ liệu.</param>
    /// <returns>DataSet do procedure trả về.</returns>
    internal static DataSet Call(string name, params (string, object?)[] p)
    {
        return Read(Command(name, true, p));
    }

    /// <summary>
    /// Gọi procedure qua Call khi nơi sử dụng chỉ cần một bảng.
    /// </summary>
    /// <param name="name">Tên stored procedure cần gọi.</param>
    /// <param name="p">Các cặp tên và giá trị tham số của lệnh dữ liệu.</param>
    /// <returns>Bảng đầu tiên của kết quả procedure.</returns>
    internal static DataTable Table(string name, params (string, object?)[] p)
    {
        return Call(name, p).Tables[0];
    }

    /// <summary>
    /// Yêu cầu SQL kiểm tra quyền và phạm vi rạp của tài khoản hiện tại qua sp_YMC_YeuCauQuyen; ngoại lệ được chuyển cho nơi gọi.
    /// </summary>
    /// <param name="right">Mã quyền cần kiểm tra.</param>
    /// <param name="rap">Mã rạp dùng để giới hạn phạm vi dữ liệu; null nếu không lọc rạp.</param>
    internal static void Require(string right, int? rap = null)
    {
        Call("dbo.sp_YMC_YeuCauQuyen", ("@MaTaiKhoan", Actor), ("@MaQuyen", right), ("@MaRap", rap));
    }

    /// <summary>
    /// Kiểm tra mã quyền trong danh sách đã lưu ở phiên đăng nhập để điều khiển giao diện.
    /// </summary>
    /// <param name="right">Mã quyền cần kiểm tra.</param>
    /// <returns>True nếu phiên hiện tại chứa quyền được hỏi.</returns>
    internal static bool Has(string right)
    {
        return PhienDangNhap.TaiKhoan?.DanhSachQuyen.Contains(right) == true;
    }

    /// <summary>
    /// Tải lại quyền bằng sp_YMC_LayQuyenTaiKhoan và thay thông tin phiên, giữ nguyên mã cùng tên tài khoản.
    /// </summary>
    internal static void RefreshRights()
    {
        var current = PhienDangNhap.TaiKhoan ?? throw new InvalidOperationException("Bạn chưa đăng nhập.");
        var t = Table("dbo.sp_YMC_LayQuyenTaiKhoan", ("@MaTaiKhoan", Actor));
        PhienDangNhap.TaiKhoan = new KetQuaDangNhap
        {
            MaTaiKhoan = current.MaTaiKhoan,
            TenDangNhap = current.TenDangNhap,
            DanhSachQuyen = t.AsEnumerable().Select(r => (string)r["MaQuyen"]).ToArray()
        };
    }

    /// <summary>
    /// Đọc rạp trong phạm vi tài khoản theo fn_YMC_CoPhamViRap để nạp bộ chọn rạp.
    /// </summary>
    /// <returns>Bảng mã và tên rạp được phép truy cập.</returns>
    internal static DataTable Raps()
    {
        return Query(
            "SELECT MaRap,TenRap FROM dbo.Rap WHERE dbo.fn_YMC_CoPhamViRap(@A,MaRap)=1 ORDER BY MaRap",
            ("@A", Actor));
    }

    /// <summary>
    /// Tra mã rạp từ một phòng để phục vụ kiểm tra quyền theo phạm vi.
    /// </summary>
    /// <param name="room">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <returns>Mã rạp của phòng; ném ngoại lệ nếu không tìm thấy.</returns>
    internal static int RoomRap(int room)
    {
        return Convert.ToInt32(
            Query("SELECT MaRap FROM dbo.PhongChieu WHERE MaPhong=@P", ("@P", room)).Rows.Cast<DataRow>().FirstOrDefault()?[0] ?? throw new ArgumentException("Không tìm thấy phòng."));
    }

    /// <summary>
    /// Lấy dòng đầu trong bảng cho các thao tác tra một đối tượng.
    /// </summary>
    /// <param name="t">Bảng dữ liệu cần lấy dòng đầu.</param>
    /// <returns>Dòng đầu hoặc null khi bảng không có dòng.</returns>
    internal static DataRow? First(DataTable t)
    {
        return t.Rows.Count > 0 ? t.Rows[0] : null;
    }

    /// <summary>
    /// Ghi thông tin kỹ thuật lỗi vào admin.log khi có thể rồi chuyển ngoại lệ thành thông báo phù hợp cho màn hình Admin.
    /// </summary>
    /// <param name="ex">Ngoại lệ cần ghi nhận và chuyển thành thông báo giao diện.</param>
    /// <returns>Thông báo nghiệp vụ, lỗi trùng dữ liệu, mã lỗi SQL hoặc lỗi xử lý chung.</returns>
    internal static string Error(Exception ex)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "YeuMinhEmCinema",
                "Logs");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "admin.log"),
                $"{DateTime.UtcNow:O} {ex.GetType().Name} {(ex is SqlException se ? se.Number : 0)}\n{ex.StackTrace}\n");
        }
        catch
        {
        }

        if (ex is SqlException s)
        {
            if (s.Number >= 50000)
                return s.Message;

            if (s.Number is 2601 or 2627)
                return "Dữ liệu bị trùng. Hãy tải lại và kiểm tra mã/tên.";

            return $"Lỗi SQL {s.Number} tại {s.Procedure} (dòng {s.LineNumber}).\nHãy gửi mã lỗi này để kiểm tra đúng nguyên nhân.";
        }

        return ex is ArgumentException or InvalidOperationException ? ex.Message : "Có lỗi xử lý. Hãy tải lại dữ liệu và thử lại.";
    }
}
