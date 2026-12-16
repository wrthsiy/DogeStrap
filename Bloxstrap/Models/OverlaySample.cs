namespace Bloxstrap.Models;

internal sealed record OverlaySample(TimeSpan Elapsed, long? Bytes, int? Cpu,
    DateTime Now, long Place)
{
    internal static OverlaySample Example => new(new(0, 42, 16), 851443712, 18, DateTime.Now, 192800);

    private static readonly Regex Tokens = new(@"\{([^{}]+)\}", RegexOptions.CultureInvariant);
    private static readonly Regex Condition = new(@"^if:(cpu|mib|seconds)([<>])(\d{1,9})\|([^|]*)\|([^|]*)$");

    internal string Format(string template)
    {
        string result = Tokens.Replace(template, m => Value(m.Groups[1].Value));
        return result.Length > 64 ? result[..63] + "…" : result;
    }

    private string Value(string name)
    {
        long? mib = Bytes / 1048576;
        switch (name)
        {
            case "time": return UI.Elements.Controls.SessionBadge.FormatTime(Elapsed);
            case "seconds": return ((int)Elapsed.TotalSeconds).ToString();
            case "clock": return Now.ToString("HH:mm:ss");
            case "date": return Now.ToString("d");
            case "cpu": return Cpu?.ToString() ?? "—";
            case "mib": return mib?.ToString() ?? "—";
            case "ram": return mib == null ? "—" : mib >= 1024 ? $"{mib / 1024d:0.0} GiB" : $"{mib} MiB";
            case "place": return Place > 0 ? Place.ToString() : "—";
        }
        var match = Condition.Match(name);
        if (!match.Success)
            return "—";
        long? value = match.Groups[1].Value switch
        {
            "cpu" => Cpu, "mib" => mib, _ => (long)Elapsed.TotalSeconds
        };
        if (value == null || !int.TryParse(match.Groups[3].Value, out var limit))
            return "—";
        bool test = match.Groups[2].Value == "<" ? value < limit : value > limit;
        return match.Groups[test ? 4 : 5].Value;
    }
}
