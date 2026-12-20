using System;
using System.Runtime.InteropServices;

internal static class WindowsGamepad
{
    [StructLayout(LayoutKind.Sequential)] struct JoyInfo
    {
        public uint Size, Flags, X, Y, Z, R, U, V, Buttons, ButtonNumber, Pov, R1, R2;
    }
    [DllImport("winmm.dll")] static extern uint joyGetPosEx(uint id, ref JoyInfo info);
    internal struct Sample
    {
        public ushort Buttons;
        public byte LT, RT;
        public short LX, LY, RX, RY;
    }
    static short Axis(uint value) { return (short)Math.Max(-32768, Math.Min(32767, (int)Math.Min(value, 65535u) - 32768)); }
    internal static bool Read(out Sample sample)
    {
        sample = new Sample();
        JoyInfo j = new JoyInfo();
        j.Size = (uint)Marshal.SizeOf(typeof(JoyInfo));
        j.Flags = 0xff;
        bool found = false;
        for (uint id = 0; id < 16; id++)
            if (joyGetPosEx(id, ref j) == 0) { found = true; break; }
        if (!found) return false;
        uint b = j.Buttons;
        if ((b & 2) != 0) sample.Buttons |= 0x1000;
        if ((b & 4) != 0) sample.Buttons |= 0x2000;
        if ((b & 1) != 0) sample.Buttons |= 0x4000;
        if ((b & 8) != 0) sample.Buttons |= 0x8000;
        if ((b & 16) != 0) sample.Buttons |= 0x100;
        if ((b & 32) != 0) sample.Buttons |= 0x200;
        if ((b & 64) != 0) sample.LT = 255;
        if ((b & 128) != 0) sample.RT = 255;
        if ((b & 256) != 0) sample.Buttons |= 0x20;
        if ((b & 512) != 0) sample.Buttons |= 0x10;
        if ((b & 1024) != 0) sample.Buttons |= 0x40;
        if ((b & 2048) != 0) sample.Buttons |= 0x80;
        if (j.Pov < 36000)
        {
            int angle = (int)j.Pov;
            if (angle >= 31500 || angle <= 4500) sample.Buttons |= 1;
            if (angle >= 4500 && angle <= 13500) sample.Buttons |= 8;
            if (angle >= 13500 && angle <= 22500) sample.Buttons |= 2;
            if (angle >= 22500 && angle <= 31500) sample.Buttons |= 4;
        }
        sample.LX = Axis(j.X);
        sample.LY = (short)(~Axis(j.Y));
        sample.RX = Axis(j.Z);
        sample.RY = (short)(~Axis(j.R));
        return true;
    }
}
