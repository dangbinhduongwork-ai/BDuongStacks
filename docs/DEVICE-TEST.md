# Kiểm thử trên Android thật

Ghi model và phiên bản Android, không ghi định danh cá nhân. Tách USB và Wi-Fi. Ưu tiên thiết bị 60 Hz đời cũ, 90 Hz, và máy 120 Hz trở lên từ nhiều hãng. Với mỗi máy, thử H.264 mặc định rồi HEVC nếu có. Không dùng tài khoản nhạy cảm để kiểm thử.

| Bước | Cách đánh giá |
| --- | --- |
| Kết nối | Kiểm tra chưa cấp quyền, offline, cấp quyền, rút và cắm lại. Chọn đúng thiết bị khi có hai máy. |
| Điều khiển | Dùng phần mềm vẽ đa điểm, thử WASD + Space + chuột, Alt Tab, thả chuột, xoay máy, toàn màn hình và nhiều mức DPI Windows. Không còn điểm giữ. |
| Khóa chuột | Thử chuột 125 và 1000 Hz, khóa F1, lia chậm rồi nhanh, Alt + Tab khi đang giữ, mở F2 và ngắt kết nối. Kiểm tra con trỏ được tự do, điểm chạm cũ đã nhả. |
| Chế độ | Kiểm tra F4 và Ctrl + Shift + T, nhập văn bản thường, tiếng Việt, Backspace. Thử UHID riêng với ứng dụng hỗ trợ chuột và phím ngoài. Ghi rõ giới hạn từng ROM. |
| Theo ứng dụng | Gắn hai bộ với hai ứng dụng, đổi qua lại, thử đổi thủ công và hủy liên kết. Kiểm tra khi sửa, khi gõ chữ và khi không nhận dạng được gói. |
| Cử chỉ | Dùng ứng dụng kiểm tra chạm để quan sát chuỗi 3 điểm, độ trễ, kéo giữ, nhả sớm, cuộn nhanh, hướng chéo và vùng chết. Kiểm tra kết thúc khi mất focus. |
| Bộ phím | Thêm, xóa, kéo, đổi phím, đổi X/Y, nhập xuất JSON, thử cấu hình CFG của người dùng. Đóng mở lại và đổi máy để kiểm tra cách ly. |
| Video | So Auto, 60, 90, 120 ở cùng cảnh có chuyển động và cùng mức cạnh dài. Tách cảnh tĩnh. Theo dõi bỏ khung, decoder, mức trần và độ đều khi lia nhanh. |
| Đo dài | Chạy 30–60 phút. Xuất CSV trước khi bắt đầu phiên khác. Ghi nhiệt độ, chế độ pin, nguồn điện, từng mốc hạ/nâng. Tách thời gian mở lại luồng ra khỏi số FPS. |
| Độ trễ | Dùng camera ≥240 fps ghi đồng thời nút vật lý và màn hình PC. Báo trung vị và p95 tối thiểu 30 lần. Không coi 1000/FPS là độ trễ phản hồi. |
| Âm thanh | Android 11 mở khóa trước khi chạy. Kiểm tra trễ tiếng, mic game, MKV có tiếng, chụp PNG. Kiểm tra không thu trên phiên bản không hỗ trợ. |
| Dừng | Dừng bình thường, rút cáp, đóng ứng dụng, kiểm tra không để lại tiến trình phiên, không mất quyền điều khiển hay treo phím. |

Khi so đối thủ phải giữ nguyên điện thoại, game, cảnh, cáp, màn hình PC, độ phân giải và codec. Dùng mẫu đo độc lập. Không dùng số FPS một mình để kết luận độ phản hồi.
