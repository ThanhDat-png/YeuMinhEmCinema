using System.Data;
using Microsoft.Data.SqlClient;

namespace YeuMinhEmCinema.Web.Data;
/// <summary>Thực thi ADO.NET có tham số và giải phóng kết nối sau mỗi thao tác.</summary>
public class WebDb
{
    private readonly IConfiguration configuration;
    /// <summary>
    /// Nhận cấu hình từ DI để tầng dữ liệu Web chọn chuỗi kết nối khi thực thi truy vấn.
    /// </summary>
    /// <param name="configuration">Cấu hình ứng dụng dùng đọc chuỗi kết nối hoặc cờ mô phỏng tại nơi sử dụng.</param>
    public WebDb(IConfiguration configuration)
    {
        this.configuration = configuration;
    }

    /// <summary>
    /// Chọn chuỗi Cinema hoặc YMC_CONNECTION và mở kết nối; giải phóng đối tượng nếu mở thất bại.
    /// </summary>
    /// <returns>SqlConnection đã mở, nơi gọi cần giải phóng.</returns>
    public SqlConnection Open()
    {
        var value = configuration.GetConnectionString("Cinema") ?? Environment.GetEnvironmentVariable("YMC_CONNECTION");

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("Chưa cấu hình kết nối Cinema.");
        }

        var connection = new SqlConnection(value);

        try
        {
            connection.Open();
        }
        catch
        {
            connection.Dispose();
            throw;
        }

        return connection;
    }

    /// <summary>Chỉ nội dung SQL cố định trong DAL được truyền vào đây.</summary>
    /// <remarks>Mở kết nối, tạo lệnh SQL hoặc procedure, gắn tham số và đọc các bảng bằng SqlDataAdapter.</remarks>
    /// <param name="sql">Câu SQL cố định hoặc tên procedure tùy chế độ thực thi.</param>
    /// <param name="procedure">True để thực thi tên stored procedure, false để thực thi câu SQL trực tiếp.</param>
    /// <param name="parameters">Danh sách tham số SQL truyền riêng khỏi nội dung lệnh.</param>
    /// <returns>DataSet chứa kết quả thực thi.</returns>
    public DataSet Read(string sql, bool procedure = false, params SqlParameter[] parameters)
    {
        using var connection = Open();
        using var command = new SqlCommand(sql, connection);

        if (procedure)
        {
            command.CommandType = CommandType.StoredProcedure;
        }

        command.Parameters.AddRange(parameters);
        using var adapter = new SqlDataAdapter(command);
        var result = new DataSet();
        adapter.Fill(result);

        return result;
    }

    /// <summary>
    /// Dùng Read để lấy bảng đầu, phục vụ các truy vấn Web chỉ cần một bảng.
    /// </summary>
    /// <param name="sql">Câu SQL cố định hoặc tên procedure tùy chế độ thực thi.</param>
    /// <param name="procedure">True để thực thi tên stored procedure, false để thực thi câu SQL trực tiếp.</param>
    /// <param name="parameters">Danh sách tham số SQL truyền riêng khỏi nội dung lệnh.</param>
    /// <returns>Bảng đầu tiên hoặc bảng rỗng nếu lệnh không trả bảng.</returns>
    public DataTable Table(string sql, bool procedure = false, params SqlParameter[] parameters)
    {
        var result = Read(sql, procedure, parameters);

        if (result.Tables.Count == 0)
        {
            return new DataTable();
        }

        return result.Tables[0];
    }

    /// <summary>Khai báo kiểu theo giá trị server, luôn truyền riêng khỏi chuỗi SQL.</summary>
    /// <remarks>Suy kiểu SQL từ giá trị CLR, tạo tham số và chuyển null thành DBNull để dùng chung trong các lớp dữ liệu Web.</remarks>
    /// <param name="name">Tên tham số SQL.</param>
    /// <param name="value">Giá trị để suy kiểu SQL; null được đổi thành DBNull.</param>
    /// <returns>SqlParameter đã đặt tên, kiểu và giá trị.</returns>
    public static SqlParameter P(string name, object? value)
    {
        var type = value switch
        {
            int => SqlDbType.Int,
            long => SqlDbType.BigInt,
            bool => SqlDbType.Bit,
            Guid => SqlDbType.UniqueIdentifier,
            DateTime => SqlDbType.DateTime2,
            byte[] => SqlDbType.VarBinary,
            decimal => SqlDbType.Decimal,
            _ => SqlDbType.NVarChar
        };

        return new SqlParameter(name, type)
        {
            Value = value ?? DBNull.Value
        };
    }
}
