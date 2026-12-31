# muse dash 2 bms editer — 검증 현황 & 문서 점검 체크리스트

> `AGENTS.md`에서 2026-12-01에 분리한 원문입니다 (내용 무손실, 상대 링크만 `../../` 기준으로 보정). 허브: [AGENTS.md](../../AGENTS.md)

## 7. 검증 현황 & 문서 점검 체크리스트

* **현재 버전**: v0.2.23 (`.csproj` 의 `Version`, 원본 뮤즈 대시 1 에디터는 v0.2.40). **테스트 710개 전부 통과** (2026-12-31, `dotnet test -c Release`). 원본은 `upstream/main` v0.2.1 코드 패치(`ce4c383`, `770cd7f`)까지 통합 및 포크 사양 유지.
  - **v0.2.11~v0.2.22 연속 감사 보강**:
    - `v0.2.22`: 홀드 이름 표가 게임 모드와 달라 다른 모드에서 온 건반 차트(`hold 시작.wav`·`홀드 끝.wav`)의 롱노트를 못 알아보던 것(DEFLATE·STARGAZER 프로파일). `requiredKeyword`는 `|`로 여러 낱말을 받는다. 프로파일 JSON의 아주 큰 자릿수에서 `Slice`가 예외를 내던 것(원본 `bms editer`에만 고쳐져 있었다)(두 편집기 같이 고침).
    - `v0.2.21`: 맥에서 옮긴 곡 폴더의 부속 파일(`._song.ogg`)을 진짜 음원·영상 대신 고르던 것 수정(`FolderMedia`, 두 편집기 같은 파일).
    - `v0.2.20`: 원본(1번) 편집기의 시험을 이 포크에 물려, 포크 뒤에 1번만 고쳐 둔 문제를 찾아 옮겼다.
      - 건반 BMS 를 가져온 뒤 Ctrl+S 를 누르면 원래 열어 둔 차트를 덮어쓰던 것(`ReplaceDocumentWithDownmix` 가 `CurrentFilePath` 를 비운다).
      - 조건 블록(`#IF`) 안의 `#WAV`·`#TITLE`·`#BPM` 이 저장할 때 블록 밖으로 옮겨져 갈래마다 다른 키음을 쓰는 차트가 망가지던 것. 해석(`BmsParser*.cs`)·저장(`BmsWriter.cs`)·`WavDecoder.cs`·`KeyboardChartReader.cs` 는 이제 **1번과 같은 파일**이다. 한쪽만 고치지 말고 고치면 그대로 복사할 것.
      - 대소문자를 구분하는 `#BASE 62` 차트를 열어 저장하면 키음이 합쳐지던 것(이유를 알리고 열지 않는다), 세 자리 번호 차트를 두 자리로 읽던 것, 데이터에 영숫자 아닌 글자가 섞인 줄이 저장할 때 망가지던 것.
      - 길이를 적지 못한 채 끝난(스트리밍) WAV 를 소리 없이 버리던 것, UTF-32 차트를 못 읽던 것.
      - 노트 찾기의 번호 칸에 읽을 수 없는 글자가 있으면 차트 전체가 고른 것이 되던 것, 다른 갈래의 노트와 자리가 같으면 옮기기·복제가 막히던 것.
      - 키음 경로는 적힌 구분자(`sounds/kick.wav`)를 그대로 저장한다. 예전에는 `\` 로 바꿔 안드로이드에서 못 찾았다.
      - 아직 옮기지 않은 1번의 기능: 노트 붙여넣기·좌우 뒤집기·드래그 연속 찍기, 음원 끝을 넘긴 노트 안내.
    - `v0.2.19`: 한두 바이트만 깨진 UTF-8 채보를 파일 전체 CP949/Shift-JIS 로 읽던 문제(`BmsParser.LooksLikeDamagedUtf8`). 그대로 저장하면 원본이 망가졌다.
    - `v0.2.18`: `MainWindow.Files.ToSafeFileName` Windows 예약 장치명(`CONIN$`/`CONOUT$`, 확장자·뒤 공백 포함 예약명 `CON.bms`/`AUX .txt`) 및 끝 점·공백 정규화, `OnKeyboardSpeedClick` `CultureInfo.InvariantCulture` 적용, `OnRegisterFileAssociationClick`/`OnUnregisterFileAssociationClick`/최근 파일 클릭 `async void` 전체 예외 격리, `KeySoundPlayer.PreloadAsync` `Dispose` 후 CTS 누수 및 `ObjectDisposedException` 경합 방어, `VideoPreviewControl` `LoadVideo`/`InitializeWebViewAsync` 종료 가드, `NoteIconImporter` 정규식 ASCII `[0-9]`·`CultureInvariant`·1초 타임아웃 적용, `.gitignore` 비밀키 패턴 추가(`AuditV0218Tests` 18건 추가).
    - `v0.2.17`: `WavSearch`·`BmsParser`·`BmsParser.Encoding`·`SceneSwap` 정규식 `CultureInvariant`/ASCII 숫자 및 `NoteIconImporter`·`NoteSearchViewModel` 정수 파싱 `InvariantCulture` 적용.
    - `v0.2.16`: `OggDecoder` 손상 granule 과다 할당 방어(`MaxExpansionRatio = 128`)·`FileShare.ReadWrite | FileShare.Delete` 공유 읽기 및 생성 실패 시 스트림 즉시 해제, `WavDecoder.ResampleToStereo44100` 최소 샘플레이트(`1000Hz`)·30분 상한·`float.IsFinite` 가드 추가, `MainWindowViewModel.RemoveWavAsync` 존재 여부 확인 및 동일 키 대체 정의 보존.
    - `v0.2.11`: Avalonia 12.2.2 `Bitmap.Save` deprecated(CS0618) 경고를 `PngBitmapEncoderOptions.Default`로 교체해 빌드 경고 0개 달성 및 버전 표기 동기화.
    - `v0.2.12`: `MainWindow` 종료(`Closed`) 시 `_isClosed` 가드 및 `_boundVm`·`Waveform.ScrubRequested` 구독 명시 해제, `ScrollEditorToRatio`/`OnEditorWheelTunnel`/`OnExternalOpenRequested` 비유한·닫힘 가드 보강(`AuditV0212Tests` 3개 추가).
    - `v0.2.13`: `OggAudioPlayer` `_disposed` 가드 및 `StopLocked` `try/finally` 중첩으로 `GCHandle` 핀 누수 차단, `NoteIconCatalog.Find` 예외 시 `WriteableBitmap` 즉시 해제(`AuditV0213Tests` 3개 추가).
    - `v0.2.14`: `BmsWriter.Write` 및 `HoldPairingEngine.Pair`의 반복 LINQ(`GroupBy`/`OrderBy`/`ToList`)·O(N·P) 스캔 제거(`AuditV0214Tests` 3개 추가).
    - `v0.2.15`: `NoteGridControl` `INotifyCollectionChanged` 구독/해제(`OnAttachedToVisualTree`/`OnDetachedFromVisualTree`)로 동일 개수 교체 시 캐시 stale 방지 및 `HashSet`·배열 재사용 최적화(`AuditV0215Tests` 3개 추가).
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
* **문서를 고칠 때 같이 볼 곳**: 새 서비스/뷰모델을 추가하면 [`docs/architecture/code_explanation.md`](../../docs/architecture/code_explanation.md) 의 표와 테스트 묶음 표,
  버전·테스트 수가 바뀌면 `docs/issues/known_issues.md` 머리말과 이 절을 함께 갱신하십시오 (이전에 224개로 굳어 있던 적이 있습니다).
* **점검 요청의 범위**: "문서/코드를 봐 달라"는 요청은 문서를 코드에 맞추는 일입니다. 찾은 버그는 `docs/issues/` 에 적기만 하고, 코드 수정은 먼저 확인받으십시오.
