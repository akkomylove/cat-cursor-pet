using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

// Left persistent category rail + top persistent search box + search results dropdown + jump & highlight.
internal sealed class CategoryNavRail : Panel
{
    private static readonly string[] CatTitles = { "手感与互动", "外观与光标", "动作库", "玩具与拖拽", "电子宠物", "自定义工坊" };
    private static readonly string[] CatSubs = { "速度 · 躲避", "毛色 · 光标", "动作 · 随机", "毛球 · 抓头", "喂食 · 作息", "导入 · 皮肤" };
    private static readonly int[] CatGuideIdx = { 0, 4, 1, 2, 5, 6 };

    private int selected = 0;
    private int hovered = -1;
    public event Action<int> ItemClicked;

    public CategoryNavRail()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(245, 246, 248);
        Cursor = Cursors.Hand;
    }

    public void SetSelectedSilent(int idx)
    {
        if (idx < 0 || idx >= CatTitles.Length) return;
        selected = idx;
        Invalidate();
    }

    private int RowHeight { get { return Math.Max(48, Height / 11); } }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int rh = RowHeight, gap = 8;
        int idx = -1;
        for (int i = 0; i < CatTitles.Length; i++)
        {
            int top = 6 + i * (rh + gap);
            if (e.Y >= top && e.Y < top + rh) { idx = i; break; }
        }
        if (idx != hovered) { hovered = idx; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hovered = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        int rh = RowHeight, gap = 8;
        for (int i = 0; i < CatTitles.Length; i++)
        {
            int top = 6 + i * (rh + gap);
            if (e.Y >= top && e.Y < top + rh)
            {
                selected = i;
                Invalidate();
                if (ItemClicked != null) ItemClicked(i);
                break;
            }
        }
        base.OnMouseClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        int w = ClientSize.Width;
        using (SolidBrush bg = new SolidBrush(Color.FromArgb(245, 246, 248))) e.Graphics.FillRectangle(bg, ClientRectangle);

        Font fTitle = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        Font fSub = new Font("Microsoft YaHei UI", 7.5f, FontStyle.Regular);
        Font fBadge = new Font("Microsoft YaHei UI", 7.5f, FontStyle.Bold);
        int rh = RowHeight, gap = 8;
        for (int i = 0; i < CatTitles.Length; i++)
        {
            int top = 6 + i * (rh + gap);
            bool sel = (i == selected);
            bool hov = (i == hovered);
            Rectangle r = new Rectangle(2, top, Math.Max(20, w - 4), rh);
            using (GraphicsPath gp = UiStyle.RoundPath(r, 10))
            {
                Color fill = sel ? Color.White : (hov ? Color.FromArgb(235, 237, 242) : Color.FromArgb(245, 246, 248));
                using (SolidBrush b = new SolidBrush(fill)) e.Graphics.FillPath(b, gp);
                if (sel)
                {
                    using (Pen p = new Pen(Color.FromArgb(225, 225, 230), 1f)) e.Graphics.DrawPath(p, gp);
                    Rectangle bar = new Rectangle(2, top + rh / 2 - 12, 4, 24);
                    using (GraphicsPath bp = UiStyle.RoundPath(bar, 2))
                    using (SolidBrush bb = new SolidBrush(UiStyle.Accent))
                        e.Graphics.FillPath(bb, bp);
                }
            }

            int iconX = 16, iconY = top + (rh - 22) / 2;
            Color accent = sel ? UiStyle.AccentText : (hov ? UiStyle.InkSoft : UiStyle.Muted);
            using (SolidBrush ib = new SolidBrush(sel ? UiStyle.AccentSoft : Color.FromArgb(235, 237, 242)))
                e.Graphics.FillEllipse(ib, iconX, iconY, 22, 22);
            TextRenderer.DrawText(e.Graphics, (i + 1).ToString(), fBadge, new Rectangle(iconX, iconY, 22, 22), accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int tx = iconX + 30, tw = Math.Max(20, r.Right - tx - 8);
            TextRenderer.DrawText(e.Graphics, CatTitles[i], fTitle, new Rectangle(tx, top + 6, tw, 24),
                sel ? UiStyle.Ink : UiStyle.InkSoft, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, CatSubs[i], fSub, new Rectangle(tx, top + 27, tw, 22),
                UiStyle.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        int tipY = 6 + CatTitles.Length * (rh + gap) + 6;
        if (Height - tipY >= 76)
        {
            using (Pen p = new Pen(Color.FromArgb(226, 228, 234), 1f)) e.Graphics.DrawLine(p, 10, tipY, w - 10, tipY);
            TextRenderer.DrawText(e.Graphics, "Ctrl+F 搜功能\r\n试试：躲 / 猫爪", fSub, new Rectangle(12, tipY + 8, Math.Max(20, w - 24), 54),
                UiStyle.Muted, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }
        fTitle.Dispose(); fSub.Dispose(); fBadge.Dispose();
        base.OnPaint(e);
    }
}

internal sealed class SearchBoxHostPanel : Panel
{
    public readonly TextBox InnerBox;
    public event EventHandler EscapePressed, EnterPressed;
    public event KeyEventHandler ArrowPressed;
    public bool ShowClearBadge = false;

    public SearchBoxHostPanel(TextBox box)
    {
        InnerBox = box;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(245, 246, 248);
        box.BorderStyle = BorderStyle.None;
        box.BackColor = Color.White;
        box.ForeColor = UiStyle.Ink;
        box.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
        Controls.Add(box);
        box.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { if (EscapePressed != null) EscapePressed(this, EventArgs.Empty); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Enter) { if (EnterPressed != null) EnterPressed(this, EventArgs.Empty); e.Handled = true; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) { if (ArrowPressed != null) ArrowPressed(this, new KeyEventArgs(e.KeyData)); e.Handled = true; e.SuppressKeyPress = true; }
        };
        box.GotFocus += delegate { Invalidate(); };
        box.LostFocus += delegate { Invalidate(); };
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        int w = Math.Max(20, Width - 46);
        InnerBox.SetBounds(32, Math.Max(2, (Height - InnerBox.Height) / 2), w, InnerBox.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bg = new SolidBrush(Color.FromArgb(245, 246, 248))) e.Graphics.FillRectangle(bg, ClientRectangle);
        Rectangle r = new Rectangle(1, 1, Math.Max(2, Width - 3), Math.Max(2, Height - 3));
        using (GraphicsPath gp = UiStyle.RoundPath(r, 11))
        using (SolidBrush b = new SolidBrush(Color.White))
            e.Graphics.FillPath(b, gp);
        using (GraphicsPath gp = UiStyle.RoundPath(r, 11))
        using (Pen p = new Pen(InnerBox.Focused ? UiStyle.Accent : UiStyle.Line, InnerBox.Focused ? 1.6f : 1f))
            e.Graphics.DrawPath(p, gp);

        using (Pen p = new Pen(InnerBox.Focused ? UiStyle.AccentText : UiStyle.Muted, 1.8f))
        {
            e.Graphics.DrawEllipse(p, 11, Height / 2 - 8, 11, 11);
            e.Graphics.DrawLine(p, 20, Height / 2 + 1, 25, Height / 2 + 6);
        }

        if (InnerBox.Text.Length == 0 && !InnerBox.Focused)
        {
            TextRenderer.DrawText(e.Graphics, "搜索功能（Ctrl+F）", InnerBox.Font, new Rectangle(32, 0, Math.Max(20, Width - 50), Height), UiStyle.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
        if (InnerBox.Text.Length > 0)
        {
            TextRenderer.DrawText(e.Graphics, "×", InnerBox.Font, new Rectangle(Width - 24, 0, 20, Height), UiStyle.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        base.OnPaint(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (e.X >= Width - 26 && InnerBox.Text.Length > 0) InnerBox.Text = "";
        InnerBox.Focus();
        base.OnMouseClick(e);
    }
}

internal sealed class SearchDropPanel : Panel
{
    public readonly List<string> TopLine = new List<string>();
    public readonly List<string> SubLine = new List<string>();
    public readonly List<string> Badge = new List<string>();
    public string HeaderText = "";
    public string FooterText = "";
    public int SelectedIdx = 0;
    public event Action<int> RowClicked;

    public SearchDropPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
        Cursor = Cursors.Hand;
    }

    private int RowHeight { get { return 52; } }
    private int HeaderHeight { get { return 34; } }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int idx = (e.Y - HeaderHeight) / RowHeight;
        if (e.Y < HeaderHeight) idx = -1;
        if (idx >= 0 && idx < SubLine.Count && idx != SelectedIdx) { SelectedIdx = idx; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        int idx = (e.Y - HeaderHeight) / RowHeight;
        if (idx >= 0 && idx < SubLine.Count) { SelectedIdx = idx; if (RowClicked != null) RowClicked(idx); }
        base.OnMouseClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle all = new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height));
        using (SolidBrush wb = new SolidBrush(Color.White)) e.Graphics.FillRectangle(wb, all);
        using (Pen border = new Pen(Color.FromArgb(214, 216, 224), 1f))
        using (GraphicsPath bp = UiStyle.RoundPath(new Rectangle(1, 1, Width - 3, Height - 3), 10))
        {
            e.Graphics.DrawPath(border, bp);
        }
        using (SolidBrush hb = new SolidBrush(Color.FromArgb(250, 250, 252))) e.Graphics.FillRectangle(hb, new Rectangle(2, 2, Width - 4, HeaderHeight - 1));
        using (Font hf = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
            TextRenderer.DrawText(e.Graphics, HeaderText, hf, new Rectangle(12, 2, Math.Max(20, Width - 24), HeaderHeight - 2), UiStyle.InkSoft,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

        Font bf = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
        Font sf = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular);
        Font bgf = new Font("Microsoft YaHei UI", 7.5f, FontStyle.Regular);
        for (int i = 0; i < SubLine.Count && i < TopLine.Count; i++)
        {
            int y = HeaderHeight + i * RowHeight;
            Rectangle rr = new Rectangle(5, y, Width - 10, RowHeight);
            if (i == SelectedIdx)
            {
                using (GraphicsPath gp = UiStyle.RoundPath(rr, 8))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(251, 243, 220))) e.Graphics.FillPath(sb, gp);
            }
            if (i > 0)
                using (Pen lp = new Pen(Color.FromArgb(242, 243, 246), 1f)) e.Graphics.DrawLine(lp, 14, y, Width - 14, y);

            string badgeTxt = i < Badge.Count ? Badge[i] : "";
            Size bsz = TextRenderer.MeasureText(badgeTxt, bgf, new Size(0, 0), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            int bw = bsz.Width + 14, bh = 20;
            Rectangle br = new Rectangle(14, y + 6, bw, bh);
            using (GraphicsPath gp = UiStyle.RoundPath(br, 6))
            using (SolidBrush sb = new SolidBrush(UiStyle.AccentSoft)) e.Graphics.FillPath(sb, gp);
            TextRenderer.DrawText(e.Graphics, badgeTxt, bgf, br, UiStyle.AccentText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int titleX = 14 + bw + 8;
            TextRenderer.DrawText(e.Graphics, i < TopLine.Count ? TopLine[i] : "", bf, new Rectangle(titleX, y + 3, Math.Max(30, Width - titleX - 38), 26),
                UiStyle.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, SubLine[i] ?? "", sf, new Rectangle(14, y + 28, Math.Max(30, Width - 42), 21),
                UiStyle.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, "›", bf, new Rectangle(Width - 30, y, 20, RowHeight), UiStyle.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        if (!string.IsNullOrEmpty(FooterText))
        {
            int fy = HeaderHeight + SubLine.Count * RowHeight;
            if (fy + 26 <= Height)
                TextRenderer.DrawText(e.Graphics, FooterText, bgf, new Rectangle(14, fy, Math.Max(20, Width - 28), Height - fy), UiStyle.Muted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
        bf.Dispose(); sf.Dispose(); bgf.Dispose();
        base.OnPaint(e);
    }
}

internal sealed class SearchDropWindow : Form
{
    private readonly SearchDropPanel inner;
    public event Action<int> RowClicked;

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_TOOLWINDOW = 0x00000080;
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    public SearchDropWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = Color.White;
        inner = new SearchDropPanel();
        inner.Dock = DockStyle.Fill;
        Controls.Add(inner);
        inner.RowClicked += delegate(int idx) { if (RowClicked != null) RowClicked(idx); };
    }

    public List<string> TopLine { get { return inner.TopLine; } }
    public List<string> SubLine { get { return inner.SubLine; } }
    public List<string> Badge { get { return inner.Badge; } }
    public string HeaderText { get { return inner.HeaderText; } set { inner.HeaderText = value; } }
    public string FooterText { get { return inner.FooterText; } set { inner.FooterText = value; } }
    public int SelectedIdx { get { return inner.SelectedIdx; } set { inner.SelectedIdx = value; } }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Width > 8 && Height > 8)
        {
            using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, Width, Height), 10))
            {
                Region oldR = Region;
                Region = new Region(gp);
                if (oldR != null) oldR.Dispose();
            }
        }
        inner.Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (Pen p = new Pen(Color.FromArgb(205, 208, 218), 1f))
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(0, 0, Width - 1, Height - 1), 10))
            e.Graphics.DrawPath(p, gp);
        base.OnPaint(e);
    }
}
internal partial class SettingsForm
{
    private CategoryNavRail navRail;
    private SearchBoxHostPanel searchBoxPanel;
    private TextBox searchBox;
    private SearchDropWindow searchDropPanel;
    private readonly List<SearchHit> currentHits = new List<SearchHit>();
    private int selectedSearchIdx = 0;
    private Timer searchHighlightTimer = null;
    private bool studioQuickRefreshing = false;

    private sealed class SearchHit
    {
        public CardModel Cm;
        public int Score;
        public List<string> Keywords = new List<string>();
        public string PrimaryKeyword = "";
        public string MatchSummary = "";
        public int PageIndex = 0;
    }

    private static readonly string[] CatShortNames = { "手感与互动", "外观与光标", "动作库", "玩具与拖拽", "电子宠物", "自定义工坊" };

    // Spoken / colloquial synonyms: each row maps user phrases to canonical feature words.
    private static readonly string[,] SynonymRows = {
        { "躲|藏|藏起|避开|别挡|挡字|挡我|打字|键盘|敲字|写代码|看不见|走开", "打字躲避 躲开 打字 键盘" },
        { "猫爪|爪子|肉垫|爪爪|爪印", "猫爪 光标 猫爪光标 粉色肉垫" },
        { "指针|箭头|鼠标样式|鼠标图标|鼠标皮肤", "光标 鼠标指针 自定义光标" },
        { "老吴|老五", "老吴 传送门 配音" },
        { "配音|叫声|喵叫|猫叫|喵一声|喵", "配音 叫声 音效 声音 喵叫" },
        { "声音|音效|静音|音量|喇叭|打呼噜|呼噜", "声音 音效 呼噜 音量" },
        { "换肤|换颜色|换毛色|变色|白猫|黑猫|橘猫|传送门", "换肤 传送门 白猫 黑猫 橘猫" },
        { "皮肤包|外观包|模型包|换装|衣服|皮肤套装", "外观包 皮肤 模型" },
        { "速度|快一点|慢一点|跑太快|太慢|跟不上|灵敏|迟钝|反应慢|惯性|漂移", "速度 灵敏度 最大速度 手感" },
        { "跟手|跟随|粘着|贴鼠标", "跟手 灵敏度" },
        { "大小|变大|变小|大一点|小一点|尺寸", "大小 尺寸" },
        { "毛线|球|玩具球|玩球|拍球", "毛线球 放球" },
        { "拖拽|拎起|抓起来|抓住|提起来|甩动|晃猫|晃动|丢出去", "抓起 拖拽 松手 摇晃" },
        { "拍爪|击掌|摸头|摸摸|抚摸|拍一下|爪击", "拍爪 点击 摸头" },
        { "伸懒腰|懒腰|打滚|翻滚|翻肚|摸肚|尾巴|摇尾|干饭|吃饭|吃鱼", "萌宠动作 随机池 打滚 摸肚" },
        { "喂食|喂饭|喂猫|粮|饥饿|饿", "喂食 饥饿 电子宠物" },
        { "睡觉|作息|生物钟|熬夜|几点睡|困了|作息表", "作息 生物钟 睡觉" },
        { "心情|经验|等级|养成|状态|饱食|精力", "养成 状态 心情 电子宠物" },
        { "自定义动作|导入动作|自己的动作|gif|GIF|动图|序列帧", "自定义动作 导入 动作工坊" },
        { "快捷键|热键|组合键|按键触发", "快捷键 动作工坊" },
        { "导入光标|自定义光标|换鼠标光标|cur|CUR", "自定义光标 导入光标 光标工坊" },
        { "搜索|查功能|找功能", "搜索 查找" }
    };

    private void InitV2Features()
    {
        navRail = new CategoryNavRail();
        navRail.ItemClicked += delegate(int idx) { OnRailItemClicked(idx); };
        Controls.Add(navRail);

        searchBox = new TextBox();
        searchBoxPanel = new SearchBoxHostPanel(searchBox);
        searchBoxPanel.EscapePressed += delegate
        {
            if (!HandleSearchEscape()) Close();
        };
        searchBoxPanel.EnterPressed += delegate
        {
            if (searchDropPanel.Visible && selectedSearchIdx >= 0 && selectedSearchIdx < currentHits.Count)
                ApplySearchJump(currentHits[selectedSearchIdx]);
        };
        searchBoxPanel.ArrowPressed += delegate(object s, KeyEventArgs e)
        {
            if (!searchDropPanel.Visible || currentHits.Count == 0) return;
            int dir = e.KeyCode == Keys.Down ? 1 : -1;
            selectedSearchIdx = ((selectedSearchIdx + dir) % currentHits.Count + currentHits.Count) % currentHits.Count;
            searchDropPanel.SelectedIdx = selectedSearchIdx;
            searchDropPanel.Invalidate();
        };
        searchBox.TextChanged += delegate
        {
            searchBoxPanel.Invalidate();
            RunSearch(searchBox.Text);
        };
        headerPanel.Controls.Add(searchBoxPanel);
        headerPanel.BringToFront();

        searchDropPanel = new SearchDropWindow();
        searchDropPanel.Owner = this;
        searchDropPanel.Visible = false;
        searchDropPanel.RowClicked += delegate(int idx)
        {
            if (idx >= 0 && idx < currentHits.Count) ApplySearchJump(currentHits[idx]);
        };

        if (ballMenuBtn != null) tip.SetToolTip(ballMenuBtn, "切换纯预览大舞台 / 返回分类设置 · Ctrl+F 搜索功能");

        searchHighlightTimer = new Timer();
        searchHighlightTimer.Interval = 120;
        searchHighlightTimer.Tick += delegate
        {
            ApplyHighlightDecay(0.12);
        };
    }

    internal void FocusSearchBox()
    {
        if (searchBox == null) return;
        searchBox.Focus();
        searchBox.SelectAll();
        if (!string.IsNullOrWhiteSpace(searchBox.Text)) RunSearch(searchBox.Text);
    }

    internal bool HandleSearchEscape()
    {
        bool inSearch = (searchBox != null && searchBox.Focused) || (searchDropPanel != null && searchDropPanel.Visible);
        if (!inSearch) return false;
        if (searchDropPanel != null) searchDropPanel.Visible = false;
        ClearCardHighlights();
        if (searchBox != null)
        {
            if (searchBox.Focused) { searchBox.Text = ""; this.Focus(); }
            else searchBox.Text = "";
        }
        return true;
    }

    private void ClearCardHighlights()
    {
        foreach (CardModel cm in allBuiltCards)
        {
            if (cm.Card.HighlightAlpha > 0) { cm.Card.HighlightAlpha = 0; cm.Card.Invalidate(); }
        }
        if (searchHighlightTimer != null) searchHighlightTimer.Stop();
    }

    private void ApplyHighlightDecay(double dtSec)
    {
        bool anyAlive = false;
        foreach (CardModel cm in allBuiltCards)
        {
            if (cm.Card.HighlightAlpha > 0.01f)
            {
                cm.Card.HighlightAlpha = Math.Max(0f, (float)(cm.Card.HighlightAlpha - dtSec / 1.8));
                cm.Card.Invalidate();
                if (cm.Card.HighlightAlpha > 0.01f) anyAlive = true;
            }
            else if (cm.Card.HighlightAlpha != 0) { cm.Card.HighlightAlpha = 0; cm.Card.Invalidate(); }
        }
        if (!anyAlive && searchHighlightTimer != null) searchHighlightTimer.Stop();
    }

    private static List<string> ExpandToken(string token)
    {
        List<string> list = new List<string>();
        string t = (token ?? "").Trim().ToLowerInvariant();
        if (t.Length == 0) return list;
        list.Add(t);
        for (int i = 0; i < SynonymRows.GetLength(0); i++)
        {
            string[] aliases = SynonymRows[i, 0].Split('|');
            foreach (string a in aliases)
            {
                if (a.Length == 0) continue;
                string al = a.ToLowerInvariant();
                if (t == al || (t.Length >= 1 && (al.Contains(t) || t.Contains(al)) && t.Length <= 6 && al.Length <= 6))
                {
                    foreach (string w in SynonymRows[i, 1].Split(' '))
                    {
                        string wl = w.Trim().ToLowerInvariant();
                        if (wl.Length > 0 && !list.Contains(wl)) list.Add(wl);
                    }
                    break;
                }
            }
        }
        return list;
    }

    private static string GetCardBaseTags(string title)
    {
        switch (title ?? "")
        {
            case "跟手手感": return "速度 最大速度 灵敏度 跟手 平滑 慢 快 奔跑 疾风 预设";
            case "打字躲避": return "打字躲避 躲 藏起来 键盘 打字 离开 远离 计时 藏哪";
            case "原版触发": return "拍爪 点击 左键 右键 中键 滚轮 音量 声音 喵叫 鼠标 原版触发";
            case "摇晃与左键": return "摇晃 甩动 摔倒 左键 拍爪 双击 点击 温柔 用力";
            case "皮肤与大小": return "皮肤 毛色 白猫 黑猫 橘猫 大小 尺寸 换肤 换颜色";
            case "系统光标": return "光标 猫爪 猫爪光标 圆点 小圆点 鼠标指针 颜色 大小 自定义光标 导入光标 光标工坊";
            case "传送门换肤彩蛋": return "传送门 换肤 老吴 配音 叫声 彩蛋 光门 声音 开关";
            case "桌面显示": return "显示 隐藏 小猫 桌面 开机自启 自动启动 托盘";
            case "动作节奏与待机": return "速度 节奏 动作快慢 待机 坐下 躺下 卖萌间隔 时间";
            case "点击与随机小动作": return "拍爪 随机 小动作 声音 喵叫 呼噜 滚轮 点击";
            case "经典萌宠动作": return "伸懒腰 喵叫 打滚 摸肚 摇尾巴 干饭 拍爪 呼噜 抓挠 卖萌 跳跃";
            case "萌宠动作库": return "洗脸 揣手 面包 远跳 甩尾 转头 打哈欠 兔子蹬 翻滚 挠痒 动作";
            case "随机池与触发参数": return "随机 概率 间隔 远跳 距离 揣手 干饭 随机池";
            case "官网原版动作": return "官网 原版 十一个动作 图鉴 摸头 甩尾 跳跃 拍爪 走路 坐下 睡觉";
            case "快捷键与拍球节奏": return "毛线球 放球 快捷键 组合键 Ctrl Shift 拍球 节奏 球速";
            case "一句话速览": return "毛线球 放球 玩法 速览";
            case "抓起与松手": return "抓头 拎起 拖拽 松手 放下 手掌 跟随 停留";
            case "马上体验": return "拖拽 体验 拎猫 松手";
            case "宠物功能": return "电子宠物 开启 喂食 摸头 功能 开关";
            case "作息与风格": return "生物钟 作息 睡觉 起床 时间点 苹果 像素 风格";
            case "模拟时钟试玩": return "时间 模拟 白天 黑夜 吃饭 时钟 试玩";
            case "养成与状态": return "饥饿 心情 精力 经验 状态 养成 喂猫";
            default: return "";
        }
    }

    private int PageIndexOfCard(CardModel cm)
    {
        if (cm.StudioSubIndex >= 0) return 5;
        int pi;
        if (int.TryParse(cm.PageTag, out pi) && pi >= 0 && pi < pages.Length) return pi;
        return 0;
    }

    private void RunSearch(string query)
    {
        currentHits.Clear();
        selectedSearchIdx = 0;
        if (searchDropPanel == null) return;
        string q = (query ?? "").Trim();
        if (q.Length == 0)
        {
            searchDropPanel.Visible = false;
            searchDropPanel.Invalidate();
            ClearCardHighlights();
            return;
        }

        string[] tokens = q.Split(new char[] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries);
        Dictionary<string, string[]> expandedCache = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (string tok in tokens)
            if (!expandedCache.ContainsKey(tok)) expandedCache[tok] = ExpandToken(tok).ToArray();

        foreach (CardModel cm in allBuiltCards)
        {
            int pageIdx = PageIndexOfCard(cm);
            string title = (cm.Card.Title ?? "").ToLowerInvariant();
            string titleOrig = cm.Card.Title ?? "";
            string tags = GetCardBaseTags(titleOrig);
            StringBuilder extraSb = new StringBuilder();
            foreach (string ex in cm.ExtraSearchTags) extraSb.Append(' ').Append(ex.ToLowerInvariant());
            string extra = extraSb.ToString();
            string dyn = GetStudioDynamicSearchText(cm).ToLowerInvariant();

            int totalScore = 0;
            List<string> kws = new List<string>();
            List<string> reasons = new List<string>();
            bool allTokensHit = true;

            foreach (string rawTok in tokens)
            {
                string tl = rawTok.ToLowerInvariant();
                string[] group = expandedCache[rawTok];
                int bestTokScore = 0;
                string bestMatched = tl;
                foreach (string k in group)
                {
                    int sc = 0;
                    if (title == k) sc = 120;
                    else if (title.Contains(k)) sc = k == tl ? 75 : 42;
                    else if (dyn.Length > 0 && dyn.Contains(k)) sc = k == tl ? 26 : 18;
                    else if (extra.Contains(k)) sc = k == tl ? 38 : 24;
                    else if (tags.Contains(k)) sc = k == tl ? 48 : 30;
                    if (sc > bestTokScore) { bestTokScore = sc; bestMatched = k; }
                }
                if (bestTokScore == 0) { allTokensHit = false; break; }
                totalScore += bestTokScore;
                if (!kws.Contains(bestMatched)) kws.Add(bestMatched);
                if (!kws.Contains(tl)) kws.Add(tl);
                reasons.Add(bestMatched);
            }

            if (!allTokensHit) continue;
            // Bonus if whole query phrase appears directly in title or dynamic text
            string ql = q.ToLowerInvariant();
            if (title.Contains(ql)) totalScore += 30;
            

            SearchHit hit = new SearchHit();
            hit.Cm = cm;
            hit.Score = totalScore;
            hit.Keywords = kws;
            hit.PrimaryKeyword = kws.Count > 0 ? kws[0] : q;
            hit.PageIndex = pageIdx;
            hit.MatchSummary = string.Join(" / ", reasons.ToArray());
            if (!string.IsNullOrEmpty(dyn) && dyn.Contains(ql))
                hit.MatchSummary = "包含「" + ShortenPlain(q, 12) + "」";
            currentHits.Add(hit);
        }

        currentHits.Sort(delegate(SearchHit a, SearchHit b)
        {
            int c = b.Score.CompareTo(a.Score);
            if (c != 0) return c;
            bool aSt = a.Cm.StudioSubIndex >= 0, bSt = b.Cm.StudioSubIndex >= 0;
            if (aSt != bSt) return aSt ? 1 : -1;
            return a.PageIndex.CompareTo(b.PageIndex);
        });

        ShowSearchDrop();
    }

    private static string ShortenPlain(string s, int maxLen)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Length <= maxLen ? s : s.Substring(0, maxLen) + "…";
    }

    private void ShowSearchDrop()
    {
        searchDropPanel.TopLine.Clear();
        searchDropPanel.SubLine.Clear();
        searchDropPanel.Badge.Clear();
        searchDropPanel.FooterText = "";

        string q = searchBox != null ? searchBox.Text.Trim() : "";
        if (currentHits.Count == 0)
        {
            searchDropPanel.HeaderText = "未找到与「" + ShortenPlain(q, 16) + "」相关的设置";
            searchDropPanel.FooterText = "试试口语词：躲、猫爪、老吴、速度、叫声、拎起来";
        }
        else
        {
            searchDropPanel.HeaderText = "找到 " + currentHits.Count.ToString() + " 个相关设置 · ↑↓ 选择 · Enter 跳转 · Esc 收起";
            int maxShow = Math.Min(7, currentHits.Count);
            for (int i = 0; i < maxShow; i++)
            {
                SearchHit h = currentHits[i];
                int pi = h.PageIndex;
                string catName = (pi >= 0 && pi < CatShortNames.Length) ? CatShortNames[pi] : "设置";
                if (h.Cm.StudioSubIndex >= 0) catName = "工坊·" + SubNameOfStudio(h.Cm.StudioSubIndex);
                searchDropPanel.Badge.Add(catName);
                searchDropPanel.TopLine.Add(h.Cm.Card.Title);
                searchDropPanel.SubLine.Add(h.MatchSummary);
            }
            if (currentHits.Count > maxShow)
                searchDropPanel.FooterText = "还有 " + (currentHits.Count - maxShow).ToString() + " 条结果，输入更具体的词可缩小范围";
        }
        searchDropPanel.SelectedIdx = selectedSearchIdx;
        PositionSearchDrop();
        if (!searchDropPanel.Visible) searchDropPanel.Show(this);
        PositionSearchDrop();
        searchDropPanel.Invalidate(true);
    }

    private static string SubNameOfStudio(int sub)
    {
        switch (sub) { case 0: return "光标"; case 1: return "配音"; case 2: return "动作"; default: return "模型"; }
    }

    private void PositionSearchDrop()
    {
        if (searchDropPanel == null || searchBoxPanel == null) return;
        int rowH = 52, headH = 34;
        int bodyRows = currentHits.Count == 0 ? 0 : Math.Min(7, currentHits.Count);
        int footH = string.IsNullOrEmpty(searchDropPanel.FooterText) ? 8 : 30;
        int h = Math.Min(ClientSize.Height - 90, headH + bodyRows * rowH + footH + 4);
        h = Math.Max(h, 64);
        if (IsDisposed || !IsHandleCreated) return;
        Point screenPt = searchBoxPanel.Parent != null ? searchBoxPanel.Parent.PointToScreen(searchBoxPanel.Location) : searchBoxPanel.PointToScreen(Point.Empty);
        Rectangle wa = Screen.FromHandle(Handle).WorkingArea;
        int w = Math.Max(S(380), Math.Min(S(560), searchBoxPanel.Width + S(120)));
        int left = screenPt.X;
        if (left + w > wa.Right - 12) left = Math.Max(wa.Left + 12, wa.Right - 12 - w);
        int top = screenPt.Y + searchBoxPanel.Height + 4;
        int maxAvailH = Math.Max(64, wa.Bottom - top - 12);
        if (h > maxAvailH) { h = maxAvailH; top = Math.Min(top, wa.Bottom - 12 - h); }
        if (top < wa.Top + 8) top = wa.Top + 8;
        searchDropPanel.SetBounds(left, top, w, h);
    }

    private void ApplySearchJump(SearchHit hit)
    {
        if (hit == null || hit.Cm == null) return;
        if (hit.Cm.StudioSubIndex >= 0) SetStudioSubIndex(hit.Cm.StudioSubIndex);
        int pi = PageIndexOfCard(hit.Cm);
        SetPageIndex(pi);
        PerformFullRelayout();

        // Locate the matching row inside the card using freshly laid-out row texts
        int rowIdx = 0;
        EnsureCardRowTexts(hit.Cm);
        List<string> rt = hit.Cm.LastRowTexts;
        bool foundRow = false;
        List<string> orderedKws = new List<string>();
        if (!string.IsNullOrEmpty(hit.PrimaryKeyword)) orderedKws.Add(hit.PrimaryKeyword);
        foreach (string k0 in hit.Keywords) if (k0 != hit.PrimaryKeyword) orderedKws.Add(k0);
        foreach (string kw in orderedKws)
        {
            if (string.IsNullOrEmpty(kw)) continue;
            for (int i = 0; i < rt.Count; i++)
            {
                if (rt[i] != null && rt[i].ToLowerInvariant().Contains(kw.ToLowerInvariant()))
                { rowIdx = i; foundRow = true; break; }
            }
            if (foundRow) break;
        }

        ClearCardHighlights();
        Rectangle rowRect = (rowIdx >= 0 && rowIdx < hit.Cm.LastRowRects.Count) ? hit.Cm.LastRowRects[rowIdx] : Rectangle.Empty;
        hit.Cm.Card.HighlightRowRect = rowRect;
        hit.Cm.Card.HighlightAlpha = 1f;

        Panel pg = pages[pi];
        int cardTopLogical = hit.Cm.Card.Top - pg.AutoScrollPosition.Y;
        int rowYInCard = rowRect.IsEmpty ? 0 : rowRect.Y;
        int targetRowY = cardTopLogical + rowYInCard;
        int viewH = Math.Max(140, pg.ClientSize.Height);
        int scrollY = Math.Max(0, targetRowY - (int)(viewH * 0.22));
        int maxScr = Math.Max(0, pg.AutoScrollMinSize.Height - viewH + S(24));
        if (scrollY > maxScr) scrollY = maxScr;
        try
        {
            pg.AutoScrollPosition = new Point(0, scrollY);
            pg.PerformLayout();
        }
        catch { }

        hit.Cm.Card.Invalidate();
        if (searchDropPanel != null) searchDropPanel.Visible = false;
        this.Focus();
        if (searchHighlightTimer != null) searchHighlightTimer.Start();
    }

    // ---------------- Self-test hooks for navigation & search ----------------
    internal List<string> TestSearchText(string kw)
    {
        RunSearch(kw);
        List<string> outp = new List<string>();
        foreach (SearchHit h in currentHits)
            outp.Add(h.Cm.PageTag + "/" + h.Cm.StudioSubIndex.ToString(CultureInfo.InvariantCulture) + "/" + h.Cm.Card.Title + "/" + h.Score.ToString(CultureInfo.InvariantCulture) + "/" + h.MatchSummary);
        return outp;
    }

    internal bool TestJumpToSearchResult(int idx)
    {
        if (idx < 0 || idx >= currentHits.Count) return false;
        ApplySearchJump(currentHits[idx]);
        return true;
    }

    internal string TestCurrentStateSummary()
    {
        return categoryIndex.ToString(CultureInfo.InvariantCulture) + "|" + studioSubIndex.ToString(CultureInfo.InvariantCulture) + "|" +
            (navRail != null && navRail.Visible).ToString() + "|" + (searchBoxPanel != null && searchBoxPanel.Visible).ToString();
    }

    internal string TestHighlightInfo()
    {
        int cnt = 0; float maxA = 0;
        foreach (CardModel cm in allBuiltCards)
            if (cm.Card.HighlightAlpha > 0) { cnt++; if (cm.Card.HighlightAlpha > maxA) maxA = cm.Card.HighlightAlpha; }
        return cnt.ToString(CultureInfo.InvariantCulture) + "|" + maxA.ToString("0.00", CultureInfo.InvariantCulture) + "|" + (searchDropPanel != null && searchDropPanel.Visible).ToString();
    }

    internal void TestRunHighlightDecayStep() { ApplyHighlightDecay(2.0); }
    internal bool TestSearchBoxFocused() { return searchBox != null && searchBox.Focused; }
    internal void TestSetBounds(int x, int y, int w, int h) { WindowState = FormWindowState.Normal; SetBounds(x, y, w, h); PerformFullRelayout(); }
    internal void TestForceLayout() { PerformFullRelayout(); Refresh(); }

    internal string TestScrollVisibilityInfo()
    {
        int visCount = 0, onScreenOk = 0;
        foreach (CardModel cm in allBuiltCards)
        {
            if (cm.Card.HighlightAlpha <= 0 || !IsChainVisible(cm.Card)) continue;
            visCount++;
            try
            {
                Point pTop = cm.Card.PointToScreen(new Point(0, 0));
                Rectangle wa = Screen.FromControl(cm.Card).WorkingArea;
                if (pTop.Y >= wa.Top - S(60) && pTop.Y < wa.Bottom - S(30)) onScreenOk++;
            }
            catch { }
        }
        return visCount.ToString(CultureInfo.InvariantCulture) + "|" + onScreenOk.ToString(CultureInfo.InvariantCulture);
    }

    internal void TestOpenSearchForShot(string kw)
    {
        if (searchBox == null) return;
        searchBox.Text = kw ?? "";
        RunSearch(kw);
    }

    internal string TestDropInfo()
    {
        if (searchDropPanel == null) return "null";
        Rectangle b = searchDropPanel.Bounds;
        return "vis=" + searchDropPanel.Visible + " handle=" + searchDropPanel.IsHandleCreated + " rect=" + b.X + "," + b.Y + "," + b.Width + "," + b.Height + " boxScreen=" + (searchBoxPanel.Parent != null ? searchBoxPanel.Parent.PointToScreen(searchBoxPanel.Location) : Point.Empty);
    }
    internal void TestCloseSearchDropForShot()
    {
        if (searchDropPanel != null) searchDropPanel.Visible = false;
        if (searchBox != null) searchBox.Text = "";
    }
}
