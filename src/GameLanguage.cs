using System;
using System.IO;
using Microsoft.Win32;

internal static class GameLanguage
{
    const string Profile = @"Software\SkibidiMod\Language";
    internal const int English = 0, Russian = 1;
    internal static string DirectoryFor(int language)
    {
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, language == Russian ? "Game" : "GameEnglish");
    }
    internal static bool Installed(int language)
    {
        return File.Exists(Path.Combine(DirectoryFor(language), "GAME.exe"));
    }
    internal static int Read()
    {
        int fallback = Installed(English) ? English : Russian;
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(Profile))
            {
                if (key == null) return fallback;
                int value = Convert.ToInt32(key.GetValue("Game", fallback));
                return value == English || value == Russian ? value : fallback;
            }
        }
        catch { return fallback; }
    }
    internal static void Save(int language)
    {
        if (language != English && language != Russian) throw new ArgumentOutOfRangeException("language");
        using (var key = Registry.CurrentUser.CreateSubKey(Profile))
            key.SetValue("Game", language, RegistryValueKind.DWord);
    }
    internal static bool IsExecutable(string path)
    {
        return String.Equals(path, Path.Combine(DirectoryFor(English), "GAME.exe"), StringComparison.OrdinalIgnoreCase) ||
            String.Equals(path, Path.Combine(DirectoryFor(Russian), "GAME.exe"), StringComparison.OrdinalIgnoreCase);
    }
}
