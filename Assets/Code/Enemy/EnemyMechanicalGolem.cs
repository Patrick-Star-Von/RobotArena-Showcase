using UnityEngine;

public class EnemyMechanicalGolem : Enemy
{
    [SerializeField] Collider axeHitBox;

    protected override string DeathAnimation => "2Hand-Axe-Death1";

    // 三段斧头攻击共用同一个武器碰撞器。
    protected override Collider[] CreateAttackHitBoxes() => new[] { axeHitBox };
}
