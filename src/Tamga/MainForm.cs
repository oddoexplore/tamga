using System.Reflection;
using Tamga.Core;

namespace Tamga;

public class MainForm : Form
{
    private readonly ConnectionStore _store = new(ConnectionStore.DefaultPath);
    private List<SavedConnection> _saved = new();
    private SqlService? _svc;
    private string _serverName = "";
    private CancellationTokenSource? _cts;
    private bool _busy;
    private List<string> _allDbs = new();

    // yan menü
    private readonly Panel _side = new() { Dock = DockStyle.Left, Width = 220, BackColor = Theme.Sidebar };
    private readonly NavButton[] _nav =
    {
        new() { Text = "Sunucu", Step = 1 }, new() { Text = "Yedekle", Step = 2 }, new() { Text = "Geri yükle", Step = 3 },
    };
    private readonly Label _connDot = new() { AutoSize = true, Text = "●", ForeColor = Theme.Disabled, Font = Theme.Font(11f) };
    private readonly Label _connText = new() { AutoSize = false, Size = new Size(160, 38), Text = "Bağlı değil", ForeColor = Theme.Muted, Font = Theme.Font(9.5f) };

    private readonly Panel _content = new() { Dock = DockStyle.Fill, Padding = new Padding(28, 22, 28, 22), BackColor = Theme.Back };
    private readonly Panel[] _pages = new Panel[3];

    // sunucu sayfası
    private readonly Card _cardServer = new();
    private readonly ComboBox _cmbServer = new() { Font = Theme.Font(10.5f), DropDownStyle = ComboBoxStyle.DropDown };
    private readonly RoundButton _btnScan = new() { Text = "Ağı tara" };
    private readonly RadioButton _rbWin = new() { Text = "Windows kimlik doğrulaması", AutoSize = true, Checked = true, Font = Theme.Font(10f) };
    private readonly RadioButton _rbSql = new() { Text = "SQL kullanıcısı", AutoSize = true, Font = Theme.Font(10f) };
    private readonly TextBox _txtUser = new() { Font = Theme.Font(10.5f), Enabled = false };
    private readonly TextBox _txtPass = new() { Font = Theme.Font(10.5f), UseSystemPasswordChar = true, Enabled = false };
    private readonly CheckBox _chkRemember = new() { Text = "Bu sunucuyu hatırla", AutoSize = true, Checked = true, Font = Theme.Font(10f) };
    private readonly RoundButton _btnForget = new() { Text = "Kayıtlıyı sil" };
    private readonly RoundButton _btnConnect = new() { Text = "Bağlan", Kind = ButtonKind.Primary };
    private readonly Label _lblStatus = new() { AutoSize = true, ForeColor = Theme.Muted, Font = Theme.Font(10f) };

    // yedekle sayfası
    private readonly Card _cardBFolder = new();
    private readonly Card _cardBList = new();
    private readonly TextBox _txtBackupFolder = new() { Font = Theme.Font(10.5f), Dock = DockStyle.Fill };
    private readonly CheckBox _chkCompress = new() { Text = "Sıkıştır", AutoSize = true, Checked = true, Font = Theme.Font(10f) };
    private readonly DarkCheckList _lstDbs = new() { Dock = DockStyle.Fill };
    private readonly TextBox _txtSearch = new() { Width = 190, Font = Theme.Font(10f), PlaceholderText = "Ara..." };
    private readonly Label _lblDbCount = new() { AutoSize = true, ForeColor = Theme.Muted, Font = Theme.Font(9.5f) };
    private readonly RunCard _runBackup = new("Yedeklemeyi başlat");

    // geri yükle sayfası
    private readonly Card _cardRFolder = new();
    private readonly Card _cardRList = new();
    private readonly TextBox _txtRestoreFolder = new() { Font = Theme.Font(10.5f), Dock = DockStyle.Fill };
    private readonly DarkListView _lvBackups = new() { Dock = DockStyle.Fill };
    private readonly TextBox _txtTarget = new() { Width = 260, Font = Theme.Font(10.5f), Enabled = false };
    private readonly Label _lblBackupCount = new() { AutoSize = true, ForeColor = Theme.Muted, Font = Theme.Font(9.5f) };
    private readonly RunCard _runRestore = new("Seçilenleri geri yükle");

    public MainForm()
    {
        Text = "Tamga";
        Font = Theme.Font(10f);
        ClientSize = new Size(1100, 820);
        MinimumSize = new Size(1000, 720);
        StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { /* simge yüklenemezse varsayılan kalır */ }

        BuildSidebar();
        _pages[0] = BuildServerPage();
        _pages[1] = BuildBackupPage();
        _pages[2] = BuildRestorePage();
        foreach (var p in _pages) { p.Dock = DockStyle.Fill; p.Visible = false; _content.Controls.Add(p); }
        Controls.Add(_content);
        Controls.Add(_side);

        WireEvents();
        Theme.Apply(this);
        HandleCreated += (_, _) => Theme.DarkTitleBar(this);
        ShowPage(0);
        Load += async (_, _) => { LoadSaved(); await ScanAsync(); };
    }

    // ---------------------------------------------------------------- yapı

    private void BuildSidebar()
    {
        var logo = new PictureBox { Location = new Point(22, 24), Size = new Size(40, 40), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("tamga-logo.png"))
            if (s != null) logo.Image = Image.FromStream(s);
        var brand = new Label { Text = "Tamga", Location = new Point(70, 20), AutoSize = true, Font = Theme.Semibold(17f), ForeColor = Theme.Text, BackColor = Color.Transparent };
        var sub = new Label { Text = "SQL yedekleme", Location = new Point(72, 50), AutoSize = true, Font = Theme.Font(9f), ForeColor = Theme.Muted, BackColor = Color.Transparent };
        _side.Controls.AddRange(new Control[] { logo, brand, sub });

        for (var i = 0; i < _nav.Length; i++)
        {
            var idx = i;
            _nav[i].Location = new Point(0, 100 + i * 50);
            _nav[i].Click += (_, _) => RequestPage(idx);
            _side.Controls.Add(_nav[i]);
        }

        var status = new Panel { Dock = DockStyle.Bottom, Height = 92, BackColor = Color.Transparent };
        var cap = new Label { Text = "BAĞLANTI", Location = new Point(24, 12), AutoSize = true, Font = Theme.Font(8f, FontStyle.Bold), ForeColor = Theme.Disabled, BackColor = Color.Transparent };
        _connDot.Location = new Point(20, 34);
        _connText.Location = new Point(40, 36);
        _connDot.BackColor = _connText.BackColor = Color.Transparent;
        status.Controls.AddRange(new Control[] { cap, _connDot, _connText });
        _side.Controls.Add(status);
    }

    private static Panel PageShell(string title, string subtitle)
    {
        var page = new Panel { BackColor = Color.Transparent };
        var head = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Color.Transparent };
        head.Controls.Add(new Label { Text = title, Location = new Point(0, 0), AutoSize = true, Font = Theme.Semibold(20f), ForeColor = Theme.Text, BackColor = Color.Transparent });
        head.Controls.Add(new Label { Text = subtitle, Location = new Point(2, 40), AutoSize = true, Font = Theme.Font(10f), ForeColor = Theme.Muted, BackColor = Color.Transparent });
        page.Controls.Add(head);
        return page;
    }

    private static Panel Gap(int h, DockStyle dock = DockStyle.Top) => new() { Dock = dock, Height = h, BackColor = Color.Transparent };

    private static Label Cap(string text) => new() { Text = text, AutoSize = true, Font = Theme.Font(9f, FontStyle.Bold), ForeColor = Theme.Muted, BackColor = Color.Transparent };

    private Panel BuildServerPage()
    {
        var page = PageShell("Sunucu", "Bağlanmak istediğiniz SQL Server'ı seçin. Bağlandıktan sonra veritabanları listelenir.");
        _cardServer.Location = new Point(0, 80);
        _cardServer.Size = new Size(720, 330);

        var c = _cardServer.Controls;
        c.Add(Cap("SUNUCU")); c[^1].Location = new Point(24, 20);
        _cmbServer.SetBounds(24, 44, 450, 34); c.Add(_cmbServer);
        _btnScan.Location = new Point(486, 42); c.Add(_btnScan);

        c.Add(Cap("KİMLİK DOĞRULAMA")); c[^1].Location = new Point(24, 96);
        _rbWin.Location = new Point(24, 120); _rbSql.Location = new Point(270, 120);
        c.Add(_rbWin); c.Add(_rbSql);

        c.Add(Cap("KULLANICI ADI")); c[^1].Location = new Point(24, 160);
        _txtUser.SetBounds(24, 184, 215, 30); c.Add(_txtUser);
        c.Add(Cap("ŞİFRE")); c[^1].Location = new Point(259, 160);
        _txtPass.SetBounds(259, 184, 215, 30); c.Add(_txtPass);

        _chkRemember.Location = new Point(24, 232); c.Add(_chkRemember);
        _btnForget.Location = new Point(270, 226); c.Add(_btnForget);

        _btnConnect.Location = new Point(24, 276); c.Add(_btnConnect);
        _lblStatus.Location = new Point(150, 286); c.Add(_lblStatus);
        page.Controls.Add(_cardServer);

        var note = new Label
        {
            AutoSize = false, Size = new Size(720, 50), Location = new Point(0, 424), ForeColor = Theme.Muted, BackColor = Color.Transparent,
            Text = "Bu bilgisayardaki ve ağdaki örnekler listelenir (ağ taraması için SQL Browser açık olmalı). " +
                   "Listede yoksa sunucu adını elle yazabilirsiniz, ör. 192.168.1.5 veya SUNUCU\\SQLEXPRESS.",
        };
        page.Controls.Add(note);
        return page;
    }

    private static TableLayoutPanel FolderRow(Control box, Control button, string title, Control? below)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Color.Transparent };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        t.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var cap = Cap(title);
        t.Controls.Add(cap, 0, 0); t.SetColumnSpan(cap, 2);
        box.Margin = new Padding(0, 4, 10, 0);
        button.Margin = new Padding(0, 0, 0, 0);
        t.Controls.Add(box, 0, 1);
        t.Controls.Add(button, 1, 1);
        if (below != null) { t.Controls.Add(below, 0, 2); t.SetColumnSpan(below, 2); }
        return t;
    }

    private Panel BuildBackupPage()
    {
        var page = PageShell("Yedekle", "Yedeklenecek veritabanlarını işaretleyin, klasörü seçin ve başlatın.");

        var browse = new RoundButton { Text = "Gözat..." };
        browse.Click += (_, _) => Browse(_txtBackupFolder);
        var below = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = new Padding(0, 6, 0, 0) };
        below.Controls.Add(_chkCompress);
        below.Controls.Add(new Label
        {
            Text = "Klasör SQL Server'ın bulunduğu bilgisayarın diskinde olmalı (uzak sunucuda \\\\sunucu\\paylasim gibi bir yol).",
            AutoSize = true, ForeColor = Theme.Muted, Margin = new Padding(18, 3, 0, 0), BackColor = Color.Transparent, Font = Theme.Font(9f),
        });
        _cardBFolder.Dock = DockStyle.Top; _cardBFolder.Height = 138;
        _cardBFolder.Controls.Add(FolderRow(_txtBackupFolder, browse, "YEDEK KLASÖRÜ", below));

        // veritabanı listesi
        var btnAll = new RoundButton { Text = "Tümünü seç" };
        var btnNone = new RoundButton { Text = "Temizle", Margin = new Padding(0) };
        btnAll.Click += (_, _) => { foreach (string d in _lstDbs.Items) _lstDbs.CheckedSet.Add(d); _lstDbs.Invalidate(); UpdateDbCount(); };
        btnNone.Click += (_, _) => { _lstDbs.CheckedSet.Clear(); _lstDbs.Invalidate(); UpdateDbCount(); };
        _txtSearch.TextChanged += (_, _) => RefillDbs();
        _lstDbs.CheckedChanged += (_, _) => UpdateDbCount();

        var head = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.Transparent };
        var title = new Label { Text = "Veritabanları", AutoSize = true, Location = new Point(0, 2), Font = Theme.Semibold(12f), ForeColor = Theme.Text, BackColor = Color.Transparent };
        _lblDbCount.Location = new Point(2, 26); _lblDbCount.BackColor = Color.Transparent;
        var tools = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        _txtSearch.Margin = new Padding(0, 6, 10, 0);
        tools.Controls.AddRange(new Control[] { _txtSearch, btnAll, btnNone });
        head.Controls.AddRange(new Control[] { tools, title, _lblDbCount });

        _cardBList.Dock = DockStyle.Fill;
        var listHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = Theme.Border };
        listHost.Controls.Add(_lstDbs);
        _cardBList.Controls.Add(listHost);
        _cardBList.Controls.Add(Gap(8));
        _cardBList.Controls.Add(head);

        _runBackup.Dock = DockStyle.Bottom; _runBackup.Height = 270;
        // Dock sırası: Fill önce; sonra alt, sonra üst (alttan üste)
        page.Controls.Add(_cardBList);
        page.Controls.Add(Gap(12, DockStyle.Bottom));
        page.Controls.Add(_runBackup);
        page.Controls.Add(Gap(12));
        page.Controls.Add(_cardBFolder);
        page.Controls.SetChildIndex(page.Controls[0], page.Controls.Count - 1); // başlık en üstte kalsın
        return page;
    }

    private Panel BuildRestorePage()
    {
        var page = PageShell("Geri yükle", "Klasördeki her veritabanının en yeni yedeği bulunur; geri yüklemek istediklerinizi işaretleyin.");

        var browse = new RoundButton { Text = "Gözat..." };
        browse.Click += (_, _) => { Browse(_txtRestoreFolder); ScanBackups(); };
        var find = new RoundButton { Text = "Yedekleri bul", Kind = ButtonKind.Primary };
        find.Click += (_, _) => ScanBackups();
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        browse.Margin = new Padding(0, 0, 8, 0);
        find.Margin = new Padding(0);
        buttons.Controls.AddRange(new Control[] { browse, find });
        _cardRFolder.Dock = DockStyle.Top; _cardRFolder.Height = 112;
        _cardRFolder.Controls.Add(FolderRow(_txtRestoreFolder, buttons, "YEDEK KLASÖRÜ", null));

        _lvBackups.Columns.Add("Veritabanı", 230);
        _lvBackups.Columns.Add("En yeni yedek", 170);
        _lvBackups.Columns.Add("Boyut", 90);
        _lvBackups.Columns.Add("Dosya", 400);
        _lvBackups.SizeChanged += (_, _) =>
        {
            var others = _lvBackups.Columns.Cast<ColumnHeader>().Take(3).Sum(c => c.Width);
            _lvBackups.Columns[3].Width = Math.Max(200, _lvBackups.ClientSize.Width - others);
        };
        _lvBackups.ItemChecked += (_, _) => UpdateTargetBox();

        var head = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.Transparent };
        head.Controls.Add(new Label { Text = "Bulunan yedekler", AutoSize = true, Location = new Point(0, 2), Font = Theme.Semibold(12f), ForeColor = Theme.Text, BackColor = Color.Transparent });
        _lblBackupCount.Location = new Point(2, 26); _lblBackupCount.BackColor = Color.Transparent; _lblBackupCount.Text = "Henüz klasör taranmadı";
        head.Controls.Add(_lblBackupCount);

        var foot = new Panel { Dock = DockStyle.Bottom, Height = 50, BackColor = Color.Transparent };
        foot.Controls.Add(new Label { Text = "Hedef veritabanı adı:", AutoSize = true, Location = new Point(0, 15), ForeColor = Theme.Muted, BackColor = Color.Transparent });
        _txtTarget.Location = new Point(150, 10);
        foot.Controls.Add(_txtTarget);
        foot.Controls.Add(new Label { Text = "Yalnızca tek yedek işaretliyken değiştirilebilir.", AutoSize = true, Location = new Point(424, 15), ForeColor = Theme.Muted, BackColor = Color.Transparent, Font = Theme.Font(9f) });

        _cardRList.Dock = DockStyle.Fill;
        var listHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = Theme.Border };
        listHost.Controls.Add(_lvBackups);
        _cardRList.Controls.Add(listHost);
        _cardRList.Controls.Add(foot);
        _cardRList.Controls.Add(Gap(8));
        _cardRList.Controls.Add(head);

        _runRestore.Dock = DockStyle.Bottom; _runRestore.Height = 270;
        page.Controls.Add(_cardRList);
        page.Controls.Add(Gap(12, DockStyle.Bottom));
        page.Controls.Add(_runRestore);
        page.Controls.Add(Gap(12));
        page.Controls.Add(_cardRFolder);
        page.Controls.SetChildIndex(page.Controls[0], page.Controls.Count - 1);
        return page;
    }

    private void WireEvents()
    {
        _btnScan.Click += async (_, _) => await ScanAsync();
        _rbSql.CheckedChanged += (_, _) => { _txtUser.Enabled = _txtPass.Enabled = _rbSql.Checked; };
        _cmbServer.SelectedIndexChanged += (_, _) => ApplySaved();
        _cmbServer.Leave += (_, _) => ApplySaved();
        _btnForget.Click += (_, _) => ForgetSaved();
        _btnConnect.Click += async (_, _) => await ConnectAsync();
        _runBackup.StartButton.Click += async (_, _) => await BackupAsync();
        _runBackup.CancelButton.Click += (_, _) => _cts?.Cancel();
        _runRestore.StartButton.Click += async (_, _) => await RestoreAsync();
        _runRestore.CancelButton.Click += (_, _) => _cts?.Cancel();
    }

    // ---------------------------------------------------------------- sayfa geçişi

    private void RequestPage(int i)
    {
        if (_busy) return;
        if (i != 0 && _svc == null)
        {
            Dialogs.Info(this, "Önce 1. adımda bir sunucuya bağlanın.", "Bağlantı gerekli");
            return;
        }
        ShowPage(i);
    }

    private void ShowPage(int i)
    {
        for (var k = 0; k < _pages.Length; k++)
        {
            _pages[k].Visible = k == i;
            _nav[k].Selected = k == i;
            _nav[k].Invalidate();
        }
    }

    private void SetConnection(string? server)
    {
        var on = server != null;
        _connDot.ForeColor = on ? Theme.Success : Theme.Disabled;
        _connText.ForeColor = on ? Theme.Text : Theme.Muted;
        _connText.Text = on ? server : "Bağlı değil";
    }

    // ---------------------------------------------------------------- sunucu sayfası

    private void LoadSaved()
    {
        _saved = _store.Load();
        foreach (var s in _saved) if (!_cmbServer.Items.Contains(s.Server)) _cmbServer.Items.Add(s.Server);
        if (_saved.Count > 0) { _cmbServer.Text = _saved[0].Server; ApplySaved(); }
    }

    private void ApplySaved()
    {
        var s = _saved.FirstOrDefault(x => string.Equals(x.Server, _cmbServer.Text.Trim(), StringComparison.OrdinalIgnoreCase));
        if (s == null) return;
        _rbWin.Checked = s.WindowsAuth;
        _rbSql.Checked = !s.WindowsAuth;
        _txtUser.Text = s.User ?? "";
        _txtPass.Text = s.Password ?? "";
    }

    private void ForgetSaved()
    {
        var name = _cmbServer.Text.Trim();
        if (_saved.RemoveAll(x => string.Equals(x.Server, name, StringComparison.OrdinalIgnoreCase)) == 0) return;
        _store.Save(_saved);
        _txtPass.Clear();
        SetStatus($"'{name}' kayıtlardan silindi.", Theme.Muted);
    }

    private void SetStatus(string text, Color color) { _lblStatus.Text = text; _lblStatus.ForeColor = color; }

    private async Task ScanAsync()
    {
        _btnScan.Enabled = false;
        SetStatus("Sunucular aranıyor...", Theme.Muted);
        try
        {
            var found = await ServerDiscovery.FindAsync();
            foreach (var f in found) if (!_cmbServer.Items.Contains(f)) _cmbServer.Items.Add(f);
            if (string.IsNullOrWhiteSpace(_cmbServer.Text) && _cmbServer.Items.Count > 0) _cmbServer.SelectedIndex = 0;
            SetStatus($"{found.Count} sunucu bulundu.", Theme.Muted);
        }
        finally { _btnScan.Enabled = true; }
    }

    private async Task ConnectAsync()
    {
        var server = _cmbServer.Text.Trim();
        if (server.Length == 0) { SetStatus("Sunucu adı girin.", Theme.Warning); return; }
        var conn = new SavedConnection(server, _rbWin.Checked, _rbWin.Checked ? null : _txtUser.Text.Trim(), _rbWin.Checked ? null : _txtPass.Text);
        var svc = new SqlService(SqlService.BuildConnectionString(conn));
        _btnConnect.Enabled = false;
        SetStatus("Bağlanılıyor...", Theme.Muted);
        try
        {
            var dbs = await svc.ListDatabasesAsync();
            _svc = svc;
            _serverName = server;
            _allDbs = dbs;
            _lstDbs.CheckedSet.Clear();
            _txtSearch.Clear();
            RefillDbs();
            _lvBackups.Items.Clear();
            _lblBackupCount.Text = "Henüz klasör taranmadı";

            var canCompress = await svc.SupportsCompressionAsync();
            _chkCompress.Enabled = canCompress;
            _chkCompress.Checked = canCompress;
            _chkCompress.Text = canCompress ? "Sıkıştır" : "Sıkıştır (bu SQL sürümü desteklemiyor)";
            var dir = await svc.GetDefaultBackupDirAsync();
            if (string.IsNullOrWhiteSpace(_txtBackupFolder.Text) && dir != null) _txtBackupFolder.Text = dir;
            if (string.IsNullOrWhiteSpace(_txtRestoreFolder.Text) && dir != null) _txtRestoreFolder.Text = dir;

            SetStatus($"Bağlandı ({dbs.Count} veritabanı)", Theme.Success);
            SetConnection(server);
            if (_chkRemember.Checked)
            {
                _saved.RemoveAll(x => string.Equals(x.Server, server, StringComparison.OrdinalIgnoreCase));
                _saved.Insert(0, conn);
                _store.Save(_saved);
            }
            ShowPage(1);
        }
        catch (Exception ex)
        {
            _svc = null;
            SetConnection(null);
            SetStatus("Bağlanamadı.", Theme.Danger);
            Dialogs.Error(this, "Sunucuya bağlanılamadı:\n\n" + ex.Message, "Bağlantı hatası");
        }
        finally { _btnConnect.Enabled = true; }
    }

    // ---------------------------------------------------------------- ortak yardımcılar

    private void Browse(TextBox target)
    {
        var p = Dialogs.PickFolder(this, target.Text);
        if (p != null) target.Text = p;
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        foreach (var c in new Control[] { _cardServer, _cardBFolder, _cardBList, _cardRFolder, _cardRList }) c.Enabled = !busy;
    }

    private static string Size(long b) => b >= 1L << 30 ? $"{b / (double)(1L << 30):0.0} GB"
        : b >= 1L << 20 ? $"{b / (double)(1L << 20):0.0} MB" : $"{b / 1024.0:0} KB";

    private void RefillDbs()
    {
        var q = _txtSearch.Text.Trim();
        _lstDbs.BeginUpdate();
        _lstDbs.Items.Clear();
        foreach (var d in _allDbs)
            if (q.Length == 0 || d.Contains(q, StringComparison.OrdinalIgnoreCase)) _lstDbs.Items.Add(d);
        _lstDbs.EndUpdate();
        UpdateDbCount();
    }

    private void UpdateDbCount() =>
        _lblDbCount.Text = $"{_lstDbs.CheckedSet.Count} seçili  ·  {_allDbs.Count} veritabanı" + (_lstDbs.Items.Count != _allDbs.Count ? $"  ·  {_lstDbs.Items.Count} gösteriliyor" : "");

    // ---------------------------------------------------------------- yedekleme

    private async Task BackupAsync()
    {
        if (_svc == null) return;
        var dbs = _allDbs.Where(_lstDbs.CheckedSet.Contains).ToList();
        var folder = _txtBackupFolder.Text.Trim();
        if (dbs.Count == 0) { Dialogs.Info(this, "En az bir veritabanı işaretleyin.", "Seçim yok"); return; }
        if (folder.Length == 0) { Dialogs.Info(this, "Yedek klasörünü girin veya seçin.", "Klasör yok"); return; }

        var now = DateTime.Now;
        var plan = dbs.Select(d => (Db: d, Path: Path.Combine(folder, BackupNaming.Sanitize(d), BackupNaming.BuildFileName(d, now)))).ToList();

        // Daha önce yedeklenmiş mi? (klasör bu bilgisayardan görünüyorsa)
        var oldCount = 0; long oldBytes = 0;
        foreach (var p in plan)
            foreach (var f in BackupScanner.FindOldFiles(folder, p.Db, p.Path)) { oldCount++; oldBytes += new FileInfo(f).Length; }
        var deleteOld = false;
        if (oldCount > 0)
        {
            var r = Dialogs.YesNoCancel(this, "Eski yedekler bulundu",
                $"Seçili veritabanları için bu klasörde daha önce alınmış {oldCount} yedek var ({Size(oldBytes)}).\n\n" +
                "Yeni yedek başarıyla alındıktan sonra bu eski yedekler silinsin mi?",
                "Eskileri sil", "Eskileri koru", "Vazgeç");
            if (r == DialogResult.Cancel) return;
            deleteOld = r == DialogResult.Yes;
        }

        _cts = new CancellationTokenSource();
        SetBusy(true);
        _runBackup.Begin();
        var failed = new List<string>();
        var done = 0;
        var cancelled = false;
        try
        {
            for (var i = 0; i < plan.Count; i++)
            {
                var (db, path) = plan[i];
                _runBackup.SetCurrent(db, i, plan.Count);
                var idx = i;
                var progress = new Progress<int>(pct => _runBackup.SetPercent(idx, plan.Count, pct));
                _runBackup.Log($"{db}: yedekleniyor → {path}");
                try
                {
                    await _svc.BackupAsync(db, path, _chkCompress.Enabled && _chkCompress.Checked, progress, _cts.Token);
                    done++;
                    _runBackup.Log($"{db}: tamam" + (File.Exists(path) ? $" ({Size(new FileInfo(path).Length)})" : ""));
                    if (deleteOld)
                    {
                        var old = BackupScanner.FindOldFiles(folder, db, path);
                        foreach (var f in old)
                        {
                            try { File.Delete(f); }
                            catch (Exception ex) { _runBackup.Log($"{db}: eski yedek silinemedi ({Path.GetFileName(f)}): {ex.Message}"); }
                        }
                        if (old.Count > 0) _runBackup.Log($"{db}: {old.Count} eski yedek silindi");
                    }
                }
                catch (OperationCanceledException)
                {
                    TryDelete(path);
                    _runBackup.Log("İptal edildi.");
                    cancelled = true;
                    break;
                }
                catch (Exception ex)
                {
                    TryDelete(path);
                    failed.Add(db);
                    _runBackup.Log($"{db}: HATA — {ex.Message}");
                }
                _runBackup.SetOverall(i + 1, plan.Count);
            }
        }
        finally
        {
            SetBusy(false);
            _cts?.Dispose();
            _cts = null;
        }
        var summary = $"{done} veritabanı yedeklendi" + (failed.Count > 0 ? $", {failed.Count} hata: {string.Join(", ", failed)}" : ".");
        _runBackup.End(cancelled ? "İptal edildi" : failed.Count > 0 ? "Hatalarla tamamlandı" : "Tamamlandı");
        _runBackup.Log(summary);
        if (failed.Count > 0) Dialogs.Warn(this, summary, "Yedekleme bitti"); else Dialogs.Info(this, summary, "Yedekleme bitti");
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { /* sunucu uzaktaysa yerelde görünmez */ }
    }

    // ---------------------------------------------------------------- geri yükleme

    private void ScanBackups()
    {
        _lvBackups.Items.Clear();
        var folder = _txtRestoreFolder.Text.Trim();
        if (!Directory.Exists(folder))
        {
            Dialogs.Warn(this, "Klasör bu bilgisayardan görünmüyor. Uzak bir sunucuya geri yüklüyorsanız klasörü paylaşım olarak (\\\\sunucu\\paylasim) açın.", "Klasör bulunamadı");
            return;
        }
        var found = BackupScanner.FindLatestPerDatabase(folder);
        foreach (var f in found)
        {
            var it = new ListViewItem(f.Database) { Tag = f };
            it.SubItems.Add(f.Timestamp.ToString("dd.MM.yyyy HH:mm:ss"));
            it.SubItems.Add(Size(f.Size));
            it.SubItems.Add(f.Path);
            _lvBackups.Items.Add(it);
        }
        _lblBackupCount.Text = found.Count == 0 ? "Bu klasörde Tamga yedeği bulunamadı" : $"{found.Count} veritabanı için en yeni yedek bulundu";
    }

    private void UpdateTargetBox()
    {
        var checkedItems = _lvBackups.CheckedItems.Cast<ListViewItem>().ToList();
        _txtTarget.Enabled = checkedItems.Count == 1;
        _txtTarget.Text = checkedItems.Count == 1 ? checkedItems[0].Text : "";
    }

    private async Task RestoreAsync()
    {
        if (_svc == null) return;
        var items = _lvBackups.CheckedItems.Cast<ListViewItem>().Select(i => (BackupFile)i.Tag!).ToList();
        if (items.Count == 0) { Dialogs.Info(this, "Geri yüklenecek yedekleri işaretleyin.", "Seçim yok"); return; }

        var plan = items.Select(f => (Target: f.Database, File: f)).ToList();
        if (plan.Count == 1 && _txtTarget.Text.Trim().Length > 0) plan[0] = (_txtTarget.Text.Trim(), plan[0].File);

        var overwrite = new List<string>();
        foreach (var p in plan) if (await _svc.DatabaseExistsAsync(p.Target)) overwrite.Add(p.Target);

        var msg = "Şu işlem yapılacak:\n\n" + string.Join("\n", plan.Select(p => $"•  {p.Target}  ←  {Path.GetFileName(p.File.Path)}"));
        if (overwrite.Count > 0)
            msg += "\n\nDİKKAT: Şu veritabanlarının MEVCUT VERİSİ SİLİNİP üzerine yazılacak:\n" + string.Join(", ", overwrite) +
                   "\n(Bu veritabanlarına bağlı kullanıcılar atılır.)";
        if (!Dialogs.Confirm(this, "Geri yüklemeyi onayla", msg, "Geri yükle", "Vazgeç", danger: true, defaultNo: true)) return;

        _cts = new CancellationTokenSource();
        SetBusy(true);
        _runRestore.Begin();
        var failed = new List<string>();
        var done = 0;
        var cancelled = false;
        try
        {
            for (var i = 0; i < plan.Count; i++)
            {
                var (target, file) = plan[i];
                _runRestore.SetCurrent(target, i, plan.Count);
                var idx = i;
                var progress = new Progress<int>(pct => _runRestore.SetPercent(idx, plan.Count, pct));
                _runRestore.Log($"{target}: geri yükleniyor ← {file.Path}");
                try
                {
                    await _svc.RestoreAsync(target, file.Path, progress, _cts.Token);
                    done++;
                    _runRestore.Log($"{target}: tamam");
                }
                catch (OperationCanceledException)
                {
                    _runRestore.Log("İptal edildi. (Yarım kalan veritabanı 'Restoring' durumunda kalmış olabilir; işlemi yeniden çalıştırın.)");
                    cancelled = true;
                    break;
                }
                catch (Exception ex)
                {
                    failed.Add(target);
                    _runRestore.Log($"{target}: HATA — {ex.Message}");
                }
                _runRestore.SetOverall(i + 1, plan.Count);
            }
        }
        finally
        {
            SetBusy(false);
            _cts?.Dispose();
            _cts = null;
        }
        var summary = $"{done} veritabanı geri yüklendi" + (failed.Count > 0 ? $", {failed.Count} hata: {string.Join(", ", failed)}" : ".");
        _runRestore.End(cancelled ? "İptal edildi" : failed.Count > 0 ? "Hatalarla tamamlandı" : "Tamamlandı");
        _runRestore.Log(summary);
        if (failed.Count > 0) Dialogs.Warn(this, summary, "Geri yükleme bitti"); else Dialogs.Info(this, summary, "Geri yükleme bitti");
    }
}
