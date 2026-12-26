using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;
using Stopwatch = System.Diagnostics.Stopwatch;

// 每次进程只测一种敌人、一种生成模式, 消除不同敌人共享池的干扰。
public class EnemyPoolBenchmark : MonoBehaviour
{
    public GameObject robotPrefab;
    public GameObject golemPrefab;
    public GameObject sniperPrefab;

    const int BatchSize = 20;
    const int Fps = 60;
    const int SampleFrames = 8 * Fps;
    const int SpawnFrame = 10;
    const int KillFrame = SpawnFrame + Fps / 2;
    const int WarmupLimit = 12 * Fps;
    static readonly ProfilerMarker SpawnMarker = new(ProfilerCategory.Scripts, "EnemyPoolBenchmark.SpawnBatch");
    static readonly ProfilerMarker KillMarker = new(ProfilerCategory.Scripts, "EnemyPoolBenchmark.KillBatch");

    readonly Enemy[] enemies = new Enemy[BatchSize];
    readonly Vector3[] positions = new Vector3[BatchSize];
    GameObject prefab;
    bool usePool;
    int recycled;
    Action onRecycled;
    NavMeshData navigationData;
    NavMeshDataInstance navigationInstance;

    struct FrameSample
    {
        public int frame;
        public int recycled;
        public double spawnMs;
        public double killMs;
        public double wallMs;
        public long mainThreadNs;
        public long gcAllocatedBytes;
        public long totalUsedBytes;
        public long gcUsedBytes;
    }

    IEnumerator Start()
    {
        string output = Argument("--benchmark-output=");
        string enemyType = Argument("--enemy-type=");
        string mode = Argument("--benchmark-mode=");
        prefab = enemyType == "robot" ? robotPrefab : enemyType == "golem" ? golemPrefab : enemyType == "sniper" ? sniperPrefab : null;
        if (string.IsNullOrEmpty(output) || prefab == null || (mode != "pool" && mode != "instantiate"))
        {
            Fail("Specify benchmark-output, enemy-type (robot/golem/sniper) and benchmark-mode (pool/instantiate).");
            yield break;
        }
        if (PoolManager.Instance == null || PlayerManager.Instance == null || PlayerManager.Instance.Player == null)
        {
            Fail("Missing PoolManager or passive player target.");
            yield break;
        }

        usePool = mode == "pool";
        Directory.CreateDirectory(output);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Fps;
        Application.runInBackground = true;
        Time.captureFramerate = Fps;
        Time.timeScale = 1f;
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        AudioListener.pause = true;
        onRecycled = CountRecycle;

        if (!BuildNavigation())
        {
            Fail("Could not create the navigation mesh or locate all spawn points.");
            yield break;
        }

        var frames = new FrameSample[SampleFrames];
        yield return null;
        long beforePrewarm = Profiler.GetTotalAllocatedMemoryLong();
        long prewarmStart = Stopwatch.GetTimestamp();
        if (usePool) PoolManager.Instance.Prewarm(prefab, BatchSize);
        double prewarmMs = ElapsedMs(prewarmStart);
        long afterPrewarm = Profiler.GetTotalAllocatedMemoryLong();

        // 暖身波确保各方案都执行过一次实际死亡流程，资源及公共伤害数字池已就绪。
        UnityEngine.Random.InitState(1729);
        recycled = 0;
        SpawnBatch();
        if (!ValidateSpawn()) { Fail("Warmup spawn failed."); yield break; }
        for (int i = 0; i < Fps / 2; i++) yield return null;
        if (!KillBatch()) { Fail("Warmup death failed."); yield break; }
        int warmupFrames = 0;
        while (recycled < BatchSize && warmupFrames < WarmupLimit)
        {
            warmupFrames++;
            yield return null;
        }
        yield return null;
        yield return null;
        if (recycled != BatchSize || FindObjectsOfType<Enemy>().Length != 0)
        {
            Fail("Warmup did not fully recycle all enemies.");
            yield break;
        }

        recycled = 0;
        UnityEngine.Random.InitState(1729);
        Profiler.maxUsedMemory = 64 * 1024 * 1024;
        Profiler.logFile = Path.Combine(output, "profile.raw");
        Profiler.enableBinaryLog = true;
        Profiler.enabled = true;

        using (var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1))
        using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1))
        using (var memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 1))
        using (var gcUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory", 1))
        {
            int collectionsStart = GC.CollectionCount(0);
            int completedFrame = -1;
            double spawnMs = 0d;
            double killMs = 0d;
            long measurementStart = Stopwatch.GetTimestamp();
            for (int frame = 0; frame < SampleFrames; frame++)
            {
                long frameStart = Stopwatch.GetTimestamp();
                if (frame == SpawnFrame)
                {
                    spawnMs = SpawnBatch();
                    if (!ValidateSpawn()) { Fail("Measured spawn failed."); yield break; }
                }
                if (frame == KillFrame)
                {
                    long killStart = Stopwatch.GetTimestamp();
                    if (!KillBatch()) { Fail("Measured death failed."); yield break; }
                    killMs = ElapsedMs(killStart);
                }
                yield return null;
                if (recycled == BatchSize && completedFrame < 0) completedFrame = frame;
                frames[frame] = new FrameSample
                {
                    frame = frame,
                    recycled = recycled,
                    spawnMs = frame == SpawnFrame ? spawnMs : 0d,
                    killMs = frame == KillFrame ? killMs : 0d,
                    wallMs = ElapsedMs(frameStart),
                    mainThreadNs = Read(main),
                    gcAllocatedBytes = Read(gc),
                    totalUsedBytes = Read(memory),
                    gcUsedBytes = Read(gcUsed)
                };
            }
            double elapsed = ElapsedMs(measurementStart);
            int collections = GC.CollectionCount(0) - collectionsStart;
            Profiler.enabled = false;
            Profiler.enableBinaryLog = false;
            Profiler.logFile = "";
            int activeAfter = FindObjectsOfType<Enemy>().Length;
            int pooledAfter = PoolManager.Instance.GetComponentsInChildren<Enemy>(true).Length;
            if (completedFrame < 0 || recycled != BatchSize || activeAfter != 0 || pooledAfter != (usePool ? BatchSize : 0))
            {
                Fail($"Incomplete death cycle: recycled={recycled}, active={activeAfter}, pooled={pooledAfter}.");
                yield break;
            }

            WriteFrames(output, frames);
            var metadata = new StringBuilder();
            metadata.AppendLine("enemy=" + enemyType);
            metadata.AppendLine("mode=" + mode);
            metadata.AppendLine("unity=" + Application.unityVersion);
            metadata.AppendLine("cpu=" + SystemInfo.processorType);
            metadata.AppendLine("gpu=" + SystemInfo.graphicsDeviceName);
            metadata.AppendLine("graphics_api=" + SystemInfo.graphicsDeviceType);
            metadata.AppendLine("resolution=" + Screen.width + "x" + Screen.height);
            metadata.AppendLine("simulation_fps=" + Fps);
            metadata.AppendLine("sample_frames=" + SampleFrames);
            metadata.AppendLine("spawn_frame=" + SpawnFrame);
            metadata.AppendLine("kill_frame=" + KillFrame);
            metadata.AppendLine("measured_spawns=" + BatchSize);
            metadata.AppendLine("spawn_batch_ms=" + Format(spawnMs));
            metadata.AppendLine("kill_batch_ms=" + Format(killMs));
            metadata.AppendLine("prewarm_ms=" + Format(prewarmMs));
            metadata.AppendLine("prewarm_bytes_before=" + beforePrewarm);
            metadata.AppendLine("prewarm_bytes_after=" + afterPrewarm);
            metadata.AppendLine("death_complete_frame=" + completedFrame);
            metadata.AppendLine("recycled=" + recycled);
            metadata.AppendLine("active_after_drain=" + activeAfter);
            metadata.AppendLine("pooled_after_drain=" + pooledAfter);
            metadata.AppendLine("elapsed_wall_ms=" + Format(elapsed));
            metadata.AppendLine("gc_generation0_collections=" + collections);
            File.WriteAllText(Path.Combine(output, "metadata.txt"), metadata.ToString());
        }

        Debug.Log("EnemyPoolBenchmark completed: " + output);
        Application.Quit();
    }

    bool BuildNavigation()
    {
        var source = new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.Box,
            transform = Matrix4x4.TRS(new Vector3(0f, -0.1f, 0f), Quaternion.identity, Vector3.one),
            size = new Vector3(40f, 0.2f, 40f),
            area = 0
        };
        var settings = NavMesh.GetSettingsByID(prefab.GetComponent<NavMeshAgent>().agentTypeID);
        navigationData = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> { source },
            new Bounds(Vector3.zero, new Vector3(44f, 8f, 44f)), Vector3.zero, Quaternion.identity);
        if (navigationData == null) return false;
        navigationInstance = NavMesh.AddNavMeshData(navigationData);
        if (!navigationInstance.valid) return false;
        for (int i = 0; i < BatchSize; i++)
        {
            var candidate = new Vector3((i % 5 - 2) * 3.3f, 0f, (i / 5 - 1.5f) * 3.3f);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, NavMesh.AllAreas)) return false;
            positions[i] = hit.position;
        }
        return true;
    }

    double SpawnBatch()
    {
        long start = Stopwatch.GetTimestamp();
        using (SpawnMarker.Auto())
        {
            for (int i = 0; i < BatchSize; i++)
            {
                var instance = usePool
                    ? PoolManager.Instance.Get(prefab, positions[i], Quaternion.identity)
                    : Instantiate(prefab, positions[i], Quaternion.identity);
                enemies[i] = instance.GetComponent<Enemy>();
                enemies[i].OnSpawnFromPool();
            }
        }
        return ElapsedMs(start);
    }

    bool ValidateSpawn()
    {
        foreach (var enemy in enemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy || !enemy.GetComponent<NavMeshAgent>().isOnNavMesh ||
                enemy.GetComponent<Health>().currentHealth <= 0f) return false;
        }
        return true;
    }

    bool KillBatch()
    {
        using (KillMarker.Auto())
        {
            foreach (var enemy in enemies)
            {
                var health = enemy.GetComponent<Health>();
                if (!health.TakeDamage(new DamageInfo(health.MaxHealth, Vector3.forward))) return false;
                enemy.RecycleAfterDeath(onRecycled);
            }
        }
        return true;
    }

    void CountRecycle() => recycled++;

    void OnDestroy()
    {
        if (navigationInstance.valid) navigationInstance.Remove();
        if (navigationData != null) Destroy(navigationData);
    }

    static void Fail(string message)
    {
        Debug.LogError("EnemyPoolBenchmark: " + message);
        Profiler.enabled = false;
        Application.Quit(2);
    }

    static long Read(ProfilerRecorder recorder) => recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;
    static double ElapsedMs(long start) => (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
    static string Format(double value) => value.ToString("F6", CultureInfo.InvariantCulture);

    static string Argument(string prefix)
    {
        foreach (string argument in Environment.GetCommandLineArgs())
            if (argument.StartsWith(prefix, StringComparison.Ordinal)) return argument.Substring(prefix.Length);
        return null;
    }

    static void WriteFrames(string output, FrameSample[] samples)
    {
        using var writer = new StreamWriter(Path.Combine(output, "frames.csv"));
        writer.WriteLine("frame,recycled,spawn_ms,kill_ms,wall_frame_ms,main_thread_ns,gc_alloc_bytes,total_used_bytes,gc_used_bytes");
        foreach (var sample in samples)
            writer.WriteLine(string.Join(",", sample.frame, sample.recycled, Format(sample.spawnMs), Format(sample.killMs),
                Format(sample.wallMs), sample.mainThreadNs, sample.gcAllocatedBytes, sample.totalUsedBytes, sample.gcUsedBytes));
    }
}
