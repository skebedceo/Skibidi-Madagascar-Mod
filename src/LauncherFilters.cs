using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed partial class MadagascarLauncher
{
    const string FilterProfile = @"Software\SkibidiMod\Filters";
    readonly TrackBar[] filterBars = new TrackBar[8];
    static readonly string[] filterNames = {
        "Anti-aliasing strength", "Sharpening halo limit", "Bloom threshold",
        "Bloom threshold softness", "Black point", "White point",
        "Green / magenta tint", "Gradient banding reduction"
    };
    static readonly string[] filterKeys = {
        "AAStrength", "SharpenLimit", "BloomThreshold", "BloomSoftness",
        "BlackPoint", "WhitePoint", "Tint", "Dither"
    };
    static readonly int[] filterDefaults = { 65, 75, 65, 25, 0, 50, 50, 100 };

    void BuildFilterPage(Panel page)
    {
        RegistryKey key = null;
        try { key = Registry.CurrentUser.OpenSubKey(FilterProfile); } catch { }
        try
        {
            for (int i = 0; i < filterBars.Length; i++)
            {
                page.Controls.Add(new Label { Text = filterNames[i], AutoSize = true, Location = new Point(20, 2 + i * 49) });
                var bar = new TrackBar { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None,
                    Size = new Size(350, 25), Location = new Point(17, 21 + i * 49) };
                var value = new Label { AutoSize = true, Location = new Point(380, 20 + i * 49) };
                filterBars[i] = bar;
                bar.Value = Number(key, filterKeys[i], filterDefaults[i], 100);
                value.Text = bar.Value.ToString();
                bar.ValueChanged += (s,e) => value.Text = bar.Value.ToString();
                page.Controls.Add(bar); page.Controls.Add(value);
            }
        }
        finally { if (key != null) key.Dispose(); }
    }

    void ResetFilters()
    {
        for (int i = 0; i < filterBars.Length; i++) filterBars[i].Value = filterDefaults[i];
    }

    void SaveFilters()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(FilterProfile))
            for (int i = 0; i < filterBars.Length; i++) Dword(key, filterKeys[i], filterBars[i].Value);
    }

    string FilterShaderSettings()
    {
        var inv = CultureInfo.InvariantCulture;
        double[] values = {
            filterBars[0].Value / 100.0, filterBars[1].Value / 100.0,
            filterBars[2].Value / 100.0, filterBars[3].Value / 100.0,
            filterBars[4].Value * 0.0015, 0.8 + filterBars[5].Value * 0.004,
            (filterBars[6].Value - 50) / 1000.0, filterBars[7].Value / 100.0
        };
        string text = "";
        for (int i = 0; i < values.Length; i++)
            text += filterKeys[i] + "=" + values[i].ToString("0.000", inv) + "\n";
        return text;
    }
}
