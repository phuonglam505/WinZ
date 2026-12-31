using System.Text.Json;

namespace WinZ.Core;

public enum ContextMenuStyle
{
    Cascading = 0,
    Flat = 1
}

public sealed class AppSettings
{
    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinZ");
    private static readonly string SettingsFile = Path.Combine(SettingsDir, "settings.json");

    public string LanguageCode { get; set; } = "vi";
    public bool EnableWin10ClassicMenu { get; set; } = true;
    public ContextMenuStyle ClassicMenuStyle { get; set; } = ContextMenuStyle.Cascading;
    public bool EnableWin11DirectMenu { get; set; } = false;
    public bool ShowFolderTree { get; set; } = true;

    public static AppSettings Current { get; private set; } = Load();

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                string json = File.ReadAllText(SettingsFile);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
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
            string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsFile, json);
        }
        catch { }
    }
}
