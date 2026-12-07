using System.Diagnostics;

namespace Tamga;

/// <summary>İşlem kartı: başlat/iptal düğmeleri, iki ilerleme çubuğu (güncel + genel), geçen süre ve günlük.</summary>
public sealed class RunCard : Card
{
    public const int PreferredHeight = 214;

    public RoundButton StartButton { get; }
    public RoundButton CancelButton { get; }
    private readonly Label _elapsed = new() { AutoSize = true, ForeColor = Theme.Muted, Font = Theme.Font(9.5f), Anchor = AnchorStyles.Right };
    private readonly Label _cur = new() { Dock = DockStyle.Top, Height = 22, ForeColor = Theme.Text, Font = Theme.Font(9.5f, FontStyle.Bold), Text = "Hazır" };
    private readonly Label _all = new() { Dock = DockStyle.Top, Height = 22, ForeColor = Theme.Muted, Font = Theme.Font(9f), Text = "Genel ilerleme" };
    private readonly DarkProgress _pbCur = new() { Dock = DockStyle.Top };
    private readonly DarkProgress _pbAll = new() { Dock = DockStyle.Top };
    private readonly LogBox _log = new() { Dock = DockStyle.Fill };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };
    private readonly Stopwatch _watch = new();

    public RunCard(string startText)
    {
        Padding = new Padding(16, 12, 16, 12);
        StartButton = new RoundButton { Text = startText, Kind = ButtonKind.Primary };
        CancelButton = new RoundButton { Text = "İptal", Enabled = false };

        var top = new TableLayoutPanel { Dock = DockStyle.Top, Height = 42, ColumnCount = 3, RowCount = 1 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.Controls.Add(StartButton, 0, 0);
        top.Controls.Add(CancelButton, 1, 0);
        top.Controls.Add(_elapsed, 2, 0);
        _elapsed.Anchor = AnchorStyles.Right;

        var logHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 2, 6), BackColor = Color.FromArgb(24, 25, 31) };
        _log.Bar.Dock = DockStyle.Right;
        logHost.Controls.Add(_log);
        logHost.Controls.Add(_log.Bar);

        // Dock sırası: Fill önce, Top olanlar alttan üste eklenir
        Controls.Add(logHost);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent });
        Controls.Add(_pbAll);
        Controls.Add(_all);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6, BackColor = Color.Transparent });
        Controls.Add(_pbCur);
        Controls.Add(_cur);
        Controls.Add(top);

        _timer.Tick += (_, _) => ShowElapsed();
        ShowElapsed();
    }

    public void Begin()
    {
        _log.Clear();
        _pbCur.Value = _pbAll.Value = 0;
        _watch.Restart();
        _timer.Start();
        StartButton.Enabled = false;
        CancelButton.Enabled = true;
    }

    public void End(string finalText)
    {
        _timer.Stop();
        _watch.Stop();
        ShowElapsed();
        StartButton.Enabled = true;
        CancelButton.Enabled = false;
        _cur.Text = finalText;
    }

    public void SetCurrent(string name, int index, int total)
    {
        _cur.Text = $"{name}   ({index + 1} / {total})";
        _pbCur.Value = 0;
    }

    public void SetPercent(int index, int total, int pct)
    {
        _pbCur.Value = pct;
        _pbAll.Value = (index * 100 + Math.Clamp(pct, 0, 100)) / Math.Max(1, total);
    }

    public void SetOverall(int done, int total) => _pbAll.Value = done * 100 / Math.Max(1, total);

    public void Log(string msg) => _log.AppendLine($"[{DateTime.Now:HH:mm:ss}] {msg}");

    private void ShowElapsed()
    {
        var t = _watch.Elapsed;
        _elapsed.Text = $"Geçen süre  {(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
