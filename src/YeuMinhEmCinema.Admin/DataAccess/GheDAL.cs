using System.Data;

namespace YeuMinhEmCinema.Admin;

public static class GheDAL
{
    /// <summary>
    /// Đọc danh mục loại ghế sau khi yêu cầu quyền RAP_XEM, phục vụ lựa chọn loại ghế khi quản lý sơ đồ.
    /// </summary>
    /// <returns>Bảng mã và tên loại ghế.</returns>
    public static DataTable LayDanhSachLoaiGhe()
    {
        Db.Require("RAP_XEM");

        return Db.Query("SELECT MaLoai,TenLoai FROM dbo.LoaiGhe ORDER BY MaLoai");
    }

    /// <summary>
    /// Đọc ghế cùng tên loại ghế của phòng, kiểm tra quyền xem trong phạm vi rạp và sắp theo hàng, số ghế.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <returns>Bảng ghế của phòng.</returns>
    public static DataTable LayDanhSachGheTheoPhong(int maPhong)
    {
        Db.Require("RAP_XEM", Db.RoomRap(maPhong));

        return Db.Query(
            "SELECT g.*,l.TenLoai TenLoaiGhe FROM dbo.Ghe g JOIN dbo.LoaiGhe l ON l.MaLoai=g.MaLoaiGhe WHERE g.MaPhong=@P ORDER BY LEN(g.HangGhe),g.HangGhe,g.SoGhe",
            ("@P", maPhong));
    }

    /// <summary>
    /// Đếm số dòng ghế do LayDanhSachGheTheoPhong trả về để hiển thị sức chứa hiện có.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <returns>Số ghế đã có trong phòng.</returns>
    public static int DemSoGheCuaPhong(int maPhong)
    {
        return LayDanhSachGheTheoPhong(maPhong).Rows.Count;
    }

    /// <summary>
    /// Tạo bổ sung ghế theo số hàng và số ghế mỗi hàng qua sp_YMC_TaoGheTheoLo; chuyển lỗi thành thông báo cho form.
    /// </summary>
    /// <param name="maPhong">Mã phòng chiếu cần tra cứu hoặc thao tác.</param>
    /// <param name="soHang">Số hàng ghế cần tạo.</param>
    /// <param name="soGheMoiHang">Số ghế cần có trên mỗi hàng.</param>
    /// <param name="maLoaiGheMacDinh">Mã loại ghế dùng cho các ghế thêm mới.</param>
    /// <returns>Trạng thái, thông báo, số ghế thêm mới và số ghế cũ được bỏ qua.</returns>
    public static (bool thanhCong, string thongBao, int soGheDaTao, int soGheBoQua) TaoSoDoGhe(int maPhong, int soHang, int soGheMoiHang, int maLoaiGheMacDinh)
    {
        try
        {
            var t = Db.Table(
                "dbo.sp_YMC_TaoGheTheoLo",
                ("@NguoiThucHien", Db.Actor),
                ("@MaPhong", maPhong),
                ("@SoHang", soHang),
                ("@SoGheMoiHang", soGheMoiHang),
                ("@MaLoaiGhe", maLoaiGheMacDinh));
            int n = (int)t.Rows[0][0], s = (int)t.Rows[0][1];

            return (true, $"Đã thêm {n} ghế, giữ nguyên {s} ghế cũ.", n, s);
        }
        catch (Exception e)
        {
            return (false, Db.Error(e), 0, 0);
        }
    }

    /// <summary>
    /// Chuyển yêu cầu đổi loại một ghế sang CapNhatNhieuGhe, giữ nguyên trạng thái ghế.
    /// </summary>
    /// <param name="maGhe">Mã ghế cần cập nhật.</param>
    /// <param name="maLoaiGheMoi">Mã loại ghế mới cần ghi cho ghế đang chọn.</param>
    /// <returns>Trạng thái thành công và thông báo xử lý.</returns>
    public static (bool thanhCong, string thongBao) CapNhatLoaiGhe(int maGhe, int maLoaiGheMoi)
    {
        return CapNhatNhieuGhe(new()
        {
            maGhe
        }, maLoaiGheMoi, null);
    }

    /// <summary>
    /// Chuyển yêu cầu đổi trạng thái một ghế sang CapNhatNhieuGhe, giữ nguyên loại ghế.
    /// </summary>
    /// <param name="maGhe">Mã ghế cần cập nhật.</param>
    /// <param name="trangThaiMoi">Trạng thái mới cần ghi cho đối tượng đang chọn.</param>
    /// <returns>Trạng thái thành công và thông báo xử lý.</returns>
    public static (bool thanhCong, string thongBao) DoiTrangThaiGhe(int maGhe, string trangThaiMoi)
    {
        return CapNhatNhieuGhe(new()
        {
            maGhe
        }, null, trangThaiMoi);
    }

    /// <summary>
    /// Loại mã ghế trùng, đóng gói danh sách thành TVP YMC_DanhSachGhe rồi gọi sp_YMC_CapNhatLoGhe để cập nhật theo lô.
    /// </summary>
    /// <param name="danhSachMaGhe">Các mã ghế cần cập nhật; mã trùng được loại trước khi gửi SQL.</param>
    /// <param name="maLoaiGheMoi">Mã loại ghế mới; null ở thao tác theo lô nếu không đổi loại.</param>
    /// <param name="trangThaiMoi">Trạng thái cần ghi; null ở thao tác theo lô nếu giữ nguyên trạng thái.</param>
    /// <returns>Trạng thái thành công và thông báo; lỗi được chuyển qua Db.Error.</returns>
    public static (bool thanhCong, string thongBao) CapNhatNhieuGhe(List<int> danhSachMaGhe, int? maLoaiGheMoi, string? trangThaiMoi)
    {
        try
        {
            var t = new DataTable();
            t.Columns.Add("MaGhe", typeof(int));

            foreach (int n in danhSachMaGhe.Distinct())
                t.Rows.Add(n);

            Db.Call(
                "dbo.sp_YMC_CapNhatLoGhe",
                ("@NguoiThucHien", Db.Actor),
                ("@Ghe", new Tvp("dbo.YMC_DanhSachGhe", t)),
                ("@MaLoaiGhe", maLoaiGheMoi),
                ("@TrangThai", trangThaiMoi));

            return (true, "Đã cập nhật ghế.");
        }
        catch (Exception e)
        {
            return (false, Db.Error(e));
        }
    }
}
