using System.Text.Json;
using BrightControl.Core.Models;

namespace BrightControl.Data.Json;

/// <summary>
/// Interface for settings persistence
/// </summary>
public interface ISettingsRepository
{
    Task<AppSettings> LoadAsync();
    Task SaveAsync(AppSettings settings);
}

/// <summary>
/// JSON-based implementation of settings repository
/// </summary>
public class JsonSettingsRepository : ISettingsRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _options;
    private AppSettings? _cachedSettings;

    public JsonSettingsRepository(string? configPath = null)
    {
        _filePath = configPath ?? GetDefaultConfigPath();
        _options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    private static string GetDefaultConfigPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(appData, "BrightControl");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "config.json");
    }

    public async Task<AppSettings> LoadAsync()
    {
        if (!File.Exists(_filePath))
        {
            _cachedSettings = new AppSettings();
            return _cachedSettings;
        }

        try
        {
            var json = await File.ReadAllTextAsync(_filePath);
            var data = JsonSerializer.Deserialize<ConfigData>(json, _options);
            _cachedSettings = data?.Settings ?? new AppSettings();
            return _cachedSettings;
        }
        catch
        {
            _cachedSettings = new AppSettings();
            return _cachedSettings;
        }
    }

    public async Task SaveAsync(AppSettings settings)
    {
        _cachedSettings = settings;

        ConfigData data;
        
        if (File.Exists(_filePath))
        {
            try
            {
                var json = await File.ReadAllTextAsync(_filePath);
                data = JsonSerializer.Deserialize<ConfigData>(json, _options) ?? new ConfigData();
            }
            catch
            {
                data = new ConfigData();
            }
        }
        else
        {
            data = new ConfigData();
        }

        data.Settings = settings;

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var jsonContent = JsonSerializer.Serialize(data, _options);
        await File.WriteAllTextAsync(_filePath, jsonContent);
    }
}
