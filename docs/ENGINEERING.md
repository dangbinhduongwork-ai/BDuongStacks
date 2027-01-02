# Bản đồ kỹ thuật BDuongStacks

## Luồng thay đổi v1.32.1 đến v1.36.0

| Phần | Đường xử lý và giới hạn |
| --- | --- |
| Cập nhật | UpdateWorker → UpdateRecovery.Advance → UpdateFiles.FollowConfirmed. Chỉ nối kế hoạch đã xác nhận, giữ bản gốc để xét khôi phục, kiểm tra các tệp và cả đường dẫn đã xóa. |
| USB và Wi-Fi | UsbRecovery tách bước tăng cạnh dài và FPS. Options.ForTransport bỏ mức học USB trên bản sao Wi-Fi. WifiRecovery xét từng nấc, dành lượt riêng cho tăng chất lượng hình. |
| Chuột | LookFrames lưu tối đa 16 bước nhỏ để tính lại vận tốc khi Windows gom tín hiệu. Không chờ gom bổ sung. Tách dữ liệu học chuột cũ bằng MouseSetup.FirstCompatibleBuild. |
| GPU | PlayConditions kiểm cùng game, Hz, màn hình, nhiệt. SharpPlayComparison tách Complete (đủ mẫu) khỏi Comparable (đủ điều kiện). |
| Lượt đo | SessionPlayback đóng dấu lúc nhận báo cáo và đếm luồng thực sự có hình. PlayCheckPanel ghép PlayCheck, FrameTrial và Session.Window. Hủy hoặc kết thúc phải ngừng thu khoảng dựng và bỏ tham chiếu tới mẫu đầu. |

## Luồng thay đổi v1.28.1 đến v1.32.0

| Phần | Đường xử lý và giới hạn |
|---|---|
| Cập nhật | UpdateWorker.Confirm → UpdateRecovery.Confirm → UpdateFiles.MatchesConfirmed. Tách xác nhận khỏi dọn tệp. Kiểm tra cả tệp đã xóa trước khi bỏ bản sao. |
| Chuột | RawMousePump → OverlayInput → MotionWorker hoặc LookFrames. Mốc nhận để đo trễ, số lượng trong cụm để ước tính tốc độ. Không giữ lại gói chờ đủ cụm. Lịch sử tự học từ v1.29.0. |
| Kết nối | SessionPlayback dùng UsbRecovery cho các mức hạ trong phiên. WifiWatch chỉ nhận các nhóm mẫu mới từ TimingWindow. Các chỉ số phiên vẫn giữ lịch sử. |
| So GPU | SharpPlayComparison kiểm 120 mẫu mỗi lượt. LinkComparison ở Theo dõi vẫn kiểm 60 mẫu. Cả hai đo bằng đồng hồ đơn điệu trên PC. |
| Xuất | LayoutImport.ExportCfg đọc lại kết quả rồi CfgDifferences so giá trị. MainWindow.WriteJsonCopy chỉ chạy khi người dùng chọn lưu thêm. |

Mốc biên soạn v0.42.1. Tài liệu này mô tả cách các phần phối hợp. Xem [ARCHITECTURE](ARCHITECTURE.md) để tra lịch sử, [QUALITY](QUALITY.md) để chứng minh thay đổi, [RELEASE](RELEASE.md) để đóng gói.

## Thay đổi sau v1.16.0 trên nhánh phát triển

- Dùng `Options.ForPlayback` cho cấu hình chạy, mốc xét lịch sử USB và thử luồng. Truyền đúng thiết bị vào `PlayPolicy.Choose`. Chỉ `Suggestion.FromFastCable` do lịch sử cùng chế độ tạo ra mới giữ USB nhanh khi có gợi ý. Cấu hình lưu và cấu hình áp dụng tạm thời cần được tách biệt.
- `TuningProfile.NeedsRefresh` kiểm tra Hz Auto khi áp dụng, không xóa hồ sơ. Tránh mất tùy chọn tắt gợi ý theo ứng dụng hoặc vô tình dùng cấu hình mặc định của máy. Khi áp dụng FPS nhiều lần, cập nhật mốc hoàn tác cho Auto FPS nếu người dùng vừa sửa.
- `WifiAim.Observe` cần bằng chứng bốn điểm mới để nâng nhịp. Khi đã nâng, mẫu lia thường mới vẫn có quyền hủy nhịp nếu chậm đi. Luôn đợi lần khóa tiếp theo để đổi nhịp. Xem [số đo và định hướng xử lý chuột](INPUT-PERFORMANCE.md).
- `DisplayRate.Nominal` chỉ áp dụng cho các ngưỡng lựa chọn. Giữ Hz gốc để so hai phiên và cho báo cáo. Bảng 60 mẫu lấy thêm Hz khi người dùng bấm lấy A/B. Không gọi ADB khi lia chuột hoặc theo từng khung.

## Điều kiện giữ từ v1.12.1 đến v1.16.0

- `LookFrames` tính vận tốc riêng trên cả X và Y khi Custom có ít nhất một đường cong và đã bật tách tốc độ. Trục chưa có đường cong dùng hệ số bù 1. `MouseSetup.From` phân biệt hồ sơ một trục cũ với cách tính mới. Kiểm tra trên bản sao CFG đã qua `QuickCfgFps`, cả đường gửi pixel và quãng lia chưa lượng tử hóa. Không thực thi mục script nhập.
- `UseHistory` và `WifiPlayHistory` độc lập. `PlayPolicy.Choose` chỉ áp dụng thay đổi video từ lịch sử nếu bật `SmartFps`. Các lựa chọn cấu hình đo thủ công, học chuột và theo dõi mạng có công tắc riêng. `ShooterProfile` và `QuickPlay` giữ lựa chọn của người dùng. Hoàn tác sau khi mở lại không kéo theo cờ lưu cũ.
- `DisplayRate` đọc màn hình mặc định. `SessionConnection` thử đọc lại một lần khi bắt đầu Auto. Giữ kết quả hợp lệ nếu đọc lại thất bại. `WifiProfiles` phân mức khi trần thấp. Kiểm tra cả lúc vào phiên, khi nóng và sau khi học mức nhẹ hơn.
- `MeasurementPlan` tạo bản sao thiết lập đo. Đọc lại tần số và nhiệt trước bài thử. Kết nối Wi-Fi chỉ đo khi bấm, không thừa hưởng bài USB dài. `QuickLinkMeter` chỉ giữ mẫu gần nhất trong bộ nhớ để đối chiếu khi nhận ra cùng điện thoại. `CameraDelay` chỉ nhận số khung nhập tay.
- `WifiAim` đọc thời gian ghi thật từ `TouchLink.ScopedWindow` khi bật thử nhịp Wi-Fi. Đây là cửa sổ tối đa 256 mẫu, `ScopedSamples` là số lần ghi từ lần đặt lại. Không dùng số mẫu tích lũy cả phiên để suy ra phân vị cho một nhịp mới. Xóa cả hai khi đổi nhịp. Không ghi cửa sổ này vào lịch sử USB hay Wi-Fi. Chỉ chuyển nhịp khi khóa lại. Lịch sử USB dùng dữ liệu phân đoạn từ `PlayJournal` và `SessionLatency`.

## Ai sở hữu việc gì

~~~text
App/MainWindow → kết nối và chọn thiết bị → Preferences / Layout / Options
        ↓
App/Session → Plan + PlayerMode → scrcpy.exe → video, âm thanh, ghi hình
        │                           ├─ HWND gốc
        │                           └─ HWND con trong PlayerWindow
        └─ khi dùng bộ phím
           Phím và nút chuột → Overlay / Surface ──────┐
           Rê tương đối → LookClock / LookFrames ─────┤
                                                      ↓
                 TouchLink ← ContactGate ← Contact ← TouchEngine
                     ↓
              socket qua adb forward → scrcpy-server điều khiển
~~~

Sơ đồ rút gọn đường đi của video và thao tác chạm. Xem `App/Overlay.cs` cho vòng đời cửa sổ và `App/OverlayInput.cs` cho focus, khóa con trỏ, gửi theo lô và tích lũy delta chuột.

Từ v1.12.0, `App/SessionConnection.cs` chọn kế hoạch sau khi đọc thiết bị, kết nối và xử lý hạ mức. `App/SessionPlayback.cs` quản lý một lần mở trình phát cùng các mẫu đo. `App/Session.cs` giữ vòng đời và việc thử kết nối lại. Các phần vẫn dùng chung một Session, mã thế hệ và cơ chế hủy.

`App/VideoSettings.cs` áp dụng thay đổi thủ công và tính thông số dự kiến. `App/VideoChoices.cs` đồng bộ các nút chọn nhanh. Tính lại nhãn từ Options mỗi lần cập nhật. Khi hoàn tác, chỉ khôi phục trường thuộc chế độ đó trên đúng hồ sơ và loại kết nối. Không nạp lại bộ phím đang chỉnh.

- **Core** sở hữu mô hình, xác thực, toán học, giao thức, chính sách, nhập/xuất và logic cập nhật độc lập WPF. Dùng kiểu dữ liệu kiểm thử được, tránh buộc test phải có cửa sổ hay điện thoại.
- **App** sở hữu WPF, HWND, Win32, thiết bị, socket, tiến trình và vòng đời tác vụ. `MainWindow`, `Overlay`, `Surface` và `TouchEngine` có phần triển khai ở nhiều tệp. Tìm cả khai báo `partial` và nơi gọi.
- **Tests** là chương trình chạy các kiểm tra và chế độ CLI. **Fixture** giả lập đầu ADB trong thư mục thử. **Integration** ghép nó với scrcpy và WPF thật. Không đặt bản ADB giả trong `.cache`, engine dùng thật hoặc gói phát hành.
- **scripts** dựng ứng dụng, thử cài, tạo delta, ký và phát hành. `Directory.Build.props` xác định phiên bản và tên thư mục engine. `global.json` đặt SDK. `artifacts` chỉ là đầu ra cục bộ có thể dựng lại.

## 1. Thiết bị, phiên và video

**Kết nối.** Xem `App/ConnectPage.cs`, `ConnectionScan.cs`, `ConnectionPanel.cs`, `UsbInventory.cs` và `Core/Connection.cs`. Windows nhận MTP, ADB thấy serial, ADB ở trạng thái `device` và app đọc được Android là các bước riêng. Chọn đúng thiết bị trước mọi lệnh theo máy. Khi chưa cấp quyền, hướng dẫn xác nhận trên điện thoại. Không tự chấp nhận RSA, cài driver tùy tiện hoặc dừng ADB dùng chung. Xem [USB](USB.md).

**Luồng.** `App/Android.cs` bao bọc công cụ đã ghim trong engine. `App/Session.cs` quản lý tiến trình và chuyển trạng thái. Đọc cả các nhánh lỗi trước khung đầu, kênh điều khiển bị ngắt, xoay máy, reconnect, dừng và hủy. Chỉ thu dọn tài nguyên do chính phiên tạo. Session mới không được nhận phím cũ hoặc bản ghi đo của session trước.

**Nhật ký lỗi.** `Core/ErrorLog.cs` chỉ nhận loại lỗi và nhãn cố định. Không đưa thông báo lỗi, phím, số sê-ri hoặc địa chỉ vào nhật ký.

**Phục hồi.** `App/SessionChannel.cs` thay kênh chạm khi video còn chạy. Kênh mới gửi một lệnh hủy cử chỉ, không nhả từng ngón và không phát lại thao tác. Luôn giới hạn số lần thử. Vòng nối lại nằm trong `Session.Run`. Phiên ghi không nối lại, Wi-Fi phải khớp định danh TLS ban đầu.

| Chế độ | Điều kiện và hệ quả |
|---|---|
| Bộ phím | `Options.UseOverlay = Mapped && !Uhid`. Dùng kênh TouchLink riêng cho đa chạm. |
| Gốc / UHID | scrcpy xử lý trực tiếp. UHID dành cho ứng dụng nhận thiết bị phần cứng. Không gửi thêm chạm cho cùng thao tác. |
| Tích hợp | `PlayerMode.Pick` yêu cầu tùy chọn Integrated, có overlay, đã kết nối và không ghi. `PlayerWindow` gắn HWND video con. Nếu không gắn được, phải còn đường chạy cửa sổ gốc. |
| Ghi MKV / đo chỉ đọc | Giữ đường xử lý riêng. Không dùng kết quả từ chế độ này như số đo chơi tích hợp cùng điều kiện. |

**Chọn cấu hình.** `Core/Streaming.cs` phân biệt `Options` đã lưu và `Plan` chạy thật. `Options.Fps = 0` là Auto. `Options.Size = 0` là Auto, `-1` là gốc, nhưng `Plan.Size = 0` lại là gốc. `Mbps = 0` ở tùy chọn là tự chọn. Khi sửa giá trị, kiểm tra cả lúc nạp, thay trên UI, tạo tham số và ghi lịch sử.

- `Plan.Pick` xét Hz máy, giới hạn màn hình PC nếu bật, RAM/API, nhiệt, preset, gợi ý và mức đã học. Giá trị FPS thủ công hợp lệ được áp dụng sau cùng. Auto nhắm tối đa 120. Các mức thủ công cao hơn chỉ là trần yêu cầu. Codec mặc định H.264, âm thanh cần API từ 30 và ứng dụng cho phép.
- `VideoPreset.cs` định nghĩa giới hạn theo preset và bitrate. Video tích hợp hỗ trợ đệm 0/4/8/16 ms. `LowDelay` dùng 0. Khi tạm ép 0, giữ giá trị người dùng để trả lại khi rời preset.
- Đọc `StreamHealth.cs`, `Stability.cs`, `SmartPlayback.cs`, `Plan.UnderLoad` và vòng lặp trong Session cùng nhau. Auto có thể giảm cạnh ảnh trước FPS trong chế độ game, ưu tiên bảo vệ khi nóng. Không đổi codec/decoder âm thầm để so hai cấu hình. Khởi động lại luồng có chi phí và có thể cắt giao tranh. Kiểm tra điều kiện hoãn, số lần hồi phục, trần thủ công và ghi hình.
- `PlayHistory.cs`, `MousePolicy.cs`, `Tuning.cs` và `App/PlayJournal.cs` xử lý các quyết định khác nhau. Phân biệt đề xuất từ lịch sử, lựa chọn tạm trong phiên, cấu hình lưu và mức học sau nhiều lượt. Không học từ bài mô phỏng, dữ liệu quá cũ, thiếu điều kiện hoặc trộn game, thiết bị, màn hình, chế độ và đệm. Không đổi nhịp đã chọn ngay giữa một lượt khóa F1.

## 2. Phím, chuột và đa chạm

### Từ phím vật lý tới điểm Android

1. `Overlay` kiểm tra cửa sổ foreground, trạng thái phiên và tiêu điểm bàn phím. `Surface` chuyển thao tác thành lệnh engine. Tách gõ chữ, sửa, dùng chuột và chơi bằng phím. `Surface.KeysLive` chặn mọi phím và nút của bộ phím, trừ chuột trái chạm dưới con trỏ, khi chưa nhấn F1. Không cài hook phím toàn máy.
2. `Core/RelativePackets.cs` giải mã RAWINPUT x64. Chỉ nhận chuyển động tương đối hợp lệ. Bỏ mẫu chỉ có nút và mẫu tuyệt đối. Sự kiện nút đã đi qua Surface. `SingleMouse` nhận thiết bị rê đầu tiên trong lượt khóa, đặt lại khi kết thúc. Kiểm tra tuổi bản tin và tràn bộ đếm bằng `MotionSource.Current` trên đường UI.
3. `App/RawMousePump.cs`, `LookClock.cs`, `Core/MotionWorker.cs` và `LookFrames.cs` tách tần số chuột khỏi nhịp gửi. Cộng dồn delta đúng thứ tự, giữ góc và đảo chiều, xả phần đã nhận đúng biên nhấn/nhả. Không cộng lại gia tốc, DPI hoặc phần dư sau đổi khóa. Không chạy song song hai đường phát cùng delta.
4. `TouchEngine` biến hướng, thao tác, vùng hợp lệ và trạng thái ngắm thành `Contact`. `ContactGate` kiểm tra vòng đời. Một chạm dùng ID riêng, DOWN 0, MOVE 2, UP 1. Không MOVE sau UP. Cho phép nhả nhóm đã nhận khi mất focus nhưng chặn tương tác mới.
5. `TouchLink` trong `App/Android.cs` dùng scrcpy-server riêng với video/audio tắt, scid và chuyển tiếp loopback riêng. Điều khiển liên tục qua socket. Không gọi `adb shell input` cho từng phím. `Contact.Write` mã hóa gói chạm 32 byte big-endian. Các loại lệnh khác xem `ControlMessages.cs`.
6. Mất focus, mở trình sửa, đổi phiên, xoay hoặc mất kênh phải hủy tác vụ đang chờ, nhả điểm, dừng khóa con trỏ và xóa mẫu cũ. Khi đường truyền đã đứt chỉ có thể bảo đảm dọn trạng thái cục bộ. Không tự bắn lại DOWN sau khi kết nối lại.

### Các điều kiện không được phá

| Tình huống | Điều kiện cần giữ | Nơi kiểm tra |
|---|---|---|
| W + D, đổi D sang A | Một hướng chéo trên cùng tiếp điểm cần. Tôn trọng LastDirection, đi bộ và chuyển hướng. | `Mapping.cs`, `Transitions.cs`, `FpsControls.cs` |
| W + D + bắn + ngắm + rê | Với bản FPS có hai điểm riêng, tổng cộng bốn điểm là cần, bắn, ngắm, lia. Nhả một nút vẫn còn cần, nút kia và lia. | `ShooterProfile.cs`, `Fire.cs`, `SharedFire.cs`, `Tests/CombatMatrix.cs` |
| Rê chạm mép | Nhấc rồi neo lại chỉ ngón lia, giữ quãng đường và phần lẻ, không quét qua cần hoặc nút tĩnh. DOWN không được rơi vào nút đã gán hay dải cử chỉ ở mép Android khi còn chỗ trống. | `LookArea.cs`, `LookLanding.cs`, `Mapping.cs`, `Tests/LookAreaChecks.cs`, `Tests/LandingChecks.cs` |
| Giữ bắn trong game lia bằng ngón bắn | Nhấc ngón lia trước khi nhấn nút bắn, chỉ ngón bắn đi theo chuột, chạm mép thì nhấn lại đúng nút. Điểm bắn ở game khác vẫn đứng yên. Lựa chọn của người dùng thắng danh sách game. | `OneThumb.cs`, `ForegroundApp.cs`, `Tests/OneThumbChecks.cs`, `Integration/ModeTests.cs` |
| Dùng chuột và F1 | Mặc định chỉ chuột trái và con lăn tác động dưới con trỏ, bộ phím không gửi gì. Sau F1, giữ nút bắn không được làm dừng lia. F1 lần nữa, Alt+Tab, mở trình sửa hay mất kênh nhả hết ngón. Ctrl chỉ tạm hiện con trỏ. | `App/Surface.cs`, `App/OverlayInput.cs`, `Integration/ModeTests.cs`, `Tests/FireChecks.cs` |
| Con trỏ trên điện thoại | Chỉ gửi vị trí khi dùng chuột, cửa sổ có focus và không có ngón nào. DOWN chờ điện thoại nhắc lại vị trí cuối, quá 40 ms thì gỡ con trỏ trước rồi mới chạm. F1 gỡ con trỏ trước ngón đầu tiên của bộ phím. Không tạo được thì dùng mũi tên Windows, không thử lại trong phiên. | `PhoneCursor.cs`, `App/PhonePointer.cs`, `App/OverlayPointer.cs`, `Tests/PointerChecks.cs`, `Integration/PointerTests.cs` |
| Một phím nhiều điểm | Ghép các Tap tương thích, cùng lớp, khác vị trí. Phân biệt chạm đồng thời với chuỗi có chờ. Bản đồ tối đa 64 nút, một nhóm tối đa 10, tổng sức chứa runtime 10 ngón kể cả cần và camera. | `MultiTouch.cs`, `Layers.cs`, `PointTimers.cs` |
| Nhiều thao tác cùng tọa độ | Giữ cơ chế chia sẻ tiếp điểm của SharedFire khi phù hợp. Nhả chủ cuối mới thực sự nhấc. Không suy từ bốn điểm mẫu rằng mọi map đều cần bốn ID. | `SharedFire.cs`, `FireChecks.cs` trong Tests |

**Độ nhạy.** Lưu X/Y chuẩn hóa 0..1 cho tọa độ. `FrameArea.Fit` tính vùng ảnh theo pixel sau khi trừ viền. Tách DPI chuột, DPI Windows, tỷ lệ texture, kích thước nội dung WPF và lưới chạm Android. Khi bật MatchAspect, hệ số ngang quy đổi từ khung 16:9. `CombatGain` lấy cùng thời điểm trộn ADS cho hai trục. Bỏ trống hệ số Y của trạng thái nào thì kế thừa hệ số X của trạng thái đó. Lúc đã vào ngắm hoàn toàn, hệ số bắn khi ngắm nhân với hệ số ADS. Không ghi đè độ nhạy trục Y cơ sở. Xem `Calibration.cs` và `CompetitiveDialog.xaml.cs`.

**Nhịp và hàng đợi.** `FpsControls.ResolveHz` có Auto, 60, 90, 120, 144, 240. Competitive Auto bắt đầu ở 120 Hz. `TouchLink` dùng hàng đợi hữu hạn 256, báo nghẽn ở 240 để chừa chỗ nhả. `MovePressure` chỉ giảm phần giữa các MOVE cũ cùng ID khi đủ điều kiện. Không gộp qua DOWN/UP, qua hai ngón hay làm mất đảo hướng. Theo dõi p95/p99 và khung trễ trước khi đổi ngưỡng. Không dùng log chi tiết từng phím trên đường nóng.

## 3. Hồ sơ, bộ phím, CFG và macro

- `Core/Profiles.cs` lưu Preferences theo thiết bị, dùng 20 ký tự hex đầu SHA-256 làm tên. Không đưa tên đã băm vào báo cáo nếu không cần. Khi lưu phải xác thực, ghi tạm và thay tệp. Giữ cơ chế `.previous` và lưu bản hỏng `.bak`. Không xóa hồ sơ để chữa lỗi đọc.
- Thêm thuộc tính bằng mặc định tương thích. Kiểm tra cả đọc JSON thiếu trường mới, giá trị sai, cấu hình cũ, đổi máy, sao chép, lưu rồi đọc lại. Đừng đổi thứ tự enum đang ghi dạng số. Tách cấu hình người dùng khỏi giá trị chỉ có trong phiên.
- `Layout` và `Binding` là dữ liệu gốc. `PlaybackIndex.cs` chuẩn bị tra cứu cho lượt chơi. Không đột biến map đang chạy hoặc giữ vùng camera cũ sau khi đổi tỉ lệ. Nhả input trước khi dựng lại chỉ mục. Dùng BeginEdit cho chỉnh sửa. `LivePanel.cs` quản lý bản nháp, liên kết game, lưu và hủy. Không làm mất thay đổi của bộ khác khi chuyển qua lại trong cùng lần sửa.
- `SchemeFile.cs` xử lý gói sao lưu bộ phím. JSON của dự án giữ lựa chọn riêng. `Import.cs`, `BlueStacks.cs`, `CfgExport.cs`, `ImportReview.cs` và `SequenceImport.cs` xử lý các định dạng trao đổi. Không suy định dạng chỉ từ đuôi tệp. CFG có thể mất thông tin khi xuất, đặc biệt vai trò bắn, lớp hoặc chức năng chưa tương thích. Hiển thị phần bỏ qua, giữ bản gốc, thử trên bản sao. Tốc độ lúc chơi phụ thuộc engine đã nạp, không chọn đuôi tệp để tăng FPS.
- Phân biệt trùng phím có chủ ý với phím bị hệ thống, lớp, D-pad, DPI, chế độ gõ hoặc công cụ khác chiếm. Thử cả Mouse1/2/3/4/5 tương ứng trái, phải, giữa, X1, X2. `LeftWhileUnlocked` chỉ còn quyết định chuột trái khi chơi mà con trỏ vẫn hiện, tức bộ phím không có vùng lia, và trong mẫu xem trước.
- Xem CFG, JSON, script nhập và ghi chú phát hành như dữ liệu không tin cậy. Không thực thi mã hay lệnh hệ thống trong đó. `MacroPlan` kiểm tra bước chạm/chờ/vuốt, tối đa 32 bước, 10 lần lặp, tổng tối đa 60 giây theo mô hình hiện tại. Để người dùng duyệt chuyển đổi. Hủy khi mất focus hoặc kết thúc.

Dữ liệu cục bộ nằm dưới `%LOCALAPPDATA%\BDuongStacks`. Không đưa thư mục này vào Git, bản cài, file chia sẻ hoặc tệp mẫu.

| Vị trí | Ý nghĩa |
|---|---|
| `profiles` | Bộ phím, liên kết, lựa chọn thiết bị |
| `history`, `tuning` | Lịch sử và gợi ý theo thiết bị/ứng dụng |
| `auto-measure-usb.txt`, `compare-effects.txt`, `extended-study.txt` | Lựa chọn đo riêng của người dùng |
| `last-*.json`, `attempt-*.json` | Kết quả đo và lần thử. Kiểm tra đủ mẫu trước khi dùng |
| `update-mode.txt`, `updates/<bản đang cài>/v<bản đích>` | Chế độ kiểm tra và cache cập nhật |

Tôn trọng yêu cầu tắt tự đo và tự báo cáo. Không tạo lịch nền bên ngoài. Tự kiểm tra phiên bản ứng dụng là tùy chọn riêng. Không tự đổi chế độ của người dùng.

## 4. UI, phím tắt và focus

- `MainWindow.xaml`, `TitleBar.xaml`, `GlassTheme.xaml`, `Glass.cs`, `WaterGroup.cs`, `WaterLens.cs` và `WaterFace.cs` chia sẻ giao diện. Ưu tiên tiếng Việt có dấu, nút quen thuộc, tooltip và tên trợ năng cho biểu tượng, phản hồi hover/nhấn/chọn, nền dự phòng và tắt chuyển động theo hệ thống. Không làm mờ trực tiếp video hoặc đưa từng khung qua UI.
- Trình sửa `Surface`, `Markers.cs`, `ToolsPanel.cs` và `GroupEditor.cs` dùng cùng tọa độ khi chỉnh và khi chiếu. Nhãn gọn, xóa đúng điểm qua dấu × khi rê. Kiểm tra điểm sát mép, nhóm trùng phím và hoàn tác.
- `Overlay.PlaceTools` giữ một `PlaybackToolbar`. Khi tích hợp, nó thuộc `PlayerWindow.ToolSlot`. Khi F11 hoặc cửa sổ gốc, nó nằm ở mép trên overlay. Gỡ khỏi cây cũ trước khi gắn cây mới, không tạo lại handler mỗi lần. `WindowChrome.IsHitTestVisibleInChrome` cho nút nhận click, phần trống vẫn kéo cửa sổ được. `FitCaption` và `FitDetails` thu gọn khi thiếu chỗ. Không phủ vùng bấm lên nút hệ thống.
- Trái sang phải gồm sửa bộ phím, gõ chữ, nhãn, đổi bộ, bảng đo, toàn màn hình, ẩn số đo, thu thanh. Chuột phải ở nút bảng đo mở bài tập. Nút nhãn, ẩn số đo, thu thanh và ẩn HUD là bốn trạng thái khác nhau. Kiểm tra nút mở lại sau khi thu. Nhãn chỉ vẽ khi chơi bằng phím. MinimalHud ẩn thanh và thông số, không ẩn nhãn. Khi không thấy thanh hãy nhấn F1 để hiện chuột, rời trình sửa rồi thử Ctrl+Shift+H.
- `Overlay.Follow` chỉ được thử lấy lại tiêu điểm từ cửa sổ video của phiên. `HasInputFocus` yêu cầu cửa sổ điều khiển đang hoạt động, Surface có tiêu điểm bàn phím, HWND ở foreground và phiên chưa kết thúc. Không bỏ bất kỳ điều kiện nào để chữa lỗi test. Không giành focus khi người dùng đã Alt+Tab.

| Lệnh khi dùng bộ phím | Thao tác |
|---|---|
| F1, F11 | Đổi giữa dùng chuột và chơi bằng phím, chuyển toàn màn hình |
| Ctrl+Shift+A / T / H / Q | Mở trình sửa / đổi chế độ gõ / bật tắt HUD / đổi bộ |
| F2 / F3 / F4 | Phím tắt tương ứng sửa / HUD / gõ khi map không chiếm hoặc thay phím chuyển |
| Ctrl+Shift+P / G / L | Chi tiết điểm và độ trễ / bài tập / đo đổi màu |
| Esc | Hủy tác vụ hiện hành tùy trạng thái, khi đang chơi thì về dùng chuột. Thử riêng khi gõ, sửa và đo |

## 5. Hai đường nâng cấp cần giữ độc lập

**Trong ứng dụng.** `UpdateSchedule.cs` và `Core/UpdatePolicy.cs` có Auto, Notify, Manual. Auto chỉ tải trước bản vá phù hợp khi rảnh. Không tự cài. `UpdateWindow.cs` cho người dùng chọn. Tránh kiểm tra nền khi đang chiếu, đo, đóng hoặc cập nhật. `Core/Updates.cs` xét bản ổn định mới hơn bằng phiên bản số. `UpdateBundle.cs` xác thực manifest, chọn bản vá khớp bản cài hoặc ZIP đầy đủ. `UpdateFiles.MatchesBase` kiểm tra phần nền, giữ đường sửa bằng gói đầy đủ.

**Chuyển giao.** `App/UpdateWorker.cs` chạy bản sao runtime trong `.bd-update-<id>` ở thư mục ứng dụng. Kiểm tra tiến trình cha, khóa thư mục, đợi ứng dụng cũ thoát, xác thực lại. `Core/UpdateFiles.cs` kiểm soát đường dẫn và reparse point, chuẩn bị tệp, kiểm tra hash và quyền ghi, sao lưu trước thay đổi, thay EXE sau. Giữ tệp ngoài danh mục. Chỉ gỡ tệp đã nghỉ khi khớp hash cũ. Xác nhận khởi động bằng probe và cửa sổ WPF. Lỗi thì thử khôi phục, giữ bản sao nếu không khôi phục đủ. Không tự xóa thư mục khôi phục.

**Setup Windows.** `scripts/installer.iss` và `scripts/upgrade.iss` dùng Inno Setup theo người dùng, mặc định `%LOCALAPPDATA%\Programs\BDuongStacks`. Giữ AppId khi nâng cấp. Xem `compile-installer.ps1` và `test-installer.ps1`. Lỗi 5 khi thay DLL USB có thể do tệp đang được dùng hoặc thiếu quyền. Kiểm tra engine có thư mục theo phiên bản và hash, giữ tệp trùng đang khóa. Không chọn bỏ qua DLL, xóa engine cũ bừa bãi hoặc dừng ADB của công cụ khác.

**Khi nâng scrcpy.** Đối chiếu `scripts/setup.ps1`, `Directory.Build.props`, `App/BDuongStacks.csproj`, `App/Android.cs`, `Core/Streaming.cs` và Fixture. Tìm toàn repo theo phiên bản và hash cũ. Cập nhật giấy phép, `THIRD-PARTY.md`, tên engine, server, handshake, SCID, cờ CLI, control packet, log FPS/texture/decoder. Chạy lại hai chế độ, nâng cấp khi DLL cũ đang dùng và kiểm tra Android thật. Không đổi riêng số phiên bản hoặc tắt so khớp hash để vượt lỗi.
