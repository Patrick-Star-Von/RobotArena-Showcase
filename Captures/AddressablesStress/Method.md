# RobotArena 敌人加载与刷怪压力测试方法

[实验结果](Report.md) · [分进程统计](trials.csv) · [逐轮记录](waves.csv)

## 三组配置

| 组别 | 场景中直接引用的敌人 | 运行时加载方式 | 进入战斗后新增的包 |
|---|---:|---|---:|
| D · 直接引用 | 3 | 随 Battle 场景加载 | 0 |
| A · 独立分包 | 0 | 对三个预制体依次调用 LoadAssetAsync | 4 |
| B · 共享分包 | 0 | 与 A 相同，共享资源另打一个包 | 5 |

A 和 B 的个数都包含 Unity 内置着色器包。B 使用正式工程的 [12 项共享资源的分组方案](../AddressablesBenchmark/AddressablesBenchmarkReport.md)。A 组仅在隔离副本中移除共享组配置，D 组进一步取消敌人分包，把三种预制体交回场景直接引用。D 保留了 Addressables 插件，计时包含加载直接引用资源所需的场景切换。三组可执行程序的游戏逻辑程序集校验值见 [builds.csv](builds.csv)。

测试问题分成两个。用 D 和 B 比较当前项目引入本地 Addressables 的整体影响，用 A 和 B 比较提取共享依赖的影响。未测网络下载、包版本更新或单独一个敌人按需加载的情况。

## 测试环境

Unity 2022.3.62f3c1，Addressables 1.22.3，Windows x64 Development Build，Direct3D 11，1920 × 1080，i5-13490F，RTX 4070。独立进程，关闭 VSync，目标帧率 60，关闭声音输出。启动顺序为 D1 → A1 → B1 → A2 → B2 → D2 → B3 → D3 → A3，各组均在第一、第二、第三位出现一次。试跑不计入结果。没有清空操作系统的磁盘缓存，因此数据代表本机重复启动时的表现。

## 单个进程的步骤

1. 主菜单稳定后记录内存，调用真实的 `MainMenu.StartGame()`。在临时副本中给 `BattleManager` 的加载和预热前后插入 Stopwatch 计时点。
2. 取三种敌人各一份预制体。D 从场景字段直接取得。A、B 按机器人、傀儡、狙击兵顺序依次加载并持有 3 个句柄。三组都调用原有的 `PrewarmEnemies()`，校验池里有 20 个停用的实例，记录它们的实例 ID。
3. 跳过强化选卡，关闭玩家控制。保留实际 Battle 场景与 NavMesh，找到 20 个有效且不重叠的刷新点。一次性激活 20 只，执行一次完整死亡与回收作为暖身。首次激活耗时单独统计。
4. 正式测量做 6 对波次，每对包含一次同帧生成 20 只和一次每帧 4 只。奇数对先集中后分帧，偶数对顺序相反。每波为 10 只机器人、5 只机械傀儡、5 只狙击兵。每次重置随机种子，复用原有 `TryGetSpawnPosition`、`Spawn`、`PoolManager.Get` 和敌人的重置逻辑。
5. 每波发完后继续采 12 帧，期间保留 AI、动画、寻路和渲染。检查 20 个存活实例的类型、实例 ID、血量和导航，再调用 `Health.TakeDamage` 统一施加致死伤害。只有死亡、溶解等待阶段临时使用 5 倍游戏时间，用于缩短等待，刷怪和采样阶段都为正常速度。每波结束确认 20 个原实例全部回池。
6. 最后返回主菜单，检查敌人实例、载入句柄和战斗新增的资源包都已清空。共 9 个进程，每个进程 13 波，其中 1 波为暖身。正式测量共 108 波、2,160 次激活，另有 180 次暖身激活。

## 指标如何计算

| 指标 | 口径 |
|---|---|
| readyMs | 从调用主菜单开始游戏到 20 个对象预热完成的墙钟时间，包括场景切换和异步等待 |
| sceneToLoaderMs | 从调用主菜单到进入 BattleManager 的加载步骤，包括场景切换、直接引用加载和其他启动逻辑 |
| loaderMs | 加载步骤的墙钟时间。D 跳过异步分支，接近 0，资源读取成本在前一段里 |
| prewarmMs | 预热函数同步执行的耗时。三段之和与 readyMs 的微小差别来自校验及计时点位置 |
| maxUpdateGapMs | 从开始游戏起到预热完成后再等待两帧，记录最长 Update 间隔。首段从调用点起算。包含渲染和等待，不能当成 CPU 纯执行时间 |
| peakMs | 某一波中，每帧同步执行刷新点选择和生成函数所花时间的最大值。集中模式测一次，分帧模式取五次中的最大值 |
| sumMs | 一波所有生成批次同步耗时之和，不含跨帧等待时间 |
| frameGC | 用 ProfilerRecorder 读取 GC Allocated In Frame，累计刷怪开始到最后一批后两帧的所有托管分配，单位 B。包括该窗口内其他脚本的分配，不代表触发了 GC 回收 |
| activeMemory | 每波刷完后的最后 5 个采样帧中，Profiler.GetTotalAllocatedMemoryLong 的中位数。内存是 Unity 已分配值，不等同进程工作集或整机显存 |
| maxGapMs、maxThreadMs | 刷怪及后续两帧的帧间隔峰值、Profiler 主线程帧时间峰值，均可能受帧率上限和渲染等待影响 |

每个模式先求每个独立进程 6 波的中位数，再求同组 3 个进程的中位数。极端波次另外报告。首次加载只有每组 3 个独立进程，差异接近运行波动时不推断稳定收益。

预热、暖身及最后回池后的稳定内存，均在主动清理未使用资源、调用 GC.Collect、等待 30 帧后，再取 31 帧中位数。仅在采样程序中执行清理。20 只敌人活动期不强制清理。不同阶段的值不能直接视为泄漏量。

## 数据索引

- [summary.csv](summary.csv) 按组汇总。burst 代表同帧刷 20 只，split 代表每帧 4 只。带 worstPeakMs 的汇总列为各进程最差波次的中位数。
- [trials.csv](trials.csv) 各进程统计，[waves.csv](waves.csv) 各波次统计。wave=0 为首次激活，wave=1 至 6 是配对序号。
- [entryframes.csv](entryframes.csv) 进场间隔，[frames.csv](frames.csv) 逐帧计时、分配和内存，[memory.csv](memory.csv) 各阶段内存，单位为字节。mainNs 单位为纳秒。scopeAlloc 是单线程分配读数，在本次 Mono 测试中始终为 0，结论采用有效的 frameAlloc。
- [builds.csv](builds.csv) 构建结果和程序集校验值，[bundles.csv](bundles.csv) 逐包大小，[verification.txt](verification.txt) 各次运行的设备、实例数和回收结果。
