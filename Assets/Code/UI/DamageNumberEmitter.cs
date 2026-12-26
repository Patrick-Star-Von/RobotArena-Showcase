using UnityEngine;

[RequireComponent(typeof(Health))]
public class DamageNumberEmitter : MonoBehaviour
{
    [SerializeField] DamageNumber prefab;
    [SerializeField] float height = 1.4f;
    [SerializeField, Min(0f)] float sideOffset = 0.76f;

    static PoolManager warmedPool;
    Health health;
    float side = 1f;

    void Awake()
    {
        health = GetComponent<Health>();
    }

    void Start()
    {
        // 同一局的机器人共用一批数字，后续刷怪不重复预热。
        var pool = PoolManager.Instance;
        if (pool == null || prefab == null || warmedPool == pool) return;
        pool.Prewarm(prefab.gameObject, 20);
        warmedPool = pool;
    }

    void OnEnable()
    {
        health.OnDamaged += ShowDamage;
    }

    void OnDisable()
    {
        health.OnDamaged -= ShowDamage;
    }

    void ShowDamage(DamageInfo info)
    {
        var pool = PoolManager.Instance;
        var camera = Camera.main;
        if (pool == null || prefab == null || camera == null) return;

        // 交替出现在画面左右两侧，避免连击数字重叠。
        Vector3 position = transform.position + Vector3.up * height;
        position += camera.transform.right * (side * sideOffset);
        side = -side;

        var instance = pool.Get(prefab.gameObject, position, Quaternion.identity);
        instance.GetComponent<DamageNumber>().Play(info.damage, camera);
    }
}
