using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

internal sealed partial class MadagascarLauncher
{
    static readonly Color ShellBackground = Color.FromArgb(25, 32, 45);
    static readonly Color Accent = Color.FromArgb(48, 101, 153);
    static readonly Color TextDark = Color.FromArgb(34, 46, 63);
    static readonly Color Muted = Color.FromArgb(83, 100, 120);
    readonly List<Panel> pageFrames = new List<Panel>();
    readonly Button resetButton = new Button(), saveButton = new Button(), playButton = new Button();
    readonly Label statusLabel = new Label();
    readonly TextBox sectionSearch = new TextBox();
    readonly Label noResults = new Label();
    readonly ToolTip tips = new ToolTip();
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")]
    static extern IntPtr SetSearchCue(IntPtr window, int message, IntPtr showOnFocus, string text);
    bool trackingChanges, dirty, launchInProgress;
    string savedState;
    int currentPage;

    void BuildShell()
    {
        ForeColor = TextDark;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Margin = Padding.Empty, Padding = Padding.Empty, BackColor = ShellBackground };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 91));
        Controls.Add(root);

        var banner = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        banner.Paint += (s,e) => {
            if (banner.ClientSize.Width < 1 || banner.ClientSize.Height < 1) return;
            using (var brush = new LinearGradientBrush(banner.ClientRectangle,
                Color.FromArgb(34, 49, 69), Color.FromArgb(49, 76, 96), 12f))
                e.Graphics.FillRectangle(brush, banner.ClientRectangle);
        };
        banner.Controls.Add(new Label { Text = "Skibidi Madagascar", AutoSize = true,
            Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.White,
            BackColor = Color.Transparent, Location = new Point(20, 6) });
        banner.Controls.Add(new Label { Text = "2005  /  Control Center", AutoSize = true,
            ForeColor = Color.FromArgb(211, 223, 236), BackColor = Color.Transparent, Location = new Point(22, 46) });
        banner.Controls.Add(new Label { Text = "Ctrl+F  Find  •  Ctrl+S  Save", Dock = DockStyle.Right, Width = 300,
            TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 20, 0),
            AutoEllipsis = true, UseMnemonic = false,
            Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(211, 223, 236),
            BackColor = Color.Transparent });
        root.Controls.Add(banner, 0, 0);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            Margin = Padding.Empty, Padding = new Padding(16, 12, 16, 8), BackColor = ShellBackground };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 202));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(body, 0, 1);
        var sidebar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Margin = new Padding(0, 0, 12, 0), BackColor = ShellBackground };
        sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(sidebar, 0, 0);
        sidebar.Controls.Add(new Label { Text = "SECTIONS", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(175, 191, 209), Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, 0);
        sectionSearch.Dock = DockStyle.Fill;
        sectionSearch.Margin = new Padding(0, 0, 0, 6);
        sectionSearch.AccessibleName = "Search sections";
        sectionSearch.HandleCreated += (s,e) => SetSearchCue(sectionSearch.Handle, 0x1501, new IntPtr(1), "Search settings…");
        tips.SetToolTip(sectionSearch, "Search settings and sections (Ctrl+F)");
        sectionSearch.TextChanged += (s,e) => FilterSections();
        sidebar.Controls.Add(sectionSearch, 0, 1);
        navigation.Dock = DockStyle.Fill;
        navigation.Margin = Padding.Empty;
        navigation.FlowDirection = FlowDirection.TopDown;
        navigation.WrapContents = false;
        navigation.AutoScroll = true;
        navigation.BackColor = ShellBackground;
        sidebar.Controls.Add(navigation, 0, 2);
        noResults.Text = "No matching sections";
        noResults.ForeColor = Color.FromArgb(192, 207, 222);
        noResults.AutoSize = true;
        noResults.Visible = false;
        navigation.Controls.Add(noResults);
        pagesHost.Dock = DockStyle.Fill;
        pagesHost.Margin = Padding.Empty;
        pagesHost.BackColor = Color.White;
        body.Controls.Add(pagesHost, 1, 0);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2,
            Margin = Padding.Empty, Padding = new Padding(16, 6, 16, 3), BackColor = ShellBackground };
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138));
        root.Controls.Add(footer, 0, 2);
        StyleAction(resetButton, "Reset all", false);
        StyleAction(saveButton, "Save", false);
        StyleAction(playButton, "▶  Play", true);
        footer.Controls.Add(resetButton, 0, 0);
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.Margin = new Padding(12, 0, 8, 0);
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusLabel.AutoEllipsis = true;
        statusLabel.ForeColor = Color.FromArgb(192, 207, 222);
        footer.Controls.Add(statusLabel, 1, 0);
        footer.Controls.Add(saveButton, 2, 0);
        footer.Controls.Add(playButton, 3, 0);
        var credit = new Label { Text = "made by skebedceo tt: @wizordevvreal", Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(175, 191, 209),
            Font = new Font("Segoe UI", 9) };
        footer.Controls.Add(credit, 0, 1);
        footer.SetColumnSpan(credit, 4);
        tips.SetToolTip(resetButton, "Restore all settings to defaults");
        tips.SetToolTip(saveButton, "Save settings (Ctrl+S)");
        tips.SetToolTip(playButton, "Save settings and launch the selected game version");
    }

    static string SearchContent(Control control)
    {
        string text = control.Text ?? "";
        var combo = control as ComboBox;
        if (combo != null) foreach (object item in combo.Items) text += " " + item;
        if (control is DataGridView) return text;
        foreach (Control child in control.Controls) text += " " + SearchContent(child);
        return text;
    }

    void FilterSections()
    {
        string query = sectionSearch.Text.Trim();
        int first = -1;
        for (int i = 0; i < pages.Count; i++)
        {
            bool match = query.Length == 0 || (PageDescription(pages[i].Text) + " " + SearchContent(pages[i]))
                .IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            navigationButtons[i].Visible = match;
            if (match && first < 0) first = i;
        }
        noResults.Visible = first < 0;
        if (first >= 0 && !navigationButtons[currentPage].Visible) SelectPage(first);
    }

    static void StyleAction(Button button, string text, bool primary)
    {
        button.Text = text;
        button.Dock = DockStyle.Fill;
        button.Margin = new Padding(3, 0, 3, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = primary ? Color.FromArgb(100, 153, 200) : Color.FromArgb(76, 92, 113);
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(61, 119, 175) : Color.FromArgb(49, 62, 80);
        button.BackColor = primary ? Accent : Color.FromArgb(35, 44, 59);
        button.ForeColor = Color.White;
        button.UseVisualStyleBackColor = false;
    }

    static string PageDescription(string title)
    {
        switch (title)
        {
            case "Graphics": return "Display resolution and native rendering options";
            case "Camera": return "Mouse camera controls";
            case "Audio": return "Volume and vibration";
            case "Keyboard": return "Keyboard action bindings";
            case "Controller": return "Controller buttons and stick dead zones";
            case "Effects": return "Main ReShade shader settings";
            case "Enhancements": return "Tone mapping and texture pack";
            case "Color & Light": return "Brightness, gamma and color temperature";
            case "Details": return "Clarity, highlights and grain";
            case "Filters": return "Anti-aliasing and image tuning";
            case "Profiles": return "Ready-to-use graphics presets";
            case "Fun Effects": return "Effects displayed over the game window";
            case "Language": return "Choose the game version to launch";
            default: return "";
        }
    }

    Panel Page(string title)
    {
        var frame = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty };
        var page = new Panel { Text = title, Dock = DockStyle.Fill, BackColor = Color.White, AutoScroll = true };
        var heading = new Panel { Dock = DockStyle.Top, Height = 69, BackColor = Color.FromArgb(242, 246, 250) };
        heading.Controls.Add(new Label { Text = title, AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = TextDark, Location = new Point(18, 5) });
        heading.Controls.Add(new Label { Text = PageDescription(title), AutoSize = true, ForeColor = Muted,
            Font = new Font("Segoe UI", 9), Location = new Point(20, 37) });
        frame.Controls.Add(page);
        frame.Controls.Add(heading);
        pages.Add(page);
        pageFrames.Add(frame);
        pagesHost.Controls.Add(frame);
        int index = pages.Count - 1;
        var button = new Button { Text = title, UseMnemonic = false, Width = 176, Height = 34, FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0),
            ForeColor = Color.FromArgb(215, 225, 237), BackColor = ShellBackground,
            Margin = new Padding(0, 0, 0, 3), UseVisualStyleBackColor = false };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(46, 61, 79);
        button.Click += (s,e) => SelectPage(index);
        navigationButtons.Add(button);
        navigation.Controls.Add(button);
        SelectPage(0);
        return page;
    }

    void SelectPage(int index)
    {
        if (index < 0 || index >= pageFrames.Count) return;
        currentPage = index;
        for (int i = 0; i < pageFrames.Count; i++)
        {
            pageFrames[i].Visible = i == index;
            navigationButtons[i].BackColor = i == index ? Accent : ShellBackground;
            navigationButtons[i].ForeColor = Color.White;
        }
        pageFrames[index].BringToFront();
    }

    void FinishShell()
    {
        foreach (Panel page in pages)
        {
            StylePageControls(page);
            FitSliders(page);
        }
        trackingChanges = true;
        foreach (Panel page in pages) TrackPageChanges(page);
        SelectPage(0);
        MarkSaved();
        statusLabel.Text = "Settings loaded";
    }

    static void FitSliders(Panel page)
    {
        var pairs = new List<KeyValuePair<TrackBar, Label>>();
        var titles = new Dictionary<TrackBar, Label>();
        bool onlySliders = true;
        foreach (Control control in page.Controls)
        {
            var bar = control as TrackBar;
            if (bar == null)
            {
                if (!(control is Label)) onlySliders = false;
                continue;
            }
            Label title = null;
            foreach (Control other in page.Controls)
            {
                var label = other as Label;
                if (label != null && label.Left < 100 && label.Top <= bar.Top &&
                    (title == null || label.Top > title.Top)) title = label;
                if (label != null && label.Left >= 345 && Math.Abs(label.Top - bar.Top) <= 8)
                    pairs.Add(new KeyValuePair<TrackBar, Label>(bar, label));
            }
            if (title != null) titles[bar] = title;
        }
        pairs.Sort((a,b) => a.Key.Top.CompareTo(b.Key.Top));
        for (int i = 0; i < pairs.Count; i++)
        {
            var pair = pairs[i];
            pair.Key.AutoSize = false;
            pair.Key.TickStyle = TickStyle.None;
            pair.Key.Height = 25;
            Label title;
            if (titles.TryGetValue(pair.Key, out title))
            {
                if (onlySliders) title.Top = 12 + i * 58;
                pair.Key.Top = Math.Max(pair.Key.Top, title.Bottom + 3);
                if (onlySliders) pair.Key.Top = title.Bottom + 3;
                pair.Value.Top = pair.Key.Top + 1;
            }
        }
        Action resize = () => {
            foreach (var pair in pairs)
            {
                pair.Key.Width = Math.Max(200, Math.Min(620, page.ClientSize.Width - 95));
                pair.Value.Left = pair.Key.Right + 8;
            }
        };
        page.SizeChanged += (s,e) => resize();
        resize();
    }

    static void FitGrid(Panel page, DataGridView grid, int minimumHeight, int bottomSpace)
    {
        var below = new List<KeyValuePair<Control, int>>();
        int originalBottom = grid.Bottom;
        foreach (Control control in page.Controls)
            if (control != grid && control.Top >= originalBottom)
                below.Add(new KeyValuePair<Control, int>(control, control.Top - originalBottom));
        bool resizing = false;
        Action resize = () => {
            if (resizing || page.ClientSize.Width < 100) return;
            resizing = true;
            try
            {
                grid.Width = Math.Max(200, page.ClientSize.Width - grid.Left - 16);
                grid.Height = Math.Max(minimumHeight, page.ClientSize.Height - grid.Top - bottomSpace);
                foreach (var item in below) item.Key.Top = grid.Bottom + item.Value;
            }
            finally { resizing = false; }
        };
        page.SizeChanged += (s,e) => resize();
        resize();
    }

    void StylePageControls(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            var grid = control as DataGridView;
            if (grid != null)
            {
                grid.BackgroundColor = Color.White;
                grid.BorderStyle = BorderStyle.FixedSingle;
                grid.EnableHeadersVisualStyles = false;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(225, 234, 243);
                grid.ColumnHeadersDefaultCellStyle.ForeColor = TextDark;
                grid.DefaultCellStyle.BackColor = Color.White;
                grid.DefaultCellStyle.ForeColor = TextDark;
                grid.DefaultCellStyle.SelectionBackColor = Accent;
                grid.DefaultCellStyle.SelectionForeColor = Color.White;
                grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 249, 252);
                grid.GridColor = Color.FromArgb(217, 226, 235);
                grid.RowTemplate.Height = 28;
                continue;
            }
            var button = control as Button;
            if (button != null)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = Color.FromArgb(182, 198, 213);
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(226, 237, 247);
                button.BackColor = Color.FromArgb(245, 248, 251);
                button.ForeColor = TextDark;
                button.UseVisualStyleBackColor = false;
            }
            var combo = control as ComboBox;
            if (combo != null) combo.FlatStyle = FlatStyle.Flat;
            StylePageControls(control);
        }
    }

    void TrackPageChanges(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            var check = control as CheckBox;
            if (check != null) check.CheckedChanged += (s,e) => MarkDirty();
            var bar = control as TrackBar;
            if (bar != null) bar.ValueChanged += (s,e) => MarkDirty();
            var combo = control as ComboBox;
            if (combo != null) combo.SelectedIndexChanged += (s,e) => MarkDirty();
            var number = control as NumericUpDown;
            if (number != null) number.ValueChanged += (s,e) => MarkDirty();
            var checkedList = control as CheckedListBox;
            if (checkedList != null) checkedList.ItemCheck += (s,e) => {
                if (IsHandleCreated) BeginInvoke((Action)(() => MarkDirty()));
                else MarkDirty();
            };
            var grid = control as DataGridView;
            if (grid != null)
            {
                grid.CurrentCellDirtyStateChanged += (s,e) => {
                    if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                };
                grid.CellValueChanged += (s,e) => MarkDirty();
                continue;
            }
            TrackPageChanges(control);
        }
    }

    void MarkDirty(string message = "Unsaved changes")
    {
        if (!trackingChanges) return;
        dirty = savedState != null && CaptureState() != savedState;
        statusLabel.Text = dirty ? message : "No unsaved changes";
        statusLabel.ForeColor = dirty ? Color.FromArgb(255, 210, 135) : Color.FromArgb(192, 207, 222);
    }

    void MarkSaved()
    {
        savedState = CaptureState();
        dirty = false;
        statusLabel.Text = "Settings saved";
        statusLabel.ForeColor = Color.FromArgb(192, 207, 222);
    }

    string CaptureState()
    {
        var state = new StringBuilder();
        foreach (Panel page in pages) AppendState(page, state);
        return state.ToString();
    }

    static void AppendState(Control parent, StringBuilder state)
    {
        foreach (Control control in parent.Controls)
        {
            var check = control as CheckBox;
            var bar = control as TrackBar;
            var combo = control as ComboBox;
            var number = control as NumericUpDown;
            var list = control as CheckedListBox;
            var grid = control as DataGridView;
            if (check != null) state.Append("C").Append(check.Checked);
            else if (bar != null) state.Append("T").Append(bar.Value).Append(';');
            else if (combo != null) state.Append("S").Append(combo.SelectedIndex).Append(';');
            else if (number != null) state.Append("N").Append(number.Value).Append(';');
            else if (list != null) foreach (int i in list.CheckedIndices) state.Append("L").Append(i).Append(';');
            else if (grid != null)
            {
                foreach (DataGridViewRow row in grid.Rows)
                    foreach (DataGridViewCell cell in row.Cells) state.Append("G").Append(cell.Value).Append(';');
            }
            else AppendState(control, state);
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F)) { sectionSearch.Focus(); sectionSearch.SelectAll(); return true; }
        if (keyData == Keys.Escape && sectionSearch.Focused) { sectionSearch.Clear(); return true; }
        if (keyData == (Keys.Control | Keys.PageDown) || keyData == (Keys.Control | Keys.PageUp))
        {
            int step = keyData == (Keys.Control | Keys.PageDown) ? 1 : -1;
            for (int n = 1; n <= pages.Count; n++)
            {
                int next = (currentPage + step * n + pages.Count * 2) % pages.Count;
                if (navigationButtons[next].Visible) { SelectPage(next); break; }
            }
            return true;
        }
        if (keyData == (Keys.Control | Keys.S))
        {
            if (!launchInProgress && SaveSettings()) MarkSaved();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Rectangle work = Screen.FromControl(this).WorkingArea;
        int maxWidth = Math.Max(320, work.Width - 16);
        int maxHeight = Math.Max(240, work.Height - 16);
        MinimumSize = new Size(Math.Min(MinimumSize.Width, maxWidth), Math.Min(MinimumSize.Height, maxHeight));
        if (Width > maxWidth || Height > maxHeight)
        {
            Size = new Size(Math.Min(Width, maxWidth), Math.Min(Height, maxHeight));
            CenterToScreen();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (launchInProgress) { e.Cancel = true; return; }
        if (dirty && e.CloseReason == CloseReason.UserClosing)
        {
            var answer = MessageBox.Show(this, "Save your changes before closing?", Text,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) e.Cancel = true;
            else if (answer == DialogResult.Yes && !SaveSettings()) e.Cancel = true;
            else dirty = false;
        }
        base.OnFormClosing(e);
    }
}
