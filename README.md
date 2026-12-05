# WTMM — Wartales Mod Manager

**English** · [한국어](README.ko.md)

**WTMM** stands for **Wartales Mod Manager** — a lightweight, fully offline mod manager for Wartales. Drop mod packages into the game's `mods` folder, toggle each mod on or off, and press **Deploy**.

WTMM is a community fork of **JACKOB's Wartales Mod Launcher** by **JACKOBTHATSME**, extended and maintained by **legbreaker**.

> End users: the release ZIP ships two guides next to `WTMM.exe` — `사용안내.txt` (한국어) and `UserGuide.txt` (English).

## Repository documents

| File | Purpose |
|---|---|
| `README.md` | This file — GitHub project overview (English) |
| `README.ko.md` | Korean project overview |
| `사용안내.txt` | End-user guide shipped in the release ZIP (Korean) |
| `UserGuide.txt` | End-user guide shipped in the release ZIP (English) |
| `PACKAGE_FORMAT.md` | Mod package format v1 specification for mod authors |
| `docs/PROJECT_OVERVIEW.md` | Developer overview — design, structure and safety model (English) |
| `docs/PROJECT_OVERVIEW.ko.md` | Developer overview (Korean) |
| `docs/MOD_AUTHOR_GUIDE.md` | Mod author guide — `entryBinaryDelta` and markup tolerance (English) |
| `docs/MOD_AUTHOR_GUIDE.ko.md` | Mod author guide (Korean) |
| `docs/WTMM_CLI_GUIDE.md` | Developer CLI guide — `wtmm-cli` (English) |
| `docs/WTMM_CLI_GUIDE.ko.md` | Developer CLI guide (Korean) |
| `docs/releases/` | Release notes, one file per version (`v0.4.0.md`, …) |

## What WTMM adds (v0.4.0)

- **mods folder auto-scan** — detects `mods\*.zip` in the Wartales folder automatically
- **Per-mod toggles** — checkboxes switch each mod on or off
- **Deploy** — rebuilds the game from the clean baseline using only the enabled mods, with verification and rollback. A **confirmation** lists what will be applied and removed first, then a **result** summary is shown
- **Mod info panel** — shows the name, version, author and description of the selected mod
- **Conflict detection** — warns only when enabled mods actually change the same unit: a CDB record/field, an XML node/xpath, a whole replaced entry or external file, or an overlapping binary byte range (not merely because two mods touch the same PAK entry)
- **Korean / English UI** — one-click language toggle, remembered in settings
- **`entryBinaryDelta`** — patches binary entries *inside* `res.pak` (such as HBSON `.prefab` files) with a tiny, version-guarded delta instead of shipping the whole file: the Belerion sea-serpent fix is a 221-byte delta rather than a ~295 KB whole-entry replacement
- **Wartales markup support** — `xmlMerge` tolerates Wartales' non-standard markup such as `<::color0::>` by masking and restoring it, so Korean text patches apply correctly. The original launcher cannot merge these files at all.

See [docs/MOD_AUTHOR_GUIDE.md](docs/MOD_AUTHOR_GUIDE.md) for how to use `entryBinaryDelta` and markup tolerance in your own mods.

Drag & drop of a mod ZIP onto the window still works and copies the package into the `mods` folder.

## Quick start

1. Run `WTMM.exe`.
2. Confirm the detected Wartales folder (use **Change Folder** if needed).
3. Open the **mods** folder and copy compatible mod ZIPs into it (or drag & drop onto the window).
4. Check the mods you want to enable.
5. Press **Deploy** — a confirmation lists what will be applied and removed; after it finishes, a result summary appears.
6. Use **Verify** or **Restore Vanilla** at any time.

> Unzip the portable folder somewhere writable (Desktop, Documents, another drive) — **not** under `C:\Program Files` or another protected folder, or WTMM cannot save its settings and mod data.

## v0.3.1 game-update recovery (inherited)

Launcher v0.3.1 fixes the stale-state lock that can happen when Wartales is updated while launcher-managed mods are installed.

If the launcher detects that managed game files changed outside the launcher, it now stops before touching the game and offers a safe recovery path. Before accepting the reset:

1. Close Wartales.
2. In Steam open **Wartales → Properties → Installed Files → Verify integrity of game files** and let Steam finish.
3. Start the launcher again.
4. Accept the launcher-state recovery prompt.
5. Install only mod versions that support the current Wartales patch.

The recovery action does **not** rewrite `res.pak`, `hlboot.dat`, or any other Wartales game file. It archives the previous launcher state as a timestamped `.pre-update-*` backup and starts with a fresh launcher state so the next compatible mod can capture the current game baseline.

Strict binary-delta SHA-256 checks remain enabled. Recovery does not make an outdated binary mod compatible with a new Wartales build.

## Package model

A single mod can contain any number of operations and can modify both PAK entries and ordinary files in the Wartales directory.

Supported operations:

- `cdbPatch`
- `xmlMerge`
- `replaceEntry`
- `entryBinaryDelta`
- `externalBinaryDelta`
- `externalXmlMerge`
- `externalReplaceFile`

External targets are package-defined relative paths. The launcher does not hardcode mod names or specific external filenames.

## Safety model

- Captures clean baselines for launcher-managed PAK entries and external files
- Rebuilds results as baseline → enabled mods in install order
- Disabling one mod rebuilds from baseline plus the remaining mods
- `Restore Vanilla` restores all launcher-managed baselines, not only `res.pak`
- Validates all external target paths and prevents writes outside the selected Wartales directory
- Binary deltas require a supported baseline SHA-256, expected bytes for every hunk, and a declared resulting SHA-256
- Unexpected game-file changes abort instead of being overwritten
- Multi-file commits use snapshots and rollback attempts to avoid leaving a partially applied mod set

See [PACKAGE_FORMAT.md](PACKAGE_FORMAT.md) for the package schema and operation details.

## Features

- Auto-scan and manage mods from the `mods` folder
- Enable / disable individual mods with checkboxes
- Deploy only the checked mods through deterministic rebuilds
- Detect conflicts across enabled mods
- Version-guarded binary patching of entries inside `res.pak` (`entryBinaryDelta`)
- Tolerant `xmlMerge` for Wartales' non-standard localization markup (such as `<::color0::>`)
- Verify launcher-managed files
- Restore launcher-managed vanilla baselines
- Korean / English UI
- Fully offline
- No PowerShell
- No external downloads
- No registry changes

## Package compatibility

The `JACKOB_WARTALES_MOD_V1` format is unchanged; existing packages that use `cdbPatch`, `xmlMerge` and `replaceEntry` remain compatible.

Packages using v0.3.0 external-file operations should declare:

```json
"minimumLauncherVersion": "0.3.0"
```

## Requirements

- Windows 64-bit
- Wartales

Release builds are published as self-contained Windows executables; a separate .NET installation is not required for the published launcher.

## Build

```powershell
dotnet build -c Release
```

Targets `net10.0-windows` (WinForms) and requires the .NET 10 SDK.

A **developer CLI** (`wtmm-cli`) lives in `cli/` and drives the same core logic from a terminal. It is source-only and not part of the release ZIP:

```powershell
dotnet build cli\WTMM.Cli.csproj -c Release
```

See [docs/WTMM_CLI_GUIDE.md](docs/WTMM_CLI_GUIDE.md) for commands and options.

## Important

Only install mod packages made for this launcher. Mods can still conflict when they attempt incompatible changes to the same data or bytes; compatibility checks are designed to stop those cases safely.

After a Wartales update, a mod that relies on exact baseline hashes or bytes may need an update before it can be applied again.

## Credits & license

- Original launcher, package format and safety model: **JACKOBTHATSME** — *JACKOB's Wartales Mod Launcher*
- WTMM fork and enhancements: **legbreaker** (mods-folder workflow, per-mod toggles, conflict detection, i18n, Wartales markup support, `entryBinaryDelta`)

The original project publishes its source without an explicit license. Source being public does not grant redistribution rights, so this fork keeps the original author's credits intact.

---

한국어 안내는 [README.ko.md](README.ko.md) 를 참고하세요.
