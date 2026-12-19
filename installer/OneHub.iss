; Установщик OneHub (Inno Setup 6). Собирается скриптом build-installer.ps1.
#define AppName "OneHub"
#define AppVersion "1.1.9"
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
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"

[Messages]
ru.SelectLanguageLabel=Выберите язык, который вам удобен

[CustomMessages]
en.TaskAutostart=Run {#AppName} when the computer starts
ru.TaskAutostart=Запускать {#AppName} при включении компьютера
en.GroupAutostart=Startup:
ru.GroupAutostart=Автозагрузка:
en.TaskGameBar=Do not open Game Bar with the Xbox button (a Windows setting for all games)
ru.TaskGameBar=Не открывать Game Bar кнопкой Xbox (настройка Windows для всех игр)
en.TaskSteamGuide=Do not open Steam with the Xbox button (a running Steam will be closed)
ru.TaskSteamGuide=Не открывать Steam кнопкой Xbox (запущенный Steam закроется)
en.GroupXbox=Xbox button:
ru.GroupXbox=Кнопка Xbox:
en.SteamCloseFailed=Could not close Steam. A game may be running in it.%nClose the game and click Retry.%n%nCancel leaves the Steam setting as it is.
ru.SteamCloseFailed=Не удалось закрыть Steam. Возможно, в нём запущена игра.%nЗакройте игру и нажмите «Повторить».%n%n«Отмена» — оставить настройку Steam как есть.
en.UninstallTitle=Uninstall {#AppName}
ru.UninstallTitle=Удаление {#AppName}
en.UnSteam=Enable the Guide button in Steam (a running Steam will be closed)
ru.UnSteam=Включить кнопку Guide в Steam (запущенный Steam закроется)
en.UnGameBar=Enable opening Game Bar with the Xbox button
ru.UnGameBar=Включить открытие Game Bar кнопкой Xbox
en.UnAll=Delete everything (library, settings, covers)
ru.UnAll=Удалить полностью (библиотека, настройки, обложки)
en.UnOk=Uninstall
ru.UnOk=Удалить
en.UnCancel=Cancel
ru.UnCancel=Отмена
en.UnDoneAll={#AppName} was completely removed.
ru.UnDoneAll={#AppName} полностью удален.
en.UnDone={#AppName} was removed.
ru.UnDone={#AppName} удален.

[Tasks]
Name: "autostart"; Description: "{cm:TaskAutostart}"; GroupDescription: "{cm:GroupAutostart}"
Name: "desktopicon";Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

Name: "gamebar"; Description: "{cm:TaskGameBar}"; GroupDescription: "{cm:GroupXbox}"
Name: "steamguide"; Description: "{cm:TaskSteamGuide}"; GroupDescription: "{cm:GroupXbox}"; Flags: unchecked; Check: SteamInstalled

[Files]
Source: "..\dist\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Галочка «Запускать при включении компьютера». Потом это меняется в Диспетчере задач.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#AppExe}"" --background"; Flags: uninsdeletevalue; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: deletevalue uninsdeletevalue; Tasks: not autostart
; Снимаем отметку «выключено» из Диспетчера задач, если пользователь поставил галочку.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: deletevalue; Tasks: autostart
; Чтобы при первом запуске программа не включила автозагрузку вопреки выбору.
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: dword; ValueName: "AutostartChosen"; ValueData: "1"; Flags: uninsdeletekey
; Язык интерфейса программы: тот, что выбран в первом окне установщика.
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "Language"; ValueData: "{language}"

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  GameBarKey = 'Software\Microsoft\GameBar';
  GameBarValue = 'UseNexusForGameBarEnabled';

function SteamInstalled: Boolean;
begin
  Result := RegValueExists(HKCU, 'Software\Valve\Steam', 'SteamPath');
end;

// Настройку меняет сама программа. Код 2: Steam остался запущен.
function RunSteamGuide(Parameter: String): Integer;
begin
  if not Exec(ExpandConstant('{app}\{#AppExe}'), Parameter, '', SW_HIDE, ewWaitUntilTerminated, Result) then
    Result := 1;
end;

// Программа сама закрывает Steam; если не вышло (идёт игра), предлагаем повторить.
procedure ChangeSteamGuide(Parameter: String);
begin
  while RunSteamGuide(Parameter) = 2 do
  begin
    if SuppressibleMsgBox(CustomMessage('SteamCloseFailed'),
        mbInformation, MB_RETRYCANCEL, IDCANCEL) <> IDRETRY then
      Break;
  end;
end;

// Windows («Параметры → Приложения») запускает удаление с ключом /ASK, чтобы вместо
// стандартных вопросов OneHub показал своё окно.
procedure UseOwnUninstallWindow;
var
  Key, Command: String;
begin
  Key := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{7B3C1E52-4D8A-4F0B-9C61-2A5E8D13F7A4}_is1';
  if RegQueryStringValue(HKCU, Key, 'UninstallString', Command) and (Pos('/ASK', Command) = 0) then
    RegWriteStringValue(HKCU, Key, 'UninstallString', Command + ' /SILENT /ASK');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep <> ssPostInstall then
    Exit;
  UseOwnUninstallWindow;
  if WizardIsTaskSelected('steamguide') then
    ChangeSteamGuide('--steam-guide-off');
  if WizardIsTaskSelected('gamebar') then
    RegWriteDWordValue(HKCU, GameBarKey, GameBarValue, 0);
end;

var
  AskUser, EnableSteam, EnableGameBar, RemoveAll: Boolean;

function HasParam(Name: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), Name) = 0 then
      Result := True;
end;

function AddCheckBox(Form: TSetupForm; Top: Integer; Caption: String): TNewCheckBox;
begin
  Result := TNewCheckBox.Create(Form);
  Result.Parent := Form;
  Result.Left := ScaleX(16);
  Result.Top := ScaleY(Top);
  Result.Width := Form.ClientWidth - ScaleX(32);
  Result.Height := ScaleY(21);
  Result.Caption := Caption;
end;

function AddButton(Form: TSetupForm; Left: Integer; Caption: String; Choice: Integer): TNewButton;
begin
  Result := TNewButton.Create(Form);
  Result.Parent := Form;
  Result.Left := ScaleX(Left);
  Result.Top := Form.ClientHeight - ScaleY(39);
  Result.Width := ScaleX(96);
  Result.Height := ScaleY(27);
  Result.Caption := Caption;
  Result.ModalResult := Choice;
end;

// Окно с галочками перед удалением. False — пользователь передумал.
function ShowUninstallWindow: Boolean;
var
  Form: TSetupForm;
  Steam, GameBar, All: TNewCheckBox;
  Ok, Cancel: TNewButton;
begin
  Form := CreateCustomForm(ScaleX(440), ScaleY(170), False, False);
  try
    Form.Caption := ExpandConstant('{cm:UninstallTitle}');

    Steam := AddCheckBox(Form, 16, ExpandConstant('{cm:UnSteam}'));
    Steam.Enabled := SteamInstalled;
    GameBar := AddCheckBox(Form, 44, ExpandConstant('{cm:UnGameBar}'));
    All := AddCheckBox(Form, 84, ExpandConstant('{cm:UnAll}'));

    Ok := AddButton(Form, 224, ExpandConstant('{cm:UnOk}'), mrOk);
    Ok.Default := True;
    Cancel := AddButton(Form, 328, ExpandConstant('{cm:UnCancel}'), mrCancel);
    Cancel.Cancel := True;

    Result := Form.ShowModal = mrOk;
    EnableSteam := Steam.Checked;
    EnableGameBar := GameBar.Checked;
    RemoveAll := All.Checked;
  finally
    Form.Free;
  end;
end;

function InitializeUninstall: Boolean;
begin
  // При тихом удалении без /ASK ничего не спрашиваем: настройки и данные остаются.
  AskUser := HasParam('/ASK') or not UninstallSilent;
  Result := True;
  if AskUser then
    Result := ShowUninstallWindow;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // До удаления файлов: настройку Steam меняет сама программа.
  if CurUninstallStep = usUninstall then
  begin
    if EnableSteam then
      ChangeSteamGuide('--steam-guide-on');
    if EnableGameBar then
      RegWriteDWordValue(HKCU, GameBarKey, GameBarValue, 1);
  end;

  if CurUninstallStep = usPostUninstall then
  begin
    // Автозагрузку могла включить сама программа, поэтому убираем её всегда.
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#AppName}');
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run', '{#AppName}');

    if RemoveAll then
    begin
      DelTree(ExpandConstant('{localappdata}\{#AppName}'), True, True, True);
      // Временные файлы, которые .NET распаковывает при запуске программы.
      DelTree(ExpandConstant('{%TEMP}\.net\{#AppName}'), True, True, True);
    end;
  end;

  if (CurUninstallStep = usDone) and AskUser then
  begin
    if RemoveAll then
      MsgBox(ExpandConstant('{cm:UnDoneAll}'), mbInformation, MB_OK)
    else
      MsgBox(ExpandConstant('{cm:UnDone}'), mbInformation, MB_OK);
  end;
end;
