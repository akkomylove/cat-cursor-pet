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
    private ToolStripMenuItem itemVisible, itemDot, itemAuto, itemAway, itemCircle, itemYarnNow, itemSettings;
    internal bool awayEnabled = true, awayMode = false;
    internal bool circleEnabled = true;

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

    // Biorhythm & Tamagotchi electronic pet state
    internal bool bioEnabled = true;
    internal int bioPreset = 0, bioWakeHour = 7, bioSleepHour = 23;
    internal bool bioSimTime = false;
    internal double bioSimHour = 8.17;
    internal bool petHudEnabled = true;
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
    internal int leftClickMode = 0;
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
    internal bool testHoldDragButton = false;
    private double dragTargetX = 0, dragTargetY = 0;
    private double dragGrabDx = 0, dragGrabDy = 0, dragStartMx = 0, dragStartMy = 0;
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
        LoadSettings();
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
        SetCoat(coat);

        hookProc = new Native.LowLevelProc(LowLevelMouseCallback);
        hookHandle = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, hookProc, Native.GetModuleHandle(null), 0);
        kbHookProc = new Native.LowLevelProc(LowLevelKeyboardCallback);
        kbHookHandle = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, kbHookProc, Native.GetModuleHandle(null), 0);

        Application.ApplicationExit += delegate { Cleanup(); };
        AppDomain.CurrentDomain.ProcessExit += delegate { Cleanup(); };

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 15;
        timer.Tick += OnTick;
        timer.Start();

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

    internal void SetPetCanvasPx(int px)
    {
        if (px < 180) px = 180;
        if (px > 560) px = 560;
        petCanvasPx = px;
        s = petCanvasPx / CanvasSize;
        if (px != winPx)
        {
            winPx = px;
            RecreateDib();
            Native.SetWindowPos(win.Handle, IntPtr.Zero, 0, 0, winPx, winPx, 0x0016 /* SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE */);
        }
        SaveSettings();
        RefreshMenuChecks();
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
                            case "bioEnabled": if (isB) bioEnabled = bv; break;
                            case "bioPreset": if (isI && iv >= 0 && iv <= 2) bioPreset = iv; break;
                            case "bioWake": if (isI && iv >= 0 && iv <= 23) bioWakeHour = iv; break;
                            case "bioSleep": if (isI && iv >= 12 && iv <= 28) bioSleepHour = iv; break;
                            case "bioSimTime": if (isB) bioSimTime = bv; break;
                            case "bioSimHour": if (isD) bioSimHour = Clamp(dv, 0, 24); break;
                            case "petHud": if (isB) petHudEnabled = bv; break;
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
                            case "dragEnabled": if (isB) dragEnabled = bv; break;
                            case "dragHintCursor": if (isB) dragHintCursor = bv; break;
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

    internal void SaveSettings()
    {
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
            sb.Append("bioEnabled=").Append(bioEnabled).Append('\n');
            sb.Append("bioPreset=").Append(bioPreset).Append('\n');
            sb.Append("bioWake=").Append(bioWakeHour).Append('\n');
            sb.Append("bioSleep=").Append(bioSleepHour).Append('\n');
            sb.Append("bioSimTime=").Append(bioSimTime).Append('\n');
            sb.Append("bioSimHour=").Append(InvD(bioSimHour)).Append('\n');
            sb.Append("petHud=").Append(petHudEnabled).Append('\n');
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
            sb.Append("dragEnabled=").Append(dragEnabled).Append('\n');
            sb.Append("dragHintCursor=").Append(dragHintCursor).Append('\n');
            sb.Append("dragSwing=").Append(InvD(dragSwingScale)).Append('\n');
            sb.Append("dragRelease=").Append(dragReleaseMode).Append('\n');
            sb.Append("dragHoldSec=").Append(InvD(dragHoldSec)).Append('\n');
            sb.Append("dragStayRadius=").Append(InvD(dragStayRadius)).Append('\n');
            File.WriteAllText(settingsFile, sb.ToString());
        }
        catch { }
    }

    internal void ApplyDotStyleToCursor()
    {
        Color c = Color.White;
        try { c = ColorTranslator.FromHtml(dotColorHex); } catch { }
        cursors.SetStyle(c, dotSizeRatio);
    }

    internal void ResetAllToDefaults()
    {
        maxSpeedBase = 1100; followGainScale = 1.0; smoothTauScale = 1.0; runTriggerSpeed = 540;
        awaySpeedBase = 420; awayReturnSec = 3.2; awayEnabled = true; awayMode = false;
        animSpeedScale = 1.0; idleToSitSec = 6.5; sitToLieSec = 9.0; sleepEnabled = true;
        randomTrickEnabled = true; randomTrickSec = 26.0; trickStretchEnabled = true; trickMeowEnabled = true;
        trickRollEnabled = true; trickBellyEnabled = true; trickTailEnabled = true; trickEatEnabled = false; trickAmpScale = 1.0;
        bioEnabled = true; bioPreset = 0; bioWakeHour = 7; bioSleepHour = 23; bioSimTime = false; bioSimHour = 8.17; petHudEnabled = true;
        petHunger = 78; petEnergy = 84; petMood = 86; petXp = 0; petLastUtcTicks = DateTime.UtcNow.Ticks;
        clickPawEnabled = true; leftClickMode = 0; circleEnabled = true; yarnTempoScale = 1.0;
        dotColorHex = "#FFFFFF"; dotSizeRatio = 0.16;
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
    }

    private Icon MakeTrayIcon()
    {
        Bitmap b = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color c = coat == "orange" ? Color.FromArgb(238, 142, 53) : (coat == "black" ? Color.FromArgb(20, 20, 20) : Color.FromArgb(235, 238, 244));
            using (Brush br = new SolidBrush(c))
            {
                g.FillPolygon(br, new Point[] { new Point(4, 6), new Point(12, 11), new Point(20, 11), new Point(28, 6), new Point(29, 27), new Point(3, 27) });
            }
            using (Brush eye = new SolidBrush(Color.FromArgb(234, 183, 60)))
            {
                g.FillEllipse(eye, 9, 17, 4, 4); g.FillEllipse(eye, 19, 17, 4, 4);
            }
        }
        IntPtr h = b.GetHicon();
        b.Dispose();
        Icon ic = (Icon)Icon.FromHandle(h).Clone();
        Native.DestroyIcon(h);
        return ic;
    }

    private void BuildTray()
    {
        menu = new ContextMenuStrip();
        itemSettings = new ToolStripMenuItem("打开设置面板（预览与自定义）…");
        itemSettings.Font = new Font(menu.Font, FontStyle.Bold);
        itemSettings.Click += delegate { OpenSettingsPanel(); };
        menu.Items.Add(itemSettings);
        ToolStripMenuItem itemFeedNow = new ToolStripMenuItem("立即喂小猫一顿");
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
            item.Click += delegate { SetCoat(k); };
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
        itemDot = new ToolStripMenuItem("白色小圆点系统光标");
        itemDot.Click += delegate { ToggleDotCursor(); };
        menu.Items.Add(itemDot);
        itemAway = new ToolStripMenuItem("打字时躲到一边玩");
        itemAway.Click += delegate { awayEnabled = !awayEnabled; if (!awayEnabled) awayMode = false; SaveSettings(); RefreshMenuChecks(); };
        menu.Items.Add(itemAway);
        itemCircle = new ToolStripMenuItem("Ctrl+Shift+左键 放下毛线球");
        itemCircle.Click += delegate { circleEnabled = !circleEnabled; SaveSettings(); RefreshMenuChecks(); };
        menu.Items.Add(itemCircle);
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
        tray.Text = "Cat Cursor 桌面小猫（Ctrl+Alt+C 隐藏/显示）";
        tray.ContextMenuStrip = menu;
        tray.MouseDoubleClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OpenSettingsPanel(); };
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
        if (itemAway != null) itemAway.Checked = awayEnabled;
        if (itemCircle != null) itemCircle.Checked = circleEnabled;
        if (itemYarnNow != null) itemYarnNow.Checked = yarnMode;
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

    internal void SetCoat(string c)
    {
        coat = c;
        ClearFrameCache();
        if (tray != null) { tray.Icon.Dispose(); tray.Icon = MakeTrayIcon(); }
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
    }

    private Bitmap[] GetClipFrames(string clip, int dir8)
    {
        ClipDef def = Clips.All[clip];
        int d = def.NDirs == 4 ? (dir8 & ~1) : dir8;
        string key = clip + "_" + d;
        Bitmap[] arr;
        if (frameCache.TryGetValue(key, out arr))
        {
            lruKeys.Remove(key); lruKeys.Add(key);
            return arr;
        }
        string dirPath = Path.Combine(framesDir, coat);
        arr = new Bitmap[def.Count];
        for (int i = 0; i < def.Count; i++)
        {
            string fp = ActionFx.IsProcedural(clip)
                ? ActionFx.BaseFramePath(framesDir, coat, clip, i, def.Count, dir8)
                : Path.Combine(dirPath, string.Format("{0}_{1}_{2}.png", clip, d, i));
            if (File.Exists(fp)) arr[i] = new Bitmap(fp);
        }
        frameCache[key] = arr;
        lruKeys.Add(key);
        while (lruKeys.Count > 14)
        {
            string oldKey = lruKeys[0]; lruKeys.RemoveAt(0);
            Bitmap[] oldArr;
            if (frameCache.TryGetValue(oldKey, out oldArr))
            {
                foreach (Bitmap b in oldArr) if (b != null) b.Dispose();
                frameCache.Remove(oldKey);
            }
        }
        return arr;
    }

    private void PreloadCurrentClipFrames()
    {
        int dir8 = ((int)Math.Round(heading / (Math.PI / 4.0)) % 8 + 8) % 8;
        GetClipFrames(curClip, dir8);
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

    private bool IsYarnHotkeyHeld()
    {
        if (testForceCtrlShift) return true;
        return ((GetAsyncKeyState(0x11) & 0x8000) != 0) && ((GetAsyncKeyState(0x10) & 0x8000) != 0);
    }

    private IntPtr LowLevelMouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            uint msg = (uint)wParam.ToInt64();
            if (msg == Native.WM_LBUTTONDOWN)
            {
                dbgLDowns++;
                int mx = Marshal.ReadInt32(lParam, 0), my = Marshal.ReadInt32(lParam, 4);
                if (yarnMode && catVisible && HitYarnBall(mx, my))
                {
                    // Only click on the yarn ball recalls the cat; swallow this click pair cleanly
                    swallowYarnLeftUp = true;
                    pendingExitYarn = true;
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
                if (dragEnabled && catVisible && HitCatHead(mx, my))
                {
                    // Grab cat by its head: swallow click pair so desktop icons/windows underneath never get clicked
                    swallowDragLeftUp = true; dragPending = true;
                    dragStartMx = mx; dragStartMy = my;
                    dragGrabDx = posX - mx; dragGrabDy = posY - my;
                    leftDown = false; pendingPaw = 0; stayPutActive = false;
                    return (IntPtr)1;
                }
                lastBtnMs = Environment.TickCount;
                if (clickPawEnabled) pendingPaw = 1;
                leftDown = true; idleClock = 0; stayPutActive = false;
            }
            else if (msg == Native.WM_LBUTTONUP)
            {
                if (swallowDragLeftUp)
                {
                    swallowDragLeftUp = false;
                    leftDown = false;
                    if (dragging) EndDrag();
                    else if (dragPending) { dragPending = false; pendingHeadPat = true; }
                    return (IntPtr)1;
                }
                if (swallowYarnLeftUp)
                {
                    swallowYarnLeftUp = false;
                    leftDown = false;
                    return (IntPtr)1;
                }
                leftDown = false;
            }
            else if (msg == Native.WM_RBUTTONDOWN || msg == Native.WM_MBUTTONDOWN)
            {
                lastBtnMs = Environment.TickCount;
                if (msg == Native.WM_RBUTTONDOWN) { if (clickPawEnabled) pendingPaw = 2; idleClock = 0; }
                else { if (clickPawEnabled) pendingPaw = 3; idleClock = 0; }
            }
        }
        return Native.CallNextHookEx(hookHandle, nCode, wParam, lParam);
    }

    private bool HitCatBody(double x, double y)
    {
        double dx = x - lastCatGroundX, dy = y - lastCatGroundY;
        return dx >= -74 * s && dx <= 70 * s && dy >= -134 * s && dy <= 12 * s;
    }

    internal bool HitCatHead(double x, double y)
    {
        double hx, hy;
        GetHeadCanvasCenter(out hx, out hy);
        double cx = lastRenderWinX + hx * s, cy = lastRenderWinY + hy * s;
        double rx = (curClip == "sleep" || curClip == "lieDown") ? 48 * s : 45 * s;
        double ry = 40 * s;
        double dx = (x - cx) / rx, dy = (y - cy) / ry;
        return dx * dx + dy * dy <= 1.0;
    }

    internal void GetHeadCanvasCenter(out double hx, out double hy)
    {
        int d8 = ((int)Math.Round(heading / (Math.PI / 4.0)) % 8 + 8) % 8;
        int dir = (d8 / 2) * 2;
        hx = 150; hy = 144;
        if (curClip == "sleep" || curClip == "lieDown")
        {
            if (dir == 2) { hx = 194; hy = 192; }
            else if (dir == 6) { hx = 106; hy = 192; }
            else if (dir == 0) { hx = 150; hy = 190; }
            else { hx = 150; hy = 172; }
        }
        else if (curClip == "sit" || curClip == "drag")
        {
            if (dir == 2) { hx = 166; hy = 132; }
            else if (dir == 6) { hx = 134; hy = 132; }
            else if (dir == 0) { hx = 150; hy = 138; }
            else { hx = 150; hy = 128; }
        }
        else
        {
            if (dir == 2) { hx = 178; hy = 144; }
            else if (dir == 6) { hx = 122; hy = 144; }
            else if (dir == 0) { hx = 150; hy = 154; }
            else { hx = 150; hy = 136; }
        }
    }

    private void RestoreCursorModeNow()
    {
        cursorHintState = 0;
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
    private static IntPtr LoadCursorFromFileSafe(string path)
    {
        try { if (File.Exists(path)) return LoadCursorFromFile(path); } catch { }
        return IntPtr.Zero;
    }

    private void UpdateCursorHint(double mx, double my)
    {
        int want = 0;
        if (dragging) want = 2;
        else if (catVisible && dragEnabled && dragHintCursor && HitCatHead(mx, my)) want = 1;
        if (want == cursorHintState) return;
        cursorHintState = want;
        try
        {
            if (want == 2)
            {
                IntPtr h = Native.LoadCursor(IntPtr.Zero, Native.IDC_SIZEALL);
                if (h != IntPtr.Zero) Native.SetSystemCursor(h, Native.OCR_NORMAL);
            }
            else if (want == 1)
            {
                IntPtr h = Native.LoadCursor(IntPtr.Zero, Native.IDC_HAND);
                if (h != IntPtr.Zero) Native.SetSystemCursor(h, Native.OCR_NORMAL);
            }
            else
            {
                RestoreCursorModeNow();
            }
        }
        catch { }
    }

    private void ShowBubble(string text, double sec)
    {
        bubbleText = text; bubbleClock = sec;
    }

    internal void ForceShowBubblePublic(string text, double sec) { ShowBubble(text, sec); }

    private void StartDragDemo()
    {
        if (!catVisible || !dragEnabled || dragging) return;
        if (yarnMode) ExitYarnMode(false);
        stayPutActive = false;
        dragDemoActive = true; dragDemoClock = 0;
        dragDemoOrigX = posX; dragDemoOrigY = posY;
        testHoldDragButton = true;
        BeginDrag();
    }

    private void BeginDrag()
    {
        dragging = true; dragPending = false;
        if (yarnMode) ExitYarnMode(false);
        awayMode = false; stayPutActive = false; resumeHoldClock = 0; returnEaseClock = 0;
        velX = 0; velY = 0; swingVel = 0; swingAngle = 0;
        SetClip("drag"); clipClock = 0; idleClock = 0;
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

    private void EnterYarnMode(double cx, double cy)
    {
        petMood = Math.Min(100, petMood + 6);
        AddPetXp(4);
        bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 10.0);
        if (dragging || dragPending) CancelDragState();
        stayPutActive = false;
        awayMode = false;
        EnsureYarnFrames();
        Rectangle wa = Screen.FromPoint(new Point((int)cx, (int)cy)).WorkingArea;
        yarnHomeX = Math.Min(wa.Right - 115 * s, Math.Max(wa.Left + 115 * s, cx));
        yarnHomeY = Math.Min(wa.Bottom - 110 * s, Math.Max(wa.Top + 170 * s, cy));

        double catGX = posX - Math.Sin(heading) * (42 * s);
        double catGY = posY + (86 - Math.Cos(heading) * 26) * s;
        double fdx = yarnHomeX - catGX, fdy = yarnHomeY - catGY;
        double a = Math.Atan2(fdx, fdy);
        // Keep cat facing the front-ish hemisphere so its face and the yarn ball in front of its paws both stay visible
        if (a > 1.1) a = 1.1;
        if (a < -1.1) a = -1.1;
        yarnHeading = a;
        yarnBallAngle = a;

        // At settled state catGround = (yarnHome - forward*dist), placing ball exact paw-reach in front of cat
        double desiredFootX = yarnHomeX - Math.Sin(a) * (50 * s);
        double desiredFootY = yarnHomeY - Math.Cos(a) * (28 * s);
        yarnTargetX = desiredFootX + Math.Sin(a) * (42 * s);
        yarnTargetY = desiredFootY - (86 - Math.Cos(a) * 26) * s;
        yarnTargetX = Math.Min(wa.Right - 120 * s, Math.Max(wa.Left + 120 * s, yarnTargetX));
        yarnTargetY = Math.Min(wa.Bottom - 110 * s, Math.Max(wa.Top + 150 * s, yarnTargetY));

        yarnMode = true; yarnSettled = false;
        yarnEnterTimer = 0; yarnPlayTimer = 0; nextYarnSwat = (0.7 + rng.NextDouble() * 0.6) * yarnTempoScale; yarnClock = 0; dbgSwatCount = 0; dbgMaxBallOff = 0;
        ballOffX = 0; ballOffY = 0; ballVx = 0; ballVy = 0; ballH = 0; ballVz = 0; ballRollRad = 0;
        prevBallFloorX = yarnHomeX; yarnKickPending = false; curYarnIdx = 0; dbgYarnSaved = false;
        for (int i = 0; i < yarnTail.Length; i++)
            yarnTail[i] = new PointF((float)(yarnHomeX + i * 5 * s), (float)(yarnHomeY + i * 1.2 * s));

        pendingPaw = 0;
        SetClip("walk"); clipClock = 0; PreloadCurrentClipFrames();
        if (tray != null) tray.Text = "玩毛线球中：点一下毛线球恢复跟随";
        RefreshMenuChecks();
        Log("EnterYarnMode home=(" + yarnHomeX.ToString("F0") + "," + yarnHomeY.ToString("F0") + ") target=(" + yarnTargetX.ToString("F0") + "," + yarnTargetY.ToString("F0") + ")");
    }

    private void ExitYarnMode(bool happyMeow)
    {
        yarnMode = false; yarnSettled = false; yarnKickPending = false;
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

        // Scheduled paw strike lands ~0.14s into paw animation
        if (yarnKickPending)
        {
            yarnKickTimer += dt;
            if (yarnKickTimer >= 0.14)
            {
                yarnKickPending = false;
                double floorX = yarnHomeX + ballOffX, floorY = yarnHomeY + ballOffY;
                double catGX = posX - Math.Sin(heading) * (42 * s);
                double catGY = posY + (86 - Math.Cos(heading) * 26) * s;
                double dx = floorX - catGX, dy = (floorY - catGY) * 1.6;
                double len = Math.Sqrt(dx * dx + dy * dy);
                double dirX = len > 1e-3 ? dx / len : Math.Sin(heading), dirY = len > 1e-3 ? dy / len : Math.Cos(heading);
                double ang = (rng.NextDouble() - 0.5) * 1.1;
                double ca = Math.Cos(ang), sa = Math.Sin(ang);
                double rx = dirX * ca - dirY * sa, ry = dirX * sa + dirY * ca;
                double kickV = (250 + rng.NextDouble() * 110) * s * yarnKickStr;
                ballVx += rx * kickV; ballVy += ry * kickV;
                double hopV = (135 + rng.NextDouble() * 60) * s * yarnKickStr;
                if (hopV > ballVz) ballVz = hopV;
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

    internal void FeedPetPublic() { pendingFeedPet = true; }
    private bool pendingFeedPet = false;

    internal void PatPetPublic() { pendingHeadPat = true; }

    internal void PlayPetPublic()
    {
        bioSleepWakeGrace = 12.0;
        petMood = Math.Min(100, petMood + 8);
        SummonYarnNowPublic();
        AddPetXp(4);
    }

    internal void TriggerBioNowPublic()
    {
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
        if (bioMealPlayTimer > 0) bioMealPlayTimer = Math.Max(0, bioMealPlayTimer - dt);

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
        if (curClip != name) { curClip = name; clipClock = 0; }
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
        PreloadCurrentClipFrames();
    }

    private void OnTick(object sender, EventArgs e)
    {
        int nowMs = Environment.TickCount;
        double dt = (nowMs - lastTickMs) / 1000.0;
        lastTickMs = nowMs;
        if (dt <= 0 || dt > 0.1) dt = 0.016;

        ProcessHotkey();

        if (pendingExitYarn)
        {
            pendingExitYarn = false;
            if (yarnMode) ExitYarnMode(true);
        }
        if (pendingYarnPlace)
        {
            double px = pendingYarnPlaceX, py = pendingYarnPlaceY;
            pendingYarnPlace = false;
            if (catVisible) EnterYarnMode(px, py);
        }
        if (resumeHoldClock > 0) resumeHoldClock = Math.Max(0, resumeHoldClock - dt);
        if (pendingDemoClip != null)
        {
            string dc = pendingDemoClip; pendingDemoClip = null;
            if (yarnMode) ExitYarnMode(false);
            resumeHoldClock = 0;
            SetClip(dc); clipClock = 0; idleClock = 0; PreloadCurrentClipFrames();
            if (dc != "walk" && dc != "run") resumeHoldClock = ActionFx.IsNewTrick(dc) ? 0.05 : 0.85;
        }

        if (pendingHeadPat)
        {
            pendingHeadPat = false;
            if (!yarnMode && !dragging)
            {
                resumeHoldClock = 1.05; idleClock = 0;
                SetClip("meow"); PreloadCurrentClipFrames();
                ShowBubble("喵~ 好舒服呀", 1.8);
                petMood = Math.Min(100, petMood + 7); AddPetXp(2);
                bioSleepWakeGrace = Math.Max(bioSleepWakeGrace, 8.0);
            }
        }
        if ((dragging || dragPending) && !testHoldDragButton && !dragDemoActive && (GetAsyncKeyState(0x01) & 0x8000) == 0)
        {
            if (dragging) EndDrag(); else dragPending = false;
        }
        if (bubbleClock > 0) bubbleClock = Math.Max(0, bubbleClock - dt);
        if (landSquashClock > 0) landSquashClock = Math.Max(0, landSquashClock - dt);

        if (pendingPaw != 0)
        {
            int p = pendingPaw; pendingPaw = 0;
            if (!yarnMode && !dragging) TriggerPaw(p);
        }
        if (leftDown != appliedLeftDown)
        {
            appliedLeftDown = leftDown;
            cursors.SetPressState(leftDown && dotEnabled && catVisible);
        }

        Native.POINT mp;
        Native.GetCursorPos(out mp);
        double mdx = mp.X - lastMx, mdy = mp.Y - lastMy;
        lastMx = mp.X; lastMy = mp.Y;
        double mouseSpeed = Math.Sqrt(mdx * mdx + mdy * mdy) / dt;
        smMouseSpeed += (mouseSpeed - smMouseSpeed) * (1.0 - Math.Exp(-dt / 0.09));

        UpdateBioPet(dt, mp.X, mp.Y);

        if (dragPending && !dragging)
        {
            double pmDx = mp.X - dragStartMx, pmDy = mp.Y - dragStartMy;
            if (pmDx * pmDx + pmDy * pmDy > 36.0) BeginDrag();
        }
        if (dragging)
        {
            if (dragDemoActive)
            {
                dragDemoClock += dt;
                dragTargetX = dragDemoOrigX + Math.Sin(dragDemoClock * 2.8) * 95 * s;
                dragTargetY = dragDemoOrigY - 20 * s + Math.Sin(dragDemoClock * 5.6) * 16 * s;
                if (dragDemoClock >= 3.4) EndDrag();
            }
            else
            {
                dragTargetX = mp.X + dragGrabDx;
                dragTargetY = mp.Y + dragGrabDy;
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

        double targetX, targetY, deadZone, maxSpd, gain, tauAcc;
        if (dragging)
        {
            targetX = dragTargetX; targetY = dragTargetY;
            deadZone = 0; maxSpd = 3600 * s; gain = 20 * followGainScale; tauAcc = 0.05 * smoothTauScale;
        }
        else if (bioEffectiveSleep || bioHoldInPlace)
        {
            targetX = bioEffectiveSleep ? bioRestX : posX;
            targetY = bioEffectiveSleep ? bioRestY : posY;
            deadZone = bioEffectiveSleep ? 12 * s : 5 * s; maxSpd = 160 * s; gain = 3.2; tauAcc = 0.2;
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
            if (!yarnSettled && (distYarnT < 20 * s || yarnEnterTimer > 3.2)) yarnSettled = true;
            targetX = yarnSettled ? posX : yarnTargetX;
            targetY = yarnSettled ? posY : yarnTargetY;
            deadZone = yarnSettled ? 2 * s : 8 * s;
            maxSpd = 380 * s; gain = yarnSettled ? 8.0 : 3.4; tauAcc = 0.14;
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
            else if (returnEaseClock > 0) { maxSpd = Math.Max(180, Math.Min(maxSpeedBase, awaySpeedBase * 1.2)) * s; gain = 4.2 * followGainScale; }
            else { maxSpd = maxSpeedBase * s; gain = 6.5 * followGainScale; }
            tauAcc = (awayMode ? 0.15 : 0.09) * smoothTauScale;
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
        double vx = velX, vy = velY;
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
            if (!IsPaw(curClip) && !yarnSettled && speed > 32 * s)
            {
                double targetH = Math.Atan2(vx, vy);
                heading = WrapAngle(heading + WrapAngle(targetH - heading) * (1.0 - Math.Exp(-dt / 0.2)));
            }
            if (yarnSettled && !IsPaw(curClip))
                heading = WrapAngle(heading + WrapAngle(yarnHeading - heading) * (1.0 - Math.Exp(-dt / 0.22)));
        }
        else if (!dragging && !stayPutActive && !IsPaw(curClip) && speed > 35 * s)
        {
            double targetH = Math.Atan2(vx, vy);
            heading = WrapAngle(heading + WrapAngle(targetH - heading) * (1.0 - Math.Exp(-dt / 0.18)));
        }
        int dir8 = ((int)Math.Round(heading / (Math.PI / 4.0)) % 8 + 8) % 8;

        ClipDef def = Clips.All[curClip];
        bool oneShot = !def.Loop;

        double targetHz = 1.0;
        if (curClip == "walk") targetHz = Math.Min(1.95, Math.Max(0.40, speed / (120 * s)));
        else if (curClip == "run") targetHz = Math.Min(2.5, Math.Max(1.2, speed / (110 * s)));
        curGaitHz += (targetHz - curGaitHz) * (1.0 - Math.Exp(-dt / 0.12));
        double gaitAdv = (curClip == "walk") ? curGaitHz * 0.72 : (curClip == "run" ? curGaitHz * 0.44 : 1.0);
        if (curClip != "walk" && curClip != "run") gaitAdv *= animSpeedScale;
        clipClock += dt * gaitAdv;

        if (oneShot)
        {
            double scaledT = clipClock * def.Speed;
            bool finished = scaledT >= def.Duration;
            bool breakByMove = !bioHoldInPlace && !bioEffectiveSleep && !yarnMode && resumeHoldClock <= 0 && !awayMode && !IsPaw(curClip) && curClip != "lieDown" && (!ActionFx.IsNewTrick(curClip) || distCursor > 280 * s) && (distCursor > 125 * s || speed > 1000 * s);
            if (finished || breakByMove)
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
        else if (yarnMode)
        {
            idleClock += dt;
            walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (!yarnSettled)
            {
                if (curClip != "walk") { SetClip("walk"); PreloadCurrentClipFrames(); }
            }
            else
            {
                if (curClip == "walk" || curClip == "run") { SetClip("sit"); idleClock = 0; }
                yarnPlayTimer += dt;
                if (!IsPaw(curClip) && curClip != "meow" && curClip != "stretch" && yarnPlayTimer >= nextYarnSwat)
                {
                    yarnPlayTimer = 0;
                    nextYarnSwat = (1.8 + rng.NextDouble() * 1.4) * yarnTempoScale;
                    double rPick = rng.NextDouble();
                    if (rPick < 0.80)
                    {
                        string pk = (pawAltToggle % 2 == 0) ? "pawLeft" : "pawRight";
                        if (rPick < 0.18) pk = "pawBoth";
                        pawAltToggle++;
                        curClip = pk; clipClock = 0; PreloadCurrentClipFrames();
                        yarnKickPending = true; yarnKickTimer = 0; yarnKickStr = (pk == "pawBoth" ? 1.4 : 1.05);
                        dbgSwatCount++;
                    }
                    else if (rPick < 0.90)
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
        else if (stayPutActive)
        {
            idleClock += dt;
            walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (curClip != "sit" && !IsPaw(curClip) && curClip != "meow" && !ActionFx.IsNewTrick(curClip)) { SetClip("sit"); clipClock = 0; }
        }
        else if (!dragging && bioHoldInPlace)
        {
            idleClock = 0; walkStartTimer = 0; walkOffTimer = 0; runHoldTimer = 0;
            if (curClip != "eat" && bioMealPlayTimer < 3.3 && bioMealPlayTimer > 0.6)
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
                if (speed < 400 * s || awayMode) SetClip("walk");
            }
            else if (curClip == "walk")
            {
                if (runHoldTimer > 0.14) { SetClip("run"); idleClock = 0; }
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
                    List<string> pool = new List<string>();
                    if (trickStretchEnabled) pool.Add("stretch");
                    if (trickMeowEnabled) pool.Add("meow");
                    if (trickRollEnabled) pool.Add("roll");
                    if (trickBellyEnabled) pool.Add("bellyRub");
                    if (trickTailEnabled) pool.Add("tailWag");
                    if (trickEatEnabled) pool.Add("eat");
                    if (pool.Count > 0)
                    {
                        string pickT = pool[rng.Next(pool.Count)];
                        curClip = pickT; clipClock = 0; idleClock = 0;
                        PreloadCurrentClipFrames();
                        if (pickT == "roll") ShowBubble("在地上打个滚~", 1.8);
                        else if (pickT == "bellyRub") ShowBubble("摸摸小肚肚~", 2.0);
                        else if (pickT == "tailWag") ShowBubble("尾巴摇摇~", 1.6);
                        else if (pickT == "eat") ShowBubble("开饭啦，咔哧咔哧", 2.0);
                    }
                }
            }
        }

        if (yarnMode) UpdateYarn(dt);

        int dir8Now = ((int)Math.Round(heading / (Math.PI / 4.0)) % 8 + 8) % 8;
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
        mpLastX = mp.X; mpLastY = mp.Y;
        UpdateCursorHint(mp.X, mp.Y);

        if (catVisible)
        {
            ClipDef cur = Clips.All[curClip];
            int ndir = cur.NDirs == 4 ? (dir8Now & ~1) : dir8Now;
            Bitmap[] frames = GetClipFrames(curClip, ndir);
            double localT = clipClock * cur.Speed;
            double phase;
            if (cur.Loop) phase = (localT % cur.Duration) / cur.Duration;
            else phase = Math.Min(0.9999, localT / cur.Duration);
            int idx = (int)(phase * cur.Count);
            if (idx < 0) idx = 0;
            if (idx >= cur.Count) idx = cur.Count - 1;

            bool proc = ActionFx.IsProcedural(curClip);
            RenderFrame(frames[idx], winX, winY, yarnMode, proc ? curClip : null, proc ? (localT / cur.Duration) : 0, ndir);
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



    internal void StartBioTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunBioAutoTest(dir); }); }

    private void RunBioAutoTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            Thread.Sleep(1200);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;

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
                TriggerBioNowPublic();
            }));
            Thread.Sleep(1400);
            bool nightOk = false;
            win.Invoke(new Action(delegate
            {
                nightOk = bioEffectiveSleep && (curClip == "sleep" || curClip == "lieDown");
                canvas.Save(Path.Combine(dir, "bio_night_sleep.png"), ImageFormat.Png);
            }));

            // 4. Simulated lunch meal auto trigger
            win.Invoke(new Action(delegate
            {
                bioForceSleepTimer = 0; bioEffectiveSleep = false;
                bioSimTime = true; bioSimHour = 12.6; // 12:36 inside 12:30-12:55 lunch window
            }));
            Thread.Sleep(700);
            bool autoMealOk = false;
            win.Invoke(new Action(delegate
            {
                autoMealOk = bioHoldInPlace || curClip == "eat";
                canvas.Save(Path.Combine(dir, "bio_sim_lunch.png"), ImageFormat.Png);
            }));

            // 5. Persistence round-trip and restore user settings
            bool persistOk = false;
            win.Invoke(new Action(delegate
            {
                bioWakeHour = 9; bioSleepHour = 25; bioPreset = 2; petHudEnabled = true;
                SaveSettings();
                bioWakeHour = 7; bioSleepHour = 23;
                LoadSettings();
                persistOk = (bioWakeHour == 9 && bioSleepHour == 25 && bioPreset == 2 && petHudEnabled);
                bioSimTime = false;
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
                petHudEnabled = true; petMood = 90; petHunger = 85; petEnergy = 88;
                SaveSettings();
            }));
            bool allOk = schedOk && feedOk && nightOk && autoMealOk && persistOk;
            Log(string.Format("BioSummary schedOk={0} feedOk={1} nightOk={2} autoMealOk={3} persistOk={4} ALL_OK={5}",
                schedOk, feedOk, nightOk, autoMealOk, persistOk, allOk));
            Environment.Exit(allOk ? 0 : 2);
        }
        catch (Exception ex) { Log("BioTest err " + ex.Message); Environment.Exit(3); }
    }

    internal void StartActionsTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunActionsAutoTest(dir); }); }

    private void RunActionsAutoTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            Thread.Sleep(1200);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            string[] tricks = { "roll", "bellyRub", "tailWag", "eat" };
            double[] durs = { 2.4, 3.2, 2.6, 3.2 };
            bool framesOk = true;
            Bitmap sheet = new Bitmap(300 * 6, 300 * tricks.Length, PixelFormat.Format32bppArgb);
            using (Graphics sg = Graphics.FromImage(sheet))
            {
                sg.Clear(Color.FromArgb(235, 237, 240));
                sg.SmoothingMode = SmoothingMode.AntiAlias;
                for (int t = 0; t < tricks.Length; t++)
                {
                    for (int d = 0; d < 4; d++)
                    {
                        string bp = ActionFx.BaseFramePath(framesDir, coat, tricks[t], 0, 24, d * 2);
                        if (!File.Exists(bp)) framesOk = false;
                    }
                    for (int k = 0; k < 6; k++)
                    {
                        double ph = (k + 0.5) / 6.0;
                        int d8 = (tricks[t] == "tailWag") ? 2 : ((k % 2 == 1 && tricks[t] == "eat") ? 6 : 2);
                        string bp = ActionFx.BaseFramePath(framesDir, coat, tricks[t], 0, 24, d8);
                        using (Bitmap baseBmp = new Bitmap(bp))
                        {
                                                        GraphicsState gs = sg.Save();
                            sg.TranslateTransform(k * 300f, t * 300f);
                            ActionFx.DrawProcedural(sg, tricks[t], baseBmp, 300, ph, ph * 2.4 + t, 0, 0f, 1f, false, coat, 1.0, d8);
                            sg.Restore(gs);
                            // Count opaque pixels in the drawn cell
                            int nonBg = 0;
                            Bitmap cell = new Bitmap(300, 300);
                            using (Graphics cg = Graphics.FromImage(cell))
                            {
                                cg.Clear(Color.FromArgb(235, 237, 240));
                                ActionFx.DrawProcedural(cg, tricks[t], baseBmp, 300, ph, ph * 2.4 + t, 0, 0f, 1f, false, coat, 1.0, d8);
                            }
                            for (int yy = 40; yy < 290; yy += 6)
                                for (int xx = 10; xx < 290; xx += 6)
                                {
                                    Color cc = cell.GetPixel(xx, yy);
                                    if (Math.Abs(cc.R - 235) + Math.Abs(cc.G - 237) + Math.Abs(cc.B - 240) > 18) nonBg++;
                                }
                            cell.Dispose();
                            if (nonBg < 120) framesOk = false;
                        }
                    }
                }
            }
            string sheetPath = Path.Combine(dir, "new_actions_sheet.png");
            sheet.Save(sheetPath, ImageFormat.Png);
            sheet.Dispose();

            // Live desktop playback + natural transition check for each new action
            bool allEntered = true, allExited = true, allRendered = true;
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
                Thread.Sleep(350);
                string seen = "";
                int pxSeen = 0;
                win.Invoke(new Action(delegate { seen = curClip; pxSeen = (int)lastOpaquePixels; }));
                bool entered = (seen == clip) && pxSeen > 1500;
                Thread.Sleep((int)((durs[t] + 0.75) * 1000));
                string after = "";
                win.Invoke(new Action(delegate { after = curClip; }));
                bool exited = (after != clip);
                allEntered = allEntered && entered;
                allExited = allExited && exited;
                allRendered = allRendered && pxSeen > 1500;
                Log("ActionsTest step " + clip + " entered=" + seen + " px=" + pxSeen + " after=" + after);
            }

            // Toggle persistence round-trip
            bool persistOk = false;
            win.Invoke(new Action(delegate
            {
                trickRollEnabled = false; trickBellyEnabled = true; trickTailEnabled = false; trickEatEnabled = true; trickAmpScale = 1.35;
                SaveSettings();
                trickRollEnabled = true; trickTailEnabled = true; trickAmpScale = 1.0;
                LoadSettings();
                persistOk = (!trickRollEnabled && trickBellyEnabled && !trickTailEnabled && trickEatEnabled && Math.Abs(trickAmpScale - 1.35) < 0.001);
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
            }));
            bool allOk = framesOk && allEntered && allExited && allRendered && persistOk;
            Log(string.Format("ActionsSummary framesOk={0} allEntered={1} allExited={2} allRendered={3} persistOk={4} ALL_OK={5}",
                framesOk, allEntered, allExited, allRendered, persistOk, allOk));
        }
        catch (Exception ex) { Log("ActionsTest err " + ex.Message); }
    }

    internal void StartDragTestExternal(string dir) { ThreadPool.QueueUserWorkItem(delegate { RunDragAutoTest(dir); }); }

    private void RunDragAutoTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            Native.POINT origCursor; Native.GetCursorPos(out origCursor);
            Thread.Sleep(1200);

            bool hitHeadOk = false, downSwallowed = false, liftedOk = false, movedOk = false, releasedOk = false, holdAfterReleaseOk = false;
            bool stayPutOk = false, stayPutExitOk = false, toggleOffPassthrough = false, headPatOk = false;
            double startPosX = 0, startPosY = 0, movedDist = 0, endLift = 0;
            int hx = 0, hy = 0;

            win.Invoke(new Action(delegate
            {
                dragEnabled = true; dragReleaseMode = 0; dragHoldSec = 2.0;
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                posX = wa.Left + wa.Width * 0.5; posY = wa.Top + wa.Height * 0.55;
                velX = 0; velY = 0; stayPutActive = false;
                SetClip("idle"); clipClock = 0;
            }));
            Thread.Sleep(500);

            win.Invoke(new Action(delegate
            {
                double cx, cy; GetHeadCanvasCenter(out cx, out cy);
                hx = (int)Math.Round(lastRenderWinX + cx * s);
                hy = (int)Math.Round(lastRenderWinY + cy * s);
                startPosX = posX; startPosY = posY;
                hitHeadOk = HitCatHead(hx, hy);
            }));

            long patD = CallFakeMouse(Native.WM_LBUTTONDOWN, hx, hy).ToInt64();
            long patU = CallFakeMouse(Native.WM_LBUTTONUP, hx, hy).ToInt64();
            Thread.Sleep(320);
            win.Invoke(new Action(delegate { headPatOk = (patD == 1 && patU == 1 && curClip == "meow"); }));

            Thread.Sleep(1250);
            win.Invoke(new Action(delegate
            {
                double cx, cy; GetHeadCanvasCenter(out cx, out cy);
                hx = (int)Math.Round(lastRenderWinX + cx * s);
                hy = (int)Math.Round(lastRenderWinY + cy * s);
                startPosX = posX; startPosY = posY;
                testHoldDragButton = true;
                Native.SetCursorPos(hx, hy);
            }));
            Thread.Sleep(120);
            long downRet = 0;
            win.Invoke(new Action(delegate { downRet = CallFakeMouse(Native.WM_LBUTTONDOWN, hx, hy).ToInt64(); }));
            downSwallowed = (downRet == 1);

            for (int step = 1; step <= 10; step++)
            {
                Native.SetCursorPos(hx + step * 24, hy - step * 15);
                Thread.Sleep(55);
            }
            Thread.Sleep(350);
            win.Invoke(new Action(delegate
            {
                movedDist = Math.Sqrt(Math.Pow(posX - startPosX, 2) + Math.Pow(posY - startPosY, 2));
                endLift = liftHeightPx;
                liftedOk = dragging && curClip == "drag" && endLift > 25;
                movedOk = movedDist > 90;
                try { canvas.Save(Path.Combine(dir, "drag_lifted.png"), ImageFormat.Png); } catch { }
            }));

            int rx = hx + 240, ry = hy - 150;
            win.Invoke(new Action(delegate
            {
                long upRet = CallFakeMouse(Native.WM_LBUTTONUP, rx, ry).ToInt64();
                releasedOk = (!dragging && upRet == 1);
                holdAfterReleaseOk = (resumeHoldClock > 0.5);
            }));

            win.Invoke(new Action(delegate
            {
                dragReleaseMode = 2; resumeHoldClock = 0;
                double cx, cy; GetHeadCanvasCenter(out cx, out cy);
                hx = (int)Math.Round(lastRenderWinX + cx * s);
                hy = (int)Math.Round(lastRenderWinY + cy * s);
                testHoldDragButton = true;
                Native.SetCursorPos(hx, hy);
            }));
            Thread.Sleep(120);
            win.Invoke(new Action(delegate { CallFakeMouse(Native.WM_LBUTTONDOWN, hx, hy); }));
            Native.SetCursorPos(hx + 120, hy + 60); Thread.Sleep(150);
            Native.SetCursorPos(hx + 240, hy + 100); Thread.Sleep(200);
            win.Invoke(new Action(delegate { CallFakeMouse(Native.WM_LBUTTONUP, hx + 240, hy + 100); testHoldDragButton = false; }));
            Thread.Sleep(600);
            win.Invoke(new Action(delegate { stayPutOk = stayPutActive && !dragging; }));
            win.Invoke(new Action(delegate { Native.SetCursorPos((int)(posX + 900), (int)posY); }));
            Thread.Sleep(350);
            win.Invoke(new Action(delegate { stayPutExitOk = !stayPutActive; }));

            win.Invoke(new Action(delegate
            {
                dragEnabled = false; resumeHoldClock = 0; stayPutActive = false; SetClip("idle");
            }));
            Thread.Sleep(200);
            win.Invoke(new Action(delegate
            {
                double cx, cy; GetHeadCanvasCenter(out cx, out cy);
                hx = (int)Math.Round(lastRenderWinX + cx * s);
                hy = (int)Math.Round(lastRenderWinY + cy * s);
                long offDown = CallFakeMouse(Native.WM_LBUTTONDOWN, hx, hy).ToInt64();
                long offUp = CallFakeMouse(Native.WM_LBUTTONUP, hx, hy).ToInt64();
                toggleOffPassthrough = (offDown == 0 && offUp == 0 && !dragging && !dragPending);
            }));

            win.Invoke(new Action(delegate
            {
                Native.SetCursorPos(origCursor.X, origCursor.Y);
                RestoreCursorModeNow();
                if (origSettings != null) File.WriteAllBytes(settingsFile, origSettings);
                LoadSettings();
            }));

            Log(string.Format("DragSummary hitHead={0} headPatOk={1} downSwallowed={2} lifted={3} moved={4} ({5:F0}px) released={6} holdAfter={7} stayPut={8} stayExit={9} toggleOffPassthrough={10} ALL_OK={11}",
                hitHeadOk, headPatOk, downSwallowed, liftedOk, movedOk, movedDist, releasedOk, holdAfterReleaseOk, stayPutOk, stayPutExitOk, toggleOffPassthrough,
                hitHeadOk && headPatOk && downSwallowed && liftedOk && movedOk && releasedOk && holdAfterReleaseOk && stayPutOk && stayPutExitOk && toggleOffPassthrough));
        }
        catch (Exception ex) { Log("DragTest err " + ex.Message); }
    }

    private void RunSettingsCaptureTest(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            byte[] origSettings = File.Exists(settingsFile) ? File.ReadAllBytes(settingsFile) : null;
            Thread.Sleep(1500);
            string[,] steps = {
                { "0", "0", "walk", "tab1_speed.png", "" },
                { "1", "1", "", "tab2_look.png", "" },
                { "2", "2", "", "tab3_actions_yarn.png", "" },
                { "3", "0", "bellyRub", "tab4_fun_actions.png", "" },
                { "4", "2", "", "tab5_yarn.png", "" },
                { "5", "3", "", "tab6_drag.png", "" },
                { "6", "4", "", "tab7_bio_night.png", "23.5" },
                { "6", "4", "", "tab7_bio_meal.png", "12.5" }
            };
            for (int i = 0; i < steps.GetLength(0); i++)
            {
                int ti = int.Parse(steps[i, 0]), mm = int.Parse(steps[i, 1]);
                string clip = steps[i, 2], fn = steps[i, 3], simH = steps[i, 4];
                win.Invoke(new Action(delegate
                {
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
            win.Invoke(new Action(delegate
            {
                // Force first summon onto secondary monitor (or non-primary monitor) to verify multi-screen coordinates
                Rectangle wa = Screen.AllScreens.Length > 1 ? Screen.AllScreens[1].WorkingArea : Screen.PrimaryScreen.WorkingArea;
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

            Log(string.Format("YarnHotkeySummary summon1Ok={0} summon2Ok={1} relocateOk={2} outsidePassedThrough={3} catBodyIgnoredStillYarn={4} ballClickSwallowed={5} exitedToFollow={6} meowFeedbackOk={7} (swats={8}, maxBallOff={9:F1}, hold={10:F2})",
                hd1 == 1 && hu1 == 1 && homeErr1 < 2, hd2 == 1 && hu2 == 1, Math.Abs(hx2 - tx2) + Math.Abs(hy2 - ty2) < 2,
                outsideStillYarn && retOutsideDown == 0, catBodyIgnoredStillYarn && retCatDown == 0 && retCatUp == 0,
                retBallDown == 1 && retBallUp == 1, !yarnAfterBall, meowAfterBall && holdAfterBall > 0.2, swats, maxOff, holdAfterBall));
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
            if (withYarn)
            {
                DrawYarnStringAndShadow(g, winX, winY);
                if (Math.Cos(yarnBallAngle) < -0.05) DrawYarnBallSprite(g, winX, winY);
            }
            if (procClip != null)
            {
                float sq = 1f;
                if (landSquashClock > 0)
                {
                    float k = (float)(1.0 - landSquashClock / 0.42);
                    sq = (float)(1.0 - 0.16 * Math.Sin(Math.PI * k));
                }
                bool hoverRing = !dragging && dragHintCursor && HitCatHead(mpLastX, mpLastY);
                ActionFx.DrawProcedural(g, procClip, frame, winPx, procPhase, Environment.TickCount / 1000.0,
                    swingAngle, (float)liftHeightPx, sq, hoverRing, coat, trickAmpScale, procDir8);
            }
            else
            {
                g.DrawImage(frame, 0, 0, winPx, winPx);
                if (dragEnabled && dragHintCursor && HitCatHead(mpLastX, mpLastY) && !yarnMode)
                {
                    float sc = (float)(winPx / 300.0);
                    GraphicsState gss = g.Save();
                    g.ScaleTransform(sc, sc);
                    double hx, hy; GetHeadCanvasCenter(out hx, out hy);
                    using (Pen hp = new Pen(Color.FromArgb(210, 235, 175, 44), 2.4f)) { hp.DashStyle = DashStyle.Dash; g.DrawEllipse(hp, (float)(hx - 40), (float)(hy - 32), 80f, 64f); }
                    g.Restore(gss);
                }
            }
            if (withYarn && Math.Cos(yarnBallAngle) >= -0.05) DrawYarnBallSprite(g, winX, winY);
            if (bubbleClock > 0 && !string.IsNullOrEmpty(bubbleText))
            {
                float sc = (float)(winPx / 300.0);
                GraphicsState bgs = g.Save();
                g.ScaleTransform(sc, sc);
                ActionFx.DrawBubble(g, bubbleText, 150f, 22f, Color.FromArgb(235, 175, 44));
                g.Restore(bgs);
            }
            if (petHudEnabled)
            {
                float sc2 = (float)(winPx / 300.0);
                GraphicsState hgs = g.Save();
                g.ScaleTransform(sc2, sc2);
                string stTxt = BioPet.ShortStatus(bioEffectiveSleep ? "sleep" : bioPhase, curClip, petHunger, petEnergy, petMood);
                BioPet.DrawHudBadge(g, 150f, 271f, GetPetLevel(), petHunger, petEnergy, stTxt, Color.FromArgb(235, 175, 44));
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

    public void Cleanup()
    {
        if (cleanedUp) return;
        cleanedUp = true;
        try { if (timer != null) timer.Stop(); } catch { }
        if (hookHandle != IntPtr.Zero) { Native.UnhookWindowsHookEx(hookHandle); hookHandle = IntPtr.Zero; }
        if (kbHookHandle != IntPtr.Zero) { Native.UnhookWindowsHookEx(kbHookHandle); kbHookHandle = IntPtr.Zero; }
        try { RestoreCursorModeNow(); } catch { }
        try { if (cursors != null && cursors.DotApplied) cursors.RestoreOriginal(); } catch { }
        try { ClearFrameCache(); } catch { }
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
        string settingsShotDir = null, dragTestDirArg = null, actionsTestDirArg = null, bioTestDirArg = null;
        foreach (string a in args)
        {
            if (a == "--selftest") selfTest = 25;
            if (a.StartsWith("--selftest:")) int.TryParse(a.Substring(11), out selfTest);
            if (a.StartsWith("--secs=")) int.TryParse(a.Substring(7), out selfTest);
            if (a == "--yarn-test") { yarnTest = true; dbg = true; selfTest = 17; }
            if (a == "--settings-test") { settingsShotDir = Path.Combine(Path.GetTempPath(), "CatCursorSettingsShots"); dbg = true; selfTest = 34; }
            if (a.StartsWith("--settings-dir=")) settingsShotDir = a.Substring(15);
            if (a == "--actions-test") { actionsTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorActionsTest"); dbg = true; selfTest = 40; }
            if (a.StartsWith("--actions-dir=")) actionsTestDirArg = a.Substring(14);
            if (a == "--bio-test") { bioTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorBioTest"); dbg = true; selfTest = 26; }
            if (a.StartsWith("--bio-dir=")) bioTestDirArg = a.Substring(10);
            if (a == "--drag-test") { dragTestDirArg = Path.Combine(Path.GetTempPath(), "CatCursorDragTest"); dbg = true; selfTest = 26; }
            if (a.StartsWith("--drag-dir=")) dragTestDirArg = a.Substring(11);
            if (a == "--debug") { dbg = true; if (selfTest <= 0) selfTest = 15; }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        PetAppContext ctx = new PetAppContext(selfTest, dbg, yarnTest, settingsShotDir);
        if (dragTestDirArg != null) ctx.StartDragTestExternal(dragTestDirArg);
        if (actionsTestDirArg != null) ctx.StartActionsTestExternal(actionsTestDirArg);
        if (bioTestDirArg != null) ctx.StartBioTestExternal(bioTestDirArg);
        Application.Run(ctx);
    }
}
