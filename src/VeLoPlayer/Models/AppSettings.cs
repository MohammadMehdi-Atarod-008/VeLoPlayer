namespace VeLoPlayer.Models;

public sealed class AppSettings
{
    public string Theme { get; set; } = "Midnight Ember";
    public string Language { get; set; } = "English";
    public int Volume { get; set; } = 75;
    public bool IsMuted { get; set; }
    public bool Shuffle { get; set; }
    public string RepeatMode { get; set; } = "Off";
    public bool ResumeLastPosition { get; set; } = true;
    public bool AutoPlayNext { get; set; } = true;
    public double DefaultPlaybackRate { get; set; } = 1.0;
    public int FullscreenControlsHideSeconds { get; set; } = 3;
    public bool HardwareAcceleration { get; set; } = true;
    public bool ShowPlaylist { get; set; } = true;
    public string? LastMedia { get; set; }
    public long LastPositionMilliseconds { get; set; }
    public List<string> LastPlaylist { get; set; } = [];
}
