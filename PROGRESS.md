# VeLo Player progress

Last updated: 2026-12-11

Source revision: **0.2.2** (stability correction)

## Included in this source package

- WPF / C# project targeting `net10.0-windows10.0.17763.0`, x64.
- Pinned LibVLCSharp.WPF 3.10.2 and VideoLAN.LibVLC.Windows 3.0.24.
- English-only interface and left-to-right layout.
- New Midnight Ember design, with Graphite Blue and Porcelain alternatives.
- Updated amber VeLo Player logo and Windows icon.
- Compact action rail, full media stage, queue panel and redesigned transport controls.
- Fullscreen at first startup, using the existing MainWindow and same VideoView/MediaPlayer instance; the header, action rail and queue column collapse in fullscreen.
- Deferred native LibVLC initialization until after the first rendered frame; native initialization and MediaEngine construction run off the UI thread, then the existing VideoView is attached on the UI thread.
- Single-instance named mutex and named-pipe argument forwarding.
- Batched playlist collection updates, virtualized playlist view and 5,000-item safety cap.
- Time-changed notifications limited to five per second to avoid flooding the WPF dispatcher.
- View-model media-event handlers detached during shutdown.
- Equalizer presets now replace the native LibVLC equalizer before disposing the previous instance, avoiding a stale native pointer during repeated preset changes.
- Native playback notifications isolate UI-handler exceptions and log them instead of allowing an event callback exception to escape through LibVLC.
- Media Tools actions report managed operation errors rather than letting them bubble into the WPF dispatcher.
- M3U/M3U8/PLS, file/folder/URL/drag-and-drop opening, playback settings, themes, logging and session restore.
- PowerShell build script, `Build-Windows.cmd`, self-contained Windows x64 publish and portable ZIP creation; optional Inno Setup installer.

## Not verified / not complete

- Windows `dotnet publish` from this exact archive; the authoring environment does not provide the Windows WPF build/runtime toolchain.
- Real startup-time comparison on the target PC.
- Real MP3/MP4 playback and audio/video synchronization after this UI revision.
- 30-cycle fullscreen stress test on Windows hardware.
- Multi-monitor DPI changes, hot-unplug, Alt+Tab and minimize/restore while media is playing.
- Long-duration memory/CPU/GPU profiling and codec matrix acceptance.

## Release status

**Source prepared; Windows compile and runtime acceptance are still required.** The previous tested playback architecture was preserved by design, but the new source must pass the Windows test plan before it can be considered stable.
