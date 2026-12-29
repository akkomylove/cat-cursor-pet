using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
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
    public bool ShowTitle { get { return !string.IsNullOrEmpty(Title); } }
    public ModernCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color outer = Parent != null ? Parent.BackColor : UiStyle.WindowBg;
        using (SolidBrush ob = new SolidBrush(outer)) e.Graphics.FillRectangle(ob, ClientRectangle);
        Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
        using (GraphicsPath gp = UiStyle.RoundPath(r, 14))
        {
            using (SolidBrush b = new SolidBrush(Color.White)) e.Graphics.FillPath(b, gp);
            using (Pen p = new Pen(UiStyle.Line, 1f)) e.Graphics.DrawPath(p, gp);
        }
        if (!string.IsNullOrEmpty(Title))
            TextRenderer.DrawText(e.Graphics, Title, UiStyle.FH, new Rectangle(22, 14, Width - 44, 28), UiStyle.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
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
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, 40, 22), 11))
        using (SolidBrush track = new SolidBrush(on ? UiStyle.Accent : Color.FromArgb(212, 216, 224))) e.Graphics.FillPath(track, gp);
        using (SolidBrush sh = new SolidBrush(Color.FromArgb(34, 0, 0, 0)))
            e.Graphics.FillEllipse(sh, on ? 20 : 3, 4, 16, 16);
        using (SolidBrush thumb = new SolidBrush(Color.White))
            e.Graphics.FillEllipse(thumb, on ? 19 : 2, 3, 16, 16);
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
        int segW = (Width - 8) / n;
        int i = (x - 4) / Math.Max(1, segW);
        if (i < 0 || i >= n) return -1;
        return i;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent != null ? Parent.BackColor : UiStyle.WindowBg;
        using (SolidBrush pb = new SolidBrush(parentBg)) e.Graphics.FillRectangle(pb, ClientRectangle);
        Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath tp = UiStyle.RoundPath(track, 11))
        using (SolidBrush tb = new SolidBrush(UiStyle.TrackBg)) e.Graphics.FillPath(tb, tp);
        if (items == null || items.Length == 0) return;
        int n = items.Length;
        int innerW = Width - 8;
        int segW = innerW / n;
        for (int i = 0; i < n; i++)
        {
            Rectangle r = new Rectangle(4 + i * segW, 4, segW, Height - 8);
            if (i == sel)
            {
                using (GraphicsPath sp = UiStyle.RoundPath(new Rectangle(r.Left, r.Top + 1, r.Width - 1, r.Height - 1), 8))
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(24, 20, 20, 30))) e.Graphics.FillPath(sh, sp);
                using (GraphicsPath wp = UiStyle.RoundPath(new Rectangle(r.Left, r.Top, r.Width - 1, r.Height - 1), 8))
                using (SolidBrush wb = new SolidBrush(Color.White)) e.Graphics.FillPath(wb, wp);
            }
            else if (i == hoverIdx)
            {
                using (GraphicsPath hp = UiStyle.RoundPath(new Rectangle(r.Left, r.Top, r.Width - 1, r.Height - 1), 8))
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(160, 216, 219, 226))) e.Graphics.FillPath(hb, hp);
            }
            using (Font f = new Font("Microsoft YaHei UI", Font.Size == 0 ? 8.5f : (Font.Size >= 9f ? 9f : 8.5f), i == sel ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(e.Graphics, items[i], f, new Rectangle(r.Left, r.Top, r.Width - 1, r.Height - 1),
                    i == sel ? UiStyle.Ink : UiStyle.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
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
        set { active = value; Invalidate(); }
    }
    public bool PrimaryStyle
    {
        get { return primary; }
        set { primary = value; Invalidate(); }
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
        using (Brush br = new SolidBrush(bg))
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, Width, Height), Radius))
            e.Graphics.FillPath(br, gp);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, primary ? Color.White : UiStyle.Ink,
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
        using (Brush tb = new SolidBrush(Color.FromArgb(229, 231, 236)))
            e.Graphics.FillPath(tb, UiStyle.RoundPath(track, 3));
        double ratio = max > min ? (double)(val - min) / (max - min) : 0;
        int thumbX = 11 + (int)Math.Round(ratio * Math.Max(1, Width - 22));
        if (thumbX > 14)
        {
            Rectangle fill = new Rectangle(11, yMid - 2, thumbX - 11, 5);
            using (Brush fb = new SolidBrush(UiStyle.Accent))
                e.Graphics.FillPath(fb, UiStyle.RoundPath(fill, 3));
        }
        using (SolidBrush sh = new SolidBrush(Color.FromArgb(32, 0, 0, 0)))
            e.Graphics.FillEllipse(sh, thumbX - 8, yMid - 7, 18, 18);
        using (SolidBrush wb = new SolidBrush(Color.White))
        using (Pen wp = new Pen(UiStyle.Accent, 2.2f))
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
        using (SolidBrush bb = new SolidBrush(hover ? UiStyle.TonalHover : UiStyle.TonalBg)) e.Graphics.FillPath(bb, gp);
        string txt = (sel >= 0 && sel < Items.Count) ? Items[sel] : "";
        TextRenderer.DrawText(e.Graphics, txt, UiStyle.FBody, new Rectangle(12, 0, Width - 40, Height), UiStyle.Ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        using (Pen p = new Pen(UiStyle.Muted, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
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
        using (Brush b = new SolidBrush(Color.FromArgb(238, 239, 242)))
            e.Graphics.FillPath(b, UiStyle.RoundPath(new Rectangle(0, 0, Width, Height), 14));
        if (PaintStage != null) PaintStage(e.Graphics, ClientRectangle);
    }
}

internal class SettingsForm : Form
{
    private readonly PetAppContext app;
    private SegmentedControl navSeg, modeSeg;
    private Panel[] pages;
    private bool syncing = false;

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

    // Sim state (stage coordinates)
    private double sx = 154, sy = 104, svx = 0, svy = 0, sh = 0;
    private double sWalkStart = 0, sWalkOff = 0, sRunHold = 0, sIdleClock = 0, sClock = 0, sGaitHz = 1.0;
    private string sCurClip = "idle";
    private double sClipClock = 0;
    private PointF lastMouseInStage = new PointF(-1, -1);
    private DateTime mouseLeaveTime = DateTime.MinValue;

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
    private PetStatBar barHunger, barEnergy, barMood, barXp;
    private RoundButton btnPetStyleApple, btnPetStyleClassic;
    private Label lblBioStatus;
    private double petUiTickClock = 0;
    private SkinCard[] skinCards;
    private Button[] colorSwatches;
    private readonly Color[] swatchColors = {
        Color.FromArgb(255,255,255), Color.FromArgb(235,175,44), Color.FromArgb(244,154,193),
        Color.FromArgb(92,203,154), Color.FromArgb(90,169,230), Color.FromArgb(43,43,46)
    };

    public SettingsForm(PetAppContext app)
    {
        this.app = app;
        AutoScaleMode = AutoScaleMode.None;
        Text = "Cat Cursor 设置中心";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        ClientSize = new Size(1040, 818);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = UiStyle.WindowBg;
        Font = UiStyle.FBody;

        BuildHeader();
        BuildPages();
        BuildPreviewPanel();
        BuildBottomBar();

        SyncFromApp();
        DisableAutoSizeLabels(this);

        pTimer = new Timer();
        pTimer.Interval = 33;
        pTimer.Tick += OnPreviewTick;
        lastPrevTick = DateTime.Now;
        pTimer.Start();

        Activated += delegate { if (!syncing) RefreshControlsLight(); };
    }

    private static void DisableAutoSizeLabels(Control root)
    {
        foreach (Control c in root.Controls)
        {
            Label l = c as Label;
            if (l != null) { l.AutoSize = false; l.AutoEllipsis = false; l.UseCompatibleTextRendering = false; }
            if (c.HasChildren) DisableAutoSizeLabels(c);
        }
    }

    private Label MakeLabel(Control parent, string text, Font font, Color color, int x, int y, int w, int h, ContentAlignment align)
    {
        Label l = new Label();
        l.Text = text; l.Font = font; l.ForeColor = color;
        l.AutoSize = false; l.BackColor = Color.Transparent;
        l.TextAlign = align;
        l.SetBounds(x, y, w, h);
        parent.Controls.Add(l);
        return l;
    }

    private Panel MakeDivider(Control parent, int x, int y, int w)
    {
        Panel p = new Panel();
        p.BackColor = UiStyle.SoftLine;
        p.SetBounds(x, y, w, 1);
        parent.Controls.Add(p);
        return p;
    }

    private ToggleSwitch AddToggleRow(Control parent, string key, string text, string hint, int y, bool applyOn, int rowW = 648)
    {
        MakeLabel(parent, text, UiStyle.FH, UiStyle.Ink, 22, y, rowW - 158, 28, ContentAlignment.MiddleLeft);
        ToggleSwitch t = new ToggleSwitch();
        t.SetBounds(rowW - 62, y + 3, 40, 22);
        t.CheckedChanged += delegate { if (!syncing) { applyToggle(key, t.Checked, applyOn); } };
        parent.Controls.Add(t);
        checks[key] = t;
        if (!string.IsNullOrEmpty(hint))
            MakeLabel(parent, hint, UiStyle.FSmall, UiStyle.Muted, 22, y + 29, rowW - 78, 20, ContentAlignment.MiddleLeft);
        return t;
    }

    private delegate void ToggleApply(bool value);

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
        else if (key == "bioEnabled") app.bioEnabled = val;
        else if (key == "bioSimTime") app.bioSimTime = val;
        else if (key == "petHudEnabled") app.petHudEnabled = val;
        else if (key == "portalEnabled") app.SetPortalEnabledState(val);
        else if (key == "portalSound") app.SetPortalSoundEnabledState(val);
        AfterAnyChange();
        if (key == "dotEnabled" || key == "catVisible") RefreshControlsLight();
    }

    private void BuildHeader()
    {
        PictureBox catIcon = new PictureBox();
        catIcon.SetBounds(26, 20, 38, 38);
        catIcon.SizeMode = PictureBoxSizeMode.Zoom;
        catIcon.BackColor = UiStyle.WindowBg;
        catIcon.Image = MakeCatThumb("white", 76);
        Controls.Add(catIcon);

        MakeLabel(this, "Cat Cursor 设置中心", UiStyle.FTitle, UiStyle.Ink, 76, 15, 420, 34, ContentAlignment.MiddleLeft);
        MakeLabel(this, "外观、速度、动作与互动偏好 · 所有修改实时应用到桌面并自动保存", UiStyle.FSub, UiStyle.Muted, 77, 50, 640, 24, ContentAlignment.MiddleLeft);

        PillBadge badge = new PillBadge();
        badge.SetBounds(844, 26, 172, 32);
        Controls.Add(badge);

        navSeg = new SegmentedControl(new string[] { "速度手感", "外观", "动作习惯", "趣味动作", "毛线球", "拖拽抓起", "电子宠物" });
        navSeg.Font = UiStyle.FH;
        navSeg.SetBounds(24, 88, 992, 42);
        navSeg.SelectedIndexChanged += delegate { SetPageIndex(navSeg.SelectedIndex); };
        Controls.Add(navSeg);
    }

    private void BuildBottomBar()
    {
        MakeDivider(this, 24, 762, 992);
        MakeLabel(this, "调好后直接关闭窗口即可；参数已自动保存到本地配置。", UiStyle.FSub, UiStyle.Muted, 26, 778, 680, 26, ContentAlignment.MiddleLeft);

        RoundButton btnReset = new RoundButton();
        btnReset.Text = "恢复全部默认"; btnReset.SetBounds(780, 770, 134, 38);
        btnReset.Click += delegate
        {
            if (MessageBox.Show(this, "确定要把速度、大小、动作、光标等全部参数恢复成出厂默认值吗？", "恢复默认设置",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                app.ResetAllToDefaults();
                SyncFromApp();
            }
        };
        Controls.Add(btnReset);

        RoundButton btnOk = new RoundButton();
        btnOk.Text = "完成"; btnOk.PrimaryStyle = true;
        btnOk.SetBounds(926, 770, 90, 38);
        btnOk.Font = UiStyle.FH;
        btnOk.Click += delegate { Close(); };
        Controls.Add(btnOk);
        AcceptButton = btnOk;
    }

    private void BuildPages()
    {
        Panel host = new Panel();
        host.BackColor = UiStyle.WindowBg;
        host.SetBounds(24, 140, 648, 608);
        Controls.Add(host);

        pages = new Panel[7];
        for (int i = 0; i < 7; i++)
        {
            pages[i] = new Panel();
            pages[i].BackColor = UiStyle.WindowBg;
            pages[i].AutoScroll = false;
            pages[i].AutoScrollMargin = new Size(0, 14);
            pages[i].SetBounds(0, 0, 648, 608);
            pages[i].Visible = (i == 0);
            host.Controls.Add(pages[i]);
        }

        BuildSpeedPage(pages[0]);
        BuildLookPage(pages[1]);
        BuildActionPage(pages[2]);
        BuildFunActionPage(pages[3]);
        BuildYarnPage(pages[4]);
        BuildDragPage(pages[5]);
        BuildBioPetPage(pages[6]);
    }

    private void SetPageIndex(int idx)
    {
        if (pages == null) return;
        for (int i = 0; i < pages.Length; i++) pages[i].Visible = (i == idx);
        if (navSeg != null && navSeg.SelectedIndex != idx) navSeg.SelectedIndex = idx;
    }

    private NiceSlider AddSliderRow(Control parent, string key, string title, string hint,
        int min, int max, string unitText, double scaleDiv, Action<double> apply, int y, int x = 22, int rowW = 604)
    {
        MakeLabel(parent, title, UiStyle.FBody, UiStyle.InkSoft, x, y, rowW - 168, 26, ContentAlignment.MiddleLeft);
        Label v = MakeLabel(parent, "", UiStyle.FVal, UiStyle.AccentText, x + rowW - 156, y, 156, 26, ContentAlignment.MiddleRight);
        valLabels[key] = v;
        MakeLabel(parent, hint, UiStyle.FSmall, UiStyle.Muted, x, y + 25, rowW, 20, ContentAlignment.MiddleLeft);

        NiceSlider s = new NiceSlider();
        s.Minimum = min; s.Maximum = max;
        s.SetBounds(x, y + 46, rowW, 26);
        sliders[key] = s;
        parent.Controls.Add(s);

        s.ValueChanged += delegate
        {
            double dv = s.Value / scaleDiv;
            v.Text = (key == "bioSimHour" || key == "bioWakeHour" || key == "bioSleepHour") ? BioPet.FormatHour(dv) : FormatVal(dv, unitText);
            if (!syncing) { apply(dv); AfterAnyChange(); }
        };
        return s;
    }

    private string FormatVal(double v, string unit)
    {
        string n = unit == "s" || unit == "px" || unit == "px/s" || unit == "秒" ? v.ToString("0.#") : v.ToString("0.00");
        return n + " " + unit;
    }

    private void AfterAnyChange()
    {
        app.SaveSettings();
        app.RefreshMenuChecks();
    }

    private void BuildSpeedPage(Panel p)
    {
        ModernCard cardA = new ModernCard();
        cardA.Title = "移动手感与预设";
        cardA.SetBounds(0, 0, 648, 378);
        p.Controls.Add(cardA);

        string[] names = { "慢速优雅", "默认手感", "疾风灵敏" };
        double[,] vals = { { 560, 0.75, 1.7 }, { 1100, 1.0, 1.0 }, { 1750, 1.35, 0.75 } };
        for (int i = 0; i < 3; i++)
        {
            RoundButton b = new RoundButton();
            b.Text = names[i]; b.Font = UiStyle.FSmall;
            b.SetBounds(348 + i * 92, 13, 84, 28);
            int k = i;
            b.Click += delegate
            {
                app.maxSpeedBase = vals[k, 0]; app.followGainScale = vals[k, 1]; app.smoothTauScale = vals[k, 2];
                AfterAnyChange(); RefreshPresetSlidersUI();
            };
            cardA.Controls.Add(b);
        }

        AddSliderRow(cardA, "maxSpeed", "最大速度", "追赶鼠标的最高速度上限：调低更从容，调高更敏捷",
            200, 2400, "px/s", 1, delegate(double v) { app.maxSpeedBase = v; }, 52);
        AddSliderRow(cardA, "gainScale", "跟手灵敏度", "反应快慢：数值越大越紧贴鼠标，越小越松弛",
            30, 250, "×", 100, delegate(double v) { app.followGainScale = v; }, 132);
        AddSliderRow(cardA, "smoothTau", "起步刹车柔和度", "加减速惯性：越大越顺滑不急冲，越小越干脆",
            50, 300, "×", 100, delegate(double v) { app.smoothTauScale = v; }, 212);
        AddSliderRow(cardA, "runSpeed", "奔跑触发速度", "移动速度超过此值时，从走路切换为奔跑姿态",
            250, 1200, "px/s", 1, delegate(double v) { app.runTriggerSpeed = v; }, 292);

        ModernCard cardB = new ModernCard();
        cardB.Title = "打字躲避";
        cardB.SetBounds(0, 390, 648, 218);
        p.Controls.Add(cardB);

        AddToggleRow(cardB, "awayEnabled", "打字时躲到一边玩", "敲键盘时自动躲去屏幕底角玩，点鼠标或停打后回来", 50, true);
        AddSliderRow(cardB, "awaySpeed", "打字躲避速度", "跑向屏幕底角的速度",
            150, 900, "px/s", 1, delegate(double v) { app.awaySpeedBase = v; }, 110, 22, 290);
        AddSliderRow(cardB, "awayReturnSec", "停打返回等待", "停打后自动跑回身边",
            10, 80, "s", 10, delegate(double v) { app.awayReturnSec = v; }, 110, 336, 290);
    }

    private void RefreshPresetSlidersUI()
    {
        SetSliderAndLabel("maxSpeed", (int)app.maxSpeedBase, "px/s", 1);
        SetSliderAndLabel("gainScale", (int)Math.Round(app.followGainScale * 100), "×", 100);
        SetSliderAndLabel("smoothTau", (int)Math.Round(app.smoothTauScale * 100), "×", 100);
    }

    private void BuildLookPage(Panel p)
    {
        p.AutoScroll = true;
        p.AutoScrollMinSize = new Size(0, 786);
        ModernCard card1 = new ModernCard();
        card1.Title = "猫咪皮肤与大小";
        card1.SetBounds(0, 0, 648, 266);
        p.Controls.Add(card1);

        string[] keys = { "white", "black", "orange" };
        string[] names = { "白猫", "黑猫", "橘猫" };
        string[] descs = { "经典纯白", "酷黑圆润", "元气暖橘" };
        skinCards = new SkinCard[3];
        for (int i = 0; i < 3; i++)
        {
            SkinCard c = new SkinCard(keys[i], names[i], descs[i], MakeCatThumb(keys[i], 120));
            c.SetBounds(22 + i * 205, 50, 194, 78);
            string kk = keys[i];
            c.CardClick += delegate { app.RequestCoatChangePublic(kk); AfterAnyChange(); RefreshControlsLight(); };
            card1.Controls.Add(c);
            skinCards[i] = c;
        }

        AddSliderRow(card1, "petSize", "小猫大小", "自由拖动滑块精细调节显示尺寸",
            200, 520, "px", 1, delegate(double v) { app.SetPetCanvasPx((int)v); }, 136);

        string[] plabels = { "迷你 300px", "推荐 380px", "原版 460px" };
        int[] pvals = { 300, 380, 460 };
        for (int i = 0; i < 3; i++)
        {
            RoundButton b = new RoundButton();
            b.Text = plabels[i]; b.Font = UiStyle.FSmall;
            b.SetBounds(22 + i * 132, 218, 120, 30);
            int pv = pvals[i];
            b.Click += delegate { app.SetPetCanvasPx(pv); SetSliderAndLabel("petSize", pv, "px", 1); AfterAnyChange(); };
            card1.Controls.Add(b);
        }
        MakeLabel(card1, "200–520px 无级调节", UiStyle.FSmall, UiStyle.Muted, 424, 220, 202, 26, ContentAlignment.MiddleRight);

        ModernCard card2 = new ModernCard();
        card2.Title = "小圆点光标";
        card2.SetBounds(0, 278, 648, 190);
        p.Controls.Add(card2);

        MakeLabel(card2, "启用小圆点光标（替换默认箭头）", UiStyle.FH, UiStyle.Ink, 22, 46, 500, 28, ContentAlignment.MiddleLeft);
        ToggleSwitch tDot = new ToggleSwitch();
        tDot.SetBounds(586, 49, 40, 22);
        tDot.CheckedChanged += delegate { if (!syncing) applyToggle("dotEnabled", tDot.Checked, true); };
        card2.Controls.Add(tDot);
        checks["dotEnabled"] = tDot;

        MakeLabel(card2, "圆点颜色", UiStyle.FBody, UiStyle.InkSoft, 22, 80, 98, 30, ContentAlignment.MiddleLeft);
        colorSwatches = new Button[swatchColors.Length];
        for (int i = 0; i < swatchColors.Length; i++)
        {
            Button b = new Button();
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = swatchColors[i];
            b.TabStop = false;
            b.SetBounds(128 + i * 40, 81, 28, 28);
            Color cc = swatchColors[i];
            b.Click += delegate { app.dotColorHex = ColorTranslator.ToHtml(cc).ToUpperInvariant(); app.ApplyDotStyleToCursor(); AfterAnyChange(); RefreshControlsLight(); };
            card2.Controls.Add(b);
            colorSwatches[i] = b;
        }
        RoundButton bCustomColor = new RoundButton();
        bCustomColor.Text = "自定义…"; bCustomColor.Font = UiStyle.FSmall;
        bCustomColor.SetBounds(374, 79, 104, 32);
        bCustomColor.Click += delegate
        {
            using (ColorDialog cd = new ColorDialog())
            {
                try { cd.Color = ColorTranslator.FromHtml(app.dotColorHex); } catch { }
                if (cd.ShowDialog(this) == DialogResult.OK)
                {
                    app.dotColorHex = ColorTranslator.ToHtml(cd.Color).ToUpperInvariant();
                    app.ApplyDotStyleToCursor(); AfterAnyChange(); RefreshControlsLight();
                }
            }
        };
        card2.Controls.Add(bCustomColor);

        MakeLabel(card2, "圆点大小", UiStyle.FBody, UiStyle.InkSoft, 22, 116, 120, 26, ContentAlignment.MiddleLeft);
        Label vds = MakeLabel(card2, "", UiStyle.FVal, UiStyle.AccentText, 420, 116, 206, 26, ContentAlignment.MiddleRight);
        valLabels["dotSize"] = vds;
        NiceSlider sds = new NiceSlider();
        sds.Minimum = 10; sds.Maximum = 28;
        sds.SetBounds(22, 144, 604, 26);
        sds.ValueChanged += delegate
        {
            double r = sds.Value / 100.0;
            vds.Text = "基准比例 " + r.ToString("0.00");
            if (!syncing) { app.dotSizeRatio = r; app.ApplyDotStyleToCursor(); AfterAnyChange(); }
        };
        card2.Controls.Add(sds);
        sliders["dotSize"] = sds;

        ModernCard card3 = new ModernCard();
        card3.Title = "桌面与系统";
        card3.SetBounds(0, 480, 648, 128);
        p.Controls.Add(card3);

        MakeLabel(card3, "显示桌面小猫（Ctrl+Alt+C）", UiStyle.FBody, UiStyle.InkSoft, 22, 46, 480, 26, ContentAlignment.MiddleLeft);
        ToggleSwitch tVis = new ToggleSwitch();
        tVis.SetBounds(586, 49, 40, 22);
        tVis.CheckedChanged += delegate { if (!syncing) applyToggle("catVisible", tVis.Checked, true); };
        card3.Controls.Add(tVis);
        checks["catVisible"] = tVis;
        MakeDivider(card3, 22, 78, 604);
        MakeLabel(card3, "开机自动启动", UiStyle.FBody, UiStyle.InkSoft, 22, 86, 480, 26, ContentAlignment.MiddleLeft);
        ToggleSwitch tAuto = new ToggleSwitch();
        tAuto.SetBounds(586, 89, 40, 22);
        tAuto.CheckedChanged += delegate { if (!syncing) applyToggle("autoStart", tAuto.Checked, false); };
        card3.Controls.Add(tAuto);
        checks["autoStart"] = tAuto;

        ModernCard card4 = new ModernCard();
        card4.Title = "传送门换肤彩蛋";
        card4.SetBounds(0, 620, 648, 150);
        p.Controls.Add(card4);

        MakeLabel(card4, "换皮肤时从传送门走出新猫（双猫打架彩蛋）", UiStyle.FBody, UiStyle.InkSoft, 22, 44, 480, 26, ContentAlignment.MiddleLeft);
        ToggleSwitch tPort = new ToggleSwitch();
        tPort.SetBounds(586, 47, 40, 22);
        tPort.CheckedChanged += delegate { if (!syncing) applyToggle("portalEnabled", tPort.Checked, true); };
        card4.Controls.Add(tPort);
        checks["portalEnabled"] = tPort;
        MakeDivider(card4, 22, 76, 604);
        MakeLabel(card4, "彩蛋音效（“老吴老吴老吴”与传送门）", UiStyle.FBody, UiStyle.InkSoft, 22, 88, 480, 26, ContentAlignment.MiddleLeft);
        ToggleSwitch tPortSnd = new ToggleSwitch();
        tPortSnd.SetBounds(586, 91, 40, 22);
        tPortSnd.CheckedChanged += delegate { if (!syncing) applyToggle("portalSound", tPortSnd.Checked, true); };
        card4.Controls.Add(tPortSnd);
        checks["portalSound"] = tPortSnd;
        MakeLabel(card4, "关闭后恢复原版立即换肤", UiStyle.FSmall, UiStyle.Muted, 22, 120, 360, 24, ContentAlignment.MiddleLeft);
        RoundButton bDemoPortal = new RoundButton();
        bDemoPortal.Text = "演示换肤彩蛋"; bDemoPortal.Font = UiStyle.FSmall; bDemoPortal.PrimaryStyle = true;
        bDemoPortal.SetBounds(432, 112, 194, 32);
        bDemoPortal.Click += delegate
        {
            string next = app.coat == "white" ? "orange" : (app.coat == "orange" ? "black" : "white");
            app.RequestCoatChangePublic(next);
            AfterAnyChange();
        };
        card4.Controls.Add(bDemoPortal);
    }

    private void BuildActionPage(Panel p)
    {
        ModernCard card1 = new ModernCard();
        card1.Title = "动作节奏与待机习惯";
        card1.SetBounds(0, 0, 648, 350);
        p.Controls.Add(card1);

        AddSliderRow(card1, "animSpeed", "动作播放速度倍率", "控制拍爪、喵叫、呼吸快慢（走路跑步步频随速度变化）",
            50, 200, "×", 100, delegate(double v) { app.animSpeedScale = v; }, 50);
        AddSliderRow(card1, "idleToSit", "待机后坐下等待", "鼠标长时间不动时过渡到坐下的等待秒数",
            20, 200, "秒", 10, delegate(double v) { app.idleToSitSec = v; }, 122);
        AddSliderRow(card1, "sitToLie", "坐下后躺下等待", "坐下后多久躺下放松（开启打瞌睡后接着睡）",
            30, 300, "秒", 10, delegate(double v) { app.sitToLieSec = v; }, 194);
        AddSliderRow(card1, "trickSec", "随机卖萌间隔", "空闲时偶尔伸懒腰或喵一声的时间间隔",
            10, 90, "秒", 1, delegate(double v) { app.randomTrickSec = v; }, 266);

        ModernCard card2 = new ModernCard();
        card2.Title = "点击互动与随机小动作";
        card2.SetBounds(0, 362, 648, 246);
        p.Controls.Add(card2);

        AddToggleRow(card2, "clickPaw", "鼠标点击时拍爪", "", 46, true);

        MakeLabel(card2, "左键点击动作", UiStyle.FBody, UiStyle.InkSoft, 22, 84, 260, 30, ContentAlignment.MiddleLeft);
        cbLeftMode = new ModernDropdown();
        cbLeftMode.Items.AddRange(new string[] { "左右爪交替（默认）", "固定拍左爪", "固定拍右爪", "双爪一起拍" });
        cbLeftMode.SetBounds(396, 82, 230, 32);
        cbLeftMode.SelectedIndexChanged += delegate
        {
            if (!syncing && cbLeftMode.SelectedIndex >= 0) { app.leftClickMode = cbLeftMode.SelectedIndex; AfterAnyChange(); }
        };
        card2.Controls.Add(cbLeftMode);

        MakeDivider(card2, 22, 124, 604);

        AddHalfToggle(card2, "randomTrick", "空闲随机卖萌", 22, 134);
        AddHalfToggle(card2, "sleepEnabled", "允许打瞌睡", 326, 134);
        AddHalfToggle(card2, "trickStretch", "允许伸懒腰", 22, 170);
        AddHalfToggle(card2, "trickMeow", "允许喵叫", 326, 170);

        MakeLabel(card2, "右侧预览舞台点击动作胶囊即可试看，倍率改动立即变速。", UiStyle.FSmall, UiStyle.Muted, 22, 204, 604, 24, ContentAlignment.MiddleLeft);
    }



    private void BuildBioPetPage(Panel p)
    {
        p.AutoScroll = true;
        p.AutoScrollMinSize = new Size(0, 786);

        ModernCard card1 = new ModernCard();
        card1.Title = "生物钟作息";
        card1.SetBounds(0, 0, 622, 226);
        p.Controls.Add(card1);

        MakeLabel(card1, "界面风格", UiStyle.FSmall, UiStyle.Muted, 328, 15, 80, 26, ContentAlignment.MiddleLeft);
        btnPetStyleApple = new RoundButton();
        btnPetStyleApple.Text = "苹果高级风"; btnPetStyleApple.Font = UiStyle.FSmall; btnPetStyleApple.PillShape = true;
        btnPetStyleApple.SetBounds(414, 15, 96, 26);
        btnPetStyleApple.Click += delegate { SetPetUiStyle(1); };
        card1.Controls.Add(btnPetStyleApple);
        btnPetStyleClassic = new RoundButton();
        btnPetStyleClassic.Text = "经典游戏风"; btnPetStyleClassic.Font = UiStyle.FSmall; btnPetStyleClassic.PillShape = true;
        btnPetStyleClassic.SetBounds(516, 15, 96, 26);
        btnPetStyleClassic.Click += delegate { SetPetUiStyle(0); };
        card1.Controls.Add(btnPetStyleClassic);

        AddToggleRow(card1, "bioEnabled", "开启生物钟作息", "按电脑时间自动吃饭、午睡、夜间睡觉；大幅移动鼠标会自然唤醒小猫", 42, true, 622);
        MakeLabel(card1, "作息时段预设", UiStyle.FBody, UiStyle.InkSoft, 22, 98, 240, 30, ContentAlignment.MiddleLeft);
        cbBioPreset = new ModernDropdown();
        cbBioPreset.Items.AddRange(new string[] { "标准作息 07:00–23:00", "夜猫子 10:00–次日02:00", "自定义时间" });
        cbBioPreset.SetBounds(342, 96, 258, 32);
        cbBioPreset.SelectedIndexChanged += delegate
        {
            if (syncing || cbBioPreset.SelectedIndex < 0) return;
            app.bioPreset = cbBioPreset.SelectedIndex;
            if (app.bioPreset == 0 || app.bioPreset == 1)
            {
                int wk, sl;
                BioPet.GetPreset(app.bioPreset, out wk, out sl);
                app.bioWakeHour = wk; app.bioSleepHour = sl;
            }
            AfterAnyChange(); SyncFromApp();
            RefreshPetStatsOnly();
        };
        card1.Controls.Add(cbBioPreset);

        AddSliderRow(card1, "bioWakeHour", "起床时间", "到点自然醒", 0, 23, "点", 1,
            delegate(double v) { app.bioWakeHour = (int)Math.Round(v); app.bioPreset = 2; if (!syncing) cbBioPreset.SelectedIndex = 2; RefreshPetStatsOnly(); }, 134, 22, 266);
        AddSliderRow(card1, "bioSleepHour", "睡觉时间", "熬夜档可选到 02:00", 20, 26, "点", 1,
            delegate(double v) { app.bioSleepHour = (int)Math.Round(v); app.bioPreset = 2; if (!syncing) cbBioPreset.SelectedIndex = 2; RefreshPetStatsOnly(); }, 134, 334, 266);

        ModernCard card2 = new ModernCard();
        card2.Title = "模拟时钟与一键演示";
        card2.SetBounds(0, 236, 622, 212);
        p.Controls.Add(card2);

        string[] quickNames = { "早餐 08:00", "午餐 12:30", "午睡 13:45", "夜间 23:30" };
        double[] quickH = { 8.0, 12.5, 13.75, 23.5 };
        for (int i = 0; i < 4; i++)
        {
            RoundButton qb = new RoundButton();
            qb.Text = quickNames[i]; qb.Font = UiStyle.FSmall;
            qb.SetBounds(22 + i * 148, 44, 134, 29);
            double hh = quickH[i];
            qb.Click += delegate
            {
                app.bioSimTime = true; app.bioSimHour = hh;
                AfterAnyChange(); SyncFromApp();
                SetPreviewMode(4);
                RefreshPetStatsOnly();
            };
            card2.Controls.Add(qb);
        }
        AddToggleRow(card2, "bioSimTime", "使用模拟时钟（关闭则严格用系统时间）", "", 80, false, 622);
        AddSliderRow(card2, "bioSimHour", "模拟几点几分", "拖动微调时间，右侧预览舞台同步换作息场景",
            0, 96, "时", 4, delegate(double v) { app.bioSimHour = v; RefreshPetStatsOnly(); }, 126, 22, 392);
        RoundButton bDemoNow = new RoundButton();
        bDemoNow.Text = "桌面演示当前时段"; bDemoNow.Font = UiStyle.FSmall; bDemoNow.CustomBack = UiStyle.AccentSoft;
        bDemoNow.SetBounds(424, 152, 176, 34);
        bDemoNow.Click += delegate { app.TriggerBioNowPublic(); };
        card2.Controls.Add(bDemoNow);

        ModernCard card3 = new ModernCard();
        card3.Title = "电子宠物养成与互动";
        card3.SetBounds(0, 458, 622, 314);
        p.Controls.Add(card3);

        barHunger = new PetStatBar(); barHunger.Caption = "饱腹度"; barHunger.BarColor = Color.FromArgb(236, 166, 44);
        barHunger.SetBounds(22, 42, 576, 28); card3.Controls.Add(barHunger);
        barEnergy = new PetStatBar(); barEnergy.Caption = "精力值"; barEnergy.BarColor = Color.FromArgb(92, 158, 236);
        barEnergy.SetBounds(22, 74, 576, 28); card3.Controls.Add(barEnergy);
        barMood = new PetStatBar(); barMood.Caption = "心情值"; barMood.BarColor = Color.FromArgb(244, 128, 154);
        barMood.SetBounds(22, 106, 576, 28); card3.Controls.Add(barMood);
        barXp = new PetStatBar(); barXp.Caption = "成长经验"; barXp.BarColor = Color.FromArgb(88, 190, 138);
        barXp.SetBounds(22, 138, 576, 28); card3.Controls.Add(barXp);

        AddToggleRow(card3, "petHudEnabled", "在小猫脚下显示状态小牌", "显示等级 Lv、当前状态，以及橙色饱腹条与蓝色精力条", 172, true, 622);

        RoundButton bFeed = new RoundButton();
        bFeed.Text = "喂一顿 (+饱腹)"; bFeed.Font = UiStyle.FSmall; bFeed.CustomBack = UiStyle.AccentSoft;
        bFeed.SetBounds(22, 228, 180, 34);
        bFeed.Click += delegate { app.FeedPetPublic(); };
        card3.Controls.Add(bFeed);

        RoundButton bPat = new RoundButton();
        bPat.Text = "摸摸头 (+心情)"; bPat.Font = UiStyle.FSmall;
        bPat.SetBounds(222, 228, 172, 34);
        bPat.Click += delegate { app.PatPetPublic(); };
        card3.Controls.Add(bPat);

        RoundButton bPlay = new RoundButton();
        bPlay.Text = "逗猫球 (+心情)"; bPlay.Font = UiStyle.FSmall;
        bPlay.SetBounds(414, 228, 184, 34);
        bPlay.Click += delegate { app.PlayPetPublic(); };
        card3.Controls.Add(bPlay);

        lblBioStatus = MakeLabel(card3, "", UiStyle.FSmall, UiStyle.Muted, 22, 270, 576, 24, ContentAlignment.MiddleLeft);
        ApplyPetUiStyleVisuals();
        RefreshPetStatsOnly();
    }

    private void SetPetUiStyle(int style)
    {
        app.petUiStyle = (style == 0 ? 0 : 1);
        AfterAnyChange();
        ApplyPetUiStyleVisuals();
        RefreshPetStatsOnly();
        if (stage != null) stage.Invalidate();
    }

    internal void ApplyPetUiStyleVisuals()
    {
        bool apple = (app.petUiStyle == 1);
        Color hCol = apple ? Color.FromArgb(255, 159, 10) : Color.FromArgb(236, 166, 44);
        Color eCol = apple ? Color.FromArgb(10, 132, 255) : Color.FromArgb(92, 158, 236);
        Color mCol = apple ? Color.FromArgb(255, 55, 95) : Color.FromArgb(244, 128, 154);
        Color xCol = apple ? Color.FromArgb(48, 209, 88) : Color.FromArgb(88, 190, 138);
        PetStatBar[] bars = { barHunger, barEnergy, barMood, barXp, psHunger, psEnergy, psMood, psXp };
        Color[] cols = { hCol, eCol, mCol, xCol, hCol, eCol, mCol, xCol };
        for (int i = 0; i < bars.Length; i++)
        {
            if (bars[i] != null && !bars[i].IsDisposed)
            {
                bars[i].UiStyleMode = apple ? 1 : 0;
                bars[i].BarColor = cols[i];
                bars[i].Invalidate();
            }
        }
        if (btnPetStyleApple != null)
        {
            btnPetStyleApple.PrimaryStyle = apple;
            btnPetStyleApple.CustomBack = apple ? UiStyle.DarkBtn : UiStyle.TonalBg;
        }
        if (btnPetStyleClassic != null)
        {
            btnPetStyleClassic.PrimaryStyle = !apple;
            btnPetStyleClassic.CustomBack = !apple ? UiStyle.DarkBtn : UiStyle.TonalBg;
        }
        if (petStageCard != null && !petStageCard.IsDisposed)
        {
            petStageCard.BackColor = apple ? Color.FromArgb(245, 246, 248) : Color.FromArgb(250, 250, 251);
            petStageCard.Invalidate();
        }
    }

    internal void RefreshPetStatsOnly()
    {
        if (barHunger == null || IsDisposed || barHunger.IsDisposed) return;
        int lvl = app.GetPetLevel();
        int xpInLv = (int)(app.petXp % 60.0);
        barHunger.Value = (int)Math.Round(app.petHunger); barHunger.Suffix = app.petHunger.ToString("0") + "%"; barHunger.Invalidate();
        barEnergy.Value = (int)Math.Round(app.petEnergy); barEnergy.Suffix = app.petEnergy.ToString("0") + "%"; barEnergy.Invalidate();
        barMood.Value = (int)Math.Round(app.petMood); barMood.Suffix = app.petMood.ToString("0") + "%"; barMood.Invalidate();
        barXp.Value = (int)Math.Round(xpInLv / 60.0 * 100.0); barXp.Suffix = "Lv." + lvl + " (" + xpInLv + "/60)"; barXp.Invalidate();
        if (lblBioStatus != null) lblBioStatus.Text = app.GetBioStatusSummary();
        if (psHunger != null && !psHunger.IsDisposed)
        {
            psHunger.Value = (int)Math.Round(app.petHunger); psHunger.Suffix = app.petHunger.ToString("0") + "%"; psHunger.Invalidate();
            psEnergy.Value = (int)Math.Round(app.petEnergy); psEnergy.Suffix = app.petEnergy.ToString("0") + "%"; psEnergy.Invalidate();
            psMood.Value = (int)Math.Round(app.petMood); psMood.Suffix = app.petMood.ToString("0") + "%"; psMood.Invalidate();
            psXp.Value = (int)Math.Round(xpInLv / 60.0 * 100.0); psXp.Suffix = "Lv." + lvl + " " + xpInLv + "/60"; psXp.Invalidate();
            lblPetHead.Text = "电子宠物 · 当前等级 Lv." + lvl;
            lblPetNext.Text = "当前作息：" + app.GetBioPhaseLabelText() + "\n下一事件：" + app.GetBioNextEventText() + "\n关闭模拟时钟即恢复真实系统时间";
        }
    }

    private SegmentedControl segScratchMode;

    private void BuildFunActionPage(Panel p)
    {
        p.AutoScroll = true;
        ModernCard card1 = new ModernCard();
        card1.Title = "经典萌宠动作 · 一键试演";
        card1.SetBounds(0, 0, 648, 248);
        p.Controls.Add(card1);

        string[,] items = {
            { "roll", "在地上打滚", "仰躺来回翻滚、四爪蹬踢" },
            { "bellyRub", "翻肚皮摸肚肚", "四脚朝天踩奶、眯眼打呼噜" },
            { "tailWag", "坐着甩尾巴", "坐姿翘尾左右轻摆、开心眯眼" },
            { "eat", "低头干饭", "四爪站定，把嘴伸进碗里吃粮" }
        };
        for (int i = 0; i < 4; i++)
        {
            int col = i % 2, row = i / 2;
            Panel box = new Panel();
            box.BackColor = Color.FromArgb(247, 248, 250);
            box.SetBounds(22 + col * 308, 46 + row * 98, 296, 88);
            MakeLabel(box, items[i, 1], UiStyle.FBody, UiStyle.Ink, 12, 6, 200, 24, ContentAlignment.MiddleLeft);
            MakeLabel(box, items[i, 2], UiStyle.FSmall, UiStyle.Muted, 12, 30, 276, 20, ContentAlignment.MiddleLeft);

            RoundButton bPrev = new RoundButton();
            bPrev.Text = "右侧预览"; bPrev.Font = UiStyle.FSmall;
            bPrev.SetBounds(12, 55, 126, 28);
            string clipKey = items[i, 0];
            bPrev.Click += delegate { SelectActionPreview(clipKey); };
            box.Controls.Add(bPrev);

            RoundButton bDesk = new RoundButton();
            bDesk.Text = "桌面演一下"; bDesk.Font = UiStyle.FSmall;
            bDesk.CustomBack = UiStyle.AccentSoft;
            bDesk.SetBounds(152, 55, 130, 28);
            bDesk.Click += delegate { app.RequestDesktopClipPublic(clipKey); };
            box.Controls.Add(bDesk);
            card1.Controls.Add(box);
        }

        ModernCard cardNew = new ModernCard();
        cardNew.Title = "萌宠动作库（开关同时控制随机池与玩法联动）";
        cardNew.SetBounds(0, 262, 648, 438);
        p.Controls.Add(cardNew);

        string[,] newItems =
        {
            { "挠挠头", "前爪/后爪可自选", "trickScratch" },
            { "远跳找你", "隔太远蓄力飞扑", "trickLeap" },
            { "咕噜转圈", "原地开心转一圈", "trickPurr" },
            { "扭屁股扑击", "蓄力飞扑拍球", "trickPounce" },
            { "舔爪洗脸", "饭后洗脸理毛", "trickFaceWash" },
            { "面包猫", "久不动揣手手", "trickLoaf" },
            { "转晕摔倒", "原版眩晕翻滚", "trickSpin" },
            { "哈欠懒腰", "睡醒舒展哈欠", "trickYawn" },
            { "兔子蹬", "抱球抱爪连蹬", "trickBunny" }
        };
        string[] cardClips = { "scratchFront", "leap", "purr360", "pounce", "faceWash", "loaf", "spinFall", "yawnStretch", "bunnyKick" };
        for (int i = 0; i < 9; i++)
        {
            ModernCard sub = new ModernCard();
            int col = i % 3, row = i / 3;
            sub.SetBounds(16 + col * 210, 46 + row * 108, 196, 100);
            string tglKey = newItems[i, 2];
            string clipPreview = cardClips[i];

            MakeLabel(sub, newItems[i, 0], UiStyle.FBody, UiStyle.Ink, 12, 8, 132, 24, ContentAlignment.MiddleLeft);
            MakeLabel(sub, newItems[i, 1], UiStyle.FSmall, UiStyle.Muted, 12, 32, 174, 22, ContentAlignment.MiddleLeft);

            ToggleSwitch t = new ToggleSwitch();
            t.SetBounds(146, 10, 40, 22);
            t.CheckedChanged += delegate { if (!syncing) applyToggle(tglKey, t.Checked, false); };
            sub.Controls.Add(t);
            checks[tglKey] = t;

            RoundButton bPrev = new RoundButton();
            bPrev.Text = "预览"; bPrev.Font = UiStyle.FSmall;
            bPrev.SetBounds(12, 60, 80, 28);
            bPrev.Click += delegate { SelectActionPreview(clipPreview); };
            sub.Controls.Add(bPrev);

            RoundButton bDesk = new RoundButton();
            bDesk.Text = "桌面演"; bDesk.Font = UiStyle.FSmall;
            bDesk.CustomBack = UiStyle.AccentSoft;
            bDesk.SetBounds(102, 60, 80, 28);
            bDesk.Click += delegate { app.RequestDesktopClipPublic(clipPreview); };
            sub.Controls.Add(bDesk);
            cardNew.Controls.Add(sub);
        }

        MakeLabel(cardNew, "挠头方式", UiStyle.FBody, UiStyle.InkSoft, 22, 380, 110, 28, ContentAlignment.MiddleLeft);
        segScratchMode = new SegmentedControl(new string[] { "随机前后爪", "只用前爪", "只用后爪" });
        segScratchMode.Font = UiStyle.FBody;
        segScratchMode.SetBounds(138, 379, 360, 32);
        segScratchMode.SelectedIndexChanged += delegate
        {
            if (!syncing) { app.scratchMode = segScratchMode.SelectedIndex; AfterAnyChange(); }
        };
        cardNew.Controls.Add(segScratchMode);

        ModernCard card2 = new ModernCard();
        card2.Title = "经典随机池与触发参数";
        card2.SetBounds(0, 712, 648, 434);
        p.Controls.Add(card2);
        AddHalfToggle(card2, "trickRoll", "随机打滚", 22, 44);
        AddHalfToggle(card2, "trickTail", "随机甩尾", 326, 44);
        AddHalfToggle(card2, "trickBelly", "随机摸肚", 22, 80);
        AddHalfToggle(card2, "trickEat", "随机干饭", 326, 80);
        AddSliderRow(card2, "trickAmp", "新动作速度倍率", "调节趣味卖萌动作的播放快慢（1.0× 原速）",
            40, 200, "×", 100, delegate(double v) { app.trickAmpScale = v; }, 118);
        AddSliderRow(card2, "leapMinDist", "远跳触发距离", "小猫离鼠标超过这个距离才可能起跳",
            250, 1000, "px", 1, delegate(double v) { app.leapMinDist = v; }, 190);
        AddSliderRow(card2, "leapProb", "远跳触发概率", "每次远离鼠标时触发远跳的概率",
            0, 100, "%", 1, delegate(double v) { app.leapProb = v / 100.0; }, 262);
        AddSliderRow(card2, "loafStillSec", "面包猫等待时长", "鼠标静止且小猫坐着超过此时长就变面包猫",
            6, 30, "秒", 1, delegate(double v) { app.loafStillSec = v; }, 334);
    }

    private void AddHalfToggle(Control parent, string key, string text, int x, int y)
    {
        MakeLabel(parent, text, UiStyle.FBody, UiStyle.InkSoft, x, y, 210, 28, ContentAlignment.MiddleLeft);
        ToggleSwitch t = new ToggleSwitch();
        int swX = (x < 100) ? 250 : 586;
        t.SetBounds(swX, y + 3, 40, 22);
        t.CheckedChanged += delegate { if (!syncing) applyToggle(key, t.Checked, false); };
        parent.Controls.Add(t);
        checks[key] = t;
    }

    private void BuildYarnPage(Panel p)
    {
        ModernCard card1 = new ModernCard();
        card1.Title = "快捷键与拍球节奏";
        card1.SetBounds(0, 0, 648, 244);
        p.Controls.Add(card1);

        AddToggleRow(card1, "circleEnabled", "启用 Ctrl+Shift+左键 放毛线球", "放球后再按一次可换位置，点毛线球本身收回", 48, true);
        AddSliderRow(card1, "yarnTempo", "拍球间隔倍率", "小于 1 拍得更勤快，大于 1 更悠闲",
            50, 200, "×", 100, delegate(double v) { app.yarnTempoScale = v; }, 104);

        RoundButton bSummon = new RoundButton();
        bSummon.Text = "在猫身边放毛线球"; bSummon.CustomBack = UiStyle.AccentSoft;
        bSummon.SetBounds(22, 190, 294, 36); bSummon.Font = UiStyle.FH;
        bSummon.Click += delegate
        {
            double gx = app.GetCatScreenGroundX(), gy = app.GetCatScreenGroundY();
            app.EnterYarnModePublic(gx + 60, gy + 15);
        };
        card1.Controls.Add(bSummon);

        RoundButton bRecall = new RoundButton();
        bRecall.Text = "收回毛线球恢复跟随";
        bRecall.SetBounds(330, 190, 296, 36); bRecall.Font = UiStyle.FH;
        bRecall.Click += delegate { app.ExitYarnModePublic(true); };
        card1.Controls.Add(bRecall);

        ModernCard card2 = new ModernCard();
        card2.Title = "玩法与兼容说明";
        card2.SetBounds(0, 258, 648, 350);
        p.Controls.Add(card2);

        string[,] rows = {
            { "指哪停哪", "在想让它待的位置按住 Ctrl+Shift 点一下左键，小猫自己走过去坐下玩。" },
            { "点毛线球收回，点猫身不误触", "左键点毛线球，小猫喵一声后恢复跟手；点猫身直接穿透，鼠标完全自由用。" },
            { "多屏与混合缩放已适配", "支持 150% + 100% 等多显示器不同缩放比例，快捷键落点与点击位置精准。" },
            { "管理员窗口权限说明", "管理员权限的软件会限制鼠标钩子，右键以管理员身份运行本程序即可兼容。" }
        };
        for (int i = 0; i < 4; i++)
        {
            int y = 48 + i * 74;
            MakeLabel(card2, rows[i, 0], UiStyle.FH, UiStyle.InkSoft, 22, y, 604, 26, ContentAlignment.MiddleLeft);
            MakeLabel(card2, rows[i, 1], UiStyle.FSub, UiStyle.Muted, 22, y + 27, 604, 24, ContentAlignment.MiddleLeft);
            if (i < 3) MakeDivider(card2, 22, y + 60, 604);
        }
    }

    private void BuildDragPage(Panel p)
    {
        ModernCard card1 = new ModernCard();
        card1.Title = "猫头悬停与抓起拖拽";
        card1.SetBounds(0, 0, 648, 420);
        p.Controls.Add(card1);

        AddToggleRow(card1, "dragEnabled", "开启按住猫头拖拽移动", "鼠标移到小猫头上按住左键即可拎起拖拽，轻轻点一下头会喵一声回应", 48, true);
        AddToggleRow(card1, "dragHintCursor", "悬停猫头显示手型光标", "鼠标移到小猫头上变成手型提示可拎起（不再显示虚线圆圈）", 104, true);

        MakeLabel(card1, "松手后行为", UiStyle.FBody, UiStyle.InkSoft, 22, 164, 260, 30, ContentAlignment.MiddleLeft);
        cbDragRelease = new ModernDropdown();
        cbDragRelease.Items.AddRange(new string[] { "原地歇一会儿再追鼠标（推荐）", "松手后立即追上鼠标", "原地留守（鼠标走远再回来）" });
        cbDragRelease.SetBounds(376, 162, 250, 32);
        cbDragRelease.SelectedIndexChanged += delegate
        {
            if (!syncing && cbDragRelease.SelectedIndex >= 0) { app.dragReleaseMode = cbDragRelease.SelectedIndex; AfterAnyChange(); }
        };
        card1.Controls.Add(cbDragRelease);

        AddSliderRow(card1, "dragSwingScale", "拎起摇晃幅度", "拖动时小猫随速度甩动摆动的幅度倍率",
            30, 200, "×", 100, delegate(double v) { app.dragSwingScale = v; }, 206);
        AddSliderRow(card1, "dragHoldSec", "松手原地停留时间", "选择「原地歇一会儿」时的停留秒数",
            5, 80, "s", 10, delegate(double v) { app.dragHoldSec = v; }, 280);

        MakeDivider(card1, 22, 358, 604);
        MakeLabel(card1, "快捷键提示：按住 Ctrl+Shift 再点左键仍然优先放毛线球，不会触发抓猫。", UiStyle.FSmall, UiStyle.Muted, 22, 366, 604, 26, ContentAlignment.MiddleLeft);

        ModernCard card2 = new ModernCard();
        card2.Title = "马上体验与舞台预览";
        card2.SetBounds(0, 432, 648, 168);
        p.Controls.Add(card2);

        RoundButton bDemo = new RoundButton();
        bDemo.Text = "演示：把桌面小猫拎起来晃一晃"; bDemo.CustomBack = UiStyle.AccentSoft;
        bDemo.SetBounds(22, 52, 294, 40); bDemo.Font = UiStyle.FH;
        bDemo.Click += delegate { app.StartDragDemoPublic(); };
        card2.Controls.Add(bDemo);

        RoundButton bStageDemo = new RoundButton();
        bStageDemo.Text = "在右侧舞台里试着拖一拖";
        bStageDemo.SetBounds(330, 52, 296, 40); bStageDemo.Font = UiStyle.FH;
        bStageDemo.Click += delegate { SetPreviewMode(3); };
        card2.Controls.Add(bStageDemo);

        MakeLabel(card2, "拖得越快小猫晃得越欢；松手后按你选择的模式落地，并会播一小段落地缓冲。", UiStyle.FSmall, UiStyle.Muted, 22, 104, 604, 24, ContentAlignment.MiddleLeft);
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
        ModernCard card = new ModernCard();
        card.SetBounds(684, 140, 332, 608);
        Controls.Add(card);

        modeSeg = new SegmentedControl(new string[] { "动作", "跟手", "玩球", "拖拽", "宠物" });
        modeSeg.Font = UiStyle.FBody;
        modeSeg.SetBounds(12, 14, 308, 34);
        modeSeg.SelectedIndexChanged += delegate { if (!syncing) ApplyModeSwitch(modeSeg.SelectedIndex); };
        card.Controls.Add(modeSeg);

        stage = new StageBox();
        stage.SetBounds(12, 54, 308, 212);
        stage.PaintStage = RenderStage;
        stage.MouseMove += delegate(object s, MouseEventArgs e)
        {
            lastMouseInStage = new PointF(e.X, e.Y); mouseLeaveTime = DateTime.Now;
            if (mode == 3) OnStageDragMouseMove(e.X, e.Y, e.Button == MouseButtons.Left);
            else stage.Cursor = Cursors.Default;
        };
        stage.MouseDown += delegate(object s, MouseEventArgs e)
        {
            if (mode == 3 && e.Button == MouseButtons.Left) OnStageDragMouseDown(e.X, e.Y);
        };
        stage.MouseUp += delegate(object s, MouseEventArgs e)
        {
            if (mode == 3 && e.Button == MouseButtons.Left) OnStageDragMouseUp();
        };
        stage.MouseLeave += delegate { mouseLeaveTime = DateTime.MinValue; };
        card.Controls.Add(stage);

        lblModeHint = MakeLabel(card, "", UiStyle.FSmall, UiStyle.Muted, 14, 270, 304, 22, ContentAlignment.MiddleLeft);
        lblActTry = MakeLabel(card, "动作试看", UiStyle.FSmall, UiStyle.InkSoft, 14, 296, 110, 26, ContentAlignment.MiddleLeft);

        RoundButton bDesktopAct = new RoundButton();
        bDesktopActBtn = bDesktopAct;
        bDesktopAct.Text = "让桌面小猫也来一下";
        bDesktopAct.CustomBack = UiStyle.AccentSoft;
        bDesktopAct.SetBounds(128, 294, 192, 28);
        bDesktopAct.Font = UiStyle.FSmall;
        bDesktopAct.Click += delegate
        {
            if (mode == 2) app.SummonYarnNowPublic();
            else if (mode == 4) app.TriggerBioNowPublic();
            else if (mode == 3 || curAct == "drag") app.StartDragDemoPublic();
            else app.RequestDesktopClipPublic(curAct);
        };
        card.Controls.Add(bDesktopAct);

        FlowLayoutPanel flow = new FlowLayoutPanel();
        actFlow = flow;
        flow.SetBounds(12, 328, 308, 148);
        flow.WrapContents = true;
        flow.FlowDirection = FlowDirection.LeftToRight;
        flow.Padding = new Padding(0);
        flow.Margin = new Padding(0);
        card.Controls.Add(flow);

        string[,] acts = {
            { "idle", "待机" }, { "walk", "走路" }, { "run", "跑步" }, { "sit", "坐下" },
            { "lieDown", "躺下" }, { "sleep", "睡觉" }, { "wake", "醒来" },
            { "stretch", "伸懒腰" }, { "meow", "喵叫" }, { "pawLeft", "左爪" }, { "pawRight", "右爪" },
            { "pawBoth", "双爪" }, { "loading", "加载" }, { "drag", "被拎起" },
            { "roll", "打滚" }, { "bellyRub", "摸肚肚" }, { "tailWag", "甩尾巴" }, { "eat", "干饭" }
        };
        actKeyOrder = new string[acts.GetLength(0)];
        for (int i = 0; i < acts.GetLength(0); i++)
        {
            RoundButton b = new RoundButton();
            b.Text = acts[i, 1];
            b.Size = new Size(70, 25);
            b.Margin = new Padding(0, 0, 6, 4);
            actKeyOrder[i] = acts[i, 0];
            b.Font = UiStyle.FSmall;
            string clipKey = acts[i, 0];
            b.Click += delegate { SelectActionPreview(clipKey); };
            flow.Controls.Add(b);
            actButtons.Add(b);
        }

        string[,] arrowGrid = {
            { "↖", "↑", "↗" },
            { "←", "", "→" },
            { "↙", "↓", "↘" }
        };
        int[,] dirGrid = { { 5, 4, 3 }, { 6, -1, 2 }, { 7, 0, 1 } };
        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                int d = dirGrid[r, c];
                if (d < 0)
                {
                    lblDirMid = MakeLabel(card, "向", UiStyle.FSmall, UiStyle.Muted, 14 + c * 26, 480 + r * 24, 25, 23, ContentAlignment.MiddleCenter);
                }
                else
                {
                    RoundButton b = new RoundButton();
                    b.Text = arrowGrid[r, c];
                    b.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
                    b.SetBounds(14 + c * 26, 480 + r * 24, 25, 23);
                    int dd = d;
                    b.Click += delegate { curDir8 = dd; if (mode != 0) SetPreviewMode(0); RefreshCompassAndSpeedHighlights(); };
                    card.Controls.Add(b);
                    compassButtons.Add(new KeyValuePair<string, RoundButton>(d.ToString(), b));
                }
            }
        }

        RoundButton bPrev = new RoundButton();
        bPrevF = bPrev;
        bPrev.Text = "<"; bPrev.SetBounds(100, 480, 30, 25);
        bPrev.Click += delegate { playing = false; StepFrame(-1); UpdatePlayBtn(); };
        card.Controls.Add(bPrev);

        btnPlayPause = new RoundButton();
        btnPlayPause.Text = "暂停"; btnPlayPause.SetBounds(134, 480, 56, 25);
        btnPlayPause.Click += delegate { TogglePlayPause(); };
        card.Controls.Add(btnPlayPause);

        RoundButton bNext = new RoundButton();
        bNextF = bNext;
        bNext.Text = ">"; bNext.SetBounds(194, 480, 30, 25);
        bNext.Click += delegate { playing = false; StepFrame(1); UpdatePlayBtn(); };
        card.Controls.Add(bNext);

        lblFrameInfo = MakeLabel(card, "1 / 16", UiStyle.FSmall, UiStyle.InkSoft, 230, 480, 80, 25, ContentAlignment.MiddleLeft);

        double[] rates = { 0.25, 0.5, 1.0, 2.0 };
        string[] rLabels = { "0.25x", "0.5x", "1x", "2x" };
        for (int i = 0; i < 4; i++)
        {
            RoundButton rb = new RoundButton();
            rb.Text = rLabels[i]; rb.Tag = rates[i];
            rb.SetBounds(100 + i * 52, 512, 49, 25);
            rb.Font = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular);
            double rv = rates[i];
            rb.Click += delegate { rateMul = rv; RefreshCompassAndSpeedHighlights(); };
            card.Controls.Add(rb);
            speedPills.Add(new KeyValuePair<double, RoundButton>(rv, rb));
        }

        frameSlider = new NiceSlider();
        frameSlider.Minimum = 0; frameSlider.Maximum = 15;
        frameSlider.SetBounds(14, 548, 304, 26);
        frameSlider.ValueChanged += delegate
        {
            if (mode == 0 && !syncing)
            {
                playing = false;
                ClipDef def = Clips.All[curAct];
                double localT = (frameSlider.Value + 0.5) * def.Duration / def.Count;
                actClock = localT / def.Speed;
                UpdatePlayBtn();
            }
        };
        card.Controls.Add(frameSlider);

        // Bio mode pet status card (visible only in mode 4)
        petStageCard = new Panel();
        petStageCard.SetBounds(12, 330, 308, 246);
        petStageCard.BackColor = Color.FromArgb(250, 250, 251);
        card.Controls.Add(petStageCard);
        lblPetHead = MakeLabel(petStageCard, "电子宠物养成状态", UiStyle.FSmall, UiStyle.InkSoft, 12, 10, 284, 24, ContentAlignment.MiddleLeft);
        psHunger = new PetStatBar(); psHunger.Caption = "饱腹度"; psHunger.BarColor = Color.FromArgb(236, 166, 44);
        psHunger.SetBounds(10, 40, 286, 26); petStageCard.Controls.Add(psHunger);
        psEnergy = new PetStatBar(); psEnergy.Caption = "精力值"; psEnergy.BarColor = Color.FromArgb(92, 158, 236);
        psEnergy.SetBounds(10, 70, 286, 26); petStageCard.Controls.Add(psEnergy);
        psMood = new PetStatBar(); psMood.Caption = "心情值"; psMood.BarColor = Color.FromArgb(244, 128, 154);
        psMood.SetBounds(10, 100, 286, 26); petStageCard.Controls.Add(psMood);
        psXp = new PetStatBar(); psXp.Caption = "经验值"; psXp.BarColor = Color.FromArgb(88, 190, 138);
        psXp.SetBounds(10, 130, 286, 26); petStageCard.Controls.Add(psXp);
        lblPetNext = MakeLabel(petStageCard, "", UiStyle.FSmall, UiStyle.Muted, 10, 168, 288, 64, ContentAlignment.TopLeft);
        petStageCard.Visible = false;

        SetPreviewMode(0);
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
        if (petStageCard != null) petStageCard.Visible = bioM;
        if (bDesktopActBtn != null)
        {
            bDesktopActBtn.SetBounds(bioM ? 14 : 128, 294, bioM ? 306 : 192, 28);
            bDesktopActBtn.Text = bioM ? "让桌面小猫演示当前作息时段" : "让桌面小猫也来一下";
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

        lblModeHint.Text = mode == 0 ? "左下圆盘调朝向 · 下方滑块逐帧查看"
            : (mode == 1 ? "鼠标移入舞台试试 · 移出自动演示"
            : (mode == 3 ? "按住舞台里小猫的头拖一拖试试" : (mode == 4 ? "按时间切换：陪玩 / 干饭 / 午睡 / 睡觉" : "拍球间隔一调就变 · 实时演示")));
    }

    private Bitmap[] LoadPreviewFrames(string clip, int dir8)
    {
        if (pCacheCoat != app.coat)
        {
            foreach (Bitmap[] arr in pCache.Values) foreach (Bitmap b in arr) if (b != null) b.Dispose();
            pCache.Clear();
            pCacheCoat = app.coat;
        }
        ClipDef def = Clips.All[clip];
        int d = def.NDirs == 4 ? (dir8 & ~1) : dir8;
        string key = clip + "_" + d;
        Bitmap[] cached;
        if (pCache.TryGetValue(key, out cached)) return cached;

        string dirPath = Path.Combine(app.framesDir, pCacheCoat);
        Bitmap[] loaded = new Bitmap[def.Count];
        for (int i = 0; i < def.Count; i++)
        {
            string fp = ActionFx.IsProcedural(clip)
                ? ActionFx.BaseFramePath(app.framesDir, pCacheCoat, clip, i, def.Count, dir8)
                : Path.Combine(dirPath, string.Format("{0}_{1}_{2}.png", clip, d, i));
            try { if (File.Exists(fp)) loaded[i] = new Bitmap(fp); } catch { }
        }
        pCache[key] = loaded;
        while (pCache.Count > 8)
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
                lblFrameInfo.Text = (idx + 1) + " / " + def.Count;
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
            sx = Math.Max(40, Math.Min(stage.Width - 40, sx));
            sy = Math.Max(58, Math.Min(stage.Height - 32, sy));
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
            sx = Math.Max(40, Math.Min(stage.Width - 40, sx));
            sy = Math.Max(58, Math.Min(stage.Height - 32, sy));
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
            && lastMouseInStage.X < stage.Width && lastMouseInStage.Y >= 0 && lastMouseInStage.Y < stage.Height;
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
        sx = Math.Max(45, Math.Min(stage.Width - 45, sx));
        sy = Math.Max(48, Math.Min(stage.Height - 36, sy));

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
            lblFrameInfo.Text = (idx + 1) + " / " + def.Count;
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
            lblFrameInfo.Text = (idx + 1) + " / " + def.Count;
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
            if (ActionFx.IsProcedural(clipDraw))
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

        if (ActionFx.IsProcedural(clipDraw))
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
            checks["bioEnabled"].Checked = app.bioEnabled;
            checks["bioSimTime"].Checked = app.bioSimTime;
            checks["petHudEnabled"].Checked = app.petHudEnabled;
            checks["portalEnabled"].Checked = app.portalEnabled;
            checks["portalSound"].Checked = app.portalSoundEnabled;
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
                bool match = colorSwatches[i].BackColor.ToArgb() == cur.ToArgb();
                colorSwatches[i].FlatAppearance.BorderSize = match ? 3 : 1;
                colorSwatches[i].FlatAppearance.BorderColor = match ? UiStyle.AccentText : Color.FromArgb(200, 203, 210);
            }
        }
        if (checks.ContainsKey("dotEnabled")) checks["dotEnabled"].Checked = app.IsDotCursorOn();
        if (checks.ContainsKey("catVisible")) checks["catVisible"].Checked = app.catVisible;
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

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (pTimer != null) { pTimer.Stop(); pTimer.Dispose(); pTimer = null; }
        foreach (Bitmap[] arr in pCache.Values) foreach (Bitmap b in arr) if (b != null) b.Dispose();
        pCache.Clear();
        if (yarnImgs != null) foreach (Bitmap b in yarnImgs) if (b != null) b.Dispose();
        base.OnFormClosed(e);
    }
}


internal class PetStatBar : Control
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
            bool compactA = Width < 360;
            int trackXA = compactA ? 56 : 86;
            int suffixWA = compactA ? 98 : 108;
            int trackWA = Math.Max(40, Width - trackXA - suffixWA);
            using (Font cfA = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular))
                TextRenderer.DrawText(g, Caption, cfA, new Rectangle(0, 0, trackXA - 6, Height),
                    Color.FromArgb(255, 60, 60, 67), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            int ty = (Height - 6) / 2;
            using (GraphicsPath trk = UiStyle.RoundPath(new Rectangle(trackXA, ty, trackWA, 6), 3))
            using (SolidBrush tbA = new SolidBrush(Color.FromArgb(24, 0, 0, 0)))
                g.FillPath(tbA, trk);
            float ratioA = Math.Max(0, Math.Min(100, Value)) / 100f;
            if (ratioA > 0)
            {
                int fw = Math.Max(6, (int)Math.Round(trackWA * ratioA));
                using (GraphicsPath fp = UiStyle.RoundPath(new Rectangle(trackXA, ty, fw, 6), 3))
                using (SolidBrush fbA = new SolidBrush(BarColor))
                    g.FillPath(fbA, fp);
            }
            using (Font vfA = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular))
                TextRenderer.DrawText(g, Suffix, vfA, new Rectangle(trackXA + trackWA + 10, 0, Width - trackXA - trackWA - 10, Height),
                    Color.FromArgb(255, 130, 132, 140), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            return;
        }
        using (Font cf = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular))
        using (SolidBrush tb = new SolidBrush(Color.FromArgb(92, 88, 84)))
            g.DrawString(Caption, cf, tb, new PointF(0, 3));
        bool compact = Width < 360;
        int trackX = compact ? 54 : 84;
        int suffixW = compact ? 96 : 106;
        int trackW = Math.Max(40, Width - trackX - suffixW);
        using (SolidBrush track = new SolidBrush(Color.FromArgb(236, 237, 241)))
            g.FillRectangle(track, trackX, 9, trackW, 10);
        float ratio = Math.Max(0, Math.Min(100, Value)) / 100f;
        if (ratio > 0)
        {
            using (SolidBrush fill = new SolidBrush(BarColor))
                g.FillRectangle(fill, trackX, 9, Math.Max(6f, trackW * ratio), 10);
        }
        using (Font vf = new Font("Microsoft YaHei UI", compact ? 8f : 8.5f, FontStyle.Bold))
            TextRenderer.DrawText(g, Suffix, vf, new Rectangle(trackX + trackW + 8, 0, Width - trackX - trackW - 8, Height),
                Color.FromArgb(90, 84, 78), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
    }
}
