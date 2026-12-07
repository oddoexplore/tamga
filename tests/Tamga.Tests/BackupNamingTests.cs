using Tamga.Core;
using Xunit;

namespace Tamga.Tests;

public class BackupNamingTests
{
    [Fact]
    public void BuildFileName_Mikro_ReturnsExpected() =>
        Assert.Equal("Mikro_2026-12-02_153005.bak",
            BackupNaming.BuildFileName("Mikro", new DateTime(2026, 12, 2, 15, 30, 5)));

    [Fact]
    public void BuildFileName_InvalidChars_AreReplaced() =>
        Assert.Equal("a_b_2026-12-02_153005.bak",
            BackupNaming.BuildFileName("a/b", new DateTime(2026, 12, 2, 15, 30, 5)));

    [Fact]
    public void TryParse_NameWithUnderscoreAndSpace_ReturnsDbAndTime()
    {
        Assert.True(BackupNaming.TryParse("Mikro_V16 2025_2026-12-02_153005.bak", out var db, out var t));
        Assert.Equal("Mikro_V16 2025", db);
        Assert.Equal(new DateTime(2026, 12, 2, 15, 30, 5), t);
    }

    [Theory]
    [InlineData("random.bak")]
    [InlineData("Mikro_2026-13-45_999999.bak")]
    [InlineData("Mikro_2026-12-02_153005.txt")]
    public void TryParse_Garbage_ReturnsFalse(string name) =>
        Assert.False(BackupNaming.TryParse(name, out _, out _));
}
