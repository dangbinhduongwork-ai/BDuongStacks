namespace BDuong;

public enum PhoneBrand { Generic, Samsung, Xiaomi, Pixel, Oppo, Vivo, Huawei, Motorola }
public enum LinkIssue
{
    Searching, NoUsb, MediaOnly, DriverMissing, DriverDisabled, DriverFault, UsbNoAdb, UsbUnknown,
    Permission, Offline, WrongMode, Reading, ProbeFailed, EngineMissing, ServerError, ServerTimeout, Ready
}

// Aggregate USB interface evidence. No serial, device path, friendly name or raw USB properties leave the scanner.
public sealed record UsbEvidence(bool Available = true, bool Media = false, bool Adb = false,
    int Problem = 0, PhoneBrand Brand = PhoneBrand.Generic, bool Ambiguous = false)
{
    public static readonly UsbEvidence Unknown = new(false);
    public UsbEvidence Include(string hardware, string compatible, string deviceClass, string service, int problem)
    {
        static bool Has(string value, string part) => value.Contains(part, StringComparison.OrdinalIgnoreCase);
        bool adb = Has(compatible, @"USB\Class_FF&SubClass_42&Prot_01") ||
            Has(compatible, @"USB\MS_COMP_ADB") || deviceClass.Equals("AndroidUsbDeviceClass", StringComparison.OrdinalIgnoreCase) ||
            service.Equals("WinUsbAdb", StringComparison.OrdinalIgnoreCase);
        bool media = Has(compatible, "MS_COMP_MTP") || service.Equals("WUDFWpdMtp", StringComparison.OrdinalIgnoreCase) ||
            deviceClass.Equals("WPD", StringComparison.OrdinalIgnoreCase);
        if ((!adb && !media) || !Has(hardware, @"USB\VID_") || Has(hardware, "VID_05AC")) return this;
        var maker = hardware.ToUpperInvariant() switch
        {
            var h when h.Contains("VID_04E8") => PhoneBrand.Samsung,
            var h when h.Contains("VID_2717") => PhoneBrand.Xiaomi,
            var h when h.Contains("VID_18D1") => PhoneBrand.Pixel,
            var h when h.Contains("VID_22D9") => PhoneBrand.Oppo,
            var h when h.Contains("VID_2D95") => PhoneBrand.Vivo,
            var h when h.Contains("VID_12D1") => PhoneBrand.Huawei,
            var h when h.Contains("VID_22B8") => PhoneBrand.Motorola,
            _ => PhoneBrand.Generic
        };
        bool mixed = Ambiguous || (Brand != PhoneBrand.Generic && maker != PhoneBrand.Generic && maker != Brand);
        return new(true, Media || media, Adb || adb,
            adb && problem > 0 && (Problem == 0 || problem == 28) ? problem : Problem,
            mixed ? PhoneBrand.Generic : maker == PhoneBrand.Generic ? Brand : maker, mixed);
    }
}

public static class ConnectionPolicy
{
    public static Device? Select(IReadOnlyList<Device> rows, string? userChoice, Device? current)
    {
        if (userChoice != null && rows.FirstOrDefault(d => d.Serial == userChoice) is { } picked) return picked;
        return rows.OrderBy(d => d switch
        {
            { UsbCandidate: true, Online: true } => 0,
            { UsbCandidate: true, State: "unauthorized" } => 1,
            { Online: true, Emulator: false } => 2,
            { UsbCandidate: true } => 3,
            { Online: true } => 4,
            _ => 5
        }).ThenByDescending(d => d.Serial == current?.Serial).FirstOrDefault();
    }

    public static LinkIssue Diagnose(Device? selected, UsbEvidence usb, bool ready)
    {
        if (selected != null) return selected.State switch
        {
            "unauthorized" => LinkIssue.Permission,
            "offline" => LinkIssue.Offline,
            "device" => ready ? LinkIssue.Ready : LinkIssue.Reading,
            _ => LinkIssue.WrongMode
        };
        return usb switch
        {
            { Available: false } => LinkIssue.UsbUnknown,
            { Adb: true, Problem: 28 } => LinkIssue.DriverMissing,
            { Adb: true, Problem: 22 } => LinkIssue.DriverDisabled,
            { Adb: true, Problem: > 0 } => LinkIssue.DriverFault,
            { Adb: true } => LinkIssue.UsbNoAdb,
            { Media: true } => LinkIssue.MediaOnly,
            _ => LinkIssue.NoUsb
        };
    }

    public static string BrandSteps(PhoneBrand brand) => brand switch
    {
        PhoneBrand.Samsung => "Cài đặt → Thông tin điện thoại → Thông tin phần mềm → chạm 7 lần vào Số hiệu bản tạo.",
        PhoneBrand.Xiaomi => "Cài đặt → Giới thiệu điện thoại → chạm 7 lần vào Phiên bản OS hoặc MIUI. Vào Cài đặt bổ sung → Tùy chọn nhà phát triển.",
        PhoneBrand.Pixel => "Cài đặt → Giới thiệu điện thoại → chạm 7 lần vào Số bản dựng. Mở Hệ thống → Tùy chọn nhà phát triển.",
        PhoneBrand.Oppo => "Giới thiệu thiết bị → Phiên bản → chạm 7 lần vào Số bản dựng. Tìm Tùy chọn nhà phát triển trong Cài đặt bổ sung.",
        PhoneBrand.Vivo => "Giới thiệu điện thoại → Thông tin phần mềm → chạm 7 lần vào Phiên bản phần mềm. Tìm Tùy chọn nhà phát triển trong Cài đặt.",
        PhoneBrand.Huawei => "Giới thiệu điện thoại → chạm 7 lần vào Số bản dựng. Vào Hệ thống và cập nhật → Tùy chọn nhà phát triển.",
        PhoneBrand.Motorola => "Giới thiệu điện thoại → chạm 7 lần vào Số bản dựng. Vào Hệ thống → Tùy chọn nhà phát triển.",
        _ => "Trong Cài đặt, tìm Số bản dựng và chạm 7 lần để mở Tùy chọn nhà phát triển. Tên mục có thể khác tùy dòng máy."
    };
}

// Reconnect only the single unambiguous USB target, never use the server-wide "reconnect offline".
public sealed class ConnectionRetry
{
    int failures;
    long retryAt, reconnectAt;
    string? offline;
    public void ResetProbe() { failures = 0; retryAt = 0; }
    public bool CanProbe(long ms) => ms >= retryAt;
    public int Failed(long ms)
    {
        int seconds = 4 << Math.Min(failures, 3);
        failures = Math.Min(failures + 1, 3);
        retryAt = ms + seconds * 1000;
        return seconds;
    }
    public bool Reconnect(IReadOnlyList<Device> rows, long ms, bool manual)
    {
        if (rows is not [{ State: "offline", UsbCandidate: true } target] ||
            !target.Serial.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-') || target.Serial.Length == 0)
        {
            offline = null;
            return false;
        }
        bool repeated = offline == target.Serial;
        offline = target.Serial;
        if ((!manual && !repeated) || ms < reconnectAt) return false;
        reconnectAt = ms + 60000;
        return true;
    }
}
