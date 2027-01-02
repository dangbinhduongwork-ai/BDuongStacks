# Chưa phát hành · Con trỏ do điện thoại vẽ khi dùng chuột

Yêu cầu của người dùng: khi dùng chuột, con trỏ hiện trên chính điện thoại, máy tính chỉ chuyển tiếp chuột và chiếu hình. Khi chơi vẫn nhấn F1 và dùng bộ phím như cũ.

- Với Android 15 trở lên, Android vẽ mũi tên đúng chỗ chuột, mũi tên của Windows ẩn đi. Bấm, kéo và cuộn vẫn là ngón chạm. F1 gỡ mũi tên trước ngón đầu tiên của bộ phím. Xem đầu `docs/ARCHITECTURE.md`.
- Bật sẵn. Tắt ở **Hình và tiếng → Tùy chọn khi bắt đầu → Con trỏ trên điện thoại** khi chưa chiếu. Máy cũ hơn hoặc không cho tạo con trỏ thì dùng mũi tên Windows như trước.
- Đánh đổi đã thống nhất: nhìn trên máy tính, mũi tên trễ theo hình chiếu.

Thử cơ chế trên Redmi 12 (23053RN02A, Android 15, màn hình dọc 1080×2340, ADB qua Wi-Fi) bằng công cụ riêng gửi cùng loại gói tin. Đây chưa phải là ứng dụng hoàn chỉnh và không đo FPS:

| Phép thử | Kết quả |
|---|---:|
| Mũi tên dừng đúng tọa độ đã gửi và thấy được trong video chiếu | Đạt |
| Chạm ngay sau vị trí trỏ cuối, không chờ | Mất 11 trên 40 lần |
| Chạm sau khi điện thoại nhắc lại vị trí cuối | Mất 1 trên 96, lượt sau 0 trên 420 |
| Thời gian chờ trước khi chạm | Trung vị 5 đến 8 ms, p95 10 đến 18 ms |
| Gỡ con trỏ rồi chạm sau 8 ms | Mất 0 trên 24 |
| Điện thoại trả lời một vị trí | Trung vị 6,9 ms, p95 94,5 ms, 8 trên 700 lần quá 400 ms |

- **Kiểm thử mới.** `Tests/PointerChecks.cs` kiểm tra từng byte gói tin, tọa độ dọc và ngang trên sáu cỡ màn hình, cách đọc câu trả lời. `Integration/PointerTests.cs` kiểm tra thứ tự gói tin khi bấm, kéo, nghẽn đường truyền, F1, tắt tùy chọn, mở trình sửa, mở lại kênh và máy không hỗ trợ. Smoke có thêm bước cho ô lựa chọn. Tạm tháo đoạn chờ trước khi chạm, rồi đoạn gỡ khi F1: bài thử báo lỗi đúng chỗ ở cả hai lần.
- `scripts/check.ps1` đạt ngay lần đầu trên mã của mục này và mục dưới: dựng không cảnh báo, GPU, lõi 16.836 kiểm tra, WindowsTests, smoke và hai vòng Integration.
- **Chưa kiểm chứng.** Chưa chạy ứng dụng hoàn chỉnh với mũi tên này trên điện thoại thật. Chưa thử màn hình ngang (công thức lấy từ mã Android 15), cáp USB, Free Fire, máy khác và lúc để chuột yên lâu. Gỡ con trỏ và nhấn trong cùng một lần ghi chỉ suy ra từ mã scrcpy. Khi con trỏ bật, game có thể thấy máy đang gắn chuột.
- **Điều tìm thấy khi đo.** Dù điện thoại đang cắm cáp, ADB chạy qua Wi-Fi vì một chương trình khác giữ cổng ADB qua USB (lỗi 5). Trên đường này, lệnh từ PC tới điện thoại khựng 85 đến 110 ms, khoảng 0,38 giây một lần. Nó có thể góp phần vào cảm giác độ nhạy không đều ở mục dưới, chưa chứng minh. Khi thử lại, đóng các chương trình điều khiển điện thoại khác và kiểm tra ứng dụng hiện **USB · ADB**.

Bước tiếp theo: làm hai mục cuối của DEVICE-TEST.md, bắt đầu bằng cáp USB.

# Chưa phát hành · Độ nhạy không đều và đứng hình khi giữ bắn

Người dùng chơi Free Fire với v1.56.0 trên Redmi 12 (23053RN02A, Android 15, 2340×1080, USB) và báo hai lỗi: độ nhạy chuột rất không ổn định, giữ nút bắn thì không di được chuột.

- **Độ nhạy không đều.** Khi rê chuột quá mép vùng lia, ứng dụng nhấc ngón lia rồi đặt lại ở chỗ khác. v1.56.0 chỉ tránh cần di chuyển và nút bắn đã đánh dấu, nên ngón có thể rơi xuống nút nhảy, ngắm, đổi súng. Game bấm nút đó và camera đứng yên tới lần nhấc kế tiếp. Nay mọi lần đặt ngón đều tránh các nút có trong bộ phím và dải cử chỉ ở mép Android.
- **Đứng hình khi bắn.** Ứng dụng giữ yên ngón bắn và lia bằng ngón thứ hai. Kiểm tra lại cho thấy PC vẫn gửi chuyển động của ngón thứ hai trong lúc bắn, nhưng Free Fire bỏ qua khi đang giữ nút bắn bên phải. Nay với Free Fire, chính ngón bắn đi theo chuột. Game khác giữ cách cũ. Có lựa chọn **Ngón lia khi giữ bắn** cho từng nút bắn.
- Ứng dụng đọc tên game đang mở khi bắt đầu phiên và sau mỗi F1 để biết dùng cách nào.

Mô phỏng 120 giây mỗi mức với đường chuột ngẫu nhiên trên bộ phím Free Fire đang dùng, 800 DPI, coi mỗi nút là hình tròn bán kính 5% chiều cao màn hình:

| Tốc độ chuột | Lần đặt ngón rơi vào nút, v1.56.0 | Sau khi sửa | Số lần nhấc mỗi giây, trước và sau |
|---|---:|---:|---:|
| 2,8 inch/giây | 17,5% | 0% | 1,04 và 1,13 |
| 8,3 inch/giây | 21,3% | 0% | 3,74 và 3,69 |
| 24,1 inch/giây | 10,0% | 0% | 10,78 và 10,84 |

- Quãng lia không đổi, sai dưới 1 pixel sau 120 giây ở cả hai bản. Nút trong HUD mà bộ phím chưa khai vẫn có thể bị chạm, 0 đến 0,7% số lần đặt.
- Khi kéo bằng ngón bắn trên cùng bộ phím, số lần phải nhấn lại nút bắn là 0,13 lần mỗi giây ở 1 inch/giây và 0,58 ở 2,8 inch/giây.
- Kiểm thử mới: `Tests/LandingChecks.cs`, `Tests/OneThumbChecks.cs`, một mục Free Fire trong `Integration/ModeTests.cs` và ba lựa chọn ngón trong smoke. Lõi 16.808 kiểm tra đạt.
- `scripts/check.ps1` đạt phần dựng không cảnh báo, GPU, lõi, WindowsTests và smoke. Vòng Integration đầu trượt ở một bài có sẵn: bài thử đánh dấu trước khi gói tin W và D ghi xong, gói tin thật đúng. Đã sửa bài thử và chạy lại cả hai vòng, đạt. Sau khi chỉnh cỡ chữ một hàng nút, dựng lại và chạy lại smoke, đạt.
- **Chưa kiểm chứng trên điện thoại.** Các số trên là mô phỏng. Hai nguyên nhân suy ra từ gói tin, mô phỏng và tài liệu của phần mềm khác, chưa đo góc quay thật trong game. Chưa biết súng có ngắt nhịp khi nhấn lại ở mép hay không, và Free Fire có tự tăng tốc theo quãng vuốt hay không.

Bước tiếp theo: làm mục cuối của DEVICE-TEST.md trong khu luyện tập của Free Fire.

# Community v1.56.0 · Phát hành ngày 01/01/2027

Latest là [v1.56.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.56.0), commit `b8623de`, [GitHub Actions đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/53056756525). Đã đối chiếu 35 tệp theo tên, kích thước và SHA-256. Chữ ký ECDSA của danh sách băm hợp lệ. Setup chưa có Authenticode.

- `scripts/package.ps1` chạy lại toàn bộ kiểm tra trên đúng commit phát hành, đạt ngay lần đầu. Lõi 16.401 kiểm tra.
- Tests --replay-update đạt 8 lượt ngoại tuyến và trực tuyến từ v0.42.1, v1.54.0, v1.55.0 và v1.55.1. Các lượt ngoại tuyến có thử lỗi khởi động và phục hồi. Bản vá từ v1.55.1 là 955.182 byte. Không thử hết 30 bản nguồn. Tests --verify-latest xác minh Setup và ZIP tải lại.
- **Chưa thử trên điện thoại thật với bản này.** Kết quả ở mục dưới đọc gói tin gửi tới thiết bị mô phỏng.

# v1.56.0 · F1 đổi giữa dùng chuột và chơi bằng phím

Yêu cầu của người dùng: khi hiện chuột thì chỉ tính thao tác chuột, chế độ hiện chuột và ẩn nhãn là mặc định, khi F1 để chơi thì giữ chuột trái bắn vẫn phải vuốt màn hình.

- **Cách cũ (v1.55.1):** nhãn chỉ hiện khi chưa khóa chuột và lúc đó bàn phím vẫn điều khiển game. Ở trạng thái này, giữ chuột trái chỉ bấm điểm đã gán. Nếu điểm đó chưa đánh dấu **Nút bắn** thì không có ngón lia nên hình đứng yên.
- **Đã sửa:** hai chế độ rõ ràng, xem `docs/ARCHITECTURE.md`. Dùng chuột: con trỏ hiện, nhãn ẩn, chỉ chuột trái và con lăn tác động dưới con trỏ. Chơi bằng phím sau F1: nhãn hiện, phím hoạt động, chuột lia liên tục kể cả khi giữ nút bắn.
- Bỏ khóa chuột tạm khi giữ bắn và tùy chọn của nó. Bài tập Ctrl + Shift + G tự vào chế độ chơi. HUD gọn không còn tắt nhãn phím.
- Kiểm thử mới `Integration/ModeTests.cs` đọc gói tin thật tới thiết bị mô phỏng: phím và nút khác im hoàn toàn khi dùng chuột, kéo chuột trái là một ngón, con lăn cuộn tại chỗ, giữ chuột trái bắn thì ngón bắn đứng yên và ngón lia di chuyển (một điểm, nút bắn, nhóm hai điểm, có và không có luồng chuột riêng), F1 nhả hết ngón, nhãn theo F3 và nút con mắt, mất tiêu điểm trở về dùng chuột.
- Nút chuột phụ gán làm phím hướng không được nhớ qua F1, vì khi con trỏ hiện, nút có thể nhả ngoài cửa sổ mà ứng dụng không thấy.
- `scripts/check.ps1` đạt: dựng không cảnh báo, lõi 16.401 kiểm tra, WindowsTests, smoke, hai vòng Integration. Sau sửa đổi cuối, dựng lại, chạy lại lõi và vòng Integration chính, đạt.
- **Chưa thử:** chơi thật trên điện thoại với bản này, Wi-Fi, máy khác.

Bước tiếp theo: làm mục v1.56.0 ở cuối DEVICE-TEST.md trong khu luyện tập.

# Community v1.55.1 · Phát hành ngày 31/12/2026

Khi phát hành, Latest là [v1.55.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.55.1), commit `e149eee`, [GitHub Actions đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52989354030). Đã đối chiếu 35 tệp theo tên, kích thước và SHA-256. Chữ ký ECDSA của danh sách băm hợp lệ. Setup chưa có Authenticode.

- Lần đóng gói đầu trượt ở bài chạm của Integration. Gói tin có thêm thao tác hướng mà bài không gửi, lúc người dùng đang chơi trên cùng PC. Giữ nguyên bài kiểm tra, chờ máy rảnh rồi chạy lại toàn bộ scripts/package.ps1 trên đúng commit, đạt. Lõi 16.392 kiểm tra.
- Tests --replay-update đạt 8 lượt ngoại tuyến và trực tuyến từ v0.42.1, v1.53.0, v1.54.0 và v1.55.0. Các lượt ngoại tuyến có thử lỗi khởi động và phục hồi. Bản vá từ v1.55.0 là 894.389 byte. Không thử hết 30 bản nguồn. Tests --verify-latest xác minh Setup và ZIP tải lại.
- Kết quả trên điện thoại thật nằm ở mục dưới, đo bằng bản dựng trước khi đóng gói với cùng mã gỡ ngón. **Wi-Fi chưa thử.**

# v1.55.1 · Gỡ ngón còn kẹt khi nối lại

- Thử trên Xiaomi 25053RT47C, Android 17 (API 37), USB, trong ứng dụng Máy tính, đọc ngón còn giữ từ `dumpsys input`. Khi máy chủ chạm chết, Android giữ nguyên các ngón sau 3 giây và sau khi máy chủ mới mở.
- **Lỗi của v1.54.0 và v1.55.0:** kênh mới gửi từng lệnh nhả. Máy chủ mới đánh số mọi ngón lạ là 0, nên giữ 3 ngón thì còn kẹt 2. Ngoài ra v1.55.0 không gửi gì khi nối lại cả phiên.
- Đã sửa: kênh kế tiếp gửi một cặp ACTION_CANCEL và ACTION_UP trước mọi thao tác mới, kể cả khi người dùng tự mở phiên khác trong cùng lần chạy ứng dụng. Không gửi lại lệnh nhấn hoặc di chuyển. Bỏ mốc 3 giây.

| Ca trên máy thật, bản đã sửa | Giữ | Sau khi kênh chết 3 giây | Sau lệnh hủy | Nhấn mới / nhả |
|---|---:|---:|---:|---|
| SIGTERM | 1 | 1 | 0 | 1 / 0 |
| SIGTERM | 3 | 3 | 0 | 1 / 0 |
| SIGKILL | 3 | 3 | 0 | 1 / 0 |
| Đóng socket | 3 | 3 | 0 | 1 / 0 |

- Một lệnh hủy thừa khi không có ngón nào không gây ảnh hưởng. scripts/check.ps1 đạt, lõi 16.392 kiểm tra, có hai ca mô phỏng giữ ngón khi mất điện thoại.
- Rút và cắm lại cáp thật hai lần bằng Session của bản đã sửa (Integration `--device-cable`). Cả hai lần đều tự nối lại, không còn ngón giữ. Lần 2 ghi được 1 ngón ngay trước khi mất kết nối và 0 sau khi nối lại. Lần 1 ngón đã nhả trước khi mất kết nối nên không dùng để kết luận về kẹt ngón.
- Ở lần 1, video đầu tiên sau khi cắm lại không mở được. v1.55.0 vì thế giữ cửa sổ gốc đến hết phiên, mất GPU Super Sharp. Đã sửa: thử lại một lần với cùng cấu hình sau 1,5 giây rồi mới lùi. Mới kiểm chứng bằng mô phỏng, chưa gặp lại trên máy thật.
- `adb reconnect` không thay được việc rút cáp. Sau hơn 1 phút máy chủ ADB trên Windows vẫn không liệt kê lại điện thoại, phải cắm lại cáp.
- **Chưa thử:** Wi-Fi, chơi thật trong game với bản sửa, máy và phiên bản Android khác.
- Nếu tiến trình BDuongStacks bị tắt cưỡng bức khi đang giữ phím, lần mở ứng dụng sau không biết để gỡ ngón.

Bước tiếp theo: thử qua Wi-Fi theo DEVICE-TEST.md.

# Community v1.53.0 đến v1.55.0 · Phát hành ngày 31/12/2026

Đã phát hành công khai ba bản. Latest là v1.55.0. Mỗi bản có Setup, ZIP, 30 gói vá và ba tệp xác minh. Đã đối chiếu 105 tệp theo tên, kích thước và SHA-256, xác nhận các tag và GitHub Actions theo commit. Chữ ký ECDSA của danh sách băm hợp lệ. Setup chưa có Authenticode.

| Release | Commit | Kiểm tra lõi | GitHub Actions | Bản vá từ bản liền trước (byte) |
|---|---|---:|---|---:|
| [v1.53.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.53.0) | `ca6d9c3` | 16.384 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52951132643) | 925.123 |
| [v1.54.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.54.0) | `80dc979` | 16.393 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52952851200) | 912.542 |
| [v1.55.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.55.0) | `f99c966` | 16.393 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52954850652) | 892.767 |

## Xác minh và phần còn lại

- Mỗi bản chạy scripts/package.ps1 gồm setup, check, WPF, D3D11, scrcpy mô phỏng, bộ cài và phục hồi. Đã chạy lại scripts/audit-package.ps1 và scripts/smoke.ps1 trên ZIP, scripts/sign.ps1, scripts/release.ps1 và -Publish. Tests --verify-latest xác minh Setup và ZIP tải lại.
- Tests --replay-update đạt 20 lượt trực tuyến và ngoại tuyến. Mỗi bản nâng từ bản liền trước và v0.42.1. Thêm v1.51.0 lên v1.53.0, v1.52.0 lên v1.54.0, v1.52.0 và v1.53.0 lên v1.55.0. Các lượt ngoại tuyến có thử lỗi khởi động và phục hồi. Không thử hết 30 bản nguồn. Không chạy riêng Tests --cfg trong đợt này.
- **Chưa thử trên điện thoại thật.** Chưa biết Android có nhả ngón do kênh cũ để lại hay không. Chưa thử rút cáp hoặc mất Wi-Fi thật. Chưa thử hộp thoại báo lỗi bằng lỗi thật trong cửa sổ chính.
- Chưa phát hiện được kênh chạm bị treo mà không báo lỗi.

Bước tiếp theo: làm các mục v1.53.0 đến v1.55.0 ở cuối DEVICE-TEST.md qua USB và Wi-Fi. Nếu còn kẹt ngón sau khi mở lại kênh, ghi model, phiên bản Android và sửa trong bản mới.

# v1.55.0 · Nối lại phiên chiếu nhiều lần

- Nối lại tối đa năm lần đứt liên tiếp thay cho một lần. Mỗi lần đợi đúng thiết bị trong 20 giây. Sau khi chạy ổn định 2 phút, số lần đứt được tính lại từ đầu.
- Phiên ghi MKV vẫn dừng ngay lần đứt đầu tiên. Wi-Fi vẫn phải khớp định danh TLS của điện thoại đã chọn.
- Mô phỏng đạt năm lần đứt liên tiếp, dừng ở lần thứ sáu, có lượt mất video khi kênh chạm đang mở lại. Chưa thử rút cáp hoặc mất mạng trên điện thoại thật.

# v1.54.0 · Tự mở lại kênh chạm khi video còn chạy

- Khi mất riêng kênh chạm, giữ video, cửa sổ và bản nháp bộ phím. Nhả phím, chặn thao tác rồi thử mở lại tối đa bốn lần, mỗi lần chờ tối đa 8 giây. Khi hết lượt, chuyển về điều khiển gốc như trước. Không thử lại khi Android từ chối quyền điều khiển.
- Kênh mới chỉ gửi lệnh nhả cho các ngón có thể còn giữ, không gửi lại lệnh nhấn hoặc di chuyển.
- Chưa thử trên điện thoại thật. Chưa biết Android có nhả ngón do kênh cũ để lại khi nhận lệnh nhả từ kênh mới hay không. Mô phỏng chỉ chứng minh PC đã gửi đúng lệnh.
- Ghi được vào socket cục bộ không chứng minh điện thoại đã nhận. Chưa phát hiện kênh bị treo mà không báo lỗi.

# v1.53.0 · Nhật ký lỗi trên máy khi ứng dụng gặp sự cố

- Ghi `%LOCALAPPDATA%\BDuongStacks\logs\errors.log` khi phiên chiếu hoặc giao diện gặp lỗi, khoảng 256 KB và một tệp cũ. Có loại lỗi, mã HResult, tên hàm, phiên bản ứng dụng và Windows. Bỏ nội dung thông báo lỗi vì có thể chứa số sê-ri, địa chỉ hoặc đường dẫn. Không ghi phím, không tự gửi.
- Khi giao diện gặp lỗi ngoài dự kiến, nhả điểm chạm và dừng phiên, ghi nhật ký, báo cho người dùng rồi đóng ứng dụng theo đường lưu hồ sơ bình thường. Smoke, dò bản vá và bước xác nhận cập nhật vẫn thoát lỗi như cũ để còn hoàn tác.
- Hộp thoại đóng ứng dụng mới được thử qua lớp CrashGuard, chưa thử bằng lỗi thật trong cửa sổ chính.

# Community v1.48.1 đến v1.52.0 · Phát hành ngày 31/12/2026

Đã phát hành công khai năm bản. Latest là v1.52.0. Kết quả dưới đây thay cho các ghi chú chuẩn bị trong đợt này. Mỗi bản có Setup, ZIP, 30 gói vá và ba tệp xác minh. Đã đối chiếu 175 tệp theo tên, kích thước và SHA-256, xác nhận các tag và GitHub Actions theo commit. Chữ ký ECDSA của danh sách băm hợp lệ. Setup chưa có Authenticode.

| Release | Commit | Kiểm tra lõi | GitHub Actions | Bản vá từ bản liền trước (byte) |
|---|---|---:|---|---:|
| [v1.48.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.48.1) | `9d42b93` | 15.230 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52933899418) | 867.776 |
| [v1.49.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.49.0) | `5952ff3` | 16.326 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52935802545) | 868.303 |
| [v1.50.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.50.0) | `4c17828` | 16.332 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52938090941) | 870.376 |
| [v1.51.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.51.0) | `e531338` | 16.378 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52940106319) | 870.932 |
| [v1.52.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.52.0) | `979129f` | 16.378 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52942214214) | 909.587 |

## Xác minh và phần còn lại

- Mỗi bản chạy scripts/package.ps1 gồm setup, check, WPF, D3D11, scrcpy mô phỏng, bộ cài và phục hồi. Đã chạy lại scripts/audit-package.ps1 và scripts/smoke.ps1 trên ZIP, Tests --cfg, scripts/sign.ps1, scripts/release.ps1 và -Publish sau khi kiểm tra mã. Tests --verify-latest xác minh Setup và ZIP tải lại. Khi mạng gián đoạn ở v1.49.0 và v1.50.0, đã kiểm tra trạng thái rồi tiếp tục đúng commit.
- Tests --replay-update đạt 20 lượt trực tuyến và ngoại tuyến, gồm thử lỗi khởi động và phục hồi. Riêng v1.52.0 nâng từ v0.42.1, v1.48.0, v1.48.1, v1.49.0, v1.50.0 và v1.51.0. Mỗi lần khớp 677 tệp. Bản vá từ v1.48.0 là 911.930 byte.
- Thử lại với DLL trong ZIP v1.52.0. Hoàn tác khôi phục X từ 1,90 về 1,30 và giữ liên kết mới, không tạo lại liên kết đã gỡ. Thay đổi màu riêng có bản dự phòng. GameLooks hỏng kiểu dữ liệu tạo cảnh báo và bản lưu lỗi.
- Với bản sao CFG 800 DPI, X 1,30 Y 1,14, nhịp gửi 120 Hz, tọa độ 1920×1080, giữ W+D, bắn, ngắm và lia. Fine 125 Hz ổn định 623 px khi khoảng nhận dao động đến ±2 ms. Sau nghỉ dài 0/23.520 cặp lệch trên 1 px so với 1.245 trước sửa. Tập nghỉ ngắn giữ 0/38.220. Bài riêng khi chưa có nhịp đo vẫn còn 2.600/41.160 cặp lệch trên 1 px, tối đa 35 px. Tiếp theo cần đo nhịp thật ở lần đầu khóa chuột, không thêm thời gian chờ để phỏng đoán.
- Auto giữ 30/1.000 nhịp trễ và từ chối thử 144 Hz trên tập dữ liệu kiểm tra. Tách đoạn vẫn giữ 60 mẫu phản hồi sau nhận diện, không chọn phương án 75 ms khi phương án gốc 20 ms. USB thường và nhanh phục hồi trần 60 → 90 → 60 → 90 → 120 với nhiệt mô phỏng. Wi-Fi giữ giới hạn hai lượt tăng chất lượng, bốn trong sáu cấu hình có thể dừng dưới mục tiêu hình ảnh.
- Chạy Integration --journal-checks và scripts/test-session-summary.ps1 trong môi trường cách ly, kiểm tra trường hợp thiếu mẫu và không so giữa USB với Wi-Fi. Chưa có điện thoại được ADB cấp quyền. Chưa xác minh 120 FPS, tác động Super Sharp hay độ trễ bấm đến hình trên Android. Bước tiếp theo theo [quy trình thử](DEVICE-TEST.md) và [so CSV](QUALITY.md), giữ nguyên lựa chọn tắt đo.

# v1.52.0 · So sánh FPS khi bật và tắt GPU Super Sharp

Đã chạy build Solution Release không cảnh báo, Tests và Tests --cfg, Integration --journal-checks, test-session-summary.ps1. Mẫu CSV kiểm tra chính xác chênh lệch FPS và điểm phần trăm bỏ khung, từ chối đổi màu, khác đường truyền, màn hình chia đôi hoặc nhịp không đều. ADB chưa có máy được cấp quyền.

Chuẩn bị phát hành Community. Chạy scripts/package.ps1, thử CFG, chữ ký, khởi động và nâng cấp từ v1.51.0. Ghi xác nhận GitHub sau đợt phát hành. Chưa có số đo trên Android thật.

# v1.51.0 · Phục hồi USB khi máy nóng lại giữa chừng

Tests Release đạt 16.378 kiểm tra, dựng Integration và chạy JournalChecks thành công. Đã mô phỏng USB thường và nhanh với pin 44 → 36 °C, nóng lại ở 90 và ở 120. Trần trở về 120 khi đủ điều kiện. Trần 90 đã học vẫn giữ. Sáu chế độ Wi-Fi có kiểm tra mức giữ sau khi mát.

Chuẩn bị phát hành Community. Chạy scripts/package.ps1, thử CFG, chữ ký, khởi động và nâng cấp từ v1.50.0. Ghi xác nhận GitHub sau đợt phát hành. Chưa có số đo trên Android thật.

# v1.50.0 · Auto tách nhịp chuột và phản hồi theo đoạn chơi

Tests Release đạt 16.332 phép kiểm tra. JournalChecks qua tách đoạn, thời gian thưa và dữ liệu GPU. Ca 30 nhịp trễ trên 1.000 không tính thêm 3.000 nhịp cũ. Sau một mẫu chưa biết game vẫn lưu 60/60 phản hồi và từ chối ứng viên giả lập p95 75 ms so với 20 ms. Không ghi phím hay ảnh.

Chuẩn bị phát hành Community. Chạy scripts/package.ps1, thử CFG, chữ ký, khởi động và nâng cấp từ v1.49.0. Ghi xác nhận GitHub sau đợt phát hành. Chưa có số đo trên Android thật.

# v1.49.0 · Giữ quãng lia khi chuột gửi không đều

Tests Release đạt 16.326 kiểm tra. Với bản sao CFG 800 DPI X 1,30 Y 1,14 ở 1920×1080, nhịp gửi 120 Hz, Fine 125 Hz giữ 623 px khi dao động tới ±2 ms. Lệch trên 1 px sau nghỉ dài giảm từ 1.245 xuống 0 trong 23.520 cặp. Tập nghỉ ngắn giữ 0/38.220. Tập khác chưa biết nhịp vẫn còn 2.600/41.160, tối đa 35 px. Đây là thử nghiệm tọa độ, chưa đo góc quay thật.

Chuẩn bị phát hành Community. Chạy scripts/package.ps1, thử CFG, chữ ký, khởi động và nâng cấp từ v1.48.1. Ghi xác nhận GitHub sau đợt phát hành. Chưa có số đo trên Android thật.

# v1.48.1 · Hoàn tác bộ phím giữ nguyên GPU theo game

Tests Release đạt 15.230 kiểm tra. Đã thử gỡ liên kết cũ, tạo liên kết mới, hoàn tác, mở lại và làm hỏng mục GameLooks trong hồ sơ cách ly.

Chuẩn bị phát hành Community. Chạy scripts/package.ps1, thử CFG, chữ ký, khởi động và nâng cấp từ v1.48.0. Ghi xác nhận GitHub sau đợt phát hành. Chưa có số đo trên Android thật.

# Phát hành Community v1.44.1 đến v1.48.0 · 31/12/2026

Đã công khai năm GitHub Release. Latest là v1.48.0. Phần này thay cho ghi chú chuẩn bị ở dưới. Mỗi bản có Setup, ZIP, 30 bản vá và ba tệp xác minh. Đối chiếu tag, commit, GitHub Actions và 175 tệp theo tên, kích thước, SHA-256. Danh sách SHA-256 được ký ECDSA. Setup chưa ký Authenticode.

| Phiên bản | Commit | Kiểm tra lõi | GitHub Actions | Bản vá liền trước (byte) |
|---|---|---:|---|---:|
| [v1.44.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.44.1) | `86d1e4c` | 13.974 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52906972113) | 861.949 |
| [v1.45.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.45.0) | `c3f10a1` | 15.014 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52908715181) | 882.432 |
| [v1.46.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.46.0) | `af9931c` | 15.218 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52910296690) | 864.150 |
| [v1.47.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.47.0) | `98d8f37` | 15.218 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52911817167) | 864.515 |
| [v1.48.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.48.0) | `5aa6a64` | 15.224 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52915049621) | 866.320 |

## Kết quả và cách kiểm tra lại

- Từng bản dùng scripts/package.ps1 gồm scripts/setup.ps1, scripts/check.ps1, thử WPF, D3D11, điều khiển với thiết bị mô phỏng, kiểm tra cài đặt và phục hồi cách ly. Tiếp tục kiểm tra ZIP bằng scripts/audit-package.ps1, scripts/smoke.ps1, Tests --cfg trên bản sao dữ liệu riêng, scripts/sign.ps1 và scripts/release.ps1. Chạy scripts/release.ps1 -Publish sau khi GitHub Actions đạt. Lần tải ZIP v1.47.0 đầu tiên hết thời gian chờ. Đã dùng lại bản nháp đúng commit, xác minh các tệp có sẵn và tải tiếp phần còn thiếu.
- Tests --verify-latest xác minh chữ ký danh sách và SHA-256 của Setup, ZIP tải lại cho từng phiên bản. Tests --replay-update đã qua 20 lượt ngoại tuyến và trực tuyến. Từng bản nâng từ bản liền trước. Riêng v1.48.0 đã thử từ v0.42.1, v1.44.0, v1.44.1, v1.45.0, v1.46.0 và v1.47.0. Kiểm tra phục hồi sau lỗi khởi động mô phỏng và khởi động lại thành công.
- Hồ sơ cách ly với tệp phụ bị khóa vẫn mở được X 1,90 và trần 120. Khi làm hỏng tệp chính, phục hồi X 1,90 và trần 90 của bản dự phòng. Bốn tùy chọn lưu và học vẫn tắt. Hoàn tác bộ phím có X 1,72.
- Kiểm tra lại trên DLL từ ZIP v1.45.0 và v1.48.0 với CFG 800 DPI, X 1,30, Y 1,14. Bốn điểm W+D, giữ bắn, ngắm và lia, tọa độ 1920×1080, nhịp gửi 120 Hz. Tập sau nghỉ 0/38.220 cặp lệch trên 1 px so với 7.357 trước sửa. Tập riêng chưa biết nhịp chuột vẫn còn 2.600/41.160 cặp lệch trên 1 px, tối đa 35 px. Xem QUALITY.md.
- Mô hình chính sách với pin 44 → 36 °C, sáu chế độ Wi-Fi có thể đề xuất 90 sau lần nóng trở lại. USB thường và nhanh khởi đầu nóng thử tiếp từ 60 qua 90 đến 120. Kiểm tra từ chối tăng khi bận hoặc thiếu dữ liệu, giới hạn số lần thử và phục hồi mức an toàn.
- JournalChecks.CheckFocus giữ 55 mẫu tốt ở mỗi phiên, loại 5 mẫu chưa có định danh, giữ cạnh dài 1600. Đối chứng với bỏ khung có định danh vẫn chọn 1280. JournalChecks.CheckGpu kiểm tra ba mốc 15, 30, 60 phút mô phỏng với 0, 99, 100 mẫu. Đổi màu rồi nghỉ 898 giây không hiện p95 cũ và có 0 lần đặt lại mới dù trước đó bộ đếm là 77.

**Phần chưa kiểm chứng.** Chưa có Android được ADB cấp quyền trong đợt này. Các con số trên là phép thử trên PC và chính sách mô phỏng. Bước tiếp theo là đo cùng cảnh game trên điện thoại qua USB và Wi-Fi theo DEVICE-TEST.md, tách FPS hiển thị, p95 và p99 đường nhập trên PC, bấm đến hình, nhiệt và chi phí GPU. Ghi model, codec, độ phân giải, thời lượng và cấu hình chuột. Không tự bật ghi hoặc báo cáo nền.

# v1.48.0 · Đọc đúng số liệu chuột khi đổi bộ lọc GPU

- Tại các mốc 15, 30 và 60 phút, xem số mẫu chuột trong 120 giây cuối, thời gian từ lần ghi cuối và số lần đặt lại camera từ đầu đoạn. Đổi bộ lọc GPU sẽ bắt đầu đoạn mới.
- Nếu có ít hơn 100 mẫu chuột, ứng dụng báo chưa đủ thao tác gần đây. Lịch sử cũ vẫn đọc được và có nhãn riêng.

Dựng solution ở Release không cảnh báo và chạy Tests đạt 15.224 kiểm tra lõi. JournalChecks đã kiểm tra các mốc 0, 99 và 100 mẫu, số lần đặt lại 0, 1 và 3, cả trường hợp ngừng chuột 898 giây mô phỏng. Chưa đo trên điện thoại thật. Tiếp theo chạy package.ps1, thử bản vá, xác minh chữ ký, GitHub Actions và Release công khai.

# v1.47.0 · Chỉ học từ đúng ứng dụng đang chơi

- Lịch sử dừng đoạn đo khi không còn xác định được ứng dụng trên điện thoại hoặc định danh đã thay đổi. Khi xác nhận lại game, ứng dụng mở một đoạn mới.
- Auto bỏ qua những giây chưa rõ ứng dụng, kể cả lúc ADB phản hồi chậm. Giữ nguyên video, bộ phím và tùy chọn lưu.

Dựng toàn bộ solution và chạy 15.218 kiểm tra lõi. Ca JournalChecks.CheckFocus xác nhận hai phiên mất định danh còn 55 mẫu tốt mỗi phiên. Đối chứng bỏ khung có định danh vẫn chọn 1280 px. Chưa đo trên điện thoại thật. Tiếp theo chạy package.ps1, thử bản vá, xác minh chữ ký, GitHub Actions và Release công khai.

# v1.46.0 · Phục hồi FPS sau nhiều lần máy nóng

- Khi pin nguội, Auto có thể thử lại từng bước 60 → 90 → 120 FPS qua USB và Wi-Fi. Mỗi bước cần nhiệt độ mới dưới 40 °C, ít nhất 90 giây ổn định, còn dư hiệu năng và đang nghỉ điều khiển. Wi-Fi cần cả tín hiệu RTT tốt.
- Giữ mức an toàn sau lần tăng bị lỗi, giới hạn số chu kỳ và giải thích khi ngừng thử. Giữ cấu hình thủ công và trần USB đã học.

Dựng toàn bộ solution ở Release, không cảnh báo. Tests đạt 15.218 kiểm tra gồm sáu chế độ Wi-Fi, USB thường và nhanh, có hoặc tắt lưu lịch sử. Chưa đo trên điện thoại thật. Tiếp theo chạy package.ps1, thử bản vá, xác minh chữ ký, GitHub Actions và Release công khai.

# v1.45.0 · Lia lại ổn định sau khi dừng chuột

- Giảm nhảy tâm sau khi nghỉ ngắn ở Precision, Custom, Adaptive và Fine. Phân biệt thời gian ngừng di chuột với thời gian nhận nhiều mẫu cùng lúc.
- Giữ quy tắc gửi ngay, không thay đổi độ nhạy X/Y đã lưu. Độ chính xác khi chưa có mẫu gần đây vẫn phụ thuộc tần số và cách Windows giao dữ liệu.

Đã chạy Tests và Tests --cfg với 15.014 kiểm tra lõi. Xem QUALITY.md để phân biệt phép thử 38.220 cặp sau nghỉ với 41.160 cặp chưa có nhịp. Chưa đo trên điện thoại thật. Tiếp theo chạy package.ps1, thử bản vá, xác minh chữ ký, GitHub Actions và Release công khai.

# v1.44.1 · Bảo vệ hồ sơ và lựa chọn lưu lịch sử

- Đọc tệp chính hợp lệ ngay cả khi bản dự phòng bị khóa. Tự phục hồi bộ phím theo bản lưu nguyên vẹn mới nhất, giữ lệnh hoàn tác riêng.
- Khi mất hồ sơ hoặc không đọc được lựa chọn đã lưu, ứng dụng cảnh báo và tắt lịch sử USB, Wi-Fi, GPU cùng Smart FPS. Chỉ bật lại nếu bạn muốn.

Đã chạy dotnet run --project Tests -c Release, đạt 13.974 kiểm tra gồm tệp khóa, đảo thời gian tệp và sáu cách làm mất lựa chọn. Chưa đo trên điện thoại thật. Tiếp theo chạy package.ps1, thử bản vá, xác minh chữ ký, GitHub Actions và Release công khai.

# Phát hành Community v1.40.1 đến v1.44.0 · 31/12/2026

Hoàn tất năm GitHub Release công khai. Latest là v1.44.0. Bảng dưới thay cho các ghi chú chuẩn bị trước đó. Mỗi bản có ZIP, Setup, 30 gói vá và ba tệp xác minh. Đã đối chiếu tag, commit, GitHub Actions, tên, kích thước và SHA-256 của 175 tệp. Setup chưa ký Authenticode. Danh sách SHA-256 cho trình cập nhật được ký ECDSA.

| Bản | Commit | Kiểm tra lõi | GitHub Actions | Bản vá liền trước (byte) |
|---|---|---:|---|---:|
| [v1.40.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.40.1) | `c7be709` | 13.659 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52895465647) | 853.609 |
| [v1.41.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.41.0) | `e2cf1a2` | 13.839 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52897161005) | 873.893 |
| [v1.42.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.42.0) | `916b455` | 13.847 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52898924557) | 872.268 |
| [v1.43.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.43.0) | `f3a0240` | 13.851 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52900680600) | 857.976 |
| [v1.44.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.44.0) | `99662ad` | 13.954 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52902643192) | 876.136 |

## Kết quả kiểm thử và cập nhật

- Mỗi bản chạy scripts/package.ps1 gồm scripts/check.ps1, thử WPF, D3D11, cài đặt cách ly, phục hồi và Android mô phỏng qua USB, Wi-Fi. Thử lại ZIP với scripts/audit-package.ps1, scripts/smoke.ps1, Tests --cfg và dùng scripts/sign.ps1, scripts/release.ps1, scripts/release.ps1 -Publish sau khi CI đạt.
- Tests --verify-latest tải lại và xác minh Setup, ZIP từng bản. Tests --replay-update chạy tổng cộng 20 lượt ngoại tuyến và trực tuyến. Từng bản nâng từ bản liền trước. v1.44.0 thử thêm từ v1.40.0, v1.40.1, v1.41.0, v1.42.0 và v0.42.1. Kiểm tra phục hồi sau lỗi khởi động giả lập trước khi công khai và mở lại bản mới bằng bản vá đã tải.
- Windows từ chối thay App/Session.cs khi Git chuyển sang v1.42.0 và v1.44.0. Đã đối chiếu nội dung nguồn, cập nhật đúng tệp còn thiếu và kiểm tra toàn bộ cây Git trùng commit đích trước khi đóng gói. Không thay tag công khai.

## Đối chứng sáu vấn đề

1. Khóa đọc hồ sơ, mở khóa rồi thử lưu trước khi đọc lại. Tệp còn nguyên X 1,72, 90 FPS, tắt lịch sử. Đọc lại thành công. Chỉ thay tùy chọn dùng mốc .settings riêng với .previous của bộ phím.
2. Trên DLL từ ZIP v1.41.0 và v1.44.0, bản sao CFG có X 1,30, Y 1,14, 800 DPI. 417 cú lia mô phỏng giữ W+D, bắn và ngắm, nhả hết bốn điểm. Ở 1.000 Hz gửi 120 Hz, 1920×1080, Custom nhận đều hoặc dồn 16 mẫu × 4 đều đi 96 px. Precision hai nhóm 16 mẫu tăng từ 329 lên 370 px khi đổi 8 thành 9 đơn vị. Cả hai ZIP cho cùng kết quả trên 41.160 cặp. Còn 2.600 cặp lệch trên 1 px, lớn nhất 35 px. Xem QUALITY.md.
3. Auto từ chối 120 báo cáo trải trên 239, 477, 596 giây hoặc dồn trong 60 giây. Phiên cũ thiếu chứng cứ liên tục vẫn xem được.
4. Lượt đo ba phút chuyển ứng dụng sau 90 giây chỉ giữ 90/180 mẫu. Thiếu định danh thì ghi rõ chỉ đo luồng video. Không tự bật báo cáo nền.
5. Ba đoạn đổi màu GPU dùng mốc riêng. Không ghi lại 256 mẫu cũ khi ngừng lia. Trường hợp chỉ có một phiên để trống ô B.
6. Mô phỏng Wi-Fi Cân bằng, màn 120 Hz, mở ở 44 °C, sau 120 giây ổn định ở 36 °C và RTT tốt có thể thử 90 FPS. Kiểm tra thêm bước 120, giới hạn màn, cấu hình thủ công, không đủ điều kiện và quay về mức trước.

**Chưa kiểm chứng trên thiết bị thật.** Không có điện thoại ADB đã cấp quyền trong đợt này. Tiếp theo thực hiện DEVICE-TEST.md với cùng game qua USB và Wi-Fi, đo FPS hiển thị, độ trễ bấm đến hình, nhiệt và tải GPU. Ghi rõ model, độ phân giải, codec, thời lượng và cấu hình chuột. Không suy diễn số đo trò chơi từ bài thử trên PC.

# Chuẩn bị v1.44.0 · Phục hồi Wi-Fi sau khi điện thoại nguội

- Wi-Fi Auto có thể tăng từng bước 60 → 90 → 120 FPS khi trần ban đầu bị giới hạn bởi nhiệt và thiết bị đáp ứng được.
- Cần nhiệt độ pin mới, nhịp chiếu ổn định, RTT tốt khi bật đo Wi-Fi và nghỉ thao tác với chuột đã mở khóa. Giữ giới hạn thủ công và cấu hình đã đo riêng cho game.
- Không tăng độ phân giải hay bitrate cùng lần nâng trần. Mức thử lỗi có thể quay lại cấu hình trước.

Đã chạy kiểm tra lõi bằng dotnet run --project Tests -c Release. Tiếp theo chạy scripts/package.ps1, thử nâng cấp, kiểm tra GitHub và xác minh theo DEVICE-TEST trên thiết bị thật.

# Chuẩn bị v1.43.0 · Tách độ trễ chuột theo từng đoạn GPU

- Mỗi đoạn lịch sử có số thứ tự và thời gian đến giây. Sau khi đổi bộ lọc hoặc màu, cần ít nhất 100 mẫu mới để báo độ trễ chuột.
- Nếu chỉ có một phiên, để trống B và hướng dẫn dùng bài thử GPU. Lịch sử GPU vẫn mặc định tắt.

Đã chạy kiểm tra lõi bằng dotnet run --project Tests -c Release. Tiếp theo chạy scripts/package.ps1, thử nâng cấp, kiểm tra GitHub và xác minh theo DEVICE-TEST trên thiết bị thật.

# Chuẩn bị v1.42.0 · Auto kiểm tra độ phủ và nhận diện game khi đo

- Loại các lượt thiếu mốc liên tục khỏi quyết định Auto. Dữ liệu cũ thiếu bằng chứng vẫn có thể xem.
- Giữ kiểm tra ứng dụng khi bạn chủ động đo ba phút. Nếu không nhận diện được, kết quả ghi rõ chỉ đo luồng video. Hủy hoặc hoàn tất sẽ dừng yêu cầu này.

Đã chạy kiểm tra lõi bằng dotnet run --project Tests -c Release. Tiếp theo chạy scripts/package.ps1, thử nâng cấp, kiểm tra GitHub và xác minh theo DEVICE-TEST trên thiết bị thật.

# Chuẩn bị v1.41.0 · Giữ quãng lia ngắn khi chuột gửi dồn

- Sửa hiện tượng tăng đầu vào từ 8 lên 9 nhưng Precision quay ít hơn. Giữ hệ số X và Y của bộ phím.
- Dùng nhịp gần nhất khi có căn cứ. Cú lia đầu thiếu thời gian vẫn có sai số. Raw và Competitive phù hợp nếu muốn tránh ước lượng tốc độ.
- Lịch sử cũ vẫn xem được. Auto học lại nhịp chuột từ phiên bản này.

Đã chạy kiểm tra lõi bằng dotnet run --project Tests -c Release. Tiếp theo chạy scripts/package.ps1, thử nâng cấp, kiểm tra GitHub và xác minh theo DEVICE-TEST trên thiết bị thật.

# Chuẩn bị v1.40.1 · Bảo vệ hồ sơ khi không đọc được tệp

- Tạm dừng chỉnh sửa và lưu nếu tệp đang bị khóa. Tự đọc lại hoặc bấm Đọc lại hồ sơ khi tệp sẵn sàng.
- Lưu mốc tùy chọn riêng, giữ mốc khôi phục bộ phím khi chỉ đổi FPS hoặc tùy chọn video.

Đã chạy kiểm tra lõi bằng dotnet run --project Tests -c Release. Tiếp theo chạy scripts/package.ps1, thử nâng cấp, kiểm tra GitHub và xác minh theo DEVICE-TEST trên thiết bị thật.

# Phát hành Community v1.36.1 đến v1.40.0 · 31/12/2026

Đã phát hành công khai năm bản. Latest là v1.40.0. Kết quả này thay cho các ghi chú chuẩn bị ở dưới. Mỗi bản có Setup, ZIP, ba tệp xác minh và 30 bản vá. Đã đối chiếu tag, commit, trạng thái GitHub Actions, tên, kích thước và SHA-256 của cả 175 tệp. Đã tải lại Setup và ZIP, xác minh bằng danh sách SHA-256 ký ECDSA. Bộ cài Windows chưa có chữ ký Authenticode.

| GitHub Release | Commit | Kiểm tra lõi | GitHub Actions | Bản vá liền trước (byte) |
| --- | --- | ---: | --- | ---: |
| [v1.36.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.36.1) | `0ef8258` | 12.687 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52776511431) | 851.922 |
| [v1.37.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.37.0) | `9b07077` | 13.583 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52779076892) | 852.883 |
| [v1.38.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.38.0) | `a8564aa` | 13.597 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52781671303) | 855.089 |
| [v1.39.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.39.0) | `0e29d5b` | 13.632 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52784230379) | 856.590 |
| [v1.40.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.40.0) | `96a9c86` | 13.652 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52800220071) | 867.911 |

## Kiểm tra phát hành và phục hồi

- Chạy `scripts/package.ps1` gồm `scripts/check.ps1`, WPF, D3D11, bộ cài cách ly, kiểm tra tệp bị khóa và phiên Android mô phỏng qua USB, Wi-Fi. Lần đầu v1.36.1 bị hộp thoại chọn ứng dụng của Windows giữ tiêu điểm. Đã đóng hộp thoại đó và chạy lại toàn bộ, giữ kiểm tra tiêu điểm.
- Chạy `scripts/audit-package.ps1`, `scripts/smoke.ps1` trên ZIP, `Tests --cfg` với CFG riêng, `scripts/sign.ps1`, `scripts/release.ps1` rồi `-Publish` sau khi CI thành công. Kiểm tra từng bản bằng `Tests --verify-latest` và `Tests --replay-update`. Tổng 20 lượt ngoại tuyến và trực tuyến. Mỗi bản thử từ bản liền trước. v1.40.0 thử thêm từ v0.42.1, v1.36.0, v1.36.1, v1.37.0 và v1.38.0. Đã khôi phục bản cũ sau lỗi khởi động mô phỏng và khởi động lại thành công khi áp dụng bản vá thật.
- Thử khóa tệp hồ sơ, đổi máy, hoàn nguyên, lưu lại. Thử khóa chuột sau 5 giây trên cửa sổ 180 giây và trễ giao diện 510 ms. Video đủ 180 mẫu, khoảng lia đúng 175 giây và 5.250 mẫu giả lập. Mốc có 120 báo cáo kéo dài 143 hoặc 179 giây bị loại riêng. Thử lưu GPU riêng theo chế độ, đổi màu, chia đôi và xóa lịch sử.

## Đối chứng đầu vào và giới hạn

- Dùng bản sao trong RAM của `gialap.cfg`, 4 nhóm, X 1,30 Y 1,14, 800 DPI. Không chạy script nhập. Bộ thử mở rộng cục bộ chạy 82.320 đường trên mỗi ZIP từ v1.36.0 đến v1.40.0, ghép 41.160 cặp với W+D, phải bắn, trái ngắm, lia ở nhịp mô phỏng 120 Hz, 1920×1080. Từ v1.37.0 đến v1.40.0 cho cùng kết quả. Số cặp sai trên 1 px giảm từ 6.978 còn 3.120. Raw, Competitive, Smooth và Fine đều trong 1 px. Còn 1.257 cặp Precision, 1.150 Adaptive và 713 Custom. Đợt ngắn chưa biết thời gian có thể lệch tới 62 px. Bộ thử hồi quy trong kho nằm ở `Tests/BurstAimChecks.cs`, xem thêm [QUALITY](QUALITY.md).
- Đường TCP nội bộ qua TouchLink, v1.40.0 Adaptive, 180 giây sau làm nóng, 21.600 mẫu từ đầu vào mô phỏng đến ghi socket PC. p95 0,11 ms, p99 0,12 ms, cực đại 2,1727 ms. Không kẹt khi nhả xen kẽ. Không bao gồm thời gian đợi chuột thật, USB, Wi-Fi, Android hoặc hiển thị.
- Chưa có điện thoại được cấp quyền ADB khi kiểm tra. Bước tiếp theo là [đối chứng trên máy thật](DEVICE-TEST.md) và kiểm tra các cú lia rất ngắn. Chưa kết luận FPS game, độ trễ bấm đến hình, mức giảm do GPU hay tương đương BlueStacks. Giữ lịch sử GPU mặc định tắt và tôn trọng lựa chọn đo riêng từng kết nối.

# v1.40.0 · Lịch sử GPU theo từng chế độ hình ảnh

Đã build, 13.652 kiểm tra, CFG bốn nhóm và smoke WPF gồm xem lịch sử GPU độc lập. Chưa có thiết bị Android được cấp quyền. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# v1.39.0 · Phục hồi hình ảnh khi nghỉ chơi

Đã build, 13.632 kiểm tra và CFG. Kịch bản giả lập USB Auto trở về 1600 px ở trần 120. Wi-Fi 60 giây có 9 lần đủ điều kiện trên 10 lượt giả lập. Mẫu pin cũ không cho tăng tải. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# v1.38.0 · Đo đúng khoảng chơi và thời gian lia

Đã build, 13.597 kiểm tra, CFG và thử WPF riêng. F1 sau 5 giây thu 5.250 mẫu giả lập trong 175 giây. Lịch sử 120 mẫu kéo dài 143 hoặc 179 giây đều bị loại tại mốc lỗi. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# v1.37.0 · Lia tâm theo từng trục khi Windows gom tín hiệu

Build, 13.583 kiểm tra và CFG đạt. Phát lại 82.320 đường chuột mô phỏng, xem QUALITY để biết giới hạn. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# v1.36.1 · Bảo vệ bản nháp bộ phím

Đã build Release, chạy Tests (12.687 kiểm tra), CFG riêng 4 nhóm và smoke WPF khóa tệp, chuyển thiết bị, hoàn nguyên và ghi lại. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# Phát hành Community v1.32.1 đến v1.36.0 · 30/12/2026

Đã phát hành công khai và xác minh cả năm bản. GitHub Latest là v1.36.0. Bảng này cập nhật kết quả cho các mục chuẩn bị bên dưới. Mỗi bản có Setup, ZIP, ba tệp xác minh và 30 bản vá. Cả 175 tệp khớp tên, kích thước và SHA-256. Từng tag trỏ đúng commit phát hành. Đã kiểm tra chữ ký ECDSA trên danh sách băm và tải lại Setup, ZIP. Setup chưa ký Authenticode.

| GitHub Release | Commit | Kiểm tra lõi | GitHub Actions | Bản vá liền trước (byte) |
| --- | --- | ---: | --- | ---: |
| [v1.32.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.32.1) | `7ca64a4` | 11.702 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52747679809) | 833.547 |
| [v1.33.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.33.0) | `79fae00` | 12.546 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52751641222) | 837.426 |
| [v1.34.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.34.0) | `9779327` | 12.657 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52754003760) | 840.239 |
| [v1.35.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.35.0) | `d65404a` | 12.675 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52756204272) | 853.593 |
| [v1.36.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.36.0) | `315b6a0` | 12.687 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52758959673) | 885.399 |

## Kiểm tra bản phát hành

- Chạy scripts/package.ps1 gồm scripts/check.ps1, D3D11, WPF, bộ cài cách ly, mô phỏng USB và Wi-Fi. Đã kiểm tra khôi phục khi bị khóa tệp và gặp lỗi khởi động. v1.33.0 có lượt kiểm thử không giành được focus do hộp thoại chọn ứng dụng của Windows. Đã đóng hộp thoại và chạy lại đầy đủ, giữ nguyên kiểm tra focus.
- Chạy scripts/audit-package.ps1, scripts/smoke.ps1 trên ZIP, Tests --cfg, scripts/sign.ps1, scripts/release.ps1 kiểm tra rồi -Publish sau khi CI đạt. Đối chiếu tag, commit, trạng thái công khai, GitHub Actions, danh sách tài sản và Tests --verify-latest cho mỗi bản.
- Tests --replay-update đã qua 20 lượt, gồm 10 cặp ngoại tuyến và trực tuyến. Thử từng bước từ v1.32.0 đến v1.36.0 và nâng thẳng lên v1.36.0 từ v0.42.1, v1.32.0, v1.32.1, v1.33.0, v1.34.0. Sáu đường tới bản cuối đều khởi động và khớp 657 tệp. Lượt ngoại tuyến thử cả lỗi khởi động để kiểm tra quay lui.
- Mô phỏng khóa xóa pending.bin khi nâng v1.31.0 → v1.32.0 → v1.32.1 bằng gói đã ký. Mã 32 được tái hiện, kiểm tra lại hai lần sau nhả khóa vẫn nhận đúng bản đã xác nhận và dọn được giao dịch cũ. Nếu người dùng sửa tệp hoặc giao dịch cũ thiếu chuỗi xác nhận hợp lệ, phần mềm vẫn giữ bản sao và có thể cảnh báo.

## Đối chứng trên Windows

- Thử trực tiếp các DLL trong gói. USB Auto với chiều rộng đầu vào 960, 1280, 2400 px và 2, 3, 4, 6 lần hạ tải. Số ca trở lại đúng trần và kích thước tăng từ 4/12 ở v1.32.0 lên 12/12 từ v1.32.1. Bitrate có thể thấp hơn mức ban đầu.
- Dùng CFG của người dùng, X 1,30, Y 1,14 và 800 DPI. Giữ W+D, phải bắn, trái ngắm và lia 32 báo cáo xen kẽ bước 1 và 2. So gửi đều với cụm 8 tại 125, 250, 500, 1.000, 2.000, 4.000, 8.000 Hz, khoảng 1, 49, 50, 51 µs, bốn chế độ chuột, đầu ra 1920 × 1080, xả ở 120 Hz. Số cặp X/Y lệch quá 1 px giảm từ 52/112 khi không đánh dấu cụm và 44/112 khi đánh dấu ở v1.32.0 xuống 0/112 trong cả hai nhóm từ v1.33.0. Đây là tọa độ lệnh chạm mô phỏng.
- Dùng LookFrames, TouchEngine và TouchLink.WriteLoop từ ZIP để gửi qua TCP nội bộ, thử hai thứ tự nhả. Tám lượt 9 giây ở 120 lượt/giây, mỗi lượt 1.080 mẫu, chế độ Thích ứng và Thi đấu. p99 của v1.32.0 từ 0,10 đến 0,12 ms, v1.33.0 từ 0,10 đến 0,11 ms. Chênh lệch này chưa đủ kết luận tăng tốc. Ở v1.36.0, thử liên tục 180 giây tại 120 lượt/giây, chế độ Thích ứng. Ghi đủ 21.600 mẫu, p95 0,09 ms, p99 0,10 ms, đỉnh 0,187 ms. Không có điểm chạm bị giữ sau khi nhả. Bài thử này chỉ đo từ cụm tín hiệu mô phỏng đến khi PC ghi xong, chưa tính thời gian chờ khung, USB, Wi-Fi hay xử lý trên Android.
- Mô phỏng Wi-Fi đủ sáu chế độ. Từ v1.34.0, mỗi lần đủ điều kiện sau giảm trần 60 đều thử 90 rồi 120 ở lượt ổn định kế tiếp. Từ 30 thử 45 trước. Hồ sơ chung đã học USB 60 vẫn chọn được Wi-Fi trần 120. Đã thử trần tay, thao tác đang bận và quay lui.
- Trên DLL v1.35.0 và v1.36.0 thử 2.880 tổ hợp của đường truyền, mức Lite, nhiệt độ, màn hình PC, Hz Windows, Hz Android và game. Cả hai trang cùng cho đối chiếu 24 trường hợp, loại 2.856 trường hợp. WPF kiểm tra đổi luồng, báo cáo trễ, thiếu thời gian dựng, đủ 180 báo cáo và đếm lần mở lại video.
- Chưa có Android được ADB cấp quyền trong đợt kiểm tra. Chưa đo FPS game, độ trễ bấm đến hình, góc quay so với BlueStacks, nhiệt thực hoặc độ ổn định dài hạn. Việc tiếp theo là [đối chứng trên điện thoại](DEVICE-TEST.md) qua USB và Wi-Fi, tách Gốc, Lite, Super Sharp và các mốc 15, 30, 60 phút. Giữ nguyên tùy chọn tắt tự đo và lưu lịch sử.

# v1.36.0 · Đo nhịp chiếu và độ trễ bốn điểm trong ba phút

Đã dựng Release không cảnh báo, qua 12.687 kiểm tra lõi, nhập CFG và chạy scripts/smoke.ps1. Đã thử biên thời gian, đổi luồng, trễ hiển thị, 49.500 mẫu lia và thiếu dữ liệu dựng hình. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# v1.35.0 · So GPU Super Sharp trong cùng điều kiện chơi

Đã dựng Release không cảnh báo và chạy 12.675 kiểm tra lõi. Thử sai game, Hz, màn hình, nhiệt độ đã thiếu, vượt ngưỡng và thay đổi trong một mẫu. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# v1.34.0 · Khôi phục Wi-Fi từng nấc và tách dữ liệu USB

Đã dựng Release, chạy Tests. Mô phỏng sáu chế độ giảm còn 60 rồi lên 90 và 120, chặn khi bận, thử lại từ 30 và quay lui. Kiểm tra riêng lựa chọn tay, nhiệt và đặt lại từng phần. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# v1.33.0 · Lia tâm ngắn ổn định khi tốc độ chuột thay đổi

Đã dựng Release, chạy Tests và --cfg. Qua 12.546 kiểm tra lõi, hai lượt mô phỏng 7.200 giây, lia 32 bước đều và xen kẽ ở 125–8.000 Hz trong ngưỡng 1 px. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# v1.32.1 · Phục hồi USB và dọn bản cập nhật nối tiếp

Đã chạy Tests, dựng Release và scripts/test-recovery.ps1. Qua ca 960/1280 px sau 2–4 lần hạ, hai lần cập nhật nối tiếp với khóa xóa, sai băm và sửa tệp riêng. Cần kiểm tra gói, nâng cấp và GitHub trước khi xác nhận phát hành. Chưa đo Android thật.

# Phát hành Community v1.28.1 đến v1.32.0 · 30/12/2026

GitHub Latest đã xác minh là v1.32.0. Đối chiếu lại tag, commit, GitHub Actions, trạng thái công khai, tên, kích thước và SHA-256 của 175 tệp trên 5 Release. Mỗi bản có 35 tệp, gồm 30 gói vá. Đã tải lại Setup và ZIP, kiểm chữ ký ECDSA trên danh sách băm và băm từng gói. Setup chưa ký Authenticode.

| GitHub Release | Commit | Kiểm tra lõi | GitHub Actions | Bản vá liền trước (byte) |
| --- | --- | ---: | --- | ---: |
| [v1.28.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.28.1) | `54a3360` | 10.695 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52714960993) | 841.527 |
| [v1.29.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.29.0) | `a285a8e` | 11.535 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52726883766) | 832.539 |
| [v1.30.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.30.0) | `02d6ce5` | 11.618 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52728808858) | 833.265 |
| [v1.31.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.31.0) | `182ef44` | 11.635 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52730659713) | 834.145 |
| [v1.32.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.32.0) | `129bd6d` | 11.641 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52732799829) | 888.534 |

- Từng bản chạy scripts/package.ps1 gồm scripts/check.ps1, thử WPF, D3D11, khôi phục Windows, Setup cách ly, USB và Wi-Fi mô phỏng. Chạy scripts/smoke.ps1 trên ZIP, Tests --cfg, scripts/sign.ps1, scripts/release.ps1 kiểm tra và -Publish, Tests --verify-latest. Sau khi Windows Shell giữ focus ở lần đóng gói đầu, chương trình tích hợp chỉ yêu cầu chuyển tới chính cửa sổ mô phỏng rồi kiểm tra lại foreground. Đã chạy lại đầy đủ. Từ v1.32.0, CI dựng thêm engine và ứng dụng WPF.
- Tests --replay-update đạt 10 đường nâng cấp, mỗi đường chạy cả ngoại tuyến và trực tuyến. Bốn bước liền kề từ v1.28.0 đến v1.31.0, sau đó nâng lên v1.32.0 từ v0.42.1, v1.28.0, v1.28.1, v1.29.0, v1.30.0 và v1.31.0. Cả sáu đường cuối khớp 652 tệp, khởi động được. Gói vá từ v1.28.0 là 901.066 byte cộng siêu dữ liệu. Mỗi ca ngoại tuyến đều phục hồi được bản nguồn khi giả lập lỗi mở. Khi thử riêng gói vá có chữ ký từ v1.28.0 bằng bộ xử lý v1.28.1 với xác nhận sau WPF probe, khóa xóa pending.bin gây mã 32. Nhả khóa và gọi phục hồi vẫn giữ v1.28.1, mở lại được.
- Đối chứng Core.dll trong ZIP v1.28.0, v1.29.0 và v1.32.0 với bản sao gialap.cfg đã ghép điểm và FPS nhanh. Mô phỏng W+D, phải bắn, trái ngắm và lia từng trục, 1920×1080, 800 DPI, X 1,30 Y 1,14, nhịp gửi 120 Hz. So 32 báo cáo đơn vị giao đều với cụm 8, khoảng đọc 1, 49, 50, 51 µs. Bảy mức từ 125 đến 8.000 Hz, bốn chế độ Thi đấu, Thích ứng, Chính xác, Tùy chỉnh. Số cặp X/Y lệch quá 1 px trên 112 cặp lần lượt là 48, 0, 0. Đây là quãng dịch chuyển trong lệnh chạm.
- Kiểm tra trực tiếp trên DLL phát hành. USB Auto quay về mức ban đầu 1600 px, 30 Mbps, trần 120 sau 2–6 lần hạ trong mô phỏng. Wi-Fi cùng tỷ lệ mất khung và một lượt RTT xấu, ghi chậm cũ rồi ghi nhanh giữ 20 Mbps, nghẽn mới liên tiếp dẫn tới đề nghị 15 Mbps. So GPU từ chối khoảng mẫu 0,01 và 1,95 giây. WPF từ ZIP v1.32.0 nhập CFG, ghép điểm, mở FPS Competitive, tạo hai bản JSON cùng tên gốc, giữ nguyên băm CFG nguồn. JSON lưu đủ 32 nút, CFG ghi 20, báo 12 nút bỏ qua và 10 lưu ý.
- Chưa có điện thoại được ADB cấp quyền khi kiểm tra. Chưa đo FPS game, độ trễ tới hình, nhiệt và góc quay so với BlueStacks, chưa thử CFG trong trình đọc bên thứ ba hay cắt điện thật. Bước tiếp theo đo đối chứng USB, Wi-Fi và GPU trên Android thật theo [QUALITY](QUALITY.md), giữ quyền tắt tự đo.

# v1.32.0 · Xem thay đổi khi xuất CFG và lưu kèm JSON

Đã dựng Release không cảnh báo, chạy Tests và --cfg trên bản thử. Sau ghép và FPS nhanh, mẫu thử có 32 nút lưu JSON, CFG ghi 20, báo 12 mục bỏ qua và 10 lưu ý. Chưa kiểm tra trình đọc bên thứ ba. Tiếp theo đối chứng trên điện thoại theo QUALITY.md.

# v1.31.0 · Kiểm tra thời lượng từng lượt so GPU Super Sharp

Đã dựng Release, chạy Tests và --cfg trên bản thử. Kiểm tra 9 nhịp báo cáo, cả biên 114–126 giây và thay đổi mức lọc, Lite, màu, chia đôi hoặc bộ giải mã. Số FPS tạo cho bài thử chỉ kiểm tra logic. Tiếp theo hoàn thiện cảnh báo CFG.

# v1.30.0 · Phục hồi chất lượng USB và kiểm tra nghẽn Wi-Fi

Đã chạy dotnet build, Tests và --cfg trên bản thử. RecoveryChecks thử từ 3 đến 6 lần hạ USB, lỗi mở mức mới, nhiệt, trần thủ công và 1–300 mẫu ghi mỗi khoảng Wi-Fi. Chưa đo trên điện thoại thật. Tiếp theo kiểm tra thời lượng khi so GPU.

# v1.29.0 · Ổn định cú lia ngắn khi giữ bắn và ngắm

Đã dựng Release, chạy Tests và --cfg trên bản thử với 11.535 kiểm tra. Thử 32 báo cáo, 125–8.000 Hz, từng trục, 5 chế độ, 6 khoảng đọc, có và không có ranh giới cụm. Độ lệch tối đa cho phép 1 px trong ca này. Chưa đo độ trễ thật. Tiếp theo kiểm tra phục hồi USB và Wi-Fi.

# v1.28.1 · Giữ bản cập nhật đã mở thành công

Đã dựng Release không cảnh báo và chạy scripts/test-recovery.ps1 với lỗi chia sẻ 32, xác nhận hỏng, tệp bị sửa và ngắt trước khởi động. Chưa thử mất điện thật. Tiếp theo kiểm tra gói ký và độ nhạy khi lia ngắn.

# Phát hành Community v1.24.1 đến v1.28.0 · 30/12/2026

Đã xác minh GitHub Latest v1.28.0. Mỗi bản có 35 tài sản. Kiểm tra lại API GitHub khớp commit, tên, kích thước và SHA-256 cho 175 tệp. Đã xác minh chữ ký ECDSA của danh sách băm và tải lại Setup, ZIP cho từng bản. Setup chưa ký Authenticode.

| GitHub Release | Commit | Kiểm tra lõi | GitHub Actions | Bản vá từ phiên bản liền trước (byte) |
| --- | --- | ---: | --- | ---: |
| [v1.24.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.24.1) | `684c440` | 9.459 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52669701705) | 835.006 |
| [v1.25.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.25.0) | `5b64632` | 10.659 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52671356851) | 827.459 |
| [v1.26.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.26.0) | `956f517` | 10.668 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52672956405) | 826.452 |
| [v1.27.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.27.0) | `219374b` | 10.685 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52706957601) | 830.231 |
| [v1.28.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.28.0) | `c206823` | 10.695 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52708986062) | 847.629 |

- Đã chạy `scripts/package.ps1` bao gồm `scripts/check.ps1`, kiểm thử phục hồi Windows, smoke WPF, D3D11, USB và Wi-Fi mô phỏng, thử cài đặt cách ly và kiểm tra từng ZIP. Ký bằng `scripts/sign.ps1`. Kiểm tra `scripts/release.ps1`, công khai bằng `scripts/release.ps1 -Publish`, sau đó `Tests --verify-latest`. Đã chạy thêm `Tests --cfg` và thử giao diện nhập CFG trên ZIP v1.26.0, v1.28.0. Bài thử lịch sử đã được cập nhật để khai báo phiên bản của mẫu thử.
- `Tests --replay-update` đạt 10 đường nâng cấp cả offline và online. Bốn bước liên tiếp từ v1.24.0 đến v1.27.0. Nâng lên v1.28.0 từ v0.42.1, v1.24.0, v1.24.1, v1.25.0, v1.26.0 và v1.27.0 đều khớp 647 tệp và khởi động được. Đường trực tiếp từ v1.24.0 dùng gói vá 860.279 byte cùng siêu dữ liệu. Lỗi khởi động giả lập đều khôi phục được bản nguồn trong thử nghiệm ngoại tuyến.
- Đối chứng cục bộ bằng Core.dll trong ZIP v1.24.0 và v1.28.0 với bản sao gialap.cfg. Mô phỏng 1920×1080, 2 giây, 800 DPI, X 1,30 Y 1,14, 1.000 báo cáo/giây, gửi theo đồng hồ 120 Hz, giữ bốn điểm. Đọc xen kẽ 1 và 7 gói, trong nhóm cách nhau 1 µs. Thích ứng Y giảm sai lệch từ −13,35% xuống −0,16%. Mười lịch ngẫu nhiên 1–8 gói với hạt giống 100–109, độ lệch X trung bình của Chính xác từ −7,08% xuống −0,04%, Thích ứng từ −6,73% xuống −0,10%. Không suy ra độ trễ, tốc độ quay trong game hay FPS thực từ tọa độ mô phỏng.
- Chưa đo trên Android thật, so với BlueStacks, kiểm tra nhiệt khi chơi lâu, cắt điện vật lý hoặc xác nhận trường CFG riêng trong phần mềm khác. Tiếp theo đối chứng USB và Wi-Fi ở cùng game, màn hình, độ phân giải và codec theo [QUALITY](QUALITY.md), ghi riêng p99 tới ghi trên PC và độ trễ đến hình từ camera ngoài. Giữ quyền tắt đo.

# v1.28.0 · So sánh FPS, độ trễ và bộ lọc GPU sát hơn

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và Tests với 10.695 kiểm tra. Thử đúng 16.500 mẫu trong 60 giây mô phỏng, từ chối thời lượng sai, trùng khung bấm và thay đổi GPU không làm đổi hình. Chưa có đo độ trễ tới hình trên điện thoại thật. Tiếp theo kiểm chứng các cặp thiết bị theo QUALITY.md.

# v1.27.0 · Phục hồi chất lượng lúc nghỉ và loại mẫu trễ đã cũ

Dựng Release không cảnh báo. Tests đạt 10.685 kiểm tra, gồm các mốc 30, 31, 90 và 180 giây, USB 1600 → 1280 → 960 rồi phục hồi khi nghỉ, giữ giới hạn thủ công và thử lỗi. Chưa đo nhiệt khi chơi lâu. Tiếp theo đối chiếu thời lượng A/B.

# v1.26.0 · Auto học đúng bộ phím và cảnh báo khi xuất CFG

Đạt 10.668 kiểm tra lõi, dựng Release không cảnh báo. Đã thử tiến lùi lịch sử Auto và cả hai trạng thái giữ tâm trong BDuongStacks. Chưa thử trình nhập CFG bên ngoài. Tiếp theo xử lý tuổi mẫu và phục hồi chất lượng.

# v1.25.0 · Ổn định độ nhạy X và Y khi chuột dồn gói

Đã chạy dotnet run --project Tests -c Release, đạt 10.659 kiểm tra và thử thêm --cfg. Mô phỏng 1.000 Hz, nhịp 120 Hz, 1920×1080, 2.000 báo cáo, xen kẽ nhóm 1 và 7, gửi theo đồng hồ. Trục Y Thích ứng lệch −0,16% so với lịch đều, trước đây −13,35%. Chưa đo p99 trên điện thoại. Tiếp theo tách lịch sử Auto.

# v1.24.1 · Giữ tệp đã sửa khi phục hồi cập nhật

Đã chạy scripts/check-core.ps1 với 9.459 kiểm tra, gồm bài chạy Windows riêng thử xung đột ba lần, khóa tệp, thay đổi sau xác nhận và phục hồi. Chưa thử cắt điện vật lý. Tiếp theo kiểm tra chuột khi nhóm báo cáo không đều.

# Phát hành Community v1.20.1 đến v1.24.0 · 30/12/2026

Đã xác minh v1.24.0 là GitHub Latest. Mỗi Release công khai có 35 tệp. Kiểm tra lại trên API GitHub khớp commit, tên, kích thước và SHA-256 của cả 175 tệp. Đã tải lại Setup và ZIP để đối chiếu với danh sách băm có chữ ký ECDSA. Setup chưa có chữ ký Authenticode.

| GitHub Release | Commit | Kiểm tra lõi | GitHub Actions |
| --- | --- | ---: | --- |
| [v1.20.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.20.1) | `09d5b01` | 9.004 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52575041695) |
| [v1.21.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.21.0) | `3c582d5` | 9.336 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52578106653) |
| [v1.22.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.22.0) | `96eb8cb` | 9.352 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52580511274) |
| [v1.23.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.23.0) | `d1e5f1a` | 9.358 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52582706456) |
| [v1.24.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.24.0) | `5b8f8d2` | 9.459 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52585236859) |

- Đã chạy `scripts/package.ps1` gồm `scripts/check.ps1`, smoke WPF trên bản dựng và gói, kiểm tra D3D11, hai ca tích hợp với thiết bị giả lập, khóa DLL và phục hồi. Sau khi kiểm tra `scripts/release.ps1`, phát hành từng bản bằng `scripts/release.ps1 -Publish` rồi chạy `Tests --verify-latest` và `Tests --replay-update`. Đã sửa kiểm tra dấu A/B trước khi phát hành. Lượt kiểm tra tiêu điểm bị hộp thoại Windows can thiệp đã được chạy lại đầy đủ.
- Đạt 10 đường nâng cấp cả ngoại tuyến lẫn trực tuyến. Bốn đường đầu theo từng bước từ v1.20.0 tới v1.23.0. Sáu đường lên thẳng v1.24.0 từ v0.42.1, v1.20.0, v1.20.1, v1.21.0, v1.22.0 và v1.23.0 đều khớp 642 tệp và khởi động thành công. Từ v1.23.0 chỉ tải bản vá 849.519 byte cùng siêu dữ liệu. Ca ngoại tuyến đều phục hồi được bản cũ khi giả lập lỗi khởi động. Đã thử riêng `WindowsTests --boot` sau dừng tiến trình. Nhật ký phục hồi mới áp dụng khi **bản nguồn** từ v1.24.0 trở đi.
- `Tests --cfg` và phát lại trên Core.dll trong ZIP v1.24.0 với bản sao gialap.cfg. Mô phỏng 1920×1080, 1 giây, 1.000 báo cáo/giây, lia 120 Hz, từng nhóm 8 báo cáo cách nhau 1 µs. Sai lệch lớn nhất giữa lịch đều và dồn giảm từ 3,82% ở v1.20.0 xuống 0,13% trên năm chế độ và hai trục. Raw và Thi đấu giữ nguyên quãng. Ca 8 điểm chậm 20 ms ở độ sâu 8 giữ bước tối đa 24 px trên cả USB và Wi-Fi mô phỏng, trước đây là 144 px. Giữ thêm điểm có thể tăng số byte phải gửi.
- Chưa có Android được ADB cấp quyền. Chưa xác nhận FPS game, p99 hàng đợi trên đường truyền thật, độ trễ tới hình, hai màn hình, hai GPU, nhập CFG trong BlueStacks hoặc cắt điện vật lý. Bước tiếp theo là đo các cặp USB và Wi-Fi, hình gốc và Lite theo [QUALITY](QUALITY.md) trên cùng điện thoại và cảnh chơi. Không tự bật phép đo.

# v1.24.0 · Xem rõ phần CFG bị bỏ qua và phục hồi cập nhật

Dựng Release không cảnh báo. scripts/check-core.ps1 đạt 9.459 kiểm tra và ca tiến trình Windows bị ngắt. Đã thử WindowsTests --boot trong bản sao WPF, --cfg trên bản sao gialap.cfg, 100.000 vòng bốn điểm ở ba chế độ không cắt quãng. Chưa thử cắt điện vật lý, Android thật hoặc trình nhập của BlueStacks.

# v1.23.0 · So mức lọc GPU và độ trễ trong cùng khoảng chơi

Đạt 9.358 kiểm tra lõi, dựng Release và chạy smoke giao diện. Ca 120 lần ghi thời lượng sau khi đổi nhịp tái dùng bộ nhớ. Kiểm thử USB/Wi-Fi, hình gốc và Lite trong mô phỏng. Chưa đo p99 vật lý hoặc tải game thật, giữ nguyên nhịp mặc định. Tiếp theo xử lý xuất CFG và phục hồi cập nhật.

# v1.22.0 · Auto FPS và so sánh đúng điều kiện chiếu

Build Release, scripts/check-core.ps1 đạt 9.352 kiểm tra và smoke WPF đạt. Với lịch sử 1600×720, cặp 432×960 bị loại, cặp 960×432 vẫn hợp lệ. Chưa đối chiếu vật lý trên hai màn hình và GPU rời. Tiếp theo đo p10 và thời gian chờ trên từng kết nối.

# v1.21.0 · Giữ quãng lia khi dồn chuột và nghẽn đường gửi

Đã dựng Release và chạy scripts/check-core.ps1 với 9.336 kiểm tra. Phát lại gialap.cfg trên Windows ở 1.000 Hz, lia 120 Hz, 1 giây, đọc dồn 8 báo cáo, sai lệch quãng X/Y tối đa 0,13% so với đều. Ca nghẽn 1920×1080 giữ nguyên 8 điểm cách nhau 24 px trên cả hai đường mô phỏng. Còn phải đo p99 đường gửi trên máy thật. Tiếp theo kiểm tra lịch sử Auto FPS và điều kiện so sánh.

# v1.20.1 · Đo đúng nhịp lia và đối chiếu từng video

Đã dựng Release, chạy scripts/check-core.ps1 đạt 9.004 điều kiện. Kiểm tra chuyển 6 sang 3 ms với gói hoàn tất muộn, cặp khung trùng và dấu chênh lệch. Bước kế tiếp là kiểm tra quãng lia khi gói đến dồn. Chưa đo Android thật.

# Sau phát hành v1.16.1 đến v1.20.0

Ngày 29/12/2026, GitHub Latest là [v1.20.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.20.0). Cả năm bản Community Windows x64 đều công khai. Đã đối chiếu từng tag với commit, trạng thái Release, kích thước và SHA-256 của 35 tệp mỗi bản, tổng cộng 175 tệp. Chữ ký ECDSA xác thực danh sách SHA-256. Bộ cài chưa có chữ ký Authenticode.

| Bản | Commit phát hành | Kiểm tra Core | GitHub Actions |
| --- | --- | ---: | --- |
| [v1.16.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.16.1) | `473c675` | 8.791 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52520584225) |
| [v1.17.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.17.0) | `df8de98` | 8.801 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52522478342) |
| [v1.18.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.18.0) | `d65b4e1` | 8.812 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52524605919) |
| [v1.19.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.19.0) | `ac0c248` | 8.996 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52526654767) |
| [v1.20.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.20.0) | `df2dc72` | 9.001 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52529045826) |

- Mỗi bản chạy `scripts/package.ps1` gồm `scripts/check.ps1`, thử D3D11, giao diện, tích hợp bình thường và ngắt kết nối, thử lỗi mã 5 khi DLL USB đang được dùng và phục hồi sau lỗi cài đặt. Chạy thêm `scripts/audit-package.ps1`, `scripts/smoke.ps1` trên ZIP đã giải nén, `Tests --cfg`, `scripts/sign.ps1`, `scripts/release.ps1` rồi `scripts/release.ps1 -Publish` sau khi CI đạt. Dùng `Tests --verify-latest` tải và xác minh lại Setup và ZIP khi mỗi bản là Latest.
- Đã chạy `Tests --replay-update` cả cục bộ và trực tuyến cho 10 cặp. Gồm bốn bước liên tiếp từ v1.16.0 đến v1.19.0 và sáu đường trực tiếp lên v1.20.0 từ v0.42.1, v1.16.0, v1.16.1, v1.17.0, v1.18.0 và v1.19.0. Từng cặp đã thử khôi phục cục bộ sau lỗi khởi động giả lập. Sau nâng cấp trực tuyến lên v1.20.0, cả 637 tệp khớp bản đầy đủ. Gói từ v1.19.0 có 10 tệp thay đổi, 825.628 byte.
- Với bản sao gialap.cfg, 42 lượt X/Y sai số tối đa 1 px mỗi trục, 72 cặp tách trục có độ lệch chéo 0,0000% sau làm tròn. Mô phỏng 100.000 chu kỳ bốn điểm không bị cắt. Chuyển đổi CFG cơ bản giữ 25 điều khiển, bỏ qua 7 mục, không chạy script. Mã điều khiển vẫn dùng C# theo [kết quả đối chứng](INPUT-PERFORMANCE.md).
- ADB chưa có điện thoại được cấp quyền. Chưa đo FPS trò chơi, độ trễ đầu cuối, chênh lệch USB và Wi-Fi thật hoặc hiệu năng so với BlueStacks. Bước tiếp theo là [đo trên thiết bị](DEVICE-TEST.md) với cùng cảnh và hai lượt quay ngoài độc lập.

# v1.20.0 · Đối chiếu độ trễ từ bấm đến hình

Dựng Release với cảnh báo là lỗi, scripts/check-core.ps1 đạt 9.001 điều kiện, thử gialap.cfg trên bản sao và scripts/smoke.ps1 đạt. Đã thử hai lượt camera mô phỏng, thiếu mẫu, khác nhịp, đổi phía, p50 và p95 khác chiều, sửa và xóa dữ liệu. Bảng đo chi tiết đã kiểm tra cả hai kết nối và trạng thái tắt. Hai lượt thử chi phí thống kê cho CSV trùng nhau, xem [số đo PC](INPUT-PERFORMANCE.md).

Chưa có Android được cấp quyền và video đối chứng BlueStacks. Cần thực hiện [bài đo thiết bị](DEVICE-TEST.md) trên USB và Wi-Fi riêng để xác định FPS, độ trễ thật và mức chênh lệch. Giữ điều khiển bằng C# trong khi chưa có bằng chứng cần mô-đun native.

# v1.19.0 · Giảm việc chờ khi gửi điều khiển qua USB và Wi-Fi

Đã dựng Release, chạy scripts/check-core.ps1 đạt 8.996 điều kiện và scripts/integration.ps1 -WifiOnly. Đối chiếu p95/p99 hàng đợi với dữ liệu sắp xếp riêng qua các ngưỡng. Giữ lượt ghi đầu rồi xếp 181 gói và đóng đầu vào. Hai đường gửi đều khớp từng byte đến khi nhả điểm cuối. Đạt kiểm tra hẹn giờ chậm, biên bắn/nhả, F1 Wi-Fi và mất focus trên thiết bị mô phỏng. Cần đo trên thiết bị thật để kết luận mức cải thiện.

# v1.18.0 · Giữ đúng điểm ngắm trước khi bắn và nhả

Dựng Release và scripts/check-core.ps1 đạt 8.812 điều kiện. Bổ sung kiểm tra dữ liệu gửi cho USB và Wi-Fi, nhấn và nhả, cùng kích thước và sau xoay. Đối chiếu gói cũ, mới, đảo hướng, chuyển ngón, bước dài và tọa độ không hợp lệ. Chưa xác nhận cảm giác bắn trên Android thật.

# v1.17.0 · Gửi chuyển động đã đến hạn ngay trên luồng chuột

Đã dựng Release với cảnh báo là lỗi và chạy scripts/check-core.ps1 đạt 8.801 điều kiện. Mô phỏng 10.000 mốc mỗi mức 60/90/120/144/240 Hz, gồm trễ nhiều chu kỳ và hai yêu cầu trùng mốc. Thêm ca tích hợp giữ InputGate để làm chậm hẹn giờ và kiểm tra đợt kế tiếp. Cần đo p95/p99 trên điện thoại khi chơi. Không thêm thư viện điều khiển native.

# v1.16.1 · Chọn đúng cấu hình và giữ lựa chọn người dùng

Các commit từ `5ebe8b2` đến `304ac9f` sửa lỗi sau v1.16.0. Bản này gồm cả sửa số phiên bản ở tiêu đề và Hướng dẫn. Các bản thử C++ và Rust chỉ dùng trong phòng thử. [Đánh giá chuyển ngôn ngữ](INPUT-PERFORMANCE.md) ghi số đo, giới hạn và điều kiện cân nhắc chuyển mã.

- Đổi Hz Android thì gợi ý Auto từ bài đo cũ và phép thử giải mã không còn được áp dụng ngầm. Giữ hồ sơ để xem và giữ lựa chọn thủ công. Mở lại với dữ liệu thử 60 → 90/120 đã chọn lại trần 90/120. Áp dụng nhiều lần và hoàn tác FPS giữ lựa chọn Auto FPS mới nhất.
- Khi ngừng ngắm trên Wi-Fi, p95/p99 tổng của các lượt lia mới vẫn có thể hủy nhịp 240 Hz đã duyệt. Chỉ chuyển về 120 khi khóa lại. Đầu vào giả lập p95 tăng từ 3 lên 8 ms sau khi duyệt đã trở về 120 Hz ở cả hai nhánh có và không có thêm mẫu bốn điểm.
- Chọn lịch sử USB theo cấu hình sau khi áp dụng chế độ kết nối và Super Sharp. Ca Thi đấu xét đúng 24 Mbps và bỏ qua mốc 30 Mbps của cấu hình khác. Khi đủ bằng chứng, giữ chế độ nhanh, đệm và bitrate của mức đã chọn.
- Tách thông tin màn hình chính và dữ liệu không có ID. Dùng ngưỡng danh định 59/89/119 cho Auto và xét nhịp chuột, vẫn ghi số thật và giữ điều kiện chặt cho tổng kết dài. Bảng A/B 60 mẫu kiểm tra khác kết nối, cùng Hz và khoảng cách tối đa 20 phút.

Đã chạy `pwsh -NoProfile -File scripts/check-core.ps1` trong quá trình sửa và `pwsh -NoProfile -File scripts/check.ps1` trên bản cuối. Dựng Release, kiểm toán, 8.791 điều kiện, ký thử cấu hình, D3D11, smoke WPF, tích hợp cả hai ca bình thường và mất kết nối đều đạt. Lần đầu smoke dừng ở bảng A/B vì mẫu cũ thiếu Hz và thời điểm. Đã bổ sung dữ liệu, thử cả trường hợp cùng đường truyền và chạy lại toàn bộ thành công.

`dotnet run --project Tests -c Release --no-build -- --cfg "<CFG>"` trên tệp người dùng, không sửa nguồn. Sai số tối đa 1 px mỗi trục trong 42 lượt, chênh chéo 0,0000% sau làm tròn trong 72 cặp, 100.000 chu kỳ bốn điểm không bị cắt. Phép chuyển đổi cơ bản vẫn bỏ qua 7 mục. Đã đối chiếu lại các ca đánh giá trên Core.dll mới.

ADB chưa có Android được cấp quyền. Chưa đo FPS thực, thao tác tới hình ảnh hoặc tác động trên Wi-Fi/USB thật. Bước tiếp theo là [đối chứng thiết bị](DEVICE-TEST.md) và so p95/p99 ở từng đoạn chờ khi vừa chạy, bắn, ngắm và lia.

# Sau phát hành v1.12.1 đến v1.16.0

GitHub Latest là [v1.16.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.16.0). Năm bản Community Windows x64 đều phát hành công khai và đã đối chiếu tag, commit, kích thước và SHA-256 của 35 tệp mỗi bản. Đã tải lại Setup và ZIP, kiểm tra chữ ký ECDSA của danh sách SHA-256. Setup chưa có chữ ký Authenticode.

| Bản | Commit phát hành | Kiểm tra Core | GitHub Actions |
| --- | --- | ---: | --- |
| [v1.12.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.12.1) | `01edb64` | 8.372 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52430984801) |
| [v1.13.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.13.0) | `6c62930` | 8.467 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52432902210) |
| [v1.14.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.14.0) | `62389ca` | 8.498 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52434492337) |
| [v1.15.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.15.0) | `9d4731f` | 8.541 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52467384675) |
| [v1.16.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.16.0) | `183a832` | 8.601 | [Đạt](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52469353327) |

Đã chạy riêng từng bản bằng `scripts/package.ps1` gồm setup và check, kiểm toán gói, `scripts/smoke.ps1` trên ZIP, kiểm tra CFG riêng, `scripts/sign.ps1`, `scripts/release.ps1` và `-Publish`, `--verify-latest` và `--replay-update` offline, online. Đạt 10 lượt nâng cấp trực tuyến kèm khởi động và 10 lượt khôi phục khi giả lập lỗi khởi động. Đã thử trực tiếp lên v1.16.0 từ v0.42.1, v1.12.0, v1.12.1, v1.13.0, v1.14.0 và v1.15.0. Từ v1.12.0 cần bản vá 817.112 byte, từ v1.15.0 cần 814.341 byte.

Đối chiếu Core.dll trong ZIP v1.12.0 và v1.16.0 với bản sao cùng CFG. Trên PC, 500 mẫu ở 1.000 Hz, 800/1.600 DPI, nhịp lia 120/240 Hz, tăng tốc 25%, chỉ bù một trục. Sai lệch chéo cực đại khi tính quãng lia giảm từ 21,9534% xuống 0,0000% sau làm tròn. Mô phỏng màn hình 60/120 Hz ở ba định dạng đều chọn trần 60. Tắt Auto FPS giữ nguyên mức video USB khi chỉ bật lưu lịch sử. Mức Wi-Fi Thi đấu 60 FPS đã về 1280 px / 9 Mbps trên cấu hình thử.

`scripts/test-sharp.ps1 -Benchmark` trên Windows x64, RTX 3060, D3D11, NV12 tổng hợp 1280 × 720 ra 1920 × 1080, độ nét 20%, Lite và bảo vệ nén. Trong 10 giây, 1.200 lượt theo lịch 120 Hz, 150 mẫu GPU có p95 0,072 ms, p99 0,074 ms. Không dùng codec điện thoại. Mã Native giữ nguyên cả đợt. Chưa có máy Android đã cấp quyền khi kiểm tra. Còn phải đo [trong game](DEVICE-TEST.md) thời gian dài ở 60/90/120 Hz, đối chiếu USB, Wi-Fi và camera ngoài. Giữ tự đo theo lựa chọn người dùng.

**Thay đổi sau tag** · Cửa sổ và Hướng dẫn của tệp đã phát hành ghi cố định 1.0.0. Trình cập nhật và phiên bản tệp đọc đúng. Commit `ab6f8f8` trên main dùng phiên bản ứng dụng cho cả hai nhãn. Đã kiểm tra build Release, `scripts/check-core.ps1`, `scripts/smoke.ps1` và ảnh Hướng dẫn. Thay đổi này dành cho lần phát hành tiếp theo. Giữ nguyên toàn bộ tài sản công khai.

# v1.16.0 · Học nhịp chuột theo mẫu bốn điểm và chất lượng video

Đã kiểm tra điều kiện học nhịp, tách lựa chọn lưu và áp dụng lịch sử video, so p10 cùng p95/p99 bốn điểm, tính từ số khung quay nhập tay. Chạy `scripts/check-core.ps1` đạt 8.601 kiểm tra, `scripts/integration.ps1 -WifiOnly` xác nhận lấy mẫu tại socket rồi đặt lại. `dotnet run --project Tests -c Release --no-build -- --cfg` trên bản riêng cho sai lệch chéo tối đa hiển thị 0,0000% trong 72 cặp, sai số tọa độ tối đa 1 pixel mỗi trục trong 42 lượt khác, 100.000 chu kỳ không bị cắt. Đây là mô phỏng. Chưa có phép đo game hay camera ngoài trên máy thật. Xem [quy trình đối chứng](DEVICE-TEST.md).

# v1.15.0 · Đo nhanh USB và Wi-Fi theo cấu hình đang chọn

`dotnet build -c Release -warnaserror`, 8.541 kiểm tra, CFG cá nhân và smoke giao diện đạt trên bản phát triển. Đã tách báo cáo nhanh USB và Wi-Fi, bỏ so sánh khi lệch đệm, nhiệt, thông số hình hay thiếu mẫu. Xem [đối chứng](DEVICE-TEST.md) để đo 60/90/120 theo thiết bị và cùng cảnh. Còn thiếu thử nghiệm game dài, bộ lọc và camera. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.14.0 · Nhận diện đúng tần số đang dùng của Android

Dựng Release, 8.498 kiểm tra lõi cùng CFG, WPF. Ba dạng dữ liệu thử của màn hình 60/120 Hz đều chọn trần Auto 60. Thử danh sách bị cắt, CRLF, thông tin nhiều màn hình và giữ dữ liệu cũ nếu đọc lại thất bại. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.13.0 · Wi-Fi nhẹ hơn ở 30, 45 và 60 FPS

Dựng Release, 8.467 kiểm tra lõi và thử CFG. Đã đối chiếu khởi chạy nóng và hạ nhiệt từ 120 FPS, 5 cấu hình theo Hz và trần đã học. WPF kiểm tra 60 Hz, cảnh báo tải khi pin nóng và đệm 8 ms của Chất lượng cao. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.12.1 · Sửa gia tốc chéo và giữ lựa chọn lịch sử

Dựng Release, 8.372 phép kiểm tra lõi và bài CFG đạt. Mô phỏng giữ W+D, phải bắn, trái ngắm với bản sao CFG ở 800/1600 DPI, nhịp 120/240 Hz và tăng tốc 25% cho chênh lệch chéo từ 21,95% xuống xấp xỉ 0%. Đã thử lưu, mở lại và hoàn tác sau khi tắt lịch sử. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# Đã phát hành v1.8.1 đến v1.12.0

**[v1.12.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.12.0) là bản Community mới nhất khi kiểm tra.** Năm bản đều đã công khai dưới dạng Release, từng bản được kiểm tra khi là Latest. Đã đối chiếu tag với commit, tên, kích thước và SHA-256 của 175 tệp, gồm 150 bản vá. Đã tải lại Setup và ZIP từng bản qua --verify-latest và xác minh với bảng băm đã ký ECDSA. Setup chưa ký Authenticode.

| Release | Commit | Kiểm tra lõi | Nguồn liền trước | Bản vá (byte) |
| --- | --- | ---: | --- | ---: |
| [v1.8.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.8.1) | 4a9df78 | 7.829 | v1.8.0 | 731.712 |
| [v1.9.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.9.0) | aa290cf | 7.867 | v1.8.1 | 761.713 |
| [v1.10.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.10.0) | 3342e53 | 8.014 | v1.9.0 | 749.427 |
| [v1.11.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.11.0) | 335893c | 8.047 | v1.10.0 | 767.572 |
| [v1.12.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.12.0) | edacc92 | 8.059 | v1.11.0 | 788.611 |

- Mỗi bản đã chạy scripts/package.ps1 gồm scripts/check.ps1, giao diện, tích hợp, kiểm thử D3D11 và bộ cài, sau đó audit-package.ps1, smoke.ps1 trên bản giải nén, Tests --cfg, sign.ps1 và release.ps1. [GitHub Actions trên commit v1.12.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/actions/runs/52289702943) đã đạt.
- Tests --replay-update đã thử 10 đường nâng cấp, mỗi đường có cả mô phỏng lỗi khởi động rồi khôi phục ngoại tuyến và khởi động bản mới trực tuyến. Đã nâng thẳng từ v0.42.1, v1.8.0, v1.8.1, v1.9.0, v1.10.0 và v1.11.0 lên v1.12.0. Bản vá từ v1.8.0 là 816.786 byte.
- Thử CFG cá nhân ngoài Git. Trên v1.12.0 mô phỏng 100.000 chu kỳ bốn điểm, 42 lượt X/Y với sai số tọa độ gửi tối đa 1 px mỗi trục. Thử riêng bộ phím đã xuất rồi nhập lại với thư viện từ ZIP, mô phỏng 7.200 giây ở nhịp chuột 120 Hz, 2400 × 1080, không mất điểm giữ. Các số này chỉ mô tả bài thử trên máy tính.
- ADB chưa thấy điện thoại. Bước tiếp theo là [đối chứng thiết bị](DEVICE-TEST.md), đánh giá thực tế tần số, nhiệt, tốc độ khung hình và độ trễ trên USB và Wi-Fi. Giữ nguyên tùy chọn tắt đo. Khi có chứng thư ký mã, thử ký Setup có dấu thời gian trước khi phát hành bản mới.

# v1.12.0 · Giải thích kết quả phiên dài và kiểm tra tự động

Đã chạy scripts/check-core.ps1 trên bản lấy từ git archive, 8.059 kiểm tra lõi và thử cấu hình ký lỗi. Đã dựng toàn bộ dự án, thử CFG và giao diện WPF. Không có chứng thư ký mã Windows trên máy phát hành, chưa thử ký với dịch vụ đóng dấu thời gian thật. Chưa bật thêm bất cứ phép đo nền nào. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.11.0 · Ba chế độ chơi cho USB và Wi-Fi

Đã qua 8.047 kiểm tra lõi, dựng Release và thử CFG. Smoke WPF bấm cả ba nút, hoàn tác về trần 90 và ảnh gốc, kiểm tra mức Wi-Fi Thi đấu dự kiến rồi đặt tay. Mở lại trong đúng hồ sơ để xem thiết lập đã lưu. Hoàn tác chỉ tồn tại trong lượt chỉnh hiện tại. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.10.0 · Hiệu chỉnh chuột độc lập X và Y

Đã qua 8.014 kiểm tra lõi, thử WPF và CFG. Thử đổi hướng trục vuông góc khi đi chéo ở 800/1600/3200 DPI, 120 và 240 Hz trong bốn trạng thái chuột. Mốc 3% chỉ áp dụng cho quãng đường người chơi nhập. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.9.0 · Tách tần số Android, trần video và FPS hiển thị

Đã dựng bản Release và qua 7.867 kiểm tra. Thử 12 dạng thông tin màn hình, mất cảm biến nhiệt và cảnh báo có khoảng trễ chống lặp. Đã kiểm tra lại CFG. Tần số lúc đọc có thể khác khi game đổi chế độ giữa phiên. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.8.1 · Giữ thiết lập chuột và ổn định Wi-Fi Thi đấu

Đã dựng toàn bộ dự án, qua 7.829 kiểm tra và thử CFG. So hai cách áp dụng cùng một bộ phím, đảo vai trò chuột và tắt lịch sử. Đã mô phỏng mất khung bắt đầu trước, trong và sau lần đo RTT thứ hai. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# Đã phát hành v1.4.1 đến v1.8.0

**[v1.8.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.8.0) là bản Community mới nhất khi kiểm tra.** Cả năm Release đều công khai và trỏ đúng commit. Mỗi bản đã được kiểm tra khi là Latest. Đã đối chiếu tên, kích thước và SHA-256 của 175 tệp, gồm 150 bản vá. Đã tải lại Setup và ZIP từng bản, kiểm tra chữ ký bảng băm bằng khóa của ứng dụng.

| Bản Windows x64 | Commit | Kiểm tra lõi | Nâng từ | Byte tải vá | Tệp khớp sau vá |
| --- | --- | ---: | --- | ---: | ---: |
| [v1.4.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.4.1) | `bdfece7` | 7133 | v1.4.0 | 724157 | 617 |
| [v1.5.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.5.0) | `87161f6` | 7162 | v1.4.1 | 735938 | 618 |
| [v1.6.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.6.0) | `bd67403` | 7189 | v1.5.0 | 751637 | 619 |
| [v1.7.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.7.0) | `fe523f9` | 7315 | v1.6.0 | 753158 | 620 |
| [v1.8.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.8.0) | `6e2cd76` | 7393 | v1.7.0 | 805292 | 621 |

**Kiểm tra cập nhật.** Ngoài năm đường nâng cấp liền kề, v1.8.0 đã thử thêm từ v0.42.1, v1.4.0, v1.4.1, v1.5.0 và v1.6.0. Cả mười đường đều thử ngoại tuyến với lỗi khởi động giả lập để kiểm tra khôi phục, sau đó nâng cấp qua GitHub và kiểm tra khởi động. Mỗi bản có 30 nguồn vá, xem danh sách trong `scripts/delta-bases.txt` tại đúng tag.

**Lệnh kiểm chứng.** Đã chạy `scripts/package.ps1` với `scripts/check.ps1`, kiểm tra gói qua `scripts/audit-package.ps1` và `scripts/smoke.ps1`, ký bảng băm qua `scripts/sign.ps1`, sau đó chạy `scripts/release.ps1` và `scripts/release.ps1 -Publish`. Với Tests Release đã chạy `--cfg`, `--replay-update` và `--verify-latest`. Kiểm tra tích hợp gồm đường hình gốc và GPU, giữ bắn khi đổi ngắm, nhả khi mất focus, gán ba điểm trên năm nút chuột và nâng cấp khi DLL USB còn mở.

Đã sửa bốn tham chiếu cũ tới trạng thái rảnh tay trong Integration. Dựng lại `dotnet build BDuongStacks.slnx -c Release --warnaserror` rồi chạy lại trọn quy trình. Lúc kiểm tra cuối, ADB chưa liệt kê điện thoại nào.

**Bộ phím cá nhân.** Đã mở lại ứng dụng từ ZIP với `--smoke <thư-mục-tạm> --cfg <tệp>`. Trên v1.8.0, nhập 35 mục, chuyển thành 32 nút, bật 31 sau FPS nhanh và ghép bốn nhóm. Không chạy bốn script. Bảng FPS Competitive giữ đúng vị trí nút, phải bắn, trái ngắm, X 1,30 và Y 1,14. Đã đọc lại JSON bằng chính thư viện phát hành. CFG, JSON và ảnh thử ở ngoài Git và gói cài đặt.

**Giới hạn và bước tiếp theo.** Cùng vùng cân bằng Adaptive, 2400 × 1080, 800 DPI, 1.000 gói mỗi giây và nhịp 120 Hz trong 180 giây mô phỏng, số lần đặt lại điểm lia giảm từ 818 ở v1.4.1 xuống 251 ở v1.8.0. Phép thử quãng dịch tính sai số pixel từng trục trên lệnh chạm. Không dùng hai kết quả này thay FPS, góc quay hoặc độ trễ trong game. Cần [đo Android thật](DEVICE-TEST.md) trên cùng HUD qua USB và Wi-Fi, so Gốc với GPU Super Sharp, thử 5/20/40 cm/s và kiểm tra lại 90°/180°/360° theo từng game. Giữ nguyên lựa chọn tắt tự đo.

# v1.8.0 · Giữ nhịp 120 FPS khi chơi qua USB và Wi-Fi

Đã dựng Release, chạy 7.393 kiểm tra lõi, thử phục hồi USB, Wi-Fi, phân biệt GPU với khung mạng đến muộn. Với bộ phím CFG, kiểm tra 14.430 nhịp trong 42 tổ hợp, sai số dịch lớn nhất trên từng trục 1 pixel ở đầu ra PC. Đã chạy hai lượt mô phỏng 7.200 giây và 100.000 chu kỳ bốn điểm. Chưa đo độ trễ từ nút vật lý hay góc quay trong game. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.7.0 · Giữ bốn điểm khi giao tranh

Đã qua 7.315 kiểm tra lõi, WPF với CFG, nhóm sáu điểm phụ trong năm thứ tự chạm, đảo vai trò bắn ngắm, thao tác ở giới hạn 10 ngón và kiểm tra thứ tự khi nghẽn. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.6.0 · Hiệu chuẩn X/Y theo tốc độ vật lý

Đã dựng Release, qua 7.189 kiểm tra lõi, chạy hai mô phỏng 7.200 giây với CFG và thử WPF gồm nhập số, chọn trục, áp dụng vào bản thử và hoàn tác. Mục tiêu sai lệch 3% cần đo lại theo từng game. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.5.0 · Chuột 7.0 và đảo hướng Adaptive

Đã chạy 7.162 kiểm tra lõi và thử CFG trên PC. Ở 2400×1080, cùng đường rê 180 giây mô phỏng với vùng cân bằng Adaptive, từ 818 lần đặt lại còn 251. Thử 125–8.000 Hz, xử lý 120/240 Hz với chuyển động đổi hướng và đối chiếu XY mỗi nhịp. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.4.1 · Kiểm tra lia theo DPI và nhịp chuột

Đã dựng WPF Release và qua 7.133 kiểm tra lõi. Bản sao CFG qua 100.000 chu kỳ bốn điểm, hai bài 7.200 giây mô phỏng và kiểm tra thay đổi DPI. Chưa đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# Đã phát hành v1.0.1 đến v1.4.0

**[v1.4.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.4.0) đã lên GitHub Latest** cho Windows x64 Community. Năm bản dưới đây đều công khai, đúng commit và đã được xác minh khi lần lượt là Latest. Đã đối chiếu tên, dung lượng và SHA-256 của đủ 175 tệp, gồm 150 bản vá. Mỗi lần đều kiểm tra chữ ký bảng băm của ứng dụng và tải lại cả Setup và ZIP. v1.0.0 vẫn là bản thử cũ, không dùng làm nguồn vá trực tiếp. Người đang chạy bản thử dùng Setup hoặc ZIP mới.

| Phiên bản | Commit | Kiểm tra lõi | Nguồn nâng cấp | Byte tải vá | Tệp khớp sau vá |
| --- | --- | ---: | --- | ---: | ---: |
| [v1.0.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.0.1) | f1e6e2b | 6.934 | v0.105.0 | 776.334 | 612 |
| [v1.1.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.1.0) | 0d0fb46 | 7.102 | v1.0.1 | 725.226 | 613 |
| [v1.2.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.2.0) | 9d388ef | 7.110 | v1.1.0 | 728.236 | 614 |
| [v1.3.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.3.0) | 4f7efd0 | 7.120 | v1.2.0 | 729.853 | 615 |
| [v1.4.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.4.0) | 7919ed9 | 7.131 | v1.3.0 | 794.120 | 616 |

Đã thử 10 đường nâng cấp. Ngoài năm dòng trong bảng, thử trực tiếp lên v1.4.0 từ v0.42.1, v0.105.0, v1.0.1, v1.1.0 và v1.2.0. Tất cả khôi phục được bản cũ khi mô phỏng lỗi mở ứng dụng, nâng cấp ngoại tuyến và trực tuyến đều khởi động được. Đã chạy `scripts/package.ps1` gồm kiểm tra và thử tích hợp, `scripts/audit-package.ps1`, `scripts/smoke.ps1`, `scripts/sign.ps1`, `scripts/release.ps1` kiểm tra rồi `-Publish`, các chế độ `--cfg`, `--verify-latest` và `--replay-update` của Tests. Lượt dựng v1.1.0 có lần chưa lấy được tiêu điểm cửa sổ thử, đã chạy lại trọn quy trình cùng commit và qua cả hai lượt tích hợp. Không bỏ điều kiện kiểm thử.

**Bộ phím đã thử.** Ứng dụng từ ZIP v1.4.0 đã thử `--smoke <thư-mục-tạm> --cfg <tệp>` với cùng đầu vào cục bộ của bài kiểm tra lõi. Có 35 mục nguồn, 32 điểm được chuyển, ban đầu bật 25. Sau khi chọn FPS nhanh và ghép bốn nhóm, bật 31 điểm. Bốn script không chạy. Không đưa cấu hình, ảnh cá nhân hoặc bản ghi vào Git.

**Phạm vi số liệu.** Với cùng hai nút chuột và đường rê mô phỏng 180 giây ở 2400×1080, số lần đặt lại điểm chạm lia là 6.301 ở điểm gốc Classic và 818 ở vùng cân bằng Adaptive. Đó là số đếm phần mềm. Chưa có điện thoại được ADB nhận để đo FPS, trễ bấm tới hình hoặc góc quay trong game. Bước kế tiếp là [đối chứng trên Android](DEVICE-TEST.md) qua USB và Wi-Fi, so cùng DPI, HUD và góc 90°/180°/360° với BlueStacks. Vẫn cần tinh chỉnh đường tăng tốc và thời gian kích hoạt theo từng game. Giữ nguyên tùy chọn tắt tự đo.

# v1.4.0 · Chỉnh phím trực tiếp và căn nhóm

Đã dựng Release, chạy 7.131 kiểm tra lõi và thử nhập CFG, ghép nút và FPS nhanh qua giao diện. Hai lượt phát lại trên bản sao CFG, mỗi lượt 7,2 triệu mẫu theo đồng hồ mô phỏng và 864.000 nhịp, giữ nguyên ID ngón WASD, bắn và ngắm, không cắt chuyển động. Đây là dữ liệu kiểm thử trên PC. Chưa có số đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.3.0 · D-pad 2.0 và đổi hướng khi giữ bắn

Dựng Release và 7.120 kiểm tra lõi đạt, gồm đổi hướng chéo, khôi phục tốc độ sau F1, nhả sớm và nhập lại CFG. Ba lượt mô phỏng bốn điểm từ CFG đều đạt. Chưa có số đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.2.0 · Ngắm, lia và bắn

Đã dựng cả solution với cảnh báo thành lỗi và chạy 7.110 kiểm tra lõi, gồm hai chiều ghép nút, xung đột phím tắt và nhìn tự do giữ ba điểm còn lại. Chưa có số đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.1.0 · Chuột 6.0 và điều khiển vùng lia

Build Release, 7.102 kiểm tra lõi và ba lượt mô phỏng 10.000 chu kỳ bốn điểm từ CFG đạt, không kẹt chạm. Kiểm tra sai số từng trục trên lưới 2400×1080 ở 125–8000 Hz với nhịp xử lý 120 và 240 Hz. Chưa có số đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# v1.0.1 · Nhập bộ phím CFG và giữ mốc phiên chơi

Build Release, 6.934 kiểm tra lõi, thử CFG cá nhân trên bản sao với bốn nhóm chạm và 120 lượt lia đều đạt. Chưa có số đo trên Android thật. Xem [kiểm thử](QUALITY.md).

# Đã phát hành v0.99.1 đến v1.0.0

**Tại thời điểm phát hành v1.0.0, GitHub Latest trỏ đến v0.105.0.** v1.0.0 là bản thử công khai, tải thủ công qua Setup hoặc ZIP. Cả hai đều là BDuongStacks Community. Đã xác minh trình cập nhật giữ người dùng ở v0.105.0 và không đề nghị hạ phiên bản cho người thử v1.0.0. Còn thiếu [đối chứng Android](DEVICE-TEST.md) để công bố v1.0.0 ổn định.

Cả tám Release đều công khai, đúng tag và commit. Đã đối chiếu tên, kích thước và SHA-256 của 280 tệp, mỗi bản 35 tệp gồm 30 bản vá. Bảng ghi bản vá trực tuyến từ phiên bản liền trước, bắt đầu ở v0.99.0.

| Phiên bản | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp | Thay đổi |
| --- | --- | ---: | ---: | ---: | --- |
| [v0.99.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.99.1) | f73cf82 | 6503 | 746328 | 604 | Kiểm tra chủ động 180 mẫu khi chơi |
| [v0.100.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.100.0) | 02f27bf | 6863 | 746960 | 605 | Chuột 5.0, giữ góc lia và ba nhóm thiết lập |
| [v0.101.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.101.0) | 056f5f3 | 6870 | 748190 | 606 | Gộp bước lia USB khi tắc, đo 1% thấp và p99 trên PC |
| [v0.102.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.102.0) | 9803746 | 6904 | 761648 | 607 | Nhận diện bỏ khung xen kẽ và đợi 12 mẫu ổn định trước khi tăng tải Wi-Fi |
| [v0.103.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.103.0) | 7e79bdf | 6906 | 2226054 | 608 | GPU Super Sharp 3.0 giảm viền vùng sáng |
| [v0.104.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.104.0) | 1a1a9bf | 6916 | 751575 | 609 | Gợi ý theo hai phiên 15 phút cùng thiết bị, game và kết nối |
| [v0.105.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.105.0) | 28838df | 6919 | 752495 | 610 | Truy cập Wi-Fi nhanh và tự ẩn công cụ toàn màn hình |
| [v1.0.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.0.0) | 88a8d39 | 6931 | 770738 | 611 | Đánh giá phiên 60 phút ở ba mốc khi bật lịch sử |

## Kiểm thử và cập nhật

- Mỗi bản đã chạy `scripts/package.ps1` gồm `scripts/check.ps1`, kiểm thử tích hợp, WPF và cài đặt. Đã thử nâng cấp khi thư viện USB cũ còn bị khóa. Chạy thêm `scripts/audit-package.ps1`, `scripts/smoke.ps1` trên ZIP, `scripts/sign.ps1`, `scripts/release.ps1` theo [quy trình phát hành](RELEASE.md). Bản thử dùng thêm `-Prerelease`.
- Đã tải lại Setup và ZIP bằng `Tests --verify-latest` hoặc `Tests --verify-candidate`. Trình cập nhật xác nhận chữ ký ECDSA của bảng SHA-256 và đối chiếu từng tệp. Setup chưa có Authenticode. GitHub từng trả 504 trước khi đẩy v1.0.0, đã kiểm tra lại Latest và hoàn tất trên cùng bản dựng.
- `Tests --replay-update` đạt cả ngoại tuyến và trực tuyến trên 18 đường nâng cấp. Mỗi đường đều thử khôi phục sau lỗi khởi động giả lập và đối chiếu đầy đủ bản đích. Ngoài các đường trong bảng, đã thử nâng thẳng từ v0.42.1 và v0.99.0 lên v0.105.0. Tổng cộng chín nguồn lên v1.0.0 gồm v0.42.1, v0.99.0 và bảy bản ổn định trong bảng. Bài thử chỉ định rõ bản đích, độc lập với lựa chọn Latest của ứng dụng.
- Từng bản đã chạy `Tests --cfg` trên bản sao cấu hình, gồm 120 lượt lia, 60 lượt lia khi giữ WASD và chuột phải, nhấn và nhả ba điểm bằng Mouse5. Tích hợp kiểm tra chuột trái, phải, giữa, X1, X2 và Q. Khi đóng gói v0.100.0, trình giả lập từng chưa ghi xong sau 250 ms. Đã sửa bài thử để chờ đủ 36 gói trong tối đa ba giây, kiểm tra thứ tự và số lượng rồi chạy lại toàn bộ.
- `scripts/test-bitrate.ps1` đạt 36 đối chiếu và 14 lượt mã hóa giả lập với 50.414 bộ đệm. Đổi bitrate trực tiếp qua MediaCodec vẫn trong thử nghiệm. Bản phát hành mở lại luồng lúc nghỉ để đổi bitrate, có thể ngắt hình ngắn.

## Đối chứng GPU Super Sharp 3.0 và phần còn thiếu

Đã dựng lại bằng `scripts/build-sharp.ps1` và chạy `scripts/test-sharp.ps1` với bốn ma trận màu, `-Benchmark`, `-Switches` và `-Hour`. Từ v0.103.0 đến v1.0.0, BDSharp trong bốn ZIP khớp SHA-256 với bản dựng đã thử. Bài chuyển trạng thái đạt 6.000 lần trong 100 giây. Xem thêm [đối chứng hình ảnh](GPU.md).

Trên NVIDIA GeForce RTX 3060, driver 32.0.16.1088, D3D11, dùng ảnh tổng hợp NV12 BT.709 dải giới hạn 1280×720 lên 1920×1080, nét 20%, tương phản +4, bão hòa +6 và vùng tối +3. Luân phiên phóng nét và Lite mỗi năm phút ở nhịp đặt 120 Hz. Trong 3.600 giây có 432.000 lượt xử lý và 53.641 mẫu thời gian GPU. p50 là 0,291 ms, p95 là 0,321 ms và p99 là 0,802 ms. Máy đang đóng gói ứng dụng cùng lúc. Bài thử chỉ đo bộ lọc, không dùng codec, mạng hay điện thoại.

ADB chưa thấy điện thoại. Các ca bốn điểm ở 125–8000 Hz và nhận xét phiên 60, 90, 120 FPS dùng dữ liệu mô phỏng. Cần đối chứng USB và Wi-Fi trên thiết bị thật, độ trễ từ nút bấm đến hình, nhiều DPI và GPU Intel, AMD, NVIDIA theo [kế hoạch đo](DEVICE-TEST.md). Giữ nguyên lựa chọn tắt lịch sử và tự đo của người dùng.

# Đã phát hành v0.96.1 đến v0.99.0

Bốn bản Community Windows x64 đều công khai trên GitHub. [v0.99.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.99.0) là Latest khi xác minh. Tất cả 140 tệp trên bốn Release đều khớp tên, kích thước và SHA-256 với gói tương ứng. Mỗi bản gồm 30 bản vá. Bảng ghi kết quả nâng trực tuyến từ bản ngay trước đó, bắt đầu từ v0.96.0.

| Phiên bản | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau cập nhật |
| --- | --- | ---: | ---: | ---: |
| [v0.96.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.96.1) | 0bacd3f | 6092 | 1256809 | 600 |
| [v0.97.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.97.0) | 8dae274 | 6236 | 750945 | 601 |
| [v0.98.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.98.0) | f2b9ffb | 6461 | 740760 | 602 |
| [v0.99.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.99.0) | f054b91 | 6498 | 2231928 | 603 |

- **v0.96.1** · Khi bật đo Wi-Fi và khóa chuột bằng F1, phép đo chỉ chờ một khoảng nghỉ ba giây. Cử động dưới một pixel cũng đặt lại thời gian chờ. Bổ sung kiểm thử nhả bốn điểm khi cửa sổ mất tiêu điểm.
- **v0.97.0** · Chuột 4.0 xử lý ngay mẫu đầu rồi gom tối đa tám gói đang chờ mỗi lần giữ khóa. Giữ góc đổi trục và thiết lập X/Y khi chạy, bắn, ngắm và lia đồng thời.
- **v0.98.0** · Khi thời gian khứ hồi tăng kèm mất nhẹ kéo dài và máy tính còn dư tải, chế độ tự động có thể giảm 1 Mbps lúc nghỉ, giữ trần 120 FPS và kích thước. Mở lại luồng có thể gián đoạn hình ngắn. Lịch sử Wi-Fi bảy ngày tách khỏi USB, mặc định tắt.
- **v0.99.0** · GPU Super Sharp 2.6 hạn chế viền ô nén, theo dõi chi phí lọc và hai khoảng dựng chậm liên tiếp. Trong trang GPU, chọn **So FPS khi chơi** khi dùng GPU. Thu 120 mẫu ở mỗi mức, đổi bằng nút GPU trên thanh chiếu. Kết quả chỉ ở RAM.

**Kiểm chứng phát hành.** Đã chạy `scripts/package.ps1` gồm `scripts/check.ps1`, WPF, tích hợp và thử cài đặt, sau đó kiểm tra gói bằng `scripts/audit-package.ps1`, `scripts/smoke.ps1`, `scripts/sign.ps1`, `scripts/release.ps1` và `Tests --verify-latest`. Chữ ký ECDSA áp dụng cho bảng SHA-256 của trình cập nhật. Setup chưa có Authenticode. Hai lần thử đóng gói v0.99.0 dừng vì cửa sổ mô phỏng không lấy được tiêu điểm. Đã chạy lại đầy đủ trên cùng commit khi cửa sổ nhận được tiêu điểm. Tránh thao tác trên desktop trong lúc chạy kiểm thử giao diện.

**Nâng cấp và điều khiển.** Đã chạy `Tests --replay-update` ngoại tuyến và trực tuyến từ v0.42.1, v0.96.0, v0.96.1, v0.97.0 và v0.98.0 lên v0.99.0. Đã thử phục hồi khi giả lập lỗi khởi động. Cả năm đường nâng thành công đều khớp 603 tệp. Với bản sao CFG, `Tests --cfg` đã qua 120 lượt lia, 60 lượt lia khi giữ WASD và liên kết bắn chuột phải, cùng ca giữ rồi nhả ba điểm bằng Mouse5. Đây là kiểm thử mô phỏng.

**Đo GPU riêng.** Sau khi dựng lại bằng `scripts/build-sharp.ps1`, đã đối chiếu SHA-256 của BDSharp.exe dùng đo với bản trong ZIP v0.99.0. `scripts/test-sharp.ps1 -Soak` chạy D3D11 trên NVIDIA GeForce RTX 3060, driver 32.0.16.1088, NV12 tổng hợp BT.709 SDR 1280×720 lên 1920×1080, độ nét 20%, không qua codec hoặc mạng. Trong 30 phút ở nhịp đặt 120 Hz có 216.000 lượt xử lý và 26.821 mẫu thời gian GPU. p50 đạt 0,290 ms, p95 đạt 0,313 ms và p99 đạt 0,757 ms. Bài `-Switches` riêng qua 6.000 lần đổi trong 100 giây.

**Cần đo tiếp.** ADB chưa thấy điện thoại được cấp quyền. Chưa có FPS chơi thực, độ trễ đầu cuối qua Wi-Fi hoặc đối chứng chuột thật với BlueStacks. Đo cùng điện thoại và cảnh ở phút 15 và 30, tách USB với Wi-Fi, so Gốc với Super Sharp và thử đồng thời WASD chéo, giữ phải bắn, trái ngắm, đảo hướng và Alt+Tab. Ghi mẫu máy, codec, kích thước, nhịp chuột, FPS, tỷ lệ bỏ khung và p95/p99 riêng cho bốn điểm theo [hướng dẫn kiểm thử](QUALITY.md).

# v0.99.0 · GPU Super Sharp 2.6

Đã chạy `scripts/build-sharp.ps1`, dựng Release với cảnh báo thành lỗi, 6.498 kiểm tra lõi, `scripts/test-sharp.ps1` và smoke WPF. Đã thử chuyển GPU bằng thanh công cụ với hai đoạn dữ liệu mô phỏng. Thử Native độc lập 6.000 lần chuyển trong 100 giây. Cần đo phiên chơi thật trên điện thoại. Bản v0.98.0 đã công khai tại f2b9ffb, xác minh 35 tệp và nâng trực tuyến từ v0.97.0 khớp 602 tệp.

# v0.98.0 · Wi-Fi 120 FPS và lịch sử theo mạng

Đã dựng Release và chạy 6.461 kiểm tra lõi. Thêm ca lịch sử Wi-Fi tắt, dữ liệu quá hạn, khác cấu hình, tải GPU cao và mất nhẹ. Cần đo cùng cảnh trên mạng thực, kiểm tra lại sau 15 và 30 phút. Bản v0.97.0 đã công khai tại 8dae274, xác minh 35 tệp, nâng trực tuyến từ v0.96.1 khớp 601 tệp.

# v0.97.0 · Điều khiển chuột 4.0

`dotnet build BDuongStacks.slnx -c Release --warnaserror` và `dotnet run --project Tests -c Release --no-build` đã qua 6.236 kiểm tra. Đã thử góc vuông tách gói, nhiễu một đơn vị, bốn điểm giữ và nhả trong mô phỏng. Cần đối chứng chuột thật. Bản v0.96.1 đã công khai tại 0bacd3f, xác minh 35 tệp, thử nâng cấp trực tuyến từ v0.96.0 khớp 600 tệp.

# v0.96.1 · Ổn định khi giữ F1

Đã chạy `dotnet run --project Tests -c Release` (6.092 kiểm tra) và `scripts/integration.ps1 -WifiOnly` với F1, ngừng đo và mất tiêu điểm khi còn bốn điểm. Loại khoảng chờ ba giây bị tính hai lần, chưa kết luận đây là nguyên nhân duy nhất của lần hết hạn trước. ADB chưa có điện thoại. Cần thử trực tiếp cả USB và Wi-Fi.

# Đã phát hành v0.92.1 đến v0.96.0

> **Cập nhật tài liệu trên main sau v0.96.0.** [README](../README.md) giới thiệu ứng dụng, cách tải, kết nối và chỉnh phím với ảnh từ màn hình mẫu. [Bản lưu trữ](README-archive.md) giữ nội dung cũ. Đã kiểm tra liên kết, ảnh, bảng Markdown và chạy `scripts/check.ps1` thành công, gồm 6.090 kiểm tra lõi, giao diện WPF và hai ca tích hợp. Giữ nguyên phiên bản và các gói đã phát hành. Khi giao diện thay đổi, cập nhật hướng dẫn theo [quy trình phát hành](RELEASE.md).

Cả năm bản Community Windows x64 đã công khai. [v0.96.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.96.0) là GitHub Latest khi xác minh. Bảng ghi số kiểm tra lõi trong gói và kết quả nâng trực tuyến từ bản ngay trước đó.

| Phiên bản | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau cập nhật |
| --- | --- | ---: | ---: | ---: |
| [v0.92.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.92.1) | e2ed302 | 5758 | 753142 | 593 |
| [v0.93.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.93.0) | 6edfd34 | 5854 | 755316 | 594 |
| [v0.94.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.94.0) | ea0c705 | 6053 | 762596 | 595 |
| [v0.95.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.95.0) | c8d2492 | 6069 | 2226265 | 596 |
| [v0.96.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.96.0) | 6c40dac | 6090 | 767600 | 597 |

## Thay đổi và cách dùng

- **v0.92.1** · Ctrl + Shift + G trong khu tập. Với bộ phím ghép đôi, bài tám bước kiểm tra di chuyển chéo, giữ bắn và ngắm qua hai hướng lia, rồi nhả lần lượt. Bài cũ sáu bước vẫn dùng được. Giữ vai trò hai nút chuột người dùng đã chọn.
- **v0.93.0** · FPS Competitive → Thử đường lia. So hai đường ở cùng DPI và cự ly đặt từ 0,5 đến 50,8 mm. Chế độ Mượt tính hệ số chuyển ngắm và bắn trên tối đa một nhịp. Khi chiếu, giữ phần lẻ tọa độ và bỏ MOVE lia lặp cùng điểm ảnh, giữ nhấn và nhả.
- **v0.94.0** · Wi-Fi Thi đấu nhẹ đặt cạnh dài 960 px, 10 Mbps và đệm 0 ms, có thể mất chi tiết ở xa. Wi-Fi xét thêm hai cửa sổ mất khung nhẹ liên tiếp ở trần 120 FPS, không đổi trần khi giảm nhẹ bitrate. Đối chiếu USB và Wi-Fi trong 20 phút qua hai lượt tối ưu cùng game, cùng mẫu máy và cùng thông số. Người đo phải dùng cùng điện thoại và cùng cảnh. Cặp kết quả chỉ nằm trong bộ nhớ.
- **v0.95.0** · GPU Super Sharp 2.5 hạn chế tăng nét trên lưới tương phản cao khi bật Hạn chế viền. Tái sử dụng bốn điểm lân cận. Bảng GPU gợi ý theo p95 đã đo. Nếu bộ lọc cỡ nguồn chậm nhiều đợt kèm bỏ khung, bảo vệ FPS có thể chuyển tạm sang Lite. Tắt bộ lọc bằng Gốc.
- **v0.96.0** · Trong Tối ưu chơi game, xem số liệu riêng cho chạy, bắn, ngắm và lia. Khi bật lịch sử, đối chiếu các phiên USB hình gốc khớp cấu hình trong 30 ngày và các mốc 15, 30 hoặc 60 phút nếu có. Gợi ý so nhịp cần hai phiên độc lập mỗi mức. Giảm p95 chung nhưng tăng p95 hay p99 bốn điểm sẽ bị loại khi có đối chứng. Chỉ lưu thống kê độ trễ, không lưu thao tác. Wi-Fi xem F1 tại chỗ. So X/Y 120 và 240 Hz là mô phỏng, không tự ghi đè bộ phím.

## Bằng chứng kiểm tra

- Mỗi bản chạy `scripts/package.ps1` gồm kiểm tra mã, dựng lại Native, kiểm thử lõi, WPF, hai ca tích hợp với trình phát thử, đóng gói và thử cập nhật. Chạy thêm `scripts/smoke.ps1` trên ZIP đã giải nén, `scripts/audit-package.ps1`, `scripts/sign.ps1`, `Tests --cfg` trên bản sao cấu hình người dùng, giữ WASD và nút bắn qua 60 lượt lia, nhả đủ ba điểm Mouse5. Không thêm CFG vào kho.
- Dùng `scripts/release.ps1` kiểm tra trước rồi chạy với `-Publish`. Đã đối chiếu commit, tag, trạng thái công khai, kích thước và SHA-256 của 35 tệp từng bản gồm 30 bản vá. `--verify-latest` xác minh danh sách SHA-256 có chữ ký và cả hai gói tải về. `--replay-update` thử ngoại tuyến, phục hồi khi giả lập lỗi khởi động, nâng trực tuyến và mở ứng dụng. Thử thêm v0.42.1 → v0.96.0 (2.386.378 byte, 121 tệp đổi) và v0.92.0 → v0.96.0 (2.253.592 byte, 16 tệp đổi). Cả hai đường đều khớp 597 tệp và mở được cả khi phát lại bản vá cục bộ lẫn tải trực tuyến.
- `scripts/test-bitrate.ps1 -AndroidJar` đã qua 30 ca A/B/A về bitrate và thời gian khung, 14 lượt bộ mã hóa mô phỏng (50.414 bộ đệm), cùng sáu ca dừng hoặc lỗi ghi ở ba giai đoạn. Chưa đưa đổi bitrate trực tiếp vào máy chủ scrcpy phát hành.
- Đã sửa dữ liệu thử hai nút chuột dùng chung với ca điểm bắn liên kết. Có lượt kiểm thử bị mất tiêu điểm Windows. Một lượt bổ sung `scripts/integration.ps1 -WifiOnly` trong lúc thử bản cập nhật hết thời gian chờ đo lúc nghỉ. Chưa xác định nguyên nhân. Đã thêm chẩn đoán và chạy riêng lại hai lần đều đạt, giữ giới hạn 12 giây. Bộ kiểm thử tích hợp trong gói v0.96.0 cũng đã qua ca đo Wi-Fi khi F1 nghỉ, ngừng đo và xóa số cũ.

## Thông số của từng chế độ trong README

Trên `main` sau v0.96.0, [README](../README.md) có bảng video, điều khiển, Wi-Fi, GPU và cách đọc độ trễ. Đã chạy `scripts/check.ps1` thành công, gồm 6.090 kiểm tra lõi, kiểm tra giao diện và hai ca tích hợp. Đối chiếu `Options.ForPlay`, `Plan.Pick`, `VideoPolicy.Buffer` và `SharpModes.Select` trong Core với cấu hình giả định Android 13, 3200 × 1440, RAM 8 GB, pin 35 °C, H.264 ở 60/90/120 Hz. Đây là thông số do phần mềm yêu cầu trước khi đo hoặc hạ tải. ADB chỉ thấy máy ảo trong lượt kiểm tra này. Cần đo phản hồi trên điện thoại thật theo [hướng dẫn](DEVICE-TEST.md).

### So sánh bốn mức lọc mặc định

Dùng bộ lọc v0.96.0 trên NVIDIA GeForce RTX 3060, trình điều khiển 32.0.16.1088, Direct3D 11, NV12 tổng hợp BT.709 giới hạn, SDR, 1280 × 720 → 1920 × 1080. Không dùng codec, điện thoại hoặc mạng. Để đo cấu hình chọn nhanh, dùng bản thử tạm của `Native/Verify.cpp` trong `artifacts/`, cùng cách biên dịch với `scripts/test-sharp.ps1`, giữ nguyên `Sharp.cpp` và shader. Bài `-Benchmark` tiêu chuẩn cố định 20% nên không tái hiện nguyên bảng này. Trong bản thử, thay mức cố định bằng `SharpLevel`, đặt sáu giá trị màu, cờ phóng, Lite và hạn chế viền từ `SharpModes.Select` trước mỗi lượt. Kiểm tra bộ lọc thực sự chạy ở cỡ nguồn hoặc phóng 1,5× đúng yêu cầu.

Mỗi lượt khởi động bằng 60 khung, sau đó chạy 1.200 lần trong 10 giây ở nhịp đặt 120 Hz, lấy 150 mẫu GPU. Thứ tự ba vòng là Lite → Thi đấu → Thích ứng → Ultra Sharp, đảo ngược thứ tự, rồi Thích ứng → Lite → Ultra Sharp → Thi đấu. Đơn vị trong bảng là micro giây, mỗi ô ghi p50 / p95 / p99.

| Mức | Lượt 1 | Lượt 2 | Lượt 3 |
| --- | --- | --- | --- |
| Lite 18% | 53 / 54 / 54 | 53 / 66 / 67 | 53 / 66 / 67 |
| Thi đấu 20% | 65 / 66 / 66 | 76 / 77 / 78 | 65 / 76 / 77 |
| Thích ứng 24% | 287 / 307 / 308 | 287 / 288 / 307 | 306 / 308 / 308 |
| Ultra Sharp 55% | 287 / 307 / 307 | 287 / 307 / 308 | 287 / 307 / 308 |

Ở chế độ Gốc, trình phát bỏ qua bộ lọc nên không có mẫu thời gian lọc. Số liệu trên không bao gồm độ trễ thao tác hay toàn bộ thời gian dựng và hiển thị. Giữ nguyên các gói đã phát hành.

## Super Sharp 2.5 trên máy phát triển

- Ở bốn ma trận màu, trên mẫu lưới dịch chuyển trong `Native/Verify.cpp`, tổng sai khác tuyệt đối với hình gốc tại vùng lưới giảm từ 10.710 xuống 0 ở NIS và từ 85.560–91.986 xuống 0–12.840 ở Lite. Tổng sai khác ở các vạch rộng giữ nguyên. Số này mô tả mức tăng nét trên mẫu tổng hợp, chưa đo hiện tượng nhấp nháy trong game.
- NVIDIA GeForce RTX 3060, trình điều khiển 32.0.16.1088, Direct3D 11 SDR, dữ liệu NV12 tổng hợp 1280×720 → 1920×1080, độ nét 20%, không qua bộ mã hóa điện thoại. `scripts/test-sharp.ps1 -Soak` chạy 216.000 lượt trong 1.800 giây. 26.821 mẫu thời gian GPU, p50/p95/p99 lần lượt 0,287/0,307/0,721 ms. Phút 30 ghi 444 handle và 78.960 KiB bộ nhớ riêng. `-Switches` hoàn thành 6.000 lượt chuyển trong 100 giây.
- Hai lượt `scripts/test-sharp.ps1 -Benchmark` cùng cấu hình 1280×720 → 1920×1080, mỗi mức 10 giây và 150 mẫu GPU, có dao động. Với Lite, p95 lần lượt 0,536 và 0,067 ms, p99 là 0,558 và 0,508 ms. Với Thích ứng, p95 lần lượt 0,295 và 0,803 ms, p99 là 0,306 và 1,014 ms. Chưa rõ nguyên nhân dao động giữa hai lượt. Đo lại theo nhiều lượt trên máy đích trước khi chọn mức lọc.

## Còn phải đo trên thiết bị

ADB không thấy thiết bị Android trực tuyến trong các lần kiểm tra. Chưa xác nhận FPS game, độ trễ Wi-Fi thực hoặc độ mượt tương đương BlueStacks. Chi phí bộ lọc tách khỏi giải mã, truyền dữ liệu và hiển thị. Thời gian từ chuột tới ghi socket PC và RTT ADB đều không đo độ trễ đầu cuối. Bước tiếp theo là so hình gốc, Lite và NIS trong 15–30 phút trên cùng game, cùng cảnh qua USB và Wi-Fi, gồm Thi đấu nhẹ. Ghi model, codec, cỡ ảnh, bitrate, nhiệt độ, FPS trung bình, p10, p99 dựng và kiểm tra riêng thao tác tới hình. Giữ lựa chọn tắt tự đo của người dùng.

# Đã phát hành v0.88.1 đến v0.92.0

[v0.92.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.92.0) là GitHub Latest khi kiểm tra. Cả năm bản Community Windows x64 đã phát hành công khai. Mỗi dòng dưới đây ghi kết quả cập nhật trực tuyến từ phiên bản ngay trước đó.

| Phiên bản | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau cập nhật |
| --- | --- | ---: | ---: | ---: |
| [v0.88.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.88.1) | dec691c | 4874 | 737298 | 588 |
| [v0.89.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.89.0) | 96cf832 | 5082 | 738182 | 589 |
| [v0.90.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.90.0) | a60f8e7 | 5645 | 738618 | 590 |
| [v0.91.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.91.0) | 60a9dab | 5654 | 2204194 | 591 |
| [v0.92.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.92.0) | bb4ff86 | 5662 | 752786 | 592 |

## Các thay đổi đã phát hành

- **v0.88.1** giới hạn phần chuyển động chưa gửi ở nửa đơn vị mỗi trục trong chế độ Mượt và Thích ứng. Đảo hướng sẽ dùng hết phần dư. Gói chuột còn chờ khi hủy đăng ký không được đưa vào phiên điều khiển.
- **v0.89.0** phân bổ tối đa 32 bước cho từng nhịp lia. Ưu tiên giữ góc đảo hướng và quãng lia khi chạm biên vùng hẹp. Mượt giữ phần lẻ khi đặt lại ngón. Thử đường lia có chuột 250 Hz và bài đảo chéo liên tục. Báo riêng X/Y trên lưới điểm ảnh mô phỏng.
- **v0.90.0** bổ sung Thi đấu HD cho Wi-Fi, ưu tiên cạnh dài 1600 px, 18 Mbps ở trần 120 FPS hoặc 14 Mbps ở 90 FPS, đệm video 0 ms. Không đổi mặc định và cấu hình USB. Loại điểm lia trùng pixel bên trong gói cũ khi ngắm bắn có hàng đợi. Giữ điểm đầu, cuối và biên nhấn nhả. Thử nghiệm bitrate tách riêng cố gắng khôi phục mức ban đầu nếu kết thúc sớm hoặc lỗi ghi.
- **v0.91.0** đưa Super Sharp 2.4 vào NIS và Lite. Khi bật hạn chế viền sáng và nhiễu nén, bộ lọc dùng lại bốn mẫu lân cận để giảm làm nét ở điểm sáng tối đơn lẻ. Không thêm bộ đệm ảnh trước. Đổi chế độ sẽ tách số đo chi phí. Cụm ba khung chậm liên tiếp chặn thử bật lại phóng nét.
- **v0.92.0** so sánh một lượt có lọc với hai lượt gốc liền trước và sau. Hiển thị chênh lệch FPS trung bình, p10 và p99 dựng. Kiểm tra dư địa theo [QUALITY](QUALITY.md). Ưu tiên hình gốc nếu hai lượt gốc đều còn dư địa và lượt lọc hụt. Kết quả thiếu dữ liệu hoặc không còn khớp sẽ bị loại. Mô phỏng đảo chéo bằng bốn điểm chạm được tách khỏi dữ liệu chơi thật. Người dùng chủ động chạy và áp dụng, không có báo cáo tự chạy mới.

## Kiểm thử và cập nhật

- Từng bản dùng `scripts/package.ps1` gồm dựng lại Native, kiểm tra dự án, tích hợp với thiết bị mô phỏng, giao diện WPF, đường scrcpy gốc và Super Sharp, thử bộ cài và 30 bản vá. Chạy lại `scripts/smoke.ps1`, `scripts/audit-package.ps1`, `scripts/sign.ps1` ở chế độ xác minh và Tests với `--cfg` trên bản sao. Chạy `scripts/release.ps1` kiểm tra rồi `-Publish` sau khi thử nâng và phục hồi ngoại tuyến. Đối chiếu tag, SHA commit, kích thước và SHA-256 của 35 tệp mỗi bản. Dùng `--verify-latest` để xác minh danh sách đã ký, bộ cài và ZIP từ GitHub. Thử `--replay-update` trực tuyến, so từng tệp và khởi động.
- Kiểm tra thêm bản vá thẳng lên v0.92.0 từ v0.42.1 (116 thay đổi, 2.367.384 byte) và v0.88.0 (14 thay đổi, 2.220.219 byte). Mỗi lượt trực tuyến và ngoại tuyến khớp 592 tệp và khởi động được. Khi giả lập lỗi khởi động, cả hai bản cũ phục hồi được như đường nâng từ v0.91.0.
- Trước v0.88.1, ca mất tiêu điểm có thêm một gói di chuyển, ca F1 cũng từng sai tổng. Tách chuột bàn trong lúc phát dữ liệu mô phỏng và chặn gói còn chờ khi hủy đăng ký. Trước v0.92.0, một lượt tích hợp riêng dừng ở bước giữ bốn điểm chạm sau khi chuyển chế độ GPU. Chờ cửa sổ có focus trước khi phát mẫu và cô lập chuyển động chuột. Hai lần chạy lại `scripts/integration.ps1 -WifiOnly` cùng kiểm thử gói đã đạt. Vẫn kiểm tra đủ ngón và nhả sạch khi mất focus.
- CFG thử trên bản sao xác nhận giữ WASD, bắn chuột phải, 60 lượt lia và Mouse5 nhấn rồi nhả ba điểm. So mã lõi từ tag v0.88.0 và v0.89.0 trên cùng dữ liệu mô phỏng 800 DPI, 120 Hz, mỗi lần đảo gồm +8, −1, −7 theo X, cách nhau 12 ms và xả phần dư, lặp 64 lần. Tổng dịch chuyển quy đổi trên chiều rộng 1920 px ở Mượt từ −153,6 về 0 px. Thích ứng từ −101,79 về +11,11 px do hệ số phụ thuộc tốc độ. Raw giữ 0 px. Với vùng rộng 6% và một lượt +1800 rồi bảy lần ±6 bắt đầu bằng −6, Raw giữ 1794 px so với 362,64 px ở bản cũ. Đây là tổng tọa độ trước lượng tử hóa, không phải góc quay trong game.
- `scripts/test-bitrate.ps1 -AndroidJar` đã biên dịch cầu nối thử nghiệm và chạy mô phỏng Java với 10 ca bitrate, 10 lượt vòng lặp mã hóa cùng 6 ca dừng hoặc lỗi ghi ở ba giai đoạn. Chưa xác nhận bộ mã hóa điện thoại. Không thay máy chủ scrcpy trong bản phát hành.

## Phép đo GPU tại máy phát triển

Windows x64, GeForce RTX 3060, màn hình báo 165 Hz. `scripts/test-sharp.ps1 -Soak` chạy D3D11 trong cửa sổ ẩn, ảnh mẫu NV12 BT.709 limited 1280×720 lên 1920×1080, độ nét 20%, bật hạn chế nhiễu. 216.000 lượt xử lý trong 1.800 giây, 26.821 mẫu GPU, p50 0,280 ms, p95 0,303 ms, p99 0,700 ms. Có các lượt dựng và kiểm thử khác trên cùng máy. `-Switches` qua 6.000 lần chuyển trong 100 giây. Kiểm tra riêng bốn ma trận màu, giữ nét liền, giảm nhấn điểm cô lập, tắt lọc khớp ảnh gốc. Trên gói mã nguồn v0.92.0, `scripts/test-sharp.ps1 -Benchmark` chạy từng lượt 10 giây, 1200 lần xử lý với 150 mẫu GPU ở mức 20% và bật hạn chế nhiễu. Với đầu vào 1280×720 và cửa sổ 1920×1080, p95 NIS là 0,303 ms, Lite ở cỡ nguồn là 0,052 ms. Với đầu vào 1920×1080 cùng cửa sổ, p95 lần lượt là 0,646 ms và 0,132 ms. Các lần đo ngắn có thể thay đổi theo tải máy.

## Chưa xác nhận

Không có điện thoại Android được ADB nhận trong các lần kiểm tra. Chưa có FPS game, độ trễ Wi-Fi thực hay phép đo từ thao tác tới hình. Chi phí shader không gồm bộ mã hóa, mạng, giải mã và quét màn hình. Không kết luận giữ được 120 FPS hoặc tương đương BlueStacks. Bước tiếp theo là đo trên cùng máy, cùng game và cảnh chuyển động 15–30 phút, so USB với Wi-Fi Thi đấu và Thi đấu HD, đối chứng tắt/bật lọc và giữ WASD chéo cùng hai nút chuột. Ghi rõ model, tần số, codec, chiều ảnh, bitrate, p10, p99 và độ trễ đo riêng.

# Đã phát hành v0.84.1 đến v0.88.0

[v0.88.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.88.0) là GitHub Latest khi xác minh. Năm bản Community Windows x64 công khai, đúng commit, có bộ cài, ZIP, bản vá và danh sách SHA-256 đã ký. Từng dòng là kết quả nâng từ bản công khai liền trước.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp | Byte bộ cài | Byte ZIP |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| [v0.84.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.84.1) | 1282378 | 4730 | 727891 | 582 | 77749970 | 91082492 |
| [v0.85.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.85.0) | f74ed3a | 4813 | 741642 | 584 | 77753164 | 91089393 |
| [v0.86.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.86.0) | c3503bd | 4840 | 751330 | 585 | 77754897 | 91091612 |
| [v0.87.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.87.0) | 7d7dd1a | 4850 | 2206335 | 586 | 77756158 | 91093414 |
| [v0.88.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.88.0) | a245216 | 4858 | 744077 | 587 | 77758629 | 91096857 |

## Thay đổi theo phiên bản

- v0.84.1 tách lịch đo Wi-Fi theo phiên. Cần nghỉ liên tục và cửa sổ có focus. Sau khi hủy cũng đợi 30 giây. Đường thử lại sau 5 giây có thể giải thích lượt đo lặp trước đây. Chưa xác định được điều kiện gây hủy ở lần đó. Kiểm thử có theo dõi số lần bắt đầu và hủy, không lưu thao tác hay định danh thiết bị. Áp dụng riêng Wi-Fi, USB giữ lịch cũ.
- v0.85.0 xử lý đổi hướng từng trục và giữ đường đi rồi quay lại trong một nhịp ở Smooth. Ctrl + Shift + P xem điểm chạm và đường lia ngắn trên PC. Có [trang thử ngoại tuyến](touch-check.html) chạy bằng trình duyệt trên điện thoại. Xem [cách đối chiếu](FPS.md). Chưa đo độ trễ từ tay đến hình.
- v0.86.0 giữ hai đầu khi rút gọn điểm lia trùng pixel lúc nghẽn, tách shader chậm khỏi quyết định hạ tải Wi-Fi. Khi đủ mẫu ổn định và đang nghỉ, có thể tăng lại tối đa 2 Mbps mỗi lượt ở trần 120. Tối đa hai lượt tăng trong phiên, lượt sau chỉ đổi bitrate. Nếu bước thử thất bại, ưu tiên quay lại cấu hình trước. Vẫn cần mở lại video và có thể ngắt hình ngắn. Giữ scrcpy 5.1 chính thức.
- v0.87.0 thêm [Super Sharp 2.3](GPU.md). Giảm tăng nét trên nhiễu khối tối và viền sáng, dùng lại kết quả p95. Chặn thử phóng nét lại khi xác nhận giải mã và dựng trên hai GPU khác nhau. Tăng dần độ nét trong 480 ms khi phục hồi tự động, tắt ngay nếu người chơi chọn Gốc. Tách mốc thử có hạn chế viền của 2.3 với 2.2.
- v0.88.0 hiển thị đề xuất riêng với thông số lượt có lọc, phân biệt video USB với Wi-Fi. Nếu hai lượt gốc so sánh được đạt tiêu chí 120 và lượt giữa hụt, ưu tiên Gốc. Không tăng trần hay sửa phím dựa trên một phép đo. Giữ cơ chế bấm Áp dụng, xác nhận lại cấu hình, hoàn tác và lưu mốc tùy chọn. Không bật tự đo nền.

## Kiểm thử và cập nhật

Từng bản chạy `scripts/package.ps1` gồm setup, build-sharp, check, .NET 10 Release với --warnaserror, D3D11, WPF, kiểm thử tích hợp bằng thiết bị giả lập, đóng gói Inno Setup và 30 bản vá. Kiểm tra riêng ZIP với smoke, audit-package và xác minh chữ ký bằng sign. Thử cài khi DLL USB đang dùng, sửa DLL hỏng và khôi phục sau lỗi. `Tests --cfg` với gialap.cfg có 35 mục, 32 nút, 25 hoạt động, không chạy script. Trên bản sao thử 120 lượt lia với cặp chuột, 60 lượt lia khi giữ chuột phải và WASD, nhóm 3 điểm Mouse5. Bài thử lõi dùng thời gian mô phỏng cho 21.600 chu kỳ mất focus và nhả hai nút. Từ v0.85.0 có các mức báo cáo chuột 125, 250, 500, 1.000, 2.000, 4.000, 8.000 Hz.

Đã chạy riêng `scripts/integration.ps1 -WifiOnly`. `node scripts/test-touch-check.mjs` thử bốn ID, đổi thứ tự nhả, hủy và xoay. Kiểm tra thêm với mô hình canvas trong Node. Lệnh thử Chrome headless bị chặn bởi chính sách chạy lệnh, chưa kiểm tra trình duyệt thật. `scripts/test-bitrate.ps1 -AndroidJar <android.jar>` thử 10 lượt mã hóa mô phỏng trên JVM, 36.010 bộ đệm và 10 ca A/B/A gồm khoảng PTS bị dồn dù FPS trung bình giữ nguyên. Nhánh đổi bitrate trong luồng chỉ nằm trong Experiments.

Chạy `scripts/release.ps1` kiểm tra rồi `-Publish`. Đối chiếu Latest, SHA commit và tag, kích thước và SHA-256 của 175 tài sản. `Tests --verify-latest` kiểm tra chữ ký và tải lại cả bộ cài lẫn ZIP từ mỗi Release. `Tests --replay-update` ngoại tuyến và trực tuyến qua từng cặp liền kề. Thử thêm v0.42.1 → v0.88.0 (2.357.426 byte) và v0.84.0 → v0.88.0 (2.232.724 byte) ở cả hai chế độ. Khớp đủ 587 tệp và mở được phiên bản mới. Các lượt ngoại tuyến đều phục hồi đúng bản cũ khi giả lập lỗi khởi động.

## GPU và giới hạn

PC RTX 3060, màn hình 165 Hz, D3D11, NV12 SDR tổng hợp BT.709 giới hạn, nguồn 1280 × 720 sang 1920 × 1080, nét 20% trừ thử mẫu pixel. Không dùng codec hay thiết bị Android. Các lượt này có thể trùng thời gian kiểm thử khác. Thời gian GPU chỉ tính shader.

- Tạo lại BDSharp bằng `scripts/build-sharp.ps1` sau khi sửa Native. Đối chứng bộ lọc 2.2 rồi 2.3, ảnh tổng hợp 480 × 256, nét 100%, có hạn chế viền, bốn cấu hình BT.601/709 đầy đủ và giới hạn. Tổng độ lệch tuyệt đối kênh màu so với ảnh gốc trên vùng khối tối giảm khoảng 16% ở NIS và 16–17% ở Lite. Ở BT.709 giới hạn, NIS 26.022 → 21.885 và Lite 3.867 → 3.228, vùng vân tông trung giữ 35.166 và 15.567. Mẫu khối phẳng ban đầu không kích hoạt NIS. Dùng thêm vân và gợn mức sáng để phân biệt đường có lọc. Đây là độ thay đổi của pixel trên mẫu thử, không phải tỷ lệ cải thiện chất lượng game.
- Chạy lần lượt 2.2, 2.3, 2.2, 2.3 với `verify.exe --bench` trong khi có bài thử độ bền. Mỗi cấu hình 1.200 lượt dựng trong 10 giây, 150 mẫu GPU. p95 Thích ứng từ 720p lên 1080p lần lượt 291, 298, 291, 280 µs. p95 Lite lần lượt 58, 50, 58, 63 µs. Chênh lệch đổi chiều giữa các lượt. Chưa đủ cơ sở kết luận bộ lọc mới nhanh hơn.
- `verify.exe --switches` từ bản dựng 2.3 đổi 6.000 lần trong 100 giây, không tạo truy vấn GPU cho khung tạm. Từ mốc 500 tới 6.000, bộ nhớ riêng 69.464 → 69.524 KiB, GPU cục bộ giữ 38.212 KiB, handle 452 → 449.
- `scripts/test-sharp.ps1 -Soak` chạy liên tục 30 phút với phóng nét, không bật hạn chế viền, thử tắt và bật lại mỗi 10 giây. 216.000 lượt dựng trong 1.800 giây, 26.821 mẫu GPU, p50/p95/p99 lần lượt 242/255/639 µs. Tại phút 30 có 444 handle, bộ nhớ riêng 73.924 KiB, GPU cục bộ 43.012 KiB. Không suy ra FPS chơi game hoặc bộ nhớ ổn định trên mọi thiết bị.
- Đo riêng v0.88.0 sau bài thử độ bền bằng `scripts/test-sharp.ps1 -Benchmark`. Mỗi cấu hình 1.200 lượt dựng trong 10 giây, 150 mẫu GPU. Với nguồn 1280 × 720, p95 Thích ứng 298 µs, Lite 62 µs. Với nguồn 1920 × 1080, p95 Thích ứng 199 µs, Lite 128 µs. SHA-256 BDSharp ở v0.87.0 và v0.88.0 cùng là `E15D3C9039F68A6BF866DA8C16635CEBF6BA1AD78C84A92EAA96C6FAB1840C9D`.

ADB chưa thấy điện thoại thật. Chưa xác nhận 120 FPS thực trong game, cảm giác tương đương BlueStacks, độ trễ đầu cuối, chất lượng Wi-Fi và chuyển GPU trên laptop. Thử tiếp ở cùng cảnh chuyển động, ghi model, codec, cạnh ảnh, tần số, bitrate và nhiệt pin. Đối chiếu USB với Wi-Fi riêng, cùng game trong 15, 30 và 60 phút. Đi chéo WASD, nhấn phải bắn, trái ngắm, đảo hướng, nhả từng nút, mất focus và xoay máy. So Gốc, Lite, Thích ứng. Đo từ thao tác tới ảnh bằng camera tốc độ cao. Giữ tùy chọn không tự thu thập khi người chơi chưa yêu cầu.

# Đã phát hành v0.80.1 đến v0.84.0

[v0.84.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.84.0) là GitHub Latest lúc xác minh. Năm bản Community Windows x64 đều công khai, đúng tag và commit. Bảng ghi kết quả nâng từ bản ngay trước đó.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp |
| --- | --- | ---: | ---: | ---: |
| [v0.80.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.80.1) | 7f57ac8 | 4570 | 2176984 | 577 |
| [v0.81.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.81.0) | b70dd27 | 4576 | 722040 | 578 |
| [v0.82.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.82.0) | ea04017 | 4703 | 733369 | 579 |
| [v0.83.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.83.0) | f4c9b47 | 4719 | 2191445 | 580 |
| [v0.84.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.84.0) | a68d313 | 4726 | 743276 | 581 |

## Thay đổi chính

- v0.80.1 giữ shader và sampler trên cùng thiết bị trong một khung tắt lọc, giải phóng bề mặt và truy vấn ngay. Kiểm tra 128 lần đổi hướng, mất focus và xoay máy khi đi chéo WASD, giữ phải bắn, trái ngắm và lia tâm với bốn điểm.
- v0.81.0 chia bước lia theo vùng còn dùng được và độ nhạy trên hai trục, dùng chung một mốc thời gian cho các đoạn ngắm và bắn cùng nhịp. Phiên bản thuật toán chuột 8. Có hiển thị X/Y bốn trạng thái và [hiệu chỉnh cm/360°](FPS.md) bằng trung vị ba lượt. Fine xử lý tăng tốc trên quãng rê thực trước khi quy đổi 90° hoặc 180°.
- v0.82.0 thêm thống kê bốn điểm trên PC khi theo dõi Wi-Fi và hạ nhẹ bitrate nếu mất khung 2% đến dưới 5% trong 12 mẫu đủ điều kiện kèm hai đợt RTT xấu. Khi đổi luồng cần khoảng nghỉ và hình có thể ngắt ngắn. Đo trên PC chỉ bao gồm xử lý, chờ và ghi lệnh. Giữ scrcpy 5.1 chính thức. Đổi bitrate trực tiếp chỉ nằm trong Experiments. `scripts/test-bitrate.ps1 -AndroidJar <android.jar>` qua 10 lượt mô phỏng scrcpy, 36.010 buffer, 7 đối chiếu A/B/A gồm từ chối mức giảm giả và tụt FPS.
- v0.83.0 thêm [Super Sharp 2.2](GPU.md), nút Lite, hạn chế viền sáng quanh chữ, bảng chi phí GPU p95 theo chế độ và bảo vệ nhịp khi phóng nét chậm từng đợt.
- v0.84.0 thêm bảng kết quả lượt có lọc và mốc so sánh riêng từng game trên từng điện thoại. Mặc định không lưu. Người dùng đánh dấu lưu mốc và bấm Áp dụng. Tối đa 8 mốc, chỉ so cùng điều kiện trong 7 ngày. Xóa mốc riêng hoặc hoàn tác. Để đạt mục tiêu 120 FPS trong lượt ngắn, p10 phải đạt ít nhất 110 FPS. Xem [điều kiện](QUALITY.md). Không tự bật đo nền.

## Kiểm thử phát hành

Mỗi bản chạy `scripts/package.ps1` gồm setup, build-sharp, check, .NET 10 Release --warnaserror, test D3D11, WPF, tích hợp với thiết bị mô phỏng, Inno Setup và 30 bản vá. Kiểm tra thêm ZIP với smoke, audit-package, sign và `Tests --cfg` trên gialap.cfg (35 mục, 32 nút, 25 hoạt động, không chạy script). Trên bản sao CFG thử 120 lượt lia với cặp chuột, 60 lượt lia khi giữ WASD và bắn chuột phải, nhấn và nhả ba điểm bằng Mouse5. Kiểm tra lỗi DLL USB đang sử dụng, sửa DLL hỏng, dừng trước khi ghi tệp bị khóa và phục hồi lỗi. Chạy `scripts/release.ps1` kiểm tra rồi `-Publish`. Đã xác minh kích thước và SHA-256 của 175 tệp, chữ ký từng danh sách và `Tests --verify-latest` cho bộ cài và ZIP của từng phiên bản.

`Tests --replay-update` ngoại tuyến và trực tuyến qua từng cặp liền kề, nâng thẳng v0.42.1 → v0.84.0 (2.340.085 byte) và v0.80.0 → v0.84.0 (2.218.206 byte). Cả hai khớp 581 tệp, mở được và phục hồi được bản cũ khi giả lập lỗi khởi động.

Khi thử v0.80.1, Windows giữ focus ở ứng dụng khác. Đã chạy lại riêng, giữ nguyên điều kiện focus. Khi chuẩn bị v0.81.0, đọc pixel từ backbuffer cửa sổ ẩn thất bại 5/12 rồi 3/15 lượt. Chuyển đích đọc sang texture riêng trước present, vẫn kiểm tra kết quả và hiển thị, qua 20/20 lượt. Đây là thay đổi trình kiểm thử. Một lượt thử phụ của v0.84.0 thấy hai lần đo Wi-Fi thay vì một. Chưa xác định nguyên nhân, chạy riêng `scripts/integration.ps1 -WifiOnly` và quy trình đóng gói đầy đủ đều qua với đúng một lượt. Trong `App/Session.cs`, lần đo bị hủy có thể thử lại sau 5 giây, lần hoàn tất sau 30 giây. Nếu tái hiện, ghi thời điểm hủy, trạng thái nghỉ, thay đổi hoạt động và focus, không ghi phím hoặc định danh máy.

## Đo GPU và bộ nhớ

PC RTX 3060, 165 Hz, D3D11, nguồn tổng hợp NV12 BT.709 giới hạn, đầu ra 1920 × 1080, nét 20% trừ bài thử chữ. Không dùng codec Android. Các lượt đo có tải khác chạy đồng thời trừ khi ghi rõ. Thời gian shader không bao gồm giải mã, mạng hay hiển thị.

- Tại v0.80.1, `scripts/test-sharp.ps1 -Switches` với 1280 × 720, 6.000 lần chuyển trong 100 giây. Từ mốc 500 đến 6.000, bộ nhớ riêng 72.048 → 72.068 KiB, GPU cục bộ giữ 38.212 KiB. Cùng mốc v0.80.0 trước đó tăng 6.160 KiB bộ nhớ riêng.
- Đối chứng trên mã v0.84.0 với bản sao riêng của Verify.cpp nâng 12.000 lên 120.000 khung, nguồn 1280 × 720. 60.000 lần chuyển trong 1.000 giây, không tạo truy vấn GPU cho khung tạm. Mốc 500 → 60.000 cho bộ nhớ riêng 73.920 → 73.892 KiB, GPU cục bộ giữ 38.212 KiB, số handle 453 → 444. Đợt trước v0.80.0 tăng 36.312 KiB bộ nhớ riêng. Đã trả lại bản thử và dựng lại, không đổi mã phát hành. Kết quả chỉ phản ánh cấu hình thử.
- `scripts/test-sharp.ps1 -Endurance` trên v0.80.1 chạy liên tiếp hai lượt một giờ trong cùng tiến trình. Nguồn 1280 × 720, thay phiên Lite và NIS mỗi 5 phút, thử tắt lọc mỗi 10 giây. Mỗi lượt 432.000 khung tổng hợp trong 3.600 giây, 53.641 mẫu GPU. Thời gian p50/p95/p99 lần lượt 262/284/753 và 261/284/293 µs. Cuối hai lượt có 445 handle, bộ nhớ GPU cục bộ 38.212 KiB, bộ nhớ riêng 74.448 và 73.832 KiB. Kiểm tra giải phóng tài nguyên sau mỗi lượt đều qua. Super Sharp 2.2 trên v0.83.0 qua `-Hour` cùng đầu vào, 432.000 khung trong 3.600 giây, p50/p95/p99 là 267/291/656 µs.
- Hai lượt `scripts/test-sharp.ps1 -Benchmark` v0.84.0 sau khi các bài GPU khác kết thúc. Mỗi cấu hình 1.200 khung trong 10 giây, 150 mẫu GPU. Với nguồn 1280 × 720, p95 Thích ứng lần lượt 301 và 291 µs, Lite 58 và 61 µs. Với nguồn 1920 × 1080, p95 Thích ứng 191 µs và Lite 119 µs trong cả hai lượt. Khi thử đồng thời với các bài khác ở v0.83.0, nguồn 1280 × 720 cho p95 Thích ứng 984 µs và Lite 58 µs. Chi phí có thể dao động theo tải.
- Bài thử chữ sáng nền tối, nét 100%, bốn cấu hình màu. Độ lệch kênh cực đại NIS từ 27 xuống 3 khi bật hạn chế viền, Lite còn 2. BDSharp v0.83.0 và v0.84.0 cùng SHA-256 `4FC02C8F0D01821C1AD1D05259F3353A393B1549FC7EC46D5BA6EDBBA17F7AE8`.

## Phần chưa kiểm chứng

ADB chưa thấy Android thật trong đợt này. Chưa xác nhận độ trễ đầu cuối, chất lượng khi chơi qua Wi-Fi, cảm giác so với BlueStacks hoặc 120 FPS thực trong game. Thử tiếp trên USB và Wi-Fi riêng, cùng game, model, Hz màn hình, codec, kích thước, bitrate và cảnh chuyển động. Kiểm tra bàn phím, WASD đi chéo, giữ phải bắn, trái ngắm, vẩy, rê, nhả, Alt + Tab và xoay máy. So Gốc, Lite, Thích ứng trên laptop hai GPU và PC trong 15/30/60 phút. Theo dõi p10, p99, nhiệt pin, khung bỏ và đo từ thao tác tới ảnh bằng camera tốc độ cao. Chưa đưa đổi bitrate trực tiếp vào bản cài.

# Đã phát hành v0.76.1 đến v0.80.0

[v0.80.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.80.0) là GitHub Latest khi xác minh. Cả năm bản Community Windows x64 đều công khai, đúng tag và commit. Bảng ghi kết quả nâng từ phiên bản ngay trước đó.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp |
| --- | --- | ---: | ---: | ---: |
| [v0.76.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.76.1) | 8320972 | 4214 | 2175077 | 572 |
| [v0.77.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.77.0) | 7dc3134 | 4393 | 710250 | 573 |
| [v0.78.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.78.0) | aeef903 | 4407 | 721376 | 574 |
| [v0.79.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.79.0) | 75d0433 | 4416 | 2178415 | 575 |
| [v0.80.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.80.0) | f3e8400 | 4442 | 727927 | 576 |

## Những thay đổi cần biết khi tiếp quản

- v0.76.1 tái sử dụng tài nguyên GPU khi đổi bề mặt NV12 cùng kích thước, không làm mất thao tác khi nhận lại cùng kích thước. Đo lại khi hồ sơ GPU Auto cũ thiếu định danh card đã thử.
- v0.77.0 thêm Fine theo DPI trong FPS Competitive. Rê chậm ở đầu đường đi, về hệ số đủ tại 0,75 mm. Thi đấu vẫn tuyến tính. Kiểm tra mô phỏng nhiều DPI và tốc độ chuột, đổi hướng, giữ phải bắn, trái ngắm, WASD, nhả hai thứ tự, mất focus và mất kết nối. Giữ vai trò chuột tùy chỉnh.
- v0.78.0 gộp MOVE trùng pixel khi nghẽn. Ở trần 120, nếu mất khung lặp lại kèm RTT xấu, chế độ theo dõi Wi-Fi có thể giảm bitrate khi nghỉ. Đổi luồng có thể ngắt hình ngắn. Đổi bitrate trực tiếp chưa đưa vào bản cài scrcpy 5.1. Đã chạy `scripts/test-bitrate.ps1 -AndroidJar <android.jar>` trên mã thử tách riêng, 10 ca JVM mô phỏng. Xem [giới hạn và quy trình](QUALITY.md).
- v0.79.0 thêm bốn nút Gốc, Thi đấu, Thích ứng và Ultra Sharp, hạn chế viền sáng theo độ tương phản vùng lân cận trên Super Sharp 2.1. Ảnh chữ tổng hợp nền tối cho độ lệch kênh cực đại từ 27 xuống 6 khi bật hạn chế viền trong bốn cấu hình màu. Xem [GPU](GPU.md).
- v0.80.0 thêm [Tối ưu chơi game](FPS.md) bên cạnh Bắt đầu chiếu. Đo khi người dùng yêu cầu, báo X/Y và tách mô phỏng khỏi mẫu USB cũ. Không thay tùy chọn tự đo. Trong thử nghiệm, sửa lỗi bộ kiểm thử đọc thông báo từ lượt từ chối trước. Đã xác nhận lại `scripts/integration.ps1 -WifiOnly` và tích hợp đầy đủ, gồm từ chối khi mạng thay đổi, lưu sau xác nhận và hoàn tác.

## Xác minh phát hành

- Mỗi bản đã chạy `scripts/package.ps1` gồm setup, build-sharp, check, build Release với --warnaserror, D3D11, WPF, scrcpy với thiết bị mô phỏng, Inno Setup và 30 bản vá. Đã thử mở bản ZIP, `scripts/smoke.ps1`, `scripts/audit-package.ps1`, `scripts/sign.ps1`, lỗi 5 khi DLL USB đang dùng và phục hồi khi cập nhật thất bại. `Tests --cfg` với gialap.cfg nhập 35 mục thành 32 nút, 25 hoạt động, không thực thi 4 script.
- Đã chạy `scripts/release.ps1` kiểm tra rồi `-Publish`. v0.77.0 bị ngắt kết nối trước bước công khai, đã đối chiếu và tiếp tục trên bản nháp cũ. Đối chiếu kích thước và SHA-256 của 175 tệp công khai, chữ ký danh sách hash từng bản. `Tests --verify-latest` xác minh bộ cài và ZIP mỗi khi đổi Latest. `Tests --replay-update` trực tuyến và ngoại tuyến khớp tệp và khởi động được từng bước, cả hai đường nâng thẳng từ v0.42.1 và v0.76.0 lên v0.80.0. Hai bản vá trực tiếp lần lượt 2.320.645 và 2.201.607 byte, khớp 576 tệp. Thử phục hồi được cả hai bản cũ khi giả lập lỗi khởi động.

## Kiểm tra GPU trên PC

RTX 3060, màn hình 165 Hz, D3D11, NV12 BT.709 giới hạn tổng hợp, đích 1920 × 1080, nét 20%. Không dùng codec điện thoại. Dùng `scripts/test-sharp.ps1` với các tùy chọn sau.

- `-Benchmark` tại v0.79.0, cùng mã băm BDSharp với v0.80.0. Chín lượt 10 giây, mỗi lượt 1.200 lần dựng và 150 mẫu GPU. Với hạn chế nhiễu bật, p95 cho nguồn 1280 × 720 là 0,264 ms khi phóng nét và 0,044 ms ở Lite. Nguồn 1920 × 1080 lần lượt 0,158 và 0,114 ms. Bài độ bền chạy đồng thời. Đây chỉ là thời gian shader.
- `-Switches` tại v0.80.0, nguồn 1280 × 720. 6.000 lần chuyển trong 100 giây. Từ mốc 500 đến 6.000, bộ nhớ GPU cục bộ 38.212 KiB, bộ nhớ riêng tiến trình 75.508 → 81.668 KiB. Không tạo truy vấn GPU cho khung tạm. Trong bản thử riêng tăng số khung chuyển từ 12.000 lên 120.000, được 60.000 lần trong 1.000 giây. Từ mốc 500 đến 60.000, bộ nhớ riêng tăng 76.340 → 112.652 KiB, GPU cục bộ vẫn 38.212 KiB.
- Thử bổ sung bằng bản sao riêng của Native/Verify.cpp. Trong cùng tiến trình, gọi benchmark 12 lượt, mỗi lượt 12.000 lần dựng, 100 giây. Sáu lượt đầu giữ bộ lọc, sáu lượt sau bật tắt 6.000 lần mỗi lượt. Đọc PrivateUsage của GetProcessMemoryInfo sau khi hủy bộ lọc, texture, renderer và cửa sổ 1,5 giây. Nhóm đầu còn 30.880–31.764 KiB, nhóm sau 37.904–42.796 KiB. Số handle sau mỗi lượt nằm trong 273–283. Cần phân tích cấp phát CPU và driver khi chuyển cực nhanh. Chưa thể kết luận rò rỉ hoặc suy ra mức tăng khi chơi bình thường. Mã thử tạm không đi vào gói. Đã trả lại Verify.cpp và dựng lại với hash BDSharp khớp.
- `-Endurance` với mã v0.76.1, trước thay đổi bộ lọc 2.1. Hai lượt cùng tiến trình dùng nguồn 1280 × 720, luân phiên phóng nét và Lite, bỏ lọc mỗi 10 giây. Mỗi lượt 432.000 lần dựng. Lượt đầu mất 4.229,20 giây, p95/p99 GPU 0,256/0,534 ms, không đạt lịch 3.600 giây. Lượt sau mất 3.600,00 giây, p95/p99 0,255/0,577 ms. Kiểm tra hủy frame và meter cuối mỗi phiên đều qua. Không coi kết quả này là thử hai giờ trên Super Sharp 2.1 hay FPS game.

## Còn phải kiểm chứng

ADB chưa thấy điện thoại trong đợt này. Chưa xác nhận FPS thực trong game, độ trễ Wi-Fi từ chuột đến màn hình, độ nóng hay cảm giác so với BlueStacks. Thử trên Android thật với cùng game, cùng cảnh, ghi model, Hz, kích thước, codec, bitrate, USB và Wi-Fi riêng. So Gốc, Lite và Thích ứng trong 15 đến 60 phút, theo dõi p10, p99, khung bỏ, RTT và nhiệt. Kiểm tra thêm laptop hai GPU và đo độ trễ đầu cuối bằng camera tốc độ cao. Giữ đổi bitrate trực tiếp ở phòng thử cho tới khi có đối chứng thật.

# Đã phát hành v0.72.1 đến v0.76.0

Đã xác minh [v0.76.0 là GitHub Latest](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.76.0) sau khi phát hành. Cả năm bản Community Windows x64 đều công khai, đúng commit, không phải bản thử. Đã đối chiếu kích thước và SHA-256 của 175 tệp, kiểm tra chữ ký danh sách hash ở từng bản. Bảng ghi kích thước bản vá từ phiên bản ngay trước đó.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp |
| --- | --- | ---: | ---: | ---: |
| [v0.72.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.72.1) | 0703274 | 4115 | 684160 | 567 |
| [v0.73.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.73.0) | 30b0fc0 | 4157 | 690672 | 568 |
| [v0.74.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.74.0) | 993cb79 | 4167 | 2155639 | 569 |
| [v0.75.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.75.0) | a8955c3 | 4183 | 694180 | 570 |
| [v0.76.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.76.0) | 0e82e33 | 4212 | 2170593 | 571 |

- v0.72.1 dừng đo Wi-Fi khi có thao tác, hiển thị RTT và thời gian shader khi đủ mẫu và đủ chỗ. Trang Theo dõi gợi ý kiểm tra mạng, PC hoặc Android.
- v0.73.0 thêm Wi-Fi Thi đấu, Cân bằng và Chất lượng cho video Auto. Thi đấu bắt đầu ở 1280 px, 14 Mbps và đệm 0 ms với trần 120 FPS. Phần mềm ưu tiên giảm tải truyền trước khi hạ FPS ở chế độ tự động. scrcpy 5.1 đi kèm chưa có lệnh đổi bitrate trực tiếp. Đổi luồng có thể gây gián đoạn ngắn, nên ứng dụng đợi lúc nghỉ trừ khi phải bảo vệ nhiệt.
- v0.74.0 thêm Super Sharp Lite, hạn chế khuếch đại nhiễu nén và Adaptive · Wi-Fi. Bảo vệ FPS có thể bỏ phóng nét, dùng Lite rồi tạm dừng lọc. Đã thử chuyển chế độ trên cùng luồng, chỉnh tay 65%, Lite 18%, Adaptive 24% và đặt lại. Giảm bitrate hay độ phân giải có thể làm mất chi tiết.
- v0.75.0 thêm lựa chọn [thử nhịp lia 120 và 240 Hz](FPS.md) theo mẫu trên PC. Chỉ đổi khi khóa chuột lại, giữ nhịp đặt tay. Gộp chuyển động thẳng dư cùng ngón khi nghẽn kênh ghi. Thử mô phỏng 432.000 nhóm chuyển động.
- v0.76.0 thêm [Tối ưu Wi-Fi + GPU](GPU.md) theo thiết bị, game và mạng. Có hai lượt đối chứng Wi-Fi để so codec, cạnh dài, bitrate, đệm và phóng nét. Chỉ lưu khi bấm Áp dụng, có Hoàn tác. Dùng tối đa 4 kết quả theo mạng trong 7 ngày. Từ chối khi đổi mạng trước lúc lưu. Cấu hình video áp dụng khi mở phiên. Trì hoãn tạo truy vấn đo GPU tới khung thứ tám, bộ lọc vẫn chạy ngay.

## Kiểm tra và cập nhật

Từng bản đã chạy `scripts/package.ps1` gồm setup, build-sharp, check, build Release --warnaserror, D3D11, smoke, tích hợp với thiết bị mô phỏng, Inno Setup và 30 bản vá. Đã tái hiện lỗi 5, nâng cấp khi DLL USB đang dùng, thử sửa DLL hỏng, phục hồi khi cập nhật lỗi. Kiểm tra lại ZIP với `scripts/smoke.ps1`, `scripts/audit-package.ps1` và `scripts/sign.ps1`. Khi thử nghiệm riêng trước lúc đẩy v0.75.0, kiểm tra Git đã chặn hai thay đổi tạm trong Native. Đã hoàn nguyên chúng, chạy lại build-sharp và test-sharp rồi so SHA-256 BDSharp với gói đã tạo trước đó, kết quả khớp.

`Tests --cfg` đọc gialap.cfg, nhận 35 mục, 32 nút, 25 điều khiển hoạt động, không thực thi script nhập. Thử trên bản sao với WASD và chuột phải bắn qua 60 lượt lia, cặp nút chuột qua 120 lượt lia, Mouse5 giữ và nhả ba điểm. Ca tích hợp kiểm tra đi chéo, bắn, ngắm, đảo hướng và nhả theo cả hai thứ tự. Không ghi phím ngoài ứng dụng, không bật lại lịch báo cáo.

Đã chạy `git diff --check`, `scripts/release.ps1` kiểm tra rồi `-Publish`, `Tests --verify-latest` tải lại Setup và ZIP, `--replay-update` offline và online thử phục hồi, cập nhật và khởi động. Đã thử thêm hai đường nâng cấp trực tiếp từ v0.72.0 và v0.42.1 lên v0.76.0, lần lượt tải 2.178.097 và 2.303.609 byte. Bài thử cục bộ phục hồi được bản cũ khi giả lập khởi động lỗi. Cả gói cục bộ và bản tải trực tuyến đều khớp 571 tệp sau nâng cấp và khởi động được.

## Số đo tại máy và giới hạn

Windows x64, NVIDIA GeForce RTX 3060, màn hình 165 Hz. Tất cả phép thử dưới đây dùng ảnh NV12 BT.709 giới hạn tổng hợp, đầu ra 1920×1080, nhịp đặt 120 Hz. Không dùng điện thoại, codec truyền video hay mạng. Các số p95 chỉ đo lệnh xử lý shader trên GPU.

- `scripts/test-sharp.ps1 -Hour` trên mã Native v0.74.0 giữ nguyên qua v0.75.0, nguồn 1280×720, độ nét 20%, màu FPS Competitive, hạn chế nhiễu, chuyển Lite và phóng nét mỗi 5 phút, thử tắt và bật lại mỗi 10 giây. 432.000 lượt dựng trong 3.600 giây, 53.641 mẫu, p50/p95/p99 là 0,243/0,256/0,705 ms. Từ phút 1 tới phút 60, handle từ 450 xuống 446, bộ nhớ riêng từ 79.496 lên 91.776 KiB.
- `scripts/test-sharp.ps1 -Benchmark` trên v0.76.0, 7 lượt, mỗi lượt 10 giây, 1.200 lần xử lý và 150 mẫu, độ nét 20%. Nguồn 720p, p95 khi phóng nét mặc định 0,233 ms, màu FPS Competitive 0,243 ms, cùng màu tắt phóng nét 0,075 ms, Lite kèm hạn chế nhiễu 0,041 ms. Nguồn 1080p, p95 mặc định và FPS Competitive đều 0,151 ms, Lite 0,080 ms.
- `scripts/test-sharp.ps1 -Switches` trên v0.76.0 và thử tương đương trên bản sao v0.75.0, nguồn 720p, mỗi lượt 6.000 chu kỳ tắt và bật xen kẽ Lite và phóng nét trong 100 giây. Bộ nhớ riêng tăng 36,5 MiB ở lượt trước thay đổi, 12,5 MiB và 19,7 MiB ở hai lượt sau. Không còn cấp truy vấn đo cho đầu ra chỉ tồn tại hai khung. Mức tăng vẫn cần theo dõi, chưa đủ dữ liệu để khẳng định nguyên nhân hoặc loại trừ rò rỉ.

Chưa có Android sẵn sàng qua ADB. Chưa xác nhận 120 FPS thực, chất lượng ảnh game, độ trễ tay tới hình hoặc độ mượt so với BlueStacks. Bước tiếp theo là thử cùng cảnh trên điện thoại thật qua Wi-Fi và đối chiếu USB, ghi model, thời lượng, codec, kích thước, bitrate, nhiệt, FPS p10, khung bỏ, RTT, p99 nhịp dựng, đo tay tới hình riêng và theo dõi bộ nhớ qua nhiều phiên.

# Đã phát hành v0.68.1 đến v0.72.0

GitHub Latest khi kiểm tra là [v0.72.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.72.0). Năm bản Community Windows x64 công khai, đúng commit. Mỗi bản có 35 tệp đã đối chiếu kích thước, SHA-256 và chữ ký danh sách hash. Bản vá trong bảng tính từ bản liền trước.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp |
| --- | --- | ---: | ---: | ---: |
| [v0.68.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.68.1) | cac12a5 | 3896 | 671324 | 562 |
| [v0.69.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.69.0) | c3a320f | 3905 | 676794 | 563 |
| [v0.70.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.70.0) | caf1f5f | 3908 | 2138450 | 564 |
| [v0.71.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.71.0) | accf931 | 3962 | 678647 | 565 |
| [v0.72.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.72.0) | 786036f | 4111 | 688545 | 566 |

- v0.68.1 ngừng phép đo USB khi bắt đầu thao tác, bỏ mẫu dở và tách thời gian xử lý, đợi ghi và ghi socket khi chơi bốn điểm chạm.
- v0.69.0 thêm USB Ultra Low Latency cho Auto qua cáp. Đệm hình 0 ms, ưu tiên GPU, giảm điểm thẳng dư của cùng ngón khi hàng đợi bị dồn. Xem [thiết lập FPS](FPS.md).
- v0.70.0 bảo vệ vùng sáng và viền màu, đối chiếu GPU giải mã với GPU dựng hình, chỉ thử lại phóng nét một lần khi đã ổn định và nghỉ tay. Đã xác nhận bề mặt giải mã và thiết bị dựng D3D11 trên RTX 3060.
- v0.71.0 giữ phần lẻ pixel khi đặt lại điểm lia, xử lý nhiều lần đảo hướng trong một nhịp, so 120 với 240 Hz tại chỗ. Đã thử 100.000 bước đổi hướng bốn điểm chạm, so đường lia ở 400 đến 3200 DPI, kiểm tra hiển thị 8000 Hz. Đây là dữ liệu mô phỏng.
- v0.72.0 thêm [Tối ưu USB + GPU](GPU.md) theo game, đối chiếu codec hoặc 1280 px với hai lượt gốc, xác nhận trước khi lưu, có hoàn tác và hết hạn sau 7 ngày. Không tạo lịch đo nền. Đã thử giữ kích thước cửa sổ, lưu riêng USB và Wi-Fi, từ chối khi đổi game, áp dụng và phục hồi trong môi trường thử.

## Kiểm tra từng bản

Đã chạy scripts/package.ps1 gồm setup.ps1, build-sharp.ps1, check.ps1, build Release --warnaserror, D3D11, smoke, tích hợp, thử cài đặt, DLL USB đang dùng và 30 bản vá. Kiểm tra riêng ZIP bằng scripts/smoke.ps1, audit-package.ps1 và sign.ps1. Tests --cfg trên bản sao gialap.cfg xác nhận thao tác giữ WASD, chuột phải và lia, 120 lượt lia với cặp nút chuột, Mouse5 chạm ba điểm. Không chạy script nhập. Đã chạy git diff --check, scripts/release.ps1 kiểm tra rồi -Publish, Tests --verify-latest tải lại Setup và ZIP, --replay-update offline và online kiểm tra phục hồi, cập nhật và khởi động. Đường trực tiếp v0.68.0 và v0.42.1 lên v0.72.0 lần lượt tải 2.154.724 và 2.277.467 byte, cùng khớp 566 tệp.

## Số đo GPU và phần còn thiếu

Máy Windows x64, NVIDIA GeForce RTX 3060, màn hình 165 Hz. Dùng ảnh NV12 tổng hợp, không có codec truyền từ Android. Với mã Native của v0.70.0 giữ nguyên đến v0.72.0, verify.exe --soak chạy 1.800 giây, nhịp đặt 120 Hz, FPS Competitive 20%, 1280×720 lên 1920×1080. Có 216.000 lượt xử lý, 180 lần kiểm tra giải phóng khi tắt và 26.821 mẫu GPU. Thời gian shader p50/p95/p99 lần lượt 0,242/0,251/0,679 ms. Bộ nhớ GPU cục bộ 34.444 KiB ở phút 1 và phút 30. Bộ nhớ riêng của tiến trình thử từ 76.832 lên 84.764 KiB trong cùng khoảng, cần theo dõi dài hơn để xác định nguyên nhân.

scripts/test-sharp.ps1 -Benchmark trên v0.72.0, mỗi ca 10 giây, 1.200 lượt, 150 mẫu GPU, 20%, đích 1920×1080. Shader p95 mặc định 0,145 ms ở nguồn 1080p và 0,249 ms khi phóng 720p. FPS Competitive lần lượt 0,145 ms và 0,250 ms. Với nguồn 720p, FPS Competitive tắt riêng phóng nét là 0,073 ms. Đây chỉ là thời gian GPU của shader.

ADB không có điện thoại trực tuyến khi kiểm tra. Chưa xác nhận FPS game, độ trễ thao tác đến hình, chất lượng ngắm thực tế, chuyển giữa hai GPU hoặc lợi ích codec trên thiết bị thật. Bước tiếp theo là đo cùng cảnh trên điện thoại USB, ghi model, tần số, codec, kích thước, thời lượng, nhiệt độ, FPS p10, khung bỏ, RTT và bốn điểm chạm khi bật và tắt lọc. Đo độ trễ đến hình riêng bằng camera tốc độ cao. Giữ tùy chọn tắt tự đo.

# Đã phát hành v0.64.1 đến v0.68.0

GitHub Latest khi xác minh là [v0.68.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.68.0). Cả năm bản Community Windows x64 đã công khai. Đã đối chiếu tag với commit, kích thước, SHA-256 của 35 tệp mỗi bản và chữ ký danh sách hash. Cột bản vá tính từ bản liền trước.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp |
| --- | --- | ---: | ---: | ---: |
| [v0.64.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.64.1) | d580dd3 | 2981 | 661316 | 557 |
| [v0.65.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.65.0) | a0d9369 | 2985 | 2127689 | 558 |
| [v0.66.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.66.0) | d607a89 | 3001 | 673849 | 559 |
| [v0.67.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.67.0) | a17f6b0 | 3885 | 669452 | 560 |
| [v0.68.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.68.0) | 53ee65b | 3895 | 681419 | 561 |

- v0.64.1 xóa mẫu GPU cũ khi đổi kích thước hoặc trần FPS, tách thời gian xử lý đầu vào, đợi ghi và ghi socket khi lia bốn ngón. Mô phỏng một giờ ở 120 Hz và 10.800 lượt nhả khi mất focus.
- v0.65.0 giảm nhiễu vùng tối và quầng sáng, thêm bảo vệ phóng nét khi GPU quá tải ngắt quãng. So hai GPU theo ba lượt A/B/A, không tự chọn thay người dùng. Đã kiểm tra thiết bị Direct3D thực khớp LUID trên RTX 3060. Xếp hạng hai GPU mới kiểm tra với dữ liệu giả lập.
- v0.66.0 giảm bớt bước lia thẳng khi đường ghi Wi-Fi liên tục bị dồn, giữ nguyên ranh giới bấm nhả. Thử giảm sớm bitrate khi có đủ ba tín hiệu độc lập. Đã kiểm tra tách USB, hủy phép đo và bảo vệ giao tranh.
- v0.67.0 thử Raw, Precision, Adaptive và Thi đấu, cả hai trục và đảo hướng, thêm quãng rê góc 90°, 180°, 360° và gợi ý hệ số theo trạng thái. Xem [FPS](FPS.md).
- v0.68.0 ghép kiểm tra bộ phím cục bộ với đối chứng GPU và gợi ý Wi-Fi có điều kiện. Kiểm tra lưu, loại mẫu không tương đương, hết hạn, đổi game, áp dụng và hoàn tác. Xem [GPU](GPU.md).

## Kiểm tra và phục hồi

Mỗi bản chạy scripts/package.ps1 gồm setup.ps1, check.ps1, build Release --warnaserror, D3D11, smoke, hai ca tích hợp, thử cài riêng, DLL đang bị khóa và 30 bản vá. Chạy scripts/smoke.ps1 trên ZIP, audit-package.ps1, sign.ps1, Tests --cfg trên bản sao gialap.cfg không thực thi script. Xác nhận giữ WASD + chuột phải khi lia và Mouse5 nhấn nhả ba điểm. Chạy scripts/release.ps1 kiểm tra và -Publish. Tests --verify-latest tải lại Setup và ZIP, --replay-update offline và online kiểm tra phục hồi rồi nâng cấp và khởi động. Thử thêm đường trực tuyến v0.42.1 và v0.64.0 lên v0.68.0. Đã chạy git diff --check.

Trước khi phát hành v0.65.0, cửa sổ thử tổng hợp có lần kết thúc sau 3 giây hoặc không còn khả dụng. Đã thêm nhật ký mã thoát và đặt cửa sổ thử xa tâm màn hình. Chưa xác định nguyên nhân dứt điểm. Với v0.67.0 có lần dư một MOVE trong ca mất focus. Đã cách ly chuyển động vật lý ở ca này và giữ kiểm tra thứ tự từng gói, bốn mã chạm nhả đúng. Các bản phát hành đều qua quy trình đầy đủ sau khi chạy lại.

## GPU thử nghiệm

Máy phát triển dùng NVIDIA GeForce RTX 3060, màn hình 1920×1080 165 Hz. Đầu vào NV12 BT.709 tổng hợp, độ nét 20%. Thời gian chỉ tính shader, không bao gồm mã hóa, truyền mạng, giải mã, hiển thị hoặc phản hồi người chơi.

Bài thử 30 phút chạy riêng trên cùng mã Verify.cpp đưa vào v0.66.0, có thể lặp lại bằng scripts/test-sharp.ps1 -Soak. Nguồn 1280×720 phóng lên 1920×1080, FPS Competitive, 216.000 lượt trong 1.800 giây, 26.821 mẫu GPU, p50/p95/p99 là 232/243/865 µs. Nhả khung và bật lại mỗi 10 giây. Tại phút 1, 15, 30 bộ nhớ riêng của tiến trình lần lượt 79.612, 89.076, 89.328 KiB, DXGI local 34.380, 34.444, 34.444 KiB. Có tác vụ đóng gói và thử khác trên máy trong thời gian này. Không kết luận toàn bộ ứng dụng không rò rỉ bộ nhớ từ phép thử này.

Chạy scripts/test-sharp.ps1 -Benchmark tại v0.68.0, mỗi ca 1.200 lượt ở nhịp mục tiêu 120 Hz, đích 1920×1080.

| Chế độ và nguồn | p50 (µs) | p95 (µs) | p99 (µs) |
| --- | ---: | ---: | ---: |
| Trung tính · 1080p | 112 | 113 | 137 |
| Trung tính · 720p phóng lên 1080p | 227 | 228 | 228 |
| FPS Competitive · 1080p | 119 | 137 | 138 |
| FPS Competitive · 720p phóng lên 1080p | 233 | 234 | 243 |
| FPS Competitive · 720p tắt phóng nét | 59 | 60 | 68 |

Chưa có Android trực tuyến khi kiểm tra. Không xác nhận 120 FPS trên điện thoại, độ trễ từ tay đến hình, lợi ích qua Wi-Fi hoặc ngang bằng BlueStacks. Tiếp theo cần đo trên laptop hai GPU và Android thật, cùng game, cùng cảnh trên USB và Wi-Fi, ghi model, thời lượng, kích thước, codec, nhiệt độ, p10, khung bỏ, khứ hồi, số liệu bốn điểm và đo phản hồi màn hình riêng.

# Đã phát hành v0.60.1, v0.61.0, v0.62.0, v0.63.0 và v0.64.0

Latest khi xác minh là [v0.64.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.64.0). Năm bản Community Windows x64, từng bản đều đã đối chiếu tag, commit, trạng thái công khai, chữ ký danh sách hash, kích thước và SHA-256 của đủ 35 tệp. Cột bản vá tính từ phiên bản liền trước.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp |
| --- | --- | ---: | ---: | ---: |
| [v0.60.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.60.1) | 0af22f0 | 2939 | 845877 | 552 |
| [v0.61.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.61.0) | 9d33e1e | 2942 | 2115877 | 553 |
| [v0.62.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.62.0) | eff95a4 | 2964 | 632680 | 554 |
| [v0.63.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.63.0) | 81458b1 | 2970 | 2118241 | 555 |
| [v0.64.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.64.0) | 301eeb4 | 2976 | 2117547 | 556 |

- v0.60.1 giới hạn cập nhật ảnh mẫu và kiểm tra nhả khung ở 100 vòng bật tắt. v0.61.0 cho chọn GPU dựng hình qua DXGI, giảm nhiễu viền và bổ sung chế độ Performance, Balanced. Đã xác nhận LUID yêu cầu khớp với Direct3D trên RTX 3060. Đổi thứ tự, khởi động lại, card bị tháo và hai card giống nhau mới kiểm tra bằng dữ liệu giả lập.
- v0.62.0 xử lý ngay nhịp chuột đến hạn trong chế độ thi đấu với luồng Raw Input riêng. Thử hai vai trò chuột, mỗi vai trò 1.000 lần đảo hướng, không mất điểm di chuyển, bắn và ngắm. Chuyển hệ số bắn và ADS chỉ thay độ nhạy. Mặc định giữ thiết lập cũ.
- v0.63.0 đo p95/p99 khoảng dựng khung của trình phát BDSharp, thời gian xử lý phía PC và chuỗi khung chậm. Đã kiểm tra ba lượt 15 giây dùng video H.264 tổng hợp 480×240 trên d3d11va. Kiểm tra giảm bước thẳng trong gói Wi-Fi cũ, giữ hướng đổi, giữ nhấn và nhả.
- v0.64.0 thêm Tối ưu cho game này. Chỉ gợi ý khi đủ dữ liệu tương đương, kiểm tra lại game trước khi ghi, cho hoàn tác và giữ tách biệt chế độ USB, Wi-Fi. Kiểm tra không tự bật bộ lọc sau khi tắt thủ công, không bật đo hoặc báo cáo nền. Xem [hướng dẫn GPU](GPU.md).
- Mỗi bản chạy scripts/package.ps1 gồm setup, check.ps1, build Release --warnaserror, kiểm tra D3D11, smoke, tích hợp trong phiên thường và bị ngắt, bộ cài cách ly, khóa DLL, sửa tệp và 30 bản vá. Chạy lại scripts/smoke.ps1 trên ZIP giải nén, audit-package.ps1, sign.ps1 và Tests --cfg trên bản sao gialap.cfg, giữ WASD và bắn phải khi lia, thử ba điểm với Mouse5. Không chạy script nhập.
- Mỗi bản đã chạy scripts/release.ps1 kiểm tra và -Publish, Tests --verify-latest tải Setup và ZIP để xác thực, --replay-update offline/online kiểm tra phục hồi sau lỗi khởi động và nâng cấp thật trong thư mục thử. Nâng thẳng từ v0.42.1 và v0.60.0 lên v0.64.0 đều khởi động được. Đã chạy git diff --check. Trong lần thử trước phát hành, ca xác nhận đề xuất đọc nhầm thông báo cũ. Đã đặt lại nội dung như lúc bắt đầu phép đo mới và kiểm tra lại cả trường hợp đổi game lẫn lưu, hoàn tác.

## GPU trên máy phát triển ở v0.64.0

Chạy scripts/test-sharp.ps1 -Benchmark trên NVIDIA GeForce RTX 3060, màn hình 1920×1080 165 Hz, NV12 BT.709 tổng hợp, độ nét 20%, đích 1920×1080. Mỗi ca có 1.200 lượt xử lý ở nhịp mục tiêu 120 Hz, 10 giây, 150 mẫu. Thời gian bên dưới chỉ gồm shader, không tính giải mã, truyền mạng hoặc trình bày lên màn hình.

| Chế độ và nguồn | p50 (µs) | p95 (µs) | p99 (µs) |
| --- | ---: | ---: | ---: |
| Trung tính · 1080p | 105 | 134 | 135 |
| Trung tính · 720p phóng lên 1080p | 223 | 732 | 793 |
| FPS Competitive · 1080p | 114 | 115 | 135 |
| FPS Competitive · 720p phóng lên 1080p | 228 | 237 | 238 |
| FPS Competitive · 720p tắt phóng nét | 68 | 68 | 69 |

Chưa có điện thoại Android trực tuyến khi kiểm tra. Chưa xác nhận duy trì 120 FPS, độ trễ tay đến hình hoặc hiệu năng Wi-Fi thực. Bước tiếp theo là so ba lượt cùng cảnh chuyển động trên USB và Wi-Fi riêng, ghi model, thời lượng, codec, độ phân giải, FPS, p10, khung bỏ, nhiệt độ và khứ hồi. Kiểm tra bật tắt trên GPU tích hợp và game thực.

# Đã phát hành v0.57.1, v0.58.0, v0.59.0 và v0.60.0

Latest khi kiểm tra là [v0.60.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.60.0). Bốn bản Community Windows x64 công khai trên main. Đã kiểm tra tag, commit, chữ ký danh sách hash, kích thước và SHA-256 của 35 tệp từng bản. Cột bản vá tính từ bản liền trước.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp |
| --- | --- | ---: | ---: | ---: |
| [v0.57.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.57.1) | cfa4d9f | 2930 | 833182 | 548 |
| [v0.58.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.58.0) | 4291ad5 | 2931 | 838166 | 549 |
| [v0.59.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.59.0) | d553667 | 2932 | 842044 | 550 |
| [v0.60.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.60.0) | 35ee862 | 2938 | 885002 | 551 |

- v0.57.1 bảo toàn cấu hình phát gốc. Tắt nhanh trên thanh công cụ bỏ xử lý và nhả texture ở khung kế tiếp. Tắt trong thiết lập để lần chiếu mới dùng cấu hình gốc. Không thể suy ra lựa chọn từng bị ghi đè bởi các bản cũ hơn.
- v0.58.0 có trang [GPU Super Sharp](GPU.md) riêng, chỉnh độ nét và sáu thông số màu trong một lượt GPU. v0.59.0 có bốn cấu hình mẫu, tùy chỉnh, so hai bên và liên kết theo game trên từng điện thoại. v0.60.0 thêm gợi ý theo p95, giảm tải hai bước, tắt phóng nét độc lập và hiển thị chênh lệch FPS qua ba lượt đo chủ động. Không bật tự đo hay báo cáo nền.
- Chạy scripts/package.ps1 từng bản, gồm scripts/check.ps1, build Release, kiểm tra shader, smoke, tích hợp, bộ cài cách ly, khóa tệp, phục hồi và 30 bản vá. Chạy lại scripts/smoke.ps1 từ ZIP, audit-package.ps1, sign.ps1, Tests --cfg trên bản sao gialap.cfg, scripts/release.ps1 kiểm tra trước khi -Publish, Tests --verify-latest, --replay-update offline và online, git diff --check. Cả bốn lần thử lỗi khởi động đều trở về bản trước. Nâng trực tuyến thẳng từ v0.42.1 (995365 byte) và v0.57.0 (886669 byte) lên v0.60.0 cũng khởi động được, khớp 551 tệp đích.
- Video H.264 tổng hợp 480×240, d3d11va. Kiểm tra cùng phiên khi bật tắt, giữ phải bắn, trái ngắm, WASD, lia và nhả, đổi hướng, mất focus, ngắt và nối lại. Ở v0.60.0, lượt gốc → lọc → gốc 3 × 15 giây có 0, 41 và 0 mẫu GPU. Đã kiểm tra hủy phép thử mà không gửi gói chạm. Bản sao gialap.cfg dùng để kiểm tra vai trò bắn, giữ WASD và lia 60 lượt, nhả 3 điểm với Mouse5. Không thực thi script nhập.
- Chạy các ca tương tác lần lượt. Khi chạy đồng thời từng mất focus ở v0.57.1. Ở v0.59.0 phép đo Wi-Fi mô phỏng khi khóa F1 bị hủy do có thêm đầu vào. Tách chuột vật lý trong riêng khoảng mô phỏng rảnh của tiến trình kiểm thử, giữ kiểm tra F1 và điều kiện hủy khi chơi. Ở v0.60.0 đã thu hẹp số lệnh đọc tệp trạng thái mô phỏng để tránh tranh chấp khi Android khởi động chậm. Từng có thêm một điểm chạm ngoài kịch bản ở ca nhả F2 và đếm gói tin, đã tách cú nhấp vật lý trong tiến trình Integration. Các lần chạy cuối đều kiểm tra đầy đủ gói tin.

## GPU trên máy phát triển ở v0.60.0

Chạy scripts/test-sharp.ps1 -Benchmark trên NVIDIA GeForce RTX 3060, màn hình 1920×1080 165 Hz, NV12 BT.709 tổng hợp, độ nét 20%, đích 1920×1080. Mỗi ca có 1.200 lượt xử lý ở nhịp mục tiêu 120 Hz, 10 giây, 150 mẫu. Thời gian bên dưới chỉ gồm shader, không tính giải mã, truyền mạng hoặc trình bày lên màn hình.

| Chế độ và nguồn | p50 (µs) | p95 (µs) | p99 (µs) |
| --- | ---: | ---: | ---: |
| Trung tính · 1080p | 96 | 124 | 125 |
| Trung tính · 720p phóng lên 1080p | 218 | 230 | 231 |
| FPS Competitive · 1080p | 104 | 124 | 124 |
| FPS Competitive · 720p phóng lên 1080p | 223 | 230 | 231 |
| FPS Competitive · 720p tắt phóng nét | 52 | 62 | 63 |

Chưa có điện thoại Android trực tuyến khi kiểm tra. Chưa xác nhận duy trì 120 FPS, độ trễ tay đến hình hoặc hiệu năng Wi-Fi thực. Bước tiếp theo là so ba lượt cùng cảnh chuyển động trên USB và Wi-Fi riêng, ghi model, thời lượng, codec, độ phân giải, FPS, p10, khung bỏ, nhiệt độ và khứ hồi. Kiểm tra bật tắt trên GPU tích hợp và game thực.

# Đã phát hành v0.55.0, v0.56.0 và v0.57.0

Một bản Windows x64 Community. Latest khi kết thúc đợt này là [v0.57.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.57.0). Cả ba phiên bản đã phát hành công khai lần lượt trên main. Đã đối chiếu tag và commit, kích thước và SHA-256 của đủ 35 tệp mỗi bản, kiểm tra chữ ký danh sách hash, bộ cài và ZIP tải từ GitHub. Số byte dưới đây là kích thước bản vá từ phiên bản liền trước.

| Release | Commit | Kiểm tra lõi | Byte bản vá | Tệp khớp sau nâng cấp |
| --- | --- | ---: | ---: | ---: |
| [v0.55.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.55.0) | 9de1f93 | 2913 | 928245 | 544 |
| [v0.56.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.56.0) | eee0ba4 | 2914 | 855260 | 545 |
| [v0.57.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.57.0) | 46a1c3f | 2926 | 871339 | 547 |

- [GPU Super Sharp](GPU.md) là tùy chọn mặc định tắt. Bật trong Hình và tiếng để dùng bộ lọc PC Direct3D 11, chỉnh độ nét và so hình gốc bằng nút tia sáng. Khi có timestamp GPU, chế độ bảo vệ có thể tạm tắt bộ lọc. Bài Thử độ nét chỉ chạy theo yêu cầu. Không thay giao thức Android, không tự bật báo cáo hay tự động đo điện thoại.
- Mỗi bản đã chạy scripts/package.ps1 gồm setup, check, build Release --warnaserror, audit, kiểm tra GPU, smoke, phiên tổng hợp thường và bị ngắt, thử cài đặt trong sandbox, khóa DLL, phục hồi, sửa tệp và kiểm kê 30 bản vá. Đã chạy smoke từ ZIP giải nén, audit-package.ps1, sign.ps1, kiểm tra CFG cá nhân trên bản sao và quay lại phiên bản trước khi giả lập lỗi khởi động. Lượt đầu v0.55.0 từng quá thời gian chờ phép đo Wi-Fi khi F1 rảnh, chạy lại đủ quy trình thành công, chưa xác định được nguyên nhân. Ca này qua lại trên v0.56.0 và v0.57.0.
- Đã chạy scripts/release.ps1 kiểm tra trước khi -Publish, Tests --verify-latest và --replay-update offline/online cho từng bước. Thử thêm cập nhật trực tuyến thẳng từ v0.42.1 (979087 byte) và v0.54.0 (948500 byte) lên v0.57.0, khởi động thành công và khớp 547 tệp. Xem docs/RELEASE.md cho quy trình.
- Với video mẫu H.264 480×240 và giải mã d3d11va, đã thử nút bật tắt khi chiếu, phiên FPS Wi-Fi mô phỏng đệm 0 ms, di chuyển, bắn, ngắm, lia và nhả. Ba lượt 15 giây gốc → làm nét → gốc có lần lượt 0, 41 và 0 mẫu shader. Đã thử hủy chủ động và xác nhận không gửi gói chạm trong bài thử.
- Đã chạy phép thử GPU trên RTX 3060 với ảnh NV12 BT.709 tổng hợp, mức nét 20%, không codec hay mạng. Hai lượt đo độc lập, mỗi ca 1.200 lần xử lý trong 10,00 giây và 150 mẫu GPU. Lượt đầu trên bản dựng thử, lượt sau bằng scripts/test-sharp.ps1 -Benchmark ở commit phát hành. Màn hình PC 1920×1080 165 Hz. Thời gian chỉ tính phần shader, đơn vị ms.

| Ảnh nguồn → đích | p95 lần đầu | p50 bản cuối | p95 bản cuối | p99 bản cuối |
| --- | ---: | ---: | ---: | ---: |
| 1920×1080 → 1920×1080 | 0,101 | 0,097 | 0,101 | 0,536 |
| 1280×720 → 1920×1080 | 0,229 | 0,228 | 0,231 | 0,231 |

**Còn cần kiểm chứng** trên GPU tích hợp, AMD, Intel và Android thật. Chưa có điện thoại sẵn sàng qua ADB. Chưa đo FPS game, mức ổn định dài hạn 120 FPS, độ trễ Wi-Fi hay phản hồi từ phím tới hình thật. Bước tiếp là đo theo docs/GPU.md cùng điều kiện bật và tắt, ghi model, codec, kích thước, thời lượng, p10, khung bỏ, nhiệt độ và phản hồi. Các mục dưới là lịch sử theo mốc.

# v0.57.0 · trước phát hành

v0.56.0 đã công khai và thử cập nhật trực tuyến từ v0.55.0. v0.57.0 thêm đo GPU bất đồng bộ, bảo vệ FPS và thử độ nét theo yêu cầu. Đã chạy build --warnaserror, 2.926 điều kiện, smoke giao diện và thử riêng shader NV12 trên GPU. Cần kiểm gói, thử ba lượt bằng video tổng hợp và xác minh GitHub. Chưa đo Android thật.

# v0.56.0 · trước phát hành

v0.55.0 đã công khai, cập nhật trực tuyến từ v0.54.0 khớp 544 tệp. v0.56.0 đã chạy thử shader phóng 1,5×, giới hạn trên 2×, trả lại điểm ảnh gốc, build --warnaserror và 2.914 điều kiện. Cần kiểm thử trong bộ cài và cập nhật. Chưa có Android thật.

# v0.55.0 · trước phát hành

Đã thử trên GPU bốn cấu hình màu bằng scripts/test-sharp.ps1, dotnet run --project Tests -c Release qua 2.913 điều kiện và scripts/integration.ps1 -WifiOnly qua với video mẫu cùng bộ phím FPS. Cần kiểm gói và bản vá. Chưa có Android thật để đo độ trễ.

# Đã phát hành từ v0.50.1 đến v0.54.0

Một bản đầy đủ Windows x64. Đã xác minh từng Release công khai trên GitHub, không ở trạng thái nháp hay thử nghiệm. Latest khi kết thúc đợt này là v0.54.0. Mỗi hàng ghi bản vá từ phiên bản liền trước, tính bằng byte. Số tệp khớp lấy từ lần chạy nâng cấp và khởi động sau khi tải bản vá thật.

| Release | Commit | Số kiểm tra | Bản vá | Tệp khớp |
|---|---|---:|---:|---:|
| [v0.50.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.50.1) | 7948085 | 2828 | 608684 | 536 |
| [v0.51.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.51.0) | 9c532ae | 2849 | 615109 | 537 |
| [v0.52.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.52.0) | 3cad5b2 | 2889 | 616519 | 538 |
| [v0.53.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.53.0) | 4e5afa1 | 2904 | 624064 | 539 |
| [v0.54.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.54.0) | ff437db | 2912 | 633697 | 540 |

- Với từng mốc đã chạy `scripts/package.ps1`, kiểm tra tích hợp hai chế độ, `scripts/smoke.ps1`, `scripts/audit-package.ps1`, `scripts/sign.ps1`, `Tests --cfg` và `Tests --replay-update` ngoại tuyến trước phát hành. Thử khôi phục khi khởi động lỗi, thử cập nhật khi DLL ADB còn mở và sửa tệp hỏng. Dùng `scripts/release.ps1` để kiểm tra trước rồi phát hành. Kiểm tra lại `--verify-latest`, chữ ký bảng SHA-256, bộ cài, ZIP và `--replay-update` trực tuyến. Đối chiếu 175 tệp bằng dung lượng và mã băm trên GitHub, gồm 150 bản vá.
- Đã thử thêm cập nhật thẳng qua GitHub lên v0.54.0 từ v0.50.0 (636438 byte), v0.42.1 (681322 byte) và v0.33.0 (693415 byte). Cả bốn đường nâng cấp lên v0.54.0 đều khớp 540 tệp và khởi động được. Chạy lại `dotnet build BDuongStacks.slnx -c Release --warnaserror`, `dotnet run --project Tests -c Release --no-build`, thử CFG, smoke và `git diff --check` trên main.
- Thử riêng `scripts/integration.ps1 -WifiOnly` với scrcpy thật và Android mô phỏng. Xác minh bốn điểm chạm trên Wi-Fi giả lập và nhả sạch, ghim bộ phím, đệm 0 ms, kiểm tra F1 khi nghỉ tay. Ca CFG dùng bản sao, không thực thi script nhập. Các bài thử dài giữ thêm Space và C. Bài video thử đệm 4 ms ở cùng trần, kích thước, bitrate và codec.
- Trong đợt dựng, v0.50.1 phải chạy lại ca chờ ADB mô phỏng. Hai lần chạy v0.54.0 dừng khi cửa sổ thử mất tiêu điểm. Chọn lại đúng cửa sổ mô phỏng và chạy qua toàn bộ kiểm tra với cùng mã, giữ nguyên điều kiện tiêu điểm. Khi Windows giữ tệp nguồn trong lúc đồng bộ main, đã kiểm tra từng tệp, đối chiếu cây Git đúng commit đã dựng rồi mới đẩy.
- Chưa có Android thật trực tuyến qua ADB. Chưa xác nhận độ trễ đầu cuối, mức FPS duy trì, ảnh hưởng của hiệu ứng hoặc so sánh trực tiếp với BlueStacks. Bước tiếp theo là chạy cùng cảnh chuyển động trên USB và Wi-Fi theo [quy trình đo](QUALITY.md), thử Chơi FPS và ghi nhận các lần tụt khung khi giữ nhiều nút. Giữ mặc định tắt đo tự động.

# v0.54.0 · Chơi FPS ngay khi kết nối

QuickPlay tạo Preferences trong phiên và xác minh điều khiển trước khi bắt đầu. Không đổi lựa chọn, cài đặt video, tùy chọn lịch sử, liên kết hay bản hoàn tác gốc. Giữ thay đổi đã bấm Lưu và mức Wi-Fi học được khi bật đo. LivePanel vẫn nhả chạm khi đổi ứng dụng và cho đổi bộ thủ công. Xem docs/QUALITY.md về ca mạng mô phỏng, CFG, video đối chứng và thử máy thật. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.53.0 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.53.0 · Thử video trên Wi-Fi và USB

VideoTrial và VideoReading giữ cùng trần, kích thước, bitrate, loại mẫu thiếu chuyển động, kiểm tra biến động RTT và ưu tiên đệm thấp. Diagnostics dùng Direct3D 11, chỉ đọc, tối đa bảy lượt theo yêu cầu. WindowPulse chỉ lấy mốc thời gian từ cửa sổ thuộc tiến trình đang thử. [Lệnh điều khiển scrcpy 5.1](https://github.com/Genymobile/scrcpy/blob/v5.1/app/src/control_msg.h) có reset video, chưa có lệnh đổi bitrate. [SurfaceEncoder](https://github.com/Genymobile/scrcpy/blob/v5.1/server/src/main/java/com/genymobile/scrcpy/video/SurfaceEncoder.java) lấy bitrate từ tùy chọn khởi tạo. Giữ điều kiện nghỉ tay và mở khóa trước khi điều chỉnh bằng cách mở lại luồng. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.52.0 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.52.0 · Khóa chuột nhanh và kiểm tra sáu điểm chạm

RawMousePump chuẩn bị cửa sổ trống trước khi khóa, chỉ đăng ký nhận chuột lúc khóa, không chờ 200 ms trên UI. Mỗi lượt dùng bộ nhận mới, dự phòng bằng cửa sổ chiếu. MouseSetup pipeline 6. CombatEndurance mô phỏng 40 tổ hợp tốc độ chuột, nhịp gửi và vai trò, giữ thêm Space và C. Không tự đổi bộ phím đang lưu. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.51.0 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.51.0 · Chọn chất lượng theo mạng Wi-Fi

WifiStart đo tối đa 8 giây. WifiGuide lấy mức thận trọng hơn của hai đợt ADB. Chỉ thử mức cao nhất khi đã có lịch sử ổn định, pin dưới 40 °C và đủ độ phân giải. Lưu tối đa 4 mức qua khóa băm hồ sơ mạng Windows và điện thoại sau ít nhất 90 mẫu ổn định. Bỏ qua dữ liệu quá 14 ngày hoặc nhiều mạng. Không lưu tên mạng. Cảnh báo gửi chậm cần 3 cửa sổ có số đo mới kèm mất khung. Phục hồi tối đa một bước mỗi phiên sau hai đợt tốt, khi đủ mẫu, rảnh tay và đã mở khóa. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.50.1 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.50.1 · Giữ trần 120 FPS khi giảm tải Wi-Fi

Overlay.WifiIdle tách khỏi Busy. Cho phép một ngón Look đứng yên, cấm đo khi đang giữ phím, gõ, chỉnh, có cử chỉ hoặc đang lia. Giữ nguyên hàng rào mở lại video. Với trần 120 cố định chỉ thay bitrate tự động đến sàn 14 Mbps. UpgradeReplay kiểm tra trùng và in mã băm tên tương đối nếu lệch. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.50.0 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# Đã phát hành v0.46.1 đến v0.50.0

Cả năm bản đều là GitHub Release công khai trên kênh Community, từng bản được kiểm tra khi là Latest. [v0.50.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.50.0) đang là Latest tại thời điểm xác minh. Các mục theo phiên bản bên dưới mô tả thay đổi trước khi phát hành. Bảng này ghi kết quả sau phát hành.

| Bản | Commit | Kiểm tra lõi | Nâng từ | Bản vá (byte) | Tệp khớp ZIP sau nâng |
| --- | --- | ---: | --- | ---: | ---: |
| [v0.46.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.46.1) | 398bf66 | 2.583 | v0.46.0 | 593.682 | 531 |
| [v0.47.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.47.0) | b3e9366 | 2.638 | v0.46.1 | 646.819 | 532 |
| [v0.48.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.48.0) | be58e7c | 2.705 | v0.47.0 | 597.116 | 533 |
| [v0.49.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.49.0) | e14bfba | 2.729 | v0.48.0 | 599.409 | 534 |
| [v0.50.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.50.0) | a486f4e | 2.822 | v0.49.0 | 619.859 | 535 |

- Từng bản chạy `pwsh -File scripts/package.ps1` gồm check, build với cảnh báo thành lỗi, kiểm tra CSV, giao diện, hai lượt tích hợp, ZIP, khóa DLL, khôi phục lỗi và sửa tệp hỏng. Đã chạy riêng smoke trên ZIP giải nén, audit thành phần và kiểm tra chữ ký danh mục. Dùng `dotnet run --project Tests -c Release --no-build -- --cfg <đường-dẫn>` với CFG người dùng trên bản sao, thử ghép vai chuột, quét, nhả và nhóm ba điểm X2. Không chạy script nhập, không đưa CFG vào Git.
- Trước khi công khai, chạy `--replay-update` ngoại tuyến với các cặp trên, gồm mô phỏng lỗi khởi động và khôi phục. Đẩy main, chạy `scripts/release.ps1` kiểm tra rồi `-Publish`. Xác minh commit tag, trạng thái công khai, kích thước và SHA-256 của 175 tệp qua GitHub, mỗi bản 30 bản vá và 5 tệp khác. Dùng `--verify-latest` để kiểm tra chữ ký danh mục, tải và đối chiếu ZIP cùng Setup. Chạy `--replay-update` trực tuyến, kiểm tra toàn bộ tệp, dữ liệu cục bộ và khởi động. Xem cú pháp tại [RELEASE](RELEASE.md).
- v0.50.0 còn thử thẳng từ v0.46.0 ngoại tuyến và trực tuyến (672.977 byte), từ v0.42.1 trực tuyến (657.933 byte). Cả hai khớp 535 tệp. `scripts/integration.ps1 -WifiOnly` qua với adb thử cô lập. Mỗi lượt đo có 31 mẫu, không gộp USB, tắt thì không đo. Kiểm tra lại trên main bằng `dotnet build BDuongStacks.slnx -c Release --warnaserror`, bộ Tests và `scripts/smoke.ps1`.
- Lần đầu v0.46.1 gặp lỗi kiểm tra con trỏ khi đợi thống kê. Đã lấy lại focus trước bước kiểm tra và chạy đầy đủ. v0.48.0 từng thiếu focus trên máy thử, chạy lại đạt. GitHub báo lỗi máy chủ khi tải lên, đã tiếp tục bản nháp cùng commit. Lần thử trực tuyến đầu v0.49.0 → v0.50.0 báo danh sách thay đổi không khớp. Kiểm tra lại danh mục và ZIP thấy đúng 10 tệp thay đổi. Năm lần chạy lại liên tiếp đều đạt, gồm ba lần giải nén mới cả hai đầu. Chưa xác định nguyên nhân lần đầu. Nếu tái hiện, ghi riêng số lượng và tên tệp chênh lệch đã lọc dữ liệu riêng trước khi dọn thư mục thử.
- Chưa có điện thoại thật trong danh sách ADB. Các bài 40 tổ hợp chuột và mốc 15/30/60 phút dùng mô phỏng. Bước tiếp theo là [đo trên Android](QUALITY.md) cùng cảnh, cùng thiết lập và kiểm tra đổi địa chỉ mạng trên máy thật. Chưa có bằng chứng để công bố mức FPS, độ trễ hiển thị hoặc so sánh độ mượt với BlueStacks.

# v0.50.0 · So sánh Wi-Fi với USB trong phiên chơi

LinkComparison so khớp khóa băm thiết bị và game trong RAM tại thời điểm người dùng bấm, kích thước, Plan, bộ giải mã, hiển thị và nhiệt. Không lấy mẫu khi luồng đứt, đang sửa hoặc đo cửa sổ. Đối chiếu ScopedMotion cả phiên cần cùng cấu hình chuột, nhịp xử lý và tối thiểu 30 lượt. CSV tách Wi-Fi, USB, độ tuổi và dao động. Không tạo báo cáo nền. Xem docs/QUALITY.md về kiểm thử thủ công. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.49.0 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.49.0 · Hiệu chỉnh ngắm và bắn theo từng trục

CombatCalibration tính trung vị ba số đo cùng trạng thái, giới hạn độ trải 10%, bảo toàn trục còn lại, xét DPI và hệ số ADS đã nhân vào ngắm + bắn. Dùng MousePreset, VerticalGains và PreviousMouse có sẵn. Từ chối sai tỷ lệ hoặc ngoài khoảng hỗ trợ. Đây là ước tính cần kiểm chứng trong game, nhất là khi bật tăng tốc. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.48.0 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.48.0 · Chạy, bắn, ngắm và lia đồng thời

ScopedMotion trong SessionLatency và CSV chỉ tính khi có tiếp xúc ngắm độc lập, cần, bắn và lia. Đo ở PC. Không suy ra thời gian game hiển thị. Chỉ rút dày hơn với MOVE khi giao chiến, hàng đợi ≥ 8 và gói mới nhất trong nhóm đã chờ ≥ 16,67 ms. Không ghép qua ranh giới ngón hay ngữ cảnh. LookFrames lọc độc lập theo trục trong Adaptive. Kiểm tra cả hai cách phân vai chuột và 60–240 Hz. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.47.0 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.47.0 · Giảm tải Wi-Fi khi rảnh tay

WifiPacing tách khỏi số đo USB. Đòi hỏi hai đợt 31 mẫu cách 30–55 giây, p95 ≥ 35 ms hoặc p95 − p50 ≥ 12 ms, và năm mẫu video liên tiếp bỏ ≥ 5% khi có chuyển động, tải PC chưa cao. Chỉ áp dụng khi có lớp điều khiển, không ghi hình, không cấu hình tay hay hồ sơ đo. Hủy phép đo khi bận. Giữ cơ chế bảo vệ nhiệt và chờ ít nhất 3 giây sau thao tác. Mỗi lần mở lại cần thu mẫu mới. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.46.1 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.46.1 · Nối lại Wi-Fi

Nhớ mã băm định danh TLS. Khi đổi địa chỉ chỉ nối lại dịch vụ duy nhất khớp và kiểm chứng lại qua ADB. Dùng địa chỉ cũ khi mDNS không trả kết quả, không quét mạng. Giữ riêng hồ sơ Wi-Fi nếu chưa chọn dùng chung. Chặn nhấn chuột kích hoạt cửa sổ chiếu ngoài trình sửa để tránh chạm ngoài ý muốn. Chưa xác định nguyên nhân duy nhất của cặp chạm thừa v0.46.0. Kiểm tra bằng scripts/package.ps1, bài thử CFG, nâng cấp từ v0.46.0 và xác minh sau phát hành. Kết quả thực tế sẽ ghi sau khi công khai. Chưa có số đo Android thật.

# v0.46.0 · Bản hợp nhất và Wi-Fi

- Đã khôi phục một bản đầy đủ tính năng, đường dẫn dữ liệu và updater Community. Giữ sửa lỗi phím chuột, Auto FPS và phân tích CSV của các bản nội bộ. Bổ sung ghép mã, tìm cổng, xác minh đúng thiết bị, thử nối lại Wi-Fi và điều chỉnh bitrate tự động.
- [GitHub Release v0.46.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.46.0) công khai, Latest trỏ đúng tag `93db23a`. Đã chạy `scripts/release.ps1` kiểm tra rồi `-Publish`. Đối chiếu kích thước và SHA-256 đủ 35 tài sản, gồm Setup 76.408.244 byte, ZIP 89.427.988 byte, 30 delta và 3 tệp kiểm chứng. Chữ ký updater riêng, chưa ký Authenticode.
- `pwsh -File scripts/package.ps1` đã chạy setup, check, build Release với cảnh báo thành lỗi, 2.582 kiểm tra, kiểm kê, CSV, smoke, integration và thử cài đặt trong thư mục cô lập. Đã xem giao diện Wi-Fi ở 938 × 620. Fixture kiểm tra ghép mã qua stdin, phân biệt hai cổng, thiếu mDNS, ưu tiên đúng máy khi có USB, hủy, từ chối khi đổi định danh. Lượt đầu có một cặp chạm thừa trước ca W + Space trên desktop tương tác. Lượt sau chạy lại cùng commit và giữ nguyên tiêu chí, đạt ở cửa sổ gốc và tích hợp. Chưa xác định nguyên nhân cặp chạm thừa. Thử CFG bằng `Tests --cfg` đạt, không chạy script nhập.
- `scripts/sign.ps1`, `Tests --verify-latest v0.46.0` xác thực chữ ký và hash hai gói tải về. `Tests --replay-update` từ v0.42.1 đạt cả offline và online. Khôi phục đúng sau lỗi khởi động mô phỏng, bản vá 688.557 byte thay đổi 54 tệp, giữ tệp cục bộ, khớp đủ 530 tệp với ZIP mới và qua đầu dò khởi động. Chưa thử cài trực tiếp từng delta còn lại.
- Chưa có Android sẵn sàng. Chưa đo ghép đôi, gián đoạn, FPS, nhiệt hoặc độ trễ thực tế trên mạng Wi-Fi. Dùng [quy trình đo](DEVICE-TEST.md), tách kết quả USB và Wi-Fi. Không tự bật đo nền.

# v0.45.1 · Sửa lỗi điều khiển và ổn định trình chiếu

- Tạm dừng thương mại hóa. Giữ hai cấu hình thử của v0.45.0. Không thêm key, tài khoản hoặc đo nền. Community v0.42.1 ở `d67f17a` giữ nguyên. Chỉ commit cục bộ và dựng Preview. Không đẩy mã, gắn tag hoặc phát hành.
- Đã tái hiện và sửa lỗi mất đỉnh khi chuột trả nhiều bước nhỏ sau khi dừng một trục, khóa chuột và đổi độ nhạy khi hết chỗ cho điểm ngắm, cùng lệnh MOVE thừa khi nhả phím WASD bị hướng mới lấn át. Thử cả hai trục và chiều, 800/1600/3200 DPI, nhịp xử lý 60/120/240 Hz, đổi vai trò chuột, đổi lớp, nhóm nhiều điểm, nhấn lại và nhả hết. [Chi tiết kỹ thuật](ARCHITECTURE.md).
- Đã tái hiện lỗi Auto FPS hạ chất lượng vì báo cáo đến dồn. Giữ bảo vệ nhiệt. Thêm mức Auto 45 FPS khi điện thoại báo 45–58 Hz. Kiểm tra kế hoạch và tham số scrcpy cho lần thử lại H.264 trên hai cấu hình, bao gồm 30 FPS, 960 px, 3 Mbps. Chưa thử lỗi codec trên điện thoại.
- `pwsh -File scripts/setup.ps1` và `pwsh -File scripts/check.ps1` đạt. Build không cảnh báo, 2.777 kiểm tra, CSV, kiểm kê, smoke Free và Pro. Integration dùng scrcpy thật với H.264 tổng hợp 480 × 240 trong cửa sổ gốc và tích hợp. Đã đưa đúng cửa sổ thử lên trước. Kiểm tra đi chéo, ngắm, bắn, đảo hướng và hai thứ tự nhả, mất bắt chuột, F1, F11, thu nhỏ, xoay, ngắt, kết nối lại và bốn giai đoạn hiệu ứng chỉ đọc.
- `dotnet run --project Tests -c Release --no-build -- --cfg <tệp được phép>` đạt. Đọc 35 mục, 32 nút, 25 nút bật, không chạy 4 script. Thử 120 lượt lia với cặp chuột, thêm 60 lượt giữ WASD và bắn, nhóm ba điểm X2. Xuất CFG cơ bản giữ 25 nút, bỏ 7 mục. Dùng JSON để sao lưu đầy đủ.
- `pwsh -File scripts/preview.ps1` ở `ae4eac6` dựng và chạy smoke hai bản x64 tự chứa. Đã kiểm tra phiên bản EXE và 24 tệp mỗi bản, đọc lại diff và chạy `git diff --check`. Đường dẫn ở `artifacts/current-preview.txt` trên máy dựng.
- ADB có 0 máy sẵn sàng. Chưa xác nhận FPS, độ trễ hay nhiệt trên Android thật. Bước tiếp theo là [đo thủ công trên cùng thiết bị](DEVICE-TEST.md) để so sánh v0.45.0 và v0.45.1 khi giữ WASD, chuột phải bắn, chuột trái ngắm và lia chéo. Ghi model, thời lượng, codec, chiều ảnh, FPS và độ trễ từng chặng. Không dùng kết quả mô phỏng làm số đo thực tế.

# v0.45.0 · Free và Pro Preview nội bộ

- [Community v0.42.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.42.1) giữ nguyên ở `d67f17a`. Đợt này chỉ commit cục bộ, không đẩy, gắn tag, ký, tạo bộ cài hay công bố. [Ma trận tính năng và điều kiện thương mại](COMMERCIAL.md). Tách ba thư mục dữ liệu, không tự chuyển hồ sơ hoặc bật đo nền.
- Free giữ WASD, bắn, ngắm, lia, X/Y cơ bản, tối đa hai bộ mỗi hồ sơ, 15 nút và hai điểm mỗi phím mỗi lớp. Kiểm tra trần 60 FPS, 1280 px cho cả luồng video và đo. Pro Preview có Auto ưu tiên 120, cấu hình nâng cao, CFG, MouseLab và đo chuyên sâu. Nhãn phiên bản mở bảng so sánh. Quyền do build quyết định, chưa có xác thực thuê bao.
- `pwsh -File scripts/check.ps1` đạt. Build cảnh báo thành lỗi, 1.742 kiểm tra, kiểm kê 24 tệp, test CSV, smoke cả Free và Pro, integration H.264 tổng hợp 480 × 240 qua scrcpy thật ở cửa sổ gốc và tích hợp. Đã thử chuột phải bắn, trái ngắm, đổi hướng chéo, hai thứ tự nhả, xoay, ngắt và kết nối lại, chuyển về trình chiếu gốc. Ca Free kiểm tra giới hạn khi cấu hình lưu 240 FPS và cạnh gốc, chuyển theo ứng dụng, thêm điểm thứ ba và lưu trực tiếp. Cần desktop tương tác, đã đưa đúng cửa sổ harness lên trước.
- `dotnet run --project Tests -c Release --no-build -- --cfg <bản CFG được phép>` đạt. Thử 120 lượt lia, phục hồi, chuột phụ ba điểm. Xuất CFG cơ bản giữ 25 điều khiển, bỏ 7 mục. Dùng JSON để sao lưu đầy đủ. Không chạy Script.
- `pwsh -File scripts/preview.ps1` ở `4dbe5b4` dựng hai EXE x64 tự chứa và chạy smoke từng bản. Đọc `artifacts/current-preview.txt` trên máy dựng. Đã đối chiếu 24 tệp trong mỗi thư mục, thử cả ba tham số apply/confirm/after của updater đều bị chặn. Đã xem ảnh hai trang so sánh, kiểm tra Git và `git diff --check`.
- ADB vẫn có 0 máy sẵn sàng. Chưa xác nhận FPS, nhiệt hoặc độ trễ trên điện thoại. Cần [đo thật](DEVICE-TEST.md) trước khi đưa ra số liệu hiệu năng. Chưa cấp phép trả phí, thanh toán, cập nhật riêng, Authenticode hay hoàn tất rà soát quyền phân phối. Bước tiếp theo dự kiến là tài khoản và cấp phép máy chủ. Không dùng Preview làm GitHub Latest của Community.

# v0.44.0 · Đảo trục khi giao tranh

- Tái hiện mất đỉnh khi X vẫn tiến và Y đổi hướng trong một nhịp. Đã sửa trên Competitive và Adaptive. Build Release --warnaserror, 1.654 kiểm tra, smoke EXE, kiểm kê 24 tệp, test-session-summary và Tests --cfg đạt. CFG đọc 35 mục, 32 nút, 25 nút bật. Đã thử bốn chạm, nhả, đảo hướng và nhóm ba điểm. Không đưa CFG vào Git.
- ADB có 0 thiết bị sẵn sàng. Chưa có số liệu vật lý. Đo thủ công theo [DEVICE-TEST](DEVICE-TEST.md), không bật lại báo cáo nền.

# v0.43.0 · Preview cục bộ

- Đã cô lập dữ liệu, lịch sử, video và tải cập nhật khỏi Community v0.42.1. Nút cập nhật mở thông tin thử nghiệm. Cả package và release Community đều từ chối Preview. Không thay tag, không bật đo nền.
- Đã chạy setup, build Release --warnaserror, Tests (1.438), smoke EXE. Đã sửa lỗi thứ tự hủy trên nút cập nhật và kiểm thử lại. `scripts/audit-preview.ps1` qua 24 tệp, thử bản sao có DLL FFmpeg bị sửa đã bị từ chối. [Còn việc trước khi mở bán](COMMERCIAL.md). Chưa có Android sẵn sàng.

# Bàn giao sau v0.42.1 · 18/12/2026

**Mở [HANDOFF](HANDOFF.md) nếu bạn chưa có lịch sử chat.** Đợt này chỉ thay tài liệu, giữ nguyên mã ứng dụng, phiên bản và tag. Nhánh main có thể đi trước bản người dùng đang chạy.

## Điểm xuất phát đã xác minh

- [GitHub Release v0.42.1](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v0.42.1) tại `d67f17a`. Đã kiểm tra Latest, SHA, kích thước và SHA-256 cả 34 tài sản, gồm 29 gói chênh lệch. Setup và Portable có chữ ký danh sách hash của updater. Setup chưa ký Authenticode.
- Đã chạy lại lệnh trong [RELEASE](RELEASE.md) bằng gói đúng tag, gồm smoke trên ZIP giải nén, kiểm tra ZIP nguồn bằng khóa công khai, `--verify-latest v0.42.1` và `--replay-update` offline/online từ 0.42.0. Bản vá 575.031 byte, 8 thay đổi, 525 tệp đích khớp. Bài giả lập khởi động lỗi khôi phục được 0.42.0. Không suy ra đã thử cài đủ cả 29 đường nâng cấp.
- Đã chạy `pwsh -File scripts/setup.ps1` và `pwsh -File scripts/check.ps1` trong clone sạch tại `83fc3b3`, cùng mã ứng dụng với v0.42.1. Scrcpy 5.1, build Release, 1.438 kiểm tra, smoke EXE, integration cửa sổ gốc và tích hợp đều đạt. Cần desktop tương tác và đưa đúng cửa sổ mô phỏng lên trước. Chưa đo trên Android thật trong đợt này.
- Đã bổ sung [quy tắc](../AGENTS.md), [bản đồ kỹ thuật](ENGINEERING.md), [cách kiểm tra](QUALITY.md), [quy trình phát hành](RELEASE.md) và mẫu bàn giao. Các mục dưới đây là nhật ký theo thời điểm. Lỗi runtime cũ và trạng thái “trước khi phát hành” bên dưới đã được xử lý cho v0.42.1.

## Việc tiếp theo đề xuất, chưa triển khai

1. Nếu ưu tiên FPS, lấy mốc chuẩn trên Android thật trước khi chỉnh policy. Thử W+D → giữ phải + trái → lia → thay D bằng A → nhả hai thứ tự. Đo [theo cùng điều kiện](QUALITY.md), ghi p10 FPS, p95/p99 Raw → ghi, nhiệt, khung bỏ và thay đổi ở 15/30/60 phút. Không tự bật đo hoặc báo cáo nền.
2. Khi có yêu cầu bản kế, kiểm tra Latest thực tế. Nếu vẫn là 0.42.1, thêm dòng `0.42.1` vào `scripts/delta-bases.txt` trong đợt phát hành đó. Danh sách hiện có 29/30. Giữ manifest trong 4096 byte và ghi rõ chiến lược hỗ trợ khi chạm giới hạn.
3. Không phát hành lại v0.42.1 để đưa tài liệu mới vào ZIP. Dùng nguồn main để tiếp quản. Tài liệu sẽ đi vào gói ứng dụng ở lần phát hành tiếp theo.

# Bàn giao v0.42.1

### Thanh công cụ trên cửa sổ chiếu

- Tám nút nằm ngang trên thanh tiêu đề của trình chiếu tích hợp. Chuyển sang F11 hoặc dùng cửa sổ cổ điển sẽ đưa các nút lên sát mép trên.
- Thu gọn thông tin theo chiều rộng cửa sổ. Nút ẩn thông số áp dụng cho cả FPS trên tiêu đề và thông báo đo trong vùng chiếu.
- Giữ nút mở lại thanh công cụ khi thu nhỏ cửa sổ, cải thiện việc nhận lại phím từ cửa sổ video sau khi chỉnh bộ phím.

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror, Tests (1.438 kiểm tra) và scripts/smoke.ps1 bằng EXE. Tệp hostfxr.dll tồn dư trong thư mục build làm EXE tìm sai runtime. Đã cách ly đầu ra cũ và bổ sung kiểm tra vào check.ps1. Khi kiểm thử tích hợp cần cửa sổ mô phỏng ở phía trước. Chạy scripts/package.ps1 và kiểm tra nâng cấp từ v0.42.0 trước khi phát hành. Chưa đo trên điện thoại thật.

## Trước v0.42.1 · Bản thử cục bộ

- Tám nút nằm ngang trong tiêu đề cửa sổ chiếu tích hợp. Khi F11 hoặc chiếu kiểu cổ điển, thanh nổi ở cạnh trên. Thông báo chuyển xuống góc dưới bên trái. Thu gọn thông số và tên ứng dụng theo chiều rộng.
- Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror, Tests (1.438 kiểm tra), smoke bằng DLL và bản publish Windows x64, kiểm tra điểm bấm tới chiều rộng 356. Bản chạy trực tiếp bằng EXE trong bin/release bị timeout, cần kiểm tra lại trước khi phát hành.
- scripts/integration.ps1 qua chế độ cổ điển. Chế độ tích hợp từng mất tiêu điểm khi chạy nền. Chạy lại -Cases 1 với cửa sổ mô phỏng ở phía trước đã qua chỉnh phím, đổi kích thước và F11 hai chiều. Chưa thử trên điện thoại thật.

# Bàn giao v0.42.0 · 18/12/2026

- Mở Hình và tiếng → FPS Competitive → Thử đường lia. Chọn ngang, dọc, chéo, vòng tròn hoặc đảo hướng. So sánh đường chuẩn 1× với đầu ra X/Y khi di chuyển chéo, giữ bắn và ngắm.
- Chọn chuột mô phỏng từ 125 đến 8.000 Hz. Xem biên độ, số lần đặt lại và giới hạn. Đây là mô phỏng cục bộ, chưa đo FPS hay độ trễ điện thoại.

Kiểm tra 25 tổ hợp quỹ đạo và tần số, giữ nguyên bản đồ, chạy package.ps1, smoke và Integration. Cần đo trên điện thoại thật.

- Đã chạy Tests --cfg trên bản sao CFG, kiểm tra giữ bắn và nhả nhóm điểm. Không chạy script nhập.
- package.ps1 đọc lại từng tệp trong ZIP trước khi tạo bản vá. Đã thử với hai ZIP v0.40.0 trước phát hành, chặn bản sai System.Private.Xml.dll và chấp nhận bản đóng gói lại. Smoke yêu cầu ảnh phòng thử.
- Tiếp theo đo trên cùng thiết bị, game, codec và kích thước ảnh trong 15/30/60 phút. So p10 FPS, khung bỏ và p95/p99 khi giữ đồng thời. Không suy ra độ trễ đầu cuối từ Raw → ghi.

## Lịch sử v0.41.1

- Loại ứng viên thiếu ổn định ở mốc chơi dài. Cùng trần FPS, chỉ ưu tiên ảnh nhỏ hơn khi hai lượt đều chứng minh phản hồi nhanh hơn.

Kiểm tra ngưỡng, thiếu dữ liệu và quá tải, chạy package.ps1, smoke và Integration. Chưa xác minh Android thật.

## Lịch sử v0.41.0

- Tái sử dụng vùng lia trong khi chơi và tính lại khi đổi tỉ lệ. Thêm đệm 4 ms cho video tích hợp. Chế độ ưu tiên độ trễ vẫn dùng 0 ms.

Kiểm tra xoay máy và bốn mức đệm, chạy package.ps1, smoke và Integration. Chưa xác minh Android thật.

## Lịch sử v0.40.1

- Chọn vị trí đặt lại theo hướng và tốc độ từng trục. Lượt vẩy nhanh có thêm quãng rê, chỉnh chậm giữ khoảng trống để đảo hướng. Vẫn bảo toàn phần lẻ pixel khi dùng Competitive hoặc Raw.

Tests mô phỏng 72.000 nhịp 120 Hz giữ bốn chạm trong 600 giây mô phỏng và kiểm tra trôi Y, số điểm nhấn nhả. Chạy package.ps1 kèm smoke và Integration. Chưa đo trên máy thật.

## Lịch sử v0.40.0

- FPS Competitive hỗ trợ hệ số X/Y riêng khi ngắm, bắn và vừa ngắm vừa bắn. Để trống hệ số Y để theo X như cấu hình cũ. Hệ số bắn khi ngắm nhân với ADS trên từng trục.

Kiểm thử bốn trạng thái với hai cách đảo nút, lưu và đọc lại cấu hình, chạy package.ps1 với smoke và Integration. Cần hiệu chuẩn theo game.

## Lịch sử v0.39.1

- Loại gói rê tồn từ lần khóa trước trên luồng giao diện. Tách lỗi bộ hẹn giờ của lần khóa cũ khỏi phiên mới.
- Giữ gói cập nhật cho các phiên bản cũ trong giới hạn tệp chữ ký hiện tại.

Tests kiểm tra 200.000 thao tác giả lập gồm nhấn lặp, đảo hướng và mất focus. Chạy package.ps1 kèm smoke và Integration trước khi phát hành. Cần xác nhận trên Android thật.

## Lịch sử v0.39.0

- Mở Hình và tiếng → FPS Competitive. Chọn chuột phải bắn và trái ngắm hoặc đảo vai trò. Chỉnh DPI, X/Y, ADS, hệ số khi bắn và nhịp gửi. Mặc định Auto ưu tiên trần 120 FPS nếu thiết bị cho phép. Mức cố định tắt tự điều chỉnh FPS.
- Dùng Hiệu chuẩn để đo X và Y, Thử mô phỏng kiểm tra bốn chạm, Lưu bản FPS để tạo hoặc dùng lại bản riêng. Kiểm tra vị trí bắn và ngắm trong Bộ phím. F1 khóa lia, Ctrl + Shift + H hiện thanh công cụ. Hoàn tác FPS để trở về lựa chọn ban đầu.
- Vùng lia tránh cả cần di chuyển, điểm ngắm và bắn trước khi nhấn và trong lúc giữ. Bản gốc và liên kết theo game được giữ lại.

Chạy Tests, bài thử CFG cục bộ, smoke và package.ps1. Ma trận tổ hợp có 6 polling × 5 nhịp gửi × 2 vai trò, cùng kiểm tra mất focus, đảo hướng và vùng lia. Cần thử 15–60 phút trên điện thoại thật, so p10, số lần đặt lại camera và độ trễ. Không thay thế phép đo game bằng mô phỏng.

Kết quả cục bộ trước phát hành

- `dotnet build BDuongStacks.slnx -c Release --warnaserror` không có cảnh báo hoặc lỗi. `dotnet run --project Tests -c Release --no-build` đạt 1.346 kiểm tra.
- `dotnet run --project Tests -c Release --no-build -- --cfg <tệp-cục-bộ>` đạt bài thử gialap.cfg 120 lượt lia và nhả hai nút, kiểm tra nhóm Mouse5, giữ 4 script bất hoạt. Xuất CFG cơ bản bỏ qua 7 mục. Dùng JSON để lưu đầy đủ.
- `pwsh -File scripts/smoke.ps1 -AppPath <exe>` thử DPI sai, giá trị Y dùng dấu phẩy, đảo chuột và bản nháp. Chạy `pwsh -File scripts/package.ps1` để thử lại giao diện, phiên chiếu mô phỏng, trình cài và bản vá. Tránh chạy hai phiên thử có yêu cầu focus cùng lúc.
- Chưa có thiết bị ADB sẵn sàng lúc kiểm tra. Với game thật, dùng cùng cảnh, mức nhạy trong game và DPI. Ghi model, tần số màn hình, thời lượng, codec, kích thước ảnh trước khi so p10, p95 và số lần đặt lại camera. Đo p95 đổi màu riêng ở vị trí tĩnh. Không giả định số đo gửi lệnh bằng độ trễ đầu cuối.

## Lịch sử v0.38.1

- Lịch sử game có mốc 15, 30 và 60 phút. Mỗi mốc lưu FPS của 120 mẫu gần nhất, nhiệt độ, tải PC, độ trễ hàng đợi và Raw → ghi khi đủ mẫu.
- Đếm số lần camera đặt lại. Chia đoạn khi mất báo cáo quá 5 giây. Giữ nguyên tùy chọn lịch sử, không tự gửi báo cáo.

Integration mô phỏng 3.600 mẫu và phiên gián đoạn, kiểm tra dữ liệu sau khi lưu đọc lại. Chạy package.ps1 kèm smoke và Tests. Cần phiên dài thật để đánh giá nhiệt và FPS.

## Lịch sử v0.38.0

- Gom các lượt lia cũ khi hàng đợi bận. Giữ thứ tự bấm, nhả, đổi hướng và các ngón độc lập.
- Auto xét thêm p95 chạm đến đổi màu khi có hai phiên đủ mẫu. Nếu mức ảnh lớn hơn phản hồi chậm, xét mức ổn định tiếp theo.

Tests kiểm tra ngưỡng sai lệch, hai nguồn chạm và chọn cấu hình đã đo. Chạy smoke và Integration trong package.ps1. Chưa có số đo độ trễ USB thực.

## Lịch sử v0.37.1

- Chế độ Competitive và Raw giữ phần lẻ của từng trục khi phải nhấc điểm camera. Giúp giảm sai lệch tích lũy khi rê dài qua vùng lia hẹp.

Tests kiểm tra hai hướng qua 1.200 bước mỗi hướng, cùng ma trận 125–8.000 Hz và nhịp gửi 60–240 Hz. Chạy package.ps1 với smoke và Integration. Cần thử chuột vật lý.

## Lịch sử v0.37.0

- Bật Bù X trong cửa sổ hiệu chuẩn để cân bằng quãng rê theo pixel trên ảnh rộng hoặc dọc. Tùy chọn mặc định tắt, lưu theo bộ phím và cấu hình A/B.
- Mở Đo riêng Y, đo quãng rê giữa hai mốc dọc cố định, nhập mục tiêu rồi tính Y. Đo lại trong game khi đổi tỷ lệ.

Kiểm tra đường chéo trên 5 tỷ lệ, hệ số Y, cấu hình cũ và smoke giao diện trong package.ps1. Chưa kiểm chứng góc trong game thật.

## Lịch sử v0.36.1

- Chế độ Tối ưu FPS mới chỉ nhận chuyển động từ chuột rê đầu tiên trong mỗi lần khóa. Mở khóa rồi khóa lại để chọn chuột khác. Có thể tắt trong Bộ phím. Nút bấm vẫn theo cửa sổ đang có focus.

Kiểm tra gói tuyệt đối, nguồn thứ hai và đổi nguồn, chạy package.ps1 kèm Tests, smoke và Integration. Cần kiểm tra nhiều chuột vật lý.

## Lịch sử v0.36.0

- Vào Hình và tiếng → Tối ưu FPS + hai nút chuột. Mặc định giữ chuột phải để bắn, trái để ngắm, rê để lia và dùng WASD. Nếu đã đảo vai trò thì giữ lựa chọn đó. Kiểm tra vị trí trong Bộ phím trước khi chơi.
- Giảm chuyển động kính, ẩn công cụ và nhãn khi vào phiên. F3 để hiện. Hoàn tác FPS khôi phục bộ phím và tùy chọn đã đổi, giữ bản FPS riêng và liên kết game cũ.

Chạy dotnet build, Tests, scripts/smoke.ps1 và scripts/package.ps1 với kiểm thử tích hợp, hoàn tác và cập nhật. Tiếp theo cần đối chiếu 15–30 phút trên Android thật, ghi rõ model, codec, kích thước ảnh và điều kiện đo.

Kết quả trước đóng gói v0.36.0 trên Windows x64

- dotnet build BDuongStacks.slnx -c Release --warnaserror và dotnet run --project Tests -c Release --no-build đạt 1.242 kiểm tra. scripts/smoke.ps1 đã chạy thành công, gồm bật và hoàn tác cấu hình FPS.
- dotnet run --project Tests -c Release --no-build -- --cfg <đường-dẫn-cục-bộ> xác minh bản sao gialap.cfg có 35 mục, 25 nút hoạt động. Giữ WASD, bắn, ngắm và lia 120 lượt, sau đó nhả và khôi phục thành công. Bốn script giữ nguyên ở trạng thái không thực thi. Xuất CFG cơ bản bỏ qua 7 mục. Không đưa tệp riêng vào Git.
- Bộ kiểm thử tích hợp đọc nhật ký đồng thời với tiến trình ghi để tránh xung đột chia sẻ tệp. Chạy lại toàn bộ trước khi đẩy. ADB chưa có thiết bị, chưa đo FPS hoặc độ trễ game.

## Lịch sử v0.35.1

- Lịch sử hiển thị trạng thái chuyển động kính, mốc 15 và 30 phút, p50 và p95 chạm đến đổi màu khi đủ 30 mẫu. Có nút sao chép so sánh.
- Đối chiếu Raw → ghi ở các nhịp gửi chuột, kèm p95 khi chạy, bắn và lia.

Chạy Tests, smoke và package.ps1. So sánh hai cảnh tương đương qua USB, không bật tự động gửi báo cáo.

## Lịch sử v0.35.0

- Khi hạ độ phân giải tự động, giữ bộ giải mã và giới hạn bitrate theo phiên hiện tại.
- Chỉ thử tăng FPS sau 90 mẫu ổn định trải dài ít nhất 89 giây, khi máy tính còn dư tải. Chế độ Smart FPS và độ trễ thấp giới hạn mức tăng bitrate theo tỉ lệ tăng FPS.

Chạy Tests, smoke và package.ps1. Cần kiểm tra tải CPU/GPU và nhiệt độ trên máy thật trong phiên dài.

## Lịch sử v0.34.1

- Chỉnh hệ số bắn thường và bắn khi ngắm trong bộ phím. Hệ số khi ngắm nhân với độ nhạy ADS. Các giá trị mới mặc định bằng 1.
- Hiệu chuẩn bằng lượt 180° hoặc 360°, nhập mục tiêu theo cm cho 360°.

Kiểm tra bốn trạng thái chuột với hai cách gán trong Tests, chạy package.ps1 kèm smoke và Integration. Cần đo lại góc trong từng game.

## Lịch sử v0.34.0

- Giảm phép tính khi chuột gửi nhiều mẫu cùng hướng. Tách thống kê nhả chuột trái và phải trong phiên.

Chạy scripts/package.ps1 với kiểm thử Core, smoke và phiên mô phỏng trước khi phát hành. Cần đối chiếu chuột polling cao trên máy thật.

## Lịch sử v0.33.1

- Trong Điều khiển FPS chọn Phải bắn hoặc Trái bắn. Kéo nhãn còn lại tới nút ngắm. Giữ một trong hai nút để tiếp tục lia. Cần hai điểm giữ đơn ở lớp chính.

Kiểm tra hai thứ tự nhấn, nhả, đổi hướng và mất focus trong scripts/package.ps1. Chưa có số đo thực tế.

## Lịch sử v0.33.0

- Bật lịch sử theo game, chơi 10–15 phút qua USB trong cùng cảnh rồi xem Theo dõi. So sánh 120 mẫu đầu và cuối về FPS, p10, tỷ lệ bỏ khung và nhiệt độ.
- Xem độ trễ khi chạy, bắn và lia từ lúc PC nhận chuyển động đến khi ghi socket. Auto kiểm tra p95 và p99 giao tranh trước khi chọn cấu hình đã học nếu có đủ dữ liệu.

Kiểm tra qua scripts/package.ps1 và kiểm thử 600 mẫu mô phỏng. Cần kiểm tra phiên chơi dài thực tế trên điện thoại đã cấp quyền.

## Lịch sử v0.32.0

- Mở biểu tượng bàn phím trên thanh công cụ để đặt cần, nút bắn và vùng lia. Chỉnh độ nhạy X/Y rồi dùng Thử 4 hướng để xem số lần đặt lại lia mô phỏng. Chọn Tất cả công cụ để xem đủ 16 mục.

Kiểm tra bằng scripts/package.ps1. GlassSmoke chuyển giữa 6 và 16 công cụ. Cần kiểm tra cảm giác lia trong game thật.

## Lịch sử v0.31.2

- Ctrl + Shift + G hiển thị số lần đặt lại lia, thời điểm đầu tiên và số nhịp gặp hàng đợi dồn. Khi ngắt chuỗi, xem lý do và bước bị ngắt.

Kiểm tra bằng scripts/package.ps1 với bài thử đảo hướng, nhả sớm và đặt lại camera. Tiếp theo đối chiếu trên USB.

## Lịch sử v0.31.1

- Nhãn phím hiển thị đúng tọa độ ở cả bộ chỉnh và cửa sổ chơi. Khi chỉnh, rê chuột xem X/Y và bấm × để xóa riêng một điểm.
- Bấm biểu tượng biểu đồ gạch chéo để ẩn hoặc hiện thông số đo. Bấm mũi tên để thu thanh công cụ và bấm lại để mở. F3 vẫn điều khiển chế độ ẩn chung.

Kiểm tra bằng scripts/package.ps1 trong thư mục phát hành riêng. Integration thử cả thao tác thu, mở thanh và ẩn, hiện thông số. Tiếp theo kiểm tra hiển thị trên điện thoại thật.

## Lịch sử v0.31.0

- Khi bật đo chuyên sâu và để kích thước Auto, ứng dụng thử thêm một chiều ảnh nhỏ hơn tại trần FPS đã chọn. Theo dõi p10, khung bỏ và nhiệt độ của từng lượt. Giữ cùng cảnh chuyển động khi đo.

Build Release đạt và 1188 kiểm tra đạt. Đo USB chuyên sâu cần điện thoại thật đã cấp quyền. Tiếp theo đối chiếu p95/p99 giao tranh ở cùng cảnh khi bật và tắt gom bước lia.

## Lịch sử v0.30.0

- Trong phần chỉnh bộ phím FPS, bật Gom bước lia khi kênh chạm đang bận để thử. Mặc định tắt cho tới khi có số đo trên thiết bị.

Đã so sánh tọa độ kết thúc và quyền sở hữu điểm chạm ở hai hướng. Cần so p95 và p99 USB trong game trước khi đổi mặc định.

## Lịch sử v0.29.1

- Bài tập hiển thị bước bị ngắt. Sau khi đổi hướng và lia, có thể nhả phím ngang rồi nhả bắn trong khi giữ tiến.

Kiểm tra bằng scripts/package.ps1 và các bài thử nâng cấp trước khi phát hành. Chưa đo trên điện thoại thật.

## Lịch sử v0.29.0

- Nâng trực tiếp từ v0.27.1, v0.28.0 hoặc v0.28.1 bằng nút cập nhật. Máy dùng v0.27.0 trở xuống cần chạy bộ cài mới hoặc chuyển sang ZIP mới một lần.
- Vào **Hướng dẫn → Cập nhật phần mềm** để chọn tự tải, chỉ thông báo hoặc kiểm tra thủ công. Mặc định kiểm tra sau khoảng 20 giây và mỗi 6 giờ khi rảnh. Chỉ tải trước gói thay đổi khớp phiên bản. Tác vụ nền dừng khi bắt đầu chiếu hoặc đo.
- Chấm vàng báo có bản mới. Chấm xanh báo đã tải và xác minh. Bấm biểu tượng cập nhật để đọc nội dung rồi chọn **Cập nhật và mở lại** hoặc **Để sau**. Có thể dùng gói đã chuẩn bị trong phiên hiện tại khi mất mạng.
- Cập nhật cả số phiên bản hiển thị trong danh sách ứng dụng Windows nếu đang dùng đúng bản cài.

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror, Tests (1171 kiểm tra) và scripts/smoke.ps1. Đã nâng bản cài thật từ v0.27.1 qua v0.28.0 lên v0.28.1 bằng nút cập nhật, đối chiếu đủ 498 tệp ở v0.28.1, giữ nguyên 4 bộ phím và liên kết game. Không bảo đảm khôi phục khi mất điện hoặc ổ đĩa gặp sự cố. Tiếp theo kiểm tra gói phát hành bằng scripts/package.ps1, thử từng đường nâng cấp với gói ký trước và sau khi phát hành, đối chiếu bản cài và trạng thái tự kiểm tra trên máy.

## Lịch sử v0.28.1

- Kiểm tra mã băm khi khôi phục và thử lại nếu Windows tạm giữ tệp. Nếu một bản sao hỏng, tiếp tục phục hồi các tệp khác và giữ thư mục sao lưu.
- Từ bản này, khi nâng cấp lần tiếp theo, trình cập nhật chờ cả lần mở thử và xác nhận cửa sổ chính đã sẵn sàng trước khi hoàn tất.
- Hỗ trợ gói trực tiếp từ v0.27.1 và v0.28.0. Dừng chiếu và đo trước khi áp dụng.

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và Tests, 1168 kiểm tra. Đã thử lỗi mở bản mới, tệp khóa tạm thời trong lúc hoàn tác, bản sao hỏng và bảo toàn các bản sao khác. Không bảo đảm tự khôi phục sau mất điện hoặc lỗi ổ đĩa. Tiếp theo kiểm tra định kỳ, thông báo và tải trước khi rảnh.

## Lịch sử v0.28.0

- Từ v0.27.1, bấm biểu tượng cập nhật để nhận gói chênh lệch. Ứng dụng tiếp tục tải khi mạng gián đoạn và tái sử dụng tệp đã xác minh.
- Mỗi phiên bản gốc được hỗ trợ có ZIP riêng. Tệp không thay đổi được giữ nguyên, bao gồm các thư viện Android. Chỉ xóa tệp ngừng phân phối nếu nó vẫn khớp bản cũ.
- Nếu dữ liệu cài đặt hỏng, trình cập nhật của v0.28.0 hỏi trước khi tải thêm ZIP đầy đủ. Bộ cài và bản ZIP đầy đủ vẫn dành cho cài mới.

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và Tests với 1165 kiểm tra. Bao gồm mô phỏng đứt mạng, tải tiếp và dùng lại gói đã có. Thử từng gói đã ký trước khi phát hành bằng --replay-update theo docs/RELEASE.md. Tiếp theo tăng khả năng phục hồi khi quá trình ghi bị ngắt.

## Lịch sử v0.27.1

- Nâng cấp một lần từ v0.27.0 trở xuống bằng Setup hoặc ZIP. Từ bản này, bấm biểu tượng cập nhật để nhận phiên bản tiếp theo mà không cần mở trình cài đặt.
- Ứng dụng xác minh gói đã ký, lưu bộ phím và tự mở lại. Hỗ trợ cả thư mục ZIP có quyền ghi. Không ghi đè tệp giống hệt.
- Khi còn thiếu dữ liệu hoặc tệp đang bị khóa, trình cập nhật dừng trước khi thay tệp. Hãy đóng các cửa sổ BDuongStacks khác rồi thử lại.

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror, Tests (1161 kiểm tra) và --update-probe. Có bài thử khóa DLL, gói bị sửa, từ chối đường dẫn lạ, hỏng tệp nền và khôi phục sau khi thử mở thất bại. Bản này phát hành danh mục tệp đầu tiên. Tiếp theo tạo gói chênh lệch cho từng phiên bản gốc.

## Lịch sử v0.27.0

- Vào **Hình và tiếng → Tối ưu FPS + chuột phải** để tạo hoặc chọn lại bản FPS riêng. Bật lịch sử theo game, điều khiển đa chạm, tự khóa chuột khi giữ bắn, ưu tiên hướng mới, nhịp chuột Auto và đệm video 0 ms. Trần FPS, kích thước và bitrate chuyển về Auto.
- Bộ gốc và liên kết game được giữ nguyên. Với CFG có điểm bắn Pan, bản sao giữ điểm chạm phải cũ khác vị trí ở trạng thái tắt. Cuộn qua điểm đang chọn không còn tự đổi phím. Chọn **Gán lại** để dùng con lăn.
- Trong khu luyện tập của game, bấm phải biểu tượng nhịp hoặc **Ctrl + Shift + G**. Giữ W + D, giữ chuột phải, lia, đổi D sang A rồi tiếp tục lia, nhả chuột phải trước khi nhả phím hướng. Bài tập chỉ quan sát thao tác của bạn trên PC. Bấm trái biểu tượng nhịp hoặc **Ctrl + Shift + P** để xem điểm chạm và độ trễ.
- Xem thêm **docs/FPS.md**. Tự đo USB cần một điện thoại thật đã cho phép ADB và một cảnh có chuyển động. FPS chiếu và thời gian ghi socket khác với FPS game và độ trễ từ bấm đến hình.

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror, Tests (1138 kiểm tra), Tests --cfg với tệp cá nhân, scripts/smoke.ps1 và scripts/integration.ps1 -Cases 1. Đã kiểm tra lại sáu bước, Shift có gán chức năng, F11, chuyển cửa sổ, mất capture, nhả điểm và đường lui khi tích hợp thất bại. Đã thử bộ đang chọn trên bản sao trong bộ nhớ qua 72 tổ hợp, sáu tỷ lệ khung hình, ba nhịp 60/90/120 và bốn thứ tự nhấn nhả chuột trái, phải. 8640 lần lia mô phỏng, không vượt vùng, không kẹt chạm. Tests/CombatMatrix.cs lặp lại kịch bản với bố cục tổng hợp trong mỗi lần chạy Tests. Chưa đo trên Android thật. Quy trình phát hành chạy lại cả hai chế độ và thử nâng cấp bộ cài. Khi kiểm thử giao diện, để cửa sổ video thử có tiêu điểm và không che video. Bước tiếp theo là đối chiếu số đo khi một điện thoại USB thật đã cho phép gỡ lỗi được kết nối, sau đó kiểm tra thủ công phản hồi trong khu luyện tập.

## Lịch sử v0.26.1

- Bấm biểu tượng nhịp trên thanh công cụ hoặc Ctrl + Shift + P để xem vòng CẦN, BẮN, LIA. Hai phím cùng giữ một điểm bắn chỉ hiện một vòng. Tắt bằng chính nút đó.
- Xem FPS chiếu, trần, p10 theo giây, tỷ lệ bỏ khung và nhiệt độ khi có dữ liệu. Có dòng riêng cho lúc vừa chạy vừa bắn vừa lia.
- p95/p99 đo từ lúc PC nhận thao tác đến khi ghi socket xong. Khứ hồi ADB là phép đo riêng. Dấu – là thiếu mẫu. Chỉ báo không nhận chuột và mặc định tắt.

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror, Tests và Tests --cfg với tệp người dùng. Đạt 1054 kiểm tra, 60 lượt lia trên bản sao và ba điểm cho Mouse5. Chưa đo mức tiêu thụ HUD trên Android thật. Tiếp theo thêm bài tập chủ động cho người chơi và nút cấu hình FPS.

## Lịch sử v0.26.0

- Auto FPS với chế độ game và kích thước tự động ưu tiên hạ cạnh dài 1600 → 1280 → 960 trước khi giảm trần 120 hoặc 90 FPS trên màn hình đủ lớn. Chỉ áp dụng khi có dấu hiệu quá tải kéo dài.
- Chờ 3 giây sau khi nhả điều khiển trước khi cân nhắc mở lại video. Nhiệt độ cao vẫn được ưu tiên xử lý.
- Khi đo USB chuyên sâu cho cùng game, Auto FPS chỉ tự giảm chuyển động cho phiên chơi nếu ba lượt so sánh đều cho thấy thiệt hại ở cả hai cặp và p10. Giữ nguyên tùy chọn giao diện đã lưu.

Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và dotnet run --project Tests -c Release --no-build, đạt 1038 kiểm tra. Chưa có phép đo Android thật. Tiếp theo hiển thị các điểm chạm và độ trễ ngay trong lúc chơi.

## Lịch sử v0.25.1

- Trong **Theo dõi** và CSV, xem riêng độ trễ cần, bắn chuột phải, nhả nút, và ba nhóm khi vừa chạy vừa bắn vừa lia. Các nhóm chỉ nhận mẫu khi có gói thật đi tới bộ ghi. Mốc cuối là lúc ghi socket xong trên PC.
- Lệnh nhả kết thúc lượt ghi như lệnh nhấn, kể cả khi cần vẫn di chuyển. Giữ thứ tự lia trước bắn. Giảm việc tính lại hồ sơ khi khóa tạm liên tiếp.

Đã build Release --warnaserror và chạy Tests, đạt 1028 kiểm tra. Bổ sung yêu cầu nhận đủ mẫu từng nhóm trong Integration. Bản 0.25.0 có lượt thử macro dừng ở trình chiếu tích hợp trong lúc một bài thử giao diện khác chạy. Chạy lại trọn bộ, không nới điều kiện nhận input. Cần thử USB thật ở 120, 144 và 240 Hz với cùng DPI.

## Lịch sử v0.25.0

- Bật **Khóa chuột khi giữ bắn** ở chi tiết Nút bắn chuột phải hoặc Ngắm & lia. Khi chiếu, giữ chuột phải để nhận Raw Input như F1, thả để trả con trỏ khi vẫn có focus. Nhấn F1 trong lúc giữ để tiếp tục lia. Ctrl kết thúc khóa tạm.
- **Thiết lập WASD + bắn + lia** chọn Competitive, nhịp Auto trên luồng riêng, ưu tiên hướng mới, đổi hướng tức thì. Giữ nguyên DPI, độ nhạy và vị trí nút. Hoàn tác bằng Ctrl + Z. Cấu hình cũ mặc định tắt khóa tạm.

Đã build Release --warnaserror và chạy Tests, đạt 1026 kiểm tra. Đã thêm tình huống khóa tạm, thả lần lượt, F1, Ctrl và mất capture vào Integration. Cần đo trên chuột và điện thoại thật ở cùng DPI, so sánh với khóa F1.

## Lịch sử v0.24.2

- Khi chuột phải và một phím khác cùng giữ đúng tọa độ bắn, chỉ tạo một tiếp điểm. Thả phím cuối cùng mới nhấc ngón. Điểm thứ hai trong nhóm chuột trái vẫn hoạt động riêng.
- Trình sửa thông báo vị trí dùng chung. Các cử chỉ có hẹn giờ, các điểm gần nhau và các phím không có nút bắn giữ cách xử lý cũ.

Đã chạy dotnet run --project Tests -c Release và --cfg. Đạt 1023 kiểm tra, gồm cả hai thứ tự nhấn, nhả, đủ 10 ngón và mất focus. Chưa thử trong game thật. Bước tiếp theo là thử giữ W+D, hai nút chuột và lia khi thả lần lượt từng nút.

## Lịch sử v0.24.1

- Đã tách khung vuốt khỏi D-pad và điểm bắn ngay cả khi nhả rồi chạm lại. Thẻ Nút bắn trong hai trình sửa dùng điểm giữ chuột phải và tìm vị trí bắn từ Pan nếu có. Di chuột tự do khi đang giữ dùng chênh lệch vị trí đã bắt. F1 tiếp tục nhận Raw Input. Cấu hình JSON cũ không tự đổi chức năng chuột phải.
- Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror, dotnet run --project Tests -c Release, thử --cfg trên bản sao và chạy smoke.ps1. Đạt 983 kiểm tra sau khi tối ưu nhấc ngón sát biên, gồm cần hai bên và bốn tỉ lệ khung hình. Thử cấu hình có 35 mục với 60 lượt lia trong khi đi chéo và giữ bắn. Không thực thi script nhập.
- scripts/integration.ps1 đã qua cả hai chế độ với luồng hình thử, gồm WASD, giữ RMB, lia tự do, F1, F4, mất bắt chuột, xoay và nối lại. Các lượt đầu dừng khi cửa sổ thử chưa có focus. Đã tăng thời gian chờ trong bộ kiểm thử, giữ điều kiện kiểm tra foreground của ứng dụng.
- Chưa tái hiện trên Android thật. Cần thử trong game có cần nổi và hỗ trợ ít nhất ba điểm, đối chiếu đúng vị trí bắn, đảo hướng nhanh, nhả từng nút, Alt + Tab và rút cáp. Nếu vẫn xảy ra, kiểm tra vùng nhận thao tác của game, các lớp phím và số ngón thiết bị nhận được. CFG xuất cơ bản bỏ qua Fire. Dùng JSON để giữ đủ.

## Lịch sử v0.24.0

- PlaybackTrial xét hồ sơ game USB Auto tối đa 30 ngày, cùng trần, bitrate và cỡ ảnh, có điều kiện nhiệt và khứ hồi. Tách thử codec H.264 hoặc H.265 khỏi đổi bộ giải mã. Giữ cấu hình gốc sau hai phiên độc lập kém ổn định. Cho phép khôi phục trong phiên khi mở lỗi hoặc khi áp lực kéo dài. Học chuột vẫn đi qua MousePolicy và RateWatch.
- Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và dotnet run --project Tests -c Release --no-build, đạt 926 kiểm tra. Smoke WPF đã kiểm tra bật tắt Auto FPS. Ba bản 0.21.3–0.22.1 đã xác minh chữ ký và SHA-256 qua --verify-latest. Các lượt package.ps1 cho 0.23.0 và 0.23.1 đã qua cả hai chế độ, kiểm tra bộ cài và ZIP. Hai lượt trước của 0.23.1 dừng vì cửa sổ thử không lấy được focus, đã chạy lại đầy đủ và giữ nguyên điều kiện kiểm tra.
- Chưa đo trên thiết bị thật. Dùng một điện thoại USB đã cấp quyền. Xem docs/FPS.md. So sánh bật tắt Auto FPS, thử thiết lập đặt tay, đổi game, ghi hình, chuyển cửa sổ và rút cáp. Kiểm tra báo cáo theo RunId, tránh suy luận FPS game từ số liệu chiếu.

## Lịch sử v0.23.1

- LatencyAdvice đánh giá từng tín hiệu độc lập, bỏ qua khứ hồi cũ hơn 60 giây, cần 100 mẫu cho chẩn đoán thời gian ghi và nhịp chuột. VisualResponse ghi khoảng quan sát, loại phản hồi có khoảng lấy mẫu hoặc xác nhận quá 34 ms. Xóa mẫu khi phát hiện đổi game, màn hình hoặc kích thước. Không lưu điểm ảnh.
- Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và dotnet run --project Tests -c Release --no-build, đạt 905 kiểm tra. Đã chạy thêm smoke.ps1. Phép đo một điểm có thể bị nhiễu khi game tự đổi màu. Chưa có kết quả từ nút vật lý.
- Chưa đo trên thiết bị thật. Đo cùng một nút tĩnh 30 lượt mỗi cấu hình, xuất CSV và so p95 cùng khoảng lấy mẫu. Thử đổi game và đổi chiều ảnh. So với camera ≥240 FPS khi có thiết bị.

## Lịch sử v0.23.0

- VideoPolicy bổ sung bốn chế độ FPS và giữ thứ tự enum cũ. MonitorPolicy dùng tối thiểu 20 mẫu chuyển động, p10 thấp, ít nhất sáu lần tải cao trùng bỏ khung và kiểm tra lại mẫu hiện tại. Xóa cửa sổ khi đổi cỡ, đo hoặc ngắt mẫu. So sánh codec xét thời lượng và số mẫu.
- Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và dotnet run --project Tests -c Release --no-build, đạt 896 kiểm tra. Đã thử tải PC cao ngắt quãng, cảnh tĩnh, giới hạn nhiệt và thiết lập thủ công. Không suy ra độ trễ giải mã từ lượng khung bỏ.
- Chưa đo trên thiết bị thật. So sánh các cấu hình FPS ở cùng cảnh trên USB. Theo dõi p10, chuỗi bỏ, CPU, GPU và nhiệt độ. Thử giữ F1 suốt đợt giảm tốc, kiểm tra Auto không khởi động lại giữa lúc đang chơi khi chưa có cảnh báo nhiệt.

## Lịch sử v0.22.1

- TouchEngine dùng thời gian đơn điệu cho ADS và nhịp cử chỉ cho cần di chuyển. Khi nhấn hướng khác giữa đường, lấy vị trí hiện hành và giữ ID của cần. F1 hoàn tất chuyển hướng đang giữ. Mất focus hủy tất cả. MousePreset lưu AdsMs cùng thông số DPI, X/Y, hệ số chuột phải và lớp.
- Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và dotnet run --project Tests -c Release --no-build, đạt 872 kiểm tra. Đã thử đồng hồ giả lập, đổi hướng giữa chừng, nhả, F1 và hoán đổi A/B qua JSON.
- Chưa đo trên thiết bị thật. So sánh 0 và 80 ms ADS trên cùng cm/360°, nhả trước khi hoàn tất. Thử W+D rồi A với ưu tiên hướng vừa nhấn và các mức đổi hướng 0, 20, 40 ms. Kiểm tra tâm ngắm và nhả khi Alt + Tab.

## Lịch sử v0.22.0

- RawMousePump dùng cửa sổ chỉ nhận thông điệp khi bật Worker. Đăng ký chuột foreground, đọc gói WM_INPUT hiện tại trước khi rút tối đa 64 gói chờ bằng GetRawInputBuffer. Kiểm tra chủ phiên, khóa F1 và foreground trong InputGate. Các nút vẫn đi qua WPF. LookFrames chia tối đa 32 bước cho bốn đoạn. TouchLink giữ FIFO và dừng gom sau biên chạm.
- Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và dotnet run --project Tests -c Release --no-build, đạt 859 kiểm tra. Kiểm tra dữ liệu mô phỏng 125–8000 Hz, năm mức nhịp xử lý và lọc gói sai. Chưa xác nhận độ trễ chuột vật lý.
- Chưa đo trên thiết bị thật. Thử bật và tắt nhịp độc lập ở cùng DPI, thử lia hình chữ nhật, bắn khi đổi hướng, Alt + Tab, giữ Ctrl và khóa lại. Ghi p95, p99 và số gói nhận trên chuột thật.

## Lịch sử v0.21.3

- Surface kiểm tra InputActive trước khi nhận thao tác. CommitKey kiểm tra lại trong InputGate và hủy cả nhóm nếu mất focus, tránh gọi Key(false) để kích hoạt TapMode.Release. TouchEngine nhả trực tiếp trên Dictionary.
- Đã chạy dotnet build BDuongStacks.slnx -c Release --warnaserror và dotnet run --project Tests -c Release --no-build, đạt 793 kiểm tra. Đã chạy 32 vòng với 10 tiếp điểm. Chưa xác định nguồn cặp chạm từng xuất hiện sau gõ chữ ở 0.21.2.
- Chưa đo trên thiết bị thật. Thử WASD chéo, 5 nút chuột và nhóm 3 điểm, giữ phím chạm khi nhả rồi chuyển F4 hoặc Alt + Tab. Xác nhận không phát sinh chạm mới sau khi quay lại.

## Lịch sử v0.21.2

- Đã chạy build Release --warnaserror, 792 kiểm tra, --cfg, smoke WPF và scripts/integration.ps1 -Cases 0. Đã đọc SetupAPI trên Windows và xác nhận ADB đi kèm chạy được, hiện không có điện thoại. Đã thử bảng chẩn đoán 938 × 620, chọn hãng, báo cáo loại bỏ định danh, quét USB, chờ cấp quyền, hai thiết bị, nối lại đúng một máy ngoại tuyến, lỗi ADB và lỗi shell khi danh sách không đổi. Đã giới hạn đọc trạng thái ở tiến trình mô phỏng liên quan để tránh tranh chấp tệp trong bài thử phản hồi chậm.
- Đã chạy riêng scripts/integration.ps1 -Cases 1. Khi quay về cửa sổ gốc, bài thử chờ focus thực sự trước khi đọc ảnh mẫu. Một lượt có thêm một cặp chạm sau gõ chữ, chưa xác định nguồn và không lặp lại trong hai lượt sau. Không đổi điều kiện kiểm tra gói hay focus của ứng dụng.
- Các tình huống kết nối sử dụng dữ liệu mô phỏng. Chưa kiểm tra trên máy bạn của chủ dự án. Bước tiếp theo là thử MTP, giao diện ADB thiếu driver, cấp quyền và rút cắm trên nhiều hãng thật. Tài liệu tại docs/USB.md.

## Lịch sử v0.21.1

- Đã tách engine, thêm kiểm tra trước khi ghi, bỏ qua tệp giống nhau, thay từng tệp bằng đổi tên và phục hồi nếu Setup gặp lỗi. Build Release --warnaserror, 739 kiểm tra và smoke WPF đạt. scripts/test-installer.ps1 đã chạy trên bộ nhỏ và bản publish tự chứa 416 tệp. Đã tái hiện chính xác DeleteFile code 5 với DLL USB x86 được nạp. Nâng cấp vẫn thành công, tiến trình giữ DLL vẫn chạy. Cài lại giữ 416 tệp, sửa một tệp hỏng giữ 415. Ép lỗi sau ghi khôi phục hai tệp gốc, xóa phần vừa thêm. Đã thử gỡ cài đặt riêng, giữ dữ liệu ngoài danh sách. scripts/package.ps1 lặp lại bài kiểm tra trên payload phát hành.
- Chưa thử trên máy ACER trong ảnh. Chưa kiểm chứng khi mất điện hoặc bị ngắt cưỡng bức. Nếu vẫn lỗi, đối chiếu đúng phiên bản Setup, đường dẫn tệp bị chặn và quyền ghi. Bước sau là theo dõi nâng cấp qua nhiều phiên bản engine và đánh giá dọn tệp cũ sau khi chủ sở hữu đã nhả khóa.

## Lịch sử v0.21.0

- Đã xác minh chữ ký và SHA-256 của cả Setup và ZIP tải lại từ v0.19.2, v0.20.0 và v0.20.1. Với v0.21.0 đã chạy dotnet format whitespace, dotnet build -c Release --warnaserror, Tests 739 kiểm tra, --cfg và smoke WPF. Mouse5 nhả đủ ba điểm trên bản sao. Các script nhập vào giữ trạng thái không chạy. Hai kiểm tra bổ sung chặn hạ chất lượng từ các mẫu cách nhau trên 5 giây.
- Chưa có kết quả Android thật. Tự đo USB, so hiệu ứng và đo chuyên sâu đã bật trên máy phát triển. Bước tiếp theo là giữ cùng cảnh chuyển động khi cắm máy, đối chiếu trần, codec, p10, mất khung, nhiệt, kết quả CPU/GPU và thử F1 ở từng nhịp chuột. Xem docs/DEVICE-TEST.md. Không dùng số liệu từ fixture làm kết quả thiết bị.

## Lịch sử v0.20.1

- Đã xác minh chữ ký tải xuống v0.20.0. v0.20.1 đã chạy format, build Debug và Release --warnaserror, Tests 713 kiểm tra, --cfg, smoke WPF, integration -Cases 1. Tình huống giả lập xác nhận không đổi nhịp khi giữ F1, lùi từ đề xuất 144 về 120 ở lần khóa kế. Package kiểm tra hai chế độ.
- Chưa có phiên USB thật. Tiếp theo bổ sung kiểm tra tải, độ đều video và lựa chọn giải mã.

## Lịch sử v0.20.0

- v0.19.2 đã xác minh ZIP và bộ cài qua --verify-latest. v0.20.0 đã chạy format, build Debug và Release --warnaserror, 701 kiểm tra, --cfg, integration -Cases 1. Đã kiểm tra tạo chạm khi dispatcher bị chặn, bấm bắn sau cú lia, F1, mất focus. Bài thử dùng cầu nối riêng và luồng video tổng hợp.
- Chưa có Android thật. Nhận sự kiện mới từ Windows vẫn phụ thuộc vòng lặp thông điệp cửa sổ. Tiếp theo đối chiếu các phiên cùng cấu hình và tự lùi khi hiệu năng giảm.

## Lịch sử v0.19.2

- Đã chạy format, build Release --warnaserror, Tests 686 kiểm tra và --cfg. Thử phân vị với 100.001 mẫu tổng hợp, tách loại phím, lọc chuyển động cũ và xuất CSV. Quy trình package kiểm tra lại hai chế độ chiếu, socket và giao diện.
- Chưa có số liệu USB thật. Tiếp theo tách nhịp tạo chạm ra khỏi dispatcher và so sánh hai đường xử lý.

## Lịch sử v0.19.1

- V0.18.1 và v0.19.0 đã phát hành và chạy --verify-latest cho ZIP và Setup. v0.19.1 đã chạy dotnet format whitespace, build Release --warnaserror, Tests 682 kiểm tra, --cfg, smoke WPF và scripts/integration.ps1 -Cases 1. Xác nhận 100 gói khi mở F1 ngay, hủy khi mất focus và nhả đủ điểm. Đã sửa tràn biểu đồ và kiểm tra lại ở 960 × 678, 850 × 555. Mọi mẫu biểu đồ trong smoke là dữ liệu thử. Package kiểm tra lại hai chế độ chiếu trước phát hành.
- Chưa có điện thoại thật. Tự đo USB, so sánh hiệu ứng và đo chuyên sâu đã bật trên máy phát triển. Bước tiếp theo là đối chiếu FPS hiển thị, bỏ khung, khứ hồi, p95/p99 Raw Input và phản hồi thật trên từng máy. Cần thao tác F1 trực tiếp để đo chuột.

## Lịch sử v0.19.0

- Đã xác minh hai tệp tải v0.18.1 qua --verify-latest. v0.19.0 đã chạy format, build Release --warnaserror, smoke WPF, Tests 670 kiểm tra và --cfg. Đã đối chiếu hai đường xử lý với 8.000 mẫu mỗi tốc độ mô phỏng từ 125 tới 8.000 gói/s. Bài tích hợp package kiểm tra nhả khi mất focus, lịch sử và hai chế độ chiếu.
- Chưa có điện thoại thật. Chưa xác nhận lợi ích của luồng phụ, ngưỡng Auto hay 240 Hz trên phần cứng. Tiếp theo bổ sung hiệu chỉnh có hoàn tác.

## Lịch sử v0.18.1

- Đã chạy dotnet format whitespace, build Release --warnaserror, Tests 646 kiểm tra và --cfg trên bản sao. Đã kiểm tra tổng quãng lia chéo, đảo hướng, giới hạn cực trị và CSV. Quy trình package chạy smoke và hai bài tích hợp trước khi đẩy.
- Chưa có số liệu Android thật. Bước tiếp theo đối chiếu đường xử lý chuột và nhịp gửi trong cùng cấu hình.

## Lịch sử v0.18.0

- v0.16.1 và v0.17.0 đã xác minh chữ ký và SHA-256 bằng --verify-latest. v0.18.0 bổ sung cấu hình video, nhịp cửa sổ, đối chiếu giải mã và theo dõi phiên dài. Đã chạy dotnet format whitespace, build Release --warnaserror, Tests 640 kiểm tra, --cfg, smoke WPF. scripts/integration.ps1 -Cases 1 đã lấy được mốc khung từ cửa sổ tích hợp với luồng giả lập 480 × 240. Quy trình package kiểm tra lại cả hai chế độ và giải mã phần mềm.
- Lần package đầu dừng do Windows cấp kích thước khung cửa sổ gốc khác kích thước khai báo. Đã sửa bằng cách so kích thước nội dung kể từ khung đầu thực nhận. Đã chạy lại scripts/integration.ps1 -Cases 0, xác nhận mốc thời gian, giải mã d3d11va và software cùng cấu hình, bốn lượt hiệu ứng chỉ đọc. Có thêm kiểm tra CSV PresentMon bằng dữ liệu tổng hợp.
- Mốc 30/60 phút đã kiểm tra bằng dữ liệu mô phỏng. Chưa kết nối Android thật, chưa đánh giá mức 120 FPS hay độ trễ thực. Tiếp theo kiểm tra trên USB theo DEVICE-TEST.md. Cần ghi rõ khi không có dữ liệu GPU hoặc bộ giải mã thực tế trùng nhau.

## Lịch sử v0.17.0

- v0.16.1 đã tải và xác minh cả hai gói qua --verify-latest. v0.17.0 thêm chế độ chuột, nhịp gửi riêng, đảo hướng và chuyển mã hóa gói chạm khỏi giao diện. Đã chạy dotnet format whitespace, build Release --warnaserror, Tests 619 kiểm tra, --cfg, smoke WPF gồm bộ chọn chuột. Đã thử 35 cặp tần số mô phỏng. Quy trình package chạy thử tích hợp 240 Hz trên cả hai cửa sổ, kiểm tra thứ tự gói và mất focus.
- Chưa có điện thoại thật hay phép đo chuột vật lý 8.000 Hz. Cần so theo cùng quãng lia, theo dõi p95 và p99 rồi mới cân nhắc đổi mặc định. Tiếp theo đo độ đều video, so sánh giải mã và thử độ bền.

## Lịch sử v0.16.1

- Bổ sung phân vị và đo đường truyền chuột trên PC. Build Release --warnaserror sạch, Tests 571 kiểm tra, --cfg và smoke WPF đạt. Đã bổ sung điều kiện kiểm thử tích hợp cả hai cửa sổ và đo trên socket trong scripts/package.ps1.
- Chưa có thiết bị ADB. Phép đo kết thúc ở socket PC. Tiếp theo tách nhịp lia và bổ sung các chế độ chuột.

## Lịch sử v0.16.0

- v0.15.0 đã phát hành và xác minh Setup cùng ZIP bằng --verify-latest. v0.16.0 thêm cửa sổ WPF chứa video SDL Direct3D 11, đệm 0/8/16 ms, cấu hình, CSV và tự thử lại với cửa sổ gốc. Mặc định tắt chế độ thử nghiệm.
- Đã chạy dotnet format whitespace, build Release --warnaserror, Tests 568 kiểm tra, --cfg và smoke WPF. scripts/integration.ps1 -Cases 1 kiểm tra luồng H.264 tổng hợp 480 × 240, Direct3D 11, đồng bộ lớp phím khi đổi kích thước và F11, điểm màu trùng với cửa sổ gốc, nhả khi thu nhỏ, kết nối lại và lỗi khởi tạo có chủ đích. scripts/package.ps1 chạy lại cả hai chế độ trước phát hành.
- Chưa có điện thoại thật trong đợt phát triển. Chưa xác minh hai màn hình khác DPI, độ trễ đầu cuối hay lợi ích FPS trên thiết bị. Tiếp theo so sánh hai chế độ trong cùng cảnh qua USB trước khi cân nhắc đổi mặc định.

## Lịch sử v0.15.0

- Đã thêm lịch sử cục bộ, so sánh hai lượt, Auto theo nhiều phiên, tùy chọn Hz PC và giảm hiệu ứng, cảnh báo ADB. Đã chạy dotnet format whitespace, build Release --warnaserror, Tests 557 kiểm tra, --cfg, smoke WPF và scripts/integration.ps1. Cầu thử tách số liệu hai ứng dụng cùng phiên và đọc cấu hình màn hình Windows 165 Hz.
- Chưa có điện thoại thật để kiểm chứng ngưỡng. Cần chơi nhiều phiên cùng cảnh và đối chiếu đo USB. Tiếp theo thử cửa sổ video tích hợp, giữ đường chiếu cũ để dự phòng.

## Lịch sử v0.14.0

- v0.12.1 và v0.13.0 đã xác minh tải Setup và ZIP qua --verify-latest. v0.14.0 bổ sung thống kê 60 mẫu, 1% Low có điều kiện cho HWUI, CPU/GPU, khứ hồi USB khi rảnh và CSV mở rộng. Không dùng số liệu HWUI để khẳng định FPS của game.
- Đã chạy dotnet format whitespace, build Release --warnaserror, Tests 534 kiểm tra, --cfg, smoke WPF và scripts/integration.ps1. Kiểm tra giao diện dữ liệu mẫu, CPU, bộ đếm GPU, 31 mẫu echo qua cầu thử, đọc hình scrcpy, 4 lượt hiệu ứng và nhả toàn bộ điểm. Phát hành theo RELEASE.md.
- Chưa có dữ liệu điện thoại thật trong đợt phát triển. Cần đối chiếu báo cáo cùng RunId, so v0.12.0 và v0.14.0 trên cùng thiết bị, thử 30–60 phút, so camera tốc độ cao với ước tính đổi màu. Tiếp theo chỉ hiệu chỉnh ngưỡng Auto khi có dữ liệu đủ.

## Lịch sử v0.13.0

- Bổ sung thời gian từng điểm, lớp giữ Ctrl/Shift/Alt, bù DPI thứ hai, đi bộ, độ nhạy theo lớp, đồ thị, bộ lọc tùy chọn, chỉnh nhiều nút và kiểm tra trước khi lưu. Đã chạy dotnet format whitespace, build Release --warnaserror, Tests 523 kiểm tra, --cfg, smoke WPF và scripts/integration.ps1. Đã kiểm tra Ctrl qua cửa sổ thật với cầu thử, thời gian chạm, đổi DPI, làm mượt và nhả khi mất focus. Đã xác minh --verify-latest v0.12.1.
- Tiếp theo bổ sung số liệu tải máy và nhịp khung hình. Cần kiểm tra trên Android thật, nhất là giữ nhiều nút và phím Alt ở các bố cục bàn phím khác nhau. Quy trình phát hành theo RELEASE.md.

## Lịch sử v0.12.1

- Đã đổi cách tính tăng tốc chuột và xử lý góc vùng xoay. Đã chạy build Release --warnaserror, Tests 501 kiểm tra, --cfg với mẫu riêng. Kiểm tra cấp phát chỉ bao phủ vòng lặp Core đã làm nóng. v0.12.0 đã xác minh qua --verify-latest. Quy trình đóng gói, smoke và xác minh theo RELEASE.md.
- Chưa có báo cáo Android thật. Tiếp theo kiểm tra đường lia có bấm xen kẽ cùng DPI trên thiết bị và mở rộng chỉnh điều khiển FPS.

## Lịch sử v0.12.0

- v0.10.2 và v0.11.0 đã phát hành, đã kiểm tra Setup và ZIP bằng --verify-latest cho từng bản. v0.12.0 thêm đo codec, p10, khứ hồi trong lúc phát video, mã đợt đo, hồ sơ theo thiết bị và ứng dụng, cùng bảng gợi ý trong Theo dõi.
- Đã chạy dotnet format whitespace, build Release --warnaserror, Tests 473 kiểm tra, --cfg, smoke WPF và scripts/integration.ps1. Cầu thử xử lý danh sách encoder và lấy decoder, p10, 31 mẫu ADB. Thử nhả phím, xoay, ngắt, nối lại và so sánh hiệu ứng không phát gói chạm. Quy trình phát hành theo RELEASE.md.
- Chưa có Android thật để kiểm chứng trần bền, nhiệt, tương thích codec, độ trễ chạm hay tác động của hiệu ứng. Tiếp theo là chạy DEVICE-TEST.md và đối chiếu các báo cáo cùng RunId. Chưa xác nhận nhập CFG trong BlueStacks.

## Lịch sử v0.11.0

- Có hiệu chỉnh DPI thủ công, đường cong tăng tốc, X/Y bước 0,01, tùy chọn giữ tâm và báo hết chỗ D-pad. Đã thêm chọn nhiều bộ CFG, sao lưu thư viện JSON, gắn ứng dụng và xuất CFG giới hạn.
- Đã chạy Tests (446 kiểm tra), --cfg, dotnet format whitespace, build Release và smoke WPF gồm bộ chọn thư viện. Với mẫu riêng, 25 điều khiển cơ bản nhập lại được, bỏ qua 7 điểm tắt. Bốn script không chạy. Phiên bản trước đã qua --verify-latest v0.10.2. Quy trình phát hành theo RELEASE.md.
- Chưa xác nhận nhập ngược bằng chính BlueStacks. Chưa có Android thật để đo. Tiếp theo là đánh giá codec và đề xuất cấu hình cụ thể từ bài đo chuyên sâu.

## Lịch sử v0.10.2

- Đã tối ưu gói chạm, thêm khôi phục kết nối và tiếp tục tải cập nhật. Chạy dotnet format whitespace, build Release --warnaserror, Tests (429 kiểm tra), --cfg và scripts/integration.ps1. Xác nhận xoay, rớt luồng, mở lại phiên trắng và nhả đa điểm bằng scrcpy với dữ liệu tổng hợp.
- Tái hiện delta hai trục ở 2.000, 4.000 và 8.000 Hz với nhịp 60, 90 và 120. Đây là kiểm thử số học. Cần chuột tốc độ cao và điện thoại thật để đo độ trễ, FPS, nhiệt và cắm lại USB. Quy trình phát hành theo RELEASE.md.
- Tiếp theo là hiệu chỉnh chuột, nhập nhiều bộ và xuất phần CFG tương thích.

## Lịch sử v0.10.1

- Đã thêm tùy chọn Ưu tiên game FPS theo thiết bị, xử lý thứ tự lia và nút chạm, giữ hướng qua F1, giảm vẽ nhãn khi khóa và hoãn mở lại video khi đang điều khiển. Xem ARCHITECTURE.md.
- Đã tái hiện chuỗi giữ W, F1, lia, nhấn, lia, thả, F1, nhả W trên cầu thử. Trước sửa thu 5 gói, sau sửa đủ 9 theo thứ tự. Đã kiểm tra mất focus khi có bốn điểm và delta chờ. Hai phiên scrcpy mô phỏng đều nhả đúng từng ID. Không dùng số liệu này để kết luận độ trễ trên điện thoại.
- Đã chạy dotnet format whitespace, build Release --warnaserror, Tests (416 kiểm tra), --cfg trên bản sao của tệp riêng, kiểm tra WPF và scripts/integration.ps1. Phát hành theo RELEASE.md với scripts/package.ps1, smoke.ps1, release.ps1 và --verify-latest.
- Chưa có Android thật kết nối. Tiếp tục đo USB theo DEVICE-TEST.md, so sánh cùng cảnh, độ nét, FPS hiển thị, khung bỏ, phản hồi và nhiệt trong 30 phút. Chưa xác nhận cải thiện FPS hoặc độ trễ trên máy thật.

## Lịch sử v0.10.0

- Bản hiện tại dùng chỉ mục theo lớp trong khi chơi, bỏ xử lý chuột thừa, tách lịch sử biểu đồ, tạm dừng Auto khi chỉnh bộ. Có báo cáo từng bước xử lý trên PC, biểu đồ HWUI và tùy chọn đo chuyên sâu USB. Xem ARCHITECTURE.md và DEVICE-TEST.md.
- Đã chạy dotnet format whitespace, build Release với cảnh báo thành lỗi, Tests (393 kiểm tra), --cfg, --lookup, smoke WPF và scripts/integration.ps1. Các kiểm tra gồm bảo toàn delta ở 125/500/1000 Hz với 60/90/120 FPS, nhóm ba điểm X2 trên bản sao CFG, thời lượng và mất kết nối. Kiểm tra phát hành theo RELEASE.md bằng scripts/package.ps1, smoke.ps1, release.ps1 và --verify-latest. Đã tải và xác minh cả hai gói v0.9.2.
- Chạy lại phép đo chi phí tra phím riêng trên PC bằng `dotnet run --project Tests -c Release -- --lookup <đường-dẫn-CFG>`. Mỗi phương pháp chạy 9 lượt xen kẽ sau khởi động, mỗi lượt 200.000 lần tra. Chỉ so sánh hai đường tìm trên cùng máy. Không suy ra FPS hay độ trễ của Android.
- Chưa có điện thoại USB thật trong đợt phát triển. Ưu tiên xác minh 60/90/120 Hz, ba bài so sánh hiệu ứng, thao tác có focus, độ trễ đổi màu và phiên 30 phút. Chưa thay ngưỡng Auto dựa trên dữ liệu mô phỏng. Xem xét nhập nhiều bộ từ CFG sau khi có kiểm chứng trên thiết bị.
- Các mốc bên dưới mô tả tình trạng tại thời điểm phát hành từng bản.

## Lịch sử v0.9.2

- Đã xử lý năm phát hiện của đợt rà soát v0.9.1. Đồng bộ chuột trái, tách bản nháp nhiều bộ, phục hồi hồ sơ, thông báo thiếu chỗ chạm và phân loại báo cáo đủ điều kiện. Xem ARCHITECTURE.md.
- Đã chạy dotnet format whitespace, build Release --warnaserror, Tests (366 kiểm tra), scripts/integration.ps1 với hai phiên mô phỏng cho chuột trái và bản nháp. Kiểm tra phát hành bằng scripts/package.ps1, smoke.ps1, release.ps1 và --verify-latest theo RELEASE.md.
- Không có đo Android thật tại thời điểm soạn. Cần kiểm tra thao tác chuột và các cấu hình đã lưu trên thiết bị. Theo dõi tiếp nhịp khung và độ trễ trước khi chọn ngưỡng Auto mới.

## Lịch sử v0.9.1

- Đã sửa lỗi trình chỉnh từ chối gán cùng phím vào vị trí mới hoặc điểm có sẵn mặc dù lõi đã hỗ trợ đa chạm. Nút bấm chuột trái, phải, giữa, X1 và X2 có trong cả hai trình chỉnh. Đã sửa lỗi gán chuột trái chỉ hoạt động khi bật F1 trong phiên chiếu.
- Chọn điểm nhập từ CFG rồi bấm Ghép cả nhóm để bật rõ ràng các điểm trùng trong cùng lớp. Không sửa tệp gốc. Giữ riêng phím điều hướng và phím hệ thống, báo đúng lý do xung đột.
- Đã chạy dotnet format whitespace, dotnet build App -c Release --warnaserror, dotnet run --project Tests -c Release (351 kiểm tra), Tests với --cfg (ghép và nhả ba điểm X2 trên bản sao), --smoke và scripts/integration.ps1. Hai phiên mô phỏng đi qua sự kiện cửa sổ và scrcpy, Q và từng nút chuột phát ba DOWN, ba UP mỗi lần, tổng 36 gói. Ảnh mẫu trong docs/images.
- Đóng gói và xác minh theo RELEASE.md bằng scripts/package.ps1, scripts/smoke.ps1, scripts/release.ps1 và --verify-latest v0.9.1. Đã xác minh chữ ký và mã băm công khai của cả hai gói v0.9.0.
- Chưa xác minh phần cứng chuột hoặc Android thật ở bản này. Tiếp theo thử X1, X2 với phần mềm hãng chuột, Ctrl bấm trực tiếp, khóa F1, giữ tổ hợp rồi rút cáp và đổi cửa sổ. Đo hiệu ứng theo DEVICE-TEST.md khi có máy.

## Lịch sử v0.9.0

- Một phím giữ nhiều điểm ngay trong cả hai trình chỉnh, giới hạn chung 10 điểm. Gộp các gói chạm của một lần bấm, nhả hoặc một nhịp cử chỉ. Giữ cơ chế nhả khi mất focus. Chưa có số đo cải thiện độ trễ trên điện thoại.
- Đã thêm công cụ Macro với ghi và thử trên khung mẫu, tap, wait, swipe, lặp hữu hạn, tốc độ, phím dừng và Esc. Trình nhập CFG cần xem lại, sửa lệnh nếu cần rồi xác nhận. Đã chạy Tests với --cfg trên tệp người dùng, đọc 35 mục, 32 nút, 25 nút bật, 4 Script chưa chạy và 3 đề xuất chuyển chuỗi. Không lưu tệp cá nhân vào Git.
- Theo dõi có so sánh chuyển động thanh công cụ qua 4 lượt chỉ đọc. Tùy chọn tự đo USB chạy một lần mỗi lần cắm khi đang mở ứng dụng. Đã sửa trường hợp bỏ lỡ sau khi cập nhật hoặc khi chỉ còn một máy. Lưu kết quả đủ mẫu vào last-effects.json, bài 15 giây giữ last-measurement.json. Chi tiết ở ARCHITECTURE.md.
- Đã chạy dotnet format whitespace, dotnet build App -c Release --warnaserror, dotnet run --project Tests -c Release (302 kiểm tra), --smoke và scripts/integration.ps1. Hai phiên scrcpy với cầu kiểm thử bao gồm thứ tự ba điểm nhấn và nhả, dừng macro, phiên đo 15 giây và bốn lượt với thanh công cụ không gửi gói chạm. Ảnh giao diện lấy từ khung mẫu.
- Quy trình đóng gói và kiểm tra theo RELEASE.md dùng scripts/package.ps1, scripts/smoke.ps1 cho ZIP và bản cài, scripts/release.ps1 rồi --verify-latest v0.9.0. Hai gói v0.8.2 đã được kiểm chứng công khai.
- Chưa có số đo thực tế từ điện thoại cho bản này. Tiếp theo chạy DEVICE-TEST.md, kiểm tra lần cắm USB, đo lại cùng cảnh khi có cảnh báo, thử Ctrl + Shift + L, nhiều DPI, Alt + Tab và rút cáp giữa macro. Chưa hỗ trợ mọi lệnh Script của BlueStacks.

## Lịch sử v0.8.2

- Hoàn tất giao diện nút giọt nước, chuyển động giữa các nút gần nhau, công cụ chỉnh phím khi chiếu và ngoại tuyến, ánh phản chiếu trên nhãn phím. Nút cập nhật 34 × 34 DIP dùng biểu tượng tải, dừng và dấu tích. Phần trăm nằm trong chú thích và tên truy cập. Giữ nguyên cách xác minh gói.
- Đã chạy dotnet format whitespace, dotnet build App -c Release --warnaserror, dotnet run --project Tests -c Release (257 kiểm tra) và --smoke. Kiểm tra năm trang, 14 ô công cụ, các trạng thái nút cập nhật ở tám chiều rộng, nhấn nhả giữa chuyển động và vùng bấm thanh dọc ở ba kích thước. Ảnh controls.gif dựng từ hai bảng WPF, dùng nền minh họa.
- Đóng gói và phát hành theo RELEASE.md qua scripts/package.ps1, scripts/smoke.ps1 cho ZIP và bản cài, scripts/release.ps1 rồi --verify-latest v0.8.2. Đã xác minh hai gói công khai của v0.8.1.
- Chưa đo trên điện thoại thật hoặc kiểm tra nhiều màn hình vật lý có DPI khác nhau cho bản này. Tiếp theo thử di chuyển cửa sổ qua các màn hình, thử kéo thả với nhiều mức thu phóng và chạy DEVICE-TEST.md khi có thiết bị.

## Lịch sử v0.8.1

- Dấu chọn trên thanh điều hướng có nền trong, viền phản sáng, đầu và đuôi di chuyển lệch nhịp. Giữ vùng bấm và bố cục riêng với đường bao đang chuyển động. Dấu báo tiêu điểm bàn phím tách khỏi trạng thái bấm chuột.
- Đã phát hiện và sửa một bước nhảy khi thay đồng hồ giữa lúc đổi hướng. Đã chạy dotnet build App -c Release --warnaserror, dotnet run --project Tests -c Release (257 kiểm tra), dotnet format whitespace và --smoke. Kiểm tra cả 20 hướng chuyển ở 8 chiều rộng, mỗi hướng lấy 65 mẫu hình dạng. Thử tua đồng hồ WPF để kiểm tra ngay lúc đảo chiều, lúc dừng và khi hủy chuyển động.
- Ảnh động trong docs/images/navigation.gif dựng bằng WPF từ thanh điều hướng ở chế độ thử. Đây là hình minh họa, không dùng để đo FPS. Chưa đối chiếu trên nhiều màn hình vật lý khác DPI. Tiếp theo thử chuyển màn hình giữa lúc đổi tab, kiểm tra tương phản cao và giảm chuyển động trên máy khác.
- Quy trình phát hành theo RELEASE.md dùng scripts/package.ps1, scripts/smoke.ps1 cho ZIP và bản cài, scripts/release.ps1 rồi --verify-latest v0.8.1. Bản v0.8.0 đã xác minh qua cả hai gói công khai.

## Lịch sử v0.8.0

- Đồng bộ kính mờ ở năm trang, bộ phím, bảng sửa trực tiếp, màn hình xem CFG và các hộp thoại của ứng dụng. Làm nhẹ chuyển động khi chuyển trang và đổi trạng thái nút. Thanh công cụ khi chiếu có năm nút tự thu theo chiều cao. Không đổi Core, giao thức, cấu hình lưu hay luồng video.
- Đã chạy dotnet format whitespace BDuongStacks.slnx --no-restore, dotnet build App -c Release, dotnet run --project Tests -c Release (257 kiểm tra), --smoke và pwsh -File scripts/integration.ps1. Cả hai phiên scrcpy mô phỏng đã mở trình sửa từ thanh công cụ, kiểm tra lưu, hoàn nguyên, đổi bộ phím, nhập liệu và kết thúc phiên.
- Smoke kiểm tra thanh trên ở tám chiều rộng và năm nút khi chiếu ở 1120 × 560, 480 × 180, 320 × 620 DIP. Kiểm tra bố cục hộp đổi tên, hủy bằng Esc và tránh xác nhận nhầm thao tác xóa. Ảnh trong docs/images lấy từ dữ liệu mẫu.
- Quy trình phát hành theo RELEASE.md gồm scripts/package.ps1, scripts/smoke.ps1 cho ZIP và bản cài, scripts/release.ps1 và --verify-latest v0.8.0. Bản v0.7.1 đã xác minh qua cả hai gói công khai.
- Cần đối chiếu nền mờ DWM trên nhiều màn hình, mức DPI và chế độ tương phản cao. Ảnh WPF không có nền desktop. Chưa đo FPS hoặc độ trễ trên điện thoại thật cho bản này. Tiếp tục theo DEVICE-TEST.md khi có thiết bị.

## Lịch sử v0.7.1

- Thanh điều hướng kính mờ, dấu chọn trượt và vệt sáng theo con trỏ. Nút Cập nhật đã chuyển từ chân cửa sổ lên thanh trên. Nút này hiển thị tiến độ, cho phép hủy và báo khi đang dùng bản mới nhất.
- Đã chạy dotnet build App -c Release --warnaserror, dotnet run --project Tests -c Release (257 kiểm tra), dotnet format whitespace BDuongStacks.slnx --no-restore và chế độ --smoke. Smoke kiểm tra vùng bấm, căn dấu chọn trên năm tab và trạng thái cập nhật ở 8 chiều rộng từ 938 đến 1600 DIP. Ảnh dùng dữ liệu mặc định trong chế độ thử.
- Kiểm tra phát hành qua scripts/package.ps1, scripts/smoke.ps1 cho ZIP và bản cài, sau đó --verify-latest v0.7.1 theo RELEASE.md. v0.7.0 đã được kiểm tra qua cả hai gói công khai.
- Ảnh kết xuất WPF không ghi lại nền desktop do DWM dựng. Cần đối chiếu độ mờ trên nhiều cấu hình Windows, màn hình khác DPI và chế độ tương phản cao. Bản này giữ nguyên luồng video và điều khiển Android.

## Lịch sử v0.7.0

Đã hoàn thành lớp phím, giữ lặp, nhãn có bản dịch, chọn tỉ lệ, đề xuất chuyển chuỗi hữu hạn và kiểm tra lại siêu dữ liệu GitHub. v0.5.0 và v0.6.0 đều đã xác minh chữ ký bản tải công khai. Tài liệu lịch sử bên dưới chỉ mô tả từng mốc.

- Đã chạy dotnet build -c Release, dotnet run --project Tests -c Release (257 kiểm tra), dotnet format whitespace BDuongStacks.slnx --no-restore và smoke WPF. Dùng thêm --cfg như ghi ở v0.5.0 để kiểm tra tệp riêng. Có thể chạy BDuongStacks.exe --smoke <thư-mục-cục-bộ> --cfg <tệp> để duyệt các dòng bằng WPF. Không đưa ảnh hoặc dữ liệu cá nhân vào Git.
- 35 mục nguồn, 32 điểm bao gồm chuột trái, 25 điểm bật mặc định. 3 chế độ lặp khi giữ, 3 chuỗi có thể chuyển sau xác nhận, 1 vòng lặp không được hỗ trợ. Đã kiểm tra lưu và đọc lại, nhả điểm và kết quả bốn hướng như v0.6.0. Tên tiếng Việt phụ thuộc dữ liệu nguồn. Bán kính và tăng tốc là quy đổi riêng.
- scripts/package.ps1 chạy kiểm tra tích hợp cửa sổ, hai phiên giải mã H.264 tổng hợp, tổ hợp chuyển chế độ và phím F2, F3, OEM. Sau khi phát hành cần chạy --verify-latest v0.7.0 theo RELEASE.md.
- Chưa đo máy thật. Bước tiếp theo là đối chiếu cả hai vùng lia theo DEVICE-TEST.md, ghi model, codec, kích thước, thời lượng, FPS, khung bỏ và các loại độ trễ riêng biệt.

## Lịch sử v0.6.0

v0.5.0 đã kiểm tra gói và bản công khai qua --verify-latest. Bản này có vẽ vùng, thử bốn hướng, tăng tốc tùy chọn, giữ Ctrl, chỉnh tâm ngắm. dotnet run --project Tests -c Release đạt 232 kiểm tra. Chạy --cfg trên tệp riêng, 40 lượt × 20 đơn vị mỗi hướng tại nhịp mô phỏng 120 Hz, số lần nhả do biên trái / phải / lên / xuống là 0 / 22 / 0 / 39 với điểm gốc và 0 / 1 / 1 / 1 với vùng cân bằng. Đây là phép thử thuật toán. Đóng gói qua scripts/package.ps1 có smoke, tích hợp và kiểm tra chuyển Ctrl. Còn thiếu đo trên điện thoại. Kế tiếp là lớp phím, giữ lặp, hướng dẫn và chuỗi hữu hạn.

## Lịch sử v0.5.0

Đã thêm trình xem trước, lựa chọn điểm trùng, phím phụ và cảnh báo. Đã chạy dotnet run --project Tests -c Release (220 kiểm tra), --cfg với tệp cục bộ (35 mục, 32 điểm, 25 bật, 4 Script giữ dạng dữ liệu) và smoke WPF. Dùng dotnet run --project Tests -c Release -- --cfg "đường dẫn CFG" để thử riêng. Quy trình scripts/package.ps1 kiểm tra lại tích hợp, ZIP và bản tự chạy trước phát hành. Chưa có điện thoại USB để đo. Tiếp theo là vùng lia, tâm ngắm, giữ Ctrl rồi phân lớp và lặp khi giữ.

## Lịch sử v0.4.0

Đọc cùng README, ARCHITECTURE, RELEASE và AGENTS. Repo dangbinhduongwork-ai/BDuongStacks, nhánh main. Mọi thay đổi có ý nghĩa nên có commit riêng. Chủ dự án muốn phần mềm Windows tiếng Việt có thể phát hành, ưu tiên 120 FPS thích nghi, chỉnh bộ phím ngay trên hình và tài liệu đủ để AI khác tiếp quản.

## Đã triển khai

- .NET 10 WPF, scrcpy 5.1 native, thiết bị thật qua USB hoặc Wi-Fi đã ghép đôi. Một phiên tại một thời điểm. Không cài APK lâu dài. Giao diện chọn máy, video và âm thanh, bộ phím, giám sát, trợ giúp.
- Auto và tùy chỉnh trần 30 đến 240 FPS, H.264/HEVC/AV1, cạnh dài 960 đến 3840 px hoặc gốc, 3 đến 150 Mbps, giải mã phần cứng khi có, chỉnh tỉ lệ, tắt màn điện thoại, ghi MKV, lưu ảnh PNG và báo cáo CSV.
- Kênh control riêng, WASD, chuột tương đối, nút chạm đồng thời, kéo thả, nhiều cấu hình cục bộ, JSON, nhập một phần BlueStacks và QtScrcpy. Có chế độ điều khiển scrcpy gốc dự phòng.
- Gói tự chạy và trình cài cá nhân. Quy trình phát hành có kiểm tra digest và chống dùng lại tag. Ký danh sách SHA-256 từ v0.4.0, chưa ký Authenticode.

## Thay đổi trong 0.4.0

- Giảm trôi nhịp khi Windows lên lịch trễ, gửi ngay sau thời gian nghỉ, gom chuyển động kéo, nhả đúng vị trí, bỏ MOVE trùng pixel. Gộp các gói đang chờ sẵn trên socket.
- Đo 15 giây bằng scrcpy chỉ đọc và 31 mẫu khứ hồi ADB. Tự đo USB tùy chọn theo tài khoản Windows khi mở BDuongStacks. Ctrl + Shift + L đo xấp xỉ phản hồi đổi màu trên một điểm do người dùng chọn. Cần xác minh từng ROM, trình giải mã và màn hình vật lý.
- Nút Cập nhật dùng GitHub Latest. Kiểm tra chữ ký ECDSA của danh sách SHA-256 trước khi dùng bộ cài hoặc ZIP. Ba phiên bản trước chỉ có Pre-release. Từ 0.4.0 dùng Release thường, giữ tag cũ. Đọc RELEASE.md trước khi ký. Khóa riêng nằm trong Windows CNG của tài khoản phát hành.
- Đã xử lý lỗi bài test lấy focus ngay khi cửa sổ chủ còn xử lý đóng trình sửa. Chạy kiểm thử tích hợp trên desktop có thể nhận focus. Không bỏ kiểm tra foreground để làm bài test qua.

## Thay đổi trong 0.3.0

- Hình và tiếng chọn bộ phím đa chạm, điều khiển gốc hoặc UHID. F4 hoặc Ctrl + Shift + T để gõ chữ. Bảng F2 cho gắn bộ phím với ứng dụng Android hiện tại, lưu theo hồ sơ thiết bị.
- Chuột tương đối có ClipCursor, gom delta theo trần 60–120 Hz, chia chuyển động lớn, đóng gói theo lượt. Hủy khi mất focus. ID tăng, kiểm tra cặp nhấn/nhả, ưu tiên hoàn tất khi hàng đợi sắp đầy. Đã sửa lỗi phát lệnh nhả lẻ khi đóng nhanh bảng F2 và lỗi cuộn liên tiếp thành chạm.
- 14 công cụ gồm kéo giữ và chuỗi chạm giới hạn 20 điểm. D-pad dùng vector chuẩn hóa, vùng chết áp dụng cả cần MOBA. Bổ sung nhập QtScrcpy, clickNodes, điểm kéo, phím hướng và switchKey. Không đảm bảo chuyển đổi đầy đủ mọi biến thể.
- Tiếp quản đường input theo ARCHITECTURE và chạy lại scripts/check.ps1 khi sửa. Đọc DEVICE-TEST trước khi công bố hiệu năng.

## Thay đổi trong 0.2.0

- Nền Windows có kính mờ theo khả năng compositor, độ trong chỉnh riêng trong Hình và tiếng. Tab trên, thanh công cụ phải khi chiếu, editor dùng chung 12 loại điều khiển. Bộ phím 0.1 giữ mặc định cho các trường mới.
- Ctrl + Shift + A hoặc F2 sửa trực tiếp. Ctrl + Shift + Q đổi bộ. Chuột phải mở thuộc tính, Delete xóa. Chỉnh tọa độ, hướng, bán kính, số lần và thời gian. Lịch sử 60 mốc cho mỗi lần nạp. Chỉ lưu trễ 260 ms khi tương tác liên tục, ghi ngay trước đổi thiết bị và khi đóng.
- Các cử chỉ dựa trên con trỏ mô phỏng bằng chạm, cần kiểm tra trực tiếp trong ứng dụng đích. Không hỗ trợ đầy đủ toàn bộ định dạng CFG, không giả lập cảm biến hay máy ảo. Hiệu ứng kính thực tế phụ thuộc hệ điều hành.

## Phạm vi kiểm thử

- Windows 10 x64, i7-10700F, RTX 3060, khoảng 32 GB, màn hình 1920 × 1080 165 Hz, SDK 10.0.404.
- dotnet build -c Release, dotnet run --project Tests -c Release, scripts/smoke.ps1, scripts/integration.ps1, scripts/package.ps1. 212 xác nhận logic. Smoke kết xuất 5 trang không mở hồ sơ cá nhân, chỉnh FPS và phím, kiểm tra biểu đồ và phiên bản engine.
- Integration dùng luồng tổng hợp H.264 480 × 240 qua scrcpy Windows thật, D3D11VA, kiểm tra đồng hồ chuột, truyền gói chạm, phím Android và chữ qua socket, đọc ứng dụng giả lập, thử gửi WASD cùng phím chạm, mở bảng live, lưu, hoàn nguyên, chuyển bộ, dừng chủ động và ngắt video. Đã phát hiện và sửa lỗi kích hoạt overlay trước Show, lỗi alpha 0 làm lọt chuột và xung đột ghi log của test. Thử thêm echo truyền tải và phiên đo chỉ đọc 15 giây. Fixture không phải Android, không chạy server Java trên điện thoại.
- Chưa có điện thoại USB online khi phát triển. Chưa xác minh UHID, bố cục bàn phím, tiếng Việt, mCurrentFocus của từng ROM, FPS 120, độ trễ, đồng bộ tiếng, nhiệt kéo dài, xử lý cảm ứng theo từng OEM, Wi-Fi thực, ghi MKV và ảnh trên máy thật. Chưa so hiệu năng trực tiếp với DarkStacks. Mức 144–240 chỉ là tùy chọn thử nghiệm.
- Ảnh trong docs/images do smoke tạo khi không có thiết bị. Không đưa dữ liệu điện thoại của người dùng lên Git.

## Kế hoạch ở thời điểm bàn giao ban đầu

1. Chạy ma trận máy thật trong DEVICE-TEST.md. Kiểm tra quyền Android và vòng đời kết nối. Sửa lỗi tùy ROM trước khi mở rộng tính năng.
2. Xác minh FPS với chuyển động liên tục, kiểm tra mức Auto thực tế, đo độ trễ bằng camera tốc độ cao. Chỉnh ngưỡng với dữ liệu.
3. Nếu chạy được trên nhiều dòng máy, xem xét đổi FPS không cần khởi động lại video, nhiều phiên đồng thời, ghép đôi Wi-Fi, cải thiện trình chỉnh sửa, tay cầm và ngôn ngữ thứ hai.
4. Chuẩn bị phương án chuyển khóa trước khi đổi máy phát hành. Không có backend, đăng nhập, cấp phép thương mại, trình chạy script, mẫu riêng cho từng game hay cam kết ghép trận trong bản hiện tại.
