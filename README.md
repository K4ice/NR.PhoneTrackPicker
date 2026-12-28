# Phone Track Picker for NIGHT-RUNNERS

Pick any track of the current playlist right on the in-game phone.
A 5-row track list appears under the player controls as soon as you raise the phone — scroll it with the arrow keys and press Enter to play.

> **Game version:** 3.4.6 (Private Alpha) · **Loader:** BepInEx 6 IL2CPP be.794 **with three DLLs replaced** (see [Installation](#installation))
>
> For game 3.1.11 use [version 1.0.0](../../releases/tag/v1.0.0).

Works great together with [Custom Music](https://github.com/K4ice/NR.CustomMusic) — your own tracks show up in the list too. Each mod also works on its own.

[Русская версия ниже](#русский)

---

## Controls

Raise the phone the way you always do. While its home screen is open:

| Key | Action |
|---|---|
| **↑ / ↓** | move the selection |
| **Enter** | play the selected track; on the track that is already playing — pause, as in the vanilla game |
| **← / →** | as usual (player buttons) |
| **0** | open messages, if there are any |

- The currently playing track is marked with ▶, the selected one is highlighted.
- The list follows the current playlist: garage, streets, meetspot or race.
- The list takes the place of the phone's own menu, and the big message alert becomes a small `MSG` label in the top left corner.
- During calls and on other phone screens the mod does nothing.

## Installation

1. Install **BepInEx 6 (IL2CPP, x64)**, build **be.794**: <https://builds.bepinex.dev/projects/bepinex_be>
   Unzip it into the game folder (next to `NIGHT-RUNNERS PRIVATE ALPHA.exe`). Do not launch the game yet.
2. **Replace three DLLs in `BepInEx/core`.** Game 3.4.6 uses a new metadata format (v112) that the Cpp2IL bundled with be.794 cannot read. Take the files from the official Cpp2IL packages (a `.nupkg` is a regular zip: rename it or open it with 7-Zip):

   | Package | File to copy into `BepInEx/core` |
   |---|---|
   | [samboy063.cpp2il.core.2022.1.0-development.1785.nupkg](https://nuget.samboy.dev/v3/package/samboy063.cpp2il.core/2022.1.0-development.1785/samboy063.cpp2il.core.2022.1.0-development.1785.nupkg) | `lib/netstandard2.0/Cpp2IL.Core.dll` |
   | [samboy063.libcpp2il.2022.1.0-development.1785.nupkg](https://nuget.samboy.dev/v3/package/samboy063.libcpp2il/2022.1.0-development.1785/samboy063.libcpp2il.2022.1.0-development.1785.nupkg) | `lib/net6.0/LibCpp2IL.dll` |
   | [stablenamedotnet.0.1.0-development.1785.nupkg](https://nuget.samboy.dev/v3/package/stablenamedotnet/0.1.0-development.1785/stablenamedotnet.0.1.0-development.1785.nupkg) | `lib/netstandard2.0/StableNameDotNet.dll` |

   A BepInEx build newer than be.794 may already include this; then skip this step.
3. Launch the game once without mods and wait for the menu. The first launch takes about a minute.
4. Download `NR.PhoneTrackPicker-x.y.z.zip` from [Releases](../../releases) and unzip it into the game folder.
5. Launch the game.

To uninstall, delete `BepInEx/plugins/NR.PhoneTrackPicker`.

## Configuration

`BepInEx/config/nr.phonetrackpicker.cfg` (created after the first launch):

| Setting | Default | Description |
|---|---|---|
| `MessagesKey` | `Alpha0` | Key that opens messages on the phone (`Alpha0` = 0, on the number pad too; `None` = off). |
| `Verbose` | `false` | Detailed logging for troubleshooting. |

`HoldSeconds` from 1.0.0 is no longer used.

## Troubleshooting

Open `BepInEx/LogOutput.log` and look for lines with `[Phone Track Picker]`. For a bug report, set `Verbose = true`, reproduce the problem and attach the log.

Unlike Custom Music, this mod hooks the game's phone, so a game update may break it. If the phone behaves oddly after an update, remove the mod folder and wait for an update.

## Building from source

Requirements: .NET SDK 6+ and the game with BepInEx launched at least once (it generates `BepInEx/interop`).

```
copy GameDir.props.example GameDir.props   # then set your game path inside
dotnet build
```

The DLL is copied into the game's `BepInEx/plugins/NR.PhoneTrackPicker` automatically. `package.ps1` builds the release zip.

- `PhoneHooks.cs` — the hook on the phone: keys, hiding the native menu
- `TrackPicker.cs` — selection logic and playing the chosen track
- `PhoneListView.cs` — the list and the message label on the phone screen
- `UiDump.cs` — writes the phone UI structure to the log when `Verbose = true`

## License

[MIT](LICENSE). Unofficial fan mod, not affiliated with the developers of NIGHT-RUNNERS.

---

## Русский

Выбор любого трека текущего плейлиста прямо на телефоне в игре. Поднимаешь телефон, и под кнопками плеера сразу виден список из 5 треков: листаешь стрелками, Enter включает.

> **Версия игры:** 3.4.6 · **Загрузчик:** BepInEx 6 IL2CPP be.794 **с заменой трёх DLL** (см. «Установка»)
>
> Для игры 3.1.11 нужна [версия 1.0.0](../../releases/tag/v1.0.0).

Хорошо работает вместе с [Custom Music](https://github.com/K4ice/NR.CustomMusic): твои треки тоже появятся в списке. Каждый мод работает и сам по себе.

### Управление

Телефон поднимается как обычно. Пока открыт его домашний экран:

| Кнопка | Действие |
|---|---|
| **↑ / ↓** | выбор трека |
| **Enter** | включить выбранный трек; на уже играющем — пауза, как в обычной игре |
| **← / →** | как обычно (кнопки плеера) |
| **0** | открыть сообщения, если они есть |

Текущий трек отмечен ▶, выбранный подсвечен. Список занимает место родного меню телефона, а большое уведомление о сообщениях заменено маленькой надписью `MSG` слева вверху. Во время звонков и на других экранах мод ничего не делает.

### Установка

1. Скачай **BepInEx 6 (IL2CPP, x64)**, сборку **be.794**: <https://builds.bepinex.dev/projects/bepinex_be>. Распакуй в папку игры (рядом с `NIGHT-RUNNERS PRIVATE ALPHA.exe`). Игру пока не запускай.
2. **Замени три DLL в `BepInEx/core`.** В игре 3.4.6 новый формат метаданных (v112), а Cpp2IL из be.794 его не читает. Файлы возьми из официальных пакетов Cpp2IL (`.nupkg` — обычный zip: переименуй или открой в 7-Zip):

   | Пакет | Какой файл положить в `BepInEx/core` |
   |---|---|
   | [samboy063.cpp2il.core.2022.1.0-development.1785.nupkg](https://nuget.samboy.dev/v3/package/samboy063.cpp2il.core/2022.1.0-development.1785/samboy063.cpp2il.core.2022.1.0-development.1785.nupkg) | `lib/netstandard2.0/Cpp2IL.Core.dll` |
   | [samboy063.libcpp2il.2022.1.0-development.1785.nupkg](https://nuget.samboy.dev/v3/package/samboy063.libcpp2il/2022.1.0-development.1785/samboy063.libcpp2il.2022.1.0-development.1785.nupkg) | `lib/net6.0/LibCpp2IL.dll` |
   | [stablenamedotnet.0.1.0-development.1785.nupkg](https://nuget.samboy.dev/v3/package/stablenamedotnet/0.1.0-development.1785/stablenamedotnet.0.1.0-development.1785.nupkg) | `lib/netstandard2.0/StableNameDotNet.dll` |

   В сборках новее be.794 это может быть уже исправлено, тогда этот шаг не нужен.
3. Один раз запусти игру без модов и дождись меню. Первый запуск идёт около минуты.
4. Скачай `NR.PhoneTrackPicker-x.y.z.zip` из [Releases](../../releases) и распакуй в папку игры.
5. Запускай игру.

Удалить мод: удали папку `BepInEx/plugins/NR.PhoneTrackPicker`.

### Настройки

`BepInEx/config/nr.phonetrackpicker.cfg`: `MessagesKey` — клавиша сообщений (`Alpha0` = 0, `None` = выключить), `Verbose` — подробный лог. `HoldSeconds` из версии 1.0.0 больше не используется.
