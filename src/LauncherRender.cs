using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed partial class MadagascarLauncher
{
    readonly CheckBox edgeAA = new CheckBox(), filmic = new CheckBox(), hdTextures = new CheckBox();
    readonly TrackBar exposure = new TrackBar();
    readonly Label exposureValue = new Label();
    const string RenderProfile = @"Software\SkibidiMod\Render";

    void BuildRenderPage(Panel page)
    {
        Check(page, edgeAA, "Edge anti-aliasing", 15);
        Check(page, filmic, "Cinematic tone mapping", 48);
        Slider(page, exposure, exposureValue, "Exposure", 85, 100);
        Check(page, hdTextures, "HD 2× for individual PNGs (experimental)", 162);
        page.Controls.Add(new Label {
            Text = "The HD pack upscales individual Images PNGs.\nTextures inside level archives remain unchanged.",
            AutoSize = true, Location = new Point(20, 200), ForeColor = Color.FromArgb(78, 82, 100)
        });
        edgeAA.Checked = true;
        filmic.Checked = false;
        hdTextures.Checked = false;
        exposure.Value = 50;
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RenderProfile))
            {
                edgeAA.Checked = Number(key, "EdgeAA", 1, 1) != 0;
                filmic.Checked = Number(key, "Filmic", 0, 1) != 0;
                hdTextures.Checked = Number(key, "HDTextures", 0, 1) != 0;
                exposure.Value = Number(key, "Exposure", 50, 100);
            }
        }
        catch { }
        exposureValue.Text = exposure.Value.ToString();
    }

    void SaveRender()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(RenderProfile))
        {
            Dword(key, "EdgeAA", edgeAA.Checked ? 1 : 0);
            Dword(key, "Filmic", filmic.Checked ? 1 : 0);
            Dword(key, "HDTextures", hdTextures.Checked ? 1 : 0);
            Dword(key, "Exposure", exposure.Value);
            Dword(key, "ResolutionVersion", 1);
        }
    }

    void ResetRender()
    {
        edgeAA.Checked = true;
        filmic.Checked = hdTextures.Checked = false;
        exposure.Value = 50;
    }
}
