# Architecture

## Process and window ownership

`App` owns a named mutex. The first process creates one `MainWindow`; later processes connect to the first process through a current-user-only named pipe and forward command-line media paths. Later processes then exit.

`MainWindow` owns one `MediaEngine`, one `MainViewModel`, one `WindowStateManager` and one `PlaylistService`. `MediaEngine` owns exactly one `LibVLC` object and one `MediaPlayer` object. The WPF `VideoView` is declared once in `MainWindow.xaml` and attached once to that player.

## Fullscreen transition

The application does not use `MediaPlayer.Fullscreen` for the embedded WPF child video surface. Instead `WindowStateManager`:

1. Captures the existing main-window HWND and its native rectangle/state.
2. Updates the style/chrome/resize settings of that same `Window`.
3. Uses `MonitorFromWindow` and `GetMonitorInfo` to choose the monitor currently containing the main window.
4. Uses `SetWindowPos` on the same HWND to fill that monitor.
5. Restores the stored geometry/state on exit, clamping the window into a surviving monitor if the display layout changed.

The `VideoView`, `MediaPlayer`, current `Media`, playlist and playback clock are not intentionally recreated during this transition. The code includes a rollback path if entering fullscreen fails.

The HWND-preservation claim is a design invariant in the code, not a verified Windows test result. Window-style changes, monitor/DPI transitions and LibVLC rendering must be tested on actual Windows 10/11 hardware.

## Mini Player and audio surface

Mini Player changes the same `MainWindow` dimensions and WPF layout. It does not instantiate a new `Window` or player. For an audio item, the existing `VideoView` is set to `Visibility.Hidden`, not removed from the visual tree. This hides its Win32 child surface so it does not cover WPF audio controls; the player and host object remain alive.

## UI and engine boundary

Playback operations are exposed to the view model and media-tools dialog through `IMediaEngine` and engine-neutral DTOs. The concrete `MediaEngine` owns LibVLC and implements that contract. Playlist decisions and observable UI state are in `MainViewModel`. WPF code-behind creates the current backend and performs the one-time WPF `VideoView` attachment; a future backend replacement would replace this composition/host adapter without rewriting playlist and playback-state policy.

## Persistence

`SettingsService` stores the configuration as JSON under `%APPDATA%\VeLo Player\settings.json`. The current playlist, last media location and last playback position are saved when the main window closes. `AppLogger` writes a rolling-free diagnostic log under `%APPDATA%\VeLo Player\logs\veloplayer.log`.

## Native dependencies

`LibVLCSharp.WPF` provides the WPF host and managed API. `VideoLAN.LibVLC.Windows` supplies the Windows x64 native LibVLC runtime and plugins through its NuGet package build assets. The project is published self-contained for `win-x64`; it does not depend on a global VLC installation.
