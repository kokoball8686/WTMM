# WTMM — 워테일즈 모드 매니저

[English](README.md) · **한국어**

**WTMM**은 **Wartales Mod Manager**(워테일즈 모드 매니저)의 약자입니다. 워테일즈를 위한 가볍고 완전 오프라인인 모드 매니저로, 모드 패키지를 게임의 `mods` 폴더에 넣고 각 모드를 켜고 끈 뒤 **적용(Deploy)** 버튼을 누르면 됩니다.

WTMM은 **JACKOBTHATSME** 님의 **JACKOB's Wartales Mod Launcher** 를 기반으로 한 커뮤니티 포크이며, **legbreaker** 가 개량·유지보수합니다.

> 배포 ZIP에는 `WTMM.exe` 옆에 사용자 안내 두 개가 들어 있습니다 — `사용안내.txt` (한국어) 와 `UserGuide.txt` (English).

## 저장소 문서

| 파일 | 용도 |
|---|---|
| `README.md` | GitHub 프로젝트 개요 (영어) |
| `README.ko.md` | 이 파일 — 한국어 프로젝트 개요 |
| `사용안내.txt` | 배포 ZIP에 동봉되는 사용자 안내 (한국어) |
| `UserGuide.txt` | 배포 ZIP에 동봉되는 사용자 안내 (영어) |
| `PACKAGE_FORMAT.md` | 모드 제작자용 모드 패키지 포맷 v1 스펙 |
| `docs/PROJECT_OVERVIEW.ko.md` | 개발자용 개요 — 설계·구조·안전 모델 (한국어) |
| `docs/PROJECT_OVERVIEW.md` | 개발자용 개요 (영어) |
| `docs/MOD_AUTHOR_GUIDE.ko.md` | 모드 제작자 가이드 — `entryBinaryDelta`·마크업 내성 (한국어) |
| `docs/MOD_AUTHOR_GUIDE.md` | 모드 제작자 가이드 (영어) |
| `docs/WTMM_CLI_GUIDE.ko.md` | 개발자 CLI 설명서 — `wtmm-cli` (한국어) |
| `docs/WTMM_CLI_GUIDE.md` | 개발자 CLI 설명서 (영어) |
| `docs/releases/` | 버전별 릴리즈 노트 (`v0.4.0.md` …) |

## v0.4.0에서 추가된 것

- **mods 폴더 자동 스캔** — 워테일즈 폴더의 `mods\*.zip` 을 자동으로 찾아 목록에 표시
- **모드별 켜기/끄기** — 체크박스로 각 모드를 켜고 끔
- **적용(Deploy)** — 켠 모드만 깨끗한 원본(baseline) 위에 다시 쌓아 올리고, 검증과 롤백 수행. 실행 전 **확인창**에서 적용될/해제될 모드를 보여주고, 완료 후 **결과창** 표시
- **모드 정보 패널** — 선택한 모드의 이름·버전·제작자·설명 표시
- **충돌 감지** — 켠 모드들이 실제로 같은 단위를 바꿀 때만 경고 (CDB 레코드/필드, XML 노드/xpath, 통째 교체 엔트리·외부 파일, 겹치는 바이트 범위). 같은 PAK 엔트리를 건드려도 내용이 겹치지 않으면 경고하지 않음
- **한국어 / English UI** — 원클릭 전환, 설정에 저장
- **`entryBinaryDelta`** — `res.pak` 내부 엔트리(HBSON `.prefab` 등)를, 파일 전체가 아니라 버전 가드가 걸린 작은 델타로 패치: 벨레리온 바다뱀 수정은 약 295 KB 통짜 교체 대신 **221 바이트** 델타
- **워테일즈 마크업 지원** — `<::color0::>` 같은 비표준 마크업을 마스킹·복원해 `xmlMerge` 가 처리하므로 한국어 텍스트 패치가 정상 적용. 원작 런처는 이런 파일을 아예 병합하지 못합니다.

`entryBinaryDelta` 와 마크업 내성을 자기 모드에 쓰는 방법은 [docs/MOD_AUTHOR_GUIDE.ko.md](docs/MOD_AUTHOR_GUIDE.ko.md) 를 보세요.

창에 모드 ZIP을 끌어다 놓아도 되며, 이 경우 패키지가 `mods` 폴더로 복사됩니다.

## 빠른 시작

1. `WTMM.exe` 실행
2. 워테일즈 설치 경로 확인 (필요하면 **폴더 변경**)
3. **mods** 폴더를 열고 호환되는 모드 ZIP을 넣기 (또는 창에 끌어다 놓기)
4. 적용할 모드만 체크
5. **적용(Deploy)** 누르기 — 확인창에서 적용될/해제될 모드를 확인하고, 완료 후 결과창 표시
6. 언제든지 **파일 검증** / **원본 복원** 가능

> 포터블 폴더는 바탕화면·문서·다른 드라이브 등 **쓰기가 되는 곳**에 풀어 주세요. `C:\Program Files` 같은 보호된 폴더에서는 설정과 모드 데이터를 저장할 수 없습니다.

## 게임 업데이트 복구 (v0.3.1 계승)

런처가 관리하는 모드가 설치된 상태에서 워테일즈가 업데이트되면 stale-state 잠금이 생길 수 있습니다. v0.3.1은 이를 해결합니다.

런처가 관리하는 게임 파일이 런처 밖에서 변경된 것을 감지하면, 게임을 건드리기 전에 멈추고 안전한 복구 경로를 제시합니다. 복구를 받아들이기 전:

1. 워테일즈를 종료합니다.
2. Steam에서 **워테일즈 → 속성 → 설치된 파일 → 게임 파일 무결성 검사**를 실행하고 끝날 때까지 기다립니다.
3. 런처를 다시 시작합니다.
4. 런처 상태 복구 안내를 받아들입니다.
5. 현재 워테일즈 패치를 지원하는 모드 버전만 설치합니다.

복구 동작은 `res.pak`, `hlboot.dat` 등 어떤 워테일즈 게임 파일도 **다시 쓰지 않습니다**. 이전 런처 상태를 타임스탬프가 붙은 `.pre-update-*` 백업으로 보관하고, 새 상태로 시작해 다음 호환 모드가 현재 게임 baseline을 캡처할 수 있게 합니다.

엄격한 바이너리 델타 SHA-256 검사는 계속 활성화됩니다. 복구가 오래된 바이너리 모드를 새 워테일즈 빌드와 호환되게 만들어 주지는 않습니다.

## 패키지 모델

모드 하나에 임의 개수의 연산을 담을 수 있고, PAK 엔트리와 워테일즈 폴더의 일반 파일을 모두 수정할 수 있습니다.

지원 연산:

- `cdbPatch`
- `xmlMerge`
- `replaceEntry`
- `entryBinaryDelta`
- `externalBinaryDelta`
- `externalXmlMerge`
- `externalReplaceFile`

외부 대상은 패키지가 정의한 상대 경로입니다. 런처는 모드 이름이나 특정 외부 파일명을 하드코딩하지 않습니다.

## 안전 모델

- 런처가 관리하는 PAK 엔트리와 외부 파일의 깨끗한 baseline을 캡처
- 결과를 baseline → 켠 모드(설치 순서) 로 재구성
- 모드 하나를 끄면 baseline + 나머지 모드로 재구성
- `원본 복원(Restore Vanilla)` 은 `res.pak` 만이 아니라 런처가 관리하는 모든 baseline을 복원
- 모든 외부 대상 경로를 검증하고, 선택한 워테일즈 폴더 밖으로의 쓰기를 차단
- 바이너리 델타는 지원되는 baseline SHA-256, 각 hunk의 예상 바이트, 선언된 결과 SHA-256을 요구
- 게임 파일이 예상 밖으로 바뀌면 덮어쓰지 않고 중단
- 여러 파일 커밋은 스냅샷과 롤백 시도로 부분 적용 상태를 남기지 않도록 함

패키지 스키마와 연산 상세는 [PACKAGE_FORMAT.md](PACKAGE_FORMAT.md) 를 참고하세요.

## 기능

- `mods` 폴더의 모드 자동 스캔·관리
- 체크박스로 개별 모드 켜기/끄기
- 켠 모드만 결정론적 리빌드로 적용
- 켠 모드 간 충돌 감지
- `res.pak` 내부 엔트리에 대한 버전 가드 바이너리 패치 (`entryBinaryDelta`)
- 워테일즈 비표준 지역화 마크업(`<::color0::>` 등) 내성 `xmlMerge`
- 런처가 관리하는 파일 검증
- 런처가 관리하는 바닐라 baseline 복원
- 한국어 / English UI
- 완전 오프라인
- PowerShell 미사용
- 외부 다운로드 없음
- 레지스트리 변경 없음

## 패키지 호환성

`JACKOB_WARTALES_MOD_V1` 포맷은 바뀌지 않았으며, `cdbPatch`·`xmlMerge`·`replaceEntry` 를 쓰는 기존 패키지는 계속 호환됩니다.

v0.3.0 외부 파일 연산을 쓰는 패키지는 다음을 선언해야 합니다:

```json
"minimumLauncherVersion": "0.3.0"
```

## 요구 사항

- Windows 64비트
- 워테일즈

릴리스 빌드는 자체 포함(self-contained) Windows 실행 파일로 배포되며, 배포된 런처에는 별도의 .NET 설치가 필요하지 않습니다.

## 빌드

```powershell
dotnet build -c Release
```

`net10.0-windows` (WinForms) 를 대상으로 하며 .NET 10 SDK가 필요합니다.

**개발자용 CLI**(`wtmm-cli`)가 `cli/` 에 있으며, 터미널에서 같은 코어 로직을 구동합니다. 소스 전용이라 배포 ZIP에는 들어가지 않습니다:

```powershell
dotnet build cli\WTMM.Cli.csproj -c Release
```

명령·옵션은 [docs/WTMM_CLI_GUIDE.ko.md](docs/WTMM_CLI_GUIDE.ko.md) 를 참고하세요.

## 중요

이 런처용으로 만들어진 모드 패키지만 설치하세요. 모드들은 같은 데이터나 바이트를 서로 호환되지 않게 바꾸려 할 때 여전히 충돌할 수 있으며, 호환성 검사가 그런 경우를 안전하게 막도록 설계되어 있습니다.

워테일즈 업데이트 후에는 정확한 baseline 해시나 바이트에 의존하는 모드가 다시 적용되기 전에 업데이트가 필요할 수 있습니다.

## 크레딧 및 라이선스

- 원작 런처, 패키지 포맷, 안전 모델: **JACKOBTHATSME** — *JACKOB's Wartales Mod Launcher*
- WTMM 포크 및 개선: **legbreaker** (모드 폴더 워크플로, 개별 모드 토글, 충돌 감지, i18n, 워테일즈 마크업 지원, `entryBinaryDelta`)

원작 프로젝트는 별도의 라이선스를 명시하지 않고 소스를 공개하고 있습니다. 소스 공개가 재배포 권한을 부여하는 것은 아니므로, 이 포크는 원작자의 크레딧을 그대로 유지합니다.
