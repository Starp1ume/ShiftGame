# ShiftGame 美术资产清单 (`Assets/Art/`)

依据《ShiftGame 一页纸策划案》生成的完整像素美术资产包，适配 **Unity 6 (`6000.6.3f1`, URP 2D)** 与 **320 × 180** 基准分辨率（整数倍放大）。

> 所有新增 PNG 均已附带预配置 Unity 6 `.meta` 文件：
> - `Texture Type`: `Sprite (2D and UI)`
> - `Filter Mode`: `Point (no filter)` (`filterMode: 0`)
> - `Compression`: `None` (`textureCompression: 0`)
> - `Generate Mip Maps`: 关闭
> - `Alpha Is Transparency`: 开启
> - **未修改任何现有文件**（`Assets/Art/Sprites/`、`Assets/Art/瓦片集/`、场景、预制体与脚本均保持原状）。

---

## 色彩规范

| 类别 | 用途 | 主色值 (Hex) |
| --- | --- | --- |
| **暖色世界 (曾经的繁华)** | 地块、砖石、灯光、门/开关高亮 | `#2D140A` · `#5E2812` · `#A6441C` · `#E06B1A` · `#F8860A` · `#FFB84D` · `#FFE4A8` |
| **冷色世界 (当下的废墟)** | 废墟混凝土、断壁、灰烬雾气 | `#171A1F` · `#2E343D` · `#525A66` · `#737B85` · `#9BA4AE` · `#C7D1DB` · `#6B4C42` |
| **主角 (Wasteland Shifter)** | 在暖/冷双世界中均保持高对比度轮廓 | 斗篷 `#0E1017` / `#1A1F2C` / `#2A3246` · 围巾 `#F2EFE9` · 护目镜 `#7DF9FF` / `#E0FFFF` |
| **危险与提示** | 尖刺 / 禁切区 / 出口与检查点光晕 | 尖刺 `#DCE7F2` + `#C94040` · 禁切区 `#D93B58` / `#7A1F38` · 出口 `#FFD25A` / `#FFF0B3` |

---

## 资产清单总表（共 38 张 PNG）

### 1. 主角动画 `Assets/Art/Player/`（PPU = 16，透明背景，Multiple 已切片）

| 文件名 | 尺寸 (px) | 切片规格 | 说明 |
| --- | --- | --- | --- |
| `Player_Idle.png` | `64 × 16` | 4 帧 (`16×16`) | 待机呼吸与围巾微动，脚底对齐第 15 像素行 |
| `Player_Run.png` | `96 × 16` | 6 帧 (`16×16`) | 前倾奔跑循环，双腿交替与围巾飘动 |
| `Player_Jump.png` | `48 × 16` | 3 帧 (`16×16`) | 起跳拉伸 / 滞空收身 / 下落斗篷扬起 |
| `Player_Shift.png` | `64 × 16` | 4 帧 (`16×16`) | 暖橙与冷青双色相位错位闪烁特效 |
| `Player_Death.png` | `80 × 16` | 5 帧 (`16×16`) | 受击闪白 → 裂解 → 碎成灰烬与余烬消散 |

> 默认朝右，向左移动时使用 `SpriteRenderer.flipX = true`。

### 2. 双世界地块、装饰物与视差背景 `Assets/Art/Tiles/`（PPU = 16）

| 文件名 | 尺寸 (px) | 模式 / 切片 | 说明 |
| --- | --- | --- | --- |
| `Tileset_Warm.png` | `96 × 64` | Multiple (`6×4`, `16×16`) | 暖色完整砖石瓦片集（共 24 块） |
| `Tileset_Cold.png` | `96 × 64` | Multiple (`6×4`, `16×16`) | 冷色废墟混凝土瓦片集（轮廓与暖色 1:1 对应） |
| `Props_Warm.png` | `64 × 32` | Multiple (`4×2`, `16×16`) | 暖色装饰：街灯顶/柱、旗帜、栏杆、盆栽、石坛、木箱、窗框 |
| `Props_Cold.png` | `64 × 32` | Multiple (`4×2`, `16×16`) | 冷色装饰：破损灯柱、残破旗布、断栏、枯灌木、碎石、破箱、碎窗 |
| `BG_Warm.png` | `320 × 180` | Single | 暖色黄昏繁华天际线远景（不透明） |
| `BG_Cold.png` | `320 × 180` | Single | 冷色末日废墟天际线远景（建筑与暖色 1:1 对齐） |

**瓦片索引布局（`6×4`，按 Unity 从上到下、从左到右 `_0` ~ `_23`）：**
- 第 0 行：`TL(0)`, `T(1)`, `TR(2)`, `PillarTop(3)`, `InnerTL(4)`, `InnerTR(5)`
- 第 1 行：`L(6)`, `Center(7)`, `R(8)`, `PillarMid(9)`, `InnerBL(10)`, `InnerBR(11)`
- 第 2 行：`BL(12)`, `B(13)`, `BR(14)`, `PillarBot(15)`, `TopVar1(16)`, `TopVar2(17)`
- 第 3 行：`PlatLeft(18)`, `PlatMid(19)`, `PlatRight(20)`, `Single1x1(21)`, `FillVar1(22)`, `FillVar2(23)`

### 3. 机关资产 `Assets/Art/Mechanisms/`（PPU = 16，透明背景）

| 文件名 | 尺寸 (px) | 模式 / 九宫格 | 对应 Prefab / 说明 |
| --- | --- | --- | --- |
| `Spike_Cold.png` | `16 × 16` | Single | `Spike.prefab`（冷色致命金属尖刺，带微红尖端提示） |
| `Spike_Warm.png` | `16 × 16` | Single | 备用暖色灼热尖刺变体 |
| `Switch_Off.png` | `16 × 16` | Single | `DoorSwitch.prefab` 未按下状态 |
| `Switch_On.png` | `16 × 16` | Single | `DoorSwitch.prefab` 按下并点亮状态 |
| `Door_Closed.png` | `16 × 32` | Single | `Door.prefab` 关闭状态（`1×2` Unity 单位） |
| `Door_Open.png` | `16 × 32` | Single | `Door.prefab` 开启状态（中部透明可通行） |
| `NoShiftZone_Border.png` | `48 × 48` | Single (Border `8,8,8,8`) | `NoShiftZone.prefab` 九宫格虚线警告边框 |
| `NoShiftZone_Icon.png` | `16 × 16` | Single | 禁切区中心禁止切换图标 |
| `Checkpoint_Inactive.png` | `16 × 24` | Single | `Checkpoint.prefab` 未激活信标旗帜 |
| `Checkpoint_Active.png` | `16 × 24` | Single | `Checkpoint.prefab` 已激活发光信标旗帜 |
| `ExitDoor.png` | `24 × 32` | Single | `LevelExit.prefab` 出口拱门静态图 |
| `ExitDoor_Anim.png` | `96 × 32` | Multiple (`4×1`, `24×32`) | `LevelExit.prefab` 出口拱门 4 帧脉冲光效 |

### 4. UI 资产 `Assets/Art/UI/`（PPU = 100，适配 `320 × 180` CanvasScaler，纯英文）

| 文件名 | 尺寸 (px) | 九宫格 Border | 说明 |
| --- | --- | --- | --- |
| `UI_TitleLogo.png` | `160 × 40` | — | 自定义像素字 `SHIFT|GAME`（暖橙/冷灰裂缝分割） |
| `UI_CompleteTitle.png` | `160 × 32` | — | 自定义像素字 `COMPLETE` |
| `UI_Button_Normal.png` | `64 × 20` | `6,6,6,6` | 按钮常态（冷灰金属板） |
| `UI_Button_Hover.png` | `64 × 20` | `6,6,6,6` | 按钮悬停/选中态（暖橙高亮） |
| `UI_Button_Pressed.png` | `64 × 20` | `6,6,6,6` | 按钮按下态（暗橙凹陷） |
| `UI_PausePanel.png` | `160 × 128` | `12,12,12,12` | `PauseMenu.prefab` 半透明面板底框（暖/冷双角点缀） |
| `UI_Slider_Track.png` | `112 × 6` | `2,2,2,2` | 音量条凹槽底轨 |
| `UI_Slider_Fill.png` | `112 × 6` | `2,2,2,2` | 音量条暖橙填充 |
| `UI_Slider_Handle.png` | `10 × 14` | — | 音量条金属滑块 |

### 5. 标题与通关整屏画面 `Assets/Art/Screens/`（PPU = 100）

| 文件名 | 尺寸 (px) | 对应场景与说明 |
| --- | --- | --- |
| `Screen_Title_BG.png` | `320 × 180` | `Title.unity` 背景（左侧暗区承接文字与按钮，右侧展现双世界裂缝与主角） |
| `Screen_Complete.png` | `320 × 180` | `Complete.unity` 背景（左侧暗区承接 UI，右侧展现走出出口门迎接黎明） |

### 6. 宣发封面与合成截图 `Assets/Art/Marketing/`（PPU = 100）

| 文件名 | 尺寸 (px) | 说明 |
| --- | --- | --- |
| `Cover_Itch.png` | `630 × 500` | itch.io 官方封面图（含清晰无误拼的 `SHIFTGAME` 像素 Logo） |
| `Banner_Wide.png` | `960 × 540` | 16:9 宽屏展示横幅（3× 最近邻放大） |
| `Screenshot_WarmWorld.png` | `960 × 540` | 暖色世界实机风格合成截图（3× 最近邻放大） |
| `Screenshot_ColdWorld.png` | `960 × 540` | 同一关卡切换至冷色世界合成截图（展示共享地面、尖刺、开关门联动与禁切区） |

---

## 程序接入提示

1. **Player (`Player.prefab`)**：将 `SpriteRenderer.sprite` 绑定为 `Player_Idle_0`，通过 Animator 创建 Idle / Run / Jump / Shift / Death 五组状态剪辑（建议帧率 `Idle: 6fps`, `Run: 12fps`, `Jump: 8fps`, `Shift: 16fps`, `Death: 10fps`）。
2. **Tilemap**：分别创建 Warm / Cold 两张 Tilemap，将 `Tileset_Warm` 与 `Tileset_Cold` 拖入 Tile Palette；`BG_Warm` / `BG_Cold` 分别放入 `WarmWorld` / `ColdWorld` 父节点下作为背景层（`Sorting Order = -10`），实现按 Shift 无缝同步切换。
3. **NoShiftZone (`NoShiftZone.prefab`)**：将 `SpriteRenderer.DrawMode` 设为 `Sliced` 并赋图 `NoShiftZone_Border.png`，即可随意拉伸大小且保持边角不扭曲；中心子物体挂载 `NoShiftZone_Icon.png`。
4. **UI**：按钮的 `Image.type` 设为 `Sliced`，`Transition` 可选 `Sprite Swap` 分别拖入 `Normal` / `Hover` / `Pressed`；`PauseMenu.prefab` 面板、音量条轨道与填充条均已设好九宫格 `border`。
