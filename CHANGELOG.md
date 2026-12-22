# Changelog

## Unreleased

## [0.2.0](https://github.com/luisbrasil/RallyRecharged/compare/v0.1.0...v0.2.0) - 2026-12-22 - Local Multiplayer Preview

### Added

- **Circuit** — In local races with two to four players, the highest-ranked
  human now represents the active profile. If a CPU driver wins and P3 finishes
  second, P3 earns silver. The game still applies its usual rules for personal
  bests and cup unlocks. [#3](https://github.com/luisbrasil/RallyRecharged/pull/3)
- **Controls** — P3 and P4 can now select a controller by name or use
  **Identify**. Any one of the four players can use the keyboard. Choosing
  another player's device swaps the two assignments.
  [#4](https://github.com/luisbrasil/RallyRecharged/pull/4)

### Changed

- **Launcher** — **Auto** now fills one player slot at a time while keeping
  manual choices. Choose **Auto All** to restore the game's original routing.
  When upgrading from v0.1.0, P1 and P2 keep their assignments and P3 and P4
  start on **Auto**. [#4](https://github.com/luisbrasil/RallyRecharged/pull/4)

### Upgrading and testing

Close the game and launcher, back up the game folder and profile, then replace
only `Rally Recharged.exe`. This preview uses separate helper files from the
internal test builds. [#5](https://github.com/luisbrasil/RallyRecharged/pull/5)

Install [DeMoPEx](https://gamebanana.com/mods/587432) separately for split-screen.
Only new local Circuit results count. Earlier wins and network races are excluded.

In a two-player test, P1's Grape Cup gold remained in the Hall of Fame after
a restart. Wins by other players, larger groups and multiple physical controllers
still need [in-game verification](docs/MultiplayerTesting.md).

## 0.1.0 - First public preview

- Choose a display, resolution up to 4K and window mode.
- Switch menu prompts automatically between keyboard and supported controllers.
- Assign local players by device name and identify connected controllers.
- Support solo play without DeMoPEx and local input assignment with DeMoPEx.

## Internal builds before the first release

The following numbers identified test builds. Public versioning starts at 0.1.0.

### 1.2.2 - Testing
- Pick two named gamepads or one gamepad and a keyboard.
- Identify controllers by pressing a button and remember assignments by DirectInput instance ID.
- Detect device changes in the launcher and block missing assignments at launch.

### 1.2.1 - Testing
- Correct the eight-byte keyboard map offset for Player 2 in mixed input mode.
- Test the full index calculation for both keyboard owners.

### 1.2.0 — Testing
- Assign one keyboard and one gamepad to separate local players in either order.
- Remember the selection independently of display and control settings.
- Keep the original input routing available through Auto.

### 1.1.3-dev
- First standalone source tree under the Rally Recharged name.
- Use the yellow pixel R with a checkered stem for the launcher and repository.
- Generate the icon and prompt graphics from source.
- Recognize supported font variants by compact fingerprints.
- Add Windows build instructions, automated smoke tests and a CI workflow.

## Private development history
- 1.1.2 — Detect menu fonts uploaded through GLU and count input changes.
- 1.1.1 — Move device polling away from rendering to reduce frame stalls.
- 1.1.0 — Introduce automatic input prompts.
- 1.0.x — Introduce the display launcher, window modes and controller settings.

Earlier builds and personal backups are not part of this repository.
