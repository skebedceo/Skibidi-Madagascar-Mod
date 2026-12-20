using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed partial class MadagascarLauncher
{
    const string ColorProfile = @"Software\SkibidiMod\Color";
    readonly TrackBar[] colorBars = new TrackBar[5];
    readonly Label[] colorValues = new Label[5];
    static readonly string[] colorNames = { "Brightness", "Gamma", "Highlight bloom", "Temperature", "Vignette" };
    static readonly string[] colorKeys = { "Brightness", "Gamma", "Bloom", "Temperature", "Vignette" };
    static readonly int[] colorDefaults = { 50, 50, 12, 50, 8 };

    void BuildColorPage(Panel page)
    {
        RegistryKey key = null;
        try { key = Registry.CurrentUser.OpenSubKey(ColorProfile); } catch { }
        try
        {
            for (int i = 0; i < colorBars.Length; i++)
            {
                int n = i;
                page.Controls.Add(new Label { Text = colorNames[i], AutoSize = true, Location = new Point(20, 10 + i * 58) });
                var bar = new TrackBar { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None,
                    Size = new Size(350, 28), Location = new Point(17, 30 + i * 58) };
                var value = new Label { AutoSize = true, Location = new Point(380, 30 + i * 58) };
                colorBars[i] = bar; colorValues[i] = value;
                bar.Value = Number(key, colorKeys[i], colorDefaults[i], 100);
                value.Text = bar.Value.ToString();
                bar.ValueChanged += (s,e) => value.Text = bar.Value.ToString();
                page.Controls.Add(bar); page.Controls.Add(value);
            }
        }
        finally { if (key != null) key.Dispose(); }
    }

    void ResetColor()
    {
        for (int i = 0; i < colorBars.Length; i++) colorBars[i].Value = colorDefaults[i];
    }

    void SaveColor()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(ColorProfile))
            for (int i = 0; i < colorBars.Length; i++) Dword(key, colorKeys[i], colorBars[i].Value);
    }

    string ColorShaderSettings()
    {
        var inv = CultureInfo.InvariantCulture;
        return "Brightness=" + ((colorBars[0].Value - 50) / 100.0).ToString("0.000", inv) + "\n" +
            "Gamma=" + (0.5 + colorBars[1].Value / 100.0).ToString("0.000", inv) + "\n" +
            "Bloom=" + (colorBars[2].Value / 100.0).ToString("0.000", inv) + "\n" +
            "Temperature=" + ((colorBars[3].Value - 50) / 250.0).ToString("0.000", inv) + "\n" +
            "Vignette=" + (colorBars[4].Value / 100.0).ToString("0.000", inv) + "\n";
    }
}
