using Unity.Profiling;
using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    static readonly ProfilerMarker RecycleMarker = new(ProfilerCategory.Scripts, "EnemyProjectile.Recycle");
    [SerializeField, Min(0.1f)] float speed = 18f;
    [SerializeField, Min(0.1f)] float lifetime = 2f;
    [SerializeField, Min(0.01f)] float radius = 0.08f;
    [SerializeField] LayerMask collisionMask;
    [SerializeField] TrailRenderer trail;

    readonly Collider[] initialOverlaps = new Collider[8];
    Vector3 direction;
    DamageInfo damageInfo;
    float remainingTime;
    bool flying;

    public void Launch(Vector3 direction, EnemyAttackData attack)
    {
        this.direction = direction.normalized;
        damageInfo = new DamageInfo(attack.damage, direction, attack.knockbackForce, attack.hitStunDuration);
        remainingTime = lifetime;
        flying = true;
        trail.Clear();

        // 枪口可能紧贴玩家或墙体，SphereCast 不会检测起点已经重合的碰撞器。
        int count = Physics.OverlapSphereNonAlloc(transform.position, radius, initialOverlaps, collisionMask, QueryTriggerInteraction.Ignore);
        if (count == 0) return;

        Collider closest = initialOverlaps[0];
        for (int i = 0; i < count; i++)
        {
            if (initialOverlaps[i].gameObject.layer != LayerMask.NameToLayer("Default")) continue;
            closest = initialOverlaps[i];
            break;
        }
        Impact(closest);
    }

    void Update()
    {
        if (!flying) return;

        float step = Mathf.Min(Time.deltaTime, remainingTime);
        float distance = speed * step;
        // 检测整段飞行路径，高速子弹也不会在两帧之间穿墙或穿过玩家。
        if (distance > 0f && Physics.SphereCast(transform.position, radius, direction, out RaycastHit hit,
            distance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            transform.position += direction * hit.distance;
            Impact(hit.collider);
            return;
        }

        transform.position += direction * distance;
        remainingTime -= step;
        if (remainingTime <= 0f) ReturnToPool();
    }

    void Impact(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player"))
            other.GetComponentInParent<IDamageable>()?.TakeDamage(damageInfo);
        ReturnToPool();
    }

    void ReturnToPool()
    {
        using (RecycleMarker.Auto())
        {
            flying = false;
            if (PoolManager.Instance == null || !PoolManager.Instance.Release(gameObject))
                Destroy(gameObject);
        }
    }

    void OnDisable()
    {
        flying = false;
        trail.Clear();
    }
}
