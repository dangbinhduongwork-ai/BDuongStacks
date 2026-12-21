# GPU Super Sharp

## Chơi trên PC

1. Mở **Hình và tiếng**, bật **GPU Super Sharp**, thử mức **Nhẹ 20%**. Khi bật, ứng dụng chọn cửa sổ tích hợp và giải mã GPU. Dùng bộ phím BDuongStacks và tắt ghi MKV. Những lựa chọn này có hiệu lực từ phiên tiếp theo.
2. Bắt đầu chiếu. Đưa chuột lên biểu tượng tia sáng để xem trạng thái thực tế. Bấm để so hình gốc và hình xử lý trong cùng phiên. Chỉ thay đổi video, không phải nối lại điện thoại. Khi đang khóa chuột, nhả khóa trước khi thao tác trên thanh công cụ.
3. Nếu chữ hoặc viền vật thể xuất hiện quầng sáng, giảm độ nét. Độ nét 1–100% thay đổi cường độ hiệu ứng. Muốn giảm tải, tắt bằng tia sáng. Muốn dùng trình phát gốc ở phiên sau, bỏ chọn GPU Super Sharp trong Hình và tiếng. Không cần cài thêm bộ lọc.
4. Giữ **Tự tạm tắt làm nét** nếu ưu tiên FPS. Nếu bảo vệ kích hoạt, nút tia sáng cho phép thử lại. Phiên mới vẫn dùng lựa chọn đã lưu. Trên PC yếu nên bắt đầu với tính năng tắt.

## Khả năng tương thích

Áp dụng trên PC Windows x64 khi cửa sổ tích hợp sử dụng Direct3D 11 hỗ trợ compute shader 5.0, texture NV12 và dải màu SDR BT.601 hoặc BT.709 hỗ trợ. Cần kiểm tra trạng thái thực tế trên từng GPU và driver. Với video không tương thích, phần mềm có thể dùng hình gốc. Xoay bằng bộ lọc hiển thị riêng của scrcpy có đường vẽ khác. Không ép đổi codec của điện thoại, không tăng bitrate hay thêm đệm để làm nét.

Shader dùng NVIDIA Image Scaling. Khi cả hai chiều hiển thị từ 1 đến 2 lần ảnh nguồn và tổng không quá 8.294.400 điểm ảnh, có thể phóng và làm nét trong cùng lượt tính toán. Cỡ khác làm nét ảnh nguồn rồi để trình phát co giãn. Không phục hồi được mọi chi tiết đã mất qua nén. Ảnh bị nén mạnh có thể lộ nhiễu rõ hơn.

## Đo thủ công

**Theo dõi → Thử độ nét** chạy ba lượt 15 giây, hình gốc → làm nét → hình gốc. Dùng cùng trình phát, yêu cầu giải mã GPU, giữ nguyên codec, bitrate, trần FPS và đệm. Bài thử không gửi thao tác, không ghi video hay lưu cấu hình mới. Cho điện thoại chạy cùng cảnh chuyển động lặp lại, giữ nguyên ứng dụng và cửa sổ. Nút Dừng đo hủy bài thử. Nếu thiết bị quá nóng, để nguội rồi thử lại.

- FPS trung bình và p10 theo giây lấy từ scrcpy. p10 thấp hoặc nhiều khung bị bỏ khi bật là dấu hiệu cần xem lại mức tải. Máy có màn hình 60 Hz hoặc game chỉ chạy 60 FPS vẫn bị giới hạn tương ứng.
- Khứ hồi ADB p95 phản ánh đường điều khiển thử. P95 GPU đo riêng thời gian tính toán của shader. Nhịp cửa sổ Windows có thể lặp khung. Không lấy một trong ba giá trị làm độ trễ từ tay đến hình.
- Khi hai lượt gốc không ổn định, cỡ đích thay đổi, khác decoder hoặc khứ hồi dao động quá nhiều, thử lại. Không tự áp dụng gợi ý vào cấu hình.
- Kiểm tra phản hồi riêng trong phiên chơi với Ctrl + Shift + L và một nút đổi màu an toàn. So tắt/bật nhiều lần với cùng độ phân giải, codec, mức pin, nhiệt độ, chế độ điều khiển và mạng. Xác minh đi chéo, giữ phải bắn, trái ngắm, lia, đảo hướng và nhả phím khi rời cửa sổ. Không dùng ảnh tĩnh để suy ra FPS khi lia.

## Bảo vệ trong phiên chơi

GPU được lấy mẫu tối đa một lần mỗi 8 lượt vẽ khi bật lọc. Nếu timestamp hợp lệ, ngưỡng tạm tắt là 20% thời gian một khung theo trần đã chọn hoặc 10% khi có khung bỏ gần đây. Cần ít nhất 5 mẫu mới vượt ngưỡng kéo dài tối thiểu 1,5 giây. Khoảng trống trên 0,8 giây hoặc mẫu dưới ngưỡng cắt chuỗi. Mạng dao động riêng lẻ không đủ kích hoạt. Không buộc GPU chờ để lấy kết quả. Nếu thiếu timestamp, có thể tắt bằng tay. Bài thử ba lượt chủ động giữ cố định trạng thái từng lượt.

## Kiểm thử trên máy phát triển

Sau scripts/setup.ps1, chạy `pwsh -File scripts/test-sharp.ps1 -Benchmark`. Dùng cửa sổ ẩn và NV12 tổng hợp BT.709, mức nét 20%, đầu ra 1920×1080. Hai ca 1920×1080 và 1280×720, mỗi ca 60 lần làm nóng rồi 1.200 lượt tính ở nhịp mục tiêu 120 Hz. Ghi thời lượng thật, số mẫu, p50, p95 và p99. Không có codec, luồng Android hay mạng trong phép thử này. Kết quả chỉ áp dụng cho GPU và điều kiện đang thử. Kiểm tra riêng bằng scripts/check.ps1 và thử lại với Android trước khi công bố hiệu năng chơi game.
