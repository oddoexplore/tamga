using System.Data;
using Microsoft.Data.Sql;
using Microsoft.Win32;

namespace Tamga.Core;

public static class ServerDiscovery
{
    /// <summary>Bu bilgisayardaki örnekler (kayıt defteri) + ağdaki örnekler (SQL Browser, UDP 1434).</summary>
    public static Task<List<string>> FindAsync() => Task.Run(() =>
    {
        var found = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in LocalInstances()) found.Add(s);
        try
        {
            DataTable t = SqlDataSourceEnumerator.Instance.GetDataSources();
            foreach (DataRow r in t.Rows)
            {
                var name = r["ServerName"]?.ToString();
                var inst = r["InstanceName"] as string;
                if (string.IsNullOrWhiteSpace(name)) continue;
                found.Add(string.IsNullOrWhiteSpace(inst) ? name : $"{name}\\{inst}");
            }
        }
        catch (Exception) { /* SQL Browser kapalı olabilir; yerel liste yine de döner */ }
        return found.ToList();
    });

    private static IEnumerable<string> LocalInstances()
    {
        using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL");
        if (key == null) yield break;
        foreach (var inst in key.GetValueNames())
            yield return string.Equals(inst, "MSSQLSERVER", StringComparison.OrdinalIgnoreCase)
                ? Environment.MachineName
                : $"{Environment.MachineName}\\{inst}";
    }
}
