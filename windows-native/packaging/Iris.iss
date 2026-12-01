; Inno Setup script for the Iris Windows installer. One setup file carries the x64 and ARM64 builds
; and installs the one that matches the PC. Per-user install, no administrator access.
; Compiled by .github/workflows/windows-native.yml: ISCC /DAppVersion=2.0 /DPayloadX64=... /DPayloadArm64=... Iris.iss
; The installer is unsigned. User data under %LOCALAPPDATA%\AriZe\Iris is never touched by uninstall.
#ifndef AppVersion
  #define AppVersion "2.0"
#endif
#ifndef PayloadX64
  #error PayloadX64 must point at the unzipped x64 build.
#endif
#ifndef PayloadArm64
  #error PayloadArm64 must point at the unzipped ARM64 build.
#endif

[Setup]
AppId={{6B2F3C0E-5D0A-4D7E-9C55-1F6D4A7E2B90}
AppName=Iris
AppVersion={#AppVersion}
AppPublisher=AriZe
DefaultDirName={localappdata}\Programs\Iris
DefaultGroupName=Iris
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible or arm64
ArchitecturesInstallIn64BitMode=x64compatible or arm64
MinVersion=10.0.22000
OutputBaseFilename=Iris-Windows-{#AppVersion}-Setup
OutputDir=..\artifacts\installer
Compression=lzma2/max
SolidCompression=yes
SetupIconFile=..\src\Iris.Windows\Assets\Iris.ico
UninstallDisplayIcon={app}\Iris.exe
CloseApplications=yes
RestartApplications=no
WizardStyle=modern

[Files]
Source: "{#PayloadArm64}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion; Check: IsArm64
Source: "{#PayloadX64}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion; Check: not IsArm64

[Icons]
Name: "{autoprograms}\Iris"; Filename: "{app}\Iris.exe"
Name: "{autodesktop}\Iris"; Filename: "{app}\Iris.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\Iris.exe"; Description: "Start Iris"; Flags: nowait postinstall skipifsilent
