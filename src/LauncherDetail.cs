using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed partial class MadagascarLauncher
{
    const string DetailProfile = @"Software\SkibidiMod\Detail";
    readonly TrackBar[] detailBars = new TrackBar[6];
    static readonly string[] detailNames = {
        "Color vibrance", "Shadow lift", "Highlight roll-off",
        "Local clarity", "Bloom and clarity radius", "Film grain"
    };
    static readonly string[] detailKeys = {
        "Vibrance", "ShadowLift", "HighlightRoll", "Clarity", "BloomRadius", "Grain"
    };
    static readonly int[] detailDefaults = { 15, 0, 10, 15, 35, 0 };

    void BuildDetailPage(Panel page)
    {
        RegistryKey key = null;
        try { key = Registry.CurrentUser.OpenSubKey(DetailProfile); } catch { }
        try
        {
            for (int i = 0; i < detailBars.Length; i++)
            {
                page.Controls.Add(new Label { Text = detailNames[i], AutoSize = true, Location = new Point(20, 7 + i * 58) });
                var bar = new TrackBar { Minimum = 0, Maximum = 100, TickStyle = TickStyle.None,
                    Size = new Size(350, 28), Location = new Point(17, 26 + i * 58) };
                var value = new Label { AutoSize = true, Location = new Point(380, 26 + i * 58) };
                detailBars[i] = bar;
                bar.Value = Number(key, detailKeys[i], detailDefaults[i], 100);
                value.Text = bar.Value.ToString();
                bar.ValueChanged += (s,e) => value.Text = bar.Value.ToString();
                page.Controls.Add(bar); page.Controls.Add(value);
            }
        }
        finally { if (key != null) key.Dispose(); }
    }

    void ResetDetail()
    {
        for (int i = 0; i < detailBars.Length; i++) detailBars[i].Value = detailDefaults[i];
    }

    void SaveDetail()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(DetailProfile))
            for (int i = 0; i < detailBars.Length; i++) Dword(key, detailKeys[i], detailBars[i].Value);
    }

    string DetailShaderSettings()
    {
        var inv = CultureInfo.InvariantCulture;
        double[] values = {
            detailBars[0].Value / 100.0, detailBars[1].Value / 200.0,
            detailBars[2].Value / 100.0, detailBars[3].Value / 100.0,
            1.0 + detailBars[4].Value * 0.12, detailBars[5].Value / 100.0
        };
        string text = "";
        for (int i = 0; i < values.Length; i++)
            text += detailKeys[i] + "=" + values[i].ToString("0.000", inv) + "\n";
        return text;
    }
}
