using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Tamga;

public enum DialogKind { Info, Question, Warning, Error }

public record DlgButton(string Text, DialogResult Result, ButtonKind Kind = ButtonKind.Secondary, bool IsDefault = false);

/// <summary>Programla uyumlu koyu açılır pencere zemini: yuvarlak köşe, kendi başlığı, sürüklenebilir.</summary>
public class ModalBase : Form
{
    protected const int TitleHeight = 52;

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    protected ModalBase(string title)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Card;
        ForeColor = Theme.Text;
        Font = Theme.Font(10f);
        DoubleBuffered = true;
        KeyPreview = true;
        MinimizeBox = MaximizeBox = false;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        using var p = Theme.Round(new Rectangle(0, 0, Width, Height), 14);
        Region = new Region(p);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.Y < TitleHeight)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 2, 0); // WM_NCLBUTTONDOWN, HTCAPTION
        }
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(Theme.Border, 2f))
        using (var p = Theme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 14))
            g.DrawPath(pen, p);
        using (var br = new SolidBrush(Theme.Accent)) g.FillRectangle(br, 24, 20, 4, 16);
        TextRenderer.DrawText(g, Text, Theme.Semibold(11.5f), new Rectangle(36, 0, Width - 60, TitleHeight), Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape && CancelButton == null) DialogResult = DialogResult.Cancel;
        base.OnKeyDown(e);
    }
}

/// <summary>MessageBox yerine: bilgi, soru, uyarı, hata ve metin girişi.</summary>
public sealed class DarkDialog : ModalBase
{
    private readonly TextBox? _input;
    private readonly DialogKind _kind;

    private DarkDialog(string title, string message, DialogKind kind, DlgButton[] buttons, string? inputDefault)
        : base(title)
    {
        _kind = kind;
        const int width = 500, textX = 92, textW = width - textX - 28;
        var msg = new Label
        {
            Text = message, AutoSize = true, MaximumSize = new Size(textW - 18, 0),
            ForeColor = Theme.Text, BackColor = Color.Transparent, Font = Theme.Font(10f),
        };
        var holder = new Panel { Location = new Point(textX, TitleHeight + 6), Width = textW, AutoScroll = true, BackColor = Color.Transparent };
        holder.Controls.Add(msg);
        var msgH = msg.PreferredHeight + 4;
        holder.Height = Math.Min(Math.Max(msgH, 44), 300);

        var y = holder.Bottom;
        if (inputDefault != null)
        {
            _input = new TextBox
            {
                Text = inputDefault, Location = new Point(textX, y + 6), Width = textW,
                BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Input, ForeColor = Theme.Text, Font = Theme.Font(10.5f),
            };
            y = _input.Bottom;
        }

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 70, FlowDirection = FlowDirection.RightToLeft, WrapContents = false,
            Padding = new Padding(20, 16, 20, 0), BackColor = Color.Transparent,
        };
        foreach (var b in buttons.Reverse())
        {
            var btn = new RoundButton { Text = b.Text, Kind = b.Kind, DialogResult = b.Result, Margin = new Padding(8, 0, 0, 0) };
            bar.Controls.Add(btn);
            if (b.IsDefault) AcceptButton = btn;
            if (b.Result is DialogResult.Cancel or DialogResult.No && CancelButton == null) CancelButton = btn;
        }
        ClientSize = new Size(width, y + 22 + bar.Height);
        Controls.Add(holder);
        if (_input != null) Controls.Add(_input);
        Controls.Add(bar);
        Shown += (_, _) => { if (_input != null) { _input.Focus(); _input.SelectAll(); } };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var (color, glyph) = _kind switch
        {
            DialogKind.Error => (Theme.Danger, "×"),
            DialogKind.Warning => (Theme.Warning, "!"),
            DialogKind.Question => (Theme.Accent, "?"),
            _ => (Theme.Accent, "i"),
        };
        var c = new Rectangle(28, TitleHeight + 10, 44, 44);
        using (var br = new SolidBrush(Color.FromArgb(40, color))) g.FillEllipse(br, c);
        using (var pen = new Pen(color, 2f)) g.DrawEllipse(pen, c);
        TextRenderer.DrawText(g, glyph, Theme.Font(17f, FontStyle.Bold), c, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    public static DialogResult Show(IWin32Window? owner, string title, string message, DialogKind kind, params DlgButton[] buttons)
    {
        using var d = new DarkDialog(title, message, kind, buttons, null);
        return d.ShowDialog(owner);
    }

    public static string? Prompt(IWin32Window? owner, string title, string message, string initial)
    {
        using var d = new DarkDialog(title, message, DialogKind.Question,
            new[] { new DlgButton("İptal", DialogResult.Cancel), new DlgButton("Tamam", DialogResult.OK, ButtonKind.Primary, true) }, initial);
        return d.ShowDialog(owner) == DialogResult.OK ? d._input!.Text.Trim() : null;
    }
}

/// <summary>Kısa çağrılar: uygulamanın her yerinde aynı koyu pencereler.</summary>
public static class Dialogs
{
    public static void Info(IWin32Window? o, string msg, string title = "Bilgi") =>
        DarkDialog.Show(o, title, msg, DialogKind.Info, new DlgButton("Tamam", DialogResult.OK, ButtonKind.Primary, true));

    public static void Warn(IWin32Window? o, string msg, string title = "Dikkat") =>
        DarkDialog.Show(o, title, msg, DialogKind.Warning, new DlgButton("Tamam", DialogResult.OK, ButtonKind.Primary, true));

    public static void Error(IWin32Window? o, string msg, string title = "Hata") =>
        DarkDialog.Show(o, title, msg, DialogKind.Error, new DlgButton("Tamam", DialogResult.OK, ButtonKind.Primary, true));

    /// <summary>Evet/Hayır sorusu. defaultNo: Enter tuşu güvenli seçeneği (Hayır) seçer.</summary>
    public static bool Confirm(IWin32Window? o, string title, string msg, string yes = "Evet", string no = "Hayır",
        bool danger = false, bool defaultNo = false) =>
        DarkDialog.Show(o, title, msg, danger ? DialogKind.Warning : DialogKind.Question,
            new DlgButton(no, DialogResult.No, ButtonKind.Secondary, defaultNo),
            new DlgButton(yes, DialogResult.Yes, danger ? ButtonKind.Danger : ButtonKind.Primary, !defaultNo)) == DialogResult.Yes;

    public static DialogResult YesNoCancel(IWin32Window? o, string title, string msg, string yes, string no, string cancel) =>
        DarkDialog.Show(o, title, msg, DialogKind.Question,
            new DlgButton(cancel, DialogResult.Cancel),
            new DlgButton(no, DialogResult.No),
            new DlgButton(yes, DialogResult.Yes, ButtonKind.Primary, true));

    public static string? PickFolder(IWin32Window? o, string current)
    {
        using var d = new FolderPickerDialog(current);
        return d.ShowDialog(o) == DialogResult.OK ? d.SelectedPath : null;
    }
}

/// <summary>Koyu klasör seçici (sürücüler, klasör ağacı, elle yol yazma, yeni klasör).</summary>
public sealed class FolderPickerDialog : ModalBase
{
    private readonly TextBox _path = new() { BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Input, ForeColor = Theme.Text, Font = Theme.Font(10.5f) };
    private readonly TreeView _tree = new()
    {
        BorderStyle = BorderStyle.None, BackColor = Theme.Back, ForeColor = Theme.Text, Font = Theme.Font(10f),
        ShowLines = false, ItemHeight = 28, HideSelection = false, FullRowSelect = true,
        DrawMode = TreeViewDrawMode.OwnerDrawText,
    };

    public string SelectedPath { get; private set; } = "";

    public FolderPickerDialog(string current) : base("Klasör seç")
    {
        ClientSize = new Size(580, 560);
        _path.SetBounds(24, TitleHeight + 4, 532, 30);
        var treeHost = new Panel { Location = new Point(24, TitleHeight + 46), Size = new Size(532, 376), BackColor = Theme.Back, Padding = new Padding(6) };
        _tree.Dock = DockStyle.Fill;
        treeHost.Controls.Add(_tree);

        var newBtn = new RoundButton { Text = "Yeni klasör", Location = new Point(24, 490) };
        var cancel = new RoundButton { Text = "İptal", DialogResult = DialogResult.Cancel };
        var ok = new RoundButton { Text = "Bu klasörü seç", Kind = ButtonKind.Primary };
        ok.Location = new Point(556 - ok.PreferredSize.Width, 490);
        cancel.Location = new Point(ok.Left - cancel.PreferredSize.Width - 8, 490);
        CancelButton = cancel;
        AcceptButton = ok;
        ok.Click += (_, _) => Accept();
        newBtn.Click += (_, _) => NewFolder();
        Controls.AddRange(new Control[] { _path, treeHost, newBtn, cancel, ok });

        _tree.DrawNode += (_, e) =>
        {
            if (e.Node == null) return;
            var sel = (e.State & TreeNodeStates.Selected) != 0;
            var b = Rectangle.Inflate(e.Bounds, 4, -2);
            if (sel)
            {
                using var p = Theme.Round(b, 6);
                using var br = new SolidBrush(Color.FromArgb(44, 52, 74));
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(br, p);
            }
            TextRenderer.DrawText(e.Graphics, e.Node.Text, _tree.Font, e.Bounds, sel ? Theme.Text : Color.FromArgb(205, 209, 217),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
        _tree.BeforeExpand += (_, e) => LoadChildren(e.Node!);
        _tree.AfterSelect += (_, e) => { if (e.Node?.Tag is string p) _path.Text = p; };
        _path.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            if (Directory.Exists(_path.Text.Trim())) SelectPath(_path.Text.Trim()); else Accept();
        };

        foreach (var d in DriveInfo.GetDrives())
        {
            try
            {
                if (!d.IsReady) continue;
                var label = string.IsNullOrWhiteSpace(d.VolumeLabel) ? "" : $"  ({d.VolumeLabel})";
                var n = new TreeNode(d.Name.TrimEnd('\\') + label) { Tag = d.RootDirectory.FullName };
                n.Nodes.Add(new TreeNode("…"));
                _tree.Nodes.Add(n);
            }
            catch (IOException) { }
        }
        Shown += (_, _) =>
        {
            Theme.DarkScroll(_tree);
            if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current)) SelectPath(current);
            else if (_tree.Nodes.Count > 0) _tree.SelectedNode = _tree.Nodes[0];
        };
    }

    private static void LoadChildren(TreeNode node)
    {
        if (node.Nodes.Count != 1 || node.Nodes[0].Text != "…" || node.Nodes[0].Tag != null) return;
        node.Nodes.Clear();
        try
        {
            foreach (var dir in new DirectoryInfo((string)node.Tag!).EnumerateDirectories().OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                if ((dir.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                var n = new TreeNode(dir.Name) { Tag = dir.FullName };
                n.Nodes.Add(new TreeNode("…"));
                node.Nodes.Add(n);
            }
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException) { }
    }

    private void SelectPath(string path)
    {
        try { path = Path.GetFullPath(path); } catch { return; }
        var node = _tree.Nodes.Cast<TreeNode>().FirstOrDefault(n => path.StartsWith((string)n.Tag!, StringComparison.OrdinalIgnoreCase));
        if (node == null) return;
        while (!string.Equals(((string)node.Tag!).TrimEnd('\\'), path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            node.Expand();
            var next = node.Nodes.Cast<TreeNode>().FirstOrDefault(n => n.Tag is string t &&
                (path.TrimEnd('\\') + "\\").StartsWith(t.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));
            if (next == null) break;
            node = next;
        }
        _tree.SelectedNode = node;
        node.EnsureVisible();
    }

    private void NewFolder()
    {
        if (_tree.SelectedNode?.Tag is not string parent) return;
        var name = DarkDialog.Prompt(this, "Yeni klasör", "Klasör adı:", "Yeni klasör");
        if (string.IsNullOrWhiteSpace(name)) return;
        try
        {
            var full = Path.Combine(parent, name);
            Directory.CreateDirectory(full);
            var node = _tree.SelectedNode;
            node.Nodes.Clear();
            node.Nodes.Add(new TreeNode("…"));
            node.Collapse();
            SelectPath(full);
        }
        catch (Exception e) { Dialogs.Error(this, "Klasör oluşturulamadı:\n\n" + e.Message); }
    }

    private void Accept()
    {
        var p = _path.Text.Trim();
        if (p.Length == 0) { Dialogs.Warn(this, "Bir klasör seçin veya yolunu yazın."); return; }
        if (!Directory.Exists(p))
        {
            if (!Dialogs.Confirm(this, "Klasör yok", $"'{p}' klasörü bulunamadı. Oluşturulsun mu?", "Oluştur", "Vazgeç")) return;
            try { Directory.CreateDirectory(p); }
            catch (Exception e) { Dialogs.Error(this, "Klasör oluşturulamadı:\n\n" + e.Message); return; }
        }
        SelectedPath = p;
        DialogResult = DialogResult.OK;
    }
}
