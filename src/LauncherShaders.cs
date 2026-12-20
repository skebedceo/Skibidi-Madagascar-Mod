using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed partial class MadagascarLauncher
{
    readonly CheckBox shaderEnabled = new CheckBox();
    readonly ComboBox shaderStyle = new ComboBox();
    readonly TrackBar saturation = new TrackBar(), contrast = new TrackBar(), sharpness = new TrackBar();
    readonly Label saturationValue = new Label(), contrastValue = new Label(), sharpnessValue = new Label();
    const string ShaderProfile = @"Software\SkibidiMod\Graphics";
    bool applyingStyle;

    void BuildShaderPage(Panel page)
    {
        shaderEnabled.Text = "Enable ReShade effects";
        shaderEnabled.AutoSize = true;
        shaderEnabled.Location = new Point(15, 8);
        page.Controls.Add(shaderEnabled);
        shaderStyle.DropDownStyle = ComboBoxStyle.DropDownList;
        shaderStyle.Items.AddRange(new object[] { "Natural", "Vivid", "Cinematic", "Custom" });
        shaderStyle.SelectedIndex = 0;
        shaderStyle.Location = new Point(245, 6);
        shaderStyle.Size = new Size(190, 25);
        page.Controls.Add(shaderStyle);
        Slider(page, saturation, saturationValue, "Saturation", 40, 100);
        Slider(page, contrast, contrastValue, "Contrast", 106, 100);
        Slider(page, sharpness, sharpnessValue, "Sharpening", 172, 100);
        shaderEnabled.Checked = true;
        saturation.Value = 55; contrast.Value = 52; sharpness.Value = 25;
        shaderStyle.SelectedIndexChanged += (s,e) => {
            if (applyingStyle || shaderStyle.SelectedIndex == 3) return;
            applyingStyle = true;
            int n = shaderStyle.SelectedIndex;
            saturation.Value = n == 1 ? 75 : n == 2 ? 48 : 55;
            contrast.Value = n == 1 ? 60 : n == 2 ? 65 : 52;
            sharpness.Value = n == 1 ? 35 : n == 2 ? 15 : 25;
            applyingStyle = false;
        };
        EventHandler changed = (s,e) => { if (!applyingStyle) { applyingStyle = true; shaderStyle.SelectedIndex = 3; applyingStyle = false; } };
        saturation.ValueChanged += changed; contrast.ValueChanged += changed; sharpness.ValueChanged += changed;
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(ShaderProfile))
            {
                if (key == null) return;
                applyingStyle = true;
                shaderEnabled.Checked = Number(key, "Enabled", 1, 1) != 0;
                shaderStyle.SelectedIndex = Number(key, "Style", 0, 3);
                saturation.Value = Number(key, "Saturation", 55, 100);
                contrast.Value = Number(key, "Contrast", 52, 100);
                sharpness.Value = Number(key, "Sharpness", 25, 100);
                applyingStyle = false;
            }
        }
        catch { applyingStyle = false; }
        saturationValue.Text = saturation.Value.ToString();
        contrastValue.Text = contrast.Value.ToString();
        sharpnessValue.Text = sharpness.Value.ToString();
    }

    void SaveShaders()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(ShaderProfile))
        {
            Dword(key, "Enabled", shaderEnabled.Checked ? 1 : 0);
            Dword(key, "Style", shaderStyle.SelectedIndex);
            Dword(key, "Saturation", saturation.Value);
            Dword(key, "Contrast", contrast.Value);
            Dword(key, "Sharpness", sharpness.Value);
        }
        string game = SelectedGameDirectory;
        if (!File.Exists(Path.Combine(game, "d3d9.dll"))) return;
        var inv = CultureInfo.InvariantCulture;
        string text = "Techniques=" + (shaderEnabled.Checked ? "Skibidi@Skibidi.fx" : "") +
            "\nTechniqueSorting=Skibidi@Skibidi.fx\n\n[Skibidi.fx]\n" +
            "Saturation=" + (saturation.Value / 50.0).ToString("0.000", inv) + "\n" +
            "Contrast=" + (contrast.Value / 50.0).ToString("0.000", inv) + "\n" +
            "Sharpness=" + (sharpness.Value / 100.0).ToString("0.000", inv) + "\n" +
            "Warmth=" + (shaderStyle.SelectedIndex == 2 ? "0.025" : "0.000") + "\n" +
            ColorShaderSettings() +
            DetailShaderSettings() +
            FilterShaderSettings() +
            "EdgeAA=" + (edgeAA.Checked ? "1.0" : "0.0") + "\n" +
            "Filmic=" + (filmic.Checked ? "1.0" : "0.0") + "\n" +
            "Exposure=" + ((exposure.Value - 50) / 50.0).ToString("0.000", inv) + "\n";
        File.WriteAllText(Path.Combine(game, "SkibidiPreset.ini"), text);
        string ini = Path.Combine(game, "ReShade.ini");
        if (!File.Exists(ini))
            File.WriteAllText(ini, "[GENERAL]\nEffectSearchPaths=.\\\nPresetPath=.\\SkibidiPreset.ini\n");
        if (File.Exists(ini))
        {
            string config = File.ReadAllText(ini);
            string backup = ini + ".skibidi-backup";
            if (!File.Exists(backup)) File.Copy(ini, backup);
            if (System.Text.RegularExpressions.Regex.IsMatch(config, @"(?m)^PresetPath="))
                config = System.Text.RegularExpressions.Regex.Replace(config, @"(?m)^PresetPath=[^\r\n]*", @"PresetPath=.\SkibidiPreset.ini");
            else if (config.Contains("[GENERAL]"))
                config = config.Replace("[GENERAL]", "[GENERAL]\nPresetPath=.\\SkibidiPreset.ini");
            config = EnsureShaderSearchPath(config);
            File.WriteAllText(ini, config);
        }
    }

    static string EnsureShaderSearchPath(string config)
    {
        var match = System.Text.RegularExpressions.Regex.Match(config, @"(?m)^EffectSearchPaths=([^\r\n]*)");
        if (match.Success)
        {
            string paths = match.Groups[1].Value;
            foreach (string path in paths.Split(','))
                if (path.Trim().TrimEnd('\\', '/') == ".") return config;
            string updated = "EffectSearchPaths=" + (paths.Length == 0 ? "" : paths + ",") + @".\";
            return config.Substring(0, match.Index) + updated + config.Substring(match.Index + match.Length);
        }
        return config.Replace("[GENERAL]", "[GENERAL]\nEffectSearchPaths=.\\");
    }

    void ResetShaders()
    {
        applyingStyle = true;
        shaderEnabled.Checked = true;
        shaderStyle.SelectedIndex = 0;
        saturation.Value = 55;
        contrast.Value = 52;
        sharpness.Value = 25;
        applyingStyle = false;
        saturationValue.Text = saturation.Value.ToString();
        contrastValue.Text = contrast.Value.ToString();
        sharpnessValue.Text = sharpness.Value.ToString();
    }
}
