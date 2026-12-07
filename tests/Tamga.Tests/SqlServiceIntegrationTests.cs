using Microsoft.Data.SqlClient;
using Tamga.Core;
using Xunit;

namespace Tamga.Tests;

/// <summary>SQLTEST_CONN ortam değişkeni yoksa atlanır. Yalnızca kendi oluşturduğu geçici veritabanına dokunur.</summary>
public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SQLTEST_CONN")))
            Skip = "SQLTEST_CONN tanımlı değil";
    }
}

public class SqlServiceIntegrationTests
{
    private static readonly string Cs = Environment.GetEnvironmentVariable("SQLTEST_CONN") ?? "";

    private static async Task Exec(string sql, string? db = null)
    {
        var b = new SqlConnectionStringBuilder(Cs);
        if (db != null) b.InitialCatalog = db;
        await using var c = new SqlConnection(b.ConnectionString);
        await c.OpenAsync();
        await using var cmd = new SqlCommand(sql, c);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task Drop(string db)
    {
        SqlConnection.ClearAllPools();
        await Exec($"IF DB_ID(N'{db}') IS NOT NULL BEGIN ALTER DATABASE {SqlService.Quote(db)} SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE {SqlService.Quote(db)}; END");
    }

    private static async Task<int> Count(string db)
    {
        var b = new SqlConnectionStringBuilder(Cs) { InitialCatalog = db };
        await using var c = new SqlConnection(b.ConnectionString);
        await c.OpenAsync();
        await using var cmd = new SqlCommand("SELECT COUNT(*) FROM t", c);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    [SqlFact]
    public async Task Backup_Then_Restore_BringsDataBack()
    {
        var db = "zz_SqlYedekTest_" + Guid.NewGuid().ToString("N")[..8];
        var svc = new SqlService(Cs);
        var dir = await svc.GetDefaultBackupDirAsync();
        Assert.False(string.IsNullOrEmpty(dir));
        var folder = Path.Combine(dir!, "SqlYedekTest", db);
        var file = Path.Combine(folder, BackupNaming.BuildFileName(db, DateTime.Now));
        var percents = new List<int>();

        try
        {
            await Exec($"CREATE DATABASE {SqlService.Quote(db)}");
            await Exec("CREATE TABLE t(id int); INSERT t VALUES (1),(2),(3);", db);
            Assert.Contains(db, await svc.ListDatabasesAsync());

            await svc.BackupAsync(db, file, await svc.SupportsCompressionAsync(), new Progress<int>(percents.Add), default);
            Assert.True(File.Exists(file));
            var found = BackupScanner.FindLatestPerDatabase(folder);
            Assert.Equal(db, Assert.Single(found).Database);

            await Exec("DELETE FROM t", db);
            Assert.Equal(0, await Count(db));

            await svc.RestoreAsync(db, file, null, default);
            Assert.Equal(3, await Count(db));

            // yeni adla geri yükleme
            var copy = db + "_kopya";
            await svc.RestoreAsync(copy, file, null, default);
            Assert.Equal(3, await Count(copy));
            await Drop(copy);
        }
        finally
        {
            await Drop(db);
            await Drop(db + "_kopya");
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
