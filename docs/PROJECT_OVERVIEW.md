# WTMM (Wartales Mod Manager) — Project Overview

**English** · [한국어](PROJECT_OVERVIEW.ko.md)

> **v0.4.0 · Written: 2026-12-02 · Updated: 2026-12-05**
> Based on: JACKOB's Wartales Mod Launcher v0.3.0 (forked with the original author JACKOBTHATSME's permission)
> Maintained by: legbreaker

This document is a developer-oriented overview of WTMM's design, structure and safety model. For end-user instructions, see [UserGuide.txt](../UserGuide.txt) (English) / [사용안내.txt](../사용안내.txt) (Korean).

---

## 1. Project overview

### 1.1 What is WTMM?

**WTMM** stands for **Wartales Mod Manager**. It is an **offline mod manager** for **Wartales**, an indie game by Shiro Games.

For years after release, Wartales had no proper mod launcher or manager, so modders had to manually open up `res.pak` and repeat backups and restores on every game update. WTMM was built to remove that pain.

### 1.2 Core principles

| Principle | Description |
|---|---|
| **Fully offline** | No internet connection required. No mod downloads, update checks or telemetry |
| **Transactional safety** | Mod application is treated like a transaction. Failures roll back to the previous state |
| **Deterministic rebuild** | Always rebuilds checked mods on top of a clean baseline, so toggling mods is always safe |
| **Portable** | All data lives next to `WTMM.exe`. Move or delete the whole folder freely |
| **Non-invasive to the game folder** | Mod ZIPs live in `WTMM\mods`, not in the game folder. The game stays vanilla |

### 1.3 Relationship to the original

WTMM is a fork of **JACKOB's Wartales Mod Launcher** v0.3.0 by **JACKOBTHATSME**.

- The original package format (`JACKOB_WARTALES_MOD_V1`), safety model and binary-delta system are **kept as-is**, so existing mods remain compatible.
- What WTMM v0.4.0 adds or improves: portable data layout, mods-folder auto-scan, per-mod toggles, conflict detection, Korean/English UI toggle, tolerance for Wartales' non-standard markup (such as `<::color0::>`), and **`entryBinaryDelta`, a journaled binary delta for entries inside `res.pak`**. The two capabilities the original launcher lacked (precise patching and markup tolerance) are described in [MOD_AUTHOR_GUIDE.md](MOD_AUTHOR_GUIDE.md).

---

## 2. Key features

### 2.1 Mod management

- **mods-folder auto-scan**: automatically lists `WTMM\mods\*.zip`
- **Per-mod checkboxes**: turn each mod on or off. Only checked mods are applied
- **Drag & drop**: dropping a mod ZIP onto the window copies it into the `mods` folder
- **Mod info panel**: shows the selected mod's name, version, author and description

### 2.2 Deploy and safety

- **Deterministic rebuild**: builds the result by stacking only the checked mods, in install order, on top of a clean baseline
- **Apply notices**: Deploy first shows a **confirmation** listing the mods that will be applied and removed (with a "game files will be modified" warning and a restore hint), then a **result** summary (applied/removed counts and a restart reminder). Strings are provided in Korean and English
- **Conflict detection**: warns only when enabled mods actually change the same unit — a CDB record/field, an XML node/xpath, a whole replaced entry or external file, or an overlapping binary byte range. Merely touching the same PAK entry does not warn if the content does not overlap
- **Verify**: checks the integrity of launcher-managed files
- **Restore Vanilla**: restores all launcher-managed files to their original baseline

### 2.3 Game-update recovery (inherited from v0.3.1)

When Wartales is updated and the baseline changes, the launcher stops before touching game files and offers a safe recovery path. The recovery action **does not modify** `res.pak` or any game file; it archives the previous launcher state as a timestamped backup and starts with a fresh state.

### 2.4 Localization

- One-click **Korean / English** UI toggle (button in the top right)
- The chosen language is saved in `settings.json`
- Wartales' non-standard XML markup (`<::color0::>` etc.) is handled tolerantly by `xmlMerge`/`externalXmlMerge`, so Korean text patches apply correctly
- `<::…::>` tokens are **masked** to safe placeholders before parsing and **restored** in the output. A strict parser such as the original launcher cannot merge these files at all. Principle and usage: [MOD_AUTHOR_GUIDE.md](MOD_AUTHOR_GUIDE.md) part 2

### 2.5 Precise binary patching (`entryBinaryDelta`, v0.4.0)

- Patches **binary entries inside `res.pak`** (HBSON `.prefab`, etc.) with a **version-guarded delta** that carries only the **changed ranges**, not the whole file
- Reuses the same delta engine (`JACKOBBD1` / `JACKOB_BINARY_DELTA_V1`) and SHA-256 guards as `externalBinaryDelta`. The baseline is the clean entry WTMM captures from `res.pak`
- If a game update changes the entry, it **aborts instead of overwriting**; overlapping edits are detected as conflicts at byte-range granularity
- Without this operation, binary entries that `cdbPatch`/`xmlMerge` cannot open would fall back to a wholesale `replaceEntry` (large, unguarded)
- Example: **Belerion sea-serpent bugfix** = a 301,827 B entry patched with a **221 B** delta (vs ~295 KB for a wholesale replacement)
- Author usage: [MOD_AUTHOR_GUIDE.md](MOD_AUTHOR_GUIDE.md) part 1

---

## 3. Portable data layout

All mutable data lives under the folder containing `WTMM.exe` (`AppRoot`).

```
WTMM\
├── WTMM.exe                      <- Executable (single-exe distribution)
├── 사용안내.txt                   <- Shipped user guide (Korean)
├── UserGuide.txt                 <- Shipped user guide (English)
├── mods\                         <- Where mod ZIPs go (configurable)
│   └── *.zip
└── data\                         <- Launcher-only data (do not touch)
    ├── settings.json             <- Game path / language / mods folder path
    └── game\                     <- State of the single game
        ├── state.json            <- Installed-mod record (JACKOB_WARTALES_LAUNCHER_STATE_V2)
        ├── packages\             <- Stored copies of applied mod ZIPs
        ├── originals\
        │   ├── pak\*.bin         <- Originals of modified res.pak entries (baseline)
        │   └── files\*.bin       <- Originals of modified external files (baseline)
        └── transactions\         <- Transaction journal (created while applying)
```

### Path resolution rules

- `AppRoot = AppContext.BaseDirectory` — points to the exe's own folder even for a single-file exe
- `DataRoot = AppRoot\data`
- `GetStateDirectory() = DataRoot\game` — no hash layer, since there is a single game
- `GetModsFolder()` = the configured value (`ModsDirectory`) or the default `AppRoot\mods`

> `GameDirectory` in `settings.json` is stored as an **absolute path**. If you move the game folder, re-select it with "Change Folder" in the launcher.

---

## 4. Source code layout

Source root: the root of this repository

| File | Role |
|---|---|
| [WTMM.csproj](../WTMM.csproj) | Project file (.NET 10, WinForms, single-exe distribution) |
| [Program.cs](../Program.cs) | Entry point. Write-permission check + main form |
| [MainForm.cs](../MainForm.cs) | The whole WinForms UI (layout, events, state refresh) |
| [Strings.cs](../Strings.cs) | Localization string table (Korean ko / English en) |
| [LauncherCore.V030.Core.cs](../LauncherCore.V030.Core.cs) | Core logic: portable paths, settings, state, apply/remove, safety checks |
| [LauncherCore.Wtmm.cs](../LauncherCore.Wtmm.cs) | v0.4.0 additions: mods-folder management, mod list, ApplyModSet, conflict detection (`DetectConflicts`, at record/node/byte granularity) |
| [LauncherCore.V030.Recovery.cs](../LauncherCore.V030.Recovery.cs) | Baseline recovery and state validation |
| [LauncherCore.V031.GameUpdateRecovery.cs](../LauncherCore.V031.GameUpdateRecovery.cs) | Game-update detection and recovery |
| [LauncherModels.V030.cs](../LauncherModels.V030.cs) | Data models (Manifest, State, Settings, etc.) |
| [LauncherPatches.V030.cs](../LauncherPatches.V030.cs) | cdbPatch / xmlMerge / replaceEntry / entryBinaryDelta application logic, Wartales markup masking/restore |
| [PakArchive.V030.cs](../PakArchive.V030.cs) | Read/write of `res.pak` (PAK\0 format). Rewrites an entry's `checksum` (adler32) when that entry is replaced |
| [BinaryDelta.V030.cs](../BinaryDelta.V030.cs) | Binary delta engine (JACKOBBD1 / JACKOB_BINARY_DELTA_V1) — shared by `externalBinaryDelta` and the in-pak `entryBinaryDelta` |
| [cli/WTMM.Cli.csproj](../cli/WTMM.Cli.csproj) | Developer CLI project. Links the core `.cs` files (no WinForms); excluded from the launcher build |
| [cli/Program.cs](../cli/Program.cs) | Developer CLI commands (`paths`/`list`/`state`/`conflicts`/`apply`/`verify`/`restore`/`inspect`) |
| [README.md](../README.md) | GitHub project overview (English) |
| [README.ko.md](../README.ko.md) | GitHub project overview (Korean) |
| [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md) | Mod package format specification (English) |
| [사용안내.txt](../사용안내.txt) | Shipped user guide (Korean) |
| [UserGuide.txt](../UserGuide.txt) | Shipped user guide (English) |
| [docs/MOD_AUTHOR_GUIDE.ko.md](MOD_AUTHOR_GUIDE.ko.md) | Mod author guide — `entryBinaryDelta` and markup tolerance (Korean) |
| [docs/MOD_AUTHOR_GUIDE.md](MOD_AUTHOR_GUIDE.md) | Mod author guide (English) |
| [docs/WTMM_CLI_GUIDE.md](WTMM_CLI_GUIDE.md) | Developer CLI guide (English) |
| [docs/WTMM_CLI_GUIDE.ko.md](WTMM_CLI_GUIDE.ko.md) | Developer CLI guide (Korean) |

### Build target

- **Framework**: `net10.0-windows` (WinForms)
- **Output**: `WTMM.exe` (AssemblyName = `WTMM`, RootNamespace = `WTMM`)
- **Version**: `0.4.0`
- **Icon**: `Assets\AppIcon\WTMM.ico`

### Developer CLI (`cli/`)

`cli/` holds `wtmm-cli`, a **developer command line** that links the launcher's core source files
directly, so it drives exactly the same apply/verify/restore logic as the GUI without any WinForms
dependency. It is **source-only** — it is not part of the release ZIP.

It lives in its own project (`cli/WTMM.Cli.csproj`), which is excluded from the launcher build via
`<Compile Remove="cli\**\*.cs" />` in `WTMM.csproj`. Build it separately:

```powershell
dotnet build cli\WTMM.Cli.csproj -c Release
```

Commands: `paths`, `list`, `state`, `conflicts`, `apply` (`--all` / `--enable` / `--retain`),
`verify`, `restore`, `inspect <mod.zip>`. Global options `--root <folder>` (redirect the portable
WTMM folder) and `--game <folder>` (scope a single invocation to a game folder) support testing
against a specific installation. See [WTMM_CLI_GUIDE.md](WTMM_CLI_GUIDE.md) for the full reference.

---

## 5. Mod package format (`JACKOB_WARTALES_MOD_V1`)

A mod is a plain ZIP with `manifest.json`, `patches/`, `assets/`, etc. at its root.

```
mod.zip
├── manifest.json
├── patches/...
├── assets/...
└── README.txt
```

### Supported operations

**Entries inside `res.pak` (using the `entry` field):**

| Operation | Description |
|---|---|
| `cdbPatch` | Edits a CastleDB JSON entry (usually `data.cdb`) by sheet + row id + path |
| `xmlMerge` | Adds or replaces selected nodes in an XML entry (tolerant of Wartales' non-standard `<::color0::>` markup) |
| `replaceEntry` | Replaces a PAK entry wholesale with package-owned bytes (no version guard) |
| `entryBinaryDelta` | Applies a **version-guarded binary delta** to a PAK entry (v0.4.0, binary files such as HBSON `.prefab`) |

> `entryBinaryDelta` (added in v0.4.0) — patches binary entries that `cdbPatch`/`xmlMerge` cannot open, carrying only the **changed ranges** instead of the whole file, and carries `expectedSha256` (baseline) / `resultingSha256` (result) guards. See [MOD_AUTHOR_GUIDE.md](MOD_AUTHOR_GUIDE.md) part 1.

**External files (using the `target` field, a game-folder-relative path):**

| Operation | Description |
|---|---|
| `externalBinaryDelta` | Applies a guarded delta to a binary file (JACKOBBD1 or JSON hunks) |
| `externalXmlMerge` | Merges nodes into an external XML file (XPath supported) |
| `externalReplaceFile` | Replaces an external file wholesale (also supports files that did not exist) |

> External `target` paths are **always relative to the game folder**. Absolute paths, `.`/`..` traversal, empty path components, and targeting `res.pak` directly are rejected.

### Manifest example

```json
{
  "format": "JACKOB_WARTALES_MOD_V1",
  "id": "author.example-mod",
  "name": "Example Mod",
  "version": "1.0.0",
  "author": "Author",
  "game": "Wartales",
  "description": "Example.",
  "minimumLauncherVersion": "0.3.0",
  "operations": [
    { "type": "cdbPatch", "entry": "data.cdb", "source": "patches/data.cdb.json" },
    { "type": "externalBinaryDelta", "target": "some-file.dat", "source": "patches/some-file.jbd" }
  ]
}
```

`minimumLauncherVersion` is optional. Packages using external-file operations (v0.3.0+) should declare `0.3.0` or newer, and packages using the in-pak `entryBinaryDelta` (v0.4.0+) should declare `0.4.0` or newer.

See [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md) for the full specification.

---

## 6. Safety model

### 6.1 Baseline-based deterministic rebuild

For every managed file the launcher stores a **clean baseline** in `originals\`. Applying mods always recomposes:

```
clean baseline  ->  Mod A  ->  Mod B  ->  ...  ->  final file
```

Disabling Mod B rebuilds the result from baseline -> A only. It never restores a leftover copy from a previous mod; it always rebuilds from the baseline.

### 6.2 Transactions and rollback

- All transformations are prepared in memory/snapshots before commit
- External files are snapshotted and written through a temporary file
- PAK entries append payloads before index pointers are changed
- If a later step fails, external snapshots and previous PAK data are restored
- Launcher state (`state.json`) is saved only after post-verification succeeds

### 6.3 Integrity verification

- Before install/update/remove/restore, managed files are compared against the last applied hash
- Unexpected changes from a game update or external edit **abort instead of being overwritten**
- Binary deltas verify the baseline SHA-256, expected bytes for every hunk, and the resulting SHA-256
- When a PAK entry is replaced (`replaceEntry` / `entryBinaryDelta`), the writer rewrites that entry's `checksum` field to the new payload's **adler32** value (keeps the pak format self-consistent)

### 6.4 Path protection

- External target paths are blocked from writing outside the game folder
- `res.pak` is reachable only through PAK operations (external operations cannot touch it directly)

---

## 7. Build and release

### 7.1 Requirements

- **Development/build**: .NET 10 SDK
- **Run (published)**: Windows 64-bit. No .NET runtime required (self-contained)

### 7.2 Build

```powershell
dotnet build -c Release
```

### 7.3 Publish a single-file exe

```powershell
dotnet publish -c Release -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None -p:DebugSymbols=false `
  -o publish
```

Result: a single `publish\WTMM.exe` (about 50 MB, compressed).

### 7.4 Release layout

Files you get after unzipping:

```
WTMM\
├── WTMM.exe
├── 사용안내.txt
└── UserGuide.txt
```

The `data\` and `mods\` folders are **created automatically on first run**. (User guides are split into Korean `사용안내.txt` and English `UserGuide.txt`, each cross-linking the other.)

### 7.5 Release packaging (GitHub Releases)

Because of its size, the single-file exe is distributed as a **GitHub Releases attachment**, not in the repository.

- Staging location: `dist\` (excluded by `.gitignore` — not committed)
- Put `WTMM.exe` + `사용안내.txt` + `UserGuide.txt` into `dist\WTMM\` and compress to `dist\WTMM_v0.4.0_portable.zip` (zip root = `WTMM\`)
- Upload: `gh release create v0.4.0 dist\WTMM_v0.4.0_portable.zip`, or attach it via the GitHub web UI
- `publish\` (build output), `dist\` (packaging output), `WTMM.exe`, `data\` and `mods\` are all excluded from the repository

### 7.6 Write-permission check

At startup, `Program.cs` probes whether `AppRoot` is writable via `IsAppRootWritable()`. If it runs from a Windows-protected folder such as `C:\Program Files`, it shows a warning and exits (settings and mod application would both fail).

---

## 8. UI layout

[MainForm.cs](../MainForm.cs) stacks six panels vertically using a `TableLayoutPanel`:

| Row | Panel | Content |
|---|---|---|
| 0 | Header | WTMM logo, title, safety note, language toggle button |
| 1 | GamePath | Wartales install path + Change Folder, detection/res.pak check, mods folder path + Open |
| 2 | Mods | Mod list (list view, checkboxes, state column), drop hint |
| 3 | Info | Selected mod info (name/version/author/description, scrollable) |
| 4 | Buttons | Deploy / Verify / Restore Vanilla |
| 5 | Status | Status message label |

The "State" column in the mod list shows each mod's status at a glance (not applied, applied, applied with no source (ghost), etc.).

---

## 9. Usage flow

1. Run `WTMM.exe`
2. Confirm the Wartales install folder (if not found, set it with "Change Folder")
3. Use "Open" to open the `mods` folder and put mod ZIPs in, or drag & drop onto the window
4. Check the mods you want to enable
5. Click **Deploy** — a confirmation lists what will be applied and removed; after it finishes, a result summary appears. Only the checked mods are deterministically rebuilt
6. Launch the game
7. If something goes wrong, use **Verify** or **Restore Vanilla**

---

## 10. Limitations and known constraints

- **Game path auto-detection**: currently probes only hardcoded Steam default paths (e.g. `Program Files\Steam\steamapps\common\Wartales`) and `settings.json`. There is no registry or `libraryfolders.vdf` scan. If installed elsewhere, set the path manually.
- **Single game**: the launcher manages only one Wartales installation (no multi-game profiles).
- **Binary deltas and game version**: a binary mod that depends on a specific baseline SHA-256 cannot be used after a game update. The mod author must update it.
- **Mod conflicts**: only mods that touch the same **unit** (a CDB record/field, an XML node/xpath, a whole replaced entry or external file, or an overlapping binary byte range) are flagged as conflicting. Touching the same PAK entry without overlapping content passes. Merging is not automatic.

---

## 11. Changelog (major)

| Version | Changes |
|---|---|
| v0.2.3 | Original initial release (cdbPatch, xmlMerge, replaceEntry) |
| v0.3.0 | External-file operations added (externalBinaryDelta, externalXmlMerge, externalReplaceFile), JACKOBBD1 delta |
| v0.3.1 | Game-update recovery (resolves the stale-state lock) |
| **v0.4.0** | **Portable data layout, mods-folder auto-scan, per-mod toggles, apply confirmation/result notices, conflict detection (at CDB record/field, XML node/xpath and byte-range granularity), Korean/English UI, Wartales markup tolerance, in-pak entry binary delta (`entryBinaryDelta`)** |

---

## 12. Credits and license

- **Original launcher, package format and safety model**: **JACKOBTHATSME** — *JACKOB's Wartales Mod Launcher*
- **WTMM fork and enhancements**: **legbreaker** (mods-folder workflow, per-mod toggles, conflict detection, i18n, Wartales markup support, portable layout, in-pak binary delta `entryBinaryDelta`)

The original project publishes its source without an explicit license. Source being public does not grant redistribution rights, so this fork keeps the original author's credits intact.

---

## 13. Related documents

- [README.md](../README.md) / [README.ko.md](../README.ko.md) — project overview (English / Korean)
- [UserGuide.txt](../UserGuide.txt) / [사용안내.txt](../사용안내.txt) — shipped user guides (English / Korean)
- [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md) — full mod package format specification
- [MOD_AUTHOR_GUIDE.md](MOD_AUTHOR_GUIDE.md) — mod author guide (`entryBinaryDelta` and markup tolerance)
- [WTMM_CLI_GUIDE.md](WTMM_CLI_GUIDE.md) — developer CLI guide (`wtmm-cli` commands, options and examples)
- [PROJECT_OVERVIEW.ko.md](PROJECT_OVERVIEW.ko.md) — Korean version of this document
