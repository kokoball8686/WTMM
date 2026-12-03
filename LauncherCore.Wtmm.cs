using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WTMM;

/// <summary>
/// A mod package discovered in the game's "mods" folder (or already applied but no longer present there).
/// </summary>
internal sealed class ModSlot
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Version { get; set; } = "";
    public string Author { get; set; } = "";
    public string Description { get; set; } = "";
    public string FileName { get; set; } = "";
    public string PackagePath { get; set; } = "";
    public bool Enabled { get; set; }
    public string? Error { get; set; }
}

/// <summary>
/// Two or more enabled mods making an overlapping change to the same underlying unit:
/// a CDB record/field, an XML node/xpath, a whole replaced PAK entry or external file,
/// or an overlapping binary byte range.
/// </summary>
internal sealed class ModConflict
{
    public string Target { get; set; } = "";
    public bool IsPak { get; set; }
    public List<string> ModNames { get; set; } = new();
}

internal static partial class LauncherCore
{
    public const string ModsFolderName = "mods";

    /// <summary>
    /// Folder that holds installable mod ZIP files. It defaults to "mods" next to WTMM.exe and can
    /// be pointed anywhere through settings. It is intentionally independent of the game folder.
    /// </summary>
    public static string GetModsFolder()
    {
        var configured = ReadSettings().ModsDirectory;
        return !string.IsNullOrWhiteSpace(configured)
            ? Path.GetFullPath(configured!)
            : Path.Combine(AppRoot, ModsFolderName);
    }

    public static string EnsureModsFolder()
    {
        var folder = GetModsFolder();
        Directory.CreateDirectory(folder);
        return folder;
    }

    public static void SetModsDirectory(string directory)
    {
        var full = Path.GetFullPath(directory);
        Directory.CreateDirectory(full);
        UpdateSettings(s => s.ModsDirectory = full);
    }

    /// <summary>
    /// Lists every mod in the game's "mods" folder together with the currently applied mods that
    /// no longer have a source ZIP there. Invalid packages are reported with an Error message.
    /// </summary>
    public static IReadOnlyList<ModSlot> ScanMods(string gameDir)
    {
        EnsureGameDirectory(gameDir);
        var installed = LoadState(gameDir).InstalledMods;
        var enabledById = installed.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var slots = new List<ModSlot>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var folder = GetModsFolder();
        if (Directory.Exists(folder))
        {
            foreach (var zip in Directory.EnumerateFiles(folder, "*.zip", SearchOption.TopDirectoryOnly)
                         .OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                var slot = new ModSlot { FileName = Path.GetFileName(zip), PackagePath = Path.GetFullPath(zip) };
                try
                {
                    using var package = ModPackage.Load(zip);
                    var manifest = package.Manifest;
                    ValidateManifest(manifest);
                    slot.Id = manifest.Id;
                    slot.Name = manifest.Name;
                    slot.Version = manifest.Version;
                    slot.Author = manifest.Author;
                    slot.Description = manifest.Description;
                    slot.Enabled = enabledById.ContainsKey(manifest.Id);
                    seenIds.Add(manifest.Id);
                }
                catch (Exception ex)
                {
                    slot.Name = slot.FileName;
                    slot.Error = ex.Message;
                }
                slots.Add(slot);
            }
        }

        var stateDir = GetStateDirectory(gameDir);
        foreach (var mod in installed)
        {
            if (seenIds.Contains(mod.Id)) continue;
            var slot = new ModSlot { Id = mod.Id, Name = mod.Name, Version = mod.Version, Enabled = true };
            var stored = Path.Combine(stateDir, mod.PackageFile.Replace('/', Path.DirectorySeparatorChar));
            try
            {
                if (File.Exists(stored))
                {
                    using var package = ModPackage.Load(stored);
                    slot.Author = package.Manifest.Author;
                    slot.Description = package.Manifest.Description;
                }
            }
            catch { }
            slots.Add(slot);
        }

        return slots;
    }

    /// <summary>
    /// Reports genuine overlaps between the given (enabled) mod packages at the finest granularity the
    /// manifest allows: CDB records/fields, XML nodes/xpaths, whole replaced entries/files, and binary
    /// byte ranges. Two mods that merely target the same PAK entry (e.g. both patch data.cdb) but edit
    /// different records are NOT reported — matching the launcher's ability to compose those changes.
    /// </summary>
    public static IReadOnlyList<ModConflict> DetectConflicts(IReadOnlyList<ModSlot> slots)
    {
        var byScope = new Dictionary<string, List<(string Mod, ConflictClaim Claim)>>(StringComparer.OrdinalIgnoreCase);

        foreach (var slot in slots)
        {
            if (!slot.Enabled || !string.IsNullOrEmpty(slot.Error) || string.IsNullOrWhiteSpace(slot.PackagePath)) continue;
            if (!File.Exists(slot.PackagePath)) continue;

            var name = string.IsNullOrWhiteSpace(slot.Name) ? slot.Id : slot.Name;
            try
            {
                using var package = ModPackage.Load(slot.PackagePath);
                foreach (var op in package.Manifest.Operations)
                {
                    foreach (var claim in CollectClaims(package, op))
                    {
                        if (!byScope.TryGetValue(claim.ScopeKey, out var list))
                        {
                            list = new List<(string, ConflictClaim)>();
                            byScope[claim.ScopeKey] = list;
                        }
                        list.Add((name, claim));
                    }
                }
            }
            catch { continue; }
        }

        var conflicts = new List<ModConflict>();
        foreach (var (scopeKey, entries) in byScope)
        {
            if (entries.Select(e => e.Mod).Distinct(StringComparer.OrdinalIgnoreCase).Count() < 2) continue;

            var units = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            for (var i = 0; i < entries.Count; i++)
            {
                for (var j = i + 1; j < entries.Count; j++)
                {
                    var (nameA, claimA) = entries[i];
                    var (nameB, claimB) = entries[j];
                    if (string.Equals(nameA, nameB, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!ClaimsOverlap(claimA, claimB)) continue;

                    var unit = UnitLabel(claimA, claimB);
                    if (!units.TryGetValue(unit, out var mods))
                    {
                        mods = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                        units[unit] = mods;
                    }
                    mods.Add(nameA);
                    mods.Add(nameB);
                }
            }

            if (units.Count == 0) continue;
            var scopeLabel = ScopeLabel(scopeKey);
            var isPak = entries[0].Claim.IsPak;
            foreach (var (unit, mods) in units)
            {
                conflicts.Add(new ModConflict
                {
                    Target = unit.Length == 0 ? scopeLabel : scopeLabel + "  ·  " + unit,
                    IsPak = isPak,
                    ModNames = mods.ToList()
                });
            }
        }

        return conflicts.OrderBy(c => c.Target, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    // -------------------- conflict claims --------------------

    private enum ClaimKind { Whole, CdbPath, CdbLine, XmlNode, XmlXPath, Bytes }

    private sealed record ConflictClaim(string ScopeKey, bool IsPak, ClaimKind Kind, string Selector, long Offset, long Length);

    private static ConflictClaim WholeClaim(string scopeKey, bool isPak) => new(scopeKey, isPak, ClaimKind.Whole, "", 0, 0);

    private static string ScopeLabel(string scopeKey)
        => scopeKey.StartsWith("pak:", StringComparison.OrdinalIgnoreCase)
            ? "res.pak::" + scopeKey[4..]
            : scopeKey["file:".Length..];

    private static string UnitLabel(ConflictClaim a, ConflictClaim b)
    {
        if (a.Kind == ClaimKind.Whole || b.Kind == ClaimKind.Whole) return "";
        if (a.Kind == ClaimKind.Bytes && b.Kind == ClaimKind.Bytes)
        {
            var start = Math.Min(a.Offset, b.Offset);
            var end = Math.Max(a.Offset + a.Length, b.Offset + b.Length);
            return $"bytes {start}+{end - start}";
        }
        if (a.Kind == ClaimKind.Bytes || b.Kind == ClaimKind.Bytes) return "bytes+xml";
        return a.Selector.Length <= b.Selector.Length ? a.Selector : b.Selector;
    }

    private static bool ClaimsOverlap(ConflictClaim a, ConflictClaim b)
    {
        if (!string.Equals(a.ScopeKey, b.ScopeKey, StringComparison.OrdinalIgnoreCase)) return false;
        if (a.Kind == ClaimKind.Whole || b.Kind == ClaimKind.Whole) return true;

        var aCdb = a.Kind is ClaimKind.CdbPath or ClaimKind.CdbLine;
        var bCdb = b.Kind is ClaimKind.CdbPath or ClaimKind.CdbLine;
        if (aCdb || bCdb)
        {
            if (!aCdb || !bCdb) return false;
            if (a.Kind == ClaimKind.CdbPath && b.Kind == ClaimKind.CdbPath)
                return string.Equals(a.Selector, b.Selector, StringComparison.Ordinal)
                       || a.Selector.StartsWith(b.Selector + "/", StringComparison.Ordinal)
                       || b.Selector.StartsWith(a.Selector + "/", StringComparison.Ordinal);
            if (a.Kind == ClaimKind.CdbLine && b.Kind == ClaimKind.CdbLine)
                return string.Equals(a.Selector, b.Selector, StringComparison.Ordinal);

            var line = a.Kind == ClaimKind.CdbLine ? a.Selector : b.Selector;
            var path = a.Kind == ClaimKind.CdbLine ? b.Selector : a.Selector;
            return string.Equals(line, path, StringComparison.Ordinal) || path.StartsWith(line + "/", StringComparison.Ordinal);
        }

        var aXml = a.Kind is ClaimKind.XmlNode or ClaimKind.XmlXPath;
        var bXml = b.Kind is ClaimKind.XmlNode or ClaimKind.XmlXPath;
        if (aXml && bXml)
            return a.Kind == b.Kind && string.Equals(a.Selector, b.Selector, StringComparison.Ordinal);

        if (a.Kind == ClaimKind.Bytes && b.Kind == ClaimKind.Bytes)
            return a.Offset < b.Offset + b.Length && b.Offset < a.Offset + a.Length;

        // A binary delta mixed with an XML merge on the same file is order-dependent at apply time.
        if (a.Kind == ClaimKind.Bytes || b.Kind == ClaimKind.Bytes) return true;
        return false;
    }

    private static IReadOnlyList<ConflictClaim> CollectClaims(ModPackage package, ManifestOperation op)
    {
        try
        {
            switch (op.Type)
            {
                case "replaceEntry":
                    return new[] { WholeClaim("pak:" + NormalizePakPath(op.Entry), true) };
                case "cdbPatch":
                    return CollectCdbClaims("pak:" + NormalizePakPath(op.Entry), package.ReadJson(op.Source));
                case "xmlMerge":
                    return CollectXmlClaims("pak:" + NormalizePakPath(op.Entry), package.ReadJson(op.Source));
                case "entryBinaryDelta":
                    return CollectBinaryClaims("pak:" + NormalizePakPath(op.Entry), package.ReadBytes(op.Source));
                case "externalReplaceFile":
                    return new[] { WholeClaim("file:" + NormalizeGameRelativePath(op.Target), false) };
                case "externalXmlMerge":
                    return CollectXmlClaims("file:" + NormalizeGameRelativePath(op.Target), package.ReadJson(op.Source));
                case "externalBinaryDelta":
                    return CollectBinaryClaims("file:" + NormalizeGameRelativePath(op.Target), package.ReadBytes(op.Source));
                default:
                    return Array.Empty<ConflictClaim>();
            }
        }
        catch
        {
            return Array.Empty<ConflictClaim>();
        }
    }

    private static IReadOnlyList<ConflictClaim> CollectCdbClaims(string scopeKey, JsonNode patchNode)
    {
        var claims = new List<ConflictClaim>();
        var operations = patchNode?["operations"]?.AsArray();
        if (operations is null) return claims;

        foreach (var n in operations)
        {
            var op = n?.AsObject();
            if (op is null) continue;
            var kind = op["op"]?.GetValue<string>() ?? "";
            var sheet = op["sheet"]?.GetValue<string>();
            if (string.IsNullOrEmpty(sheet)) continue;

            if (kind == "set")
            {
                var id = op["id"]?.GetValue<string>();
                var path = op["path"]?.AsArray();
                if (string.IsNullOrEmpty(id) || path is null) continue;
                var parts = new List<string> { sheet, id };
                foreach (var p in path) parts.Add(p?.GetValue<string>() ?? "");
                claims.Add(new ConflictClaim(scopeKey, true, ClaimKind.CdbPath, string.Join("/", parts), 0, 0));
            }
            else if (kind == "removeLine")
            {
                var id = op["id"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(id)) claims.Add(new ConflictClaim(scopeKey, true, ClaimKind.CdbLine, sheet + "/" + id, 0, 0));
            }
            else if (kind == "addLine")
            {
                var id = op["line"]?["id"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(id)) claims.Add(new ConflictClaim(scopeKey, true, ClaimKind.CdbLine, sheet + "/" + id, 0, 0));
            }
        }
        return claims;
    }

    private static IReadOnlyList<ConflictClaim> CollectXmlClaims(string scopeKey, JsonNode patchNode)
    {
        var claims = new List<ConflictClaim>();
        var nodes = patchNode?["nodes"]?.AsArray();
        if (nodes is null) return claims;

        foreach (var n in nodes)
        {
            var item = n?.AsObject();
            if (item is null) continue;

            var xpath = item["xpath"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(xpath))
            {
                claims.Add(new ConflictClaim(scopeKey, scopeKey.StartsWith("pak:", StringComparison.OrdinalIgnoreCase), ClaimKind.XmlXPath, NormalizeXPath(xpath), 0, 0));
                continue;
            }

            var sheet = item["sheet"]?.GetValue<string>();
            var id = item["id"]?.GetValue<string>();
            if (!string.IsNullOrEmpty(sheet) && !string.IsNullOrEmpty(id))
                claims.Add(new ConflictClaim(scopeKey, scopeKey.StartsWith("pak:", StringComparison.OrdinalIgnoreCase), ClaimKind.XmlNode, sheet + "/" + id, 0, 0));
        }
        return claims;
    }

    private static IReadOnlyList<ConflictClaim> CollectBinaryClaims(string scopeKey, byte[] source)
    {
        var isPak = scopeKey.StartsWith("pak:", StringComparison.OrdinalIgnoreCase);
        try
        {
            var ranges = ExtractBinaryRanges(source);
            if (ranges.Count == 0) return new[] { WholeClaim(scopeKey, isPak) };
            return ranges.Select(r => new ConflictClaim(scopeKey, isPak, ClaimKind.Bytes, "", r.Offset, r.Length)).ToArray();
        }
        catch
        {
            return new[] { WholeClaim(scopeKey, isPak) };
        }
    }

    /// <summary>
    /// Extracts the baseline byte ranges a binary delta rewrites, without full SHA validation, so
    /// overlap between two mods can be detected before applying. Falls back to no ranges on malformed input.
    /// </summary>
    private static List<(long Offset, long Length)> ExtractBinaryRanges(byte[] source)
    {
        var ranges = new List<(long, long)>();
        if (LooksLikeJbd(source))
        {
            using var stream = new MemoryStream(source, writable: false);
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            reader.ReadBytes(Encoding.ASCII.GetByteCount(JbdMagic));
            reader.ReadBytes(32); // baseline SHA-256
            reader.ReadBytes(32); // resulting SHA-256
            var originalSize = (long)reader.ReadUInt64();
            reader.ReadUInt64();  // resulting size
            var segmentCount = reader.ReadUInt32();

            long cursor = 0;
            var pending = false;
            for (uint i = 0; i < segmentCount; i++)
            {
                var kind = reader.ReadByte();
                if (kind == 0)
                {
                    var offset = (long)reader.ReadUInt64();
                    var length = (int)reader.ReadUInt32();
                    if (offset > cursor || pending) ranges.Add((cursor, offset - cursor));
                    pending = false;
                    cursor = offset + length;
                }
                else if (kind == 1)
                {
                    var length = (int)reader.ReadUInt32();
                    reader.ReadBytes(length);
                    pending = true;
                }
                else break;
            }
            if (cursor < originalSize || pending) ranges.Add((cursor, originalSize - cursor));
            return ranges;
        }

        var patches = JsonNode.Parse(source)?["patches"]?.AsArray();
        if (patches is null) return ranges;
        foreach (var n in patches)
        {
            var p = n?.AsObject();
            if (p is null) continue;
            var offset = p["offset"]?.GetValue<long>() ?? 0;
            var hex = p["expected"]?.GetValue<string>() ?? "";
            ranges.Add((offset, hex.Length / 2));
        }
        return ranges;
    }

    private static string NormalizeXPath(string xpath)
        => string.Join(" ", xpath.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// Applies exactly the supplied set of mod packages (the checkboxes currently ticked) in one
    /// transactional rebuild. Mods absent from the list are removed, except ids listed in
    /// <paramref name="retainInstalledIds"/> (already-applied mods whose source ZIP is not in the
    /// mods folder) which are kept as they are. This is the launcher's "Apply / Deploy" entry point.
    /// </summary>
    public static void ApplyModSet(string gameDir, IReadOnlyList<string> enabledPackagePaths,
        IReadOnlyCollection<string>? retainInstalledIds = null)
    {
        EnsureGameDirectory(gameDir);

        var state = LoadState(gameDir);
        VerifyManagedState(gameDir, state, allowRebaselineWhenEmpty: true);

        var stateDir = GetStateDirectory(gameDir);
        Directory.CreateDirectory(Path.Combine(stateDir, "packages"));
        Directory.CreateDirectory(Path.Combine(stateDir, "originals", "pak"));
        Directory.CreateDirectory(Path.Combine(stateDir, "originals", "files"));

        var desired = new List<(ModManifest Manifest, string Source)>();
        foreach (var path in enabledPackagePaths.Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Mod package was not found.", path);
            using var package = ModPackage.Load(path);
            ValidateManifest(package.Manifest);
            desired.Add((CloneManifest(package.Manifest), Path.GetFullPath(path)));
        }

        foreach (var (manifest, _) in desired)
            CaptureOriginals(gameDir, state, manifest);

        var oldPackageFiles = state.InstalledMods.Select(x => x.PackageFile).ToList();
        var existing = state.InstalledMods.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        var newInstalled = new List<InstalledModState>();
        var newPackageFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var copied = new List<string>();

        try
        {
            foreach (var (manifest, source) in desired)
            {
                var sourceSha = Sha256File(source);
                if (existing.TryGetValue(manifest.Id, out var old)
                    && old.Version.Equals(manifest.Version, StringComparison.OrdinalIgnoreCase)
                    && old.PackageSha256.Equals(sourceSha, StringComparison.OrdinalIgnoreCase)
                    && File.Exists(Path.Combine(stateDir, old.PackageFile.Replace('/', Path.DirectorySeparatorChar))))
                {
                    newInstalled.Add(old);
                    newPackageFiles.Add(old.PackageFile);
                    continue;
                }

                var storedName = MakeSafeFileName(manifest.Id) + "-" + MakeSafeFileName(manifest.Version) + "-" + Guid.NewGuid().ToString("N") + ".zip";
                var storedFull = Path.Combine(stateDir, "packages", storedName);
                File.Copy(source, storedFull, overwrite: false);
                copied.Add(storedFull);

                var relative = Path.GetRelativePath(stateDir, storedFull).Replace('\\', '/');
                newInstalled.Add(new InstalledModState
                {
                    Id = manifest.Id,
                    Name = manifest.Name,
                    Version = manifest.Version,
                    PackageFile = relative,
                    PackageSha256 = sourceSha
                });
                newPackageFiles.Add(relative);
            }

            // Keep already-applied mods that have no source ZIP in the mods folder (they stay ticked
            // in the single-list UI). Without this, a plain Apply would silently uninstall them.
            if (retainInstalledIds is not null)
            {
                foreach (var id in retainInstalledIds)
                {
                    if (newInstalled.Any(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase))) continue;
                    if (!existing.TryGetValue(id, out var keep)) continue;
                    if (!File.Exists(Path.Combine(stateDir, keep.PackageFile.Replace('/', Path.DirectorySeparatorChar)))) continue;
                    newInstalled.Add(keep);
                    newPackageFiles.Add(keep.PackageFile);
                }
            }

            state.InstalledMods = newInstalled;
            RebuildAndCommit(gameDir, state);

            foreach (var stale in oldPackageFiles.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (newPackageFiles.Contains(stale)) continue;
                TryDelete(Path.Combine(stateDir, stale.Replace('/', Path.DirectorySeparatorChar)));
            }
        }
        catch
        {
            foreach (var path in copied) TryDelete(path);
            throw;
        }
    }

    // -------------------- language --------------------

    public static string GetLanguage() => ReadSettings().Language is { Length: > 0 } lang ? lang : "ko";

    public static void SetLanguage(string language) => UpdateSettings(s => s.Language = language);
}
