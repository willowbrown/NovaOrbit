; Inno Setup script for the Windows installer (NovaOrbit-Setup.exe).
; Build:  iscc installer\NovaOrbit.iss

#define AppVersion "1.0.0"

[Setup]
AppId={{51F12F80-E4FC-40FD-AF07-70BECC3DE6E0}
AppName=Nova Orbit
AppVersion={#AppVersion}
AppPublisher=WilBrown Creative
AppPublisherURL=https://wilbrown.net/novaorbit/
AppSupportURL=https://github.com/willowbrown/NovaOrbit/issues
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\NovaOrbit
DefaultGroupName=Nova Orbit
SetupIconFile=icon.ico
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\Builds\Release
OutputBaseFilename=NovaOrbit-Setup
UninstallDisplayIcon={app}\NovaOrbit.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "..\Builds\NovaOrbit\*"; DestDir: "{app}"; Excludes: "*_DoNotShip,*_BackUpThisFolder_ButDontShipItWithYourGame,UnityCrashHandler64.exe"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Shortcuts start the game through cmd: a game started straight from a .lnk can freeze during start-up.
Name: "{autoprograms}\Nova Orbit"; Filename: "{sys}\cmd.exe"; Parameters: "/c start """" ""{app}\NovaOrbit.exe"""; WorkingDir: "{app}"; IconFilename: "{app}\NovaOrbit.exe"; Flags: runminimized
Name: "{autodesktop}\Nova Orbit"; Filename: "{sys}\cmd.exe"; Parameters: "/c start """" ""{app}\NovaOrbit.exe"""; WorkingDir: "{app}"; IconFilename: "{app}\NovaOrbit.exe"; Flags: runminimized; Tasks: desktopicon

[Run]
Filename: "{app}\NovaOrbit.exe"; Description: "Start Nova Orbit"; Flags: nowait postinstall skipifsilent
