# WTMM 모드 제작자 가이드 — 원작 런처가 못 하는 두 가지

[English](MOD_AUTHOR_GUIDE.md) · **한국어**

WTMM은 *JACKOB's Wartales Mod Launcher* 를 기반으로 한 포크입니다. 원작의 패키지 포맷
(`JACKOB_WARTALES_MOD_V1`)을 그대로 호환시키면서, 원작 런처에는 없는 두 가지 능력을 더했습니다.

1. **`entryBinaryDelta`** — `res.pak` **안의 바이너리 엔트리**를, 파일 전체가 아니라 아주 작은
   **버전 가드 딜타**로 패치합니다.
2. **관대한 XML 병합** — 워테일즈의 **비표준 마크업**(`<::color0::>` 등)이 섞인 XML도 병합합니다.
   엄격한 XML 파서(원작 런처 포함)는 이런 파일을 거부합니다.

둘 다 같은 목적에서 나왔습니다. **커뮤니티 모드를 더 작고, 더 안전하고, 예전엔 불가능했던 곳까지
가능하게 만들자.** 이 가이드는 각 기능이 무엇을 위한 것이고 어떻게 쓰는지 설명합니다.

전체 스키마 레퍼런스: [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md).

---

## 1부 — `entryBinaryDelta` 로 정밀 바이너리 패치

### 1.1 문제

워테일즈의 흥미로운 콘텐츠 상당수는 **`res.pak` 안에 포장된 바이너리 파일**에 들어 있습니다.
대표적으로 지역·거점(POI)·스크립트 이벤트를 정의하는 HBSON `.prefab` 파일입니다. 런처의 기존
in-pak 연산 두 가지로는 이 파일을 건드릴 수 없습니다.

| 연산 | 대상 | 바이너리 `.prefab` 에서 |
|---|---|---|
| `cdbPatch` | CastleDB JSON (`data.cdb`) | ✗ JSON 이 아님 |
| `xmlMerge` | XML 엔트리 | ✗ XML 이 아님 |
| `replaceEntry` | 모든 엔트리 | ✓ 다만 **파일 전체**를 배포 |

`replaceEntry` 는 기술적으로는 됩니다. 하지만 실제 비용이 두 가지 있습니다.

- **용량.** 엔트리 전체 사본을 배포합니다. 코드 3줄만 고쳐도 파일 전체를 실어 나릅니다.
- **버전 가드 없음.** `replaceEntry` 는 패키지가 가진 바이트로 엔트리를 **무조건** 덮어씁니다.
  게임 업데이트로 그 엔트리가 바뀌어도, 낡은 교체본이 새 데이터 위에 그대로 쓰이는 것을 막지
  못합니다.

### 1.2 `entryBinaryDelta` 가 하는 일

`entryBinaryDelta` 는 `res.pak` 안의 한 엔트리에 **가드가 걸린 바이너리 변환**을 적용합니다.
`externalBinaryDelta` 와 **완전히 같은 딜타 엔진과 SHA-256 가드**를 재사용하되, 기준(baseline)은
어떤 모드도 적용되기 전에 WTMM이 **`res.pak` 에서 캡처한 깨끗한 엔트리**입니다.

- 패키지는 **편집된 구간만** 담습니다. 엔트리 전체가 아닙니다.
- 딜타 헤더에 **깨끗한 baseline의 SHA-256** 이 들어 있어, 그 엔트리가 만들어질 때의 게임 버전과
  일치할 때만 적용됩니다.
- 선언된 **결과 SHA-256** 은 커밋 전에 검증됩니다.

### 1.3 `replaceEntry` 보다 나은 이유

| | `replaceEntry` | `entryBinaryDelta` |
|---|---|---|
| 배포 데이터 | 엔트리 전체 (수백 KB) | 편집 구간만 (보통 수백 바이트) |
| 버전 가드 | 없음 | baseline SHA-256 + 결과 SHA-256 |
| 게임 업데이트 후 | 조용히 덮어씀 | `Unsupported game version … This mod needs an update.` 로 중단 |
| 같은 엔트리에 모드 2개 | 나중 것이 이김 | 겹치지 않는 편집은 합쳐짐, 겹치면 충돌로 보고 |

실제 사례: 커뮤니티 **벨레리온 바다뱀 수정**은 깨끗한 크기가 **301,827 바이트**인 `.prefab` 엔트리
하나에 스크립트 3줄을 끼워 넣습니다. `replaceEntry` 패키지라면 약 295 KB 를 실어 나르지만,
`entryBinaryDelta` 로는 버전 가드를 포함해도 **221 바이트** 짜리 `.jbd` 파일 하나면 됩니다.

### 1.4 매니페스트에서의 연산

```json
{
  "type": "entryBinaryDelta",
  "entry": "content/regions/Belerion_1/POI/RegionBelerion1.prefab",
  "source": "patches/RegionBelerion1.jbd",
  "expectedSha256": "<깨끗한 res.pak 엔트리의 sha256>",
  "resultingSha256": "<패치된 엔트리의 sha256>"
}
```

| 필드 | 필수 | 의미 |
|---|---|---|
| `entry` | 예 | `res.pak` **안쪽** 엔트리 경로 (슬래시 사용) |
| `source` | 예 | 딜타 파일의 패키지 경로 (`.jbd` 또는 JSON 딜타) |
| `expectedSha256` | 선택 | 딜타 헤더의 baseline SHA 중복 기재; 있으면 반드시 일치해야 함 |
| `resultingSha256` | 선택 | 딜타 헤더의 결과 SHA 중복 기재; 있으면 반드시 일치해야 함 |

> `entryBinaryDelta` 는 런처 **v0.4.0** 에서 추가되었으므로, 이 연산을 쓰는 패키지는
> `"minimumLauncherVersion": "0.4.0"` 을 선언하는 것이 좋습니다.

### 1.5 인코딩

`externalBinaryDelta` 가 쓰는 두 인코딩을 모두 받습니다.

- **`JACKOBBD1`** — 압축된 바이너리 COPY/ADD 딜타. 편집이 **파일 길이를 바꿀 때**(삽입·삭제) 이
  형식을 씁니다. 길이가 바뀌는 편집에는 필수입니다.
- **`JACKOB_BINARY_DELTA_V1`** — 고정 길이 JSON 헝크. `expected` 와 `replacement` 의 길이가 같아야
  합니다.

바이트 단위 정의는 [PACKAGE_FORMAT.md → entryBinaryDelta](../PACKAGE_FORMAT.md#entrybinarydelta)
및 [JACKOBBD1 레이아웃](../PACKAGE_FORMAT.md#jackobbd1--variable-length-copyadd-delta) 을 보세요.

### 1.6 딜타 만드는 법

1. 엔트리의 **깨끗한 baseline 바이트**를 얻습니다 (수정되지 않은 `res.pak` 에서 추출).
2. 같은 엔트리의 **편집된 바이트**를 준비합니다.
3. 두 버전의 **최소 편집 구간**을 계산합니다 — 공통 접두(prefix)와 공통 접미(suffix).
4. `JACKOBBD1` 딜타를 만듭니다.

```text
"JACKOBBD1"
sha256(baseline)
sha256(result)
uint64 baseline 크기
uint64 result 크기
uint32 세그먼트 수
  COPY  uint64 baseline에서의 오프셋, uint32 길이   // baseline 에서 그대로 가져온 바이트
  ADD   uint32 길이, byte[길이] 리터럴 데이터        // 새로 넣거나 교체한 바이트
```

바다뱀 수정의 경우 정확히 세 세그먼트입니다 — `COPY(0, 35475)`, `ADD(<97바이트 편집 구간>)`,
`COPY(35479, 266348)` — 합쳐서 221 바이트입니다.

5. `.jbd` 를 패키지에 넣고, 매니페스트에서 참조하고, `expectedSha256` / `resultingSha256` 값을
   채웁니다.

### 1.7 적용 시 동작

- 실제 엔트리의 크기와 SHA-256 이 딜타 헤더와 일치하면 편집이 적용되고, 결과가 선언된 결과
  SHA-256 과 대조됩니다.
- 엔트리가 더 이상 일치하지 않으면(게임 업데이트로 바뀜) WTMM은 다음 메시지와 함께 중단합니다.

```text
Unsupported game version — target file has changed. This mod needs an update. Target: <entry>
```

  어떤 것도 덮어쓰지 않습니다.
- **바닐라 복원(Restore Vanilla)** 은 다른 관리 대상 엔트리와 똑같이, 이 엔트리도 캡처된 baseline
  으로 되돌립니다.
- 충돌 감지는 baseline 좌표계의 **바이트 범위 단위**로 동작합니다. 같은 `.prefab` 의 서로 다른
  부분을 고치는 모드 두 개는 공존하고, 겹치는 편집은 충돌로 보고됩니다.

---

## 2부 — 워테일즈 비표준 마크업을 위한 관대한 XML 병합

### 2.1 문제

워테일즈 지역화 파일(예: `texts_ko.xml`)은 텍스트 값 안에 **인라인 마크업**을 직접 박아 둡니다.

```xml
<Text>안녕하세요 <::color0::>선장님</::color0::>!</Text>
```

콜론으로 시작하는 이름 `<::color0::>` 와 `</::color0::>` 은 **정상적인 XML 이 아닙니다.** 엄격한
XML 파서는 문서 전체를 거부하므로, 원작 런처의 `xmlMerge` 는 이런 파일에서 실패합니다 — 제작자는
어쩔 수 없이 버전 가드도 없는 `replaceEntry` 로 파일 전체를 통째 교체해야 했습니다.

### 2.2 WTMM은 어떻게 처리하나

WTMM의 XML 병합은 파싱 전에 모든 `<::…::>` 토큰을 안전한 자리표시자로 **마스킹**하고, 요청한
노드 변경을 적용한 뒤, 출력에서 원래 토큰을 **복원**합니다. 덕분에 문서가 엄격하게 파싱되면서도
`<::color0::>` 마크업이 바이트 단위로 그대로 보존됩니다.

이는 `xmlMerge`(`res.pak` 안 엔트리)와 `externalXmlMerge`(`res.pak` 밖 파일) 양쪽에 모두 적용됩니다.

### 2.3 무엇이 가능해지나

- **실제로 동작하는 한국어 / 지역화 텍스트 패치** — `texts_ko.xml` 등에 대한 `xmlMerge` 가 파싱
  실패 없이 정상 적용됩니다.
- **작고 의미 단위인 패치** — 원하는 문자열만 바꿉니다. 지역화 파일 전체를 재배포할 필요가 없습니다.
- **기존 포맷과 완전 호환** — 원작 런처가 쓰는 것과 동일한 `JACKOB_XML_PATCH_V1` 페이로드입니다.
  차이는 오직, WTMM은 이 마크업에 걸려 넘어지지 않는다는 점입니다.

```json
{
  "type": "xmlMerge",
  "entry": "content/localization/texts_ko.xml",
  "source": "patches/texts_ko.xml.json"
}
```

---

## 호환성

`cdbPatch`·`xmlMerge`·`replaceEntry` 만 쓰는 패키지는 그대로 유효하며 `minimumLauncherVersion` 이
필요 없습니다. `entryBinaryDelta` 를 쓰는 패키지는 다음을 선언하는 것이 좋습니다.

```json
"minimumLauncherVersion": "0.4.0"
```

## 함께 보기

- [PACKAGE_FORMAT.md](../PACKAGE_FORMAT.md) — 전체 패키지 스키마와 딜타 바이트 레이아웃
- [PROJECT_OVERVIEW.ko.md](PROJECT_OVERVIEW.ko.md) — 설계·구조·안전 모델
- [releases/v0.4.0.md](releases/v0.4.0.md) — 릴리즈 노트
