using System.Data;

namespace YeuMinhEmCinema.Admin;

public sealed class FormSuaSuatChieu : FormSuatChieuBase
{
    /// <summary>
    /// Mở chức năng sửa suất bằng cách truyền mã và dòng dữ liệu hiện có cho FormSuatChieuBase.
    /// </summary>
    /// <param name="ma">Mã suất chiếu cần cập nhật.</param>
    /// <param name="row">Dòng dữ liệu suất để điền form; null ở chế độ thêm mới.</param>
    public FormSuaSuatChieu(int ma, DataRow row) : base(ma, row)
    {
    }
}
