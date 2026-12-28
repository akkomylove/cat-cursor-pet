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
        if (curClip == "sleep" || phase == "sleep") return "睡觉中";
        if (curClip == "drag") return "起飞啦";
        if (hunger < 28) return "肚子饿";
        if (energy < 25 || phase == "windDown") return "好困呀";
        if (phase == "nap") return "小憩中";
        if (mood >= 80) return "很开心";
        return "陪着你";
    }

    // Draw a compact Tamagotchi nameplate badge inside a 300x300 logical canvas.
    public static void DrawHudBadge(Graphics g, float centerX, float topY, int level, double hunger, double energy, string status, Color accent)
    {
        float w = 168f, h = 25f;
        float x = centerX - w * 0.5f;
        GraphicsState gs = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle((int)x, (int)topY, (int)w, (int)h), 12))
        {
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(236, 255, 255, 255))) g.FillPath(bg, gp);
            using (Pen p = new Pen(Color.FromArgb(180, accent), 1.2f)) g.DrawPath(p, gp);
        }
        string txt = "Lv" + level + " " + status;
        using (Font f = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold))
            TextRenderer.DrawText(g, txt, f, new Rectangle((int)(x + 9), (int)topY, 100, (int)h),
                Color.FromArgb(255, 56, 50, 46), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

        float bx = x + w - 58f, bw = 48f;
        using (SolidBrush track = new SolidBrush(Color.FromArgb(232, 233, 238)))
        {
            g.FillRectangle(track, bx, topY + 5.5f, bw, 5f);
            g.FillRectangle(track, bx, topY + 14.5f, bw, 5f);
        }
        float hf = (float)Math.Max(0, Math.Min(100, hunger)) / 100f;
        float ef = (float)Math.Max(0, Math.Min(100, energy)) / 100f;
        using (SolidBrush hb = new SolidBrush(hf < 0.3f ? Color.FromArgb(236, 96, 82) : Color.FromArgb(236, 166, 44)))
            g.FillRectangle(hb, bx, topY + 5.5f, Math.Max(2f, bw * hf), 5f);
        using (SolidBrush eb = new SolidBrush(Color.FromArgb(92, 158, 236)))
            g.FillRectangle(eb, bx, topY + 14.5f, Math.Max(2f, bw * ef), 5f);
        g.Restore(gs);
    }

    // Backdrop for settings stage mode 4 (pet clock preview), drawn inside stage bounds.
    public static void DrawStageBackdrop(Graphics g, Rectangle r, string phase, string clockText, string label)
    {
        Color bg = phase == "sleep" ? Color.FromArgb(224, 226, 244)
            : (phase == "nap" ? Color.FromArgb(235, 232, 248) : (phase == "meal" ? Color.FromArgb(252, 241, 219) : Color.FromArgb(231, 246, 240)));
        GraphicsState gs = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath gp = UiStyle.RoundPath(new Rectangle(1, 1, r.Width - 3, r.Height - 3), 14))
        using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, gp);

        // Tiny moon/stars or sun in top-right corner
        if (phase == "sleep" || phase == "nap" || phase == "windDown")
        {
            using (SolidBrush mb = new SolidBrush(Color.FromArgb(246, 214, 92)))
            {
                g.FillEllipse(mb, r.Width - 44, 14, 22, 22);
            }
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
}
