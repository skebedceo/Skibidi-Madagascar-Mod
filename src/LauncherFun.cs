using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed partial class MadagascarLauncher
{
    const string FunProfile = @"Software\SkibidiMod\Fun";
    static readonly string[] FunNames = { "Confetti", "Star shower", "Hearts", "Snow", "Disco", "Pulsing rings", "Rainbow greeting", "Bubbles", "Fireworks", "Comic effects", "Meteor shower" };
    readonly CheckedListBox funList = new CheckedListBox();
    readonly NumericUpDown funDuration = new NumericUpDown();
    readonly Label funStatus = new Label();

    void BuildFunPage(Panel page)
    {
        page.Controls.Add(new Label { Text = "In-game effects", AutoSize = true, Font = new Font("Segoe UI", 13, FontStyle.Bold), Location = new Point(18, 12) });
        page.Controls.Add(new Label { Text = "Select effects to include in random launches with F10.", AutoSize = true, Location = new Point(20, 45) });
        funList.Location = new Point(20, 76);
        funList.Size = new Size(350, 218);
        funList.CheckOnClick = true;
        foreach (string name in FunNames) funList.Items.Add(name, true);
        funList.SelectedIndex = 0;
        page.Controls.Add(funList);
        page.Controls.Add(new Label { Text = "Duration, sec.", AutoSize = true, Location = new Point(20, 304) });
        funDuration.Minimum = 3; funDuration.Maximum = 60; funDuration.Value = 12;
        funDuration.Location = new Point(180, 301); funDuration.Size = new Size(65, 27);
        page.Controls.Add(funDuration);
        var start = new Button { Text = "Launch selection in game", Size = new Size(250, 34), Location = new Point(20, 340) };
        page.Controls.Add(start);
        funStatus.Location = new Point(20, 381); funStatus.AutoSize = true;
        page.Controls.Add(funStatus);
        start.Click += (s,e) => {
            if (funList.SelectedIndex < 0) return;
            try
            {
                SaveFun();
                using (var signal = EventWaitHandle.OpenExisting(@"Local\SkibidiFun" + funList.SelectedIndex)) signal.Set();
                funStatus.Text = "Effect sent to the game.";
            }
            catch { funStatus.Text = "Launch the game through the mod launcher."; }
        };
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(FunProfile))
            {
                funDuration.Value = Math.Max(3, Number(key, "Duration", 12, 60));
                for (int i = 0; i < FunNames.Length; i++) funList.SetItemChecked(i, Number(key, "Enabled" + i, 1, 1) != 0);
            }
        }
        catch { }
    }

    void ResetFun()
    {
        funDuration.Value = 12;
        for (int i = 0; i < FunNames.Length; i++) funList.SetItemChecked(i, true);
    }

    void SaveFun()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(FunProfile))
        {
            Dword(key, "Duration", (int)funDuration.Value);
            for (int i = 0; i < FunNames.Length; i++) Dword(key, "Enabled" + i, funList.GetItemChecked(i) ? 1 : 0);
        }
    }
}
