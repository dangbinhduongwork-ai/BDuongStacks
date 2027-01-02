# v1.52.0 · So sánh FPS khi bật và tắt GPU Super Sharp

Đo riêng USB và Wi-Fi, cùng game, điện thoại, cảnh, GPU, tần số, kích thước, bitrate và codec. Từng chế độ tắt, Lite và đầy đủ chạy ba lượt 10 phút xen kẽ cùng phiên dài 30 phút để xét nhiệt. Xuất CSV thủ công theo QUALITY.md. Ghi riêng p95 và p99 đường chuột trên PC, kiểm tra độ trễ bấm đến hình và các lần nhả ngón. Không dùng mô phỏng thay kết quả này.

# v1.51.0 · Phục hồi USB khi máy nóng lại giữa chừng

Quan sát nhiệt độ và trần qua các nấc tự động, không chủ động làm nóng máy. Khi đang chơi, thiếu mẫu nhiệt hoặc có tắc nghẽn, không tăng. Với Wi-Fi, so thông số đang dùng với mục tiêu trong Theo dõi và xác nhận không mở lại video khi đã hết lượt thử.

# v1.50.0 · Auto tách nhịp chuột và phản hồi theo đoạn chơi

Với tùy chọn lưu được bật thủ công, thử chuyển ứng dụng rồi quay lại và đổi màu GPU. Kiểm tra số nhịp, tỷ lệ trễ và số mẫu sau khi nhận diện lại game. Kiểm tra không có lịch sử mới khi tắt tùy chọn.

# v1.49.0 · Giữ quãng lia khi chuột gửi không đều

Thử khi chuột 125 Hz, 500 Hz và 1.000 Hz. Giữ đi chéo, bắn và ngắm, nghỉ lia 0,88 giây, 1 giây rồi 5 giây. So cùng quãng X/Y, đảo hướng, đổi DPI, mất focus, khóa lại. Thử riêng cú đầu ngay sau khi mở ứng dụng.

# v1.48.1 · Hoàn tác bộ phím giữ nguyên GPU theo game

Lưu bộ phím rồi chỉnh độ nhạy. Bỏ liên kết GPU game A và chỉnh độ nét game B. Hoàn tác bộ phím và khởi động lại. Chỉ độ nhạy và liên kết phím được quay lại. Kiểm tra cả USB và Wi-Fi.

# v1.48.0 · Đọc đúng số liệu chuột khi đổi bộ lọc GPU

So GPU tắt, Lite và Super Sharp cùng cảnh trên USB và Wi-Fi. Đổi màu sau khi đã lia, dừng chuột hơn hai phút trước mốc 15 phút. Kiểm tra không còn p95 cũ, số lần đặt lại bắt đầu từ 0. Đối chiếu mốc 30 và 60 phút sau khi di chuột.

# v1.47.0 · Chỉ học từ đúng ứng dụng đang chơi

Khi tự nguyện bật lưu, chuyển từ game A qua màn hình chính rồi trở về A hoặc game B. Kiểm tra lịch sử và các khoảng mất định danh. Với tùy chọn tắt lưu, không được có tệp mới.

# v1.46.0 · Phục hồi FPS sau nhiều lần máy nóng

Kiểm tra lúc mở máy nóng và hai lần nguội lại theo điều kiện tự nhiên. So trần và FPS hiển thị, kiểm tra lúc chơi, lúc nghỉ, Wi-Fi mất RTT, GPU quá tải và giới hạn thủ công. Không cố làm nóng thiết bị.

# v1.45.0 · Lia lại ổn định sau khi dừng chuột

Giữ W+D, bắn và ngắm. Đối chiếu cùng lần lia X và Y sau nghỉ 80, 118 và 119 ms ở Precision, Custom, Fine, Adaptive. Đảo chiều, nhả từng nút và đổi cửa sổ. Đo p95 và p99 tại socket PC riêng với phản hồi màn hình.

# v1.44.1 · Bảo vệ hồ sơ và lựa chọn lưu lịch sử

Dùng thư mục thử. Đổi X từ 1,72 lên 1,90, đổi FPS, khóa từng bản sao rồi mở lại. Thử làm hỏng bản chính trong thư mục thử. Kiểm tra X 1,90, lịch sử tắt và hoàn tác vẫn có X 1,72.

# Đối chứng trên điện thoại thật từ v1.12.0

## v1.44.0 · Phục hồi Wi-Fi sau khi điện thoại nguội

Không chủ động làm nóng máy. Nếu mở Wi-Fi ở mức 60 do nhiệt, thử khi pin đã nguội, có đo RTT và cửa sổ chiếu có tiêu điểm. Kiểm tra không tự mở lại khi giữ W+D, bắn, ngắm và lia. Mở khóa và nghỉ trên 3 giây sau ít nhất 90 giây ổn định. Thử riêng trần thủ công, màn 90 Hz, mức đo theo game và RTT lỗi.

## v1.43.0 · Tách độ trễ chuột theo từng đoạn GPU

Bật lưu GPU và lịch sử đúng kết nối. Lia liên tục, đổi màu, để yên ít nhất 30 giây rồi đổi sang Gốc và lia lại. Đoạn giữa phải thiếu số liệu chuột. Kiểm tra B để trống khi chỉ có một phiên.

## v1.42.0 · Auto kiểm tra độ phủ và nhận diện game khi đo

Thử game A 90 giây rồi game B. Kiểm tra đặt lại và nhãn khi mất nhận diện. Tắt lịch sử, bấm đo rồi hủy. Kiểm tra không có lượt lưu mới. Dùng Integration để kiểm tra 120 báo cáo trong 60, 120, 239, 477 và 596 giây.

## v1.41.0 · Giữ quãng lia ngắn khi chuột gửi dồn

Giữ đi chéo, bắn và ngắm, thử lia ngắn và đảo X/Y. Kiểm tra trên chuột 125 và 1.000 Hz. Đối chiếu với Competitive hoặc Raw, thử nhả từng nút và Alt-Tab.

## v1.40.1 · Bảo vệ hồ sơ khi không đọc được tệp

Khóa đọc hồ sơ đã tắt lịch sử USB và chọn 90 FPS, mở ứng dụng. Thử cập nhật, đổi máy, thoát, mở khóa và đọc lại. Kiểm tra dữ liệu còn nguyên và đúng điện thoại. Sau khi đổi FPS, thử khôi phục bộ phím.

## Đối chứng sau v1.40.0

Với từng đường USB và Wi-Fi, chạy riêng scrcpy gốc, BDSharp tắt lọc, Lite và Super Sharp. Giữ cảnh, codec, kích thước, bitrate, đệm, nguồn điện và màn hình nhất quán. Ghi lại card thực tế, mức nhiệt đầu và cuối cùng trần FPS. Nếu cần lịch sử, bật đúng đường truyền và chọn lưu riêng GPU. Kiểm tra mốc 15, 30, 60 phút. Thử tắt lưu và kiểm tra không phát sinh bản ghi mới.

Bắt đầu lượt ba phút, khóa F1 ở giây thứ năm, giữ W+D, bắn phải và ngắm trái, lia X/Y rồi nhả hai nút theo hai thứ tự. Lặp lại khi Windows gom nhiều sự kiện. Phân biệt p95/p99 tới lúc ghi trên PC với bấm đến hình từ camera tốc độ cao. Thử mất tiêu điểm, đổi màu và đổi chế độ giữa phiên để kiểm tra tách đoạn. Tải lại lịch sử và thử xóa với hồ sơ thử.

## Ghi đối chứng từ v1.36.0

Dùng cùng cảnh tập có chuyển động. Chạy từng cấu hình riêng, ghi model (bỏ serial), phiên bản Android, game, cảnh, mức FPS trong game, nguồn điện, Hz điện thoại và màn hình PC. Ghi codec, kích thước, bitrate yêu cầu, đệm, GPU và trần video. Giữ máy nguội giữa các lượt. Dừng nếu có cảnh báo nhiệt. Một ô trống nghĩa là chưa đo.

| Đường truyền | Bộ lọc | Thời lượng · TB / p10 FPS · % bỏ | 1% thấp · p99 khung PC | p95 / p99 lia bốn điểm · số mẫu | Mở lại · nhiệt đỉnh | Mốc 15 / 30 / 60 phút |
| --- | --- | --- | --- | --- | --- | --- |
| USB | Gốc | | | | | |
| USB | Lite | | | | | |
| USB | Super Sharp | | | | | |
| Wi-Fi | Gốc | | | | | |
| Wi-Fi | Lite | | | | | |
| Wi-Fi | Super Sharp | | | | | |

Dùng **Kiểm tra hiệu năng** cho từng lượt ngắn. Khi đo dài, dùng các mốc lịch sử nếu đã cho phép, hoặc ghi tay tại các mốc. Đếm số lần mở lại trong cả phiên và ghi riêng thời điểm thử. Nếu Auto đổi luồng, không gộp số liệu hai luồng. Lặp lại với thứ tự đảo ngược. Dùng camera tốc độ cao để đo riêng từ nút vật lý tới thay đổi hình ảnh.

## Quy trình cơ bản

Chưa có số đo game trên Android thật cho đợt v1.8.1 đến v1.12.0. Chạy riêng USB và Wi-Fi trên máy 60, 90 và 120 Hz. Ghi model, Android, phiên bản, màn hình PC, loại kết nối, thời lượng, game và cảnh thử. Lưu codec, chiều ảnh, bitrate, đệm, trạng thái GPU, nhiệt độ, Hz lúc đọc và trần đầu phiên. Thử Auto và trần cố định riêng. Giữ tùy chọn đo, lịch sử theo người dùng. Chỉ dùng dữ liệu đã đồng ý lưu.

1. Dùng Bắt đầu chiếu, so cùng một cảnh và lần lượt chọn Thi đấu, Cân bằng, Chất lượng cao. Kiểm tra lại khi màn hình Android đang ở 60 Hz trên máy báo hỗ trợ 120 Hz. Ghi tách biệt nhịp video và FPS trong game.
2. Trong phòng tập cho phép, giữ W+D, chuột phải bắn, trái ngắm, lia X rồi Y và đảo A/D. Nhả hai nút theo cả hai thứ tự, thử mất focus. So quãng rê đến cùng mốc ở 5, 20, 40 cm/s theo từng trục, cùng DPI, cùng chế độ ngắm. Mức 3% là mục tiêu riêng cho quãng rê. Muốn so thời gian từ bấm đến hình phải đo riêng, chẳng hạn bằng camera tốc độ cao.
3. Với lịch sử đã bật, thử phiên một giờ và đọc các mốc 15, 30, 60 phút trong Theo dõi. Nếu thiếu hơn 5% số mẫu một giây, thừa hơn 5% hoặc thiếu một mốc, không kết luận đủ giờ. Khi không rõ tần số đang dùng, chỉ đánh giá luồng video. Tách p95 trên PC với độ trễ từ bấm đến hình. Không chủ động làm nóng thiết bị để thử cảnh báo.

## Đối chiếu qua USB và Wi-Fi từ v1.15.0

- Mở Theo dõi và dùng nút đo 15 giây. Có thể giữ nguyên tùy chọn tự đo hay đo chuyên sâu USB. Đo Wi-Fi luôn do người dùng bấm. Giữ nguyên cảnh chuyển động, chiều xoay và chế độ nguồn. Đợi hình ổn định trước mỗi lượt.
- Để so sánh, dùng một điện thoại đã có hồ sơ USB và được nhận diện qua Wi-Fi, cùng lần mở ứng dụng. Đo mỗi đường một lần trong 20 phút. Chọn trần, bitrate, đệm, codec, giải mã và kích thước giống nhau. Phải đọc được cùng Hz, pin dưới 43 °C và chênh tối đa 3 °C. Không mặc định hai preset cùng tên có cùng thông số.
- Công cụ tính chênh lệch theo Wi-Fi trừ USB. FPS trung bình và p10 cao hơn thường tốt hơn. Khứ hồi ADB p95 cao hơn cho thấy đường truyền chậm hơn trong bài đo. Mỗi lượt cần đủ 31 mẫu ADB, đủ mẫu video và có chuyển động. Máy không tự xác định hai cảnh chơi giống nhau. Lặp lại theo thứ tự ngược trước khi kết luận.
- Hai kết quả nhanh được lưu riêng tại thư mục dữ liệu ứng dụng trong `last-measurement.json` và `last-wifi-measurement.json`. Cặp so sánh chỉ ở trong bộ nhớ của lần mở hiện tại. Bài thử không gửi phím, không ghi video và không thay cấu hình người dùng. Không dùng cho đánh giá tác động của bộ lọc hay để suy ra thời gian từ bấm đến hình.

## Đo từ bấm đến hình bằng video ngoài

Dùng một camera quay được nút chuột và vùng hình thay đổi trên PC trong cùng khung. Đặt tốc độ thu cố định. Tránh nội suy khung, video bỏ khung, nén thời gian hoặc mốc bị che. Ghi độ phân giải, FPS gốc của camera, Hz màn hình PC, cấu hình game và điều kiện chiếu. Cùng một thao tác và cảnh cho cả hai lượt. Không đưa video cá nhân vào Git.

Trong **Theo dõi → Ước tính từ bấm đến hình bằng video quay chậm**, nhập FPS thu thực (30 đến 2000) và các cặp số khung dạng `40-52 90-103`. Mốc đầu là lúc thấy nút bắt đầu nhấn xuống, mốc sau là thay đổi hình đầu tiên do thao tác. Tính thời gian theo chênh số khung nhân 1000 rồi chia FPS thu thực. Một khung 240 FPS dài khoảng 4,17 ms. Tránh kết luận khi chênh lệch nhỏ so với một khung hoặc khó xác định mốc.

Công cụ chỉ tính từ số nhập tay, tối đa 200 cặp, mỗi cặp cách nhau không quá 10 giây. Nhập riêng USB và Wi-Fi. Từ 30 mẫu có p95, từ 100 mẫu có p99. Cần thêm lượt nếu kết quả dao động. Tách các mốc này với thời gian gửi trên PC, ADB và phép thử đổi màu. Không tự động áp dụng kết quả.

### Đối chiếu với BlueStacks từ v1.20.0

1. Chuẩn bị hai lượt độc lập. A chạy BDuongStacks với điện thoại thật, B chạy BlueStacks trên cùng PC. Ghi phiên bản, máy, cảnh, thao tác, thiết lập game, DPI, tốc độ quét chuột và màn hình, trần FPS, kích thước hình, nhiệt độ, thời lượng. Với A ghi thêm kết nối, độ phân giải chiếu, codec, bitrate và bộ lọc. Thử USB và Wi-Fi riêng, mỗi lần dùng lại cùng quy trình.
2. Dùng cùng FPS quay cố định, ưu tiên 240 FPS trở lên. Quay ít nhất 30 lần bấm tách biệt ở mỗi bên. Muốn xem p99 cần ít nhất 100 lần mỗi bên. Chọn cùng dấu hiệu đổi hình, loại cảnh bị che hoặc rớt khung theo cùng quy tắc. Đảo thứ tự hai lượt và đo lại để kiểm tra ảnh hưởng nhiệt, tải và thứ tự thử.
3. Mở **Theo dõi → Ước tính từ bấm đến hình bằng video quay chậm → Đối chiếu với BlueStacks**. Nhập riêng cặp khung A và B. Xác nhận điều kiện sau khi kiểm tra. Sửa một ô sẽ hủy xác nhận. Nút **Xóa hai lượt** xóa dữ liệu đang nhập. Ứng dụng không đọc video, truy cập BlueStacks hay lưu cặp khung vào báo cáo.
4. Mỗi cột chênh lệch lấy phân vị B trừ phân vị A. Số dương nghĩa là thời gian của A thấp hơn ở phân vị đó. Không ghép lần bấm theo thứ tự, không cộng các phân vị hay cộng thêm khứ hồi ADB. Chênh p50 dưới hai khung quay (khoảng 8,33 ms ở 240 FPS) cần đo lại. Đây là ngưỡng theo độ phân giải thời gian, không phải phép kiểm định thống kê. Nếu p95 đi theo hướng ngược lại, kiểm tra các lượt phản hồi chậm.

Kết quả phản ánh toàn bộ hai hệ thống đã thử. Không suy ra tốc độ của riêng phần mềm hoặc FPS game. Nếu cần khoanh vùng phía PC, bật theo dõi đúng kết nối, đi chéo, giữ bắn và ngắm rồi lia. Xem p95 hoặc p99 của từng khâu xử lý, chờ và ghi tới socket. Dấu gạch nghĩa là chưa đủ mẫu. Không dùng các số này thay cho thời gian từ phím vật lý đến hình.

## Bảng tham chiếu v1.0.0

Chưa có bảng đo game trên điện thoại thật cho v1.0.0. Dùng phiên bản đã công khai trên GitHub và ghi đúng môi trường. Nếu chưa có thiết bị, để trống kết quả. Chọn Theo dõi và chỉ bật lịch sử khi cần theo dõi phiên dài. Có thể sao chép nhận xét khi đã kết thúc chơi.

| Nhóm Android | USB | Wi-Fi | Thời lượng cần đo |
| --- | --- | --- | --- |
| 60 Hz | Chưa đo | Chưa đo | Từ 60 phút mỗi lượt |
| 90 Hz | Chưa đo | Chưa đo | Từ 60 phút mỗi lượt |
| 120 Hz trở lên | Chưa đo | Chưa đo | Từ 60 phút mỗi lượt |

Mỗi lượt ghi model, Android, trò chơi và cảnh, phiên bản BDuongStacks, kiểu kết nối, codec, kích thước, bitrate, trần FPS, đệm, chế độ GPU, card, driver, tần số màn hình PC, DPI và nhịp chuột. Đối chứng card tích hợp Intel, AMD và NVIDIA khi có. Với GPU, so cùng cảnh Gốc và lọc. Đối chiếu khung bị bỏ, FPS p10, nhiệt và p95/p99 chuột PC, bấm đến hình bằng camera. Kiểm tra Alt+Tab, F1, đảo hướng và nhả từng nút trong bài bốn điểm. Ghi lỗi kẹt phím kể cả khi FPS đạt. Không đưa serial, IP, tên tài khoản hay hình cá nhân vào tài liệu phát hành.

Từ v1.0.0, nhận xét tự nguyện ở Theo dõi xét các cửa sổ 120 mẫu vào phút 15, 30 và 60 với trần 60, 90 hoặc 120 FPS. Mục tiêu tham khảo là trung bình từ 115/120 trần, p10 từ 112/120 trần và bỏ dưới 0,5% ở từng mốc. Đây là dữ liệu của trình phát. Đánh giá đường gửi bốn điểm riêng với mục tiêu p95 tối đa 3 ms trên PC. Các bản cũ chưa ghi phiên bản trong lịch sử.

# Phân tích phiên từ v0.44.0

Trong Theo dõi chọn Xuất CSV sau khi chơi. Chạy thủ công `pwsh -File scripts/session-summary.ps1 -Path '<đường dẫn CSV>'`. Ghi model, bản ứng dụng, cảnh thử, cáp và thời lượng riêng, không ghi serial. Thử cả hai thứ tự nhả khi đi W+D, giữ chuột phải và trái, lia chéo đổi hướng đơn trục rồi đảo sang A. Ghi nhận nếu camera giật hoặc mất ngón.

Script chỉ đọc CSV cục bộ. Tách đoạn khi đổi tham số hình hoặc chuột, gián đoạn trên 5 giây hay mốc thời gian không tăng. Bỏ mẫu đo nhịp cửa sổ khỏi thống kê video. Xem FPS trung bình, p10 theo giây khi đủ 10 mẫu, tỷ lệ bỏ, nhiệt cao nhất và khoảng từ mẫu đầu đến cuối. Mốc giao tranh là ảnh chụp tích lũy cuối có dữ liệu của phiên, kể cả khi mở lại video hoặc đo cửa sổ. Không lấy trung bình p95, không suy ra độ trễ đầu cuối hay xác nhận nguồn là Android thật chỉ từ CSV.

# Kiểm thử trên Android thật

Ghi model và phiên bản Android, không ghi định danh cá nhân. Tách USB và Wi-Fi. Ưu tiên thiết bị 60 Hz đời cũ, 90 Hz, và máy 120 Hz trở lên từ nhiều hãng. Với mỗi máy, thử H.264 mặc định rồi HEVC nếu có. Không dùng tài khoản nhạy cảm để kiểm thử.

| Bước | Cách đánh giá |
| --- | --- |
| Kết nối | Kiểm tra chưa cấp quyền, offline, cấp quyền, rút và cắm lại. Chọn đúng thiết bị khi có hai máy. |
| Điều khiển | Dùng phần mềm vẽ đa điểm, thử WASD + Space + chuột, Alt Tab, thả chuột, xoay máy, toàn màn hình và nhiều mức DPI Windows. Không còn điểm giữ. |
| Chơi bằng phím | Thử chuột 125 và 1000 Hz, nhấn F1, lia chậm rồi nhanh, Alt + Tab khi đang giữ, mở F2 và ngắt kết nối. Kiểm tra con trỏ được tự do, điểm chạm cũ đã nhả, phím im cho đến khi nhấn F1. |
| Chế độ | Kiểm tra F4 và Ctrl + Shift + T, nhập văn bản thường, tiếng Việt, Backspace. Thử UHID riêng với ứng dụng hỗ trợ chuột và phím ngoài. Ghi rõ giới hạn từng ROM. |
| Theo ứng dụng | Gắn hai bộ với hai ứng dụng, đổi qua lại, thử đổi thủ công và hủy liên kết. Kiểm tra khi sửa, khi gõ chữ và khi không nhận dạng được gói. |
| Cử chỉ | Dùng ứng dụng kiểm tra chạm để quan sát chuỗi 3 điểm, độ trễ, kéo giữ, nhả sớm, cuộn nhanh, hướng chéo và vùng chết. Kiểm tra kết thúc khi mất focus. |
| Bộ phím | Thêm, xóa, kéo, đổi phím, đổi X/Y, nhập xuất JSON, thử cấu hình CFG của người dùng. Đóng mở lại và đổi máy để kiểm tra cách ly. |
| Video | So Auto, 60, 90, 120 ở cùng cảnh có chuyển động và cùng mức cạnh dài. Tách cảnh tĩnh. Theo dõi bỏ khung, decoder, mức trần và độ đều khi lia nhanh. |
| Đo dài | Chạy 30–60 phút. Xuất CSV trước khi bắt đầu phiên khác. Ghi nhiệt độ, chế độ pin, nguồn điện, từng mốc hạ/nâng. Tách thời gian mở lại luồng ra khỏi số FPS. |
| Độ trễ | Dùng camera ≥240 fps ghi đồng thời nút vật lý và màn hình PC. Báo trung vị và p95 tối thiểu 30 lần. Không coi 1000/FPS là độ trễ phản hồi. |
| Âm thanh | Android 11 mở khóa trước khi chạy. Kiểm tra trễ tiếng, mic game, MKV có tiếng, chụp PNG. Kiểm tra không thu trên phiên bản không hỗ trợ. |
| Dừng | Dừng bình thường, rút cáp, đóng ứng dụng, kiểm tra không để lại tiến trình phiên, không mất quyền điều khiển hay treo phím. |

Khi so đối thủ phải giữ nguyên điện thoại, game, cảnh, cáp, màn hình PC, độ phân giải và codec. Dùng mẫu đo độc lập. Không dùng số FPS một mình để kết luận độ phản hồi.

## Từ v0.9.0

1. Mở ứng dụng kiểm tra đa điểm. Chọn Tap giữ trong Bộ phím, Ctrl + bấm thêm hai điểm. Giữ và thả phím, đổi lớp giữa chừng, thử lại với WASD. Alt + Tab trong lúc giữ, kiểm tra cả nhóm được nhả. Nếu thiếu chỗ cho cả nhóm thì không được kích hoạt một phần.
2. Ghi hai lần chạm và một lần vuốt trên khung mẫu. Chạy thử khi không kết nối điện thoại. Kiểm tra vị trí, nhịp, tốc độ và khoảng nghỉ. Lưu, xuất và nhập JSON. Trong phiên chiếu, nhấn lại cùng phím, Esc hoặc chuyển cửa sổ khi đang vuốt. Mọi điểm của macro phải được nhả. Thử ngắt cáp. Không được chạy lại sau khi cắm.
3. Mở Theo dõi, bật tự đo và so sánh hiệu ứng, cắm duy nhất một máy USB đã cấp quyền. Giữ cùng cảnh chuyển động đều và cửa sổ đo ở trước trong khoảng 35–40 giây. Không đổi kích thước, xoay hoặc đổi ứng dụng. Kiểm tra bốn lượt tắt, bật, bật, tắt. Windows tắt chuyển động sẽ chỉ đo 15 giây. Hủy giữa chừng và xác nhận báo cáo đủ mẫu trước đó vẫn còn.
4. Xem last-effects.json ở thư mục dữ liệu người dùng. Ghi model, chiều ảnh, codec, trần, thời gian, số mẫu, FPS, khung bỏ và khứ hồi từng lượt. Kiểm tra Visible và Assessment trong ứng dụng. Đo lại cùng cảnh nếu có cảnh báo hoặc chênh lệch lớn. Tách thử nghiệm tải GPU nền. Không coi FPS scrcpy là FPS nội bộ của game.
5. Để ước tính độ trễ từ lúc gửi đến lúc hình đổi màu, dùng Ctrl + Shift + L trong phiên chiếu khi cửa sổ có focus rồi thao tác thủ công. Phép đo tự động không gửi chạm. Khi cần độ trễ từ phím vật lý, dùng camera theo bảng trên.

## Từ v0.10.0

1. Ghi model, Android, màn hình PC và tần số, cáp, mức pin, nhiệt độ, codec, chiều ảnh thực, bitrate yêu cầu, trần và thời lượng. Chọn cảnh chuyển động ổn định. Bật Đo chuyên sâu và So sánh chuyển động. Khi bật tự đo chỉ cắm một điện thoại USB đã cho phép ADB. Giữ cửa sổ ở trước qua ba phép so sánh và các mức 15 giây. Nếu cảnh ít thay đổi, phép đo có thể dừng sớm.
2. Đối chiếu last-effects.json hoặc last-measurement.json và last-study.json trong %LOCALAPPDATA%\BDuongStacks. Kiểm tra ngày giờ, Completed và model. Các tệp attempt-* có thể thiếu dữ liệu. Thử hủy, rút cáp, xoay màn hình, tắt chuyển động Windows và mở ứng dụng không cung cấp HWUI. Không thay kết quả đủ mẫu bằng lần lỗi.
3. Trong phiên chiếu có focus, thử WASD chéo, khóa chuột, lia nhanh, X2 ba điểm và đổi lớp. Thử Alt + Tab, kiểm tra nhả toàn bộ điểm. Xuất CSV. Các cột dispatch, mouse, queue và response có số mẫu, trung vị và p95 tính bằng ms. Ô trống nghĩa là chưa đo. Dùng Ctrl + Shift + L trên nút tĩnh ít nhất 30 lần cho từng cấu hình. Đo độ trễ từ phím vật lý bằng camera tốc độ cao.
4. Chạy liên tục 30 phút trong điều kiện tương đương, ghi nhiệt độ, các lần bỏ khung, mở lại video và phản hồi. Mở F2 trong giai đoạn bỏ khung để kiểm tra bản nháp được giữ. Thông tin HWUI chỉ bao phủ mẫu giao diện Android gần nhất do ứng dụng cung cấp.

## Từ v0.10.1

1. Dùng cùng điện thoại, cảnh chuyển động, cáp, màn hình, codec và nhiệt độ khởi đầu. Đo Auto với Ưu tiên game FPS bật rồi tắt. So sánh chi tiết nhỏ, khung bỏ, phản hồi và các lần mở lại video. Không nhầm với phép tắt bật hiệu ứng thanh công cụ. Khi so các trần, kiểm tra cả ba lượt có cùng kích thước và bitrate yêu cầu.
2. Giữ W rồi D, nhấn F1. Nhân vật phải chạy ngay. Nhấn F1 lần nữa, cần ảo phải nhả dù phím còn giữ (từ v1.56.0). Thử lại với cụm hướng tùy chỉnh, nhãn ẩn sẵn và tâm ngắm. Lia, nhấn và nhả chuột nhanh trong một nhịp rồi nhấn F1. Thử cả các nút trên bàn phím, X1 và X2.
3. Khi đang giữ hướng và nhiều nút, Alt + Tab hoặc ngắt cáp. Xác nhận tất cả điểm được nhả, không có delta cũ khi quay lại. Thử Auto khi khóa chuột và khi mở F2. Kiểm tra quyết định sau khi nhả dựa trên mẫu mới. Không làm nóng máy để ép thử nhiệt.

## Từ v0.10.2

Giữ hai hướng, lia rồi xoay màn hình. Với phiên không ghi, rút cáp rồi cắm lại cùng điện thoại trong 20 giây. Kiểm tra cửa sổ mới không còn phím giữ hoặc macro cũ. Thử Dừng chiếu khi chờ, cắm thiết bị khác và thử ngắt lần hai. Đo trên chuột 2.000–8.000 Hz thật nếu có.

## Từ v0.11.0

Dùng cùng một khoảng rê tay ở 800 và 1600 DPI. Giữ DPI gốc 800 và đổi DPI chuột tương ứng. Thử lia chậm khi bật và tắt tăng tốc. Đổi hướng A/D nhanh, kiểm tra vị trí trung tâm và trường hợp đang giữ 10 điểm chạm. Lưu, khởi động lại rồi kiểm tra cả trình sửa F2. Thử xuất trên bản sao CFG, kiểm tra bằng BlueStacks trên máy phù hợp. Không dùng tệp CFG để thay bản sao lưu JSON.

## Từ v0.12.0

1. Để một điện thoại USB đã cho phép kết nối với ứng dụng đang mở. Giữ cùng cảnh chuyển động và kiểm tra đủ lượt tắt, bật, bật, tắt, trần phù hợp, sau đó là codec ở cùng trần tham chiếu. So RunId trên last-effects.json hoặc last-measurement.json, last-study.json và last-tuning.json. Kiểm tra PhysicalUsb, thời lượng, chiều ảnh, bitrate yêu cầu, bộ giải mã, trung bình, p10, khung bỏ, khứ hồi và nhiệt độ. Bỏ qua attempt-*.
2. Thử đổi ứng dụng, rút cáp, bấm Dừng đo, thiếu nhiệt độ hoặc thiếu codec. Không làm nóng máy để ép thử. Không tự thay hồ sơ ổn định khi thiếu dữ liệu. Kết quả lượt trước có thể còn trên đĩa, luôn so RunId.
3. Lưu cấu hình riêng cho một game, lưu mức khác cho điện thoại rồi thử từng game khi mở phiên mới. Kiểm tra lựa chọn tắt, khóa FPS, đổi codec, ghi MKV, đổi độ phân giải, mở lại phiên và cắm lại. Đánh giá mỗi cấu hình dựng sẵn bằng bài đo riêng. Đo phản hồi thao tác theo phần trên.

## Từ v0.12.1

Ở 60, 90 và 120 Hz, thử lia chậm và nhanh cùng quãng đường có và không bấm giữa nhịp, bật và tắt tăng tốc. Kiểm tra nhịp đầu sau nghỉ, đổi hướng tại mép, mở khóa và mất focus khi giữ nhiều điểm.

## Từ v0.13.0

Tạo nhóm ba điểm cho X2, lần lượt chạm theo phím, chạm 100 ms và chạm khi nhả. Thử nhấn đôi và giữ đủ lâu, mất focus và rút cáp giữa chừng. Khi giữ W, đổi đi bộ, đổi lớp và giữ chuột phải trong khi lia. Kiểm tra bù DPI, thử mức làm mượt 0 và 25%. Thử chọn nhóm, căn lưới, dán, hủy và lưu qua F2.

## Từ v0.14.0

Giữ nguyên tải và bối cảnh. Đối chiếu CPU và GPU của ứng dụng cùng scrcpy với Task Manager. So trước và sau khi bật đo USB trong phiên, chú ý usb_age_seconds và các khoảng giữ chuột. Đổi cấu hình để kiểm tra số liệu được đặt lại. So HWUI ở ứng dụng có và thiếu framestats. Kiểm tra giá trị 1% Low chỉ xuất hiện từ 100 khoảng liên tiếp hợp lệ trở lên. Đừng lấy khoảng HWUI thay cho nhịp hiển thị game. Đo 30 mẫu đổi màu với thao tác thật trên cùng nút. Dùng cùng RunId để ghép các báo cáo tự đo.

## Từ v0.15.0 · Kiểm tra theo phiên

Chơi cùng cảnh qua USB ít nhất hai phiên độc lập mỗi cấu hình, mỗi phiên đủ 30 mẫu chuyển động. Giữ cùng vị trí màn hình và ghi Hz PC, nhiệt pin, codec, kích thước ảnh, FPS trung bình và khung bỏ. So sánh trong Theo dõi. Kiểm tra đổi game không gộp số liệu, xóa riêng lịch sử vẫn giữ bộ phím và cấu hình đo. Thử cả Auto và trần đặt tay trên các màn hình khác Hz.

## Từ v0.16.0 · So sánh hai cửa sổ

Bài tự đo USB dùng đường chiếu gốc. Để kiểm tra cửa sổ tích hợp, chạy riêng các phiên cùng máy, cảnh, nhiệt độ và cấu hình. So sánh cửa sổ gốc và tích hợp đệm 0 ms theo thứ tự A/B/B/A, sau đó mới thử 8 và 16 ms. Xuất CSV, so cùng số mẫu, ghi p10 FPS, tỷ lệ bỏ khung và ít nhất 30 lần đo đổi màu nếu có. Tách thời gian mở cửa sổ khỏi trễ chạm. Thử F11, Esc, Alt-Tab, thu nhỏ lúc giữ nhiều phím, xoay máy và kéo giữa màn hình khác DPI. Xác nhận không có điểm chạm còn giữ hoặc tọa độ lệch ở bốn góc.

## Từ v0.16.1 · Tìm điểm nghẽn input

Giữ cùng bộ phím, độ nhạy, DPI, cảnh và trần FPS. Thu ít nhất 100 nhịp khi lia đều, đổi hướng, giữ WASD, chạm nhóm và mất focus. Đối chiếu p95 và p99 của các bước chờ giao diện, hàng gửi, ghi socket và Raw Input đến khi ghi xong. Không cộng các phân vị riêng. So cửa sổ gốc và tích hợp ở đệm 0 ms, lặp bật và tắt chuyển động qua bài tự đo USB.

## Từ v0.17.0 · Kiểm tra chuột

Chọn một vùng lia đủ rộng, giữ DPI và độ nhạy. Thử Raw, Precision, Smooth, Competitive và Custom. So các nhịp trên cùng video 60 và 120 FPS. Rê rất chậm, lia nhanh, đảo chiều rồi bấm L/R/X1/X2 khi giữ WASD. Thử A → A+D → A khi bật và tắt ưu tiên hướng mới. Kiểm tra Ctrl, F1, Alt-Tab, đổi game, xoay và rút cáp. Ghi riêng polling rate thực của chuột, nhịp gửi đã chọn, p95 và p99, số nhịp trễ và cảm giác điều khiển.

## Từ v0.18.0 · Video và độ ổn định

Chạy tự đo USB khi chỉ kết nối một điện thoại thật đã cho phép ADB. Giữ tải và cảnh tương đương khi thử codec và hai đường giải mã. Đối chiếu cùng RunId, model, Android, nhiệt độ, độ phân giải, bitrate yêu cầu, codec, trần, thời lượng, tên decoder, số mẫu, FPS, p10, khung bỏ, CPU/GPU và RTT.

Khi chơi, bấm Đo nhịp cửa sổ 15 giây ở cả hai chế độ. Giữ cửa sổ cố định. Ghi số khoảng trên 2× trung vị và p95/p99 của khung Windows. Để đánh giá dài hạn, tắt phép đo này, giữ một luồng 30–60 phút với cảnh và tải tương đương. Kiểm tra thời gian liên tục, chênh FPS đầu/cuối, nhiệt độ và khung bỏ. So độ nhạy bằng Ctrl + Shift + L riêng rồi đối chiếu với camera tốc độ cao nếu có.

## Từ v0.18.1 · Đo khi lia nhanh

Giữ WASD, lia chéo và đảo nhanh trong vùng hẹp, lần lượt dùng chuột trái, phải, X1, X2 rồi chuyển cửa sổ. Kiểm tra nhả hết điểm, không phát lại chuyển động khi trở về. So p95, p99 Raw Input đến ghi socket, reduced_moves và clipped_sweeps cùng tải PC và FPS scrcpy.

## Từ v0.19.0 · Học nhịp qua USB

Giữ nguyên game, màn hình, độ nhạy, DPI, chế độ chuột, luồng xử lý, video và cảnh. Thử hai phiên mỗi nhịp từ 30 giây chuyển động, cần đủ 100 mẫu chuột và số đo nhiệt. Đối chiếu lịch sử p95/p99, FPS, p10, nhiệt, nhịp thực khi lia. Trở về Auto và bật học nhịp, khóa F1 khi đã nhận game. Xác nhận nhịp đặt tay luôn thắng và không tự đổi giữa lượt. Thử luồng phụ riêng.

## Từ v0.19.1 · Hiệu chỉnh F1 và A/B

Đo bằng thước với một vòng ngang F1, mở trình sửa trực tiếp và so số đếm với DPI chuột. Thử Alt-Tab, nhấn chuột phải, đổi lớp hoặc DPI trong lúc lia để xác nhận không dùng lượt đó. Thử khoảng cm và cả hai dấu thập phân. Bấm hủy để xác nhận không đổi cấu hình, sau đó áp dụng B và lưu. Mở lại, đổi A/B và xác nhận phím tắt cùng các điểm chạm giữ nguyên. Lặp lại cùng tốc độ, cùng game và cùng cảnh. Ghi riêng mô phỏng, p95/p99 Windows và kết quả trên điện thoại.

## Từ v0.19.2 · Độ trễ toàn phiên và hàng đợi chuột

Lia và bấm từng nút chuột, giữ Shift cùng WASD, chuyển cửa sổ và kết nối lại. Xác nhận cột session_* tăng đúng nhóm và giữ đỉnh qua lần khởi động lại video. Đối chiếu CSV với cửa sổ 256 mẫu.

## Từ v0.20.0 · Nhịp lia độc lập và đảo chiều nhanh

So sánh bật và tắt trong cùng cảnh. Giữ W+D+Shift, ngắm, bắn, lia ngược, nhả Ctrl và thử Alt-Tab. Kiểm tra có nhấc ngón thừa hay kẹt WASD, so p95/p99 Raw → ghi, nhịp xử lý và FPS. Không so trực tiếp trễ hẹn giờ với thời gian chờ giao diện.

## Từ v0.20.1 · Auto theo game và tự lùi khi mất ổn định

Kiểm tra số phiên từng nhịp và đường xử lý trong lịch sử. So hai lần cho từng mức trong điều kiện giống nhau. Xác nhận không học khi đặt Hz tay, thiếu mẫu, đổi game hoặc quá nhiệt. Đối chiếu nhịp chọn với p95, p99, khung bỏ và nhiệt độ.

## Từ v0.21.0 · Esports và độ đều khung hình

Giữ cùng cảnh chuyển động trên USB, chạy đo chuyên sâu trước khi áp dụng gợi ý giải mã. Đối chiếu codec, decoder thực, trần, kích thước, thời lượng và nhiệt. So sánh Esports và Performance ở cùng trần với WASD, lia, bắn, Alt-Tab và khóa lại. Kiểm tra mất khung, chuỗi trễ, p95/p99 và biểu đồ sau khi thu nhỏ rồi mở lại. Không dùng FPS trung bình hoặc khứ hồi ADB để suy ra thời gian từ phím tới hình.

## Từ v0.21.2 · Kết nối USB

Quan sát bảng chẩn đoán lần lượt khi chưa cắm, chỉ có MTP, đang chờ cấp quyền và khi đã sẵn sàng. Rút rồi cắm lại, thử hai máy, thử khi có giả lập và Wi-Fi. Kiểm tra chọn tay, thử lại, đổi hãng và xuất TXT. Không thay driver để tạo lỗi trên máy người dùng. Bài kiểm thử tự động mô phỏng mã 28 và 22 riêng.

## v0.21.3 · Nhả phím an toàn khi đổi cửa sổ

Thử WASD chéo, 5 nút chuột và nhóm 3 điểm, giữ phím chạm khi nhả rồi chuyển F4 hoặc Alt + Tab. Xác nhận không phát sinh chạm mới sau khi quay lại.

## v0.22.0 · Nhận chuyển động chuột trên luồng riêng

Thử bật và tắt nhịp độc lập ở cùng DPI, thử lia hình chữ nhật, bắn khi đổi hướng, Alt + Tab, giữ Ctrl và khóa lại. Ghi p95, p99 và số gói nhận trên chuột thật.

## v0.22.1 · Chuyển độ nhạy ngắm và hướng di chuyển

So sánh 0 và 80 ms ADS trên cùng cm/360°, nhả trước khi hoàn tất. Thử W+D rồi A với ưu tiên hướng vừa nhấn và các mức đổi hướng 0, 20, 40 ms. Kiểm tra tâm ngắm và nhả khi Alt + Tab.

## v0.23.0 · Ổn định khung hình khi chơi FPS

So sánh các cấu hình FPS ở cùng cảnh trên USB. Theo dõi p10, chuỗi bỏ, CPU, GPU và nhiệt độ. Thử giữ F1 suốt đợt giảm tốc, kiểm tra Auto không khởi động lại giữa lúc đang chơi khi chưa có cảnh báo nhiệt.

## v0.23.1 · Phân tích độ trễ khi chơi

Đo cùng một nút tĩnh 30 lượt mỗi cấu hình, xuất CSV và so p95 cùng khoảng lấy mẫu. Thử đổi game và đổi chiều ảnh. So với camera ≥240 FPS khi có thiết bị.

## v0.24.0 · Auto FPS theo game qua USB

Dùng một điện thoại USB đã cấp quyền. Xem docs/FPS.md. So sánh bật tắt Auto FPS, thử thiết lập đặt tay, đổi game, ghi hình, chuyển cửa sổ và rút cáp. Kiểm tra báo cáo theo RunId, tránh suy luận FPS game từ số liệu chiếu.

## v1.53.0 · Nhật ký lỗi trên máy khi ứng dụng gặp sự cố

1. Sau một lượt rút cáp hoặc lỗi kết nối, mở `%LOCALAPPDATA%\BDuongStacks\logs\errors.log`. Xác nhận không có số sê-ri, địa chỉ IP, tên người dùng Windows hoặc tên phím.

## v1.54.0 · Tự mở lại kênh chạm khi video còn chạy

Bật Vị trí con trỏ và Hiển thị thao tác chạm trong Tùy chọn nhà phát triển để thấy ngón còn giữ. Làm riêng qua USB và Wi-Fi, trong ứng dụng không ảnh hưởng tài khoản.

1. Giữ W, D, chuột phải và chuột trái. Tìm tiến trình máy chủ điều khiển bằng `adb -s <serial> shell ps -A -o PID,ARGS`, chọn dòng scrcpy có `video=false`, rồi dừng đúng PID đó bằng `adb -s <serial> shell kill <PID>`. Video phải tiếp tục, thanh trạng thái báo đang mở lại. Ghi lại màn hình điện thoại còn ngón nào giữ hay không.
2. Nhấn lại từng phím. Kiểm tra đi chéo, bắn, ngắm và lia X/Y hoạt động đúng.

## v1.55.0 · Nối lại phiên chiếu nhiều lần

1. Rút cáp, cắm lại trong 20 giây, lặp lại hai lần liên tiếp. Với Wi-Fi, tắt rồi bật mạng. Bộ phím phải trở lại, không có phím hoặc macro cũ chạy tiếp.
2. Bật ghi hình rồi rút cáp. Phiên phải dừng ngay, không tự nối lại.

## v1.55.1 · Đo ngón còn kẹt bằng công cụ

Cắm một điện thoại USB, mở ứng dụng Máy tính, không chạm vào máy. Công cụ từ chối chạy nếu ứng dụng phía trước không đúng tên, không in số sê-ri và chỉ dừng máy chủ do chính nó mở.

1. `artifacts/bin/Integration/release/Integration.exe --device-touch com.miui.calculator`. `after cancel` và `released` phải bằng 0 ở mọi ca.
2. Dừng phiên chiếu đang mở, rồi chạy `--device-cable com.miui.calculator`. Rút cáp khi thấy PULL, cắm lại trong 20 giây, làm hai lần. Không thay bằng `adb reconnect`, trên Windows điện thoại có thể không trở lại cho đến khi cắm lại cáp. `held just before` phải bằng 1, `still held` phải bằng 0.

## v1.56.0 · Hai chế độ sau F1

Trong khu luyện tập, qua USB rồi Wi-Fi.

1. Mở phiên chiếu, không nhấn F1. Con trỏ hiện, không có nhãn phím. Gõ W, Space và bấm chuột phải, game không được phản ứng. Bấm và kéo chuột trái phải chạm và vuốt đúng chỗ con trỏ.
2. Nhấn F1. Nhãn phím hiện, con trỏ ẩn. Giữ chuột trái bắn rồi rê chuột chậm và nhanh theo cả hai trục, hình phải xoay liên tục và súng không ngừng bắn. Lặp lại khi chạy chéo W + D và giữ chuột phải.
3. Đang giữ W và chuột trái thì nhấn F1. Nhân vật phải dừng chạy, ngừng bắn, con trỏ hiện lại. Nhả phím rồi bấm chuột trái vào một nút trong menu của game.
4. Đang chơi, bật gõ chữ rồi Esc. Phím chơi phải hoạt động lại. Alt + Tab rồi quay lại, phím phải im cho đến khi nhấn F1.

## Chưa phát hành · Ngón lia tránh nút và ngón bắn kéo camera

Trong khu luyện tập của Free Fire, qua USB. Đóng mọi ứng dụng gán phím khác vì chúng giữ cổng ADB của điện thoại.

1. Nhấn F1, đứng yên, rê chuột ngang liên tục qua lại 20 giây ở ba tốc độ. Hình phải xoay đều, không có nhịp nào đứng hẳn. Không nút nào của game được tự bấm.
2. Rê cùng một quãng chuột 10 lần rồi so góc quay. Ghi lại lượt lệch nhiều nhất.
3. Giữ nút bắn bên phải rồi rê chuột chậm, nhanh, ngang, dọc và đảo chiều. Hình phải xoay theo trong suốt lúc bắn. Rê tiếp sang phải quá mép màn hình, súng có thể ngắt một nhịp rồi bắn tiếp.
4. Nhả nút bắn khi đang rê. Camera phải tiếp tục ở chuyển động kế tiếp, không còn ngón nào giữ nút bắn.
5. Chọn **Ngón riêng** rồi lặp lại bước 3 để xác nhận game có thật sự bỏ qua ngón thứ hai không. Sau đó đặt điểm bắn lên nút bắn bên trái và thử lại.
6. Mở một game bắn súng khác, nhấn F1 rồi giữ bắn và lia. Điểm bắn phải đứng yên.

## Chưa phát hành · Con trỏ do điện thoại vẽ

Android 15 trở lên, qua USB rồi Wi-Fi, màn hình dọc rồi ngang. Chỉ trỏ và bấm bằng tay trong ứng dụng không ảnh hưởng tài khoản. Không chạy công cụ tự bấm hàng loạt khi điện thoại đang mở khóa: kiểm tra màn hình khóa ngay trước mỗi loạt, màn hình sáng không có nghĩa là đang khóa.

1. Mở phiên chiếu, không nhấn F1. Chỉ có một mũi tên và nó nằm trong hình chiếu. Rê tới bốn góc và giữa màn hình, mũi tên trên điện thoại phải đúng chỗ chuột, không mở thanh trạng thái ở mép.
2. Rê nhanh rồi bấm ngay vào một nút, lặp lại 50 lần. Không lần bấm nào được mất.
3. Kéo một danh sách. Mũi tên Windows hiện trong lúc kéo, danh sách đi theo đến khi nhả chuột.
4. Để yên 20 giây rồi rê lại. Mũi tên phải hiện lại.
5. Nhấn F1. Mũi tên trên điện thoại mất trước khi phím chạy. Nhấn F1 lần nữa, mũi tên trở lại.
6. Trong game, bấm vài nút menu khi dùng chuột. Nếu game đổi giao diện sang chuột, ẩn mũi tên hoặc không nhận cú bấm, ghi lại tên game, dừng chiếu rồi bỏ chọn **Con trỏ trên điện thoại**.
