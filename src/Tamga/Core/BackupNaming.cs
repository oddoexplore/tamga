using System.Globalization;
using System.Text.RegularExpressions;

namespace Tamga.Core;

public static class BackupNaming
{
    private static readonly Regex Pattern =
        new(@"^(?<db>.+)_(?<d>\d{4}-\d{2}-\d{2})_(?<t>\d{6})\.bak$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Sanitize(string db)
    {
        var bad = Path.GetInvalidFileNameChars();
        return new string(db.Select(c => bad.Contains(c) ? '_' : c).ToArray());
    }

    public static string BuildFileName(string db, DateTime t) =>
        $"{Sanitize(db)}_{t:yyyy-MM-dd}_{t:HHmmss}.bak";

    public static bool TryParse(string fileName, out string db, out DateTime t)
    {
        db = "";
        t = default;
        var m = Pattern.Match(fileName);
        if (!m.Success) return false;
        if (!DateTime.TryParseExact(m.Groups["d"].Value + m.Groups["t"].Value, "yyyy-MM-ddHHmmss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) return false;
        db = m.Groups["db"].Value;
        return true;
    }
}
