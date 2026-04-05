using BrightControl.Core.Models;
using BrightControl.Core.Services;
using Microsoft.Data.Sqlite;

namespace BrightControl.Data.Sqlite;

/// <summary>
/// SQLite-based implementation of profile repository (Phase 3)
/// </summary>
public class SqliteProfileRepository : IProfileRepository
{
    private readonly string _dbPath;

    public SqliteProfileRepository(string? dbPath = null)
    {
        _dbPath = dbPath ?? GetDefaultDbPath();
        InitializeDatabase();
    }

    private static string GetDefaultDbPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(appData, "BrightControl");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "brightcontrol.db");
    }

    private void InitializeDatabase()
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={_dbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Profiles (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE,
                GlobalBrightness INTEGER NOT NULL DEFAULT 80,
                PerMonitor TEXT,
                CreatedAt TEXT NOT NULL,
                ModifiedAt TEXT NOT NULL
            );
            
            CREATE TABLE IF NOT EXISTS BrightnessRules (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProfileId INTEGER,
                Name TEXT NOT NULL,
                Days TEXT NOT NULL,
                StartTime TEXT NOT NULL,
                EndTime TEXT NOT NULL,
                Brightness INTEGER NOT NULL,
                IsEnabled INTEGER NOT NULL DEFAULT 1,
                Priority INTEGER NOT NULL DEFAULT 0,
                FOREIGN KEY (ProfileId) REFERENCES Profiles(Id)
            );
        ";
        command.ExecuteNonQuery();
    }

    public async Task<List<Profile>> GetAllAsync()
    {
        var profiles = new List<Profile>();

        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, GlobalBrightness, PerMonitor, CreatedAt, ModifiedAt FROM Profiles";

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var perMonitorJson = reader.GetString(3);
            var perMonitor = string.IsNullOrEmpty(perMonitorJson)
                ? new Dictionary<string, int>()
                : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, int>>(perMonitorJson) ?? new();

            profiles.Add(new Profile
            {
                Name = reader.GetString(1),
                GlobalBrightness = reader.GetInt32(2),
                PerMonitor = perMonitor,
                CreatedAt = DateTime.Parse(reader.GetString(4)),
                ModifiedAt = DateTime.Parse(reader.GetString(5))
            });
        }

        return profiles;
    }

    public async Task SaveAsync(Profile profile)
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var perMonitorJson = System.Text.Json.JsonSerializer.Serialize(profile.PerMonitor);

        var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Profiles (Name, GlobalBrightness, PerMonitor, CreatedAt, ModifiedAt)
            VALUES ($name, $brightness, $perMonitor, $created, $modified)
            ON CONFLICT(Name) DO UPDATE SET
                GlobalBrightness = $brightness,
                PerMonitor = $perMonitor,
                ModifiedAt = $modified
        ";
        command.Parameters.AddWithValue("$name", profile.Name);
        command.Parameters.AddWithValue("$brightness", profile.GlobalBrightness);
        command.Parameters.AddWithValue("$perMonitor", perMonitorJson);
        command.Parameters.AddWithValue("$created", profile.CreatedAt.ToString("O"));
        command.Parameters.AddWithValue("$modified", DateTime.Now.ToString("O"));

        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(string name)
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Profiles WHERE Name = $name";
        command.Parameters.AddWithValue("$name", name);

        await command.ExecuteNonQueryAsync();
    }
}
