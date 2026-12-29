using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Standalone guidebook window: sidebar chapters + responsive wrapped topic cards.
// Opened from the top-right "使用指南" button or any card's "指南 ›" link in SettingsForm.
internal class GuideForm : Form
{
    internal static GuideForm CurrentInstance;

    private sealed class Topic
    {
        public string Head, Body;
        public Topic(string h, string b) { Head = h; Body = b; }
    }
    private sealed class Chapter
    {
        public string Nav, Title, Sub;
        public List<Topic> Topics = new List<Topic>();
        public Chapter(string nav, string title, string sub) { Nav = nav; Title = title; Sub = sub; }
    }

    private sealed class TopicCard : Panel
    {
        public string Heading = "";
        public string Body = "";
        public int LogicalPadX = 24;
        public float DpiScale = 1f;

        public TopicCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(245, 246, 248);
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
        }

        private Font HeadFont { get { return new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point); } }
        private Font BodyFont { get { return new Font("Microsoft YaHei UI", 8.8f, FontStyle.Regular, GraphicsUnit.Point); } }

        public int ComputeHeight(int width)
        {
            int padX = (int)Math.Round(LogicalPadX * DpiScale);
            int innerW = Math.Max(80, width - 2 * padX);
            using (Font hf = HeadFont) using (Font bf = BodyFont)
            {
                Size hs = TextRenderer.MeasureText(Heading, hf, new Size(innerW, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                Size bs = TextRenderer.MeasureText(Body, bf, new Size(innerW, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                int top = (int)Math.Round(18 * DpiScale);
                int gap = (int)Math.Round(10 * DpiScale);
                return top + hs.Height + gap + bs.Height + (int)Math.Round(20 * DpiScale);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Brush bb = new SolidBrush(Parent != null ? Parent.BackColor : BackColor)) g.FillRectangle(bb, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 2, Height - 2);
            using (GraphicsPath gp = UiStyle.RoundPath(r, 14))
            {
                using (SolidBrush wb = new SolidBrush(Color.White)) g.FillPath(wb, gp);
                using (Pen p = new Pen(UiStyle.Line, 1f)) g.DrawPath(p, gp);
            }
            int padX = (int)Math.Round(LogicalPadX * DpiScale);
            int innerW = Math.Max(80, Width - 2 * padX);
            int top = (int)Math.Round(18 * DpiScale);
            using (Font hf = HeadFont) using (Font bf = BodyFont)
            {
                Size hs = TextRenderer.MeasureText(Heading, hf, new Size(innerW, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                TextRenderer.DrawText(g, Heading, hf, new Rectangle(padX, top, innerW, hs.Height), UiStyle.Ink, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                int by = top + hs.Height + (int)Math.Round(10 * DpiScale);
                TextRenderer.DrawText(g, Body, bf, new Rectangle(padX, by, innerW, Math.Max(10, Height - by - 10)), UiStyle.InkSoft, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
            }
        }
    }

    private static readonly string[] ChapterNavs = {
        "基础与快捷键", "动作系统详解", "毛线球与多屏", "抓起与拖拽", "皮肤与传送门", "宠物与生物钟", "排错与致谢"
    };

    private static List<Chapter> BuildChapters()
    {
        List<Chapter> list = new List<Chapter>();

        Chapter c0 = new Chapter("基础与快捷键", "基础操作与快捷键", "所有设置实时生效并自动保存，无需重启。");
        c0.Topics.Add(new Topic("三种操控方式速记", "1. 日常跟手：小猫平时追着光标走，离得越远跑得越快；鼠标静止时依次坐下、趴下、打瞌睡。\n2. 放毛线球：按住 Ctrl+Shift 点一下左键，毛线球落在点击位置，小猫自己走过去坐下玩。\n3. 抓猫拖拽：鼠标移到小猫头上按住左键拖走（前提是在「拖拽」页开启了拖拽功能）。"));
        c0.Topics.Add(new Topic("键盘快捷键一览", "• Ctrl+Shift + 左键：在点击位置放毛线球；已在玩耍时再次按可换位置（优先级高于抓猫拖拽）。\n• 左键点击毛线球本身：收回毛线球，小猫喵一声后恢复跟手。\n• 左键点击小猫身体：正常穿透不收回毛线球，鼠标完全自由使用。\n• Ctrl+Alt+C：隐藏小猫并恢复系统默认鼠标箭头；再按一次还原。\n• 设置面板打开时按 Esc：关闭设置面板。"));
        c0.Topics.Add(new Topic("手感三参数怎么调", "• 最大速度：追赶光标的极速上限。觉得“跑太急”就调低，觉得“跟不上”就调高。\n• 跟手灵敏度：数值越大越紧贴光标、反应越快；越小越慵懒松弛。\n• 加减速柔和：控制起步和刹车的惯性曲线，调大更丝滑，调小更干脆。\n不会调时直接点「手感」页顶部的三组预设即可。"));
        c0.Topics.Add(new Topic("打字躲避与托盘菜单", "开启「打字自动躲开」后，检测到键盘输入时小猫会平走到离光标较远的屏幕底角自娱自乐；点击鼠标或停打约 3.2 秒平滑返回。左键单击系统托盘里的小猫图标直接打开设置面板；右键托盘图标弹出快捷菜单，可快速换肤、开关功能或退出（开启宠物功能时也可喂猫）。"));
        list.Add(c0);

        Chapter c1 = new Chapter("动作系统详解", "动作习惯与动作库", "全部动作使用原版骨骼与平滑曲面渲染，画风与原版一致。");
        c1.Topics.Add(new Topic("待机节奏与随机卖萌", "鼠标静止后小猫按「站立 → 坐下（待机坐下秒数）→ 趴下（坐下躺下秒数）→ 睡觉（开启打瞌睡）」自然过渡。开启随机卖萌后，空闲时按「卖萌间隔」从开启的动作池中抽一个动作；动作速度倍率控制拍爪、喵叫、呼吸的播放快慢。"));
        c1.Topics.Add(new Topic("九项新动作与触发方式", "1. 挠挠头：前爪或后爪挠耳后，支持「随机 / 前爪 / 后爪」三种方式，模拟真猫两种都会的行为。\n2. 远跳找你：当小猫离光标超过「远跳距离」且随机命中「远跳概率」时，原地蓄力起跳，落点在光标附近带随机偏移，落地缓冲后慢走靠近。\n3. 咕噜转圈：原地开心转一圈，摸头互动时也有概率触发。\n4. 扭屁股：先扭胯蓄力再飞扑拍球，与毛线球互动联动。\n5. 舔爪洗脸：低头舔前爪洗脸理毛，干饭结束后有概率自动接洗脸。\n6. 面包猫：长时间揣手手蹲坐，鼠标静止且坐着超过「面包猫等待」秒数时触发。\n7. 转晕摔倒：保留原版经典眩晕摔倒动作。\n8. 哈欠懒腰：睡醒或打哈欠时舒展懒腰，与自然睡醒动作衔接。\n9. 兔子蹬：抱球或抱爪连续蹬腿，陪玩时与毛线球弹跳联动。"));
        c1.Topics.Add(new Topic("开关的含义：随机池与玩法联动", "动作库卡片右上角的开关同时控制两件事：① 是否进入空闲随机卖萌池；② 是否允许对应的场景联动触发（例如关掉「扭屁股」后，玩毛线球时也不会扭屁股扑击）。卡片上的「预览」在右侧舞台试看，「桌面演示」让桌面上的小猫立刻演一次。"));
        list.Add(c1);

        Chapter c2 = new Chapter("毛线球与多屏", "毛线球与多显示器", "为什么改用了 Ctrl+Shift+左键，以及多屏不同缩放下的落点原理。");
        c2.Topics.Add(new Topic("玩法规则", "• 在目标位置按住 Ctrl+Shift 点左键：毛线球直接出现在鼠标点击处，小猫自己走过去坐下玩，不再把点击点强行往下偏移。\n• 玩耍途中换位置：在别处再按一次 Ctrl+Shift+左键即可把球挪过去。\n• 收回：左键点毛线球本身，播放 1.15 秒喵叫回应后恢复跟手；点猫身或别处不会误收回。"));
        c2.Topics.Add(new Topic("多显示器与不同 DPI 缩放", "落点换算统一按物理屏幕像素（Win32 GetCursorPos 坐标系）计算，兼容「主屏 150% + 副屏 100%」这类混合缩放，鼠标点在哪里球就落在哪里。小猫窗口位置同样使用屏幕绝对像素定位，跨屏移动不会跑偏或跳屏。"));
        c2.Topics.Add(new Topic("为什么有时钩子不响应", "当鼠标正停留在以「管理员身份运行」的程序窗口上时，Windows 会拦截普通权限进程的鼠标低级钩子（UIPI 隔离机制），这是系统安全策略。解决办法：右键 CatCursorPet.exe「以管理员身份运行」。本程序安装默认在 %LOCALAPPDATA%\\CatCursorPet，不需要管理员权限即可安装使用。"));
        list.Add(c2);

        Chapter c3 = new Chapter("抓起与拖拽", "抓起小猫与松手行为", "鼠标放到小猫头上即可像拎猫一样拖走。");
        c3.Topics.Add(new Topic("怎么拎起它", "开启「按住猫头拖拽」后，鼠标移到猫头区域光标会变成手型（不画虚线圆圈，不挡视线），按住左键即可拎起。拎起时小猫播放被拎起动作并随拖动速度自然摆动（幅度由「摇晃幅度」控制）。只是轻点一下头而不拖动，小猫会喵一声回应。"));
        c3.Topics.Add(new Topic("三种「松手后行为」", "• 歇一会儿再追鼠标（推荐）：落地后原地坐一会儿（时长由「停留时间」滑块控制）再去追光标。\n• 立即追上鼠标：松手落地缓冲后马上起身追光标。\n• 原地留守：松手后待在原地看光标，只有光标走远后才起身回来。\n提示：按住 Ctrl+Shift 点左键永远优先放毛线球，不会误触发抓猫。"));
        list.Add(c3);

        Chapter c4 = new Chapter("皮肤与传送门", "皮肤切换与传送门彩蛋", "换皮肤不再只是换颜色：让另一只猫从传送门走出来。");
        c4.Topics.Add(new Topic("传送门换肤完整流程（约 4.5 秒）", "1. 传送门开启：漩涡光门在小猫右侧展开，旧猫退后几步好奇张望。\n2. 新猫登场：新花色的小猫从门里走出来，绕到旧猫面前。\n3. 双猫打架彩蛋：两只猫互扇巴掌、扭成一团追逐，头顶交替冒出「老吴老吴老吴」的对话气泡并发出左右声道的猫叫对骂音效，最后两猫打晕坐下头顶转金星。\n4. 旧猫离开：旧猫沿弧线绕到传送门里消失，光门缩小关闭，新猫留在桌面正式上岗。"));
        c4.Topics.Add(new Topic("「老吴」音效来源与听感", "猫叫素材取自原版 Cat Cursor 内嵌的真实猫叫采样，经 PSOLA 基音重排剪出「老—吴——」「老吴！」等长短音节，配合原站拍爪声合成双声道打架声景（左声道偏旧猫、右声道偏新猫），另有合成的开门/关门传送门音效。灵感来自试用同学的建议，由 Bitan Paul 原版音频素材二次剪辑制作。"));
        c4.Topics.Add(new Topic("开关、排队与静音", "• 关闭「传送门出场」：换肤恢复为直接换色，立即生效；如果正演到一半关闭，会立刻提交目标花色干净收尾。\n• 关闭「老吴音效」：保留完整视觉演出但静音播放（也可以留着音效看默剧）。\n• 演出中连续点皮肤：点另一只新花色会自动排队，当前这场演完自动接演下一场，不会闪烁打架。\n• 想手动听一声：「外观」页有「试听老吴」按钮，不影响桌面小猫状态。"));
        list.Add(c4);

        Chapter c5 = new Chapter("宠物与生物钟", "电子宠物与生物钟系统", "默认开启宠物养成；也可一键关闭变回纯小猫光标。");
        c5.Topics.Add(new Topic("宠物功能总开关（只要光标就关掉）", "在「电子宠物」页最顶部的「宠物功能」卡，开关「启用宠物功能」（默认开启）。\n• 开启时：包含饱腹度/精力值/心情值/经验等级养成、生物钟作息、自动干饭午睡、桌面脚下状态小牌和右键菜单「立即喂小猫一顿」。\n• 关闭后（纯光标模式）：保留小猫跟手、拍爪、伸懒腰喵叫卖萌、毛线球、拖拽、传送门换肤和打字躲开；不再消耗饱腹/精力、不再按作息自动吃饭睡觉、不显示状态小牌，右键菜单里的喂食项也会隐藏。\n• 进度原样保留：关闭时当前等级和各项数值冻结保存，关闭期间不累积离线饥饿（不会因为关了一个星期再打开就被饿瘦）；重新打开开关接着原来的进度继续养。\n• 面板联动：关闭时「电子宠物」页的作息、模拟时钟、喂食等子选项临时置灰防误点；右侧切到「宠物」预览会显示纯光标预览。"));
        c5.Topics.Add(new Topic("两种界面风格切换", "「电子宠物」页顶部的「苹果高级风 / 经典游戏风」切换的是桌面小猫脚下的状态小牌与预览卡状态条外观：苹果风是半透明毛玻璃圆角胶囊配柔和细进度条；经典风是复古游戏机像素边框面板。状态小牌可通过「状态小牌」开关显示或隐藏。"));
        c5.Topics.Add(new Topic("一天作息时间表", "• 标准作息（07:00–23:00）：07:00 睡醒伸懒腰，07:30 早餐；12:30–12:55 午餐，13:45 左右午睡；23:00 后犯困准备入睡。\n• 夜猫子作息（10:00–次日02:00）：适合晚睡晚起的同学，凌晨 2 点才正式睡觉。\n• 自定义时间：直接拖动「起床时间 / 睡觉时间」，睡觉时间的 24 点代表午夜 0 点，25 点代表凌晨 1 点。"));
        c5.Topics.Add(new Topic("模拟时钟与四维养成", "想立刻看效果又不想等真实时间？在「模拟时钟试玩」里点早餐 / 午餐 / 午睡 / 夜晚快捷按钮，或打开「使用模拟时钟」后拖动模拟时间滑块。关闭模拟时钟立即回到真实电脑时间。\n养成四维：饱腹度、精力值、心情值随时间与活动自然消耗或恢复；按时吃饭、摸头、逗球都会涨经验升级。软件关闭期间也会按流逝时间做离线衰减，回来后记得喂它。"));
        list.Add(c5);

        Chapter c6 = new Chapter("排错与致谢", "常见问题、卸载与创意来源", "遇到问题先看这里；本项目尊重并明确标注原版创意与作者。");
        c6.Topics.Add(new Topic("鼠标箭头没恢复 / 小猫不见了", "• 正常退出小猫会自动恢复系统默认箭头。如果是进程被任务管理器强制结束导致箭头还是小圆点，双击安装目录或桌面小猫目录里的「恢复默认鼠标.cmd」即可立刻恢复。\n• 小猫找不到时按 Ctrl+Alt+C 切换显隐，或看系统托盘的猫图标（可能在托盘折叠菜单里）。"));
        c6.Topics.Add(new Topic("安装位置与卸载", "安装包（CatCursor_Setup.exe）默认安装到 %LOCALAPPDATA%\\CatCursorPet（当前用户目录，无需管理员），会在开始菜单和控制面板「卸载程序」里注册。卸载时卸载器会自动先还原系统鼠标箭头、关闭小猫，再清理文件与目录。"));
        c6.Topics.Add(new Topic("性能与文件说明", "小猫渲染采用分层序列帧缓存与按需加载，换肤时会清理旧皮肤位图缓存；传送门彩蛋使用独立的临时帧缓存并在演出结束立即释放，不与日常帧缓存互相干扰。桌面播放的音效使用常驻 SoundPlayer 预加载 WAV 流，避免 GC 回收导致播到一半断音。日志仅在指定测试参数运行时写入。"));
        c6.Topics.Add(new Topic("创意来源与开源说明", "• 原版创意、美术角色、骨骼动作与猫叫音效来源：Cat Cursor，原作者 Bitan Paul。本项目是对其网页版小猫光标的 Windows 桌面端复刻与扩展。\n• 桌面端扩展内容（拖拽物理、萌宠动作扩充、生物钟养成、传送门彩蛋、设置面板）在原作启发下独立实现。\n• 项目仓库：github.com/akkomylove/cat-cursor-pet（公开仓库，后续更新在 develop 与各 feat 分支上迭代）。"));
        list.Add(c6);
        return list;
    }

    private readonly List<Chapter> chapters = BuildChapters();
    private readonly List<TopicCard> topicCards = new List<TopicCard>();
    private Panel sidebar, contentPanel, headerRight;
    private Label lblBrand, lblBrandSub, lblChapTitle, lblChapSub, lblCreditBottom;
    private RoundButton[] navBtns;
    private int currentChapter = 0;
    private float dpiScale = 1f;

    public GuideForm(int initialSection)
    {
        CurrentInstance = this;
        AutoScaleMode = AutoScaleMode.None;
        using (Graphics dg = CreateGraphics()) dpiScale = Math.Max(0.75f, dg.DpiX / 96f);
        Text = "Cat Cursor 使用指南";
        BackColor = Color.FromArgb(245, 246, 248);
        Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;

        Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
        MinimumSize = new Size(Math.Max(760, Math.Min(860, (int)(wa.Width * 0.88))), Math.Max(480, Math.Min(560, (int)(wa.Height * 0.84))));
        Width = Math.Max(MinimumSize.Width, Math.Min(980, wa.Width - 60));
        Height = Math.Max(MinimumSize.Height, Math.Min(680, wa.Height - 30));

        sidebar = new Panel();
        sidebar.BackColor = Color.White;
        Controls.Add(sidebar);

        lblBrand = MakeLabel(sidebar, "使用指南", new Font("Microsoft YaHei UI", 13f, FontStyle.Bold), UiStyle.Ink, 0, 0, 180, 30, ContentAlignment.MiddleLeft);
        lblBrandSub = MakeLabel(sidebar, "操作、彩蛋与联动详解", new Font("Microsoft YaHei UI", 8f), UiStyle.Muted, 0, 0, 180, 24, ContentAlignment.MiddleLeft);

        navBtns = new RoundButton[ChapterNavs.Length];
        for (int i = 0; i < ChapterNavs.Length; i++)
        {
            RoundButton b = new RoundButton();
            b.Text = ChapterNavs[i];
            b.Font = new Font("Microsoft YaHei UI", 9f, i == initialSection ? FontStyle.Bold : FontStyle.Regular);
            b.PillShape = true;
            b.CustomBack = UiStyle.AccentSoft;
            int idx = i;
            b.Click += delegate { SelectChapter(idx); };
            sidebar.Controls.Add(b);
            navBtns[i] = b;
        }
        lblCreditBottom = MakeLabel(sidebar, "灵感来源：Bitan Paul\n原版项目：Cat Cursor", new Font("Microsoft YaHei UI", 7.5f), UiStyle.Muted, 0, 0, 180, 48, ContentAlignment.MiddleLeft);

        headerRight = new Panel();
        headerRight.BackColor = Color.FromArgb(245, 246, 248);
        Controls.Add(headerRight);
        lblChapTitle = MakeLabel(headerRight, "", new Font("Microsoft YaHei UI", 14f, FontStyle.Bold), UiStyle.Ink, 0, 0, 500, 34, ContentAlignment.MiddleLeft);
        lblChapSub = MakeLabel(headerRight, "", new Font("Microsoft YaHei UI", 9f), UiStyle.Muted, 0, 0, 600, 26, ContentAlignment.MiddleLeft);
        lblChapSub.AutoEllipsis = true;
        sidebar.AutoScroll = true;

        contentPanel = new Panel();
        contentPanel.BackColor = Color.FromArgb(245, 246, 248);
        contentPanel.AutoScroll = true;
        contentPanel.AutoScrollMargin = new Size(0, 24);
        Controls.Add(contentPanel);

        SelectChapter(initialSection >= 0 && initialSection < chapters.Count ? initialSection : 0);
        LayoutGuide();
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

    public void SelectChapter(int idx)
    {
        if (idx < 0 || idx >= chapters.Count) return;
        currentChapter = idx;
        Chapter ch = chapters[idx];
        lblChapTitle.Text = ch.Title;
        lblChapSub.Text = ch.Sub;

        for (int i = 0; i < navBtns.Length; i++)
        {
            navBtns[i].ActiveStyle = (i == idx);
            navBtns[i].Font = new Font("Microsoft YaHei UI", 9f, i == idx ? FontStyle.Bold : FontStyle.Regular);
            navBtns[i].CustomBack = (i == idx) ? UiStyle.AccentSoft : Color.White;
            navBtns[i].Invalidate();
        }

        foreach (TopicCard tc in topicCards)
        {
            contentPanel.Controls.Remove(tc);
            tc.Dispose();
        }
        topicCards.Clear();
        foreach (Topic t in ch.Topics)
        {
            TopicCard card = new TopicCard();
            card.Heading = t.Head;
            card.Body = t.Body;
            card.DpiScale = dpiScale;
            contentPanel.Controls.Add(card);
            topicCards.Add(card);
        }
        contentPanel.VerticalScroll.Value = 0;
        LayoutGuide();
    }

    private void LayoutGuide()
    {
        if (sidebar == null || IsDisposed) return;
        int cw = ClientSize.Width, ch = ClientSize.Height;
        int sbW = 220;
        sidebar.SetBounds(0, 0, sbW, ch);
        lblBrand.SetBounds(20, 18, sbW - 36, 32);
        lblBrandSub.SetBounds(20, 52, sbW - 36, 24);
        int by = 92;
        int bh = 34, gap = 6;
        for (int i = 0; i < navBtns.Length; i++)
        {
            navBtns[i].SetBounds(14, by, sbW - 32, bh);
            by += bh + gap;
        }
        int creditY = by + 10;
        lblCreditBottom.SetBounds(20, creditY, sbW - 36, 52);
        sidebar.AutoScrollMinSize = new Size(0, creditY + 60);

        headerRight.SetBounds(sbW, 0, cw - sbW, 96);
        lblChapTitle.SetBounds(24, 14, Math.Max(80, headerRight.Width - 48), 34);
        lblChapSub.SetBounds(24, 50, Math.Max(80, headerRight.Width - 48), 26);

        contentPanel.SetBounds(sbW, headerRight.Height, cw - sbW, Math.Max(100, ch - headerRight.Height));
        int padX = 26;
        int innerW = Math.Max(120, contentPanel.ClientSize.Width - 2 * padX);
        int cy = 18, vgap = 14;
        foreach (TopicCard tc in topicCards)
        {
            int th = tc.ComputeHeight(innerW - 2);
            tc.SetBounds(padX, cy, innerW - 2, th);
            cy += th + vgap;
        }
        contentPanel.AutoScrollMinSize = new Size(0, cy + 16);
        foreach (TopicCard tc in topicCards) tc.Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutGuide();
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
            float ns = Math.Max(0.75f, dpi / 96f);
            if (Math.Abs(ns - dpiScale) > 0.01f) { dpiScale = ns; foreach (TopicCard tc in topicCards) tc.DpiScale = ns; LayoutGuide(); }
        }
        base.WndProc(ref m);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (ReferenceEquals(CurrentInstance, this)) CurrentInstance = null;
        base.OnFormClosed(e);
    }

    public static void ShowGuide(IWin32Window owner, int section)
    {
        GuideForm g = CurrentInstance;
        if (g == null || g.IsDisposed) g = new GuideForm(section);
        else g.SelectChapter(section);

        Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
        int gw = Math.Min(g.Width, wa.Width - 20);
        int gh = Math.Min(g.Height, wa.Height - 20);
        if (g.Width != gw || g.Height != gh) g.Size = new Size(Math.Max(g.MinimumSize.Width, gw), Math.Max(g.MinimumSize.Height, gh));
        gw = g.Width; gh = g.Height;
        int cx = (wa.Left + (wa.Width - gw) / 2), cy = (wa.Top + (wa.Height - gh) / 2);
        Form of = owner as Form;
        if (of != null && of.Visible)
        {
            Rectangle ob = of.Bounds;
            cx = ob.Left + (ob.Width - gw) / 2;
            cy = ob.Top + (ob.Height - gh) / 2;
        }
        cx = Math.Max(wa.Left, Math.Min(cx, wa.Right - gw));
        cy = Math.Max(wa.Top, Math.Min(cy, wa.Bottom - gh));
        g.WindowState = FormWindowState.Normal;
        g.StartPosition = FormStartPosition.Manual;
        g.Location = new Point(cx, cy);
        if (!g.Visible) g.Show();
        g.Activate();
    }

    internal int TestTopicCardCount() { return topicCards.Count; }
}
