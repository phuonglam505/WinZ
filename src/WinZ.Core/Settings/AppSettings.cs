using System.Text.Json;

namespace WinZ.Core.Settings;

public enum ContextMenuStyle
{
    Cascading = 0,
    Flat = 1
}

public enum AppThemePreference
{
    System = 0,
    Light = 1,
    Dark = 2
}

public sealed class AppSettings
{
    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinZ");
    private static readonly string SettingsFile = Path.Combine(SettingsDir, "settings.json");

    public string LanguageCode { get; set; } = "vi";
    public AppThemePreference Theme { get; set; } = AppThemePreference.System;
    public bool EnableWin10ClassicMenu { get; set; } = true;
    public ContextMenuStyle ClassicMenuStyle { get; set; } = ContextMenuStyle.Cascading;
    public bool EnableWin11DirectMenu { get; set; } = false;
    public bool ShowPreviewPane { get; set; } = true;
    public List<string> RecentArchives { get; set; } = [];

    public static AppSettings Current { get; private set; } = Load();

    public void AddRecentArchive(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        string full = Path.GetFullPath(path);
        RecentArchives.RemoveAll(r => r.Equals(full, StringComparison.OrdinalIgnoreCase));
        RecentArchives.Insert(0, full);
        if (RecentArchives.Count > 12) RecentArchives.RemoveRange(12, RecentArchives.Count - 12);
        Save();
    }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile));
                if (loaded != null) return loaded;
            }
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
