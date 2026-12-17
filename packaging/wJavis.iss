#define Binary PublishDir + "\wJavis.exe"
#define AppVersion RemoveFileExt(GetVersionNumbersString(Binary))
#ifdef TestInstall
  #define Profile "{app}\test-user"
#else
  #define Profile "{%USERPROFILE}"
#endif

[Setup]
#ifdef TestInstall
  AppId=wJavis.IsolatedTest
#else
  AppId=wJavis.Windows
#endif
AppName=wJavis
AppVersion={#AppVersion}
AppVerName=wJavis {#AppVersion}
AppPublisher=wJavis contributors
AppPublisherURL=https://github.com/parkhw328/wook-javis
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
PrivilegesRequired=lowest
SetupArchitecture=x64
ArchitecturesAllowed=x64compatible
CloseApplications=no
RestartApplications=no
UninstallDisplayIcon={app}\wJavis.exe
SetupIconFile=..\assets\wjavis.ico
WizardStyle=modern dynamic windows11
WizardSmallImageFile=..\skills\wook-javis\assets\wjavis-small.png
WizardSmallImageFileDynamicDark=..\skills\wook-javis\assets\wjavis-small.png
VersionInfoVersion={#AppVersion}
Compression=zip/5
#ifdef SignRelease
  SignTool=wjavis
  SignedUninstaller=yes
#endif
#ifdef TestInstall
  DefaultDirName={localappdata}\wJavis-Setup-Test
  OutputBaseFilename=wJavis-Setup-Test
  CreateUninstallRegKey=no
  UsePreviousAppDir=no
  UsePreviousTasks=no
#else
  MinVersion=10.0.22000
  DefaultDirName={localappdata}\wJavis
  OutputBaseFilename=wJavis-Setup
#endif

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Messages]
ButtonNext=설치 시작(&I)
WizardSelectTasks=wJavis 설치
SelectTasksDesc=이 Windows 계정에서 사용할 기능을 선택하세요.
SelectTasksLabel2=ChatGPT 웹을 사용한다면 기본 설정 그대로 설치하세요.%n아래에서 스킬을 선택하면 기존 파일을 백업한 뒤 설치합니다.
FinishedHeadingLabel=wJavis가 준비됐습니다
FinishedLabel=계산기를 열고 대상 창으로 선택하세요. ‘화면 읽어 줘’를 누른 뒤 미리보기로 결과를 확인할 수 있습니다.%n%n스킬을 선택했다면 해당 에이전트에서 새 세션을 시작하세요.

[Tasks]
Name: "desktopicon"; Description: "바탕화면에 wJavis 바로가기 만들기"; GroupDescription: "바로가기"
Name: "codex"; Description: "Codex에 wJavis 스킬 추가"; GroupDescription: "에이전트 연결 (선택)"; Flags: unchecked
Name: "claude"; Description: "Claude Code에 wJavis 스킬 추가"; GroupDescription: "에이전트 연결 (선택)"; Flags: unchecked

[Files]
Source: "{#Binary}"; DestDir: "{app}"; Flags: signonce
Source: "{#PublishDir}\THIRD-PARTY-NOTICES.TXT"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SkillDir}\*"; DestDir: "{#Profile}\.agents\skills\wook-javis"; Tasks: codex; Flags: ignoreversion recursesubdirs
Source: "{#SkillDir}\*"; DestDir: "{#Profile}\.claude\skills\wook-javis"; Tasks: claude; Flags: ignoreversion recursesubdirs

#ifndef TestInstall
[Icons]
Name: "{userprograms}\wJavis"; Filename: "{app}\wJavis.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\wJavis"; Filename: "{app}\wJavis.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\wJavis.exe"; Description: "wJavis 시작"; Flags: nowait postinstall skipifsilent
#endif

[Code]
function SaveExisting(const Folder, BackupRoot, RelativeName: String): Boolean;
var
  Source, Destination: String;
begin
  Source := ExpandConstant('{#Profile}\') + Folder + '\skills\wook-javis\' + RelativeName;
  Result := not FileExists(Source);
  if Result then Exit;
  Destination := BackupRoot + Folder + '\' + RelativeName;
  Result := ForceDirectories(ExtractFileDir(Destination)) and CopyFile(Source, Destination, True);
  if Result then Result := GetSHA256OfFile(Source) = GetSHA256OfFile(Destination);
end;

function SaveSkill(const Folder, BackupRoot: String): Boolean;
begin
  Result := SaveExisting(Folder, BackupRoot, 'SKILL.md') and
            SaveExisting(Folder, BackupRoot, 'agents\openai.yaml') and
            SaveExisting(Folder, BackupRoot, 'assets\wjavis.png') and
            SaveExisting(Folder, BackupRoot, 'assets\wjavis-small.png') and
            SaveExisting(Folder, BackupRoot, 'examples\calculator.wook.json') and
            SaveExisting(Folder, BackupRoot, 'scripts\wook-javis.mjs');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  BackupRoot: String;
begin
  Result := '';
  BackupRoot := ExpandConstant('{app}\Backups\skills-') + GetDateTimeString('yyyymmdd-hhnnss-zzz', '-', '-') + '\';
  if (WizardIsTaskSelected('codex') and not SaveSkill('.agents', BackupRoot)) or
     (WizardIsTaskSelected('claude') and not SaveSkill('.claude', BackupRoot)) then
    Result := '기존 스킬 백업에 실패했습니다. 폴더 권한과 남은 공간을 확인하세요.';
end;
