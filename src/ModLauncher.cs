using System;
using System.Diagnostics;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed partial class MadagascarLauncher : Form
{
    const string Profile = @"Software\Activision\Madagascar\Settings";
    readonly CheckBox mouse = new CheckBox(), invert = new CheckBox(), shadows = new CheckBox(),
        fsaa = new CheckBox(), clipping = new CheckBox(), rumble = new CheckBox();
    readonly TrackBar sensitivity = new TrackBar(), distance = new TrackBar(),
        music = new TrackBar(), effects = new TrackBar();
    readonly ComboBox resolution = new ComboBox();
    readonly List<Size> displayModes = new List<Size>();
    readonly Label resolutionNotice = new Label();
    readonly Label sensitivityValue = new Label(), distanceValue = new Label(),
        musicValue = new Label(), effectsValue = new Label();
    readonly Panel pagesHost = new Panel();
    readonly FlowLayoutPanel navigation = new FlowLayoutPanel();
    readonly List<Panel> pages = new List<Panel>();
    readonly List<Button> navigationButtons = new List<Button>();

    static void Check(Control parent, CheckBox box, string title, int y)
    {
        box.Text = title;
        box.AutoSize = true;
        box.Location = new Point(20, y);
        parent.Controls.Add(box);
    }

    static void Slider(Control parent, TrackBar bar, Label value, string title, int y, int maximum)
    {
        parent.Controls.Add(new Label { Text = title, AutoSize = true, Location = new Point(20, y) });
        bar.Minimum = 0;
        bar.Maximum = maximum;
        bar.TickStyle = TickStyle.None;
        bar.AutoSize = false;
        bar.Size = new Size(330, 28);
        bar.Location = new Point(17, y + 22);
        value.AutoSize = false;
        value.Size = new Size(48, 25);
        value.TextAlign = ContentAlignment.MiddleCenter;
        value.Text = bar.Value.ToString();
        value.Location = new Point(355, y + 23);
        bar.ValueChanged += (s, e) => { value.Text = bar.Value.ToString(); };
        parent.Controls.Add(bar);
        parent.Controls.Add(value);
    }

    public MadagascarLauncher()
    {
        Text = "Skibidi Madagascar — Control Center";
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        var area = Screen.PrimaryScreen.WorkingArea;
        ClientSize = new Size(Math.Min(1040, Math.Max(800, area.Width - 60)), Math.Min(740, Math.Max(540, area.Height - 70)));
        MinimumSize = new Size(800, 540);
        BackColor = ShellBackground;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        Font = new Font("Segoe UI", 10);
        BuildShell();

        var graphics = Page("Graphics");
        graphics.Controls.Add(new Label { Text = "Display resolution", AutoSize = true, Location = new Point(20, 15) });
        resolution.DropDownStyle = ComboBoxStyle.DropDownList;
        resolution.Location = new Point(20, 40);
        resolution.Size = new Size(190, 25);
        displayModes.AddRange(DisplayModes.Read());
        foreach (var mode in displayModes) resolution.Items.Add(DisplayModes.Name(mode));
        if (resolution.Items.Count == 0)
            resolution.Items.AddRange(new object[] { "640x480", "800x600", "1024x768", "1280x960" });
        var desktop = Screen.PrimaryScreen.Bounds;
        string desktopMode = ClosestMode(desktop.Size);
        graphics.Controls.Add(resolution);
        graphics.Controls.Add(new Label { Text = "Game quality preset", AutoSize = true, Location = new Point(235, 15) });
        var nativeResolution = new Button { Text = "Match monitor", Location = new Point(20, 72), Size = new Size(190, 29) };
        graphics.Controls.Add(nativeResolution);
        nativeResolution.Click += (s,e) => { resolution.SelectedItem = desktopMode; };
        Check(graphics, shadows, "Detailed shadows", 112);
        Check(graphics, fsaa, "Anti-aliasing", 142);
        Check(graphics, clipping, "Distance clipping (fog)", 172);
        Slider(graphics, distance, distanceValue, "Draw distance", 204, 100);
        resolutionNotice.AutoSize = true;
        resolutionNotice.Location = new Point(20, 282);
        resolutionNotice.ForeColor = Color.FromArgb(65, 80, 105);
        graphics.Controls.Add(resolutionNotice);
        var checkGraphics = new Button { Text = "Check ReShade", Location = new Point(20, 315), Size = new Size(175, 30) };
        graphics.Controls.Add(checkGraphics);
        checkGraphics.Click += (s,e) => CheckGraphics();
        bool hasReShade = File.Exists(Path.Combine(GameLanguage.DirectoryFor(GameLanguage.Read()), "d3d9.dll"));
        graphics.Controls.Add(new Label {
            Text = hasReShade ? "Launch the modded game to check." : "Install ReShade and d3d8to9 for effects.",
            AutoSize = true, Location = new Point(20, 355), ForeColor = Color.FromArgb(65, 80, 105)
        });

        var camera = Page("Camera");
        Check(camera, mouse, "Mouse camera control", 20);
        Check(camera, invert, "Invert vertical movement", 55);
        Slider(camera, sensitivity, sensitivityValue, "Mouse sensitivity", 100, 100);

        var sound = Page("Audio");
        Slider(sound, music, musicValue, "Music volume", 18, 100);
        Slider(sound, effects, effectsValue, "Effects volume", 95, 100);
        Check(sound, rumble, "Controller vibration", 177);
        BuildWindowsFixControls(sound);
        BuildControlsPage(Page("Keyboard"));
        BuildGamepadPage(Page("Controller"));
        BuildShaderPage(Page("Effects"));
        BuildRenderPage(Page("Enhancements"));
        BuildColorPage(Page("Color & Light"));
        BuildDetailPage(Page("Details"));
        BuildFilterPage(Page("Filters"));
        BuildQualityPage(Page("Profiles"));
        BuildFunPage(Page("Fun Effects"));
        BuildLanguagePage(Page("Language"));
        var presets = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(230, 40), Size = new Size(190, 25) };
        graphics.Controls.Add(presets);
        presets.Items.AddRange(new object[] { "Apply preset…", "Low", "Medium", "High" });
        presets.SelectedIndex = 0;
        presets.SelectedIndexChanged += (s, e) => {
            int choice = presets.SelectedIndex;
            if (choice <= 0) return;
            shadows.Checked = choice >= 2;
            fsaa.Checked = choice == 3;
            clipping.Checked = choice == 1;
            distance.Value = choice == 1 ? 40 : choice == 2 ? 70 : 100;
            presets.SelectedIndex = 0;
        };

        LoadSettings();
        FinishShell();
        resetButton.Click += (s, e) => {
            SetDefaults(); ResetGameBindings(); ResetShaders(); ResetRender(); ResetColor(); ResetDetail(); ResetFilters(); ResetFun(); ResetLanguage();
            MarkDirty("Defaults restored");
        };
        saveButton.Click += (s, e) => { if (SaveSettings()) MarkSaved(); };
        playButton.Click += async (s, e) => await StartPlay();
    }

    void SetDefaults()
    {
        var screen = Screen.PrimaryScreen.Bounds;
        string preferred = ClosestMode(screen.Size);
        resolution.SelectedItem = preferred;
        shadows.Checked = true;
        fsaa.Checked = false;
        clipping.Checked = false;
        distance.Value = 100;
        mouse.Checked = true;
        invert.Checked = false;
        sensitivity.Value = 50;
        music.Value = effects.Value = 75;
        rumble.Checked = true;
    }

    string ClosestMode(Size target)
    {
        string best = null;
        double score = Double.MaxValue;
        foreach (object item in resolution.Items)
        {
            string[] parts = Convert.ToString(item).Split('x');
            int w, h;
            if (parts.Length != 2 || !Int32.TryParse(parts[0], out w) || !Int32.TryParse(parts[1], out h) || h == 0) continue;
            double diff = Math.Abs(w - target.Width) + Math.Abs(h - target.Height) +
                1000 * Math.Abs((double)w/h - (double)target.Width/Math.Max(1, target.Height));
            if (diff < score) { score = diff; best = Convert.ToString(item); }
        }
        return best ?? "1280x960";
    }

    void CheckGraphics()
    {
        string game = SelectedGameDirectory;
        string log = Path.Combine(game, "ReShade.log");
        if (!File.Exists(log)) { MessageBox.Show(this, "Launch the game through the launcher to create a log.", Text); return; }
        try
        {
            string text = File.ReadAllText(log);
            bool compiled = System.Text.RegularExpressions.Regex.IsMatch(text, @"Successfully compiled '[^'\r\n]*Skibidi\.fx'");
            string width = "", height = "";
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"BackBufferWidth\s*\|\s*(\d+)")) width = m.Groups[1].Value;
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"BackBufferHeight\s*\|\s*(\d+)")) height = m.Groups[1].Value;
            MessageBox.Show(this, (compiled ? "The Skibidi shader compiled." : "Shader compilation failed. Check ReShade.log.") +
                "\nLast frame size: " + (width.Length == 0 ? "not found" : width + "x" + height) +
                "\nThe log updates when the game starts.", Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
    }

    static int Number(RegistryKey key, string name, int fallback, int max)
    {
        try { return Math.Max(0, Math.Min(max, Convert.ToInt32(key == null ? fallback : key.GetValue(name, fallback)))); }
        catch { return fallback; }
    }

    void LoadSettings()
    {
        SetDefaults();
        try
        {
            using (var d = Registry.CurrentUser.OpenSubKey(Profile + @"\Display"))
            using (var o = Registry.CurrentUser.OpenSubKey(Profile + @"\Options"))
            {
                if (d != null)
                {
                    string res = Convert.ToString(d.GetValue("Resolution", "800x600"));
                    if (System.Text.RegularExpressions.Regex.IsMatch(res, @"^\d{3,5}x\d{3,5}$"))
                    {
                        if (resolution.Items.Contains(res)) resolution.SelectedItem = res;
                        else
                        {
                            string[] parts = res.Split('x');
                            int w, h;
                            if (Int32.TryParse(parts[0], out w) && Int32.TryParse(parts[1], out h))
                            {
                                var desktop = Screen.PrimaryScreen.Bounds.Size;
                                string native = DisplayModes.Name(desktop);
                                bool scaledDesktop = h > 0 && Math.Abs((double)w/h - (double)desktop.Width/desktop.Height) < 0.02 &&
                                    w < desktop.Width && resolution.Items.Contains(native);
                                resolution.SelectedItem = scaledDesktop ? native : ClosestMode(new Size(w, h));
                                resolutionNotice.Text = "Mode " + res + " is unavailable. Selected " + resolution.SelectedItem + ".";
                            }
                        }
                    }
                }
                shadows.Checked = Number(d, "DetailedShadows", 1, 1) != 0;
                fsaa.Checked = Number(d, "FSAA", 0, 1) != 0;
                clipping.Checked = Number(d, "DistanceClipping", 0, 1) != 0;
                distance.Value = Number(d, "Distance", 100, 100);
                mouse.Checked = Number(d, "MouseLook", 1, 1) != 0;
                invert.Checked = Number(d, "InvMouse", 0, 1) != 0;
                sensitivity.Value = Number(d, "Sensitivity", 50, 100);
                music.Value = Number(o, "Music", 75, 100);
                effects.Value = Number(o, "Effect", 75, 100);
                rumble.Checked = Number(o, "RumbleOff", 0, 1) == 0;
            }
        }
        catch { }
        try
        {
            using (var render = Registry.CurrentUser.OpenSubKey(RenderProfile))
            {
                if (Number(render, "ResolutionVersion", 0, 1) == 0)
                {
                    var screen = Screen.PrimaryScreen.Bounds;
                    if (screen.Width >= 1280)
                    {
                        resolution.SelectedItem = ClosestMode(screen.Size);
                    }
                }
            }
        }
        catch { }
        RefreshValues();
        LoadBindings();
    }

    void RefreshValues()
    {
        sensitivityValue.Text = sensitivity.Value.ToString();
        distanceValue.Text = distance.Value.ToString();
        musicValue.Text = music.Value.ToString();
        effectsValue.Text = effects.Value.ToString();
    }

    static void Dword(RegistryKey key, string name, int value)
    {
        key.SetValue(name, value, RegistryValueKind.DWord);
    }

    bool SaveSettings()
    {
        try
        {
            GameLanguage.Save(SelectedLanguage);
            using (var d = Registry.CurrentUser.CreateSubKey(Profile + @"\Display"))
            using (var o = Registry.CurrentUser.CreateSubKey(Profile + @"\Options"))
            {
                d.SetValue("Resolution", Convert.ToString(resolution.SelectedItem), RegistryValueKind.String);
                Dword(d, "DetailedShadows", shadows.Checked ? 1 : 0);
                Dword(d, "FSAA", fsaa.Checked ? 1 : 0);
                Dword(d, "DistanceClipping", clipping.Checked ? 1 : 0);
                Dword(d, "Distance", distance.Value);
                Dword(d, "MouseLook", mouse.Checked ? 1 : 0);
                Dword(d, "InvMouse", invert.Checked ? 1 : 0);
                Dword(d, "Sensitivity", sensitivity.Value);
                Dword(o, "Music", music.Value);
                Dword(o, "Effect", effects.Value);
                Dword(o, "RumbleOff", rumble.Checked ? 0 : 1);
            }
            SaveBindings();
            SaveShaders();
            SaveRender();
            SaveColor();
            SaveDetail();
            SaveFilters();
            SaveFun();
            return true;
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Save error"); return false; }
    }

    bool IsThisGameRunning()
    {
        foreach (var process in Process.GetProcessesByName("GAME"))
            using (process)
                try { if (GameLanguage.IsExecutable(process.MainModule.FileName)) return true; }
                catch { }
        return false;
    }

    async Task StartPlay()
    {
        if (IsThisGameRunning()) { MessageBox.Show(this, "The game is already running. Close it before launching again.", Text); return; }
        if (!GameLanguage.Installed(SelectedLanguage)) { UpdateLanguageStatus(); SelectPage(pages.FindIndex(p => p.Text == "Language")); MessageBox.Show(this, languageStatus.Text, Text); return; }
        if (!SaveSettings()) return;
        MarkSaved();
        try
        {
            launchInProgress = true;
            UseWaitCursor = true;
            playButton.Enabled = saveButton.Enabled = resetButton.Enabled = false;
            navigation.Enabled = pagesHost.Enabled = false;
            bool enableTextures = hdTextures.Checked;
            if (enableTextures != TexturePack.IsActive)
            {
                statusLabel.Text = "Preparing textures…";
                await Task.Run(() => TexturePack.Apply(enableTextures));
            }
            LaunchGame();
            launchInProgress = false;
            Close();
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Launch error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally
        {
            launchInProgress = false;
            if (!IsDisposed)
            {
                UseWaitCursor = false;
                playButton.Enabled = saveButton.Enabled = resetButton.Enabled = true;
                navigation.Enabled = pagesHost.Enabled = true;
                MarkSaved();
            }
        }
    }

    void LaunchGame()
    {
        string root = AppDomain.CurrentDomain.BaseDirectory;
        string game = Path.Combine(SelectedGameDirectory, "GAME.exe");
        string overlay = Path.Combine(root, "SkibidiOverlay.exe");
        if (!File.Exists(game) || !File.Exists(overlay)) throw new FileNotFoundException("Game or mod files were not found.");
        if (IsThisGameRunning()) throw new InvalidOperationException("The game is already running. Close it before launching again.");
        foreach (string name in new string[] { "SkibidiOverlay" })
            foreach (var process in Process.GetProcessesByName(name))
            {
                try
                {
                    if (String.Equals(process.MainModule.FileName, Path.Combine(root, name + ".exe"), StringComparison.OrdinalIgnoreCase))
                        process.Kill();
                }
                catch { }
                finally { process.Dispose(); }
            }
        string mapper = Path.Combine(root, "SkibidiGamepad.exe");
        if (padEnabled.Checked && !File.Exists(mapper)) throw new FileNotFoundException("Controller module was not found.");
        var mod = Process.Start(new ProcessStartInfo { FileName = overlay, WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true });
        try
        {
            using (var gameProcess = Process.Start(new ProcessStartInfo { FileName = game, WorkingDirectory = SelectedGameDirectory, UseShellExecute = false, CreateNoWindow = true }))
            {
                if (padEnabled.Checked && gameProcess != null)
                {
                    try
                    {
                        using (Process.Start(new ProcessStartInfo { FileName = mapper, Arguments = gameProcess.Id.ToString(), WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true })) { }
                    }
                    catch (Exception ex) { MessageBox.Show(this, "The game started, but the controller module could not start. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
            }
        }
        catch { if (mod != null && !mod.HasExited) mod.Kill(); throw; }
    }

    [STAThread] static void Main()
    {
        DisplayModes.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MadagascarLauncher());
    }
}
