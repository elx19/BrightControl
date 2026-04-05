using BrightControl.Core.Models;

namespace BrightControl.Core.Services;

/// <summary>
/// Service for managing brightness profiles
/// </summary>
public class ProfileService
{
    private readonly IProfileRepository _repository;
    private List<Profile> _profiles = new();
    private Profile? _activeProfile;

    public event EventHandler<Profile>? ProfileApplied;
    public event EventHandler? ProfilesChanged;

    public IReadOnlyList<Profile> Profiles => _profiles.AsReadOnly();
    public Profile? ActiveProfile => _activeProfile;

    public ProfileService(IProfileRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Loads all profiles from storage
    /// </summary>
    public async Task LoadAsync()
    {
        _profiles = await _repository.GetAllAsync();
        
        if (_profiles.Count == 0)
        {
            var defaultProfile = CreateDefaultProfile();
            await _repository.SaveAsync(defaultProfile);
            _profiles.Add(defaultProfile);
        }

        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Creates the default profile
    /// </summary>
    private static Profile CreateDefaultProfile()
    {
        return new Profile
        {
            Name = "Default",
            GlobalBrightness = 80,
            PerMonitor = new Dictionary<string, int>()
        };
    }

    /// <summary>
    /// Applies a profile's brightness settings
    /// </summary>
    public void ApplyProfile(Profile profile, MonitorManager monitorManager)
    {
        if (profile.PerMonitor.Count > 0)
        {
            foreach (var monitor in monitorManager.Monitors)
            {
                if (profile.PerMonitor.TryGetValue(monitor.Name, out int brightness))
                {
                    monitorManager.SetBrightness(monitor, brightness);
                }
            }
        }
        else
        {
            monitorManager.SetAll(profile.GlobalBrightness);
        }

        _activeProfile = profile;
        ProfileApplied?.Invoke(this, profile);
    }

    /// <summary>
    /// Creates a new profile
    /// </summary>
    public async Task<Profile> CreateProfileAsync(string name)
    {
        var profile = new Profile
        {
            Name = name,
            GlobalBrightness = 80
        };

        await _repository.SaveAsync(profile);
        _profiles.Add(profile);
        ProfilesChanged?.Invoke(this, EventArgs.Empty);

        return profile;
    }

    /// <summary>
    /// Saves changes to a profile
    /// </summary>
    public async Task SaveProfileAsync(Profile profile)
    {
        profile.ModifiedAt = DateTime.Now;
        await _repository.SaveAsync(profile);
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Deletes a profile
    /// </summary>
    public async Task DeleteProfileAsync(string name)
    {
        await _repository.DeleteAsync(name);
        _profiles.RemoveAll(p => p.Name == name);
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Gets a profile by name
    /// </summary>
    public Profile? GetProfile(string name)
    {
        return _profiles.FirstOrDefault(p => p.Name == name);
    }
}

/// <summary>
/// Interface for profile persistence
/// </summary>
public interface IProfileRepository
{
    Task<List<Profile>> GetAllAsync();
    Task SaveAsync(Profile profile);
    Task DeleteAsync(string name);
}
