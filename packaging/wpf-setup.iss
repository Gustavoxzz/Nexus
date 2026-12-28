#ifndef ProductVersion
#define ProductVersion "1.3.0"
#endif
#ifndef Payload
#define Payload "wpf-win-x64"
#endif
[Setup]
AppId=Nexus.Windows.x64
AppName=Nexus
AppVersion={#ProductVersion}
AppVerName=Nexus {#ProductVersion} (Windows x64)
AppPublisher=Nexus
DefaultDirName=C:\Nexus
DisableDirPage=no
DirExistsWarning=no
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
MinVersion=10.0.17763
SetupIconFile=..\src\Nexus.Wpf\Nexus.ico
UninstallDisplayIcon={app}\Nexus.exe
OutputDir=..\artifacts\setup
OutputBaseFilename=Nexus-Setup-{#ProductVersion}-x64
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
CloseApplications=no
RestartApplications=no
AppMutex=Local\Nexus.Wpf.SingleInstance
AllowCancelDuringInstall=yes
[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
[Messages]
SelectDirDesc=Use C:\Nexus ou a pasta Nexus em Arquivos de Programas.
ConfirmUninstall=Desinstalar o %1? As preferências e o histórico serão preservados. Alterações feitas anteriormente no Windows não serão revertidas.
[Files]
Source: "..\artifacts\InstallGuard.exe"; Flags: dontcopy
Source: "..\artifacts\{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{commondesktop}\Nexus"; Filename: "{app}\Nexus.exe"; WorkingDir: "{app}"
Name: "{commonprograms}\Nexus"; Filename: "{app}\Nexus.exe"; WorkingDir: "{app}"
[UninstallDelete]
Type: dirifempty; Name: "{app}"
[Run]
Filename: "{app}\Nexus.exe"; Description: "Abrir Nexus"; Flags: nowait postinstall skipifsilent unchecked runasoriginaluser; Check: not ReopenNexus
Filename: "{app}\Nexus.exe"; Flags: nowait skipifsilent runasoriginaluser; Check: ReopenNexus
[Code]
function ReopenNexus: Boolean;
begin
  Result := ExpandConstant('{param:NEXUSREOPEN|0}') = '1';
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var Code: Integer;
begin
  Result := 'Pasta não autorizada ou permissões inseguras. Use C:\Nexus ou ' +
    ExpandConstant('{pf64}\Nexus') + '. Preserve uma instalação portátil em outra pasta.';
  if (CompareText(WizardDirValue, 'C:\Nexus') <> 0) and
     (CompareText(WizardDirValue, ExpandConstant('{pf64}\Nexus')) <> 0) then exit;
  ExtractTemporaryFile('InstallGuard.exe');
  if Exec(ExpandConstant('{tmp}\InstallGuard.exe'), '"' + WizardDirValue + '"',
     ExpandConstant('{tmp}'), SW_HIDE, ewWaitUntilTerminated, Code) then
    if Code = 0 then Result := '' else Log('ACL guard ' + IntToStr(Code));
end;
