using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

internal static class SkibidiGamepad
{
    [StructLayout(LayoutKind.Sequential)] struct Pad { public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [StructLayout(LayoutKind.Sequential)] struct State { public uint Packet; public Pad Pad; }
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index, out State state);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [StructLayout(LayoutKind.Sequential)] struct Keyboard { public ushort Vk, Scan; public uint Flags, Time; public UIntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] struct Mouse { public int X, Y; public uint Data, Flags, Time; public UIntPtr Extra; }
    [StructLayout(LayoutKind.Explicit)] struct Union { [FieldOffset(0)] public Keyboard Key; [FieldOffset(0)] public Mouse Mouse; }
    [StructLayout(LayoutKind.Sequential)] struct Input { public uint Type; public Union Data; }
    [DllImport("user32.dll", SetLastError=true)] static extern uint SendInput(uint count, Input[] input, int size);
    static readonly ushort[] masks = { 0x1000,0x2000,0x4000,0x8000,0x100,0x200,0x20,0x10,0x40,0x80,1,2,4,8 };
    static readonly string[] actions = { "Forward","Backward","TurnLeft","TurnRight","Jump","Action","Fire","Alternate Attack","Show UI","CameraUp","CameraDown","CameraLeft","CameraRight","Pause","ResetCamera","TakeScreenshot" };

    static void Key(int scan, bool up)
    {
        var input = new Input { Type = 1 };
        input.Data.Key = new Keyboard { Scan = (ushort)(scan & 0x7f), Flags = 8u | ((scan & 0x80) != 0 ? 1u : 0u) | (up ? 2u : 0u) };
        SendInput(1, new Input[] { input }, Marshal.SizeOf(typeof(Input)));
    }

    [STAThread] static void Main(string[] args)
    {
        int pid;
        if (args.Length != 1 || !Int32.TryParse(args[0], out pid)) return;
        var held = new HashSet<int>();
        try
        {
            using (var game = Process.GetProcessById(pid))
            using (var pad = Registry.CurrentUser.OpenSubKey(@"Software\SkibidiMod\Gamepad"))
            using (var keys = Registry.CurrentUser.OpenSubKey(@"Software\Activision\Madagascar\Settings\Controls\Player1"))
            {
                if (pad == null || keys == null) return;
                int threshold = Math.Max(0, Math.Min(254, Convert.ToInt32(pad.GetValue("TriggerThreshold", 30))));
                bool ps4 = Convert.ToInt32(pad.GetValue("DeviceType", 0)) == 1;
                int deadzone = Math.Max(0, Math.Min(95, Convert.ToInt32(pad.GetValue("StickDeadzone", 20)))) * 32767 / 100;
                int[] scans = new int[24];
                for (int i = 0; i < scans.Length; i++)
                {
                    int action = Convert.ToInt32(pad.GetValue("Button" + i, 0)) - 1;
                    if (action < 0 || action >= actions.Length) continue;
                    for (int slot = 1; slot <= 3; slot++)
                    {
                        int packed = Convert.ToInt32(keys.GetValue(actions[action] + slot, 0));
                        if ((packed >> 16) == 1) { scans[i] = packed & 0xffff; break; }
                    }
                }
                while (!game.HasExited)
                {
                    uint foreground;
                    GetWindowThreadProcessId(GetForegroundWindow(), out foreground);
                    var next = new HashSet<int>();
                    State state;
                    bool connected;
                    if (ps4)
                    {
                        WindowsGamepad.Sample sample;
                        connected = WindowsGamepad.Read(out sample);
                        state = new State { Pad = new Pad { Buttons = sample.Buttons, LT = sample.LT, RT = sample.RT,
                            LX = sample.LX, LY = sample.LY, RX = sample.RX, RY = sample.RY } };
                    }
                    else connected = XInputGetState(0, out state) == 0;
                    if (foreground == (uint)pid && connected)
                    {
                        bool[] sticks = { state.Pad.LY > deadzone, state.Pad.LY < -deadzone,
                            state.Pad.LX < -deadzone, state.Pad.LX > deadzone, state.Pad.RY > deadzone,
                            state.Pad.RY < -deadzone, state.Pad.RX < -deadzone, state.Pad.RX > deadzone };
                        for (int i = 0; i < scans.Length; i++)
                        {
                            bool down = i < 14 ? (state.Pad.Buttons & masks[i]) != 0 :
                                i < 16 ? (i == 14 ? state.Pad.LT : state.Pad.RT) > threshold : sticks[i-16];
                            if (down && scans[i] != 0) next.Add(scans[i]);
                        }
                    }
                    foreach (int scan in held) if (!next.Contains(scan)) Key(scan, true);
                    foreach (int scan in next) if (!held.Contains(scan)) Key(scan, false);
                    held = next;
                    Thread.Sleep(10);
                }
            }
        }
        catch { }
        finally { foreach (int scan in held) Key(scan, true); }
    }
}
