#define MyAppName "VeLo Player"
#define MyAppVersion "0.2.2"
#define MyAppPublisher "VeLo Player Project"
#define MyAppExeName "VeLoPlayer.exe"

[Setup]
AppId={{0D8D91D6-6E2D-4C5B-AE84-900D71DCA001}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\VeLo Player
DefaultGroupName=VeLo Player
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\dist
OutputBaseFilename=VeLoPlayer_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupIconFile=..\src\VeLoPlayer\Assets\VeLoPlayer.ico
PrivilegesRequired=admin
DisableProgramGroupPage=yes

[Tasks]
Name: "fileassoc"; Description: "Register VeLo Player for common audio and video formats"; GroupDescription: "Optional Windows integration:"; Flags: unchecked
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"; Flags: unchecked

[Files]
Source: "..\dist\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\VeLo Player"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\VeLo Player"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKCR; Subkey: "VeLoPlayer.Media"; ValueType: string; ValueName: ""; ValueData: "VeLo Player Media"; Flags: uninsdeletekey; Tasks: fileassoc
Root: HKCR; Subkey: "VeLoPlayer.Media\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\{#MyAppExeName},0"; Tasks: fileassoc
Root: HKCR; Subkey: "VeLoPlayer.Media\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" "%1""; Tasks: fileassoc
Root: HKCR; Subkey: ".mp3"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".flac"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".aac"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".aiff"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".aif"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".wma"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".flv"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".mpeg"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".mpg"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".ts"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".m4v"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".wav"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".ogg"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".opus"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".m4a"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".mp4"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".mkv"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".avi"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".mov"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".wmv"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".webm"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".m3u"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".m3u8"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc
Root: HKCR; Subkey: ".pls"; ValueType: string; ValueName: ""; ValueData: "VeLoPlayer.Media"; Flags: uninsdeletevalue; Tasks: fileassoc

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch VeLo Player"; Flags: postinstall nowait skipifsilent
