using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class KeyCaptureDialog : Form
{
    public Keys CapturedKey { get; private set; }

    public KeyCaptureDialog(string action)
    {
        Text = "Assign key";
        ClientSize = new Size(385, 100);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        Controls.Add(new Label {
            Text = "Press a key for “" + action + "”.\nEsc cancels. F7 and F10 are reserved.",
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter
        });
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        if (key == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }
        if (key == Keys.F4 && (keyData & Keys.Alt) != 0) return base.ProcessCmdKey(ref msg, keyData);
        if (key == Keys.F7 || key == Keys.F10) return true;
        if ((keyData & Keys.Modifiers) != Keys.None &&
            key != Keys.ShiftKey && key != Keys.ControlKey && key != Keys.Menu &&
            key != Keys.LShiftKey && key != Keys.RShiftKey && key != Keys.LControlKey && key != Keys.RControlKey)
            return true;
        CapturedKey = key;
        DialogResult = DialogResult.OK;
        return true;
    }
}

internal sealed partial class MadagascarLauncher
{
    const string ControlProfile = @"Software\Activision\Madagascar\Settings\Controls\Player1";
    const string PadProfile = @"Software\SkibidiMod\Gamepad";
    static readonly string[] actionNames = { "Forward", "Backward", "TurnLeft", "TurnRight", "Jump", "Action", "Fire", "Alternate Attack", "Show UI", "CameraUp", "CameraDown", "CameraLeft", "CameraRight", "Pause", "ResetCamera", "TakeScreenshot" };
    static readonly string[] actionLabels = { "Forward", "Backward", "Turn left", "Turn right", "Jump", "Action", "Attack", "Alternate attack", "Show interface", "Camera up", "Camera down", "Camera left", "Camera right", "Pause", "Reset camera", "Screenshot" };
    static readonly int[,] defaults = {
        {0x10011,0,0x100c8},{0x1001f,0,0x100d0},{0x1001e,0,0x100cb},{0x10020,0,0x100cd},
        {0x10039,0,0xffff},{0x2000a,0,0x10014},{0x20009,0,0x10021},{0x2002e,0,0x10022},
        {0x1002a,0,0xffff},{0x10048,0,0x100c9},{0x10050,0,0x100d1},{0x1004b,0,0xffff},
        {0x1004d,0,0xffff},{0x10001,1,0xffff},{0x1002d,0,0xffff},{0x10057,1,0xffff}
    };
    readonly int[,] bindings = new int[16,3];
    readonly DataGridView keysGrid = new DataGridView(), padGrid = new DataGridView();
    readonly CheckBox padEnabled = new CheckBox();
    readonly ComboBox padType = new ComboBox();
    readonly NumericUpDown triggerThreshold = new NumericUpDown(), stickDeadzone = new NumericUpDown();
    [StructLayout(LayoutKind.Sequential)] struct PadState { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index, out PadState state);
    static readonly string[] padButtons = { "A", "B", "X", "Y", "LB", "RB", "Back", "Start", "L3", "R3", "D-pad ↑", "D-pad ↓", "D-pad ←", "D-pad →", "LT", "RT", "Left stick ↑", "Left stick ↓", "Left stick ←", "Left stick →", "Right stick ↑", "Right stick ↓", "Right stick ←", "Right stick →" };
    static readonly string[] psButtons = { "✕", "○", "□", "△", "L1", "R1", "Share", "Options", "L3", "R3", "D-pad ↑", "D-pad ↓", "D-pad ←", "D-pad →", "L2", "R2", "Left stick ↑", "Left stick ↓", "Left stick ←", "Left stick →", "Right stick ↑", "Right stick ↓", "Right stick ←", "Right stick →" };
    // Values are one-based indices into actionLabels. Zero means unassigned.
    static readonly int[] psDefaults = { 5,6,7,8,15,7,9,14,15,15,10,11,12,13,8,7,1,2,3,4,10,11,12,13 };
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint mapType);

    static void PrepareGrid(DataGridView grid)
    {
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.RowTemplate.Height = 25;
    }

    void BuildControlsPage(Panel page)
    {
        page.Controls.Add(new Label { Text = "Select an action and click Assign.", AutoSize = true, Location = new Point(12, 8) });
        PrepareGrid(keysGrid);
        keysGrid.ReadOnly = true;
        keysGrid.Location = new Point(12, 32);
        keysGrid.Size = new Size(425, 165);
        keysGrid.Columns.Add("action", "Action");
        keysGrid.Columns.Add("key", "Key");
        page.Controls.Add(keysGrid);
        var assign = new Button { Text = "Assign", Location = new Point(12, 204), Size = new Size(110, 30) };
        page.Controls.Add(assign);
        assign.Click += (s,e) => AssignKey();
        keysGrid.CellDoubleClick += (s,e) => { if (e.RowIndex >= 0) AssignKey(); };
        FitGrid(page, keysGrid, 165, 48);
    }

    void BuildGamepadPage(Panel page)
    {
        padEnabled.Text = "Remapping";
        padEnabled.AutoSize = true;
        padEnabled.Location = new Point(12, 8);
        page.Controls.Add(padEnabled);
        padType.DropDownStyle = ComboBoxStyle.DropDownList;
        padType.Items.AddRange(new object[] { "Xbox / XInput", "PS4 / Windows" });
        padType.SelectedIndex = 1;
        padType.Location = new Point(205, 5);
        padType.Size = new Size(215, 25);
        page.Controls.Add(padType);
        PrepareGrid(padGrid);
        padGrid.Location = new Point(12, 37);
        padGrid.Size = new Size(425, 140);
        padGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "button", HeaderText = "Button", ReadOnly = true });
        var actions = new DataGridViewComboBoxColumn { Name = "action", HeaderText = "Action" };
        actions.Items.Add("Unassigned");
        actions.Items.AddRange(actionLabels);
        padGrid.Columns.Add(actions);
        for (int i = 0; i < padButtons.Length; i++) padGrid.Rows.Add(padButtons[i], "Unassigned");
        padType.SelectedIndexChanged += (s,e) => RefreshPadNames();
        RefreshPadNames();
        page.Controls.Add(padGrid);
        page.Controls.Add(new Label { Text = "Triggers", AutoSize = true, Location = new Point(12, 189) });
        triggerThreshold.Minimum = 0;
        triggerThreshold.Maximum = 254;
        triggerThreshold.Value = 30;
        triggerThreshold.Location = new Point(72, 186);
        triggerThreshold.Size = new Size(65, 25);
        page.Controls.Add(triggerThreshold);
        page.Controls.Add(new Label { Text = "Dead zone %", AutoSize = true, Location = new Point(151, 189) });
        stickDeadzone.Minimum = 0;
        stickDeadzone.Maximum = 95;
        stickDeadzone.Value = 20;
        stickDeadzone.Location = new Point(237, 186);
        stickDeadzone.Size = new Size(55, 25);
        page.Controls.Add(stickDeadzone);
        var test = new Button { Text = "Test", Location = new Point(300, 183), Size = new Size(115, 30) };
        page.Controls.Add(test);
        test.Click += (s,e) => TestPad();
        var standard = new Button { Text = "PS4 layout", Location = new Point(12, 216), Size = new Size(145, 28) };
        page.Controls.Add(standard);
        standard.Click += (s,e) => ApplyPsDefaults();
        page.Controls.Add(new Label { Text = "L — movement, R — camera", AutoSize = true, Location = new Point(170, 221) });
        FitGrid(page, padGrid, 140, 80);
    }

    void RefreshPadNames()
    {
        string[] names = padType.SelectedIndex == 1 ? psButtons : padButtons;
        for (int i = 0; i < padGrid.Rows.Count; i++) padGrid.Rows[i].Cells[0].Value = names[i];
    }

    void ApplyPsDefaults()
    {
        padType.SelectedIndex = 1;
        padEnabled.Checked = true;
        triggerThreshold.Value = 30;
        stickDeadzone.Value = 20;
        for (int i = 0; i < psDefaults.Length; i++)
            padGrid.Rows[i].Cells[1].Value = actionLabels[psDefaults[i]-1];
        RefreshPadNames();
    }

    void TestPad()
    {
        using (var dialog = new Form { Text = "Controller test", ClientSize = new Size(350, 110), StartPosition = FormStartPosition.CenterParent })
        using (var timer = new System.Windows.Forms.Timer { Interval = 100 })
        {
            var label = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            dialog.Controls.Add(label);
            timer.Tick += (s,e) => {
                try
                {
                    if (padType.SelectedIndex == 1)
                    {
                        WindowsGamepad.Sample sample;
                        label.Text = WindowsGamepad.Read(out sample)
                            ? "Controller connected\nButtons: " + sample.Buttons.ToString("X4") + "   LT: " + sample.LT + "   RT: " + sample.RT
                            : "Controller not found";
                        return;
                    }
                    PadState state;
                    label.Text = XInputGetState(0, out state) == 0
                        ? "Controller connected\nButtons: " + state.Buttons.ToString("X4") + "   LT: " + state.LT + "   RT: " + state.RT
                        : "Controller not found";
                }
                catch { label.Text = "XInput unavailable"; }
            };
            timer.Start();
            dialog.ShowDialog(this);
        }
    }

    static string KeyName(int packed)
    {
        if ((packed >> 16) != 1) return "—";
        int scan = packed & 0xffff;
        uint vk = MapVirtualKey((uint)((scan & 0x80) != 0 ? (scan & 0x7f) | 0xe000 : scan), 3);
        return vk == 0 ? "Scan " + scan.ToString("X2") : ((Keys)vk).ToString();
    }

    int KeyboardSlot(int row)
    {
        for (int j = 0; j < 3; j++) if ((bindings[row,j] >> 16) == 1) return j;
        for (int j = 0; j < 3; j++) if (bindings[row,j] == 0 || bindings[row,j] == 0xffff) return j;
        return 2;
    }

    void RefreshKeys()
    {
        keysGrid.Rows.Clear();
        for (int i = 0; i < actionNames.Length; i++)
            keysGrid.Rows.Add(actionLabels[i], KeyName(bindings[i,KeyboardSlot(i)]));
    }

    void AssignKey()
    {
        if (keysGrid.CurrentRow == null) return;
        int row = keysGrid.CurrentRow.Index;
        while (true)
        {
            Keys key;
            using (var dialog = new KeyCaptureDialog(actionLabels[row]))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                key = dialog.CapturedKey;
            }
            uint scan = MapVirtualKey((uint)key, 4);
            if (scan == 0) continue;
            int dik = (int)(scan & 0xff);
            if ((scan & 0xff00) != 0) dik |= 0x80;
            int packed = 0x10000 | dik;
            int conflict = -1;
            for (int i = 0; i < actionLabels.Length; i++)
                if (i != row)
                    for (int j = 0; j < 3; j++) if (bindings[i,j] == packed) conflict = i;
            if (conflict >= 0 && MessageBox.Show(this,
                "This key is assigned to “" + actionLabels[conflict] + "”. Reassign it?",
                "Key conflict", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) continue;
            for (int i = 0; i < actionLabels.Length; i++)
                for (int j = 0; j < 3; j++)
                    if ((i == row && (bindings[i,j] >> 16) == 1) || (i != row && bindings[i,j] == packed))
                        bindings[i,j] = 0;
            bindings[row,KeyboardSlot(row)] = packed;
            RefreshKeys();
            keysGrid.Rows[row].Selected = true;
            MarkDirty();
            return;
        }
    }

    void ResetGameBindings()
    {
        Array.Copy(defaults, bindings, defaults.Length);
        ApplyPsDefaults();
        RefreshKeys();
    }

    void LoadBindings()
    {
        ResetGameBindings();
        using (var key = Registry.CurrentUser.OpenSubKey(ControlProfile))
            for (int i = 0; i < 16; i++)
                for (int j = 0; j < 3; j++)
                    bindings[i,j] = Number(key, actionNames[i] + (j+1), defaults[i,j], int.MaxValue);
        RefreshKeys();
        using (var key = Registry.CurrentUser.OpenSubKey(PadProfile))
        {
            bool hasAssignments = false;
            for (int i = 0; i < padButtons.Length; i++)
                if (Number(key, "Button" + i, 0, 16) != 0) hasAssignments = true;
            if (!hasAssignments && Number(key, "LayoutVersion", 0, 1) == 0) return;
            padEnabled.Checked = Number(key, "Enabled", 1, 1) != 0;
            padType.SelectedIndex = Number(key, "DeviceType", 1, 1);
            triggerThreshold.Value = Number(key, "TriggerThreshold", 30, 254);
            stickDeadzone.Value = Number(key, "StickDeadzone", 20, 95);
            for (int i = 0; i < padButtons.Length; i++)
            {
                int a = Number(key, "Button" + i, 0, 16);
                padGrid.Rows[i].Cells[1].Value = a == 0 ? "Unassigned" : actionLabels[a-1];
            }
        }
    }

    void SaveBindings()
    {
        padGrid.EndEdit();
        using (var key = Registry.CurrentUser.CreateSubKey(ControlProfile))
            for (int i = 0; i < 16; i++)
                for (int j = 0; j < 3; j++) Dword(key, actionNames[i] + (j+1), bindings[i,j]);
        using (var key = Registry.CurrentUser.CreateSubKey(PadProfile))
        {
            Dword(key, "Enabled", padEnabled.Checked ? 1 : 0);
            Dword(key, "LayoutVersion", 1);
            Dword(key, "DeviceType", padType.SelectedIndex);
            Dword(key, "TriggerThreshold", (int)triggerThreshold.Value);
            Dword(key, "StickDeadzone", (int)stickDeadzone.Value);
            for (int i = 0; i < padButtons.Length; i++)
                Dword(key, "Button" + i, Array.IndexOf(actionLabels, Convert.ToString(padGrid.Rows[i].Cells[1].Value)) + 1);
        }
    }
}
