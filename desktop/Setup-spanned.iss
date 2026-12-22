[Setup]
AppId=ShieldVPN.Desktop
AppName=ShieldVPN
AppVersion=0.3.0
AppPublisher=ShieldVPN
AppPublisherURL=https://github.com/kw1zzd/ShieldVPN
DefaultDirName={localappdata}\Programs\ShieldVPN
DefaultGroupName=ShieldVPN
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
DisableWelcomePage=no
DisableDirPage=no
DisableProgramGroupPage=no
SetupIconFile=resources\bin\logo.ico
UninstallDisplayIcon={app}\ShieldVPN.exe
OutputDir=release\0.3.0\spanned
OutputBaseFilename=ShieldVPN-Setup
Compression=lzma2/fast
SolidCompression=yes
DiskSpanning=yes
DiskSliceSize=67000000
[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
[Tasks]
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "release\0.3.0\win-unpacked\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\ShieldVPN"; Filename: "{app}\ShieldVPN.exe"
Name: "{group}\{cm:UninstallProgram,ShieldVPN}"; Filename: "{uninstallexe}"
Name: "{userdesktop}\ShieldVPN"; Filename: "{app}\ShieldVPN.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\ShieldVPN.exe"; Description: "{cm:LaunchProgram,ShieldVPN}"; Flags: nowait postinstall skipifsilent
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "ShieldVPN"; Flags: uninsdeletevalue

