using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

internal static class ActionFx
{
    public static bool IsProcedural(string clip)
    {
        return clip == "drag" || IsNewTrick(clip);
    }

    public static bool IsNewTrick(string clip)
    {
        return clip == "roll" || clip == "bellyRub" || clip == "tailWag" || clip == "eat";
    }

    // Maps a logical procedural frame index (0..maxIdx-1) to an on-disk base sprite PNG.
    public static string BaseFramePath(string framesDir, string coat, string clip, int idx, int maxIdx, int dir8)
    {
        int baseIdx = 0;
        string baseClip = "idle";
        if (clip == "drag")
        {
            baseClip = "walk";
            baseIdx = (idx * 20) / Math.Max(1, maxIdx);
            if (baseIdx > 19) baseIdx = 19;
            int d8 = ((dir8 % 8) + 8) % 8;
            return Path.Combine(framesDir, coat, string.Format("{0}_{1}_{2}.png", baseClip, d8, baseIdx));
        }
        int d4 = ((dir8 % 8) + 8) % 8 & ~1;
        if (clip == "roll") return Path.Combine(framesDir, coat, string.Format("lieDown_{0}_12.png", d4));
        if (clip == "bellyRub") return Path.Combine(framesDir, coat, "lieDown_2_12.png");
        if (clip == "tailWag") return Path.Combine(framesDir, coat, string.Format("sit_{0}_4.png", d4));
        if (clip == "eat") return Path.Combine(framesDir, coat, "stretch_2_10.png");
        return Path.Combine(framesDir, coat, "idle_0_0.png");
    }

    public static Color[] CoatColors(string coat)
    {
        if (coat == "orange")
            return new Color[] { Color.FromArgb(238, 146, 58), Color.FromArgb(198, 106, 34), Color.FromArgb(255, 222, 196) };
        if (coat == "black")
            return new Color[] { Color.FromArgb(42, 43, 50), Color.FromArgb(18, 19, 24), Color.FromArgb(110, 114, 128) };
        return new Color[] { Color.FromArgb(248, 248, 252), Color.FromArgb(206, 209, 220), Color.FromArgb(236, 238, 246) };
    }

    private static double Smooth01(double t)
    {
        if (t < 0) t = 0; if (t > 1) t = 1;
        return t * t * (3.0 - 2.0 * t);
    }

    private static GraphicsPath MakeHeartPath(float cx, float cy, float size)
    {
        GraphicsPath gp = new GraphicsPath();
        PointF[] pts = new PointF[48];
        for (int i = 0; i < 48; i++)
        {
            double t = 2.0 * Math.PI * i / 48.0;
            double x = 16.0 * Math.Pow(Math.Sin(t), 3.0);
            double y = -(13.0 * Math.Cos(t) - 5.0 * Math.Cos(2.0 * t) - 2.0 * Math.Cos(3.0 * t) - Math.Cos(4.0 * t));
            pts[i] = new PointF(cx + (float)(x * size / 32.0), cy + (float)(y * size / 32.0));
        }
        gp.AddPolygon(pts);
        gp.CloseFigure();
        return gp;
    }

    internal static void DrawHeart(Graphics g, float cx, float cy, float size, Color color)
    {
        using (GraphicsPath hp = MakeHeartPath(cx, cy, size))
        using (SolidBrush b = new SolidBrush(color))
            g.FillPath(b, hp);
    }

    internal static void DrawBubble(Graphics g, string text, float centerX, float topY, Color accent)
    {
        if (string.IsNullOrEmpty(text)) return;
        using (Font bf = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
        {
            Size ts = TextRenderer.MeasureText(text, bf);
            float w = ts.Width + 46f;
            if (w > 282f) w = 282f;
            float h = 34f;
            float x = centerX - w * 0.5f;
            if (x < 4f) x = 4f;
            if (x + w > 296f) x = 296f - w;

            using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle((int)x, (int)topY, (int)w, (int)h), 15))
            {
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(26, 20, 24, 34)))
                    g.FillRectangle(sh, x + 1f, topY + 3f, w - 2f, h);
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(246, 255, 255, 255)))
                    g.FillPath(bg, gp);
                using (Pen p = new Pen(Color.FromArgb(215, accent), 1.2f))
                    g.DrawPath(p, gp);
            }
            // Bubble pointer tail
            PointF[] tail = new PointF[] {
                new PointF(centerX - 7f, topY + h - 1f),
                new PointF(centerX + 2f, topY + h + 8f),
                new PointF(centerX + 9f, topY + h - 1f)
            };
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(246, 255, 255, 255)))
                g.FillPolygon(tb, tail);
            using (SolidBrush dot = new SolidBrush(accent))
                g.FillEllipse(dot, x + 11f, topY + h * 0.5f - 4f, 8f, 8f);
            TextRenderer.DrawText(g, text, bf, new Rectangle((int)(x + 23f), (int)topY, (int)(w - 26f), (int)h),
                Color.FromArgb(255, 52, 48, 44), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // Draws a procedural sprite inside a 300x300 logical canvas (caller applies scaling transform or pass winPx).
    // phase is normalized 0..1 through current logical clip cycle, clockSec is continuous wall clock.
    public static void DrawProcedural(Graphics g, string clip, Bitmap baseFrame, int winPx, double phase, double clockSec,
        double swingRad, float liftPx300, float squashY, bool hoverRing, string coat,
        double ampScale = 1.0, int dir8 = 2)
    {
        float scale = winPx / 300f;
        GraphicsState gs = g.Save();
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        if (clip == "drag")
        {
            float lift = liftPx300;
            // Ground shadow shrinks as cat is lifted higher
            float shScale = (float)Math.Max(0.45, 1.0 - lift / 160.0);
            float shW = 74f * shScale;
            using (SolidBrush shb = new SolidBrush(Color.FromArgb((int)(40 * shScale), 20, 20, 28)))
                g.FillEllipse(shb, 150f - shW * 0.5f, 246f - 6f * shScale, shW, 12f * shScale);

            if (hoverRing)
            {
                using (Pen hp = new Pen(Color.FromArgb(225, 235, 175, 44), 2.4f))
                {
                    hp.DashStyle = DashStyle.Dash;
                    g.DrawEllipse(hp, 108f, 92f, 84f, 68f);
                }
            }

            GraphicsState sg = g.Save();
            // Pivot near neck/head so cat dangles naturally from grab point
            g.TranslateTransform(150f, 118f - lift);
            g.RotateTransform((float)(swingRad * 180.0 / Math.PI));
            g.ScaleTransform(1f, squashY);
            g.TranslateTransform(-150f, -118f);

            if (baseFrame != null) g.DrawImage(baseFrame, 0f, 0f, 300f, 300f);
            g.Restore(sg);

            // Motion swoosh lines when swinging
            float absSw = (float)Math.Abs(swingRad);
            if (absSw > 0.035f || lift > 20f)
            {
                int alpha = (int)Math.Min(170, 70 + absSw * 320);
                using (Pen mp = new Pen(Color.FromArgb(alpha, 235, 175, 44), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawCurve(mp, new PointF[] { new PointF(76f, 176f - lift), new PointF(68f, 192f - lift), new PointF(72f, 208f - lift) }, 0.5f);
                    g.DrawCurve(mp, new PointF[] { new PointF(224f, 172f - lift), new PointF(232f, 188f - lift), new PointF(228f, 204f - lift) }, 0.5f);
                }
            }
        }

        else if (clip == "roll")
        {
            double p = phase - Math.Floor(phase);
            double w1 = Math.Sin(p * Math.PI * 4.0);
            float ang = (float)(w1 * 36.0 * ampScale);
            float dx = (float)(w1 * 12.0 * ampScale);
            float dy = (float)(-Math.Abs(w1) * 5.0);

            using (SolidBrush shb = new SolidBrush(Color.FromArgb(28, 20, 20, 28)))
                g.FillEllipse(shb, 96f, 243f, 108f, 16f);
            // Little happy dust puffs on rolling reversals
            float dust = (float)Math.Max(0, Math.Abs(w1) - 0.55) / 0.45f;
            if (dust > 0.05f)
            {
                int a = (int)(110 * dust);
                using (SolidBrush db = new SolidBrush(Color.FromArgb(a, 218, 214, 210)))
                {
                    g.FillEllipse(db, 74f, 240f - 8f * dust, 18f * (0.7f + 0.5f * dust), 12f * (0.7f + 0.5f * dust));
                    g.FillEllipse(db, 206f, 242f - 6f * dust, 14f, 10f);
                }
            }
            GraphicsState rs = g.Save();
            g.TranslateTransform(dx, 244f + dy);
            g.RotateTransform(ang);
            g.TranslateTransform(-dx - 150f, -(244f + dy) + (150f - 150f) - (212f - 244f) * 0f - 32f);
            // Simpler exact pivot around (150, 212):
            g.Restore(rs);
            rs = g.Save();
            g.TranslateTransform(dx + 150f, 212f + dy);
            g.RotateTransform(ang);
            g.TranslateTransform(-150f, -212f);
            if (baseFrame != null) g.DrawImage(baseFrame, 0f, 0f, 300f, 300f);
            g.Restore(rs);

            // Swoosh arcs and hearts
            using (Pen mp = new Pen(Color.FromArgb(135, 220, 160, 60), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawCurve(mp, new PointF[] { new PointF(82f, 178f), new PointF(70f, 196f), new PointF(68f, 216f) }, 0.5f);
                g.DrawCurve(mp, new PointF[] { new PointF(218f, 178f), new PointF(230f, 196f), new PointF(232f, 216f) }, 0.5f);
            }
            float hs = (float)(0.65 + 0.35 * Math.Abs(w1));
            DrawHeart(g, 104f, 142f - (float)Math.Abs(w1) * 10f, 20f * hs, Color.FromArgb(215, 246, 120, 145));
            DrawHeart(g, 198f, 136f - (float)Math.Abs(w1) * 12f, 16f * hs, Color.FromArgb(190, 250, 150, 168));
        }
        else if (clip == "bellyRub")
        {
            double p = phase - Math.Floor(phase);
            double env = Smooth01(p / 0.12) * Smooth01((1.0 - p) / 0.14);
            bool mirror = (dir8 >= 4);
            GraphicsState bgs = g.Save();
            if (mirror) { g.MultiplyTransform(new Matrix(-1f, 0f, 0f, 1f, 300f, 0f), MatrixOrder.Prepend); }

            using (SolidBrush shb = new SolidBrush(Color.FromArgb(26, 20, 20, 28)))
                g.FillEllipse(shb, 96f, 246f, 108f, 15f);

            float ang = (float)(-25.0 * env + 2.6 * env * ampScale * Math.Sin(p * Math.PI * 12.0));
            GraphicsState rs = g.Save();
            g.TranslateTransform((float)(-6.0 * env), (float)(13.0 * env));
            g.TranslateTransform(150f, 206f);
            g.RotateTransform(ang);
            g.TranslateTransform(-150f, -206f);
            if (baseFrame != null) g.DrawImage(baseFrame, 0f, 0f, 300f, 300f);
            g.Restore(rs);

            if (env > 0.02)
            {
                int ea = (int)(235 * env);
                float bcx = 148f, bcy = 216f, bw = 70f * (0.8f + 0.2f * (float)env), bh = 44f * (0.8f + 0.2f * (float)env);
                using (SolidBrush bb = new SolidBrush(Color.FromArgb(ea, 255, 200, 210)))
                    g.FillEllipse(bb, bcx - bw / 2f, bcy - bh / 2f, bw, bh);
                using (Pen bp = new Pen(Color.FromArgb((int)(170 * env), 250, 165, 184), 1.4f))
                    g.DrawEllipse(bp, bcx - bw / 2f, bcy - bh / 2f, bw, bh);

                // Two little paws taking turns patting the tummy
                Color furC = CoatColors(coat)[0], lineC = CoatColors(coat)[1];
                for (int i = 0; i < 2; i++)
                {
                    float ph = (float)(p * Math.PI * 16.0 + i * Math.PI);
                    float px = bcx + (i == 0 ? -17f : 16f);
                    float py = bcy - 15f + (float)(2.8 * env * ampScale * Math.Sin(ph));
                    GraphicsState pgs = g.Save();
                    g.TranslateTransform(px, py);
                    g.RotateTransform(i == 0 ? -14f : 14f);
                    using (SolidBrush fb = new SolidBrush(Color.FromArgb(ea, furC)))
                        g.FillEllipse(fb, -7.5f, -9f, 15f, 18f);
                    using (Pen lp = new Pen(Color.FromArgb(ea, lineC), 1.3f))
                        g.DrawEllipse(lp, -7.5f, -9f, 15f, 18f);
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(ea, 244, 145, 164)))
                    {
                        g.FillEllipse(pb, -3.2f, 0.5f, 6.4f, 5.4f);
                        g.FillEllipse(pb, -4.2f, -3.2f, 2.5f, 2.5f);
                        g.FillEllipse(pb, -1.2f, -4.2f, 2.4f, 2.4f);
                        g.FillEllipse(pb, 1.8f, -3.2f, 2.5f, 2.5f);
                    }
                    g.Restore(pgs);
                }
                // Gentle rub-rub motion arcs beside paws
                using (Pen rp = new Pen(Color.FromArgb((int)(150 * env), 240, 150, 170), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    float ra = (float)(2.0 * Math.Sin(p * Math.PI * 16.0));
                    g.DrawCurve(rp, new PointF[] { new PointF(bcx - 33f + ra, bcy - 26f), new PointF(bcx - 37f + ra, bcy - 18f), new PointF(bcx - 34f + ra, bcy - 10f) }, 0.5f);
                    g.DrawCurve(rp, new PointF[] { new PointF(bcx + 32f - ra, bcy - 26f), new PointF(bcx + 36f - ra, bcy - 18f), new PointF(bcx + 33f - ra, bcy - 10f) }, 0.5f);
                }

                // Floating hearts while belly is exposed
                if (env > 0.35)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        double hp = (phase * 1.4 + k * 0.33) % 1.0;
                        float hx = (k == 0 ? 112f : (k == 1 ? 198f : 178f)) + (float)Math.Sin(hp * 6.28) * 5f;
                        float hy = (float)(158 - hp * 54);
                        int ha = (int)(230 * Math.Sin(hp * Math.PI) * env);
                        if (ha > 8) DrawHeart(g, hx, hy, 15f + (k % 2) * 4f, Color.FromArgb(ha, 246, 118, 142));
                    }
                }
            }
            g.Restore(bgs);
        }
        else if (clip == "tailWag")
        {
            int sideD = dir8 & ~1;
            bool flip = (sideD == 6);
            bool frontish = (sideD == 0 || sideD == 4);
            double wag = Math.Sin(clockSec * 6.4 * ampScale);
            double wagLag = Math.Sin(clockSec * 6.4 * ampScale - 0.85);

            Color furC = CoatColors(coat)[0], lineC = CoatColors(coat)[1];
            GraphicsState tgs = g.Save();
            if (flip) { g.MultiplyTransform(new Matrix(-1f, 0f, 0f, 1f, 300f, 0f), MatrixOrder.Prepend); }

            float p2x = frontish ? 80f : 62f, p3x = frontish ? 64f : 44f;
            PointF[] tailPts = new PointF[] {
                new PointF(frontish ? 118f : 112f, 228f),
                new PointF(frontish ? 98f : 88f, 238f),
                new PointF(p2x, (float)(220 + 13 * wag)),
                new PointF(p3x, (float)(184 + 27 * wagLag))
            };
            using (Pen outer = new Pen(lineC, 12.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawCurve(outer, tailPts, 0.55f);
            using (Pen inner = new Pen(furC, 9.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawCurve(inner, tailPts, 0.55f);

            // Swish arcs strongest at peak angular speed
            float speedF = (float)Math.Abs(Math.Cos(clockSec * 6.4 * ampScale));
            if (speedF > 0.35f)
            {
                int sa = (int)(165 * speedF);
                using (Pen sp = new Pen(Color.FromArgb(sa, 232, 168, 60), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    float sx = p3x - 12f, sy = (float)(180 + 24 * wagLag);
                    g.DrawCurve(sp, new PointF[] { new PointF(sx, sy), new PointF(sx - 7f, sy + 9f), new PointF(sx - 5f, sy + 20f) }, 0.5f);
                    g.DrawCurve(sp, new PointF[] { new PointF(sx - 12f, sy - 6f), new PointF(sx - 19f, sy + 6f), new PointF(sx - 17f, sy + 18f) }, 0.5f);
                }
            }
            if (baseFrame != null) g.DrawImage(baseFrame, 0f, 0f, 300f, 300f);
            g.Restore(tgs);
        }
        else if (clip == "eat")
        {
            double p = phase - Math.Floor(phase);
            float env = (float)(Smooth01(p / 0.1) * Smooth01((1.0 - p) / 0.1));
            float bob = (float)(3.0 * Math.Sin(p * Math.PI * 10.0) * env);
            bool mirror = (dir8 >= 4);

            GraphicsState egs = g.Save();
            if (mirror) { g.MultiplyTransform(new Matrix(-1f, 0f, 0f, 1f, 300f, 0f), MatrixOrder.Prepend); }

            using (SolidBrush shb = new SolidBrush(Color.FromArgb(26, 20, 20, 28)))
                g.FillEllipse(shb, 98f, 246f, 102f, 14f);
            using (SolidBrush sh2 = new SolidBrush(Color.FromArgb((int)(36 * env), 20, 16, 14)))
                g.FillEllipse(sh2, 204f, 254f, 74f, 13f);

            // Bowl back rim + kibble behind muzzle
            if (env > 0.02)
            {
                int ea = (int)(255 * env);
                using (SolidBrush rim = new SolidBrush(Color.FromArgb(ea, 232, 96, 82)))
                    g.FillEllipse(rim, 208f, 226f, 68f, 20f);
                using (SolidBrush innerRim = new SolidBrush(Color.FromArgb(ea, 120, 68, 44)))
                    g.FillEllipse(innerRim, 212f, 228f, 60f, 15f);
                using (SolidBrush kibble = new SolidBrush(Color.FromArgb(ea, 156, 98, 52)))
                    g.FillEllipse(kibble, 216f, 228f, 52f, 13f);
                using (SolidBrush kbDot = new SolidBrush(Color.FromArgb(ea, 116, 70, 36)))
                {
                    g.FillEllipse(kbDot, 224f, 231f, 6f, 4f);
                    g.FillEllipse(kbDot, 236f, 233f, 6f, 4f);
                    g.FillEllipse(kbDot, 250f, 230f, 6f, 4f);
                    g.FillEllipse(kbDot, 260f, 233f, 5f, 4f);
                }
            }

            if (baseFrame != null) g.DrawImage(baseFrame, 0f, bob, 300f, 300f);

            // Bowl front wall covers muzzle tip so cat eats INTO the bowl
            if (env > 0.02)
            {
                int ea = (int)(255 * env);
                GraphicsPath fp = new GraphicsPath();
                fp.AddPolygon(new PointF[] { new PointF(208f, 236f), new PointF(276f, 236f), new PointF(267f, 258f), new PointF(217f, 258f) });
                fp.CloseFigure();
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(ea, 244, 118, 100)))
                    g.FillPath(fb, fp);
                using (Pen fpPen = new Pen(Color.FromArgb(ea, 214, 92, 78), 1.2f))
                    g.DrawPath(fpPen, fp);
                // Cream paw print decal on bowl front
                using (SolidBrush cream = new SolidBrush(Color.FromArgb(ea, 255, 240, 224)))
                {
                    g.FillEllipse(cream, 236f, 243f, 12f, 9f);
                    g.FillEllipse(cream, 233f, 238f, 5f, 5f);
                    g.FillEllipse(cream, 239.5f, 237f, 5f, 5f);
                    g.FillEllipse(cream, 246f, 238f, 5f, 5f);
                }
                // Little crunch crumbs
                double cr = (phase * 5.0) % 1.0;
                int ca = (int)(220 * (1 - cr) * env);
                if (ca > 10)
                {
                    using (SolidBrush cb = new SolidBrush(Color.FromArgb(ca, 156, 98, 52)))
                    {
                        g.FillEllipse(cb, (float)(214 - cr * 14), (float)(226 - Math.Sin(cr * 3.14) * 14 + cr * 12), 4f, 4f);
                        g.FillEllipse(cb, (float)(232 - cr * 8), (float)(224 - Math.Sin(cr * 3.14) * 11 + cr * 10), 3.5f, 3.5f);
                    }
                }
            }
            if (env > 0.4)
            {
                DrawHeart(g, 276f, 192f + (float)Math.Sin(p * Math.PI * 4) * 6f, 17f, Color.FromArgb(200, 246, 118, 142));
            }
            g.Restore(egs);
        }

        g.Restore(gs);
    }
}
