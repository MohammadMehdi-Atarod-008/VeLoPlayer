using Microsoft.Win32;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using VeLoPlayer.Models;
using VeLoPlayer.Services;
using VeLoPlayer.ViewModels;

namespace VeLoPlayer.Views;

public partial class MainWindow : Window
{
    private readonly SettingsService _settingsService = new();
    private readonly AppSettings _settings;
    private readonly AppLogger _logger;
    private MediaEngine _engine = null!;
    private readonly PlaylistService _playlistService = new();
    private MainViewModel _viewModel = null!;
    private readonly WindowStateManager _windowStates;
    private readonly DispatcherTimer _fullscreenControlsTimer;
    private readonly CancellationTokenSource _ipcCancellation = new();
    private readonly string[] _startupArgs;
    private readonly List<string> _pendingIpcFiles = [];
    private bool _playbackCoreReady;
    private bool _contentRenderedStarted;
    private bool _updatingSlider;
    private bool _isSeekDragging;
    private bool _isMiniLayout;
    private DateTime _lastFullscreenPointerMoveUtc = DateTime.UtcNow;
    private NativePoint _lastFullscreenPointer;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    private bool _closing;

    public MainWindow(string[] args)
    {
        InitializeComponent();
        _startupArgs = args ?? [];
        _settings = _settingsService.Load();
        if (!ThemeService.Themes.Contains(_settings.Theme, StringComparer.OrdinalIgnoreCase))
            _settings.Theme = "Midnight Ember";
        _settings.Language = "English";
        _logger = new AppLogger(_settingsService.LogPath);
        ThemeService.Apply(_settings.Theme);
        LanguageService.Apply(_settings.Language);
        ApplyLanguageDirection();

        // Defer native LibVLC initialization until after the first window frame is painted.
        // This lets the main window appear immediately instead of blocking inside the constructor.
        _windowStates = new WindowStateManager(this);
        Activated += MainWindow_Activated;
        Deactivated += MainWindow_Deactivated;

        _fullscreenControlsTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _fullscreenControlsTimer.Tick += FullscreenControlsTimer_Tick;
        _logger.Info("VeLo Player window created; media core initialization deferred until first render.");
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _ = Task.Run(() => SingleInstanceIpc.RunServerAsync(files =>
        {
            if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
            Dispatcher.BeginInvoke(() =>
            {
                if (_closing) return;
                if (_playbackCoreReady) AddMediaPaths(files, playImmediately: false);
                else _pendingIpcFiles.AddRange(files);
            }, DispatcherPriority.Background);
        }, _ipcCancellation.Token));
    }

    private async void Window_ContentRendered(object? sender, EventArgs e)
    {
        if (_contentRenderedStarted) return;
        _contentRenderedStarted = true;
        ContentRendered -= Window_ContentRendered;

        // Enter fullscreen from the same MainWindow before the player engine is loaded.
        try
        {
            _windowStates.EnterFullscreen();
            ApplyStartupWindowModeUi();
            ShowFullscreenControls();
        }
        catch (Exception ex)
        {
            _logger.Error("Could not enter fullscreen during startup; continuing in windowed mode.", ex);
            ApplyStartupWindowModeUi();
        }

        MediaEngine? engine = null;
        try
        {
            engine = await Task.Run(() =>
            {
                MediaEngine.InitializeCore();
                return new MediaEngine(_settings.HardwareAcceleration, _logger.Info);
            });

            if (_closing)
            {
                engine.Dispose();
                return;
            }

            _engine = engine;
            _engine.Attach(VideoSurface);
            _viewModel = new MainViewModel(_engine, _playlistService, _logger);
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            _viewModel.OpenFilesRequested += OpenMediaFiles;
            _viewModel.OpenFolderRequested += OpenMediaFolder;
            _viewModel.OpenPlaylistRequested += OpenPlaylist;
            _viewModel.SavePlaylistRequested += SavePlaylist;

            _viewModel.Volume = Math.Clamp(_settings.Volume, 0, 100);
            _viewModel.IsMuted = _settings.IsMuted;
            _viewModel.IsShuffle = _settings.Shuffle;
            _viewModel.RepeatMode = _settings.RepeatMode;
            _viewModel.AutoPlayNext = _settings.AutoPlayNext;
            _viewModel.IsPlaylistVisible = _settings.ShowPlaylist;
            _viewModel.PlaybackRate = (float)_settings.DefaultPlaybackRate;
            DataContext = _viewModel;
            _playbackCoreReady = true;

            UpdatePlaylistVisibility();
            UpdateMediaSurface();
            UpdatePlayPauseGlyph();
            StartupShield.Visibility = Visibility.Collapsed;

            if (_startupArgs.Any(a => a.Equals("--fullscreen-stress-test", StringComparison.OrdinalIgnoreCase)))
            {
                var paths = _startupArgs.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
                AddMediaPaths(paths, playImmediately: true);
                _ = RunFullscreenStressTestAsync();
            }
            else if (_startupArgs.Length > 0)
            {
                AddMediaPaths(_startupArgs.Where(a => !a.StartsWith("--", StringComparison.Ordinal)), playImmediately: true);
            }
            else
            {
                RestoreLastSession();
            }

            if (_pendingIpcFiles.Count > 0)
            {
                var pending = _pendingIpcFiles.ToArray();
                _pendingIpcFiles.Clear();
                AddMediaPaths(pending, playImmediately: false);
            }
            _logger.Info("Media engine initialized successfully.");
        }
        catch (Exception ex)
        {
            if (_viewModel is not null) _viewModel.Dispose();
            try { VideoSurface.MediaPlayer = null; } catch { }
            engine?.Dispose();
            _logger.Error("Media engine initialization failed.", ex);
            StartupShield.Visibility = Visibility.Collapsed;
            MessageBox.Show(this,
                "VeLo Player could not initialize its playback engine. Check that the bundled LibVLC runtime files are present.\n\n" + ex.Message,
                "VeLo Player startup error", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private void ApplyStartupWindowModeUi()
    {
        var fullscreen = _windowStates.IsFullscreen;
        HeaderBar.Visibility = fullscreen ? Visibility.Collapsed : Visibility.Visible;
        HeaderRow.Height = fullscreen ? new GridLength(0) : new GridLength(68);
        NavigationRail.Visibility = fullscreen ? Visibility.Collapsed : Visibility.Visible;
        NavigationColumn.Width = fullscreen ? new GridLength(0) : new GridLength(78);
        PlaylistColumn.Width = fullscreen ? new GridLength(0) : (_settings.ShowPlaylist ? new GridLength(340) : new GridLength(0));
        ShellBorder.BorderThickness = fullscreen ? new Thickness(0) : new Thickness(1);
        ShellBorder.CornerRadius = fullscreen ? new CornerRadius(0) : new CornerRadius(14);
        FullscreenHint.Visibility = fullscreen ? Visibility.Visible : Visibility.Collapsed;
        TransportRow.Height = new GridLength(104);
    }

    private void RestoreLastSession()
    {
        if (_settings.LastPlaylist.Count > 0)
            _viewModel.AddFiles(_settings.LastPlaylist.Where(IsAvailableMediaLocation));
        if (!_settings.ResumeLastPosition || string.IsNullOrWhiteSpace(_settings.LastMedia) || !IsAvailableMediaLocation(_settings.LastMedia)) return;

        var track = _viewModel.Playlist.FirstOrDefault(t => string.Equals(t.Location, _settings.LastMedia, StringComparison.OrdinalIgnoreCase));
        if (track is null)
        {
            _viewModel.AddFiles([_settings.LastMedia]);
            track = _viewModel.Playlist.LastOrDefault();
        }
        if (track is null) return;
        _viewModel.PlayTrack(track);
        var restorePosition = _settings.LastPositionMilliseconds;
        if (restorePosition > 0)
        {
            var attempts = 0;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            timer.Tick += (_, _) =>
            {
                attempts++;
                if (_viewModel.DurationMilliseconds > 0)
                {
                    timer.Stop();
                    _viewModel.SeekTo(restorePosition);
                }
                else if (attempts >= 40) timer.Stop();
            };
            timer.Start();
        }
    }

    private void AddMediaPaths(IEnumerable<string> paths, bool playImmediately)
    {
        var list = paths.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        foreach (var path in list)
        {
            try
            {
                var extension = global::System.IO.Path.GetExtension(path).ToLowerInvariant();
                if (extension is ".m3u" or ".m3u8" or ".pls")
                {
                    _viewModel.LoadPlaylist(path);
                    if (playImmediately) _viewModel.PlaySelected();
                }
                else if (global::System.IO.Directory.Exists(path))
                {
                    var existingCount = _viewModel.Playlist.Count;
                    _viewModel.AddFolder(path);
                    if (playImmediately && _viewModel.Playlist.Count > existingCount && _viewModel.CurrentTrack is null)
                        _viewModel.PlayTrack(_viewModel.Playlist[existingCount]);
                }
                else
                {
                    var existingCount = _viewModel.Playlist.Count;
                    _viewModel.AddFiles([path]);
                    if (playImmediately && _viewModel.Playlist.Count > existingCount && _viewModel.CurrentTrack is null)
                        _viewModel.PlayTrack(_viewModel.Playlist.Last());
                }
            }
            catch (Exception ex) { _logger.Error($"Unable to add startup media '{path}'.", ex); }
        }
        UpdateMediaSurface();
        Activate();
    }

    private void OpenMediaFiles()
    {
        var mediaFilesLabel = LanguageService.Text("Dialog_MediaFiles");
        var allFilesLabel = LanguageService.Text("Dialog_AllFiles");
        var dialog = new OpenFileDialog
        {
            Title = LanguageService.Text("Dialog_OpenMedia"),
            Multiselect = true,
            Filter = $"{mediaFilesLabel}|*.mp3;*.flac;*.wav;*.aac;*.m4a;*.ogg;*.opus;*.wma;*.aiff;*.aif;*.mid;*.midi;*.mp4;*.mkv;*.avi;*.mov;*.wmv;*.webm;*.flv;*.mpeg;*.mpg;*.ts;*.m4v|{allFilesLabel}|*.*"
        };
        if (dialog.ShowDialog(this) == true)
        {
            var oldCount = _viewModel.Playlist.Count;
            _viewModel.AddFiles(dialog.FileNames);
            if (_viewModel.CurrentTrack is null && _viewModel.Playlist.Count > oldCount) _viewModel.PlayTrack(_viewModel.Playlist[oldCount]);
            UpdateMediaSurface();
        }
    }

    private void OpenMediaFolder()
    {
        var dialog = new OpenFolderDialog { Title = LanguageService.Text("Dialog_AddFolder"), Multiselect = false };
        if (dialog.ShowDialog(this) == true) _viewModel.AddFolder(dialog.FolderName);
    }

    private void OpenPlaylist()
    {
        var playlistsLabel = LanguageService.Text("Dialog_Playlists");
        var allFilesLabel = LanguageService.Text("Dialog_AllFiles");
        var dialog = new OpenFileDialog { Title = LanguageService.Text("Dialog_OpenPlaylist"), Filter = $"{playlistsLabel}|*.m3u;*.m3u8;*.pls|{allFilesLabel}|*.*" };
        if (dialog.ShowDialog(this) == true)
        {
            try { _viewModel.LoadPlaylist(dialog.FileName); UpdateMediaSurface(); }
            catch (Exception ex) { _logger.Error("Could not load playlist.", ex); ShowError(LanguageService.Text("Message_PlaylistOpenFailed")); }
        }
    }

    private void SavePlaylist()
    {
        var dialog = new SaveFileDialog { Title = LanguageService.Text("Dialog_SavePlaylist"), Filter = "M3U playlist|*.m3u|M3U8 playlist|*.m3u8|PLS playlist|*.pls", DefaultExt = ".m3u", FileName = "My Playlist.m3u" };
        if (dialog.ShowDialog(this) == true)
        {
            try { _viewModel.SavePlaylist(dialog.FileName); }
            catch (Exception ex) { _logger.Error("Could not save playlist.", ex); ShowError(LanguageService.Text("Message_PlaylistSaveFailed")); }
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            var before = _viewModel.Playlist.Count;
            foreach (var path in files)
            {
                if (global::System.IO.Directory.Exists(path)) _viewModel.AddFolder(path);
                else _viewModel.AddFiles([path]);
            }
            if (_viewModel.CurrentTrack is null && _viewModel.Playlist.Count > before)
                _viewModel.PlayTrack(_viewModel.Playlist[before]);
            UpdateMediaSurface();
        }
    }

    private void Window_DragOver(object sender, DragEventArgs e) => e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;

    private void PlaylistList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (PlaylistList.SelectedItem is TrackItem) _viewModel.PlaySelected();
        UpdateMediaSurface();
    }

    private void OpenFiles_Click(object sender, RoutedEventArgs e) => OpenMediaFiles();
    private void OpenFolder_Click(object sender, RoutedEventArgs e) => OpenMediaFolder();
    private void OpenUrl_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenUrlWindow { Owner = this };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.MediaUrl)) return;
        var previousCount = _viewModel.Playlist.Count;
        _viewModel.AddFiles([dialog.MediaUrl]);
        if (_viewModel.CurrentTrack is null && _viewModel.Playlist.Count > previousCount)
            _viewModel.PlayTrack(_viewModel.Playlist[previousCount]);
        UpdateMediaSurface();
    }
    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        var maximize = WindowState != WindowState.Maximized;
        _windowStates.SetMaximized(maximize);
        MaximizeButton.Content = maximize ? "❐" : "□";
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Fullscreen_Click(object sender, RoutedEventArgs e) => ToggleFullscreen();

    private void MediaTools_Click(object sender, RoutedEventArgs e)
    {
        if (!_playbackCoreReady) return;
        try
        {
            var tools = new MediaToolsWindow(_engine, _logger.Error) { Owner = this };
            tools.ShowDialog();
        }
        catch (Exception ex)
        {
            _logger.Error("Could not open Media Tools.", ex);
            ShowError("Media Tools could not be opened. Check the log file for details.");
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        if (!_playbackCoreReady) return;
        try
        {
            var settings = new SettingsWindow(_settings) { Owner = this };
            if (settings.ShowDialog() == true)
            {
                _viewModel.IsPlaylistVisible = _settings.ShowPlaylist;
                _viewModel.AutoPlayNext = _settings.AutoPlayNext;
                UpdatePlaylistVisibility();
                _viewModel.PlaybackRate = (float)_settings.DefaultPlaybackRate;
                ThemeService.Apply(_settings.Theme);
                LanguageService.Apply(_settings.Language);
                ApplyLanguageDirection();
                _viewModel.RefreshLocalizedLabels();
                _logger.Info("Settings saved.");
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Could not open or apply Settings.", ex);
            ShowError("Settings could not be opened or applied. Your playback session is still running.");
        }
    }

    private void MiniPlayer_Click(object sender, RoutedEventArgs e)
    {
        if (!_playbackCoreReady) return;
        if (!_windowStates.IsMiniPlayer && !_viewModel.IsAudioMode)
        {
            _viewModel.SetLocalizedStatus("Status_MiniAudioOnly");
            return;
        }
        _windowStates.ToggleMiniPlayer();
        _isMiniLayout = _windowStates.IsMiniPlayer;
        ApplyWindowModeUi();
    }

    private void Mute_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.IsMuted = !_viewModel.IsMuted;
        MuteButton.Content = _viewModel.IsMuted ? "×))" : "◖))";
    }

    private void ToggleFullscreen()
    {
        try
        {
            _windowStates.ToggleFullscreen();
            if (_playbackCoreReady) ApplyWindowModeUi();
            else ApplyStartupWindowModeUi();
            if (_windowStates.IsFullscreen) ShowFullscreenControls();
            else RestoreVisibleTransportBar();
        }
        catch (Exception ex)
        {
            _logger.Error("Fullscreen transition failed.", ex);
            ShowError(LanguageService.Text("Message_FullscreenFailed"));
        }
    }

    private void RestoreVisibleTransportBar()
    {
        _fullscreenControlsTimer.Stop();
        TransportRow.Height = new GridLength(104);
        TransportBar.Opacity = 1;
        TransportBar.IsHitTestVisible = true;
        Cursor = Cursors.Arrow;
    }

    private void MainWindow_Activated(object? sender, EventArgs e)
    {
        if (_windowStates.IsFullscreen)
            Dispatcher.BeginInvoke(() => { if (_windowStates.IsFullscreen && IsActive) Topmost = true; }, DispatcherPriority.Background);
    }

    private void MainWindow_Deactivated(object? sender, EventArgs e)
    {
        if (_windowStates.IsFullscreen) Topmost = false;
    }


    private void ApplyWindowModeUi()
    {
        var fullscreen = _windowStates.IsFullscreen;
        HeaderBar.Visibility = fullscreen ? Visibility.Collapsed : Visibility.Visible;
        HeaderRow.Height = fullscreen ? new GridLength(0) : new GridLength(68);
        NavigationRail.Visibility = fullscreen ? Visibility.Collapsed : Visibility.Visible;
        NavigationColumn.Width = fullscreen ? new GridLength(0) : new GridLength(78);
        ShellBorder.BorderThickness = fullscreen ? new Thickness(0) : new Thickness(1);
        ShellBorder.CornerRadius = fullscreen ? new CornerRadius(0) : new CornerRadius(16);
        FullscreenHint.Visibility = fullscreen && _viewModel.CurrentTrack is null ? Visibility.Visible : Visibility.Collapsed;
        if (_isMiniLayout && !fullscreen)
        {
            NavigationColumn.Width = new GridLength(0);
            PlaylistColumn.Width = new GridLength(0);
            NavigationRail.Visibility = Visibility.Collapsed;
            // Hiding, rather than removing, the HwndHost keeps the same LibVLC output host alive.
            VideoSurface.Visibility = Visibility.Hidden;
            AudioCanvas.Visibility = Visibility.Visible;
            NoMediaPlaceholder.Visibility = Visibility.Collapsed;
            TransportBar.Visibility = Visibility.Visible;
            HeaderBar.Visibility = Visibility.Visible;
            HeaderRow.Height = new GridLength(68);
            TransportRow.Height = new GridLength(104);
        }
        else
        {
            NavigationRail.Visibility = fullscreen ? Visibility.Collapsed : Visibility.Visible;
            UpdatePlaylistVisibility();
            UpdateMediaSurface();
            TransportRow.Height = new GridLength(104);
        }
        MaximizeButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";
    }

    private void ApplyLanguageDirection()
    {
        FlowDirection = FlowDirection.LeftToRight;
        HeaderBar.FlowDirection = FlowDirection.LeftToRight;
        Workspace.FlowDirection = FlowDirection.LeftToRight;
        MediaRegion.FlowDirection = FlowDirection.LeftToRight;
        NavigationRail.FlowDirection = FlowDirection.LeftToRight;
        PlaylistPanel.FlowDirection = FlowDirection.LeftToRight;
        TransportBar.FlowDirection = FlowDirection.LeftToRight;
        FontFamily = new FontFamily("Segoe UI");
    }

    private void UpdateMediaSurface()
    {
        if (!_playbackCoreReady || _isMiniLayout) return;
        var hasTrack = _viewModel.CurrentTrack is not null;
        var audio = _viewModel.IsAudioMode;
        // Keep the one VideoView hosted and alive, but hide its child HWND for WPF audio/empty overlays.
        VideoSurface.Visibility = hasTrack && !audio ? Visibility.Visible : Visibility.Hidden;
        AudioCanvas.Visibility = hasTrack && audio ? Visibility.Visible : Visibility.Collapsed;
        NoMediaPlaceholder.Visibility = hasTrack ? Visibility.Collapsed : Visibility.Visible;
        FullscreenHint.Visibility = _windowStates.IsFullscreen && !hasTrack ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdatePlaylistVisibility()
    {
        if (!_playbackCoreReady || _isMiniLayout) return;
        PlaylistColumn.Width = _windowStates.IsFullscreen || !_viewModel.IsPlaylistVisible
            ? new GridLength(0)
            : new GridLength(340);
    }

    private void MediaRegion_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) ToggleFullscreen();
    }

    private void RootGrid_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_windowStates.IsFullscreen) ShowFullscreenControls();
    }

    private void ShowFullscreenControls()
    {
        if (!_windowStates.IsFullscreen) return;
        TransportRow.Height = new GridLength(104);
        TransportBar.Opacity = 1;
        TransportBar.IsHitTestVisible = true;
        Cursor = Cursors.Arrow;
        _lastFullscreenPointerMoveUtc = DateTime.UtcNow;
        if (GetCursorPos(out var point)) _lastFullscreenPointer = point;
        if (!_fullscreenControlsTimer.IsEnabled) _fullscreenControlsTimer.Start();
    }

    private void FullscreenControlsTimer_Tick(object? sender, EventArgs e)
    {
        if (!_windowStates.IsFullscreen) { _fullscreenControlsTimer.Stop(); return; }
        if (GetCursorPos(out var point) && (point.X != _lastFullscreenPointer.X || point.Y != _lastFullscreenPointer.Y))
        {
            _lastFullscreenPointer = point;
            _lastFullscreenPointerMoveUtc = DateTime.UtcNow;
            if (IsPointInsideWindow(point))
            {
                TransportRow.Height = new GridLength(104);
                TransportBar.Opacity = 1;
                TransportBar.IsHitTestVisible = true;
                Cursor = Cursors.Arrow;
            }
        }
        var idleSeconds = (DateTime.UtcNow - _lastFullscreenPointerMoveUtc).TotalSeconds;
        if (idleSeconds >= Math.Clamp(_settings.FullscreenControlsHideSeconds, 1, 12))
        {
            TransportBar.Opacity = 0;
            TransportBar.IsHitTestVisible = false;
            TransportRow.Height = new GridLength(0);
            Cursor = Cursors.None;
            // Keep the lightweight pointer poll running: VideoView is a native child HWND,
            // so WPF mouse events alone do not reliably observe movement over the video.
        }
    }

    private bool IsPointInsideWindow(NativePoint point)
    {
        var handle = new WindowInteropHelper(this).Handle;
        return GetWindowRect(handle, out var rect) && point.X >= rect.Left && point.X < rect.Right && point.Y >= rect.Top && point.Y < rect.Bottom;
    }

    private void SeekSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingSlider || _viewModel.DurationMilliseconds <= 0) return;
        if (SeekSlider.IsMouseCaptureWithin) _isSeekDragging = true;
        if (_isSeekDragging) return;
    }

    private void SeekSlider_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isSeekDragging = false;
        _viewModel.SeekTo((long)SeekSlider.Value);
    }

    private void SeekSlider_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Left or Key.Right or Key.Home or Key.End) _viewModel.SeekTo((long)SeekSlider.Value);
    }

    private void UpdateSeekSlider()
    {
        if (_isSeekDragging) return;
        _updatingSlider = true;
        SeekSlider.Maximum = Math.Max(1, _viewModel.DurationMilliseconds);
        SeekSlider.Value = Math.Clamp(_viewModel.PositionMilliseconds, 0, (long)SeekSlider.Maximum);
        _updatingSlider = false;
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.OriginalSource is TextBox || e.OriginalSource is PasswordBox) return;
        if (!_playbackCoreReady)
        {
            if (e.Key == Key.Escape && _windowStates.IsFullscreen)
            {
                ToggleFullscreen();
                e.Handled = true;
            }
            return;
        }
        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        if (ctrl)
        {
            if (e.Key == Key.O) { if (shift) OpenMediaFolder(); else OpenMediaFiles(); e.Handled = true; return; }
            if (e.Key == Key.L) { _viewModel.IsPlaylistVisible = !_viewModel.IsPlaylistVisible; UpdatePlaylistVisibility(); e.Handled = true; return; }
            if (e.Key == Key.Q) { Close(); e.Handled = true; return; }
            if (e.Key == Key.Up) { _viewModel.Volume = Math.Min(100, _viewModel.Volume + 5); e.Handled = true; return; }
            if (e.Key == Key.Down) { _viewModel.Volume = Math.Max(0, _viewModel.Volume - 5); e.Handled = true; return; }
        }
        switch (e.Key)
        {
            case Key.Space: _viewModel.TogglePlayPause(); e.Handled = true; break;
            case Key.F: ToggleFullscreen(); e.Handled = true; break;
            case Key.Escape when _windowStates.IsFullscreen: ToggleFullscreen(); e.Handled = true; break;
            case Key.Left: _viewModel.SeekTo(_viewModel.PositionMilliseconds - (shift ? 30_000 : 5_000)); e.Handled = true; break;
            case Key.Right: _viewModel.SeekTo(_viewModel.PositionMilliseconds + (shift ? 30_000 : 5_000)); e.Handled = true; break;
            case Key.M: _viewModel.IsMuted = !_viewModel.IsMuted; MuteButton.Content = _viewModel.IsMuted ? "×))" : "◖))"; e.Handled = true; break;
            case Key.N: _viewModel.PlayNext(); e.Handled = true; break;
            case Key.P: _viewModel.PlayPrevious(); e.Handled = true; break;
            case Key.S: _viewModel.Stop(); e.Handled = true; break;
        }
    }

    private void UpdatePlayPauseGlyph() => PlayPauseButton.Content = _viewModel.IsPlaying ? "Ⅱ" : "▶";

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!_playbackCoreReady || _closing) return;
        if (e.PropertyName is nameof(MainViewModel.PositionMilliseconds) or nameof(MainViewModel.DurationMilliseconds))
            UpdateSeekSlider();
        if (e.PropertyName is nameof(MainViewModel.IsPlaying)) UpdatePlayPauseGlyph();
        if (e.PropertyName is nameof(MainViewModel.IsMuted)) MuteButton.Content = _viewModel.IsMuted ? "×))" : "◖))";
        if (e.PropertyName is nameof(MainViewModel.CurrentTrack) or nameof(MainViewModel.IsAudioMode)) UpdateMediaSurface();
        if (e.PropertyName is nameof(MainViewModel.IsPlaylistVisible)) UpdatePlaylistVisibility();
    }

    private async Task RunFullscreenStressTestAsync()
    {
        await Task.Delay(1500);
        var logPath = global::System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "VeLoPlayer-Fullscreen-Test.log");
        var handle = new WindowInteropHelper(this).Handle;
        var videoHandle = _engine.VideoOutputHandle;
        var expectsVideo = _viewModel.CurrentTrack is not null && !_viewModel.CurrentTrack.IsAudio;
        var lines = new List<string> { $"Started: {DateTimeOffset.Now:O}", $"Main HWND: 0x{handle.ToInt64():X}", $"LibVLC video output HWND: 0x{videoHandle.ToInt64():X}", $"Video output expected: {expectsVideo}" };
        var passed = true;
        for (var i = 1; i <= 30; i++)
        {
            _windowStates.EnterFullscreen();
            ApplyWindowModeUi();
            await Task.Delay(180);
            var fullHandle = new WindowInteropHelper(this).Handle;
            var fullCount = WindowDiagnostics.CountVisibleTopLevelWindows(Environment.ProcessId);
            var fullVideoHandle = _engine.VideoOutputHandle;
            _windowStates.ExitFullscreen();
            ApplyWindowModeUi();
            await Task.Delay(180);
            var normalHandle = new WindowInteropHelper(this).Handle;
            var normalCount = WindowDiagnostics.CountVisibleTopLevelWindows(Environment.ProcessId);
            var normalVideoHandle = _engine.VideoOutputHandle;
            var processCount = Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName).Length;
            var videoHandleStable = videoHandle == fullVideoHandle && videoHandle == normalVideoHandle && (!expectsVideo || videoHandle != IntPtr.Zero);
            var singleProcess = processCount == 1;
            var ok = handle == fullHandle && handle == normalHandle && fullCount == 1 && normalCount == 1 && videoHandleStable && singleProcess;
            lines.Add($"Cycle {i:00}: {(ok ? "PASS" : "FAIL")} | fullscreen top-level={fullCount} | normal={normalCount} | processes={processCount} | main HWND stable={handle == fullHandle && handle == normalHandle} | video HWND stable={videoHandleStable}");
            if (!ok) passed = false;
        }
        lines.Add($"Result: {(passed ? "PASS" : "FAIL")}");
        global::System.IO.File.WriteAllLines(logPath, lines);
        _logger.Info($"Fullscreen stress test completed: {(passed ? "PASS" : "FAIL")}. Log: {logPath}");
        MessageBox.Show(this, $"30 fullscreen cycles: {(passed ? "PASS" : "FAIL")}\nMain/Video HWND and single-process checks: {(passed ? "stable" : "see log")}.\n\nLog: {logPath}\n\nThis checks handles, process count and visible top-level windows, not pixel duplication or audio output.", "VeLo Player test", MessageBoxButton.OK, passed ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void SaveSession()
    {
        if (!_playbackCoreReady) return;
        try
        {
            _settings.Volume = _viewModel.Volume;
            _settings.IsMuted = _viewModel.IsMuted;
            _settings.Shuffle = _viewModel.IsShuffle;
            _settings.RepeatMode = _viewModel.RepeatMode;
            _settings.ShowPlaylist = _viewModel.IsPlaylistVisible;
            _settings.LastPlaylist = _viewModel.Playlist.Select(t => t.Location).TakeLast(250).ToList();
            _settings.LastMedia = _viewModel.CurrentTrack?.Location;
            _settings.LastPositionMilliseconds = _viewModel.PositionMilliseconds;
            _settingsService.Save(_settings);
        }
        catch (Exception ex) { _logger.Error("Could not save application state.", ex); }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_closing) return;
        _closing = true;
        SaveSession();
        _ipcCancellation.Cancel();
        _fullscreenControlsTimer.Stop();
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            _viewModel.OpenFilesRequested -= OpenMediaFiles;
            _viewModel.OpenFolderRequested -= OpenMediaFolder;
            _viewModel.OpenPlaylistRequested -= OpenPlaylist;
            _viewModel.SavePlaylistRequested -= SavePlaylist;
            _viewModel.Dispose();
        }
        try { VideoSurface.MediaPlayer = null; } catch { }
        _engine?.Dispose();
        _ipcCancellation.Dispose();
        _logger.Info("VeLo Player process is closing.");
    }

    private static bool IsAvailableMediaLocation(string location)
    {
        if (string.IsNullOrWhiteSpace(location)) return false;
        if (Uri.TryCreate(location, UriKind.Absolute, out var uri) && !uri.IsFile) return true;
        return global::System.IO.File.Exists(location);
    }

    private void ShowError(string message) => MessageBox.Show(this, message, "VeLo Player", MessageBoxButton.OK, MessageBoxImage.Warning);
}
