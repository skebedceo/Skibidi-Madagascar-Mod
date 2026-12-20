using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed partial class MadagascarLauncher
{
    readonly ComboBox gameLanguage = new ComboBox();
    readonly Label languageStatus = new Label();
    int SelectedLanguage { get { return gameLanguage.SelectedIndex == GameLanguage.Russian ? GameLanguage.Russian : GameLanguage.English; } }
    string SelectedGameDirectory { get { return GameLanguage.DirectoryFor(SelectedLanguage); } }

    void BuildLanguagePage(Panel page)
    {
        page.Controls.Add(new Label { Text = "Game language", AutoSize = true, Location = new Point(20, 15) });
        gameLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
        gameLanguage.Items.AddRange(new object[] { "English", "Русский" });
        gameLanguage.Location = new Point(20, 42);
        gameLanguage.Size = new Size(230, 28);
        gameLanguage.SelectedIndex = GameLanguage.Read();
        page.Controls.Add(gameLanguage);
        languageStatus.AutoSize = true;
        languageStatus.MaximumSize = new Size(520, 0);
        languageStatus.Location = new Point(20, 88);
        languageStatus.ForeColor = Color.FromArgb(65, 80, 105);
        page.Controls.Add(languageStatus);
        page.Controls.Add(new Label { Text = "Save your selection, then click Play to launch this version.",
            AutoSize = true, MaximumSize = new Size(520, 0), Location = new Point(20, 145) });
        gameLanguage.SelectedIndexChanged += (s,e) => UpdateLanguageStatus();
        UpdateLanguageStatus();
    }
    void UpdateLanguageStatus()
    {
        languageStatus.Text = GameLanguage.Installed(SelectedLanguage)
            ? "Selected version is installed."
            : "This version is missing. Install it in " + (SelectedLanguage == GameLanguage.Russian ? "Game" : "GameEnglish") + " first.";
    }
    void ResetLanguage()
    {
        gameLanguage.SelectedIndex = GameLanguage.Installed(GameLanguage.English) ? GameLanguage.English : GameLanguage.Russian;
    }
}
