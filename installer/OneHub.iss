; Установщик OneHub (Inno Setup 6). Собирается скриптом build-installer.ps1.
#define AppName "OneHub"
#define AppVersion "1.0.2"
#define AppExe "OneHub.exe"

[Setup]
AppId={{7B3C1E52-4D8A-4F0B-9C61-2A5E8D13F7A4}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppName}
; Ставится только для текущего пользователя, права администратора не нужны.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
SetupIconFile=..\GameLauncher\Assets\OneHub.ico
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
OutputDir=output
OutputBaseFilename=OneHub-Setup-{#AppVersion}
; Работающую копию нужно закрыть до замены файла.
AppMutex=OneHub.SingleInstance

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "autostart"; Description: "Запускать {#AppName} при включении компьютера"; GroupDescription: "Автозагрузка:"
Name: "desktopicon";Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\dist\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Галочка «Запускать при включении компьютера». Потом это меняется в настройках OneHub.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#AppExe}"" --background"; Flags: uninsdeletevalue; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: deletevalue uninsdeletevalue; Tasks: not autostart
; Снимаем отметку «выключено» из Диспетчера задач, если пользователь поставил галочку.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: deletevalue; Tasks: autostart
; Чтобы при первом запуске программа не включила автозагрузку вопреки выбору.
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: dword; ValueName: "AutostartChosen"; ValueData: "1"; Flags: uninsdeletekey

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
