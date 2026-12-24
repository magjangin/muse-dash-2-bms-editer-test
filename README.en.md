[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

<div align="center">
  <img src="muse%20dash%20bms%20editer/Assets/icon.png" alt="Muse Dash 2 BMS Editer Icon" width="128" />
  <h1>🎵 Muse Dash 2 BMS Editer</h1>
  <p><strong>A dedicated editor for making Muse Dash 2 custom charts as BMS files.</strong></p>
</div>

Place notes while looking at the audio waveform, and save them according to Muse Dash rules.
It catches **hold and masher pairs**, which ordinary BMS editors cannot show, before you even launch the game,
and **automatically converts keyboard BMS (4K/5K/7K) found online into two lanes**, laying down the rhythm skeleton in one go.

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)
![Avalonia 12](https://img.shields.io/badge/Avalonia_UI-12-8B44AC)
![Windows](https://img.shields.io/badge/platform-Windows-0078D4)
![version](https://img.shields.io/badge/version-0.2.16-blue)
![target](https://img.shields.io/badge/target-Muse_Dash_2-ff4081)
![status](https://img.shields.io/badge/status-fork_preparing-orange)

> [!IMPORTANT]
> **This is a Muse Dash 2–only fork branched from the Muse Dash 1 editor.**
> - As of 2026-11-15, **the Muse Dash 2 specification has not been confirmed yet**, so the charting rules (`Profiles/*.json`) and the `docs/` guides are still based on Muse Dash 1. Once the game is available, the actual chart format (channels, note notation, hold pairing rules) will be checked and reflected step by step. You can also override the rules without rebuilding the exe by placing `muse_dash_2.json` in `%LOCALAPPDATA%\muse dash 2 bms editer\profiles\`.
> - **So that it does not conflict with the existing Muse Dash 1 editor even when both are installed on the same PC**, the user data folder (`%LOCALAPPDATA%\muse dash 2 bms editer\`), the `.bms` file association (`MuseDash2Bms.Chart`), the executable names (`muse dash 2 bms editer 1/2.exe`) and the app icon are all separate.

> [!NOTE]
> **This is an unofficial fan-made tool in the testing stage.** It works up to making and saving a chart,
> but it is still being polished, so finishing one song takes a long time (→ see **Current limitations** below).

---

## 🤔 Why is a dedicated editor needed?

The Muse Dash custom chart mod reads BMS files. BMS files can be opened in ordinary BMS editors too,
but Muse Dash **writes the note type not in the note itself but in the `#WAV` file name.**

```
#WAV01 011001_normal.wav     ← Normal enemy
#WAV02 010201_hold.wav       ← Hold     (digits 3–4 of the 6-digit UID at the start of the file name are 02)
#WAV03 010401_sandbag.wav    ← Masher   (digits 3–4 are 04)
#WAV04 000201_hp_heart.wav   ← Heart    (first 4 digits are 0002 — not a hold even though digits 3–4 are 02)
```

So in an ordinary editor, **enemies, hearts, holds and mashers all look like the same dot**.
Holds are paired by the rule "in the same lane, odd-numbered ones are starts and even-numbered ones are ends",
so if even one is missing, every pair after it goes out of alignment. Until now, you could only find this out **by launching the game**.

This editor knows these Muse Dash rules.

| | Ordinary BMS editor | This editor |
|:---|:---|:---|
| Holds & mashers | Start and end are separate dots | Pairs them and draws them **as bodies** (holds yellow · mashers pink) |
| When a pair is broken | Found in the game | Shows a list of broken measures **before you launch the game** |
| Starting a new chart | Place notes one by one | Imports a keyboard BMS and **generates the rhythm skeleton automatically** |
| BPM changes & time signature changes | Differs from editor to editor | Reads `#xxx03`, `#xxx08` and `#xxx02` to align the grid, waveform and playback position, and keeps them exactly as written when saving |

---

## ✨ Features

### 🎹 Keyboard BMS → automatic Muse Dash 2-lane conversion
- With just one 4K/5K/7K BMS of the same song, you get **ground (`13`) and air (`14`) placement plus holds** in one go. No Muse Dash chart or WAV files are needed.
- For 4K, keys 1 and 2 → ground, keys 3 and 4 → air. For 7K, left → ground, right → air, and the middle is distributed alternately.
- If notes lean toward one lane, the balance is corrected automatically (average ground ratio of 50.7% across 20 measured songs).
- Long notes become hold starts and ends in the same output lane, and when simultaneous hits or holds overlap, they are moved to the opposite lane.
- If the source folder contains audio (`.ogg`) or video, it is **opened together** so you can listen right away.
- Title, BPM, BPM changes and measure lengths are imported too, and the whole import can be undone with a single `Ctrl+Z`.
- 📖 [Keyboard BMS downmix guide](docs-en/guides/keyboard_bms_downmix.md)

### 🔗 Hold & masher pair checker
- Identifies holds and mashers by the 6-digit UID in the `#WAV` file name, and pairs them in the order they appear in the same lane.
- Matching pairs are drawn as bodies on the grid, and mismatched spots are marked with an **orange dotted line**.
- Shows a list of measures with broken pairs; selecting a row jumps to that spot.

### 🎧 Matching the beat while watching the waveform
- Draws the **waveform** of the OGG audio next to the grid.
- When you open audio, it measures and shows the **automatic BPM** (iBMSC method · precise), and tells you whether this song **can be aligned by the waveform or needs to be checked by ear**.
- **⚡ Automatic offset fitting**: Analyzes the attacks in the audio and calculates the offset that best fits a 16th-note grid.
  The offset is applied **only to the editor view** and is not reflected in the game. Use the measured amount to fix the audio itself (→ [Beat sync guide](docs-en/guides/beat_sync_workflow.md#1-shifted-by-a-constant-amount-from-start-to-finish)).
- You can listen slowly at a playback speed of **0.1x to 1.0x** to check by ear.
- 🔁 **Loop section (A-B)**: Set the start with `[` and the end with `]`, and only that section is played repeatedly. `L` toggles it on/off (if no section is set, it uses the measure of the selected note, otherwise the measure where the cursor is). You no longer have to scrub back every time you fix a few measures.
- Mixes note keysounds into playback in real time (WAV/OGG, chords and rapid hits supported). You can also mute only the keysounds and listen to the audio alone.
- Shows the BGA video in sync with the playback position.
- 📖 [Beat sync workflow guide](docs-en/guides/beat_sync_workflow.md)

### ✏️ Editing tools
- Grid snap on/off (turn it off to place tuplets), switching between vertical and horizontal view, square/circle note shapes.
- 🖼️ When you import note images, enemies, bosses, hearts, music notes and scene changes appear **exactly as the game's art**, and notes that appear from above/below get a **direction triangle**.
  If you turn on the **Show note speed** checkbox (`노트 속도 표시`) in the right panel (below **Change squares to circles** (`네모를 동그라미로 바꾸기`)), a speed (1–3) number badge also appears at the top left of the image (off by default).
- **Undo / Redo** (`Ctrl+Z` · `Ctrl+Y`) — undoes notes and the keysound table together.
- 🧰 Conditional search · bulk delete · bulk replace · move/copy measures · **change scene for a section** (replaces note keysounds with those of that scene and even inserts the scene change note)
- 🎛️ Control panel: select notes all at once by lane or keysound to focus, preview or replace them
- 📊 Note statistics by lane and keysound

### 💾 Saving that never breaks the original
- Detects the encoding (UTF-8 / BOM / Shift_JIS / CP949) automatically and **keeps it as is**.
- Restores the original measure subdivisions using the least common multiple (LCM), so simply opening and saving leaves the content identical to the original.
- Preserves `#RANDOM` / `#IF` / `#SWITCH` conditional branch blocks in their original structure and order.
  (Header lines such as `#WAV` and `#BMP` and comments written inside a block are moved up to the header at the top of the file)
- Writes to a temporary file first and then replaces the file (atomic save), keeping the previous state as `.bak`.

### ⏱️ Precise timeline
- Conversion between measure position ↔ time is handled in one place (`ChartTimeline`). The basic formula is `time = tick × 240 / bpm`.
- The grid, waveform and playback position stay aligned even with mid-song BPM changes (`#BPMxx` / `#xxx08`) and time signature changes (`#xxx02`).

---

## 🛠️ The workflow for making one chart

```
① Start           Import keyboard BMS (Edit → Import keyboard BMS)  or  New + open OGG
                  ↓
② Beat sync       Enter BPM → measure the offset with ⚡ (fix the audio) → check by listening at a slow speed
                  ↓
③ Note placement  Place notes in the ground (13) · air (14) lanes / refine the skeleton
                  ↓
④ Assign types    Use #WAV UIDs to specify hearts · obstacles · ghosts · bosses, etc.
                  ↓
⑤ Pair check      Check broken pairs in the hold summary at the top and in the list
                  ↓
⑥ Save            Ctrl+S → check in the game with the Muse Dash custom chart mod
```

The Muse Dash BMS rules (channels, UIDs, hold pairs, BPM) are summarized in 📖 [Muse Dash integration guide](docs-en/guides/muse_dash.md).

| Channel | Role |
|:---:|:---|
| `13` | Ground lane |
| `14` | Air lane |
| `15` | Boss entrance/exit |
| `18` | Boss attack |

> The game reads `13` and `14` as identical note channels; ground/air is decided by the last two digits of the `#WAV` UID.
> `13` = ground · `14` = air is this editor's convention. However, hold and masher pairs are counted separately per channel.

---

## ⌨️ Shortcuts

| Key | Action |
|:---|:---|
| `Ctrl+N` / `Ctrl+O` | New / Open |
| `Ctrl+S` / `Ctrl+Shift+S` | Save / Save as |
| `Ctrl+Z` / `Ctrl+Y` (`Ctrl+Shift+Z`) | Undo / Redo |
| `Space` | Play / Stop |
| `[` / `]` / `L` | Section start (A) / section end (B) / loop section on/off |
| `↑` `↓` `←` `→` | Move selected notes (time · lane) |
| `Delete` | Delete selected notes |
| `G` / `D` | Snap to grid on/off / lock vertical position on/off |
| `E` | Switch between edit / select mode |
| `1` `2` `3` `4` `6` `8` | Grid division 4 · 8 · 12 · 16 · 24 · 32 |
| `Ctrl` + wheel | Vertical zoom centered on the mouse position |
| `Esc` | Deselect (in auxiliary windows, closes that window) |

For all mouse controls and auxiliary windows, see the 📖 [User manual](docs-en/guides/editor_manual.md); if you get stuck, see 🧯 [Troubleshooting](docs-en/guides/troubleshooting.md);
and before putting a chart into the game, see the ✅ [Checklist](docs-en/guides/release_checklist.md).

---

## 🚀 Build and run

### Requirements
- **Windows** (uses Win32 `waveOut` for audio playback and WebView2 for video)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Two distributions

| File | Icon | Contents |
|:---|:---:|:---|
| `publish/personal/muse dash 2 bms editer 1.exe` | Gold · 1 | Even the note images are **embedded in a single exe** (personal use, not uploaded to the repository) |
| `publish/release/muse dash 2 bms editer 2.exe` | Blue · 2 | exe without embedded images + the `note_icons/` folder next to it |

They can also be told apart by `(1. 개인용)` (1. personal) / `(2. 릴리즈용)` (2. release) at the end of the window title.
Because of how .NET single-file apps work, **the exe will not run if you rename it yourself** — the name is set by the publish profile.

### Commands

```powershell
# Run
dotnet run --project "muse dash bms editer/muse dash bms editer.csproj"

# Test (478 unit and integration tests, checked headlessly all the way up to opening windows)
dotnet test "muse dash bms editer.slnx"

# [Recommended] Build everything at once (builds both #1 personal and #2 release)
.\build_publish.bat

# Or publish per profile:
# 1) #1 personal exe (gold icon, single exe with 100% of assets embedded) → publish/personal/muse dash 2 bms editer 1.exe
dotnet publish "muse dash bms editer/muse dash bms editer.csproj" -p:PublishProfile=personal

# 2) #2 release exe (blue icon, package with a separate asset folder) → publish/release/muse dash 2 bms editer 2.exe
dotnet publish "muse dash bms editer/muse dash bms editer.csproj" -p:PublishProfile=release
```

---

## ⚠️ Current limitations

These are written down honestly. Details are in the [Known issues](docs-en/issues/known_issues.md), [Charting time](docs-en/issues/authoring_time.md)
and [Real-use review](docs-en/issues/usability_review.md) documents.

- **It still takes a long time.** A 340-note Muse Dash chart took about 4 hours, and more than half of that went into "checking whether the notes were placed correctly".
  After downmixing, the pair checker, undo and note images were added, a 479-note chart took about 2 hours (measured 2026-10-19 → [Charting time](docs-en/issues/authoring_time.md)).
- **Note images are not included in the distributions.** They are extracted from the game, so they are not included in the repository or the distributions; without them, notes appear as plain-colored circles.
  You have to make the images yourself: render the notes and bosses from the game bundles with [Spine Support Tool](https://github.com/magjangin/spine-support-tool),
  then choose that render folder in the editor's **Edit → Import note images...** (`편집 → 노트 그림 가져오기...`), and they are created automatically in `%LOCALAPPDATA%\muse dash 2 bms editer\note_icons`.
  (You must own Muse Dash, and use the images you make for personal purposes only.)
- **The downmix result is a rhythm skeleton.** Keyboard BMS has no information about Muse Dash note types, so a person has to assign the types.
  The conversion has been checked with 20 real charts, but no song has yet been taken all the way to completion from that result and played in the game.
- **`#RANDOM` branches are only preserved.** You cannot choose a branch to view or edit.
- **Windows only.**

---

## 📂 Project structure

```
muse dash bms editer/
├── Models/          BMS chart, header, notes, BPM changes, game profiles
├── Services/        Parser/writer, timeline, audio decoding & playback, safe file saving
│   ├── Downmix/     Keyboard BMS → 2-lane conversion
│   └── Holds/       Hold & masher pairing
├── ViewModels/      MVVM view models (CommunityToolkit.Mvvm)
├── Views/           Windows and grid, waveform and video controls
└── Profiles/        Hold pairing rules per game (JSON, embedded in the exe)
muse dash bms editer.Tests/   xUnit + Avalonia Headless tests
docs/                         Design principles, per-game guides, plans, issue records
```

For an explanation of the code structure, see 📖 [code_explanation.md](docs-en/architecture/code_explanation.md); for the full list of documents, see 📖 [docs/README.md](docs-en/README.md).

---

## 📜 Notes

- This project is an **unofficial fan-made tool** and is not affiliated with PeroPeroGames. Muse Dash is a trademark of PeroPeroGames.
- This repository **does not contain any game files, audio or charts.**
- **The mod that loads the BMS you make into the game is not included in this repository.**
- The project originally started as a general-purpose BMS editor for several rhythm games and was narrowed down to Muse Dash only,
  so `docs/guides/` still contains guides for other games such as Sixtar Gate and GUNVOLT RECORDS Cychronicle.
