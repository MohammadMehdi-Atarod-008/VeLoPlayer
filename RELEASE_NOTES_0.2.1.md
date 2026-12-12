# VeLo Player 0.2.1 — Stability correction

## Changes

- Fixed equalizer preset replacement order. The new LibVLC equalizer is installed before the previous native equalizer object is released.
- Protected the LibVLC-to-UI playback notification bridge so a managed exception in a notification handler is logged rather than escaping through a native playback callback.
- Kept a strong reference to the newly selected Media object before applying optional playback rate settings; previous Media disposal failures are logged without interrupting playback startup.
- Added guarded Media Tools operations and error reporting for equalizer, audio/subtitle track, playback speed, audio device, video adjustment and delay controls.
- Kept the English-only Midnight Ember interface, default fullscreen launch, and the single MainWindow / single VideoView / single MediaPlayer architecture.

## Verification status

- XAML and project XML parsing: passed.
- XAML event-handler reference checks: passed.
- Dynamic resource key reference checks: passed.
- ZIP archive integrity: checked when the release archive is generated.
- Windows .NET publish, real MP3/MP4 playback, and repeated-click / fullscreen stress tests: not run in this authoring environment. Run `Build-Windows.cmd` and follow `docs/TEST_PLAN.md` on Windows before treating this as a verified release.
