[Setup]
AppId=ShieldVPN.Desktop
AppName=ShieldVPN
AppVersion=0.2.0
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
SetupIconFile=ShieldVPN.ico
UninstallDisplayIcon={app}\ShieldVPN.exe
OutputDir=out
OutputBaseFilename=ShieldVPN-Setup
Compression=lzma2/fast
SolidCompression=yes
[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
[Tasks]
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "out\ShieldVPN\ShieldVPN.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "out\ShieldVPN\sing-box.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "out\ShieldVPN\libcronet.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "out\ShieldVPN\zxing.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "out\ShieldVPN\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "out\ShieldVPN\ZXing-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "out\ShieldVPN\ShieldVPN-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{group}\ShieldVPN"; Filename: "{app}\ShieldVPN.exe"
Name: "{group}\{cm:UninstallProgram,ShieldVPN}"; Filename: "{uninstallexe}"
Name: "{userdesktop}\ShieldVPN"; Filename: "{app}\ShieldVPN.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\ShieldVPN.exe"; Description: "{cm:LaunchProgram,ShieldVPN}"; Flags: nowait postinstall skipifsilent
[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "ShieldVPN"; Flags: uninsdeletevalue
