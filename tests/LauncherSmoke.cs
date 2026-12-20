using System;
using System.Collections;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

internal static class LauncherSmoke
{
    [STAThread] static int Main(string[] args)
    {
        try
        {
            if (args.Length < 1 || args.Length > 2) throw new ArgumentException("Expected launcher path and optional fix archive.");
            Type type = Assembly.LoadFrom(args[0]).GetType("MadagascarLauncher", true);
            var extractFix = type.GetMethod("ExtractWindowsFix", BindingFlags.NonPublic | BindingFlags.Static);
            bool rejected = false;
            try { extractFix.Invoke(null, new object[] { new byte[] { 1, 2, 3 } }); }
            catch (TargetInvocationException ex) { rejected = ex.InnerException is System.IO.InvalidDataException; }
            if (!rejected) throw new Exception("Untrusted fix archive was not rejected.");
            if (args.Length == 2)
            {
                byte[] exe = (byte[])extractFix.Invoke(null, new object[] { System.IO.File.ReadAllBytes(args[1]) });
                if (exe.Length < 2 || exe[0] != 'M' || exe[1] != 'Z') throw new Exception("Invalid fix executable.");
            }
            using (var form = (Form)Activator.CreateInstance(type))
            {
                var pages = (IList)type.GetField("pages", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(form);
                if (pages.Count != 13) throw new Exception("Unexpected page count.");
                var apply = type.GetMethod("ApplyQuality", BindingFlags.NonPublic | BindingFlags.Instance);
                var details = type.GetMethod("DetailShaderSettings", BindingFlags.NonPublic | BindingFlags.Instance);
                var filters = type.GetMethod("FilterShaderSettings", BindingFlags.NonPublic | BindingFlags.Instance);
                var searchPath = type.GetMethod("EnsureShaderSearchPath", BindingFlags.NonPublic | BindingFlags.Static);
                string config = "[GENERAL]\nEffectSearchPaths=.\\reshade-shaders\\Shaders\\**\n";
                string updated = (string)searchPath.Invoke(null, new object[] { config });
                if (!updated.Contains(",.\\") ||
                    updated != (string)searchPath.Invoke(null, new object[] { updated }))
                    throw new Exception("Shader search path was not updated correctly.");
                for (int i = 0; i < 4; i++)
                {
                    apply.Invoke(form, new object[] { i });
                    string detailText = (string)details.Invoke(form, null);
                    string filterText = (string)filters.Invoke(form, null);
                    if (!detailText.Contains("Clarity=") || !filterText.Contains("AAStrength=") ||
                        !detailText.Contains("\n") || !filterText.Contains("\n"))
                        throw new Exception("Shader settings were not generated correctly.");
                }
                var select = type.GetMethod("SelectPage", BindingFlags.NonPublic | BindingFlags.Instance);
                var saved = type.GetMethod("MarkSaved", BindingFlags.NonPublic | BindingFlags.Instance);
                var dirty = type.GetField("dirty", BindingFlags.NonPublic | BindingFlags.Instance);
                if (!(bool)dirty.GetValue(form)) throw new Exception("Changes were not tracked.");
                saved.Invoke(form, null);
                if ((bool)dirty.GetValue(form)) throw new Exception("Saved state was not cleared.");
                var shaderEnabled = (CheckBox)type.GetField("shaderEnabled", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(form);
                bool original = shaderEnabled.Checked;
                shaderEnabled.Checked = !original;
                if (!(bool)dirty.GetValue(form)) throw new Exception("A change was not tracked.");
                shaderEnabled.Checked = original;
                if ((bool)dirty.GetValue(form)) throw new Exception("Reverted changes still appear unsaved.");
                var language = type.Assembly.GetType("GameLanguage", true);
                var directory = language.GetMethod("DirectoryFor", BindingFlags.NonPublic | BindingFlags.Static);
                if (!((string)directory.Invoke(null, new object[] { 0 })).EndsWith("GameEnglish") ||
                    !((string)directory.Invoke(null, new object[] { 1 })).EndsWith("Game"))
                    throw new Exception("Language directories are incorrect.");
                foreach (Size size in new[] { new Size(800, 540), new Size(1040, 740) })
                {
                    form.ClientSize = size;
                    form.PerformLayout();
                    for (int i = 0; i < pages.Count; i++)
                    {
                        select.Invoke(form, new object[] { i });
                        LayoutTree(form);
                        var page = (Panel)pages[i];
                        page.AutoScrollPosition = Point.Empty;
                        CheckOverlap(page);
                    }
                }
                Console.WriteLine("OK: 13 pages, 4 graphics profiles, change tracking and layouts.");
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static void LayoutTree(Control parent)
    {
        parent.PerformLayout();
        foreach (Control child in parent.Controls) LayoutTree(child);
    }

    static void CheckOverlap(Panel page)
    {
        for (int i = 0; i < page.Controls.Count; i++)
            for (int j = i + 1; j < page.Controls.Count; j++)
            {
                Control a = page.Controls[i], b = page.Controls[j];
                Rectangle overlap = Rectangle.Intersect(a.Bounds, b.Bounds);
                if (overlap.Width > 3 && overlap.Height > 3)
                    throw new Exception("Overlapping controls on " + page.Text + ": " +
                        a.GetType().Name + " " + a.Text + " / " + b.GetType().Name + " " + b.Text);
            }
    }
}
