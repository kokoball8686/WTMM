# WTMM CLI Guide

**English** · [한국어](WTMM_CLI_GUIDE.ko.md)

> **v0.4.0 · Written: 2026-12-05**
> Applies to: `wtmm-cli` (the developer command line for WTMM)

`wtmm-cli` is a **developer command line** for WTMM. It drives the exact same core
(`LauncherCore.*`) as the GUI, so every apply / verify / restore it performs is identical to
pressing the button in the launcher — with no WinForms dependency and no separate code path.

It is **shipped in the source repository only**. It is *not* part of the release ZIP, and end users
never need it. It exists for mod authors and maintainers who want to script, batch, or inspect
mod operations from a terminal.

---

## 1. Why it exists

- **Same logic, no GUI**: the CLI links the launcher's core source files directly, so it can never
  drift from the launcher's behaviour.
- **Scriptable**: re-apply a mod set, verify, or restore vanilla from a build script or CI step.
- **Inspectable**: print a package's manifest and operations without opening the launcher
  (`inspect`), which is handy when building or debugging a mod package.
- **Portable-folder aware**: point the CLI at any WTMM folder from any working directory with
  `--root`, so test data never collides with a real installation.

---

## 2. Build and run

The CLI lives in `cli/` with its own project file (`cli/WTMM.Cli.csproj`). It is excluded from the
launcher build, so building WTMM does not build the CLI and vice versa.

```powershell
# from the repository root
dotnet build cli\WTMM.Cli.csproj -c Release

# the produced executable is wtmm-cli.exe
dotnet run --project cli\WTMM.Cli.csproj -c Release -- --help
```

The assembly name is `wtmm-cli`, so the built binary is `wtmm-cli.exe`.

---

## 3. Global options

These options work with any command and may appear in any order.

| Option | Meaning |
|---|---|
| `--root <folder>` | The **WTMM portable folder** to operate on (the folder that normally contains `WTMM.exe`). Defaults to the folder the CLI's own exe lives in. Applied before any portable path is resolved, so it can redirect `data\`, `mods\` and `state.json` entirely. |
| `--game <folder>` | The **Wartales folder** that contains `res.pak`. Defaults to auto-detection (the same default Steam paths and `settings.json` the launcher uses). This is scoped to the current invocation and is **not** written back to `settings.json`. |
| `-h`, `--help` | Print usage and exit. |

> `--root` is the developer escape hatch: run the CLI from a build output folder while still acting
> on a specific WTMM folder such as `C:\Games\WTMM`. `--game` lets you test against a second game
> install without changing the launcher's saved settings.

---

## 4. Commands

| Command | Description |
|---|---|
| `paths` | Show the resolved folders: `AppRoot`, `DataRoot`, the settings file, the mods folder, the game folder and the state file. Works even without a valid game folder. |
| `list` | List the mods found in the mods folder, with their enabled state and validity. |
| `state` | Show the mods currently recorded as applied in `state.json`. |
| `conflicts` | Detect overlapping changes across the enabled mods. |
| `apply` | Re-apply the currently enabled mod set (mirrors the launcher's own Deploy). |
| `apply --all` | Enable and apply **every** valid package in the mods folder. |
| `apply --enable a,b` | Apply exactly the given mod ids. |
| `verify` | Verify all launcher-managed files against the launcher state. |
| `restore` | Remove all managed mods and restore the vanilla baseline. |
| `inspect <mod.zip>` | Print a package's manifest and its operation list. |

### paths

```powershell
wtmm-cli paths --root C:\Games\WTMM
```

```
AppRoot     : C:\Games\WTMM
DataRoot    : C:\Games\WTMM\data
Settings    : C:\Games\WTMM\data\settings.json
Mods folder : C:\Games\WTMM\mods
Game folder : C:\Games\Wartales.v1.0.48274-P2P
State file  : C:\Games\WTMM\data\game\state.json
```

Use this first to confirm you are pointed at the right folders before applying anything.

### list

```powershell
wtmm-cli list
```

Each line is `[mark] <id> <name> v<version>`:

| Mark | Meaning |
|---|---|
| `x` | Enabled (will be part of the next apply) |
| ` ` (space) | Present but disabled |
| `!` | Invalid package (the reason is appended in `[invalid: …]`) |

A mod that is applied but whose source ZIP is no longer in the mods folder is shown with
`[applied, no source]` (a "ghost" row).

### state

```powershell
wtmm-cli state
```

Prints the game folder, the number of installed mods and each installed mod's id, name and version,
as recorded by the launcher.

### conflicts

```powershell
wtmm-cli conflicts
```

```
No conflicts detected.
```

or a list of the overlapping targets and the mods that touch them. Conflicts are evaluated at CDB
record/field, XML node/xpath, whole-entry/external-file, and binary byte-range granularity — the
same rules the GUI uses.

### apply

Applying mirrors the launcher's Deploy: it performs a deterministic rebuild from the clean baseline
using only the affected mods, then verifies and rolls back on failure.

```powershell
# re-apply exactly what is currently enabled (same as pressing Deploy)
wtmm-cli apply

# enable and apply every valid package in the mods folder
wtmm-cli apply --all

# apply exactly these mod ids (comma-separated)
wtmm-cli apply --enable author.mod-one,author.mod-two
```

`--all` and `--enable` cannot be combined.

Ghost rows (applied mods with no source ZIP) are **kept** by a plain `apply`, matching the GUI. To
keep additional applied ids that have no source ZIP, pass them explicitly:

```powershell
wtmm-cli apply --retain author.mod-one,author.mod-two
```

### verify

```powershell
wtmm-cli verify
```

```
Managed files match the launcher state.
```

Exits non-zero if any managed file has changed unexpectedly.

### restore

```powershell
wtmm-cli restore
```

Removes all managed mods and restores every launcher-managed baseline (not only `res.pak`).

### inspect

```powershell
wtmm-cli inspect path\to\mod.zip
```

```
Example Mod  v1.0.0
  id                    : author.example-mod
  author                : Author
  game                  : Wartales
  format                : JACKOB_WARTALES_MOD_V1
  minimumLauncherVersion: 0.3.0
  description           : Example.
  operations (2):
   • cdbPatch            data.cdb  <- patches/data.cdb.json
   • externalBinaryDelta some-file.dat  <- patches/some-file.jbd
```

`inspect` only reads the package; it never touches the game.

---

## 5. Exit codes

| Code | Meaning |
|---|---|
| `0` | Success |
| `1` | Error (a message is printed to stderr as `error: …`), or no command was given |

Every failure — a missing game folder, an unknown mod id, an unknown option, a package that fails to
parse — is reported as `error: <message>` on stderr and returns `1`, so scripts can simply check
`$LASTEXITCODE`.

---

## 6. Worked examples

**Point at a test folder and see where everything is**

```powershell
wtmm-cli paths --root C:\Games\WTMM
```

**Try a mod set against a second game install without changing settings**

```powershell
wtmm-cli list  --game C:\Games\Wartales-test
wtmm-cli apply --all --game C:\Games\Wartales-test
wtmm-cli verify --game C:\Games\Wartales-test
```

**Check a package before shipping it**

```powershell
wtmm-cli inspect dist\my-mod.zip
```

**Reset a test install**

```powershell
wtmm-cli restore --game C:\Games\Wartales-test
```

---

## 7. Relationship to the launcher

The CLI compiles the launcher's core source files directly (see `cli/WTMM.Cli.csproj`), so it shares
`LauncherCore.*`, the PAK and binary-delta engines, the package models and the string table with the
GUI. Only the launcher's WinForms UI (`MainForm.cs`, `Program.cs`) is GUI-specific and is not used by
the CLI.

For the design, structure and safety model see [PROJECT_OVERVIEW.md](PROJECT_OVERVIEW.md). For the
package schema see [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md). For authoring mods see
[MOD_AUTHOR_GUIDE.md](MOD_AUTHOR_GUIDE.md).
