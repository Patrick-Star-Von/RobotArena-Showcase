# RobotArena

> **美术素材说明**　本项目已购买第三方美术素材的使用许可，但未获得单独分发原始素材的授权。因此，公开源码中不包含这些模型、贴图和动画的源文件。

**[下载 Windows x64 试玩版 · v1.1.0](https://github.com/Patrick-Star-Von/RobotArena-Showcase/releases/download/v1.1.0/RobotArena-Windows-x64.zip)**　·　[实机录像 · 1 分 05 秒 · 9 MB](https://raw.githubusercontent.com/Patrick-Star-Von/RobotArena-Showcase/main/Captures/RobotArena-Gameplay.mp4)　·　[下载 1080p 原片](https://github.com/Patrick-Star-Von/RobotArena-Showcase/releases/download/v1.1.0/RobotArena-Gameplay-1080p.mp4)　·　[性能实验与数据](Captures/README.md)

Unity 第三人称 Roguelite 动作游戏。每波开战前，从三张随机强化卡中选两张。用战斧连击对付近身的机器人，借掩体避开狙击弹，在第三波迎战机械傀儡。

[![第三波实战片段 · 斧击、狙击预警与机械傀儡](Captures/RobotArena-Combat.webp)](https://raw.githubusercontent.com/Patrick-Star-Von/RobotArena-Showcase/main/Captures/RobotArena-Gameplay.mp4)

<sub>点击动图下载完整轻量版。00:07 第一波近战　·　00:26 利用掩体周旋　·　00:41 选择强化　·　00:47 机械傀儡与狙击兵夹击</sub>

## 试玩与操作

完整解压 `RobotArena-Windows-x64.zip`，双击 `RobotArena.exe` 即可运行，无需安装 Unity。请保留解压后的目录结构。

WASD 移动，Shift 奔跑，鼠标转动视角，连续点击左键接续攻击，Esc 暂停。设置菜单支持改键与音量调整。

## 从一次命中读懂战斗系统

[攻击状态](Assets/Code/Player/PlayerAttackState.cs)的计时器与动画使用同一攻速倍率。攻击窗口打开时，[武器](Assets/Code/Combat/Weapon.cs#L41-L54)用集合记录已经命中的目标，避免一次挥击对同一敌人重复结算。受击或死亡打断攻击时，退出状态会关闭碰撞判定和拖尾。

选到「绝境反击」和「击杀回血」后，一次命中可以同时触发两种效果。假设玩家生命为 40/100，进入效果链的伤害为 20 点。半血以下先增伤 90%，这一击打出 38 点伤害。如果击杀目标，玩家再回复 15 点生命，下一击会按 55/100 重新判断增伤条件。

[强化抽取与应用](Assets/Code/Mgrs/WaveUpgrades.cs) · [重建结算链](Assets/Code/Player/PlayerCombat.cs#L51-L74) · [低血量增伤](Assets/Code/Combat/LowHealthBonus.cs) · [击杀回血](Assets/Code/Combat/HealOnKill.cs) · [生命与死亡事件](Assets/Code/Combat/Health.cs)

## 下一波敌人什么时候准备好

正式关卡三波分别生成 **3、6、5** 只敌人，每帧最多激活 4 只。当前波刷完后，[BattleManager](Assets/Code/Mgrs/BattleManager.cs#L122-L135) 在战斗期间提前加载下一波的预制体，并由 [PoolManager](Assets/Code/Mgrs/PoolManager.cs#L50-L74) 异步补足实例。

敌人生命归零时会退出存活名单，死亡动画和溶解结束后才能回池。因此，提前准备时统计空闲和已借出的实例，下一波选卡前再按**实际空闲数**补齐缺口。[生成、死亡与回收代码](Assets/Code/Mgrs/BattleManager.cs#L266-L285) · [正式场景验证记录](Captures/BattleSpawnValidation/Report.md)

### 同时准备 20 只机器人，需要等多久？

独立 Windows 开发版使用已加载的预制体，从空池开始，四组共 128 轮。下表列出各轮完成历时和单帧主线程预热峰值的中位数。两组异步实验的实际预算均为 2 ms，合并统计。

| 实例化方式 | 完成历时 | 单帧预热峰值 |
| --- | ---: | ---: |
| 同帧同步创建 | **5.85 ms** | 5.85 ms |
| 每帧同步创建 1 只 | 317.33 ms | **0.91 ms** |
| 异步批量创建 | 18.79 ms | 2.24 ms |

异步方案比同帧创建多等约 13 ms，主线程预热峰值下降 **61.7%**。提前一波提交请求，能把这段等待安排在战斗期间。该实验只测预热阶段，不能用来推算整场帧率。

[实验方法与结果](Captures/InstantiateBenchmark/Report.md) · [逐轮数据](Captures/InstantiateBenchmark/trials.csv) · [逐帧数据](Captures/InstantiateBenchmark/frames.csv) · [全部性能报告](Captures/README.md)

## 其他源码入口

| 模块 | 实现 |
| --- | --- |
| 角色控制 | [移动、受击与霸体](Assets/Code/Player/Player.cs) · [连招与转向窗口](Assets/Code/Player/PlayerCombat.cs) · [攻击配置](Assets/Code/Combat/AttackData.cs) |
| 敌人 AI | [感知、寻路与状态重置](Assets/Code/Enemy/Enemy.cs) · [狙击瞄准与掩体检测](Assets/Code/Enemy/EnemySniper.cs) · [弹道](Assets/Code/Enemy/EnemyProjectile.cs) |
| 战斗表现 | [动态拖尾网格](Assets/Code/Combat/BladeTrail.cs) · [URP 着色器](Assets/Shaders/BladeTrail.shader) · [伤害数字](Assets/Code/UI/DamageNumber.cs) |
| 输入与界面 | [输入映射](Assets/PlayerControls.inputactions) · [改键与保存](Assets/Code/Player/InputManager.cs) · [强化面板](Assets/Code/UI/UpgradePanel.cs) · [胜负结算](Assets/Code/UI/BattleResultScreen.cs) |
| 性能测试 | [子弹和敌人采样脚本](Assets/Code/Benchmarks) · [独立构建入口](Assets/Editor) · [实机截图](Captures/RobotArena-Gameplay.png) |

## 仓库范围

本仓库展示 v1.1.0 的核心源码、实机录像及实验数据。完整工程使用 Unity 2022.3.62f3c1、URP 14、Addressables、Input System、Cinemachine、NavMesh、UGUI 和 More Mountains Feel。伤害数字脚本扩展了 Feel 的 `MMFloatingText`。

本仓库未收录完整场景、预制体、第三方插件源码及自动生成的输入类，无法作为完整 Unity 工程直接运行。请从 [Releases](https://github.com/Patrick-Star-Von/RobotArena-Showcase/releases/tag/v1.1.0) 下载 Windows 试玩包或 1080p 实机录像。第三方素材及插件的权利归各自权利人所有。
