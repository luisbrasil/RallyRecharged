# Changelog

## Unreleased

## [0.2.0](https://github.com/luisbrasil/RallyRecharged/compare/v0.1.0...v0.2.0) - Multiplayer preview

### Added

- Assign controllers by name or use **Identify** for P1 through P4.
  Any one player can use the keyboard. Selecting a device already in use
  swaps the two assignments.
- Local Circuit races with two to four players can now count toward the
  active profile. The highest-ranked human supplies the result. A CPU win
  still prevents gold. The game keeps its usual medal, record and unlock rules.

### Changed

- **Auto** now fills individual slots from available devices. Choose
  **Auto All** to restore the original device routing for everyone.
- Existing P1 and P2 assignments carry over. P3 and P4 start on Auto.

### Upgrading and testing

Back up the game folder and profile, close the game and replace only
`Rally Recharged.exe`. The public build uses its own generated files.
Earlier internal builds labeled 0.2.0 and 0.2.1 are included in this preview.

Install [DeMoPEx](https://gamebanana.com/mods/587432) separately for split-screen.
Progress applies to new local results only. Network games are excluded.
A two-player P1 gold persisted after restart in testing. Larger groups,
other winners and physical controller combinations still need
[manual testing](docs/MultiplayerTesting.md).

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
