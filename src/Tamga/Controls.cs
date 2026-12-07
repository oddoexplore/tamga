using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Tamga;

public enum ButtonKind { Secondary, Primary, Danger }

/// <summary>Kenarı yuvarlak, hover/basılı durumları olan düğme.</summary>
public class RoundButton : Button
{
    private bool _hover, _down;

    [DefaultValue(ButtonKind.Secondary)]
    public ButtonKind Kind { get; set; } = ButtonKind.Secondary;

    public RoundButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = Theme.Font(9.5f);
        Cursor = Cursors.Hand;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16, 7, 16, 7);
        MinimumSize = new Size(0, 36);
        Margin = new Padding(0, 0, 8, 0);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var t = TextRenderer.MeasureText(Text, Font);
        return new Size(Math.Max(MinimumSize.Width, t.Width + Padding.Horizontal + 8), Math.Max(MinimumSize.Height, t.Height + Padding.Vertical));
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (AutoSize) PerformLayout(); Invalidate(); }
    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(ParentBack());

        Color fill, border, text;
        if (!Enabled)
        {
            fill = Color.FromArgb(36, 38, 46); border = Color.FromArgb(46, 49, 60); text = Theme.Disabled;
        }
        else switch (Kind)
        {
            case ButtonKind.Primary:
                fill = _down ? Theme.AccentDark : _hover ? Theme.AccentHover : Theme.Accent;
                border = fill; text = Color.White; break;
            case ButtonKind.Danger:
                fill = _down ? Color.FromArgb(170, 55, 55) : _hover ? Color.FromArgb(240, 100, 100) : Theme.Danger;
                border = fill; text = Color.White; break;
            default:
                fill = _down ? Color.FromArgb(66, 71, 86) : _hover ? Theme.Hover : Theme.Input;
                border = Theme.Border; text = Theme.Text; break;
        }
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.Round(r, 8);
        using (var br = new SolidBrush(fill)) g.FillPath(br, path);
        using (var pen = new Pen(border)) g.DrawPath(pen, path);
        TextRenderer.DrawText(g, Text, Font, r, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    private Color ParentBack()
    {
        for (var p = Parent; p != null; p = p.Parent)
        {
            if (p is Card) return Theme.Card;
            if (p.BackColor.A == 255) return p.BackColor;
        }
        return Theme.Back;
    }
}

/// <summary>Yan menüdeki sayfa düğmesi.</summary>
public class NavButton : Button
{
    private bool _hover;
    public int Step { get; set; }
    public bool Selected { get; set; }

    public NavButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Size = new Size(220, 46);
        Cursor = Cursors.Hand;
        Font = Theme.Font(10.5f);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Sidebar);
        if (Selected || _hover)
        {
            using var path = Theme.Round(new Rectangle(10, 3, Width - 20, Height - 7), 9);
            using var br = new SolidBrush(Selected ? Color.FromArgb(40, 48, 70) : Color.FromArgb(28, 30, 37));
            g.FillPath(br, path);
        }
        if (Selected)
        {
            using var br = new SolidBrush(Theme.Accent);
            g.FillRectangle(br, 0, 10, 3, Height - 20);
        }
        // adım numarası
        var circle = new Rectangle(24, (Height - 24) / 2, 24, 24);
        using (var br = new SolidBrush(Selected ? Theme.Accent : Theme.Input)) g.FillEllipse(br, circle);
        TextRenderer.DrawText(g, Step.ToString(), Theme.Font(9f, FontStyle.Bold), circle, Selected ? Color.White : Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, Text, Selected ? Theme.Semibold(10.5f) : Font, new Rectangle(58, 0, Width - 64, Height),
            Selected ? Theme.Text : Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Yuvarlak kenarlı kart paneli.</summary>
public class Card : Panel
{
    public int Radius { get; set; } = 12;

    public Card()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        BackColor = Color.Transparent;
        Padding = new Padding(18);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Back);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.Round(r, Radius);
        using (var br = new SolidBrush(Theme.Card)) g.FillPath(br, path);
        using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, path);
    }
}

/// <summary>İnce, yuvarlak, yumuşak dolan ilerleme çubuğu (0-100).</summary>
public class DarkProgress : Control
{
    private int _target;
    private double _shown;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };

    public DarkProgress()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 16;
        Font = Theme.Font(7.5f, FontStyle.Bold);
        _timer.Tick += (_, _) =>
        {
            _shown += (_target - _shown) * 0.22;
            if (Math.Abs(_target - _shown) < 0.2) { _shown = _target; _timer.Stop(); }
            Invalidate();
        };
    }

    public int Value
    {
        get => _target;
        set
        {
            value = Math.Clamp(value, 0, 100);
            if (value == _target) return;
            var reset = value == 0;
            _target = value;
            if (reset) { _shown = 0; _timer.Stop(); Invalidate(); }
            else _timer.Start();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnPaintBackground(PaintEventArgs pevent) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Card);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        var radius = Height / 2;
        using (var path = Theme.Round(r, radius))
        {
            using (var bg = new SolidBrush(Color.FromArgb(24, 25, 31))) g.FillPath(bg, path);
            if (_shown > 0.5)
            {
                var w = Math.Max(Height, (int)(r.Width * _shown / 100.0));
                var fill = new Rectangle(r.X, r.Y, w, r.Height);
                using var fp = Theme.Round(fill, radius);
                using var br = new LinearGradientBrush(fill, Theme.AccentHover, Theme.AccentDark, LinearGradientMode.Vertical);
                g.FillPath(br, fp);
            }
            using var pen = new Pen(Theme.Border);
            g.DrawPath(pen, path);
        }
        TextRenderer.DrawText(g, $"%{_target}", Font, r, _shown > 52 ? Color.White : Theme.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
