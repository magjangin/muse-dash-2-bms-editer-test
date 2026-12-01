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

1. **배포 바이너리 번호 및 아이콘 차별화**:
   - 사용자가 실행 시 헷갈리지 않도록 개인용은 **`1`번 (골드 아이콘, 에셋 100% 내장 단일 exe)**, 릴리즈용은 **`2`번 (블루 아이콘, 에셋 폴더 분리형 exe)**으로 파일명과 아이콘, 창 제목을 완전히 분리했습니다.
2. **원자적 저장 및 인코딩 자동 보존**:
   - Shift_JIS(CP932), CP949, UTF-8(BOM 유무)를 감지하여 원본 인코딩 그대로 저장합니다.
   - 임시 파일(`.tmp`)에 완전히 작성한 후 교체하는 원자적 교체 및 `.bak` 백업 방식을 적용하여 크래시 발생 시 차트 파일 유실을 방지합니다.
3. **타임라인 수식 표준**:
   - 틱(tick) 기반 시간 변환 공식 `time = tick * 240 / bpm`을 [`ChartTimeline.cs`](file:///h:/source/repos/muse%20dash%202%20bms%20editer/muse%20dash%20bms%20editer/Services/ChartTimeline.cs) 한곳에서 통합 관리하여 변속 구간 및 변박 마디에서도 격자와 재생 위치가 1ms 단위로 일치합니다.

4. **타임라인 렌더링 (재생 중 프레임 유지의 핵심)**:
   - 커서·격자 맞춤 번쩍임·드래그 사각형은 [`TimelineControlBase`](muse%20dash%20bms%20editer/Views/Controls/TimelineControlBase.cs) 의 **겹 컨트롤(`OverlayLayer`)** 이 따로 그립니다. 재생 중에 격자·파형을 다시 기록하지 않기 위해서입니다 (`RenderOverlay` 를 재정의).
   - 노트 그리기 루프 안에서는 StyledProperty(`IsHorizontalView`, `DurationSeconds`, `Timeline` 등)를 읽지 않습니다. `NoteGridControl` 은 렌더·클릭 한 번마다 `CaptureAxis()`/`CaptureNoteStyle()` 로 값을 한 번만 읽어 `TimelineAxis`·`NoteStyle` 에 담아 씁니다. `GetValue` 는 노트 수천 개 × 여러 번이면 프레임에 그대로 드러납니다.
   - 격자·파형은 `BeginTimelineRender()` 가 돌려준 구간만 그립니다. 뷰포트를 모르면(비트맵으로 뜰 때, ScrollViewer 밖) 전체를 그려 결과가 달라지지 않습니다.
   - 실측(180초 · 2,688노트 · 헤드리스 Debug): 커서가 화면에 있을 때 프레임 **31~34ms → 약 1.2ms**, 스크롤 약 9.5ms → 약 5.5ms.
5. **재생 경로에서 UI 스레드를 막지 않기**:
   - `KeySoundPlayer.Play` 는 재생 타이머 안에서 불리므로 디스크를 건드리면 안 됩니다. 캐시에 없으면 백그라운드로 넘기고, 없는 파일은 2초 동안 다시 보지 않습니다.
   - OGG 파형 계산과 노트 그림 읽기도 백그라운드입니다. 노트 그림은 준비되는 대로 교체되므로 잠깐 단색으로 보일 수 있습니다(정상).

6. **자동 저장·복구** ([`AutoSaveStore`](muse%20dash%20bms%20editer/Services/AutoSaveStore.cs), `MainWindowViewModel.AutoSave.cs`):
   - 사용자 데이터는 전부 `%LocalAppData%\muse dash 2 bms editer\` 아래입니다: `autosave\<세션>\`(60초마다, 최근 5벌), `backups\<차트-해시>\`(저장 전 내용 10세대 + `original.bms`), `settings.json`, `logs\`.
   - **자동 저장 내용은 원본 차트 경로를 기준으로 만듭니다.** `BmsWriter` 가 저장 경로 기준으로 키음 상대 경로를 계산하므로, 자동 저장 폴더를 기준으로 쓰면 복구했을 때 키음이 전부 끊깁니다. 읽을 때도 `BmsParser.Parse(파일, 기준 폴더)` 로 같은 기준을 줍니다.
   - 정상 저장·"저장 안 함"이면 지웁니다. **다음 실행에 남아 있는 것은 곧 비정상 종료의 증거**입니다. 다른 창이 쓰는 폴더는 `session.lock` 으로 가립니다(프로세스가 죽으면 OS 가 풀어 줌).
   - `MainWindow.EnableDesktopServices()` 는 **실제 앱 시작(`App`)에서만** 부릅니다. 헤드리스 창 테스트가 사용자의 설정·자동 저장을 건드리면 안 됩니다. 같은 이유로 `AutoSave` 의 기본값은 null 입니다.

7. **줄바꿈 보존**: 파서가 첫 `\n` 앞의 `\r` 유무로 원본 줄바꿈을 감지해 `BmsChart.NewLine` 에 담고, `BmsWriter` 가 그대로 되돌려 씁니다. 저장만 해도 LF 파일이 CRLF 로 바뀌어 diff 가 전부 달라지는 일을 막습니다.
8. **단일 인스턴스 & 마디 상한**: 탐색기에서 차트를 더블클릭해도 창이 새로 뜨지 않고 이미 떠 있는 창으로 경로가 넘어갑니다(`Program.cs` 의 뮤텍스+파이프). 마디 번호는 `BmsParser.MaxMeasureNumber`(9999) 를 넘으면 노트로 읽지 않고 보존줄로 넘겨, 줄 하나 때문에 파일 전체를 못 여는 일을 막습니다. 단일 인스턴스로 넘어온 경로는 **이미 작업 중인 창**이 받으므로 `OpenChartPathAsync` 로 열어 저장 확인을 거치고, 차트 확장자(.bms/.bme/.bml)가 아니면 무시합니다(실행 직후 인자 열기만 확인 없이 `OpenExternalFileAsync`).
   - (이 포크에서 보강) 파이프 이름에 **로그인 세션 번호**를 붙입니다. 뮤텍스는 `Local\` 이라 세션마다 따로인데 파이프는 PC 전체 이름이라, 다른 계정이 먼저 띄우면 이쪽 서버가 만들어지지 않고 예외 루프가 CPU 한 코어를 먹었습니다. 오류 시에는 500ms 쉬었다 다시 엽니다.
   - 창이 구독하기 전에 넘어온 경로는 `App.TakePendingExternalOpen()` 에 맡겨 두고, 시작(복구 질문·실행 인자 열기)이 끝나기 전이나 다른 외부 열기 처리 중에 온 경로는 마지막 하나만 미뤄 두었다가 엽니다. 예전에는 버려지거나 복구 질문과 저장 확인 창이 겹쳤습니다.

9. **업데이트 내성 — 끊긴 파일 연결 자동 복구** ([`FileAssociation.RepairIfStale`](muse%20dash%20bms%20editer/Services/FileAssociation.cs)):
   - 탐색기 연결은 등록 당시 exe 경로를 그대로 적습니다. 새 버전을 다른 폴더에 풀거나 exe 이름이 바뀌면 더블클릭이 조용히 실패합니다.
   - 시작할 때(`EnableDesktopServices`, 백그라운드) **등록된 exe 가 디스크에서 사라졌을 때만** 지금 exe 로 다시 적고 `SHCNE_ASSOCCHANGED` 로 탐색기에 알립니다. 등록이 없거나 옛 exe 가 남아 있으면(1번·2번 같이 쓰기) **건드리지 않습니다** — 연결은 사용자의 선택입니다. `dotnet.exe`·`testhost` 로 뜬 경우도 제외합니다.
10. **되돌리기 메모리 예산** ([`EditHistory`](muse%20dash%20bms%20editer/Services/EditHistory.cs)):
   - 칸마다 노트를 통째 복제하므로 칸 수(100)만으로는 큰 차트(1만 노트↑, 건반 BMS 다운믹스)에서 수십~100MB 가 묶였습니다. 칸들의 노트 수 합을 `MaxTotalNotes`(60만)로 묶고, 그래도 최소 `MinDepth`(10)칸은 남깁니다.
11. **재생 키음 몰아 울림 및 오디오 위치 역행 방지** (`MainWindowViewModel.KeySoundWindow`):
   - 재생 타이머가 늦게 돌면(모달 창·큰 파일 열기로 UI 스레드가 막힘) 그 사이 노트가 한 프레임에 쏟아져 64보이스 상한을 채웠습니다. 최근 0.25초(`MaxKeySoundCatchUpSeconds`)만 울리고, 장치 위치가 뒤로 튀어도 기준(`_lastPlaybackPositionSeconds`)은 앞으로만 갑니다(중복 발음 방지).
12. **저장 분할 수 상한 넘침 방지** ([`BmsWriter.SplitByResolution`](muse%20dash%20bms%20editer/Services/BmsWriter.cs)):
   - 한 마디·레인 노트들의 분모 최소공배수가 1920 을 넘으면 예전에는 1920 으로 잘라 반올림했습니다(7분할 줄 + 1/384 노트 → LCM 2688 → 노트가 저장마다 밀림). 이제 상한 안에 드는 노트끼리 한 줄로 묶고 나머지는 같은 마디·채널의 다음 줄로 씁니다. 보통 차트는 묶음이 하나라 출력이 예전과 같습니다.
13. **장애·버전 오가기 내성 및 임시 파일 청소**:
   - **설정 앞뒤 호환**: `AppSettings.UnknownFields`(`[JsonExtensionData]`)가 이 버전이 모르는 칸을 그대로 들고 있다가 다시 씁니다. `SchemaVersion` 은 `Math.Max` 로 낮추지 않습니다.
   - **키음 디코딩 실패 재시도**: 잠긴 WAV 디코딩 실패를 영구 캐시하지 않고 2초 뒤 재시도(`KeySoundPlayer.GetOrLoad`).
   - **임시 파일 안전 청소**: `SafeFileWriter.CleanStaleTempFiles` 는 `<차트파일명>.<32자리 hex>.tmp` 형식과 정확히 맞고 1시간 넘은 것만 청소, 설정 임시 파일은 1일 지난 것만 정리.
   - **자동 저장 meta 유실 복구**: `meta.json`이 깨져도 차트가 있으면 `FallbackMeta`로 제목 없음 복구, 차트 없는 빈 폴더는 1일 뒤 정리.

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

* ❌ **Single-File exe를 파일 시스템에서 임의로 이름 바꾸기(Move-Item)**:
  - `.NET Single-File` 환경에서 파일명을 사후 변경하면 HostFXR이 번들 매니페스트를 찾지 못해 `2147516562` (0x80008092) 크래시 발생.
  - 해결: 빌드 프로필(`personal.pubxml`, `release.pubxml`)에 `<AssemblyName>`을 각각 `muse dash 2 bms editer 1`, `muse dash 2 bms editer 2`로 지정하여 .NET SDK가 처음부터 일치된 매니페스트로 빌드하도록 구성.
* ❌ **기존 산출물 덮어쓰기 빌드**:
  - `PublishSingleFile` 환경에서 기존 exe가 남아있는 상태로 덮어쓰기 빌드를 진행할 경우 구버전 매니페스트 캐시나 임베딩 충돌이 발생할 수 있음. 퍼블리싱 전 반드시 기존 파일 삭제 후 재패키징 필요.

* ❌ **재생 커서를 격자와 같은 컨트롤에 그리기**:
  - 커서가 움직일 때마다 곡 전체의 격자선·노트·파형이 다시 기록되어 프레임이 그대로 떨어졌습니다. `PlaybackPositionSeconds` 를 `AffectsRender` 에 다시 넣지 마십시오.
* ⚠️ **뷰포트 컬링의 함정 세 가지** (예전 컬링이 "불안정"하다고 되돌려진 적이 있습니다):
  - `EffectiveViewportChanged` 는 값이 **바뀔 때만** 옵니다. 첫 레이아웃에서는 안 올 수 있어 첫 렌더는 `EstimateViewport()` 로 직접 구합니다.
  - 스크롤하면 컨트롤의 `Bounds` 가 바뀌어 Avalonia 가 다시 그립니다. 그러니 뷰포트 여유분(`Overscan`)을 크게 잡아도 스크롤 비용만 늘어납니다.
  - **배경 사각형은 자르면 안 됩니다.** Avalonia 는 그린 자리만 클릭을 받습니다. 배경까지 자르면 아직 안 그린 구간이 클릭되지 않습니다.
* ❌ **`avares://` 경로에 어셈블리 이름 박기**:
  - 배포 프로필의 `<AssemblyName>` 이 `muse dash 2 bms editer 1` / `2` 라 고정 이름으로는 배포본에서만 그림을 못 찾았고, `try/catch` 에 묻혀 조용히 기본 아이콘이 떴습니다. `Assembly.GetName().Name` 을 쓰십시오.

* ❌ **파형 위에 온셋(어택) 세로선 그리기** (`6c1276f` 에서 제거):
  - 소리는 격자에 맞는데 선은 어긋나 보이는 곡(With 164 BPM)에서 오히려 판단을 흐렸습니다. 다시 그리지 마십시오. 온셋은 ⚡ 오프셋 자동 맞춤(`TryDetectAudioOffsetMs`)의 재료로만 남아 있습니다.
  - 대신 [`GridFitAdvisor`](muse%20dash%20bms%20editer/Services/GridFitAdvisor.cs) 가 "파형으로 맞춰도 되나 / 소리로 들어야 하나"만 안내합니다. 사용자가 **숫자(몇 ms 어긋남)는 원하지 않았습니다.**
* ❌ **노트 그림 구석에 속도(1~3) 색 동그라미 깔기** (`e2e4e3c` 에서 추가, 이후 제거):
  - 방향 삼각형 밑에 초록·파랑·빨강 동그라미를 깔았더니 삼각형의 위/아래가 한눈에 안 읽히고 게임 그림도 가렸습니다. 오른쪽으로 밀고 키워 봐도 사용자가 "혼동이 온다"며 삼각형만 있는 쪽을 골랐습니다. 다시 넣지 마십시오. `NoteIcon.Speed` 값은 남아 있지만 기본으로는 격자에 그리지 않습니다. v0.1.5 부터는 사용자가 켜는 **노트 속도 표시**(`ShowNoteSpeed`, 기본 꺼짐) 옵션으로만 그림 **왼쪽 위**에 숫자 배지를 따로 그립니다 — 방향 삼각형 밑에 깔지 마십시오.
* ❌ **격자 판정을 "격자 ±15ms 안에 드는 어택 비율"로 하기**:
  - 루바토·스윙·셋잇단처럼 원래 16분 격자 밖 소리가 많은 곡(your reality 0.23, 아기상어 0.20)까지 "소리로 들으세요"로 걸렀습니다. 지금은 "8마디 구간이 같은 쪽으로 25ms 이상 3구간 연속 밀림"을 봅니다. 보정 근거(11곡)는 `GridFitAdvisor.cs` 머리 주석에 있습니다.
* ⚠️ **자동 BPM 의 iBMSC 값은 일부러 원본 그대로입니다**:
  - [`IbmscBpmDetector`](muse%20dash%20bms%20editer/Services/IbmscBpmDetector.cs) 는 iBMSC 와 같은 숫자를 보려고 옮긴 것이라, cos 만 쓰는 점수 식·저음 필터의 채널 오해까지 그대로 둡니다. "고치면" 비교 기준이 사라집니다. 소수점은 [`PreciseBpmDetector`](muse%20dash%20bms%20editer/Services/PreciseBpmDetector.cs) 몫입니다.

* ❌ **테스트가 실제 사용자 폴더에 쓰기**:
  - `NoteIconImporter.Import` 가 대상과 상관없이 `%LocalAppData%\muse dash 2 bms editer\note_icon_source.txt` 에 "마지막으로 가져온 폴더"를 적어서, `dotnet test` 를 돌릴 때마다 사용자의 기록이 곧 지워질 임시 경로로 덮어써졌습니다. 지금은 대상이 `UserFolder` 일 때만 적습니다. 새 테스트가 사용자 데이터 폴더를 건드리지 않는지 확인하십시오(원본 뮤즈 대시 1 에디터에도 같은 문제가 있음).
* ❌ **1번/2번을 그림 리소스 유무로만 가르기**:
  - `note_icons` 가 없는 PC 에서 1번 프로필로 빌드하면 exe 아이콘은 골드 1인데 창 제목·창 아이콘은 "2. 릴리즈용"으로 떴습니다. 지금은 `EmbedNoteIcons=true` 일 때 csproj 가 `AssemblyMetadata("BmsEditerEdition", "personal")` 를 넣고 `MainWindowViewModel.DetectPersonalEdition` 이 그것을 먼저 봅니다(표식 없는 빌드만 리소스로 판정).

* ❌ **XAML 에 `NumericUpDown` 을 그대로 쓰기**:
  - Avalonia 12.0.5 의 자동화 연결이 `decimal` 을 UIA 로 못 넘겨, 화면 낭독기·접근성 도구가 붙어 있으면 값이 바뀔 때 예외가 납니다(차트를 여는 도중 문서가 반쯤만 들어옴). 평소에는 안 보입니다. [`NumberBox`](muse%20dash%20bms%20editer/Views/Controls/NumberBox.cs) 를 쓰십시오.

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

* **현재 버전**: v0.2.8 (`.csproj` 의 `Version`, 원본 뮤즈 대시 1 에디터는 v0.2.2). **테스트 551개 전부 통과** (2026-12-01, `dotnet test "muse dash bms editer.slnx"`). 원본은 `upstream/main` v0.2.1 코드 패치(`ce4c383`, `770cd7f`)까지 통합 및 포크 사양 유지.
  - **v0.2.8 주요 보강**:
    - **오디오 디코더 & 키음 믹서 하드닝**: `OggDecoder` 512MB 버퍼 상한(`MaxPcmBytes`) 및 `long` 산술로 손상된 OGG 헤더의 OOM/`int` 오버플로 차단·`0` 이하 샘플레이트 예외·비유한(`NaN`) 샘플 `0f` 클램핑, `KeySoundPlayer` 동시 보이스 64개 상한(`MaxActiveVoices`) 실제 적용·`Volume` NaN 가드·`Interlocked` 1회성 `Dispose()` 및 2초 워커 종료 타임아웃으로 이중 해제/행 차단.
    - **비동기 Dispose 경합·`async void`·스크럽 안전성**: `MainWindowViewModel.Dispose` 시 `_oggLoadGeneration++`·`IsLoadingOgg = false` 즉시 정리 및 `LoadOggAsync`/`ReloadNoteIcons`/`RefreshNoteIcons` 진입·완료 `_disposed` 가드와 예외 격리, `WavPaletteWindow.OnAddWavClick` `try/catch` + `CrashLog.Write` 예외 격리.
    - **수치 오버플로·Null 안전성**: `MainWindowViewModel.Playback`(`ScrubPreview`/`ScrubCommit`/`PlayFrom`/`UpdatePlaybackPosition`/`StopPlayback`) NaN/비유한 가드, `MainWindowViewModel.Editing` `CopyNotesByMeasureOffset` `long` 덧셈 오버플로 차단·`ToSlotKey`/`RequestScrollToSelection`/`RemoveNote` NaN 방어, `ChartTimeline` `SpanSeconds`/`SecondsAt`/`MeasurePositionAt` 극단 BPM·마디길이 오버플로 방어, `WavSearch` Null/초대형 숫자 `TryParse` 안전 파싱, `BmsWriter` 빈 출력 경로·Null `WavKey` 방어.
    - **AuditV028Tests(9개) 포함 총 551개 단위 테스트 100% 통과**.
  - **v0.2.7 주요 보강**:
    - **격자선 무한 루프 & 레이아웃 NaN 크래시 차단**: `ChartTimeline.MaxMeasure`를 공개 상수로 통합하고 `TimelineControlBase.EnumerateGridLines`에서 `MaxMeasure` 도달로 `seconds`가 전진하지 않을 때 즉시 종료(`seconds <= previousSeconds`)·`firstIndex` 오버플로 클램핑 적용. `ComputeTimelineLength`·`AudioRatio`·`DrawGridSyncFlash`의 NaN/음수 크기 가드 추가.
    - **뷰모델 수치·선택 경합·마디 상한 안전성**: `MainWindowViewModel.TryDetectAudioOffsetMs` 초저속/무한 BPM UI 프리징 차단(`step <= 1e-6 || step > 10.0`), `GetAudioMeasureCount` `MaxMeasureNumber` 상한 클램핑, `PlaybackCursorRatio` NaN 가드. `RemoveWavAsync` 확인창 대기 중 선택이 바뀌어도 원래 삭제 대상의 `WavTable`/`WavList` 동기 제거, `PlaceNote` 마디(0~9999)/위치(`[0, 1)`) 범위 가드, `MainWindowViewModel.Scenes.FormatSceneNumber` 안전 파싱.
    - **홀드 분류·컨트롤패널·앱 수명주기 예외 격리**: `HoldRoleClassifier.FileNameWithoutExtension` 불법 경로 문자(`\0` 등) 폴백 처리, `NoteStatsViewModel.Refresh`·`ControlPanelViewModel.ApplyWavFilter` `try/finally`로 `_isRefreshing` 고착 방지, `App` 시작/오류 대화상자 예외 격리 및 `Closed` 시 `EmergencySave` 정적 참조 해제.
    - **AuditV027Tests(8개) 포함 총 542개 단위 테스트 100% 통과**.
  - **v0.2.6 주요 보강**:
    - **오디오 수명주기 & 경합 해결**: `MainWindowViewModel.ClearAudio()` 신설로 `_oggLoadGeneration` 무효화 및 앞 곡 파형·음원 상태 완전 초기화. `NewFileAsync`, `LoadFolderAudioAndVideoAsync`(OGG 없는 차트 열기 시 앞 곡 잔류 U-7 해결), `OpenCompanionMediaAsync`(OGG 없는 차트 다운믹스 시) 일관 적용.
    - **다운믹스·히스토리 대소문자 일관성**: `MainWindowViewModel.Downmix`와 `MainWindowViewModel.History.TakeSnapshot`의 임시 `WavTable` 사전에 `StringComparer.OrdinalIgnoreCase` 적용, `Path.GetDirectoryName(...) ?? ""` null 가드 추가.
    - **UI 재진입·포인터 캡처·스트림·`async void` 예외 격리**: `MainWindow` 아이콘 로드 `using` 스트림 해제, `OnWindowClosing` 중복 확인창 `_isClosingPromptOpen` 가드, `NoteGridControl`·`OggWaveformControl`·`EditorSurface`의 `PointerCaptureLost` 시 드래그/스크럽 고착 해제, `NoteGridControl` 0픽셀/0폭 나누기 가드, `MainWindow.Files`·`MainWindow.Tools`·`MainWindow` 모든 `async void` 핸들러 예외 `CrashLog` 격리.
    - **서비스 경계 안전성**: `NoteIconImage`/`NoteIconPixels.Clean` 버퍼 크기·치수 가드, `WavKey.Format` 0폭·음수 방어, `SceneWavResolver.ResolveToggle` `int.TryParse` 안전 파싱, `BmsParser.BuildFileNameIndex` 루트 열거 예외 격리.
    - **AuditV026Tests(7개) 포함 총 534개 단위 테스트 100% 통과**.
  - **v0.2.5 주요 보강**:
    - **업스트림 v0.2.0·v0.2.1 통합**:
      - 키음 믹서 Fast Path(`KeySoundPlayer.MixOneBuffer` gain 0 스킵 / gain 256 시프트 생략), 대량 컬렉션 사전 할당(`BulkObservableCollection.EnsureCapacity`), 정수 마디 우선 정렬(`MainWindowViewModel.Editing.GetSortedNotes`), `BmsWriter.Lcm`/`Gcd` 음수·0 가드, `PreciseBpmDetector.Magnitude` 회전자 정규화 0 나누기 가드.
      - `BmsChart.BpmTable`/`WavTable` 대소문자 무시(`StringComparer.OrdinalIgnoreCase`) 적용.
    - **심층 감사 결함 7종 전면 보강**:
      - 스레드·오버플로 안전성: `ChartTimeline`에 `_gate` 락 도입(단일 템포 O(1) Fast Path는 무잠금 유지) 및 `Math.Floor` → `int` 캐스팅 오버플로 차단.
      - 오디오 재생 경합·오프셋 방어: `OggAudioPlayer`에 `_gate` 락 도입(타이머와 `Stop`/`Dispose` 간 `GCHandle` 경합 차단), 0채널·NaN 속도 가드 및 `long` 기반 바이트 오프셋 계산.
      - 파형·격자 분석 안전성: `OggPeakLoader` 잘린 PCM16 프레임 클램핑 및 NaN `Duration`/`GetBucketRange` 방어, `GridFitAdvisor.Measure` NaN/무한대 어택 필터링.
      - 폴더·단일 인스턴스·임포터·UI 안정화: `FolderMedia.FindBestFile` 권한/경로 예외 방어, `Program` 단일 인스턴스 파이프 분할 읽기 루프 및 인자 경로 예외 방어, `NoteIconImporter` 접근 불가 폴더 건너뛰기 및 ReadOnly 해제+재시도 복사(`CopyWithRetry`), `VideoPreviewControl` WebView2 COM 예외 격리, `MainWindow.Desktop`·`AutoSave` `async void` 핸들러 예외 격리 및 중복 셸 알림 제거.
    - **AuditV025Tests(10개) 포함 총 527개 단위 테스트 100% 통과**.
  - **v0.2.4 주요 보강**: 
    - **심층 추론 감사 9대 취약점 전면 보강**:
      - 오디오 디코딩/BPM 분석 안전성: `WavDecoder` 채널 0 및 샘플 레이트 0 시 0 나누기 방어, `IbmscBpmDetector` 비정상 채널 시 `DivideByZeroException` 방어, `PreciseBpmDetector`에서 손상된 오디오 스트림 프레임 길이 불일치로 인한 `IndexOutOfRangeException` 원천 차단.
      - 키사운드 오디오 디바이스 자동 복구: `KeySoundPlayer`에서 이어폰 탈착(Hotplug) 및 시스템 절전/복귀 시 `WaveOutWrite` 오류를 감지하여 자동으로 핸들을 리셋 및 재연결.
      - 건반 BMS 다운믹스 복원력: `DownmixEngine`에서 표준 매핑 외 미지의 채널 번호가 유입되어도 `KeyNotFoundException` 없이 `Alternating` 레인으로 안전 자동 폴백.
      - 건반 차트 무결성 가드: `KeyboardChartReader`에서 비정상 `Infinity` BPM 방어 및 `BmsParser.MaxMeasureNumber`(9999) 초과 악의적 마디 라인 스킵.
      - 차트 작성 안정성: `BmsWriter`에서 `double.IsFinite(Position)` 및 `Math.Clamp(0.0, 1.0)` 검증으로 비정상 슬롯 배치 방지.
      - 검색 창 크래시 방어: `NoteSearchViewModel` 씬 번호 파싱 시 비정상 텍스트에 대한 `int.TryParse` 안전 파싱.
      - 홀드 짝 계산 성능/일관성: `HoldPairingEngine`에서 부동소수점 덧셈 비교 대신 정수 마디 우선 비교 정렬 적용으로 일관된 짝짓기 보장.
      - 포맷 텍스트 캐시 상한: `NoteGridControl` 레인 헤더 텍스트 캐시 최대 100개 상한 관리로 메모리 누수 방지.
    - **AuditV020Tests(7개) 포함 총 517개 단위 테스트 100% 통과**.
  - `build_publish.ps1` 로 1번·2번 패키징 검증 완료.
  ⚠️ 이 PC 에는 아직 뮤즈 대시 2 `note_icons` 가 없어 **1번도 그림 없이** 빌드됩니다(스크립트가 노란 경고를 띄움). 1번 규칙(에셋 100% 내장)은 그림을 넣은 뒤 다시 빌드해야 충족됩니다.
  일부 "실제 차트" 테스트는 개발 PC 의 게임 폴더를 읽고, 없으면 통과로 끝납니다.
* **문서를 고칠 때 같이 볼 곳**: 새 서비스/뷰모델을 추가하면 [`docs/architecture/code_explanation.md`](docs/architecture/code_explanation.md) 의 표와 테스트 묶음 표,
  버전·테스트 수가 바뀌면 `docs/issues/known_issues.md` 머리말과 이 절을 함께 갱신하십시오 (이전에 224개로 굳어 있던 적이 있습니다).
* **점검 요청의 범위**: "문서/코드를 봐 달라"는 요청은 문서를 코드에 맞추는 일입니다. 찾은 버그는 `docs/issues/` 에 적기만 하고, 코드 수정은 먼저 확인받으십시오.
