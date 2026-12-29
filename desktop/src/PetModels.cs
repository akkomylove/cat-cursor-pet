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
        { "loading", new ClipDef("loading", 16, 3.2,  true,  4, 1.3, null) },
        { "drag",    new ClipDef("drag",    16, 1.4,  true,  8, 1.0, null) },
        { "roll",    new ClipDef("roll",    20, 2.6,  false, 4, 1.0, "sit") },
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
    private readonly string backupFile;
    public bool DotApplied = false;
    private Color dotFill = Color.White;
    private double dotRatio = 0.16;

    public CursorManager(string baseDir)
    {
        dir = Path.Combine(baseDir, "cursors");
        Directory.CreateDirectory(dir);
        DotPath = Path.Combine(dir, "white_dot.cur");
        PressPath = Path.Combine(dir, "white_dot_press.cur");
        backupFile = Path.Combine(dir, "original_arrow.txt");
        EnsureCurFiles();
    }

    private void WriteCur(string path, Color fill)
    {
        int cs = Native.GetSystemMetrics(13);
        if (cs < 24) cs = 24;
        if (cs > 128) cs = 32;
        Bitmap bmp = new Bitmap(cs, cs, PixelFormat.Format32bppArgb);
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
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, cs, cs), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] raw = new byte[stride * cs];
        Marshal.Copy(bd.Scan0, raw, 0, raw.Length);
        bmp.UnlockBits(bd);
        bmp.Dispose();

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
            bw.Write((ushort)(cs / 2)); bw.Write((ushort)(cs / 2));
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
        WriteCur(DotPath, dotFill);
        WriteCur(PressPath, Color.FromArgb(0xE9, 0xB5, 0x3A));
    }

    public void SetStyle(Color dotColorValue, double ratio)
    {
        dotFill = dotColorValue;
        dotRatio = Math.Max(0.08, Math.Min(0.32, ratio));
        EnsureCurFiles();
        if (DotApplied) { ApplyDot(); SetPressState(false); }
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
        string current = "";
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Control Panel\\Cursors", false))
        {
            if (k != null) current = (k.GetValue("Arrow", "") as string) ?? "";
        }
        if (!current.Equals(DotPath, StringComparison.OrdinalIgnoreCase))
        {
            if (!File.Exists(backupFile) && !current.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
            {
                File.WriteAllText(backupFile, current.Length > 0 ? current : @"C:\Windows\cursors\aero_arrow.cur", System.Text.Encoding.UTF8);
            }
            else if (!File.Exists(backupFile))
            {
                File.WriteAllText(backupFile, @"C:\Windows\cursors\aero_arrow.cur", System.Text.Encoding.UTF8);
            }
            WriteArrowRegistry(DotPath);
        }
        DotApplied = true;
        SetPressState(false);
    }

    public void SetPressState(bool down)
    {
        if (!DotApplied) return;
        try
        {
            string p = down ? PressPath : DotPath;
            IntPtr h = Native.LoadCursorFromFile(p);
            if (h != IntPtr.Zero) Native.SetSystemCursor(h, Native.OCR_NORMAL);
        }
        catch { }
    }

    public void RestoreOriginal()
    {
        string orig = ReadOriginalArrow();
        WriteArrowRegistry(orig);
        DotApplied = false;
        try
        {
            string p = orig.Length > 0 && File.Exists(orig) ? orig : @"C:\Windows\cursors\aero_arrow.cur";
            IntPtr h = Native.LoadCursorFromFile(p);
            if (h != IntPtr.Zero) Native.SetSystemCursor(h, Native.OCR_NORMAL);
        }
        catch { }
    }
}
