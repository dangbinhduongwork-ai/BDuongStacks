namespace BDuong;

// Export is deliberately built only from categories and counts. Do not include original ADB lines or exception text.
public sealed record ConnectionReport(LinkIssue Issue, UsbEvidence Usb, int Count, int Online, int UsbCandidates,
    bool SelectedUsb, bool Emulator, bool Retried)
{
    public static ConnectionReport Create(LinkIssue issue, UsbEvidence usb, IReadOnlyList<Device> rows, Device? selected, bool retried) =>
        new(issue, usb, rows.Count, rows.Count(d => d.Online), rows.Count(d => d.UsbCandidate),
            selected?.UsbCandidate == true, selected?.Emulator == true, retried);

    public string Transport => Count == 0 ? "—" : Emulator ? "Giả lập" : SelectedUsb ? "USB" : "Wi-Fi";
    public string WindowsStatus => !Usb.Available ? "Chưa kiểm tra" : Usb.Adb ?
        Usb.Problem == 0 ? "Giao diện ADB" : $"ADB · lỗi {Usb.Problem}" : Usb.Media ? "Truyền tệp" : "Chưa thấy USB";
    public string AdbStatus => Issue switch
    {
        LinkIssue.ServerTimeout => "Quá thời gian",
        LinkIssue.EngineMissing => "Thiếu tệp",
        LinkIssue.ServerError => "Lỗi ADB",
        LinkIssue.Searching => "Đang tìm…",
        LinkIssue.Permission => "Chờ cấp quyền",
        LinkIssue.Offline => "Ngoại tuyến",
        LinkIssue.WrongMode => "Sai chế độ",
        _ => Count == 0 ? "Chưa thấy máy" : $"{Online}/{Count} trực tuyến"
    };
    public string AndroidStatus => Issue switch
    {
        LinkIssue.Ready => "Sẵn sàng",
        LinkIssue.Reading => "Đang đọc…",
        LinkIssue.ProbeFailed => "Đang thử lại",
        LinkIssue.Permission => "Mở khóa máy",
        _ => "Đang chờ"
    };
    public (string Title, string Next) Advice => Issue switch
    {
        LinkIssue.Searching => ("Đang tìm điện thoại", "Mở khóa điện thoại và cắm cáp USB truyền dữ liệu."),
        LinkIssue.NoUsb => ("Kết nối điện thoại Android", "Mở khóa điện thoại, bật Gỡ lỗi USB và cắm cáp dữ liệu trực tiếp vào máy tính."),
        LinkIssue.MediaOnly => ("Windows đã thấy thiết bị truyền tệp", "Chưa thấy ADB. Bật Gỡ lỗi USB, cắm lại cáp và xác nhận trên điện thoại."),
        LinkIssue.DriverMissing => ("Thiếu driver ADB · mã 28", "Cài driver USB chính hãng trong Windows rồi cắm lại điện thoại."),
        LinkIssue.DriverDisabled => ("Driver ADB bị tắt · mã 22", "Trong Trình quản lý thiết bị, tìm giao diện ADB của điện thoại và chọn Bật thiết bị."),
        LinkIssue.DriverFault => ($"Lỗi driver ADB · mã {Usb.Problem}", "Kiểm tra giao diện ADB trong Trình quản lý thiết bị và cập nhật driver từ hãng."),
        LinkIssue.UsbNoAdb => ("Có giao diện USB, ADB chưa thấy máy", "Mở khóa điện thoại, tắt rồi bật lại Gỡ lỗi USB và thử cổng dữ liệu khác nếu cần."),
        LinkIssue.UsbUnknown => ("Chưa đọc được USB trên Windows", "Kiểm tra cáp dữ liệu và mở Trình quản lý thiết bị. Ứng dụng vẫn tiếp tục tìm qua ADB."),
        LinkIssue.Permission => ("Chờ bạn cho phép gỡ lỗi", "Mở khóa điện thoại. Chọn Cho phép trên thông báo gỡ lỗi nếu đây là máy tính bạn tin cậy."),
        LinkIssue.Offline when SelectedUsb => ("Điện thoại đang ngoại tuyến", "Kiểm tra cáp và mở khóa điện thoại. Nếu vẫn ngoại tuyến, hãy rút cáp rồi cắm lại."),
        LinkIssue.Offline when Emulator => ("Giả lập đang ngoại tuyến", "Chưa thấy điện thoại sẵn sàng. Kiểm tra Gỡ lỗi USB và chọn điện thoại trong danh sách."),
        LinkIssue.Offline => ("Wi-Fi ADB đang ngoại tuyến", "Kiểm tra cùng mạng, địa chỉ và cổng gỡ lỗi trên điện thoại rồi kết nối Wi-Fi lại."),
        LinkIssue.WrongMode => ("Android chưa khởi động xong", "Khởi động vào Android bình thường, mở khóa rồi kết nối lại."),
        LinkIssue.Reading => ("Đã thấy thiết bị", "Đang đọc thông số Android…"),
        LinkIssue.ProbeFailed => ("ADB đã thấy máy, Android chưa trả lời", "Mở khóa và đợi Android khởi động xong. Ứng dụng sẽ tự đọc lại thông số."),
        LinkIssue.EngineMissing => ("Thiếu tệp kết nối", "Chạy lại Setup để sửa bản cài hoặc giải nén đầy đủ ZIP vào thư mục mới."),
        LinkIssue.ServerTimeout => ("ADB phản hồi chậm", "Ứng dụng sẽ thử lại. Nếu lỗi kéo dài, kiểm tra các phần mềm Android đang mở."),
        LinkIssue.ServerError => ("Chưa liên lạc được với ADB", "Ứng dụng sẽ thử lại. Nếu lỗi kéo dài, chạy lại Setup và kiểm tra quyền chạy ứng dụng."),
        _ => ("Sẵn sàng chiếu", "Chọn Bắt đầu chiếu để mở cửa sổ Android.")
    };
    public string Export(Version version) => string.Join(Environment.NewLine,
        $"BDuongStacks {version.ToString(3)} · Chẩn đoán kết nối", $"Kết quả · {Issue}",
        $"Windows USB · {WindowsStatus}", $"ADB · {AdbStatus}", $"Android · {AndroidStatus}",
        $"Thiết bị ADB · {Count} · Trực tuyến {Online} · Dạng USB {UsbCandidates}",
        $"Kết nối đã chọn · {Transport}", $"Đã thử lại · {(Retried ? "Có" : "Chưa")}", Advice.Next);
}
