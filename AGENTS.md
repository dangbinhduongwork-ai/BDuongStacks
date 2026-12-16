# BDuongStacks – hướng dẫn tiếp quản

Đọc README.md, docs/ARCHITECTURE.md và docs/STATUS.md trước khi sửa. Giao tiếp tiếng Việt. Đây là ứng dụng Windows x64 chiếu và điều khiển Android thật qua scrcpy. Game chạy trên điện thoại. Mục tiêu 120 FPS nếu thiết bị duy trì được, ưu tiên phản hồi nhanh và độ ổn định. Không hứa hỗ trợ mọi máy hay đánh đồng trần FPS với FPS thực.

## Quy tắc
- Giữ lõi policy, cấu hình và giao thức trong Core, độc lập WPF. Dùng .NET 10 SDK và PowerShell 7. Kiểm tra git status trước khi sửa. Không ghi đè thay đổi của người dùng.
- Lệnh build, test, đóng gói và release trong README. Chạy test và smoke test trước khi đẩy. Chia commit theo từng thay đổi nhỏ có ý nghĩa. Nhánh main, remote dangbinhduongwork-ai/BDuongStacks. Chỉ phát hành tag mới đã kiểm tra khi được yêu cầu. Không di chuyển tag đã phát hành.
- Không thêm token, serial, ảnh màn hình cá nhân, bản ghi, file cache hay công cụ nhị phân vào Git. Không ghi phím toàn hệ thống. Chỉ gửi thao tác người dùng trong cửa sổ đang có focus. Luôn nhả mọi điểm chạm khi mất focus hoặc ngắt phiên.
- Không root, không sửa game, không tự cấp quyền USB, không né cơ chế bảo vệ của game. Không kill-server ADB dùng chung, không ghi đè cấu hình hệ thống. Mọi lệnh theo thiết bị phải chỉ rõ serial.
- Khi nâng scrcpy phải kiểm tra hash, giao thức control, flags CLI, log FPS và test trên Android. Mọi công bố hiệu năng cần ghi model, thời lượng, chiều ảnh, codec và số đo. Không lấy mô phỏng thay cho thiết bị thật.
- Cập nhật docs/STATUS.md với tính năng đã xong, lệnh đã chạy, lỗi còn lại và bước tiếp theo. Tài liệu luôn phân biệt hiện trạng với roadmap.
