using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;

/// <summary>
/// Portal coat-swap cutscene ("传送门换肤") with dual-cat brawl and "老吴老吴老吴" barks.
/// Uses original CatRig-baked PNG sequences from an independent cache (never shared frameCache),
/// bottom-scan alpha ground anchoring, 2.5D depth sorting, vector portal rift and beat-synced speech bubbles.
/// Inspiration & original cat sprites & sound samples: Cat Cursor by Bitan Paul.
/// </summary>
internal sealed class PortalFx
{
    internal bool Active;
    internal double Time;
    internal string FromCoat = "white";
    internal string ToCoat = "orange";
    internal string QueuedCoat = null;
    internal bool PortalEnabled = true;
    internal bool PortalSoundEnabled = true;
    internal bool MuteSoundsForTest = false;
    internal PetAudio AudioSink = null; // when set, plays slot sounds (respecting custom sound slots); MuteSoundsForTest still gates it

    internal const double TotalDuration = 4.55;
    internal const double CommitTime = 3.95;

    private const float PortX = 228f;      // portal center X in 300x300 logical canvas
    private const float PortGroundY = 242f; // portal floor line in logical canvas
    private const float GY = 246f;          // main brawl floor line

    private sealed class PFrame
    {
        public Bitmap Bmp;
        public float BottomY;
    }

    private readonly string framesDir, soundsDir;
    private readonly Dictionary<string, PFrame[]> cache = new Dictionary<string, PFrame[]>();

    private SoundPlayer sndUi = new SoundPlayer();
    private SoundPlayer sndClose = new SoundPlayer();
    private SoundPlayer sndBattle = new SoundPlayer();
    private MemoryStream msOpen, msClose, msBattle;
    private bool soundsLoaded = false;
    private bool openPlayed = false, battlePlayed = false, closePlayed = false, coatCommitted = false;

    private class Spark
    {
        public float X, Y, Vx, Vy, Life, MaxLife, Size;
        public Color Col;
        public int Kind;
    }
    private readonly List<Spark> sparks = new List<Spark>();
    private readonly Random rng = new Random();
    private float portalAngle = 0f;

    public PortalFx(string framesDir, string soundsDir)
    {
        this.framesDir = framesDir;
        this.soundsDir = soundsDir;
    }

    public void Begin(string fromCoat, string toCoat)
    {
        FromCoat = fromCoat;
        ToCoat = toCoat;
        QueuedCoat = null;
        Time = 0;
        Active = true;
        openPlayed = battlePlayed = closePlayed = coatCommitted = false;
        sparks.Clear();
        portalAngle = 0f;
        EnsureSounds();
        PlayUi(msOpen, ref openPlayed);
    }

    public void DisposeCache()
    {
        foreach (PFrame[] arr in cache.Values)
            foreach (PFrame f in arr) if (f != null && f.Bmp != null) f.Bmp.Dispose();
        cache.Clear();
    }

    public void DisposeAll()
    {
        DisposeCache();
        try { sndUi.Stop(); sndBattle.Stop(); sndClose.Stop(); } catch { }
        try { if (msOpen != null) msOpen.Dispose(); if (msClose != null) msClose.Dispose(); if (msBattle != null) msBattle.Dispose(); } catch { }
        try { sndUi.Dispose(); sndClose.Dispose(); sndBattle.Dispose(); } catch { }
    }

    private void EnsureSounds()
    {
        if (soundsLoaded) return;
        soundsLoaded = true;
        try
        {
            string pOpen = Path.Combine(soundsDir, "portal_open.wav");
            string pClose = Path.Combine(soundsDir, "portal_close.wav");
            string pBattle = Path.Combine(soundsDir, "laowu_battle.wav");
            if (File.Exists(pOpen)) msOpen = new MemoryStream(File.ReadAllBytes(pOpen));
            if (File.Exists(pClose)) msClose = new MemoryStream(File.ReadAllBytes(pClose));
            if (File.Exists(pBattle)) msBattle = new MemoryStream(File.ReadAllBytes(pBattle));
            if (msOpen != null) { sndUi.Stream = msOpen; sndUi.Load(); }
            if (msBattle != null) { sndBattle.Stream = msBattle; sndBattle.Load(); }
        }
        catch { }
    }

    internal bool VerifySoundsLoadable(out int openLen, out int battleLen)
    {
        EnsureSounds();
        openLen = msOpen != null ? (int)msOpen.Length : 0;
        battleLen = msBattle != null ? (int)msBattle.Length : 0;
        if (openLen <= 10000 || battleLen <= 50000) return false;
        try
        {
            SoundPlayer probe = new SoundPlayer();
            MemoryStream probeMs = new MemoryStream(File.ReadAllBytes(Path.Combine(soundsDir, "portal_close.wav")));
            probe.Stream = probeMs;
            probe.Load();
            probe.Dispose();
            probeMs.Dispose();
            return true;
        }
        catch { return false; }
    }

    private void PlayUi(MemoryStream ms, ref bool flag)
    {
        if (flag) return;
        flag = true;
        if (MuteSoundsForTest || !PortalSoundEnabled) return;
        if (AudioSink != null) { AudioSink.PlaySlot("portal_open", 1.0, 50); return; }
        if (ms == null) return;
        try { ms.Position = 0; sndUi.Stream = ms; sndUi.Play(); } catch { }
    }

    private void PlayBattle()
    {
        if (battlePlayed) return;
        battlePlayed = true;
        if (MuteSoundsForTest || !PortalSoundEnabled) return;
        if (AudioSink != null) { AudioSink.PlaySlot("laowu_battle", 1.0, 100); return; }
        if (msBattle == null) return;
        try { msBattle.Position = 0; sndBattle.Stream = msBattle; sndBattle.Play(); } catch { }
    }

    private void PlayClose()
    {
        if (closePlayed) return;
        closePlayed = true;
        if (MuteSoundsForTest || !PortalSoundEnabled) return;
        if (AudioSink != null) { AudioSink.PlaySlot("portal_close", 1.0, 50); return; }
        if (msClose == null) return;
        try { msClose.Position = 0; sndClose.Stream = msClose; sndClose.Play(); } catch { }
    }

    public void FinishImmediately(string targetCoat, Action<string> onCommitCoat)
    {
        string commitTo = targetCoat != null ? targetCoat : (QueuedCoat != null ? QueuedCoat : ToCoat);
        QueuedCoat = null;
        Active = false;
        DisposeCache();
        sparks.Clear();
        try { sndUi.Stop(); sndBattle.Stop(); sndClose.Stop(); } catch { }
        if (onCommitCoat != null && commitTo != null) onCommitCoat(commitTo);
    }

    public void Update(double dt, Action<string> onCommitCoat, Action<string> onFinishOrNext)
    {
        if (!Active) return;
        Time += dt;
        portalAngle += (float)(dt * 4.2);

        PlayUi(msOpen, ref openPlayed);
        if (Time >= 1.40) PlayBattle();
        if (Time >= 3.98) PlayClose();

        if (Time < 0.65 || (Time > 0.5 && Time < 1.35) || (Time >= 3.96 && Time < 4.32))
        {
            if (sparks.Count < 90 && rng.NextDouble() < Math.Min(1.0, dt * 38.0))
                SpawnPortalSpark(Time > 3.9 ? 4.0f : 2.6f);
        }
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            Spark sp = sparks[i];
            sp.Life -= (float)dt;
            if (sp.Life <= 0) { sparks.RemoveAt(i); continue; }
            sp.X += sp.Vx * (float)dt; sp.Y += sp.Vy * (float)dt;
            sp.Vx *= (float)Math.Pow(0.25, dt); sp.Vy *= (float)Math.Pow(0.4, dt);
            sp.Vy -= 12f * (float)dt;
        }

        if (Time >= CommitTime && !coatCommitted)
        {
            coatCommitted = true;
            if (onCommitCoat != null) onCommitCoat(ToCoat);
        }

        if (Time >= TotalDuration)
        {
            string next = QueuedCoat;
            QueuedCoat = null;
            Active = false;
            DisposeCache();
            sparks.Clear();
            if (onFinishOrNext != null) onFinishOrNext(next);
        }
    }

    private void SpawnPortalSpark(float strength)
    {
        double a = rng.NextDouble() * Math.PI * 2.0;
        float rx = 29f, ry = 62f, cy = PortGroundY - ry;
        float px = PortX + (float)Math.Cos(a) * rx;
        float py = cy + (float)Math.Sin(a) * ry;
        Color[] cols = new Color[] {
            Color.FromArgb(246, 198, 92), Color.FromArgb(130, 196, 255), Color.FromArgb(198, 150, 255), Color.FromArgb(255, 246, 218)
        };
        Spark sp = new Spark
        {
            X = px, Y = py,
            Vx = (float)Math.Cos(a) * 42f * strength,
            Vy = (float)Math.Sin(a) * 38f * strength - 14f,
            Life = 0.45f + (float)rng.NextDouble() * 0.45f,
            Size = 3.0f + (float)rng.NextDouble() * 3.5f,
            Col = cols[rng.Next(cols.Length)],
            Kind = rng.NextDouble() < 0.72 ? 0 : 1
        };
        sp.MaxLife = sp.Life;
        sparks.Add(sp);
    }

    private static float MeasureBottomY(Bitmap bmp)
    {
        try
        {
            int w = bmp.Width, h = bmp.Height;
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int stride = bd.Stride;
            byte[] row = new byte[stride];
            int found = h - 1;
            for (int y = h - 1; y >= 0; y--)
            {
                Marshal.Copy((IntPtr)(bd.Scan0.ToInt64() + (long)y * stride), row, 0, stride);
                bool any = false;
                for (int x = 0; x < w; x++)
                {
                    if (row[x * 4 + 3] > 52) { any = true; break; }
                }
                if (any) { found = y; break; }
            }
            bmp.UnlockBits(bd);
            return found;
        }
        catch { return 248f; }
    }

    private PFrame[] LoadClipDir(string coat, string clip, int dir8)
    {
        ClipDef def = Clips.All[clip];
        int d = def.NDirs == 4 ? (dir8 & ~1) : ((dir8 % 8 + 8) % 8);
        string key = coat + "|" + clip + "|" + d;
        PFrame[] arr;
        if (cache.TryGetValue(key, out arr)) return arr;
        arr = new PFrame[def.Count];
        string folder = Path.Combine(framesDir, coat);
        for (int i = 0; i < def.Count; i++)
        {
            string fp = Path.Combine(folder, string.Format("{0}_{1}_{2}.png", clip, d, i));
            Bitmap b = null;
            try { if (File.Exists(fp)) b = new Bitmap(fp); } catch { }
            arr[i] = new PFrame { Bmp = b, BottomY = b != null ? MeasureBottomY(b) : 248f };
        }
        cache[key] = arr;
        return arr;
    }

    private PFrame PickFrame(string coat, string clip, int dir8, double phase, bool wrap)
    {
        ClipDef def = Clips.All[clip];
        PFrame[] arr = LoadClipDir(coat, clip, dir8);
        double ph = (wrap || def.Loop) ? (phase - Math.Floor(phase)) : Math.Max(0, Math.Min(0.9999, phase));
        int idx = (int)(ph * def.Count);
        if (idx < 0) idx = 0;
        if (idx >= def.Count) idx = def.Count - 1;
        return arr[idx];
    }

    private static float SS(double a, double b, double t)
    {
        if (b <= a) return t >= b ? 1f : 0f;
        double u = Math.Max(0.0, Math.Min(1.0, (t - a) / (b - a)));
        return (float)(u * u * (3.0 - 2.0 * u));
    }

    private static float ElasticOpen(double u)
    {
        if (u <= 0) return 0f;
        if (u >= 1) return 1f;
        return (float)(1.0 - Math.Pow(2.0, -9.0 * u) * Math.Cos(u * Math.PI * 3.2));
    }

    private void DrawPortal(Graphics g, double open01, float winScale, bool frontLayer)
    {
        if (open01 <= 0.01) return;
        float a = (float)Math.Max(0, Math.Min(1, open01));
        float rx = 28f * a, ry = 64f * (0.35f + 0.65f * a);
        float cx = PortX, cy = PortGroundY - ry;

        if (!frontLayer)
        {
            for (int i = 5; i >= 1; i--)
            {
                float k = i / 5f;
                int al = (int)(14 * a * (1 - k * 0.65));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(al, 130, 105, 240)))
                    g.FillEllipse(b, (cx - 48 * k) * winScale, (PortGroundY - 8 * k) * winScale, 96 * k * winScale, 16 * k * winScale);
            }

            GraphicsState gs = g.Save();
            using (GraphicsPath clipP = new GraphicsPath())
            {
                clipP.AddEllipse((cx - rx) * winScale, (cy - ry) * winScale, rx * 2 * winScale, ry * 2 * winScale);
                g.SetClip(clipP);

                for (int r = 24; r >= 1; r--)
                {
                    float f = r / 24f;
                    float rrx = rx * f, rry = ry * f;
                    int cr = (int)(38 + 36 * (1 - f));
                    int cg = (int)(26 + 24 * (1 - f));
                    int cb = (int)(82 + 92 * (1 - f));
                    if (r < 4) { cr = 66; cg = 54; cb = 136; }
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(255, cr, cg, cb)))
                        g.FillEllipse(b, (cx - rrx) * winScale, (cy - rry) * winScale, rrx * 2 * winScale, rry * 2 * winScale);
                }

                Color[] armCols = {
                    Color.FromArgb(120, 130, 210, 255),
                    Color.FromArgb(110, 196, 145, 255),
                    Color.FromArgb(105, 255, 210, 120),
                    Color.FromArgb(110, 145, 240, 220),
                    Color.FromArgb(100, 255, 165, 210)
                };
                for (int arm = 0; arm < 5; arm++)
                {
                    List<PointF> pts = new List<PointF>();
                    float baseA = arm * (float)(Math.PI * 2 / 5) + portalAngle;
                    for (int s = 0; s <= 24; s++)
                    {
                        float t = s / 24f;
                        float th = baseA + t * 3.4f;
                        pts.Add(new PointF((cx + (float)Math.Cos(th) * rx * t * 0.95f) * winScale,
                                           (cy + (float)Math.Sin(th) * ry * t * 0.95f) * winScale));
                    }
                    using (Pen glowP = new Pen(Color.FromArgb(42, armCols[arm].R, armCols[arm].G, armCols[arm].B), 8f * winScale))
                    { glowP.StartCap = LineCap.Round; glowP.EndCap = LineCap.Round; g.DrawCurve(glowP, pts.ToArray(), 0.5f); }
                    using (Pen coreP = new Pen(armCols[arm], 2.4f * winScale))
                    { coreP.StartCap = LineCap.Round; coreP.EndCap = LineCap.Round; g.DrawCurve(coreP, pts.ToArray(), 0.5f); }
                }

                for (int st = 0; st < 14; st++)
                {
                    float sa = (float)(st * 2.399 + portalAngle * 0.7);
                    float sr = 0.15f + 0.75f * ((st * 37 % 100) / 100f);
                    float sx = (cx + (float)Math.Cos(sa) * rx * sr) * winScale;
                    float sy = (cy + (float)Math.Sin(sa) * ry * sr) * winScale;
                    int al = Math.Max(40, Math.Min(255, (int)(140 + 100 * Math.Sin(portalAngle * 2 + st))));
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(al, 255, 248, 225)))
                        g.FillEllipse(sb, sx - 1.3f * winScale, sy - 1.3f * winScale, 2.6f * winScale, 2.6f * winScale);
                }
            }
            g.Restore(gs);

            using (Pen outerGlow = new Pen(Color.FromArgb((int)(110 * a), 145, 120, 255), 9f * winScale))
                g.DrawEllipse(outerGlow, (cx - rx) * winScale, (cy - ry) * winScale, rx * 2 * winScale, ry * 2 * winScale);
            using (Pen creamRim = new Pen(Color.FromArgb((int)(245 * a), 255, 246, 226), 4.2f * winScale))
                g.DrawEllipse(creamRim, (cx - rx) * winScale, (cy - ry) * winScale, rx * 2 * winScale, ry * 2 * winScale);
            using (Pen innerRim = new Pen(Color.FromArgb((int)(215 * a), 122, 196, 255), 1.8f * winScale))
                g.DrawEllipse(innerRim, (cx - rx + 2) * winScale, (cy - ry + 2) * winScale, (rx - 2) * 2 * winScale, (ry - 2) * 2 * winScale);
        }
        else
        {
            using (Pen rimP = new Pen(Color.FromArgb((int)(225 * a), 255, 248, 232), 2.8f * winScale))
                g.DrawEllipse(rimP, (cx - rx) * winScale, (cy - ry) * winScale, rx * 2 * winScale, ry * 2 * winScale);
            using (SolidBrush mb = new SolidBrush(Color.FromArgb((int)(34 * a), 255, 222, 150)))
                g.FillEllipse(mb, (cx - rx * 0.9f) * winScale, (PortGroundY - 8f) * winScale, rx * 1.8f * winScale, 12f * winScale);
        }
    }

    private void DrawSprite(Graphics g, Bitmap bmp, float bottomYInBmp, float gx, float gy, float sizeMul, float rotDeg, float alpha, float winScale, bool drawShadow)
    {
        if (bmp == null || alpha <= 0.01f) return;
        // sizeMul = 1.0 means exact desktop 1x cat size (PNGs already baked at scale 1.45 on a 300x300 canvas)
        float sc = winScale * sizeMul;
        float dx = gx * winScale, dy = gy * winScale;
        if (drawShadow)
        {
            int sal = (int)Math.Max(0, Math.Min(255, alpha * 0.20f * 255f));
            float sw = 92f * sizeMul * winScale, sh = 14f * sizeMul * winScale;
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(sal, 25, 25, 35)))
                g.FillEllipse(sb, dx - sw * 0.5f, gy * winScale - sh * 0.45f, sw, sh);
        }
        GraphicsState gs = g.Save();
        g.TranslateTransform(dx, dy);
        if (Math.Abs(rotDeg) > 0.01f) g.RotateTransform(rotDeg);
        float x0 = -150f * sc, y0 = -bottomYInBmp * sc;
        using (ImageAttributes ia = new ImageAttributes())
        {
            ColorMatrix cm = new ColorMatrix();
            cm.Matrix33 = Math.Max(0f, Math.Min(1f, alpha));
            ia.SetColorMatrix(cm);
            g.DrawImage(bmp, new Rectangle((int)Math.Round(x0), (int)Math.Round(y0), (int)Math.Round(bmp.Width * sc), (int)Math.Round(bmp.Height * sc)),
                0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, ia);
        }
        g.Restore(gs);
    }

    private void DrawCat(Graphics g, string coat, string clip, int dir8, double phase, float gx, float gy, float sizeMul, float rotDeg, float alpha, float winScale, bool drawShadow, bool wrap = true)
    {
        PFrame pf = PickFrame(coat, clip, dir8, phase, wrap);
        if (pf == null || pf.Bmp == null) return;
        DrawSprite(g, pf.Bmp, pf.BottomY, gx, gy, sizeMul, rotDeg, alpha, winScale, drawShadow);
    }

    private void DrawStar(Graphics g, float cx, float cy, float r, float rotRad, Color fill, Color stroke, float winScale, int points)
    {
        PointF[] pts = new PointF[points * 2];
        for (int i = 0; i < pts.Length; i++)
        {
            float rr = (i % 2 == 0) ? r : r * 0.44f;
            float a = rotRad + i * (float)Math.PI / points;
            pts[i] = new PointF((cx + (float)Math.Cos(a) * rr) * winScale, (cy + (float)Math.Sin(a) * rr) * winScale);
        }
        using (SolidBrush b = new SolidBrush(fill)) g.FillPolygon(b, pts);
        if (stroke.A > 0)
            using (Pen p = new Pen(stroke, 1.1f * winScale)) { p.LineJoin = LineJoin.Round; g.DrawPolygon(p, pts); }
    }

    private void DrawDizzyStars(Graphics g, float hx, float topY, double clock, float winScale, float alpha)
    {
        int al = (int)(Math.Max(0, Math.Min(1, alpha)) * 255);
        for (int i = 0; i < 3; i++)
        {
            double a = clock * 5.5 + i * (Math.PI * 2 / 3);
            float sx = hx + (float)Math.Cos(a) * 18f;
            float sy = topY + (float)Math.Sin(a) * 4.8f;
            DrawStar(g, sx, sy, 5.2f, (float)clock * 3f, Color.FromArgb(al, 250, 204, 62), Color.FromArgb(al, 214, 142, 24), winScale, 5);
        }
    }

    private void DrawImpactBurst(Graphics g, float cx, float cy, double t, float winScale, float strength)
    {
        float pulse = (float)(0.8 + 0.2 * Math.Sin(t * 55)) * strength;
        DrawStar(g, cx, cy, 11f * pulse, (float)t * 7f, Color.FromArgb(242, 255, 214, 84), Color.FromArgb(235, 232, 126, 26), winScale, 4);
        using (Pen p = new Pen(Color.FromArgb(230, 238, 128, 32), 2f * winScale))
        {
            p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3 + t * 2.5;
                float x1 = cx + (float)Math.Cos(a) * 12 * pulse, y1 = cy + (float)Math.Sin(a) * 12 * pulse;
                float x2 = cx + (float)Math.Cos(a) * 20 * pulse, y2 = cy + (float)Math.Sin(a) * 20 * pulse;
                g.DrawLine(p, x1 * winScale, y1 * winScale, x2 * winScale, y2 * winScale);
            }
        }
    }

    private void DrawSwooshes(Graphics g, float cx, float cy, float radiusX, float radiusY, double clock, float winScale, int count)
    {
        using (Pen p = new Pen(Color.FromArgb(150, 236, 230, 218), 2.2f * winScale))
        {
            p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
            for (int i = 0; i < count; i++)
            {
                double a0 = clock * 9.0 + i * (Math.PI * 2.0 / count);
                RectangleF arcR = new RectangleF((cx - radiusX) * winScale, (cy - radiusY) * winScale, radiusX * 2 * winScale, radiusY * 2 * winScale);
                g.DrawArc(p, arcR, (float)(a0 * 180 / Math.PI), 34f);
            }
        }
    }

    public void Draw(Graphics g, int winPx, bool appleStyle)
    {
        if (!Active) return;
        float wS = winPx / 300f;
        double open01 = 0;
        if (Time < 0.50) open01 = ElasticOpen(Math.Max(0, (Time - 0.04) / 0.46));
        else if (Time < 3.98) open01 = 1.0;
        else open01 = 1.0 - SS(3.98, 4.32, Time);

        GraphicsState allGs = g.Save();
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        DrawPortal(g, open01, wS, false);

        if (Time < 0.50)
        {
            // Phase 1: portal opens on right; old cat steps left out of the way and turns toward portal
            float back = SS(0.03, 0.42, Time);
            float ox = 132f - 64f * back; // 132 -> 68
            bool walking = back > 0.04f && back < 0.96f;
            DrawCat(g, FromCoat, walking ? "walk" : "idle", walking ? 6 : 2, Time * 2.3, ox, PortGroundY, 0.94f, 0f, 1f, wS, true);
        }
        else if (Time < 1.40)
        {
            // Phase 2: new cat steps out of portal (x=PortX) to x=166, facing left toward old cat at x=68
            float wp = SS(0.52, 1.32, Time);
            float nx = PortX - (PortX - 166f) * wp;
            float nAlpha = 0.18f + 0.82f * SS(0.50, 0.96, Time);
            float nSize = 0.86f + 0.06f * wp;
            DrawCat(g, FromCoat, "idle", 2, Time * 1.2, 68f, PortGroundY, 0.94f, 0f, 1f, wS, true);
            DrawCat(g, ToCoat, "walk", 6, (Time - 0.5) * 2.3, nx, PortGroundY, nSize, 0f, nAlpha, wS, true);
        }
        else if (Time < 3.60)
        {
            double bt = Time - 1.40; // 0..2.2s fight; left speaker = FromCoat(old), right speaker = ToCoat(new)
            if (bt < 0.34)
            {
                // A: Old cat (left) slaps new cat (right) -> right bubble "老吴——！" is old cat at 1.40? (left pan old cat barks, then slaps!)
                float fr = (float)(bt / 0.34);
                float k = (float)Math.Sin(fr * Math.PI);
                float ox = 62f + 8f * k, nx = 166f + 10f * k, nRot = 8f * k;
                DrawCat(g, ToCoat, "idle", 6, Time, nx, GY, 0.92f, nRot, 1f, wS, true);
                DrawCat(g, FromCoat, "pawRight", 2, 0.04 + 0.50 * k, ox, GY, 0.94f, -3f * k, 1f, wS, true, false);
                if (bt > 0.05 && bt < 0.27) DrawImpactBurst(g, nx - 26f, GY - 78f, bt, wS, 1.0f);
            }
            else if (bt < 0.60)
            {
                // B: New cat counter-slaps old cat
                float fr = (float)((bt - 0.34) / 0.26);
                float k = (float)Math.Sin(fr * Math.PI);
                float ox = 62f - 10f * k, nx = 164f - 8f * k;
                DrawCat(g, FromCoat, "idle", 2, Time, ox, GY, 0.92f, -8f * k, 1f, wS, true);
                DrawCat(g, ToCoat, "pawLeft", 6, 0.04 + 0.50 * k, nx, GY, 0.94f, 3f * k, 1f, wS, true, false);
                if (bt > 0.38 && bt < 0.56) DrawImpactBurst(g, ox + 26f, GY - 78f, bt, wS, 1.0f);
            }
            else if (bt < 1.00)
            {
                // C: Tumble chase whirlwind (t=2.00..2.40, "老吴！老吴！")
                float u = (float)((bt - 0.60) / 0.40);
                double ang = u * Math.PI * 4.2;
                float ox = 104f + (float)Math.Cos(ang) * 30f, oy = GY - 8f + (float)Math.Sin(ang) * 10f;
                float nx = 104f - (float)Math.Cos(ang) * 30f, ny = GY - 8f - (float)Math.Sin(ang) * 10f;
                DrawSwooshes(g, 104f, GY - 46f, 44f, 28f, bt, wS, 3);
                if (oy <= ny)
                {
                    DrawCat(g, FromCoat, "roll", 2, bt * 3.2, ox, oy, 0.86f, (float)Math.Sin(ang) * 14f, 1f, wS, false);
                    DrawCat(g, ToCoat, "roll", 6, bt * 3.2 + 0.5, nx, ny, 0.86f, -(float)Math.Sin(ang) * 14f, 1f, wS, false);
                }
                else
                {
                    DrawCat(g, ToCoat, "roll", 6, bt * 3.2 + 0.5, nx, ny, 0.86f, -(float)Math.Sin(ang) * 14f, 1f, wS, false);
                    DrawCat(g, FromCoat, "roll", 2, bt * 3.2, ox, oy, 0.86f, (float)Math.Sin(ang) * 14f, 1f, wS, false);
                }
            }
            else if (bt < 1.36)
            {
                // D: Stand-off big slaps on the long "老吴——！" bark (right/new cat yells at t=2.40 & swats!)
                double st = bt - 1.00;
                bool newAttacks = st < 0.18;
                float fr = (float)(newAttacks ? st / 0.18 : (st - 0.18) / 0.18);
                float k = (float)Math.Sin(fr * Math.PI);
                float ox = 64f, nx = 162f;
                string lClip = "idle", rClip = "idle"; double lPh = Time, rPh = Time;
                float lRot = 0f, rRot = 0f, burstX = 0f;
                if (newAttacks) { rClip = "pawLeft"; rPh = 0.04 + 0.50 * k; nx -= 10f * k; ox -= 12f * k; lRot = -8f * k; burstX = ox + 26f; }
                else { lClip = "pawRight"; lPh = 0.04 + 0.50 * k; ox += 10f * k; nx += 12f * k; rRot = 8f * k; burstX = nx - 26f; }
                DrawCat(g, FromCoat, lClip, 2, lPh, ox, GY, 0.92f, lRot, 1f, wS, true, false);
                DrawCat(g, ToCoat, rClip, 6, rPh, nx, GY, 0.92f, rRot, 1f, wS, true, false);
                if (k > 0.32f) DrawImpactBurst(g, burstX, GY - 78f, bt, wS, 1.1f);
            }
            else if (bt < 1.94)
            {
                // E1: Triple "老吴老吴老吴" beat-synced paw attacks at t = 2.76, 2.94, 3.13 (never use meow: it bakes a MEOW comic bubble)
                float ox = 64f, nx = 160f, lRot = 0f, rRot = 0f;
                float bX = -1f, bY = GY - 80f, bStr = 1.0f;
                bool showBurst = false;

                if (Time < 2.94)
                {
                    float u = (float)((Time - 2.76) / 0.18);
                    float k = (float)Math.Sin(Math.Max(0, Math.Min(1, u)) * Math.PI);
                    nx += 12f * k; rRot = 9f * k;
                    DrawCat(g, ToCoat, "idle", 6, Time, nx, GY, 0.92f, rRot, 1f, wS, true);
                    DrawCat(g, FromCoat, "pawRight", 2, 0.04 + 0.50 * k, ox + 10f * k, GY, 0.94f, -3f * k, 1f, wS, true, false);
                    bX = nx - 26f; showBurst = k > 0.32f;
                }
                else if (Time < 3.13)
                {
                    float u = (float)((Time - 2.94) / 0.19);
                    float k = (float)Math.Sin(Math.Max(0, Math.Min(1, u)) * Math.PI);
                    ox -= 12f * k; lRot = -9f * k;
                    DrawCat(g, FromCoat, "idle", 2, Time, ox, GY, 0.92f, lRot, 1f, wS, true);
                    DrawCat(g, ToCoat, "pawLeft", 6, 0.04 + 0.50 * k, nx - 10f * k, GY, 0.94f, 3f * k, 1f, wS, true, false);
                    bX = ox + 26f; showBurst = k > 0.32f;
                }
                else
                {
                    float u = (float)((Time - 3.13) / 0.21);
                    float k = (float)Math.Sin(Math.Max(0, Math.Min(1, u)) * Math.PI);
                    nx += 16f * k; rRot = 13f * k;
                    DrawCat(g, ToCoat, "idle", 6, Time, nx, GY, 0.92f, rRot, 1f, wS, true);
                    DrawCat(g, FromCoat, "pawBoth", 2, 0.04 + 0.50 * k, ox + 12f * k, GY, 0.94f, -4f * k, 1f, wS, true, false);
                    bX = nx - 24f; bStr = 1.35f; showBurst = k > 0.28f;
                }

                if (showBurst && bX > 0) DrawImpactBurst(g, bX, bY, Time, wS, bStr);
            }
            else
            {
                // E2: Both sit dazed with orbiting yellow stars (t=3.34..3.60)
                float s = SS(1.94, 2.04, bt);
                float ox = 88f - 24f * s, nx = 134f + 32f * s;
                DrawCat(g, FromCoat, "sit", 2, Time * 0.8, ox, GY, 0.94f, 0f, 1f, wS, true);
                DrawCat(g, ToCoat, "sit", 6, Time * 0.8, nx, GY, 0.94f, 0f, 1f, wS, true);
                DrawDizzyStars(g, ox + 4f, GY - 106f, Time, wS, s);
                DrawDizzyStars(g, nx - 4f, GY - 106f, Time + 0.5, wS, s);
            }

            // Beat-synced "老吴" speech bubbles matching laowu_battle.wav stereo channels
            // Left bubble = FromCoat(old, left speaker), right bubble = ToCoat(new, right speaker)
            string bTxt = null; float bCx = 88f; double b0 = 0, b1 = 0;
            if (Time >= 1.40 && Time < 1.76) { bTxt = "老吴——！"; bCx = 86f; b0 = 1.40; b1 = 1.76; }
            else if (Time >= 1.76 && Time < 2.00) { bTxt = "老吴！"; bCx = 174f; b0 = 1.76; b1 = 2.00; }
            else if (Time >= 2.00 && Time < 2.40) { bTxt = "老吴！老吴！"; bCx = 86f; b0 = 2.00; b1 = 2.40; }
            else if (Time >= 2.40 && Time < 2.76) { bTxt = "老吴——！"; bCx = 172f; b0 = 2.40; b1 = 2.76; }
            else if (Time >= 2.76 && Time < 2.94) { bTxt = "老吴！"; bCx = 82f; b0 = 2.76; b1 = 2.94; }
            else if (Time >= 2.94 && Time < 3.13) { bTxt = "老吴！"; bCx = 176f; b0 = 2.94; b1 = 3.13; }
            else if (Time >= 3.13 && Time < 3.52) { bTxt = "老吴！老吴！"; bCx = 86f; b0 = 3.13; b1 = 3.52; }
            if (bTxt != null)
            {
                double edge = Math.Min(Math.Min(1.0, (Time - b0) * 18.0), Math.Min(1.0, (b1 - Time) * 18.0));
                int al = (int)(235 * Math.Max(0, Math.Min(1, edge)));
                ActionFx.DrawBubble(g, bTxt, bCx, 36f, Color.FromArgb(al, 214, 72, 38), appleStyle);
            }
        }
        else
        {
            // Phase 4: old cat dizzily walks along higher 2.5D arc BEHIND new cat into right portal; new cat stays center-stage
            double wu = Math.Max(0, Math.Min(1, (Time - 3.52) / 0.56));
            float depthArc = (float)Math.Sin(wu * Math.PI);
            float ox = 60f + (PortX - 60f) * (float)Math.Pow(wu, 0.88);
            float ogy = PortGroundY - 40f * depthArc;
            float fadeIn = SS(3.90, 4.08, Time);
            float oAlpha = 1f - fadeIn;
            float oSize = 0.92f * (1f - 0.10f * depthArc) * (1f - 0.40f * fadeIn);
            float oRot = (float)Math.Sin(Time * 28) * 9f * (1f - fadeIn);

            if (oAlpha > 0.01f)
            {
                DrawCat(g, FromCoat, "walk", 2, (Time - 3.52) * 2.9, ox, ogy, oSize, oRot, oAlpha, wS, true);
                DrawDizzyStars(g, ox, ogy - 106f * oSize - 2f, Time, wS, oAlpha);
            }

            // New cat stands proudly center-stage facing viewer (slightly forward/right so old cat's arc is clearly visible)
            float nxNew = 172f - 12f * SS(3.60, 4.20, Time);
            float ngy = GY + 3f;
            DrawCat(g, ToCoat, "idle", 0, Time * 1.1, nxNew, ngy, 0.96f, 0f, 1f, wS, true);
        }

        DrawPortal(g, open01, wS, true);

        for (int i = 0; i < sparks.Count; i++)
        {
            Spark sp = sparks[i];
            float lifeK = Math.Max(0f, Math.Min(1f, sp.Life / Math.Max(0.05f, sp.MaxLife)));
            int al = (int)(240 * lifeK);
            if (sp.Kind == 0)
                DrawStar(g, sp.X, sp.Y, sp.Size * (0.5f + 0.5f * lifeK), sp.Life * 5f, Color.FromArgb(al, sp.Col.R, sp.Col.G, sp.Col.B), Color.Transparent, wS, 4);
            else
                using (SolidBrush b = new SolidBrush(Color.FromArgb(al, sp.Col.R, sp.Col.G, sp.Col.B)))
                    g.FillEllipse(b, (sp.X - sp.Size * 0.4f) * wS, (sp.Y - sp.Size * 0.4f) * wS, sp.Size * 0.8f * wS, sp.Size * 0.8f * wS);
        }

        g.Restore(allGs);
    }
}
