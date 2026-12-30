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

        Chapter c0 = new Chapter("基础与快捷键", "新手上手与快捷键", "第一次用先看这一页：1 分钟学会逗猫、放球、换皮肤和调设置，所有设置即时生效自动保存。");
        c0.Topics.Add(new Topic("新手 30 秒必看：先玩这 5 个", "1. 动一动鼠标、点左键：小猫会追着你的光标跑，点左键它抬爪拍一下；停下来它会坐下、趴下、打瞌睡。\n2. 放毛线球：按住 Ctrl + Shift 再点一下鼠标左键，原地变出一颗毛线球，小猫自己走过去玩！再按一次换位置；按住球拖动可以抛球；原地轻点一下球就收回。\n3. 换只猫玩玩：鼠标右键点屏幕右下角（系统托盘）的小猫图标，选「白猫 / 黑猫 / 橘猫」，会有传送门彩蛋——两只猫走出来打架喊「老吴」！\n4. 鼠标指针变猫爪：左键点托盘小猫图标（或按 Ctrl+F 搜「猫爪」）打开设置面板 → 左边「外观与光标」→「系统光标」→「猫爪光标」（默认就是猫爪，颜色自动跟猫走；喜欢小圆点也能一键切）。\n5. 想自己随便改：设置面板左边常驻 6 大分类（手感与互动 / 外观与光标 / 动作库 / 玩具与拖拽 / 电子宠物 / 自定义工坊），顶部有常驻搜索框（按 Ctrl+F 直达，支持「躲」「跟不上」「老吴」等口语词），每个开关改了马上在桌面生效，不用重启！"));
        c0.Topics.Add(new Topic("三种操控方式速记", "1. 日常跟手：小猫平时追着光标走，离得越远跑得越快；鼠标静止时依次坐下、趴下、打瞌睡（此时绝不触发抓头拖拽）。\n2. 放毛线球：按住 Ctrl+Shift 点一下左键，毛线球落在点击位置，小猫自己走过去坐下玩；按住毛线球拖动可以拖球、松手抛球。\n3. 抓猫拖拽：先放毛线球让小猫进入驻地玩耍，再把鼠标移到小猫整个头部（耳朵、头顶、脸颊都行），光标右侧冒出纯手掌小图标时按住左键立即拎起（轻点一下则摸头喵一声；可在「拖拽」门类关闭）。"));
        c0.Topics.Add(new Topic("键盘快捷键一览", "• Ctrl+Shift + 左键：在点击位置放毛线球；已在玩耍时再次按可换位置。\n• 按住毛线球左键拖动：拖着球逗猫，松手顺势抛出（不会退出玩耍）。\n• 原地单击毛线球：收回毛线球，小猫完整喵一声后恢复跟手。\n• 毛线球玩耍中按住猫头左键：抓头立即拎走（轻点不动则摸头喵一声；平时鼠标跟随时抓头完全不触发）。\n• 左键点击小猫身体：正常穿透不收回毛线球，鼠标完全自由使用。\n• Ctrl+Alt+C：隐藏小猫并恢复系统默认鼠标箭头；再按一次还原。\n• Ctrl+F：随时聚焦顶部搜索框，支持口语词与中文同义词模糊搜索，↑↓ 选结果、Enter 跳转并金色高亮定位。\n• 设置面板打开时按 Esc：正在搜索时收起搜索并清空关键词；未在搜索时关闭设置面板。"));
        c0.Topics.Add(new Topic("新面板：毛线球目录与实时画幕", "• 首屏上方是实时预览画幕，左侧常驻 6 大分类导航栏（1 手感与互动 / 2 外观与光标 / 3 动作库 / 4 玩具与拖拽 / 5 电子宠物 / 6 自定义工坊），左下角有搜索小贴士。\n• 点任意分类即可切换调节项；顶栏右侧可切换「动作 / 跟手 / 玩球 / 拖拽 / 宠物」5 种预览模式，旁边「桌面演示」在桌面演示一次。\n• 点左上角毛线球目录按钮可切换「纯预览画幕」模式（收起左侧列表与下方设置，只看小猫表演）；再点一次恢复。\n• 所有滑块、开关和下拉框改动都立即作用于桌面小猫并自动保存到 settings.txt（自定义工坊素材统一存于程序目录下 custom_library 文件夹与 SQLite 数据库 custom_library/catcursor.db），无需重启。"));
        c0.Topics.Add(new Topic("手感三参数怎么调", "• 最大速度：追赶光标的极速上限。觉得“跑太急”就调低，觉得“跟不上”就调高。\n• 跟手灵敏度：数值越大越紧贴光标、反应越快；越小越慵懒松弛。\n• 加减速柔和：控制起步和刹车的惯性曲线，调大更丝滑，调小更干脆。\n不会调时直接点「手感」页顶部的三组预设即可——选中的那一档会黑底白字高亮；如果之后手动拖动滑块偏离了预设参数，三档预设会一起取消高亮，表示当前是自定义手感（「外观」页的小猫尺寸三档预设也是同样规则）。"));
        c0.Topics.Add(new Topic("打字躲避与托盘菜单", "开启「打字自动躲开」后，检测到键盘输入时小猫会平走到离光标较远的屏幕底角自娱自乐；点击鼠标或停打约 3.2 秒平滑返回。左键单击系统托盘里的小猫图标直接打开设置面板；右键托盘图标弹出快捷菜单，可快速换肤、开关功能或退出（开启宠物功能时也可喂猫）。"));
        list.Add(c0);

        Chapter c1 = new Chapter("动作系统详解", "动作习惯与动作库", "全部动作使用原版骨骼与平滑曲面渲染，画风与原版一致。");
        c1.Topics.Add(new Topic("待机节奏与随机卖萌", "鼠标静止后小猫按「站立 → 坐下（待机坐下秒数）→ 趴下（坐下躺下秒数）→ 睡觉（开启打瞌睡）」自然过渡。开启随机卖萌后，空闲时按「卖萌间隔」从开启的动作池中抽一个动作；动作速度倍率控制拍爪、喵叫、呼吸的播放快慢。"));
        c1.Topics.Add(new Topic("九项新动作与触发方式", "1. 挠挠头：前爪或后爪挠耳后，支持「随机 / 前爪 / 后爪」三种方式，模拟真猫两种都会的行为。\n2. 远跳找你：当小猫离光标超过「远跳距离」且随机命中「远跳概率」时，原地蓄力起跳，落点在光标附近带随机偏移，落地缓冲后慢走靠近。\n3. 咕噜转圈：原地开心转一圈，摸头互动时也有概率触发。\n4. 扭屁股：先扭胯蓄力再飞扑拍球，与毛线球互动联动。\n5. 舔爪洗脸：低头舔前爪洗脸理毛，干饭结束后有概率自动接洗脸。\n6. 面包猫：长时间揣手手蹲坐，鼠标静止且坐着超过「面包猫等待」秒数时触发。\n7. 转晕摔倒：保留原版经典眩晕摔倒动作。\n8. 哈欠懒腰：睡醒或打哈欠时舒展懒腰，与自然睡醒动作衔接。\n9. 兔子蹬：抱球或抱爪连续蹬腿，陪玩时与毛线球弹跳联动。"));
        c1.Topics.Add(new Topic("开关的含义：随机池与玩法联动", "动作库卡片右上角的开关同时控制两件事：① 是否进入空闲随机卖萌池；② 是否允许对应的场景联动触发（例如关掉「扭屁股」后，玩毛线球时也不会扭屁股扑击）。卡片上的「预览」在右侧舞台试看，「桌面演示」让桌面上的小猫立刻演一次。"));
                c1.Topics.Add(new Topic("原版官网 11 动作（桌面端全收录）", "「原版动作」门类内置与原版官网底部一致的 11 动作横条（Move / Left click / Right click / Middle click / Drag yarn / Load / Scroll / Volume / Shake gently / Shake hard / Rest），点击任意一格即可在上方画幕与桌面同时演示：\n1. Move：跟手走跑；演示时小猫沿 8 字路线轻快跑动 4 秒。\n2. Left click / Right click / Middle click：左键拍左爪、右键拍右爪、中键双爪同拍（真实点击时均不拦截正常点击与右键菜单）。\n3. Drag yarn：毛线球玩耍演示（伸爪拍球、推球、自动收回）。\n4. Load：转向正脸播放 4.2 秒额前小圆环加载动画，结束自动回正。\n5. Scroll：滚轮触发翻滚（时长与原版一致 0.64 秒）；真实滚轮滚动鼠标同样触发且不影响网页滚动。\n6. Volume：调节 Windows 系统主音量时小猫喵叫并显示原版白底胶囊音量条 1.5 秒；点横条演示会按 25% 档位步进系统音量。\n7. Shake gently：快速轻晃鼠标触发开心转圈呼噜；Shake hard：快速猛甩鼠标触发原版眩晕摔倒与落地声。\n8. Rest：小猫躺下睡熟约 7 秒（Zzz）后自然醒来；日常长时间闲置也会自动打瞌睡。"));
        c1.Topics.Add(new Topic("原版触发开关与动作音效", "「原版动作」门类横条下方集中管理所有原版联动开关（默认全部开启）：\n• 动作音效：原版动作音效总开关（meow / mew / 拍爪 / 呼噜 / 翻滚 / 摔倒等 11 段原版音频）。关掉后桌面平时恢复安静，不影响「老吴」传送门彩蛋自己的开关。\n• 左键拍爪 / 右键拍爪 / 中键拍爪 / 滚轮翻滚 / 音量喵叫：分别控制对应鼠标或系统事件是否触发小猫动作。\n• 轻晃呼噜 / 猛晃摔倒：分别控制轻晃鼠标和猛晃鼠标的识别触发。\n• 左键动作下拉：可选「固定左爪」（新装默认，对齐原版 Left click）或「左右交替」（保留旧用户已存偏好时按原设置显示）。\n提示：小猫执行手动 Load 或 Rest 演示期间，普通滚轮不会把动作打断；点横条上的其他动作可随时切换演示。"));
        list.Add(c1);

        Chapter c2 = new Chapter("毛线球与多屏", "毛线球与多显示器", "为什么改用了 Ctrl+Shift+左键，以及多屏不同缩放下的落点原理。");
        c2.Topics.Add(new Topic("玩法规则", "• 在目标位置按住 Ctrl+Shift 点左键：毛线球直接出现在鼠标点击处，小猫自己走过去坐下玩，不在点击时偏移落点。\n• 玩耍途中换位置：在别处再按一次 Ctrl+Shift+左键即可把球挪过去。\n• 按住拖球与抛球（Drag yarn）：鼠标按住毛线球拖动，球会跟着鼠标走、小猫在旁边拍球追看；松手时按拖动速度顺势把球抛出去，玩耍不会中断。\n• 原地单击收回：在毛线球上原地单击（移动小于 7 像素），小猫完整播放约 1.15 秒喵叫回应后再起身恢复跟手。\n• 毛线球使用独立分层浮窗绘制（含球体、卷绳和地面投影），把球拖到离猫很远或拖到副屏也不会被猫窗口裁掉边缘。"));
        c2.Topics.Add(new Topic("多显示器与不同 DPI 缩放", "落点换算统一按物理屏幕像素（Win32 GetCursorPos 坐标系）计算，兼容「主屏 150% + 副屏 100%」这类混合缩放，鼠标点在哪里球就落在哪里。小猫分层窗口、毛线球独立浮窗与抓头锚点全部使用屏幕物理像素定位，跨屏移动、跨屏拖球和副屏抓猫位置一致，不会跑偏或跳屏。"));
        c2.Topics.Add(new Topic("为什么有时钩子不响应", "当鼠标正停留在以「管理员身份运行」的程序窗口上时，Windows 会拦截普通权限进程的鼠标低级钩子（UIPI 隔离机制），这是系统安全策略。解决办法：右键 CatCursorPet.exe「以管理员身份运行」。本程序安装默认在 %LOCALAPPDATA%\\CatCursorPet，不需要管理员权限即可安装使用。"));
        list.Add(c2);

        Chapter c3 = new Chapter("抓起与拖拽", "驻地抓头与松手行为", "只在毛线球驻地玩耍中抓头拖拽，平时跟手绝不误触。");
        c3.Topics.Add(new Topic("怎么拎起它（新规则）", "抓头拖拽默认只在「毛线球驻地玩耍模式」开放，避免平时鼠标跟随时频繁误拎：\n1. 在「拖拽」门类确认「驻地抓头拖拽」已开启（「手势小图标」控制光标旁的手势提示）。\n2. 先按 Ctrl+Shift+左键 放下毛线球，等小猫进入玩耍状态。\n3. 把鼠标移到小猫头上——双耳、头顶额头到两侧脸颊整片区域都可以抓：光标右侧（与光标平齐、不挡视线）会冒出纯手势小图标（米白底张开手掌 = 可以抓，无文字；抓住后变成琥珀底握拳图标）。鼠标悬在头上时小猫会停下扑球定身等你抓。\n4. 按住左键（轻移鼠标或按住约 0.1 秒）立即拎起，抓着的那一处猫头跟着光标走、身体自然垂在下面晃（幅度由「摇晃幅度」控制）；原地轻点一下不拖动则摸头喵一声、继续玩球。\n注意：只有正点在毛线球球体上才操作球（拖球抛球或单击收回），球周围没有额外的大圆圈禁区，猫头不会再被切掉半张脸。拎起离开驻地后毛线球自动收回，并按所选「松手后行为」处理落地。"));
        c3.Topics.Add(new Topic("三种「松手后行为」", "• 歇一会儿再追鼠标（推荐）：落地后原地坐一会儿（时长由「停留时间」滑块控制）再去追光标。\n• 立即追上鼠标：松手落地缓冲后马上起身追光标。\n• 原地留守：松手后待在原地看光标，只有光标走远后才起身回来。\n提示：按住 Ctrl+Shift 点左键永远优先放毛线球或换球的位置，不会误触发抓猫；平时鼠标跟随阶段抓头完全不生效，桌面点击 100% 穿透。"));
        list.Add(c3);

        Chapter c4 = new Chapter("皮肤与传送门", "皮肤切换与传送门彩蛋", "换皮肤不再只是换颜色：让另一只猫从传送门走出来。");
        c4.Topics.Add(new Topic("传送门换肤完整流程（约 4.5 秒）", "1. 传送门开启：漩涡光门在小猫右侧展开，旧猫退后几步好奇张望。\n2. 新猫登场：新花色的小猫从门里走出来，绕到旧猫面前。\n3. 双猫打架彩蛋：两只猫互扇巴掌、扭成一团追逐，头顶交替冒出「老吴老吴老吴」的对话气泡并发出左右声道的猫叫对骂音效，最后两猫打晕坐下头顶转金星。\n4. 旧猫离开：旧猫沿弧线绕到传送门里消失，光门缩小关闭，新猫留在桌面正式上岗。"));
        c4.Topics.Add(new Topic("「老吴」音效来源与听感", "猫叫素材取自原版 Cat Cursor 内嵌的真实猫叫采样，经 PSOLA 基音重排剪出「老—吴——」「老吴！」等长短音节，配合原站拍爪声合成双声道打架声景（左声道偏旧猫、右声道偏新猫），另有合成的开门/关门传送门音效。灵感来自试用同学的建议，由 Bitan Paul 原版音频素材二次剪辑制作。"));
        c4.Topics.Add(new Topic("开关、排队与静音", "• 关闭「传送门出场」：换肤恢复为直接换色，立即生效；如果正演到一半关闭，会立刻提交目标花色干净收尾。\n• 关闭「老吴音效」：保留完整视觉演出但静音播放（也可以留着音效看默剧）。\n• 演出中连续点皮肤：点另一只新花色会自动排队，当前这场演完自动接演下一场，不会闪烁打架。\n• 想手动听一声：「外观」页有「试听老吴」按钮，不影响桌面小猫状态。"));
        c4.Topics.Add(new Topic("系统光标：猫爪 / 经典小圆点", "在「外观」页「系统光标」卡可切换鼠标指针样式，也可一键开关光标替换：\n• 猫爪光标（默认）：4 颗圆形主趾豆 + 圆润肉垫豆印，无悬趾；颜色自动跟随当前小猫肤色——白猫为银雾灰、黑猫为纯黑墨豆、橘猫为暖橘，换肤时自动同步变色（外圈极细白衬边，深浅背景都清晰）。按下左键时有明显变色反馈（白猫/黑猫黑白切换，橘猫加深为深橘），点击落点在肉垫中心。\n• 经典小圆点：切到「经典小圆点」后会出现颜色色板、自定义颜色和「圆点大小」滑块，可按喜好调色；切回猫爪后这些选项自动收起。\n• 安全还原：托盘菜单的「猫爪系统光标 / 白色小圆点系统光标」勾选项可随时开关替换；正常退出、卸载或按 Ctrl+Alt+C 隐藏小猫都会恢复原系统箭头，意外强杀可运行「恢复默认鼠标.cmd」。"));
        list.Add(c4);

        Chapter c5 = new Chapter("宠物与生物钟", "电子宠物与生物钟系统", "默认开启宠物养成；也可一键关闭变回纯小猫光标。");
        c5.Topics.Add(new Topic("宠物功能总开关（只要光标就关掉）", "在「电子宠物」页最顶部的「宠物功能」卡，开关「启用宠物功能」（默认开启）。\n• 开启时：包含饱腹度/精力值/心情值/经验等级养成、生物钟作息、自动干饭午睡、桌面脚下状态小牌和右键菜单「立即喂小猫一顿」。\n• 关闭后（纯光标模式）：保留小猫跟手、拍爪、伸懒腰喵叫卖萌、毛线球、拖拽、传送门换肤和打字躲开；不再消耗饱腹/精力、不再按作息自动吃饭睡觉、不显示状态小牌，右键菜单里的喂食项也会隐藏。\n• 进度原样保留：关闭时当前等级和各项数值冻结保存，关闭期间不累积离线饥饿（不会因为关了一个星期再打开就被饿瘦）；重新打开开关接着原来的进度继续养。\n• 面板联动：关闭时「电子宠物」页的作息、模拟时钟、喂食等子选项临时置灰防误点；右侧切到「宠物」预览会显示纯光标预览。"));
        c5.Topics.Add(new Topic("两种界面风格切换", "「电子宠物」页顶部的「苹果高级风 / 经典游戏风」切换的是桌面小猫脚下的状态小牌与预览卡状态条外观：苹果风是半透明毛玻璃圆角胶囊配柔和细进度条；经典风是复古游戏机像素边框面板。状态小牌可通过「状态小牌」开关显示或隐藏。"));
        c5.Topics.Add(new Topic("一天作息时间表", "• 标准作息（07:00–23:00）：07:00 睡醒伸懒腰，07:30 早餐；12:30–12:55 午餐，13:45 左右午睡；23:00 后犯困准备入睡。\n• 夜猫子作息（10:00–次日02:00）：适合晚睡晚起的同学，凌晨 2 点才正式睡觉。\n• 自定义时间：直接拖动「起床时间 / 睡觉时间」，睡觉时间的 24 点代表午夜 0 点，25 点代表凌晨 1 点。"));
        c5.Topics.Add(new Topic("模拟时钟与四维养成", "想立刻看效果又不想等真实时间？在「模拟时钟试玩」里点早餐 / 午餐 / 午睡 / 夜晚快捷按钮，或打开「使用模拟时钟」后拖动模拟时间滑块。关闭模拟时钟立即回到真实电脑时间。\n养成四维：饱腹度、精力值、心情值随时间与活动自然消耗或恢复；按时吃饭、摸头、逗球都会涨经验升级。软件关闭期间也会按流逝时间做离线衰减，回来后记得喂它。"));
        list.Add(c5);

        Chapter cSearchStudio = new Chapter("搜索与自定义工坊", "功能搜索与自定义工坊", "2.0.0 重磅升级：找不到的功能直接搜；光标、声音、动作、皮肤全部支持自己导入定制！");
        cSearchStudio.Topics.Add(new Topic("六大分类一览与 Ctrl+F 口语搜索", "• 左侧常驻 6 个分类：① 手感与互动（速度、跟手、打字躲避、点击拍爪）；② 外观与光标（皮肤大小、猫爪/圆点光标、传送门彩蛋、外观包入口）；③ 动作库（原版与新增动作开关、随机池、自定义动作快捷管理）；④ 玩具与拖拽（毛线球、抓头拖拽、滚轮与摇晃互动）；⑤ 电子宠物（饱腹精力养成、生物钟作息、外观风格）；⑥ 自定义工坊（光标、配音、动作、模型皮肤四大定制工坊）。\n• 顶部搜索框随时可按 Ctrl+F 聚焦。除了精确名称，还支持口语说法：搜「跟不上」找最大速度、搜「躲」找打字躲避、搜「猫爪」直达猫爪光标、搜「老吴」直达传送门配音彩蛋、搜「叫声」找声音相关。\n• 搜索结果按匹配度排序并标注所属分类；↑↓ 键选择、Enter（或鼠标点击）自动切页、滚动定位并用琥珀金高亮框住对应设置行，几秒后柔和渐隐。Esc 收起搜索。"));
        cSearchStudio.Topics.Add(new Topic("光标工坊：导入你的专属鼠标指针", "• 支持导入 .cur 光标文件，或直接把普通图片（PNG/JPG/BMP）变成鼠标光标！\n• 导入时可同时选择「按下左键时的光标样式」（可留空自动加深反馈），并调整指针尺寸。\n• 热点微调：鼠标点击的落点由热点坐标决定。在预览图或热点滑块里对准图标尖端/中心即可精准点哪指哪；修改后自动应用到系统光标。\n• 启用方式：在「外观与光标 → 系统光标」选择「自定义」并在下拉框选中导入的光标，或在工坊列表选中后点「应用」。支持导出分享与随时恢复原版箭头。"));
        cSearchStudio.Topics.Add(new Topic("配音工坊：给 14 个动作槽位换声音", "• 内置 14 个配音槽位：喵叫、单爪拍击、双爪连拍、呼噜、打地滚、伸懒腰、喝水/干饭、抓头、跳跃、摔倒等互动音效，全部可以替换成你自己的 WAV 或 MP3 音频（建议 5 秒以内，单个文件不超过 5MB）。\n• 选中某个槽位后点「导入配音…」选择文件，立即试听效果；「槽位音量」滑块可单独调节该音效响度，「全部恢复默认」一键还原所有原版声音。\n• 未导入的槽位永远使用原版声音，不影响其它槽位。"));
        cSearchStudio.Topics.Add(new Topic("动作工坊：导入 GIF / PNG 序列做新动作", "• 两种导入方式：直接选一张 GIF 动图（自动按帧拆出并读取帧间隔），或一次多选 PNG 透明序列帧（文件名 frame_1, frame_2, frame_10 会按数字自然排序，不会排成 1, 10, 2）。\n• 两种模式：「新增动作」注册成一只全新的动作；「覆写内置」则把你喜欢的动作换成本来就有的动作（删除覆写后可恢复内置原版动作）。\n• 方向数支持「单序列 / 4方向 / 8方向」：文件名包含 front/0、right/2、back/4、left/6 等会自动按方向分组；开启「左向镜像」可自动水平翻转生成向左帧，省得自己画两套。\n• 触发与联动：可给动作绑定专属快捷键（避开系统保留的 Ctrl+Alt+C，且会自动检测与其它动作冲突）或鼠标触发条件、开启「加入随机池」并设置权重，还能为该动作单独配一段专属音效、调整播放速度倍率与大小缩放。支持导出 ZIP 分享给同学一键导入（压缩包内已过滤路径穿越风险）。"));
        cSearchStudio.Topics.Add(new Topic("模型工坊（2D 外观包）：整套换皮肤", "• 这里的「模型」指 2D 序列帧外观包：你可以创建一个属于自己的角色外观包，给它设定一个基础毛色（白猫 / 黑猫 / 橘猫），再逐个动作导入自定义帧去替换原版的动作外观。\n• 未替换的动作会自动回退使用「基础毛色」的原版序列帧，不会出现缺帧透明人！你可以只换几个经典动作（比如走路、坐下、拍爪），其余保持原版画风。\n• 外观包支持重命名、导出皮肤 ZIP 分享、导入别人分享的 ZIP 一键换装；在「外观与光标 → 我的外观包」下拉框可一键切换启用或关闭。"));
        cSearchStudio.Topics.Add(new Topic("数据存在哪里？安全与备份", "• 默认使用 Windows 系统自带的 winsqlite3.dll 读写本地数据库文件（无需安装任何第三方组件、无需管理员权限），存放在程序目录下的 custom_library/catcursor.db（图片与音频实体文件按分类放在 custom_library 的 cursors / sounds / actions / models 子文件夹内）；若系统缺少原生 SQLite 组件会自动降级为同目录 asset_store.json 文件兜底保存，设置与素材不丢失。\n• 导入的图片/序列帧会被复制烘焙进 custom_library 目录统一管理，你删除桌面上的原始图片文件也不会影响小猫正常播放。\n• 开源仓库地址与原创声明见「排错与致谢」章；原版 Cat Cursor 创意归作者 Bitan Paul 所有。"));
        list.Add(cSearchStudio);
        Chapter c6 = new Chapter("排错与致谢", "常见问题、卸载与创意来源", "遇到问题先看这里；本项目尊重并明确标注原版创意与作者。");
        c6.Topics.Add(new Topic("鼠标箭头没恢复 / 小猫不见了", "• 正常退出小猫会自动恢复系统默认箭头。如果是进程被任务管理器强制结束导致箭头还是猫爪或小圆点，双击安装目录或桌面小猫目录里的「恢复默认鼠标.cmd」即可立刻恢复。\n• 小猫找不到时按 Ctrl+Alt+C 切换显隐，或看系统托盘的猫图标（可能在托盘折叠菜单里）。"));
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
        try { Icon = AppIcon.Load(); } catch { }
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
