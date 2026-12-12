namespace VeLoPlayer.Services;

public sealed record MediaTrackInfo(int Id, string Name);
public sealed record AudioDeviceInfo(string? Id, string Name);
public sealed record EqualizerBandInfo(float Frequency, float Gain);

/// <summary>
/// Engine-neutral playback contract consumed by view models and tool windows.
/// The WPF/LibVLC video-host attachment remains in the Windows-specific composition layer.
/// </summary>
public interface IMediaEngine : IDisposable
{
    IntPtr VideoOutputHandle { get; }
    int CurrentAudioTrack { get; }
    int CurrentSubtitleTrack { get; }
    float CurrentRate { get; }

    event EventHandler<long>? TimeChanged;
    event EventHandler<long>? LengthChanged;
    event EventHandler? PlaybackStarted;
    event EventHandler? PlaybackPaused;
    event EventHandler? PlaybackStopped;
    event EventHandler? PlaybackEnded;
    event EventHandler? PlaybackError;

    bool Play(string location);
    void PauseOrResume();
    void Stop();
    void Seek(long milliseconds);
    void SetVolume(int volume);
    void SetMute(bool value);
    void SetRate(float rate);

    IReadOnlyList<MediaTrackInfo> GetAudioTracks();
    IReadOnlyList<MediaTrackInfo> GetSubtitleTracks();
    bool SelectAudioTrack(int id);
    bool SelectSubtitleTrack(int id);
    bool AddExternalSubtitle(string path);
    bool SetSubtitleDelayMilliseconds(double milliseconds);
    bool SetAudioDelayMilliseconds(double milliseconds);
    void SetAspectRatio(string? ratio);
    void SetBrightness(double value);
    void SetContrast(double value);
    void SetSaturation(double value);
    void SetGamma(double value);
    void SetDeinterlace(bool enabled);
    IReadOnlyList<AudioDeviceInfo> GetAudioDevices();
    void SetAudioOutputDevice(string? deviceIdentifier);
    IReadOnlyList<EqualizerBandInfo> GetEqualizerBands();
    void ApplyEqualizerPreset(string preset);
    void SetEqualizerBand(uint band, float gain);
}
