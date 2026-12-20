using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

internal static class DisplayModes
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplaySettingsW")]
    static extern bool EnumDisplaySettings(string device, int mode, IntPtr devmode);
    [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();

    internal static List<Size> Read()
    {
        var sizes = new List<Size>();
        const int size = 220; // sizeof(DEVMODEW), without driver-private data
        IntPtr p = Marshal.AllocHGlobal(size);
        try
        {
            for (int i = 0; i < 4096; i++)
            {
                for (int j = 0; j < size; j += 4) Marshal.WriteInt32(p, j, 0);
                Marshal.WriteInt16(p, 68, size);
                if (!EnumDisplaySettings(null, i, p)) break;
                int bpp = Marshal.ReadInt32(p, 168);
                int w = Marshal.ReadInt32(p, 172), h = Marshal.ReadInt32(p, 176);
                var s = new Size(w, h);
                if (bpp >= 32 && w >= 640 && h >= 480 && w <= 16384 && h <= 16384 && !sizes.Contains(s))
                    sizes.Add(s);
            }
        }
        finally { Marshal.FreeHGlobal(p); }
        sizes.Sort((a,b) => a.Width != b.Width ? a.Width.CompareTo(b.Width) : a.Height.CompareTo(b.Height));
        return sizes;
    }

    internal static string Name(Size s) { return s.Width + "x" + s.Height; }
}
