using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PoolBenchmarkBuild
{
    const string ScenePath = "Assets/Scenes/PoolBenchmark.unity";
    const string OutputPath = "Captures/PoolBenchmark/Build/PoolBenchmark.exe";

    // 通过 Unity 的 -executeMethod 调用，独立场景列表不修改正式 Build Settings。
    public static void Build()
    {
        if (Application.isBatchMode)
        {
            var batchScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateSceneAndBuild(batchScene);
            return;
        }

        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            CreateSceneAndBuild(scene);
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    static void CreateSceneAndBuild(Scene scene)
    {
        var camera = new GameObject("Benchmark Camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(0f, 35f, 18f);
        camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        camera.orthographic = true;
        camera.orthographicSize = 22f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.10f, 0.14f);

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        new GameObject("PoolManager").AddComponent<PoolManager>();
        var benchmark = new GameObject("PoolBenchmark").AddComponent<PoolBenchmark>();
        benchmark.projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SniperProjectile.prefab");
        benchmark.attackData = AssetDatabase.LoadAssetAtPath<EnemyAttackData>("Assets/Attacks/Enemy/SniperShot.asset");
        if (benchmark.projectilePrefab == null || benchmark.attackData == null)
            throw new System.InvalidOperationException("Benchmark assets not found.");

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new System.InvalidOperationException("Failed to save benchmark scene.");
        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.InvalidOperationException("PoolBenchmark build failed: " + report.summary.result);
        Debug.Log("PoolBenchmark build complete: " + report.summary.totalSize + " bytes");
    }
}
