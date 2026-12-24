[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

<div align="center">
  <img src="muse%20dash%20bms%20editer/Assets/icon.png" alt="Muse Dash 2 BMS Editer Icon" width="128" />
  <h1>🎵 Muse Dash 2 BMS Editer</h1>
  <p><strong>专门用于将 Muse Dash 2（喵斯快跑2）自制谱面制作成 BMS 文件的编辑器。</strong></p>
</div>

一边查看音频波形一边放置音符，并按照 Muse Dash（喵斯快跑）的规则保存。
它能在启动游戏之前就找出普通 BMS 编辑器看不到的**长按和连打配对**，
并将网上的**键盘 BMS（4K/5K/7K）自动转换为两条轨道**，一次性铺好节奏骨架。

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)
![Avalonia 12](https://img.shields.io/badge/Avalonia_UI-12-8B44AC)
![Windows](https://img.shields.io/badge/platform-Windows-0078D4)
![version](https://img.shields.io/badge/version-0.2.16-blue)
![target](https://img.shields.io/badge/target-Muse_Dash_2-ff4081)
![status](https://img.shields.io/badge/status-fork_preparing-orange)

> [!IMPORTANT]
> **这是从 Muse Dash 1 编辑器分支出来的 Muse Dash 2 专用分支（fork）。**
> - 截至 2026-11-15，**尚未确认 Muse Dash 2 的规格**，因此谱面规则（`Profiles/*.json`）和 `docs/` 中的指南仍以 Muse Dash 1 为基准。拿到游戏后，将确认实际的谱面格式（通道、音符表示方式、长按配对规则）并逐步更新。此外，无需重新构建 exe，只要在 `%LOCALAPPDATA%\muse dash 2 bms editer\profiles\` 中放入 `muse_dash_2.json` 即可覆盖规则。
> - 为了**与现有的 Muse Dash 1 编辑器安装在同一台电脑上时也不会冲突**，用户数据文件夹（`%LOCALAPPDATA%\muse dash 2 bms editer\`）、`.bms` 文件关联（`MuseDash2Bms.Chart`）、可执行文件名（`muse dash 2 bms editer 1/2.exe`）和应用图标都已全部分开。

> [!NOTE]
> **这是处于测试阶段的非官方同人工具。** 制作并保存谱面的功能已经可以使用，
> 但仍在打磨中，完成一首曲目需要较长时间（→ 参见下方 **当前限制**）。

---

## 🤔 为什么需要专用编辑器？

Muse Dash 自制谱面模组读取的是 BMS 文件。BMS 文件也可以用普通 BMS 编辑器打开，
但 Muse Dash **不是在音符本身，而是在 `#WAV` 文件名中写明音符类型。**

```
#WAV01 011001_normal.wav     ← 普通敌人
#WAV02 010201_hold.wav       ← 长按     （文件名开头 6 位 UID 中的第 3~4 位是 02）
#WAV03 010401_sandbag.wav    ← 连打     （第 3~4 位是 04）
#WAV04 000201_hp_heart.wav   ← 爱心     （前 4 位是 0002 — 即使第 3~4 位是 02 也不是长按）
```

因此，在普通编辑器中，**敌人、爱心、长按和连打看起来都是同样的点**。
长按按照“同一轨道上第奇数个为开始、第偶数个为结束”的规则配对，
只要漏掉一个，其后的所有配对都会错位。以前只有**启动游戏**才能发现这一点。

这个编辑器了解 Muse Dash 的这些规则。

| | 普通 BMS 编辑器 | 本编辑器 |
|:---|:---|:---|
| 长按和连打 | 开始和结束是分开的点 | 完成配对并**以条身**绘制（长按为黄色 · 连打为粉色） |
| 配对出错时 | 在游戏中发现 | **在启动游戏之前**列出出错的小节 |
| 开始新谱面 | 逐个放置音符 | 导入键盘 BMS 并**自动生成节奏骨架** |
| 变速和变拍 | 因编辑器而异 | 读取 `#xxx03`·`#xxx08`·`#xxx02` 对齐网格、波形和播放位置，保存时保持原文不变 |

---

## ✨ 主要功能

### 🎹 键盘 BMS → Muse Dash 双轨道自动转换
- 只要有同一首曲目的一个 4K/5K/7K BMS，就能一次性得到**地面（`13`）和空中（`14`）的配置以及长按**。不需要 Muse Dash 谱面或 WAV 文件。
- 4K 中 1、2 号键 → 地面，3、4 号键 → 空中。7K 中左侧 → 地面，右侧 → 空中，中间交替分配。
- 如果偏向某一条轨道，会自动平衡（实测 20 首曲目的平均地面比例为 50.7%）。
- 长条会转换为同一输出轨道上的长按开始和结束，同时按或长按重叠时会移到另一条轨道。
- 如果原始文件夹中有音频（`.ogg`）或视频，会**一起打开**，可以立即试听。
- 标题、BPM、变速和小节长度也会一并导入，按一次 `Ctrl+Z` 即可整体撤销。
- 📖 [键盘 BMS 降混指南](docs-zh-CN/guides/keyboard_bms_downmix.md)

### 🔗 长按和连打配对检查器
- 通过 `#WAV` 文件名中的 6 位 UID 识别长按和连打，并按同一轨道上出现的顺序配对。
- 配对正确时在网格上绘制条身，错位的地方用**橙色虚线**标出。
- 以列表显示配对出错的小节，选中一行即可跳转到该位置。

### 🎧 看着波形对齐节拍
- 在网格旁边绘制 OGG 音频的**波形**。
- 打开音频后会测量并显示**自动 BPM**（iBMSC 方式 · 高精度），并提示这首曲目**可以用波形对齐，还是需要用耳朵听**。
- **⚡ 自动对齐偏移**：分析音频的起音（attack），计算出与 16 分网格最吻合的偏移量。
  偏移**只应用于编辑器界面**，不会反映到游戏中。请用测得的偏移量来调整音频本身（→ [节拍对齐指南](docs-zh-CN/guides/beat_sync_workflow.md#1-从头到尾偏移了固定量)）。
- 可以用 **0.1x ~ 1.0x** 的播放速度慢速试听，用耳朵确认。
- 🔁 **区间循环（A-B）**：用 `[` 设定开始、用 `]` 设定结束后，只会反复播放该区间。`L` 用于开启/关闭（没有区间时使用所选音符所在的小节，否则使用光标所在的小节）。每修改几个小节时不必再拖动进度条倒回。
- 实时混合播放音符键音（WAV/OGG，支持和弦和连打）。也可以只关闭键音、单独听音频。
- 按播放位置同步显示 BGA 视频。
- 📖 [节拍对齐工作指南](docs-zh-CN/guides/beat_sync_workflow.md)

### ✏️ 编辑工具
- 网格吸附开/关（放置连音时关闭）、纵向/横向视图切换、方形/圆形音符形状。
- 🖼️ 导入音符图片后，敌人、Boss、爱心、音符道具和场景切换会**按游戏原画**显示，从上方/下方出现的音符会带有**方向三角形**。
  勾选右侧面板中的**显示音符速度**（`노트 속도 표시`）（位于**将方形改为圆形**（`네모를 동그라미로 바꾸기`）下方）后，图片左上角还会显示速度（1~3）数字徽标（默认关闭）。
- **撤销 / 重做**（`Ctrl+Z` · `Ctrl+Y`）— 同时撤销音符和键音表。
- 🧰 条件搜索 · 批量删除 · 批量替换 · 小节移动复制 · **区间场景替换**（将音符键音替换为该场景的键音，并插入场景切换音符）
- 🎛️ 控制面板：按轨道或键音一次性选中音符，进行聚焦、试听和替换
- 📊 按轨道和键音统计音符

### 💾 不破坏原文件的保存
- 自动识别编码（UTF-8 / BOM / Shift_JIS / CP949）并**原样保留**。
- 用最小公倍数（LCM）还原原来的小节细分，因此仅打开再保存时，内容与原文件相同。
- 按原有结构和顺序保留 `#RANDOM` / `#IF` / `#SWITCH` 条件分支块。
  （写在块内的 `#WAV`、`#BMP` 等头部行和注释会被移到文件顶部的头部）
- 先写入临时文件再替换（原子保存），并将之前的状态保留为 `.bak`。

### ⏱️ 精确的时间轴
- 小节位置 ↔ 时间的转换统一在一处（`ChartTimeline`）处理。基本公式为 `time = tick × 240 / bpm`。
- 即使曲中有变速（`#BPMxx` / `#xxx08`）和变拍（`#xxx02`），网格、波形和播放位置也能对齐。

---

## 🛠️ 制作一张谱面的流程

```
① 开始          导入键盘 BMS（编辑 → 导入键盘 BMS）  或  新建 + 打开 OGG
                  ↓
② 对齐节拍      输入 BPM → 用 ⚡ 偏移测量误差（调整音频）→ 以慢速试听确认
                  ↓
③ 放置音符      在地面（13）· 空中（14）轨道上放置音符 / 修整骨架
                  ↓
④ 指定类型      用 #WAV UID 指定爱心 · 障碍物 · 幽灵 · Boss 等
                  ↓
⑤ 检查配对      在顶部的长按摘要和列表中确认出错的配对
                  ↓
⑥ 保存          Ctrl+S → 用 Muse Dash 自制谱面模组在游戏中确认
```

Muse Dash 的 BMS 规则（通道、UID、长按配对、BPM）整理在 📖 [Muse Dash 对接指南](docs-zh-CN/guides/muse_dash.md) 中。

| 通道 | 作用 |
|:---:|:---|
| `13` | 地面轨道 |
| `14` | 空中轨道 |
| `15` | Boss 登场和退场 |
| `18` | Boss 攻击 |

> 游戏将 `13`、`14` 作为相同的音符通道读取，地面/空中由 `#WAV` UID 的最后两位决定。
> `13`=地面 · `14`=空中 是本编辑器的惯例。不过，长按和连打的配对是按通道分别计数的。

---

## ⌨️ 快捷键

| 按键 | 操作 |
|:---|:---|
| `Ctrl+N` / `Ctrl+O` | 新建 / 打开 |
| `Ctrl+S` / `Ctrl+Shift+S` | 保存 / 另存为 |
| `Ctrl+Z` / `Ctrl+Y` (`Ctrl+Shift+Z`) | 撤销 / 重做 |
| `Space` | 播放 / 停止 |
| `[` / `]` / `L` | 区间开始（A）/ 区间结束（B）/ 区间循环开·关 |
| `↑` `↓` `←` `→` | 移动所选音符（时间 · 轨道） |
| `Delete` | 删除所选音符 |
| `G` / `D` | 吸附网格开/关 / 固定垂直位置开/关 |
| `E` | 切换编辑 / 选择模式 |
| `1` `2` `3` `4` `6` `8` | 网格细分 4 · 8 · 12 · 16 · 24 · 32 |
| `Ctrl` + 滚轮 | 以鼠标位置为中心纵向缩放 |
| `Esc` | 取消选择（在辅助窗口中则关闭该窗口） |

全部鼠标操作和辅助窗口请参见 📖 [使用说明书](docs-zh-CN/guides/editor_manual.md)，遇到问题请参见 🧯 [问题排查](docs-zh-CN/guides/troubleshooting.md)，
放入游戏之前请查看 ✅ [检查清单](docs-zh-CN/guides/release_checklist.md)。

---

## 🚀 构建与运行

### 环境要求
- **Windows**（音频播放使用 Win32 `waveOut`，视频使用 WebView2）
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### 两种发行版

| 文件 | 图标 | 构成 |
|:---|:---:|:---|
| `publish/personal/muse dash 2 bms editer 1.exe` | 金色 · 1 | 连音符图片也**内嵌在单个 exe 中**（个人用，不上传到仓库） |
| `publish/release/muse dash 2 bms editer 2.exe` | 蓝色 · 2 | 不内嵌图片的 exe + 旁边的 `note_icons/` 文件夹 |

也可以通过窗口标题末尾的 `(1. 개인용)`（1. 个人用）/ `(2. 릴리즈용)`（2. 发布用）来区分。
由于 .NET 单文件的特性，**自行修改 exe 名称后将无法运行** — 名称由发布配置文件决定。

### 命令

```powershell
# 运行
dotnet run --project "muse dash bms editer/muse dash bms editer.csproj"

# 测试（478 个单元和集成测试，无界面运行并一直验证到窗口显示）
dotnet test "muse dash bms editer.slnx"

# [推荐] 一次性构建（同时构建 1 号个人用 + 2 号发布用）
.\build_publish.bat

# 或按配置文件分别发布：
# 1) 1 号个人用 exe（金色图标，资源 100% 内嵌的单个 exe）→ publish/personal/muse dash 2 bms editer 1.exe
dotnet publish "muse dash bms editer/muse dash bms editer.csproj" -p:PublishProfile=personal

# 2) 2 号发布用 exe（蓝色图标，资源文件夹分离式包）→ publish/release/muse dash 2 bms editer 2.exe
dotnet publish "muse dash bms editer/muse dash bms editer.csproj" -p:PublishProfile=release
```

---

## ⚠️ 当前限制

如实写在这里。详细内容见 [已知问题](docs-zh-CN/issues/known_issues.md)、[制谱用时](docs-zh-CN/issues/authoring_time.md)、
[实际使用评估](docs-zh-CN/issues/usability_review.md) 文档。

- **目前仍然耗时较长。** 一张 340 个音符的 Muse Dash 谱面花了约 4 小时，其中一半以上用在“确认是否放对了”上。
  加入降混、配对检查、撤销和音符图片之后，一张 479 个音符的谱面花了约 2 小时（2026-10-19 实测 → [制谱用时](docs-zh-CN/issues/authoring_time.md)）。
- **发行版中不包含音符图片。** 这些图片是从游戏中提取的，因此没有放进仓库和发行版；没有图片时会显示为单色圆点。
  图片需要自己制作：用 [Spine Support Tool](https://github.com/magjangin/spine-support-tool) 从游戏资源包中渲染音符和 Boss，
  然后在编辑器的 **编辑 → 导入音符图片...**（`편집 → 노트 그림 가져오기...`）中选择该渲染文件夹，就会自动生成到 `%LOCALAPPDATA%\muse dash 2 bms editer\note_icons` 中。
  （需要拥有 Muse Dash，制作的图片仅限个人使用。）
- **降混结果只是节奏骨架。** 键盘 BMS 中没有 Muse Dash 音符类型的信息，类型需要人工指定。
  转换已用 20 首实际谱面验证过，但还没有用其结果完整制作一首曲目并在游戏中游玩过。
- **`#RANDOM` 分支只做保留。** 无法选择分支来查看或编辑。
- **仅支持 Windows**。

---

## 📂 项目结构

```
muse dash bms editer/
├── Models/          BMS 谱面、头部、音符、变速、游戏配置
├── Services/        解析器/写入器、时间轴、音频解码与播放、文件安全保存
│   ├── Downmix/     键盘 BMS → 双轨道转换
│   └── Holds/       长按和连打配对
├── ViewModels/      MVVM 视图模型（CommunityToolkit.Mvvm）
├── Views/           窗口以及网格、波形、视频控件
└── Profiles/        各游戏的长按配对规则（JSON，内嵌于 exe）
muse dash bms editer.Tests/   xUnit + Avalonia Headless 测试
docs/                         设计原理、各游戏指南、计划书、问题记录
```

代码结构说明见 📖 [code_explanation.md](docs-zh-CN/architecture/code_explanation.md)，完整文档列表见 📖 [docs/README.md](docs-zh-CN/README.md)。

---

## 📜 备注

- 本项目是**非官方同人工具**，与 PeroPeroGames 无关。Muse Dash 是 PeroPeroGames 的商标。
- 本仓库**不包含任何游戏文件、音频或谱面。**
- 在游戏中加载所制作 BMS 的**模组不包含在本仓库中。**
- 本项目最初是面向多款节奏游戏的通用 BMS 编辑器，后来收窄为 Muse Dash 专用，
  因此 `docs/guides/` 中还保留着 Sixtar Gate、GUNVOLT RECORDS Cychronicle 等其他游戏的指南。
