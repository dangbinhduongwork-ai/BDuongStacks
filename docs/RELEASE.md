# Quy trình phát hành

1. Bump Version trong Directory.Build.props và nhãn phiên bản UI, cập nhật docs/STATUS.md, thêm docs/releases/vX.Y.Z.md. Đọc git status, commit thay đổi nhỏ. Không thêm tệp cài, token hoặc ảnh điện thoại vào Git.
2. Trên Windows x64 có .NET 10 SDK, PowerShell 7 và Inno Setup 6, chạy pwsh -File scripts/package.ps1. Script tải scrcpy theo hash, build, test, tạo ZIP/Setup và SHA256SUMS. Thư mục đầu ra nằm trong artifacts/current-package.txt. Cần đóng bản debug nếu file engine đang được sử dụng.
3. Giải nén ZIP vào thư mục mới, kiểm tra scripts/smoke.ps1 -AppPath với BDuongStacks.exe. Kiểm tra bản cài theo người dùng. Chạy ma trận thiết bị thật trước khi đổi nhãn ổn định. Ghi rõ giới hạn nếu đang phát hành Preview.
4. Sau khi test qua, git push origin main. Chạy pwsh -File scripts/release.ps1 để kiểm tra phiên bản và hash. Chỉ khi được phép phát hành, chạy pwsh -File scripts/release.ps1 -Publish. Dùng Git Credential Manager hoặc GH_TOKEN qua môi trường. Không ghi token vào file hay log.
5. Script tạo draft GitHub, tải 3 tệp lên, kiểm tra SHA-256 từng tài sản, rồi công khai dưới dạng Pre-release. Có thể tiếp tục draft cùng commit nếu upload gián đoạn. Nếu đã công khai phải dùng version mới cho thay đổi mới. Kiểm tra tag trỏ đúng commit và các liên kết tải công khai.
