# OneHub

**English** | [Русский](README.ru.md)

A game launcher for Windows. It runs in the background and gathers your games in one place.

- Finds games from Steam, Epic Games, GOG and your own folders automatically.
- Adds Minecraft launchers: "Find games" → "Add Minecraft launcher".
- Opens with the Xbox or PS button on a controller, or with `Win+Ctrl+G`.
- Works with a controller, keyboard and mouse.

> The app is available in English and Russian. The installer asks for the language in its first window. Without the installer the language of Windows is used (Russian for a Russian Windows, otherwise English).


## Installation and launch

Latest installer: [OneHub-Setup-1.2.0.exe](https://github.com/zgammer/OneHub/releases/download/v1.2.0/OneHub-Setup-1.2.0.exe)

> **Windows may show a warning**: "Windows protected your PC".
> This happens because OneHub has no paid digital signature.
> Click **"More info"** → **"Run anyway"**.
> Do this only if you downloaded the file from this repository or built it yourself.

**With the installer** (recommended): run `OneHub-Setup-….exe`. Administrator rights are not needed.
The app is installed to `%LOCALAPPDATA%\Programs\OneHub` unless you choose another folder.
Autostart is controlled by the "Run OneHub when the computer starts" checkbox.

**Without the installer:** first put `OneHub.exe` in a permanent folder, then run it.
On first launch the app adds itself to autostart.

You can disable autostart in Task Manager, on the "Startup apps" tab.

On every launch the app checks your library: it adds new games, updates paths
and removes deleted ones. Games on a disconnected drive stay in the list.

## Controls

| Action | Xbox | DualShock 4 / DualSense | Keyboard / mouse |
|---|---|---|---|
| Open / hide the launcher | Xbox button | PS button | Win+Ctrl+G |
| Move | D-pad, left stick | D-pad, left stick, swipe on the touchpad | arrows / hover |
| Launch a game | A | ✕ or press the touchpad | Enter / click |
| Back, hide the window | B | ○ | Esc |
| Game menu | ☰ (Menu) | Options | right click |
| Search the library | Y | △ | Ctrl+F |
| Filter and sort | X | □ | button at the top |
| Top panel | LB / RB | L1 / R1 | Tab |
| Find games | ⧉ (View) | Share / Create | F5 |

While a game is running, hold the Xbox or PS button for 1 second.

## Xbox Game Bar

Windows also reacts to the Xbox button. The installer turns this off if the checkbox
"Do not open Game Bar with the Xbox button" is ticked. You can turn it back on with a checkbox
when uninstalling OneHub. Game Bar itself still opens with `Win+G`.

Without the installer, turn it off manually:
Settings → Gaming → Game Bar → "Allow your controller to open Game Bar".

## Steam Big Picture

Steam can also open Big Picture mode with the Xbox button. The installer has a checkbox for this:
"Do not open Steam with the Xbox button" (unticked by default). If Steam is running, the installer closes it completely.
You can turn it back on with a checkbox when uninstalling OneHub.

Without the installer, turn it off manually:
Steam → Settings → Controller → turn off switching to Steam with the Guide button
("Guide button focuses Steam").

If you press the Xbox button while Steam is starting, Big Picture may open even with this setting.

## Where files are stored after installation

| What | Where |
|---|---|
| The program (`OneHub.exe` and the uninstall files `unins000.*`) | `%LOCALAPPDATA%\Programs\OneHub` |
| Library and settings (`library.json`), covers (`covers`), error log (`errors.log`) | `%LOCALAPPDATA%\OneHub` |

`%LOCALAPPDATA%` is `C:\Users\<your name>\AppData\Local`. To open a folder, press `Win+R`,
paste the path and press Enter.

## Uninstallation

Uninstall OneHub via "Settings → Apps → Installed apps".

A window with checkboxes opens (all unticked):

| Checkbox | What it does |
|---|---|
| Enable the Guide button in Steam | turns on switching to Steam with the Xbox button; a running Steam is closed |
| Enable opening Game Bar with the Xbox button | restores opening Game Bar from the controller |
| Delete everything | erases the library, settings, covers and error log. This cannot be undone |

With no checkboxes ticked, Steam and Windows settings stay as they are, and your data
will be there if you reinstall. Your games are not touched.

## Building from source

### 1. What you need

| What | Why | How to install |
|---|---|---|
| Windows 10 or 11 (64-bit) | the app only works on Windows | — |
| .NET 10 SDK | building the app | `winget install Microsoft.DotNet.SDK.10` |
| Inno Setup 6 | only needed for the installer | `winget install JRSoftware.InnoSetup` |

After installing, open a new PowerShell window so the commands become available.

### 2. Build commands

Run all commands in the project folder. Pick the one you need.

Build the installer:

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

Build only `OneHub.exe`, without the installer (Inno Setup not needed):

```powershell
powershell -ExecutionPolicy Bypass -File .\publish.ps1
```

Run the app from source to check your changes:

```powershell
dotnet run --project GameLauncher
```

Both build commands run the tests first. If the tests fail, the build stops.

Before building or running from source, close OneHub: tray icon → "Exit".

### 3. Where the built app is

Paths are relative to the project folder.

| What you built | Where it is |
|---|---|
| Installer | `installer\output\OneHub-Setup-1.2.0.exe` |
| Program without installer | `dist\OneHub.exe` |

`OneHub.exe` is self-contained: .NET is not needed on the computer.

The version number is set in `installer\OneHub.iss`.

### 4. What the tests check

The tests are in `GameLauncher.Tests` and run when building the installer. They do not need real Steam, Epic or controllers.

**Epic Games** (`EpicTests.cs`)

| Test | What it checks |
|---|---|
| `Installations_log_keeps_latest_entry_and_drops_deleted` | the latest entry is taken from the installation log; deleted games and broken lines are skipped |
| `Catalog_gives_title_and_vertical_poster` | title and vertical poster are taken from the catalog |
| `Old_launcher_catalog_gives_vertical_poster` | same for the old-format catalog |
| `Store_search_takes_only_matching_titles_exact_first` | cover search takes only matching titles, exact match first |
| `Folder_entry_becomes_epic_game_without_duplicate` | a game added from a folder and also found in Epic is not duplicated and stays in favorites |

**Game search** (`ScannerTests.cs`)

| Test | What it checks |
|---|---|
| `Steam_manifest_is_parsed` | title, folder and launch link are read from a Steam game file |
| `Steam_library_folders_are_parsed_with_escaped_slashes` | all Steam library folders are found |
| `Steam_tools_are_not_games` | OBS, Wallpaper Engine, Proton and other Steam programs do not get into the list |
| `Epic_manifest_is_parsed` | title and executable path are read from an Epic game file |
| `Epic_addon_and_broken_file_are_skipped` | add-ons and corrupted files do not get into the list |
| `Picker_prefers_game_exe_over_installers_and_helpers` | the game itself is launched, not an installer or helper program |
| `Each_subfolder_is_one_game` | each subfolder with an executable is a separate game |
| `Folder_with_its_own_exe_is_a_single_game` | a folder with its own executable is one game |
| `Steam_folders_get_steam_badge` | games from a Steam folder get the Steam badge |
| `Egstore_folder_gets_epic_badge_and_others_get_none` | only Epic games get the Epic badge |
| `Merge_keeps_games_on_a_disconnected_drive` | games on a disconnected drive stay in the list |
| `Merge_keeps_user_edits_and_removes_only_deleted_games` | on refresh, custom titles and favorites are kept; only deleted games are removed |

**Xbox button, list and grid** (`LogicTests.cs`)

| Test | What it checks |
|---|---|
| `Outside_a_game_a_press_fires_once_immediately` | outside a game the Xbox button fires immediately, once |
| `In_a_game_a_short_press_is_ignored` | in a game a short press does not open OneHub |
| `In_a_game_holding_fires_once` | in a game holding fires once |
| `Query_hides_hidden_games_and_filters_by_search_and_source` | hidden games are not shown; search and store filter work |
| `Epic_filter_includes_games_added_from_own_folder` | the Epic filter also shows Epic games added from their own folder |
| `Wide_screen_shows_six_large_or_eight_medium_posters_in_a_row` | on a wide screen a row holds 6 large or 8 medium posters |
| `Posters_have_three_to_four_ratio` | posters have a 3:4 aspect ratio |

**Steam app type** (`SteamAppInfoTests.cs`)

| Test | What it checks |
|---|---|
| `Types_are_read_from_inline_keys` | app type is read from the old `appinfo.vdf` |
| `Types_are_read_with_string_table` | same for the format with a name table |
| `Unknown_format_gives_null` | an unrecognized file does not break the search |
| `Only_games_and_demos_are_games` | only "game" and "demo" count as games |
| `Type_is_found_after_appid_in_a_shard` | type is read from the new `appinfo_XX.vdf` files |

**Minecraft launchers** (`MinecraftTests.cs`)

| Test | What it checks |
|---|---|
| `Launchers_are_recognized_by_shortcut_or_program_name` | Minecraft launchers are told apart from other programs and uninstall files |
| `Shortcut_with_arguments_is_launched_itself` | a shortcut with arguments is launched as is |
| `Store_launcher_stays_in_library_while_installed` | a Microsoft Store launcher stays in the list while installed |

**PlayStation touchpad** (`TouchTests.cs`)

| Test | What it checks |
|---|---|
| `Swipe_steps_once_per_distance_and_restarts_after_lifting` | finger movement switches games in steps; a new touch does not cause a jump |
| `Touch_position_is_read_from_the_report` | finger position is read correctly on DualShock 4 and DualSense |

**Steam Guide button** (`SteamGuideTests.cs`)

| Test | What it checks |
|---|---|
| `Changes_only_the_guide_line` | only one line changes in Steam settings; an unfamiliar file is left alone |
| `Turns_the_button_off_and_on_in_steam_files` | the setting is turned off and on (on a temporary copy of the files) |

**Interface language** (`StringsTests.cs`)

| Test | What it checks |
|---|---|
| `Language_comes_from_installer_then_windows` | the installer's choice wins over the Windows language; without it, Russian Windows gives Russian and anything else gives English |
| `English_has_no_cyrillic_and_nothing_is_empty` | no interface text is empty, and the English texts contain no Russian letters (catches a forgotten translation) |
| `Russian_is_filled_and_differs_from_english` | the Russian set is complete and almost every text differs from the English one |
