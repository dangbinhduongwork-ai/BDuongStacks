#ifndef Version
#error "Pass /DVersion"
#endif
[Setup]
AppId={{4E755BB2-93E1-45F6-B66A-F4155CF6E1A9}
AppName=BDuongStacks
AppVersion={#Version}
VersionInfoVersion={#Version}.0
AppPublisher=BDuongStacks Contributors
AppPublisherURL=https://github.com/dangbinhduongwork-ai/BDuongStacks
AppSupportURL=https://github.com/dangbinhduongwork-ai/BDuongStacks/issues
DefaultDirName={localappdata}\Programs\BDuongStacks
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
SetupIconFile=..\App\app.ico
UninstallDisplayIcon={app}\BDuongStacks.exe
OutputBaseFilename=BDuongStacks-{#Version}-win-x64-Setup
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\BDuongStacks"; Filename: "{app}\BDuongStacks.exe"
Name: "{autodesktop}\BDuongStacks"; Filename: "{app}\BDuongStacks.exe"; Tasks: desktopicon
