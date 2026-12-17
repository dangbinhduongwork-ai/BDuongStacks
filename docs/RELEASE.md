# Phát hành Windows x64 từ v0.4.0

1. Đọc AGENTS, kiểm tra git status. Cập nhật Version trong Directory.Build.props, tên phiên bản trong App/MainWindow.xaml, docs/STATUS.md và docs/releases/vX.Y.Z.md. Commit từng phần trên main. Giữ tag đã công khai.
2. Dùng Windows x64, .NET 10 SDK, PowerShell 7 và Inno Setup 6. Chạy pwsh -File scripts/package.ps1. Script kiểm hash scrcpy, build với cảnh báo thành lỗi, test, smoke và integration. Cần desktop Windows tương tác để cửa sổ thử nhận focus. Đầu ra ghi ở artifacts/current-package.txt.
3. Giải nén ZIP vào thư mục mới. Dùng scripts/smoke.ps1 -AppPath với EXE giải nén và bản cài theo người dùng. Kiểm tra mã sản phẩm trong EXE đúng commit. Chạy ma trận DEVICE-TEST.md khi có máy thật. Ghi rõ phạm vi chưa xác minh trong release notes.
4. Đẩy main sau khi test qua. Chạy pwsh -File scripts/release.ps1 để kiểm tra revision, tệp, hash và tạo chữ ký. Khi đã được yêu cầu phát hành, chạy pwsh -File scripts/release.ps1 -Publish. Dùng Git Credential Manager hoặc GH_TOKEN trong môi trường. Không ghi token ra file hay log.
5. Script tạo draft, đăng ZIP, Setup, Files-vX.Y.Z.sha256, gói chênh lệch cho từng phiên bản gốc, SHA256SUMS.txt và SHA256SUMS.sig rồi kiểm tra kích thước, digest. Có thể tiếp tục draft cùng commit với chính thư mục dist đã ký. Sau đó công khai dưới dạng Release thường, make_latest=true. Không tạo lại chữ ký cho draft đang tải vì chữ ký ECDSA có thể khác. Không di chuyển tag đã phát hành.
6. Kiểm tra GitHub /releases/latest và SHA commit tag. Chạy dotnet run --project Tests -c Release -- --verify-latest vX.Y.Z để thử tải hai gói bằng chính trình cập nhật, kiểm tra chữ ký, hash và điều kiện không đề nghị cài lại cùng bản. Lệnh không chạy file tải.

## Gói cập nhật theo phiên bản gốc

Trước mỗi bản mới thêm phiên bản đã phát hành gần nhất vào scripts/delta-bases.txt. Mỗi dòng là một phiên bản từ 0.27.1, bỏ chữ v. Giữ tối đa 24 phiên bản để đáp ứng giới hạn 4096 byte của trình cập nhật cũ. Khi không có gói trực tiếp, ứng dụng báo trước khi tải ZIP đầy đủ.

scripts/package.ps1 tạo danh mục đường dẫn và SHA-256 từ chính payload. scripts/build-deltas.ps1 tải danh mục cũ từ GitHub, xác minh chữ ký và mã băm trước khi so sánh. Khi đóng gói ngoại tuyến, đặt BD_CATALOG_CACHE trỏ tới thư mục chứa các thư mục vX.Y.Z có Files-vX.Y.Z.sha256, SHA256SUMS.txt và SHA256SUMS.sig gốc. Không bỏ qua xác thực. Mỗi ZIP chênh lệch chỉ chứa tệp được thêm hoặc thay đổi, kèm removed.sha256 khi cần loại tệp cũ còn nguyên nội dung.

Sau khi chạy smoke và giải nén ZIP, dùng scripts/sign.ps1 -Directory $dist. Với từng phiên bản gốc, chạy lệnh sau trên bản giải nén đã kiểm tra. $from và $to là chuỗi phiên bản không có v, hai đường dẫn đầu trỏ đến thư mục chứa EXE cũ và mới. Sau khi đăng, thay offline bằng online để tải qua UpdateClient. Chỉ thử với gói phát hành của dự án.

```powershell
dotnet run --project Tests -c Release -- --replay-update $oldRoot $newRoot $dist $from $to offline
```

## Khóa ký của dự án

- Công khai Core/UpdateTrust.pem, nhúng dưới tên BDuong.UpdateTrust.pem. Ký nguyên byte SHA256SUMS.txt bằng ECDSA P-256, SHA-256 và chữ ký P1363 64 byte. Khóa này dùng cho updater riêng. Bộ cài chưa có Authenticode.
- Khóa riêng BDuongStacks.Release.v1 ở Microsoft Software Key Storage Provider của tài khoản Windows phát hành, không cho xuất. Không ghi khóa vào repo, gói cài hay log. Build và kiểm thử offline không cần khóa riêng. Không tạo khóa thay thế tự động.
- Giữ tài khoản và máy ký. Khi đổi khóa, cần phát hành bản chuyển tiếp có khóa công khai mới, ký bản chuyển tiếp bằng khóa cũ và lên kế hoạch cho người dùng bỏ qua bản đó. Nếu mất khóa, người dùng phải kiểm tra và cài thủ công bản tin cậy mới.

## Kiểm tra nâng cấp từ v0.21.1

Package chạy scripts/test-installer.ps1 trên đúng nội dung phát hành. Bài thử dùng AppId riêng, đường dẫn có dấu, không tạo shortcut hay khóa gỡ cài đặt, không khởi chạy ADB. Chỉ bản biên dịch với SandboxTest hỗ trợ ép lỗi. Khi cần chạy lại, dùng `pwsh -File scripts/test-installer.ps1 -Payload "<thư mục publish>" -Smoke`. Truyền thư mục chứa BDuongStacks.exe và engine. Phải thấy kiểm tra tệp bận, khôi phục, lỗi 5, DLL trùng, sửa tệp, smoke và gỡ đều đạt.

Sau nâng cấp tại chỗ, xác minh tệp thực thi và mọi tệp thuộc ZIP trùng với bản cài, kiểm tra phiên bản ứng dụng, đường dẫn engine mới, hash các tệp engine cũ và tùy chọn người dùng. Không coi việc engine cũ còn tồn tại là lỗi. Không dừng ADB chung để kiểm thử.
