# Thiết lập cho game FPS trên điện thoại

Từ v1.33.0, bài thử lia 32 bước kiểm tra cả các bước xen kẽ 1 và 2 đơn vị trên từng trục. Báo cáo quãng lia trong lệnh chạm. So góc quay thực tế trong cùng game, cùng DPI, chế độ ngắm và HUD theo DEVICE-TEST.md.

Từ v1.29.0, ứng dụng tính nhịp theo cụm Raw Input đã nhận và bù có giới hạn khi bắt đầu lia bằng các bước nhỏ đều. Dùng Thi đấu hoặc Raw nếu cần tuyến tính. Khi chuyển phiên bản, lịch sử cũ vẫn xem được, Auto học nhịp lại từ các phiên tương thích. Khi xuất CFG, kiểm tra mức tăng tốc và chế độ camera. Chọn lưu kèm JSON để phục hồi đầy đủ.

## Chơi bốn điểm từ v1.16.0

1. Nhập CFG của bạn, xem lại các nút rồi thử trên bản sao. Xác nhận vị trí joystick, vai trò hai nút chuột và cảm giác X/Y trước khi đổi nhịp. Khi dùng đường cong riêng và tách tốc độ, trục chưa có đường cong vẫn dùng gia tốc theo tốc độ riêng của nó. Hồ sơ cũ có thể giữ cách tính chung.
2. Đặt nhịp lia Auto nếu muốn thử tự chọn. Nhịp thủ công giữ nguyên. USB chỉ chọn nhịp đã có hai lượt đối chứng mỗi mức, cùng game, cấu hình, tần số Android lúc đọc và màn hình PC. Cần ít nhất 100 mẫu chạy + bắn + ngắm + lia trong từng phiên. Với trần 120, mỗi phiên cần trung bình từ 115 FPS, p10 từ 112, tỷ lệ bỏ dưới 0,5%. Mức mới phải giữ p10 và tỷ lệ bỏ so với mức thấp nhất và tỷ lệ cao nhất của cặp gốc, đồng thời không tăng p95/p99 bốn điểm.
3. Wi-Fi dùng lựa chọn riêng. Khi video đặt từ 120 FPS và chuột gửi từ 500 Hz, thử giữ đồng thời cả bốn điểm. Mỗi trong ba lượt cần ít nhất 100 lần ghi mới có đủ bốn điểm, nhịp video từ 115 FPS, không bỏ khung và hàng đợi thông thoáng. Chỉ thử 240 Hz khi có khả năng giảm trễ. Trở lại 120 Hz ở lần khóa kế nếu nghẽn, pin từ 41 °C, thiếu mẫu khi thử, p95 chung không giảm được 0,5 ms hoặc p95/p99 bốn điểm tăng. Không ghi những cửa sổ đo này vào lịch sử.
4. Khi so A với B, dấu âm cho biết A thấp hơn B. Ưu tiên p10 cao, tỷ lệ bỏ và p95/p99 thấp. Phân vị cho biết mức dưới đó có tỷ lệ mẫu tương ứng. Thử cùng cảnh và lặp lại theo thứ tự ngược. Chênh lệch trong game cần đối chứng bằng video ngoài.

## Kiểm tra riêng từng trục từ v1.10.0

Trong **FPS Competitive → Tùy chỉnh → Đường cong riêng → Hiệu chỉnh chuột**, mở mục đối chiếu. Đo riêng X và Y. Dùng **Kiểm tra sai số** để xem độ lệch có dấu ở 5, 20 và 40 cm/s. Dấu cộng nghĩa là quãng rê BDuongStacks dài hơn. Chỉ hiện đạt khi cả ba trị tuyệt đối không quá 3%. Kiểm tra không áp dụng, lưu hay tự điền hệ số. Sau khi áp dụng B, mở lại và nhập quãng rê mới đo trong game.

**Tính vận tốc riêng cho từng trục** giúp trục đã hiệu chỉnh giữ đúng mức khi rê nhanh theo hướng vuông góc. Cấu hình đã có đường cong cũ tiếp tục tính vận tốc tổng. Khi tạo đường cong đầu tiên, mục này được chọn sẵn và có thể tắt. Trục chưa bù tiếp tục theo mức cơ sở. Thử cả lúc giữ bắn, chỉ ngắm và vừa bắn vừa ngắm. Bấm Gợi ý FPS chỉ thay nhóm thông số bắn và ngắm, giữ nhịp và chế độ chuột đã chọn.

## Chọn mức chơi và kiểm chứng từ v1.8.0

1. Thử USB Ultra Low Latency, hình Gốc, trần và cạnh dài tự động. Đo trong cùng cảnh khi giữ W + D, bắn, ngắm và đảo hướng lia. Nhả lần lượt từng phím, rồi thử ngược lại. Khi Alt + Tab, mọi điểm phải được nhả.
2. Kiểm tra vị trí HUD, vai trò chuột và DPI trước khi bù X/Y. Bắt đầu ở nhịp chạm 120 Hz rồi so với 240 Hz. Trần hình và nhịp chạm độc lập. Dùng cột `camera_resets` khi tự xuất CSV để so cùng đường rê giữa hai cấu hình.
3. Thử Wi-Fi Thi đấu. Nếu bật đo Wi-Fi, trần Auto có thêm mức 960 px / 10 Mbps khi 1280 px / 12 Mbps vẫn liên tục mất khung kèm RTT xấu. Hình có thể mờ hơn và gián đoạn ngắn khi mở lại. USB dùng tín hiệu tải PC riêng. Tránh so hai phiên có cạnh dài khác nhau.
4. Sau cùng, thử GPU Super Sharp. Khi bật bảo vệ, ba khoảng liên tiếp với nhiều lần nộp khung chậm và bộ lọc tốn thời gian có thể làm giảm mức xử lý trên PC. So với hình Gốc cùng cảnh. Nếu hình rõ hơn nhưng ngắm khó hơn, ưu tiên cấu hình có p95 phản hồi thấp hơn và ít khung bỏ hơn.

## Bốn điểm khi giao tranh từ v1.7.0

Trong **FPS Competitive** hoặc **Bộ phím → Ngắm & lia**, bật **Dành 4 điểm** để bảo đảm có chỗ cho cần, bắn, ngắm và camera ở lớp chính dù giữ phím phụ trước. Tùy chọn cần D-pad, điểm lia và hai nút chuột giữ riêng đã ghép. FPS nhanh khi nhập CFG bật sẵn tùy chọn này. Các bộ phím đã lưu vẫn giữ cách cũ.

Tổng cộng có 10 chỗ. Khi bật, còn sáu chỗ cho các nút khác, ví dụ hai nhóm ba điểm. Nếu không đủ, cả nhóm chạm đồng thời bị từ chối. Nhả bớt và bấm lại. Để dùng một phím 7–10 điểm, tắt giữ chỗ. Khi bấm hoặc nhả trong lúc lia, thứ tự chạm luôn được giữ. Nếu đường ghi bị dồn, ứng dụng có thể lược bớt điểm giữa thẳng hàng trước nút, giữ cú đảo chiều, điểm đầu và điểm cuối.

## So quãng rê ở ba tốc độ từ v1.6.0

Chọn **FPS Competitive → Tùy chỉnh → Đường cong riêng → Hiệu chỉnh chuột → Đối chiếu X/Y với BlueStacks**. Cùng một game, cùng độ nhạy trong game, góc nhìn, tư thế và DPI. Chọn hai mốc trong cảnh tập, không bắn. Tránh điểm giới hạn ngẩng hoặc cúi. Rê ngang giữa hai mốc, dùng thước đo cm. Làm ba lần cho mỗi tốc độ trên từng ứng dụng. Điền giá trị ở giữa sau khi sắp xếp ba kết quả. Làm lại nếu chênh lệch quá 10% trung vị. Lặp lại với hai mốc dọc.

- Tốc độ chậm, thường, nhanh tương ứng 5, 20, 40 cm/s. Tập lần lượt rê 10 cm trong 2 giây, 0,5 giây và 0,25 giây.
- **Tính vào B** lấy hệ số A nhân tỉ số quãng rê A trên quãng rê đích. Mỗi mốc phải có hệ số trong 0,5–2×. Phần mềm nội suy theo vận tốc vật lý và giữ giá trị biên khi vượt phạm vi. Bấm tính lại không nhân chồng. Bù theo trục chỉ chạy trong Custom. Raw bỏ qua bù.
- **Áp dụng B**, đo lại, kiểm tra chênh lệch từng tốc độ và góc 90°, 180°, 360° nếu game cho phép. Mốc 3% là mục tiêu kiểm tra. Làm bước này trước khi tinh chỉnh riêng ba trạng thái ngắm, bắn và ngắm kèm bắn. Dùng bộ phím riêng cho mỗi game, liên kết thiết bị và lưu JSON để giữ đường cong.
- Nếu chưa có số đo đối chứng, giữ X/Y nhập từ CFG và tắt bù theo tốc độ. Các giá trị tăng tốc, Tweaks và thời gian kích hoạt Pan của phần mềm khác vẫn cần kiểm tra thực tế.

## Chuột 7.0 từ v1.5.0

Chọn **Ngắm & lia → Cân bằng → Adaptive**. Khi rê qua lại trong vùng chọn, ứng dụng dùng độ dài chặng trước để đặt điểm chạm mới gần giữa quỹ đạo dự kiến. Hai trục độc lập. Lia dài một chiều và dùng điểm gốc tiếp tục chừa khoảng dựa trên tốc độ. Chỉ thay đổi vị trí bắt đầu khi đã phải nhấc. Khoảng rê còn lại vẫn được gửi trong nhịp hiện tại.

**FPS nhanh** đặt nhịp chuột 120 Hz nếu bộ đang ở Auto, giữ mức đã đặt tay. Khi dùng luồng chuột riêng và không cần lọc, gói đầu có thể gửi ngay nếu đã đến hạn. Tốc độ dựng video có thể thấp hơn. Từ v1.4.1, phép thử bốn hướng mô phỏng một inch ở 1.000 Hz và cột CSV `camera_resets` ghi số lần đặt lại tích lũy từ đầu phiên. Không cộng lại các mẫu tích lũy.

## Trình sửa từ v1.4.0

**Thiết lập nhanh cho game bắn súng**. Khi nhập CFG có D-pad, mục Pan gắn nút bắn và một điểm chuột phải riêng, chọn **Pan → FPS nhanh**. Nếu chưa lấy thông số gốc, thao tác này cũng áp dụng **Theo CFG**. Ứng dụng ghép phải bắn, trái ngắm hoặc giữ lựa chọn đã ghép, dùng camera Adaptive trong vùng cân bằng, ưu tiên hướng mới khi giữ hai hướng ngược nhau và đặt thời gian chờ, kéo ban đầu, đổi hướng về 0 ms. Các con số này chỉ mô tả thời gian chờ do bộ phím thêm vào. Cảm giác thực còn phụ thuộc game, chuột và đường truyền.

Tổng số lần nhấc ngón trên màn hình so sánh điểm gốc Classic với vùng cân bằng Adaptive bằng bốn cú lia mô phỏng, cùng hai nút chuột. Chọn **Ghép phím trùng** riêng nếu muốn chạm các nút cùng lúc. Chọn **Lưu thành bộ mới** rồi thử F1, W+D, giữ chuột phải và trái, lia theo hai trục rồi đổi sang W+A. Xem lại các điểm đè lên HUD. Có thể hủy nhập mà vẫn giữ nguyên tệp nguồn.

1. Vào **Bộ phím → Nhập**, chọn CFG rồi xem danh sách. **Theo CFG** khôi phục tọa độ Pan gốc nếu nằm trong vùng an toàn. Với CFG bật tăng tốc, ứng dụng dùng đường cong tùy chỉnh tăng tối đa 25%. Có thể đổi thông số hoặc dùng Raw tuyến tính. Hệ số Y là tích của độ nhạy cơ sở với tỉ lệ Y, giới hạn từng trục từ 0,1 đến 5. Không có ánh xạ chính xác của Tweaks và thời gian kích hoạt Pan. Số liệu này chỉ dùng đối chiếu.
2. Dùng **Ghép phím trùng** cho các nhóm Tap 2–10 điểm riêng cùng phím và lớp. Những phím kích hoạt theo ngữ cảnh có thể cần chọn từng điểm và chuyển lớp thủ công. Không tự chạy lệnh từ file. Lưu JSON để giữ tất cả lựa chọn. Bản xuất CFG chỉ hỗ trợ một số trường, chưa kiểm chứng trên trình giả lập.
3. Khi xem trước CFG, chọn mục **Pan** rồi **Phải bắn, trái ngắm** để đổi vai trò. Nút này chỉ xuất hiện khi có hai điểm chuột riêng, một điểm bắn từ Pan và một Tap, không chồng tọa độ hoặc có phím trùng ở lớp chính. Dùng **Đổi sang trái bắn** để đổi chiều. Sau khi nhập, chọn **Ngắm & lia** và ghép hai nút chuột theo hướng mong muốn. Khi cần bắn phải, ngắm trái, chọn **Phải bắn** rồi kiểm tra cả hai tọa độ. **Bấm để bật/tắt ngắm** cần một điểm ngắm đơn và không có gán khác trên lớp phụ cho nút đó. Mất tiêu điểm luôn nhả. Giữ phím **Nhìn tự do** để điều khiển ngón riêng, đặt điểm ở biểu tượng con mắt trong game. F1 luôn đổi giữa dùng chuột và chơi bằng phím, có thể chọn thêm phím khác. Ctrl mặc định tạm hiện con trỏ nếu còn trống.
4. Nếu nhấc camera quá thường xuyên, dùng **Thử lia 4 hướng**. Classic ưu tiên điểm gốc, Competitive chừa khoảng dài cho cú vẩy và Adaptive chừa thêm chỗ đảo hướng lúc rê chậm. Thử vùng cân bằng nếu điểm gốc sát mép. Ngón lia luôn phải tránh vùng cần và nút bắn. Dùng Hiệu chỉnh chuột với DPI thực để đối chiếu góc quay trong game.
5. Trong D-pad, thử chờ kích hoạt, kéo ban đầu và đổi hướng đều bằng 0 ms trước. Nếu chọn Theo CFG, thời gian chờ tối đa 250 ms. Tốc độ kéo được ước lượng bằng 1000 chia cho tốc độ gốc khi dương, tối đa 120 ms cho lần đầu và 80 ms cho đổi hướng. Đó là quy ước của BDuongStacks. Phím tốc độ 1 và 2 điều chỉnh bán kính theo tỉ lệ, giới hạn 30% chiều cao. Giữ cả hai ưu tiên phím 1.
6. Rê lên nhãn để thấy tọa độ, bánh răng và dấu ×. Shift + bấm chọn nhóm. Dùng **Cùng X** hoặc **Cùng Y** để căn theo nút chọn cuối. Khi đang chọn, mũi tên dịch một đơn vị giao diện và Shift + mũi tên dịch mười đơn vị, bỏ qua căn lưới. Muốn gán phím mũi tên cho điểm chạm, dùng **Gán lại**. Ctrl+C/V sao chép và dán, Ctrl+Z/Y hoàn tác và làm lại.

Mốc so sánh thực tế là cùng game, cảnh, DPI và khoảng rê cho 90°, 180°, 360°. Thử cả hai thứ tự nhả ngắm và bắn khi chuyển W+D sang W+A, tạm thả, đổi cửa sổ và ngắt phiên. Ghi riêng sai số góc, nhịp hình và thời gian bấm tới hình. Không suy ra độ giống BlueStacks từ FPS trình phát hoặc bài thử tổng hợp.

## Điều khiển chuột 3.0 từ v0.93.0

Trong FPS Competitive, chọn Thi đấu hoặc Raw cho đường tuyến tính, Mượt cho chuyển độ nhạy theo trục và Thích ứng cho hệ số theo tốc độ. Tùy chọn Nâng cao giữ Precision, Fine và tùy chỉnh. Nhập DPI thực, đặt riêng X/Y khi bắn, ngắm và kết hợp. Mượt tính trung bình đường chuyển độ nhạy trong tối đa một nhịp, không đợi thêm khung hay hoãn nhấn nhả. Trên lưới Android, hai MOVE lia liên tiếp trùng điểm ảnh chỉ cần gửi một lần. Vẫn tích lũy phần lẻ.

Mở Thử đường lia để thay đổi cự ly chuẩn và so nét liền với đường nét đứt ở cùng tần số. Mẫu ngang hoặc dọc di chuột đúng cự ly chuẩn sau khi làm tròn theo DPI. Các mẫu khác dùng cự ly làm hệ số tỉ lệ. Chọn Sau chuyển ngắm và bắn để tách ảnh hưởng của quá trình đổi độ nhạy. Một đường khép kín có thể lệch cuối nếu tốc độ lúc đi và về khác nhau hoặc bắt đầu trước khi ngắm ổn định. Nếu gặp giới hạn, xem lại biên vùng lia và vị trí điểm bắn. Hiệu chỉnh quãng đường thực trong phần hiệu chỉnh độ nhạy.

## Bài giữ bốn điểm chạm từ v0.92.1

Khi dùng hai nút chuột ghép đôi, nhả hết phím rồi bấm Ctrl + Shift + G trong khu luyện tập. Bài tập tự chuyển sang chơi bằng phím. Giữ chéo tiến phải, bắn, giữ thêm ngắm, lia và đổi sang tiến trái khi vẫn lia. Nhả ngắm, nhả bắn, rồi nhả hết. Theo lời nhắc trên màn hình nếu đã đổi nút bắn hoặc phím di chuyển. Chế độ này quan sát thao tác trên PC. Bộ phím không ghép đôi giữ bài 6 bước cũ.

## Xem trước đề xuất từ v0.88.0

Nhấn **Tối ưu chơi game** khi đã mở game và chọn điều khiển bằng bộ phím. Giữ cảnh chuyển động, chờ ba lượt và các bước đối chiếu bổ sung nếu có. **Kết quả lượt có lọc** là số đo trong bước thử bộ lọc. **Đề xuất cho phiên tới** mô tả cấu hình khi áp dụng, gồm trần FPS, cạnh dài, codec, bitrate, bộ đệm, chế độ lọc, GPU đã đo, vai trò chuột và nhịp lia đặt. Đọc cảnh báo về độ chi tiết, độ đệm và thay đổi chung trước khi lưu. Tự động chọn video vẫn có thể thay đổi theo nhiệt độ, tải máy và điều kiện mạng. Không đổi bộ phím hay DPI.

Ở trần 120, nếu cả hai lượt gốc so sánh được đều đạt ngưỡng và riêng lượt có lọc hụt, ưu tiên Gốc thay vì giữ lọc chỉ vì FPS trung bình ít đổi. Vẫn từ chối đề xuất nếu đuôi thời gian dựng xấu rõ rệt hoặc thiếu dữ liệu cần thiết. Đánh giá dựa trên mẫu ngắn, chưa xác nhận FPS game hay độ trễ đầu cuối. Nhấn **Áp dụng** trong 5 phút nếu đồng ý. Tùy chọn lưu mốc riêng luôn bỏ chọn khi bắt đầu. Có thể hoàn tác.

## Wi-Fi từ v0.86.0

Theo dõi Wi-Fi vẫn do người dùng bật. Sau khi bảng điều khiển báo nghỉ, cần thêm ba giây yên với cửa sổ chiếu có focus. Nếu gián đoạn, bỏ mẫu và đợi 30 giây kể cả khi mở lại video. Từ v0.84.1 không thử lại sau 5 giây với Wi-Fi.

Video Auto xem xét tăng chất lượng khi nghỉ tay sau ít nhất 90 mẫu ổn định và hai mẫu khứ hồi tốt, không bị dồn lệnh hoặc tải lọc cao. Tại trần 120 FPS, tăng tối đa 2 Mbps một lần. Lần thứ hai chỉ được tăng bitrate, tối đa hai lần thử trong phiên. Không vượt cấu hình ban đầu. Có thể ngắt hình ngắn. Nếu không mở được, thử lại cấu hình trước một lần. Nếu có đủ dấu hiệu mất ổn định trong 90 giây đầu sau khi tăng, quay lại mức đã chạy khi nghỉ và dừng thử tăng trong phiên. Bảo vệ nhiệt được ưu tiên.

Khi p95 shader chiếm từ 18% ngân sách một khung, ngắt chuỗi đánh giá mất khung do Wi-Fi để tránh hạ bitrate vì bộ lọc chậm. Kiểm tra riêng ở chế độ Gốc. Giữ các quy tắc Auto FPS và bảo vệ GPU độc lập. Chưa đổi bitrate ngay trong luồng phát hành.

## Kiểm tra điều khiển từ v0.85.0

Khi chiếu, nhấn **Ctrl + Shift + P** để xem số điểm trên PC, vai trò, đường lia vàng và nhịp gửi. Chỉ vẽ tối đa 12 vị trí gần nhất của ngón lia, xóa vệt khi nghỉ 400 ms, nhả ngón hoặc ẩn bảng. Số gói chuột mỗi giây khi di chuyển có thể khác tần số danh định. Bật bảng khi cần kiểm tra, tắt trước khi đo hiệu năng. Ctrl + Shift + G vẫn mở bài tập.

Để đối chiếu, chép riêng [trang thử cảm ứng](touch-check.html) vào điện thoại rồi mở bằng trình duyệt hỗ trợ Pointer Events. Trang hoạt động ngoại tuyến, không gửi dữ liệu. Chọn toàn màn hình nếu có, đặt ngang và bấm Đặt lại. Dùng bộ phím FPS khi chiếu để giữ W + D, giữ chuột phải, nhấn trái và lia. Xem số điểm đồng thời trên hai màn hình. Thử nhả trái rồi phải và ngược lại. Xoay màn hình hoặc chuyển ứng dụng có thể làm trình duyệt hủy chạm. Tránh thanh điều hướng và vùng nút trên trang. Kết quả chỉ phản ánh sự kiện trình duyệt nhận được. Game có thể xử lý khác.

Chế độ Smooth xử lý đổi hướng theo trục và giữ các góc ngoặt trong một nhịp. Tùy chỉnh, Fine và Thi đấu giữ đường xử lý hiện có. Chạy `node scripts/test-touch-check.mjs` nếu có Node để thử các sự kiện giả lập của trang.

## Mốc so sánh từ v0.84.0

Khi đã có ba lượt đo cùng điều kiện, GPU giải mã trùng GPU dựng và đủ dữ liệu, nút Tối ưu chơi game cho phép chọn **Lưu mốc có lọc trên PC khi Áp dụng**. Mặc định bỏ chọn ở mỗi lần đo. Tối đa 8 mốc cho một game trên mỗi điện thoại. Chỉ so với mốc hợp lệ trong 7 ngày, cùng màn hình, chế độ hình, cấu hình chuột, luồng và đường truyền. Wi-Fi phải có dấu nhận diện mạng. Các giá trị chênh là lần mới trừ lần trước. Mốc là lượt có lọc ban đầu, chưa bao gồm các phương án thử thêm sau đó.

Hoàn tác phục hồi cả mốc. Trong trang GPU, dùng **Xóa mốc đo** để xóa mốc của game đang mở và giữ nguyên bộ màu, bộ phím và video. Bỏ liên kết game xóa luôn các mốc liên quan. Mốc chỉ dùng để tham khảo. Không có báo cáo tự chạy hoặc tải dữ liệu lên mạng.

## Theo dõi Wi-Fi từ v0.82.0

Khi bật theo dõi Wi-Fi, xem thời gian từ chuột tới ghi xong trên PC trong bảng thống kê. Cần ít nhất 30 mẫu bốn điểm cho từng khâu. Không cộng các p95 riêng và không cộng RTT để suy ra độ trễ đầu cuối. Chưa tách được thời gian mã hóa trên điện thoại hoặc thời gian giải mã từng khung bằng dữ liệu hiện có.

Ở trần 120 với video tự động, nếu có 12 mẫu liên tiếp bỏ từ 2% đến dưới 5% trên ít nhất 100 khung mỗi mẫu, tải PC còn dư và hai lần kiểm tra RTT xấu, phần mềm có thể giảm khoảng 10% bitrate khi nghỉ. Mẫu đứt quãng, mất tải PC hoặc cảnh ít chuyển động ngắt chuỗi. Bỏ khung nặng hơn ưu tiên giảm bitrate trước khi hạ cạnh dài trên ba cấu hình Wi-Fi. Có thể giảm chi tiết và gián đoạn ngắn khi mở lại video. Không thay đổi USB.

## Hiệu chỉnh chuột từ v0.81.0

Trong FPS Competitive, xem X/Y sau chuyển tiếp ở bốn trạng thái. Để Y trống để dùng hệ số X tương ứng. Đặt riêng hệ số Y khi cần. Thi đấu cho chuyển động tuyến tính. Fine giảm độ nhạy đầu đường rê. Khi đảo hướng trong một nhịp, các đoạn dùng chung thời điểm ngắm và bắn, chia tối đa 32 bước theo độ nhạy và kích thước vùng lia thực tế.

Trong hiệu chỉnh chuột, chọn góc và nhập khoảng đo đầu tiên. Mở **cm/360° · lấy trung vị 3 lượt** để nhập thêm hai lần đo cùng góc. Nhập mục tiêu cho đủ một vòng, ví dụ 30 cm. Đo từ trạng thái nghỉ, cùng DPI và tốc độ. Chênh lệch tối đa 10% trung vị. Với Fine, hiệu chỉnh đoạn tăng tốc trước khi quy đổi góc. Thử lại trong game. Phiên bản thuật toán chuột 8 bỏ kết quả học nhịp cũ, giữ nguyên bộ phím.

## Tối ưu chơi game từ v0.80.0

Kết nối một điện thoại, chọn điều khiển Bộ phím và mở game trên máy. Trước khi chiếu, nhấn **Tối ưu chơi game** cạnh nút bắt đầu. Tắt ghi hình và bỏ cấu hình đo cố định nếu đang dùng. Giữ cùng cảnh chuyển động, không thay cửa sổ, game hoặc cài đặt. Bài đo không gửi chạm. Ba lượt hình gốc, có lọc, hình gốc dài 15 giây mỗi lượt. Có thể thêm tối đa 4 lượt USB hoặc 9 lượt Wi-Fi. Có thể dừng và giữ nguyên cấu hình.

Xem kết quả trong GPU Super Sharp. Bước thử dùng Super Sharp và bảo vệ FPS. Với video Auto đủ điều kiện, bước thử dùng USB nhanh hoặc chuyển Wi-Fi Tiêu chuẩn sang Thi đấu, có thể giảm chi tiết. **Tối ưu trải nghiệm** trong trang GPU vẫn thử theo cấu hình hiện có. Đọc các thay đổi chung của điện thoại và gợi ý riêng cho game, rồi bấm **Áp dụng** trong 5 phút để lưu cho lần chiếu tới. Hoàn tác giữ các thay đổi khác và từ chối khi có xung đột. Không tự ghi đè bộ phím.

X/Y và vẩy, rê chậm ở 1000 Hz là tính toán trên bộ phím. Mẫu USB đã chơi chỉ xuất hiện khi cho phép lịch sử và có dữ liệu tương ứng trong 30 ngày. Thời gian đến lúc ghi socket trên PC không bao gồm Android và màn hình. Khi chơi thử, đi chéo, giữ phải bắn và trái ngắm, đảo hướng, thả từng nút, đổi cửa sổ rồi kiểm tra cả bốn điểm chạm đã nhả.

## Wi-Fi từ v0.78.0

Khi bật theo dõi Wi-Fi, ngoài chuỗi bỏ khung liên tục, Auto nhận cả tình huống bỏ ít nhất 5% khung ở 6 trong 10 mẫu gần nhất. Mẫu cuối phải còn lỗi và hai lượt RTT gần đây phải xấu. Cảnh tĩnh, tải PC cao hoặc mẫu ngắt quãng xóa chuỗi. Tín hiệu gián đoạn này chỉ cho phép thử hạ bitrate ở trần 120, giữ nguyên cạnh dài và FPS. Vẫn đợi lúc nghỉ. Tùy chọn đo không tự bật. Khi đường ghi bị dồn, các MOVE camera trùng pixel điện thoại ở giữa một nhóm cùng ngón được lược bớt. Giữ hai đầu nhóm, ranh giới bấm và nhả.

Trong bản phát hành, thay bitrate vẫn cần mở lại video. Nhánh thử MediaCodec chạy tách biệt trong mã nguồn, chưa có kết quả thực trên thiết bị.

## Fine từ v0.77.0

Trong FPS Competitive hoặc Bộ phím chọn **Fine · Chỉnh tâm theo DPI** nếu muốn giảm tốc đầu đường lia. Nhập DPI chuột thực hoặc dùng Hiệu chỉnh chuột. Mỗi đường bắt đầu ở 70% cho 0,15 mm đầu, tăng đều tới 100% tốc độ từ 0,75 mm. Sau khi dừng ít nhất 40 ms, đổi DPI hoặc đảo hướng từ 135 độ, đường mới bắt đầu lại. Tính theo quãng đi, không chờ thêm khung sau khi dừng. Giữ Thi đấu nếu muốn cùng một tỷ lệ toàn đường.

Đo X và Y riêng bằng một lần rê thẳng từ trạng thái nghỉ. Khi đo bắn hoặc ngắm, giữ nút cho qua thời gian chuyển độ nhạy rồi mới rê. Cả Fine và Thi đấu giữ hệ số riêng theo trục và theo trạng thái. Thử đường lia chỉ mô phỏng, không đo góc quay thật trong game. Khi một nhịp có nhiều đoạn đổi hướng, tổng tối đa 32 bước được chia ưu tiên cho quãng dài để tránh cắt cú vẩy. Đổi cách chia bước làm mất hiệu lực các quyết định nhịp chuột cũ, không xóa bộ phím.

## Wi-Fi và nhịp lia từ v0.75.0

Trong Hình và tiếng bật Wi-Fi · thử nhịp lia 120 / 240 Hz. Chọn nhịp lia Auto trong bộ phím, dùng trần video 120 FPS. Phần mềm chỉ dùng các số đo sẵn có trên PC trong phiên hiện tại. Không ghi phím hay tự thay DPI, vai trò nút, bộ phím hoặc nhịp đặt tay.

Khi đang khóa, cần ba đợt có mẫu mới cách nhau ít nhất 120 nhịp, chuột báo từ 500 Hz, hình từ 114 FPS, pin dưới 41 °C và hàng đợi ổn định. Nếu trễ chuột tới socket p95 từ 4,5 đến 10 ms, lần khóa kế tiếp có thể thử 240 Hz. Trở lại 120 ở lần khóa sau khi đường ghi bị dồn hoặc p95 không tốt lên ít nhất 0,5 ms. Đổi game hoặc cấu hình sẽ đo lại. Các số đo này chỉ phản ánh khâu xử lý trên PC.

Khi giữ WASD, chuột phải bắn, chuột trái ngắm và lia, nếu kênh ghi Wi-Fi bị dồn liên tiếp thì gộp các MOVE cũ cùng ngón từ một nhịp 240 Hz. Không vượt qua điểm đổi hướng, nhấn hoặc nhả. Bài thử 432.000 nhóm chuyển động dùng độ trễ hàng đợi giả lập từ 2 đến 100 ms.

## Wi-Fi từ v0.73.0

Trong Hình và tiếng chọn Wi-Fi, trần Auto hoặc 120, cấu hình Auto, cạnh dài và bitrate tự động, ưu tiên FPS, dùng bộ phím và tắt ghi hình. Ở trần 120, Thi đấu bắt đầu với cạnh dài 1280 px, 14 Mbps, đệm 0 ms. Cân bằng dùng 1600 px, 20 Mbps, 4 ms. Chất lượng dùng 1920 px, 26 Mbps, 8 ms. Quay về Mặc định để dùng thiết lập chung. Ưu tiên Thi đấu khi mạng dao động, so cùng cảnh ở Cân bằng nếu chữ nhỏ khó đọc.

Đo trước và theo dõi Wi-Fi khi nghỉ tay vẫn tùy chọn. Khi đủ bằng chứng nghẽn và đã cho phép giảm tải, Auto ưu tiên giữ 120 bằng cách hạ cạnh dài và bitrate trước, có mức 1280 px 12 Mbps. Với trần 120 đặt tay chỉ tự giảm bitrate. Giao thức điều khiển scrcpy 5.1 đi kèm không có lệnh thay bitrate động. Thay đổi video cần mở lại luồng lúc nghỉ, bảo vệ nhiệt vẫn ưu tiên. RTT trên thanh chiếu là khứ hồi ADB. Chi phí GPU là p95 shader, không phải độ trễ từ tay đến hình.

## Thử đường lia từ v0.71.0

Chọn Đảo hướng, Chỉnh tâm chậm hoặc Vẩy nhanh và dừng rồi so độ lệch cuối ở 120 và 240 Hz với tần số báo cáo của chuột. Đồ thị dùng nhịp lia hiện tại. Hai dòng so sánh dùng báo cáo chuột giả lập ở cùng DPI, không đổi cấu hình hoặc gửi chạm. Số bước là số MOVE ghi nhận trong chuyển động mô phỏng. Thử 120 Hz trước, chỉ giữ 240 Hz khi đo ở game thật cho thấy hàng đợi và nhịp hình vẫn ổn định.

## USB từ v0.69.0

Trong Hình và tiếng chọn Auto, ưu tiên chơi FPS với lớp phủ điều khiển, bật USB Ultra Low Latency và mở phiên mới qua cáp. Đệm hình 0 ms vẫn còn chi phí mã hóa, truyền, giải mã và hiển thị. Nếu hình giật, tắt tùy chọn và so lại cùng cảnh. Cấu hình này chỉ áp dụng khi không ghi hình, không có gợi ý video ghi đè và vẫn tôn trọng các ô video đặt tay. Thử riêng Wi-Fi. Tắt tự đo nếu bạn chỉ muốn theo dõi thủ công.

## Tinh chỉnh từ v0.67.0

Vào **Hình và tiếng → FPS Competitive**. Chọn **Phải bắn · Trái ngắm** nếu muốn, giữ mức DPI khớp chuột. **Gợi ý FPS** đặt hệ số bắn 0,90 và ngắm 0,75, kết hợp cho khoảng 0,70. Xóa ô hệ số Y riêng nếu muốn Y theo X. Chuyển độ nhạy chỉ làm dịu thay đổi hệ số, không chờ rồi mới bắn.

- Bắt đầu với Thi đấu cho 120 Hz hoặc Raw nếu cần theo nhịp video. Precision giảm độ nhạy khi rê chậm, Adaptive có thêm lọc. Thử một thay đổi mỗi lần.
- Mở **Thử đường lia**, chọn **Chỉnh tâm chậm** và **Vẩy nhanh và dừng**. Đây là mô phỏng cục bộ. Khi chơi thật, kiểm tra giữ W+D, bắn, ngắm, vẩy hai hướng rồi đảo sang W+A và nhả riêng từng nút. Kiểm tra lại với thứ tự ngược.
- Trong **Hiệu chỉnh chuột**, chọn góc thực đã quay 90°, 180° hoặc 360°, nhập quãng rê theo cm và mục tiêu cho 360°. Đo riêng Y bằng hai mốc dọc. Khi dùng chế độ thay đổi hệ số theo tốc độ, giữ tốc độ rê tương tự. Chỉ lưu bản FPS sau khi xem trước.

## Bắt đầu

1. Kết nối một điện thoại thật qua cáp USB dữ liệu và cho phép gỡ lỗi trên điện thoại với PC mà bạn tin cậy. Xem [Kết nối USB](USB.md) nếu Windows chỉ nhận truyền tệp.
2. Trong **Hình và tiếng**, bật **Ưu tiên game FPS** và lưu lịch sử qua USB. Chọn **Auto FPS theo game** để cho phép thử một thay đổi video có số đo và học nhịp chuột theo game. Tuỳ chọn này mặc định tắt. Để FPS, cạnh dài và bitrate ở Auto khi cần tự chọn video.
3. Dùng **Esports** nếu muốn ưu tiên 1280 px hoặc **Ultra Low Latency** nếu chấp nhận ảnh nhỏ hơn. Nếu chỉ muốn đánh giá Auto, giữ Tự thích ứng. Không đổi nhiều thông số khi đang so sánh.
4. Trong **Theo dõi**, chọn tự đo USB, đo chuyên sâu và so hiệu ứng nếu muốn so sánh thanh công cụ. Mở game trước khi cắm. Nếu đã cắm, bấm đo thủ công. Giữ cùng cảnh chuyển động, không che cửa sổ. Giai đoạn này chỉ đọc, không điều khiển nhân vật.
5. Đợi kết quả, bấm **Bắt đầu chiếu**. Mở F2, gắn bộ phím cho game và lưu. Phiên bắt đầu ở chế độ dùng chuột, nhấn F1 để chơi bằng phím. F4 chuyển sang gõ chữ nếu chưa gán phím này cho chức năng khác.

## Thiết lập nhanh và bài tập sáu bước

Trong **Hình và tiếng**, chọn **Tối ưu FPS + hai nút chuột** để áp dụng nhanh. Nếu cần xem trước, chọn **FPS Competitive**. Trong hộp thoại, chọn vai trò chuột, chỉnh DPI và hệ số theo trạng thái rồi bấm **Thử giữ phím** và **Thử đường lia** trên bản nháp. Đây là mô phỏng cục bộ. Để trống hệ số Y để dùng hệ số X của cùng trạng thái. Chọn **Lưu bản FPS** khi ưng ý. Ứng dụng tạo hoặc chọn lại một bản FPS riêng, bật điều khiển đa chạm và lịch sử. Khi áp dụng nhanh, trần FPS, cạnh dài và bitrate về Auto, đệm về 0 ms. Trong FPS Competitive có thể khóa trần FPS. Cấu hình giữ nguyên DPI, độ nhạy, codec, lựa chọn giải mã và trần thiết bị đã học. Các liên kết game cũ vẫn dùng bộ đã gắn. Để dùng bản FPS cho riêng game, vào F2 khi đang chiếu, chọn bộ FPS rồi bấm **Gắn với ứng dụng** và **Lưu**.

Nếu CFG có vị trí bắn liên kết Pan và một điểm chạm phải riêng, bản FPS giữ điểm chuột phải cũ ở trạng thái tắt để có thể gán lại. Cử chỉ riêng hoặc nhóm xung đột cần xử lý trong trình sửa. Bấm **Gán lại** trước khi dùng con lăn để đổi phím của một điểm có sẵn.

Thử trong khu luyện tập của game, không cần nhấn F1 trước. Bấm chuột phải vào biểu tượng nhịp trên thanh công cụ hoặc nhấn **Ctrl + Shift + G** để tập hoặc dừng. Nếu Ctrl hoặc Shift có gán thao tác trong game, dùng biểu tượng nhịp. Các thao tác vẫn đi vào game. Ứng dụng chỉ quan sát trạng thái trong cửa sổ chiếu và không tự thực hiện động tác.

1. Giữ W + D.
2. Giữ thêm chuột phải.
3. Lia tâm bằng chuột.
4. Giữ W và chuột phải, đổi D sang A, tiếp tục lia.
5. Nhả chuột phải trước khi nhả phím hướng.
6. Nhả các phím còn lại. Kết quả đạt xác nhận thứ tự và vòng đời điểm chạm ở PC. Đối chiếu phản ứng nhân vật trên điện thoại.

**Ctrl + Shift + P** bật hoặc tắt bảng điểm chạm. Cần màu xanh, bắn màu cam và lia màu vàng. Chỉ số FPS lấy từ cửa sổ chiếu. p10 tính theo các mẫu mỗi giây. p95/p99 đầu vào kết thúc khi ghi socket. Dòng Cùng lúc chỉ tính các thao tác trong lúc chạy, giữ bắn phải và lia. Dấu – nghĩa là chưa đủ mẫu. ADB là thời gian khứ hồi riêng. Đo từ nhấn đến đổi hình cần bài đo Ctrl + Shift + L hoặc thiết bị đo độc lập.

## Giữ chuột phải để bắn và lia

1. Chọn chế độ điều khiển bằng bộ phím BDuongStacks. Mở **Bộ phím** hoặc nhấn **Ctrl + Shift + A** trong lúc chiếu. Muốn giữ bố cục cũ, dùng **••• → Nhân bản** ở trang Bộ phím trước.
2. Kéo **Nút bắn** vào đúng nút bắn trong game. Nếu CFG có điểm bắn liên kết với Pan, bấm thẻ một lần để lấy tọa độ đó. Thao tác này dùng lại điểm giữ chuột phải ở lớp gốc. Ctrl + Z hoàn tác. Nếu đang có một nhóm RMB, mở chi tiết điểm cần giữ trong nhóm rồi bật **Nút bắn · giữ và lia**. Chỉ dùng điểm giữ ngay, không hẹn giờ. Kiểm tra các lớp phím nếu dùng phím bổ trợ.
3. **Lưu**, quay lại game rồi nhấn F1 để chơi bằng phím. Giữ chuột phải và rê chuột để bắn đồng thời với vuốt. Mặc định điểm bắn đứng yên, một ngón riêng lia và tiếp tục cả sau khi thả nút bắn. Chuột trái làm nút bắn cũng hoạt động như vậy. Với Free Fire, xem mục ngay dưới. Độ nhạy của nút bắn dùng mức lia thường, bỏ qua hệ số ADS của chuột phải. Từ v1.56.0 không còn tùy chọn **Khóa chuột khi giữ bắn** vì phím và nút bắn chỉ hoạt động sau F1.
4. Có thể giữ W + D để đi chéo trong lúc bắn và lia. Ba thao tác cần ba tiếp điểm đồng thời. Game phải cho phép phối hợp nhiều ngón. Nếu game có cần nổi, đặt vùng lia và cần ở hai nửa màn hình khác nhau. Trong **Ngắm & lia**, kiểm tra khung xanh và dùng **Vẽ vùng lia** để tránh các nút khác. Khi vùng bị che hết, hãy vẽ lại. Giữ Ctrl để tạm hiện con trỏ, thả Ctrl để lia tiếp.

Xuất JSON để giữ tùy chọn Nút bắn. Định dạng CFG cơ bản bỏ qua điểm này. Nếu điểm giữ chuột trái trùng chính xác điểm bắn phải, hai nút chia sẻ một tiếp điểm đến khi nhả nút cuối. Các điểm hẹn giờ và cử chỉ vẫn độc lập.

### Free Fire và game lia bằng ngón bắn

Một số game chỉ xoay camera theo ngón đang giữ nút bắn bên phải và bỏ qua ngón thứ hai cho tới khi nhả nút. Trong Bộ phím, chọn nút bắn rồi xem **Ngón lia khi giữ bắn**:

- **Tự động.** Với Free Fire và Free Fire MAX, ngón giữ nút bắn bên phải đi theo chuột. Nút bắn nằm cùng bên với cần di chuyển và mọi game khác giữ nguyên cách cũ.
- **Ngón bắn.** Luôn kéo bằng ngón đang bắn. Dùng khi một game khác cũng đứng hình lúc giữ bắn.
- **Ngón riêng.** Nút bắn đứng yên, ngón khác lia.

Kéo ngón bắn ra tới mép màn hình thì ứng dụng nhả rồi nhấn lại nút bắn để lia tiếp. Súng bắn từng viên có thể bắn thêm một viên ở mỗi lần nhấn lại. Nếu không muốn ngắt, bật nút bắn bên trái trong cài đặt của game rồi đặt điểm bắn của bộ phím lên nút đó. Khi ấy ngón bắn đứng yên và ngón bên phải chỉ lo lia.

Ngón lia tự tránh đặt xuống các nút có trong bộ phím. Nút nào của game chưa gán phím thì ứng dụng không biết để tránh. Nếu camera thỉnh thoảng khựng ở cùng một chỗ, thêm điểm cho nút ở đó hoặc dùng **Vẽ vùng lia** để chừa nó ra.

## Chỉnh chuột và hướng

- Trong **Ngắm & lia**, bắt đầu với Competitive, nhịp Auto. Dùng DPI thực của chuột. Thử một lượt F1 quay đủ 360° trong game để hiệu chỉnh theo cm. Người chơi xác nhận góc quay.
- Với chuột phải, đặt hệ số độ nhạy dưới 1 nếu muốn ngắm chậm hơn. Chuyển ADS 0 ms áp dụng ngay. Thử 60–80 ms nếu muốn tăng giảm dần. Giá trị là thời gian đổi độ nhạy, không thêm thời gian chờ cho nút bắn.
- Với WASD, thử ưu tiên hướng vừa nhấn và đổi hướng 0 ms trước. Mức cao hơn làm mềm đường chuyển giữa hai hướng đang giữ. Nhả hết phím kết thúc ngay.
- Khi thử nhịp độc lập với UI, so với chế độ thường ở cùng tốc độ chuột và cùng cảnh. Cần hai phiên riêng cho từng phương án. Tốc độ chuột đặt tay và nhịp video là hai lựa chọn riêng.

## Hiểu kết quả

**Theo dõi → Phản hồi khi chơi** nêu tín hiệu cần xem xét. Raw Input đến ghi xong kết thúc trên PC. Khứ hồi ADB đo đường truyền. FPS scrcpy là số khung được dựng, p10 dựa trên mẫu theo giây. Chỉ xem 1% Low khi có khoảng thời gian của từng khung và xác định đúng nguồn đo.

Nhấn F1 để hiện chuột, trỏ vào nút tĩnh, nhấn Ctrl + Shift + L và đợi báo sẵn sàng trước khi bấm. Lặp lại 30 lần mỗi cấu hình. Đây là phép ước lượng từ tạo chạm đến khi thấy đổi màu trên màn hình PC. Cần camera tốc độ cao để tính từ nút vật lý.

Bài đo chuyên sâu có thể kéo dài vài phút. Nếu thiếu mẫu, đổi game, máy nóng hoặc cấu hình không khớp, ứng dụng có thể giữ thiết lập hiện tại. Auto không kết hợp hai thay đổi codec và bộ giải mã chưa được đo cùng nhau. Khi không mở được cấu hình thử hoặc khi phát hiện áp lực kéo dài, ứng dụng thử lại cấu hình gốc. Nhiệt độ cao vẫn được ưu tiên xử lý.

Xem [quy trình đo](DEVICE-TEST.md) và [tình trạng kiểm thử](STATUS.md) để phân biệt kết quả mô phỏng và thiết bị thật.
