# Có nên chuyển điều khiển BDuongStacks sang Rust hoặc C++?

Đánh giá ngày 29/12/2026 trên mã sau v1.16.0, mốc `304ac9f`. Các sửa lỗi trong đợt này dùng C#. Các bản thử Rust và C++ chỉ phục vụ đo trên máy phát triển. Không bổ sung DLL vào ứng dụng.

## Quyết định đề xuất

Giữ C# cho điều khiển, giao diện và chọn cấu hình. Giữ C++ và HLSL cho GPU Super Sharp. Trước khi cân nhắc chuyển thêm mã sang native, đo xem lúc lia khựng, thời gian tăng ở đoạn chờ nhịp, chờ hàng đợi, ghi socket hay hiển thị hình ảnh.

Có thể thấy rõ lý do từ chi phí tuyệt đối. Với 8 cặp X/Y đã có sẵn, C++ tiết kiệm 70,92 ns mỗi lần tính so với C# trong phép đo dưới đây. Quy ra khoảng 0,000071 ms. Một nhịp lia 240 Hz cách nhau 4,17 ms. Chỉ cần chờ để gom đủ một gói chuột kế tiếp ở 1.000 Hz đã có thể tốn khoảng 1 ms. Vì vậy đừng trì hoãn thao tác bắn hay nhả phím để gom mẫu.

## Đo trực tiếp trên PC

Windows x64, Intel Core i7-10700F, .NET SDK 10.0.404, runtime 10.0.16 Release, Clang 23.1.8 `-O3 -ffp-contract=off`, Rust 1.101.0 `opt-level=3`. C# dùng Core.dll của dự án. Hai bản thử còn lại được gọi qua P/Invoke, một lần cho mỗi nhóm, truyền con trỏ trên vùng nhớ đã ghim sẵn. Không cấp phát hay sao chép qua bộ chuyển đổi kiểu ở mỗi lần gọi. Nếu phải đổi định dạng bộ nhớ, chi phí có thể lớn hơn.

| Công việc trên dữ liệu có sẵn | Số phần tử | C# (ns) | C++ (ns) | Rust (ns) |
|---|---:|---:|---:|---:|
| Đọc gói chuột tương đối | 1 | 4,19 | 5,88 | 6,27 |
| Đọc gói chuột tương đối | 4 | 10,38 | 11,19 | 11,88 |
| Đọc gói chuột tương đối | 8 | 16,62 | 16,70 | 16,67 |
| Nội suy hai đường cong X/Y | 1 | 7,91 | 8,12 | 8,87 |
| Nội suy hai đường cong X/Y | 4 | 33,50 | 15,18 | 18,95 |
| Nội suy hai đường cong X/Y | 8 | 93,47 | 22,55 | 27,15 |
| Đóng gói chạm scrcpy | 1 | 8,16 | 7,10 | 7,91 |
| Đóng gói chạm scrcpy | 4 | 22,97 | 17,31 | 18,24 |
| Đóng gói chạm scrcpy | 8 | 43,59 | 30,87 | 32,17 |

**Đọc bảng** — Số nhỏ hơn nghĩa là thực hiện nhanh hơn. Đơn vị là nano giây cho cả nhóm. Đo 3 tiến trình độc lập với cấu hình JIT mặc định, làm nóng trước từng tác vụ, đảo thứ tự ba bản trong 45 vòng, mỗi vòng 131.072 lần gọi. Bảng lấy trung vị của ba giá trị p50 thời gian trung bình mỗi vòng. Chênh lệch rất nhỏ có thể do nhiễu. Đây là thông lượng tính toán, không đo thời gian phản hồi của từng cú nhấp.

- Đối chiếu đầu ra từng byte trên 256 nhóm dữ liệu giả lập cho mỗi tác vụ và kích thước nhóm. Cả ba bản khớp trong tập mẫu này. Kiểm tra này không chứng minh tương đương với mọi đầu vào.
- [RelativePackets.TryRead](../Core/RelativePackets.cs) đọc gói 48 byte. Chưa gồm thời gian Windows chuyển sự kiện, kiểm tra chủ thiết bị, chuyển luồng hay giành quyền xử lý.
- [AxisResponse.At](../Core/AxisResponse.cs) tính hai hệ số trên vận tốc giả lập 0–55 cm/s. [LookFrames](../Core/LookFrames.cs) còn theo dõi quãng đường, gia tốc, góc rẽ và phần lẻ. Bản thử native chưa triển khai các bước đó. Chỉ dùng phép nội suy khi người chơi bật đường cong tương ứng.
- [Contact.Write](../Core/Mapping.cs) ghi bản tin 32 byte cho khung 2400 × 1080. Tám bản tin có thể cùng thuộc một ngón. Bài này chưa kiểm tra chi phí quản lý tám điểm chạm, lịch gửi hay ghi socket.
- Một lượt thăm dò làm nóng ngắn cho chi phí C# cao hơn nhiều ở tác vụ chạy đầu tiên. Vì vậy đã làm nóng thêm từng trường hợp trước khi chốt số. Cần đo khởi động nguội riêng nếu người dùng thấy giật ngay lần khóa F1 đầu tiên. Không dùng tỷ lệ phần trăm trong bảng ước tính ban đầu làm cam kết sản phẩm.

## Mô phỏng với bộ phím thực

Dùng bản sao của CFG người dùng, ghép điểm chạm và chọn cấu hình FPS nhanh. [AimTrial.Run](../Core/AimTrial.cs) tạo một giây chuyển động tròn 25,4 mm, tỷ lệ 20:9, khung 2400 × 1080, trần video 120. Giữ W+D, chuột phải bắn và trái ngắm. Kiểm tra còn bốn điểm trước khi nhả và về không sau khi nhả. Mỗi tổ hợp có 8.000 lượt làm nóng và 1.000 lượt đo trong mỗi tiến trình. Các số sau là trung vị phân vị của ba tiến trình.

| Chuột giả lập | Nhịp lia | p50 (µs) | p95 (µs) | p99 (µs) |
|---:|---:|---:|---:|---:|
| 1.000 Hz | 120 Hz | 74,7 | 76,4 | 85,5 |
| 1.000 Hz | 240 Hz | 89,5 | 91,1 | 105,9 |
| 8.000 Hz | 120 Hz | 300,2 | 303,6 | 316,1 |
| 8.000 Hz | 240 Hz | 319,6 | 325,0 | 341,4 |

Các số đo là thời gian thực thi trên PC để chạy hết một giây mô phỏng C# bằng đồng hồ ảo. Đã gồm khởi tạo đối tượng thử, sinh quỹ đạo và ghi kết quả vào bộ nhớ. Không có thao tác vật lý, lịch chờ thực, mạng, codec hay Android. Cả 12.000 lượt tính kết quả có bộ đếm cắt quãng lia bằng 0. Một lượt 1.000 Hz / 240 Hz có p95 tới 150 µs, nên xem cả độ dao động. Đơn vị bảng này là micro giây, khác bảng đầu.

## Nên thay đổi ở đâu?

| Thành phần | Hướng đề xuất | Điều cần đo để quyết định |
|---|---|---|
| Raw Input | Giữ [RawMousePump](../App/RawMousePump.cs) và đường dự phòng. Bơm hiện tại đã đọc các gói Windows có sẵn và chia tối đa 8 mẫu mỗi lượt chuyển. | So luồng độc lập và giao diện khi cùng DPI, cùng thiết bị và nhịp lia. Tách thời gian chờ khỏi thời gian đọc dữ liệu. |
| X/Y và nhiều ngón | Giữ C#. Chỉ thử native cho cả khối xử lý nếu có bằng chứng nghẽn CPU. | Đảm bảo cùng quỹ đạo, góc đảo, phần lẻ, ID ngón, thứ tự bắn/nhả và nhả hết khi mất focus. |
| Hàng đợi và ghi | Ưu tiên đo [TouchLink](../App/Android.cs) trước. Đã có kênh giới hạn 256 mục, bộ nhớ thuê lại và ghép chuyển động khi nghẽn. | So thời gian chờ, ghi và tổng từ chuột tới socket. Kiểm tra p95/p99 bốn điểm, mất gói, độ dài hàng đợi và lần thu gom bộ nhớ trên cùng trục thời gian. |
| Giao diện | Giữ WPF. Thử giảm tần suất cập nhật chữ và biểu đồ khi khóa chuột nếu luồng giao diện bị chậm. | Đo chéo HUD bật/tắt, cập nhật thông số bật/tắt và F11 ở cùng cảnh. Không giảm nhịp nhận chuột. |
| GPU | Giữ [Sharp.cpp](../Native/Sharp.cpp) và HLSL. | So tắt, Lite và Adaptive ở cùng GPU, kích thước và bộ giải mã. Tách thời gian shader khỏi nhịp đưa hình lên màn hình. |
| USB, Wi-Fi và Android | Điều chỉnh tải video theo đúng kết nối và nhiệt. | Đổi ngôn ngữ phía Windows không tăng trực tiếp tốc độ vật lý của liên kết, bộ mã hóa hoặc FPS game. Đo độ trễ toàn trình bằng camera ngoài. |

## Đối chứng chi phí thống kê sau v1.19.0

Ngày 29/12/2026, trên cùng PC Windows x64 i7-10700F với .NET 10 Release, đối chiếu riêng `Core/SessionLatency.cs` tại `473c675` và `ac0c248`. Biên dịch hai tệp trong cùng chương trình thử, đổi namespace, đặt `DOTNET_TieredCompilation=0`. Mỗi lần gọi `Scoped` tạo bốn số đo cho xử lý, chờ, ghi và tổng. Mốc bắt đầu là 1 tick, các mốc tiếp theo ở 50%, 90% và 100% thời gian mô phỏng, tính theo Stopwatch.Frequency. Có 1 trong 40 mẫu dài gấp ba lần. Không đợi theo thời gian này.

Đảo thứ tự A và B giữa các vòng, làm nóng hai vòng rồi lấy trung vị 11 vòng, chạy lại cả bài lần thứ hai. Bảng ghi khoảng giữa **hai trung vị** tính bằng microgiây cho trọn một lượt. Thử 140.000 lượt mỗi vòng nếu chỉ ghi, 16.000 nếu đọc sau một mẫu và 1.300 nếu đọc sau 120 mẫu. Giữ dữ liệu tích lũy theo từng trường hợp, so CSV sau mỗi vòng ngoài thời gian đo. Các kết quả CSV trùng nhau.

| Công việc mỗi lượt | Đầu vào mô phỏng | v1.16.1 (µs) | v1.19.0 (µs) |
| --- | --- | ---: | ---: |
| Ghi một mẫu | 2 ms | 0,0816–0,0848 | 0,0821–0,0823 |
| Ghi một mẫu | 12 ms | 0,0817–0,0823 | 0,0826–0,0857 |
| Ghi một mẫu và đọc thống kê | 2 ms | 2,1315–2,1419 | 1,0958–1,1026 |
| Ghi một mẫu và đọc thống kê | 12 ms | 4,5017–4,5584 | 1,1597–1,1633 |
| Ghi 120 mẫu và đọc thống kê | 2 ms | 11,84–13,42 | 10,89–10,92 |
| Ghi 120 mẫu và đọc thống kê | 12 ms | 14,30–14,45 | 10,99–11,00 |

Khi chỉ ghi, thời gian có thể tăng vài nano giây do cập nhật thêm bộ đếm. Đọc thống kê rút ngắn được vài microgiây nhờ bỏ qua cả nhóm ô đếm. Đây là phép thử đơn luồng trên dữ liệu tạo sẵn. Chưa đo tranh chấp khóa khi chơi, thời gian truyền qua mạng, FPS game hay thời gian từ bấm đến hình. Chưa có cơ sở chuyển phần này sang C++ hoặc Rust.

## Nếu cần thử native sau này

1. Lấy mốc C# ổn định trước. Dùng cùng máy, game, cảnh, độ phân giải, codec, bitrate và nhiệt độ. Thử theo thứ tự A–B rồi B–A trên USB và Wi-Fi riêng. So thời gian từ nhận chuột đến ghi socket, thời gian trong hàng đợi, p10 FPS, tỷ lệ bỏ khung và độ trễ nhìn thấy. Xem [quy trình thiết bị](DEVICE-TEST.md).
2. Nếu phát hiện nghẽn CPU thực sự trong xử lý chuột, thử trước một mô-đun C++ độc lập dùng bộ công cụ hiện có. Mỗi lần chỉ nhận các mẫu đã sẵn sàng, trả danh sách chạm vào bộ đệm do C# sở hữu. Không thêm luồng chờ để gom đủ mẫu, không gọi qua lại theo từng ngón. Không đẩy điều khiển vào tiến trình GPU. Duy trì đường C# để đối chứng và phục hồi.
3. Rust là lựa chọn cho mô-đun quản lý trạng thái nhiều ngón nếu nhóm muốn dùng cơ chế sở hữu bộ nhớ của Rust và sẵn sàng duy trì thêm công cụ biên dịch. Ranh giới con trỏ giữa hai ngôn ngữ vẫn cần kiểm tra. Không triển khai cả Rust và C++ cho cùng một tác vụ trong bản phát hành.
4. Ngưỡng đề xuất cho một thử nghiệm là p95 từ chuột tới ghi socket giảm ít nhất 0,5 ms qua nhiều lượt tương đương, p99 bốn điểm và tỷ lệ bỏ khung không tăng, p10 không giảm, không có lần dính ngón hoặc phát lại đầu vào. Đó là tiêu chí ra quyết định cho thử nghiệm tiếp theo. Chưa có số đo điện thoại xác nhận mức cải thiện này.
