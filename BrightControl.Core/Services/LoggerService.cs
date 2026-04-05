using System.Collections.ObjectModel;
using System.IO;

namespace BrightControl.Core.Services;

public enum LogLevel { Info, Warning, Error, Success }

public class LogEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public LogLevel Level { get; set; }
    public string Message { get; set; } = string.Empty;
    public string TimeLabel => Timestamp.ToString("HH:mm:ss");
}

public class LoggerService
{
    private static readonly string LogFilePath;
    public static ObservableCollection<LogEntry> Entries { get; } = new();
    
    // Delegate to handle UI dispatching from the UI project
    public static Action<Action>? UIDispatcher { get; set; }

    static LoggerService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(appData, "BrightControl");
        Directory.CreateDirectory(folder);
        LogFilePath = Path.Combine(folder, "logs.txt");
    }

    public static void Log(string message, LogLevel level = LogLevel.Info)
    {
        var entry = new LogEntry { Message = message, Level = level };
        
        // Add to UI collection using the dispatcher if available
        if (UIDispatcher != null)
        {
            UIDispatcher(() =>
            {
                Entries.Insert(0, entry);
                if (Entries.Count > 100) Entries.RemoveAt(100);
            });
        }
        else
        {
            // Fallback for non-UI context or before initialization
            Entries.Insert(0, entry);
        }

        // Write to file
        try
        {
            File.AppendAllText(LogFilePath, $"[{entry.Timestamp:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}");
        }
        catch { /* Ignore log file errors */ }
    }

    public static void Info(string msg) => Log(msg, LogLevel.Info);
    public static void Success(string msg) => Log(msg, LogLevel.Success);
    public static void Warning(string msg) => Log(msg, LogLevel.Warning);
    public static void Error(string msg) => Log(msg, LogLevel.Error);
}
