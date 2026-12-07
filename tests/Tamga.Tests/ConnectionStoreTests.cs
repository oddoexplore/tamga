using Tamga.Core;
using Xunit;

namespace Tamga.Tests;

public sealed class ConnectionStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sqlyedek_cs_" + Guid.NewGuid().ToString("N"));
    private string FilePath => Path.Combine(_dir, "baglantilar.json");
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact]
    public void SaveLoad_RoundTrips()
    {
        var store = new ConnectionStore(FilePath);
        store.Save(new[]
        {
            new SavedConnection(@"PC\SQL1", true, null, null),
            new SavedConnection("10.0.0.5", false, "sa", "Gizli!123"),
        });
        var r = new ConnectionStore(FilePath).Load();
        Assert.Equal(2, r.Count);
        Assert.Equal("Gizli!123", r[1].Password);
        Assert.Equal("sa", r[1].User);
        Assert.True(r[0].WindowsAuth);
    }

    [Fact]
    public void SavedFile_DoesNotContainPlainPassword()
    {
        new ConnectionStore(FilePath).Save(new[] { new SavedConnection("s", false, "sa", "Gizli!123") });
        Assert.DoesNotContain("Gizli!123", File.ReadAllText(FilePath));
    }

    [Fact]
    public void Load_MissingFile_ReturnsEmpty() =>
        Assert.Empty(new ConnectionStore(FilePath).Load());

    [Fact]
    public void Load_CorruptFile_ReturnsEmpty()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, "{bozuk");
        Assert.Empty(new ConnectionStore(FilePath).Load());
    }
}
