; Built only from the self-contained publication directory by build/release.ps1.
#ifndef BuildVersion
  #error BuildVersion is required
#endif
#ifndef PublishDir
  #error PublishDir is required
#endif
#ifndef ReleaseDir
  #error ReleaseDir is required
#endif
#define AppName "TypeLingo"
#define AppGuid "{F8E721C6-B0F2-4A77-99FF-0A4C261D584E}"
[Setup]
AppId={{F8E721C6-B0F2-4A77-99FF-0A4C261D584E}
AppName={#AppName}
AppVersion={#BuildVersion}
AppVerName={#AppName} {#BuildVersion}
AppPublisher=Nima Zare
AppPublisherURL=https://nimazare.ir/
AppSupportURL=https://nimazare.ir/
DefaultDirName={localappdata}\Programs\TypeLingo
DefaultGroupName=TypeLingo
DisableProgramGroupPage=yes
UsePreviousAppDir=yes
UsePreviousTasks=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.19044
SetupMutex=Local\TypeLingo.Setup
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\TypeLingo.exe
SetupIconFile=..\src\TypeLingo.App\TypeLingo.ico
LicenseFile=..\LICENSE
WizardStyle=modern
WizardImageFile=wizard-large.bmp
WizardSmallImageFile=wizard-small.bmp
OutputDir={#ReleaseDir}
OutputBaseFilename=TypeLingo-{#BuildVersion}-Setup-x64
Compression=lzma2/normal
SolidCompression=yes
VersionInfoVersion={#BuildVersion}.0
VersionInfoCompany=Nima Zare
VersionInfoDescription=TypeLingo Setup
VersionInfoCopyright=Copyright Nima Zare
Uninstallable=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked
Name: "startup"; Description: "Start TypeLingo with Windows (translation stays at your own setting)"; GroupDescription: "Optional:"; Flags: unchecked; Check: FreshInstall

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\TypeLingo"; Filename: "{app}\TypeLingo.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\TypeLingo"; Filename: "{app}\TypeLingo.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\TypeLingo.exe"; Description: "Launch TypeLingo"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent unchecked

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  ProductKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{F8E721C6-B0F2-4A77-99FF-0A4C261D584E}_is1';
  InstanceName = 'Local\TypeLingo.Desktop';
  ExitEventName = 'Local\TypeLingo.Shutdown';
var
  WasInstalled: Boolean;
  OldDir: String;
  PriorStartup: Boolean;

function OpenEventW(DesiredAccess: Cardinal; InheritHandle: Integer; Name: String): LongWord;
  external 'OpenEventW@kernel32.dll stdcall';
function SignalEvent(Handle: LongWord): Integer;
  external 'SetEvent@kernel32.dll stdcall';
function CloseWinHandle(Handle: LongWord): Integer;
  external 'CloseHandle@kernel32.dll stdcall';

function StartupCommand(Dir: String): String;
begin
  Result := '"' + AddBackslash(Dir) + 'TypeLingo.exe" --background';
end;

function InitializeSetup(): Boolean;
var Value: String;
begin
  WasInstalled := RegKeyExists(HKCU, ProductKey);
  OldDir := '';
  RegQueryStringValue(HKCU, ProductKey, 'InstallLocation', OldDir);
  PriorStartup := False;
  if WasInstalled and (OldDir <> '') then
    if RegQueryStringValue(HKCU, RunKey, 'TypeLingo', Value) then
      PriorStartup := CompareText(Value, StartupCommand(OldDir)) = 0;
  Result := True;
end;

function FreshInstall(): Boolean;
begin
  Result := not WasInstalled;
end;

function CloseRunningTypeLingo(): Boolean;
var Handle: LongWord; I: Integer;
begin
  Result := True;
  if not CheckForMutexes(InstanceName) then Exit;
  { EVENT_MODIFY_STATE only: ask the same-session app to close itself; no kill
    or process injection. A pre-0.9 portable build may require manual Tray Exit. }
  Handle := OpenEventW($0002, 0, ExitEventName);
  if Handle <> 0 then begin
    SignalEvent(Handle);
    CloseWinHandle(Handle);
    for I := 1 to 60 do begin
      if not CheckForMutexes(InstanceName) then Exit;
      Sleep(200);
    end;
  end;
  Result := not CheckForMutexes(InstanceName);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not CloseRunningTypeLingo() then
    Result := 'TypeLingo is still running. Choose Exit from its system-tray menu and try again.';
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then begin
    { Never modify preferences.json, online consent, models, hotkeys or the
      translation-at-launch preference. Preserve actual startup choice, not an
      obsolete installer checkbox. Only a new explicit opt-in adds startup. }
    if (FreshInstall() and WizardIsTaskSelected('startup')) or PriorStartup then
      RegWriteStringValue(HKCU, RunKey, 'TypeLingo', StartupCommand(ExpandConstant('{app}')));
  end;
end;

function InitializeUninstall(): Boolean;
begin
  Result := CloseRunningTypeLingo();
  if not Result then
    SuppressibleMsgBox('TypeLingo is still running. Choose Exit in the tray, then uninstall again.', mbError, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var Value, DataDir: String;
begin
  if CurUninstallStep = usPostUninstall then begin
    { Do not delete a startup value which now refers to a portable copy. }
    if RegQueryStringValue(HKCU, RunKey, 'TypeLingo', Value) then
      if CompareText(Value, StartupCommand(ExpandConstant('{app}'))) = 0 then
        RegDeleteValue(HKCU, RunKey, 'TypeLingo');
    { Keep data by default and on silent uninstall. Only a separate explicit
      affirmative choice removes the current user's TypeLingo data directory. }
    DataDir := ExpandConstant('{localappdata}\TypeLingo');
    if DirExists(DataDir) and (not UninstallSilent) then
      if MsgBox('Also remove your TypeLingo settings and downloaded offline language packs? Choose No to keep them for reinstalling.',
                mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        if not DelTree(DataDir, True, True, True) then
          MsgBox('Some user data could not be removed. Close any process using it and remove the TypeLingo data folder manually.', mbInformation, MB_OK);
  end;
end;
