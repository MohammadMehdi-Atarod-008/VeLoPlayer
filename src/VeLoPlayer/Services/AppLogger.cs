using System.IO;
using System.Text;

namespace VeLoPlayer.Services;

public sealed class AppLogger
{
    private readonly string _path;
    private readonly object _gate = new();
    public AppLogger(string path) { _path = path; global::System.IO.Directory.CreateDirectory(global::System.IO.Path.GetDirectoryName(path)!); }
    public void Info(string message) => Write("INFO", message);
    public void Error(string message, Exception? ex = null) => Write("ERROR", ex is null ? message : message + Environment.NewLine + ex);
    private void Write(string level, string message)
    {
        try { lock (_gate) global::System.IO.File.AppendAllText(_path, $"{DateTimeOffset.Now:O} [{level}] {message}{Environment.NewLine}", Encoding.UTF8); }
        catch { /* Logging must never crash playback. */ }
    }
}
