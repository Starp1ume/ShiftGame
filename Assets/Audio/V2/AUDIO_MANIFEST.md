# ShiftGame 声音资产清单 (`Assets/Audio/V2/`)

> 当前交付状态：**第 0 批样音（待 Plume 确认，已同步至最新 `main` 并保留全部占位文件原有 `.meta` GUID）**。确认通过后再继续合并第 1–4 批。

## 统一规格与工程说明

- **格式：** WAV，48 kHz，16-bit PCM（`pcm_s16le`）
- **声道：** 音乐（BGM）立体声（2ch）；音效（SFX）单声道（1ch）
- **响度规范：**
  - BGM：`-24 ± 1 LUFS`（参照现有 `Assets/Audio/BGM/Afterglow.wav` 实测 `-24.7 LUFS`），本批采用恒定线性增益校准，**未使用动态 `loudnorm`**，避免循环接缝处出现电平跳变。
  - SFX：Sample Peak 不超过 `-6.0 dBFS`，开头空白不超过 `5.0 ms`。
- **循环：** BGM 首尾无缝（8 秒尾音卷积回绕至开头，连续环境底噪 6 秒等功率交叉淡化）。
- **Unity `.meta`：**
  - 既有占位文件 `SplitMouth_{Tell,Reveal,Attack,Disguise}.wav` **仅覆盖 WAV 本体，保留原有 `.meta` 与 GUID**，确保 `SplitMouth_Camper.prefab` 引用不断开。
  - 新增文件 `BGM.meta`、`Ch1_Warm/Cold.wav(.meta)`、`Player_ShiftToWarm/Cold.wav(.meta)` 均已通过全工程 GUID 查重（无冲突），BGM 沿用 `Afterglow.wav.meta`（Streaming / Vorbis / `preloadAudioData: 0`），SFX 沿用 `Jump.wav.meta`（DecompressOnLoad / PCM / `preloadAudioData: 1`）。
- **改动边界：** 仅新增/替换 `Assets/Audio/V2/` 下本批文件，**未修改任何旧声音、场景、预制体、脚本与 `ProjectSettings`**。

---

## 系列主题动机设定（供第 1–4 批沿用）

| 项目 | 设定 |
| --- | --- |
| 调式与速度 | D 小调（`D, E, F, G, A, Bb, C`），`72 BPM`，`4/4` 拍 |
| 小节与采样网格 | 36 小节 = `120.000 s` = `5,760,000` 采样（`40,000` 采样/拍，`160,000` 采样/小节，无小数误差） |
| 核心四音动机（“日出 / 告别”） | `D5 → F5 → E5 → A4` |
| 第 1 章呈现方式 | 仅以克制的碎片出现（第 5–7 小节 `D5–F5–E5`、第 13–15 小节倒影/回应、第 29–30 小节短暂完整闪现），完整展开留给结局 `Sunrise` 与 `Epilogue` |
| 双世界和声结构 | `Ch1_Warm` 与 `Ch1_Cold` 共享完全相同的 36 小节网格、调性、和弦根音与 `5,760,000` 采样长度，任意时刻均可通过 `0.35 s` 等功率交叉淡化无缝切换 |

---

## 第 0 批资产明细（共 8 个 WAV）

| 文件路径 | 声道 | 时长（采样数） | 响度 / 峰值 | 开头空白 | 循环 | 来源与制作说明 |
| --- | --- | --- | --- | --- | --- | --- |
| `Assets/Audio/V2/BGM/Ch1_Warm.wav` | 立体声 | `120.000 s` (`5,760,000`) | `-24.20 LUFS` / `-2.21 dBFS` (True Peak) | `0.96 ms`（无静音） | 是 | CC0 实录乐器采样编曲：西班牙尼龙弦木吉他指弹 + 陶笛/无颤音长笛叠加口哨感旋律 + 柔弱立式旧钢琴远景和弦 + 大/中提琴极轻长音衬底；柔和滚降高频与木质房间混响，营造“隔着一层墙听回忆”的森林黎明感 |
| `Assets/Audio/V2/BGM/Ch1_Cold.wav` | 立体声 | `120.000 s` (`5,760,000`) | `-24.20 LUFS` / `-6.01 dBFS` (True Peak) | `0.00 ms`（无静音） | 是 | 与 `Ch1_Warm` 严格同采样网格：仅保留核心旋律与主干音的高八度泛音化木吉他碎片 + 低音提琴/大提琴/揉鼓低频长音 + 弓拉吊钹与铜锣刮擦金属摩擦 + 稀疏实录水滴与低温林风底噪 |
| `Assets/Audio/V2/SFX/Player_ShiftToWarm.wav` | 单声道 | `0.350 s` (`16,800`) | Sample Peak `-7.20 dBFS`\* | `1.23 ms` | 否 | Freesound #569568 真实近距鼻吸气（`atempo` 等共振峰微调至 0.350s）+ #435293 极轻暖调衣领气流摩擦；中低频温暖塑形，呈向内吸入包络 |
| `Assets/Audio/V2/SFX/Player_ShiftToCold.wav` | 单声道 | `0.350 s` (`16,800`) | Sample Peak `-7.20 dBFS`\* | `0.54 ms` | 否 | Freesound #569568 真实近距口呼气（同源人声，与吸气自然呼应）+ #435293 反向高通冷空气尾息；清冷空旷中高频塑形，呈向外呼出衰减包络 |
| `Assets/Audio/V2/SFX/SplitMouth_Tell.wav` | 单声道 | `0.480 s` (`23,040`) | Sample Peak `-8.80 dBFS` (`-32.8 LUFS` 参考) | `0.77 ms` | 否 | **覆盖占位 WAV，保留原 `.meta`**：Freesound #830093 真实牙齿轻碰采样，两声轻微、间隔约 `215 ms` 的近距齿釉叩击与极淡余震 |
| `Assets/Audio/V2/SFX/SplitMouth_Reveal.wav` | 单声道 | `0.600 s` (`28,800`) | Sample Peak `-6.60 dBFS` (`-23.8 LUFS` 参考) | `1.71 ms` | 否 | **覆盖占位 WAV，保留原 `.meta`**：精确等于变形时间 `0.600 s`；`0–0.18 s` #536187 皮革绷紧 + #830093 下颌错位；`0.14–0.54 s` #728158 / #757519 降调重质撕裂（厚皮革慢撕）+ #530995 克制湿润裂口；`0.46–0.60 s` #559079 胸腔张开闷震与牙齿收位 |
| `Assets/Audio/V2/SFX/SplitMouth_Attack.wav` | 单声道 | `0.520 s` (`24,960`) | Sample Peak `-6.40 dBFS` (`-24.9 LUFS` 参考) | `0.83 ms` | 否 | **覆盖占位 WAV，保留原 `.meta`**：#569568 急促吸气 + #435293 冲锋衣前扑擦声 + #830093 双层错位真实下颌/牙齿猛合咬击 + #530995 湿润咬合与 #559079 皮革回弹 |
| `Assets/Audio/V2/SFX/SplitMouth_Disguise.wav` | 单声道 | `0.780 s` (`37,440`) | Sample Peak `-8.20 dBFS` (`-29.3 LUFS` 参考) | `1.96 ms` | 否 | **覆盖占位 WAV，保留原 `.meta`**：反向降调 #728158 裂缝轻柔合拢 + #559079 皮革折收 + #830093 轻抿封口 + #435293 袖口抹过嘴角 |

\* 注：`Player_ShiftToWarm.wav` 与 `Player_ShiftToCold.wav` 时长为 `0.350 s`，短于 ITU-R BS.1770 集成响度 `400 ms` 门控窗口，故以 Sample Peak（`-7.20 dBFS ≤ -6.0 dBFS`）核验。

---

## CC0 1.0 外部素材出处总表

所有外部素材均已逐项核验为 **CC0 1.0 Universal（公有领域）** 授权，无任何非 CC0 素材。

### 乐器采样库（GitHub，CC0-1.0）

| 仓库 | 授权 | 用途 | 链接 |
| --- | --- | --- | --- |
| `freepats/spanish-classical-guitar` | CC0-1.0 | 西班牙尼龙弦木吉他指弹与高八度泛音碎片（`Ch1_Warm`、`Ch1_Cold`） | https://github.com/freepats/spanish-classical-guitar |
| `freepats/upright-piano-KW` | CC0-1.0 | Kawai 家用立式旧钢琴柔弱力度采样 `vL`（`Ch1_Warm`） | https://github.com/freepats/upright-piano-KW |
| `sgossner/VSCO-2-CE` | CC0-1.0 | 无颤音长笛 `LDFlute_susNV`、大提琴/中提琴群 `susvib`、独奏低音提琴 `SusNV`、弓拉吊钹 `susCymb1-bow`、铜锣刮擦 `gongscrape_pp`、吊钹刮擦 `susCymb1-scrape1`、揉鼓 `bassdrum_rub1` | https://github.com/sgossner/VSCO-2-CE |
| `sgossner/VCSL` | CC0-1.0 | 陶笛 `StdOcarina_Sus`（与长笛叠加形成自然口哨感，`Ch1_Warm`） | https://github.com/sgossner/VCSL |

### 实录拟音与环境录音（Freesound，逐页核验 `creativecommons.org/publicdomain/zero/1.0`）

| Freesound ID | 标题 | 作者 | 授权 | 用途 | 页面链接 |
| --- | --- | --- | --- | --- | --- |
| `569568` | `Sigh - man - voice - breath in nose - breath out mouth.wav` | `ValentinPetiteau` | CC0 1.0 | `Player_ShiftToWarm`、`Player_ShiftToCold`、`SplitMouth_Attack` | https://freesound.org/people/ValentinPetiteau/sounds/569568/ |
| `830093` | `Jaw or teeth bite at air` | `Wigglesworth` | CC0 1.0 | `SplitMouth_Tell`、`SplitMouth_Reveal`、`SplitMouth_Attack`、`SplitMouth_Disguise` | https://freesound.org/people/Wigglesworth/sounds/830093/ |
| `536187` | `Leather Creak / Stretching` | `IENBA` | CC0 1.0 | `SplitMouth_Reveal` | https://freesound.org/people/IENBA/sounds/536187/ |
| `559079` | `Foley_Leather_Stress_Mono.wav` | `Nox_Sound` | CC0 1.0 | `SplitMouth_Reveal`、`SplitMouth_Attack`、`SplitMouth_Disguise` | https://freesound.org/people/Nox_Sound/sounds/559079/ |
| `530995` | `Bite into flesh` | `surrogatemedia` | CC0 1.0 | `SplitMouth_Reveal`、`SplitMouth_Attack` | https://freesound.org/people/surrogatemedia/sounds/530995/ |
| `728158` | `Tearing fabric` | `Coo01` | CC0 1.0 | `SplitMouth_Reveal`、`SplitMouth_Disguise` | https://freesound.org/people/Coo01/sounds/728158/ |
| `757519` | `Ripping a cloth` | `greenlinker` | CC0 1.0 | `SplitMouth_Reveal` | https://freesound.org/people/greenlinker/sounds/757519/ |
| `435293` | `Cloth Rustle 6.wav` | `zazz.sound.design` | CC0 1.0 | `Player_ShiftToWarm`、`Player_ShiftToCold`、`SplitMouth_Attack`、`SplitMouth_Disguise` | https://freesound.org/people/zazz.sound.design/sounds/435293/ |
| `369989` | `Water drops_northern87` | `northern87` | CC0 1.0 | `Ch1_Cold`（提取 11 颗独立真实水滴稀疏分布） | https://freesound.org/people/northern87/sounds/369989/ |
| `712704` | `Quiet cold autumn woods MIXPRE3 BP4025 NOVEMBER 28 2023` | `kvgarlic` | CC0 1.0 | `Ch1_Cold`（低温森林空气底噪，6 秒交叉淡化无缝循环） | https://freesound.org/people/kvgarlic/sounds/712704/ |

---

## 仍为占位的文件（来自 `main` PR #18，待后续批次替换）

以下文件保留原有 WAV 与 `.meta` 未改动，将在对应批次中仅覆盖 WAV 本体：

- `Ambience/Amb_Shaft.wav`（第 3 批替换）
- `SFX/Tendril_Attack.wav`、`SFX/Tendril_Disguise.wav`、`SFX/Tendril_Reveal.wav`、`SFX/Tendril_Tell.wav`（第 2 批替换）
- `Voice/BRO_01.wav`、`Voice/LIN_02.wav`、`Voice/LIN_03.wav`、`Voice/MIM_02.wav`、`Voice/REAL_01.wav`、`Voice/REAL_02.wav`（配音分页单独负责）

---

## 提交前自查

- [x] `Ch1_Warm.wav` 与 `Ch1_Cold.wav` 采样数完全一致（均为 `5,760,000`），多位置 `0.35 s` 交叉淡化试听无缝衔接。
- [x] 两首循环 BGM 首尾采样跳变极小（`Ch1_Warm`: `0.00129`，`Ch1_Cold`: `0.00030`），无爆音、无电平跳变。
- [x] 响度与峰值全部符合统一规格（BGM `-24.20 LUFS`，SFX 峰值 `-8.80` 至 `-6.40 dBFS`，开头空白 `0.54–1.96 ms`）。
- [x] `SplitMouth_Reveal.wav` 精确等于变形时间 `0.600 s`；`Player_ShiftToWarm/Cold.wav` 精确等于 `0.350 s`。
- [x] 覆盖 `SplitMouth_*.wav` 时已保留原有 `.meta` GUID，未改动任何现有引用。
- [x] 仅新增/替换 `Assets/Audio/V2/` 下文件，所有 WAV 由 Git LFS 托管。
