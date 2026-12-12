using System.IO;
using LibVLCSharp.Shared;
using LibVLCSharp.WPF;
using LibVLCSharp.Shared.Structures;

namespace VeLoPlayer.Services;

/// <summary>One LibVLC instance and one MediaPlayer instance for the lifetime of the main window.</summary>
public sealed class MediaEngine : IMediaEngine
{
    private readonly LibVLC _libVlc;
    private readonly Action<string>? _log;
    private Media? _currentMedia;
    private Equalizer? _equalizer;
    private volatile bool _disposed;
    private float _currentRate = 1.0f;
    private long _lastTimeEventTick;

    public MediaPlayer Player { get; }
    public IntPtr VideoOutputHandle => Player.Hwnd;
    public int CurrentAudioTrack => Player.AudioTrack;
    public int CurrentSubtitleTrack => Player.Spu;
    public float CurrentRate => _currentRate;
    public event EventHandler<long>? TimeChanged;
    public event EventHandler<long>? LengthChanged;
    public event EventHandler? PlaybackStarted;
    public event EventHandler? PlaybackPaused;
    public event EventHandler? PlaybackStopped;
    public event EventHandler? PlaybackEnded;
    public event EventHandler? PlaybackError;

    public static void InitializeCore() => Core.Initialize();

    public MediaEngine(bool hardwareAcceleration, Action<string>? log = null)
    {
        _log = log;
        _libVlc = new LibVLC("--no-video-title-show", "--quiet");
        Player = new MediaPlayer(_libVlc);
        Player.EnableHardwareDecoding = hardwareAcceleration;
        Player.TimeChanged += (_, e) =>
        {
            if (_disposed) return;
            // VLC can report position many times per second. Cap UI notifications to 5 Hz
            // so the dispatcher cannot accumulate a large queue during heavy playback.
            var now = Environment.TickCount64;
            var previous = Interlocked.Read(ref _lastTimeEventTick);
            if (now - previous >= 200 && Interlocked.CompareExchange(ref _lastTimeEventTick, now, previous) == previous)
                Publish(TimeChanged, e.Time, "TimeChanged");
        };
        Player.LengthChanged += (_, e) => Publish(LengthChanged, e.Length, "LengthChanged");
        Player.Playing += (_, _) => Publish(PlaybackStarted, "Playing");
        Player.Paused += (_, _) => Publish(PlaybackPaused, "Paused");
        Player.Stopped += (_, _) => Publish(PlaybackStopped, "Stopped");
        Player.EndReached += (_, _) => Publish(PlaybackEnded, "EndReached");
        Player.EncounteredError += (_, _) => Publish(PlaybackError, "EncounteredError");
    }

    public void Attach(VideoView view)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(view);
        view.MediaPlayer = Player;
    }

    private void Publish(EventHandler? handler, string eventName)
    {
        if (_disposed || handler is null) return;
        try { handler.Invoke(this, EventArgs.Empty); }
        catch (Exception ex) { SafeLog($"A playback event handler failed ({eventName}): {ex}"); }
    }

    private void Publish(EventHandler<long>? handler, long value, string eventName)
    {
        if (_disposed || handler is null) return;
        try { handler.Invoke(this, value); }
        catch (Exception ex) { SafeLog($"A playback event handler failed ({eventName}): {ex}"); }
    }

    private void SafeLog(string message)
    {
        try { _log?.Invoke(message); }
        catch { /* Logging must never destabilize a native playback callback. */ }
    }

    public bool Play(string location)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Media media;
        try
        {
            media = Uri.TryCreate(location, UriKind.Absolute, out var uri) && !uri.IsFile
                ? new Media(_libVlc, uri)
                : new Media(_libVlc, new Uri(global::System.IO.Path.GetFullPath(location)));
        }
        catch (Exception ex) { throw new InvalidOperationException($"Unable to open media: {location}", ex); }

        bool started;
        try { started = Player.Play(media); }
        catch
        {
            media.Dispose();
            throw;
        }
        if (!started)
        {
            media.Dispose();
            return false;
        }

        // Commit the new media reference before applying optional playback settings.
        // If SetRate fails, the player still owns a live Media object instead of a
        // temporary object that could be finalized while native playback is starting.
        var previous = _currentMedia;
        _currentMedia = media;
        try { previous?.Dispose(); }
        catch (Exception ex) { SafeLog($"Could not release the previous media object cleanly: {ex.Message}"); }
        if (Math.Abs(_currentRate - 1.0f) > 0.001f)
        {
            try { Player.SetRate(_currentRate); }
            catch (Exception ex) { SafeLog($"Could not apply playback rate {_currentRate}: {ex.Message}"); }
        }
        return true;
    }

    public void PauseOrResume()
    {
        if (Player.IsPlaying) Player.Pause();
        else if (_currentMedia is not null) Player.Play();
    }
    public void Stop() => Player.Stop();
    public void Seek(long milliseconds) => Player.Time = Math.Max(0, milliseconds);
    public void SetVolume(int volume) => Player.Volume = Math.Clamp(volume, 0, 100);
    public void SetMute(bool value) => Player.Mute = value;
    public void SetRate(float rate)
    {
        _currentRate = Math.Clamp(rate, 0.25f, 4.0f);
        if (_currentMedia is not null) Player.SetRate(_currentRate);
    }

    public IReadOnlyList<MediaTrackInfo> GetAudioTracks() => (Player.AudioTrackDescription ?? Array.Empty<TrackDescription>())
        .Select(track => new MediaTrackInfo(track.Id, track.Name ?? string.Empty)).ToList();
    public IReadOnlyList<MediaTrackInfo> GetSubtitleTracks() => (Player.SpuDescription ?? Array.Empty<TrackDescription>())
        .Select(track => new MediaTrackInfo(track.Id, track.Name ?? string.Empty)).ToList();
    public bool SelectAudioTrack(int id) => Player.SetAudioTrack(id);
    public bool SelectSubtitleTrack(int id) => Player.SetSpu(id);
    public bool AddExternalSubtitle(string path) => Player.AddSlave(MediaSlaveType.Subtitle, new Uri(global::System.IO.Path.GetFullPath(path)).AbsoluteUri, true);
    public bool SetSubtitleDelayMilliseconds(double milliseconds) => Player.SetSpuDelay((long)(milliseconds * 1000));
    public bool SetAudioDelayMilliseconds(double milliseconds) => Player.SetAudioDelay((long)(milliseconds * 1000));
    public void SetAspectRatio(string? ratio) => Player.AspectRatio = string.IsNullOrWhiteSpace(ratio) || ratio == "Auto" ? null : ratio;
    public void SetBrightness(double value) => SetVideoAdjustment(VideoAdjustOption.Brightness, value);
    public void SetContrast(double value) => SetVideoAdjustment(VideoAdjustOption.Contrast, value);
    public void SetSaturation(double value) => SetVideoAdjustment(VideoAdjustOption.Saturation, value);
    public void SetGamma(double value) => SetVideoAdjustment(VideoAdjustOption.Gamma, value);
    public void SetDeinterlace(bool enabled) => Player.SetDeinterlace(enabled ? "yadif" : null);
    public IReadOnlyList<AudioDeviceInfo> GetAudioDevices() => (Player.AudioOutputDeviceEnum ?? Array.Empty<AudioOutputDevice>())
        .Select(device => new AudioDeviceInfo(device.DeviceIdentifier, device.Description ?? string.Empty)).ToList();
    public void SetAudioOutputDevice(string? deviceIdentifier)
    {
        if (!string.IsNullOrWhiteSpace(deviceIdentifier)) Player.SetOutputDevice(deviceIdentifier);
    }

    public IReadOnlyList<EqualizerBandInfo> GetEqualizerBands()
    {
        _equalizer ??= new Equalizer();
        return Enumerable.Range(0, (int)_equalizer.BandCount)
            .Select(i => new EqualizerBandInfo(_equalizer.BandFrequency((uint)i), _equalizer.Amp((uint)i))).ToList();
    }

    public void ApplyEqualizerPreset(string preset)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(preset);

        // Build and configure the replacement first. The currently attached Equalizer
        // stays alive until LibVLC has accepted the new native equalizer instance.
        Equalizer? next = null;
        try
        {
            if (preset.Equals("Classical", StringComparison.OrdinalIgnoreCase) ||
                preset.Equals("Rock", StringComparison.OrdinalIgnoreCase) ||
                preset.Equals("Pop", StringComparison.OrdinalIgnoreCase) ||
                preset.Equals("Jazz", StringComparison.OrdinalIgnoreCase))
            {
                using var lookup = new Equalizer();
                var match = Enumerable.Range(0, (int)lookup.PresetCount)
                    .Select(i => (Index: (uint)i, Name: lookup.PresetName((uint)i) ?? string.Empty))
                    .FirstOrDefault(p => p.Name.Contains(preset, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrEmpty(match.Name)) next = new Equalizer(match.Index);
            }

            next ??= new Equalizer();
            if (preset.Equals("Bass", StringComparison.OrdinalIgnoreCase))
            {
                if (next.BandCount > 0) next.SetAmp(5.5f, 0);
                if (next.BandCount > 1) next.SetAmp(4.0f, 1);
            }
            else if (preset.Equals("Treble", StringComparison.OrdinalIgnoreCase))
            {
                var count = next.BandCount;
                for (uint i = count > 3 ? count - 3 : 0; i < count; i++) next.SetAmp(4.5f, i);
            }
            else if (preset.Equals("Vocal", StringComparison.OrdinalIgnoreCase))
            {
                var count = next.BandCount;
                if (count > 3) next.SetAmp(3.0f, count / 2);
                if (count > 4) next.SetAmp(2.0f, count / 2 - 1);
            }
            else if (preset.Equals("Normal", StringComparison.OrdinalIgnoreCase) || preset.Equals("Custom", StringComparison.OrdinalIgnoreCase))
            {
                // A new Equalizer is flat by default. Keep the requested preset explicit.
            }

            Player.SetEqualizer(next);
            var previous = _equalizer;
            _equalizer = next;
            next = null;
            try { previous?.Dispose(); }
            catch (Exception ex) { SafeLog($"Could not release the previous equalizer cleanly: {ex.Message}"); }
        }
        finally
        {
            next?.Dispose();
        }
    }

    public void SetEqualizerBand(uint band, float gain)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _equalizer ??= new Equalizer();
        if (_equalizer.SetAmp(gain, band)) Player.SetEqualizer(_equalizer);
    }

    private void SetVideoAdjustment(VideoAdjustOption option, double value)
    {
        Player.SetAdjustInt(VideoAdjustOption.Enable, 1);
        Player.SetAdjustFloat(option, (float)value);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        // Release each native object independently. A failure during shutdown of one
        // LibVLC object must not prevent the remaining native resources from being freed.
        try { Player.Stop(); } catch { }
        try { Player.SetEqualizer(null); } catch { }
        try { Player.Dispose(); } catch { }
        try { _equalizer?.Dispose(); } catch { }
        try { _currentMedia?.Dispose(); } catch { }
        try { _libVlc.Dispose(); } catch { }

        _equalizer = null;
        _currentMedia = null;
        TimeChanged = null;
        LengthChanged = null;
        PlaybackStarted = null;
        PlaybackPaused = null;
        PlaybackStopped = null;
        PlaybackEnded = null;
        PlaybackError = null;
    }
}
