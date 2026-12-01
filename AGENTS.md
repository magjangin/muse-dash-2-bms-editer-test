# Muse Dash 2 BMS Editor — Project Handover & Agent Guide

> [!CAUTION]
> ## 🚨 [필수 인수인계 원칙] 가장 중요한 1, 2, 3대 패키징 규칙
> 본 프로젝트의 유지보수 및 추가 개발 시 **아래 1, 2, 3번 규칙은 어떠한 경우에도 반드시 준수**해야 합니다:
>
> 1. **1번: 개인용 바이너리 (`publish/personal/muse dash 2 bms editer 1.exe`)**:
>    - **에셋 100% 영구 내장 단일 파일**: `EmbedNoteIcons=true` 옵션으로 빌드되어 모든 게임 스프라이트(120여 개 PNG)가 exe 내부에 완전히 임베드된 **순수 단일 실행 파일**입니다.
>    - **외부 폴더 절대 금지**: `publish/personal/` 디렉터리에는 외부 `note_icons/` 폴더를 복사하지 않고 오직 `muse dash 2 bms editer 1.exe` 단 하나만 존재해야 합니다.
>    - **시각적 식별**: 앱/창 아이콘은 **골드 앰버 + 숫자 1 뱃지**(`Assets/icon_personal.ico`), 창 제목 끝에 `(1. 개인용)` 이 자동 표기됩니다.
>    - **보안 및 저작권**: 게임 저작권 에셋이 내장되어 있으므로 **Git 추적에서 100% 영구 제외**(`.gitignore`)되어 있습니다.
>
> 2. **2번: 릴리즈용 바이너리 (`publish/release/muse dash 2 bms editer 2.exe`)**:
>    - **외부 폴더 분리형 패키지**: exe 자체는 에셋이 미내장된 순수 바이너리(`EmbedNoteIcons=false`)이며, **외부 `note_icons/` 폴더가 반드시 함께 있는 구성**입니다.
>    - **시각적 식별**: 앱/창 아이콘은 **사이언 블루 + 숫자 2 뱃지**(`Assets/icon_release.ico`), 창 제목 끝에 `(2. 릴리즈용)` 이 자동 표기됩니다.
>    - **용도**: 공개 깃허브 Releases 배포용 또는 외부 에셋 폴더를 직접 관리하는 사용자 대상 패키지입니다.
>
> 3. **3번: 퍼블리싱 전 클린 빌드 및 어셈블리명 고정 필수**:
>    - **사전 삭제 필수**: `.NET Single-File` 환경 특성상 기존 산출물이 남아있는 상태에서 덮어쓰기 빌드를 진행하면 캐시 꼬임 및 매니페스트 불일치가 발생합니다. 퍼블리싱 전 **반드시 대상 폴더의 기존 산출물을 완전 삭제 후 새로 패키징**해야 합니다 (`build_publish.bat`, `build_personal.bat`, `build_release.bat`에 기본 탑재).
>    - **임의 리네임 금지**: 빌드 후 파일 시스템에서 exe 이름을 임의 변경(`Move-Item`)하면 `HostFXR 0x80008092` 크래시가 발생하므로, 반드시 프로필의 `<AssemblyName>`(`muse dash 2 bms editer 1`, `muse dash 2 bms editer 2`)을 통해 컴파일 시점부터 파일명이 결정되도록 유지해야 합니다.

---

## 0. 이 저장소는 뮤즈 대시 1 에디터의 포크입니다 (2026-11-15 분기)

* **원본**: `H:\source\repos\muse dash bms editer` (뮤즈 대시 1용). 이 저장소의 git 원격 이름은 **`upstream`** (`H:/local-repos/muse dash bms editer.git`)이며, 분기 시점은 `664f0c8` 입니다. 원본의 수정은 `git fetch upstream` → `git merge upstream/main` 으로 받아옵니다. **에이전트는 커밋·푸시·머지·정리(청소)를 사용자가 직접 시키기 전에는 절대 하지 않고, 먼저 권하지도 않습니다.** **`upstream` 으로 push 하지 마십시오** (원본 에디터 저장소입니다). 이 포크 전용 GitHub 저장소는 원격 **`origin`** = https://github.com/magjangin/muse-dash-2-bms-editer-test (공개) 입니다. 원본의 버전 태그(`v0.1.0`~`v0.1.5`, 뮤즈 대시 1 에디터 릴리스)는 `origin` 에 올리지 않았습니다.
* **원본과 갈라 둔 이름** — 두 에디터를 한 PC 에 같이 깔기 때문에, 같으면 서로 덮어씁니다. 값은 전부 [`Services/AppIdentity.cs`](muse%20dash%20bms%20editer/Services/AppIdentity.cs) 한곳에 모았습니다.
  - 사용자 데이터 폴더 `%LocalAppData%\muse dash 2 bms editer\` (원본: `muse dash bms editer`) — 설정·자동 저장·백업·노트 그림·크래시 기록
  - `.bms` 파일 연결 ProgId `MuseDash2Bms.Chart` (원본: `MuseDashBms.Chart`) — `OpenWithProgids` 에 등록하며 기존 기본값을 덮어쓰지 않음
  - exe 이름 `muse dash 2 bms editer 1/2.exe`, 창 제목 `… - muse dash 2 bms editer (1. 개인용)`
  - 단일 인스턴스 뮤텍스·파이프 이름 앞부분 `MuseDash2BmsEditer` (원본: `MuseDashBmsEditer`) — 같으면 뮤즈 대시 1 에디터가 떠 있을 때 이 에디터를 켜도 창이 안 뜨고 차트가 뮤즈 대시 1 에디터로 넘어갑니다.
  - 원본 코드가 쓰는 `CrashLog.AppDataFolderName` 은 `AppIdentity.DataFolderName` 을 가리키게 해 두었습니다. upstream 을 받을 때 **새로 생긴 이름 상수(폴더·뮤텍스·파이프·ProgId·레지스트리 키)가 원본 값을 박고 있지 않은지** 꼭 확인하십시오.
* **일부러 그대로 둔 것**: 프로젝트 폴더·`.csproj`·`.slnx` 이름(`muse dash bms editer`)과 C# 네임스페이스(`bms_editer`). 바꾸면 `upstream` 을 받아올 때마다 모든 파일이 이름 바꾸기 충돌을 냅니다.
* **아직 원본 그대로인 것**: `docs/` 의 뮤즈 대시 1 설명, `Profiles/*.json` 의 게임 규칙. (앱 아이콘과 `README.md` 는 뮤즈 대시 2 전용으로 갱신됨 — 골드 `1` 개인용 / 블루 `2` 릴리즈용 뱃지 규칙 유지)
* `note_icons/`(게임 추출 스프라이트)는 git 에서 제외라 복제로는 따라오지 않습니다. 뮤즈 대시 1 그림이므로 뮤즈 대시 2 그림을 따로 뽑아 넣어야 합니다.

---

## 1. 대상 게임 사양 및 환경 고정

> [!WARNING]
> **뮤즈 대시 2 사양은 아직 확인 전입니다.** 아래는 원본(뮤즈 대시 1) 기준 값입니다. 2026-11-15 현재 이 PC 에 뮤즈 대시 2 설치본이 없고 공개된 차트 포맷 자료도 찾지 못했습니다. 게임을 확보하면 Steam Build ID·고정 방법, Unity 버전·백엔드(Mono/Il2Cpp)·디컴파일 경로, 차트 포맷(채널·노트 종류 표기·홀드 짝 규칙)을 **게임 코드에서 확인해** 이 절을 고치십시오. `GameProfile` 원칙대로 추측으로 채우지 않습니다.

* **대상 게임**: *Muse Dash* (Steam PC / Mobile 포맷 호환)
* **Unity 버전 & 런타임 백엔드**: Unity 2021+ 기반, **Il2Cpp 백엔드**
* **차트 포맷**: `.bms` (BMS 2채널 지상 `13` / 공중 `14` 변형 포맷)
* **런타임 아키텍처**: 
  - 에디터 본체: .NET 10.0, Avalonia UI 12.0.5, SkiaSharp 기반 독립 데스크톱 애플리케이션 (Windows x64)
  - 인게임 연동: BMS 차트 및 BGM/BGA 주입 방식 (MelonLoader 모드 기반 로딩 대상)

---

## 2. 프로젝트 및 아키텍처 구조

```
muse dash bms editer/
├── Assets/                     # 앱 아이콘 (icon_personal.ico, icon_release.ico 등)
├── Models/                     # BMS 차트 데이터 모델 (BmsChart, BmsNote, BmsHeader, HoldModels 등)
├── Services/                   # 핵심 도메인 로직
│   ├── BmsParser.cs / BmsWriter.cs  # 원본 보존형 BMS 파서/라이터 (인코딩 자동 보존)
│   ├── ChartTimeline.cs        # 타임라인 계산 (time = tick * 240 / bpm)
│   ├── NoteIcons.cs            # UID(6자리) 기반 스프라이트 렌더링 및 스마트 폴더 탐색
│   ├── NoteIconImporter.cs     # Spine Support Tool 렌더링 에셋 가져오기
│   ├── Downmix/                # 건반 BMS -> 뮤즈 대시 2레인 자동 변환 엔진
│   └── Holds/                  # 홀드/샌드백 짝 검사 및 자동 연결
├── ViewModels/                 # MVVM ViewModel 계층 (CommunityToolkit.Mvvm)
├── Views/                      # Avalonia 뷰 및 커스텀 렌더 컨트롤 (NoteGridControl 등)
├── note_icons/                 # (로컬 전용) 게임 추출 스프라이트 에셋 (Git 제외)
└── Properties/PublishProfiles/ # 배포 프로필 (release.pubxml, personal.pubxml)
```

---

## 3. 핵심 설계 의도 & Rationale (우회 및 구현 이유)

> 원문 전체는 [docs/handover/rationale.md](docs/handover/rationale.md)로 옮겼습니다 (2026-12-01, 무손실 분리).

---

## 4. 커스텀 에셋 주입 파이프라인 & UID 규칙

* **UID 규칙**: 파일명 앞 6자리 `zzxxyy`
  - `zz`: 씬 번호 (01~12, 00=공통/오브젝트)
  - `xx`: 노트 종류 (01=보스, 02=하트, 03=음표, 04=씬전환, 05=복선, 15=해머 등)
  - `yy`: 모션 및 방향/속도
* **탐색 우선순위 ([`NoteIcons.cs`](file:///h:/source/repos/muse%20dash%202%20bms%20editer/muse%20dash%20bms%20editer/Services/NoteIcons.cs))**:
  1. 사용자 폴더 (`%LOCALAPPDATA%\muse dash 2 bms editer\note_icons`)
  2. exe 인접 `note_icons/` 폴더 (`AppContext.BaseDirectory/note_icons`)
  3. 현재 작업 디렉터리 (`Directory.GetCurrentDirectory()/note_icons`)
  4. 상위 디렉터리 개발 경로 폴백 (`muse dash bms editer/note_icons`)
  5. 어셈블리 내장 리소스 (`note_icons/{uid}.png`, `EmbedNoteIcons=true` 시)

---

## 5. 시도했다가 실패한 것들 (Dead Ends / 주의사항)

> 원문 전체는 [docs/handover/dead-ends.md](docs/handover/dead-ends.md)로 옮겼습니다 (2026-12-01, 무손실 분리).

---

## 6. 빌드 & 패키징 스크립트 가이드

| 스크립트 | 대상 파일 | 설명 |
| :--- | :--- | :--- |
| **[`build_personal.bat`](file:///h:/source/repos/muse%20dash%202%20bms%20editer/build_personal.bat)** | [`publish/personal/muse dash 2 bms editer 1.exe`](file:///h:/source/repos/muse%20dash%202%20bms%20editer/publish/personal/muse%20dash%202%20bms%20editer%201.exe) | **[1번: 개인용]** 골드 아이콘 + 에셋 100% 내장 단일 exe 패키징 |
| **[`build_release.bat`](file:///h:/source/repos/muse%20dash%202%20bms%20editer/build_release.bat)** | [`publish/release/muse dash 2 bms editer 2.exe`](file:///h:/source/repos/muse%20dash%202%20bms%20editer/publish/release/muse%20dash%202%20bms%20editer%202.exe) | **[2번: 릴리즈용]** 블루 아이콘 + 외부 `note_icons` 폴더 세트 패키징 |
| **[`build_publish.bat`](file:///h:/source/repos/muse%20dash%202%20bms%20editer/build_publish.bat)** | 둘 다 | 기존 산출물 삭제 후 1번과 2번을 순차적으로 클린 패키징 |
| **[`run_personal.bat`](file:///h:/source/repos/muse%20dash%202%20bms%20editer/run_personal.bat)** | 실행 | 1번 개인용 exe를 바로 실행 (없으면 자동 빌드 후 실행) |

---

## 7. 검증 현황 & 문서 점검 체크리스트

> 원문 전체는 [docs/handover/verification-checklist.md](docs/handover/verification-checklist.md)로 옮겼습니다 (2026-12-01, 무손실 분리).

---

## 주제별 상세 문서 (`docs/handover/`)

> 아래 문서는 매 세션 자동 로드되지 않습니다. 해당 작업을 하기 전에 직접 읽으세요.

| 문서 | 내용 | 언제 읽는가 |
|---|---|---|
| [rationale.md](docs/handover/rationale.md) | 핵심 설계 의도 & Rationale | 우회·구현 방식의 이유를 알아야 할 때, 기존 동작을 바꾸기 전 |
| [dead-ends.md](docs/handover/dead-ends.md) | 시도했다가 실패한 것들 (Dead Ends) | 새 접근을 시도하기 전 (중복 삽질 방지) — **수정 전 반드시 확인** |
| [verification-checklist.md](docs/handover/verification-checklist.md) | 검증 현황 & 문서 점검 체크리스트 | 릴리스 전 검증 상태·문서 점검 항목을 볼 때 |
