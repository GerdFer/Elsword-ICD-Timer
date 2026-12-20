# Elsword-ICD-Timer

An internal cooldown (ICD) overlay for Elsword.  
Based on [UnovaEls/Epsilon](https://github.com/UnovaEls/Epsilon)

## In-Game Preview

The overlay sits cleanly right beneath Elsword's native buff bar in either vertical or horizontal layout:

| Vertical Layout (Idle / Ready / Waiting) | Horizontal Layout (Active Cooldowns) |
| :---: | :---: |
| <img src="docs/overlay-vertical.png" alt="Vertical layout showing Raid Pattern idle, Night Parade ready, The Setting Sun ready, and Transcendence waiting" width="380" /> | <img src="docs/overlay-horizontal.png" alt="Horizontal layout showing Raid Pattern at 5s warning, Night Parade at 6s on cooldown, The Setting Sun at 43s running, and Transcendence at 19s running" width="380" /> |
| *Top to bottom: **Raid Pattern** (dimmed = idle), **Night Parade** (orange = READY), **The Setting Sun** (cyan = READY), **Transcendence** (dimmed = WAITING).* | *Left to right: **Raid Pattern** (`5 s`, yellow low-time warning), **Night Parade** (`6 s`, red cooldown icon), **The Setting Sun** (`43 s`, red running icon), **Transcendence** (`19 s`, full-colour running icon).* |

## Key Changes from Original Epsilon

- **Reworked Timer Engine:** Replaced the original timer classes with a monotonic `Stopwatch`-based engine supporting `Waiting`, `Ready`, `Running`, and `Paused` states.
- **Updated Timers:**
  - Replaced **Freed Shadow** with a manual **Raid Pattern** countdown timer (default `180 s` Owen's 150x Sword Fall For Example, configurable).
  - Updated **Night Parade** to behave as a true ICD (only the first Special Active starts it; subsequent skills and title swaps do not reset or stop it).
  - Updated **The Setting Sun** duration to `60 s` with simultaneous title-swap tolerance (`SwapSyncWindowMs`).
  - Updated **Transcendence** to start in a `WAITING` state until the first awakening, with quick-press recalibration, long-press reset, and pause/resume support.
- **Frameless Game-Style Overlay:** Removed solid background boxes in favor of crisp 40×40 icons (including dedicated cooldown icons for Night Parade and The Setting Sun), corner countdown text with black outlines, resizable icons (`16–96 px`), and Horizontal/Vertical layouts.
- **Visibility & Reliability:** Added **Show Outside Game Window** (for screenshots/OBS recording), session-only **Hide Overlay** toggle, automatic migration of legacy `config.json` files, `epsilon.log` diagnostics, and a `publish.bat` release script.

## Timers

The overlay has no background—just the game-style icon for each timer, with the countdown in the bottom-right corner (white, turning yellow in the last seconds).

| Timer | Duration | Behaviour | Icon States |
| --- | --- | --- | --- |
| **Raid Pattern** | `180 s` (configurable) | Manual single countdown. `RaidPatternKey` starts it; pressing it again restarts it. No auto-repeat. | Dimmed = idle, full colour = counting |
| **Night Parade ICD** | `25 s` | The first Special Active skill under Night Parade starts the ICD. Later skills do not reset it, and title swaps do not stop it. | Normal = READY, red = on cooldown |
| **The Setting Sun** | `60 s` | Awakening under the title (re)starts it, including an awakening pressed almost simultaneously with the title swap. | Normal = READY, red = running |
| **Transcendence** | `20 s` (auto-repeat) | Starts dimmed (`WAITING`) until the first awakening. Subsequent awakenings are ignored. | Dimmed = waiting, full colour = running, grayscale = paused |

### Special Controls

- **`ResetTranscendenceKey`** has two actions:
  - **Quick press:** Restarts Transcendence from the full `20 s` (useful for recalibration).
  - **Long press** (hold for `LongPressMs`, default `500 ms`): Returns Transcendence to `WAITING` (use when returning to lobby).
- **`TranscendenceToggleKey`:** Plain press pauses or resumes Transcendence (useful during stage transitions/loading).
- **`SwapSyncWindowMs`** (default `300 ms`, set `0` to disable): Time window in which a skill/awakening and a title swap are treated as simultaneous.

## Overlay & Tray Menu

Right-click the system tray icon to adjust layout and visibility:

- **Allow Relocation:** Unlock and drag the overlay to your preferred screen position.
- **Vertical Layout:** Switch between a horizontal row and a vertical column.
- **Icon Size:** Increase/decrease icon size (`16` to `96 px`) or reset to default (`32 px`).
- **Show Outside Game Window:** Keep the overlay visible when Elsword is not the active window (useful for full-screen screenshots and recordings). It still hides while the game is minimized or being moved/resized.
- **Hide Overlay:** Temporarily hide or show the overlay for the current session. `ToggleOverlayKey` (default `NumPad0`, or `None` to disable) performs the same action.

Layout preferences are saved in `config.json` as `BuffOrientation` (`Horizontal` / `Vertical`), `BuffIconSize`, and `ShowOutsideGame`.

## Configuration & Hotkeys

All settings live in `config.json` next to the executable. **Close the application before editing `config.json`** so your changes are not overwritten.  
Key values use `System.Windows.Forms.Keys` names (e.g., `Q`, `D6`, `NumPad1`, `F5`, `LControlKey`, `RControlKey`, `Up`, `None`).

> **Note:** The bundled `release-config/config.json` contains a sample keybind preset. Edit it to match your in-game Elsword controls and window title prefix before playing.

| Setting | Purpose |
| --- | --- |
| `ElswordTitle` | Prefix of the Elsword window title used to attach the overlay (e.g., `[DX11][x64] Elsword` or `Elsword`) |
| `SpecialActiveSkillKeys` | Special Active skill keys (starts Night Parade ICD) |
| `AwakeningKeys` | Awakening keys (starts Transcendence and The Setting Sun) |
| `TitleSwapKey` | Key used to open the title swap selector |
| `NightParadeArrowKey`, `TheSettingSunArrowKey`, `OtherTitleArrowKeys` | Arrow keys mapped to each title slot |
| `RaidPatternKey` | Start or restart the Raid Pattern timer |
| `RaidPatternDurationSeconds` | Duration of the Raid Pattern timer in seconds (default `180`) |
| `ResetTranscendenceKey` | Quick press: restart Transcendence from `20 s`. Long press: return to `WAITING` |
| `TranscendenceToggleKey` | Pause or resume Transcendence |
| `ToggleOverlayKey` | Hide or show the overlay for the current session (`None` to disable) |
| `LongPressMs` | Hold duration in milliseconds for a long press (`150–3000`, default `500`) |
| `SwapSyncWindowMs` | Grace window in milliseconds for simultaneous skill/awakening and title swap (default `300`) |
| `BuffOrientation`, `BuffIconSize`, `ShowOutsideGame` | Saved overlay layout and visibility preferences |

Missing settings automatically fall back to defaults, and legacy `FreedShadowArrowKey` entries from older Epsilon configs are migrated into `OtherTitleArrowKeys` on load.

## Building from Source

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
2. Run `publish.bat`.
3. The build outputs `release\Epsilon.Alpha.exe` and `release\config.json`.

Running the published executable requires the **.NET 8 Desktop Runtime** (Windows x64).

## Troubleshooting

- **App fails to start or behaves unexpectedly:** Check `epsilon.log` created next to the executable for startup steps and error details.
- **Overlay does not appear in-game:** Verify that `ElswordTitle` in `config.json` matches the beginning of your Elsword client's window title, and ensure the game is running in Borderless Windowed / Windowed mode.

## Credits & License

- Original **Epsilon** project by [UnovaEls](https://github.com/UnovaEls/Epsilon).
- Licensed under the **MIT License** — see [`LICENSE.txt`](LICENSE.txt) for details.
