<p align="center"><img src="assets/rally-recharged.png" width="128" height="128" alt="Rally Recharged"></p>

# Rally Recharged

An unofficial Windows mod for the English PC release of **Pac-Man World Rally**.
Configure a modern display, calibrate a gamepad and switch menu prompts while playing.

**Version 0.2.0 (public preview)** lets P1 through P4 select controllers by name.
Click **Identify** beside a player and press a button on their controller.
One player can use the keyboard. Selecting an assigned device swaps the two rows.
Choose **Auto All** for the game's original routing. See the
[multiplayer test checklist](docs/MultiplayerTesting.md) for confirmed results and pending tests.

## Install and play

Download the Windows ZIP from [Releases](https://github.com/luisbrasil/RallyRecharged/releases).
Back up your profile and game folder. Extract the ZIP separately, then copy only
`Rally Recharged.exe` next to your own supported `PMR.exe` and `Intrface.xpc`.
See the [player guide](docs/PlayerGuide.txt) for the supported executable hash.

### Optional multiplayer support

Solo play works without DeMoPEx. Rally Recharged is compatible with
[DeMoPEx 1.1.3 Random Edition by Super M 795](https://gamebanana.com/mods/587432).
Install it separately for split-screen and LAN multiplayer. For online play over
a virtual LAN, follow the DeMoPEx author's instructions. We have not tested online play.
Rally Recharged assigns input devices and does not provide an online service.

## Build from source

1. Install the [build prerequisites](docs/Building.md). No game files are needed to compile.
2. Run `build.cmd` from the repository root. It runs the smoke tests before compiling the launcher.
3. Back up your profile. Copy only `dist/Rally Recharged.exe` next to your own `PMR.exe` and `Intrface.xpc`.
4. Launch Rally Recharged, choose your display settings and select **Play**.

Read the [player guide](docs/PlayerGuide.txt) for controls, troubleshooting and removal.
Check [security notes](SECURITY.md) before running the launcher.

## Current features

- Monitor names, supported modes up to 3840 × 2160, fullscreen, windowed and borderless output.
- Keyboard bindings, gamepad calibration and display settings saved between sessions.
- Keyboard, Xbox-style and PlayStation-style confirm/back symbols in supported menus.
  The mod updates game textures directly. Recognition depends on the font and controller driver.
- Local input status report and a backup of the previous settings file.

In local Circuit with 2-4 players, the highest-ranked human represents the active
profile. A player confirmed that P1's Grape gold in a two-player game persisted
after restarting in the internal 0.2.0 build. Other winners and larger groups still
need in-game confirmation. See [Circuit testing](docs/Progression.md).

## How it works

The [C# launcher](src/launcher/Launcher.cs) checks the exact game executable, then creates
a local variant for the chosen input and display modes and extracts the [32-bit graphics module](src/graphics/Rally.cpp).
The module forwards OpenGL and GLU calls, recognizes compatible font textures and responds
to input changes. [Python](tools/assets.py) generates the artwork at build time.

## Contributing and license

See [Contributing](CONTRIBUTING.md) and the [changelog](CHANGELOG.md).
The mod source is licensed under [GPL-3.0-only](LICENSE). This license covers the mod's own
code and artwork. The original game, trademarks and other third-party material remain the
property of their respective owners. No game files are included. This project is independent
of the original developers and publisher.
