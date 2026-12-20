using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed partial class MadagascarLauncher
{
    const string WindowsFixUrl = "https://github.com/IvanSemenovVetarion/madagascar-2005-win11-fix/releases/download/v2.0/madagascar-fix-v2.0.zip";
    const string WindowsFixHash = "d0db92c8184c4b326439bc1977eaf80ec33e3c6959fa4ef15dfaf7fb6ea538d9";

    void BuildWindowsFixControls(Panel page)
    {
        var button = new Button { Text = "Windows 11 fix wizard", Location = new Point(20, 220), Size = new Size(205, 32) };
        page.Controls.Add(button);
        page.Controls.Add(new Label {
            Text = "Downloads a third-party fix for startup and audio. Close the game first.",
            AutoSize = true, Location = new Point(20, 263), ForeColor = Color.FromArgb(65, 80, 105)
        });
        button.Click += async (s, e) => {
            if (IsThisGameRunning()) {
                MessageBox.Show(this, "Close the game before running the fix.", Text);
                return;
            }
            if (!GameLanguage.Installed(SelectedLanguage)) {
                MessageBox.Show(this, "Install the selected game version first.", Text);
                return;
            }
            var answer = MessageBox.Show(this,
                "Download and run the third-party MadagascarFix v2.0 wizard from GitHub?\n\n" +
                "The wizard may add audio DLLs beside GAME.exe and change the display resolution. Back up your game folder first. " +
                "The download is checked against the pinned SHA-256 hash.",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;
            string game = Path.Combine(SelectedGameDirectory, "GAME.exe");
            button.Enabled = false;
            launchInProgress = true;
            playButton.Enabled = saveButton.Enabled = resetButton.Enabled = false;
            navigation.Enabled = pagesHost.Enabled = false;
            try {
                statusLabel.Text = "Downloading and verifying the fix…";
                string exe = await Task.Run(() => PrepareWindowsFix());
                if (IsThisGameRunning()) throw new InvalidOperationException("The game is already running.");
                using (var process = Process.Start(new ProcessStartInfo {
                    FileName = exe, Arguments = "--game \"" + game + "\"",
                    WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true
                })) {
                    if (process == null) throw new InvalidOperationException("The fix wizard could not be started.");
                    statusLabel.Text = "Windows 11 fix wizard running";
                    await Task.Run(() => process.WaitForExit());
                }
                statusLabel.Text = "Windows 11 fix wizard closed";
            }
            catch (Exception ex) { MessageBox.Show(this, "Could not open the fix: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally {
                launchInProgress = false;
                if (!button.IsDisposed) {
                    button.Enabled = playButton.Enabled = saveButton.Enabled = resetButton.Enabled = true;
                    navigation.Enabled = pagesHost.Enabled = true;
                }
            }
        };
    }

    internal static byte[] ExtractWindowsFix(byte[] archive)
    {
        using (var sha = SHA256.Create()) {
            string hash = BitConverter.ToString(sha.ComputeHash(archive)).Replace("-", "").ToLowerInvariant();
            if (hash != WindowsFixHash) throw new InvalidDataException("The fix archive failed SHA-256 verification.");
        }
        using (var stream = new MemoryStream(archive))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read)) {
            ZipArchiveEntry found = null;
            foreach (var entry in zip.Entries) {
                if (!String.Equals(Path.GetFileName(entry.FullName.Replace('/', '\\')), "MadagascarFix.exe", StringComparison.OrdinalIgnoreCase)) continue;
                if (found != null) throw new InvalidDataException("Duplicate fix executable in archive.");
                found = entry;
            }
            if (found == null || found.Length < 1 || found.Length > 16 * 1024 * 1024)
                throw new InvalidDataException("The fix executable was not found or has an invalid size.");
            using (var input = found.Open())
            using (var output = new MemoryStream()) {
                input.CopyTo(output);
                return output.ToArray();
            }
        }
    }

    static string PrepareWindowsFix()
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
        byte[] archive;
        using (var client = new WebClient()) {
            client.Headers[HttpRequestHeader.UserAgent] = "Skibidi-Madagascar";
            archive = client.DownloadData(WindowsFixUrl);
        }
        byte[] executable = ExtractWindowsFix(archive);
        string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Tools", "Windows11Fix");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "MadagascarFix.exe");
        File.WriteAllBytes(path, executable);
        return path;
    }
}
