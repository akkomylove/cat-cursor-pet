using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Playground-style borderless controls, original action dock & cursor hand badge.
// Credit & inspiration: Cat Cursor by Bitan Paul (https://www.catcursor.space/).
internal static class GroundTheme
{
    internal static readonly Color Ground = Color.FromArgb(234, 234, 234);   // original --ground #EAEAEA
    internal static readonly Color Paper = Color.FromArgb(246, 246, 243);    // original --paper #F6F6F3
    internal static readonly Color Ink = Color.FromArgb(5, 5, 5);            // original --ink #050505
    internal static readonly Color Text = Color.FromArgb(76, 76, 74);        // original --text #4C4C4A
    internal static readonly Color Muted = Color.FromArgb(138, 138, 134);
    internal static readonly Color Line = Color.FromArgb(212, 212, 209);
    internal static readonly Color Dim = Color.FromArgb(220, 220, 217);      // original --dim #DCDCD9
    internal static readonly Color Amber = Color.FromArgb(233, 181, 58);     // original --amber #E9B53A
}

internal static class GdiPathHelper
{
    internal static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = radius * 2f;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        if (d < 0.5f) d = 0.5f;
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    internal static void CleanText(Graphics g, string text, Font f, Color col, RectangleF box, bool centerH, bool centerV)
    {
        ActionFx.DrawStringClean(g, text, f, col, box, centerH, centerV);
    }
}

// Top-left yarn-ball "收纳球 / 目录" button (original yarn sprite, spins when hovered/open).
internal class YarnBallButton : Panel
{
    private Bitmap[] spins;
    private int spinIdx = 0;
    private double clock = 0;
    private Timer animTimer;
    internal bool OpenState = false;
    private bool hovered = false;

    internal YarnBallButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = GroundTheme.Ground;
        Cursor = Cursors.Hand;
        Size = new Size(52, 52);
        animTimer = new Timer();
        animTimer.Interval = 85;
        animTimer.Tick += delegate
        {
            if (!IsHandleCreated || IsDisposed) return;
            clock += 0.085;
            if (OpenState || hovered || clock < 0.2)
            {
                spinIdx = (spinIdx + 1) % 8;
                Invalidate();
            }
        };
        animTimer.Start();
    }

    internal void SetYarnDir(string commonDir)
    {
        if (spins != null) { foreach (Bitmap b in spins) if (b != null) b.Dispose(); }
        spins = new Bitmap[8];
        for (int i = 0; i < 8; i++)
        {
            string fp = Path.Combine(commonDir, string.Format("yarn_{0}.png", i * 4));
            try { if (File.Exists(fp)) spins[i] = new Bitmap(fp); } catch { }
        }
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bg = new SolidBrush(GroundTheme.Ground)) g.FillRectangle(bg, ClientRectangle);
        if (hovered || OpenState)
        {
            RectangleF rc = new RectangleF(2f, 2f, Width - 4f, Height - 4f);
            using (GraphicsPath p = GdiPathHelper.RoundRect(rc, 15f))
            using (SolidBrush br = new SolidBrush(hovered ? Color.FromArgb(250, 250, 248) : GroundTheme.Paper))
                g.FillPath(br, p);
        }
        if (spins != null && spins[spinIdx] != null)
        {
            float dw = Math.Min(Width, Height) * 0.78f;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(spins[spinIdx], new RectangleF((Width - dw) * 0.5f, (Height - dw) * 0.5f, dw, dw), new Rectangle(30, 30, 60, 60), GraphicsUnit.Pixel);
        }
        if (OpenState)
        {
            // tiny amber indicator dot at top-right corner of the ball button
            using (SolidBrush ab = new SolidBrush(GroundTheme.Amber)) g.FillEllipse(ab, Width - 11f, 5f, 6f, 6f);
        }
        base.OnPaint(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && animTimer != null) { animTimer.Stop(); animTimer.Dispose(); animTimer = null; }
        if (disposing && spins != null) { foreach (Bitmap b in spins) if (b != null) b.Dispose(); spins = null; }
        base.Dispose(disposing);
    }
}

// Staggered left-pop directory rail (categories slide out from left one by one).
internal class YarnDirRail : Panel
{
    internal string[] Items = new string[] { "跟手手感", "外观皮肤", "原版动作", "趣味动作", "毛线球", "拖拽", "电子宠物" };
    private int selIdx = -1;
    internal int SelectedIndex
    {
        get { return selIdx; }
        set { if (selIdx != value) { selIdx = value; Invalidate(); } }
    }
    private bool railOpen = true;
    internal float OpenProgress { get { return openT; } }
    internal bool RailOpen
    {
        get { return railOpen; }
        set { if (railOpen != value) { railOpen = value; Invalidate(); } }
    }
    private float openT = 1f;
    private int hoverIdx = -2; // -2 none, -1 preview item, >=0 item index
    private Rectangle[] itemRects = new Rectangle[8];
    internal event Action<int> ItemClicked;

    internal YarnDirRail()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = GroundTheme.Ground;
        Cursor = Cursors.Hand;
    }

    internal void AdvanceAnim(double dt)
    {
        float target = railOpen ? 1f : 0f;
        bool changed = false;
        if (Math.Abs(openT - target) > 0.0005f)
        {
            float step = (float)(dt * 1.85);
            if (openT < target) openT = Math.Min(target, openT + step);
            else openT = Math.Max(target, openT - step);
            changed = true;
        }
        if (changed) Invalidate();
    }

    internal void SnapOpen(bool open)
    {
        railOpen = open;
        openT = open ? 1f : 0f;
        Invalidate();
    }

    private float EaseOut(float t) { float u = 1f - t; return 1f - u * u * u; }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitIndex(e.Location);
        if (h != hoverIdx) { hoverIdx = h; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (hoverIdx != -2) { hoverIdx = -2; Invalidate(); }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left)
        {
            int h = HitIndex(e.Location);
            if (h >= -1 && ItemClicked != null) ItemClicked(h);
        }
    }

    private int HitIndex(Point pt)
    {
        for (int i = 0; i <= Items.Length; i++)
        {
            int idx = i < Items.Length ? i : -1;
            Rectangle r = itemRects[i];
            if (!r.IsEmpty && r.Contains(pt)) return idx;
        }
        return -2;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bg = new SolidBrush(GroundTheme.Ground)) g.FillRectangle(bg, ClientRectangle);
        float sy = Math.Max(0.55f, Math.Min(1.2f, (float)Height / 408f));
        float sx = Math.Max(0.72f, Math.Min(1.1f, (float)Width / 196f));
        int startY = Math.Max(2, (int)(4f * sy));
        int pitch = Math.Max(28, (int)(50f * sy));
        int itemH = Math.Max(24, (int)(40f * sy));
        int wNorm = Math.Max(90, (int)(146f * sx));
        int wSel = Math.Max(110, (int)(170f * sx));
        int targetX = Math.Max(6, (int)(16f * sx));
        float fsNorm = Math.Max(8f, 10f * Math.Min(1.06f, sy));
        float fsPrev = Math.Max(7.8f, 9.5f * Math.Min(1.05f, sy));
        using (Font fNorm = new Font("Microsoft YaHei UI", fsNorm, FontStyle.Regular))
        using (Font fBold = new Font("Microsoft YaHei UI", fsNorm, FontStyle.Bold))
        using (Font fPrev = new Font("Microsoft YaHei UI", fsPrev, FontStyle.Regular))
        {
            for (int i = 0; i < Items.Length; i++)
            {
                float lp = Math.Max(0f, Math.Min(1f, (openT - i * 0.075f) / 0.50f));
                float ease = EaseOut(lp);
                bool sel = (selIdx == i);
                int w = sel ? wSel : wNorm;
                int y = startY + i * pitch;
                int x = (int)Math.Round(-w - 28f + (targetX + w + 28f) * ease);
                Rectangle fullR = new Rectangle(x, y, w, itemH);
                itemRects[i] = (x < 0 || lp <= 0.001f) ? Rectangle.Empty : fullR;
                if (lp <= 0.001f) continue;
                using (GraphicsPath p = GdiPathHelper.RoundRect(new RectangleF(x, y, w, itemH), Math.Min(12f, itemH * 0.35f)))
                {
                    Color fill = sel ? GroundTheme.Amber : (hoverIdx == i ? Color.FromArgb(255, 255, 253) : GroundTheme.Paper);
                    using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, p);
                }
                GdiPathHelper.CleanText(g, Items[i], sel ? fBold : fNorm, sel ? GroundTheme.Ink : GroundTheme.Text, new RectangleF(x, y, w, itemH), true, true);
            }

            int bi = Items.Length;
            float lpP = Math.Max(0f, Math.Min(1f, (openT - bi * 0.075f) / 0.50f));
            float easeP = EaseOut(lpP);
            bool pSel = (selIdx == -1);
            int ph = Math.Max(22, (int)(36f * sy));
            int py = startY + bi * pitch + Math.Max(4, (int)(10f * sy));
            int px = (int)Math.Round(-wNorm - 28f + (targetX + wNorm + 28f) * easeP);
            Rectangle fullP = new Rectangle(px, py, wNorm, ph);
            itemRects[bi] = (px < 0 || lpP <= 0.001f) ? Rectangle.Empty : fullP;
            if (lpP > 0.001f)
            {
                using (GraphicsPath p = GdiPathHelper.RoundRect(new RectangleF(px, py, wNorm, ph), Math.Min(12f, ph * 0.35f)))
                {
                    Color fill = pSel ? GroundTheme.Amber : (hoverIdx == -1 ? Color.FromArgb(250, 250, 247) : Color.FromArgb(228, 228, 225));
                    using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, p);
                }
                GdiPathHelper.CleanText(g, "只看预览", fPrev, pSel ? GroundTheme.Ink : GroundTheme.Text, new RectangleF(px, py, wNorm, ph), true, true);
            }
        }
        base.OnPaint(e);
    }
}

// Original website's 11-action bottom dock (Move ... Rest) rendered as clean custom-painted tiles.
internal class OriginalMovesDock : Panel
{
    internal class MoveItem
    {
        internal string Id, Label, Clip, Hint, Tip;
        internal float T;
        internal MoveItem(string id, string label, string clip, float t, string hint, string tip)
        { Id = id; Label = label; Clip = clip; T = t; Hint = hint; Tip = tip; }
    }

    internal static readonly MoveItem[] Moves = new MoveItem[]
    {
        new MoveItem("move", "Move", "walk", 0.25f, "自动跟随", "鼠标移动时小猫自动跟随；点击此处演示 4.2 秒 8 字追跑"),
        new MoveItem("left", "Left click", "pawLeft", 0.45f, "左键触发", "鼠标左键点击时拍爪回应（不拦截正常点击）"),
        new MoveItem("right", "Right click", "pawRight", 0.45f, "右键触发", "鼠标右键点击时拍右爪回应（不拦截右键菜单）"),
        new MoveItem("middle", "Middle click", "pawBoth", 0.45f, "中键触发", "鼠标中键点击时双爪同拍回应（不拦截滚轮中键）"),
        new MoveItem("yarn", "Drag yarn", "pawLeft", 0.5f, "拖球/放球", "Ctrl+Shift+左键放毛线球；按住毛线球拖动逗猫；单击球收回"),
        new MoveItem("load", "Load", "loading", 0.3f, "点击演示", "播放原版 4.2 秒额前转圈加载动作（正脸展示小圆环）"),
        new MoveItem("scroll", "Scroll", "roll", 0.5f, "滚轮触发", "滚动鼠标滚轮时小猫原地翻滚一圈（不拦截正常滚轮）"),
        new MoveItem("volume", "Volume", "meow", 0.42f, "音量触发", "调节电脑系统音量时小猫喵叫并显示原版音量条；点击演示步进音量"),
        new MoveItem("gentle", "Shake gently", "purr360", 0.08f, "轻晃鼠标", "左右来回轻晃鼠标时小猫开心转圈呼噜"),
        new MoveItem("hard", "Shake hard", "spinFall", 0.66f, "猛晃鼠标", "快速来回猛晃鼠标时小猫转晕摔倒（原版动作与音效）"),
        new MoveItem("rest", "Rest", "sleep", 0.45f, "闲置入睡", "闲置打瞌睡自动入睡；点击此处让它立刻躺下休息 6 秒")
    };

    private string selectedId = "rest";
    internal string SelectedId
    {
        get { return selectedId; }
        set { if (selectedId != value) { selectedId = value; Invalidate(); } }
    }

    private string coat = "";
    private string framesDir = "";
    private Bitmap[] thumbs = new Bitmap[11];
    private int hoverIdx = -1;
    private Rectangle[] cellRects = new Rectangle[11];
    private ToolTip tt = new ToolTip();
    private int lastTipIdx = -99;
    internal event Action<string> MoveClicked;

    internal OriginalMovesDock()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = GroundTheme.Ground;
        Cursor = Cursors.Hand;
        tt.InitialDelay = 350; tt.ReshowDelay = 150; tt.AutoPopDelay = 6000;
    }

    internal void SetSource(string appFramesDir, string newCoat)
    {
        if (framesDir == appFramesDir && coat == newCoat && thumbs[0] != null) return;
        framesDir = appFramesDir; coat = newCoat;
        ReloadThumbs();
        Invalidate();
    }

    private void ReloadThumbs()
    {
        for (int i = 0; i < thumbs.Length; i++) { if (thumbs[i] != null) { thumbs[i].Dispose(); thumbs[i] = null; } }
        if (string.IsNullOrEmpty(framesDir) || string.IsNullOrEmpty(coat)) return;
        for (int i = 0; i < Moves.Length; i++)
        {
            MoveItem m = Moves[i];
            int cnt = 16;
            if (Clips.All.ContainsKey(m.Clip)) cnt = Clips.All[m.Clip].Count;
            int idx = (int)(m.T * cnt);
            if (idx < 0) idx = 0; if (idx >= cnt) idx = cnt - 1;
            int dir = (m.Id == "load" || m.Id == "volume" || m.Id == "middle") ? 0 : 2;
            string fp = Path.Combine(framesDir, coat, string.Format("{0}_{1}_{2}.png", m.Clip, dir, idx));
            try
            {
                if (!File.Exists(fp)) continue;
                using (Bitmap src = new Bitmap(fp))
                {
                    Bitmap tb = new Bitmap(136, 116, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(tb))
                    {
                        g.Clear(Color.Transparent);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                        int minX = src.Width, minY = src.Height, maxX = -1, maxY = -1;
                        for (int yy = 0; yy < src.Height; yy += 2)
                            for (int xx = 0; xx < src.Width; xx += 2)
                                if (src.GetPixel(xx, yy).A > 18)
                                {
                                    if (xx < minX) minX = xx;
                                    if (xx > maxX) maxX = xx;
                                    if (yy < minY) minY = yy;
                                    if (yy > maxY) maxY = yy;
                                }
                        if (maxX <= minX || maxY <= minY) { minX = 0; minY = 0; maxX = src.Width - 1; maxY = src.Height - 1; }
                        float bw = maxX - minX + 2f, bh = maxY - minY + 2f;
                        float maxW = (m.Id == "yarn") ? 76f : 102f, maxH = 88f;
                        float sc = Math.Min(maxW / bw, maxH / bh);
                        float dw = bw * sc, dh = bh * sc;
                        float cxT = (m.Id == "yarn") ? 50f : 68f;
                        RectangleF dst = new RectangleF(cxT - dw * 0.5f, 98f - dh, dw, dh);
                        g.DrawImage(src, dst, new RectangleF(minX, minY, bw, bh), GraphicsUnit.Pixel);

                        if (m.Id == "yarn")
                        {
                            string yfp = Path.Combine(framesDir, "common", "yarn_4.png");
                            if (File.Exists(yfp))
                            {
                                using (Bitmap yb = new Bitmap(yfp))
                                    g.DrawImage(yb, new RectangleF(76f, 62f, 36f, 36f), new RectangleF(29f, 29f, 62f, 62f), GraphicsUnit.Pixel);
                            }
                        }
                    }
                    thumbs[i] = tb;
                }
            }
            catch { }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = -1;
        for (int i = 0; i < cellRects.Length; i++)
            if (cellRects[i].Contains(e.Location)) { h = i; break; }
        if (h != hoverIdx) { hoverIdx = h; Invalidate(); }
        if (h != lastTipIdx)
        {
            lastTipIdx = h;
            tt.SetToolTip(this, h >= 0 ? (Moves[h].Label + "：" + Moves[h].Tip) : "");
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hoverIdx = -1; Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left)
        {
            for (int i = 0; i < cellRects.Length; i++)
            {
                if (cellRects[i].Contains(e.Location))
                {
                    SelectedId = Moves[i].Id;
                    if (MoveClicked != null) MoveClicked(Moves[i].Id);
                    break;
                }
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bg = new SolidBrush(GroundTheme.Ground)) g.FillRectangle(bg, ClientRectangle);

        using (Font fTitle = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
        using (Font fSub = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular))
        {
            GdiPathHelper.CleanText(g, "原版官网同款动作", fTitle, GroundTheme.Ink, new RectangleF(6f, 2f, 200f, 24f), false, true);
            GdiPathHelper.CleanText(g, "点击演示 · 开关控制真实触发", fSub, GroundTheme.Muted, new RectangleF(Math.Max(210f, Width - 250f), 2f, Math.Max(20f, Width - Math.Max(216f, Width - 244f)), 24f), true, true);
        }

        float gridLeft = 4f, gridTop = 32f;
        float gridW = Math.Max(110f, Width - 8f), gridH = Math.Max(90f, Height - gridTop - 4f);
        float cw = gridW / Moves.Length;
        float u = Math.Min(1f, Math.Max(0.65f, Math.Min(cw / 96f, gridH / 122f)));

        for (int i = 0; i < Moves.Length; i++)
        {
            float x0 = gridLeft + i * cw;
            cellRects[i] = new Rectangle((int)x0, (int)gridTop, (int)cw, (int)gridH);
            float cx = x0 + cw * 0.5f;
            bool sel = (SelectedId == Moves[i].Id);
            bool hov = (hoverIdx == i);

            float ey = gridTop + 64f * u;
            float ew = Math.Min(cw - 4f, 74f * u), eh = ew * 0.38f;
            if (sel || hov)
            {
                using (SolidBrush eb = new SolidBrush(sel ? GroundTheme.Amber : GroundTheme.Dim))
                    g.FillEllipse(eb, cx - ew * 0.5f, ey - eh * 0.5f, ew, eh);
            }

            if (thumbs[i] != null)
            {
                float tw = Math.Min(cw - 1f, 92f * u);
                float th = tw * (116f / 136f);
                float ty = ey - th * (98f / 116f) + 1.5f;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(thumbs[i], cx - tw * 0.5f, ty, tw, th);
            }

            float fs = Math.Max(7.5f, 10f * Math.Max(0.82f, u));
            Font fl = null;
            while (fs >= 7f)
            {
                fl = new Font("Segoe UI", fs, sel ? FontStyle.Bold : FontStyle.Regular);
                SizeF sz = ActionFx.MeasureStringClean(g, Moves[i].Label, fl);
                if (sz.Width <= cw - 1f) break;
                fl.Dispose(); fl = null;
                fs -= 0.4f;
            }
            if (fl == null) fl = new Font("Segoe UI", 7f, sel ? FontStyle.Bold : FontStyle.Regular);
            using (fl)
            {
                GdiPathHelper.CleanText(g, Moves[i].Label, fl, sel ? GroundTheme.Ink : GroundTheme.Text, new RectangleF(x0, gridTop + 85f * u, cw, 21f * u + 4f), true, true);
            }
            using (Font fh = new Font("Microsoft YaHei UI", 7.2f, FontStyle.Regular))
                GdiPathHelper.CleanText(g, Moves[i].Hint, fh, GroundTheme.Muted, new RectangleF(x0, gridTop + 106f * u, cw, 19f * u + 2f), true, true);
        }
        base.OnPaint(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            for (int i = 0; i < thumbs.Length; i++) if (thumbs[i] != null) thumbs[i].Dispose();
            thumbs = new Bitmap[11];
            if (tt != null) tt.Dispose();
        }
        base.Dispose(disposing);
    }
}


internal static class AppIcon
{
    private static Icon cached = null;
    internal static Icon Load()
    {
        try
        {
            if (cached == null)
            {
                string exe = Application.ExecutablePath;
                if (File.Exists(exe)) cached = Icon.ExtractAssociatedIcon(exe);
            }
            if (cached != null) return (Icon)cached.Clone();
        }
        catch { }
        return (Icon)SystemIcons.Application.Clone();
    }
}

// Original #vol HUD pill renderer (exact SVG speaker icon paths, amber bottom-up fill, gray on mute).
internal static class VolHudRenderer
{
    internal static void Draw(Graphics g, float cx, float bottomY, float scalePx, double vol01, bool muted, double alpha01)
    {
        if (alpha01 <= 0.01) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float W = 40f * scalePx, H = 170f * scalePx;
        float x = cx - W * 0.5f, y = bottomY - H;
        int a = (int)Math.Max(0, Math.Min(255, alpha01 * 255));
        GraphicsState gs = g.Save();
        try
        {
            // Soft shadow
            using (GraphicsPath sp = GdiPathHelper.RoundRect(new RectangleF(x + 1f, y + 4f * scalePx, W, H), W * 0.5f))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb((int)(22 * alpha01), 0, 0, 0)))
                g.FillPath(sb, sp);

            using (GraphicsPath pp = GdiPathHelper.RoundRect(new RectangleF(x, y, W, H), W * 0.5f))
            {
                using (SolidBrush pb = new SolidBrush(Color.FromArgb(a, GroundTheme.Paper))) g.FillPath(pb, pp);
                GraphicsState clipS = g.Save();
                try
                {
                    g.SetClip(pp);
                    double vf = vol01 < 0.0 ? 0.0 : (vol01 > 1.0 ? 1.0 : vol01);
                    float fillH = (float)(H * (muted ? 0.0 : vf));
                    if (muted) fillH = H; // muted: gray bar fills whole pill like original mute state
                    using (SolidBrush fb = new SolidBrush(Color.FromArgb(a, muted ? GroundTheme.Line : GroundTheme.Amber)))
                        g.FillRectangle(fb, x - 2f, bottomY - fillH, W + 4f, fillH + 2f);
                }
                finally { g.Restore(clipS); }
            }

            // Speaker icon at bottom square with 24% padding, SVG viewBox 0..24
            float pad = 0.24f * W;
            float ox = x + pad, oy = bottomY - W + pad, s = (W - 2f * pad) / 24f;
            using (SolidBrush inkB = new SolidBrush(Color.FromArgb(a, GroundTheme.Ink)))
            using (Pen inkP = new Pen(Color.FromArgb(a, GroundTheme.Ink), Math.Max(1.2f, 2.2f * s)))
            {
                inkP.StartCap = LineCap.Round; inkP.EndCap = LineCap.Round; inkP.LineJoin = LineJoin.Round;
                GraphicsPath spk = new GraphicsPath();
                PointF[] pts = new PointF[]
                {
                    new PointF(ox + 3f * s, oy + 9.5f * s), new PointF(ox + 6.5f * s, oy + 9.5f * s),
                    new PointF(ox + 11f * s, oy + 5.5f * s), new PointF(ox + 11f * s, oy + 18.5f * s),
                    new PointF(ox + 6.5f * s, oy + 14.5f * s), new PointF(ox + 3f * s, oy + 14.5f * s)
                };
                spk.AddPolygon(pts);
                g.FillPath(inkB, spk);
                if (muted)
                {
                    g.DrawLine(inkP, ox + 15.5f * s, oy + 9.5f * s, ox + 20.5f * s, oy + 14.5f * s);
                    g.DrawLine(inkP, ox + 20.5f * s, oy + 9.5f * s, ox + 15.5f * s, oy + 14.5f * s);
                }
                else
                {
                    if (vol01 >= 0.28)
                        g.DrawArc(inkP, ox + (11.944f - 4f) * s, oy + (12f - 4f) * s, 8f * s, 8f * s, -44.5f, 89f);
                    if (vol01 >= 0.62)
                        g.DrawArc(inkP, ox + (12.086f - 8f) * s, oy + (12f - 8f) * s, 16f * s, 16f * s, -44.4f, 88.8f);
                }
            }
        }
        finally { g.Restore(gs); }
    }
}

// Floating non-activating, click-through hand gesture badge next to cursor (works with or without white-dot cursor).
internal class YarnBallOverlay : Form
{
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    private IntPtr memDc = IntPtr.Zero, dib = IntPtr.Zero, oldObj = IntPtr.Zero, dibBits = IntPtr.Zero;
    private byte[] pxBuf = null;
    private int bw = 0, bh = 0;
    private bool shown = false, disposedOverlay = false;
    internal bool BadgeVisible { get { return shown; } }

    internal YarnBallOverlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(10, 10);
        Location = new Point(-5000, -5000);
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    private void EnsureDib(int w, int h)
    {
        if (memDc != IntPtr.Zero && bw == w && bh == h) return;
        FreeDib();
        bw = w; bh = h;
        Native.BITMAPINFO bmi = new Native.BITMAPINFO();
        bmi.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFO));
        bmi.biWidth = w; bmi.biHeight = -h;
        bmi.biPlanes = 1; bmi.biBitCount = 32; bmi.biCompression = 0;
        IntPtr bits;
        memDc = Native.CreateCompatibleDC(IntPtr.Zero);
        dib = Native.CreateDIBSection(memDc, ref bmi, 0, out bits, IntPtr.Zero, 0);
        dibBits = bits;
        oldObj = Native.SelectObject(memDc, dib);
        pxBuf = new byte[w * h * 4];
    }

    private void FreeDib()
    {
        if (dib != IntPtr.Zero && oldObj != IntPtr.Zero) { Native.SelectObject(memDc, oldObj); oldObj = IntPtr.Zero; }
        if (dib != IntPtr.Zero) { Native.DeleteObject(dib); dib = IntPtr.Zero; }
        if (memDc != IntPtr.Zero) { Native.DeleteDC(memDc); memDc = IntPtr.Zero; }
        dibBits = IntPtr.Zero;
    }

    // Independent layered window so dragged / tossed yarn ball is never clipped by the cat window bounds.
    internal static Bitmap ComposeYarnImage(Bitmap frame, PointF[] tailScreen, double floorScreenX, double floorScreenY,
        double ballCenterScreenX, double ballCenterScreenY, double ballH, double yarnR, double s,
        int originX, int originY, int side)
    {
        Bitmap bmp = new Bitmap(side, side, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceOver;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float lx = (float)(floorScreenX - originX), ly = (float)(floorScreenY - originY);
            float shScale = (float)(1.0 - Math.Min(0.35, ballH / (90.0 * s)));
            using (SolidBrush shBr = new SolidBrush(Color.FromArgb(34, 0, 0, 0)))
                g.FillEllipse(shBr, lx - (float)yarnR * 1.05f * shScale, ly - (float)yarnR * 0.36f * shScale,
                    (float)yarnR * 2.1f * shScale, (float)yarnR * 0.72f * shScale);

            if (tailScreen != null && tailScreen.Length >= 2)
            {
                PointF[] pts = new PointF[tailScreen.Length];
                for (int i = 0; i < pts.Length; i++)
                    pts[i] = new PointF((float)(tailScreen[i].X - originX), (float)(tailScreen[i].Y - originY));
                using (Pen halo = new Pen(Color.FromArgb(246, 246, 243), (float)(5.2 * s)))
                {
                    halo.StartCap = LineCap.Round; halo.EndCap = LineCap.Round; halo.LineJoin = LineJoin.Round;
                    g.DrawCurve(halo, pts, 0.45f);
                }
                using (Pen gold = new Pen(Color.FromArgb(233, 181, 58), (float)(2.6 * s)))
                {
                    gold.StartCap = LineCap.Round; gold.EndCap = LineCap.Round; gold.LineJoin = LineJoin.Round;
                    g.DrawCurve(gold, pts, 0.45f);
                }
            }

            if (frame != null)
            {
                float dw = (float)(120.0 * (yarnR / 26.0));
                float cx = (float)(ballCenterScreenX - originX), cy = (float)(ballCenterScreenY - originY);
                g.DrawImage(frame, cx - dw / 2, cy - dw / 2, dw, dw);
            }
        }
        return bmp;
    }

    internal void ShowYarn(Bitmap frame, PointF[] tailScreen, double floorScreenX, double floorScreenY,
        double ballCenterScreenX, double ballCenterScreenY, double ballH, double yarnR, double s,
        bool inFront, IntPtr catHwnd)
    {
        if (disposedOverlay || IsDisposed) return;
        int side = Math.Max(160, (int)Math.Ceiling(360.0 * s));
        EnsureDib(side, side);
        int originX = (int)Math.Round(ballCenterScreenX - side * 0.5);
        int originY = (int)Math.Round(ballCenterScreenY - side * 0.5);

        using (Bitmap bmp = ComposeYarnImage(frame, tailScreen, floorScreenX, floorScreenY, ballCenterScreenX, ballCenterScreenY, ballH, yarnR, s, originX, originY, side))
        {
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, side, side), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = bd.Stride;
                byte[] raw = new byte[stride * side];
                Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
                for (int y = 0; y < side; y++)
                {
                    int ro = y * stride, po = y * side * 4;
                    for (int x = 0; x < side * 4; x += 4)
                    {
                        byte a = raw[ro + x + 3];
                        pxBuf[po + x + 3] = a;
                        if (a == 0) { pxBuf[po + x] = 0; pxBuf[po + x + 1] = 0; pxBuf[po + x + 2] = 0; }
                        else if (a < 255)
                        {
                            pxBuf[po + x] = (byte)(raw[ro + x] * a / 255);
                            pxBuf[po + x + 1] = (byte)(raw[ro + x + 1] * a / 255);
                            pxBuf[po + x + 2] = (byte)(raw[ro + x + 2] * a / 255);
                        }
                        else
                        {
                            pxBuf[po + x] = raw[ro + x]; pxBuf[po + x + 1] = raw[ro + x + 1]; pxBuf[po + x + 2] = raw[ro + x + 2];
                        }
                    }
                }
            }
            finally { bmp.UnlockBits(bd); }
        }

        Marshal.Copy(pxBuf, 0, dibBits, pxBuf.Length);
        Native.POINT ptDst = new Native.POINT { X = originX, Y = originY };
        Native.SIZE size = new Native.SIZE { cx = side, cy = side };
        Native.POINT ptSrc = new Native.POINT { X = 0, Y = 0 };
        Native.BLENDFUNCTION bf = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
        Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref ptDst, ref size, memDc, ref ptSrc, 0, ref bf, 2);
        if (!shown) { ShowWindow(Handle, Native.SW_SHOWNOACTIVATE); shown = true; }

        // Preserve original depth: ball rolls behind cat on one half of rotation, in front on the other
        if (catHwnd != IntPtr.Zero)
        {
            if (inFront)
                Native.SetWindowPos(Handle, catHwnd, originX, originY, 0, 0, 0x0011u);
            else
            {
                Native.SetWindowPos(Handle, catHwnd, originX, originY, 0, 0, 0x0011u);
                Native.SetWindowPos(catHwnd, Handle, 0, 0, 0, 0, 0x0013u);
            }
        }
    }

    internal void HideBadge()
    {
        if (!shown) return;
        try { ShowWindow(Handle, Native.SW_HIDE); } catch { }
        shown = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (!disposedOverlay)
        {
            disposedOverlay = true;
            HideBadge();
            FreeDib();
        }
        base.Dispose(disposing);
    }
}

class HandHintOverlay : Form
{
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    private IntPtr memDc = IntPtr.Zero, dib = IntPtr.Zero, oldObj = IntPtr.Zero, dibBits = IntPtr.Zero;
    private byte[] pxBuf = null;
    private int bw = 0, bh = 0;
    private bool shown = false, disposedOverlay = false;
    internal bool BadgeVisible { get { return shown; } }

    internal HandHintOverlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(10, 10);
        Location = new Point(-5000, -5000);
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    private void EnsureDib(int w, int h)
    {
        if (memDc != IntPtr.Zero && bw == w && bh == h) return;
        FreeDib();
        bw = w; bh = h;
        Native.BITMAPINFO bmi = new Native.BITMAPINFO();
        bmi.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFO));
        bmi.biWidth = w; bmi.biHeight = -h;
        bmi.biPlanes = 1; bmi.biBitCount = 32; bmi.biCompression = 0;
        IntPtr bits;
        memDc = Native.CreateCompatibleDC(IntPtr.Zero);
        dib = Native.CreateDIBSection(memDc, ref bmi, 0, out bits, IntPtr.Zero, 0);
        dibBits = bits;
        oldObj = Native.SelectObject(memDc, dib);
        pxBuf = new byte[w * h * 4];
    }

    private void FreeDib()
    {
        if (dib != IntPtr.Zero && oldObj != IntPtr.Zero) { Native.SelectObject(memDc, oldObj); oldObj = IntPtr.Zero; }
        if (dib != IntPtr.Zero) { Native.DeleteObject(dib); dib = IntPtr.Zero; }
        if (memDc != IntPtr.Zero) { Native.DeleteDC(memDc); memDc = IntPtr.Zero; }
        dibBits = IntPtr.Zero;
    }

    // state: 1 = open hand icon only (no text), 2 = closed grabbing fist icon only (no text)
    internal void ShowBadge(int mx, int my, int state, double dpiFactor)
    {
        if (disposedOverlay || IsDisposed) return;
        float k = (float)Math.Max(0.85, Math.Min(1.8, dpiFactor));
        int w = (int)Math.Round(34 * k), h = (int)Math.Round(34 * k);
        EnsureDib(w, h);
        using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                DrawBadgeCapsule(g, k, state);
            }

            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = bd.Stride;
                byte[] raw = new byte[stride * h];
                Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
                for (int y = 0; y < h; y++)
                {
                    int ro = y * stride, po = y * w * 4;
                    for (int x = 0; x < w * 4; x += 4)
                    {
                        byte a = raw[ro + x + 3];
                        pxBuf[po + x + 3] = a;
                        if (a == 0) { pxBuf[po + x] = 0; pxBuf[po + x + 1] = 0; pxBuf[po + x + 2] = 0; }
                        else if (a < 255)
                        {
                            pxBuf[po + x] = (byte)(raw[ro + x] * a / 255);
                            pxBuf[po + x + 1] = (byte)(raw[ro + x + 1] * a / 255);
                            pxBuf[po + x + 2] = (byte)(raw[ro + x + 2] * a / 255);
                        }
                        else
                        {
                            pxBuf[po + x] = raw[ro + x]; pxBuf[po + x + 1] = raw[ro + x + 1]; pxBuf[po + x + 2] = raw[ro + x + 2];
                        }
                    }
                }
            }
            finally { bmp.UnlockBits(bd); }
        }

        if (dibBits != IntPtr.Zero) Marshal.Copy(pxBuf, 0, dibBits, pxBuf.Length);

        Rectangle vb = SystemInformation.VirtualScreen;
        int gap = (int)Math.Round(40 * k);
        int px = mx + gap, py = my - h / 2;
        if (px + w > vb.Right - 2) px = mx - w - gap;
        if (py < vb.Top + 2) py = vb.Top + 2;
        if (py + h > vb.Bottom - 2) py = vb.Bottom - h - 2;
        if (px < vb.Left + 2) px = vb.Left + 2;

        Native.POINT ptDst = new Native.POINT { X = px, Y = py };
        Native.SIZE size = new Native.SIZE { cx = w, cy = h };
        Native.POINT ptSrc = new Native.POINT { X = 0, Y = 0 };
        Native.BLENDFUNCTION bf = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
        Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref ptDst, ref size, memDc, ref ptSrc, 0, ref bf, 2);
        if (!shown) { ShowWindow(Handle, Native.SW_SHOWNOACTIVATE); shown = true; }
    }

    internal void HideBadge()
    {
        if (!shown) return;
        try { ShowWindow(Handle, Native.SW_HIDE); } catch { }
        shown = false;
    }

    private static void DrawBadgeCapsule(Graphics g, float k, int state)
    {
        float w = (float)Math.Round(34 * k), h = (float)Math.Round(34 * k);
        float pad = 3f * k;
        RectangleF pill = new RectangleF(pad, pad, w - 2 * pad, h - 2 * pad);
        float r = pill.Height * 0.44f;
        using (GraphicsPath sp = GdiPathHelper.RoundRect(new RectangleF(pill.X + 0.5f, pill.Y + 2f * k, pill.Width, pill.Height), r))
        using (SolidBrush sb = new SolidBrush(Color.FromArgb(34, 0, 0, 0))) g.FillPath(sb, sp);
        using (GraphicsPath pp = GdiPathHelper.RoundRect(pill, r))
        using (SolidBrush pb = new SolidBrush(state == 2 ? GroundTheme.Amber : Color.FromArgb(250, 249, 246)))
            g.FillPath(pb, pp);
        using (GraphicsPath pp = GdiPathHelper.RoundRect(pill, r))
        using (Pen lp = new Pen(Color.FromArgb(40, 5, 5, 5), 1f)) g.DrawPath(lp, pp);

        // Pure icon badge: no text at all
        float hs = k * 0.98f;
        float hx = pill.X + pill.Width * 0.5f - (state == 2 ? 12.2f : 11.4f) * hs;
        float hy = pill.Y + pill.Height * 0.5f - (state == 2 ? 10.5f : 11.8f) * hs;
        DrawHandIcon(g, hx, hy, hs, state == 2);
    }

    internal static void RenderBadgePreview(int state, string outPath)
    {
        int side = 204; // 6x of 34px badge
        using (Bitmap bmp = new Bitmap(side, side, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(235, 236, 238));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                GraphicsState st = g.Save();
                g.ScaleTransform(6f, 6f);
                DrawBadgeCapsule(g, 1f, state);
                g.Restore(st);
            }
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    private static GraphicsPath MakeRotCapsule(float cx, float cy, float len, float thick, float deg)
    {
        using (GraphicsPath raw = GdiPathHelper.RoundRect(new RectangleF(-len * 0.5f, -thick * 0.5f, len, thick), thick * 0.5f))
        {
            double rad = deg * Math.PI / 180.0;
            double ca = Math.Cos(rad), sa = Math.Sin(rad);
            PointF[] src = raw.PathPoints;
            PointF[] dst = new PointF[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                double lx = src[i].X, ly = src[i].Y;
                dst[i] = new PointF((float)(lx * ca - ly * sa + cx), (float)(lx * sa + ly * ca + cy));
            }
            return new GraphicsPath(dst, raw.PathTypes, FillMode.Winding);
        }
    }

    private static GraphicsPath MakeSegCapsule(float x1, float y1, float x2, float y2, float thick)
    {
        double dx = x2 - x1, dy = y2 - y1;
        double L = Math.Sqrt(dx * dx + dy * dy);
        if (L < 0.01) L = 0.01;
        double phi = Math.Atan2(dy, dx);
        double r = thick * 0.5;
        System.Collections.Generic.List<PointF> pts = new System.Collections.Generic.List<PointF>();
        for (int i = 0; i <= 10; i++)
        {
            double a = (phi - Math.PI * 0.5) + Math.PI * i / 10.0;
            pts.Add(new PointF((float)(x2 + Math.Cos(a) * r), (float)(y2 + Math.Sin(a) * r)));
        }
        for (int i = 0; i <= 10; i++)
        {
            double a = (phi + Math.PI * 0.5) + Math.PI * i / 10.0;
            pts.Add(new PointF((float)(x1 + Math.Cos(a) * r), (float)(y1 + Math.Sin(a) * r)));
        }
        GraphicsPath p = new GraphicsPath(FillMode.Winding);
        p.AddPolygon(pts.ToArray());
        p.CloseFigure();
        return p;
    }

    // Two-pass union silhouette: pass 1 fills + thick-strokes every part in ink (outer silhouette),
    // pass 2 fills + thin-strokes every part in fill color (covers inner boundaries, leaves clean outer ink ring, zero internal seam lines).
    private static void FillUnionParts(Graphics g, System.Collections.Generic.List<GraphicsPath> parts, Color fillColor, float s, float inkW = 4.4f, float fillW = 2.4f)
    {
        using (SolidBrush inkB = new SolidBrush(GroundTheme.Ink))
        using (Pen inkP = new Pen(GroundTheme.Ink, inkW * s) { LineJoin = LineJoin.Round })
        using (SolidBrush fillB = new SolidBrush(fillColor))
        using (Pen fillP = new Pen(fillColor, fillW * s) { LineJoin = LineJoin.Round })
        {
            foreach (GraphicsPath p in parts) { g.FillPath(inkB, p); g.DrawPath(inkP, p); }
            foreach (GraphicsPath p in parts) { g.FillPath(fillB, p); g.DrawPath(fillP, p); }
        }
        foreach (GraphicsPath p in parts) p.Dispose();
    }

    private static void DrawHandIcon(Graphics g, float x, float y, float s, bool grabbing)
    {
        Color cream = Color.FromArgb(255, 253, 246);
        if (!grabbing)
        {
            // Open hand (palm facing viewer, thumb splayed up-left): 4 spread fingers with clear notches between tips
            System.Collections.Generic.List<GraphicsPath> parts = new System.Collections.Generic.List<GraphicsPath>();
            parts.Add(GdiPathHelper.RoundRect(new RectangleF(x + 4.4f * s, y + 10.2f * s, 17.2f * s, 11.2f * s), 4.2f * s));
            parts.Add(MakeSegCapsule(x + 5.4f * s, y + 12.8f * s, x + 4.7f * s, y + 7.2f * s, 3.0f * s));  // pinky
            parts.Add(MakeSegCapsule(x + 10.4f * s, y + 12.4f * s, x + 10.0f * s, y + 4.5f * s, 3.0f * s));  // ring
            parts.Add(MakeSegCapsule(x + 15.4f * s, y + 12.4f * s, x + 15.2f * s, y + 3.6f * s, 3.0f * s));  // middle
            parts.Add(MakeSegCapsule(x + 20.4f * s, y + 12.8f * s, x + 20.8f * s, y + 5.4f * s, 3.0f * s));  // index
            parts.Add(MakeSegCapsule(x + 5.8f * s, y + 15.8f * s, x + 2.0f * s, y + 11.2f * s, 3.4f * s));   // thumb
            FillUnionParts(g, parts, cream, s, 3.2f, 1.0f);
        }
        else
        {
            // Gripping fist (back of hand): rounded palm body + 4 knuckle bumps merged cleanly, thumb curled across front
            System.Collections.Generic.List<GraphicsPath> parts = new System.Collections.Generic.List<GraphicsPath>();
            parts.Add(GdiPathHelper.RoundRect(new RectangleF(x + 4.6f * s, y + 6.4f * s, 15.2f * s, 14.8f * s), 4.8f * s));
            parts.Add(GdiPathHelper.RoundRect(new RectangleF(x + 5.0f * s, y + 4.4f * s, 3.6f * s, 6.5f * s), 1.8f * s));
            parts.Add(GdiPathHelper.RoundRect(new RectangleF(x + 8.6f * s, y + 3.9f * s, 3.7f * s, 7f * s), 1.85f * s));
            parts.Add(GdiPathHelper.RoundRect(new RectangleF(x + 12.3f * s, y + 4.2f * s, 3.6f * s, 6.7f * s), 1.8f * s));
            parts.Add(GdiPathHelper.RoundRect(new RectangleF(x + 15.9f * s, y + 5.1f * s, 3.4f * s, 6.2f * s), 1.7f * s));
            FillUnionParts(g, parts, cream, s);

            // Three short finger separation creases
            using (Pen crease = new Pen(Color.FromArgb(215, 76, 76, 74), 1.15f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(crease, x + 8.5f * s, y + 7.4f * s, x + 8.5f * s, y + 11.4f * s);
                g.DrawLine(crease, x + 12.1f * s, y + 7.4f * s, x + 12.1f * s, y + 11.4f * s);
                g.DrawLine(crease, x + 15.7f * s, y + 7.6f * s, x + 15.7f * s, y + 11.4f * s);
            }
            // Thumb curled horizontally over lower-left knuckles
            using (GraphicsPath tp = MakeRotCapsule(x + 8.0f * s, y + 14.6f * s, 11.6f * s, 4.4f * s, -8f))
            using (SolidBrush fb = new SolidBrush(cream))
            using (Pen tpPen = new Pen(GroundTheme.Ink, 1.35f * s) { LineJoin = LineJoin.Round })
            {
                g.FillPath(fb, tp);
                g.DrawPath(tpPen, tp);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (!disposedOverlay)
        {
            disposedOverlay = true;
            FreeDib();
        }
        base.Dispose(disposing);
    }
}
