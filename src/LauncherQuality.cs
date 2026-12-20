using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class MadagascarLauncher
{
    static readonly string[] qualityNames = { "Performance", "Balanced", "Detailed", "Cinema" };
    static readonly string[] qualityDescriptions = {
        "Minimal processing, without anti-aliasing or bloom.",
        "Moderate sharpening, anti-aliasing and subtle bloom.",
        "More local clarity and anti-aliasing for a crisp image.",
        "Soft tone mapping, warm colors and visible bloom."
    };

    void BuildQualityPage(Panel page)
    {
        page.Controls.Add(new Label { Text = "Image profiles", AutoSize = true,
            Font = new Font("Segoe UI", 13, FontStyle.Bold), Location = new Point(18, 12) });
        page.Controls.Add(new Label { Text = "Choose a profile, then save or launch the game.",
            AutoSize = true, Location = new Point(20, 45) });
        var status = new Label { AutoSize = true, Location = new Point(20, 365),
            ForeColor = Color.FromArgb(65, 80, 105) };
        page.Controls.Add(status);
        for (int i = 0; i < qualityNames.Length; i++)
        {
            int index = i;
            var button = new Button { Text = qualityNames[i], Size = new Size(160, 34),
                Location = new Point(20, 80 + i * 68) };
            page.Controls.Add(button);
            page.Controls.Add(new Label { Text = qualityDescriptions[i], AutoSize = true,
                MaximumSize = new Size(355, 45), Location = new Point(190, 83 + i * 68) });
            button.Click += (s,e) => {
                ApplyQuality(index);
                status.Text = "Selected profile: " + qualityNames[index] + ".";
            };
        }
    }

    void ApplyQuality(int index)
    {
        shaderEnabled.Checked = true;
        shaderStyle.SelectedIndex = 3;
        int[,] baseValues = { {50,50,12}, {55,52,25}, {57,54,32}, {50,60,20} };
        saturation.Value = baseValues[index,0];
        contrast.Value = baseValues[index,1];
        sharpness.Value = baseValues[index,2];
        edgeAA.Checked = index != 0;
        filmic.Checked = index == 3;
        exposure.Value = 50;
        int[,] colors = { {50,50,0,50,0}, {50,50,12,50,8}, {50,50,16,50,5}, {50,50,24,55,12} };
        for (int i = 0; i < colorBars.Length; i++) colorBars[i].Value = colors[index,i];
        int[,] details = { {0,0,0,0,20,0}, {15,0,10,15,35,0}, {20,0,15,30,40,0}, {12,3,25,12,55,5} };
        for (int i = 0; i < detailBars.Length; i++) detailBars[i].Value = details[index,i];
        int[,] filters = {
            {0,65,75,15,0,50,50,0}, {65,75,65,25,0,50,50,100},
            {85,80,65,30,0,50,50,100}, {70,70,60,35,0,50,50,100}
        };
        for (int i = 0; i < filterBars.Length; i++) filterBars[i].Value = filters[index,i];
    }
}
