# BDuongStacks · chuẩn bị thương mại

## v0.43.0 · tách kênh và kiểm kê

- Bản [Community v0.42.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.42.1) ở `d67f17a` giữ nguyên bộ phím và tính năng. Updater bản cũ đọc GitHub Latest. Không đưa bản giới hạn tính năng lên kênh này, không sửa tag, khóa ký hoặc quyền truy cập repo. Nếu bảo trì Community, làm từ đúng nguồn Community với quy trình riêng.
- Bản thử nghiệm tự lấy phiên bản từ assembly. Hồ sơ, lịch sử, tùy chọn đo, tuning và cache nằm ở `%LOCALAPPDATA%\BDuongStacks Preview`. Video ở `Videos\BDuongStacks Preview`. Ứng dụng không tự sao chép dữ liệu. Có thể xuất JSON trong Community rồi nhập bản sao ở Preview. Không chép EXE đè lên bản đang cài. Nút cập nhật ở Preview dẫn tới Hướng dẫn. Không truy vấn Latest, không chạy lệnh cài cập nhật. Bộ cài và quy trình công bố Community chặn Preview ngay từ đầu.
- Chưa bán, chưa thu thập thông tin để kích hoạt. Trước khi mở kênh thương mại cần định danh cài đặt, kho phát hành và chính sách nâng cấp riêng, thử cùng tồn tại, rollback, cập nhật có chữ ký và xác nhận người dùng. Khóa cấp phép tương lai tách hoàn toàn khỏi khóa cập nhật. Không đọc giấy phép hay gọi mạng trên luồng hình hoặc input.

### Bằng chứng kiểm tra được

Sau setup và build Release, chạy `pwsh -File scripts/audit-preview.ps1`. `check.ps1` đã gọi bước này. Báo cáo cục bộ `artifacts/audit-<version>.json` ghi SHA-256 của 14 tệp engine đối chiếu ZIP scrcpy 5.1 đã ghim, hai DLL Windows SDK và tám thông báo, cùng cờ configure trích từ bốn DLL FFmpeg. Chặn tệp engine thiếu, dư, lệch nội dung, dấu hiệu GPL, nonfree, version3 hoặc thiếu liên kết động. Đây là kiểm kê kỹ thuật cho bản build phụ thuộc runtime. Nó không xác minh bản quyền, toàn bộ chuỗi thư viện tĩnh hay runtime của một bộ cài tương lai.

### Các việc còn mở trước khi thu tiền

| Thành phần | Việc cần xác minh hoặc chuẩn bị |
|---|---|
| Mã dự án, biểu tượng, tên và nội dung mẫu | Chưa thấy LICENSE cấp dự án. Xác nhận quyền tác giả, đóng góp, tên thương mại và điều khoản riêng. Không phân phối CFG của người dùng. |
| [scrcpy 5.1](https://github.com/Genymobile/scrcpy/tree/v5.1), [Apache 2.0](https://www.apache.org/licenses/LICENSE-2.0) | Giữ LICENSE kèm engine, kiểm tra NOTICE và ghi nhận sửa đổi nếu thay upstream. |
| [FFmpeg](https://ffmpeg.org/legal.html), libusb, dav1d, SDL, zlib | DLL kiểm kê có chuỗi LGPL 2.1 hoặc mới hơn và cờ shared. Đối chiếu [cách build](https://github.com/Genymobile/scrcpy/tree/v5.1/app/deps), mã nguồn tương ứng, bản vá, thư viện liên kết tĩnh, cách cung cấp mã, thông báo tải xuống và điều khoản thay thư viện. Rà soát codec tại thị trường phân phối. |
| ADB và DLL USB | Đối chiếu xuất xứ từng tệp và [điều khoản SDK](https://developer.android.com/studio/terms) với thành phần AOSP thực tế. Chưa xác nhận quyền phân phối gói nhị phân. Cân nhắc build từ nguồn phù hợp. |
| .NET Desktop, WPF, Windows SDK, WinRT | Rà soát phiên bản và notices trong chính bản publish, bao gồm [Windows SDK](https://aka.ms/WinSDKLicenseURL). |
| [Inno Setup](https://jrsoftware.org/inno-setup/purchase) và bộ cài | Kiểm tra điều khoản đúng phiên bản compiler, giấy phép thương mại và chữ ký Authenticode trước khi giao khách. |

Xem thêm [THIRD-PARTY](../THIRD-PARTY.md). Hoàn tất rà soát quyền phân phối, điều khoản người dùng, quyền riêng tư, hỗ trợ và hoàn tiền trước khi mở bán. Không hứa mọi tựa game cho phép điều khiển hoặc đạt FPS cố định.
