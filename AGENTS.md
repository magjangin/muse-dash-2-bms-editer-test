# Muse Dash 2 BMS Editor — Agent Guide

*Muse Dash 2* 대응 커스텀 BMS 차트 에디터(.NET 10.0 / Avalonia UI 12.2.2 / SkiaSharp, Windows x64, `v0.2.23` · 테스트 710개). `muse dash bms editer` (`upstream` `664f0c8`)의 2026-11-15 포크이며, 현재 대상 게임 사양은 MD1 기준(`Unity 2021+ Il2Cpp`, `.bms` 지상 `13`/공중 `14` 채널)으로 유지 중입니다.

## 상시 불변식 (Always-On Invariants)

1. **1·2번 패키징 분리 & 클린 빌드**:
   - **1번 개인용**(`publish/personal/muse dash 2 bms editer 1.exe`): `EmbedNoteIcons=true`, 골드 아이콘(`1`), 외부 `note_icons/` 금지, `.gitignore` 영구 제외.
   - **2번 릴리즈용**(`publish/release/muse dash 2 bms editer 2.exe`): `EmbedNoteIcons=false`, 블루 아이콘(`2`), 외부 `note_icons/` 필수.
   - 퍼블리싱 전 기존 산출물 삭제 필수. 빌드 후 exe 파일명 임의 변경(`Move-Item`) 절대 금지(`HostFXR 0x80008092` 크래시) — `<AssemblyName>`으로 고정.
2. **포크/Git 경계 (`AppIdentity` & `upstream`)**:
   - 사용자 데이터(`%LocalAppData%\muse dash 2 bms editer\`), ProgId(`MuseDash2Bms.Chart`), 뮤텍스/파이프(`MuseDash2BmsEditer`)는 [`AppIdentity.cs`](muse%20dash%20bms%20editer/Services/AppIdentity.cs)에 분리. `upstream` 머지 시 새 상수가 MD1 값을 하드코딩하지 않는지 확인.
   - 폴더·`.csproj`·`.slnx`(`muse dash bms editer`) 및 네임스페이스(`bms_editer`)는 머지 충돌 방지를 위해 유지.
   - 에이전트는 사용자 지시 전 커밋·푸시·머지·정리 금지(`upstream` 푸시 절대 금지).
3. **MD2 사양 미확인 원칙**: 2026-11-15 기준 PC에 MD2 설치본 부재. 추측으로 채우지 말고 실물 확보 후 게임 코드에서 Steam Build ID·Unity 백엔드·차트 채널/홀드 규칙을 확인해 갱신.
4. **핵심 코드/UI 불변식**:
   - 타임라인 수식은 [`ChartTimeline.cs`](muse%20dash%20bms%20editer/Services/ChartTimeline.cs)(`time = tick * 240 / bpm`), 재생 커서는 `OverlayLayer`에 분리 렌더(`PlaybackPositionSeconds`를 `AffectsRender`에 추가 금지).
   - XAML에 `NumericUpDown` 대신 [`NumberBox`](muse%20dash%20bms%20editer/Views/Controls/NumberBox.cs) 사용, `avares://` 경로는 `Assembly.GetName().Name` 사용.
   - 단위 테스트가 실제 `%LocalAppData%\muse dash 2 bms editer\`를 건드리지 않게 유지(`EnableDesktopServices()`는 `App`에서만 호출).
5. **점검 요청 범위**: "문서/코드 봐줘" 요청 시 문서만 갱신하고, 코드 버그는 `docs/issues/`에 기록한 뒤 수정 전 사용자 확인.

## 주요 빌드 · 테스트 · 배포 명령

* **단위 테스트**: `dotnet test "muse dash bms editer.slnx"` (710개, `SilentTestRun` 자동 무음 · 소리 확인 시 `BMSEDITER_TEST_SOUND=1`, 앱 직접 실행 시 에이전트/CI 환경 자동 무음·사람 실행 소리 출력, 강제 `BMSEDITER_MUTE=1`/`0`)
* **1번 개인용 빌드 / 실행**: `build_personal.bat` / `run_personal.bat`
* **2번 릴리즈용 빌드**: `build_release.bat`
* **1·2번 전체 클린 패키징**: `build_publish.bat`

## 주제별 상세 문서 라우팅 (`docs/`)

> 아래 문서는 자동 로드되지 않으므로 해당 작업 전 직접 읽으세요.

| 작업 영역 | 문서 | 포함 내용 |
| :--- | :--- | :--- |
| 포크 · 게임 사양 · 구조 | [fork-and-architecture.md](docs/handover/fork-and-architecture.md) | `upstream`/`origin` 규칙, `AppIdentity` 분리 항목, MD2 미확인 경고 및 MD1 기준 사양, 디렉터리 구조 |
| 패키징 · 스크립트 · 에셋 | [packaging-and-assets.md](docs/handover/packaging-and-assets.md) | 1·2·3대 패키징 규칙 상세, `build_*.bat` 가이드, UID(`zzxxyy`) 및 [`NoteIcons.cs`](muse%20dash%20bms%20editer/Services/NoteIcons.cs) 5단계 탐색 |
| 설계 의도 · 우회 이유 | [rationale.md](docs/handover/rationale.md) | 저장/인코딩, `OverlayLayer` 최적화, 자동저장/단일인스턴스, 파일연결 복구, Undo 예산, 구간 반복 등 14개 Rationale |
| 실패 이력 · 주의사항 | [dead-ends.md](docs/handover/dead-ends.md) | 중복 삽질 방지용 Dead Ends (Single-File 리네임, 뷰포트 컬링 함정, 파형 온셋선/속도 동그라미 등) |
| 검증 · 감사 이력 · 체크 | [verification-checklist.md](docs/handover/verification-checklist.md) | `v0.2.4`~`v0.2.8` 감사 내역, 551개 테스트 현황, `build_publish.ps1` 검증 및 문서 갱신 규칙 |
| 전체 문서 허브 | [docs/README.md](docs/README.md) | 아키텍처, 게임별 모딩 가이드(`muse_dash.md` 등), 사양서, 계획서, 이슈 트래커 전체 인덱스 |

## 화면 모양 (2026-12-23)

- `Styles/Hwa.axaml`은 도구 31곳이 함께 쓰는 공통 모양이다(버튼·탭 크기, 카드, 순서 번호, 빈 목록 안내). **이 저장소에서만 고치지 말 것.** 이 도구에만 필요한 모양은 `App.axaml`이나 화면 파일에 둔다. 강조색과 바탕색은 `App.axaml`의 `FluentTheme.Palettes`에 있다.
- 빈 목록에는 다음에 할 일을 적는다(`StackPanel Classes="empty"`). 목록 항목 수 바인딩은 `IsVisible="{Binding !#목록이름.ItemCount}"`.
- 화면 확인은 Avalonia.Headless로 실제 앱을 창 없이 띄워 그림으로 뽑아서 했다(어두운 테마). 마우스로 직접 눌러 보는 실기는 하지 않았다.
- **UI 재진입·종료 레이스 가드 (2026-12-31):** `MainWindow.Files.cs`·`OnImportKeysoundsClick`에 `_isFileDialogOpen`, `OnWindowDrop`에 `_isHandlingDrop`, `OnWindowActivated`에 `_isClosed`/`_startupCompleted`/`_isClosingPromptOpen`/`_isFileDialogOpen`, `OnUserMessageRequested`에 `_isShowingMessageDialog`/`IsVisible`, `WavPaletteWindow.OnAddWavClick`에 `_isAddingWav` 가드를 추가하고 `Closed` 시 이벤트 해제 및 `VideoPreview.Dispose()`·`_initialVm.Dispose()`를 보강했습니다.
