namespace BDuong;

// In-memory comparison only. Match is an opaque app key within one
// player, or a combined phone + app key across two sessions.
public readonly record struct PlayConditions(string? Match,int AndroidHz,int DisplayHz,nint Monitor,double Temp)
{
    public string? Problem(PlayConditions other)
    {
        if (string.IsNullOrEmpty(Match) || Match!=other.Match)
            return "Cần cùng điện thoại và game.";
        if (AndroidHz is <24 or >360 || AndroidHz!=other.AndroidHz)
            return "Cần hai lượt có cùng tần số Android đã xác nhận.";
        if (Monitor==0 || Monitor!=other.Monitor || DisplayHz<=0 || DisplayHz!=other.DisplayHz)
            return "Cần cùng màn hình và tần số Windows đã xác nhận.";
        return TemperatureProblem(Math.Min(Temp,other.Temp),Math.Max(Temp,other.Temp));
    }

    public static string? TemperatureProblem(double low,double high)
    {
        if (!double.IsFinite(low) || !double.IsFinite(high) || low<=0 || low>high)
            return "Thiếu nhiệt độ pin để đối chiếu.";
        return high>=43 || high-low>3 ? "Nhiệt độ pin cao hoặc chênh quá 3 °C. Hãy để máy nguội và đo lại." : null;
    }
}
