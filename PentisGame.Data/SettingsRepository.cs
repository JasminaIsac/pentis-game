using System.Text.Json;
using PentisGame.Data.Models;

namespace PentisGame.Data;

/// <summary>
/// Încarcă și salvează setările în %AppData%\PentisGame\settings.json.
/// </summary>
public sealed class SettingsRepository
{
    private readonly string _filePath;

    /// <summary>
    /// Folosește directorul standard din AppData.
    /// </summary>
    public SettingsRepository()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "PentisGame"))
    {
    }

    /// <summary>
    /// Folosește un director dat (utile pentru teste).
    /// </summary>
    public SettingsRepository(string directory)
    {
        Directory.CreateDirectory(directory);
        _filePath = Path.Combine(directory, "settings.json");
    }

    /// <summary>
    /// Încarcă setările sau întoarce valorile implicite.
    /// </summary>
    public GameSettings Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return new GameSettings();
            }

            var json = File.ReadAllText(_filePath);
            var settings = JsonSerializer.Deserialize(json, AppJsonContext.Default.GameSettings)
                           ?? new GameSettings();
            settings.Clamp();
            return settings;
        }
        catch (JsonException)
        {
            TryBackupCorruptFile();
            return new GameSettings();
        }
        catch (IOException)
        {
            return new GameSettings();
        }
    }

    /// <summary>
    /// Salvează setările pe disc.
    /// </summary>
    public void Save(GameSettings settings)
    {
        settings.Clamp();
        var json = JsonSerializer.Serialize(settings, AppJsonContext.Default.GameSettings);
        File.WriteAllText(_filePath, json);
    }

    private void TryBackupCorruptFile()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                File.Copy(_filePath, _filePath + ".bak", overwrite: true);
            }
        }
        catch (IOException)
        {
            // Ignorat: aplicația continuă cu valorile implicite.
        }
    }
}
