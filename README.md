# OneHub

Игровой лаунчер для Windows: работает в трее, открывается кнопкой Xbox, сам находит игры.

## Сборка

1. Установить .NET 10 SDK:

   ```powershell
   winget install Microsoft.DotNet.SDK.10
   ```

2. В новом окне PowerShell, в папке проекта:

   ```powershell
   dotnet run --project GameLauncher
   ```

Готовый `.exe` (в папке `dist`):

```powershell
powershell -ExecutionPolicy Bypass -File .\publish.ps1
```

При первом запуске программа добавляет себя в автозагрузку. Поэтому сначала положите
`OneHub.exe` туда, где он будет жить постоянно. Отключить автозагрузку можно в настройках.

## Установщик

Нужен [Inno Setup 6](https://jrsoftware.org/isinfo.php): `winget install JRSoftware.InnoSetup`.
Перед сборкой закройте OneHub (значок в трее → «Выход»), затем:

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

Готовый файл: `installer\output\OneHub-Setup-1.0.0.exe`. Номер версии задаётся в `installer\OneHub.iss`.
Права администратора не нужны. При удалении программы библиотека и настройки сохраняются.

## Управление

| Действие | Джойстик | Клавиатура / мышь |
|---|---|---|
| Открыть / скрыть лаунчер | кнопка Xbox (в игре — удерживать 1 с) | Win+Ctrl+G |
| Перемещение | крестовина, левый стик | стрелки / наведение |
| Запустить игру | A | Enter / клик |
| Назад, скрыть окно | B | Esc |
| Меню игры | ☰ | правый клик |
| Поиск в библиотеке | Y | Ctrl+F |
| Фильтр и сортировка | X | кнопка вверху |
| Верхняя панель | LB / RB | Tab |
| Найти игры | ⧉ | F5 |

## Xbox Game Bar

Отключите: Параметры → Игры → Game Bar → «Разрешить геймпаду открывать Game Bar».

## Где хранятся данные

`%LOCALAPPDATA%\OneHub` — библиотека, настройки, обложки, `errors.log`.
