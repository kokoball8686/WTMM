using System.Text;

namespace WTMM;

/// <summary>
/// Developer command line for WTMM. It reuses the launcher's core (LauncherCore.*) directly, so it
/// drives exactly the same apply/verify/restore logic as the GUI without any WinForms dependency.
/// It ships in the source repository only — it is not part of the release ZIP.
/// </summary>
internal static class CliProgram
{
    private static int Main(string[] args)
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { /* not fatal */ }

        try
        {
            return Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            PrintUsage();
            return args.Length == 0 ? 1 : 0;
        }

        var command = args[0].ToLowerInvariant();
        var rest = args.Skip(1).ToArray();

        string? root = null;
        string? game = null;
        var enable = new List<string>();
        var retain = new List<string>();
        var operands = new List<string>();
        var all = false;

        for (var i = 0; i < rest.Length; i++)
        {
            switch (rest[i])
            {
                case "--root": root = NextValue(rest, ref i, "--root"); break;
                case "--game": game = NextValue(rest, ref i, "--game"); break;
                case "--enable": enable.AddRange(SplitList(NextValue(rest, ref i, "--enable"))); break;
                case "--retain": retain.AddRange(SplitList(NextValue(rest, ref i, "--retain"))); break;
                case "--all": all = true; break;
                default:
                    if (rest[i].StartsWith("--", StringComparison.Ordinal))
                        throw new ArgumentException($"unknown option: {rest[i]}");
                    operands.Add(rest[i]);
                    break;
            }
        }

        // --root must be applied before anything touches the portable paths. --game is intentionally
        // NOT persisted to settings.json: it only scopes this invocation.
        if (!string.IsNullOrWhiteSpace(root)) LauncherCore.SetAppRoot(root!);
        var gameDir = string.IsNullOrWhiteSpace(game) ? LauncherCore.FindKnownGameDirectory() : game;

        return command switch
        {
            "paths" => CmdPaths(gameDir),
            "list" => CmdList(RequireGame(gameDir)),
            "state" => CmdState(RequireGame(gameDir)),
            "conflicts" => CmdConflicts(RequireGame(gameDir)),
            "apply" => CmdApply(RequireGame(gameDir), all, enable, retain),
            "verify" => CmdVerify(RequireGame(gameDir)),
            "restore" => CmdRestore(RequireGame(gameDir)),
            "inspect" => CmdInspect(operands),
            _ => throw new ArgumentException($"unknown command: {command}")
        };
    }

    // -------------------- commands --------------------

    private static int CmdPaths(string? gameDir)
    {
        Console.WriteLine($"AppRoot     : {LauncherCore.AppRoot}");
        Console.WriteLine($"DataRoot    : {LauncherCore.DataRoot}");
        Console.WriteLine($"Settings    : {Path.Combine(LauncherCore.DataRoot, "settings.json")}");
        Console.WriteLine($"Mods folder : {LauncherCore.GetModsFolder()}");
        Console.WriteLine($"Game folder : {gameDir ?? "(not found)"}");
        if (gameDir is not null)
            Console.WriteLine($"State file  : {Path.Combine(LauncherCore.DataRoot, "game", "state.json")}");
        return 0;
    }

    private static int CmdList(string gameDir)
    {
        var slots = LauncherCore.ScanMods(gameDir);
        if (slots.Count == 0)
        {
            Console.WriteLine("(no mods found in the mods folder)");
            return 0;
        }

        foreach (var slot in slots)
        {
            var mark = slot.Error is not null ? "!" : slot.Enabled ? "x" : " ";
            var name = string.IsNullOrWhiteSpace(slot.Name) ? slot.FileName : slot.Name;
            var version = string.IsNullOrWhiteSpace(slot.Version) ? "" : $" v{slot.Version}";
            var extra = slot.Error is not null ? $"  [invalid: {slot.Error}]"
                : string.IsNullOrWhiteSpace(slot.PackagePath) ? "  [applied, no source]"
                : "";
            Console.WriteLine($"[{mark}] {slot.Id,-32} {name}{version}{extra}");
        }

        return 0;
    }

    private static int CmdState(string gameDir)
    {
        var mods = LauncherCore.GetInstalledMods(gameDir);
        Console.WriteLine($"Game folder : {gameDir}");
        Console.WriteLine($"Installed   : {mods.Count} mod(s)");
        foreach (var mod in mods)
            Console.WriteLine($" • {mod.Id,-32} {mod.Name} v{mod.Version}");
        return 0;
    }

    private static int CmdConflicts(string gameDir)
    {
        var slots = LauncherCore.ScanMods(gameDir);
        var conflicts = LauncherCore.DetectConflicts(slots);
        if (conflicts.Count == 0)
        {
            Console.WriteLine("No conflicts detected.");
            return 0;
        }

        Console.WriteLine($"{conflicts.Count} conflict(s):");
        foreach (var conflict in conflicts)
            Console.WriteLine($" • {conflict.Target} -> {string.Join(", ", conflict.ModNames)}");
        return 0;
    }

    private static int CmdApply(string gameDir, bool all, List<string> enable, List<string> retain)
    {
        if (all && enable.Count > 0)
            throw new ArgumentException("--all and --enable cannot be combined.");

        var slots = LauncherCore.ScanMods(gameDir);
        var retainIds = new List<string>(retain);
        List<string> paths;

        if (all)
        {
            paths = slots
                .Where(s => s.Error is null && !string.IsNullOrWhiteSpace(s.PackagePath))
                .Select(s => s.PackagePath)
                .ToList();
        }
        else if (enable.Count > 0)
        {
            var wanted = new HashSet<string>(enable, StringComparer.OrdinalIgnoreCase);
            var matched = slots.Where(s => s.Error is null && wanted.Contains(s.Id)).ToList();
            var missing = wanted
                .Where(id => matched.All(s => !s.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"unknown mod id(s): {string.Join(", ", missing)}");

            paths = matched
                .Where(s => !string.IsNullOrWhiteSpace(s.PackagePath))
                .Select(s => s.PackagePath)
                .ToList();
        }
        else
        {
            // No flags: mirror the launcher's own Apply — re-apply the currently enabled set and keep
            // applied-but-sourceless mods (ghosts) as they are.
            paths = slots
                .Where(s => s.Enabled && s.Error is null && !string.IsNullOrWhiteSpace(s.PackagePath))
                .Select(s => s.PackagePath)
                .ToList();
            retainIds.AddRange(slots
                .Where(s => s.Enabled && s.Error is null && string.IsNullOrWhiteSpace(s.PackagePath))
                .Select(s => s.Id));
        }

        Console.WriteLine($"Applying {paths.Count} mod(s)...");
        LauncherCore.ApplyModSet(gameDir, paths, retainIds.Count > 0 ? retainIds : null);
        Console.WriteLine("Done.");
        return 0;
    }

    private static int CmdVerify(string gameDir)
    {
        LauncherCore.Verify(gameDir);
        Console.WriteLine("Managed files match the launcher state.");
        return 0;
    }

    private static int CmdRestore(string gameDir)
    {
        LauncherCore.RestoreBaseline(gameDir);
        Console.WriteLine("All managed mods were removed and the vanilla baseline was restored.");
        return 0;
    }

    private static int CmdInspect(List<string> operands)
    {
        if (operands.Count == 0)
            throw new ArgumentException("inspect requires a package path: inspect <mod.zip>");

        var path = Path.GetFullPath(operands[0]);
        var manifest = LauncherCore.PreviewPackage(path);

        Console.WriteLine($"{manifest.Name}  v{manifest.Version}");
        Console.WriteLine($"  id                    : {manifest.Id}");
        Console.WriteLine($"  author                : {manifest.Author}");
        Console.WriteLine($"  game                  : {manifest.Game}");
        Console.WriteLine($"  format                : {manifest.Format}");
        Console.WriteLine($"  minimumLauncherVersion: {manifest.MinimumLauncherVersion ?? "-"}");
        if (!string.IsNullOrWhiteSpace(manifest.Description))
            Console.WriteLine($"  description           : {manifest.Description}");

        Console.WriteLine($"  operations ({manifest.Operations.Count}):");
        foreach (var op in manifest.Operations)
        {
            var target = !string.IsNullOrWhiteSpace(op.Entry) ? op.Entry : op.Target;
            Console.WriteLine($"   • {op.Type,-20} {target}  <- {op.Source}");
        }

        return 0;
    }

    // -------------------- helpers --------------------

    private static string RequireGame(string? gameDir)
    {
        if (gameDir is null || !LauncherCore.IsValidGameDirectory(gameDir))
            throw new InvalidOperationException(
                "Wartales game folder not found. Pass --game <folder> pointing at the folder that contains res.pak.");
        return Path.GetFullPath(gameDir);
    }

    private static string NextValue(string[] args, ref int index, string name)
    {
        if (index + 1 >= args.Length) throw new ArgumentException($"{name} requires a value");
        return args[++index];
    }

    private static IEnumerable<string> SplitList(string value)
        => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static void PrintUsage()
    {
        Console.WriteLine("wtmm-cli — developer command line for Wartales Mod Manager (WTMM)");
        Console.WriteLine();
        Console.WriteLine("Usage: wtmm-cli <command> [options]");
        Console.WriteLine();
        Console.WriteLine("Commands:");
        Console.WriteLine("  paths                Show resolved folders (AppRoot, data, mods, game, state).");
        Console.WriteLine("  list                 List mods in the mods folder with their enabled state.");
        Console.WriteLine("  state                Show the mods currently recorded as applied.");
        Console.WriteLine("  conflicts            Detect overlapping changes across enabled mods.");
        Console.WriteLine("  apply                Re-apply the currently enabled mod set.");
        Console.WriteLine("  apply --all          Enable every package in the mods folder.");
        Console.WriteLine("  apply --enable a,b   Enable exactly the given mod ids.");
        Console.WriteLine("  verify               Verify launcher-managed files.");
        Console.WriteLine("  restore              Remove all managed mods and restore the vanilla baseline.");
        Console.WriteLine("  inspect <mod.zip>    Print a package's manifest and operations.");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --root <folder>      WTMM portable folder to operate on (default: this exe's folder).");
        Console.WriteLine("  --game <folder>      Wartales folder containing res.pak (default: auto-detect).");
        Console.WriteLine("  --retain a,b         Keep these applied ids even without a source ZIP (apply).");
        Console.WriteLine("  -h, --help           Show this help.");
    }
}
