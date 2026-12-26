public sealed class HealOnKill : IHitEffect
{
    readonly float amount;

    public HealOnKill(float amount)
    {
        this.amount = amount;
    }

    public IHitResolver Wrap(IHitResolver inner) => new Resolver(inner, amount);

    sealed class Resolver : IHitResolver
    {
        readonly IHitResolver inner;
        readonly float amount;

        public Resolver(IHitResolver inner, float amount)
        {
            this.inner = inner;
            this.amount = amount;
        }

        public bool Resolve(Health attacker, IDamageable target, DamageInfo hit)
        {
            bool killed = inner.Resolve(attacker, target, hit);
            if (killed) attacker.Heal(amount);
            return killed;
        }
    }
}
