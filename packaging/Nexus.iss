#define MyAppName "Nexus"
#define MyAppVersion "0.1.0-alpha.1"
[Setup]
AppId={{1DCCAB49-D016-4874-A1B3-C8041B54E873}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Nexus
DefaultDirName={localappdata}\Programs\Nexus
DefaultGroupName=Nexus
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\release
OutputBaseFilename=Nexus-win-x64-setup
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\Nexus.App.exe
[Files]
Source: "..\artifacts\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\artifacts\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\Nexus"; Filename: "{app}\Nexus.App.exe"
[Run]
Filename: "{app}\Nexus.App.exe"; Description: "Iniciar o Nexus"; Flags: nowait postinstall skipifsilent unchecked
