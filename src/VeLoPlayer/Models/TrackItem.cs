using System.IO;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace VeLoPlayer.Models;

public sealed class TrackItem : INotifyPropertyChanged
{
    private bool _isCurrent;
    private long _durationMilliseconds;

    public required string Location { get; init; }
    public string Title { get; init; } = string.Empty;
    public string FileName => Uri.TryCreate(Location, UriKind.Absolute, out var uri)
        ? uri.IsFile ? global::System.IO.Path.GetFileName(uri.LocalPath) : global::System.IO.Path.GetFileName(uri.AbsolutePath)
        : global::System.IO.Path.GetFileName(Location);
    public bool IsNetworkStream => Uri.TryCreate(Location, UriKind.Absolute, out var uri) && !uri.IsFile;
    public bool IsAudio
    {
        get
        {
            var extension = Uri.TryCreate(Location, UriKind.Absolute, out var uri) && !uri.IsFile
                ? global::System.IO.Path.GetExtension(uri.AbsolutePath)
                : global::System.IO.Path.GetExtension(Location);
            return AudioExtensions.Contains(extension.ToLowerInvariant());
        }
    }
    public string DurationText => _durationMilliseconds <= 0 ? "--:--" : TimeSpan.FromMilliseconds(_durationMilliseconds).ToString(_durationMilliseconds >= 3_600_000 ? @"h\:mm\:ss" : @"m\:ss");

    public long DurationMilliseconds
    {
        get => _durationMilliseconds;
        set { if (_durationMilliseconds != value) { _durationMilliseconds = value; OnPropertyChanged(); OnPropertyChanged(nameof(DurationText)); } }
    }

    public bool IsCurrent
    {
        get => _isCurrent;
        set { if (_isCurrent != value) { _isCurrent = value; OnPropertyChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".flac", ".wav", ".aac", ".m4a", ".ogg", ".opus", ".wma", ".aiff", ".aif", ".mid", ".midi"
    };
}
