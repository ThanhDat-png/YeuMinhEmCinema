using System.Reflection;
using Microsoft.Data.SqlClient;
using YeuMinhEmCinema.Admin;

// Kiểm tra bố cục bằng Form thật ngoài vùng màn hình; chỉ đọc quyền SQL, không đổi tài khoản.
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        var assembly = typeof(Form1).Assembly;
        var sessionType = assembly.GetType("YeuMinhEmCinema.Admin.PhienDangNhap")!;
        var accountType = assembly.GetType("YeuMinhEmCinema.Admin.KetQuaDangNhap")!;
        using var connection = new SqlConnection(Environment.GetEnvironmentVariable("YMC_CONNECTION")
            ?? @"Server=.\SQLEXPRESS;Database=YeuMinhEmCinema;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;");
        connection.Open();
        foreach (var username in new[] { "YuAdmin", "ymcstaff01" })
        {
            using var lookup = new SqlCommand("SELECT MaTaiKhoan FROM dbo.TaiKhoan WHERE TenDangNhap=@Name", connection);
            lookup.Parameters.AddWithValue("@Name", username);
            int id = Convert.ToInt32(lookup.ExecuteScalar());
            using var rights = new SqlCommand("SELECT MaQuyen FROM dbo.v_YMC_QuyenTaiKhoan WHERE MaTaiKhoan=@Id", connection);
            rights.Parameters.AddWithValue("@Id", id);
            var permissions = new List<string>();
            using (var reader = rights.ExecuteReader())
            {
                while (reader.Read())
                {
                    permissions.Add(reader.GetString(0));
                }
            }
            var account = Activator.CreateInstance(accountType, true)!;
            accountType.GetProperty("MaTaiKhoan")!.SetValue(account, id);
            accountType.GetProperty("TenDangNhap")!.SetValue(account, username);
            accountType.GetProperty("DanhSachQuyen")!.SetValue(account, permissions);
            sessionType.GetProperty("TaiKhoan", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, account);
            using var form = new Form1();
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-30000, -30000);
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.Show();
            Application.DoEvents();
            var area = Screen.FromControl(form).WorkingArea;
            if (!area.Contains(form.Bounds))
            {
                Console.WriteLine($"FAIL: cửa sổ vượt vùng làm việc {area}, thực tế {form.Bounds}");
                return 1;
            }
            Console.WriteLine($"PASS: {username}: cửa sổ ban đầu {form.Bounds} nằm trong vùng làm việc {area}");
            foreach (var size in new[] { new Size(1280, 690), new Size(1024, 640) })
            {
                form.WindowState = FormWindowState.Normal;
                form.ClientSize = size;
                form.PerformLayout();
                Application.DoEvents();
                var controls = Descendants(form).ToList();
                foreach (var text in new[] { "Đổi mật khẩu", "Đăng xuất", "Cập nhật quyền" })
                {
                    var button = controls.OfType<Button>().Single(b => b.Text == text);
                    var rectangle = button.RectangleToScreen(button.ClientRectangle);
                    bool visible = button.Visible && button.Enabled && form.RectangleToScreen(form.ClientRectangle).Contains(rectangle);
                    for (Control? parent = button.Parent; parent != null && visible; parent = parent.Parent)
                    {
                        visible = parent.RectangleToScreen(parent.ClientRectangle).Contains(rectangle);
                    }
                    Console.WriteLine($"{username} {size}: {text} Visible={button.Visible}, Bounds={button.Bounds}, ParentBounds={button.Parent?.Bounds}, InView={visible}");
                    if (!visible)
                    {
                        return 1;
                    }
                    var content = controls.First(c => c.Name == "pnlContent");
                    if (content.RectangleToScreen(content.ClientRectangle).IntersectsWith(rectangle))
                    {
                        Console.WriteLine("FAIL: vùng nội dung đè thanh tài khoản.");
                        return 1;
                    }
                }
                // Kiểm tra nút thêm suất trên trang lịch thực tế.
                var open = typeof(Form1).GetMethod("ChuyenManHinh", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var menu = controls.OfType<Button>().First(b => b.Text.Contains("Lịch chiếu"));
                open.Invoke(form, new object[] { "LichChieu", "Lịch chiếu", menu });
                Application.DoEvents();
                var add = Descendants(form).OfType<Button>().Single(b => b.Text == "+ Thêm suất");
                if (!add.Visible || !add.Enabled || !form.RectangleToScreen(form.ClientRectangle).Contains(add.RectangleToScreen(add.ClientRectangle)))
                {
                    Console.WriteLine("FAIL: thêm suất không hiện/không bật.");
                    return 1;
                }
                Console.WriteLine($"PASS: {username} {size}: thanh tài khoản không bị che và thêm suất dùng được.");
            }
            form.Close();
        }
        return 0;
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control control in root.Controls)
        {
            yield return control;
            foreach (var child in Descendants(control))
            {
                yield return child;
            }
        }
    }
}