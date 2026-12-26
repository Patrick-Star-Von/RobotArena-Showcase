# RobotArena 对象池性能对照实验

## 实验环境与负载

- Unity 2022.3.62f3c1，Windows x64 Development Build，Mono，Direct3D 11。
- Intel Core i5-13490F、NVIDIA RTX 4070，1280×720，关闭 VSync，目标与模拟帧率均为 60 FPS。
- 独立场景复用实际 SniperProjectile 预制体及 Launch、飞行、碰撞检测和拖尾清理。场景无玩家与碰撞障碍，子弹按原有 2 秒寿命回收。
- 每秒固定发射 100 发，预热 4 秒，测量 1,800 帧（30 秒模拟时间），再停止发射并等待全部回收。每轮测量 3,000 发，两组各三轮，合计 18,000 发。
- A 组 Instantiate/Destroy，B 组使用现有 PoolManager.Get/Release，B 组开始前预热 220 个实例。每轮独立进程，实际顺序 A1、B1、B2、A2、A3、B3。
- 两组每轮采样开始和结束时均有 200 个活跃子弹，排空后活跃数为 0。B 组最终均回收 220 个实例。六轮 Player 日志无 Profiler 丢帧提示或 NullReferenceException。

## 结论

在这一固定负载下，池化后单发生成及 Launch 的平均耗时（三轮中位数）从 **57.83 μs 降到 18.73 μs**，降低 **67.6%**。30 秒的托管堆分配量由 **840,000 B（820.31 KiB）降到 0 B**。

![实测生成耗时与 GC 分配](pool-comparison.png)

## 三轮中位数对比

| 指标 | A Instantiate/Destroy | B PoolManager |
|---|---:|---:|
| 每发生成 + Launch 平均耗时 | 57.83 μs | 18.73 μs |
| 回收入口平均耗时 | 8.61 μs | 16.54 μs |
| 30 秒 GC Alloc | 840,000 B | 0 B |
| GC.CollectionCount(0) 增量 | 5 | 0 |
| Total Used Memory 每轮均值 | 88.67 MiB | 88.45 MiB |
| Total Used Memory 每轮峰值 | 88.89 MiB | 88.45 MiB |
| 实际墙钟帧时间 P95 | 16.921 ms | 16.937 ms |
| Main Thread 采样 P95 | 16.684 ms | 16.685 ms |

220 个实例的初始化预热耗时中位数为 3.10 ms，预热前后 Unity 已分配内存计数差值约 0.95 MiB。

## 每轮数据

| 轮次 | 生成 μs/发 | 回收入口 μs/次 | GC Alloc（B） | GC 次数 | 平均内存（MiB） | P95 帧时间（ms） |
|---|---:|---:|---:|---:|---:|---:|
| A1_Instantiate | 59.26 | 8.61 | 840,000 | 5 | 88.67 | 16.914 |
| B1_Pool | 18.73 | 16.54 | 0 | 0 | 88.45 | 16.940 |
| B2_Pool | 19.27 | 17.24 | 0 | 0 | 88.45 | 16.937 |
| A2_Instantiate | 55.95 | 8.79 | 840,000 | 5 | 88.67 | 16.934 |
| A3_Instantiate | 57.83 | 8.43 | 840,000 | 5 | 88.67 | 16.921 |
| B3_Pool | 18.02 | 16.15 | 0 | 0 | 88.45 | 16.876 |

## 指标解释与限制

- Spawn 耗时由 Stopwatch 记录当帧生成及 Launch 的累计耗时，再除以实际发射数，两组执行相同的 Launch。Profiler Timeline 也记录了 PoolBenchmark.Spawn。
- 回收计时来自 EnemyProjectile.Recycle 标记。A 组的回收入口先检查池归属，随后提交 Destroy。Destroy 的实际销毁可在之后发生，因此入口计时不能完整代表其销毁成本。B 组的 Release 当场执行停用、清理与归还。两组标记都保留在原始记录里，计数会受录制边界影响。
- GC Alloc 是 Unity Profiler 的托管堆分配计数器，0 B 表示本次测量期间未观察到托管堆分配。GC.CollectionCount(0) 是运行时提供的回收次数差值。
- Total Used Memory 采用 Unity Profiler 计数器，包含测试场景及分析环境的已使用内存，不能直接当成整个 RobotArena 的 Windows 进程内存。预热时的内存差值单独记录，并非整个游戏的内存增量。
- 目标帧率固定为 60，Main Thread 计时包含等待，整帧 P95 基本受帧率限制。不能据此宣称 FPS 提升。帧时间 P95 统计排除首个分析计数器启动帧。
- 本实验是高频子弹的独立压力测试，收益不应直接外推到正常的三波战斗，也不涵盖所有对象类型。

## 公开数据

[六轮汇总](summary.csv) · [逐帧数据](Results) · [采样脚本](../../Assets/Code/Benchmarks/PoolBenchmark.cs) · [构建入口](../../Assets/Editor/PoolBenchmarkBuild.cs)
