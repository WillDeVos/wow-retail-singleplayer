using System.Text.Json;
using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

public static class LocalSettings
{
    public static string Home => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        LauncherRuntimeChannel.DataDirectoryName);
    public static string FilePath => Path.Combine(Home, "native-launcher-settings.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static LauncherSettings Load()
    {
        try
        {
            var file = new FileInfo(FilePath);
            if (!file.Exists || file.Length > 16384) return new();
            var value = JsonSerializer.Deserialize<LauncherSettings>(
                System.IO.File.ReadAllText(file.FullName));
            return value?.Schema == 1 ? value : new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public static void Save(LauncherSettings settings)
    {
        Directory.CreateDirectory(Home);
        var tmp = FilePath + ".tmp";
        System.IO.File.WriteAllText(tmp, JsonSerializer.Serialize(settings, Json));
        System.IO.File.Move(tmp, FilePath, overwrite: true);
    }
}
