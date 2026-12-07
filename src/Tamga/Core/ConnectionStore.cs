using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Tamga.Core;

public record SavedConnection(string Server, bool WindowsAuth, string? User, string? Password);

public class ConnectionStore
{
    private record Row(string Server, bool WindowsAuth, string? User, string? ProtectedPassword);

    private readonly string _path;
    public ConnectionStore(string path) => _path = path;

    public static string DefaultPath
    {
        get
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var path = Path.Combine(appData, "Tamga", "baglantilar.json");
            // Program eskiden "SqlYedekleme" adındaydı: kayıtlı bağlantıları yeni konuma taşı.
            var legacy = Path.Combine(appData, "SqlYedekleme", "baglantilar.json");
            try
            {
                if (!File.Exists(path) && File.Exists(legacy))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    File.Copy(legacy, path);
                }
            }
            catch (IOException) { /* taşınamazsa yeni kayıtla devam */ }
            return path;
        }
    }

    public List<SavedConnection> Load()
    {
        try
        {
            if (!File.Exists(_path)) return new();
            var rows = JsonSerializer.Deserialize<List<Row>>(File.ReadAllText(_path)) ?? new();
            return rows.Select(r => new SavedConnection(r.Server, r.WindowsAuth, r.User, Unprotect(r.ProtectedPassword))).ToList();
        }
        catch (Exception e) when (e is JsonException or CryptographicException or IOException)
        {
            return new();
        }
    }

    public void Save(IEnumerable<SavedConnection> items)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var rows = items.Select(c => new Row(c.Server, c.WindowsAuth, c.User, Protect(c.Password)));
        File.WriteAllText(_path, JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string? Protect(string? s) => s == null ? null :
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser));

    private static string? Unprotect(string? s) => s == null ? null :
        Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser));
}
