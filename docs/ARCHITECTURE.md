# Chưa phát hành · Con trỏ do điện thoại vẽ

Khi dùng chuột, máy tính gửi vị trí, Android vẽ mũi tên và mũi tên về lại máy tính trong video. Không cài ứng dụng, không cần root.

- **Thiết bị ảo.** Kênh điều khiển của scrcpy 5.1 nhận UHID_CREATE (12), UHID_INPUT (13), UHID_DESTROY (14) và mở `/dev/uhid` bằng quyền shell. Core/PhoneCursor.cs khai báo một thiết bị trỏ tuyệt đối có bit In Range, một bit chạm luôn bằng 0 và hai trục 15 bit. Nó chỉ trỏ, không bao giờ bấm. Nhấn, kéo và cuộn vẫn là ngón chạm của TouchLink, nên game không nhận chuột vẫn bấm được. Đã thử kiểu bút: cùng mũi tên nhưng Android bỏ mọi ngón khi bút đang lơ lửng, nên không dùng.
- **Tọa độ.** Android chia cả hai trục theo cạnh dài của tấm nền và canh giữa khung hình nhỏ hơn. Phone.Panel giữ kích thước tấm nền khi nó khác kích thước đang dùng, ví dụ Redmi 12 là 1080×2460 và 1080×2340. Vị trí dừng cách mép 2 pixel vì chuột chạm mép sẽ mở thanh hệ thống đang ẩn.
- **Chạm không bị hủy.** Một vị trí trỏ tới Android sau DOWN sẽ hủy chính ngón đó. App/PhonePointer.cs chạy một tiến trình trên điện thoại đọc lại `/dev/input/eventN`. Luồng ghi duy nhất của TouchLink giữ DOWN tới khi điện thoại nhắc lại vị trí cuối. Quá 40 ms thì gửi UHID_DESTROY trước, scrcpy đóng thiết bị xong mới đọc lệnh chạm nên không còn vị trí nào tới muộn, rồi Overlay mở lại con trỏ. Hai bit thấp của X đếm số báo cáo để mọi câu trả lời đều khác nhau.
- **Đường về.** Dùng `exec-out` vì `adb shell -T` trên Windows đổi LF thành CRLF và làm lệch dữ liệu nhị phân. Dùng `cat` vì nó tự thoát khi thiết bị mất, còn `getevent` quay vòng và chiếm CPU điện thoại.
- **Vòng đời.** Overlay.GuidePointer so trạng thái mỗi 33 ms nên không đường vào ra nào bị sót. Con trỏ chỉ có khi dùng chuột và cửa sổ có focus. F1 phát Surface.Entering để gỡ thiết bị trước ngón đầu tiên của bộ phím. Mở trình sửa, đo phản hồi, rời cửa sổ quá 0,6 giây, mất kênh và kết thúc phiên cũng gỡ. Đóng kênh điều khiển thì scrcpy tự gỡ.
- **Mũi tên Windows** chỉ ẩn khi điện thoại đã trả lời vị trí đầu tiên. Khi kéo, Android để mũi tên ở chỗ nhấn, nên mũi tên Windows hiện lại sau 6 pixel.
- **Khi không làm được.** Android dưới 15, không ghi được `/dev/uhid`, thiết bị không xuất hiện hoặc mất năm lần trong vòng 10 giây sau khi tạo thì dùng mũi tên Windows và không thử lại trong phiên. Nhật ký lỗi chỉ ghi `phone-cursor`.
- Báo cáo vị trí không tính vào QueueDelay, WriteTime và InputPath vì các số đó dùng để chỉnh nhịp lia.

# Chưa phát hành · Điểm đặt ngón lia và ngón bắn kéo camera

Game giao cả cử chỉ cho thành phần nằm dưới lần chạm đầu. Nếu DOWN của ngón lia rơi vào một nút, game bấm nút đó và camera đứng yên tới lần nhấc kế tiếp. Các MOVE sau đó đi qua nút thì không sao.

- Core/LookLanding.cs chọn điểm đặt ngón. LookSegment tính điểm muốn đặt như trước rồi gọi Landing cho cả lần nhấn đầu và mọi lần đặt lại. Điểm đã trống thì giữ nguyên. Nếu không, dò các hàng cách nhau 2% chiều cao và trượt ngang ra khỏi vòng tránh, ưu tiên lệch vuông góc với hướng rê để không mất quãng lia. Không có chỗ trống thì dùng điểm cũ.
- Vòng tránh tính theo chiều cao màn hình: 7,5% cho nút thường, 10% cho nút bắn, 6% cạnh ngắn cho dải cử chỉ ở bốn mép Android. Ứng dụng chỉ biết các nút đang bật trong bộ phím. Khi không dùng vùng lia, điểm Look đặt đè lên một nút được coi là cố ý, như cần ngắm của game hai cần, nên nút đó không tính là vật cản. PlaybackIndex.Obstacles dựng sẵn danh sách, tìm điểm không cấp phát bộ nhớ.
- Core/OneThumb.cs dành cho game chỉ xoay camera theo ngón đang giữ nút bắn. Press nhấc Look trước khi nhấn nút bắn, DragShot đưa chuyển động vào chính điểm bắn sau mọi hệ số độ nhạy. Chạm mép .01 hoặc .99 thì nhả và nhấn lại tại nút, tính vào CameraResets. Nhả nút bắn thì nhấc ngón tại chỗ, chuyển động kế tiếp nhấn lại Look.
- Binding.OneThumb là lựa chọn của người dùng, null là theo game. TouchEngine.OneThumb do ứng dụng đặt theo ForegroundApp.OneThumb, hiện chỉ có com.dts.freefireth và com.dts.freefiremax. Ở chế độ tự động chỉ kéo nút bắn nằm khác bên với cần di chuyển. Mọi trường hợp khác giữ điểm bắn đứng yên như cũ.
- Overlay.NeedsGame đọc ứng dụng đang mở một lần khi bắt đầu phiên và một lần sau mỗi F1, thử lại tối đa ba lần nếu không đọc được. Không thêm vòng đọc định kỳ khi chơi.
- TouchEngine.Turning gồm Look hoặc ngón bắn đang kéo. Combat, ReserveCombat, CombatDrill và ShooterProfile.Verify dùng nó thay cho giả định luôn có ngón lia riêng.

# v1.56.0 · Hai chế độ sau F1

Surface.GameMode tách **dùng chuột** (mặc định) và **chơi bằng phím**. Surface.KeysLive (GameMode hoặc Preview) là cổng duy nhất cho phím, nút chuột khác nút trái và con lăn đã gán. Phím tắt của ứng dụng nằm ngoài cổng này, gồm Esc gửi Quay lại của Android. Khi cổng đóng, chuột trái luôn tạo ngón "direct" dưới con trỏ, bỏ qua LeftWhileUnlocked, con lăn dùng Engine.Wheel tại con trỏ. Mẫu xem trước trong trình sửa không có chế độ dùng chuột.

- EnterGame nhấc ngón trực tiếp, bật GameMode rồi mới khóa chuột nếu bộ phím có vùng lia dùng được. Thiếu Look hoặc vùng lia bị che thì phím vẫn chạy và con trỏ vẫn hiện. LeaveGame gọi TouchEngine.ReleaseForCursor, nhấc cả WASD, giữ lựa chọn DPI phụ.
- Surface.resting chỉ nhớ phím hướng và phím tốc độ trên bàn phím đang giữ khi không ở chế độ chơi, để EnterGame nhấn lại. Không nhớ phím hành động nên F1 không thể tự bắn. Không nhớ nút chuột vì có thể nhả ngoài cửa sổ mà ứng dụng không thấy.
- Surface.Release đưa về dùng chuột. Mất tiêu điểm, đổi kích thước, mở trình sửa, đổi ứng dụng và mất kênh đều đi qua đây. Overlay.ToggleTyping và SelectScheme tự vào lại chế độ chơi nếu trước đó đang chơi.
- Nhãn vẽ khi KeysLive và LabelsOn. Surface.Labels là lựa chọn tạm của F3 hoặc nút con mắt, null thì theo ShowKeys của bộ phím. MinimalHud không còn tắt nhãn. Khi ưu tiên game FPS và đang lia, nhãn không đổi theo từng phím, chỉ vẽ lại khi đổi lớp, để không vẽ lại lớp phủ trên video.
- Khóa tạm khi bắn của v0.25.0 và ReleaseForLookToggle của v0.10.1 đã bỏ. Trường Fps.FireLock vẫn đọc và ghi trong JSON vì cách neo lại ngón lia khi bắn còn dùng. BeginFireDrag chỉ còn phục vụ mẫu xem trước.

# v1.55.1 · Hủy cử chỉ còn kẹt khi nối lại

Thay cách nhả từng ngón của v1.54.0. Android giữ ngón của máy chủ đã chết, còn máy chủ mới đánh số mọi ngón lạ là 0, nên chỉ nhả được một ngón. Core/LostContacts.cs nay chỉ nhớ kênh đã gửi chạm và trả một cặp ACTION_CANCEL, ACTION_UP. Session.Remember giữ cặp này theo điện thoại trong bộ nhớ, Session.Settle gửi trên kênh kế tiếp trước mọi thao tác, kể cả ở phiên khác trong cùng tiến trình.

Từ lần Connected thứ hai, lần mở video đầu tiên thất bại được thử lại một lần với cùng cấu hình trước khi hạ mức hoặc chuyển cửa sổ gốc.

# v1.55.0 · Nối lại phiên chiếu nhiều lần

Session.Run lặp Connected và FindAgain, dùng RecoveryBudget riêng với kênh chạm. WifiResume.At giữ định danh TLS ban đầu và cấp lượt thử mới cho mỗi lần đứt. Khi đang phục hồi, mã thoát 2 trước khung hình đầu tiên cũng được tính là một lần đứt.

# v1.54.0 · Tự mở lại kênh chạm khi video còn chạy

App/SessionChannel.cs sở hữu việc thay TouchLink. Overlay.Suspend nhả phím và chặn HasInputFocus, Overlay.Resume đổi kênh dưới InputGate. Play không tạo lại lớp phủ và không coi mất kênh là hết phiên khi Reopening. Trước khi bỏ link, Connected hủy và đợi tác vụ mở lại. PlayJournal ngắt đoạn khi channelEpoch đổi vì kênh mới có TimingWindow riêng.

Core/LostContacts.cs theo dõi ngón theo thứ tự ghi. Khi kênh hỏng, trả lệnh nhả cho ngón chưa nhả hoặc mới nhả trong 3 giây cuối. Core/RecoveryBudget.cs giới hạn số lần thử và hoàn lại sau 2 phút ổn định.

# v1.53.0 · Nhật ký lỗi trên máy khi ứng dụng gặp sự cố

Core/ErrorLog.cs không nhận Exception.Message, giới hạn số lần ghi và cỡ tệp. App/CrashGuard.cs nhả điểm chạm qua Session.Abort trước khi hiện thông báo. CrashGuard.Log là null trong kiểm thử và công cụ, chỉ App.OnStartup mở nhật ký.

# v1.52.0 · So sánh FPS khi bật và tắt GPU Super Sharp

VideoSegments tính thứ tự đoạn tại lúc xuất CSV, dùng FilterState.Effective và VideoRun. Không ghi tên ứng dụng, định danh GPU hoặc ánh xạ phím. Chế độ --journal-checks chạy nhật ký trong thư mục tạm. Xem QUALITY.md để so hai CSV đủ điều kiện.

# v1.51.0 · Phục hồi USB khi máy nóng lại giữa chừng

UsbRecovery.ThermalCut giữ mục tiêu lớn hơn chỉ khi đúng kế hoạch thử phục hồi vì nhiệt đang dang dở. Loại mốc lùi cũ, kiểm tra lại điều kiện trước mỗi nấc. WifiRecovery.LimitHint giải thích trần mà không mở thêm luồng và không tăng ngân sách thử.

# v1.50.0 · Auto tách nhịp chuột và phản hồi theo đoạn chơi

InputActivity lưu bộ đếm và thế hệ trong bộ nhớ, không ghi ra JSON. PlayJournal lấy hiệu số trên cùng mốc với cửa sổ ghi, không trừ hai giá trị Hz. Cửa sổ đổi màu chỉ nhận lần bấm và đổi màu cùng đoạn, công nhận tại báo cáo hợp lệ tiếp theo. Auto video xét các phiên gốc có ít nhất 30 mẫu, vẫn hoạt động khi chưa từng đo. MouseSetup đổi khóa tương thích từ 1.41.0 lên 1.50.0.

# v1.49.0 · Giữ quãng lia khi chuột gửi không đều

Fine cho phép dao động của mẫu đơn 125 Hz và làm mượt chu kỳ. Với chế độ phụ thuộc tốc độ, sau một giây chỉ dùng một lần nhịp cũ nếu bốn khoảng liền kề đủ nhất quán. Không ghi ngược giá trị ước lượng vào thời gian đo. Đổi DPI, đổi chế độ hoặc Clear loại bỏ nhịp cũ.

# v1.48.1 · Hoàn tác bộ phím giữ nguyên GPU theo game

WithMapsFrom thay Maps, Selected và AppMaps trên bản sao hồ sơ hiện hành. Mốc FPS chỉ còn hiệu lực nếu bộ phím vẫn tồn tại. GameLooks thay đổi độc lập sẽ xoay .settings, không thay .previous. Không tự nối lại game từ liên kết cũ khi mục GPU bị hỏng.

# v1.48.0 · Đọc đúng số liệu chuột khi đổi bộ lọc GPU

PlayJournal giữ các mốc của TimingWindow theo thời gian báo cáo video, không đặt lại luồng nhập. Tính p95 từ tối đa 256 mẫu trong 120 giây vừa qua, cần 100 lần ghi chuột hoặc 30 mẫu hàng đợi. Camera dùng chênh lệch từ đầu đoạn. Không có dữ liệu tin cậy thì ẩn số liệu tương ứng.

# v1.47.0 · Chỉ học từ đúng ứng dụng đang chơi

PlayJournal đối chiếu FocusKey đã được SessionPlayback giới hạn trong 5 giây với mã của ứng dụng hiện tại trước khi ghi mẫu. Mẫu chưa xác minh chỉ hiển thị ở cấp luồng. Tách đoạn cả khi quay lại cùng game. Không sửa dữ liệu cũ.

# v1.46.0 · Phục hồi FPS sau nhiều lần máy nóng

WifiRecovery dừng thử cũ khi hạ vì nhiệt. USB có đường phục hồi riêng khi khởi đầu nóng hoặc bị hạ do nhiệt, không lưu nấc trung gian thành trần đã học. Mở lại luồng tạo cửa sổ đo mới. Cho phép thử sau tối đa hai lần hạ do nhiệt trong phiên. Không xóa chặn do lần tăng thất bại.

# v1.45.0 · Lia lại ổn định sau khi dừng chuột

LookFrames dùng nhịp vừa đo trong tối đa một giây để nhận biết đợt mẫu sau khoảng nghỉ, tách dấu nhóm và thời gian ngừng lia. Fine cần bốn khoảng ổn định để tránh nhầm nhóm chuột 125 Hz. Không thay đổi thời điểm gửi hoặc dữ liệu CFG.

# v1.44.1 · Bảo vệ hồ sơ và lựa chọn lưu lịch sử

Profiles ưu tiên tệp chính. Chỉ khi cần sửa mới đọc hai bản dự phòng. SaveOrder tăng qua các lần ghi, dùng thời gian tệp để phân xử bản cũ. Lệnh hoàn tác vẫn đọc .previous. Khi không còn bằng chứng về các lựa chọn lưu lịch sử, yêu cầu người dùng chủ động bật lại.

# Kiến trúc và lý do lựa chọn

## v1.44.0 · Phục hồi Wi-Fi sau khi điện thoại nguội

WifiCeiling.AtStart đánh dấu giới hạn nhiệt khi vào Wi-Fi Auto. Kế hoạch theo game hoặc mạng dùng trần cố định. Current tính lại Plan.Pick từ pin còn hiệu lực khi dưới 40 °C. Wi-Fi thường có thể cần hạ cạnh dài từ 1920 xuống 1600 để tăng FPS trong giới hạn. WifiRecovery vẫn kiểm tra hoạt động, RTT, khung hình và đường phục hồi khi mở lỗi.

## v1.43.0 · Tách độ trễ chuột theo từng đoạn GPU

TimingWindow.Mark và Since đọc riêng phần mới của vòng 256 mẫu. Đánh dấu từ báo cáo đầu mỗi đoạn GPU, không thay đổi bộ đếm Wi-Fi hoặc buộc nhả chuột. Stream và Segment chỉ phân biệt đoạn, vẫn giữ một phiếu theo SessionId.

## v1.42.0 · Auto kiểm tra độ phủ và nhận diện game khi đo

PlayJournal ghi Continuous theo từng đoạn, xác minh từng khoảng, cửa sổ 120 mẫu và mật độ toàn lượt. PlayRun.CompleteWindows dùng chung cho video, chuột và SmartPlayback. Kiểm tra thủ công dùng Session.CheckingPlayback, độc lập bộ đếm 120 giây của tính năng so sánh.

## v1.41.0 · Giữ quãng lia ngắn khi chuột gửi dồn

LookFrames giữ mẫu đầu, ước lượng tạm 1 ms khi thiếu nhịp, ưu tiên dữ liệu gần trong 500 ms và tách bộ tích lũy tạm khỏi nhịp đã đo. Giữ giới hạn bù và ngắt bù khi nhả, bấm hoặc đảo trục. MouseSetup.FirstCompatibleBuild là 1.41.0.

## v1.40.1 · Bảo vệ hồ sơ khi không đọc được tệp

Profiles.Open phân biệt tệp vắng với lỗi truy cập, kể cả nguồn kế thừa Wi-Fi. Khóa ghi theo đích đến khi mở thành công. Bản nháp do ghi lỗi vẫn do ProfileDrafts quản lý. File.Replace giữ .settings khi chỉ đổi tùy chọn, .previous khi đổi bản đồ.

## v1.40.0 · Lịch sử GPU theo từng chế độ hình ảnh

Options.AllowJournal cần cả quyền lịch sử của kết nối và tùy chọn GPU cho BDSharp. PlayJournal tách thư mục USB và Wi-Fi riêng cho GPU. So trạng thái lọc hiệu lực trong RAM để chia đoạn, chỉ lưu chế độ, cường độ và tùy chọn sạch viền cùng thống kê. Không lưu LUID hoặc thông số màu vào lịch sử này. Không nạp các đoạn GPU vào Auto. Bài kiểm tra khung hình giới hạn sai số thời lượng ở mức nhỏ hơn giữa 5% và hai giây.

## v1.39.0 · Phục hồi hình ảnh khi nghỉ chơi

USB lưu các bước giảm hợp lệ của phiên kể cả Auto FPS không học lịch sử. Mỗi lần tăng cần ít nhất 90 mẫu ổn định, đã nhả phím và mở khóa chuột. Tuổi mẫu pin tính từ khi bắt đầu đọc, tối đa 20 giây cho quyết định tăng tải. Wi-Fi chỉ kéo dài khoảng cách giữa hai RTT tốt, không kéo dài hiệu lực bằng chứng mạng xấu và vẫn giới hạn hai lần thử chất lượng.

## v1.38.0 · Đo đúng khoảng chơi và thời gian lia

PlayCheck tách khoảng video và mốc bắt đầu khóa chuột, chỉ nhận thế hệ mới bắt đầu trong mẫu đầu có cấu hình. Không gộp cấu hình thay đổi. PlayJournal dùng thời gian nhận báo cáo và cửa sổ 120 khoảng liên tiếp, 0,5–1,5 giây mỗi khoảng, tổng 114–126 giây. Phiên dài thiếu mốc không huấn luyện Auto.

## v1.37.0 · Lia tâm theo từng trục khi Windows gom tín hiệu

LookFrames ước lượng lại nhịp khi nhận trọn nhóm, chỉ bù trên trục còn di chuyển cùng chiều. Giới hạn 32 mẫu đầu và tối đa 16 mẫu điều chỉnh, bỏ phần bù khi bấm, ngắt hoặc đảo hướng. Fine theo quãng đường, dùng độ dài nhóm để phân biệt khoảng nghỉ. MouseSetup khóa mốc tương thích v1.37.0.

## v1.36.1 · Bảo vệ bản nháp bộ phím

ProfileDrafts giữ đối tượng Preferences của từng thiết bị khi lưu lỗi. Surface chỉ dời mốc hoàn nguyên sau khi WriteCheckpoint thành công. Lưu trực tiếp trong phiên ghi cả nhóm bộ phím. Khi cập nhật phải ghi xong mọi hồ sơ.

## v1.36.0 · Đo nhịp chiếu và độ trễ bốn điểm trong ba phút

Live mang số thứ tự luồng đã có hình đầu tiên và biên nhận báo cáo trước khi qua Dispatcher. PlayCheck kiểm 180 khoảng liên tục, thời lượng 171–189 giây. FrameTrial giữ kết quả khi thời lượng dựng phủ trong ±5%. SessionLatency lưu tối đa 65.536 thời lượng trong RAM. Window dùng hai con trỏ cùng lượt, tách p95/p99 của lia bốn điểm khỏi thống kê gần nhất. Không tăng tần suất ADB cho bài thử này.

## v1.35.0 · So GPU Super Sharp trong cùng điều kiện chơi

PlayConditions kiểm tra điều kiện chung cho LinkComparison và SharpPlayComparison. Tách đủ mẫu (Complete) và đủ điều kiện (Comparable). Dùng đúng hai cửa sổ 120 mẫu. Session.Play dùng lại mốc focus, nhiệt và monitor, đọc Hz có hạn thời gian khi người dùng bắt đầu đo. Từng lần chuyển phiên tạo bộ đo mới.

## v1.34.0 · Khôi phục Wi-Fi từng nấc và tách dữ liệu USB

Options.ForTransport xóa Learned trên bản sao Wi-Fi trước khi áp các giới hạn phiên. WifiGuide.StepUp đi từng nấc. WifiRecovery tách tối đa bốn lần tăng FPS khỏi hai lần thử chất lượng. Session.Play tạo mới MonitorPolicy, StreamWindow và WifiPacing sau mỗi lần mở lại.

## v1.33.0 · Lia tâm ngắn ổn định khi tốc độ chuột thay đổi

LookFrames phát chuyển động ngay và tính lại tốc độ của tối đa 16 bước nhỏ mỗi khi nhận được khoảng thời gian đầu tiên. Phần bù theo quãng X/Y được giới hạn trên từng bước, tối đa 16 báo cáo. OverlayInput kết thúc bù ở biên chuột. MouseSetup lấy mốc 1.33.0.

## v1.32.1 · Phục hồi USB và dọn bản cập nhật nối tiếp

UsbRecovery tách bước giảm hỗn hợp thành hai mức và vẫn giới hạn bitrate. Khi WPF xác nhận, UpdateWorker giữ kế hoạch trong bộ nhớ để kiểm tra giao dịch cũ ngoài luồng giao diện. UpdateRecovery bảo vệ băm đích nối tiếp bằng DPAPI, giữ nguyên kế hoạch hoàn tác ban đầu.

## v1.32.0 · Xem thay đổi khi xuất CFG và lưu kèm JSON

CfgDifferences so sánh giá trị hiệu lực sau khi nhập lại, chỉ hiển thị các trường được chọn. JSON được kiểm tra đọc lại trước khi tạo tệp mới bằng CreateNew. CI dựng solution với engine ghim sau kiểm thử lõi. Kiểm thử WPF có màn hình và GPU vẫn chạy ở máy phát hành.

## v1.31.0 · Kiểm tra thời lượng từng lượt so GPU Super Sharp

SharpPlayComparison dùng mốc nhận log thay cho thời điểm WPF xử lý. Lưu 121 mốc cho 120 mẫu, mỗi khoảng 0,5–1,5 giây. Theo dõi trạng thái bộ lọc đã chuẩn hóa và không trộn thời gian tăng lại độ nét. Phép so 60 mẫu ở Theo dõi vẫn tách riêng.

## v1.30.0 · Phục hồi chất lượng USB và kiểm tra nghẽn Wi-Fi

UsbRecovery lưu tối đa bảy lần hạ liên tiếp, theo đúng cấu hình phát trong phiên. Bitrate sai khác chỉ được chấp nhận với chính cấu hình vừa thử. Nhiệt cao xóa lịch sử này. TimingWindow chốt các khoảng không chồng lấn cho WifiWatch. Cửa sổ phục hồi 30 giây tách biệt.

## v1.29.0 · Ổn định cú lia ngắn khi giữ bắn và ngắm

RawMousePump chuyển số báo cáo của cụm đã có sẵn vào MotionWorker và LookFrames. Chia mỗi lượt giữ khóa thành tối đa 8 báo cáo. Bù có giới hạn trên các bước nhỏ cùng hướng và độ lớn, xóa khi đổi DPI, nghỉ hoặc đảo hướng. Hồ sơ Auto dùng mốc 1.29.0.

## v1.28.1 · Giữ bản cập nhật đã mở thành công

UpdateRecovery ghi xác nhận DPAPI riêng theo giao dịch trước khi WPF báo sẵn sàng, kể cả khi worker cũ có pending.bin. Đường phục hồi từ chối hoàn tác sau xác nhận và đối chiếu cả tệp đã xóa. Xem RELEASE.md.

## v1.28.0 · So sánh FPS, độ trễ và bộ lọc GPU sát hơn

LinkComparison xác nhận 61 mốc đồng hồ đơn điệu cho 60 mẫu. Session đánh dấu số lần ghi ngay khi nhận log. SessionLatency giữ 32.768 thời lượng, không ghi phím hay tọa độ. FilterState.Effective so chiếu trạng thái thực của bộ lọc. CameraDelay tách mốc bấm và phản hồi cho từng clip.

## v1.27.0 · Phục hồi chất lượng lúc nghỉ và loại mẫu trễ đã cũ

TimingWindow dùng đồng hồ đơn điệu, tách mẫu mới khỏi lịch sử. WifiWatch cần hoạt động mới. UsbRecovery lưu tối đa hai mức đã hạ trong phiên, giám sát thử lại và dừng khi lỗi. Không đưa trạng thái USB qua Wi-Fi.

## v1.26.0 · Auto học đúng bộ phím và cảnh báo khi xuất CFG

MouseSetup nhận diện phiên bản xử lý, phím D-pad theo thứ tự, vùng chết, giữ tâm và phím chuyển. Chỉ Auto từ 1.26.0 dùng chung bằng chứng tương thích. CfgPreview tách SettingNotes khỏi Omissions. D-pad nhận BDuongStacksKeepPadCenter khi giá trị JSON đúng kiểu boolean.

## v1.25.0 · Ổn định độ nhạy X và Y khi chuột dồn gói

LookFrames dùng thời gian từ đầu nhóm trước tới đầu nhóm đã hoàn thành, chia theo tổng số báo cáo có trọng số. Không trì hoãn chuyển động hoặc thay dấu thời gian của hàng đợi. Raw và Thi đấu giữ đường xử lý cũ.

## v1.24.1 · Giữ tệp đã sửa khi phục hồi cập nhật

Kiểm tra cùng kế hoạch được bảo vệ ở cả tiến trình chính và phụ. Chỉ sau khi đồng ý mới chuyển xung đột ra ngoài thư mục dọn tự động. Đọc lại băm ngay trước khi thực hiện. Xem RELEASE.md.

## v1.24.0 · Xem rõ phần CFG bị bỏ qua và phục hồi cập nhật

CfgPreview giữ danh sách bỏ qua theo chỉ số gốc, không đọc nội dung lệnh để trình bày. UpdateFiles lập kế hoạch bằng tên tương đối và băm cũ/mới. UpdateRecovery lưu kế hoạch và dấu kiểm tra bộ tệp worker qua DPAPI trước khi đổi tệp. Worker độc lập xác nhận cả danh sách rồi phục hồi theo thứ tự ngược. Chỉ dọn bản sao khi không còn nhật ký chờ. Xem docs/RELEASE.md.

## v1.23.0 · So mức lọc GPU và độ trễ trong cùng khoảng chơi

SessionLatency dùng lại histogram riêng dưới một khóa, lưu tối đa 16.384 thời lượng. Epoch cắt đoạn khi đổi thiết lập. Between chỉ sao chép dưới khóa và sắp xếp sau khi nhả. So mức lọc yêu cầu cùng GPU, viewport và kết nối. RoomToRaise chỉ có quyền hoãn phục hồi, dùng 30 mẫu với p10 ít nhất 90% trần hiện tại và p95 chờ/ghi dưới nửa và một phần tư chu kỳ nếu đủ mẫu.

## v1.22.0 · Auto FPS và so sánh đúng điều kiện chiếu

PlayPolicy so hai tích chéo với dung sai 2% cho kích thước làm tròn. Session lấy HMONITOR và Hz từ cửa sổ phát. FilterState lưu giá trị bộ lọc thực tế trong bộ nhớ. Khi thiếu thông tin game, thao tác lấy lượt cho phép luồng kiểm tra foreground sẵn có chạy trong hai phút. Chỉ giữ mã đối chiếu tạm thời, không lưu định danh vào kết quả.

## v1.21.0 · Giữ quãng lia khi dồn chuột và nghẽn đường gửi

MovePressure kiểm tra khoảng cách đến điểm cuối đã giữ theo lưới tọa độ scrcpy ở cả hai mức nghẽn. LookFrames dùng khoảng giữa đầu hai nhóm chia số báo cáo nhóm trước, tối đa 64 báo cáo, khi đủ căn cứ. Nhóm đầu chưa biết nhịp. Mốc đo socket không qua bộ ước lượng.

## v1.20.1 · Đo đúng nhịp lia và đối chiếu từng video

SessionLatency theo dõi bốn khâu riêng từ mốc đổi cấu hình. Dữ liệu tới muộn có mốc chuột cũ chỉ tính vào toàn phiên. CameraDelay kiểm tra cặp chỉ số khung theo từng clip, cho phép hai lần bấm khác nhau có cùng độ trễ.

## v1.20.0 · Đối chiếu độ trễ từ bấm đến hình

CameraDelay xử lý hai dãy số khung độc lập, không đọc tệp hoặc theo dõi đầu vào. Chỉ tính chênh lệch khi cả hai dãy hợp lệ, cùng FPS quay, đủ 30 mẫu và người dùng đã xác nhận điều kiện. Sửa số liệu hủy xác nhận. Báo chênh lệch B trừ A của từng phân vị, p99 chỉ khi cả hai có ít nhất 100 mẫu. Ngưỡng hai khung quay hạn chế diễn giải quá mức khi tốc độ thu thấp. Không dùng kết quả để đổi cấu hình.

SessionStats.FourTouches xử lý số liệu phía PC cho đúng kết nối được bật ở Theo dõi. Giữ riêng khứ hồi ADB và quan sát từ camera ngoài. Không cộng phân vị các khâu để tạo tổng. Xem [thử thiết bị](DEVICE-TEST.md) và [chi phí thống kê](INPUT-PERFORMANCE.md).

## v1.19.0 · Giảm việc chờ khi gửi điều khiển qua USB và Wi-Fi

TouchLink có một luồng tiêu thụ kênh, không chạy phần tiếp tục ghi trên luồng nhận chuột. Thử TryRead trước WaitToReadAsync. Xử lý tối đa số mục có sẵn khi bắt đầu lượt ghi, dừng tại biên điều khiển hoặc dung lượng bộ đệm. Dữ liệu mới được đọc ngay ở lượt sau. SessionLatency duy trì tổng theo từng khối 64 ô để bỏ qua các khối trước phân vị, giữ nguyên độ phân giải và giá trị lớn nhất.

## v1.18.0 · Giữ đúng điểm ngắm trước khi bắn và nhả

TouchLink chỉ xem trước gói kế tiếp qua TryPeek. Khi cùng kích thước và nút bắn, chuột hoặc thao tác nhả đang chờ, MovePressure.BeforeQueuedButton chỉ giảm đoạn MOVE thẳng cùng ID có tuổi ít nhất một nhịp 120 Hz, hoặc 240 Hz khi nghẽn kéo dài. Giữ hai đầu và giới hạn bước mới tối đa 24 pixel. Gói có nút nằm cuối vẫn kết thúc lượt ghi. Không đọc vượt nút. Gói chứa cả lia và nút đã quá một nhịp 60 Hz cũng có thể giảm khi không còn gói sau.

## v1.17.0 · Gửi chuyển động đã đến hạn ngay trên luồng chuột

FrameCadence.TryTick cho phép một lượt tiêu thụ nhịp đã đến hạn. Sau một nhóm Raw Input có sẵn, khi luồng độc lập vẫn sở hữu InputGate, LookClock.TryDispatchPending dùng cùng mốc với hẹn giờ. Callback cũ chỉ đặt lại lịch nếu có chuyển động mới. Kiểm tra focus và nhả phím vẫn qua Overlay. Không chờ gom mẫu, không bật đường này khi còn đuôi lọc.

## v1.16.1 · Cấu hình hiệu lực

Khi mở phiên, kiểm tra lại Hz để loại gợi ý Auto đã cũ. Hồ sơ và trần đặt tay vẫn được giữ. Đối chiếu lịch sử USB theo cấu hình sau khi áp dụng chế độ USB và Super Sharp. Bảng A/B đọc Hz khi bấm lấy mẫu. Trên Wi-Fi, sau khi duyệt 240 Hz, độ trễ lia thường có quyền hủy nhịp đã học dù không có mẫu ngắm mới. Xem [điều kiện hồi quy](QUALITY.md).

## Đường đi của thao tác và khung hình từ v1.8.0

- FPS nhanh từ CFG gọi QuickCfgFps trên bản sao. Đọc XY, ghép hai điểm chuột, bỏ chờ của D-pad và chọn Adaptive. Khi dùng Custom, AxisResponse áp dụng riêng hai đường cong theo vận tốc sau khi người dùng nhập số đo. Không suy diễn Tweaks từ CFG.
- LookFrames giữ thời gian gói, phần lẻ và hướng đổi. Bộ nhận Raw Input có thể chuyển ngay nhịp đã đến hạn. Camera Adaptive chọn chỗ đặt tiếp dựa trên quãng lia trước theo từng trục. Không dời các ngón đang giữ. MovePressure chỉ rút gọn MOVE thẳng hàng trước nhấn nhả khi nghẽn. ReserveCombat chỉ giới hạn nhóm phụ nếu bộ điều khiển có đủ vai trò.
- Session giữ một CableFrameGuard cho phiên. Thay luồng hoặc kích thước chỉ xóa cửa sổ mẫu. Khi thử mức nhẹ hơn, ghi nhớ Plan để phục hồi nếu khởi động thất bại, kể cả khi mã hóa hoặc âm thanh khác mặc định. Thử tối đa một lần, ưu tiên bảo vệ nhiệt và không ghi tùy chọn mới.
- WifiPacing yêu cầu RTT xấu cùng mất khung, tách riêng với USB. WifiRecovery theo dõi mức trước và mức đang thử. SharpCadence và SharpBudget chỉ dùng thời gian cục bộ. Tất cả chạy trên thống kê sẵn có, không tạo luồng đo hoặc báo cáo mới.

v1.0.1–v1.4.0 · CfgControls giữ thông số nguồn đã giới hạn. ApplyCfgControls và GroupCfgTaps chỉ chuyển khi người dùng chọn trên bản xem trước. AimKeys kiểm tra xung đột với UsesControl, còn Uses và PlaybackIndex dành sẵn các phím mới. Overlay xử lý phím khóa, Surface xử lý nhấn nhả, gõ chữ, tạm thả và ngắm bật tắt. Khi đã khóa, RouteFree chuyển chuyển động đến đúng ngón nhìn tự do. Không đưa thư viện WPF vào Core.

CameraMode.Existing duy trì cách cũ. Ba cách đặt lại mới giữ phần lẻ điểm ảnh và góc đổi hướng kể cả đường cong riêng. Chờ, kéo ban đầu và đổi hướng D-pad dùng cùng vòng Advance và cùng ID. LookArea loại vùng bán kính lớn nhất của hai phím đổi tốc độ. Trình sửa độc lập và lúc chiếu dùng chung Surface, GroupEditor và ToolsPanel. Thay đổi JSON phải qua CheckBindings và hỗ trợ đọc các bộ phím cũ.

v1.0.0 · SessionReview đọc các mốc có sẵn theo từng phiên. Build là trường tùy chọn trong PlayRun. Giữ định dạng dữ liệu cũ, lưu cục bộ khi được chọn. Tham số -Prerelease của script chỉ ảnh hưởng trạng thái GitHub, không đổi kênh ứng dụng.

v0.105.0 · ToolbarIdle chạy trong Overlay.Follow có sẵn, không tạo bộ đếm hay hook chuột mới. Giữ thanh khi đang trỏ lên công cụ, gõ, chỉnh phím hoặc xem chi tiết. Lối tắt ở chân cửa sổ tái sử dụng PlayCheck.

v0.104.0 · LongPlayAdvice chọn hai SessionId độc lập, cùng mẫu điện thoại, màn hình, video, bộ phím, nhịp và ít nhất 100 mẫu bốn điểm. USB giữ phạm vi 30 ngày, Wi-Fi theo mạng trong bảy ngày, chỉ xét dữ liệu được phép dùng. Không đo nền.

v0.103.0 · Grade.hlsl dùng lại khoảng sáng cho vùng sáng phẳng. Mẫu nền sáng và tâm ngắm có đối chứng chính xác cả NIS và Lite. SharpCostBoard tách mẫu thủ công, PlayReference phiên bản 5 cho CleanEdges.

v0.102.0 · WifiPacing đếm hỗn hợp từ hai khung bị bỏ đến dưới 5% tổng số khung ở hai khoảng mười mẫu, yêu cầu dữ liệu máy và RTT. Khi 120 FPS, CleanRecovery cần 12 mẫu tốt trước khi cho nâng. Không thay giao thức scrcpy.

v0.101.0 · TouchLink cho ghép gói USB nhanh khi có ít nhất hai dấu hiệu tắc và MOVE bốn điểm đã chờ một nhịp 240 Hz. MouseSetup Pipeline 15. FrameTrial chỉ thu tối đa 65.536 khoảng dựng khi yêu cầu. Lỗi số thứ tự, đổi kích thước hoặc mất mốc làm kết quả mất hiệu lực.

v0.100.0 · LookFrames bảo toàn đoạn rẽ khi độ lớn tích có hướng ít nhất gấp đôi tích vô hướng dương, kể cả gói tách nhỏ. Không chờ thêm nhịp. MouseSetup chuyển sang Pipeline 14. ComboBox nâng cao giữ nguyên enum trong bộ phím.

v0.99.1 · PlayCheck nhận tối đa 180 báo cáo FPS trên luồng UI, đặt lại khi đổi nguồn, giải mã, chế độ lọc, mở trình chỉnh phím, đo cửa sổ, đứt nhịp hoặc ba mẫu tĩnh. Độ trễ và chi phí GPU hiện riêng theo dữ liệu gần nhất trong phiên.

v0.99.0 · Grade.hlsl dùng lại khoảng sáng cục bộ. SharpCadence đếm khung dựng chậm theo hai khoảng rời và SharpBudget kiểm tra thêm thời gian bộ lọc. SharpPlayComparison chỉ tồn tại khi chọn đo trong phiên. SharpCostBoard hiển thị chênh lệch so với hai lượt Gốc trong cùng bối cảnh. Xem docs/GPU.md.

v0.98.0 · WifiPacing.SmallLoss cần 8/10 mẫu mất hai khung ở cả hai nửa, mỗi mẫu 110–125 khung, khứ hồi xấu liên tiếp và có số đo tải PC. Yêu cầu mất tiếp ở mẫu hiện tại. Lịch sử Wi-Fi dùng PlayJournal.Wireless riêng theo LinkKey đã băm, kiểm tra lại mạng lúc đọc ứng dụng và lúc lưu. Không chuyển vào đường học tự động của USB. Giữ scrcpy chính thức, đổi bitrate trực tiếp vẫn ở phòng thử.

v0.97.0 · LookFrames chỉ nhớ góc trong một lần Flush, yêu cầu quãng đủ lớn theo DPI. Không thêm nhịp đợi hoặc thêm ngón. MouseSetup dùng Pipeline 13. RawMousePump giữ từng mẫu và thời điểm, chuyển gói đầu ngay và chia hàng chờ sẵn có thành nhóm tối đa tám gói dưới InputGate.

v0.96.1 · WifiRest lấy trạng thái giữ phím, mẫu chờ và dấu thời gian dưới InputGate. WifiProbeSchedule tính một khoảng yên ba giây từ lúc đủ điều kiện và đặt lại nếu có chuyển động dù chưa đổi pixel. Giữ giới hạn 30 giây sau khi kết thúc hoặc hủy.

v0.96.0 · SessionLatency tách phân vị ScopedMotion theo đoạn PlayJournal. MousePolicy kiểm tra thêm p95 và p99 bốn điểm. PlayEvidence chỉ gợi ý từ các phiên độc lập trong 30 ngày khớp cấu hình USB. Bảng kết quả được xóa khi dữ liệu không còn hợp lệ. Chỉ lưu thống kê theo tùy chọn lịch sử chơi.

v0.95.0 · Grade.hlsl tái sử dụng bốn điểm lân cận, không thêm khung lịch sử. SharpBudget xác nhận ba đợt lọc cỡ nguồn tốn ít nhất 1,5 ms kèm khung bỏ. SharpCostBoard chỉ so cùng bối cảnh. Mốc đo bật hạn chế viền được tách phiên bản.

v0.94.0 · WifiPacing yêu cầu hai cửa sổ tám mẫu, RTT xấu lặp lại và PC còn dư tải để hạ nhẹ bitrate. TransportPair chỉ giữ kết quả tạm trong bộ nhớ, so cùng game và mẫu máy. Thử đổi bitrate trực tiếp vẫn nằm riêng trong Experiments, chưa phát hành máy chủ thử nghiệm.

v0.93.0 · TouchEngine cập nhật điểm thực trước khi bỏ MOVE lia trùng pixel. Chỉ Mượt dùng tích phân đường chuyển hệ số cho tối đa một nhịp. AimTrial cho phép so hai cấu hình và trạng thái sau chuyển ngắm. Giữ định dạng bộ phím cũ, đổi phiên bản dữ liệu đo chuột.

v0.92.1 · CombatDrill theo dõi ID cần, bắn, ngắm và đòi hỏi chuyển động trong ScopedCombat trước và sau đổi hướng. Bài tập thụ động, không tự gửi phím. Bản đồ không ghép đôi vẫn dùng 6 bước.

v0.92.0 · PlayReview yêu cầu ba lượt đối chiếu được và đủ mẫu dựng. Ngưỡng dư địa xét thêm p10 từ 112, bỏ dưới 0,5% và không có ba khung chậm liên tiếp. Ưu tiên hình gốc nếu cả hai đối chứng đạt và lượt lọc hụt. Giữ cơ chế từ chối số đo cũ, lưu và hoàn tác theo game. Không thêm tự đo nền.

v0.91.0 · Grade.hlsl dùng khoảng cách từ độ sáng tâm tới miền bốn điểm bên cạnh, chỉ giảm phần bù nét, không tạo bộ đệm khung. Tách lịch sử CleanEdges. SharpBudget làm mới cửa sổ chi phí khi đổi Lite hoặc bảo vệ, kể cả khi cùng mã trạng thái. ScaleRecovery xét thêm LongestRun.

v0.90.0 · WifiMode.CompetitiveHd thêm cuối danh sách, ở 90 FPS dùng 14 Mbps. MovePressure.Wifi xét tuổi gói mới nhất trước khi gộp điểm. Giữ biên nhấn nhả và không gộp lẫn ngón. Thử đổi bitrate trong scrcpy có hoàn trả khi dừng sớm hoặc gặp lỗi ghi, chỉ chạy ở phòng thử riêng.

v0.89.0 · LookFrames dành ít nhất một bước cho từng đoạn, ưu tiên tránh cắt chuyển động ở biên rồi chia phần còn lại cho đoạn dài. Không thay ngón di chuyển, bắn hoặc ngắm. AimTrial tính tổng chênh lệch điểm ảnh qua Contact.Pixel, bỏ qua khoảng UP đến DOWN. Màn hình mẫu cao 1080 px.

v0.88.1 · LookFrames giới hạn phần để lại ở nửa đơn vị đầu vào mỗi trục sau khi áp dụng hệ số. Khi đổi hướng, cộng hết phần dư vào chuyển động mới. MouseSetup tách số đo của hai chế độ này khỏi phiên bản trước.

v0.88.0 · PlayOptimization.Meets120 dùng chung ngưỡng hiển thị và đề xuất, yêu cầu hai đối chứng cùng cấu hình. PlayProposal tách mức thử và mức đề xuất theo đường truyền. Bảng ẩn khi hủy, đổi hồ sơ hoặc áp dụng. Kiểm tra lại đầu vào, GPU, màn hình và mạng trước khi lưu.

v0.87.0 · Grade.hlsl dùng lại mức luma cục bộ, không thêm lượt lọc hay lịch sử khung. SharpBudget dùng lại p95 tới khi có mẫu mới hoặc reset. Sau khi ScaleRecovery cho phép thử lại, SharpControl tăng từ 65% tới mức đặt trong 480 ms, thao tác tay có ưu tiên.

v0.86.0 · WifiRecovery giữ cấu hình dự phòng theo phiên, chặn thử lại mức thất bại và giới hạn lần tăng thứ hai ở bitrate. WifiPacing ngắt chuỗi mất khung khi shader chiếm từ 18% ngân sách. MovePressure giữ điểm cuối mới nhất. Thử nghiệm MediaCodec tách biệt kiểm tra thêm khoảng PTS.

v0.85.0 · LookFrames giữ các đoạn đổi hướng ở Smooth và xử lý phần dư riêng từng trục. Chỉ Smooth đổi mã nhận diện nhịp sang 9. CombatHud lấy mẫu dưới khóa không chặn, AimTrace chỉ giữ 12 vị trí ngón lia cùng ID tối đa đến lúc dừng 400 ms. Trang HTML ngoại tuyến không tác động tới phần mềm khi chơi.

v0.84.1 · WifiProbeSchedule dùng thời gian đơn điệu và dấu hoạt động kênh điều khiển. Yêu cầu ba giây liên tục đủ điều kiện sau khi Overlay báo nghỉ. Chặn đo lặp khi đổi luồng trong cùng Session. Kiểm thử nhả chuột khi đổi cửa sổ và xoay máy.

v0.84.0 · PlayReference lưu tối đa 8 mốc mỗi game sau khi người dùng chọn lưu và Áp dụng. Khóa so sánh gắn với GPU, điện thoại, đường truyền, cấu hình chuột và video. Không dùng mốc để tự đổi thiết lập. Kiểm tra lại tần số màn hình trước khi lưu.

v0.83.0 · Grade.hlsl giới hạn tăng nét vượt biên cục bộ theo độ tương phản. Lite giữ bốn mẫu lân cận. SharpCostBoard phân tách thiết bị, GPU, game, trần FPS, kích thước và trạng thái phóng nét. Dữ liệu chỉ nằm trong bộ nhớ.

v0.82.0 · WifiPacing theo dõi thêm chuỗi 12 mẫu nhẹ tại trần 120 kèm hai RTT xấu, kiểm tra tải PC và thời gian. WifiSignals tách tổng bốn điểm và từng khâu. Thí nghiệm riêng ghi nhận cả mức giảm và hồi phục của thông lượng thực trên mẫu thử.

v0.81.0 · LookFrames chia ngân sách tối đa 32 bước theo tỉ lệ vùng chạm trên từng trục. Một lần đọc đồng hồ cho cả ADS và bắn trong một đợt. Calibration.Turn tích phân quãng Fine thực trước khi nhân hệ số góc. MouseSetup phiên bản 8.

v0.80.1 · Programs dùng chung tối đa ba shader, sampler và trọng số bất biến theo device D3D11. Khung gốc đầu tiên hủy Frame và truy vấn, khung gốc thứ hai nhả Programs. Dọn ngay khi lỗi hoặc đóng phiên.

v0.80.0 · PlayOptimization tạo Options tạm, tách số đo hình, mô phỏng chuột và lịch sử USB. CompareSharpening dùng lại đối chứng và kiểm tra nhiệt cuối. Proposal gắn với thiết bị, game, GPU, thiết lập và dấu vết bộ phím. Restore khôi phục có chọn lọc khi hoàn tác.

v0.79.0 · bdGrade giới hạn phần tăng độ sáng theo bốn điểm lân cận NV12, tương phản và kích thước nguồn. Lite truyền sẵn biên độ. Nửa gốc đi qua trước bộ lọc. SharpModes giữ thiết lập video và GPU khi chọn nhanh.

v0.78.0 · WifiPacing kiểm tra thêm cửa sổ 10 mẫu. MovePressure so pixel sau lượng tử hóa trên cùng ngón. Thử nghiệm MediaCodec nằm ngoài ứng dụng và server chính thức.

v0.77.0 · LookFrames dùng tích phân theo quãng chuột, đặt lại sau 40 ms hoặc đảo từ 135 độ. Tối đa 32 bước chia theo độ dài. Calibration và CombatCalibration dùng cùng hàm quãng đường. MouseSetup chuyển sang phiên bản 7.

v0.76.1 · Frame thay cặp view NV12 cùng lúc. GraphicsAdapter.ForTrial đối chiếu card đã đo và chọn tạm cho phiên chơi. Bỏ kết quả Auto thiếu định danh, không ghi đè lựa chọn chung.

v0.76.0 · WifiExperiment gắn hồ sơ với game, thiết bị và mã mạng cục bộ. WifiTrial yêu cầu hai lượt đối chứng khớp GPU, cửa sổ và video. So p10, khung bỏ, RTT và nhịp dựng p99. Xác minh lại khi lưu, khi mở phiên và thử lại cấu hình gốc nếu khởi động lỗi. Tạo truy vấn đo shader từ khung thứ tám của mỗi đầu ra.

v0.75.0 · WifiAim chỉ giữ số liệu ở phiên chiếu, cần ba đợt đủ dữ liệu trước khi thử tăng nhịp. TouchLink chỉ gom các nhóm MOVE cũ cùng ngón và cùng ngữ cảnh khi nghẽn, bảo toàn thứ tự nút. Thử mô phỏng độ trễ hàng đợi 2–100 ms độc lập với đo trên điện thoại.

v0.74.0 · BDSharp dùng chung luồng dựng, không lưu khung trước. Lite chạy shader năm điểm ở kích thước nguồn. Cờ Lite và giảm khuếch đại nhiễu nằm tại byte 3144 và 3148. SharpBudget chỉ dựa vào số đo shader hợp lệ và tách Lite khỏi cơ chế khôi phục phóng nét.

v0.73.0 · Options.ForPlay chỉ tạo cấu hình tạm trên Wi-Fi Auto đủ điều kiện. WifiProfiles chọn trần chất lượng và bậc giảm tải, không nâng chất lượng quá lựa chọn khi đo trước. Giao thức scrcpy 5.1 yêu cầu mở lại video khi đổi bitrate, nên phiên chờ qua khoảng nghỉ thao tác, ngoại trừ bảo vệ nhiệt.

v0.72.1 · WifiWatch đếm mẫu mới riêng ở hàng đợi và đường ghi. Echo so mốc hoạt động từng lượt, hủy và loại kết quả dở. WifiSignals chỉ đọc số liệu sẵn có. Verify kiểm tra liên kết Direct3D sau khi bỏ lọc và ghi số handle khi thử tải.

v0.72.0 · UsbPlayback gắn một thay đổi đã đo vào SharpLook theo thiết bị và game. Phiên USB Auto 1600 px dùng trần 90 hoặc 120 FPS, so thêm tối đa hai cặp 15 giây ở kích thước cửa sổ cố định, cùng GPU và bộ lọc. Không gửi điều khiển khi đo. Session giữ kế hoạch gốc để thử lại nếu cấu hình USB lỗi. Không thay đổi Wi-Fi.

v0.71.0 · LookFrames xử lý tối đa bảy đỉnh trong một nhịp với tổng ngân sách 32 bước. Adaptive chỉ gộp phần dư nếu không triệt tiêu chiều đảo. TouchEngine giữ phần lẻ pixel trên cả hai trục khi đặt lại điểm lia ở chế độ Adaptive và Precision. AimTrial cho phép so nhịp mà không sửa bộ phím.

v0.70.0 · BDSharp đọc LUID của thiết bị sở hữu bề mặt D3D11 vào byte 3136, sau vòng 256 mẫu. ScaleRecovery xét nhịp khung p95 và p99, chi phí shader, thời gian xử lý, nhiệt độ, tải điều khiển và trạng thái bộ lọc, chỉ khôi phục phóng nét khi đang giảm mức.

v0.69.0 · Options.ForPlay tạo bản tạm cho USB, giữ nguyên thiết lập tay và đường Wi-Fi. MovePressure.ScopedUsb chỉ gộp MOVE cùng ngón đã trễ ít nhất một nhịp 240 Hz khi còn hàng chờ.

v0.68.1 · TouchLink chỉ lưu mốc thời gian hoạt động. Echo kiểm tra thay đổi trước mỗi lần ghi và khi hoàn tất. Phiên hủy phép đo đang chờ nếu bận, mở trình sửa, ẩn cửa sổ hoặc tắt đo. LatencyAdvice tách từng công đoạn và ưu tiên nhiệt độ.

v0.68.0 · GameLink chỉ đề xuất giới hạn bitrate cho Wi-Fi sau lượt bổ sung cùng thiết bị, GPU, độ phân giải, codec, nhịp khung và game. Chỉ tác động lúc khởi động phiên Auto có Super Sharp phù hợp, không tăng bitrate, hết hạn sau bảy ngày. Lưu chung bản chụp SharpLook để hoàn tác nguyên tử. ShooterProfile.Verify chỉ chạy cục bộ. Xem docs/GPU.md.

v0.67.0 · LookFrames giữ đỉnh đảo hướng của cả Raw và Precision trong cùng nhịp. Khi hai trục cùng đổi hướng, ưu tiên cực trị mới nhất. Thử cả hai trục, DPI và nhịp xử lý. AimTrial mô phỏng đồng thời bốn ngón với mẫu lia chậm và vẩy nhanh. Luôn quy đổi quãng đường hiệu chỉnh ngang về 360°.

v0.66.0 · MovePressure.Burst hoạt động trên luồng ghi Wi-Fi, cần hai lần ghi có hàng đợi và dấu hiệu chậm cách nhau tối đa 80 ms. Chỉ rút phần thẳng của các MOVE cùng ngón đã chờ từ 4,17 ms. WifiPacing có thể giảm một bậc bitrate khi vừa có đợt đo xấu trong 20 giây, áp lực ghi và năm mẫu bỏ khung liên tiếp. Các bước hạ kích thước và trần FPS vẫn cần hai đợt xác nhận. Thêm mốc cạnh dài 1600 trước 1280 cho Auto 120.

v0.65.0 · VideoReading.CompareAdapters kiểm tra cùng cảnh qua hai lượt đối chứng, cùng chế độ, kích thước, bộ giải mã và LUID đúng từng lượt. So p10, FPS, tỷ lệ bỏ, p95/p99 và thời gian CPU. Không tự đổi GPU. SharpBudget xét 48 mẫu gần nhất và không lấy dao động mạng làm lý do tắt phóng nét. Xem docs/GPU.md.

v0.64.1 · Giữ cặp mốc Raw và At của cùng gói ScopedShot sớm nhất trong lần ghi. Không cộng các phân vị hoặc suy ra trễ trên Android. CombatEndurance kiểm tra một giờ thời gian giả lập ở 120 Hz với 10.800 lần nhả toàn bộ.

Từ v0.63.0 trang chia sẻ BDSharp rộng 4096 byte. Tại byte 52 là số thứ tự khung mới nhất. Từ byte 64 có 256 bản ghi gồm ba Int32 mỗi bản ghi, lần lượt là số thứ tự, khoảng cách giữa hai lần dựng xong và thời gian từ chuẩn bị texture đến khi hàm dựng trả về, tính bằng µs. Byte 4092 điều khiển đo trong lượt đối chứng tắt lọc. Chỉ ghi khi áp dụng khung video mới, bỏ lần vẽ lại do đổi kích thước. Không chờ GPU, không đọc lại điểm ảnh. Kiểm thứ tự trước và sau khi đọc để loại bản ghi dở. Đổi chế độ, cỡ ảnh, tràn vòng hoặc dừng lâu sẽ bỏ chuỗi cũ.

Trong phiên Wi-Fi, gói chỉ gồm chuyển động lia khi đi, bắn, ngắm đồng thời có thể giảm bước thẳng ở độ sâu 2–3 gói nếu đã chờ trên 8,33 ms. Không rút gọn gói bấm nhả, đổi ID hay đảo hướng. Từ 4 gói áp dụng cơ chế giảm tải cũ. Không gộp đường USB với Wi-Fi.

Từ v0.61.0, GraphicsDevices đọc DXGI_ADAPTER_DESC1 trên Windows x64. Lưu mã phần cứng và LUID riêng cho hồ sơ điện thoại. Chỉ khôi phục bằng mã phần cứng nếu duy nhất. Truyền LUID qua biến môi trường BD_DXGI_LUID của BDSharp. Direct3D trả LUID thực ở byte 56 của trang chia sẻ. scripts/player-sdl.ps1 dùng CMake và Ninja đã ghim SHA-256 để dựng SDL tĩnh riêng từ bản nguồn đã kiểm tra. Không đổi tệp gốc của scrcpy. Bài kiểm tra đồ họa phải liên kết cùng bản SDL và xác nhận đúng GPU trong phiên tích hợp.

Từ v0.58.0 thứ tự sáu trang là Kết nối, Hình và tiếng, GPU Super Sharp, Bộ phím, Theo dõi, Hướng dẫn. Thay đổi điều hướng phải kiểm cả phím tắt, mốc SelectedIndex và TitleBarSmoke. Menu GPU dùng ảnh mẫu Landscape của ứng dụng. Chỉnh ảnh thực chỉ chạy trên máy khách BDSharp. Khi chọn bộ lọc, ForSharpPlayback chỉ ép Integrated và Hardware trong bản sao cho phiên. Mọi thay đổi chế độ phát gốc áp dụng từ phiên kế tiếp.

Native/Grade.hlsl dùng b1, sau NIS và trước khi ghi texture. Giá trị trung tính đi thẳng qua. Các Int32 offset 20–40 trong vùng nhớ phiên chứa tương phản, bão hòa, sáng, vùng tối, sắc ấm, gamma. Offset 44 là phần trăm bề rộng gốc khi xem chia đôi. Offset 48 bằng 1 để tắt phóng nét. Thay đổi thông số chỉ cập nhật bộ đệm hằng. Tắt nhanh bỏ dispatch và nhả texture ở khung kế tiếp. Core/SharpBudget.cs dùng tín hiệu SharpGuard và tối đa 48 mẫu gần nhất. Mất mẫu qua 0,8 giây xóa số đo hiển thị. Bộ so sánh chủ động giữ tham số trong từng lượt, độc lập bảo vệ phiên chơi.

v0.57.0 bổ sung thông tin vào bộ nhớ phiên tại các offset 8, 12 và 16 lần lượt là thời gian shader theo µs, số thứ tự mẫu và kích thước đích ghép hai số 16 bit. Native/Meter.h chỉ có một bộ truy vấn đang chờ, lấy kết quả với DONOTFLUSH. SharpGuard dùng đồng hồ đơn điệu, bỏ số đo trùng. Trong bài thử chủ động, SharpControl.SampleTrial bỏ giây đầu và lấy p95 khi có ít nhất 20 mẫu mới. Đọc [GPU](GPU.md) để phân biệt thời gian shader, khung hiển thị và phản hồi điều khiển.

v0.56.0 dùng bộ nhớ dùng chung 64 byte riêng cho mỗi phiên Windows, tên ngẫu nhiên chuyển qua môi trường của BDSharp. Byte 0 chứa mức 0–100, byte 4 chứa trạng thái renderer, mỗi giá trị là Int32. Tắt tại thanh công cụ bỏ qua dispatch ngay trên khung tiếp theo, giữ nguyên phiên video và phím. Tắt trong thiết lập sẽ không mở BDSharp ở phiên sau. Chọn NVScaler thay NVSharpen nếu khung đích từ 1 đến 2 lần từng chiều với tối đa 8.294.400 điểm ảnh. Chờ kích thước ổn định 160 ms trước khi đổi texture. Không lưu mức mạng và FPS học từ phiên có thể bật tắt làm nét.

Từ v0.55.0, Super Sharp là tùy chọn chỉ trên PC. Khi tắt, Session dùng nguyên scrcpy.exe. Khi bật ở chế độ tương thích, BDSharp.exe dùng cùng DLL và server 5.1. Điểm nối screen.c gọi Native/Sharp.cpp ngay trước SDL_RenderTexture, lấy hai mặt phẳng NV12 làm đầu vào shader và đưa kết quả vào cùng lượt trình bày. Bộ lọc không đọc ngược khung hình, không tạo hàng đợi mạng hay can thiệp lớp phím. Lỗi khởi tạo, màu chưa hỗ trợ hoặc renderer khác đi đường gốc. Phiên làm nét không ghi lịch sử học video chung.

## v0.54.0 · Chơi FPS ngay khi kết nối

QuickPlay tạo Preferences trong phiên và xác minh điều khiển trước khi bắt đầu. Không đổi lựa chọn, cài đặt video, tùy chọn lịch sử, liên kết hay bản hoàn tác gốc. Giữ thay đổi đã bấm Lưu và mức Wi-Fi học được khi bật đo. LivePanel vẫn nhả chạm khi đổi ứng dụng và cho đổi bộ thủ công. Xem docs/QUALITY.md về ca mạng mô phỏng, CFG, video đối chứng và thử máy thật.

## v0.53.0 · Thử video trên Wi-Fi và USB

VideoTrial và VideoReading giữ cùng trần, kích thước, bitrate, loại mẫu thiếu chuyển động, kiểm tra biến động RTT và ưu tiên đệm thấp. Diagnostics dùng Direct3D 11, chỉ đọc, tối đa bảy lượt theo yêu cầu. WindowPulse chỉ lấy mốc thời gian từ cửa sổ thuộc tiến trình đang thử. [Lệnh điều khiển scrcpy 5.1](https://github.com/Genymobile/scrcpy/blob/v5.1/app/src/control_msg.h) có reset video, chưa có lệnh đổi bitrate. [SurfaceEncoder](https://github.com/Genymobile/scrcpy/blob/v5.1/server/src/main/java/com/genymobile/scrcpy/video/SurfaceEncoder.java) lấy bitrate từ tùy chọn khởi tạo. Giữ điều kiện nghỉ tay và mở khóa trước khi điều chỉnh bằng cách mở lại luồng.

## v0.52.0 · Khóa chuột nhanh và kiểm tra sáu điểm chạm

RawMousePump chuẩn bị cửa sổ trống trước khi khóa, chỉ đăng ký nhận chuột lúc khóa, không chờ 200 ms trên UI. Mỗi lượt dùng bộ nhận mới, dự phòng bằng cửa sổ chiếu. MouseSetup pipeline 6. CombatEndurance mô phỏng 40 tổ hợp tốc độ chuột, nhịp gửi và vai trò, giữ thêm Space và C. Không tự đổi bộ phím đang lưu.

## v0.51.0 · Chọn chất lượng theo mạng Wi-Fi

WifiStart đo tối đa 8 giây. WifiGuide lấy mức thận trọng hơn của hai đợt ADB. Chỉ thử mức cao nhất khi đã có lịch sử ổn định, pin dưới 40 °C và đủ độ phân giải. Lưu tối đa 4 mức qua khóa băm hồ sơ mạng Windows và điện thoại sau ít nhất 90 mẫu ổn định. Bỏ qua dữ liệu quá 14 ngày hoặc nhiều mạng. Không lưu tên mạng. Cảnh báo gửi chậm cần 3 cửa sổ có số đo mới kèm mất khung. Phục hồi tối đa một bước mỗi phiên sau hai đợt tốt, khi đủ mẫu, rảnh tay và đã mở khóa.

## v0.50.1 · Giữ trần 120 FPS khi giảm tải Wi-Fi

Overlay.InputIdle tách khỏi Busy. Cho phép một ngón Look đứng yên, cấm đo khi đang giữ phím, gõ, chỉnh, có cử chỉ hoặc đang lia. Giữ nguyên hàng rào mở lại video. Với trần 120 cố định chỉ thay bitrate tự động đến sàn 14 Mbps. UpgradeReplay kiểm tra trùng và in mã băm tên tương đối nếu lệch.

## v0.50.0 · So sánh Wi-Fi với USB trong phiên chơi

LinkComparison so khớp khóa băm thiết bị và game trong RAM tại thời điểm người dùng bấm, kích thước, Plan, bộ giải mã, hiển thị và nhiệt. Không lấy mẫu khi luồng đứt, đang sửa hoặc đo cửa sổ. Đối chiếu ScopedMotion cả phiên cần cùng cấu hình chuột, nhịp xử lý và tối thiểu 30 lượt. CSV tách Wi-Fi, USB, độ tuổi và dao động. Không tạo báo cáo nền. Xem docs/QUALITY.md về kiểm thử thủ công.

## v0.49.0 · Hiệu chỉnh ngắm và bắn theo từng trục

CombatCalibration tính trung vị ba số đo cùng trạng thái, giới hạn độ trải 10%, bảo toàn trục còn lại, xét DPI và hệ số ADS đã nhân vào ngắm + bắn. Dùng MousePreset, VerticalGains và PreviousMouse có sẵn. Từ chối sai tỷ lệ hoặc ngoài khoảng hỗ trợ. Đây là ước tính cần kiểm chứng trong game, nhất là khi bật tăng tốc.

## v0.48.0 · Chạy, bắn, ngắm và lia đồng thời

ScopedMotion trong SessionLatency và CSV chỉ tính khi có tiếp xúc ngắm độc lập, cần, bắn và lia. Đo ở PC. Không suy ra thời gian game hiển thị. Chỉ rút dày hơn với MOVE khi giao chiến, hàng đợi ≥ 8 và gói mới nhất trong nhóm đã chờ ≥ 16,67 ms. Không ghép qua ranh giới ngón hay ngữ cảnh. LookFrames lọc độc lập theo trục trong Adaptive. Kiểm tra cả hai cách phân vai chuột và 60–240 Hz.

## v0.47.0 · Giảm tải Wi-Fi khi rảnh tay

WifiPacing tách khỏi số đo USB. Đòi hỏi hai đợt 31 mẫu cách 30–55 giây, p95 ≥ 35 ms hoặc p95 − p50 ≥ 12 ms, và năm mẫu video liên tiếp bỏ ≥ 5% khi có chuyển động, tải PC chưa cao. Chỉ áp dụng khi có lớp điều khiển, không ghi hình, không cấu hình tay hay hồ sơ đo. Hủy phép đo khi bận. Giữ cơ chế bảo vệ nhiệt và chờ ít nhất 3 giây sau thao tác. Mỗi lần mở lại cần thu mẫu mới.

## v0.46.1 · Nối lại Wi-Fi

Nhớ mã băm định danh TLS. Khi đổi địa chỉ chỉ nối lại dịch vụ duy nhất khớp và kiểm chứng lại qua ADB. Dùng địa chỉ cũ khi mDNS không trả kết quả, không quét mạng. Giữ riêng hồ sơ Wi-Fi nếu chưa chọn dùng chung. Chặn nhấn chuột kích hoạt cửa sổ chiếu ngoài trình sửa để tránh chạm ngoài ý muốn. Chưa xác định nguyên nhân duy nhất của cặp chạm thừa v0.46.0.

## v0.46.0 · Một bản và kết nối Wi-Fi

- App trở lại đường dẫn hồ sơ và cập nhật Community. Không còn phân nhánh tính năng theo phiên bản. Dữ liệu thử nội bộ giữ nguyên, chuyển bộ phím bằng JSON. Các mục v0.43.0–v0.45.1 bên dưới ghi lại lịch sử.
- `Core/Wireless.cs` lọc dịch vụ TLS từ `adb mdns services` theo IPv4 riêng, phân biệt ghép và kết nối. `App/Wireless.cs` khóa thao tác đồng thời, gửi mã ghép qua stdin của tiến trình ADB rồi xác minh danh sách thiết bị. Không dựa vào chuỗi thành công của connect. Chỉ chuyển sang địa chỉ trùng khớp hoặc dịch vụ có cùng địa chỉ. Xem [giao thức Android](https://android.googlesource.com/platform/packages/modules/adb/+/refs/heads/main/docs/dev/adb_wifi.md).
- Trong phiên chiếu qua địa chỉ IP riêng, `WifiResume` chỉ giữ định danh gỡ lỗi TLS trong bộ nhớ. Nếu mất kết nối và đã đọc được định danh, thử tối đa ba lần cách nhau ít nhất 4,5 giây trong khoảng chờ 20 giây. Không nối sang địa chỉ khác. Kiểm tra lại định danh trước khi mở phiên mới. Với thiết bị mDNS, chờ tên ADB cũ xuất hiện. Không phát lại phím, không tự nối lại khi ghi MKV.
- `Options.ForTransport` chỉ đánh dấu bản sao dùng trong phiên. Cấu hình Auto cho game qua Wi-Fi giới hạn bitrate mặc định ở 16 Mbps tại 90 FPS và 20 Mbps từ 120 FPS khi không có bài đo, không ghi, kích thước và bitrate tự động. Giữ trần FPS, ngưỡng nhiệt, cơ chế hạ chất lượng và lựa chọn thủ công.

## v0.45.1 · Đầu vào và phục hồi video

- Trong `TouchEngine`, `pressed` nhớ cả lần nhấn bị từ chối cho tới khi nhả để chống lặp. `latched` chỉ giữ ánh xạ được chấp nhận. Với nút giữ và nhóm chạm, kiểm tra đủ chỗ trước khi cho phép khóa chuột. `adsButtons` theo dõi riêng hai nút, kể cả khi thay lớp. Chỉ đổi đích nội suy khi nút ngắm đầu tiên được nhận hoặc nút cuối được nhả. Vẫn hỗ trợ chuột phải chỉ chỉnh độ nhạy. Khi mất tiêu điểm, xóa cả trạng thái này.
- `LookFrames` ghi nhận cả đoạn dừng của một trục. Nếu trục kia còn tiến, lấy điểm cuối của đoạn ngang hoặc dọc làm đỉnh trước khi đổi hướng. Áp dụng cùng ngưỡng theo DPI và vẫn giữ tối đa ba đỉnh mỗi nhịp. Với WASD tức thời, bỏ MOVE trùng tọa độ sau khi giới hạn vào khung. Không bỏ DOWN hay UP.
- `MonitorPolicy` coi báo cáo scrcpy cách nhau dưới 500 ms là một đợt đến dồn. Mẫu mới nhất mở lại chuỗi đánh giá hiệu năng. Giữ riêng bảo vệ nhiệt, thời gian chờ sau giao tranh và điều kiện phục hồi. `Plan.StartupFallback()` giới hạn lần thử lại ở mức thấp hơn giữa cấu hình đang dùng và 60 FPS, cạnh dài 1280 px, 10 Mbps. Dùng H.264, giải mã phần mềm và tắt âm thanh trong lần thử này.

## Các phiên bản trước

Ở v0.45.0, App/ProductBuild.cs cố định Free hoặc Pro Preview lúc build. Core/Entitlements.cs áp giới hạn trên bản sao Options khi tạo phiên và khi đo. Plan.Pick giữ trần đó khi Auto phục hồi. Session chọn quyền một lần khi khởi tạo rồi truyền sang Overlay và Surface. Không có kiểm tra mạng khi rê chuột. Trình chỉnh ngoại tuyến và trực tiếp dùng chung TryChange để phục hồi thao tác vượt giới hạn trước khi lưu lịch sử. Nhập nhiều bộ phải kiểm tra toàn bộ trước khi thêm.

Ở v0.44.0, LookFrames giữ đỉnh X/Y trong một nhịp ở Competitive và Adaptive, tách đoạn khi đã đi ít nhất 4 đơn vị tham chiếu và lùi ít nhất 2. Tối đa ba điểm đổi hướng, bỏ dữ liệu khi Flush hoặc Clear. Không thay đổi nhịp gửi và số ngón.

Từ v0.43.0, ProductBuild cô lập thư mục Preview và tắt mọi lối vào updater Community. [Kiểm kê và ranh giới thương mại](COMMERCIAL.md). Phần mô tả cập nhật bên dưới là kiến trúc kênh Community.

Đọc [bản đồ kỹ thuật](ENGINEERING.md) trước để nắm luồng hiện hành. Tài liệu này lưu cả thiết kế ban đầu và thay đổi theo phiên bản. Các giới hạn cũ như xử lý phím trùng, nhịp lia và bố cục thanh công cụ có thể đã thay đổi. Đối chiếu mục mới hơn và mã trước khi sửa.

## Bối cảnh

Mục tiêu của chủ dự án là một ứng dụng Windows tiếng Việt có cảm giác điều khiển gần trình giả lập, nhưng dùng Android thật, hỗ trợ nhiều hãng và ưu tiên FPS linh hoạt tới 120. DarkStacks là mốc so sánh tính năng. Không lấy mã hoặc tài nguyên của sản phẩm đó. scrcpy là lõi video native, QtScrcpy cung cấp ví dụ cấu trúc bố cục. Giao diện .NET 10 WPF xử lý thiết lập, lớp điều khiển và chính sách thích nghi. Cách tách này không đưa từng khung video qua managed UI.

## Luồng dữ liệu

1. App/MainWindow.xaml.cs thăm dò ADB khi rảnh mỗi 4 giây và hủy probe cũ khi đổi thiết bị. App/Android.cs chạy công cụ trong engine bằng ArgumentList. Dùng adb -s cho mọi lệnh theo thiết bị. Không tắt ADB server dùng chung.
2. Core/Device.cs đọc API, kích thước wm (ưu tiên Override), tần số lớn nhất nhận diện từ dumpsys display, MemTotal và nhiệt độ pin. Mức báo cáo này chỉ là ước lượng, có thể có nhiều màn hình. Core/Streaming.cs chọn Plan theo Options. Ưu tiên 120 nếu chưa biết Hz, hạ khi Hz thấp, RAM thấp, API cũ, pin nóng hoặc có mức đã học.
3. App/Session.cs chạy scrcpy.exe cho video, âm thanh, ghi hình. --hwdec=auto dùng D3D11VA nếu được. Đọc log Texture, Video decoding và --print-fps. Nếu mở video lỗi trước khi có hình, thử lại H.264 / 1280 / 60 / phần mềm một lần. Bỏ khung ≥10% trong 8 mẫu đủ chuyển động hoặc pin ≥44°C qua 15 mẫu, sau ít nhất 30 giây, có thể hạ cấu hình. Ngưỡng là lựa chọn sản phẩm cần đo lại. Pin được đọc mỗi 10 giây. Không suy diễn quá tải từ FPS thấp. 90 mẫu ổn định với pin dưới 40°C cho phép một lần thử tăng trong phiên. Đổi mức bằng khởi động lại video. Tắt khi ghi hoặc khóa FPS.
4. Kênh điều khiển riêng chạy scrcpy-server 5.1 ở chế độ video=false, audio=false, qua cổng loopback do adb forward tcp:0 cấp. Thiết bị phải được người dùng cấp quyền. Dùng scid riêng, đường dẫn tạm riêng, chờ dummy byte và không đồng bộ clipboard. Kết thúc chỉ xóa forward và jar của phiên này. Không dùng adb shell input theo từng phím.
5. App/Overlay.cs theo dõi vùng client của scrcpy, tạo cửa sổ WPF có owner là HWND trình chiếu. Lớp bắt chuột cần alpha khác 0 giữa các nhãn. Raw Input chỉ khi khóa chuột trong cửa sổ hiện hành. App/Surface.cs dùng chung giữa chỉnh sửa offline và trực tiếp. Core/Mapping.cs lưu vị trí chuẩn hóa, gửi packet 32 byte big endian. Vì kênh control không có video, tọa độ là pixel màn hình Android định hướng theo texture. Nhả toàn bộ điểm chạm khi mất focus, đổi kích thước hoặc kết thúc.
6. Core/Profiles.cs ghi tệp tạm rồi đổi tên. Giữ bản sao khi JSON hỏng. Core/Import.cs chỉ đọc dữ liệu, bỏ qua mục không được hỗ trợ và trùng phím.
7. Tests kiểm thử logic độc lập. Fixture là chương trình mô phỏng lệnh ADB dùng một ảnh H.264 đơn sắc. Integration chạy scrcpy thật với bản sao trong artifacts/harness-*. Không bao giờ đưa Fixture vào thư mục ứng dụng phát hành. scripts/package.ps1 chỉ publish App.

## Ranh giới bảo trì

Khi đổi scrcpy kiểm tra lại server version, handshake, loại packet, byte order, log và kích thước ảnh. Không gộp chỉ số FPS hay độ trễ của các giai đoạn khác nhau. Chưa đo độ trễ bấm đến phản hồi trên máy thật. Không lưu log phím hay tải ảnh lên mạng. Giữ tính năng core chạy offline.

## Đường đi của input từ 0.3.0

- Options.UseOverlay chọn một trong hai đường xử lý. Khi dùng bộ phím, Surface chuyển thao tác thành Contact qua TouchEngine. Hai chế độ gốc và UHID do scrcpy quản lý trực tiếp. UHID bật cả --keyboard=uhid và --mouse=uhid. Nếu thoát mã 1 trước khung hình đầu, thử scrcpy gốc cho phiên này. Trường hợp có hình nhưng ROM từ chối UHID cần đổi chế độ thủ công.
- Khi khóa F1, Overlay đăng ký Raw Input chuột tương đối trong cửa sổ đang có focus, giới hạn con trỏ bằng ClipCursor và ẩn nó. LookClock dùng waitable timer một lần, ưu tiên độ phân giải cao, chỉ đánh thức khi có delta. LookFrames cộng dồn theo trần Plan.Fps giới hạn 60–120 Hz. Đây là nhịp tối đa theo thời gian, không đồng bộ với VSync hay thời điểm điện thoại dựng khung. Windows bận có thể làm chậm nhịp.
- Look chia chuyển động vượt 12 đơn vị tham chiếu thành 3–8 bước. Nếu vượt biên, nhả rồi chạm lại ở tâm ngắm. Gom tối đa 24 bản tin 32 byte thành một lần ghi vào hàng đợi. Đọc và ghi socket tiếp tục ngoài dispatcher. Ngưỡng nghẽn 240 trên 256 chừa chỗ cho các lệnh nhả. Không bảo đảm giao nhận sau khi đứt đường truyền.
- Contact dùng ID 64 bit tăng trong tiến trình, tối đa 10 điểm đang giữ. ContactGate chỉ cho phép MOVE hoặc UP của DOWN đã nhận, cho phép nhả sau khi mất focus. Áp lực 0 khi nhả và 65535 khi giữ. Không ngẫu nhiên hóa tọa độ. Mất focus, đổi kích thước, mở bảng phím hay dừng đều hủy cả đồng hồ, giới hạn chuột và cử chỉ chờ.
- Gõ chữ tắt ánh xạ, dùng TextInput của WPF và ControlMessages.Text (UTF-8 tối đa 300 byte mỗi lần). Phím điều hướng, xóa và Enter dùng Press ghép DOWN/UP dài 28 byte. Không lưu nội dung gõ. Tham chiếu [giao thức scrcpy 5.1](https://github.com/Genymobile/scrcpy/blob/v5.1/app/src/control_msg.c) và [input manager](https://github.com/Genymobile/scrcpy/blob/v5.1/app/src/input_manager.c).
- Cử chỉ Drag giữ điểm cuối tới lúc nhả phím. Sequence có điểm đầu ở X,Y, StartDelay và tối đa 19 Targets, mỗi điểm có độ trễ riêng, giữ ít nhất 20 ms. Điều chỉnh bằng cách thay mảng, giữ lịch sử theo JSON. [QtScrcpyCore](https://github.com/barry-ran/QtScrcpyCore/tree/9e388b8aa48e4e1c2cfdef408ef00c4c6b45c921/src/device/controller/inputconvert) là tham chiếu định dạng. Ánh xạ dragSpeed 0–1 sang 1000–80 ms và lấy trung bình các offset hợp lệ cho cần ảo tròn.
- Session chỉ đọc dòng mCurrentFocus từ dumpsys window khi bảng sửa mở hoặc đã có liên kết và cửa sổ điều khiển đang nhận input lúc chơi. ForegroundApp bỏ qua giá trị không hợp lệ. AppMaps lưu tên gói người dùng chọn trong hồ sơ cục bộ, không nằm trong JSON xuất bộ phím. Không đổi bộ khi đang gõ hoặc đang sửa. LivePanel tạm giữ liên kết cho tới khi lưu. Chuyển thủ công được ưu tiên cho đến lần đổi gói tiếp theo.

## Đo lường và cập nhật từ 0.4.0

- FrameCadence bù sai lệch nhỏ, bắt đầu lại khi lỡ nhịp, không phát bù nhiều lượt. LookClock đưa lần đầu vào dispatcher ngay sau khi nghỉ. Surface gom tọa độ tuyệt đối mới nhất, hoàn tất trước nhả. ContactGate kiểm tra tọa độ pixel sau khi quy đổi. TouchLink chỉ gộp bản tin đang chờ, không đợi để gom.
- Diagnostics.Run dùng tiến trình scrcpy giới hạn 15 giây, không điều khiển hoặc thu âm. Mốc thời gian tính từ log texture đầu. Báo cáo đủ mẫu khi tiến trình thoát bình thường, có kích thước, ít nhất 13 giây và 10 mẫu. Echo dùng một luồng adb shell -T cat riêng cho thiết bị, loại ba lượt khởi động rồi đo 31 lượt 32 byte. Mất kết nối hay hủy phải đóng đúng tiến trình phiên.
- VisualResponse chỉ hoạt động sau Ctrl + Shift + L. Kiểm tra focus, vùng chiếu và độ ổn định 250 ms trước khi chạm, đợi thay đổi ít nhất 32 mức ở một kênh trong hai mẫu liên tiếp. Tần suất lấy mẫu tối đa 120 Hz. Đo từ lúc chuẩn bị gửi DOWN đến mẫu đổi màu đầu tiên. Không đo thời điểm công tắc vật lý đóng, độ trễ quét màn hình hay đảm bảo quan hệ nhân quả.
- Core/Updates.cs chỉ đọc GitHub Latest từ repo cố định, so phiên bản số, tạo tên tài sản từ tag chuẩn, xác minh chữ ký danh sách và hash đúng phiên bản. Tải vào tệp .part có giới hạn kích thước và chỉ đổi tên khi đã xác minh. Khóa công khai được nhúng trong Core. App/UpdateWindow.cs chỉ mở trình cài sau xác nhận và dừng phiên.

## Giao diện

- Glass.cs chọn DWM Acrylic trên Windows 11, blur hệ thống khi khả dụng trên Windows 10, nền tối dự phòng. Không bật blur trên video. MainWindow chứa giao diện tab và mức trong suốt. Surface không dùng nền alpha 0 cho hit test.
- ToolsPanel.cs là bảng thả chung, có Attach và Detach. LivePanel.cs mở cửa sổ WPF có owner là Overlay. Khi đóng phiên, đóng cả bảng và nhả chạm. Ctrl + Shift + Q thay prefs.Selected, gọi Load và xóa lịch sử của bộ cũ.
- Surface.cs xử lý chọn, kéo, gán, lưu mốc, hoàn nguyên và 60 bước undo. Markers.cs vẽ trực tiếp trên DrawingContext. Preview chỉ vẽ chỉ thị tiếp điểm, tuyệt đối không gọi transport.
- Core/Gestures.cs nhận thời gian từ LookClock theo nhịp phiên chiếu. Chạm lặp 2–20 lần, khoảng 40–1500 ms. Release xóa cả cử chỉ chờ. Không dùng timer ở nền khi cửa sổ mất focus. D-pad nhận 4 phím theo thứ tự lên, trái, xuống, phải. Tọa độ và khoảng cách chuẩn hóa theo tỉ lệ ảnh.

## v0.5.0 · Xem trước bộ phím BlueStacks

Layout.Items giữ thứ tự gốc, SourceId ánh xạ từ điểm chạm vào mục. Dữ liệu Script là chuỗi bị giới hạn độ dài. Layout.Read kiểm tra lại các tham chiếu, giới hạn số điểm và cấm trùng phím đang bật ngoài nhóm Tap được chọn rõ ràng. TouchEngine lưu tên từng điểm đến khi nhả. Thay đổi trên ImportReview chỉ có hiệu lực sau khi lưu bản mới.

## v0.6.0 · Lia chuột và tâm ngắm độc lập

Aim lưu tọa độ chuẩn hóa. Khi vẽ hình chữ nhật, điểm khởi đầu là giữa hình. Cấu hình cân bằng dùng (0,60, 0,45) với lề 1%. LookFrames gom raw delta, TouchEngine giới hạn 8 bước và 24 bản tin mỗi nhịp. Boost là đường cong riêng, không tái tạo Tweaks. Surface.SuspendLook chỉ nhả Look, gọi lại Lock để xóa khung đang chờ và nhả ClipCursor. Release hủy cả hai phím Ctrl.

## v0.7.0 · Lớp phím, nhịp chạm và hướng dẫn trong game

Mỗi lần nhấn, TouchEngine chọn lớp 2, lớp 1 hoặc gốc theo phím giữ hiện tại. Lớp đang chọn kế thừa điểm gốc nếu thiếu phím. latched giữ binding cho đến khi nhả. Tap mặc định giữ theo phím, Pulse nhả sau ít nhất 24 ms, Repeat.UntilUp hủy ngay khi nhả. Cử chỉ chỉ tiến theo đồng hồ của cửa sổ có tiêu điểm. Khi chậm nhịp không phát bù cả loạt. Layout.CopyFrom sao chép Layers, Guidance, Aim, Items. Script chỉ được SequenceImport.Propose đọc dưới dạng dữ liệu TAP và WAIT, tối đa 20 điểm và 5.000 ms mỗi khoảng chờ. Không thực thi câu lệnh. Chọn đơn vị trước khi chuyển, làm tròn chờ lên mili giây. Giao diện xem trước dùng tọa độ chuẩn hóa và chọn tỷ lệ ngang, kể cả khi điện thoại báo kích thước dọc.

## v0.7.1 · Thanh điều hướng

MainWindow.xaml giữ Nav và UpdateButton để dùng lại lệnh của cửa sổ chính. TitleBar.xaml chỉ chứa tài nguyên cho thanh trên. DWM tạo nền mờ cho cửa sổ qua Glass.Enable. Viền kính và phản chiếu là lớp vẽ WPF bán trong suốt. Không đọc điểm ảnh desktop hoặc áp bộ lọc lên luồng video. TitleBar.cs dùng kích thước thật của từng tab để đặt TabLens, tắt chuyển động khi hệ thống yêu cầu giảm hiệu ứng. Khu vực thương hiệu vẫn dùng làm vùng kéo cửa sổ. Các nút tương tác bật WindowChrome.IsHitTestVisibleInChrome.

UpdateWindow.cs dùng chung quy trình kiểm tra, tải và xác minh. SetUpdateAction giữ chiều rộng nút khi đổi thông báo. TitleBarSmoke.cs chạy trong cửa sổ --smoke tách khỏi dữ liệu người dùng, dùng tác vụ hủy cục bộ để kiểm tra lệnh. Khi đổi kích thước thanh, kiểm tra lại vùng kéo, chiều cao WindowChrome, các điểm đổi bố cục và vị trí dấu chọn.

## v0.8.0 · Giao diện kính mờ

App.xaml và Integration/Program.cs cùng nạp GlassTheme.xaml. Thay đổi kiểu nút, thẻ, công tắc, ô nhập và thanh trượt tại đây. Glass.cs cung cấp biểu tượng vector, bán kính góc và tùy chọn chuyển động. Glass.Enable dùng DWM cho cửa sổ chính, bảng chỉnh phím trực tiếp và hộp thoại riêng, có nền thay thế khi hiệu ứng không khả dụng. GlassDialog giữ thao tác hủy bằng Esc và không chọn thao tác xóa làm mặc định. Hộp chọn tệp dùng giao diện Windows.

ToolsPanel phục vụ cả trình chỉnh ngoại tuyến và LivePanel. Markers vẽ nhãn phím bằng cọ dùng lại. PlaybackChrome.cs chứa PlaybackToolbar và PlaybackBadge. Thanh công cụ tự thu nhỏ, các nút không nhận tiêu điểm bàn phím và nhãn trạng thái không chặn chuột. Lớp phủ vẽ nền bán trong suốt bằng WPF, không lấy mẫu khung hình scrcpy. Overlay vẫn quản lý tiêu điểm, trạng thái nhấn phím và nhả chạm.

GlassSmoke.cs dựng nền minh họa bằng Landscape trong cửa sổ kiểm thử, kiểm tra vùng bấm, số sự kiện, bố cục đổi tên và mặc định hủy. Integration/Program.cs mở trình sửa từ nút trên thanh công cụ trong hai phiên scrcpy với thiết bị mô phỏng. Ảnh tài liệu lấy từ chế độ --smoke với dữ liệu mặc định, không dùng ảnh chụp desktop hay dữ liệu điện thoại.

## v0.8.1 · Chuyển động của dấu chọn

WaterLens.cs vẽ một đường bao bằng StreamGeometry phía sau Nav và bỏ qua hit test. TitleBar.cs lấy tọa độ thật của mục trên TabTrack. DropShape.Towards tính hai mép, độ thắt và hướng của ánh phản chiếu từ một giá trị tiến độ. Giới hạn độ giãn khi đi xa. Chỉ thuộc tính vẽ thay đổi theo nhịp, không đổi kích thước bố cục. Đồng hồ dừng khi chuyển xong.

Khi đổi hướng, MoveTo lấy hình dạng đang hiển thị trước khi thay AnimationClock. SeekAlignedToLastTick đặt tiến độ về 0 ngay để tránh dùng nhầm tiến độ cũ trong khung đầu tiên. Đổi kích thước hoặc tắt chuyển động sẽ đặt thẳng dấu chọn vào mục mới. TitleBarSmoke kiểm tra 20 hướng chuyển ở tám chiều rộng và tua đồng hồ WPF để kiểm tra đảo chiều mà không phụ thuộc tốc độ màn hình.

## v0.8.2 · Nút điều khiển

GlassTheme.xaml dùng chung WaterFace cho nút thường, nút chính, các ô công cụ, nút cửa sổ và cập nhật. Ô chọn và công tắc cũng dùng lớp phản sáng. WaterFace lấy vị trí chuột khi con trỏ ở trên nút. Mỗi hiệu ứng có đồng hồ riêng, khởi động từ giá trị hiện tại. Lớp vẽ nằm dưới nội dung và không nhận thao tác. Giữ nguyên kích thước bố cục và vùng bấm khi chuyển động.

Bọc Panel chứa các nút liền nhau bằng WaterGroup để nối phản sáng khi rê chuột. WaterGroup vẽ theo trục nối hai tâm, dùng lại đường bao của WaterLens. Không nối khi kéo chuột, khi hai nút quá xa hoặc khi Windows giảm chuyển động. ToolsPanel dùng chung lưới này khi sửa trên màn hình mẫu và khi mở từ phiên chiếu. PlaybackToolbar.Actions cho phép kiểm thử ngay cả khi thay cách sắp xếp. Markers chỉ vẽ ánh sáng trên nhãn, với thời lượng ngắn sau khi chọn hoặc nhấn. Surface giữ nguyên cách gửi thao tác và xóa hiệu ứng phím khi nhả.

SetUpdateAction dùng UpdatePhase để đồng bộ biểu tượng, vòng tiến độ và tên truy cập đọc bằng trình đọc màn hình. Khi kiểm tra hoặc tải, bấm nút lần nữa để hủy. TitleBarSmoke kiểm tra cả bốn trạng thái và thao tác hủy cục bộ. GlassSmoke kiểm tra vùng bấm trong lúc chuyển động, đảo nhịp nhấn và chế độ chuyển tức thì. Các ảnh động trong docs/images dựng từ thành phần WPF với dữ liệu mẫu.

## v0.9.0 · Nhóm điểm, macro và đo chi phí chuyển động

- MultiTouch.cs mở rộng Tap giữ bằng Layout.AddTouch trong cùng lớp. Cả nhóm dùng Together. Change dọn cờ khi tách còn một điểm. TouchEngine cấp chỗ cho toàn nhóm trước khi gửi DOWN, tái sử dụng tên nội bộ, cấp ID giao thức mới và nhả bằng danh sách đã chốt. Tối đa 10 điểm đang giữ trên toàn phiên.
- Overlay.DispatchKey gửi tức thì một lần cho mỗi lần đổi trạng thái phím. DispatchFrame gộp áp dụng vị trí chuột và tiến độ cử chỉ. FlushLook tiếp tục xử lý delta tương đối theo nhịp riêng. Kiểm tra focus ngay trước khi gom gói, giữ nguyên thứ tự, gửi phần đã đầy trước khi ghi tiếp. Nếu mất focus, giải phóng cả nhóm và dừng macro.
- Core/Macros.cs định nghĩa MacroPlan và MacroStep. Layout.Read kiểm tra cả JSON gốc lẫn kịch bản đã chuyển. Bộ phân tích văn bản chỉ nhận tap, wait và swipe. Tọa độ đầu vào theo phần trăm, lưu 0–1. Tối đa 8.192 ký tự văn bản, 32 bước, 10 lượt và 60 giây dự kiến. Speed chia thời gian giữ và chờ từng bước. Interval giữa các lượt giữ nguyên. Biên dưới 24 ms cho chạm, 40 ms cho vuốt. Advance không phát dồn nhiều bước đã trễ.
- App/MacroDialog chỉ ghi chuột trong khung mẫu. Chạy thử bằng TouchEngine riêng, không có đường truyền Android. ImportReview nhập Script vào bộ soạn thảo trên bản nháp. Luôn yêu cầu lưu thủ công và xác nhận. Hủy, mất focus, đổi bộ phím hoặc dừng phiên phải nhả thao tác. Không dùng luồng nền để phát macro.
- Measurements.TryAutoMeasure đợi duy nhất một thiết bị trực tuyến, phiên chiếu và cập nhật đã dừng. Kiểm tra lại ngay cả khi danh sách thiết bị không đổi. Diagnostics.PhysicalPhone lọc địa chỉ mạng, cầu giả lập kiểm thử và một số dấu hiệu giả lập thông dụng. Đây là bộ lọc thực dụng, không xác thực phần cứng. Cờ compare-effects.txt và auto-measure-usb.txt ở thư mục dữ liệu người dùng, mặc định tắt. Khi Windows giảm chuyển động thì dùng phép đo 15 giây.
- EffectsProbe tạo một phiên scrcpy chỉ đọc với PlaybackToolbar thật và nhãn mẫu. Một luồng cố định, không điều khiển, không bật màn hình, không tiếng, không lưu hình. Lần lượt tắt, bật, bật, tắt chuyển động. Mỗi lượt khoảng 8 giây, bỏ 2 giây đầu và đo khứ hồi 31 mẫu sau khi làm nóng. So sánh yêu cầu 5–7 mẫu FPS mỗi lượt, ít nhất 12 lần kích hoạt hiệu ứng mỗi lượt bật và không đổi kích thước ảnh. Ghi đè nguyên tử last-effects.json riêng khi đủ mẫu.
- EffectsReport kiểm tra cửa sổ, nguồn quá thấp và độ ổn định của tổng FPS hiển thị cộng số khung bỏ trung bình. Nếu chênh lệch tốc độ đầu vào ước lượng vượt mức lớn hơn giữa 3 FPS và 8% trung bình thì cần đo lại. Chỉ cảnh báo giảm nhất quán khi cả hai cặp đều giảm hơn mức lớn hơn giữa 2 FPS và 3% FPS nền. Đây là ngưỡng sàng lọc để kiểm tra lại, không chứng minh nguyên nhân. Độ trễ trong báo cáo là khứ hồi ADB. Xem DEVICE-TEST.md để đo phản hồi trên màn hình.

## v0.9.1 · Gán nhiều điểm bằng thao tác thông thường

Surface.EditAt nhận vị trí trống, chọn điểm hoặc nghe nút chuột sau Gán lại. Surface.Assign, Add và cửa sổ CFG đều đi qua Layout.PlaceTouch hoặc Resolve rồi AssignPoint. Chỉ ghép Tap cùng lớp, giữ SourceId, kiểm tra giới hạn trước khi sửa, dọn cờ Together khi nhóm còn một điểm. JoinAllTouches là thao tác riêng cho các điểm tắt từ CFG. Không bật ngầm điểm tắt khi gán thủ công từng điểm. Không dùng Uses để từ chối mọi lần gán trùng.

LeftWhileUnlocked lưu tùy chọn theo bộ phím. Giá trị null giữ hành vi bấm trực tiếp của cấu hình cũ có vùng ngắm và một điểm LMB. Gán rõ ràng chuột trái thì bật. Khi gõ chữ, tạm thả chuột hoặc dùng Ctrl chưa gán để bấm trực tiếp, không đưa chuột trái vào nhóm. Vẫn kiểm tra focus trước khi gửi.

Kiểm thử hồi quy phải đi qua cả trình chỉnh và đường gửi sự kiện. GlassSmoke.MouseGroups thử dấu +, hàng năm nút, Gán lại, hoàn tác và làm lại. Integration mở bảng trong phiên chiếu, phát sự kiện WPF cục bộ và đọc gói từ cầu kiểm thử. Không lấy kết quả giao thức làm số đo thiết bị thật.

## v0.9.2 · Sửa thao tác, sao lưu và kiểm tra phép đo

Surface dùng cùng điều kiện chuột trái cho cả hai giao diện. TouchEngine.InsufficientContacts phát thông tin khi thiếu chỗ. Không phát một phần nhóm. LivePanel chỉ sao chép các bộ đã mở vào drafts, giữ riêng lựa chọn và liên kết tới lúc áp dụng. Surface lưu lịch sử theo tham chiếu bố cục. Finish hủy phiên sửa còn mở. Ngoại tuyến vẫn tự lưu.

Profiles.Parse đọc từng bộ độc lập. Chuyển bản tốt sang .previous khi thay đổi bộ hoặc liên kết. Khi đọc lỗi, ưu tiên cứu bộ cùng tên từ bản trước và giữ .bak theo nội dung. Không thay hồ sơ hợp lệ nếu cấu hình mới chưa qua kiểm tra. Tệp attempt-effects.json và attempt-measurement.json dành cho lần thử gần nhất. Chỉ cập nhật last-effects.json và last-measurement.json khi Completed đúng. SamplesComplete chưa đủ để kết luận ảnh hưởng của chuyển động.

## v0.10.0 · Điều khiển và đo độ trễ theo từng bước

TouchEngine.PreparePlayback lập bảng tìm theo lớp và giữ thứ tự điểm của các nhóm. Surface gọi sau Release, hủy chỉ mục khi BeginEdit và tạo lại khi đổi bộ. Chỉ xử lý vị trí chuột khi đang kéo trực tiếp hoặc công cụ Moba, Skill, Free, Edge đang giữ. Lúc khóa chuột, LookFrames tiếp tục tích lũy delta tương đối. Session lọc dòng log trước khi chuyển sang WPF. Biểu đồ 60 mẫu có hàng đợi riêng, CSV giữ tối đa 21.600 mẫu. Mỗi lượt mở video tạo lại thống kê phím và chuột. Kết nối và phép đo đổi màu theo phiên.

TimingWindow giữ 256 thời lượng mới nhất, chỉ sắp xếp khi có dữ liệu mới và khi Session công bố thống kê. Dispatch đo từ đầu DispatchKey qua kiểm tra focus đến lúc xử lý xong. Mouse đo từ delta đầu tiên đến khi đưa gói lia vào hàng đợi. Queue đo thời gian gói đầu tiên chờ tới trước khi bắt đầu ghi một lô thành công. Không cộng các phân vị thành tổng độ trễ. Response dùng thao tác thật và phép dò màu. Không lưu ký tự, mã phím, vị trí chạm hay hình ảnh trong báo cáo đo.

FrameStats đọc [dumpsys gfxinfo framestats](https://developer.android.com/tools/dumpsys) trước và sau bài đo chính, kiểm tra tên gói đang hiển thị. AndroidFrames loại các hàng cũ, trùng, có Flags khác 0 hoặc thiếu thời gian hoàn tất. Chọn một cửa sổ có nhiều mẫu nhất, tối đa 120 khung gần nhất. Biểu đồ dùng FrameCompleted trừ IntendedVsync. Tệp chỉ chứa thống kê tổng hợp. [Giới hạn HWUI](https://developer.android.com/topic/performance/vitals/render) đặc biệt quan trọng với game tự dựng hình.

Đo chuyên sâu là tùy chọn riêng trên PC. Bài cơ bản phải đủ điều kiện và có chuyển động. Có thể thêm hai lần ABBA, sau đó từng mức 15 giây với bitrate yêu cầu cố định. PerformanceStudy.Levels tôn trọng trần thủ công thấp hơn, mức Auto, nhiệt độ và tần số đã nhận diện. Kiểm tra pin giữa các lượt, dừng khi không đọc được hoặc từ 43 °C. Không sửa cấu hình đã lưu. attempt-study.json dành cho đợt đang thử. Chỉ thay last-study.json khi cả đợt đủ mẫu đúng cấu hình.

## v0.10.1 · Ưu tiên game FPS

Options.FpsGame mặc định bật trên cả hồ sơ cũ chưa có trường này. Plan.Pick giữ độ phân giải và bitrate thủ công. Khi dùng Auto ở máy đủ điều kiện và trần từ 90, chọn cạnh dài 1600. Plan.UnderLoad thử 1280 một lần trong phiên khi bỏ khung kéo dài, máy có cạnh dài lớn hơn 1280 và chưa chọn kích thước thủ công. Chỉ ghi Learned khi thực sự hạ trần do bỏ khung. Plan.Recover giữ 1280 khi nâng trần từ mức đã giảm. Plan.ForTrial cố định kích thước và bitrate khi đổi trần đo. Kích thước ảnh thực vẫn do bộ mã hóa trả về.

Session đặt việc xử lý mẫu FPS ở DispatcherPriority.Background, sau luồng input. MonitorPolicy.DeferRestart đợi khi Overlay.Busy trong chế độ FPS. Mỗi mẫu mới kiểm tra lại điều kiện, không áp dụng quyết định cũ sau mở khóa. Khi pin từ 44 °C trong 15 mẫu và qua 30 giây đầu, Auto ở trần trên 60 có thể về 60 ngay. Vẫn bảo vệ bản nháp, ghi hình, trần thủ công và phiên dự phòng.

Overlay.DrainLook chuyển delta đang chờ vào cùng lô trước cạnh nhấn hoặc nhả nút đã gán, trừ cụm hướng và phím đổi lớp. Dự trữ 24 bản tin chuyển động và 10 bản tin chạm. LookClock bỏ qua lượt rỗng sau khi gửi sớm. F1 gọi ReleaseForLookToggle, chỉ duy trì trạng thái cụm hướng và ID của WASD. Mọi đường mất focus, dừng, đổi bộ và gõ chữ vẫn gọi Release đầy đủ. Khi khóa, Surface.ShowLabels tắt vẽ nhãn và tạo AnimationClock, DrawCross vẫn theo bố cục.

## v0.10.2 · Chuột tần số cao và khôi phục kết nối

TouchLink thuê vùng nhớ từ ArrayPool cho gói chạm, giữ Length riêng để tránh gửi vượt dữ liệu thực và trả mảng sau khi ghi hoặc loại bỏ. Overlay chỉ gọi Schedule khi bắt đầu tích lũy delta. Session tách các lượt Connected bằng generation, chỉ nối lại một lần khi video đã mở và mã thoát 2. Chỉ nhận cùng Device trực tuyến và đọc lại Phone. Stop hủy thời gian chờ. Mã lỗi codec và dừng chủ động không kích hoạt nối lại.

UpdateClient lưu phần dở theo phiên bản, tên tệp và hash lấy từ bảng có chữ ký. Yêu cầu Range sau byte đã lưu, kiểm tra Content-Range, ghi lại từ đầu khi nhận 200 thay vì 206. Nếu số liệu sai, từ chối và xóa tệp hỏng. Không mở phần chưa xác minh.

## v0.11.0 · Hiệu chỉnh chuột và thư viện bộ phím

TouchEngine nhân delta hai trục với ReferenceDpi / MouseDpi trước khi tính tốc độ. Hệ số tăng là 1 + Boost × t mũ Curve với t giới hạn từ 0 tới 1. Độ nhạy từng trục áp dụng sau đó. Mặc định 800/800, Curve 1 và Boost 0. KeepPadCenter giữ ID khi tổng vector các phím bằng 0 mà vẫn giữ hướng. Không thay đổi Release khi mất focus.

SchemeFile xử lý tệp đơn và danh sách từ ControlSchemes hoặc BDuongStacks/Layouts/1. Tối đa 128 bộ và 8 MB mỗi tệp. Đọc trước, xem lại CFG theo từng bộ, kiểm tra các bản sao trước khi thêm. Sao lưu không chứa AppMaps hay tùy chọn thiết bị. ExportCfg tạo CFG giới hạn, chỉ nhận các trường cơ bản, kiểm tra lại từng nút bằng trình nhập nội bộ. Script CFG chỉ là văn bản trong phần xem lại.

## v0.12.0 · Tối ưu video theo điện thoại và ứng dụng

- App/Measurements.cs tạo RunId ngẫu nhiên cho mỗi đợt. PhysicalUsb đánh dấu máy USB đã qua kiểm tra. App/Study.cs kiểm tra nhiệt độ và tiêu điểm ở ranh giới từng lượt. Lưu last-study.json khi hoàn tất so sánh trần, sau đó mới chạy thử codec. Chỉ ghép các báo cáo cùng RunId. Đợt bổ sung không sửa kết quả so sánh chuyển động.
- Diagnostics.Encoders gọi scrcpy --list-encoders theo thiết bị. Nếu danh sách không đọc được, thử trực tiếp các codec khác ở cùng trần tham chiếu, cạnh dài và bitrate yêu cầu. Một lượt không có dữ liệu không chứng minh codec không được hỗ trợ. Đọc Video decoding từ log. Bài 15 giây lấy mẫu ADB sau texture đầu một giây. P10Fps dùng thứ hạng gần nhất trên ít nhất 10 mẫu theo giây.
- Core/Tuning.cs chọn trần cao nhất có trung bình từ 90% trần, p10 từ 80%, khung bỏ tối đa 2% tổng và đủ dữ liệu khứ hồi. Nếu không mức nào đạt, thử codec ở trần thấp nhất và giữ cấu hình cũ. Với codec gốc ổn định, chỉ đề xuất đổi khi p10 tăng ít nhất 4 FPS, trung bình không giảm và khung bỏ không tăng. Các ngưỡng này cần hiệu chỉnh trên điện thoại thật. Chênh p95 và trung vị ADB trên 5 ms chỉ là tín hiệu cần kiểm tra lại.
- Lưu last-tuning.json riêng. Core/TuningStore.cs lưu hồ sơ cục bộ trong tuning với khóa băm theo thiết bị và ứng dụng. Không đưa serial hay package vào báo cáo. App/GameTuning.cs đọc tiêu điểm khi bắt đầu chiếu hoặc kết nối lại. Options.Suggestion chỉ tồn tại trong phiên. Không ghi trần học của game sang cấu hình chung. Giữ ưu tiên đặt tay và giới hạn nhiệt trong Auto.

## v0.12.1 · Lia chuột ổn định khi bấm nút

Overlay.AccumulateMotion dùng cùng một mốc Stopwatch cho LookFrames.AddTimed và thống kê chờ. Tính tốc độ ở từng gói trước khi cộng delta, chuẩn hóa về 1/120 giây, dùng bộ nhớ suy giảm theo khoảng thời gian. Sau khoảng nghỉ trên 4/120 giây, gói đầu giữ tuyến tính. Flush chỉ lấy quãng đường, Clear xóa cả lịch sử. Look trong thử nghiệm không dấu thời gian vẫn nhận tốc độ danh định. Khi bước đầu tại gốc vùng xoay tự chọn vượt mép, dời riêng trục thiếu khoảng trống vào trong vùng.

## v0.13.0 · Điều khiển FPS và chỉnh nhóm phím

Core/FpsControls.cs giữ tỷ lệ chuột phải, từng lớp, phím chuyển bù DPI và hệ số đi bộ. Phím đổi bù DPI không can thiệp driver. Bộ lọc hai nhịp trong LookFrames luôn trả phần còn lại trước thao tác phím liên quan. Mất focus hủy mọi phần chuyển động. Core/PointTimers.cs dùng cùng đồng hồ Advance với cử chỉ. Khi nhả không có thời gian riêng, chạm 32 ms cho chế độ Release. Release toàn bộ xóa lịch hẹn, không giả lập nhả phím thật. Các sự kiện vẫn đi qua cửa sổ có focus.

Ctrl hoặc Alt có thể được chọn làm phím giữ lớp, hai lớp cùng giữ ưu tiên lớp 2. Chọn nhiều nút bằng Shift và bấm. Layout.Paste kiểm tra bản sao trước khi cập nhật, giữ các liên kết trong nhóm, bỏ SourceId và cấp phím trống. Không sao chép D-pad, F1 và nút tắt. Khi di chuyển nhãn macro, giữ nguyên tọa độ thao tác trong macro. CFG xuất bỏ qua quy tắc chạm riêng.

## v0.14.0 · Theo dõi FPS, độ trễ và tải máy

Core/AndroidFrames.cs dùng thời điểm FrameCompleted của từng khung hợp lệ cùng cửa sổ. FramePacing bỏ qua khoảng cắt bởi hàng lỗi, tính 1% Low bằng 1000 chia cho trung bình của 1% khoảng dài nhất theo ms, làm tròn số khoảng lên. Tối thiểu 100 khoảng, giữ tối đa 120 khung. Không lưu mốc thời gian thô. Không suy ra 1% Low từ log FPS mỗi giây.

App/PcSampler.cs chạy ngoài luồng giao diện, đọc mức CPU hai tiến trình theo số bộ xử lý logic và bộ đếm Windows PDH của GPU. Cộng đúng hai PID trên cùng engine rồi lấy giá trị cao nhất, bỏ qua giá trị thiếu. Với bài so sánh, lấy trung bình các mẫu tải trong 5 giây cuối mỗi lượt. Thu thập không cần quyền quản trị. Phiên chiếu dùng cửa sổ tối đa 60 mẫu sau mỗi lần nhận kích thước mới. Dữ liệu CSV khứ hồi là giá trị gần nhất có thể lặp trên nhiều dòng. Đọc usb_age_seconds để xác định tuổi mẫu. Khi chọn đo trong phiên, chỉ khởi chạy probe mới lúc overlay rảnh. Hủy khi phiên kết thúc. Mỗi luồng mới đặt lại bộ đếm thời gian hàng đợi và đổi màu.

## v0.15.0 · Tối ưu theo lịch sử từng game

PlayJournal phân đoạn theo ứng dụng đang mở, ảnh nhận và màn hình. PlayHistory ghi tệp cục bộ theo khóa băm của thiết bị và gói. Mỗi đoạn cần ít nhất 30 mẫu có chuyển động. PlayPolicy lọc 30 ngày, loại cấu hình khác máy, Hz, âm thanh, giải mã, các lần nóng và dữ liệu cũ hơn bài đo. Mỗi cấu hình chỉ lấy một lượt mỗi phiên. Giữ Auto trong phạm vi Plan và không đổi video giữa lúc thao tác trừ bảo vệ nhiệt. Liên kết USB dao động khi p95 trừ trung vị vượt 5 ms với đủ mẫu. MonitorRate lấy Hz cấu hình Windows. Trần tự chọn lúc bắt đầu, chuyển màn hình giữa phiên không ép khởi động lại.

## v0.16.0 · Cửa sổ chiếu tích hợp Direct3D 11

PlayerMode chỉ bật cho phiên điều khiển qua TouchLink, không ghi MKV. Cửa sổ WPF PlayerWindow chứa HWND của SDL từ đúng tiến trình scrcpy mới tạo. Chỉ ghép khi ngữ cảnh DPI khớp, bỏ khung gốc, đặt kiểu cửa sổ con, kiểm tra quan hệ cha con và vô hiệu hóa nhận input của cửa sổ con. Xem [SetParent của Win32](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setparent). Khi dừng, tháo overlay, trả lại kiểu, vị trí và input gốc trước khi đóng scrcpy. Nếu khởi tạo lỗi, thử lại chế độ thường một lần trước phương án H.264 dự phòng.

SDL và scrcpy vẫn xử lý giải mã, hàng đợi video, âm thanh và dựng hình Direct3D 11. WPF không sao chép khung hình. FrameArea dùng tọa độ pixel theo ảnh nhận. Overlay theo vùng client của cửa sổ con, biến đổi chạm theo chiều Android và đồng bộ khi đổi kích thước, DPI, F11. Trình phát và số ms đệm là một phần khóa lọc lịch sử. CSV window_ready_ms tính từ lúc khởi chạy scrcpy đến khi tìm thấy cửa sổ, kích thước ảnh và tạo xong lớp phím nếu có. Phép đo này không cho biết thời gian GPU dựng từng khung hoặc trễ chạm. Các bài đo USB tự động giữ đường chiếu gốc để đối chiếu qua các phiên bản.

## v0.16.1 · Đo độ trễ chuột và phát hiện dồn gói

LookClock ghi thời điểm chuyển việc lên Dispatcher, tách khỏi thời gian cố ý đợi đến nhịp. Overlay chuyển mốc đầu của chuyển động qua QueueContacts. TouchLink giữ mốc cũ nhất trong mỗi lần ghi gộp. RawToWrite đo trên cùng đồng hồ tới sau WriteAsync. Mỗi cửa sổ trượt chứa tối đa 256 khoảng thời gian, p99 tính theo thứ hạng gần nhất từ 100 mẫu. Số gói tối đa và nhịp giao diện muộn tích lũy theo luồng. Không lưu phím hoặc tọa độ trong thống kê.

## v0.17.0 · Nhịp chuột độc lập và điều hướng WASD

FpsControls lưu Feel, LookHz và LastDirection theo từng bộ. Logic điều hướng và kiểm tra focus vẫn tuần tự trên UI. Khi khóa F1, Overlay đọc nhịp riêng theo bộ hiện tại. Chỉ đồng hồ lia có thể lên 240 Hz. Cử chỉ tiếp tục chạy 60–120 Hz. Precision dùng hệ số 0,6 đến 1 theo tốc độ đã bù DPI. Smooth chuyển 30% sang nhịp kế và xử lý cả phần dư khi hai vector ngược nhau. Raw và Competitive dùng độ nhạy tuyến tính. Khi gần biên vùng đã vẽ, xét quãng còn lại trong lô để chọn gốc mới. Tối đa 8 bước mỗi lần. TouchLink chụp giá trị Contact cùng chiều ảnh, chuyển sang gói 32 byte ở luồng ghi, trả mảng thuê kể cả khi hủy.

## v0.18.0 · Cấu hình FPS, nhịp cửa sổ và độ ổn định

VideoPolicy chỉ áp trần tự động. Competitive yêu cầu 0 ms đệm thêm và giảm chuyển động. scrcpy vẫn quản lý hàng đợi giải mã và bỏ khung, BDuongStacks không can thiệp vào nội bộ codec. Lưu riêng lựa chọn đệm trước đó khi rời Competitive. Study chạy thử đường giải mã còn lại trong 15 giây ở cùng mức tham chiếu sau thử codec. Không tự đổi giải mã theo một lần so sánh.

WindowPulse chỉ chạy khi bấm đo trong phiên. Kiểm tra PID và HWND thuộc luồng hiện tại, cấp pool Direct3D 11 hai khung, tắt lấy con trỏ và giải phóng từng khung sau khi đọc SystemRelativeTime. Không truy cập bề mặt ảnh. Xem [Windows Graphics Capture](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture) và [CreateFreeThreaded](https://learn.microsoft.com/en-us/uwp/api/windows.graphics.capture.direct3d11captureframepool.createfreethreaded). Dừng khi hủy, xoay, thu nhỏ, đổi kích thước hoặc kết thúc phiên. Khoảng thời gian phản ánh nhịp khung Windows cấp cho công cụ đo. Không suy ra FPS game, số lần Present của GPU hoặc độ trễ đầu cuối. Không đưa tải phép đo vào lịch sử hoặc chuỗi quá tải, vẫn kiểm tra nhiệt.

PresentReport phân tích CSV người dùng chọn trên máy, giới hạn 128 MB. Theo [định nghĩa cột của PresentMon](https://github.com/GameTechDev/PresentMon/blob/main/README-ConsoleApplication.md#csv-columns), dùng DisplayedTime hoặc MsBetweenDisplayChange. Bỏ dòng của tiến trình khác, dữ liệu thiếu, khung bỏ và thời gian bằng 0. Từ chối trộn nhiều PID hoặc SwapChainAddress của scrcpy.exe. Cần tối thiểu 30 khoảng và 1 giây hiển thị. Từ 100 khoảng, 1% Low hiển thị bằng 1000 chia trung bình 1% khoảng dài nhất tính theo ms. Không suy ra FPS trong game. Không tự chạy công cụ bên ngoài.

Stability tính theo thời gian thực của luồng, khởi động lại khi khoảng trống trên 5 giây, đổi texture, mở trình chỉnh phím hoặc đang đo nhịp Windows. Giữ hai cửa sổ 120 mẫu để so trung bình sau ít nhất 240 mẫu. Mẫu có từ 20 khung và bỏ từ 5% tính là một lần sụt.

## v0.18.1 · Lia nhanh qua vùng hẹp và xử lý nghẽn

LookFrames truyền dịch chuyển đã bù tốc độ vào TouchEngine, giới hạn 32 bước cho một nhịp Raw Input, 8 bước cho lời gọi trực tiếp. Bước dài nhất bằng 80% vùng theo từng trục. Nếu vượt giới hạn, giảm đều cả hai trục và đếm ClippedSweeps. Không dồn phần dư sang sau cú nhấn. MovePressure chỉ xử lý tại luồng ghi khi còn ít nhất 4 gói và gói có dấu thời gian chuột đã chờ 8 ms. Giữ ít nhất một MOVE mỗi ba bước thẳng cùng ID trong từng gói. TimingWindow dùng bộ đệm trên stack cho tối đa 256 mẫu.

## v0.19.0 · Chuột thích ứng và so sánh phiên USB

MotionWorker chỉ tích lũy mẫu đã qua kiểm tra focus, đánh thức từ bốn mẫu, tối đa 64. Luồng UI có thể tiêu thụ trực tiếp khi đầy, đến nhịp hoặc trước cạnh nút. Chỉ luồng UI tạo điểm chạm. Bỏ hàng đợi và dừng luồng khi mở khóa. Adaptive điều chỉnh hệ số từ 0,72 đến 1 và phần lọc từ 32% về 0. Nhịp hoạt động bỏ khoảng nghỉ trên 25 ms ở Raw Input và trên ba chu kỳ ở bộ hẹn giờ.

MousePolicy chỉ đọc lịch sử USB vật lý theo thiết bị, game, màn hình, cấu hình chuột, trình phát và video trong 30 ngày. Không ghi phím hay quỹ đạo. So hai phiên độc lập mỗi mức và từ 100 mẫu mỗi cửa sổ thời gian. Với trần 60, 90, 120 FPS lần lượt xét 60/90/120, 90/120/144 và 120/144/240 Hz. Mức đề xuất phải ổn định, đạt ít nhất 80% nhịp khi lia, không quá 2% nhịp giao diện muộn, p95 ghi ≤2 ms, p95 Raw tới ghi giảm trên 0,5 ms so với cả hai lượt gốc, p99 không tăng, FPS trung bình giảm tối đa 2%. Không áp khi đặt tay. Không tự tạo đầu vào để thử mức khác.

## v0.19.1 · Hiệu chỉnh chuột và đổi nhanh A/B

Calibration thuộc Core. Công thức X mới bằng X gốc nhân tỉ số cm thực tế trên cm mục tiêu và tỉ số DPI cài mới trên DPI cài cũ. Tùy chọn giữ tỉ lệ Y. Đây là ước tính, cần đo lại ở cùng tốc độ nếu game có gia tốc. Biểu đồ chạy TouchEngine cục bộ trên 64 nhịp tổng hợp 120 Hz. Không gửi thao tác. Trục dọc là dịch chuyển ngang tích lũy theo chiều tham chiếu 1920, bỏ các lần đổi điểm neo. Lượt nhả bốn hướng là mô phỏng riêng.

TurnMeter chỉ cộng tổng số đếm khi khóa F1 có focus. Chốt lúc người dùng mở bằng F1 và xử lý hết phần chờ trước khi nhả chạm. Bỏ khi mất focus hoặc đổi phiên. Chỉ dùng quãng ngang từ 100 đơn vị, tỉ lệ thẳng từ 90%, không lẫn DPI phụ, lớp giữ, chuột phải hoặc chuyển động vượt ngân sách. Lượt gần nhất chỉ ở RAM. Độ trễ lấy từ cửa sổ mẫu gần nhất của cấu hình tương ứng, không quy cho riêng một vòng. PreviousMouse lưu một bản thiết lập camera trong JSON, không thay keymap, phím tắt hoặc macro.

## v0.19.2 · Độ trễ toàn phiên và hàng đợi chuột

SessionLatency theo vòng đời Session, qua cả kết nối lại. Đo từ lúc xử lý nhấn tạo chạm đến khi ghi xong trên PC, không tính phím chỉ đổi trạng thái. Mỗi lần ghi chỉ lấy mốc chuột sớm nhất. Histogram có 2.802 ô, bước 0,01 ms tới 10 ms, 0,1 tới 100, 1 tới 1000, sau đó dùng đỉnh thật. Không ghi tổng liên game vào PlayHistory. Hàng đợi từ 4 gói mới xét ghép các gói một hoặc hai MOVE chờ từ 8 ms, cùng kích thước, tối đa 128 điểm. Không chờ thêm gói.

## v0.20.0 · Nhịp lia độc lập và đảo chiều nhanh

Raw Input và phím theo cửa sổ tiếp tục nhận trên luồng Windows có focus để giữ thứ tự. Khi Worker bật, MotionWorker tích lũy và LookClock dùng bộ hẹn giờ Windows để chạy FlushIndependent trực tiếp trên luồng chờ. Kiểm tra foreground, khóa chuột và trạng thái phiên. Tạo điểm, chia bước và xếp hàng ghi hoàn tất không cần dispatcher gọi lại. InputGate tuần tự hóa nhịp lia, cạnh phím, macro, Ctrl, F1 và giải phóng. Timer đã hủy không xử lý mẫu của lượt sau. Nhịp chờ độc lập tính từ hạn timer, chế độ cũ đo từ lúc gửi yêu cầu vào WPF.

Competitive và Adaptive giữ tối đa một góc đảo từ 135 độ sau ít nhất 4 đơn vị quy đổi DPI. Mỗi nhánh tối đa 16 bước nếu tách, tổng không quá 32. Không giữ phần lọc sang nhịp sau khi đảo nhanh.

## v0.20.1 · Auto theo game và tự lùi khi mất ổn định

MousePolicy.Matching lọc theo máy, game, màn hình, kích thước, video, cấu hình chuột và 30 ngày. Mỗi phiên chỉ tính một lần. LearnWorker tắt mặc định, cho phép so chéo hai cách xử lý khi LearnRate bật và LookHz bằng 0. Giữ chuẩn p95, p99, FPS và nhiệt của v0.19.0. Tốc độ gói ước tính chỉ phản ánh lúc lia.

RateWatch xét các mốc cách nhau tối thiểu 256 nhịp có dữ liệu. Sau 3 lần liên tiếp vượt ngưỡng p99, trễ hẹn, ghi socket, giảm số gói, nhịp hoặc FPS có chuyển động, chặn lựa chọn đã học khi khóa F1 tiếp theo. Ngưỡng nhiệt 43 °C không cần chờ đủ ba lần. Xóa chặn khi đổi luồng video, ứng dụng, kích thước hoặc màn hình. Không ghi đè bộ phím gốc.

## v0.21.0 · Esports và độ đều khung hình

VideoPolicy giữ nguyên chỉ số của các preset cũ. Esports và Competitive dùng đệm 0 ms. Các mức Auto ở 60/90/120 FPS cho Esports là 12/15/18 Mbps, Performance 16/22/28 Mbps và Balanced 20/27/35 Mbps. Quality tự giới hạn 90 FPS, Light 60 FPS. Ưu tiên giá trị thủ công và cấu hình đo được. Khi tự điều chỉnh độ trễ thấp, MonitorPolicy xét thêm 12 mẫu liên tiếp có ít nhất 20 khung, bỏ từ 5% đồng thời CPU từ 80% hoặc GPU từ 90%. Xóa chuỗi khi ngắt mẫu trên 5 giây. Vẫn chờ đủ 30 giây và tránh khởi động lại khi đang điều khiển trong chế độ FPS, trừ khi quá nhiệt.

StreamWindow dùng vòng đệm 30 mẫu scrcpy, đợi 10 mẫu và xóa khi gián đoạn trên 5 giây, đổi hình, mở trình sửa hoặc đang đo phản hồi. p10 tính theo mẫu FPS. LateIntervals dùng thứ tự khoảng thời gian ban đầu từ từng nguồn, đếm chuỗi vượt 1,5 lần trung vị và cộng phần vượt trung vị trong từng chuỗi. Nhịp chụp Windows có thể lặp hình. Đồ thị WPF chỉ dựng khi đang xem trang Theo dõi, dùng mẫu mới nhất khi trở lại.

TuneReport.CanSwitchDecoder yêu cầu cặp USB thật cùng RunId, model, codec, cap, texture, thời lượng và số mẫu tương đương, nhiệt an toàn và nhận diện đúng software với d3d11va. Ngưỡng cải thiện là p10 thêm 4 FPS, tỷ lệ bỏ giảm hơn 1 điểm phần trăm hoặc CPU giảm ít nhất 5 điểm phần trăm với GPU còn dư. Không chấp nhận p10 thấp hơn, trung bình mất hơn 1 FPS hay tỷ lệ bỏ tăng hơn 0,1 điểm phần trăm. TuningProfile chỉ đổi bộ giải mã khi người dùng chọn riêng trong Auto và thông số khớp bài đo.

## v0.21.1 · Cập nhật khi ADB đang chạy

Từ 0.21.1, EngineDirectory trong Directory.Build.props gồm phiên bản scrcpy và 12 ký tự đầu của SHA-256 gói gốc. MSBuild đặt tệp dưới engine/<EngineDirectory> và ghi cùng tên vào AssemblyMetadata. Android.Folder luôn đọc khóa của assembly đang chạy. Không dò engine phẳng còn tồn tại sau nâng cấp. setup.ps1 xác nhận tên khớp mã băm. package.ps1 đối chiếu từng tệp với ZIP gốc. Công cụ tích hợp chỉ thay adb trong bản sao riêng.

compile-installer.ps1 sinh bảng SHA-256 và danh sách gỡ đúng tệp trong gói. Setup giữ AppId và cài theo người dùng, tắt tự đóng tiến trình. PrepareToInstall giải nén vào thư mục tạm, kiểm tra mã băm, thăm dò quyền ghi và xóa với OPEN_EXISTING, đợi tối đa khoảng 2,4 giây cho từng tệp đang bận rồi sao lưu các tệp khác nội dung. ssInstall ghi một tệp tạm cùng thư mục, xác minh và đổi tên bằng MoveFileExW. EXE được xử lý cuối. Kiểm tra lại toàn bộ trước khi Inno ghi thông tin cài đặt. Nếu lỗi ở bước này, Abort làm Setup trả lỗi. DeinitializeSetup phục hồi các tệp đã ghi theo thứ tự ngược nếu chưa tới ssPostInstall. Tệp cũ ngoài danh sách, gồm ADB dạng phẳng, không bị thay. Tệp cấu hình riêng nằm ngoài phạm vi cài đặt.

Mỗi lượt đổi tên chỉ áp dụng cho một tệp. Sao lưu có hiệu lực trong lúc Setup chạy. Mất điện, cưỡng bức dừng Setup hoặc tệp bị khóa lại ngay lúc khôi phục có thể cần chạy lại bộ cài. Không dùng kill-server và không yêu cầu quyền quản trị để xử lý khóa DLL.

## v0.21.2 · Chẩn đoán và tự nối lại điện thoại Android

App/ConnectPage.cs nhận WM_DEVICECHANGE tại cửa sổ ứng dụng, gom thông báo trong 450 ms và duy trì quét dự phòng mỗi 4 giây. Dừng quét khi chiếu, đo, cập nhật hoặc đóng. Core/Connection.cs tách trạng thái Windows, ADB và Android. Ưu tiên lựa chọn còn hiện diện, sau đó điện thoại USB sẵn sàng. Dạng USB suy ra từ định danh ADB, không chứng minh đây là máy thật. Bài đo tự động vẫn kiểm tra máy vật lý riêng.

UsbInventory đọc devnode USB hiện diện bằng SetupAPI và Configuration Manager trong tác vụ nền. Chỉ xét mã sự cố ADB khi có bằng chứng về giao diện ADB. MTP hoặc WPD riêng không đủ kết luận thiếu driver. Mã 28 gợi ý thiếu driver và 22 là đã tắt. Mã hãng chỉ gợi ý khi nhận diện được, cho phép chọn thủ công. Các giao diện USB tổng hợp của Windows không ghép theo serial với thiết bị ADB và có thể thuộc máy khác.

ConnectionScan đọc lại danh sách trước khi chạy adb -s cho đúng một thiết bị USB offline liên tiếp hoặc khi người dùng chọn thử lại. Giới hạn một lần mỗi phút, không reconnect offline diện rộng, không tắt máy chủ, không cài driver hay tự cấp quyền. Nếu không đọc được API, thử lại sau 1,2 giây rồi đặt lịch 4, 8, 16 và tối đa 32 giây ngay cả khi danh sách không đổi. Yêu cầu quét thủ công bỏ qua chờ đọc API. ConnectionReport chỉ giữ enum, số lượng và trạng thái, không truyền lệnh hoặc dòng lỗi gốc sang tệp TXT.

## v0.21.3 · Nhả phím an toàn khi đổi cửa sổ

Surface kiểm tra InputActive trước khi nhận thao tác. CommitKey kiểm tra lại trong InputGate và hủy cả nhóm nếu mất focus, tránh gọi Key(false) để kích hoạt TapMode.Release. TouchEngine nhả trực tiếp trên Dictionary.

## v0.22.0 · Nhận chuyển động chuột trên luồng riêng

RawMousePump dùng cửa sổ chỉ nhận thông điệp khi bật Worker. Đăng ký chuột foreground, đọc gói WM_INPUT hiện tại trước khi rút tối đa 64 gói chờ bằng GetRawInputBuffer. Kiểm tra chủ phiên, khóa F1 và foreground trong InputGate. Các nút vẫn đi qua WPF. LookFrames chia tối đa 32 bước cho bốn đoạn. TouchLink giữ FIFO và dừng gom sau biên chạm.

## v0.22.1 · Chuyển độ nhạy ngắm và hướng di chuyển

TouchEngine dùng thời gian đơn điệu cho ADS và nhịp cử chỉ cho cần di chuyển. Khi nhấn hướng khác giữa đường, lấy vị trí hiện hành và giữ ID của cần. F1 hoàn tất chuyển hướng đang giữ. Mất focus hủy tất cả. MousePreset lưu AdsMs cùng thông số DPI, X/Y, hệ số chuột phải và lớp.

## v0.23.0 · Ổn định khung hình khi chơi FPS

VideoPolicy bổ sung bốn chế độ FPS và giữ thứ tự enum cũ. MonitorPolicy dùng tối thiểu 20 mẫu chuyển động, p10 thấp, ít nhất sáu lần tải cao trùng bỏ khung và kiểm tra lại mẫu hiện tại. Xóa cửa sổ khi đổi cỡ, đo hoặc ngắt mẫu. So sánh codec xét thời lượng và số mẫu.

## v0.23.1 · Phân tích độ trễ khi chơi

LatencyAdvice đánh giá từng tín hiệu độc lập, bỏ qua khứ hồi cũ hơn 60 giây, cần 100 mẫu cho chẩn đoán thời gian ghi và nhịp chuột. VisualResponse ghi khoảng quan sát, loại phản hồi có khoảng lấy mẫu hoặc xác nhận quá 34 ms. Xóa mẫu khi phát hiện đổi game, màn hình hoặc kích thước. Không lưu điểm ảnh.

## v0.24.1 · Tách vùng lia và nút bắn

LookArea tính khung chữ nhật an toàn trong vùng đã chọn, tách hai nửa khi gốc lia và cần nằm khác bên. Cắt thêm khoảng bảo vệ theo tỉ lệ khung hình quanh D-pad và các điểm Fire, kể cả trước lúc bấm. Cả DOWN, MOVE và lần đặt lại điểm neo đều dùng cùng giới hạn. Khi không còn vùng đủ rộng, bỏ qua lia. MouseSetup phiên bản 4 đưa thông tin cần và nút bắn vào khóa học nhịp.

Binding.Fire là thuộc tính tùy chọn của Tap giữ liên tục, tương thích nhóm nhiều điểm. PlaceFire ưu tiên điểm Pan của CFG khi bấm thẻ, giữ nguyên nhóm và cử chỉ xung đột. Surface chuyển vị trí con trỏ đã bắt về tọa độ chuẩn hóa. BeginFireDrag lưu gốc lúc nhấn, Pointer tính chênh lệch mỗi nhịp rồi dùng Look. Nhả phím chỉ nhấc lượt lia tạm của nút đó. Khi F1 khóa, chỉ Raw Input điều khiển Look. F4, mất tiêu điểm, mất bắt chuột lúc rê tự do và ngắt phiên hủy các điểm còn lại qua Release.

## v0.24.0 · Auto FPS theo game qua USB

PlaybackTrial xét hồ sơ game USB Auto tối đa 30 ngày, cùng trần, bitrate và cỡ ảnh, có điều kiện nhiệt và khứ hồi. Tách thử codec H.264 hoặc H.265 khỏi đổi bộ giải mã. Giữ cấu hình gốc sau hai phiên độc lập kém ổn định. Cho phép khôi phục trong phiên khi mở lỗi hoặc khi áp lực kéo dài. Học chuột vẫn đi qua MousePolicy và RateWatch.

## v0.24.2 · Giữ chung một điểm bắn

SharedFire dùng khóa tọa độ chuẩn hóa của Fire khi vào phiên, cùng bảng chủ sở hữu cho phím đơn và từng thành viên nhóm. Chỉ Tap giữ tức thì dùng chung. Kiểm tra sức chứa trước toàn bộ nhóm. Release xóa chủ sở hữu và nhả mỗi ID đúng một lần. SuggestedFire được suy ra khi đọc, không ghi dư vào JSON.

## v0.25.0 · Khóa chuột tạm khi bắn

FireLock thuộc FpsControls. Surface chỉ bật khóa tạm cho điểm Fire đã nhận thành công, tách khỏi kéo tự do. Khi nhả, InputGate giữ thứ tự gửi phần lia còn lại, nhả điểm bắn và nhấc ngón Look. Trả vị trí chuột chỉ khi vẫn có focus. Đặt lại ngón ở biên giữ trục vuông góc. Không khởi động lại chuyển hướng có cùng đích.

## v0.25.1 · Độ trễ khi vừa chạy vừa bắn

InputContext đánh dấu trạng thái phối hợp ngay trước hoặc sau cạnh tạo gói. MovingShot chỉ đánh dấu phần lia trong lúc cả cần, Fire chuột phải và Look đang hoạt động. TouchLink ghép theo FIFO, giữ mốc Raw và mốc phối hợp cũ nhất riêng. Histogram của cả phiên tính p99 từ 100 mẫu và không lưu đường đi hay phím. Đọc thống kê phiên ngoài InputGate.

## v0.26.0 · Giữ nhịp hình trong giao tranh

MonitorPolicy nhận thời gian phiên để tránh mở lại video giữa hai loạt bắn. Mỗi mẫu vẫn cần lý do mới. Với SmartFps, phát hiện tải PC khi có bỏ khung kể cả khi kính đang hoạt động. PerformanceStudy.MotionCost yêu cầu ba lượt ABBA có cùng RunId, cấu hình, giải mã, nhiệt độ hợp lệ, nhịp nguồn tương đương và ADB ổn định. Chỉ lưu kết luận theo điện thoại và ứng dụng. PlaybackTrial giới hạn báo cáo trong 30 ngày và thử một thay đổi trong một phiên.

## v0.26.1 · Điểm chạm và độ trễ khi giao tranh

FingerView chụp tối đa 10 điểm từ TouchEngine khi giữ InputGate. CombatHud lấy mẫu theo Follow khoảng 33 ms, dùng bộ đệm cố định, vẽ lại khi có thay đổi và không chặn chuột. Khi tắt không sao chép tọa độ. WPF đo riêng với video, không lấy ảnh game. Live dùng lại số liệu cùng phiên của bảng Theo dõi, tách mẫu theo thao tác và giao tranh.

## v0.27.0 · Thiết lập FPS một lần và tập chạy, bắn, lia

ShooterProfile xác thực trên bản sao, giữ nguyên vị trí, DPI, độ nhạy, codec và các liên kết ứng dụng. Tái sử dụng bộ có nội dung trùng. Không ghi đè cử chỉ xung đột. TouchEngine.CombatDrill nhận trạng thái dưới InputGate sau phím và khi đã gửi chuyển động vào hàng đợi, kiểm tra ID cần và điểm bắn qua cả hai hướng, không tạo input. Overlay giới hạn bài tập trong hai phút, kết thúc khi mất tiêu điểm, đổi bộ hoặc chuyển sang gõ chữ. Không lưu chuỗi phím hay vị trí. Tài liệu vận hành tại docs/FPS.md.

## v0.27.1 · Cập nhật trong ứng dụng và tự mở lại

UpdateBundle chọn tên gói từ hai phiên bản và kiểm tra chữ ký ECDSA P-256 cũ, SHA-256 của danh mục và gói. Gói ZIP đầy đủ vẫn dùng được khi không có gói riêng. UpdateWorker sao chép runtime cục bộ vào thư mục con ngẫu nhiên, bắt tay với tiến trình cha, đợi thoát, kiểm tra lại gói và dùng UpdateFiles để thay tệp. Thư mục hồ sơ và bộ máy Android không được sao chép vào worker. Thử khởi động bằng --update-probe không mở ADB. Chỉ xử lý phiên bản cao hơn.

## v0.28.0 · Tải trực tiếp các tệp thay đổi

scripts/build-deltas.ps1 so sánh danh mục đích với các danh mục cũ được ký gián tiếp qua SHA256SUMS.txt. Tên gói ghép phiên bản đích và phiên bản đã cài. Gói không chứa lệnh hoặc URL thực thi. UpdateFiles.MatchesBase kiểm tra phần giữ nguyên trước khi đóng cửa sổ. Cả worker và trình tải đều xác minh gói. Tests/UpgradeReplay.cs thử cập nhật trên bản sao rồi đối chiếu với toàn bộ ZIP đích.

## v0.28.1 · Khôi phục bản cũ khi cập nhật gặp lỗi

UpdateFiles sao lưu tệp thay đổi, thay EXE cuối cùng, hoàn tác theo thứ tự ngược và kiểm tra SHA-256 từng tệp đã phục hồi. Nếu khôi phục thiếu, RecoveryException giữ thư mục làm việc để sửa. Worker chờ tiến trình thử riêng và tín hiệu cửa sổ chính bằng tên riêng theo lượt. Cửa sổ chưa cho tương tác trước khi xác nhận. Không dừng tiến trình ADB. Chỉ dọn gói tải đã dùng sau thành công.

## v0.29.0 · Tự tải gói thay đổi khi rảnh

UpdateSchedule điều phối DispatcherTimer, tác vụ nền có thể hủy và trạng thái thông báo của cửa sổ. UpdatePolicy trong Core lọc nội dung hiển thị và quyết định khi nào có thể tải trước. Nút cập nhật chờ tác vụ nền kết thúc và xác minh lại gói đã chuẩn bị. Chỉ người dùng mới khởi động bước áp dụng. UpdateWorker kiểm tra đường dẫn gỡ cài đặt trước khi cập nhật phiên bản trong HKCU. Mỗi gói chênh lệch được kiểm tra bằng UpgradeReplay với tình huống lỗi khởi động, phục hồi tệp cũ và nâng cấp thành công.

## v0.29.1 · Kiểm tra chạy, bắn và lia hai chiều

CombatDrill giữ bước đầu tiên bị ngắt. FireChecks thử cả hai chiều lia và kiểm tra điểm chạm khi đổi hướng.

## v0.30.0 · Gom bước lia khi có hàng đợi

Chỉ giảm số MOVE bên trong vùng lia khi socket còn ít nhất hai lô chờ. Giữ từng đoạn đổi hướng và xử lý mép vùng theo đường cũ.

## v0.31.0 · So sánh FPS và kích thước hình khi đo USB

PerformanceStudy lưu SmallerFrame riêng với ba mức FPS, giữ bitrate, codec và trần của lượt đối chiếu. Kết quả giảm kích thước chỉ để tham khảo; bộ lọc kiểm tra run, decoder, mẫu, nhiệt và chiều ảnh.

## v0.31.1 · Nhãn phím và thanh công cụ khi chiếu

Surface dùng cùng hình học khi chỉnh và khi chơi. Hai trạng thái hiển thị độc lập theo phiên và không can thiệp kênh điều khiển.

## v0.31.2 · Chẩn đoán khi chạy, bắn và lia

CombatDrill ghi thời gian tương đối từ đầu bài tập. Hàng đợi dồn khi còn ít nhất hai lô chờ tại thời điểm quan sát. Đặt lại lia ở mép có thể diễn ra bình thường.

## v0.32.0 · Bảng điều khiển FPS gọn trong phiên chiếu

ToolsPanel dùng chung bảng nhanh cho phiên chiếu và bộ chỉnh. Các thanh trượt dùng cùng dữ liệu với phần chi tiết. Cảnh báo khi khung vẽ chứa tâm cần hay nút bắn.

## v0.33.0 · So sánh đầu và cuối phiên chơi FPS

PlayJournal tách thống kê theo từng đoạn chơi, loại thời gian chỉnh phím. Mẫu độ trễ giao tranh được tổng hợp cả đoạn. p99 cần 100 mẫu. Kiểm tra cuối lượt trong PlayRun.Stable ngăn tự học từ cấu hình hụt FPS cuối lượt.

## v0.33.1 · Bắn và ngắm bằng hai nút chuột

PairMouse gán vai trò theo điểm, bảo toàn tọa độ khi đảo nút. Ưu tiên lấy lại điểm ngắm từ CFG, nếu hai điểm trùng nhau dùng vị trí tạm và người chơi có thể kéo lại.

## v0.34.0 · Lia liên tục và đo nhả từng nút chuột

LookFrames giữ đường xử lý đổi hướng. Integration thử tám thứ tự bắn, ngắm, nhảy, đảo chéo và nhả.

## v0.34.1 · Độ nhạy riêng khi bắn và ngắm

CombatGain nội suy theo thời gian chuyển ADS. MousePreset lưu cả hai hệ số khi đổi cấu hình A/B.

## v0.35.0 · Ổn định trần FPS khi PC chịu tải

MonitorPolicy bỏ chuỗi hồi phục khi CPU từ 80% hoặc GPU từ 90%. Plan giữ codec và chế độ giải mã khi đổi mức, tránh khởi động lại giữa giao tranh, trừ ngưỡng nhiệt khẩn cấp.

## v0.35.1 · Đối chiếu phiên chơi và độ trễ

PlayJournal đánh dấu trạng thái hiệu ứng khi đồng nhất. So sánh phản hồi yêu cầu cùng luồng video. Phản hồi theo điểm ảnh bắt đầu từ lúc tạo chạm, không đo thời gian cơ học của chuột.

## v0.36.0 · Tối ưu FPS và hai nút chuột trong một bước

ShooterProfile.Apply làm việc trên bản sao, giữ vai trò đã gán và dùng PairMouse trước khi ghi. BeforeShooter lưu mốc đầu tiên theo thiết bị. Restore chỉ khôi phục trường cấu hình liên quan. Smart FPS và MousePolicy tiếp tục sử dụng lịch sử phù hợp.

## v0.36.1 · Tách nguồn lia khi dùng nhiều chuột

MotionSource lọc theo handle tạm của gói tương đối trên cả luồng UI và luồng độc lập. Không lưu handle.

## v0.37.0 · Hiệu chuẩn X/Y theo màn hình Android

HorizontalFactor dùng tỷ lệ vùng cảm ứng đã xoay, độc lập với kéo giãn cửa sổ. Chỉ bù X khi được chọn. Góc quay trong game còn tùy góc nhìn và xử lý riêng của game.

## v0.37.1 · Giữ quãng lia khi camera chạm mép

CarryFraction chuyển phần lẻ theo lưới pixel thực khi tạo lại điểm Look. Không thay đổi vị trí bắn, ngắm hoặc WASD. Bỏ bù nếu bước tiếp theo vượt biên.

## v0.38.0 · Giảm tồn đọng khi lia và bảo vệ độ trễ

MovePressure chỉ xử lý gói Raw cũ. Từ 12 ms cho phép sai lệch hướng nhỏ tối đa 0,25 pixel tại điểm giữa. PlayPolicy giữ thứ tự ưu tiên FPS rồi kích thước trong các mức đã đo và kiểm tra cả đuôi độ trễ giao tranh.

## v0.38.1 · Theo dõi độ ổn định khi chơi lâu

PlayJournal chụp tối đa ba PlayCheckpoint cho một đoạn liên tục. Chỉ dùng mẫu FPS theo giây để tính trung bình và p10. Không suy ra 1% Low từ log scrcpy. Thời gian gửi là ảnh chụp cửa sổ đo tại mốc.

## v0.39.0 · FPS Competitive · điều khiển và hiệu chuẩn

CompetitiveDialog chỉnh bản sao của ShooterProfile.Prepare. Verify mô phỏng bốn chạm bằng TouchEngine không có kết nối. Chỉ Apply sau khi kiểm tra. LookArea loại trừ vị trí ADS ở lớp chính cho cả chỉnh và chơi khi PairedMouse bật.

## v0.39.1 · Chặn chuyển động cũ sau khi khóa lại chuột

Nhánh WM_INPUT trên giao diện so tuổi thông điệp với thời gian giữ khóa, xử lý tràn bộ đếm. Luồng độc lập vẫn kiểm tra đúng đối tượng nhận và cửa sổ foreground.

## v0.40.0 · Độ nhạy X và Y theo trạng thái

VerticalGains tùy chọn được lưu trong bản đồ và MousePreset. CombatGain lấy cùng một thời điểm chuyển ADS cho cả hai trục.

## v0.40.1 · Lia liên tục qua mép vùng camera

RestartAxis dùng quãng rê theo bề rộng vùng cho phép và nhịp gửi. Áp dụng khi FireLock bật. Không thay đổi thời gian giữ nút bắn hoặc ngắm.

## v0.41.0 · Giảm tính toán khi lia và thêm đệm 4 ms

Vùng lia được lưu theo điểm neo, bản đồ phát và tỉ lệ. Trình chỉnh sửa luôn tính lại.

## v0.41.1 · Auto xét tải dài hạn và độ trễ giao tranh

PlayPolicy giữ phạm vi thiết bị, game và chế độ hiện tại. Xét p95 phản hồi và p95/p99 chuột cùng cấu hình, tải CPU/GPU kéo dài, nhiệt và hàng đợi ở mốc 15/30/60 phút.

## v0.42.0 · Phòng thử quỹ đạo chuột trong FPS Competitive

AimTrial cấp mẫu một giây vào LookFrames và TouchEngine bằng đồng hồ riêng. MouseLab vẽ đầu ra từng bước theo tỉ lệ, bỏ dịch chuyển do nhấc và neo lại. Không gửi chạm ra Android.

## v0.42.1 · Thanh công cụ cửa sổ chiếu

Overlay giữ một PlaybackToolbar duy nhất. PlaceTools chuyển nó giữa ToolSlot trong PlayerWindow và lớp phủ khi đổi F11. FitCaption thu gọn nội dung theo chiều rộng. Follow chỉ thử lấy lại tiêu điểm khi cửa sổ video của phiên đang ở phía trước. HasInputFocus vẫn bắt buộc trước khi gửi thao tác.
