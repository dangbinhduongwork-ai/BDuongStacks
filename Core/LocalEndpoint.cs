namespace BDuong;

public static class LocalEndpoint
{
    public static bool TryParse(string value, out string normalized)
    {
        normalized = "";
        var parts = value.Split(':');
        if (parts.Length != 2 || parts[1].Length is < 1 or > 5 || !parts[1].All(char.IsAsciiDigit) ||
            !ushort.TryParse(parts[1], out var port) || port == 0) return false;
        var numbers = parts[0].Split('.');
        if (numbers.Length != 4 || numbers.Any(n => n.Length is < 1 or > 3 || !n.All(char.IsAsciiDigit) || !byte.TryParse(n, out _))) return false;
        var a = numbers.Select(byte.Parse).ToArray();
        if (a[0] != 10 && !(a[0] == 192 && a[1] == 168) && !(a[0] == 172 && a[1] is >= 16 and <= 31)) return false;
        normalized = $"{string.Join(".", a)}:{port}";
        return true;
    }
}
