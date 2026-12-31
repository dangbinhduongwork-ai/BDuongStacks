namespace BDuong;

// Signals overlap. Do not add percentiles, infer game FPS, or label ADB echo as touch latency.
public sealed record LatencyAdvice(string Code, string Message)
{
    public static LatencyAdvice Evaluate(InputHealth? input, Latency? queue, Latency? response, Latency? gap,
        Latency? usb, double? age, StreamHealth? video, double temperature, bool probing, bool wifiPressure = false)
    {
        if (probing) return new("probe", "Đang đo nhịp cửa sổ. Chờ đo xong trước khi so sánh.");
        if (temperature >= 43) return new("heat", "Nhiệt độ pin cao. Để máy nguội rồi đo lại ở cùng cảnh.");
        if (input?.CurrentScope?.Samples is { } path && path.Length > (int)InputPath.ScopedWrite &&
            path[(int)InputPath.ScopedMotion] is { Count:>=100, P95:>4 } total &&
            path[(int)InputPath.ScopedWrite] is { } write && write.Count==total.Count &&
            path[(int)InputPath.ScopedQueue] is { } wait && wait.Count==total.Count &&
            path[(int)InputPath.ScopedDispatch] is { } dispatch && dispatch.Count==total.Count)
        {
            string label = $"Lia bốn điểm đến socket PC p95 {total.P95:0.##} ms. ";
            if (write.P95>2) return new("combat-write",label+"Ghi chậm. Kiểm tra kết nối trước khi tăng nhịp chuột.");
            if (wait.P95>1) return new("combat-queue",label+"Hàng đợi bị dồn. Thử nhịp lia thấp hơn.");
            if (dispatch.P95>4) return new("combat-input",label+"Xử lý đầu vào trên 4 ms. So 120 và 240 Hz ở cùng DPI.");
        }
        if (input?.Write is { Count: >= 100, P95: > 2 })
            return new("write", "Ghi socket p95 vượt 2 ms. Kiểm tra kết nối và thử lại khi PC rảnh.");
        if (queue is { Count: >= 100, P95: > 1 })
            return new("queue", "Chờ ghi p95 vượt 1 ms. Thử hạ một mức nhịp lia rồi so cùng cảnh.");
        if (input is { Rate: >= 60 and <= 240, Frames: >= 100, RawToWrite: { Count: >= 100 } raw })
        {
            double period = 1000d / input.Rate;
            if (input.ClippedSweeps > 0)
                return new("clip", "Có cú lia vượt giới hạn. Thử mở rộng vùng ngắm trước khi tăng độ nhạy.");
            if (input.LateFrames > .02 * input.Frames || raw.P95 > period + 1 || raw.P99 > 2 * period + 1)
                return input.Setup?.Worker == true
                    ? new("timer", "Nhịp lia độc lập đang trễ. So với nhịp thấp hơn ở cùng DPI.")
                    : new("dispatcher", "Lia chuột có nhịp trễ. Thử nhịp độc lập với UI và so p95, p99.");
        }
        if (wifiPressure && video is { Samples: >= 10, Loss: > 2, BusySamples: < 2 })
            return new("wifi", "Khứ hồi Wi-Fi cao kèm bỏ khung. Thử giảm bitrate trước, sau đó đối chiếu với USB trong cùng cảnh.");
        if (video is { Samples: >= 10, Loss: > 2, LongestBurst: >= 2 })
            return video.BusySamples >= 2
                ? new("pc", "Tải PC cao trùng lúc bỏ khung. So giải mã CPU/GPU ở cùng độ phân giải.")
                : new("loss", "Bỏ khung liên tiếp. Thử giảm cạnh dài trước khi hạ trần FPS.");
        if (age is >= 0 and <= 60 && PlayPolicy.Unsteady(usb))
            return new("echo", "Khứ hồi ADB dao động. Thử cổng USB trực tiếp và đo lại.");
        if (response is { Count: >= 30 } && gap is { P95: > 17 })
            return new("spacing", "Lấy mẫu màu thưa. Đóng tác vụ nặng và đo lại trên nút tĩnh.");
        if (input?.RawToWrite is not { Count: >= 100 })
            return new("motion", "Nhấn F1 và lia trong game để thu ít nhất 100 mẫu xử lý chuột.");
        if (response is not { Count: >= 30 })
            return new("response", "Nhấn F1 để hiện chuột, trỏ vào nút tĩnh và dùng Ctrl + Shift + L trước mỗi lần bấm.");
        return new("review", "Đủ mẫu chuột và đổi màu để đối chiếu hai lượt trong cùng điều kiện.");
    }
}
