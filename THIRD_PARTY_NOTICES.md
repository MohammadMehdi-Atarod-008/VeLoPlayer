# Third-party notices

## VeLoCity-Skin-for-VLC design reference

- Project: https://github.com/dmtiir/VeLoCity-Skin-for-VLC
- Original author: **dmtiir**
- Copyright: **Copyright (c) 2022 dmtiir**
- License: MIT; the corresponding license text is preserved at `licenses/VeLoCity-MIT-LICENSE.txt`.
- Use in this project: VeLo Player re-implements a compact, playlist-oriented visual direction as native WPF resource dictionaries and layouts. No VLT package, original bitmap, SVG, logo or source code from the upstream repository is bundled in this source tree.

If upstream VLT resources, artwork or source fragments are imported later, preserve their notices and update this file to identify the exact files and changes.

## LibVLCSharp

- NuGet package: `LibVLCSharp.WPF` **3.10.2** (the WPF binding and managed LibVLCSharp API).
- License family: LGPL 2.1 or later as published by the package project.
- Project: https://github.com/videolan/libvlcsharp

## LibVLC native Windows runtime

- NuGet package: `VideoLAN.LibVLC.Windows` **3.0.24**.
- License: LGPL 2.1 or later for LibVLC; the package may contain additional components with their own notices.
- Project: https://www.videolan.org/vlc/libvlc.html

The application dynamically links to the LibVLC runtime and does not bundle a separately installed VLC desktop application. Before redistributing binaries, include the exact license, copyright and notice files from the restored NuGet packages and review the obligations for the selected LibVLC build and its included plugins/codecs. Package metadata and notices can change between package versions; the versions used here are explicitly pinned in `src/VeLoPlayer/VeLoPlayer.csproj`.

## Windows and .NET

The app targets the .NET 10 Windows Desktop framework and WPF. .NET runtime components are Microsoft software and are distributed through the self-contained .NET publish output. Review Microsoft's redistribution terms for the selected SDK/runtime version.
