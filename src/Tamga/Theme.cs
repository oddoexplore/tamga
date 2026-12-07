using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Tamga;

/// <summary>Koyu tema: renkler, yazı tipleri ve ortak çizim yardımcıları.</summary>
public static class Theme
{
    public static readonly Color Back = Color.FromArgb(24, 25, 30);
    public static readonly Color Sidebar = Color.FromArgb(18, 19, 23);
    public static readonly Color Card = Color.FromArgb(33, 35, 43);
    public static readonly Color Input = Color.FromArgb(42, 45, 55);
    public static readonly Color Hover = Color.FromArgb(52, 56, 68);
    public static readonly Color Border = Color.FromArgb(58, 62, 75);
    public static readonly Color Text = Color.FromArgb(232, 234, 238);
    public static readonly Color Muted = Color.FromArgb(150, 156, 170);
    public static readonly Color Disabled = Color.FromArgb(105, 110, 124);
    public static readonly Color Accent = Color.FromArgb(79, 140, 255);
    public static readonly Color AccentHover = Color.FromArgb(104, 160, 255);
    public static readonly Color AccentDark = Color.FromArgb(52, 105, 215);
    public static readonly Color Success = Color.FromArgb(74, 196, 128);
    public static readonly Color Danger = Color.FromArgb(222, 84, 84);
    public static readonly Color Warning = Color.FromArgb(240, 178, 60);

    public static Font Font(float size = 10f, FontStyle style = FontStyle.Regular) => new("Segoe UI", size, style);
    public static Font Semibold(float size) => new("Segoe UI Semibold", size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string? subIdList);

    public static void DarkTitleBar(Form f)
    {
        var on = 1;
        // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE (Windows 10 2004+ / 11); 19 eski sürümler için
        if (DwmSetWindowAttribute(f.Handle, 20, ref on, sizeof(int)) != 0)
            DwmSetWindowAttribute(f.Handle, 19, ref on, sizeof(int));
    }

    /// <summary>Denetimin arkasındaki gerçek zemin rengi (kart içindeyse kart rengi).</summary>
    public static Color ParentBack(Control c)
    {
        for (var p = c.Parent; p != null; p = p.Parent)
        {
            if (p is Card) return Card;
            if (p.BackColor.A == 255) return p.BackColor;
        }
        return Back;
    }

    public static void DarkScroll(Control c) => SetWindowTheme(c.Handle, "DarkMode_Explorer", null);

    public static GraphicsPath Round(Rectangle r, int radius)
    {
        var d = Math.Max(1, radius * 2);
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Standart kontrolleri (kutu, açılır liste, etiket, onay) koyu temaya çevirir.</summary>
    public static void Apply(Control root)
    {
        if (root is Form) root.BackColor = Back;
        Walk(root);
    }

    private static void Walk(Control c)
    {
        switch (c)
        {
            case TextBox { Tag: "keep" }:
                break;
            case TextBox t:
                t.BorderStyle = BorderStyle.FixedSingle;
                t.BackColor = t.ReadOnly ? Card : Input;
                t.ForeColor = Text;
                break;
            case ComboBox cb:
                cb.FlatStyle = FlatStyle.Flat;
                cb.BackColor = Input;
                cb.ForeColor = Text;
                break;
            case Label l:
                l.BackColor = Color.Transparent;
                l.ForeColor = l.ForeColor == Color.DimGray ? Muted : l.ForeColor == SystemColors.ControlText ? Text : l.ForeColor;
                break;
            case CheckBox or RadioButton:
                c.ForeColor = Text;
                c.BackColor = Color.Transparent;
                break;
            case Panel or FlowLayoutPanel or TableLayoutPanel:
                if (c.BackColor == SystemColors.Control) c.BackColor = Color.Transparent;
                c.ForeColor = Text;
                break;
        }
        foreach (Control child in c.Controls) Walk(child);
    }
}
