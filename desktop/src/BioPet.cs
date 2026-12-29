using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class BioPet
{
    public static string FormatHour(double h)
    {
        double hh = h % 24.0;
        if (hh < 0) hh += 24.0;
        int totalMin = (int)Math.Round(hh * 60.0) % 1440;
        int H = totalMin / 60, M = totalMin % 60;
        return string.Format("{0:D2}:{1:D2}", H, M);
    }

    public static void GetPreset(int preset, out int wakeHour, out int sleepHour)
    {
        if (preset == 1) { wakeHour = 10; sleepHour = 26; } // 夜猫子：10点起，次日2点睡
        else { wakeHour = 7; sleepHour = 23; }              // 标准：7点起，23点睡
    }

    // Pure schedule evaluation on minutes since midnight (0..1440). Deterministic for tests.
    public static string EvaluatePhase(double minutesOfDay, int wakeHour, int sleepHour,
        out string label, out string mealKey, out string mealName, out string nextEventText)
    {
        if (wakeHour < 0) wakeHour = 0; if (wakeHour > 23) wakeHour = 23;
        if (sleepHour < 12) sleepHour = 12; if (sleepHour > 28) sleepHour = 28;

        double wakeMin = wakeHour * 60.0;
        double sleepMin = sleepHour * 60.0;
        double dayLen = (sleepMin - wakeMin + 1440.0) % 1440.0;
        if (dayLen < 360.0) dayLen += 1440.0;

        double t = (minutesOfDay - wakeMin + 1440.0 * 2.0) % 1440.0;

        double m1 = 60.0;                  // wake + 1h
        double m2 = 330.0;                 // wake + 5.5h
        double m3 = dayLen - 270.0;        // sleep - 4.5h
        if (m3 < m2 + 90.0) m3 = m2 + 90.0;

        string phase = "day";
        label = "活力白天";
        mealKey = "";
        mealName = "";

        if (t >= dayLen) { phase = "sleep"; label = "夜间睡觉"; }
        else if (t >= dayLen - 30.0) { phase = "windDown"; label = "睡前犯困"; }
        else if (t >= m1 && t < m1 + 25.0) { phase = "meal"; mealKey = "b"; label = "早餐时间"; mealName = "早餐"; }
        else if (t >= m2 && t < m2 + 25.0) { phase = "meal"; mealKey = "l"; label = "午餐时间"; mealName = "午餐"; }
        else if (t >= m3 && t < m3 + 25.0) { phase = "meal"; mealKey = "d"; label = "晚餐时间"; mealName = "晚餐"; }
        else if (t >= 390.0 && t < 435.0) { phase = "nap"; label = "午间小憩"; }

        // Map sorted times to labels safely
        double[] rawT = { m1, m2, 390.0, m3, dayLen };
        string[] rawN = { "早餐", "午餐", "午睡", "晚餐", "睡觉" };
        for (int a = 0; a < 5; a++)
            for (int b = a + 1; b < 5; b++)
                if (rawT[b] < rawT[a]) { double tt = rawT[a]; rawT[a] = rawT[b]; rawT[b] = tt; string nn = rawN[a]; rawN[a] = rawN[b]; rawN[b] = nn; }

        string nextEv = "";
        for (int i = 0; i < 5; i++)
        {
            if (rawT[i] > t + 0.5)
            {
                double clockMin = (wakeMin + rawT[i]) % 1440.0;
                nextEv = rawN[i] + " " + FormatHour(clockMin / 60.0);
                break;
            }
        }
        if (nextEv == "")
        {
            double clockMin = (wakeMin + dayLen + 1440.0) % 1440.0;
            nextEv = "明早起床 " + FormatHour(clockMin / 60.0);
        }
        nextEventText = nextEv;
        return phase;
    }

    public static string ShortStatus(string phase, string curClip, double hunger, double energy, double mood)
    {
        if (curClip == "eat") return "干饭中";
        if (curClip == "loaf") return "面包猫";
        if (curClip == "leap") return "飞扑中";
        if (curClip == "scratchFront" || curClip == "scratchBack") return "挠挠头";
        if (curClip == "faceWash") return "洗脸脸";
        if (curClip == "pounce") return "扑击喵";
        if (curClip == "bunnyKick") return "兔兔蹬";
        if (curClip == "purr360") return "咕噜噜";
        if (curClip == "spinFall") return "转晕啦";
        if (curClip == "yawnStretch") return "伸懒腰";
        if (curClip == "sleep" || phase == "sleep") return "睡觉中";
        if (curClip == "drag") return "起飞啦";
        if (hunger < 28) return "肚子饿";
        if (energy < 25 || phase == "windDown") return "好困呀";
        if (phase == "nap") return "小憩中";
        if (mood >= 80) return "很开心";
        return "陪着你";
    }

    private static GraphicsPath CapsulePath(float x, float y, float w, float h)
    {
        if (w < h) w = h;
        GraphicsPath gp = new GraphicsPath();
        gp.AddArc(x, y, h, h, 180, 90);
        gp.AddArc(x + w - h, y, h, h, 270, 90);
        gp.AddArc(x + w - h, y, h, h, 0, 90);
        gp.AddArc(x, y, h, h, 90, 90);
        gp.CloseFigure();
        return gp;
    }

    // Desktop badge inside 300x300 logical canvas. uiStyle: 0 = classic game style, 1 = Apple frosted glass style.
    public static void DrawHudBadge(Graphics g, float centerX, float topY, int level, double hunger, double energy, string status, Color accent, int uiStyle = 0)
    {
        GraphicsState gs = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (uiStyle == 1)
        {
            float w = 182f, h = 27f;
            float x = centerX - w * 0.5f;
            using (GraphicsPath gp = CapsulePath(x, topY, w, h))
            {
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(224, 250, 250, 253))) g.FillPath(bg, gp);
                using (Pen p = new Pen(Color.FromArgb(34, 0, 0, 0), 1f)) g.DrawPath(p, gp);
            }
            bool low = hunger < 28 || energy < 25;
            Color dotC = low ? Color.FromArgb(255, 159, 10) : Color.FromArgb(48, 209, 88);
            using (SolidBrush db = new SolidBrush(dotC)) g.FillEllipse(db, x + 11f, topY + 10.5f, 6f, 6f);

            string txt = "Lv." + level + " · " + status;
            using (Font f = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular))
                TextRenderer.DrawText(g, txt, f, new Rectangle((int)(x + 22), (int)topY, 104, (int)h),
                    Color.FromArgb(255, 28, 28, 30), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            float bx = x + w - 55f, bw = 42f;
            float hf = (float)Math.Max(0, Math.Min(100, hunger)) / 100f;
            float ef = (float)Math.Max(0, Math.Min(100, energy)) / 100f;
            using (SolidBrush trk = new SolidBrush(Color.FromArgb(30, 0, 0, 0)))
            {
                using (GraphicsPath t1 = CapsulePath(bx, topY + 7f, bw, 4f)) g.FillPath(trk, t1);
                using (GraphicsPath t2 = CapsulePath(bx, topY + 16f, bw, 4f)) g.FillPath(trk, t2);
            }
            Color hCol = hf < 0.3f ? Color.FromArgb(255, 69, 58) : Color.FromArgb(255, 159, 10);
            using (SolidBrush hb = new SolidBrush(hCol))
            using (GraphicsPath p1 = CapsulePath(bx, topY + 7f, Math.Max(4f, bw * hf), 4f)) g.FillPath(hb, p1);
            using (SolidBrush eb = new SolidBrush(Color.FromArgb(10, 132, 255)))
            using (GraphicsPath p2 = CapsulePath(bx, topY + 16f, Math.Max(4f, bw * ef), 4f)) g.FillPath(eb, p2);
            g.Restore(gs);
            return;
        }

        // Classic Tamagotchi nameplate badge
        float cw = 168f, ch = 25f;
        float cx = centerX - cw * 0.5f;
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle((int)cx, (int)topY, (int)cw, (int)ch), 12))
        {
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(236, 255, 255, 255))) g.FillPath(bg, gp);
            using (Pen p = new Pen(Color.FromArgb(180, accent), 1.2f)) g.DrawPath(p, gp);
        }
        string ctxt = "Lv" + level + " " + status;
        using (Font f = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold))
            TextRenderer.DrawText(g, ctxt, f, new Rectangle((int)(cx + 9), (int)topY, 100, (int)ch),
                Color.FromArgb(255, 56, 50, 46), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

        float cbx = cx + cw - 58f, cbw = 48f;
        using (SolidBrush track = new SolidBrush(Color.FromArgb(232, 233, 238)))
        {
            g.FillRectangle(track, cbx, topY + 5.5f, cbw, 5f);
            g.FillRectangle(track, cbx, topY + 14.5f, cbw, 5f);
        }
        float chf = (float)Math.Max(0, Math.Min(100, hunger)) / 100f;
        float cef = (float)Math.Max(0, Math.Min(100, energy)) / 100f;
        using (SolidBrush hb = new SolidBrush(chf < 0.3f ? Color.FromArgb(236, 96, 82) : Color.FromArgb(236, 166, 44)))
            g.FillRectangle(hb, cbx, topY + 5.5f, Math.Max(2f, cbw * chf), 5f);
        using (SolidBrush eb = new SolidBrush(Color.FromArgb(92, 158, 236)))
            g.FillRectangle(eb, cbx, topY + 14.5f, Math.Max(2f, cbw * cef), 5f);
        g.Restore(gs);
    }

    // Backdrop for settings stage mode 4 (pet clock preview). uiStyle: 0 = classic flat game card, 1 = Apple ambient gradient card.
    public static void DrawStageBackdrop(Graphics g, Rectangle r, string phase, string clockText, string label, int uiStyle = 0)
    {
        GraphicsState gs = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (uiStyle == 1)
        {
            bool night = (phase == "sleep");
            Color cTop, cBot, iconMain, dotC, txtC;
            if (night)
            {
                cTop = Color.FromArgb(28, 34, 53);
                cBot = Color.FromArgb(52, 63, 96);
                iconMain = Color.FromArgb(244, 226, 166);
                dotC = Color.FromArgb(155, 145, 255);
                txtC = Color.FromArgb(245, 245, 250);
            }
            else if (phase == "meal")
            {
                cTop = Color.FromArgb(253, 245, 229);
                cBot = Color.FromArgb(247, 234, 211);
                iconMain = Color.FromArgb(255, 190, 80);
                dotC = Color.FromArgb(255, 159, 10);
                txtC = Color.FromArgb(40, 36, 32);
            }
            else if (phase == "nap" || phase == "windDown")
            {
                cTop = Color.FromArgb(239, 235, 252);
                cBot = Color.FromArgb(248, 238, 246);
                iconMain = Color.FromArgb(250, 200, 120);
                dotC = Color.FromArgb(175, 122, 255);
                txtC = Color.FromArgb(42, 38, 56);
            }
            else
            {
                cTop = Color.FromArgb(232, 242, 253);
                cBot = Color.FromArgb(246, 250, 254);
                iconMain = Color.FromArgb(255, 204, 74);
                dotC = Color.FromArgb(48, 209, 88);
                txtC = Color.FromArgb(30, 34, 40);
            }

            Rectangle rr = new Rectangle(1, 1, r.Width - 3, r.Height - 3);
            using (GraphicsPath bgp = UiStyle.RoundPath(rr, 16))
            using (LinearGradientBrush lgb = new LinearGradientBrush(new PointF(0, 0), new PointF(r.Width, r.Height), cTop, cBot))
                g.FillPath(lgb, bgp);

            // Soft ambient glow rings behind celestial icon
            float gx = r.Width - 36f, gy = 30f;
            for (int k = 4; k >= 1; k--)
            {
                int rad = 16 + k * 11;
                int al = night ? (5 + k) : (8 + k * 3);
                Color gc = night ? Color.FromArgb(al, 210, 210, 255) : Color.FromArgb(al, iconMain);
                using (SolidBrush gb = new SolidBrush(gc))
                    g.FillEllipse(gb, gx - rad, gy - rad, rad * 2, rad * 2);
            }
            if (night)
            {
                using (SolidBrush mb = new SolidBrush(iconMain)) g.FillEllipse(mb, gx - 12, gy - 12, 24, 24);
                using (SolidBrush cb = new SolidBrush(cTop)) g.FillEllipse(cb, gx - 4, gy - 15, 22, 22);
                using (SolidBrush st = new SolidBrush(Color.FromArgb(210, 240, 240, 255)))
                {
                    g.FillEllipse(st, gx - 42, gy + 6, 3.5f, 3.5f);
                    g.FillEllipse(st, gx - 14, gy + 24, 3f, 3f);
                    g.FillEllipse(st, gx - 52, gy - 14, 2.5f, 2.5f);
                }
            }
            else
            {
                using (SolidBrush sb = new SolidBrush(iconMain)) g.FillEllipse(sb, gx - 11, gy - 11, 22, 22);
                if (phase == "nap" || phase == "windDown")
                {
                    using (SolidBrush cb = new SolidBrush(cTop)) g.FillEllipse(cb, gx - 3, gy - 14, 20, 20);
                }
            }

            // Frosted iOS widget clock pill
            using (Font f = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
            {
                string s = clockText + "  " + label;
                Size sz = TextRenderer.MeasureText(s, f);
                float pw = Math.Min(r.Width - 92, sz.Width + 32);
                using (GraphicsPath pp = CapsulePath(12, 11, pw, 25))
                {
                    using (SolidBrush pb = new SolidBrush(night ? Color.FromArgb(48, 255, 255, 255) : Color.FromArgb(206, 255, 255, 255)))
                        g.FillPath(pb, pp);
                }
                using (SolidBrush db = new SolidBrush(dotC)) g.FillEllipse(db, 23, 21, 6, 6);
                TextRenderer.DrawText(g, s, f, new Rectangle(34, 11, (int)pw - 24, 25), txtC,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            }
            g.Restore(gs);
            return;
        }

        // Classic flat backdrop (unchanged)
        Color bg = phase == "sleep" ? Color.FromArgb(224, 226, 244)
            : (phase == "nap" ? Color.FromArgb(235, 232, 248) : (phase == "meal" ? Color.FromArgb(252, 241, 219) : Color.FromArgb(231, 246, 240)));
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(1, 1, r.Width - 3, r.Height - 3), 14))
        using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, gp);

        if (phase == "sleep" || phase == "nap" || phase == "windDown")
        {
            using (SolidBrush mb = new SolidBrush(Color.FromArgb(246, 214, 92)))
                g.FillEllipse(mb, r.Width - 44, 14, 22, 22);
            using (SolidBrush cut = new SolidBrush(bg)) g.FillEllipse(cut, r.Width - 36, 11, 20, 20);
            using (SolidBrush st = new SolidBrush(Color.FromArgb(200, 255, 236, 150)))
            {
                g.FillEllipse(st, r.Width - 64, 22, 4, 4);
                g.FillEllipse(st, r.Width - 22, 42, 3, 3);
                g.FillEllipse(st, r.Width - 58, 44, 3, 3);
            }
        }
        else
        {
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(250, 192, 74))) g.FillEllipse(sb, r.Width - 42, 14, 20, 20);
        }

        using (Font f = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
        {
            string s = clockText + " · " + label;
            Size sz = TextRenderer.MeasureText(s, f);
            using (SolidBrush pb = new SolidBrush(Color.FromArgb(205, 255, 255, 255)))
                g.FillRectangle(pb, 10, 10, Math.Min(r.Width - 70, sz.Width + 18), 24);
            TextRenderer.DrawText(g, s, f, new Rectangle(19, 10, r.Width - 70, 24), Color.FromArgb(255, 72, 66, 60),
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
        g.Restore(gs);
    }

    // Bottom HUD bar inside settings preview stage (mode 4).
    public static void DrawStageBottomHud(Graphics g, Rectangle hr, int level, double hunger, double energy, string status, int uiStyle)
    {
        GraphicsState gs = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (uiStyle == 1)
        {
            using (GraphicsPath hp = CapsulePath(hr.X, hr.Y, hr.Width, hr.Height))
            {
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(232, 252, 252, 254))) g.FillPath(hb, hp);
                using (Pen p = new Pen(Color.FromArgb(26, 0, 0, 0), 1f)) g.DrawPath(p, hp);
            }
            // iOS blue Lv chip
            Rectangle chipR = new Rectangle(hr.X + 8, hr.Y + 5, 44, hr.Height - 10);
            using (GraphicsPath cp = CapsulePath(chipR.X, chipR.Y, chipR.Width, chipR.Height))
            using (SolidBrush cb = new SolidBrush(Color.FromArgb(224, 238, 255)))
                g.FillPath(cb, cp);
            using (Font cf = new Font("Microsoft YaHei UI", 7.5f, FontStyle.Bold))
                TextRenderer.DrawText(g, "Lv." + level, cf, chipR, Color.FromArgb(0, 102, 220),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            using (Font sf = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular))
                TextRenderer.DrawText(g, status, sf, new Rectangle(chipR.Right + 8, hr.Y, 130, hr.Height),
                    Color.FromArgb(255, 38, 38, 42), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            int bx = hr.Right - 70, bw = 54;
            float hf = (float)Math.Max(0, Math.Min(100, hunger)) / 100f;
            float ef = (float)Math.Max(0, Math.Min(100, energy)) / 100f;
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(32, 0, 0, 0)))
            {
                using (GraphicsPath t1 = CapsulePath(bx, hr.Y + 7, bw, 4f)) g.FillPath(tb, t1);
                using (GraphicsPath t2 = CapsulePath(bx, hr.Y + 14, bw, 4f)) g.FillPath(tb, t2);
            }
            using (SolidBrush ob = new SolidBrush(hf < 0.3f ? Color.FromArgb(255, 69, 58) : Color.FromArgb(255, 159, 10)))
            using (GraphicsPath p1 = CapsulePath(bx, hr.Y + 7, Math.Max(4f, bw * hf), 4f)) g.FillPath(ob, p1);
            using (SolidBrush bb = new SolidBrush(Color.FromArgb(10, 132, 255)))
            using (GraphicsPath p2 = CapsulePath(bx, hr.Y + 14, Math.Max(4f, bw * ef), 4f)) g.FillPath(bb, p2);
            g.Restore(gs);
            return;
        }

        using (GraphicsPath hp = UiStyle.RoundPath(hr, 10))
        using (SolidBrush hb = new SolidBrush(Color.FromArgb(248, 255, 255, 255)))
            g.FillPath(hb, hp);
        using (Pen hpen = new Pen(Color.FromArgb(235, 175, 44), 1f))
        using (GraphicsPath hp2 = UiStyle.RoundPath(hr, 10))
            g.DrawPath(hpen, hp2);
        using (Font hf = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold))
            TextRenderer.DrawText(g, "Lv." + level + " " + status, hf, new Rectangle(hr.X + 10, hr.Y, 140, hr.Height),
                Color.FromArgb(75, 68, 60), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        int cbx = hr.Right - 72, cbw = 62;
        using (SolidBrush tb = new SolidBrush(Color.FromArgb(232, 232, 236)))
        {
            g.FillRectangle(tb, cbx, hr.Y + 5, cbw, 4);
            g.FillRectangle(tb, cbx, hr.Y + 13, cbw, 4);
        }
        int hw = (int)Math.Round(cbw * Math.Max(0, Math.Min(100, hunger)) / 100.0);
        int ew = (int)Math.Round(cbw * Math.Max(0, Math.Min(100, energy)) / 100.0);
        using (SolidBrush ob = new SolidBrush(Color.FromArgb(236, 166, 44)))
            g.FillRectangle(ob, cbx, hr.Y + 5, Math.Max(3, hw), 4);
        using (SolidBrush bb = new SolidBrush(Color.FromArgb(92, 158, 236)))
            g.FillRectangle(bb, cbx, hr.Y + 13, Math.Max(3, ew), 4);
        g.Restore(gs);
    }
}
