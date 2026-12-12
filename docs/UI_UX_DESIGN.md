# VeLo Player — UI/UX handoff

## Design direction

A distinctly different desktop media interface: **Midnight Ember**. The visual language uses carbon-black media surfaces, warm amber highlights, restrained borders, compact icon controls and typography based on Segoe UI. It deliberately avoids the earlier mint/green palette and large centered brand-card composition.

## Layout

- **Header:** compact brand identity, current media label and window/settings shortcuts.
- **Left action rail:** open file, add folder, open stream URL and queue visibility.
- **Media stage:** uninterrupted video canvas, separate audio artwork state and a focused empty state with a single primary Open media action.
- **Queue panel:** item count, add/open/save actions, virtualized track list and reorder/remove actions.
- **Transport rail:** seek position, elapsed/total time, track state, transport controls, volume, media tools, queue and fullscreen.
- **Fullscreen:** automatically entered on launch; header and left rail collapse, and the queue column is removed so the video stage uses the full width. The same MainWindow, VideoView and MediaPlayer remain in place. Transport controls retain the auto-hide behavior.

## Theme tokens

| Token | Midnight Ember | Graphite Blue | Porcelain |
|---|---|---|---|
| Window | `#0C0F14` | `#0B1420` | `#F1F3F6` |
| Surface | `#151A22` | `#121F2F` | `#FFFFFF` |
| Elevated | `#202734` | `#1D3047` | `#E7EBF1` |
| Primary text | `#F2F4F7` | `#F0F5FB` | `#1C2634` |
| Secondary | `#97A2B1` | `#9AAEC4` | `#687586` |
| Accent | `#FFAD5C` | `#83B9FF` | `#2D66C4` |

Controls use shared styles in `Themes/Controls.xaml`; spacing is based on 8-point increments with rounded 8–12 px surfaces.

## Language and direction

- The application interface ships in English only.
- All application windows use left-to-right layout and Segoe UI.
- Media file names, stream URLs and subtitle characters are kept unchanged. Non-English subtitle files should use UTF-8 encoding.

## Startup and stability

- The window is displayed and transitioned to fullscreen before native LibVLC initialization begins.
- Native core initialization and MediaEngine construction are deferred until after the first rendered frame and run on a worker thread; WPF VideoView attachment remains on the UI thread.
- Playlist bulk additions produce one collection reset instead of one UI notification per track. The ListView uses recycling virtualization.
- Position events are rate-limited and model event handlers are unsubscribed during shutdown.

## Regression constraints

Do not replace the LibVLC engine, move `VideoView` into another window, create a second playback window, or change the single-instance IPC flow. The fullscreen stress script remains the regression check for stable MainWindow and video-output handles.
