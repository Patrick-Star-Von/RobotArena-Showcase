public interface IHitResolver
{
    bool Resolve(Health attacker, IDamageable target, DamageInfo hit);
}

public interface IHitEffect
{
    IHitResolver Wrap(IHitResolver inner);
}

public sealed class BaseHitResolver : IHitResolver
{
    public bool Resolve(Health attacker, IDamageable target, DamageInfo hit)
    {
        return target.TakeDamage(hit);
    }
}
