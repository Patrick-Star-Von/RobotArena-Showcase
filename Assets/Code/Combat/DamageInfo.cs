using UnityEngine;

public readonly struct DamageInfo
{
    public readonly float damage;
    public float DamageBeforeEffects { get; }
    public readonly Vector3 direction; // 世界空间中从攻击者指向受击者的水平方向
    public readonly float knockbackForce;
    public readonly float hitStunDuration;

    public DamageInfo(float damage, Vector3 direction, float knockbackForce = 0f, float hitStunDuration = 0f)
    {
        this.damage = damage;
        DamageBeforeEffects = damage;
        direction.y = 0f;
        this.direction = direction.normalized;
        this.knockbackForce = knockbackForce;
        this.hitStunDuration = hitStunDuration;
    }

    DamageInfo(DamageInfo original, float damage)
    {
        this.damage = damage;
        DamageBeforeEffects = original.DamageBeforeEffects;
        direction = original.direction;
        knockbackForce = original.knockbackForce;
        hitStunDuration = original.hitStunDuration;
    }

    public DamageInfo WithDamage(float damage) => new DamageInfo(this, damage);

    // 混合树使用来袭方向：X 正值表示右侧，Y 正值表示前方。
    public Vector2 GetBeenHitDirection(Transform receiver)
    {
        Vector3 local = receiver.InverseTransformDirection(-direction);
        Vector2 incoming = new Vector2(local.x, local.z).normalized;
        return incoming == Vector2.zero ? Vector2.up : incoming;
    }
}
