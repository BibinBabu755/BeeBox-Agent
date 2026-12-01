; BeeBox Agent for Windows: a per-user installer (no administrator needed) built by tools/make-windows-installer.ps1.
;
; It installs into %LOCALAPPDATA%\BeeBox Agent\app, the folder the agent's own updater and scripts\install.ps1 use
; (AppPaths.InstallDir), so a copy installed here updates itself from the GitHub release like any other install. The folder
; is fixed on purpose (no folder page): the updater only replaces an agent that runs from it.
; Settings (%APPDATA%\BeeBox Agent) and the log are kept when BeeBox Agent is uninstalled, as scripts\uninstall.ps1 does without -Purge.
;
; Needs Inno Setup 6.3 or later (ArchitecturesAllowed=x64compatible). Defines passed with /D:
;   AppVersion     the release version, e.g. 0.9.28
;   SourceExe      the published BeeBoxAgent.exe (signed, when the release signs it)
;   SourceNotices  THIRD-PARTY-NOTICES.txt
;   OutDir         where BeeBoxAgent-<version>-win-x64-setup.exe is written

#ifndef AppVersion
  #error Pass /DAppVersion=x.y.z
#endif
#ifndef SourceExe
  #error Pass /DSourceExe=path\to\BeeBoxAgent.exe
#endif
#ifndef SourceNotices
  #error Pass /DSourceNotices=path\to\THIRD-PARTY-NOTICES.txt
#endif
#ifndef OutDir
  #define OutDir "."
#endif

[Setup]
; never change: it is how a later installer recognises (and upgrades) this one
AppId={{E5D52725-8424-4D0A-9E99-36D95DD4A65F}
AppName=BeeBox Agent
AppVersion={#AppVersion}
AppVerName=BeeBox Agent {#AppVersion}
AppPublisher=BibinBabu755
AppPublisherURL=https://github.com/BibinBabu755/BeeBox-Agent
AppSupportURL=https://github.com/BibinBabu755/BeeBox-Agent/issues
DefaultDirName={localappdata}\BeeBox Agent\app
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutDir}
OutputBaseFilename=BeeBoxAgent-{#AppVersion}-win-x64-setup
SetupIconFile=..\..\agent\BeeBox.Agent\beeboxagent.ico
UninstallDisplayIcon={app}\BeeBoxAgent.exe
UninstallDisplayName=BeeBox Agent
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; the agent is stopped by hand (see [Code]); the Restart Manager would ask the user to close it
; Setup restores the last install's tasks over /TASKS, so a task could never be unticked from the command line
UsePreviousTasks=no
CloseApplications=no
RestartApplications=no

[Tasks]
Name: "autostart"; Description: "Start BeeBox Agent with Windows"; Flags: unchecked

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceNotices}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; the same shortcuts scripts\install.ps1 and the tray menu make, so they recognise each other
Name: "{userprograms}\BeeBox Agent"; Filename: "{app}\BeeBoxAgent.exe"; WorkingDir: "{app}"; Comment: "BeeBox Agent agent"
Name: "{userstartup}\BeeBox Agent"; Filename: "{app}\BeeBoxAgent.exe"; WorkingDir: "{app}"; Comment: "BeeBox Agent agent"; Tasks: autostart

[Run]
Filename: "{app}\BeeBoxAgent.exe"; WorkingDir: "{app}"; Description: "Start BeeBox Agent now"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; the whole app folder is ours: what the updater leaves behind (*.old, downloads) goes too
Type: filesandordirs; Name: "{app}"
; also the Start-with-Windows shortcut the tray menu may have added after install
Type: files; Name: "{userstartup}\BeeBox Agent.lnk"

[Code]
procedure StopAgent;
var
  Code: Integer;
begin
  { a running agent holds BeeBoxAgent.exe; 128 means it was not running, which is fine }
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM BeeBoxAgent.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  // /DIR could point the app folder anywhere, and uninstalling deletes it: only the folder the agent updates itself in is accepted
  if CompareText(ExpandConstant('{app}'), ExpandConstant('{localappdata}\BeeBox Agent\app')) <> 0 then
  begin
    Result := 'BeeBox Agent installs only into ' + ExpandConstant('{localappdata}\BeeBox Agent\app') + ' (the folder it updates itself in).';
    Exit;
  end;
  StopAgent;
  Result := '';
end;

var
  AutostartPreselected: Boolean;

procedure CurPageChanged(CurPageID: Integer);
begin
  { a Start-with-Windows shortcut that is already there (made by the installer or by the tray menu) keeps its box ticked, once.
    Not in a silent run: Setup passes the tasks page there too, and this would undo an explicit /TASKS=!autostart }
  if (CurPageID = wpSelectTasks) and not AutostartPreselected and not WizardSilent then
  begin
    AutostartPreselected := True;
    if FileExists(ExpandConstant('{userstartup}\BeeBox Agent.lnk')) or
       FileExists(ExpandConstant('{userstartup}\PhoneBox Agent.lnk')) or
       FileExists(ExpandConstant('{userstartup}\PhoneBox.lnk')) then WizardSelectTasks('autostart');
  end;
end;

function KeepAutostart: Boolean;
begin
  // A silent install with neither /TASKS nor /MERGETASKS says nothing about it, so a shortcut that is already there stays.
  // Otherwise the box in the wizard (ticked from the start when the shortcut exists, see CurPageChanged) or the switch decides.
  if WizardSilent and (ExpandConstant('{param:TASKS|}') = '') and (ExpandConstant('{param:MERGETASKS|}') = '') then Result := True
  else Result := WizardIsTaskSelected('autostart');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  // installing with "Start BeeBox Agent with Windows" unticked leaves no Startup shortcut, so unticking it on an upgrade turns it off
  if CurStep = ssInstall then
  begin
    Log('autostart kept: ' + IntToStr(Ord(KeepAutostart)) + ', task selected: ' + IntToStr(Ord(WizardIsTaskSelected('autostart'))));
    if not KeepAutostart then DeleteFile(ExpandConstant('{userstartup}\BeeBox Agent.lnk'));
    DeleteFile(ExpandConstant('{userstartup}\PhoneBox Agent.lnk'));
    DeleteFile(ExpandConstant('{userstartup}\PhoneBox.lnk'));
    DeleteFile(ExpandConstant('{userprograms}\PhoneBox.lnk'));
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then StopAgent;
end;
