# WTMM Mod Author Guide — two things the original launcher can't do

**English** · [한국어](MOD_AUTHOR_GUIDE.ko.md)

WTMM is a fork of *JACKOB's Wartales Mod Launcher*. It keeps the original package format
(`JACKOB_WARTALES_MOD_V1`) fully compatible, then adds two capabilities the original launcher
does not have:

1. **`entryBinaryDelta`** — patch a **binary entry inside `res.pak`** with a tiny, version-guarded
   delta instead of shipping the whole file.
2. **Tolerant XML merges** — apply XML patches to Wartales' **non-standard markup** (such as
   `<::color0::>`), which strict XML parsers — including the original launcher — reject.

Both exist for the same reason: **make community mods smaller, safer, and possible where they
previously were not.** This guide explains what each one is for and how to use it.

Full schema reference: [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md).

---

## Part 1 — Precise binary patches with `entryBinaryDelta`

### 1.1 The problem

Some of the most interesting Wartales content lives in **binary files packed inside `res.pak`** —
for example HBSON `.prefab` files that describe regions, POIs and scripted events. Two of the
launcher's in-pak operations cannot touch them:

| Operation | Works on | On a binary `.prefab` |
|---|---|---|
| `cdbPatch` | CastleDB JSON (`data.cdb`) | ✗ not JSON |
| `xmlMerge` | XML entries | ✗ not XML |
| `replaceEntry` | any entry | ✓ but ships the **whole file** |

`replaceEntry` technically works, but it has two real costs:

- **Size.** It distributes a full copy of the entry. Even a three-line script change means shipping
  the whole file.
- **No version guard.** `replaceEntry` overwrites the entry with package-owned bytes
  unconditionally. If a game update changes that entry, nothing stops the stale replacement from
  being written over the new data.

### 1.2 What `entryBinaryDelta` does

`entryBinaryDelta` applies a **guarded binary transformation** to one entry inside `res.pak`. It
reuses the exact same delta engine and SHA-256 guards as `externalBinaryDelta`, but the baseline is
the **clean entry WTMM captured from `res.pak`** before any mod was applied.

- The package carries **only the edited ranges**, not the whole entry.
- The delta header stores the **SHA-256 of the clean baseline**, so the operation only applies while
  that entry still matches the game version it was built from.
- The declared **result SHA-256** is verified before anything is committed.

### 1.3 Why it is better than `replaceEntry`

| | `replaceEntry` | `entryBinaryDelta` |
|---|---|---|
| Data shipped | whole entry (hundreds of KB) | only the edited ranges (often a few hundred bytes) |
| Version guard | none | baseline SHA-256 + resulting SHA-256 |
| Behaviour after a game update | overwrites silently | stops with `Unsupported game version … This mod needs an update.` |
| Two mods on the same entry | last one wins | non-overlapping edits compose; overlaps are flagged as a conflict |

Real-world example: the community **Belerion sea-serpent fix** inserts three lines of script into one
`.prefab` entry whose clean size is **301,827 bytes**. As a `replaceEntry` package that is ~295 KB of
payload; as an `entryBinaryDelta` it is a **221-byte** `.jbd` file carrying a full version guard.

### 1.4 The operation in a manifest

```json
{
  "type": "entryBinaryDelta",
  "entry": "content/regions/Belerion_1/POI/RegionBelerion1.prefab",
  "source": "patches/RegionBelerion1.jbd",
  "expectedSha256": "<sha256 of the clean res.pak entry>",
  "resultingSha256": "<sha256 of the patched entry>"
}
```

| Field | Required | Meaning |
|---|---|---|
| `entry` | yes | path of the entry **inside** `res.pak` (forward slashes) |
| `source` | yes | package path of the delta file (`.jbd` or a JSON delta) |
| `expectedSha256` | optional | duplicate of the delta header's baseline SHA; if present it must match |
| `resultingSha256` | optional | duplicate of the delta header's result SHA; if present it must match |

> `entryBinaryDelta` was introduced in launcher **v0.4.0**, so a package that uses it should declare
> `"minimumLauncherVersion": "0.4.0"`.

### 1.5 Encodings

Both encodings used by `externalBinaryDelta` are accepted:

- **`JACKOBBD1`** — compact binary COPY/ADD delta. Use this when the edit **changes the file length**
  (insertions or deletions); it is required for length-changing edits.
- **`JACKOB_BINARY_DELTA_V1`** — fixed-length JSON hunks; `expected` and `replacement` must be equal
  length.

See [PACKAGE_FORMAT.md → entryBinaryDelta](../PACKAGE_FORMAT.md#entrybinarydelta) and
[JACKOBBD1 layout](../PACKAGE_FORMAT.md#jackobbd1--variable-length-copyadd-delta) for the byte-level
definitions.

### 1.6 How to build a delta

1. Obtain the **clean baseline bytes** of the entry (extract it from an unmodified `res.pak`).
2. Produce your **edited bytes** for the same entry.
3. Compute the minimal edit window — the common prefix and the common suffix of the two versions.
4. Emit a `JACKOBBD1` delta:

```text
"JACKOBBD1"
sha256(baseline)
sha256(result)
uint64 baseline size
uint64 result size
uint32 segment count
  COPY  uint64 offsetFromBaseline, uint32 length   // bytes kept from the baseline
  ADD   uint32 length, byte[length] literalData    // bytes you inserted or replaced
```

For the sea-serpent fix that is exactly three segments — `COPY(0, 35475)`, `ADD(<97-byte edited
window>)`, `COPY(35479, 266348)` — 221 bytes in total.

5. Put the `.jbd` in your package, reference it from the manifest, and add the `expectedSha256` /
   `resultingSha256` values.

### 1.7 What happens at apply time

- If the live entry's size and SHA-256 match the delta header, the edits are applied and the result
  is verified against the declared result SHA-256.
- If the entry no longer matches (a game update changed it), WTMM aborts with:

```text
Unsupported game version — target file has changed. This mod needs an update. Target: <entry>
```

  Nothing is overwritten.
- **Restore Vanilla** returns the entry to its captured baseline like any other managed entry.
- Conflict detection works at **byte-range granularity** in baseline coordinates, so two mods that
  edit different parts of the same `.prefab` coexist, while overlapping edits are reported as a
  conflict.

---

## Part 2 — Tolerant XML merges for Wartales' non-standard markup

### 2.1 The problem

Wartales localization files (for example `texts_ko.xml`) embed **in-text markup** directly inside
text values, such as:

```xml
<Text>Hello <::color0::>Captain</::color0::>!</Text>
```

The colon-prefixed names `<::color0::>` and `</::color0::>` are **not valid XML**. A strict XML
parser rejects the whole document, so the original launcher's `xmlMerge` fails on these files —
authors were forced to fall back to `replaceEntry`, shipping the entire file with no version guard.

### 2.2 How WTMM handles it

WTMM's XML merge **masks** every `<::…::>` token to a safe placeholder before parsing, applies the
requested node changes, then **restores** the original tokens in the output. The document parses
strictly, and the `<::color0::>` markup survives byte-for-byte.

This applies to both `xmlMerge` (entries inside `res.pak`) and `externalXmlMerge` (files outside it).

### 2.3 What it enables

- **Korean / localized text patches that actually work** — `xmlMerge` on `texts_ko.xml` and friends
  applies correctly instead of failing to parse.
- **Tiny, semantic patches** — change only the strings you want; no need to redistribute a whole
  localization file.
- **Full compatibility with the existing format** — the same `JACKOB_XML_PATCH_V1` payload the
  original launcher uses; the only difference is that WTMM does not choke on the markup.

```json
{
  "type": "xmlMerge",
  "entry": "content/localization/texts_ko.xml",
  "source": "patches/texts_ko.xml.json"
}
```

---

## Compatibility

Packages that only use `cdbPatch`, `xmlMerge` and `replaceEntry` remain valid and do not need
`minimumLauncherVersion`. Packages that use `entryBinaryDelta` should set:

```json
"minimumLauncherVersion": "0.4.0"
```

## See also

- [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md) — full package schema and delta byte layout
- [PROJECT_OVERVIEW.md](PROJECT_OVERVIEW.md) — design, structure and safety model
- [releases/v0.4.0.md](releases/v0.4.0.md) — release notes
