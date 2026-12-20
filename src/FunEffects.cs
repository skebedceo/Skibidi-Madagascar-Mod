using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using Microsoft.Win32;

internal sealed partial class SkibidiOverlay
{
    const string FunRegistry = @"Software\SkibidiMod\Fun";
    readonly EventWaitHandle[] funSignals = new EventWaitHandle[11];
    readonly PointF[] particles = new PointF[100];
    readonly Random funRandom = new Random();
    int funKind = -1;
    DateTime funStart, funEnd;
    bool FunActive { get { return funKind >= 0 && DateTime.UtcNow < funEnd; } }

    void InitFunEvents()
    {
        for (int i = 0; i < funSignals.Length; i++)
            funSignals[i] = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SkibidiFun" + i);
        for (int i = 0; i < particles.Length; i++)
            particles[i] = new PointF((float)funRandom.NextDouble(), (float)funRandom.NextDouble());
    }

    void CloseFunEvents()
    {
        foreach (var signal in funSignals) if (signal != null) signal.Dispose();
    }

    void PollFunEvents()
    {
        for (int i = 0; i < funSignals.Length; i++)
            if (funSignals[i] != null && funSignals[i].WaitOne(0)) StartFun(i);
        if (funKind >= 0 && !FunActive) { funKind = -1; Invalidate(); }
    }

    void StartFun(int kind)
    {
        int duration = 12;
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(FunRegistry))
                if (key != null) duration = Math.Max(3, Math.Min(60, Convert.ToInt32(key.GetValue("Duration", 12))));
        }
        catch { }

        funKind = kind;
        funStart = DateTime.UtcNow;
        funEnd = funStart.AddSeconds(duration);
        Invalidate();
    }

    void RandomFun()
    {
        var choices = new System.Collections.Generic.List<int>();
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(FunRegistry))
                for (int i = 0; i < funSignals.Length; i++)
                    if (key == null || Convert.ToInt32(key.GetValue("Enabled" + i, 1)) != 0) choices.Add(i);
        }
        catch { for (int i = 0; i < funSignals.Length; i++) choices.Add(i); }
        if (choices.Count > 0) StartFun(choices[funRandom.Next(choices.Count)]);
    }

    static Color FunColor(int index, int alpha)
    {
        Color[] colors = { Color.FromArgb(240, 133, 119), Color.FromArgb(239, 191, 99),
            Color.FromArgb(100, 191, 168), Color.FromArgb(111, 164, 222), Color.FromArgb(186, 139, 218) };
        Color c = colors[index % colors.Length];
        return Color.FromArgb(alpha, c.R, c.G, c.B);
    }

    void DrawFun(Graphics g)
    {
        float w = ClientSize.Width, h = ClientSize.Height;
        if (w < 100 || h < 100) return;
        double t = (DateTime.UtcNow - funStart).TotalSeconds;
        if (funKind == 5)
        {
            for (int i = 0; i < 6; i++)
            {
                float phase = (float)((t * 0.45 + i / 6.0) % 1.0);
                float radius = Math.Min(w, h) * (0.04f + phase * 0.46f);
                using (var pen = new Pen(FunColor(i, (int)(210 * (1 - phase))), Math.Max(2, w / 300)))
                    g.DrawEllipse(pen, w / 2 - radius, h / 2 - radius, radius * 2, radius * 2);
            }
            return;
        }
        if (funKind == 6)
        {
            using (var font = new Font("Arial", Math.Max(20, w / 20), FontStyle.Bold, GraphicsUnit.Pixel))
            {
                string text = "Skibidi!";
                SizeF s = g.MeasureString(text, font);
                for (int i = 0; i < 5; i++)
                    using (var brush = new SolidBrush(FunColor(i + (int)(t*3), 255)))
                        g.DrawString(text, font, brush, (w-s.Width)/2 + i*2, h*0.2f + i*3);
            }
            return;
        }
        if (funKind == 4)
        {
            for (int i = 0; i < 5; i++)
                using (var pen = new Pen(FunColor(i + (int)t, 150), Math.Max(2, w/250)))
                    g.DrawRectangle(pen, i*4+2, i*4+2, w-i*8-4, h-i*8-4);
            return;
        }
        if (funKind == 8)
        {
            for (int burst = 0; burst < 5; burst++)
            {
                double phase = (t * 0.7 + burst * 0.21) % 1;
                float cx = w * (0.12f + burst * 0.19f), cy = h * (0.18f + (burst%3)*0.17f);
                float radius = (float)phase * Math.Min(w,h) * 0.22f;
                using (var pen = new Pen(FunColor(burst, (int)(255*(1-phase))), 3))
                    for (int ray = 0; ray < 24; ray++)
                    {
                        double a = ray * Math.PI / 12;
                        float dx = (float)Math.Cos(a)*radius, dy = (float)Math.Sin(a)*radius;
                        g.DrawLine(pen, cx+dx*0.75f, cy+dy*0.75f, cx+dx, cy+dy);
                    }
            }
            return;
        }
        if (funKind == 9)
        {
            string[] words = { "POW!", "WHOOSH!", "SPLASH!", "BAM!" };
            using (var font = new Font("Arial", Math.Max(18, w/24), FontStyle.Bold, GraphicsUnit.Pixel))
            for (int i = 0; i < words.Length; i++)
            {
                float x = w * (0.10f + i*0.22f), y = h * (0.2f + 0.12f*(float)Math.Sin(t*3+i));
                using (var brush = new SolidBrush(FunColor(i, 255)))
                    g.DrawString(words[(i+(int)t)%words.Length], font, brush, x, y);
            }
            return;
        }
        int count = funKind == 3 ? 100 : 65;
        for (int i = 0; i < count; i++)
        {
            float x = ((particles[i].X + (float)Math.Sin(t*1.5+i)*0.025f + 1) % 1) * w;
            float y = ((particles[i].Y + (float)t * (0.10f + (i%5)*0.025f)) % 1) * h;
            float size = Math.Max(5, w/95f) * (0.7f + (i%4)*0.2f);
            using (var brush = new SolidBrush(funKind == 3 ? Color.FromArgb(225, 238, 248) : FunColor(i, 230)))
            {
                if (funKind == 7)
                {
                    using (var pen = new Pen(FunColor(i, 180), 2))
                        g.DrawEllipse(pen, x, h-y, size*2, size*2);
                }
                else if (funKind == 10)
                {
                    using (var pen = new Pen(FunColor(i, 220), 2))
                        g.DrawLine(pen, x, y, x-size*3, y-size*5);
                }
                else if (funKind == 3) g.FillEllipse(brush, x, y, size*0.65f, size*0.65f);
                else if (funKind == 0) g.FillRectangle(brush, x, y, size, size*0.55f);
                else
                {
                    string symbol = funKind == 1 ? "★" : "♥";
                    using (var font = new Font("Segoe UI Symbol", size*1.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                        g.DrawString(symbol, font, brush, x, y);
                }
            }
        }
    }
}
