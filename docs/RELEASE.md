# Phát hành BDuongStacks Windows x64

Từ v1.32.1, nếu giao dịch đã xác nhận còn bị khóa qua lần nâng kế tiếp, kiểm tra cả băm trước, sau và tệp đã xóa. Khi khớp, stage/successor.bin ghi lại kết quả đã bảo vệ để dọn tiếp lúc mở sau. Không xóa tệp này bằng tay. Trường hợp không đủ bằng chứng vẫn giữ bản sao và cảnh báo. Kiểm tra bằng scripts/test-recovery.ps1.

Từ v1.28.1, sau khi cửa sổ mới hiển thị và trước tín hiệu xác nhận, ứng dụng ghi bền vững `stage/confirmed.bin` nếu có nhật ký. Tệp DPAPI này gắn với đường dẫn giao dịch và băm kế hoạch. Khi `pending.bin` còn do lỗi chia sẻ, mở lại bình thường chỉ dọn nếu xác nhận và toàn bộ tệp thay đổi còn khớp. Nếu thấy cảnh báo tệp đổi, giữ bản sao, kiểm tra tệp riêng và dùng Setup hoặc ZIP tin cậy để sửa. Không xóa thủ công tệp xác nhận. Chạy `scripts/test-recovery.ps1` để thử cả nhánh có và chưa có xác nhận.

Từ v1.24.1, khi có nhật ký hợp lệ, ứng dụng kiểm tra toàn bộ kế hoạch trước khi chạy worker. Nếu thấy tệp đổi, chọn Không để giữ nguyên hoặc xác nhận để lưu riêng trong `BDuongStacks-saved-<GUID>` cạnh ứng dụng và phục hồi. Tệp đang bị khóa hoặc bản sao hỏng sẽ chặn chuyển quyền. Đóng ứng dụng đang giữ tệp rồi thử lại. Nếu cần, dùng ZIP đã xác minh trong thư mục mới. Không xóa bản sao để bỏ qua lỗi. Thư mục lưu riêng có thể chứa tệp thực thi đã bị thay đổi, chỉ lấy lại tài liệu cần thiết.

## Phục hồi cập nhật trực tiếp từ máy đang chạy v1.24.0 trở lên

Trình cập nhật trên máy nguồn quyết định khả năng phục hồi. Khi nâng từ một bản cũ hơn lên v1.24.0, máy vẫn chạy trình cập nhật cũ cho lần đó. Không có thay đổi đối với Setup, khóa xác minh hay định dạng gói vá.

1. Worker kiểm tra chữ ký danh sách SHA-256, gói và tệp như trước. Worker sao lưu và đẩy dữ liệu xuống đĩa, kiểm tra lại, rồi ghi nguyên tử `stage/pending.bin` trong thư mục `.bd-update-<GUID>` trước lần thay tệp đầu tiên. DPAPI gắn nhật ký với tài khoản Windows và đường dẫn. Giữ nguyên thư mục cho đến khi có xác nhận cửa sổ WPF.
2. Nếu bị ngắt, đóng các bản đang chạy và mở lại ứng dụng bình thường. Ứng dụng kiểm tra bộ tệp của worker trước khi chuyển quyền phục hồi. Nếu ứng dụng chính không khởi động được, chỉ sử dụng bản sao BDuongStacks.exe của chính lần cập nhật trong thư mục hỗ trợ đã biết, hoặc dùng Setup tin cậy. Không mở tệp do bên khác gửi.
3. Worker kiểm tra toàn bộ danh sách trước khi phục hồi theo thứ tự ngược. Tệp đã đúng bản cũ được giữ nguyên. Khi tệp ngoài dự kiến, bản sao hỏng, tài khoản thay đổi hoặc thư mục bị chuyển chỗ, giữ các bản sao để kiểm tra. Không xóa thủ công nhật ký để ép cập nhật. Sau khi mở lại bản cũ hoàn chỉnh, có thể thử cập nhật lại.
4. Kiểm tra bằng `scripts/test-recovery.ps1` và `scripts/check.ps1`. Thử dừng tiến trình và phục hồi ứng dụng trong thư mục tạm. Mất điện vật lý, hỏng ổ đĩa và bộ cài bên ngoài nằm ngoài ca thử.

Từ v0.61.0, scripts/build-sharp.ps1 gọi scripts/player-sdl.ps1 để liên kết tĩnh SDL cho BDSharp. Tải bản CMake và Ninja có SHA-256 ghim cố định vào .cache/sharp, không cài lên hệ thống. Lượt đầu cấu hình và dựng thêm SDL. Không chuyển thư mục obj hoặc player-obj giữa các đường dẫn. Sau khi đổi Native/ hoặc bản dựng SDL, chạy lại scripts/setup.ps1 trước khi kiểm tra. Xác nhận dòng requested DXGI adapter matches the live Direct3D device trong Integration.

Từ v0.55.0, setup.ps1 gọi build-sharp.ps1. Cần tar.exe và dung lượng cho nguồn và LLVM-MinGW trong .cache/sharp. Kiểm tra các SHA-256 đã ghim trước giải nén, biên dịch lại trước phát hành. audit-package.ps1 đối chiếu riêng BDSharp.exe và giấy phép bổ sung, vẫn kiểm từng tệp gốc với ZIP chính thức. Không commit tệp thực thi, shader đã biên dịch hoặc cache.

> **Từ v0.46.0 chỉ phát hành một bản đầy đủ trên kênh Community.** Các bản nội bộ v0.43.0 đến v0.45.1 chưa từng phát hành. Dùng v0.42.1 làm bản nguồn gần nhất khi lên v0.46.0. Không dùng Preview để tạo delta.

Chỉ phát hành khi được yêu cầu. Chạy từng khối ở gốc repo, trong cùng phiên PowerShell 7, đọc kết quả trước bước kế tiếp. Nếu chỉ sửa hoặc kiểm thử, dừng ở [QUALITY](QUALITY.md). Nếu đang tiếp quản một lần phát hành bị ngắt, xem bảng khôi phục cuối trang trước. Không dùng script tạm trong artifacts làm điều kiện phát hành.

**Điều kiện hoàn tất** gồm commit đúng trên main, gói Windows đã kiểm tra, tag đúng SHA, Release công khai được chọn làm Latest, tệp đúng kích thước và hash, updater xác thực chữ ký, nâng cấp online khởi động được. Tạo tag riêng lẻ không đáp ứng các điều kiện này.

## 1. Trước khi đổi phiên bản

- Xem `git status -sb`, `git fetch origin --tags`, `git log --left-right --oneline HEAD...origin/main`, [Latest](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/latest) và draft nếu có quyền. Kiểm tra bản nguồn đã công khai, nhánh không phân kỳ. Không ghi đè công việc khác. Không force-push, tái sử dụng hoặc di chuyển tag công khai.
- Máy cần Windows x64, desktop tương tác, .NET 10 SDK, PowerShell 7, Git, mạng, Inno Setup 6. Có thể truyền `-Iscc` với đường dẫn tuyệt đối tới ISCC.exe. Dự trù dung lượng cho thư mục publish, ZIP, thử cài và các bản giải nén. Dùng đúng tài khoản ký. Tách build với việc công khai.
- Dùng `X.Y.Z` trong mã và `vX.Y.Z` cho tag. Dùng số phiên bản đã thống nhất, không tự suy ra chuỗi bản trung gian. Khi được yêu cầu nhiều bản, lặp trọn quy trình theo thứ tự. Xác minh bản trước xong mới dùng nó làm nguồn bản vá tiếp theo.

| Thay đổi trong commit phát hành | Kiểm tra |
|---|---|
| `Directory.Build.props` | Sửa Version. Chỉ đổi EngineDirectory khi thay engine đã kiểm tra. |
| `App/MainWindow.xaml.cs` | Từ v1.16.1 tiêu đề và Hướng dẫn đọc số phiên bản từ ứng dụng. Xác minh bằng smoke, không chèn số phiên bản cố định vào XAML. |
| `scripts/delta-bases.txt` | Thêm bản ổn định gần nhất, mỗi dòng một phiên bản không có v. Không thêm chính đích. |
| `README.md` | Giữ trang giới thiệu ngắn, cập nhật hướng dẫn và ảnh mẫu khi cách dùng thay đổi. Liên kết tải luôn trỏ tới [Latest](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/latest). Ghi chú theo phiên bản đặt ở `docs/releases/`. [README cũ](README-archive.md) lưu lịch sử đến v0.96.0. |
| `docs/STATUS.md`, `docs/ARCHITECTURE.md` | Tóm tắt hành vi, giới hạn, bằng chứng và thay đổi thiết kế. Giữ lịch sử cũ. |
| `docs/releases/vX.Y.Z.md` | Ghi chú tiếng Việt ngắn cho người dùng, cách dùng, tương thích, phần chưa đo. Xem [ví dụ](releases/v0.42.1.md). Đưa nội dung quan trọng lên đầu vì UI rút gọn văn bản. |

**Giới hạn bản vá.** `scripts/build-deltas.ps1` chấp nhận 1–30 bản gốc. `SHA256SUMS.txt` không quá 4096 byte, kể cả khi còn dưới 30 bản. Tại v0.46.0 có 30 bản gốc, kết thúc ở 0.42.1. Khi vượt giới hạn, xem lại danh sách được hỗ trợ, ưu tiên giữ các bản gần nhất, nêu rõ bản nào phải tải ZIP đầy đủ. Không xóa tài sản của các bản đã phát hành hoặc tăng giới hạn đơn phương vì updater cũ vẫn kiểm tra giới hạn cũ.

**Kiểm tra nội dung đưa vào gói.** Ngoài App, script sao chép cả `licenses`, `docs`, `README.md`, `THIRD-PARTY.md` và `AGENTS.md` từ ổ đĩa. Xem cả tệp bỏ qua bằng `git status --ignored --short -- docs licenses`. Đặt báo cáo cục bộ ngoài đó. Dùng tên đường dẫn ASCII đơn giản, không dùng tên ẩn, tên dành riêng Windows, liên kết hay đường dẫn ra ngoài gói. Nội dung tiếng Việt dùng UTF-8. Không đưa Fixture, thư mục người dùng, khóa và dữ liệu riêng vào gói.

## 2. Chốt commit và kiểm tra trước khi build

Commit các thay đổi đã soát. Các biến dưới đây lấy từ repo, không cần sửa ví dụ theo mỗi phiên bản. Khối này dành cho **bản mới** chưa có tag.

~~~powershell
$ErrorActionPreference = 'Stop'
$repo = 'dangbinhduongwork-ai/BDuongStacks'
$api = "https://api.github.com/repos/$repo/releases"
$head = git rev-parse HEAD
if ($LASTEXITCODE -or !$head) { throw 'Cần bản clone Git' }
if ((git branch --show-current) -ne 'main' -or (git status --porcelain)) { throw 'Kiểm tra main và thay đổi chưa commit' }
if ((git remote get-url origin) -ne "https://github.com/$repo.git") { throw 'Sai remote hoặc URL chưa đúng định dạng release.ps1' }
$to = ([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.Version
if ($to -notmatch '^\d+\.\d+\.\d+$') { throw 'Sai phiên bản' }
$tag = "v$to"
$base = "BDuongStacks-$to-win-x64"
$bases = @(Get-Content scripts/delta-bases.txt | Where-Object { $_ })
if (!$bases.Count -or $bases.Count -gt 30 -or @($bases | Sort-Object -Unique).Count -ne $bases.Count) { throw 'Kiểm tra delta-bases' }
foreach ($v in $bases) {
    if ($v -notmatch '^\d+\.\d+\.\d+$' -or [version]$v -ge [version]$to) { throw "Sai bản gốc $v" }
}
$from = @($bases | Sort-Object { [version]$_ } -Descending)[0]
$prior = Invoke-RestMethod -Uri "$api/latest"
if ($prior.tag_name -ne "v$from") { throw 'Đối chiếu Latest và bản nguồn' }
if (!(Test-Path "docs/releases/$tag.md")) { throw 'Thiếu release notes' }
git fetch origin --tags
if ($LASTEXITCODE) { throw 'Fetch lỗi' }
git merge-base --is-ancestor origin/main HEAD
if ($LASTEXITCODE) { throw 'Cần soát khác biệt với origin/main' }
$remoteTag = git ls-remote origin "refs/tags/$tag"
if ($LASTEXITCODE -or $remoteTag -or (git tag --list $tag)) { throw 'Kiểm tra tag đã có hoặc lỗi mạng' }
git diff --check "v$from..HEAD"
if ($LASTEXITCODE) { throw 'Kiểm tra diff' }
git log --oneline "v$from..HEAD"
~~~

Nếu đang xem tài liệu của bản đã phát hành, kiểm tra trên sẽ chặn đúng vì tag hoặc Latest đã thay đổi. Để kiểm tra lại riêng bản đã công khai, đặt biến theo đúng tag và SHA rồi dùng mục 6. Không bấm Publish để thử.

## 3. Đóng gói và thử bản Windows

Từ v1.12.0, `scripts/installer-signing.ps1` hỗ trợ ký Authenticode cho **Setup** trước khi tạo SHA256SUMS. Mặc định khi không khai báo cả hai biến, Setup vẫn chưa ký Authenticode. Chữ ký ECDSA của bảng băm cập nhật vẫn bắt buộc.

Nếu đã có chứng thư ký mã hợp lệ cùng khóa riêng trong kho **CurrentUser/My**, đặt cả `BD_AUTHENTICODE_THUMBPRINT` (40 ký tự hex) và `BD_AUTHENTICODE_TIMESTAMP` (địa chỉ HTTPS của dịch vụ đóng dấu thời gian) cho cùng phiên đóng gói và phát hành. Không đưa chứng thư, khóa hay thông tin xác thực vào repo. Kiểm tra `Get-AuthenticodeSignature` trước khi công khai. Nếu cấu hình thiếu, không tìm thấy chứng thư, thiếu dấu thời gian hoặc chữ ký sai thì sửa nguyên nhân và dựng lại trước khi phát hành. Không sửa tệp Setup sau khi đã băm.

~~~powershell
pwsh -File scripts/package.ps1
if ($LASTEXITCODE) { throw 'Package lỗi. Không dùng đường dẫn lần trước' }
$dist = (Get-Content artifacts/current-package.txt -Raw).Trim()
if ((Get-Content "$dist/../revision.txt" -Raw).Trim() -ne $head -or (git rev-parse HEAD) -ne $head) { throw 'Sai revision' }
if ((git status --porcelain)) { throw 'Có thay đổi trong khi build' }
if ((Get-Item "$dist/SHA256SUMS.txt").Length -gt 4096) { throw 'Manifest quá lớn' }
$work = (New-Item -ItemType Directory -Path "artifacts/verify-$([guid]::NewGuid())").FullName
[IO.Compression.ZipFile]::ExtractToDirectory("$dist/$base.zip","$work/new")
$newRoot = "$work/new/$base"
$exe = Join-Path $newRoot 'BDuongStacks.exe'
if ((Get-Item $exe).VersionInfo.ProductVersion -ne "$to+$head") { throw 'ZIP sai commit' }
& ./scripts/smoke.ps1 -AppPath $exe
~~~

- `package.ps1` gọi setup, check, publish App tự chứa .NET cho win-x64, kiểm tra từng tệp engine với ZIP đã ghim, smoke, nén ZIP, biên dịch Setup, thử installer sandbox, tạo inventory và đọc lại từng tệp ZIP. Tiếp đó tạo các delta, tính hash, ghi revision và con trỏ. Không lấy đại thư mục mới nhất theo thời gian. Chỉ tin con trỏ sau khi lệnh thành công và SHA trùng.
- `scripts/test-installer.ps1` chạy trên payload thật với AppId sandbox, đường dẫn Unicode, không tạo shortcut hay đăng ký gỡ cài đặt thật. Xem kết quả khóa tệp, phục hồi, lỗi 5, giữ DLL USB, sửa tệp, smoke và gỡ. Muốn chạy lại riêng dùng `& ./scripts/test-installer.ps1 -Payload "$dist/../$base" -Smoke`. Không cài đè lên máy đang làm việc để thử.
- `BD_CATALOG_CACHE` là tùy chọn. Nếu đặt, mỗi thư mục `vX.Y.Z` dưới nó chứa `Files-vX.Y.Z.sha256`, `SHA256SUMS.txt`, `SHA256SUMS.sig` nguyên bản đã phát hành. Tệp thiếu được lấy từ GitHub. Không cần clone các bản cũ. Không trộn tệp của hai lần ký.
- Khi nâng scrcpy phải làm thêm [kiểm tra engine](ENGINEERING.md) và [thử Android thật](DEVICE-TEST.md). Với thay đổi khác ghi rõ phạm vi và số đo thực sự có.

## 4. Ký và thử nâng cấp trước khi đẩy

`Core/UpdateTrust.pem` là khóa công khai nhúng dưới tên `BDuong.UpdateTrust.pem`. `scripts/sign.ps1` ký nguyên byte SHA256SUMS.txt bằng ECDSA P-256, SHA-256, chữ ký P1363 dài 64 byte. Khóa riêng `BDuongStacks.Release.v1` trong Windows CNG của tài khoản phát hành, không cho xuất. Không ghi khóa, token, kết quả credential fill hay thông tin máy riêng vào Git hoặc log. Không tự tạo khóa thay thế. Chữ ký updater tách biệt với Authenticode. Setup hiện chưa có Authenticode.

**Danh sách tệp trong dist** sau khi ký gồm 5 tệp cố định cộng số bản gốc. Ví dụ 29 bản gốc cho 34 tệp. Không tính các ZIP/tar mã nguồn GitHub tạo tự động.

| Tệp | Vai trò |
|---|---|
| `BDuongStacks-X.Y.Z-win-x64-Setup.exe` | Cài theo người dùng hoặc sửa cài đặt |
| `BDuongStacks-X.Y.Z-win-x64.zip` | Toàn bộ thư mục Portable |
| `Files-vX.Y.Z.sha256` | Đường dẫn tương đối và hash từng tệp của bản đích |
| `BDuongStacks-X.Y.Z-from-A.B.C.zip` | Tệp thêm/đổi so với A.B.C, có thể có `removed.sha256` ghi hash tệp cũ |
| `SHA256SUMS.txt`, `SHA256SUMS.sig` | Danh sách hash của ba tệp đầu và mọi patch, cùng chữ ký riêng |

**Lấy bản gốc trên máy mới.** Dùng thư mục giải nén của ZIP phát hành đã xác minh, không dùng thư mục cài có tệp người dùng. Nếu chưa có, ví dụ dưới tải bản gốc từ đúng repo, xác thực bằng khóa công khai trong bản clone tin cậy rồi mới giải nén. `$work` là thư mục mới từ mục 3. Mỗi lần thử một bản gốc khác cần đường dẫn riêng. Không chạy tệp tải về khi chữ ký hay hash sai.

~~~powershell
$oldBase = "BDuongStacks-$from-win-x64"
$oldDir = (New-Item -ItemType Directory -Path "$work/source-$from").FullName
$oldUrl = "https://github.com/$repo/releases/download/v$from"
foreach ($name in 'SHA256SUMS.txt','SHA256SUMS.sig',"$oldBase.zip") {
    Invoke-WebRequest -Uri "$oldUrl/$name" -OutFile "$oldDir/$name"
}
$manifest = [IO.File]::ReadAllBytes("$oldDir/SHA256SUMS.txt")
$sig = [IO.File]::ReadAllBytes("$oldDir/SHA256SUMS.sig")
$trust = [Security.Cryptography.ECDsa]::Create()
try {
    $trust.ImportFromPem((Get-Content Core/UpdateTrust.pem -Raw))
    if ($manifest.Length -gt 4096 -or $sig.Length -ne 64 -or
        !$trust.VerifyData($manifest,$sig,[Security.Cryptography.HashAlgorithmName]::SHA256)) {
        throw 'Sai chữ ký bản gốc'
    }
} finally { $trust.Dispose() }
$hash = (Get-FileHash -LiteralPath "$oldDir/$oldBase.zip" -Algorithm SHA256).Hash
$rows = @([Text.Encoding]::ASCII.GetString($manifest) -split '\r?\n' |
    Where-Object { $_.EndsWith("  $oldBase.zip", [StringComparison]::Ordinal) })
if ($rows.Count -ne 1 -or $rows[0] -ne "$hash  $oldBase.zip") { throw 'Sai hash ZIP gốc' }
[IO.Compression.ZipFile]::ExtractToDirectory("$oldDir/$oldBase.zip","$oldDir/unpacked")
$oldRoot = "$oldDir/unpacked/$oldBase"
~~~

**Thử bản vá.** Chỉ dùng bản chính thức của dự án. `$oldRoot` và `$newRoot` phải trỏ tới thư mục chứa EXE. `$from` và `$to` không có v. Lệnh replay sao chép vào thư mục tạm và thực sự chạy đầu dò khởi động. Chạy với từng bản gốc cần xác minh, ưu tiên bản liền trước và các biên tương thích. Khi kiểm tra toàn bộ đường nâng cấp, lặp cho từng dòng trong delta-bases ở cả hai chế độ. Ghi rõ những cặp đã thử. Kiểm tra hash tất cả ZIP chênh lệch trong package không thay cho việc thử nâng cấp từng bản.

~~~powershell
& ./scripts/sign.ps1 -Directory $dist
if (!(Test-Path "$oldRoot/BDuongStacks.exe") -or !(Test-Path "$newRoot/BDuongStacks.exe")) { throw 'Sai thư mục giải nén' }
dotnet run --project Tests -c Release --no-build -- --replay-update $oldRoot $newRoot $dist $from $to offline
if ($LASTEXITCODE) { throw 'Thử nâng cấp hoặc rollback thất bại' }
~~~

Cần thấy khôi phục bản nguồn sau lỗi khởi động giả lập, bản vá chỉ chứa phần chênh lệch, tệp cục bộ còn nguyên và kết quả khớp ZIP mới khi khởi động thành công. Thử UI tải, hủy, mở lại và xác nhận trên bản sao riêng nếu sửa chính quy trình cập nhật. `--replay-update` kiểm tra gói và áp dụng tệp, không đi hết luồng xác nhận WPF của người dùng.

## 5. Đẩy, kiểm tra rồi công khai

**Chỉ chạy khi đã được giao đẩy main** và đã kiểm tra đúng commit. Dùng remote chuẩn `https://github.com/dangbinhduongwork-ai/BDuongStacks.git`. Dừng nếu có thay đổi lạ. Không sửa URL hoặc ép đẩy trên fork chỉ để qua kiểm tra.

~~~powershell
if ((git status --porcelain) -or (git branch --show-current) -ne 'main' -or
    (git rev-parse HEAD) -ne $head -or (Get-Content "$dist/../revision.txt" -Raw).Trim() -ne $head -or
    (Get-Content artifacts/current-package.txt -Raw).Trim() -ne $dist) { throw 'Đầu ra đã thay đổi' }
git push origin main
if ($LASTEXITCODE) { throw 'Đẩy main thất bại' }
git fetch origin --tags
if ($LASTEXITCODE -or (git rev-parse origin/main) -ne $head) { throw 'Sai commit trên origin/main' }
pwsh -File scripts/release.ps1
if ($LASTEXITCODE) { throw 'Kiểm tra phát hành thất bại' }
~~~

Lệnh cuối xác minh revision, tên, số lượng, hash và chữ ký. Nếu chưa có chữ ký script có thể tạo nó. Chưa có Release công khai ở bước này. Không tạo hoặc đẩy tag thủ công trước lệnh sau. GitHub cần quyền ghi nội dung repo qua Git Credential Manager hoặc `GH_TOKEN` trong môi trường. Lệnh Git và API có thể dùng thông tin xác thực khác nhau.

**Chỉ chạy khi có yêu cầu phát hành đúng phiên bản này.** Dùng đúng dist vừa thử. Script tạo hoặc tiếp tục draft có cùng tag và SHA, tải phần còn thiếu, so digest và kích thước từng tệp, đếm lại rồi công khai Release thường với `make_latest=true`.

~~~powershell
pwsh -File scripts/release.ps1 -Publish
if ($LASTEXITCODE) { throw 'Đọc trạng thái GitHub và bảng khôi phục trước khi tiếp tục' }
~~~

### Bản công khai đang chờ thử nghiệm thiết bị

Nếu cần công bố gói thử trước khi đủ điều kiện cho kênh ổn định, chạy cùng quy trình trên với `pwsh -File scripts/release.ps1 -Prerelease` để kiểm tra, rồi `pwsh -File scripts/release.ps1 -Publish -Prerelease` để phát hành. Mọi kiểm tra gói, chữ ký và nâng cấp vẫn bắt buộc. Đây vẫn là ứng dụng Community. Không đưa bản thử vào danh sách nguồn delta cho đến khi bản đó thực sự ổn định.

Kiểm tra `$api/tags/$tag` phải có đúng SHA, draft=false, prerelease=true. Đối chiếu mọi tệp theo mục 6. Mục Latest phải giữ nguyên phiên bản ổn định trước đó. Thay lệnh kiểm tra Latest cho bản thử bằng `dotnet run --project Tests -c Release --no-build -- --verify-candidate $tag "v$from"`. Sau đó thử replay trực tuyến từ các bản nguồn. Trình cập nhật bình thường không đề nghị cài bản thử.

Với v1.0.0, chỉ đánh dấu ổn định khi đã đối chứng đầy đủ theo DEVICE-TEST.md và có yêu cầu công bố Stable. Giữ nguyên tag, SHA và mọi tệp nếu chỉ thay trạng thái trên GitHub. Nếu sửa mã hoặc gói, dùng phiên bản mới. Khi chuyển sang ổn định, xác minh lại Latest, hash, chữ ký, nâng cấp theo mục 6.

## 6. Xác nhận sau khi công khai

Đợi GitHub cập nhật Latest nếu cần. Xác nhận tag đã xuất hiện, cùng SHA, đúng Release, đủ tài sản và không ở draft hay pre-release. Khi chạy lại độc lập phải lấy `$head` từ bản build đúng tag, `$dist` từ gói đã đăng và dùng đúng biến phiên bản. Không suy ra SHA phát hành từ HEAD nếu sau đó đã có commit mới.

~~~powershell
git fetch origin --tags
if ($LASTEXITCODE -or (git rev-parse "$tag^{commit}") -ne $head) { throw 'Sai commit tag' }
$live = Invoke-RestMethod -Uri "$api/latest" -Headers @{'Cache-Control'='no-cache'}
if ($live.tag_name -ne $tag -or $live.draft -or $live.prerelease -or $live.target_commitish -ne $head) {
    throw 'Kiểm tra Latest và SHA'
}
$files = @(Get-ChildItem -LiteralPath $dist -File)
if ($live.assets.Count -ne $files.Count -or $files.Count -ne $bases.Count + 5) { throw 'Sai số tài sản' }
foreach ($file in $files) {
    $asset = @($live.assets | Where-Object { $_.name -ceq $file.Name })
    $expected = 'sha256:' + (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    if ($asset.Count -ne 1 -or $asset[0].size -ne $file.Length -or $asset[0].digest -ne $expected) {
        throw "Sai tài sản $($file.Name)"
    }
}
$live.html_url
dotnet run --project Tests -c Release --no-build -- --verify-latest $tag
if ($LASTEXITCODE) { throw 'Updater chưa xác minh được Latest' }
dotnet run --project Tests -c Release --no-build -- --replay-update $oldRoot $newRoot $dist $from $to online
if ($LASTEXITCODE) { throw 'Nâng cấp trực tuyến thất bại' }
~~~

`--verify-latest` tải và xác minh Setup và ZIP bằng UpdateClient, kiểm tra không đề nghị cài lại cùng phiên bản. Lệnh này không chạy tệp tải. `online` tải đúng delta, kiểm tra không phải tải cả bộ cài hoặc ZIP, áp dụng ở thư mục thử và chạy probe. Ghi kết quả, cỡ gói, số tệp khớp, bản đã thử, liên kết Release và phần chưa đo vào [STATUS](STATUS.md). Không công bố kết quả thiết bị thật từ fixture.

## 7. Tiếp tục sau khi bị ngắt

| Dấu hiệu | Cách xử lý |
|---|---|
| Không có Git, SDK, desktop, khóa hoặc quyền GitHub | Hoàn tất phần có thể thực hiện, ghi chính xác bước còn thiếu. Dùng máy ký đã được cấp quyền. Không tạo khóa mới hoặc đưa bí mật vào repo. |
| Lỗi cửa sổ test, EXE không chạy | Xem [QUALITY](QUALITY.md), kiểm tra focus, đầu ra cũ và runtime. Nếu đổi mã, commit lại và package từ commit mới. |
| ZIP có DLL khác inventory, patch lệch hoặc chữ ký sai | Cách ly đầu ra lỗi. So đầu vào, hash từng tệp, cache và bản gốc đã ký. Trước khi đăng hãy tạo gói sạch, ký và thử lại từ SHA đã xác nhận. Không sửa tay hash để che lệch. |
| Draft tải dở, lỗi mạng, giới hạn API | Kiểm tra draft qua tài khoản có quyền, SHA và tài sản đã có. Giữ nguyên dist, manifest và chữ ký. Chạy lại `-Publish` cùng commit sau khi hết lỗi. Không ký lại cùng dữ liệu vì chữ ký ECDSA có thể khác. |
| Draft khác SHA, có tài sản sai hoặc trùng tag | Dừng đăng. Xác minh chủ sở hữu và trạng thái bản công khai. Chỉ xử lý draft hoặc tài sản lỗi khi được phép. Script từ chối dùng lại tag rời đã tồn tại. Không di chuyển tag. |
| Đã công khai nhưng Latest chậm, 404 hoặc xác minh lỗi | Xem trang tag và API, đợi rồi chạy lại mục 6. Không phát hành trùng. Nếu tệp công khai sai, báo ngay và chuẩn bị bản vá mới theo yêu cầu. |
| Ứng dụng cũ không báo có bản mới | Xem phiên bản số, chế độ Manual/Notify/Auto, đang bận, Latest, chữ ký và mạng. Từ v0.27.1 mới có áp dụng delta. Bản cũ hơn cần nâng một lần bằng Setup hoặc ZIP. |
| Không có delta hoặc nền cài đã khác | Phân biệt thiếu bản vá với hash sai. Giữ xác thực. Dùng đường tải đầy đủ đã xác minh khi cần, kiểm tra quyền ghi thư mục và bản đang mở. |
| Setup báo lỗi 5, rollback không đầy đủ | Không bỏ qua DLL hoặc dừng ADB chung. Giữ bản sao trong thư mục cập nhật, đóng phiên liên quan, thử sửa bằng Setup tin cậy theo người dùng. Kiểm tra hồ sơ, engine, khởi động và quyền ghi. |

Đổi khóa phải có kế hoạch chuyển tiếp được ký bằng khóa cũ, gồm cả cách hỗ trợ người dùng bỏ qua bản chuyển tiếp. Nếu mất khóa cũ, cần kênh phân phối bản tin cậy để người dùng kiểm tra và cài thủ công. Không tắt xác thực trong updater.
