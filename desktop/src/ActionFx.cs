using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

internal static class ActionFx
{
    // Only drag (lifting the cat) is procedural; the 4 trick actions use native CatRig-baked PNG sequences.
    public static bool IsProcedural(string clip)
    {
        return clip == "drag";
    }

    public static bool IsNewTrick(string clip)
    {
        // Non-loop trick clips driven by trickAmpScale & resumeHoldClock.
        // Excludes looping "loaf" and physically trajectory-driven "leap" on purpose.
        return clip == "roll" || clip == "bellyRub" || clip == "tailWag" || clip == "eat"
            || clip == "scratchFront" || clip == "scratchBack" || clip == "pounce"
            || clip == "faceWash" || clip == "spinFall" || clip == "yawnStretch"
            || clip == "bunnyKick" || clip == "purr360";
    }

    // Base walk sprite path for the procedural drag (lift) pose.
    public static string BaseFramePath(string framesDir, string coat, string clip, int idx, int maxIdx, int dir8)
    {
        if (clip == "drag")
        {
            int baseIdx = (idx * 20) / Math.Max(1, maxIdx);
            if (baseIdx > 19) baseIdx = 19;
            int d8 = ((dir8 % 8) + 8) % 8;
            return Path.Combine(framesDir, coat, string.Format("walk_{0}_{1}.png", d8, baseIdx));
        }
        return Path.Combine(framesDir, coat, "idle_0_0.png");
    }

    internal static SizeF MeasureStringClean(Graphics g, string text, Font font)
    {
        using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
        {
            sf.FormatFlags = StringFormatFlags.NoWrap;
            return g.MeasureString(text, font, 4096, sf);
        }
    }

    internal static void DrawStringClean(Graphics g, string text, Font font, Color color, RectangleF box, bool centerH, bool centerV)
    {
        if (string.IsNullOrEmpty(text) || box.Width <= 0 || box.Height <= 0) return;
        GraphicsState gs = g.Save();
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
        {
            sf.FormatFlags = StringFormatFlags.NoWrap;
            SizeF sz = g.MeasureString(text, font, 4096, sf);
            float tx = centerH ? (box.X + (box.Width - sz.Width) * 0.5f) : box.X;
            float ty = centerV ? (box.Y + (box.Height - sz.Height) * 0.5f) : box.Y;
            if (tx < box.X) tx = box.X;
            using (Brush b = new SolidBrush(color)) g.DrawString(text, font, b, new PointF(tx, ty), sf);
        }
        g.Restore(gs);
    }

    internal static void DrawBubble(Graphics g, string text, float cx, float cy, Color color, bool apple = false)
    {
        double alpha01 = color.A / 255.0;
        if (string.IsNullOrEmpty(text) || alpha01 <= 0.01) return;
        float a = (float)Math.Max(0, Math.Min(1, alpha01));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Font f = new Font("Microsoft YaHei UI", apple ? 9.5f : 10f, apple ? FontStyle.Regular : FontStyle.Bold, GraphicsUnit.Point))
        {
            SizeF sz = MeasureStringClean(g, text, f);
            float w = sz.Width + (apple ? 24f : 26f), h = sz.Height + (apple ? 12f : 14f);
            float x = cx - w * 0.5f, y = cy - h * 0.5f;
            using (GraphicsPath bp = new GraphicsPath())
            {
                float r = h * 0.5f;
                bp.AddArc(x, y, r, r, 180, 90);
                bp.AddArc(x + w - r, y, r, r, 270, 90);
                bp.AddArc(x + w - r, y + h - r, r, r, 0, 90);
                bp.AddArc(x, y + h - r, r, r, 90, 90);
                bp.CloseFigure();
                bp.AddPolygon(new PointF[] { new PointF(cx - 8, y + h - 1), new PointF(cx + 8, y + h - 1), new PointF(cx + 2, y + h + 11) });
                int ba = (int)(235 * a);
                using (SolidBrush bb = new SolidBrush(apple ? Color.FromArgb((int)(238 * a), 255, 255, 255) : Color.FromArgb(ba, 255, 255, 255))) g.FillPath(bb, bp);
                using (Pen bpPen = new Pen(apple ? Color.FromArgb((int)(30 * a), 0, 0, 0) : Color.FromArgb((int)(220 * a), 240, 198, 152), apple ? 1f : 1.6f)) g.DrawPath(bpPen, bp);
                Color tcol = apple ? Color.FromArgb((int)(255 * a), 29, 29, 31) : Color.FromArgb((int)(255 * a), color.R, color.G, color.B);
                DrawStringClean(g, text, f, tcol, new RectangleF(x, y, w, h), true, true);
            }
        }
    }

    // Draws the procedural drag sprite inside a 300x300 logical canvas.
    public static void DrawProcedural(Graphics g, string clip, Bitmap baseFrame, int winPx, double phase, double clockSec,
        double swingRad, float liftPx300, float squashY, bool hoverRing, string coat,
        double ampScale = 1.0, int dir8 = 2)
    {
        if (clip != "drag") return;
        float scale = winPx / 300f;
        GraphicsState gs = g.Save();
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        float lift = liftPx300;
        // Ground shadow shrinks as cat is lifted higher
        float shScale = (float)Math.Max(0.45, 1.0 - lift / 160.0);
        float shW = 74f * shScale;
        using (SolidBrush shb = new SolidBrush(Color.FromArgb((int)(40 * shScale), 20, 20, 28)))
            g.FillEllipse(shb, 150f - shW * 0.5f, 246f - 6f * shScale, shW, 12f * shScale);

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

        g.Restore(gs);
    }
}
