# Phone Track Picker for NIGHT-RUNNERS

Pick any track of the current playlist right on the in-game phone.
A 5-row track list appears under the player controls as soon as you raise the phone — scroll it with the arrow keys and press Enter to play.

> **Game version:** 3.3.12 (Private Alpha) · **Loader:** BepInEx 6 IL2CPP, a build **newer than be.794** (see [Installation](#installation))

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

1. Install **BepInEx 6 (IL2CPP, x64)**: <https://builds.bepinex.dev/projects/bepinex_be>
   Unzip it into the game folder (next to `NIGHT-RUNNERS PRIVATE ALPHA.exe`) and launch the game once.
   **be.794 and older do not work with game 3.3.12:** they cannot read its IL2CPP metadata (v111). The fix is in progress in Cpp2IL: [SamboyCoding/Cpp2IL#646](https://github.com/SamboyCoding/Cpp2IL/pull/646).
2. Download `NR.PhoneTrackPicker-x.y.z.zip` from [Releases](../../releases) and unzip it into the game folder.
3. Launch the game.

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

> **Версия игры:** 3.3.12 · **Загрузчик:** BepInEx 6 IL2CPP, сборка **новее be.794** (см. «Установка»)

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

1. Установи **BepInEx 6 (IL2CPP, x64)**: <https://builds.bepinex.dev/projects/bepinex_be>. Распакуй в папку игры и один раз запусти игру.
   **be.794 и старше с игрой 3.3.12 не работают:** они не читают её метаданные IL2CPP (v111). Исправление готовится в Cpp2IL: [SamboyCoding/Cpp2IL#646](https://github.com/SamboyCoding/Cpp2IL/pull/646).
2. Скачай `NR.PhoneTrackPicker-x.y.z.zip` из [Releases](../../releases) и распакуй в папку игры.
3. Запускай игру.

Удалить мод: удали папку `BepInEx/plugins/NR.PhoneTrackPicker`.

### Настройки

`BepInEx/config/nr.phonetrackpicker.cfg`: `MessagesKey` — клавиша сообщений (`Alpha0` = 0, `None` = выключить), `Verbose` — подробный лог. `HoldSeconds` из версии 1.0.0 больше не используется.
