# RobotArena

> **美术素材说明**　本项目已购买第三方美术素材的使用许可，但未获得单独分发原始素材的授权。因此，公开源码中不包含这些模型、贴图和动画的源文件。

**[下载 Windows x64 试玩版 · v1.1.0](https://github.com/Patrick-Star-Von/RobotArena-Showcase/releases/download/v1.1.0/RobotArena-Windows-x64.zip)**　·　[实机录像 · 1 分 05 秒 · 9 MB](https://raw.githubusercontent.com/Patrick-Star-Von/RobotArena-Showcase/main/Captures/RobotArena-Gameplay.mp4)　·　[下载 1080p 原片](https://github.com/Patrick-Star-Von/RobotArena-Showcase/releases/download/v1.1.0/RobotArena-Gameplay-1080p.mp4)　·　[性能实验与数据](Captures/README.md)

[![第三波实战片段 · 斧击、狙击预警与机械傀儡](Captures/RobotArena-Combat.webp)](https://raw.githubusercontent.com/Patrick-Star-Von/RobotArena-Showcase/main/Captures/RobotArena-Gameplay.mp4)

<sub>点击动图打开完整录像。00:07 第一波近战　·　00:26 利用掩体周旋　·　00:41 选择强化　·　00:47 机械傀儡与狙击兵夹击</sub>

下载 ZIP 后完整解压，双击 `RobotArena.exe` 即可开始游戏，无需安装 Unity。

基于 Unity URP 的 Windows 第三人称 Roguelite 动作游戏客户端实习作品。玩家在科幻竞技场中与多种敌人交战，每波开始前从随机强化中选择两项，清空全部波次后获胜。

![RobotArena 实际战斗画面](Captures/RobotArena-Gameplay.png)

## 主要功能

- **角色与战斗**　CharacterController 移动、玩家逻辑状态机、攻击动画事件、连招、受击硬直、击退、霸体、四向受击动画及武器切换。
- **敌人 AI**　NavMesh 寻路、视野与奔跑感知、机器人与机械傀儡的近战攻击、狙击兵瞄准与可躲避弹道、死亡溶解。
- **Roguelite 强化**　开局及每波前随机三选二，数值强化通过 PlayerStats 生效，半血增伤及击杀回血通过可重建的命中结算链处理。
- **战斗流程**　Wave 配置、生成点、安全的分帧刷怪、对象池复用、胜负判定及重新开始。
- **客户端系统**　Unity Input System 改键及保存、UGUI 与暂停菜单、Audio Mixer 音量设置、Cinemachine 震动、武器拖尾和伤害数字。

## 运行方式

- Unity **2022.3.62f3c1**，URP 14.0.12，Windows x64。
- 公开仓库未收录完整场景、预制体、第三方插件源码及自动生成的输入类，无法作为完整 Unity 工程直接运行。请使用上方的 Windows 试玩包，并保留解压后的目录结构。
- 默认操作为 WASD 移动、Shift 奔跑、鼠标转动镜头、左键攻击、Esc 暂停。可在游戏设置中改键和调节音量。

## 代码导航

| 模块 | 主要入口 |
| --- | --- |
| 玩家状态机 | [Player](Assets/Code/Player/Player.cs)、[PlayerAttackState](Assets/Code/Player/PlayerAttackState.cs) |
| 战斗与伤害 | [PlayerCombat](Assets/Code/Player/PlayerCombat.cs)、[Weapon](Assets/Code/Combat/Weapon.cs)、[Health](Assets/Code/Combat/Health.cs) |
| 强化与命中结算 | [WaveUpgrades](Assets/Code/Mgrs/WaveUpgrades.cs)、[PlayerStats](Assets/Code/Player/PlayerStats.cs)、[IHitResolver](Assets/Code/Combat/IHitResolver.cs) |
| 敌人 AI | [Enemy](Assets/Code/Enemy/Enemy.cs)、[EnemySniper](Assets/Code/Enemy/EnemySniper.cs) |
| 对象池与战斗波次 | [PoolManager](Assets/Code/Mgrs/PoolManager.cs)、[BattleManager](Assets/Code/Mgrs/BattleManager.cs) |
| 输入与界面 | [InputManager](Assets/Code/Player/InputManager.cs)、[UI](Assets/Code/UI) |

## 战斗系统

[攻击状态](Assets/Code/Player/PlayerAttackState.cs)的计时器与动画使用同一攻速倍率。攻击窗口打开时，[武器](Assets/Code/Combat/Weapon.cs#L41-L54)用集合记录已经命中的目标，避免一次挥击对同一敌人重复结算。受击或死亡打断攻击时，退出状态会关闭碰撞判定和拖尾。

选到「绝境反击」和「击杀回血」后，一次命中可以同时触发两种效果。假设玩家生命为 40/100，进入效果链的伤害为 20 点。半血以下先增伤 90%，这一击打出 38 点伤害。如果击杀目标，玩家再回复 15 点生命，下一击会按 55/100 重新判断增伤条件。

[强化抽取与应用](Assets/Code/Mgrs/WaveUpgrades.cs) · [重建结算链](Assets/Code/Player/PlayerCombat.cs#L51-L74) · [低血量增伤](Assets/Code/Combat/LowHealthBonus.cs) · [击杀回血](Assets/Code/Combat/HealOnKill.cs) · [生命与死亡事件](Assets/Code/Combat/Health.cs)

## 敌人刷新

正式关卡三波分别生成 **3、6、5** 只敌人，每帧最多激活 4 只。敌人生命归零时退出存活名单，死亡动画和溶解结束后才回到对象池。[生成、死亡与回收代码](Assets/Code/Mgrs/BattleManager.cs#L266-L285) · [正式场景验证记录](Captures/BattleSpawnValidation/Report.md)

## 性能优化与对照实验

### Unity Profiler 与对象池优化

使用真实预制体、Windows Development Build 与 Unity Profiler 进行对象池压力测试。表中为各组多轮实测的中位数。

| 测试对象 | 优化前 | 优化后 | 耗时降幅 |
| --- | ---: | ---: | ---: |
| 单发子弹生成与发射 | 57.83 μs | 18.73 μs | 67.6% |
| 同帧生成 20 只机器人 | 11.80 ms | 8.76 ms | 25.8% |
| 同帧生成 20 只机械傀儡 | 10.95 ms | 9.23 ms | 15.7% |
| 同帧生成 20 只狙击兵 | 17.18 ms | 10.05 ms | 41.5% |
| 20 只机器人分帧生成（1920×1080） | 9.17 ms | 2.79 ms | 单帧峰值 69.6% |

池化后，三类敌人的初始化 GC Alloc 分别降低 76.2%、93.1%、79.4%。子弹压力测试中 30 秒 GC Alloc 由 840,000 B 降至 0 B。后续细分计时定位到 SetActive 与 Animator 重置的开销，并验证了分帧、回调、组件缓存、层级、SetParent 与首次激活预热六种策略。

分帧生成已接入正式 BattleManager。默认每帧最多生成 4 只敌人，正式场景两轮完整流程验证通过，第二波实际为 4+2，第三波为 4+1。以上数据来自独立压力测试或正式场景验证，测试条件与限制详见报告。

| 性能专题 | 阅读报告 |
| --- | --- |
| 子弹对象池 | [PoolBenchmarkReport](Captures/PoolBenchmark/PoolBenchmarkReport.md) |
| 三种敌人对象池 | [EnemyPoolBenchmarkReport](Captures/EnemyPoolBenchmark/EnemyPoolBenchmarkReport.md) |
| 机器人生成耗时分解 | [RobotSpawnBreakdownReport](Captures/EnemyPoolBreakdown/RobotSpawnBreakdownReport.md) |
| Animator.Rebind 对照 | [RebindComparisonReport](Captures/RebindComparison/RebindComparisonReport.md) |
| 六项激活优化 | [ActivationOptimizationReport](Captures/ActivationOptimization/ActivationOptimizationReport.md) |
| 正式战斗验证 | [BattleSpawnValidation](Captures/BattleSpawnValidation/Report.md) |

![子弹实验](Captures/PoolBenchmark/pool-comparison.png)

![敌人实验](Captures/EnemyPoolBenchmark/enemy-pool-comparison.png)

### Addressables 资源管理与异步预热

开局只加载第一波需要的机器人。当前波全部刷出后，[BattleManager](Assets/Code/Mgrs/BattleManager.cs) 提前加载下一波的敌人，[PoolManager](Assets/Code/Mgrs/PoolManager.cs) 用 `Object.InstantiateAsync` 批量创建缺少的实例。

- **资源分包**　用 Build Layout 检查跨包重复依赖，将三种敌人共用的 12 项资源提取到 `EnemyShared`，三个预制体各自独立打包。
- **加载与释放**　波次通过 `AssetReferenceGameObject` 引用敌人预制体。按 GUID 复用加载句柄，直到退出战斗再统一释放。
- **对象池容量**　提前准备时计入已借出的实例，下一波选卡前再检查空闲数量。如果上一波敌人还在溶解，就异步补齐缺口，避免在刷怪时集中创建。

#### 共享资源分包对比

两组都使用 Addressables，只改变资源分组。体积统计覆盖全部本地 AssetBundle，内存取开局选卡时的中位数。

| 指标 | 独立分包 | 提取共享依赖 | 降幅 |
| --- | ---: | ---: | ---: |
| 跨包重复资源文件 | 13 | 0 | 100% |
| 本地 AssetBundle 总体积 | 7.04 MiB | 5.89 MiB | 16.3% |
| 开局纹理内存 | 19.27 MiB | 16.48 MiB | 14.5% |

#### 同时准备20个敌人的压力测试

**异步实例化对比**　预制体已加载，每轮从空池开始，创建 20 只机器人并入池。使用 Windows x64 Development Build，1920 × 1080，目标 60 FPS。共 128 轮正式实验，累计创建 2,560 个实例。

| 实例化方式 | 总预热耗时中位数 | 单帧主线程预热峰值中位数 |
| --- | ---: | ---: |
| 同帧同步创建 20 只 | 5.85 ms | 5.85 ms |
| 每帧同步创建 1 只 | 317.33 ms | 0.91 ms |
| 异步批量创建 20 只 | 18.79 ms | 2.24 ms |

与同帧同步创建相比，异步批量创建的单帧主线程预热峰值降低 **61.7%**。与每帧创建 1 只相比，预热等待时间缩短 **94.1%**。因此项目在上一波战斗期间异步准备下一波，给实例化留出时间。

本机 Unity 的默认整合预算为 2 ms，与显式设置 2 ms 的实验组配置相同，表中合并这两组的 64 轮样本。上述耗时仅覆盖预热阶段，完整进场还包括场景加载、资源读取和界面初始化。

#### 性能报告与原始数据

- [共享依赖提取与重复资源分析](Captures/AddressablesBenchmark/AddressablesBenchmarkReport.md)
- [直接引用、独立分包与共享分包压力测试](Captures/AddressablesStress/Report.md)
- [按波次加载与每帧预热 1 只的对照实验](Captures/WavePreload/Report.md)
- [四种实例化方案对照实验](Captures/InstantiateBenchmark/Report.md) · [汇总 CSV](Captures/InstantiateBenchmark/summary.csv) · [逐帧 CSV](Captures/InstantiateBenchmark/frames.csv)

### 实验数据与采样脚本

[性能实验与数据](Captures/README.md) 汇总了测试环境、对照结果、图表及 CSV。各项实验分别测量预热、生成或回收阶段的耗时，单个阶段的降幅不能直接换算为整场游戏的帧率提升。

公开仓库提供[子弹和敌人采样脚本](Assets/Code/Benchmarks)与 [Windows 测试构建入口](Assets/Editor)。Unity Profiler 原始二进制采样、独立测试工程及完整运行日志未公开。

## 素材和仓库范围

本仓库展示 v1.1.0 的核心源码、实机录像及实验数据。第三方素材及插件的权利归各自权利人所有。可从 [Releases](https://github.com/Patrick-Star-Von/RobotArena-Showcase/releases/tag/v1.1.0) 下载 Windows 试玩包或 1080p 实机录像。
