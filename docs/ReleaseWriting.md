# Writing Rally Recharged releases

Use English throughout. Follow the [version policy](../AGENTS.md) for tags and
preview status. Prepare the [changelog](../CHANGELOG.md) first, then select
the highlights for GitHub. Keep both in the release PR for review, using the
PR description for the proposed GitHub notes.

## GitHub Releases

1. **Put the Windows ZIP first.** Use the title "Rally Recharged vX.Y.Z"
   with an optional short theme. Mark previews in GitHub and in the text.
   Link directly to this tag's ZIP. Explain that the source archives are for
   building the mod. Keep requirements and any migration warning next to the
   download so players see them before replacing files.
2. **Explain what players can do now.** Open with the biggest change since
   the previous public version. Choose up to three highlights. Mention the
   exact menu label or setting needed to try each one. For a small fix,
   a single sentence about the symptom and who was affected is enough.
3. **Call out limits where they matter.** Distinguish local split-screen
   from network play. Identify optional dependencies separately and say
   which features require them. Link to the test checklist for unverified
   combinations. Report performance gains only with comparable measurements,
   hardware, settings and a baseline version.
4. **Offer more detail below the highlights.** Link to the tagged changelog,
   guide, security notes, checksum and comparison. For a large release, put
   the detailed categories in a collapsible section drawn from the same
   changelog entry. Keep upgrade warnings visible. Credit contributors by
   public handle when relevant.

### Release template

Replace all braces, use the actual asset names and omit empty sections.
Use absolute links in the release body. The examples assume the current
Windows ZIP naming scheme.

```markdown
## [Download Rally Recharged v{version} for Windows](https://github.com/luisbrasil/RallyRecharged/releases/download/v{version}/RallyRecharged-{version}-Windows.zip)

{Preview or stable} · Requires your own supported English PC copy.
The source archives are for developers.

**Install or update** — Back up your profile and close the game. Extract the
ZIP separately and copy only `Rally Recharged.exe` beside `PMR.exe` and
`Intrface.xpc`. {Mention any additional migration steps or compatibility changes.}

## Highlights

{One sentence about the most useful change.}

- **{Feature}** — {What changed and how to use it.}
- **{Fix}** — {Who encountered the issue and what now works.}

## Compatibility and testing

{Required add-ons for specific modes, confirmed results and remaining limits.}
[Pending tests](https://github.com/luisbrasil/RallyRecharged/blob/v{version}/docs/MultiplayerTesting.md)

## Details

[Changelog](https://github.com/luisbrasil/RallyRecharged/blob/v{version}/CHANGELOG.md) ·
[Compare versions](https://github.com/luisbrasil/RallyRecharged/compare/v{previous}...v{version}) ·
[Player guide](https://github.com/luisbrasil/RallyRecharged/blob/v{version}/docs/PlayerGuide.txt) ·
[Security](https://github.com/luisbrasil/RallyRecharged/blob/v{version}/SECURITY.md) ·
[SHA-256](https://github.com/luisbrasil/RallyRecharged/releases/download/v{version}/SHA256SUMS.txt)
```

## CHANGELOG.md

- Keep **Unreleased** first, followed by published versions in reverse order.
  Use the publication date in YYYY-MM-DD format. Compare against the previous
  public tag. Combine internal iterations into the final behavior.
- Use **Added**, **Changed**, **Fixed** and **Removed** in that order when
  applicable. Group player-facing items first. Put tooling, builds, tests
  and documentation under **Development** when worth recording.
- Begin each entry with a concrete area such as **Controls**, **Display**,
  **Circuit** or **Launcher**. Describe one outcome per bullet and link the
  relevant PRs. Combine related commits. Omit merge messages and empty headings.
- Flag breaking changes and explain the action required both here and near
  the download. Include **Upgrading and testing** for migration, limitations
  and remaining checks. Distinguish simulation from in-game confirmation.

### Changelog template

```markdown
## [{version}](https://github.com/luisbrasil/RallyRecharged/compare/v{previous}...v{version}) - {YYYY-MM-DD} - {Theme}

### Added

- **{Area}** — {New capability and where to find it.} ([#{number}](https://github.com/luisbrasil/RallyRecharged/pull/{number}))

### Changed

- **{Area}** — {Old behavior, new behavior and any action required.}

### Fixed

- **{Area}** — {Specific symptom resolved and affected setup.}

### Upgrading and testing

{What carries over, what to back up and which checks remain.}
[Multiplayer test checklist](docs/MultiplayerTesting.md)
```

### Example of the same change at two levels

**Release highlight**

Playing with identical gamepads? Click **Identify** beside a player, then
press a face button on the controller you want to assign.

**Changelog entry**

- **Controls** — P3 and P4 can now select a named controller or use
  **Identify**. One keyboard can be assigned to any player.
  ([#4](https://github.com/luisbrasil/RallyRecharged/pull/4))

## Final review

Check that the draft and changelog agree on version, supported modes, installed
files and known limitations. Verify each PR reference and remove placeholders.
After publishing, open the tagged links and verify the download against the
published checksum. Keep game assets, private paths and personal emails out
of the release.
