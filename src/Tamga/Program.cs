using System.Reflection;
using System.Runtime.InteropServices;

namespace Tamga;

static class Program
{
    private static bool _reporting;

    public static string LogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tamga", "hata.log");

    [STAThread]
    static void Main()
    {
        // Yakalanmamış hatalar Windows'un JIT penceresi yerine bizim pencerede ve günlükte görünsün
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Report(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Report(e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()));
        TaskScheduler.UnobservedTaskException += (_, e) => { Report(e.Exception); e.SetObserved(); };

        try
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    /// <summary>Hatayı günlüğe yazar ve kullanıcıya gösterir. Günlük yazılamazsa sessizce geçer.</summary>
    public static void Report(Exception ex)
    {
        if (_reporting) return;
        _reporting = true;
        string? logged = null;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            File.AppendAllText(LogPath,
                $"==== {DateTime.Now:yyyy-MM-dd HH:mm:ss} ====\r\n" +
                $"Tamga {ver} | {RuntimeInformation.OSDescription} | .NET {Environment.Version} | {RuntimeInformation.ProcessArchitecture}\r\n" +
                $"Exe: {Environment.ProcessPath}\r\n{ex}\r\n\r\n");
            logged = LogPath;
        }
        catch { /* günlük yazılamıyorsa (yetki, kilitli klasör) devam et */ }

        try
        {
            var msg = $"Beklenmeyen bir hata oluştu:\n\n{ex.GetType().Name}: {ex.Message}\n\n" +
                      (logged != null ? $"Ayrıntılar şu dosyaya yazıldı:\n{logged}" : "Hata günlüğü yazılamadı.");
            Dialogs.Error(null, msg, "Tamga hatası");
        }
        catch
        {
            MessageBox.Show($"{ex.GetType().Name}: {ex.Message}\n\n{(logged != null ? "Günlük: " + logged : "")}", "Tamga hatası");
        }
        finally { _reporting = false; }
    }
}
