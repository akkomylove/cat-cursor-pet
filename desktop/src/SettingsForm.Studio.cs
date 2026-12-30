using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

// Lightweight wrapped-text note drawn directly (no child Labels -> never trips label width audits).
internal class NotePanel : Panel
{
    private string txt = "";
    private Color textColor = UiStyle.Muted;
    private bool showBorder = false;
    public new string Text { get { return txt; } set { txt = value ?? ""; Invalidate(); } }
    public Color TextColor { get { return textColor; } set { textColor = value; Invalidate(); } }
    public bool ShowSoftBox { get { return showBorder; } set { showBorder = value; Invalidate(); } }

    public NotePanel(string initialText)
    {
        txt = initialText ?? "";
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(245, 246, 248);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent != null ? Parent.BackColor : Color.FromArgb(245, 246, 248);
        using (SolidBrush bg = new SolidBrush(parentBg)) e.Graphics.FillRectangle(bg, ClientRectangle);
        if (showBorder)
        {
            Rectangle r = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            using (GraphicsPath gp = UiStyle.RoundPath(r, 8))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(250, 250, 252))) e.Graphics.FillPath(sb, gp);
            using (GraphicsPath gp = UiStyle.RoundPath(r, 8))
            using (Pen p = new Pen(Color.FromArgb(232, 234, 239), 1f)) e.Graphics.DrawPath(p, gp);
            Rectangle tr = new Rectangle(10, 4, Math.Max(10, Width - 20), Math.Max(10, Height - 8));
            TextRenderer.DrawText(e.Graphics, txt, Font != null ? Font : UiStyle.FBody, tr, textColor, TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        else
        {
            TextRenderer.DrawText(e.Graphics, txt, Font != null ? Font : UiStyle.FBody, new Rectangle(0, 0, Math.Max(10, Width), Math.Max(10, Height)), textColor,
                TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        base.OnPaint(e);
    }
}

// Owner-drawn single/multi-line list with icon support, selection, badge, enable checkbox and wheel scrolling.
internal sealed class SimpleRowListPanel : Panel
{
    public readonly List<string[]> Rows = new List<string[]>();
    public readonly Dictionary<int, Image> Icons = new Dictionary<int, Image>();
    public readonly HashSet<int> ActiveBadges = new HashSet<int>();
    public string ActiveBadgeText = "使用中";
    public bool HasEnableCheckboxes = false;
    public readonly HashSet<int> EnabledRows = new HashSet<int>();
    public int SelectedIndex = -1;
    public int ScrollRowOffset = 0;
    public const int RowH = 44;
    public event Action<int> RowClicked;
    public event Action<int> RowDoubleClicked;
    public event Action<int> EnableToggled;

    public SimpleRowListPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
        Cursor = Cursors.Hand;
    }

    public void ClearIcons()
    {
        foreach (Image im in Icons.Values) if (im != null) im.Dispose();
        Icons.Clear();
    }

    private int VisibleRowsCount { get { return Math.Max(1, ClientSize.Height / RowH); } }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        int maxOff = Math.Max(0, Rows.Count - VisibleRowsCount);
        int next = ScrollRowOffset + (e.Delta < 0 ? 2 : -2);
        ScrollRowOffset = Math.Max(0, Math.Min(maxOff, next));
        Invalidate();
        base.OnMouseWheel(e);
    }

    private int HitRow(int y) { return ScrollRowOffset + y / RowH; }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        int r = HitRow(e.Y);
        if (r < 0 || r >= Rows.Count) { base.OnMouseClick(e); return; }
        if (HasEnableCheckboxes && e.X >= 10 && e.X <= 40)
        {
            if (EnableToggled != null) EnableToggled(r);
            return;
        }
        SelectedIndex = r;
        if (RowClicked != null) RowClicked(r);
        Invalidate();
        base.OnMouseClick(e);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        int r = HitRow(e.Y);
        if (r >= 0 && r < Rows.Count && RowDoubleClicked != null) RowDoubleClicked(r);
        base.OnMouseDoubleClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color bgCol = Parent != null ? Parent.BackColor : UiStyle.TonalBg;
        using (SolidBrush bb = new SolidBrush(Color.White)) e.Graphics.FillRectangle(bb, ClientRectangle);
        Rectangle outer = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using (GraphicsPath gp = UiStyle.RoundPath(outer, 10))
        using (Pen p = new Pen(UiStyle.Line, 1f)) e.Graphics.DrawPath(p, gp);

        Font fMain = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
        Font fSub = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular);
        Font fBadge = new Font("Microsoft YaHei UI", 7.5f, FontStyle.Bold);

        if (Rows.Count == 0)
        {
            TextRenderer.DrawText(e.Graphics, "暂无内容，点击下方按钮添加", fSub, new Rectangle(14, 0, Math.Max(20, Width - 28), Height),
                UiStyle.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        int visN = VisibleRowsCount + 1;
        for (int vi = 0; vi < visN; vi++)
        {
            int ri = ScrollRowOffset + vi;
            if (ri >= Rows.Count) break;
            int y = vi * RowH;
            if (y >= Height) break;
            Rectangle rr = new Rectangle(4, y, Width - 8, RowH - 2);
            if (ri == SelectedIndex)
            {
                using (GraphicsPath gp = UiStyle.RoundPath(rr, 8))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(251, 243, 220))) e.Graphics.FillPath(sb, gp);
            }
            if (vi > 0)
                using (Pen lp = new Pen(Color.FromArgb(242, 243, 246), 1f)) e.Graphics.DrawLine(lp, 12, y, Width - 12, y);

            string[] rdata = Rows[ri];
            string t0 = rdata.Length > 0 ? rdata[0] : "";
            string t1 = rdata.Length > 1 ? rdata[1] : "";
            string badge = rdata.Length > 2 ? rdata[2] : "";

            int leftX = 14;
            if (HasEnableCheckboxes)
            {
                Rectangle cb = new Rectangle(15, y + 14, 15, 15);
                using (SolidBrush cbB = new SolidBrush(EnabledRows.Contains(ri) ? UiStyle.DarkBtn : Color.White)) e.Graphics.FillRectangle(cbB, cb);
                using (Pen cbP = new Pen(UiStyle.Line, 1f)) e.Graphics.DrawRectangle(cbP, cb);
                if (EnabledRows.Contains(ri))
                    TextRenderer.DrawText(e.Graphics, "√", new Font("Microsoft YaHei UI", 8f, FontStyle.Bold), cb, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                leftX = 40;
            }

            Image ic;
            if (Icons.TryGetValue(ri, out ic) && ic != null)
            {
                e.Graphics.DrawImage(ic, new Rectangle(leftX, y + 5, 32, 32));
                leftX += 40;
            }

            int rightPad = 16;
            if (!string.IsNullOrEmpty(badge))
            {
                Size bsz = TextRenderer.MeasureText(badge, fBadge, new Size(0, 0), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                int bw = bsz.Width + 14, bh = 20;
                Rectangle br = new Rectangle(Math.Max(leftX, Width - bw - 14), y + (RowH - bh) / 2 - 1, bw, bh);
                bool isAct = ActiveBadges.Contains(ri);
                using (GraphicsPath gp = UiStyle.RoundPath(br, 7))
                using (SolidBrush sb = new SolidBrush(isAct ? UiStyle.AccentSoft : UiStyle.TonalBg)) e.Graphics.FillPath(sb, gp);
                TextRenderer.DrawText(e.Graphics, badge, fBadge, br, isAct ? UiStyle.AccentText : UiStyle.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                rightPad = Width - br.Left + 8;
            }

            int tw = Math.Max(20, Width - leftX - rightPad);
            TextRenderer.DrawText(e.Graphics, t0, fMain, new Rectangle(leftX, y + 2, tw, 22), UiStyle.Ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, t1, fSub, new Rectangle(leftX, y + 22, tw, 19), UiStyle.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        fMain.Dispose(); fSub.Dispose(); fBadge.Dispose();
        base.OnPaint(e);
    }
}

internal sealed class CursorPreviewCanvas : Panel
{
    public string PreviewCursorId = null;
    public Bitmap CachedPreview = null;
    private string cachedForId = null;

    public CursorPreviewCanvas()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        using (SolidBrush bg = new SolidBrush(Color.White)) e.Graphics.FillRectangle(bg, ClientRectangle);
        Rectangle outer = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using (GraphicsPath gp = UiStyle.RoundPath(outer, 10))
        using (SolidBrush sb = new SolidBrush(Color.FromArgb(248, 249, 251))) e.Graphics.FillPath(sb, gp);

        if (!string.IsNullOrEmpty(PreviewCursorId))
        {
            if (cachedForId != PreviewCursorId || CachedPreview == null)
            {
                if (CachedPreview != null) CachedPreview.Dispose();
                CachedPreview = CustomAssetStore.Instance.RenderCursorPreview(PreviewCursorId);
                cachedForId = PreviewCursorId;
            }
            CursorItem ci = CustomAssetStore.Instance.GetCursor(PreviewCursorId);
            if (CachedPreview != null && ci != null)
            {
                int scale = 3;
                int dw = CachedPreview.Width * scale, dh = CachedPreview.Height * scale;
                int cx = Width / 2, cy = Height / 2;
                int left = cx - dw / 2, top = cy - dh / 2;
                e.Graphics.DrawImage(CachedPreview, left, top, dw, dh);

                // Crosshair showing exact click hotspot
                float hx = left + ci.HotX * scale, hy = top + ci.HotY * scale;
                using (Pen hp = new Pen(Color.FromArgb(210, 60, 60), 1.4f))
                {
                    e.Graphics.DrawLine(hp, hx - 12, hy, hx + 12, hy);
                    e.Graphics.DrawLine(hp, hx, hy - 12, hx, hy + 12);
                }
                Font lf = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular);
                TextRenderer.DrawText(e.Graphics, "红十字 = 实际点击落点（可用下方滑块微调）", lf,
                    new Rectangle(12, Height - 26, Math.Max(20, Width - 24), 22), UiStyle.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                lf.Dispose();
            }
        }
        base.OnPaint(e);
    }
}

internal sealed class StudioInputDialog : Form
{
    public string InputText { get { return tb.Text; } }
    public string SelectedCoat = "white";
    private readonly TextBox tb;
    private ModernDropdown coatDd;

    public StudioInputDialog(string title, string label, string defaultValue, bool withCoat, string initialCoat)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        Width = 430; Height = withCoat ? 235 : 185;
        Font = UiStyle.FBody;

        Label lbl = new Label { Text = label, AutoSize = false, Bounds = new Rectangle(22, 20, 380, 26), ForeColor = UiStyle.Ink };
        Controls.Add(lbl);
        tb = new TextBox { Text = defaultValue ?? "", Bounds = new Rectangle(22, 52, 380, 28), Font = UiStyle.FBody };
        Controls.Add(tb);

        if (withCoat)
        {
            Label cl = new Label { Text = "基础毛色（未自定义动作用它兜底）", AutoSize = false, Bounds = new Rectangle(22, 92, 380, 24), ForeColor = UiStyle.Muted };
            Controls.Add(cl);
            coatDd = new ModernDropdown { Bounds = new Rectangle(22, 118, 200, 32) };
            coatDd.Items.Add("白猫");
            coatDd.Items.Add("黑猫");
            coatDd.Items.Add("橘猫");
            coatDd.SelectedIndex = initialCoat == "black" ? 1 : (initialCoat == "orange" ? 2 : 0);
            Controls.Add(coatDd);
        }

        Button ok = new Button { Text = "确定", Bounds = new Rectangle(withCoat ? 222 : 222, withCoat ? 164 : 112, 86, 34), DialogResult = DialogResult.OK, BackColor = UiStyle.DarkBtn, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        Button cancel = new Button { Text = "取消", Bounds = new Rectangle(316, withCoat ? 164 : 112, 86, 34), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat };
        ok.FlatAppearance.BorderSize = 0;
        cancel.FlatAppearance.BorderColor = UiStyle.Line;
        Controls.Add(ok); Controls.Add(cancel);
        AcceptButton = ok; CancelButton = cancel;
        Shown += delegate { tb.Focus(); tb.SelectAll(); };
        FormClosing += delegate
        {
            if (coatDd != null) SelectedCoat = coatDd.SelectedIndex == 1 ? "black" : (coatDd.SelectedIndex == 2 ? "orange" : "white");
        };
    }
}

internal partial class SettingsForm
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private int studioSubIndex = 0;
    private SegmentedControl studioSeg = null;
    private readonly Panel[] studioSubPanels = new Panel[4];
    private readonly List<CardModel>[] studioCardsBySub = new List<CardModel>[4];
    private readonly List<CardModel> studioAllCards = new List<CardModel>();

    // Cursor workshop state
    private SimpleRowListPanel curListPanel;
    private CursorPreviewCanvas curPrevCanvas;
    private string selectedCursorId = null;
    private ModernDropdown cbCustomCursorPick;
    private NiceSlider slHotX, slHotY;
    private Label lblHotXVal, lblHotYVal;
    private bool hotSliderInternalSync = false;

    // Sound workshop state
    private SimpleRowListPanel sndListPanel;
    private string selectedSoundSlotKey = "meow";
    private NiceSlider slSndVol;
    private Label lblSndVolVal;
    private bool sndSliderInternalSync = false;

    // Action workshop state
    private string selectedActionId = null;
    private string pendingGifPath = null, pendingPngSummary = null;
    private string[] pendingPngPaths = null;
    private string[][] pendingDirPngPaths = null;
    private SegmentedControl segActionSource, segActionMode, segActDirs;
    private TextBox tbActionTitle;
    private ModernDropdown cbTargetClipDropdown;
    private NiceSlider slFrameMs, slActScale;
    private Label lblFrameMsVal, lblScaleVal;
    private ToggleSwitch tgLoop, tgFlipLeft;
    private NotePanel actSourceNote;
    private SimpleRowListPanel actListPanel;
    private ModernDropdown cbActionMouseTrigger;
    private ToggleSwitch tgRandomPool;
    private NiceSlider slPoolWeight;
    private Label lblPoolWVal;
    private string hotkeyRecordingActionId = null;
    private RoundButton bBindHotkeyBtn = null;
    private bool actionMetaInternalSync = false;

    // Model workshop state
    private string selectedModelId = null;
    private string selectedModelClip = "stretch";
    private SimpleRowListPanel modelListPanel;
    private ModernDropdown cbModelClipPick;
    private ToggleSwitch tgModelClipLoop;
    private NotePanel modelClipStateNote;

    // Quick cards on page 1 & 2
    private ModernDropdown cbQuickModelPick, cbQuickCustomActPick, cbTargetClipForQuickCard = null;
    private readonly List<string> quickModelIdOrder = new List<string>();
    private readonly List<string> quickActionIdOrder = new List<string>();

    private static readonly string[] TargetClipsPool = {
        "idle", "walk", "run", "sit", "lieDown", "sleep", "wake", "meow", "stretch", "roll",
        "pawLeft", "pawRight", "pawBoth", "bellyRub", "tailWag", "eat", "purr360", "scratchFront", "scratchBack", "spinFall", "faceWash", "yawnStretch"
    };
    private static readonly string[] TargetClipNames = {
        "待机呼吸", "走路", "奔跑", "坐下", "趴下", "睡觉", "睡醒", "喵叫", "伸懒腰", "打滚",
        "左拍爪", "右拍爪", "双拍爪", "摸肚皮", "摇尾巴", "吃饭", "呼噜转圈", "前抓挠", "后抓挠", "转晕摔倒", "洗脸", "打哈欠"
    };

    private static string CoatCnName(string coat)
    {
        if (coat == "black") return "黑猫";
        if (coat == "orange") return "橘猫";
        return "白猫";
    }

    private static void HideC(params Control[] cs)
    {
        foreach (Control c in cs) if (c != null) { c.Visible = false; c.SetBounds(0, 0, 0, 0); }
    }

    private void cmAttachNote(ModernCard card, NotePanel note) { card.Controls.Add(note); }

    private void AddFlowBtnRow(CardModel cm, params RoundButton[] btns)
    {
        foreach (RoundButton b in btns) cm.Card.Controls.Add(b);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            int cx = x, cy = y, gapX = S(10), gapY = S(8);
            int rowH = S(34);
            foreach (RoundButton b in btns)
            {
                int bw = b.Width;
                try { int tw = TextRenderer.MeasureText(b.Text ?? "", b.Font, new Size(0, 0), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width; bw = Math.Max(bw, tw + S(28)); } catch { }
                bw = Math.Max(S(84), bw);
                if (cx > x && cx + bw > x + w) { cx = x; cy += rowH + gapY; }
                if (bw > w) bw = w;
                b.Visible = true;
                b.SetBounds(cx, cy, bw, rowH);
                cx += bw + gapX;
            }
            return (cy - y) + rowH;
        });
    }

    private void AddFullNoteRow(CardModel cm, NotePanel note, int logicalH, bool withBox)
    {
        note.ShowSoftBox = withBox;
        note.Font = SF(8.5f, FontStyle.Regular);
        cmAttachNote(cm.Card, note);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            note.Visible = true;
            note.SetBounds(x, y, w, S(logicalH));
            return S(logicalH);
        });
    }

    private int CalcSliderLabelValueHeight(Label lbl, Control sl, Label val)
    {
        int lh = S(28);
        lbl.Visible = true;
        val.Visible = true;
        sl.Visible = true;
        return lh;
    }

    // =====================================================================
    // Build Studio page (called from BuildPages)
    // =====================================================================
    private void BuildStudioPage(PageModel pm5)
    {
        for (int i = 0; i < 4; i++)
        {
            Panel sp = new Panel();
            sp.BackColor = GroundTheme.Ground;
            sp.Visible = (i == 0);
            studioSubPanels[i] = sp;
            studioCardsBySub[i] = new List<CardModel>();
            pm5.Panel.Controls.Add(sp);
        }

        studioSeg = new SegmentedControl(new string[] { "光标工坊", "配音工坊", "动作工坊", "模型工坊" });
        studioSeg.Font = SF(9f, FontStyle.Bold);
        studioSeg.SelectedIndex = 0;
        studioSeg.SelectedIndexChanged += delegate
        {
            if (!syncing) SetStudioSubIndex(studioSeg.SelectedIndex);
        };
        pm5.Panel.Controls.Add(studioSeg);

        BuildCursorStudioSub();
        BuildSoundStudioSub();
        BuildActionStudioSub();
        BuildModelStudioSub();

        foreach (CardModel cm in studioAllCards) { cm.PageTag = "5"; }

        RefreshAllStudioData();
    }

    private CardModel NewStudioCard(int sub, string title, string extraTags)
    {
        CardModel cm = NewCard(title, 6);
        cm.StudioSubIndex = sub;
        cm.PageTag = "5";
        cm.Card.Visible = (sub == studioSubIndex);
        if (!string.IsNullOrEmpty(extraTags)) cm.ExtraSearchTags.Add(extraTags);
        studioSubPanels[sub].Controls.Add(cm.Card);
        studioCardsBySub[sub].Add(cm);
        studioAllCards.Add(cm);
        return cm;
    }

    public void SetStudioSubIndex(int sub)
    {
        if (sub < 0 || sub > 3) sub = 0;
        studioSubIndex = sub;
        syncing = true;
        try { if (studioSeg != null && studioSeg.SelectedIndex != sub) studioSeg.SelectedIndex = sub; }
        finally { syncing = false; }

        for (int i = 0; i < studioSubPanels.Length; i++)
        {
            if (studioSubPanels[i] == null) continue;
            bool on = (i == sub);
            if (!on) { studioSubPanels[i].Visible = false; continue; }
            studioSubPanels[i].Visible = true;
            foreach (CardModel cm in studioCardsBySub[i]) if (cm != null && cm.Card != null) cm.Card.Visible = true;
        }
        if (built) PerformFullRelayout();
    }

    private void LayoutStudioSubPanels(int availPageW, ref int py)
    {
        if (studioSeg != null)
        {
            studioSeg.Visible = true;
            studioSeg.SetBounds(0, 0, Math.Min(availPageW, S(500)), S(34));
            py = S(34) + S(14);
        }

        for (int i = 0; i < 4; i++)
        {
            Panel sp = studioSubPanels[i];
            if (sp == null) continue;
            if (i != studioSubIndex)
            {
                sp.Visible = false;
                continue;
            }
            sp.Visible = true;
            sp.SuspendLayout();
            int subH;
            try
            {
                int localY = 0;
                List<CardModel> list = studioCardsBySub[i];
                for (int k = 0; k < list.Count; k++)
                {
                    CardModel cm = list[k];
                    cm.Card.Visible = true;
                    int used = LayoutCard(cm, 0, localY, availPageW, 0);
                    localY += used + S(16);
                }
                subH = list.Count > 0 ? localY - S(16) + S(4) : S(80);
            }
            finally
            {
                sp.ResumeLayout(false);
            }
            int spDispY1 = py + ((sp.Parent is ScrollableControl) ? ((ScrollableControl)sp.Parent).AutoScrollPosition.Y : 0);
            sp.SetBounds(0, spDispY1, availPageW, subH);
            py += subH;
        }
    }

    // =====================================================================
    // Sub 0: Cursor Workshop
    // =====================================================================
    private void BuildCursorStudioSub()
    {
        CardModel cm = NewStudioCard(0, "光标列表与导入", "自定义光标 导入光标 .cur 图片光标 PNG 鼠标指针 热点 按下态");

        curListPanel = new SimpleRowListPanel();
        curListPanel.ActiveBadges.Clear();
        curListPanel.RowClicked += delegate(int idx)
        {
            List<CursorItem> all = CustomAssetStore.Instance.GetCursors();
            if (idx >= 0 && idx < all.Count) selectedCursorId = all[idx].Id;
            SyncCursorHotspotSliders();
            curListPanel.Invalidate();
        };
        curListPanel.RowDoubleClicked += delegate(int idx)
        {
            List<CursorItem> all = CustomAssetStore.Instance.GetCursors();
            if (idx >= 0 && idx < all.Count) ApplyCursorItemToSystem(all[idx].Id);
        };
        curListPanel.Font = SF(9f, FontStyle.Regular);
        cm.Card.Controls.Add(curListPanel);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            curListPanel.Visible = true;
            int rows = Math.Max(1, CustomAssetStore.Instance.GetCursors().Count);
            int h = Math.Min(S(220), rows * SimpleRowListPanel.RowH + S(4));
            curListPanel.SetBounds(x, y, w, Math.Max(S(64), h));
            return curListPanel.Height;
        });

        RoundButton bImp = MakeBtn("导入光标…", true, UiStyle.DarkBtn, true, delegate { OpenCursorImportDialogForPanel(); }, "支持 .cur 光标文件，也支持 PNG / ICO / BMP / JPG 图片（自动转成光标并立即应用）");
        RoundButton bApply = MakeBtn("设为当前光标", false, UiStyle.TonalBg, false, delegate
        {
            string id = SelectedCursorIdOrFirst();
            if (id != null) ApplyCursorItemToSystem(id);
        }, "把当前选中的光标设为系统鼠标光标（双击列表项也可直接应用）");
        RoundButton bExp = MakeBtn("导出 .cur", false, UiStyle.TonalBg, false, delegate
        {
            string id = SelectedCursorIdOrFirst();
            if (id == null) return;
            using (SaveFileDialog sd = new SaveFileDialog())
            {
                sd.Filter = "鼠标光标 (*.cur)|*.cur";
                sd.FileName = "custom_cursor.cur";
                if (sd.ShowDialog(this) == DialogResult.OK)
                {
                    try { CustomAssetStore.Instance.ExportCursor(id, sd.FileName); }
                    catch (Exception ex) { ShowNonBlockingNotice("导出失败：" + ex.Message); }
                }
            }
        }, "把当前光标导出为标准 .cur 文件");
        RoundButton bDel = MakeBtn("删除", false, UiStyle.TonalBg, false, delegate
        {
            string id = SelectedCursorIdOrFirst();
            if (id == null) return;
            if (MessageBox.Show("确定删除选中的自定义光标吗？", "删除光标", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                CustomAssetStore.Instance.DeleteCursor(id);
                if (selectedCursorId == id) selectedCursorId = null;
                if (app.customCursorId == id)
                {
                    app.customCursorId = "";
                    app.SetDotStyle("paw");
                }
                RefreshAllStudioData();
                app.RefreshCustomAssetsPublic();
            }
        }, "从工坊中移除该光标");
        AddFlowBtnRow(cm, bImp, bApply, bExp, bDel);

        Label lblHx = MakeLabel(cm.Card, "热点X", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 60, 28, ContentAlignment.MiddleLeft);
        Label lblHy = MakeLabel(cm.Card, "热点Y", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 60, 28, ContentAlignment.MiddleLeft);
        slHotX = new NiceSlider(); slHotX.Minimum = 0; slHotX.Maximum = 95; slHotX.Value = 16;
        slHotY = new NiceSlider(); slHotY.Minimum = 0; slHotY.Maximum = 95; slHotY.Value = 16;
        lblHotXVal = MakeLabel(cm.Card, "0", SF(8.5f, FontStyle.Bold), UiStyle.AccentText, 0, 0, 44, 28, ContentAlignment.MiddleCenter);
        lblHotYVal = MakeLabel(cm.Card, "0", SF(8.5f, FontStyle.Bold), UiStyle.AccentText, 0, 0, 44, 28, ContentAlignment.MiddleCenter);
        cm.Card.Controls.Add(slHotX); cm.Card.Controls.Add(slHotY);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            lblHx.Visible = true; lblHy.Visible = true; slHotX.Visible = true; slHotY.Visible = true;
            lblHotXVal.Visible = true; lblHotYVal.Visible = true;
            if (w >= S(460))
            {
                int half = (w - S(16)) / 2;
                lblHx.SetBounds(x, y, S(58), S(28));
                lblHotXVal.SetBounds(x + half - S(44), y, S(44), S(28));
                slHotX.SetBounds(x + S(62), y + S(1), Math.Max(40, half - S(110)), S(28));
                lblHy.SetBounds(x + half + S(12), y, S(58), S(28));
                lblHotYVal.SetBounds(x + w - S(44), y, S(44), S(28));
                slHotY.SetBounds(x + half + S(74), y + S(1), Math.Max(40, half - S(122)), S(28));
                return S(28);
            }
            lblHx.SetBounds(x, y, S(56), S(26));
            lblHotXVal.SetBounds(x + S(56), y, S(40), S(26));
            slHotX.SetBounds(x + S(100), y, Math.Max(40, w - S(100)), S(26));
            lblHy.SetBounds(x, y + S(32), S(56), S(26));
            lblHotYVal.SetBounds(x + S(56), y + S(32), S(40), S(26));
            slHotY.SetBounds(x + S(100), y + S(32), Math.Max(40, w - S(100)), S(26));
            return S(58);
        });
        slHotX.ValueChanged += delegate { OnHotspotSliderChanged(); };
        slHotY.ValueChanged += delegate { OnHotspotSliderChanged(); };

        ToggleSwitch tgHotPress = new ToggleSwitch();
        Label lblHotPress = MakeLabel(cm.Card, "同步应用到按下态", SF(8.5f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 150, 28, ContentAlignment.MiddleLeft);
        tgHotPress.Checked = true;
        RoundButton bResetHot = MakeBtn("重置中心热点", false, UiStyle.TonalBg, false, delegate
        {
            string id = SelectedCursorIdOrFirst();
            if (id == null) return;
            CursorItem ci = CustomAssetStore.Instance.GetCursor(id);
            if (ci != null)
            {
                int hx = ci.Width / 2, hy = ci.Height / 2;
                CustomAssetStore.Instance.UpdateCursorHotspot(id, hx, hy, tgHotPress.Checked);
                RefreshAllStudioData();
                SyncCursorHotspotSliders();
                ApplyCursorItemToSystem(id);
            }
        }, "把热点重置到图像正中心");
        cm.Card.Controls.Add(tgHotPress);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            tgHotPress.Visible = true; lblHotPress.Visible = true; bResetHot.Visible = true;
            tgHotPress.SetBounds(x, y + S(4), S(36), S(22));
            lblHotPress.SetBounds(x + S(42), y, S(150), S(28));
            bResetHot.SetBounds(x + w - S(132), y, S(132), S(30));
            return S(32);
        });
        AddFullNoteRow(cm, new NotePanel("支持直接导入 .cur 光标文件，也可以把喜欢的图片（PNG/ICO 等）自动转成光标；导入后鼠标立即替换，可用上方滑块精确调整点击落点。"), 38, false);

        CardModel pv = NewStudioCard(0, "光标落点预览与切换", "光标预览 热点 落点 十字 猫爪 圆点 切换");
        curPrevCanvas = new CursorPreviewCanvas();
        pv.Card.Controls.Add(curPrevCanvas);
        pv.Rows.Add(delegate(int x, int y, int w)
        {
            curPrevCanvas.Visible = true;
            curPrevCanvas.SetBounds(x, y, w, S(104));
            return S(104);
        });
        RoundButton bBackPaw = MakeBtn("用猫爪光标", false, UiStyle.TonalBg, false, delegate { app.SetDotStyle("paw"); AfterAnyChange(); RefreshControlsLight(); }, "切回随小猫肤色变色的极简猫爪光标");
        RoundButton bBackDot = MakeBtn("用小圆点光标", false, UiStyle.TonalBg, false, delegate { app.SetDotStyle("dot"); AfterAnyChange(); RefreshControlsLight(); }, "切回经典小圆点光标");
        AddFlowBtnRow(pv, bBackPaw, bBackDot);
    }

    private string SelectedCursorIdOrFirst()
    {
        List<CursorItem> all = CustomAssetStore.Instance.GetCursors();
        if (all.Count == 0) return null;
        if (!string.IsNullOrEmpty(selectedCursorId))
            foreach (CursorItem c in all) if (c.Id == selectedCursorId) return selectedCursorId;
        selectedCursorId = all[all.Count - 1].Id;
        return selectedCursorId;
    }

    private void OnHotspotSliderChanged()
    {
        lblHotXVal.Text = slHotX.Value.ToString(CultureInfo.InvariantCulture);
        lblHotYVal.Text = slHotY.Value.ToString(CultureInfo.InvariantCulture);
        curPrevCanvas.Invalidate();
        if (hotSliderInternalSync) return;
        string id = SelectedCursorIdOrFirst();
        if (id == null) return;
        CustomAssetStore.Instance.UpdateCursorHotspot(id, slHotX.Value, slHotY.Value, true);
        ApplyCursorItemToSystemIfActive(id);
        RefreshCursorPreviewCanvas();
    }

    private void SyncCursorHotspotSliders()
    {
        string id = SelectedCursorIdOrFirst();
        hotSliderInternalSync = true;
        try
        {
            CursorItem ci = id != null ? CustomAssetStore.Instance.GetCursor(id) : null;
            int hx = ci != null ? ci.HotX : 16, hy = ci != null ? ci.HotY : 16;
            slHotX.Maximum = Math.Max(32, ci != null ? ci.Width - 1 : 64);
            slHotY.Maximum = Math.Max(32, ci != null ? ci.Height - 1 : 64);
            slHotX.Value = Math.Min(slHotX.Maximum, hx);
            slHotY.Value = Math.Min(slHotY.Maximum, hy);
            lblHotXVal.Text = slHotX.Value.ToString(CultureInfo.InvariantCulture);
            lblHotYVal.Text = slHotY.Value.ToString(CultureInfo.InvariantCulture);
        }
        finally { hotSliderInternalSync = false; }
        RefreshCursorPreviewCanvas();
    }

    private void RefreshCursorPreviewCanvas()
    {
        if (curPrevCanvas == null || curPrevCanvas.IsDisposed) return;
        curPrevCanvas.PreviewCursorId = SelectedCursorIdOrFirst();
        curPrevCanvas.Invalidate();
    }

    private void ApplyCursorItemToSystem(string id)
    {
        if (app.SelectCustomCursorPublic(id))
        {
            AfterAnyChange();
            RefreshAllStudioData();
            RefreshControlsLight();
        }
    }

    private void ApplyCursorItemToSystemIfActive(string id)
    {
        if (app.dotStyle == "custom" && app.customCursorId == id)
        {
            app.ApplyDotStyleToCursor();
            if (app.CatVisiblePublic) app.ApplyDotStyleToCursor();
        }
    }

    internal void OpenCursorImportDialogForPanel()
    {
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Title = "选择 .cur 光标文件或图片（导入后立即应用到鼠标）";
            ofd.Filter = "光标与图片 (*.cur;*.png;*.ico;*.bmp;*.jpg;*.jpeg)|*.cur;*.png;*.ico;*.bmp;*.jpg;*.jpeg|光标文件 (*.cur)|*.cur|图片 (*.png;*.ico;*.bmp;*.jpg)|*.png;*.ico;*.bmp;*.jpg";
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            string fp = ofd.FileName;
            string name = Path.GetFileNameWithoutExtension(fp);
            try
            {
                CursorItem ci = CustomAssetStore.Instance.ImportCursor(fp, name, null, 32, null, null);
                selectedCursorId = ci.Id;
                ApplyCursorItemToSystem(ci.Id);
                selectedCursorId = ci.Id;
                RefreshAllStudioData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "导入失败：" + ex.Message, "导入光标", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void ShowNonBlockingNotice(string msg)
    {
        if (runSelfTestGuard) return;
        MessageBox.Show(this, msg, "自定义工坊", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
    private bool runSelfTestGuard { get { return app != null && app.IsSelfTestRunning; } }

    // =====================================================================
    // Sub 1: Sound Workshop (14 slots)
    // =====================================================================
    private void BuildSoundStudioSub()
    {
        CardModel cm = NewStudioCard(1, "配音槽位（14 个）", "配音 音效 声音 叫声 WAV MP3 老吴 喵叫 呼噜 静音 自定义配音");
        NotePanel storageNote = new NotePanel("不导入时使用原版声音。支持 WAV / MP3（建议 5 秒内）。");
        storageNote.Name = "studioStorageNote";
        storageNote.Tag = "dynamic_storage_text";
        cmAttachNote(cm.Card, storageNote);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            storageNote.Visible = true; storageNote.SetBounds(x, y, w, S(26));
            return S(26);
        });

        sndListPanel = new SimpleRowListPanel();
        sndListPanel.RowClicked += delegate(int idx)
        {
            List<SoundSlotInfo> all = CustomAssetStore.Instance.GetAllSoundSlots();
            if (idx >= 0 && idx < all.Count) selectedSoundSlotKey = all[idx].SlotKey;
            SyncSoundVolSlider();
            sndListPanel.Invalidate();
        };
        cm.Card.Controls.Add(sndListPanel);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            sndListPanel.Visible = true;
            sndListPanel.SetBounds(x, y, w, Math.Min(4 * SimpleRowListPanel.RowH + S(4), CustomAssetStore.SlotDefs.Length * SimpleRowListPanel.RowH + S(4)));
            return sndListPanel.Height;
        });

        RoundButton bImpSnd = MakeBtn("导入配音…", true, UiStyle.DarkBtn, true, delegate
        {
            string sk = selectedSoundSlotKey;
            if (string.IsNullOrEmpty(sk)) return;
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "选择配音文件（WAV 或 MP3）";
                ofd.Filter = "音频文件 (*.wav;*.mp3)|*.wav;*.mp3";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string warn = CustomAssetStore.Instance.ImportSoundToSlot(sk, ofd.FileName);
                    RefreshAllStudioData();
                    if (!string.IsNullOrEmpty(warn) && !runSelfTestGuard) ShowNonBlockingNotice("已导入，但提示：" + warn);
                    app.PreviewSoundSlotPublic(sk);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "导入配音失败：" + ex.Message, "配音工坊", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }, "为选中的音效槽位导入自己的 WAV 或 MP3 文件");
        RoundButton bPrevSnd = MakeBtn("试听", false, UiStyle.TonalBg, false, delegate { app.PreviewSoundSlotPublic(selectedSoundSlotKey); }, "立即试听当前选中槽位的声音（即使总开关关闭也能试听）");
        RoundButton bResetSnd = MakeBtn("恢复原版", false, UiStyle.TonalBg, false, delegate
        {
            CustomAssetStore.Instance.ResetSoundSlot(selectedSoundSlotKey);
            RefreshAllStudioData();
        }, "清除该槽位的自定义配音，恢复默认原版音效");
        AddFlowBtnRow(cm, bImpSnd, bPrevSnd, bResetSnd);

        Label lblVol = MakeLabel(cm.Card, "槽位音量", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 98, 28, ContentAlignment.MiddleLeft);
        slSndVol = new NiceSlider(); slSndVol.Minimum = 0; slSndVol.Maximum = 150; slSndVol.Value = 100;
        lblSndVolVal = MakeLabel(cm.Card, "100%", SF(8.5f, FontStyle.Bold), UiStyle.AccentText, 0, 0, 64, 28, ContentAlignment.MiddleRight);
        cm.Card.Controls.Add(slSndVol);
        slSndVol.ValueChanged += delegate
        {
            lblSndVolVal.Text = slSndVol.Value.ToString(CultureInfo.InvariantCulture) + "%";
            if (sndSliderInternalSync) return;
            CustomAssetStore.Instance.SetSoundSlotVolume(selectedSoundSlotKey, slSndVol.Value);
        };
        RoundButton bResetAllSnd = MakeBtn("全部恢复默认", false, UiStyle.TonalBg, false, delegate
        {
            CustomAssetStore.Instance.ResetAllSoundSlots();
            RefreshAllStudioData();
            SyncSoundVolSlider();
        }, "一键清空全部 14 个槽位的自定义配音");
        cm.Card.Controls.Add(lblVol); cm.Card.Controls.Add(lblSndVolVal); cm.Card.Controls.Add(bResetAllSnd);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            lblVol.Visible = true; slSndVol.Visible = true; lblSndVolVal.Visible = true; bResetAllSnd.Visible = true;
            lblVol.SetBounds(x, y, S(100), S(28));
            bResetAllSnd.SetBounds(x + w - S(128), y, S(128), S(32));
            lblSndVolVal.SetBounds(x + w - S(196), y, S(60), S(28));
            slSndVol.SetBounds(x + S(104), y + S(1), Math.Max(40, w - S(104) - S(206)), S(28));
            return S(32);
        });
    }

    private void SyncSoundVolSlider()
    {
        SoundSlotInfo si = CustomAssetStore.Instance.GetAllSoundSlots().Find(delegate(SoundSlotInfo s) { return s.SlotKey == selectedSoundSlotKey; });
        sndSliderInternalSync = true;
        try
        {
            slSndVol.Value = si != null ? Math.Max(0, Math.Min(150, si.VolumePct)) : 100;
            lblSndVolVal.Text = slSndVol.Value.ToString(CultureInfo.InvariantCulture) + "%";
        }
        finally { sndSliderInternalSync = false; }
    }

    // =====================================================================
    // Sub 2: Action Workshop
    // =====================================================================
    private void BuildActionStudioSub()
    {
        CardModel cm = NewStudioCard(2, "导入自定义动作", "导入动作 自定义动作 GIF 动图 PNG 序列帧 覆写动作 替换原版");

        segActionSource = new SegmentedControl(new string[] { "GIF 动图", "PNG 序列帧" });
        segActionSource.Font = SF(9f, FontStyle.Regular);
        cm.Card.Controls.Add(segActionSource);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            segActionSource.Visible = true;
            segActionSource.SetBounds(x, y, Math.Min(w, S(240)), S(32));
            return S(32);
        });

        RoundButton bPickGif = MakeBtn("选择 GIF 文件…", false, UiStyle.TonalBg, false, delegate
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "选择 GIF 动图（自动拆帧并合成透明帧）";
                ofd.Filter = "GIF 动图 (*.gif)|*.gif";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                pendingGifPath = ofd.FileName;
                pendingPngPaths = null; pendingPngSummary = null;
                if (string.IsNullOrWhiteSpace(tbActionTitle.Text) || tbActionTitle.Text == "自定义动作")
                    tbActionTitle.Text = Path.GetFileNameWithoutExtension(pendingGifPath);
                RefreshActionSourceNote();
            }
        }, "导入单个 GIF 动图作为动作序列");
        RoundButton bPickPng = MakeBtn("选择 PNG 序列帧…", false, UiStyle.TonalBg, false, delegate
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "多选 PNG 帧（按文件名数字自然排序）";
                ofd.Filter = "PNG 图片 (*.png)|*.png";
                ofd.Multiselect = true;
                if (ofd.ShowDialog(this) != DialogResult.OK || ofd.FileNames.Length == 0) return;
                pendingGifPath = null;
                List<string> sorted = CustomAssetStore.SortPngPathsNaturally(ofd.FileNames);
                int dirsSel = segActDirs != null ? segActDirs.SelectedIndex : 0;
                if (dirsSel > 0)
                {
                    int nd = dirsSel == 1 ? 4 : 8;
                    pendingDirPngPaths = GroupPngsByDirection(sorted, nd);
                    pendingPngPaths = pendingDirPngPaths[0];
                    int nonEmpty = 0; foreach (string[] gp in pendingDirPngPaths) if (gp != null && gp.Length > 0) nonEmpty++;
                    pendingPngSummary = sorted.Count.ToString() + " 张 PNG（分到 " + nonEmpty + " 个方向）";
                }
                else
                {
                    pendingDirPngPaths = null;
                    pendingPngPaths = sorted.ToArray();
                    pendingPngSummary = sorted.Count.ToString() + " 张 PNG 序列帧";
                }
                if (string.IsNullOrWhiteSpace(tbActionTitle.Text) || tbActionTitle.Text == "自定义动作")
                    tbActionTitle.Text = Path.GetFileNameWithoutExtension(sorted[0]);
                RefreshActionSourceNote();
            }
        }, "多选一串 PNG 图片作为动作序列；多方向模式可按文件名方向关键字自动分组");
        AddFlowBtnRow(cm, bPickGif, bPickPng);

        actSourceNote = new NotePanel("尚未选择素材：点上方按钮选择 GIF 或多选 PNG 序列帧。多方向序列文件名含 front/0、right/2、back/4、left/6 可自动分组。");
        AddFullNoteRow(cm, actSourceNote, 40, false);

        Label lblModeL = MakeLabel(cm.Card, "模式", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 50, 30, ContentAlignment.MiddleLeft);
        segActionMode = new SegmentedControl(new string[] { "新增动作", "覆写内置" });
        segActionMode.Font = SF(9f, FontStyle.Regular);
        Label lblTitleL = MakeLabel(cm.Card, "名称", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 50, 30, ContentAlignment.MiddleLeft);
        tbActionTitle = new TextBox { Text = "我的动作", Font = UiStyle.FBody, Bounds = new Rectangle(0, 0, 100, 28) };
        cm.Card.Controls.Add(lblModeL); cm.Card.Controls.Add(segActionMode); cm.Card.Controls.Add(lblTitleL); cm.Card.Controls.Add(tbActionTitle);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            lblModeL.Visible = true; segActionMode.Visible = true; lblTitleL.Visible = true; tbActionTitle.Visible = true;
            if (w >= S(560))
            {
                lblModeL.SetBounds(x, y, S(50), S(30));
                segActionMode.SetBounds(x + S(54), y, S(196), S(32));
                lblTitleL.SetBounds(x + S(264), y, S(50), S(30));
                tbActionTitle.SetBounds(x + S(318), y + S(2), Math.Max(60, w - S(318)), S(28));
                return S(32);
            }
            lblModeL.SetBounds(x, y, S(50), S(30));
            segActionMode.SetBounds(x + S(54), y, S(196), S(32));
            lblTitleL.SetBounds(x, y + S(40), S(50), S(28));
            tbActionTitle.SetBounds(x + S(54), y + S(40), Math.Max(60, w - S(54)), S(28));
            return S(68);
        });
        segActionMode.SelectedIndexChanged += delegate { RefreshStudioRelayoutOnly(); };

        Label lblTargetL = MakeLabel(cm.Card, "覆写目标", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 76, 30, ContentAlignment.MiddleLeft);
        cbTargetClipDropdown = new ModernDropdown();
        cbTargetClipDropdown.Font = SF(9f, FontStyle.Regular);
        foreach (string cn in TargetClipNames) cbTargetClipDropdown.Items.Add(cn);
        cm.Card.Controls.Add(lblTargetL); cm.Card.Controls.Add(cbTargetClipDropdown);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            bool isOv = segActionMode != null && segActionMode.SelectedIndex == 1;
            if (!isOv) { HideC(lblTargetL, cbTargetClipDropdown); return 0; }
            lblTargetL.Visible = true; cbTargetClipDropdown.Visible = true;
            lblTargetL.SetBounds(x, y, S(76), S(30));
            cbTargetClipDropdown.SetBounds(x + S(80), y, Math.Min(S(260), Math.Max(80, w - S(80))), S(32));
            return S(32);
        });

        Label lblFms = MakeLabel(cm.Card, "帧间隔", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 64, 28, ContentAlignment.MiddleLeft);
        slFrameMs = new NiceSlider(); slFrameMs.Minimum = 0; slFrameMs.Maximum = 300; slFrameMs.Value = 0;
        lblFrameMsVal = MakeLabel(cm.Card, "自动", SF(8.5f, FontStyle.Bold), UiStyle.AccentText, 0, 0, 56, 28, ContentAlignment.MiddleCenter);
        Label lblScl = MakeLabel(cm.Card, "大小", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 44, 28, ContentAlignment.MiddleLeft);
        slActScale = new NiceSlider(); slActScale.Minimum = 50; slActScale.Maximum = 160; slActScale.Value = 100;
        lblScaleVal = MakeLabel(cm.Card, "100%", SF(8.5f, FontStyle.Bold), UiStyle.AccentText, 0, 0, 56, 28, ContentAlignment.MiddleCenter);
        slFrameMs.ValueChanged += delegate { lblFrameMsVal.Text = slFrameMs.Value == 0 ? "自动" : (slFrameMs.Value.ToString(CultureInfo.InvariantCulture) + "ms"); };
        slActScale.ValueChanged += delegate { lblScaleVal.Text = slActScale.Value.ToString(CultureInfo.InvariantCulture) + "%"; };
        cm.Card.Controls.Add(lblFms); cm.Card.Controls.Add(slFrameMs); cm.Card.Controls.Add(lblFrameMsVal);
        cm.Card.Controls.Add(lblScl); cm.Card.Controls.Add(slActScale); cm.Card.Controls.Add(lblScaleVal);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            lblFms.Visible = true; slFrameMs.Visible = true; lblFrameMsVal.Visible = true;
            lblScl.Visible = true; slActScale.Visible = true; lblScaleVal.Visible = true;
            lblFms.SetBounds(x, y, S(82), S(28));
            lblFrameMsVal.SetBounds(x + w - S(96), y, S(96), S(28));
            slFrameMs.SetBounds(x + S(88), y, Math.Max(40, w - S(192)), S(28));
            int y2 = y + S(36);
            lblScl.Text = "动作大小";
            lblScl.SetBounds(x, y2, S(82), S(28));
            lblScaleVal.SetBounds(x + w - S(96), y2, S(96), S(28));
            slActScale.SetBounds(x + S(88), y2, Math.Max(40, w - S(192)), S(28));
            return S(64);
        });

        Label lblDirsL = MakeLabel(cm.Card, "方向数", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 78, 30, ContentAlignment.MiddleLeft);
        segActDirs = new SegmentedControl(new string[] { "单序列", "4方向", "8方向" });
        segActDirs.Font = SF(9f, FontStyle.Regular);
        tgLoop = new ToggleSwitch(); tgLoop.Checked = false;
        Label lblLoopT = MakeLabel(cm.Card, "循环播放", SF(8.5f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 80, 30, ContentAlignment.MiddleLeft);
        tgFlipLeft = new ToggleSwitch(); tgFlipLeft.Checked = false;
        Label lblFlipT = MakeLabel(cm.Card, "左向镜像", SF(8.5f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 80, 30, ContentAlignment.MiddleLeft);
        cm.Card.Controls.Add(lblDirsL); cm.Card.Controls.Add(segActDirs); cm.Card.Controls.Add(tgLoop); cm.Card.Controls.Add(lblLoopT); cm.Card.Controls.Add(tgFlipLeft); cm.Card.Controls.Add(lblFlipT);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            lblDirsL.Visible = true; segActDirs.Visible = true; tgLoop.Visible = true; lblLoopT.Visible = true; tgFlipLeft.Visible = true; lblFlipT.Visible = true;
            lblDirsL.SetBounds(x, y, S(78), S(30));
            segActDirs.SetBounds(x + S(84), y, Math.Min(S(210), Math.Max(120, w - S(84))), S(32));
            if (w >= S(620))
            {
                int rx = x + S(84) + Math.Min(S(210), w - S(84)) + S(18);
                tgLoop.SetBounds(rx, y + S(4), S(34), S(22));
                lblLoopT.SetBounds(rx + S(38), y, S(90), S(30));
                tgFlipLeft.SetBounds(rx + S(138), y + S(4), S(34), S(22));
                lblFlipT.SetBounds(rx + S(176), y, S(90), S(30));
                return S(32);
            }
            int y2 = y + S(38);
            tgLoop.SetBounds(x + S(84), y2 + S(4), S(34), S(22));
            lblLoopT.SetBounds(x + S(122), y2, S(90), S(30));
            tgFlipLeft.SetBounds(x + S(230), y2 + S(4), S(34), S(22));
            lblFlipT.SetBounds(x + S(268), y2, S(90), S(30));
            return S(70);
        });

        RoundButton bDoImport = MakeBtn("生成并导入动作", true, UiStyle.DarkBtn, true, delegate { DoImportCustomActionFromPanel(); }, "将 GIF 或 PNG 序列烘焙为透明序列帧并注册进小猫动作系统");
        AddFlowBtnRow(cm, bDoImport);

        // Card 2: list and triggers
        CardModel lc = NewStudioCard(2, "我的自定义动作与触发设置", "我的动作 点播 快捷键 热键 随机池 专属配音 导出动作包 ZIP");
        actListPanel = new SimpleRowListPanel();
        actListPanel.HasEnableCheckboxes = true;
        actListPanel.RowClicked += delegate(int idx)
        {
            List<CustomActionItem> all = CustomAssetStore.Instance.GetCustomActions();
            if (idx >= 0 && idx < all.Count) selectedActionId = all[idx].Id;
            SyncActionTriggerControls();
            actListPanel.Invalidate();
        };
        actListPanel.RowDoubleClicked += delegate(int idx)
        {
            List<CustomActionItem> all = CustomAssetStore.Instance.GetCustomActions();
            if (idx >= 0 && idx < all.Count) app.RequestPlayCustomAction(all[idx].Id);
        };
        actListPanel.EnableToggled += delegate(int idx)
        {
            List<CustomActionItem> all = CustomAssetStore.Instance.GetCustomActions();
            if (idx >= 0 && idx < all.Count)
            {
                CustomActionItem a = all[idx];
                CustomAssetStore.Instance.SetCustomActionEnabled(a.Id, !a.Enabled);
                RefreshAllStudioData();
                app.RefreshCustomAssetsPublic();
            }
        };
        lc.Card.Controls.Add(actListPanel);
        lc.Rows.Add(delegate(int x, int y, int w)
        {
            actListPanel.Visible = true;
            int rows = Math.Max(1, CustomAssetStore.Instance.GetCustomActions().Count);
            actListPanel.SetBounds(x, y, w, Math.Min(S(300), rows * SimpleRowListPanel.RowH + S(4)));
            return actListPanel.Height;
        });

        RoundButton bPlayA = MakeBtn("立即点播", true, UiStyle.DarkBtn, true, delegate { PlaySelectedCustomActionNow(); }, "在桌面上立即播放当前选中的自定义动作");
        RoundButton bRebindF = MakeBtn("替换动作帧…", false, UiStyle.TonalBg, false, delegate
        {
            if (string.IsNullOrEmpty(selectedActionId)) return;
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "为该动作选择新的 GIF 或 PNG";
                ofd.Filter = "动作素材 (*.gif;*.png)|*.gif;*.png|GIF (*.gif)|*.gif|PNG (*.png)|*.png";
                ofd.Multiselect = true;
                if (ofd.ShowDialog(this) != DialogResult.OK || ofd.FileNames.Length == 0) return;
                try
                {
                    CustomActionItem old = CustomAssetStore.Instance.GetCustomAction(selectedActionId);
                    ActionImportOptions opt = new ActionImportOptions();
                    opt.Mode = old.Mode; opt.TargetClip = old.TargetClip; opt.Title = old.Title;
                    opt.NDirs = old.NDirs; opt.FlipLeft = old.FlipLeft; opt.Scale = old.Scale; opt.Loop = old.Loop; opt.NextClip = old.NextClip;
                    opt.FrameMs = 0;
                    if (ofd.FileNames.Length == 1 && ofd.FileNames[0].EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) opt.GifPath = ofd.FileNames[0];
                    else opt.PngPaths = CustomAssetStore.SortPngPathsNaturally(ofd.FileNames).ToArray();
                    CustomAssetStore.Instance.CreateOrImportCustomAction(opt, selectedActionId);
                    RefreshAllStudioData();
                    app.RefreshCustomAssetsPublic();
                }
                catch (Exception ex) { ShowNonBlockingNotice("替换失败：" + ex.Message); }
            }
        }, "只更换该动作的动画帧，保留已配置的快捷键、鼠标触发与配音");
        RoundButton bExpA = MakeBtn("导出动作包", false, UiStyle.TonalBg, false, delegate
        {
            if (string.IsNullOrEmpty(selectedActionId)) return;
            using (SaveFileDialog sd = new SaveFileDialog())
            {
                sd.Filter = "CatCursor 动作包 (*.zip)|*.zip";
                sd.FileName = "cat_action_" + selectedActionId + ".zip";
                if (sd.ShowDialog(this) != DialogResult.OK) return;
                try { CustomAssetStore.Instance.ExportActionZip(selectedActionId, sd.FileName); ShowNonBlockingNotice("动作包已导出！可直接发给朋友导入。"); }
                catch (Exception ex) { ShowNonBlockingNotice("导出失败：" + ex.Message); }
            }
        }, "导出含帧图片、专属音和配置的动作 ZIP 包");
        RoundButton bDelA = MakeBtn("删除", false, UiStyle.TonalBg, false, delegate
        {
            if (string.IsNullOrEmpty(selectedActionId)) return;
            if (MessageBox.Show("删除选中的自定义动作？覆写类动作删除后会自动恢复原版动作。", "删除动作", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                CustomAssetStore.Instance.DeleteCustomAction(selectedActionId);
                selectedActionId = null;
                RefreshAllStudioData();
                app.RefreshCustomAssetsPublic();
            }
        }, "删除该自定义动作；若是覆写内置动作，删除后恢复原版");
        AddFlowBtnRow(lc, bPlayA, bRebindF, bExpA, bDelA);

        bBindHotkeyBtn = MakeBtn("录入快捷键", false, UiStyle.TonalBg, false, delegate
        {
            if (string.IsNullOrEmpty(selectedActionId)) { ShowNonBlockingNotice("请先点击选中一个自定义动作，再录入快捷键。"); return; }
            hotkeyRecordingActionId = selectedActionId;
            PetAppContext.HotkeyCaptureActive = true;
            bBindHotkeyBtn.Text = "请按组合键…";
            bBindHotkeyBtn.BackColor = UiStyle.AccentSoft;
        }, "点击后按下带 Ctrl / Alt / Shift 的组合键（支持 F1-F12），Esc 取消");
        RoundButton bClearHk = MakeBtn("清除快捷键", false, UiStyle.TonalBg, false, delegate
        {
            StopHotkeyRecording();
            if (!string.IsNullOrEmpty(selectedActionId))
            {
                try { CustomAssetStore.Instance.SetCustomActionHotkey(selectedActionId, 0); } catch { }
                RefreshAllStudioData();
            }
        }, "取消该动作的键盘快捷键绑定");
        lc.Card.Controls.Add(bBindHotkeyBtn);

        cbActionMouseTrigger = new ModernDropdown();
        cbActionMouseTrigger.Items.Add("鼠标：不绑定");
        cbActionMouseTrigger.Items.Add("鼠标：中键触发");
        cbActionMouseTrigger.Items.Add("鼠标：双击猫身");
        cbActionMouseTrigger.Font = SF(9f, FontStyle.Regular);
        cbActionMouseTrigger.SelectedIndexChanged += delegate
        {
            if (actionMetaInternalSync || string.IsNullOrEmpty(selectedActionId)) return;
            CustomActionItem a = CustomAssetStore.Instance.GetCustomAction(selectedActionId);
            if (a == null) return;
            a.TriggerClick = cbActionMouseTrigger.SelectedIndex == 1 ? "middle" : (cbActionMouseTrigger.SelectedIndex == 2 ? "doublecat" : "none");
            CustomAssetStore.Instance.UpdateCustomActionMeta(a);
            RefreshStudioListsOnly();
        };
        lc.Card.Controls.Add(cbActionMouseTrigger);
        lc.Card.Controls.Add(bClearHk);
        lc.Rows.Add(delegate(int x, int y, int w)
        {
            bBindHotkeyBtn.Visible = true; cbActionMouseTrigger.Visible = true; bClearHk.Visible = true;
            int bw = S(116), cw2 = S(112);
            bBindHotkeyBtn.SetBounds(x, y, bw, S(32));
            cbActionMouseTrigger.SetBounds(x + bw + S(10), y, Math.Max(80, Math.Min(S(190), w - bw - cw2 - S(20))), S(32));
            int remW = w - bw - S(190) - S(30);
            if (remW < cw2) { HideC(bClearHk); return S(32); }
            bClearHk.SetBounds(x + w - cw2, y, cw2, S(32));
            return S(32);
        });

        RoundButton bBindSnd = MakeBtn("绑定专属音…", false, UiStyle.TonalBg, false, delegate
        {
            if (string.IsNullOrEmpty(selectedActionId)) return;
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "给该动作绑定专属音效（WAV / MP3）";
                ofd.Filter = "音频 (*.wav;*.mp3)|*.wav;*.mp3";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    CustomAssetStore.Instance.SetCustomActionSound(selectedActionId, ofd.FileName);
                    RefreshAllStudioData();
                    app.PreviewCustomActionSoundPublic(selectedActionId);
                }
                catch (Exception ex) { ShowNonBlockingNotice("绑定音频失败：" + ex.Message); }
            }
        }, "该动作播放时播放你指定的专属音效");
        RoundButton bClrSnd = MakeBtn("清除专属音", false, UiStyle.TonalBg, false, delegate
        {
            if (string.IsNullOrEmpty(selectedActionId)) return;
            CustomAssetStore.Instance.SetCustomActionSound(selectedActionId, null);
            RefreshAllStudioData();
        }, "清除专属音效，回退到配音工坊的「自定义动作默认音」");
        RoundButton bPrevAS = MakeBtn("试听动作音", false, UiStyle.TonalBg, false, delegate { if (!string.IsNullOrEmpty(selectedActionId)) app.PreviewCustomActionSoundPublic(selectedActionId); }, "试听该动作当前绑定的音效");
        AddFlowBtnRow(lc, bBindSnd, bClrSnd, bPrevAS);

        tgRandomPool = new ToggleSwitch(); tgRandomPool.Checked = false;
        Label lblPoolT = MakeLabel(lc.Card, "加入随机池", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 114, 28, ContentAlignment.MiddleLeft);
        slPoolWeight = new NiceSlider(); slPoolWeight.Minimum = 1; slPoolWeight.Maximum = 10; slPoolWeight.Value = 1;
        lblPoolWVal = MakeLabel(lc.Card, "1", SF(8.5f, FontStyle.Bold), UiStyle.AccentText, 0, 0, 44, 28, ContentAlignment.MiddleCenter);
        tgRandomPool.CheckedChanged += delegate
        {
            if (actionMetaInternalSync || string.IsNullOrEmpty(selectedActionId)) return;
            SaveSelectedActionPoolMeta();
        };
        slPoolWeight.ValueChanged += delegate
        {
            lblPoolWVal.Text = slPoolWeight.Value.ToString(CultureInfo.InvariantCulture);
            if (actionMetaInternalSync || string.IsNullOrEmpty(selectedActionId)) return;
            SaveSelectedActionPoolMeta();
        };
        lc.Card.Controls.Add(tgRandomPool); lc.Card.Controls.Add(lblPoolT); lc.Card.Controls.Add(slPoolWeight); lc.Card.Controls.Add(lblPoolWVal);
        lc.Rows.Add(delegate(int x, int y, int w)
        {
            tgRandomPool.Visible = true; lblPoolT.Visible = true; slPoolWeight.Visible = true; lblPoolWVal.Visible = true;
            tgRandomPool.SetBounds(x, y + S(4), S(34), S(22));
            lblPoolT.SetBounds(x + S(40), y, S(114), S(28));
            slPoolWeight.SetBounds(x + S(160), y, Math.Max(40, w - S(160) - S(56)), S(28));
            lblPoolWVal.SetBounds(x + w - S(44), y, S(44), S(28));
            return S(30);
        });

        RoundButton bImportActZip2 = MakeBtn("导入动作 ZIP 包…", false, UiStyle.TonalBg, false, delegate { ImportActionZipInteractive(); }, "导入朋友分享的动作 ZIP 包（自动作为新动作导入，避免快捷键冲突）");
        AddFlowBtnRow(lc, bImportActZip2);

        lc.GuideSection = 6;
    }

    private static string[][] GroupPngsByDirection(List<string> sortedPaths, int nd)
    {
        string[][] outp = new string[nd][];
        List<string>[] buckets = new List<string>[nd];
        for (int i = 0; i < nd; i++) buckets[i] = new List<string>();
        foreach (string fp in sortedPaths)
        {
            string fn = Path.GetFileNameWithoutExtension(fp).ToLowerInvariant();
            int d = GuessDirIndexFromName(fn, nd);
            buckets[d].Add(fp);
        }
        List<string> fallback = new List<string>(sortedPaths);
        for (int i = 0; i < nd; i++)
            outp[i] = buckets[i].Count > 0 ? buckets[i].ToArray() : fallback.ToArray();
        return outp;
    }

    private static int GuessDirIndexFromName(string lowerName, int nd)
    {
        if (nd == 4)
        {
            if (lowerName.Contains("left") || lowerName.EndsWith("_l") || lowerName.Contains("dir6") || lowerName.EndsWith("_6")) return 2;
            if (lowerName.Contains("back") || lowerName.Contains("up") || lowerName.Contains("dir4") || lowerName.EndsWith("_4")) return 1;
            if (lowerName.Contains("right") || lowerName.EndsWith("_r") || lowerName.Contains("dir2") || lowerName.EndsWith("_2")) return 1;
        }
        return 0;
    }

    private void RefreshActionSourceNote()
    {
        if (actSourceNote == null) return;
        if (!string.IsNullOrEmpty(pendingGifPath)) actSourceNote.Text = "已选 GIF：" + Path.GetFileName(pendingGifPath) + "（导入时自动拆帧并去除帧间残影）";
        else if (!string.IsNullOrEmpty(pendingPngSummary)) actSourceNote.Text = "已选 PNG 序列：" + pendingPngSummary + "（已按文件名数字自然排序）";
        else actSourceNote.Text = "尚未选择素材：点上方按钮选择 GIF 或多选 PNG 序列帧。多方向序列文件名含 front/0、right/2、back/4、left/6 可自动分组。";
    }

    private void DoImportCustomActionFromPanel()
    {
        ActionImportOptions opt = new ActionImportOptions();
        opt.Mode = segActionMode.SelectedIndex == 1 ? "override" : "new";
        int tcIdx = Math.Max(0, Math.Min(TargetClipsPool.Length - 1, cbTargetClipDropdown.SelectedIndex));
        opt.TargetClip = opt.Mode == "override" ? TargetClipsPool[tcIdx] : "";
        opt.Title = CustomAssetStore.ValidateName(tbActionTitle.Text, opt.Mode == "override" ? ("覆写·" + TargetClipNames[tcIdx]) : "自定义动作");
        opt.NDirs = segActDirs.SelectedIndex == 0 ? 1 : (segActDirs.SelectedIndex == 1 ? 4 : 8);
        opt.FlipLeft = tgFlipLeft.Checked;
        opt.FrameMs = slFrameMs.Value;
        opt.Scale = slActScale.Value / 100.0;
        opt.Loop = tgLoop.Checked;
        opt.NextClip = "idle";

        if (!string.IsNullOrEmpty(pendingGifPath) && File.Exists(pendingGifPath)) opt.GifPath = pendingGifPath;
        else
        {
            if (opt.NDirs > 1 && pendingDirPngPaths != null) opt.DirPngPaths = pendingDirPngPaths;
            else if (pendingPngPaths != null && pendingPngPaths.Length > 0) opt.PngPaths = pendingPngPaths;
            else { ShowNonBlockingNotice("请先选择 GIF 动图或 PNG 序列帧素材！"); return; }
        }

        try
        {
            CustomActionItem created = CustomAssetStore.Instance.CreateOrImportCustomAction(opt, null);
            selectedActionId = created.Id;
            pendingGifPath = null; pendingPngPaths = null; pendingPngSummary = null;
            RefreshActionSourceNote();
            RefreshAllStudioData();
            app.RefreshCustomAssetsPublic();
            PlaySelectedCustomActionNow();
        }
        catch (Exception ex)
        {
            ShowNonBlockingNotice("导入动作失败：" + ex.Message);
        }
    }

    private void PlaySelectedCustomActionNow()
    {
        if (!string.IsNullOrEmpty(selectedActionId)) app.RequestPlayCustomAction(selectedActionId);
    }

    private void SaveSelectedActionPoolMeta()
    {
        CustomActionItem a = CustomAssetStore.Instance.GetCustomAction(selectedActionId);
        if (a == null) return;
        a.InRandomPool = tgRandomPool.Checked;
        a.PoolWeight = slPoolWeight.Value;
        CustomAssetStore.Instance.UpdateCustomActionMeta(a);
        RefreshStudioListsOnly();
    }

    private void ImportActionZipInteractive()
    {
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Title = "导入动作包 ZIP";
            ofd.Filter = "CatCursor 动作包 (*.zip)|*.zip";
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                CustomActionItem imported = CustomAssetStore.Instance.ImportActionZip(ofd.FileName);
                selectedActionId = imported.Id;
                RefreshAllStudioData();
                app.RefreshCustomAssetsPublic();
            }
            catch (Exception ex)
            {
                ShowNonBlockingNotice("导入动作包失败：" + ex.Message);
            }
        }
    }

    private void SyncActionTriggerControls()
    {
        CustomActionItem a = !string.IsNullOrEmpty(selectedActionId) ? CustomAssetStore.Instance.GetCustomAction(selectedActionId) : null;
        actionMetaInternalSync = true;
        try
        {
            cbActionMouseTrigger.SelectedIndex = a == null ? 0 : (a.TriggerClick == "middle" ? 1 : (a.TriggerClick == "doublecat" ? 2 : 0));
            tgRandomPool.Checked = a != null && a.InRandomPool;
            slPoolWeight.Value = a != null ? Math.Max(1, Math.Min(10, a.PoolWeight)) : 1;
            lblPoolWVal.Text = slPoolWeight.Value.ToString(CultureInfo.InvariantCulture);
        }
        finally { actionMetaInternalSync = false; }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (hotkeyRecordingActionId != null && !string.IsNullOrEmpty(hotkeyRecordingActionId))
        {
            Keys kc = keyData & Keys.KeyCode;
            // Modifier-only key presses: swallow so user can press the full combo
            if (kc == Keys.ControlKey || kc == Keys.ShiftKey || kc == Keys.Menu || kc == Keys.LControlKey || kc == Keys.RControlKey ||
                kc == Keys.LShiftKey || kc == Keys.RShiftKey || kc == Keys.LMenu || kc == Keys.RMenu ||
                kc == Keys.LWin || kc == Keys.RWin)
                return true;

            if (kc == Keys.Escape)
            {
                StopHotkeyRecording();
                return true;
            }

            bool ctrl = (keyData & Keys.Control) == Keys.Control || GetAsyncKeyState(0x11) != 0;
            bool alt = (keyData & Keys.Alt) == Keys.Alt || GetAsyncKeyState(0x12) != 0;
            bool shift = (keyData & Keys.Shift) == Keys.Shift || GetAsyncKeyState(0x10) != 0;
            bool win = GetAsyncKeyState(0x5B) != 0 || GetAsyncKeyState(0x5C) != 0;
            int encoded = CustomAssetStore.EncodeHotkey((int)kc, ctrl, alt, shift, win);
            string err = CustomAssetStore.Instance.ValidateHotkey(encoded, hotkeyRecordingActionId);
            if (err != null)
            {
                ShowNonBlockingNotice(err);
                return true;
            }
            try
            {
                CustomAssetStore.Instance.SetCustomActionHotkey(hotkeyRecordingActionId, encoded);
            }
            catch (Exception ex) { ShowNonBlockingNotice(ex.Message); }
            StopHotkeyRecording();
            RefreshAllStudioData();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void StopHotkeyRecording()
    {
        hotkeyRecordingActionId = null;
        PetAppContext.HotkeyCaptureActive = false;
        if (bBindHotkeyBtn != null && !bBindHotkeyBtn.IsDisposed)
        {
            bBindHotkeyBtn.Text = "录入快捷键";
            bBindHotkeyBtn.BackColor = UiStyle.TonalBg;
        }
    }

    // =====================================================================
    // Sub 3: Model / Skin Pack Workshop
    // =====================================================================
    private void BuildModelStudioSub()
    {
        CardModel cm = NewStudioCard(3, "外观包列表与分享", "外观包 皮肤包 模型包 自定义模型 皮肤套装 ZIP 导入导出");

        modelListPanel = new SimpleRowListPanel();
        modelListPanel.RowClicked += delegate(int idx)
        {
            List<CustomModelItem> all = CustomAssetStore.Instance.GetModels();
            if (idx >= 0 && idx < all.Count) selectedModelId = all[idx].Id;
            RefreshModelClipStateNote();
            modelListPanel.Invalidate();
        };
        cm.Card.Controls.Add(modelListPanel);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            modelListPanel.Visible = true;
            int rows = Math.Max(1, CustomAssetStore.Instance.GetModels().Count);
            modelListPanel.SetBounds(x, y, w, Math.Min(S(250), rows * SimpleRowListPanel.RowH + S(4)));
            return modelListPanel.Height;
        });

        RoundButton bNewM = MakeBtn("新建外观包…", true, UiStyle.DarkBtn, true, delegate
        {
            using (StudioInputDialog dlg = new StudioInputDialog("新建外观包", "给这套皮肤起个名字：", "我的外观包 " + (CustomAssetStore.Instance.GetModels().Count + 1).ToString(), true, "white"))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    CustomModelItem m = CustomAssetStore.Instance.CreateModel(dlg.InputText, dlg.SelectedCoat);
                    selectedModelId = m.Id;
                    RefreshAllStudioData();
                }
            }
        }, "创建一套 2D 外观包：可逐动作替换皮肤序列，未替换动作自动用基础毛色兜底");
        RoundButton bApplyM = MakeBtn("应用外观包", false, UiStyle.TonalBg, false, delegate
        {
            string mid = SelectedModelIdOrFirst();
            if (mid != null) { app.SetActiveCustomModelPublic(mid); RefreshAllStudioData(); }
        }, "立即让桌面小猫换上选中的外观包");
        RoundButton bOffM = MakeBtn("关闭外观包", false, UiStyle.TonalBg, false, delegate { app.SetActiveCustomModelPublic(""); RefreshAllStudioData(); }, "关闭外观包，恢复默认内置猫外观");
        RoundButton bDelM = MakeBtn("删除外观包", false, UiStyle.TonalBg, false, delegate
        {
            string mid = SelectedModelIdOrFirst();
            if (mid == null) return;
            if (MessageBox.Show("确定删除选中的外观包吗？", "删除外观包", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                if (app.activeModelId == mid) app.SetActiveCustomModelPublic("");
                CustomAssetStore.Instance.DeleteModel(mid);
                selectedModelId = null;
                RefreshAllStudioData();
                app.RefreshCustomAssetsPublic();
            }
        }, "删除选中的外观包文件与配置");
        AddFlowBtnRow(cm, bNewM, bApplyM, bOffM, bDelM);

        RoundButton bRenM = MakeBtn("重命名外观包", false, UiStyle.TonalBg, false, delegate
        {
            string mid = SelectedModelIdOrFirst();
            if (mid == null) return;
            CustomModelItem m = CustomAssetStore.Instance.GetModel(mid);
            using (StudioInputDialog dlg = new StudioInputDialog("重命名外观包", "新名称：", m != null ? m.Name : "", true, m != null ? m.BaseCoat : "white"))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    CustomAssetStore.Instance.RenameModel(mid, dlg.InputText);
                    CustomAssetStore.Instance.SetModelBaseCoat(mid, dlg.SelectedCoat);
                    RefreshAllStudioData();
                    app.RefreshCustomAssetsPublic();
                }
            }
        }, "修改外观包名称或调整它的基础毛色");
        RoundButton bImpZipM = MakeBtn("导入皮肤 ZIP…", false, UiStyle.TonalBg, false, delegate
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "导入皮肤外观包 ZIP";
                ofd.Filter = "CatCursor 皮肤包 (*.zip)|*.zip";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    CustomModelItem m = CustomAssetStore.Instance.ImportModelZip(ofd.FileName);
                    selectedModelId = m.Id;
                    RefreshAllStudioData();
                }
                catch (Exception ex) { ShowNonBlockingNotice("导入皮肤包失败：" + ex.Message); }
            }
        }, "导入外观包 ZIP 文件");
        RoundButton bExpZipM = MakeBtn("导出皮肤 ZIP", false, UiStyle.TonalBg, false, delegate
        {
            string mid = SelectedModelIdOrFirst();
            if (mid == null) return;
            using (SaveFileDialog sd = new SaveFileDialog())
            {
                sd.Filter = "CatCursor 皮肤包 (*.zip)|*.zip";
                CustomModelItem m = CustomAssetStore.Instance.GetModel(mid);
                sd.FileName = (m != null ? m.Name : "cat_model") + ".zip";
                if (sd.ShowDialog(this) != DialogResult.OK) return;
                try { CustomAssetStore.Instance.ExportModelZip(mid, sd.FileName); ShowNonBlockingNotice("皮肤包已导出！可直接发给朋友导入。"); }
                catch (Exception ex) { ShowNonBlockingNotice("导出失败：" + ex.Message); }
            }
        }, "把当前外观包打包成 ZIP 分享给朋友");
        AddFlowBtnRow(cm, bRenM, bImpZipM, bExpZipM);

        CardModel mc = NewStudioCard(3, "外观包动作替换", "外观包动作 逐动作替换 皮肤动作 恢复默认");
        Label lblMcL = MakeLabel(mc.Card, "内置动作", SF(9f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 98, 30, ContentAlignment.MiddleLeft);
        cbModelClipPick = new ModernDropdown();
        cbModelClipPick.Font = SF(9f, FontStyle.Regular);
        foreach (string cn in TargetClipNames) cbModelClipPick.Items.Add(cn);
        cbModelClipPick.SelectedIndexChanged += delegate
        {
            int si = cbModelClipPick.SelectedIndex;
            if (si >= 0 && si < TargetClipsPool.Length) selectedModelClip = TargetClipsPool[si];
            RefreshModelClipStateNote();
        };
        mc.Card.Controls.Add(lblMcL); mc.Card.Controls.Add(cbModelClipPick);
        mc.Rows.Add(delegate(int x, int y, int w)
        {
            lblMcL.Visible = true; cbModelClipPick.Visible = true;
            lblMcL.SetBounds(x, y, S(98), S(30));
            cbModelClipPick.SetBounds(x + S(102), y, Math.Min(S(240), Math.Max(80, w - S(102))), S(32));
            return S(32);
        });

        modelClipStateNote = new NotePanel("先在上方选中一个外观包。");
        AddFullNoteRow(mc, modelClipStateNote, 34, false);

        RoundButton bImpMcGif = MakeBtn("导入 GIF 替换", false, UiStyle.TonalBg, false, delegate
        {
            string mid = SelectedModelIdOrFirst();
            if (mid == null) { ShowNonBlockingNotice("请先在外面包列表中选中一个外观包（或先新建一个）。"); return; }
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "GIF 动图 (*.gif)|*.gif";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ModelClipImportOptions opt = new ModelClipImportOptions();
                    opt.GifPath = ofd.FileName;
                    opt.LoopOverride = tgModelClipLoop.Checked;
                    opt.Scale = 1.0;
                    CustomAssetStore.Instance.ImportModelClip(mid, selectedModelClip, opt);
                    RefreshAllStudioData();
                    app.RefreshCustomAssetsPublic();
                }
                catch (Exception ex) { ShowNonBlockingNotice("替换失败：" + ex.Message); }
            }
        }, "用 GIF 动图替换当前外观包中选中的内置动作");
        RoundButton bImpMcPng = MakeBtn("导入 PNG 序列", false, UiStyle.TonalBg, false, delegate
        {
            string mid = SelectedModelIdOrFirst();
            if (mid == null) { ShowNonBlockingNotice("请先在外面包列表中选中一个外观包。"); return; }
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "PNG 序列 (*.png)|*.png";
                ofd.Multiselect = true;
                if (ofd.ShowDialog(this) != DialogResult.OK || ofd.FileNames.Length == 0) return;
                try
                {
                    ModelClipImportOptions opt = new ModelClipImportOptions();
                    opt.PngPaths = CustomAssetStore.SortPngPathsNaturally(ofd.FileNames).ToArray();
                    opt.LoopOverride = tgModelClipLoop.Checked;
                    opt.Scale = 1.0;
                    CustomAssetStore.Instance.ImportModelClip(mid, selectedModelClip, opt);
                    RefreshAllStudioData();
                    app.RefreshCustomAssetsPublic();
                }
                catch (Exception ex) { ShowNonBlockingNotice("替换失败：" + ex.Message); }
            }
        }, "用多选 PNG 序列替换当前外观包中选中的内置动作");
        RoundButton bClrMc = MakeBtn("恢复此动作默认", false, UiStyle.TonalBg, false, delegate
        {
            string mid = SelectedModelIdOrFirst();
            if (mid == null) return;
            CustomAssetStore.Instance.ClearModelClip(mid, selectedModelClip);
            RefreshAllStudioData();
            app.RefreshCustomAssetsPublic();
        }, "取消外观包对此动作的自定义替换，恢复使用基础毛色默认动作");
        AddFlowBtnRow(mc, bImpMcGif, bImpMcPng, bClrMc);

        tgModelClipLoop = new ToggleSwitch(); tgModelClipLoop.Checked = true;
        Label lblMcLoop = MakeLabel(mc.Card, "循环播放此动作", SF(8.5f, FontStyle.Regular), UiStyle.InkSoft, 0, 0, 130, 28, ContentAlignment.MiddleLeft);
        mc.Card.Controls.Add(tgModelClipLoop); mc.Card.Controls.Add(lblMcLoop);
        mc.Rows.Add(delegate(int x, int y, int w)
        {
            tgModelClipLoop.Visible = true; lblMcLoop.Visible = true;
            tgModelClipLoop.SetBounds(x, y + S(4), S(34), S(22));
            lblMcLoop.SetBounds(x + S(40), y, S(130), S(28));
            return S(28);
        });
        AddFullNoteRow(mc, new NotePanel("外观包 = 一整套皮肤方案。只需替换你在意的动作，其余动作会自动使用基础毛色的原版动作；支持整套导出 ZIP 发给别人。"), 42, false);
    }

    private string SelectedModelIdOrFirst()
    {
        List<CustomModelItem> all = CustomAssetStore.Instance.GetModels();
        if (all.Count == 0) return null;
        if (!string.IsNullOrEmpty(selectedModelId))
            foreach (CustomModelItem m in all) if (m.Id == selectedModelId) return selectedModelId;
        selectedModelId = all[all.Count - 1].Id;
        return selectedModelId;
    }

    private void RefreshModelClipStateNote()
    {
        if (modelClipStateNote == null) return;
        string mid = SelectedModelIdOrFirst();
        if (mid == null) { modelClipStateNote.Text = "还没有外观包：先点「新建外观包」创建一套皮肤。"; return; }
        CustomModelItem m = CustomAssetStore.Instance.GetModel(mid);
        if (m == null) { modelClipStateNote.Text = "外观包不存在。"; return; }
        ModelEntryItem entry = null;
        foreach (ModelEntryItem e in m.Entries) if (e.Clip == selectedModelClip && e.HasCustomFrames) entry = e;
        string cn = TargetClipNames[Array.IndexOf(TargetClipsPool, selectedModelClip) >= 0 ? Array.IndexOf(TargetClipsPool, selectedModelClip) : 0];
        if (entry != null)
        {
            modelClipStateNote.Text = "当前外观包「" + m.Name + "」的「" + cn + "」：已自定义 " + entry.FrameCount + " 帧 · " + entry.Duration.ToString("0.00") + "s";
            tgModelClipLoop.Checked = entry.Loop;
        }
        else modelClipStateNote.Text = "当前外观包「" + m.Name + "」的「" + cn + "」：未自定义，使用" + CoatCnName(m.BaseCoat) + "原版序列。";
    }

    // =====================================================================
    // Quick cards on Look page (外观) & Action page (动作库)
    // =====================================================================
    private CardModel BuildModelQuickCard()
    {
        CardModel cm = NewCard("我的外观包", 6);
        ModernDropdown dd = new ModernDropdown();
        dd.Font = SF(9f, FontStyle.Regular);
        cm.Card.Controls.Add(dd);
        cbQuickModelPick = dd;
        dd.SelectedIndexChanged += delegate
        {
            if (syncing || studioQuickRefreshing) return;
            int idx = dd.SelectedIndex;
            if (idx < 0) return;
            string mid = idx == 0 ? "" : (idx - 1 < quickModelIdOrder.Count ? quickModelIdOrder[idx - 1] : "");
            app.SetActiveCustomModelPublic(mid);
            RefreshControlsLight();
        };
        RoundButton bGoM = MakeBtn("管理外观包 ›", false, UiStyle.TonalBg, false, delegate { SetStudioSubIndex(3); SetPageIndex(5); }, "打开自定义工坊 · 模型工坊，新建或导入完整皮肤包");
        bGoM.Font = SF(8.5f, FontStyle.Regular);
        cm.Card.Controls.Add(bGoM);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            dd.Visible = true; bGoM.Visible = true;
            int bw = S(130);
            dd.SetBounds(x, y, Math.Max(80, w - bw - S(10)), S(32));
            bGoM.SetBounds(x + w - bw, y, bw, S(32));
            return S(32);
        });
        AddFullNoteRow(cm, new NotePanel("外观包可一键替换整套动作皮肤，未替换的动作自动沿用白/黑/橘基础毛色。点右上角「指南 ›」查看制作教程。"), 34, false);
        return cm;
    }

    private CardModel BuildActionQuickCard()
    {
        CardModel cm = NewCard("我的自定义动作", 6);
        ModernDropdown dd = new ModernDropdown();
        dd.Font = SF(9f, FontStyle.Regular);
        cm.Card.Controls.Add(dd);
        cbQuickCustomActPick = dd;
        RoundButton bPlayQ = MakeBtn("点播动作", true, UiStyle.DarkBtn, true, delegate
        {
            int idx = cbQuickCustomActPick != null ? cbQuickCustomActPick.SelectedIndex : -1;
            if (idx >= 0 && idx < quickActionIdOrder.Count) app.RequestPlayCustomAction(quickActionIdOrder[idx]);
        }, "立即在桌面上播放选中的自定义动作（支持自定义快捷键）");
        RoundButton bGoA = MakeBtn("动作工坊 ›", false, UiStyle.TonalBg, false, delegate { SetStudioSubIndex(2); SetPageIndex(5); }, "导入 GIF / PNG 序列制作自己的小猫动作，绑定快捷键或配音");
        cm.Card.Controls.Add(bPlayQ); cm.Card.Controls.Add(bGoA);
        cm.Rows.Add(delegate(int x, int y, int w)
        {
            dd.Visible = true; bPlayQ.Visible = true; bGoA.Visible = true;
            int w1 = S(104), w2 = S(112), gap = S(10);
            int rem = Math.Max(80, w - w1 - w2 - gap * 2);
            dd.SetBounds(x, y, rem, S(32));
            bPlayQ.SetBounds(x + rem + gap, y, w1, S(32));
            bGoA.SetBounds(x + rem + gap + w1 + gap, y, w2, S(32));
            return S(32);
        });
        return cm;
    }

    private string lastQuickControlsSig = "";
    private int cbCustomCursorPickItemCountSafe() { return cbCustomCursorPick != null ? cbCustomCursorPick.Items.Count : -1; }
    private void RefreshStudioQuickControls()
    {
        if (cbQuickModelPick == null || cbQuickCustomActPick == null || segDotStyle == null) return;
        string sig = CustomAssetStore.ChangeStamp + "|" + app.activeModelId + "|" + app.dotStyle + "|" + app.customCursorId + "|" + cbQuickModelPick.Items.Count + "|" + cbCustomCursorPickItemCountSafe();
        if (sig == lastQuickControlsSig) return;
        lastQuickControlsSig = sig;
        studioQuickRefreshing = true;
        bool oldSync = syncing;
        syncing = true;
        try
        {
            // Quick model dropdown
            quickModelIdOrder.Clear();
            cbQuickModelPick.Items.Clear();
            cbQuickModelPick.Items.Add("默认内置猫（无外观包）");
            int selM = 0;
            foreach (CustomModelItem m in CustomAssetStore.Instance.GetModels())
            {
                quickModelIdOrder.Add(m.Id);
                cbQuickModelPick.Items.Add(m.Name + "（" + CoatCnName(m.BaseCoat) + "底）");
                if (m.Id == app.activeModelId) selM = cbQuickModelPick.Items.Count - 1;
            }
            cbQuickModelPick.SelectedIndex = selM;

            // Quick action dropdown
            quickActionIdOrder.Clear();
            cbQuickCustomActPick.Items.Clear();
            int selA = 0;
            foreach (CustomActionItem a in CustomAssetStore.Instance.GetCustomActions())
            {
                if (!a.Enabled) continue;
                quickActionIdOrder.Add(a.Id);
                cbQuickCustomActPick.Items.Add(a.Title + "（" + (a.Mode == "override" ? "覆写" : "新") + "）");
            }
            if (cbQuickCustomActPick.Items.Count == 0) cbQuickCustomActPick.Items.Add("尚未导入自定义动作（点右侧去工坊）");
            cbQuickCustomActPick.SelectedIndex = Math.Min(selA, cbQuickCustomActPick.Items.Count - 1);
        }
        finally { syncing = oldSync; studioQuickRefreshing = false; }

        SyncCursorStyleSeg();
        SyncCustomCursorPickDropdown();
    }

    // Helpers used by the System Cursor card in SettingsForm.cs
    private void SyncCursorStyleSeg()
    {
        if (segDotStyle == null) return;
        bool oldSync = syncing;
        syncing = true;
        try { segDotStyle.SelectedIndex = app.dotStyle == "paw" ? 0 : (app.dotStyle == "dot" ? 1 : 2); }
        finally { syncing = oldSync; }
    }

    private readonly List<string> cursorPickIdOrder = new List<string>();
    private void SyncCustomCursorPickDropdown()
    {
        if (cbCustomCursorPick == null) return;
        cursorPickIdOrder.Clear();
        bool oldSync = syncing;
        syncing = true;
        try
        {
            cbCustomCursorPick.Items.Clear();
            int sel = 0;
            List<CursorItem> all = CustomAssetStore.Instance.GetCursors();
            foreach (CursorItem ci in all)
            {
                cursorPickIdOrder.Add(ci.Id);
                cbCustomCursorPick.Items.Add(ci.Name);
                if (ci.Id == app.customCursorId) sel = cursorPickIdOrder.Count - 1;
            }
            if (cursorPickIdOrder.Count == 0) cbCustomCursorPick.Items.Add("（还没有自定义光标，点右侧去工坊导入）");
            cbCustomCursorPick.SelectedIndex = sel;
        }
        finally { syncing = oldSync; }
    }

    private string PickCustomCursorIdByIndex(int idx)
    {
        if (idx >= 0 && idx < cursorPickIdOrder.Count) return cursorPickIdOrder[idx];
        return null;
    }

    private void HideSwatchSet(ColorSwatch[] sw, Label lblSwTitle, RoundButton bCustom, Label lblDs, Label vds, NiceSlider ds)
    {
        lblSwTitle.Visible = false; lblSwTitle.SetBounds(0, 0, 0, 0);
        for (int i = 0; i < sw.Length; i++) { sw[i].Visible = false; sw[i].SetBounds(0, 0, 0, 0); }
        bCustom.Visible = false; bCustom.SetBounds(0, 0, 0, 0);
        lblDs.Visible = false; lblDs.SetBounds(0, 0, 0, 0);
        vds.Visible = false; vds.SetBounds(0, 0, 0, 0);
        ds.Visible = false; ds.SetBounds(0, 0, 0, 0);
    }

    private void SetCustomCursorWidgetsVisible(NotePanel note, ModernDropdown dd, RoundButton btn, bool vis, int x, int y, int w)
    {
        if (!vis) { HideC(note, dd, btn); return; }
        note.Visible = true; note.SetBounds(x, y, w, S(24));
        dd.Visible = true; dd.SetBounds(x, y + S(30), Math.Max(80, w - S(92)), S(32));
        btn.Visible = true; btn.SetBounds(x + w - S(82), y + S(30), S(82), S(32));
    }

    private void HideCustomCursorWidgetsOnly(NotePanel note, ModernDropdown dd, RoundButton btn) { HideC(note, dd, btn); }

    // =====================================================================
    // Unified studio refresh (list snapshots only; zero disk IO in layout)
    // =====================================================================
    private void RefreshAllStudioData() { RefreshStudioListsOnly(); RefreshStudioQuickControls(); }

    internal void RefreshFromStudioChange()
    {
        RefreshAllStudioData();
        RefreshControlsLight();
    }

    private void RefreshStudioRelayoutOnly() { PerformFullRelayout(); }

    private void RefreshStudioListsOnly()
    {
        CustomAssetStore store = CustomAssetStore.Instance;

        // Cursors
        if (curListPanel != null && !curListPanel.IsDisposed)
        {
            curListPanel.Rows.Clear();
            curListPanel.ClearIcons();
            curListPanel.ActiveBadges.Clear();
            List<CursorItem> all = store.GetCursors();
            for (int i = 0; i < all.Count; i++)
            {
                CursorItem ci = all[i];
                bool cur = (app.dotStyle == "custom" && app.customCursorId == ci.Id);
                curListPanel.Rows.Add(new string[] { ci.Name, ci.Width + "×" + ci.Height + " px · 热点 (" + ci.HotX + "," + ci.HotY + ")" + (string.IsNullOrEmpty(ci.PressRel) ? "" : " · 含按下态"), cur ? "使用中" : "双击应用" });
                if (cur) curListPanel.ActiveBadges.Add(i);
                try { Image th = store.RenderCursorPreview(ci.Id); if (th != null) curListPanel.Icons[i] = th; } catch { }
            }
            int selIdx = -1;
            string sid = SelectedCursorIdOrFirst();
            for (int i = 0; i < all.Count; i++) if (all[i].Id == sid) selIdx = i;
            curListPanel.SelectedIndex = selIdx;
            curListPanel.Invalidate();
            SyncCursorHotspotSliders();
        }

        // Sounds
        if (sndListPanel != null && !sndListPanel.IsDisposed)
        {
            sndListPanel.Rows.Clear();
            List<SoundSlotInfo> slots = store.GetAllSoundSlots();
            string selKey = selectedSoundSlotKey;
            int sIdx = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                SoundSlotInfo s = slots[i];
                string nm = s.SlotKey;
                foreach (CustomAssetStore.SlotDef sd in CustomAssetStore.SlotDefs) if (sd.Key == s.SlotKey) nm = sd.Name;
                string st = string.IsNullOrEmpty(s.CustomRel) ? "原版默认声音" :
                    ("自定义：" + s.OrigName + (s.DurationMs > 0 ? " · " + (s.DurationMs / 1000.0).ToString("0.0") + "s" : "") + " · 音量 " + s.VolumePct + "%");
                sndListPanel.Rows.Add(new string[] { nm, st, string.IsNullOrEmpty(s.CustomRel) ? "原版" : "已自定义" });
                if (!string.IsNullOrEmpty(s.CustomRel)) sndListPanel.ActiveBadges.Add(i);
                if (s.SlotKey == selKey) sIdx = i;
            }
            sndListPanel.SelectedIndex = sIdx;
            sndListPanel.Invalidate();
            SyncSoundVolSlider();
        }

        // Actions
        if (actListPanel != null && !actListPanel.IsDisposed)
        {
            actListPanel.Rows.Clear();
            actListPanel.ActiveBadges.Clear();
            actListPanel.EnabledRows.Clear();
            List<CustomActionItem> acts = store.GetCustomActions();
            int selIdx = -1;
            if (string.IsNullOrEmpty(selectedActionId) && acts.Count > 0) selectedActionId = acts[0].Id;
            for (int i = 0; i < acts.Count; i++)
            {
                CustomActionItem a = acts[i];
                string modeTxt = a.Mode == "override" ? ("覆写内置「" + ClipCnName(a.TargetClip) + "」") : "新增动作";
                string hk = a.TriggerHotkey != 0 ? CustomAssetStore.DescribeHotkey(a.TriggerHotkey) : "无快捷键";
                string mc = a.TriggerClick == "middle" ? "中键" : (a.TriggerClick == "doublecat" ? "双击猫身" : "");
                string badge = !a.Enabled ? "已停用" : (hk != "无快捷键" ? hk : (mc.Length > 0 ? mc : "双击点播"));
                string sub = modeTxt + " · " + a.Count + "帧 · " + a.Duration.ToString("0.00") + "s" + (string.IsNullOrEmpty(a.SoundRel) ? "" : " · 专属音");
                actListPanel.Rows.Add(new string[] { a.Title, sub, badge });
                if (a.Enabled) actListPanel.EnabledRows.Add(i);
                if (a.InRandomPool) actListPanel.ActiveBadges.Add(i);
                if (a.Id == selectedActionId) selIdx = i;
            }
            actListPanel.SelectedIndex = selIdx;
            actListPanel.Invalidate();
            SyncActionTriggerControls();
        }

        // Models
        if (modelListPanel != null && !modelListPanel.IsDisposed)
        {
            modelListPanel.Rows.Clear();
            modelListPanel.ActiveBadges.Clear();
            List<CustomModelItem> models = store.GetModels();
            if (string.IsNullOrEmpty(selectedModelId) && models.Count > 0) selectedModelId = models[0].Id;
            int selIdx = -1;
            for (int i = 0; i < models.Count; i++)
            {
                CustomModelItem m = models[i];
                int customCnt = 0;
                foreach (ModelEntryItem e in m.Entries) if (e.HasCustomFrames) customCnt++;
                bool isAct = (app.activeModelId == m.Id);
                modelListPanel.Rows.Add(new string[] { m.Name, "基础毛色：" + CoatCnName(m.BaseCoat) + " · 已自定义 " + customCnt + " 个动作", isAct ? "启用中" : "外观包" });
                if (isAct) modelListPanel.ActiveBadges.Add(i);
                if (m.Id == selectedModelId) selIdx = i;
            }
            modelListPanel.SelectedIndex = selIdx;
            modelListPanel.Invalidate();
            RefreshModelClipStateNote();
        }

        // Dynamic storage mode notes in Sound workshop
        foreach (Control c in studioSubPanels[1].Controls)
        {
            ModernCard mc = c as ModernCard;
            if (mc == null) continue;
            foreach (Control subC in mc.Controls)
            {
                NotePanel np = subC as NotePanel;
                if (np != null && np.Tag as string == "dynamic_storage_text")
                    np.Text = "不导入时使用原版声音。支持 WAV / MP3（建议 5 秒内） · 当前存储：" + store.StorageModeText;
            }
        }

        if (built) PerformFullRelayout();
    }

    private static string ClipCnName(string clip)
    {
        for (int i = 0; i < TargetClipsPool.Length; i++) if (TargetClipsPool[i] == clip) return TargetClipNames[i];
        return clip;
    }

    private string GetStudioDynamicSearchText(CardModel cm)
    {
        if (cm == null || cm.StudioSubIndex < 0) return "";
        StringBuilder sb = new StringBuilder();
        CustomAssetStore store = CustomAssetStore.Instance;
        switch (cm.StudioSubIndex)
        {
            case 0:
                sb.Append("导入光标 自定义光标 热点 按下态 光标预览 猫爪 圆点  ");
                foreach (CursorItem ci in store.GetCursors()) sb.Append(ci.Name).Append(' ');
                break;
            case 1:
                sb.Append("配音 自定义配音 WAV MP3 音量 ");
                foreach (CustomAssetStore.SlotDef sd in CustomAssetStore.SlotDefs) sb.Append(sd.Name).Append(' ').Append(sd.Desc).Append(' ');
                break;
            case 2:
                sb.Append("自定义动作 导入 GIF PNG 序列帧 快捷键 随机池 专属音 动作包 ");
                foreach (CustomActionItem a in store.GetCustomActions()) sb.Append(a.Title).Append(' ').Append(ClipCnName(a.TargetClip)).Append(' ');
                break;
            case 3:
                sb.Append("外观包 皮肤包 模型包 ZIP 基础毛色 ");
                foreach (CustomModelItem m in store.GetModels()) sb.Append(m.Name).Append(' ');
                break;
        }
        return sb.ToString();
    }

    internal void TestSwitchStudioSub(int sub) { SetStudioSubIndex(sub); }
    internal void TestSetHeaderLayoutForShot() { PerformFullRelayout(); }
}
