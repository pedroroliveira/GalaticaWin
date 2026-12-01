using System.Text.Json;
using System.Text.Json.Serialization;

namespace Galatica.Core.Persistence;

/// <summary>Preferências persistidas entre execuções (equivalente Windows a "UserDefaults").</summary>
public sealed class GameSettings
{
    public int Version { get; set; } = 1;
    public int HighScore { get; set; }
    public bool Muted { get; set; }
    public float Volume { get; set; } = 0.8f;
    public bool Fullscreen { get; set; }

    public GameSettings Sanitized()
    {
        HighScore = Math.Max(0, HighScore);
        Volume = float.IsFinite(Volume) ? Math.Clamp(Volume, 0f, 1f) : 0.8f;
        return this;
    }
}

[JsonSerializable(typeof(GameSettings))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;

/// <summary>
/// Lê e grava as preferências em JSON em %APPDATA%\Galatica\settings.json.
/// Falhas de leitura/escrita nunca interrompem o jogo: usa valores padrão.
/// </summary>
public sealed class SettingsStore
{
    public SettingsStore(string? filePath = null)
    {
        FilePath = filePath ?? DefaultPath();
    }

    public string FilePath { get; }

    public static string DefaultPath()
    {
        string root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(root)) root = AppContext.BaseDirectory;
        return Path.Combine(root, "Galatica", "settings.json");
    }

    public GameSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new GameSettings();
            string json = File.ReadAllText(FilePath);
            var settings = JsonSerializer.Deserialize(json, SettingsJsonContext.Default.GameSettings);
            return (settings ?? new GameSettings()).Sanitized();
        }
        catch (Exception)
        {
            return new GameSettings();
        }
    }

    public bool Save(GameSettings settings)
    {
        try
        {
            string? dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string json = JsonSerializer.Serialize(settings.Sanitized(), SettingsJsonContext.Default.GameSettings);
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, FilePath, overwrite: true);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
