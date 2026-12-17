#ifndef Version
#error "Pass /DVersion"
#endif
[Setup]
#ifdef SandboxTest
AppId=BDuongStacks-Sandbox
DefaultDirName={#PlanDir}\test-only
Uninstallable=yes
UsePreviousAppDir=no
CreateUninstallRegKey=no
OutputBaseFilename=SandboxSetup
#else
AppId={{4E755BB2-93E1-45F6-B66A-F4155CF6E1A9}
DefaultDirName={localappdata}\Programs\BDuongStacks
OutputBaseFilename=BDuongStacks-{#Version}-win-x64-Setup
#endif
SetupMutex=BDuongStacks-PerUser-Setup
CloseApplications=no
RestartApplications=no
AppName=BDuongStacks
AppVersion={#Version}
VersionInfoVersion={#Version}.0
AppPublisher=BDuongStacks Contributors
AppPublisherURL=https://github.com/dangbinhduongwork-ai/BDuongStacks
AppSupportURL=https://github.com/dangbinhduongwork-ai/BDuongStacks/issues
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
SetupIconFile=..\App\app.ico
UninstallDisplayIcon={app}\BDuongStacks.exe
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "{#PlanDir}\bd-files.txt"; Flags: dontcopy
Source: "{#Payload}\*"; DestDir: "{tmp}\bd-payload"; Flags: dontcopy recursesubdirs
[UninstallDelete]
#include PlanDir + "\bd-files.iss"
#ifndef SandboxTest
[Icons]
Name: "{autoprograms}\BDuongStacks"; Filename: "{app}\BDuongStacks.exe"
Name: "{autodesktop}\BDuongStacks"; Filename: "{app}\BDuongStacks.exe"; Tasks: desktopicon
#endif

[Code]
#include "upgrade.iss"
