# GPU Super Sharp

Từ v1.35.0, phép so FPS khi chơi kiểm tra game, màn hình Windows, Hz Android và khoảng nhiệt của toàn bộ hai lượt. Game đang mở được đối chiếu bằng mã băm trong phiên. Phần đo chỉ đọc thêm tần số Android khoảng 20 giây một lần khi đang lấy mẫu. Nếu thiếu thông tin, chỉ hiện số liệu riêng. Đổi cảnh trong cùng game vẫn có thể làm lệch kết quả.

**So FPS khi chơi từ v1.31.0** yêu cầu mỗi mức đủ 120 mẫu trong 114–126 giây. Giữ nguyên cửa sổ, GPU và cấu hình lọc, dùng nút GPU trên thanh chiếu để bật hoặc tắt. Nếu log dồn, cửa sổ đo bị ngắt hoặc thay mức lọc giữa lượt, ứng dụng bắt đầu đo lại. Xem thời lượng thực cạnh FPS và p10. Mục Theo dõi có phép so riêng dùng 60 mẫu.

## Super Sharp 3.0 từ v0.103.0

Hạn chế viền sử dụng khoảng sáng của bốn điểm lân cận để giảm viền ở vùng sáng ít chi tiết, ví dụ bầu trời trong video nén. Không thêm ảnh lịch sử hay lượt đọc texture. Giữ mặc định nhanh cho Thi đấu, dùng Thích ứng hoặc chọn Balanced trong danh sách bộ màu khi muốn cân bằng. Gốc tắt bộ lọc. Không thay đổi nguồn hình trên Android.

Thử độ nét lưu tạm chi phí của tổ hợp tùy chỉnh gần nhất theo màu, độ nét, Lite, phóng nét, bảo vệ FPS và hạn chế viền. Đổi thông số sẽ ẩn kết quả không khớp. Với các mức nhanh, không gợi ý chuyển sang mức rẻ hơn nếu chênh FPS trung bình kém hơn trên 1 FPS, tỷ lệ bỏ cao hơn trên 0,1 điểm phần trăm hoặc p99 dựng chậm thêm trên 0,5 ms khi có đối chứng. Chỉ số cũ dùng hạn chế viền được tách bằng phiên bản phép đo 5.

Trong kiểm thử D3D11 trên RTX 3060, driver 32.0.16.1088, mẫu NV12 tổng hợp 480×256, bốn vị trí, không codec hay mạng, tổng độ lệch tuyệt đối RGB ở nền sáng của mẫu BT.709 toàn dải giảm từ 64.503 xuống 50.835 ở NIS và từ 16.332 xuống 12.618 ở Lite. Trên nét tâm ngắm, hai tổng giữ nguyên 4.545 và 11.508. Các tổng chỉ dùng để so mẫu trong Native/Verify.cpp. Cần đo trên game để đánh giá chất lượng và FPS.

## Super Sharp 2.6 từ v0.99.0

**Hạn chế viền sáng và nhiễu nén** giảm phần nét cộng ra ngoài khoảng sáng cục bộ ở các mảng trung tính ít tương phản, mạnh nhất ở nguồn có cạnh dài tới 1280 px. Tác động bổ sung giảm dần đến 0 tại 1920 px. NIS và Lite dùng lại mẫu đã đọc trong cùng khung. Tắt Hạn chế viền nếu chi tiết nhỏ bị mềm.

**Ưu tiên FPS** theo dõi hai khoảng riêng dài khoảng một giây ở trần 120 FPS. Mỗi khoảng phải có 100–130 lần gửi khung, ít nhất sáu lần cách nhau trên 12,5 ms kèm thời gian xử lý PC từ 2 ms. Cần ít nhất 20 mẫu GPU, ít nhất một nửa và cả mẫu hiện tại đắt (từ 0,8 ms khi phóng hoặc 1,2 ms ở cỡ nguồn). Khi đủ bằng chứng, hạ một mức phóng → cỡ nguồn hoặc cỡ nguồn → Lite. Nhánh này không tự tắt Lite. Các cơ chế bảo vệ trước đó vẫn hoạt động. Mạng chậm riêng lẻ không đủ để kích hoạt.

**So FPS khi chơi** dùng hai khoảng trong phiên, mỗi khoảng giữ 120 báo cáo gần nhất khi hình đang chuyển động. Dùng nút GPU trên thanh chiếu, cùng địa điểm và đường chạy trong game. Thao tác chọn so FPS sẽ đóng chế độ chia đôi hình. Bỏ qua báo cáo giao thời của mỗi mức. Một lần giật vẫn tính vào trung bình. Ba mẫu gần tĩnh liên tiếp, khoảng ngắt trên 2,5 giây, đổi khung chiếu, GPU, trần FPS hoặc cấu hình sẽ hủy cặp đang đo. Đủ hai mức thì giữ kết quả để xem. Bỏ chọn và chọn lại để đo mới. Không lưu tệp hoặc phát lệnh chạm. Cảnh chơi hoặc tải máy thay đổi có thể làm lệch kết quả.

**Thử độ nét** vẫn dùng Gốc → lọc → Gốc. Theo từng chế độ, hiển thị chi phí GPU p95 chia thời gian một khung, chênh lệch FPS và tỷ lệ bỏ khung. Chênh lệch khoảng khung p99 chỉ hiện khi đủ ba lượt, mỗi lượt từ 100 mẫu và hai lượt Gốc lệch tối đa nửa khung. Các số này đo ở PC.

## Super Sharp 2.5 từ v0.95.0

Bật **Hạn chế viền** để giảm phần nét cộng thêm trên lưới tương phản cao khi lia. Cả NIS và Lite dùng lại bốn điểm lân cận trong cùng khung. Chỉ giảm phần cộng khi cả bốn điểm có độ sáng gần nhau và cách xa điểm giữa. Các nét liền có điểm kề hỗ trợ vẫn giữ độ nét. Không thêm bề mặt lưu khung hoặc bộ lọc theo thời gian. Tắt làm nét để xem bản gốc.

Ở trần 120, khi đã về cỡ nguồn và bật bảo vệ, cần ba lần vừa có khung bỏ vừa mất ít nhất 1,5 ms lọc, cách nhau ít nhất 1,6 giây trong 8 giây. Cửa sổ phải có ít nhất 20 mẫu và từ một phần ba số mẫu tốn ít nhất 1,2 ms. Khi đủ điều kiện, trình phát tạm chuyển NIS sang Lite. Các ngưỡng bảo vệ cho tải cao liên tục vẫn hoạt động riêng. Mất khung do Wi-Fi với GPU nhẹ không đủ để kích hoạt.

Đo hai chế độ trở lên trên cùng game và GPU. Nếu p95 bộ lọc đang chọn chiếm ít nhất 12% ngân sách khung và có lựa chọn nhẹ hơn ít nhất 20%, bảng chi phí nêu mức chênh đã đo. Nếu tất cả các mức đã đo đều chiếm từ 18%, thử **Gốc**. Đây là thời gian lọc trên GPU. Mức thay đổi FPS và độ trễ chơi phải đo riêng. Gợi ý không đổi cấu hình.

## Super Sharp 2.3 từ v0.87.0

Bật hạn chế viền ở Lite hoặc Thích ứng để giảm phần nét cộng thêm trên vùng tối có khối nén và cạnh sáng gần trắng. Giữ nguyên màu nguồn trước chỉnh màu. Dùng cùng các điểm lân cận đã đọc, không thêm ảnh lịch sử. Bật tắt thủ công và chế độ Gốc có hiệu lực ngay.

Khi bảo vệ FPS đã hạ phóng nét, chỉ thử phục hồi nếu đủ mẫu ổn định, đang nghỉ và không phát hiện hai GPU khác nhau giữa giải mã và dựng hình. Khi phục hồi tự động, tăng dần độ nét từ khoảng 65% lên mức đặt trong khoảng 0,48 giây. Không thêm bộ đệm hình. Trên laptop có hai GPU, dùng **So hai GPU** khi có dữ liệu không khớp. Nhấn lại Gốc sẽ tắt bộ lọc.

Bài thử `scripts/test-sharp.ps1` so sánh tổng độ lệch tuyệt đối kênh màu với ảnh không lọc tại cùng vị trí trong hai vùng ảnh tổng hợp lúc đặt nét 100%. Vùng tối dùng ô 8 × 8 kèm dao động mức sáng, vùng thứ hai có vân ở tông trung. Mục tiêu là giảm phần nhiễu được tăng cường trong vùng tối trong khi còn chi tiết ở tông trung. Cần xem thêm Wi-Fi thực để đánh giá cảm nhận.

## Super Sharp 2.2 từ v0.83.0

Khi bật bảo vệ FPS và phóng nét ở trần 120, phần mềm theo dõi cả trường hợp GPU chậm từng đợt. Cần từ 20 mẫu, ít nhất một phần tư số mẫu có chi phí từ 0,8 ms và hai thời điểm chậm có bỏ khung cách nhau từ 1,6 đến 6 giây. Khi đó bộ lọc về cỡ nguồn trước. Giữ nguyên nếu chỉ có RTT cao hoặc một đợt bỏ khung đơn lẻ trong tiêu chí này.

Lite 18% có nút riêng trên thanh năm chế độ, dùng bốn điểm ảnh lân cận và không phóng nét. Khi bật hạn chế viền, shader nén phần vượt quá tương phản cục bộ, nhất là cạnh chữ sáng trên nền tối và vùng nhiễu độ phân giải thấp. Không dùng lịch sử khung hình. Thi đấu giữ đường làm nét gốc không bật hạn chế viền. Dùng Gốc để ngừng lọc.

Chọn chế độ rồi **Thử độ nét** với cùng cảnh chuyển động. Sau ba lượt đủ dữ liệu, hàng dưới nút cho biết thời gian shader p95 tính bằng ms. Mũi tên lên chỉ lần đo có phóng nét. Dấu gạch biểu thị chưa có mẫu phù hợp. Gốc không chạy shader. Chỉ so trong cùng điều kiện. Bảng tạm thay nhóm kết quả khi lần đo hợp lệ tiếp theo đổi điện thoại, game, GPU, luồng hoặc cửa sổ. Bộ màu riêng của game có thể làm cấu hình không còn trùng nút chọn nhanh. Xem cả FPS, khung bỏ, tải PC và nhiệt độ trước khi chọn.

## Super Sharp 2.1 từ v0.79.0

Chọn Gốc để ngừng lọc nhưng giữ mức chỉnh. Thi đấu làm nét 20% ở cỡ nguồn. Thích ứng dùng 24%, cho phép phóng nét và hạn chế viền sáng. Ultra Sharp dùng 55%, có thể làm rõ cả nhiễu, nên so cùng cảnh trước khi giữ. Ba nút bật lọc đều bật bảo vệ FPS. Chọn Lite trong phần chỉnh chi tiết để giảm chi phí. Công tắc Gốc và công tắc GPU Super Sharp tắt bộ lọc ngay trong phiên BDSharp. Khi đang dùng trình phát gốc, cần mở phiên mới để bật lọc.

Tùy chọn hạn chế viền sáng dùng bốn điểm xung quanh trong cùng khung để giới hạn phần tăng độ nét theo độ phân giải và độ sáng vùng ảnh. NIS cần đọc thêm bốn mẫu, Lite dùng lại các mẫu đã có. Không tạo khung hình trung gian. Thanh so sánh trên ảnh mẫu chỉ minh họa. Bật So hai bên trên màn hình chiếu để so bộ lọc thật và kéo đường chia. Độ nét cao không thể khôi phục chữ hay chi tiết đã mất khi truyền ảnh.

## Tối ưu Wi-Fi + GPU từ v0.76.0

1. Ghép điện thoại qua Wi-Fi và mở game. Bật chế độ game FPS, bộ phím và Super Sharp. Để video, cạnh dài và bitrate ở Auto, chọn trần Auto hoặc 120 FPS. Dùng H.264 hoặc H.265, không ghi hình. Với Wi-Fi tiêu chuẩn, đặt đệm 0 ms. Nút Tối ưu Wi-Fi + GPU xuất hiện ở trang GPU khi cấu hình phù hợp và kế hoạch đạt 90 hoặc 120 FPS.
2. Giữ cùng cảnh chuyển động và kích thước cửa sổ. Bấm nút khi sẵn sàng. Bài thử chỉ đọc, không gửi phím. Có 3 lượt so GPU và tối đa 9 lượt Wi-Fi, mỗi lượt 15 giây chưa kể mở phiên. Có thể bấm Dừng đo. Nếu Windows có nhiều mạng đang hoạt động, không nhận diện được điện thoại hoặc GPU giải mã và dựng hình khác nhau, phần mềm sẽ bỏ đề xuất theo mạng.
3. Phần mềm thử codec được máy hỗ trợ, bitrate thấp hơn, cạnh dài nhỏ hơn, đệm 0/4/8 ms và tắt phóng nét khi phù hợp. Hai lượt đối chứng ở đầu và cuối phần Wi-Fi phải đủ ổn định. So FPS thấp (p10), tỷ lệ bỏ khung, RTT ADB và khoảng thời gian giữa các khung. Chỉ đề nghị tăng đệm khi p10 tăng ít nhất 3 FPS và nhịp dựng p99 cải thiện nhiều hơn phần đệm thêm ít nhất 1 ms. Giảm bitrate hoặc cạnh dài có thể mất chi tiết. RTT ADB không đo độ trễ từ tay tới hình.
4. Đọc gợi ý và bấm Áp dụng trong 5 phút hoặc giữ nguyên. Có thể Hoàn tác. Mỗi game trên một hồ sơ thiết bị giữ tối đa 4 kết quả theo mã băm mạng cục bộ, dùng tối đa 7 ngày. Mã này có thể trùng khi Windows coi hai mạng là cùng hồ sơ. Phần mềm đối chiếu lại khi lưu và khi mở phiên. Nếu game, mạng, thông số gốc, GPU đã chọn hoặc bộ lọc không khớp thì bỏ qua. Mở lại phiên để đổi cấu hình video khi chuyển game. Nếu cấu hình đã đo không khởi động được, phần mềm thử lại cấu hình gốc.

Để kiểm tra nhanh việc bật tắt, dùng `pwsh -File scripts/test-sharp.ps1 -Switches` sau khi dựng Native. Bài thử luân phiên Lite và phóng nét 6.000 lần trên ảnh tổng hợp, kiểm tra nhả tài nguyên và ghi mức nhớ sau mỗi 500 lần. Từ v0.76.0, hình được xử lý ngay, còn truy vấn đo thời gian GPU chỉ được tạo từ khung thứ tám của cùng đầu ra để tránh cấp phát liên tục khi đổi nhanh.

## Super Sharp 2.0 từ v0.74.0

Tắt Super Sharp để trở về hình gốc. Chọn Super Sharp Lite hoặc bật Lite để dùng bộ lọc năm điểm ở độ phân giải nguồn, giữ chỉnh màu và bỏ phóng nét. FPS Competitive ưu tiên tốc độ. Balanced và Ultra Sharp cho phép phóng nét. Adaptive · Wi-Fi bật bảo vệ FPS, phóng nét và giảm khuếch đại nhiễu nén. Tùy chọn giảm nhiễu chỉ hạn chế tăng các biến thiên nhỏ trong một khung, có thể làm mềm chi tiết và không phục hồi dữ liệu đã mất khi nén. Hai công tắc Lite và giảm nhiễu là thiết lập chung.

Ở trần 120, nếu phần lớn mẫu shader cao kéo dài, bộ bảo vệ bỏ phóng nét ở khoảng 0,8 ms, chuyển qua Lite ở 1,2 ms rồi tạm bỏ lọc ở 1,5 ms. Ngưỡng tính theo ngân sách từng khung và có thể bảo vệ sớm hơn khi bỏ khung. Lite không tự bật phóng nét trở lại. Muốn thử lại sau khi giảm chất lượng, tắt rồi bật bộ lọc. Kiểm tra với scripts/test-sharp.ps1 -Benchmark hoặc -Hour để thử luân phiên phóng nét và Lite trong 60 phút trên ảnh NV12 giả lập. Không thay cho phép đo game thật.

## Tối ưu USB + GPU từ v0.72.0

1. Cắm USB, mở game, dừng chiếu. Trong Hình và tiếng bật USB Ultra Low Latency, chọn Auto, ưu tiên chơi FPS, dùng lớp phủ điều khiển. Để độ phân giải và bitrate tự động, chọn H.264 hoặc H.265. Bật Super Sharp. Nếu kế hoạch hiện tại là 1600 px với trần 90 hoặc 120 FPS, nút Tối ưu trải nghiệm đổi thành Tối ưu USB + GPU.
2. Nhấn nút này. Giữ nguyên cảnh chuyển động và cửa sổ. Ba lượt 15 giây so sánh bộ lọc. Nếu có đối chứng phù hợp, điện thoại vật lý, nhiệt độ pin và cùng GPU D3D11, phần mềm có thể thử thêm codec điện thoại đã công bố. Nếu p10 thấp hoặc nhịp dựng p99 cao và chưa có phương án tốt, có thể thử 1280 px ở codec gốc. Mỗi phương án thêm 15 giây đo và 15 giây lặp lại đối chứng. Tổng thời gian video tối đa 105 giây, chưa tính khởi động. Nút Dừng đo hủy phép thử. Không gửi thao tác vào game.
3. Xem p10 FPS, khung bỏ, thời gian dựng, xử lý PC và RTT. Phương án phải tốt hơn cả hai đối chứng theo ít nhất một tiêu chí trên từng cặp và không vượt ngưỡng suy giảm khác. Giảm cạnh dài có thể mất chi tiết. Nhịp khung tốt hơn không chứng minh độ trễ thao tác đến hình đã giảm.
4. Chỉ bấm Áp dụng khi muốn lưu cho game và điện thoại hiện tại. Hoàn tác để khôi phục hồ sơ trước. Khi mở phiên mới, bộ codec hoặc độ phân giải đã đo chỉ dùng qua USB nếu vẫn khớp cấu hình, bộ lọc, lựa chọn GPU và còn hạn 7 ngày. Không thay đổi thiết lập chung. Đổi game khi đang chiếu sẽ không tự khởi động lại video để đổi codec. Mở lại phiên nếu muốn đổi theo game. Tắt USB Ultra Low Latency hoặc Super Sharp trước khi mở phiên để bỏ qua đề xuất USB.

Nếu không thấy đề xuất video, kiểm tra đủ các điều kiện trên, tín hiệu pin, GPU giải mã và tốc độ cảnh chuyển động. Khi thiếu mẫu hoặc không thể xác minh cùng kích thước cửa sổ, phần mềm không khuyến nghị đổi video. Không có phép đo USB tự chạy từ chức năng này.

## Từ v0.70.0

Khi chiếu bằng BDSharp, kiểm tra GPU giải mã và GPU dựng hình ở mục chọn GPU. Nếu chúng khác nhau hãy thử So hai GPU, đối chiếu nhịp dựng ở cùng cảnh trước khi đổi. Nếu khung giải mã không cung cấp bề mặt D3D11, giao diện báo chưa xác định. Không can thiệp lựa chọn GPU của Windows.

Shader giới hạn viền màu đậm và giảm tăng sáng ở vùng gần trắng, giữ một lượt xử lý. Khi bảo vệ FPS đã bỏ phóng nét, chỉ thử lại một lần sau ít nhất 20 giây có mẫu ổn định, FPS đạt 95% trần, pin dưới 40 °C, còn dư thời gian xử lý và đang nghỉ tay. Thiếu số đo thì giữ mức nhẹ hơn. Không tự bật lại bộ lọc đã tắt hoặc tạm dừng.

## Tối ưu trải nghiệm từ v0.68.0

Kết nối điện thoại, mở game và dừng chiếu. Nếu có nhiều GPU, có thể dùng **So hai GPU** trước để chọn card. Chọn **Tối ưu trải nghiệm** trong GPU Super Sharp. Giữ cùng cảnh chuyển động và kích thước cửa sổ trong ba lượt 15 giây. Có thể dừng ở trang Theo dõi. Phần mềm kiểm tra tại chỗ bộ phím gắn với game hoặc bộ đang chọn. Kết quả bốn điểm không gửi thao tác sang Android và không tự chỉnh vai trò, DPI hay trục Y.

Với Wi-Fi Auto, nếu cả ba lượt đều có dấu hiệu nghẽn và bỏ khung, có thể có thêm một lượt 15 giây ở bitrate thấp hơn. Chỉ gợi ý giảm khi tỷ lệ bỏ khung giảm ít nhất một điểm phần trăm và p10 tăng ít nhất 3 FPS hoặc khứ hồi p95 giảm ít nhất 3 ms, kèm kiểm tra nhịp dựng và GPU. Hình có thể mất chi tiết. Đo lại nếu đổi mạng. Không dùng khứ hồi ADB để suy ra thời gian tay đến hình.

**Áp dụng** lưu lựa chọn bộ lọc theo game và đường truyền trong hồ sơ thiết bị. Giới hạn bitrate mới nếu có chỉ dùng khi bắt đầu chiếu Wi-Fi với Super Sharp và video Auto phù hợp trong tối đa bảy ngày. Giữ mức thấp hơn nếu phiên đã chọn mức thấp hơn. Không đổi giữa trận khi chuyển ứng dụng. Không can thiệp cấu hình video thủ công, USB hoặc lúc tắt Super Sharp. **Hoàn tác** khôi phục cả liên kết cũ trong phiên quản lý hiện tại. **Bỏ liên kết** gỡ toàn bộ thiết lập hình ảnh của game. Không thêm tự đo nền.

## So hai GPU và chế độ Adaptive từ v0.65.0

Trên máy có từ hai GPU, chọn một GPU cụ thể trong **GPU dựng hình**, bấm **So hai GPU** rồi chọn card còn lại. Giữ cùng cửa sổ, game và cảnh chuyển động. Máy đo lần lượt card thứ nhất, card thứ hai rồi quay lại card thứ nhất. Mỗi lượt có bộ lọc và kéo dài 15 giây. Có thể dừng ở trang Theo dõi. Khi kết quả đủ rõ, tự chọn GPU được đề xuất cho lần chiếu sau. Không đổi cấu hình Windows. GPU thực lấy từ thiết bị dựng hình. Bộ giải mã có thể dùng thiết bị khác.

**Ưu tiên FPS · Adaptive** theo dõi cả tải kéo dài và tải lúc cao lúc thấp. Khi đang phóng nét, nếu chi phí shader chiếm ít nhất 18% ngân sách khung ở ít nhất 3/4 số mẫu gần đây trong khoảng kéo dài, phần mềm có thể chuyển về làm nét ở cỡ nguồn. Giữ bước bảo vệ tạm dừng lọc khi cần. Dùng nút tia sáng để thử lại khi máy đã nguội. Chế độ này không thay đổi bộ màu đã lưu và không tự kích hoạt khi công tắc lọc đang tắt.

## Tối ưu cho game này từ v0.64.0

1. Kết nối Android, mở game và để cảnh chuyển động ổn định. Chọn GPU, độ nét và chế độ phóng muốn thử. Dừng chiếu trước khi đo. Khi đã liên kết game, phép thử dùng bộ màu đã lưu của game đó.
2. Chọn **Tối ưu cho game này** trên trang GPU. Phần mềm thử hình gốc → bộ lọc → hình gốc, mỗi lượt 15 giây. Bài đo không điều khiển game. Giữ nguyên kích thước cửa sổ và ứng dụng. Dừng bằng nút Dừng đo trên trang Theo dõi. Từ 43 °C trước một lượt, ứng dụng dừng thử.
3. Xem GPU thực, giới hạn màn hình, FPS, p10, khung bỏ, thời gian dựng và khứ hồi. Nhịp chuột ở đây là cấu hình. Trong phiên chơi có Super Sharp, khi đủ 30 mẫu lia bốn điểm có thể xem p95 từ chuột đến ghi socket trên PC. Cần đo riêng phản hồi trên màn hình.
4. **Áp dụng** lưu gợi ý hình gốc, làm nét ở cỡ nguồn hoặc cho phép phóng nét cho game và kiểu kết nối hiện tại. Màu và cường độ được dùng chung trong hồ sơ, lựa chọn phóng nét USB và Wi-Fi tách riêng. Nếu chuyển sang cỡ nguồn hãy thử lại với phóng nét tắt để kiểm chứng. Không tự đổi độ nhạy, vai trò chuột, bitrate hoặc trần FPS. Công tắc chính vẫn ưu tiên. Tắt toàn bộ Super Sharp để quay về trình phát gốc từ lần mở sau.
5. **Hoàn tác** trong cùng hồ sơ để khôi phục liên kết trước đó. **Bỏ liên kết** xóa bộ màu cùng thiết lập tối ưu cho cả hai đường truyền của game trong hồ sơ này. Khi đổi GPU, độ phân giải, bộ màu hoặc mạng, nên đo lại.

## Nhịp dựng hình từ v0.63.0

Khi dùng Super Sharp, xem p95/p99 khoảng cách giữa các khung video được dựng, thời gian xử lý phía PC và số khoảng chậm liên tiếp lớn nhất. Tính trên tối đa 512 mẫu gần nhất, cần ít nhất 60 mẫu. Khoảng chậm vượt 1,5 lần thời gian lý tưởng ở trần hiện tại. Cảnh ít chuyển động, mạng, giải mã và lịch chạy của Windows đều có thể thay đổi kết quả. Chi phí xử lý PC bao gồm chuẩn bị texture và gọi dựng hình, có thể gồm cả thời gian chờ. Số đo này khác chi phí shader và không xác định thời điểm màn hình phát sáng.

## Chọn GPU từ v0.61.0

Chọn **GPU dựng hình** trước khi chiếu với Super Sharp hoặc trước khi chạy Thử độ nét. Tự động giữ GPU mặc định của trình phát. Laptop có thể thử từng GPU khi cắm sạc, giữ nguyên màn hình và cảnh thử rồi so p10, khung bỏ, nhiệt độ và thời gian xử lý. Cấu hình áp dụng cho lần mở sau. Dòng trạng thái khi bật lọc lấy GPU từ thiết bị Direct3D thật. Bộ giải mã và game trên điện thoại có thể dùng GPU khác.

Khi tháo card hoặc không thể xác định đúng card, chương trình dùng lựa chọn tự động. Nếu tạo thiết bị Direct3D trên card đã chọn thất bại, trình phát thử lại adapter mặc định. **Đặt lại GPU** tắt bộ lọc, trả về tự động và giữ bộ màu đã gắn với game. Chọn Performance hoặc FPS Competitive để tắt phóng nét. Balanced và Ultra Sharp cho phép phóng nét. Tắt bộ lọc để xem hình gốc.

## Từ v0.60.0

Mở mục **GPU Super Sharp** sau Hình và tiếng. Bắt đầu với FPS Competitive và bật Ưu tiên FPS. Chọn Tự nhiên để giữ màu gốc, Rực rỡ để tăng bão hòa hoặc Ultra Sharp để tăng độ nét. Muốn giảm tải khi phóng to, tắt Phóng nét. Kéo giảm cường độ chủ yếu thay đổi hình ảnh. Tắt công tắc chính để trở lại cấu hình phát gốc vào lần mở sau. Từ v0.57.1 lựa chọn gốc được bảo toàn. Máy từng bị thay đổi trước đó cần đặt lại hai tùy chọn tích hợp và giải mã bằng tay một lần.

Mở phiên với bộ lọc để chỉnh trực tiếp. Bật So hai bên và kéo thanh chia, rời trang để trở về toàn khung. Ảnh mẫu chỉ mô phỏng hiệu ứng. Khi mở ở chế độ gốc cần mở phiên mới để có bộ lọc. Nút tia sáng bỏ qua bộ lọc ngay trong phiên, vẫn dùng cùng tiến trình và không đổi bộ đệm. Hình gốc ở chế độ chia đôi vẫn chạy shader nên không dùng để so tốc độ.

Để gắn cấu hình, mở game trên điện thoại, chọn Lưu cho game. Mỗi điện thoại giữ tối đa 128 liên kết theo tên gói. Cường độ và màu được nạp khi trở lại game trong phiên có lọc. Lựa chọn chung áp dụng với game chưa gắn. Nạp sao chép bộ màu đã lưu vào trang chỉnh. Chọn Lưu cho game sau khi sửa để cập nhật bản gắn. Bỏ liên kết giữ nguyên bộ phím. Không có liên kết thì không cần truy vấn tên game riêng cho màu.

**Bảo vệ hai bước.** Khi đo được xử lý quá tải kéo dài, dừng phóng nét trước nếu đang phóng, sau đó mới tắt bộ lọc nếu vẫn quá tải. Không tự bật lại liên tục. Nút tia sáng có thể dùng để tắt rồi thử lại. Tỷ lệ thời gian GPU trên mỗi khung được tính theo trần FPS, không phải mức tụt FPS. Tại 120 FPS, các ngưỡng gợi ý là 0,3 / 0,8 / 1,5 / 2 ms. Dùng Thử độ nét để xem thay đổi FPS tuyệt đối và phần trăm so với trung bình hai lượt gốc. Nếu thiếu dữ liệu hoặc mạng thay đổi nhiều, thử lại với cảnh ổn định.

## Chơi trên PC

1. Mở **GPU Super Sharp**, bật lọc, thử độ nét 20%. Khi bật, ứng dụng tạm dùng cửa sổ tích hợp và giải mã GPU. Dùng bộ phím BDuongStacks và tắt ghi MKV.
2. Bắt đầu chiếu. Đưa chuột lên biểu tượng tia sáng để xem trạng thái thực tế. Bấm để so hình gốc và hình xử lý trong cùng phiên. Chỉ thay đổi video, không phải nối lại điện thoại. Khi đang khóa chuột, nhả khóa trước khi thao tác trên thanh công cụ.
3. Nếu chữ hoặc viền vật thể xuất hiện quầng sáng, giảm độ nét. Độ nét 1–100% thay đổi cường độ hiệu ứng. Muốn dùng trình phát gốc ở phiên sau, bỏ chọn **Bật GPU Super Sharp** trên trang GPU.
4. Giữ **Ưu tiên FPS · tự giảm tải GPU** khi chơi. Nếu bảo vệ kích hoạt, nút tia sáng cho phép thử lại. Phiên mới vẫn dùng lựa chọn đã lưu. Trên PC yếu nên bắt đầu với tính năng tắt.

## Khả năng tương thích

Áp dụng trên PC Windows x64 khi cửa sổ tích hợp sử dụng Direct3D 11 hỗ trợ compute shader 5.0, texture NV12 và dải màu SDR BT.601 hoặc BT.709 hỗ trợ. Cần kiểm tra trạng thái thực tế trên từng GPU và driver. Với video không tương thích, phần mềm có thể dùng hình gốc. Xoay bằng bộ lọc hiển thị riêng của scrcpy có đường vẽ khác. Không ép đổi codec của điện thoại, không tăng bitrate hay thêm đệm để làm nét.

Shader dùng NVIDIA Image Scaling. Khi cả hai chiều hiển thị từ 1 đến 2 lần ảnh nguồn và tổng không quá 8.294.400 điểm ảnh, có thể phóng và làm nét trong cùng lượt tính toán. Cỡ khác làm nét ảnh nguồn rồi để trình phát co giãn. Không phục hồi được mọi chi tiết đã mất qua nén. Ảnh bị nén mạnh có thể lộ nhiễu rõ hơn.

## Đo thủ công

**Theo dõi → Thử độ nét** chạy ba lượt 15 giây, hình gốc → làm nét → hình gốc. Dùng cùng trình phát, yêu cầu giải mã GPU, giữ nguyên codec, bitrate, trần FPS và đệm. Bài thử không gửi thao tác, không ghi video hay lưu cấu hình mới. Cho điện thoại chạy cùng cảnh chuyển động lặp lại, giữ nguyên ứng dụng và cửa sổ. Nút Dừng đo hủy bài thử. Nếu thiết bị quá nóng, để nguội rồi thử lại.

- FPS trung bình và p10 theo giây lấy từ scrcpy. p10 thấp hoặc nhiều khung bị bỏ khi bật là dấu hiệu cần xem lại mức tải. Máy có màn hình 60 Hz hoặc game chỉ chạy 60 FPS vẫn bị giới hạn tương ứng.
- Khứ hồi ADB p95 phản ánh đường điều khiển thử. P95 GPU đo riêng thời gian tính toán của shader. Nhịp cửa sổ Windows có thể lặp khung. Không lấy một trong ba giá trị làm độ trễ từ tay đến hình.
- Khi hai lượt gốc không ổn định, cỡ đích thay đổi, khác decoder hoặc khứ hồi dao động quá nhiều, thử lại. Không tự áp dụng gợi ý vào cấu hình.
- Kiểm tra phản hồi riêng trong phiên chơi với Ctrl + Shift + L và một nút đổi màu an toàn. So tắt/bật nhiều lần với cùng độ phân giải, codec, mức pin, nhiệt độ, chế độ điều khiển và mạng. Xác minh đi chéo, giữ phải bắn, trái ngắm, lia, đảo hướng và nhả phím khi rời cửa sổ. Không dùng ảnh tĩnh để suy ra FPS khi lia.

## Bảo vệ trong phiên chơi

GPU được lấy mẫu tối đa một lần mỗi 8 lượt vẽ khi bật lọc. Nếu timestamp hợp lệ, ngưỡng tạm tắt là 20% thời gian một khung theo trần đã chọn hoặc 10% khi có khung bỏ gần đây. Cần ít nhất 5 mẫu mới vượt ngưỡng kéo dài tối thiểu 1,5 giây. Khoảng trống trên 0,8 giây hoặc mẫu dưới ngưỡng cắt chuỗi. Mạng dao động riêng lẻ không đủ kích hoạt. Không buộc GPU chờ để lấy kết quả. Nếu thiếu timestamp, có thể tắt bằng tay. Bài thử ba lượt chủ động giữ cố định trạng thái từng lượt.

## Kiểm thử trên máy phát triển

Sau scripts/setup.ps1, chạy `pwsh -File scripts/test-sharp.ps1 -Benchmark`. Dùng cửa sổ ẩn và NV12 tổng hợp BT.709, mức nét 20%, đầu ra 1920×1080. Thử nguồn 1920×1080 và 1280×720 ở màu trung tính rồi FPS Competitive. Thử thêm nguồn 720p với FPS Competitive tắt phóng nét. Mỗi ca có 60 lần làm nóng rồi 1.200 lượt tính ở nhịp mục tiêu 120 Hz. Ghi thời lượng thật, số mẫu, p50, p95 và p99. Không có codec, luồng Android hay mạng trong phép thử này. Kết quả chỉ áp dụng cho GPU và điều kiện đang thử. Kiểm tra riêng bằng scripts/check.ps1 và thử lại với Android trước khi công bố hiệu năng chơi game.
