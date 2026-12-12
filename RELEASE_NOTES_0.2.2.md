# VeLo Player 0.2.2 — Build correction

- Fixed the unterminated interpolated string in `Views/MediaToolsWindow.xaml.cs`.
- The user-facing error message now uses escaped newline sequences (`\n\n`) instead of raw line breaks inside a normal C# string literal.
- Updated project, assembly, installer, and About-screen version metadata to 0.2.2.

## Verification

- Confirmed the corrected C# line is a single valid source line.
- Confirmed project and XAML XML files parse successfully and the source ZIP passes archive integrity checks.
- A Windows/.NET 10 publish was not run in this environment; run `Build-Windows.cmd` on Windows to perform the actual WPF build and publish.
