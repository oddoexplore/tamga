using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Tamga.Core;

public class SqlService
{
    private static readonly Regex Percent = new(@"(\d+) percent", RegexOptions.Compiled);
    private readonly string _cs;

    public SqlService(string connectionString) => _cs = connectionString;

    public static string BuildConnectionString(SavedConnection c)
    {
        var b = new SqlConnectionStringBuilder
        {
            DataSource = c.Server,
            InitialCatalog = "master",
            TrustServerCertificate = true,
            ConnectTimeout = 15,
            ApplicationName = "Tamga",
        };
        if (c.WindowsAuth) b.IntegratedSecurity = true;
        else { b.UserID = c.User ?? ""; b.Password = c.Password ?? ""; }
        return b.ConnectionString;
    }

    public static string Quote(string name) => "[" + name.Replace("]", "]]") + "]";

    private async Task<SqlConnection> OpenAsync(CancellationToken ct = default)
    {
        var c = new SqlConnection(_cs);
        await c.OpenAsync(ct);
        return c;
    }

    private static async Task<T> ScalarAsync<T>(SqlConnection c, string sql)
    {
        await using var cmd = new SqlCommand(sql, c);
        var o = await cmd.ExecuteScalarAsync();
        return o == null || o is DBNull ? default! : (T)Convert.ChangeType(o, typeof(T));
    }

    public async Task<List<string>> ListDatabasesAsync()
    {
        await using var c = await OpenAsync();
        await using var cmd = new SqlCommand("SELECT name FROM sys.databases WHERE database_id > 4 AND state = 0 ORDER BY name", c);
        await using var r = await cmd.ExecuteReaderAsync();
        var list = new List<string>();
        while (await r.ReadAsync()) list.Add(r.GetString(0));
        return list;
    }

    /// <summary>Sunucunun ayarlı varsayılan yedek klasörü (sunucu diskindeki yol). Okunamazsa null.</summary>
    public async Task<string?> GetDefaultBackupDirAsync()
    {
        try
        {
            await using var c = await OpenAsync();
            await using var cmd = new SqlCommand(
                "DECLARE @d nvarchar(4000); EXEC master.dbo.xp_instance_regread N'HKEY_LOCAL_MACHINE', N'Software\\Microsoft\\MSSQLServer\\MSSQLServer', N'BackupDirectory', @d OUTPUT; SELECT @d", c);
            return await cmd.ExecuteScalarAsync() as string;
        }
        catch (SqlException) { return null; }
    }

    public async Task<bool> SupportsCompressionAsync()
    {
        await using var c = await OpenAsync();
        var edition = await ScalarAsync<string>(c, "SELECT CAST(SERVERPROPERTY('Edition') AS nvarchar(200))");
        return !edition.StartsWith("Express", StringComparison.OrdinalIgnoreCase)
            && !edition.StartsWith("Web", StringComparison.OrdinalIgnoreCase);
    }

    public async Task BackupAsync(string db, string filePath, bool compress, IProgress<int>? progress, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct);
        var mono = new MonotonicProgress(progress);
        c.InfoMessage += (_, e) => Report(e, mono);
        await TryEnsureFolderAsync(c, Path.GetDirectoryName(filePath));
        var sql = $"BACKUP DATABASE {Quote(db)} TO DISK = @p WITH INIT, CHECKSUM, STATS = 5" + (compress ? ", COMPRESSION" : "");
        await using var cmd = new SqlCommand(sql, c) { CommandTimeout = 0 };
        cmd.Parameters.AddWithValue("@p", filePath);
        await RunWithProgressAsync(c, cmd, mono, ct);
    }

    /// <summary>
    /// STATS mesajları sunucuda tamponlanıp işlem bitince toplu geldiği için ilerleme,
    /// komut çalışırken ikinci bir bağlantıdan sys.dm_exec_requests.percent_complete ile okunur.
    /// </summary>
    private async Task RunWithProgressAsync(SqlConnection c, SqlCommand cmd, MonotonicProgress progress, CancellationToken ct)
    {
        var spid = await ScalarAsync<int>(c, "SELECT @@SPID");
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var poll = PollProgressAsync(spid, progress, stop.Token);
        try { await cmd.ExecuteNonQueryAsync(ct); }
        finally
        {
            stop.Cancel();
            await poll;
        }
        progress.Report(100);
    }

    private async Task PollProgressAsync(int spid, MonotonicProgress progress, CancellationToken stop)
    {
        try
        {
            await using var pc = await OpenAsync(stop);
            await using var q = new SqlCommand("SELECT percent_complete FROM sys.dm_exec_requests WHERE session_id = @s", pc);
            q.Parameters.AddWithValue("@s", spid);
            while (!stop.IsCancellationRequested)
            {
                var o = await q.ExecuteScalarAsync(stop);
                if (o is float f) progress.Report((int)f);
                await Task.Delay(300, stop);
            }
        }
        catch (OperationCanceledException) { }
        catch (SqlException) { /* VIEW SERVER STATE yetkisi yoksa InfoMessage ile devam edilir */ }
    }

    public async Task RestoreAsync(string targetDb, string filePath, IProgress<int>? progress, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct);
        var mono = new MonotonicProgress(progress);
        c.InfoMessage += (_, e) => Report(e, mono);

        var files = await FileListAsync(c, filePath, ct);
        var exists = await DatabaseExistsAsync(c, targetDb);
        var existing = exists ? await ExistingFilesAsync(c, targetDb) : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var dataDir = await ScalarAsync<string>(c, "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(4000))");
        var logDir = await ScalarAsync<string>(c, "SELECT CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(4000))");

        var moves = new List<string>();
        var cmd = new SqlCommand { Connection = c, CommandTimeout = 0 };
        for (var i = 0; i < files.Count; i++)
        {
            var f = files[i];
            var ext = f.Type == "L" ? ".ldf" : f.Type == "D" ? (i == 0 ? ".mdf" : ".ndf") : "";
            var target = existing.TryGetValue(f.Logical, out var cur)
                ? cur
                : Path.Combine(f.Type == "L" ? logDir : dataDir, $"{BackupNaming.Sanitize(targetDb)}_{f.Logical}{ext}");
            moves.Add($"MOVE @l{i} TO @t{i}");
            cmd.Parameters.AddWithValue($"@l{i}", f.Logical);
            cmd.Parameters.AddWithValue($"@t{i}", target);
        }
        cmd.Parameters.AddWithValue("@p", filePath);
        cmd.CommandText = $"RESTORE DATABASE {Quote(targetDb)} FROM DISK = @p WITH REPLACE, STATS = 5, {string.Join(", ", moves)}";

        try
        {
            if (exists)
                await ExecAsync(c, $"ALTER DATABASE {Quote(targetDb)} SET SINGLE_USER WITH ROLLBACK IMMEDIATE");
            await RunWithProgressAsync(c, cmd, mono, ct);
        }
        finally
        {
            try { await ExecAsync(c, $"ALTER DATABASE {Quote(targetDb)} SET MULTI_USER"); }
            catch (SqlException) { /* DB yoksa veya restoring durumundaysa yok say */ }
        }
    }

    public async Task<bool> DatabaseExistsAsync(string db)
    {
        await using var c = await OpenAsync();
        return await DatabaseExistsAsync(c, db);
    }

    private static async Task<bool> DatabaseExistsAsync(SqlConnection c, string db)
    {
        await using var cmd = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @d", c);
        cmd.Parameters.AddWithValue("@d", db);
        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }

    private record FileEntry(string Logical, string Type);

    private static async Task<List<FileEntry>> FileListAsync(SqlConnection c, string path, CancellationToken ct)
    {
        await using var cmd = new SqlCommand("RESTORE FILELISTONLY FROM DISK = @p", c) { CommandTimeout = 0 };
        cmd.Parameters.AddWithValue("@p", path);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        var list = new List<FileEntry>();
        while (await r.ReadAsync(ct))
            list.Add(new FileEntry(r.GetString(r.GetOrdinal("LogicalName")), r.GetString(r.GetOrdinal("Type"))));
        return list;
    }

    private static async Task<Dictionary<string, string>> ExistingFilesAsync(SqlConnection c, string db)
    {
        await using var cmd = new SqlCommand("SELECT name, physical_name FROM sys.master_files WHERE database_id = DB_ID(@d)", c);
        cmd.Parameters.AddWithValue("@d", db);
        await using var r = await cmd.ExecuteReaderAsync();
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (await r.ReadAsync()) d[r.GetString(0)] = r.GetString(1);
        return d;
    }

    private static async Task ExecAsync(SqlConnection c, string sql)
    {
        await using var cmd = new SqlCommand(sql, c) { CommandTimeout = 0 };
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task TryEnsureFolderAsync(SqlConnection c, string? dir)
    {
        if (string.IsNullOrEmpty(dir)) return;
        try
        {
            await using var cmd = new SqlCommand("EXEC master.sys.xp_create_subdir @d", c);
            cmd.Parameters.AddWithValue("@d", dir);
            await cmd.ExecuteNonQueryAsync();
        }
        catch (SqlException) { /* yetki yoksa BACKUP kendi hata mesajını verir */ }
    }

    /// <summary>Yüzdeyi yalnızca artarak (geri gitmeden) ve eşzamanlı kaynaklardan güvenle bildirir.</summary>
    private sealed class MonotonicProgress
    {
        private readonly IProgress<int>? _inner;
        private readonly object _lock = new();
        private int _last = -1;
        public MonotonicProgress(IProgress<int>? inner) => _inner = inner;
        public void Report(int pct)
        {
            if (_inner == null) return;
            lock (_lock)
            {
                pct = Math.Clamp(pct, 0, 100);
                if (pct <= _last) return;
                _last = pct;
                _inner.Report(pct);
            }
        }
    }

    private static void Report(SqlInfoMessageEventArgs e, MonotonicProgress progress)
    {
        if (progress == null) return;
        var m = Percent.Match(e.Message);
        if (m.Success) progress.Report(int.Parse(m.Groups[1].Value));
    }
}
