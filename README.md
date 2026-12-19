# OneHub

Игровой лаунчер для Windows. Работает в фоне и собирает ваши игры в одном месте.

- Сам находит игры Steam, Epic Games, GOG и из ваших папок.
- Добавляет лаунчеры Minecraft: «Найти игры» → «Добавить лаунчер Minecraft».
- Открывается кнопкой Xbox или PS на джойстике, а также сочетанием `Win+Ctrl+G`.
- Управляется джойстиком, клавиатурой и мышью.


## Установка и запуск

актуальная версия установщика OneHub [OneHub-Setup-1.1.8.exe](https://github.com/zgammer/OneHub/releases/download/v1.1.8/OneHub-Setup-1.1.8.exe)

> **Windows может показать предупреждение** «Система Windows защитила ваш компьютер».
> Так бывает, потому что у OneHub нет платной цифровой подписи.
> Нажмите **«Подробнее»** → **«Выполнить в любом случае»**.
> Делайте это, только если скачали файл из этого репозитория или собрали его сами.

**Через установщик** (рекомендуется): запустите `OneHub-Setup-….exe`. Права администратора не нужны.
Программа установится в `%LOCALAPPDATA%\Programs\OneHub`, если не выбрать другую папку.
Автозагрузка включается галочкой «Запускать OneHub при включении компьютера».

**Без установщика:** сначала положите `OneHub.exe` в постоянную папку, потом запустите.
При первом запуске программа сама добавляет себя в автозагрузку.

Отключить автозагрузку можно в Диспетчере задач, на вкладке «Автозагрузка приложений».

При каждом запуске программа проверяет библиотеку: добавляет новые игры, обновляет пути
и убирает удалённые. Игры с неподключённого диска остаются в списке.

## Управление

| Действие | Xbox | DualShock 4 / DualSense | Клавиатура / мышь |
|---|---|---|---|
| Открыть / скрыть лаунчер | кнопка Xbox | кнопка PS | Win+Ctrl+G |
| Перемещение | крестовина, левый стик | крестовина, левый стик, свайп по сенсорной панели | стрелки / наведение |
| Запустить игру | A | ✕ или нажатие на сенсорную панель | Enter / клик |
| Назад, скрыть окно | B | ○ | Esc |
| Меню игры | ☰ (Menu) | Options | правый клик |
| Поиск в библиотеке | Y | △ | Ctrl+F |
| Фильтр и сортировка | X | □ | кнопка вверху |
| Верхняя панель | LB / RB | L1 / R1 | Tab |
| Найти игры | ⧉ (View) | Share / Create | F5 |

Во время игры кнопку Xbox или PS нужно удерживать 1 секунду.

## Xbox Game Bar

Windows тоже реагирует на кнопку Xbox. Установщик отключает это сам, если стоит галочка
«Не открывать Game Bar кнопкой Xbox». Включить обратно можно галочкой при удалении OneHub.
Сам Game Bar по-прежнему открывается по `Win+G`.

Без установщика отключите вручную:
Параметры → Игры → Game Bar → «Разрешить геймпаду открывать Game Bar».

## Steam Big Picture

Steam тоже может открывать режим Big Picture по кнопке Xbox. В установщике для этого есть галочка
«Не открывать Steam кнопкой Xbox» (по умолчанию снята). Если Steam запущен, установщик сам полностью его закроет.
Включить обратно можно галочкой при удалении OneHub.

Без установщика отключите вручную:
Steam → Настройки → Контроллер → выключите переход в Steam по кнопке Guide
(в английской версии «Guide button focuses Steam»).

Если нажать кнопку Xbox, пока Steam запускается, Big Picture может открыться даже с этой настройкой.

## Где лежат файлы после установки

| Что | Где |
|---|---|
| Сама программа (`OneHub.exe` и файлы удаления `unins000.*`) | `%LOCALAPPDATA%\Programs\OneHub` |
| Библиотека и настройки (`library.json`), обложки (`covers`), журнал ошибок (`errors.log`) | `%LOCALAPPDATA%\OneHub` |

`%LOCALAPPDATA%` — это `C:\Users\<ваше имя>\AppData\Local`. Чтобы открыть папку, нажмите `Win+R`,
вставьте путь и нажмите Enter.

## Удаление

Удалите OneHub через «Параметры → Приложения → Установленные приложения».

Откроется окно с галочками (все сняты):

| Галочка | Что делает |
|---|---|
| Включить кнопку Guide в Steam | включает переход в Steam по кнопке Xbox; запущенный Steam закроется |
| Включить открытие Game Bar кнопкой Xbox | возвращает открытие Game Bar с джойстика |
| Удалить полностью | стирает библиотеку, настройки, обложки и журнал ошибок. Вернуть их нельзя |

Без галочек настройки Steam и Windows остаются как есть, а данные пригодятся при повторной установке.
Сами игры не затрагиваются.

## Самостоятельная сборка

### 1. Что нужно для сборки

| Что | Зачем | Как установить |
|---|---|---|
| Windows 10 или 11 (64-бит) | программа работает только в Windows | — |
| .NET 10 SDK | сборка программы | `winget install Microsoft.DotNet.SDK.10` |
| Inno Setup 6 | нужен только для установщика | `winget install JRSoftware.InnoSetup` |

После установки откройте новое окно PowerShell, чтобы команды стали доступны.

### 2. Команды для сборки

Все команды выполняются в папке проекта. Выберите то, что вам нужно.

Собрать установщик:

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

Собрать только `OneHub.exe`, без установщика (Inno Setup не нужен):

```powershell
powershell -ExecutionPolicy Bypass -File .\publish.ps1
```

Запустить программу из исходников, чтобы проверить изменения:

```powershell
dotnet run --project GameLauncher
```

Обе команды сборки сначала запускают тесты. Если тесты не прошли, сборка останавливается.

Перед сборкой или запуском из исходников закройте OneHub: значок в трее → «Выход».

### 3. Где находится собранное приложение

Пути указаны от папки проекта.

| Что собрали | Где лежит |
|---|---|
| Установщик | `installer\output\OneHub-Setup-1.1.8.exe` |
| Программа без установщика | `dist\OneHub.exe` |

`OneHub.exe` работает сам по себе: .NET на компьютере для него не нужен.

Номер версии задаётся в `installer\OneHub.iss`.

### 4. Что проверяют тесты

Тесты лежат в `GameLauncher.Tests` и запускаются при сборке установщика. Настоящие Steam, Epic и джойстики для них не нужны.

**Epic Games** (`EpicTests.cs`)

| Тест | Что проверяет |
|---|---|
| `Installations_log_keeps_latest_entry_and_drops_deleted` | из журнала установок берётся последняя запись, удалённые игры и битые строки пропускаются |
| `Catalog_gives_title_and_vertical_poster` | из каталога берутся название и вертикальная обложка |
| `Old_launcher_catalog_gives_vertical_poster` | то же для каталога в старом формате |
| `Store_search_takes_only_matching_titles_exact_first` | при поиске обложки берутся только подходящие названия, точное — первым |
| `Folder_entry_becomes_epic_game_without_duplicate` | игра, добавленная из папки и найденная в Epic, не задваивается и остаётся в избранном |

**Поиск игр** (`ScannerTests.cs`)

| Тест | Что проверяет |
|---|---|
| `Steam_manifest_is_parsed` | из файла игры Steam читаются название, папка и ссылка запуска |
| `Steam_library_folders_are_parsed_with_escaped_slashes` | находятся все папки библиотеки Steam |
| `Steam_tools_are_not_games` | OBS, Wallpaper Engine, Proton и другие программы Steam не попадают в список |
| `Epic_manifest_is_parsed` | из файла игры Epic читаются название и путь к программе |
| `Epic_addon_and_broken_file_are_skipped` | дополнения и повреждённые файлы не попадают в список |
| `Picker_prefers_game_exe_over_installers_and_helpers` | запускается сама игра, а не установщик или служебная программа |
| `Each_subfolder_is_one_game` | каждая подпапка с программой считается отдельной игрой |
| `Folder_with_its_own_exe_is_a_single_game` | папка со своей программой — одна игра |
| `Steam_folders_get_steam_badge` | игры из папки Steam получают значок Steam |
| `Egstore_folder_gets_epic_badge_and_others_get_none` | значок Epic получают только игры Epic |
| `Merge_keeps_games_on_a_disconnected_drive` | игры на отключённом диске не пропадают из списка |
| `Merge_keeps_user_edits_and_removes_only_deleted_games` | при обновлении списка сохраняются своё название и избранное, убираются только удалённые игры |

**Кнопка Xbox, список и сетка** (`LogicTests.cs`)

| Тест | Что проверяет |
|---|---|
| `Outside_a_game_a_press_fires_once_immediately` | вне игры кнопка Xbox срабатывает сразу и один раз |
| `In_a_game_a_short_press_is_ignored` | в игре короткое нажатие не открывает OneHub |
| `In_a_game_holding_fires_once` | в игре удержание срабатывает один раз |
| `Query_hides_hidden_games_and_filters_by_search_and_source` | скрытые игры не видны, поиск и фильтр по магазину работают |
| `Epic_filter_includes_games_added_from_own_folder` | фильтр Epic показывает и игры Epic, добавленные из своей папки |
| `Wide_screen_shows_six_large_or_eight_medium_posters_in_a_row` | на широком экране в ряду 6 крупных или 8 средних обложек |
| `Posters_have_three_to_four_ratio` | обложки имеют пропорцию 3:4 |

**Тип приложений Steam** (`SteamAppInfoTests.cs`)

| Тест | Что проверяет |
|---|---|
| `Types_are_read_from_inline_keys` | тип приложения читается из старого `appinfo.vdf` |
| `Types_are_read_with_string_table` | то же для формата с таблицей имён |
| `Unknown_format_gives_null` | непонятный файл не ломает поиск |
| `Only_games_and_demos_are_games` | игрой считаются только «game» и «demo» |
| `Type_is_found_after_appid_in_a_shard` | тип читается из новых файлов `appinfo_XX.vdf` |

**Лаунчеры Minecraft** (`MinecraftTests.cs`)

| Тест | Что проверяет |
|---|---|
| `Launchers_are_recognized_by_shortcut_or_program_name` | лаунчеры Minecraft отличаются от других программ и удаляющих файлов |
| `Shortcut_with_arguments_is_launched_itself` | ярлык с параметрами запускается как есть |
| `Store_launcher_stays_in_library_while_installed` | лаунчер из Microsoft Store не пропадает из списка, пока установлен |

**Сенсорная панель PlayStation** (`TouchTests.cs`)

| Тест | Что проверяет |
|---|---|
| `Swipe_steps_once_per_distance_and_restarts_after_lifting` | движение пальца переключает игры по шагам, новое касание не даёт скачка |
| `Touch_position_is_read_from_the_report` | положение пальца верно читается у DualShock 4 и DualSense |

**Кнопка Guide в Steam** (`SteamGuideTests.cs`)

| Тест | Что проверяет |
|---|---|
| `Changes_only_the_guide_line` | в настройках Steam меняется только одна строка, незнакомый файл не трогается |
| `Turns_the_button_off_and_on_in_steam_files` | настройка выключается и включается (на временной копии файлов) |
