# VeLo Player — UI design system

## Visual direction: Midnight Ember

A new visual identity, distinct from the previous mint-green dark theme. Use deep carbon surfaces, restrained steel borders, warm amber primary actions, compact controls and clear spacing. The overall impression should be closer to a focused desktop media console than a general-purpose dashboard.

## Tokens

| Token | Value |
|---|---|
| Window background | `#0C0F14` |
| Surface | `#151A22` |
| Elevated surface | `#202734` |
| Media stage | `#080B10` |
| Primary text | `#F2F4F7` |
| Secondary text | `#97A2B1` |
| Accent | `#FFAD5C` |
| Accent hover | `#FFC27D` |
| Border | `#2B3442` |
| Selection | `#35291F` |
| Danger | `#E56D78` |

Alternative themes: Graphite Blue and Porcelain. Theme dictionaries must define all shared brush keys consumed by the XAML.

## Composition

- 68 px title/header row.
- 78 px left action rail in windowed mode.
- Flexible media stage.
- 340 px queue rail when visible.
- 104 px transport row with progress on the top line and controls below.
- Fullscreen removes the header, action rail and queue column without moving or recreating the video host.

## Typography and interaction

- Segoe UI throughout; English-only, left-to-right.
- 8 px spacing rhythm; compact button hit areas are at least 34 px high, primary actions 44–48 px.
- Keyboard focus receives a visible accent border. Hover and pressed states should be visually distinct.
- Playlist virtualization and batched updates are required for large folder imports.

## Engineering guardrails

Preserve one application process, one MainWindow, one LibVLC, one MediaPlayer and one VideoView. Never open a second video window for fullscreen. Initialize the media engine after the first window frame and dispose view-model event subscriptions before disposing LibVLC.
