# Rally Recharged project guidelines

## 1. Respect copyright first

Start every change by checking where the material comes from and whether we
have permission to use, modify and distribute it as planned. Apply this rule
to code, artwork, audio, documentation, tests, build outputs and releases.

- Prefer original implementations, original artwork and synthetic test data.
  For third-party material, record the source, author, license or permission
  and required notices. Check compatibility with the project's GPL-3.0-only
  license before incorporating it. Preserve applicable third-party notices.
- Keep the game separate. Require players to supply their own copy. Never
  commit or distribute original or modified game executables, archives,
  extracted assets or copies embedded in source arrays or generated files.
- Document compatibility findings in our own words. Keep disassembly,
  decompiler output and private game samples outside the repository. Explain
  observed behavior and write independent implementations.
- Use original branding for the launcher and project. Use the game's title
  to identify compatibility and make the project's unofficial status clear.
  Avoid official logos, character artwork and any suggestion of endorsement.
- Before sharing, inspect the staged changes, generated resources and actual
  release archive. Check that a clean checkout builds without game files.
  Keep private backups and local test fixtures out of published artifacts.

If rights are unclear, leave the material out and use an original substitute
where possible. Flag the specific uncertainty for the maintainer before
including it. Continue work on unaffected parts of the project.

## 2. Preserve individual Git authorship

Use the contributor's configured Git identity for new commits. For work on
behalf of the maintainer, use the repository-local identity linked to
@luisbrasil and the account's GitHub noreply address. Keep personal email
addresses private and leave global Git settings unchanged.

Check the author and committer before publishing. Never substitute a generic
project identity or assign another contributor's work to the maintainer.
Preserve original authors and co-author credits when integrating changes.
Get explicit approval before rewriting published history.

## 3. Use Conventional Commits

Write every commit subject in English using a lowercase type, a colon, a
space and a short imperative description. Choose the type by intent.

- `feat: add player assignment to the launcher` for new features.
- `fix: prevent keyboard input from controlling both players` for bug fixes.
- `chore: update contributor guidelines` for maintenance and tooling.

Keep unrelated changes in separate commits. Check the subject and the staged
diff before committing. Apply this convention to new commits only.

## 4. Use one branch per feature and require approval to merge

1. Start each feature, independent fix or maintenance task on its own branch
   from the latest `main`. Keep related tests, documentation and review fixes
   on that branch. Start a separate branch for unrelated work.
2. Test the change and push only the working branch. Never commit or push
   directly to `main`.
3. Always open a pull request targeting `main`. Describe the changes, test
   results and any remaining manual checks. Share the PR link with @luisbrasil.
4. Leave the PR open until @luisbrasil explicitly authorizes merging that PR.
   Passing checks, a clean merge and permission to push or open a PR do not
   count as merge approval. Do not enable auto-merge.

## 5. Version public releases and maintain the changelog

- Start from the latest published version. Use MAJOR.MINOR.PATCH and prefix
  public Git tags with `v`. Before 1.0, increment MINOR for new features
  and PATCH for fixes to an existing public version. Reset PATCH to zero
  when MINOR changes. Reserve 1.0.0 for the first stable release.
- After 1.0, increment MAJOR for breaking changes, MINOR for compatible
  features and PATCH for compatible fixes.
- Label internal builds for the upcoming version, for example
  `0.3.0-alpha.1`, `0.3.0-alpha.2`, `0.3.0-beta.1`. Keep numeric Windows
  assembly versions valid and show the suffix in the launcher and reports.
  Internal builds do not consume public patch numbers.
- Use the GitHub pre-release flag for public previews, including plain
  numeric tags such as `v0.2.0`. Never retag an existing release.
- Track pending changes under Unreleased in CHANGELOG.md. Before publishing,
  group them by player-visible change under one entry for the public version.
  Include upgrade instructions, limitations and a link to pending tests.
  Use English for the changelog, release notes and packaged guide.
- Align the launcher, diagnostics, guide, release title, tag and archive
  version. Keep generated filenames distinct from earlier test builds.
  Build from the reviewed tree, run tests, inspect and scan the archive,
  publish its SHA-256 and verify the public download against it.

## 6. Write release notes for players and keep a detailed changelog

Follow the [release writing guide](docs/ReleaseWriting.md) for every public
preview and stable release. Lead with the Windows download and player
highlights. Keep the dated, categorized change list in CHANGELOG.md and
link to the tagged entry from GitHub. Separate confirmed behavior from
pending hardware tests. Use the templates in the guide before publishing.
