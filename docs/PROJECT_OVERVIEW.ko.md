# WTMM (Wartales Mod Manager) — 프로젝트 총괄

[English](PROJECT_OVERVIEW.md) · **한국어**

> **v0.4.0 · 작성일: 2026-12-02 · 갱신: 2026-12-05**
> 기반: JACKOB's Wartales Mod Launcher v0.3.0 (원작자 JACKOBTHATSME 허락 하에 포크)
> 유지보수: legbreaker

이 문서는 WTMM의 설계·구조·안전 모델을 정리한 개발자용 개요입니다. 사용자용 안내는 [사용안내.txt](../사용안내.txt) (한국어) / [UserGuide.txt](../UserGuide.txt) (English) 를 참고하세요.

---

## 1. 프로젝트 개요

### 1.1 WTMM이란?

**WTMM**은 **Wartales Mod Manager**(워테일즈 모드 매니저)의 약자이며, 시로게임즈(Shiro Games)의 인디게임 **Wartales(워테일즈)** 를 위한 **오프라인 모드 매니저**입니다.

워테일즈는 출시 이후 몇 년이 지나도록 제대로 된 모드 런처/매니저가 없어, 모더들은 매번 `res.pak`을 수동으로 뜯어고치고 게임 업데이트 때마다 백업과 복원을 반복해야 했습니다. WTMM은 그 고통을 덜어내기 위해 만들어졌습니다.

### 1.2 핵심 철학

| 원칙 | 설명 |
|---|---|
| **완전 오프라인** | 인터넷 연결 불필요. 모드 다운로드·업데이트 체크·텔레메트리 없음 |
| **트랜잭셔널 안전성** | 모드 적용을 마치 트랜잭션처럼 다룸. 실패 시 이전 상태로 롤백 |
| **결정론적 리빌드** | "껐다 켜도" 항상 깨끗한 원본(baseline) 위에 켠 모드만 다시 쌓음 |
| **포터블** | 모든 데이터가 `WTMM.exe` 옆 폴더에 모임. 폴더째 옮기거나 지워도 됨 |
| **게임 폴더 비침습** | 모드 ZIP은 게임 폴더가 아닌 `WTMM\mods`에 둠. 게임은 바닐라 상태 유지 |

### 1.3 원작과의 관계

WTMM은 **JACKOBTHATSME** 님의 **JACKOB's Wartales Mod Launcher** v0.3.0 을 기반으로 포크했습니다.

- 원작의 패키지 포맷(`JACKOB_WARTALES_MOD_V1`), 안전 모델, 바이너리 델타 시스템은 **그대로 유지**해 기존 모드와 호환됩니다.
- WTMM v0.4.0 에서 추가/개선한 부분: 포터블 데이터 구조, 모드 폴더 자동 스캔, per-mod 토글, 충돌 감지, 한국어/영어 UI 전환, 워테일즈 비표준 마크업(`<::color0::>` 등) 내성, **in-pak 바이너리 델타 `entryBinaryDelta`** — 원작 런처에는 없던 두 능력(정밀 패치·마크업 내성)은 [MOD_AUTHOR_GUIDE.ko.md](MOD_AUTHOR_GUIDE.ko.md) 참고.

---

## 2. 주요 기능

### 2.1 모드 관리

- **모드 폴더 자동 스캔**: `WTMM\mods\*.zip` 을 자동으로 목록에 표시
- **Per-mod 체크박스**: 모드별로 켜기/끄기. 체크한 모드만 적용
- **드래그 앤 드롭**: 창에 모드 ZIP을 떨어뜨리면 `mods` 폴더로 복사
- **모드 정보 패널**: 선택한 모드의 이름·버전·제작자·설명 표시

### 2.2 적용(Deploy)과 안전

- **결정론적 리빌드**: 깨끗한 baseline 위에 체크된 모드만 설치 순서대로 쌓아 결과 생성
- **적용 안내창**: [적용] 시 **실행 전 확인창**(적용될/해제될 모드 목록 + "게임 파일이 수정됨"·복원 안내)과 **완료 후 결과창**(적용·해제 개수 요약 + 재시작 안내)을 띄움. 문자열은 한국어·영어 제공
- **충돌 감지**: 켠 모드들이 **실제로 같은 단위를 바꿀 때만** 경고 — CDB 레코드/필드, XML 노드/xpath, 통째 교체 엔트리·외부 파일, 겹치는 바이트 범위. 같은 PAK 엔트리를 건드려도 내용이 겹치지 않으면 경고하지 않음
- **Verify**: 런처가 관리하는 파일들의 무결성 검증
- **Restore Vanilla**: 런처가 관리하는 모든 파일을 원본 baseline 으로 복원

### 2.3 게임 업데이트 복구 (v0.3.1 계승)

워테일즈가 업데이트돼 baseline 이 바뀌면, 런처는 게임 파일을 건드리기 전에 멈추고 안전한 복구 경로를 제시합니다. 복구 동작은 `res.pak` 이나 게임 파일을 **전혀 수정하지 않고**, 이전 런처 상태를 타임스탬프 백업으로 보관한 뒤 새 상태로 시작합니다.

### 2.4 지역화

- **한국어 / English** UI 원클릭 전환 (우측 상단 버튼)
- 선택한 언어는 `settings.json` 에 저장
- 워테일즈의 비표준 XML 마크업(`<::color0::>` 등)을 `xmlMerge`/`externalXmlMerge` 가 내성적으로 처리해 한국어 텍스트 패치가 정상 적용
- 파싱 전에 `<::…::>` 토큰을 안전한 자리표시자로 **마스킹**하고 출력에서 **복원**하는 방식. 엄격 파서를 쓰는 원작 런처는 이 파일을 아예 병합하지 못한다. 원리·사용법: [MOD_AUTHOR_GUIDE.ko.md](MOD_AUTHOR_GUIDE.ko.md) 2부

### 2.5 정밀 바이너리 패치 (`entryBinaryDelta`, v0.4.0)

- `res.pak` **내부 이진 엔트리**(HBSON `.prefab` 등)를, 파일 전체가 아니라 **바뀐 구간만** 담은 **버전 가드 딜타**로 패치
- `externalBinaryDelta` 와 동일한 델타 엔진(`JACKOBBD1` / `JACKOB_BINARY_DELTA_V1`)·SHA-256 가드를 재사용. baseline 은 WTMM이 `res.pak` 에서 캡처한 깨끗한 엔트리
- 게임 업데이트로 엔트리가 바뀌면 새 데이터를 덮어쓰지 않고 **적용 중단**, 겹치는 편집은 바이트 범위 단위로 **충돌 감지**
- 이 연산이 없으면 `cdbPatch`/`xmlMerge` 로 못 여는 이진 엔트리는 통짜 `replaceEntry`(용량 큼·버전 가드 없음)로 밀리게 된다
- 예: **벨레리온 바다뱀 버그픽스** = 301,827 B 엔트리를 **221 B** 딜타로 (통짜 교체 약 295 KB 대비)
- 제작자용 사용법: [MOD_AUTHOR_GUIDE.ko.md](MOD_AUTHOR_GUIDE.ko.md) 1부

---

## 3. 포터블 데이터 구조

모든 가변 데이터는 `WTMM.exe` 가 있는 폴더(`AppRoot`) 아래에 모입니다.

```
WTMM\
├── WTMM.exe                      ← 실행 파일 (단일 exe 배포)
├── 사용안내.txt                   ← 배포 동봉 사용자 안내 (한국어)
├── UserGuide.txt                 ← 배포 동봉 사용자 안내 (영어)
├── mods\                         ← 모드 ZIP을 두는 곳 (설정으로 변경 가능)
│   └── *.zip
└── data\                         ← 런처 전용 데이터 (절대 건드리지 말 것)
    ├── settings.json             ← 게임 경로 / 언어 / 모드 폴더 경로
    └── game\                     ← 단일 게임의 상태
        ├── state.json            ← 적용 중인 모드 기록 (JACKOB_WARTALES_LAUNCHER_STATE_V2)
        ├── packages\             ← 적용된 모드 ZIP 저장본
        ├── originals\
        │   ├── pak\*.bin         ← 수정한 res.pak 엔트리의 원본 (baseline)
        │   └── files\*.bin       ← 수정한 외부 파일의 원본 (baseline)
        └── transactions\         ← 트랜잭션 저널 (적용 중 생성)
```

### 경로 결정 규칙

- `AppRoot = AppContext.BaseDirectory` — 단일 파일 exe여도 exe 자신의 폴더를 가리킴
- `DataRoot = AppRoot\data`
- `GetStateDirectory() = DataRoot\game` — 게임이 하나뿐이므로 해시 계층 없음
- `GetModsFolder()` = 설정값(`ModsDirectory`) 또는 기본값 `AppRoot\mods`

> `settings.json` 의 `GameDirectory` 는 **절대 경로**로 저장됩니다. 게임 폴더를 옮기면 런처에서 "폴더 변경"으로 다시 지정해야 합니다.

---

## 4. 소스 코드 구조

소스 루트: 이 저장소의 루트

| 파일 | 역할 |
|---|---|
| [WTMM.csproj](../WTMM.csproj) | 프로젝트 파일 (.NET 10, WinForms, 단일 exe 배포) |
| [Program.cs](../Program.cs) | 진입점. 쓰기 권한 검사 + 메인 폼 실행 |
| [MainForm.cs](../MainForm.cs) | WinForms UI 전체 (레이아웃·이벤트·상태 갱신) |
| [Strings.cs](../Strings.cs) | 다국어 문자열 테이블 (한국어 ko / 영어 en) |
| [LauncherCore.V030.Core.cs](../LauncherCore.V030.Core.cs) | 핵심 로직. 포터블 경로·설정·상태·적용/제거·안전 검증 |
| [LauncherCore.Wtmm.cs](../LauncherCore.Wtmm.cs) | v0.4.0 추가: 모드 폴더 관리·모드 목록·적용(ApplyModSet)·충돌 감지(`DetectConflicts`, 레코드/노드/바이트 단위) |
| [LauncherCore.V030.Recovery.cs](../LauncherCore.V030.Recovery.cs) | baseline 복구·상태 검증 |
| [LauncherCore.V031.GameUpdateRecovery.cs](../LauncherCore.V031.GameUpdateRecovery.cs) | 게임 업데이트 감지·복구 |
| [LauncherModels.V030.cs](../LauncherModels.V030.cs) | 데이터 모델 (Manifest, State, Settings 등) |
| [LauncherPatches.V030.cs](../LauncherPatches.V030.cs) | cdbPatch·xmlMerge·replaceEntry·entryBinaryDelta 적용 로직 + 워테일즈 비표준 마크업 마스킹/복원 |
| [PakArchive.V030.cs](../PakArchive.V030.cs) | `res.pak` (PAK\0 포맷) 읽기·쓰기. 엔트리 교체 시 그 엔트리의 `checksum`(adler32)을 재기록 |
| [BinaryDelta.V030.cs](../BinaryDelta.V030.cs) | 바이너리 델타 엔진 (JACKOBBD1 / JACKOB_BINARY_DELTA_V1) — `externalBinaryDelta` 와 in-pak `entryBinaryDelta` 공용 |
| [cli/WTMM.Cli.csproj](../cli/WTMM.Cli.csproj) | 개발자 CLI 프로젝트. 코어 `.cs` 를 링크 컴파일(WinForms 없음), 런처 빌드에서 제외 |
| [cli/Program.cs](../cli/Program.cs) | 개발자 CLI 명령 (`paths`/`list`/`state`/`conflicts`/`apply`/`verify`/`restore`/`inspect`) |
| [README.md](../README.md) | GitHub 프로젝트 개요 (영어) |
| [README.ko.md](../README.ko.md) | GitHub 프로젝트 개요 (한국어) |
| [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md) | 모드 패키지 포맷 스펙 (영문) |
| [사용안내.txt](../사용안내.txt) | 배포 동봉 사용자 안내 (한국어) |
| [UserGuide.txt](../UserGuide.txt) | 배포 동봉 사용자 안내 (영어) |
| [docs/MOD_AUTHOR_GUIDE.ko.md](MOD_AUTHOR_GUIDE.ko.md) | 모드 제작자 가이드 — `entryBinaryDelta`·마크업 내성 (한국어) |
| [docs/MOD_AUTHOR_GUIDE.md](MOD_AUTHOR_GUIDE.md) | 모드 제작자 가이드 (영어) |
| [docs/WTMM_CLI_GUIDE.ko.md](WTMM_CLI_GUIDE.ko.md) | 개발자 CLI 설명서 (한국어) |
| [docs/WTMM_CLI_GUIDE.md](WTMM_CLI_GUIDE.md) | 개발자 CLI 설명서 (영어) |

### 빌드 대상

- **프레임워크**: `net10.0-windows` (WinForms)
- **출력**: `WTMM.exe` (AssemblyName = `WTMM`, RootNamespace = `WTMM`)
- **버전**: `0.4.0`
- **아이콘**: `Assets\AppIcon\WTMM.ico`

### 개발자 CLI (`cli/`)

`cli/` 에는 런처 코어 소스 파일을 직접 링크해 컴파일하는 **개발자용 커맨드 라인** `wtmm-cli` 가
있습니다. GUI와 완전히 동일한 적용/검증/복원 로직을 WinForms 의존성 없이 구동합니다. **소스 전용**
이며 배포 ZIP에는 들어가지 않습니다.

자체 프로젝트(`cli/WTMM.Cli.csproj`)로 분리되어 있고, `WTMM.csproj` 의
`<Compile Remove="cli\**\*.cs" />` 로 런처 빌드에서 제외됩니다. 따로 빌드합니다.

```powershell
dotnet build cli\WTMM.Cli.csproj -c Release
```

명령: `paths`, `list`, `state`, `conflicts`, `apply` (`--all` / `--enable` / `--retain`), `verify`,
`restore`, `inspect <mod.zip>`. 전역 옵션 `--root <폴더>`(포터블 WTMM 폴더 지정)와
`--game <폴더>`(이번 실행에만 게임 폴더 지정)로 특정 설치본을 대상으로 시험할 수 있습니다. 전체
레퍼런스는 [WTMM_CLI_GUIDE.ko.md](WTMM_CLI_GUIDE.ko.md) 참고.

---

## 5. 모드 패키지 포맷 (`JACKOB_WARTALES_MOD_V1`)

모드는 평범한 ZIP 파일이며, 루트에 `manifest.json` 과 `patches/`, `assets/` 등을 둡니다.

```
mod.zip
├── manifest.json
├── patches/...
├── assets/...
└── README.txt
```

### 지원 연산

**`res.pak` 내부 엔트리 대상 (`entry` 필드 사용):**

| 연산 | 설명 |
|---|---|
| `cdbPatch` | CastleDB JSON 엔트리(주로 `data.cdb`)를 시트+행ID+경로 단위로 수정 |
| `xmlMerge` | XML 엔트리의 특정 노드를 추가/치환 (워테일즈 비표준 마크업 `<::color0::>` 내성) |
| `replaceEntry` | PAK 엔트리를 패키지 소유 바이트로 통째로 치환 (버전 가드 없음) |
| `entryBinaryDelta` | PAK 엔트리에 **버전 가드 바이너리 델타** 적용 (v0.4.0, HBSON `.prefab` 등 이진) |

> `entryBinaryDelta` (v0.4.0 추가) — `cdbPatch`/`xmlMerge` 로 열 수 없는 이진 엔트리를 파일 전체가 아니라 **바뀐 구간만** 담은 딜타로 패치하며, `expectedSha256`(baseline) / `resultingSha256`(결과) 가드를 갖습니다. 자세한 사용법은 [MOD_AUTHOR_GUIDE.ko.md](MOD_AUTHOR_GUIDE.ko.md) 1부.

**외부 파일 대상 (`target` 필드 사용, 게임 폴더 상대 경로):**

| 연산 | 설명 |
|---|---|
| `externalBinaryDelta` | 바이너리 파일에 가드된 델타 적용 (JACKOBBD1 또는 JSON 헝크) |
| `externalXmlMerge` | 외부 XML 파일의 노드 병합 (XPath 지원) |
| `externalReplaceFile` | 외부 파일 통째 치환 (원본 없던 파일도 지원) |

> 외부 `target` 은 **항상 게임 폴더 상대 경로**입니다. 절대 경로, `.`/`..` 순회, 빈 경로 조각, `res.pak` 직접 타겟팅은 거부됩니다.

### Manifest 예시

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

`minimumLauncherVersion` 은 선택사항. 외부 파일 연산(v0.3.0+)을 쓰는 패키지는 `0.3.0` 이상, in-pak `entryBinaryDelta`(v0.4.0+)를 쓰는 패키지는 `0.4.0` 이상을 권장.

자세한 스펙은 [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md) 참고.

---

## 6. 안전 모델

### 6.1 Baseline 기반 결정론적 리빌드

런처는 관리 대상 파일마다 **깨끗한 원본(baseline)** 을 `originals\` 에 저장합니다. 모드를 적용할 때는 항상:

```
clean baseline  →  모드 A  →  모드 B  →  ...  →  최종 파일
```

순서로 재구성합니다. 모드 B를 끄면 baseline → A 만 적용한 결과로 다시 만들어집니다. "이전 모드가 남긴 사본"을 복원하는 게 아니라, 언제나 baseline 부터 다시 쌓습니다.

### 6.2 트랜잭션과 롤백

- 모든 변환은 commit 전에 메모리/snapshot 에서 준비
- 외부 파일은 쓰기 전에 snapshot, 임시 파일을 거쳐 기록
- PAK 엔트리는 인덱스 포인터를 바꾸기 전에 페이로드를 먼저 append
- 나중 단계가 실패하면 외부 snapshot 과 이전 PAK 데이터를 복원 시도
- 런처 상태(`state.json`)는 사후 검증 성공 후에만 저장

### 6.3 무결성 검증

- 설치·업데이트·제거·복원 전에 관리 파일을 마지막 적용 해시와 대조
- 게임 업데이트나 외부 편집으로 예상 밖 변경이 있으면 **덮어쓰지 않고 중단**
- 바이너리 델타는 baseline SHA-256, 모든 헝크의 예상 바이트, 결과 SHA-256 을 모두 검증
- PAK 엔트리를 교체(`replaceEntry`·`entryBinaryDelta`)하면 writer가 그 엔트리의 `checksum` 필드를 새 페이로드의 **adler32** 로 재기록 (pak 포맷 정합성 유지)

### 6.4 경로 보호

- 외부 target 경로는 게임 폴더 밖으로 나가는 쓰기를 원천 차단
- `res.pak` 은 오직 PAK 연산으로만 접근 (외부 연산으로 직접 건드릴 수 없음)

---

## 7. 빌드와 배포

### 7.1 요구사항

- **개발/빌드**: .NET 10 SDK
- **실행 (배포본)**: Windows 64-bit. .NET 런타임 불필요 (self-contained)

### 7.2 빌드

```powershell
dotnet build -c Release
```

### 7.3 배포용 단일 exe 발행

```powershell
dotnet publish -c Release -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None -p:DebugSymbols=false `
  -o publish
```

결과: `publish\WTMM.exe` 하나 (약 50MB, 압축됨).

### 7.4 배포물 구성

압축을 풀면 나오는 파일:

```
WTMM\
├── WTMM.exe
├── 사용안내.txt
└── UserGuide.txt
```

`data\` 와 `mods\` 폴더는 **최초 실행 시 자동 생성**됩니다. (사용자 안내는 한국어 `사용안내.txt` / 영어 `UserGuide.txt` 두 파일로 분리 — 둘 다 최상단에 상호 링크)

### 7.5 릴리스 패키징 (GitHub Releases)

단일 exe는 용량 때문에 저장소가 아니라 **GitHub Releases 첨부**로 배포합니다.

- 배포물 staging 위치: `dist\` (`.gitignore` 제외 — 커밋 안 됨)
- `dist\WTMM\` 안에 `WTMM.exe` + `사용안내.txt` + `UserGuide.txt` 를 넣고 압축 → `dist\WTMM_v0.4.0_portable.zip` (zip 루트 = `WTMM\`)
- 업로드: `gh release create v0.4.0 dist\WTMM_v0.4.0_portable.zip` 또는 GitHub 웹 Releases 첨부
- `publish\`(빌드 산출물) · `dist\`(포장 산출물) · `WTMM.exe` · `data\` · `mods\` 는 모두 저장소에 커밋하지 않음

### 7.6 쓰기 권한 검사

`Program.cs` 에서 시작 시 `IsAppRootWritable()` 로 `AppRoot` 가 쓰기 가능한지 실측 검사합니다. `C:\Program Files` 등 Windows 가 보호하는 폴더에서 실행되면 안내창을 띄우고 종료합니다 (설정·모드 적용이 모두 실패하기 때문).

---

## 8. UI 구성

[MainForm.cs](../MainForm.cs) 에서 테이블 레이아웃(`TableLayoutPanel`)으로 6개 패널을 수직 배치:

| 행 | 패널 | 내용 |
|---|---|---|
| 0 | Header | WTMM 로고, 타이틀, 안전 문구, 언어 전환 버튼 |
| 1 | GamePath | 워테일즈 설치 경로 + 폴더 변경, 감지/res.pak 확인, 모드 폴더 경로 + 열기 |
| 2 | Mods | 모드 목록 (리스트뷰, 체크박스, 상태 컬럼), 드롭 힌트 |
| 3 | Info | 선택 모드 정보 (이름·버전·제작자·설명 스크롤) |
| 4 | Buttons | 적용(Deploy) / 검증(Verify) / 바닐라 복원(Restore Vanilla) |
| 5 | Status | 상태 메시지 라벨 |

모드 목록의 "State" 컬럼은 모드 상태를 한눈에 보여줍니다 (미적용·적용됨·소스없음(고스트) 등).

---

## 9. 사용 흐름

1. `WTMM.exe` 실행
2. 워테일즈 설치 폴더 확인 (못 찾으면 "폴더 변경"으로 지정)
3. "열기"로 `mods` 폴더를 열고 모드 ZIP을 넣거나, 창에 드래그 앤 드롭
4. 적용할 모드 체크
5. **적용(Deploy)** 버튼 → **확인창**에서 적용될/해제될 모드를 확인하고 [적용] → 체크한 모드만 결정론적으로 리빌드, 완료 시 **결과창**(적용·해제 개수 + 재시작 안내) 표시
6. 게임 실행
7. 문제 생기면 **검증(Verify)** 또는 **바닐라 복원(Restore Vanilla)**

---

## 10. 제약과 알려진 한계

- **게임 경로 자동 감지**: 현재는 하드코딩된 Steam 기본 경로(`Program Files\Steam\steamapps\common\Wartales` 등)와 `settings.json` 만 후보로 탐색. 레지스트리나 `libraryfolders.vdf` 스캔은 없음. 다른 경로에 설치했으면 수동 지정 필요.
- **단일 게임**: 런처는 하나의 Wartales 설치만 관리 (멀티 게임 프로필 미지원).
- **바이너리 델타와 게임 버전**: 특정 baseline SHA-256 에 의존하는 바이너리 모드는 게임 업데이트 후 사용 불가. 모드 제작자의 업데이트 필요.
- **모드 충돌**: 같은 **단위**(CDB 레코드/필드, XML 노드/xpath, 통째 교체 엔트리·외부 파일, 겹치는 바이트 범위)를 건드리는 모드만 충돌로 감지. 같은 PAK 엔트리라도 내용이 겹치지 않으면 통과. 병합은 자동으로 하지 않음.

---

## 11. 변경 이력 (주요)

| 버전 | 주요 변경 |
|---|---|
| v0.2.3 | 원작 초기 (cdbPatch, xmlMerge, replaceEntry) |
| v0.3.0 | 외부 파일 연산 추가 (externalBinaryDelta, externalXmlMerge, externalReplaceFile), JACKOBBD1 델타 |
| v0.3.1 | 게임 업데이트 복구 (stale-state lock 해소) |
| **v0.4.0** | **포터블 데이터 구조, 모드 폴더 자동 스캔, per-mod 토글, 적용 전 확인창·적용 후 결과창, 충돌 감지(CDB 레코드/필드·XML 노드/xpath·바이트 범위 단위), 한/영 UI, 워테일즈 마크업 내성, `res.pak` 내부 엔트리 바이너리 델타(`entryBinaryDelta`)** |

---

## 12. 크레딧과 라이선스

- **원작 런처, 패키지 포맷, 안전 모델**: **JACKOBTHATSME** — *JACKOB's Wartales Mod Launcher*
- **WTMM 포크 및 개선**: **legbreaker** (모드 폴더 워크플로우, per-mod 토글, 충돌 감지, i18n, 워테일즈 마크업 지원, 포터블화, in-pak 바이너리 델타 `entryBinaryDelta`)

원작 프로젝트는 명시적 라이선스 없이 소스가 공개되어 있습니다. 소스 공개가 재배포 권리를 부여하지는 않으므로, 이 포크는 원작자의 크레딧을 그대로 유지합니다.

---

## 13. 관련 문서

- [README.md](../README.md) / [README.ko.md](../README.ko.md) — 프로젝트 개요 (영어 / 한국어)
- [사용안내.txt](../사용안내.txt) / [UserGuide.txt](../UserGuide.txt) — 배포 동봉 사용자 안내 (한/영)
- [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md) — 모드 패키지 포맷 상세 스펙
- [MOD_AUTHOR_GUIDE.ko.md](MOD_AUTHOR_GUIDE.ko.md) — 모드 제작자 가이드 (`entryBinaryDelta`·마크업 내성 활용)
- [WTMM_CLI_GUIDE.ko.md](WTMM_CLI_GUIDE.ko.md) — 개발자 CLI 설명서 (`wtmm-cli` 명령·옵션·예제)
- [PROJECT_OVERVIEW.md](PROJECT_OVERVIEW.md) — 이 문서의 영어판
