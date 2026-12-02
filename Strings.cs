namespace WTMM;

internal enum UiLanguage
{
    Korean,
    English
}

/// <summary>
/// Minimal two-language (Korean / English) string table for the launcher UI.
/// Keys missing from the active table fall back to the key itself.
/// </summary>
internal static class Loc
{
    public static UiLanguage Current { get; private set; } = UiLanguage.Korean;

    public static void Set(UiLanguage language) => Current = language;

    public static string T(string key)
    {
        var table = Current == UiLanguage.English ? En : Ko;
        return table.TryGetValue(key, out var value) ? value : key;
    }

    public static string T(string key, params object[] args) => string.Format(T(key), args);

    private static readonly Dictionary<string, string> Ko = new(StringComparer.Ordinal)
    {
        ["app.title"] = "WTMM · 워테일즈 모드 매니저",
        ["header.title"] = "워테일즈 모드 매니저",
        ["header.safety"] = "✓ 오프라인     ✓ PowerShell 불필요     ✓ 다운로드 없음     ✓ 레지스트리 변경 없음",
        ["section.game"] = "워테일즈 설치 경로",
        ["section.modsFolder"] = "모드 폴더",
        ["section.mods"] = "모드 목록",
        ["section.info"] = "모드 정보",
        ["game.notSelected"] = "워테일즈 폴더가 선택되지 않음",
        ["game.selectPrompt"] = "시작하려면 워테일즈 폴더를 선택하세요.",
        ["game.detected"] = "✓ 워테일즈 감지됨",
        ["game.notDetected"] = "⚠ 워테일즈 없음",
        ["game.pakDetected"] = "✓ res.pak 확인됨",
        ["game.pakMissing"] = "⚠ res.pak 없음",
        ["status.ready"] = "준비됨.",
        ["status.folderSelected"] = "워테일즈 폴더 선택됨 · res.pak 확인됨.",
        ["status.scanned"] = "모드 {0}개를 찾았습니다.",
        ["status.applied"] = "모드 {0}개를 적용했습니다.",
        ["status.verified"] = "관리 중인 파일이 런처 상태와 일치합니다.",
        ["status.baselineRestored"] = "모든 관리 모드를 제거하고 원본 상태로 복원했습니다.",
        ["status.busyApplying"] = "변경 사항 적용 중...",
        ["status.busyVerifying"] = "관리 파일 검증 중...",
        ["status.busyRestoring"] = "원본 복원 중...",
        ["status.opStopped"] = "작업이 중단되었습니다. 추가 변경은 없었습니다.",
        ["status.stateReadError"] = "런처 상태를 읽지 못했습니다.",
        ["status.noChanges"] = "적용할 변경 사항이 없습니다.",
        ["status.modsFolderSelected"] = "모드 폴더가 변경되었습니다.",
        ["mods.dropHint"] = "모드 폴더에 모드 ZIP을 넣거나 여기로 끌어다 놓으세요.",
        ["mods.empty.title"] = "모드가 없습니다",
        ["mods.empty.hint"] = "모드 폴더에 모드 ZIP을 넣고\n새로고침을 누르세요.",
        ["col.mod"] = "모드",
        ["col.version"] = "버전",
        ["col.author"] = "제작자",
        ["col.state"] = "상태",
        ["state.enabled"] = "적용됨",
        ["state.disabled"] = "미적용",
        ["state.appliedNoSource"] = "▲ 적용됨 · 소스 없음",
        ["state.invalid"] = "잘못된 패키지",
        ["mods.ghostHint"] = "이 모드는 적용되어 있지만 모드 폴더에 원본 ZIP이 없습니다. 체크를 해제하면 제거됩니다.",
        ["info.none"] = "모드를 선택하면 정보가 표시됩니다.",
        ["info.meta"] = "v{0}  ·  제작자: {1}",
        ["info.noDescription"] = "(설명 없음)",
        ["conflict.none"] = "충돌 없음",
        ["conflict.header"] = "충돌 {0}건",
        ["conflict.line"] = "• {0} → {1}",
        ["btn.changeFolder"] = "폴더 변경",
        ["btn.apply"] = "변경 적용",
        ["btn.refresh"] = "새로고침",
        ["btn.open"] = "열기",
        ["btn.verify"] = "파일 검증",
        ["btn.restore"] = "원본 복원",
        ["lang.toEnglish"] = "English",
        ["lang.toKorean"] = "한국어",
        ["dlg.restore.title"] = "원본 상태로 복원",
        ["dlg.restore.text"] = "관리 중인 모든 모드를 제거하고 캡처한 원본 상태로 복원할까요?",
        ["dlg.gameRequired.title"] = "워테일즈 폴더 필요",
        ["dlg.gameRequired.text"] = "res.pak이 있는 워테일즈 설치 폴더를 먼저 선택하세요.",
        ["dlg.invalidPackage"] = "런처 호환 모드 패키지가 아닙니다.\n\n{0}",
        ["dlg.conflict.title"] = "모드 충돌",
        ["dlg.conflict.text"] = "켜져 있는 일부 모드가 같은 대상을 수정합니다:\n\n{0}\n\n그래도 적용할까요?",
        ["dlg.noGameTitle"] = "워테일즈 폴더를 찾을 수 없음",
        ["dlg.noGameText"] = "게임 폴더에서 res.pak을 찾지 못했습니다.\n게임 폴더를 확인한 뒤 다시 시도하세요.",
        ["dlg.notWritable.title"] = "저장할 수 없는 위치",
        ["dlg.notWritable.text"] = "WTMM이 파일을 저장할 수 없는 위치에서 실행되었습니다.\nWindows가 보호하는 폴더(C:\\Program Files 등)에 압축을 푼 것 같습니다.\n\n바탕화면, 문서, D:\\ 드라이브 등 쓰기가 되는 곳에\n폴더째 다시 풀어서 실행해 주세요.\n\n현재 위치: {0}\n\n[예] 폴더 열기    [아니오] 종료",
        ["status.format"] = "패키지 형식: v1"
    };

    private static readonly Dictionary<string, string> En = new(StringComparer.Ordinal)
    {
        ["app.title"] = "WTMM · Wartales Mod Manager",
        ["header.title"] = "WARTALES MOD MANAGER",
        ["header.safety"] = "✓ Offline     ✓ No PowerShell     ✓ No downloads     ✓ No registry changes",
        ["section.game"] = "WARTALES INSTALLATION",
        ["section.modsFolder"] = "MODS FOLDER",
        ["section.mods"] = "MODS",
        ["section.info"] = "MOD DETAILS",
        ["game.notSelected"] = "Wartales folder not selected",
        ["game.selectPrompt"] = "Select your Wartales folder to begin.",
        ["game.detected"] = "✓ Wartales detected",
        ["game.notDetected"] = "⚠ Wartales not detected",
        ["game.pakDetected"] = "✓ res.pak detected",
        ["game.pakMissing"] = "⚠ res.pak not detected",
        ["status.ready"] = "Ready.",
        ["status.folderSelected"] = "Wartales folder selected and res.pak detected.",
        ["status.scanned"] = "Found {0} mod(s).",
        ["status.applied"] = "Applied {0} mod(s).",
        ["status.verified"] = "Managed files match launcher state.",
        ["status.baselineRestored"] = "All managed mods were removed. Baseline restored.",
        ["status.busyApplying"] = "Applying changes...",
        ["status.busyVerifying"] = "Verifying managed files...",
        ["status.busyRestoring"] = "Restoring baseline...",
        ["status.opStopped"] = "Operation stopped. No further action was taken.",
        ["status.stateReadError"] = "Could not read launcher state.",
        ["status.noChanges"] = "No changes to apply.",
        ["status.modsFolderSelected"] = "Mods folder changed.",
        ["mods.dropHint"] = "Put mod ZIP files in the mods folder, or drag one here.",
        ["mods.empty.title"] = "No mods found",
        ["mods.empty.hint"] = "Put mod ZIP files in the mods folder\nand click Refresh.",
        ["col.mod"] = "Mod",
        ["col.version"] = "Version",
        ["col.author"] = "Author",
        ["col.state"] = "State",
        ["state.enabled"] = "Applied",
        ["state.disabled"] = "Not applied",
        ["state.appliedNoSource"] = "▲ Applied · no source",
        ["state.invalid"] = "Invalid package",
        ["mods.ghostHint"] = "This mod is applied but its source ZIP is no longer in the mods folder. Uncheck it to remove.",
        ["info.none"] = "Select a mod to see its details.",
        ["info.meta"] = "v{0}  ·  by {1}",
        ["info.noDescription"] = "(no description)",
        ["conflict.none"] = "No conflicts detected",
        ["conflict.header"] = "{0} conflict(s)",
        ["conflict.line"] = "• {0} → {1}",
        ["btn.changeFolder"] = "Change Folder",
        ["btn.apply"] = "Apply Changes",
        ["btn.refresh"] = "Refresh",
        ["btn.open"] = "Open",
        ["btn.verify"] = "Verify Files",
        ["btn.restore"] = "Restore Vanilla",
        ["lang.toEnglish"] = "English",
        ["lang.toKorean"] = "한국어",
        ["dlg.restore.title"] = "Restore vanilla baseline",
        ["dlg.restore.text"] = "Remove ALL managed mods and restore the captured baseline?",
        ["dlg.gameRequired.title"] = "Wartales folder required",
        ["dlg.gameRequired.text"] = "Select your Wartales installation folder containing res.pak first.",
        ["dlg.invalidPackage"] = "This ZIP is not a valid launcher-compatible mod package.\n\n{0}",
        ["dlg.conflict.title"] = "Mod conflicts",
        ["dlg.conflict.text"] = "Some enabled mods modify the same targets:\n\n{0}\n\nApply anyway?",
        ["dlg.noGameTitle"] = "Wartales folder not found",
        ["dlg.noGameText"] = "res.pak was not found in the game folder.\nCheck the game folder and try again.",
        ["dlg.notWritable.title"] = "Location cannot be saved to",
        ["dlg.notWritable.text"] = "WTMM is running from a location where it cannot save files.\nWindows protects folders like C:\\Program Files, so unpacking the ZIP there breaks saving.\n\nPlease unzip the whole folder somewhere writable\n(for example Desktop, Documents, or another drive) and run it again.\n\nCurrent location: {0}\n\n[Yes] Open folder    [No] Quit",
        ["status.format"] = "Package format: v1"
    };
}
