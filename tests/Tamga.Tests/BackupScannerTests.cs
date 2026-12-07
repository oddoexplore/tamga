using Tamga.Core;
using Xunit;

namespace Tamga.Tests;

public sealed class BackupScannerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "sqlyedek_" + Guid.NewGuid().ToString("N"));
    public BackupScannerTests() => Directory.CreateDirectory(_root);
    public void Dispose() => Directory.Delete(_root, true);

    private string Make(string db, DateTime t, string? sub = null)
    {
        var dir = Path.Combine(_root, sub ?? db);
        Directory.CreateDirectory(dir);
        var p = Path.Combine(dir, BackupNaming.BuildFileName(db, t));
        File.WriteAllText(p, "x");
        return p;
    }

    [Fact]
    public void FindLatest_PicksNewestPerDb()
    {
        Make("A", new DateTime(2026, 1, 1, 10, 0, 0));
        var newA = Make("A", new DateTime(2026, 1, 2, 10, 0, 0));
        var newB = Make("B", new DateTime(2026, 1, 1, 9, 0, 0));
        var r = BackupScanner.FindLatestPerDatabase(_root).OrderBy(x => x.Database).ToList();
        Assert.Equal(2, r.Count);
        Assert.Equal(newA, r[0].Path);
        Assert.Equal(newB, r[1].Path);
    }

    [Fact]
    public void FindLatest_IgnoresForeignFiles()
    {
        Make("A", new DateTime(2026, 1, 1, 10, 0, 0));
        File.WriteAllText(Path.Combine(_root, "elle_alinmis.bak"), "x");
        File.WriteAllText(Path.Combine(_root, "notlar.txt"), "x");
        Assert.Single(BackupScanner.FindLatestPerDatabase(_root));
    }

    [Fact]
    public void FindOldFiles_ExcludesKeepPath_OtherDbUntouched()
    {
        var old = Make("A", new DateTime(2026, 1, 1, 10, 0, 0));
        var keep = Make("A", new DateTime(2026, 1, 2, 10, 0, 0));
        Make("B", new DateTime(2026, 1, 1, 10, 0, 0));
        var r = BackupScanner.FindOldFiles(_root, "A", keep);
        Assert.Equal(new[] { old }, r);
    }

    [Fact]
    public void FindOldFiles_MissingFolder_ReturnsEmpty() =>
        Assert.Empty(BackupScanner.FindOldFiles(Path.Combine(_root, "yok"), "A", "x"));
}
