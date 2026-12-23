<h1 align="center">BDuongStacks</h1>

<p align="center">
  <strong>Chơi game Android trên Windows bằng bàn phím và chuột</strong><br>
  Chiếu màn hình qua USB hoặc Wi-Fi · Gán phím theo game · Tùy chỉnh độ nét bằng GPU
</p>

<p align="center">
  <a href="https://github.com/dangbinhduongwork-ai/BDuongStacks/releases/latest"><strong>Tải bản mới nhất cho Windows x64</strong></a>
  · <a href="#bat-dau">Bắt đầu</a>
  · <a href="#bo-phim">Bộ phím</a>
  · <a href="docs/USB.md">Lỗi kết nối</a>
  · <a href="docs/STATUS.md">Kết quả kiểm thử</a>
</p>

**BDuongStacks** dùng [scrcpy](https://github.com/Genymobile/scrcpy) để đưa màn hình điện thoại Android lên PC và chuyển thao tác bàn phím, chuột thành các điểm chạm. Game vẫn chạy trên điện thoại. Với **Chơi FPS**, bạn có thể vừa di chuyển bằng **WASD**, vừa giữ **chuột phải để bắn**, **chuột trái để ngắm** và di chuột để lia tâm.

![Trình chỉnh bộ phím BDuongStacks với cần WASD, hai nút chuột và ba điểm chạm cùng gán cho phím E trên màn hình mẫu](docs/images/keymap-fps.png)

<a name="bat-dau"></a>

## Bắt đầu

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

Mở **Bộ phím** để kéo cần di chuyển, vùng lia và nút bắn đến đúng vị trí trong game. Chọn **Phải bắn** hoặc **Trái bắn** để đổi vai trò hai nút chuột. Bạn có thể thử trước trên màn hình mẫu khi chưa kết nối điện thoại.

| Phím tắt mặc định khi chiếu | Thao tác |
| --- | --- |
| `F1` | Khóa chuột để lia góc nhìn. Nhấn lại để thả chuột. |
| `F2` hoặc `Ctrl + Shift + A` | Mở trình chỉnh phím ngay trên hình chiếu. |
| `Ctrl + Shift + G` | Mở bài tập chạy, bắn, ngắm và lia khi đã tắt khóa chuột. |
| `Ctrl + Shift + T` | Chuyển sang gõ chữ. Nhấn `Esc` để quay lại bộ phím. |
| `Ctrl + Shift + Q` | Chuyển bộ phím. |
| `Ctrl + Shift + P` | Xem điểm chạm, đường lia, FPS và độ trễ trên PC. |
| `F3` hoặc `Ctrl + Shift + H` | Ẩn hoặc hiện nhãn phím. |
| `F11` | Bật hoặc tắt toàn màn hình. |

- **Một phím, nhiều điểm chạm.** Chọn một điểm đã gán, bấm **+ Điểm cùng phím** rồi đặt thêm điểm. Nhả phím để nhả cả nhóm.
- **Bộ phím riêng cho từng game.** Mở game, nhấn `F2`, chọn **Gắn với** rồi **Lưu**. Dùng **Xuất** để sao lưu JSON. Khi nhập BlueStacks CFG hoặc QtScrcpy JSON, kiểm tra lại các nút và độ nhạy vì chỉ một phần định dạng được hỗ trợ.
- **Độ nhạy X/Y.** Vào **FPS Competitive → Thử đường lia** để so hai nhịp 120 và 240 Hz ở cùng DPI. Đây là nhịp xử lý chuột. [Cách hiệu chỉnh chuột](docs/FPS.md).

Hãy kiểm tra quy định của từng game trước khi dùng công cụ gán phím hoặc macro.

## Hình ảnh và hiệu năng

| Khi bạn muốn | Thiết lập nên thử |
| --- | --- |
| Bắt đầu với cấu hình tự động | Trong **Hình và tiếng**, giữ **Auto** và **H.264**. |
| Giảm tải Wi-Fi | Chọn **Thi đấu nhẹ** với cạnh dài 960 px, 10 Mbps và đệm video 0 ms. Các mục tiêu ở xa có thể khó nhìn hơn. |
| Làm rõ chi tiết | Bật **GPU Super Sharp**, thử mức 20% rồi so với **Gốc**. Nếu GPU yếu, thử **Lite** hoặc tắt lọc. [Hướng dẫn GPU](docs/GPU.md) |
| Chọn cấu hình theo game | Bấm **Tối ưu chơi game**, giữ cùng cảnh chuyển động trong các lượt đo và xem kết quả trước khi chọn **Áp dụng**. |

**120 FPS là mục tiêu khi thiết bị đáp ứng được.** FPS trên cửa sổ chiếu đếm số khung hình trình phát dựng được. Kết quả phụ thuộc vào game, điện thoại, đường truyền, GPU và màn hình PC. Cảnh đứng yên có thể cho FPS rất thấp. [Cách đo trên điện thoại thật](docs/DEVICE-TEST.md)

## Cập nhật

Khi đã dừng chiếu và đo, bấm biểu tượng tải xuống ở góc trên bên phải rồi chọn **Cập nhật và mở lại**. Ứng dụng chỉ tải các tệp thay đổi khi có bản vá phù hợp và đề xuất gói đầy đủ nếu cần. Trước khi cài, ứng dụng xác minh chữ ký của danh sách SHA-256 và đối chiếu từng tệp.

## Báo lỗi

[Tạo báo cáo trên GitHub Issues](https://github.com/dangbinhduongwork-ai/BDuongStacks/issues/new) kèm phiên bản BDuongStacks, mẫu điện thoại, phiên bản Android, kiểu kết nối và các bước gây lỗi. Hãy che mã ghép đôi, số sê-ri và thông tin cá nhân trong ảnh hoặc nhật ký.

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
