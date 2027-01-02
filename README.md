<h1 align="center">BDuongStacks</h1>

<p align="center">
  <strong>Chơi game Android trên Windows bằng bàn phím và chuột</strong><br>
  Chiếu màn hình qua USB hoặc Wi-Fi · Gán phím theo game · Tùy chỉnh độ nét bằng GPU
</p>

<p align="center">
  <a href="https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/latest"><strong>Tải bản mới nhất cho Windows x64</strong></a>
  · <a href="#bat-dau">Bắt đầu</a>
  · <a href="#bo-phim">Bộ phím</a>
  · <a href="#do-tre">FPS và độ trễ</a>
  · <a href="#video">USB và Wi-Fi</a>
  · <a href="#gpu">GPU Super Sharp</a>
  · <a href="docs/STATUS.md">Kết quả kiểm thử</a>
</p>

**Game chạy trên điện thoại Android, bạn điều khiển từ PC.** BDuongStacks dùng [scrcpy](https://github.com/Genymobile/scrcpy) để chiếu màn hình và truyền âm thanh sang Windows, đồng thời chuyển thao tác bàn phím và chuột thành điểm chạm. Bạn dùng được tài khoản và game đã cài trên điện thoại.

Ví dụ trong game bắn súng, giữ `W + D` để đi chéo, giữ **chuột phải để bắn**, giữ **chuột trái để ngắm**, rồi rê chuột để lia tâm. Bốn điểm chạm hoạt động độc lập. Nhả ngắm vẫn giữ được hướng chạy và nút bắn. Bạn có thể đảo vai trò hai nút chuột.

| Bạn muốn làm gì? | Cách bắt đầu |
| --- | --- |
| Chiếu điện thoại, xem video hoặc trình diễn ứng dụng | Chọn **Bắt đầu chiếu**. Bật âm thanh nếu điện thoại chạy Android 11 trở lên và ứng dụng cho phép thu tiếng. |
| Chơi game bắn súng qua cáp | Chọn **Chơi FPS**. Thử **USB Ultra Low Latency** và hình **Gốc** trước khi tăng độ nét. |
| Chơi không dây | Bắt đầu với **Wi-Fi Thi đấu**. Khi mạng ổn định, thử **Thi đấu HD** để nhìn rõ mục tiêu ở xa. |
| Chơi game có nhiều nút kỹ năng | Tạo bộ phím riêng, gán một phím cho nhiều điểm chạm hoặc đặt các thao tác vuốt, kéo, thu phóng. |
| Hình mờ khi phóng lớn | Thử **GPU Super Sharp → Thích ứng**. Nếu hình bắt đầu khựng, chuyển sang **Lite** hoặc **Gốc**. |

Ở 120 FPS, hai khung hình liên tiếp cách nhau 8,33 ms nếu hình ra đều. Độ trễ từ cú bấm đến hình ảnh còn phụ thuộc vào điện thoại, game, đường truyền và PC. [Xem cách đo trên máy của bạn](#do-tre).

![Trình chỉnh bộ phím BDuongStacks với cần WASD, hai nút chuột và ba điểm chạm cùng gán cho phím E trên màn hình mẫu](docs/images/keymap-fps.png)

<a name="bat-dau"></a>

## Bắt đầu

Nút cập nhật trong ứng dụng theo GitHub Latest. [Bản thử v1.0.0](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/tag/v1.0.0) vẫn giữ nguyên trên GitHub. Khi chuyển từ bản thử, dùng Setup hoặc ZIP. Xem [kế hoạch đối chứng Android](docs/DEVICE-TEST.md).

Trên [GitHub Releases](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/latest), mở **Assets** và chọn một trong hai gói Community. Cả hai đã có sẵn .NET Desktop và scrcpy.

| Gói Windows x64 | Cách dùng |
| --- | --- |
| **Setup** · `…-win-x64-Setup.exe` | Chạy bộ cài cho tài khoản Windows hiện tại. |
| **Portable** · `…-win-x64.zip` | Giải nén toàn bộ thư mục rồi mở `BDuongStacks.exe`. Giữ nguyên thư mục `engine`. |

Bộ cài hiện chưa có chữ ký Authenticode của Windows. Hãy tải từ trang phát hành chính thức của dự án.

### Kết nối bằng USB

1. Trên điện thoại, bật **Tùy chọn nhà phát triển → Gỡ lỗi USB**. Nếu chưa thấy mục này, xem [hướng dẫn kết nối USB](docs/USB.md).
2. Dùng cáp truyền dữ liệu, mở khóa điện thoại và xác nhận yêu cầu gỡ lỗi cho máy tính bạn tin cậy.
3. Trong **Kết nối**, chọn đúng điện thoại. Khi thấy **Sẵn sàng**, bấm **Bắt đầu chiếu** hoặc **Chơi FPS** để dùng bộ phím bắn súng.

Windows nhận điện thoại nhưng danh sách vẫn trống? Bấm **Chẩn đoán kết nối** để xem Windows và ADB đã nhận thiết bị ở bước nào.

### Kết nối bằng Wi-Fi

Dùng điện thoại **Android 11 trở lên** và PC trên cùng một mạng tin cậy.

1. Trên điện thoại, bật **Gỡ lỗi không dây** rồi chọn ghép nối bằng mã.
2. Trên PC, mở **Kết nối → Wi-Fi ADB → Tìm cổng**. Đối chiếu địa chỉ, nhập mã 6 chữ số và bấm **Ghép đôi**.
3. Nếu điện thoại chưa hiện, quay lại trang **Gỡ lỗi không dây** trên điện thoại. Nhập địa chỉ IP và **cổng kết nối** ở bước 02 trên PC rồi bấm **Kết nối Wi-Fi**. Cổng này có thể khác cổng ghép đôi ở bước 01.

<a name="bo-phim"></a>

## Bộ phím

**Xuất CFG từ v1.32.0.** Xem giá trị trước và sau khi đọc lại trong BDuongStacks. Chọn **Lưu thêm bản JSON đầy đủ bên cạnh CFG** để giữ thông số riêng. Khi trùng tên, bản JSON mới có hậu tố số. Dùng JSON nếu cần khôi phục chính xác bộ phím đã chỉnh.

### Chọn cách điều khiển

| Chế độ | Tác dụng | Khi nên chọn |
| --- | --- | --- |
| **Bộ phím BDuongStacks** | Chuyển phím thành điểm chạm, cần ảo và vùng lia. Hỗ trợ gán nhiều điểm, lớp phím, macro và gõ chữ riêng. | Game thiết kế cho màn hình cảm ứng. Các phím tắt bên dưới dùng chế độ này. |
| **scrcpy · điều khiển gốc** | Bấm, kéo và nhập liệu trực tiếp trong cửa sổ scrcpy. | Dùng ứng dụng Android thông thường, không cần bố trí nút game. |
| **UHID · bàn phím và chuột ngoài** | Android nhận thiết bị nhập như bàn phím và chuột ngoài. Nhấn `Alt` để bắt hoặc thả chuột. | Điện thoại hỗ trợ UHID và game có sẵn điều khiển chuột, phím vật lý. |

**Chơi FPS** và thao tác tạo bản FPS không tự bật Auto FPS theo game khi bạn đã tắt. Hoàn tác FPS giữ lựa chọn lưu lịch sử USB và Wi-Fi hiện tại. Cả hai cách chơi giữ cảm giác, nhịp của hai nút chuột đã ghép cùng lựa chọn lưu lịch sử. **Chơi FPS** tạo cấu hình tạm cho phiên hiện tại với bộ phím đa chạm, cửa sổ tích hợp và trần FPS tự động. Cấu hình gốc vẫn còn khi kết thúc phiên. Nếu đã chỉnh vị trí các nút trong lúc chiếu, bấm **Lưu** để giữ chúng.

### Gán phím và thử trong game

Mở **Bộ phím** để kéo cần di chuyển, vùng lia và nút bắn đến đúng vị trí trong game. Chọn **Phải bắn** hoặc **Trái bắn** để đổi vai trò hai nút chuột. Bạn có thể thử trước trên màn hình mẫu khi chưa kết nối điện thoại.

| Phím tắt mặc định khi chiếu | Thao tác |
| --- | --- |
| `F1` | Đổi giữa **dùng chuột** và **chơi bằng phím**. Xem hai chế độ bên dưới. |
| `F2` hoặc `Ctrl + Shift + A` | Mở trình chỉnh phím ngay trên hình chiếu. |
| `Ctrl + Shift + G` | Mở bài tập chạy, bắn, ngắm và lia. Tự chuyển sang chơi bằng phím. |
| `Ctrl + Shift + T` | Chuyển sang gõ chữ. Nhấn `Esc` để quay lại chế độ đang dùng trước đó. |
| `Ctrl + Shift + Q` | Chuyển bộ phím. |
| `Ctrl + Shift + L` | Đo từ lúc tạo chạm đến lúc điểm ảnh đổi màu. |
| `Ctrl + Shift + P` | Xem điểm chạm, đường lia, FPS và độ trễ trên PC. |
| `F3` hoặc `Ctrl + Shift + H` | Khi chơi bằng phím, ẩn hoặc hiện nhãn phím cùng thanh công cụ. Khi dùng chuột, chỉ ẩn hoặc hiện thanh công cụ. |
| `F11` | Bật hoặc tắt toàn màn hình. Công cụ tự ẩn sau 2,5 giây. Nhấn F1 để hiện chuột và đưa con trỏ lên mép trên để hiện lại nếu chưa ẩn thủ công. |

| Chế độ khi chiếu | Con trỏ | Nhãn phím | Bàn phím | Chuột |
| --- | --- | --- | --- | --- |
| **Dùng chuột** (mặc định) | Hiện, do điện thoại vẽ nếu là Android 15 trở lên | Ẩn | Bộ phím không gửi gì vào điện thoại, chỉ còn phím tắt của ứng dụng | Bấm và kéo chuột trái là một ngón ngay dưới con trỏ. Con lăn cuộn tại chỗ. Các nút khác không có tác dụng. |
| **Chơi bằng phím** (sau `F1`) | Ẩn | Hiện | Theo bộ phím | Rê chuột để lia. Giữ nút bắn, kể cả chuột trái, vẫn lia bình thường. |

- Phiên mới, mở trình chỉnh phím, chuyển sang cửa sổ khác, mất kết nối hoặc nhấn `Esc` khi đang chơi đều đưa về **Dùng chuột** và nhả hết ngón. Phím hướng đang giữ khi nhấn `F1` được nhận ngay, không cần nhấn lại.
- **Con trỏ trên điện thoại.** Với Android 15 trở lên, khi dùng chuột, chính điện thoại vẽ mũi tên, máy tính chỉ gửi vị trí và chiếu hình. Mũi tên nằm trong hình chiếu nên trễ theo hình. Bấm, kéo và cuộn vẫn là ngón chạm như trước. Nhấn `F1` thì mũi tên được gỡ trước khi bộ phím chạy. Máy cũ hơn hoặc không cho tạo con trỏ thì dùng mũi tên của Windows. Muốn tắt, dừng chiếu rồi bỏ chọn **Hình và tiếng → Tùy chọn khi bắt đầu → Con trỏ trên điện thoại**. Khi bật, ứng dụng và game trên điện thoại có thể thấy máy đang gắn chuột.
- Nếu nhấn `F1` mà không thấy nhãn, bộ phím đang tắt **Hiện phím**. Bật lại trong trang Bộ phím, hoặc nhấn `Ctrl + Shift + H` để hiện trong phiên đang chiếu.
- Với Free Fire, ngón giữ nút bắn bên phải tự đi theo chuột vì game chỉ xoay camera theo ngón đó. Game khác giữ nút bắn đứng yên và lia bằng ngón riêng. Đổi ở **Ngón lia khi giữ bắn** trong Bộ phím. [Chi tiết](docs/FPS.md).
- Bộ phím không có vùng lia vẫn giữ con trỏ khi chơi bằng phím để bấm vào màn hình.
- `Esc` khi đang dùng chuột vẫn thoát toàn màn hình hoặc gửi nút Quay lại của Android như các bản trước.

- **Một phím, nhiều điểm chạm.** Chọn một điểm đã gán, bấm **+ Điểm cùng phím** rồi đặt thêm điểm. Nhả phím để nhả cả nhóm.
- **Bộ phím riêng cho từng game.** Mở game, nhấn `F2`, chọn **Gắn với** rồi **Lưu**. Dùng **Xuất** để sao lưu JSON. Khi nhập BlueStacks CFG hoặc QtScrcpy JSON, kiểm tra lại các nút và độ nhạy vì chỉ một phần định dạng được hỗ trợ.
- **Chỉnh nhanh.** Rê lên nút để chỉnh bằng bánh răng hoặc xóa bằng ×. Shift + bấm chọn nhiều nút, dùng **Cùng X**, **Cùng Y** hoặc mũi tên để căn. Giữ Shift để dịch 10 bước. Xem [hướng dẫn chuyển bộ phím và thử bốn điểm](docs/FPS.md).
- **Dành 4 điểm FPS.** Luôn chừa chỗ cho cần di chuyển, bắn, ngắm và lia khi đã ghép hai nút chuột. Bật sẵn khi chọn FPS nhanh. Tắt trong FPS Competitive nếu cần giữ hơn sáu điểm phụ.
- **FPS nhanh từ CFG.** Trong **Bộ phím → Nhập**, chọn mục **Pan** rồi bấm **FPS nhanh** nếu có D-pad và hai điểm chuột riêng. Ứng dụng ưu tiên phải bắn, trái ngắm, camera Adaptive trong vùng cân bằng và WASD không chờ. Nếu đã chọn ngược hai nút, ứng dụng giữ lựa chọn đó. Số lượt nhấc ngón là mô phỏng bốn hướng. Thử lại theo HUD trong game trước khi lưu. Xem [cách chỉnh chuột và D-pad](docs/FPS.md).
- **Nhập CFG.** Chọn **Theo CFG** để dùng điểm lia gốc. Nếu CFG bật tăng tốc, ứng dụng thử đường cong riêng với tăng tốc tối đa 25%, có thể chỉnh lại. Tweaks và thời gian kích hoạt Pan chỉ để đối chiếu. Nếu điểm gốc sát mép, dùng **Vùng cân bằng** rồi thử lại. Khi có hai điểm chuột riêng, chọn mục Pan và bấm **Phải bắn, trái ngắm** để đổi nút ngay trong bản xem trước, giữ nguyên tọa độ. Chọn **Ghép phím trùng** để ghép các Tap khác tọa độ, hoặc chọn từng điểm và gán lớp. Giữ JSON làm bản sao đầy đủ. Script từ CFG không tự chạy.
- **So với BlueStacks.** Trong **FPS Competitive**, chọn **Tùy chỉnh → Đường cong riêng** rồi mở **Hiệu chỉnh chuột → Đối chiếu X/Y với BlueStacks**. Nhập quãng rê đến cùng một mốc ở ba tốc độ trên hai ứng dụng, tính vào bản B rồi thử lại. Phần mềm giữ X và Y độc lập và không tự điền số đo.
- **Độ nhạy X/Y.** Vào **FPS Competitive → Thử đường lia** để so hai nhịp 120 và 240 Hz ở cùng DPI. Đây là nhịp xử lý chuột. [Cách hiệu chỉnh chuột](docs/FPS.md).
- **D-pad 2.0.** Chọn D-pad để đặt hai phím giữ cho đi bộ và chạy nhanh. Giữ cả hai sẽ ưu tiên đi bộ. Bán kính tối đa bằng 30% chiều cao. Đặt thời gian chờ và kéo ban đầu về 0 ms để phản hồi ngay. Nếu chọn Theo CFG, thời gian đổi hướng và kéo ban đầu được ước lượng từ tốc độ. Chỉnh lại theo cảm giác thực tế trong game.
- **Ngắm, lia và bắn.** Chọn điểm lia trong Bộ phím để ghép **Phải bắn** hoặc **Trái bắn** và chọn thêm phím bật chơi. F1 luôn có hiệu lực. Khi chơi, giữ nút bắn và rê chuột để vừa bắn vừa lia. Có thể thay Ctrl bằng phím giữ tạm hiện con trỏ. Khi đã ghép hai nút, bật **Bấm để bật/tắt ngắm** để bấm lần hai mới nhả. Thêm **Nhìn tự do** tại nút con mắt của game rồi giữ phím đã gán và rê chuột.
- **Điều khiển chuột 6.0.** Trong **Ngắm & lia** chọn cách đặt lại camera. **Classic** ưu tiên gốc, **Competitive** ưu tiên khoảng trống cho cú vẩy, **Adaptive** thay đổi khoảng trống theo tốc độ. Thử lia 4 hướng để so số lần nhấc ngón mô phỏng. Các bộ cũ giữ thuật toán cũ tới khi bạn đổi. Chọn Thi đấu, Mượt hoặc Tùy chỉnh để mở các kiểu khác. Khi bạn lia ngang rồi kéo gần dọc, nhiều bước nhỏ cùng nhịp có thể tạo thành một góc. Ứng dụng giữ góc này ở các kiểu lia có sẵn kể cả Đường cong riêng khi chọn một trong ba cách đặt lại mới. Luồng chuột độc lập xử lý tối đa tám mẫu đã đến mỗi lần giữ khóa xử lý. Mẫu đầu được chuyển ngay. Giữ nguyên vai trò bắn, ngắm và DPI đã đặt.

Hãy kiểm tra quy định của từng game trước khi dùng công cụ gán phím hoặc macro.

<details>
<summary><strong>Bảy kiểu lia chuột trong FPS Competitive</strong></summary>

| Kiểu lia | Cảm giác và cách dùng |
| --- | --- |
| **Thi đấu** | Độ nhạy tuyến tính, Auto dùng nhịp lia 120 Hz. Dùng làm mốc khi tập vẩy tâm. |
| **Raw** | Tuyến tính, không thêm làm mượt. Auto theo nhịp video đặt trong khoảng 60–120 Hz. |
| **Mượt** | Làm mượt theo trục và chuyển dần hệ số nhạy khi ngắm hoặc bắn. Thử khi tâm bị giật lúc nhấn hai nút chuột. |
| **Thích ứng** | Rê chậm dùng từ 72% độ nhạy, lia nhanh tăng tới 100%. Hợp khi vừa chỉnh tâm nhỏ vừa cần quay nhanh. |
| **Precision** | Hạ đến 60% lúc rê chậm, tăng dần theo tốc độ. Dễ chỉnh mục tiêu nhỏ, có thể thấy nặng tay hơn. |
| **Fine theo DPI** | Bắt đầu ở 70%, đạt 100% sau khoảng 0,75 mm di chuột. Cần nhập đúng DPI. |
| **Đường cong riêng** | Dùng đường tăng tốc và mức làm mượt bạn đã đặt. Phù hợp khi cần giữ cảm giác quen tay. |

Nhịp lia 120 Hz tương ứng khoảng 8,33 ms mỗi nhịp, 240 Hz là 4,17 ms. Nhịp cao hơn làm PC xử lý thường xuyên hơn. Nếu hàng đợi tăng hoặc tâm khựng khi vừa chạy vừa bắn, so lại ở 120 Hz trước khi đổi độ nhạy.

</details>

<a name="do-tre"></a>

## Chơi game có trễ bao nhiêu?

**Hiện chưa có số đo từ lúc nhấn nút chuột đến khi hình ảnh phản hồi trên điện thoại thật cho các bản 1.x.** Để biết một cú bắn phản hồi nhanh đến đâu, cần tính cả lúc PC xử lý chuột, điện thoại nhận chạm và dựng game, mã hóa video, truyền ngược về PC, giải mã và hiển thị. Độ trễ tới máy chủ của game là một yếu tố riêng khi chơi trực tuyến.

| FPS thực tế nếu giữ đều | Thời gian mỗi khung | Ý nghĩa khi chơi |
| --- | ---: | --- |
| 60 FPS | 16,67 ms | Mốc dễ thử khi máy nóng hoặc khung hình bị bỏ nhiều. |
| 90 FPS | 11,11 ms | Mức trung gian nếu 120 FPS thiếu ổn định. |
| 120 FPS | 8,33 ms | Nhiều lần cập nhật hình hơn khi game, điện thoại và màn hình PC cùng đáp ứng. |

**Đệm 0 ms** nghĩa là trình phát không chủ động giữ thêm video để bù dao động. Bạn vẫn phải chờ các bước xử lý khác. Đệm 4 hoặc 8 ms có thể giúp hình đều hơn trên Wi-Fi nhưng cũng làm hình đến muộn hơn. FPS trên cửa sổ chiếu đếm khung do trình phát dựng. Cảnh tĩnh ít thay đổi có thể cho số FPS thấp dù kết nối vẫn tốt.

### Chọn nhịp chuột khi vừa chạy, bắn và ngắm

Từ v1.29.0, cú lia ngắn có tăng tốc dùng nhịp của cụm chuột. Nếu thích độ nhạy tuyến tính, chọn **FPS Competitive → Thi đấu**. Auto chỉ dùng dữ liệu nhịp thu từ v1.29.0 trở đi.

Từ v1.28.1, nếu Windows khóa nhật ký sau khi bản mới mở thành công, mở lại ứng dụng để thử dọn tiếp. Giữ nguyên thư mục phục hồi nếu có cảnh báo tệp đã đổi.

Từ v1.24.0, xuất CFG cho biết từng nút nào sẽ thiếu. Lưu JSON trước để nhập lại đầy đủ. Khi bản cập nhật khởi chạy từ v1.24.0 trở lên bị ngắt, đóng các phiên khác và mở lại ứng dụng trên cùng tài khoản Windows. Nếu không mở được, xem [hướng dẫn phục hồi](docs/RELEASE.md).

Từ v1.23.0, mở Theo dõi để so hai mức lọc trên cùng đường truyền. Mở phiên có GPU Super Sharp, tắt lọc bằng thanh chiếu, lấy A sau 60 mẫu rồi bật Lite và lấy B sau 60 mẫu mới. Giữ nguyên cửa sổ. p95 cần 30 lần ghi bốn điểm mỗi bên, p99 cần 100. Độ trễ tới ghi trên PC chưa bao gồm Android hay màn hình.

Từ v1.22.0, khi so USB và Wi-Fi, giữ cùng màn hình PC, game, tần số và mức lọc đủ 60 mẫu. Nếu ứng dụng cần xác nhận game, bấm lấy lượt để bắt đầu kiểm tra rồi bấm lại sau 60 mẫu. Chọn cùng cài đặt để so đường truyền. Dùng bài thử GPU riêng khi đổi mức lọc.

Từ v1.21.0, khi Windows đọc nhiều gói chuột sát nhau, chế độ Chính xác, Thích ứng và đường cong tùy chỉnh ước lượng lại nhịp. Giữ nguyên độ nhạy X/Y trước khi thử. Khi chậm gửi, ứng dụng giữ các điểm cần thiết để tránh nhảy xa lúc ngắm.

Bảng bốn điểm hiển thị riêng cấu hình đang chơi. CSV vẫn giữ tổng phiên. Các bảng so sánh dùng B trừ A. Nếu nhập nhiều video, ngăn các clip bằng dấu |. Trong cùng clip, mỗi khung bấm và mỗi khung phản hồi chỉ được sử dụng một lần.

**Theo dõi từ v1.28.0** hiển thị nhanh độ mượt hình, thời gian chuột đến ghi trên PC và trạng thái tải. Mở Chi tiết để xem p10, tải CPU/GPU và lý do chờ phục hồi. So sánh USB, Wi-Fi và GPU cần 60 mẫu liên tục trong 57–63 giây. Mốc nhận log trên PC khác thời điểm khung hình hiển thị trên điện thoại. Đổi tùy chọn kích thước nhưng vẫn dùng cùng hiệu ứng GPU sẽ không tạo thành hai mức lọc để so sánh.

Từ v1.20.0, để [so sánh phản hồi với BlueStacks](docs/DEVICE-TEST.md), mở **Theo dõi → Ước tính từ bấm đến hình bằng video quay chậm → Đối chiếu với BlueStacks**. Dùng camera ngoài quay chuột và màn hình PC, nhập từng cặp số khung của cả hai lượt. Cần cùng tốc độ quay, ít nhất 30 lần bấm mỗi bên và 100 lần cho p99. Chênh lệch dương ở dòng **B trừ A** nghĩa là BDuongStacks phản hồi sớm hơn ở phân vị đó trong hai lượt thử.

Khi xem độ trễ, tách **đợi ghi** và **ghi socket**. Hai số này mô tả công việc trên PC. Khứ hồi ADB, thời gian Android xử lý và thời gian xuất hình được đo theo cách khác.

Khi đường gửi chậm, ứng dụng có thể bỏ bớt điểm giữa trên đoạn lia thẳng đã trễ trước lúc bắn hoặc nhả. Điểm ngắm cuối và thứ tự nút vẫn được giữ.

Khi dùng luồng chuột độc lập với Thi đấu hoặc Raw, phần mềm có thể gửi ngay đợt lia đã đến hạn nếu bộ hẹn giờ còn chờ. Giữ nguyên độ nhạy để so hai chế độ ở cùng nhịp.

Giữ W+D, chuột phải bắn và chuột trái ngắm rồi lia X/Y. Đảo A/D vài lần trước khi nhả chuột. Từ v1.16.0, **Theo dõi** hiển thị thêm chênh lệch p10 video và p95/p99 từ chuột đến lúc ghi xong vào socket trên PC giữa hai phiên đủ mẫu. Dùng cùng cảnh và cùng thiết lập để so.

- **USB** · Lưu lịch sử cho phép xem lại các phiên. Muốn tự áp dụng mức video từ lịch sử, bật thêm **Auto FPS theo game** và dùng trần Auto. Để tự chọn nhịp chuột cần đặt nhịp Auto và có hai phiên cho mỗi mức, với đủ mẫu bốn điểm và video ổn định.
- **Wi-Fi** · Tùy chọn **thử nhịp lia 120 / 240 Hz** dùng mẫu trong phiên hiện tại. Giữ nhịp 120 Hz nếu chưa đủ dữ liệu. Nếu thử 240 Hz làm tăng trễ hoặc gây nghẽn, ứng dụng trở về 120 Hz khi nhấn F1 lần sau. Xem [điều kiện chi tiết](docs/FPS.md).
- **Độ trễ từ bấm đến hình** · Trong **Theo dõi**, mở công cụ tính từ video quay chậm. Nếu camera quay 240 FPS, nhập `40-52` cho một lần bấm ở khung 40 và thấy thay đổi đầu tiên ở khung 52. Chênh 12 khung tương ứng khoảng 50 ms. Đây là ví dụ tính toán. Xem [cách đo trên điện thoại](docs/DEVICE-TEST.md).

### Tự đo trên máy của bạn

Nếu vừa đổi tần số màn hình Android, hãy mở lại phiên. Auto bỏ qua gợi ý cũ khi Hz thay đổi. Trong **Theo dõi → So sánh USB và Wi-Fi**, lấy một lượt mỗi đường truyền trong vòng 20 phút. Giữ cùng tần số, cảnh chơi và thiết lập. Mỗi lượt dùng 60 mẫu gần nhất.

Nếu bật lịch sử, **Tối ưu chơi game** có thể ưu tiên Gốc khi cả hai phiên gần nhất cùng cấu hình từ 15 phút đều giảm FPS hoặc bỏ khung kèm tải GPU cao hay pin nóng. Chỉ so các phiên đủ mẫu chạy, bắn, ngắm và lia. Wi-Fi xét riêng từng mạng. Quyết định lưu vẫn do bạn bấm **Áp dụng**.

Khi dùng BDSharp, bài kiểm tra ba phút có thêm **1% thấp** tính từ trung bình 1% khoảng dựng PC dài nhất, cùng thời gian p99. Chỉ hiện khi có đủ khoảng hợp lệ. FPS trong game và thời gian từ lúc bấm chuột có thể khác.

Mở **Theo dõi** rồi chọn **Tự đo khi cắm một điện thoại USB** nếu muốn ứng dụng tự thử khi đang mở. Cần một máy Android thật đã cấp quyền USB. Nếu pin từ 43 °C, đợi máy nguội rồi bấm đo lại. Bấm **Dừng đo** bất cứ lúc nào. Đo chuyên sâu thử các trần 60, 90 và 120 FPS tùy máy và cấu hình.

Trước khi chiếu, chọn **Đo 15 giây** hoặc **Đo nhanh 15 giây** cho USB và **Đo Wi-Fi 15 giây** khi kết nối không dây. Lượt ngắn dùng cấu hình video của đường truyền đang chọn, tắt âm thanh, ghi hình, điều khiển và bộ lọc. Để so hai đường truyền, xem [quy trình đo cùng cảnh](docs/DEVICE-TEST.md). Số khứ hồi ADB đo đường truyền. Muốn biết độ trễ từ thao tác đến hình, cần đo riêng.

Từ v1.42.0, chỉ phiên có dữ liệu liên tục mới được dùng cho Auto. Phiên cũ thiếu bằng chứng thời gian hoặc báo cáo thưa, dồn dập vẫn xem được. Khi bạn chủ động đo ba phút, phần mềm kiểm tra ứng dụng đang mở trong thời gian đo. Đổi hoặc mất nhận diện ứng dụng sẽ đặt lại lượt đo. Dòng “Chỉ đo luồng video” cho biết chưa xác nhận được game. Khi bạn hủy hoặc đo xong, yêu cầu theo dõi riêng cho bài đo kết thúc.

**Trong lúc chiếu**, bấm **Kiểm tra hiệu năng** cạnh nút Dừng chiếu hoặc vào **Theo dõi**. Chơi cùng một cảnh chuyển động khoảng ba phút. Ứng dụng chỉ dùng các nguồn đã bật và giữ bài thử trong RAM.

Từ v1.40.0, muốn so nhiều phiên GPU, vào **Hình và tiếng**, bật lịch sử cho đúng kết nối rồi bật **Lưu riêng phiên GPU Super Sharp**. Tùy chọn GPU mặc định tắt. Mở **Theo dõi → Lịch sử chơi** để xem hoặc xóa các lượt của game trên kết nối hiện tại. Mỗi game giữ tối đa 24 đoạn BDSharp và 24 lượt scrcpy trên PC. Wi-Fi yêu cầu nhận diện đúng điện thoại và mạng. Tắt ghi hình khi thử.

- Giữ cùng cảnh chuyển động ít nhất 30 mẫu. Đổi giữa Gốc trong BDSharp, Lite và Super Sharp hoặc chỉnh màu sẽ tách đoạn. Lúc so chia đôi không ghi đoạn. Bản ghi GPU chỉ dùng đối chiếu, Auto không học từ các đoạn này.
- Mốc 15, 30 và 60 phút cần 120 báo cáo cuối liên tục trong 114–126 giây. Các bản cũ thiếu thời gian từng mốc vẫn xem được. Để so tác động bộ lọc khi giữ nguyên cảnh, dùng bài thử GPU riêng.
- Có thể nhấn F1 để chơi sau khi bắt đầu đo. Xem thời gian ở dòng lia riêng với thời lượng video. Khi kết nối hồi phục, nhấn F1 để hiện chuột lúc nghỉ, Auto có thể thử tăng từng mức. Xem lý do đang chờ ở **Theo dõi**.

- Từ v1.36.0, một lượt cần 180 báo cáo liên tiếp trong 171–189 giây. Mở lại video, đổi cấu hình hình ảnh hoặc gián đoạn sẽ bắt đầu đếm lại. Số lần mở lại tính cho cả phiên, kể cả trước khi bấm đo.
- Giữ W+D, chuột phải bắn và trái ngắm theo bộ phím đã ghép, rồi lia X/Y. Dòng **Lia bốn điểm → ghi PC** chỉ tính lệnh trong lượt, cần 30 mẫu cho p95 và 100 cho p99. Đổi bộ phím hoặc nhịp gửi có thể khiến kết quả này bị loại. Độ trễ đến khi game phản hồi cần đo riêng.
- **1% thấp** và **p99** cần đủ dữ liệu dựng hình từ trình phát. Nếu thiếu, vẫn xem được FPS hiển thị và tỷ lệ bỏ khung. Dòng **Gần nhất trong phiên** có thể gồm mẫu trước khi bấm đo.

1. Mở khu luyện tập, dùng cùng một cảnh có chuyển động. Nhấn `Ctrl + Shift + P` để xem điểm chạm, FPS và độ trễ trên PC. Chạy thử khi đang giữ cả hướng chạy, bắn và ngắm.
2. Để đo phản hồi hình ảnh, nhấn `F1` để hiện chuột, trỏ vào một nút tĩnh có đổi màu khi bấm, cách xa thanh trên. Nhấn `Ctrl + Shift + L`, đợi **Sẵn sàng** rồi bấm. Lặp lại từ bước nhấn phím tắt, cố gắng lấy ít nhất 30 mẫu.
3. So USB và Wi-Fi trên cùng điện thoại, cùng cảnh, codec, kích thước và bitrate. Khi dùng **Tối ưu chơi game**, thực hiện hai lượt trong vòng 20 phút. Ứng dụng chỉ hiện chênh lệch khi các điều kiện đo khớp. Xem đề xuất trước khi bấm **Áp dụng**.

| Chỉ số | Cách hiểu |
| --- | --- |
| **Tạo chạm → đổi màu** | Thời gian ước tính từ khi phần mềm tạo chạm đến khi phát hiện điểm ảnh đổi màu trên PC. Hoạt ảnh và khoảng lấy mẫu có thể làm sai lệch kết quả. Muốn đo từ nút vật lý, dùng camera tốc độ cao quay đồng thời chuột và màn hình. |
| **Chuột → ghi socket PC** | Thời gian xử lý, xếp hàng và ghi lệnh trên PC. Phần này kết thúc trước khi biết Android phản hồi thế nào. |
| **RTT ADB** | Thời gian gửi dữ liệu tới điện thoại và nhận lại. Dùng để phát hiện đường truyền dao động, tách riêng với ping tới máy chủ game. |
| **FPS p10** | Mốc FPS mà khoảng 10% số mẫu ở mức đó hoặc thấp hơn. Nếu trung bình cao nhưng p10 thấp, hãy kiểm tra các đoạn tụt khung. |
| **p95 / p99** | Với thời gian tính bằng ms, khoảng 95% hoặc 99% mẫu nằm dưới hoặc bằng mức này. p99 cao giúp nhận ra những cú khựng hiếm. |

Ở trần 120 FPS, **Tối ưu chơi game** đánh giá lượt thử ngắn còn dư địa khi cả hai màn hình đạt ít nhất 120 Hz, FPS trung bình từ 115, p10 từ 112, bỏ dưới 0,5% khung, p99 dựng tối đa 16,667 ms và không có ba khung liên tiếp dài hơn 12,5 ms. Nên chơi thêm 15–30 phút để kiểm tra lúc máy nóng. [Quy trình đo trên điện thoại](docs/DEVICE-TEST.md)

<a name="video"></a>

## Chọn cấu hình video và kết nối

Trong **Hình và tiếng**, chọn điện thoại ở **Kết nối** trước, sau đó chọn chế độ chơi. **Bắt đầu chiếu** dùng thiết lập vừa lưu. **Chơi FPS** vẫn tạo phiên tạm riêng.

| Chế độ chơi | USB ở trần 120 | Wi-Fi ở trần 120 | Đệm video |
| --- | --- | --- | --- |
| Thi đấu | 1600 px · 24 Mbps | 1280 px · 14 Mbps | 0 ms |
| Cân bằng | 1600 px · 30 Mbps | 1600 px · 20 Mbps | 4 ms |
| Chất lượng cao | 1920 px · 35 Mbps | 1920 px · 26 Mbps | 8 ms |

Các số trên là mục tiêu khi khởi chạy trên thiết bị đủ khả năng. Đệm chỉ là một phần của độ trễ. Khi chọn chế độ, ứng dụng chuyển FPS, cạnh dài và bitrate về Auto, bật ưu tiên FPS và cửa sổ tích hợp. **Thi đấu** giảm chuyển động giao diện. Cần bộ phím BDuongStacks và tắt ghi MKV. **Hoàn tác video** trả các trường này về trước lần chọn đầu trong chuỗi thử trên cùng hồ sơ. Mở **Tùy chỉnh nâng cao** để đặt tay. Trường đã sửa có thể chuyển nhãn sang **Tùy chỉnh** và kết thúc chuỗi hoàn tác.

**Wi-Fi khi Auto chọn trần thấp.** Bảng dưới ghi cạnh dài (px) và bitrate (Mbps) dự kiến. Các mức đặt tay được ưu tiên. Ở nhiệt độ pin từ 43 °C, Auto giới hạn tối đa 60 FPS. Các chế độ Wi-Fi dưới đây còn giới hạn tối đa 1280 px và 9 Mbps, giữ mức nhẹ hơn nếu đang phải giảm tải. Bật đo mạng có thể làm giảm thêm thông số lúc mở phiên.

| Trần Auto | Thi đấu | Cân bằng | Chất lượng cao |
| --- | --- | --- | --- |
| 90 FPS | 1280 / 12 | 1600 / 16 | 1920 / 22 |
| 60 FPS | 1280 / 9 | 1600 / 13 | 1920 / 18 |
| 45 FPS | 960 / 7 | 1280 / 9 | 1600 / 10 |
| 30 FPS | 960 / 5 | 1280 / 7 | 1600 / 9 |

Trong **Hình và tiếng**, kích thước tính theo **cạnh dài**. Ví dụ, 1600 px trên màn hình 20∶9 tương ứng khoảng 1600 × 720. Bitrate cao hơn có thể giữ thêm chi tiết khi lia nhanh nhưng cần nhiều băng thông hơn. Bắt đầu với **H.264**. Thử **H.265 / HEVC** khi cần giữ chi tiết ở bitrate thấp hơn và cả hai máy hỗ trợ. **AV1** là tùy chọn thử nghiệm. Dùng **Theo dõi → Thử video** để so codec, giải mã và đệm trên cùng cảnh.

### USB

Với game bắn súng, thử **USB Ultra Low Latency**. Ứng dụng dùng cửa sổ tích hợp, ưu tiên giải mã GPU và đệm 0 ms. Khi kích thước và bitrate để tự động, mục tiêu là **1600 px** với **16 / 20 / 24 Mbps** tương ứng **60 / 90 / 120 FPS**. Mức đặt tay vẫn được ưu tiên.

Khi chơi qua USB ở trần tự động 120 FPS, nếu PC tải cao và bỏ 2–5% khung lặp lại, ứng dụng có thể thử hạ một mức cạnh dài lúc nghỉ. Ví dụ từ 1600 xuống 1280 px. Bước này chỉ thử một lần trong phiên. Hình có thể kém chi tiết và ngắt ngắn khi mở lại video. Nếu không mở được, ứng dụng thử lại mức cũ.

Tùy chọn này cần kết nối cáp, **Tự thích ứng**, **Ưu tiên game FPS**, bộ phím BDuongStacks, tắt ghi MKV và không dùng cấu hình cố định từ bài đo. Khi tắt, phiên kế tiếp dùng lại thiết lập chung.

Với **USB Auto ưu tiên FPS**, nếu từng phải hạ cả độ phân giải và trần FPS, ứng dụng có thể phục hồi từng mức sau mỗi đợt ổn định ít nhất 90 mẫu trong khoảng 90 giây. Video mở lại lúc nghỉ. Nếu thử thất bại, ứng dụng trở về mức trước và ngừng thử tăng trong phiên.

### Wi-Fi

Khi đánh giá nghẽn cùng lúc với bỏ khung, từng khoảng cần ít nhất 30 mẫu ghi hoặc hàng đợi mới. Ứng dụng vẫn dùng cửa sổ 30 giây để xem đã đủ ổn định cho việc phục hồi hay chưa. Không cần bật tự đo để dùng bộ phím.

Để chọn cấu hình Wi-Fi riêng, dùng **Tự thích ứng**, ưu tiên game FPS, bộ phím BDuongStacks, tắt ghi MKV, để cạnh dài và bitrate tự động, chọn trần Auto hoặc 120. Bảng là mục tiêu ban đầu khi phiên đạt mức 90 hoặc 120 FPS, trước khi điều chỉnh theo mạng.

| Chế độ Wi-Fi | Cạnh dài | Mbps ở 90 / 120 FPS | Đệm | Nên dùng khi |
| --- | ---: | ---: | ---: | --- |
| Mặc định | Theo cấu hình chung | Theo cấu hình chung | Theo thiết lập | Muốn ứng dụng chọn theo máy và kết quả đo. |
| Thi đấu nhẹ | 960 px | 10 / 10 | 0 ms | Mạng yếu, chấp nhận khó nhìn chi tiết ở xa. |
| Thi đấu | 1280 px | 12 / 14 | 0 ms | Ưu tiên phản hồi khi giao tranh. |
| Thi đấu HD | 1600 px | 14 / 18 | 0 ms | Mạng ổn định, muốn rõ mục tiêu hơn. |
| Cân bằng | 1600 px | 16 / 20 | 4 ms | Hình hay khựng nhẹ khi mạng dao động. |
| Chất lượng | 1920 px | 22 / 26 | 8 ms | Ưu tiên chi tiết, chấp nhận thêm đệm. |

Ở 60 FPS, các mức Wi-Fi riêng không ép kích thước và bitrate trong bảng. Khi bật **Đo Wi-Fi và giảm tải khi rảnh tay**, ứng dụng có thể hạ bitrate nếu nhiều lượt cho thấy khứ hồi xấu kèm bỏ khung. Video chỉ mở lại lúc nghỉ. Nếu muốn kiểm soát hoàn toàn, tắt tùy chọn này.

Với Wi-Fi Auto và tùy chọn đo khi rảnh tay, khi mạng tốt trở lại, mỗi đợt ổn định mới có thể phục hồi một nấc theo thứ tự 30 → 45 → 60 → 90 → 120 FPS, tối đa bằng trần ban đầu. Mỗi bước cần nghỉ tay, đủ mẫu khung hình và hai lần đo mạng tốt. Ứng dụng có thể thử tăng chất lượng hình thêm tối đa hai lần sau đó.

Khi dùng chung hồ sơ, USB và Wi-Fi vẫn chia sẻ bộ phím và các mức bạn đặt tay. Trần FPS tự học từ USB chỉ áp dụng cho USB. Trong **Hình và tiếng**, chọn **Đặt lại trần USB** hoặc **Đặt lại mức Wi-Fi** để xóa riêng dữ liệu tương ứng.

Ở trần 120 FPS, nếu thường xuyên mất hai khung mỗi giây, phần mềm kiểm tra hai khoảng 10 mẫu, kết quả khứ hồi ADB và tải CPU/GPU trước khi thử giảm 1 Mbps. Bước này giữ nguyên kích thước và trần FPS. Việc mở lại luồng khi nghỉ có thể ngắt hình ngắn.

Ở **Thi đấu** và **Thi đấu HD** với trần tự động, nếu đã hạ về 1280 px / 12 Mbps mà mạng vẫn dao động và liên tục bỏ từ 5% khung, ứng dụng có thể thử **960 px / 10 Mbps** trước khi hạ trần 120 FPS. Cần bật đo Wi-Fi. Khi ổn định trở lại, ứng dụng có thể khôi phục kích thước trước rồi mới tăng bitrate. Chọn trần 120 thủ công sẽ bỏ qua bước đổi kích thước này.

**Phục hồi khi máy nguội.** Nếu Wi-Fi Auto mở ở 60 FPS do pin từ 43 °C, ứng dụng có thể thử 90 rồi 120 FPS tùy thiết bị. Cần bật đo Wi-Fi trực tiếp, có nhiệt độ pin mới dưới 40 °C, ít nhất 90 giây hình ổn định và xác nhận RTT tốt. Giữ cửa sổ chiếu có tiêu điểm, nhấn F1 để hiện chuột và nghỉ thao tác ít nhất 3 giây. Mỗi bước mở lại video. Giới hạn người dùng và cấu hình đã đo cho game vẫn có hiệu lực. Mức thử không ổn định có thể quay về mức trước.

**Lưu lịch sử Wi-Fi** là tùy chọn riêng, mặc định tắt. Trong **Hình và tiếng**, bật **Wi-Fi · lưu thống kê chơi riêng theo mạng và game**. Chơi ở cửa sổ tích hợp với bộ phím BDuongStacks, hình Gốc và tắt ghi MKV. Khi bật, ứng dụng đọc tên ứng dụng đang mở trên Android để chia phiên. Đổi mạng hoặc không nhận diện được máy và mạng thì bỏ qua lưu. Mỗi game trên mỗi mạng giữ tối đa 24 lượt trên PC, không lưu tên mạng, địa chỉ IP hay thao tác. Xem và xóa ở **Theo dõi → Đọc lại ứng dụng**. Tối ưu trải nghiệm chỉ đối chiếu các phiên Wi-Fi cùng cấu hình trong 7 ngày và đủ 100 mẫu bốn điểm. Lưu lịch sử không tự bật đo khứ hồi.

<details>
<summary><strong>So sánh 11 cấu hình video trong Hình và tiếng</strong></summary>

Ví dụ tính bằng bộ chọn cấu hình v0.96.0 với thông số giả định Android 13, RAM 8 GB, 3200 × 1440, pin 35 °C, USB, H.264 và **Ưu tiên game FPS**. Để FPS, cạnh dài và bitrate ở Auto. Tắt USB Ultra Low Latency, không áp dụng giới hạn màn hình PC, mức đã học hoặc gợi ý. Mỗi cột ghi **cạnh dài (px) / bitrate mục tiêu (Mbps)** theo mức FPS của thiết bị. Đây là cấu hình yêu cầu, chưa phải kết quả chơi.

| Cấu hình | 60 Hz | 90 Hz | 120 Hz | Mục đích |
| --- | ---: | ---: | ---: | --- |
| Tự thích ứng | 1920 / 18 | 1600 / 20 | 1600 / 30 | Điểm bắt đầu để tự cân theo máy. |
| Competitive | 1280 / 9 | 1280 / 12 | 1280 / 20 | Hạ kích thước, giữ đệm 0 ms. |
| Performance | 1600 / 16 | 1600 / 22 | 1600 / 28 | Thêm chi tiết so với 1280 px. |
| Balanced | 1920 / 20 | 1920 / 27 | 1920 / 35 | Chữ và giao diện rõ hơn trên màn hình lớn. |
| Quality | 2560 / 30 | 2560 / 45 | 2560 / 45 | Ưu tiên độ phân giải, Auto tối đa 90 FPS. |
| Light | 960 / 9 | 960 / 9 | 960 / 9 | Giảm tải máy yếu, Auto tối đa 60 FPS. |
| Esports | 1280 / 12 | 1280 / 15 | 1280 / 18 | Đệm 0 ms, giảm bitrate ở 120 FPS so với Competitive. |
| Ultra Low Latency | 960 / 8 | 960 / 10 | 960 / 12 | Đệm 0 ms, ưu tiên luồng nhẹ ở FPS cao. |
| FPS Performance | 1600 / 16 | 1600 / 20 | 1600 / 24 | Đệm 0 ms, cân bằng độ rõ và tải khi bắn súng. |
| FPS Balanced | 1600 / 16 | 1600 / 20 | 1600 / 20 | Auto tối đa 90 FPS để giảm tải kéo dài. |
| FPS Quality | 1920 / 20 | 1920 / 28 | 1920 / 35 | Ưu tiên chi tiết ở trần cao. |

**Theo dõi** tách Hz lúc đọc trên Android, Hz tối đa được báo cáo, trần video yêu cầu và FPS hiển thị trên PC. Di chuột lên chỉ số FPS trên thanh chiếu để xem nguồn. Auto ưu tiên chế độ màn hình hiện hành, đọc lại một lần lúc mở phiên kể cả khi chưa rõ Hz, với thời gian chờ tối đa 1,5 giây cho truy vấn. Tần số có thể thay đổi sau đó. Nếu thiếu mode, Auto dùng tối đa đã biết hoặc thử trần 120 khi không có thông tin. Tần số chưa rõ được ghi rõ. Khi game đã đổi mode màn hình, mở lại phiên để lấy mẫu mới.

Auto có thể hạ trần theo màn hình, RAM, nhiệt độ pin và kết quả đã học. Mức FPS thủ công ghi đè trần tự động. Khi pin từ 43 °C, ứng dụng cảnh báo dù đặt tay. Cảnh báo được kích hoạt lại sau khi nhiệt độ ghi nhận về 41 °C hoặc thấp hơn. Các mức trên 120 FPS là thử nghiệm. [Quy tắc chọn video](https://github.com/dangbinhduongwork-ai/BDuongStacks/blob/v0.96.0/Core/VideoPreset.cs) · [Cách ứng dụng tính cấu hình](https://github.com/dangbinhduongwork-ai/BDuongStacks/blob/v0.96.0/Core/Streaming.cs)

</details>

<details>
<summary><strong>Sáu lựa chọn trong Cấu hình theo bài đo</strong></summary>

Nhóm này dùng kết quả đo tương thích với điện thoại và cấu hình hiện tại. Bạn có thể lưu theo điện thoại hoặc game. Các mục bên dưới là gợi ý trước khi áp dụng giới hạn thiết bị và thông số đặt tay.

| Lựa chọn | Tác dụng |
| --- | --- |
| Tắt gợi ý | Giữ thiết lập video hiện tại. |
| Auto · theo bài đo | Dùng mức FPS, kích thước và bitrate của kết quả phù hợp. |
| Thi đấu | Ưu tiên khung hình, cạnh dài tới 1600 px từ 90 FPS hoặc 1280 px ở mức thấp hơn. |
| Cân bằng | Đề xuất tới 1600 px ở 120 FPS, 1920 px ở mức thấp hơn. |
| Hình ảnh đẹp | Hướng tới 2560 px, cần nhiều băng thông hơn. |
| Máy yếu | Giới hạn 60 FPS, tới 1280 px và 10 Mbps. Có thể đề xuất 960 px và 8 Mbps ở 45 FPS trở xuống. |

</details>

<a name="gpu"></a>

## Bật GPU thì thay đổi gì?

**Giải mã GPU nếu có** trong **Hình và tiếng** dùng phần cứng PC để giải mã luồng video từ điện thoại. Tùy chọn này có thể giảm tải CPU. Nếu gặp màn hình đen hoặc lỗi giải mã, thử hình **Gốc**, H.264, 1280 px, 60 FPS rồi so với giải mã bằng CPU.

**GPU Super Sharp** là bước xử lý hình ảnh sau giải mã. Bộ lọc làm rõ cạnh chữ, vật thể và chi tiết khi phóng cửa sổ. PC phải thực hiện thêm phép tính cho mỗi khung. Nếu GPU thiếu thời gian, hình có thể khựng hoặc bỏ khung. Tác dụng chính là cải thiện hình ảnh trên PC. FPS game trên điện thoại và ping tới máy chủ game vẫn phụ thuộc vào thiết bị và mạng.

Để chạy Super Sharp, PC cần Direct3D 11 hỗ trợ Compute Shader 5.0 và video NV12 SDR tương thích. Nếu phiên không hỗ trợ, hãy kiểm tra nhật ký trước khi đổi card đồ họa.

### Năm nút chọn nhanh

| Chế độ | Độ nét | Phóng nét | Khi nên dùng và điểm cần lưu ý |
| --- | ---: | --- | --- |
| **Gốc** | Tắt | Tắt | Bỏ qua bộ lọc, giữ mức chỉnh để bật lại. Vẫn có thể dùng GPU giải mã video. |
| **Lite** | 18% | Tắt | Lọc nhẹ ở cỡ nguồn, hạn chế nhiễu nén. Thử trước trên GPU yếu hoặc laptop dùng pin. |
| **Thi đấu** | 20% | Tắt | Làm nét ở cỡ nguồn, ưu tiên tốc độ. Hợp với game bắn súng khi hình đầu vào đã rõ. |
| **Thích ứng** | 24% | Tới 2× | Hạn chế viền sáng và nhiễu nén. Thử khi phóng lớn hình Wi-Fi, nhất là nguồn 720p. |
| **Ultra Sharp** | 55% | Tới 2× | Nhấn mạnh cạnh vật thể. Có thể làm nhiễu và viền chữ dễ thấy hơn. Thử khi GPU còn dư tải. |

Phóng nét chỉ hoạt động khi cửa sổ lớn hơn ảnh nguồn và tỉ lệ được hỗ trợ. **55% là cường độ làm nét**, không thể suy ra GPU dùng thêm 55% hay FPS giảm 55%. Bạn có thể chỉnh độ nét từ 1–100%, tương phản, bão hòa, ánh sáng, vùng tối, sắc ấm và gamma rồi **Lưu cho game**.

Trong **Độ nét và màu sắc** còn có bốn lựa chọn khác. **Tự nhiên** làm nét 15% và giữ màu gốc. **Rực rỡ** làm nét 40%, tăng bão hòa và tương phản. **Performance** làm nét 15% ở cỡ nguồn. **Balanced** làm nét 35% và cho phép phóng nét. Các tên này điều chỉnh hình trên PC, tách biệt với cấu hình truyền video trong **Hình và tiếng**.

### Chi phí GPU đo được

Thử trên **NVIDIA GeForce RTX 3060** với bộ lọc của v0.96.0, Direct3D 11, ảnh NV12 SDR tổng hợp **1280 × 720 → 1920 × 1080**. Mỗi chế độ chạy ba lượt, mỗi lượt 10 giây, 1.200 lần xử lý và 150 mẫu thời gian GPU. Chỉ đo thời gian chạy bộ lọc, không dùng điện thoại, codec video hoặc mạng.

| Chế độ | p95 lượt 1 (ms) | p95 lượt 2 (ms) | p95 lượt 3 (ms) | Tỷ lệ thời gian mỗi khung ở 120 FPS¹ |
| --- | ---: | ---: | ---: | ---: |
| Lite 18% | 0,054 | 0,066 | 0,066 | 0,8% |
| Thi đấu 20% | 0,066 | 0,077 | 0,076 | 0,9% |
| Thích ứng 24% | 0,307 | 0,288 | 0,308 | 3,7% |
| Ultra Sharp 55% | 0,307 | 0,307 | 0,307 | 3,7% |

¹ Lấy trung vị ba giá trị p95 chia cho 8,33 ms. Ví dụ, **0,307 ms chiếm khoảng 3,7% thời gian một khung**. Đây là chi phí của bộ lọc trên máy thử. Tỷ lệ FPS thực tế thay đổi bao nhiêu cần đo bằng cách bật và tắt bộ lọc trong cùng cảnh.

Trong bài thử này, **Thích ứng** và **Ultra Sharp** cùng phóng ảnh 1,5× nên chi phí gần nhau dù độ nét khác nhau. **Lite** và **Thi đấu** lọc ở cỡ nguồn. Trên máy khác, tải nền và tốc độ GPU có thể làm kết quả thay đổi. [Điều kiện thử và số đo 30 phút](docs/STATUS.md)

### Cách quyết định có nên bật

1. Trước khi chiếu, chọn **Bộ phím BDuongStacks**, tắt ghi MKV rồi bật **GPU Super Sharp**. Ứng dụng ưu tiên giải mã phần cứng và cửa sổ tích hợp. Nếu có hai GPU, dùng **GPU dựng hình → So hai GPU** trên cùng cảnh.
2. Chọn **Thử độ nét**. Giữ cùng kích thước cửa sổ và cùng cảnh chuyển động qua ba lượt **Gốc → Có lọc → Gốc**, mỗi lượt 15 giây. Nếu FPS trung bình gần nhau, so thêm p10, p99 dựng và số khung bỏ.
3. Khi chơi, dùng nút tia sáng để bật tắt bộ lọc ngay trong phiên. **So hai bên** dùng để nhìn khác biệt hình ảnh. Cả hai bên vẫn qua cùng lượt xử lý GPU nên hãy dùng bài đo ba lượt để so hiệu năng.
4. Nếu hình giật, tắt phóng nét, thử **Lite** rồi về **Gốc**. Khi bật **Ưu tiên FPS · Adaptive**, ứng dụng có thể tự giảm tải theo thứ tự này nếu bộ lọc quá nặng. Để trở về đường phát ban đầu, tắt Super Sharp và mở lại phiên chiếu.

### So FPS khi chơi với Super Sharp 3.0

Từ v1.31.0, mỗi lượt cần 120 mẫu trong 114–126 giây. Kết quả hiển thị thời lượng thực của cả hai lượt. Nếu nhận mẫu quá sát nhau, bị gián đoạn hoặc đổi cấu hình giữa lượt, ứng dụng báo lý do và đo lại.

Mở **Hạn chế viền** nếu hình nén lộ viền ở mảng sáng. Nút **Thử độ nét** đo được cả bộ màu tùy chỉnh. Nếu đổi màu hoặc mức nét, hãy đo lại để cập nhật chi phí GPU.

1. Bật Super Sharp trước khi chiếu. Vào trang **GPU Super Sharp** và chọn **So FPS khi chơi · 120 mẫu mỗi mức** dưới ảnh xem trước. Phép đo tắt mặc định.
2. Chạy lại cùng một tuyến đường trong khu tập. Khi đủ 120 mẫu, dùng **nút GPU trên thanh chiếu** để đổi giữa hình gốc và bật lọc. Chơi thêm 120 mẫu. Mỗi mẫu lấy từ một báo cáo FPS, thường khoảng một giây.
3. Xem FPS trung bình, p10 và tỷ lệ bỏ khung bên dưới nút đo. Ưu tiên hình Gốc hoặc Lite khi p10 giảm rõ hay tỷ lệ bỏ khung tăng. Giữ cùng cảnh, kích thước cửa sổ và chất lượng mạng để so công bằng. Kết quả chỉ ở RAM cho tới khi bỏ chọn hoặc đóng phiên.

Từ v1.35.0, khi bạn bật phép đo, ứng dụng kiểm tra game đang mở và Hz Android trong hai lượt. Cần cùng game, cùng màn hình và tần số, nhiệt độ pin dưới 43 °C và chênh không quá 3 °C trong cả hai lượt. Nếu thiếu dữ liệu hoặc điều kiện thay đổi, chỉ xem số liệu từng lượt. Không quy phần FPS chênh lệch cho bộ lọc trong trường hợp này.

**Thử độ nét** trước khi chơi vẫn có thể so ba lượt 15 giây. Với cấu hình chọn nhanh, xem phần trăm thời gian khung bộ lọc sử dụng và chênh lệch so với trung bình hai lượt Gốc. Khoảng khung p99 cao hơn nghĩa là các khung chậm cách nhau lâu hơn.

[Xem cách chọn GPU, bảo vệ FPS và lưu cấu hình theo game](docs/GPU.md)

### Đo ảnh hưởng của GPU Super Sharp

Từ v1.52.0, trong mục **Theo dõi**, bạn có thể xuất CSV riêng sau mỗi lượt chơi. Chơi cùng cảnh trên cùng điện thoại, giữ nguyên độ phân giải, codec, bitrate, cách kết nối và bộ phím. Chọn bộ lọc trước khi kết nối. Thử một lượt tắt GPU Super Sharp, một lượt Lite và một lượt bật đầy đủ. Mỗi lượt nên kéo dài ít nhất 10 phút. Lặp lại theo thứ tự ngược để kiểm tra ảnh hưởng của nhiệt.

Người dùng có mã nguồn và PowerShell 7 có thể chạy từ thư mục dự án.

```powershell
pwsh -File scripts/session-summary.ps1 -Path .\tat.csv
pwsh -File scripts/compare-sessions.ps1 -Baseline .\tat.csv -Candidate .\lite.csv
```

Kết quả lấy lượt sau trừ lượt đầu. FPS trung bình và p10 cao hơn thường tốt hơn. Tỷ lệ bỏ khung thấp hơn thường tốt hơn. Đây là số liệu chiếu trên PC. Muốn đánh giá độ trễ bấm đến hình cần đo riêng. Xem [điều kiện đối chiếu](docs/QUALITY.md). Ứng dụng không tự gửi CSV.

## Cập nhật

Từ v1.26.0, khi xuất CFG hãy xem cả thay đổi thiết lập và danh sách nút bị bỏ qua. Trường giữ tâm riêng chỉ được kiểm chứng khi nhập lại trong BDuongStacks. Lịch sử trước v1.26.0 vẫn đọc được nhưng Auto cần mẫu mới để học nhịp chuột.

Từ v1.24.1, nếu phục hồi báo xung đột, bạn có thể giữ riêng tài liệu đã sửa trong thư mục BDuongStacks-saved cạnh ứng dụng trước khi trở lại bản cũ. Xem [cách phục hồi](docs/RELEASE.md).

Khi đã dừng chiếu và đo, bấm biểu tượng tải xuống ở góc trên bên phải rồi chọn **Cập nhật và mở lại**. Ứng dụng chỉ tải các tệp thay đổi khi có bản vá phù hợp và đề xuất gói đầy đủ nếu cần. Trước khi cài, ứng dụng xác minh chữ ký của danh sách SHA-256 và đối chiếu từng tệp.

## Báo lỗi

[Tạo báo cáo trên GitHub Issues](https://github.com/dangbinhduongwork-ai/BDuongStacks/issues/new) kèm phiên bản BDuongStacks, mẫu điện thoại, phiên bản Android, kiểu kết nối và các bước gây lỗi. Hãy che mã ghép đôi, số sê-ri và thông tin cá nhân trong ảnh hoặc nhật ký.

Từ v1.53.0, nhật ký lỗi nằm tại `%LOCALAPPDATA%\BDuongStacks\logs\errors.log`. Tệp chỉ nằm trên máy bạn, không ghi phím, số sê-ri, địa chỉ hoặc nội dung thông báo lỗi. Ứng dụng không tự gửi tệp này. Bạn có thể đính kèm khi báo lỗi.

## Phát triển

Dùng **Windows x64**, **.NET 10 SDK** và **PowerShell 7**. Chạy các lệnh sau tại thư mục gốc của kho mã.

```powershell
pwsh -File scripts/setup.ps1
dotnet run --project App
```

Đóng ứng dụng rồi chạy `pwsh -File scripts/check.ps1` để kiểm thử. Sau khi sửa `Native/`, chạy lại `pwsh -File scripts/build-sharp.ps1` trước khi dựng ứng dụng.

- [Quy tắc dự án](AGENTS.md) · [Sổ tay tiếp quản](docs/HANDOFF.md) · [Kiến trúc](docs/ARCHITECTURE.md) · [Bản đồ mã nguồn](docs/ENGINEERING.md)
- [Kiểm thử](docs/QUALITY.md) · [Đóng gói và phát hành](docs/RELEASE.md) · [Ghi chú phát hành](https://github.com/dangbinhduongwork-ai/BDuongStacks/releases) · [Tài liệu các phiên bản cũ](docs/README-archive.md)
- [Thành phần và giấy phép bên thứ ba](THIRD-PARTY.md)
