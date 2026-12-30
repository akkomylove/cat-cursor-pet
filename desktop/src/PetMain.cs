using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

internal class PetWindow : Form
{
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW;
            return cp;
        }
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0014 /* WM_ERASEBKGND */) { m.Result = (IntPtr)1; return; }
        base.WndProc(ref m);
    }
}

internal class PetAppContext : ApplicationContext
{
    private const double CanvasSize = 300.0, AnchorX = 150.0, AnchorY = 240.0;
    internal readonly string baseDir, framesDir, settingsFile;
    private PetWindow win;
    private System.Windows.Forms.Timer timer;
    private NotifyIcon tray;
    private ContextMenuStrip menu;
    private ToolStripMenuItem[] coatItems;
    private ToolStripMenuItem itemVisible, itemDot, itemAuto, itemAway, itemCircle, itemYarnNow, itemSettings, itemFeedNow, itemGuide;
    internal bool guideShown = false;
    private bool firstRunGuidePending = false;
    private int firstRunGuideAtMs = 0;
    internal bool awayEnabled = true, awayMode = false;
    internal bool circleEnabled = true;

    // Original 11 moves triggers, sound & hand-hint runtime state
    internal bool soundEnabled = true;
    internal bool trigLeftClick = true, trigRightClick = true, trigMiddleClick = true;
    internal bool trigScroll = true, trigVolume = true, trigGentleShake = true, trigHardShake = true;
    internal PetAudio audio = null;
    internal HandHintOverlay handOverlay = null;
    internal YarnBallOverlay yarnOverlay = null;
    private bool headHoverActive = false;
    internal bool HeadHoverActiveNow { get { return headHoverActive; } }
    private double loadHoldClock = 0, origRestClock = 0, moveDemoClock = 0, moveDemoOriginX = 0, moveDemoOriginY = 0, moveDemoTargetX = 0, moveDemoTargetY = 0;
    private double scrollCooldownClock = 0, lastShakeAtSec = -100.0;
    internal double volHudClock = 0, volLevel01 = 0.75;
    internal bool volMutedNow = false;
    private double sysVolPollClock = 0, volSetSuppressClock = 0, lastSysVolSeen = -1.0;
    private bool lastSysMuteSeen = false;
    private class ShakePt { public double X, Y, T; public ShakePt(double x, double y, double t) { X = x; Y = y; T = t; } }
    private readonly List<ShakePt> shakePts = new List<ShakePt>();
    private double shakeDirX = 1.0, shakeDirY = 0.0;
    private struct DelayedSfx { public string Key; public double DueSec; public DelayedSfx(string k, double d) { Key = k; DueSec = d; } }
    private readonly List<DelayedSfx> delayedSfx = new List<DelayedSfx>();
    private bool yarnBallHeld = false, yarnDragMoved = false, prevYarnBallHeld = false;
    private bool testHoldYarnButton = false;
    private double yarnDragStartX = 0, yarnDragStartY = 0, yarnGrabOffX = 0, yarnGrabOffY = 0, yarnDragVelX = 0, yarnDragVelY = 0;
    private double yarnDragSmoothX = 0, yarnDragSmoothY = 0, yarnHoldStartSec = 0;
    private bool yarnDemoAutoExit = false;
    private double yarnDemoClock = 0;
    private int pendingWheelDelta = 0;
    private const uint WM_MOUSEWHEEL_MSG = 0x020A;

    // Customizable motion, animation, cursor & yarn settings (editable from SettingsForm)
    internal double maxSpeedBase = 1100;
    internal double followGainScale = 1.0;
    internal double smoothTauScale = 1.0;
    internal double runTriggerSpeed = 540;
    internal double awaySpeedBase = 420;
    internal double awayReturnSec = 3.2;

    internal double animSpeedScale = 1.0;
    internal double idleToSitSec = 6.5;
    internal double sitToLieSec = 9.0;
    internal bool sleepEnabled = true;
    internal bool randomTrickEnabled = true;
    internal double randomTrickSec = 26.0;
    internal bool trickStretchEnabled = true;
    internal bool trickRollEnabled = true, trickBellyEnabled = true, trickTailEnabled = true, trickEatEnabled = false;
    internal double trickAmpScale = 1.0;

    // Extended cat actions: 9 user-facing cards (10 underlying clips; scratch card has front/back/random)
    internal int scratchMode = 0; // 0 = random front/back, 1 = front paw, 2 = back paw
    internal bool trickScratchEnabled = true, trickLeapEnabled = true, trickPurrEnabled = true, trickPounceEnabled = true,
        trickFaceWashEnabled = true, trickLoafEnabled = true, trickSpinEnabled = true, trickYawnEnabled = true, trickBunnyEnabled = true;
    internal double leapMinDist = 450, leapProb = 0.35, loafStillSec = 12;
    private double leapCooldown = 0, leapSlowWalkTimer = 0, loafCooldown = 6.0, loafMinHoldTimer = 0, mouseStillSec = 0;
    private bool leapFarExcursionRolled = false;
    private double stillAnchorX = -100000, stillAnchorY = -100000;
    private double leapStartX = 0, leapStartY = 0, leapLandX = 0, leapLandY = 0, leapLiftPx = 0;
    internal bool portalEnabled = true, portalSoundEnabled = true, portalMuteForTest = false;
    internal PortalFx portalFx = null;
    private double portalFreezeX = 0, portalFreezeY = 0, portalFreezeHeading = 0;
    private bool pendingPostMealWash = false, bioJustWokePending = false;
    private class PendingYarnKick { public double Rem; public double Str; public PendingYarnKick(double r, double st) { Rem = r; Str = st; } }
    private readonly List<PendingYarnKick> delayedYarnKicks = new List<PendingYarnKick>();

    // Biorhythm & Tamagotchi electronic pet state
    internal bool petSystemEnabled = true;
    internal bool bioEnabled = true;
    internal int bioPreset = 0, bioWakeHour = 7, bioSleepHour = 23;
    internal bool bioSimTime = false;
    internal double bioSimHour = 8.17;
    internal bool petHudEnabled = true;
    internal int petUiStyle = 1; // 0 = classic game style, 1 = Apple style
    internal double petHunger = 78, petEnergy = 84, petMood = 86, petXp = 0;
    private long petLastUtcTicks = 0;
    private string bioPhase = "day", bioPhaseLabel = "活力白天", bioNextEvent = "";
    private bool bioEffectiveSleep = false, bioHoldInPlace = false;
    private double bioSleepWakeGrace = 0, bioMealPlayTimer = 0, bioForceSleepTimer = 0;
    private double bioRestX = 0, bioRestY = 0, bioRestClock = 0;
    private string lastBioMealFiredId = "";
    private double petStatUiClock = 0, petSaveClock = 0, petHintClock = 50;
    private bool bioInitBubbleShown = false;
    internal bool trickMeowEnabled = true;
    internal bool clickPawEnabled = true;
    internal int leftClickMode = 1;
    internal double yarnTempoScale = 1.0;

    // Head drag / lift settings and runtime state
    internal bool dragEnabled = true;
    internal bool dragHintCursor = true;
    internal double dragSwingScale = 1.0;
    internal int dragReleaseMode = 0; // 0: hold then follow, 1: follow immediately, 2: stay put until cursor far away
    internal double dragHoldSec = 2.0;
    internal double dragStayRadius = 300;
    internal bool dragging = false;
    private bool dragPending = false, swallowDragLeftUp = false, pendingHeadPat = false;
    private volatile bool swallowedLeftHeld = false; // true between swallowed LBUTTONDOWN and matching LBUTTONUP
    private int hookDownSeen = 0, hookUpSeen = 0;
    internal bool IsSwallowedLeftHeldPublic() { return swallowedLeftHeld; }
    private long dragPendingStartMs = 0;
    internal bool testHoldDragButton = false;
    private double dragTargetX = 0, dragTargetY = 0;
    private double dragGrabDx = 0, dragGrabDy = 0, dragStartMx = 0, dragStartMy = 0;
    private double prevDragMx = 0, prevDragMy = 0;
    private double dragGrabRelVX = 0, dragGrabRelVY = 0, dragWantVX = 0, dragWantVY = 0, dragDemoOrigVX = 0, dragDemoOrigVY = 0;
    private readonly object headBoxLock = new object();
    private readonly Dictionary<string, float[]> headBoxCache = new Dictionary<string, float[]>();
    private double swingAngle = 0, swingVel = 0, liftHeightPx = 0, landSquashClock = 0;
    private bool stayPutActive = false; private double stayPutX = 0, stayPutY = 0;
    private int cursorHintState = 0;
    private int lastRenderWinX = 0, lastRenderWinY = 0;
    private double mpLastX = 0, mpLastY = 0;
    private bool dragDemoActive = false; private double dragDemoClock = 0, dragDemoOrigX = 0, dragDemoOrigY = 0;
    private string bubbleText = ""; private double bubbleClock = 0;
    internal string dragTestDir = null;
    internal bool IsDraggingPublic() { return dragging; }
    internal void StartDragDemoPublic() { StartDragDemo(); }

    internal string dotColorHex = "#FFFFFF";
    internal double dotSizeRatio = 0.16;
        public bool IsCatVisible { get { return catVisible; } }
    internal string dotStyle = "paw"; // "paw" = 猫爪（颜色跟随猫肤色）, "dot" = 经典小圆点, "custom" = 工坊自定义光标
    internal string customCursorId = "";
    internal string activeModelId = "";
    internal SettingsForm settingsFormRef = null;

    // Yarn-ball play mode (circle gesture trigger; click on cat body exits)
    internal bool yarnMode = false; private bool yarnSettled = false;
    private double yarnTargetX = 0, yarnTargetY = 0, yarnHeading = 0, yarnBallAngle = 1.0;
    private double yarnEnterTimer = 0, yarnPlayTimer = 0, nextYarnSwat = 2.4, yarnClock = 0;
    private double yarnHomeX = 0, yarnHomeY = 0;
    private double ballOffX = 0, ballOffY = 0, ballVx = 0, ballVy = 0, ballH = 0, ballVz = 0;
    private double ballRollRad = 0, prevBallFloorX = 0;
    private int curYarnIdx = 0, pawAltToggle = 0;
    private bool yarnKickPending = false; private double yarnKickTimer = 0, yarnKickStr = 1.0;
    private bool dbgYarnSaved = false;
    private int dbgSwatCount = 0;
    private double dbgMaxBallOff = 0;
    private Bitmap[] yarnFrames = null;
    private readonly PointF[] yarnTail = new PointF[14];
    private readonly Random rng = new Random();
    private double lastCatGroundX = 960, lastCatGroundY = 540;

    // Yarn ball summon / recall state
    private bool pendingYarnPlace = false;
    private double pendingYarnPlaceX = 0, pendingYarnPlaceY = 0;
    private double resumeHoldClock = 0;
    private bool testForceCtrlShift = false;
    private bool pendingExitYarn = false, swallowYarnLeftUp = false;
    private bool hookLeftDownSeen = false; // tracks hook-observed DOWN/UP pairing to self-heal lost UP events
    private int dbgLDowns = 0;
    private int lastTypeMs = -100000, lastBtnMs = -100000;
    private double awayClock = 0, awayPlayTimer = 0;
    private IntPtr kbHookHandle = IntPtr.Zero;
    private Native.LowLevelProc kbHookProc;
    private ToolStripMenuItem[] sizeItems;
    private readonly int[] sizePixels = { 300, 380, 460 };
    internal int petCanvasPx = 380;
    internal CursorManager cursors;

    internal string coat = "white";
    private string curClip = "idle";
    private int curDir = 0;
    private double clipClock = 0, idleClock = 0, randomClock = 0;
    private double lastSwatClock = -10;
    internal bool catVisible = true;
    private bool dotEnabled = true;
    private bool cleanedUp = false;
    private bool hkDown = false;

    private double dpiScale = 1.0, s = 1.0;
    private int winPx = 300;
    private double posX = 960, posY = 540, heading = 0.0;
    private double velX = 0, velY = 0, curGaitHz = 1.3;
    private double walkStartTimer = 0, walkOffTimer = 0, runHoldTimer = 0;
    private double awaySpotX = 0, awaySpotY = 0, returnEaseClock = 0, smMouseSpeed = 0;
    private int lastMx = 0, lastMy = 0;
    private int lastTickMs = Environment.TickCount;

    private IntPtr memDc = IntPtr.Zero, dibBmp = IntPtr.Zero, oldObj = IntPtr.Zero, dibBitsPtr = IntPtr.Zero;
    private Bitmap canvas = null;
    private byte[] pixelBuf;

    private readonly Dictionary<string, Bitmap[]> frameCache = new Dictionary<string, Bitmap[]>();
    private readonly List<string> lruKeys = new List<string>();

    private IntPtr hookHandle = IntPtr.Zero;
    private Native.LowLevelProc hookProc;
    private readonly object hookSync = new object();
    private readonly object hookHandleAssignLock = new object();
    private readonly object hookThreadStartLock = new object();
    private readonly ManualResetEventSlim hookThreadReady = new ManualResetEventSlim(false);
    private Thread hookThread = null;
    private volatile int hookThreadId = 0;
    private const uint WM_APP_HOOK_REINSTALL = 0x8000u + 0x51u;
    private int mouseHookMsgCount = 0;
    private int lastWatchdogMouseMsgCount = 0;
    private int lastWatchdogCursorX = -999999, lastWatchdogCursorY = -999999;
    private bool lastWatchdogLeftPhys = false;
    private int watchdogStaleCount = 0;
    private int watchdogNextCheckMs = 0;
    private int watchdogCooldownUntilMs = 0;
    private volatile int hookSelfHealCount = 0;
    private volatile int lastHookInstallOk = 0;
    private string pendingHookReinstallReason = "auto";
    private volatile bool pendingEndDragFromHook = false;
    internal bool allowWatchdogInSelfTest = false;
    private int pendingPaw = 0;
    private bool leftDown = false, appliedLeftDown = false;
    private int runSelfTestSeconds = 0;
    private bool debugLog = false;
    private double dbgClock = 0;
    private int lastUlwOk = -1, lastUlwErr = 0;
    private long lastOpaquePixels = 0;
    private int lastIdx = -1;

    private void Log(string s)
    {
        if (!debugLog) return;
        try { File.AppendAllText(Path.Combine(baseDir, "debug.log"), DateTime.Now.ToString("HH:mm:ss.fff ") + s + "\r\n"); } catch { }
    }

    private bool yarnSelfTest = false;
    private string settingsTestDir = null;
    private string pendingDemoClip = null;

    internal bool IsDotCursorOn() { return dotEnabled; }
    internal bool IsPawCursorStyle() { return dotStyle == "paw"; }
    internal bool IsAutoStartPublic() { return IsAutoStart(); }
    internal double GetCatScreenGroundX() { double sc = petCanvasPx / CanvasSize; return posX - Math.Sin(heading) * (42 * sc); }
    internal double GetCatScreenGroundY() { double sc = petCanvasPx / CanvasSize; return posY + (86 - Math.Cos(heading) * 26) * sc; }
    internal void EnterYarnModePublic(double x, double y) { EnterYarnMode(x, y); }
    internal void ExitYarnModePublic(bool m) { if (yarnMode) ExitYarnMode(m); }
    internal void SummonYarnNowPublic()
    {
        double sc = petCanvasPx / CanvasSize;
        double gx = posX - Math.Sin(heading) * (42 * sc), gy = posY + (86 - Math.Cos(heading) * 26) * sc;
        EnterYarnMode(gx + 55 * sc, gy + 20 * sc);
    }
    internal void RequestDesktopClipPublic(string clip)
    {
        if (!string.IsNullOrEmpty(clip) && Clips.All.ContainsKey(clip)) pendingDemoClip = clip;
    }

    public PetAppContext(int selfTestSeconds, bool dbg, bool yarnTest, string settingsShotDir = null)
    {
        settingsTestDir = settingsShotDir;
        runSelfTestSeconds = selfTestSeconds;
        debugLog = dbg;
        yarnSelfTest = yarnTest;
        baseDir = Path.GetDirectoryName(Application.ExecutablePath);
        framesDir = Path.Combine(baseDir, "frames");
        settingsFile = Path.Combine(baseDir, "settings.txt");
        if (selfTestSeconds > 0)
        {
            string realCfg = settingsFile;
            settingsFile = Path.Combine(Path.GetTempPath(), "CatCursorTestCfg_" + System.Diagnostics.Process.GetCurrentProcess().Id + ".txt");
            try { if (File.Exists(realCfg)) File.Copy(realCfg, settingsFile, true); } catch { }
            Application.ApplicationExit += delegate { try { if (File.Exists(settingsFile)) File.Delete(settingsFile); } catch { } };
        }
        portalMuteForTest = (selfTestSeconds > 0);
        portalFx = new PortalFx(framesDir, Path.Combine(baseDir, "sounds"));
        portalFx.MuteSoundsForTest = portalMuteForTest;
        AssetResolver.Init();
        CustomAssetStore.InitForDir(baseDir);
        LoadSettings();
        portalFx.PortalEnabled = portalEnabled;
        portalFx.PortalSoundEnabled = portalSoundEnabled;
        ApplyOfflinePetDecay();

        s = petCanvasPx / CanvasSize;
        winPx = petCanvasPx;

        cursors = new CursorManager(baseDir);

        win = new PetWindow();
        win.SetBounds(0, 0, winPx, winPx);
        win.TopMost = true;
        win.ShowInTaskbar = false;
        win.FormBorderStyle = FormBorderStyle.None;
        win.StartPosition = FormStartPosition.Manual;
        win.Location = new Point(0, 0);
        win.Show();
        Native.ShowWindow(win.Handle, Native.SW_SHOWNOACTIVATE);
        InitDib();

        Native.POINT cp;
        Native.GetCursorPos(out cp);
        posX = cp.X; posY = cp.Y;
        lastMx = cp.X; lastMy = cp.Y;

        BuildTray();
        ApplyDotStyleToCursor();
        if (dotEnabled) cursors.ApplyDot();
        if (!dotEnabled && cursors.DotApplied) cursors.RestoreOriginal();
        string keepModelAtBoot = activeModelId;
        SetCoat(coat);
        if (!string.IsNullOrEmpty(keepModelAtBoot) && CustomAssetStore.Instance.GetModel(keepModelAtBoot) != null)
            SetActiveCustomModelPublic(keepModelAtBoot);

        StartDedicatedHookThread();

        Application.ApplicationExit += delegate { Cleanup(); };
        AppDomain.CurrentDomain.ProcessExit += delegate { Cleanup(); };

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 15;
        timer.Tick += OnTick;
        timer.Start();

        // First normal launch only: open the built-in guide once after UI settles, never in self-test runs.
        if (runSelfTestSeconds <= 0 && !yarnSelfTest && string.IsNullOrEmpty(settingsTestDir) && !guideShown && Environment.GetCommandLineArgs().Length <= 1)
        {
            firstRunGuidePending = true;
            firstRunGuideAtMs = Environment.TickCount + 1200;
        }

        if (yarnSelfTest)
        {
            ThreadPool.QueueUserWorkItem(delegate { RunYarnAutoTest(); });
        }
        if (!string.IsNullOrEmpty(settingsTestDir))
        {
            ThreadPool.QueueUserWorkItem(delegate { RunSettingsCaptureTest(settingsTestDir); });
        }


        if (runSelfTestSeconds > 0)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                Thread.Sleep(runSelfTestSeconds * 1000);
                try { win.BeginInvoke(new Action(delegate { Application.Exit(); })); } catch { }
            });
        }
    }

    private void InitDib()
    {
        Native.BITMAPINFO bmi = new Native.BITMAPINFO();
        bmi.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFO));
        bmi.biWidth = winPx;
        bmi.biHeight = -winPx;
        bmi.biPlanes = 1;
        bmi.biBitCount = 32;
        bmi.biCompression = 0;
        IntPtr bits;
        memDc = Native.CreateCompatibleDC(IntPtr.Zero);
        dibBmp = Native.CreateDIBSection(memDc, ref bmi, 0, out bits, IntPtr.Zero, 0);
        dibBitsPtr = bits;
        oldObj = Native.SelectObject(memDc, dibBmp);
        canvas = new Bitmap(winPx, winPx, PixelFormat.Format32bppArgb);
        pixelBuf = new byte[winPx * winPx * 4];
        Log(string.Format("InitDib memDc={0} dibBmp={1} bits={2} winPx={3} sysCursor={4} framesDirExists={5}", memDc, dibBmp, dibBitsPtr, winPx, Native.GetSystemMetrics(13), Directory.Exists(framesDir)));
    }

    private void RecreateDib()
    {
        if (canvas != null) { canvas.Dispose(); canvas = null; }
        if (memDc != IntPtr.Zero && oldObj != IntPtr.Zero) { Native.SelectObject(memDc, oldObj); oldObj = IntPtr.Zero; }
        if (dibBmp != IntPtr.Zero) { Native.DeleteObject(dibBmp); dibBmp = IntPtr.Zero; }
        if (memDc != IntPtr.Zero) { Native.DeleteDC(memDc); memDc = IntPtr.Zero; }
        dibBitsPtr = IntPtr.Zero;
        InitDib();
    }

    private bool petSizeApplyPending = false;
    private uint lastPetSizeRebuildMs = 0;

    private void ApplyPetCanvasSizeDib()
    {
        if (petCanvasPx != winPx)
        {
            winPx = petCanvasPx;
            RecreateDib();
            Native.SetWindowPos(win.Handle, IntPtr.Zero, 0, 0, winPx, winPx, 0x0016 /* SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE */);
        }
    }

    internal void SetPetCanvasPx(int px)
    {
        if (px < 180) px = 180;
        if (px > 560) px = 560;
        petCanvasPx = px;
        s = petCanvasPx / CanvasSize;
        petSizeApplyPending = false;
        ApplyPetCanvasSizeDib();
        SaveSettings();
        RefreshMenuChecks();
    }

    // Slider-drag friendly: updates scale immediately, throttles DIB/window resize to <=16Hz and defers disk save.
    internal void SetPetCanvasPxDeferred(int px)
    {
        if (px < 180) px = 180;
        if (px > 560) px = 560;
        petCanvasPx = px;
        s = petCanvasPx / CanvasSize;
        if (petCanvasPx != winPx) petSizeApplyPending = true;
        RequestSaveSettings();
    }

    internal void FlushPetCanvasSizeNow()
    {
        petSizeApplyPending = false;
        ApplyPetCanvasSizeDib();
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(settingsFile))
            {
                foreach (string line in File.ReadAllLines(settingsFile))
                {
                    if (line.StartsWith("coat="))
                    {
                        string v = line.Substring(5).Trim();
                        if (v == "white" || v == "black" || v == "orange") coat = v;
                    }
                    else if (line.StartsWith("px="))
                    {
                        int v;
                        if (int.TryParse(line.Substring(3).Trim(), out v) && v >= 150 && v <= 900)
                            petCanvasPx = v;
                    }
                    else if (line.StartsWith("away=")) awayEnabled = line.Substring(5).Trim() != "0";
                    else if (line.StartsWith("circle=")) circleEnabled = line.Substring(7).Trim() != "0";
                    else
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                        double dv; int iv; bool bv;
                        bool isD = double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dv);
                        bool isI = int.TryParse(v, out iv);
                        bool isB = bool.TryParse(v, out bv);
                        switch (k)
                        {
                            case "maxSpeed": if (isD) maxSpeedBase = Clamp(dv, 200, 2400); break;
                            case "gainScale": if (isD) followGainScale = Clamp(dv, 0.3, 2.5); break;
                            case "smoothTau": if (isD) smoothTauScale = Clamp(dv, 0.5, 3.0); break;
                            case "runSpeed": if (isD) runTriggerSpeed = Clamp(dv, 250, 1200); break;
                            case "awaySpeed": if (isD) awaySpeedBase = Clamp(dv, 150, 900); break;
                            case "awayReturnSec": if (isD) awayReturnSec = Clamp(dv, 1.0, 8.0); break;
                            case "animSpeed": if (isD) animSpeedScale = Clamp(dv, 0.5, 2.0); break;
                            case "idleToSit": if (isD) idleToSitSec = Clamp(dv, 2.0, 20.0); break;
                            case "sitToLie": if (isD) sitToLieSec = Clamp(dv, 3.0, 30.0); break;
                            case "sleepEnabled": if (isB) sleepEnabled = bv; break;
                            case "randomTrick": if (isB) randomTrickEnabled = bv; break;
                            case "trickSec": if (isD) randomTrickSec = Clamp(dv, 10.0, 90.0); break;
                            case "trickStretch": if (isB) trickStretchEnabled = bv; break;
                            case "trickMeow": if (isB) trickMeowEnabled = bv; break;
                            case "trickRoll": if (isB) trickRollEnabled = bv; break;
                            case "trickBelly": if (isB) trickBellyEnabled = bv; break;
                            case "trickTail": if (isB) trickTailEnabled = bv; break;
                            case "trickEat": if (isB) trickEatEnabled = bv; break;
                            case "trickAmp": if (isD) trickAmpScale = Clamp(dv, 0.4, 2.0); break;
                            case "scratchMode": if (isI && iv >= 0 && iv <= 2) scratchMode = iv; break;
                            case "trickScratch": if (isB) trickScratchEnabled = bv; break;
                            case "trickLeap": if (isB) trickLeapEnabled = bv; break;
                            case "trickPurr": if (isB) trickPurrEnabled = bv; break;
                            case "trickPounce": if (isB) trickPounceEnabled = bv; break;
                            case "trickFaceWash": if (isB) trickFaceWashEnabled = bv; break;
                            case "trickLoaf": if (isB) trickLoafEnabled = bv; break;
                            case "trickSpin": if (isB) trickSpinEnabled = bv; break;
                            case "trickYawn": if (isB) trickYawnEnabled = bv; break;
                            case "trickBunny": if (isB) trickBunnyEnabled = bv; break;
                            case "leapMinDist": if (isD) leapMinDist = Clamp(dv, 250, 1000); break;
                            case "leapProb": if (isD) leapProb = Clamp(dv, 0, 1); break;
                            case "loafStillSec": if (isD) loafStillSec = Clamp(dv, 6, 30); break;
                            case "portalEnabled": if (isB) portalEnabled = bv; break;
                            case "portalSound": if (isB) portalSoundEnabled = bv; break;
                            case "petSystem": petSystemEnabled = (v == "1") || (isB && bv); break;
                            case "bioEnabled": if (isB) bioEnabled = bv; break;
                            case "bioPreset": if (isI && iv >= 0 && iv <= 2) bioPreset = iv; break;
                            case "bioWake": if (isI && iv >= 0 && iv <= 23) bioWakeHour = iv; break;
                            case "bioSleep": if (isI && iv >= 12 && iv <= 28) bioSleepHour = iv; break;
                            case "bioSimTime": if (isB) bioSimTime = bv; break;
                            case "bioSimHour": if (isD) bioSimHour = Clamp(dv, 0, 24); break;
                            case "petHud": if (isB) petHudEnabled = bv; break;
                            case "sound": if (isB) soundEnabled = bv; break;
                            case "origLeft": if (isB) trigLeftClick = bv; break;
                            case "origRight": if (isB) trigRightClick = bv; break;
                            case "origMiddle": if (isB) trigMiddleClick = bv; break;
                            case "origScroll": if (isB) trigScroll = bv; break;
                            case "origVol": if (isB) trigVolume = bv; break;
                            case "origGentle": if (isB) trigGentleShake = bv; break;
                            case "origHard": if (isB) trigHardShake = bv; break;
            case "petUiStyle": if (isI && iv >= 0 && iv <= 1) petUiStyle = iv; break;
                            case "petHunger": if (isD) petHunger = Clamp(dv, 0, 100); break;
                            case "petEnergy": if (isD) petEnergy = Clamp(dv, 0, 100); break;
                            case "petMood": if (isD) petMood = Clamp(dv, 0, 100); break;
                            case "petXp": if (isD) petXp = Clamp(dv, 0, 1000000); break;
                            case "petLastUtc": { long lv; if (long.TryParse(v, out lv) && lv > 0) petLastUtcTicks = lv; } break;
                            case "clickPaw": if (isB) clickPawEnabled = bv; break;
                            case "leftMode": if (isI && iv >= 0 && iv <= 3) leftClickMode = iv; break;
                            case "yarnTempo": if (isD) yarnTempoScale = Clamp(dv, 0.5, 2.0); break;
                            case "dotColor": if (v.Length >= 4) dotColorHex = v; break;
                            case "dotSize": if (isD) dotSizeRatio = Clamp(dv, 0.08, 0.30); break;
                            case "dot": dotEnabled = v != "0"; break;
                            case "dotStyle": dotStyle = (v == "dot" ? "dot" : (v == "custom" ? "custom" : "paw")); break;
                            case "customCursorId": customCursorId = v ?? ""; break;
                            case "activeModelId": activeModelId = v ?? ""; break;
                            case "dragEnabled": if (isB) dragEnabled = bv; break;
                            case "dragHintCursor": if (isB) dragHintCursor = bv; break;
                            case "guideShown": guideShown = (v == "1" || (isB && bv)); break;
                            case "dragSwing": if (isD) dragSwingScale = Clamp(dv, 0.3, 2.0); break;
                            case "dragRelease": if (isI && iv >= 0 && iv <= 2) dragReleaseMode = iv; break;
                            case "dragHoldSec": if (isD) dragHoldSec = Clamp(dv, 0.5, 8.0); break;
                            case "dragStayRadius": if (isD) dragStayRadius = Clamp(dv, 160, 600); break;
                        }
                    }
                }
            }
        }
        catch { }
    }

    private static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }

    private string InvD(double v) { return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }

    // Coalesce rapid settings writes (slider drags) into one disk write after 350ms idle; flushed on close/exit.
    private System.Windows.Forms.Timer saveDebounceTimer = null;
    private bool settingsDirty = false;

    internal void RequestSaveSettings()
    {
        settingsDirty = true;
        try
        {
            if (saveDebounceTimer == null)
            {
                saveDebounceTimer = new System.Windows.Forms.Timer();
                saveDebounceTimer.Interval = 350;
                saveDebounceTimer.Tick += delegate { FlushPendingSettings(); };
            }
            saveDebounceTimer.Stop();
            saveDebounceTimer.Start();
        }
        catch { }
    }

    internal void FlushPendingSettings()
    {
        if (!settingsDirty) return;
        settingsDirty = false;
        try { if (saveDebounceTimer != null) saveDebounceTimer.Stop(); } catch { }
        SaveSettings();
    }

    internal void SaveSettings()
    {
        settingsDirty = false;
        try
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("coat=").Append(coat).Append('\n');
            sb.Append("px=").Append(petCanvasPx).Append('\n');
            sb.Append("away=").Append(awayEnabled ? "1" : "0").Append('\n');
            sb.Append("circle=").Append(circleEnabled ? "1" : "0").Append('\n');
            sb.Append("dot=").Append(dotEnabled ? "1" : "0").Append('\n');
            sb.Append("maxSpeed=").Append(InvD(maxSpeedBase)).Append('\n');
            sb.Append("gainScale=").Append(InvD(followGainScale)).Append('\n');
            sb.Append("smoothTau=").Append(InvD(smoothTauScale)).Append('\n');
            sb.Append("runSpeed=").Append(InvD(runTriggerSpeed)).Append('\n');
            sb.Append("awaySpeed=").Append(InvD(awaySpeedBase)).Append('\n');
            sb.Append("awayReturnSec=").Append(InvD(awayReturnSec)).Append('\n');
            sb.Append("animSpeed=").Append(InvD(animSpeedScale)).Append('\n');
            sb.Append("idleToSit=").Append(InvD(idleToSitSec)).Append('\n');
            sb.Append("sitToLie=").Append(InvD(sitToLieSec)).Append('\n');
            sb.Append("sleepEnabled=").Append(sleepEnabled).Append('\n');
            sb.Append("randomTrick=").Append(randomTrickEnabled).Append('\n');
            sb.Append("trickSec=").Append(InvD(randomTrickSec)).Append('\n');
            sb.Append("trickStretch=").Append(trickStretchEnabled).Append('\n');
            sb.Append("trickMeow=").Append(trickMeowEnabled).Append('\n');
            sb.Append("trickRoll=").Append(trickRollEnabled).Append('\n');
            sb.Append("trickBelly=").Append(trickBellyEnabled).Append('\n');
            sb.Append("trickTail=").Append(trickTailEnabled).Append('\n');
            sb.Append("trickEat=").Append(trickEatEnabled).Append('\n');
            sb.Append("trickAmp=").Append(InvD(trickAmpScale)).Append('\n');
            sb.Append("scratchMode=").Append(scratchMode).Append('\n');
            sb.Append("trickScratch=").Append(trickScratchEnabled).Append('\n');
            sb.Append("trickLeap=").Append(trickLeapEnabled).Append('\n');
            sb.Append("trickPurr=").Append(trickPurrEnabled).Append('\n');
            sb.Append("trickPounce=").Append(trickPounceEnabled).Append('\n');
            sb.Append("trickFaceWash=").Append(trickFaceWashEnabled).Append('\n');
            sb.Append("trickLoaf=").Append(trickLoafEnabled).Append('\n');
            sb.Append("trickSpin=").Append(trickSpinEnabled).Append('\n');
            sb.Append("trickYawn=").Append(trickYawnEnabled).Append('\n');
            sb.Append("trickBunny=").Append(trickBunnyEnabled).Append('\n');
            sb.Append("leapMinDist=").Append(InvD(leapMinDist)).Append('\n');
            sb.Append("leapProb=").Append(InvD(leapProb)).Append('\n');
            sb.Append("loafStillSec=").Append(InvD(loafStillSec)).Append('\n');
            sb.Append("petSystem=").Append(petSystemEnabled).Append('\n');
            sb.Append("bioEnabled=").Append(bioEnabled).Append('\n');
            sb.Append("bioPreset=").Append(bioPreset).Append('\n');
            sb.Append("bioWake=").Append(bioWakeHour).Append('\n');
            sb.Append("bioSleep=").Append(bioSleepHour).Append('\n');
            sb.Append("bioSimTime=").Append(bioSimTime).Append('\n');
            sb.Append("bioSimHour=").Append(InvD(bioSimHour)).Append('\n');
            sb.Append("petHud=").Append(petHudEnabled).Append('\n');
            sb.Append("sound=").Append(soundEnabled).Append('\n');
            sb.Append("origLeft=").Append(trigLeftClick).Append('\n');
            sb.Append("origRight=").Append(trigRightClick).Append('\n');
            sb.Append("origMiddle=").Append(trigMiddleClick).Append('\n');
            sb.Append("origScroll=").Append(trigScroll).Append('\n');
            sb.Append("origVol=").Append(trigVolume).Append('\n');
            sb.Append("origGentle=").Append(trigGentleShake).Append('\n');
            sb.Append("origHard=").Append(trigHardShake).Append('\n');
            sb.Append("petUiStyle=").Append(petUiStyle).Append('\n');
            sb.Append("petHunger=").Append(InvD(petHunger)).Append('\n');
            sb.Append("petEnergy=").Append(InvD(petEnergy)).Append('\n');
            sb.Append("petMood=").Append(InvD(petMood)).Append('\n');
            sb.Append("petXp=").Append(InvD(petXp)).Append('\n');
            petLastUtcTicks = DateTime.UtcNow.Ticks;
            sb.Append("petLastUtc=").Append(petLastUtcTicks).Append('\n');
            sb.Append("clickPaw=").Append(clickPawEnabled).Append('\n');
            sb.Append("leftMode=").Append(leftClickMode).Append('\n');
            sb.Append("yarnTempo=").Append(InvD(yarnTempoScale)).Append('\n');
            sb.Append("dotColor=").Append(dotColorHex).Append('\n');
            sb.Append("dotSize=").Append(InvD(dotSizeRatio)).Append('\n');
            sb.Append("dotStyle=").Append(dotStyle).Append('\n');
            sb.Append("customCursorId=").Append(customCursorId ?? "").Append('\n');
            sb.Append("activeModelId=").Append(activeModelId ?? "").Append('\n');
            sb.Append("dragEnabled=").Append(dragEnabled).Append('\n');
            sb.Append("dragHintCursor=").Append(dragHintCursor).Append('\n');
            sb.Append("dragSwing=").Append(InvD(dragSwingScale)).Append('\n');
            sb.Append("dragRelease=").Append(dragReleaseMode).Append('\n');
            sb.Append("dragHoldSec=").Append(InvD(dragHoldSec)).Append('\n');
            sb.Append("dragStayRadius=").Append(InvD(dragStayRadius)).Append('\n');
            sb.Append("portalEnabled=").Append(portalEnabled).Append('\n');
            sb.Append("portalSound=").Append(portalSoundEnabled).Append('\n');
            sb.Append("guideShown=").Append(guideShown ? "1" : "0").Append('\n');
            File.WriteAllText(settingsFile, sb.ToString());
        }
        catch { }
    }

    internal void ApplyDotStyleToCursor()
    {
        Color c = Color.White;
        try { c = ColorTranslator.FromHtml(dotColorHex); } catch { }
        if (dotStyle == "custom")
        {
            CursorItem ci = ResolveCustomCursorItem();
            if (ci != null)
            {
                string np = CustomAssetStore.Instance.AbsFromRel(ci.NormalRel);
                string pp = string.IsNullOrEmpty(ci.PressRel) ? null : CustomAssetStore.Instance.AbsFromRel(ci.PressRel);
                cursors.SetCustomCursor(np, pp);
            }
            else
            {
                cursors.SetStyle(c, dotSizeRatio, true, coat);
            }
        }
        else cursors.SetStyle(c, dotSizeRatio, dotStyle == "paw", coat);
    }

    private CursorItem ResolveCustomCursorItem()
    {
        try
        {
            CustomAssetStore store = CustomAssetStore.Instance;
            CursorItem ci = !string.IsNullOrEmpty(customCursorId) ? store.GetCursor(customCursorId) : null;
            if (ci == null)
            {
                List<CursorItem> all = store.GetCursors();
                if (all.Count > 0) ci = all[all.Count - 1];
            }
            return ci;
        }
        catch { return null; }
    }

    internal void SetDotStyle(string style)
    {
        string next = (style == "dot") ? "dot" : (style == "custom" ? "custom" : "paw");
        if (next == "custom" && ResolveCustomCursorItem() == null) next = "paw";
        dotStyle = next;
        ApplyDotStyleToCursor();
        if (dotEnabled && catVisible) cursors.ApplyDot();
        SaveSettings();
        RefreshMenuChecks();
    }

    internal bool SelectCustomCursorPublic(string cursorId)
    {
        CursorItem ci = CustomAssetStore.Instance.GetCursor(cursorId);
        if (ci == null) return false;
        customCursorId = cursorId;
        dotStyle = "custom";
        dotEnabled = true;
        ApplyDotStyleToCursor();
        if (catVisible) cursors.ApplyDot();
        SaveSettings();
        RefreshMenuChecks();
        return true;
    }

    internal bool SetActiveCustomModelPublic(string modelIdOrEmpty)
    {
        string id = string.IsNullOrEmpty(modelIdOrEmpty) ? "" : modelIdOrEmpty;
        if (id.Length > 0 && CustomAssetStore.Instance.GetModel(id) == null) return false;
        activeModelId = id;
        CustomAssetStore.Instance.SetActiveModel(id);
        RefreshCustomAssetsPublic();
        SaveSettings();
        RefreshMenuChecks();
        return true;
    }

    internal void RefreshCustomAssetsPublic()
    {
        ClearFrameCache();
        lock (headBoxLock) headBoxCache.Clear();
        PreloadCurrentClipFrames();
        if (settingsFormRef != null && !settingsFormRef.IsDisposed) settingsFormRef.RefreshFromStudioChange();
    }

    internal void ResetAllToDefaults()
    {
        maxSpeedBase = 1100; followGainScale = 1.0; smoothTauScale = 1.0; runTriggerSpeed = 540;
        awaySpeedBase = 420; awayReturnSec = 3.2; awayEnabled = true; awayMode = false;
        animSpeedScale = 1.0; idleToSitSec = 6.5; sitToLieSec = 9.0; sleepEnabled = true;
        randomTrickEnabled = true; randomTrickSec = 26.0; trickStretchEnabled = true; trickMeowEnabled = true;
        trickRollEnabled = true; trickBellyEnabled = true; trickTailEnabled = true; trickEatEnabled = false; trickAmpScale = 1.0;
        scratchMode = 0;
        trickScratchEnabled = true; trickLeapEnabled = true; trickPurrEnabled = true; trickPounceEnabled = true;
        trickFaceWashEnabled = true; trickLoafEnabled = true; trickSpinEnabled = true; trickYawnEnabled = true; trickBunnyEnabled = true;
        leapMinDist = 450; leapProb = 0.35; loafStillSec = 12;
        leapCooldown = 0; leapSlowWalkTimer = 0; loafCooldown = 6; loafMinHoldTimer = 0; leapFarExcursionRolled = false; leapLiftPx = 0;
        portalEnabled = true; portalSoundEnabled = true;
        if (portalFx != null) { portalFx.PortalEnabled = true; portalFx.PortalSoundEnabled = true; if (portalFx.Active) portalFx.FinishImmediately(coat, null); }
        petSystemEnabled = true;
        bioEnabled = true; bioPreset = 0; bioWakeHour = 7; bioSleepHour = 23; bioSimTime = false; bioSimHour = 8.17; petHudEnabled = true; petUiStyle = 1;
        petHunger = 78; petEnergy = 84; petMood = 86; petXp = 0; petLastUtcTicks = DateTime.UtcNow.Ticks;
        clickPawEnabled = true; leftClickMode = 1; circleEnabled = true; yarnTempoScale = 1.0;
        soundEnabled = true; trigLeftClick = true; trigRightClick = true; trigMiddleClick = true;
        trigScroll = true; trigVolume = true; trigGentleShake = true; trigHardShake = true;
        dotColorHex = "#FFFFFF"; dotSizeRatio = 0.16; dotStyle = "paw";
        dragEnabled = true; dragHintCursor = true; dragSwingScale = 1.0; dragReleaseMode = 0;
        dragHoldSec = 2.0; dragStayRadius = 300;
        SetDotCursorEnabled(true);
        SetPetCanvasPx(380);
        if (coat != "white") SetCoat("white");
        ApplyDotStyleToCursor();
        SaveSettings();
        RefreshMenuChecks();
    }

    internal void SetDotCursorEnabled(bool en)
    {
        if (dotEnabled == en) { RefreshMenuChecks(); return; }
        ToggleDotCursor();
    }

    internal void SetCatVisibleState(bool vis)
    {
        if (catVisible == vis) { RefreshMenuChecks(); return; }
        ToggleCat();
    }

    internal void SetAutoStartState(bool en)
    {
        if (IsAutoStart() != en) ToggleAutoStart();
    }

    internal void SummonYarnBesideCat()
    {
        if (yarnMode) ExitYarnMode(true);
        else { double gx = posX - Math.Sin(heading) * 42 * s, gy = posY + (86 - Math.Cos(heading) * 26) * s; EnterYarnMode(gx + 50 * s, gy + 20 * s); }
    }

    internal void OpenSettingsPanel()
    {
        if (settingsFormRef == null || settingsFormRef.IsDisposed)
        {
            settingsFormRef = new SettingsForm(this);
            settingsFormRef.FormClosed += delegate { settingsFormRef = null; };
        }
        if (!settingsFormRef.Visible) settingsFormRef.Show();
        if (settingsFormRef.WindowState == FormWindowState.Minimized) settingsFormRef.WindowState = FormWindowState.Normal;
        settingsFormRef.Activate();
        settingsFormRef.BringToFront();
    }

    private Icon MakeTrayIcon()
    {
        return AppIcon.Load();
    }

    internal void OpenGuideFromTray()
    {
        try
        {
            GuideForm.ShowGuide(null, 0);
            if (GuideForm.CurrentInstance != null && !GuideForm.CurrentInstance.IsDisposed)
            {
                GuideForm.CurrentInstance.TopMost = true;
                GuideForm.CurrentInstance.Activate();
                GuideForm.CurrentInstance.BringToFront();
            }
        }
        catch { }
    }

    private void ShowOnboardingGuideOnce()
    {
        if (guideShown) return;
        guideShown = true;
        try { SaveSettings(); } catch { }
        OpenGuideFromTray();
    }

    private void BuildTray()
    {
        menu = new ContextMenuStrip();
        menu.Opening += delegate { RefreshMenuChecks(); };
        itemSettings = new ToolStripMenuItem("打开设置面板（预览与自定义）…");
        itemSettings.Font = new Font(menu.Font, FontStyle.Bold);
        itemSettings.Click += delegate { OpenSettingsPanel(); };
        menu.Items.Add(itemSettings);
        itemGuide = new ToolStripMenuItem("新手玩法指南");
        itemGuide.Font = new Font(menu.Font, FontStyle.Bold);
        itemGuide.Click += delegate { OpenGuideFromTray(); };
        menu.Items.Add(itemGuide);
        itemFeedNow = new ToolStripMenuItem("立即喂小猫一顿");
        itemFeedNow.Click += delegate { FeedPetPublic(); };
        menu.Items.Add(itemFeedNow);
        ToolStripMenuItem itemPatNow = new ToolStripMenuItem("摸一摸小猫的头");
        itemPatNow.Click += delegate { PatPetPublic(); };
        menu.Items.Add(itemPatNow);
        menu.Items.Add(new ToolStripSeparator());
        string[] labels = { "白猫 (White cat)", "黑猫 (Black cat)", "橘猫 (Orange cat)" };
        string[] keys = { "white", "black", "orange" };
        coatItems = new ToolStripMenuItem[3];
        for (int i = 0; i < 3; i++)
        {
            string k = keys[i];
            ToolStripMenuItem item = new ToolStripMenuItem(labels[i]);
            item.Click += delegate { RequestCoatChange(k); };
            menu.Items.Add(item);
            coatItems[i] = item;
        }
        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem sizeMenu = new ToolStripMenuItem("小猫大小");
        string[] sizeLabels = { "迷你", "稍小（推荐）", "原版大小" };
        sizeItems = new ToolStripMenuItem[3];
        for (int i = 0; i < 3; i++)
        {
            int spx = sizePixels[i];
            ToolStripMenuItem si = new ToolStripMenuItem(sizeLabels[i]);
            si.Click += delegate { SetPetCanvasPx(spx); };
            sizeMenu.DropDownItems.Add(si);
            sizeItems[i] = si;
        }
        menu.Items.Add(sizeMenu);
        itemVisible = new ToolStripMenuItem("显示小猫 (Ctrl+Alt+C)");
        itemVisible.Click += delegate { ToggleCat(); };
        menu.Items.Add(itemVisible);
        itemDot = new ToolStripMenuItem("启用替换系统光标");
        itemDot.Click += delegate { ToggleDotCursor(); };
        menu.Items.Add(itemDot);
        ToolStripMenuItem dotStyleMenu = new ToolStripMenuItem("光标样式");
        ToolStripMenuItem dsPaw = new ToolStripMenuItem("猫爪光标（随猫肤色变色）");
        dsPaw.Click += delegate { SetDotStyle("paw"); };
        ToolStripMenuItem dsDot = new ToolStripMenuItem("经典小圆点光标");
        dsDot.Click += delegate { SetDotStyle("dot"); };
        ToolStripMenuItem dsCustom = new ToolStripMenuItem("自定义光标（来自工坊）");
        dsCustom.Click += delegate { SetDotStyle("custom"); };
        dotStyleMenu.DropDownItems.Add(dsPaw);
        dotStyleMenu.DropDownItems.Add(dsDot);
        dotStyleMenu.DropDownItems.Add(dsCustom);
        menu.Items.Add(dotStyleMenu);

        ToolStripMenuItem modelTrayMenu = new ToolStripMenuItem("外观包（皮肤套装）");
        modelTrayMenu.DropDownOpening += delegate
        {
            modelTrayMenu.DropDownItems.Clear();
            ToolStripMenuItem noneMi = new ToolStripMenuItem("关闭外观包（用内置猫）");
            noneMi.Checked = string.IsNullOrEmpty(activeModelId);
            noneMi.Click += delegate { SetActiveCustomModelPublic(""); };
            modelTrayMenu.DropDownItems.Add(noneMi);
            foreach (CustomModelItem m in CustomAssetStore.Instance.GetModels())
            {
                string mid = m.Id;
                ToolStripMenuItem mi = new ToolStripMenuItem(m.Name);
                mi.Checked = activeModelId == mid;
                mi.Click += delegate { SetActiveCustomModelPublic(mid); };
                modelTrayMenu.DropDownItems.Add(mi);
            }
            modelTrayMenu.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem goM = new ToolStripMenuItem("去工坊管理外观包…");
            goM.Click += delegate { OpenStudioFromTray(3); };
            modelTrayMenu.DropDownItems.Add(goM);
        };
        menu.Items.Add(modelTrayMenu);

        ToolStripMenuItem customActTray = new ToolStripMenuItem("点播自定义动作");
        customActTray.DropDownOpening += delegate
        {
            customActTray.DropDownItems.Clear();
            int cnt = 0;
            foreach (CustomActionItem a in CustomAssetStore.Instance.GetCustomActions())
            {
                if (!a.Enabled) continue;
                string aid = a.Id;
                ToolStripMenuItem mi = new ToolStripMenuItem(a.Title);
                mi.Click += delegate { RequestPlayCustomAction(aid); };
                customActTray.DropDownItems.Add(mi);
                cnt++;
            }
            if (cnt == 0)
            {
                ToolStripMenuItem emptyMi = new ToolStripMenuItem("（还没导入自定义动作）") { Enabled = false };
                customActTray.DropDownItems.Add(emptyMi);
            }
            customActTray.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem goA = new ToolStripMenuItem("去工坊导入动作…");
            goA.Click += delegate { OpenStudioFromTray(2); };
            customActTray.DropDownItems.Add(goA);
        };
        menu.Items.Add(customActTray);
        itemAway = new ToolStripMenuItem("打字时躲到一边玩");
        itemAway.Click += delegate { awayEnabled = !awayEnabled; if (!awayEnabled) awayMode = false; SaveSettings(); RefreshMenuChecks(); };
        menu.Items.Add(itemAway);
        itemCircle = new ToolStripMenuItem("Ctrl+Shift+左键 放下毛线球");
        itemCircle.Click += delegate { circleEnabled = !circleEnabled; SaveSettings(); RefreshMenuChecks(); };
        menu.Items.Add(itemCircle);
        ToolStripMenuItem itemFixHooks = new ToolStripMenuItem("修复鼠标交互（放球/点猫没反应时点此）");
        itemFixHooks.Click += delegate { RequestHookReinstall("manual tray repair"); ShowBubble("鼠标交互已修复", 2.0); };
        menu.Items.Add(itemFixHooks);
        itemYarnNow = new ToolStripMenuItem("在猫身边放毛线球 / 收回毛线球");
        itemYarnNow.Click += delegate
        {
            if (yarnMode) ExitYarnMode(true);
            else { double gx = posX - Math.Sin(heading) * 42 * s, gy = posY + (86 - Math.Cos(heading) * 26) * s; EnterYarnMode(gx + 50 * s, gy + 20 * s); }
        };
        menu.Items.Add(itemYarnNow);
        itemAuto = new ToolStripMenuItem("开机自动启动");
        itemAuto.Click += delegate { ToggleAutoStart(); };
        menu.Items.Add(itemAuto);
        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem exitItem = new ToolStripMenuItem("退出并恢复默认鼠标");
        exitItem.Click += delegate { Application.Exit(); };
        menu.Items.Add(exitItem);

        tray = new NotifyIcon();
        tray.Icon = MakeTrayIcon();
        tray.Text = "Cat Cursor v" + VersionInfo.CurrentVersion + " 桌面小猫（左键设置 · 右键菜单）";
        tray.ContextMenuStrip = menu;
        tray.MouseUp += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OpenSettingsPanel(); };
        tray.Visible = true;
        RefreshMenuChecks();
    }

    internal void RefreshMenuChecks()
    {
        if (menu == null) return;
        string[] keys = { "white", "black", "orange" };
        for (int i = 0; i < coatItems.Length; i++) coatItems[i].Checked = coat == keys[i];
        itemVisible.Checked = catVisible;
        itemDot.Checked = dotEnabled;
        itemDot.Text = dotEnabled ? "关闭自定义系统光标（恢复系统箭头）" : "启用自定义系统光标";
        if (itemAway != null) itemAway.Checked = awayEnabled;
        if (itemCircle != null) itemCircle.Checked = circleEnabled;
        if (itemYarnNow != null) itemYarnNow.Checked = yarnMode;
        if (itemFeedNow != null) itemFeedNow.Visible = petSystemEnabled;
        itemAuto.Checked = IsAutoStart();
        if (sizeItems != null)
            for (int i = 0; i < sizeItems.Length; i++) sizeItems[i].Checked = petCanvasPx == sizePixels[i];
    }

    private bool IsAutoStart()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", false))
            {
                return k != null && k.GetValue("CatCursorPet") != null;
            }
        }
        catch { return false; }
    }

    private void ToggleAutoStart()
    {
        try
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
            {
                if (k == null) return;
                if (IsAutoStart()) k.DeleteValue("CatCursorPet", false);
                else k.SetValue("CatCursorPet", "\"" + Application.ExecutablePath + "\"");
            }
        }
        catch { }
        RefreshMenuChecks();
    }

    public void ToggleCat()
    {
        catVisible = !catVisible;
        if (catVisible)
        {
            Native.ShowWindow(win.Handle, Native.SW_SHOWNOACTIVATE);
            if (dotEnabled) cursors.ApplyDot();
        }
        else
        {
            if (dragging || dragPending) CancelDragState();
            stayPutActive = false;
            if (yarnMode) ExitYarnMode(false);
            Native.ShowWindow(win.Handle, Native.SW_HIDE);
            if (cursors.DotApplied) cursors.RestoreOriginal();
        }
        RefreshMenuChecks();
    }

    private void ToggleDotCursor()
    {
        dotEnabled = !dotEnabled;
        if (dotEnabled && catVisible) cursors.ApplyDot();
        else if (cursors.DotApplied) cursors.RestoreOriginal();
        RefreshMenuChecks();
    }

    internal void RequestCoatChangePublic(string target) { RequestCoatChange(target); }
    private System.Media.SoundPlayer sndPreviewLaowu;
    private MemoryStream msPreviewLaowu;
    private void OpenStudioFromTray(int sub)
    {
        OpenSettingsPanel();
        if (settingsFormRef != null && !settingsFormRef.IsDisposed)
        {
            settingsFormRef.SetPageIndex(5);
            settingsFormRef.SetStudioSubIndex(sub);
        }
    }

    internal void PlayLaowuPreviewPublic()
    {
        if (portalMuteForTest) return;
        EnsureAudio();
        if (audio != null) { audio.PreviewSlot("laowu_one"); return; }
    }

    internal void RequestCoatChange(string target)
    {
        if (target != "white" && target != "black" && target != "orange") return;
        if (portalFx == null) { if (target != coat) SetCoat(target); return; }
        portalFx.PortalEnabled = portalEnabled;
        portalFx.PortalSoundEnabled = portalSoundEnabled;
        portalFx.MuteSoundsForTest = portalMuteForTest || runSelfTestSeconds > 0;

        if (portalFx.Active)
        {
            if (!portalEnabled)
            {
                portalFx.FinishImmediately(target, delegate(string c) { SetCoat(c); });
                RefreshMenuChecks();
                return;
            }
            if (target == portalFx.ToCoat) return;
            portalFx.QueuedCoat = target;
            Log("Portal swap queued next target=" + target);
            return;
        }
        if (!portalEnabled || target == coat)
        {
            if (target != coat) SetCoat(target);
            return;
        }
        StartPortalSwapNow(target);
    }

    private void StartPortalSwapNow(string target)
    {
        portalFreezeX = posX; portalFreezeY = posY; portalFreezeHeading = heading;
        dragPending = false; dragDemoActive = false; testHoldDragButton = false;
        if (dragging) EndDrag();
        if (yarnMode) ExitYarnMode(false);
        awayMode = false; stayPutActive = false; resumeHoldClock = 0;
        bioMealPlayTimer = 0; pendingPostMealWash = false; pendingDemoClip = null;
        loafMinHoldTimer = 0; leapSlowWalkTimer = 0; pendingPaw = 0; bubbleClock = 0;
        SetClip("idle"); clipClock = 0;
        portalFx.PortalEnabled = portalEnabled;
        portalFx.PortalSoundEnabled = portalSoundEnabled;
        portalFx.MuteSoundsForTest = portalMuteForTest || runSelfTestSeconds > 0;
        portalFx.Begin(coat, target);
        Log("Portal swap start " + coat + " -> " + target);
    }

    internal void SetPortalEnabledState(bool v)
    {
        portalEnabled = v;
        if (portalFx != null)
        {
            portalFx.PortalEnabled = v;
            if (!v && portalFx.Active)
                portalFx.FinishImmediately(null, delegate(string c) { SetCoat(c); });
        }
        RefreshMenuChecks();
        SaveSettings();
    }

    internal void SetPortalSoundEnabledState(bool v)
    {
        portalSoundEnabled = v;
        if (portalFx != null) portalFx.PortalSoundEnabled = v;
        SaveSettings();
    }

    internal void SetCoat(string c)
    {
        if (c != "white" && c != "black" && c != "orange") c = "white";
        bool modelWasOn = !string.IsNullOrEmpty(activeModelId);
        if (modelWasOn)
        {
            activeModelId = "";
            try { CustomAssetStore.Instance.SetActiveModel(""); CustomAssetStore.NotifyAssetChanged(); } catch { }
        }
        coat = c;
        ClearFrameCache();
        if (tray != null) { tray.Icon.Dispose(); tray.Icon = MakeTrayIcon(); }
        if (cursors != null && (cursors.IsPawStyle || cursors.IsCustomStyle)) ApplyDotStyleToCursor();
        SaveSettings();
        RefreshMenuChecks();
        PreloadCurrentClipFrames();
    }

    private void ClearFrameCache()
    {
        foreach (Bitmap[] arr in frameCache.Values)
            foreach (Bitmap b in arr) if (b != null) b.Dispose();
        frameCache.Clear();
        lruKeys.Clear();
        try { lock (headBoxLock) headBoxCache.Clear(); } catch { }
    }

    // Resolve exact sprite direction index for a clip: 4-dir clips use symmetric front/right/back/left sectors
    // (centered on 0, pi/2, pi, -pi/2) instead of 'd8 & ~1' which snapped h in [-0.39,-1.18] all the way to pure left (6).
    private static int ResolveDir8(string clip, double h)
    {
        ClipDef cd = Clips.All.ContainsKey(clip) ? Clips.All[clip] : Clips.All["idle"];
        if (cd.NDirs == 4)
            return (((int)Math.Round(h / (Math.PI * 0.5)) % 4) + 4) % 4 * 2;
        return ((int)Math.Round(h / (Math.PI / 4.0)) % 8 + 8) % 8;
    }

    private Bitmap[] GetClipFrames(string clip, int dir8)
    {
        if (!Clips.All.ContainsKey(clip)) clip = "idle";
        ClipDef def = Clips.All[clip];
        if (dir8 < 0 || dir8 > 7) dir8 = ((dir8 % 8) + 8) % 8;
        int d = def.NDirs == 4 ? (dir8 & ~1) : dir8;
        string key = AssetResolver.AssetStamp + "|" + clip + "_" + d + "_" + ResolveEffectiveCoatForKey();
        Bitmap[] arr;
        if (frameCache.TryGetValue(key, out arr))
        {
            lruKeys.Remove(key); lruKeys.Add(key);
            return arr;
        }
        arr = new Bitmap[Math.Max(1, def.Count)];
        List<string> paths = AssetResolver.ResolveFramePaths(framesDir, coat, clip, dir8, def);
        for (int i = 0; i < arr.Length; i++)
        {
            string fp = (paths != null && i < paths.Count) ? paths[i] : null;
            Bitmap b = SettingsForm.LoadBmpUnlocked(fp);
            if (b == null && i > 0) b = arr[i - 1];
            arr[i] = b;
        }
        // Fill any leading nulls from the first valid frame; ultimate fallback to idle front
        Bitmap firstValid = null;
        for (int i = 0; i < arr.Length; i++) if (arr[i] != null) { firstValid = arr[i]; break; }
        for (int i = 0; i < arr.Length; i++) if (arr[i] == null) arr[i] = firstValid;
        if (firstValid == null && clip != "idle")
        {
            foreach (Bitmap b0 in arr) if (b0 != null) b0.Dispose();
            return GetClipFrames("idle", 0);
        }
        frameCache[key] = arr;
        lruKeys.Add(key);
        while (lruKeys.Count > 16)
        {
            string oldKey = lruKeys[0]; lruKeys.RemoveAt(0);
            Bitmap[] oldArr;
            if (frameCache.TryGetValue(oldKey, out oldArr))
            {
                foreach (Bitmap b in oldArr) if (b != null && Array.IndexOf(arr, b) < 0) b.Dispose();
                frameCache.Remove(oldKey);
            }
        }
        return arr;
    }

    private string ResolveEffectiveCoatForKey()
    {
        string eff = AssetResolver.ResolveEffectiveCoat(coat);
        return eff + (AssetResolver.GetActiveModel() != null ? ("@" + AssetResolver.GetActiveModel().Id) : "");
    }

    private void PreloadCurrentClipFrames()
    {
        GetClipFrames(curClip, ResolveDir8(curClip, heading));
    }

    private IntPtr LowLevelKeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (uint)wParam.ToInt64() == Native.WM_KEYDOWN)
        {
            Native.KBDLLHOOKSTRUCT k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
            uint vk = k.vkCode;
            bool ctrlAlt = ((GetAsyncKeyState(0x11) & 0x8000) != 0) || ((GetAsyncKeyState(0x12) & 0x8000) != 0);
            // Ignore pure modifiers, system shortcuts, F1-F12 so hotkeys/Ctrl+C don't count as typing
            bool isTypingKey = (vk >= 0x30 && vk <= 0x5A) || vk == 0x08 || vk == 0x09 || vk == 0x0D || vk == 0x20 || vk == 0x2E ||
                               (vk >= 0x25 && vk <= 0x28) || (vk >= 0x60 && vk <= 0x6F) || (vk >= 0xBA && vk <= 0xC0) || (vk >= 0xDB && vk <= 0xDF);
            if (isTypingKey && !ctrlAlt) lastTypeMs = Environment.TickCount;
        }
        return Native.CallNextHookEx(kbHookHandle, nCode, wParam, lParam);
    }

    private Native.POINT GetEffectiveCursorPos()
    {
        Native.POINT p;
        Native.GetCursorPos(out p);
        if (testVirtualMouse) { p.X = (int)Math.Round(vmCursorX); p.Y = (int)Math.Round(vmCursorY); }
        return p;
    }

    private void SetTestCursor(double x, double y)
    {
        if (testVirtualMouse) { vmCursorX = x; vmCursorY = y; }
        else Native.SetCursorPos((int)Math.Round(x), (int)Math.Round(y));
    }

    private void StartDedicatedHookThread()
    {
        if (hookProc == null) hookProc = new Native.LowLevelProc(LowLevelMouseCallback);
        if (kbHookProc == null) kbHookProc = new Native.LowLevelProc(LowLevelKeyboardCallback);
        if (hookThread != null && hookThread.IsAlive && hookThreadId != 0)
        {
            RequestHookReinstall("ensure alive hook thread");
            return;
        }
        try { hookThreadReady.Reset(); } catch { }
        hookThread = new Thread(HookThreadMain);
        hookThread.IsBackground = true;
        hookThread.Name = "CatCursorHookPump";
        try { hookThread.SetApartmentState(ApartmentState.MTA); } catch { }
        hookThread.Start();
        try { hookThreadReady.Wait(3000); } catch { }
    }

    private void HookThreadMain()
    {
        int tid = (int)Native.GetCurrentThreadId();
        hookThreadId = tid;
        lock (hookSync)
        {
            InstallHooksOnHookThreadNoLock();
        }
        hookThreadReady.Set();

        Native.MSG msg;
        while (!cleanedUp)
        {
            int r = Native.GetMessage(out msg, IntPtr.Zero, 0, 0);
            if (r <= 0) break;
            if (msg.message == WM_APP_HOOK_REINSTALL)
            {
                string reason = pendingHookReinstallReason;
                if (string.IsNullOrEmpty(reason)) reason = "thread msg reinstall";
                lock (hookSync)
                {
                    ReinstallHooksOnHookThreadNoLock(reason);
                }
                continue;
            }
            Native.TranslateMessage(ref msg);
            Native.DispatchMessage(ref msg);
        }
        lock (hookSync) { UninstallHooksNoLock(); }
        hookThreadId = 0;
    }

    private void InstallHooksOnHookThreadNoLock()
    {
        UninstallHooksNoLock();
        IntPtr hMod = Native.GetModuleHandle(null);
        IntPtr mh = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, hookProc, hMod, 0);
        IntPtr kh = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, kbHookProc, hMod, 0);
        lock (hookHandleAssignLock) { hookHandle = mh; kbHookHandle = kh; }
        lastHookInstallOk = (mh != IntPtr.Zero && kh != IntPtr.Zero) ? 1 : 0;
    }

    private void UninstallHooksNoLock()
    {
        IntPtr mh, kh;
        lock (hookHandleAssignLock)
        {
            mh = hookHandle; kh = kbHookHandle;
            hookHandle = IntPtr.Zero; kbHookHandle = IntPtr.Zero;
        }
        if (mh != IntPtr.Zero) { try { Native.UnhookWindowsHookEx(mh); } catch { } }
        if (kh != IntPtr.Zero) { try { Native.UnhookWindowsHookEx(kh); } catch { } }
    }

    private void ReinstallHooksOnHookThreadNoLock(string reason)
    {
        // Reset transient press/swallow flags so a hook reinstall never leaves the left button stuck.
        hookLeftDownSeen = false;
        leftDown = false;
        swallowedLeftHeld = false;
        swallowDragLeftUp = false;
        swallowYarnLeftUp = false;
        dragPending = false;
        yarnBallHeld = false;
        yarnDragMoved = false;
        pendingPaw = 0;
        InstallHooksOnHookThreadNoLock();
        hookSelfHealCount++;
        try
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " | " + reason
                + " | hookThreadId=" + Native.GetCurrentThreadId()
                + " | ok=" + (lastHookInstallOk == 1 ? "1" : "0")
                + " | healCount=" + hookSelfHealCount + "\r\n";
            File.AppendAllText(Path.Combine(baseDir, "hook_selfheal.log"), line, new System.Text.UTF8Encoding(false));
        }
        catch { }
        Log("Hook reinstall (" + reason + ") ok=" + (lastHookInstallOk == 1));
    }

    internal void RequestHookReinstall(string reason)
    {
        if (cleanedUp) return;
        lock (hookThreadStartLock)
        {
            int tid = hookThreadId;
            if (tid != 0 && hookThread != null && hookThread.IsAlive)
            {
                pendingHookReinstallReason = reason;
                if (Native.PostThreadMessage((uint)tid, WM_APP_HOOK_REINSTALL, IntPtr.Zero, IntPtr.Zero))
                    return;
            }
            // Hook thread died or its message queue is gone: start a fresh dedicated hook thread (installs idempotently).
            StartDedicatedHookThread();
        }
    }

    private void StopHookThreadAndUninstall()
    {
        lock (hookThreadStartLock)
        {
            Thread th = hookThread;
            int tid = hookThreadId;
            if (th != null && th.IsAlive && tid != 0)
            {
                Native.PostThreadMessage((uint)tid, Native.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
                try { th.Join(800); } catch { }
            }
            lock (hookSync) { UninstallHooksNoLock(); }
            hookThreadId = 0;
            hookThread = null;
        }
    }

    internal void SimulateSystemDropMouseHookForTest()
    {
        IntPtr mh;
        lock (hookHandleAssignLock) { mh = hookHandle; }
        if (mh != IntPtr.Zero) { try { Native.UnhookWindowsHookEx(mh); } catch { } }
        // Deliberately keep hookHandle non-zero and lastHookInstallOk == 1: real Windows silent hook removal
        // never tells user-mode variables that the hook is gone.
    }

    internal int GetHookSelfHealCountForTest() { return hookSelfHealCount; }
    internal int GetMouseHookMsgCountForTest() { return mouseHookMsgCount; }
    internal int GetHookThreadIdForTest() { return hookThreadId; }

    private void CheckMouseHookWatchdog()
    {
        if (cleanedUp || origAutoTestIsolate) return;
        if (runSelfTestSeconds > 0 && !allowWatchdogInSelfTest) return;
        int now = Environment.TickCount;
        if (now < watchdogNextCheckMs) return;
        watchdogNextCheckMs = now + 500;

        Native.POINT cp; Native.GetCursorPos(out cp);
        int curCount = mouseHookMsgCount;
        bool leftPhys = (GetAsyncKeyState(1) & 0x8000) != 0;

        if (now < watchdogCooldownUntilMs)
        {
            lastWatchdogMouseMsgCount = curCount;
            lastWatchdogCursorX = cp.X; lastWatchdogCursorY = cp.Y;
            lastWatchdogLeftPhys = leftPhys;
            watchdogStaleCount = 0;
            return;
        }

        int dx = cp.X - lastWatchdogCursorX, dy = cp.Y - lastWatchdogCursorY;
        bool cursorMoved = (dx * (long)dx + dy * (long)dy) > 36L;
        bool hookActive = curCount != lastWatchdogMouseMsgCount;

        if (!hookActive && (cursorMoved || leftPhys != lastWatchdogLeftPhys)) watchdogStaleCount++;
        else if (hookActive) watchdogStaleCount = 0;

        lastWatchdogMouseMsgCount = curCount;
        lastWatchdogCursorX = cp.X; lastWatchdogCursorY = cp.Y;
        lastWatchdogLeftPhys = leftPhys;

        // Condition A: cursor moved or physical left key changed, yet mouse hook callback never fired (>=1s streak).
        // Condition B: hook handle became zero unexpectedly outside self-test.
        bool handleUnexpectedlyZero = (hookHandle == IntPtr.Zero && lastHookInstallOk == 1 && runSelfTestSeconds <= 0);
        // Never auto-reinstall while left button is held so a false positive can never interrupt a drag.
        if (!leftPhys && !leftDown && (watchdogStaleCount >= 2 || (handleUnexpectedlyZero && curCount == lastWatchdogMouseMsgCount)))
        {
            string reason = !hookActive ? "watchdog: input active but mouse hook silent" : "watchdog: hook handle zero";
            watchdogStaleCount = 0;
            watchdogCooldownUntilMs = now + 15000;
            RequestHookReinstall(reason);
        }
    }

    private bool IsOnDedicatedHookThread()
    {
        int tid = hookThreadId;
        return tid != 0 && Native.GetCurrentThreadId() == (uint)tid;
    }

    private void RequestEndDragFromHook()
    {
        if (!dragging) return;
        if (IsOnDedicatedHookThread() && !inSyntheticHookCall) pendingEndDragFromHook = true;
        else EndDrag();
    }

    private bool IsYarnHotkeyHeld()
    {
        if (testForceCtrlShift) return true;
        bool ctrl = ((GetAsyncKeyState(0x11) & 0x8000) != 0)
            || ((GetAsyncKeyState(0xA2) & 0x8000) != 0)
            || ((GetAsyncKeyState(0xA3) & 0x8000) != 0);
        bool shift = ((GetAsyncKeyState(0x10) & 0x8000) != 0)
            || ((GetAsyncKeyState(0xA0) & 0x8000) != 0)
            || ((GetAsyncKeyState(0xA1) & 0x8000) != 0);
        return ctrl && shift;
    }

    private volatile bool origAutoTestIsolate = false;
    private volatile bool testVirtualMouse = false;
    private double vmCursorX = 0, vmCursorY = 0;
    private bool inSyntheticHookCall = false;

    private IntPtr LowLevelMouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            System.Threading.Interlocked.Increment(ref mouseHookMsgCount);
            if (origAutoTestIsolate && !inSyntheticHookCall) return Native.CallNextHookEx(hookHandle, nCode, wParam, lParam);
            uint msg = (uint)wParam.ToInt64();
            if (msg == Native.WM_LBUTTONDOWN)
            {
                if (hookLeftDownSeen)
                {
                    // Previous physical LEFT DOWN never saw a matching UP (event lost / swallowed externally).
                    // Self-heal before handling this new click so stale swallow flags never lock the left button.
                    hookLeftDownSeen = false;
                    try { if (dragging) RequestEndDragFromHook(); } catch { }
                    swallowDragLeftUp = false;
                    swallowYarnLeftUp = false;
                    swallowedLeftHeld = false;
                    dragPending = false;
                    yarnBallHeld = false;
                }
                hookLeftDownSeen = true;
                dbgLDowns++;
                hookDownSeen++;
                int mx = Marshal.ReadInt32(lParam, 0), my = Marshal.ReadInt32(lParam, 4);
                if (catVisible && runSelfTestSeconds <= 0 && !yarnMode)
                {
                    int nowClickMs = Environment.TickCount;
                    int cdx = mx - lastLeftClickX, cdy = my - lastLeftClickY;
                    if (lastLeftClickTickMs > 0 && nowClickMs - lastLeftClickTickMs < 360 && cdx * cdx + cdy * cdy < 14 * 14 && HitCatBody(mx, my))
                        System.Threading.Interlocked.Increment(ref customDoubleCatPending);
                    lastLeftClickTickMs = nowClickMs; lastLeftClickX = mx; lastLeftClickY = my;
                }
                if (yarnMode && catVisible && HitYarnBall(mx, my))
                {
                    // Hold to drag yarn ball (Drag yarn); a clean click without movement recalls the cat & meows
                    swallowYarnLeftUp = true;
                    swallowedLeftHeld = true;
                    yarnBallHeld = true; yarnDragMoved = false;
                    yarnDragStartX = mx; yarnDragStartY = my;
                    yarnGrabOffX = mx - (yarnHomeX + ballOffX); yarnGrabOffY = my - (yarnHomeY + ballOffY);
                    yarnDragSmoothX = yarnHomeX; yarnDragSmoothY = yarnHomeY;
                    yarnDragVelX = 0; yarnDragVelY = 0;
                    yarnHoldStartSec = DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;
                    leftDown = false; pendingPaw = 0;
                    return (IntPtr)1;
                }
                if (circleEnabled && catVisible && IsYarnHotkeyHeld())
                {
                    // Ctrl+Shift+Left click places (or re-places) the yarn ball right where clicked
                    swallowYarnLeftUp = true;
                    pendingYarnPlaceX = mx; pendingYarnPlaceY = my; pendingYarnPlace = true;
                    leftDown = false; pendingPaw = 0;
                    lastBtnMs = Environment.TickCount;
                    return (IntPtr)1;
                }
                if (yarnMode && dragEnabled && catVisible && !dragging && !dragPending &&
                    (testVirtualMouse || ((GetAsyncKeyState(0x11) & 0x8000) == 0 && (GetAsyncKeyState(0x12) & 0x8000) == 0)) &&
                    (portalFx == null || !portalFx.Active) && HitCatHead(mx, my))
                {
                    // Grab cat by its head: swallow click pair so desktop icons/windows underneath never get clicked.
                    // Judge solely by fresh geometry HitCatHead(mx,my) (no stale headHoverActive gate).
                    double vcx0, vcy0, vrx0, vry0;
                    GetCurrentVisualHeadBox(out vcx0, out vcy0, out vrx0, out vry0);
                    double hcx0 = lastRenderWinX + vcx0 * s, hcy0 = lastRenderWinY + vcy0 * s;
                    dragGrabRelVX = Clamp(mx - hcx0, -16.0 * s, 16.0 * s);
                    dragGrabRelVY = Clamp(my - hcy0, -14.0 * s, 14.0 * s);
                    dragStartMx = mx; dragStartMy = my;
                    dragPendingStartMs = Environment.TickCount;
                    swallowDragLeftUp = true; dragPending = true;
                    swallowedLeftHeld = true;
                    dragGrabDx = posX - mx; dragGrabDy = posY - my;
                    leftDown = false; pendingPaw = 0; stayPutActive = false;
                    pendingHeadPat = false;
                    return (IntPtr)1;
                }
                lastBtnMs = Environment.TickCount;
                if (clickPawEnabled && trigLeftClick) pendingPaw = 1;
                leftDown = true; idleClock = 0; stayPutActive = false;
            }
            else if (msg == Native.WM_LBUTTONUP)
            {
                hookLeftDownSeen = false;
                swallowedLeftHeld = false; // always clear hold on real UP before any early return
                hookUpSeen++;
                // Snapshot and clear BOTH swallow flags up front: a single UP must clear all of them even when both were set.
                bool hadSwallowDrag = swallowDragLeftUp;
                bool hadSwallowYarn = swallowYarnLeftUp;
                swallowDragLeftUp = false;
                swallowYarnLeftUp = false;
                if (hadSwallowDrag)
                {
                    leftDown = false;
                    if (dragging) RequestEndDragFromHook();
                    else if (dragPending) { dragPending = false; pendingHeadPat = true; }
                    if (hadSwallowYarn) { if (yarnBallHeld && !yarnDragMoved && yarnMode) pendingExitYarn = true; yarnBallHeld = false; }
                    return (IntPtr)1;
                }
                if (hadSwallowYarn)
                {
                    leftDown = false;
                    if (yarnBallHeld && !yarnDragMoved && yarnMode) pendingExitYarn = true;
                    yarnBallHeld = false;
                    return (IntPtr)1;
                }
                leftDown = false;
            }
            else if (msg == Native.WM_RBUTTONDOWN || msg == Native.WM_MBUTTONDOWN)
            {
                lastBtnMs = Environment.TickCount;
                if (msg == Native.WM_RBUTTONDOWN) { if (clickPawEnabled && trigRightClick) pendingPaw = 2; idleClock = 0; }
                else { if (clickPawEnabled && trigMiddleClick) pendingPaw = 3; idleClock = 0; if (runSelfTestSeconds <= 0) System.Threading.Interlocked.Increment(ref customMiddleClicksPending); }
            }
            else if (msg == WM_MOUSEWHEEL_MSG)
            {
                if (lParam != IntPtr.Zero)
                {
                    int delta = (short)((Marshal.ReadInt32(lParam, 8) >> 16) & 0xFFFF);
                    pendingWheelDelta += delta;
                }
            }
        }
        return Native.CallNextHookEx(hookHandle, nCode, wParam, lParam);
    }

    private bool HitCatBody(double x, double y)
    {
        double dx = x - lastCatGroundX, dy = y - lastCatGroundY;
        return dx >= -74 * s && dx <= 70 * s && dy >= -134 * s && dy <= 12 * s;
    }

    internal void GetHeadCanvasCenter(out double hx, out double hy)
    {
        double cx, cy, rx, ry;
        GetCurrentVisualHeadBox(out cx, out cy, out rx, out ry);
        hx = cx; hy = cy;
    }

    private void GetHeadAnchorAndRadii(out double hx, out double hy, out double rxOut, out double ryOut)
    {
        double cx, cy, rx, ry;
        GetCurrentVisualHeadBox(out cx, out cy, out rx, out ry);
        hx = cx; hy = cy; rxOut = rx; ryOut = ry;
    }

    private void GetFrameIndexInfo(string clip, out int ndir, out int idx, out int baseIdx)
    {
        ClipDef cur = Clips.All.ContainsKey(clip) ? Clips.All[clip] : Clips.All["idle"];
        ndir = ResolveDir8(clip, heading);
        double dur = cur.Duration > 0.01 ? cur.Duration : 1.0;
        double localT = clipClock * cur.Speed;
        double phase = cur.Loop ? ((localT % dur + dur) % dur) / dur : Math.Min(0.9999, Math.Max(0.0, localT / dur));
        idx = (int)(phase * cur.Count);
        if (idx < 0) idx = 0; if (idx >= cur.Count) idx = cur.Count - 1;
        baseIdx = Math.Min(19, Math.Max(0, (idx * 20) / Math.Max(1, cur.Count)));
    }

    // Thread-safe (usable from mouse hook thread): reads cache under short lock; falls back to anchor formula without touching GDI/frameCache.
    private void GetCurrentVisualHeadBox(out double cx, out double cy, out double rx, out double ry)
    {
        int ndir, idx, baseIdx;
        GetFrameIndexInfo(curClip, out ndir, out idx, out baseIdx);
        GetVisualBoxCached(curClip, ndir, idx, out cx, out cy, out rx, out ry);
    }

    private void GetVisualBoxCached(string clip, int ndir, int idx, out double cx, out double cy, out double rx, out double ry)
    {
        string key = coat + "|" + clip + "|" + ndir + "|" + idx;
        float[] v = null;
        lock (headBoxLock) { if (!headBoxCache.TryGetValue(key, out v)) v = null; }
        if (v != null) { cx = v[0]; cy = v[1]; rx = v[2]; ry = v[3]; return; }
        // Formula fallback (close to visual head: slightly above bone pivot near jaw/neck)
        float hx = 150f, hy = 165f, hrx = 28f, hry = 32f;
        HeadAnchors.TryGet(clip, ndir, idx, out hx, out hy, out hrx, out hry);
        cx = hx; cy = hy - hry * 0.58;
        rx = Clamp(hrx * 1.22, 25.0, 44.0);
        ry = Clamp(hry * 1.08, 25.0, 45.0);
    }

    // UI thread only: compute & cache exact alpha-derived head ellipse for the currently rendered sprite (and drag's walk base frame).
    private void WarmHeadBoxCacheForCurrentFrame()
    {
        try
        {
            int ndir, idx, baseIdx;
            GetFrameIndexInfo(curClip, out ndir, out idx, out baseIdx);
            EnsureVisualBoxExact(curClip, ndir, idx);
            if (curClip == "drag")
            {
                int wd8 = ((ndir % 8) + 8) % 8;
                EnsureVisualBoxExact("walk", wd8, baseIdx);
            }
        }
        catch { }
    }

    private void EnsureVisualBoxExact(string clip, int ndir, int idx)
    {
        string key = coat + "|" + clip + "|" + ndir + "|" + idx;
        lock (headBoxLock) { if (headBoxCache.ContainsKey(key)) return; }

        float[] result = ComputeExactVisualBox(clip, ndir, idx);
        lock (headBoxLock)
        {
            if (headBoxCache.Count > 600) headBoxCache.Clear();
            headBoxCache[key] = result;
        }
    }

    private float[] ComputeExactVisualBox(string clip, int ndir, int idx)
    {
        float mcx, mcy, mrx, mry;
        if (AssetResolver.TryGetManualHeadBox(clip, out mcx, out mcy, out mrx, out mry))
            return new float[] { mcx, mcy, mrx, mry };

        float hx = 150f, hy = 165f, hrx = 28f, hry = 32f;
        HeadAnchors.TryGet(clip, ndir, idx, out hx, out hy, out hrx, out hry);

        Bitmap bmp = null;
        Bitmap[] arr = GetClipFrames(clip, ndir);
        if (arr != null && idx >= 0 && idx < arr.Length) bmp = arr[idx];
        if (bmp == null)
        {
            return new float[] { hx, (float)(hy - hry * 0.58), (float)Clamp(hrx * 1.22, 25.0, 44.0), (float)Clamp(hry * 1.08, 25.0, 45.0) };
        }

        int W = bmp.Width, H = bmp.Height;
        BitmapData bd = null;
        byte[] raw = null;
        try
        {
            Rectangle r0 = new Rectangle(0, 0, W, H);
            bd = bmp.LockBits(r0, ImageLockMode.ReadOnly, bmp.PixelFormat);
            int stride = bd.Stride;
            int bpp = System.Drawing.Image.GetPixelFormatSize(bmp.PixelFormat) / 8;
            raw = new byte[stride * H];
            Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
            if (bpp < 4)
            {
                // Should never happen for baked 32bpp cat sprites; safe fallback
                return new float[] { hx, (float)(hy - hry * 0.58), (float)Clamp(hrx * 1.22, 25.0, 44.0), (float)Clamp(hry * 1.08, 25.0, 45.0) };
            }
            stride = bd.Stride;

            // Recompute opaque per pixel in logical 300x300 grid for crisp consistency
            bool[,] op = new bool[300, 300];
            for (int ly = 0; ly < 300; ly++)
            {
                int sy = Math.Min(H - 1, (int)(ly * H / 300.0));
                int ro = sy * stride;
                for (int lx = 0; lx < 300; lx++)
                {
                    int sx = Math.Min(W - 1, (int)(lx * W / 300.0));
                    op[lx, ly] = raw[ro + sx * bpp + 3] > 50;
                }
            }

            // 1) Top of head via contiguous upward scan from anchor hy, stopping at >=6px vertical gap (skips MEOW!/Zzz bubbles)
            int x0b = Math.Max(0, (int)Math.Round(hx - hrx * 0.42));
            int x1b = Math.Min(299, (int)Math.Round(hx + hrx * 0.42));
            int need = Math.Max(2, (x1b - x0b + 1) / 5);
            bool[] rowOk = new bool[300];
            for (int y = 0; y < 300; y++)
            {
                int cnt = 0;
                for (int x = x0b; x <= x1b; x++) if (op[x, y]) cnt++;
                rowOk[y] = cnt >= need;
            }
            int yStart = Math.Max(0, Math.Min(299, (int)Math.Round(hy)));
            int stopY = Math.Max(0, yStart - 88);
            int lastGood = yStart, yy = yStart;
            while (yy >= stopY)
            {
                if (rowOk[yy]) { lastGood = yy; yy--; }
                else
                {
                    int gs = yy;
                    while (yy >= stopY && !rowOk[yy]) yy--;
                    int gapLen = gs - yy;
                    if (gapLen >= 6 || yy < stopY) break;
                    lastGood = yy;
                }
            }
            double topY = lastGood;
            if (topY > hy - 16) topY = hy - 26;
            double botY = hy + hry * 0.38;

            // 2) Horizontal span across head vertical band (excluding tail far outside hx +- hrx*1.32)
            int loY = Math.Max(0, (int)Math.Floor(topY));
            int hiY = Math.Min(299, (int)Math.Round(Math.Max(topY + 10, hy + hry * 0.2)));
            int[] hist = new int[300];
            int total = 0;
            int bandMinX = Math.Max(0, (int)Math.Round(hx - hrx * 1.32));
            int bandMaxX = Math.Min(299, (int)Math.Round(hx + hrx * 1.32));
            for (int y = loY; y <= hiY; y++)
                for (int x = bandMinX; x <= bandMaxX; x++)
                    if (op[x, y]) { hist[x]++; total++; }

            double x0 = hx - hrx, x1 = hx + hrx;
            if (total > 0)
            {
                int c = 0, px0 = bandMinX, px1 = bandMaxX;
                int t1 = Math.Max(1, (int)Math.Round(total * 0.01)), t99 = Math.Max(t1, (int)Math.Round(total * 0.99));
                for (int x = bandMinX; x <= bandMaxX; x++)
                {
                    c += hist[x];
                    if (px0 == bandMinX && c >= t1) px0 = x;
                    if (c >= t99) { px1 = x; break; }
                }
                x0 = Math.Max(hx - hrx * 1.3, px0);
                x1 = Math.Min(hx + hrx * 1.3, px1);
            }
            double cx = (x0 + x1) * 0.5, cy = (topY + botY) * 0.5;
            double rx = Clamp((x1 - x0) * 0.5 + 3.0, 25.0, 44.0);
            double ry = Clamp((botY - topY) * 0.5 + 3.0, 25.0, 48.0);
            return new float[] { (float)cx, (float)cy, (float)rx, (float)ry };
        }
        catch
        {
            return new float[] { hx, (float)(hy - hry * 0.58), (float)Clamp(hrx * 1.22, 25.0, 44.0), (float)Clamp(hry * 1.08, 25.0, 45.0) };
        }
        finally { if (bd != null) bmp.UnlockBits(bd); }
    }

    // Screen position of the drawn visual head center (exact match with RenderFrame / DrawProcedural placement)
    private void GetDrawnVisualHeadScreenPos(out double sx, out double sy)
    {
        if (curClip == "drag" && Clips.All.ContainsKey("drag"))
        {
            int ndir, idx, baseIdx;
            GetFrameIndexInfo("drag", out ndir, out idx, out baseIdx);
            int wd8 = ((ndir % 8) + 8) % 8;
            double vcx, vcy, vrx, vry;
            GetVisualBoxCached("walk", wd8, baseIdx, out vcx, out vcy, out vrx, out vry);
            double sq = 1.0;
            if (landSquashClock > 0)
            {
                double k = 1.0 - landSquashClock / 0.42;
                sq = 1.0 - 0.16 * Math.Sin(Math.PI * k);
            }
            double th = swingAngle, ca = Math.Cos(th), sa = Math.Sin(th);
            double tx = vcx - 150.0, ty = (vcy - 118.0) * sq;
            double vfx = 150.0 + tx * ca - ty * sa;
            double vfy = (118.0 - liftHeightPx) + tx * sa + ty * ca;
            sx = lastRenderWinX + vfx * s;
            sy = lastRenderWinY + vfy * s;
        }
        else
        {
            double cx, cy, rx, ry;
            GetCurrentVisualHeadBox(out cx, out cy, out rx, out ry);
            sx = lastRenderWinX + cx * s;
            sy = lastRenderWinY + cy * s - (curClip == "leap" ? Math.Round(leapLiftPx) : 0);
        }
    }

    internal bool GetHeadScreenCenter(out double sx, out double sy)
    {
        GetDrawnVisualHeadScreenPos(out sx, out sy);
        return true;
    }

    internal bool HitCatHead(double x, double y)
    {
        if (!catVisible || !yarnMode || !dragEnabled || dragging || dragPending || curClip == "drag" || (portalFx != null && portalFx.Active)) return false;
        // Only the actual yarn ball circle is reserved for ball interaction (drag/recall). No 56px halo eating the cat's head.
        if (HitYarnBall(x, y)) return false;
        double cx, cy, rx, ry;
        GetCurrentVisualHeadBox(out cx, out cy, out rx, out ry);
        double scx = lastRenderWinX + cx * s;
        double scy = lastRenderWinY + cy * s - (curClip == "leap" ? Math.Round(leapLiftPx) : 0);
        double dx = (x - scx) / (rx * s), dy = (y - scy) / (ry * s);
        return dx * dx + dy * dy <= 1.0;
    }

    private void RestoreCursorModeNow()
    {
        cursorHintState = 0;
        try { if (handOverlay != null) handOverlay.HideBadge(); } catch { }
        try
        {
            if (dotEnabled && catVisible && cursors.DotApplied) cursors.SetPressState(false);
            else
            {
                string orig = cursors.ReadOriginalArrow();
                IntPtr h = LoadCursorFromFileSafe(orig);
                if (h != IntPtr.Zero) Native.SetSystemCursor(h, Native.OCR_NORMAL);
            }
        }
        catch { }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadCursorFromFile(string lpFileName);
    [DllImport("user32.dll")] private static extern IntPtr CopyImage(IntPtr hImage, uint type, int cxDesired, int cyDesired, uint flags);
    private static IntPtr CopySharedCursor(IntPtr hShared)
    {
        // SetSystemCursor takes ownership and destroys hcur; never pass shared LoadCursor handles directly.
        if (hShared == IntPtr.Zero) return IntPtr.Zero;
        return CopyImage(hShared, 2 /* IMAGE_CURSOR */, 0, 0, 0);
    }
    private static IntPtr LoadCursorFromFileSafe(string path)
    {
        try { if (File.Exists(path)) return LoadCursorFromFile(path); } catch { }
        return IntPtr.Zero;
    }

    private void UpdateCursorHint(double mx, double my)
    {
        int want = 0;
        if (dragging || (dragPending && !dragging)) want = 2;
        else if (catVisible && yarnMode && dragEnabled && dragHintCursor && HitCatHead(mx, my)) want = 1;

        if (handOverlay == null)
        {
            try { handOverlay = new HandHintOverlay(); } catch { }
        }
        if (handOverlay != null)
        {
            try
            {
                if (want != 0 && dragHintCursor && catVisible)
                    handOverlay.ShowBadge((int)mx, (int)my, want, dpiScale);
                else
                    handOverlay.HideBadge();
            }
            catch { }
        }

        // Best-effort system cursor hint when white dot is OFF (never touch white dot cursor so it never flickers)
        if (want != cursorHintState)
        {
            int prev = cursorHintState;
            cursorHintState = want;
            if (!dotEnabled)
            {
                try
                {
                    if (want == 2)
                    {
                        IntPtr h = CopySharedCursor(Native.LoadCursor(IntPtr.Zero, Native.IDC_SIZEALL));
                        if (h != IntPtr.Zero) Native.SetSystemCursor(h, Native.OCR_NORMAL);
                    }
                    else if (want == 1)
                    {
                        IntPtr h = CopySharedCursor(Native.LoadCursor(IntPtr.Zero, Native.IDC_HAND));
                        if (h != IntPtr.Zero) Native.SetSystemCursor(h, Native.OCR_NORMAL);
                    }
                    else RestoreCursorModeNow();
                }
                catch { }
            }
            else if (prev == 2 && dotEnabled && cursors != null && cursors.DotApplied)
            {
                try { cursors.SetPressState(leftDown); } catch { }
            }
        }
    }

    private void ShowBubble(string text, double sec)
    {
        bubbleText = text; bubbleClock = sec;
    }

    internal void ForceShowBubblePublic(string text, double sec) { ShowBubble(text, sec); }

    private void StartDragDemo()
    {
        if (!catVisible || !dragEnabled || dragging) return;
        WarmHeadBoxCacheForCurrentFrame();
        double sx0, sy0; GetDrawnVisualHeadScreenPos(out sx0, out sy0);
        dragGrabRelVX = 0; dragGrabRelVY = 0;
        dragDemoOrigVX = sx0; dragDemoOrigVY = sy0;
        dragStartMx = sx0; dragStartMy = sy0;
        dragWantVX = sx0; dragWantVY = sy0;
        if (yarnMode) ExitYarnMode(false);
        stayPutActive = false;
        dragDemoActive = true; dragDemoClock = 0;
        dragDemoOrigX = posX; dragDemoOrigY = posY;
        testHoldDragButton = true;
        BeginDrag();
    }

    private void BeginDrag()
    {
        if (portalFx != null && portalFx.Active) return;
        double sxStart, syStart; GetDrawnVisualHeadScreenPos(out sxStart, out syStart);
        dragWantVX = dragStartMx + dragGrabRelVX;
        dragWantVY = dragStartMy + dragGrabRelVY;
        dragging = true; dragPending = false;
        loafMinHoldTimer = 0; loafCooldown = 8.0; leapSlowWalkTimer = 0;
        if (yarnMode) ExitYarnMode(false);
        awayMode = false; stayPutActive = false; resumeHoldClock = 0; returnEaseClock = 0;
        velX = 0; velY = 0; swingVel = 0; swingAngle = 0; liftHeightPx = 0; landSquashClock = 0;
        Native.POINT mpB = GetEffectiveCursorPos(); prevDragMx = mpB.X; prevDragMy = mpB.Y;
        SetClip("drag"); clipClock = 0; idleClock = 0;
        PlaySlotSafe("grab_meow", 0.85, 180);
        ShowBubble("喵呜~ 带我去哪", 2.4);
        if (tray != null) tray.Text = "正在拎起小猫 · 松手放下";
        PreloadCurrentClipFrames();
        Log("BeginDrag pos=(" + posX.ToString("F0") + "," + posY.ToString("F0") + ")");
    }

    private void EndDrag()
    {
        if (!dragging) return;
        dragging = false; dragDemoActive = false; testHoldDragButton = false;
        dragPending = false; swallowDragLeftUp = false;
        landSquashClock = 0.42;
        PlaySlotSafe("drop_land", 0.85, 180);
        liftHeightPx = 0;
        swingVel *= 0.3;
        if (dragReleaseMode == 1)
        {
            resumeHoldClock = 0; returnEaseClock = 0.8;
            SetClip("idle"); ShowBubble("我来啦~", 1.4);
        }
        else if (dragReleaseMode == 2)
        {
            stayPutActive = true; stayPutX = posX; stayPutY = posY;
            resumeHoldClock = 0.2;
            SetClip("sit"); ShowBubble("我就在这儿蹲着~", 2.4);
        }
        else
        {
            resumeHoldClock = dragHoldSec;
            SetClip("sit"); ShowBubble("落地啦，歇一会儿~", 2.0);
        }
        clipClock = 0; idleClock = 0;
        PreloadCurrentClipFrames();
        if (tray != null) tray.Text = "Cat Cursor 桌面小猫（Ctrl+Shift+左键放毛线球 · Ctrl+Alt+C 隐藏）";
        RestoreCursorModeNow();
        Log("EndDrag mode=" + dragReleaseMode + " pos=(" + posX.ToString("F0") + "," + posY.ToString("F0") + ")");
    }

    private void CancelDragState()
    {
        if (dragging) EndDrag();
        dragPending = false; swallowDragLeftUp = false;
        swallowedLeftHeld = false;
        dragDemoActive = false; testHoldDragButton = false;
        liftHeightPx = 0; swingAngle = 0;
        RestoreCursorModeNow();
    }

    private double YarnBallScreenX() { return yarnHomeX + ballOffX; }
    private double YarnBallScreenY() { return yarnHomeY + ballOffY - ballH - (20 * s) * 0.92; }

    private bool HitYarnBall(double x, double y)
    {
        double dx = x - YarnBallScreenX(), dy = y - YarnBallScreenY();
        double r = 32 * s;
        return dx * dx + dy * dy <= r * r;
    }

    private static bool IsCircleGesture(List<PointF> pts, int durMs, out double outCx, out double outCy, out string diag)
    {
        outCx = 0; outCy = 0;
        int n = pts.Count;
        if (n < 2) { diag = "n=" + n + " dur=" + durMs; return false; }
        double minX = 1e9, maxX = -1e9, minY = 1e9, maxY = -1e9, sumX = 0, sumY = 0, pathL = 0;
        for (int i = 0; i < n; i++)
        {
            double x = pts[i].X, y = pts[i].Y;
            if (x < minX) minX = x; if (x > maxX) maxX = x;
            if (y < minY) minY = y; if (y > maxY) maxY = y;
            sumX += x; sumY += y;
            if (i > 0) pathL += Math.Sqrt(Math.Pow(x - pts[i - 1].X, 2) + Math.Pow(y - pts[i - 1].Y, 2));
        }
        double w = maxX - minX, h = maxY - minY;
        double mn = Math.Min(w, h), mx = Math.Max(w, h);
        double cx = sumX / n, cy = sumY / n;
        double rsSum = 0, rsSq = 0;
        for (int i = 0; i < n; i++)
        {
            double dx = pts[i].X - cx, dy = pts[i].Y - cy;
            double r = Math.Sqrt(dx * dx + dy * dy);
            rsSum += r; rsSq += r * r;
        }
        double R = rsSum / n;
        double var = Math.Max(0, rsSq / n - R * R);
        double cv = R > 0 ? Math.Sqrt(var) / R : 9;
        double sSum = 0, aSum = 0;
        for (int i = 1; i < n; i++)
        {
            double a0 = Math.Atan2(pts[i - 1].Y - cy, pts[i - 1].X - cx);
            double a1 = Math.Atan2(pts[i].Y - cy, pts[i].X - cx);
            double da = a1 - a0;
            while (da > Math.PI) da -= 2 * Math.PI;
            while (da < -Math.PI) da += 2 * Math.PI;
            sSum += da; aSum += Math.Abs(da);
        }
        double endD = Math.Sqrt(Math.Pow(pts[n - 1].X - pts[0].X, 2) + Math.Pow(pts[n - 1].Y - pts[0].Y, 2));
        diag = string.Format("n={0} dur={1} w={2:F0} h={3:F0} L={4:F0} R={5:F1} cv={6:F2} sSum={7:F2} aR={8:F2} endD={9:F0} p0=({10:F0},{11:F0}) pn=({12:F0},{13:F0})",
            n, durMs, w, h, pathL, R, cv, sSum, Math.Abs(sSum) / Math.Max(1.0, aSum), endD, pts[0].X, pts[0].Y, pts[n - 1].X, pts[n - 1].Y);
        if (n < 14 || durMs < 200 || durMs > 4000) return false;
        if (mn < 55 || mx > 900 || mn / mx < 0.45) return false;
        if (pathL < 2.4 * mn) return false;
        if (R < 26) return false;
        if (Math.Abs(sSum) < 4.5) return false;
        if (Math.Abs(sSum) / Math.Max(1.0, aSum) < 0.62) return false;
        if (cv > 0.34) return false;
        if (endD > Math.Max(34.0, 1.1 * R)) return false;
        outCx = cx; outCy = cy;
        return true;
    }

    private void EnsureYarnFrames()
    {
        if (yarnFrames != null) return;
        string dir = Path.Combine(framesDir, "common");
        yarnFrames = new Bitmap[32];
        for (int i = 0; i < 32; i++)
        {
            string fp = Path.Combine(dir, "yarn_" + i + ".png");
            if (File.Exists(fp)) yarnFrames[i] = new Bitmap(fp);
        }
    }

    // Single source of truth for where the cat stands beside the yarn ball and which way it faces when playing.
    // Places paws ('catGround') in front of the ball along yaw and aligns yarnHeading with the actual drawn
    // head-center -> ball-center vector at that pose so the cat looks AT the ball instead of past it.
    private void SolveYarnTargetPose(bool retargetHeading)
    {
        if (!yarnMode) return;
        Rectangle wa = Screen.FromPoint(new Point((int)Math.Round(yarnHomeX), (int)Math.Round(yarnHomeY))).WorkingArea;
        double bx = yarnHomeX, byBase = yarnHomeY, byVis = yarnHomeY - (20 * s) * 0.92;
        if (retargetHeading)
        {
            double rawYaw = Math.Atan2(bx - posX, byVis - (posY + 30 * s));
            if (Math.Abs(rawYaw) < 0.3 && Math.Abs(yarnHeading) > 0.3 && Math.Sign(rawYaw) != Math.Sign(yarnHeading))
                rawYaw = Math.Sign(yarnHeading) * rawYaw;
            if (rawYaw > 1.15) rawYaw = 1.15;
            if (rawYaw < -1.15) rawYaw = -1.15;
            yarnHeading = rawYaw;
        }
        double yaw = yarnHeading;
        for (int iter = 0; iter < 4; iter++)
        {
            double footX = bx - Math.Sin(yaw) * (48 * s);
            double footY = byBase - Math.Cos(yaw) * (34 * s);
            double tx = footX + Math.Sin(yaw) * (42 * s);
            double ty = footY - (86 - Math.Cos(yaw) * 26) * s;
            tx = Math.Min(wa.Right - 80 * s, Math.Max(wa.Left + 80 * s, tx));
            ty = Math.Min(wa.Bottom - 55 * s, Math.Max(wa.Top + 105 * s, ty));
            double cGX = tx - Math.Sin(yaw) * (42 * s);
            double cGY = ty + (86 - Math.Cos(yaw) * 26) * s;
            int sitDir = ResolveDir8("sit", yaw);
            double vcx, vcy, vrx, vry;
            GetVisualBoxCached("sit", sitDir, 0, out vcx, out vcy, out vrx, out vry);
            double hx = (cGX - AnchorX * s) + vcx * s;
            double hy = (cGY - AnchorY * s) + vcy * s;
            double nextYaw = Math.Atan2(bx - hx, byVis - hy);
            if (nextYaw > 1.15) nextYaw = 1.15;
            if (nextYaw < -1.15) nextYaw = -1.15;
            yarnTargetX = tx; yarnTargetY = ty;
            if (Math.Abs(nextYaw - yaw) < 0.005) { yaw = nextYaw; break; }
            yaw = yaw * 0.35 + nextYaw * 0.65;
        }
        yarnHeading = yaw;
    }

    private void EnterYarnMode(double cx, double cy)
    {
        if (portalFx != null && portalFx.Active) return;
        if (petSystemEnabled) petMood = Math.Min(100, petMood + 6);
        AddPetXp(4);
        bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 10.0);
        if (dragging || dragPending) CancelDragState();
        stayPutActive = false;
        awayMode = false;
        EnsureYarnFrames();
        Rectangle wa = Screen.FromPoint(new Point((int)cx, (int)cy)).WorkingArea;
        // Ball lands right where clicked (only keep ball sprite itself inside monitor edges).
        // Cat stand position is solved separately below so it never pushes the ball away from the click point.
        yarnHomeX = Math.Min(wa.Right - 36 * s, Math.Max(wa.Left + 36 * s, cx));
        yarnHomeY = Math.Min(wa.Bottom - 34 * s, Math.Max(wa.Top + 34 * s, cy));

        yarnMode = true; yarnSettled = false;
        yarnHeading = 0;
        SolveYarnTargetPose(true);
        yarnBallAngle = yarnHeading;
        yarnEnterTimer = 0; yarnPlayTimer = 0; nextYarnSwat = (0.7 + rng.NextDouble() * 0.6) * yarnTempoScale; yarnClock = 0; dbgSwatCount = 0; dbgMaxBallOff = 0;
        ballOffX = 0; ballOffY = 0; ballVx = 0; ballVy = 0; ballH = 0; ballVz = 0; ballRollRad = 0;
        prevBallFloorX = yarnHomeX; yarnKickPending = false; delayedYarnKicks.Clear(); curYarnIdx = 0; dbgYarnSaved = false;
        loafMinHoldTimer = 0; loafCooldown = 8.0; mouseStillSec = 0;
        for (int i = 0; i < yarnTail.Length; i++)
            yarnTail[i] = new PointF((float)(yarnHomeX + i * 5 * s), (float)(yarnHomeY + i * 1.2 * s));

        pendingPaw = 0;
        PlaySlotSafe("yarn_spawn", 0.8, 250);
        SetClip("walk"); clipClock = 0; PreloadCurrentClipFrames();
        if (tray != null) tray.Text = "玩毛线球中：点一下毛线球恢复跟随";
        RefreshMenuChecks();
        Log("EnterYarnMode home=(" + yarnHomeX.ToString("F0") + "," + yarnHomeY.ToString("F0") + ") target=(" + yarnTargetX.ToString("F0") + "," + yarnTargetY.ToString("F0") + ")");
    }

    private void RecomputeYarnTargetFromHome(bool retargetHeading)
    {
        if (!yarnMode) return;
        Rectangle wa = Screen.FromPoint(new Point((int)Math.Round(yarnHomeX), (int)Math.Round(yarnHomeY))).WorkingArea;
        yarnHomeX = Math.Min(wa.Right - 36 * s, Math.Max(wa.Left + 36 * s, yarnHomeX));
        yarnHomeY = Math.Min(wa.Bottom - 34 * s, Math.Max(wa.Top + 34 * s, yarnHomeY));
        SolveYarnTargetPose(retargetHeading);
    }

    private void ExitYarnMode(bool happyMeow)
    {
        headHoverActive = false; try { if (handOverlay != null) handOverlay.HideBadge(); } catch { } try { if (yarnOverlay != null) yarnOverlay.HideBadge(); } catch { }
        yarnMode = false; yarnSettled = false; yarnKickPending = false; delayedYarnKicks.Clear();
        if (dragPending && !dragging) { dragPending = false; swallowDragLeftUp = false; }
        returnEaseClock = 1.4;
        walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
        resumeHoldClock = happyMeow ? 1.15 : 0;
        if (happyMeow)
        {
            SetClip("meow"); clipClock = 0; idleClock = 0; PreloadCurrentClipFrames();
        }
        else SetClip("idle");
        if (tray != null) tray.Text = "Cat Cursor 桌面小猫（Ctrl+Shift+左键放毛线球 · Ctrl+Alt+C 隐藏）";
        RefreshMenuChecks();
        Log("ExitYarnMode meow=" + happyMeow);
    }

    private void FireYarnKickImpulse(double str)
    {
        double floorX = yarnHomeX + ballOffX, floorY = yarnHomeY + ballOffY;
        double catGX = posX - Math.Sin(heading) * (42 * s);
        double catGY = posY + (86 - Math.Cos(heading) * 26) * s;
        double dx = floorX - catGX, dy = (floorY - catGY) * 1.6;
        double len = Math.Sqrt(dx * dx + dy * dy);
        double dirX = len > 1e-3 ? dx / len : Math.Sin(heading), dirY = len > 1e-3 ? dy / len : Math.Cos(heading);
        double ang = (rng.NextDouble() - 0.5) * 1.1;
        double ca = Math.Cos(ang), sa = Math.Sin(ang);
        double rx = dirX * ca - dirY * sa, ry = dirX * sa + dirY * ca;
        double kickV = (250 + rng.NextDouble() * 110) * s * str;
        ballVx += rx * kickV; ballVy += ry * kickV;
        double hopV = (135 + rng.NextDouble() * 60) * s * str;
        if (hopV > ballVz) ballVz = hopV;
    }

    private double TrickHoldSeconds(string clip)
    {
        if (!Clips.All.ContainsKey(clip)) return 1.0;
        ClipDef d = Clips.All[clip];
        double adv = d.Speed * animSpeedScale * (ActionFx.IsNewTrick(clip) ? trickAmpScale : 1.0);
        if (adv < 0.05) adv = 0.05;
        return Math.Max(0.35, d.Duration / adv);
    }

    private bool CanStartAmbientTrick()
    {
        return (portalFx == null || !portalFx.Active) && !yarnMode && !dragging && !dragPending && !stayPutActive && !awayMode && !bioEffectiveSleep && !bioHoldInPlace
            && !leftDown && pendingPaw == 0 && resumeHoldClock <= 0 && curClip != "loaf" && curClip != "leap"
            && (curClip == "idle" || curClip == "sit" || curClip == "walk");
    }

    private List<string> BuildRandomTrickPool()
    {
        List<string> pool = new List<string>();
        if (trickStretchEnabled) pool.Add("stretch");
        if (trickMeowEnabled) pool.Add("meow");
        if (trickRollEnabled) pool.Add("roll");
        if (trickBellyEnabled) pool.Add("bellyRub");
        if (trickTailEnabled) pool.Add("tailWag");
        if (trickEatEnabled) pool.Add("eat");
        if (trickScratchEnabled)
        {
            if (scratchMode == 1) pool.Add("scratchFront");
            else if (scratchMode == 2) pool.Add("scratchBack");
            else { pool.Add("scratchFront"); pool.Add("scratchBack"); }
        }
        if (trickPounceEnabled) pool.Add("pounce");
        if (trickFaceWashEnabled) pool.Add("faceWash");
        if (trickBunnyEnabled) pool.Add("bunnyKick");
        if (trickSpinEnabled) pool.Add("spinFall");
        if (trickPurrEnabled) pool.Add("purr360");
        if (trickYawnEnabled) pool.Add("yawnStretch");
        try
        {
            foreach (CustomActionItem ca in CustomAssetStore.Instance.GetCustomActions())
            {
                if (!ca.Enabled || !ca.InRandomPool || ca.Mode != "new") continue;
                if (!Clips.All.ContainsKey(ca.Id)) continue;
                int w = Math.Max(1, Math.Min(10, ca.PoolWeight));
                for (int k = 0; k < w; k++) pool.Add(ca.Id);
            }
        }
        catch { }
        return pool;
    }

    private void StartLeapToward(double tx, double ty, bool isDemo)
    {
        double ang = rng.NextDouble() * Math.PI * 2.0;
        double rad = (55 + rng.NextDouble() * 65) * s;
        double lx = tx + Math.Cos(ang) * rad, ly = ty + Math.Sin(ang) * rad;
        Rectangle wa = Screen.FromPoint(new Point((int)tx, (int)ty)).WorkingArea;
        lx = Math.Min(wa.Right - 95 * s, Math.Max(wa.Left + 95 * s, lx));
        ly = Math.Min(wa.Bottom - 85 * s, Math.Max(wa.Top + 135 * s, ly));

        leapStartX = posX; leapStartY = posY;
        leapLandX = lx; leapLandY = ly;
        double dxL = lx - posX, dyL = ly - posY;
        if (dxL * dxL + dyL * dyL > 9) heading = WrapAngle(Math.Atan2(dxL, dyL));
        velX = 0; velY = 0; leapLiftPx = 0;
        walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
        SetClip("leap"); clipClock = 0; idleClock = 0;
        resumeHoldClock = 0; // leap is gated by its own clip clock (breakByMove exempts leap), never hold follow after landing
        PreloadCurrentClipFrames();
        ShowBubble(isDemo ? "看我一跃！" : "喵！飞过去找你~", 1.5);
    }

    private void UpdateYarn(double dt)
    {
        yarnClock += dt;
        // Underdamped spring pulls yarn ball gently back toward cat so play loops naturally
        double k = 22.0, damp = 3.6;
        ballVx += (-k * ballOffX - damp * ballVx) * dt;
        ballVy += (-k * ballOffY - damp * ballVy) * dt;
        double vMax = 460 * s;
        double vMag = Math.Sqrt(ballVx * ballVx + ballVy * ballVy);
        if (vMag > vMax) { ballVx *= vMax / vMag; ballVy *= vMax / vMag; }
        ballOffX += ballVx * dt; ballOffY += ballVy * dt;
        double oDist = Math.Sqrt(ballOffX * ballOffX + ballOffY * ballOffY);
        double maxO = 70 * s;
        if (oDist > maxO) { ballOffX *= maxO / oDist; ballOffY *= maxO / oDist; }
        if (oDist > dbgMaxBallOff) dbgMaxBallOff = oDist;

        // Hop / bounce above ground (ballH >= 0)
        if (ballH > 0 || ballVz > 0)
        {
            ballVz -= 1250 * s * dt;
            ballH += ballVz * dt;
            if (ballH <= 0)
            {
                ballH = 0;
                double impact = -ballVz;
                ballVz = impact > 40 * s ? impact * 0.38 : 0;
            }
        }

        // Scheduled paw strike lands ~0.14s into paw animation (negative initial timer delays heavy tricks to exact impact phase)
        if (yarnKickPending)
        {
            yarnKickTimer += dt;
            if (yarnKickTimer >= 0.14)
            {
                yarnKickPending = false;
                FireYarnKickImpulse(yarnKickStr);
            }
        }
        for (int ki = delayedYarnKicks.Count - 1; ki >= 0; ki--)
        {
            delayedYarnKicks[ki].Rem -= dt;
            if (delayedYarnKicks[ki].Rem <= 0)
            {
                double kstr = delayedYarnKicks[ki].Str;
                delayedYarnKicks.RemoveAt(ki);
                FireYarnKickImpulse(kstr);
            }
        }

        double curFloorX = yarnHomeX + ballOffX;
        double stepDx = curFloorX - prevBallFloorX;
        prevBallFloorX = curFloorX;
        ballRollRad += stepDx / (20.0 * s);
        int idx = (int)Math.Round(ballRollRad / (2 * Math.PI) * 32.0) % 32;
        if (idx < 0) idx += 32;
        curYarnIdx = idx;

        // Trailing string follow-the-leader chain in screen space
        float bx = (float)curFloorX, by = (float)(yarnHomeY + ballOffY);
        yarnTail[0] = new PointF(bx, by);
        float seg = (float)(5.2 * s);
        for (int i = 1; i < yarnTail.Length; i++)
        {
            float px = yarnTail[i - 1].X, py = yarnTail[i - 1].Y;
            float dx = yarnTail[i].X - px, dy = yarnTail[i].Y - py;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-3f) { dx = seg; dy = 0; d = seg; }
            float nx = px + dx / d * seg, ny = py + dy / d * seg;
            float sway = (float)(Math.Sin(yarnClock * 3.2 + i * 0.65) * 0.45 * s);
            yarnTail[i] = new PointF(nx - sway, ny + sway * 0.5f);
        }
    }

    private void DrawYarnStringAndShadow(Graphics g, int winX, int winY)
    {
        EnsureYarnFrames();
        double floorX = yarnHomeX + ballOffX, floorY = yarnHomeY + ballOffY;
        double yarnR = 20 * s;
        float sx = (float)(floorX - winX), sy = (float)(floorY - winY);
        float shScale = (float)(1.0 - Math.Min(0.35, ballH / (90 * s)));
        using (SolidBrush shBr = new SolidBrush(Color.FromArgb(34, 0, 0, 0)))
            g.FillEllipse(shBr, sx - (float)yarnR * 1.05f * shScale, sy - (float)yarnR * 0.36f * shScale,
                (float)yarnR * 2.1f * shScale, (float)yarnR * 0.72f * shScale);

        PointF[] pts = new PointF[yarnTail.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            float x = yarnTail[i].X - winX, y = yarnTail[i].Y - winY;
            if (x < 6) x = 6; if (x > winPx - 6) x = winPx - 6;
            if (y < 6) y = 6; if (y > winPx - 6) y = winPx - 6;
            pts[i] = new PointF(x, y);
        }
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

    private void DrawYarnBallSprite(Graphics g, int winX, int winY)
    {
        if (yarnFrames == null || yarnFrames[curYarnIdx] == null) return;
        double floorX = yarnHomeX + ballOffX, floorY = yarnHomeY + ballOffY;
        double yarnR = 20 * s;
        float dw = (float)(120.0 * (yarnR / 26.0));
        float cx = (float)(floorX - winX), cy = (float)(floorY - ballH - yarnR * 0.92 - winY);
        g.DrawImage(yarnFrames[curYarnIdx], cx - dw / 2, cy - dw / 2, dw, dw);
    }


    internal double GetEffectiveMinutesOfDay()
    {
        if (bioSimTime) return (bioSimHour % 24.0) * 60.0;
        DateTime now = DateTime.Now;
        return now.Hour * 60.0 + now.Minute + now.Second / 60.0;
    }

    internal string GetEffectiveClockText() { return BioPet.FormatHour(GetEffectiveMinutesOfDay() / 60.0); }
    internal bool IsUsingSimClock() { return bioSimTime; }
    internal int GetPetLevel() { return Math.Min(99, (int)(petXp / 60.0) + 1); }

    private int CountBottomBadgePixels()
    {
        int x0 = (int)(64 * winPx / 300.0), x1 = (int)(236 * winPx / 300.0);
        int y0 = (int)(263 * winPx / 300.0), y1 = Math.Min(winPx - 1, (int)(282 * winPx / 300.0));
        if (x1 <= x0 || y1 <= y0) return 0;
        BitmapData bd = canvas.LockBits(new Rectangle(0, 0, winPx, winPx), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int cnt = 0;
        try
        {
            int stride = bd.Stride;
            byte[] row = new byte[stride];
            for (int y = y0; y < y1; y++)
            {
                Marshal.Copy(new IntPtr(bd.Scan0.ToInt64() + (long)y * stride), row, 0, stride);
                for (int x = x0; x < x1; x++) if (row[x * 4 + 3] > 40) cnt++;
            }
        }
        finally { canvas.UnlockBits(bd); }
        return cnt;
    }
    internal string GetBioPhase() { return bioPhase; }

    internal string GetBioPhaseLabelText() { return bioPhaseLabel; }
    internal string GetBioNextEventText() { return string.IsNullOrEmpty(bioNextEvent) ? "—" : bioNextEvent; }
    internal string GetBioStatusSummary()
    {
        string src = bioSimTime ? "模拟" : "系统";
        return string.Format("当前作息：{0} · 下一事件：{1} · {2}时间 {3}", bioPhaseLabel, bioNextEvent, src, GetEffectiveClockText());
    }

    private void ApplyOfflinePetDecay()
    {
        if (!petSystemEnabled) { petLastUtcTicks = DateTime.UtcNow.Ticks; return; }
        if (petLastUtcTicks <= 0) { petLastUtcTicks = DateTime.UtcNow.Ticks; return; }
        double sec = (DateTime.UtcNow.Ticks - petLastUtcTicks) / (double)TimeSpan.TicksPerSecond;
        sec = Math.Max(0, Math.Min(8 * 3600.0, sec));
        double hr = sec / 3600.0;
        petHunger = Clamp(petHunger - 6.0 * hr, 5, 100);
        petEnergy = Clamp(petEnergy - 2.0 * hr, 10, 100);
        petLastUtcTicks = DateTime.UtcNow.Ticks;
    }

    internal void AddPetXp(double amount)
    {
        if (!petSystemEnabled) return;
        int before = GetPetLevel();
        petXp = Math.Min(1000000, petXp + amount);
        int after = GetPetLevel();
        if (after > before)
        {
            petMood = Math.Min(100, petMood + 10);
            ShowBubble("升级啦！Lv." + after, 3.0);
        }
    }

    private void StartBioMealInternal(bool autoTriggered)
    {
        if (!petSystemEnabled) return;
        if (yarnMode) ExitYarnMode(false);
        if (dragging) EndDrag();
        stayPutActive = false;
        awayMode = false;
        bioSleepWakeGrace = 0;
        bioMealPlayTimer = 6.6;
        SetClip("eat"); clipClock = 0; idleClock = 0;
        PreloadCurrentClipFrames();
        petHunger = Math.Min(100, petHunger + 34);
        petEnergy = Math.Min(100, petEnergy + 6);
        petMood = Math.Min(100, petMood + 5);
        AddPetXp(10);
        ShowBubble(autoTriggered ? "到饭点啦！开饭开饭" : "好耶！开饭开饭", 3.0);
        SaveSettings();
    }

    internal void FeedPetPublic() { if (petSystemEnabled) pendingFeedPet = true; }
    private bool pendingFeedPet = false;

    internal void SetPetSystemEnabled(bool en)
    {
        if (petSystemEnabled == en) { SaveSettings(); RefreshMenuChecks(); return; }
        petSystemEnabled = en;
        petLastUtcTicks = DateTime.UtcNow.Ticks;
        if (!petSystemEnabled)
        {
            pendingFeedPet = false;
            bioEffectiveSleep = false;
            bioHoldInPlace = false;
            bioMealPlayTimer = 0;
            bioForceSleepTimer = 0;
            bioSleepWakeGrace = 0;
            bioJustWokePending = false;
            pendingPostMealWash = false;
            bioSimTime = false;
            if (curClip == "eat") { SetClip("idle"); PreloadCurrentClipFrames(); }
        }
        else bioInitBubbleShown = true;
        SaveSettings();
        RefreshMenuChecks();
    }

    internal void PatPetPublic() { pendingHeadPat = true; }

    internal void PlayPetPublic()
    {
        bioSleepWakeGrace = 12.0;
        if (petSystemEnabled) { petMood = Math.Min(100, petMood + 8); AddPetXp(4); }
        SummonYarnNowPublic();
    }

    internal void TriggerBioNowPublic()
    {
        if (!petSystemEnabled) return;
        string lbl, mk, mn, nx;
        string ph = BioPet.EvaluatePhase(GetEffectiveMinutesOfDay(), bioWakeHour, bioSleepHour, out lbl, out mk, out mn, out nx);
        if (ph == "meal") { pendingFeedPet = true; return; }
        if (ph == "sleep" || ph == "nap")
        {
            bioForceSleepTimer = 12.0;
            bioMealPlayTimer = 0; bioHoldInPlace = false;
            bioSleepWakeGrace = 0;
            bioRestX = posX; bioRestY = posY; bioRestClock = 0;
            bioEffectiveSleep = true;
            awayMode = false; stayPutActive = false;
            SetClip("sleep"); PreloadCurrentClipFrames();
            ShowBubble(ph == "nap" ? "午后小憩一会儿~" : "晚安喵，睡觉觉~", 2.4);
            return;
        }
        if (ph == "windDown") { SetClip("stretch"); PreloadCurrentClipFrames(); ShowBubble("有点困了，伸个懒腰", 2.2); return; }
        SetClip("tailWag"); PreloadCurrentClipFrames(); ShowBubble("元气满满！陪你玩~", 2.0);
    }

    private void UpdateBioPet(double dt, double mx, double my)
    {
        if (!petSystemEnabled)
        {
            pendingFeedPet = false;
            bioEffectiveSleep = false;
            bioHoldInPlace = false;
            bioMealPlayTimer = 0;
            bioForceSleepTimer = 0;
            bioSleepWakeGrace = 0;
            bioJustWokePending = false;
            pendingPostMealWash = false;
            bioSimTime = false;
            bioPhase = "day";
            bioPhaseLabel = "纯光标模式";
            bioNextEvent = "未开启";
            petLastUtcTicks = DateTime.UtcNow.Ticks;
            petStatUiClock += dt;
            if (petStatUiClock >= 0.5)
            {
                petStatUiClock = 0;
                if (settingsFormRef != null && !settingsFormRef.IsDisposed && settingsFormRef.Visible)
                    settingsFormRef.RefreshPetStatsOnly();
            }
            petSaveClock += dt;
            if (petSaveClock >= 30.0) { petSaveClock = 0; SaveSettings(); }
            return;
        }
        string lbl, mk, mn, nx;
        bioPhase = BioPet.EvaluatePhase(GetEffectiveMinutesOfDay(), bioWakeHour, bioSleepHour, out lbl, out mk, out mn, out nx);
        bioPhaseLabel = lbl; bioNextEvent = nx;

        if (pendingFeedPet)
        {
            pendingFeedPet = false;
            StartBioMealInternal(false);
        }

        if (bioEnabled && bioPhase == "meal" && mk != "" && !yarnMode && !dragging)
        {
            string id = (bioSimTime ? ("sim" + Math.Floor(bioSimHour)) : DateTime.Now.ToString("yyyyMMdd")) + "_" + mk;
            if (id != lastBioMealFiredId)
            {
                lastBioMealFiredId = id;
                StartBioMealInternal(true);
            }
        }

        double curDx = mx - posX, curDy = my - posY;
        double distToMouse = Math.Sqrt(curDx * curDx + curDy * curDy);

        if (bioForceSleepTimer > 0) bioForceSleepTimer = Math.Max(0, bioForceSleepTimer - dt);
        double prevMealPlay = bioMealPlayTimer;
        if (bioMealPlayTimer > 0) bioMealPlayTimer = Math.Max(0, bioMealPlayTimer - dt);
        if (prevMealPlay > 0 && bioMealPlayTimer <= 0) pendingPostMealWash = true;

        bool wantBioSleep = (bioEnabled && (bioPhase == "sleep" || bioPhase == "nap")) || bioForceSleepTimer > 0;
        if (wantBioSleep && bioMealPlayTimer <= 0)
        {
            double wakeDist = (bioPhase == "nap" && bioForceSleepTimer <= 0) ? 105 * s : 215 * s;
            double wakeSpd = (bioPhase == "nap" && bioForceSleepTimer <= 0) ? 280 * s : 390 * s;
            if (distToMouse > wakeDist || smMouseSpeed > wakeSpd || leftDown)
                bioSleepWakeGrace = (bioPhase == "nap" && bioForceSleepTimer <= 0) ? 4.0 : 8.0;
            else
                bioSleepWakeGrace = Math.Max(0, bioSleepWakeGrace - dt);
        }
        else bioSleepWakeGrace = 0;

        bool prevSleep = bioEffectiveSleep;
        bioEffectiveSleep = wantBioSleep && bioSleepWakeGrace <= 0 && bioMealPlayTimer <= 0 && !yarnMode && !dragging;
        if (bioEffectiveSleep)
        {
            stayPutActive = false;
            if (!prevSleep) { bioRestX = posX; bioRestY = posY; bioRestClock = 0; }
        }
        bioHoldInPlace = bioMealPlayTimer > 0 && !dragging && !yarnMode;
        if (prevSleep && !bioEffectiveSleep && bioEnabled && !yarnMode && !dragging) bioJustWokePending = true;

        // Pet stat drift (real elapsed time rates; sleeping recovers energy)
        double hr = dt / 3600.0;
        petHunger = Clamp(petHunger - 6.0 * hr, 0, 100);
        if (bioEffectiveSleep || curClip == "sleep") petEnergy = Clamp(petEnergy + 16.0 * hr, 0, 100);
        else petEnergy = Clamp(petEnergy - 3.2 * hr, 0, 100);
        double targetMood = (petHunger > 35 && petEnergy > 25) ? 82 : 52;
        if (yarnMode) targetMood = 95;
        petMood = Clamp(petMood + (targetMood - petMood) * Math.Min(1.0, dt / 120.0), 0, 100);

        if (!bioInitBubbleShown)
        {
            bioInitBubbleShown = true;
            if (bioEnabled) ShowBubble("喵~ 今天也陪你一起", 2.4);
        }

        petHintClock -= dt;
        if (petHintClock <= 0)
        {
            petHintClock = 80 + rng.NextDouble() * 40;
            if (bioEnabled && bubbleClock <= 0 && !bioEffectiveSleep && !bioHoldInPlace)
            {
                if (petHunger < 28) ShowBubble("肚子咕咕叫，想吃饭饭", 2.6);
                else if (bioPhase == "windDown") ShowBubble("有点困了，准备睡觉啦", 2.6);
                else if (rng.Next(3) == 0) ShowBubble("喵~ 今天也很开心", 2.0);
            }
        }

        petStatUiClock += dt;
        if (petStatUiClock >= 0.5)
        {
            petStatUiClock = 0;
            if (settingsFormRef != null && !settingsFormRef.IsDisposed && settingsFormRef.Visible)
                settingsFormRef.RefreshPetStatsOnly();
        }
        petSaveClock += dt;
        if (petSaveClock >= 30.0) { petSaveClock = 0; SaveSettings(); }
    }

    private void SetClip(string name)
    {
        if (curClip != name)
        {
            curClip = name; clipClock = 0;
            if (name != customOneShotClip) customOneShotClip = null;
            PlayClipEnterSound(name);
        }
    }

    internal void RestartClipWithSound(string name)
    {
        curClip = name; clipClock = 0; idleClock = 0;
        if (name != customOneShotClip) customOneShotClip = null;
        PlayClipEnterSound(name);
        PreloadCurrentClipFrames();
    }

    private void EnsureAudio()
    {
        if (audio == null)
        {
            try { audio = new PetAudio(Path.Combine(baseDir, "sounds")); } catch { }
        }
        if (audio != null)
        {
            audio.Enabled = soundEnabled;
            audio.MuteForTest = portalMuteForTest || (runSelfTestSeconds > 0);
            if (portalFx != null) portalFx.AudioSink = audio;
        }
    }

    private void PlaySlotSafe(string slotKey, double loud, int minGapMs)
    {
        EnsureAudio();
        if (audio != null) audio.PlaySlot(slotKey, loud, minGapMs);
    }

    private void PlayClipEnterSound(string name)
    {
        EnsureAudio();
        if (audio == null) return;
        if (name == "meow") audio.PlaySlot("meow", 0.8, 120);
        else if (name == "pawLeft" || name == "pawRight") audio.PlaySlot("pat", 0.85, 60);
        else if (name == "pawBoth") audio.PlaySlot("pats", 0.85, 90);
        else if (name == "purr360") audio.PlaySlot("purr", 0.85, 200);
        else if (name == "roll") audio.PlaySlot("roll", 0.85, 200);
        else if (name == "spinFall")
        {
            double nowS = DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;
            delayedSfx.Add(new DelayedSfx("fall", nowS + 0.45));
        }
        else
        {
            PlayCustomActionAudio(name);
        }
    }

    private readonly Dictionary<string, double> customActionSoundLastPlay = new Dictionary<string, double>();

    private void PlayCustomActionAudio(string clipName)
    {
        if (!soundEnabled || portalMuteForTest || runSelfTestSeconds > 0) return;
        CustomActionItem ca = AssetResolver.GetCustomNewAction(clipName);
        bool isOv = false;
        if (ca == null) { ca = AssetResolver.FindOverride(clipName); isOv = (ca != null); }
        if (ca != null && !string.IsNullOrEmpty(ca.SoundRel))
        {
            string fp = CustomAssetStore.Instance.AbsFromRel(ca.SoundRel);
            if (File.Exists(fp))
            {
                bool mp3 = fp.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase);
                double lenSec = 0; int lms;
                if (CustomMci.TryGetLengthMs(fp, mp3, out lms)) lenSec = lms / 1000.0;
                double lastT;
                double nowT = Environment.TickCount / 1000.0;
                if (customActionSoundLastPlay.TryGetValue(clipName, out lastT) && nowT - lastT < Math.Max(0.4, lenSec * 0.8)) return;
                customActionSoundLastPlay[clipName] = nowT;
                CustomMci.PlayAsync(fp, 850, isOv ? "custom_ov_" + clipName : "custom_act_" + clipName, 3);
                return;
            }
        }
        if (ca != null || isOv) PlaySlotSafe("action_enter", 0.85, 120);
    }

    private static double WrapAngle(double a)
    {
        while (a > Math.PI) a -= 2 * Math.PI;
        while (a < -Math.PI) a += 2 * Math.PI;
        return a;
    }

    private bool IsPaw(string c) { return c == "pawLeft" || c == "pawRight" || c == "pawBoth"; }

    private void TriggerPaw(int kind)
    {
        double now = Environment.TickCount / 1000.0;
        if (now - lastSwatClock < 0.13) return;
        lastSwatClock = now;
        if (curClip == "loaf") { loafCooldown = 18.0; loafMinHoldTimer = 0; mouseStillSec = 0; }
        string target;
        if (kind == 1)
        {
            if (leftClickMode == 1) target = "pawLeft";
            else if (leftClickMode == 2) target = "pawRight";
            else if (leftClickMode == 3) target = "pawBoth";
            else target = (curClip == "pawLeft") ? "pawRight" : "pawLeft";
        }
        else if (kind == 2) target = "pawRight";
        else target = "pawBoth";
        curClip = target; clipClock = 0; idleClock = 0;
        PlayClipEnterSound(target);
        PreloadCurrentClipFrames();
    }

    private void OnTick(object sender, EventArgs e)
    {
        int nowMs = Environment.TickCount;
        if (firstRunGuidePending)
        {
            int diff = unchecked(nowMs - firstRunGuideAtMs);
            if (diff >= 0)
            {
                firstRunGuidePending = false;
                ShowOnboardingGuideOnce();
            }
        }
        double dt = (nowMs - lastTickMs) / 1000.0;
        lastTickMs = nowMs;
        if (dt <= 0 || dt > 0.1) dt = 0.016;

        ProcessHotkey();

        if (portalFx != null && portalFx.Active)
        {
            try
            {
                portalFx.Update(dt,
                    delegate(string targetCoat) { SetCoat(targetCoat); RefreshMenuChecks(); },
                    delegate(string nextTarget)
                    {
                        if (!string.IsNullOrEmpty(nextTarget) && nextTarget != coat)
                        {
                            if (portalEnabled) StartPortalSwapNow(nextTarget);
                            else SetCoat(nextTarget);
                        }
                    });
            }
            catch (Exception pex) { Log("Portal update err: " + pex); }
            pendingPaw = 0; awayMode = false; stayPutActive = false; yarnKickPending = false;
            leapSlowWalkTimer = 0; loafMinHoldTimer = 0; resumeHoldClock = 0;
        }

        if (pendingExitYarn)
        {
            pendingExitYarn = false;
            if (yarnMode) ExitYarnMode(true);
        }
        if (pendingEndDragFromHook)
        {
            pendingEndDragFromHook = false;
            if (dragging) EndDrag();
        }
        CheckMouseHookWatchdog();
        if (pendingYarnPlace)
        {
            double px = pendingYarnPlaceX, py = pendingYarnPlaceY;
            pendingYarnPlace = false;
            if (catVisible) EnterYarnMode(px, py);
        }
        EnsureAudio();
        double nowSecAbs = DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;
        PollCustomTriggers(dt, nowSecAbs);

        // Pending wheel pulses -> Scroll roll (original scrollPulse: 0.25s cooldown, wakes sleeping cat)
        if (pendingWheelDelta != 0)
        {
            pendingWheelDelta = 0;
            if (trigScroll && catVisible && !portalFx.Active && loadHoldClock <= 0 && origRestClock <= 0) TriggerScrollRoll();
        }

        // System master volume polling (Core Audio) -> Volume meow + #vol HUD
        if (volHudClock > 0) volHudClock = Math.Max(0, volHudClock - dt);
        if (volSetSuppressClock > 0) volSetSuppressClock = Math.Max(0, volSetSuppressClock - dt);
        sysVolPollClock -= dt;
        if (sysVolPollClock <= 0)
        {
            sysVolPollClock = 0.14;
            float svLv; bool svMt;
            if (SystemVolume.TryGet(out svLv, out svMt))
            {
                if (volSetSuppressClock <= 0 && trigVolume && catVisible && !portalFx.Active && lastSysVolSeen >= 0)
                {
                    double diff = Math.Abs(svLv - lastSysVolSeen);
                    bool muteFlip = (svMt != lastSysMuteSeen);
                    if (diff >= 0.018 || muteFlip) TriggerVolumeAction(false, svLv, svMt);
                }
                if (volSetSuppressClock <= 0 || volHudClock > 0) { lastSysVolSeen = svLv; lastSysMuteSeen = svMt; }
                else { lastSysVolSeen = svLv; lastSysMuteSeen = svMt; }
            }
        }

        // Delayed fall sound landing on ground impact
        for (int di = delayedSfx.Count - 1; di >= 0; di--)
        {
            if (nowSecAbs >= delayedSfx[di].DueSec)
            {
                string k = delayedSfx[di].Key;
                delayedSfx.RemoveAt(di);
                if (audio != null && soundEnabled)
                {
                    if (k == "fall") PlaySlotSafe("fall", 0.9, 400);
                    else audio.Play(k, 0.9, 400);
                }
            }
        }

        // Load / Rest / Move demo / Scroll cooldown clocks
        if (loadHoldClock > 0)
        {
            loadHoldClock = Math.Max(0, loadHoldClock - dt);
            if (loadHoldClock <= 0 && curClip == "loading") { SetClip("idle"); idleClock = 0; PreloadCurrentClipFrames(); }
        }
        if (origRestClock > 0)
        {
            origRestClock = Math.Max(0, origRestClock - dt);
            if (origRestClock <= 0 && (curClip == "sleep" || curClip == "lieDown"))
            {
                SetClip("wake"); clipClock = 0; PreloadCurrentClipFrames();
                resumeHoldClock = TrickHoldSeconds("wake") + 0.1;
                bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 10);
            }
        }
        if (moveDemoClock > 0)
        {
            double prevMove = moveDemoClock;
            moveDemoClock = Math.Max(0, moveDemoClock - dt);
            double k = 1.0 - moveDemoClock / 4.2;
            double th = k * 2 * Math.PI;
            moveDemoTargetX = moveDemoOriginX + 150 * s * Math.Sin(2 * th) * 0.94;
            moveDemoTargetY = moveDemoOriginY + 105 * s * Math.Sin(th) * 0.96;
            if (prevMove > 0 && moveDemoClock <= 0) SetClip("idle");
        }
        if (scrollCooldownClock > 0) scrollCooldownClock = Math.Max(0, scrollCooldownClock - dt);
        if (yarnDemoClock > 0)
        {
            yarnDemoClock = Math.Max(0, yarnDemoClock - dt);
            if (yarnDemoClock <= 0 && yarnDemoAutoExit && yarnMode && !yarnBallHeld) { yarnDemoAutoExit = false; ExitYarnMode(true); }
        }

        if (petSizeApplyPending)
        {
            uint nowTickMs = (uint)Environment.TickCount;
            if ((uint)(nowTickMs - lastPetSizeRebuildMs) >= 60u)
            {
                petSizeApplyPending = false;
                lastPetSizeRebuildMs = nowTickMs;
                ApplyPetCanvasSizeDib();
            }
        }
        if (resumeHoldClock > 0) resumeHoldClock = Math.Max(0, resumeHoldClock - dt);
        if (leapCooldown > 0) leapCooldown = Math.Max(0, leapCooldown - dt);
        if (leapSlowWalkTimer > 0) leapSlowWalkTimer = Math.Max(0, leapSlowWalkTimer - dt);
        if (loafCooldown > 0) loafCooldown = Math.Max(0, loafCooldown - dt);
        if (loafMinHoldTimer > 0) loafMinHoldTimer = Math.Max(0, loafMinHoldTimer - dt);
        if (pendingDemoClip != null)
        {
            string dc = pendingDemoClip; pendingDemoClip = null;
            if (yarnMode) ExitYarnMode(false);
            if (dragging || dragPending) CancelDragState();
            stayPutActive = false; awayMode = false; resumeHoldClock = 0;
            if (dc != "eat") { bioMealPlayTimer = 0; bioHoldInPlace = false; }
            if (dc != "sleep" && dc != "lieDown") { bioForceSleepTimer = 0; bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 8); bioEffectiveSleep = false; }
            if (dc == "leap")
            {
                Native.POINT dmp; Native.GetCursorPos(out dmp);
                StartLeapToward(dmp.X, dmp.Y, true);
            }
            else
            {
                SetClip(dc); clipClock = 0; idleClock = 0; PreloadCurrentClipFrames();
                CustomActionItem demoCa = AssetResolver.GetCustomNewAction(dc);
                if (demoCa != null)
                {
                    resumeHoldClock = TrickHoldSeconds(dc) + 0.05;
                    customOneShotClip = demoCa.Loop ? dc : null;
                    PlayCustomActionAudio(dc);
                }
                else if (dc == "loaf")
                {
                    loafMinHoldTimer = 5.0; mouseStillSec = 0; loafCooldown = 0;
                    ShowBubble("揣手手，变成小面包~", 2.2);
                }
                else if (dc != "walk" && dc != "run")
                {
                    CustomActionItem ovCa = AssetResolver.FindOverride(dc);
                    resumeHoldClock = (ActionFx.IsNewTrick(dc) || ovCa != null) ? (TrickHoldSeconds(dc) + 0.05) : 0.85;
                    if (ovCa != null && ovCa.Loop) customOneShotClip = dc;
                }
            }
        }

        if (pendingHeadPat)
        {
            pendingHeadPat = false;
            if (!dragging)
            {
                idleClock = 0;
                if (yarnMode)
                {
                    // Gentle head pat inside yarn corner: meow happily, keep playing with the ball afterwards
                    resumeHoldClock = 1.15;
                    SetClip("meow"); clipClock = 0; PreloadCurrentClipFrames();
                    ShowBubble("喵~ 好舒服呀", 1.8);
                    yarnPlayTimer = 0; nextYarnSwat = Math.Max(nextYarnSwat, 1.8);
                    yarnKickPending = false; delayedYarnKicks.Clear();
                }
                else if (trickPurrEnabled && rng.NextDouble() < 0.30)
                {
                    SetClip("purr360"); PreloadCurrentClipFrames();
                    resumeHoldClock = TrickHoldSeconds("purr360") + 0.05;
                    ShowBubble("咕噜咕噜~ 开心转圈圈", 2.0);
                }
                else
                {
                    resumeHoldClock = 1.05;
                    SetClip("meow"); PreloadCurrentClipFrames();
                    ShowBubble("喵~ 好舒服呀", 1.8);
                }
                if (petSystemEnabled) petMood = Math.Min(100, petMood + 7); AddPetXp(2);
                bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 8.0);
            }
        }
        // Swallowed WM_LBUTTONDOWN makes GetAsyncKeyState(VK_LBUTTON) read UP even while button is physically held.
        // Use hook-tracked swallowedLeftHeld as source of truth so real drags are never cancelled on first tick.
        if ((dragging || dragPending) && !testHoldDragButton && !dragDemoActive && !swallowedLeftHeld)
        {
            if (dragging) EndDrag(); else { dragPending = false; swallowDragLeftUp = false; }
        }
        if (bubbleClock > 0) bubbleClock = Math.Max(0, bubbleClock - dt);
        if (landSquashClock > 0) landSquashClock = Math.Max(0, landSquashClock - dt);

        if (pendingPaw != 0 && (portalFx == null || !portalFx.Active))
        {
            int p = pendingPaw; pendingPaw = 0;
            if (!yarnMode && !dragging) TriggerPaw(p);
        }
        if (leftDown != appliedLeftDown)
        {
            appliedLeftDown = leftDown;
            cursors.SetPressState(leftDown && dotEnabled && catVisible);
        }

        Native.POINT mp = GetEffectiveCursorPos();
        // Refresh visual head cache & hover state up-front so this tick's movement/swat freeze responds with zero frame lag
        WarmHeadBoxCacheForCurrentFrame();
        headHoverActive = ComputeHeadHover(mp.X, mp.Y);
        double mdx = mp.X - lastMx, mdy = mp.Y - lastMy;
        lastMx = mp.X; lastMy = mp.Y;
        double mouseSpeed = Math.Sqrt(mdx * mdx + mdy * mdy) / dt;
        smMouseSpeed += (mouseSpeed - smMouseSpeed) * (1.0 - Math.Exp(-dt / 0.09));

        UpdateBioPet(dt, mp.X, mp.Y);

        double mdxCat = mp.X - posX, mdyCat = mp.Y - posY;
        double trueMouseDist = Math.Sqrt(mdxCat * mdxCat + mdyCat * mdyCat);
        if (stillAnchorX < -100000 || Math.Sqrt((mp.X - stillAnchorX) * (mp.X - stillAnchorX) + (mp.Y - stillAnchorY) * (mp.Y - stillAnchorY)) > 22 * s)
        { stillAnchorX = mp.X; stillAnchorY = mp.Y; mouseStillSec = 0; }
        else mouseStillSec += dt;
        if (yarnMode || dragging || awayMode || bioEffectiveSleep || bioHoldInPlace || curClip == "leap")
        { mouseStillSec = 0; if (curClip != "loaf") loafCooldown = Math.Max(loafCooldown, 3.0); }

        if (pendingPostMealWash)
        {
            pendingPostMealWash = false;
            if (trickFaceWashEnabled && !yarnMode && !dragging && !bioEffectiveSleep && !bioHoldInPlace && curClip == "eat")
            {
                SetClip("faceWash"); clipClock = 0; idleClock = 0;
                resumeHoldClock = TrickHoldSeconds("faceWash") + 0.1;
                PreloadCurrentClipFrames();
                ShowBubble("吃饱啦，洗把脸~", 2.0);
            }
        }
        if (bioJustWokePending)
        {
            bioJustWokePending = false;
            if (trickYawnEnabled && !yarnMode && !dragging && !bioEffectiveSleep)
            {
                SetClip("wake"); clipClock = 0; idleClock = 0;
                resumeHoldClock = TrickHoldSeconds("wake") + 0.1;
                PreloadCurrentClipFrames();
            }
        }
        if (trueMouseDist < 0.7 * leapMinDist * s) leapFarExcursionRolled = false;
        else if (!leapFarExcursionRolled && trueMouseDist >= leapMinDist * s && (portalFx == null || !portalFx.Active))
        {
            leapFarExcursionRolled = true;
            if (trickLeapEnabled && leapCooldown <= 0 && CanStartAmbientTrick())
            {
                if (rng.NextDouble() < leapProb) StartLeapToward(mp.X, mp.Y, false);
                else leapCooldown = 3.0;
            }
        }

        if (dragPending && !dragging)
        {
            double pmDx = mp.X - dragStartMx, pmDy = mp.Y - dragStartMy;
            long heldMs = Environment.TickCount - dragPendingStartMs;
            if (pmDx * pmDx + pmDy * pmDy > 16.0 || heldMs >= 110) BeginDrag();
        }
        if (dragging)
        {
            if (dragDemoActive)
            {
                dragDemoClock += dt;
                dragWantVX = dragDemoOrigVX + Math.Sin(dragDemoClock * 2.8) * 95 * s;
                dragWantVY = dragDemoOrigVY - 20 * s + Math.Sin(dragDemoClock * 5.6) * 16 * s;
                dragTargetX = dragWantVX; dragTargetY = dragWantVY;
                if (dragDemoClock >= 3.4) EndDrag();
            }
            else
            {
                dragWantVX = mp.X + dragGrabRelVX;
                dragWantVY = mp.Y + dragGrabRelVY;
                dragTargetX = dragWantVX; dragTargetY = dragWantVY;
            }
        }

        int nowMs2 = Environment.TickCount;
        double sinceType = (nowMs2 - lastTypeMs) / 1000.0;
        double sinceBtn = (nowMs2 - lastBtnMs) / 1000.0;

        if (yarnMode || !awayEnabled || !catVisible || bioEffectiveSleep || bioHoldInPlace) awayMode = false;
        else if (!awayMode && sinceType < 0.7 && sinceBtn > 0.5)
        {
            awayMode = true;
            awayClock = 0; awayPlayTimer = 1.8;
            Rectangle wa0 = Screen.FromPoint(new Point(mp.X, mp.Y)).WorkingArea;
            awaySpotX = (mp.X < wa0.Left + wa0.Width * 0.5) ? (wa0.Right - 155 * s) : (wa0.Left + 155 * s);
            awaySpotY = wa0.Bottom - 140 * s;
        }
        else if (awayMode)
        {
            if (sinceBtn < 0.25 || sinceType > awayReturnSec)
            {
                awayMode = false;
                returnEaseClock = 1.4; // calm trot back instead of bolting
            }
        }
        if (returnEaseClock > 0) returnEaseClock = Math.Max(0, returnEaseClock - dt);

        // Move demo figure-8 target position (computed fresh)
        if (moveDemoClock > 0)
        {
            double kM = 1.0 - moveDemoClock / 4.2;
            double thM = kM * 2 * Math.PI;
            moveDemoTargetX = moveDemoOriginX + 150 * s * Math.Sin(2 * thM) * 0.94;
            moveDemoTargetY = moveDemoOriginY + 105 * s * Math.Sin(thM) * 0.96;
        }
        // headHoverActive is evaluated after lastRenderWinX/Y & curClip are finalized for this frame

        double targetX, targetY, deadZone, maxSpd, gain, tauAcc;
        if (portalFx != null && portalFx.Active)
        {
            targetX = portalFreezeX; targetY = portalFreezeY; deadZone = 0; maxSpd = 0; gain = 0; tauAcc = 0.05;
        }
        else if (curClip == "leap" && !dragging)
        {
            targetX = posX; targetY = posY;
            deadZone = 0; maxSpd = 0; gain = 0; tauAcc = 0.1;
        }
        else if (curClip == "loaf" && !dragging)
        {
            targetX = posX; targetY = posY;
            deadZone = 5 * s; maxSpd = 20 * s; gain = 4.0; tauAcc = 0.2;
        }
        else if (dragging)
        {
            targetX = posX; targetY = posY;
            deadZone = 0; maxSpd = 0; gain = 0; tauAcc = 0.05;
        }
        else if ((dragPending || (headHoverActive && (!yarnMode || yarnSettled))) && !dragging)
        {
            targetX = posX; targetY = posY;
            deadZone = 0; maxSpd = 0; gain = 0; tauAcc = 0.04;
        }
        else if (bioEffectiveSleep || bioHoldInPlace)
        {
            targetX = bioEffectiveSleep ? bioRestX : posX;
            targetY = bioEffectiveSleep ? bioRestY : posY;
            deadZone = bioEffectiveSleep ? 12 * s : 5 * s; maxSpd = 160 * s; gain = 3.2; tauAcc = 0.2;
        }
        else if (loadHoldClock > 0 || origRestClock > 0)
        {
            targetX = posX; targetY = posY;
            deadZone = 0; maxSpd = 0; gain = 0; tauAcc = 0.06;
        }
        else if (moveDemoClock > 0 && !dragging)
        {
            targetX = moveDemoTargetX; targetY = moveDemoTargetY;
            deadZone = 10 * s; maxSpd = maxSpeedBase * s; gain = 6.5 * followGainScale; tauAcc = 0.09 * smoothTauScale;
        }
        else if (stayPutActive)
        {
            targetX = stayPutX; targetY = stayPutY;
            deadZone = 3 * s; maxSpd = 220 * s; gain = 6.0; tauAcc = 0.14;
        }
        else if (yarnMode)
        {
            yarnEnterTimer += dt;
            double ytdx = yarnTargetX - posX, ytdy = yarnTargetY - posY;
            double distYarnT = Math.Sqrt(ytdx * ytdx + ytdy * ytdy);
            // Settle only when actually next to the ball (3.2s timer previously parked cat far away across screens)
            bool activeDragBall = yarnBallHeld && yarnDragMoved;
            if (!activeDragBall && !yarnSettled && distYarnT < 18 * s) yarnSettled = true;
            if (activeDragBall && yarnSettled && (Math.Sqrt(velX * velX + velY * velY) > 26 * s || Math.Abs(yarnDragVelX) + Math.Abs(yarnDragVelY) > 150)) yarnSettled = false;
            if (!yarnSettled && yarnBallHeld && yarnDragMoved) RecomputeYarnTargetFromHome(false);
            targetX = yarnTargetX;
            targetY = yarnTargetY;
            deadZone = yarnSettled ? 2 * s : 8 * s;
            if (yarnSettled || distYarnT <= 240 * s) { maxSpd = 380 * s; gain = yarnSettled ? 8.0 : 3.4; tauAcc = 0.14; }
            else
            {
                // Brisk trot/run when ball is far away (e.g. placed or dragged onto another monitor)
                maxSpd = Math.Min(Math.Max(380 * s, maxSpeedBase * 0.8 * s), 920 * s);
                gain = 5.4; tauAcc = 0.11;
            }
        }
        else if (resumeHoldClock > 0)
        {
            targetX = posX; targetY = posY;
            deadZone = 4 * s; maxSpd = 60 * s; gain = 4.0; tauAcc = 0.2;
        }
        else
        {
            targetX = awayMode ? awaySpotX : mp.X;
            targetY = awayMode ? awaySpotY : mp.Y;
            deadZone = awayMode ? 12 * s : 24 * s;
            if (awayMode) { maxSpd = awaySpeedBase * s; gain = 3.0; }
            else if (leapSlowWalkTimer > 0) { maxSpd = Math.Min(maxSpeedBase * s, 95 * s); gain = 3.0; tauAcc = 0.18 * smoothTauScale; }
            else if (returnEaseClock > 0) { maxSpd = Math.Max(180, Math.Min(maxSpeedBase, awaySpeedBase * 1.2)) * s; gain = 4.2 * followGainScale; }
            else { maxSpd = maxSpeedBase * s; gain = 6.5 * followGainScale; }
            tauAcc = (awayMode ? 0.15 : (leapSlowWalkTimer > 0 ? 0.18 : 0.09)) * smoothTauScale;
        }
        double tdx = targetX - posX, tdy = targetY - posY;
        double distT = Math.Sqrt(tdx * tdx + tdy * tdy);
        double rem = Math.Max(0.0, distT - deadZone);
        double desSpd = Math.Min(rem * gain, maxSpd);
        double desVx = distT > 1e-3 ? (tdx / distT) * desSpd : 0;
        double desVy = distT > 1e-3 ? (tdy / distT) * desSpd : 0;
        double aAlpha = 1.0 - Math.Exp(-dt / tauAcc);
        velX += (desVx - velX) * aAlpha;
        velY += (desVy - velY) * aAlpha;
        posX += velX * dt;
        posY += velY * dt;
        if (portalFx != null && portalFx.Active)
        {
            posX = portalFreezeX; posY = portalFreezeY; velX = 0; velY = 0; heading = portalFreezeHeading;
        }
        double vx = velX, vy = velY;
        if (dragging)
        {
            // Swing driven by mouse velocity while cat's visual head is locked under cursor
            vx = Clamp((mp.X - prevDragMx) / Math.Max(0.004, dt), -1800 * s, 1800 * s);
            vy = Clamp((mp.Y - prevDragMy) / Math.Max(0.004, dt), -1800 * s, 1800 * s);
        }
        prevDragMx = mp.X; prevDragMy = mp.Y;
        double speed = Math.Sqrt(vx * vx + vy * vy);
        double distCursor = distT;

        if (dragging)
        {
            double swTarget = Clamp(-vx * 0.00042 * dragSwingScale, -0.52, 0.52);
            double swAcc = -36.0 * (swingAngle - swTarget) - 4.8 * swingVel;
            swingVel += swAcc * dt; swingAngle += swingVel * dt;
            liftHeightPx += (52f - liftHeightPx) * (1.0 - Math.Exp(-dt / 0.16));
            heading = WrapAngle(heading + WrapAngle(0.3 - heading) * (1.0 - Math.Exp(-dt / 0.22)));
            if (curClip != "drag") { SetClip("drag"); PreloadCurrentClipFrames(); }
        }
        else
        {
            liftHeightPx += (0 - liftHeightPx) * (1.0 - Math.Exp(-dt / 0.08));
            swingAngle += (0 - swingAngle) * (1.0 - Math.Exp(-dt / 0.12));
        }

        if (dragging)
        {
            // Hanging in the air: keep drag pose, skip heading walk/run logic below
        }
        else if (stayPutActive && (Math.Sqrt((mp.X - posX) * (mp.X - posX) + (mp.Y - posY) * (mp.Y - posY)) > dragStayRadius * s))
        {
            stayPutActive = false; SetClip("walk"); PreloadCurrentClipFrames();
        }
        else if (yarnMode)
        {
            if (!yarnSettled)
            {
                double dxGoal = yarnTargetX - posX, dyGoal = yarnTargetY - posY;
                double targetH = (speed > 45 * s) ? Math.Atan2(vx, vy) : Math.Atan2(dxGoal, dyGoal);
                if (Math.Abs(dxGoal) + Math.Abs(dyGoal) > 4 || speed > 45 * s)
                    heading = WrapAngle(heading + WrapAngle(targetH - heading) * (1.0 - Math.Exp(-dt / 0.13)));
            }
            else if (!IsPaw(curClip))
            {
                heading = WrapAngle(heading + WrapAngle(yarnHeading - heading) * (1.0 - Math.Exp(-dt / 0.13)));
            }
        }
        else if (loadHoldClock > 0)
        {
            heading = WrapAngle(heading + WrapAngle(0.0 - heading) * (1.0 - Math.Exp(-dt / 0.16)));
        }
        else if (origRestClock > 0 && curClip == "sleep")
        {
            heading = WrapAngle(heading + WrapAngle(2.0 - heading) * (1.0 - Math.Exp(-dt / 0.3)));
        }
        else if (!dragging && !stayPutActive && !IsPaw(curClip) && speed > 35 * s)
        {
            double targetH = Math.Atan2(vx, vy);
            heading = WrapAngle(heading + WrapAngle(targetH - heading) * (1.0 - Math.Exp(-dt / 0.18)));
        }
        int dir8 = ((int)Math.Round(heading / (Math.PI / 4.0)) % 8 + 8) % 8;

        if (yarnMode && !yarnSettled && !dragging && !dragPending
            && curClip != "walk" && curClip != "run" && curClip != "leap")
        {
            SetClip("walk"); PreloadCurrentClipFrames();
        }
        if (!Clips.All.ContainsKey(curClip)) curClip = "idle";
        ClipDef def = Clips.All[curClip];
        bool oneShot = !def.Loop;

        double targetHz = 1.0;
        if (curClip == "walk") targetHz = Math.Min(1.95, Math.Max(0.40, speed / (120 * s)));
        else if (curClip == "run") targetHz = Math.Min(2.5, Math.Max(1.2, speed / (110 * s)));
        curGaitHz += (targetHz - curGaitHz) * (1.0 - Math.Exp(-dt / 0.12));
        double gaitAdv = (curClip == "walk") ? curGaitHz * 0.72 : (curClip == "run" ? curGaitHz * 0.44 : 1.0);
        if (curClip == "leap") gaitAdv = 1.0;
        else
        {
            if (curClip != "walk" && curClip != "run") gaitAdv *= animSpeedScale;
            if (ActionFx.IsNewTrick(curClip)) gaitAdv *= trickAmpScale;
        }
        clipClock += dt * gaitAdv;

        // Deterministic leap trajectory matching the baked pose phases (feet planted 0-0.20 & cushion 0.60-0.78)
        if (curClip == "leap" && !dragging)
        {
            double uL = clipClock / Math.Max(0.05, Clips.All["leap"].Duration);
            if (uL < 0.20) { posX = leapStartX; posY = leapStartY; leapLiftPx = 0; }
            else if (uL < 0.60)
            {
                double tAir = (uL - 0.20) / 0.40;
                posX = leapStartX + (leapLandX - leapStartX) * tAir;
                posY = leapStartY + (leapLandY - leapStartY) * tAir;
                leapLiftPx = Math.Sin(Math.PI * tAir) * 62.0 * s;
            }
            else { posX = leapLandX; posY = leapLandY; leapLiftPx = 0; }
            velX = 0; velY = 0; vx = 0; vy = 0; speed = 0;
        }
        else if (leapLiftPx != 0) leapLiftPx = 0;

        if (dragging && curClip == "drag")
        {
            // Exact visual-head lock: compute window offset needed so drawn visual head center lands at (dragWantVX, dragWantVY).
            // Compensates liftHeightPx, swing rotation & squash so cat hangs from your hand instead of drifting above cursor.
            WarmHeadBoxCacheForCurrentFrame();
            int dN, iD, bIdx; GetFrameIndexInfo("drag", out dN, out iD, out bIdx);
            int wd8L = ((dN % 8) + 8) % 8;
            double vcxL, vcyL, vrxL, vryL;
            GetVisualBoxCached("walk", wd8L, bIdx, out vcxL, out vcyL, out vrxL, out vryL);
            double sqL = 1.0;
            if (landSquashClock > 0) { double kL = 1.0 - landSquashClock / 0.42; sqL = 1.0 - 0.16 * Math.Sin(Math.PI * kL); }
            double thL = swingAngle, caL = Math.Cos(thL), saL = Math.Sin(thL);
            double txL = vcxL - 150.0, tyL = (vcyL - 118.0) * sqL;
            double vfxL = 150.0 + txL * caL - tyL * saL;
            double vfyL = (118.0 - liftHeightPx) + txL * saL + tyL * caL;
            double wantGX = dragWantVX + (AnchorX - vfxL) * s;
            double wantGY = dragWantVY + (AnchorY - vfyL) * s;
            double prevPX = posX, prevPY = posY;
            posX = wantGX + Math.Sin(heading) * (42 * s);
            posY = wantGY - (86 - Math.Cos(heading) * 26) * s;
            velX = (posX - prevPX) / Math.Max(0.004, dt);
            velY = (posY - prevPY) / Math.Max(0.004, dt);
        }

        if (loadHoldClock > 0)
        {
            idleClock += dt; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (curClip != "loading") { SetClip("loading"); PreloadCurrentClipFrames(); }
        }
        else if (origRestClock > 0)
        {
            idleClock += dt; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (origRestClock < 5.0)
            {
                if (curClip != "sleep") { SetClip("sleep"); PreloadCurrentClipFrames(); }
            }
            else if (curClip != "lieDown" && curClip != "sleep") { SetClip("lieDown"); PreloadCurrentClipFrames(); }
        }
        else if (oneShot)
        {
            double scaledT = clipClock * def.Speed;
            // Leap feet touch down at u=0.60; keep only a ~0.1s landing cushion then resume normal follow immediately.
            double leapFinishSec = def.Duration * 0.60 + 0.1;
            bool finished = (curClip == "leap") ? (clipClock >= leapFinishSec) : (scaledT >= def.Duration);
            bool breakByMove = curClip != "leap" && !bioHoldInPlace && !bioEffectiveSleep && !yarnMode && resumeHoldClock <= 0 && !awayMode && !IsPaw(curClip) && curClip != "lieDown" && (!ActionFx.IsNewTrick(curClip) || distCursor > 280 * s) && (distCursor > 125 * s || speed > 1000 * s);
            if (finished || breakByMove)
            {
                if (finished && curClip == "leap")
                {
                    leapLiftPx = 0;
                    leapSlowWalkTimer = 0; leapCooldown = 9.0;
                    resumeHoldClock = 0; returnEaseClock = 0;
                    SetClip(distCursor > 34 * s ? "walk" : "idle"); idleClock = 0; PreloadCurrentClipFrames();
                }
                else if (finished && curClip == "wake" && trickYawnEnabled && !bioEffectiveSleep && !yarnMode && !awayMode)
                {
                    SetClip("yawnStretch"); clipClock = 0; idleClock = 0;
                    resumeHoldClock = TrickHoldSeconds("yawnStretch") + 0.1;
                    PreloadCurrentClipFrames();
                    ShowBubble("喵呜——伸个懒腰", 2.0);
                }
                else if (finished && curClip == "eat" && bioHoldInPlace && bioMealPlayTimer > 0.6)
                {
                    // During a meal hold, replay eating seamlessly without flashing back to sit
                    clipClock = 0;
                    idleClock = 0;
                }
                else
                {
                    string next;
                    if (yarnMode) next = (curClip == "meow") ? "idle" : "sit";
                    else
                    {
                        next = def.Next ?? "idle";
                        if (!sleepEnabled && next == "sleep") next = "sit";
                        if (def.Name == "stretch") next = "sit";
                        if (next != "sleep" && distCursor > 34 * s && !awayMode) next = "walk";
                        if (awayMode) next = (curClip == "stretch" || def.Name == "lieDown") ? "sit" : "idle";
                    }
                    SetClip(next);
                    idleClock = 0;
                }
            }
        }
        else if (curClip != null && curClip == customOneShotClip)
        {
            // Loop-capable custom action triggered by hotkey / tray / click: play exactly one full cycle then return
            double scaledLoopT = clipClock * def.Speed;
            if (scaledLoopT >= def.Duration)
            {
                customOneShotClip = null;
                resumeHoldClock = 0;
                string nx = (!string.IsNullOrEmpty(def.Next) && Clips.All.ContainsKey(def.Next)) ? def.Next : "idle";
                if (nx != "sleep" && nx != "lieDown" && distCursor > 34 * s && !awayMode && !yarnMode) nx = "walk";
                if (yarnMode) nx = "sit";
                SetClip(nx); clipClock = 0; idleClock = 0;
            }
        }
        else if (portalFx != null && portalFx.Active)
        {
            idleClock = 0; resumeHoldClock = 0; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0; pendingPaw = 0;
            if (curClip != "idle") { SetClip("idle"); PreloadCurrentClipFrames(); }
        }
        else if (yarnMode)
        {
            idleClock += dt;
            walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            bool holdForGrab = headHoverActive || dragPending;
            if (!yarnSettled)
            {
                if (dragPending)
                {
                    if (curClip != "idle") { SetClip("idle"); PreloadCurrentClipFrames(); }
                }
                else if (curClip != "walk") { SetClip("walk"); PreloadCurrentClipFrames(); }
            }
            else
            {
                if (curClip == "walk" || curClip == "run") { SetClip("sit"); idleClock = 0; }
                if (!holdForGrab) yarnPlayTimer += dt;
                if (!holdForGrab && !IsPaw(curClip) && curClip != "meow" && curClip != "stretch" && yarnPlayTimer >= nextYarnSwat)
                {
                    yarnPlayTimer = 0;
                    nextYarnSwat = (1.8 + rng.NextDouble() * 1.4) * yarnTempoScale;
                    double rPick = rng.NextDouble();
                    double pPounce = trickPounceEnabled ? 0.14 : 0.0;
                    double pBunny = trickBunnyEnabled ? 0.12 : 0.0;
                    double speedTrick = Math.Max(0.25, animSpeedScale * trickAmpScale);
                    if (rPick < pPounce)
                    {
                        // Twisting-butt pounce: paws slam floor around phase A=0.54 -> sync yarn impulse to exact contact frame
                        SetClip("pounce"); clipClock = 0; PreloadCurrentClipFrames();
                        double impactSec = 0.54 * Clips.All["pounce"].Duration / speedTrick;
                        yarnKickPending = true; yarnKickTimer = 0.14 - impactSec; yarnKickStr = 1.65;
                        nextYarnSwat = (Clips.All["pounce"].Duration / speedTrick) + 0.6;
                        ShowBubble("扭屁股——扑！", 1.5);
                        dbgSwatCount++;
                    }
                    else if (rPick < pPounce + pBunny)
                    {
                        // Bunny kick: rhythmic hind-leg peaks at A=0.25, 0.35, 0.45, 0.55 (2.5s duration)
                        SetClip("bunnyKick"); clipClock = 0; PreloadCurrentClipFrames();
                        delayedYarnKicks.Clear();
                        double durB = Clips.All["bunnyKick"].Duration;
                        double[] peaks = { 0.25, 0.35, 0.45, 0.55 };
                        double[] strs = { 0.9, 1.05, 1.2, 1.4 };
                        for (int pi = 0; pi < peaks.Length; pi++)
                            delayedYarnKicks.Add(new PendingYarnKick(peaks[pi] * durB / speedTrick - 0.05, strs[pi]));
                        nextYarnSwat = (durB / speedTrick) + 0.5;
                        ShowBubble("抱住球兔兔蹬！", 1.8);
                        dbgSwatCount++;
                    }
                    else
                    {
                        double r2 = (rPick - pPounce - pBunny) / Math.Max(0.01, 1.0 - pPounce - pBunny);
                        if (r2 < 0.80)
                        {
                            string pk = (pawAltToggle % 2 == 0) ? "pawLeft" : "pawRight";
                            if (r2 < 0.18) pk = "pawBoth";
                            pawAltToggle++;
                            curClip = pk; clipClock = 0; PreloadCurrentClipFrames();
                            yarnKickPending = true; yarnKickTimer = 0; yarnKickStr = (pk == "pawBoth" ? 1.4 : 1.05);
                            dbgSwatCount++;
                        }
                        else if (r2 < 0.90)
                        {
                            nextYarnSwat = 1.5 + rng.NextDouble() * 1.0;
                            SetClip("meow"); clipClock = 0; PreloadCurrentClipFrames();
                        }
                        else
                        {
                            SetClip("stretch"); clipClock = 0; PreloadCurrentClipFrames();
                        }
                    }
                }
            }
        }
        else if (moveDemoClock > 0 && !dragging)
        {
            idleClock = 0; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (speed > runTriggerSpeed * s) { if (curClip != "run") { SetClip("run"); PreloadCurrentClipFrames(); } }
            else if (speed > 35 * s || distCursor > 34 * s) { if (curClip != "walk") { SetClip("walk"); PreloadCurrentClipFrames(); } }
            else if (curClip != "idle" && !IsPaw(curClip)) { SetClip("idle"); PreloadCurrentClipFrames(); }
        }
        else if (!dragging && headHoverActive)
        {
            idleClock += dt; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if ((curClip == "walk" || curClip == "run") && !leftDown) { SetClip("idle"); PreloadCurrentClipFrames(); }
        }
        else if (stayPutActive)
        {
            idleClock += dt;
            walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (curClip != "sit" && !IsPaw(curClip) && curClip != "meow" && !ActionFx.IsNewTrick(curClip)) { SetClip("sit"); clipClock = 0; }
        }
        else if (!dragging && bioHoldInPlace)
        {
            idleClock = 0; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (curClip != "eat" && bioMealPlayTimer > 0.6)
            { SetClip("eat"); clipClock = 0; PreloadCurrentClipFrames(); }
        }
        else if (!dragging && bioEffectiveSleep)
        {
            idleClock = 0; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (curClip != "sleep" && curClip != "lieDown" && curClip != "wake")
            { SetClip("lieDown"); clipClock = 0; PreloadCurrentClipFrames(); }
            else if (curClip == "lieDown" && clipClock > 2.2)
            { SetClip("sleep"); clipClock = 0; PreloadCurrentClipFrames(); }
        }
        else if (!dragging && curClip == "loaf")
        {
            idleClock = 0; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            bool wantStopLoaf = leftDown || awayMode || clipClock >= 30.0;
            if (!wantStopLoaf && loafMinHoldTimer <= 0 && (trueMouseDist > 115 * s || smMouseSpeed > 320 * s)) wantStopLoaf = true;
            if (wantStopLoaf)
            {
                loafCooldown = 18.0; mouseStillSec = 0; loafMinHoldTimer = 0;
                SetClip(trueMouseDist > 32 * s ? "walk" : "sit"); idleClock = 0; PreloadCurrentClipFrames();
            }
        }
        else if (!dragging)
        {
            idleClock += dt;
            // Hysteresis timers prevent walk/idle/run chattering on tiny mouse twitches
            bool wantWalk = distCursor > (awayMode ? 26 * s : 30 * s);
            bool stopWalk = distCursor < (awayMode ? 20 * s : 23 * s) && speed < 80 * s;
            walkStartTimer = wantWalk ? walkStartTimer + dt : 0;
            walkOffTimer = stopWalk ? walkOffTimer + dt : 0;
            runHoldTimer = (speed > runTriggerSpeed * s && !awayMode) ? runHoldTimer + dt : 0;

            if (resumeHoldClock > 0)
            {
                // let the recall meow finish cleanly before resuming walk/run transitions
            }
            else if (curClip == "run")
            {
                if (speed < 400 * s || awayMode || leapSlowWalkTimer > 0) SetClip("walk");
            }
            else if (curClip == "walk")
            {
                if (runHoldTimer > 0.14 && leapSlowWalkTimer <= 0) { SetClip("run"); idleClock = 0; }
                else if (walkOffTimer > 0.14) { SetClip("idle"); idleClock = 0; walkOffTimer = 0; }
            }
            else
            {
                if (walkStartTimer > 0.10 && !IsPaw(curClip) && !ActionFx.IsNewTrick(curClip) && curClip != "lieDown" && curClip != "wake")
                {
                    SetClip("walk"); idleClock = Math.Min(idleClock, 0.5); walkOffTimer = 0;
                    PreloadCurrentClipFrames();
                }
            }

            if (awayMode)
            {
                if (!IsPaw(curClip) && (curClip == "run" || curClip == "loading")) SetClip("walk");
                if ((curClip == "idle" || curClip == "walk") && walkOffTimer > 0.1 && curClip == "walk")
                {
                    SetClip("idle"); idleClock = 0; walkOffTimer = 0;
                }
                if (curClip == "idle" && idleClock > 4.0) { SetClip("sit"); idleClock = 0; }
                awayPlayTimer += dt;
                if (awayPlayTimer > 5.0 && (curClip == "idle" || curClip == "sit"))
                {
                    awayPlayTimer = 0;
                    int pick = (int)(nowMs / 517) % 6;
                    string play = pick == 0 ? "meow" : (pick == 1 ? "stretch" : (pick == 2 ? "pawLeft" : (pick == 3 ? "pawRight" : (pick == 4 ? "tailWag" : "roll"))));
                    curClip = play; clipClock = 0; idleClock = 0;
                    PreloadCurrentClipFrames();
                }
            }
            else
            {
                if (leapSlowWalkTimer > 0 && trueMouseDist < 42 * s) leapSlowWalkTimer = 0;
                if (trickLoafEnabled && loafCooldown <= 0 && curClip == "sit" && mouseStillSec >= loafStillSec && resumeHoldClock <= 0 && !leftDown && leapSlowWalkTimer <= 0)
                {
                    loafMinHoldTimer = 4.0; mouseStillSec = 0;
                    SetClip("loaf"); clipClock = 0; idleClock = 0;
                    PreloadCurrentClipFrames();
                    ShowBubble("揣手手，变成小面包~", 2.2);
                }
                if (curClip == "sit" || curClip == "sleep")
                {
                    if (distCursor > 36 * s || smMouseSpeed > 220 * s) { SetClip("walk"); idleClock = 0; PreloadCurrentClipFrames(); }
                }
                if (curClip == "idle" && idleClock > idleToSitSec) { SetClip("sit"); idleClock = 0; }
                else if (curClip == "sit" && idleClock > sitToLieSec) { SetClip("lieDown"); clipClock = 0; idleClock = 0; }
                else if (curClip == "sleep" && smMouseSpeed > 260 * s) { SetClip("wake"); idleClock = 0; }
                randomClock += dt;
                if (randomTrickEnabled && randomClock > randomTrickSec && (curClip == "idle" || curClip == "sit"))
                {
                    randomClock = 0;
                    List<string> pool = BuildRandomTrickPool();
                    if (pool.Count > 0)
                    {
                        string pickT = pool[rng.Next(pool.Count)];
                        curClip = pickT; clipClock = 0; idleClock = 0;
                        resumeHoldClock = TrickHoldSeconds(pickT) + 0.1;
                        PreloadCurrentClipFrames();
                        if (pickT == "roll") ShowBubble("在地上打个滚~", 1.8);
                        else if (pickT == "bellyRub") ShowBubble("摸摸小肚肚~", 2.0);
                        else if (pickT == "tailWag") ShowBubble("尾巴摇摇~", 1.6);
                        else if (pickT == "eat") ShowBubble("开饭啦，咔哧咔哧", 2.0);
                        else if (pickT == "scratchFront" || pickT == "scratchBack") ShowBubble("挠挠头，有点痒~", 2.0);
                        else if (pickT == "pounce") ShowBubble("扭屁股——扑！", 2.0);
                        else if (pickT == "faceWash") ShowBubble("舔爪爪洗脸脸~", 2.0);
                        else if (pickT == "bunnyKick") ShowBubble("兔兔蹬！嘿咻", 2.0);
                        else if (pickT == "spinFall") ShowBubble("转晕啦……咕噜噜", 2.2);
                        else if (pickT == "purr360") ShowBubble("开心到转圈圈~", 2.0);
                        else if (pickT == "yawnStretch") ShowBubble("喵呜——好困伸懒腰", 2.0);
                    }
                }
            }
        }

        if (yarnMode && yarnBallHeld)
        {
            // Lost-release guard (button physically released without hook up reaching us)
            if (!testHoldYarnButton && !swallowedLeftHeld && (nowSecAbs - yarnHoldStartSec) > 0.12)
            {
                if (yarnDragMoved && !pendingExitYarn) ApplyYarnReleaseFlick();
                yarnBallHeld = false;
            }
            else
            {
                double ddx = mp.X - yarnDragStartX, ddy = mp.Y - yarnDragStartY;
                if (ddx * ddx + ddy * ddy > 49.0)
                {
                    if (!yarnDragMoved)
                    {
                        yarnDragMoved = true;
                        yarnDemoAutoExit = false; yarnDemoClock = 0;
                        // Align ball offset with grab point so there is no jump on start of drag
                        yarnDragSmoothX = yarnHomeX; yarnDragSmoothY = yarnHomeY;
                    }
                }
                if (yarnDragMoved)
                {
                    double txY = mp.X - yarnGrabOffX, tyY = mp.Y - yarnGrabOffY;
                    double prevHX = yarnHomeX, prevHY = yarnHomeY;
                    double smA = 1.0 - Math.Exp(-dt / 0.035);
                    yarnHomeX += (txY - yarnHomeX) * smA;
                    yarnHomeY += (tyY - yarnHomeY) * smA;
                    yarnDragVelX = (yarnHomeX - prevHX) / Math.Max(0.004, dt);
                    yarnDragVelY = (yarnHomeY - prevHY) / Math.Max(0.004, dt);
                    // Ball stays tight at yarnHome while dragged
                    ballOffX *= Math.Max(0.0, 1.0 - dt * 10.0);
                    ballOffY *= Math.Max(0.0, 1.0 - dt * 10.0);
                    ballH = Math.Max(0, ballH * Math.Max(0.0, 1.0 - dt * 8.0));
                    double bdxB = YarnBallScreenX() - (posX - Math.Sin(heading) * 42 * s);
                    double bdyB = YarnBallScreenY() - (posY + (86 - Math.Cos(heading) * 26) * s);
                    double ballFromPaws = Math.Sqrt(bdxB * bdxB + bdyB * bdyB);
                    double ballDragSpd = Math.Sqrt(yarnDragVelX * yarnDragVelX + yarnDragVelY * yarnDragVelY);
                    double catSpdNow = Math.Sqrt(velX * velX + velY * velY);
                    if (ballFromPaws > 85 * s || ballDragSpd > 120 * s)
                    {
                        // Ball moving or carried away: chase immediately (never glide in sit/stretch toward a moving ball)
                        yarnSettled = false; yarnEnterTimer = 0;
                        RecomputeYarnTargetFromHome(true);
                    }
                    else
                    {
                        RecomputeYarnTargetFromHome(false);
                        if (catSpdNow < 28 * s && ballFromPaws < 68 * s) yarnSettled = true;
                    }
                    if (yarnSettled && ballFromPaws < 110 * s && !IsPaw(curClip) && curClip != "pounce" && curClip != "stretch" && curClip != "meow")
                    {
                        yarnPlayTimer += dt;
                        if (yarnPlayTimer >= 0.52 * yarnTempoScale)
                        {
                            yarnPlayTimer = 0;
                            int pk = rng.Next(0, 4);
                            string yc = pk == 0 ? "stretch" : (pk == 1 ? "pawLeft" : (pk == 2 ? "pawRight" : "pounce"));
                            RestartClipWithSound(yc);
                            FireYarnKickImpulse(0.8);
                        }
                    }
                }
            }
        }
        if (prevYarnBallHeld && !yarnBallHeld && yarnMode && yarnDragMoved)
        {
            ApplyYarnReleaseFlick();
        }
        prevYarnBallHeld = yarnBallHeld;

        if (yarnMode) UpdateYarn(dt);

        // Original Shake gently / Shake hard sampling & detection (CSS-pixel scaled for multi-DPI)
        if (!origAutoTestIsolate && (trigGentleShake || trigHardShake) && catVisible && !dragging && !yarnMode && !portalFx.Active)
        {
            double cssS = Math.Max(1.0, dpiScale);
            RecordShakeSample(mp.X / cssS, mp.Y / cssS, nowSecAbs);
        }

        double catGroundX = posX - Math.Sin(heading) * (42 * s);
        double catGroundY = posY + (86 - Math.Cos(heading) * 26) * s;
        lastCatGroundX = catGroundX; lastCatGroundY = catGroundY;
        int winX = (int)Math.Round(catGroundX - AnchorX * s);
        int winY = (int)Math.Round(catGroundY - AnchorY * s);
        if (dragging)
        {
            Rectangle vb = SystemInformation.VirtualScreen;
            int minX = vb.Left - (int)(30 * s), maxX = vb.Right - (int)(270 * s);
            int minY = vb.Top - (int)(20 * s), maxY = vb.Bottom - (int)(200 * s);
            if (winX < minX) winX = minX; if (winX > maxX) winX = maxX;
            if (winY < minY) winY = minY; if (winY > maxY) winY = maxY;
        }
        lastRenderWinX = winX; lastRenderWinY = winY;
        SyncYarnOverlay();
        Native.POINT mpHoverNow = GetEffectiveCursorPos();
        headHoverActive = ComputeHeadHover(mpHoverNow.X, mpHoverNow.Y);
        mpLastX = mp.X; mpLastY = mp.Y;
        UpdateCursorHint(mp.X, mp.Y);

        if (catVisible)
        {
            ClipDef cur = Clips.All[curClip];
            int ndir = ResolveDir8(curClip, heading);
            Bitmap[] frames = GetClipFrames(curClip, ndir);
            double localT = clipClock * cur.Speed;
            double phase;
            if (cur.Loop) phase = (localT % cur.Duration) / cur.Duration;
            else phase = Math.Min(0.9999, localT / cur.Duration);
            int idx = (int)(phase * cur.Count);
            if (idx < 0) idx = 0;
            if (idx >= cur.Count) idx = cur.Count - 1;

            bool proc = AssetResolver.IsProceduralActive(curClip, framesDir, coat);
            int drawIdx = idx; if (frames != null && frames.Length > 0 && drawIdx >= frames.Length) drawIdx = frames.Length - 1;
            if (drawIdx < 0) drawIdx = 0;
            RenderFrame(frames != null && drawIdx < frames.Length ? frames[drawIdx] : null, winX, winY, yarnMode, proc ? curClip : null, proc ? (localT / cur.Duration) : 0, ndir);
            lastIdx = idx;
            if (debugLog)
            {
                dbgClock += dt;
                if (dbgClock >= 0.25)
                {
                    dbgClock = 0;
                    Log(string.Format("tick clip={0} away={1} dir={2} idx={3} opaquePx={4} ulwOk={5} pos=({6:F0},{7:F0}) target=({8:F0},{9:F0}) mp=({10},{11}) kbHook={12} yarn={13} yset={14} catG=({15:F0},{16:F0}) bOff=({17:F0},{18:F0}) ldn={19}",
                        curClip, awayMode, ndir, idx, lastOpaquePixels, lastUlwOk, posX, posY, targetX, targetY, mp.X, mp.Y, kbHookHandle != IntPtr.Zero, yarnMode, yarnSettled, catGroundX, catGroundY, ballOffX, ballOffY, dbgLDowns));
                    if (yarnMode && yarnSettled && !dbgYarnSaved)
                    {
                        dbgYarnSaved = true;
                        try { canvas.Save(Path.Combine(baseDir, "yarn_debug_canvas.png"), ImageFormat.Png); } catch { }
                    }
                    if (lastOpaquePixels < 1000)
                    {
                        try { canvas.Save(Path.Combine(baseDir, "debug_canvas.png")); } catch (Exception ex) { Log("save err " + ex.Message); }
                    }
                }
            }
        }
    }



    private bool ComputeHeadHover(double mx, double my)
    {
        if (!catVisible || !yarnMode || !dragEnabled || dragging || dragPending || yarnBallHeld || moveDemoClock > 0 || (portalFx != null && portalFx.Active)) return false;
        return HitCatHead(mx, my);
    }

    private void ApplyYarnReleaseFlick()
    {
        double vx = Clamp(yarnDragVelX * 0.32, -520 * s, 520 * s);
        double vy = Clamp(yarnDragVelY * 0.32, -420 * s, 420 * s);
        ballVx += vx; ballVy += vy;
        double hop = Clamp(Math.Abs(yarnDragVelX) * 0.12 + 110, 90, 240) * s;
        if (hop > ballVz) ballVz = hop;
        // Cat walks/runs over to wherever the yarn ball was dropped, then settles and plays with it
        yarnEnterTimer = 0;
        RecomputeYarnTargetFromHome(true);
        double rtdx = yarnTargetX - posX, rtdy = yarnTargetY - posY;
        yarnSettled = (rtdx * rtdx + rtdy * rtdy) < (22 * s) * (22 * s);
    }

    internal void TriggerScrollRoll()
    {
        if (!catVisible || yarnMode || dragging || (portalFx != null && portalFx.Active)) return;
        if (bioEffectiveSleep || curClip == "sleep" || curClip == "lieDown")
        {
            if (bioEffectiveSleep) { bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 6.0); bioForceSleepTimer = 0; bioEffectiveSleep = false; }
            origRestClock = 0; loadHoldClock = 0;
            SetClip("wake"); clipClock = 0; PreloadCurrentClipFrames();
            resumeHoldClock = Math.Max(TrickHoldSeconds("wake"), 0.55);
            return;
        }
        if (curClip == "roll" && scrollCooldownClock <= 0)
        {
            // Continue rolling smoothly while wheel keeps turning
            resumeHoldClock = 0.70;
            scrollCooldownClock = 0.30;
            return;
        }
        if (scrollCooldownClock > 0) return;
        scrollCooldownClock = 0.28;
        awayMode = false; origRestClock = 0;
        bioHoldInPlace = false; bioMealPlayTimer = 0; bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 5.0);
        RestartClipWithSound("roll");
        resumeHoldClock = 0.70;
    }

    internal void TriggerVolumeAction(bool fromChipStep, double explicitLv, bool explicitMute)
    {
        if (!catVisible || (portalFx != null && portalFx.Active)) return;
        float lv; bool mt;
        if (SystemVolume.TryGet(out lv, out mt))
        {
            volLevel01 = explicitLv >= 0 ? explicitLv : lv;
            volMutedNow = explicitLv >= 0 ? explicitMute : mt;
            lastSysVolSeen = lv; lastSysMuteSeen = mt;
        }
        else
        {
            volLevel01 = explicitLv >= 0 ? explicitLv : 0.75;
            volMutedNow = explicitMute;
        }
        volHudClock = 1.5;
        if (!yarnMode && !dragging && loadHoldClock <= 0)
        {
            awayMode = false; origRestClock = 0;
            bioHoldInPlace = false; bioMealPlayTimer = 0;
            bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 5.0); bioForceSleepTimer = 0; bioEffectiveSleep = false;
            RestartClipWithSound("meow");
            resumeHoldClock = 1.15;
        }
        else if (audio != null && soundEnabled)
        {
            double loud = volMutedNow ? 0.25 : Clamp(volLevel01, 0.3, 1.0);
            audio.PlaySlot("meow", loud, 200);
        }
    }

    internal void StepVolumeChip()
    {
        float curLv; bool curMt;
        double baseLv = 0.75;
        if (SystemVolume.TryGet(out curLv, out curMt) && !curMt) baseLv = curLv;
        else if (!curMt) baseLv = volLevel01;
        int pct = (int)Math.Round(baseLv * 100.0);
        // Original volumeStep(1): 25 -> 50 -> 75 -> 100 -> 25
        int nextPct = (pct <= 25) ? 50 : (pct <= 50 ? 75 : (pct <= 75 ? 100 : 25));
        double nextLv = nextPct / 100.0;
        volSetSuppressClock = 0.85;
        SystemVolume.TrySetLevel((float)nextLv);
        TriggerVolumeAction(true, nextLv, false);
    }

    private void RecordShakeSample(double x, double y, double nowSec)
    {
        shakePts.Add(new ShakePt(x, y, nowSec));
        while (shakePts.Count > 0 && nowSec - shakePts[0].T > 0.95) shakePts.RemoveAt(0);
        if (nowSec - lastShakeAtSec < 1.70 || shakePts.Count < 4) return;

        double path = 0, maxV = 0;
        double dirX = 0, dirY = 0;
        bool dirInit = false;
        int revs = 0;
        for (int i = 1; i < shakePts.Count; i++)
        {
            double dx = shakePts[i].X - shakePts[i - 1].X, dy = shakePts[i].Y - shakePts[i - 1].Y;
            double l = Math.Sqrt(dx * dx + dy * dy);
            if (l < 3.5) continue;
            path += l;
            double dtm = Math.Max(0.004, shakePts[i].T - shakePts[i - 1].T);
            double v = l / dtm;
            if (v > maxV) maxV = v;
            double nx = dx / l, ny = dy / l;
            if (!dirInit) { dirX = nx; dirY = ny; dirInit = true; }
            else
            {
                double dot = nx * dirX + ny * dirY;
                if (dot < 0.12) revs++;
                dirX = dirX * 0.45 + nx * 0.55;
                dirY = dirY * 0.45 + ny * 0.55;
                double dl = Math.Sqrt(dirX * dirX + dirY * dirY);
                if (dl > 1e-6) { dirX /= dl; dirY /= dl; }
            }
        }
        if (path < 190) return;

        bool hardOk = (revs >= 4 && maxV > 950 && trigHardShake);
        bool gentleOk = (revs >= 3 && maxV > 320 && maxV <= 980 && !hardOk && trigGentleShake);
        if (!hardOk && !gentleOk) return;
        if (dragging || yarnMode || loadHoldClock > 0) return;

        lastShakeAtSec = nowSec;
        shakePts.Clear();
        awayMode = false; origRestClock = 0;
        bioHoldInPlace = false; bioMealPlayTimer = 0;
        bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 8.0); bioForceSleepTimer = 0; bioEffectiveSleep = false;
        if (hardOk)
        {
            RestartClipWithSound("spinFall");
            resumeHoldClock = TrickHoldSeconds("spinFall") + 0.05;
            ShowBubble("转晕啦……咕噜噜", 2.0);
        }
        else
        {
            RestartClipWithSound("purr360");
            resumeHoldClock = TrickHoldSeconds("purr360") + 0.05;
            ShowBubble("咕噜咕噜~ 开心转圈圈", 2.0);
        }
    }

    internal bool ExecuteOrigMoveDesktop(string id)
    {
        bubbleClock = 0; volHudClock = 0; loadHoldClock = 0; origRestClock = 0; moveDemoClock = 0;
        if (string.IsNullOrEmpty(id) || !catVisible || (portalFx != null && portalFx.Active) || dragging) return false;
        Native.POINT mp0; Native.GetCursorPos(out mp0);
        if (id != "yarn" && yarnMode) ExitYarnMode(false);
        if (id != "rest") { origRestClock = 0; }
        if (id != "load" && loadHoldClock > 0) loadHoldClock = 0;

        switch (id)
        {
            case "move":
                awayMode = false; stayPutActive = false; resumeHoldClock = 0;
                bioHoldInPlace = false; bioMealPlayTimer = 0; bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 6); bioForceSleepTimer = 0; bioEffectiveSleep = false;
                Rectangle waM = Screen.FromPoint(new Point(mp0.X, mp0.Y)).WorkingArea;
                moveDemoOriginX = Clamp(mp0.X, waM.Left + 200 * s, waM.Right - 200 * s);
                moveDemoOriginY = Clamp(mp0.Y, waM.Top + 160 * s, waM.Bottom - 160 * s);
                moveDemoClock = 4.2;
                SetClip("walk"); clipClock = 0; PreloadCurrentClipFrames();
                return true;

            case "left":
            case "right":
            case "middle":
                awayMode = false; stayPutActive = false; resumeHoldClock = 0;
                bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 4);
                RestartClipWithSound(id == "left" ? "pawLeft" : (id == "right" ? "pawRight" : "pawBoth"));
                return true;

            case "yarn":
                if (!yarnMode)
                {
                    double dirY = (mp0.X >= posX) ? 1.0 : -1.0;
                    double gx = posX - Math.Sin(heading) * 42 * s, gy = posY + (86 - Math.Cos(heading) * 26) * s;
                    EnterYarnMode(gx + dirY * 66 * s, gy + 26 * s);
                    // Original startYarnDemo initial toss: vx = dir * rand(470,600), hop upward
                    ballVx = dirY * (470 + rng.NextDouble() * 130) * s * 0.55;
                    ballVz = (130 + rng.NextDouble() * 60) * s;
                    yarnSettled = true; yarnEnterTimer = 5.0; yarnTargetX = posX; yarnTargetY = posY;
                    SetClip("stretch"); clipClock = 0; PreloadCurrentClipFrames();
                }
                yarnDemoClock = 4.8; yarnDemoAutoExit = true;
                return true;

            case "load":
                awayMode = false; stayPutActive = false; resumeHoldClock = 0;
                bioHoldInPlace = false; bioMealPlayTimer = 0;
                bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 8); bioForceSleepTimer = 0; bioEffectiveSleep = false;
                loadHoldClock = 4.2;
                RestartClipWithSound("loading");
                return true;

            case "scroll":
                scrollCooldownClock = 0;
                TriggerScrollRoll();
                return true;

            case "volume":
                StepVolumeChip();
                return true;

            case "gentle":
                awayMode = false; origRestClock = 0; loadHoldClock = 0;
                bioHoldInPlace = false; bioMealPlayTimer = 0;
                bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 8); bioForceSleepTimer = 0; bioEffectiveSleep = false;
                RestartClipWithSound("purr360");
                resumeHoldClock = TrickHoldSeconds("purr360") + 0.05;
                ShowBubble("咕噜咕噜~ 开心转圈圈", 2.0);
                return true;

            case "hard":
                awayMode = false; origRestClock = 0; loadHoldClock = 0;
                bioHoldInPlace = false; bioMealPlayTimer = 0;
                bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 8); bioForceSleepTimer = 0; bioEffectiveSleep = false;
                RestartClipWithSound("spinFall");
                resumeHoldClock = TrickHoldSeconds("spinFall") + 0.05;
                ShowBubble("转晕啦……咕噜噜", 2.0);
                return true;

            case "rest":
                awayMode = false; stayPutActive = false; resumeHoldClock = 0; loadHoldClock = 0;
                bioHoldInPlace = false; bioMealPlayTimer = 0;
                // Prevent bio auto-activity from interrupting the manual rest demo
                bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 14.0);
                origRestClock = 7.0;
                RestartClipWithSound("lieDown");
                return true;
        }
        return false;
    }

    internal void StartOrigTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunOrigAutoTest(dir); }); }

    private long CallFakeWheel(int delta)
    {
        IntPtr buf = Marshal.AllocHGlobal(24);
        try
        {
            Marshal.WriteInt32(buf, 0, 0); Marshal.WriteInt32(buf, 4, 0);
            Marshal.WriteInt32(buf, 8, (delta & 0xFFFF) << 16);
            Marshal.WriteInt32(buf, 12, 0); Marshal.WriteInt32(buf, 16, 0); Marshal.WriteInt32(buf, 20, 0);
            inSyntheticHookCall = true;
            try { return LowLevelMouseCallback(0, (IntPtr)WM_MOUSEWHEEL_MSG, buf).ToInt64(); }
            finally { inSyntheticHookCall = false; }
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    private void RunOrigAutoTest(string dir)
    {
        bool allOk = false;
        try
        {
            Directory.CreateDirectory(dir);
            Thread.Sleep(1400);
            bool audioFilesOk = false, wheelRollOk = false, wheelPassThrough = false, wheelWakeOk = false;
            bool gentleShakeOk = false, hardShakeOk = false, loadFrontOk = false, loadExitOk = false, restSleepOk = false;
            bool volumeHudOk = false, volStepOk = false, dragYarnOk = false, yarnDragStays = false, yarnClickRecallOk = false, moveDemoOk = false, yarnScreenVisOk = false;
            bool leftToggleOk = false, rightMiddleOk = false, leftExactOk = false, rightExactOk = false, midExactOk = false;

            win.Invoke(new Action(delegate
            {
                audioFilesOk = (audio != null && audio.TestCountLoadedAudio() == 11);
                trigLeftClick = true; trigRightClick = true; trigMiddleClick = true; trigScroll = true; trigVolume = true; trigGentleShake = true; trigHardShake = true;
            }));

            // 1) Left / Right / Middle exact original paw mapping via real hook entry
            win.Invoke(new Action(delegate
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                posX = wa.Left + 260; posY = wa.Top + 240; velX = 0; velY = 0;
                SetClip("idle"); clipClock = 0; lastSwatClock = -10;
            }));
            Thread.Sleep(250);
            CallFakeMouse(Native.WM_LBUTTONDOWN, 100, 100); CallFakeMouse(Native.WM_LBUTTONUP, 100, 100);
            Thread.Sleep(90);
            win.Invoke(new Action(delegate { leftExactOk = (curClip == "pawLeft"); }));
            Thread.Sleep(500);
            win.Invoke(new Action(delegate { CallFakeMouse(Native.WM_RBUTTONDOWN, 120, 120); }));
            Thread.Sleep(80);
            win.Invoke(new Action(delegate { rightExactOk = (curClip == "pawRight"); }));
            Thread.Sleep(500);
            win.Invoke(new Action(delegate { CallFakeMouse(Native.WM_MBUTTONDOWN, 130, 130); }));
            Thread.Sleep(80);
            win.Invoke(new Action(delegate { midExactOk = (curClip == "pawBoth"); }));

            win.Invoke(new Action(delegate { trigLeftClick = false; SetClip("idle"); clipClock = 0; lastSwatClock = -10; }));
            Thread.Sleep(180);
            CallFakeMouse(Native.WM_LBUTTONDOWN, 140, 140); CallFakeMouse(Native.WM_LBUTTONUP, 140, 140);
            Thread.Sleep(90);
            win.Invoke(new Action(delegate { leftToggleOk = (curClip != "pawLeft" && curClip != "pawRight" && curClip != "pawBoth"); trigLeftClick = true; }));

            win.Invoke(new Action(delegate { trigRightClick = false; trigMiddleClick = false; SetClip("idle"); clipClock = 0; }));
            Thread.Sleep(120);
            win.Invoke(new Action(delegate { CallFakeMouse(Native.WM_RBUTTONDOWN, 150, 150); CallFakeMouse(Native.WM_MBUTTONDOWN, 150, 150); }));
            Thread.Sleep(100);
            win.Invoke(new Action(delegate { rightMiddleOk = (!IsPaw(curClip)); trigRightClick = true; trigMiddleClick = true; }));

            // 2) Wheel roll (not swallowed -> return != 1) & wake from sleep
            win.Invoke(new Action(delegate { scrollCooldownClock = 0; bioEffectiveSleep = false; bioSleepWakeGrace = 10; SetClip("sit"); resumeHoldClock = 0; }));
            Thread.Sleep(120);
            long wRet = CallFakeWheel(120);
            wheelPassThrough = (wRet != 1);
            Thread.Sleep(110);
            win.Invoke(new Action(delegate { wheelRollOk = (curClip == "roll"); }));
            Thread.Sleep(650);

            win.Invoke(new Action(delegate { scrollCooldownClock = 0; SetClip("sleep"); clipClock = 0; resumeHoldClock = 0; bioSleepWakeGrace = 0; }));
            Thread.Sleep(120);
            CallFakeWheel(-120);
            Thread.Sleep(140);
            win.Invoke(new Action(delegate { wheelWakeOk = (curClip == "wake" || curClip == "roll"); }));
            Thread.Sleep(700);

            // 3) Shake gently (purr360) and Shake hard (spinFall) with exact checkShake thresholds
            win.Invoke(new Action(delegate
            {
                lastShakeAtSec = -100; shakePts.Clear(); shakeDirX = 1; shakeDirY = 0;
                double t0 = DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;
                // Gentle: 4 reversals, path >= 190, maxV in (320, 950]
                double[] dts = { 0, 0.14, 0.28, 0.42, 0.56, 0.70 };
                double[] gx = { 0, 36, -36, 38, -36, 38 };
                for (int i = 0; i < gx.Length; i++) RecordShakeSample(500 + gx[i], 400, t0 + dts[i]);
                gentleShakeOk = (curClip == "purr360");
            }));
            Thread.Sleep(500);
            win.Invoke(new Action(delegate
            {
                lastShakeAtSec = -100; shakePts.Clear(); shakeDirX = 1; shakeDirY = 0;
                double t0 = DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond + 5.0;
                double[] hx = { 0, 95, -95, 100, -100, 105, -105 };
                double[] dts = { 0, 0.14, 0.28, 0.42, 0.56, 0.70, 0.84 };
                for (int i = 0; i < hx.Length; i++) RecordShakeSample(600 + hx[i], 400, t0 + dts[i]);
                hardShakeOk = (curClip == "spinFall");
            }));
            Thread.Sleep(400);

            // Isolate live hardware mouse input during manual demo assertions (real mouse still passes through to apps)
            win.Invoke(new Action(delegate { pendingWheelDelta = 0; shakePts.Clear(); origAutoTestIsolate = true; }));

            // 4) Load chip -> front-facing loading with forehead spinner, then clean exit after 4.2s
            win.Invoke(new Action(delegate
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                posX = wa.Left + wa.Width * 0.5; posY = wa.Top + wa.Height * 0.55; velX = 0; velY = 0;
                heading = 1.4; resumeHoldClock = 0; ExecuteOrigMoveDesktop("load");
            }));
            Thread.Sleep(1300);
            win.Invoke(new Action(delegate
            {
                ClipDef d = Clips.All[curClip];
                int d8now = ((int)Math.Round(heading / (Math.PI / 4.0)) % 8 + 8) % 8;
                int nd = d.NDirs == 4 ? (d8now & ~1) : d8now;
                loadFrontOk = (curClip == "loading" && nd == 0 && loadHoldClock > 2.0);
                try { canvas.Save(Path.Combine(dir, "orig_load_front.png"), ImageFormat.Png); } catch { }
            }));
            Thread.Sleep(3200);
            win.Invoke(new Action(delegate { loadExitOk = (loadHoldClock <= 0.001 && curClip != "loading"); }));

            // 5) Rest chip -> sleeps within ~2.5s
            win.Invoke(new Action(delegate { resumeHoldClock = 0; ExecuteOrigMoveDesktop("rest"); }));
            Thread.Sleep(2600);
            win.Invoke(new Action(delegate { restSleepOk = (origRestClock > 0 && curClip == "sleep"); try { canvas.Save(Path.Combine(dir, "orig_rest_sleep.png"), ImageFormat.Png); } catch { } }));
            Thread.Sleep(4600);

            // 6) Volume chip -> meow + HUD pill visible, stepping 25% steps
            double lvBefore = 0;
            win.Invoke(new Action(delegate
            {
                lvBefore = volLevel01;
                resumeHoldClock = 0; ExecuteOrigMoveDesktop("volume");
            }));
            Thread.Sleep(220);
            win.Invoke(new Action(delegate
            {
                volumeHudOk = (volHudClock > 0.8 && curClip == "meow");
                volStepOk = (Math.Abs(volLevel01 - lvBefore) > 0.01 || volLevel01 == 0.25);
                try { canvas.Save(Path.Combine(dir, "orig_volume_hud.png"), ImageFormat.Png); } catch { }
            }));
            Thread.Sleep(1200);

            // 7) Drag yarn ball (hold & move -> ball follows mouse, cat stays in yarn mode) then click ball to recall
            win.Invoke(new Action(delegate
            {
                resumeHoldClock = 0; stayPutActive = false;
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                posX = wa.Left + wa.Width * 0.5 - 60; posY = wa.Top + wa.Height * 0.55; velX = 0; velY = 0;
                EnterYarnMode(posX + 80, posY + 40);
            }));
            Thread.Sleep(1500);
            int bx0 = 0, by0 = 0;
            double homeBeforeX = 0, homeAfterX = 0;
            win.Invoke(new Action(delegate
            {
                bx0 = (int)Math.Round(YarnBallScreenX()); by0 = (int)Math.Round(YarnBallScreenY());
                homeBeforeX = yarnHomeX;
                testHoldYarnButton = true;
                Native.SetCursorPos(bx0, by0);
            }));
            Thread.Sleep(80);
            win.Invoke(new Action(delegate { CallFakeMouse(Native.WM_LBUTTONDOWN, bx0, by0); }));
            for (int k = 1; k <= 10; k++)
            {
                int xx = bx0 + k * 18, yy = by0 + k * 4;
                Native.SetCursorPos(xx, yy);
                Thread.Sleep(35);
            }
            Thread.Sleep(250);
            win.Invoke(new Action(delegate
            {
                homeAfterX = yarnHomeX;
                dragYarnOk = yarnBallHeld && yarnDragMoved;
                try
                {
                    double bxsC = YarnBallScreenX(), bysC = YarnBallScreenY();
                    int wSide = (int)Math.Ceiling(360.0 * s);
                    int wox = (int)Math.Round(bxsC - wSide * 0.5), woy = (int)Math.Round(bysC - wSide * 0.5);
                    int leftC = (int)Math.Floor(Math.Min(posX - 125, bxsC - 85));
                    int topC = (int)Math.Floor(Math.Min(posY - 245, bysC - 105));
                    int oxC = leftC, oyC = topC;
                    int cwComp = Math.Max(420, (int)Math.Ceiling(Math.Max(posX + 125, bxsC + 85) - leftC));
                    int chComp = Math.Max(340, (int)Math.Ceiling(Math.Max(posY + 95, bysC + 65) - topC));
                    using (Bitmap comp = new Bitmap(cwComp, chComp, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics cg = Graphics.FromImage(comp))
                        {
                            cg.Clear(Color.Transparent);
                            cg.SmoothingMode = SmoothingMode.HighQuality;
                            using (Bitmap yimg = YarnBallOverlay.ComposeYarnImage(yarnFrames[curYarnIdx], (PointF[])yarnTail.Clone(), yarnHomeX + ballOffX, yarnHomeY + ballOffY, bxsC, bysC, ballH, 20 * s, s, wox, woy, wSide))
                            {
                                bool yfC = Math.Cos(yarnBallAngle) >= -0.05;
                                if (!yfC) { cg.DrawImage(yimg, wox - oxC, woy - oyC); cg.DrawImage(canvas, lastRenderWinX - oxC, lastRenderWinY - oyC, winPx, winPx); }
                                else { cg.DrawImage(canvas, lastRenderWinX - oxC, lastRenderWinY - oyC, winPx, winPx); cg.DrawImage(yimg, wox - oxC, woy - oyC); }
                            }
                        }
                        comp.Save(Path.Combine(dir, "orig_drag_yarn.png"), ImageFormat.Png);
                    }
                    CaptureScreenCrop((int)Math.Round((posX + bxsC) * 0.5), (int)Math.Round((posY + bysC) * 0.5), 680, 460, Path.Combine(dir, "orig_drag_yarn_screen.png"));
                }
                catch { }
                CallFakeMouse(Native.WM_LBUTTONUP, bx0 + 180, by0 + 40);
                testHoldYarnButton = false;
            }));
            Thread.Sleep(300);
            win.Invoke(new Action(delegate
            {
                yarnDragStays = yarnMode;
                try
                {
                    double bxsV = YarnBallScreenX(), bysV = YarnBallScreenY();
                    using (Bitmap pb = new Bitmap(12, 12))
                    {
                        using (Graphics pg = Graphics.FromImage(pb))
                            pg.CopyFromScreen((int)Math.Round(bxsV) - 6, (int)Math.Round(bysV) - 6, 0, 0, new Size(12, 12));
                        for (int yy = 0; yy < 12 && !yarnScreenVisOk; yy++)
                            for (int xx = 0; xx < 12 && !yarnScreenVisOk; xx++)
                            {
                                Color c = pb.GetPixel(xx, yy);
                                if (c.R > 165 && c.G > 95 && c.R > c.B + 60) yarnScreenVisOk = true;
                            }
                    }
                }
                catch { }
            }));

            // Click ball cleanly -> recall + full meow
            win.Invoke(new Action(delegate
            {
                int bx = (int)Math.Round(YarnBallScreenX()), by = (int)Math.Round(YarnBallScreenY());
                CallFakeMouse(Native.WM_LBUTTONDOWN, bx, by);
                CallFakeMouse(Native.WM_LBUTTONUP, bx, by);
            }));
            Thread.Sleep(280);
            win.Invoke(new Action(delegate { yarnClickRecallOk = (!yarnMode && curClip == "meow" && resumeHoldClock > 0.2); }));
            Thread.Sleep(1200);

            // 8) Move chip -> cat trots figure-8 away from initial origin
            win.Invoke(new Action(delegate
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                posX = wa.Left + wa.Width * 0.5; posY = wa.Top + wa.Height * 0.5; velX = 0; velY = 0;
                resumeHoldClock = 0; Native.SetCursorPos((int)posX + 120, (int)posY - 20);
                ExecuteOrigMoveDesktop("move");
            }));
            double mxStart = 0, myStart = 0;
            win.Invoke(new Action(delegate { mxStart = posX; myStart = posY; }));
            Thread.Sleep(1500);
            win.Invoke(new Action(delegate
            {
                double md = Math.Sqrt(Math.Pow(posX - mxStart, 2) + Math.Pow(posY - myStart, 2));
                moveDemoOk = (moveDemoClock > 0 && md > 30);
            }));

            win.Invoke(new Action(delegate { origAutoTestIsolate = false; pendingWheelDelta = 0; shakePts.Clear(); }));

            allOk = audioFilesOk && leftExactOk && rightExactOk && midExactOk && leftToggleOk && rightMiddleOk
                && wheelRollOk && wheelPassThrough && wheelWakeOk && gentleShakeOk && hardShakeOk
                && loadFrontOk && loadExitOk && restSleepOk && volumeHudOk && volStepOk
                && dragYarnOk && yarnDragStays && yarnClickRecallOk && moveDemoOk && yarnScreenVisOk;

            Log(string.Format("OrigMovesSummary audioFilesOk={0} leftExact={1} rightExact={2} midExact={3} leftToggle={4} rightMidToggle={5} wheelRoll={6} wheelPass={7} wheelWake={8} gentleShake={9} hardShake={10} loadFront={11} loadExit={12} restSleep={13} volHud={14} volStep={15} dragYarn={16} yarnStays={17} yarnRecall={18} moveDemo={19} yarnScreenVis={21} ALL_OK={20}",
                audioFilesOk, leftExactOk, rightExactOk, midExactOk, leftToggleOk, rightMiddleOk, wheelRollOk, wheelPassThrough, wheelWakeOk, gentleShakeOk, hardShakeOk, loadFrontOk, loadExitOk, restSleepOk, volumeHudOk, volStepOk, dragYarnOk, yarnDragStays, yarnClickRecallOk, moveDemoOk, allOk, yarnScreenVisOk));
            try { Cleanup(); } catch { }
            Environment.Exit(allOk ? 0 : 2);
        }
        catch (Exception ex)
        {
            origAutoTestIsolate = false;
            Log("OrigTest err " + ex.ToString());
            try { Cleanup(); } catch { }
            Environment.Exit(3);
        }
    }

    internal void StartBioTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunBioAutoTest(dir); }); }

    internal void StartPortalTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunPortalAutoTest(dir); }); }

    internal void StartPanelTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunPanelAutoTest(dir); }); }

    private struct DwmFrameRect { public int Left; public int Top; public int Right; public int Bottom; }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out DwmFrameRect pvAttribute, int cbAttribute);

    private void CaptureFormToFile(Form f, string path)
    {
        if (f == null || f.IsDisposed) return;
        Rectangle r = new Rectangle(f.Left, f.Top, f.Width, f.Height);
        DwmFrameRect fr;
        if (DwmGetWindowAttribute(f.Handle, 9, out fr, 16) == 0)
        {
            if (fr.Right > fr.Left && fr.Bottom > fr.Top)
                r = new Rectangle(fr.Left, fr.Top, fr.Right - fr.Left, fr.Bottom - fr.Top);
        }
        using (Bitmap bmp = new Bitmap(Math.Max(1, r.Width), Math.Max(1, r.Height)))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(r.Location, Point.Empty, r.Size);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    private void RunPanelAutoTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            string origCoat = coat;
            bool origDot = dotEnabled;
            Thread.Sleep(1200);

            int defOW = 0, defOH = 0, minOW = 0, minOH = 0;
            int sumOverlap = 0, sumTextWide = 0, sumOob = 0;
            bool fitOnScreenDefault = true;
            List<string> auditLogs = new List<string>();

            win.Invoke(new Action(delegate
            {
                OpenSettingsPanel();
                settingsFormRef.TopMost = true;
                Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
                settingsFormRef.Location = new Point(wa.Left, wa.Top);
                defOW = Math.Min(settingsFormRef.Width, wa.Width);
                defOH = Math.Min(settingsFormRef.Height, wa.Height);
                minOW = settingsFormRef.MinimumSize.Width;
                minOH = settingsFormRef.MinimumSize.Height;
                settingsFormRef.TestSetOuterSize(defOW, defOH, false);
                settingsFormRef.Location = new Point(wa.Left, wa.Top);
                fitOnScreenDefault = (settingsFormRef.Bottom <= wa.Bottom && settingsFormRef.Right <= wa.Right);
            }));
            Thread.Sleep(500);

            win.Invoke(new Action(delegate { settingsFormRef.TestSetPurePreview(false); }));
            Thread.Sleep(450);
            CaptureFormToFile(settingsFormRef, Path.Combine(dir, "pure_preview_home.png"));
            win.Invoke(new Action(delegate { settingsFormRef.TestSetPurePreview(true); }));
            Thread.Sleep(450);
            CaptureFormToFile(settingsFormRef, Path.Combine(dir, "pure_preview_rail_open.png"));
            win.Invoke(new Action(delegate { settingsFormRef.TestSetView(0, 0, "walk"); }));
            Thread.Sleep(350);

            string[,] shots = {
                { "0", "0", "walk", "apple_tab1_speed.png", "", "1", "0" },
                { "1", "1", "", "apple_tab2_look.png", "", "1", "0" },
                { "2", "0", "pawLeft", "apple_tab3_actions.png", "", "1", "0" },
                { "3", "0", "bellyRub", "apple_tab4_funactions.png", "", "1", "0" },
                { "3", "2", "", "apple_tab4_yarn.png", "", "1", "0" },
                { "3", "3", "", "apple_tab4b_drag.png", "", "1", "0" },
                { "4", "4", "", "apple_tab5_bio_apple.png", "23.5", "1", "0" },
                { "4", "4", "", "apple_tab5_bio_meal_apple.png", "12.5", "1", "0" },
                { "4", "4", "", "classic_tab5_bio_night.png", "23.5", "0", "0" },
                { "4", "4", "", "classic_tab5_bio_meal.png", "12.5", "0", "0" },
                { "3", "0", "scratchFront", "classic_tab4_funactions.png", "", "0", "0" },
                { "0", "1", "", "apple_preview_follow.png", "", "1", "0" },
                { "0", "3", "", "apple_preview_drag.png", "", "1", "0" },
                { "0", "2", "", "apple_preview_yarn.png", "", "1", "0" },
                { "0", "0", "walk", "minwin_tab1_speed.png", "", "1", "1" },
                { "1", "1", "", "minwin_tab2_look.png", "", "1", "1" },
                { "3", "0", "scratchFront", "minwin_tab4_funactions.png", "", "1", "1" },
                { "4", "4", "", "minwin_tab5_bio.png", "23.5", "1", "1" },
                { "0", "0", "walk", "maxwin_tab1_speed.png", "", "1", "2" },
                { "3", "0", "scratchFront", "maxwin_tab4_funactions.png", "", "1", "2" }
            };

            for (int i = 0; i < shots.GetLength(0); i++)
            {
                int ti = int.Parse(shots[i, 0]), mm = int.Parse(shots[i, 1]), modeSz = int.Parse(shots[i, 6]);
                string clip = shots[i, 2], fn = shots[i, 3], simH = shots[i, 4], uiSt = shots[i, 5];
                int o = 0, tw = 0, ob = 0;
                win.Invoke(new Action(delegate
                {
                    petUiStyle = int.Parse(uiSt);
                    if (simH != "") { bioSimTime = true; bioSimHour = double.Parse(simH, System.Globalization.CultureInfo.InvariantCulture); }
                    else bioSimTime = false;
                    Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
                    settingsFormRef.WindowState = FormWindowState.Normal;
                    settingsFormRef.Location = new Point(wa.Left, wa.Top);
                    if (modeSz == 1) settingsFormRef.TestSetOuterSize(minOW, minOH, false);
                    else if (modeSz == 2) settingsFormRef.TestSetOuterSize(defOW, defOH, true);
                    else settingsFormRef.TestSetOuterSize(defOW, defOH, false);
                    settingsFormRef.Location = new Point(wa.Left, wa.Top);
                    settingsFormRef.TestSetView(ti, mm, clip);
                    if (modeSz != 2 && settingsFormRef.Bottom > wa.Bottom) fitOnScreenDefault = false;
                    int oo, tt, bb;
                    string rep = settingsFormRef.TestAuditLayout(out oo, out tt, out bb);
                    o = oo; tw = tt; ob = bb;
                    if (!string.IsNullOrEmpty(rep)) auditLogs.Add(fn + " => " + rep);
                }));
                sumOverlap += o; sumTextWide += tw; sumOob += ob;
                Thread.Sleep(950);
                win.Invoke(new Action(delegate
                {
                    settingsFormRef.Activate();
                    settingsFormRef.Refresh();
                    Application.DoEvents();
                    CaptureFormToFile(settingsFormRef, Path.Combine(dir, fn));
                }));
            }

            // GuideForm tests across chapters and sizes
            int guideChaptersOk = 0, guideOverlap = 0;
            string[] guideShots = { "guide_ch0_basics.png", "guide_ch1_actions.png", "guide_ch4_portal.png", "guide_ch6_studio.png", "guide_ch7_credit.png" };
            int[] guideSecs = { 0, 1, 4, 6, 7 };
            win.Invoke(new Action(delegate
            {
                GuideForm.ShowGuide(settingsFormRef, 0);
            }));
            for (int gi = 0; gi < guideSecs.Length; gi++)
            {
                int sec = guideSecs[gi];
                win.Invoke(new Action(delegate
                {
                    GuideForm g = GuideForm.CurrentInstance;
                    if (g != null)
                    {
                        if (g.WindowState != FormWindowState.Normal) g.WindowState = FormWindowState.Normal;
                        Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
                        g.Size = new Size(Math.Min(980, wa.Width - 20), Math.Min(650, wa.Height - 20));
                        g.Location = new Point(wa.Left + 10, wa.Top + 10);
                        g.SelectChapter(sec);
                        g.TopMost = true; g.Activate();
                        if (g.TestTopicCardCount() > 0) guideChaptersOk++;
                    }
                }));
                Thread.Sleep(800);
                win.Invoke(new Action(delegate
                {
                    if (GuideForm.CurrentInstance != null) CaptureFormToFile(GuideForm.CurrentInstance, Path.Combine(dir, guideShots[gi]));
                }));
            }
            // Also test guide at minimum size and small-size narrow wrapping
            win.Invoke(new Action(delegate
            {
                GuideForm g = GuideForm.CurrentInstance;
                if (g != null)
                {
                    g.Size = new Size(g.MinimumSize.Width, g.MinimumSize.Height);
                    g.SelectChapter(0);
                }
            }));
            Thread.Sleep(700);
            win.Invoke(new Action(delegate
            {
                if (GuideForm.CurrentInstance != null) CaptureFormToFile(GuideForm.CurrentInstance, Path.Combine(dir, "guide_minsize_ch0.png"));
            }));
            guideOverlap = guideChaptersOk == 0 ? 1 : 0;
            win.Invoke(new Action(delegate
            {
                try { if (GuideForm.CurrentInstance != null) { GuideForm.CurrentInstance.Hide(); GuideForm.CurrentInstance.Close(); } } catch { }
                if (settingsFormRef != null && !settingsFormRef.IsDisposed) { settingsFormRef.TopMost = true; settingsFormRef.Activate(); }
            }));
            Thread.Sleep(250);

            // SyncFromApp & interaction round-trip check
            bool syncOk = false, roundTripOk = false;
            win.Invoke(new Action(delegate
            {
                try
                {
                    settingsFormRef.TestSetView(0, 0, "walk");
                    double orig = maxSpeedBase;
                    maxSpeedBase = 1234; SaveSettings();
                    roundTripOk = File.ReadAllText(settingsFile).Contains("maxSpeed=1234");
                    maxSpeedBase = orig;
                    syncOk = true;
                }
                catch (Exception exSync) { Log("PanelTest sync err " + exSync.Message); syncOk = false; }
            }));

            bool petSysUiOk = false;
            win.Invoke(new Action(delegate
            {
                try
                {
                    bool origPetSys = petSystemEnabled;
                    SetPetSystemEnabled(false);
                    settingsFormRef.TestSetOuterSize(defOW, defOH, false);
                    settingsFormRef.TestSetView(4, 4, "idle");
                    settingsFormRef.TestSetOuterSize(defOW, defOH, false);
                    settingsFormRef.Refresh();
                    petSysUiOk = settingsFormRef.TestPetMasterConsistent();
                    SetPetSystemEnabled(true);
                    settingsFormRef.TestSetView(4, 4, "bellyRub");
                    System.Threading.Thread.Sleep(420);
                    Application.DoEvents();
                    CaptureFormToFile(settingsFormRef, Path.Combine(dir, "apple_tab7_bio_pet_on.png"));
                    SetPetSystemEnabled(false);
                    settingsFormRef.TestSetView(4, 4, "bellyRub");
                    System.Threading.Thread.Sleep(180);
                    Application.DoEvents();
CaptureFormToFile(settingsFormRef, Path.Combine(dir, "apple_tab7_bio_pet_off.png"));
                    SetPetSystemEnabled(origPetSys);
                    settingsFormRef.TestSetView(0, 0, "walk");
                }
                catch (Exception exPs) { Log("PanelTest petSys err " + exPs.Message); petSysUiOk = false; }
            }));
            foreach (string s in auditLogs) Log("PanelAuditDetail " + s);
            win.Invoke(new Action(delegate
            {
                if (GuideForm.CurrentInstance != null && !GuideForm.CurrentInstance.IsDisposed) { GuideForm.CurrentInstance.TopMost = false; GuideForm.CurrentInstance.Close(); }
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
                coat = origCoat;
                SetCoat(origCoat);
                ApplyDotStyleToCursor();
                if (dotEnabled) cursors.ApplyDot();
                else if (cursors.DotApplied) cursors.RestoreOriginal();
                bioSimTime = false;
                if (settingsFormRef != null && !settingsFormRef.IsDisposed) { settingsFormRef.TopMost = false; settingsFormRef.Close(); }
            }));
            bool allOk = (sumOverlap == 0 && sumTextWide == 0 && sumOob == 0 && fitOnScreenDefault && syncOk && roundTripOk && guideChaptersOk == guideSecs.Length && petSysUiOk);
            Log(string.Format("PanelSummary overlaps={0} textWide={1} oob={2} fitOnScreen={3} guideOk={4}/{5} syncOk={6} roundTripOk={7} defaultSize={8}x{9} minSize={10}x{11} shots={12} petSysOk={13} ALL_OK={14}",
                sumOverlap, sumTextWide, sumOob, fitOnScreenDefault, guideChaptersOk, guideSecs.Length, syncOk, roundTripOk, defOW, defOH, minOW, minOH, Directory.GetFiles(dir, "*.png").Length, petSysUiOk, allOk));
            Environment.Exit(allOk ? 0 : 2);
        }
        catch (Exception ex) { Log("PanelTest err " + ex.ToString()); Environment.Exit(4); }
    }

    private Bitmap CloneCanvasComposited(Color bg)
    {
        Bitmap copy = new Bitmap(winPx, winPx, PixelFormat.Format32bppArgb);
        using (Graphics cg = Graphics.FromImage(copy))
        {
            cg.Clear(bg);
            cg.DrawImage(canvas, 0, 0, winPx, winPx);
        }
        return copy;
    }

    private void RunPortalAutoTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            Thread.Sleep(1200);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            string origCoat = coat;
            bool soundsOk = false, wavLoudOk = false;
            List<Bitmap> shots = new List<Bitmap>();
            List<double> shotTimes = new List<double>();

            win.Invoke(new Action(delegate
            {
                portalEnabled = true; portalSoundEnabled = true; portalMuteForTest = true;
                portalFx.PortalEnabled = true; portalFx.PortalSoundEnabled = true; portalFx.MuteSoundsForTest = true;
                Rectangle wa = Screen.FromPoint(new Point((int)posX, (int)posY)).WorkingArea;
                posX = wa.Left + wa.Width * 0.42; posY = wa.Top + wa.Height * 0.56;
                portalFreezeX = posX; portalFreezeY = posY;
                win.SetBounds((int)(posX - winPx * 0.5), (int)(posY - winPx * 0.8), winPx, winPx);
                SetCoat("white");
            }));
            Thread.Sleep(500);

            // 0. Sound assets decode & amplitude check (without playing aloud during automated test)
            int openLen = 0, battleLen = 0;
            soundsOk = portalFx.VerifySoundsLoadable(out openLen, out battleLen);
            try
            {
                byte[] wb = File.ReadAllBytes(Path.Combine(Path.Combine(baseDir, "sounds"), "laowu_battle.wav"));
                int peak = 0;
                for (int i = 44; i + 1 < wb.Length; i += 2)
                {
                    short v = (short)(wb[i] | (wb[i + 1] << 8));
                    int av = Math.Abs((int)v);
                    if (av > peak) peak = av;
                }
                wavLoudOk = peak > 6000; // non-silent real cat barks
                Log("WAV peak amplitude=" + peak);
            }
            catch { }

            // 1. Normal portal swap with timeline storyboard capture
            win.Invoke(new Action(delegate { RequestCoatChangePublic("orange"); }));
            bool started = false, delayedCommitOk = true;
            win.Invoke(new Action(delegate
            {
                started = portalFx.Active;
                if (!portalFx.Active || coat != "white") delayedCommitOk = false;
            }));

            double[] capAt = new double[] { 0.28, 0.98, 1.50, 2.18, 2.46, 2.80, 3.45, 3.68, 4.12 };
            int nextCap = 0;
            int waited = 0;
            while (waited < 8000)
            {
                Thread.Sleep(25); waited += 25;
                double curT = 0; bool act = false;
                win.Invoke(new Action(delegate { curT = portalFx.Time; act = portalFx.Active; }));
                while (nextCap < capAt.Length && curT >= capAt[nextCap] && act)
                {
                    double expectedT = capAt[nextCap];
                    using (ManualResetEventSlim ev = new ManualResetEventSlim(false))
                    {
                        Bitmap[] holder = new Bitmap[1];
                        win.Invoke(new Action(delegate
                        {
                            try { holder[0] = CloneCanvasComposited(Color.FromArgb(243, 244, 248)); } catch { }
                            ev.Set();
                        }));
                        ev.Wait(1000);
                        if (holder[0] != null)
                        {
                            holder[0].Save(Path.Combine(dir, string.Format("portal_t{0:00}.png", nextCap)), ImageFormat.Png);
                            shots.Add(holder[0]);
                            shotTimes.Add(expectedT);
                        }
                    }
                    nextCap++;
                }
                if (!act && waited > 600) break;
            }
            Thread.Sleep(400);
            string coatAfter1 = ""; bool inactiveAfter1 = false, settingsHasCoat = false, renderAfterOk = false;
            win.Invoke(new Action(delegate
            {
                coatAfter1 = coat; inactiveAfter1 = !portalFx.Active;
                renderAfterOk = lastOpaquePixels > 1500 && lastUlwOk == 1;
                SetCoat(coat);
            }));
            Thread.Sleep(250);
            try { settingsHasCoat = File.ReadAllText(settingsFile).Contains("coat=orange"); } catch { }
            for (int rs = 0; rs < 12; rs++)
            {
                win.Invoke(new Action(delegate { if (lastOpaquePixels > 1500 && lastUlwOk == 1) renderAfterOk = true; }));
                Thread.Sleep(50);
            }
            win.Invoke(new Action(delegate { renderAfterOk = renderAfterOk && lastOpaquePixels > 1500 && lastUlwOk == 1; }));

            int savedFrameCount = shots.Count;
            // Build 3x3 storyboard contact sheet from composited captures
            if (shots.Count > 0)
            {
                int cols = 3, rows = (int)Math.Ceiling(shots.Count / 3.0), cell = winPx, pad = 12;
                using (Bitmap sheet = new Bitmap(cols * cell + (cols + 1) * pad, rows * cell + (rows + 1) * pad, PixelFormat.Format32bppArgb))
                using (Graphics sg = Graphics.FromImage(sheet))
                {
                    sg.Clear(Color.FromArgb(232, 235, 243));
                    for (int i = 0; i < shots.Count; i++)
                    {
                        int cx = pad + (i % cols) * (cell + pad), cy = pad + (i / cols) * (cell + pad);
                        sg.DrawImage(shots[i], cx, cy, cell, cell);
                        using (Pen bp = new Pen(Color.FromArgb(215, 220, 232), 1.5f)) sg.DrawRectangle(bp, cx, cy, cell, cell);
                    }
                    sheet.Save(Path.Combine(dir, "portal_storyboard.png"), ImageFormat.Png);
                }
            }
            foreach (Bitmap b in shots) b.Dispose();
            shots.Clear();

            // 2. Queue a second coat while first portal is running -> must play two sequential swaps, never leak textures
            win.Invoke(new Action(delegate { SetCoat("white"); RequestCoatChangePublic("black"); }));
            Thread.Sleep(650);
            bool queuedFlagOk = false;
            win.Invoke(new Action(delegate
            {
                RequestCoatChangePublic("white");
                queuedFlagOk = portalFx.Active && portalFx.QueuedCoat == "white";
            }));
            bool queueDoneOk = false;
            int w2 = 0;
            while (w2 < 14000)
            {
                Thread.Sleep(80); w2 += 80;
                string cNow = ""; bool act = false, hasQ = false;
                win.Invoke(new Action(delegate { cNow = coat; act = portalFx.Active; hasQ = portalFx.QueuedCoat != null; }));
                if (!act && !hasQ && cNow == "white") { queueDoneOk = true; break; }
            }

            // 3. Portal disabled -> instant swap with no portal
            bool instantOk = false;
            win.Invoke(new Action(delegate
            {
                SetPortalEnabledState(false);
                RequestCoatChangePublic("black");
                instantOk = !portalFx.Active && coat == "black";
                SetPortalEnabledState(true);
            }));

            // 4. Disabling portal mid-scene finishes immediately and commits target coat
            bool cancelOk = false;
            win.Invoke(new Action(delegate { RequestCoatChangePublic("orange"); }));
            Thread.Sleep(500);
            win.Invoke(new Action(delegate
            {
                SetPortalEnabledState(false);
                cancelOk = !portalFx.Active && coat == "orange" && portalFx.QueuedCoat == null;
                SetPortalEnabledState(true);
            }));

            // 5. Persistence of portalEnabled / portalSound
            bool persistOk = false;
            win.Invoke(new Action(delegate
            {
                portalEnabled = false; portalSoundEnabled = false; SaveSettings();
                portalEnabled = true; portalSoundEnabled = true;
                LoadSettings();
                persistOk = !portalEnabled && !portalSoundEnabled;
                portalEnabled = true; portalSoundEnabled = true;
                portalFx.PortalEnabled = true; portalFx.PortalSoundEnabled = true;
                SaveSettings();
            }));

            // Restore user settings & original coat cleanly (SetCoat clears public frameCache, LoadSettings restores fields)
            win.Invoke(new Action(delegate
            {
                SetCoat(origCoat);
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
                SetCoat(coat);
                portalFx.PortalEnabled = portalEnabled;
                portalFx.PortalSoundEnabled = portalSoundEnabled;
                if (!dotEnabled && cursors.DotApplied) cursors.RestoreOriginal();
            }));

            bool allOk = soundsOk && wavLoudOk && started && delayedCommitOk && coatAfter1 == "orange" && inactiveAfter1
                && settingsHasCoat && renderAfterOk && shotsCleanedCheck(dir) && queuedFlagOk && queueDoneOk
                && instantOk && cancelOk && persistOk;
            Log("PortalSummary soundsOk=" + soundsOk + " wavLoudOk=" + wavLoudOk + " started=" + started
                + " delayedCommitOk=" + delayedCommitOk + " coatAfter1=" + coatAfter1 + " settingsHasCoat=" + settingsHasCoat
                + " renderAfterOk=" + renderAfterOk + " storyboardFrames=" + savedFrameCount + " storyboardFileOk=" + File.Exists(Path.Combine(dir, "portal_storyboard.png"))
                + " queuedFlagOk=" + queuedFlagOk + " queueDoneOk=" + queueDoneOk + " instantOk=" + instantOk
                + " cancelOk=" + cancelOk + " persistOk=" + persistOk + " ALL_OK=" + allOk);
            Environment.Exit(allOk ? 0 : 2);
        }
        catch (Exception ex)
        {
            Log("RunPortalAutoTest err: " + ex);
            try { Environment.Exit(3); } catch { }
        }
    }

    private static bool shotsCleanedCheck(string dir)
    {
        try { return File.Exists(Path.Combine(dir, "portal_storyboard.png")); } catch { return false; }
    }

    private void RunBioAutoTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            Thread.Sleep(1200);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            win.Invoke(new Action(delegate { petSystemEnabled = true; bioEnabled = true; }));

            // 1. Pure schedule verification (standard wake 7 / sleep 23)
            bool schedOk = true;
            double[] mins = { 7.5 * 60, 8.17 * 60, 12.67 * 60, 13.85 * 60, 18.6 * 60, 22.75 * 60, 23.5 * 60, 2.0 * 60 };
            string[] expect = { "day", "meal", "meal", "nap", "meal", "windDown", "sleep", "sleep" };
            for (int i = 0; i < mins.Length; i++)
            {
                string l, mk, mn, nx;
                string ph = BioPet.EvaluatePhase(mins[i], 7, 23, out l, out mk, out mn, out nx);
                if (ph != expect[i]) schedOk = false;
            }
            // Night owl (wake 10, sleep 26=02:00): 09:00 still sleep, 11:10 breakfast
            string l2, mk2, mn2, nx2;
            if (BioPet.EvaluatePhase(9 * 60, 10, 26, out l2, out mk2, out mn2, out nx2) != "sleep") schedOk = false;
            if (BioPet.EvaluatePhase(11.2 * 60, 10, 26, out l2, out mk2, out mn2, out nx2) != "meal" || mk2 != "b") schedOk = false;

            // 2. Manual feed on desktop
            double hBefore = 50;
            win.Invoke(new Action(delegate { petHunger = 50; hBefore = petHunger; FeedPetPublic(); }));
            Thread.Sleep(450);
            bool feedOk = false;
            win.Invoke(new Action(delegate { feedOk = (curClip == "eat" && petHunger > hBefore + 25 && bioHoldInPlace); }));

            // 3. Simulated night sleep + canvas capture
            win.Invoke(new Action(delegate
            {
                bioEnabled = true; bioSimTime = true; bioSimHour = 23.5;
                bioSleepWakeGrace = 0; bioForceSleepTimer = 12.0; bioMealPlayTimer = 0; bioHoldInPlace = false;
                smMouseSpeed = 0;
                Native.SetCursorPos((int)posX, (int)posY);
                TriggerBioNowPublic();
            }));
            Thread.Sleep(1400);
            bool nightOk = false;
            win.Invoke(new Action(delegate { petHudEnabled = true; petUiStyle = 1; }));
            Thread.Sleep(250);
            win.Invoke(new Action(delegate
            {
                nightOk = bioEffectiveSleep && (curClip == "sleep" || curClip == "lieDown");
                canvas.Save(Path.Combine(dir, "bio_night_sleep.png"), ImageFormat.Png);
            }));
            win.Invoke(new Action(delegate { petUiStyle = 0; }));
            Thread.Sleep(250);
            win.Invoke(new Action(delegate { canvas.Save(Path.Combine(dir, "bio_night_sleep_classic.png"), ImageFormat.Png); }));

            // 4. Simulated lunch meal auto trigger
            win.Invoke(new Action(delegate
            {
                bioForceSleepTimer = 0; bioEffectiveSleep = false;
                bioSimTime = true; bioSimHour = 12.6; // 12:36 inside 12:30-12:55 lunch window
            }));
            Thread.Sleep(700);
            bool autoMealOk = false;
            win.Invoke(new Action(delegate { petHudEnabled = true; petUiStyle = 1; }));
            Thread.Sleep(250);
            win.Invoke(new Action(delegate
            {
                autoMealOk = bioHoldInPlace || curClip == "eat";
                canvas.Save(Path.Combine(dir, "bio_sim_lunch.png"), ImageFormat.Png);
            }));
            win.Invoke(new Action(delegate { petUiStyle = 0; }));
            Thread.Sleep(250);
            win.Invoke(new Action(delegate { canvas.Save(Path.Combine(dir, "bio_sim_lunch_classic.png"), ImageFormat.Png); }));

            // 5. Persistence round-trip and restore user settings
            bool persistOk = false;
            win.Invoke(new Action(delegate
            {
                bioWakeHour = 9; bioSleepHour = 25; bioPreset = 2; petHudEnabled = true; petUiStyle = 0;
                SaveSettings();
                bioWakeHour = 7; bioSleepHour = 23; petUiStyle = 1;
                LoadSettings();
                persistOk = (bioWakeHour == 9 && bioSleepHour == 25 && bioPreset == 2 && petHudEnabled && petUiStyle == 0);
                bioSimTime = false;
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
            }));
            // 6. Pet system master switch -> pure cursor mode
            bool offPureOk = false, offStatsFrozenOk = false, offHudHiddenOk = false, offTrayOk = false, offPersistOk = false, offFeedBlockedOk = false;
            int hudPxOn = 0, offHudPx = 0;
            double h0 = 0, e0 = 0, m0 = 0, x0 = 0;
            win.Invoke(new Action(delegate
            {
                SetPetSystemEnabled(true);
                petHudEnabled = true; bioSimTime = false; bioEnabled = true;
                if (yarnMode) ExitYarnMode(false);
                randomTrickEnabled = false; sleepEnabled = false; leftDown = false;
                resumeHoldClock = 0; pendingPaw = 0; stayPutActive = false; awayMode = false;
                bubbleClock = 0; bioEffectiveSleep = false; bioHoldInPlace = false; bioMealPlayTimer = 0; bioForceSleepTimer = 0;
                SetClip("idle"); PreloadCurrentClipFrames();
            }));
            Thread.Sleep(400);
            win.Invoke(new Action(delegate
            {
                hudPxOn = CountBottomBadgePixels();
                h0 = petHunger; e0 = petEnergy; m0 = petMood; x0 = petXp;
                SetPetSystemEnabled(false);
                // Provoke bio night sleep to verify it is suppressed while pet system is off
                bioSimTime = true; bioSimHour = 23.5; bioEnabled = true;
            }));
            Thread.Sleep(800);
            win.Invoke(new Action(delegate
            {
                petLastUtcTicks = DateTime.UtcNow.AddHours(-6).Ticks;
                ApplyOfflinePetDecay();
                offPureOk = !bioEffectiveSleep && !bioHoldInPlace && bioMealPlayTimer <= 0 && bioForceSleepTimer <= 0 && curClip != "eat" && curClip != "sleep";
                offStatsFrozenOk = (petHunger == h0 && petEnergy == e0 && petMood == m0 && petXp == x0);
                offHudPx = CountBottomBadgePixels();
                offHudHiddenOk = (hudPxOn > 1500 && offHudPx < hudPxOn * 0.15);
                offTrayOk = (itemFeedNow != null && !itemFeedNow.Visible);
                FeedPetPublic();
                offFeedBlockedOk = !pendingFeedPet;
                canvas.Save(Path.Combine(dir, "pet_sys_off_desktop.png"), ImageFormat.Png);
                SaveSettings();
                string txtOff = File.ReadAllText(settingsFile);
                petSystemEnabled = true;
                LoadSettings();
                offPersistOk = txtOff.Contains("petSystem=False") && !petSystemEnabled;
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
                SetPetSystemEnabled(petSystemEnabled);
                RefreshMenuChecks();
            }));
            bool allOk = schedOk && feedOk && nightOk && autoMealOk && persistOk && offPureOk && offStatsFrozenOk && offHudHiddenOk && offTrayOk && offPersistOk && offFeedBlockedOk;
            Log(string.Format("BioSummary schedOk={0} feedOk={1} nightOk={2} autoMealOk={3} persistOk={4} offPureOk={5} offStatsFrozenOk={6} offHudHiddenOk={7} (hudOn={8}, hudOff={9}) offTrayOk={10} offPersistOk={11} offFeedBlockedOk={12} ALL_OK={13}",
                schedOk, feedOk, nightOk, autoMealOk, persistOk, offPureOk, offStatsFrozenOk, offHudHiddenOk, hudPxOn, offHudPx, offTrayOk, offPersistOk, offFeedBlockedOk, allOk));
            Environment.Exit(allOk ? 0 : 2);
        }
        catch (Exception ex) { Log("BioTest err " + ex.Message); Environment.Exit(3); }
    }

    internal void StartActionsTestExternal(string dir)
    {
        ThreadPool.QueueUserWorkItem(delegate { RunActionsAutoTest(dir); });
    }

    private void RunActionsAutoTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            Thread.Sleep(1200);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            Native.POINT origCursor = new Native.POINT(); Native.GetCursorPos(out origCursor);
            win.Invoke(new Action(delegate
            {
                petSystemEnabled = true;
                trickAmpScale = 1.0; animSpeedScale = 1.0;
                trickRollEnabled = true; trickBellyEnabled = true; trickTailEnabled = true;
            }));

            string[] newClips = { "scratchFront", "scratchBack", "leap", "pounce", "faceWash", "loaf", "yawnStretch", "bunnyKick", "purr360", "spinFall" };
            bool allDirsOk = true, nativeFrameModeOk = true, sheetContentOk = true;

            // Complete PNG sequence verification across all 3 coats and all baked directions
            string[] coatsAll = { "white", "black", "orange" };
            foreach (string nc in newClips)
            {
                if (ActionFx.IsProcedural(nc)) nativeFrameModeOk = false;
                ClipDef cd = Clips.All[nc];
                foreach (string c in coatsAll)
                    for (int d8 = 0; d8 < 8; d8 += (cd.NDirs == 4 ? 2 : 1))
                        for (int fi = 0; fi < cd.Count; fi++)
                        {
                            string fp = Path.Combine(framesDir, c, string.Format("{0}_{1}_{2}.png", nc, d8, fi));
                            if (!File.Exists(fp)) allDirsOk = false;
                        }
            }

            // Contact sheets from disk PNGs (white front/side, plus black & orange sheets for docs)
            string[,] sheetCoatDir = { { "white", "0" }, { "white", "2" }, { "black", "0" }, { "orange", "2" } };
            string[] sheetNames = { "more10_white_dir0.png", "more10_white_dir2.png", "more10_black_dir0.png", "more10_orange_dir2.png" };
            const int colsS = 10, cellS = 200;
            for (int sh = 0; sh < 4; sh++)
            {
                string sc = sheetCoatDir[sh, 0]; int sd = int.Parse(sheetCoatDir[sh, 1]);
                using (Bitmap sheetB = new Bitmap(colsS * cellS, newClips.Length * cellS))
                using (Graphics sg = Graphics.FromImage(sheetB))
                {
                    sg.Clear(Color.FromArgb(242, 244, 248));
                    sg.SmoothingMode = SmoothingMode.AntiAlias;
                    for (int t = 0; t < newClips.Length; t++)
                    {
                        ClipDef cd = Clips.All[newClips[t]];
                        int dn = cd.NDirs == 4 ? (sd & ~1) : sd;
                        for (int k = 0; k < colsS; k++)
                        {
                            int idx = Math.Min(cd.Count - 1, (k * cd.Count) / colsS);
                            string fp = Path.Combine(framesDir, sc, string.Format("{0}_{1}_{2}.png", newClips[t], dn, idx));
                            using (Bitmap bmp = new Bitmap(fp))
                            {
                                sg.DrawImage(bmp, k * cellS, t * cellS, cellS, cellS);
                                int opq = 0;
                                using (Bitmap th = new Bitmap(bmp, 60, 60))
                                {
                                    for (int yy = 4; yy < 58; yy += 4)
                                        for (int xx = 4; xx < 58; xx += 4)
                                            if (th.GetPixel(xx, yy).A > 40) opq++;
                                    if (opq < 10) sheetContentOk = false;
                                }
                            }
                        }
                    }
                    sheetB.Save(Path.Combine(dir, sheetNames[sh]), ImageFormat.Png);
                }
            }

            // Live desktop playback + natural transition check (legacy 4 + new non-loop tricks)
            string[] tricks = { "roll", "bellyRub", "tailWag", "eat", "scratchFront", "scratchBack", "pounce", "faceWash", "yawnStretch", "bunnyKick", "purr360", "spinFall" };
            double[] durs = new double[tricks.Length];
            for (int i = 0; i < tricks.Length; i++)
            {
                ClipDef cd = Clips.All[tricks[i]];
                durs[i] = cd.Duration / (cd.Speed * animSpeedScale * (ActionFx.IsNewTrick(tricks[i]) ? trickAmpScale : 1.0));
            }
            bool framesOk = sheetContentOk, allEntered = true, allExited = true, allRendered = true;
            // Build a legacy new_actions_sheet.png for backwards compatibility
            using (Bitmap legacySheet = new Bitmap(300 * 6, 300 * 4))
            using (Graphics lg = Graphics.FromImage(legacySheet))
            {
                lg.Clear(Color.FromArgb(235, 237, 240));
                string[] l4 = { "roll", "bellyRub", "tailWag", "eat" };
                for (int t = 0; t < 4; t++)
                    for (int k = 0; k < 6; k++)
                    {
                        ClipDef cd = Clips.All[l4[t]];
                        int d8 = (k % 3 == 2) ? 6 : 2; int dn = cd.NDirs == 4 ? (d8 & ~1) : d8;
                        int idx = Math.Min(cd.Count - 1, (int)(((k + 0.5) / 6.0) * cd.Count));
                        using (Bitmap b = new Bitmap(Path.Combine(framesDir, coat, string.Format("{0}_{1}_{2}.png", l4[t], dn, idx))))
                            lg.DrawImage(b, k * 300, t * 300, 300, 300);
                    }
                legacySheet.Save(Path.Combine(dir, "new_actions_sheet.png"), ImageFormat.Png);
            }

            win.Invoke(new Action(delegate
            {
                bioEnabled = false; bioForceSleepTimer = 0; bioMealPlayTimer = 0; bioEffectiveSleep = false; bioHoldInPlace = false;
                randomTrickEnabled = false; trickLoafEnabled = false; trickPurrEnabled = false;
                Rectangle waS = Screen.PrimaryScreen.WorkingArea;
                posX = waS.Left + waS.Width * 0.5; posY = waS.Top + waS.Height * 0.5;
                Native.SetCursorPos((int)(posX + 30), (int)posY);
            }));
            Thread.Sleep(200);

            for (int t = 0; t < tricks.Length; t++)
            {
                string clip = tricks[t];
                win.Invoke(new Action(delegate
                {
                    if (yarnMode) ExitYarnMode(false);
                    if (dragging) EndDrag();
                    stayPutActive = false;
                    pendingDemoClip = clip;
                }));
                Thread.Sleep(420);
                string seen = "";
                int pxSeen = 0;
                win.Invoke(new Action(delegate
                {
                    seen = curClip; pxSeen = (int)lastOpaquePixels;
                    try { canvas.Save(Path.Combine(dir, "live_" + clip + ".png"), ImageFormat.Png); } catch { }
                }));
                bool entered = (seen == clip) && pxSeen > 1500;
                Thread.Sleep((int)((durs[t] + 0.7) * 1000));
                string after = "";
                win.Invoke(new Action(delegate { after = curClip; }));
                bool exited = (after != clip);
                allEntered = allEntered && entered;
                allExited = allExited && exited;
                allRendered = allRendered && pxSeen > 1500;
                Log("ActionsTest step " + clip + " entered=" + seen + " px=" + pxSeen + " after=" + after + " ok=" + (entered && exited));
            }

            // Loaf loop persistence + real cursor move exit
            bool loafEnterOk = false, loafLoopOk = false, loafExitOk = false;
            win.Invoke(new Action(delegate { pendingDemoClip = "loaf"; }));
            Thread.Sleep(700);
            win.Invoke(new Action(delegate { loafEnterOk = (curClip == "loaf" && lastOpaquePixels > 1500); }));
            Thread.Sleep(4000); // > 1 full 3.6s loop duration
            win.Invoke(new Action(delegate { loafLoopOk = (curClip == "loaf"); try { canvas.Save(Path.Combine(dir, "live_loaf.png"), ImageFormat.Png); } catch { } }));
            win.Invoke(new Action(delegate { loafMinHoldTimer = 0; Native.SetCursorPos((int)(posX + 420 * s), (int)posY); }));
            Thread.Sleep(500);
            win.Invoke(new Action(delegate { loafExitOk = (curClip != "loaf"); }));
            Log("LoafCheck enter=" + loafEnterOk + " loopPastCycle=" + loafLoopOk + " exitOnMove=" + loafExitOk);

            // Leap trajectory physics & far-cursor probability trigger (prob=1) + ~0.1s fast follow recovery
            bool leapTrigOk = false, leapAirLiftOk = false, leapMovedHorizOk = false, leapLandedOk = false, leapSlowWalkOk = false, leapZeroProbOk = false;
            double maxLiftSeen = 0, leapOriginX = 0, leapOriginY = 0, landDistTouchdown = 9999, touchdownSecToRecover = -1;
            DateTime leapTouchdownAt = DateTime.MinValue;
            Rectangle waL = Screen.PrimaryScreen.WorkingArea;
            DateTime leapT0 = DateTime.Now;
            win.Invoke(new Action(delegate
            {
                trickLoafEnabled = false; bioEnabled = false; randomTrickEnabled = false;
                bioEffectiveSleep = false; bioHoldInPlace = false; bioMealPlayTimer = 0;
                stayPutActive = false; awayMode = false; resumeHoldClock = 0;
                posX = waL.Left + 140 * s; posY = waL.Top + waL.Height * 0.52;
                velX = 0; velY = 0; SetClip("idle"); clipClock = 0;
                leapMinDist = 380; leapProb = 1.0; leapCooldown = 0; leapFarExcursionRolled = false; leapSlowWalkTimer = 0;
                leapOriginX = posX; leapOriginY = posY;
                Native.SetCursorPos((int)(waL.Left + 140 * s + 620 * s), (int)posY);
            }));
            bool airShotSaved = false;
            for (int k = 0; k < 36; k++) // ~2.5s at 70ms polling
            {
                Thread.Sleep(70);
                win.Invoke(new Action(delegate
                {
                    if (curClip == "leap") leapTrigOk = true;
                    if (leapLiftPx > maxLiftSeen) maxLiftSeen = leapLiftPx;
                    double uNow = clipClock / Math.Max(0.05, Clips.All["leap"].Duration);
                    if (!airShotSaved && curClip == "leap" && uNow >= 0.35 && uNow <= 0.52)
                    {
                        airShotSaved = true;
                        try { canvas.Save(Path.Combine(dir, "live_leap_airborne.png"), ImageFormat.Png); } catch { }
                    }
                    // Feet touch down at u=0.60; sample touchdown accuracy during the ~0.1s cushion (u=0.60..0.66)
                    if (curClip == "leap" && uNow >= 0.60 && uNow < 0.66)
                    {
                        double ddx = posX - leapLandX, ddy = posY - leapLandY;
                        double dd = Math.Sqrt(ddx * ddx + ddy * ddy);
                        if (dd < landDistTouchdown) landDistTouchdown = dd;
                        if (leapTouchdownAt == DateTime.MinValue) leapTouchdownAt = DateTime.Now;
                    }
                    // Fast recovery check: once landed, cat must leave "leap" within ~0.45s with no slow-walk lock or resume hold
                    if (leapTouchdownAt != DateTime.MinValue && touchdownSecToRecover < 0 && curClip != "leap" && leapLiftPx == 0)
                    {
                        touchdownSecToRecover = (DateTime.Now - leapTouchdownAt).TotalSeconds;
                        if (touchdownSecToRecover <= 0.45 && leapSlowWalkTimer <= 0 && resumeHoldClock <= 0) leapSlowWalkOk = true;
                    }
                }));
            }
            win.Invoke(new Action(delegate
            {
                leapAirLiftOk = (maxLiftSeen > 45 * s);
                double totalLandDist = Math.Sqrt((leapLandX - leapOriginX) * (leapLandX - leapOriginX) + (leapLandY - leapOriginY) * (leapLandY - leapOriginY));
                leapMovedHorizOk = (totalLandDist > 180);
                leapLandedOk = (landDistTouchdown < 4.0);
            }));
            // Zero probability never triggers
            win.Invoke(new Action(delegate
            {
                leapProb = 0.0; leapCooldown = 0; leapFarExcursionRolled = false; resumeHoldClock = 0; leapSlowWalkTimer = 0;
                SetClip("idle"); posX = waL.Left + 140 * s; velX = velY = 0;
                Native.SetCursorPos((int)(waL.Left + 140 * s + 700 * s), (int)posY);
            }));
            Thread.Sleep(500);
            win.Invoke(new Action(delegate { leapZeroProbOk = (curClip != "leap"); }));

            // Scratch mode 3-way pool + post-meal wash + wake->yawn chain + yarn pounce/bunnyKick sync
            bool scratchModeOk = false, postMealWashOk = false, wakeYawnOk = false, yarnPounceSyncOk = false, yarnBunnyKickSyncOk = false;
            win.Invoke(new Action(delegate
            {
                scratchMode = 0; trickScratchEnabled = true;
                List<string> p0 = BuildRandomTrickPool();
                bool m0 = p0.Contains("scratchFront") && p0.Contains("scratchBack");
                scratchMode = 1;
                List<string> p1 = BuildRandomTrickPool();
                bool m1 = p1.Contains("scratchFront") && !p1.Contains("scratchBack");
                scratchMode = 2;
                List<string> p2 = BuildRandomTrickPool();
                bool m2 = !p2.Contains("scratchFront") && p2.Contains("scratchBack");
                trickScratchEnabled = false;
                List<string> p3 = BuildRandomTrickPool();
                bool m3 = !p3.Contains("scratchFront") && !p3.Contains("scratchBack");
                scratchModeOk = m0 && m1 && m2 && m3;

                scratchMode = 0; trickScratchEnabled = true; trickFaceWashEnabled = true; trickYawnEnabled = true;
                posX = waL.Left + waL.Width * 0.5; posY = waL.Top + waL.Height * 0.5; velX = velY = 0;
                Native.SetCursorPos((int)(posX + 20), (int)posY);
                resumeHoldClock = 0; loafCooldown = 30; leapCooldown = 30;
                bioHoldInPlace = true; bioMealPlayTimer = 0.25;
                SetClip("eat"); clipClock = 0; PreloadCurrentClipFrames();
            }));
            Thread.Sleep(700);
            win.Invoke(new Action(delegate { postMealWashOk = (curClip == "faceWash"); }));

            win.Invoke(new Action(delegate
            {
                bioEnabled = false; bioForceSleepTimer = 0; bioEffectiveSleep = false; bioHoldInPlace = false; bioMealPlayTimer = 0;
                resumeHoldClock = 0; trickYawnEnabled = true; SetClip("wake"); clipClock = Clips.All["wake"].Duration / Clips.All["wake"].Speed - 0.25;
            }));
            Thread.Sleep(650);
            win.Invoke(new Action(delegate { wakeYawnOk = (curClip == "yawnStretch"); }));

            // Yarn pounce + bunnyKick phase-synced kicks
            win.Invoke(new Action(delegate
            {
                pendingDemoClip = null; resumeHoldClock = 0; trickAmpScale = 1.0; animSpeedScale = 1.0;
                EnterYarnMode(posX + 70 * s, posY + 20 * s);
                yarnSettled = true; yarnTargetX = posX; yarnTargetY = posY; yarnPlayTimer = 0;
                SetClip("pounce"); clipClock = 0; PreloadCurrentClipFrames();
                double impactSec = 0.54 * Clips.All["pounce"].Duration;
                yarnKickPending = true; yarnKickTimer = 0.14 - impactSec; yarnKickStr = 1.65;
                delayedYarnKicks.Clear(); nextYarnSwat = 4.0; yarnPlayTimer = 0;
            }));
            string cMidPounce = "";
            double preImpactMaxV = 0, postImpactMaxV = 0, lastPounceTime = 0;
            DateTime pStart = DateTime.Now;
            for (int k = 0; k < 30; k++) // ~2.55s sampling
            {
                Thread.Sleep(85);
                win.Invoke(new Action(delegate
                {
                    double el = (DateTime.Now - pStart).TotalSeconds;
                    if (el > 0.30 && el < 1.05)
                    {
                        double vPre = Math.Sqrt(ballVx * ballVx + ballVy * ballVy);
                        if (vPre > preImpactMaxV) preImpactMaxV = vPre;
                    }
                    if (el >= 1.12 && el <= 1.75)
                    {
                        double vPost = Math.Sqrt(ballVx * ballVx + ballVy * ballVy) + ballVz;
                        if (vPost > postImpactMaxV) postImpactMaxV = vPost;
                    }
                    if (el < 0.62) cMidPounce = curClip;
                    if (curClip == "pounce") lastPounceTime = el;
                }));
            }
            bool pounceBackToSit = false;
            win.Invoke(new Action(delegate { pounceBackToSit = (curClip != "pounce"); }));
            // Impulse must fire right after A=0.54 (~1.19s), NOT before touch; clip must play cleanly & return to sit
            yarnPounceSyncOk = (cMidPounce == "pounce") && (preImpactMaxV < 160) && (postImpactMaxV > preImpactMaxV * 1.8 || postImpactMaxV > 260) && pounceBackToSit && lastPounceTime >= 1.8;
            Log("PounceSync detail preV=" + preImpactMaxV.ToString("F1") + " postV=" + postImpactMaxV.ToString("F1") + " lastPounceT=" + lastPounceTime.ToString("F2") + " after=" + pounceBackToSit);

            win.Invoke(new Action(delegate
            {
                SetClip("bunnyKick"); clipClock = 0; PreloadCurrentClipFrames();
                delayedYarnKicks.Clear();
                double[] peaks = { 0.25, 0.35, 0.45, 0.55 };
                double[] strs = { 0.9, 1.05, 1.2, 1.4 };
                for (int pi = 0; pi < peaks.Length; pi++) delayedYarnKicks.Add(new PendingYarnKick(peaks[pi] * 2.5, strs[pi]));
                nextYarnSwat = 4.0; dbgMaxBallOff = 0;
            }));
            Thread.Sleep(2100);
            win.Invoke(new Action(delegate { yarnBunnyKickSyncOk = (curClip == "bunnyKick" && dbgMaxBallOff > 15); }));
            win.Invoke(new Action(delegate { ExitYarnMode(false); resumeHoldClock = 0; }));

            // Persistence round-trip for new settings, then exact restore of user settings & cursor
            bool persistOk = false;
            win.Invoke(new Action(delegate
            {
                scratchMode = 2; trickLeapEnabled = false; trickBunnyEnabled = false; trickLoafEnabled = false;
                leapMinDist = 610; leapProb = 0.65; loafStillSec = 17;
                SaveSettings();
                scratchMode = 0; trickLeapEnabled = true; leapMinDist = 450; leapProb = 0.35; loafStillSec = 12;
                LoadSettings();
                persistOk = (scratchMode == 2 && !trickLeapEnabled && !trickBunnyEnabled && !trickLoafEnabled
                    && Math.Abs(leapMinDist - 610) < 0.01 && Math.Abs(leapProb - 0.65) < 0.01 && Math.Abs(loafStillSec - 17) < 0.01);
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
                Native.SetCursorPos(origCursor.X, origCursor.Y);
                SetClip("idle"); clipClock = 0; resumeHoldClock = 0;
                RestoreCursorModeNow();
            }));
            Thread.Sleep(150);

            bool allOk = framesOk && allDirsOk && nativeFrameModeOk && allEntered && allExited && allRendered
                && loafEnterOk && loafLoopOk && loafExitOk
                && leapTrigOk && leapAirLiftOk && leapMovedHorizOk && leapLandedOk && leapSlowWalkOk && leapZeroProbOk
                && scratchModeOk && postMealWashOk && wakeYawnOk && yarnPounceSyncOk && yarnBunnyKickSyncOk && persistOk;
            Log(string.Format("ActionsSummary framesOk={0} allDirsOk={1} nativeFrameModeOk={2} allEntered={3} allExited={4} allRendered={5} persistOk={6} loaf={7}/{8}/{9} leap={10}/{11}/{12}/{13} fastRecover={14}({15:F2}s) zeroProb={16} scratchPool={17} postMealWash={18} wakeYawn={19} yarnPounce={20} yarnBunny={21} maxLift={22:F1} ALL_OK={23}",
                framesOk, allDirsOk, nativeFrameModeOk, allEntered, allExited, allRendered, persistOk,
                loafEnterOk, loafLoopOk, loafExitOk,
                leapTrigOk, leapAirLiftOk, leapMovedHorizOk, leapLandedOk, leapSlowWalkOk, touchdownSecToRecover, leapZeroProbOk,
                scratchModeOk, postMealWashOk, wakeYawnOk, yarnPounceSyncOk, yarnBunnyKickSyncOk, maxLiftSeen, allOk));
            Environment.Exit(allOk ? 0 : 2);
        }
        catch (Exception ex) { Log("ActionsTest err " + ex.Message); }
    }

    internal void StartDragTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunDragAutoTest(dir); }); }

    private void TrackHeadCursor(int steps, int delayMs)
    {
        for (int i = 0; i < steps; i++)
        {
            int px = 0, py = 0;
            win.Invoke(new Action(delegate
            {
                double sx, sy; GetHeadScreenCenter(out sx, out sy);
                px = (int)Math.Round(sx); py = (int)Math.Round(sy);
            }));
            SetTestCursor(px, py);
            Thread.Sleep(delayMs);
        }
    }

    // ================= REAL OS INPUT TEST (SendInput -> real WH_MOUSE_LL -> real Tick) =================
    [DllImport("user32.dll", EntryPoint = "SendInput", SetLastError = true)]
    private static extern uint RI_SendInput(uint nInputs, RI_INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct RI_INPUT
    {
        public uint type;
        public uint pad0;
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public uint pad1;
        public IntPtr dwExtraInfo;
    }

    private static void RealOsMoveTo(int x, int y)
    {
        int vsL = GetSystemMetrics(76), vsT = GetSystemMetrics(77);
        int vsW = GetSystemMetrics(78), vsH = GetSystemMetrics(79);
        int nx = (int)Math.Round((x - vsL) * 65535.0 / Math.Max(1, vsW - 1));
        int ny = (int)Math.Round((y - vsT) * 65535.0 / Math.Max(1, vsH - 1));
        RI_INPUT inp = new RI_INPUT();
        inp.type = 0; inp.dx = nx; inp.dy = ny;
        inp.dwFlags = 0x0001u | 0x8000u | 0x4000u; // MOVE | ABSOLUTE | VIRTUALDESK
        RI_SendInput(1, new RI_INPUT[] { inp }, Marshal.SizeOf(typeof(RI_INPUT)));
    }

    private static void RealOsMouseFlag(uint flags)
    {
        RI_INPUT inp = new RI_INPUT(); inp.type = 0; inp.dwFlags = flags;
        RI_SendInput(1, new RI_INPUT[] { inp }, Marshal.SizeOf(typeof(RI_INPUT)));
    }

    private static void RealOsKey(ushort vk, bool down)
    {
        RI_INPUT inp = new RI_INPUT(); inp.type = 1; inp.dx = vk; inp.dy = down ? 0 : 2; // KEYEVENTF_KEYUP=2 (keyboard INPUT dwFlags at offset 12 -> dy field)
        RI_SendInput(1, new RI_INPUT[] { inp }, Marshal.SizeOf(typeof(RI_INPUT)));
    }

    private static void RealOsMoveSmooth(int x0, int y0, int x1, int y1, int steps, int sleepMs)
    {
        for (int i = 1; i <= steps; i++)
        {
            double t = i / (double)steps;
            RealOsMoveTo((int)Math.Round(x0 + (x1 - x0) * t), (int)Math.Round(y0 + (y1 - y0) * t));
            Thread.Sleep(sleepMs);
        }
    }

    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int idx);

    internal void StartRealInputTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunRealInputDragTest(dir); }); }

    private object UiCall(Func<object> f)
    {
        for (int k = 0; k < 60; k++)
        {
            try { if (win.IsHandleCreated) return win.Invoke(f); } catch { }
            Thread.Sleep(100);
        }
        throw new Exception("UI handle not ready");
    }

    // State fields returned (pipe-separated, invariant):
    // 0 posX, 1 posY, 2 yarnMode, 3 yarnSettled, 4 dragging, 5 dragPending,
    // 6 drawnHeadX, 7 drawnHeadY, 8 ballX, 9 ballY, 10 yarnHomeX, 11 yarnHomeY,
    // 12 yarnBallHeld, 13 yarnDragMoved, 14 swallowedLeftHeld, 15 swallowDragLeftUp,
    // 16 hookDownSeen, 17 hookUpSeen, 18 headHoverActive, 19 pawBallDist, 20 targetDist, 21 curClip
    private string RealStateRaw()
    {
        double hcx, hcy, hrx, hry; GetCurrentVisualHeadBox(out hcx, out hcy, out hrx, out hry);
        double dhx, dhy; GetDrawnVisualHeadScreenPos(out dhx, out dhy);
        double bx = yarnHomeX + ballOffX, by = yarnHomeY + ballOffY;
        double pawsX = posX - Math.Sin(heading) * (42 * s), pawsY = posY + (86 - Math.Cos(heading) * 26) * s;
        double pd = Math.Sqrt((bx - pawsX) * (bx - pawsX) + (by - pawsY) * (by - pawsY));
        double td = Math.Sqrt((yarnTargetX - posX) * (yarnTargetX - posX) + (yarnTargetY - posY) * (yarnTargetY - posY));
        System.Globalization.CultureInfo ic = System.Globalization.CultureInfo.InvariantCulture;
        return string.Format(ic, "{0:F2}|{1:F2}|{2}|{3}|{4}|{5}|{6:F2}|{7:F2}|{8:F2}|{9:F2}|{10:F2}|{11:F2}|{12}|{13}|{14}|{15}|{16}|{17}|{18}|{19:F2}|{20:F2}|{21:F3}|{22:F3}|{23:F1}|{24:F1}|{25:F2}|{26:F2}|{27:F2}|{28:F2}|{29:F0}|{30}",
            posX, posY,
            yarnMode ? 1 : 0, yarnSettled ? 1 : 0, dragging ? 1 : 0, dragPending ? 1 : 0,
            dhx, dhy, bx, by, yarnHomeX, yarnHomeY,
            yarnBallHeld ? 1 : 0, yarnDragMoved ? 1 : 0, swallowedLeftHeld ? 1 : 0, swallowDragLeftUp ? 1 : 0,
            hookDownSeen, hookUpSeen, headHoverActive ? 1 : 0, pd, td,
            heading, yarnHeading, velX, velY, YarnBallScreenX(), YarnBallScreenY(), yarnTargetX, yarnTargetY, (double)ResolveDir8(curClip, heading),
            curClip);
    }

    private double[] UiState()
    {
        string raw = (string)UiCall(delegate { return RealStateRaw(); });
        string[] parts = raw.Split('|');
        int nNum = parts.Length - 1;
        double[] d = new double[nNum];
        for (int i = 0; i < nNum; i++) d[i] = double.Parse(parts[i], System.Globalization.CultureInfo.InvariantCulture);
        return d;
    }

    private string UiClip() { return (string)UiCall(delegate { return curClip; }); }

    private void RunRealInputDragTest(string dir)
    {
        Directory.CreateDirectory(dir);
        List<string> lines = new List<string>();
        List<bool> results = new List<bool>();
        Native.POINT origCursor; Native.GetCursorPos(out origCursor);
        bool allOk = false;
        Action<string, bool> check = delegate(string name, bool ok)
        {
            results.Add(ok);
            lines.Add(name + "=" + (ok ? "True" : "False"));
        };

        try
        {
            Thread.Sleep(600);
            UiCall(delegate
            {
                soundEnabled = false; randomTrickEnabled = false; trickLeapEnabled = false;
                sleepEnabled = false; bioEnabled = false; bioForceSleepTimer = 0; bioEffectiveSleep = false;
                bioHoldInPlace = false; bioMealPlayTimer = 0; origRestClock = 0; loadHoldClock = 0;
                stayPutActive = false; awayMode = false; resumeHoldClock = 0; loafCooldown = 60;
                dragEnabled = true; circleEnabled = true; dragReleaseMode = 0; maxSpeedBase = 1100;
                velX = 0; velY = 0;
                return null;
            });

            Rectangle[] screens = (Rectangle[])UiCall(delegate
            {
                Screen[] all = Screen.AllScreens;
                Array.Sort(all, delegate(Screen a, Screen b) { return a.Bounds.Left.CompareTo(b.Bounds.Left); });
                Rectangle[] r = new Rectangle[all.Length];
                for (int i = 0; i < all.Length; i++) r[i] = all[i].WorkingArea;
                return r;
            });
            lines.Add("ScreensCount=" + screens.Length);
            foreach (Rectangle sr in screens) lines.Add("ScreenWA=" + sr.Left + "," + sr.Top + "," + sr.Right + "," + sr.Bottom);
            Rectangle wa1 = screens[0];
            Rectangle wa2 = screens.Length > 1 ? screens[1] : screens[0];
            check("HasTwoMonitors", screens.Length >= 2);

            // Position cat on primary monitor via UI (cursor itself only moves via SendInput)
            int startCatX = wa1.Left + (int)(wa1.Width * 0.28), startCatY = wa1.Top + (int)(wa1.Height * 0.42);
            UiCall(delegate
            {
                posX = startCatX; posY = startCatY; velX = 0; velY = 0; SetClip("idle"); clipClock = 0;
                if (dragging || dragPending) CancelDragState();
                if (yarnMode) ExitYarnMode(false);
                return null;
            });
            Thread.Sleep(250);

            // Step 1: Real Ctrl+Shift+LeftClick on secondary monitor -> place yarn ball there
            int tx1 = wa2.Left + (int)(wa2.Width * 0.46), ty1 = wa2.Top + (int)(wa2.Height * 0.42);
            Native.POINT cp0; Native.GetCursorPos(out cp0);
            RealOsMoveSmooth(cp0.X, cp0.Y, tx1, ty1, 36, 12);
            Thread.Sleep(60);
            int hd0 = (int)UiState()[16];
            RealOsKey(0x11, true); RealOsKey(0x10, true); Thread.Sleep(80);
            RealOsMouseFlag(0x0002); Thread.Sleep(45); RealOsMouseFlag(0x0004); Thread.Sleep(60);
            RealOsKey(0x10, false); RealOsKey(0x11, false); Thread.Sleep(40);

            bool enteredYarn = false; DateTime t1 = DateTime.Now; double[] st = null;
            while ((DateTime.Now - t1).TotalSeconds < 9.0)
            {
                st = UiState();
                if (st[2] > 0.5) enteredYarn = true;
                if (st[2] > 0.5 && st[3] > 0.5) break;
                Thread.Sleep(100);
            }
            Thread.Sleep(900); // let sit settle & heading converge to yarnHeading before steady-state check
            st = UiState();
            check("S1_CtrlShiftRealClickPlacedOnSecondary", enteredYarn && st[10] >= wa2.Left && st[10] < wa2.Right && Math.Abs(st[10] - tx1) < 45);
            check("S1_HookReceivedOsClicks", st[16] > hd0);
            check("S1_CatReachedBallAcrossMonitors", st[3] > 0.5 && st[0] >= wa2.Left - 30 && st[19] < 75 && st[20] < 28);
            lines.Add(string.Format("S1_Detail cat=({0:F0},{1:F0}) ballVis=({2:F0},{3:F0}) pawBallDist={4:F1} targetDist={5:F1} clip={6} h={7:F3} yh={8:F3} sdir={9:F0}",
                st[0], st[1], st[25], st[26], st[19], st[20], UiClip(), st[21], st[22], st[29]));
            CaptureScreenCrop((int)((st[0] + st[8]) / 2), (int)((st[1] + st[9]) / 2), 760, 560, Path.Combine(dir, "real_1_secondary_yarn_settled.png"));

            // Step 2: Real left-button press on cat's head on monitor 2, drag across monitor seam onto monitor 1
            double hx = Math.Round(st[6]), hy = Math.Round(st[7]);
            Native.POINT cp1; Native.GetCursorPos(out cp1);
            RealOsMoveSmooth(cp1.X, cp1.Y, (int)hx, (int)hy, 24, 12);
            Thread.Sleep(120);
            bool hoverOk = (bool)UiCall(delegate { Native.POINT cp; Native.GetCursorPos(out cp); return HitCatHead((int)cp.X, (int)cp.Y); });
            st = UiState();
            check("S2_HoverHeadShowsIconAndHit", hoverOk && st[18] > 0.5);
            int hdBeforeGrab = (int)st[16];

            RealOsMouseFlag(0x0002); // real left button DOWN (swallowed by hook)
            Thread.Sleep(40);
            bool everDragged = false, cancelledWhileHeld = false;
            double maxLockErr = 0, maxSteadyLockErr = 0, minCatXDuringDrag = 99999, maxCatXDuringDrag = -99999;
            List<string> errSpikes = new List<string>();
            DateTime grabStart = DateTime.Now;
            // Path: lift slightly on monitor 2, then cross monitor boundary x=1920 onto monitor 1
            int mx = (int)hx, my = (int)hy;
            int liftMidX = Math.Min(wa2.Right - 80, (int)hx + 90), liftMidY = Math.Max(wa2.Top + 140, (int)hy - 90);
            int endDragX = wa1.Right - 260, endDragY = Math.Max(wa1.Top + 200, (int)hy - 70);
            int totalSteps = 170;
            for (int i = 1; i <= totalSteps; i++)
            {
                double u = i / (double)totalSteps;
                if (u < 0.18)
                {
                    double q = u / 0.18;
                    mx = (int)Math.Round(hx + (liftMidX - hx) * q);
                    my = (int)Math.Round(hy + (liftMidY - hy) * q);
                }
                else
                {
                    double q = (u - 0.18) / 0.82;
                    mx = (int)Math.Round(liftMidX + (endDragX - liftMidX) * q);
                    my = (int)Math.Round(liftMidY + (endDragY - liftMidY) * q);
                }
                RealOsMoveTo(mx, my);
                if (i % 3 == 0)
                {
                    st = UiState();
                    if (st[4] > 0.5) everDragged = true;
                    if (everDragged && st[4] < 0.5) cancelledWhileHeld = true;
                    if (st[4] > 0.5)
                    {
                        Native.POINT gcpNow; Native.GetCursorPos(out gcpNow);
                        double err = Math.Max(Math.Abs(st[6] - gcpNow.X), Math.Abs(st[7] - gcpNow.Y));
                        if (err > maxLockErr) maxLockErr = err;
                        double tSinceGrab = (DateTime.Now - grabStart).TotalSeconds;
                        if (tSinceGrab > 0.35 && err > maxSteadyLockErr) maxSteadyLockErr = err;
                        if (err > 80 && errSpikes.Count < 8) errSpikes.Add(string.Format("t={0:F2}s cur=({1},{2}) gcp=({3},{4}) head=({5:F0},{6:F0}) err={7:F0} clip={8}", tSinceGrab, mx, my, gcpNow.X, gcpNow.Y, st[6], st[7], err, UiClip()));
                    }
                    if (st[0] < minCatXDuringDrag) minCatXDuringDrag = st[0];
                    if (st[0] > maxCatXDuringDrag) maxCatXDuringDrag = st[0];
                }
                Thread.Sleep(13);
            }
            Thread.Sleep(320); // keep holding in place to verify hold state persists
            st = UiState();
            double finalCatXBeforeUp = st[0];
            check("S2_RealLeftDownLiftedCat", everDragged && st[16] > hdBeforeGrab);
            check("S2_DragPersistedNotCancelledByGetAsyncKeyState", !cancelledWhileHeld && st[4] > 0.5 && st[14] > 0.5);
            check("S2_DraggedAcrossMonitorsToPrimary", finalCatXBeforeUp < wa1.Right - 100 && (maxCatXDuringDrag - minCatXDuringDrag) > 500);
            foreach (string es in errSpikes) lines.Add("Spike " + es);
            lines.Add(string.Format("S2_MaxSteadyLockErr={0:F2} (after initial 0.35s lift)", maxSteadyLockErr));
            check("S2_HeadPinnedUnderCursor", maxSteadyLockErr < 75 && maxLockErr < 560);
            lines.Add(string.Format("S2_Detail maxLockErr={0:F2} finalCat=({1:F0},{2:F0}) cursorAtUp=({3},{4}) clip={5}",
                maxLockErr, st[0], st[1], mx, my, UiClip()));
            CaptureScreenCrop(mx, my, 700, 520, Path.Combine(dir, "real_2_cross_screen_head_lifted.png"));

            RealOsMouseFlag(0x0004); // real left button UP
            DateTime upT = DateTime.Now;
            bool droppedClean = false;
            while ((DateTime.Now - upT).TotalSeconds < 2.0)
            {
                Thread.Sleep(60); st = UiState();
                if (st[4] < 0.5 && st[5] < 0.5 && st[15] < 0.5 && st[14] < 0.5) { droppedClean = true; break; }
            }
            st = UiState();
            check("S2_ReleaseEndsDragCleanly", droppedClean);
            check("S2_DropStaysNearReleasePoint", Math.Abs(st[0] - finalCatXBeforeUp) < 90);
            lines.Add(string.Format("S2_DropDetail catAfterUp=({0:F0},{1:F0}) clip={2}", st[0], st[1], UiClip()));

            // Step 3: Place yarn ball on primary, drag ball itself across to secondary, verify hold >0.5s & cat chase
            Thread.Sleep(400);
            int place2X = wa1.Right - 330, place2Y = wa1.Top + (int)(wa1.Height * 0.44);
            Native.POINT cp2; Native.GetCursorPos(out cp2);
            RealOsMoveSmooth(cp2.X, cp2.Y, place2X, place2Y, 24, 10);
            RealOsKey(0x11, true); RealOsKey(0x10, true); Thread.Sleep(70);
            RealOsMouseFlag(0x0002); Thread.Sleep(40); RealOsMouseFlag(0x0004); Thread.Sleep(60);
            RealOsKey(0x10, false); RealOsKey(0x11, false); Thread.Sleep(40);
            DateTime t3 = DateTime.Now;
            while ((DateTime.Now - t3).TotalSeconds < 9.0)
            {
                st = UiState();
                if (st[2] > 0.5 && st[3] > 0.5) break;
                Thread.Sleep(100);
            }
            st = UiState();
            check("S3_PreBallPlacedPrimaryAndSettled", st[2] > 0.5 && st[3] > 0.5);
            double catBeforeBallDragX = st[0];
            int bx = (int)Math.Round(st[25]), by = (int)Math.Round(st[26]);
            Native.POINT cp3; Native.GetCursorPos(out cp3);
            RealOsMoveSmooth(cp3.X, cp3.Y, bx, by, 18, 10);
            Thread.Sleep(60);

            RealOsMouseFlag(0x0002); // grab yarn ball itself
            bool heldAt05 = true; DateTime hold0 = DateTime.Now;
            while ((DateTime.Now - hold0).TotalMilliseconds < 560)
            {
                Thread.Sleep(40); st = UiState();
                if (st[12] < 0.5) heldAt05 = false;
            }
            check("S3_BallStillHeldAfter05sHold", heldAt05);

            int endBx = wa2.Left + 440, endBy = Math.Max(wa2.Top + 220, Math.Min(wa2.Bottom - 220, by));
            bool heldAllDrag = true, catLeftHomeWhileDrag = false, catChasedDuringDrag = false;
            for (int i = 1; i <= 130; i++)
            {
                double u = i / 130.0;
                RealOsMoveTo((int)Math.Round(bx + (endBx - bx) * u), (int)Math.Round(by + (endBy - by) * u));
                if (i % 4 == 0)
                {
                    st = UiState();
                    if (st[12] < 0.5) heldAllDrag = false;
                    if (st[3] < 0.5 && st[0] > catBeforeBallDragX + 60) catChasedDuringDrag = true;
                }
                Thread.Sleep(14);
            }
            st = UiState();
            if (Math.Abs(st[0] - catBeforeBallDragX) > 80) catLeftHomeWhileDrag = true;
            CaptureScreenCrop((int)((st[0] + st[8]) / 2), (int)((st[1] + st[9]) / 2), 980, 580, Path.Combine(dir, "real_3a_ball_drag_across.png"));
            RealOsMouseFlag(0x0004); // release ball on monitor 2

            DateTime t3b = DateTime.Now;
            bool settledAfterDrop = false;
            while ((DateTime.Now - t3b).TotalSeconds < 10.0)
            {
                Thread.Sleep(120); st = UiState();
                if (st[2] > 0.5 && st[3] > 0.5) { settledAfterDrop = true; break; }
            }
            Thread.Sleep(900);
            st = UiState();
            check("S3_BallHeldEntireCrossScreenDrag", heldAllDrag);
            check("S3_CatFollowedDraggedBall", catLeftHomeWhileDrag || catChasedDuringDrag);
            check("S3_BallLandedOnSecondaryAndCatArrived", st[2] > 0.5 && settledAfterDrop && st[10] >= wa2.Left && st[0] >= wa2.Left - 30 && st[19] < 75);
            lines.Add(string.Format("S3_Detail cat=({0:F0},{1:F0}) ballVis=({2:F0},{3:F0}) pawBallDist={4:F1} targetDist={5:F1} catChasedDuringDrag={6} clip={7} h={8:F3} yh={9:F3} sdir={10:F0}",
                st[0], st[1], st[25], st[26], st[19], st[20], catChasedDuringDrag, UiClip(), st[21], st[22], st[29]));
            CaptureScreenCrop((int)((st[0] + st[8]) / 2), (int)((st[1] + st[9]) / 2), 760, 560, Path.Combine(dir, "real_3_ball_chase_secondary_settled.png"));

            // Step 4: Clean click on yarn ball itself still exits yarn mode (original recall behavior preserved)
            bx = (int)Math.Round(st[25]); by = (int)Math.Round(st[26]);
            Native.POINT cp4; Native.GetCursorPos(out cp4);
            RealOsMoveSmooth(cp4.X, cp4.Y, bx, by, 14, 10);
            Thread.Sleep(60);
            RealOsMouseFlag(0x0002); Thread.Sleep(30); RealOsMouseFlag(0x0004);
            DateTime t4 = DateTime.Now; bool exitedYarn = false;
            while ((DateTime.Now - t4).TotalSeconds < 2.5)
            {
                Thread.Sleep(80); st = UiState();
                if (st[2] < 0.5) { exitedYarn = true; break; }
            }
            check("S4_CleanClickBallRecallsCat", exitedYarn);

            // Step 5: Dedicated hook pump thread + silent hook-drop watchdog self-heal with REAL OS input
            int uiTid = (int)UiCall(delegate { return (object)(int)Native.GetCurrentThreadId(); });
            check("S5_HooksRunOnDedicatedPumpThread", hookThreadId > 0 && hookThreadId != uiTid);

            UiCall(delegate { if (yarnMode) ExitYarnMode(false); return null; });
            Thread.Sleep(200);
            int healBefore = GetHookSelfHealCountForTest();
            int msgCntBeforeDrop = GetMouseHookMsgCountForTest();

            SimulateSystemDropMouseHookForTest();
            int tx0 = wa1.Left + (int)(wa1.Width * 0.45), ty0 = wa1.Top + (int)(wa1.Height * 0.40);
            Native.POINT cp5; Native.GetCursorPos(out cp5);
            RealOsMoveSmooth(cp5.X, cp5.Y, tx0, ty0, 12, 12);
            Thread.Sleep(80);

            // 5a) Confirm left click is no longer intercepted (reproduces the reported symptom before healing)
            RealOsKey(0x11, true); RealOsKey(0x10, true); Thread.Sleep(60);
            RealOsMouseFlag(0x0002); Thread.Sleep(35); RealOsMouseFlag(0x0004); Thread.Sleep(40);
            RealOsKey(0x10, false); RealOsKey(0x11, false); Thread.Sleep(500);
            double[] stDrop = UiState();
            check("S5_DroppedHookReproducesUninterruptedClick", stDrop[2] < 0.5);
            lines.Add("S5_DropCheck msgCountBefore=" + msgCntBeforeDrop + " afterClick=" + GetMouseHookMsgCountForTest() + " yarnMode=" + stDrop[2]);

            // 5b) Move mouse naturally like a user; watchdog should detect silent hook within ~1-2s and reinstall it.
            DateTime tHealStart = DateTime.Now;
            int phase = 0;
            while ((DateTime.Now - tHealStart).TotalSeconds < 6.0)
            {
                RealOsMoveTo(tx0 + (phase % 2 == 0 ? 18 : -18), ty0 + (phase % 3 == 0 ? 14 : -14));
                phase++;
                Thread.Sleep(80);
                if (GetHookSelfHealCountForTest() > healBefore && phase >= 30)
                {
                    Thread.Sleep(400); // allow posted reinstall to finish cleanly
                    break;
                }
            }
            int healAfter = GetHookSelfHealCountForTest();
            check("S5_WatchdogAutoReinstalledDroppedHook", healAfter > healBefore && hookHandle != IntPtr.Zero);

            // 5c) Real Ctrl+Shift+Left click must place the yarn ball again WITHOUT restarting the app.
            int tx2 = tx0 + 60, ty2 = ty0 + 30;
            RealOsMoveSmooth(tx0, ty0, tx2, ty2, 8, 12);
            Thread.Sleep(80);
            RealOsKey(0x11, true); RealOsKey(0x10, true); Thread.Sleep(80);
            RealOsMouseFlag(0x0002); Thread.Sleep(45); RealOsMouseFlag(0x0004); Thread.Sleep(60);
            RealOsKey(0x10, false); RealOsKey(0x11, false);
            bool placedAfterHeal = false;
            DateTime tPh = DateTime.Now;
            while ((DateTime.Now - tPh).TotalSeconds < 5.0)
            {
                Thread.Sleep(100);
                double[] stPh = UiState();
                if (stPh[2] > 0.5) { placedAfterHeal = true; break; }
            }
            check("S5_CtrlShiftClickPlacesBallAgainAfterHeal", placedAfterHeal);
            UiCall(delegate { if (yarnMode) ExitYarnMode(false); return null; });

            allOk = true;
            foreach (bool r in results) if (!r) allOk = false;
        }
        catch (Exception ex)
        {
            lines.Add("EXCEPTION=" + ex.ToString());
            allOk = false;
        }
        finally
        {
            try { RealOsMouseFlag(0x0004); RealOsKey(0x10, false); RealOsKey(0x11, false); } catch { }
            try
            {
                UiCall(delegate
                {
                    try { if (dragging || dragPending) CancelDragState(); } catch { }
                    try { if (yarnMode) ExitYarnMode(false); } catch { }
                    try { RestoreCursorModeNow(); } catch { }
                    try { if (cursors != null && cursors.DotApplied) cursors.RestoreOriginal(); } catch { }
                    return null;
                });
            }
            catch { }
            try { Native.SetCursorPos(origCursor.X, origCursor.Y); } catch { }
            lines.Add("ALL_OK=" + (allOk ? "True" : "False"));
            File.WriteAllLines(Path.Combine(dir, "real_input_summary.txt"), lines.ToArray(), System.Text.Encoding.UTF8);
            Thread.Sleep(350);
            Environment.Exit(allOk ? 0 : 3);
        }
    }

    internal void StartChaseVisualTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunChaseVisualTest(dir); }); }

    private void SaveChaseTile(List<string> lines, string phase, double tSec, List<Bitmap> imgs, List<string> caps)
    {
        double[] st = UiState();
        string clip = UiClip();
        double h = st[21], yh = st[22], vx = st[23], vy = st[24];
        int spriteDir = (int)st[29];
        double ballVisX = st[25], ballVisY = st[26];

        int w = 300, hpx = 300;
        int cx = (int)Math.Round(st[0]), cy = (int)Math.Round(st[1] + 12);
        Rectangle srcRect = new Rectangle(cx - w / 2, cy - hpx / 2, w, hpx);
        Bitmap bmp = new Bitmap(w, hpx + 44, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(238, 238, 238));
            using (Bitmap shot = new Bitmap(w, hpx))
            {
                using (Graphics sg = Graphics.FromImage(shot)) sg.CopyFromScreen(srcRect.X, srcRect.Y, 0, 0, new Size(w, hpx), CopyPixelOperation.SourceCopy);
                g.DrawImage(shot, 0, 44, w, hpx);
            }
            // Red arrow = direction to yarn ball from cat body center (drawn from r=64 to r=112 so it never covers cat's face)
            double ox = st[0] - srcRect.X, oy = (st[1] + 12) - srcRect.Y;
            double bx = (ballVisX - srcRect.X) - ox, by = (ballVisY - srcRect.Y) - oy;
            double bl = Math.Sqrt(bx * bx + by * by);
            if (bl > 1)
            {
                double ux = bx / bl, uy = by / bl;
                double rStart = Math.Min(64, bl * 0.35);
                using (Pen rp = new Pen(Color.FromArgb(215, 225, 30, 30), 2.8f))
                {
                    double sxA = ox + ux * rStart, syA = oy + uy * rStart;
                    double ex = ox + ux * 112, ey = oy + uy * 112;
                    g.DrawLine(rp, (float)sxA, (float)syA, (float)ex, (float)ey);
                    double px = -uy, py = ux;
                    PointF tip = new PointF((float)ex, (float)ey);
                    PointF l1 = new PointF((float)(ex - ux * 12 + px * 6), (float)(ey - uy * 12 + py * 6));
                    PointF l2 = new PointF((float)(ex - ux * 12 - px * 6), (float)(ey - uy * 12 - py * 6));
                    using (SolidBrush rb = new SolidBrush(Color.FromArgb(225, 225, 30, 30))) g.FillPolygon(rb, new PointF[] { tip, l1, l2 });
                }
            }
            // Blue arrow = cat velocity direction (drawn from r=64 to r=104 at top-left offset angle slightly up)
            double vl = Math.Sqrt(vx * vx + vy * vy);
            if (vl > 25)
            {
                double ux = vx / vl, uy = vy / vl;
                using (Pen bp = new Pen(Color.FromArgb(210, 20, 100, 235), 2.6f))
                    g.DrawLine(bp, (float)(ox + ux * 62), (float)(oy + uy * 62), (float)(ox + ux * 104), (float)(oy + uy * 104));
            }
            using (SolidBrush tb = new SolidBrush(Color.Black))
            using (Font f1 = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Font f2 = new Font("Segoe UI", 8.5f, FontStyle.Regular))
            {
                g.FillRectangle(Brushes.White, 0, 0, w, 43);
                g.DrawString(string.Format("{0} t={1:F2}s {2}", phase, tSec, clip), f1, tb, 5, 3);
                g.DrawString(string.Format("sdir={0} h={1:+0.00;-0.00} yh={2:+0.00;-0.00} S={3} H={4}", spriteDir, h, yh, st[3] > 0.5 ? 1 : 0, st[12] > 0.5 ? 1 : 0), f2, tb, 5, 23);
            }
        }
        imgs.Add(bmp);
        lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "{0} t={1:F2} clip={2} sdir={3} h={4:F3} yh={5:F3} S={6} H={7} pos=({8:F0},{9:F0}) head=({10:F0},{11:F0}) ballVis=({12:F0},{13:F0}) tgt=({14:F0},{15:F0}) v=({16:F0},{17:F0})",
            phase, tSec, clip, spriteDir, h, yh, st[3] > 0.5 ? 1 : 0, st[12] > 0.5 ? 1 : 0, st[0], st[1], st[6], st[7], ballVisX, ballVisY, st[27], st[28], vx, vy));
    }

    private static void SaveChaseSheet(string path, List<Bitmap> imgs)
    {
        int tw = 300, th = 344, cols = 4, rows = 4;
        using (Bitmap sheet = new Bitmap(tw * cols, th * rows))
        using (Graphics g = Graphics.FromImage(sheet))
        {
            g.Clear(Color.White);
            for (int i = 0; i < imgs.Count && i < 16; i++)
            {
                int x = (i % cols) * tw, y = (i / cols) * th;
                g.DrawImage(imgs[i], x, y, tw, th);
                using (Pen p = new Pen(Color.LightGray, 1f)) g.DrawRectangle(p, x, y, tw - 1, th - 1);
            }
            sheet.Save(path, ImageFormat.Png);
        }
        foreach (Bitmap b in imgs) b.Dispose();
        imgs.Clear();
    }

    private void RunChaseVisualTest(string dir)
    {
        Directory.CreateDirectory(dir);
        List<string> lines = new List<string>();
        Native.POINT origCursor; Native.GetCursorPos(out origCursor);
        try
        {
            Thread.Sleep(600);
            UiCall(delegate
            {
                soundEnabled = false; randomTrickEnabled = false; trickLeapEnabled = false;
                sleepEnabled = false; bioEnabled = false; bioForceSleepTimer = 0; bioEffectiveSleep = false;
                bioHoldInPlace = false; bioMealPlayTimer = 0; origRestClock = 0; loadHoldClock = 0;
                stayPutActive = false; awayMode = false; resumeHoldClock = 0; loafCooldown = 60;
                dragEnabled = true; circleEnabled = true; maxSpeedBase = 1100;
                if (yarnMode) ExitYarnMode(false);
                posX = 960; posY = 470; velX = 0; velY = 0; heading = 0; SetClip("idle"); clipClock = 0;
                return null;
            });
            Thread.Sleep(200);

            // Place initial yarn ball on the left at (560, 500) via real Ctrl+Shift+click
            Native.POINT cp; Native.GetCursorPos(out cp);
            RealOsMoveSmooth(cp.X, cp.Y, 560, 500, 25, 10);
            RealOsKey(0x11, true); RealOsKey(0x10, true); Thread.Sleep(60);
            RealOsMouseFlag(0x0002); Thread.Sleep(35); RealOsMouseFlag(0x0004); Thread.Sleep(40);
            RealOsKey(0x10, false); RealOsKey(0x11, false);
            DateTime t0 = DateTime.Now;
            while ((DateTime.Now - t0).TotalSeconds < 8.0)
            {
                double[] s0 = UiState();
                if (s0[2] > 0.5 && s0[3] > 0.5) break;
                Thread.Sleep(80);
            }
            Thread.Sleep(300);
            List<Bitmap> imgs = new List<Bitmap>();
            SaveChaseTile(lines, "baseline", 0, imgs, lines);
            SaveChaseTile(lines, "baseline", 0.2, imgs, lines);
            // pad sheet 1 slots with two idle snapshots? Save first 2 as standalone mini-sheet of 2
            using (Bitmap single = new Bitmap(600, 344))
            using (Graphics g = Graphics.FromImage(single))
            {
                g.Clear(Color.White);
                g.DrawImage(imgs[0], 0, 0); g.DrawImage(imgs[1], 300, 0);
                single.Save(Path.Combine(dir, "chase_0_baseline_settled_left.png"), ImageFormat.Png);
            }
            foreach (Bitmap b2 in imgs) b2.Dispose();
            imgs.Clear();

            // Helper to grab yarn ball at its current screen pos
            Func<bool> grabBall = delegate
            {
                for (int attempt = 0; attempt < 5; attempt++)
                {
                    double[] s0 = UiState();
                    if (s0[12] > 0.5) return true;
                    // Track live ball position until cursor is close (<9px) to current visual center
                    Native.POINT cc; Native.GetCursorPos(out cc);
                    for (int k = 0; k < 30; k++)
                    {
                        double[] sk = UiState();
                        if (sk[12] > 0.5) return true;
                        double txB = sk[25], tyB = sk[26];
                        double ddx = txB - cc.X, ddy = tyB - cc.Y;
                        double dd = Math.Sqrt(ddx * ddx + ddy * ddy);
                        if (dd <= 8.0) break;
                        int stepX = cc.X + (int)Math.Round(ddx * 0.45);
                        int stepY = cc.Y + (int)Math.Round(ddy * 0.45);
                        Native.SetCursorPos(stepX, stepY);
                        cc.X = stepX; cc.Y = stepY;
                        Thread.Sleep(18);
                    }
                    double[] sp = UiState();
                    RealOsMouseFlag(0x0002);
                    for (int w = 0; w < 6; w++)
                    {
                        Thread.Sleep(18);
                        double[] sc = UiState();
                        if (sc[12] > 0.5) return true;
                    }
                    // Failed to grab (ball rolled away in ~0.25s): release and retry
                    RealOsMouseFlag(0x0004);
                    Thread.Sleep(70);
                }
                double[] sf = UiState();
                lines.Add("grabFail last ballVis=(" + sf[25].ToString("F0") + "," + sf[26].ToString("F0") + ") curClip=" + UiClip());
                return sf[12] > 0.5;
            };

            // Scene 1: drag ball RIGHT from x~560 to x~1380 over 2.4s (16 samples)
            bool g1 = grabBall();
            double sxBall1 = UiState()[25], syBall1 = UiState()[26];
            lines.Add("Scene1_grabBallOk=" + g1 + " start=(" + sxBall1.ToString("F0") + "," + syBall1.ToString("F0") + ")");
            DateTime s1t = DateTime.Now;
            int nextSample = 0;
            while (nextSample < 16)
            {
                double u = (DateTime.Now - s1t).TotalSeconds / 2.4;
                if (u > 1.0) u = 1.0;
                RealOsMoveTo((int)Math.Round(sxBall1 + (1380 - sxBall1) * u), (int)Math.Round(syBall1 + (500 - syBall1) * u));
                if ((DateTime.Now - s1t).TotalSeconds >= nextSample * 0.15)
                {
                    SaveChaseTile(lines, "D_RIGHT", (DateTime.Now - s1t).TotalSeconds, imgs, lines);
                    nextSample++;
                }
                Thread.Sleep(15);
            }
            // Finish move & release
            RealOsMoveTo(1380, 500);
            RealOsMouseFlag(0x0004);
            SaveChaseSheet(Path.Combine(dir, "chase_1_drag_right.png"), imgs);

            // Scene 1b: after release on right, sample 16 frames over 3.2s
            DateTime r1t = DateTime.Now;
            for (int k = 0; k < 16; k++)
            {
                SaveChaseTile(lines, "R_REL_R", (DateTime.Now - r1t).TotalSeconds, imgs, lines);
                Thread.Sleep(200);
            }
            SaveChaseSheet(Path.Combine(dir, "chase_2_release_right_settle.png"), imgs);

            // Scene 2: drag ball LEFT from current (~1380) to 560 over 2.4s
            bool g2 = grabBall();
            lines.Add("Scene2_grabBallOk=" + g2);
            double sxBall = UiState()[25], syBall0 = UiState()[26];
            DateTime s2t = DateTime.Now;
            int nextS2 = 0;
            while (nextS2 < 16)
            {
                double u = (DateTime.Now - s2t).TotalSeconds / 2.4;
                if (u > 1.0) u = 1.0;
                int targetX = (int)Math.Round(sxBall + (560 - sxBall) * u);
                int targetY = (int)Math.Round(syBall0 + (500 - syBall0) * u);
                RealOsMoveTo(targetX, targetY);
                if ((DateTime.Now - s2t).TotalSeconds >= nextS2 * 0.15)
                {
                    SaveChaseTile(lines, "D_LEFT", (DateTime.Now - s2t).TotalSeconds, imgs, lines);
                    nextS2++;
                }
                Thread.Sleep(15);
            }
            RealOsMoveTo(560, 500);
            RealOsMouseFlag(0x0004);
            SaveChaseSheet(Path.Combine(dir, "chase_3_drag_left.png"), imgs);

            // Scene 2b: after release on left, 16 frames over 3.2s
            DateTime r2t = DateTime.Now;
            for (int k = 0; k < 16; k++)
            {
                SaveChaseTile(lines, "R_REL_L", (DateTime.Now - r2t).TotalSeconds, imgs, lines);
                Thread.Sleep(200);
            }
            SaveChaseSheet(Path.Combine(dir, "chase_4_release_left_settle.png"), imgs);

            // Scene 3: vertical drag - grab ball then drag UP to y=240 (16 samples), release, settle, then drag DOWN to y=680
            bool g3 = grabBall();
            lines.Add("Scene3_grabBallOk=" + g3);
            double sxBall3 = UiState()[25], syStart = UiState()[26];
            DateTime s3t = DateTime.Now; int nextS3 = 0;
            while (nextS3 < 10)
            {
                double u = Math.Min(1.0, (DateTime.Now - s3t).TotalSeconds / 1.4);
                RealOsMoveTo((int)Math.Round(sxBall3 + (560 - sxBall3) * u), (int)Math.Round(syStart + (250 - syStart) * u));
                if ((DateTime.Now - s3t).TotalSeconds >= nextS3 * 0.13)
                { SaveChaseTile(lines, "D_UP", (DateTime.Now - s3t).TotalSeconds, imgs, lines); nextS3++; }
                Thread.Sleep(15);
            }
            RealOsMoveTo(560, 250); RealOsMouseFlag(0x0004);
            DateTime r3t = DateTime.Now; int r3c = 0;
            while (r3c < 6)
            {
                if ((DateTime.Now - r3t).TotalSeconds >= r3c * 0.35)
                { SaveChaseTile(lines, "REL_UP", (DateTime.Now - r3t).TotalSeconds, imgs, lines); r3c++; }
                Thread.Sleep(20);
            }
            Thread.Sleep(1800);
            SaveChaseSheet(Path.Combine(dir, "chase_5_vertical_drag.png"), imgs);

            bool g4 = grabBall();
            lines.Add("Scene4_grabBallOk=" + g4);
            double syB = UiState()[26];
            DateTime s4t = DateTime.Now; int s4c = 0;
            while (s4c < 12)
            {
                double u = Math.Min(1.0, (DateTime.Now - s4t).TotalSeconds / 1.8);
                RealOsMoveTo(560, (int)Math.Round(syB + (720 - syB) * u));
                if ((DateTime.Now - s4t).TotalSeconds >= s4c * 0.15)
                { SaveChaseTile(lines, "D_DOWN", (DateTime.Now - s4t).TotalSeconds, imgs, lines); s4c++; }
                Thread.Sleep(15);
            }
            RealOsMoveTo(560, 720); RealOsMouseFlag(0x0004);
            DateTime r4t = DateTime.Now; int r4c = 0;
            while (r4c < 4)
            {
                if ((DateTime.Now - r4t).TotalSeconds >= r4c * 0.6)
                { SaveChaseTile(lines, "REL_DOWN", (DateTime.Now - r4t).TotalSeconds, imgs, lines); r4c++; }
                Thread.Sleep(20);
            }
            SaveChaseSheet(Path.Combine(dir, "chase_6_drag_down.png"), imgs);

            File.WriteAllLines(Path.Combine(dir, "chase_log.txt"), lines.ToArray(), System.Text.Encoding.UTF8);
        }
        catch (Exception ex)
        {
            lines.Add("EXCEPTION=" + ex.ToString());
            File.WriteAllLines(Path.Combine(dir, "chase_log.txt"), lines.ToArray(), System.Text.Encoding.UTF8);
        }
        finally
        {
            try { RealOsMouseFlag(0x0004); RealOsKey(0x10, false); RealOsKey(0x11, false); } catch { }
            try
            {
                UiCall(delegate
                {
                    try { if (dragging || dragPending) CancelDragState(); } catch { }
                    try { if (yarnMode) ExitYarnMode(false); } catch { }
                    try { RestoreCursorModeNow(); } catch { }
                    try { if (cursors != null && cursors.DotApplied) cursors.RestoreOriginal(); } catch { }
                    return null;
                });
            }
            catch { }
            try { Native.SetCursorPos(origCursor.X, origCursor.Y); } catch { }
            File.WriteAllLines(Path.Combine(dir, "chase_log.txt"), lines.ToArray(), System.Text.Encoding.UTF8);
            Thread.Sleep(300);
            Environment.Exit(0);
        }
    }

    private double grabBallXLast() { return UiState()[8]; }

    private void CaptureScreenCrop(int cx, int cy, int w, int h, string path)
    {
        try
        {
            using (Bitmap b = new Bitmap(w, h))
            {
                using (Graphics g = Graphics.FromImage(b))
                    g.CopyFromScreen(cx - w / 2, cy - h / 2, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
                b.Save(path, ImageFormat.Png);
            }
        }
        catch { }
    }

    private void SaveAnnotatedCursorCrop(string srcPath, string outPath, int cropLeft, int cropTop, int w, int h, int mx, int my, int hx, int hy)
    {
        try
        {
            using (Bitmap src = new Bitmap(srcPath))
            using (Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(dst))
            {
                g.DrawImageUnscaled(src, 0, 0);
                int lx = mx - cropLeft, ly = my - cropTop;
                using (Pen cursorPen = new Pen(Color.FromArgb(235, 210, 0, 120), 2f))
                {
                    // Magenta ring + crosshair = actual cursor position (hardware cursor itself is not captured by CopyFromScreen)
                    g.DrawEllipse(cursorPen, lx - 7, ly - 7, 14, 14);
                    g.DrawLine(cursorPen, lx - 14, ly, lx - 8, ly); g.DrawLine(cursorPen, lx + 8, ly, lx + 14, ly);
                    g.DrawLine(cursorPen, lx, ly - 14, lx, ly - 8); g.DrawLine(cursorPen, lx, ly + 8, lx, ly + 14);
                }
                if (hx >= 0)
                {
                    int rx = hx - cropLeft, ry = hy - cropTop;
                    using (Pen headPen = new Pen(Color.FromArgb(230, 20, 170, 60), 2f))
                    {
                        g.DrawLine(headPen, rx - 8, ry, rx + 8, ry);
                        g.DrawLine(headPen, rx, ry - 8, rx, ry + 8);
                    }
                }
                dst.Save(outPath, ImageFormat.Png);
            }
        }
        catch { }
    }

    private bool SummonYarnAndWaitSettled(int bx, int by, int timeoutMs)
    {
        win.Invoke(new Action(delegate
        {
            dragEnabled = true; dragHintCursor = true; circleEnabled = true;
            if (dragging || dragPending) CancelDragState();
            if (yarnMode) ExitYarnMode(false);
            SetClip("idle"); clipClock = 0; resumeHoldClock = 0;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            SetTestCursor((int)(wa.Left + 45), (int)(wa.Top + 45));
        }));
        Thread.Sleep(120);
        CallFakeHotkeyDown(bx, by, true);
        CallFakeHotkeyDown(bx, by, false);
        int waited = 0;
        while (waited < timeoutMs)
        {
            Thread.Sleep(120); waited += 120;
            bool ok = false;
            win.Invoke(new Action(delegate { ok = yarnMode && yarnSettled; }));
            if (ok) { Thread.Sleep(250); return true; }
        }
        return false;
    }

    private void RunDragAutoTest(string dir)
    {
        bool allOk = false;
        string summaryPath = Path.Combine(dir, "drag_summary.txt");
        byte[] origSettings = null;
        Native.POINT origCursor; Native.GetCursorPos(out origCursor);
        try
        {
            Directory.CreateDirectory(dir);
            origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            Thread.Sleep(1000);
            vmCursorX = origCursor.X; vmCursorY = origCursor.Y;
            testVirtualMouse = true; origAutoTestIsolate = true;

            bool followNoDrag = false, followPassThrough = false, followHintHidden = false;
            bool headPointsAllOk = false, ringNearBallHeadOk = false, bodyExcludedOk = false, multiPoseSheetOk = false;
            bool hitHeadOk = false, headHoverOk = false, hintBadgeOk = false, hintMatchesHitOk = false;
            bool hoverFreezePosOk = false, hoverPauseSwatOk = false, instantClickNoHoverCacheOk = false, liftByMoveOk = false;
            bool holdStillLiftsOk = false, headLockUnderCursorOk = false, downSwallowed = false, releasedOk = false;
            bool tapDownSwallowed = false, tapMeowOk = false, tapStaysInYarnOk = false, tapNotDraggingOk = false;
            bool ballPriorityOk = false, releaseMode2Ok = false, badgePreviewsOk = false;
            bool secondaryHitOk = false, secondaryDragOk = false, toggleOffPassthrough = false;
            double movedDist = 0, headLockMaxErr = 0, hoverDriftPx = 0;
            int pointsChecked = 0, pointsMissed = 0, ringDirsPass = 0;

            // 0) Badge icon previews at 6x for visual QA
            try
            {
                HandHintOverlay.RenderBadgePreview(1, Path.Combine(dir, "badge_open_6x.png"));
                HandHintOverlay.RenderBadgePreview(2, Path.Combine(dir, "badge_fist_6x.png"));
                badgePreviewsOk = File.Exists(Path.Combine(dir, "badge_open_6x.png")) && File.Exists(Path.Combine(dir, "badge_fist_6x.png"));
            }
            catch { badgePreviewsOk = false; }

            // 1) Normal cursor-follow mode: NEVER triggers head grab or hint, clicks pass through
            win.Invoke(new Action(delegate
            {
                dragEnabled = true; dragHintCursor = true; dragReleaseMode = 0; dragHoldSec = 1.2;
                circleEnabled = true; awayMode = false; stayPutActive = false; resumeHoldClock = 0;
                if (yarnMode) ExitYarnMode(false);
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                posX = wa.Left + wa.Width * 0.42; posY = wa.Top + wa.Height * 0.5;
                velX = 0; velY = 0; heading = 0.4;
                SetClip("idle"); clipClock = 0;
            }));
            Thread.Sleep(350);
            TrackHeadCursor(8, 50);
            win.Invoke(new Action(delegate
            {
                Native.POINT mp; mp = GetEffectiveCursorPos();
                followNoDrag = (!headHoverActive && !HitCatHead(mp.X, mp.Y) && !dragging && !dragPending);
                followHintHidden = (handOverlay == null || !handOverlay.BadgeVisible);
            }));
            int fmx = 0, fmy = 0;
            origCursor = GetEffectiveCursorPos(); fmx = origCursor.X; fmy = origCursor.Y;
            testHoldDragButton = true;
            long fdRet = CallFakeMouse(Native.WM_LBUTTONDOWN, fmx, fmy).ToInt64();
            SetTestCursor(fmx + 180, fmy - 30);
            Thread.Sleep(110);
            win.Invoke(new Action(delegate { followPassThrough = (fdRet == 0 && !dragging && !dragPending && !swallowDragLeftUp); }));
            CallFakeMouse(Native.WM_LBUTTONUP, fmx + 180, fmy - 30);
            testHoldDragButton = false;
            Thread.Sleep(150);

            // 2) Summon yarn ball, wait for cat settled in yarn corner
            Rectangle waMain = Screen.PrimaryScreen.WorkingArea;
            int bx = (int)(waMain.Left + waMain.Width * 0.58), by = (int)(waMain.Top + waMain.Height * 0.54);
            bool yarnReady = SummonYarnAndWaitSettled(bx, by, 6000);
            Log("DragTest yarnReady=" + yarnReady);

            // 3) Multi-direction head coverage (ears / crown / cheeks) + 56px halo removal + body exclusion
            bool sheetLocal = false;
            win.Invoke(new Action(delegate
            {
                // Render exact production ellipses over sprites into a QA sheet (all major poses incl. bubble clips)
                string[] specClips = { "sit", "sit", "sit", "sit", "idle", "idle", "idle", "idle", "walk", "walk", "walk", "walk", "meow", "sleep", "loading", "pounce" };
                int[] specDirs = { 0, 2, 4, 6, 0, 2, 4, 6, 0, 2, 4, 6, 4, 4, 4, 2 };
                int[] specIdxs = { 0, 0, 0, 0, 0, 0, 0, 0, 3, 3, 3, 3, 4, 5, 8, 10 };
                int tw = 380, th = 446, cols = 4;
                using (Bitmap sheet = new Bitmap(tw * cols, th * 4, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                {
                    g.Clear(Color.FromArgb(218, 224, 232));
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    using (Font fnt = new Font("Microsoft YaHei", 10f, FontStyle.Bold))
                    using (SolidBrush tb = new SolidBrush(Color.White))
                    using (SolidBrush bg2 = new SolidBrush(Color.FromArgb(30, 34, 40)))
                    using (Pen ep = new Pen(Color.FromArgb(0, 195, 70), 3f))
                    using (SolidBrush dotB = new SolidBrush(Color.FromArgb(255, 110, 0)))
                    {
                        for (int i = 0; i < specClips.Length; i++)
                        {
                            string cl = specClips[i];
                            ClipDef cd = Clips.All[cl];
                            int d8v = specDirs[i];
                            int nd = cd.NDirs == 4 ? (d8v & ~1) : d8v;
                            int fidx = Math.Min(cd.Count - 1, specIdxs[i]);
                            EnsureVisualBoxExact(cl, nd, fidx);
                            double cx, cy, rx, ry;
                            GetVisualBoxCached(cl, nd, fidx, out cx, out cy, out rx, out ry);
                            Bitmap[] arr = GetClipFrames(cl, nd);
                            Bitmap sp = (arr != null && fidx < arr.Length) ? arr[fidx] : null;
                            if (sp == null) { sheetLocal = false; return; }
                            if (i == 0) sheetLocal = true;
                            int ox = (i % cols) * tw, oy = (i / cols) * th;
                            g.FillRectangle(bg2, ox, oy, tw, 32);
                            g.DrawString(cl + " d=" + nd + " f=" + fidx + " r=(" + ((int)Math.Round(rx)) + "," + ((int)Math.Round(ry)) + ")", fnt, tb, ox + 8, oy + 7);
                            RectangleF destR = new RectangleF(ox, oy + 32, tw, tw);
                            g.DrawImage(sp, destR, new Rectangle(35, 40, 230, 230), GraphicsUnit.Pixel);
                            float scale = tw / 230f;
                            float ecx = (float)((cx - 35) * scale) + ox, ecy = (float)((cy - 40) * scale) + oy + 32;
                            float erx = (float)(rx * scale), ery = (float)(ry * scale);
                            g.DrawEllipse(ep, ecx - erx, ecy - ery, erx * 2, ery * 2);
                            double[,] offs = { { 0, 0 }, { 0, -0.55 }, { -0.58, -0.15 }, { 0.58, -0.15 }, { -0.5, -0.65 }, { 0.5, -0.65 }, { 0, -0.85 } };
                            for (int k = 0; k < 7; k++)
                            {
                                float pxp = (float)(ecx + offs[k, 0] * erx), pyp = (float)(ecy + offs[k, 1] * ery);
                                g.FillEllipse(dotB, pxp - 3, pyp - 3, 6, 6);
                            }
                        }
                    }
                    sheet.Save(Path.Combine(dir, "headbox_sprites_sheet.png"), ImageFormat.Png);
                }
            }));
            multiPoseSheetOk = sheetLocal;
            pointsChecked = 0; pointsMissed = 0; ringDirsPass = 0; bool bodyAllClear = true;
            int ringSweepMiss = 0, outerFalseHit = 0, annTotal = 0;
            double[] heads2 = { 0.0, 0.785398, 1.5708, 2.35619, 3.14159, -2.35619, -1.5708, -0.785398 };
            double[,] offs9b = { { 0, 0 }, { 0, -0.55 }, { -0.58, -0.15 }, { 0.58, -0.15 }, { -0.5, -0.65 }, { 0.5, -0.65 }, { 0, -0.85 }, { -0.35, 0.35 }, { 0.35, 0.35 } };
            foreach (double hT in heads2)
            {
                win.Invoke(new Action(delegate
                {
                    SetClip("sit"); heading = hT; clipClock = 0; velX = 0; velY = 0; yarnPlayTimer = 0;
                    resumeHoldClock = 0;
                }));
                // Park real cursor on head so headHoverActive freezes cat in that pose for this sampling
                TrackHeadCursor(3, 40);
                Thread.Sleep(120);
                win.Invoke(new Action(delegate
                {
                    WarmHeadBoxCacheForCurrentFrame();
                    double vcx, vcy, vrx, vry;
                    GetCurrentVisualHeadBox(out vcx, out vcy, out vrx, out vry);
                    double scx = lastRenderWinX + vcx * s, scy = lastRenderWinY + vcy * s;
                    double rrx = vrx * s, rry = vry * s;
                    for (int k = 0; k < 9; k++)
                    {
                        double px = scx + offs9b[k, 0] * rrx, py = scy + offs9b[k, 1] * rry;
                        if (HitYarnBall(px, py)) continue;
                        pointsChecked++;
                        if (!HitCatHead(px, py)) pointsMissed++;
                    }
                    // Dense grid sweep over ellipse bounding box:
                    // (a) inner core (norm^2 <= 0.85) & outside yarn ball must ALL be grabbable (any old 56px halo would fail here!)
                    // (b) clearly outside ellipse (norm^2 >= 1.25) must ALL be non-grabbable
                    // Deterministic close-proximity geometry: place ball center 46*s below visual head center
                    // so the 32.5..55.5px band around the ball densely intersects the head ellipse.
                    double origHx = yarnHomeX, origHy = yarnHomeY;
                    yarnHomeX = scx;
                    yarnHomeY = (scy + 46.0 * s) + ballH + (20 * s) * 0.92;
                    double bycX = YarnBallScreenX(), bycY = YarnBallScreenY();
                    int annCountThisDir = 0, annMissThisDir = 0;
                    for (double gx0 = -rrx; gx0 <= rrx; gx0 += 4.0)
                    {
                        for (double gy0 = -rry; gy0 <= rry; gy0 += 4.0)
                        {
                            double px = scx + gx0, py = scy + gy0;
                            double n2 = (gx0 * gx0) / (rrx * rrx) + (gy0 * gy0) / (rry * rry);
                            if (n2 <= 0.85)
                            {
                                if (HitYarnBall(px, py)) continue;
                                double bdx = px - bycX, bdy = py - bycY;
                                double bd2 = Math.Sqrt(bdx * bdx + bdy * bdy) / s;
                                if (bd2 > 32.5 && bd2 < 55.5) { annCountThisDir++; }
                                if (!HitCatHead(px, py))
                                {
                                    if (bd2 > 32.5 && bd2 < 55.5) annMissThisDir++;
                                    ringSweepMiss++;
                                }
                            }
                            else if (n2 >= 1.25)
                            {
                                if (HitCatHead(px, py)) outerFalseHit++;
                            }
                        }
                    }
                    annTotal += annCountThisDir;
                    if (annCountThisDir >= 1 && annMissThisDir == 0) ringDirsPass++;
                    yarnHomeX = origHx; yarnHomeY = origHy;
                    if (HitCatHead(scx, scy + 118 * s)) bodyAllClear = false;
                }));
            }
            headPointsAllOk = (pointsMissed == 0 && pointsChecked >= 20);
            bodyExcludedOk = bodyAllClear;
            ringNearBallHeadOk = (ringSweepMiss == 0 && outerFalseHit == 0 && annTotal >= 3);
            Log(string.Format("GridSweep annDirsPass={0} annTotal={1} innerMiss={2} outerFalseHit={3}", ringDirsPass, annTotal, ringSweepMiss, outerFalseHit));
            Log(string.Format("HeadCoverage points={0} missed={1} ringDirsPass={2} bodyClear={3} sheetOk={4}", pointsChecked, pointsMissed, ringDirsPass, bodyExcludedOk, multiPoseSheetOk));

            // 4) Hover head: badge visible beside cursor, cat position frozen, yarn swat paused; body hover -> badge hidden
            TrackHeadCursor(10, 50);
            double hpx0 = 0, hpy0 = 0; int swat0 = 0;
            win.Invoke(new Action(delegate
            {
                double sx, sy; GetHeadScreenCenter(out sx, out sy);
                SetTestCursor((int)Math.Round(sx), (int)Math.Round(sy));
            }));
            Thread.Sleep(120);
            win.Invoke(new Action(delegate { hpx0 = posX; hpy0 = posY; swat0 = dbgSwatCount; }));
            Thread.Sleep(900);
            win.Invoke(new Action(delegate
            {
                Native.POINT mp; mp = GetEffectiveCursorPos();
                hoverDriftPx = Math.Sqrt(Math.Pow(posX - hpx0, 2) + Math.Pow(posY - hpy0, 2));
                hitHeadOk = HitCatHead(mp.X, mp.Y);
                headHoverOk = headHoverActive;
                hintBadgeOk = (handOverlay != null && handOverlay.BadgeVisible);
                hoverFreezePosOk = (hoverDriftPx < 2.0);
                hoverPauseSwatOk = (dbgSwatCount == swat0);
            }));
            origCursor = GetEffectiveCursorPos();
            int cmx = origCursor.X, cmy = origCursor.Y;
            string hovPath = Path.Combine(dir, "drag_hover_hand_hint_screen.png");
            CaptureScreenCrop(cmx + 50, cmy, 380, 300, hovPath);
            SaveAnnotatedCursorCrop(hovPath, Path.Combine(dir, "drag_hover_hand_hint_annotated.png"), cmx + 50 - 190, cmy - 150, 380, 300, cmx, cmy, cmx, cmy);
            // Move cursor to neck/body far below head: icon must disappear there (no misleading icon on non-grabbable spot)
            win.Invoke(new Action(delegate { SetTestCursor(cmx, cmy + (int)Math.Round(95 * s)); }));
            Thread.Sleep(140);
            win.Invoke(new Action(delegate
            {
                Native.POINT mp; mp = GetEffectiveCursorPos();
                hintMatchesHitOk = (!HitCatHead(mp.X, mp.Y) && (handOverlay == null || !handOverlay.BadgeVisible));
            }));

            // 5) Instant click with stale headHoverActive=false (cursor jumps onto ear-top and clicks within 1ms, no pre-hover)
            int earTx = 0, earTy = 0;
            win.Invoke(new Action(delegate
            {
                double vcx, vcy, vrx, vry; GetCurrentVisualHeadBox(out vcx, out vcy, out vrx, out vry);
                double scx = lastRenderWinX + vcx * s, scy = lastRenderWinY + vcy * s;
                double ex0 = scx - vrx * 0.42 * s, ey0 = scy - vry * 0.62 * s; // left-upper head/ear area
                if (HitYarnBall(ex0, ey0)) { ex0 = scx + vrx * 0.42 * s; }
                earTx = (int)Math.Round(ex0); earTy = (int)Math.Round(ey0);
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                SetTestCursor((int)(wa.Left + 50), (int)(wa.Top + 50));
            }));
            Thread.Sleep(150); // let headHoverActive settle to false
            SetTestCursor(earTx, earTy); // jump onto head and immediately click BEFORE next Tick refresh
            testHoldDragButton = true;
            long instDown = CallFakeMouse(Native.WM_LBUTTONDOWN, earTx, earTy).ToInt64();
            bool pendAfterInst = false;
            win.Invoke(new Action(delegate { pendAfterInst = (dragPending || dragging) && swallowDragLeftUp; }));
            instantClickNoHoverCacheOk = (instDown == 1 && pendAfterInst);
            double sxL0 = 0, syL0 = 0;
            win.Invoke(new Action(delegate { sxL0 = posX; syL0 = posY; }));
            for (int st = 1; st <= 10; st++)
            {
                SetTestCursor(earTx + st * 26, earTy - st * 10);
                Thread.Sleep(28);
            }
            Thread.Sleep(120);
            win.Invoke(new Action(delegate
            {
                movedDist = Math.Sqrt(Math.Pow(posX - sxL0, 2) + Math.Pow(posY - syL0, 2));
                liftByMoveOk = (dragging && curClip == "drag");
                downSwallowed = (instDown == 1);
            }));
            // Steady-state head-under-cursor lock accuracy across moving positions
            bool lockOk = true;
            int[,] ptsMove = { { earTx + 320, earTy - 80 }, { earTx + 230, earTy + 20 }, { earTx + 110, earTy - 60 } };
            for (int pi = 0; pi < ptsMove.GetLength(0); pi++)
            {
                SetTestCursor(ptsMove[pi, 0], ptsMove[pi, 1]);
                Thread.Sleep(240);
                win.Invoke(new Action(delegate
                {
                    Native.POINT mpNow; mpNow = GetEffectiveCursorPos();
                    double hsx, hsy; GetDrawnVisualHeadScreenPos(out hsx, out hsy);
                    double exWant = mpNow.X + dragGrabRelVX, eyWant = mpNow.Y + dragGrabRelVY;
                    double err = Math.Sqrt(Math.Pow(hsx - exWant, 2) + Math.Pow(hsy - eyWant, 2));
                    if (err > headLockMaxErr) headLockMaxErr = err;
                    if (err > 6.0) lockOk = false;
                }));
            }
            headLockUnderCursorOk = lockOk;
            // Screenshot while cursor holds still (cat hanging under cursor, amber fist icon next to cursor)
            origCursor = GetEffectiveCursorPos();
            int dmx = origCursor.X, dmy = origCursor.Y;
            int headMarkX = -1, headMarkY = -1;
            win.Invoke(new Action(delegate
            {
                double hsx, hsy; GetDrawnVisualHeadScreenPos(out hsx, out hsy);
                headMarkX = (int)Math.Round(hsx); headMarkY = (int)Math.Round(hsy);
            }));
            string liftPath = Path.Combine(dir, "drag_lifted.png");
            CaptureScreenCrop(dmx, dmy + 25, 520, 420, liftPath);
            SaveAnnotatedCursorCrop(liftPath, Path.Combine(dir, "drag_lifted_annotated.png"), dmx - 260, dmy + 25 - 210, 520, 420, dmx, dmy, headMarkX, headMarkY);
            CallFakeMouse(Native.WM_LBUTTONUP, dmx, dmy);
            testHoldDragButton = false;
            Thread.Sleep(150);
            win.Invoke(new Action(delegate { releasedOk = (!dragging && !dragPending); }));

            // 6) Hold-still without moving lifts within ~110ms + releaseMode=2 stay-put check
            bx = (int)(waMain.Left + waMain.Width * 0.56); by = (int)(waMain.Top + waMain.Height * 0.56);
            SummonYarnAndWaitSettled(bx, by, 6000);
            TrackHeadCursor(8, 50);
            int hsMx = 0, hsMy = 0;
            win.Invoke(new Action(delegate
            {
                double sx, sy; GetHeadScreenCenter(out sx, out sy);
                hsMx = (int)Math.Round(sx); hsMy = (int)Math.Round(sy);
                SetTestCursor(hsMx, hsMy);
                dragReleaseMode = 2;
            }));
            Thread.Sleep(130);
            testHoldDragButton = true;
            CallFakeMouse(Native.WM_LBUTTONDOWN, hsMx, hsMy);
            Thread.Sleep(210); // no cursor movement at all
            win.Invoke(new Action(delegate { holdStillLiftsOk = (dragging && curClip == "drag"); }));
            // Move small distance to verify stays in drag and stays put after release
            SetTestCursor(hsMx + 40, hsMy - 20);
            Thread.Sleep(120);
            CallFakeMouse(Native.WM_LBUTTONUP, hsMx + 40, hsMy - 20);
            testHoldDragButton = false;
            Thread.Sleep(160);
            win.Invoke(new Action(delegate { releaseMode2Ok = (!dragging && stayPutActive); dragReleaseMode = 0; stayPutActive = false; }));

            // 7) Quick tap on head (press <110ms, no movement) -> swallowed pair, meow response, STAYS in yarnMode, NOT lifted
            SummonYarnAndWaitSettled(bx, by, 6000);
            TrackHeadCursor(8, 45);
            int tapX = 0, tapY = 0;
            win.Invoke(new Action(delegate
            {
                double sx, sy; GetHeadScreenCenter(out sx, out sy);
                tapX = (int)Math.Round(sx); tapY = (int)Math.Round(sy);
                SetTestCursor(tapX, tapY);
            }));
            Thread.Sleep(130);
            testHoldDragButton = true;
            long tapDn = CallFakeMouse(Native.WM_LBUTTONDOWN, tapX, tapY).ToInt64();
            Thread.Sleep(45);
            bool notLiftDuringTap = false;
            win.Invoke(new Action(delegate { notLiftDuringTap = (!dragging); }));
            long tapUp = CallFakeMouse(Native.WM_LBUTTONUP, tapX, tapY).ToInt64();
            testHoldDragButton = false;
            Thread.Sleep(120);
            tapDownSwallowed = (tapDn == 1 && tapUp == 1);
            tapNotDraggingOk = notLiftDuringTap;
            win.Invoke(new Action(delegate { tapMeowOk = (curClip == "meow"); }));
            Thread.Sleep(1300);
            win.Invoke(new Action(delegate { tapStaysInYarnOk = (yarnMode && !dragging && !stayPutActive); }));
            Log(string.Format("TapDiag down={0} up={1} meowClip={2} staysYarn={3}", tapDn, tapUp, curClip, yarnMode));

            // 8) Yarn ball itself keeps priority (point on ball -> not head grab, down/up operates ball & recalls)
            win.Invoke(new Action(delegate
            {
                int bxs = (int)Math.Round(YarnBallScreenX()), bys = (int)Math.Round(YarnBallScreenY());
                SetTestCursor(bxs, bys);
            }));
            Thread.Sleep(90);
            win.Invoke(new Action(delegate
            {
                int bxs = (int)Math.Round(YarnBallScreenX()), bys = (int)Math.Round(YarnBallScreenY());
                bool hitHeadOnBall = HitCatHead(bxs, bys);
                long bd = CallFakeMouse(Native.WM_LBUTTONDOWN, bxs, bys).ToInt64();
                bool ballHeldState = (yarnBallHeld && !dragPending && !dragging);
                long bu = CallFakeMouse(Native.WM_LBUTTONUP, bxs, bys).ToInt64();
                ballPriorityOk = (!hitHeadOnBall && bd == 1 && bu == 1 && ballHeldState);
            }));
            Thread.Sleep(1450);
            win.Invoke(new Action(delegate { if (yarnMode) ExitYarnMode(false); }));

            // 9) Secondary monitor (if present)
            if (Screen.AllScreens.Length > 1)
            {
                Rectangle wa2 = Screen.AllScreens[1].WorkingArea;
                int sBx = wa2.Left + (int)(wa2.Width * 0.55), sBy = wa2.Top + (int)(wa2.Height * 0.55);
                win.Invoke(new Action(delegate
                {
                    dragReleaseMode = 0; dragHoldSec = 1.2;
                    SetClip("idle"); clipClock = 0; resumeHoldClock = 0;
                }));
                SummonYarnAndWaitSettled(sBx, sBy, 12000);
                TrackHeadCursor(10, 50);
                int shx = 0, shy = 0;
                win.Invoke(new Action(delegate
                {
                    double sx, sy; GetHeadScreenCenter(out sx, out sy);
                    shx = (int)Math.Round(sx); shy = (int)Math.Round(sy);
                    SetTestCursor(shx, shy);
                }));
                Thread.Sleep(90);
                win.Invoke(new Action(delegate { secondaryHitOk = (shx > wa2.Left && HitCatHead(shx, shy) && headHoverActive); }));
                string sHov = Path.Combine(dir, "drag_secondary_hover.png");
                CaptureScreenCrop(shx + 40, shy + 40, 360, 300, sHov);

                win.Invoke(new Action(delegate { testHoldDragButton = true; }));
                CallFakeMouse(Native.WM_LBUTTONDOWN, shx, shy);
                for (int st = 1; st <= 8; st++)
                {
                    SetTestCursor(shx - st * 20, shy + st * 8);
                    Thread.Sleep(30);
                }
                Thread.Sleep(90);
                win.Invoke(new Action(delegate { secondaryDragOk = (dragging && curClip == "drag"); }));
                string sDr = Path.Combine(dir, "drag_secondary_monitor.png");
                CaptureScreenCrop(shx - 80, shy + 30, 420, 340, sDr);
                CallFakeMouse(Native.WM_LBUTTONUP, shx - 160, shy + 64);
                testHoldDragButton = false;
                Thread.Sleep(150);
            }
            else { secondaryHitOk = true; secondaryDragOk = true; }

            // 10) Toggle dragEnabled off -> passthrough even in yarnMode
            win.Invoke(new Action(delegate
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                if (!yarnMode)
                {
                    SetTestCursor(wa.Left + 40, wa.Top + 40);
                }
            }));
            if (!yarnMode) SummonYarnAndWaitSettled((int)(waMain.Left + waMain.Width * 0.5), (int)(waMain.Top + waMain.Height * 0.55), 6000);
            win.Invoke(new Action(delegate { dragEnabled = false; resumeHoldClock = 0; SetClip("sit"); }));
            Thread.Sleep(180);
            win.Invoke(new Action(delegate
            {
                double sx, sy; GetHeadScreenCenter(out sx, out sy);
                int ox = (int)Math.Round(sx), oy = (int)Math.Round(sy);
                SetTestCursor(ox, oy);
            }));
            Thread.Sleep(100);
            win.Invoke(new Action(delegate
            {
                Native.POINT mp; mp = GetEffectiveCursorPos();
                long offDown = CallFakeMouse(Native.WM_LBUTTONDOWN, mp.X, mp.Y).ToInt64();
                long offUp = CallFakeMouse(Native.WM_LBUTTONUP, mp.X, mp.Y).ToInt64();
                toggleOffPassthrough = (offDown == 0 && offUp == 0 && !HitCatHead(mp.X, mp.Y) && !dragging && !dragPending && !headHoverActive);
            }));

            win.Invoke(new Action(delegate
            {
                if (dragging || dragPending) CancelDragState();
                if (yarnMode) ExitYarnMode(false);
                SetTestCursor(origCursor.X, origCursor.Y);
                RestoreCursorModeNow();
                if (cursors != null && cursors.DotApplied) cursors.RestoreOriginal();
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
            }));
            Thread.Sleep(120);

            allOk = followNoDrag && followPassThrough && followHintHidden
                && headPointsAllOk && ringNearBallHeadOk && bodyExcludedOk && multiPoseSheetOk
                && hitHeadOk && headHoverOk && hintBadgeOk && hintMatchesHitOk && hoverFreezePosOk && hoverPauseSwatOk
                && instantClickNoHoverCacheOk && liftByMoveOk && downSwallowed && holdStillLiftsOk && headLockUnderCursorOk && releasedOk
                && tapDownSwallowed && tapMeowOk && tapStaysInYarnOk && tapNotDraggingOk
                && ballPriorityOk && releaseMode2Ok && badgePreviewsOk
                && secondaryHitOk && secondaryDragOk && toggleOffPassthrough;

            string[] lines = {
                "ALL_OK=" + (allOk ? "True" : "False"),
                string.Format("followNoDrag={0} followPassThrough={1} followHintHidden={2}", followNoDrag, followPassThrough, followHintHidden),
                string.Format("headPointsAllOk={0} (checked={1}, missed={2}) ringNearBallHeadOk={3} (annDirs={4}) bodyExcludedOk={5} multiPoseSheetOk={6}", headPointsAllOk, pointsChecked, pointsMissed, ringNearBallHeadOk, ringDirsPass, bodyExcludedOk, multiPoseSheetOk),
                string.Format("hitHead={0} headHover={1} hintBadge={2} hintMatchesHit={3} hoverFreezePos={4} (drift={5:F2}px) hoverPauseSwat={6}", hitHeadOk, headHoverOk, hintBadgeOk, hintMatchesHitOk, hoverFreezePosOk, hoverDriftPx, hoverPauseSwatOk),
                string.Format("instantClickNoHoverCache={0} liftByMove={1} (moved={2:F0}px) holdStillLifts={3} headLockUnderCursor={4} (maxErr={5:F2}px) downSwallow={6} released={7}", instantClickNoHoverCacheOk, liftByMoveOk, movedDist, holdStillLiftsOk, headLockUnderCursorOk, headLockMaxErr, downSwallowed, releasedOk),
                string.Format("tapDownSwallowed={0} tapNotDragging={1} tapMeow={2} tapStaysInYarn={3}", tapDownSwallowed, tapNotDraggingOk, tapMeowOk, tapStaysInYarnOk),
                string.Format("ballPriority={0} releaseMode2={1} badgePreviews={2} secondaryHit={3} secondaryDrag={4} toggleOffPassthrough={5}", ballPriorityOk, releaseMode2Ok, badgePreviewsOk, secondaryHitOk, secondaryDragOk, toggleOffPassthrough)
            };
            File.WriteAllLines(summaryPath, lines);
            Log("DragSummary " + string.Join(" | ", lines));
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(summaryPath, "ALL_OK=False\r\nException=" + ex); } catch { }
            Log("DragTest err " + ex);
            allOk = false;
        }
        finally
        {
            testVirtualMouse = false; origAutoTestIsolate = false;
            try
            {
                win.Invoke(new Action(delegate
                {
                    try { if (dragging || dragPending) CancelDragState(); } catch { }
                    try { if (yarnMode) ExitYarnMode(false); } catch { }
                    try { RestoreCursorModeNow(); } catch { }
                    try { if (cursors != null && cursors.DotApplied) cursors.RestoreOriginal(); } catch { }
                    try { if (origSettings != null && File.Exists(settingsFile)) File.WriteAllBytes(settingsFile, origSettings); } catch { }
                }));
            }
            catch { }
        }
        try { Thread.Sleep(200); } catch { }
        Environment.Exit(allOk ? 0 : 2);
    }

    private void RunSettingsCaptureTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            Thread.Sleep(1500);
            string[,] steps = {
                { "0", "0", "walk", "tab1_speed.png", "", "1" },
                { "1", "1", "", "tab2_look.png", "", "1" },
                { "2", "0", "pawLeft", "tab3_actions.png", "", "1" },
                { "2", "0", "bellyRub", "tab4_fun_actions.png", "", "1" },
                { "3", "2", "", "tab5_yarn.png", "", "1" },
                { "3", "3", "", "tab6_drag.png", "", "1" },
                { "4", "4", "", "tab7_bio_night.png", "23.5", "1" },
                { "4", "4", "", "tab7_bio_meal.png", "12.5", "1" },
                { "4", "4", "", "tab7_bio_classic_meal.png", "12.5", "0" },
                { "4", "4", "", "tab7_bio_classic_night.png", "23.5", "0" }
            };
            for (int i = 0; i < steps.GetLength(0); i++)
            {
                int ti = int.Parse(steps[i, 0]), mm = int.Parse(steps[i, 1]);
                string clip = steps[i, 2], fn = steps[i, 3], simH = steps[i, 4];
                string uiSt = steps[i, 5];
                win.Invoke(new Action(delegate
                {
                    petUiStyle = int.Parse(uiSt);
                    if (simH != "")
                    {
                        bioSimTime = true;
                        bioSimHour = double.Parse(simH, System.Globalization.CultureInfo.InvariantCulture);
                    }
                    else bioSimTime = false;
                    OpenSettingsPanel();
                    settingsFormRef.TopMost = true;
                    settingsFormRef.TestSetView(ti, mm, clip);
                }));
                Thread.Sleep(1200); // allow preview timer to animate & paint
                string path = Path.Combine(dir, fn);
                win.Invoke(new Action(delegate
                {
                    settingsFormRef.Activate();
                    settingsFormRef.Refresh();
                    Application.DoEvents();
                    System.Drawing.Rectangle rect = new System.Drawing.Rectangle(settingsFormRef.Left, settingsFormRef.Top, settingsFormRef.Width, settingsFormRef.Height);
                    using (Bitmap bmp = new Bitmap(rect.Width, rect.Height))
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
                        bmp.Save(path, ImageFormat.Png);
                    }
                }));
            }
            // verify panel's auto-save round-trip with a temporary value, then restore user's exact settings
            bool roundTripOk = false;
            win.Invoke(new Action(delegate
            {
                double orig = maxSpeedBase;
                maxSpeedBase = 1234;
                SaveSettings();
                string content = File.ReadAllText(settingsFile);
                roundTripOk = content.Contains("maxSpeed=1234");
                maxSpeedBase = orig;
            }));
            Thread.Sleep(200);
            win.Invoke(new Action(delegate
            {
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
                SetPetCanvasPx(petCanvasPx);
                ApplyDotStyleToCursor();
                if (dotEnabled) cursors.ApplyDot();
                if (settingsFormRef != null && !settingsFormRef.IsDisposed) { settingsFormRef.TopMost = false; settingsFormRef.Close(); }
            }));
            Log("SettingsCaptureSummary roundTripOk=" + roundTripOk + " files=" + Directory.GetFiles(dir, "*.png").Length);
            Environment.Exit(0);
        }
        catch (Exception ex) { Log("SettingsCapture err " + ex.Message); Environment.Exit(4); }
    }

        private IntPtr CallFakeMouse(uint msg, int x, int y)
    {
        inSyntheticHookCall = true;
        try { return CallFakeMouseInner(msg, x, y); }
        finally { inSyntheticHookCall = false; }
    }

private IntPtr CallFakeMouseInner(uint msg, int x, int y)
    {
        IntPtr buf = Marshal.AllocHGlobal(24);
        try
        {
            for (int i = 0; i < 24; i += 4) Marshal.WriteInt32(buf, i, 0);
            Marshal.WriteInt32(buf, 0, x);
            Marshal.WriteInt32(buf, 4, y);
            return LowLevelMouseCallback(0, (IntPtr)msg, buf);
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    private long CallFakeHotkeyDown(int x, int y, bool down)
    {
        testForceCtrlShift = true;
        try { return CallFakeMouse(down ? Native.WM_LBUTTONDOWN : Native.WM_LBUTTONUP, x, y).ToInt64(); }
        finally { testForceCtrlShift = false; }
    }

    private void RunYarnAutoTest()
    {
        try
        {
            Thread.Sleep(1200);
            int tx = 0, ty = 0, tx2 = 0, ty2 = 0;
            Rectangle waRect = Rectangle.Empty;
            win.Invoke(new Action(delegate
            {
                // Force first summon onto secondary monitor (or non-primary monitor) to verify multi-screen coordinates
                Rectangle wa = Screen.AllScreens.Length > 1 ? Screen.AllScreens[1].WorkingArea : Screen.PrimaryScreen.WorkingArea;
                waRect = wa;
                tx = (int)(wa.Left + wa.Width * 0.55);
                ty = (int)(wa.Top + wa.Height * 0.5);
                tx2 = (int)(wa.Left + wa.Width * 0.35);
                ty2 = (int)(wa.Top + wa.Height * 0.65);
            }));
            // 1) Ctrl+Shift+LMB summon at (tx, ty)
            long hd1 = 0, hu1 = 0; double homeErr1 = 9999;
            hd1 = CallFakeHotkeyDown(tx, ty, true);
            hu1 = CallFakeHotkeyDown(tx, ty, false);
            Thread.Sleep(450);
            win.Invoke(new Action(delegate
            {
                homeErr1 = Math.Abs(yarnHomeX - tx) + Math.Abs(yarnHomeY - ty);
            }));

            // 2) While already in yarn mode, Ctrl+Shift+LMB elsewhere relocates yarn spot
            long hd2 = 0, hu2 = 0; double hx2 = 0, hy2 = 0;
            Thread.Sleep(600);
            hd2 = CallFakeHotkeyDown(tx2, ty2, true);
            hu2 = CallFakeHotkeyDown(tx2, ty2, false);
            Thread.Sleep(450);
            win.Invoke(new Action(delegate { hx2 = yarnHomeX; hy2 = yarnHomeY; }));

            // 2b) Click very close to TOP edge of that monitor -> ball must still land at exact click point (no 170px downward jump)
            int txTop = (int)(waRect.Left + waRect.Width * 0.5), tyTop = waRect.Top + 42;
            Thread.Sleep(500);
            long hdTop = CallFakeHotkeyDown(txTop, tyTop, true), huTop = CallFakeHotkeyDown(txTop, tyTop, false);
            Thread.Sleep(450);
            double topHomeErr = 9999;
            win.Invoke(new Action(delegate { topHomeErr = Math.Abs(yarnHomeX - txTop) + Math.Abs(yarnHomeY - tyTop); }));

            // Return to main test spot
            CallFakeHotkeyDown(tx2, ty2, true);
            CallFakeHotkeyDown(tx2, ty2, false);
            Thread.Sleep(600);

            // 3) Let it play ~7s at second spot, then click CAT BODY (must pass through and NOT exit)
            Thread.Sleep(7000);
            int swats = 0; double maxOff = 0;
            long retCatDown = -1, retCatUp = -1, retOutsideDown = -1, retBallDown = -1, retBallUp = -1;
            bool catBodyIgnoredStillYarn = false, outsideStillYarn = false, yarnAfterBall = true, meowAfterBall = false;
            double holdAfterBall = -1;
            win.Invoke(new Action(delegate
            {
                try { canvas.Save(Path.Combine(baseDir, "yarn_debug_play2.png"), System.Drawing.Imaging.ImageFormat.Png); } catch { }
                swats = dbgSwatCount; maxOff = dbgMaxBallOff;
                int ox = (int)(yarnHomeX + 600), oy = (int)yarnHomeY;
                retOutsideDown = CallFakeMouse(Native.WM_LBUTTONDOWN, ox, oy).ToInt64();
                CallFakeMouse(Native.WM_LBUTTONUP, ox, oy);
            }));
            Thread.Sleep(250);
            win.Invoke(new Action(delegate
            {
                outsideStillYarn = yarnMode;
                int cx = (int)lastCatGroundX, cy = (int)(lastCatGroundY - 60);
                retCatDown = CallFakeMouse(Native.WM_LBUTTONDOWN, cx, cy).ToInt64();
                retCatUp = CallFakeMouse(Native.WM_LBUTTONUP, cx, cy).ToInt64();
            }));
            Thread.Sleep(350);
            win.Invoke(new Action(delegate
            {
                catBodyIgnoredStillYarn = yarnMode;
                if (!(yarnMode && retCatDown == 0 && retCatUp == 0))
                    Log(string.Format("catBodyDiag yarnMode={0} retDown={1} retUp={2} clip={3} ballScr=({4:F0},{5:F0})", yarnMode, retCatDown, retCatUp, curClip, YarnBallScreenX(), YarnBallScreenY()));
            }));
            Thread.Sleep(200);
            win.Invoke(new Action(delegate
            {
                // 4) Click YARN BALL -> should swallow pair, exit yarn, and play full meow hold
                int bx = (int)Math.Round(YarnBallScreenX()), by = (int)Math.Round(YarnBallScreenY());
                retBallDown = CallFakeMouse(Native.WM_LBUTTONDOWN, bx, by).ToInt64();
                retBallUp = CallFakeMouse(Native.WM_LBUTTONUP, bx, by).ToInt64();
            }));
            Thread.Sleep(280);
            win.Invoke(new Action(delegate
            {
                yarnAfterBall = yarnMode;
                meowAfterBall = (curClip == "meow");
                holdAfterBall = resumeHoldClock;
            }));

            Log(string.Format("YarnHotkeySummary summon1Ok={0} summon2Ok={1} relocateOk={2} topEdgeExactOk={3} outsidePassedThrough={4} catBodyIgnoredStillYarn={5} ballClickSwallowed={6} exitedToFollow={7} meowFeedbackOk={8} (topErr={9:F1}, swats={10}, maxBallOff={11:F1}, hold={12:F2})",
                hd1 == 1 && hu1 == 1 && homeErr1 < 2, hd2 == 1 && hu2 == 1, Math.Abs(hx2 - tx2) + Math.Abs(hy2 - ty2) < 2,
                hdTop == 1 && huTop == 1 && topHomeErr < 2.0,
                outsideStillYarn && retOutsideDown == 0, catBodyIgnoredStillYarn && retCatDown == 0 && retCatUp == 0,
                retBallDown == 1 && retBallUp == 1, !yarnAfterBall, meowAfterBall && holdAfterBall > 0.2, topHomeErr, swats, maxOff, holdAfterBall));
        }
        catch (Exception ex) { Log("AutoTest err " + ex.Message); }
    }

    private void ProcessHotkey()
    {
        bool down = ((GetAsyncKeyState((int)'C') & 0x8000) != 0) &&
                    ((GetAsyncKeyState(0x11) & 0x8000) != 0) &&
                    ((GetAsyncKeyState(0x12) & 0x8000) != 0);
        if (down && !hkDown) ToggleCat();
        hkDown = down;
    }

    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);

    private void SyncYarnOverlay()
    {
        try
        {
            if (!catVisible || !yarnMode || (portalFx != null && portalFx.Active) || cleanedUp)
            {
                if (yarnOverlay != null) yarnOverlay.HideBadge();
                return;
            }
            EnsureYarnFrames();
            if (yarnFrames == null || curYarnIdx < 0 || curYarnIdx >= yarnFrames.Length || yarnFrames[curYarnIdx] == null) return;
            if (yarnOverlay == null || yarnOverlay.IsDisposed) yarnOverlay = new YarnBallOverlay();
            double yarnR = 20 * s;
            double floorX = yarnHomeX + ballOffX, floorY = yarnHomeY + ballOffY;
            double cx = floorX, cy = floorY - ballH - yarnR * 0.92;
            bool inFront = (Math.Cos(yarnBallAngle) >= -0.05);
            yarnOverlay.ShowYarn(yarnFrames[curYarnIdx], (PointF[])yarnTail.Clone(), floorX, floorY, cx, cy, ballH, yarnR, s, inFront, win.Handle);
        }
        catch { }
    }

    private void RenderFrame(Bitmap frame, int winX, int winY, bool withYarn, string procClip = null, double procPhase = 0, int procDir8 = 2)
    {
        if (frame == null || canvas == null) return;
        using (Graphics g = Graphics.FromImage(canvas))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceOver;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (portalFx != null && portalFx.Active)
            {
                portalFx.Draw(g, winPx, petUiStyle == 1);
            }
            else
            {
            if (procClip != null)
            {
                float sq = 1f;
                if (landSquashClock > 0)
                {
                    float k = (float)(1.0 - landSquashClock / 0.42);
                    sq = (float)(1.0 - 0.16 * Math.Sin(Math.PI * k));
                }
                ActionFx.DrawProcedural(g, procClip, frame, winPx, procPhase, Environment.TickCount / 1000.0,
                    swingAngle, (float)liftHeightPx, sq, false, coat, trickAmpScale, procDir8);
            }
            else if (curClip == "leap" && leapLiftPx > 0.5)
            {
                // Airborne cat drawn shifted upward inside its canvas while soft ground shadow stays on the floor
                float shScale = (float)Math.Max(0.48, 1.0 - leapLiftPx / (125.0 * s));
                float cxS = winPx * 0.5f, cyS = winPx * (242f / 300f);
                float shW1 = (float)(104.0 * s * shScale), shH1 = (float)(22.0 * s * shScale);
                float shW2 = (float)(64.0 * s * shScale), shH2 = (float)(13.0 * s * shScale);
                using (SolidBrush shb1 = new SolidBrush(Color.FromArgb((int)(34 * shScale), 20, 20, 28)))
                    g.FillEllipse(shb1, cxS - shW1 * 0.5f, cyS - shH1 * 0.5f, shW1, shH1);
                using (SolidBrush shb2 = new SolidBrush(Color.FromArgb((int)(38 * shScale), 20, 20, 28)))
                    g.FillEllipse(shb2, cxS - shW2 * 0.5f, cyS - shH2 * 0.5f, shW2, shH2);
                g.DrawImage(frame, 0, -(int)Math.Round(leapLiftPx), winPx, winPx);
            }
            else
            {
                g.DrawImage(frame, 0, 0, winPx, winPx);
            }
            if (bubbleClock > 0 && !string.IsNullOrEmpty(bubbleText))
            {
                float sc = (float)(winPx / 300.0);
                GraphicsState bgs = g.Save();
                g.ScaleTransform(sc, sc);
                ActionFx.DrawBubble(g, bubbleText, 150f, 22f, Color.FromArgb(235, 175, 44), petUiStyle == 1);
                g.Restore(bgs);
            }
            }
            if (volHudClock > 0 && (portalFx == null || !portalFx.Active))
            {
                float scV = (float)(winPx / 300.0);
                GraphicsState vgs = g.Save();
                g.ScaleTransform(scV, scV);
                double fadeA = 1.0;
                if (volHudClock < 0.28) fadeA = volHudClock / 0.28;
                else if (volHudClock > 1.36) fadeA = (1.5 - volHudClock) / 0.14;
                if (fadeA < 0) fadeA = 0; if (fadeA > 1) fadeA = 1;
                VolHudRenderer.Draw(g, 252f, 248f, 0.86f, volLevel01, volMutedNow, fadeA);
                g.Restore(vgs);
            }
            if (petHudEnabled && petSystemEnabled)
            {
                float sc2 = (float)(winPx / 300.0);
                GraphicsState hgs = g.Save();
                g.ScaleTransform(sc2, sc2);
                string stTxt = (portalFx != null && portalFx.Active) ? "换肤彩蛋中" : BioPet.ShortStatus(bioEffectiveSleep ? "sleep" : bioPhase, curClip, petHunger, petEnergy, petMood);
                BioPet.DrawHudBadge(g, 150f, 271f, GetPetLevel(), petHunger, petEnergy, stTxt, Color.FromArgb(235, 175, 44), petUiStyle);
                g.Restore(hgs);
            }
        }
        BitmapData bd = canvas.LockBits(new Rectangle(0, 0, winPx, winPx), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int stride = bd.Stride, rowBytes = winPx * 4;
        if (stride == rowBytes) Marshal.Copy(bd.Scan0, pixelBuf, 0, pixelBuf.Length);
        else for (int y = 0; y < winPx; y++) Marshal.Copy((IntPtr)(bd.Scan0.ToInt64() + y * (long)stride), pixelBuf, y * rowBytes, rowBytes);
        canvas.UnlockBits(bd);

        long opq = 0;
        for (int i = 0; i < pixelBuf.Length; i += 4)
        {
            int a = pixelBuf[i + 3];
            if (a > 16) opq++;
            if (a == 0) { pixelBuf[i] = 0; pixelBuf[i + 1] = 0; pixelBuf[i + 2] = 0; }
            else if (a < 255)
            {
                pixelBuf[i] = (byte)(pixelBuf[i] * a / 255);
                pixelBuf[i + 1] = (byte)(pixelBuf[i + 1] * a / 255);
                pixelBuf[i + 2] = (byte)(pixelBuf[i + 2] * a / 255);
            }
        }
        lastOpaquePixels = opq;
        if (dibBitsPtr != IntPtr.Zero) Marshal.Copy(pixelBuf, 0, dibBitsPtr, pixelBuf.Length);

        Native.POINT ptDst = new Native.POINT { X = winX, Y = winY };
        Native.SIZE size = new Native.SIZE { cx = winPx, cy = winPx };
        Native.POINT ptSrc = new Native.POINT { X = 0, Y = 0 };
        Native.BLENDFUNCTION bf = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
        bool ok = Native.UpdateLayeredWindow(win.Handle, IntPtr.Zero, ref ptDst, ref size, memDc, ref ptSrc, 0, ref bf, 0x02);
        lastUlwOk = ok ? 1 : 0;
        lastUlwErr = ok ? 0 : Marshal.GetLastWin32Error();
    }

    // ==================== v2.0 自定义资产运行时控制 ====================
    private string customOneShotClip = null;
    private readonly Dictionary<string, bool> customHotkeyPrevDown = new Dictionary<string, bool>();
    private readonly Dictionary<string, double> customHotkeyLastFireSec = new Dictionary<string, double>();
    private double customTriggerPollAccum = 0;
    private int customMiddleClicksPending = 0;
    private int customDoubleCatPending = 0;
    private int lastLeftClickTickMs = 0, lastLeftClickX = 0, lastLeftClickY = 0;
    private static bool hotkeyCaptureActiveFlag = false;
    internal static bool HotkeyCaptureActive { get { return hotkeyCaptureActiveFlag; } set { hotkeyCaptureActiveFlag = value; } }
    internal bool allowHotkeyPollInSelfTest = false;
    private int lastSeenImeLayout = 0;
    private long lastHklChangedUtc = 0;

    internal long LastHklChangedUtcTicks
    {
        get
        {
            try
            {
                int cur = (int)(InputLanguage.CurrentInputLanguage.Handle.ToInt64() & 0xFFFF);
                if (lastSeenImeLayout == 0) lastSeenImeLayout = cur;
                else if (cur != lastSeenImeLayout) { lastSeenImeLayout = cur; lastHklChangedUtc = DateTime.UtcNow.Ticks; }
            }
            catch { }
            return lastHklChangedUtc;
        }
    }

    internal bool CatVisiblePublic { get { return catVisible; } }
    internal double TrickHoldSecondsPublic(string clip) { return TrickHoldSeconds(clip); }
    internal Form MainWinForTest { get { return win; } }
    internal SettingsForm SettingsFormForTest { get { return settingsFormRef; } }
    internal void OpenSettingsForTest() { OpenSettingsPanel(); }

    internal bool RequestPlayCustomAction(string actionId)
    {
        CustomActionItem a = CustomAssetStore.Instance.GetCustomAction(actionId);
        if (a == null || !a.Enabled) return false;
        string key = a.ClipKey;
        if (!Clips.All.ContainsKey(key)) return false;
        pendingDemoClip = key;
        return true;
    }

    internal void PreviewSoundSlotPublic(string slotKey)
    {
        EnsureAudio();
        if (audio != null) audio.PreviewSlot(slotKey);
    }

    internal void PreviewCustomActionSoundPublic(string actionId)
    {
        CustomActionItem a = CustomAssetStore.Instance.GetCustomAction(actionId);
        if (a == null) return;
        string slot = a.Mode == "override" ? "action_enter" : "action_enter";
        if (!string.IsNullOrEmpty(a.SoundRel))
        {
            string fp = CustomAssetStore.Instance.AbsFromRel(a.SoundRel);
            if (File.Exists(fp) && runSelfTestSeconds <= 0 && !portalMuteForTest)
            {
                CustomMci.PlayAsync(fp, 900, "preview_custom_act", 4);
                return;
            }
        }
        EnsureAudio();
        if (audio != null) audio.PreviewSlot(slot);
    }

    private static bool KeyDownHeld(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

    private bool CheckComboHeld(int vk, int mods, out bool extraMod)
    {
        extraMod = false;
        bool ctrl = KeyDownHeld(0x11), alt = KeyDownHeld(0x12), shift = KeyDownHeld(0x10);
        bool win = KeyDownHeld(0x5B) || KeyDownHeld(0x5C);
        bool needCtrl = (mods & 2) != 0, needAlt = (mods & 1) != 0, needShift = (mods & 4) != 0, needWin = (mods & 8) != 0;
        if (needCtrl && !ctrl) return false;
        if (needAlt && !alt) return false;
        if (needShift && !shift) return false;
        if (needWin && !win) return false;
        if (!needCtrl && ctrl) extraMod = true;
        if (!needAlt && alt) extraMod = true;
        if (!needShift && shift) extraMod = true;
        if (!needWin && win) extraMod = true;
        return KeyDownHeld(vk);
    }

    private void PollCustomTriggers(double dt, double nowSecAbs)
    {
        if (runSelfTestSeconds > 0 && !allowHotkeyPollInSelfTest) return;
        int midCount = System.Threading.Interlocked.Exchange(ref customMiddleClicksPending, 0);
        int dblCount = System.Threading.Interlocked.Exchange(ref customDoubleCatPending, 0);
        if (!catVisible || (portalFx != null && portalFx.Active)) return;

        if (midCount > 0 || dblCount > 0)
        {
            try
            {
                foreach (CustomActionItem a in CustomAssetStore.Instance.GetCustomActions())
                {
                    if (!a.Enabled) continue;
                    if (midCount > 0 && a.TriggerClick == "middle") { RequestPlayCustomAction(a.Id); break; }
                }
                foreach (CustomActionItem a in CustomAssetStore.Instance.GetCustomActions())
                {
                    if (!a.Enabled) continue;
                    if (dblCount > 0 && a.TriggerClick == "doublecat") { RequestPlayCustomAction(a.Id); break; }
                }
            }
            catch { }
        }

        customTriggerPollAccum += dt;
        if (customTriggerPollAccum < 0.08) return;
        customTriggerPollAccum = 0;
        if (!catVisible || HotkeyCaptureActive) return;
        if (settingsFormRef != null && !settingsFormRef.IsDisposed && settingsFormRef.Visible && settingsFormRef.WindowState != FormWindowState.Minimized)
        {
            // Panel open: still allow global hotkeys when user is not typing in a text box
            IntPtr fg = Native.GetForegroundWindow();
            if (fg != IntPtr.Zero && ((settingsFormRef != null && fg == settingsFormRef.Handle) || (win != null && fg == win.Handle))) return;
        }

        double nowSec = Environment.TickCount / 1000.0;
        try
        {
            foreach (CustomActionItem a in CustomAssetStore.Instance.GetCustomActions())
            {
                if (!a.Enabled || a.Mode != "new" || a.TriggerHotkey == 0) continue;
                int vk = a.TriggerHotkey & 0xFFFF;
                int mods = (a.TriggerHotkey >> 16) & 0xFF;
                bool extra;
                bool down = CheckComboHeld(vk, mods, out extra);
                bool prev = false; customHotkeyPrevDown.TryGetValue(a.Id, out prev);
                if (down && !extra && !prev)
                {
                    double lastFire; customHotkeyLastFireSec.TryGetValue(a.Id, out lastFire);
                    if (nowSec - lastFire >= 0.65)
                    {
                        customHotkeyLastFireSec[a.Id] = nowSec;
                        RequestPlayCustomAction(a.Id);
                    }
                }
                customHotkeyPrevDown[a.Id] = down && !extra;
            }
        }
        catch { }
    }

    internal bool IsSelfTestRunning { get { return runSelfTestSeconds > 0; } }
    internal string CurrentClipForTest { get { return curClip; } }
    internal void RestoreCursorsForTest() { try { cursors.RestoreOriginal(); } catch { } }
    internal string GetCoatForTest { get { return coat; } }
    internal void SetCoatForTest(string c) { SetCoat(c); }
    internal void StartNavSearchTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { V2SelfTests.RunNavSearchUiTest(this, dir); }); }

    public void Cleanup()
    {
        if (cleanedUp) return;
        cleanedUp = true;
        try { if (timer != null) timer.Stop(); } catch { }
        try { FlushPendingSettings(); } catch { }
        try { if (saveDebounceTimer != null) { saveDebounceTimer.Stop(); saveDebounceTimer.Dispose(); saveDebounceTimer = null; } } catch { }
        try { StopHookThreadAndUninstall(); } catch { }
        try { RestoreCursorModeNow(); } catch { }
        try { if (cursors != null && cursors.DotApplied) cursors.RestoreOriginal(); } catch { }
        try { ClearFrameCache(); } catch { }
        try { if (portalFx != null) portalFx.DisposeAll(); } catch { }
        try { if (handOverlay != null) { handOverlay.HideBadge(); handOverlay.Dispose(); handOverlay = null; } } catch { } try { if (yarnOverlay != null) { yarnOverlay.HideBadge(); yarnOverlay.Dispose(); yarnOverlay = null; } } catch { }
        try { if (audio != null) { audio.Dispose(); audio = null; } } catch { }
        try { if (sndPreviewLaowu != null) { sndPreviewLaowu.Stop(); sndPreviewLaowu.Dispose(); sndPreviewLaowu = null; } } catch { }
        try { if (msPreviewLaowu != null) { msPreviewLaowu.Dispose(); msPreviewLaowu = null; } } catch { }
        if (yarnFrames != null) { foreach (Bitmap b in yarnFrames) if (b != null) b.Dispose(); yarnFrames = null; }
        if (tray != null) { try { tray.Visible = false; tray.Icon.Dispose(); tray.Dispose(); } catch { } }
        if (oldObj != IntPtr.Zero) Native.SelectObject(memDc, oldObj);
        if (dibBmp != IntPtr.Zero) Native.DeleteObject(dibBmp);
        if (memDc != IntPtr.Zero) Native.DeleteDC(memDc);
        if (canvas != null) canvas.Dispose();
    }

    protected override void Dispose(bool disposing) { Cleanup(); base.Dispose(disposing); }
}

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        Native.EnableBestDpiAwareness();
        int selfTest = 0;
        bool dbg = false, yarnTest = false;
        string settingsShotDir = null, dragTestDirArg = null, actionsTestDirArg = null, bioTestDirArg = null, portalTestDirArg = null, panelTestDirArg = null, origTestDirArg = null, realInputTestDirArg = null, chaseVisualDirArg = null;
        foreach (string a in args)
        {
            if (a == "--portal-test") { portalTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorPortalTest"); dbg = true; selfTest = 40; }
            if (a == "--panel-test") { panelTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorPanelTest"); dbg = true; selfTest = 120; }
            if (a.StartsWith("--panel-dir=")) { panelTestDirArg = a.Substring(12); dbg = true; if (selfTest < 90) selfTest = 120; }
            if (a.StartsWith("--portal-dir=")) portalTestDirArg = a.Substring(13);
            if (a == "--selftest") selfTest = 25;
            if (a.StartsWith("--selftest:")) int.TryParse(a.Substring(11), out selfTest);
            if (a.StartsWith("--secs=")) int.TryParse(a.Substring(7), out selfTest);
            if (a == "--yarn-test") { yarnTest = true; dbg = true; selfTest = 22; }
            if (a == "--settings-test") { settingsShotDir = Path.Combine(Path.GetTempPath(), "CatCursorSettingsShots"); dbg = true; selfTest = 34; }
            if (a.StartsWith("--settings-dir=")) settingsShotDir = a.Substring(15);
            if (a == "--actions-test") { actionsTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorActionsTest"); dbg = true; selfTest = 220; }
            if (a.StartsWith("--actions-dir=")) actionsTestDirArg = a.Substring(14);
            if (a == "--bio-test") { bioTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorBioTest"); dbg = true; selfTest = 26; }
            if (a.StartsWith("--bio-dir=")) bioTestDirArg = a.Substring(10);
            if (a == "--drag-test") { dragTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorDragTest"); dbg = true; selfTest = 110; }
            if (a.StartsWith("--drag-dir=")) dragTestDirArg = a.Substring(11);
            if (a == "--real-input-test") realInputTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorRealInputTest");
            if (a.StartsWith("--real-input-dir=")) realInputTestDirArg = a.Substring("--real-input-dir=".Length);
            if (a == "--chase-visual-test") realInputTestDirArg = null;
            if (a == "--chase-visual-test") chaseVisualDirArg = Path.Combine(Path.GetTempPath(), "CatCursorChaseVisual");
            if (a.StartsWith("--chase-dir=")) chaseVisualDirArg = a.Substring("--chase-dir=".Length);
            if (a == "--orig-test") { origTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorOrigTest"); dbg = true; selfTest = 80; }
            if (a.StartsWith("--orig-dir=")) origTestDirArg = a.Substring(11);
            if (a == "--debug") { dbg = true; if (selfTest <= 0) selfTest = 15; }
        }

        string v2TestKind = null, v2TestDir = Path.Combine(Path.GetTempPath(), "CatCursorV2Tests_" + System.Diagnostics.Process.GetCurrentProcess().Id);
        foreach (string a in args)
        {
            if (a == "--sqlite-test") v2TestKind = "sqlite";
            else if (a == "--custom-cursor-test") v2TestKind = "cursor";
            else if (a == "--custom-sound-test") v2TestKind = "sound";
            else if (a == "--custom-asset-test") v2TestKind = "asset";
            else if (a == "--nav-search-test") v2TestKind = "navsearch";
            else if (a.StartsWith("--test-dir=")) v2TestDir = a.Substring("--test-dir=".Length);
        }
        if (v2TestKind != null && v2TestKind != "navsearch")
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            int rc = V2SelfTests.RunNonUiTest(v2TestKind, v2TestDir);
            Environment.Exit(rc);
            return;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (v2TestKind == "navsearch" && selfTest <= 0) selfTest = 300;
        if (dragTestDirArg != null || actionsTestDirArg != null || bioTestDirArg != null || portalTestDirArg != null || panelTestDirArg != null || origTestDirArg != null)
        {
            if (selfTest <= 0) selfTest = 120;
        }
        PetAppContext ctx = new PetAppContext(selfTest, dbg, yarnTest, settingsShotDir);
        if (dragTestDirArg != null) ctx.StartDragTestExternal(dragTestDirArg);
        if (realInputTestDirArg != null) ctx.StartRealInputTestExternal(realInputTestDirArg);
        if (chaseVisualDirArg != null) ctx.StartChaseVisualTestExternal(chaseVisualDirArg);
        if (origTestDirArg != null) ctx.StartOrigTestExternal(origTestDirArg);
        if (actionsTestDirArg != null) ctx.StartActionsTestExternal(actionsTestDirArg);
        if (bioTestDirArg != null) ctx.StartBioTestExternal(bioTestDirArg);
        if (portalTestDirArg != null) ctx.StartPortalTestExternal(portalTestDirArg);
        if (panelTestDirArg != null) ctx.StartPanelTestExternal(panelTestDirArg);
        if (v2TestKind == "navsearch") ctx.StartNavSearchTestExternal(v2TestDir);
        Application.Run(ctx);
    }
}
