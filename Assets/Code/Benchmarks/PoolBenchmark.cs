using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;
using Stopwatch = System.Diagnostics.Stopwatch;

// 独立的基准测试场景。按固定模拟帧数发射相同子弹，不依赖玩家操作。
public class PoolBenchmark : MonoBehaviour
{
    public GameObject projectilePrefab;
    public EnemyAttackData attackData;

    const int SimulationFps = 60;
    const int ShotsPerSecond = 100;
    const int WarmupFrames = SimulationFps * 4;
    const int SampleFrames = SimulationFps * 30;
    const int PrewarmCount = 220;
    static readonly ProfilerMarker SpawnMarker = new(ProfilerCategory.Scripts, "PoolBenchmark.Spawn");

    bool usePool;
    int shotAccumulator;
    int launched;

    struct FrameSample
    {
        public int spawned;
        public double spawnMs;
        public double wallMs;
        public long recycleNs;
        public long recycleCalls;
        public long mainThreadNs;
        public long gcAllocatedBytes;
        public long totalUsedBytes;
        public long gcUsedBytes;
    }

    IEnumerator Start()
    {
        string output = GetArgument("--benchmark-output=");
        if (string.IsNullOrEmpty(output))
        {
            Debug.LogError("Pass --benchmark-output=<directory> to run PoolBenchmark.");
            yield break;
        }

        usePool = GetArgument("--benchmark-mode=") == "pool";
        Directory.CreateDirectory(output);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = SimulationFps;
        Application.runInBackground = true;
        Time.captureFramerate = SimulationFps;
        Time.timeScale = 1f;

        var samples = new FrameSample[SampleFrames];
        yield return null;
        long beforePrewarmMemory = Profiler.GetTotalAllocatedMemoryLong();
        long prewarmStart = Stopwatch.GetTimestamp();
        if (usePool) PoolManager.Instance.Prewarm(projectilePrefab, PrewarmCount);
        double prewarmMs = ElapsedMs(prewarmStart);
        int prewarmed = PoolManager.Instance.GetComponentsInChildren<EnemyProjectile>(true).Length;
        long afterPrewarmMemory = Profiler.GetTotalAllocatedMemoryLong();

        for (int frame = 0; frame < WarmupFrames; frame++)
        {
            SpawnFrame();
            yield return null;
        }

        int activeAtStart = FindObjectsOfType<EnemyProjectile>().Length;
        int launchedAtStart = launched;
        Profiler.maxUsedMemory = 64 * 1024 * 1024;
        Profiler.logFile = Path.Combine(output, "profile.raw");
        Profiler.enableBinaryLog = true;
        Profiler.enabled = true;

        using (var recycle = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "EnemyProjectile.Recycle", 1))
        using (var mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1))
        using (var gcAllocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1))
        using (var totalUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 1))
        using (var gcUsed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory", 1))
        {
            int gcCollectionsStart = GC.CollectionCount(0);
            long measurementStart = Stopwatch.GetTimestamp();
            for (int frame = 0; frame < SampleFrames; frame++)
            {
                long frameStart = Stopwatch.GetTimestamp();
                long spawnStart = Stopwatch.GetTimestamp();
                int spawned = SpawnFrame();
                double spawnMs = ElapsedMs(spawnStart);
                yield return null;

                samples[frame] = new FrameSample
                {
                    spawned = spawned,
                    spawnMs = spawnMs,
                    wallMs = ElapsedMs(frameStart),
                    recycleNs = Read(recycle),
                    recycleCalls = recycle.Valid && recycle.Count > 0 ? recycle.GetSample(0).Count : -1,
                    mainThreadNs = Read(mainThread),
                    gcAllocatedBytes = Read(gcAllocated),
                    totalUsedBytes = Read(totalUsed),
                    gcUsedBytes = Read(gcUsed)
                };
            }

            double elapsedMs = ElapsedMs(measurementStart);
            int gcCollections = GC.CollectionCount(0) - gcCollectionsStart;
            Profiler.enabled = false;
            Profiler.enableBinaryLog = false;
            Profiler.logFile = "";

            int activeAtEnd = FindObjectsOfType<EnemyProjectile>().Length;
            for (int frame = 0; frame < SimulationFps * 3; frame++) yield return null;
            int activeAfterDrain = FindObjectsOfType<EnemyProjectile>().Length;
            int pooledAfterDrain = PoolManager.Instance.GetComponentsInChildren<EnemyProjectile>(true).Length;

            WriteCsv(output, samples);
            var metadata = new StringBuilder();
            metadata.AppendLine("mode=" + (usePool ? "pool" : "instantiate"));
            metadata.AppendLine("unity=" + Application.unityVersion);
            metadata.AppendLine("cpu=" + SystemInfo.processorType);
            metadata.AppendLine("gpu=" + SystemInfo.graphicsDeviceName);
            metadata.AppendLine("graphics_api=" + SystemInfo.graphicsDeviceType);
            metadata.AppendLine("resolution=" + Screen.width + "x" + Screen.height);
            metadata.AppendLine("simulation_fps=" + SimulationFps);
            metadata.AppendLine("warmup_frames=" + WarmupFrames);
            metadata.AppendLine("sample_frames=" + SampleFrames);
            metadata.AppendLine("measured_spawns=" + (launched - launchedAtStart));
            metadata.AppendLine("prewarmed=" + prewarmed);
            metadata.AppendLine("prewarm_ms=" + Format(prewarmMs));
            metadata.AppendLine("prewarm_allocated_bytes_before=" + beforePrewarmMemory);
            metadata.AppendLine("prewarm_allocated_bytes_after=" + afterPrewarmMemory);
            metadata.AppendLine("elapsed_wall_ms=" + Format(elapsedMs));
            metadata.AppendLine("active_at_start=" + activeAtStart);
            metadata.AppendLine("active_at_end=" + activeAtEnd);
            metadata.AppendLine("active_after_drain=" + activeAfterDrain);
            metadata.AppendLine("pooled_after_drain=" + pooledAfterDrain);
            metadata.AppendLine("gc_generation0_collections=" + gcCollections);
            File.WriteAllText(Path.Combine(output, "metadata.txt"), metadata.ToString());
            Debug.Log("PoolBenchmark completed: " + output);
        }

        Application.Quit();
    }

    int SpawnFrame()
    {
        shotAccumulator += ShotsPerSecond;
        int count = shotAccumulator / SimulationFps;
        shotAccumulator %= SimulationFps;

        using (SpawnMarker.Auto())
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 position = new Vector3((launched % 20 - 9.5f) * 0.6f, 0f, 0f);
                var instance = usePool
                    ? PoolManager.Instance.Get(projectilePrefab, position, Quaternion.identity)
                    : Instantiate(projectilePrefab, position, Quaternion.identity);
                instance.GetComponent<EnemyProjectile>().Launch(Vector3.forward, attackData);
                launched++;
            }
        }
        return count;
    }

    static long Read(ProfilerRecorder recorder)
    {
        return recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;
    }

    static double ElapsedMs(long start)
    {
        return (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
    }

    static string Format(double value) => value.ToString("F6", CultureInfo.InvariantCulture);

    static string GetArgument(string prefix)
    {
        foreach (string argument in Environment.GetCommandLineArgs())
            if (argument.StartsWith(prefix, StringComparison.Ordinal))
                return argument.Substring(prefix.Length);
        return null;
    }

    static void WriteCsv(string output, FrameSample[] samples)
    {
        using var writer = new StreamWriter(Path.Combine(output, "frames.csv"));
        writer.WriteLine("frame,spawned,spawn_ms,wall_frame_ms,recycle_ns,recycle_calls,main_thread_ns,gc_alloc_bytes,total_used_bytes,gc_used_bytes");
        for (int i = 0; i < samples.Length; i++)
        {
            FrameSample sample = samples[i];
            writer.WriteLine(string.Join(",", i, sample.spawned, Format(sample.spawnMs), Format(sample.wallMs),
                sample.recycleNs, sample.recycleCalls, sample.mainThreadNs, sample.gcAllocatedBytes,
                sample.totalUsedBytes, sample.gcUsedBytes));
        }
    }
}
