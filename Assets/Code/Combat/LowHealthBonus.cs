public sealed class LowHealthBonus : IHitEffect
{
    readonly float bonus;

    public LowHealthBonus(float bonus)
    {
        this.bonus = bonus;
    }

    public IHitResolver Wrap(IHitResolver inner) => new Resolver(inner, bonus);

    public static bool IsActive(Health attacker) => attacker.currentHealth < attacker.MaxHealth * 0.5f;

    sealed class Resolver : IHitResolver
    {
        readonly IHitResolver inner;
        readonly float bonus;

        public Resolver(IHitResolver inner, float bonus)
        {
            this.inner = inner;
            this.bonus = bonus;
        }

        public bool Resolve(Health attacker, IDamageable target, DamageInfo hit)
        {
            // 每张卡按同一份装饰前伤害加算，重复选卡时百分比相加。
            if (IsActive(attacker))
                hit = hit.WithDamage(hit.damage + hit.DamageBeforeEffects * bonus);

            return inner.Resolve(attacker, target, hit);
        }
    }
}
