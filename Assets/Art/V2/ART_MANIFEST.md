# 新版美术清单

当前全部是占位图（色块和剪影），由脚本生成，用来测试玩法。`placeholder.txt` 记录每张占位图的 SHA-1，校验和变了就说明已经换成正式美术。

**替换方法：** 用同名、同尺寸的 PNG 直接覆盖，保留原来的 `.meta`。切片、轴心和 128 PPU 都写在 `.meta` 里，删掉重建会让场景和预制体的引用全部断开。替换后更新下表对应的行。

`Greybox/` 只供灰盒使用，不需要制作正式版。

| 文件 | 尺寸 | 切片数 | 每秒帧数 |
| --- | --- | --- | --- |
| `Ch1_Forest/Cold/Far` | 4096 × 1280 | 整张 |  |
| `Ch1_Forest/Cold/Front` | 4096 × 1280 | 整张 |  |
| `Ch1_Forest/Cold/Mid` | 4096 × 1280 | 整张 |  |
| `Ch1_Forest/Cold/Near` | 4096 × 1280 | 整张 |  |
| `Ch1_Forest/Cold/Props` | 2048 × 2048 | 7 |  |
| `Ch1_Forest/Cold/Sky` | 2304 × 1280 | 整张 |  |
| `Ch1_Forest/Cold/Tileset` | 768 × 512 | 24 |  |
| `Ch1_Forest/Cold/Tileset_Plank` | 768 × 512 | 24 |  |
| `Ch1_Forest/Cold/Tileset_Root` | 768 × 512 | 24 |  |
| `Ch1_Forest/Warm/Far` | 4096 × 1280 | 整张 |  |
| `Ch1_Forest/Warm/Front` | 4096 × 1280 | 整张 |  |
| `Ch1_Forest/Warm/Mid` | 4096 × 1280 | 整张 |  |
| `Ch1_Forest/Warm/Near` | 4096 × 1280 | 整张 |  |
| `Ch1_Forest/Warm/Props` | 2048 × 2048 | 7 |  |
| `Ch1_Forest/Warm/Sky` | 2304 × 1280 | 整张 |  |
| `Ch1_Forest/Warm/Tileset` | 768 × 512 | 24 |  |
| `Ch1_Forest/Warm/Tileset_Plank` | 768 × 512 | 24 |  |
| `Ch1_Forest/Warm/Tileset_Root` | 768 × 512 | 24 |  |
| `Ch2_City/Cold/Far` | 4096 × 1280 | 整张 |  |
| `Ch2_City/Cold/Front` | 4096 × 1280 | 整张 |  |
| `Ch2_City/Cold/Mid` | 4096 × 1280 | 整张 |  |
| `Ch2_City/Cold/Near` | 4096 × 1280 | 整张 |  |
| `Ch2_City/Cold/Props` | 2048 × 2048 | 9 |  |
| `Ch2_City/Cold/Sky` | 2304 × 1280 | 整张 |  |
| `Ch2_City/Cold/Tileset` | 768 × 512 | 24 |  |
| `Ch2_City/Cold/Tileset_Concrete` | 768 × 512 | 24 |  |
| `Ch2_City/Warm/Far` | 4096 × 1280 | 整张 |  |
| `Ch2_City/Warm/Front` | 4096 × 1280 | 整张 |  |
| `Ch2_City/Warm/Mid` | 4096 × 1280 | 整张 |  |
| `Ch2_City/Warm/Near` | 4096 × 1280 | 整张 |  |
| `Ch2_City/Warm/Props` | 2048 × 2048 | 9 |  |
| `Ch2_City/Warm/Sky` | 2304 × 1280 | 整张 |  |
| `Ch2_City/Warm/Tileset` | 768 × 512 | 24 |  |
| `Ch2_City/Warm/Tileset_Concrete` | 768 × 512 | 24 |  |
| `Ch5_Lab/Cold/Tileset` | 768 × 512 | 24 |  |
| `Ch5_Lab/Warm/Tileset` | 768 × 512 | 24 |  |
| `Ch5_Shaft/Arm` | 2304 × 512 | 4 |  |
| `Ch5_Shaft/Back_Cold` | 4096 × 4096 | 整张 |  |
| `Ch5_Shaft/Back_Warm` | 4096 × 4096 | 整张 |  |
| `Ch5_Shaft/Halo` | 1152 × 128 | 整张 |  |
| `Ch5_Shaft/Panel_Cold` | 256 × 128 | 整张 |  |
| `Ch5_Shaft/Panel_Spike` | 256 × 128 | 整张 |  |
| `Ch5_Shaft/Panel_Warm` | 256 × 128 | 整张 |  |
| `Characters/Civilians/CampChild_A_Act` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/CampChild_A_Idle` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/CampFather_Act` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/CampFather_Idle` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/CampMother_Act` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/CampMother_Idle` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/Street_A_Act` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/Street_A_Idle` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/Street_B_Act` | 2048 × 512 | 12 | 10 |
| `Characters/Civilians/Street_B_Idle` | 2048 × 512 | 12 | 10 |
| `Characters/Player/Apex` | 768 × 256 | 3 | 12 |
| `Characters/Player/CheckWrist` | 2048 × 768 | 20 | 12 |
| `Characters/Player/DeathCaught` | 4096 × 512 | 14 | 18 |
| `Characters/Player/DeathSpike` | 2048 × 512 | 10 | 18 |
| `Characters/Player/Fall` | 1024 × 256 | 4 | 12 |
| `Characters/Player/IdleTense` | 2048 × 256 | 8 | 10 |
| `Characters/Player/Idle_Human` | 2048 × 512 | 12 | 10 |
| `Characters/Player/Inspect` | 2048 × 256 | 8 | 12 |
| `Characters/Player/Interact` | 2048 × 512 | 10 | 18 |
| `Characters/Player/JumpStart` | 768 × 256 | 3 | 24 |
| `Characters/Player/LandHard` | 1792 × 256 | 7 | 24 |
| `Characters/Player/LandSoft` | 1024 × 256 | 4 | 24 |
| `Characters/Player/NoJacket/Apex` | 768 × 256 | 3 | 12 |
| `Characters/Player/NoJacket/Fall` | 1024 × 256 | 4 | 12 |
| `Characters/Player/NoJacket/Idle` | 2048 × 512 | 12 | 10 |
| `Characters/Player/NoJacket/JumpStart` | 768 × 256 | 3 | 24 |
| `Characters/Player/NoJacket/LandSoft` | 1024 × 256 | 4 | 24 |
| `Characters/Player/NoJacket/Rise` | 768 × 256 | 3 | 12 |
| `Characters/Player/NoJacket/Run` | 2048 × 512 | 12 | 24 |
| `Characters/Player/Plunge` | 2048 × 256 | 8 | 18 |
| `Characters/Player/PlungeSteer` | 1536 × 256 | 6 | 18 |
| `Characters/Player/Rise` | 768 × 256 | 3 | 12 |
| `Characters/Player/RunStart_Human` | 768 × 256 | 3 | 24 |
| `Characters/Player/RunStop_Human` | 1024 × 256 | 4 | 24 |
| `Characters/Player/Run_Human` | 2048 × 512 | 12 | 24 |
| `Characters/Player/Shift` | 2048 × 256 | 8 | 24 |
| `Characters/Player/ShiftFail` | 1536 × 256 | 6 | 24 |
| `Characters/Player/Turn_Human` | 1024 × 256 | 4 | 24 |
| `Characters/SplitMouth/Attack_Camper` | 3072 × 512 | 10 | 24 |
| `Characters/SplitMouth/Disguise_Camper` | 3072 × 512 | 12 | 24 |
| `Characters/SplitMouth/Idle_Camper` | 3072 × 512 | 12 | 24 |
| `Characters/SplitMouth/Move_Camper` | 3072 × 512 | 12 | 24 |
| `Characters/SplitMouth/Reveal_Camper` | 3072 × 512 | 14 | 24 |
| `Characters/SplitMouth/Tell_Camper` | 3072 × 512 | 10 | 24 |
| `Characters/SplitMouth/Walk_Camper` | 3072 × 512 | 12 | 24 |
| `Characters/Tendril/Attack_A` | 3072 × 512 | 10 | 24 |
| `Characters/Tendril/Attack_B` | 3072 × 512 | 10 | 24 |
| `Characters/Tendril/Disguise_A` | 3072 × 512 | 12 | 24 |
| `Characters/Tendril/Disguise_B` | 3072 × 512 | 12 | 24 |
| `Characters/Tendril/Idle_A` | 3072 × 512 | 12 | 24 |
| `Characters/Tendril/Idle_B` | 3072 × 512 | 12 | 24 |
| `Characters/Tendril/Move_A` | 3072 × 512 | 12 | 24 |
| `Characters/Tendril/Move_B` | 3072 × 512 | 12 | 24 |
| `Characters/Tendril/Parts` | 512 × 512 | 6 |  |
| `Characters/Tendril/Reveal_A` | 3072 × 512 | 14 | 24 |
| `Characters/Tendril/Reveal_B` | 3072 × 512 | 14 | 24 |
| `Characters/Tendril/Tell_A` | 3072 × 512 | 10 | 24 |
| `Characters/Tendril/Tell_B` | 3072 × 512 | 10 | 24 |
| `Greybox/ExitGlow` | 256 × 512 | 整张 |  |
| `Greybox/White` | 128 × 128 | 整张 |  |
| `Mechanisms/Checkpoint_Ch1` | 256 × 192 | 2 |  |
| `Mechanisms/Checkpoint_Ch2` | 256 × 512 | 2 |  |
| `Mechanisms/Checkpoint_Ch5` | 256 × 192 | 2 |  |
| `Mechanisms/Spikes_City` | 384 × 128 | 3 |  |
| `UI/Clue_Paper` | 960 × 660 | 整张 |  |
