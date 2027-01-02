# Kiểm tra con trỏ trên điện thoại · chưa phát hành

`Integration/PointerTests.cs` chạy ở cuối `scripts/integration.ps1` với `BD_TEST_DROP=1`, hoặc chạy riêng bằng `--pointer-only` trong bản Integration đã chép fixture. Fixture đóng vai tiến trình đọc lại vị trí. Tệp `no-uhid` giả lập máy không cho tạo con trỏ, `hold-echo` giả lập đường truyền bị khựng. Bài này chứng minh thứ tự gói tin máy tính gửi, không chứng minh Android vẽ gì.

# Kiểm tra lỗi và phục hồi từ v1.53.0

`ResilienceChecks` trong Tests kiểm tra nội dung và cỡ nhật ký. `Integration/RecoveryTests.cs` chạy ở cuối `scripts/integration.ps1` với `BD_TEST_DROP=1`. Để chạy riêng, dùng bản Integration đã chép fixture và thêm `--recovery-only`.

Từ v1.54.0, bài này thử mất kênh chạm khi đang giữ hai ngón và khi đang sửa phím. Fixture nhận tệp `drop-control` để ngắt riêng kênh chạm và `refuse-control` để từ chối kênh mới. Mô phỏng không chứng minh Android đã nhả ngón. Luôn làm thêm ca trên điện thoại thật trong DEVICE-TEST.md.

# Đối chiếu lượt chơi từ v1.52.0

Sau khi dựng Release, chạy `dotnet run --project Integration -c Release --no-build -- --journal-checks` và `pwsh -File scripts/test-session-summary.ps1`. Hai bài kiểm tra này cũng chạy trên GitHub Actions. Không cần ADB cho chế độ kiểm tra nhật ký. Kiểm thử tương tác, Setup và nâng cấp vẫn dùng quy trình đầy đủ.

CSV từ Theo dõi có video_segment, gpu_filter, gpu_strength và gpu_scaling. Số đoạn chỉ có nghĩa trong một tệp. Đổi game, mất nhận diện game, mở lại luồng hoặc thay bộ lọc có thể tách đoạn. Không xuất định danh game hay tên thiết bị GPU. off là đường gốc. bypass vẫn đi qua trình phát có bộ lọc. lite và full là hai mức xử lý. split và unknown không phù hợp để kết luận hiệu năng.

`scripts/session-summary.ps1` đọc cả CSV cũ. `scripts/compare-sessions.ps1 -Baseline .\tat.csv -Candidate .\lite.csv` cần hai CSV mới, mỗi tệp một đoạn ít nhất 60 mẫu, khoảng 0,5–1,5 giây giữa hai mẫu, tổng thời gian sai lệch tối đa 5% so với nhịp một giây và số mẫu hai lượt không chênh quá 10%. Không xen lượt đo cửa sổ. So riêng USB và Wi-Fi. Giữ cùng thiết bị, game, cảnh, mức pin, độ sáng, màn hình và GPU. Công cụ không xác minh được các điều kiện này. Khi tệp chia đoạn, xem từng đoạn bằng session-summary hoặc đo lại từ đầu trong một phiên cố định.

Đọc candidateMinusBaseline cho FPS trung bình, p10 và chênh lệch điểm phần trăm khung bị bỏ. Không trừ p95 hoặc p99 cộng dồn để suy ra độ trễ từng đoạn. Ghi độc lập thời gian từ chuột tới ghi socket và đo bấm đến hình. Không dùng FPS chiếu làm FPS game.

# Kiểm tra lia sau khoảng nghỉ từ v1.45.0

Chạy Tests và Tests --cfg với bản sao dữ liệu riêng. BurstAimChecks.CheckResume phát 24 mẫu đều, nghỉ rồi so 16 mẫu X hoặc Y khi giữ di chuyển chéo, bắn và ngắm. Đối chiếu nhóm 8 và 16 có hoặc thiếu dấu nhóm với mẫu đều, bao gồm hai phía ngưỡng 16/120 giây. Không cộng khoảng nghỉ vào tốc độ chuột. Bài này khác với cú lia khi chưa có nhịp đo trước.

Trên bản sao CFG 800 DPI, X 1,30 và Y 1,14, đợt phát triển v1.45.0 thử mở rộng 7 chế độ, 13 khoảng nghỉ 20–501 ms, 5 tần số 125–8.000 Hz, 3 cỡ nhóm, 2 trục, 7 biên độ, có và không dấu nhóm. Nhịp gửi 120 Hz, tọa độ 1920×1080. Còn 0/38.220 cặp lệch trên 1 px sau khi nghỉ so với 7.357 ở v1.44.0. Tập riêng 41.160 cặp chưa có lịch sử nhịp vẫn còn 2.600 cặp lệch trên 1 px, tối đa 35 px. Không suy ra tần suất lỗi, độ trễ hay góc quay trong game.

# Dựng, sửa lỗi và đo hiệu năng

## Lia tâm từ v1.41.0

Chạy Tests và --cfg với bộ phím FPS. CheckFlicks thử X và Y, 1.000 Hz, 120 lần gửi mỗi giây, 32 mẫu, nhóm 8, 16, 32 có hoặc không đánh dấu. Kiểm tra quãng lia tăng theo 4, 7, 8, 9, 10 đơn vị trên lưới 1920×1080. Giữ W+D và cả hai nút chuột. Kiểm tra nhả sạch và các biên đổi chiều, nhấn nút, đổi DPI.

Đối chứng mô phỏng với bản sao CFG, 800 DPI, X 1,30 và Y 1,14. Trên cùng ma trận 41.160 cặp của v1.37.0, 2.600 cặp lệch quá 1 px, trước đây là 3.120. Sai số lớn nhất 35 px ở Precision 125 Hz với nhóm không đánh dấu, trước đây tối đa 62 px. Ước lượng ban đầu có thể quá nhanh cho chuột chậm. Dùng Raw hoặc Competitive nếu ưu tiên quãng lia ít phụ thuộc thời gian. Chưa đo góc camera trong game hay trễ bấm đến hình.

Với USB Auto, tắt Smart FPS và lịch sử rồi thử hạ ba bước. Phục hồi từng nấc trần, sau đó mới tăng kích thước. Mẫu pin lỗi hoặc cũ hơn 20 giây phải ngăn tăng tải. Khi RTT tốt cách nhau 56–75 giây chỉ cho xác nhận trong 10 giây. Mất phép đo, thiếu tiêu điểm, đang khóa chuột hoặc giao tranh đều phải chặn tăng chất lượng.

Kiểm tra thủ công ba phút có thể khởi động trước khi khóa chuột. Nếu thay DPI, nhịp, cấu hình hoặc thế hệ đo sau lần khóa đầu, kiểm tra chỉ giữ kết quả video. Mỗi mốc lịch sử dài xác nhận riêng thời gian nhận 120 báo cáo liên tục. Chú ý phiên cũ thiếu thời gian từng mốc vẫn đọc được nhưng không dùng để kết luận đủ giờ.

Kiểm tra chuột v1.37.0 bằng bản sao CFG cá nhân, X 1,30 Y 1,14, 800 DPI, W+D và hai nút chuột. So vị trí cuối từ gói chạm 1920×1080 ở nhịp giả lập 120 Hz. Có 15 kiểu lia, 7 chế độ, 125–8.000 Hz, 8–64 mẫu, có và không đánh dấu nhóm. So với v1.36.0, số cặp lệch trên 1 px giảm từ 6.978 xuống 3.120 trong 41.160 cặp. Precision vẫn có trường hợp lệch 62 px ở đợt ngắn thiếu thời gian. Chọn Raw hoặc Competitive để tránh phụ thuộc ước lượng tốc độ. Đây là thử nghiệm phần mềm, chưa đo cảm giác tay, độ trễ Android hay FPS game.

Khi thử lỗi lưu, mở tệp JSON của hồ sơ thử ở chế độ chỉ chia sẻ đọc. Lưu và Ctrl+S phải giữ mốc hoàn nguyên, không làm lẫn hai máy. Mở khóa, bấm Lưu và đọc lại từ đĩa. Nếu vẫn lỗi, xuất JSON trước khi thoát. Bản nháp trong RAM mất khi tiến trình dừng đột ngột.

## Hồi quy v1.32.1 đến v1.36.0

- Chạy scripts/check.ps1. Với scripts/test-recovery.ps1, giữ khóa xóa qua hai lần xác nhận, thử nối sai, hỏng bằng chứng và có tệp người dùng. Xác nhận tệp riêng được giữ. Phục hồi USB 960, 1280, 2400 px sau khi giảm đồng thời FPS và cạnh dài.
- Dùng Tests với --cfg. So bước 1 và 2 xen kẽ, hai trục, có hoặc thiếu dấu cụm, bốn chế độ chuột ở 125–8.000 Hz, giữ bốn điểm. Thử đảo chiều và hai thứ tự nhả. Ghi rõ nếu chỉ dùng kênh ghi trên PC.
- Wi-Fi đủ sáu chế độ. Trở về 60 → 90 → 120 sau các cửa sổ mới. Từ 30 thử 45 trước. Giữ trần đặt tay, không tăng giữa giao tranh. Đặt lại từng đường truyền khi dùng chung bộ phím.
- So Gốc và Super Sharp khi cùng hoặc đổi game, Hz Android và PC, màn hình, nhiệt độ, kích thước. Mất điều kiện giữa lượt phải ngừng kết luận. Tắt phép đo thì ngừng kiểm tra bổ sung.
- Kiểm tra hiệu năng cần đủ 180 khoảng báo cáo, kể cả lúc giao diện bận. Kiểm tra biên 171 và 189 giây, đổi luồng, đổi màn hình, thiếu khoảng dựng, mất nhịp và cửa sổ 49.500 lần ghi. Đối chứng thật theo [DEVICE-TEST](DEVICE-TEST.md), ghi riêng số lần mở lại, p99 khung PC và p99 ghi lệnh.

## Hồi quy v1.28.1 đến v1.32.0

- Trên Windows, chạy `scripts/test-recovery.ps1`. Sau xác nhận WPF, khóa xóa pending.bin phải gây lỗi chia sẻ 32 và lần dọn tiếp chỉ giữ bản mới. Nhật ký sai, tệp sửa và cập nhật ngắt trước xác nhận là các ca riêng.
- Chạy `dotnet run --project Tests -c Release` và thêm `-- --cfg <đường-dẫn>` với bản sao CFG được phép dùng. Với W+D, phải bắn, trái ngắm, lia riêng mỗi trục 32 báo cáo. Thử 125–8.000 Hz với các khoảng đọc 0, 1, 49, 50, 51, 80 µs trong cụm 8. So với giao đều ở cùng tần số, mục tiêu chênh tối đa 1 px trong bài thử này. Xác minh không kẹt ngón. Không coi tọa độ lệnh là góc quay đo trong game.
- USB Auto phải thử lại được từng mức đã hạ kể cả khi lần thử tăng FPS có bitrate khác. Chặn khi còn thao tác, nóng, cấu hình thủ công hoặc sau khi đã thử lỗi. Với Wi-Fi, xen một đợt ghi chậm rồi năm lần ghi nhanh. Chỉ tính khoảng mới đủ 30 mẫu. Thử nghẽn liên tục và vòng đệm đầy.
- Khi so GPU 120 mẫu, thử khoảng 0,01 và 1,95 giây, đổi màu, mức lọc, bộ giải mã hoặc chia đôi. Từ chối các lượt đó. Cả hai biên 114 giây và 126 giây đều hợp lệ khi từng báo cáo cách nhau 0,5–1,5 giây.
- Xuất CFG với hai nút, camera và tăng tốc riêng. Kiểm tra cảnh báo dù giữ đủ hai nút. Xuất kèm JSON hai lần cùng tên, xác minh cả hai file và cấu hình gốc. Khởi động WPF thử trong thư mục cách ly.
- GitHub Actions dựng thêm engine và WPF từ v1.32.0. Chạy đầy đủ `scripts/check.ps1` trên desktop tương tác để kiểm tra thêm D3D11, focus, trình phát và đường truyền mô phỏng.

Từ v1.28.0, so sánh A/B dùng 61 mốc để bao đủ 60 khoảng báo cáo. Thời lượng toàn lượt phải từ 57 đến 63 giây. Mỗi khoảng từ 0,5 đến 1,5 giây. Đánh dấu bộ đếm ghi bốn điểm ở lúc nhận dòng FPS, trước khi WPF xử lý. Kiểm tra nhóm dồn, ngắt luồng, thay đổi cấu hình và mẫu đã ra khỏi bộ đệm. Chi tiết vẫn ghi tách biệt độ trễ trên PC và thời gian tới hình do camera ngoài đo.

Giữ cùng GPU, bộ giải mã và kích thước khung hiển thị trong một cặp so sánh bộ lọc. Tắt chia đôi. Nếu trạng thái dựng hình vẫn ở kích thước gốc, chỉ thay công tắc ép kích thước gốc sẽ không tạo ra hai hiệu ứng khác nhau. Trong cùng clip camera, thử hai phản hồi khác nhau cho cùng một khung bấm, sau đó thử lặp khung phản hồi. Cả hai phải bị từ chối. Cho phép trùng số khung ở hai clip độc lập ngăn bằng dấu |.

Phục hồi video từ v1.27.0. Kiểm tra mốc 30, 31, 90 và 180 giây. Một lần ghi mới không kéo dài tuổi của mẫu cũ. Thử quá tải ở USB Auto, chờ đủ 90 giây ổn định và nghỉ điều khiển. Thử từng bước 960 → 1280 → 1600 nếu đúng là các mức vừa bị giảm. Kiểm tra giới hạn thủ công, lỗi mở mức mới và không tăng lại sau khi quay về mức an toàn. Wi-Fi dùng điều kiện riêng về RTT.

Từ v1.25.0, BurstAimChecks thử thêm sáu lịch nhóm chuột không đều, 2.000 lần dịch một đơn vị theo từng trục, trong lúc đi chéo, bắn và ngắm. Kiểm tra sai lệch dưới hoặc bằng 1% trên tọa độ liên tục. Chạy thêm Tests --cfg để xem quãng sau làm tròn trên lưới 1920×1080. Số liệu mô phỏng không đo độ trễ tới hình.

## Hồi quy v1.20.1 đến v1.24.0

- Chạy `pwsh -NoProfile -File scripts/check-core.ps1`. Trên Windows, lệnh gọi riêng `scripts/test-recovery.ps1` để chạy WindowsTests với DPAPI của tài khoản hiện tại. Không dùng khóa phát hành, GPU hoặc điện thoại. `scripts/check.ps1` kiểm tra thêm dừng tiến trình, khôi phục tệp ứng dụng và mở WPF trong thư mục cách ly. Chạy trên desktop tương tác có GPU. Nếu báo lỗi focus, kiểm tra xem hộp thoại hệ thống có chiếm tiêu điểm hay không, rồi chạy lại đầy đủ. Không bỏ điều kiện foreground.
- `Tests/BurstAimChecks.cs` so đọc đều và dồn 8 gói với nhịp chuột giả lập 125–8.000 Hz. Thử thêm X/Y trên bản sao CFG bằng `dotnet run --project Tests -c Release --no-build -- --cfg "<đường dẫn>"`. Khi chọn xuất CFG, đối chiếu từng mục bị bỏ qua. Xuất và nhập JSON để kiểm tra đầy đủ.
- Đo tách bạch từng cặp. Đổi USB sang Wi-Fi khi giữ mức lọc và màn hình, hoặc giữ kết nối và đổi mức lọc GPU. Mỗi bên cần 60 mẫu liên tiếp, ít nhất 48 mẫu có từ 20 khung được dựng. Giữ nguyên game, cảnh, trần FPS, bitrate, độ phân giải, codec và thiết lập chuột. Chỉ so p99 khi mỗi bên có 100 lần ghi hợp lệ. Chỉ số p10 tính trên số khung từng giây. Phải ghi thêm nhiệt và thời lượng khi công bố.
- Kiểm tra chéo nhịp lia khi giữ bốn điểm. Mốc 6 ms trước đổi và 3 ms sau đổi phải cho 3 ms ở phần hiện tại. Đổi màn hình, game, Hz, chế độ lọc trong lượt phải yêu cầu lấy lại. Kiểm tra cả hai chiều B trừ A, phát hiện trùng cặp khung trong một clip, cho phép đánh số lại ở clip sau dấu |. Giữ đo tự động ở trạng thái người dùng đã chọn.

## Sau v1.16.0 · Hồi quy trước khi phát hành

1. Đo ở 60 Hz rồi mở phiên sau khi Android báo 90/120 Hz. Thử chiều ngược lại và khi không rõ Hz. Giữ trần đặt tay. Đổi Auto FPS, áp dụng FPS hai lần, lưu, mở lại rồi hoàn tác. Kiểm tra cả bật và tắt.
2. Dùng lịch sử USB Thi đấu 24 Mbps và đối chứng bằng các phiên 30 Mbps. Kiểm tra cả bật lẫn tắt Super Sharp. Xác minh đệm, bộ giải mã, bitrate sau khi chọn mức nhẹ hơn và khi tắt Auto FPS.
3. Trên Wi-Fi, duyệt 240 Hz rồi nhả ngắm, tiếp tục lia thường. Thử p95 hoặc p99 xấu đi và đối chứng bằng lượt ổn định. Không hạ chỉ vì ngừng ngắm. Không đổi nhịp cho tới khi khóa lại.
4. Kiểm tra màn hình phụ thiếu ID ở cả hai thứ tự. Thử 118/119/120 Hz cho ngưỡng và cảnh báo. Ở bảng A/B 60 mẫu, kiểm tra cùng đường truyền, Hz Android thiếu hoặc khác, đúng 20 phút và quá giới hạn, cả hai thứ tự kết nối.

## v1.16.0 · Đối chứng điều khiển và đường truyền

1. Chạy `pwsh -NoProfile -File scripts/check-core.ps1` và `dotnet run --project Tests -c Release --no-build -- --cfg "<đường dẫn CFG>"`. Với bộ có đủ WASD, ngắm, lia và nút bắn tương thích, đọc kết quả `CFG Custom XY` và `CFG split X/Y`. Kiểm tra từng nhịp 120/240 Hz, 800/1600/3200 DPI và các chiều rộng 1920/2340/2400. Không dùng các số này để công bố độ trễ thật.
2. Chạy `pwsh -NoProfile -File scripts/integration.ps1 -WifiOnly` để thử đường ghi socket bốn điểm trên cầu nối giả lập. Chạy đầy đủ `scripts/check.ps1` trước khi phát hành. Kiểm tra các trường hợp hủy đo, mất focus, khóa lại, nhịp thủ công, thiếu mẫu, nhịp thấp, p95/p99 tăng, nghẽn, nhiệt và tắt từng quyền riêng.
3. Chạy thêm [quy trình thiết bị thật](DEVICE-TEST.md) khi có điện thoại. Đổi giữa USB và Wi-Fi, thử hồ sơ riêng, hồ sơ dùng chung và một điện thoại khác cùng model. Kiểm tra lại đường truyền, nhiệt độ, kích thước, đệm, tần số và giới hạn 20 phút. Ghi riêng các kết quả đã quan sát với kết quả còn thiếu.

## v1.14.0 · Kiểm tra màn hình

Kiểm tra các bản ghi DisplayInfo và DisplayDeviceInfo cùng dòng, xuống dòng, đổi thứ tự màn hình và bản ghi bị cắt. Chỉ chọn mode của màn hình mặc định. Không coi renderFrameRate là tần số vật lý. Với trần Auto, đọc lại khi bắt đầu phiên kể cả lúc chưa biết Hz. Khi hết thời gian hoặc mất dữ liệu, giữ thông tin hợp lệ lúc kết nối. Xem ghi chú ở Theo dõi. Không gọi ADB theo từng khung hình.

## v1.13.0 · Mức Wi-Fi

Đối chiếu 5 chế độ với trần 30/45/60/90/120 từ màn hình Android, giới hạn PC và trần đã học. Cùng trần thấp cần cùng mức video. So lúc khởi động nóng với nhánh hạ nhiệt giữa phiên. Giữ giới hạn nhẹ hơn khi đã giảm tải vì mạng. Kiểm tra riêng các trường đặt tay, kích thước gốc và ghi hình.

## v1.12.1 · X/Y và quyền lưu

Với Custom, tăng tốc 25%, tách trục bật, thử từng trường hợp chỉ bù X, chỉ bù Y và bù cả hai. Giữ W+D, bắn, ngắm. So tổng dịch chuyển trục chậm với khi thêm chuyển động nhanh vuông góc. Kiểm tra 120 và 240 Hz, DPI 800/1600/3200. Trục chưa nhập đường cong vẫn phải tính tăng tốc riêng. Giữ hành vi cũ khi tắt tách trục.

Thử cả tám tổ hợp lịch sử USB, Wi-Fi và Auto FPS. Tối ưu FPS, tắt lịch sử, lưu, mở lại và hoàn tác. Giữ đúng lựa chọn vừa đặt.

## v1.12.0 · Kiểm tra nhanh và kiểm tra toàn bộ

`pwsh -File scripts/check-core.ps1` dựng Tests cùng Core bằng .NET 10, coi cảnh báo là lỗi, chạy bộ thử và kiểm tra trường hợp cấu hình ký Setup sai trên Windows. GitHub Actions chạy cùng lệnh cho mỗi lần đẩy lên main hoặc mở và cập nhật pull request. Tệp quy trình ở `.github/workflows/core.yml`. Máy chạy CI chỉ cần quyền đọc, không cần tệp người dùng, Android hay khóa ký.

`scripts/check.ps1` và `scripts/package.ps1` vẫn kiểm tra WPF, GPU, tích hợp trình phát và gói trên Windows x64. Chạy thêm CFG riêng khi được cung cấp. `Tests/ConfigCommands.cs` xử lý --cfg và --lookup. `Tests/UpdateCommands.cs` kiểm tra bản tải xuống và thử nâng cấp. Lệnh sai hoặc thiếu tham số phải trả mã lỗi. Xem [đối chứng Android](DEVICE-TEST.md) để phân biệt mục tiêu với kết quả đo.

## v1.11.0 · Chế độ chơi

- Thử ba lựa chọn trên USB và Wi-Fi, so dự kiến với Plan sau ForPlay, pin nóng và trần đã học. Thử giá trị tay và kiểm tra nhãn Tùy chỉnh.
- Trước khi chọn, sửa một điểm chạm chưa lưu. Đổi ba chế độ, đổi âm thanh, hoàn tác video. Xác nhận giữ điểm chạm và âm thanh. Chuyển hồ sơ không được mang hoàn tác qua máy mới.
- Chọn UHID hoặc ghi MKV để kiểm tra trạng thái khóa. Bắt đầu chiếu dùng thiết lập lưu. Chơi FPS có cấu hình tạm riêng.

## Kiểm tra trần và tần số từ v1.9.0

Thử kết quả đọc màn hình có mode 60 Hz và danh sách hỗ trợ 60/120 Hz. Auto phải chọn tối đa 60 tại thời điểm đọc. Xác nhận riêng mode 90, 119,88, màn hình phụ, thiếu dữ liệu và trần tay. Xem Theo dõi để so trần với FPS trình phát. Thử nhiệt 43, 44, mất cảm biến rồi 45 °C, chỉ báo một lần. Sau khi về 41 °C, lần tiếp theo lên 43 °C phải báo lại. Giữ nguyên trần đặt tay.

Từ v1.8.1, thử mất khung trước và sau lần đo Wi-Fi thứ hai ở mức 1280 px / 12 Mbps, hai chế độ Thi đấu. So Chơi FPS với tạo bản FPS từ CFG đã ghép. Xác nhận nhịp chuột, chế độ và lựa chọn tắt lưu lịch sử không đổi.

## Các ca bổ sung từ v1.4.1 đến v1.8.0

- CameraChecks thử chuột 125–8.000 Hz, hướng đảo liên tiếp, đối chiếu từng trục và sai số điểm ảnh. ResponseChecks kiểm tra ba mốc vận tốc, nhận DPI, giới hạn hệ số và lưu JSON. ReserveChecks thử các thứ tự vào trận, đảo hai chuột và giữ nhóm phụ. Với CFG tương thích, chạy đủ 10.000 lượt Classic, 10.000 Competitive và 80.000 Adaptive. Kiểm tra thứ tự nhấn nhả, số ID, không dính ngón và không mất quãng lia.
- CheckImportedAxes nạp lại bản FPS nhanh, giữ đồng thời cần, bắn và ngắm, lia chéo với hai trục đổi chiều khác nhịp. So quãng dịch tích lũy theo công thức độ nhạy của chương trình với pixel nguyên của tiếp điểm sau mỗi lần gửi. Chạy 42 tổ hợp gồm ba chiều ảnh, bảy tần số chuột và hai nhịp xử lý. Sai số này chỉ kiểm tra tạo lệnh trên PC. Tương quan với góc quay trong game cần đối chứng riêng.
- FrameGuardChecks thử hai nửa 12 mẫu USB, bỏ ít nhất 2% và dưới 5% khung kèm tải PC cao ở ít nhất năm mẫu mỗi nửa, gồm mẫu cuối. Kiểm tra Auto, lựa chọn tay, nhiệt, khởi động lỗi và không đổi lúc bận. Wi-Fi cần hai lượt RTT và năm mẫu liên tiếp bỏ từ 5% trong luồng 100–130 khung/giây, còn dư CPU/GPU. Thử giảm xuống 960 px, phục hồi, lỗi lúc mở và quay lui khi thử tăng không thành công.
- VideoComparisonChecks phân biệt lỗi mạng với khung nộp chậm tại PC. Thử hai khoảng có ít nhất sáu lần trễ mỗi khoảng và ba khoảng có ít nhất ba lần trễ mỗi khoảng. Mỗi khoảng xấp xỉ một giây. Cần kèm chi phí bộ lọc cao để tự hạ mức. Thử trực tiếp khi tắt bộ lọc và khi tắt bảo vệ.
- Đối chứng trên điện thoại theo [quy trình thiết bị](DEVICE-TEST.md). Cùng điện thoại, game, cảnh, HUD, DPI, codec, bitrate, kích thước và thời lượng. Thử riêng USB và Wi-Fi, Gốc và Super Sharp. Ghi FPS hiển thị, p99 thời gian khung, khung bỏ, số lần đặt lại camera và p95 phản hồi đổi màu. Ghi lại cả những lúc mở lại luồng. Không gộp mẫu sau khi đổi cấu hình vào mức cũ.

## Kiểm tra bộ phím CFG từ v1.4.0

Chạy `dotnet run --project Tests -c Release -- --cfg <đường-dẫn-CFG>` với cấu hình đã được phép thử. Dùng tệp có D-pad, Pan liên kết chuột trái và Tap chuột phải ở hai vị trí khác nhau để chạy đầy đủ. Bài so sánh chạy 180 giây mô phỏng ở 1920×1080, 2340×1080 và 2400×1080. Giữ nguyên vai trò chuột, độ nhạy và thông số D-pad, so điểm gốc Classic với vùng cân bằng Adaptive. Hai lượt dài 7.200 giây mô phỏng, 1.000 gói mỗi giây, xử lý 120 Hz, kiểm tra ID của ba ngón giữ và ngón lia độc lập khi đảo hướng. Không quy đổi số lần nhấc ngón thành FPS hay độ trễ.

Có thể chạy bản dựng bằng `BDuongStacks.exe --smoke <thư-mục-tạm> --cfg <đường-dẫn-CFG>` để thử giao diện nhập, xem ảnh review-grouped.png và kiểm tra vai trò bắn ngắm qua ba lần đổi. Nếu có D-pad và hai điểm chuột phù hợp, thử mở lại bản nhập trong FPS Competitive, so vị trí nút, vai trò, XY, camera, nhịp chạm và giữ chỗ. Xem competitive-cfg.png cho bộ phím thật. Ảnh competitive.png và speed-fit.png dùng số liệu minh họa. Lưu ảnh và dữ liệu cá nhân trong thư mục cục bộ được Git bỏ qua. Không đưa chúng vào release. Tránh chạy hai lượt thử giao diện cùng lúc vì phép thử lấy tiêu điểm cần cửa sổ riêng.

## Wi-Fi từ v0.102.0

Trong `Tests/WirelessCombat.cs`, thử xen kẽ hai và ba khung bị bỏ, hai đợt RTT xấu và PC còn dư tải. Đợi 12 báo cáo liên tiếp từ 112 đến 125 FPS, không bỏ khung, tải PC thấp và không tắc đường chạm trước khi cho phép phục hồi ở trần 120. Kiểm tra khi ngừng đo, chuyển cảnh hoặc đổi mạng. Trong bài JVM riêng, ba khoảng PTS liền nhau dài hơn năm chu kỳ cũng làm lượt thử thất bại dù p99 đạt. Chưa có bằng chứng về MediaCodec thực trên Android. Bản phát hành giữ scrcpy chính thức.

## Kiểm tra Wi-Fi và Super Sharp 2.6

- Tắt lịch sử Wi-Fi rồi thử phiên Gốc. Bật riêng lịch sử, giữ tắt đo khứ hồi và chơi trên một mạng đã nhận diện. Phải có thể xem và xóa lượt theo game mà không ảnh hưởng thư mục USB. Khi đổi mạng, không được lấy phiên cũ để tư vấn nhịp lia.
- Chạy `scripts/test-sharp.ps1` với cả NIS và Lite, kiểm tra dòng Steps, Speckle và Lattice. Các tổng sai khác RGB của ảnh thử là chỉ báo mức bổ sung tương phản. Không quy đổi thành chất lượng thị giác hay FPS. Dùng thêm `-Switches` và `-Soak` để thử trả tài nguyên và thời gian lọc.
- Vào GPU khi đang chiếu. Bật so FPS, đợi đủ từng mức, đổi nút trên thanh chiếu. Đổi cỡ giữa chừng phải hủy cặp. Thử lại với thứ tự ngược. Kiểm tra khi tắt thống kê, đổi game, dừng và kết nối lại. Lặp đủ 15 và 30 phút trên từng đường truyền với cả bốn điểm giữ.

## Chuột 4.0 và chuyển cửa sổ

Kiểm tra trong khu tập. Đi W+D, giữ bắn và ngắm, lia hình chữ L rồi trả tâm, đổi sang W+A, chuyển cửa sổ giữa lúc kéo. Khi quay lại phải không còn ngón giữ, không tự lặp nút. Thử thứ tự ngắm trước và bắn trước. Đối chiếu Raw → ghi socket PC p95 và p99 với cùng thiết bị, DPI và bộ phím. TrackingChecks cấp các gói giả lập trong một nhịp ở bốn tần số, không đo được độ trễ phần cứng. Trên Windows thử thêm chuột thật 500, 1.000, 2.000 và 4.000 Hz.

## Theo dõi bốn điểm từ v0.96.0

1. Nếu cần so kết quả chơi, bật lịch sử chơi rồi dùng USB, giữ hình gốc và điều khiển bằng bộ phím. Giữ hai hướng WASD, bắn, ngắm rồi lia liên tục trong khu tập. Tích lũy ít nhất 100 mẫu lia lúc giữ đủ vai trò. Đổi game, bộ phím hoặc đổi cấu hình giữa lượt thì thử lại. Chỉ lưu phân vị thời gian trong từng đoạn, không lưu chuỗi thao tác. Tắt lịch sử để bỏ qua bước này.
2. Trong **Tối ưu chơi game**, xem phần **Khi giữ bốn điểm chạm**. Chỉ đối chiếu lịch sử tối đa 30 ngày khớp game, máy, màn hình, cấu hình hình gốc, cỡ ảnh, âm thanh, bộ phím và chế độ xử lý chuột. Các mốc 15, 30, 60 phút đến từ lúc chơi, tách khỏi ba lượt đo video chỉ đọc. Wi-Fi xem F1 trong phiên hiện tại. Không lấy số USB áp cho Wi-Fi.
3. Thử hai phiên độc lập ở nhịp hiện tại và hai phiên ở nhịp khác, cùng cảnh và cùng thiết bị. Chỉ gợi ý khi cả hai lượt cải thiện p95 tổng theo MousePolicy, không làm xấu p95 và p99 bốn điểm, đủ mẫu và giữ ổn định video. Lịch sử cũ thiếu nhóm bốn điểm không được dùng để đưa ra gợi ý này. Học nhịp đã bật trước đó vẫn áp dụng chính sách riêng, có thêm điều kiện loại nếu hai nhịp không đủ số đo bốn điểm để so với mốc đã có.
4. Chuột tới ghi socket đo tại PC. Đường X/Y 120 và 240 Hz là mô phỏng cùng DPI và cự ly. Muốn biết độ trễ tới hình phải đo riêng trên thiết bị. Đổi game hoặc mạng trước khi Áp dụng phải làm mất kết quả cũ. Kiểm tra Hoàn tác giữ nguyên các tùy chỉnh không liên quan.
5. Chạy `scripts/check.ps1` để kiểm tra trường hợp thiếu mẫu, lệch cấu hình, hai đoạn cùng phiên, nhiệt quá cao và trường hợp p95 chung tốt hơn nhưng p99 bốn điểm tăng. Ảnh `play-evidence.png` từ kịch bản kiểm tra giao diện dùng dữ liệu mẫu.

## Đối chiếu đường truyền từ v0.94.0

- **Thi đấu nhẹ** cho Wi-Fi đặt cạnh dài 960 px, 10 Mbps và đệm video 0 ms ở trần 120 hoặc 90 nếu đủ điều kiện. Ảnh nhỏ làm giảm chi tiết. So với Thi đấu 1280 px trên cùng cảnh. Kiểm tra mức Auto và cố định 120, cả khi tắt tự đo. Giữ riêng tùy chọn USB.
- Ở 120 FPS, hai cửa sổ liên tiếp mỗi cửa sổ 8 mẫu có ít nhất 4 mẫu bỏ 2 đến dưới 5% khung chỉ được gợi ý giảm nhẹ bitrate khi cả hai phép đo khứ hồi còn mới đều xấu, PC còn dư tải và mẫu cuối vẫn mất khung. Xác nhận không đổi cấu hình khi đang giữ phím, khi tải lọc GPU cao hoặc mất thông tin tải. Đây là số khung bị bỏ ở trình phát.
- Để so USB và Wi-Fi, chủ động tối ưu cùng game hai lần trong 20 phút, dùng cùng máy, cảnh, trần FPS, kích thước, codec, GPU, bộ lọc, đệm và bitrate. Chỉ hiển thị chênh lệch khi hai lượt tương thích. Đối chiếu theo mẫu máy, không xác thực rằng hai kết nối thuộc cùng một điện thoại. Không lưu cặp kết quả ra đĩa. Khi giữ bốn điểm, đối chiếu p99 từng khâu nếu tổng p99 cục bộ vượt hai nhịp. Không cộng các phân vị.
- Thử nghiệm bitrate A/B/A riêng kiểm tra thêm 10 → 8 → 10 và 12 → 9,6 → 12 Mbps với bộ mã hóa mô phỏng. Thử lại trên thiết bị trước khi cân nhắc tích hợp. Bản phát hành vẫn dùng máy chủ scrcpy chính thức.

## Bài kiểm tra từ v0.92.0

- Mở FPS Competitive → Thử đường lia → Đảo chéo liên tục. So 120 và 240 Hz ở cùng DPI, tần số chuột và tỉ lệ màn hình. Độ lệch X/Y là tổng chênh lệch MOVE đã lượng tử hóa trên lưới cao 1080 px, bỏ qua lần nhấc ngón đặt lại. Phép thử mô phỏng giữ hai hướng cùng lúc và hai nút chuột. Với gia tốc hoặc chuyển độ nhạy lúc vào ngắm, quãng đi và về có thể khác nhau.
- Trên máy thật, lặp lại cùng cảnh qua Wi-Fi với Thi đấu (1280 px, 14 Mbps) và Thi đấu HD (1600 px, 18 Mbps) ở trần 120, cùng đệm video 0 ms. Giữ codec và GPU cố định. Kiểm tra chiều ảnh, bitrate yêu cầu và trần đã áp dụng vì thiết bị và mạng có thể giới hạn cấu hình. Đo thêm qua USB làm đối chứng. Không suy độ trễ thao tác từ RTT.
- Với Super Sharp 2.4, so bộ lọc tắt, bật rồi tắt lại. Giữ nguyên cảnh chuyển động. Xem cả số khung bỏ, FPS trung bình, p10, p99 dựng và chuỗi khung chậm nhất. Mức cơ bản dùng trung bình ≥115, p10 ≥110, bỏ dưới 1% và p99 ≤16.667 µs. Mức dư địa cần thêm p10 ≥112, bỏ dưới 0,5% và dưới ba khoảng liên tiếp dài hơn 12,5 ms. Cả hai cần trần 120 và hai màn hình báo từ 120 Hz. Kiểm tra hiển thị thiếu mẫu, từ chối kết quả cũ khi đổi mạng và không tự áp dụng.
- Chạy `scripts/test-sharp.ps1 -Soak` với bảo vệ chi tiết bật. So tắt/bật NIS và Lite bằng `-Switches`. Ghi rõ ảnh mẫu và kích thước đầu vào, độ phóng, GPU, số mẫu và chế độ. Bài thử không có đường truyền điện thoại. Trong thử nghiệm bitrate riêng, kiểm tra cả dừng sớm và lỗi ghi ở từng lượt. Không đưa bộ mã hóa thí nghiệm vào ứng dụng.

Từ v0.86.0 dùng thêm kịch bản tụt nhịp, nén dồn và đối chứng có gián đoạn trong bài đổi bitrate tách riêng. Đo p99 và khoảng dài nhất giữa hai PTS trong mỗi lượt 8 giây. Từ chối khi một khoảng vượt bốn chu kỳ trung bình của lượt gốc nhanh hơn hoặc p99 sau giảm lớn hơn cả hai chu kỳ và 1,25 lần p99 tệ hơn của hai lượt gốc. Bộ nhớ cố định tối đa 2.048 khoảng mỗi lượt. Đây là số từ bộ mã hóa mô phỏng. Không ghép công cụ thử vào bản phát hành hay thay giao thức điều khiển.

Từ v0.82.0 bài thử bitrate kiểm tra cả số byte theo thời gian PTS lẫn FPS của hai lượt gốc và một lượt giảm. Từ chối nếu hai lượt gốc không ổn định, bitrate không xuống đủ 10%, giảm quá mức, FPS tụt quá 5% hoặc PTS trùng/nhảy. Kiểm tra giả lập không chứng minh codec trên Android sẽ phản ứng như vậy. Tiếp tục dùng bản scrcpy chính thức khi phát hành.

## Nút Tối ưu chơi game

Chạy scripts/check.ps1. Kiểm tra đề xuất chưa thay hồ sơ, áp dụng và hoàn tác với điện thoại mô phỏng. Trên Android thật thử riêng USB và Wi-Fi, đổi game giữa lượt, hủy đo, đổi GPU, thay phím trước khi lưu và thử lại sau 5 phút. Kiểm tra không áp dụng đề xuất cũ. Không bật tự đo hoặc lịch sử để bù mẫu thiếu. Xem docs/FPS.md.

Chỉ số hình trong lượt có lọc là sàng lọc ngắn. Từ v0.84.0 mục tiêu 120 cần trần 120, cả hai màn hình báo ít nhất 120 Hz, mẫu video dùng được, trung bình từ 115, p10 từ 110, bỏ dưới 1%, ít nhất 100 khoảng dựng và p99 tối đa 16,667 ms. Nếu p99 của lượt lọc vượt hai chu kỳ và cao hơn cả hai đối chứng trên nửa chu kỳ, Tối ưu chơi game dừng trước khi đề xuất. Kiểm tra thêm chi phí GPU p95, nhiệt pin và độ ổn định khi chơi lâu trước khi kết luận. Không suy ra độ trễ đầu cuối từ RTT ADB, shader hay ghi socket.

## Thử đổi bitrate trong luồng từ v0.78.0

Sau setup dùng JDK 17 trở lên chạy `pwsh -File scripts/test-bitrate.ps1`. Có thể thêm `-AndroidJar đường-dẫn-android.jar` để biên dịch riêng BitrateTrial với API Android. Script xác minh SHA-256 nguồn SurfaceEncoder 5.1, xuất hai tệp nguồn thử vào thư mục artifacts riêng, lấy đúng vòng encode đã sửa để chạy 10 lượt trên JVM mô phỏng. Không thay engine, không đẩy lên máy hay mở cổng. Không đưa thư mục thử vào bản cài.

Trong môi trường thử Wi-Fi riêng, thiết kế A/B/A cho ba lượt 8 giây trên cùng encoder. Mốc B đề nghị giảm 20% tới sàn 12 Mbps bằng [MediaCodec.PARAMETER_KEY_VIDEO_BITRATE](https://developer.android.com/reference/android/media/MediaCodec#PARAMETER_KEY_VIDEO_BITRATE). Bỏ thử khi PTS nhảy, cảnh quá ít khung hoặc codec từ chối. Kết quả giả lập chỉ xác nhận thứ tự, đơn vị bps và hoàn trả bộ đệm. Trước khi xem xét tích hợp cần đo bitrate đầu ra, FPS, chất lượng, lỗi codec, khôi phục phiên và độ trễ trên Android thật. Không coi yêu cầu được chấp nhận là đã đổi bitrate.

Từ v0.76.1 dùng `pwsh -File scripts/test-sharp.ps1 -Endurance` sau setup để chạy hai lượt một giờ trong cùng tiến trình. Kiểm tra nhả khung, truy vấn GPU giữa hai lượt và so mức nhớ lúc nóng máy. Bài thử ngắn mặc định cũng thay hai bề mặt NV12 cùng kích thước để kiểm tra pixel và tính liên tục của phép đo. Hồ sơ tối ưu video dùng Auto cũ thiếu GPU đã đo cần đo lại. Thử thêm laptop hai GPU khi có máy.

## Kiểm tra tải kéo dài và Wi-Fi từ v0.66.0

Sau scripts/setup.ps1, chạy `pwsh -NoProfile -File scripts/test-sharp.ps1 -Soak` khi có thể dành 30 phút cho GPU. Mẫu NV12 BT.709 1280×720 phóng lên 1920×1080, nhịp mục tiêu 120 Hz, độ nét 20%, màu FPS Competitive. Bài thử nhả khung mỗi 10 giây và đo bộ nhớ riêng của tiến trình cùng bộ nhớ DXGI local, nonlocal mỗi phút. Giá trị -1 nghĩa là thiếu số đo DXGI. Xem xu hướng sau khi nóng máy và đối chiếu lần chạy khác. Dữ liệu này không chứng minh độ ổn định của điện thoại hoặc giờ chơi thực tế.

Thử độ trễ Wi-Fi với chuyển động bốn điểm, đảo trục và nhả xen kẽ. Kiểm tra sự kiện đầu, cuối và ranh giới nút trong từng gói. Giữ bài thử USB đối chứng. Quyết định giảm sớm bitrate chỉ khi người dùng cho phép đo mạng, kết quả đo gần đây xấu, đường ghi phía PC bị dồn và video bỏ khung liên tiếp. Không khởi động lại video lúc bận, ngoại trừ bảo vệ nhiệt.

Từ v0.64.0 kiểm ba lượt cùng GPU, ứng dụng và môi trường. Không gợi ý khi dữ liệu thiếu, sai GPU hoặc hai lượt gốc dao động. Đề nghị hình gốc nếu lọc làm giảm hơn 2 FPS, p10 giảm hơn 3 FPS, tăng bỏ khung hơn 0,5 điểm phần trăm, p95 khoảng khung tăng hơn 1/4 ngân sách khung so với lượt gốc chậm hơn, hoặc chi phí shader đạt 18% ngân sách. Nếu đang phóng nét và chi phí shader từ 9,6% đến dưới 18%, thử tắt phóng nét. Kiểm thử từ chối lưu khi chuyển game, lưu và hoàn tác trên thiết bị mô phỏng. Không suy diễn hiệu năng điện thoại từ ca này.

Từ v0.62.0 thử Gợi ý FPS trong FPS Competitive. Thời gian chuyển bắn 0–100 ms và ADS 0–250 ms chỉ tác động tới hệ số lia. Nhấn và nhả luôn xử lý ngay. Gợi ý giữ X/Y gốc, DPI, vai trò và tọa độ, đưa Y theo hệ số của X trong các trạng thái bắn và ngắm. Muốn dùng Y riêng, nhập lại các ô Y sau khi chọn gợi ý. Kiểm cả hai thứ tự nhấn, đảo hướng giữa chừng, ADS khi giữ bắn và ngược lại. So p95/p99 chuột đến ghi socket ở cùng nhịp. Chỉ gửi ngay khi đến hạn, từ bộ nhận Raw Input độc lập ở chế độ thi đấu, dưới khóa xử lý chung.

Từ v0.60.0, benchmark thêm FPS Competitive ở hai cỡ nguồn và một ca 720p tắt phóng nét. Kiểm tra cả sáu trang, xác nhận ảnh super-sharp.png có mẫu, giữ đúng lối tắt bộ phím và trang Theo dõi. Xem docs/GPU.md để kiểm tra nhận cấu hình khi đổi game và bảo vệ hai bước.

Từ v0.57.0, chạy thêm `pwsh -File scripts/test-sharp.ps1 -Benchmark` sau build-sharp. Xem [hướng dẫn GPU](GPU.md) để đọc đúng các số đo tổng hợp. Kiểm tra super-sharp.png ở thư mục smoke mới, cả ba lượt chỉ đọc của Integration và việc hủy thử thủ công. Không so trực tiếp FPS của các cảnh khác nhau.

Từ v0.55.0 cần chạy lại scripts/setup.ps1 khi lấy mã mới hoặc sửa Native/. Máy kiểm thử phát hành cần D3D11, giải mã H.264 phần cứng thành NV12 và PowerShell 7. scripts/test-sharp.ps1 kiểm tra trực tiếp điểm ảnh và đường bỏ qua trên GPU, scripts/integration.ps1 kiểm tra thông báo từ tiến trình thật với video tổng hợp. Không dùng kết quả này để kết luận về Wi-Fi thật. Khi có máy, so tắt/bật cùng cảnh di chuyển, độ phân giải, codec, bộ đệm và mạng. Ghi FPS, số khung bỏ, p95 thời gian hiển thị, thao tác đến phản hồi và tải GPU.

## Bài thử từ v0.54.0

1. Chạy `pwsh -File scripts/integration.ps1 -WifiOnly` và kiểm tra đủ bốn điểm khi đi chéo, bắn phải, ngắm trái và lia, nhả hết khi kết thúc. Kiểm tra cấu hình ứng dụng cũ không thay thế bộ phím ghim trong phiên Chơi FPS. Bộ thử dài còn giữ đồng thời Space và C. Ca CFG đọc bản sao, không thực thi kịch bản nhập.
2. Trên Android thật, thử Bắt đầu chiếu và Chơi FPS với cùng bộ phím. Kiểm tra vị trí nút trên HUD của game, đổi hướng A/D khi giữ W, nhả lần lượt hai nút chuột theo cả hai thứ tự, thử Alt+Tab và ngắt kết nối. Xác nhận cài đặt video, liên kết cũ và tùy chọn lưu lịch sử sau khi dừng. Thử lại với vai trò đảo và hệ số X/Y riêng. Chỉ bấm Lưu nếu cần giữ bản đã chỉnh.
3. Đo Wi-Fi trước phiên và đo trong phiên là hai tùy chọn độc lập. Khi bật đo trong phiên, nghỉ tay ít nhất ba giây. Có thể vẫn ở chế độ chơi nếu chỉ còn điểm lia đứng yên. Đợi hết thời gian nghỉ giữa hai lần lấy mẫu. Không được mở lại luồng để đổi mức khi còn lia hay đang giữ nút. Tắt đo để thử lại.
4. Trong Theo dõi chọn Thử video, giữ máy mát và cùng một cảnh động qua 6–7 lượt. Kiểm tra nút Dừng đo. Đối chiếu hai lượt 0 ms trước và sau, p10 FPS theo giây, số khung bị bỏ, RTT p95 và nhịp Windows nếu có. Cửa sổ thử dùng Direct3D 11, tắt âm thanh và điều khiển. Thử lại gợi ý khi chơi thật trước khi chọn lâu dài.
5. Ghi model, độ phân giải thực, phiên bản hệ điều hành, game, tần số màn hình, nhiệt độ, thời lượng, codec, giải mã thực, trần FPS, bitrate và loại kết nối. Đo phản hồi bằng Ctrl + Shift + L hoặc camera ngoài. Thời gian đến socket, khứ hồi ADB và nhịp lấy mẫu Windows không cho biết toàn bộ độ trễ từ chuột đến hình.

## Đối chiếu từ v0.50.0

Chạy `pwsh -File scripts/integration.ps1 -WifiOnly` để kiểm tra nhanh mDNS, xác nhận đúng máy sau đổi địa chỉ, ghép đôi và bật/tắt khứ hồi ADB trên bộ giả lập thiết bị thử. Kiểm tra đầy đủ bằng `pwsh -File scripts/check.ps1`. Bộ thử dài gồm 40 tổ hợp 125/500/1.000/4.000/8.000 Hz đầu vào, 60/90/120/240 Hz xử lý và hai cách gán nút bắn. Mỗi tổ hợp dùng dấu thời gian mô phỏng 60 giây. Không dùng tốc độ chạy bộ thử để công bố FPS hoặc độ trễ.

1. Với điện thoại đã cấp quyền, chọn cùng một game, màn chơi, trần FPS, codec, bitrate cố định, kích thước, âm thanh, bộ đệm và màn hình. Giữ máy mát. Thử USB và Wi-Fi theo cả hai thứ tự. Tắt ghi hình. Ghi lại model, bản Android, thời lượng, đường kết nối và điều kiện mạng.
2. Trong Theo dõi, tự chọn đo khứ hồi cho từng đường nếu cần. Dùng bộ phím khi đo Wi-Fi, nhấn F1 để hiện chuột, ngừng thao tác để lấy 31 mẫu một đợt. Đo lại sau ít nhất 30 giây. Khứ hồi ADB có cả thời gian lập lịch trên PC và điện thoại. Đây là tín hiệu tham khảo cho mạng.
3. Kiểm tra W+D, giữ chuột phải bắn, trái ngắm, lia ngang và dọc, thay D bằng A, nhảy, nhả hai nút theo cả hai thứ tự. Thử Alt+Tab, F1, gõ chữ, xoay máy và ngắt kết nối. Kiểm tra không còn ngón khi mất focus. Thử lại khi đảo hai vai chuột.
4. Khi phiên chiếu vẫn chạy, vào Theo dõi → So sánh USB và Wi-Fi → Lấy A. Chuyển kết nối, chờ đủ mẫu rồi Lấy B. Cần 60 mẫu liên tục, ít nhất 48 mẫu đạt tổng 20 khung/giây. So sánh nhận diện điện thoại và ứng dụng tại thời điểm bấm. Người đo giữ cùng cảnh chơi trong cả khoảng. A/B chỉ ở RAM. Xóa A/B hoặc đóng ứng dụng để bỏ.
5. FPS/p10 là số liệu scrcpy. Đối chiếu FPS thật của game riêng trên Android. Thời gian lia bốn ngón là p95 từ chuột đến ghi socket trên PC trong phiên, cần ít nhất 30 mẫu và cùng thiết lập, nhịp lia. Đo từ nút bấm vật lý tới màn hình cần camera tốc độ cao. Thử kéo dài 15, 30, 60 phút để đánh giá nhiệt, chuỗi bỏ khung và ổn định.
6. Nếu tự chọn xuất CSV, chạy `pwsh -File scripts/session-summary.ps1 -Path <tệp.csv>`. Các cột mới tách Wi-Fi, USB và phiên lia khi giữ cả hai nút. Số đo khứ hồi có thể lặp theo khung, không lấy trung bình nhiều p95. Tóm tắt đọc được cả CSV cũ thiếu cột mới. Tệp riêng tư luôn nằm ngoài Git.

Chạy từ thư mục chứa `BDuongStacks.slnx`. Các ví dụ dùng PowerShell 7 trên Windows x64. Kiểm tra mã thoát của lệnh native. `$ErrorActionPreference = 'Stop'` một mình không đảm bảo dừng khi `dotnet`, `git` hoặc một tiến trình `pwsh` con trả lỗi.

## 1. Máy mới và vòng kiểm tra nhanh

~~~powershell
$ErrorActionPreference = 'Stop'
git status -sb
dotnet --list-sdks
dotnet --version
pwsh -File scripts/setup.ps1
if ($LASTEXITCODE) { throw 'Setup failed' }
dotnet build BDuongStacks.slnx -c Release --warnaserror
if ($LASTEXITCODE) { throw 'Build failed' }
dotnet run --project Tests -c Release --no-build
if ($LASTEXITCODE) { throw 'Tests failed' }
$app = Join-Path $PWD 'artifacts/bin/BDuongStacks/release/BDuongStacks.exe'
& ./scripts/smoke.ps1 -AppPath $app
~~~

- SDK 10.0.100 với `latestFeature` theo [global.json](../global.json). Cần .NET Desktop x64 cho EXE phụ thuộc runtime. Dùng `dotnet --list-runtimes` để chẩn đoán. Setup xác minh SHA-256 scrcpy, giải nén vào `.cache`. Lần đầu cần mạng, kể cả restore các gói Windows SDK. Đừng dùng nhầm scrcpy/ADB ngẫu nhiên từ PATH.
- Muốn xem thủ công chạy `dotnet run --project App -c Release --no-build`. Ứng dụng thật có thể đọc hồ sơ người dùng. Dùng smoke hoặc fixture trước nếu chỉ cần nghiệm thu UI. Đóng bản thử trước khi dựng lại.
- `Tests` là chương trình console. Lệnh `dotnet test` riêng lẻ không chứng minh các assertion đã chạy. Đọc số kiểm tra thực tế trong dòng PASS. Không khóa số lượng theo phiên bản cũ.
- Smoke mặc định chạy Free và kiểm tra lần sửa vượt giới hạn, hoàn tác, chọn trần, cấu hình bốn chạm. Dùng `-Edition Pro` với đúng EXE Pro để chạy thêm các kiểm tra nâng cao. Nếu build nhầm phiên bản, script sẽ báo lỗi.
- Ảnh và báo cáo smoke nằm ở `artifacts/smoke-<guid>` của lần vừa chạy. Đọc `error.log` nếu có. Chọn đúng thư mục mới, không dùng ảnh cũ để chứng minh UI mới. Xem `player.png`, `player-medium.png`, `player-small.png`, `playback.png`, `competitive.png`, `lab.png` và các trang liên quan.

## 2. Trước khi đẩy hoặc phát hành

~~~powershell
pwsh -File scripts/check.ps1
if ($LASTEXITCODE) { throw 'Check failed' }
git diff --check
git diff --cached --check
git status -sb
~~~

Từ v0.46.0, `check.ps1` gọi build, kiểm kê, kiểm tra tóm tắt CSV, Tests, smoke và integration cho một bản. Dùng `scripts/package.ps1` để dựng và thử EXE tự chứa. Kiểm tra cửa sổ Wi-Fi ở kích thước nhỏ nhất, ghép mã qua stdin, chọn đúng thiết bị khi có cả USB, hủy, cổng sai, mDNS vắng mặt và từ chối nối lại khi định danh đổi. Các ca này dùng Fixture. Cần thử riêng trên Android thật. Không chạy đồng thời hai bộ integration hoặc nhiều lần package trong cùng checkout. Chúng dùng cửa sổ, tiêu điểm và đường dẫn kết quả chung. Bản chỉ sửa tài liệu vẫn phải kiểm tra khi đẩy vì trình đóng gói sao chép cả `docs`, README và AGENTS.

**Thử tích hợp.** `scripts/integration.ps1` tạo `artifacts/harness-<guid>`, thay ADB bằng Fixture trong bản sao thử có dấu `fixture-only`. Hai ca mặc định 0 và 1. Để desktop tương tác đang mở khóa. Chỉ đưa cửa sổ mô phỏng thuộc harness đang chạy lên trước, tránh gõ hoặc chuyển app khi nó thử focus. Không tác động tới phiên đang dùng của chủ máy. Chạy lại một ca để chẩn đoán bằng `& ./scripts/integration.ps1 -Cases 1` hoặc `-Cases 0`. Xem `Integration/Program.cs` và `bridge.log` trong engine của harness lỗi. Khi đã đổi mã, chạy lại toàn bộ đường kiểm tra liên quan. Không bỏ ca lỗi để đóng gói.

| Phần sửa | Tệp thử nên mở | Dấu hiệu cần thấy |
|---|---|---|
| Kết nối | `ConnectionChecks.cs`, Integration | Không máy, nhiều máy, unauthorized, offline, rút/cắm và không phát lại thao tác |
| Chạm, F1, bắn và ngắm | `FireChecks.cs`, `CombatMatrix.cs`, `FocusChecks.cs`, `TransitionChecks.cs`, `Integration/ModeTests.cs` | Đúng số ngón, cả hai thứ tự nhả, đổi cửa sổ, không kẹt, phím im khi dùng chuột, giữ chuột trái bắn vẫn lia |
| Con trỏ trên điện thoại | `PointerChecks.cs`, `Integration/PointerTests.cs` | Đúng vị trí khi dọc, ngang và khi khung hình nhỏ hơn tấm nền, chạm chờ điện thoại báo lại, F1 gỡ trước ngón đầu tiên, máy không hỗ trợ vẫn có mũi tên Windows |
| X/Y, polling, chia bước | `PacketChecks.cs`, `LookAreaChecks.cs`, `FireChecks.cs` | Không nhảy cần, giữ hướng và quãng, tách chuột, bỏ gói cũ |
| FPS và Auto | `FpsVideoChecks.cs`, `AutoPlaybackChecks.cs`, `AdviceChecks.cs`, `Program.cs` | Không hồi quy cấu hình thủ công, không so nhầm trường hợp, thiếu dữ liệu phải an toàn |
| Header, bộ phím, kính | `App/GlassSmoke.cs`, `App/TitleBarSmoke.cs`, Integration | Xem ảnh và kiểm tra vùng click thật, F11, thu/mở, ẩn/hiện, lưu/hủy |
| Updater | `Updates.cs`, `BundleChecks.cs`, `UpgradeReplay.cs` | Từ chối tệp sai, ngắt tải và tải tiếp, giữ dữ liệu cục bộ, thử khôi phục |
| Installer, engine | `scripts/test-installer.ps1`, [RELEASE](RELEASE.md) | DLL bị khóa, lỗi 5, rollback, sửa tệp, gỡ và chạy smoke |

Tệp kiểm tra C# trong bảng mặc định ở `Tests/`. Khi thêm lớp test, gọi nó từ chương trình chạy test hoặc lệnh chuyên biệt. Xác nhận có thể làm bài thử thất bại với lỗi cũ, rồi thấy đạt sau khi sửa.

## 3. Các bài thử theo yêu cầu

**Nhập bộ phím.** Dùng bản sao CFG do người dùng cho phép. Không commit tệp này. Ví dụ dưới dùng biến cục bộ `$cfg` trỏ tới bản sao đặt trong thư mục bỏ qua của Git. Chỉ chạy khi có tệp.

~~~powershell
$cfg = Join-Path $PWD 'artifacts/private/gialap.cfg'
if (!(Test-Path -LiteralPath $cfg)) { throw 'Cần bản sao CFG được phép dùng' }
dotnet run --project Tests -c Release --no-build -- --cfg $cfg
if ($LASTEXITCODE) { throw 'CFG failed' }
dotnet run --project Tests -c Release --no-build -- --lookup $cfg
if ($LASTEXITCODE) { throw 'Lookup failed' }
~~~

`--cfg` kiểm tra chuyển đổi, đếm phần bỏ qua và thực hiện các ca phù hợp với nội dung. `--lookup` đo tra cứu trong bộ nhớ, không đo chạm qua USB. Nếu thiếu CFG, ghi rõ không chạy được ca riêng. Vẫn chạy dữ liệu tổng hợp có sẵn.

**Hồi quy chơi FPS.** Đầu tiên dùng **Hình và tiếng → FPS Competitive → Thử giữ phím / Thử đường lia**. Mô phỏng ở PC không phát thao tác Android. Sau đó dùng ứng dụng vẽ đa chạm hoặc phòng tập được phép trên máy thật. Bài Ctrl+Shift+G trong phiên chơi nhận thao tác thật.

1. Ghi preset, vai trò chuột, DPI, polling, nhịp lia, hệ số từng trục, vùng lia, trạng thái F1 và tỷ lệ màn hình. Thử ở chế độ dùng chuột (phím phải im, chuột trái chạm dưới con trỏ) và sau F1.
2. Giữ W+D, giữ phải, thêm trái rồi lia chậm và nhanh tới biên. Dùng bản đồ có điểm bắn và ngắm riêng. Xem Ctrl+Shift+P và quan sát Android. Kỳ vọng một ngón cần, một bắn, một ngắm, một lia.
3. Vẫn giữ W, đổi D sang A, lia ngược, nhảy nếu có phím riêng. Nhả phải trước, sau đó nhả trái. Lặp với thứ tự nhấn/nhả ngược. Thử cả bản đồ đảo vai trò chuột. Không được ngắt ngón còn lại.
4. Mở gõ chữ, sửa phím, Alt+Tab, F11, xoay, rút cáp và kết nối lại trong từng lượt riêng. Xác minh không còn giữ ngón, không bắn lại và chuột PC thoát giới hạn. Thử thêm chuột thứ hai, cả X1/X2, một phím ba điểm và trường hợp không đủ chỗ cho cả nhóm.
5. Với X/Y, dùng cùng DPI và quãng rê. Thử ngang, dọc, chéo, vòng tròn, đảo hướng. Kiểm tra 16:9, màn hình dài và dọc, Windows DPI khác nhau, MatchAspect bật/tắt, ADS có và không có hệ số Y riêng. So điểm cuối và số lần đặt lại/giới hạn. Không mặc định vòng tròn phải tròn nếu cố ý đặt X khác Y.

**Giao diện.** Kiểm tra trình sửa độc lập và trực tiếp. Với header thử 1040, 810, 670, 530, 450, 356 đơn vị WPF và hai phía ngưỡng co giãn. Rê và bấm từng nút, click phải nút đo, kéo vùng trống, thu/mở, nút hệ thống, bật/tắt HUD, thoát khóa, F11 hai chiều, thu nhỏ/phục hồi. Xem có mất vùng bấm, cắt chữ hoặc nhân đôi handler không.

## 4. Đo trước khi tối ưu

Đọc [FPS](FPS.md), [ma trận Android](DEVICE-TEST.md) và [luồng kỹ thuật](ENGINEERING.md). Không bật tự đo USB hay khôi phục tự báo cáo chỉ để tiện test. Chỉ thử trên thiết bị đã chọn, cấp quyền và được phép dùng. Khi cần kiểm tra trạng thái, `adb devices -l` là lệnh liệt kê. Với lệnh tác động vào một máy, dùng ADB đã ghim cùng `-s $serial`. Không đăng serial, địa chỉ, video, CFG, CSV gốc hoặc ảnh màn hình riêng.

| Đại lượng | Diễn giải đúng |
|---|---|
| Trần FPS, Hz màn hình, polling và nhịp lia | Bốn thiết lập khác nhau. 120 FPS tương ứng khoảng 8,33 ms mỗi khung lý tưởng. Đây không phải độ trễ đầu cuối. |
| FPS hiển thị, p10, khung bỏ | Đọc mẫu từ scrcpy. Cảnh tĩnh có thể gần 0. Hãy đo cảnh chuyển động. p10 thấp cho thấy các khoảng chậm mà trung bình che mất. |
| Nhịp cửa sổ / HWUI | `WindowPulse` lấy mốc thời gian cửa sổ, HWUI chỉ có ý nghĩa khi ứng dụng cung cấp dữ liệu phù hợp. Không coi là FPS nội bộ mọi game hoặc thời điểm pixel vật lý sáng. |
| Raw → ghi, hàng đợi, ghi socket | Từng đoạn trên PC, xem p50/p95/p99 và số mẫu, đặc biệt trong giao tranh. Không cộng các percentile thành tổng. |
| ADB RTT | Khứ hồi đầu dò riêng. Đừng chia đôi để tuyên bố độ trễ một chiều. |
| Ctrl+Shift+L | Từ gửi chạm đến phát hiện đổi màu hiển thị. Dùng điểm tĩnh đổi màu rõ, loại nhiễu hoạt ảnh. Đo từ nút vật lý cần camera độc lập. |

**So A/B.** Cố định thiết bị, game, cảnh, nhiệt ban đầu, nguồn điện, USB hoặc Wi-Fi, chế độ cửa sổ, chiều ảnh thực, codec, bitrate, âm thanh, GPU/CPU, đệm, tần số và cấu hình input. So bản chuẩn và bản sửa. Mỗi lượt đổi một biến, lặp đảo thứ tự, loại lượt mất focus hoặc thay cảnh có ghi lý do. Ghi riêng thời gian mở lại video. Đo 15 giây để sàng lọc. Dùng bốn lượt tắt/bật/bật/tắt nếu đang so chuyển động kính. Chạy 15/30/60 phút khi đánh giá nhiệt và độ bền. Xuất CSV trước phiên kế tiếp.

**Chọn chỗ sửa.** Mất ngón thì kiểm tra focus, lớp, nhóm và ID trước. Lia giật thì so delta, đặt lại neo, bộ lọc, tuổi hàng đợi và p99. FPS thấp thì đối chiếu tải, nhiệt, decoder, tốc độ khung đến và khung bỏ. Đối chứng bằng H.264, cạnh dài 1280, 60 FPS và thử giải mã phần mềm riêng khi cần. Nếu chỉ có p95 Raw → ghi tốt hơn, chỉ được kết luận đoạn đó tốt hơn. Không chấp nhận cải thiện FPS đổi lấy phím bị kẹt hoặc cạnh nhấn/nhả bị mất.

~~~text
Bản A/B và commit … | máy thật hay mô phỏng … | số lượt … | thời lượng mỗi lượt …
Model, Android, game/cảnh, nhiệt đầu/cuối, nguồn, kết nối … | CPU/GPU, màn PC …
Chế độ chiếu, codec, decoder, texture, bitrate, trần, đệm … | DPI, polling, nhịp lia …
FPS TB/p10, khung bỏ, khoảng khung … | Raw → ghi p95/p99 (n) … | ADB RTT p95 (n) …
Đổi màu p50/p95 (n) … | camera nếu có … | kẹt/mất ngón, lần reset, lần hạ tải …
Biến đã đổi … | kết luận trong phạm vi … | còn thiếu … | giữ thay đổi hay hoàn tác …
~~~

## 5. Khi bài thử thất bại

- **EXE im lặng nhưng chạy DLL được.** Kiểm tra `dotnet --list-runtimes` và `artifacts/bin/BDuongStacks/release/hostfxr.dll`. Nếu tệp này lẫn vào đầu ra phụ thuộc runtime, đóng đúng bản thử, xác minh đường dẫn rồi chuyển thư mục build đó sang thư mục sao lưu mới trong artifacts và dựng lại. Bản publish tự chứa runtime có hostfxr.dll là bình thường.
- **Smoke timeout.** Xem đúng `error.log`, ảnh cuối, mã thoát và desktop tương tác. `scripts/smoke.ps1` ẩn hộp thoại lỗi .NET và giới hạn 40 giây cho chính tiến trình thử. Không dừng mọi BDuongStacks.exe hoặc adb.exe trên máy.
- **Synthetic player could not obtain input focus.** Phân biệt mất foreground, Surface chưa nhận phím và lỗi logic sau khi đóng panel. Đóng cửa sổ thử thừa, đưa đúng harness đang chạy lên trước, chạy lại ca lỗi. Nếu tái hiện khi ở foreground, xem `Overlay.Follow`, `LivePanel.ClosePanel` và `HasInputFocus` trước khi sửa. Không gửi input vào nền.
- **Assertion Linked press hoặc Auto interrupted current F1.** Lưu tên ca, dòng lỗi, thứ tự hành động, nhịp và trạng thái focus. So trước/sau khi chuyển cửa sổ. Không coi một lượt chạy lại đạt là bằng chứng đã sửa nguyên nhân.
- **Lỗi hash, chữ ký, update, GitHub.** Dừng ở đúng bước và làm theo [quy trình khôi phục](RELEASE.md). Không dùng bản cũ trong `current-package.txt` như kết quả của lần chạy thất bại.
