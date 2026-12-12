using System.IO;
using System.Text.Json;
using VeLoPlayer.Models;

namespace VeLoPlayer.Services;

public sealed class SettingsService
{
    private readonly string _folder = global::System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VeLo Player");
    private string FilePath => global::System.IO.Path.Combine(_folder, "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (!global::System.IO.File.Exists(FilePath)) return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(global::System.IO.File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch { return new AppSettings(); }
    }

    public void Save(AppSettings settings)
    {
        global::System.IO.Directory.CreateDirectory(_folder);
        var temp = FilePath + ".tmp";
        global::System.IO.File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        global::System.IO.File.Move(temp, FilePath, overwrite: true);
    }

    public string LogPath => global::System.IO.Path.Combine(_folder, "logs", "veloplayer.log");
}
