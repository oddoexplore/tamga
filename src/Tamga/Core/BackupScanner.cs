namespace Tamga.Core;

public record BackupFile(string Database, string Path, DateTime Timestamp, long Size);

public static class BackupScanner
{
    private static IEnumerable<BackupFile> Scan(string root)
    {
        if (!Directory.Exists(root)) yield break;
        foreach (var path in Directory.EnumerateFiles(root, "*.bak", SearchOption.AllDirectories))
        {
            if (!BackupNaming.TryParse(System.IO.Path.GetFileName(path), out var db, out var t)) continue;
            yield return new BackupFile(db, path, t, new FileInfo(path).Length);
        }
    }

    public static IReadOnlyList<BackupFile> FindLatestPerDatabase(string root) =>
        Scan(root)
            .GroupBy(f => f.Database, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(f => f.Timestamp).First())
            .OrderBy(f => f.Database, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static IReadOnlyList<string> FindOldFiles(string root, string db, string keepPath)
    {
        var safe = BackupNaming.Sanitize(db);
        var keep = System.IO.Path.GetFullPath(keepPath);
        return Scan(root)
            .Where(f => string.Equals(f.Database, safe, StringComparison.OrdinalIgnoreCase))
            .Where(f => !string.Equals(System.IO.Path.GetFullPath(f.Path), keep, StringComparison.OrdinalIgnoreCase))
            .Select(f => f.Path)
            .ToList();
    }
}
