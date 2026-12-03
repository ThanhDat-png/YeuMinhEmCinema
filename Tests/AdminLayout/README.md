# Kiểm tra thanh tài khoản Admin

Form mặc định có ClientSize cao 768px, cộng thanh tiêu đề thành 788px trên máy hiện tại;
vùng làm việc màn hình chỉ cao 728px. Thanh đổi mật khẩu, cập nhật quyền và đăng xuất nằm dưới vùng nhìn thấy.
Form1.Presentation.cs giới hạn Bounds theo Screen.WorkingArea ở Load, sau bước scale DPI.
Không thay quyền, mật khẩu, sự kiện nút hoặc dữ liệu SQL.

Chạy từ thư mục gốc: dotnet run --project Tests/AdminLayout -p:BaseOutputPath=bin/LayoutCheck/
Test dùng Form thật, không hiển thị cửa sổ (Opacity=0), đọc quyền SQL của YuAdmin và ymcstaff01.
Đã kiểm tra cửa sổ ban đầu nằm trong vùng làm việc 1360x728; các nút tài khoản nằm trong form,
không bị vùng nội dung đè; nút thêm suất hiện và bật ở kích thước nội dung 1280x690 và 1024x640.
Không bấm lưu đổi mật khẩu, không tạo suất trong test. Chưa kiểm tra nhiều màn hình hoặc DPI khác.

Bản đang mở đã được thu kích thước bằng Windows API, không đóng phiên.
Build đã sửa: dotnet build src/YeuMinhEmCinema.Admin -c Release
Chạy src/YeuMinhEmCinema.Admin/bin/Release/net10.0-windows/YeuMinhEmCinema.Admin.exe.
Nếu dùng Debug trong Visual Studio, đóng phiên Admin Debug cũ rồi build/chạy lại để nhận bản sửa.