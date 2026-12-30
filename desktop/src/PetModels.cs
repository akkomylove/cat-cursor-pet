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

internal class ClipDef
{
    public string Name;
    public int Count;
    public double Duration;
    public bool Loop;
    public int NDirs;
    public double Speed;
    public string Next;
    public ClipDef(string name, int count, double duration, bool loop, int nDirs, double speed, string next)
    {
        Name = name; Count = count; Duration = duration; Loop = loop; NDirs = nDirs; Speed = speed; Next = next;
    }
}

internal static class Clips
{
    public static readonly Dictionary<string, ClipDef> All = new Dictionary<string, ClipDef>
    {
        { "idle",    new ClipDef("idle",    16, 4.0,  true,  8, 1.0, null) },
        { "walk",    new ClipDef("walk",    20, 0.72, true,  8, 1.0, null) },
        { "run",     new ClipDef("run",     14, 0.44, true,  8, 1.0, null) },
        { "pawLeft", new ClipDef("pawLeft", 14, 0.42, false, 8, 1.0, null) },
        { "pawRight",new ClipDef("pawRight",14, 0.42, false, 8, 1.0, null) },
        { "pawBoth", new ClipDef("pawBoth", 16, 0.52, false, 8, 1.0, null) },
        { "sit",     new ClipDef("sit",     16, 4.0,  true,  4, 1.0, null) },
        { "lieDown", new ClipDef("lieDown", 16, 2.1,  false, 4, 1.1, "sleep") },
        { "sleep",   new ClipDef("sleep",   16, 3.6,  true,  4, 1.4, null) },
        { "wake",    new ClipDef("wake",    16, 2.8,  false, 4, 1.4, "idle") },
        { "stretch", new ClipDef("stretch", 16, 2.8,  false, 4, 1.0, "sit") },
        { "meow",    new ClipDef("meow",    16, 1.1,  false, 4, 1.0, "idle") },
        { "loading", new ClipDef("loading", 16, 3.2,  true,  4, 1.0, null) },
        { "drag",    new ClipDef("drag",    16, 1.4,  true,  8, 1.0, null) },
        { "roll",    new ClipDef("roll",    20, 0.64, false, 4, 1.0, "sit") },
        { "bellyRub",new ClipDef("bellyRub",20, 2.8,  false, 4, 1.0, "sit") },
        { "tailWag", new ClipDef("tailWag", 20, 2.4,  false, 4, 1.0, "sit") },
        { "eat",     new ClipDef("eat",     20, 2.8,  false, 4, 1.0, "sit") },
        { "scratchFront", new ClipDef("scratchFront", 20, 2.4, false, 4, 1.0, "sit") },
        { "scratchBack",  new ClipDef("scratchBack",  20, 2.6, false, 4, 1.0, "sit") },
        { "leap",         new ClipDef("leap",         24, 1.45, false, 8, 1.0, "walk") },
        { "pounce",       new ClipDef("pounce",       24, 2.2,  false, 8, 1.0, "sit") },
        { "faceWash",     new ClipDef("faceWash",     24, 2.8,  false, 4, 1.0, "sit") },
        { "loaf",         new ClipDef("loaf",         24, 3.6,  true,  4, 1.0, null) },
        { "yawnStretch",  new ClipDef("yawnStretch",  24, 2.6,  false, 4, 1.0, "sit") },
        { "bunnyKick",    new ClipDef("bunnyKick",    24, 2.5,  false, 4, 1.0, "sit") },
        { "purr360",      new ClipDef("purr360",      24, 2.6,  false, 4, 1.0, "sit") },
        { "spinFall",     new ClipDef("spinFall",     36, 3.6,  false, 4, 1.0, "sit") }
    };
}

internal class CursorManager
{
    private readonly string dir;
    public readonly string DotPath;
    public readonly string PressPath;
    public string PawPath;
    public string PawPressPath;
    private readonly string backupFile;
    public bool DotApplied = false;
    private Color dotFill = Color.White;
    private double dotRatio = 0.16;
    private Color lastDotCurColor = Color.Empty;
    private double lastDotCurRatio = -1.0;
    private bool cachedPressDown = false;
    private bool cursorAppliedOnce = false;
    private bool pawStyle = true;
    private string pawCoat = "black";
    private string cursorStyleMode = "paw"; // "paw", "dot", "custom"
    private string customNormalPath = "";
    private string customPressPath = "";

    private static readonly Color PawBlack = Color.FromArgb(18, 18, 20);
    private static readonly Color WhitePawNormal = Color.FromArgb(0xA8, 0xB0, 0xBE);
    private static readonly Color OrangePawNormal = Color.FromArgb(0xEC, 0x8C, 0x34);
    private static readonly Color OrangePawPress = Color.FromArgb(0xC4, 0x59, 0x10);
    private static readonly float[,] PawToeCenters = {
        { 12.8f, 19.6f }, { 20.3f, 16.8f }, { 27.7f, 16.8f }, { 35.2f, 19.6f }
    };

    public CursorManager(string baseDir)
    {
        dir = Path.Combine(baseDir, "cursors");
        Directory.CreateDirectory(dir);
        DotPath = Path.Combine(dir, "white_dot.cur");
        PressPath = Path.Combine(dir, "white_dot_press.cur");
        UpdatePawPaths();
        backupFile = Path.Combine(dir, "original_arrow.txt");
        EnsureCurFiles();
    }

    public bool IsPawStyle { get { return cursorStyleMode == "paw"; } }
    public bool IsCustomStyle { get { return cursorStyleMode == "custom"; } }
    public string PawCoat { get { return pawCoat; } }
    public string ActiveCurPath
    {
        get
        {
            if (cursorStyleMode == "custom" && !string.IsNullOrEmpty(customNormalPath) && File.Exists(customNormalPath))
                return customNormalPath;
            return pawStyle ? PawPath : DotPath;
        }
    }
    private string ActivePressPath
    {
        get
        {
            if (cursorStyleMode == "custom")
            {
                if (!string.IsNullOrEmpty(customPressPath) && File.Exists(customPressPath)) return customPressPath;
                return ActiveCurPath;
            }
            return pawStyle ? PawPressPath : PressPath;
        }
    }

    private static string NormalizePawCoat(string c)
    {
        if (c == "white") return "white";
        if (c == "orange") return "orange";
        return "black";
    }

    private void UpdatePawPaths()
    {
        PawPath = Path.Combine(dir, "paw_" + pawCoat + ".cur");
        PawPressPath = Path.Combine(dir, "paw_" + pawCoat + "_press.cur");
    }

    private void WriteDotCur(string path, Color fill)
    {
        int cs = Native.GetSystemMetrics(13);
        if (cs < 24) cs = 24;
        if (cs > 128) cs = 32;
        using (Bitmap bmp = new Bitmap(cs, cs, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float d = (float)(cs * dotRatio);
                float x = (cs - d) * 0.5f, y = (cs - d) * 0.5f;
                using (Pen pen = new Pen(Color.FromArgb(125, 5, 5, 5), Math.Max(1.2f, cs * 0.032f)))
                using (SolidBrush br = new SolidBrush(fill))
                {
                    g.FillEllipse(br, x, y, d, d);
                    g.DrawEllipse(pen, x, y, d, d);
                }
            }
            SaveCurBitmap(path, bmp, cs / 2, cs / 2);
        }
    }

    // 4-toe paw print (4 main digital pads + metacarpal pad, no dewclaw), color matched to the cat's coat.
    // Single-layer solid bean fills + hairline white halo (clean at 32px, no hollow ring look):
    // - black:  normal solid ink #121214, pressed inverted white heart with black inner stroke.
    // - white:  normal silver-mist #A8B0BE (fur shadow tone, readable on white & dark), pressed solid ink #121214.
    // - orange: normal warm orange #EC8C34 (sampled from orange sprite), pressed deeper orange #C45910.
    // Click hotspot sits at the pad center (24, 32) in the 48x48 reference grid.
    private void WritePawCur(string path, bool press, string coatKey)
    {
        string ck = NormalizePawCoat(coatKey);
        int cs = Native.GetSystemMetrics(13);
        if (cs < 24) cs = 24;
        if (cs > 128) cs = 48;
        int hotX = (int)Math.Round(cs * (24.0 / 48.0));
        int hotY = (int)Math.Round(cs * (32.0 / 48.0));
        using (Bitmap bmp = new Bitmap(cs, cs, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float s = cs / 48f;
                float grow = 0.45f;
                float padHaloW = 1.8f;

                using (GraphicsPath pad = PawPadPath(s))
                {
                    using (SolidBrush wb = new SolidBrush(Color.White))
                        FillPawToes(g, wb, s, grow);
                    using (Pen wp = new Pen(Color.White, padHaloW * s)) { wp.LineJoin = LineJoin.Round; g.DrawPath(wp, pad); }

                    if (press && ck == "black")
                    {
                        using (SolidBrush wb = new SolidBrush(Color.White))
                        {
                            FillPawToes(g, wb, s, 0f);
                            g.FillPath(wb, pad);
                        }
                        using (Pen tp = new Pen(PawBlack, 1.4f * s)) { tp.Alignment = PenAlignment.Inset; tp.LineJoin = LineJoin.Round; StrokePawToes(g, tp, s); }
                        using (Pen pp = new Pen(PawBlack, 2.0f * s)) { pp.Alignment = PenAlignment.Inset; pp.LineJoin = LineJoin.Round; g.DrawPath(pp, pad); }
                    }
                    else
                    {
                        Color body = press
                            ? (ck == "orange" ? OrangePawPress : PawBlack)
                            : (ck == "white" ? WhitePawNormal : (ck == "orange" ? OrangePawNormal : PawBlack));
                        using (SolidBrush bb = new SolidBrush(body))
                        {
                            FillPawToes(g, bb, s, 0f);
                            g.FillPath(bb, pad);
                        }
                    }
                }
            }
            SaveCurBitmap(path, bmp, hotX, hotY);
        }
    }

    private static void FillPawToes(Graphics g, Brush b, float s, float grow)
    {
        float r = 2.95f + grow;
        for (int i = 0; i < 4; i++)
            g.FillEllipse(b, (PawToeCenters[i, 0] - r) * s, (PawToeCenters[i, 1] - r) * s, r * 2f * s, r * 2f * s);
    }

    private static void StrokePawToes(Graphics g, Pen p, float s)
    {
        float r = 2.95f;
        for (int i = 0; i < 4; i++)
            g.DrawEllipse(p, (PawToeCenters[i, 0] - r) * s, (PawToeCenters[i, 1] - r) * s, r * 2f * s, r * 2f * s);
    }

    private static PointF PPt(float s, float x, float y) { return new PointF(x * s, y * s); }

    private static GraphicsPath PawPadPath(float s)
    {
        GraphicsPath p = new GraphicsPath();
        PointF P0 = PPt(s, 24f, 24.4f), C1 = PPt(s, 29.2f, 23.8f), C2 = PPt(s, 35.4f, 26.8f), P1 = PPt(s, 35.4f, 32.0f);
        PointF C3 = PPt(s, 35.4f, 37.2f), C4 = PPt(s, 30.6f, 40.4f), P2 = PPt(s, 24f, 40.4f);
        PointF C5 = PPt(s, 17.4f, 40.4f), C6 = PPt(s, 12.6f, 37.2f), P3 = PPt(s, 12.6f, 32.0f);
        PointF C7 = PPt(s, 12.6f, 26.8f), C8 = PPt(s, 18.8f, 23.8f);
        p.StartFigure();
        p.AddBezier(P0, C1, C2, P1);
        p.AddBezier(P1, C3, C4, P2);
        p.AddBezier(P2, C5, C6, P3);
        p.AddBezier(P3, C7, C8, P0);
        p.CloseFigure();
        return p;
    }

    public static void WriteCurBitmapStatic(string path, Bitmap bmp, int hotX, int hotY)
    {
        SaveCurBitmap(path, bmp, hotX, hotY);
    }

    private static void SaveCurBitmap(string path, Bitmap bmp, int hotX, int hotY)
    {
        int cs = bmp.Width;
        if (bmp.Height != cs)
        {
            using (Bitmap sq = new Bitmap(cs, cs, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(sq)) g.DrawImage(bmp, 0, 0, cs, cs);
                SaveCurBitmap(path, sq, hotX, hotY);
            }
            return;
        }
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, cs, cs), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] raw = new byte[stride * cs];
        Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
        bmp.UnlockBits(bd);

        int maskRow = ((cs + 31) / 32) * 4;
        int xorBytes = cs * cs * 4;
        int imgBytes = 40 + xorBytes + maskRow * cs;
        using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0); bw.Write((ushort)2); bw.Write((ushort)1);
            bw.Write((byte)(cs >= 256 ? 0 : cs));
            bw.Write((byte)(cs >= 256 ? 0 : cs));
            bw.Write((byte)0); bw.Write((byte)0);
            bw.Write((ushort)hotX); bw.Write((ushort)hotY);
            bw.Write((uint)imgBytes); bw.Write((uint)22);
            // BITMAPINFOHEADER
            bw.Write((uint)40); bw.Write(cs); bw.Write(cs * 2);
            bw.Write((ushort)1); bw.Write((ushort)32); bw.Write((uint)0);
            bw.Write((uint)xorBytes); bw.Write(0); bw.Write(0); bw.Write((uint)0); bw.Write((uint)0);
            for (int yy = cs - 1; yy >= 0; yy--)
            {
                for (int xx = 0; xx < cs; xx++)
                {
                    int i = yy * stride + xx * 4;
                    bw.Write(raw[i]); bw.Write(raw[i + 1]); bw.Write(raw[i + 2]); bw.Write(raw[i + 3]);
                }
            }
            for (int yy = 0; yy < cs; yy++) bw.Write(new byte[maskRow]);
        }
    }

    private void EnsureCurFiles()
    {
        bool dotDirty = lastDotCurColor != dotFill || Math.Abs(lastDotCurRatio - dotRatio) > 1e-6
            || !File.Exists(DotPath) || !File.Exists(PressPath);
        if (dotDirty)
        {
            WriteDotCur(DotPath, dotFill);
            WriteDotCur(PressPath, Color.FromArgb(0xE9, 0xB5, 0x3A));
            lastDotCurColor = dotFill;
            lastDotCurRatio = dotRatio;
        }
        // Paw bitmaps use fixed coat palettes: write once on disk and never rewrite on slider ticks
        string[] coats = { "white", "black", "orange" };
        foreach (string c in coats)
        {
            string pN = Path.Combine(dir, "paw_" + c + ".cur");
            if (!File.Exists(pN)) WritePawCur(pN, false, c);
            string pP = Path.Combine(dir, "paw_" + c + "_press.cur");
            if (!File.Exists(pP)) WritePawCur(pP, true, c);
        }
    }

    public void SetStyle(Color dotColorValue, double ratio)
    {
        SetStyle(dotColorValue, ratio, pawStyle, pawCoat);
    }

    public void SetStyle(Color dotColorValue, double ratio, bool usePaw)
    {
        SetStyle(dotColorValue, ratio, usePaw, pawCoat);
    }

    public void SetStyle(Color dotColorValue, double ratio, bool usePaw, string coatKey)
    {
        dotFill = dotColorValue;
        dotRatio = Math.Max(0.08, Math.Min(0.32, ratio));
        pawStyle = usePaw;
        cursorStyleMode = usePaw ? "paw" : "dot";
        pawCoat = NormalizePawCoat(coatKey);
        UpdatePawPaths();
        EnsureCurFiles();
        if (DotApplied) { ApplyDot(); }
    }

    public void SetCustomCursor(string normalAbsPath, string pressAbsPath)
    {
        customNormalPath = normalAbsPath ?? "";
        customPressPath = pressAbsPath ?? "";
        cursorStyleMode = "custom";
        pawStyle = false;
        cachedPressDown = false; // force refresh on next Apply/PressState
        if (DotApplied) ApplyDot();
    }

    public string ReadOriginalArrow()
    {
        if (File.Exists(backupFile))
        {
            string s = File.ReadAllText(backupFile, System.Text.Encoding.UTF8).Trim();
            if (s.Length > 0) return s;
        }
        return @"C:\Windows\cursors\aero_arrow.cur";
    }

    private void WriteArrowRegistry(string value)
    {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Control Panel\\Cursors", true))
        {
            if (k != null) k.SetValue("Arrow", value, RegistryValueKind.ExpandString);
        }
        Native.SystemParametersInfo(Native.SPI_SETCURSORS, 0, IntPtr.Zero, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
    }

    public void ApplyDot()
    {
        string activePath = ActiveCurPath;
        string current = "";
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Control Panel\\Cursors", false))
        {
            if (k != null) current = (k.GetValue("Arrow", "") as string) ?? "";
        }
        if (!current.Equals(activePath, StringComparison.OrdinalIgnoreCase))
        {
            if (!File.Exists(backupFile) && !current.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
            {
                File.WriteAllText(backupFile, current.Length > 0 ? current : @"C:\Windows\cursors\aero_arrow.cur", System.Text.Encoding.UTF8);
            }
            else if (!File.Exists(backupFile))
            {
                File.WriteAllText(backupFile, @"C:\Windows\cursors\aero_arrow.cur", System.Text.Encoding.UTF8);
            }
            WriteArrowRegistry(activePath);
        }
        DotApplied = true;
        ForceSetPressState(false);
    }

    public void SetPressState(bool down)
    {
        if (!DotApplied) return;
        if (cursorAppliedOnce && cachedPressDown == down) return; // dedupe repeated calls: no reload/broadcast
        ForceSetPressState(down);
    }

    private void ForceSetPressState(bool down)
    {
        try
        {
            string p = down ? ActivePressPath : ActiveCurPath;
            IntPtr h = Native.LoadCursorFromFile(p);
            if (h != IntPtr.Zero)
            {
                Native.SetSystemCursor(h, Native.OCR_NORMAL);
                cachedPressDown = down;
                cursorAppliedOnce = true;
            }
        }
        catch { }
    }

    public void RestoreOriginal()
    {
        string orig = ReadOriginalArrow();
        string current = "";
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Control Panel\\Cursors", false))
        {
            if (k != null) current = (k.GetValue("Arrow", "") as string) ?? "";
        }
        if (!current.Equals(orig, StringComparison.OrdinalIgnoreCase)) WriteArrowRegistry(orig);
        DotApplied = false;
        cursorAppliedOnce = false;
        cachedPressDown = false;
        try
        {
            string p = orig.Length > 0 && File.Exists(orig) ? orig : @"C:\Windows\cursors\aero_arrow.cur";
            IntPtr h = Native.LoadCursorFromFile(p);
            if (h != IntPtr.Zero) Native.SetSystemCursor(h, Native.OCR_NORMAL);
        }
        catch { }
    }
}
