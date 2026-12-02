# muse dash 2 bms editer — 포크 이력, 대상 사양 & 프로젝트 구조

> `AGENTS.md` 경량화에 따라 2026-12-02에 분리한 상세 문서입니다. 허브: [AGENTS.md](../../AGENTS.md)

## 0. 이 저장소는 뮤즈 대시 1 에디터의 포크입니다 (2026-11-15 분기)

* **원본**: `H:\source\repos\muse dash bms editer` (뮤즈 대시 1용). 이 저장소의 git 원격 이름은 **`upstream`** (`H:/local-repos/muse dash bms editer.git`)이며, 분기 시점은 `664f0c8` 입니다. 원본의 수정은 `git fetch upstream` → `git merge upstream/main` 으로 받아옵니다. **에이전트는 커밋·푸시·머지·정리(청소)를 사용자가 직접 시키기 전에는 절대 하지 않고, 먼저 권하지도 않습니다.** **`upstream` 으로 push 하지 마십시오** (원본 에디터 저장소입니다). 이 포크 전용 GitHub 저장소는 원격 **`origin`** = https://github.com/magjangin/muse-dash-2-bms-editer-test (공개) 입니다. 원본의 버전 태그(`v0.1.0`~`v0.1.5`, 뮤즈 대시 1 에디터 릴리스)는 `origin` 에 올리지 않았습니다.
* **원본과 갈라 둔 이름** — 두 에디터를 한 PC 에 같이 깔기 때문에, 같으면 서로 덮어씁니다. 값은 전부 [`Services/AppIdentity.cs`](../../muse%20dash%20bms%20editer/Services/AppIdentity.cs) 한곳에 모았습니다.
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
