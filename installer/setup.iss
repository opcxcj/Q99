#define MyAppName "Q99"
#ifndef MyAppVersion
  #define MyAppVersion "1.2.0"
#endif
#define MyAppExeName "Q99.exe"
#define PortableOut "..\dist\Q99-Portable-win-x64"

[Setup]
AppId={{9B7C2D11-4E5F-4A99-B990-Q99CLIENT001}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
OutputDir=..\dist
OutputBaseFilename=Q99-Setup-v{#MyAppVersion}-win-x64
SetupIconFile=..\src\Q99\Assets\q99.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#MyAppExeName}

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PortableOut}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PortableOut}\bin-cores\*"; DestDir: "{app}\bin-cores"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent runascurrentuser

[Code]
procedure KillQ99Cores();
var
  ResultCode: Integer;
begin
  Exec('taskkill.exe', '/F /IM Q99.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Exec('taskkill.exe', '/F /IM sing-box.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Exec('taskkill.exe', '/F /IM aether.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Exec('taskkill.exe', '/F /IM psiphon-tunnel-core.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Exec('taskkill.exe', '/F /IM tor.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Exec('taskkill.exe', '/F /IM lyrebird.exe /T', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

function InitializeSetup(): Boolean;
begin
  KillQ99Cores();
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then
  begin
    KillQ99Cores();
    Exec('netsh.exe', 'advfirewall firewall delete rule name="Q99_LeakGuard_DNS_UDP"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Exec('netsh.exe', 'advfirewall firewall delete rule name="Q99_LeakGuard_DNS_TCP"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  end;
end;
