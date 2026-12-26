using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AI;
using UnityEngine.ResourceManagement.AsyncOperations;

public class BattleManager : MonoBehaviour
{
    [Serializable]
    public class EnemyGroup
    {
        public AssetReferenceGameObject prefabRef;
        [Min(1)] public int count = 1;

        [NonSerialized] public Enemy prefab;
    }

    [Serializable]
    public class Wave
    {
        public List<EnemyGroup> enemyGroups = new();
    }

    [Header("波次配置")]
    [Tooltip("列表长度就是总波数，每一波可以添加多组敌人。")]
    [SerializeField] List<Wave> waves = new();
    [SerializeField, Min(0f)] float waveInterval = 3f;
    [Tooltip("同一帧最多生成的敌人数量，达到上限后下一帧继续刷新。")]
    [SerializeField, Min(1)] int maxSpawnsPerFrame = 4;
    [SerializeField] WaveUpgrades waveUpgrades;

    [Header("敌人刷新点")]
    [SerializeField] Transform[] spawnPoints;

    public int CurrentWave { get; private set; }
    public int TotalWaves => waves.Count;
    public int AliveCount => alive.Count;
    public bool IsVictory { get; private set; }
    public bool IsDefeat { get; private set; }
    public event Action<int> OnWaveStarted;
    public event Action OnVictory;

    readonly List<Health> alive = new();
    readonly HashSet<Enemy> pendingRecycle = new();
    readonly List<Vector3> positions = new();
    // 每种敌人只加载一次。对象池仍持有实例时，不能按波次释放预制体。
    readonly Dictionary<string, AsyncOperationHandle<GameObject>> enemyHandles = new();
    static readonly ProfilerMarker SpawnMarker = new(ProfilerCategory.Scripts, "BattleManager.SpawnEnemy");
    // 只在当前波刷完之后准备下一波，因此同时最多有一份预热需求。
    readonly Dictionary<GameObject, int> waveNeeds = new();
    AsyncInstantiateOperation<GameObject> warmup;
    int preparedWave = -1;
    bool preparationFailed;
    Health player;
    int nextPoint;

    IEnumerator Start()
    {
        var character = PlayerManager.Instance.Player;
        player = character.GetComponent<Health>();
        if (PoolManager.Instance == null)
        {
            Debug.LogError("战斗场景需要 PoolManager。", this);
            yield break;
        }
        if (!ValidateSetup()) yield break;
        player.OnDeath += LoseBattle;
        yield return PrepareWave(0);

        for (int i = 0; i < waves.Count; i++)
        {
            if (i > 0)
            {
                yield return new WaitForSeconds(waveInterval);
                while (preparedWave < i && !preparationFailed) yield return null;
                // 上一波的尸体可能仍在溶解。选卡前补齐还借不到的实例。
                if (!preparationFailed) yield return FillPool(includeRented: false);
            }
            if (preparationFailed) yield break;

            if (waveUpgrades != null)
                yield return waveUpgrades.ChooseAndApply(character, i + 1);

            CurrentWave = i + 1;
            OnWaveStarted?.Invoke(CurrentWave);
            Debug.Log($"第 {CurrentWave}/{TotalWaves} 波开始", this);

            int spawnFrame = -1;
            int spawnedThisFrame = 0;
            int frameLimit = Mathf.Max(1, maxSpawnsPerFrame);
            foreach (var group in waves[i].enemyGroups)
            {
                for (int n = 0; n < group.count; n++)
                {
                    Vector3 position;
                    while (true)
                    {
                        if (spawnFrame != Time.frameCount)
                        {
                            spawnFrame = Time.frameCount;
                            spawnedThisFrame = 0;
                        }

                        if (Time.timeScale <= 0f || spawnedThisFrame >= frameLimit)
                        {
                            yield return null;
                            continue;
                        }

                        if (TryGetSpawnPosition(out position)) break;
                        yield return new WaitForSeconds(0.2f);
                    }

                    using (SpawnMarker.Auto()) Spawn(group.prefab, position);
                    spawnedThisFrame++;
                }
            }

            if (i + 1 < waves.Count) StartCoroutine(PrepareWave(i + 1));

            // 这一波全部刷出后才开始判断清场，避免生成中途杀光敌人而跳波。
            while (AliveCount > 0) yield return null;
        }

        // 最后一波的敌人全部播放完死亡表现并回池后，才开启胜利结算。
        while (pendingRecycle.Count > 0) yield return null;
        IsVictory = true;
        player.OnDeath -= LoseBattle;
        // 清理最后一击的武器判定，避免结算时点击按钮也触发攻击。
        character.EnterMoveState();
        character.enabled = false;
        OnVictory?.Invoke();
        Debug.Log("全部波次已清空，战斗胜利。", this);
    }

    IEnumerator PrepareWave(int index)
    {
        // 避开上一波最后一批敌人的激活帧。
        if (index > 0) yield return null;
        var groups = waves[index].enemyGroups;

        // 先提交本波缺少的加载请求，再逐个等待结果。同类敌人整局只加载一次。
        foreach (var group in groups)
        {
            var reference = group.prefabRef;
            if (!enemyHandles.ContainsKey(reference.AssetGUID))
                enemyHandles.Add(reference.AssetGUID, Addressables.LoadAssetAsync<GameObject>(reference));
        }

        waveNeeds.Clear();
        foreach (var group in groups)
        {
            var guid = group.prefabRef.AssetGUID;
            var handle = enemyHandles[guid];
            if (!handle.IsDone) yield return handle;
            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
            {
                preparationFailed = true;
                Debug.LogError($"第 {index + 1} 波敌人加载失败，GUID {guid}。{handle.OperationException}", this);
                yield break;
            }

            var prefab = handle.Result;
            if (!prefab.activeSelf || !prefab.TryGetComponent(out group.prefab) || !prefab.GetComponent<Health>())
            {
                preparationFailed = true;
                Debug.LogError($"第 {index + 1} 波的 {prefab.name} 需要启用并挂载 Enemy 和 Health。", this);
                yield break;
            }

            waveNeeds.TryGetValue(prefab, out int count);
            waveNeeds[prefab] = count + group.count;
        }

        yield return FillPool(includeRented: true);
        if (!preparationFailed) preparedWave = index;
    }

    IEnumerator FillPool(bool includeRented)
    {
        var pool = PoolManager.Instance;
        foreach (var entry in waveNeeds)
        {
            int missing = entry.Value - pool.CountInstances(entry.Key, includeRented);
            if (missing <= 0) continue;

            warmup = pool.CreateInactiveAsync(entry.Key, missing);
            if (!warmup.isDone) yield return warmup;
            var instances = warmup.Result;
            warmup = null;
            if (instances == null || instances.Length != missing)
            {
                preparationFailed = true;
                Debug.LogError($"预热 {entry.Key.name} 失败，需要 {missing} 个实例。", this);
                yield break;
            }
            pool.StorePrewarmed(entry.Key, instances);
        }
    }

    void CancelWarmup()
    {
        if (warmup != null && !warmup.isDone) warmup.Cancel();
        warmup = null;
    }

    void ReleaseEnemies()
    {
        foreach (var handle in enemyHandles.Values)
            if (handle.IsValid()) Addressables.Release(handle);
        enemyHandles.Clear();
    }

    bool ValidateSetup()
    {
        foreach (var point in spawnPoints)
        {
            if (point != null && NavMesh.SamplePosition(point.position, out var hit, 1f, NavMesh.AllAreas))
                positions.Add(hit.position);
        }

        if (positions.Count == 0 || TotalWaves == 0)
        {
            Debug.LogError("请配置至少一波敌人和一个位于 NavMesh 上的敌人刷新点。", this);
            return false;
        }

        for (int i = 0; i < TotalWaves; i++)
        {
            var groups = waves[i].enemyGroups;
            if (groups.Count == 0 || groups.Exists(g => g == null || g.count < 1 ||
                g.prefabRef == null || !g.prefabRef.RuntimeKeyIsValid()))
            {
                Debug.LogError($"第 {i + 1} 波配置无效。请指定有效的敌人资源引用，数量至少为 1。", this);
                return false;
            }
        }
        return true;
    }

    bool TryGetSpawnPosition(out Vector3 position)
    {
        // 轮换刷新点。全部被占用时等待空位，不把新敌人叠在其他角色身上。
        for (int i = 0; i < positions.Count; i++)
        {
            position = positions[nextPoint];
            nextPoint = (nextPoint + 1) % positions.Count;
            if ((player.Position - position).sqrMagnitude < 1f) continue;
            bool occupied = false;
            foreach (var enemy in alive)
            {
                if ((enemy.Position - position).sqrMagnitude >= 1f) continue;
                occupied = true;
                break;
            }
            if (!occupied) return true;
        }

        position = default;
        return false;
    }

    void Spawn(Enemy prefab, Vector3 position)
    {
        Vector3 direction = player.Position - position;
        direction.y = 0f;
        var instance = PoolManager.Instance.Get(prefab.gameObject, position, Quaternion.LookRotation(direction));
        var enemy = instance.GetComponent<Enemy>();
        enemy.OnSpawnFromPool();
        var health = enemy.GetComponent<Health>();
        alive.Add(health);
        health.OnDeath += RemoveEnemy;
        enemy.EnterCombat();

        // 死亡时立即从存活名单移除，表现播放结束后才回池。
        void RemoveEnemy()
        {
            health.OnDeath -= RemoveEnemy;
            alive.Remove(health);
            pendingRecycle.Add(enemy);
            enemy.RecycleAfterDeath(() => pendingRecycle.Remove(enemy));
        }
    }

    void LoseBattle()
    {
        IsDefeat = true;
        CancelWarmup();
        StopAllCoroutines();
        Debug.Log("玩家阵亡，停止刷新。", this);
    }

    void OnDestroy()
    {
        CancelWarmup();
        if (player != null) player.OnDeath -= LoseBattle;
        ReleaseEnemies();
    }
}
