; Inno Setup script for the installer of Qapow Solar System 3D (SolarSystem3D-Setup.exe).
; Built by .github/workflows/release.yml:  iscc /DAppVersion=1.2.3 /DPublishDir=<publish folder> /DOutputDir=<out> SolarSystem3D.iss
; Installs to C:\Program Files\Qapow\SolarSystem3D by default (every QAPOW program goes under C:\Program Files\Qapow),
; and the user can pick another folder. The app keeps its settings and data in the user's profile, not here.
; Before anything is changed, the new program itself is asked whether this computer can draw (see [Code]). /NOCHECK leaves that out.
; /DQuick makes an installer without compression, for tests.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\..\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\..\out"
#endif

#define AppName "Qapow Solar System 3D"
; What it was called in version 1.
#define OldName "Solar System 3D"
#define OldVersion "https://github.com/johnovanni/SolarSystem3D/releases/tag/v1.8.1"
#define AppFolder "SolarSystem3D"
#define AppExe "SolarSystem3D.App.exe"

[Setup]
; AppId identifies this program to Windows across versions. Never change it.
AppId={{C12B7F10-6676-5F9D-B498-1A752AF4B8D6}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=John Apolloni
AppPublisherURL=https://qapow.com/p/solar-system-3d/
AppSupportURL=https://github.com/johnovanni/SolarSystem3D
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\Qapow\{#AppFolder}
DisableDirPage=no
DefaultGroupName=Qapow
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
SetupIconFile=..\..\src\SolarSystem3D.Desktop\Assets\SolarSystem3D.ico
WizardStyle=modern
#ifdef Quick
Compression=none
#else
Compression=lzma2/max
#endif
SolidCompression=yes
CloseApplications=yes
OutputDir={#OutputDir}
OutputBaseFilename=SolarSystem3D-Setup

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
#include "old-files.iss"
Type: files; Name: "{autoprograms}\Qapow\{#OldName}.lnk"
Type: files; Name: "{autodesktop}\{#OldName}.lnk"

[Icons]
Name: "{autoprograms}\Qapow\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon
; Who had one of version 1 gets one with the new name.
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Check: HadDesktopIcon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
var
  CheckPage: TOutputProgressWizardPage;
  OldDesktopIcon, OldProgram: Boolean;

function HadDesktopIcon: Boolean;
begin
  Result := OldDesktopIcon;
end;

{ Whether version 1 is in the folder that was chosen. Another program there may have files with the same names, and keeps them. }
function HadVersion1: Boolean;
begin
  Result := OldProgram;
end;

procedure InitializeWizard;
begin
  CheckPage := CreateOutputProgressPage('Checking this computer', 'Nothing has been changed yet.');
end;

function IsAskedFor(const Switch: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), Switch) = 0 then
      Result := True;
end;

{ The first line of the report of the check, without "Cannot draw: ". }
function Reason(const Report: String): String;
var
  Text: AnsiString;
begin
  Result := '';
  if LoadStringFromFile(Report, Text) then
    Result := Utf8Decode(Text);
  if Pos(#10, Result) > 0 then
    Result := Copy(Result, 1, Pos(#10, Result) - 1);
  StringChangeEx(Result, #13, '', True);
  StringChangeEx(Result, 'Cannot draw: ', '', True);
  if Result = '' then
    Result := 'The check gave no reason.';
end;

{ Version 2 draws in another way than version 1. So the new program is unpacked into a temporary folder and asked to draw there, before any file of the old one is touched.
  Its exit codes: 0 it can draw, 1 it cannot, anything else: no answer. See SelfCheck.cs. }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Report, Advice: String;
  Answer: Integer;
  Started: Boolean;
begin
  Result := '';
  OldDesktopIcon := FileExists(ExpandConstant('{autodesktop}\{#OldName}.lnk'));
  OldProgram := FileExists(ExpandConstant('{app}\{#AppExe}')) and FileExists(ExpandConstant('{app}\PresentationFramework.dll'));
  if IsAskedFor('/NOCHECK') then
    Exit;
  if FileExists(ExpandConstant('{app}\{#AppExe}')) then
    Advice := 'Nothing was changed: the version that you have is still there and works as before.'
  else
    Advice := 'Nothing was installed. Version 1.8.1 is for Windows computers like this one:' + #13#10 + '{#OldVersion}';
  Report := ExpandConstant('{tmp}\check.txt');
  Started := False;
  CheckPage.SetText('Checking whether this computer can draw the new version.', 'A window opens and closes by itself. On a slow computer that can take a minute or two.');
  CheckPage.Show;
  try
    try
      ExtractTemporaryFiles('{app}\*');
      Started := Exec(ExpandConstant('{tmp}\') + '{app}\{#AppExe}', '--check "' + Report + '"', '', SW_SHOWNORMAL, ewWaitUntilTerminated, Answer);
    except
      Log('The check could not be started: ' + GetExceptionMessage);
    end;
  finally
    CheckPage.Hide;
  end;
  if Started and (Answer = 0) then
    Log('The check: ' + Reason(Report))
  else if Started and (Answer = 1) then
    Result := 'This computer cannot draw the new version.' + #13#10#13#10 + Reason(Report) + #13#10#13#10 + Advice
  else if SuppressibleMsgBox('The check whether this computer can draw the new version gave no answer.' + #13#10#13#10 + 'Install it anyway?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) <> IDYES then
    Result := 'The check whether this computer can draw the new version gave no answer.' + #13#10#13#10 + Advice;
end;
