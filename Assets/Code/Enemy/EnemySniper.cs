using UnityEngine;

public class EnemySniper : Enemy
{
    [Header("狙击")]
    [SerializeField] Transform muzzle;
    [SerializeField] EnemyProjectile projectilePrefab;
    [SerializeField] LineRenderer aimLine;
    [SerializeField, Min(0.1f)] float aimDuration = 0.7f;
    [SerializeField] float aimYawOffset = 18f;

    float aimTimer;
    bool aiming;
    bool awaitingShot;
    CharacterController targetController;

    protected override string DeathAnimation => "2Hand-Shooting-Death1";

    protected override void Awake()
    {
        base.Awake();
        aimLine.enabled = false;
    }

    protected override void Start()
    {
        base.Start();
        targetController = playerTrans.GetComponent<CharacterController>();
        PoolManager.Instance.Prewarm(projectilePrefab.gameObject, 4);
    }

    protected override void HandleCombat()
    {
        toPlayerVec = playerTrans.position - transform.position;
        toPlayerVec.y = 0f;

        // 瞄准及开枪动画前摇期间继续跟踪玩家。
        if (aiming || awaitingShot) FacePlayer();

        if (aiming)
        {
            aimTimer -= delta;
            if (aimTimer > 0f) return;

            aiming = false;
            awaitingShot = true;
            attackTimer = Duration + CoolDown;
            animator.CrossFadeInFixedTime(AnimState, 0.05f, 0, 0f);
            return;
        }

        if (attackTimer > 0f)
        {
            attackTimer = Mathf.Max(0f, attackTimer - delta);
            if (attackTimer > CoolDown) return;
            if (awaitingShot) HitEnd();
        }

        if (toPlayerVec.magnitude >= attackDatas[currentAttackIndex].attackRange || HasCoverBetweenUs())
        {
            ChasePlayer();
            return;
        }

        agent.isStopped = true;
        agent.updateRotation = false;
        if (!FacePlayer()) return;
        if (attackTimer > 0f) return;

        aimTimer = aimDuration;
        aiming = true;
        animator.CrossFadeInFixedTime("Aim", 0.1f, 0, 0f);
        aimLine.enabled = true;
        UpdateAimLine();
    }

    bool FacePlayer()
    {
        if (toPlayerVec.sqrMagnitude <= 0.001f) return true;
        targetRotation = Quaternion.LookRotation(toPlayerVec) * Quaternion.Euler(0f, aimYawOffset, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotateSpeed * delta);
        return Quaternion.Angle(transform.rotation, targetRotation) <= 5f;
    }

    void LateUpdate()
    {
        if (aimLine.enabled) UpdateAimLine();
    }

    void UpdateAimLine()
    {
        Vector3 origin = muzzle.position;
        Vector3 direction = (targetController.bounds.center - origin).normalized;
        float range = attackDatas[currentAttackIndex].attackRange;
        if (Physics.Raycast(origin, direction, out RaycastHit hit, range, coverMask, QueryTriggerInteraction.Ignore))
            range = hit.distance;
        aimLine.SetPosition(0, origin);
        aimLine.SetPosition(1, origin + direction * range);
    }

    // 狙击射击动画中的 Shoot 事件。
    public void Shoot()
    {
        if (!awaitingShot || stateMachine.CurrentState != combatState || attackTimer <= CoolDown) return;

        awaitingShot = false;
        aimLine.enabled = false;
        characterAudio?.PlayAttack(attackDatas[currentAttackIndex].attackSound);
        Vector3 direction = (targetController.bounds.center - muzzle.position).normalized;
        if (direction == Vector3.zero) direction = transform.forward;
        var instance = PoolManager.Instance.Get(projectilePrefab.gameObject, muzzle.position, Quaternion.LookRotation(direction));
        instance.GetComponent<EnemyProjectile>().Launch(direction, attackDatas[currentAttackIndex]);
    }

    public override void HitEnd()
    {
        base.HitEnd();
        // 受击、死亡、回池都会取消尚未发射的攻击。
        aiming = false;
        awaitingShot = false;
        aimTimer = 0f;
        aimLine.enabled = false;
    }
}
