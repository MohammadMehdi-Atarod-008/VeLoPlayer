# Windows acceptance test plan

**Status for this source delivery: NOT RUN.** The current authoring environment does not provide the Windows WPF build/runtime toolchain. Record actual Windows build, CPU/GPU, driver, display topology, startup time and package hash when executing this plan.

## Build and first launch

- [ ] Run `Build-Windows.cmd` from a clean extracted folder; confirm `dist\VeLoPlayer_Portable_x64.zip` is created.
- [ ] Install/run on Windows 10/11 x64 without a separate VLC installation.
- [ ] Confirm the first visible frame appears promptly, then the app enters fullscreen automatically.
- [ ] Confirm `Esc` exits to a normal window; `F` and double-click toggle fullscreen.
- [ ] Confirm the queue and navigation rail collapse in fullscreen and return after `Esc`.
- [ ] Confirm the interface is English-only, left-to-right and uses Segoe UI.
- [ ] Measure cold and warm startup time before/after this revision using the same machine and media settings.

## Automated fullscreen diagnostic

From the project root after a successful Windows build:

```powershell
.\scripts\Run-Fullscreen-Stress.ps1 -MediaFile "C:\Videos\sample.mp4"
```

Expected log: `%USERPROFILE%\Desktop\VeLoPlayer-Fullscreen-Test.log`.

The built-in test checks 30 fullscreen enter/exit cycles, stable main-window HWND, stable nonzero LibVLC video-output HWND when video is supplied, and one visible top-level application window before/after each transition. It does not perform screenshot/pixel analysis or WASAPI loopback capture.

## Playback cases

- [ ] MP3, FLAC, WAV, OGG, OPUS, AAC/M4A, WMA and AIFF.
- [ ] MP4, MKV, AVI, MOV, WMV, WebM, MPEG/TS and FLV.
- [ ] Play/pause/stop, seek, next/previous, rate, volume/mute.
- [ ] Repeat One, Repeat All, Shuffle, autoplay-next off/on.
- [ ] M3U, M3U8 and PLS import/export including relative file entries and URLs.
- [ ] Folder import and multi-file drag/drop; duplicate suppression and large batches.
- [ ] Open With/file association and forwarding to existing process.
- [ ] HTTP/HTTPS/HLS/RTSP/RTMP URL tests with known-good public or local streams.
- [ ] Embedded and external SRT/ASS/SSA/SUB/VTT subtitles; non-English UTF-8 rendering.
- [ ] Audio track selection, output-device selection, delay and equalizer.
- [ ] Aspect ratio, deinterlace, brightness, contrast, saturation and gamma.

## UI and stability cases

- [ ] Midnight Ember, Graphite Blue and Porcelain themes.
- [ ] Toggle playlist visibility repeatedly while media is playing.
- [ ] Add/remove/reorder/clear tracks; repeatedly load and save playlists.
- [ ] Import a folder with many files; verify the UI remains responsive and the 5,000-item safety cap is respected.
- [ ] Double-click tracks rapidly; skip next/previous repeatedly; toggle play/pause and stop.
- [ ] Close the player during media startup, active playback and playlist import; verify clean shutdown.
- [ ] Open/close Media Tools and Settings repeatedly.
- [ ] Change all equalizer presets repeatedly, including rapid consecutive changes; verify no native crash or audio interruption.
- [ ] Drag brightness/contrast/saturation/gamma and delay controls repeatedly; verify no unhandled UI exception.
- [ ] Alt+Tab, minimize/restore, sleep/wake and audio device removal while playing.
- [ ] Two monitors, DPI changes, hot-unplug and resolution changes.
- [ ] Verify Task Manager shows one VeLoPlayer process and only one visible top-level player window.
- [ ] Two-hour playback soak test; record CPU, RAM, GPU decode and private bytes.

## Results template

| Field | Result |
|---|---|
| Windows edition/build | Pending |
| CPU / RAM | Pending |
| GPU / driver | Pending |
| Display count / DPI | Pending |
| Cold startup time | NOT RUN |
| Warm startup time | NOT RUN |
| Build commit / SHA-256 | Pending |
| Automated 30-cycle result | NOT RUN |
| Visual single-frame confirmation | NOT RUN |
| Audio loopback confirmation | NOT RUN |
| Notes / defects | Pending |
