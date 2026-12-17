# Kết nối Android bằng USB

Mở **Kết nối → Chẩn đoán kết nối**. Các ô cho biết Windows nhìn thấy giao diện USB nào, ADB có nhận thiết bị và ứng dụng đã đọc được Android chưa. Ảnh dưới dùng dữ liệu mô phỏng một điện thoại chỉ hiện ở chế độ truyền tệp.

![Chẩn đoán kết nối ở kích thước cửa sổ nhỏ](images/usb-help.png)

## Lần đầu cắm điện thoại

1. Mở khóa điện thoại, dùng cáp dữ liệu nối trực tiếp vào PC. Chọn hãng trong bảng nếu ứng dụng chưa gợi ý đúng.
2. Vào Tùy chọn nhà phát triển, bật Gỡ lỗi USB. Nếu chưa thấy mục này, làm theo chỉ dẫn của hãng trong bảng. Tên mục thay đổi theo phiên bản Android. Xem [hướng dẫn Android](https://developer.android.com/studio/debug/dev-options) hoặc [hướng dẫn Xiaomi](https://www.mi.com/global/support/faq/details/KA-168765/).
3. Chỉ xác nhận yêu cầu gỡ lỗi khi bạn tin cậy máy tính. Hộp thoại cho phép truyền tệp là quyền riêng. [Android giải thích cách cấp quyền ADB](https://developer.android.com/tools/adb#Enabling).
4. Đợi trạng thái Sẵn sàng rồi chọn **Bắt đầu chiếu**. Nếu đã bật tự đo, đợi đo xong hoặc bấm Dừng đo. Khi có nhiều thiết bị, chọn đúng điện thoại trong danh sách.

## Nếu máy chưa sẵn sàng

| Trạng thái | Việc nên làm |
|---|---|
| Chưa thấy USB | Thử cổng khác, đổi cáp dữ liệu, chọn Truyền tệp nếu máy hỏi. |
| Truyền tệp | Mở khóa, bật Gỡ lỗi USB và rút cáp cắm lại. MTP có thể là một thiết bị khác. |
| Giao diện ADB có mã 28 | Chọn **Driver chính hãng** và tìm đúng hãng. Xem [mã 28 của Windows](https://learn.microsoft.com/windows-hardware/drivers/install/cm-prob-failed-install) và [danh sách driver](https://developer.android.com/studio/run/oem-usb). |
| Mã 22 | Kiểm tra xem giao diện ADB của điện thoại có bị tắt trong Trình quản lý thiết bị không. |
| Chờ cấp quyền | Chọn Cho phép trên điện thoại. Nếu không thấy thông báo, thử tắt và bật lại Gỡ lỗi USB khi màn hình mở. |
| Ngoại tuyến | Đợi một lượt quét nữa hoặc bấm **Thử kết nối lại**. Nếu nhiều thiết bị cùng cắm, rút các máy khác trước khi thử. |
| Đang thử lại | Chờ Android khởi động xong. Có thể bấm **Tìm thiết bị** để đọc lại ngay. |
| Thiếu tệp kết nối | Chạy lại bộ cài cùng phiên bản để sửa hoặc giải nén toàn bộ ZIP vào thư mục mới. |

Nếu cần hỗ trợ, chọn **Lưu báo cáo** và xem lại tệp TXT trước khi chia sẻ. Chỉ tệp này được thiết kế để loại bỏ thông tin định danh. Nhật ký khác và ảnh chụp màn hình có thể chứa dữ liệu riêng. Không cần cấp quyền quản trị cho BDuongStacks.
