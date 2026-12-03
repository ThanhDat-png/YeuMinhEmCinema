# YeuMinhEm Cinema

Đồ án quản lý rạp chiếu phim bằng **C#**, gồm ứng dụng quản trị **Windows Forms** và Web khách hàng **ASP.NET Core MVC**, dùng chung **SQL Server** qua **ADO.NET**.

Tài liệu mô tả source hiện tại, cập nhật ngày **03/12/2026**. Dữ liệu trên máy phát triển không tự đi kèm khi clone repository.

## Công nghệ và yêu cầu

| Thành phần | Công nghệ |
|---|---|
| Admin | WinForms, .NET 10 Windows |
| Web | ASP.NET Core MVC .NET 10, Razor, HTML/CSS/JavaScript |
| Database | SQL Server 2017 trở lên, compatibility level tối thiểu 140 |
| Truy cập dữ liệu | ADO.NET, Microsoft.Data.SqlClient 7.1.1; không dùng Entity Framework |
| Mật khẩu | ASP.NET Core PasswordHasher, có salt riêng |
| Xác thực Web | Cookie Authentication, kiểm tra lại phiên/quyền từ SQL |
| Vé QR | QRCoder 1.6.0; payload là GUID mã vé dùng chung với WinForms |

Cần Windows để chạy Admin, .NET 10 SDK, SQL Server/SQL Server Express và SSMS để cài SQL. Có thể dùng Visual Studio hỗ trợ .NET 10 hoặc chạy bằng CLI. Node.js cần cho các bài kiểm tra JavaScript, không bắt buộc để chạy Web.

## Chức năng hiện có

### Admin

- Đăng nhập, kiểm tra quyền, đổi mật khẩu, đăng xuất và khóa tạm sau nhiều lần nhập sai.
- Quản lý phim, trạng thái và thể loại phim.
- Quản lý rạp, phòng chiếu, loại ghế, sơ đồ ghế và cập nhật ghế theo lô.
- Thêm/sửa lịch chiếu; ngừng bán, mở bán lại, hủy suất; xem lịch phòng, sao chép lịch và xuất CSV.
- Quản lý bảng giá theo loại ghế/định dạng/ngày hiệu lực; sản phẩm bắp nước và combo.
- Bán vé tại quầy, giữ ghế, ghi nhận thu tiền, in phiếu và xuất vé QR.
- Tra cứu đơn, chi tiết vé/bắp nước, hủy đơn chưa thanh toán và ghi nhận hoàn tiền theo nghiệp vụ.
- Tra cứu/kiểm vé, xác nhận vào rạp, ngăn dùng vé hai lần.
- Quản lý khách hàng; hồ sơ nhân viên, phân công rạp, vai trò và quyền.
- Tổng quan, báo cáo thu/hoàn, phim, suất chiếu, bắp nước và xuất CSV.

Giao diện Admin hiện dùng tông xanh đậm. Cửa sổ được giới hạn theo vùng làm việc màn hình để tránh thanh tài khoản bị khuất dưới taskbar.

### Web khách hàng

- Trang chủ, phim đang/sắp chiếu, tìm kiếm, lọc trạng thái và phân trang.
- Slide phim nổi bật chuyển thủ công bằng nút, chỉ báo và vuốt; không có timer tự chuyển phim.
- Chi tiết phim, poster thay thế khi thiếu ảnh, trailer hợp lệ, lịch theo phim/rạp/ngày và danh sách cụm rạp.
- Đăng ký khách hàng, đăng nhập/đăng xuất, cập nhật hồ sơ, đổi mật khẩu và ảnh đại diện.
- Chọn suất, ghế, bắp nước/combo; giữ ghế bằng SQL và xem tổng đơn do server tính.
- Thanh toán mô phỏng trong Development, vé QR, lịch sử đơn, hủy đơn chưa thanh toán và in/lưu PDF qua trình duyệt.
- Kiểm tra quyền sở hữu đơn/vé ở server; chống CSRF cho thao tác thay đổi dữ liệu.

Layout Web hiện tải lần lượt `site.css`, `cosmic-theme.css`, `cinema-blue.css`; lớp Cinema Blue ghi đè phong cách nền. Không nên chỉ sửa màu trong `site.css` rồi kết luận giao diện cuối đã thay đổi.

## Vai trò và phạm vi

| Vai trò | Phạm vi chính |
|---|---|
| `ADMIN` | Quản trị toàn hệ thống, nhân sự, tài khoản và phân quyền |
| `QUAN_LY` | Vận hành rạp được phân công: lịch, vé, đơn, hoàn tiền, báo cáo theo quyền hiện có |
| `BAN_VE` | Bán vé và các chức năng được cấp trong phạm vi rạp |
| `SOAT_VE` | Kiểm vé tại rạp được giao |
| `KHACH_HANG` | Web khách hàng, đặt vé và xem đơn của mình |

Quyền cụ thể được lưu trong SQL và có thể được Admin điều chỉnh. Dùng cùng ứng dụng Admin không đồng nghĩa mọi tài khoản đều có quyền ADMIN. SQL kiểm tra quyền và phạm vi rạp, không chỉ dựa vào việc nút có bật hay không.

Khách và nhân viên dùng chung bảng `TaiKhoan`, nhưng có hồ sơ riêng. SQL 31 lọc màn hình nhân sự theo hồ sơ nhân viên hoặc vai trò vận hành/quản trị, không hiển thị tài khoản chỉ là khách hàng.

## Cấu trúc repository

```text
YeuMinhEmCinema.slnx
src/
  YeuMinhEmCinema.Admin/
    Forms/             # Cửa sổ và hộp thoại
    UserControls/      # Các màn hình quản lý
    DataAccess/        # ADO.NET và lời gọi SQL
    Infrastructure/    # Cấu hình, kết nối, quyền
    Helpers/           # Mật khẩu, QR, CSV, in phiếu
    UI/                # Thành phần giao diện dùng chung
  YeuMinhEmCinema.Web/
    Controllers/
    Models/
    ViewModels/
    Data/
    Services/
    Views/
    wwwroot/
Database/
  Scripts/             # Cấu trúc và procedure, hiện đến SQL 31
  Seed/                # Dữ liệu mẫu tùy chọn
  Tests/               # Kiểm thử SQL
Design/                # Thiết kế/prototype, không thay backend thật
Docs/                  # Tài liệu theo chức năng
Tests/                 # Smoke test và integration test
```

## Cài đặt SQL

Đọc [hướng dẫn Database](Database/README.md) trước khi thực hiện.

**Database mới:**

1. Trong SSMS, mở [CAI-DAT-TAT-CA.sql](Database/CAI-DAT-TAT-CA.sql), kiểm tra tên database đích rồi chạy toàn bộ file.
2. Kiểm tra toàn bộ Messages, kể cả phần nâng cấp nối thêm ở cuối. Bộ cài hiện có SQL 31 ở cuối; các phần cài không nằm trong một transaction chung duy nhất.
3. Web mô phỏng cần chạy riêng [24_Web_MoPhongThanhToan.sql](Database/Scripts/24_Web_MoPhongThanhToan.sql); không giả định SQL 24 đã có trong bộ cài tổng.
4. Chạy [KIEM-TRA-CAI-DAT.sql](Database/KIEM-TRA-CAI-DAT.sql) trên đúng database. Kiểm tra tồn tại đối tượng không thay thế kiểm thử hành vi.
5. Chỉ chạy các seed khi chủ động muốn dữ liệu minh họa; không chạy lại seed trên database đang sử dụng.

**Database đã có:** xác định phiên bản SQL và sao lưu trước khi nâng cấp, chỉ áp dụng phần còn thiếu theo hướng dẫn Database. Nếu đã có 00–30, bản sửa danh sách nhân sự là [31_Admin_LocTaiKhoanNhanSu.sql](Database/Scripts/31_Admin_LocTaiKhoanNhanSu.sql); chạy riêng rồi bấm **Tải lại** trên Admin.

Một số script riêng có thể đang trỏ `_Test`. Luôn kiểm tra dòng `USE` trước khi chạy; không chạy hàng loạt toàn bộ thư mục Scripts theo tên. Không có mật khẩu Admin mặc định công khai; database mới khởi tạo Admin đầu tiên qua ứng dụng khi chưa có Admin.

## Cấu hình kết nối

Từ PowerShell tại thư mục gốc, có thể dùng chung biến môi trường cho cả Admin và Web:

```powershell
$env:YMC_CONNECTION = 'Server=.\SQLEXPRESS;Database=YeuMinhEmCinema;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5'
```

Đổi `Server` theo máy của bạn. Đây là Windows Authentication, không cần ghi mật khẩu SQL vào code. Biến `$env:` chỉ có hiệu lực trong phiên terminal và tiến trình con; Visual Studio mở từ nơi khác không tự nhận biến của terminal này.

Web còn hỗ trợ file `src/YeuMinhEmCinema.Web/appsettings.Local.json` (đã được gitignore):

```json
{
  "ConnectionStrings": {
    "Cinema": "Server=.\\SQLEXPRESS;Database=YeuMinhEmCinema;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5"
  }
}
```

Web ưu tiên khóa `ConnectionStrings: Cinema` trước `YMC_CONNECTION`. Biến `ConnectionStrings__Cinema` và tham số dòng lệnh có thể ghi đè cấu hình file. Admin dùng `YMC_CONNECTION`; nếu thiếu sẽ dùng SQL Express cục bộ theo `CauHinh.cs`.

Không đưa mật khẩu, cookie, connection string chứa bí mật hoặc bản xuất dữ liệu tài khoản lên Git. `TrustServerCertificate=True` phù hợp môi trường phát triển có chứng chỉ tự ký; môi trường thật cần cấu hình chứng chỉ tin cậy.

## Build và chạy

Từ thư mục chứa solution:

```powershell
dotnet restore YeuMinhEmCinema.slnx
dotnet build YeuMinhEmCinema.slnx
dotnet run --project src/YeuMinhEmCinema.Admin
```

Mở terminal thứ hai để chạy Web:

```powershell
dotnet run --project src/YeuMinhEmCinema.Web
```

- Chạy Web theo launch profile mặc định: **http://localhost:5186**.
- Chạy `CHAY-WEB.cmd`: **http://localhost:5190**.
- `CHAY-ADMIN.cmd` chạy Admin bằng `dotnet run`.
- Trong Visual Studio: mở `YeuMinhEmCinema.slnx`, chọn đúng Startup Project hoặc cấu hình chạy cả hai project.
- Nếu build báo EXE/DLL đang được sử dụng, đóng đúng phiên ứng dụng cũ rồi build lại. Để kiểm tra riêng mà không ghi đè bản đang chạy, có thể dùng `-p:BaseOutputPath=bin/Review/`.

Mỗi máy cần database, cấu hình kết nối và tài nguyên ảnh phù hợp. `Database/Seed/YeuMinhEmCinema_FullDatabase.sql` hiện là file rỗng, **không phải bản sao lưu có thể phục hồi**.

## Quy tắc đặt vé và thanh toán

- Một đơn thuộc một suất, 1–8 ghế, tối đa 20 dòng bắp nước, mỗi dòng 1–99 sản phẩm.
- Giá vé theo ngày chiếu, loại ngày, loại ghế, định dạng và khoảng hiệu lực. SQL tính lại giá, không tin tổng do trình duyệt gửi.
- Giữ ghế tối đa 10 phút và không vượt giờ bắt đầu suất. Hết hạn do server quyết định.
- Mã yêu cầu chống tạo đơn lặp; SQL khóa giao dịch và ràng buộc ghế để ngăn đặt trùng.
- Giờ suất chiếu là giờ Việt Nam; giao dịch và hạn giữ ghế lưu UTC.
- Không sửa/hủy trực tiếp suất đã bắt đầu; suất có đơn thanh toán hoặc đang giữ ghế còn hạn cũng được bảo vệ.
- Hoàn tiền theo nghiệp vụ hiện có: hoàn toàn bộ trước giờ chiếu khi chưa sử dụng vé; SQL chỉ ghi nhận, không tự chuyển tiền ngân hàng.

**Mô phỏng không phải thanh toán thật.** Backend chỉ cho phép khi môi trường là `Development` và `ThanhToan:ChoPhepMoPhong=true`. Cờ này hiện bật trong `appsettings.Development.json`; Production vẫn từ chối dù cấu hình true.

Giao dịch mô phỏng dùng mã `MOPHONG-WEB-...`, phát hành vé và được tính vào báo cáo nếu tạo trên database đang dùng. Phân biệt ngày thu tiền với ngày chiếu khi xem báo cáo. Để tích hợp cổng thật cần xác thực callback/chữ ký, mã giao dịch, số tiền, chống gửi lại và xử lý tiền đến sau hạn ở backend; không cho khách tự xác nhận đã chuyển khoản.

## Kiểm thử và mức xác nhận

Các kiểm tra đã chạy trong quá trình phát triển:

- Build Admin Release: 0 lỗi, 0 cảnh báo ở lần sửa bố cục gần nhất.
- Form thật cho `YuAdmin` và `ymcstaff01`: thanh tài khoản và nút thêm suất hiện trong vùng cửa sổ; kiểm tra vùng làm việc 1360×728 và hai kích thước nội dung.
- Web smoke: đầu vào sai, phân trang vượt phạm vi, bộ lọc, ảnh thay thế và xử lý lỗi kết nối.
- Luồng khách trên `_Test`: đăng ký, đăng nhập đúng/sai, khóa sau năm lần sai, cập nhật hồ sơ, đổi mật khẩu, đăng xuất, CSRF, chặn ReturnUrl ngoài và quyền sở hữu đơn/vé.
- SQL `_Test`: hai khách tranh ghế, gửi lại giữ ghế/thanh toán, hủy giữ, hết hạn, giá vé/combo, phát vé và tra GUID bằng thủ tục kiểm vé WinForms.
- Chrome headless: luồng đặt vé tới QR và lịch sử ở 1366/390/320px; kiểm tra slide thủ công không tự đổi sau thời gian chờ.

Đây là kết quả các đợt đã chạy, không phải tuyên bố mọi thay đổi hiện tại đều đã được kiểm thử lại. Lần cập nhật README này chỉ đối chiếu tài liệu với source và đường dẫn, không chạy lại toàn bộ bộ kiểm thử.

Một số lệnh kiểm tra nhẹ:

```powershell
dotnet run --project Tests/AdminSmoke
dotnet run --project Tests/WebSmoke
node --check src/YeuMinhEmCinema.Web/wwwroot/js/site.js
node Tests/WebSmoke/poster.mjs
dotnet run --project Tests/AdminLayout -p:BaseOutputPath=bin/LayoutCheck/
```

Kiểm thử ghi dữ liệu chỉ dùng database có hậu tố `_Test`, cài đủ schema và SQL 24 trước khi chạy:

```powershell
$env:YMC_TEST_CONNECTION = 'Server=.\SQLEXPRESS;Database=YeuMinhEmCinema_Test;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5'
dotnet build Tests/WebCustomerIntegration -p:BaseOutputPath=bin/Review/
dotnet run --project Tests/WebCustomerIntegration --no-build -p:BaseOutputPath=bin/Review/
```

Bài thử này tạo fixture, chạy server cục bộ và dọn fixture của chính nó; không trỏ vào database chính. `Tests/AdminLayout` cần SQL và tài khoản kiểm tra tương ứng. Kịch bản trình duyệt cần môi trường Chrome thử nghiệm riêng; không chạy tùy tiện trên profile cá nhân.

Chưa xác nhận quét QR bằng camera/WinForms UI xuyên suốt, cảm ứng trên thiết bị thật, mọi trình duyệt, nhiều màn hình/DPI hay cổng thanh toán ngân hàng thật. Không coi build thành công là bằng chứng cho các kiểm tra này.

## Lưu ý khi sử dụng

- Lịch sử có đơn/vé không xóa vật lý để làm sạch danh sách. Ở màn hình lịch, tích **Lọc khoảng ngày** rồi bấm **Lọc** để chỉ xem khoảng cần dùng; bỏ tích nghĩa là xem cả lịch sử.
- Ghế chưa có giá duy nhất hợp lệ không bán được. Tạo lịch không tự bổ sung bảng giá cho phòng, VIP, Sweetbox hoặc định dạng mới.
- Poster lưu đường dẫn ổ đĩa Windows không dùng trực tiếp trên Web; dùng URL HTTP(S) hoặc đường dẫn tài nguyên Web phù hợp, thiếu ảnh dùng poster thay thế.
- Ảnh đại diện lưu cục bộ trong `App_Data`, không tự đi cùng Git. Bản prototype trong `Design/` không thay thế ứng dụng kết nối SQL.
- Chưa có luồng email/OTP khôi phục mật khẩu hay quản lý tồn kho đầy đủ. Không mặc định coi những phần này đã triển khai.

## Git và dữ liệu

Git theo dõi source và script, không tự đồng bộ database đang chạy. Các tài khoản, lịch, vé và đơn được tạo trên máy cần quy trình sao lưu/chuyển dữ liệu riêng. Không đưa mật khẩu tài khoản dùng thực tế vào README.

Để cập nhật cả sửa đổi lẫn việc xóa file đã được Git theo dõi, dùng `git add -u` hoặc chỉ định đúng đường dẫn, kiểm tra `git diff --cached` rồi commit/push. Không cần xóa thư mục database hay bản sao lưu trên ổ đĩa để ghi nhận việc xóa tài liệu trên GitHub. Kiểm tra nội dung XML/CSV/SQL xuất dữ liệu trước khi quyết định đưa lên repository.