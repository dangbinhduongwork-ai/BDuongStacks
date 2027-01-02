# BDuongStacks · Tiếp quản từ một phiên làm việc mới

Từ v1.12.0 có thể chạy `pwsh -File scripts/check-core.ps1` trên Windows vừa lấy mã. Không cần điện thoại hay công cụ đóng gói cho bước này. Xem [trình tự kiểm tra](QUALITY.md) và [quy trình phát hành](RELEASE.md) trước khi tạo gói. Nếu sửa giao diện, kiểm tra cả trạng thái chưa kết nối, USB và Wi-Fi. Các chế độ chơi ở Hình và tiếng dùng `Core/VideoChoices.cs`. Chơi FPS dùng cấu hình tạm riêng.

Từ v0.68.0, xem phần đầu docs/GPU.md, docs/FPS.md và docs/QUALITY.md. Luôn giữ riêng cấu hình USB và Wi-Fi. Giới hạn GameLink theo game có hiệu lực tối đa bảy ngày, chỉ được giảm bitrate khi cùng chế độ video ở đầu phiên. Không tự sửa vai trò hoặc độ nhạy khi đo GPU. Đổi GPU, độ phân giải hoặc mạng thì nên đo lại. Khi kiểm thử tích hợp, giữ các cửa sổ video thử mở cho đến khi bài đo tự kết thúc.

Từ v0.64.0, xem docs/GPU.md cho lựa chọn GPU, ba lượt đối chứng và liên kết tối ưu theo game. Kiểm tra GPU thực, cả USB và Wi-Fi, không coi GPU 0 là GPU rời. Quyết định lưu luôn do người dùng bấm Áp dụng. Bộ phím FPS có hai tham số chuyển độ nhạy theo thời gian. Giữ tùy chọn cũ, không tự thay hệ số khi cập nhật.

Từ v0.55.0, đọc thêm Native/, scripts/build-sharp.ps1 và scripts/test-sharp.ps1 trước khi sửa hình ảnh GPU. Phân biệt tùy chọn đã lưu với trạng thái thực khi renderer báo đang làm nét. Giữ trình phát gốc cho máy yếu.

**v0.50.0** · Xem [quy trình A/B và thử trên máy thật](QUALITY.md). Lõi kết nối nằm ở Wireless, WifiResume và WifiPacing. Đo mạng lúc nghỉ là tùy chọn. LinkPanel chỉ lấy mẫu khi người dùng bấm. So sánh không ghi nhận dạng thô vào báo cáo. Đừng đổi trần FPS thành chỉ số thực. Cần xác minh trên Android trước khi kết luận so với BlueStacks.

Mỗi lần đổi đường xử lý chuột hãy kiểm tra chữ ký cấu hình ở MousePolicy, đánh giá lại dữ liệu học cũ và chạy CombatEndurance. Từ v0.50.0 chữ ký dùng Pipeline 5, phân biệt cả nút ngắm. Giữ khả năng đổi vai hai nút, nhóm chạm và nhả hết khi mất focus. Với hiệu chỉnh theo trạng thái, hệ số ngắm + bắn nhân với ADS trên từng trục. Đọc CombatCalibration và Transitions cùng nhau.

Đây là điểm vào cho lập trình viên và AI chưa từng đọc lịch sử chat. Chỉ cần bản sao repo để hiểu thiết kế. Để chạy cần Windows x64. Để công bố bản cập nhật còn cần quyền GitHub và khóa ký của dự án.

**Từ v0.46.0** dùng một bản BDuongStacks với đủ tính năng. Duy trì kênh Community, hồ sơ v0.42.1 và cập nhật đã ký. Không dùng các bản Preview nội bộ làm nguồn bản vá. Đọc [cách kiểm thử](QUALITY.md) và [phát hành](RELEASE.md).

## Lời nhắn để dán vào AI khác

~~~text
Bạn đang tiếp quản BDuongStacks. Giao tiếp bằng tiếng Việt.
Đọc AGENTS.md, README.md, docs/HANDOFF.md, docs/ARCHITECTURE.md và đầu docs/STATUS.md.
Kiểm tra git status, nhánh, commit, phiên bản và trạng thái phát hành trước khi sửa.
Đối chiếu mã và test ở HEAD. Không phụ thuộc vào chat, đường dẫn máy cũ hay artifacts có sẵn.
Nhiệm vụ lần này: [ghi yêu cầu và kết quả mong muốn].
Phạm vi Git: [chỉ sửa / commit / đẩy main / phát hành vX.Y.Z].
Phần cứng và dữ liệu được phép dùng: [nếu có].
Tự xử lý các bước đã được giao, giữ thay đổi có sẵn và quyền riêng tư.
Dùng docs/QUALITY.md để chọn bài thử. Nếu được giao phát hành, theo docs/RELEASE.md.
Không tự gắn tag hay xuất bản chỉ vì thấy ví dụ trong tài liệu.
Cập nhật docs/STATUS.md. Báo phần đã kiểm chứng, phần chưa đo và cách tiếp tục.
~~~

Nếu công cụ chỉ nhận vài tệp, gửi [AGENTS](../AGENTS.md), tài liệu này, [trạng thái](STATUS.md) và mã liên quan trước. Khi cần sửa hoặc kiểm thử hãy cung cấp toàn repo. ZIP Portable trên GitHub chứa chương trình đã biên dịch. Chọn **Code → Download ZIP** để đọc nguồn hoặc dùng Git để có lịch sử và tag.

## Chuyển dự án sang máy hoặc AI khác

- Nếu có quyền đọc GitHub, dùng `git clone https://github.com/dangbinhduongwork-ai/BDuongStacks.git` vào thư mục mới rồi mở gốc repo. Chọn main để có cả tài liệu mới nhất. Chọn tag chỉ khi tái hiện một bản phát hành.
- Khi cần một tệp để gửi thủ công, kiểm tra `git status -sb` và `git ls-files`, xác nhận đã commit mọi thay đổi muốn chia sẻ, rồi dùng `git archive --format=zip --prefix=BDuongStacks/ -o ../BDuongStacks-source.zip HEAD` với tên đích chưa tồn tại. ZIP chỉ có nội dung được theo dõi tại HEAD, không gồm lịch sử Git. Đừng nén nguyên thư mục làm việc chứa cache và dữ liệu cá nhân.
- AI nhận ZIP đọc `AGENTS.md` và tài liệu này đầu tiên. Trước khi tích hợp thay đổi vào repo thật, so SHA nguồn do người giao cung cấp với lịch sử nhánh chính, xem diff và chạy lại kiểm thử. Không gửi khóa ký hay thông tin GitHub theo ZIP. Quyền ký và phát hành vẫn thuộc máy và tài khoản được cấp quyền.

## Mục tiêu và thứ tự ưu tiên

1. **Bảo vệ dữ liệu và quyền điều khiển.** Khi người dùng chuyển cửa sổ hay rút cáp, phải thả chuột và hủy thao tác. Cập nhật thất bại phải còn đường khôi phục.
2. **Chơi FPS trên điện thoại thật.** Mốc trải nghiệm là di chuyển chéo, giữ chuột phải bắn, chuột trái ngắm, lia cả hai trục và đổi hướng cùng lúc. Dùng cảm giác điều khiển BlueStacks làm tham chiếu. Game và xử lý chạm cuối cùng vẫn ở Android. Không cần viết máy ảo.
3. **Độ trễ thấp và khung hình đều.** Nhắm tới 120 FPS khi game, thiết bị và đường chiếu cho phép. Giữ lựa chọn thủ công. Hạ tải có căn cứ trên máy yếu. Đừng tối ưu điểm trung bình mà làm giật khi giao tranh.
4. **Dễ dùng.** Ưu tiên kết nối USB rõ lỗi, giao diện tiếng Việt, kính mờ nhẹ, nút gọn, chỉnh phím ngay khi chơi. Giữ đường lui khi ROM, GPU hoặc màn hình không hỗ trợ.
5. **Dễ nâng cấp.** Người dùng từ bản có updater tải đúng phần thay đổi nếu đủ điều kiện. Bảo toàn hồ sơ, bộ phím, lựa chọn riêng và tương thích bản cũ.

Đây là mục tiêu sản phẩm. Trạng thái đạt tới đâu xem [STATUS](STATUS.md). Các mục theo phiên bản trong README, ARCHITECTURE, STATUS và docs/releases mô tả thời điểm đó. Đọc mục mới hơn và kiểm tra triển khai hiện tại trước khi áp dụng một ngưỡng cũ. Mã ở HEAD, mã phát hành tại tag và bản đang mở trên PC có thể khác nhau.

## Năm phút đầu

Chạy PowerShell 7 ở gốc repo. Trong bản ZIP nguồn không có `.git`, các lệnh Git cần thực hiện ở bản clone. Không khởi tạo lịch sử Git giả cho bản ZIP.

~~~powershell
git status -sb
git diff --stat
git diff --cached --stat
git log -6 --oneline
git tag --list 'v*' --sort=-v:refname | Select-Object -First 5
([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup
Get-Content global.json
Get-Content docs/STATUS.md -First 30
$PSVersionTable.PSVersion
dotnet --version
~~~

- Repo chuẩn [dangbinhduongwork-ai/BDuongStacks](https://github.com/dangbinhduongwork-ai/BDuongStacks), nhánh chính `main`. Xác định upstream cục bộ, tránh in URL có thông tin đăng nhập vào báo cáo. Khi cần đồng bộ, `git fetch origin --tags` rồi xem `git log --left-right --oneline HEAD...origin/main`. Không ép đồng bộ hoặc xóa thay đổi chưa rõ nguồn.
- So `Directory.Build.props`, tiêu đề WPF, `git rev-parse HEAD`, tag và [Latest](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/latest). Phân biệt chưa commit, đã commit cục bộ, đã đẩy, đã tạo draft, đã công khai và đã thử nâng cấp. Nếu tiếp quản giữa chừng, tìm đúng bước đang dở trước khi chạy lại.
- Mở [README](../README.md) phần Bắt đầu, Bộ phím và Phát triển. Xem [kiến trúc](ARCHITECTURE.md) và bảng bên dưới. Khi thiếu ngữ cảnh, tìm theo tên nút, handler, lớp và test. Dùng `git log -- <đường-dẫn>` để xem lý do đổi gần nhất.
- Dùng .NET SDK 10 theo `global.json`, PowerShell 7, Windows x64 có desktop tương tác. Lần đầu cần mạng cho NuGet và scrcpy. [QUALITY](QUALITY.md) hướng dẫn dựng và kiểm tra. Không cần Inno Setup, tài khoản GitHub hay khóa riêng để sửa và chạy test thường.

## Chọn điểm bắt đầu theo triệu chứng

Đường dẫn tính từ gốc repo. Tên sau dấu gạch chéo chỉ tệp hoặc lớp. [Bản đồ kỹ thuật](ENGINEERING.md) giải thích luồng gọi và điều kiện phải giữ.

| Yêu cầu hoặc lỗi | Mở trước | Bằng chứng cần thu |
|---|---|---|
| Windows thấy điện thoại, app chưa nhận | `App/ConnectionScan.cs`, `App/UsbInventory.cs`, `Core/Connection.cs` | Giao diện USB, trạng thái ADB, quyền, chọn máy, đọc được Android |
| Kết nối được nhưng đen, trễ hoặc rớt FPS | `App/Session.cs`, `App/SessionConnection.cs`, `App/SessionPlayback.cs`, `Core/Streaming.cs`, `Core/StreamHealth.cs` | Cấu hình yêu cầu và thực tế, codec, decoder, texture, khung bỏ, nhiệt |
| WASD loạn, lia nhảy, bắn/ngắm dính | `App/OverlayInput.cs`, `App/Overlay.cs`, `App/Surface.cs`, `Core/Mapping.cs`, `Core/LookArea.cs` | Thứ tự nhấn/nhả, số điểm, nguồn chuột, chế độ F1, focus |
| Mũi tên trên điện thoại không hiện, lệch chỗ hoặc cú bấm bị mất khi dùng chuột | `App/OverlayPointer.cs`, `App/PhonePointer.cs`, `Core/PhoneCursor.cs`, `App/Android.cs` | Phiên bản Android, `wm size`, hướng màn hình, có `phone-cursor` trong nhật ký lỗi hay không, thử lại khi bỏ chọn **Con trỏ trên điện thoại** |
| Một phím nhiều điểm hoặc CFG bị lệch | `Core/MultiTouch.cs`, `Core/BlueStacks.cs`, `App/ImportReview.xaml.cs` | So tọa độ chuẩn hóa, lớp, điểm tắt, JSON trước và sau |
| Chỉnh bộ phím, toolbar, giọt nước | `App/LivePanel.cs`, `App/PlaybackChrome.cs`, `App/PlayerWindow.xaml`, `App/GlassTheme.xaml` | Ảnh smoke, vùng bấm, cửa sổ hẹp, DPI, F11, gõ chữ |
| Lịch sử chọn sai cấu hình | `App/PlayJournal.cs`, `Core/PlayHistory.cs`, `Core/MousePolicy.cs` | Cùng máy, game, chế độ, tuổi mẫu, đủ lần đo, quyền ghi lịch sử |
| App không thấy bản mới | `App/UpdateSchedule.cs`, `Core/Updates.cs`, `Core/UpdateBundle.cs` | Chế độ kiểm tra, bận, phiên bản số, Latest thực, manifest đã ký |
| Cập nhật xong không chạy, mất tệp | `App/UpdateWorker.cs`, `Core/UpdateFiles.cs`, `Tests/UpgradeReplay.cs` | Bản nguồn, bản đích, mã băm, tệp bị khóa, kết quả rollback |
| Setup gặp lỗi 5 ở DLL USB | `scripts/upgrade.iss`, `scripts/test-installer.ps1` | Đúng đường dẫn engine, DLL đang dùng, kiểm tra sandbox |
| Repo có tag nhưng chưa có Release | `scripts/release.ps1`, [RELEASE](RELEASE.md) | Tag, SHA, draft, danh sách tài sản, chữ ký, Latest, thử online |

## Một vòng sửa hoàn chỉnh

1. **Chốt phạm vi.** Viết một câu mô tả thao tác, kết quả sai, kết quả mong đợi và môi trường. Nếu người dùng chỉ hỏi nguyên nhân hoặc lộ trình, trả lời theo bằng chứng. Chỉ triển khai, đẩy hoặc phát hành trong phạm vi đã giao.
2. **Tái hiện.** So bản chuẩn và HEAD trong cùng điều kiện. Tạo ca kiểm thử nhỏ nhất có thể. Với lỗi ngẫu nhiên, lưu điều kiện và số lượt lỗi, không ghi phím toàn hệ thống. Với lỗi đồ họa, so ảnh và vùng bấm.
3. **Sửa ở nơi sở hữu quyết định.** Tách logic thuần khỏi WPF. Cập nhật đồng thời bản xem trước, lúc chơi, nhập/xuất, lưu/đọc và kiểm thử nếu dùng chung mô hình. Tránh sửa nhiều biến hiệu năng trong một lần.
4. **Kiểm tra và đọc lại diff.** Chạy bài nhỏ, sau đó bộ phù hợp trong [QUALITY](QUALITY.md). Phân biệt sửa nguyên nhân với chạy lại tình cờ đạt. Dừng phát hành khi còn lỗi mất dữ liệu, kẹt input, chữ ký, sai gói hoặc sai SHA.
5. **Lưu mốc.** Tách commit theo ý nghĩa, mỗi commit có thể giải thích được. Ví dụ sửa + test hồi quy, thay đổi giao diện, tài liệu, cập nhật danh sách bản vá, phiên bản. Xem `git diff --check`, `git add -- <tệp>` hoặc `git add -p`, `git diff --cached`, `git diff --cached --check`. Tránh gom tệp riêng bằng `git add .`. Dùng `git status -sb` sau commit.
6. **Bàn giao.** Ghi [STATUS](STATUS.md) theo mẫu dưới. Chạy test và smoke trước khi đẩy. Khi được yêu cầu phát hành, dùng [RELEASE](RELEASE.md) cho từng phiên bản. Không dùng chung một bản build cho nhiều tag.

## Ghi lại sau mỗi đợt

| Khi đổi | Nơi cần đồng bộ |
|---|---|
| Quy tắc lâu dài, ưu tiên mới được xác nhận | `AGENTS.md` và tài liệu liên quan, bỏ quy tắc đã lỗi thời |
| Cách sử dụng, tên nút hoặc phím | README phần hướng dẫn hiện hành, `docs/FPS.md` hoặc `docs/USB.md`, trợ giúp trong app |
| Luồng xử lý, dữ liệu, giao thức | `docs/ENGINEERING.md` và mốc trong `docs/ARCHITECTURE.md`, kèm lý do và cách kiểm nghiệm |
| Lệnh, bài test, điều kiện đo | `docs/QUALITY.md`, `docs/DEVICE-TEST.md` hoặc `docs/RELEASE.md` và script liên quan |
| Bàn giao công việc | Thêm mục mới ở đầu `docs/STATUS.md`. Phân biệt đã xong, chưa đo, dự kiến |
| Bản mới | [Danh sách phát hành](RELEASE.md), ghi chú cho người dùng trong `docs/releases/vX.Y.Z.md` |

Mẫu nhật ký đủ để AI sau tiếp tục khi mất chat.

~~~text
## [Ngày] · [phiên bản hoặc chưa phát hành] · [mục tiêu]
- Điểm xuất phát và trạng thái Git/GitHub đã đối chiếu …
- Hiện tượng, cách tái hiện, phạm vi bị ảnh hưởng …
- Đã sửa gì, vì sao, tệp chính, tương thích và cách hoàn tác …
- Đã chạy lệnh nào, số mẫu/ca đạt và lỗi, mô phỏng hay máy thật …
- Chưa làm hoặc chưa xác minh, lý do …
- Bước kế tiếp có thể thực hiện ngay và dấu hiệu đạt …
- Nếu phát hành, ghi tag, SHA đã biết, liên kết, số tài sản, nguồn → đích, rollback và thử online …
~~~

Chỉ ghi kết quả sau khi đã chạy. Ghi kết quả sau phát hành bằng commit tài liệu tiếp theo nếu cần, giữ nguyên tag. Không tự ghi SHA của chính commit đang soạn vào nội dung commit đó.
