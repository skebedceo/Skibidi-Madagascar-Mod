using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

using System.Runtime.InteropServices;
using System.Windows.Forms;


internal sealed partial class SkibidiOverlay : Form
{
    const int HotkeyMessage = 0x0312;
    static readonly IntPtr Topmost = new IntPtr(-1);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref PointNative point);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window, int id);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct PointNative { public int X, Y; }
    readonly Timer timer = new Timer();
    bool banner;
    bool sawGame;
    readonly DateTime started = DateTime.UtcNow;
    DateTime nextCheck;
    IntPtr gameWindow;
    public SkibidiOverlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;
        InitFunEvents();
        timer.Interval = 80;
        timer.Tick += (s,e) => { if (!PollLifetime()) return; PollFunEvents(); RefreshOverlay(); };
        timer.Start();
    }

    protected override CreateParams CreateParams
    {
        get { var p = base.CreateParams; p.ExStyle |= 0x00000080 | 0x00000020 | 0x00080000 | 0x00000008; return p; }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RegisterHotKey(Handle, 7, 0, (uint)Keys.F7);

        RegisterHotKey(Handle, 10, 0, (uint)Keys.F10);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        UnregisterHotKey(Handle, 7); UnregisterHotKey(Handle, 10);
        CloseFunEvents(); timer.Dispose(); base.OnFormClosed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == HotkeyMessage)
        {
            int id = m.WParam.ToInt32();
            if (id == 7) banner = !banner;

            if (id == 10) RandomFun();
            Invalidate(); return;
        }
        base.WndProc(ref m);
    }

    bool PollLifetime()
    {
        if (DateTime.UtcNow < nextCheck) return true;
        nextCheck = DateTime.UtcNow.AddSeconds(1);
        bool running = false;
        gameWindow = IntPtr.Zero;
        foreach (var process in Process.GetProcessesByName("GAME"))
        {
            using (process)
                try
                {
                    if (GameLanguage.IsExecutable(process.MainModule.FileName))
                    { running = true; gameWindow = process.MainWindowHandle; }
                }
                catch { }
        }
        if (running) sawGame = true;
        else if (sawGame || (DateTime.UtcNow - started).TotalSeconds > 30) { Close(); return false; }
        return true;
    }

    void RefreshOverlay()
    {
        if (!banner && !FunActive) { Hide(); return; }
        IntPtr window = gameWindow;
        Rect r; PointNative p = new PointNative();
        if (window == IntPtr.Zero || !IsWindowVisible(window) || !GetClientRect(window, out r) || !ClientToScreen(window, ref p))
        { Hide(); return; }
        int w = Math.Max(1, r.Right-r.Left), h = Math.Max(1, r.Bottom-r.Top);
        if (Bounds != new Rectangle(p.X,p.Y,w,h)) SetBounds(p.X,p.Y,w,h);
        if (!Visible) Show();
        SetWindowPos(Handle, Topmost, p.X,p.Y,w,h, 0x0010 | 0x0040);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        if (banner)
            using (var font = new Font("Arial", 16, FontStyle.Bold))
            using (var brush = new SolidBrush(Color.White))
                g.DrawString("Mod mode enabled", font, brush, 12, 12);
        if (FunActive) DrawFun(g);
    }

    [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new SkibidiOverlay()); }
}
