# BDuongStacks

Ứng dụng Windows x64 chiếu Android thật và chuyển chuột, bàn phím thành thao tác chạm qua scrcpy 5.1. Game chạy trên điện thoại. Không yêu cầu root, tài khoản hay cài APK cố định.

**[Tải bản thử nghiệm cho Windows](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases)** · [Kiến trúc](docs/ARCHITECTURE.md) · [Tình trạng kiểm thử](docs/STATUS.md) · [Thành phần mã nguồn mở](THIRD-PARTY.md)

![Kết nối Android](docs/images/connect.png)

## Bắt đầu

1. Chạy bản Setup cho người dùng hiện tại hoặc giải nén toàn bộ ZIP rồi mở BDuongStacks.exe. Để nguyên thư mục engine. Bản tự chạy đã gồm .NET Desktop và scrcpy. Bản Preview chưa ký số, có thể kiểm tra SHA-256 trên trang phát hành.
2. Trên Android, mở Thông tin điện thoại, chạm Số bản dựng 7 lần. Bật **Gỡ lỗi USB** trong Tùy chọn nhà phát triển. Dùng cáp truyền dữ liệu, mở khóa và chỉ cho phép máy tính tin cậy. Một số máy Xiaomi cần thêm Gỡ lỗi USB (Cài đặt bảo mật) và khởi động lại.
3. Chọn điện thoại ở trang **Kết nối**. Nếu đã ghép đôi ADB qua Wi-Fi, mở Wi-Fi ADB và nhập IP riêng cùng cổng gỡ lỗi đang hiển thị trên máy. Bản này chưa ghép đôi bằng mã. Ưu tiên USB khi chơi.
4. Trong **Hình và tiếng**, dùng Auto để ưu tiên 120 FPS. Chọn 120 thủ công để giữ trần này, không tự hạ theo tải. Để H.264 và giải mã GPU mặc định cho lần thử đầu.
5. Bấm **Bắt đầu chiếu**. Chuyển về trang **Theo dõi** để xem FPS, khung bỏ, độ phân giải, giải mã, nhiệt độ pin và lưu ảnh. Dùng **Xuất CSV** để lưu tối đa 21.600 mẫu gần nhất của phiên trước khi bắt đầu phiên kế tiếp. Tệp có thời gian UTC, FPS hiển thị, khung bỏ, trần FPS, kích thước ảnh, bitrate yêu cầu, codec và nhiệt độ pin. Khi ghi hình, video MKV nằm trong Videos/BDuongStacks. Dừng phiên trước khi đổi cấu hình.

## Bộ phím

![Trình sửa bộ phím](docs/images/editor.png)

- Mặc định chuột trái chạm hoặc kéo trực tiếp. Nhấn F1 để điều khiển góc nhìn bằng chuột và dùng các nút được gán. WASD điều khiển cần ảo. Kéo điểm điều khiển trùng vị trí nút cảm ứng trong game trước khi chơi.
- F2 mở hoặc đóng chỉnh sửa ngay trên hình. Bấm vào chỗ trống rồi nhấn phím. Chọn điểm để đổi phím, kéo để di chuyển, chuột phải hoặc Delete để xóa. Trong chế độ sửa, F5/F6/F7 gán chuột trái/phải/giữa.
- F3 ẩn nhãn và HUD, F11 toàn màn hình. Esc lần lượt thoát chỉnh sửa, thả chuột, thoát toàn màn hình hoặc gửi Quay lại. Nếu Android chặn điều khiển, tắt tùy chọn bộ phím để dùng scrcpy gốc. Xem [phím tắt scrcpy](https://github.com/Genymobile/scrcpy/blob/v5.1/doc/shortcuts.md).
- Có thể thử phím khi chưa cắm máy. Thiết bị mới kế thừa mẫu offline lần đầu. Cấu hình lưu trong %LOCALAPPDATA%/BDuongStacks/profiles theo mã băm của định danh ADB. USB và Wi-Fi có thể tạo hai hồ sơ khác nhau.
- Xuất JSON BDuongStacks để sao lưu. Nhập được một phần QtScrcpy JSON và BlueStacks CFG dạng JSON. Chỉ chuyển các nút chạm, WASD và vùng nhìn tương thích của bố cục được chọn. Kiểm tra lại độ nhạy và vị trí sau khi nhập. Không chạy script.
- Tôn trọng điều khoản của game. Không có cam kết về phân phòng hay trạng thái tài khoản.

## Hiệu năng và giới hạn

Auto dùng thông tin màn hình, RAM, Android và nhiệt độ pin. Trần 120 FPS phụ thuộc game, giới hạn chụp, bộ mã hóa điện thoại, đường truyền, GPU và màn hình PC. Số FPS trên HUD là khung hình scrcpy dựng được. Cảnh tĩnh có thể về 0. Giới hạn cạnh dài 1920 px có thể cho ảnh 1920 × 864 trên máy 20:9. Âm thanh cần Android 11 trở lên và ứng dụng cho phép thu tiếng.

Khi nhiệt độ pin cao hoặc bỏ khung kéo dài, Auto có thể đóng và mở lại cửa sổ video ở mức thấp hơn. Sau một khoảng ổn định có thể thử nâng một lần. Khi ghi MKV, Auto giữ cấu hình đầu phiên. Dùng **Đánh giá lại thiết bị** để xóa mức đã học. Nếu hình đen, thử H.264, 1280 px, 60 FPS và tắt giải mã GPU. Một số ứng dụng chặn chụp màn hình. Không tìm cách vượt giới hạn của ứng dụng.

## Phát triển và bàn giao

Máy build cần Windows x64, .NET 10 SDK và PowerShell 7. Chạy tại gốc repo.

~~~powershell
pwsh -File scripts/setup.ps1
dotnet run --project App
pwsh -File scripts/check.ps1
pwsh -File scripts/package.ps1
~~~

Setup tải scrcpy theo SHA-256 cố định vào .cache. Check chạy test lõi, render 5 trang WPF, kiểm tra cấu hình và chạy luồng H.264 tổng hợp qua scrcpy trong thư mục test cô lập. Có cửa sổ video kiểm thử ngắn. Không cần điện thoại cho bài kiểm tra này.

Package cần Inno Setup 6, có thể truyền -Iscc với đường dẫn ISCC.exe. Bản đóng gói nằm trong artifacts, xem artifacts/current-package.txt. Đọc [quy tắc bàn giao](AGENTS.md) và [quy trình phát hành](docs/RELEASE.md) trước khi sửa hoặc tạo tag. Chỉ dùng bản đã kiểm thử để phát hành.
