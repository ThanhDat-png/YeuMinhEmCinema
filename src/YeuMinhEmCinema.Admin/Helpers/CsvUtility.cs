using System.Data;
using System.Globalization;
using System.Text;

namespace YeuMinhEmCinema.Admin;

public static class CsvUtility
{
    /// <summary>
    /// Bao chuỗi thành một ô CSV, nhân đôi dấu nháy và thêm dấu nháy đơn trước nội dung có thể bị hiểu là công thức.
    /// </summary>
    /// <param name="s">Nội dung một ô CSV; null được xem là chuỗi rỗng.</param>
    /// <returns>Chuỗi ô CSV đã xử lý ký tự và tiền tố nhạy cảm.</returns>
    public static string O(string? s)
    {
        s ??= "";
        var clean = s.TrimStart();

        if ((clean.Length > 0 && "=+-@".Contains(clean[0])) || s.StartsWith('\t') || s.StartsWith('\r') || s.StartsWith('\n'))
            s = "'" + s;

        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>
    /// Ghi tiêu đề và từng dòng bảng ra CSV UTF-8 có BOM, dùng O cho mọi ô và định dạng ngày, số nhất quán.
    /// </summary>
    /// <param name="path">Đường dẫn CSV đích; file hiện có sẽ được ghi lại.</param>
    /// <param name="table">Bảng dữ liệu cần xuất, gồm cả tên cột làm hàng tiêu đề.</param>
    public static void Ghi(string path, DataTable table)
    {
        using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
        writer.WriteLine(string.Join(",", table.Columns.Cast<DataColumn>().Select(c => O(c.ColumnName))));

        foreach (DataRow row in table.Rows)
            writer.WriteLine(
                string.Join(
                    ",",
                    table.Columns.Cast<DataColumn>().Select(
                        c => O(
                            row[c] is DateTime d ? d.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : Convert.ToString(row[c], CultureInfo.InvariantCulture)))));
    }
}
