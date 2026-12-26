# RobotArena 性能实验

[返回项目首页](../README.md) · [Windows 试玩版](https://github.com/Patrick-Star-Von/RobotArena-Showcase/releases/tag/v1.1.0)

正式战斗每波有 3、6、5 只敌人。下方的 20 只敌人和每秒 100 发子弹是独立压力测试。除标明编辑器验证的项目外，主要对照实验使用 Windows x64 Development Build。具体分辨率、计时范围及样本数见各篇报告。

## 对象池省下了什么

| 研究问题 | 观察结果 | 数据 |
| --- | --- | --- |
| [高频发射是否需要池化？](PoolBenchmark/PoolBenchmarkReport.md) | 每发生成与发射耗时从 57.83 降至 18.73 μs。30 秒采样窗口的托管分配从 840,000 B 降至 0 B。 | [6 轮](PoolBenchmark/summary.csv) |
| [三类敌人复用的收益一样吗？](EnemyPoolBenchmark/EnemyPoolBenchmarkReport.md) | 同帧生成 20 只时，机器人、傀儡、狙击兵耗时分别下降 25.8%、15.7%、41.5%。 | [18 轮](EnemyPoolBenchmark/summary.csv) |
| [出池后时间花在哪里？](EnemyPoolBreakdown/RobotSpawnBreakdownReport.md) | 代表轮次中，激活与动画重置合计占批量生成耗时的 74.6%。 | [标记分解](EnemyPoolBreakdown/breakdown.csv) |
| [是否值得移除 Animator.Rebind？](RebindComparison/RebindComparisonReport.md) | 机器人的动画重置耗时下降 71.2%，整批刷新从 8.066 变为 8.084 ms，正式实现保留了 Rebind。 | [耗时](RebindComparison/summary.csv) · [姿态对照](RebindComparison/pose-comparison.csv) |
| [六种激活优化哪种能降低单帧峰值？](ActivationOptimization/ActivationOptimizationReport.md) | 改为每帧最多激活 4 只，20 只机器人的生成峰值从 9.17 降至 2.79 ms，累计工作时间有所增加。 | [36 轮](ActivationOptimization/Results/waves.csv) |
| [分帧生成会提前判定清场吗？](BattleSpawnValidation/Report.md) | 编辑器正式场景两次自动化验证通过。第二波先生成 4 只，暂停后恢复，再生成 2 只。 | [生成帧](BattleSpawnValidation/perf-frames.csv) |

![子弹生成耗时与托管分配](PoolBenchmark/pool-comparison.png)

## 资源何时加载，实例何时创建

四组研究按项目演进顺序排列。早期测试采用全量预热，v1.1.0 使用按波加载和异步批量创建。

| 研究问题 | 观察结果 | 数据 |
| --- | --- | --- |
| [如何减少资源包重复？](AddressablesBenchmark/AddressablesBenchmarkReport.md) | 提取 12 项共享依赖后，跨包重复文件从 13 降至 0，本地 AssetBundle 合计缩小 16.3%。 | [分包对照](AddressablesBenchmark/summary.csv) |
| [直接引用和分包的代价是什么？](AddressablesStress/Report.md) | 三类敌人全量预热时，直接引用进场更快。共享分包改善了独立分包的体积与等待时间。 | [9 次运行](AddressablesStress/trials.csv) |
| [能否把准备工作移到上一波？](WavePreload/Report.md) | 在脚本化战斗中测量选卡等待、换波峰值和未回池实例。该实验每帧同步预热 1 只。 | [逐波记录](WavePreload/waves.csv) |
| [异步批量创建如何取舍？](InstantiateBenchmark/Report.md) | 20 只机器人从空池到可借出耗时 18.79 ms，主线程预热峰值为 2.24 ms。 | [128 轮](InstantiateBenchmark/trials.csv) · [逐帧记录](InstantiateBenchmark/frames.csv) |

![三类敌人批量生成与托管分配](EnemyPoolBenchmark/enemy-pool-comparison.png)

## 数据范围

公开资料包括实验条件、结果表、采样脚本选段和 CSV。独立工程副本、第三方预制体、Profiler 二进制及完整运行日志不在本仓库中。各实验测量的预热、生成、回收和整帧区间不同，不应将各项降幅相加。
