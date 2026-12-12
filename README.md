# VeLo Player

A Windows x64 WPF media player built with C# / .NET 10, LibVLCSharp.WPF and the native VideoLAN LibVLC Windows runtime.

## Quick start on Windows

1. Install the .NET 10 SDK.
2. Extract the complete source archive into a new folder.
3. Run `Build-Windows.cmd`.
4. After a successful publish, use `dist\VeLoPlayer_Portable_x64.zip`. Install Inno Setup 6 to also create `dist\VeLoPlayer_Setup.exe`.

See `BUILDING_FA.md` for build steps and `docs/TEST_PLAN.md` for the Windows acceptance checklist.

## Current design

- English-only interface, left-to-right layout and Segoe UI typography.
- New **Midnight Ember** visual system: carbon-black surfaces, warm amber accent, a compact left action rail, a focused media stage and a separate queue panel.
- Optional **Graphite Blue** and **Porcelain** themes.
- Opens in fullscreen by default; `Esc` exits and `F` toggles fullscreen.
- The first window frame is rendered before native LibVLC initialization begins in the background, reducing perceived launch delay.
- The logo and Windows application icon use the amber identity of the new theme.

## Playback and window invariants

- One application process owns a named mutex; later launches forward media paths through a current-user-only named pipe.
- One `MainWindow` owns one `MediaPlayer` and one WPF `VideoView`.
- Fullscreen and Mini Player are state changes of that existing main window. In fullscreen, the header, action rail and queue column collapse so the media stage fills the available width. The fullscreen manager resizes the same HWND; it does not create another video window or player.
- The media engine remains LibVLC / LibVLCSharp; the playback host is not replaced during the visual redesign.
- Playlist bulk updates are batched, the UI list is virtualized, time notifications are rate-limited, and view-model event handlers are detached on close.
- Repeated equalizer preset changes safely replace the active native equalizer before releasing the previous instance; Media Tools catches and reports recoverable engine-operation errors.
- Session restore stores only the most recent 250 playlist entries to keep startup configuration bounded; the live playlist accepts up to 5,000 entries.

## Technology

- .NET 10 Windows Desktop / WPF
- LibVLCSharp.WPF 3.10.2
- VideoLAN.LibVLC.Windows 3.0.24
- Self-contained `win-x64` publish

## Release note

This is a development source package. Static project/resource checks can be performed here, but a Windows build, real media playback, startup-time measurement and repeated fullscreen acceptance tests must still be run on Windows 10/11 before calling it a verified release. See `PROGRESS.md` and `docs/TEST_PLAN.md`.
