# Building on Windows

Use Windows 10 or 11 x64, Visual Studio 2022 Build Tools with Desktop development
with C++, the MSVC x86 tools and Windows SDK, .NET Framework 4.8 and Python 3.10+
available as python. Use a short, writable checkout path. Administrator access is unnecessary.

Run from PowerShell in the repository root:

```powershell
.\build.cmd
Get-FileHash '.\dist\Rally Recharged.exe' -Algorithm SHA256
```

The x86 toolset includes MASM. The build assembles src/progression/Circuit.asm,
checks its COFF section with tools/circuit.py and embeds the resulting routine.
For optional isolated progression tests, install unicorn==2.1.4 in a Python
virtual environment and run `python tests/circuit.py` after building.
The tests use synthetic standings and do not require game files.

The script locates Visual Studio with vswhere, selects x86 and generates all artwork in
build/. It links Rally02R.dll (including src/input/Controllers.cpp) against the Windows SDK, runs tests/Smoke.cpp, then embeds
the DLL, icon and default bindings in the launcher with the .NET Framework compiler.
The tests cover input transitions, controller classification, generated symbol coverage,
blank texture rejection and 76 exported functions. AssignmentTests.cs checks twenty device pairs, reconnect order, routing offsets and session filenames. The launcher targets x86 to call the DirectInput functions in the same DLL. No game process is started.

## Runtime compatibility

Only PMR.exe with SHA-256
`A017C5EC378B83474F57F496638F3A4D144ADD1F54F314E0D1E120FCAC923F4C`
is supported. A mismatch stops setup. The launcher verifies generated executables
and refuses to overwrite a different helper with the same name. Test in a separate
game directory and keep a profile backup. The profile is shared across installations.

## Before tagging a release

- Build a fresh checkout. Record the compiler version and artifact hashes.
- Manually test both player input families, keyboard fallback, controller reconnect,
  all window modes, profile preservation and display restoration on exit.
- Check the supported original font and legacy static A/B installations.
- Review security reports. Never ship modified game executables, private fixtures or saves.
- Publish the complete corresponding source, including build scripts and license, alongside
  any binaries. The workflow builds and tests only. It cannot publish a release.
