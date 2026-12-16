# Kiến trúc và lý do lựa chọn

## Bối cảnh

Mục tiêu của chủ dự án là một ứng dụng Windows tiếng Việt có cảm giác điều khiển gần trình giả lập, nhưng dùng Android thật, hỗ trợ nhiều hãng và ưu tiên FPS linh hoạt tới 120. DarkStacks là mốc so sánh tính năng. Không lấy mã hoặc tài nguyên của sản phẩm đó. scrcpy là lõi video native, QtScrcpy cung cấp ví dụ cấu trúc bố cục. Giao diện .NET 10 WPF xử lý thiết lập, lớp điều khiển và chính sách thích nghi. Cách tách này không đưa từng khung video qua managed UI.

## Luồng dữ liệu

1. App/MainWindow.xaml.cs thăm dò ADB khi rảnh mỗi 4 giây và hủy probe cũ khi đổi thiết bị. App/Android.cs chạy công cụ trong engine bằng ArgumentList. Dùng adb -s cho mọi lệnh theo thiết bị. Không tắt ADB server dùng chung.
2. Core/Device.cs đọc API, kích thước wm (ưu tiên Override), tần số lớn nhất nhận diện từ dumpsys display, MemTotal và nhiệt độ pin. Mức báo cáo này chỉ là ước lượng, có thể có nhiều màn hình. Core/Streaming.cs chọn Plan theo Options. Ưu tiên 120 nếu chưa biết Hz, hạ khi Hz thấp, RAM thấp, API cũ, pin nóng hoặc có mức đã học.
3. App/Session.cs chạy scrcpy.exe cho video, âm thanh, ghi hình. --hwdec=auto dùng D3D11VA nếu được. Đọc log Texture, Video decoding và --print-fps. Nếu mở video lỗi trước khi có hình, thử lại H.264 / 1280 / 60 / phần mềm một lần. Bỏ khung ≥10% trong 8 mẫu đủ chuyển động hoặc pin ≥44°C qua 15 mẫu, sau ít nhất 30 giây, có thể hạ cấu hình. Ngưỡng là lựa chọn sản phẩm cần đo lại. Pin được đọc mỗi 10 giây. Không suy diễn quá tải từ FPS thấp. 90 mẫu ổn định với pin dưới 40°C cho phép một lần thử tăng trong phiên. Đổi mức bằng khởi động lại video. Tắt khi ghi hoặc khóa FPS.
4. Kênh điều khiển riêng chạy scrcpy-server 5.1 ở chế độ video=false, audio=false, qua cổng loopback do adb forward tcp:0 cấp. Thiết bị phải được người dùng cấp quyền. Dùng scid riêng, đường dẫn tạm riêng, chờ dummy byte và không đồng bộ clipboard. Kết thúc chỉ xóa forward và jar của phiên này. Không dùng adb shell input theo từng phím.
5. App/Overlay.cs theo dõi vùng client của scrcpy, tạo cửa sổ WPF có owner là HWND trình chiếu. Lớp bắt chuột cần alpha khác 0 giữa các nhãn. Raw Input chỉ khi khóa chuột trong cửa sổ hiện hành. App/Surface.cs dùng chung giữa chỉnh sửa offline và trực tiếp. Core/Mapping.cs lưu vị trí chuẩn hóa, gửi packet 32 byte big endian. Vì kênh control không có video, tọa độ là pixel màn hình Android định hướng theo texture. Nhả toàn bộ điểm chạm khi mất focus, đổi kích thước hoặc kết thúc.
6. Core/Profiles.cs ghi tệp tạm rồi đổi tên. Giữ bản sao khi JSON hỏng. Core/Import.cs chỉ đọc dữ liệu, bỏ qua mục không được hỗ trợ và trùng phím.
7. Tests kiểm thử logic độc lập. Fixture là chương trình mô phỏng lệnh ADB dùng một ảnh H.264 đơn sắc. Integration chạy scrcpy thật với bản sao trong artifacts/harness-*. Không bao giờ đưa Fixture vào thư mục ứng dụng phát hành. scripts/package.ps1 chỉ publish App.

## Ranh giới bảo trì

Khi đổi scrcpy kiểm tra lại server version, handshake, loại packet, byte order, log và kích thước ảnh. Không gộp chỉ số FPS hay độ trễ của các giai đoạn khác nhau. Chưa đo độ trễ bấm đến phản hồi trên máy thật. Không lưu log phím hay tải ảnh lên mạng. Giữ tính năng core chạy offline.

## Giao diện 0.2.0

- Glass.cs chọn DWM Acrylic trên Windows 11, blur hệ thống khi khả dụng trên Windows 10, nền tối dự phòng. Không bật blur trên video. MainWindow chứa giao diện tab và mức trong suốt. Surface không dùng nền alpha 0 cho hit test.
- ToolsPanel.cs là bảng thả chung, có Attach và Detach. LivePanel.cs mở cửa sổ WPF có owner là Overlay. Khi đóng phiên, đóng cả bảng và nhả chạm. Ctrl + Shift + Q thay prefs.Selected, gọi Load và xóa lịch sử của bộ cũ.
- Surface.cs xử lý chọn, kéo, gán, lưu mốc, hoàn nguyên và 60 bước undo. Markers.cs vẽ trực tiếp trên DrawingContext. Preview chỉ vẽ chỉ thị tiếp điểm, tuyệt đối không gọi transport.
- Core/Gestures.cs nhận thời gian từ DispatcherTimer ưu tiên input. Chạm lặp 2–20 lần, khoảng 40–1500 ms. Release xóa cả cử chỉ chờ. Không dùng timer ở nền khi cửa sổ mất focus. D-pad nhận 4 phím theo thứ tự lên, trái, xuống, phải. Tọa độ và khoảng cách chuẩn hóa theo tỉ lệ ảnh.
