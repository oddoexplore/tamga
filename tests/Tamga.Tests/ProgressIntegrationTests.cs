using Microsoft.Data.SqlClient;
using Tamga.Core;
using Xunit;

namespace Tamga.Tests;

public class ProgressIntegrationTests
{
    private static readonly string Cs = Environment.GetEnvironmentVariable("SQLTEST_CONN") ?? "";

    private static async Task Exec(string sql, string? db = null, int timeout = 120)
    {
        var b = new SqlConnectionStringBuilder(Cs);
        if (db != null) b.InitialCatalog = db;
        await using var c = new SqlConnection(b.ConnectionString);
        await c.OpenAsync();
        await using var cmd = new SqlCommand(sql, c) { CommandTimeout = timeout };
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Progress.Report, Progress&lt;T&gt; gibi bağlama göndermeden anında kaydeder; zamanlamayı da tutar.</summary>
    private sealed class Recorder : IProgress<int>
    {
        public readonly List<(int Pct, double Seconds)> Items = new();
        private readonly DateTime _t0 = DateTime.UtcNow;
        public void Report(int v) { lock (Items) Items.Add((v, (DateTime.UtcNow - _t0).TotalSeconds)); }
    }

    [SqlFact]
    public async Task Backup_And_Restore_ReportLiveProgress_NotOnlyAtTheEnd()
    {
        var db = "zz_SqlYedekTest_" + Guid.NewGuid().ToString("N")[..8];
        var svc = new SqlService(Cs);
        var dir = await svc.GetDefaultBackupDirAsync();
        var folder = Path.Combine(dir!, "SqlYedekTest", db);
        var file = Path.Combine(folder, BackupNaming.BuildFileName(db, DateTime.Now));
        try
        {
            await Exec($"CREATE DATABASE {SqlService.Quote(db)}");
            // ~400 MB veri: yedek birkaç saniye sürsün ki ara yüzdeler görülebilsin
            await Exec(@"CREATE TABLE t(id int IDENTITY, pad char(8000) NOT NULL DEFAULT REPLICATE('x', 8000));
                         INSERT t DEFAULT VALUES;
                         WHILE (SELECT COUNT(*) FROM t) < 50000 INSERT t(pad) SELECT TOP (50000 - (SELECT COUNT(*) FROM t)) pad FROM t;", db, 600);

            var b = new Recorder();
            await svc.BackupAsync(db, file, false, b, default);
            var mid = b.Items.Where(i => i.Pct is > 0 and < 100).Select(i => i.Pct).Distinct().ToList();
            Assert.True(mid.Count >= 3, $"Yedek sırasında ara yüzde az: [{string.Join(",", mid)}]");
            var firstMid = b.Items.First(i => i.Pct is > 0 and < 100).Seconds;
            var last = b.Items.Last().Seconds;
            Assert.True(firstMid < last - 0.3, $"İlk ara yüzde ({firstMid:0.0}s) bitişe ({last:0.0}s) çok yakın: canlı değil");

            var r = new Recorder();
            await svc.RestoreAsync(db, file, r, default);
            var rmid = r.Items.Where(i => i.Pct is > 0 and < 100).Select(i => i.Pct).Distinct().ToList();
            Assert.True(rmid.Count >= 3, $"Restore sırasında ara yüzde az: [{string.Join(",", rmid)}]");
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await Exec($"IF DB_ID(N'{db}') IS NOT NULL BEGIN ALTER DATABASE {SqlService.Quote(db)} SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE {SqlService.Quote(db)}; END");
            try { Directory.Delete(folder, true); } catch { }
        }
    }
}
