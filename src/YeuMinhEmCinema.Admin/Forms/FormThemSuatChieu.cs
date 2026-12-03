namespace YeuMinhEmCinema.Admin;

public sealed class FormThemSuatChieu : FormSuatChieuBase
{
    public int MaSuatChieuMoi => MaDaLuu;

    /// <summary>
    /// Mở chức năng thêm suất bằng FormSuatChieuBase với mã và dữ liệu cũ đều rỗng.
    /// </summary>
    public FormThemSuatChieu() : base(null, null)
    {
    }
}
