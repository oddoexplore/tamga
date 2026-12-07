using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Tamga;

/// <summary>Onay kutusu / radyo çizim yardımcıları (koyu tema).</summary>
public static class Glyph
{
    public static void Box(Graphics g, Rectangle r, bool on, bool enabled = true, bool hover = false)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.Round(r, 5);
        var fill = !enabled ? Color.FromArgb(36, 38, 46) : on ? Theme.Accent : Theme.Input;
        var border = !enabled ? Color.FromArgb(52, 55, 66) : on ? Theme.Accent : hover ? Theme.AccentHover : Color.FromArgb(88, 94, 110);
        using (var br = new SolidBrush(fill)) g.FillPath(br, path);
        using (var pen = new Pen(border)) g.DrawPath(pen, path);
        if (!on) return;
        using var tick = new Pen(enabled ? Color.White : Theme.Disabled, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(tick, new[]
        {
            new PointF(r.X + r.Width * 0.24f, r.Y + r.Height * 0.54f),
            new PointF(r.X + r.Width * 0.43f, r.Y + r.Height * 0.72f),
            new PointF(r.X + r.Width * 0.78f, r.Y + r.Height * 0.30f),
        });
    }

    public static void Radio(Graphics g, Rectangle r, bool on, bool enabled = true, bool hover = false)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var border = !enabled ? Color.FromArgb(52, 55, 66) : on ? Theme.Accent : hover ? Theme.AccentHover : Color.FromArgb(88, 94, 110);
        using (var br = new SolidBrush(enabled ? Theme.Input : Color.FromArgb(36, 38, 46))) g.FillEllipse(br, r);
        using (var pen = new Pen(border, on ? 1.6f : 1f)) g.DrawEllipse(pen, r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
        if (!on) return;
        var d = r.Width - 10;
        using var dot = new SolidBrush(enabled ? Theme.Accent : Theme.Disabled);
        g.FillEllipse(dot, r.X + (r.Width - d) / 2f, r.Y + (r.Height - d) / 2f, d, d);
    }
}

/// <summary>Koyu temaya uygun çizilen radyo düğmesi.</summary>
public sealed class DarkRadio : RadioButton
{
    private bool _hover;

    public DarkRadio()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        AutoSize = true;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var t = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        return new Size(t.Width + 32, Math.Max(26, t.Height + 6));
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.ParentBack(this));
        Glyph.Radio(g, new Rectangle(0, (Height - 18) / 2, 18, 18), Checked, Enabled, _hover);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(28, 0, Width - 28, Height), Enabled ? Theme.Text : Theme.Disabled,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Koyu temaya uygun çizilen onay kutusu.</summary>
public sealed class DarkCheck : CheckBox
{
    private bool _hover;

    public DarkCheck()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        AutoSize = true;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var t = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        return new Size(t.Width + 32, Math.Max(26, t.Height + 6));
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (AutoSize) PerformLayout(); Invalidate(); }
    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.ParentBack(this));
        Glyph.Box(g, new Rectangle(0, (Height - 18) / 2, 18, 18), Checked, Enabled, _hover);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(28, 0, Width - 28, Height), Enabled ? Theme.Text : Theme.Disabled,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>İnce, yumuşak dikey kaydırma çubuğu (ok düğmesi yok).</summary>
public sealed class SoftScrollBar : Control
{
    private int _total, _page, _value;
    private bool _hover, _drag;
    private int _dragDelta;

    public event EventHandler? Scroll;
    public Color TrackColor { get; set; } = Theme.Card;

    public SoftScrollBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        Width = 12;
        Visible = false;
    }

    private int MaxValue => Math.Max(0, _total - _page);

    public int Value { get => _value; set => SetValue(value, true); }
    public void SetValueSilently(int v) => SetValue(v, false);

    private void SetValue(int v, bool raise)
    {
        v = Math.Clamp(v, 0, MaxValue);
        if (v == _value) return;
        _value = v;
        Invalidate();
        if (raise) Scroll?.Invoke(this, EventArgs.Empty);
    }

    public void Configure(int total, int page)
    {
        _total = total; _page = page;
        _value = Math.Clamp(_value, 0, MaxValue);
        Invalidate();
    }

    private Rectangle Thumb()
    {
        var track = Height - 8;
        if (track <= 0 || _total <= 0) return Rectangle.Empty;
        var th = Math.Min(track, Math.Max(30, (int)((long)track * _page / _total)));
        var y = 4 + (MaxValue == 0 ? 0 : (int)((long)(track - th) * _value / MaxValue));
        return new Rectangle(0, y, Width, th);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        var t = Thumb();
        if (t.Contains(e.Location)) { _drag = true; _dragDelta = e.Y - t.Y; }
        else Value += e.Y < t.Y ? -_page : _page;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_drag)
        {
            var range = Height - 8 - Thumb().Height;
            if (range > 0) Value = (int)((long)(e.Y - _dragDelta - 4) * MaxValue / range);
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e) { _drag = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(TrackColor);
        var t = Thumb();
        if (t.IsEmpty) return;
        var w = _hover || _drag ? 8 : 5;
        var r = new Rectangle((Width - w) / 2, t.Y, w, t.Height);
        var color = _drag ? Color.FromArgb(125, 133, 156) : _hover ? Color.FromArgb(100, 107, 128) : Color.FromArgb(68, 73, 90);
        using var path = Theme.Round(r, w / 2);
        using var br = new SolidBrush(color);
        g.FillPath(br, path);
    }
}

public sealed class ListRow
{
    public ListRow(string[] cells, object? tag = null, bool isChecked = false) { Cells = cells; Tag = tag; Checked = isChecked; }
    public string[] Cells { get; }
    public object? Tag { get; }
    public bool Checked { get; set; }
}

/// <summary>Titremeyen, yumuşak kaydırmalı, koyu liste (işaret kutulu veya düz). Tüm çizim kendisinde.</summary>
public sealed class DarkList : Control
{
    public const int RowH = 34, HeaderH = 32;
    private readonly List<ListRow> _rows = new();
    private readonly SoftScrollBar _bar = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private double _off, _target;
    private int _hover = -1;

    public IReadOnlyList<ListRow> Rows => _rows;
    public string[]? Headers { get; set; }
    public int[] ColumnWidths { get; set; } = Array.Empty<int>();
    public bool ShowChecks { get; set; } = true;
    public int MarkedIndex { get; set; } = -1;
    public event EventHandler? CheckedChanged;
    public event EventHandler<ListRow>? RowClicked;

    public DarkList()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
        Font = Theme.Font(10f);
        _bar.Scroll += (_, _) => { _off = _target = _bar.Value; Invalidate(); };
        Controls.Add(_bar);
        _timer.Tick += (_, _) =>
        {
            _off += (_target - _off) * 0.25;
            if (Math.Abs(_target - _off) < 0.5) { _off = _target; _timer.Stop(); }
            _bar.SetValueSilently((int)_off);
            Invalidate();
        };
    }

    public IEnumerable<ListRow> CheckedRows => _rows.Where(r => r.Checked);

    private int BodyTop => Headers != null ? HeaderH : 0;
    private int ViewH => Math.Max(0, Height - BodyTop);
    private int TotalH => _rows.Count * RowH;
    private int MaxOff => Math.Max(0, TotalH - ViewH);

    public void SetRows(IEnumerable<ListRow> rows)
    {
        _rows.Clear();
        _rows.AddRange(rows);
        _off = _target = 0;
        _hover = -1;
        _timer.Stop();
        _bar.SetValueSilently(0);
        UpdateBar();
        Invalidate();
    }

    public void Clear() => SetRows(Array.Empty<ListRow>());

    public void CheckAll(bool on)
    {
        foreach (var r in _rows) r.Checked = on;
        Invalidate();
        CheckedChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateBar()
    {
        _bar.Visible = TotalH > ViewH;
        _bar.Bounds = new Rectangle(Width - _bar.Width, BodyTop, _bar.Width, ViewH);
        _bar.Configure(TotalH, ViewH);
        _off = Math.Clamp(_off, 0, MaxOff);
        _target = Math.Clamp(_target, 0, MaxOff);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateBar(); }

    protected override void OnMouseEnter(EventArgs e)
    {
        if (FindForm()?.ActiveControl is not TextBoxBase) Focus();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (_bar.Visible)
        {
            _target = Math.Clamp(_target - e.Delta / 120.0 * RowH * 3, 0, MaxOff);
            _timer.Start();
        }
        base.OnMouseWheel(e);
    }

    private int RowAt(Point p)
    {
        if (p.Y < BodyTop || p.X >= Width - (_bar.Visible ? _bar.Width : 0)) return -1;
        var i = (int)((p.Y - BodyTop + _off) / RowH);
        return i >= 0 && i < _rows.Count ? i : -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var i = RowAt(e.Location);
        if (i != _hover) { _hover = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        var i = RowAt(e.Location);
        if (i >= 0 && e.Button == MouseButtons.Left)
        {
            var row = _rows[i];
            if (ShowChecks)
            {
                row.Checked = !row.Checked;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
            RowClicked?.Invoke(this, row);
        }
        base.OnMouseDown(e);
    }

    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    private int[] ColumnX(int width, int count)
    {
        var xs = new int[count + 1];
        for (var c = 0; c < count; c++)
            xs[c + 1] = c < count - 1 ? xs[c] + (c < ColumnWidths.Length ? ColumnWidths[c] : 150) : width;
        return xs;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Card);
        var w = Width - (_bar.Visible ? _bar.Width : 0);
        var cols = Math.Max(1, Headers?.Length ?? (_rows.Count > 0 ? _rows[0].Cells.Length : 1));
        var xs = ColumnX(w, cols);
        var top = BodyTop;
        var textX = ShowChecks ? 44 : 14;

        g.SetClip(new Rectangle(0, top, Width, ViewH));
        var first = Math.Max(0, (int)(_off / RowH));
        for (var i = first; i < _rows.Count; i++)
        {
            var y = top + i * RowH - (int)_off;
            if (y >= Height) break;
            var row = _rows[i];
            var rect = new Rectangle(0, y, w, RowH);
            var bg = i == MarkedIndex ? Color.FromArgb(44, 52, 74) : i == _hover ? Color.FromArgb(40, 43, 53) : Theme.Card;
            using (var br = new SolidBrush(bg)) g.FillRectangle(br, rect);
            if (Headers != null)
                using (var pen = new Pen(Color.FromArgb(44, 47, 58))) g.DrawLine(pen, 0, rect.Bottom - 1, w, rect.Bottom - 1);
            if (ShowChecks) Glyph.Box(g, new Rectangle(14, y + (RowH - 18) / 2, 18, 18), row.Checked);
            for (var c = 0; c < Math.Min(cols, row.Cells.Length); c++)
            {
                var x = xs[c] + (c == 0 ? textX : 8);
                var color = c == 0 ? (row.Checked || !ShowChecks ? Theme.Text : Color.FromArgb(200, 204, 212)) : Theme.Muted;
                TextRenderer.DrawText(g, row.Cells[c], Font, new Rectangle(x, y, Math.Max(0, xs[c + 1] - x - 6), RowH), color,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
        g.ResetClip();

        if (Headers != null)
        {
            using (var br = new SolidBrush(Theme.Card)) g.FillRectangle(br, 0, 0, Width, HeaderH);
            using (var pen = new Pen(Theme.Border)) g.DrawLine(pen, 0, HeaderH - 1, Width, HeaderH - 1);
            for (var c = 0; c < Math.Min(cols, Headers.Length); c++)
            {
                var x = xs[c] + (c == 0 ? textX : 8);
                TextRenderer.DrawText(g, Headers[c], Theme.Font(9f, FontStyle.Bold), new Rectangle(x, 0, Math.Max(0, xs[c + 1] - x - 4), HeaderH), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Günlük kutusu: kendi yumuşak kaydırma çubuğuyla (yerel ok düğmeleri yok).</summary>
public sealed class LogBox : TextBox
{
    [DllImport("user32.dll")] private static extern int SendMessage(IntPtr h, int msg, int w, int l);
    private const int EM_GETLINECOUNT = 0xBA, EM_LINESCROLL = 0xB6, EM_GETFIRSTVISIBLELINE = 0xCE;
    private bool _syncing;

    public SoftScrollBar Bar { get; } = new() { TrackColor = Color.FromArgb(24, 25, 31) };

    public LogBox()
    {
        Tag = "keep";
        Multiline = true; ReadOnly = true; ScrollBars = ScrollBars.None; BorderStyle = BorderStyle.None; WordWrap = true;
        Font = new Font("Consolas", 9f);
        BackColor = Color.FromArgb(24, 25, 31);
        ForeColor = Color.FromArgb(190, 195, 205);
        Bar.Scroll += (_, _) =>
        {
            if (_syncing || !IsHandleCreated) return;
            SendMessage(Handle, EM_LINESCROLL, 0, Bar.Value - SendMessage(Handle, EM_GETFIRSTVISIBLELINE, 0, 0));
            Sync();
        };
    }

    public void AppendLine(string text)
    {
        AppendText(text + Environment.NewLine);
        SelectionStart = TextLength;
        ScrollToCaret();
        Sync();
    }

    private void Sync()
    {
        if (!IsHandleCreated) return;
        _syncing = true;
        var lines = SendMessage(Handle, EM_GETLINECOUNT, 0, 0);
        var lineH = Math.Max(1, TextRenderer.MeasureText("Ag", Font).Height - 2);
        var visible = Math.Max(1, ClientSize.Height / lineH);
        Bar.Visible = lines > visible;
        Bar.Configure(lines, visible);
        Bar.SetValueSilently(SendMessage(Handle, EM_GETFIRSTVISIBLELINE, 0, 0));
        _syncing = false;
    }

    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Sync(); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); Sync(); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Sync(); }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible && IsHandleCreated) { SelectionStart = TextLength; ScrollToCaret(); Sync(); }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (e is HandledMouseEventArgs h) h.Handled = true;
        if (IsHandleCreated) SendMessage(Handle, EM_LINESCROLL, 0, -Math.Sign(e.Delta) * 3);
        Sync();
    }
}

/// <summary>Koyu, yuvarlak kenarlı yazılabilir açılır liste.</summary>
public sealed class DarkCombo : Control
{
    private readonly TextBox _tb = new() { BorderStyle = BorderStyle.None, Tag = "keep", BackColor = Theme.Input, ForeColor = Theme.Text };
    private ToolStripDropDown? _drop;
    private bool _hover;
    private long _closedAt;

    public List<string> Items { get; } = new();
    public event EventHandler? SelectedIndexChanged;
    public int SelectedIndex
    {
        get => Items.FindIndex(i => string.Equals(i, _tb.Text, StringComparison.OrdinalIgnoreCase));
        set
        {
            if (value < 0 || value >= Items.Count) return;
            _tb.Text = Items[value];
            _tb.SelectionStart = _tb.TextLength;
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text { get => _tb?.Text ?? ""; set { if (_tb != null) _tb.Text = value ?? ""; } }

    public DarkCombo()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 34;
        Controls.Add(_tb);
        _tb.Enter += (_, _) => Invalidate();
        _tb.Leave += (_, e) => { Invalidate(); OnLeave(e); };
        _tb.KeyDown += (_, e) => { if (e.KeyCode == Keys.Down || e.KeyCode == Keys.F4) { e.Handled = true; Toggle(); } };
        PlaceText();
    }

    protected override void OnFontChanged(EventArgs e) { _tb.Font = Font; PlaceText(); base.OnFontChanged(e); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); PlaceText(); }

    private void PlaceText()
    {
        _tb.Font = Font;
        var h = _tb.PreferredHeight;
        _tb.SetBounds(12, Math.Max(2, (Height - h) / 2), Math.Max(10, Width - 12 - 36), h);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.X >= Width - 40) Toggle(); else _tb.Focus();
        base.OnMouseDown(e);
    }

    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.ParentBack(this));
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Theme.Round(r, 8))
        {
            using (var br = new SolidBrush(Theme.Input)) g.FillPath(br, path);
            using var pen = new Pen(_tb.Focused || _drop?.Visible == true ? Theme.Accent : _hover ? Color.FromArgb(88, 94, 110) : Theme.Border);
            g.DrawPath(pen, path);
        }
        var cx = Width - 22; var cy = Height / 2;
        using var chev = new Pen(_hover ? Theme.Text : Theme.Muted, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(chev, new[] { new Point(cx - 5, cy - 2), new Point(cx, cy + 3), new Point(cx + 5, cy - 2) });
    }

    private void Toggle()
    {
        if (_drop?.Visible == true) { _drop.Close(); return; }
        if (Environment.TickCount64 - _closedAt < 250 || Items.Count == 0) return;

        var list = new DarkList { ShowChecks = false, Dock = DockStyle.Fill, Font = Font };
        var cur = SelectedIndex;
        list.SetRows(Items.Select(i => new ListRow(new[] { i })));
        list.MarkedIndex = cur;
        var host = new Panel { Padding = new Padding(1), BackColor = Theme.Border, Size = new Size(Width, Math.Min(Items.Count, 7) * DarkList.RowH + 2) };
        host.Controls.Add(list);

        var drop = new ToolStripDropDown { Padding = Padding.Empty, DropShadowEnabled = false, AutoClose = true, BackColor = Theme.Border, Renderer = new FlatRenderer() };
        drop.Items.Add(new ToolStripControlHost(host) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = host.Size });
        list.RowClicked += (_, row) =>
        {
            var i = Items.IndexOf(row.Cells[0]);
            drop.Close();
            if (i >= 0) SelectedIndex = i;
        };
        drop.Closed += (_, _) =>
        {
            _closedAt = Environment.TickCount64;
            _drop = null;   // Paint artık yok edilmiş açılır pencereye dokunmasın
            Invalidate();
            BeginInvoke(() => drop.Dispose());   // kapanma bitmeden yok etme
        };
        _drop = drop;
        drop.Show(this, new Point(0, Height + 2));
        Invalidate();
    }

    private sealed class FlatRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var br = new SolidBrush(Theme.Border);
            e.Graphics.FillRectangle(br, e.AffectedBounds);
        }
    }
}
