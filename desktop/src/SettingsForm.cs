using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Forms;

internal static class UiStyle
{
    public static readonly Color WindowBg = Color.FromArgb(245, 246, 248);
    public static readonly Color CardBg = Color.White;
    public static readonly Color TonalBg = Color.FromArgb(242, 243, 246);
    public static readonly Color TonalHover = Color.FromArgb(232, 234, 239);
    public static readonly Color TrackBg = Color.FromArgb(233, 235, 240);
    public static readonly Color Line = Color.FromArgb(230, 232, 237);
    public static readonly Color SoftLine = Color.FromArgb(241, 242, 245);

    public static readonly Color Accent = Color.FromArgb(235, 175, 44);
    public static readonly Color AccentSoft = Color.FromArgb(251, 240, 212);
    public static readonly Color AccentText = Color.FromArgb(174, 118, 14);

    public static readonly Color Ink = Color.FromArgb(26, 27, 32);
    public static readonly Color InkSoft = Color.FromArgb(52, 55, 63);
    public static readonly Color Muted = Color.FromArgb(116, 120, 130);
    public static readonly Color DarkBtn = Color.FromArgb(29, 31, 36);

    public static readonly Font FTitle = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold);
    public static readonly Font FSub = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular);
    public static readonly Font FSmall = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular);
    public static readonly Font FH = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
    public static readonly Font FBody = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
    public static readonly Font FVal = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);

    public static GraphicsPath RoundPath(Rectangle r, int radius)
    {
        GraphicsPath gp = new GraphicsPath();
        int d = radius * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        if (d <= 0) { gp.AddRectangle(r); return gp; }
        gp.AddArc(r.Left, r.Top, d, d, 180, 90);
        gp.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        gp.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        gp.CloseFigure();
        return gp;
    }
}

internal class ModernCard : Panel
{
    public string Title = "";
    public bool Borderless = false;
    public float HighlightAlpha = 0f;
    public Rectangle HighlightRowRect = Rectangle.Empty;
    public bool ShowTitle { get { return !string.IsNullOrEmpty(Title); } }
    public ModernCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color outer = Borderless ? GroundTheme.Ground : (Parent != null ? Parent.BackColor : UiStyle.WindowBg);
        using (SolidBrush ob = new SolidBrush(outer)) e.Graphics.FillRectangle(ob, ClientRectangle);
        if (!Borderless)
        {
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath gp = UiStyle.RoundPath(r, 14))
            {
                using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillPath(b, gp);
                using (Pen p = new Pen(UiStyle.Line, 1f)) e.Graphics.DrawPath(p, gp);
            }
        }
        if (HighlightAlpha > 0.01f && !HighlightRowRect.IsEmpty)
        {
            Rectangle hr = new Rectangle(Math.Max(4, HighlightRowRect.X - 8), Math.Max(2, HighlightRowRect.Y - 3),
                Math.Max(10, Math.Min(Width - 8, HighlightRowRect.Width + 16)), Math.Max(8, HighlightRowRect.Height + 6));
            int a = (int)(65 * HighlightAlpha); if (a > 255) a = 255;
            using (GraphicsPath gp = UiStyle.RoundPath(hr, 8))
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(a, 235, 175, 44)))
                e.Graphics.FillPath(hb, gp);
        }
        if (!string.IsNullOrEmpty(Title))
        {
            if (Borderless)
            {
                using (Font tf = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, Title, tf, new Rectangle(10, 9, Math.Max(20, Width - 84), 26), UiStyle.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
                TextRenderer.DrawText(e.Graphics, Title, UiStyle.FH, new Rectangle(26, 14, Width - 52, 30), UiStyle.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        if (HighlightAlpha > 0.01f)
        {
            Rectangle cr = new Rectangle(2, 2, Width - 5, Height - 5);
            int ba = (int)(240 * HighlightAlpha); if (ba > 255) ba = 255;
            using (GraphicsPath cp = UiStyle.RoundPath(cr, 10))
            using (Pen p = new Pen(Color.FromArgb(ba, 235, 175, 44), 2.5f))
                e.Graphics.DrawPath(p, cp);
        }
        base.OnPaint(e);
    }
}

internal class PillBadge : Control
{
    public PillBadge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Text = "实时同步桌面";
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent != null ? Parent.BackColor : UiStyle.WindowBg;
        using (SolidBrush b = new SolidBrush(parentBg)) e.Graphics.FillRectangle(b, ClientRectangle);
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2))
        using (SolidBrush bg = new SolidBrush(Color.FromArgb(229, 246, 235))) e.Graphics.FillPath(bg, gp);
        using (SolidBrush dot = new SolidBrush(Color.FromArgb(46, 160, 90)))
            e.Graphics.FillEllipse(dot, 13, (Height - 8) / 2, 8, 8);
        TextRenderer.DrawText(e.Graphics, Text, UiStyle.FSmall, new Rectangle(26, 0, Width - 30, Height), Color.FromArgb(32, 122, 68),
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
    }
}

internal class ToggleSwitch : Control
{
    private bool on = false;
    public event EventHandler CheckedChanged;
    public bool Checked
    {
        get { return on; }
        set { if (on != value) { on = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
    }
    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        Size = new Size(40, 22);
        Cursor = Cursors.Hand;
        TabStop = true;
    }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (!Enabled) return;
        if (e.Button == MouseButtons.Left) Checked = !Checked;
        base.OnMouseClick(e);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Checked = !Checked; e.Handled = true; }
        base.OnKeyDown(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent != null ? Parent.BackColor : Color.White;
        using (SolidBrush bg = new SolidBrush(parentBg)) e.Graphics.FillRectangle(bg, ClientRectangle);
        Color trkC = on ? UiStyle.Accent : Color.FromArgb(212, 216, 224);
        if (!Enabled) trkC = on ? Color.FromArgb(236, 206, 148) : Color.FromArgb(228, 231, 237);
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, 40, 22), 11))
        using (SolidBrush track = new SolidBrush(trkC)) e.Graphics.FillPath(track, gp);
        using (SolidBrush sh = new SolidBrush(Color.FromArgb(34, 0, 0, 0)))
            e.Graphics.FillEllipse(sh, on ? 20 : 3, 4, 16, 16);
        using (SolidBrush thumb = new SolidBrush(Color.White))
            e.Graphics.FillEllipse(thumb, on ? 19 : 2, 3, 16, 16);
    }
}

internal class ColorSwatch : Control
{
    public Color SwColor;
    public bool IsSelected = false;
    public ColorSwatch(Color c)
    {
        SwColor = c;
        Size = new Size(28, 28);
        Cursor = Cursors.Hand;
        TabStop = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color pbg = Parent != null ? Parent.BackColor : Color.White;
        using (Brush b = new SolidBrush(pbg)) e.Graphics.FillRectangle(b, ClientRectangle);
        if (IsSelected)
        {
            using (Pen p = new Pen(UiStyle.Accent, 2.4f)) e.Graphics.DrawEllipse(p, 1, 1, Width - 3, Height - 3);
        }
        int pad = 5, d = Math.Min(Width, Height) - 2 * pad;
        using (Brush b = new SolidBrush(SwColor)) e.Graphics.FillEllipse(b, pad, pad, d, d);
        Color swc = SwColor;
        using (Pen p = new Pen(swc.GetBrightness() > 0.92f ? Color.FromArgb(185, 190, 198) : Color.FromArgb(50, 0, 0, 0), 1.1f))
            e.Graphics.DrawEllipse(p, pad, pad, d, d);
    }
}

internal class SegmentButtonItem { }

internal class SegmentedControl : Control
{
    private string[] items;
    private int sel = 0;
    private int hoverIdx = -1;
    public event EventHandler SelectedIndexChanged;
    public string[] Items { get { return items; } set { items = value; Invalidate(); } }
    public int SelectedIndex
    {
        get { return sel; }
        set
        {
            int v = value;
            if (items != null && items.Length > 0) v = Math.Max(0, Math.Min(items.Length - 1, v));
            if (sel != v) { sel = v; Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty); }
            else Invalidate();
        }
    }

    public SegmentedControl(string[] labels)
    {
        items = labels;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Font = UiStyle.FBody;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int idx = GetIndexAt(e.X);
        if (hoverIdx != idx) { hoverIdx = idx; Invalidate(); }
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { hoverIdx = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        int idx = GetIndexAt(e.X);
        if (idx >= 0) SelectedIndex = idx;
        base.OnMouseDown(e);
    }

    private int GetIndexAt(int x)
    {
        if (items == null || items.Length == 0) return -1;
        int n = items.Length;
        int pad = 3;
        int segW = (Width - pad * 2) / n;
        int i = (x - pad) / Math.Max(1, segW);
        if (i < 0 || i >= n) return -1;
        return i;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent != null ? Parent.BackColor : UiStyle.WindowBg;
        using (SolidBrush pb = new SolidBrush(parentBg)) e.Graphics.FillRectangle(pb, ClientRectangle);
        Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
        int rad = Math.Max(4, track.Height / 2);
        using (GraphicsPath tp = UiStyle.RoundPath(track, rad))
        {
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(221, 221, 218))) e.Graphics.FillPath(tb, tp);
            using (Pen bp = new Pen(Color.FromArgb(206, 206, 203), 1f)) e.Graphics.DrawPath(bp, tp);
        }
        if (items == null || items.Length == 0) return;
        int n = items.Length;
        int pad = 3;
        int innerW = Width - pad * 2;
        int segW = Math.Max(1, innerW / n);
        for (int i = 0; i < n; i++)
        {
            Rectangle r = new Rectangle(pad + i * segW, pad, segW, Math.Max(10, Height - pad * 2));
            if (i == sel)
            {
                using (GraphicsPath sp = UiStyle.RoundPath(new Rectangle(r.Left, r.Top + 1, r.Width - 1, r.Height - 1), r.Height / 2))
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(26, 20, 20, 30))) e.Graphics.FillPath(sh, sp);
                using (GraphicsPath wp = UiStyle.RoundPath(new Rectangle(r.Left, r.Top, r.Width - 1, r.Height - 1), r.Height / 2))
                using (SolidBrush wb = new SolidBrush(Color.White)) e.Graphics.FillPath(wb, wp);
            }
            else if (i == hoverIdx)
            {
                using (GraphicsPath hp = UiStyle.RoundPath(r, r.Height / 2))
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(80, 255, 255, 255))) e.Graphics.FillPath(hb, hp);
            }
            float fpt = Font.Size > 0 ? Font.Size : 9.5f;
            using (Font f = new Font("Microsoft YaHei UI", fpt, i == sel ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(e.Graphics, items[i], f, new Rectangle(r.Left, r.Top, r.Width, r.Height),
                    i == sel ? Color.FromArgb(28, 28, 32) : Color.FromArgb(94, 94, 100),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }
}

internal class RoundButton : Button
{
    private bool active = false;
    private bool primary = false;
    private bool hover = false;
    private Color backCustom = UiStyle.TonalBg;
    private bool pillShape = false;
    public bool PillShape
    {
        get { return pillShape; }
        set { pillShape = value; UpdateRegion(); Invalidate(); }
    }
    public bool ActiveStyle
    {
        get { return active; }
        set { if (active == value) return; active = value; Invalidate(); }
    }
    public bool PrimaryStyle
    {
        get { return primary; }
        set { if (primary == value) return; primary = value; Invalidate(); }
    }
    public Color CustomBack
    {
        get { return backCustom; }
        set { backCustom = value; Invalidate(); }
    }

    public RoundButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = UiStyle.FBody;
        ForeColor = UiStyle.Ink;
        BackColor = UiStyle.TonalBg;
        Cursor = Cursors.Hand;
        TabStop = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    private int Radius { get { return pillShape ? Height / 2 : 9; } }

    private void UpdateRegion()
    {
        try
        {
            if (Width > 0 && Height > 0)
                using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, Width, Height), Radius))
                    Region = new Region(gp);
        }
        catch { }
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateRegion(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent != null ? Parent.BackColor : UiStyle.WindowBg);
        Color bg = active ? UiStyle.Accent : (primary ? UiStyle.DarkBtn : (hover ? UiStyle.TonalHover : backCustom));
        Color fgC = primary ? Color.White : UiStyle.Ink;
        if (!Enabled) { bg = Color.FromArgb(237, 238, 242); fgC = Color.FromArgb(172, 176, 186); }
        using (Brush br = new SolidBrush(bg))
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, Width, Height), Radius))
            e.Graphics.FillPath(br, gp);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, fgC,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

internal class NiceSlider : Control
{
    private int min = 0, max = 100, val = 50;
    public event EventHandler ValueChanged;

    public int Minimum
    {
        get { return min; }
        set { min = value; if (val < min) val = min; if (max < min) max = min; Invalidate(); }
    }
    public int Maximum
    {
        get { return max; }
        set { max = value; if (max < min) max = min; if (val > max) val = max; Invalidate(); }
    }
    public int Value
    {
        get { return val; }
        set { SetVal(value, true); }
    }
    public void SetValueSilent(int v) { SetVal(v, false); }

    private void SetVal(int v, bool fire)
    {
        if (v < min) v = min;
        if (v > max) v = max;
        if (val != v)
        {
            val = v;
            Invalidate();
            if (fire && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }
    }

    public NiceSlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Height = 26;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    protected override void OnMouseDown(MouseEventArgs e) { Focus(); UpdateFromX(e.X); base.OnMouseDown(e); }
    protected override void OnMouseMove(MouseEventArgs e) { if ((e.Button & MouseButtons.Left) != 0) UpdateFromX(e.X); base.OnMouseMove(e); }
    private void UpdateFromX(int x)
    {
        int usable = Math.Max(1, Width - 22);
        double ratio = (double)(x - 11) / usable;
        if (ratio < 0) ratio = 0; if (ratio > 1) ratio = 1;
        Value = min + (int)Math.Round(ratio * (max - min));
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int step = Math.Max(1, (max - min) / 40);
        if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value = val - step; e.Handled = true; }
        else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value = val + step; e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent != null ? Parent.BackColor : Color.White;
        using (SolidBrush bg = new SolidBrush(parentBg)) e.Graphics.FillRectangle(bg, ClientRectangle);
        int yMid = Height / 2;
        Rectangle track = new Rectangle(11, yMid - 2, Math.Max(4, Width - 22), 5);
        using (Brush tb = new SolidBrush(Color.FromArgb(206, 202, 196)))
            e.Graphics.FillPath(tb, UiStyle.RoundPath(track, 3));
        double ratio = max > min ? (double)(val - min) / (max - min) : 0;
        int thumbX = 11 + (int)Math.Round(ratio * Math.Max(1, Width - 22));
        if (thumbX > 14)
        {
            Rectangle fill = new Rectangle(11, yMid - 2, thumbX - 11, 5);
            using (Brush fb = new SolidBrush(Enabled ? UiStyle.Accent : Color.FromArgb(192, 196, 206)))
                e.Graphics.FillPath(fb, UiStyle.RoundPath(fill, 3));
        }
        using (SolidBrush sh = new SolidBrush(Color.FromArgb(32, 0, 0, 0)))
            e.Graphics.FillEllipse(sh, thumbX - 8, yMid - 7, 18, 18);
        using (SolidBrush wb = new SolidBrush(Color.White))
        using (Pen wp = new Pen(Enabled ? UiStyle.Accent : Color.FromArgb(192, 196, 206), 2.2f))
        {
            e.Graphics.FillEllipse(wb, thumbX - 9, yMid - 9, 18, 18);
            e.Graphics.DrawEllipse(wp, thumbX - 9, yMid - 9, 18, 18);
        }
    }
}

internal class ModernDropdown : Control
{
    public readonly List<string> Items = new List<string>();
    private int sel = 0;
    private bool hover = false;
    public event EventHandler SelectedIndexChanged;
    public int SelectedIndex
    {
        get { return sel; }
        set { int v = Math.Max(0, Math.Min(Math.Max(0, Items.Count - 1), value)); if (sel != v) { sel = v; Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty); } }
    }
    public ModernDropdown()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Cursor = Cursors.Hand;
        Height = 32;
    }
    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseClick(MouseEventArgs e) { OpenPopup(); base.OnMouseClick(e); }

    private void OpenPopup()
    {
        if (Items.Count == 0) return;
        Form popup = new Form();
        popup.FormBorderStyle = FormBorderStyle.None;
        popup.StartPosition = FormStartPosition.Manual;
        popup.ShowInTaskbar = false;
        popup.TopMost = true;
        popup.BackColor = Color.White;
        int itemH = 36;
        int ph = Items.Count * itemH + 12;
        Point screenPt = PointToScreen(new Point(0, Height + 6));
        if (screenPt.Y + ph > Screen.FromControl(this).WorkingArea.Bottom)
            screenPt = PointToScreen(new Point(0, -ph - 6));
        popup.Bounds = new Rectangle(screenPt, new Size(Width, ph));
        popup.Padding = new Padding(6);
        ListBox lb = new ListBox();
        lb.Dock = DockStyle.Fill;
        lb.BorderStyle = BorderStyle.None;
        lb.ItemHeight = itemH;
        lb.Font = UiStyle.FBody;
        lb.BackColor = Color.White;
        lb.DrawMode = DrawMode.OwnerDrawFixed;
        foreach (string s in Items) lb.Items.Add(s);
        lb.SelectedIndex = sel;
        lb.DrawItem += delegate(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            bool isSel = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush b = new SolidBrush(isSel ? UiStyle.AccentSoft : Color.White)) e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, Items[e.Index], UiStyle.FBody, new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 20, e.Bounds.Height),
                UiStyle.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        };
        lb.Click += delegate { int v = lb.SelectedIndex; popup.Close(); if (v >= 0) SelectedIndex = v; };
        popup.Deactivate += delegate { popup.Close(); };
        popup.Controls.Add(lb);
        popup.Show();
        lb.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent != null ? Parent.BackColor : Color.White;
        using (SolidBrush bg = new SolidBrush(parentBg)) e.Graphics.FillRectangle(bg, ClientRectangle);
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, Width, Height), 9))
        using (SolidBrush bb = new SolidBrush(!Enabled ? Color.FromArgb(240, 241, 244) : (hover ? UiStyle.TonalHover : UiStyle.TonalBg))) e.Graphics.FillPath(bb, gp);
        string txt = (sel >= 0 && sel < Items.Count) ? Items[sel] : "";
        TextRenderer.DrawText(e.Graphics, txt, UiStyle.FBody, new Rectangle(12, 0, Width - 40, Height), Enabled ? UiStyle.Ink : Color.FromArgb(172, 176, 186),
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        using (Pen p = new Pen(Enabled ? UiStyle.Muted : Color.FromArgb(196, 199, 208), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            int cx = Width - 20, cy = Height / 2 - 1;
            e.Graphics.DrawLines(p, new Point[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2) });
        }
    }
}

internal class SkinCard : Panel
{
    private string nameText, descText;
    private Image thumbImg;
    public string CoatKey;
    public event EventHandler CardClick;
    private bool selected = false;
    public bool Selected
    {
        get { return selected; }
        set { selected = value; Invalidate(); }
    }

    public SkinCard(string key, string name, string desc, Image thumb)
    {
        CoatKey = key;
        nameText = name; descText = desc;
        thumbImg = thumb;
        Height = 78; Width = 194;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.White;
        Cursor = Cursors.Hand;
        Click += delegate { if (CardClick != null) CardClick(this, EventArgs.Empty); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        Color outer = Parent != null ? Parent.BackColor : Color.White;
        using (SolidBrush ob = new SolidBrush(outer)) e.Graphics.FillRectangle(ob, ClientRectangle);
        Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
        using (GraphicsPath gp = UiStyle.RoundPath(r, 11))
        {
            Color bgc = selected ? UiStyle.AccentSoft : UiStyle.WindowBg;
            using (SolidBrush b = new SolidBrush(bgc)) e.Graphics.FillPath(b, gp);
            using (Pen p = new Pen(selected ? UiStyle.Accent : UiStyle.Line, selected ? 2f : 1f)) e.Graphics.DrawPath(p, gp);
            if (thumbImg != null) e.Graphics.DrawImage(thumbImg, new Rectangle(8, 9, 58, 58));
        }
        TextRenderer.DrawText(e.Graphics, nameText, UiStyle.FH, new Rectangle(76, 14, 110, 28), UiStyle.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(e.Graphics, descText, UiStyle.FSmall, new Rectangle(76, 42, 110, 24), UiStyle.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

internal class StageBox : Panel
{
    public Action<Graphics, Rectangle> PaintStage;
    public StageBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        using (Brush b = new SolidBrush(GroundTheme.Ground))
            e.Graphics.FillRectangle(b, new Rectangle(0, 0, Width, Height));
        if (PaintStage != null) PaintStage(e.Graphics, ClientRectangle);
    }
}

internal partial class SettingsForm : Form
{
    private readonly PetAppContext app;
    private YarnBallButton ballMenuBtn;
    private YarnDirRail dirRail;
    private OriginalMovesDock origDock;
    private int categoryIndex = 0;
    private int lastCategoryIndex = 0;
    private SegmentedControl navSeg, modeSeg;
    private Panel[] pages;
    private bool syncing = false;
    private bool built = false, relayingOut = false;
    private float dpiScale = 1f;
    private readonly ToolTip tip = new ToolTip();
    private readonly Dictionary<string, Font> fontCache = new Dictionary<string, Font>();
    private readonly List<Image> ownedImages = new List<Image>();
    private readonly List<CardModel> allBuiltCards = new List<CardModel>();

    // Page models for responsive layout
    private sealed class CardModel
    {
        public ModernCard Card;
        public int GuideSection = -1;
        public Label GuideLink;
        public readonly List<Func<int, int, int, int>> Rows = new List<Func<int, int, int, int>>();
        public readonly List<Rectangle> LastRowRects = new List<Rectangle>();
        public readonly List<string> LastRowTexts = new List<string>();
        public readonly List<string> ExtraSearchTags = new List<string>();
        public int StudioSubIndex = -1;
        public string PageTag = "";
    }
    private sealed class PageModel
    {
        public Panel Panel;
        public readonly List<Func<int, int, int, int>> Blocks = new List<Func<int, int, int, int>>();
    }
    private PageModel[] pageModels;
    private CardModel[] lastCardsLaidOut = new CardModel[0];
    private Panel hostPanel, bottomBar, headerPanel, footerDivider;
    private Label lblHeaderTitle, lblHeaderSub, lblFooterHint, lblFooterCredit;
    private RoundButton btnGuideTop, btnReset, btnDone;
    private Image iconThumb;

    // Preview state
    private int mode = 0;
    private string curAct = "idle";
    private int curDir8 = 1;
    private double actClock = 0;
    private bool playing = true;
    private double rateMul = 1.0;
    private double previewClock = 0;
    private DateTime lastPrevTick = DateTime.Now;
    private Timer pTimer;
    private int lastShownIdx = -1, lastShownCount = -1;
    private readonly Dictionary<string, Bitmap[]> pCache = new Dictionary<string, Bitmap[]>();
    private string pCacheCoat = "";
    private Bitmap[] yarnImgs = null;

    // Sim state (stage coordinates in fixed 308x212 virtual space)
    private double sx = 154, sy = 104, svx = 0, svy = 0, sh = 0;
    private double sWalkStart = 0, sWalkOff = 0, sRunHold = 0, sIdleClock = 0, sClock = 0, sGaitHz = 1.0;
    private string sCurClip = "idle";
    private double sClipClock = 0;
    private PointF lastMouseInStage = new PointF(-1, -1);
    private DateTime mouseLeaveTime = DateTime.MinValue;
    private float stageK = 1f, stageOX = 0f, stageOY = 0f;
    private Bitmap stageBuffer;
    private int stageBufDpiX = 0, stageBufDpiY = 0;
    private const int VirtW = 308, VirtH = 212;

    // Stage drag interaction state for preview mode 3
    private bool sDragging = false, sAutoDrag = false;
    private double sGrabOffX = 0, sGrabOffY = 0, sMouseStageX = 154, sMouseStageY = 110;
    private double sSwing = 0, sSwingVel = 0, sLift300 = 0, sSquash = 1f, sAutoT = 0, sLastManual = -100;
    private PointF sLastMouseStage = new PointF(154, 110);

    // Local yarn sim state for preview mode 2
    private double ybHomeX = 184, ybHomeY = 172, ybOffX = 0, ybOffY = 0, ybVx = 0, ybVy = 0, ybH = 0, ybVz = 0, ybRoll = 0;
    private double ybPlayTimer = 0, ybNextSwat = 1.2, ybClock = 0;
    private bool ybKickPending = false; private double ybKickTimer = 0, ybKickStr = 1;
    private int ybIdx = 0, ybAlt = 0;
    private readonly PointF[] ybTail = new PointF[14];
    private readonly Random yRng = new Random(42);

    private ModernCard previewCard;
    private StageBox stage;
    private Label lblFrameInfo, lblModeHint, lblActTry, lblDirMid, lblPetHead, lblPetNext;
    private RoundButton bPrevF, bNextF, bDesktopActBtn;
    private FlowLayoutPanel actFlow;
    private Panel petStageCard;
    private PetStatBar psHunger, psEnergy, psMood, psXp;
    private NiceSlider frameSlider;
    private RoundButton btnPlayPause;
    private readonly List<RoundButton> actButtons = new List<RoundButton>();
    private readonly List<KeyValuePair<string, RoundButton>> compassButtons = new List<KeyValuePair<string, RoundButton>>();
    private readonly List<KeyValuePair<double, RoundButton>> speedPills = new List<KeyValuePair<double, RoundButton>>();
    private readonly Dictionary<string, NiceSlider> sliders = new Dictionary<string, NiceSlider>();
    private readonly Dictionary<string, Label> valLabels = new Dictionary<string, Label>();
    private readonly Dictionary<string, ToggleSwitch> checks = new Dictionary<string, ToggleSwitch>();
    private ModernDropdown cbLeftMode;
    private ModernDropdown cbDragRelease;
    private string[] actKeyOrder = new string[0];
    private ModernDropdown cbBioPreset;
    private readonly List<Control> petSubControls = new List<Control>();
    private readonly List<Label> petSubLabels = new List<Label>();
    private readonly Dictionary<Label, Color> petSubLabelOrigColors = new Dictionary<Label, Color>();
    private Label lblPetMasterHint;
    private PetStatBar barHunger, barEnergy, barMood, barXp;
    private RoundButton btnPetStyleApple, btnPetStyleClassic;
    private Label lblBioStatus;
    private double petUiTickClock = 0;
    private SkinCard[] skinCards;
    private ColorSwatch[] colorSwatches;
    private readonly Color[] swatchColors = {
        Color.FromArgb(255,255,255), Color.FromArgb(235,175,44), Color.FromArgb(244,154,193),
        Color.FromArgb(92,203,154), Color.FromArgb(90,169,230), Color.FromArgb(43,43,46)
    };
    private SegmentedControl segScratchMode;
    private SegmentedControl segDotStyle;
    private RoundButton[] speedPresetBtns;
    private RoundButton[] sizePresetBtns;
    private bool lastDotSwatchVisible = true;
    private bool lastCustomCursorVis = false;
    private static readonly double[,] SpeedPresetVals = { { 560, 0.75, 1.7 }, { 1100, 1.0, 1.0 }, { 1750, 1.35, 0.75 } };
    private static readonly int[] SizePresetVals = { 300, 380, 460 };

    public SettingsForm(PetAppContext appCtx)
    {
        app = appCtx;
        AutoScaleMode = AutoScaleMode.None;
        using (Graphics dg = CreateGraphics()) dpiScale = Math.Max(0.75f, dg.DpiX / 96f);
        BackColor = GroundTheme.Ground;
        Font = UiStyle.FBody;
        Text = "Cat Cursor 设置";
        try { Icon = AppIcon.Load(); } catch { }
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;

        Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
        int minOW = Math.Max(880, Math.Min(980, (int)(wa.Width * 0.86)));
        int minOH = Math.Max(560, Math.Min(600, (int)(wa.Height * 0.86)));
        MinimumSize = new Size(minOW, minOH);
        int defOW = Math.Max(minOW, Math.Min(1240, wa.Width - 28));
        int defOH = Math.Max(minOH, Math.Min(880, wa.Height - 16));
        Width = defOW; Height = defOH;
        Location = new Point(wa.Left + Math.Max(0, (wa.Width - Width) / 2), wa.Top + Math.Max(0, (wa.Height - Height) / 2));

        BuildHeader();
        BuildPages();
        BuildPreviewPanel();
        BuildBottomBar();
        previewCard.Borderless = true; previewCard.Title = ""; previewCard.BackColor = GroundTheme.Ground;
        InitV2Features();
        built = true;
        SetPageIndex(0);
        PerformFullRelayout();
        SyncFromApp();
        SetPreviewMode(NaturalPreviewModeFor(categoryIndex >= 0 ? categoryIndex : 0));

        pTimer = new Timer();
        pTimer.Interval = 33;
        pTimer.Tick += OnPreviewTick;
        pTimer.Start();
        lastPrevTick = DateTime.Now;
        Activated += delegate { RefreshControlsLight(); };
        KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.F)
            {
                FocusSearchBox(); e.Handled = true; e.SuppressKeyPress = true; return;
            }
            if (e.KeyCode == Keys.Escape)
            {
                if (HandleSearchEscape()) { e.Handled = true; e.SuppressKeyPress = true; return; }
                Close();
            }
        };
    }

    // ---------------- Helpers ----------------
    private int S(int logicalPx) { return Math.Max(1, logicalPx); }

    private Font SF(float pt, FontStyle style)
    {
        string k = pt.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "|" + ((int)style).ToString();
        Font f;
        if (fontCache.TryGetValue(k, out f)) return f;
        f = new Font("Microsoft YaHei UI", pt, style, GraphicsUnit.Point);
        fontCache[k] = f;
        return f;
    }

    private Label MakeLabel(Control parent, string text, Font font, Color color, int x, int y, int w, int h, ContentAlignment align)
    {
        Label l = new Label();
        l.Text = text; l.Font = font; l.ForeColor = color; l.BackColor = Color.Transparent;
        l.AutoSize = false; l.TextAlign = align;
        l.SetBounds(x, y, w, h);
        parent.Controls.Add(l);
        return l;
    }

    private RoundButton MakeBtn(string text, bool primary, Color customBack, bool useCustom, EventHandler onClick, string tipText)
    {
        RoundButton b = new RoundButton();
        b.Text = text;
        b.Font = SF(9f, FontStyle.Regular);
        b.PrimaryStyle = primary;
        if (useCustom) b.CustomBack = customBack;
        b.TabStop = false;
        if (onClick != null) b.Click += onClick;
        if (!string.IsNullOrEmpty(tipText)) tip.SetToolTip(b, tipText);
        return b;
    }

    private void OpenGuide(int section)
    {
        GuideForm.ShowGuide(this, section);
    }

    private void applyToggle(string key, bool val, bool fallbackApply)
    {
        if (key == "awayEnabled") { app.awayEnabled = val; if (!val) app.awayMode = false; }
        else if (key == "dotEnabled") app.SetDotCursorEnabled(val);
        else if (key == "catVisible") app.SetCatVisibleState(val);
        else if (key == "autoStart") app.SetAutoStartState(val);
        else if (key == "clickPaw") app.clickPawEnabled = val;
        else if (key == "randomTrick") app.randomTrickEnabled = val;
        else if (key == "trickStretch") app.trickStretchEnabled = val;
        else if (key == "trickMeow") app.trickMeowEnabled = val;
        else if (key == "trickRoll") app.trickRollEnabled = val;
        else if (key == "trickBelly") app.trickBellyEnabled = val;
        else if (key == "trickTail") app.trickTailEnabled = val;
        else if (key == "trickEat") app.trickEatEnabled = val;
        else if (key == "trickScratch") app.trickScratchEnabled = val;
        else if (key == "trickLeap") app.trickLeapEnabled = val;
        else if (key == "trickPurr") app.trickPurrEnabled = val;
        else if (key == "trickPounce") app.trickPounceEnabled = val;
        else if (key == "trickFaceWash") app.trickFaceWashEnabled = val;
        else if (key == "trickLoaf") app.trickLoafEnabled = val;
        else if (key == "trickSpin") app.trickSpinEnabled = val;
        else if (key == "trickYawn") app.trickYawnEnabled = val;
        else if (key == "trickBunny") app.trickBunnyEnabled = val;
        else if (key == "sleepEnabled") app.sleepEnabled = val;
        else if (key == "circleEnabled") app.circleEnabled = val;
        else if (key == "dragEnabled") app.dragEnabled = val;
        else if (key == "dragHintCursor") app.dragHintCursor = val;
        else if (key == "petSystemEnabled") app.SetPetSystemEnabled(val);
        else if (key == "bioEnabled") app.bioEnabled = val;
        else if (key == "bioSimTime") app.bioSimTime = val;
        else if (key == "petHudEnabled") app.petHudEnabled = val;
        else if (key == "portalEnabled") app.SetPortalEnabledState(val);
        else if (key == "portalSound") app.SetPortalSoundEnabledState(val);
        else if (key == "soundEnabled") app.soundEnabled = val;
        else if (key == "trigLeftClick") app.trigLeftClick = val;
        else if (key == "trigRightClick") app.trigRightClick = val;
        else if (key == "trigMiddleClick") app.trigMiddleClick = val;
        else if (key == "trigScroll") app.trigScroll = val;
        else if (key == "trigVolume") app.trigVolume = val;
        else if (key == "trigGentleShake") app.trigGentleShake = val;
        else if (key == "trigHardShake") app.trigHardShake = val;
        AfterAnyChange();
        if (key == "dotEnabled" || key == "catVisible") RefreshControlsLight();
        if (key == "petSystemEnabled") { ApplyPetSystemVisuals(); RefreshPetStatsOnly(); LayoutPreviewCard(); if (stage != null) stage.Invalidate(); }
    }

    private string FormatVal(double v, string unit)
    {
        string n = (unit == "s" || unit == "px" || unit == "px/s" || unit == "秒" || unit == "%") ? v.ToString("0.#") : v.ToString("0.00");
        return n + " " + unit;
    }

    private void AfterAnyChange()
    {
        // Debounced single write after edits settle (menu checks refresh on tray menu Opening, not every tick)
        app.RequestSaveSettings();
    }

    // ---------------- Card & Row Builders ----------------
    private CardModel NewCard(string title, int guideSection)
    {
        ModernCard card = new ModernCard();
        card.Title = title;
        card.Borderless = true;
        card.BackColor = GroundTheme.Ground;
        CardModel cm = new CardModel();
        cm.Card = card;
        cm.GuideSection = guideSection;
        allBuiltCards.Add(cm);
        if (guideSection >= 0)
        {
            Label gl = MakeLabel(card, "指南 ›", SF(8.5f, FontStyle.Regular), UiStyle.Muted, 0, 0, 60, 28, ContentAlignment.MiddleRight);
            gl.Cursor = Cursors.Hand;
            int sec = guideSection;
            gl.Click += delegate { OpenGuide(sec); };
            tip.SetToolTip(gl, "打开使用指南查看详细玩法与原理");
            cm.GuideLink = gl;
        }
        return cm;
    }

    private void AddFull(PageModel pm, CardModel cm)
    {
        pm.Panel.Controls.Add(cm.Card);
        pm.Blocks.Add(delegate(int x, int y, int w) { return LayoutCard(cm, x, y, w, 0); });
    }

    private void AddPair(PageModel pm, CardModel a, CardModel b)
    {
        pm.Panel.Controls.Add(a.Card);
        pm.Panel.Controls.Add(b.Card);
        pm.Blocks.Add(delegate(int x, int y, int w)
        {
            int pairMinW = S(590), gap = S(20);
            if (w >= pairMinW)
            {
                int hw = (w - gap) / 2;
                int h1 = LayoutCard(a, x, y, hw, 0);
                int h2 = LayoutCard(b, x + hw + gap, y, w - hw - gap, 0);
                int mh = Math.Max(h1, h2);
                if (h1 < mh) LayoutCard(a, x, y, hw, mh);
                if (h2 < mh) LayoutCard(b, x + hw + gap, y, w - hw - gap, mh);
                return mh;
            }
            int ga = S(16);
            int ha = LayoutCard(a, x, y, w, 0);
            int hb = LayoutCard(b, x, y + ha + ga, w, 0);
            return ha + ga + hb;
        });
    }

    private int LayoutCard(CardModel cm, int x, int y, int w, int minH)
    {
        int padX = cm.Card.Borderless ? S(10) : S(24);
        int topY = cm.Card.ShowTitle ? (cm.Card.Borderless ? S(44) : S(54)) : (cm.Card.Borderless ? S(8) : S(20));
        int bottomPad = cm.Card.Borderless ? S(12) : S(22);
        int gapY = S(12);
        int innerW = Math.Max(80, w - 2 * padX);
        cm.Card.SuspendLayout();
        try
        {
            int cy = topY;
            cm.LastRowRects.Clear();
            cm.LastRowTexts.Clear();
            for (int i = 0; i < cm.Rows.Count; i++)
            {
                int used = cm.Rows[i](padX, cy, innerW);
                cm.LastRowRects.Add(new Rectangle(padX, cy, innerW, Math.Max(1, used)));
                cm.LastRowTexts.Add("");
                cy += used + gapY;
            }
            if (cm.Rows.Count > 0) cy -= gapY;
            int h = Math.Max(minH, cy + bottomPad);
            int dispY = y;
            if (cm.Card.Parent is ScrollableControl) dispY = y + ((ScrollableControl)cm.Card.Parent).AutoScrollPosition.Y;
            cm.Card.SetBounds(x, dispY, w, h);
            if (cm.GuideLink != null)
            {
                cm.GuideLink.SetBounds(Math.Max(padX, w - padX - S(60)), S(10), S(60), S(26));
                cm.GuideLink.Visible = (cm.GuideSection >= 0 && w >= S(120));
            }
            return h;
        }
        finally
        {
            cm.Card.ResumeLayout(false);
        }
    }

    private void EnsureCardRowTexts(CardModel cm)
    {
        if (cm == null || cm.Card == null) return;
        while (cm.LastRowTexts.Count < cm.LastRowRects.Count) cm.LastRowTexts.Add("");
        for (int i = 0; i < cm.LastRowRects.Count; i++)
        {
            Rectangle r = cm.LastRowRects[i];
            cm.LastRowTexts[i] = CollectRowText(cm.Card, r.X, r.Y, r.Width, r.Height);
        }
    }
    private string CollectRowText(Control card, int x, int y, int w, int h)
    {
        Rectangle r = new Rectangle(x - 2, y - 2, w + 4, Math.Max(4, h) + 4);
        StringBuilder sb = new StringBuilder();
        CollectRowTextRec(card, r, 0, 0, sb);
        return sb.ToString();
    }

    private void CollectRowTextRec(Control parent, Rectangle r, int ox, int oy, StringBuilder sb)
    {
        foreach (Control c in parent.Controls)
        {
            Rectangle abs = new Rectangle(ox + c.Left, oy + c.Top, c.Width, c.Height);
            if (c.Visible && !string.IsNullOrEmpty(c.Text) && !(c is Label && c.Text == "指南 ›") && Rectangle.Intersect(abs, r).Height >= 4)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(c.Text);
            }
            if (c.Controls.Count > 0) CollectRowTextRec(c, r, abs.X, abs.Y, sb);
        }
    }

    private void AddToggleTo(CardModel cm, string key, string text, string tipText, bool fallbackApply)
    {
        Label l = MakeLabel(cm.Card, text, SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 100, 34, ContentAlignment.MiddleLeft);
        ToggleSwitch t = new ToggleSwitch();
        cm.Card.Controls.Add(t);
        t.CheckedChanged += delegate { if (!syncing) applyToggle(key, t.Checked, fallbackApply); };
        checks[key] = t;
        if (!string.IsNullOrEmpty(tipText)) { tip.SetToolTip(l, tipText); tip.SetToolTip(t, tipText); }
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            l.SetBounds(x, y, Math.Max(40, w - S(54)), S(34));
            t.SetBounds(x + w - S(40), y + (S(34) - S(22)) / 2, S(40), S(22));
            return S(34);
        });
    }

    private void AddTogglePairTo(CardModel cm, string k1, string t1, string tip1, string k2, string t2, string tip2)
    {
        Label l1 = MakeLabel(cm.Card, t1, SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 100, 34, ContentAlignment.MiddleLeft);
        Label l2 = MakeLabel(cm.Card, t2, SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 100, 34, ContentAlignment.MiddleLeft);
        ToggleSwitch s1 = new ToggleSwitch(), s2 = new ToggleSwitch();
        cm.Card.Controls.Add(s1); cm.Card.Controls.Add(s2);
        s1.CheckedChanged += delegate { if (!syncing) applyToggle(k1, s1.Checked, false); };
        s2.CheckedChanged += delegate { if (!syncing) applyToggle(k2, s2.Checked, false); };
        checks[k1] = s1; checks[k2] = s2;
        tip.SetToolTip(l1, tip1); tip.SetToolTip(s1, tip1);
        tip.SetToolTip(l2, tip2); tip.SetToolTip(s2, tip2);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            int needW = TextRenderer.MeasureText(t1, l1.Font).Width + TextRenderer.MeasureText(t2, l2.Font).Width + S(160);
            if (w >= Math.Max(S(300), needW))
            {
                int cw = (w - S(20)) / 2;
                l1.SetBounds(x, y, cw - S(46), S(34)); s1.SetBounds(x + cw - S(40), y + S(6), S(40), S(22));
                int x2 = x + cw + S(20);
                l2.SetBounds(x2, y, cw - S(46), S(34)); s2.SetBounds(x2 + cw - S(40), y + S(6), S(40), S(22));
                return S(34);
            }
            l1.SetBounds(x, y, w - S(48), S(34)); s1.SetBounds(x + w - S(40), y + S(6), S(40), S(22));
            l2.SetBounds(x, y + S(38), w - S(48), S(34)); s2.SetBounds(x + w - S(40), y + S(44), S(40), S(22));
            return S(72);
        });
    }

    private sealed class SliderGroup
    {
        public Label Lbl, Val;
        public NiceSlider Sld;
    }

    private SliderGroup MakeSliderGroup(Control parent, string key, string title, int min, int max, string unit, double div, Action<double> apply, string tipText)
    {
        SliderGroup sg = new SliderGroup();
        sg.Lbl = MakeLabel(parent, title, SF(9f, FontStyle.Regular), UiStyle.Ink, 0, 0, 100, 26, ContentAlignment.MiddleLeft);
        sg.Val = MakeLabel(parent, "", SF(8.5f, FontStyle.Bold), UiStyle.AccentText, 0, 0, 120, 26, ContentAlignment.MiddleRight);
        NiceSlider s = new NiceSlider();
        s.Minimum = min; s.Maximum = max;
        parent.Controls.Add(s);
        sg.Sld = s;
        sliders[key] = s;
        valLabels[key] = sg.Val;
        s.ValueChanged += delegate
        {
            int sv = s.Value;
            double dv = sv / div;
            sg.Val.Text = (key == "bioSimHour" || key == "bioWakeHour" || key == "bioSleepHour") ? BioPet.FormatHour(dv) : FormatVal(dv, unit);
            if (!syncing) { apply(dv); AfterAnyChange(); SyncPresetHighlights(); }
        };
        if (!string.IsNullOrEmpty(tipText))
        {
            tip.SetToolTip(sg.Lbl, tipText);
            tip.SetToolTip(s, tipText);
            tip.SetToolTip(sg.Val, tipText);
        }
        return sg;
    }

    private void PlaceSlider(SliderGroup sg, int x, int y, int w)
    {
        int vw = Math.Min(124, Math.Max(100, w / 3));
        sg.Lbl.SetBounds(x, y, Math.Max(40, w - vw - 8), 26);
        sg.Val.SetBounds(x + w - vw, y, vw, 26);
        sg.Sld.SetBounds(x, y + 30, w, 26);
    }

    private void AddSliderTo(CardModel cm, string key, string title, int min, int max, string unit, double div, Action<double> apply, string tipText)
    {
        SliderGroup sg = MakeSliderGroup(cm.Card, key, title, min, max, unit, div, apply, tipText);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            PlaceSlider(sg, x, y, w);
            return S(56);
        });
    }

    private void AddDualSliderTo(CardModel cm, string k1, string t1, int min1, int max1, string u1, double d1, Action<double> a1, string tip1,
        string k2, string t2, int min2, int max2, string u2, double d2, Action<double> a2, string tip2)
    {
        SliderGroup g1 = MakeSliderGroup(cm.Card, k1, t1, min1, max1, u1, d1, a1, tip1);
        SliderGroup g2 = MakeSliderGroup(cm.Card, k2, t2, min2, max2, u2, d2, a2, tip2);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            if (w >= S(470))
            {
                int cw = (w - S(24)) / 2;
                PlaceSlider(g1, x, y, cw);
                PlaceSlider(g2, x + cw + S(24), y, w - cw - S(24));
                return S(56);
            }
            PlaceSlider(g1, x, y, w);
            PlaceSlider(g2, x, y + S(66), w);
            return S(122);
        });
    }

    private void AddDropdownRowTo(CardModel cm, string label, ModernDropdown dd)
    {
        Label l = MakeLabel(cm.Card, label, SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 200, 32, ContentAlignment.MiddleLeft);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            int dw = Math.Min(w, S(240));
            if (w >= S(380))
            {
                l.SetBounds(x, y, w - dw - S(14), S(32));
                dd.SetBounds(x + w - dw, y, dw, S(32));
                return S(32);
            }
            l.SetBounds(x, y, w, S(26));
            dd.SetBounds(x, y + S(28), dw, S(32));
            return S(60);
        });
    }

    private void AddButtonsRowTo(CardModel cm, int btnH, params RoundButton[] btns)
    {
        foreach (RoundButton b in btns) cm.Card.Controls.Add(b);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            int n = btns.Length;
            int gap = S(12);
            int bw = (w - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                int bx = (i == n - 1) ? x + i * (bw + gap) : x + i * (bw + gap);
                int bwd = (i == n - 1) ? (x + w - bx) : bw;
                btns[i].SetBounds(bx, y, bwd, S(btnH));
            }
            return S(btnH);
        });
    }

    private void AddLabelButtonsRowTo(CardModel cm, string label, RoundButton b1, RoundButton b2)
    {
        Label l = MakeLabel(cm.Card, label, SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 160, 34, ContentAlignment.MiddleLeft);
        cm.Card.Controls.Add(b1); cm.Card.Controls.Add(b2);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            if (w >= S(420))
            {
                int lw = S(110);
                int rem = w - lw - S(10);
                int bw = (rem - S(10)) / 2;
                l.SetBounds(x, y, lw, S(34));
                b1.SetBounds(x + lw + S(10), y, bw, S(34));
                b2.SetBounds(x + lw + S(20) + bw, y, x + w - (x + lw + S(20) + bw), S(34));
                return S(34);
            }
            l.SetBounds(x, y, w, S(26));
            int bw2 = (w - S(10)) / 2;
            b1.SetBounds(x, y + S(30), bw2, S(34));
            b2.SetBounds(x + bw2 + S(10), y + S(30), w - bw2 - S(10), S(34));
            return S(64);
        });
    }

    private sealed class TileSpec
    {
        public ModernCard Box;
        public string Title, Sub, PreviewClip;
        public bool HasToggle;
        public string ToggleKey;
    }

    private void AddTileGridTo(CardModel cm, List<TileSpec> specs, bool classicStyle)
    {
        foreach (TileSpec ts in specs)
        {
            ts.Box = new ModernCard();
            ts.Box.Title = "";
            cm.Card.Controls.Add(ts.Box);
            Label lt = MakeLabel(ts.Box, ts.Title, SF(9.5f, FontStyle.Bold), UiStyle.Ink, 0, 0, 100, 24, ContentAlignment.MiddleLeft);
            Label ls = MakeLabel(ts.Box, ts.Sub, SF(8f, FontStyle.Regular), UiStyle.Muted, 0, 0, 100, 20, ContentAlignment.MiddleLeft);
            ToggleSwitch tg = null;
            if (ts.HasToggle)
            {
                tg = new ToggleSwitch();
                ts.Box.Controls.Add(tg);
                string tk = ts.ToggleKey;
                tg.CheckedChanged += delegate { if (!syncing) applyToggle(tk, tg.Checked, false); };
                checks[tk] = tg;
            }
            string clipKey = ts.PreviewClip;
            RoundButton bp = MakeBtn(classicStyle ? "预览一下" : "预览", false, UiStyle.TonalBg, false, delegate { SelectActionPreview(clipKey); }, "在预览一下舞台循环播放");
            RoundButton bd = MakeBtn("桌面演示", false, UiStyle.AccentSoft, true, delegate { app.RequestDesktopClipPublic(clipKey); }, "让桌面上的小猫立刻演一下");
            ts.Box.Controls.Add(bp); ts.Box.Controls.Add(bd);
            ts.Box.Tag = new object[] { lt, ls, tg, bp, bd };
        }
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            int cols = (w >= S(590) && specs.Count > 4) ? 3 : ((w >= S(400) || specs.Count <= 4 && w >= S(340)) ? 2 : 1);
            if (specs.Count <= 4 && w < S(340)) cols = 1;
            int rows = (specs.Count + cols - 1) / cols;
            int gap = S(14);
            int tileH = S(112);
            int tw = (w - gap * (cols - 1)) / cols;
            for (int i = 0; i < specs.Count; i++)
            {
                int r = i / cols, c = i % cols;
                TileSpec ts = specs[i];
                int tx = x + c * (tw + gap);
                int ty = y + r * (tileH + S(12));
                ts.Box.SetBounds(tx, ty, tw, tileH);
                object[] parts = (object[])ts.Box.Tag;
                Label lt = (Label)parts[0];
                Label ls = (Label)parts[1];
                ToggleSwitch tg = (ToggleSwitch)parts[2];
                RoundButton bp = (RoundButton)parts[3];
                RoundButton bd = (RoundButton)parts[4];
                int tp = S(12);
                lt.SetBounds(tp, S(10), tw - 2 * tp - (tg != null ? S(44) : 0), S(24));
                if (tg != null) tg.SetBounds(tw - tp - S(38), S(11), S(38), S(21));
                ls.SetBounds(tp, S(34), tw - 2 * tp, S(20));
                int bw = (tw - 2 * tp - S(10)) / 2;
                bp.SetBounds(tp, S(68), bw, S(32));
                bd.SetBounds(tw - tp - bw, S(68), bw, S(32));
            }
            return rows * tileH + (rows - 1) * S(12);
        });
    }

    // ---------------- Header & Bottom ----------------
    private void BuildHeader()
    {
        headerPanel = new Panel();
        headerPanel.BackColor = GroundTheme.Ground;
        Controls.Add(headerPanel);

        iconThumb = MakeCatThumb("white", 64);
        ownedImages.Add(iconThumb);
        PictureBox pic = new PictureBox();
        pic.Image = iconThumb; pic.SizeMode = PictureBoxSizeMode.Zoom;
        pic.BackColor = Color.Transparent;
        pic.Tag = "headerIcon";
        headerPanel.Controls.Add(pic);

        lblHeaderTitle = MakeLabel(headerPanel, "Cat Cursor", SF(14f, FontStyle.Bold), UiStyle.Ink, 0, 0, 300, 32, ContentAlignment.MiddleLeft);
        lblHeaderSub = MakeLabel(headerPanel, "实时生效 · 自动保存", SF(8.5f, FontStyle.Regular), UiStyle.Muted, 0, 0, 300, 24, ContentAlignment.MiddleLeft);

        btnGuideTop = MakeBtn("使用指南", false, UiStyle.AccentSoft, true, delegate { OpenGuide(CurrentPageGuideSection()); }, "查看快捷键、彩蛋与联动玩法完整指南");
        btnGuideTop.Font = SF(9f, FontStyle.Regular);
            btnGuideTop.CustomBack = Color.FromArgb(246, 246, 244);
        btnGuideTop.Font = SF(9f, FontStyle.Regular);
            btnGuideTop.CustomBack = Color.FromArgb(246, 246, 244);
        headerPanel.Controls.Add(btnGuideTop);

        navSeg = new SegmentedControl(new string[] { "手感", "外观", "动作习惯", "动作库", "毛线球", "拖拽", "电子宠物" });
        navSeg.Font = SF(9f, FontStyle.Regular);
        navSeg.SelectedIndexChanged += delegate { if (!syncing) SetPageIndex(navSeg.SelectedIndex); };
        headerPanel.Controls.Add(navSeg);

        ballMenuBtn = new YarnBallButton();
        ballMenuBtn.SetYarnDir(Path.Combine(app.framesDir, "common"));
        ballMenuBtn.OpenState = false;
        tip.SetToolTip(ballMenuBtn, "毛线球目录：点开或收起左侧设置门类");
        ballMenuBtn.Click += delegate { ToggleDirRail(); };
        headerPanel.Controls.Add(ballMenuBtn);
    }

    private int CurrentPageGuideSection()
    {
        int idx = categoryIndex >= 0 ? categoryIndex : 0;
        switch (idx)
        {
            case 0: return 0;
            case 1: return 4;
            case 2: return 1;
            case 3: return 2;
            case 4: return 5;
            case 5: return 6;
        }
        return 0;
    }

    private void BuildBottomBar()
    {
        bottomBar = new Panel();
        bottomBar.BackColor = UiStyle.WindowBg;
        Controls.Add(bottomBar);
        footerDivider = new Panel();
        footerDivider.BackColor = UiStyle.Line;
        bottomBar.Controls.Add(footerDivider);

        lblFooterHint = MakeLabel(bottomBar, "改动立即生效 · 灵感来源 Bitan Paul", SF(8f, FontStyle.Regular), UiStyle.Muted, 0, 0, 200, 28, ContentAlignment.MiddleLeft);
        lblFooterCredit = MakeLabel(bottomBar, "", SF(8f, FontStyle.Regular), UiStyle.Muted, 0, 0, 10, 28, ContentAlignment.MiddleLeft);
        lblFooterCredit.Visible = false;

        btnReset = MakeBtn("恢复默认", false, UiStyle.TonalBg, false, delegate
        {
            DialogResult dr = MessageBox.Show("确定把所有参数恢复为默认设置吗？", "恢复默认", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
            if (dr == DialogResult.OK)
            {
                app.ResetAllToDefaults();
                SyncFromApp();
            }
        }, "将所有滑块、开关与风格恢复默认");
        btnDone = MakeBtn("完成", true, UiStyle.DarkBtn, false, delegate { Close(); }, "");
        btnDone.Font = SF(9f, FontStyle.Bold);
        bottomBar.Controls.Add(btnReset);
        bottomBar.Controls.Add(btnDone);
    }

    internal static readonly string[] CategoryTitles = { "手感与互动", "外观与光标", "动作库", "玩具与拖拽", "电子宠物", "自定义工坊" };
    internal static readonly string[] CategorySubs = { "速度 / 躲避 / 拍爪", "毛色 / 大小 / 鼠标", "萌宠动作 / 我的动作", "毛线球 / 抓头拎起", "养成 / 生物钟作息", "光标·配音·动作·皮肤" };

    private void BuildPages()
    {
        hostPanel = new Panel();
        hostPanel.BackColor = GroundTheme.Ground;
        Controls.Add(hostPanel);

        pages = new Panel[6];
        pageModels = new PageModel[6];
        for (int i = 0; i < 6; i++)
        {
            Panel p = new Panel();
            p.BackColor = GroundTheme.Ground;
            p.AutoScroll = true;
            p.AutoScrollMargin = new Size(0, S(20));
            p.Visible = false;
            p.Padding = new Padding(0);
            hostPanel.Controls.Add(p);
            pages[i] = p;
            pageModels[i] = new PageModel();
            pageModels[i].Panel = p;
        }

        // Run legacy page builders on detached temporary PageModels so all bindings (sliders/checks/dicts/events) execute untouched.
        PageModel[] tmp = new PageModel[7];
        for (int i = 0; i < 7; i++) { tmp[i] = new PageModel(); tmp[i].Panel = new Panel(); }
        BuildSpeedPage(tmp[0]);
        BuildLookPage(tmp[1]);
        BuildActionPage(tmp[2]);
        BuildFunActionPage(tmp[3]);
        BuildYarnPage(tmp[4]);
        BuildDragPage(tmp[5]);
        BuildBioPetPage(tmp[6]);

        // Collect CardModel instances directly by walking each temp Panel's Controls in layout order
        Dictionary<string, CardModel> byTitle = new Dictionary<string, CardModel>();
        CardModel dockCard = null;
        for (int ti = 0; ti < 7; ti++)
        {
            List<CardModel> cardsInTmp = FindCardsInOrder(tmp[ti].Panel);
            foreach (CardModel cm in cardsInTmp)
            {
                string t = cm.Card.Title ?? "";
                if (t.Length == 0) { dockCard = cm; continue; }
                if (!byTitle.ContainsKey(t)) byTitle[t] = cm;
            }
        }
        Func<string, CardModel> find = delegate(string t) { CardModel r; return byTitle.TryGetValue(t, out r) ? r : null; };

        HashSet<CardModel> placed = new HashSet<CardModel>();
        Action<int, CardModel> full = delegate(int pi, CardModel cm)
        {
            if (cm == null) return;
            placed.Add(cm);
            PlaceCardOnTarget(pageModels[pi], cm, true, pi.ToString(), -1);
        };
        Action<int, CardModel, CardModel> pair = delegate(int pi, CardModel a, CardModel b)
        {
            if (a == null && b == null) return;
            if (a != null) { placed.Add(a); cmSetTag(a, pi.ToString(), -1); }
            if (b != null) { placed.Add(b); cmSetTag(b, pi.ToString(), -1); }
            PlacePairOnTarget(pageModels[pi], a, b, pi.ToString());
        };

        // 0 手感与互动
        pair(0, find("跟手手感"), find("打字躲避"));
        full(0, find("原版触发"));
        full(0, find("摇晃与左键"));

        // 1 外观与光标 (with quick custom model card inserted before desktop visibility)
        full(1, find("皮肤与大小"));
        pair(1, find("系统光标"), find("传送门换肤彩蛋"));
        CardModel quickModelCard = BuildModelQuickCard();
        quickModelCard.ExtraSearchTags.Add("皮肤包 外观包 自定义模型 换肤 导入模型");
        full(1, quickModelCard);
        placed.Add(quickModelCard);
        full(1, find("桌面显示"));

        // 2 动作库
        full(2, dockCard);
        if (dockCard != null) dockCard.ExtraSearchTags.Add("官网原版 十一个动作 动作图鉴 摸头 甩尾 跳跃 拍爪");
        CardModel quickActCard = BuildActionQuickCard();
        quickActCard.ExtraSearchTags.Add("我的动作 自定义动作 点播 快捷键动作");
        full(2, quickActCard);
        placed.Add(quickActCard);
        full(2, find("动作节奏与待机"));
        full(2, find("点击与随机小动作"));
        full(2, find("经典萌宠动作"));
        full(2, find("萌宠动作库"));
        full(2, find("随机池与触发参数"));

        // 3 玩具与拖拽
        pair(3, find("快捷键与拍球节奏"), find("一句话速览"));
        pair(3, find("抓起与松手"), find("马上体验"));

        // 4 电子宠物 (identical layout to legacy page 6)
        CardModel pc0 = find("宠物功能"), pc1 = find("作息与风格"), pc2 = find("模拟时钟试玩"), pc3 = find("养成与状态");
        full(4, pc0);
        full(4, pc1);
        pair(4, pc2, pc3);

        // 5 自定义工坊 (4 sub-pages built by SettingsForm.Studio.cs)
        BuildStudioPage(pageModels[5]);
        foreach (CardModel cm in studioAllCards) { placed.Add(cm); cm.PageTag = "5"; }

        // Safety net: any built-in card missed above still lands on its natural category so nothing is ever lost.
        int[] naturalPage = { 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 2, 3, 4, 4, 5, 5, 5 };
        foreach (CardModel cm in allBuiltCards)
        {
            if (placed.Contains(cm)) continue;
            full(0, cm); // fallback to page 0; log for diagnosis
        }

        TagCardsForSearch();

        // Dispose temporary empty panels (all child cards have been re-parented to real pages)
        for (int i = 0; i < 7; i++) { try { tmp[i].Panel.Dispose(); } catch { } }

        dirRail = null; // replaced by persistent left CategoryNavRail (created in InitV2Features)
        foreach (Panel pg in pages) pg.Visible = false;
        hostPanel.Visible = false;
        categoryIndex = 0;
    }

    private static void cmSetTag(CardModel cm, string pageTag, int sub) { cm.PageTag = pageTag; cm.StudioSubIndex = sub; }

    private void PlaceCardOnTarget(PageModel target, CardModel cm, bool full, string pageTag, int subIdx)
    {
        cm.PageTag = pageTag;
        cm.StudioSubIndex = subIdx;
        if (cm.Card.Parent != target.Panel) target.Panel.Controls.Add(cm.Card);
        target.Blocks.Add(delegate(int x, int y, int w) { return LayoutCard(cm, x, y, w, 0); });
    }

    private void PlacePairOnTarget(PageModel target, CardModel a, CardModel b, string pageTag)
    {
        if (a != null) { if (a.Card.Parent != target.Panel) target.Panel.Controls.Add(a.Card); cmSetTag(a, pageTag, -1); }
        if (b != null) { if (b.Card.Parent != target.Panel) target.Panel.Controls.Add(b.Card); cmSetTag(b, pageTag, -1); }
        if (a == null) { PlaceCardOnTarget(target, b, true, pageTag, -1); return; }
        if (b == null) { PlaceCardOnTarget(target, a, true, pageTag, -1); return; }
        target.Blocks.Add(delegate(int x, int y, int w)
        {
            int pairMinW = S(590), gap = S(20);
            if (w >= pairMinW)
            {
                int hw = (w - gap) / 2;
                int h1 = LayoutCard(a, x, y, hw, 0);
                int h2 = LayoutCard(b, x + hw + gap, y, w - hw - gap, 0);
                int mh = Math.Max(h1, h2);
                if (h1 < mh) LayoutCard(a, x, y, hw, mh);
                if (h2 < mh) LayoutCard(b, x + hw + gap, y, w - hw - gap, mh);
                return mh;
            }
            int ga = S(16);
            int ha = LayoutCard(a, x, y, w, 0);
            int hb = LayoutCard(b, x, y + ha + ga, w, 0);
            return ha + ga + hb;
        });
    }

    private List<CardModel> FindCardsInOrder(Control root)
    {
        List<Control> stack = new List<Control>();
        foreach (Control c in root.Controls) stack.Add(c);
        List<CardModel> outp = new List<CardModel>();
        for (int i = 0; i < stack.Count; i++)
        {
            ModernCard mc = stack[i] as ModernCard;
            if (mc != null)
            {
                foreach (CardModel cm in allBuiltCards) if (object.ReferenceEquals(cm.Card, mc)) { outp.Add(cm); break; }
            }
        }
        return outp;
    }

    private void TagCardsForSearch()
    {
        AddTagsToCard("打字躲避", "躲 藏起来 打字 键盘 避开 看不见 走开");
        AddTagsToCard("系统光标", "猫爪 鼠标 指针 光标 箭头 自定义光标 导入光标");
        AddTagsToCard("跟手手感", "速度 反应 跟手 灵敏度 慢 快 惯性 奔跑");
        AddTagsToCard("传送门换肤彩蛋", "老吴 配音 叫声 声音 换肤 彩蛋 传送门");
        AddTagsToCard("动作节奏与待机", "速度 节奏 快 慢 坐下 躺下 待机 卖萌间隔");
        AddTagsToCard("点击与随机小动作", "拍爪 点击 鼠标 声音 音效 喵叫 呼噜 睡觉");
        AddTagsToCard("原版触发", "拍爪 滚轮 音量 声音 音效 喵叫 左键 右键 中键 鼠标");
        AddTagsToCard("摇晃与左键", "摇晃 甩 摔倒 呼噜 左键 拍爪");
        AddTagsToCard("快捷键与拍球节奏", "毛线球 放球 快捷键 Ctrl 拍球 球");
        AddTagsToCard("抓起与松手", "抓头 拎起 拖拽 提起来 松手 手掌");
        AddTagsToCard("随机池与触发参数", "卖萌 随机 打滚 甩尾 摸肚 干饭 概率 远跳");
    }

    private void AddTagsToCard(string title, string tags)
    {
        foreach (CardModel cm in allBuiltCards) if (cm.Card.Title == title) cm.ExtraSearchTags.Add(tags);
    }

    public void SetPageIndex(int idx)
    {
        if (pages == null || idx < -1 || idx >= pages.Length) return;
        if (idx >= 0) lastCategoryIndex = idx;
        categoryIndex = idx;
        if (navRail != null && idx >= 0)
        {
            navRail.SetSelectedSilent(idx);
        }
        if (ballMenuBtn != null) ballMenuBtn.OpenState = false;
        if (navSeg != null && navSeg.SelectedIndex != idx)
        {
            syncing = true;
            navSeg.SelectedIndex = idx;
            syncing = false;
        }
        RefreshStudioQuickControls();
        PerformFullRelayout();
        RefreshPreviewVisibility();
    }

    private void RefreshPreviewVisibility()
    {
        // Keep action chip strip aligned with current preview mode (existing LayoutPreviewCard handles details)
        if (stage != null) stage.Invalidate();
    }

    private void ToggleDirRail()
    {
        // Legacy ball button now toggles pure preview stage vs category view (or focuses search if search overlay active)
        if (categoryIndex < 0) SetPageIndex(Math.Max(0, lastCategoryIndex));
        else { lastCategoryIndex = categoryIndex; categoryIndex = -1; PerformFullRelayout(); }
    }

    private void OnRailItemClicked(int idx)
    {
        if (idx < 0) return;
        if (idx == 5) { SetPageIndex(5); SetPreviewMode(0); return; }
        SetPageIndex(idx);
        SetPreviewMode(NaturalPreviewModeFor(idx));
    }

    private int NaturalPreviewModeFor(int catIdx)
    {
        switch (catIdx)
        {
            case 0: return 1; // 手感互动 -> 跟手预览
            case 1: return 0; // 外观光标 -> 动作展示
            case 2: return 0; // 动作库
            case 3: return 2; // 玩具拖拽 -> 毛线球预览
            case 4: return 4; // 电子宠物
            default: return 0;
        }
    }

    internal void TestSetPurePreview(bool purePreviewMode)
    {
        SetPageIndex(purePreviewMode ? -1 : Math.Max(0, lastCategoryIndex));
        Refresh();
    }

    private void OnOrigDockClicked(string mid)
    {
        string clip = "idle";
        foreach (OriginalMovesDock.MoveItem mi in OriginalMovesDock.Moves)
            if (mi.Id == mid) { clip = mi.Clip; break; }
        SelectActionPreview(clip);
        if (curAct != clip) curAct = clip;
        actClock = 0; playing = true; UpdatePlayBtn();
        if (stage != null) stage.Invalidate();
        try { app.ExecuteOrigMoveDesktop(mid); } catch { }
    }

    // ---------------- Pages (concise <=10-char labels; details in Guide & tooltips) ----------------
    private void BuildSpeedPage(PageModel pm)
    {
        CardModel c1 = NewCard("跟手手感", 0);
        double[,] vals = SpeedPresetVals;
        string[] pNames = { "慢速优雅", "默认手感", "疾风灵敏" };
        RoundButton[] pBtns = new RoundButton[3];
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            pBtns[i] = MakeBtn(pNames[i], false, UiStyle.AccentSoft, false, delegate
            {
                app.maxSpeedBase = vals[k, 0]; app.followGainScale = vals[k, 1]; app.smoothTauScale = vals[k, 2];
                AfterAnyChange(); RefreshPresetSlidersUI(); SyncPresetHighlights();
            }, "一键应用手感预设（选中项黑底高亮；手动调滑块偏离预设后自动取消高亮）");
        }
        speedPresetBtns = pBtns;
        AddButtonsRowTo(c1, 34, pBtns);
        AddSliderTo(c1, "maxSpeed", "最大速度", 200, 2400, "px/s", 1, delegate(double v) { app.maxSpeedBase = v; }, "追赶鼠标的最高速度上限：调低更从容，调高更敏捷");
        AddSliderTo(c1, "gainScale", "跟手灵敏度", 30, 250, "×", 100, delegate(double v) { app.followGainScale = v; }, "反应快慢：数值越大越紧贴鼠标，越小越松弛");
        AddSliderTo(c1, "smoothTau", "加减速柔和", 50, 300, "×", 100, delegate(double v) { app.smoothTauScale = v; }, "加减速惯性：越大越顺滑不急冲，越小越干脆");
        AddSliderTo(c1, "runSpeed", "奔跑触发", 250, 1200, "px/s", 1, delegate(double v) { app.runTriggerSpeed = v; }, "移动速度超过此值时，从走路切换为奔跑姿态");

        CardModel c2 = NewCard("打字躲避", 0);
        AddToggleTo(c2, "awayEnabled", "打字自动躲开", "敲键盘时自动躲去屏幕底角自娱自乐，点鼠标或停打一会儿后回来", true);
        AddDualSliderTo(c2, "awaySpeed", "躲避速度", 150, 900, "px/s", 1, delegate(double v) { app.awaySpeedBase = v; }, "躲去屏幕底角时跑过去的速度",
            "awayReturnSec", "返回等待", 10, 80, "s", 10, delegate(double v) { app.awayReturnSec = v; }, "停打后等待多少秒自动跑回鼠标身边");
    
        AddPair(pm, c1, c2);
    }

    private void RefreshPresetSlidersUI()
    {
        SetSliderAndLabel("maxSpeed", (int)app.maxSpeedBase, "px/s", 1);
        SetSliderAndLabel("gainScale", (int)Math.Round(app.followGainScale * 100), "×", 100);
        SetSliderAndLabel("smoothTau", (int)Math.Round(app.smoothTauScale * 100), "×", 100);
    }

    private void SyncPresetHighlights()
    {
        if (speedPresetBtns != null)
        {
            int match = -1;
            for (int i = 0; i < SpeedPresetVals.GetLength(0); i++)
            {
                if (Math.Abs(app.maxSpeedBase - SpeedPresetVals[i, 0]) < 0.51 &&
                    Math.Abs(app.followGainScale - SpeedPresetVals[i, 1]) < 0.005 &&
                    Math.Abs(app.smoothTauScale - SpeedPresetVals[i, 2]) < 0.005)
                {
                    match = i; break;
                }
            }
            for (int i = 0; i < speedPresetBtns.Length; i++)
                if (speedPresetBtns[i] != null) speedPresetBtns[i].PrimaryStyle = (i == match);
        }
        if (sizePresetBtns != null)
        {
            for (int i = 0; i < sizePresetBtns.Length; i++)
                if (sizePresetBtns[i] != null) sizePresetBtns[i].PrimaryStyle = (app.petCanvasPx == SizePresetVals[i]);
        }
    }

    private void BuildLookPage(PageModel pm)
    {
        CardModel c1 = NewCard("皮肤与大小", 4);
        string[] keys = { "white", "black", "orange" };
        string[] names = { "白猫", "黑猫", "橘猫" };
        string[] descs = { "清爽软萌", "酷黑反差", "暖橘治愈" };
        skinCards = new SkinCard[3];
        for (int i = 0; i < 3; i++)
        {
            Image th = MakeCatThumb(keys[i], 64);
            ownedImages.Add(th);
            SkinCard sc = new SkinCard(keys[i], names[i], descs[i], th);
            string kk = keys[i];
            sc.CardClick += delegate
            {
                app.RequestCoatChangePublic(kk);
                AfterAnyChange();
                RefreshControlsLight();
            };
            tip.SetToolTip(sc, app.portalEnabled ? "从传送门换新猫替换（开启彩蛋）" : "直接切换皮肤颜色");
            c1.Card.Controls.Add(sc);
            skinCards[i] = sc;
        }
        c1.Rows.Add(delegate(int x, int y, int w)
        {
            int gap = S(12);
            int cw = (w - 2 * gap) / 3;
            for (int i = 0; i < 3; i++) skinCards[i].SetBounds(x + i * (cw + gap), y, cw, S(80));
            return S(80);
        });
        AddSliderTo(c1, "petSize", "小猫大小", 200, 520, "px", 1, delegate(double v) { app.SetPetCanvasPxDeferred((int)v); }, "自由拖动滑块精细调节小猫显示尺寸");
        RoundButton p1 = MakeBtn("迷你 300", false, UiStyle.TonalBg, false, delegate { app.SetPetCanvasPx(300); SetSliderAndLabel("petSize", 300, "px", 1); AfterAnyChange(); SyncPresetHighlights(); }, "300 px 小巧尺寸");
        RoundButton p2 = MakeBtn("推荐 380", false, UiStyle.TonalBg, false, delegate { app.SetPetCanvasPx(380); SetSliderAndLabel("petSize", 380, "px", 1); AfterAnyChange(); SyncPresetHighlights(); }, "380 px 推荐尺寸");
        RoundButton p3 = MakeBtn("原版 460", false, UiStyle.TonalBg, false, delegate { app.SetPetCanvasPx(460); SetSliderAndLabel("petSize", 460, "px", 1); AfterAnyChange(); SyncPresetHighlights(); }, "460 px 原版展示尺寸");
        sizePresetBtns = new RoundButton[] { p1, p2, p3 };
        AddButtonsRowTo(c1, 34, p1, p2, p3);

        CardModel c2 = NewCard("传送门换肤彩蛋", 4);
        AddToggleTo(c2, "portalEnabled", "传送门出场", "换肤时从传送门走出新猫，与旧猫打架后再离开", false);
        AddToggleTo(c2, "portalSound", "老吴音效", "播放“老吴老吴老吴”猫叫对骂与传送门音效", false);
        RoundButton bDemoPortal = MakeBtn("演示换肤彩蛋", true, UiStyle.Accent, true, delegate
        {
            string next = app.coat == "white" ? "orange" : (app.coat == "orange" ? "black" : "white");
            app.RequestCoatChangePublic(next);
        }, "在桌面上立刻演示一场完整的传送门换肤彩蛋");
        RoundButton bBark = MakeBtn("试听老吴", false, UiStyle.TonalBg, false, delegate { app.PlayLaowuPreviewPublic(); }, "单独试听一声素材猫叫（不影响桌面小猫）");
        AddButtonsRowTo(c2, 36, bDemoPortal, bBark);

        CardModel c3 = NewCard("系统光标", 0);
        AddToggleTo(c3, "dotEnabled", "替换系统光标", "用猫爪或经典小圆点替换系统默认箭头，猫爪颜色自动跟随小猫毛色，退出或按 Ctrl+Alt+C 自动还原", false);

        Label lDsStyle = MakeLabel(c3.Card, "光标样式", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 100, 32, ContentAlignment.MiddleLeft);
        segDotStyle = new SegmentedControl(new string[] { "猫爪光标", "小圆点", "自定义" });
        segDotStyle.Font = SF(9f, FontStyle.Regular);
        segDotStyle.SelectedIndex = app.dotStyle == "paw" ? 0 : (app.dotStyle == "dot" ? 1 : 2);
        segDotStyle.SelectedIndexChanged += delegate
        {
            if (!syncing)
            {
                int si = segDotStyle.SelectedIndex;
                if (si == 2 && CustomAssetStore.Instance.GetCursors().Count == 0)
                {
                    SyncCursorStyleSeg();
                    SetStudioSubIndex(0);
                    SetPageIndex(5);
                    OpenCursorImportDialogForPanel();
                    return;
                }
                app.SetDotStyle(si == 0 ? "paw" : (si == 1 ? "dot" : "custom"));
                AfterAnyChange();
                RefreshControlsLight();
                PerformFullRelayout();
            }
        };
        c3.Card.Controls.Add(segDotStyle);
        tip.SetToolTip(lDsStyle, "猫爪光标：颜色跟随小猫（白猫银白、黑猫纯黑、橘猫暖橘），按下有变色反馈；经典小圆点：可选颜色与大小");
        tip.SetToolTip(segDotStyle, "猫爪光标：颜色跟随小猫（白猫银白、黑猫纯黑、橘猫暖橘），按下有变色反馈；经典小圆点：可选颜色与大小");
        c3.Rows.Add(delegate(int x, int y, int w)
        {
            int segW = Math.Min(S(276), Math.Max(S(216), w / 2));
            if (w - segW - S(14) >= S(80))
            {
                lDsStyle.SetBounds(x, y, w - segW - S(14), S(32));
                segDotStyle.SetBounds(x + w - segW, y, segW, S(32));
                return S(32);
            }
            lDsStyle.SetBounds(x, y, w, S(26));
            segDotStyle.SetBounds(x, y + S(28), Math.Min(w, S(276)), S(32));
            return S(60);
        });

        Label lblDotNote = MakeLabel(c3.Card, "颜色跟随小猫 · 换肤自动变色", SF(8.5f, FontStyle.Regular), UiStyle.Muted, 0, 0, 200, 26, ContentAlignment.MiddleLeft);
        NotePanel curCustomNote = new NotePanel("从工坊导入的 .cur / 图片光标 · 按下自动切换按下态");
        cmAttachNote(c3.Card, curCustomNote);
        cbCustomCursorPick = new ModernDropdown();
        cbCustomCursorPick.Font = SF(9f, FontStyle.Regular);
        cbCustomCursorPick.SelectedIndexChanged += delegate
        {
            if (!syncing && cbCustomCursorPick.SelectedIndex >= 0)
            {
                string id = PickCustomCursorIdByIndex(cbCustomCursorPick.SelectedIndex);
                if (!string.IsNullOrEmpty(id))
                {
                    app.customCursorId = id;
                    app.SetDotStyle("custom");
                    AfterAnyChange(); RefreshControlsLight();
                }
            }
        };
        c3.Card.Controls.Add(cbCustomCursorPick);
        RoundButton bGoCurStudio = MakeBtn("管理 ›", false, UiStyle.TonalBg, false, delegate
        {
            SetStudioSubIndex(0); SetPageIndex(5);
        }, "打开自定义工坊的光标工坊，导入新光标或微调热点");
        c3.Card.Controls.Add(bGoCurStudio);
        Label lblSwTitle = MakeLabel(c3.Card, "圆点颜色", SF(9f, FontStyle.Regular), UiStyle.Ink, 0, 0, 100, 32, ContentAlignment.MiddleLeft);
        ColorSwatch[] sw = new ColorSwatch[swatchColors.Length];
        for (int i = 0; i < swatchColors.Length; i++)
        {
            ColorSwatch b = new ColorSwatch(swatchColors[i]);
            Color cc = swatchColors[i];
            b.Click += delegate
            {
                app.dotColorHex = ColorTranslator.ToHtml(cc).ToUpperInvariant();
                app.ApplyDotStyleToCursor();
                AfterAnyChange(); RefreshControlsLight();
            };
            tip.SetToolTip(b, "把光标圆点设为这个颜色");
            c3.Card.Controls.Add(b);
            sw[i] = b;
        }
        colorSwatches = sw;
        RoundButton bCustom = MakeBtn("自定义…", false, UiStyle.TonalBg, false, delegate
        {
            using (ColorDialog cd = new ColorDialog())
            {
                try { cd.Color = ColorTranslator.FromHtml(app.dotColorHex); } catch { cd.Color = Color.White; }
                if (cd.ShowDialog(this) == DialogResult.OK)
                {
                    app.dotColorHex = ColorTranslator.ToHtml(cd.Color).ToUpperInvariant();
                    app.ApplyDotStyleToCursor();
                    AfterAnyChange(); RefreshControlsLight();
                }
            }
        }, "任选小圆点光标的颜色");
        c3.Card.Controls.Add(bCustom);

        NiceSlider ds = new NiceSlider();
        ds.Minimum = 10; ds.Maximum = 28;
        Label lblDs = MakeLabel(c3.Card, "圆点大小", SF(9f, FontStyle.Regular), UiStyle.Ink, 0, 0, 100, 26, ContentAlignment.MiddleLeft);
        Label vds = MakeLabel(c3.Card, "", SF(8.5f, FontStyle.Bold), UiStyle.AccentText, 0, 0, 120, 26, ContentAlignment.MiddleRight);
        c3.Card.Controls.Add(ds);
        sliders["dotSize"] = ds;
        valLabels["dotSize"] = vds;
        ds.ValueChanged += delegate
        {
            double r = ds.Value / 100.0;
            vds.Text = "基准比例 " + r.ToString("0.00");
            if (!syncing) { app.dotSizeRatio = r; app.ApplyDotStyleToCursor(); AfterAnyChange(); }
        };
        tip.SetToolTip(lblDs, "小圆点光标相对屏幕尺寸的基准比例");
        tip.SetToolTip(ds, "小圆点光标相对屏幕尺寸的基准比例");

        lastDotSwatchVisible = app.dotStyle == "dot";
        c3.Rows.Add(delegate(int x, int y, int w)
        {
            if (app.dotStyle == "paw")
            {
                lblDotNote.Visible = true;
                lblDotNote.SetBounds(x, y, w, S(26));
                HideSwatchSet(sw, lblSwTitle, bCustom, lblDs, vds, ds);
                SetCustomCursorWidgetsVisible(curCustomNote, cbCustomCursorPick, bGoCurStudio, false, 0, 0, 0);
                return S(26);
            }
            if (app.dotStyle == "custom")
            {
                lblDotNote.Visible = false; lblDotNote.SetBounds(0, 0, 0, 0);
                HideSwatchSet(sw, lblSwTitle, bCustom, lblDs, vds, ds);
                curCustomNote.Visible = true; curCustomNote.SetBounds(x, y, w, S(24));
                int btnW = S(82), gapC = S(10);
                cbCustomCursorPick.Visible = true;
                cbCustomCursorPick.SetBounds(x, y + S(30), Math.Max(80, w - btnW - gapC), S(32));
                bGoCurStudio.Visible = true;
                bGoCurStudio.SetBounds(x + w - btnW, y + S(30), btnW, S(32));
                return S(68);
            }
            HideCustomCursorWidgetsOnly(curCustomNote, cbCustomCursorPick, bGoCurStudio);
            lblSwTitle.Visible = true;
            for (int i = 0; i < sw.Length; i++) sw[i].Visible = true;
            bCustom.Visible = true;
            lblDs.Visible = true; vds.Visible = true; ds.Visible = true;

            int swBottom;
            int d = S(28), gap = S(12), customW = S(88);
            int totalNeed = 6 * (d + gap) - gap + S(12) + customW;
            if (w >= totalNeed + S(90))
            {
                int rowStart = x + w - totalNeed;
                lblSwTitle.SetBounds(x, y, Math.Max(S(50), rowStart - x - S(10)), S(32));
                for (int i = 0; i < sw.Length; i++) sw[i].SetBounds(rowStart + i * (d + gap), y + S(2), d, d);
                bCustom.SetBounds(rowStart + 6 * (d + gap) - gap + S(12), y, customW, S(32));
                swBottom = y + S(34);
            }
            else if (w >= 6 * (d + gap) + customW + S(8))
            {
                lblSwTitle.SetBounds(x, y, w, S(24));
                for (int i = 0; i < sw.Length; i++) sw[i].SetBounds(x + i * (d + gap), y + S(28), d, d);
                bCustom.SetBounds(x + 6 * (d + gap), y + S(26), customW, S(32));
                swBottom = y + S(64);
            }
            else
            {
                lblSwTitle.SetBounds(x, y, w, S(24));
                for (int i = 0; i < sw.Length; i++) sw[i].SetBounds(x + i * (d + gap), y + S(28), d, d);
                bCustom.SetBounds(x, y + S(62), customW, S(32));
                swBottom = y + S(100);
            }

            int sy = swBottom + S(10);
            int vw = Math.Min(S(140), Math.Max(S(120), w / 2));
            lblDs.SetBounds(x, sy, Math.Max(S(60), w - vw - S(8)), S(26));
            vds.SetBounds(x + w - vw, sy, vw, S(26));
            ds.SetBounds(x, sy + S(30), w, S(26));
            return (sy - y) + S(56);
        });

        CardModel c4 = NewCard("桌面显示", 0);
        AddTogglePairTo(c4, "catVisible", "桌面显示小猫", "临时隐藏桌面上的小猫，托盘可恢复", "autoStart", "开机自启", "登录 Windows 后自动启动小猫");

        AddFull(pm, c1);
        AddPair(pm, c3, c2);
        AddFull(pm, c4);
    }

    private void BuildActionPage(PageModel pm)
    {
        CardModel c1 = NewCard("动作节奏与待机", 1);
        AddSliderTo(c1, "animSpeed", "动作速度", 50, 200, "×", 100, delegate(double v) { app.animSpeedScale = v; }, "控制拍爪、喵叫、呼吸快慢（走路跑步步频随速度变化）");
        AddDualSliderTo(c1, "idleToSit", "待机坐下", 20, 200, "秒", 10, delegate(double v) { app.idleToSitSec = v; }, "鼠标长时间不动时过渡到坐下的等待秒数",
            "sitToLie", "坐下躺下", 30, 300, "秒", 10, delegate(double v) { app.sitToLieSec = v; }, "坐下后多久躺下放松（开启打瞌睡后接着睡）");
        AddSliderTo(c1, "trickSec", "卖萌间隔", 10, 90, "秒", 1, delegate(double v) { app.randomTrickSec = v; }, "空闲时偶尔伸懒腰或喵一声的时间间隔");

        CardModel c2 = NewCard("点击与随机小动作", 1);
        AddToggleTo(c2, "clickPaw", "点击拍爪", "鼠标左键或右键点击时，小猫朝光标方向拍爪回应", false);
        cbLeftMode = new ModernDropdown();
        cbLeftMode.Items.AddRange(new string[] { "左右交替", "固定左爪", "固定右爪", "双爪同拍" });
        cbLeftMode.SelectedIndexChanged += delegate
        {
            if (!syncing && cbLeftMode.SelectedIndex >= 0) { app.leftClickMode = cbLeftMode.SelectedIndex; AfterAnyChange(); }
        };
        c2.Card.Controls.Add(cbLeftMode);
        
        AddTogglePairTo(c2, "randomTrick", "随机卖萌", "空闲时按随机间隔做小动作", "sleepEnabled", "打瞌睡", "躺下后允许闭眼打瞌睡");
        AddTogglePairTo(c2, "trickStretch", "允许伸懒腰", "空闲卖萌池包含伸懒腰动作", "trickMeow", "允许喵叫", "空闲卖萌池包含张嘴喵叫");

        CardModel dockCard = NewCard("", -1);
        origDock = new OriginalMovesDock();
        origDock.SetSource(app.framesDir, app.coat);
        origDock.MoveClicked += delegate(string mid) { OnOrigDockClicked(mid); };
        tip.SetToolTip(origDock, "原版官网底部 11 个动作：点击图标立即在桌面和预览画幕演示；下方开关控制日常触发");
        dockCard.Card.Controls.Add(origDock);
        dockCard.Rows.Add(delegate(int x, int y, int w)
        {
            origDock.SetBounds(x, y, w, S(152));
            return S(156);
        });

        CardModel cTrigA = NewCard("原版触发", 1);
        AddTogglePairTo(cTrigA, "trigLeftClick", "左键拍爪", "鼠标左键点击时小猫拍左爪回应（不拦截正常点击）", "trigRightClick", "右键拍爪", "鼠标右键点击时小猫拍右爪回应（不拦截右键菜单）");
        AddTogglePairTo(cTrigA, "trigMiddleClick", "中键拍爪", "鼠标中键点击时小猫双爪同拍回应", "trigScroll", "滚轮翻滚", "滚动鼠标滚轮时小猫原地翻滚（原版 0.64s 速度）");
        AddTogglePairTo(cTrigA, "trigVolume", "音量喵叫", "调节电脑系统音量时小猫喵叫并弹出原版胶囊音量条", "soundEnabled", "动作音效", "开启或关闭喵叫、拍爪、呼噜、翻滚、摔倒等原版音效");

        CardModel cTrigB = NewCard("摇晃与左键", 1);
        AddTogglePairTo(cTrigB, "trigGentleShake", "轻晃呼噜", "鼠标左右轻晃时小猫开心转圈呼噜", "trigHardShake", "猛晃摔倒", "快速来回猛晃鼠标时小猫转晕摔倒（原版动作与音效）");
        cTrigB.Card.Controls.Add(cbLeftMode);
        AddDropdownRowTo(cTrigB, "左键动作", cbLeftMode);

        AddFull(pm, dockCard);
        AddPair(pm, cTrigA, cTrigB);
        AddPair(pm, c1, c2);
    }


    private void BuildFunActionPage(PageModel pm)
    {
        CardModel c1 = NewCard("经典萌宠动作", 1);
        List<TileSpec> classic = new List<TileSpec>();
        classic.Add(new TileSpec { Title = "地上打滚", Sub = "仰躺蹬爪", PreviewClip = "roll", HasToggle = false });
        classic.Add(new TileSpec { Title = "翻肚摸肚", Sub = "踩奶呼噜", PreviewClip = "bellyRub", HasToggle = false });
        classic.Add(new TileSpec { Title = "坐着甩尾", Sub = "翘尾轻摆", PreviewClip = "tailWag", HasToggle = false });
        classic.Add(new TileSpec { Title = "低头干饭", Sub = "吃粮埋脸", PreviewClip = "eat", HasToggle = false });
        AddTileGridTo(c1, classic, true);

        CardModel cNew = NewCard("萌宠动作库", 1);
        List<TileSpec> news = new List<TileSpec>();
        news.Add(new TileSpec { Title = "挠挠头", Sub = "前后爪可切", PreviewClip = "scratchFront", HasToggle = true, ToggleKey = "trickScratch" });
        news.Add(new TileSpec { Title = "远跳找你", Sub = "蓄力飞扑", PreviewClip = "leap", HasToggle = true, ToggleKey = "trickLeap" });
        news.Add(new TileSpec { Title = "咕噜转圈", Sub = "开心转圈", PreviewClip = "purr360", HasToggle = true, ToggleKey = "trickPurr" });
        news.Add(new TileSpec { Title = "扭屁股", Sub = "扭胯扑球", PreviewClip = "pounce", HasToggle = true, ToggleKey = "trickPounce" });
        news.Add(new TileSpec { Title = "舔爪洗脸", Sub = "饭后理毛", PreviewClip = "faceWash", HasToggle = true, ToggleKey = "trickFaceWash" });
        news.Add(new TileSpec { Title = "面包猫", Sub = "久静揣手", PreviewClip = "loaf", HasToggle = true, ToggleKey = "trickLoaf" });
        news.Add(new TileSpec { Title = "转晕摔倒", Sub = "原版眩晕", PreviewClip = "spinFall", HasToggle = true, ToggleKey = "trickSpin" });
        news.Add(new TileSpec { Title = "哈欠懒腰", Sub = "睡醒舒展", PreviewClip = "yawnStretch", HasToggle = true, ToggleKey = "trickYawn" });
        news.Add(new TileSpec { Title = "兔子蹬", Sub = "抱球连蹬", PreviewClip = "bunnyKick", HasToggle = true, ToggleKey = "trickBunny" });
        AddTileGridTo(cNew, news, false);

        Label lScr = MakeLabel(cNew.Card, "挠头方式", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 120, 32, ContentAlignment.MiddleLeft);
        segScratchMode = new SegmentedControl(new string[] { "随机", "前爪", "后爪" });
        segScratchMode.Font = SF(9f, FontStyle.Regular);
        segScratchMode.SelectedIndexChanged += delegate
        {
            if (!syncing) { app.scratchMode = segScratchMode.SelectedIndex; AfterAnyChange(); }
        };
        cNew.Card.Controls.Add(segScratchMode);
        tip.SetToolTip(lScr, "挠头用前爪还是后爪：真猫两种都会，推荐随机");
        tip.SetToolTip(segScratchMode, "真猫挠头前后爪都有：可选随机交替、只用前爪或只用后爪");
        cNew.Rows.Add(delegate(int x, int y, int w)
        {
            int segW = Math.Min(240, Math.Max(170, w / 2));
            if (w - segW - 14 >= 84)
            {
                lScr.SetBounds(x, y, w - segW - 14, 32);
                segScratchMode.SetBounds(x + w - segW, y, segW, 32);
                return 32;
            }
            lScr.SetBounds(x, y, w, 26);
            segScratchMode.SetBounds(x, y + 28, Math.Min(w, 250), 32);
            return 60;
        });

        CardModel c2 = NewCard("随机池与触发参数", 1);
        AddTogglePairTo(c2, "trickRoll", "随机打滚", "空闲随机卖萌池包含打滚", "trickTail", "随机甩尾", "空闲随机卖萌池包含甩尾巴");
        AddTogglePairTo(c2, "trickBelly", "随机摸肚", "空闲随机卖萌池包含翻肚摸肚", "trickEat", "随机干饭", "空闲随机卖萌池包含低头干饭");
        AddSliderTo(c2, "trickAmp", "趣味倍率", 40, 200, "×", 100, delegate(double v) { app.trickAmpScale = v; }, "调节趣味卖萌动作的播放快慢（1.0× 原速）");
        AddDualSliderTo(c2, "leapMinDist", "远跳距离", 250, 1000, "px", 1, delegate(double v) { app.leapMinDist = v; }, "小猫离鼠标超过这个距离才可能起跳找你",
            "leapProb", "远跳概率", 0, 100, "%", 1, delegate(double v) { app.leapProb = v / 100.0; }, "每次达到远跳距离条件时，实际触发远跳的概率");
        AddSliderTo(c2, "loafStillSec", "面包猫等待", 6, 30, "秒", 1, delegate(double v) { app.loafStillSec = v; }, "鼠标静止且小猫坐着超过此时长就揣手变面包猫");
    
        AddFull(pm, c1);
        AddFull(pm, cNew);
        AddFull(pm, c2);
    }

    private void BuildYarnPage(PageModel pm)
    {
        CardModel c1 = NewCard("快捷键与拍球节奏", 2);
        AddToggleTo(c1, "circleEnabled", "放球快捷键", "开启后按住 Ctrl+Shift 点左键即可在当前位置放毛线球", false);
        AddSliderTo(c1, "yarnTempo", "拍球节奏", 50, 200, "×", 100, delegate(double v) { app.yarnTempoScale = v; }, "小于 1 拍得更勤快，大于 1 更悠闲");
        RoundButton bSummon = MakeBtn("身边放球", false, UiStyle.AccentSoft, true, delegate
        {
            double gx = app.GetCatScreenGroundX(), gy = app.GetCatScreenGroundY();
            app.EnterYarnModePublic(gx + 60, gy + 15);
        }, "在小猫身边立刻放一个毛线球");
        RoundButton bRecall = MakeBtn("收回毛线球", false, UiStyle.TonalBg, false, delegate { app.ExitYarnModePublic(true); }, "收回毛线球并恢复跟手");
        AddButtonsRowTo(c1, 36, bSummon, bRecall);

        CardModel c2 = NewCard("一句话速览", 2);
        AddInfoGridTo(c2, new string[,] {
            { "指哪停哪", "点哪球落哪" },
            { "点猫不收球", "点毛线球才收回" },
            { "多屏适配", "支持不同缩放" },
            { "打开完整指南", "快捷键与细节说明 ›" }
        }, delegate(int idx)
        {
            OpenGuide(2);
        });
    
        AddPair(pm, c1, c2);
    }

    private void AddInfoGridTo(CardModel cm, string[,] items, Action<int> onFourthClick)
    {
        Panel[] boxes = new Panel[items.GetLength(0)];
        Label[] lts = new Label[boxes.Length];
        Label[] lss = new Label[boxes.Length];
        for (int i = 0; i < boxes.Length; i++)
        {
            ModernCard b = new ModernCard();
            b.Title = "";
            cm.Card.Controls.Add(b);
            Label t = MakeLabel(b, items[i, 0], SF(9.5f, FontStyle.Bold), i == 3 ? UiStyle.AccentText : UiStyle.Ink, 0, 0, 100, 24, ContentAlignment.MiddleLeft);
            Label s = MakeLabel(b, items[i, 1], SF(8f, FontStyle.Regular), UiStyle.Muted, 0, 0, 100, 22, ContentAlignment.MiddleLeft);
            if (i == 3)
            {
                b.Cursor = Cursors.Hand; t.Cursor = Cursors.Hand; s.Cursor = Cursors.Hand;
                int idx = i;
                EventHandler eh = delegate { onFourthClick(idx); };
                b.Click += eh; t.Click += eh; s.Click += eh;
            }
            boxes[i] = b; lts[i] = t; lss[i] = s;
        }
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            int cols = w >= S(440) ? 2 : 1;
            int rows = (boxes.Length + cols - 1) / cols;
            int gap = S(14), bh = S(76);
            int bw = (w - gap * (cols - 1)) / cols;
            for (int i = 0; i < boxes.Length; i++)
            {
                int r = i / cols, c = i % cols;
                int bx = x + c * (bw + gap), by = y + r * (bh + S(12));
                boxes[i].SetBounds(bx, by, bw, bh);
                lts[i].SetBounds(S(16), S(12), bw - S(32), S(26));
                lss[i].SetBounds(S(16), S(40), bw - S(32), S(24));
            }
            return rows * bh + (rows - 1) * S(12);
        });
    }

    private void BuildDragPage(PageModel pm)
    {
        CardModel c1 = NewCard("抓起与松手", 3);
        AddToggleTo(c1, "dragEnabled", "驻地抓头拖拽", "只在 Ctrl+Shift+左键 放毛线球后的驻地玩耍中生效：光标移到整个猫头（含双耳、额头）出现手掌图标后，按住左键立即拎起（轻点一下则摸头喵一声）；平时跟随鼠标不触发", true);
        AddToggleTo(c1, "dragHintCursor", "手势小图标", "驻地玩耍悬停猫头时，在光标右侧紧贴显示纯手势小图标（米白张开手掌=可抓，无文字、不画虚线圈）；移开自动消失", true);
        cbDragRelease = new ModernDropdown();
        cbDragRelease.Items.AddRange(new string[] { "歇一会儿再追鼠标", "立即追上鼠标", "原地留守" });
        cbDragRelease.SelectedIndexChanged += delegate
        {
            if (!syncing && cbDragRelease.SelectedIndex >= 0) { app.dragReleaseMode = cbDragRelease.SelectedIndex; AfterAnyChange(); }
        };
        c1.Card.Controls.Add(cbDragRelease);
        AddDropdownRowTo(c1, "松手后行为", cbDragRelease);
        AddDualSliderTo(c1, "dragSwingScale", "摇晃幅度", 30, 200, "×", 100, delegate(double v) { app.dragSwingScale = v; }, "拖动时小猫随速度甩动摆动的幅度倍率",
            "dragHoldSec", "停留时间", 5, 80, "s", 10, delegate(double v) { app.dragHoldSec = v; }, "选择「歇一会儿再追鼠标」时原地停留的秒数");

                CardModel c2 = NewCard("马上体验", 3);
        RoundButton bSummon = MakeBtn("放球试拖拽", false, UiStyle.TonalBg, false, delegate { app.SummonYarnNowPublic(); }, "在桌面放出一个毛线球，等小猫过去驻地玩耍后，鼠标悬停它头上出现小手图标即可按住左键拎起");
        RoundButton bDemo = MakeBtn("拎起演示", false, UiStyle.AccentSoft, true, delegate { app.StartDragDemoPublic(); }, "在桌面上自动演示把小猫拎起来晃一晃再放下");
        AddButtonsRowTo(c2, 38, bSummon, bDemo);
        RoundButton bStageDemo = MakeBtn("舞台里拖一拖", false, UiStyle.TonalBg, false, delegate { SetPreviewMode(3); }, "在上方实时预览画幕里用鼠标按住小猫拖动");
        AddButtonsRowTo(c2, 36, bStageDemo);
        Label lHint = MakeLabel(c2.Card, "先放球再拎猫", SF(8.5f, FontStyle.Regular), UiStyle.Muted, 0, 0, 200, 24, ContentAlignment.MiddleLeft);
        tip.SetToolTip(lHint, "平时小猫跟手鼠标时不会触发抓头或定身；按 Ctrl+Shift+左键 放下毛线球让猫玩球后，把鼠标移到整个猫头（含耳朵和头顶）就会出现小手掌图标并定身等你抓：按住左键立即拎起（抓着的位置跟着手走），原地轻点一下则摸头喵一声继续玩球。只有正点在毛线球球体上才操作球（按住拖动抛球、原地单击收回），球周围不再有大范围禁抓圈。");
        c2.Rows.Add(delegate(int x, int y, int w)
        {
            lHint.SetBounds(x, y, w, S(26));
            return S(26);
        });
    
        AddPair(pm, c1, c2);
    }

    private void BuildBioPetPage(PageModel pm)
    {
        CardModel c0 = NewCard("宠物功能", 5);
        AddToggleTo(c0, "petSystemEnabled", "启用宠物功能", "开启：四维养成、生物钟作息与桌面状态小牌；关闭：变回纯小猫光标（等级与数值原样保留）", true);
        lblPetMasterHint = MakeLabel(c0.Card, "", SF(8.5f, FontStyle.Regular), UiStyle.Muted, 0, 0, 200, 26, ContentAlignment.MiddleLeft);
        c0.Rows.Add(delegate(int x, int y, int w)
        {
            lblPetMasterHint.SetBounds(x, y, w, S(26));
            return S(26);
        });

        CardModel c1 = NewCard("作息与风格", 5);
        btnPetStyleApple = MakeBtn("苹果高级风", true, UiStyle.Accent, true, delegate { SetPetUiStyle(1); }, "毛玻璃质感、柔和状态牌（宠物 HUD 风格切换）");
        btnPetStyleClassic = MakeBtn("经典游戏风", false, UiStyle.TonalBg, false, delegate { SetPetUiStyle(0); }, "复古像素游戏机质感状态牌");
        AddLabelButtonsRowTo(c1, "界面风格", btnPetStyleApple, btnPetStyleClassic);

        AddToggleTo(c1, "bioEnabled", "生物钟作息", "读取电脑系统时间：到点起床、三餐、午睡、熬夜犯困", true);

        cbBioPreset = new ModernDropdown();
        cbBioPreset.Items.AddRange(new string[] { "标准 07–23 点", "夜猫 10–02 点", "自定义时间" });
        cbBioPreset.SelectedIndexChanged += delegate
        {
            if (!syncing && cbBioPreset.SelectedIndex >= 0)
            {
                app.bioPreset = cbBioPreset.SelectedIndex;
                if (app.bioPreset != 2)
                {
                    int wk, sl;
                    BioPet.GetPreset(app.bioPreset, out wk, out sl);
                    app.bioWakeHour = wk; app.bioSleepHour = sl;
                }
                AfterAnyChange();
                SyncFromApp();
            }
        };
        c1.Card.Controls.Add(cbBioPreset);
        AddDropdownRowTo(c1, "作息预设", cbBioPreset);

        AddDualSliderTo(c1, "bioWakeHour", "起床时间", 0, 23, "点", 1, delegate(double v)
        {
            app.bioWakeHour = (int)v; app.bioPreset = 2;
            if (cbBioPreset != null) cbBioPreset.SelectedIndex = 2;
        }, "平时早上起床的时间（拖动后自动变为自定义时间）",
            "bioSleepHour", "睡觉时间", 20, 26, "点", 1, delegate(double v)
        {
            app.bioSleepHour = (int)v; app.bioPreset = 2;
            if (cbBioPreset != null) cbBioPreset.SelectedIndex = 2;
        }, "晚上睡觉时间：24 点代表午夜 0 点，25 点代表凌晨 1 点，以此类推");

        CardModel c2 = NewCard("模拟时钟试玩", 5);
        string[] qNames = { "早餐", "午餐", "午睡", "夜晚" };
        double[] qHours = { 8.0, 12.5, 13.75, 23.5 };
        string[] qTips = { "模拟早上 08:00 早餐时段", "模拟中午 12:30 午餐时段", "模拟午后 13:45 午睡时段", "模拟深夜 23:30 睡眠时段" };
        RoundButton[] qBtns = new RoundButton[4];
        for (int i = 0; i < 4; i++)
        {
            double hh = qHours[i];
            qBtns[i] = MakeBtn(qNames[i], false, UiStyle.TonalBg, false, delegate
            {
                app.bioSimTime = true;
                app.bioSimHour = hh;
                AfterAnyChange(); SyncFromApp(); SetPreviewMode(4); RefreshPetStatsOnly();
            }, qTips[i]);
        }
        AddButtonsRowTo(c2, 34, qBtns);
        AddToggleTo(c2, "bioSimTime", "使用模拟时钟", "开启后用下面的模拟时间驱动作息；关闭即恢复真实系统时间", false);

        SliderGroup sgSim = MakeSliderGroup(c2.Card, "bioSimHour", "模拟时间", 0, 96, "时", 4, delegate(double v)
        {
            app.bioSimHour = v;
            if (!app.bioSimTime) { app.bioSimTime = true; if (checks.ContainsKey("bioSimTime")) checks["bioSimTime"].Checked = true; }
        }, "拖动模拟一天 24 小时的任意时刻（0.25 小时步进）");
        RoundButton bBioNow = MakeBtn("桌面演示", false, UiStyle.AccentSoft, true, delegate { app.TriggerBioNowPublic(); }, "让桌面小猫立刻演示当前作息时段的动作");
        c2.Card.Controls.Add(bBioNow);
        c2.Rows.Add(delegate(int x, int y, int w)
        {
            int bw = 112;
            if (w - bw - 14 >= 200)
            {
                PlaceSlider(sgSim, x, y, w - bw - 14);
                bBioNow.SetBounds(x + w - bw, y + 22, bw, 34);
                return 56;
            }
            PlaceSlider(sgSim, x, y, w);
            bBioNow.SetBounds(x, y + 60, Math.Min(w, 180), 34);
            return 98;
        });

        CardModel c3 = NewCard("养成与状态", 5);
        barHunger = MakeStatBar(UiStyle.Accent, "饱腹度");
        barEnergy = MakeStatBar(Color.FromArgb(92, 158, 236), "精力值");
        barMood = MakeStatBar(Color.FromArgb(244, 128, 154), "心情值");
        barXp = MakeStatBar(Color.FromArgb(88, 190, 138), "成长经验");
        foreach (PetStatBar b in new PetStatBar[] { barHunger, barEnergy, barMood, barXp }) c3.Card.Controls.Add(b);
        c3.Rows.Add(delegate(int x, int y, int w)
        {
            PetStatBar[] arr = { barHunger, barEnergy, barMood, barXp };
            for (int i = 0; i < 4; i++) arr[i].SetBounds(x, y + i * S(28), w, S(24));
            return S(4 * 28 - 4);
        });
        RoundButton bFeed = MakeBtn("喂食", false, UiStyle.TonalBg, false, delegate { app.FeedPetPublic(); }, "喂一顿饭：饱腹度 +30，心情小幅提升");
        RoundButton bPat = MakeBtn("摸头", false, UiStyle.TonalBg, false, delegate { app.PatPetPublic(); }, "摸摸头：心情 +12，概率触发咕噜转圈");
        RoundButton bPlay = MakeBtn("逗球", false, UiStyle.TonalBg, false, delegate { app.PlayPetPublic(); }, "陪它玩球：心情与经验提升");
        AddButtonsRowTo(c3, 34, bFeed, bPat, bPlay);
        AddToggleTo(c3, "petHudEnabled", "状态小牌", "在桌面小猫脚下显示当前等级与状态的小牌子（苹果或经典风）", false);
        lblBioStatus = MakeLabel(c3.Card, "", SF(8.5f, FontStyle.Regular), UiStyle.Muted, 0, 0, 300, 26, ContentAlignment.MiddleLeft);
        c3.Rows.Add(delegate(int x, int y, int w)
        {
            lblBioStatus.SetBounds(x, y, w, S(26));
            return S(26);
        });

        petSubControls.Clear(); petSubLabels.Clear(); petSubLabelOrigColors.Clear();
        CollectPetSubControls(c1.Card); CollectPetSubControls(c2.Card); CollectPetSubControls(c3.Card);
        ApplyPetSystemVisuals();
    
        AddFull(pm, c0);
        AddFull(pm, c1);
        AddPair(pm, c2, c3);
    }

    private void CollectPetSubControls(Control root)
    {
        foreach (Control ch in root.Controls)
        {
            if (ch is Label && ch.Text == "指南 ›") continue;
            if (ch is ToggleSwitch || ch is NiceSlider || ch is RoundButton || ch is ModernDropdown)
                petSubControls.Add(ch);
            else if (ch is Label)
            {
                Label lb = (Label)ch;
                petSubLabels.Add(lb);
                if (!petSubLabelOrigColors.ContainsKey(lb)) petSubLabelOrigColors[lb] = lb.ForeColor;
            }
            if (ch.Controls != null && ch.Controls.Count > 0) CollectPetSubControls(ch);
        }
    }

    private void ApplyPetSystemVisuals()
    {
        bool on = app.petSystemEnabled;
        foreach (Control c in petSubControls) if (c != null && !c.IsDisposed) c.Enabled = on;
        foreach (Label l in petSubLabels)
        {
            if (l == null || l.IsDisposed) continue;
            Color target = on ? (petSubLabelOrigColors.ContainsKey(l) ? petSubLabelOrigColors[l] : UiStyle.Ink) : Color.FromArgb(176, 180, 190);
            if (l.ForeColor != target) l.ForeColor = target;
        }
        if (lblPetMasterHint != null && !lblPetMasterHint.IsDisposed)
            lblPetMasterHint.Text = on ? "开启中：含养成、作息与状态牌" : "已关闭：纯光标模式（进度保留）";
        if (bDesktopActBtn != null && !bDesktopActBtn.IsDisposed)
            bDesktopActBtn.Enabled = !(mode == 4 && !app.petSystemEnabled);
    }

    internal bool TestPetMasterConsistent()
    {
        if (!checks.ContainsKey("petSystemEnabled")) return false;
        if (checks["petSystemEnabled"].Checked != app.petSystemEnabled) return false;
        foreach (Control c in petSubControls) if (c != null && !c.IsDisposed && c.Enabled != app.petSystemEnabled) return false;
        return true;
    }

    private PetStatBar MakeStatBar(Color c, string caption)
    {
        PetStatBar b = new PetStatBar();
        b.BarColor = c; b.Caption = caption;
        return b;
    }

    private void SetPetUiStyle(int style)
    {
        app.petUiStyle = style == 0 ? 0 : 1;
        AfterAnyChange();
        ApplyPetUiStyleVisuals();
        RefreshPetStatsOnly();
        if (stage != null) stage.Invalidate();
    }

    internal void ApplyPetUiStyleVisuals()
    {
        bool apple = app.petUiStyle == 1;
        PetStatBar[] allBars = { barHunger, barEnergy, barMood, barXp, psHunger, psEnergy, psMood, psXp };
        foreach (PetStatBar b in allBars)
        {
            if (b == null || b.IsDisposed) continue;
            b.UiStyleMode = app.petUiStyle;
            b.Invalidate();
        }
        if (btnPetStyleApple != null && !btnPetStyleApple.IsDisposed)
        {
            btnPetStyleApple.PrimaryStyle = apple;
            btnPetStyleApple.CustomBack = apple ? UiStyle.Accent : UiStyle.TonalBg;
            btnPetStyleApple.Invalidate();
        }
        if (btnPetStyleClassic != null && !btnPetStyleClassic.IsDisposed)
        {
            btnPetStyleClassic.PrimaryStyle = !apple;
            btnPetStyleClassic.CustomBack = !apple ? UiStyle.Accent : UiStyle.TonalBg;
            btnPetStyleClassic.Invalidate();
        }
        if (petStageCard != null && !petStageCard.IsDisposed)
        {
            petStageCard.BackColor = apple ? Color.FromArgb(248, 248, 250) : Color.FromArgb(250, 249, 245);
            petStageCard.Invalidate();
        }
    }

    internal void RefreshPetStatsOnly()
    {
        ApplyPetSystemVisuals();
        if (barHunger == null || IsDisposed || barHunger.IsDisposed) return;
        int lvl = app.GetPetLevel();
        int xpInLv = (int)(app.petXp % 60.0);
        barHunger.Value = (int)Math.Round(app.petHunger); barHunger.Suffix = app.petHunger.ToString("0") + "%"; barHunger.Invalidate();
        barEnergy.Value = (int)Math.Round(app.petEnergy); barEnergy.Suffix = app.petEnergy.ToString("0") + "%"; barEnergy.Invalidate();
        barMood.Value = (int)Math.Round(app.petMood); barMood.Suffix = app.petMood.ToString("0") + "%"; barMood.Invalidate();
        barXp.Value = (int)Math.Round(xpInLv / 60.0 * 100.0); barXp.Suffix = "Lv." + lvl + " (" + xpInLv + "/60)"; barXp.Invalidate();
        if (lblBioStatus != null) lblBioStatus.Text = app.petSystemEnabled ? ("当前时段：" + app.GetBioPhaseLabelText()) : "当前：已关闭 · 纯光标模式";
        if (psHunger != null && !psHunger.IsDisposed)
        {
            psHunger.Value = (int)Math.Round(app.petHunger); psHunger.Suffix = app.petHunger.ToString("0") + "%"; psHunger.Invalidate();
            psEnergy.Value = (int)Math.Round(app.petEnergy); psEnergy.Suffix = app.petEnergy.ToString("0") + "%"; psEnergy.Invalidate();
            psMood.Value = (int)Math.Round(app.petMood); psMood.Suffix = app.petMood.ToString("0") + "%"; psMood.Invalidate();
            psXp.Value = (int)Math.Round(xpInLv / 60.0 * 100.0); psXp.Suffix = "Lv." + lvl + " " + xpInLv + "/60"; psXp.Invalidate();
            lblPetHead.Text = app.petSystemEnabled ? ("电子宠物 · Lv." + lvl) : "纯光标预览";
            lblPetNext.Text = app.petSystemEnabled ? ("当前：" + app.GetBioPhaseLabelText() + " · 下一：" + app.GetBioNextEventText()) : "养成暂停 · 数值保留";
        }
    }

    private Image MakeCatThumb(string coatKey, int size)
    {
        string fp = Path.Combine(app.framesDir, coatKey, "idle_2_0.png");
        if (File.Exists(fp))
        {
            using (Image src = Image.FromFile(fp))
            {
                Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(src, new Rectangle(0, 0, size, size), new Rectangle(22, 36, 256, 256), GraphicsUnit.Pixel);
                }
                return bmp;
            }
        }
        return new Bitmap(size, size);
    }

    // ---------------- Right Preview Panel ----------------
    private void BuildPreviewPanel()
    {
        previewCard = new ModernCard();
        previewCard.Title = "";
        previewCard.BackColor = UiStyle.WindowBg;
        Controls.Add(previewCard);

        modeSeg = new SegmentedControl(new string[] { "动作", "跟手", "玩球", "拖拽", "宠物" });
        modeSeg.Font = SF(9.5f, FontStyle.Regular);
        modeSeg.SelectedIndexChanged += delegate { if (!syncing) SetPreviewMode(modeSeg.SelectedIndex); };
        headerPanel.Controls.Add(modeSeg);

        stage = new StageBox();
        stage.PaintStage = RenderStageScaled;
        previewCard.Controls.Add(stage);
        stage.MouseMove += delegate(object s, MouseEventArgs e)
        {
            float vx = (e.X - stageOX) / Math.Max(0.01f, stageK), vy = (e.Y - stageOY) / Math.Max(0.01f, stageK);
            vx = Math.Max(0, Math.Min(VirtW, vx)); vy = Math.Max(0, Math.Min(VirtH, vy));
            lastMouseInStage = new PointF(vx, vy); mouseLeaveTime = DateTime.Now;
            OnStageDragMouseMove(vx, vy, e.Button == MouseButtons.Left);
        };
        stage.MouseDown += delegate(object s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                float vx = (e.X - stageOX) / Math.Max(0.01f, stageK), vy = (e.Y - stageOY) / Math.Max(0.01f, stageK);
                OnStageDragMouseDown(vx, vy);
            }
        };
        stage.MouseUp += delegate(object s, MouseEventArgs e) { OnStageDragMouseUp(); };
        stage.MouseLeave += delegate { mouseLeaveTime = DateTime.MinValue; };

        lblModeHint = MakeLabel(previewCard, "左盘转向", SF(8.5f, FontStyle.Regular), UiStyle.Muted, 0, 0, 200, 28, ContentAlignment.MiddleLeft);
        lblActTry = MakeLabel(previewCard, "", SF(8.5f, FontStyle.Regular), UiStyle.Muted, 0, 0, 10, 20, ContentAlignment.MiddleLeft);
        lblActTry.Visible = false;

        bDesktopActBtn = MakeBtn("桌面演示", false, UiStyle.AccentSoft, true, delegate
        {
            if (mode == 2) app.SummonYarnNowPublic();
            else if (mode == 4) app.TriggerBioNowPublic();
            else if (mode == 3) app.StartDragDemoPublic();
            else app.RequestDesktopClipPublic(curAct);
        }, "让桌面上的真小猫立刻演示当前预览的内容");
        headerPanel.Controls.Add(bDesktopActBtn);

        // Action chips: classic + all new tricks so every action is previewable here
        string[,] acts = {
            { "idle", "待机" }, { "walk", "走路" }, { "run", "奔跑" }, { "sit", "坐下" },
            { "lieDown", "趴下" }, { "sleep", "睡觉" }, { "wake", "睡醒" }, { "stretch", "懒腰" },
            { "meow", "喵叫" }, { "pawLeft", "左拍" }, { "pawRight", "右拍" }, { "pawBoth", "双拍" },
            { "roll", "打滚" }, { "bellyRub", "摸肚" }, { "tailWag", "甩尾" }, { "eat", "干饭" },
            { "scratchFront", "挠头" }, { "leap", "远跳" }, { "purr360", "转圈" }, { "pounce", "扑击" },
            { "faceWash", "洗脸" }, { "loaf", "面包猫" }, { "spinFall", "摔倒" }, { "yawnStretch", "哈欠" },
            { "bunnyKick", "兔蹬" }, { "drag", "拎起" }
        };
        actKeyOrder = new string[acts.GetLength(0)];
        actFlow = new FlowLayoutPanel();
        actFlow.FlowDirection = FlowDirection.LeftToRight;
        actFlow.WrapContents = true;
        actFlow.AutoScroll = false;
        actFlow.BackColor = Color.White;
        previewCard.Controls.Add(actFlow);
        for (int i = 0; i < acts.GetLength(0); i++)
        {
            string key = acts[i, 0];
            actKeyOrder[i] = key;
            RoundButton b = new RoundButton();
            b.Text = acts[i, 1];
            b.Font = SF(8f, FontStyle.Regular);
            b.PillShape = true;
            b.TabStop = false;
            b.Margin = new Padding(0, 0, S(5), S(4));
            b.Click += delegate { SelectActionPreview(key); };
            actFlow.Controls.Add(b);
            actButtons.Add(b);
        }

        // 3x3 direction compass
        int[,] dirGrid = { { 5, 4, 3 }, { 6, -1, 2 }, { 7, 0, 1 } };
        string[] dirNames = { "东", "东北", "北", "西北", "西", "西南", "南", "东南" };
        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                int d = dirGrid[r, c];
                if (d < 0) continue;
                RoundButton db = new RoundButton();
                string[] arrowByDir = { "↓", "↘", "→", "↗", "↑", "↖", "←", "↙" };
                db.Text = arrowByDir[d];
                db.Font = SF(8f, FontStyle.Regular);
                db.CustomBack = Color.FromArgb(240, 242, 246);
                db.TabStop = false;
                int dd = d;
                db.Click += delegate
                {
                    curDir8 = dd;
                    if (mode != 0) SetPreviewMode(0);
                    RefreshCompassAndSpeedHighlights();
                };
                tip.SetToolTip(db, "切换预览朝向：" + dirNames[d]);
                previewCard.Controls.Add(db);
                compassButtons.Add(new KeyValuePair<string, RoundButton>(dd.ToString(), db));
            }
        }
        lblDirMid = MakeLabel(previewCard, "·", SF(10f, FontStyle.Bold), UiStyle.Muted, 0, 0, 20, 20, ContentAlignment.MiddleCenter);
        lblDirMid.ForeColor = UiStyle.Muted;

        bPrevF = MakeBtn("◀", false, UiStyle.TonalBg, false, delegate { StepFrame(-1); }, "上一帧");
        bNextF = MakeBtn("▶", false, UiStyle.TonalBg, false, delegate { StepFrame(1); }, "下一帧");
        btnPlayPause = MakeBtn("暂停", false, UiStyle.TonalBg, false, delegate { TogglePlayPause(); }, "播放或暂停动作");
        previewCard.Controls.Add(bPrevF);
        previewCard.Controls.Add(bNextF);
        previewCard.Controls.Add(btnPlayPause);
        lblFrameInfo = MakeLabel(previewCard, "1 / 1", SF(8f, FontStyle.Regular), UiStyle.Muted, 0, 0, 60, 24, ContentAlignment.MiddleCenter);
        lblFrameInfo.Font = SF(7.5f, FontStyle.Regular);
        previewCard.Controls.Add(lblFrameInfo);

        double[] rates = { 0.25, 0.5, 1.0, 2.0 };
        string[] rateNames = { "0.25x", "0.5x", "1x", "2x" };
        for (int i = 0; i < rates.Length; i++)
        {
            double rr = rates[i];
            RoundButton sp = MakeBtn(rateNames[i], false, UiStyle.TonalBg, false, delegate
            {
                rateMul = rr;
                RefreshCompassAndSpeedHighlights();
            }, "调整预览播放倍率");
            sp.Font = SF(7.5f, FontStyle.Regular);
            previewCard.Controls.Add(sp);
            speedPills.Add(new KeyValuePair<double, RoundButton>(rr, sp));
        }

        frameSlider = new NiceSlider();
        frameSlider.Minimum = 0; frameSlider.Maximum = 24;
        frameSlider.ValueChanged += delegate
        {
            if (syncing || mode != 0) return;
            playing = false;
            UpdatePlayBtn();
            ClipDef def = Clips.All[curAct];
            actClock = (frameSlider.Value + 0.01) * def.Duration / def.Count / def.Speed;
        };
        previewCard.Controls.Add(frameSlider);

        // Pet stat card for mode 4
        petStageCard = new RoundedCardPanel();
        petStageCard.BackColor = Color.FromArgb(248, 248, 250);
        previewCard.Controls.Add(petStageCard);
        lblPetHead = MakeLabel(petStageCard, "电子宠物", SF(9f, FontStyle.Bold), UiStyle.Ink, 0, 0, 260, 26, ContentAlignment.MiddleLeft);
        psHunger = MakeStatBar(UiStyle.Accent, "饱腹度");
        psEnergy = MakeStatBar(Color.FromArgb(92, 158, 236), "精力值");
        psMood = MakeStatBar(Color.FromArgb(244, 128, 154), "心情值");
        psXp = MakeStatBar(Color.FromArgb(88, 190, 138), "经验值");
        foreach (PetStatBar b in new PetStatBar[] { psHunger, psEnergy, psMood, psXp }) petStageCard.Controls.Add(b);
        lblPetNext = MakeLabel(petStageCard, "", SF(8f, FontStyle.Regular), UiStyle.Muted, 0, 0, 200, 26, ContentAlignment.MiddleLeft);
        petStageCard.Visible = false;
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (stageBuffer != null) { try { stageBuffer.Dispose(); } catch { } stageBuffer = null; }
        base.OnHandleDestroyed(e);
    }

    private void RenderStageScaled(Graphics g, Rectangle r)
    {
        if (r.Width <= 4 || r.Height <= 4) return;
        float k;
        if (mode == 0)
        {
            float targetPx = (categoryIndex < 0)
                ? Math.Min(268f, Math.Max(130f, (float)r.Height * 0.36f))
                : Math.Min(168f, Math.Max(82f, (float)r.Height * 0.58f));
            float zoom0 = (float)GetStageZoom();
            float catVirtH = Math.Max(36f, 136f * zoom0);
            k = targetPx / catVirtH;
            float gyVirt = (float)VirtH * 0.80f;
            stageK = k;
            stageOX = (float)r.Width * 0.5f - ((float)VirtW * 0.5f) * k;
            stageOY = (float)r.Height * 0.86f - gyVirt * k;
        }
        else
        {
            k = Math.Min(r.Width / (float)VirtW, r.Height / (float)VirtH);
            stageK = k;
            stageOX = (r.Width - (float)VirtW * k) * 0.5f;
            stageOY = (r.Height - (float)VirtH * k) * 0.5f;
        }

        int bufW = Math.Max(96, r.Width), bufH = Math.Max(64, r.Height);
        if (stageBuffer == null || stageBuffer.Width != bufW || stageBuffer.Height != bufH)
        {
            if (stageBuffer != null) stageBuffer.Dispose();
            stageBuffer = new Bitmap(bufW, bufH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }
        int dx = Math.Max(96, (int)Math.Round(g.DpiX)), dy = Math.Max(96, (int)Math.Round(g.DpiY));
        if (stageBufDpiX != dx || stageBufDpiY != dy) { stageBuffer.SetResolution(dx, dy); stageBufDpiX = dx; stageBufDpiY = dy; }

        using (Graphics bg = Graphics.FromImage(stageBuffer))
        {
            bg.SmoothingMode = SmoothingMode.AntiAlias;
            bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
            bg.PixelOffsetMode = PixelOffsetMode.HighQuality;
            bg.Clear(GroundTheme.Ground);
            bg.TranslateTransform(stageOX, stageOY);
            bg.ScaleTransform(k, k);
            RenderStage(bg, new Rectangle(0, 0, VirtW, VirtH));
        }

        using (Brush bb = new SolidBrush(GroundTheme.Ground)) g.FillRectangle(bb, 0, 0, r.Width, r.Height);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(stageBuffer, new Rectangle(0, 0, r.Width, r.Height));
    }

    private void LayoutPreviewCard()
    {
        if (previewCard == null || stage == null || IsDisposed) return;
        int cw = previewCard.Width, ch = previewCard.Height;
        if (cw < 40 || ch < 40) return;

        lblModeHint.Visible = false;
        lblActTry.Visible = false;
        petStageCard.Visible = false;
        actFlow.Visible = false;
        for (int i = 0; i < actButtons.Count; i++) actButtons[i].Visible = false;
        foreach (KeyValuePair<string, RoundButton> kv in compassButtons) kv.Value.Visible = false;
        lblDirMid.Visible = false;
        bPrevF.Visible = false; bNextF.Visible = false; btnPlayPause.Visible = false;
        lblFrameInfo.Visible = false; frameSlider.Visible = false;
        for (int i = 0; i < speedPills.Count; i++) speedPills[i].Value.Visible = false;

        // Mode segmented switch and desktop-demo button live in headerPanel;
        // previewCard is a 100% borderless live canvas (plus optional right pet stats card in pet mode).
        stage.SetBounds(0, 0, cw, ch);
        stage.BackColor = GroundTheme.Ground;

        if (mode == 4 && app.petSystemEnabled && cw >= S(520) && ch >= S(165))
        {
            int statW = Math.Min(S(276), Math.Max(S(240), cw / 4));
            int gapX = S(10);
            stage.SetBounds(0, 0, Math.Max(80, cw - statW - gapX - S(6)), ch);
            int pcX = cw - S(6) - statW, pcH = ch;
            petStageCard.SetBounds(pcX, 0, statW, pcH);
            petStageCard.BackColor = GroundTheme.Paper;
            petStageCard.Visible = true;

            lblPetHead.SetBounds(10, S(8), Math.Max(40, statW - 20), S(24));
            lblPetNext.Visible = (pcH >= S(155));
            int barsTop = S(40);
            int nextTop = lblPetNext.Visible ? (pcH - S(29)) : (pcH - S(8));
            int span = Math.Max(40, nextTop - barsTop - S(4));
            double barStep = span / 4.0;
            int bh = (int)Math.Max(8, Math.Min(S(18), Math.Floor(barStep) - 4));
            PetStatBar[] pbars = { psHunger, psEnergy, psMood, psXp };
            for (int i = 0; i < 4; i++)
                pbars[i].SetBounds(10, barsTop + (int)Math.Round(i * barStep), Math.Max(40, statW - 20), bh);
            lblPetNext.SetBounds(10, nextTop, Math.Max(40, statW - 20), S(23));
        }
        stage.Invalidate();
    }

    // ---------------- Full responsive relayout ----------------
    private void PerformFullRelayout()
    {
        if (!built || relayingOut || IsDisposed) return;
        relayingOut = true;
        Panel deferShowPage = null;
        try
        {
            if (hostPanel != null) hostPanel.SuspendLayout();
            int cw = ClientSize.Width, ch = ClientSize.Height;
            int outerM = S(20);
            BackColor = GroundTheme.Ground;
            headerPanel.BackColor = GroundTheme.Ground;
            bottomBar.BackColor = GroundTheme.Ground;
            hostPanel.BackColor = GroundTheme.Ground;
            if (previewCard != null) { previewCard.Borderless = true; previewCard.Title = ""; previewCard.BackColor = GroundTheme.Ground; }
            for (int i = 0; i < pages.Length; i++) pages[i].BackColor = GroundTheme.Ground;

            // Unified single-row toolbar:
            // left: [yarn ball directory button] Cat Cursor
            // right: [action/follow/yarn/drag/pet segmented switch] [desktop demo] [guide] all on same baseline
            int headerH = S(70);
            headerPanel.SetBounds(0, 0, cw, headerH);
            foreach (Control c in headerPanel.Controls)
                if (c is PictureBox) c.Visible = false;
            navSeg.Visible = false;
            lblHeaderSub.Visible = false;
            lblHeaderTitle.AutoEllipsis = true;

            int chH = S(36);
            int cy = (headerH - chH) / 2;
            int guideW = S(90), demoW = S(84), segTotalW = S(224), gapR = S(8);
            if (cw < S(960)) { guideW = S(86); demoW = S(80); segTotalW = S(204); gapR = S(7); }

            btnGuideTop.SetBounds(cw - outerM - guideW, cy, guideW, chH);
            btnGuideTop.Visible = true;
            bDesktopActBtn.Text = mode == 4 ? "演示一下" : "桌面演示";
            bDesktopActBtn.SetBounds(btnGuideTop.Left - gapR - demoW, cy, demoW, chH);
            bDesktopActBtn.Visible = true;
            modeSeg.SetBounds(bDesktopActBtn.Left - gapR - segTotalW, cy, segTotalW, chH);
            modeSeg.Visible = true;

            int ballD = S(40);
            if (ballMenuBtn != null)
            {
                ballMenuBtn.SetBounds(S(16), (headerH - ballD) / 2, ballD, ballD);
                ballMenuBtn.Visible = true;
                ballMenuBtn.BringToFront();
            }

            int searchLeft;
            bool showTitle = (cw >= S(1050));
            lblHeaderTitle.Visible = showTitle;
            if (showTitle)
            {
                lblHeaderTitle.Text = "设置";
                lblHeaderTitle.SetBounds(ballMenuBtn.Right + S(12), cy, S(90), chH);
                searchLeft = lblHeaderTitle.Right + S(14);
            }
            else searchLeft = ballMenuBtn.Right + S(12);

            int searchRight = modeSeg.Left - S(12);
            int maxSearchW = S(380);
            int searchW = Math.Min(maxSearchW, Math.Max(S(180), searchRight - searchLeft));
            if (searchBoxPanel != null)
            {
                searchBoxPanel.Visible = true;
                searchBoxPanel.SetBounds(searchLeft, cy, searchW, chH);
                searchBoxPanel.BringToFront();
            }
            if (searchDropPanel != null && searchDropPanel.Visible) PositionSearchDrop();

            // Slim bottom bar
            int footerH = S(52);
            bottomBar.SetBounds(0, ch - footerH, cw, footerH);
            footerDivider.Visible = false;
            lblFooterCredit.Visible = false;
            btnDone.SetBounds(cw - outerM - S(92), S(9), S(92), S(34));
            btnReset.SetBounds(btnDone.Left - S(10) - S(104), S(9), S(104), S(34));
            int hintX = outerM;
            int hintW = Math.Max(100, btnReset.Left - S(16) - hintX);
            lblFooterHint.SetBounds(hintX, S(13), hintW, S(26));
            lblFooterHint.Text = categoryIndex >= 0 ? "自动保存 · Ctrl+F 搜功能 · Ctrl+Shift+左键 放球" : "纯预览舞台 · 点左上毛线球返回设置 · 创意来自 Bitan Paul";

            int contentY = headerH + S(6);
            int contentBottom = bottomBar.Top - S(6);
            int contentH = Math.Max(120, contentBottom - contentY);

            int contentX = outerM;
            if (categoryIndex < 0)
            {
                if (navRail != null) navRail.Visible = false;
                hostPanel.Visible = false;
                for (int i = 0; i < pages.Length; i++)
                {
                    pages[i].Visible = false;
                    pages[i].SetBounds(0, 0, Math.Max(100, hostPanel.ClientSize.Width), Math.Max(80, hostPanel.ClientSize.Height));
                }
                previewCard.Visible = true;
                previewCard.SetBounds(contentX, contentY, Math.Max(240, cw - 2 * outerM), contentH);
            }
            else
            {
                int navW = cw < S(1020) ? S(140) : S(166);
                if (navRail != null)
                {
                    navRail.Visible = true;
                    navRail.SetBounds(outerM, contentY, navW, contentH);
                    navRail.BringToFront();
                }
                contentX = outerM + navW + S(14);
                int mainW = Math.Max(240, cw - contentX - outerM);
                int gapB = S(12);
                int stageAreaH = Math.Max(S(195), Math.Min(S(235), (int)(contentH * 0.32)));
                int maxStage = contentH - gapB - S(130);
                if (stageAreaH > maxStage) stageAreaH = Math.Max(S(110), maxStage);
                int hostH = Math.Max(S(90), contentH - stageAreaH - gapB);
                if (hostH + stageAreaH + gapB > contentH) stageAreaH = Math.Max(80, contentH - gapB - hostH);

                previewCard.Visible = true;
                previewCard.SetBounds(contentX, contentY, mainW, stageAreaH);
                hostPanel.SetBounds(contentX, contentY + stageAreaH + gapB, mainW, hostH);
                hostPanel.Visible = true;
                for (int i = 0; i < pages.Length; i++)
                {
                    if (i != categoryIndex) { pages[i].Visible = false; continue; }
                    pages[i].SetBounds(0, 0, Math.Max(100, hostPanel.ClientSize.Width), Math.Max(80, hostPanel.ClientSize.Height));
                    if (!pages[i].Visible) deferShowPage = pages[i];
                    else pages[i].Visible = true;
                }
            }

            LayoutPreviewCard();
            if (categoryIndex >= 0 && categoryIndex < pageModels.Length)
            {
                int pi = categoryIndex;
                PageModel pm = pageModels[pi];
                Panel p = pm.Panel;
                int savedScrollY = Math.Max(0, -p.AutoScrollPosition.Y);
                int availPageW = Math.Max(120, p.ClientSize.Width - S(6));
                int py = 0;
                if (pi == 5)
                {
                    LayoutStudioSubPanels(availPageW, ref py);
                }
                else
                {
                    for (int bi = 0; bi < pm.Blocks.Count; bi++)
                    {
                        int used = pm.Blocks[bi](0, py, availPageW);
                        py += used + S(18);
                    }
                }
                int totalH = Math.Max(0, py) + S(12);
                p.AutoScrollMinSize = new Size(0, totalH);
                int maxSc = Math.Max(0, totalH - Math.Max(60, p.ClientSize.Height));
                int applySc = Math.Min(savedScrollY, maxSc);
                p.AutoScrollPosition = new Point(0, applySc);
            }
            if (deferShowPage != null) { deferShowPage.Visible = true; deferShowPage = null; }
            if (searchDropPanel != null && searchDropPanel.Visible) PositionSearchDrop();
        }
        finally
        {
            if (deferShowPage != null && !deferShowPage.IsDisposed) deferShowPage.Visible = true;
            if (hostPanel != null) hostPanel.ResumeLayout(false);
            relayingOut = false;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        PerformFullRelayout();
        UpdatePreviewTimerState();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        PerformFullRelayout();
    }

    private const int WM_DPICHANGED = 0x02E0;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_DPICHANGED)
        {
            uint dpi = 96;
            try { dpi = GetDpiForWindow(this.Handle); } catch { dpi = (uint)(m.WParam.ToInt64() & 0xFFFF); }
            float newScale = Math.Max(0.75f, dpi / 96f);
            if (Math.Abs(newScale - dpiScale) > 0.01f)
            {
                dpiScale = newScale;
                PerformFullRelayout();
            }
        }
        base.WndProc(ref m);
    }

    // Test hooks for responsive verification
    internal void TestSetOuterSize(int w, int h, bool maximized)
    {
        if (maximized) { WindowState = FormWindowState.Maximized; }
        else { WindowState = FormWindowState.Normal; Size = new Size(w, h); }
        PerformFullRelayout();
    }

    internal Panel GetPagePanelForTest(int idx) { return pages[idx]; }
    internal Form GetGuideInstanceForTest() { return GuideForm.CurrentInstance; }

    private void CollectPanelsRecursive(Control root, List<Panel> outList)
    {
        foreach (Control c in root.Controls)
        {
            Panel p = c as Panel;
            if (p != null) outList.Add(p);
            CollectPanelsRecursive(c, outList);
        }
    }

    private bool IsLeafControl(Control c)
    {
        if (c is FlowLayoutPanel || c is StageBox) return false;
        if (c is ModernCard) return true; // ModernCard sub-tiles can sit side by side; top-level ModernCards also don't overlap
        if (c is Panel) return false;
        return true;
    }

    private void AuditVisibleSiblingsInTree(Control root, List<string> details, ref int overlapCount, ref int textClipCount, ref int oobCount, HashSet<string> seen)
    {
        List<Panel> containers = new List<Panel>();
        Panel selfP = root as Panel;
        if (selfP != null || root is Form) containers.Add(selfP);
        CollectPanelsRecursive(root, containers);
        foreach (Panel p in containers)
        {
            if (p == null || !IsChainVisible(p)) continue;
            List<Control> vis = new List<Control>();
            foreach (Control c in p.Controls) if (IsChainVisible(c)) vis.Add(c);
            if (p is ModernCard || p is FlowLayoutPanel)
            {
                foreach (Control c in vis)
                {
                    if (c.Left < -1 || c.Top < -1 || c.Right > p.ClientSize.Width + 1 || c.Bottom > p.ClientSize.Height + 1)
                    {
                        string okey = "OOB|" + c.GetHashCode() + "|" + c.Bounds + "|" + p.ClientSize;
                        if (seen.Add(okey))
                        {
                            oobCount++;
                            details.Add("OUT_OF_BOUNDS in " + p.GetType().Name + ": " + c.GetType().Name + " '" + c.Text + "' " + c.Bounds + " vs parent " + p.ClientSize);
                        }
                    }
                }
            }
            for (int i = 0; i < vis.Count; i++)
            {
                for (int j = i + 1; j < vis.Count; j++)
                {
                    Control a = vis[i], b = vis[j];
                    Rectangle ra = a.Bounds, rb = b.Bounds;
                    Rectangle inter = Rectangle.Intersect(ra, rb);
                    if (!inter.IsEmpty && inter.Width > 2 && inter.Height > 2)
                    {
                        string key = p.GetType().Name + "|" + a.GetHashCode() + "|" + b.GetHashCode() + "|" + inter;
                        if (seen.Add(key))
                        {
                            overlapCount++;
                            if (details.Count < 60)
                                details.Add("OVERLAP in " + p.GetType().Name + ": " + a.GetType().Name + " '" + a.Text + "' " + ra + " <-> " + b.GetType().Name + " '" + b.Text + "' " + rb);
                        }
                    }
                }
            }
        }
        AuditLabelsAndEnd(root, details, ref overlapCount, ref textClipCount, ref oobCount, seen);
    }

    private void AuditLabelsAndEnd(Control root, List<string> details, ref int overlapCount, ref int textClipCount, ref int oobCount, HashSet<string> seen)
    {
        CheckLabelsRecursive(root, details, ref textClipCount);
    }

    internal string TestAuditLayout(out int overlapCount, out int textClipCount, out int oobCount)
    {
        List<string> details = new List<string>();
        HashSet<string> seen = new HashSet<string>();
        overlapCount = 0; textClipCount = 0; oobCount = 0;
        auditedTextWideOnce.Clear();
        int prevPage = categoryIndex;
        int prevSub = studioSubIndex;
        int prevMode = mode;
        for (int pi = 0; pi < pages.Length; pi++)
        {
            SetPageIndex(pi);
            PerformFullRelayout();
            AuditVisibleSiblingsInTree(this, details, ref overlapCount, ref textClipCount, ref oobCount, seen);
        }
        // Also audit all 4 Studio sub-pages so custom workshop cards pass the same zero-overlap/zero-clip gate.
        for (int sub = 0; sub < 4; sub++)
        {
            SetStudioSubIndex(sub);
            SetPageIndex(5);
            PerformFullRelayout();
            AuditVisibleSiblingsInTree(this, details, ref overlapCount, ref textClipCount, ref oobCount, seen);
        }
        for (int mm = 0; mm < 5; mm++)
        {
            SetPreviewMode(mm);
            PerformFullRelayout();
            AuditVisibleSiblingsInTree(this, details, ref overlapCount, ref textClipCount, ref oobCount, seen);
        }
        SetStudioSubIndex(prevSub);
        SetPageIndex(prevPage);
        SetPreviewMode(prevMode);
        PerformFullRelayout();
        return string.Join(" | ", details.ToArray());
    }

    private bool IsChainVisible(Control c)
    {
        Control cur = c;
        while (cur != null)
        {
            if (!cur.Visible) return false;
            cur = cur.Parent;
        }
        return true;
    }

    private static string ChainNames(Control c)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        Control cur = c;
        int n = 0;
        while (cur != null && n < 7) { sb.Append(cur.GetType().Name).Append(cur.Visible ? "(V)" : "(H)").Append(">"); cur = cur.Parent; n++; }
        sb.Append("Form");
        return sb.ToString();
    }

    internal string TestAuditCurrentView(out int overlapCount, out int textClipCount, out int oobCount)
    {
        List<string> details = new List<string>();
        HashSet<string> seen = new HashSet<string>();
        overlapCount = 0; textClipCount = 0; oobCount = 0;
        auditedTextWideOnce.Clear();
        PerformFullRelayout();
        AuditVisibleSiblingsInTree(this, details, ref overlapCount, ref textClipCount, ref oobCount, seen);
        return string.Join(" | ", details.ToArray());
    }


    private static readonly HashSet<int> auditedTextWideOnce = new HashSet<int>();

    private void CheckLabelsRecursive(Control root, List<string> details, ref int textClipCount)
    {
        foreach (Control c in root.Controls)
        {
            if (!IsChainVisible(c)) continue;
            Label l = c as Label;
            if (l != null && !string.IsNullOrEmpty(l.Text))
            {
                if (l.Height < 20 || l == lblPetNext) continue;
                Size sz = TextRenderer.MeasureText(l.Text, l.Font, new Size(0, 0), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                if (sz.Width > l.Width + 3)
                {
                    if (auditedTextWideOnce.Add(l.GetHashCode() ^ (l.Width << 8)))
                    {
                        textClipCount++;
                        if (details.Count < 60) details.Add("TEXT_WIDE '" + l.Text + "' need=" + sz.Width + " have=" + l.Width + " at " + l.Bounds + " chain=" + ChainNames(l));
                    }
                }
            }
            RoundButton rb = c as RoundButton;
            if (rb != null && !string.IsNullOrEmpty(rb.Text))
            {
                Size bsz = TextRenderer.MeasureText(rb.Text, rb.Font, new Size(0, 0), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                if (bsz.Width > rb.Width - 2)
                {
                    if (auditedTextWideOnce.Add(rb.GetHashCode() ^ (rb.Width << 8)))
                    {
                        textClipCount++;
                        if (details.Count < 60) details.Add("BTN_TEXT_WIDE '" + rb.Text + "' need=" + bsz.Width + " have=" + rb.Width + " at " + rb.Bounds + " chain=" + ChainNames(rb));
                    }
                }
            }
            CheckLabelsRecursive(c, details, ref textClipCount);
        }
    }


    private void ApplyModeSwitch(int m)
    {
        mode = m;
        if (m == 1)
        {
            sx = 154; sy = 104; svx = 0; svy = 0; sh = 0;
            sCurClip = "idle"; sClipClock = 0; sIdleClock = 0; sWalkStart = 0; sWalkOff = 0; sRunHold = 0;
        }
        if (m == 2) InitLocalYarnSim();
        if (m == 4) { actClock = 0; playing = true; }
        bool bioM = (m == 4);
        if (actFlow != null) actFlow.Visible = !bioM;
        if (lblActTry != null) lblActTry.Visible = !bioM;
        if (lblDirMid != null) lblDirMid.Visible = !bioM;
        foreach (KeyValuePair<string, RoundButton> kv in compassButtons) kv.Value.Visible = !bioM;
        foreach (KeyValuePair<double, RoundButton> kv in speedPills) kv.Value.Visible = !bioM;
        if (bPrevF != null) bPrevF.Visible = !bioM;
        if (bNextF != null) bNextF.Visible = !bioM;
        if (btnPlayPause != null) btnPlayPause.Visible = !bioM;
        if (lblFrameInfo != null) lblFrameInfo.Visible = !bioM;
        if (frameSlider != null) frameSlider.Visible = !bioM;
        if (petStageCard != null) petStageCard.Visible = (bioM && app.petSystemEnabled);
        if (bDesktopActBtn != null)
        {
            bDesktopActBtn.Text = bioM ? "演示一下" : "桌面演示";
        }
        if (bioM) RefreshPetStatsOnly();
        if (m == 3)
        {
            sDragging = false; sAutoDrag = false; sLift300 = 0; sSwing = 0; sSwingVel = 0; sSquash = 1f;
            sx = 154; sy = 138; svx = 0; svy = 0; sh = 0;
            sCurClip = "sit"; sClipClock = 0; lastShownIdx = -1;
        }
        RefreshCompassAndSpeedHighlights();
        UpdatePlayBtn();
        LayoutPreviewCard();
    }

    private void SetPreviewMode(int m)
    {
        ApplyModeSwitch(m);
        if (modeSeg != null && modeSeg.SelectedIndex != m)
        {
            syncing = true;
            modeSeg.SelectedIndex = m;
            syncing = false;
        }
    }

    private void SelectActionPreview(string clipKey)
    {
        SetPreviewMode(0);
        curAct = clipKey;
        if (clipKey == "bellyRub" || clipKey == "eat" || clipKey == "scratchBack") curDir8 = 2;
        actClock = 0; pauseAfterOneShot = 0;
        playing = true;
        RefreshCompassAndSpeedHighlights();
        UpdatePlayBtn();
    }

    private void TogglePlayPause()
    {
        playing = !playing;
        UpdatePlayBtn();
    }

    private void UpdatePlayBtn()
    {
        if (btnPlayPause != null) btnPlayPause.Text = playing ? "暂停" : "播放";
    }

    private void StepFrame(int delta)
    {
        if (mode != 0) SetPreviewMode(0);
        ClipDef def = Clips.All[curAct];
        int curIdx = GetPrevFrameIndex(def, curAct, curDir8);
        int ni = (curIdx + delta) % def.Count;
        if (ni < 0) ni += def.Count;
        actClock = (ni + 0.01) * def.Duration / def.Count / def.Speed;
    }

    private int GetPrevFrameIndex(ClipDef def, string clip, int dir8)
    {
        double localT = actClock * def.Speed;
        double phase = def.Loop ? (localT % def.Duration) / def.Duration : Math.Min(0.9999, Math.Max(0, localT / def.Duration));
        int idx = (int)(phase * def.Count);
        if (idx < 0) idx = 0;
        if (idx >= def.Count) idx = def.Count - 1;
        return idx;
    }

    private void RefreshCompassAndSpeedHighlights()
    {
        foreach (KeyValuePair<string, RoundButton> kv in compassButtons)
            kv.Value.ActiveStyle = (mode == 0 && int.Parse(kv.Key) == curDir8);
        foreach (KeyValuePair<double, RoundButton> kv in speedPills)
            kv.Value.ActiveStyle = Math.Abs(kv.Key - rateMul) < 0.001;
        for (int i = 0; i < actKeyOrder.Length && i < actButtons.Count; i++)
            actButtons[i].ActiveStyle = (mode == 0 && actKeyOrder[i] == curAct);

        lblModeHint.Text = mode == 0 ? "左盘转向 · 滑块逐帧"
            : (mode == 1 ? "移入舞台逗它"
            : (mode == 3 ? "按住头拖一拖" : (mode == 4 ? (app.petSystemEnabled ? "切换时段看作息" : "纯光标预览") : "拍球节奏实时看")));
        ApplyPetSystemVisuals();
    }

    private int pCacheStamp = -1;
    internal static Bitmap LoadBmpUnlocked(string fp)
    {
        using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(fp)))
        using (Image img = Image.FromStream(ms))
            return new Bitmap(img);
    }

    private Bitmap[] LoadPreviewFrames(string clip, int dir8)
    {
        AssetResolver.Init();
        int stampNow = AssetResolver.AssetStamp;
        if (pCacheCoat != app.coat || pCacheStamp != stampNow)
        {
            foreach (Bitmap[] arr in pCache.Values) foreach (Bitmap b in arr) if (b != null) b.Dispose();
            pCache.Clear();
            pCacheCoat = app.coat;
            pCacheStamp = stampNow;
        }
        ClipDef def = Clips.All[clip];
        int d = def.NDirs == 4 ? (dir8 & ~1) : dir8;
        string key = clip + "_" + d;
        Bitmap[] cached;
        if (pCache.TryGetValue(key, out cached)) return cached;

        Bitmap[] loaded;
        if (AssetResolver.IsProceduralActive(clip, app.framesDir, app.coat))
        {
            loaded = new Bitmap[def.Count];
            for (int i = 0; i < def.Count; i++)
            {
                string fp = ActionFx.BaseFramePath(app.framesDir, pCacheCoat, clip, i, def.Count, dir8);
                try { if (File.Exists(fp)) loaded[i] = LoadBmpUnlocked(fp); } catch { }
            }
        }
        else
        {
            List<string> paths = AssetResolver.ResolveFramePaths(app.framesDir, pCacheCoat, clip, dir8, def);
            int n = Math.Max(1, paths.Count);
            if (paths.Count == 0) n = def.Count;
            loaded = new Bitmap[n];
            for (int i = 0; i < n; i++)
            {
                string fp = paths.Count > 0 ? paths[Math.Min(i, paths.Count - 1)] : Path.Combine(app.framesDir, pCacheCoat, string.Format("idle_{0}_{1}.png", d, i % 16));
                try { if (File.Exists(fp)) loaded[i] = LoadBmpUnlocked(fp); } catch { }
            }
        }
        pCache[key] = loaded;
        while (pCache.Count > 10)
        {
            string first = null;
            foreach (string k in pCache.Keys) { if (k != key) { first = k; break; } }
            if (first == null) break;
            foreach (Bitmap b in pCache[first]) if (b != null) b.Dispose();
            pCache.Remove(first);
        }
        return loaded;
    }

    private void EnsureYarnImgs()
    {
        if (yarnImgs != null) return;
        yarnImgs = new Bitmap[32];
        for (int i = 0; i < 32; i++)
        {
            string fp = Path.Combine(app.framesDir, "common", "yarn_" + i + ".png");
            try { if (File.Exists(fp)) yarnImgs[i] = new Bitmap(fp); } catch { }
        }
    }

    private void InitLocalYarnSim()
    {
        EnsureYarnImgs();
        ybHomeX = 184; ybHomeY = 172; ybOffX = 0; ybOffY = 0; ybVx = 0; ybVy = 0; ybH = 0; ybVz = 0; ybRoll = 0;
        ybPlayTimer = 0; ybNextSwat = 0.6; ybClock = 0; ybKickPending = false; ybIdx = 0;
        sx = 154; sy = 104; svx = 0; svy = 0;
        for (int i = 0; i < ybTail.Length; i++)
            ybTail[i] = new PointF((float)(ybHomeX + i * 4), (float)(ybHomeY + i));
        sCurClip = "walk"; sClipClock = 0; ybHomeInitDone = true;
    }
    private bool ybHomeInitDone = false;
    private double pauseAfterOneShot = 0;

    private void OnPreviewTick(object sender, EventArgs e)
    {
        if (dirRail != null)
        {
            dirRail.AdvanceAnim(0.033);
            bool rShouldShow = dirRail.RailOpen || dirRail.OpenProgress > 0.01f;
            if (rShouldShow != dirRail.Visible) PerformFullRelayout();
        }
        DateTime now = DateTime.Now;
        double dt = (now - lastPrevTick).TotalSeconds;
        lastPrevTick = now;
        if (dt <= 0 || dt > 0.12) dt = 0.033;
        previewClock += dt;

        double zoom = GetStageZoom();
        if (mode == 0)
        {
            ClipDef def = Clips.All[curAct];
            if (playing)
            {
                double adv = (curAct == "walk" || curAct == "run") ? 1.0 : app.animSpeedScale;
                if (ActionFx.IsNewTrick(curAct)) adv *= app.trickAmpScale;
                actClock += dt * rateMul * adv;
                double scaledT = actClock * def.Speed;
                if (!def.Loop && scaledT >= def.Duration)
                {
                    actClock = def.Duration / def.Speed;
                    pauseAfterOneShot += dt;
                    if (pauseAfterOneShot >= 0.55) { actClock = 0; pauseAfterOneShot = 0; }
                }
                else pauseAfterOneShot = 0;
            }
            int idx = GetPrevFrameIndex(def, curAct, curDir8);
            if (idx != lastShownIdx || def.Count != lastShownCount)
            {
                lastShownIdx = idx; lastShownCount = def.Count;
                lblFrameInfo.Text = (idx + 1) + "/" + def.Count;
                syncing = true;
                frameSlider.Maximum = def.Count - 1;
                frameSlider.SetValueSilent(idx);
                syncing = false;
            }
        }
        else if (mode == 1)
        {
            StepFollowSim(dt, zoom);
        }
        else if (mode == 2)
        {
            if (!ybHomeInitDone) InitLocalYarnSim();
            StepYarnPreviewSim(dt, zoom);
        }
        else if (mode == 3)
        {
            StepStageDragSim(dt, zoom);
        }
        else if (mode == 4)
        {
            actClock += dt * rateMul;
        }
        petUiTickClock += dt;
        if (petUiTickClock >= 0.5) { petUiTickClock = 0; RefreshPetStatsOnly(); }

        stage.Invalidate();
    }

    private double GetStageZoom()
    {
        double zoom = 0.70 * (app.petCanvasPx / 380.0);
        if (zoom < 0.34) zoom = 0.34;
        if (zoom > 1.1) zoom = 1.1;
        return zoom;
    }

    private void OnStageDragMouseDown(float x, float y)
    {
        double z = GetStageZoom();
        double hx = sx, hy = sy - 30 * zoom;
        double dx = (x - hx) / (62 * z), dy = (y - hy) / (64 * z);
        if (dx * dx + dy * dy <= 1.6)
        {
            sDragging = true; sAutoDrag = false; sLastManual = previewClock;
            sGrabOffX = sx - x; sGrabOffY = sy - y;
            sMouseStageX = x; sMouseStageY = y;
            sLastMouseStage = new PointF(x, y);
            stage.Capture = true; stage.Cursor = Cursors.SizeAll;
        }
    }

    private double zoomTmp = 0.7;
    private double zoom { get { return GetStageZoom(); } }

    private void OnStageDragMouseMove(float x, float y, bool lmb)
    {
        sMouseStageX = x; sMouseStageY = y;
        if (sDragging)
        {
            double tx = x + sGrabOffX, ty = y + sGrabOffY;
            double vx = (tx - sx) / 0.033;
            sSwingVel += ((-tx * 0.0 + Clamp(-vx * 0.0006 * app.dragSwingScale, -0.5, 0.5) - sSwing) * 34.0 - 4.5 * sSwingVel) * 0.033;
            sx += (tx - sx) * 0.45; sy += (ty - sy) * 0.45;
            sx = Math.Max(40, Math.Min(308 - 40, sx));
            sy = Math.Max(58, Math.Min(212 - 32, sy));
            sLastManual = previewClock;
        }
        else
        {
            double hx = sx, hy = sy - 28 * zoom;
            stage.Cursor = (Math.Abs(x - hx) < 50 * zoom && Math.Abs(y - hy) < 48 * zoom) ? Cursors.Hand : Cursors.Default;
        }
        sLastMouseStage = new PointF(x, y);
    }

    private static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }

    private void OnStageDragMouseUp()
    {
        if (!sDragging) return;
        sDragging = false; sLastManual = previewClock;
        stage.Capture = false;
        sCurClip = "sit"; sClipClock = 0; sLift300 = 0;
    }

    private void StepStageDragSim(double dt, double zoom)
    {
        sLastManual += 0; // tracked against previewClock
        if (!sDragging)
        {
            // Periodic automatic lift demo every ~8s when user is idle
            double idleFor = previewClock - sLastManual;
            if (sAutoDrag)
            {
                sAutoT += dt;
                sCurClip = "drag";
                double tx = 154 + Math.Sin(sAutoT * 2.8) * 66;
                double ty = 122 + Math.Cos(sAutoT * 3.1) * 22;
                sSwingVel += ((-sSwing * 30.0) - 4.5 * sSwingVel + Math.Cos(sAutoT * 2.8) * 1.8) * dt;
                sSwing += sSwingVel * dt;
                sx += (tx - sx) * (1.0 - Math.Exp(-dt / 0.09));
                sy += (ty - sy) * (1.0 - Math.Exp(-dt / 0.09));
                sLift300 += (38.0 - sLift300) * (1.0 - Math.Exp(-dt / 0.14));
                if (sAutoT >= 3.0) { sAutoDrag = false; sCurClip = "sit"; sClipClock = 0; sLift300 = 0; }
            }
            else
            {
                if (idleFor > 5.5 && idleFor < 9.5)
                {
                    sAutoDrag = true; sAutoT = 0; sLastManual = previewClock - 0.1;
                }
                sCurClip = (curAct == "drag" ? "sit" : sCurClip);
                if (sCurClip != "sit") sCurClip = "sit";
                sLift300 += (0 - sLift300) * (1.0 - Math.Exp(-dt / 0.1));
                sSwing += (0 - sSwing) * (1.0 - Math.Exp(-dt / 0.1));
                sx += (154 - sx) * (1.0 - Math.Exp(-dt / 0.3));
                sy += (136 - sy) * (1.0 - Math.Exp(-dt / 0.3));
            }
        }
        else
        {
            sCurClip = "drag";
            double targetSx = sMouseStageX + sGrabOffX, targetSy = sMouseStageY + sGrabOffY;
            sx += (targetSx - sx) * 0.35; sy += (targetSy - sy) * 0.35;
            sx = Math.Max(40, Math.Min(308 - 40, sx));
            sy = Math.Max(58, Math.Min(212 - 32, sy));
            sSwingVel += ((-sSwing * 34.0) - 4.6 * sSwingVel + (targetSx - sx) * 0.05) * dt;
            sSwing += sSwingVel * dt;
            sLift300 += (42.0 - sLift300) * (1.0 - Math.Exp(-dt / 0.14));
        }
        sClipClock += dt * app.animSpeedScale * (sCurClip == "drag" ? 0.65 : 1.0);
        curAct = sCurClip;
        actClock = sClipClock;
        curDir8 = 0;
    }

    private void StepFollowSim(double dt, double zoom)
    {
        double tx, ty;
        bool mouseInside = mode == 1 && ((DateTime.Now - mouseLeaveTime).TotalSeconds < 2.0) && lastMouseInStage.X >= 0
            && lastMouseInStage.X < 308 && lastMouseInStage.Y >= 0 && lastMouseInStage.Y < 212;
        if (mouseInside) { tx = lastMouseInStage.X; ty = lastMouseInStage.Y; }
        else
        {
            tx = 154 + Math.Cos(previewClock * 1.9) * 104;
            ty = 112 + Math.Sin(previewClock * 3.4) * 48;
        }

        double maxSpd = app.maxSpeedBase * zoom, gain = 6.5 * app.followGainScale, tau = 0.09 * app.smoothTauScale;
        double dx = tx - sx, dy = ty - sy, dist = Math.Sqrt(dx * dx + dy * dy);
        double rem = Math.Max(0, dist - 24 * zoom);
        double desSpd = Math.Min(rem * gain, maxSpd);
        double desVx = dist > 1e-3 ? dx / dist * desSpd : 0, desVy = dist > 1e-3 ? dy / dist * desSpd : 0;
        double alpha = 1.0 - Math.Exp(-dt / Math.Max(0.02, tau));
        svx += (desVx - svx) * alpha; svy += (desVy - svy) * alpha;
        sx += svx * dt; sy += svy * dt;
        sx = Math.Max(45, Math.Min(308 - 45, sx));
        sy = Math.Max(48, Math.Min(212 - 36, sy));

        double speed = Math.Sqrt(svx * svx + svy * svy);
        if (speed > 20 * zoom)
        {
            double targetH = Math.Atan2(svx, svy);
            double diff = targetH - sh;
            while (diff > Math.PI) diff -= 2 * Math.PI;
            while (diff < -Math.PI) diff += 2 * Math.PI;
            sh += diff * (1 - Math.Exp(-dt / 0.18));
        }

        sClock += dt; sIdleClock += dt;
        double wantWalk = dist > 30 * zoom ? 1 : 0;
        sWalkStart = wantWalk > 0 ? sWalkStart + dt : 0;
        sWalkOff = (dist < 23 * zoom && speed < 80 * zoom) ? sWalkOff + dt : 0;
        sRunHold = (speed > app.runTriggerSpeed * zoom) ? sRunHold + dt : 0;

        if (sCurClip == "run") { if (speed < 400 * zoom) sCurClip = "walk"; }
        else if (sCurClip == "walk") { if (sRunHold > 0.14) sCurClip = "run"; else if (sWalkOff > 0.14) { sCurClip = "idle"; sIdleClock = 0; } }
        else if (sWalkStart > 0.10) { sCurClip = "walk"; sIdleClock = 0; }
        else if (sCurClip == "idle" && sIdleClock > app.idleToSitSec) { sCurClip = "sit"; sIdleClock = 0; }
        else if (sCurClip == "sit" && dist > 34 * zoom) { sCurClip = "walk"; }

        ClipDef def = Clips.All[sCurClip];
        double gh = (sCurClip == "walk") ? Math.Min(1.95, Math.Max(0.4, speed / (120 * zoom))) : (sCurClip == "run" ? Math.Min(2.5, Math.Max(1.2, speed / (110 * zoom))) : 1.0);
        sGaitHz += (gh - sGaitHz) * (1 - Math.Exp(-dt / 0.12));
        double gaitAdv = sCurClip == "walk" ? sGaitHz * 0.72 : (sCurClip == "run" ? sGaitHz * 0.44 : app.animSpeedScale);
        sClipClock += dt * gaitAdv;
        curDir8 = ((int)Math.Round(sh / (Math.PI / 4.0)) % 8 + 8) % 8;
        if (sCurClip != curAct) { curAct = sCurClip; actClock = sClipClock; lastShownIdx = -1; }
        else actClock = sClipClock;

        int idx = GetPrevFrameIndex(def, sCurClip, curDir8);
        if (idx != lastShownIdx || def.Count != lastShownCount)
        {
            lastShownIdx = idx; lastShownCount = def.Count;
            lblFrameInfo.Text = (idx + 1) + "/" + def.Count;
        }
    }

    private void StepYarnPreviewSim(double dt, double zoom)
    {
        double a = -0.78;
        double targetX = ybHomeX - Math.Sin(a) * 50 * zoom;
        double targetY = ybHomeY - Math.Cos(a) * 28 * zoom;
        double dx = targetX - sx, dy = targetY - sy, dist = Math.Sqrt(dx * dx + dy * dy);
        bool settled = dist < 5 * zoom;
        double maxSpd = 380 * zoom, gain = settled ? 8.0 : 3.4, tau = 0.14;
        double rem = Math.Max(0, dist - (settled ? 2 : 8) * zoom);
        double desSpd = Math.Min(rem * gain, maxSpd);
        double desVx = dist > 1e-3 ? dx / dist * desSpd : 0, desVy = dist > 1e-3 ? dy / dist * desSpd : 0;
        double alpha = 1 - Math.Exp(-dt / tau);
        svx += (desVx - svx) * alpha; svy += (desVy - svy) * alpha;
        sx += svx * dt; sy += svy * dt;

        ybClock += dt;
        ybPlayTimer += dt;
        if (settled)
        {
            sh = a;
            if (sCurClip == "walk") { sCurClip = "sit"; sClipClock = 0; }
            bool isPaw = sCurClip == "pawLeft" || sCurClip == "pawRight" || sCurClip == "pawBoth";
            if (!isPaw && sCurClip != "meow" && ybPlayTimer >= ybNextSwat)
            {
                ybPlayTimer = 0;
                ybNextSwat = (1.8 + yRng.NextDouble() * 1.4) * app.yarnTempoScale;
                double r = yRng.NextDouble();
                if (r < 0.85)
                {
                    sCurClip = (ybAlt++ % 2 == 0) ? "pawLeft" : "pawRight";
                    if (r < 0.2) sCurClip = "pawBoth";
                    ybKickPending = true; ybKickTimer = 0; ybKickStr = sCurClip == "pawBoth" ? 1.4 : 1.05;
                    sClipClock = 0;
                }
                else
                {
                    sCurClip = "meow"; ybNextSwat = 1.4 * app.yarnTempoScale; sClipClock = 0;
                }
            }
        }
        else
        {
            sCurClip = "walk";
            double targetH = Math.Atan2(svx, svy);
            double diff = targetH - sh;
            while (diff > Math.PI) diff -= 2 * Math.PI; while (diff < -Math.PI) diff += 2 * Math.PI;
            sh += diff * (1 - Math.Exp(-dt / 0.2));
        }

        double k = 22.0, damp = 3.6;
        double ax = -k * ybOffX - damp * ybVx, ay = -k * ybOffY - damp * ybVy;
        ybVx += ax * dt; ybVy += ay * dt;
        ybOffX += ybVx * dt; ybOffY += ybVy * dt;
        if (ybKickPending)
        {
            ybKickTimer += dt;
            if (ybKickTimer >= 0.14)
            {
                ybKickPending = false;
                double fx = ybHomeX + ybOffX, fy = ybHomeY + ybOffY;
                double cgx = sx - Math.Sin(sh) * 42 * zoom, cgy = sy + (86 - Math.Cos(sh) * 26) * zoom;
                double ddx = fx - cgx, ddy = (fy - cgy) * 1.6;
                double len = Math.Max(1e-3, Math.Sqrt(ddx * ddx + ddy * ddy));
                ybVx += ddx / len * 300 * zoom * ybKickStr; ybVy += ddy / len * 300 * zoom * ybKickStr;
                double hop = 150 * zoom * ybKickStr;
                if (hop > ybVz) ybVz = hop;
            }
        }
        if (ybH > 0 || ybVz != 0)
        {
            ybVz -= 1250 * zoom * dt; ybH += ybVz * dt;
            if (ybH <= 0) { ybH = 0; if (ybVz < -40 * zoom) ybVz = -ybVz * 0.38; else ybVz = 0; }
        }
        double stepDx = ybOffX - ybPrevOffX; ybPrevOffX = ybOffX;
        ybRoll += stepDx / (20.0 * zoom);
        int ridx = (int)Math.Round(ybRoll / (2 * Math.PI) * 32) % 32; if (ridx < 0) ridx += 32;
        ybIdx = ridx;

        float seg = (float)(5.2 * zoom);
        float bx0 = (float)(ybHomeX + ybOffX), by0 = (float)(ybHomeY + ybOffY);
        ybTail[0] = new PointF(bx0, by0);
        for (int i = 1; i < ybTail.Length; i++)
        {
            float px0 = ybTail[i - 1].X, py0 = ybTail[i - 1].Y;
            float tdx2 = ybTail[i].X - px0, tdy2 = ybTail[i].Y - py0;
            float d = (float)Math.Sqrt(tdx2 * tdx2 + tdy2 * tdy2);
            if (d < 1e-3f) { tdx2 = seg; tdy2 = 0; d = seg; }
            float sway = (float)(Math.Sin(ybClock * 3.2 + i * 0.65) * 0.45 * zoom);
            ybTail[i] = new PointF(px0 + tdx2 / d * seg - sway, py0 + tdy2 / d * seg + sway * 0.5f);
        }

        curAct = sCurClip;
        int animDir8 = ((int)Math.Round(sh / (Math.PI / 4.0)) % 8 + 8) % 8;
        curDir8 = animDir8;
        sClipClock += dt * app.animSpeedScale;
        actClock = sClipClock;
        ClipDef def = Clips.All[sCurClip];
        int idx = GetPrevFrameIndex(def, sCurClip, animDir8);
        if (idx != lastShownIdx || def.Count != lastShownCount)
        {
            lastShownIdx = idx; lastShownCount = def.Count;
            lblFrameInfo.Text = (idx + 1) + "/" + def.Count;
        }
        if (!def.Loop && actClock * def.Speed >= def.Duration) sClipClock = 0;
    }
    private double ybPrevOffX = 0;

    private void RenderStage(Graphics g, Rectangle r)
    {
        if (mode == 4) { RenderStageBio(g, r); return; }
        double zoom = GetStageZoom();
        string clipDraw = curAct;
        int dirDraw = curDir8;
        double groundX, groundY;

        if (mode == 0)
        {
            groundX = r.Width * 0.5; groundY = r.Height * 0.80;
        }
        else
        {
            groundX = sx - Math.Sin(sh) * 42 * zoom;
            groundY = sy + (86 - Math.Cos(sh) * 26) * zoom;
        }

        if (mode == 2) { EnsureYarnImgs(); DrawStageYarnShadowAndString(g, zoom); }

        using (Brush shB = new SolidBrush(Color.FromArgb(24, 0, 0, 0)))
            g.FillEllipse(shB, (float)(groundX - 34 * zoom), (float)(groundY - 8 * zoom), (float)(68 * zoom), (float)(14 * zoom));

        ClipDef def = Clips.All[clipDraw];
        Bitmap[] arr = LoadPreviewFrames(clipDraw, dirDraw);
        int idx = GetPrevFrameIndex(def, clipDraw, dirDraw);
        Bitmap bmp = (arr != null && idx >= 0 && idx < arr.Length) ? arr[idx] : null;
        if (bmp != null)
        {
            float fw = (float)(300 * zoom), fh = (float)(300 * zoom);
            float fx = (float)(groundX - 150 * zoom), fy = (float)(groundY - 240 * zoom);
            if (AssetResolver.IsProceduralActive(clipDraw, app.framesDir, app.coat))
            {
                double ph = (actClock * def.Speed) / Math.Max(0.01, def.Duration);
                if (clipDraw == "drag" && (mode == 3 || mode == 0)) ph = (actClock / Math.Max(0.01, def.Duration));
                GraphicsState pgs = g.Save();
                g.TranslateTransform(fx, fy);
                ActionFx.DrawProcedural(g, clipDraw, bmp, (int)Math.Round(300 * zoom), ph, previewClock,
                    mode == 3 ? sSwing : (0.22 * Math.Sin(previewClock * 3.2)), mode == 3 ? (float)sLift300 : 34f, 1f,
                    false, app.coat, app.trickAmpScale, dirDraw);
                g.Restore(pgs);
            }
            else
            {
                g.DrawImage(bmp, new RectangleF(fx, fy, fw, fh));
            }
        }
        if (mode == 3 && (sDragging || sAutoDrag))
        {
            ActionFx.DrawBubble(g, "喵呜~ 轻点拎我呀", (float)groundX, (float)Math.Max(4, groundY - 176 * zoom), UiStyle.Accent);
        }

        if (mode == 1)
        {
            float cx, cy;
            bool mouseInside = ((DateTime.Now - mouseLeaveTime).TotalSeconds < 2.0) && lastMouseInStage.X >= 0;
            if (mouseInside) { cx = lastMouseInStage.X; cy = lastMouseInStage.Y; }
            else { cx = (float)(154 + Math.Cos(previewClock * 1.9) * 104); cy = (float)(112 + Math.Sin(previewClock * 3.4) * 48); }
            using (Pen p = new Pen(Color.FromArgb(120, 30, 30, 30), 1.5f)) using (Brush b = new SolidBrush(Color.White))
            {
                g.FillEllipse(b, cx - 5, cy - 5, 10, 10);
                g.DrawEllipse(p, cx - 5, cy - 5, 10, 10);
            }
        }

        if (mode == 2) DrawStageYarnBall(g, zoom);
    }


    private string GetStageBioClipForPhase(string ph)
    {
        if (ph == "sleep") return "sleep";
        if (ph == "nap") return "bellyRub";
        if (ph == "meal") return "eat";
        return "tailWag";
    }

    private void RenderStageBio(Graphics g, Rectangle r)
    {
        if (!app.petSystemEnabled)
        {
            using (SolidBrush bgB = new SolidBrush(GroundTheme.Ground)) g.FillRectangle(bgB, r);
            Bitmap[] arr0 = LoadPreviewFrames("idle", 2);
            ClipDef def0 = Clips.All["idle"];
            double lt0 = actClock * def0.Speed;
            double np0 = (lt0 % def0.Duration) / Math.Max(0.01, def0.Duration);
            int idx0 = (int)(np0 * def0.Count);
            if (idx0 < 0) idx0 = 0; if (idx0 >= def0.Count) idx0 = def0.Count - 1;
            Bitmap bmp0 = (arr0 != null && idx0 >= 0 && idx0 < arr0.Length) ? arr0[idx0] : null;
            float zoomP = (float)Math.Max(0.58, Math.Min(1.18, r.Height * 0.62 / 165.0));
            float gx = r.Width * 0.5f, gy = r.Height - S(24);
            using (SolidBrush sh0 = new SolidBrush(Color.FromArgb(24, 0, 0, 0)))
                g.FillEllipse(sh0, gx - 32f * zoomP, gy - 3f, 64f * zoomP, 11f);
            if (bmp0 != null) g.DrawImage(bmp0, new RectangleF(gx - 150f * zoomP, gy - 240f * zoomP, 300f * zoomP, 300f * zoomP));
            return;
        }
        double effMin = app.GetEffectiveMinutesOfDay();
        string lbl, mk, mn, nx;
        string ph = BioPet.EvaluatePhase(effMin, app.bioWakeHour, app.bioSleepHour, out lbl, out mk, out mn, out nx);
        string clockText = (app.IsUsingSimClock() ? "模拟 " : "系统 ") + BioPet.FormatHour(effMin / 60.0);
        BioPet.DrawStageBackdrop(g, r, ph, clockText, lbl, app.petUiStyle);

        string clipDraw = GetStageBioClipForPhase(ph);
        ClipDef def = Clips.All[clipDraw];
        Bitmap[] arr = LoadPreviewFrames(clipDraw, 2);
        double localT = actClock * def.Speed * (ActionFx.IsNewTrick(clipDraw) ? app.trickAmpScale : 1.0);
        double normPhase = (localT % def.Duration) / Math.Max(0.01, def.Duration);
        int idx = (int)(normPhase * def.Count);
        if (idx < 0) idx = 0; if (idx >= def.Count) idx = def.Count - 1;
        Bitmap bmp = (arr != null && idx >= 0 && idx < arr.Length) ? arr[idx] : null;
        if (bmp == null) return;

        float zoomB = 0.73f;
        float groundX = r.Width * 0.5f, groundY = r.Height - 42f;
        float fx = groundX - 150f * zoomB, fy = groundY - 240f * zoomB;
        using (SolidBrush shB = new SolidBrush(Color.FromArgb(22, 0, 0, 0)))
            g.FillEllipse(shB, groundX - 30f * zoomB, groundY - 3f, 60f * zoomB, 10f);

        if (AssetResolver.IsProceduralActive(clipDraw, app.framesDir, app.coat))
        {
            GraphicsState pgs = g.Save();
            g.TranslateTransform(fx, fy);
            ActionFx.DrawProcedural(g, clipDraw, bmp, (int)Math.Round(300 * zoomB), localT / def.Duration, previewClock,
                0f, 0f, 1f, false, app.coat, app.trickAmpScale, 2);
            g.Restore(pgs);
        }
        else g.DrawImage(bmp, new RectangleF(fx, fy, 300f * zoomB, 300f * zoomB));

        // Bubble in identity coordinates so GDI+ box and GDI text align pixel-perfectly
        string bub = "";
        if (ph == "meal") bub = "到饭点啦，开饭开饭";
        else if (ph == "sleep") bub = "晚安喵，做个好梦~";
        else if (ph == "nap") bub = "午后小憩，晒晒肚皮";
        else if (ph == "windDown") bub = "伸个懒腰，准备睡觉";
        if (bub != "") ActionFx.DrawBubble(g, bub, groundX, 66f, ph == "sleep" ? Color.FromArgb(130, 128, 210) : Color.FromArgb(235, 175, 44), app.petUiStyle == 1);

        // Bottom HUD badge in screen coordinates
        Rectangle hr = new Rectangle(10, r.Height - 30, r.Width - 20, 24);
        string stTxt = BioPet.ShortStatus(ph, clipDraw, app.petHunger, app.petEnergy, app.petMood);
        BioPet.DrawStageBottomHud(g, hr, app.GetPetLevel(), app.petHunger, app.petEnergy, stTxt, app.petUiStyle);
    }

    private void DrawStageYarnShadowAndString(Graphics g, double zoom)
    {
        double fx = ybHomeX + ybOffX, fy = ybHomeY + ybOffY;
        float sx0 = (float)fx, sy0 = (float)fy;
        float yarnR = (float)(20 * zoom);
        float shScale = (float)(1.0 - Math.Min(0.35, ybH / (90 * zoom)));
        using (SolidBrush sb = new SolidBrush(Color.FromArgb(34, 0, 0, 0)))
            g.FillEllipse(sb, sx0 - yarnR * 1.05f * shScale, sy0 - yarnR * 0.36f * shScale, yarnR * 2.1f * shScale, yarnR * 0.72f * shScale);

        PointF[] pts = new PointF[ybTail.Length];
        for (int i = 0; i < pts.Length; i++) pts[i] = ybTail[i];
        using (Pen halo = new Pen(Color.FromArgb(246, 246, 243), (float)(5.2 * zoom)))
        {
            halo.StartCap = LineCap.Round; halo.EndCap = LineCap.Round; halo.LineJoin = LineJoin.Round;
            g.DrawCurve(halo, pts, 0.45f);
        }
        using (Pen gold = new Pen(Color.FromArgb(233, 181, 58), (float)(2.6 * zoom)))
        {
            gold.StartCap = LineCap.Round; gold.EndCap = LineCap.Round; gold.LineJoin = LineJoin.Round;
            g.DrawCurve(gold, pts, 0.45f);
        }
    }

    private void DrawStageYarnBall(Graphics g, double zoom)
    {
        if (yarnImgs == null || yarnImgs[ybIdx] == null) return;
        double fx = ybHomeX + ybOffX, fy = ybHomeY + ybOffY;
        double yarnR = 20 * zoom;
        float dw = (float)(120.0 * (yarnR / 26.0));
        float cx = (float)fx, cy = (float)(fy - ybH - yarnR * 0.92);
        g.DrawImage(yarnImgs[ybIdx], cx - dw / 2, cy - dw / 2, dw, dw);
    }

    // ---------------- Sync ----------------

    private void SyncFromApp()
    {
        syncing = true;
        try
        {
            SetSliderAndLabel("maxSpeed", (int)app.maxSpeedBase, "px/s", 1);
            SetSliderAndLabel("gainScale", (int)Math.Round(app.followGainScale * 100), "×", 100);
            SetSliderAndLabel("smoothTau", (int)Math.Round(app.smoothTauScale * 100), "×", 100);
            SetSliderAndLabel("runSpeed", (int)app.runTriggerSpeed, "px/s", 1);
            SetSliderAndLabel("awaySpeed", (int)app.awaySpeedBase, "px/s", 1);
            SetSliderAndLabel("awayReturnSec", (int)Math.Round(app.awayReturnSec * 10), "s", 10);
            SetSliderAndLabel("petSize", app.petCanvasPx, "px", 1);
            SetSliderAndLabel("animSpeed", (int)Math.Round(app.animSpeedScale * 100), "×", 100);
            SetSliderAndLabel("idleToSit", (int)Math.Round(app.idleToSitSec * 10), "秒", 10);
            SetSliderAndLabel("sitToLie", (int)Math.Round(app.sitToLieSec * 10), "秒", 10);
            SetSliderAndLabel("trickSec", (int)app.randomTrickSec, "秒", 1);
            SetSliderAndLabel("yarnTempo", (int)Math.Round(app.yarnTempoScale * 100), "×", 100);
            SetSliderAndLabel("dragSwingScale", (int)Math.Round(app.dragSwingScale * 100), "×", 100);
            SetSliderAndLabel("dragHoldSec", (int)Math.Round(app.dragHoldSec * 10), "s", 10);
            SetSliderAndLabel("trickAmp", (int)Math.Round(app.trickAmpScale * 100), "×", 100);
            SetSliderAndLabel("leapMinDist", (int)Math.Round(app.leapMinDist), "px", 1);
            SetSliderAndLabel("leapProb", (int)Math.Round(app.leapProb * 100), "%", 1);
            SetSliderAndLabel("loafStillSec", (int)Math.Round(app.loafStillSec), "秒", 1);
            if (segScratchMode != null) segScratchMode.SelectedIndex = Math.Max(0, Math.Min(2, app.scratchMode));
            SetSliderAndLabel("bioWakeHour", app.bioWakeHour, "点", 1);
            SetSliderAndLabel("bioSleepHour", app.bioSleepHour, "点", 1);
            SetSliderAndLabel("bioSimHour", (int)Math.Round(app.bioSimHour * 4), "时", 4);
            if (cbBioPreset != null) cbBioPreset.SelectedIndex = Math.Max(0, Math.Min(2, app.bioPreset));

            sliders["dotSize"].SetValueSilent((int)Math.Round(app.dotSizeRatio * 100));
            valLabels["dotSize"].Text = "基准比例 " + app.dotSizeRatio.ToString("0.00");

            checks["awayEnabled"].Checked = app.awayEnabled;
            checks["dotEnabled"].Checked = app.IsDotCursorOn();
            checks["catVisible"].Checked = app.catVisible;
            checks["autoStart"].Checked = app.IsAutoStartPublic();
            checks["clickPaw"].Checked = app.clickPawEnabled;
            checks["randomTrick"].Checked = app.randomTrickEnabled;
            checks["trickStretch"].Checked = app.trickStretchEnabled;
            checks["trickMeow"].Checked = app.trickMeowEnabled;
            checks["trickRoll"].Checked = app.trickRollEnabled;
            checks["trickBelly"].Checked = app.trickBellyEnabled;
            checks["trickTail"].Checked = app.trickTailEnabled;
            checks["trickEat"].Checked = app.trickEatEnabled;
            checks["trickScratch"].Checked = app.trickScratchEnabled;
            checks["trickLeap"].Checked = app.trickLeapEnabled;
            checks["trickPurr"].Checked = app.trickPurrEnabled;
            checks["trickPounce"].Checked = app.trickPounceEnabled;
            checks["trickFaceWash"].Checked = app.trickFaceWashEnabled;
            checks["trickLoaf"].Checked = app.trickLoafEnabled;
            checks["trickSpin"].Checked = app.trickSpinEnabled;
            checks["trickYawn"].Checked = app.trickYawnEnabled;
            checks["trickBunny"].Checked = app.trickBunnyEnabled;
            checks["sleepEnabled"].Checked = app.sleepEnabled;
            checks["circleEnabled"].Checked = app.circleEnabled;
            checks["dragEnabled"].Checked = app.dragEnabled;
            checks["dragHintCursor"].Checked = app.dragHintCursor;
            if (checks.ContainsKey("petSystemEnabled")) checks["petSystemEnabled"].Checked = app.petSystemEnabled;
            checks["bioEnabled"].Checked = app.bioEnabled;
            checks["bioSimTime"].Checked = app.bioSimTime;
            checks["petHudEnabled"].Checked = app.petHudEnabled;
            checks["portalEnabled"].Checked = app.portalEnabled;
            if (checks.ContainsKey("portalSound")) checks["portalSound"].Checked = app.portalSoundEnabled;
            if (checks.ContainsKey("soundEnabled")) checks["soundEnabled"].Checked = app.soundEnabled;
            if (checks.ContainsKey("trigLeftClick")) checks["trigLeftClick"].Checked = app.trigLeftClick;
            if (checks.ContainsKey("trigRightClick")) checks["trigRightClick"].Checked = app.trigRightClick;
            if (checks.ContainsKey("trigMiddleClick")) checks["trigMiddleClick"].Checked = app.trigMiddleClick;
            if (checks.ContainsKey("trigScroll")) checks["trigScroll"].Checked = app.trigScroll;
            if (checks.ContainsKey("trigVolume")) checks["trigVolume"].Checked = app.trigVolume;
            if (checks.ContainsKey("trigGentleShake")) checks["trigGentleShake"].Checked = app.trigGentleShake;
            if (checks.ContainsKey("trigHardShake")) checks["trigHardShake"].Checked = app.trigHardShake;
            cbDragRelease.SelectedIndex = Math.Max(0, Math.Min(2, app.dragReleaseMode));
            cbLeftMode.SelectedIndex = Math.Max(0, Math.Min(3, app.leftClickMode));

            RefreshControlsLight();
            RefreshPetStatsOnly();
        }
        finally { syncing = false; }
    }

    private void SetSliderAndLabel(string key, int intVal, string unit, double div)
    {
        NiceSlider s = sliders[key];
        s.SetValueSilent(intVal);
        valLabels[key].Text = (key == "bioSimHour" || key == "bioWakeHour" || key == "bioSleepHour") ? BioPet.FormatHour(intVal / div) : FormatVal(intVal / div, unit);
    }

    private void RefreshControlsLight()
    {
        if (skinCards != null)
            foreach (SkinCard c in skinCards) c.Selected = c.CoatKey == app.coat;
        if (colorSwatches != null)
        {
            Color cur = Color.White;
            try { cur = ColorTranslator.FromHtml(app.dotColorHex); } catch { }
            for (int i = 0; i < colorSwatches.Length; i++)
            {
                Color swc2 = colorSwatches[i].SwColor;
                bool match = swc2.ToArgb() == cur.ToArgb();
                colorSwatches[i].IsSelected = match;
                colorSwatches[i].Invalidate();
            }
        }
        if (checks.ContainsKey("dotEnabled")) checks["dotEnabled"].Checked = app.IsDotCursorOn();
        bool oldSync = syncing;
        syncing = true;
        try
        {
            if (segDotStyle != null) SyncCursorStyleSeg();
            SyncCustomCursorPickDropdown();
        }
        finally { syncing = oldSync; }
        bool dotSwVisible = app.dotStyle == "dot";
        bool curVis = app.dotStyle == "custom";
        bool modeChanged = (dotSwVisible != lastDotSwatchVisible) || (curVis != lastCustomCursorVis);
        lastCustomCursorVis = curVis;
        if (modeChanged)
        {
            lastDotSwatchVisible = dotSwVisible;
            PerformFullRelayout();
        }
        SyncPresetHighlights();
        if (checks.ContainsKey("catVisible")) checks["catVisible"].Checked = app.catVisible;
        if (checks.ContainsKey("soundEnabled")) checks["soundEnabled"].Checked = app.soundEnabled;
        if (checks.ContainsKey("trigLeftClick")) checks["trigLeftClick"].Checked = app.trigLeftClick;
        if (checks.ContainsKey("trigRightClick")) checks["trigRightClick"].Checked = app.trigRightClick;
        if (checks.ContainsKey("trigMiddleClick")) checks["trigMiddleClick"].Checked = app.trigMiddleClick;
        if (checks.ContainsKey("trigScroll")) checks["trigScroll"].Checked = app.trigScroll;
        if (checks.ContainsKey("trigVolume")) checks["trigVolume"].Checked = app.trigVolume;
        if (checks.ContainsKey("trigGentleShake")) checks["trigGentleShake"].Checked = app.trigGentleShake;
        if (checks.ContainsKey("trigHardShake")) checks["trigHardShake"].Checked = app.trigHardShake;
        if (origDock != null && !origDock.IsDisposed) origDock.SetSource(app.framesDir, app.coat);
        ApplyPetUiStyleVisuals();
    }

    internal void TestSetView(int tabIdx, int mMode, string clip)
    {
        SetPageIndex(tabIdx);
        if (navSeg != null) navSeg.SelectedIndex = tabIdx;
        if (mMode >= 0) SetPreviewMode(mMode);
        SyncFromApp();
        if (mMode == 0 && !string.IsNullOrEmpty(clip) && Clips.All.ContainsKey(clip))
        {
            curAct = clip; actClock = 0; playing = true;
            RefreshCompassAndSpeedHighlights(); UpdatePlayBtn();
        }
        Refresh();
    }

    private void UpdatePreviewTimerState()
    {
        if (pTimer == null) return;
        bool shouldRun = this.Visible && WindowState != FormWindowState.Minimized;
        if (shouldRun && !pTimer.Enabled)
        {
            lastPrevTick = DateTime.Now; // avoid dt spike after being paused while minimized/hidden
            pTimer.Start();
        }
        else if (!shouldRun && pTimer.Enabled)
        {
            pTimer.Stop();
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        UpdatePreviewTimerState();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        try { app.FlushPetCanvasSizeNow(); app.FlushPendingSettings(); } catch { }
        if (pTimer != null) { pTimer.Stop(); pTimer.Dispose(); pTimer = null; }
        foreach (Font ff in fontCache.Values) if (ff != null) ff.Dispose();
        fontCache.Clear();
        foreach (Image im in ownedImages) if (im != null) im.Dispose();
        ownedImages.Clear();
        try { tip.Dispose(); } catch { }
        foreach (Bitmap[] arr in pCache.Values) foreach (Bitmap b in arr) if (b != null) b.Dispose();
        pCache.Clear();
        if (yarnImgs != null) foreach (Bitmap b in yarnImgs) if (b != null) b.Dispose();
        base.OnFormClosed(e);
    }
}


internal class RoundedCardPanel : Panel
{
    public int Radius = 18;
    public RoundedCardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(248, 248, 250);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color outer = Parent != null ? Parent.BackColor : GroundTheme.Ground;
        using (SolidBrush ob = new SolidBrush(outer)) g.FillRectangle(ob, ClientRectangle);
        Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
        if (r.Width > 2 && r.Height > 2)
            using (GraphicsPath gp = UiStyle.RoundPath(r, Radius))
            using (SolidBrush ib = new SolidBrush(BackColor))
                g.FillPath(ib, gp);
        base.OnPaint(e);
    }
}

class PetStatBar : Control
{
    public string Caption = "";
    public string Suffix = "";
    public int Value = 50;
    public Color BarColor = Color.FromArgb(236, 166, 44);
    public int UiStyleMode = 0;

    public PetStatBar()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (UiStyleMode == 1)
        {
            using (Font cfA = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular))
            using (Font vfA = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular))
            {
                int capW = string.IsNullOrEmpty(Caption) ? 0 : TextRenderer.MeasureText(Caption, cfA).Width;
                int sufW = string.IsNullOrEmpty(Suffix) ? 0 : TextRenderer.MeasureText(Suffix, vfA).Width;
                int suffixWA = string.IsNullOrEmpty(Suffix) ? 0 : sufW + 8;
                int trackXA = Math.Min(Math.Max(44, Width - suffixWA - 40), Math.Max(52, capW + 8));
                trackXA = Math.Min(trackXA, Math.Max(20, Width - suffixWA - 28));
                int trackWA = Math.Max(20, Width - trackXA - suffixWA - 4);
                TextRenderer.DrawText(g, Caption, cfA, new Rectangle(0, 0, Math.Max(10, trackXA - 8), Height),
                    Color.FromArgb(255, 60, 60, 67), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
                int ty = Math.Max(0, (Height - 6) / 2);
                using (GraphicsPath trk = UiStyle.RoundPath(new Rectangle(trackXA, ty, trackWA, 6), 3))
                using (SolidBrush tbA = new SolidBrush(Color.FromArgb(24, 0, 0, 0)))
                    g.FillPath(tbA, trk);
                float ratioA = Math.Max(0, Math.Min(100, Value)) / 100f;
                if (ratioA > 0)
                {
                    int fw = Math.Min(trackWA, Math.Max(6, (int)Math.Round(trackWA * ratioA)));
                    using (GraphicsPath fp = UiStyle.RoundPath(new Rectangle(trackXA, ty, fw, 6), 3))
                    using (SolidBrush fbA = new SolidBrush(BarColor))
                        g.FillPath(fbA, fp);
                }
                TextRenderer.DrawText(g, Suffix, vfA, new Rectangle(trackXA + trackWA + 6, 0, sufW + 6, Height),
                    Color.FromArgb(255, 130, 132, 140), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            }
            return;
        }
        using (Font cf = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular))
        using (Font vf = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
        {
            int capWc = string.IsNullOrEmpty(Caption) ? 0 : TextRenderer.MeasureText(Caption, cf).Width;
            int sufWc = string.IsNullOrEmpty(Suffix) ? 0 : TextRenderer.MeasureText(Suffix, vf).Width;
            int suffixW = string.IsNullOrEmpty(Suffix) ? 0 : sufWc + 8;
            int trackX = Math.Min(Math.Max(44, Width - suffixW - 40), Math.Max(52, capWc + 8));
            trackX = Math.Min(trackX, Math.Max(20, Width - suffixW - 28));
            int trackW = Math.Max(20, Width - trackX - suffixW - 4);
            TextRenderer.DrawText(g, Caption, cf, new Rectangle(0, 0, Math.Max(10, trackX - 8), Height),
                Color.FromArgb(92, 88, 84), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            int barH = Math.Max(6, Math.Min(10, Height - 4));
            int ty = Math.Max(0, (Height - barH) / 2);
            using (SolidBrush track = new SolidBrush(Color.FromArgb(236, 237, 241)))
                g.FillRectangle(track, trackX, ty, trackW, barH);
            float ratio = Math.Max(0, Math.Min(100, Value)) / 100f;
            if (ratio > 0)
            {
                int fw = Math.Min(trackW, Math.Max(6, (int)Math.Round(trackW * ratio)));
                using (SolidBrush fill = new SolidBrush(BarColor))
                    g.FillRectangle(fill, trackX, ty, fw, barH);
            }
            TextRenderer.DrawText(g, Suffix, vf, new Rectangle(trackX + trackW + 6, 0, sufWc + 6, Height),
                Color.FromArgb(90, 84, 78), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }
}
