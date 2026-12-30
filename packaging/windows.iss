#ifndef Version
#error Version required
#endif
[Setup]
AppId=PhobosRGB.Mars
AppName=Phobos RGB
AppVersion={#Version}
VersionInfoVersion={#Version}.0
AppPublisher=Phobos RGB
AppPublisherURL=https://github.com/dgpalmeida/phobos-rgb
AppUpdatesURL=https://github.com/dgpalmeida/phobos-rgb/releases/latest
DefaultDirName={localappdata}\Programs\Phobos RGB
DisableProgramGroupPage=yes
DisableDirPage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
AppMutex=Local\PhobosRGB.Desktop
CloseApplications=no
OutputDir=..\dist
OutputBaseFilename=Phobos-RGB-Setup-win-x64
SetupIconFile=..\src\Phobos.ico
UninstallDisplayIcon={app}\Phobos.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\out\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Phobos RGB"; Filename: "{app}\Phobos.exe"
Name: "{userdesktop}\Phobos RGB"; Filename: "{app}\Phobos.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "Phobos RGB"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\Phobos.exe"; Description: "{cm:LaunchProgram,Phobos RGB}"; Flags: nowait postinstall skipifsilent
