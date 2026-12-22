[Setup]
AppId=Openstring.KoreLive
AppName=Kore Live
AppVersion={#AppVersion}
AppVerName=Kore Live {#AppVersion}
VersionInfoVersion={#AppFileVersion}
AppPublisher=Kore Live
DefaultDirName={autopf}\Kore Live
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#OutputDir}
OutputBaseFilename=KoreLive-Windows-x64-Setup
SetupIconFile=Separatit\Assets\Kore.ico
UninstallDisplayIcon={app}\Kore Live.exe
UninstallDisplayName=Kore Live
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#StageDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#VbCableDir}\*"; DestDir: "{tmp}\VBCABLE"; Flags: deleteafterinstall recursesubdirs createallsubdirs

[InstallDelete]
Type: files; Name: "{autoprograms}\Separatit.lnk"
Type: files; Name: "{userprograms}\Separatit.lnk"
Type: files; Name: "{autodesktop}\Separatit.lnk"
Type: files; Name: "{app}\Separatit.exe"
Type: files; Name: "{app}\Separatit.dll"
Type: files; Name: "{app}\Separatit.pdb"
Type: files; Name: "{app}\Separatit.deps.json"
Type: files; Name: "{app}\Separatit.runtimeconfig.json"

[Icons]
Name: "{autoprograms}\Kore Live"; Filename: "{app}\Kore Live.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Kore Live"; Filename: "{app}\Kore Live.exe"; WorkingDir: "{app}"; Check: WantDesktopIcon

[Run]
Filename: "{tmp}\VBCABLE\VBCABLE_Setup_x64.exe"; Parameters: "-i -h"; StatusMsg: "正在安装虚拟声卡（VB-CABLE）..."; Flags: waituntilterminated runhidden; Check: NeedDriver
Filename: "{app}\Kore Live.exe"; Description: "{cm:LaunchProgram,Kore Live}"; Flags: nowait postinstall skipifsilent

[Code]
var
  HadLegacyDesktopShortcut: Boolean;

function InitializeSetup: Boolean;
begin
  HadLegacyDesktopShortcut := FileExists(ExpandConstant('{autodesktop}\Separatit.lnk'));
  Result := True;
end;

function WantDesktopIcon: Boolean;
begin
  Result := WizardIsTaskSelected('desktopicon') or HadLegacyDesktopShortcut;
end;

function NeedDriver: Boolean;
begin
  Result := not RegKeyExists(HKLM, 'SYSTEM\CurrentControlSet\Services\VBAudioVACMME');
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpFinished then
  begin
    WizardForm.FinishedLabel.Caption := 'Kore Live and its virtual audio driver are installed. Restart Windows so the driver becomes active, then open Kore Live from the Start menu.' + #13#10#13#10 + 'Kore Live 和虚拟声卡已安装完成。请重启 Windows 让虚拟声卡生效，然后从开始菜单打开 Kore Live。';
  end;
end;
