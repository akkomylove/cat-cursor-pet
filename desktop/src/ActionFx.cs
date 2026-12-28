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
        return clip == "drag";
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
        double swingRad, float liftPx300, float squashY, bool hoverRing, string coat)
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

        g.Restore(gs);
    }
}
