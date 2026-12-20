using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

internal static class TexturePack
{
    sealed class Paths
    {
        internal readonly string GameImages, Backup, Pack, Active, Version;
        internal Paths(int language)
        {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            string suffix = language == GameLanguage.English ? "-EN" : "";
            GameImages = Path.Combine(GameLanguage.DirectoryFor(language), "Images");
            Backup = Path.Combine(root, "TextureBackup" + suffix, "Images");
            Pack = Path.Combine(root, "HDTextures" + suffix, "Images");
            Active = Path.Combine(root, "TextureBackup" + suffix, "hd-active");
            Version = Path.Combine(root, "HDTextures" + suffix, "quality-v2.txt");
        }
    }

    static void Sharpen(Bitmap image)
    {
        var bounds = new Rectangle(0, 0, image.Width, image.Height);
        var data = image.LockBits(bounds, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            if (stride <= 0) return;
            byte[] original = new byte[stride * image.Height];
            Marshal.Copy(data.Scan0, original, 0, original.Length);
            byte[] result = (byte[])original.Clone();
            for (int y = 1; y < image.Height - 1; y++)
                for (int x = 1; x < image.Width - 1; x++)
                {
                    int p = y * stride + x * 4;
                    if (original[p+3] < 250 || original[p-1] < 250 || original[p+7] < 250 ||
                        original[p-stride+3] < 250 || original[p+stride+3] < 250) continue;
                    for (int channel = 0; channel < 3; channel++)
                    {
                        int k = p + channel;
                        double average = (original[k-4] + original[k+4] + original[k-stride] + original[k+stride]) * 0.25;
                        double difference = original[k] - average;
                        if (Math.Abs(difference) < 2) continue;
                        int delta = (int)Math.Max(-10, Math.Min(10, difference * 0.45));
                        result[k] = (byte)Math.Max(0, Math.Min(255, original[k] + delta));
                    }
                }
            Marshal.Copy(result, 0, data.Scan0, result.Length);
        }
        finally { image.UnlockBits(data); }
    }

    static void CopyImage(string source, string destination)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.Copy(source, destination, true);
    }

    internal static void Build() { Build(new Paths(GameLanguage.Read())); }
    static void Build(Paths paths)
    {
        Directory.CreateDirectory(paths.Pack);
        foreach (string file in Directory.GetFiles(paths.GameImages, "*.png", SearchOption.AllDirectories))
        {
            string relative = file.Substring(paths.GameImages.Length + 1);
            string original = Path.Combine(paths.Backup, relative);
            if (!File.Exists(original)) original = file;
            string output = Path.Combine(paths.Pack, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            using (var src = Image.FromFile(original))
            using (var dst = new Bitmap(src.Width * 2, src.Height * 2, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(dst))
                using (var attr = new ImageAttributes())
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    attr.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(src, new Rectangle(0, 0, dst.Width, dst.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, attr);
                }
                Sharpen(dst);
                dst.Save(output, ImageFormat.Png);
            }
        }
        File.WriteAllText(paths.Version, "Bicubic 2x with limited sharpening");
    }

    internal static void Apply(bool enabled) { Apply(enabled, new Paths(GameLanguage.Read())); }
    static void Apply(bool enabled, Paths paths)
    {
        if (enabled)
        {
            bool active = File.Exists(paths.Active);
            if (active && File.Exists(paths.Version)) return;
            if (!File.Exists(paths.Version)) Build(paths);
            foreach (string file in Directory.GetFiles(paths.Pack, "*.png", SearchOption.AllDirectories))
            {
                string relative = file.Substring(paths.Pack.Length + 1);
                string target = Path.Combine(paths.GameImages, relative);
                string backup = Path.Combine(paths.Backup, relative);
                if (!File.Exists(target)) continue;
                if (!File.Exists(backup)) CopyImage(target, backup);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(paths.Active));
            File.WriteAllText(paths.Active, "HD 2x");
            try
            {
                foreach (string file in Directory.GetFiles(paths.Pack, "*.png", SearchOption.AllDirectories))
                {
                    string target = Path.Combine(paths.GameImages, file.Substring(paths.Pack.Length + 1));
                    if (File.Exists(target)) CopyImage(file, target);
                }
            }
            catch { Apply(false, paths); throw; }
        }
        else if (File.Exists(paths.Active) && Directory.Exists(paths.Backup))
        {
            foreach (string file in Directory.GetFiles(paths.Backup, "*.png", SearchOption.AllDirectories))
                CopyImage(file, Path.Combine(paths.GameImages, file.Substring(paths.Backup.Length + 1)));
            File.Delete(paths.Active);
        }
    }

    internal static bool IsActive { get { return File.Exists(new Paths(GameLanguage.Read()).Active); } }

#if TEXTURE_TOOL
    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--apply") Apply(true);
        else if (args.Length == 1 && args[0] == "--restore") Apply(false);
        else Build();
    }
#endif
}
