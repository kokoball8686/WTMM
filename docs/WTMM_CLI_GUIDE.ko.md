# WTMM CLI 설명서

[English](WTMM_CLI_GUIDE.md) · **한국어**

> **v0.4.0 · 작성일: 2026-12-05**
> 대상: `wtmm-cli` (WTMM의 개발자용 커맨드 라인)

`wtmm-cli` 는 WTMM의 **개발자용 커맨드 라인**입니다. GUI와 **완전히 동일한 코어**(`LauncherCore.*`)를
그대로 사용하므로, CLI가 수행하는 적용/검증/복원은 런처에서 버튼을 누르는 것과 똑같습니다.
WinForms 의존성이 없고, 별도의 코드 경로도 없습니다.

이 도구는 **소스 저장소에만 포함**됩니다. 배포 ZIP에는 들어가지 않으며, 일반 사용자는 알 필요가
없습니다. 터미널에서 모드 작업을 스크립트로 자동화하거나 패키지를 검사하려는 **모드 제작자·유지보수자**를
위한 도구입니다.

---

## 1. 왜 필요한가

- **같은 로직, GUI 없이**: CLI는 런처 코어 소스 파일을 직접 링크해 컴파일하므로, 런처의 동작과
  어긋날 수 없습니다.
- **스크립트 가능**: 빌드 스크립트나 CI 단계에서 모드 세트 재적용, 검증, 원본 복원을 자동화할 수 있습니다.
- **검사 가능**: 런처를 열지 않고 패키지의 매니페스트와 연산을 출력(`inspect`)할 수 있어, 모드 패키지를
  만들거나 디버깅할 때 편리합니다.
- **포터블 폴더 지정**: `--root` 로 어느 작업 디렉터리에서든 특정 WTMM 폴더를 지정할 수 있어, 테스트
  데이터가 실제 설치본과 섞이지 않습니다.

---

## 2. 빌드와 실행

CLI는 `cli/` 폴더에 자체 프로젝트 파일(`cli/WTMM.Cli.csproj`)로 들어 있습니다. 런처 빌드에서 제외되어
있어, WTMM을 빌드해도 CLI는 빌드되지 않고 그 반대도 마찬가지입니다.

```powershell
# 저장소 루트에서
dotnet build cli\WTMM.Cli.csproj -c Release

# 생성되는 실행 파일은 wtmm-cli.exe
dotnet run --project cli\WTMM.Cli.csproj -c Release -- --help
```

어셈블리 이름이 `wtmm-cli` 이므로, 빌드 결과 실행 파일은 `wtmm-cli.exe` 입니다.

---

## 3. 전역 옵션

아래 옵션은 모든 명령과 함께 쓸 수 있고, 순서는 상관없습니다.

| 옵션 | 의미 |
|---|---|
| `--root <폴더>` | 작업 대상 **WTMM 포터블 폴더**(보통 `WTMM.exe` 가 있는 폴더). 기본값은 CLI 자신의 exe가 있는 폴더입니다. 경로를 해석하기 **전에** 적용되므로, `data\`, `mods\`, `state.json` 을 통째로 다른 곳으로 돌릴 수 있습니다. |
| `--game <폴더>` | `res.pak` 이 들어 있는 **워테일즈 폴더**. 기본값은 자동 감지(런처가 쓰는 것과 같은 기본 Steam 경로 + `settings.json`)입니다. 이번 실행에만 적용되며 **`settings.json` 에 저장되지 않습니다**. |
| `-h`, `--help` | 사용법을 출력하고 종료합니다. |

> `--root` 는 개발자용 탈출구입니다. 빌드 출력 폴더에서 CLI를 실행하더라도 `C:\Games\WTMM` 같은 특정
> WTMM 폴더를 대상으로 삼을 수 있습니다. `--game` 은 런처의 저장된 설정을 바꾸지 않고 두 번째 게임
> 설치본을 테스트할 수 있게 해줍니다.

---

## 4. 명령

| 명령 | 설명 |
|---|---|
| `paths` | 해석된 폴더(`AppRoot`, `DataRoot`, 설정 파일, 모드 폴더, 게임 폴더, 상태 파일)를 표시합니다. 유효한 게임 폴더가 없어도 동작합니다. |
| `list` | 모드 폴더에서 찾은 모드 목록을 활성 상태·유효성과 함께 표시합니다. |
| `state` | `state.json` 에 적용 중으로 기록된 모드를 표시합니다. |
| `conflicts` | 켜진 모드들 사이의 겹치는 변경을 감지합니다. |
| `apply` | 현재 활성화된 모드 세트를 재적용합니다(런처의 Deploy에 해당). |
| `apply --all` | 모드 폴더의 **모든** 유효 패키지를 켜고 적용합니다. |
| `apply --enable a,b` | 지정한 모드 id만 정확히 적용합니다. |
| `verify` | 런처가 관리하는 모든 파일을 런처 상태와 대조해 검증합니다. |
| `restore` | 관리 중인 모든 모드를 제거하고 바닐라 baseline을 복원합니다. |
| `inspect <mod.zip>` | 패키지의 매니페스트와 연산 목록을 출력합니다. |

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

무엇이든 적용하기 전에, 올바른 폴더를 가리키고 있는지 이 명령으로 먼저 확인하세요.

### list

```powershell
wtmm-cli list
```

각 줄은 `[표시] <id> <이름> v<버전>` 형식입니다.

| 표시 | 의미 |
|---|---|
| `x` | 활성화됨 (다음 적용에 포함됨) |
| ` ` (공백) | 있지만 비활성 |
| `!` | 잘못된 패키지 (사유가 `[invalid: …]` 로 덧붙음) |

적용된 상태이지만 원본 ZIP이 모드 폴더에 더 이상 없는 모드는 `[applied, no source]` (고스트 행)로
표시됩니다.

### state

```powershell
wtmm-cli state
```

게임 폴더, 설치된 모드 수, 그리고 런처가 기록한 각 설치 모드의 id·이름·버전을 출력합니다.

### conflicts

```powershell
wtmm-cli conflicts
```

```
No conflicts detected.
```

또는 겹치는 대상과 그 대상를 건드리는 모드들의 목록을 출력합니다. 충돌은 CDB 레코드/필드, XML
노드/xpath, 통째 교체 엔트리·외부 파일, 바이너리 바이트 범위 단위로 평가됩니다. GUI와 같은 규칙입니다.

### apply

적용은 런처의 Deploy와 같습니다. 깨끗한 baseline에서 영향받는 모드만으로 결정론적 리빌드를 수행하고,
검증한 뒤 실패하면 롤백합니다.

```powershell
# 현재 활성화된 것만 재적용 (Deploy 버튼과 동일)
wtmm-cli apply

# 모드 폴더의 모든 유효 패키지를 켜고 적용
wtmm-cli apply --all

# 정확히 이 모드 id들만 적용 (쉼표 구분)
wtmm-cli apply --enable author.mod-one,author.mod-two
```

`--all` 과 `--enable` 은 함께 쓸 수 없습니다.

고스트 행(원본 ZIP이 없는 적용 모드)은 GUI와 동일하게 플레인 `apply` 가 **그대로 유지**합니다. 원본
ZIP이 없는 추가 적용 id를 유지하려면 명시적으로 넘기세요.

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

관리 대상 파일이 예상 밖으로 바뀌었으면 0이 아닌 코드로 종료합니다.

### restore

```powershell
wtmm-cli restore
```

관리 중인 모든 모드를 제거하고, 런처가 관리하는 모든 baseline(`res.pak` 만이 아님)을 복원합니다.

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

`inspect` 는 패키지를 읽기만 하며 게임을 건드리지 않습니다.

---

## 5. 종료 코드

| 코드 | 의미 |
|---|---|
| `0` | 성공 |
| `1` | 오류(stderr에 `error: …` 로 메시지 출력) 또는 명령 미지정 |

게임 폴더 없음, 알 수 없는 모드 id, 알 수 없는 옵션, 파싱 실패한 패키지 등 모든 실패는 stderr에
`error: <메시지>` 로 보고되고 `1` 을 반환하므로, 스크립트에서는 `$LASTEXITCODE` 만 확인하면 됩니다.

---

## 6. 활용 예

**테스트 폴더를 지정하고 모든 경로 확인**

```powershell
wtmm-cli paths --root C:\Games\WTMM
```

**설정을 바꾸지 않고 두 번째 게임 설치본에 모드 세트 시험**

```powershell
wtmm-cli list  --game C:\Games\Wartales-test
wtmm-cli apply --all --game C:\Games\Wartales-test
wtmm-cli verify --game C:\Games\Wartales-test
```

**배포 전 패키지 점검**

```powershell
wtmm-cli inspect dist\my-mod.zip
```

**테스트 설치본 초기화**

```powershell
wtmm-cli restore --game C:\Games\Wartales-test
```

---

## 7. 런처와의 관계

CLI는 런처의 코어 소스 파일을 직접 컴파일합니다(`cli/WTMM.Cli.csproj` 참고). 따라서 `LauncherCore.*`,
PAK·바이너리 델타 엔진, 패키지 모델, 문자열 테이블을 GUI와 공유합니다. 런처의 WinForms UI
(`MainForm.cs`, `Program.cs`)만 GUI 전용이며 CLI는 사용하지 않습니다.

설계·구조·안전 모델은 [PROJECT_OVERVIEW.ko.md](PROJECT_OVERVIEW.ko.md), 패키지 스키마는
[PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md), 모드 제작은 [MOD_AUTHOR_GUIDE.ko.md](MOD_AUTHOR_GUIDE.ko.md)
를 참고하세요.
