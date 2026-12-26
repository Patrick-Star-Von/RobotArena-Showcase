using UnityEngine;

public class EnemyRobot : Enemy
{
    [SerializeField] Transform leftHandSocket, rightHandSocket;

    protected override string DeathAnimation => "Unarmed-Death1";

    // AttackData 的 hitBoxIndex 为 0 时使用左拳，为 1 时使用右拳。
    protected override Collider[] CreateAttackHitBoxes()
    {
        return new[]
        {
            leftHandSocket.GetComponent<Collider>(),
            rightHandSocket.GetComponent<Collider>()
        };
    }
}
