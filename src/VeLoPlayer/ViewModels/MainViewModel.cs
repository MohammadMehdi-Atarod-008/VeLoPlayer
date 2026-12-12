using System.IO;
using System.Windows;
using System.Windows.Input;
using VeLoPlayer.Infrastructure;
using VeLoPlayer.Models;
using VeLoPlayer.Services;

namespace VeLoPlayer.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IMediaEngine _engine;
    private readonly PlaylistService _playlistService;
    private readonly AppLogger _logger;
    private readonly Random _random = new();
    private TrackItem? _selectedTrack;
    private TrackItem? _currentTrack;
    private bool _isPlaying;
    private bool _isMuted;
    private bool _isShuffle;
    private bool _isPlaylistVisible = true;
    private int _volume = 75;
    private long _positionMilliseconds;
    private long _durationMilliseconds;
    private string _statusText = LanguageService.Text("Status_Ready");
    private string? _statusTextResourceKey = "Status_Ready";
    private object?[] _statusTextArguments = [];
    private string _repeatMode = "Off";
    private bool _autoPlayNext = true;
    private float _playbackRate = 1.0f;
    private int _currentIndex = -1;
    private bool _disposed;
    private const int MaxPlaylistItems = 5000;

    public ObservableRangeCollection<TrackItem> Playlist { get; } = [];
    public TrackItem? SelectedTrack
    {
        get => _selectedTrack;
        set
        {
            if (SetProperty(ref _selectedTrack, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
    public TrackItem? CurrentTrack { get => _currentTrack; private set { if (SetProperty(ref _currentTrack, value)) { OnPropertyChanged(nameof(NowPlayingTitle)); OnPropertyChanged(nameof(IsAudioMode)); } } }
    public string NowPlayingTitle => CurrentTrack?.Title ?? "VeLo Player";
    public bool IsAudioMode => CurrentTrack?.IsAudio == true;
    public bool IsPlaying { get => _isPlaying; private set => SetProperty(ref _isPlaying, value); }
    public bool IsMuted { get => _isMuted; set { if (SetProperty(ref _isMuted, value)) _engine.SetMute(value); } }
    public bool IsShuffle { get => _isShuffle; set => SetProperty(ref _isShuffle, value); }
    public bool IsPlaylistVisible { get => _isPlaylistVisible; set => SetProperty(ref _isPlaylistVisible, value); }
    public int Volume { get => _volume; set { var v = Math.Clamp(value, 0, 100); if (SetProperty(ref _volume, v)) _engine.SetVolume(v); } }
    public long PositionMilliseconds { get => _positionMilliseconds; set => SetProperty(ref _positionMilliseconds, Math.Max(0, value)); }
    public long DurationMilliseconds { get => _durationMilliseconds; private set { if (SetProperty(ref _durationMilliseconds, Math.Max(0, value))) OnPropertyChanged(nameof(DurationText)); } }
    public string PositionText => FormatTime(PositionMilliseconds);
    public string DurationText => FormatTime(DurationMilliseconds);
    public string StatusText
    {
        get => _statusText;
        set
        {
            _statusTextResourceKey = null;
            _statusTextArguments = [];
            SetProperty(ref _statusText, value);
        }
    }

    public void SetLocalizedStatus(string key, params object?[] arguments)
    {
        _statusTextResourceKey = key;
        _statusTextArguments = arguments;
        var template = LanguageService.Text(key);
        var value = arguments.Length == 0 ? template : string.Format(template, arguments);
        SetProperty(ref _statusText, value, nameof(StatusText));
    }
    public string RepeatMode
    {
        get => _repeatMode;
        set
        {
            if (SetProperty(ref _repeatMode, value)) OnPropertyChanged(nameof(RepeatModeLabel));
        }
    }
    public string RepeatModeLabel => LanguageService.Text($"Repeat_{RepeatMode}");
    public void RefreshLocalizedLabels()
    {
        OnPropertyChanged(nameof(RepeatModeLabel));
        if (_statusTextResourceKey is not null)
            SetLocalizedStatus(_statusTextResourceKey, _statusTextArguments);
    }
    public bool AutoPlayNext { get => _autoPlayNext; set => SetProperty(ref _autoPlayNext, value); }
    public float PlaybackRate { get => _playbackRate; set { _playbackRate = Math.Clamp(value, 0.25f, 4f); _engine.SetRate(_playbackRate); OnPropertyChanged(); } }
    public int PlaylistCount => Playlist.Count;

    public ICommand PlayPauseCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand ToggleShuffleCommand { get; }
    public ICommand CycleRepeatCommand { get; }
    public ICommand RemoveSelectedCommand { get; }
    public ICommand ClearPlaylistCommand { get; }
    public ICommand MoveUpCommand { get; }
    public ICommand MoveDownCommand { get; }
    public ICommand RequestOpenFilesCommand { get; }
    public ICommand RequestOpenFolderCommand { get; }
    public ICommand RequestOpenPlaylistCommand { get; }
    public ICommand RequestSavePlaylistCommand { get; }
    public ICommand TogglePlaylistCommand { get; }

    public event Action? OpenFilesRequested;
    public event Action? OpenFolderRequested;
    public event Action? OpenPlaylistRequested;
    public event Action? SavePlaylistRequested;

    public MainViewModel(IMediaEngine engine, PlaylistService playlistService, AppLogger logger)
    {
        _engine = engine;
        _playlistService = playlistService;
        _logger = logger;
        PlayPauseCommand = new RelayCommand(_ => TogglePlayPause());
        StopCommand = new RelayCommand(_ => Stop());
        NextCommand = new RelayCommand(_ => PlayNext());
        PreviousCommand = new RelayCommand(_ => PlayPrevious());
        ToggleShuffleCommand = new RelayCommand(_ => IsShuffle = !IsShuffle);
        CycleRepeatCommand = new RelayCommand(_ => RepeatMode = RepeatMode switch { "Off" => "All", "All" => "One", _ => "Off" });
        RemoveSelectedCommand = new RelayCommand(_ => RemoveSelected(), _ => SelectedTrack is not null);
        ClearPlaylistCommand = new RelayCommand(_ => ClearPlaylist(), _ => Playlist.Count > 0);
        MoveUpCommand = new RelayCommand(_ => MoveSelected(-1), _ => SelectedTrack is not null);
        MoveDownCommand = new RelayCommand(_ => MoveSelected(1), _ => SelectedTrack is not null);
        RequestOpenFilesCommand = new RelayCommand(_ => OpenFilesRequested?.Invoke());
        RequestOpenFolderCommand = new RelayCommand(_ => OpenFolderRequested?.Invoke());
        RequestOpenPlaylistCommand = new RelayCommand(_ => OpenPlaylistRequested?.Invoke());
        RequestSavePlaylistCommand = new RelayCommand(_ => SavePlaylistRequested?.Invoke());
        TogglePlaylistCommand = new RelayCommand(_ => IsPlaylistVisible = !IsPlaylistVisible);

        Playlist.CollectionChanged += Playlist_CollectionChanged;
        _engine.PlaybackStarted += Engine_PlaybackStarted;
        _engine.PlaybackPaused += Engine_PlaybackPaused;
        _engine.PlaybackStopped += Engine_PlaybackStopped;
        _engine.PlaybackEnded += Engine_PlaybackEnded;
        _engine.PlaybackError += Engine_PlaybackError;
        _engine.TimeChanged += Engine_TimeChanged;
        _engine.LengthChanged += Engine_LengthChanged;
    }

    public void AddFiles(IEnumerable<string> paths, bool playFirst = false)
    {
        var added = new List<TrackItem>();
        var known = new HashSet<string>(Playlist.Select(t => t.Location), StringComparer.OrdinalIgnoreCase);
        var remaining = Math.Max(0, MaxPlaylistItems - Playlist.Count);
        foreach (var path in paths.Take(remaining))
        {
            if (string.IsNullOrWhiteSpace(path)) continue;
            var location = path;
            if (!Uri.TryCreate(path, UriKind.Absolute, out var uri) || uri.IsFile)
            {
                location = global::System.IO.Path.GetFullPath(path);
                if (!global::System.IO.File.Exists(location)) continue;
            }
            if (!known.Add(location)) continue;
            var title = uri is { IsAbsoluteUri: true, IsFile: false }
                ? global::System.IO.Path.GetFileNameWithoutExtension(uri.AbsolutePath) is { Length: > 0 } n ? Uri.UnescapeDataString(n) : location
                : global::System.IO.Path.GetFileNameWithoutExtension(location);
            var item = new TrackItem { Location = location, Title = title };
            added.Add(item);
        }
        if (added.Count > 0)
        {
            Playlist.AddRange(added);
            SelectedTrack ??= added[0];
            SetLocalizedStatus("Status_AddCount", added.Count);
            if (playFirst && CurrentTrack is null) PlayTrack(added[0]);
        }
    }

    public void AddFolder(string folder, bool recursive = true)
    {
        var supported = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp3", ".flac", ".wav", ".aac", ".m4a", ".ogg", ".opus", ".wma", ".aiff", ".aif", ".mid", ".midi",
            ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm", ".flv", ".mpeg", ".mpg", ".ts", ".m4v"
        };
        try
        {
            var option = recursive ? global::System.IO.SearchOption.AllDirectories : global::System.IO.SearchOption.TopDirectoryOnly;
            var remaining = Math.Max(0, MaxPlaylistItems - Playlist.Count);
            AddFiles(global::System.IO.Directory.EnumerateFiles(folder, "*", option)
                .Where(f => supported.Contains(global::System.IO.Path.GetExtension(f)))
                .Take(remaining));
        }
        catch (Exception ex) { _logger.Error($"Unable to scan folder: {folder}", ex); SetLocalizedStatus("Status_NoFolder"); }
    }

    public void LoadPlaylist(string path)
    {
        var items = _playlistService.Load(path);
        // Detach the current item before replacing the list, so the current index cannot point at an unrelated row.
        Stop();
        if (CurrentTrack is not null) CurrentTrack.IsCurrent = false;
        CurrentTrack = null;
        _currentIndex = -1;
        DurationMilliseconds = 0;
        PositionMilliseconds = 0;
        Playlist.Clear();
        Playlist.AddRange(items.Take(MaxPlaylistItems));
        SelectedTrack = Playlist.FirstOrDefault();
        OnPropertyChanged(nameof(PositionText));
        SetLocalizedStatus("Status_LoadCount", Playlist.Count);
    }

    public void SavePlaylist(string path)
    {
        string ext = global::System.IO.Path.GetExtension(path).ToLowerInvariant();
        if (string.Equals(ext, ".pls", StringComparison.OrdinalIgnoreCase)) _playlistService.SavePls(path, Playlist);
        else _playlistService.SaveM3u(path, Playlist);
        SetLocalizedStatus("Status_Saved");
    }

    public void PlaySelected()
    {
        if (SelectedTrack is null) return;
        PlayTrack(SelectedTrack);
    }

    public void PlayTrack(TrackItem item)
    {
        var index = Playlist.IndexOf(item);
        if (index < 0) { Playlist.Add(item); index = Playlist.Count - 1; }
        try
        {
            if (!_engine.Play(item.Location)) { SetLocalizedStatus("Status_CannotStart"); return; }
            if (CurrentTrack is not null) CurrentTrack.IsCurrent = false;
            CurrentTrack = item;
            CurrentTrack.IsCurrent = true;
            _currentIndex = index;
            SelectedTrack = item;
            PositionMilliseconds = 0;
            DurationMilliseconds = 0;
            OnPropertyChanged(nameof(PositionText));
            SetLocalizedStatus("Status_Opening");
        }
        catch (Exception ex)
        {
            _logger.Error($"Could not play '{item.Location}'.", ex);
            SetLocalizedStatus("Status_CannotPlay");
        }
    }

    public void TogglePlayPause()
    {
        if (CurrentTrack is null) { PlaySelected(); return; }
        _engine.PauseOrResume();
    }

    public void Stop()
    {
        _engine.Stop();
        IsPlaying = false;
        PositionMilliseconds = 0;
        OnPropertyChanged(nameof(PositionText));
        SetLocalizedStatus("Status_Stopped");
    }

    public void SeekTo(long milliseconds)
    {
        if (DurationMilliseconds <= 0) return;
        _engine.Seek(Math.Clamp(milliseconds, 0, DurationMilliseconds));
    }

    public void PlayNext()
    {
        if (Playlist.Count == 0) return;
        var next = IsShuffle && Playlist.Count > 1 ? GetRandomIndex() : (_currentIndex + 1) % Playlist.Count;
        if (RepeatMode == "Off" && !IsShuffle && _currentIndex == Playlist.Count - 1) { Stop(); return; }
        PlayTrack(Playlist[next]);
    }

    public void PlayPrevious()
    {
        if (Playlist.Count == 0) return;
        if (PositionMilliseconds > 3000) { SeekTo(0); return; }
        var previous = (_currentIndex - 1 + Playlist.Count) % Playlist.Count;
        PlayTrack(Playlist[previous]);
    }

    public void RemoveSelected()
    {
        if (SelectedTrack is null) return;
        var index = Playlist.IndexOf(SelectedTrack);
        var wasCurrent = SelectedTrack == CurrentTrack;
        Playlist.Remove(SelectedTrack);
        SelectedTrack = Playlist.Count == 0 ? null : Playlist[Math.Clamp(index, 0, Playlist.Count - 1)];
        if (wasCurrent)
        {
            Stop();
            CurrentTrack = null;
            _currentIndex = -1;
            DurationMilliseconds = 0;
            PositionMilliseconds = 0;
            OnPropertyChanged(nameof(PositionText));
        }
        else if (index < _currentIndex) _currentIndex--;
    }

    public void ClearPlaylist()
    {
        Stop();
        foreach (var track in Playlist) track.IsCurrent = false;
        Playlist.Clear();
        CurrentTrack = null;
        SelectedTrack = null;
        _currentIndex = -1;
        DurationMilliseconds = 0;
        PositionMilliseconds = 0;
        OnPropertyChanged(nameof(PositionText));
    }

    public void MoveSelected(int direction)
    {
        if (SelectedTrack is null) return;
        var oldIndex = Playlist.IndexOf(SelectedTrack);
        var newIndex = oldIndex + direction;
        if (newIndex < 0 || newIndex >= Playlist.Count) return;
        Playlist.Move(oldIndex, newIndex);
        if (_currentIndex == oldIndex) _currentIndex = newIndex;
        else if (direction < 0 && _currentIndex >= newIndex && _currentIndex < oldIndex) _currentIndex++;
        else if (direction > 0 && _currentIndex <= newIndex && _currentIndex > oldIndex) _currentIndex--;
    }

    private void HandleEndOfTrack()
    {
        if (!AutoPlayNext && RepeatMode != "One") { SetLocalizedStatus("Status_Finished"); return; }
        if (RepeatMode == "One" && CurrentTrack is not null) { PlayTrack(CurrentTrack); return; }
        if (RepeatMode == "All" || IsShuffle || _currentIndex < Playlist.Count - 1)
        {
            if (Playlist.Count > 0) PlayNext();
        }
        else SetLocalizedStatus("Status_Finished");
    }

    private int GetRandomIndex()
    {
        if (Playlist.Count <= 1) return Math.Max(0, _currentIndex);
        var index = _random.Next(Playlist.Count - 1);
        if (index >= _currentIndex) index++;
        return index;
    }

    private static string FormatTime(long milliseconds)
    {
        if (milliseconds < 0) milliseconds = 0;
        var span = TimeSpan.FromMilliseconds(milliseconds);
        return span.TotalHours >= 1 ? span.ToString(@"h\:mm\:ss") : span.ToString(@"m\:ss");
    }

    private void Playlist_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(PlaylistCount));
        CommandManager.InvalidateRequerySuggested();
    }

    private void Engine_PlaybackStarted(object? sender, EventArgs e)
        => Dispatch(() => { IsPlaying = true; SetLocalizedStatus("Status_Playing"); });

    private void Engine_PlaybackPaused(object? sender, EventArgs e)
        => Dispatch(() => { IsPlaying = false; SetLocalizedStatus("Status_Paused"); });

    private void Engine_PlaybackStopped(object? sender, EventArgs e)
        => Dispatch(() => { IsPlaying = false; SetLocalizedStatus("Status_Stopped"); });

    private void Engine_PlaybackEnded(object? sender, EventArgs e)
        => Dispatch(() => { IsPlaying = false; HandleEndOfTrack(); });

    private void Engine_PlaybackError(object? sender, EventArgs e)
        => Dispatch(() => { IsPlaying = false; SetLocalizedStatus("Status_Error"); _logger.Error("LibVLC reported a playback error."); });

    private void Engine_TimeChanged(object? sender, long time)
        => Dispatch(() => { PositionMilliseconds = time; OnPropertyChanged(nameof(PositionText)); });

    private void Engine_LengthChanged(object? sender, long length)
        => Dispatch(() => { DurationMilliseconds = length; if (CurrentTrack is not null) CurrentTrack.DurationMilliseconds = length; });

    private void Dispatch(Action action)
    {
        if (_disposed) return;
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished) return;

        void RunSafely()
        {
            if (_disposed) return;
            try { action(); }
            catch (Exception ex)
            {
                // Native LibVLC notifications must not take down the WPF dispatcher
                // if a UI observer fails while a user rapidly changes playback state.
                _logger.Error("A playback notification could not be applied to the UI.", ex);
            }
        }

        try
        {
            if (dispatcher.CheckAccess()) RunSafely();
            else dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(RunSafely));
        }
        catch (InvalidOperationException) { }
        catch (TaskCanceledException) { }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Playlist.CollectionChanged -= Playlist_CollectionChanged;
        _engine.PlaybackStarted -= Engine_PlaybackStarted;
        _engine.PlaybackPaused -= Engine_PlaybackPaused;
        _engine.PlaybackStopped -= Engine_PlaybackStopped;
        _engine.PlaybackEnded -= Engine_PlaybackEnded;
        _engine.PlaybackError -= Engine_PlaybackError;
        _engine.TimeChanged -= Engine_TimeChanged;
        _engine.LengthChanged -= Engine_LengthChanged;
        OpenFilesRequested = null;
        OpenFolderRequested = null;
        OpenPlaylistRequested = null;
        SavePlaylistRequested = null;
    }
}
