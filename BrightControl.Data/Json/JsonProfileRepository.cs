using System.Text.Json;
using BrightControl.Core.Models;
using BrightControl.Core.Services;

namespace BrightControl.Data.Json;

/// <summary>
/// JSON-based implementation of profile repository
/// </summary>
public class JsonProfileRepository : IProfileRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _options;
    private List<Profile> _cache = new();

    public JsonProfileRepository(string? configPath = null)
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

    public async Task<List<Profile>> GetAllAsync()
    {
        if (!File.Exists(_filePath))
        {
            return new List<Profile>();
        }

        try
        {
            var json = await File.ReadAllTextAsync(_filePath);
            var data = JsonSerializer.Deserialize<ConfigData>(json, _options);
            _cache = data?.Profiles ?? new List<Profile>();
            return _cache;
        }
        catch
        {
            return new List<Profile>();
        }
    }

    public async Task SaveAsync(Profile profile)
    {
        await LoadCacheAsync();
        
        var existing = _cache.FindIndex(p => p.Name == profile.Name);
        if (existing >= 0)
        {
            _cache[existing] = profile;
        }
        else
        {
            _cache.Add(profile);
        }

        await SaveCacheAsync();
    }

    public async Task DeleteAsync(string name)
    {
        await LoadCacheAsync();
        _cache.RemoveAll(p => p.Name == name);
        await SaveCacheAsync();
    }

    private async Task LoadCacheAsync()
    {
        if (!File.Exists(_filePath))
        {
            _cache = new List<Profile>();
            return;
        }

        try
        {
            var json = await File.ReadAllTextAsync(_filePath);
            var data = JsonSerializer.Deserialize<ConfigData>(json, _options);
            _cache = data?.Profiles ?? new List<Profile>();
        }
        catch
        {
            _cache = new List<Profile>();
        }
    }

    private async Task SaveCacheAsync()
    {
        var data = new ConfigData
        {
            Profiles = _cache
        };

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(data, _options);
        await File.WriteAllTextAsync(_filePath, json);
    }
}

/// <summary>
/// Root configuration data structure
/// </summary>
internal class ConfigData
{
    public List<Profile> Profiles { get; set; } = new();
    public List<BrightnessRule> Rules { get; set; } = new();
    public AppSettings? Settings { get; set; }
}
