# Phone Track Picker for NIGHT-RUNNERS

Pick any track of the current playlist right on the in-game phone.
A 5-row track list appears under the player controls — scroll it with the arrow keys and press Enter to play.

> **Game version:** 3.1.11 (Private Alpha) · **Loader:** BepInEx 6 IL2CPP (be.788+)

Works great together with [Custom Music](https://github.com/K4ice/NR.CustomMusic) — your own tracks show up in the list too. Each mod also works on its own.

[Русская версия ниже](#русский)

---

## Controls

| Key | Phone closed | Phone open |
|---|---|---|
| **↑ hold** (~0.35 s) | open the phone | close the phone |
| **↑ tap** | — | move selection up |
| **↓ tap** | as usual | move selection down |
| **Enter** | as usual | play the selected track |
| **← ← / → →** | as usual | as usual (previous / next track) |

- The phone now opens on **hold** instead of a tap, so short taps can scroll the list.
- The currently playing track is marked with ▶, the selected one is highlighted.
- The list follows the current playlist: garage, streets, meetspot or race.
- While the phone is used by the game itself (calls, messages, story) the mod does nothing — Enter and arrows work as in the vanilla game.
- The phone key follows your in-game key binding.

## Installation

1. Install **BepInEx 6 (IL2CPP, x64)**, build **be.788 or newer**: <https://builds.bepinex.dev/projects/bepinex_be>
   Unzip it into the game folder (next to `NIGHT-RUNNERS PRIVATE ALPHA.exe`) and launch the game once.
2. Download `NR.PhoneTrackPicker-x.y.z.zip` from [Releases](../../releases) and unzip it into the game folder.
3. Launch the game.

To uninstall, delete `BepInEx/plugins/NR.PhoneTrackPicker`.

## Configuration

`BepInEx/config/nr.phonetrackpicker.cfg` (created after the first launch):

| Setting | Default | Description |
|---|---|---|
| `HoldSeconds` | `0.35` | How long to hold the phone key to open/close the phone. |
| `Verbose` | `false` | Detailed logging for troubleshooting. |

## Troubleshooting

Open `BepInEx/LogOutput.log` and look for lines with `[Phone Track Picker]`. For a bug report, set `Verbose = true`, reproduce the problem and attach the log.

Unlike Custom Music, this mod hooks the game's input and phone UI, so a game update may break it. If the phone behaves oddly after an update, remove the mod folder and wait for an update.

## Building from source

Requirements: .NET SDK 6+ and the game with BepInEx launched at least once (it generates `BepInEx/interop`).

```
copy GameDir.props.example GameDir.props   # then set your game path inside
dotnet build
```

The DLL is copied into the game's `BepInEx/plugins/NR.PhoneTrackPicker` automatically. `package.ps1` builds the release zip.

- `PhoneInput.cs` — input hooks (hold-to-open, blocking keys while the list is open)
- `TrackPicker.cs` — selection logic and playing the chosen track
- `PhoneListView.cs` — the list on the phone screen

## License

[MIT](LICENSE). Unofficial fan mod, not affiliated with the developers of NIGHT-RUNNERS.

---

## Русский

Выбор любого трека текущего плейлиста прямо на телефоне в игре. Под кнопками плеера появляется список из 5 треков: листаешь стрелками, Enter включает.

> **Версия игры:** 3.1.11 · **Загрузчик:** BepInEx 6 IL2CPP (be.788+)

Хорошо работает вместе с [Custom Music](https://github.com/K4ice/NR.CustomMusic): твои треки тоже появятся в списке. Каждый мод работает и сам по себе.

### Управление

| Кнопка | Телефон закрыт | Телефон открыт |
|---|---|---|
| **↑ зажать** (~0,35 с) | открыть телефон | закрыть телефон |
| **↑ коротко** | — | выбор вверх |
| **↓ коротко** | как обычно | выбор вниз |
| **Enter** | как обычно | включить выбранный трек |
| **← ← / → →** | как обычно | как обычно (переключение трека) |

Текущий трек отмечен ▶, выбранный подсвечен. Когда телефоном пользуется сама игра (звонки, SMS, сюжет), мод ничего не перехватывает.

### Установка

1. Установи **BepInEx 6 (IL2CPP, x64)**, сборку **be.788 или новее**: <https://builds.bepinex.dev/projects/bepinex_be>. Распакуй в папку игры и один раз запусти игру.
2. Скачай `NR.PhoneTrackPicker-x.y.z.zip` из [Releases](../../releases) и распакуй в папку игры.
3. Запускай игру.

Удалить мод: удали папку `BepInEx/plugins/NR.PhoneTrackPicker`.

### Настройки

`BepInEx/config/nr.phonetrackpicker.cfg`: `HoldSeconds` — сколько держать ↑ для открытия телефона, `Verbose` — подробный лог.
