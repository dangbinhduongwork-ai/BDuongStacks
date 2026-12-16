# Phát hành Windows x64 từ v0.4.0

1. Đọc AGENTS, kiểm tra git status. Cập nhật Version trong Directory.Build.props, tên phiên bản trong App/MainWindow.xaml, docs/STATUS.md và docs/releases/vX.Y.Z.md. Commit từng phần trên main. Giữ tag đã công khai.
2. Dùng Windows x64, .NET 10 SDK, PowerShell 7 và Inno Setup 6. Chạy pwsh -File scripts/package.ps1. Script kiểm hash scrcpy, build với cảnh báo thành lỗi, test, smoke và integration. Cần desktop Windows tương tác để cửa sổ thử nhận focus. Đầu ra ghi ở artifacts/current-package.txt.
3. Giải nén ZIP vào thư mục mới. Dùng scripts/smoke.ps1 -AppPath với EXE giải nén và bản cài theo người dùng. Kiểm tra mã sản phẩm trong EXE đúng commit. Chạy ma trận DEVICE-TEST.md khi có máy thật. Ghi rõ phạm vi chưa xác minh trong release notes.
4. Đẩy main sau khi test qua. Chạy pwsh -File scripts/release.ps1 để kiểm tra revision, tệp, hash và tạo chữ ký. Khi đã được yêu cầu phát hành, chạy pwsh -File scripts/release.ps1 -Publish. Dùng Git Credential Manager hoặc GH_TOKEN trong môi trường. Không ghi token ra file hay log.
5. Script tạo draft, đăng ZIP, Setup, SHA256SUMS.txt, SHA256SUMS.sig và kiểm tra kích thước, digest. Có thể tiếp tục draft cùng commit với chính thư mục dist đã ký. Sau đó công khai dưới dạng Release thường, make_latest=true. Không tạo lại chữ ký cho draft đang tải vì chữ ký ECDSA có thể khác. Không di chuyển tag đã phát hành.
6. Kiểm tra GitHub /releases/latest và SHA commit tag. Chạy dotnet run --project Tests -c Release -- --verify-latest vX.Y.Z để thử tải hai gói bằng chính trình cập nhật, kiểm tra chữ ký, hash và điều kiện không đề nghị cài lại cùng bản. Lệnh không chạy file tải.

## Khóa ký của dự án

- Công khai Core/UpdateTrust.pem, nhúng dưới tên BDuong.UpdateTrust.pem. Ký nguyên byte SHA256SUMS.txt bằng ECDSA P-256, SHA-256 và chữ ký P1363 64 byte. Khóa này dùng cho updater riêng. Bộ cài chưa có Authenticode.
- Khóa riêng BDuongStacks.Release.v1 ở Microsoft Software Key Storage Provider của tài khoản Windows phát hành, không cho xuất. Không ghi khóa vào repo, gói cài hay log. Build và kiểm thử offline không cần khóa riêng. Không tạo khóa thay thế tự động.
- Giữ tài khoản và máy ký. Khi đổi khóa, cần phát hành bản chuyển tiếp có khóa công khai mới, ký bản chuyển tiếp bằng khóa cũ và lên kế hoạch cho người dùng bỏ qua bản đó. Nếu mất khóa, người dùng phải kiểm tra và cài thủ công bản tin cậy mới.
