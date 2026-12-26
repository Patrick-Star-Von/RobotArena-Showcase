using System;
using System.Collections.Generic;
using UnityEngine;

public class PoolManager : SingletonMono<PoolManager>
{
    // 预制体 -> 空闲实例。不同预制体即使同名，也各用一个栈。
    readonly Dictionary<GameObject, Stack<GameObject>> pools = new();
    // 只记录已借出的实例，归还时用它找到原来的池。
    readonly Dictionary<GameObject, GameObject> rentedFrom = new();
    Transform storage;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;

        // 在未激活的父节点下创建，避免预热时提前触发 OnEnable。
        storage = new GameObject("PoolStorage").transform;
        storage.gameObject.SetActive(false);
        storage.SetParent(transform, false);
    }

    Stack<GameObject> GetPool(GameObject prefab)
    {
        if (prefab == null) throw new ArgumentNullException(nameof(prefab));
        if (!pools.TryGetValue(prefab, out var pool))
        {
            pool = new Stack<GameObject>();
            pools.Add(prefab, pool);
        }
        return pool;
    }

    GameObject CreateInstance(GameObject prefab)
    {
        var instance = Instantiate(prefab, storage);
        instance.SetActive(false);
        return instance;
    }

    // 补足到指定的空闲数量，重复调用不会反复创建同一批对象。
    public void Prewarm(GameObject prefab, int count)
    {
        var pool = GetPool(prefab);
        while (pool.Count < count)
            pool.Push(CreateInstance(prefab));
    }

    // 提前预热时，本波已借出的敌人也计入容量。临近开波时只看空闲实例。
    internal int CountInstances(GameObject prefab, bool includeRented)
    {
        int count = pools.TryGetValue(prefab, out var pool) ? pool.Count : 0;
        if (!includeRented) return count;

        foreach (var entry in rentedFrom)
            if (entry.Value == prefab && entry.Key != null) count++;
        return count;
    }

    internal AsyncInstantiateOperation<GameObject> CreateInactiveAsync(GameObject prefab, int count)
    {
        return UnityEngine.Object.InstantiateAsync(prefab, count, storage);
    }

    internal void StorePrewarmed(GameObject prefab, GameObject[] instances)
    {
        var pool = GetPool(prefab);
        foreach (var instance in instances)
        {
            instance.SetActive(false);
            pool.Push(instance);
        }
    }

    public GameObject Get(GameObject prefab)
    {
        return Get(prefab, Vector3.zero, Quaternion.identity);
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        var pool = GetPool(prefab);
        GameObject instance = null;
        while (pool.Count > 0 && instance == null)
            instance = pool.Pop();

        if (instance == null)
            instance = CreateInstance(prefab);

        // OnEnable 可能立刻读取位置或归还实例，因此激活放在最后。
        instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(position, rotation);
        instance.transform.localScale = prefab.transform.localScale;
        rentedFrom.Add(instance, prefab);
        instance.SetActive(true);
        return instance;
    }

    public bool Release(GameObject instance)
    {
        if (instance == null || !rentedFrom.TryGetValue(instance, out var prefab))
            return false;

        // 先移除借出记录，防止 OnDisable 里再次归还。
        rentedFrom.Remove(instance);
        instance.SetActive(false);
        instance.transform.SetParent(storage, false);
        pools[prefab].Push(instance);
        return true;
    }
}
